# Garden: Tasks (draft)

A place in the garden, reached from Rabbits on the map. Built 2026-12-27 at `?at=tasks`.

★ It leans on Rabbits' `Pull a rabbit.` and its `Done.`, and on the nine lessons. Nothing Rabbits' story said is needed.

★ The rabbits need it: there are two raspberry bushes, it is nearly dark, and there is only time for one. Neither of them can be trusted to count without eating. So the rabbit they pull sends two little ones off at once, and what the program says is which bush they go to.

★ What is on the bushes is what is in the program: 2, 0 and 3 berries on the left one's branches, and 1, 4 and 2 on the right one's. A little rabbit goes to each bush the program sends a task to, and the big one waits for them, as its `Done.` does.

★ Which task goes first is never asked, because Cufet doesn't promise it. The first prediction asks what can be counted on.

★ Taught: `Have rabbit start a task`, that a `Done.` waits for all of them, that a task can't change what is outside it, a task's name, and `the awaited result of`. Left for later places: a task that fails, channels, and which tasks run when (Composition modes).

## Opening

*In the garden, at dusk. A raspberry bush stands on each side of the middle.*

> **Hopper:** *Raspberries!* Two whole bushes!
>
> **Grace:** It's nearly dark. We only have time for one of them. Which one has more?
>
> **Hopper:** You count that one, and I'll count this one!
>
> **Grace:** You'd eat them, Hopper.
>
> **Hopper:** I'd count them *first!*
>
> **Grace:** We'll pull a rabbit. It can send somebody to both of them at once.

## Beat 1: both at once (Predict)

*Grace writes:*

```cufet
Pull a rabbit.
    Have rabbit start a task:
        State "Looking at the left one!".
    Done.
    Have rabbit start a task:
        State "Looking at the right one!".
    Done.
    State "Off they go!".
Done.
State "Everybody's back!".
```

> **Grace:** `Have rabbit start a task:` sends a little one off to do what's in the block. The rabbit doesn't wait for it, so they can both be off at once.
>
> **Hopper:** How many little ones does it *have?*
>
> **Grace:** It's a rabbit, Hopper.

*Which of these can you be sure of?* Options: `Everybody's back!` comes last (right); `Looking at the left one!` comes first; `Off they go!` comes first.

*A small brown rabbit hops in between the bushes. Two little ones set off from it at once, one to each bush, look up at the berries, and come back. They all hop off together.*

- `Everybody's back!` comes last: **Hopper:** They all came *back!*
- `Looking at the left one!` comes first: **Grace:** It's the first one that gets started. But they're all off at once, so it might not be the first one to say anything.
- `Off they go!` comes first: **Grace:** It did this time! But nobody's waiting for anybody, so you can't count on it.

*Whichever they chose:*

> **Grace:** Once they're off, there's no telling who goes first. But the rabbit's `Done.` waits until every task is over. So what comes after it always comes last.

*Found: Task.*

> **Hopper:** But how many *are* there? They didn't say!
>
> **Grace:** Well, the left one has 2 on one branch, 0 on the next, and then 3.
>
> **Hopper:** Then they can write that *down* for us!

## Beat 2: a task can't change what is outside it (Will it run?)

*Hopper writes:*

```cufet
Define berries as 0.
Pull a rabbit.
    Have rabbit start a task:
        The berries becomes 2 + 0 + 3.
    Done.
Done.
State berries.
```

Options: Runs; Refused (right).

- Runs: **Grace:** It looks like it should! But whose `berries` would the task be changing?
- Refused: **Hopper:** But I made it *for* them!

*Whichever they chose:*

> **Grace:** A task gets its own copy of whatever it uses from outside. If it changed its copy, ours would still be 0. So Cufet doesn't let it.
>
> **Hopper:** Then how do they *tell* us?

## Beat 3: what it brings back (Predict)

*Grace writes:*

```cufet
Pull a rabbit.
    Have rabbit start a task as left:
        Return 2 + 0 + 3.
    Done.
    State the awaited result of left.
Done.
```

> **Grace:** With `Return`, the way a function does. `as left` gives the task a name, and `the awaited result of left` is what it brings back.

Options: `5` (right); `left`; Nothing: it isn't back yet.

*The brown rabbit hops in again, and one little one goes to the left bush and back. They hop off.*

- `5`: **Hopper:** *Five!* On the left one!
- `left`: **Grace:** That's only what the task is called. What it brought back is the number.
- Nothing: it isn't back yet: **Grace:** It might not be! But that's what `awaited` is for.

*Whichever they chose:*

> **Grace:** However long the counting takes, the program waits there until that task is over.

*Found: Awaited result.*

## Beat 4: which has more (Make)

*Grace writes:*

```cufet
Pull a rabbit.
    Have rabbit start a task as left:
        Return 2 + 0 + 3.
    Done.
Done.
```

> **Grace:** That's the left one. Now you send somebody to the right one, friend: it has 1, 4 and 2. And then have it say which one has more.
>
> **Hopper:** And send them *both* before you wait for anybody! It's nearly *dark!*

*Task: "Start a second task, to count the right bush: 1, 4 and 2. Then compare what the two of them bring back, and say which bush has more: `Left!` or `Right!`" Make it say:*

```output
Right!
```

*Done when it says the right one and not the left, both tasks are started before anybody is waited for, it asks what both of them brought back, and an `If` compares the two with no number typed into it. It has to be able to say `Left!`, too.*

