# number

## Purpose

`number` is Cufet's one numeric type: an exact decimal, never a binary floating point.

## Syntax

```
42
-7
3.25
6.022e23
1E-9
the number <name>
```

## Semantics

**Exact decimal.** `0.1 + 0.2` is `0.3`, and arithmetic means the same interpreted and compiled. A number holds up to 28 places after the point and 29 digits in all.

**A literal** is digits, an optional fraction, and an optional exponent: `1.5e3` is `1500`. The `e` counts only when a digit, or a sign and a digit, follows it, so `2 * e` reads a variable called `e`. A literal with more places than a number holds rounds, half to even, so `1e-40` is `0`. One larger than the largest number, `79228162514264337593543950335`, is refused. `0755` is seven hundred and fifty-five; a pattern of bits is written `0o755` (see bits).

**Printing** gives the shortest form: `1.5 + 0.5` prints `2`.

**A minus sign** before a number or an expression negates it. Between two values, `-` needs spaces: `a - b` subtracts, and `a-b` is one name.

**Copied** when stored, like every simple value.

**Converting**: `<text> converted to number` is a `voidable number`; `<number> converted to text` is text; `<number> converted to hex` (or `binary`, `octal`) is bits (see `converted to`).

**Reserved:** `number` is a reserved word, and `the number of <series>` counts items.

## Examples

```cufet
State 0.1 + 0.2.
State 1.5 + 0.5.
State 1.5e3.
State 7 / 2.
State -(3 - 10).
```
```output
0.3
2
1500
3.5
7
```

Refused: a number too large to hold.

```cufet-refused
State 100000000000000000000000000000.
```

## See also

[Arithmetic](arithmetic.md) · [Comparison](comparison.md) · [`converted to`](converted-to.md) · [bits](bits.md) · [math](math.md)
