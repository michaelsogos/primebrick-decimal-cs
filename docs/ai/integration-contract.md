# Integration contract — fabric consumption of BigDecimal (D-W08)

> Canonical upstream truth: `primebrick-v3-fabric-spec` —
> `harness/testee-protocol.md` (tagged descriptor codec) and
> `golden/type-mapping/vectors.json` (surface `type-mapping`, version `1`).
> This document is the C#-side reading of that contract. The executable proof
> lives in `test/PrimeBrick.Decimal.Tests/FabricContractTests.cs` — the fabric
> vectors verbatim, green against the real library.

## The descriptor

```json
{"k":"decimal","v":"12.3400d"}
```

The decimal tagged descriptor carries the **self-describing wire string** —
exactly what `ToWire()` emits and `FromWire()` reads. The convergence is
by design: this library's wire format IS the fabric's decimal representation.

## The three lanes — what the future codec does

| lane | direction | codec step | library primitive | byte contract |
|---|---|---|---|---|
| hydrate | PG → app | numeric text arrives as string | `BigDecimal.FromPG(s)` | scale preserved exactly — `"12.3400"` → scale 4 |
| wire | app ↔ app | descriptor materialization | `FromWire` / `ToWire` | round-trip identity, `"12.3400d"` form |
| param | app → PG | parameter serialization | `value.ToPG()` | plain numeric text — the `d` suffix NEVER reaches the database |

Everything else — serialization framing, descriptor envelope, validation —
belongs to the codec layer (`PrimeBrick.Core` ext-json, main polyglot plan),
never to this library. **The library is the primitive; the codec is the
machinery.** When the codec arrives, its decimal consumption is mechanical
delegation to the four primitives above.

## Non-negotiable facts discovered and ratified

1. **`FromWire` is lenient by design** — TS parity
   (`src/decimal.ts:134`: `fromWire = dec`, *"tolerates the `…d` wire suffix"*).
   The suffix is optional, never required. The fabric collision contract
   (`wire/string-collision-not-decimal` — a string that looks tagged stays a
   string) is enforced **architecturally**: schema-aware hydration invokes the
   wire reader only for `k:"decimal"` descriptors. Do not tighten this library
   unilaterally — a stricter C# reader would diverge the primitives
   cross-language, which is the opposite of what the polyglot program is for.
   Strictness, if ever desired, is a fabric-spec decision affecting every
   language at once.

2. **The plain grammar and the wire grammar are disjoint** — `Parse` rejects
   the tagged form (`"12.3400d"` throws), so the two namespaces cannot
   collide where confusion could actually occur.

3. **The neg vectors are language-idiomatic** — fabric-spec cites the TS
   error prefix `DecimalError:`; the C# contractual surface is
   `DecimalException` (naming ratified in D-W01). The testee protocol itself
   states the runner decides how much of error text is contractual.

4. **Non-finite rejection is total** — `NaN`/`Infinity` throw on every entry
   path (parse, number coercion). There is no way to smuggle them in.

## Vector provenance

The vectors embedded in `FabricContractTests.cs` are verbatim copies from
`golden/type-mapping/vectors.json` version `1` (frozen — additive evolution
only per fabric-spec). If the surface version ever bumps, refreshing the
embedded vectors is a conscious act with a visible diff, not drift.
