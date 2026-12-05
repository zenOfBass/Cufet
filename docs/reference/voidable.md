# Voidable values

## Purpose

Cufet has no null. `void` is a value meaning nothing, and a `voidable <type>` is a value of that type or `void`.

## Syntax

```
void
voidable <type>
(<type> or void)
<value> is void
<value> is not void
<voidable> but void is <default>
```

## Semantics

**Where `void` comes from**: a map lookup that misses, `unbury` on a spent stash, `read a line` at the end of input, a channel's delivery once it is closed, `converted to number` on text that is not a number, and anything written `void`.

**`voidable <type>`** and `(<type> or void)` are the same type.

**One way only.** A `<type>` goes wherever a `voidable <type>` does, but not the other way: the `void` case is handled first. Using a voidable as its plain type (adding it, giving it to a plain variable, using it as a condition) is refused.

**Handling it**:

- `<voidable> but void is <default>` gives the value, or the default when it is `void`. The default must fit the type.
- `If x is not void` narrows `x` to its plain type in the arm, and `If x is void` in `Otherwise`. A guard that leaves, `If x is void, return …`, narrows the rest of the block.
- `Judge` with `A <type>` and `A void` arms covers it.

**A voidable `void`** is always `void`: on a `map from text to void`, `the entry for "a"` is `void` whether `"a"` is there or not (`has a key for` tells them apart).

**Narrowing belongs to a variable.** To narrow what an expression gives, such as a map lookup, put it in a variable first.

**Printing** `void` gives `void`.

## Examples

```cufet
Define ages as a map with ("ada" : 36).
Define age as the entry for "ada" in ages.
If age is not void, state age + 1.

State (the entry for "bo" in ages) but void is 0.

Define n as "42" converted to number.
Define m as "abc" converted to number.
State (n but void is 0) + (m but void is 0).
```
```output
37
0
42
```

Refused: a voidable used as a number.

```cufet-refused
Define ages as a map with ("ada" : 36).
State (the entry for "ada" in ages) + 1.
```

## See also

[`but void is`](but-void-is.md) · [`If`](if.md) · [`Judge`](judge.md) · [Unions](unions.md) · [map](map.md)
