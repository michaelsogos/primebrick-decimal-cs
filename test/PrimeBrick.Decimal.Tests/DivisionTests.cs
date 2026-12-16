using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// div/mod — PG-faithful auto scale, rounding control, periodic flag.
/// 1:1 port of the TS matrix sections "div" and "mod".
/// </summary>
public class DivisionTests
{
    [Fact]
    public void One_over_three_is_periodic_pg_verified()
    {
        BigDecimal r = BigDecimal.Divide(BigDecimal.One, M.D("3"));
        Assert.Equal("0.33333333333333333333", r.ToString());
        Assert.True(r.IsPeriodic);
    }

    [Fact]
    public void Ten_over_four_terminates_at_scale_16_pg_verified()
    {
        BigDecimal r = BigDecimal.Divide(M.D("10"), M.D("4"));
        Assert.Equal("2.5000000000000000", r.ToString());
        Assert.False(r.IsPeriodic);
    }

    [Fact]
    public void Scale_of_operands_participates_in_div_scale_pg_verified()
    {
        Assert.Equal("0.12500000000000000000", BigDecimal.Divide(M.D("1.00"), M.D("8")).ToString());
    }

    [Fact]
    public void Explicit_scale_rounds_half_up_by_default()
    {
        Assert.Equal("0.33", BigDecimal.Divide(BigDecimal.One, M.D("3"), 2).ToString());
        Assert.Equal("0.333333", BigDecimal.Divide(BigDecimal.One, M.D("3"), 6).ToString());
        Assert.Equal("4", BigDecimal.Divide(M.D("7"), M.D("2"), 0).ToString()); // 3.5 HALF_UP → 4
        Assert.Equal("-4", BigDecimal.Divide(M.D("-7"), M.D("2"), 0).ToString());
    }

    [Fact]
    public void Rounding_modes_follow_sql_conventions()
    {
        Assert.Equal("2", BigDecimal.Divide(M.D("5"), M.D("2"), 0, RoundingMode.HalfEven).ToString()); // 2.5 → 2
        Assert.Equal("2", BigDecimal.Divide(M.D("3"), M.D("2"), 0, RoundingMode.HalfEven).ToString()); // 1.5 → 2
        Assert.Equal("2", BigDecimal.Divide(M.D("5"), M.D("2"), 0, RoundingMode.HalfDown).ToString()); // 2.5 → 2
        Assert.Equal("3", BigDecimal.Divide(M.D("7"), M.D("2"), 0, RoundingMode.Down).ToString());
        Assert.Equal("-3", BigDecimal.Divide(M.D("-7"), M.D("2"), 0, RoundingMode.Down).ToString());
        Assert.Equal("-4", BigDecimal.Divide(M.D("-7"), M.D("2"), 0, RoundingMode.Up).ToString());
        Assert.Equal("-4", BigDecimal.Divide(M.D("-7"), M.D("2"), 0, RoundingMode.Floor).ToString());
        Assert.Equal("-3", BigDecimal.Divide(M.D("-7"), M.D("2"), 0, RoundingMode.Ceiling).ToString());
    }

    [Fact]
    public void Division_by_zero_throws()
    {
        Assert.Throws<DecimalException>(() => BigDecimal.Divide(BigDecimal.One, BigDecimal.Zero));
        Assert.Throws<DecimalException>(() => BigDecimal.Mod(BigDecimal.One, BigDecimal.Zero));
    }

    [Fact]
    public void Periodic_provenance_propagates_through_ops()
    {
        BigDecimal third = BigDecimal.Divide(BigDecimal.One, M.D("3"));
        Assert.True(BigDecimal.Add(third, BigDecimal.One).IsPeriodic);
        Assert.True(BigDecimal.Multiply(third, BigDecimal.Zero).IsPeriodic);
        Assert.False(BigDecimal.Add(BigDecimal.One, BigDecimal.One).IsPeriodic);
    }

    [Theory]
    [InlineData("10", "3", "1")]
    [InlineData("10.5", "3", "1.5")]
    [InlineData("-10", "3", "-1")]
    [InlineData("7.5", "2.5", "0.0")]
    public void Mod_is_remainder_at_common_scale(string a, string b, string expected)
    {
        Assert.Equal(expected, BigDecimal.Mod(M.D(a), M.D(b)).ToString());
    }
}
