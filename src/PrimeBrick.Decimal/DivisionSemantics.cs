namespace PrimeBrick.Decimal;

/// <summary>
/// Automatic-scale selection semantics for division — the two-semantics world
/// ratified 2026-12-16 after the live PG18 harness exposed the divergence.
///
/// <para><see cref="Exact"/> (the library default, cross-language with
/// <c>@primebrick/decimal</c>): the scale derives from the EXACT base-10000 weight
/// of the true quotient, computed by exact bigint comparisons. Numerically
/// identical results to PostgreSQL — the difference is trailing zeros only.</para>
///
/// <para><see cref="PostgreSql"/>: the verbatim <c>select_div_scale</c> estimation
/// of PostgreSQL — weight/firstdigit of the first nonzero base-10000 group,
/// decrement when fd1 &lt;= fd2, no exact climbing, no zero-dividend shortcut.
/// Byte-exact with what the database itself would produce; use it when app-side
/// computation must mirror DB-side arithmetic exactly.</para>
/// </summary>
public enum DivisionSemantics
{
    /// <summary>Exact quotient weight — the library default, consistent with the
    /// TypeScript reference implementation.</summary>
    Exact = 0,

    /// <summary>PostgreSQL 18 verbatim <c>select_div_scale</c> estimation —
    /// byte-exact database parity.</summary>
    PostgreSql = 1,
}
