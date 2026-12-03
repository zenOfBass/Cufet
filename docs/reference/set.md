# set

## Purpose

A set holds each value once: the things you have seen, rather than what each maps to. It comes from the `collections` book.

## Syntax

```
a set of <type>
a set of <type> with (<value>, …)
Insert <value> into <set>.
<set> has <value>
the number of <set>
```

## Semantics

**Needs `Pull a book on collections.`** in scope; outside it, `a set of …` is refused, and `set` is an ordinary word.

**Each value once.** Inserting a value it holds changes nothing, and is not an error.

**Order.** It keeps the order its values were first inserted, on both backends: `For each` and printing follow it.

**What may be a value**, and how values compare, are the rules for a map's keys.

**No positions**: `Insert … after` a set is refused. **No removal.**

**The words it takes**: `the number of`, not `the size of`; `has <value>`, not `has a key for`. Each wrong one is refused, naming the right one.

**Shared** when stored, as a series is. **Printing** gives its values in brackets, as a series does.

## Examples

```cufet
Pull a book on collections.
    Define seen as a set of text with ("zoe", "adam").
    Insert "mira" into seen.
    Insert "zoe" into seen.
    State the number of seen.
    If seen has "adam", state "adam is known".
    State seen.
Done.
```
```output
3
adam is known
(zoe, adam, mira)
```

Refused: `the size of` a set.

```cufet-refused
Pull a book on collections.
    Define seen as a set of text.
    State the size of seen.
Done.
```

## See also

[collections](collections.md) · [map](map.md) · [series](series.md) · [`For each`](for-each.md) · [`Insert`](insert.md)
