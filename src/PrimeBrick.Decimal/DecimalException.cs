using System;

namespace PrimeBrick.Decimal;

/// <summary>
/// Stable machine-readable error codes carried by <see cref="DecimalException"/>.
/// Mirrors the cross-language contract of <c>@primebrick/decimal</c> — the same
/// failure produces the same code in every language of the Primebrick fabric.
/// </summary>
public enum DecimalErrorCode
{
    /// <summary>Input is not a decimal string or is of an unsupported type.</summary>
    InvalidInput,

    /// <summary>NaN or Infinity — outside the domain of exact decimal arithmetic.</summary>
    NonFinite,

    /// <summary>Division or modulo by zero.</summary>
    DivisionByZero,

    /// <summary>Scale must be a non-negative integer.</summary>
    InvalidScale,

    /// <summary>Unrecognized rounding mode.</summary>
    InvalidRounding,
}

/// <summary>Errors raised by <see cref="BigDecimal"/> operations.</summary>
public class DecimalException : Exception
{
    /// <summary>The stable machine-readable failure code.</summary>
    public DecimalErrorCode Code { get; }

    /// <summary>Create the exception with its stable code and a human-readable message.</summary>
    public DecimalException(DecimalErrorCode code, string message)
        : base(message)
    {
        Code = code;
    }
}
