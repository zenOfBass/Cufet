# Objects: a first draft

The first topic in the garden: **Objects**, set at a flower bed. What's new, one idea per beat:

1. `Define object` describes a new kind of thing, and says what each one has. Those are its **fields**.
2. `a new flower { … }` makes one. `daisy's petals` reads one of its fields.
3. One description, as many flowers as you like, each with its own color and petals.
4. A field can become something else, like a variable can.
5. Making one means filling in every field.
6. A blank page: describe a carrot, make one, and say a sentence about it.

Every program here has been run, and its output is what Cufet really says.

**The strip** is the garden at dusk, with a bed of tall flowers. The rabbits are still nervous: they talk a little less than usual, and Hopper cheers up as it goes on.

---

## Beat 1: a kind of thing (Predict)

*The rabbits sit among the flowers. Nothing happens for a moment.*

> **Hopper:** Flowers. Just flowers. I can do flowers.
>
> **Grace:** Cufet knows numbers, and text, and facts. It has never heard of a flower.
>
> **Hopper:** Then let's tell it!

*Hopper writes:*

```cufet
Define object flower with (the text color, the number petals).
Define daisy as a new flower { the color "white", the petals 12 }.
State daisy's petals.
```

> **Hopper:** The first line says what a flower *is*. The second one makes one! What does the third one say, friend?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `12`
- **B.** `daisy's petals`
- **C.** `white`

*The player picks one and presses Run.*

```output
12
```

**If they chose A:**

> **Hopper:** Twelve petals! I counted them myself.

**If they chose B:**

> **Grace:** There are no quote marks, so Cufet doesn't say the words. It looks at the daisy, and finds its petals.

**If they chose C:**

> **Hopper:** That's its color! We asked for its petals.

*Whichever they chose, Grace takes it a line at a time:*

> **Grace:** An **object** is a kind of thing you describe yourself. Every flower has a color, which is text, and petals, which is a number. Those are its **fields**.
>
> **Grace:** `a new flower` makes one, with its fields filled in between the curly brackets. And `'s` means just what it does when we say it: the daisy's petals.

## Beat 2: more than one (Predict)

*Hopper changes the last line, and adds two:*

```cufet
Define object flower with (the text color, the number petals).
Define daisy as a new flower { the color "white", the petals 12 }.
Define rose as a new flower { the color "red", the petals 30 }.
State "The daisy is {daisy's color}.".
State "The rose is {rose's color}.".
```

> **Hopper:** Two flowers now! What will it say?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `The daisy is white.`, then `The rose is red.`
- **B.** `The daisy is red.`, then `The rose is red.`
- **C.** `The daisy is color.`, then `The rose is color.`

*The player picks one and presses Run.*

```output
The daisy is white.
The rose is red.
```

**If they chose A:**

> **Hopper:** Roses are red! Daisies are... not.

**If they chose B:**

> **Grace:** Making the rose doesn't change the daisy. Each flower keeps fields of its own.

**If they chose C:**

> **Hopper:** The holes get filled in, remember? It goes and looks at each flower.

*Whichever they chose:*

> **Grace:** You only say what a flower is once. After that, you can make as many as you like.

## Beat 3: he loves me, he loves me not (Predict, typed)

*Hopper leans over and nibbles the daisy. He looks very innocent.*

> **Grace:** Hopper.
>
> **Hopper:** It was only *one*.

*Grace writes:*

```cufet
Define object flower with (the text color, the number petals).
Define daisy as a new flower { the color "white", the petals 12 }.
The daisy's petals becomes daisy's petals - 1.
State daisy's petals.
```

> **Grace:** Type what you think it will say now, friend.

*The player types a guess, then presses Run.*

```output
11
```

*Whatever they guessed:*

> **Grace:** A field can become something new, the same way a variable can. `The daisy's petals becomes`, just like `The hops becomes`.
>
> **Hopper:** It tasted like a daisy.

*A wrong guess is never a fail. Running it shows the answer.*

## Beat 4: fill in everything (Will it run?)

*Hopper writes:*

```cufet
Define object flower with (the text color, the number petals).
Define daisy as a new flower { the color "white", the petals 12 }.
Define tulip as a new flower { the color "yellow" }.
State tulip's color.
```

> **Hopper:** I didn't count the tulip's petals. It only has to say the color, so it's fine, right?

