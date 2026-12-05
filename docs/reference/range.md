# range

## Purpose

`range <start> to <end>` is the series of numbers from start to end, both included. It is how Cufet counts: there is no separate counting loop.

## Syntax

```
range <start> to <end>
range <start> to <end> counting by <step>
```

## Semantics

**It is a `series of number`**, and goes anywhere a series does: a `For each`, a variable, an argument.

**The end** is included when a step lands on it. An end below the start gives an empty series, so `range 1 to the number of xs` is right for an empty `xs`. Written out with both ends as numbers, such as `range 100 to 1`, it is refused.

**`counting by <step>`** changes the step from 1. The step is positive, and a range only counts up. A step of 0 or less is refused when it is written out, and stops the program where it runs if it is computed.

**To count down**, reverse it: `(range 1 to 100) sorted in reverse`, with the brackets.

## Examples

```cufet
State range 1 to 5.
State range 1 to 10 counting by 3.
State range 1 to 2 counting by 0.5.
State (range 1 to 3) sorted in reverse.
Define none as 0.
State range 1 to none.
```
```output
(1, 2, 3, 4, 5)
(1, 4, 7, 10)
(1, 1.5, 2)
(3, 2, 1)
()
```

Refused: a range written out backwards.

```cufet-refused
State range 10 to 1.
```

## See also

[series](series.md) · [`For each`](for-each.md) · [Sorting](sorting.md)
