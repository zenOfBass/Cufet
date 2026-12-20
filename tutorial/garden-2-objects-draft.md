# Objects: a first draft

The first topic in the garden, at the flower bed. What's new, one idea per beat:

1. `Define object` describes a new kind of thing, and says what each one has. Those are its **fields**.
2. `a new flower { … }` makes one. `daisy's petals` reads one of its fields.
3. One description, as many flowers as you like, each with its own colour and petals.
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
Define object flower with (the text colour, the number petals).
Define daisy as a new flower { the colour "white", the petals 12 }.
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

> **Hopper:** That's its colour! We asked for its petals.

*Whichever they chose, Grace takes it a line at a time:*

> **Grace:** An **object** is a kind of thing you describe yourself. Every flower has a colour, which is text, and petals, which is a number. Those are its **fields**.
>
> **Grace:** `a new flower` makes one, with its fields filled in between the curly brackets. And `'s` means just what it does when we say it: the daisy's petals.

## Beat 2: more than one (Predict)

*Hopper changes the last line, and adds two:*

```cufet
Define object flower with (the text colour, the number petals).
Define daisy as a new flower { the colour "white", the petals 12 }.
Define rose as a new flower { the colour "red", the petals 30 }.
State "The rose is {rose's colour}.".
State "The daisy is {daisy's colour}.".
```

> **Hopper:** Two flowers now! What will it say?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `The rose is red.`, then `The daisy is white.`
- **B.** `The rose is red.`, then `The daisy is red.`
- **C.** `The rose is colour.`, then `The daisy is colour.`

*The player picks one and presses Run.*

```output
The rose is red.
The daisy is white.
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
Define object flower with (the text colour, the number petals).
Define daisy as a new flower { the colour "white", the petals 12 }.
The petals of daisy becomes daisy's petals - 1.
State daisy's petals.
```

> **Grace:** Type what you think it will say now, friend.

*The player types a guess, then presses Run.*

```output
11
```

*Whatever they guessed:*

> **Grace:** A field can become something new, the same way a variable can. `the petals of daisy` and `daisy's petals` are the same thing, said two ways.
>
> **Hopper:** It tasted like a daisy.

*A wrong guess is never a fail. Running it shows the answer.*

## Beat 4: fill in everything (Will it run?)

*Hopper writes:*

```cufet
Define object flower with (the text colour, the number petals).
Define daisy as a new flower { the colour "white", the petals 12 }.
Define tulip as a new flower { the colour "yellow" }.
State tulip's colour.
```

> **Hopper:** I didn't count the tulip's petals. It only has to say the colour, so it's fine, right?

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

> **Grace:** Good little rabbits always count the petals, Hopper.

## Beat 5: a blank page (Make)

*Grace clears the editor.*

> **Hopper:** Wait. I smell something. *Carrots!*
>
> **Grace:** Then tell Cufet what a carrot is, friend. Every carrot has a size, which is a number, and a taste, which is text.
>
> **Hopper:** Make one called `lunch`! It's nine long, and it's sweet. I can tell from here.

*The editor is empty. The output box keeps the task under **Your task:**, "Describe a `carrot`, with a number `size` and a text `taste`. Make one called `lunch`, and say its size and taste." Done when the output is this, judged on the words and numbers only, and the program has a `Define object carrot` and a `new carrot`:*

```output
It is 9 long, and sweet.
```

> **Hopper:** Nine long, and sweet! I *knew* it.
>
> **Grace:** You told Cufet about something it had never heard of, and then you made one. Well done, friend.

### The hint ladder

