# Garden: Records (draft)

A place in the garden, reached from Void (lesson 9) on the map, as Objects is. Built 2026-12-23 at `?at=records`.

★ A player may come here before Objects, so nothing leans on objects or on `'s`. One who did Objects first may reach for `'s`: there is a reaction for it.

★ The rabbits need it (the garden's form since 2026-12-21): two numbers that go together, and a plan copied and changed so they can split up. What the program prints is where each of them goes.

## Opening

*Between the rows of the vegetable beds, at dusk.*

> **Hopper:** Rows and rows and rows. Which one has the clover?
>
> **Grace:** Row three, twelve hops in. I can smell it.
>
> **Hopper:** Row three, twelve hops. Row three... twelve... row twelve?
>
> **Grace:** Two numbers that go together. Cufet can keep them together, as one thing.

## Beat 1: two things, kept together (Predict)

*Grace writes:*

```cufet
Define patch as a record with (the row 3, the hops 12).
State the hops of patch.
```

> **Grace:** What do you think it says, friend?

Options: `12` (right), `the hops of patch`, `3`.

- `12`: **Hopper:** Twelve hops! Just like you said.
- `the hops of patch`: **Grace:** There are no quote marks, so Cufet doesn't say the words. It looks in the patch, and finds the hops.
- `3`: **Hopper:** That's the row! We asked for the hops.

*Whichever they chose:*

> **Grace:** A **record** holds a few things together, each with its own label. This one has a `row` and `hops`.
>
> **Grace:** `the hops of patch` reads one of them, just the way you would say it.

*Found: Record.*

## Beat 2: only ten hops (Predict, typed)

> **Hopper:** Wait. I counted. It was only ten hops!

*Hopper writes:*

```cufet
Define patch as a record with (the row 3, the hops 12).
The hops of patch becomes 10.
State the hops of patch.
```

> **Hopper:** Type what you think it will say now, friend!

*Says `10`. Whatever they guessed:*

> **Grace:** A part of a record can become something new, the same way a variable can.

## Beat 3: a copy (Predict)

*Hopper writes:*

```cufet
Define patch as a record with (the row 3, the hops 10).
Define shortcut as patch.
The hops of shortcut becomes 5.
State the hops of patch.
State the hops of shortcut.
```

> **Hopper:** I made my own: a shortcut! The same patch, but fewer hops. What will it say?

Options: `10`, then `5` (right); `5`, then `5`; `10`, then `10`.

- right: **Grace:** Right. The shortcut changed, and the patch didn't.
- `5`, `5`: **Hopper:** I thought so too! But only my shortcut changed.
- `10`, `10`: **Grace:** The shortcut did change, to five. Only the patch stayed the same.

*Whichever they chose:*

> **Grace:** `Define shortcut as patch` made a copy. Storing a record always does, and changing one leaves the other alone.

*Found: Copy.*

## Beat 4: only what it was told (Will it run?)

*Hopper writes:*

```cufet
Define patch as a record with (the row 3, the hops 10).
State the clover of patch.
```

> **Hopper:** And how much clover is there? It's the clover patch, so it must know.

*Refused: `this record has no field named 'clover'`.*

- Runs: **Hopper:** I hoped so too! But nobody told it about clover. It only has the parts it was made with.
- Refused: **Grace:** Right. We gave it a row and hops, and that is all it has.

*Whichever they chose:*

> **Grace:** A record has the parts it was made with, no more and no fewer.

## Beat 5: splitting up (Make)

*Grace clears the editor.*

> **Grace:** Row three is long. Let's split up. You take row four, right beside it, the same ten hops in.
>
> **Hopper:** So my plan is your plan, but one row over. I'm not typing it all again!
>
> **Grace:** You don't have to. Copy mine, and change your row.

*Task: "Make `plan`, a record with a `row` of 3 and `hops` of 10. Copy it into `mine`, and change the row of `mine` to 4. Then say both plans." Done when it says this, judged on the words and numbers only, the program makes a `record with`, it has `Define mine as plan.` (or `the plan`), it leaves `plan` as it was, and neither sentence is typed out whole:*

```output
Grace: row 3, 10 hops.
Hopper: row 4, 10 hops.
```

### The hint ladder

1. > **Grace:** Five lines: my plan, then your copy, then your row, then a sentence for each of us.
2. > **Hopper:** Copying is just `Define mine as plan.` Then `The row of mine becomes 4.`
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define plan as a record with (the row 3, the hops 10).`
   > `Define mine as plan.`
   > `The row of mine becomes 4.`
   > `State "Grace: row {the row of plan}, {the hops of plan} hops.".`
   > `State "Hopper: row {the row of mine}, {the hops of mine} hops.".`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `(row 3, hops 10)`, no `the` | `expected ')', but found the number 3.` | **Grace:** Each part starts with `the`: `the row 3`. |
| `a record (…)`, no `with` | `expected 'with', but found the mark '('.` | **Grace:** It's `a record with`, and then its parts in round brackets. |
| Curly brackets | `expected '(', but found the mark '{'.` | **Grace:** A record takes round brackets: `a record with (the row 3, the hops 10)`. |
| `plan's row` | `possessive access ('s) requires an object, but got a record …` | **Grace:** A record's parts are read with `the … of`: `the row of mine`. |
| `Define mine as a copy of plan.` | `reading a field needs 'the' in front: 'the copy of …'.` | **Grace:** Storing it already makes the copy. It's just `Define mine as plan.` |
| `Copy plan into mine.` | `Line 2, column 1: 'Copy' isn't a word Cufet knows to start a line with.` | **Grace:** To copy my plan, give the copy a name: `Define mine as plan.` |
| `The mine's row becomes 4.` | `possessive assignment requires an object, but got a record …` | **Grace:** A record's parts are changed with `of`: `The row of mine becomes 4.` |
| `Define the row of mine as 4.` | `Line 3, column 16: expected 'as', but found the word 'of'.` | **Grace:** `mine` has a row already, so there's nothing to define. To change it, use `becomes`: `The row of mine becomes 4.` |
| `row of plan`, no `the` | `reading a field needs 'the' in front: 'the row of …'.` | **Hopper:** It needs its `the`! `the row of plan`. |
| `{row of plan}` in a hole | `reading a field needs 'the' in front: 'the row of …'.` | **Hopper:** It needs its `the`, in the holes too! `{the row of plan}`. |
| `{row}` in a hole | `'row' isn't defined.` | **Grace:** Whose row? Say whose it is: `the row of plan`, or `the row of mine`. |
| `the clover of plan` | `this record has no field named 'clover'.` | **Hopper:** A plan doesn't have that! It only has a `row` and `hops`. |
| `The row of mine becomes "4".` | `field 'row' holds a number, not a text.` | **Grace:** A row is a number, and `"4"` is text. Take off the quote marks. |
| Both plans, and something else | Runs, prints more than the two lines | **Grace:** Both plans are there! Now take out whatever says the rest. |
| `State "Grace: " joined to plan.`, or `{plan}` in a hole | `A record has no text of its own. Use one of its fields: …` | **Hopper:** A whole plan won't fit in a sentence! Put in just the parts you want: `{the row of plan}`. |
| `State plan.` | Runs, prints `record(hops: 10, row: 3)` | **Hopper:** That's the whole plan! Say it in a sentence, with holes. |
| Changes `plan`'s row, not `mine`'s | Runs, Grace's line says row 4, or the names are swapped over to hide it | **Grace:** Hey, that's *my* row you changed! Change `mine`. |
| Copies, but never changes the row | Runs, Hopper's line says row 3 | **Hopper:** That's Grace's row! Mine is one over: row 4. |
| The sentences typed out, with no holes | Prints the right lines, but isn't done | **Grace:** Right sentences! But you filled them in yourself. Leave holes, and let the plans do it: `{the row of plan}`. |
| A second record typed out, no copy | Prints the right lines, but isn't done | **Grace:** Right sentences! But you typed my plan all over again. Copy it: `Define mine as plan.` |

