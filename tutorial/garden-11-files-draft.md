# Garden: Files (draft)

A place in the garden, reached from Failure on the map. Built 2026-12-27 at `?at=files`.

★ It leans on `Try to:` and `In case of failure:` (Failure), and on lessons 3 to 7: variables, `If`, and a series. Nothing Failure's story said is needed. `the number of` and `\n` are shown here for the first time.

The rabbits need it: there are strawberries, and they are green. They will be ripe on the third day, and Hopper can't wait. What the program prints is which day it is, so they know when they can eat.

★ The player's program is run once a morning, for three mornings, and nobody changes it in between. The same program has to say something else each time, and only a file can do that. A program that forgets, or that starts the file over with `Write`, looks right on the first morning, and nobody says otherwise: the second morning shows it.

★ Grace has already written the `Try`, and the line that reads the file, when the exercise starts, so the player types three lines. Run as it is, it finds no file: the line that adds to it has to go above the one that reads it.

★ Between two Runs, the sun goes over the garden and down, and then the moon, and it is the next morning. With motion turned off, they don't.

★ The ending is the lesson turned round: a file keeps whatever anybody writes in it. Nobody says so.

## Opening

*In the garden, at dusk. Two strawberry plants stand between the rabbits, with green berries, and a small one between them.*

> **Hopper:** *Strawberries!* ...They're green.
>
> **Grace:** They'll be ripe on the third day. Good little rabbits never eat them green.
>
> **Hopper:** Is it the third day?
>
> **Grace:** It's the first.
>
> **Hopper:** ...Is it *now?*
>
> **Grace:** I'll write a program to count for us. We'll run it once every morning, and it'll say which day it is.

## Beat 1: a program forgets (run it, then Predict)

*Grace writes:*

```cufet
Define days as 0.
The days becomes days + 1.
State "Day {days}.".
```

*The player runs it. If they wait:* **Hopper:** Good morning! Press Run!

> **Grace:** Day 1. That's right.
>
> **Grace:** Now pretend it's tomorrow, friend. We press Run again. What will it say?

Options: `Day 1.` (right); `Day 2.`; `Day 0.`.

- `Day 1.`: **Hopper:** *Still* day one?! It was day one *yesterday!*
- `Day 2.`: **Grace:** It would have to remember that it ran before, and it doesn't.
- `Day 0.`: **Grace:** It starts at 0, but the next line adds 1 before anything is said.

*Whichever they chose:*

> **Grace:** A variable only lasts as long as its program. The next time it runs, `days` starts all over, at 0.
>
> **Hopper:** Then we'll *never* get to the third day!
>
> **Grace:** Not unless we write it down somewhere that lasts.

## Beat 2: a file stays (run it, then Predict)

*Grace writes:*

```cufet
Try to:
    Write "one morning" to the file "mornings.txt".
Done.
In case of failure:
    State the message of the failure.
Done.
```

> **Grace:** A **file** is kept by the computer, not by the program. This one's called `mornings.txt`.
>
> **Grace:** Things can go wrong with a file, so it goes in a `Try`.

*The player runs it. If they wait:* **Hopper:** Let's see it! Press Run!

> **Hopper:** It didn't say anything.
>
> **Grace:** We didn't ask it to. It wrote in the file. Now that program's over, and here's another one.

*Grace writes:*

```cufet
Try to:
    State read all from the file "mornings.txt".
Done.
In case of failure:
    State the message of the failure.
Done.
```

> **Grace:** What will this one say?

Options: `one morning` (right); `the file 'mornings.txt' was not found`; `mornings.txt`.

- `one morning`: **Hopper:** It was still *there!*
- `the file 'mornings.txt' was not found`: **Grace:** That's what it says when there's no such file. But the first program made one, and it's still there.
- `mornings.txt`: **Grace:** That's only what the file is called. `read all from the file` gives you what's written in it.

*Whichever they chose:*

> **Grace:** The program was over, and the file stayed.

*Found: File, Read a file.*

> **Hopper:** So tomorrow I'll write down another one!

