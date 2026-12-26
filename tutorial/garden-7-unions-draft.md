# Garden: Unions (draft)

A place in the garden, reached from Objects and from Maps on the map. Built 2026-12-25 at `?at=kinds`.

★ A player may come here from either, so nothing needs an object or a map, or anything those stories said. It leans on lesson 5's `If` and `Otherwise`, and on lesson 7's series and `For each`.

The rabbits need it: Grace wants to know how far it is to something to eat, there and back. Hopper answers in hops when he feels like it, and in words when he doesn't. What the program prints is where they go.

★ `Judge` isn't taught here. `is a` is all the puzzle needs, and it goes in an `If`, which the player knows. A player who uses `Judge` anyway is right.

## Opening

*In the garden, at dusk.*

> **Grace:** How far is it to the strawberries, Hopper?
>
> **Hopper:** Twelve hops!
>
> **Grace:** And the beans?
>
> **Hopper:** *Too far.*
>
> **Grace:** That isn't a number.
>
> **Hopper:** It's my answer, though!
>
> **Grace:** Then I need a variable that can hold a number *or* words.

## Beat 1: one variable, two kinds (Predict)

*Grace writes:*

```cufet
Define the (number or text) answer as 12.
State answer.
The answer becomes "too far".
State answer.
```

> **Grace:** What do you think it says, friend?

Options: `12`, then `too far` (right); `12`, then `12`; `number`, then `text`.

- right: **Hopper:** Both of my answers, in one variable!
- `12`, then `12`: **Grace:** The third line gives it a new value, so the last line says the new one.
- `number`, then `text`: **Grace:** `number` and `text` are the kinds of thing it can hold. What it says is whatever it's holding.

*Whichever they chose:*

> **Grace:** Most variables keep to one kind. Make one with a number, and it only ever holds numbers.
>
> **Grace:** This one can hold either: a `(number or text)`. A choice of kinds like that is a **union**.

*Found: Union.*

## Beat 2: not without asking (Will it run?)

> **Grace:** Now, there *and back* is twice as far. So I'll double it.

*Grace writes:*

```cufet
Define the (number or text) answer as 12.
State answer * 2.
```

> **Hopper:** Will it do it?

*Refused: `arithmetic requires numbers on both sides`. Cufet's message says what to do: `Check which it is first: 'If answer is a number:'.`*

- Runs: **Hopper:** But it's *twelve!* Anybody can double twelve!
- Refused: **Hopper:** You knew! But it's *twelve!* Anybody can double twelve!

*Whichever they chose:*

> **Grace:** It's 12 this time. It could just as well be "too far", and nobody can double that.
>
> **Grace:** So with a union, you ask which kind it is first.

## Beat 3: asking which kind (Predict)

*Grace writes:*

```cufet
Define the (number or text) answer as 12.
If answer is a number, state answer * 2.
Otherwise, state answer.
```

> **Grace:** What will it say now?

Options: `24` (right); `12`; `24`, then `12`.

- `24`: **Hopper:** Twelve there, and twelve back!
- `12`: **Grace:** The last line is for when it *isn't* a number. This one is, so it's doubled.
- both: **Grace:** Only one of them is ever done, the `If` or the `Otherwise`. It's a number, so it's the `If`.

*Whichever they chose:*

> **Grace:** `is a` asks what kind of thing it is. If the answer is yes, Cufet knows it has a number, and lets you double it.
>
> **Grace:** After `Otherwise`, it can only be text. So that's said just as it is.

*Found: Is a.*

## Beat 4: a whole series of them (Predict)

> **Hopper:** Ask me some more! I have *lots* of answers.

*Grace writes:*

```cufet
Define answers as a series of (number or text)
    with (12, "too far", 5).
For each answer in answers, repeat:
    State answer is a number.
Done.
```

> **Grace:** This one only asks. What will it say?

Options: `true`, then `false`, then `true` (right); `12`, then `too far`, then `5`; `true`, then `true`, then `true`.

- right: **Hopper:** A number, not a number, a number. That's just how I said them!
- the answers: **Grace:** That's what `State answer` would say. This line asks a question, so it says `true` or `false`.
- all `true`: **Grace:** The one in the middle is text, so that one's `false`.

