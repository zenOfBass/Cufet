# Garden: Text (draft)

A place in the garden, by the farmer's shed, reached from Void (lesson 9) on the map. Built 2026-12-23 at `?at=text`.

It leans on no other garden lesson. It keeps lesson 2's promise about `joined to` ("That's another trick. We'll get to it later."), and uses lesson 7's series and lesson 9's void.

The rabbits need it: the farmer's note says when the farmer is back, and they have to know how long they have. Every beat is about that one note.

## Opening

> **Hopper:** Grace! The farmer left a note on the shed!
>
> **Grace:** Then why is it in your mouth?
>
> **Hopper:** ...I thought it was lettuce.
>
> **Grace:** Give me that. Oh, Hopper. It's in two pieces.

## Beat 1: putting it together (Predict)

*Grace writes:*

```cufet
Define left as "Back a".
Define right as "t 8".
State left joined to right.
```

> **Grace:** There's one half, and there's the other. What does it say, friend?

- `Back at 8` (right): **Hopper:** Good as new! Mostly.
- `Back a t 8`: **Grace:** `joined to` doesn't add a space. The halves go right up against each other.
- `left joined to right`: **Hopper:** Those are the names of the pieces! It says what's written on them.

*Whichever they chose:*

> **Grace:** `joined to` puts two texts together, end to end, and adds nothing of its own.
>
> **Hopper:** That's the trick I said we'd get to!

*Found: Joined to.*

## Beat 2: taking it apart (Predict, typed, three lines)

*Hopper writes:*

```cufet
Define note as "Back at 8".
For each word in note split by " ", repeat:
    State word.
Done.
```

> **Hopper:** Now watch me take it apart again. No teeth this time! What will each line say?

*Says `Back`, `at`, `8`. Whatever they guessed:*

> **Grace:** `split by " "` cuts a text everywhere there is a space, and gives you the pieces as a series. The spaces themselves are gone.
>
> **Grace:** You can cut at anything: a comma, a dash, a whole word.

*Found: Split by.*

## Beat 3: it only looks like a number (Will it run?)

> **Grace:** Back at eight. And the bell just rang six.
>
> **Hopper:** So how long have we got? Eight take away six!

*Hopper writes:*

```cufet
Define note as "Back at 8".
Define words as note split by " ".
Define hour as the third of words.
State hour - 6.
```

> **Grace:** Will Cufet run it, friend?

*Refused: `arithmetic requires numbers on both sides`.*

- Runs: **Hopper:** I thought so too! It *looks* like an eight.
- Refused: **Grace:** Well spotted. It looks like an eight, but it came out of a text.

*Whichever they chose:*

> **Grace:** Whatever you cut out of a text is still text. And you can't take a number away from text.

## Beat 4: a number, or nothing (Predict)

*Grace writes:*

```cufet
State "8" converted to number.
State "soon" converted to number.
```

> **Grace:** So we ask for the number inside it. But what if the note had said "Back soon"? What will these two say?

- `8`, then `void` (right): **Hopper:** Nothing there! Void.
- `8`, then `soon`: **Grace:** It can't give back `soon`. That isn't a number, so there's nothing to give.
- `8`, then `0`: **Grace:** Zero would be a number, and `soon` hasn't got one, not even zero.

*Whichever they chose:*

> **Grace:** `converted to number` reads the number written in a text. If there isn't one, it gives back void.
>
> **Hopper:** So we tell it what to use instead, with `but void is`!

*Found: Converted to number.*

## Beat 5: how long have we got? (Make)

*Grace clears the editor, and leaves the note:*

```cufet
Define note as "Back at 8".
```

> **Grace:** Now for the real thing. How many hours do we have?
>
> **Hopper:** And if there's no number in the note?
>
> **Grace:** Then use six. If we don't know, we act as if the farmer is back *now*.

*Task: "It's six o'clock. Get the hour out of `note`, turn it into a number, and say how many hours are left. If there's no number in it, use six." Goal: `We have 2 hours.` Done when it says that with no minus sign, something is `converted to number`, and `note` is used. Any way of cutting the hour out counts. With `but void is`, the number has to be six; an `If hour is not void` counts too, since a note they can't read then promises them nothing.*

### The hint ladder

1. > **Grace:** Three more lines: split the note into words, get the hour from the third one, then say how many hours are left.
2. > **Hopper:** The hour is `the third of words converted to number`, and then `but void is 6`, just in case!
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define note as "Back at 8".`
   > `Define words as note split by " ".`
   > `Define hour as the third of words converted to number but void is 6.`
   > `State "We have {hour - 6} hours.".`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| Takes six from the text | `arithmetic requires numbers on both sides` | **Grace:** That hour is still text. Turn it into a number first, with `converted to number`. |
| No `but void is` | `'hour' might be void` | **Grace:** There might not be a number in there. Say what to use then: `but void is 6`. |
| `the third of note` | `That doesn't work: note is a text, not a series.` and more | **Grace:** The note is one long text. Cut it into words first: `note split by " "`. |
| `split note by " "` | `expected a value, but found the word 'split'` | **Hopper:** The note goes first! `note split by " "`. |
| `split by space` | `'space' isn't defined` | **Hopper:** A space is text too! Put a real one between quote marks: `" "`. |
| `into number` | `expected '.', but found the word 'into'` | **Grace:** The words for it are `converted to number`. |
| `convert … to number` | `expected '.', but found the name …` | **Grace:** The text goes first, and then `converted to number`. |
| Joins the number on | `you can only join text to text` | **Grace:** `joined to` wants text on both sides, and that's a number. A hole can hold it: `{hour - 6}`. |
| Converts another word, or the whole note | Runs, says 0 hours, or -6 | **Grace:** There's no number in that piece, so it came out void. Which word of the note is the hour? |
| `6 - hour` | Runs, says -2 hours | **Hopper:** *Minus* two? We'd have to hop backwards! Start with the note's hour, and take six away from it. |
| `{hour but void is 6 - 6}` | Runs, says 8 hours | **Grace:** Everything after `but void is` is what to use instead, and that took the `- 6` with it. Put round brackets around the rest: `(hour but void is 6) - 6`. |
| Never takes six away | Runs, says 8 hours | **Grace:** Eight is when the farmer comes back. It's six already, so take that away. |
| `but void is 0`, or any number but six | Says 2 hours, but isn't done | **Grace:** That works for this note. But if we couldn't read it, we'd have to act as if the farmer is back *now*. Use six. |
| Types the 8 or the 2 in | Prints the right line, but isn't done | **Grace:** Right answer! But that came from us, not from the note. Get the hour out of `note`. |

*Done:*

> **Hopper:** Two whole hours! That's *so* many flowers.

*Hopper hops to a flower and bites it.*

> **Grace:** One hour. Good little rabbits always leave early.
>
> **Grace:** You put a note back together, took it apart, and found the number inside.

## Before it ends

> **Hopper:** Who do you think the note was for?
>
> **Grace:** Somebody who would worry, I suppose.
>
> **Hopper:** ...The farmer has a *Grace*?

*The map opens. The farmer has only been somebody to be afraid of until now; nobody says any more than this.*
