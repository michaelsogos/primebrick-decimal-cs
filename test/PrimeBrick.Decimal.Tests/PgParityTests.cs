using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// PostgreSQL numeric parity — the contract that matters. Golden values verified
/// live against PostgreSQL 18 `numeric` division (2026-12-16, digit-for-digit).
/// 1:1 port of the TS matrix section.
/// </summary>
public class PgParityTests
{
    [Theory]
    [InlineData("1", "3", "0.33333333333333333333")]
    [InlineData("10", "4", "2.5000000000000000")]
    [InlineData("1.00", "8", "0.12500000000000000000")]
    [InlineData("2", "1", "2.0000000000000000")]
    [InlineData("1", "7", "0.14285714285714285714")]
    [InlineData("100", "3", "33.3333333333333333")]
    public void Division_matches_postgresql_digit_for_digit(string a, string b, string expected)
    {
        Assert.Equal(expected, BigDecimal.Divide(M.D(a), M.D(b)).ToString());
    }

    [Theory]
    [InlineData("1234567890.123456789")]
    [InlineData("-0.00000000000000001")]
    [InlineData("9007199254740993")]
    public void ToPG_output_reparses_identically(string s)
    {
        BigDecimal d = BigDecimal.FromPG(s);
        Assert.Equal(d.ToString(), BigDecimal.FromPG(d.ToPG()).ToString());
    }
}
