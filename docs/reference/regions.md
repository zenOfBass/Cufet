# Regions

## Purpose

A region is a lifetime for values: everything made inside it is freed together when it ends. A value may be stored somewhere that lives longer than it only if it was made out there.

## Syntax

```
Pull a rabbit.
    <statements>
Done.
Define object <type> with () and region.
Pull <type>.
    <statements>
Done.
```

## Semantics

**Opening one.** `Pull a rabbit.` opens a region, and so does pulling any module that says `and region`. Its `Done.` ends it. The program's top level is the outermost region.

**What lives in one**: a series, a map, a set, a chase, a matrix, a channel, a stash and an address are made in the region open where they are made, and so are the records and objects that hold them.

**The outward-only rule.** A value may be stored somewhere that lives at least as long as it, and not somewhere that lives shorter. Storing a value from inside a region into a variable, a series, a map or a field that outlives it is refused, by `becomes`, `Insert`, setting an entry or a field, and through a function, a method or a getter that gives it back: what a call gives back is as short-lived as what it could be made from. Where the checker cannot tell, it takes the deepest argument, which can refuse a safe program but never accepts an unsafe one.

**Returning a value out of a region** is allowed; it stays valid for the caller.

**Every way out frees it**: `Done.`, `return`, `Stop`, `Skip`, `Suppress`, a failure, an exception, or an interrupt. Compiled, a region is one block of memory freed at once; interpreted, the same rule is enforced, so a program means the same either way.

**When to use one**: in a long loop, a rabbit inside the body frees each pass's working memory at the end of that pass, where without one a compiled program keeps it until the block around the loop ends; and for tasks, which run inside a rabbit.

**A function nested in another** that stores a captured reference parameter of the outer function into anything outside is refused. Reading it is fine. Pass the value in as a parameter of the nested function instead.

## Examples

```cufet
Define totals as a series of number.

For each turn in range 1 to 3, repeat:
    Pull a rabbit.
        Define scratch as range 1 to turn.
        Define sum as 0.
        For each n in scratch, increment sum by n.
        Insert sum into totals.
    Done.
Done.

State totals.
```
```output
(1, 3, 6)
```

Refused: storing a value made inside into a series that outlives it, through a function.

```cufet-refused
Bind series of number to smuggle, given (the series of number s), s.

Define outer as a series of number.
Pull a rabbit.
    Define inner as a series of number with (1, 2, 3).
    outer becomes cast smuggle on (inner).
Done.
```

## See also

[Pull a rabbit](pull-a-rabbit.md) · [Tasks](tasks.md) · [Pull](pull.md) · [`Bury` and `unbury`](bury-and-unbury.md) · [address](address.md) · [Permanence](permanence.md)
