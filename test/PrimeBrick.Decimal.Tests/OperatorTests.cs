using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// Operator surface — user-ratified idiomatic C# (2026-12-16). Operators are thin
/// delegations over the static methods: these rows mirror the arithmetic/division
/// semantics through the operator form, so the surface is contract from day one.
/// The division operator uses the PostgreSQL-faithful automatic scale, exactly
/// like <see cref="BigDecimal.Divide(BigDecimal, BigDecimal)"/>.
/// </summary>
public class OperatorTests
{
    [Fact]
    public void Arithmetic_operators_match_static_methods()
    {
        Assert.Equal("0.9", (M.D("0.3") + M.D("0.6")).ToString());
        Assert.Equal("0.1", (M.D("1") - M.D("0.9")).ToString());
        Assert.Equal("0.01", (M.D("0.1") * M.D("0.1")).ToString());
        Assert.Equal("1", (M.D("10") % M.D("3")).ToString());
    }

    [Fact]
    public void Division_operator_applies_pg_automatic_scale()
    {
        BigDecimal third = BigDecimal.One / M.D("3");
        Assert.Equal("0.33333333333333333333", third.ToString());
        Assert.True(third.IsPeriodic);
    }

    [Fact]
    public void Unary_minus_negates()
    {
        Assert.Equal("-1.5", (-M.D("1.5")).ToString());
    }

    [Fact]
    public void Comparison_operators_are_scale_blind()
    {
        Assert.True(M.D("1.0") == M.D("1.00"));
        Assert.False(M.D("1.0") != M.D("1.00"));
        Assert.True(M.D("0.09") < M.D("0.1"));
        Assert.True(M.D("0.1") > M.D("0.09"));
        Assert.True(M.D("5") <= M.D("5"));
        Assert.True(M.D("5") >= M.D("5"));
    }
}
