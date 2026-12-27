# Garden: Reading input (draft)

A place in the garden, reached from Files on the map. Built 2026-12-27 at `?at=input`.

★ It leans on the nine lessons only, and most on lesson 9's `void` and `but void is`. Nothing of Files' is needed, and a text converted to a number is shown here for the first time.

★ The player is somebody in this one. A rabbit that is eating can only see lettuce, so friend watches for the farmer, and the program is how the rabbits ask. After the exercise it is run once more, for real, and what the rabbits do goes by the player's own answer.

★ The program stops and asks, in the output box, with **Answer** and **No answer**. Once the player's own answer has been shown, the page runs the program again with answers of its own, so one that is right for 25 and wrong for 4 is found out.

## Opening

*In the garden, at dusk. Six big heads of lettuce stand in a row between the rabbits.*

> **Hopper:** *Lettuce!*
>
> **Grace:** Wait, Hopper. Somebody has to watch for the farmer.
>
> **Hopper:** *You* watch!
>
> **Grace:** I can't watch and eat. When I'm eating, all I can see is lettuce.
>
> **Hopper:** Our friend could watch!
>
> **Grace:** Our friend *could* watch. Then we need a program that asks.

## Beat 1: it stops, and waits (run it, then Predict)

*Hopper writes:*

```cufet
State "What can you see, friend?".
Define seen as read a line from the input but void is "nothing".
State "{seen}? Oh no!".
```

> **Grace:** **The input** is what you type while a program is running. When it gets to `read a line from the input`, it stops, and waits for you.

*The player runs it, and answers whatever they like. If they wait:* **Hopper:** Press Run! What can you *see?*

> **Hopper:** That sounds *terrible!*
>
> **Grace:** You'd say that about anything, Hopper.

> **Grace:** Now say you're too busy to answer, friend. What will it say then?

*The page answers it: no answer.* Options: `nothing? Oh no!` (right); `void? Oh no!`; `? Oh no!`.

- `nothing? Oh no!`: **Hopper:** *Nothing?!* That's the *worst* kind!
- `void? Oh no!`: **Grace:** You're close! No answer is `void`. But `but void is` says what to use in its place.
- `? Oh no!`: **Grace:** That's what it says if you answer with an empty line. No answer at all is something else.

*Whichever they chose:*

> **Grace:** When there's no line to read, you get `void`. That's why there's a `but void is` after it.

*Found: The input.*

> **Grace:** What we *really* need to know is how far away the farmer is.
>
> **Hopper:** And how many bites I can *have!*
>
> **Grace:** We need ten steps to get back to the hedge. After that, there's time for one bite for every step.
>
> **Hopper:** So it's the steps, minus ten!

## Beat 2: what you type is a text (Will it run?)

*Hopper writes:*

```cufet
State "How many steps away is the farmer?".
Define steps as read a line from the input but void is "0".
State steps - 10.
```

Options: Runs; Refused (right).

- Runs: **Grace:** It looks like it should! But Cufet won't take ten away from a text.
- Refused: **Hopper:** It won't take ten away from a *text!*

*Whichever they chose:*

> **Grace:** What you type is always a text, even when it looks like a number. `converted to number` makes a number out of it.

## Beat 3: `converted to number` (Predict)

*Grace writes:*

```cufet
State "How many steps away is the farmer?".
Define answer as read a line from the input but void is "".
Define steps as answer converted to number but void is 0.
State steps.
```

> **Grace:** If you type `25`, then `answer` is a text, and `steps` is the number 25.
>
> **Hopper:** What if our friend types `lots`?

*The page answers it: `lots`.* Options: `0` (right); `lots`; `4`.

- `0`: **Hopper:** `lots` isn't a number!
- `lots`: **Grace:** That's `answer`. But `lots` isn't a number, so `steps` can't be `lots`.
- `4`: **Grace:** It does have four letters! But nothing here counts them.

*Whichever they chose:*

> **Grace:** A text that isn't a number converts to `void`, and then we use 0.
>
> **Hopper:** *Zero* steps? That's right *behind* us!
>
> **Grace:** If we don't know where the farmer is, that's the safest thing to think.

*Found: Converted to number.*

> **Grace:** Your turn, friend. Ask how far away the farmer is, and tell us how many bites we've got.
>
> **Hopper:** And if we haven't got any, tell us to *run!*

## Beat 4: how many bites (Make)

*Task: "Ask how many steps away the farmer is. If it's more than 10, say how many bites there's time for: one for every step after the tenth. If it isn't, say `Run!`. If the answer isn't a number, or there's no answer, say `Run!` then, too." Make it say, when you answer 25:*

```output
15 bites!
```

*Done when it says something before it reads, reads once, and is right for each of the page's answers: `25`, `12`, `10`, `4`, `lots`, no answer. The bites have to be worked out and called something, and `Run!` said for the last four.*

### The hint ladder

1. > **Grace:** Ask the question, read the answer, and convert it to a number, the way I did. Then all it needs is an `If`.
2. > **Hopper:** `If steps is greater than 10, state "{steps - 10} bites!".` And then an `Otherwise`, for running!
3. > **Grace:** Here it is. Type it yourself, and then try it with different answers:
   >
   > `State "How many steps away is the farmer?".`
   > `Define answer as read a line from the input but void is "".`
   > `Define steps as answer converted to number but void is 0.`
   > `If steps is greater than 10, state "{steps - 10} bites!".`
   > `Otherwise, state "Run!".`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| The answer might be void | **Grace:** There might be no answer, and then it's `void`. Say what to use in its place: `read a line from the input but void is ""`. |
