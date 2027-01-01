# Lesson 6, repeating: a first draft

What's new in this lesson, one idea per beat:

1. `While` repeats lines for as long as its question is true.
2. Repeating ten times instead of three is one change.
3. The lines inside still run top to bottom, every time around.
4. `Repeat … until` does the lines first and asks at the end.
5. A blank page: a loop with an `If` inside it.

Series and `For each` come next, in lesson 7: a series is a new idea of its own.

It opens where lesson 5 ended: Hopper has said "Not if we let Cufet do the repeating. Here's how."

---

## Beat 1: while (Predict)

> **Hopper:** Remember counting my hops? The same two lines, written out three times. Here's the same thing with `While`.

*Hopper writes:*

```cufet
Define hops as 0.
While hops is less than 3, repeat:
    The hops becomes hops + 1.
    State "Hop {hops}!".
Done.
```

> **Hopper:** Go on, friend. What does it say?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `Hop 1!`, `Hop 2!`, `Hop 3!`
- **B.** Only `Hop 1!`
- **C.** Only `Hop 3!`

*The player picks one and presses Run.*

```output
Hop 1!
Hop 2!
Hop 3!
```

**If they chose A:**

> **Hopper:** Three hops, and I only wrote them once!

**If they chose B or C:**

> **Grace:** Cufet didn't stop after one time around. It went back and asked again.

*Whichever they chose, Grace sums it up:*

> **Grace:** `While` asks its question. If the answer is true, Cufet does everything down to `Done.`, then goes back and asks again. When the answer is false, it moves on.
>
> **Grace:** Lines that repeat like that are called a **loop**.

## Beat 2: ten hops (Modify)

> **Hopper:** Now the fun part. Make it ten hops, friend. You only need to change one thing.

*The editor holds the program from Beat 1. Done when the output is `Hop 1!` through `Hop 10!`, and
the program still uses `While`.*

> **Hopper:** Ten hops! Three copies would have been six lines. Ten copies would have been twenty.
>
> **Grace:** And with `While`, it's still five.
>
> **Hopper:** Ten hops would take me right up to the garden wall.
>
> **Grace:** Not that close, Hopper. Not with the people in there.

### The hint ladder

1. > **Grace:** Which number decides when it stops?
2. > **Hopper:** Change the 3 in the `While` line!
3. > **Grace:** Here it is. Type it yourself:
   >
   > `While hops is less than 10, repeat:`

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `For each n in the range 1 to 10, repeat:` | Runs, prints the right hops | **Done.** **Hopper:** That's `For each`! We're coming to that one. You're ahead of us, friend! |
| Changes `Define hops as 0.` instead | Runs, prints fewer hops, or none | **Hopper:** That's where I start counting from! It's the 3 in the `While` line that says when to stop. |
| Copies the lines out ten times, without `While` | Prints the right hops, but isn't done | **Grace:** That's the long way. Let `While` do the repeating, and change one number. |
| Leaves the loop at 3, and types out the other seven | Prints the right hops, but isn't done | **Grace:** The loop did some of them, and you wrote out the rest. Let `While` do all ten: change its one number. |
| `While hops is 10, repeat:` | Runs, prints nothing | **Grace:** The question was false the first time Cufet asked it, so the loop never started. Ask whether hops `is less than 10`. |
| No `State` in the loop | Runs, prints nothing | **Hopper:** It went around and around, and nobody said a *word!* Put a `State` in the loop. |
| The `State` after `Done.` | Runs, prints only `Hop 10!` | **Grace:** It only said the last hop. The `State` goes inside the loop, above its `Done.` |
| A number other than 10 | Runs, prints too many hops, or too few | **Hopper:** Count them! That's not ten. It's the number in the `While` line that says when to stop. |

## Beat 3: a sneaky swap (Predict)

> **Hopper:** Here's a sneaky one. I've swapped the two lines inside.

*Hopper changes the program back to 3, with the lines swapped:*

```cufet
Define hops as 0.
While hops is less than 3, repeat:
    State "Hop {hops}!".
    The hops becomes hops + 1.
Done.
```

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `Hop 1!`, `Hop 2!`, `Hop 3!`
- **B.** `Hop 0!`, `Hop 1!`, `Hop 2!`
- **C.** `Hop 0!`, `Hop 1!`, `Hop 2!`, `Hop 3!`

*The player picks one and presses Run.*

```output
Hop 0!
Hop 1!
Hop 2!
```

**If they chose B:**

> **Hopper:** You didn't fall for it!

**If they chose A or C:**

> **Hopper:** Got you! Now it says the hop before counting it, so it starts at zero. And when hops reaches 3, the question is false, so there's no "Hop 3!"

*Whichever they chose:*

> **Grace:** The lines inside still run top to bottom, every time around. Their order matters just as much as before.

## Beat 4: repeat until (Predict)

> **Grace:** There's a second way to repeat. `Repeat` does the lines first, and asks its question at the end.
>
> **Hopper:** Remember the countdown tiles? Seven of them, for three-two-one. Watch.

*Hopper writes:*

