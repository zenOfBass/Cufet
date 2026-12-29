# Lesson 7, series: a first draft

What's new in this lesson, one idea per beat:

1. A **series** holds a list of things in one variable.
2. `the second of`, `the last of` pick one thing out, counting from one.
3. `For each` does the same lines once for every thing in a series.
4. Adding to the series is enough: the loop doesn't change.
5. Adding up: a total that starts at zero, and every thing added to it.
6. A blank page: adding up a series with `For each` and `becomes`.

It opens where lesson 6 ended: Hopper has said "Then we need a way to hold a list. And Cufet has
one!"

---

## Beat 1: a series (Predict)

> **Hopper:** It's called a **series**. Here's a list of friends.

*Hopper writes:*

```cufet
Define friends as a series with ("Grace", "Hopper", "friend").
State friends.
```

> **Grace:** That last one is you, friend. What do you think it says?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `(Grace, Hopper, friend)`
- **B.** Only `Grace`
- **C.** `friends`

*The player picks one and presses Run.*

```output
(Grace, Hopper, friend)
```

**If they chose A:**

> **Hopper:** All three, in the order I wrote them!

**If they chose B:**

> **Grace:** `friends` is the whole series, so Cufet says all of it.

**If they chose C:**

> **Hopper:** No quote marks on `friends`, remember? Cufet says what the variable holds.

*Whichever they chose, Grace sums it up:*

> **Grace:** A series keeps a list of things, in order, in one variable. The parentheses, `(` and `)`, hold the things, with a comma between each.

## Beat 2: one from the series (Predict, twice)

*Hopper changes the second line:*

```cufet
Define friends as a series with ("Grace", "Hopper", "friend").
State "Hello, {the second of friends}!".
```

> **Hopper:** Now I only want one of them. Which one?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `Hello, Grace!`
- **B.** `Hello, Hopper!`
- **C.** `Hello, friend!`

*The player picks one and presses Run.*

```output
Hello, Hopper!
```

> **Grace:** Cufet counts from one, like you would: Grace is the first, Hopper is the second, you're the third. You can say `the last of friends` too.
>
> **Hopper:** Now a trick question. What about the fourth?

*Hopper changes the second line to `State the fourth of friends.`*

*The output box asks again. Three buttons:*

- **A.** `friend`
- **B.** Nothing at all
- **C.** Cufet stops and explains

*The player picks one and presses Run.*

```output
There's no item 4 — 'friends' has 3 items (you can reach items 1 through 3). This happened on line 2.
```

**If they chose C:**

> **Hopper:** Too smart for me! Only three friends, so there's no fourth.

**If they chose A or B:**

> **Hopper:** Ha! There are only three. Cufet won't make up a fourth. It stops and tells you.

## Beat 3: for each (Predict)

> **Grace:** Now, greeting them all. You could write three `State` lines. Or this.

*Grace writes:*

```cufet
Define friends as a series with ("Grace", "Hopper", "friend").
For each name in friends, repeat:
    State "Hello, {name}!".
Done.
```

> **Hopper:** What will it say, friend?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `Hello, Grace!`, `Hello, Hopper!`, `Hello, friend!`
- **B.** Only `Hello, Grace!`
- **C.** `Hello, name!` three times

*The player picks one and presses Run.*

```output
Hello, Grace!
Hello, Hopper!
Hello, friend!
```

**If they chose A:**

> **Hopper:** Hello to you too!

**If they chose B:**

> **Grace:** `For each` doesn't stop after the first. It goes around once for every friend in the series.

**If they chose C:**

> **Grace:** `name` is in a hole, the curly brackets, so Cufet fills it in. Each time around, it's the next friend.

*Whichever they chose:*

> **Grace:** `For each` gives every thing in the series a turn. Each time around, `name` stands for the one whose turn it is.
>
> **Hopper:** No counting, no `becomes`. It knows when it runs out!

## Beat 4: one more friend (Modify)

> **Hopper:** Wait, we forgot someone. Lettuce!
>
> **Grace:** Lettuce is lunch, Hopper.
>
> **Hopper:** Lettuce is a friend *and* lunch. Put her at the end of the series, friend. Don't touch the loop.

