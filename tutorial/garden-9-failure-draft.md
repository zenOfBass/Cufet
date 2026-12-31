# Garden: Failure (draft)

A place in the garden, reached from Objects on the map. Built 2026-12-26 at `?at=failure`.

★ Nothing needs Objects, or anything its story said. It leans on lesson 7's series and `For each`, lesson 8's functions, and lesson 9's `but void is`.

The rabbits need it: rain is coming, and Hopper wants to dig a burrow to sit in. He tries four places. What the program prints is where they can dig, and why they can't dig in the others.

★ The last place failed because "somebody lives there", so there is a burrow there already, and the rabbits move in. The reason is what gets them out of the rain. `but on failure 0` would have lost it, which is what beat 1 is for. Nobody in the lesson says any of that.

★ The puzzle is where the `Try` goes. Beat 4 shows one round the whole loop, and what that does. Nobody says to put it inside until the player asks for a hint or gets it wrong.

## Opening

*In the garden, at dusk.*

> **Grace:** I felt a drop on my ear. It's going to rain, Hopper.
>
> **Hopper:** Then let's dig a burrow to sit in! I tried by the gate. That's twenty minutes.
>
> **Grace:** And by the wall?
>
> **Hopper:** Can't be done. Too many *stones!*
>
> **Grace:** So when you dig, I get a number of minutes, or I get the reason you couldn't. I'll write that down.

## Beat 1: a stand-in (Predict)

*Grace writes:*

```cufet
Bind number or failure to dig, given (the text spot):
    If spot is "by the wall", return a failure "too many stones".
    Return 20.
Done.
State cast dig on ("by the wall") but on failure 0.
```

> **Grace:** `number or failure` means `dig` gives back a number, or a **failure**, with a reason in it.
>
> **Grace:** What will it say for the wall, friend?

Options: `0` (right); `too many stones`; `20`.

- `0`: **Hopper:** *Zero* minutes! I'm the fastest digger there is!
- `too many stones`: **Grace:** That's the reason it failed. But the last line says what to use if it fails, and that's `0`.
- `20`: **Grace:** That's for a place where he *can* dig. By the wall, it gives back a failure before it gets that far.

*Whichever they chose:*

> **Grace:** `but on failure` works like `but void is`: it says what to use instead.
>
> **Hopper:** But it isn't zero minutes. It can't be done at all, and now nobody can tell!

*Found: Failure, But on failure.*

## Beat 2: one thing or the other (Predict)

> **Grace:** Cufet won't let you ignore a failure, either. A program that casts `dig` has to say what happens if it fails. Here's another way to do that.

*Grace writes:*

```cufet
Bind number or failure to dig, given (the text spot):
    If spot is "by the wall", return a failure "too many stones".
    Return 20.
Done.
Try to:
    State cast dig on ("by the wall").
    State "Start digging!".
Done.
In case of failure:
    State "Can't dig there.".
Done.
```

> **Hopper:** What will this one say?

Options: `Can't dig there.` (right); `Start digging!`, then `Can't dig there.`; `Start digging!`.

- `Can't dig there.`: **Hopper:** It never got as far as "Start digging!" That's good. My paws are *sore*.
- `Start digging!`, then `Can't dig there.`: **Grace:** As soon as something in a `Try` fails, the rest of it is skipped. So it never gets to "Start digging!"
- `Start digging!`: **Grace:** That's what it would say by the gate. By the wall `dig` fails, so the rest of the `Try` is skipped.

*Whichever they chose:*

> **Grace:** It goes straight to `In case of failure`. And when nothing fails, that part is skipped instead.

## Beat 3: the reason (Predict)

> **Hopper:** I told you *why* I can't dig there, too! The reason's still in there. Watch!

*Hopper writes:*

```cufet
Bind number or failure to dig, given (the text spot):
    If spot is "by the wall", return a failure "too many stones".
    Return 20.
Done.
Try to:
    State cast dig on ("by the wall").
    State "Start digging!".
Done.
In case of failure:
    State "Can't dig there: {the message of the failure}.".
Done.
```

