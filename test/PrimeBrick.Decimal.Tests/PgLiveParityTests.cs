using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Npgsql;
using PrimeBrick.Decimal;
using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// D-W05 live PostgreSQL parity harness — the ultimate net. Every case asks
/// PostgreSQL 18 itself to compute the operation and casts the result to text
/// in SQL (<c>SELECT (a::numeric OP b::numeric)::text</c>), then compares
/// byte-for-byte with the library's canonical output. No frozen goldens, no
/// derived assumptions: the database is the oracle directly.
///
/// Connection: env var <c>PBD_PG_CONNECTION</c> (fail-closed — missing means
/// FAIL with instructions, never a silent skip). Any PostgreSQL 18 instance is
/// a valid oracle; the documented shape is a throwaway postgres:18 container,
/// identical to CI.
/// </summary>
public sealed class PgLiveParityTests
{
    private const string ConnectionEnvVar = "PBD_PG_CONNECTION";

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable(ConnectionEnvVar)
        ?? throw new InvalidOperationException(
            $"{ConnectionEnvVar} is not set — the live PG parity harness requires a PostgreSQL 18 oracle. " +
            "Throwaway shape: docker run -d --name primebrick-decimal-pg --network primebrick-decimal-test " +
            "-e POSTGRES_PASSWORD=postgres postgres:18, then run the suite inside the same network with " +
            "PBD_PG_CONNECTION=\"Host=primebrick-decimal-pg;Username=postgres;Password=postgres;Database=postgres\". " +
            "See AGENTS.md — canonical container commands.");

    private static async Task<string> PgCompute(string sql)
    {
        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        object? result = await cmd.ExecuteScalarAsync();
        return (string?)result ?? throw new InvalidOperationException($"PG returned null for {sql}");
    }

    private static string Literal(string value) => $"'{value}'::numeric";

    /// <summary>Operand matrix — scales 0-23, magnitudes across base-10000 group
    /// boundaries, mixed signs, zero dividend/divisor-adjacent shapes, the huge
    /// 24-digit integer that exercises arbitrary precision beyond int64.</summary>
    private static readonly string[] OperandsA =
    {
        "0.1", "3", "123.456", "0.001", "999999999999999999999999.5", "-7.25",
        "1000000", "0.000001", "0", "0.00", "2", "10", "1.00",
    };

    private static readonly string[] OperandsB =
    {
        "3", "0.7", "11.11", "-2", "0.001", "12345678901234567890123", "8", "0.25", "1", "0.0001",
    };

    public static IEnumerable<object[]> ArithmeticCases()
    {
        foreach (string a in OperandsA)
        {
            foreach (string b in OperandsB)
            {
                foreach (string op in new[] { "+", "-", "*", "/", "%" })
                {
                    yield return new object[] { a, op, b };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(ArithmeticCases))]
    public async Task Arithmetic_matches_pg_digit_for_digit(string a, string op, string b)
    {
        BigDecimal x = BigDecimal.Parse(a);
        BigDecimal y = BigDecimal.Parse(b);

        string pg = await PgCompute($"SELECT ({Literal(a)} {op} {Literal(b)})::text");

        if (op == "/")
        {
            // Division is the two-semantics world (user-ratified design 2026-12-16):
            // PG-mode must match the oracle BYTE-EXACT — that is its contract;
            // the exact default must be the same NUMBER (scale-blind) and never
            // carry more scale than PG — the divergence is trailing zeros only.
            BigDecimal pgMode = BigDecimal.Divide(x, y, DivisionSemantics.PostgreSql);
            Assert.True(
                pgMode.ToString() == pg,
                $"PG-mode {a} / {b}: library='{pgMode.ToString()}' pg='{pg}'");

            BigDecimal exact = x / y;
            BigDecimal pgValue = BigDecimal.Parse(pg);
            Assert.True(
                BigDecimal.Compare(exact, pgValue) == 0,
                $"exact {a} / {b}: numeric value differs — library='{exact.ToString()}' pg='{pg}'");
            Assert.True(
                exact.Scale <= pgValue.Scale,
                $"exact {a} / {b}: scale {exact.Scale} exceeds PG scale {pgValue.Scale} — the exact mode must never invent precision beyond the oracle");
            return;
        }

        BigDecimal result = op switch
        {
            "+" => x + y,
            "-" => x - y,
            "*" => x * y,
            "%" => BigDecimal.Mod(x, y),
            _ => throw new InvalidOperationException(op),
        };

        Assert.True(
            result.ToString() == pg,
            $"{a} {op} {b}: library='{result.ToString()}' pg='{pg}'");
    }

    public static IEnumerable<object[]> RoundCases()
    {
        string[] values = { "2.5", "3.5", "-2.5", "-3.5", "2.45", "2.44", "-2.445", "0.125", "123.456789", "9999999.995" };
        int[] scales = { 0, 1, 2, 3 };
        foreach (string v in values)
        {
            foreach (int s in scales)
            {
                yield return new object[] { v, s };
            }
        }
    }

    [Theory]
    [MemberData(nameof(RoundCases))]
    public async Task Round_matches_pg_digit_for_digit(string value, int scale)
    {
        BigDecimal result = BigDecimal.Round(BigDecimal.Parse(value), scale, RoundingMode.HalfUp);
        string pg = await PgCompute($"SELECT round({Literal(value)}, {scale})::text");

        Assert.True(
            result.ToString() == pg,
            $"round({value}, {scale}): library='{result.ToString()}' pg='{pg}'");
    }

    /// <summary>The TIC probe cases verbatim — the original golden set, now
    /// against the live oracle instead of frozen memory.</summary>
    public static IEnumerable<object[]> TicProbeCases()
    {
        yield return new object[] { "1", "/", "3" };
        yield return new object[] { "10", "/", "4" };
        yield return new object[] { "1.00", "/", "8" };
        yield return new object[] { "2", "/", "1" };
        yield return new object[] { "1", "/", "7" };
        yield return new object[] { "100", "/", "3" };
        yield return new object[] { "10.5", "%", "3" };
        yield return new object[] { "-10", "%", "3" };
        yield return new object[] { "7.5", "%", "2.5" };
    }

    [Theory]
    [MemberData(nameof(TicProbeCases))]
    public async Task Tic_golden_cases_match_live_pg(string a, string op, string b)
    {
        BigDecimal x = BigDecimal.Parse(a);
        BigDecimal y = BigDecimal.Parse(b);
        BigDecimal result = op == "/"
            ? BigDecimal.Divide(x, y, DivisionSemantics.PostgreSql)
            : BigDecimal.Mod(x, y);
        string pg = await PgCompute($"SELECT ({Literal(a)} {op} {Literal(b)})::text");

        Assert.True(
            result.ToString() == pg,
            $"{a} {op} {b}: library='{result.ToString()}' pg='{pg}'");
    }
}
