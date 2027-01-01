# Garden: Text (draft)

A place in the garden, by the farmer's shed, reached from Void (lesson 9) on the map. Built at `?at=text`; rebuilt around the sign 2026-12-24, in place of a note with an hour in it.

It leans on no other garden lesson, only on lesson 7's series. It has no numbers and no void: turning text into a number belongs in Reading input, where somebody really can type "soon".

The rabbits need it: there's a sign about them, they don't like what it says, and Hopper bites the word out before anybody has worked out how the rest goes together.

## Opening

*A wooden sign stands between the rabbits: `Do not feed the rabbits.`*

> **Hopper:** Grace! There's a sign, and it's about *us*!
>
> **Grace:** What does it say?
>
> **Hopper:** I only read the end. It says `rabbits`!
>
> **Grace:** It says "Do not feed the rabbits."
>
> **Hopper:** ...I liked it better before.

## Beat 1: taking it apart (Predict)

*Grace writes:*

```cufet
Define sign as "Do not feed the rabbits.".
Define words as sign split by " ".
State the second of words.
```

> **Grace:** Let's take it one word at a time. What will this say, friend?

- `not` (right): **Hopper:** That's the one! That's the word that's in the way!
- `Do not`: **Grace:** Those are the first two. `the second of words` is only one of them.
- `o`: **Grace:** That's the second *letter*. We cut the sign at its spaces, so the pieces are whole words.

*Whichever they chose:*

> **Grace:** `split by " "` cuts a text everywhere there is a space, and gives you the pieces as a series.

## Beat 2: what you cut at is gone (Predict, typed, two lines)

> **Hopper:** What if we cut it at that word, instead of at the spaces?

*Hopper writes:*

```cufet
Define sign as "Do not feed the rabbits.".
Define pieces as sign split by "not ".
For each piece in pieces, repeat:
    State piece.
Done.
```

> **Hopper:** Two pieces! What will each one say?

*Says `Do`, `feed the rabbits.` Whatever they guessed:*

> **Grace:** You can cut at any text you like. Whatever you cut at is gone, so `not` isn't in either piece.

*Found: Split by.*

*Hopper hops over to the sign and bites the word `not` out of it.*

> **Grace:** Hopper! Not the *real* one!
>
> **Hopper:** Mmf. It was only one word.
>
> **Grace:** Well, now there's a hole in it. The two pieces have to go back together.

## Beat 3: putting two together (Predict)

*Grace writes:*

```cufet
Define left as "sun".
Define right as "flower".
State left joined to right.
```

> **Grace:** Let's try it on something small first. What will this one say?

- `sunflower` (right): **Hopper:** A whole sunflower!
- `sun flower`: **Grace:** `joined to` doesn't add a space. The two go right up against each other.
- `left joined to right`: **Hopper:** Those are the names of the pieces! It says what's *in* them.

*Whichever they chose:*

> **Grace:** A hole puts something inside a sentence. `joined to` puts two texts together, end to end, and adds nothing of its own.

*Found: Joined to.*

## Beat 4: the sign (Make)

*Grace clears the editor, and leaves the sign:*

```cufet
Define sign as "Do not feed the rabbits.".
```

> **Grace:** Now the sign. Cut out `not`, friend, and join what is left.
>
> **Hopper:** You work out what it says, and I'll do the carpentry!

*Task: "Cut `sign` at the word `not`, and join the two pieces that are left." Goal: `Do feed the rabbits.` Done when it says that with no double space, and the words come out of `sign` and aren't typed in again. Any way of getting them out of it counts.*

### The hint ladder

