using System;
using System.Numerics;

namespace PrimeBrick.Decimal;

public readonly partial struct BigDecimal
{
    // ─── arithmetic ─────────────────────────────────────────────────────────

    /// <summary>Exact addition — result scale is the max of the operand scales.</summary>
    public static BigDecimal Add(BigDecimal a, BigDecimal b)
    {
        int s = Math.Max(a.Scale, b.Scale);
        return new BigDecimal(
            ScaleUp(a.UnscaledValue, s - a.Scale) + ScaleUp(b.UnscaledValue, s - b.Scale),
            s,
            MergePeriodic(a, b));
    }

    /// <summary>Exact subtraction — result scale is the max of the operand scales.</summary>
    public static BigDecimal Subtract(BigDecimal a, BigDecimal b)
    {
        int s = Math.Max(a.Scale, b.Scale);
        return new BigDecimal(
            ScaleUp(a.UnscaledValue, s - a.Scale) - ScaleUp(b.UnscaledValue, s - b.Scale),
            s,
            MergePeriodic(a, b));
    }

    /// <summary>Exact multiplication — result scale is the sum of the operand scales.</summary>
    public static BigDecimal Multiply(BigDecimal a, BigDecimal b)
    {
        return new BigDecimal(
            a.UnscaledValue * b.UnscaledValue,
            a.Scale + b.Scale,
            MergePeriodic(a, b));
    }

    /// <summary>
    /// <c>a / b</c> at the PostgreSQL-faithful automatic scale (<see cref="PgDivScale"/>),
    /// rounded <see cref="RoundingMode.HalfUp"/>. When the true quotient does not terminate
    /// at that scale the result is flagged <see cref="IsPeriodic"/>.
    /// </summary>
    public static BigDecimal Divide(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    /// <summary><c>a / b</c> at an explicit scale, rounded <see cref="RoundingMode.HalfUp"/>.</summary>
    public static BigDecimal Divide(BigDecimal a, BigDecimal b, int scale) => throw new NotImplementedException();

    /// <summary><c>a / b</c> at an explicit scale with explicit rounding.</summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.DivisionByZero"/>.</exception>
    public static BigDecimal Divide(BigDecimal a, BigDecimal b, int scale, RoundingMode mode) => throw new NotImplementedException();

    /// <summary><c>a mod b</c> — remainder of truncated division at the common scale.</summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.DivisionByZero"/>.</exception>
    public static BigDecimal Mod(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    /// <summary>Sign inversion — exact, scale-preserving.</summary>
    public static BigDecimal Negate(BigDecimal value) => new(-value.UnscaledValue, value.Scale, value.IsPeriodic);

    /// <summary>Absolute value — exact, scale-preserving.</summary>
    public static BigDecimal Abs(BigDecimal value) =>
        value.UnscaledValue.Sign < 0
            ? new BigDecimal(-value.UnscaledValue, value.Scale, value.IsPeriodic)
            : value;

    /// <summary>
    /// PostgreSQL-faithful result scale for <c>a / b</c> (mirrors <c>select_div_scale</c>):
    /// <c>max(16 − 4·qweight, a.Scale, b.Scale)</c> — 16 significant digits minimum.
    /// Verified live: <c>1/3</c>→20, <c>10/4</c>→16, <c>1.00/8</c>→20, <c>2/1</c>→16, <c>100/3</c>→16.
    /// </summary>
    public static int PgDivScale(BigDecimal a, BigDecimal b) => throw new NotImplementedException();
}
