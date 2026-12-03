# Sorting

## Purpose

`sorted` gives a new, sorted series, and `in reverse` gives the items last to first. The original is left alone.

## Syntax

```
<series> sorted
<series> sorted in reverse
<series> sorted by the <field>
<series> sorted by <function>
<series> sorted by a function given (the <type> <name>): <statements> Done
<series> in reverse
```

## Semantics

**What sorts**: numbers by value, texts by code point. The sort is stable: equal items keep their order.

**A new series.** `sorted` and `in reverse` give a copy and leave the original alone. A change to that copy is lost unless it is named: `Insert x into (items sorted)` inserts into a copy nothing holds, and nothing says so.

**`sorted by the <field>`** sorts records or objects by a field. **`sorted by <function>`** sorts by what a function gives for each item, named or written in place. The key is a number or a text; the function takes exactly the element type. It runs once per item, in order, before any comparison. A name that is both a field and a function is refused; write the function in place. The article is noise: `sorted by the size-of` is `sorted by size-of`.

**`in reverse`** on its own gives the items last to first; after `sorted`, or after a `sorted by`, it makes the sort descending. It works on a series, not on text.

**A chase** sorts by code point, giving a new chase, and takes no key.

**A range** needs brackets to sort: `(range 1 to 5) sorted in reverse`.

## Examples

```cufet
Define nums as a series of number with (5, 1, 4, 1, 3).
State nums sorted.
State nums sorted in reverse.
State nums in reverse.
State nums.

Define object person with (the text name, the number age).
Define folks as a series of person with (a new person { the name "Ada", the age 36 }, a new person { the name "Bo", the age 24 }).
For each p in folks sorted by the age, state p's name.

Define words as a series of text with ("pear", "apple", "fig").
State words sorted.
State words sorted by a function given (the text word): Return the length of word. Done in reverse.
```
```output
(1, 1, 3, 4, 5)
(5, 4, 3, 1, 1)
(3, 1, 4, 1, 5)
(5, 1, 4, 1, 3)
Bo
Ada
(apple, fig, pear)
(apple, pear, fig)
```

Refused: a key that is neither a number nor a text.

```cufet-refused
Define flags as a series of fact with (true, false).
State flags sorted by a function given (the fact f): Return f. Done.
```

## See also

[series](series.md) · [range](range.md) · [chase](chase.md) · [function](function.md)
