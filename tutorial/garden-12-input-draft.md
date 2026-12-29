# Garden: Reading input (draft)

A place in the garden, reached from Files on the map. Built 2026-12-27 at `?at=input`.

★ It leans on the nine lessons only, and most on lesson 9's `void` and `but void is`. Nothing of Files' is needed, and a text converted to a number is shown here for the first time.

★ Nothing here is asked that the player can't answer. The first version (the same day) had them watch for a farmer who isn't on the page, and count steps nobody could see. The user found it very confusing, and two of three play-testers couldn't tell why watching needed a program.

★ The rabbits need it: they are about to eat all six lettuces, and only friend knows how many friend would like. The program is how they ask. After the exercise it is run once more, for real, and they eat what the answer leaves them. Any answer is a true one.

★ Grace has already written the asking and the converting when the exercise starts, so the player types only what is new: the `If`, and what is left.

★ The program stops and asks, in the output box, with **Answer** and **No answer**. The box opens only when it is the player's turn: in the two predictions the question says what is answered, and the page shows it as part of what was said. Once the player's own answer has been shown in the exercise, the page runs the program again with answers of its own, so one that is right for 2 and wrong for 7 is found out.

## Opening

*In the garden, at dusk. Six big heads of lettuce stand in a row between the rabbits.*

> **Hopper:** *Lettuce!* There's six! That's *three* each!
>
> **Grace:** What about our friend?
>
> **Hopper:** ...*Two* each.
>
> **Grace:** They might not want two. Let's ask.
>
> **Hopper:** How? They're all the way out *there!*
>
> **Grace:** With a program. It can ask, and then wait for the answer.

## Beat 1: it stops, and waits (run it, then Predict)

*Grace writes:*

```cufet
State "Do you like lettuce, friend?".
Define answer as read a line from the input but void is "nothing".
State "You said {answer}!".
```

> **Grace:** **The input** is what you type while a program is running. When the program gets to `read a line from the input`, it stops, and a box opens for you to type in.

*The player runs it, and answers whatever they like. If they wait:* **Hopper:** Press Run, and tell us!

> **Hopper:** It *asked* you!
>
> **Grace:** And it didn't go on until you were ready.

> **Grace:** You don't have to answer. That's what the `No answer` button is for.
>
> **Hopper:** What does it say *then?*

*What will it say, if you press No answer?* Options: `You said nothing!` (right); `You said void!`; `You said !`.

- `You said nothing!`: **Hopper:** But it still said *something!*
- `You said void!`: **Grace:** You're close! No answer is `void`. But `but void is` says what to use in its place.
- `You said !`: **Grace:** That's what it says if you press Answer with nothing in the box: an empty line. No answer is no line at all.

*Whichever they chose:*

> **Grace:** With no answer, there's no line to read, so you get `void`. That's why there's a `but void is` after it.

*Found: The input.*

> **Hopper:** Now ask how *many!* There's six, so what our friend doesn't want is for *us!*

## Beat 2: what you type is a text (Will it run?)

*Hopper writes:*

```cufet
State "How many lettuces would you like?".
Define wanted as read a line from the input but void is "0".
State 6 - wanted.
```

Options: Runs; Refused (right).

- Runs: **Grace:** It looks like it should! But Cufet won't take a text away from six.
- Refused: **Hopper:** It won't take a *text* away from six!

*Whichever they chose:*

> **Grace:** What you type is always a text, even when it looks like a number. `converted to number` makes a number out of it.

## Beat 3: `converted to number` (Predict)

*Grace writes:*

```cufet
State "How many lettuces would you like?".
Define answer as read a line from the input but void is "0".
Define wanted as answer converted to number but void is 0.
State "You'd like {wanted}.".
```

> **Grace:** If you answer `2`, then `answer` is a text, and `wanted` is the number 2.
>
> **Hopper:** What if our friend says `lots`?

*What will it say, if you answer `lots`?* Options: `You'd like 0.` (right); `You'd like lots.`; `You'd like 4.`.

- `You'd like 0.`: **Hopper:** *None?!* Then I hope they say `lots`!
- `You'd like lots.`: **Grace:** That's `answer`. But `lots` isn't a number, so `wanted` can't be `lots`.
- `You'd like 4.`: **Grace:** It does have four letters! But nothing here counts them.

