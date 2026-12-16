using System.Collections.Generic;
using System.Numerics;
using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// Parse / serialize matrix — 1:1 port of the TS battle-test
/// (`primebrick-decimal/test/decimal.test.ts` — "fromPG / parsing", "dec() coercion").
/// Every row runs through parse/serialize round-trips exactly as the TS spec.
/// </summary>
public class ParseTests
{
    /// <summary>[input, expectedUnscaledV, expectedScale, expectedString] — the 18 TS rows verbatim.</summary>
    public static IEnumerable<object[]> ParseCases =>
        new List<object[]>
        {
            new object[] { "0", "0", 0, "0" },
            new object[] { "42", "42", 0, "42" },
            new object[] { "-42", "-42", 0, "-42" },
            new object[] { "+42", "42", 0, "42" },
            new object[] { "0.5", "5", 1, "0.5" },
            new object[] { ".5", "5", 1, "0.5" },
            new object[] { "5.", "5", 0, "5" },
            new object[] { "-0.5", "-5", 1, "-0.5" },
            new object[] { "-.5", "-5", 1, "-0.5" },
            new object[] { "12.3400", "123400", 4, "12.3400" },
            new object[] { "0.10", "10", 2, "0.10" },
            new object[] { "9007199254740993", "9007199254740993", 0, "9007199254740993" },
            new object[] { "1234567890.123456789", "1234567890123456789", 9, "1234567890.123456789" },
            new object[] { "1.5e3", "1500", 0, "1500" },
            new object[] { "1.5E+3", "1500", 0, "1500" },
            new object[] { "1e-3", "1", 3, "0.001" },
            new object[] { "-2.5e-2", "-25", 3, "-0.025" },
            new object[] { "000123.4500", "1234500", 4, "123.4500" },
        };

    [Theory]
    [MemberData(nameof(ParseCases))]
    public void Parses_input_into_unscaled_form_and_canonical_string(string input, string expectedV, int expectedScale, string expectedStr)
    {
        BigDecimal d = BigDecimal.FromPG(input);
        Assert.Equal(BigInteger.Parse(expectedV), d.UnscaledValue);
        Assert.Equal(expectedScale, d.Scale);
        Assert.Equal(expectedStr, d.ToString());
        Assert.Equal(expectedStr, d.ToPG());
    }

    /// <summary>The 13 rejection inputs verbatim from the TS matrix.</summary>
    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("0x10")]
    [InlineData("1.2.3")]
    [InlineData("--5")]
    [InlineData("e5")]
    [InlineData("1e")]
    [InlineData(".")]
    [InlineData("-")]
    public void Rejects_invalid_input(string input)
    {
        Assert.Throws<DecimalException>(() => BigDecimal.FromPG(input));
    }

    [Fact]
    public void Rejects_non_finite_numbers()
    {
        Assert.Throws<DecimalException>(() => BigDecimal.FromNumber(double.NaN));
        Assert.Throws<DecimalException>(() => BigDecimal.FromNumber(double.PositiveInfinity));
    }

    /// <summary>Number coercion — shortest round-trip rows verbatim.</summary>
    [Theory]
    [InlineData(0.1, "0.1")]
    [InlineData(0.3, "0.3")]
    [InlineData(1.5, "1.5")]
    [InlineData(-12.25, "-12.25")]
    [InlineData(42.0, "42")]
    [InlineData(1e21, "1000000000000000000000")]
    public void Number_coercion_uses_shortest_roundtrip(double n, string expected)
    {
        Assert.Equal(expected, BigDecimal.FromNumber(n).ToString());
    }

    [Fact]
    public void Bigint_coercion_is_scale_zero()
    {
        BigDecimal d = BigDecimal.FromBigInt(new BigInteger(42));
        Assert.Equal(new BigInteger(42), d.UnscaledValue);
        Assert.Equal(0, d.Scale);
        Assert.Equal("12.345", BigDecimal.FromBigInt(new BigInteger(12345), 3).ToString());
    }

    [Fact]
    public void FromNumber_exposes_float_imprecision_honestly()
    {
        Assert.Equal("0.1", BigDecimal.FromNumber(0.1).ToString());
        // honest: the float itself is imprecise — shortest round-trip shows it
        Assert.Equal("0.30000000000000004", BigDecimal.FromNumber(0.1 + 0.2).ToString());
    }
}