| The number might be void | **Grace:** Not every answer is a number, so what you convert might be `void`. Say what to use then: `converted to number but void is 0`. |
| A number in place of the answer | **Grace:** What you read is a text, so what you use in its place has to be a text, too: `but void is "0"`, in quote marks. |
| A text in place of the number | **Grace:** Once it's converted, it's a number, so what you use in its place has to be a number, too: `but void is 0`, with no quote marks. |
| Ten taken from a text | **Grace:** What you type is a text, even when it's `25`. Make a number out of it first, with `converted to number`. |
| A text compared with ten | **Grace:** That's asking if a text is more than 10. Make a number out of it first, with `converted to number`. |
| Asking after a void that's gone | **Grace:** It can't be `void` any more: your `but void is` has already put something in its place. So there's nothing to ask. |
| The input converted | **Grace:** That converts the input itself, before anything's been read from it. Read the line and give it a name, and then convert that. |
| Read and converted in one line | **Grace:** That's a lot for one line. Read the answer on one, and convert it on the next. |
| One variable for both | **Grace:** A variable that holds a text always will. Give the number a name of its own. |
| Another way to ask | **Hopper:** Asking takes two lines! `State` says the question, and then `read a line from the input` waits for the answer. |
| Read as an instruction of its own | **Grace:** Reading gives you a line, so say what to keep it in: `Define answer as read a line from the input but void is "".` |
| Read from somewhere else | **Hopper:** It's called `the input`! `read a line from the input`. |
| Read with some words missing | **Grace:** The words are `read a line from the input`. |
| Another way to convert | **Grace:** To make a number out of `answer`, say `answer converted to number`. |
| A variable called input | **Grace:** `input` already means what you type. Call it something else, like `answer`. |
| The input itself | **Grace:** That's the input itself, before anything's been read from it. `read a line from the input` gives you what was typed. |
| It never asked | **Hopper:** It never waited for an *answer!* **Grace:** After the question, it needs a `read a line from the input`. |
| Asked more than once | **Grace:** It wants another answer after the first. Read one line, once, give it a name, and use the name. |
| No question | **Hopper:** It's waiting, and it didn't say what *for!* **Grace:** Put a `State` before it, with the question. |
| The answer said back | **Grace:** It read your answer. Now make a number out of it, and work out the bites. |
| The taking away said out loud | **Grace:** It says the taking away out loud, and doesn't do it. Put all of it in the curly brackets: `{steps - 10}`. |
| All the steps for bites | **Grace:** Twenty-five bites, and the farmer's here before we're at the hedge! Take the ten steps off first: `steps - 10`. |
| The bites typed in | **Grace:** That's right for 25, but it says the same for 12. Work it out from the answer, in curly brackets: `{steps - 10}`. |
| Eat or run the wrong way round | **Hopper:** It's the wrong way round! We run when the farmer's *close!* |
| Bites and running | **Hopper:** Fifteen bites, and *run?* Which one?! **Grace:** It should only say one of them. Put `Otherwise` in front of the second. |
| Run, whatever the answer | **Hopper:** But the farmer's twenty-five steps away! I can have *fifteen bites!* |
| Run too soon | **Hopper:** If you say 12, it tells us to run! That's *two bites!* **Grace:** We run when it isn't more than 10. |
| Bites below nothing | **Grace:** If you answer 4, it says there's time for minus six bites. When it isn't more than 10, it should say `Run!`. |
| Close, and nothing said | **Grace:** If you answer 4, it doesn't say a thing. Add an `Otherwise`, and tell us to run. |
| Close, and still eating | **Grace:** If you answer 4, it doesn't tell us to run. The farmer's nearly here! |
| No telling, and still eating | **Grace:** If you answer `lots`, or don't answer, we don't know where the farmer is, and it doesn't tell us to run. What do you use in place of `void`? 0 would do it. |
| Ten steps, and still eating | **Grace:** If you answer 10, we need every one of those steps to get back to the hedge. It should tell us to run then, too. |
| A bite count, and nothing else | **Hopper:** Fifteen *what?* Say it's *bites!* |
| Answered, and nothing said | **Hopper:** I'm *waiting!* How many bites have I got? |

*Done:*

> **Hopper:** It even knows about `lots`!
>
> **Grace:** Then this time it's real. Have a good look around, friend.

## For real

*The player runs it, and answers whatever they like. If they wait:* **Hopper:** How far away is the *farmer?*

### If it said how many bites

*They hop to the lettuces, one at each end, and eat their way to the middle. Then they hop home.*

> **Hopper:** How far away is the farmer *now?*
>
> **Grace:** I don't know. It only asked once.
>
> **Hopper:** ...
>
> **Grace:** *Run!*

### If it said `Run!`

> **Hopper:** But I haven't had a single *bite!*
>
> **Grace:** *Hopper!*

### Either way

*Grace goes off.*

*Hopper goes off.*

*The map opens.*

---

## For the Field Guide

Numbered last (Reading input is four places from Void, by way of Objects, Failure and Files).

**The input** (value): What is typed while a program is running. `read a line from the input` stops, waits for a line, and gives it as a text. If no more is coming, it gives `void`.

**Converted to number** (instruction): Makes a number out of a text. A text that is not a number gives `void`, so it needs a `but void is`.