*Whichever they chose:*

> **Grace:** A series keeps to one kind too, unless you say so: `a series of (number or text)`.

## Beat 5: there and back (Make)

*Grace writes:*

```cufet
Define answers as a series of (number or text)
    with (5, "too far", 12, "after lunch").
```

> **Hopper:** I'm *hungry.*
>
> **Grace:** Then we'll go to whatever's nearest. I asked you about the peas, the beans, the strawberries and the pond, in that order.
>
> **Hopper:** And I told you!
>
> **Grace:** How far is each one there and back, friend? Wherever he gave us a number, that is.
>
> **Hopper:** And say my other answers just the way I said them!

*Task: "Go through `answers`. When one is a number, double it for there and back, and say it with "hops" after it. When it's text, say it just as it is." Done when it says this, judged on the words only, Grace's line is as it was, a loop goes through it and asks what kind each one is, and none of the answers, doubled or not, are written in what the player adds:*

```output
10 hops
too far
24 hops
after lunch
```

### The hint ladder

1. > **Grace:** A `For each` goes through `answers`. Inside it, ask what kind each one is, and say one thing or the other.
2. > **Hopper:** It's `If answer is a number` again! And you can double it right in the hole: `"{answer * 2} hops"`.
3. > **Grace:** Here it is. Type it yourself, under my line:
   >
   > `For each answer in answers, repeat:`
   > `    If answer is a number, state "{answer * 2} hops".`
   > `    Otherwise, state answer.`
   > `Done.`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `"{answer * 2} hops there and back"` | Right, and is done | **Grace:** There and back! Now nobody can think it's only one way. |
