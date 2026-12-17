namespace PrimeBrick.Decimal;

/// <summary>
/// Rounding modes for scale-reducing operations, following
/// <c>java.math.BigDecimal</c> / SQL conventions.
/// </summary>
public enum RoundingMode
{
    /// <summary>Away from zero.</summary>
    Up,

    /// <summary>Toward zero (truncation).</summary>
    Down,

    /// <summary>Toward positive infinity.</summary>
    Ceiling,

    /// <summary>Toward negative infinity.</summary>
    Floor,

    /// <summary>Ties away from zero — PostgreSQL <c>round()</c> behaviour. The default everywhere in this library.</summary>
    HalfUp,

    /// <summary>Ties toward zero.</summary>
    HalfDown,

    /// <summary>Ties to an even last digit (banker's rounding).</summary>
    HalfEven,
}