## Beat 3: `Write` starts it over (Predict)

*Hopper writes:*

```cufet
Try to:
    Write "another morning" to the file "mornings.txt".
    State read all from the file "mornings.txt".
Done.
In case of failure:
    State the message of the failure.
Done.
```

> **Hopper:** What's in there now?

Options: `another morning` (right); `one morning`, then `another morning`; `one morning`.

- `another morning`: **Hopper:** Hey! Where did the first one *go?*
- `one morning`, then `another morning`: **Grace:** You'd think so! But `Write` starts the file over, so the first one is gone.
- `one morning`: **Grace:** That's what was in there before. But `Write` starts the file over, so it's gone.

*Whichever they chose:*

> **Grace:** To keep what's there, and add to the end of it, the word is `Append`.

## Beat 4: `Append`, and a line for each (Predict)

*Grace writes:*

```cufet
Try to:
    Write "one morning\n" to the file "mornings.txt".
    Append "another morning\n" to the file "mornings.txt".
    Define mornings as read all lines from the file "mornings.txt".
    State the number of mornings.
Done.
In case of failure:
    State the message of the failure.
Done.
```

> **Grace:** `\n` ends the line, so the next thing we add gets a line of its own.
>
> **Grace:** `read all lines` gives you a series, with one text for every line. And `the number of` counts what's in a series.
>
> **Hopper:** So what will it say?

Options: `2` (right); `1`; `another morning`.

- `2`: **Hopper:** Two mornings! That's *nearly* three!
- `1`: **Grace:** `Write` puts one line in the file, and `Append` adds another after it. So there are two.
- `another morning`: **Grace:** That's the last line in the file. But `the number of` counts the lines, and there are two.

*Whichever they chose:*

(nothing more)

*Found: Write and Append, New line.*

## Beat 5: every morning (Make)

*Grace writes:*

```cufet
Try to:
    Define mornings as read all lines from the file "mornings.txt".
Done.
In case of failure:
    State the message of the failure.
Done.
```

> **Grace:** Now for the real one, friend. I've started it, and you finish it. I've thrown Hopper's file away, so this is the first morning. `Append` makes a new one if there isn't any.
>
> **Grace:** Press Run once every morning. It should know which day it is by itself. If it gets one wrong, I'll throw the file away again, and we'll go back to the first day.
>
> **Hopper:** And on the third day, we *eat!*

*Task: "Finish the program. Every Run is another morning, and it should say which day it is, like `Day 1.` on the first. On the third, it should say that the strawberries are ripe, too." Done when it says this on the third Run, judged on the words only, by a program that writes in a file and reads it, asks which day it is, and has no day typed into what it always says. Every Run that is right so far leaves the files for the next one. A program Cufet refuses never ran, so it is still the same morning. After any other, the files are cleared, and it is the first morning again. The output box says which morning it is:*

```output
Day 3.
They're ripe!
```

### The hint ladder

1. > **Grace:** It reads the file, but nothing adds to it yet. Every morning, add one line. Then count the lines, and that's which day it is.
2. > **Hopper:** `Append "morning\n" to the file "mornings.txt".` adds a line! That goes *above* the reading! And below it, say `the number of mornings`.
3. > **Grace:** Here it is. Type it yourself, and then run it three times:
   >
   > `Try to:`
   > `    Append "morning\n" to the file "mornings.txt".`
   > `    Define mornings as read all lines from the file "mornings.txt".`
   > `    State "Day {the number of mornings}.".`
   > `    If the number of mornings is 3, state "They're ripe!".`
   > `Done.`
   > `In case of failure:`
   > `    State the message of the failure.`
   > `Done.`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| The third day, in other words (right, and is done) | **Hopper:** It said *ripe!* It said it! |
