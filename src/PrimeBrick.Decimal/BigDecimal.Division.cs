using System;
using System.Numerics;

namespace PrimeBrick.Decimal;

public readonly partial struct BigDecimal
{
    // ─── division engine — the algorithmically delicate part ─────────────────
    // Faithful port of the TS reference (ops.ts), verified live against
    // PostgreSQL 18 digit-for-digit. The semantics mirror select_div_scale:
    // division never explodes on non-terminating expansions (unlike Java
    // BigDecimal) — it truncates at the PG-faithful scale and flags periodic.

    /// <summary>Number of base-10 digits of a bigint magnitude.</summary>
    private static int DigitCount(BigInteger v) =>
        BigInteger.Abs(v).ToString(System.Globalization.CultureInfo.InvariantCulture).Length;

    /// <summary>
    /// compare <c>|a.v|/10^a.Scale</c> vs <c>10^(4w)</c> of <c>|a/b|</c> exactly,
    /// via bigint cross-multiplication: <c>|a|/|b| &gt;= 10^(4w)</c> ⟺
    /// <c>|a.v| · 10^(b.Scale) &gt;= |b.v| · 10^(a.Scale + 4w)</c>.
    /// </summary>
    private static bool QuotientAtLeast(BigInteger ax, int ascale, BigInteger bx, int bscale, int w)
    {
        BigInteger lhs = BigInteger.Abs(ax) * Pow10(bscale);
        int k = ascale + 4 * w;
        BigInteger rhs = BigInteger.Abs(bx) * (k >= 0 ? Pow10(k) : BigInteger.One);
        return k >= 0 ? lhs >= rhs : lhs * Pow10(-k) >= rhs;
    }

    /// <summary>True floor division by 4 — C# integer division truncates toward
    /// zero, the TS reference uses Math.floor; for negative dividends they differ
    /// and the starting estimate must never be higher than the true weight.</summary>
    private static int FloorDiv4(int n)
    {
        int q = n / 4;
        return n % 4 != 0 && n < 0 ? q - 1 : q;
    }

    /// <summary>
    /// Weight and first digit of the first nonzero base-10000 group of a value
    /// <c>v × 10^-scale</c> — the normalized-head extraction PostgreSQL performs
    /// in <c>select_div_scale</c>. Zero yields the PG zero-fallback (0, 0).
    /// weight = floor(msdPos / 4) where msdPos is the power of ten of the most
    /// significant decimal digit; firstdigit = the 4 decimal digits of the group
    /// [4w, 4w+3] as a number (leading zeros inside the group count).
    /// </summary>
    private static (int Weight, int FirstDigit) Base10000Head(BigInteger v, int scale)
    {
        if (v.IsZero)
        {
            return (0, 0);
        }
        string digits = BigInteger.Abs(v).ToString(System.Globalization.CultureInfo.InvariantCulture);
        int len = digits.Length;
        int msdPos = len - scale - 1;
        int weight = FloorDiv4(msdPos);
        int fd = 0;
        for (int p = 4 * weight + 3; p >= 4 * weight; p--)
        {
            int idx = msdPos - p;
            int digit = idx >= 0 && idx < len ? digits[idx] - '0' : 0;
            fd = fd * 10 + digit;
        }
        return (weight, fd);
    }

    /// <summary>
    /// Exact base-10000 weight of <c>|x / y|</c>'s first significant digit group —
    /// the <c>qweight</c> PostgreSQL computes in <c>select_div_scale</c>. Starts
    /// from a digit-count estimate then refines by exact bigint comparison.
    /// </summary>
    private static int QuotientWeight(BigDecimal x, BigDecimal y)
    {
        int xIntDigits = DigitCount(x.UnscaledValue) - x.Scale; // ~integer digits of |x|
        int yIntDigits = DigitCount(y.UnscaledValue) - y.Scale;
        int w = FloorDiv4(xIntDigits - yIntDigits - 1) - 1; // start low, climb
        while (QuotientAtLeast(x.UnscaledValue, x.Scale, y.UnscaledValue, y.Scale, w + 1))
        {
            w++;
        }
        return w;
    }

    /// <summary>
    /// The verbatim PostgreSQL 18 <c>select_div_scale</c> estimation — NOT the exact
    /// quotient weight. qweight = weight1 − weight2 over the first nonzero base-10000
    /// group of each operand, decremented when firstdigit1 &lt;= firstdigit2 (PG's own
    /// words: "we can't be sure, but assume that var1 is less than var2"); zero
    /// dividend needs no shortcut — the (0, 0) fallback covers it naturally.
    /// <c>rscale = max(16 − 4·qweight, a.Scale, b.Scale)</c>.
    /// Verified live against PG 18.4: <c>1/3</c>→20, <c>10/4</c>→16, <c>3/3</c>→20,
    /// <c>2/1</c>→16, <c>0/3</c>→20, <c>0/1000000</c>→24, <c>1/0.0001</c>→16.
    /// </summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.DivisionByZero"/>.</exception>
    public static int PgDivScale(BigDecimal a, BigDecimal b)
    {
        if (b.UnscaledValue.IsZero)
        {
            throw new DecimalException(DecimalErrorCode.DivisionByZero, "Decimal division by zero");
        }
        (int w1, int fd1) = Base10000Head(a.UnscaledValue, a.Scale);
        (int w2, int fd2) = Base10000Head(b.UnscaledValue, b.Scale);
        int qweight = w1 - w2;
        if (fd1 <= fd2)
        {
            qweight--;
        }
        return Math.Max(
            Math.Max(NumericMinSigDigits - 4 * qweight, a.Scale),
            b.Scale);
    }

    /// <summary>
    /// Exact-mode automatic scale — the cross-language default, identical to the
    /// TypeScript reference: exact quotient weight by bigint climbing comparison,
    /// zero-dividend shortcut to the operand scales.
    /// </summary>
    private static int ExactDivScale(BigDecimal a, BigDecimal b)
    {
        if (b.UnscaledValue.IsZero)
        {
            throw new DecimalException(DecimalErrorCode.DivisionByZero, "Decimal division by zero");
        }
        if (a.UnscaledValue.IsZero)
        {
            return Math.Max(a.Scale, b.Scale);
        }
        return Math.Max(
            Math.Max(NumericMinSigDigits - 4 * QuotientWeight(a, b), a.Scale),
            b.Scale);
    }

    /// <summary>Minimum significant digits preserved by automatic division scale —
    /// mirrors PostgreSQL <c>NUMERIC_MIN_SIG_DIGITS</c> (16).</summary>
    public const int NumericMinSigDigits = 16;

    /// <summary>
    /// <c>a / b</c> at the automatic scale of the <see cref="DivisionSemantics.Exact"/>
    /// default — numerically identical to PostgreSQL, trailing zeros may differ.
    /// Rounded <see cref="RoundingMode.HalfUp"/>; non-terminating quotients are
    /// flagged <see cref="IsPeriodic"/>.
    /// </summary>
    public static BigDecimal Divide(BigDecimal a, BigDecimal b) => Divide(a, b, DivisionSemantics.Exact);

    /// <summary>
    /// <c>a / b</c> with explicit automatic-scale semantics. <see cref="DivisionSemantics.PostgreSql"/>
    /// applies the verbatim <c>select_div_scale</c> estimation — byte-exact with what
    /// PostgreSQL itself produces; <see cref="DivisionSemantics.Exact"/> is the
    /// cross-language library default.
    /// </summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.DivisionByZero"/>.</exception>
    public static BigDecimal Divide(BigDecimal a, BigDecimal b, DivisionSemantics semantics)
    {
        int scale = semantics == DivisionSemantics.PostgreSql ? PgDivScale(a, b) : ExactDivScale(a, b);
        return Divide(a, b, scale, RoundingMode.HalfUp);
    }

    /// <summary><c>a / b</c> at an explicit scale, rounded <see cref="RoundingMode.HalfUp"/>.</summary>
    public static BigDecimal Divide(BigDecimal a, BigDecimal b, int scale) => Divide(a, b, scale, RoundingMode.HalfUp);

    /// <summary><c>a / b</c> at an explicit scale with explicit rounding.</summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.DivisionByZero"/>.</exception>
    public static BigDecimal Divide(BigDecimal a, BigDecimal b, int scale, RoundingMode mode)
    {
        if (b.UnscaledValue.IsZero)
        {
            throw new DecimalException(DecimalErrorCode.DivisionByZero, "Decimal division by zero");
        }
        // result.v = round( x.v · 10^(y.Scale + scale) / (y.v · 10^x.Scale) )
        int k = b.Scale + scale - a.Scale;
        (BigInteger v, bool remainder) = k >= 0
            ? DivRound(a.UnscaledValue * Pow10(k), b.UnscaledValue, mode)
            : DivRound(a.UnscaledValue, b.UnscaledValue * Pow10(-k), mode);
        return new BigDecimal(v, scale, MergePeriodic(a, b) || remainder);
    }

    /// <summary><c>a mod b</c> — remainder of truncated division at the common scale.</summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.DivisionByZero"/>.</exception>
    public static BigDecimal Mod(BigDecimal a, BigDecimal b)
    {
        if (b.UnscaledValue.IsZero)
        {
            throw new DecimalException(DecimalErrorCode.DivisionByZero, "Decimal mod by zero");
        }
        int s = Math.Max(a.Scale, b.Scale);
        return new BigDecimal(
            ScaleUp(a.UnscaledValue, s - a.Scale) % ScaleUp(b.UnscaledValue, s - b.Scale),
            s,
            MergePeriodic(a, b));
    }
}
