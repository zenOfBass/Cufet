# Garden: Books (draft)

A place in the garden, reached from Text on the map. Built 2026-12-26 at `?at=books`.

★ A player comes here from Text, and one day from Bits, so nothing needs either of them, or anything their stories said. It leans on lesson 2's sums, and on lesson 7's series and `For each`. `math's` is explained here, since `'s` is first met in Objects.

The rabbits need it: the farmer has left food out, and they want it hidden before the farmer comes back. Hopper carries four at a time, so ten radishes is two and a *half* trips. What the program prints is how many trips he makes.

★ Of the three piles, only the thirteen onions tell `round` from `ceiling`: `round` leaves one behind.

## Opening

*In the garden, at dusk.*

> **Grace:** The farmer's left ten radishes on the path, Hopper.
>
> **Hopper:** Quick! Let's hide them under the hedge before the farmer comes back!
>
> **Grace:** How many can you carry at once?
>
> **Hopper:** *Mmf mmf mmf mmf!*
>
> **Grace:** ...He says four.
>
> **Grace:** So how many trips is that?

## Beat 1: a sum that isn't an answer (Predict)

*Grace writes:*

```cufet
State 10 / 4.
```

> **Grace:** Ten radishes, four to a trip. What will it say, friend?

Options: `2.5` (right); `2`; `3`.

- `2.5`: **Hopper:** Two and a *half* trips?
- `2`: **Grace:** Two trips is only eight radishes. Cufet works it out exactly: two, and a half.
- `3`: **Grace:** Three trips is what it'll take! But `/` only divides, and that comes to two and a half.

*Whichever they chose:*

> **Hopper:** I can't do *half* a trip! I'd be stuck in the middle with my mouth full!
>
> **Grace:** Then you'd go a third time, for the last two. We need the next whole number *up*.
>
> **Grace:** We aren't the first to need that. Somebody worked it out already, and put it in a **book**.

## Beat 2: pulling a book (Predict)

*Grace writes:*

```cufet
Pull a book on math.
    State math's ceiling of (10 / 4).
Done.
```

> **Grace:** This pulls the book on math, and asks it for the `ceiling`. What will it say?

Options: `3` (right); `2.5`; `2`.

- `3`: **Hopper:** Three trips! *Those* I can do!
- `2.5`: **Grace:** That's the sum on its own. `ceiling` takes it up to the next whole number.
- `2`: **Grace:** That's the whole number *below* it. A ceiling is over your head, so `ceiling` goes up.

*Whichever they chose:*

> **Hopper:** The ceiling's the part of a burrow you bump your ears on. Always *up!*
>
> **Grace:** `math's` says which book you're asking. What you're asking about goes in the parentheses.

## Beat 3: picking the right thing in it (Predict)

> **Hopper:** There's *lots* in a book. This one has a `round` in it, too!

*Hopper writes:*

```cufet
Pull a book on math.
    State math's round of (9 / 4).
    State math's ceiling of (9 / 4).
Done.
```

> **Hopper:** Say I ate one! Then nine radishes is two and a quarter trips. Bet you can't guess what they each say!

Options: `2`, then `3` (right); `3`, then `3`; `2`, then `2`.

- right: **Hopper:** You *did* guess! They don't agree at all!
- `3`, then `3`: **Grace:** `ceiling` does say three. But two and a quarter is nearer to two, and `round` goes to the nearest.
- `2`, then `2`: **Grace:** `round` does say two. But `ceiling` always goes up, even for a quarter.

*Whichever they chose:*

> **Grace:** `round` goes to the nearest whole number. Two trips would be eight radishes.
>
> **Hopper:** And one left *behind!*
>
> **Grace:** So for trips, it's `ceiling`. The book does the work, and you pick what to ask it.

*Found: Math.*

## Beat 4: putting it back (Will it run?)

> **Hopper:** There's a pile of turnips, too! Seven of them! I'll ask it about those.

*Hopper writes:*

```cufet
Pull a book on math.
    State math's ceiling of (10 / 4).
Done.
State math's ceiling of (7 / 4).
```

> **Hopper:** Will it do it?

*Refused: `'math' is a book, and it is not pulled here`.*

