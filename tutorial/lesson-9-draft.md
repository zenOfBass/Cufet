# Lesson 9, void: a first draft

What's new in this lesson, one idea per beat:

1. `Bind void to …` makes a function that gives nothing back.
2. A function can do nothing at all, and that's fine.
3. `void` is Cufet's word for nothing, and a `voidable` answer may be nothing.
4. `but void is` says what to use when there's nothing.
5. A blank page: a function with a loop inside that gives nothing back. The whole trunk in one.

It opens where lesson 8 ended: Hopper wants a function that says hello and gives nothing back,
Cufet has a word for nothing, and Grace has said they should ask Maria, since "Nobody knows more
about nothing."

This is the last lesson of the trunk, and the first with Maria.

---

## The pond

*Grace and Hopper hop to a pond outside the garden wall. An old frog sits on a stone, very still.*

> **Hopper:** Maria! We came to ask about nothing.
>
> **Maria:** All this way, for nothing?
>
> **Hopper:** Exactly!
>
> **Maria:** Then show me your hello.

## Beat 1: giving nothing back (Predict)

*Hopper writes:*

```cufet
Bind void to greet, given (the text name):
    State "Hello, {name}!".
Done.
Cast greet on ("Maria").
```

> **Hopper:** `void` instead of `number` or `text`. It says hello, and gives nothing back. What do you think appears, friend?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `Hello, Maria!`
- **B.** `Hello, Maria!`, then `void`
- **C.** Nothing at all

*The player picks one and presses Run.*

```output
Hello, Maria!
```

**If they chose A:**

> **Maria:** Hello yourself.

**If they chose B:**

> **Grace:** `greet` says hello inside. It gives nothing back, and nothing gets said about the nothing.

**If they chose C:**

> **Grace:** The `State` is inside `greet`, and the last line casts it. So it runs.

*Whichever they chose:*

> **Grace:** A `void` function does its job and hands nothing back. No `Return` needed, and you cast it on its own line, like `State`.

## Beat 2: doing nothing (Will it run?)

> **Maria:** When a rabbit is tired, what does she do?
>
> **Hopper:** Rests!
>
> **Maria:** Write me resting.

*Hopper thinks, then writes:*

```cufet
Bind void to rest:
Done.
State "Ready?".
Cast rest.
State "Done resting.".
```

> **Maria:** Will it run?

*The output box asks: **Will it run?** Two buttons. This is the only one of these questions whose answer is Runs.*

- **A.** Runs
- **B.** Refused

*The player picks one and presses Run.*

```output
Ready?
Done resting.
```

**If they chose A:**

> **Maria:** Yes.

**If they chose B:**

> **Hopper:** There's nothing inside `rest`, so it does nothing. And Cufet's fine with that!

*Whichever they chose:*

> **Maria:** Resting doesn't need to announce itself.
>
> **Grace:** `rest` has no `given`, because it needs nothing. And nothing inside, because there's nothing to do.

## Beat 3: sometimes nothing (Predict)

> **Hopper:** Try this one. Remember `cheer`? This one only says "Rest!" when I'm tired. Otherwise, it gives back nothing at all.

*Hopper writes:*

```cufet
Bind voidable text to cheer, given (the number hops):
    If hops is greater than 3, return "Rest!".
    Return void.
Done.
State cast cheer on (5).
State cast cheer on (2).
```

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `Rest!`, then `void`
- **B.** Only `Rest!`
- **C.** `Rest!`, then `Keep going!`

*The player picks one and presses Run.*

```output
Rest!
void
```

**If they chose A:**

> **Hopper:** Right again! Two hops isn't tired, so `cheer` gave back nothing, and Cufet said so.

**If they chose B:**

> **Hopper:** Not quite! `cheer` did give something back: `void`. And `State` says whatever it's given.

**If they chose C:**

> **Hopper:** Not quite! "Keep going!" isn't in this `cheer` anywhere.

*Whichever they chose:*

> **Grace:** `voidable text` means: text, or nothing. `void` is how Cufet writes the nothing.
>
> **Maria:** Even nothing has a name.

## Beat 4: when there's nothing (Modify)

> **Grace:** "void" isn't much of a cheer. You can tell Cufet what to say when there's nothing: put `but void is` after the cast, and then what to use instead.
>
> **Hopper:** Make the second line say "Keep going!", friend. Don't touch `cheer`.

*The editor holds the program from Beat 3. Done when the output is, on the words only, `Rest!` then
`Keep going!`, `cheer` is unchanged, and the line uses `but void is`.*

> **Hopper:** Keep going! I will!

### The hint ladder

1. > **Grace:** Only the last line changes. Add to the end of it, before the period.
2. > **Hopper:** After the `(2)`, write `but void is`, then the words in quote marks!
3. > **Grace:** Here it is. Type it yourself:
   >
   > `State cast cheer on (2) but void is "Keep going!".`

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `but void "Keep going!"`, no `is` | `Line 6, column 34: expected 'is', but found the text "Keep going!".` | **Grace:** It's `but void is`, with "is". |
| `or "Keep going!"` | `That doesn't work: 'or' needs both sides to be the same kind of thing.` and more | **Grace:** `or` is for questions. For nothing, it's `but void is`. |
| `but void is 0` | `That doesn't work: the default value is a number, but the voidable holds text.` and more | **Hopper:** `cheer` gives back text, so what you use instead has to be text too! |
| The two casts the other way around | Runs, prints `Keep going!` first | **Hopper:** They swapped places! Five hops first, and then two. |
| `but void is` on the first cast | Runs, prints `Rest!`, then `void` | **Grace:** Right words, on the wrong line. The first cast has something to give back. It's the second one that gives back nothing. |
| Handles the `void` with an `If`, or says the words by hand | Prints the right lines, but isn't done | **Grace:** That says the right thing. But this one's for trying `but void is`: put it after the second cast, with what to say instead. |
| Changes `Return void.` to `Return void but void is "Keep going!".` | Prints the right lines, but isn't done | **Grace:** Those are the right words, but now `cheer` can never give back nothing. Put it back the way it was, and use them after the last cast instead. |
| Changes `Return void.` to `Return "Keep going!".` | Prints the right lines, but isn't done | **Grace:** That works, but `cheer` was meant to stay as it is. Say what to use at the last line instead. |
| Breaks `cheer`, or the first cast | Refused | **Grace:** Something is different above the last line. Put it back the way it was, and change only the last one. |
| A comma before `but`, or `But` on a line of its own | Refused | **Grace:** It's all one instruction: `State cast cheer on (2) but void is`, then the words, then the period. |
| `but void is` where it goes, and a word wrong somewhere else on the line | Refused | **Grace:** Nearly! The whole line is `State cast cheer on (2) but void is`, then the words, then the period. |

