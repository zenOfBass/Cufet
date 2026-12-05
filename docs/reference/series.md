# series

## Purpose

A series is an ordered list of values of one type. It is shared, not copied, when stored.

## Syntax

```
a series with (<value>, …)
a series of <type> with (<value>, …)
a series of <type>
a series of records like (<field>, …)
the series of <type> <name>
```

## Semantics

**The type** is worked out from the items, or given after `of`. An empty series says its type: `a series of number`. A series of records gives the shape with `like (…)`.

**Positions** count from 1. `item <n> of s`, `the first of s` (through `the tenth of`) and `the last of s` read one; a position past the end stops the program. `the number of s` counts the items.

**Changing it**: `Insert` (at the end, the start, or after an item), `Remove` (by position or value), and `Item <n> of s becomes <value>.`. A change to a computed series, such as `(s sorted)`, is lost without a word.

**Shared.** A series stored in another variable, a field, an argument or another series is the same series: a change through one is seen through all. `becomes` on a variable points it at another series, and leaves the old one to the other variables.

**What is taken out** goes by its own type: a record or an object is a copy, and a series inside a series is shared.

**Equality** compares the items in order.

**Printing** gives the items in brackets: `(1, 2, 3)`.

**Its lifetime** is the region it was made in (see Regions).

## Examples

```cufet
Define scores as a series with (90, 85, 70).
State the first of scores.
State item 2 of scores.
State the number of scores.
Item 3 of scores becomes 75.
State scores.

Define same as scores.
Insert 60 into same.
State the last of scores.
```
```output
90
85
3
(90, 85, 75)
60
```

Records in a series are copies when taken out:

```cufet
Define deck as a series of records like (the text suit) with (a record with (the suit "Clubs")).
Define card as item 1 of deck.
The suit of card becomes "Spades".
State the suit of item 1 of deck.
```
```output
Clubs
```

Refused: an empty series with no type.

```cufet-refused
Define empty as a series.
```

## See also

[`Insert`](insert.md) · [`Remove`](remove.md) · [`For each`](for-each.md) · [range](range.md) · [Sorting](sorting.md) · [Access](access.md) · [catalogue and atlas](catalogue-and-atlas.md) · [Regions](regions.md)
