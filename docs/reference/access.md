# Access

## Purpose

Reading a part of a value: a field (`'s`, `the … of`), an item of a series by position, an entry of a map, a cell of a matrix.

## Syntax

```
<value>'s <field>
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

**`'s`** reads a field of anything that has named ones: an object, `car's make`; a record, `plan's row`; a failure or an exception, `the failure's message`; a map loop's pair, `pair's key`. On an object it also reaches a getter or a method, and on a book its members.

**`the <field> of <value>`** reads the same fields, and chains: `the make of the spare of car`. `the length of`, `the size of`, `the rows of`, `the columns of` and `the width of` measure a value that has no fields, so they have no `'s` form; on any other type the word is that value's field.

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

Refused: `'s` on a value with no fields. A text's length is `the length of word`.

```cufet-refused
Define word as "hello".
State word's length.
```

## See also

[object](object.md) · [record](record.md) · [series](series.md) · [map](map.md) · [matrix](matrix.md) · [`becomes`](becomes.md) · [Getters and setters](getters-and-setters.md)