| `If the type of answer is …`, `answer's kind`, `If answer = number` | `you're trying to access field 'type' on something that isn't a record or object` and more | **Grace:** To ask what kind it is, say `If answer is a number`. |
| `If answer is number`, `is text` | `expected 'of', but found the mark ','.`, or `'text' isn't defined.` | **Hopper:** There's an `a` in it! `is a number`, or `is a text`. |
| `If answer is a "number"` | `expected a type, …, but found the text "number".` | **Hopper:** A kind isn't something to say! No quote marks: `is a number`. |
| `If answer is a string` | `'string' is not a defined type.` | **Grace:** Cufet's words for the two kinds are `number` and `text`. |
| `If not answer is a number` | `Check which it is first: 'If answer is a number:'.` | **Grace:** The `not` goes inside the question: `If answer is not a number`. |
| `If answer is a number`, with no `For each` | `'answer' isn't defined.` | **Grace:** There's no `answer` yet. The loop makes one each time round: `For each answer in answers, repeat:`. |
| `"{answer * 2 hops}"`, `{answer times 2}`, `{answer x 2}` | `expected '}', but found the name 'hops'.` | **Grace:** Only the sum goes in the hole, with a `*`: `"{answer * 2} hops"`. |
| Takes `of (number or text)` out of Grace's line | `every item in a series must be the same type.` | **Grace:** Without `of (number or text)`, a series keeps to one kind. Put my line back the way it was. |
| `"{answer * 2} hop"` | Says `10 hop` | **Hopper:** More than one of them is `hops`, with an `s`! |
| `If answer is "too far"`, and doubles the rest | `arithmetic requires numbers on both sides.` | **Grace:** He might say anything at all, so don't ask about the words. Ask about the kind: `If answer is a number`. |
| `(the first of answers) * 2`, asked about or not | `This value could be any of (number or text).` | **Grace:** Cufet can only keep track of a variable. Go through `answers` with `For each`, and ask about the variable it gives you. |
| `The answer becomes answer * 2.`, then `State "{answer} hops".`, after asking | `Check which it is first: 'If answer is a number:'.`, since the new value could be either kind again | **Grace:** Leave `answer` the way it is. Double it in the line that says it: `"{answer * 2} hops"`. |
| Doubles after the `Otherwise`, or outside the `If` | `arithmetic requires numbers on both sides.` | **Grace:** Cufet lets you double it only where it's sure to be a number: on the side of the `If` where the answer to `is a number` is yes. |
| `answer * 2` with no `If` | `Check which it is first: 'If answer is a number:'.` | **Grace:** They aren't all numbers, so ask before you double: `If answer is a number`. |
| `State "{answer} hops".`, with no `If` | `'converted to text' doesn't work on (number or text) values.`, and `Check which it is first` | **Grace:** A hole needs to know what kind it has, too. Ask before you use it: `If answer is a number`. |
| `If answer is a number state …` | `Cufet needs a comma or a colon before 'state'` | **Grace:** A comma goes after the question, and one after `Otherwise`: `If answer is a number,` and then what to do. |
| `answer * 2 joined to " hops"`, or `answer * 2 "hops"` | `you can only join text to text.`, or `expected '.', but found the text "hops".` | **Hopper:** Put it in a hole! `"{answer * 2} hops"`. |
| Runs Grace's line as it is | Runs, and says nothing | **Hopper:** That's only what Grace wrote! Go through it, underneath. |
| Changes Grace's line | Runs | **Hopper:** Those aren't my answers! Put back what I said, and work it out underneath. |
| `If answers is a number` in the loop | Runs, with a warning, and says the whole series four times | **Grace:** `answers` is all of them at once. Ask about just the one your loop is on. |
| `State answers.` | Says `(5, too far, 12, after lunch)` | **Hopper:** That's everything I said, all at once! Go through it one at a time. |
| `State "10 hops".` and so on, or `If answer is 5` | Says the right words, but isn't done | **Grace:** Right words! But you worked them out yourself. Let the program do it: `answer * 2`, whatever the answer is. |
| A variable and an `If` for each one, and no loop | Says the right words, but isn't done | **Grace:** Right words! But he'll have more to say tomorrow. Go through `answers` with `For each`, and it won't matter how many there are. |
| `"answer * 2 hops"`, with no hole | Says `answer * 2 hops` | **Hopper:** It only said the words! What it should work out goes in curly brackets: `{answer * 2}`. |
| `Otherwise, state "answer".` | Says `answer` for his words | **Hopper:** It said the *word* "answer"! Take off the quote marks, and it'll say mine. |
| `"{answer} hops"` after the `Otherwise` too | Says `too far hops` | **Grace:** "Too far hops"? Only the numbers get `hops` after them. After `Otherwise`, say his words on their own. |
| `"{answer} hops"`, not doubled | Says `5 hops` and `12 hops` | **Grace:** That's how far it is to get there. We have to come back, too! Double it. |
| The `If`, and no `Otherwise` | Says `10 hops` and `24 hops` | **Hopper:** Where did my *other* answers go? They need an `Otherwise`! |
| Only `If answer is a text` | Says `too far` and `after lunch` | **Grace:** Those are the ones that aren't numbers. Now the ones that are: double them, and put `hops` after. |
| `state answer * 2` | Says `10` and `24`, with his words between | **Grace:** Right numbers! Ten of what, though? Put `hops` after them. |
| `State answer.` after the `If`, with no `Otherwise` | Says each number doubled, and then again as it was | **Grace:** Everything we need is there, and then some. For each answer, say one thing or the other: that's what `Otherwise` is for. |
| `State answer is a number.` in the loop | Says `true`, `false`, `true`, `false` | **Grace:** That's which ones are numbers. Now do something about it: put the question after an `If`. |

*Done:*

> **Grace:** The peas are nearest. That's ten hops, there and back.
>
> **Hopper:** Is that lunch?
>
> **Grace:** That's lunch.
>
> **Grace:** You had two kinds of answer in one series, friend, and you knew what to do with each.

*Off they go to the peas, and then they're back.*

> **Grace:** You said "after lunch" for the pond, Hopper. Well, it's after lunch. How far is it?
>
> **Hopper:** *Too far.*

*The map opens.*

---

## For the Field Guide

Numbered after Methods (both are two places from Void, and Unions comes last by name).

**Union** `( or )` (value): A choice of kinds, for a value that can be any one of them. A program has to ask which kind it is before using it as just one.

**Is a** (instruction): Asks what kind of value something is. After an `If` that asks it, the value can be used as that kind. After its `Otherwise`, what is left is the other kinds.
