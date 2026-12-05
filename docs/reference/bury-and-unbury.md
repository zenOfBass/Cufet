# Bury and unbury

## Purpose

A function that buries stops partway, hands one value out, and carries on from the same line when the next one is asked for. `unbury` asks.

## Syntax

```
Have <rabbit> bury <value>.
unbury <stash>
For each <name> in <stash>, repeat:
    <statements>
Done.
```

## Semantics

**A rabbit buries.** `Have <rabbit> bury <value>.` pauses the function and hands the value out. A burying function takes the rabbit as a parameter, `given (the rabbit helper, …)`. There is no `Bury` without a rabbit.

**Casting a burying function** gives a `stash of <type>`, where `<type>` is its declared type: what it buries. Nothing runs until the first `unbury`. Each cast makes its own stash, starting from the beginning.

**`unbury <stash>`** runs the function to its next `bury` and gives that value, as a `voidable <type>`. Once the function has reached its end it gives `void`, and goes on giving `void`.

**`For each <name> in <stash>`** takes every value left, until the stash gives `void`. The variable holds a plain value. Over an endless stash, `Stop` ends the loop.

**A burying body has no `Return`**: it ends by reaching its end. Every local survives a resumption, and `If`, `While`, `Repeat … Until`, `For each` over a series or a stash, `Stop`, `Skip` and narrowing all work inside it.

**Refused in a burying body**: `Return`; `bury` inside `Try`, a rabbit's `Pull`, a task or a file block; `bury` inside `For each` over a map; `Define a shadow`; one variable used at two types; a `Judge` inside a `Judge` whose `it` has another type; and `bury` in the `Otherwise` of a judgement with type arms over a subject that is not a closed union.

**A stash is a value**: it may be held in a variable, a parameter, an item of a series or a field. It is not a collection: it cannot be counted, indexed or read twice.

**A stash lives in the region of the rabbit that buried it**, and is gone with it. Carrying it out of that rabbit's block is refused. A stash cannot be permanent.

**A method may bury**, and its state belongs to the object it was called on.

## Examples

```cufet
Bind number to counting-up, given (the rabbit helper, the number first-value):
    Define next as first-value.
    Repeat:
        Have helper bury next.
        Increment next by 1.
    Until false.
Done.

Pull a rabbit as hopper.
    Define counter as cast counting-up on (hopper, 3).
    State unbury counter.
    State unbury counter.
    For each value in counter, repeat:
        If value is greater than 6, stop.
        State value.
    Done.
Done.
```
```output
3
4
5
6
```

A stash that ends:

```cufet
Bind text to words, given (the rabbit helper):
    Have helper bury "one".
    Have helper bury "two".
Done.

Pull a rabbit as hopper.
    Define said as cast words on (hopper).
    State unbury said but void is "-".
    State unbury said but void is "-".
    State unbury said but void is "-".
Done.
```
```output
one
two
-
```

Refused: a `Return` in a burying body.

```cufet-refused
Bind number to counting, given (the rabbit helper):
    Have helper bury 1.
    Return 2.
Done.
```

## See also

[`For each`](for-each.md) · [Pull a rabbit](pull-a-rabbit.md) · [Regions](regions.md) · [stash](stash.md) · [Voidable values](voidable.md)