| The first morning, with no If (right so far: the next Run is the next morning) | **Hopper:** Day 1! And how will I know when they're *ripe?* **Grace:** Good question. Have it say so on the third day. And when it's tomorrow morning, press Run again. |
| The first morning (right so far: the next Run is the next morning) | **Hopper:** Day 1! Is it the third day *yet?* **Grace:** Not yet, Hopper. When it's tomorrow morning, press Run again. |
| The second morning (right so far: the next Run is the next morning) | **Hopper:** Day 2! ...How about *now?* **Grace:** One more morning. Press Run again. |
| The day typed in | **Grace:** You typed the day in yourself, so it can only ever say that one. Let the program count the lines in the file. |
| Every day said on the way | **Grace:** It counted right, but it said every day on the way. Put the `State` after the loop's `Done.`, and it'll only say the last one. |
| Still day one, with Write | **Hopper:** It's *still* day one?! **Grace:** `Write` starts the file over, so yesterday's line is gone. To add a line to the end, the word is `Append`. |
| Still day one, with Write above Append | **Hopper:** It's the same day *again?!* **Grace:** The `Write` starts the file over every morning. Only `Append`, and yesterday's line will still be there. |
| Still day one, with a slash the wrong way | **Hopper:** It's *still* day one?! **Grace:** Your slash leans the wrong way, so both mornings are on one line. The one that ends a line is `\n`. |
| Still day one, all on one line | **Hopper:** It's *still* day one?! **Grace:** Both mornings are on the same line, so it counts one. End what you add with `\n`, and the next one gets a line of its own. |
| Still day one, with no file | **Hopper:** It's *still* day one?! **Grace:** Your program forgets everything when it's over. Have it add a line to a file every morning, and count the lines. |
| More than one morning at once | **Hopper:** That's too many! I've only slept *once* a night! **Grace:** It should add one line each time it runs, and then count the lines. |
| Ripe on the wrong day | **Hopper:** They're *RIPE!* **Grace:** They're green, Hopper. It should only say that when the number of mornings is 3. |
| The third day, and the If said no | **Hopper:** It's the third day, and it didn't say they're *ripe!* **Grace:** Your `If` said no. Look at what it asks: it should be true when the number of mornings is 3. |
| The third day, and it never said so | **Hopper:** It's the third day, and it didn't say they're *ripe!* **Grace:** Add an `If` for that: `If the number of mornings is 3`. Then we'll start again from the first day, and see. |
| Two mornings on one line | **Hopper:** That's one too *few!* I'm awake, so today counts! **Grace:** Two of the mornings are on the same line, so they count as one. End what you add with `\n`, and the next one gets a line of its own. |
| Counted before adding | **Hopper:** That's one too *few!* I'm awake, so today counts! **Grace:** It counted the lines before it added today's. Add the line first, and then count. |
| The letters counted | **Grace:** That counts the letters in the file. We want the lines: `read all lines from the file`, and then `the number of` them. |
| Read before there is a file | **Grace:** On the first morning there's no file yet, so there's nothing to read. `Append` makes one if it isn't there. So add the line first, and then read. |
| Two different files | **Grace:** You wrote in one file, and read another. Is one of their names spelled differently? |
| Void for a file that is not there | **Grace:** A file that isn't there is a failure, not `void`. But `Append` makes the file if there isn't one. So add a line first, and then there's always something to read. |
| But on failure, where a Try has it | **Grace:** Inside a `Try`, a failure goes to `In case of failure:`, so there's nothing left for `but on failure` to do. Take it out, or take that line out of the `Try`. |
| Write with but on failure | **Grace:** `but on failure` gives a value to use instead, and adding to a file doesn't have one. Put that line in a `Try to:`, with an `In case of failure:` after it. |
| The adding outside the Try | **Grace:** Things can go wrong with that line, too, so it goes inside the `Try`, above the reading. |
| Something between the Try and its In case | **Grace:** `In case of failure:` comes straight after the `Try`'s `Done.` Put what you've added above that `Done.` |
| The day said in the In case | **Grace:** That part is only for when something goes wrong. What it says on a good morning goes in the `Try`, before its `Done.` |
| A file with no Try | **Grace:** Things can go wrong with a file, so Cufet wants to know what to do then. Put it in a `Try to:`, with an `In case of failure:` after it. |
| A file, and no In case | **Grace:** After the `Try`'s `Done.` comes `In case of failure:`, with something to do and a `Done.` of its own. |
| The mornings gone with the Try | **Grace:** If the `Try` failed, that was never defined at all. Use it inside the `Try`, before its `Done.` |
| A file opened first | **Hopper:** You don't have to open it first! `Append "morning\n" to the file "mornings.txt".` does it all! |
| The file name with no quote marks | **Hopper:** The file's name goes in quote marks, too! `the file "mornings.txt"`. |
| A name with no the file | **Grace:** Say that it's a file: `to the file "mornings.txt"`, or `from the file "mornings.txt"`. |
| Another word for Append | **Hopper:** For the end of a file, the word is `Append`! |
| Append without to the file | **Hopper:** Say where it goes! `Append "morning\n" to the file "mornings.txt".` |
| A number put in a file | **Grace:** Only a text can go in a file. It doesn't matter what it says, as long as it's one line: `"morning\n"`. |
| The line end outside the quote marks | **Hopper:** The `\n` goes *inside* the quote marks, at the end! |
| Read as an instruction | **Grace:** Reading gives you something, so say what to keep it in: `Define mornings as read all lines from the file "mornings.txt".` |
| Read without all | **Grace:** The words are `read all lines from the file "mornings.txt"`. |
| A Done missing | **Grace:** Everything that ends in a colon needs a `Done.` of its own: the `Try`, the `In case of failure`, and an `If` that has a colon. |
| Counted another way | **Hopper:** To count them, say `the number of mornings`! |
| Plus and equals together | **Grace:** To add 1 to a variable, use `becomes`: `The days becomes days + 1.` But a variable starts over every morning. It's the lines in the file that you want to count. |
| One added to a text | **Grace:** What comes out of a file is text, and you can't add 1 to that. Add a line to the file every morning, and count the lines. |
| The whole file counted | **Grace:** `read all` gives you the whole file as one text. To count, you want `read all lines`: that's a series, with a text for every line. |
| The three in quote marks | **Hopper:** With quote marks, that's a text! We want the number 3, so leave them off. |
| The mornings compared with 3 | **Grace:** `mornings` is all of the lines. How many there are is `the number of mornings`. |
| The mornings themselves | **Grace:** That's everything in the file. We want to know how many: `the number of mornings`. |
| The words of the counting | **Hopper:** It only said the words! What it should work out goes in curly brackets: `"Day {the number of mornings}."`. |
| A number, and nothing else | **Hopper:** One *what?* Say `Day` in front of it: `"Day {the number of mornings}."`! |
| Nothing said about the day | **Grace:** It has to say which day it is. Count the lines in the file, and put that in a sentence. |