*Done:*

> **Hopper:** Row four, ten hops. Got it!

*Grace hops off down her row, and Hopper down his. Then back.*

> **Hopper:** Nothing in row four. Well, a snail.
>
> **Grace:** Row three is *all* clover.
>
> **Hopper:** ...I'll be in row three.
>
> **Grace:** You kept two numbers together, and made a copy for each of us.

## Before it ends

> **Hopper:** Grace? What if we wrote down what's in *every* row?
>
> **Grace:** Then we'd need a way to look it up.

*The map opens. Maps is beside Records: looking things up by name.*

---

## For the Field Guide

Numbered after Objects and before Methods (Records is as near Void as Objects is; Methods is a step further).

**Record** (value): A few things kept together, each with its own label. `a record with (…)` makes one, and `the … of` reads a part of it.

```cufet
Define spot as a record with (the row 2, the hops 7).
State the hops of spot.
```
Says: `7`

**Copy** (rule): Storing a record makes a copy. Each copy is its own: changing one leaves the other alone.

```cufet
Define spot as a record with (the row 2, the hops 7).
Define other as spot.
The hops of other becomes 1.
State the hops of spot.
```
Says: `7`

## Found while writing it

- `{row of plan}` in a text hole was refused with `expected 'interpolholeclose', but found the word 'of'`: an internal token name in a message. FIXED 2026-12-23, in both parsers: a hole now gets the same words as a statement (`reading a field needs 'the' in front`), and a hole's `}` is called `'}'`. The reaction is keyed on the new words, with the hole told apart by the code.
- `State plan.` prints the parts in alphabetical order, `record(hops: 10, row: 3)`, not in the order written. The lesson never shows a whole record.
