using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// D-W06 System.Text.Json integration — the cross-language wire contract.
/// Emits the tagged string format <c>"12.3400d"</c> mirroring TS <c>toJSON()</c>
/// verbatim (decimal.ts:56); plain JSON numbers are REJECTED on read — a raw
/// number token is an implicit floating-point path and the library never
/// takes one silently. Scale is part of the value: it round-trips byte-exact.
/// Periodic flag does NOT survive the wire — it is computational metadata,
/// not wire contract, exactly as in TypeScript.
/// </summary>
public class StjConverterTests
{
    private sealed class Holder
    {
        [JsonPropertyName("amount")]
        public BigDecimal Amount { get; set; }
    }

    [Fact]
    public void Serialize_emits_tagged_wire_string_scale_preserved()
    {
        string json = JsonSerializer.Serialize(M.D("12.3400"));
        Assert.Equal("\"12.3400d\"", json);
    }

    [Fact]
    public void Roundtrip_preserves_value_scale_and_sign_byte_exact()
    {
        foreach (string s in new[] { "0", "12.3400", "-0.5", "999999999999999999999999.5", "0.000001", "-123456789012345678901234567890" })
        {
            BigDecimal original = M.D(s);
            string json = JsonSerializer.Serialize(original);
            BigDecimal revived = JsonSerializer.Deserialize<BigDecimal>(json);
            Assert.Equal(original.ToString(), revived.ToString());
            Assert.Equal(original.Scale, revived.Scale);
        }
    }

    [Fact]
    public void Dto_serialization_embeds_the_tagged_value()
    {
        var holder = new Holder { Amount = M.D("42.50") };
        string json = JsonSerializer.Serialize(holder);
        Assert.Equal("{\"amount\":\"42.50d\"}", json);

        Holder? revived = JsonSerializer.Deserialize<Holder>(json);
        Assert.NotNull(revived);
        Assert.Equal("42.50", revived.Amount.ToString());
    }

    [Fact]
    public void Deserialize_plain_json_number_is_rejected_never_silent_loss()
    {
        // 0.1 as a raw JSON number would route through binary float if honoured —
        // the converter refuses the entire token class, by contract
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<BigDecimal>("0.1"));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<BigDecimal>("42"));
    }

    [Fact]
    public void Deserialize_untagged_string_is_rejected_wire_strict()
    {
        // the wire format is tagged — a bare numeric string is malformed wire,
        // not a convenience input
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<BigDecimal>("\"12.34\""));
    }

    [Fact]
    public void Huge_precision_survives_where_json_numbers_would_die()
    {
        // the whole reason the library exists: 30 digits cross the wire untouched
        string json = JsonSerializer.Serialize(M.D("123456789012345678901234567890"));
        BigDecimal revived = JsonSerializer.Deserialize<BigDecimal>(json);
        Assert.Equal("123456789012345678901234567890", revived.ToString());
    }
}