1. > **Grace:** Two more lines: split the sign into two pieces, then say the first one joined to the second.
2. > **Hopper:** Cut it just like I did: `sign split by "not "`! And the pieces are `the first of pieces` and `the second of pieces`.
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define sign as "Do not feed the rabbits.".`
   > `Define pieces as sign split by "not ".`
   > `State the first of pieces joined to the second of pieces.`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| Splits at `" "`, and puts the other words in holes | Says the right line, but isn't done | **Grace:** Right words, and they all came out of the sign! But that's a lot of pieces. Cut it at the one word that's in the way, `not`, and there are only two to join. |
| `replace "not " with "" in sign` | Right, and is done | **Grace:** You swapped the word for nothing at all. That's another way to do it! |
| `"{the first of pieces}{the second of pieces}"` | Right, and is done | **Grace:** Two holes, side by side. That works too! |
| `split sign by "not "` | `expected a value, but found the word 'split'` | **Hopper:** The sign goes first! `sign split by "not "`. |
| `the first of sign split by "not " joined to the second of sign split by "not "` | `expected '.', but found the word 'split'` | **Grace:** Cut the sign on a line of its own first, and give the pieces a name: `Define pieces as sign split by "not ".` |
| `sign cut by`, `split at` | Refused | **Grace:** The words for cutting are `split by`. |
| `split by not` | `expected a value, but found the word 'not'` | **Hopper:** What you cut at is text, so it needs quote marks: `"not "`! |
| `Remove "not " from sign.` | `sign is a text, not a series, chase or map` | **Grace:** The sign is one long text, and `Remove` can't take a word out of that. Cut it at `"not "`, and join the pieces. |
| `the first of sign` | `sign is a text, not a series` | **Grace:** The sign is still one long text. Cut it into pieces first: `sign split by "not "`. |
| `pieces's first` | `a series of text has no fields for 's to read` | **Grace:** Ask for a piece by its place: `the first of pieces`. |
| `+` between the pieces | `arithmetic requires numbers on both sides` | **Grace:** `+` is for numbers. To put two texts together, use `joined to`. |
| `and` between the pieces | `'and' needs both sides to be the same kind of thing` | **Grace:** `and` doesn't put texts together. `joined to` does. |
| `join … to …` | Refused | **Hopper:** It's `joined to`, and it goes in the middle! One piece, `joined to`, the other piece. |
| `State joined to the second of pieces.` | `expected a value, but found the word 'joined'` | **Hopper:** `joined to` goes in the middle! One piece before it and the other piece after, all on one line. |
| `the first of pieces joined to the second of pieces.`, no `State` | `expected 'becomes', but found the word 'joined'` | **Hopper:** They go together, but nobody *says* it! Put `State` in front. |
| `joined with`, or `joined` alone | `expected 'to'` | **Hopper:** It's `joined to`! One piece goes before it, and the other piece goes after. |
| `pieces joined to pieces` | `you can only join text to text` | **Grace:** `joined to` wants one text on each side, and a sign you've cut is a series. Take the pieces out of it: `the first of pieces`, and `the second of pieces`. |
| Cuts at `"Not "` | `There's no item 2 — 'pieces' has 1 item` | **Grace:** There's only one piece, so nothing was cut. What you cut at has to match the sign exactly, small letters and all: `"not "`. |
| `the third of pieces` | `There's no item 3 — 'pieces' has 2 items` | **Hopper:** There aren't that many pieces! Just a first one and a second one. |
| `State pieces.` | Says `(Do , feed the rabbits.)` | **Hopper:** Those are the pieces! Now join them: the first one `joined to` the second one. |
| A `State` for each piece | Says it on two lines | **Grace:** Both pieces are there, on two lines. A sign wants them in one: use `joined to`. |
| Cuts at `"not"` | Says `Do  feed the rabbits.` | **Grace:** Look closely: there are two spaces where `not` was. Cut at `"not "`, with a space after it, and one of them goes too. |
| Cuts at `" not "` | Says `Dofeed the rabbits.` | **Hopper:** `Dofeed`? Both spaces got cut out! Cut at `"not "`, and the space after `Do` stays. |
| Cuts at `" "`, and joins the words | Says `Dofeedtherabbits.` | **Grace:** Cutting at `" "` takes every space out, and `joined to` puts none back. Cut at `"not "` instead, and there are only two pieces to join. |
| The second piece first | Says `feed the rabbits.Do` | **Hopper:** That's back to front! The first piece goes first. |
| The right words, twice | Says `Do feed the rabbits.` on two lines | **Grace:** That's what it should say! Once is enough, though. |
| `State sign.` | Says the whole sign | **Hopper:** It still says `not`! That's the word I *ate*. |
| Only one of the pieces | Says `Do`, or `feed the rabbits.` | **Hopper:** That's one piece! Now put the other one with it, using `joined to`. |
| `"Do " joined to the second of pieces`, or the other way about | Says the right line, but isn't done | **Grace:** Half of that came out of the sign, and you typed the other half. Let both halves come from `pieces`. |
| Types the whole new sign | Says the right line, but isn't done | **Grace:** Right words! But you typed them yourself. Cut them out of `sign`, and let Cufet join them. |

*Done:*

> **Hopper:** `Do feed the rabbits.` Coming right up!

*Hopper hops over to the sign and pushes the two halves together. It says `Do feed the rabbits.`*

> **Hopper:** *Much* better.
>
> **Grace:** You took a sign apart, left out one word, and put it back together.

## Before it ends

> **Hopper:** Now we just wait for somebody to feed us!
>
> **Grace:** Nobody has ever fed us, Hopper.
>
> **Hopper:** Then who's the sign for?
>
> **Hopper:** ...Are they feeding *other rabbits*?

*The map opens. Nobody puts up a sign like that unless somebody has been feeding them; Hopper gets as far as being jealous, and nobody says the rest.*
