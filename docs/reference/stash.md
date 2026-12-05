# stash

## Purpose

A `stash of <type>` is what casting a burying function gives: a paused function that hands out its next value each time it is unburied.

## Syntax

```
the stash of <type> <name>
a series of stash of <type>
unbury <stash>
```

## Semantics

**Made** by casting a function that buries; nothing runs until the first `unbury`. Each cast makes its own stash.

**`unbury`** gives the next value as a `voidable <type>`, and `void` for ever once the function has ended. `For each` over a stash takes every value left.

**A value.** A stash goes where a value does: a variable, a parameter, an item of a series, a field of an object. It is not a collection: it cannot be counted, indexed or read twice.

**Shared** when stored: two variables holding one stash unbury the same values.

**Its region** is the rabbit's that buried it, and it is gone with that rabbit. Carrying it out of the block is refused. A stash cannot be permanent; this is refused because nothing has needed it yet, and may be lifted.

## Examples

```cufet
Bind number to counting-up, given (the rabbit helper, the number first-value):
    Define next as first-value.
    Repeat:
        Have helper bury next.
        Increment next by 1.
    Until false.
Done.

Bind void to take-two, given (the stash of number source):
    State unbury source but void is 0.
    State unbury source but void is 0.
Done.

Pull a rabbit as hopper.
    Define many as a series of stash of number.
    Insert (cast counting-up on (hopper, 1)) into many.
    Insert (cast counting-up on (hopper, 10)) into many.
    For each one-stash in many, cast take-two on (one-stash).
Done.
```
```output
1
2
10
11
```

Refused: a stash made permanent.

```cufet-refused
Bind number to tally, given (the rabbit helper):
    Have helper bury 1.
Done.
Pull a rabbit as hopper.
    Define s as cast tally on (hopper) permanently.
Done.
```

## See also

[`Bury` and `unbury`](bury-and-unbury.md) · [Pull a rabbit](pull-a-rabbit.md) · [Voidable values](voidable.md) · [Regions](regions.md)