*Done:*

> **Hopper:** It's the *third day!* It *said* so!
>
> **Grace:** Then what are we waiting for?

*The strawberries are ripe.*

*They hop to the strawberries, one on each side, and eat every red one. Then they hop home. The small plant in the middle still has two green ones.*

> **Hopper:** Are there any *more?*
>
> **Grace:** Only green ones. I've started the file over, so this is their first day.

*The sun goes over the garden and down, and then the moon. It is the next morning.*

> **Grace:** Good morning, Hopper. It's the second day.
>
> **Hopper:** The file says it's the *third.*
>
> **Grace:** ...Hopper. Did you write in the file?
>
> **Hopper:** It was a *long* night.

*The map opens.*

---

## For the Field Guide

Numbered last (Files is three places from Void, by way of Objects and Failure).

**File** (value): Writing that the computer keeps, under a name of its own. It is still there when the program that wrote it is over, and any other program can read it. Anything done with a file can fail, so it goes in a `Try`.

**Read a file** (instruction): `read all` gives everything in a file as one text. `read all lines` gives a series, with a text for each line. If the file is not there, reading it fails.

**Write and Append** (instruction): `Write` puts a text in a file and starts the file over, so what was in it is gone. `Append` adds a text to the end and keeps the rest. Both make the file if it is not there.

**New line** (mark): Ends the line, inside a text. What comes after it starts on a new one.
