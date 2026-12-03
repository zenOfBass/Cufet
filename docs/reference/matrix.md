# matrix

## Purpose

A matrix is a rectangular grid of numbers, with exact arithmetic. It comes from the `collections` book.

## Syntax

```
a matrix with ((<number>, …), (<number>, …))
a matrix with <rows> by <columns>
a matrix with <rows> by <columns> filled with <number>
the item at (<row>, <column>) of <matrix>
The item at (<row>, <column>) of <matrix> becomes <number>.
the rows of <matrix>
the columns of <matrix>
cast collections's transpose of (<matrix>)
```

## Semantics

**Needs `Pull a book on collections.`** in scope. None of its words is reserved.

**Numbers only.** Rows written out must all be the same length. `<rows> by <columns>` makes every cell 0, or the value `filled with`. The sizes are whole numbers above zero: refused when written out, and an exception when computed.

**Cells** are `the item at (<row>, <column>)`, counting from 1, read and written. `item <n> of` a matrix is refused. A cell outside the matrix stops the program, naming the bound it crossed.

**Arithmetic**: `+` and `-` work element by element, and need the same rows and columns; `*` between matrices is the matrix product, and needs the left's columns to equal the right's rows. All three can fail, with category `"dimension-mismatch"`, so they must be handled. A matrix times a number, either way round, scales every cell, and cannot fail. `/` between matrices, and `+`, `-` or `/` between a matrix and a number, are refused.

**Shared** when stored, so a function given a matrix changes the caller's. **Printing** gives `matrix((1, 2), (3, 4))`.

## Examples

```cufet
Pull a book on collections.
    Define grid as a matrix with 2 by 3 filled with 0.
    The item at (1, 2) of grid becomes 7.
    State grid.
    State the rows of grid.

    Define m as a matrix with ((1, 2), (3, 4)).
    Define n as a matrix with ((5, 6), (7, 8)).
    State (m * n) but on failure m.
    State m * 2.
    State collections's transpose of (m).
Done.
```
```output
matrix((0, 7, 0), (0, 0, 0))
2
matrix((19, 22), (43, 50))
matrix((2, 4), (6, 8))
matrix((1, 3), (2, 4))
```

Refused: matrix arithmetic not handled.

```cufet-refused
Pull a book on collections.
    Define m as a matrix with ((1, 2), (3, 4)).
    State m + m.
Done.
```

## See also

[collections](collections.md) · [Arithmetic](arithmetic.md) · [Failure](failure.md)
