# map

## Purpose

A map holds values of one type under keys of one type. It is shared, not copied, when stored.

## Syntax

```
a map with (<key> : <value>, …)
a map from <type> to <type> with (<key> : <value>, …)
a map from <type> to <type>
the entry for <key> in <map>
In <map>, the entry for <key> becomes <value>.
Remove <key> from <map>.
<map> has a key for <key>
<map> has an entry for <key>
the size of <map>
```

## Semantics

**The types** are worked out from the entries, or given with `from … to`. An empty map gives them; `a map` alone is refused.

**Reading** `the entry for <key> in <map>` gives a `voidable` value, since the key may be missing. It is also written `from <map>, the entry for <key>`.

**Changing**: `In <map>, the entry for <key> becomes <value>.` adds the key or replaces its value. `Remove <key> from <map>.` takes it out.

**Asking**: `has a key for` is true when the key is there; `has an entry for` is true only when its value is there and not `void`. `the size of` counts the keys.

**Order.** `For each` gives the entries, as a `mapping` (`the key of`, `the value of`), in the order each key was first added. A removed key leaves the rest in order; a new one goes on the end.

**Keys** may be a number, a text, a fact, bits, a record of those as deep as you like, or a voidable or closed union of them. A record key is compared by its contents, in any field order; bits by value, so `0xA` finds what `0b1010` stored. A series, a map, an object, a matrix, an open union, or a record holding one cannot be a key, since it could change after being used as one.

**Values may be voidable**: `a map from text to voidable number`. A lookup is still one voidable, so `void` may mean the key is missing or its value is `void`, and `has a key for` tells them apart.

**Shared**, like a series: a map passed to a function can be changed by it.

**Printing** gives `map {a: 1, b: 2}`.

## Examples

```cufet
Define ages as a map with ("alice" : 30, "bob" : 25).
In ages, the entry for "carol" becomes 41.
Remove "bob" from ages.
State the size of ages.
State the entry for "alice" in ages but void is 0.
State the entry for "zed" in ages but void is 0.
State ages has a key for "bob".
For each pair in ages, state "{the key of pair}: {the value of pair}".
```
```output
2
30
0
false
alice: 30
carol: 41
```

A record as a key:

```cufet
Define grid as a map from record like (number, number) to text.
In grid, the entry for a record with (2, 3) becomes "treasure".
State the entry for a record with (2, 3) in grid but void is "-".
```
```output
treasure
```

Refused: a series as a key.

```cufet-refused
Define m as a map from series of number to text.
```

## See also

[`For each`](for-each.md) · [`Remove`](remove.md) · [`becomes`](becomes.md) · [Voidable values](voidable.md) · [catalogue and atlas](catalogue-and-atlas.md) · [set](set.md)
