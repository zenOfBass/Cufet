# Pull a rabbit

## Purpose

`Pull a rabbit.` opens a region: everything made inside it is freed at its `Done.`. Tasks run inside a rabbit, and functions that bury are handed one.

## Syntax

```
Pull a rabbit.
    <statements>
Done.
Pull a rabbit as <name>.
Pull a parallel rabbit.
Pull a sequential rabbit.
Pull an automatic rabbit.
```

## Semantics

**A region.** What is made inside the block (a series, a map, an object, a channel) lives until its `Done.`. A value may be stored somewhere that lives longer only if it was made out there; storing a value made inside into something that outlives the block is refused, even through a function. Returning a value out of a region is allowed. See Regions.

**Every way out frees it**: `Done.`, `return`, `Stop`, `Skip`, `Suppress`, a failure, an exception or an interrupt. Compiled, it is one block of memory freed at once; interpreted, the same rule is enforced, so a program means the same either way.

**A name.** `as <name>` names the rabbit, so it can be passed to a function (`given (the rabbit helper)`) or start tasks by name. Without one, `rabbit` means the innermost rabbit.

**Tasks.** `Have rabbit start a task: … Done.` is written inside a rabbit, and the rabbit's `Done.` waits for every task it started. A task can be given only to a rabbit whose block it is written in. See Tasks.

**How its tasks run**, said by a word before `rabbit`, none of them reserved:

| Mode | Tasks |
|---|---|
| `parallel` (the default) | all at once |
| `sequential` | one at a time, in the order started |
| `automatic` | each waits on a channel, and at `Done.` the first one with a delivery runs, alone |

The rabbit's own statements run in order in every mode.

**A constant** defined `permanently` in a rabbit's block is the program's: functions read it, and it can be read after `Done.`.

**When to use one**: in a long loop, a rabbit inside the body frees each pass's working memory at the end of that pass; and for concurrency.

A rabbit is a region: `rabbit` is a module that says `with region`, so `Pull a rabbit.` is the same form as any `Pull`.

## Examples

```cufet
Define totals as a series of number.

Pull a rabbit.
    Define scratch as a series of number with (1, 2, 3, 4, 5).
    Define sum as 0.
    For each n in scratch, increment sum by n.
    Insert sum into totals.
Done.

State totals.
```
```output
(15)
```

A sequential rabbit:

```cufet
Pull a sequential rabbit.
    Have rabbit start a task, State "first".
    Have rabbit start a task, State "second".
Done.
```
```output
first
second
```

Refused: a series made inside, stored outside.

```cufet-refused
Define outer as a series of number.
Pull a rabbit.
    Define inner as a series of number with (1, 2, 3).
    outer becomes inner.
Done.
```

## See also

[Regions](regions.md) · [Tasks](tasks.md) · [`Send` and `Close`](send-and-close.md) · [`Bury` and `unbury`](bury-and-unbury.md) · [Pull](pull.md) · [channel](channel.md)
