using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// add/sub/mul — exact, scale-preserving. 1:1 port of the TS matrix rows.
/// </summary>
public class ArithmeticTests
{
    [Theory]
    [InlineData("0.3", "0.6", "0.9")]
    [InlineData("1", "2.05", "3.05")]
    [InlineData("-1.5", "1.5", "0.0")]
    [InlineData("99999999999999999999", "1", "100000000000000000000")]
    [InlineData("0.001", "0.0001", "0.0011")]
    public void Add_is_exact_and_scale_preserving(string a, string b, string expected)
    {
        Assert.Equal(expected, BigDecimal.Add(M.D(a), M.D(b)).ToString());
    }

    [Theory]
    [InlineData("1", "0.9", "0.1")]
    [InlineData("0", "0.001", "-0.001")]
    [InlineData("2.50", "0.5", "2.00")]
    [InlineData("-5", "-5", "0")]
    public void Subtract_is_exact_and_scale_preserving(string a, string b, string expected)
    {
        Assert.Equal(expected, BigDecimal.Subtract(M.D(a), M.D(b)).ToString());
    }

    [Theory]
    [InlineData("0.1", "0.1", "0.01")]
    [InlineData("1.5", "4", "6.0")]
    [InlineData("-2", "3.5", "-7.0")]
    [InlineData("99999999999999999999", "99999999999999999999", "9999999999999999999800000000000000000001")]
    [InlineData("2.5", "0.4", "1.00")]
    public void Multiply_is_exact_and_scale_preserving(string a, string b, string expected)
    {
        Assert.Equal(expected, BigDecimal.Multiply(M.D(a), M.D(b)).ToString());
    }

    [Fact]
    public void Negate_inverts_sign_preserving_scale()
    {
        Assert.Equal("-1.5", BigDecimal.Negate(M.D("1.5")).ToString());
        Assert.Equal("1.5", BigDecimal.Negate(M.D("-1.5")).ToString());
    }

    [Fact]
    public void Abs_drops_sign_preserving_scale()
    {
        Assert.Equal("1.5", BigDecimal.Abs(M.D("-1.5")).ToString());
    }
}