*The editor holds the program from Beat 3. Done when the output is the three greetings and then
`Hello, Lettuce!`, and the loop is unchanged.*

> **Hopper:** Hello, Lettuce!
>
> **Grace:** The series grew, and the loop went around once more by itself.

### The hint ladder

1. > **Grace:** The friends are all in the first line. Add one more inside the parentheses.
2. > **Hopper:** A comma after `"friend"`, then `"Lettuce"` in quote marks!
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define friends as a series with ("Grace", "Hopper", "friend", "Lettuce").`

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `"Lettuce!"` in the series | Runs, prints `Hello, Lettuce!!` | **Hopper:** *Two* marks after Lettuce! The loop says one already, so in the series she's only `"Lettuce"`. |
| `Insert "Lettuce" into friends.` | Runs, prints the four greetings | **Done.** **Grace:** `Insert` adds to a series that's already made. That works too, and you never touched the loop. |
| `Lettuce` without quote marks | `Line 1, column 63: 'Lettuce' starts with a capital letter, so it can't be a name. …` | **Grace:** Without quote marks, Cufet thinks `Lettuce` is a variable. Each friend in the series is text, in quote marks. |
| `Add "Lettuce" to friends.` | `'Add' isn't a word Cufet uses. …` | **Grace:** You can do it without a new line. Put `"Lettuce"` in the first one, inside the parentheses, after `"friend"`. |
| `"friend" and "Lettuce"` | `That doesn't work: 'and' needs both sides to be the same kind of thing.` and more | **Hopper:** No `and` in a series! Just a comma between each friend. |
| No comma before `"Lettuce"` | `Line 1, column 62: expected ')', but found the text "Lettuce".` | **Hopper:** Every friend needs a comma between them and the next! |
| A second `Define friends` line | `That doesn't work: 'friends' is already defined in this scope.` and more | **Grace:** One `Define` per variable. Add Lettuce to the line that's already there. |
| `"lettuce"`, with a small l | Prints `Hello, lettuce!`, but isn't done | **Hopper:** Lettuce has a big L! Cufet says exactly what's in the quote marks. |
| A fourth `State "Hello, Lettuce!".` after `Done.` | Prints the right lines, but isn't done | **Hopper:** That works, but the loop should do it! Put Lettuce in the series. |
| `"Lettuce"` first in the brackets | Greets Lettuce first | **Hopper:** She's in! But she's at the front. New friends go on the end! |
| `"friend, Lettuce"` | Prints `Hello, friend, Lettuce!` | **Grace:** `"friend, Lettuce"` is one text, so it's one friend. Each of them needs quote marks of their own. |
| Lettuce in place of another friend | Greets only three | **Hopper:** We lost somebody! Keep all three friends, and put Lettuce after them. |

## Beat 5: adding up (Predict)

> **Hopper:** Lunch count! I've got a puzzle for you, friend.

*Hopper writes:*

```cufet
Define carrots as a series with (2, 4, 1).
Define total as 0.
For each count in carrots, repeat:
    The total becomes total + count.
Done.
State "We ate {total} carrots!".
```

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `We ate 7 carrots!`
- **B.** `We ate 1 carrots!`
- **C.** `We ate 2 carrots!`, `We ate 6 carrots!`, then `We ate 7 carrots!`

*The player picks one and presses Run.*

```output
We ate 7 carrots!
```

**If they chose A:**

> **Hopper:** Seven! Two, then four more, then one more.

**If they chose B:**

> **Grace:** `becomes` doesn't throw the old total away. It's `total + count`, so each count is *added* to what's there.

**If they chose C:**

> **Grace:** The `State` is after `Done.`, outside the loop. So it only speaks once, at the end.

*Whichever they chose:*

> **Grace:** Start a total at zero, then add each one to it. That's how you add up a whole series.

## Beat 6: a blank page (Make)

*Grace clears the editor and writes one line, `Define hops as a series with (3, 5, 2).`*

> **Hopper:** Your turn, friend! I hopped three times on Monday, five on Tuesday and two on Wednesday. How many is that altogether?
>
> **Grace:** No working it out in your head. I've started the series for you.

*The editor holds one line, `Define hops as a series with (3, 5, 2).` Done when the output is this,
judged on the words and numbers only, and the program uses `For each`:*