> **Hopper:** What will it say now?

*The player types what it will say: `Can't dig there: too many stones.` A wrong guess is never a fail.*

> **Grace:** The words after `return a failure` are its **message**. Inside `In case of failure`, you can ask for it.

*Found: Try.*

## Beat 4: a Try round the whole loop (Predict)

> **Hopper:** Let's do both places at once!

*Hopper writes:*

```cufet
Bind number or failure to dig, given (the text spot):
    If spot is "by the wall", return a failure "too many stones".
    Return 20.
Done.
Define spots as a series with ("by the wall", "by the gate").
Try to:
    For each spot in spots, repeat:
        State "{spot}: {cast dig on (spot)} minutes".
    Done.
Done.
In case of failure:
    State the message of the failure.
Done.
```

> **Hopper:** First the wall, then the gate. Bet you can't guess what it says!

Options: `too many stones` (right); `too many stones`, then `by the gate: 20 minutes`; `by the gate: 20 minutes`.

- `too many stones`: **Hopper:** You guessed! It never even *tried* the gate!
- `too many stones`, then `by the gate: 20 minutes`: **Grace:** It looks that way! But the wall comes first, and it fails. That skips the rest of the `Try`, and the gate is in there.
- `by the gate: 20 minutes`: **Grace:** The wall comes first, and it fails. That skips the rest of the `Try`, and the gate is in there.

*Whichever they chose:*

> **Grace:** The whole loop is inside one `Try`. So one failure ends all of it.
>
> **Hopper:** Then give every place a `Try` of its *own!*

## Beat 5: every place (Make)

> **Hopper:** I'll go and try some more places!

*Hopper goes off.*

*Hopper comes back.*

*Hopper writes:*

```cufet
Bind number or failure to dig, given (the text spot):
    If spot is "by the wall", return a failure "too many stones".
    If spot is "by the oak", return a failure "too many roots".
    If spot is "under the hedge", return a failure "somebody lives there".
    Return 20.
Done.
Define spots as a series
    with ("by the wall", "by the gate", "by the oak", "under the hedge").
```

> **Hopper:** *Phew!* Four places. I wrote down how every one of them went.
>
> **Grace:** Where can we dig, friend? And where we can't, say *why*. Quick, I felt another drop!

*Task: "Go through `spots`, and try to dig at each one. Say how many minutes it takes. If it fails, say the reason." Done when it says this, judged on the words only, Hopper's lines are as they were, a loop goes through the places, and no place, minutes or reason is typed in by hand. The same things in the player's own words count too:*

```output
by the wall: too many stones
by the gate: 20 minutes
by the oak: too many roots
under the hedge: somebody lives there
```

### The hint ladder

1. > **Grace:** Every place needs a `Try` of its own. So the `Try to:` and its `In case of failure:` both go inside the `For each`.
2. > **Hopper:** Use holes! `"{spot}: {cast dig on (spot)} minutes"` for when it works, and `"{spot}: {the message of the failure}"` for when it doesn't.
3. > **Grace:** Here it is. Type it yourself, under Hopper's lines:
   >
   > `For each spot in spots, repeat:`
   > `    Try to:`
   > `        State "{spot}: {cast dig on (spot)} minutes".`
   > `    Done.`
   > `    In case of failure:`
   > `        State "{spot}: {the message of the failure}".`
   > `    Done.`
   > `Done.`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| The same thing in other words (right, and is done) | **Grace:** In your own words, too! And I can still tell what went wrong, and where. |
