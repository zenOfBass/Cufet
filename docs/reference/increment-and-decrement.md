# Increment and Decrement

## Purpose

`Increment` adds to a number where it is held, and `Decrement` subtracts from it.

## Syntax

```
Increment <target> by <amount>.
Decrement <target> by <amount>.
```

## Semantics

`Increment <target> by <amount>.` means `<target> becomes <target> + <amount>.`, and `Decrement` is the same with `-`.

**`<target>`** is a variable, or a field reached with `'s`: `count`, `one's tally`, `player's score`. Anything else, such as `item 1 of xs` or `the score of player`, is refused.

**`<amount>`** is any expression that gives a number.

**Numbers only.** `Increment` on a text is refused; a series grows with `Insert`.

**A permanent variable** is refused, as `becomes` on it is, and so is a permanent field.

## Examples

```cufet
Define count as 0.
Increment count by 5.
Decrement count by 2.
State count.

Define object tally with (the number total):
    Bind void to add, given (the number n):
        Increment one's total by n.
    Done.
Done.
Define t as a new tally { the total 10 }.
Cast t's add on (7).
State t's total.
```
```output
3
17
```

Refused: a text.

```cufet-refused
Define word as "a".
Increment word by 1.
```

Refused: a permanent variable.

```cufet-refused
Define limit as 3 permanently.
Increment limit by 1.
```

## See also

[`becomes`](becomes.md) · [`Insert`](insert.md) · [Arithmetic](arithmetic.md) · [Permanence](permanence.md)