- Runs: **Hopper:** Oh! But the book was right *there!*
- Refused: **Hopper:** You knew! But the book was right *there!*

*Whichever they chose:*

> **Grace:** It was. Then `Done.` put it back on the shelf.
>
> **Grace:** Good little rabbits always put their books back.
>
> **Hopper:** So whatever I ask it goes *before* the `Done.`

*Found: Pull a book.*

## Beat 5: every pile (Make)

*Grace writes:*

```cufet
Define piles as a series with (10, 7, 13).
```

> **Hopper:** Ten radishes, seven turnips, *and* thirteen onions!
>
> **Grace:** Three piles, and the farmer could be back any minute.
>
> **Grace:** How many trips is each one, friend? Hopper still carries four at a time.
>
> **Hopper:** *Mmf!*

*Task: "Go through `piles`, and say how many trips each pile takes, four to a trip. Ask the book on math, so that nothing gets left behind." Done when it says this, judged on the words only, Grace's line is as it was, a loop goes through it and asks the book for the `ceiling`, and neither a pile nor its trips are typed in by hand:*

```output
3
2
4
```

### The hint ladder

1. > **Grace:** You need the book for every pile. So pull it first, and put the whole `For each` inside, before its `Done.`
2. > **Hopper:** Each time around, it's `math's ceiling of (pile / 4)`! Four to a trip!
3. > **Grace:** Here it is. Type it yourself, under my line:
   >
   > `Pull a book on math.`
   > `    For each pile in piles, repeat:`
   > `        State math's ceiling of (pile / 4).`
   > `    Done.`
   > `Done.`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| Trips said too (right, and is done) | **Grace:** With the word `trips` in it, too! Now nobody can think it's how many radishes. |
