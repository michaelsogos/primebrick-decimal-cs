using System.Globalization;
using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// Culture invariance proof (risk R-DEC3): parse/serialize never depends on the
/// machine culture — the decimal separator is always "." even on European locales.
/// Culture is thread-local; the test restores it in finally so xunit parallelism
/// is never contaminated.
/// </summary>
public class CultureInvarianceTests
{
    [Fact]
    public void Parse_and_serialize_are_culture_invariant()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            // it-IT uses "," as the decimal separator — the hostile case
            CultureInfo.CurrentCulture = new CultureInfo("it-IT");
            BigDecimal d = BigDecimal.Parse("12.3400");
            Assert.Equal("12.3400", d.ToString());
            Assert.Equal("0.5", BigDecimal.Parse(".5").ToString());
            Assert.Equal("12.3400d", d.ToWire());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
