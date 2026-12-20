# The way in: a first draft

Not a lesson: nothing new is taught. It's the scene between the trunk and the garden, with one small program made only of things the player already knows. It should take two or three minutes.

It opens where lesson 9 ended. Maria has said "You'll find your way out through the garden," and the rabbits have said good little rabbits never go in there.

What it has to do:

1. Get them to the wall, and in.
2. Show that they're looking for a hole. (There isn't one, and nobody says so.)
3. Give the player their first choice of where to go.

**The strip** is the bottom of an old stone wall, with grass in front. It's evening.

---

## At the wall

*The pond is gone. A stone wall runs the whole width of the strip, taller than they are. Grace and Hopper hop in and sit down in front of it.*

> **Hopper:** There it is. The garden wall.
>
> **Grace:** Ten hops away, and we've never once gone to look.
>
> **Hopper:** If there's a way out in there, it'll be a hole. It's *always* a hole.
>
> **Grace:** Then first we need a hole to get in by.

## The whole wall (Predict)

*Hopper hops along the wall and back, sniffing. Then he writes:*

```cufet
Define wall as a series with ("stone", "stone", "gate", "stone").
For each part in wall, repeat:
    If part is "hole", state "A way in!".
Done.
State "That is the whole wall.".
```

> **Hopper:** I wrote down every bit of it. Now Cufet can look for the hole!
>
> **Grace:** What will it say, friend?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** Only `That is the whole wall.`
- **B.** `A way in!`, then `That is the whole wall.`
- **C.** `A way in!` four times, then `That is the whole wall.`

*The player picks one and presses Run.*

```output
That is the whole wall.
```

**If they chose A:**

> **Grace:** Right. It asked about all four parts, and none of them is a hole.

**If they chose B or C:**

> **Grace:** It asked all four parts, "are you a hole?" And the answer was no, every time.

*Whichever they chose:*

> **Hopper:** No hole. Not one!
>
> **Grace:** Hopper. What's the third one?
>
> **Hopper:** The third one? That's just the gate.
>
> **Grace:** ...
>
> **Hopper:** ...Oh.

## Ask again (Modify)

> **Hopper:** Friend! Ask the wall about the *other* thing!

*The editor holds the same program. The output box keeps the task under **Your task:**, "Change one word, so it finds the gate." Done when the output is this, and the program still has its loop:*

```output
A way in!
That is the whole wall.
```

> **Hopper:** A way in!

### The hint ladder

1. > **Grace:** It's the question that has to change, not the wall.
2. > **Hopper:** It's still looking for a hole! What should it look for?
3. > **Grace:** Here it is. Type it yourself:
   >
   > `If part is "gate", state "A way in!".`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| Changes `"gate"` in the series to `"hole"` | Prints the right lines, but isn't done | **Grace:** Now you've put a hole in the wall! Leave the wall as it is, and change the question. |
| `If part is gate, …` | `That doesn't work: 'gate' isn't defined.` and more | **Grace:** `"gate"` is text, so it needs its quote marks. |

## The gate

*A gate stands in the middle of the wall. Hopper hops up to it and puts one paw on it. It swings open.*

> **Hopper:** It's open.
>
> **Grace:** Was it open yesterday?
>
> **Hopper:** I never looked.

*For a moment nobody moves. Then Grace goes first.*

> **Grace:** Stay close, friend.

*They hop through. The wall slides away behind them.*

## Inside

*The strip is the garden, at dusk. Tall flowers sway. Nobody is there.*

> **Hopper:** *(very small letters)* Is it safe?
>
> **Grace:** It's big.
>
> **Hopper:** Where do we look first?
>
> **Grace:** Let's ask our friend.

*Four things stand along the strip. Each has a small sign with its name. The player clicks the one they want:*

| What's there | Where it goes | What its sign says |
| --- | --- | --- |
| A flower bed | Objects | **Making your own things** |
| A row of seed packets | Records | **Things with labels** |
| A signpost | Text | **Taking words apart** |
| A pile of books left on a bench | Books | **Tools somebody left for us** |

*Once one is finished, the player comes back here. The finished one is lit, and whatever it opened up has appeared.*

---

## Things to decide

- **The gate.** The design says the story has no gates, meaning no "you've passed, now you're Real" moments. This one gives nothing out and tests nobody. But if it feels too close, the same scene works with a low place in the wall.
- **Nobody says what the open gate means.** It's the ending in small: the way was always open, and they'd never looked. I'd leave it there and never mention it again.
- **Hopper in very small letters** would be a new trick for the bubbles, for whispering.
- **The four signs** are my guesses at saying what a topic is to somebody who doesn't know its name yet.
- **The four choices** come from the curriculum net. Only the flower bed would work at first; the rest would be there, but with their signs still blank.
