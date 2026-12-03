# Remove

## Purpose

`Remove` takes an item out of a series or a chase, or a key out of a map.

## Syntax

```
Remove the first item from <series>.
Remove the last item from <series>.
Remove item <n> from <series>.
Remove <value> from <series>.
Remove <key> from <map>.
```

`Remove the file …` and `Remove the directory …` are on the Files and directories page; which `Remove` it is depends on what follows the word.

## Semantics

**By position**: `the first item`, `the last item`, or `item <n>`. A position past the end stops the program.

**By value**: `Remove <value> from <series>.` takes out the first item equal to it. A value it does not hold stops the program.

**A chase** removes one character by position, or the first occurrence of a one-character text. A longer text stops the program when it runs.

**A map**: `Remove <key> from <map>.` takes out that key and its value. The other keys keep their order.

**A set** has no removal.

**Refused:** removing from a permanent value. Removing from a collection inside a `For each` over it stops the program when it runs.

## Examples

```cufet
Define scores as a series of number with (90, 85, 70, 85).
Remove the first item from scores.
Remove 85 from scores.
Remove the last item from scores.
State scores.

Define ages as a map with ("ada" : 36, "bo" : 24).
Remove "ada" from ages.
State ages.
```
```output
(70)
map {bo: 24}
```

Refused: a permanent series.

```cufet-refused
Define suits as a series of text with ("clubs", "hearts") permanently.
Remove "clubs" from suits.
```

## See also

[`Insert`](insert.md) · [series](series.md) · [map](map.md) · [chase](chase.md) · [Files and directories](files-and-directories.md) · [Permanence](permanence.md)
