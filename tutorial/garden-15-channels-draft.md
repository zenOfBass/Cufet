# Garden: Channels (draft)

A place in the garden, reached from Tasks on the map. Built 2026-12-28 at `?at=channels`.

★ It leans on Tasks' `Have rabbit start a task` and the rabbit's `Done.`, and on the nine lessons (`While`, `becomes`, `void`). Nothing Tasks' story said is needed.

★ The rabbits need it: the apples and pears are up the stream, too far to carry them from. The stream runs down to the farmer's sluice gate, and through the garden when that is open. So the rabbit they pull opens it, goes up there and puts things in, and they take them out down here. One task sends, and the rest of the program receives.

★ What comes down the water is what the program on screen sends, in that order. What the program never asks for floats by. `Close water.` is the rabbit shutting the gate: what is in the water already still arrives, and then the bed is dry.

★ The loop the exercise asks for is shown right before it, with the pear and the apple. Nothing the player types there is new to them.

★ A right answer works for any number of things: it goes on until a delivery is `void`. Taking three out one by one prints the same, and is told so.

★ Taught: a channel, `Send`, `the delivery from`, waiting for something that will never come, and `Close`. Left for later places: several tasks sharing the work (Composition modes), and stages that pass things along (Pipes).

## Opening

*In the garden. On the left is the farmer's sluice gate, shut, with the stream behind it. The bed along the front of the garden is dry.*

> **Hopper:** Grace! There are *apples* up there! And *pears!* All the way up the stream!
>
> **Grace:** That's a long way to carry them.
>
> **Hopper:** We could just *eat* them up there.
>
> **Grace:** Or the water could carry them. See the sluice gate? The farmer opens it to water the garden, and the stream runs right down here.
>
> **Hopper:** And so do the *pears!*
>
> **Grace:** If somebody puts them in.
>
> **Hopper:** Who's *somebody?*
>
> **Grace:** We'll pull a rabbit.

## Beat 1: in the order they were sent (Predict)

*Grace writes:*

```cufet
Pull a rabbit.
    Define water as a channel of text.
    Have rabbit start a task:
        Send "a pear" through water.
        Send "an apple" through water.
    Done.
    State the delivery from water.
Done.
```

> **Grace:** The `water` is a channel. The rabbit's task puts things in with `Send`, and `the delivery from water` is the next thing that gets here.

Options: `a pear` (right); `an apple`; `a pear`, then `an apple`.

*A small brown rabbit hops along the water, opens the sluice gate, so that the water runs through the garden, and goes on up the stream, out of sight. Then a pear and an apple come down it, in that order. The first one is taken out in the middle, and the rest goes by.*

- `a pear`: **Hopper:** The pear went in first, so it got here first!
- `an apple`: **Grace:** The apple is behind the pear. Things come out of the water in the order they went in.
- `a pear`, then `an apple`: **Grace:** They're both in the water. But one delivery is only one thing.

*Whichever they chose:*

> **Hopper:** My *apple!* It went right *by!*
>
> **Grace:** We only asked for one delivery. Each time you ask, you get the next thing.

*Found: Channel, Delivery.*

> **Hopper:** Then ask *lots!*

## Beat 2: nobody said that was all (Predict)

*Hopper writes:*

```cufet
Pull a rabbit.
    Define water as a channel of text.
    Have rabbit start a task:
        Send "a pear" through water.
        Send "an apple" through water.
    Done.
    State the delivery from water.
    State the delivery from water.
    State the delivery from water.
Done.
```

*Two things go in, and it asks for three. What happens the third time?* Options: It says `an apple` again; It says `void`; Cufet stops and explains (right).

*A small brown rabbit hops along the water, past the open gate and up the stream, out of sight. Then a pear and an apple come down it, in that order. Both are taken out in the middle.*

- It says `an apple` again: **Grace:** The apple is out of the water by then. A delivery is always the next thing, and there isn't one.
- It says `void`: **Grace:** It would, if it knew that was all. But nobody has said so.
- Cufet stops and explains: **Hopper:** It says nothing else is *coming!*

*Whichever they chose:*

> **Grace:** A delivery waits until something comes. But the rabbit had nothing more to send, so it would have waited forever. Cufet saw that, and stopped it.

*Hopper and Grace hop to what they took out, one on each side, and eat all of it.*

> **Hopper:** So how do we know when that's *all?*
>
> **Grace:** The rabbit has to say so. When that's all, it can shut the gate.

## Beat 3: shutting the gate (Predict)

*Grace writes:*

