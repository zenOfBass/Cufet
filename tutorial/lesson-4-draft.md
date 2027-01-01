# Lesson 4, becomes: a first draft

What's new in this lesson, one idea per beat:

1. `becomes` gives a variable a new value, from that line down.
2. A variable can become something worked out from its own old value.
3. Putting `becomes` lines in order (a countdown, with tiles).
4. A blank page: counting up, in sentences.

It opens where lesson 3 ended: Hopper has just said "I love becoming! It means we have a chance to
grow and be something new!"

---

## Beat 1: becoming something else (Predict)

> **Hopper:** Then let's do some becoming! Remember the program Cufet refused?

*Hopper changes the third line of the program from lesson 3:*

```cufet
Define answer as 7 * 7.
State "The answer is {answer}.".
The answer becomes 8 * 8.
State "The answer is {answer}.".
```

> **Hopper:** `Define` makes a new variable. `becomes` gives a new value to one you already have.
>
> **Grace:** And we write `The` in front, so the line starts with a capital, like a sentence.
>
> **Hopper:** Now, bet you can't guess what it says, friend!

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `The answer is 49.`, then `The answer is 64.`
- **B.** `The answer is 64.` twice
- **C.** `The answer is 49.` twice

*The player picks one and presses Run.*

```output
The answer is 49.
The answer is 64.
```

**If they chose A:**

> **Hopper:** Got it in one! The first sentence came before the change, and the second came after.

**If they chose B:**

> **Grace:** Cufet works from the top down. When it said the first sentence, the answer hadn't changed yet.

**If they chose C:**

> **Hopper:** Nope, it changed! The second one says 64.

*Whichever they chose, Grace sums it up:*

> **Grace:** `becomes` changes what a variable holds, from that line down. Everything above it saw the old value.

## Beat 2: one more than itself (Predict, typed)

*Grace clears the editor and writes three lines:*

```cufet
Define answer as 7 * 7.
The answer becomes answer + 1.
State "The answer is {answer}.".
```

> **Hopper:** Ooo, this one's my favorite. "The answer becomes answer plus one." Looks impossible, right? Nothing can be one more than itself!
>
> **Grace:** Type what you think it will say, friend.

*The player types a guess, then presses Run.*

```output
The answer is 50.
```

> **Hopper:** Here's the trick. `becomes` doesn't mean "is the same as". Cufet works out the right side first, using the answer as it is right now. Forty-nine, plus one.
>
> **Grace:** And then the answer becomes that. It was forty-nine, and then it *became* fifty.

*A wrong guess is never a fail. Running it shows the answer.*

## Beat 3: a countdown (put the lines in order)

> **Hopper:** I know what that's good for. A countdown! Three, two, one, go!

*Hopper gathers up a pile of tiles, hops out with it on his back, crouches, and flings the lot into the editor. Some of them are the same.*

> **Hopper:** Your turn, friend. Put them in order! Three, two, one, and then go!

*The editor shows seven tiles, shuffled:*

```cufet
State count.
The count becomes count - 1.
State "Go!".
State count.
Define count as 3.
The count becomes count - 1.
State count.
```

*Done when the output is:*

```output
3
2
1
Go!
```

> **Hopper:** Go! Go go go!

*Hopper dashes off the edge of the screen.*

> **Grace:** He'll be back.

### The hint ladder

1. > **Grace:** A variable has to be defined before anything else can use it. Which tile does that?
2. > **Hopper:** Say the number, then take one away, then say it again!
3. > **Grace:** Here's the order. Build it yourself:
   >
   > `Define count as 3.` · `State count.` · `The count becomes count - 1.` · `State count.` ·
   > `The count becomes count - 1.` · `State count.` · `State "Go!".`

### Reactions

| They build | What Cufet does | The rabbits say |
| --- | --- | --- |
| Two `State count.` tiles in a row | Runs, prints the same number twice | **Hopper:** It said the same number twice! Something has to change it in between. |
| `Define count as 3.` not first | `That doesn't work: 'count' isn't defined.` and three more lines | **Grace:** The variable has to be defined before anything uses it. Put the `Define` on top. |
| `State "Go!".` not last | Runs, prints "Go!" too early | **Hopper:** Hey, I went too early! "Go!" comes after one. |

## Beat 4: a blank page (Make)

*Hopper comes back in from the edge of the screen.*

*Grace clears the editor.*

> **Hopper:** I'm back! Now count my hops! Hop one, hop two, hop three!
>
> **Grace:** The page is empty, friend. Start a variable at zero, and make it one bigger before each hop.

*The editor is empty. The output box keeps the task under **Your task:**, "Start a variable at zero,
and make it one bigger before each hop." Done when the output is this, judged on the words and
numbers only:*

```output
Hop 1!
Hop 2!
Hop 3!
```

