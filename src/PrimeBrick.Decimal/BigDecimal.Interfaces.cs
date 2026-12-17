using System;

namespace PrimeBrick.Decimal;

/// <summary>
/// Idiomatic .NET interface surface (D-W06). Culture invariance is contractual:
/// every <c>IFormatProvider</c> parameter exists to satisfy the platform contracts
/// and is deliberately IGNORED — the library never honours machine culture, in
/// parsing as in formatting, on every target framework.
/// </summary>
#if NET7_0_OR_GREATER
public readonly partial struct BigDecimal : IComparable, IParsable<BigDecimal>, ISpanParsable<BigDecimal>
#else
public readonly partial struct BigDecimal : IComparable
#endif
{
    // ─── IComparable (legacy non-generic — ArrayList, DataTable, old collections) ─

    /// <summary>Scale-blind comparison through the legacy non-generic interface.
    /// Null sorts after any value (returns 1); any other type is an
    /// <see cref="ArgumentException"/> — the .NET convention.</summary>
    /// <exception cref="ArgumentException">The comparand is not a <see cref="BigDecimal"/>.</exception>
    int IComparable.CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }
        if (obj is BigDecimal other)
        {
            return Compare(this, other);
        }
        throw new ArgumentException($"Object must be of type {nameof(BigDecimal)}", nameof(obj));
    }

#if NET7_0_OR_GREATER
    // ─── IParsable / ISpanParsable — net7+ idioms (generic math, framework parsing) ─

    /// <summary>Parse through the <see cref="IParsable{TSelf}"/> contract. The
    /// <paramref name="provider"/> is IGNORED by contract — the grammar is
    /// culture-invariant always (<c>.</c> decimal separator, never machine culture).</summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.InvalidInput"/>.</exception>
    public static BigDecimal Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <summary>Non-throwing parse through the <see cref="IParsable{TSelf}"/> contract —
    /// <c>false</c> on null, empty, or malformed input; never throws. The
    /// <paramref name="provider"/> is ignored by contract.</summary>
    public static bool TryParse(string? s, IFormatProvider? provider, out BigDecimal result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s, out result);
    }

    /// <summary>Parse through the <see cref="ISpanParsable{TSelf}"/> contract —
    /// same exact grammar, same culture invariance. The span is materialized once:
    /// exactness first, allocation honesty over micro-optimization.</summary>
    /// <exception cref="DecimalException"><see cref="DecimalErrorCode.InvalidInput"/>.</exception>
    public static BigDecimal Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => Parse(s.ToString());

    /// <summary>Non-throwing span parse through the <see cref="ISpanParsable{TSelf}"/>
    /// contract — <c>false</c> on empty or malformed input; never throws.</summary>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out BigDecimal result)
    {
        if (s.IsEmpty)
        {
            result = default;
            return false;
        }
        return TryParse(s.ToString(), out result);
    }
#endif
}