```cufet
Pull a rabbit.
    Define water as a channel of text.
    Have rabbit start a task:
        Send "a pear" through water.
        Send "an apple" through water.
        Close water.
    Done.
    State the delivery from water.
    State the delivery from water.
    State the delivery from water.
Done.
```

> **Grace:** `Close water.` shuts the gate.

Options: `a pear`, `an apple`, then `void` (right); `void`, `void`, then `void`; Cufet stops and explains.

*A small brown rabbit hops along the water, past the open gate and up the stream, out of sight. Then a pear and an apple come down it, in that order. Both are taken out in the middle. The rabbit follows the last one down and shuts the gate behind it, and the bed runs dry.*

- `a pear`, `an apple`, then `void`: **Hopper:** They still got *here!*
- `void`, `void`, then `void`: **Grace:** What's already in the water still gets here. `Close` only says that nothing more is going in.
- Cufet stops and explains: **Grace:** It did last time. This time, the rabbit said that was all.

*Whichever they chose:*

> **Grace:** So when a delivery is `void`, that's the end of it. The gate is shut, and there's nothing left in the water.

*Found: Close.*

*Hopper and Grace hop to what they took out, one on each side, and eat all of it.*

> **Hopper:** What if there are *lots?* Do I have to ask, and ask, and *ask?*
>
> **Grace:** A loop can do the asking.

## Beat 4: until there's nothing left (Predict)

*Grace writes:*

```cufet
Pull a rabbit.
    Define water as a channel of text.
    Have rabbit start a task:
        Send "a pear" through water.
        Send "an apple" through water.
        Close water.
    Done.
    Define arrival as the delivery from water.
    While arrival is not void, repeat:
        State arrival.
        The arrival becomes the delivery from water.
    Done.
Done.
```

> **Grace:** `arrival` is one delivery. The loop says what it is, and then makes it the next one.

Options: `a pear`, then `an apple` (right); `a pear`, `an apple`, then `void`; `a pear`, over and over.

*A small brown rabbit hops along the water, opens the sluice gate, so that the water runs through the garden, and goes on up the stream, out of sight. Then a pear and an apple come down it, in that order. Both are taken out in the middle. The rabbit follows the last one down and shuts the gate behind it, and the bed runs dry.*

- `a pear`, then `an apple`: **Hopper:** And then it *stopped!* All by itself!
- `a pear`, `an apple`, then `void`: **Grace:** The last delivery is `void`, but nobody says it. The loop asks first, and that's where it stops.
- `a pear`, over and over: **Grace:** It would, if `arrival` were always the pear. But the last line in the loop makes it the next delivery.

*Whichever they chose:*

> **Grace:** It goes on for as long as `arrival` is not `void`. So it doesn't matter how many things there are.

*Hopper and Grace hop to what they took out, one on each side, and eat all of it.*

> **Hopper:** *More!* And this time, *I* get the first one!
>
> **Grace:** There's something stuck in the gate, Hopper. It has to come out before the rest.
>
> **Hopper:** Then *that's* mine!

## Beat 5: everything there is (Make)

*Grace writes:*

```cufet
Pull a rabbit.
    Define water as a channel of text.
    Have rabbit start a task:
        Send "a boot" through water.
        Send "an apple" through water.
        Send "a pear" through water.
    Done.
    Define arrival as the delivery from water.
Done.
```

> **Grace:** `arrival` is the first thing that gets here. Now take out the rest, friend, and say what each one is.
>
> **Hopper:** *All* of it! However much there *is!*

*Task: "Say each thing that comes down the water, until there's nothing left in it. It should work however many things the rabbit sends." Make it say:*

```output
a boot
an apple
a pear
```

*Done when it says all three in order and nothing else that was sent, the rabbit's task closes the water, a loop asks for the deliveries and asks whether there is nothing left, and none of the things is typed out.*

### The hint ladder

