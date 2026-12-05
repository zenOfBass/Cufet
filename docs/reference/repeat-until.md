# Repeat … Until

## Purpose

`Repeat` runs a block, then checks a fact after it, and goes round again until the fact is true. The body always runs at least once.

## Syntax

```
Repeat:
    <statements>
Until <fact>.
```

## Semantics

**`Until <fact>.`** closes the block in place of `Done.`. The fact is checked after each turn, and the loop ends when it is true.

**The fact cannot read a variable the body defined**: the turn's block has ended by then. Define it before `Repeat:`.

**`Stop.`** and **`Skip.`** work as in `While`. `Skip` goes on to the `Until` check.

**`Until false.`** never ends on its own: the body leaves with `Stop`, a `return` or an `Exit`.

## Examples

```cufet
Define x as 0.
Repeat:
    Increment x by 3.
Until x is 10 or more.
State x.
```
```output
12
```

The body runs once even when the fact is already true:

```cufet
Define tries as 0.
Repeat:
    Increment tries by 1.
Until true.
State tries.
```
```output
1
```

Reading lines until input ends:

```cufet
Repeat:
    Define line as read a line from the input.
    If line is void, stop.
    State line.
Until false.
```

## See also

[`While`](while.md) · [`For each`](for-each.md) · [Input](input.md)
