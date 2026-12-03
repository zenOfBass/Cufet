# Arithmetic

## Purpose

`+`, `-`, `*`, `/` and `%` on numbers, with brackets and the usual precedence.

## Syntax

```
<a> + <b>
<a> - <b>
<a> * <b>
<a> / <b>
<a> % <b>
-<a>
(<expression>)
```

## Semantics

**On numbers**, exact decimal: `/` gives the exact quotient, `7 / 2` is `3.5`, and `%` is the remainder. `*`, `/` and `%` bind tighter than `+` and `-`, and brackets group.

**Binary `-` needs spaces**: `a - b` subtracts, and `a-b` is one name. `1-1` subtracts, since a name cannot start with a digit. A minus straight before a value negates it.

**Dividing by zero** raises an exception, `In case of exception` catches it.

**Both sides are numbers.** A text, a fact or a voidable is refused: `+` does not join text, and a voidable needs its `void` case handled first.

**On bits**, `+ - * / %` work with `/` as whole division, and the result takes the left operand's base and width (see bits).

**On matrices**, `+ - *` are matrix arithmetic, which can fail (see matrix).

**For your own types**, `+ - * /` can be given a meaning (see Operator overloads).

`Increment` and `Decrement` add to a number where it is held.

## Examples

```cufet
State 2 + 3 * 4.
State (2 + 3) * 4.
State 7 / 2.
State 7 % 2.
State 1.5 + 0.5.
Define ten as 10.
State ten - 3.
State -ten.
```
```output
14
20
3.5
1
2
7
-10
```

Division by zero:

```cufet
Try to:
    State 1 / 0.
Done.
In case of exception:
    State the message of the exception.
    Suppress the exception.
Done.
```
```output
Division by zero on line 2.
```

Refused: arithmetic on text.

```cufet-refused
State "1" + 1.
```

## See also

[number](number.md) · [bits](bits.md) · [matrix](matrix.md) · [Operator overloads](operator-overloads.md) · [Increment and Decrement](increment-and-decrement.md) · [Comparison](comparison.md)
