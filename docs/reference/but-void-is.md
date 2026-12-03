# but void is

## Purpose

`but void is` gives a voidable's value, or a default when it is `void`.

## Syntax

```
<voidable> but void is <default>
```

## Semantics

**`<voidable>`** is any expression of a voidable type: a map lookup, `read a line`, `unbury`, a delivery, `converted to number`.

**`<default>`** must fit the voidable's type. The result is the plain type, not voidable.

**Only the needed side runs**: the default is worked out only when the value is `void`.

**Binding**: it binds tighter than `when`, and looser than the expression before it, so `the entry for "a" in ages but void is 0` takes the whole lookup.

**On a value that can never be void**, such as a plain number, it is refused.

## Examples

```cufet
Define ages as a map with ("ada" : 36).
State the entry for "ada" in ages but void is 0.
State the entry for "bo" in ages but void is 0.
State ("abc" converted to number) but void is -1.
Define total as (the entry for "ada" in ages but void is 0) + 1.
State total.
```
```output
36
0
-1
37
```

Refused: a default of another type.

```cufet-refused
Define ages as a map with ("ada" : 36).
State the entry for "bo" in ages but void is "none".
```

## See also

[Voidable values](voidable.md) · [`but on failure` and `or pass the failure off`](but-on-failure.md) · [`when … otherwise`](when-otherwise.md) · [map](map.md)
