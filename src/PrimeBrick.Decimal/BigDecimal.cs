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
#if NET7_0_OR_GREATER
[System.Text.Json.Serialization.JsonConverter(typeof(BigDecimalJsonConverter))]
#endif
public readonly partial struct BigDecimal : IEquatable<BigDecimal>, IComparable<BigDecimal>
{
    /// <summary>Unscaled integer: <c>value = UnscaledValue × 10^-Scale</c>.</summary>
    public BigInteger UnscaledValue { get; }

    /// <summary>Number of base-10 digits after the decimal point. Always <c>&gt;= 0</c>.</summary>
    public int Scale { get; }

    /// <summary>Provenance flag: a producing operation truncated a non-terminating expansion.</summary>
    public bool IsPeriodic { get; }

    /// <summary>
    /// Create a value from unscaled form. Prefer <see cref="Parse(string)"/>, <see cref="FromPG(string)"/>,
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

    /// <summary>Non-throwing parse — <c>false</c> on any input <see cref="Parse(string)"/> would reject.</summary>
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

    /// <summary>Parse a PostgreSQL <c>numeric</c>/<c>decimal</c> text value — same grammar as <see cref="Parse(string)"/>.</summary>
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
}
