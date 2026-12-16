using System;
using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace PrimeBrick.Decimal;

/// <summary>
/// Immutable arbitrary-precision base-10 number — the BigDecimal .NET never shipped.
///
/// Representation: <c>value = UnscaledValue × 10^-Scale</c> (Java BigDecimal semantics:
/// unscaled <see cref="BigInteger"/> + integer scale). This is the only in-memory form
/// that round-trips PostgreSQL <c>numeric</c> exactly and keeps <c>+</c>, <c>-</c>,
/// <c>*</c> and comparison as pure ALU bigint operations.
///
/// <see cref="BigDecimal"/> is a value object: every operation returns a NEW value.
/// Two values may differ in <see cref="Scale"/> while being numerically equal
/// (<c>1.0</c> vs <c>1.00</c>) — <see cref="Equals(BigDecimal)"/> is scale-blind
/// numeric equality (matching <see cref="decimal"/> conventions); use
/// <see cref="StrictEquals"/> when scale must match.
///
/// <see cref="IsPeriodic"/> is a provenance flag: it is <c>true</c> when a producing
/// operation (division) truncated a non-terminating base-10 expansion at the chosen
/// scale. It propagates through arithmetic — a value derived from an approximated
/// input stays flagged.
/// </summary>
public readonly struct BigDecimal : IEquatable<BigDecimal>, IComparable<BigDecimal>
{
    /// <summary>Unscaled integer: <c>value = UnscaledValue × 10^-Scale</c>.</summary>
    public BigInteger UnscaledValue { get; }

    /// <summary>Number of base-10 digits after the decimal point. Always <c>&gt;= 0</c>.</summary>
    public int Scale { get; }

    /// <summary>Provenance flag: a producing operation truncated a non-terminating expansion.</summary>
    public bool IsPeriodic { get; }

    /// <summary>
    /// Create a value from unscaled form. Prefer <see cref="Parse"/>, <see cref="FromPG(string)"/>,
    /// <see cref="FromNumber"/> or <see cref="FromBigInt"/> at call sites.
    /// </summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.InvalidScale"/> — scale must be a non-negative integer.</exception>
    public BigDecimal(BigInteger unscaledValue, int scale, bool periodic = false)
    {
        if (scale < 0)
        {
            throw new DecimalException(
                DecimalErrorCode.InvalidScale,
                $"Decimal scale must be a non-negative integer, got {scale}");
        }
        UnscaledValue = unscaledValue;
        Scale = scale;
        IsPeriodic = periodic;
    }

    /// <summary>The value 0, scale 0.</summary>
    public static BigDecimal Zero => new(BigInteger.Zero, 0);

    /// <summary>The value 1, scale 0.</summary>
    public static BigDecimal One => new(BigInteger.One, 0);

    /// <summary>The value 10, scale 0.</summary>
    public static BigDecimal Ten => new(new BigInteger(10), 0);

    // ─── parsing / coercion ─────────────────────────────────────────────────

    // Same grammar as the TS reference: sign, integer part, optional fraction,
    // optional exponent — nothing else is a decimal string.
    private static readonly Regex DecimalGrammar = new(
        @"^([+-]?)(\d*)(?:\.(\d*))?(?:[eE]([+-]?\d+))?$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// Parse a decimal string into unscaled form.
    /// Accepts: <c>"12"</c>, <c>"-0.5"</c>, <c>".5"</c>, <c>"5."</c>, <c>"1.5e3"</c>, <c>"1E-3"</c>, <c>"+4"</c>.
    /// Rejects: NaN, Infinity, empty strings, hex, non-numeric garbage.
    /// Scale is preserved as written (<c>"1.230"</c> → scale 3). Invariant culture always.
    /// </summary>
    /// <exception cref="DecimalException">InvalidInput / NonFinite.</exception>
    public static BigDecimal Parse(string input)
    {
        if (input is null)
        {
            throw new DecimalException(DecimalErrorCode.InvalidInput, "Not a decimal string: null");
        }
        string s = input.Trim();
        if (s.IndexOf("nan", StringComparison.OrdinalIgnoreCase) >= 0 ||
            s.IndexOf("inf", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            throw new DecimalException(
                DecimalErrorCode.NonFinite,
                $"Decimal cannot represent non-finite value: \"{input}\"");
        }
        Match m = DecimalGrammar.Match(s);
        if (!m.Success || (m.Groups[2].Value.Length == 0 && m.Groups[3].Value.Length == 0))
        {
            throw new DecimalException(DecimalErrorCode.InvalidInput, $"Not a decimal string: \"{input}\"");
        }

        string sign = m.Groups[1].Value;
        string digits = m.Groups[2].Value + m.Groups[3].Value;
        int scale = m.Groups[3].Value.Length;
        if (m.Groups[4].Success)
        {
            int exp = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
            scale -= exp;
            if (scale < 0)
            {
                digits += new string('0', -scale);
                scale = 0;
            }
        }
        if (digits.Length == 0)
        {
            throw new DecimalException(DecimalErrorCode.InvalidInput, $"Not a decimal string: \"{input}\"");
        }
        BigInteger v = BigInteger.Parse(digits, CultureInfo.InvariantCulture);
        if (sign == "-")
        {
            v = -v;
        }
        return new BigDecimal(v, scale);
    }

    /// <summary>Non-throwing parse — <c>false</c> on any input <see cref="Parse"/> would reject.</summary>
    public static bool TryParse(string input, out BigDecimal result)
    {
        try
        {
            result = Parse(input);
            return true;
        }
        catch (DecimalException)
        {
            result = default;
            return false;
        }
    }

    /// <summary>Parse a PostgreSQL <c>numeric</c>/<c>decimal</c> text value — same grammar as <see cref="Parse"/>.</summary>
    public static BigDecimal FromPG(string input) => Parse(input);

    /// <summary>Parse a wire-form value — tolerates the trailing <c>"…d"</c> self-describing suffix.</summary>
    public static BigDecimal FromWire(string input)
    {
        if (input is null)
        {
            throw new DecimalException(DecimalErrorCode.InvalidInput, "Not a decimal string: null");
        }
        string s = input.Trim();
        if (s.EndsWith("d", StringComparison.Ordinal) || s.EndsWith("D", StringComparison.Ordinal))
        {
            s = s.Substring(0, s.Length - 1);
        }
        return Parse(s);
    }

    /// <summary>
    /// Coerce a <see cref="double"/> through its shortest round-trip string form, so
    /// <c>0.1</c> stays <c>"0.1"</c> — while <c>0.1 + 0.2</c> honestly becomes
    /// <c>"0.30000000000000004"</c>, because the float itself is imprecise.
    /// </summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.NonFinite"/> — NaN/Infinity are outside the domain.</exception>
    public static BigDecimal FromNumber(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new DecimalException(
                DecimalErrorCode.NonFinite,
                $"Decimal cannot represent non-finite number: {value.ToString(CultureInfo.InvariantCulture)}");
        }
        return Parse(value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Coerce a <see cref="BigInteger"/> at the given scale (default 0).</summary>
    public static BigDecimal FromBigInt(BigInteger value, int scale = 0) => new(value, scale);

    // ─── serialization ──────────────────────────────────────────────────────

    /// <summary>Canonical plain decimal string, e.g. <c>-12.3400</c> — scale preserved, invariant culture.</summary>
    public override string ToString()
    {
        bool neg = UnscaledValue.Sign < 0;
        string s = BigInteger.Abs(UnscaledValue).ToString(CultureInfo.InvariantCulture);
        s = s.PadLeft(Scale + 1, '0');
        if (Scale == 0)
        {
            return neg ? "-" + s : s;
        }
        string body = s.Substring(0, s.Length - Scale) + "." + s.Substring(s.Length - Scale);
        return neg ? "-" + body : body;
    }

    /// <summary>PostgreSQL parameter form — plain canonical decimal string, no suffix.</summary>
    public string ToPG() => ToString();

    /// <summary>
    /// Wire form for ext-json: <c>"12.34d"</c> — a self-describing string so the value
    /// survives naive JSON parsing visibly typed and can be revived by schema-aware hydration.
    /// </summary>
    public string ToWire() => ToString() + "d";

    /// <summary>Lossy coercion — may round. Use only for display hints, never for math.</summary>
    public double ToDouble() => double.Parse(ToString(), CultureInfo.InvariantCulture);

    // ─── scale ops ──────────────────────────────────────────────────────────

    /// <summary>
    /// Re-express <paramref name="value"/> at <paramref name="newScale"/>. Growing is exact;
    /// shrinking applies <paramref name="mode"/> (default <see cref="RoundingMode.HalfUp"/>,
    /// matching PostgreSQL <c>round()</c>).
    /// </summary>
    public static BigDecimal Rescale(BigDecimal value, int newScale, RoundingMode mode = RoundingMode.HalfUp) => throw new NotImplementedException();

    /// <summary>Strip trailing fractional zeros — <c>1.230</c> → <c>1.23</c>, <c>12.000</c> → <c>12</c>.</summary>
    public static BigDecimal Normalize(BigDecimal value) => throw new NotImplementedException();

    /// <summary>Round to <paramref name="scale"/> fractional digits (default <see cref="RoundingMode.HalfUp"/>).</summary>
    public static BigDecimal Round(BigDecimal value, int scale, RoundingMode mode = RoundingMode.HalfUp) => throw new NotImplementedException();

    /// <summary>Integer part, toward zero.</summary>
    public static BigDecimal Truncate(BigDecimal value) => throw new NotImplementedException();

    /// <summary>Largest integer <c>&lt;= value</c>.</summary>
    public static BigDecimal Floor(BigDecimal value) => throw new NotImplementedException();

    /// <summary>Smallest integer <c>&gt;= value</c>.</summary>
    public static BigDecimal Ceiling(BigDecimal value) => throw new NotImplementedException();

    // ─── arithmetic ─────────────────────────────────────────────────────────

    /// <summary>Exact addition — result scale is the max of the operand scales.</summary>
    public static BigDecimal Add(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    /// <summary>Exact subtraction — result scale is the max of the operand scales.</summary>
    public static BigDecimal Subtract(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    /// <summary>Exact multiplication — result scale is the sum of the operand scales.</summary>
    public static BigDecimal Multiply(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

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
    public static BigDecimal Negate(BigDecimal value) => throw new NotImplementedException();

    /// <summary>Absolute value — exact, scale-preserving.</summary>
    public static BigDecimal Abs(BigDecimal value) => throw new NotImplementedException();

    /// <summary>
    /// PostgreSQL-faithful result scale for <c>a / b</c> (mirrors <c>select_div_scale</c>):
    /// <c>max(16 − 4·qweight, a.Scale, b.Scale)</c> — 16 significant digits minimum.
    /// Verified live: <c>1/3</c>→20, <c>10/4</c>→16, <c>1.00/8</c>→20, <c>2/1</c>→16, <c>100/3</c>→16.
    /// </summary>
    public static int PgDivScale(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    // ─── comparison ─────────────────────────────────────────────────────────

    /// <summary>
    /// Numeric comparison ignoring scale: <c>Compare(1.0, 1.00) == 0</c>.
    /// Returns exactly -1, 0 or 1.
    /// </summary>
    public static int Compare(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    /// <summary>Numeric comparison ignoring scale — see <see cref="Compare"/>.</summary>
    public int CompareTo(BigDecimal other) => throw new NotImplementedException();

    /// <summary>Numeric equality ignoring scale — <c>1.0</c> equals <c>1.00</c> (matching <see cref="decimal"/> conventions).</summary>
    public bool Equals(BigDecimal other) => throw new NotImplementedException();

    /// <inheritdoc cref="Equals(BigDecimal)"/>
    public override bool Equals(object? obj) => obj is BigDecimal other && Equals(other);

    /// <summary>Scale-blind hash — consistent with <see cref="Equals(BigDecimal)"/>.</summary>
    public override int GetHashCode() => throw new NotImplementedException();

    /// <summary>Exact structural equality — value AND scale must match (<c>StrictEquals(1.0, 1.00)</c> is <c>false</c>).</summary>
    public static bool StrictEquals(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    /// <summary>Sign of the value: exactly -1, 0 or 1.</summary>
    public int Sign => throw new NotImplementedException();

    /// <summary>The numerically smaller value (scale-blind comparison).</summary>
    public static BigDecimal Min(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    /// <summary>The numerically larger value (scale-blind comparison).</summary>
    public static BigDecimal Max(BigDecimal a, BigDecimal b) => throw new NotImplementedException();

    // ─── operators — thin idiomatic surface over the static methods ──────────
    // Division applies the PostgreSQL-faithful automatic scale, exactly like
    // Divide(a, b): (1/3) is 0.33333333333333333333 and carries IsPeriodic.

    /// <summary>Exact addition — see <see cref="Add"/>.</summary>
    public static BigDecimal operator +(BigDecimal a, BigDecimal b) => Add(a, b);

    /// <summary>Exact subtraction — see <see cref="Subtract"/>.</summary>
    public static BigDecimal operator -(BigDecimal a, BigDecimal b) => Subtract(a, b);

    /// <summary>Exact multiplication — see <see cref="Multiply"/>.</summary>
    public static BigDecimal operator *(BigDecimal a, BigDecimal b) => Multiply(a, b);

    /// <summary>Division at the PostgreSQL-faithful automatic scale — see <see cref="Divide(BigDecimal, BigDecimal)"/>.</summary>
    public static BigDecimal operator /(BigDecimal a, BigDecimal b) => Divide(a, b);

    /// <summary>Remainder of truncated division at the common scale — see <see cref="Mod"/>.</summary>
    public static BigDecimal operator %(BigDecimal a, BigDecimal b) => Mod(a, b);

    /// <summary>Sign inversion — see <see cref="Negate"/>.</summary>
    public static BigDecimal operator -(BigDecimal a) => Negate(a);

    /// <summary>Unary plus — identity.</summary>
    public static BigDecimal operator +(BigDecimal a) => a;

    /// <summary>Scale-blind numeric equality — see <see cref="Equals(BigDecimal)"/>.</summary>
    public static bool operator ==(BigDecimal a, BigDecimal b) => a.Equals(b);

    /// <summary>Scale-blind numeric inequality.</summary>
    public static bool operator !=(BigDecimal a, BigDecimal b) => !a.Equals(b);

    /// <summary>Scale-blind numeric comparison.</summary>
    public static bool operator <(BigDecimal a, BigDecimal b) => Compare(a, b) < 0;

    /// <summary>Scale-blind numeric comparison.</summary>
    public static bool operator >(BigDecimal a, BigDecimal b) => Compare(a, b) > 0;

    /// <summary>Scale-blind numeric comparison.</summary>
    public static bool operator <=(BigDecimal a, BigDecimal b) => Compare(a, b) <= 0;

    /// <summary>Scale-blind numeric comparison.</summary>
    public static bool operator >=(BigDecimal a, BigDecimal b) => Compare(a, b) >= 0;
}
