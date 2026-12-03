# math

## Purpose

The `math` book: square roots, logarithms, powers, rounding, and the constants π and e, all in exact decimal.

## Syntax

```
Pull a book on math.
    math's <function> of (<number>)
    math's pi
    math's e
Done.
```

## Semantics

**Members**: `square-root`, `log`, `exp`, `power`, `floor`, `ceiling`, `round`, `absolute-value`, and the constants `pi` and `e`.

**Calling one**: `math's square-root of (16)`, as a value. `power` takes two numbers: `math's power of (2, 10)`.

**Exact decimal throughout.** The whole book is written in Cufet, and nothing in it touches a binary floating point: the square root is Newton–Raphson on the decimal, and `log` and `exp` reduce their argument and sum a series. `pi` and `e` are correct to 28 places. Both backends run the same algorithm on the same arithmetic, so they give the same answer.

**No answer is `void`**: `math's square-root of (-4)` and `math's log of (0)` are `void`, so those members give a `voidable number`.

**`power`** is exact for a whole exponent, which is the only kind a negative base accepts.

## Examples

```cufet
Pull a book on math.
    State math's square-root of (144) but void is 0.
    State math's absolute-value of (0 - 7).
    State math's power of (2, 10) but void is 0.
    State math's floor of (2.7).
    State math's round of (2.5).
    State math's pi.
Done.
```
```output
12
7
1024
2
3
3.1415926535897932384626433833
```

Refused: `math` without its pull.

```cufet-refused
State math's pi.
```

## See also

[Pull](pull.md) · [number](number.md) · [Arithmetic](arithmetic.md)