1. > **Grace:** Three lines: what a carrot is, then making `lunch`, then a sentence with two holes.
2. > **Hopper:** It starts just like the flower! `Define object carrot with`, and then its two fields in round brackets.
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define object carrot with (the number size, the text taste).`
   > `Define lunch as a new carrot { the size 9, the taste "sweet" }.`
   > `State "It is {lunch's size} long, and {lunch's taste}.".`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `Define carrot with (…)`, no `object` | `Line 1, column 15: expected 'as', but found the word 'with'.` | **Grace:** To describe a new kind of thing, it's `Define object carrot`. |
| `(number size, text taste)`, no `the` | `Line 1, column 35: expected ')', but found the name 'size'.` | **Grace:** Each field starts with `the`: `the number size`. |
| `(the size, the taste)`, no kinds | `Line 1, column 36: expected a name, but found the mark ','.` | **Grace:** Say what kind of thing each field is: `the number size`, `the text taste`. |
| A colon at the end of the first line | `Line 2, column 1: an object's body holds only 'Bind …', 'Get …' and 'Set …' definitions …` | **Grace:** That line ends with a period. There's nothing more to say about a carrot yet. |
| `Define lunch as a carrot { … }`, no `new` | `Line 2, column 26: expected '.', but found the mark '{'.` | **Hopper:** It has to be a *new* carrot! `a new carrot`. |
| Round brackets to make it: `a new carrot (…)` | `Line 2, column 30: 'carrot(' looks like a call …` | **Hopper:** Curly brackets for making one! Round ones are for saying what it is. |
| `{ size 9, taste "sweet" }`, no `the` | `Line 2, column 37: expected '}', but found the number 9.` | **Grace:** Each one starts with `the` here too: `the size 9`. |
| `the taste sweet`, no quote marks | `That doesn't work: 'sweet' isn't defined.` and more | **Hopper:** `"sweet"` is text. Quote marks! |
| `the size "9"` | `That doesn't work: field 'size' of 'carrot' must be a number.` and more | **Grace:** You said a size is a number, and `"9"` is text. Take off the quote marks. |
| Leaves out the taste | `That doesn't work: field 'taste' of 'carrot' is missing.` and more | **Hopper:** What does it *taste* like? Every carrot has to say! |
| `{size}` and `{taste}` in the holes | `That doesn't work: 'size' isn't defined.` and more | **Grace:** Whose size? Say whose it is: `{lunch's size}`. |
| `{carrot's size}` | `That doesn't work: 'carrot' isn't defined.` and more | **Grace:** `carrot` is the kind of thing. This one is called `lunch`. |
| `State lunch.` | Runs, prints `carrot(size: 9, taste: sweet)` | **Hopper:** That's the whole carrot! Now say it in a sentence, with two holes. |
| Makes `lunch` without saying what a carrot is | `That doesn't work: 'carrot' is not a defined object type.` and more | **Hopper:** Cufet has never heard of a carrot! Tell it what one is first, on the line above. |
| Two variables, `size` and `taste`, and no object | Prints the right sentence, but isn't done | **Grace:** Right sentence! But they're two separate things there. Put them together in one carrot. |

## Before it ends

*Something rustles, a long way off. Both rabbits go flat. Nothing comes.*

> **Hopper:** *(very small letters)* What was that?
>
> **Grace:** The wind. I think.
>
> **Hopper:** ...Can a flower *do* things, Grace? Or does it only have things?
>
> **Grace:** Ours only has them. So far.

*Back to the garden. The flower bed is lit, and a new sign has appeared beside it: **Things that can do things** (Methods).*

---

## For the Field Guide

**028 Object** (value)
A kind of thing described in a program, and everything each one has. `Define object` describes it, and `a new` makes one.

```cufet
Define object leaf with (the text colour).
Define oak as a new leaf { the colour "green" }.
State oak.
```
Says: `leaf(colour: green)`

**029 Field** (value)
One of the things an object has. `'s` reads it, and it can become something new. Every field is filled in when an object is made.

```cufet
Define object leaf with (the text colour).
Define oak as a new leaf { the colour "green" }.
The colour of oak becomes "brown".
State oak's colour.
```
Says: `brown`

Object would be found after Beat 1, and Field after Beat 4, since it answers Beat 4's question.

## Things to decide

- **Is `'s` a good first way to read a field?** `the petals of daisy` is the other. I used `'s` for reading and `the … of` for changing, because a line can't start with `daisy's` and look like a sentence.
- **The rustle** is there to keep them a little afraid. I haven't decided what it is, and nobody has to know yet.
- **Eating a petal and smelling carrots** keep it light while they're nervous. If the garden should feel more serious, those can go.
