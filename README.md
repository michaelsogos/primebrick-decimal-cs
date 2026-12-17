# PrimeBrick.Decimal

**Arbitrary-precision base-10 decimal arithmetic with PostgreSQL `numeric` parity — the BigDecimal .NET never shipped.**

```csharp
using PrimeBrick.Decimal;

var third = BigDecimal.One / BigDecimal.Parse("3");
// 0.33333333333333333333 — digit-for-digit what PostgreSQL computes.
// third.IsPeriodic is true: the library tells you when it approximates.
// Java's BigDecimal throws on this operation. .NET's decimal can't hold the truth.
```

## Why this library exists

The .NET BCL has never shipped an arbitrary-precision decimal — Microsoft closed the request as *not planned* three times (dotnet/runtime#83907, #118134, #20681). The consequences are embarrassing and real:

- `decimal` caps at ~29 significant digits — **SQL Server's own `decimal(38)` cannot be read losslessly by .NET's own runtime**;
- PostgreSQL `numeric` holds up to 131072 digits before and 16383 after the decimal point — nothing in the BCL round-trips it;
- `double` is binary: `0.1 + 0.2` is not `0.3`, and money deserves better;
- third-party options are dormant or carry a general-purpose floating-decimal semantics that is not what a database means.

`PrimeBrick.Decimal` fills the gap with the only in-memory form that round-trips PostgreSQL `numeric` exactly: an **unscaled `BigInteger` plus an integer scale** — Java `BigDecimal` semantics — as an immutable `readonly struct` with **zero runtime dependencies** (BCL only, forever).

## The guarantees

| guarantee | what it means |
|---|---|
| **PostgreSQL parity** | division applies PG's `select_div_scale` semantics verbatim — opt-in `DivisionSemantics.PostgreSql` produces byte-identical results to the database, verified live against PostgreSQL 18 on every CI run (699-case matrix, not frozen goldens) |
| **exact arithmetic** | `+`, `-`, `*`, comparison are pure bigint ALU operations — no rounding, ever |
| **scale is part of the value** | `12.3400 ≠ 12.34` structurally — trailing zeros survive parse → compute → serialize byte-exactly; `Equals` stays scale-blind numeric (System.Decimal idiom), `StrictEquals` is structural |
| **float honesty** | `FromNumber(0.1 + 0.2)` is `"0.30000000000000004"` — the library never lies about what a float actually is; shortest round-trip conversion, documented lossy path |
| **periodic honesty** | non-terminating divisions are truncated at the correct scale **and flagged** — `IsPeriodic` propagates through arithmetic, so an approximated value can never masquerade as exact |
| **culture invariant** | `.` is the decimal separator always — hostile thread cultures cannot corrupt parsing or formatting |
| **invariant domain** | `NaN`/`Infinity` are outside the domain: construction throws, there is no way to smuggle non-finite values |

## Quickstart

```csharp
using PrimeBrick.Decimal;

// parsing — the exact grammar: leading/trailing dot forms, exponents, signs
var price = BigDecimal.Parse("1234.50");
var tiny  = BigDecimal.Parse(".001");
var big   = BigDecimal.Parse("123456789012345678901234567890");  // 30 digits — int64 dies at 19

// exact arithmetic — scale-preserving by construction
var subtotal = BigDecimal.Parse("2.50") - BigDecimal.Parse("0.5");   // 2.00 — not 2.0
var product  = price * BigDecimal.Parse("3");                        // 3703.50

// division — two semantics, one honest default
var exact = price / 3m.ToBigDecimal();                               // exact quotient weight — the cross-language default
var pg    = BigDecimal.Divide(price, BigDecimal.Parse("3"),
                              DivisionSemantics.PostgreSql);         // verbatim select_div_scale — byte-exact with the database

// rounding — 7 SQL-convention modes, exact half comparison, never float
var rounded = BigDecimal.Round(price / 3m.ToBigDecimal(), 2, RoundingMode.HalfEven);

// comparisons and operators — the surface you expect
bool same = BigDecimal.Parse("1.0") == BigDecimal.Parse("1.00");     // true — scale-blind
var list  = new List<BigDecimal> { price, tiny, big };
list.Sort();                                                          // just works

// System.Text.Json — automatic, tagged wire format, numbers rejected by design
string json = JsonSerializer.Serialize(invoice);   // {"Amount":"1234.50d",...}
```

### Parsing PostgreSQL values

```csharp
var fromDb   = BigDecimal.FromPG(reader.GetString(ordinal));   // scale preserved byte-exactly
var wire     = BigDecimal.FromWire("1234.50d");                // tagged self-describing format
string forDb = value.ToPG();                                   // plain numeric text for parameters
string wire  = value.ToWire();                                 // "1234.50d"
```

## The division contract — read this once

Division is the one operation where mathematics forces a choice: `1/3` never terminates. This library is the only .NET implementation offering both honest answers:

- **`DivisionSemantics.Exact`** (default, operator `/`): the scale derives from the *exact* base-10000 weight of the true quotient — cross-language consistent with the TypeScript sibling `@primebrick/decimal`.
- **`DivisionSemantics.PostgreSql`**: the verbatim `select_div_scale` estimation of PostgreSQL 18 — byte-identical to what the database itself produces, including its edge cases (`3/3` → scale 20, `0/anything` → the estimated scale, never zero-scale).

Both always produce **the same number** — they differ in trailing zeros only, never in significant digits. Explicit-scale division is identical in both worlds.

## Platform support

| target | notes |
|---|---|
| **net10.0** | full surface: `IParsable`/`ISpanParsable`, System.Text.Json converter |
| **netstandard2.0** | complete arithmetic core — the STJ converter is excluded *by design*: System.Text.Json is not BCL there and the zero-dependency invariant is not negotiable. `ToWire()`/`FromWire()` cover the same contract manually |

## Verification you can reproduce

The library is tested against **PostgreSQL itself, live** — not frozen expectations: a 699-case matrix asks the database to compute each operation and compares byte-exactly (`SELECT (a::numeric OP b::numeric)::text`). Same oracle in CI (`postgres:18.4` service container), same oracle on your machine:

```bash
docker run -d --name primebrick-decimal-pg -e POSTGRES_PASSWORD=postgres postgres:18.4
# then run the suite — see AGENTS.md for the canonical container commands
dotnet test   # 821+ tests: matrix, unit, live PG parity
```

## License

MIT — © 2026 Michael Sogos. Part of the Primebrick polyglot fabric; the TypeScript sibling is [`@primebrick/decimal`](https://github.com/michaelsogos/primebrick-decimal).
