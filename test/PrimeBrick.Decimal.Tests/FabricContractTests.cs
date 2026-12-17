using System;
using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// D-W08 — the integration contract, executed.
/// These are the <c>decimal</c> vectors of the language-neutral fabric-spec
/// type-mapping surface, verbatim from
/// <c>primebrick-v3-fabric-spec/golden/type-mapping/vectors.json</c>
/// (surface <c>type-mapping</c>, version <c>1</c> — frozen, additive evolution only).
/// They encode how a fabric codec materializes decimal values across the three
/// lanes: hydrate (PG → app), param (app → PG), wire (self-describing) — plus
/// the non-finite rejection contract.
///
/// The library-boundary truth: every lane transformation is a composition of
/// the public surface (<c>FromPG</c>/<c>FromWire</c>/<c>ToPG</c>/<c>ToWire</c>).
/// When PrimeBrick.Core's ext-json codec arrives (main polyglot plan), its
/// decimal consumption is mechanical — this suite is the proof that the
/// primitive it will delegate to already satisfies the contract byte-for-byte.
///
/// The neg vector error prefix is TS-named (<c>DecimalError:</c>); the protocol
/// itself states the runner decides how much of error text is contractual.
/// The C# contractual surface is <see cref="DecimalException"/> — idiomatic
/// naming ratified in D-W01.
/// </summary>
public class FabricContractTests
{
    // ── hydrate lane — PG numeric text materializes into the decimal descriptor,
    //    scale preserved byte-exactly ─────────────────────────────────────────

    [Fact]
    public void Vector_Hydrate_DecimalScale()
    {
        // {"id":"hydrate/decimal-scale","pg_type":"numeric",
        //  "input":{"k":"string","v":"12.3400"},
        //  "expect":{"k":"decimal","v":"12.3400d"}}
        var materialized = BigDecimal.FromPG("12.3400");
        Assert.Equal("12.3400d", materialized.ToWire());
        Assert.Equal(4, materialized.Scale);
    }

    [Fact]
    public void Vector_Hydrate_NumericArrayDecimal()
    {
        // {"id":"hydrate/numeric-array-decimal","pg_type":"numeric[]",
        //  "input":["1.10","900719925474099312345.123"] —
        //  the second value is a 21-digit integer part: int64 dies at 19,
        //  System.Decimal dies at 28-29 total digits. BigDecimal must carry it.}
        var small = BigDecimal.FromPG("1.10");
        var huge = BigDecimal.FromPG("900719925474099312345.123");
        Assert.Equal("1.10d", small.ToWire());
        Assert.Equal("900719925474099312345.123d", huge.ToWire());
    }

    // ── param lane — the decimal value strips back to plain PG numeric text.
    //    The self-describing 'd' suffix never reaches the database. ───────────

    [Fact]
    public void Vector_Param_DecimalScale()
    {
        // {"id":"param/decimal-scale","pg_type":"numeric",
        //  "input":{"k":"decimal","v":"12.3400d"},
        //  "expect":{"k":"string","v":"12.3400"}}
        var value = BigDecimal.FromWire("12.3400d");
        Assert.Equal("12.3400", value.ToPG());
    }

    [Fact]
    public void Vector_Param_NumericArrayDecimal()
    {
        // {"id":"param/numeric-array-decimal","pg_type":"numeric[]",
        //  "input":["1.10d"],"expect":["1.10"]}
        Assert.Equal("1.10", BigDecimal.FromWire("1.10d").ToPG());
    }

    // ── wire lane — self-describing round-trip identity, and the collision
    //    contract: the tagged form must be OUTSIDE the plain numeric grammar,
    //    so a string that looks tagged can never silently become a decimal. ──

    [Fact]
    public void Vector_Wire_DecimalSelfDescribing()
    {
        // {"id":"wire/decimal-self-describing",
        //  "input":{"k":"decimal","v":"12.3400d"},"expect":{"k":"string","v":"12.3400d"}}
        var value = BigDecimal.FromWire("12.3400d");
        Assert.Equal("12.3400d", value.ToWire());
    }

    [Fact]
    public void Vector_Wire_StringCollisionNotDecimal()
    {
        // {"id":"wire/string-collision-not-decimal",
        //  "input":{"k":"string","v":"12.3400d"},"expect":{"k":"string","v":"12.3400d"}}
        // The collision protection in the fabric is ARCHITECTURAL, not
        // grammatical: schema-aware hydration invokes the wire reader only for
        // k:"decimal" descriptors — a plain string is never fed to it. In C#
        // static typing makes this stronger still (a string can never BE a
        // BigDecimal).
        //
        // The enforceable library-boundary half of the contract: the tagged
        // form is NOT valid plain numeric grammar, so the namespaces are
        // disjoint where confusion could actually occur —
        Assert.Throws<DecimalException>(() => BigDecimal.Parse("12.3400d"));
        //
        // — while the wire reader is lenient BY DESIGN, faithful to the TS
        // reference (src/decimal.ts:134 `fromWire = dec`, "tolerates the …d
        // wire suffix"): the suffix is optional, never required. Tightening
        // only the C# side would diverge the primitives cross-language —
        // the opposite of what the polyglot program exists for.
        var lenient = BigDecimal.FromWire("12.3400");
        Assert.Equal(BigDecimal.Parse("12.3400"), lenient);
    }

    // ── neg — non-finite values are outside the domain, in every language ────

    [Fact]
    public void Vector_Neg_DecimalNaN()
    {
        // {"id":"neg/decimal-nan","input":"NaN"} — TS prefix "DecimalError: …",
        // C# contractual surface: DecimalException (see class doc).
        Assert.Throws<DecimalException>(() => BigDecimal.Parse("NaN"));
        Assert.Throws<DecimalException>(() => BigDecimal.FromNumber(double.NaN));
    }

    [Fact]
    public void Vector_Neg_DecimalInfinity()
    {
        // {"id":"neg/decimal-infinity","input":"Infinity"}
        Assert.Throws<DecimalException>(() => BigDecimal.Parse("Infinity"));
        Assert.Throws<DecimalException>(() => BigDecimal.FromNumber(double.PositiveInfinity));
        Assert.Throws<DecimalException>(() => BigDecimal.FromNumber(double.NegativeInfinity));
    }
}
