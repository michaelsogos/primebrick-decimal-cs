using System.Numerics;

namespace PrimeBrick.Decimal;

public readonly partial struct BigDecimal
{
    // ─── comparison ─────────────────────────────────────────────────────────

    /// <summary>
    /// Numeric comparison ignoring scale: <c>Compare(1.0, 1.00) == 0</c>.
    /// Returns exactly -1, 0 or 1.
    /// </summary>
    public static int Compare(BigDecimal a, BigDecimal b)
    {
        int s = System.Math.Max(a.Scale, b.Scale);
        BigInteger av = ScaleUp(a.UnscaledValue, s - a.Scale);
        BigInteger bv = ScaleUp(b.UnscaledValue, s - b.Scale);
        return av < bv ? -1 : av > bv ? 1 : 0;
    }

    /// <summary>Numeric comparison ignoring scale — see <see cref="Compare"/>.</summary>
    public int CompareTo(BigDecimal other) => Compare(this, other);

    /// <summary>Numeric equality ignoring scale — <c>1.0</c> equals <c>1.00</c> (matching <see cref="decimal"/> conventions).</summary>
    public bool Equals(BigDecimal other) => Compare(this, other) == 0;

    /// <inheritdoc cref="Equals(BigDecimal)"/>
    public override bool Equals(object? obj) => obj is BigDecimal other && Equals(other);

    /// <summary>
    /// Scale-blind hash — consistent with <see cref="Equals(BigDecimal)"/>: numerically
    /// equal values hash identically regardless of written scale (normalized form mixed).
    /// </summary>
    public override int GetHashCode()
    {
        BigDecimal n = Normalize(this);
        unchecked
        {
            return (n.UnscaledValue.GetHashCode() * 397) ^ n.Scale;
        }
    }

    /// <summary>Exact structural equality — value AND scale must match (<c>StrictEquals(1.0, 1.00)</c> is <c>false</c>).</summary>
    public static bool StrictEquals(BigDecimal a, BigDecimal b) =>
        a.UnscaledValue == b.UnscaledValue && a.Scale == b.Scale;

    /// <summary>Sign of the value: exactly -1, 0 or 1.</summary>
    public int Sign => UnscaledValue.Sign;

    /// <summary>The numerically smaller value (scale-blind comparison).</summary>
    public static BigDecimal Min(BigDecimal a, BigDecimal b) => Compare(a, b) <= 0 ? a : b;

    /// <summary>The numerically larger value (scale-blind comparison).</summary>
    public static BigDecimal Max(BigDecimal a, BigDecimal b) => Compare(a, b) >= 0 ? a : b;
}
