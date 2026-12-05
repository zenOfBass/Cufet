# While

## Purpose

`While` repeats a block for as long as a fact is true, checking it before each turn. `Stop` and `Skip` end a loop or its turn.

## Syntax

```
While <fact>, repeat:
    <statements>
Done.
While <fact>, <statement>
Stop.
Skip.
```

## Semantics

**`<fact>`** is worked out before every turn, the first included, so the body may run no times.

**`, repeat:`** opens the block, which `Done.` closes. The inline form takes one statement after the comma.

**`Stop.`** leaves the innermost loop at once. **`Skip.`** goes to its next turn. Both work in every kind of loop, and both are refused outside one.

**Each turn is a block**: a variable defined in the body is gone at the end of the turn.

**A loop with no way out** runs for ever. `While true, repeat:` with a `Stop` inside is the usual way to loop until something happens.

## Examples

```cufet
Define i as 0.
While i is less than 3, repeat:
    Increment i by 1.
    State i.
Done.
```
```output
1
2
3
```

`Skip` and `Stop`:

```cufet
Define n as 0.
While true, repeat:
    Increment n by 1.
    If n is 2, skip.
    If n is 5, stop.
    State n.
Done.
```
```output
1
3
4
```

The inline form:

```cufet
Define i as 0.
While i is less than 3, the i becomes i + 1.
State i.
```
```output
3
```

Refused: `Stop` outside a loop.

```cufet-refused
Stop.
```

## See also

[`Repeat … Until`](repeat-until.md) · [`For each`](for-each.md) · [`If`](if.md) · [Comparison](comparison.md)
