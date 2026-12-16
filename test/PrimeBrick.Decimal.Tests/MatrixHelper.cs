namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// Shared matrix helper — the TS matrix writes `add("0.3", "0.6")` because
/// DecimalInput unions strings; C# is statically typed, so rows construct
/// through this single choke point. The coercion under test stays the real
/// <see cref="BigDecimal.Parse"/> — nothing is simulated.
/// </summary>
internal static class M
{
    public static BigDecimal D(string s) => BigDecimal.Parse(s);
}
