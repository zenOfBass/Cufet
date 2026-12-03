# Access

## Purpose

Reading a part of a value: an object's field (`'s`, `the … of`), an item of a series by position, an entry of a map, a cell of a matrix.

## Syntax

```
<object>'s <field>
the <field> of <value>
item <n> of <series>
the first of <series>   …   the tenth of <series>
the last of <series>
the entry for <key> in <map>
from <map>, the entry for <key>
the item at (<row>, <column>) of <matrix>
the number of <series>
the size of <map>
the length of <text>
```

## Semantics

**`'s`** reads an object's field, getter or method: `car's make`, `one's items`. It is for objects only; a record's field is `the make of car`.

**`the <field> of <value>`** reads a field of an object or a record, and chains: `the make of the spare of car`. `the length of`, `the size of`, `the rows of`, `the columns of`, `the width of` and `the key of` are decided by the type of what follows; on any other type the word is that value's field.

**`the <ordinal> of`** is always a position, `the first` through `the tenth`, and `the last`. A field named `first` is reached as `x's first`.

**`item <n> of`** reads a position of a series, a chase, or a record's or object's positional fields. `<n>` is any number expression, counting from 1. A position past the end stops the program.

**`the entry for <key> in <map>`** is a `voidable` value. `the item at (r, c) of <matrix>` reads a cell.

**What comes out** goes by its own type: a record or an object is a copy, and a series or a map is shared.

**On a voidable or a union**, access needs it narrowed first.

**The same forms** on the left of `becomes` set the part (see becomes).

## Examples

```cufet
Define object car with (the text make, the series of number trips).
Define c as a new car { the make "Honda", the trips a series of number with (12, 30, 7) }.
State c's make.
State the make of c.
State the second of c's trips.
State item 3 of c's trips.
State the last of the trips of c.
State the number of c's trips.

Define ages as a map with ("ada" : 36).
State the entry for "ada" in ages but void is 0.

Define rec as a record with ("hatchback", the year 2021).
State the first of rec.
State the year of rec.
```
```output
Honda
Honda
30
7
7
3
36
hatchback
2021
```

Refused: `'s` on a record.

```cufet-refused
Define rec as a record with (the year 2021).
State rec's year.
```

## See also

[object](object.md) · [record](record.md) · [series](series.md) · [map](map.md) · [matrix](matrix.md) · [`becomes`](becomes.md) · [Getters and setters](getters-and-setters.md)