1. > **Grace:** First, the rabbit has to say when that's all. `Close water.` goes in its task, after the last `Send`.
2. > **Hopper:** Then a loop! `While arrival is not void, repeat:` **Grace:** In the loop, say what `arrival` is, and then make it the next delivery: `The arrival becomes`...
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Pull a rabbit.`
   > `    Define water as a channel of text.`
   > `    Have rabbit start a task:`
   > `        Send "a boot" through water.`
   > `        Send "an apple" through water.`
   > `        Send "a pear" through water.`
   > `        Close water.`
   > `    Done.`
   > `    Define arrival as the delivery from water.`
   > `    While arrival is not void, repeat:`
   > `        State arrival.`
   > `        The arrival becomes the delivery from water.`
   > `    Done.`
   > `Done.`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| Another word for Close | **Grace:** The word for that is `Close`: `Close water.` |
| A Close with a word too many | **Grace:** It's only `Close water.` |
| Closed before the last Send | **Hopper:** It shut the gate *too soon!* **Grace:** `Close water.` goes after the last `Send`. |
| A loop over the water | **Grace:** The water isn't a series: nobody down here knows how much is in it. Ask for one delivery after another, with a `While`. |
| A loop that counts | **Grace:** We don't know how many things there'll be. It should go on while `arrival` is not `void`. |
| A Define in the loop | **Grace:** There's already an `arrival`. It only has to change: `The arrival becomes`, and then the next delivery. |
| Another word for void | **Grace:** When there's nothing left, `arrival` is `void`. So the question is `arrival is not void`. |
| A loop with no question about arrival | **Grace:** It needs a question to ask each time: `While arrival is not void, repeat:` |
| An until at the top | **Grace:** An `until` goes at the end of a `Repeat`, after its lines. To ask first, use `While arrival is not void, repeat:` |
| A hole that might be void | **Grace:** In there, Cufet wants to know what to say if it's `void`. You can say it by itself: `State arrival.` |
| The whole channel | **Grace:** That's the whole channel. The next thing in it is `the delivery from water`. |
| Another way to ask for a delivery | **Grace:** The words are `the delivery from water`. |
| Asked for when the water has gone | **Grace:** When the rabbit goes, so does the water, and everything in it. Put this above the rabbit's `Done.` |
| A loop or a rabbit with no Done | **Grace:** One block never ends. The task needs a `Done.`, and so do the loop and the rabbit. |
| Something else sent | **Grace:** That's not what the rabbit had up there. It was a boot, an apple and a pear, in that order. |
| Things typed out | **Hopper:** You *typed* that! What if it sends a *carrot?* **Grace:** Say `arrival`, whatever it is. |
| Closed after the loop | **Grace:** The loop waits for the `Close`, and the `Close` waits for the loop. It goes in the rabbit's task, after the last `Send`. |
| Never closed | **Hopper:** It's still *waiting!* **Grace:** Nobody said that was all. In the task, after the last `Send`, `Close water.` |
| The question the wrong way around | **Grace:** `arrival` is a boot, so it isn't `void`, and the loop never starts. It should go on while `arrival` is *not* `void`. |
| Nothing said of what came | **Hopper:** So what *came?* It never said! |
| The first thing missed | **Hopper:** It never said the *first* one! And that one's *mine!* **Grace:** Say what `arrival` is first, and then ask for the next delivery. |
| The first thing said twice | **Hopper:** *Two* boots? **Grace:** The loop says the first thing too, so it doesn't need saying before. |
| A delivery asked for and not kept | **Grace:** Every time it says `the delivery from water`, another thing comes out. Ask once each time around, and keep it in `arrival`. |
| Void said at the end | **Hopper:** *Void?* I'm not eating *that!* **Grace:** Ask whether `arrival` is `void` before you say it. |
| Only the first thing | **Hopper:** That's only *one!* **Grace:** It has to go around again, for as long as `arrival` is not `void`. That's a `While`. |
| Some of it left in the water | **Hopper:** That's not *all* of it! |
| Taken out one by one | **Grace:** That's right for three things. But if the rabbit sent four, one would go right by. Use a loop that goes on until there's nothing left. |
| Closed from down here | **Grace:** You shut the gate from down here, and the rabbit might not be done yet. It knows when that's all, so `Close water.` goes in its task. |
| Never asks if that is all | **Grace:** That stops after three things. If the rabbit sent four, one would go right by. Go on while `arrival` is not `void`. |

*Done:*

> **Hopper:** Here it *comes!* Mine, mine, *mine!*

*A small brown rabbit hops along the water, opens the sluice gate, so that the water runs through the garden, and goes on up the stream, out of sight. Then a boot, an apple and a pear come down it, in that order. All of them are taken out in the middle. The rabbit follows the last one down and shuts the gate behind it, and the bed runs dry.*

*Hopper hops to the boot and takes a bite out of it, and hops home.*

> **Hopper:** ...It's a bit *chewy.*
>
> **Grace:** Have a pear, Hopper.

*The map opens.*

---

## For the Field Guide

Numbered last (Channels is five places from Void, by way of Objects, Modules, Rabbits and Tasks).

**Channel** (value): A way for one task to pass things to another, or to the rest of the program. `Send` puts something in, and things come out in the order they went in. A channel carries one kind of value, as in `a channel of text`.

**Delivery** (value): The next thing to come out of a channel. If nothing is there yet, the program waits until something is. If nothing can ever come, it stops and says so.

**Close** (instruction): Says that nothing more is going into a channel. What is already in it still comes out. After that, every delivery is `void`.
