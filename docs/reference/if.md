# If

## Purpose

`If` runs a statement or a block only when a fact is true, with `Otherwise` for when it is not.

## Syntax

```
If <fact>, <statement>
If <fact>:
    <statements>
Done.
Otherwise if <fact>, <statement>
Otherwise, <statement>
Otherwise:
    <statements>
Done.
```

## Semantics

**`<fact>`** is any expression that gives a `fact`. A number or a text is refused: there is no truthiness.

**A comma** takes one statement on the same line; **a colon** opens a block that `Done.` closes. An arm of either kind may follow an arm of the other.

**`Otherwise if`** and **`Otherwise`** follow on the next lines. The first arm whose fact is true runs, and no other.

**An `If` is a block**, even inline: a variable it defines lasts until its end.

**Narrowing.** A test of a variable narrows it in the arm that follows:

- `x is not void` makes a voidable `x` plain there; `x is void` does the same in `Otherwise`.
- `x is a <type>` narrows a union to that type, and `Otherwise` to what is left, for a closed union. `x is not a <type>` is the other way round.
- A one-line guard that leaves (`If x is void, return 0.`) narrows `x` for the rest of the block.
- Each side of an `and` is checked knowing what the sides before it proved.
- Narrowing belongs to a variable, and ends when the variable is given a value that might not pass the test. Where `x` was tested as a number, `The x becomes x + 1.` keeps it a number and `The x becomes "a".` ends it. A loop that gives it such a value starts without the narrowing, so test inside the loop. To narrow what an expression gives, put it in a variable first, or `Judge` it.

**An arm that can never run**, such as `If n is a text:` on a number, is allowed, and `cufet check` warns about it.

## Examples

```cufet
Define x as 2.
If x is 1, state "one".
Otherwise if x is 2, state "two".
Otherwise, state "other".

If x is greater than 1:
    State "big".
    State "still big".
Done.
```
```output
two
big
still big
```

Narrowing a union and a voidable:

```cufet
Define the (number or text) value as "abc".
If value is a number, state value + 1.
Otherwise, state the length of value.

Define ages as a map with ("ada" : 36).
Define age as the entry for "ada" in ages.
If age is not void, state age + 1.
```
```output
3
37
```

A guard that leaves narrows the rest of the block:

```cufet
Bind number to doubled, given (the voidable number n):
    If n is void, return 0.
    Return n * 2.
Done.
State cast doubled on (21).
```
```output
42
```

Refused: a condition that is not a fact.

```cufet-refused
Define x as 1.
If x, state "yes".
```

## See also

[`Judge`](judge.md) · [`when … otherwise`](when-otherwise.md) · [Comparison](comparison.md) · [Logic and gates](logic-and-gates.md) · [`is a`](is-a.md) · [Voidable values](voidable.md) · [Unions](unions.md)
