using System;
using System.Numerics;

namespace PrimeBrick.Decimal;

public readonly partial struct BigDecimal
{
    // ─── internal engine — faithful port of the TS reference (ops.ts) ────────

    /// <summary>10^n exact — validation shared by every scale-shifting path.</summary>
    internal static BigInteger Pow10(int n)
    {
        if (n < 0)
        {
            throw new DecimalException(
                DecimalErrorCode.InvalidScale,
                $"pow10 exponent must be a non-negative integer, got {n}");
        }
        return BigInteger.Pow(new BigInteger(10), n);
    }

    /// <summary>Multiply <paramref name="v"/> by 10^k — exact, no rounding.</summary>
    internal static BigInteger ScaleUp(BigInteger v, int k) => k == 0 ? v : v * Pow10(k);

    internal static bool MergePeriodic(BigDecimal a, BigDecimal b) => a.IsPeriodic || b.IsPeriodic;

    /// <summary>
    /// Divide |n| by |d| applying <paramref name="mode"/> to the discarded remainder.
    /// Returns the signed quotient and whether a remainder existed — the rounding
    /// engine every scale-reducing operation shares.
    /// </summary>
    internal static (BigInteger V, bool Remainder) DivRound(BigInteger n, BigInteger d, RoundingMode mode)
    {
        bool neg = (n.Sign < 0) != (d.Sign < 0);
        BigInteger na = BigInteger.Abs(n);
        BigInteger da = BigInteger.Abs(d);
        BigInteger q = na / da;
        BigInteger r = na % da;
        if (r.IsZero)
        {
            return (neg ? -q : q, false);
        }
        BigInteger half = r * 2 - da; // sign of (r/d − 0.5)
        bool roundUp = mode switch
        {
            RoundingMode.Up => true,
            RoundingMode.Down => false,
            RoundingMode.Ceiling => !neg,
            RoundingMode.Floor => neg,
            RoundingMode.HalfUp => half.Sign >= 0,
            RoundingMode.HalfDown => half.Sign > 0,
            RoundingMode.HalfEven => half.Sign > 0 || (half.IsZero && !q.IsEven),
            _ => throw new DecimalException(DecimalErrorCode.InvalidRounding, $"Unknown rounding mode: {mode}"),
        };
        BigInteger mag = q + (roundUp ? BigInteger.One : BigInteger.Zero);
        return (neg ? -mag : mag, true);
    }

    // ─── scale ops ──────────────────────────────────────────────────────────

    /// <summary>
    /// Re-express <paramref name="value"/> at <paramref name="newScale"/>. Growing is exact;
    /// shrinking applies <paramref name="mode"/> (default <see cref="RoundingMode.HalfUp"/>,
    /// matching PostgreSQL <c>round()</c>).
    /// </summary>
    public static BigDecimal Rescale(BigDecimal value, int newScale, RoundingMode mode = RoundingMode.HalfUp)
    {
        if (newScale < 0)
        {
            throw new DecimalException(
                DecimalErrorCode.InvalidScale,
                $"rescale target must be a non-negative integer, got {newScale}");
        }
        if (newScale == value.Scale)
        {
            return value;
        }
        if (newScale > value.Scale)
        {
            return new BigDecimal(ScaleUp(value.UnscaledValue, newScale - value.Scale), newScale, value.IsPeriodic);
        }
        (BigInteger v, bool _) = DivRound(value.UnscaledValue, Pow10(value.Scale - newScale), mode);
        return new BigDecimal(v, newScale, value.IsPeriodic);
    }

    /// <summary>Strip trailing fractional zeros — <c>1.230</c> → <c>1.23</c>, <c>12.000</c> → <c>12</c>.</summary>
    public static BigDecimal Normalize(BigDecimal value)
    {
        BigInteger v = value.UnscaledValue;
        int scale = value.Scale;
        while (scale > 0 && (v % 10).IsZero)
        {
            v /= 10;
            scale--;
        }
        return v == value.UnscaledValue && scale == value.Scale
            ? value
            : new BigDecimal(v, scale, value.IsPeriodic);
    }

    /// <summary>Round to <paramref name="scale"/> fractional digits (default <see cref="RoundingMode.HalfUp"/>).</summary>
    public static BigDecimal Round(BigDecimal value, int scale, RoundingMode mode = RoundingMode.HalfUp) => Rescale(value, scale, mode);

    /// <summary>Integer part, toward zero.</summary>
    public static BigDecimal Truncate(BigDecimal value) => Rescale(value, 0, RoundingMode.Down);

    /// <summary>Largest integer <c>&lt;= value</c>.</summary>
    public static BigDecimal Floor(BigDecimal value) => Rescale(value, 0, RoundingMode.Floor);

    /// <summary>Smallest integer <c>&gt;= value</c>.</summary>
    public static BigDecimal Ceiling(BigDecimal value) => Rescale(value, 0, RoundingMode.Ceiling);
}