### The hint ladder

1. > **Grace:** The second task is like the first one: `Have rabbit start a task as right:`, and what it brings back, and its own `Done.` It goes after the first one's `Done.`
2. > **Hopper:** Then wait for one! `Define found as the awaited result of left.` **Grace:** And then it needs an `If`: is `found` less than `the awaited result of right`?
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Pull a rabbit.`
   > `    Have rabbit start a task as left:`
   > `        Return 2 + 0 + 3.`
   > `    Done.`
   > `    Have rabbit start a task as right:`
   > `        Return 1 + 4 + 2.`
   > `    Done.`
   > `    Define found as the awaited result of left.`
   > `    If found is less than the awaited result of right, state "Right!".`
   > `    Otherwise, state "Left!".`
   > `Done.`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| A task inside a task | **Grace:** The second task is inside the first one. Put it after the first one's `Done.`, so that the rabbit starts them both. |
| A rabbit that has a word too many | **Hopper:** It's only `rabbit`! `Have rabbit start a task`! |
| A task with no colon | **Grace:** That line ends with a colon. What comes after it, down to the task's `Done.`, is what the little one does. |
| Another way to start a task | **Grace:** The words are `Have rabbit start a task as right:`. |
| A task with no rabbit | **Grace:** The rabbit's gone by then, so nobody's there to start it. Put the task above the rabbit's `Done.` |
| A second task to ask for | **Grace:** No task has that name. Each one needs a name of its own, so you can ask for what it brings back: `Have rabbit start a task as right:`. |
| A task that says it | **Grace:** That task says something, but it doesn't bring anything back. To bring the number back, it has to `Return` it. |
| A number and nothing done with it | **Grace:** The task has the number. To bring it back, it has to `Return` it. |
| Branches not added up | **Grace:** Add them up, with a `+` between them: `1 + 4 + 2`. |
| A task that changes something outside | **Grace:** A task only has a copy of that. Have it `Return` the number, and ask for `the awaited result of` the task. |
| A Return outside a task | **Grace:** Only a task can `Return` something here. Out here, `State` says which bush it is. |
| Only the task's name | **Grace:** That's only what the task is called. What it brings back is `the awaited result of left`. |
| A variable with a task's name | **Grace:** That's already what the task is called. Give what it brings back another name, like `found`. |
| Asked for when the rabbit has gone | **Grace:** When the rabbit goes, so do its tasks, and what they brought back. Ask for it above the rabbit's `Done.` |
| A word Cufet keeps | **Grace:** Cufet uses that word for something else, so it can't be a name. Try another one, like `found`. |
| Another way to wait | **Grace:** The words are `the awaited result of left`. |
| A task or a rabbit with no Done | **Grace:** One block never ends. The rabbit's needs a `Done.`, and so does each task's. |
| Nobody sent | **Hopper:** Nobody went to *look!* **Grace:** Have the rabbit start a task for each bush. |
| Only one sent | **Grace:** That only sends somebody to one of them. Start another task, for the other bush, after the first one's `Done.` |
| Both bushes said | **Hopper:** It says *both!* We only have time for *one!* **Grace:** Ask which is more with an `If`, and put the other one after `Otherwise`. |
| How many, and not which | **Hopper:** That's how *many!* Which bush do we *go* to? |
| Nothing said about the bushes | **Hopper:** So which one *is* it? It never said! |
| The right bush counted wrong | **Grace:** The right bush has 1, 4 and 2 on its branches. Is that what the second task adds up? |
| The bush with fewer | **Grace:** There are 5 on the left one, and 7 on the right one. So that's the one with *fewer!* It's the wrong way round. |
| The bush typed out | **Hopper:** You just *said* right! **Grace:** It would say that even if the left one had more. Compare what they brought back, with an `If`. |
| Compared with a number typed in | **Grace:** You put that number in yourself. Compare what one of them brought back with what the other one did. |
| Only one waited for | **Grace:** It only asked one of them. To know which bush has more, it needs what they *both* brought back. |
| One after the other | **Hopper:** Hey! The second one didn't go until the first one was *back!* **Grace:** Start both of the tasks, and then wait. |
| Only one thing it can say | **Grace:** That's right. But if the left one had more, it wouldn't say so. Put that after an `Otherwise`. |

*Done:*

> **Hopper:** There they *go!*

*A small brown rabbit hops in between the bushes. Two little ones set off from it at once, one to each bush, look up at the berries, and come back. They all hop off together.*

> **Hopper:** It says *right!*
>
> **Grace:** Then right it is.

*Hopper and Grace hop to the right bush, one on each side, and eat every berry. Behind them, at the same time, the two little ones come back to the left bush, eat every berry there, and are gone before anybody turns round. Hopper and Grace hop home.*

> **Hopper:** There's still time for the *left* one!
>
> **Hopper:** ...Where did they all *go?*
>
> **Grace:** They did count them first.

*The map opens.*

---

## For the Field Guide

Numbered last (Tasks is four places from Void, by way of Objects, Modules and Rabbits).

**Task** (instruction): A block that runs beside the rest of the program. A rabbit starts it, and does not wait for it, so which of them goes first cannot be counted on. The rabbit's `Done.` waits until every task it started is over. A task cannot change a variable from outside it.

**Awaited result** (value): What a task gives back with `Return`. The task needs a name to ask for it by, as in `start a task as digger`. If the task is not over yet, the program waits there until it is.