*Whichever they chose:*

> **Grace:** A text that isn't a number converts to `void`, and `but void is 0` makes that 0.

*Found: Converted to number.*

## Beat 4: how many are left (Make)

*Grace writes:*

```cufet
State "How many lettuces would you like?".
Define answer as read a line from the input but void is "0".
Define wanted as answer converted to number but void is 0.
```

> **Grace:** Your turn, friend. This asks how many you'd like. Now have it tell us how many that leaves.
>
> **Hopper:** What if they want *seven?*
>
> **Grace:** Then it should say there are only six.

*Task: "Finish the program, so that it says how many of the 6 lettuces the answer leaves for the rabbits. If the answer is more than 6, it should say `There are only 6!` instead." Make it say, when you answer 2:*

```output
4 left for the rabbits!
```

*Done when it says something before it reads, reads once, and is right for each of the page's answers: `2`, `5`, `6`, `7`, `10`, `lots`, no answer. What is left has to be worked out and called something, and more than 6 has to say there are only 6, and nothing about what is left.*

### The hint ladder

1. > **Grace:** `wanted` is how many you'd like. Take that away from 6, and it's how many are left. But when you'd like more than 6, it says something else, so it needs an `If`.
2. > **Hopper:** `If wanted is greater than 6, state "There are only 6!".` And then an `Otherwise`, with `6 - wanted` in curly brackets!
3. > **Grace:** Here it is. Type it yourself, and then try it with different answers:
   >
   > `State "How many lettuces would you like?".`
   > `Define answer as read a line from the input but void is "0".`
   > `Define wanted as answer converted to number but void is 0.`
   > `If wanted is greater than 6, state "There are only 6!".`
   > `Otherwise, state "{6 - wanted} left for the rabbits!".`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| The answer might be void | **Grace:** There might be no answer, and then it's `void`. Say what to use in its place: `read a line from the input but void is ""`. |
