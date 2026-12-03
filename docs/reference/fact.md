# fact

## Purpose

`fact` is true or false: what a comparison gives, and what `If`, `While` and `Until` ask for.

## Syntax

```
true
false
the fact <name>
```

## Semantics

**`true`** and **`false`** are reserved words, and the only facts.

**Comparisons** (`is`, `=`, `<`, `is greater than` …), `and`, `or`, `xor`, `not`, `contains`, `has`, `has a key for`, `is a`, the character classes and the path tests all give a fact.

**There is no truthiness.** A number, a text or a voidable is not a fact: `If x,` on a number is refused.

**Printing** gives `true` or `false`. **Converting** a fact to text gives the same words.

**Copied** when stored.

## Examples

```cufet
Define ready as 3 > 2.
State ready.
State not ready.
State ready and (1 = 2).
Define flags as a series of fact with (true, false).
State flags.
```
```output
true
false
false
(true, false)
```

Refused: a number where a fact is asked for.

```cufet-refused
While 1, State "forever".
```

## See also

[Comparison](comparison.md) · [Logic and gates](logic-and-gates.md) · [`If`](if.md) · [`While`](while.md)
