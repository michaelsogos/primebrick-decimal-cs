#if NET7_0_OR_GREATER
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PrimeBrick.Decimal;

/// <summary>
/// System.Text.Json integration — the cross-language wire contract. Emits the
/// tagged string format <c>"12.3400d"</c>, mirroring TypeScript <c>toJSON()</c>
/// verbatim; reads require the same tagged string token.
///
/// Plain JSON numbers are REJECTED on read: a raw number token is an implicit
/// floating-point path and this library never takes one silently. Untagged
/// strings are malformed wire and equally refused.
///
/// netstandard2.0 consumers: this converter does not exist there by design —
/// System.Text.Json is not part of netstandard2.0's BCL and the library's
/// zero-runtime-dependency invariant is not negotiable. Use <c>ToWire()</c>/
/// <c>FromWire()</c> manually on legacy targets.
/// </summary>
public sealed class BigDecimalJsonConverter : JsonConverter<BigDecimal>
{
    /// <summary>Reads a tagged wire string — every other token class is refused:
    /// numbers are implicit float paths, untagged strings are malformed wire.</summary>
    /// <exception cref="JsonException">The token is not a tagged wire string, or the
    /// payload violates the decimal grammar.</exception>
    public override BigDecimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException(
                $"BigDecimal wire format is a tagged string (\"12.34d\") — token {reader.TokenType} is outside the contract. " +
                "JSON numbers are rejected by design: they are implicit floating-point paths.");
        }
        string? s = reader.GetString();
        if (s is null || !s.EndsWith("d", StringComparison.Ordinal))
        {
            throw new JsonException("BigDecimal wire format requires the tagged string form \"12.34d\" — untagged strings are malformed wire.");
        }
        try
        {
            return BigDecimal.FromWire(s);
        }
        catch (DecimalException e)
        {
            throw new JsonException($"Invalid BigDecimal wire payload: {e.Message}", e);
        }
    }

    /// <summary>Writes the tagged wire string — scale-preserving, byte-exact with
    /// the TypeScript reference serialization.</summary>
    public override void Write(Utf8JsonWriter writer, BigDecimal value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToWire());
    }
}
#endif