*The output box asks: **Will it run?** Two buttons: **Runs** and **Refused**. The player picks one and presses Run.*

```output
That doesn't work: field 'petals' of 'flower' is missing.
Here on line 3, you're trying to create a flower without field 'petals'.

Add 'the petals <value>' where the flower is made, or give the field a default where 'flower' is defined: 'the ... petals with default <value>'.
```

**If they chose Refused:**

> **Grace:** Well spotted. We said every flower has petals, so every flower has to say how many.

**If they chose Runs:**

> **Hopper:** I thought so too! But we *said* every flower has petals. Cufet took us at our word.

*Whichever they chose:*

> **Grace:** Good little rabbits always fill in all their fields, Hopper.

## Beat 5: two carrots (Make)

*Grace clears the editor. Two carrot tops come up through the ground between the rabbits: a big one on Hopper's side, a small one on Grace's.*

> **Hopper:** Wait. I smell something. *Carrots!* Two of them!
>
> **Hopper:** One is nine long, and crunchy. The other one is four long, and soft. I just know.
>
> **Hopper:** ...Or was the crunchy one four long? They keep swapping in my head!
>
> **Grace:** Then don't keep them in your head. Tell Cufet what a carrot is, friend. Every carrot has a size, which is a number, and a taste, which is text. Each one keeps its own.
>
> **Hopper:** The crunchy one is `lunch`! The soft one is `dinner`.

*The editor is empty. The output box keeps the task under **Your task:**, "Describe a `carrot`, with a number `size` and a text `taste`. Make `lunch`, nine long and crunchy, and `dinner`, four long and soft. Say each one's size and taste." Done when the output is this, judged on the words and numbers only, the program has a `Define object carrot` and two `new carrot`s, and neither sentence is typed out whole:*

```output
Lunch is 9 long, and crunchy.
Dinner is 4 long, and soft.
```

> **Hopper:** Lunch is the big one! I *knew* it.

*Hopper hops to the big carrot, tugs, and up it comes. He hops home, very pleased. The carrot stays where it is, standing on the ground.*

> **Grace:** You told Cufet about something it had never heard of, and then you made two. And they didn't get mixed up. Well done, friend.

### The hint ladder

