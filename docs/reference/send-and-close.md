# Send and Close

## Purpose

`Send` puts a value into a channel, `the delivery from` takes one out, and `Close` says nothing more is coming.

## Syntax

```
Send <value> through <channel>.
the delivery from <channel>
Close <channel>.
```

## Semantics

**`Send`** puts a copy of the value at the back of the channel. The value must fit the channel's type. Sending after a close stops the program.

**`the delivery from <channel>`** takes the value at the front, as a `voidable T`, waiting until there is one. It is `void` once the channel is closed and empty. A waiting delivery wakes when a value arrives, when the channel closes, or when the program is interrupted. When nothing is left running that could send one, it stops with an exception: a `Close` is missing, or tasks are waiting for each other.

**`Close`** marks the channel closed. Closing twice is harmless. Every task waiting on it wakes, and each gets `void` once the channel is empty.

**Order.** Values come out in the order they were sent.

**Copies.** A value is copied when it is sent, whatever its type, so the receiving task gets its own. The channel itself is shared.

**A `channel of void`** carries no value: its delivery is `void` whether a `void` was sent or the channel closed, and waiting on it is how one task signals another.

**A task that faults** closes every channel it captured, so whoever waits on one gets `void`.

## Examples

```cufet
Pull a rabbit.
    Define results as a channel of number.
    Have rabbit start a task:
        Send 10 through results.
        Send 20 through results.
        Close results.
    Done.
    Define total as 0.
    Define arrival as the delivery from results.
    While arrival is not void, repeat:
        Increment total by arrival but void is 0.
        The arrival becomes the delivery from results.
    Done.
    State total.
Done.
```
```output
30
```

## See also

[channel](channel.md) · [Tasks](tasks.md) · [Pull a rabbit](pull-a-rabbit.md) · [Voidable values](voidable.md)
