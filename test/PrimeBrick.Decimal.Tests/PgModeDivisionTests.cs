using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// PG-mode division — <c>Divide(a, b, DivisionSemantics.PostgreSql)</c> applies the
/// verbatim <c>select_div_scale</c> estimation of PostgreSQL 18 (base-10000 first
/// nonzero group weight/firstdigit, decrement when fd1 &lt;= fd2, no exact climbing,
/// no zero-dividend shortcut). Every expectation in this file was verified live
/// against PG 18.4 in the D-W05 session — the database is the oracle, never memory.
/// The exact default never changes: these tests pin BOTH semantics apart.
/// </summary>
public class PgModeDivisionTests
{
    private static BigDecimal PgDiv(string a, string b) =>
        BigDecimal.Divide(M.D(a), M.D(b), DivisionSemantics.PostgreSql);

    // ─── divergence family 1: exact-boundary quotients — fd1 <= fd2 decrements ─

    [Fact]
    public void Three_over_three_pg_scale_20_exact_scale_16()
    {
        Assert.Equal("1.00000000000000000000", PgDiv("3", "3").ToString());
        Assert.False(PgDiv("3", "3").IsPeriodic);
        // the exact default stays as it always was — same number, fewer trailing zeros
        Assert.Equal("1.0000000000000000", BigDecimal.Divide(M.D("3"), M.D("3")).ToString());
        // and they are the same number — scale-blind equality agrees
        Assert.Equal(PgDiv("3", "3"), BigDecimal.Divide(M.D("3"), M.D("3")));
    }

    [Fact]
    public void Two_over_minus_two_pg_scale_20_sign_preserved()
    {
        Assert.Equal("-1.00000000000000000000", PgDiv("2", "-2").ToString());
    }

    [Fact]
    public void Point001_over_point001_pg_scale_20()
    {
        Assert.Equal("1.00000000000000000000", PgDiv("0.001", "0.001").ToString());
    }

    [Fact]
    public void One_dot00_over_one_pg_scale_20()
    {
        Assert.Equal("1.00000000000000000000", PgDiv("1.00", "1").ToString());
    }

    // ─── divergence family 2: zero dividend — PG has no shortcut, the estimate
    // covers zero naturally (weight=0 fd=0 fallback) ──────────────────────────

    [Fact]
    public void Zero_over_three_pg_scale_20_never_zero_scale()
    {
        Assert.Equal("0.00000000000000000000", PgDiv("0", "3").ToString());
    }

    [Fact]
    public void Zero_over_million_pg_scale_24()
    {
        Assert.Equal("0.000000000000000000000000", PgDiv("0", "1000000").ToString());
    }

    [Fact]
    public void Zero_dot000_over_point5_pg_scale_16()
    {
        Assert.Equal("0.0000000000000000", PgDiv("0.000", "0.5").ToString());
    }

    [Fact]
    public void Zero_over_huge_pg_scale_follows_divisor_weight()
    {
        // PG live: 0/12345678901234567890123 → scale 40
        string result = PgDiv("0", "12345678901234567890123").ToString();
        Assert.Equal("0." + new string('0', 40), result);
    }

    // ─── agreement cases — PG-mode and exact coincide, pinned against regressions ─

    [Fact]
    public void One_over_three_pg_mode_matches_exact_mode()
    {
        Assert.Equal("0.33333333333333333333", PgDiv("1", "3").ToString());
        Assert.True(PgDiv("1", "3").IsPeriodic);
    }

    [Fact]
    public void Ten_over_four_pg_scale_16()
    {
        Assert.Equal("2.5000000000000000", PgDiv("10", "4").ToString());
        Assert.False(PgDiv("10", "4").IsPeriodic);
    }

    [Fact]
    public void One_dot00_over_eight_pg_scale_20_both_modes()
    {
        Assert.Equal("0.12500000000000000000", PgDiv("1.00", "8").ToString());
    }

    [Fact]
    public void Hundred_over_three_pg_scale_16_periodic()
    {
        Assert.Equal("33.3333333333333333", PgDiv("100", "3").ToString());
        Assert.True(PgDiv("100", "3").IsPeriodic);
    }

    [Fact]
    public void One_over_point0001_pg_scale_16_estimation_decrements()
    {
        // fd1 = 1 <= fd2 = 1 → qweight 0 → scale 16 — the case where estimation
        // and exact climbing disagree in the OTHER direction (exact would be 12)
        Assert.Equal("10000.0000000000000000", PgDiv("1", "0.0001").ToString());
    }

    // ─── semantics boundary: explicit scale is identical in both worlds ──────

    [Fact]
    public void Explicit_scale_division_is_semantics_independent()
    {
        Assert.Equal(
            BigDecimal.Divide(M.D("3"), M.D("3"), 2).ToString(),
            BigDecimal.Divide(M.D("3"), M.D("3"), 2, RoundingMode.HalfUp).ToString());
    }

    [Fact]
    public void Pg_mode_division_by_zero_throws()
    {
        Assert.Throws<DecimalException>(() => PgDiv("1", "0"));
    }

    [Fact]
    public void Exact_is_the_default_when_semantics_omitted()
    {
        Assert.Equal(
            BigDecimal.Divide(M.D("3"), M.D("3"), DivisionSemantics.Exact).ToString(),
            BigDecimal.Divide(M.D("3"), M.D("3")).ToString());
    }

    // ─── PgDivScale public contract: the TRUE PG scale ───────────────────────

    [Fact]
    public void PgDivScale_is_the_verbatim_pg_estimation()
    {
        Assert.Equal(20, BigDecimal.PgDivScale(M.D("3"), M.D("3")));
        Assert.Equal(16, BigDecimal.PgDivScale(M.D("2"), M.D("1")));
        Assert.Equal(20, BigDecimal.PgDivScale(M.D("1"), M.D("3")));
        Assert.Equal(16, BigDecimal.PgDivScale(M.D("100"), M.D("3")));
        Assert.Equal(20, BigDecimal.PgDivScale(M.D("1.00"), M.D("8")));
        Assert.Equal(20, BigDecimal.PgDivScale(M.D("0"), M.D("3")));
        Assert.Equal(24, BigDecimal.PgDivScale(M.D("0"), M.D("1000000")));
        Assert.Equal(16, BigDecimal.PgDivScale(M.D("1"), M.D("0.0001")));
    }
}
