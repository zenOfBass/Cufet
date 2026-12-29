# channel

## Purpose

A channel is a typed queue between tasks: one sends values in, another takes them out in order.

## Syntax

```
a channel of <type>
the channel of <type> <name>
```

## Semantics

**Made** with `a channel of <type>`, anywhere: at the top of the program, in a rabbit, in a function. It lasts as long as a series made in the same place, so one made at the top can collect what a rabbit's tasks send and be read after its `Done.`, and a function can make one and give it back. One sent on, alone or inside another value, lasts as long as whatever received it.

**Used** with `Send … through`, `the delivery from` and `Close` (see Send and Close), and waited on by a task in an automatic rabbit.

**Shared.** The channel itself is shared by every variable and task that holds it; each value sent through it is copied. So a value can carry the channel its answer should go to: `Define object ask with (the number n, the channel of number back).`

**Compared**, a channel is equal only to itself. `x is a channel of number` asks what it carries as well.

**Printing** gives `<channel>`.

**A `channel of void`** carries only the fact that something happened.

**Permanent** is allowed, and a permanent channel is still sent through and read.

`channel` is not a reserved word.

## Examples

```cufet
Define results as a channel of number.
Pull a rabbit.
    Have rabbit start a task, Send 41 through results.
Done.
State ((the delivery from results) but void is 0) + 1.
```
```output
42
```

## See also

[Send and Close](send-and-close.md) · [Tasks](tasks.md) · [Pull a rabbit](pull-a-rabbit.md) · [Permanence](permanence.md)