```output
I hopped 10 times!
```

> **Hopper:** Ten! My legs knew it was a lot.
>
> **Grace:** A variable to keep the total, and `For each` to add every day to it. Well done, friend.

### The hint ladder

1. > **Grace:** Start a total at zero, before the loop.
2. > **Hopper:** Then go through `hops` with `For each`, and each time around, the total becomes the total plus that day's hops. Say it after `Done.`
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define hops as a series with (3, 5, 2).`
   > `Define total as 0.`
   > `For each count in hops, repeat:`
   > `    The total becomes total + count.`
   > `Done.`
   > `State "I hopped {total} times!".`

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| A loop, and the sentence typed out | Runs, prints the right sentence, but isn't done | **Grace:** Right number, but you typed it. Leave a hole for the total, and let Cufet say what it came to. |
| A loop that adds 2 each time to a total that starts at 4 | Runs, prints the right sentence, but isn't done | **Grace:** It comes to ten, but the loop never looks at the hops. Each time around, add that day's. |
| The `State` inside the loop | Runs, prints `I hopped 3 times!`, then 8, then 10 | **Hopper:** Ha, a running score! The last one's right. Move the `State` after `Done.` so it only says the end. |
| No `Define total as 0.` | `That doesn't work: 'total' isn't defined.` and more | **Grace:** The total has to start somewhere. Begin it at zero, before the loop. |
| `Define total as 0.` inside the loop | `That doesn't work: 'total' was defined on line 3, inside a block that has ended.` and more | **Grace:** Cufet explains it: a variable made inside the loop is gone after `Done.` Define it before the loop starts. |
| `The total becomes total + hops.` | `That doesn't work: arithmetic requires numbers on both sides.` and more | **Hopper:** `hops` is the whole series! Add the one whose turn it is, the variable after `For each`. |
| `Add count to total.` | `'Add' isn't a word Cufet uses. …` | **Grace:** To add to a variable, use `becomes`: `The total becomes`, and then the total plus that day's hops. |
| `For each count of hops, repeat:` | `Line 3, column 16: expected 'in', but found the word 'of'.` | **Grace:** It's `For each count in hops`, with "in". |
| Adds them up without `For each` | Prints the right thing, but isn't done | **Grace:** That's ten, and Cufet did the adding. This one's for trying `For each`, though. Can you do it that way too? |
| `State 10.` or `State "I hopped 10 times!".` | Prints the right thing, but isn't done | **Grace:** Right number, but you worked it out yourself. Let `For each` do the adding. |
| `The total becomes count.` | Runs, prints `I hopped 2 times!` | **Grace:** Each day took the place of the one before, so only Wednesday is left. The total has to become the *total plus* that day. |
| `The total becomes total + 1.` | Runs, prints `I hopped 3 times!` | **Hopper:** That counted the days! Add on that day's hops, not just one. |
| `State total.` | Runs, prints `10` | **Hopper:** Ten! That's it! Now say it in a sentence, with a hole for the total. |
| `For each count in hops:` | `expected ',', but found the mark ':'.` | **Grace:** A `For each` line ends with `, repeat:`. |
| `State "I hopped total times!".` | Runs, prints `I hopped total times!` | **Hopper:** It said the *word* total! The variable needs a hole, in curly brackets: `{total}`. |
| `For each count in hops, repeat, the total becomes …` | `expected ':', but found the mark ','.` | **Grace:** After `repeat` comes a colon. The adding goes on a line of its own under it, and `Done.` closes the loop. |
| `total + count.` on its own line | `expected 'becomes', but found the mark '+'.` | **Grace:** That adds them, but nothing keeps it. Write `The total becomes`, and then the adding. |

## Before the lesson ends

> **Hopper:** Ten hops for me! Now do Grace's week.
>
> **Grace:** That's the whole adding-up again, with my numbers. And again for every rabbit we know.
>
> **Hopper:** Unless the adding-up gets a name of its own. Then Cufet can do it for anyone's week.

*End of lesson 7.*

---

## Still open

**Changing a series once it's made** (`Insert`, `Remove`) isn't in this lesson. Beat 4 adds
Lettuce by editing the first line instead. Say if you want `Insert` here.
