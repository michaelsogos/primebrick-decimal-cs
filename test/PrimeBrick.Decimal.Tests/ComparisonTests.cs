using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// cmp/eq/strictEq — 1:1 port of the TS matrix section.
/// C# mapping: Equals is scale-blind numeric (matching System.Decimal conventions);
/// StrictEquals is the explicit structural comparison.
/// </summary>
public class ComparisonTests
{
    [Fact]
    public void Value_equality_is_scale_blind()
    {
        Assert.True(M.D("1.0").Equals(M.D("1.00")));
        Assert.Equal(0, BigDecimal.Compare(M.D("1.0"), M.D("1.00")));
        Assert.False(BigDecimal.StrictEquals(M.D("1.0"), M.D("1.00")));
    }

    [Fact]
    public void Ordering_is_exact_signum()
    {
        Assert.Equal(-1, BigDecimal.Compare(M.D("-1"), M.D("0")));
        Assert.Equal(1, BigDecimal.Compare(M.D("0.1"), M.D("0.09")));
        Assert.Equal(0, BigDecimal.Compare(M.D("5"), M.D("5")));
        Assert.Equal(-1, M.D("-0.5").Sign);
        Assert.Equal(0, M.D("0").Sign);
        Assert.Equal(1, M.D("42").Sign);
    }

    [Fact]
    public void Min_max_pick_by_value()
    {
        Assert.Equal("1.5", BigDecimal.Min(M.D("1.5"), M.D("2")).ToString());
        Assert.Equal("2", BigDecimal.Max(M.D("1.5"), M.D("2")).ToString());
    }
}
