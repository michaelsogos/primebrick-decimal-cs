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

    /// <summary>Sign inversion — exact, scale-preserving.</summary>
    public static BigDecimal Negate(BigDecimal value) => new(-value.UnscaledValue, value.Scale, value.IsPeriodic);

    /// <summary>Absolute value — exact, scale-preserving.</summary>
    public static BigDecimal Abs(BigDecimal value) =>
        value.UnscaledValue.Sign < 0
            ? new BigDecimal(-value.UnscaledValue, value.Scale, value.IsPeriodic)
            : value;

}