## Beat 5: a blank page (Make)

> **Hopper:** Last one, friend! Write me a function called `hop`. Give it a number, and it says that many hops, from "Hop 1!". It doesn't give anything back.
>
> **Grace:** The two casts at the bottom are already there. Write `hop` above them.

*The editor holds two lines:*

```cufet
Cast hop on (3).
Cast hop on (2).
```

*Done when the output is this, judged on the words and numbers only, and the program has a
`Bind void to hop` with a loop inside:*

```output
Hop 1!
Hop 2!
Hop 3!
Hop 1!
Hop 2!
```

> **Hopper:** Three hops, then two! Every bit of it yours.
>
> **Grace:** A function, a variable, a loop, and nothing given back. Everything you've learned, in one. Well done, friend.

### The hint ladder

1. > **Grace:** It starts `Bind void to hop, given (the number times):`
2. > **Hopper:** Inside, it's the hop counter from lesson 6. But stop at `times`, not at 3!
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Bind void to hop, given (the number times):`
   > `    Define hops as 0.`
   > `    While hops is less than times, repeat:`
   > `        The hops becomes hops + 1.`
   > `        State "Hop {hops}!".`
   > `    Done.`
   > `Done.`

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| The first hops written out, and a loop for the rest | Runs, prints the right hops, but isn't done | **Grace:** Right hops, for three and for two. But ask `hop` for one, and it says the ones you wrote out, too. Let the loop say all of them, with a hole for the number. |
| `Bind number to hop, …` | `That doesn't work: 'hop' is declared to give back a number, but it can reach its end without returning one.` and more | **Grace:** `hop` doesn't give anything back. That's `void`. |
| `State cast hop on (3).` | `That doesn't work: 'hop' gives nothing back — it can't be used as a value.` and more | **Hopper:** `hop` says its own hops! Cast it on its own line, no `State`. |
| `While hops is less than 3, …` | Prints three hops twice | **Hopper:** That's always three! `hop` is *given* a number, so hop that many. |
| Only one `Done.` | `this 'Bind' opens a block, and the file ended before its 'Done.'.` and more | **Hopper:** Two colons, two `Done.`s: one for the loop, one for the function. |
| No function: the hops written out by hand | Prints the right lines, but isn't done | **Grace:** Right lines, but the task was `hop`. Put it in a `Bind`. |
| No loop: just `State "Hop {times}!".` | Runs, prints `Hop 3!`, then `Hop 2!` | **Hopper:** That's only one hop each time! Count up from one, with a loop, like my hop counter. |
| The `State` after the loop | Runs, prints `Hop 3!`, then `Hop 2!` | **Hopper:** That only says the *last* hop! The `State` goes inside the loop, above its `Done.` |
| Every hop typed out inside `hop`, with an `If` for the third | Prints the right lines, but isn't done | **Grace:** Right hops, for three and for two. But ask `hop` for ten, and it can't get there. Count up to the number it's given, with a loop. |
| `State` before `becomes` | Runs, prints `Hop 0!` first | **Hopper:** Hop zero? Count the hop before you say it. |
| Counts down from `times` | Runs, prints the hops backwards | **Hopper:** You're counting down! That's for rockets. Hops go up, from one. |
| A `Return` inside `hop` | `That doesn't work: this function is declared void — it gives nothing back.` and more | **Grace:** `hop` gives nothing back, so it doesn't need a `Return`. Take that line out. |
| `Define hops as 0.` above the `Bind` | `That doesn't work: 'hops' is a top-level value, but function and method bodies can't see top-level data.` and more | **Grace:** `hop` can't see what's outside it. Move that `Define` inside, under the `Bind` line. |
| `Bind hop, given (the number times):` | `expected 'to', but found the mark ','.` | **Grace:** First what it gives back, then its name: `Bind void to hop`. |
| `For each n in times, repeat:` | `That doesn't work: times is a number, not a series.` and more | **Grace:** What `hop` is given is one number, so there's nothing in it to go through. Count up to it with `While`. |
| No `given` at all | `That doesn't work: 'times' isn't defined.` and more | **Grace:** `hop` has to say what it needs: `given (the number times)`. |

## Before the lesson ends

> **Hopper:** Maria, can I ask you something?
>
> **Maria:** You just did.
>
> **Hopper:** Another thing, then. Grace and I want to be *real*. How do we get there?
>
> **Maria:** You'll find your way out through the garden.
>
> **Hopper:** The garden? That's where the farmer is!
>
> **Grace:** Good little rabbits never go in the garden, Maria.
>
> **Hopper:** Not if they wanna keep their ears...

*Maria closes her eyes, and says nothing.*

*End of lesson 9, and of the trunk.*
