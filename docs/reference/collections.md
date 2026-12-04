# collections

## Purpose

The `collections` book: the minimum, maximum, average and unique items of a series, and the `matrix`, `set` and `chase` types.

## Syntax

```
Pull a book on collections.
    collections's minimum of (<series>)
    collections's maximum of (<series>)
    collections's average of (<series>)
    collections's unique of (<series>)
    collections's transpose of (<matrix>)
    a matrix with …
    a set of <type>
    a chase
Done.
```

## Semantics

**`minimum`**, **`maximum`** and **`average`** take a series of numbers, and give a `voidable number`: `void` for an empty series. `average` is exact.

**`unique`** gives a new series with each item once, the first occurrence kept and the order preserved; an empty series gives an empty one.

**`transpose`** gives a new matrix with rows and columns swapped.

**The types** `matrix`, `set` and `chase` exist only where the book is pulled. Outside its block, each word is an ordinary name: writing one as a type, as a parameter's, a field's or an element's, is refused, and so is making one.

## Examples

```cufet
Pull a book on collections.
    Define scores as a series of number with (5, 3, 9, 3).
    State collections's maximum of (scores) but void is 0.
    State collections's average of (scores) but void is 0.
    State collections's unique of (scores).
    State collections's minimum of (a series of number) but void is -1.
Done.
```
```output
9
5
(5, 3, 9)
-1
```

Refused: a set outside the pull.

```cufet-refused
Define seen as a set of text.
```

## See also

[matrix](matrix.md) · [set](set.md) · [chase](chase.md) · [Pull](pull.md) · [series](series.md)
