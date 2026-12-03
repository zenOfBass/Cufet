# Operator overloads

## Purpose

An operator overload gives `+`, `-`, `*` or `/` a meaning for an ordered pair of types.

## Syntax

```
Bind overloading <operator>, given (the lhs is a <type>, the rhs is a <type>):
    <statements>
Done.
Bind overloading <operator>, given (the lhs is a <type>, the rhs is a <type>), <expression>.
```

## Semantics

**`<operator>`** is `+`, `-`, `*` or `/`. Comparisons and `is` keep one meaning everywhere and cannot be overloaded.

**The two types are an ordered pair**: `vec2 * number` and `number * vec2` are two overloads, each written when it is wanted.

**Any pair may be overloaded** except `number op number` and `bits op bits`, which are built in. `text + text` may be.

**One overload** per operator and ordered pair; a second is refused.

**What it gives back** is whatever its body returns, of any type. It may be fallible (`… or failure` is worked out from its body), and is then handled like any fallible call.

**Where it goes**: at the top level only, not inside an object.

**The parameter names** are the overload's own; `a`, `an` and `the` cannot be names, so `lhs` and `rhs` are usual.

## Examples

```cufet
Define object vec2 with (the number x, the number y).

Bind overloading +, given (the lhs is a vec2, the rhs is a vec2):
    Return a new vec2 { the x lhs's x + rhs's x, the y lhs's y + rhs's y }.
Done.

Bind overloading *, given (the lhs is a vec2, the rhs is a number),
    a new vec2 { the x lhs's x * rhs, the y lhs's y * rhs }.

Define u as a new vec2 { the x 1, the y 2 }.
Define w as a new vec2 { the x 3, the y 4 }.
State u + w.
State u * 3.
```
```output
vec2(x: 4, y: 6)
vec2(x: 3, y: 6)
```

Refused: the other order, with no overload for it.

```cufet-refused
Define object vec2 with (the number x, the number y).
Bind overloading *, given (the lhs is a vec2, the rhs is a number),
    a new vec2 { the x lhs's x * rhs, the y lhs's y * rhs }.
Define u as a new vec2 { the x 1, the y 2 }.
State 3 * u.
```

Refused: overloading numbers.

```cufet-refused
Bind overloading +, given (the lhs is a number, the rhs is a number), 0.
```

## See also

[Arithmetic](arithmetic.md) · [Methods](methods.md) · [Define object](define-object.md) · [`Bind`](bind.md)
