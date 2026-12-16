namespace PrimeBrick.Decimal;

public readonly partial struct BigDecimal
{
    // ─── operators — thin idiomatic surface over the static methods ──────────
    // Division applies the PostgreSQL-faithful automatic scale, exactly like
    // Divide(a, b): (1/3) is 0.33333333333333333333 and carries IsPeriodic.

    /// <summary>Exact addition — see <see cref="Add"/>.</summary>
    public static BigDecimal operator +(BigDecimal a, BigDecimal b) => Add(a, b);

    /// <summary>Exact subtraction — see <see cref="Subtract"/>.</summary>
    public static BigDecimal operator -(BigDecimal a, BigDecimal b) => Subtract(a, b);

    /// <summary>Exact multiplication — see <see cref="Multiply"/>.</summary>
    public static BigDecimal operator *(BigDecimal a, BigDecimal b) => Multiply(a, b);

    /// <summary>Division at the PostgreSQL-faithful automatic scale — see <see cref="Divide(BigDecimal, BigDecimal)"/>.</summary>
    public static BigDecimal operator /(BigDecimal a, BigDecimal b) => Divide(a, b);

    /// <summary>Remainder of truncated division at the common scale — see <see cref="Mod"/>.</summary>
    public static BigDecimal operator %(BigDecimal a, BigDecimal b) => Mod(a, b);

    /// <summary>Sign inversion — see <see cref="Negate"/>.</summary>
    public static BigDecimal operator -(BigDecimal a) => Negate(a);

    /// <summary>Unary plus — identity.</summary>
    public static BigDecimal operator +(BigDecimal a) => a;

    /// <summary>Scale-blind numeric equality — see <see cref="Equals(BigDecimal)"/>.</summary>
    public static bool operator ==(BigDecimal a, BigDecimal b) => a.Equals(b);

    /// <summary>Scale-blind numeric inequality.</summary>
    public static bool operator !=(BigDecimal a, BigDecimal b) => !a.Equals(b);

    /// <summary>Scale-blind numeric comparison.</summary>
    public static bool operator <(BigDecimal a, BigDecimal b) => Compare(a, b) < 0;

    /// <summary>Scale-blind numeric comparison.</summary>
    public static bool operator >(BigDecimal a, BigDecimal b) => Compare(a, b) > 0;

    /// <summary>Scale-blind numeric comparison.</summary>
    public static bool operator <=(BigDecimal a, BigDecimal b) => Compare(a, b) <= 0;

    /// <summary>Scale-blind numeric comparison.</summary>
    public static bool operator >=(BigDecimal a, BigDecimal b) => Compare(a, b) >= 0;
}