| Each pile said beside its trips (right, and is done) | **Grace:** Each pile, with its trips beside it. Nobody could mix those up! |
| Math with a capital | **Hopper:** It's `math`, with a small `m`! |
| The book pulled another way | **Hopper:** The words are `Pull a book on math.`! |
| The book pulled in quote marks | **Hopper:** It isn't something to say, so it has no quote marks! `Pull a book on math.` |
| Another mark after the book | **Grace:** A loop's first line ends with a colon, but a pull ends with a period: `Pull a book on math.` |
| The book still on the shelf | **Grace:** The book's still on the shelf. Pull it first, with `Pull a book on math.`, and put it back with a `Done.` |
| The book put back too soon | **Grace:** The book isn't out when that line asks it. Everything that asks it something goes between `Pull a book on math.` and its `Done.` |
| One Done for two blocks | **Hopper:** That one needs another `Done.`! The loop has its own, and so does the book. |
| A curly apostrophe | **Hopper:** That mark's the curly kind! Cufet needs the straight one: `math's`. |
| The wrong brackets | **Grace:** The sum goes in *round* brackets: `math's ceiling of (pile / 4)`. |
| Words put after the trips | **Hopper:** The number's plenty on its own! Or put it in a hole: `"{math's ceiling of (pile / 4)} trips"`. |
| Asked, but not said | **Grace:** The book has your answer, but nobody says it. Put `State` in front. |
| The pile in quote marks | **Hopper:** Take the quote marks off `pile`! With them on, it's only a word. |
| A Done too many | **Grace:** There's one `Done.` too many. You need one for the loop, and one for the book. |
| A dot for the apostrophe | **Hopper:** It's `'s`, not a dot! `math's ceiling of (pile / 4)`. |
| A hole with no quote marks round it | **Grace:** A hole only goes inside quote marks. A number doesn't need one: `State math's ceiling of (pile / 4).` |
| A ceiling that is nobody's | **Grace:** Say which book you're asking: `math's ceiling of (pile / 4)`. |
| No of after the ceiling | **Grace:** There's an `of` after it, and then the sum in parentheses: `math's ceiling of (pile / 4)`. |
| Something the book does not have | **Grace:** There's nothing called that in this book. The one that goes up is `ceiling`. Check how it's spelled. |
| All three piles asked about | **Grace:** `piles` is all three of them at once. Go through it with `For each`, and ask about one `pile` each time. |
| No loop through the piles | **Grace:** There's no `pile` yet. The loop makes one each time around: `For each pile in piles, repeat:`. |
| Another sign for dividing | **Grace:** To divide, use a `/`, as in `pile / 4`. |
| The trips gone with the block | **Grace:** What's defined inside a block is gone after its `Done.` Say it before that, while you still have it. |
| Nothing under the piles | **Hopper:** That's only the piles! Go through them, underneath. |
| Worked out, and never said | **Hopper:** You worked it out, but nobody *said* it! Put a `State` in the loop, before its `Done.` |
| The piles changed | **Hopper:** That isn't how many there are! Put the piles back the way they were, and work it out underneath. |
| One more than the floor | **Grace:** Right for these three! Would it say two, for a pile of eight? With `ceiling`, you don't have to wonder. |
| The trips worked out by hand | **Grace:** Right numbers! But you worked those out yourself. Let the book do it, whatever is in the pile: `math's ceiling of (pile / 4)`. |
| One pile at a time | **Grace:** Right numbers! But he might leave out more piles tomorrow. Go through `piles` with `For each`, and it won't matter how many there are. |
| The trips without the book | **Grace:** Right numbers, and all on your own! But that's in the book already, in one word. Pull it, and use `ceiling`. |
| The words of the asking | **Hopper:** It only said the words! Take off the quote marks, and it'll ask the book. |
| Rounded, and one left behind | **Hopper:** Three trips for the onions is only *twelve!* There'd be one left behind! Which one always goes up? |
| Rounded down | **Hopper:** That leaves some behind in *every* pile! Which one always goes up? |
| Divided outside the brackets | **Grace:** Half trips again! The book only got the pile, and you divided after. Put the whole sum in the parentheses: `(pile / 4)`. |
| Half trips | **Hopper:** I can't do *half* a trip! Ask the book for the `ceiling`! |
| Only how many in each pile | **Grace:** That's how many are in each pile. For the trips, divide the pile by four. |
| Multiplied | **Hopper:** *Forty* trips?! Four to a trip means you divide: `pile / 4`! |
| The sum upside down | **Grace:** That's four divided by the pile. Turn it around: `pile / 4`. |
| Not four to a trip | **Hopper:** I can carry *four!* So it's `pile / 4`! |
| Four taken away | **Grace:** That's what is left after one trip. Divide instead, and you count them all: `pile / 4`. |
| One sum with typed numbers | **Grace:** That asks about a number you typed. Go through `piles` with `For each`, and ask about each `pile`. |
| All the piles in one | **Grace:** That's with everything in one big pile. They're three piles, so ask about each one on its own. |
| The trips on one line | **Grace:** Those are the right trips, all in one go. Say each one on a line of its own. |
| All the trips together | **Hopper:** *Nine?* That's all of them together! How many is each pile, on its own? |
| The radishes three times | **Grace:** That's the radishes, three times over. Ask about `pile`, and it'll be a different one each time around. |
| Part of a trip left over | **Hopper:** There's still a bit of a trip in there! `ceiling` goes up to a whole one. |
| The trips and more | **Grace:** The trips are all there, and then some. Say one number for each pile, and nothing else. |

*Done:*

> **Grace:** Three, two and four. That's nine trips.
>
> **Hopper:** *Nine!* I'd better get *going!*

*Hopper goes off, and comes back.*

> **Grace:** One.

*And again.*

> **Grace:** Two.
>
> **Hopper:** *Mmf.*

*And again. While he's gone:*

> **Grace:** You knew just what to ask it, friend.

*Hopper comes back.*

> **Grace:** ...And *nine.* Did you put the book back, Hopper?
>
> **Hopper:** *Mm-hm!*
>
> **Grace:** Then what are you chewing?
>
> **Hopper:** ...*Chapter one.*

*The map opens.*

---

## For the Field Guide

Numbered after Text and before Maps (Books is two places from Void, and comes first of those by name).

**Math** (value): A book of number work. `ceiling` goes up to the next whole number, `floor` goes down, and `round` goes to the nearest. It has square roots and powers too.

**Pull a book** (instruction): Opens a book: a set of tools already written. What it has can be used until its `Done.`, by the name of the book and `'s`. Other books are about chance, collections, and more.
