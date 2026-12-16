using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// rescale/normalize/round/trunc/floor/ceil — 1:1 port of the TS matrix "scale ops".
/// </summary>
public class ScaleOpsTests
{
    [Fact]
    public void Rescale_up_is_exact()
    {
        Assert.Equal("1.5000", BigDecimal.Rescale(M.D("1.5"), 4).ToString());
    }

    [Fact]
    public void Rescale_down_rounds_per_mode()
    {
        Assert.Equal("3", BigDecimal.Rescale(M.D("2.5"), 0, RoundingMode.HalfUp).ToString());
        Assert.Equal("2", BigDecimal.Rescale(M.D("2.5"), 0, RoundingMode.HalfEven).ToString());
        Assert.Equal("2", BigDecimal.Rescale(M.D("2.5"), 0, RoundingMode.Down).ToString());
        Assert.Equal("-3", BigDecimal.Rescale(M.D("-2.5"), 0, RoundingMode.Floor).ToString());
        Assert.Equal("-2", BigDecimal.Rescale(M.D("-2.5"), 0, RoundingMode.Ceiling).ToString());
    }

    [Fact]
    public void Normalize_strips_trailing_zeros()
    {
        Assert.Equal("1.23", BigDecimal.Normalize(M.D("1.230")).ToString());
        Assert.Equal("12", BigDecimal.Normalize(M.D("12.000")).ToString());
        Assert.Equal("0", BigDecimal.Normalize(M.D("0.00")).ToString());
    }

    [Fact]
    public void Round_trunc_floor_ceil()
    {
        Assert.Equal("2.57", BigDecimal.Round(M.D("2.567"), 2).ToString());
        Assert.Equal("2.56", BigDecimal.Round(M.D("2.564"), 2).ToString());
        Assert.Equal("2", BigDecimal.Truncate(M.D("2.9")).ToString());
        Assert.Equal("-2", BigDecimal.Truncate(M.D("-2.9")).ToString());
        Assert.Equal("2", BigDecimal.Floor(M.D("2.1")).ToString());
        Assert.Equal("-3", BigDecimal.Floor(M.D("-2.1")).ToString());
        Assert.Equal("3", BigDecimal.Ceiling(M.D("2.1")).ToString());
        Assert.Equal("-2", BigDecimal.Ceiling(M.D("-2.1")).ToString());
    }
}