| The number might be void | **Grace:** Not every answer is a number, so what you convert might be `void`. Say what to use then: `converted to number but void is 0`. |
| A number in place of the answer | **Grace:** What you read is a text, so what you use in its place has to be a text, too: `but void is "0"`, in quote marks. |
| A text in place of the number | **Grace:** Once it's converted, it's a number, so what you use in its place has to be a number, too: `but void is 0`, with no quote marks. |
| The answer in place of the number | **Grace:** `answer` is the text you typed. The number is `wanted`, so use that one. |
| A sum with a text | **Grace:** What you type is a text, even when it's `2`. Make a number out of it first, with `converted to number`. |
| A text compared with six | **Grace:** That's asking if a text is more than 6. Make a number out of it first, with `converted to number`. |
| Asking after a void that's gone | **Grace:** It can't be `void` anymore: your `but void is` has already put something in its place. So there's nothing to ask. |
| The input converted | **Grace:** That converts the input itself, before anything's been read from it. Read the line and give it a name, and then convert that. |
| Read and converted in one line | **Grace:** That's a lot for one line. Read the answer on one, and convert it on the next. |
| One variable for both | **Grace:** A variable that holds a text always will. Give the number a name of its own. |
| Minus in words | **Grace:** To take one number from another, use `-`: `6 - wanted`. |
| Another way to ask | **Hopper:** Asking takes two lines! `State` says the question, and then `read a line from the input` waits for the answer. |
| Read as an instruction of its own | **Grace:** Reading gives you a line, so say what to keep it in: `Define answer as read a line from the input but void is "".` |
| Read from somewhere else | **Hopper:** It's called `the input`! `read a line from the input`. |
| Read with some words missing | **Grace:** The words are `read a line from the input`. |
| Another way to convert | **Grace:** `converted to number` makes a number out of a text, like `answer converted to number`. |
| A variable called input | **Grace:** `input` already means what you type. Call it something else, like `answer`. |
| The input itself | **Grace:** That's the input itself, before anything's been read from it. `read a line from the input` gives you what was typed. |
| It never asked | **Hopper:** It never waited for an *answer!* **Grace:** After the question, it needs a `read a line from the input`. |
| Asked more than once | **Grace:** It wants another answer after the first. Read one line, once, give it a name, and use the name. |
| No question | **Hopper:** It's waiting, and it didn't say what *for!* **Grace:** Put a `State` before it, with the question. |
| The answer said back | **Grace:** It read your answer. Now make a number out of it, and work out how many are left. |
| Answered, and nothing said | **Hopper:** So how many are *left?* It never said! |
| The taking away said out loud | **Grace:** It says the taking away out loud, and doesn't do it. Put all of it in the curly brackets: `{6 - wanted}`. |
| Taken away the wrong way around | **Grace:** If you answer 2, it says minus four! There are 6, and it's what you want that comes off: `6 - wanted`. |
| Only six, the wrong way around | **Hopper:** It's the wrong way around! It should only say that if you want *more* than six! |
| Only six, whatever the answer | **Hopper:** If you answer 2, it says there are only six! There's *plenty!* **Grace:** It should only say that when the answer's more than 6. |
| How many you want, not how many are left | **Grace:** That's how many you want. We need to know how many are left: `6 - wanted`. |
| How many are left typed in | **Grace:** That's right for 2, but it says the same for 5. Work it out from the answer, in curly brackets: `{6 - wanted}`. |
| Both said for seven | **Grace:** If you answer 7, it says there are only 6, and then it takes the 7 away all the same. Put `Otherwise` in front of the second. |
| Fewer than none left | **Hopper:** If you answer 7, it says there's *minus one* left! **Grace:** When the answer's more than 6, it should say `There are only 6!`. |
| Seven, and nothing said | **Grace:** If you answer 7, it doesn't say a thing. That's when it should say `There are only 6!`. |
| Seven, and something else said | **Grace:** If you answer 7, it doesn't say there are only 6. That's what we need to know! |
| Only seven is too many | **Grace:** That's right for 7, but if you answer 10, it doesn't say there are only 6. Ask if it's *greater than* 6. |
| Six is not too many | **Grace:** You could have all 6, and it would leave 0. It should only say there are only 6 when the answer's *more* than 6. |
| Nothing said for six | **Grace:** If you answer 6, that leaves 0 for us, and it doesn't say so. |
| No answer, and still some wanted | **Grace:** If you answer `lots`, or don't answer, that counts as 0, so it leaves all 6. What do you use in place of `void`? |
| Right for two, and not for five | **Grace:** That's right for 2, but if you answer 5, it doesn't say that leaves 1. Work it out from the answer: `{6 - wanted}`. |
| The wrong number left | **Grace:** If you answer 2, that leaves 4 for us, and it doesn't say so. There are 6, and what you want comes off. |
| How many, and not of what | **Hopper:** Four *what?* Say they're *left!* |

*Done:*

> **Hopper:** It *works!*
>
> **Grace:** That was only to try it out. This time, it's really us asking, friend.

## For real

*The player runs it, and answers whatever they like. If they wait:* **Hopper:** Press Run! How many do you *want?*

### If none are left for the rabbits

> **Hopper:** They want *all* of them?!
>
> **Grace:** That's what happens when you ask, Hopper.
>
> **Hopper:** ...Next time, let's not *ask.*

### If all six are left

*They hop to the lettuces, one at each end, and eat five of the six. Then they hop home.*

> **Grace:** There's still one left, Hopper.
>
> **Hopper:** It's for our friend. In case they change their *mind.*

### If some are left

*They hop to the lettuces, one at each end, and eat as many as the program said were left. Then they hop home.*

> **Hopper:** There's still some *there!*
>
> **Grace:** That's our friend's.
>
> **Hopper:** ...Can we ask them *again?*

### Whatever the answer

*Grace goes off.*

*Hopper goes off.*

*The map opens.*

---

## For the Field Guide

Numbered last (Reading input is four places from Void, by way of Objects, Failure and Files).

**The input** (value): What is typed while a program is running. `read a line from the input` stops, waits for a line, and gives it as a text. If no more is coming, it gives `void`.

**Converted to number** (instruction): Makes a number out of a text. A text that is not a number gives `void`, so it needs a `but void is`.
