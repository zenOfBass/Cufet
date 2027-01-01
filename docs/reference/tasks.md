# Tasks

## Purpose

A task runs a block alongside the rest of the program. It is started inside a rabbit, and the rabbit's `Done.` waits for it.

## Syntax

```
Have <rabbit> start a task:
    <statements>
Done.
Have <rabbit> start a task, <statement>
Have <rabbit> start a task as <name>:
    <statements>
Done.
the awaited result of <name>
Have <rabbit> start a task for <name> in <channel>:
    <statements>
Done.
Yield.
```

## Semantics

**`<rabbit>`** is `rabbit`, the innermost one, or a rabbit pulled `as <name>`. A task outside any rabbit, or given to a rabbit pulled further out, is refused.

**Every task joins at its rabbit's `Done.`**, so no task outlives the block that started it. A task that one of its tasks started, in no rabbit of its own, is the rabbit's too. A rabbit left early, by a `Return`, a `Stop`, a `Skip`, a failure or an exception, waits for its tasks before it goes.

**Order is not promised.** Compiled, each task is a thread; interpreted, tasks take turns, switching at `Yield.` and at a channel wait. The last task to wait has to go on first, so tasks that send each other things back and forth work only in a built program. What is promised is the join at `Done.`, a channel's order, and an awaited result. Output that depends on which task ran first may differ between runs and between the backends.

**A named task**, `as <name>`, may `return` a value, collected with `the awaited result of <name>`. It may be awaited more than once, and by other tasks, each getting its own copy; the body runs once. A task can await only one started before it. An unnamed task's returned value is dropped.

**A task's name** is used only in `the awaited result of`, and a named task cannot give back a function. Both are refused because nothing has needed more yet, not on principle, and either may be lifted.

**Something going wrong.** A task that can `return a failure` gives `T or failure`, and the await must handle it. An exception is raised where the task is awaited, so a `Try` around the await catches it. A fault nobody awaited is reported at the rabbit's `Done.`, after every task has joined.

**What a task touches.** A task gets a copy of every variable it captures. Changing a captured variable is refused when something outside the task reads it afterwards, a number as much as a series: send the result through a channel, or return it from a named task. A function handed one is judged by what it does: one that only reads is fine, and one that changes it is refused, and so are a method cast on it and a getter read from it. A function with no body to read, such as one a parameter holds, may change any series, map or set it is handed. Changing it through another variable that shares it, such as a loop's `row`, is refused as well, and so is changing something handed to the function the task is in. A variable the task defines itself is its own.

**In an automatic rabbit**, each task names the channel it waits on: `for an order in orders`, where `order` is the delivery, a `voidable T`. At the rabbit's `Done.`, the first channel with something wins, and only that task runs, as the rabbit's own code: it may change the variables around it, may not `return`, and has no name. A closed, empty channel is ready too, with a `void` delivery.

**`Yield.`** lets other tasks run, and is a point where an interrupt is noticed.

## Examples

```cufet
Pull a rabbit.
    Have rabbit start a task as left, return 1 + 2 + 3.
    Have rabbit start a task as right, return 4 + 5 + 6.
    State (the awaited result of left) + (the awaited result of right).
Done.
```
```output
21
```

A failure, handled at the await:

```cufet
Pull a rabbit.
    Have rabbit start a task as risky:
        If 1 is 2, return 1.
        Return a failure "the well ran dry".
    Done.
    State (the awaited result of risky) but on failure 99.
Done.
```
```output
99
```

An automatic rabbit:

```cufet
Pull a rabbit.
    Define orders as a channel of text.
    Define cancels as a channel of number.
    Send 17 through cancels.
    Send "kale" through orders.
    For each turn in range 1 to 2, repeat:
        Pull an automatic rabbit as dispatcher.
            Have dispatcher start a task for an order in orders:
                State "packing {order but void is "nothing"}".
            Done.
            Have dispatcher start a task for a ticket in cancels:
                State "canceling ticket {ticket but void is 0}".
            Done.
        Done.
    Done.
Done.
```
```output
canceling ticket 17
packing kale
```

Refused: a task changing a variable read after it.

```cufet-refused
Define tally as 0.
Pull a rabbit.
    Have rabbit start a task, the tally becomes tally + 1.
Done.
State tally.
```

## See also

[Pull a rabbit](pull-a-rabbit.md) · [`Send` and `Close`](send-and-close.md) · [channel](channel.md) · [Regions](regions.md) · [Signals](signals.md)
