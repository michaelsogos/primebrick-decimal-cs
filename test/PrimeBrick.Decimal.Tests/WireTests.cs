using Xunit;

namespace PrimeBrick.Decimal.Tests;

/// <summary>
/// Wire format — 1:1 port of the TS matrix section. The JSON.stringify object-shape
/// case (`{"v":"12.34d"}`) is deferred to the STJ converter surface (D-W06) — the
/// wire string semantics themselves are fully covered here.
/// </summary>
public class WireTests
{
    [Fact]
    public void ToWire_emits_self_describing_d_form()
    {
        Assert.Equal("2.2d", M.D("2.2").ToWire());
        Assert.Equal("0.5d", BigDecimal.FromWire("0.5").ToWire());
    }

    [Fact]
    public void FromWire_accepts_suffixed_and_plain_forms()
    {
        Assert.Equal("2.2", BigDecimal.FromWire("2.2d").ToString());
        Assert.Equal("2.2", BigDecimal.FromWire("2.2").ToString());
    }
}