| Exception for failure | **Grace:** That's for another kind of trouble. What `dig` gives back is a failure, so it's `In case of failure:`. |
| A failure thrown | **Hopper:** `dig` says when it fails, all by itself! Ask it in a `Try to:`, and say why in `In case of failure:`. |
| Another word for In case of failure | **Hopper:** The words are `In case of failure:`! They go right after the `Try`'s own `Done.` |
| A Try with no In case | **Grace:** That tries, but it doesn't say what to do if it fails. After the `Try`'s `Done.` comes `In case of failure:`, with a `Done.` of its own. |
| But void is for a failure | **Grace:** `but void is` is for when nothing comes back. Something does come back here: a failure, with a reason in it. Use `Try to:` and `In case of failure:`. |
| Dig cast again in In case of failure | **Grace:** Your `Try` is right! But inside `In case of failure:`, `dig` has failed already, and casting it again could fail again. Say why it failed instead: `the message of the failure`. |
| The failure not handled | **Grace:** `dig` can fail, so you have to say what happens then. Put the line that casts it in a `Try to:`, with an `In case of failure:` after it. |
| Asked with is a failure | **Grace:** You can't ask it with an `If`. A `Try to:` does the asking: when something in it fails, `In case of failure:` is what happens. |
| Passed off to nobody | **Grace:** There's nobody out here to pass it to. Deal with it yourself, with `Try to:` and `In case of failure:`. |
| Words to stand in for a number | **Grace:** `dig` gives back a number, so only a number can stand in for it. And we'd still lose the reason! Use `Try to:` and `In case of failure:`. |
| The reason asked for without a Try | **Grace:** There's only a failure to ask about inside `In case of failure:`, and that comes after a `Try to:`. |
| In case before the Try | **Hopper:** The `Try to:` goes first! Then `In case of failure:`, for if it goes wrong. |
| More than one failure | **Hopper:** It's `In case of failure:`, just the one! |
| In case with no Try at all | **Grace:** There's no `Try to:` for that to go with. The line that casts `dig` goes inside a `Try to:`, and `In case of failure:` comes after its `Done.` |
| No Done before In case | **Grace:** The `Try to:` needs its own `Done.`, just before `In case of failure:`. |
| Try without to | **Hopper:** It's `Try to:`, with a `to`! |
| A name for the failure | **Grace:** You don't have to name it. It's just `In case of failure:`, and in there it's always called `the failure`. |
| In case of failure without its colon | **Grace:** `In case of failure:` ends with a colon, and what to do goes on the lines under it. |
| More on the line after Try to | **Grace:** `Try to:` is a line of its own, and it ends with a colon. What to try goes on the lines under it. |
| Three Dones, and one missing | **Hopper:** You need three of them! A `Done.` for the `Try`, one for `In case of failure`, and one for the loop. |
| Four Dones | **Grace:** There's one `Done.` too many. You need three: for the `Try`, for `In case of failure`, and for the loop. |
| The spot gone with the loop | **Grace:** There's no `spot` once the loop has ended, and your `In case of failure:` comes after it. Put the whole `Try` inside the `For each`. |
| The failure gone with its block | **Grace:** The failure's gone after that `Done.` Ask for its message while you're still inside `In case of failure:`. |
| The minutes gone with the Try | **Grace:** If the `Try` failed, that was never defined at all. Say it inside the `Try`, as soon as you have it. |
| The failure itself | **Hopper:** That's the whole failure! You only want its words: `the message of the failure`. |
| Message with no the | **Grace:** It needs a `the` in front: `the message of the failure`. |
| The message of nothing | **Hopper:** The message of *what?* Say all of it: `the message of the failure`! |
| Another word for message | **Grace:** The words in a failure are called its `message`: `the message of the failure`. |
| The reason by another name | **Grace:** In a failure, the reason is called its `message`. Ask for `the message of the failure`. |
| Dig with no cast | **Hopper:** `dig` is a function, so it needs a `cast`: `cast dig on (spot)`! |
| Cast dig without on | **Grace:** The place goes after an `on`: `cast dig on (spot)`. |
| Holes with no quote marks round them | **Hopper:** Holes only work inside quote marks! Put one at the start, and one at the end. |
| A hole left open | **Grace:** One of your holes has no `}` to end it. |
| All the places at once | **Hopper:** I can't dig in four places at once! Go through `spots` with `For each`, and ask about one `spot`. |
| No loop through the places | **Grace:** There's no `spot` yet. The loop makes one each time around: `For each spot in spots, repeat:`. |
| The place and the minutes, not in holes | **Hopper:** Put them both in holes, in one text! `"{spot}: {cast dig on (spot)} minutes"`. |
| Dig changed, and refused | **Grace:** That's about `dig`, and Hopper's lines were right the way they were. Put them back, and write yours underneath. |
| Nothing under the places | **Hopper:** That's only what I wrote! Go through `spots`, underneath. |
| The digging changed | **Hopper:** I dug all those holes *myself!* Put my lines back the way they were, and write yours underneath. |
| Every place at once | **Hopper:** That's all of them at once! Go through them one at a time, and try to dig. |
| Dug at the word spot | **Hopper:** That digs at the same words every time! Give it the variable, with no quote marks: `cast dig on (spot)`. |
| Stopped at the wall | **Hopper:** It stopped at the wall, and never tried the rest! Put the `Try` *inside* the loop, so every place gets its own. |
| Only the reasons typed in | **Grace:** Right words, and `dig` gave you the minutes! But you typed the reasons in yourself. Let the failure give you those. |
| Only the minutes typed in | **Grace:** Right words, and the failure gave you the reasons! But you typed the minutes in yourself. Let `dig` give you those. |
| The reasons typed in | **Grace:** Right words! But you typed them in yourself. Let `dig` give you the minutes, and let the failure give you the reason. |
| One place after another | **Grace:** Right words! But he might try more places yet. Go through `spots` with `For each`, and it won't matter how many there are. |
| A stand-in for the reason | **Grace:** That only puts something in its place, and we need to know *why* it failed. Use `Try to:` and `In case of failure:`. |
| The words of the digging | **Hopper:** It only said the words! What it should work out goes in curly brackets, like `{spot}`. |
| The places on lines of their own | **Grace:** Everything we need is there. Put each place on the same line as its answer, with holes: `"{spot}: {the message of the failure}"`. |
| The reason with no place | **Grace:** Too many stones *where?* Say the `spot` first, on the same line: `"{spot}: {the message of the failure}"`. |
| The minutes with no place | **Grace:** Twenty minutes *where?* Say the `spot` first, on the same line. |
| The gate left out | **Hopper:** Where's the gate? That one *worked!* Say how many minutes it takes, inside the `Try`. |
| The failures left out | **Grace:** That's the one that worked. For the others, say the reason, inside `In case of failure:`. |
| Twenty of what | **Hopper:** Twenty *what?* Put `minutes` after it! |
| Only one minute | **Hopper:** Twenty *minute?* It's `minutes`, with an `s`! |
| The places and more | **Grace:** Everything we need is there, and then some. Say one line for each place. |
| Where it failed, but not why | **Grace:** That's where we can't dig. But *why* can't we? Ask for `the message of the failure`. |

*Done:*

> **Grace:** Every place tried, friend, and a reason for each one that failed.
>
> **Grace:** By the gate, then. That's twenty minutes.

*It starts to rain.*

> **Hopper:** We don't *have* twenty minutes!
>
> **Grace:** Hopper... *who* lives under the hedge?
>
> **Hopper:** We do *now*.

*Hopper goes off.*

*Grace goes off.*

*The map opens.*

---

## For the Field Guide

Numbered after Books and before Maps (Failure is two places from Void, by way of Objects).

**Failure** (value): What a function gives back when it could not do its job, with the reason in words. `number or failure` says a function may give one back, and `return a failure` does it.

**But on failure** (instruction): Gives a value to use in place of a failure. The reason is lost.

**Try** (instruction): Does what is in its block. If something there fails, the rest of the block is skipped, and `In case of failure:` is done instead. In there, `the message of the failure` is the reason.