```cufet
Define count as 3.
Repeat:
    State count.
    The count becomes count - 1.
until count is 0.
State "Go!".
```

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `3`, `2`, `1`, `Go!`
- **B.** `3`, `2`, `1`, `0`, `Go!`
- **C.** Only `3`, then `Go!`

*The player picks one and presses Run.*

```output
3
2
1
Go!
```

**If they chose A:**

> **Hopper:** Lift-off!

**If they chose B:**

> **Grace:** When the count reached 0, the question at the bottom was true, so Cufet stopped before saying it.

**If they chose C:**

> **Grace:** After the first time around, the count was 2. "Is it 0?" No, so around it goes again.

*Whichever they chose:*

> **Grace:** Careful with the two: `While` keeps going *while* the answer is true. `until` stops as soon as it's true.
>
> **Hopper:** And this one could count down from a hundred without getting any longer.

## Beat 5: a blank page (Make)

*Grace clears the editor.*

> **Hopper:** Your turn, friend! Six hops. And when I'm halfway, after hop three, say "Halfway!"
>
> **Grace:** The page is empty. You'll want a loop, with an `If` inside it.

*The editor is empty. Done when the output is this, judged on the words and numbers only, and the
program uses a loop:*

```output
Hop 1!
Hop 2!
Hop 3!
Halfway!
Hop 4!
Hop 5!
Hop 6!
```

> **Hopper:** Halfway, and then all the way! Phew.
>
> **Grace:** A loop to repeat, and an `If` to decide, each time around.

### The hint ladder

1. > **Grace:** Start like the first hop counter, but going to 6 instead of 3.
2. > **Hopper:** Inside the loop, after saying the hop, ask: is hops 3? If so, say "Halfway!"
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define hops as 0.`
   > `While hops is less than 6, repeat:`
   > `    The hops becomes hops + 1.`
   > `    State "Hop {hops}!".`
   > `    If hops is 3, state "Halfway!".`
   > `Done.`

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `For each n in the range 1 to 6, repeat:` | Runs, prints the right hops | **Done.** **Hopper:** That's `For each`! We're coming to that one. You're ahead of us, friend! |
| The `If` after `Done.` | Runs, prints six hops and no "Halfway!" | **Hopper:** By the time the loop's done, I've hopped six times, so I'm never at three! The `If` goes inside the loop. |
| No `If` at all | Runs, prints six hops and no "Halfway!" | **Hopper:** Six hops! But when was I *halfway?* In the loop, ask whether hops is 3, with an `If`. |
| `State` before `becomes` | Runs, prints `Hop 0!` first, and "Halfway!" after hop 2 | **Hopper:** Hop zero again! Count the hop before you say it. |
| No `repeat`: `While hops is less than 6:` | `Line 2, column 26: expected ',', but found the mark ':'.` | **Grace:** A `While` line ends with `, repeat:`. |
| No comma: `While hops is less than 6 repeat:` | `Line 2, column 27: Cufet needs a comma before 'repeat': ', repeat:'.` | **Grace:** A comma goes before `repeat`. |
| `While hops less than 6, repeat:` | `Line 2, column 12: expected ',', but found the word 'less'.` | **Grace:** It's `is less than`, with "is" in front. |
| No `Done.` at the end | `this 'repeat' opens a block, and the file ended before its 'Done.'.` (and more) | **Hopper:** That colon opened a block, and nothing closes it! It needs a `Done.` |
| `While hops < 6, repeat:` | Runs, prints the right thing | **Done.** **Hopper:** `<` means "is less than". Cufet knows both! |
| Six hops written out by hand, without a loop | Prints the right lines, but isn't done | **Grace:** Right lines, but that's the long way. Let a loop do the repeating. |
| Two loops, with "Halfway!" between them | Prints the right lines, but isn't done | **Grace:** Right lines! But that took two loops, and one will do. Let it go all the way to six, with an `If` inside it to say "Halfway!" |
| `State "Halfway!".` in the loop with no `If` | Runs, prints "Halfway!" after every hop | **Hopper:** I can't be halfway *every* time! Ask whether hops is 3 first, with an `If`. |
| The `If` above the `State` | Runs, prints "Halfway!" before `Hop 3!` | **Grace:** "Halfway!" came before hop three. Say the hop first, and then ask. |
| `If hops is 2` | Runs, prints "Halfway!" after another hop | **Hopper:** Halfway is after hop *three!* Check the number in your question. |

## Before the lesson ends

> **Hopper:** I can hop as many times as I like now!
>
> **Grace:** Counting is one kind of repeating. But say you wanted to greet a whole list of friends, one after another.
>
> **Hopper:** Then we need a way to hold a list. And Cufet has one!

*End of lesson 6.*

---

## A loop that never ends

The interpreter has no time limit of its own, so the game keeps one: a run still going after 5
seconds is stopped, and the output box says "Stopped: still running after 5 seconds." Then, in any
lesson:

> **Hopper:** I've been hopping forever! Is the question ever going to be false? Something inside the loop has to change it.

This draft never shows such a loop; it is the player's to write, most likely by leaving out
`The hops becomes hops + 1.`
