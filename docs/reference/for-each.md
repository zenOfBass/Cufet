# For each

## Purpose

`For each` runs a block once for every item of a series, a map, a set, a chase or a stash.

## Syntax

```
For each [<type>] <name> in <source>, repeat:
    <statements>
Done.
For each [<type>] <name> in <source>, <statement>
For each in <source>, repeat:
    <statements>
Done.
For each <name> from the input:
    <statements>
Done.
```

## Semantics

**`<source>`** is one of five kinds, and decides what `<name>` holds:

| Source | `<name>` holds | Ends when |
|---|---|---|
| a series (a `range` is one) | each item | the last item is done |
| a map | a `mapping`: `the key of`, `the value of` | the last entry is done |
| a set | each value, in the order first inserted | the last value is done |
| a chase | each character, as a one-character text | the last character is done |
| a stash | each value buried, plain, not voidable | the stash gives `void` |

Anything else is refused. A text is not a source: put it in a chase, or `split by` it.

**A map** gives its entries in the order each key was first added. A removed key leaves the rest in order; a new one goes on the end.

**`<name>`** belongs to the loop, even when a variable outside it has the same name; it is gone at `Done.`. A reserved word cannot be the name, but `item` can. **With no name**, the item is `it`, and the innermost loop's `it` wins.

**`<type>`** says what each thing is, as in `For each number score in scores`. It may always be left out, and it has to be the type they have: `For each text score in scores` is refused when `scores` holds numbers. A map's `mapping` has no type to say.

**A record or an object** is copied into `<name>`, so changing it leaves the collection alone. A series inside a series is shared.

**Changing the collection being looped over**, by inserting into it or removing from it, stops the program when it runs. Setting an item is allowed: an item set further on is seen with its new value when the loop reaches it.

**`Stop.`** and **`Skip.`** work as in `While`.

**`For each <name> from the input:`** is the consumer loop of a pipe stage (see `Run` and pipes). It has no `in`, and `, repeat:` is refused there.

## Examples

A series, a range and a map:

```cufet
For each n in a series of number with (3, 1, 2), state n.

For each n in range 1 to 10 counting by 4, state n.

Define ages as a map with ("ada" : 36, "bo" : 24).
For each pair in ages, repeat:
    State "{the key of pair} is {the value of pair}".
Done.
```
```output
3
1
2
1
5
9
ada is 36
bo is 24
```

With no name, and a chase:

```cufet
Pull a book on collections.
    Define word as a chase.
    Insert "hey" into word.
    For each in word, repeat:
        State it.
    Done.
Done.
```
```output
h
e
y
```

The loop's variable is its own:

```cufet
Define n as 7.
For each n in range 1 to 2, state n.
State n.
```
```output
1
2
7
```

Refused: a text as the source.

```cufet-refused
For each letter in "abc", state letter.
```

## See also

[`While`](while.md) · [`range`](range.md) · [series](series.md) · [map](map.md) · [set](set.md) · [chase](chase.md) · [`Bury` and `unbury`](bury-and-unbury.md) · [`Run` and pipes](run-and-pipes.md)
