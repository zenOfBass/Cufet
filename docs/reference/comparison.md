# Comparison

## Purpose

Comparisons ask whether two values are equal, or which is larger, and give a `fact`. Each has a symbol form and a word form, and either works anywhere.

## Syntax

| Symbol | Words | Means |
|---|---|---|
| `x = y` | `x is y` | equal |
| | `x is not y`, `x is not equal to y` | not equal |
| `x > y` | `x is greater than y` | greater |
| `x < y` | `x is less than y` | less |
| `x >= y` | `x is y or more`, `x is not less than y` | at least |
| `x <= y` | `x is y or less`, `x is not greater than y` | at most |

## Semantics

**Equality** works on two values of one type: numbers, texts, facts, bits (by value), series (item by item), records (field by field), objects of one type (field by field), failures (message and category). Two values of different types cannot be compared, and is refused. A union may be compared with `is` and `is not` without narrowing.

**Ordering** works on numbers and on bits. Texts cannot be ordered; `sorted` sorts them.

**`=` only compares.** Setting is `becomes`; `x = 5.` as a statement is refused, pointing at it.

**`x is the <name>`** compares with the value of that variable, as `x is <name>` does. **`x is a <type>`** is a type test, not a comparison (see `is a`).

**Not written**: `!=`, and the other ways English has of comparing: `is equal to`, `is more than`, `is at least`, `is at most`, `is no more than`, `or greater`, `or fewer`. Each is refused with the line to write: `is at least 2` with `is 2 or more`.

**Precedence**: comparisons bind tighter than `and`, `xor` and `or`, and looser than arithmetic.

## Examples

```cufet
Define x as 7.
State x = 7.
State x is not 3.
State x is greater than 10.
State x <= 7.
State x is 5 or more.
State "a" is "a".
State a series with (1, 2) = a series with (1, 2).
```
```output
true
true
false
true
true
true
true
```

Refused: values of different types.

```cufet-refused
State 1 = "1".
```

Refused: ordering texts.

```cufet-refused
State "a" < "b".
```

## See also

[Logic and gates](logic-and-gates.md) · [fact](fact.md) · [`is a`](is-a.md) · [`If`](if.md) · [Sorting](sorting.md)
