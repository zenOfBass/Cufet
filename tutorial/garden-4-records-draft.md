# Garden: Records (draft)

A place in the garden, reached from Void (lesson 9) on the map, as Objects is. Built 2026-12-23 at `?at=records`.

★ A player may come here before Objects, so nothing leans on objects or on `'s`. One who did Objects first may reach for `'s`: there is a reaction for it.

★ The rabbits need it (the garden's form since 2026-12-21): two numbers that go together, and a plan copied and changed so they can split up. What the program prints is where each of them goes.

## Opening

*Between the rows of the vegetable beds, at dusk.*

> **Hopper:** Rows and rows and rows. Which one has the clover?
>
> **Grace:** Row three, twelve hops in. I asked a beetle.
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

- `12`: **Hopper:** Twelve hops! The beetle said so.
- `the hops of patch`: **Grace:** There are no quote marks, so Cufet doesn't say the words. It looks in the patch, and finds the hops.
- `3`: **Hopper:** That's the row! We asked for the hops.

*Whichever they chose:*

> **Grace:** A **record** holds a few things together, each with its own label. This one has a `row` and `hops`.
>
> **Grace:** `the hops of patch` reads one of them, just the way you would say it.

*Found: Record.*

## Beat 2: the beetle was wrong (Predict, typed)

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
Define patch as a record with (the row 3, the hops 12).
Define shortcut as patch.
The hops of shortcut becomes 5.
State the hops of patch.
State the hops of shortcut.
```

> **Hopper:** I made my own: a shortcut! The same patch, but fewer hops. What will it say?

Options: `12`, then `5` (right); `5`, then `5`; `12`, then `12`.

- right: **Grace:** Right. `Define shortcut as patch` made a copy, and changing the copy leaves the patch alone.
- `5`, `5`: **Hopper:** I thought so too! But storing a record makes a copy. The shortcut is its very own.
- `12`, `12`: **Grace:** The shortcut did change, to five. Only the patch stayed the same.

*Whichever they chose:*

> **Grace:** When you store a record, it gets copied. Each copy is its own, and changing one leaves the other alone.

*Found: Copy.*

## Beat 4: only what it was told (Will it run?)

*Hopper writes:*

```cufet
Define patch as a record with (the row 3, the hops 12).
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

> **Grace:** Row three is long. Let's split up. You take row four, right beside it, the same twelve hops in.
>
> **Hopper:** So my plan is your plan, but one row over. I'm not typing it all again!
>
> **Grace:** You don't have to. Copy mine, and change your row.

*Task: "Make `plan`, a record with a `row` of 3 and `hops` of 12. Copy it into `mine`, and make mine's row 4. Then say both plans." Done when it says this, judged on the words and numbers only, the program makes a `record with`, and it has `Define mine as plan.`:*

```output
Grace: row 3, 12 hops.
Hopper: row 4, 12 hops.
```

### The hint ladder

1. > **Grace:** Five lines: my plan, then your copy, then your row, then a sentence for each of us.
2. > **Hopper:** Copying is just `Define mine as plan.` Then `The row of mine becomes 4.`
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define plan as a record with (the row 3, the hops 12).`
   > `Define mine as plan.`
   > `The row of mine becomes 4.`
   > `State "Grace: row {the row of plan}, {the hops of plan} hops.".`
   > `State "Hopper: row {the row of mine}, {the hops of mine} hops.".`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `(row 3, hops 12)`, no `the` | `expected ')', but found the number 3.` | **Grace:** Each part starts with `the`: `the row 3`. |
| `a record (…)`, no `with` | `expected 'with', but found the mark '('.` | **Grace:** It's `a record with`, and then its parts in round brackets. |
| Curly brackets | `expected '(', but found the mark '{'.` | **Grace:** A record takes round brackets: `a record with (the row 3, the hops 12)`. |
| `plan's row` | `possessive access ('s) requires an object, but got a record …` | **Grace:** A record's parts are read with `the … of`: `the row of mine`. |
| `row of plan`, no `the` | `reading a field needs 'the' in front: 'the row of …'.` | **Hopper:** It needs its `the`! `the row of plan`. |
| `{row of plan}` in a hole | `reading a field needs 'the' in front: 'the row of …'.` | **Hopper:** It needs its `the`, in the holes too! `{the row of plan}`. |
| `{row}` in a hole | `'row' isn't defined.` | **Grace:** Whose row? Say whose it is: `the row of plan`, or `the row of mine`. |
| `the clover of plan` | `this record has no field named 'clover'.` | **Hopper:** A plan doesn't have that! It only has a `row` and `hops`. |
| `The row of mine becomes "4".` | `field 'row' holds a number, not a text.` | **Grace:** A row is a number, and `"4"` is text. Take off the quote marks. |
| `State plan.` | Runs, prints `record(hops: 12, row: 3)` | **Hopper:** That's the whole plan! Say it in a sentence, with holes. |
| Changes `plan`'s row, not `mine`'s | Runs, Grace's line says row 4 | **Grace:** Hey, that's *my* row you changed! Change `mine`. |
| Copies, but never changes the row | Runs, Hopper's line says row 3 | **Hopper:** That's Grace's row! Mine is one over: row 4. |
| A second record typed out, no copy | Prints the right lines, but isn't done | **Grace:** Right sentences! But you typed my plan all over again. Copy it: `Define mine as plan.` |

*Done:*

> **Hopper:** Row four, twelve hops. Got it!

*Grace hops off down her row, and Hopper down his. Then back.*

> **Hopper:** Nothing in row four. Well, a snail.
>
> **Grace:** Row three is *all* clover.
>
> **Hopper:** ...I'll be in row three.
>
> **Grace:** You kept two numbers together, and made a copy for each of us. Well done, friend.

## Before it ends

> **Hopper:** Grace? What if the beetle had told us about *every* row?
>
> **Grace:** Then we'd need a way to look them up.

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
- `State plan.` prints the parts in alphabetical order, `record(hops: 12, row: 3)`, not in the order written. The lesson never shows a whole record.