> **Hopper:** Three hops! I counted every one. Well, Cufet did.
>
> **Grace:** You started at nothing, and became something new three times over.

### The hint ladder

1. > **Grace:** Start with `Define hops as 0.` Then, for each hop, make it one bigger and say it.
2. > **Hopper:** Making it bigger is `The hops becomes hops + 1.` Saying it needs a hole: `{hops}`!
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define hops as 0.`
   > `The hops becomes hops + 1.`
   > `State "Hop {hops}!".`
   > `The hops becomes hops + 1.`
   > `State "Hop {hops}!".`
   > `The hops becomes hops + 1.`
   > `State "Hop {hops}!".`

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `becomes` once, then `{hop + 1}` and `{hop + 2}` | Runs, prints the right hops, but isn't done | **Grace:** Right hops! But some of the adding is in the holes, and nothing keeps it. Make the variable itself one bigger before *every* hop. |
| `Increment hops by 1.` for `becomes` | Runs, prints the right hops | **Done.** **Hopper:** Ooo, `Increment`! That's a shortcut for `becomes`. You're ahead of us, friend! |
| A loop | Runs, prints the right hops | **Done.** **Hopper:** You got a loop to do it! We're coming to those. You're ahead of us, friend! |
| No variable: three `State "Hop 1!".` lines | Runs, prints the right hops, but isn't done | **Grace:** Those are the right hops, but you counted them yourself. Make a variable, and let `becomes` do the counting. |
| A variable that changes, beside three `State "Hop 1!".` lines | Runs, prints the right hops, but isn't done | **Hopper:** Right hops! But your variable isn't in them. Leave a hole for it, in curly brackets. |
| `State` before `becomes` each time | Runs, prints `Hop 0!` first | **Hopper:** Hop zero? I haven't hopped yet! Make it one bigger *before* you say it. |
| Starts at `Define hops as 1.` | Runs, the first line is `Hop 2!` | **Grace:** It's made one bigger before the first hop, so start one lower, at zero. |
| Starts at zero, and the first hop is never said, or two are added at once | Runs, the first line is `Hop 2!` | **Hopper:** Nobody said hop *one!* Make it one bigger, and then say it, every time. |
| Starts at 1, and adds only between the hops | Runs, prints the right hops, but isn't done | **Grace:** Right hops! But yours starts with one already counted. Start at zero, and make it one bigger before *every* hop, the first one too. |
| `State "Hop hops!".` | Runs, prints `Hop hops!` | **Hopper:** "Hop hops"! The variable needs a hole, in curly brackets. |
| `The hops is hops + 1.` | `Line 2, column 10: 'is' asks a question, it doesn't change anything. To give this a new value, write 'becomes' instead of 'is'.` | **Grace:** Changing a variable uses `becomes`, not `is`. |
| `The hops = hops + 1.` | `'=' is comparison, not assignment. Did you mean 'hops becomes ...' (update) or 'Define hops as ...' (introduce)?` | **Grace:** Cufet says it well itself: changing a variable uses `becomes`. |
| `Define hops as hops + 1.` | `That doesn't work: 'hops' is already defined in this scope.` and more | **Hopper:** That's the one Cufet refused before! `Define` is only for the first time. After that, it's `becomes`. |
| A typo: `The hosp becomes hops + 1.` | `That doesn't work: 'hosp' isn't defined.` and more, ending `Did you mean 'hops'?` | **Hopper:** Cufet even guessed what you meant! |
| `The hops become hops + 1.` | `'hops become' is two names side by side.` and more | **Hopper:** So close! It's `becomes`, with an s. |
| `The hops becomes + 1.` | `expected a value, but found the mark '+'.` | **Grace:** One more than what? The variable's name goes in front of the `+`, too. |
| `hops + 1.` on its own line | `expected 'becomes', but found the mark '+'.` | **Grace:** That adds one, but nothing keeps it. Say what it becomes: `The`, the variable, `becomes`, and then the adding. |
| All three `becomes` first, then one `State` | Runs, prints only `Hop 3!` | **Grace:** It went all the way to three before it said anything. Say the hop each time you make it one bigger. |
| Only one or two hops | Runs, prints `Hop 1!` | **Hopper:** Good start! Keep going: one bigger, then say it, all the way to hop three. |
| `State hops.` each time | Runs, prints `1`, `2`, `3` | **Hopper:** Right numbers! Now put each one in a sentence: `Hop`, and then a hole for your variable. |

## Before the lesson ends

> **Grace:** So far, Cufet does every line, every time, top to bottom.
>
> **Hopper:** But here's a secret, friend: it can decide things too. Like saying "Rest!" only when I'm tired.
>
> **Grace:** And every decision starts with a question.

*End of lesson 4.*
