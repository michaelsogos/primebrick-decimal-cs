using System;
using System.Collections.Generic;
using System.Globalization;
using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// D-W06 idiomatic surface — the interfaces .NET developers expect:
/// IComparable (generic + legacy), IParsable/ISpanParsable (net7+ idioms),
/// TryParse never-throws contract. Culture invariance is pinned THROUGH the
/// interface surface — the IFormatProvider parameter exists for the contract
/// but the library never honours machine culture (hard invariant).
/// </summary>
public class InterfaceTests
{
    // ─── TryParse — the idiomatic never-throws pattern ──────────────────────

    [Fact]
    public void TryParse_valid_input_returns_true_and_value()
    {
        bool ok = BigDecimal.TryParse("12.3400", out BigDecimal result);
        Assert.True(ok);
        Assert.Equal("12.3400", result.ToString());
        Assert.Equal(4, result.Scale);
    }

    [Fact]
    public void TryParse_invalid_input_returns_false_never_throws()
    {
        foreach (string bad in new[] { "", "abc", "NaN", "Infinity", "1.2.3", ".", "0x1F", "--5" })
        {
            bool ok = BigDecimal.TryParse(bad, out BigDecimal result);
            Assert.False(ok);
            Assert.Equal(default, result);
        }
    }

    // ─── IComparable — legacy non-generic, for old collections ──────────────

    [Fact]
    public void NonGeneric_icomparable_compares_scale_blind()
    {
        IComparable a = M.D("1.0");
        Assert.Equal(0, a.CompareTo((object)M.D("1.00")));
        Assert.True(a.CompareTo((object)M.D("0.5")) > 0);
        Assert.True(a.CompareTo((object)M.D("2")) < 0);
    }

    [Fact]
    public void NonGeneric_icomparable_null_sorts_last_and_wrong_type_throws()
    {
        IComparable a = M.D("1");
        Assert.Equal(1, a.CompareTo(null));
        Assert.Throws<ArgumentException>(() => a.CompareTo("not a decimal"));
    }

    // ─── the end-user idiomatic scenario: List.Sort just works ──────────────

    [Fact]
    public void List_sort_orders_numerically_scale_blind()
    {
        var values = new List<BigDecimal> { M.D("10"), M.D("0.5"), M.D("2.25"), M.D("-1"), M.D("2.250") };
        values.Sort();
        Assert.Equal(
            new[] { "-1", "0.5", "2.25", "2.250", "10" },
            values.ConvertAll(v => v.ToString()));
    }

    // ─── IParsable / ISpanParsable — net7+ idioms ───────────────────────────

    [Fact]
    public void Iparsable_parse_roundtrips_and_ignores_provider_by_contract()
    {
        // hostile provider: it-IT uses comma decimals — the library must NOT care
        BigDecimal r = BigDecimal.Parse("12.3400", new CultureInfo("it-IT"));
        Assert.Equal("12.3400", r.ToString());
        Assert.Equal(4, r.Scale);
    }

    [Fact]
    public void Iparsable_tryparse_never_throws_even_with_provider()
    {
        bool ok = BigDecimal.TryParse("not-a-number", CultureInfo.InvariantCulture, out BigDecimal result);
        Assert.False(ok);
        Assert.Equal(default, result);
    }

    [Fact]
    public void Ispanparsable_parses_from_span_exactly()
    {
        ReadOnlySpan<char> span = "999999999999999999999999.5".AsSpan();
        BigDecimal r = BigDecimal.Parse(span, CultureInfo.InvariantCulture);
        Assert.Equal("999999999999999999999999.5", r.ToString());

        bool ok = BigDecimal.TryParse("1.2.3".AsSpan(), null, out BigDecimal bad);
        Assert.False(ok);
        Assert.Equal(default, bad);
    }

    [Fact]
    public void Generic_math_entry_point_works_through_static_interface()
    {
        // the generic-math consumption pattern: T.Parse via constrained generic —
        // the whole point of IParsable existing
        static T ParseViaInterface<T>(string s) where T : IParsable<T> => T.Parse(s, null);
        BigDecimal r = ParseViaInterface<BigDecimal>("0.30000000000000004");
        Assert.Equal("0.30000000000000004", r.ToString());
    }
}