1. > **Grace:** Five lines: what a carrot is, then making `lunch`, then making `dinner`, then a sentence for each.
2. > **Hopper:** It starts just like the flower! `Define object carrot with`, and then its two fields in round brackets.
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define object carrot with (the number size, the text taste).`
   > `Define lunch as a new carrot { the size 9, the taste "crunchy" }.`
   > `Define dinner as a new carrot { the size 4, the taste "soft" }.`
   > `State "Lunch is {lunch's size} long, and {lunch's taste}.".`
   > `State "Dinner is {dinner's size} long, and {dinner's taste}.".`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `Define carrot with (…)`, no `object` | `Line 1, column 15: expected 'as', but found the word 'with'.` | **Grace:** To describe a new kind of thing, it's `Define object carrot`. |
| `(number size, text taste)`, no `the` | `Line 1, column 35: expected ')', but found the name 'size'.` | **Grace:** Each field starts with `the`: `the number size`. |
| `(the size, the taste)`, no kinds | `Line 1, column 36: expected a name, but found the mark ','.` | **Grace:** Say what kind of thing each field is: `the number size`, `the text taste`. |
| A colon at the end of the first line | `Line 2, column 1: an object's body holds only 'Bind …', 'Get …' and 'Set …' definitions …` | **Grace:** That line ends with a period. There's nothing more to say about a carrot yet. |
| `Define object Carrot` | `Line 1, column 15: 'Carrot' starts with a capital letter, so it can't be a name. …` | **Hopper:** Names start with a small letter! `carrot`, not `Carrot`. |
| `Define lunch as a carrot { … }`, no `new` | `Line 2, column 26: expected '.', but found the mark '{'.` | **Hopper:** It has to be a *new* carrot! `a new carrot`. |
| Round brackets to make it: `a new carrot (…)` | `Line 2, column 30: 'carrot(' looks like a call …` | **Hopper:** Curly brackets for making one! Round ones are for saying what it is. |
| `a new carrot with (…)` | `Line 2, column 30: expected '.', but found the word 'with'.` | **Hopper:** Curly brackets for making one, and no `with`! Round ones are for saying what it is. |
| `{lunch.size}` | `expected '}', but found the mark '.'.` | **Grace:** No dot. Write it the way you'd say it: `lunch's size`. |
| `{ the size is 9, … }`, or `as`, `=` or a colon | `That doesn't work: 'carrot' takes 0 fields by position …` and more | **Grace:** Nothing goes in between: `the size 9`, and `the taste "crunchy"`. |
| `{ size 9, taste "crunchy" }`, no `the` | `Line 2, column 37: expected '}', but found the number 9.` | **Grace:** Each one starts with `the` here too: `the size 9`. |
| `the taste crunchy` or `the taste soft`, no quote marks | `That doesn't work: 'crunchy' isn't defined.` and more | **Hopper:** A taste is text. Quote marks! |
| `the size "9"` | `That doesn't work: field 'size' of 'carrot' must be a number.` and more | **Grace:** You said a size is a number, and `"9"` is text. Take off the quote marks. |
| Leaves out a taste | `That doesn't work: field 'taste' of 'carrot' is missing.` and more | **Hopper:** What does it *taste* like? Every carrot has to say! |
| `{size}` and `{taste}` in the holes | `That doesn't work: 'size' isn't defined.` and more | **Grace:** Whose size? Say whose it is: `{lunch's size}`. |
| `{carrot's size}` | `That doesn't work: 'carrot' isn't defined.` and more | **Grace:** `carrot` is the kind of thing. Each one has its own name: `lunch`, or `dinner`. |
| `State lunch.` | Runs, prints `carrot(size: 9, taste: crunchy)` | **Hopper:** That's the whole carrot! Now say it in a sentence, with two holes. |
| Makes `lunch` without saying what a carrot is | `That doesn't work: 'carrot' is not a defined object type.` and more | **Hopper:** Cufet has never heard of a carrot! Tell it what one is first, on the line above. |
| Says only lunch | Runs, prints the lunch line alone | **Hopper:** That's lunch! But what about dinner? |
| Mixes them up: lunch four long, or soft | Runs, prints `Lunch is 4 long, and soft.` or the like | **Hopper:** No, no, lunch is the *crunchy* one! See, they swapped in your head too. |
| The sentences typed out, with no holes | Prints the right sentences, but isn't done | **Grace:** Right sentences! But you filled them in yourself. Leave holes, and let the carrots do it: `{lunch's size}`. |
| Four variables, and no object | Prints the right sentences, but isn't done | **Grace:** Right sentences! But that's four loose things, the way they were in Hopper's head. Put each carrot's together. |
| Two records, and no object | Prints the right sentences, but isn't done; or, with `lunch's size`, `possessive access ('s) requires an object, but got a record …` | **Grace:** That keeps each carrot's two things together. But Cufet still doesn't know what a *carrot* is. Start with `Define object carrot`. |

## Before it ends

> **Hopper:** ...Can a flower *do* things, Grace? Or does it only have things?
>
> **Grace:** Ours only has them. So far.

*The map opens. Objects is lit, and the places beside it have their names now, Methods among them.*

---

## For the Field Guide

**028 Object** (value)
A kind of thing described in a program, and everything each one has. `Define object` describes it, and `a new` makes one.

```cufet
Define object leaf with (the text color).
Define oak as a new leaf { the color "green" }.
State oak.
```
Says: `leaf(color: green)`

**029 Field** (value)
One of the things an object has. You read it with `'s`, and it can become something new. Every field is filled in when an object is made.

```cufet
Define object leaf with (the text color).
Define oak as a new leaf { the color "green" }.
The oak's color becomes "brown".
State oak's color.
```
Says: `brown`

Object would be found after Beat 1, and Field after Beat 4, since it answers Beat 4's question.

## Decided (2026-12-20)

- **One way to reach a field: `'s`.** `daisy's petals` reads it, and `The daisy's petals becomes …` changes it, the way `The hops becomes …` does. `the petals of daisy` is not taught here.
- **No rustle (2026-12-21).** It was here as mood (lesson 9: the garden is where the farmer is) and did no job; it read as unexplained. The farmer comes back when he is a problem the rabbits program their way around. The art for it stays in the code.
- **The petal and the carrots stay.** They keep it light while the rabbits are nervous.
- **The rabbits need it (2026-12-21).** The last exercise is a problem the rabbits have: Hopper mixes up which carrot is which, and objects keep each one's fields together. The program is the puzzle; the story gives the reason, and the rabbits act on what it prints (Hopper pulls up the crunchy one).
