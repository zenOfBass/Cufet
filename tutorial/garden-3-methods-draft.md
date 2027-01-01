# Methods: a working draft

The second topic in the garden, straight after Objects, at the same flower bed. It answers Hopper's question at the end of Objects: "Can a flower *do* things?" What's new, one idea per beat:

1. A **method** is a function written inside an object. `one` is whichever object it is cast on, and `cast daisy's describe` casts it.
2. A method can change the object it is cast on: `One's petals becomes one's petals + 1.`
3. A method can be given things, like any function: `Cast daisy's grow on (3).`
4. Inside a method, a field is always `one's`. `petals` alone is refused.
5. A half-blank page: lunch, the carrot from Objects, is already there. Give it a `bite` method.

Since 2026-12-20 the user reacts to the lesson in play, not to this draft: this file is where the programs are checked against Cufet, and every program and message here is what Cufet really gives.

---

## Opening

*The rabbits are back among the flowers.*

> **Hopper:** So *can* a flower do things, Grace?
>
> **Grace:** It can, if you tell it how. Watch.

## Beat 1: a flower that can describe itself (Predict)

*Grace writes:*

```cufet
Define object flower with (the text color, the number petals):
    Bind text to describe:
        Return "A {one's color} flower, with {one's petals} petals.".
    Done.
Done.
Define daisy as a new flower { the color "white", the petals 12 }.
State cast daisy's describe.
```

> **Grace:** The first line ends with a colon now, so the flower has more to say. Inside it, a function. What do you think the last line says, friend?

- **A.** `A white flower, with 12 petals.` ✓
- **B.** `A {one's color} flower, with {one's petals} petals.`
- **C.** Cufet refuses it: what's `one`?

```output
A white flower, with 12 petals.
```

- **A:** **Hopper:** It knows its own petals!
- **B:** **Grace:** Those are holes, like always. Cufet fills them in before it says anything.
- **C:** **Grace:** `one` is the flower it's cast on. Here, that's the daisy.

*Whichever they chose:*

> **Grace:** A function inside an object is a **method**. `one` is whichever flower it's cast on, so `one's petals` are that flower's own.
>
> **Grace:** It's the same `'s` as always: `cast daisy's describe` casts the daisy's own `describe`.

*Found: Method.*

## Beat 2: growing back (Predict, typed)

> **Hopper:** Can it grow back a petal? Asking for a friend.
>
> **Grace:** Did this friend happen to eat one?

*Hopper writes:*

```cufet
Define object flower with (the text color, the number petals):
    Bind void to bloom:
        One's petals becomes one's petals + 1.
    Done.
Done.
Define daisy as a new flower { the color "white", the petals 12 }.
Cast daisy's bloom.
Cast daisy's bloom.
State daisy's petals.
```

> **Hopper:** Type what you think it will say, friend!

```output
14
```

- A guess of `13`: **Hopper:** It blooms *twice*! Two casts, two petals.

*Whatever they guessed:*

> **Grace:** A method can change the flower it's cast on. `One's petals becomes`, just like `The hops becomes`.
>
> **Hopper:** I ate one, it grew two. Everybody wins.

## Beat 3: given something (Predict)

> **Grace:** A method can be given things too, just like a function.

*Grace writes:*

```cufet
Define object flower with (the text color, the number petals):
    Bind text to describe:
        Return "A {one's color} flower, with {one's petals} petals.".
    Done.
    Bind void to grow, given (the number extra):
        One's petals becomes one's petals + extra.
    Done.
Done.
Define daisy as a new flower { the color "white", the petals 12 }.
Cast daisy's grow on (3).
State cast daisy's describe.
```

> **Hopper:** What does it say now?

- **A.** `A white flower, with 15 petals.` ✓
- **B.** `A white flower, with 12 petals.`
- **C.** `A white flower, with 3 petals.`

```output
A white flower, with 15 petals.
```

- **A:** **Hopper:** Fifteen! A daisy with extra.
- **B:** **Grace:** `grow` ran first, and changed the daisy. `describe` says what it is *now*.
- **C:** **Grace:** It grows *by* three. It still had its twelve.

*Whichever they chose:*

> **Grace:** `given` works the same here as for any function. `on (3)` hands it the three.

## Beat 4: whose petals? (Will it run?)

*Hopper writes:*

```cufet
Define object flower with (the text color, the number petals):
    Bind void to bloom:
        The petals becomes petals + 1.
    Done.
Done.
Define daisy as a new flower { the color "white", the petals 12 }.
Cast daisy's bloom.
State daisy's petals.
```

> **Hopper:** It's the flower's own petals. It knows which ones I mean, right?

```output
That doesn't work: 'petals' isn't defined.
'becomes' changes a name that already exists, and nothing has given this one yet.
Here on line 3, you're trying to change 'petals' here.
```

- **Refused:** **Grace:** Right. `petals` on its own could be anybody's. `one's petals` are the flower's own.
- **Runs:** **Hopper:** I thought it would know too! But inside a method, a field is always `one's`.

*Whichever they chose:*

> **Grace:** `one` is whichever flower it's cast on. `Cast daisy's bloom`, and `one` is the daisy.

*Found: One.*

## Beat 5: lunch (Make)

*Grace clears the editor, and writes lunch from before. Lunch is on the ground beside Hopper, pulled up, and dinner is still in the ground.*

```cufet
Define object carrot with (the number size, the text taste).
Define lunch as a new carrot { the size 9, the taste "crunchy" }.
```

> **Grace:** Here's lunch, from before.
>
> **Hopper:** And now I'm hungry. I'll just have a bite. Or two. ...How many was that? I lose count when I'm chewing!
>
> **Grace:** Then let the carrot keep count. Teach it to be bitten, friend: `bite` makes it one shorter.
>
> **Hopper:** Two bites! Then tell me how long it is, so I know how much is left for later.

*Task: "Give `carrot` a method called `bite` that makes it one shorter. Bite `lunch` twice, then make it say how long it is." Goal: `It is 7 long.` Done when it says that, a `bite` is bound as `void`, it is cast twice (or in a loop), and the sentence isn't typed out whole.*

### The hint ladder

1. **Grace:** Make the carrot's line end with a colon. The method goes underneath, and a `Done.` closes the carrot.
2. **Hopper:** Inside, it's `Bind void to bite:`, and the carrot's own size is `one's size`!
3. **Grace:** Here it is. Type it yourself:

   ```cufet
   Define object carrot with (the number size, the text taste):
       Bind void to bite:
           One's size becomes one's size - 1.
       Done.
   Done.
   Define lunch as a new carrot { the size 9, the taste "crunchy" }.
   Cast lunch's bite.
   Cast lunch's bite.
   State "It is {lunch's size} long.".
   ```

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `bite` never cast, and `{lunch's size - 2}` | Runs, prints the right sentence, but isn't done | **Hopper:** Seven! But I never got my *bites!* `Cast lunch's bite.`, twice. |
| The method under a line that ends in a period | `Line 5, column 1: expected an instruction (like 'State …' or 'Define …'), but found the word 'Done'.` | **Grace:** To put a method inside the carrot, its line ends with a colon, not a period. |
| The change straight in the carrot, with no `Bind` | `an object's body holds only 'Bind …', 'Get …' and 'Set …' definitions …` | **Grace:** That change goes in a method, and the method goes in the carrot: `Bind void to bite:`, with a `Done.` of its own. |
| No `Done.` for the carrot | `Line 5, column 1: an object's body holds only 'Bind …', 'Get …' and 'Set …' definitions …` | **Grace:** The carrot needs its own `Done.`, after the method's. Two colons, two `Done.`s. |
| `lunch's bite.` with no `Cast` | `Line 7, column 13: expected 'becomes', but found the mark '.'.` | **Hopper:** To make it do something, `Cast` it! `Cast lunch's bite.` |
| `Cast bite.` | `That doesn't work: 'bite' isn't defined, so there is nothing to cast.` | **Grace:** Whose bite? `Cast lunch's bite.` |
| `bite` on its own, not inside the carrot | `That doesn't work: 'one' isn't defined.` and more | **Grace:** `one` only means something inside the carrot. End the carrot's line with a colon, put `bite` under it, and close the carrot with its own `Done.` |
| `One's size - 1.` | `expected 'becomes', but found the mark '-'.` | **Grace:** That takes one off, but nothing keeps it. The whole line is `One's size becomes one's size - 1.` |
| `The size becomes size - 1.` | `That doesn't work: 'size' isn't defined.` | **Grace:** Inside a method, the carrot's own size is `one's size`. |
| `The lunch's size becomes …` in the method | `That doesn't work: 'lunch' isn't defined.` (A function or method uses the names it can see where it is WRITTEN) | **Grace:** The method doesn't know `lunch`. Whichever carrot it's cast on is `one`. |
| `Bind number to bite` | `… method 'bite' is declared to give back a number, but it can reach its end without returning one.` | **Grace:** `bite` doesn't give anything back. That's `void`. |
| `State cast lunch's bite.` | `That doesn't work: this function gives nothing back — it can't be used as a value.` | **Hopper:** `bite` doesn't say anything, it just bites! Cast it on its own line. |
| `Cast carrot's bite.` | `That doesn't work: 'carrot' isn't defined.` | **Grace:** `carrot` is the kind of thing. This one is called `lunch`. |
| One bite | `It is 8 long.` | **Hopper:** Only one bite? I want two! |
| The `State` between two bites | `It is 8 long.` | **Grace:** It said that before the last bite. Say how long it is at the very end. |
| `Bind number to bite`, and `Return one's size - 1.` | `It is 9 long.` | **Grace:** `bite` worked out one less, and gave it back. The carrot didn't change. Inside `bite`, use `becomes`: `One's size becomes one's size - 1.` |
| `+ 1` | `It is 11 long.` | **Hopper:** It *grew*! A bite makes it shorter. |
| `State lunch's size.` | Runs, prints `7` | **Hopper:** Seven! That's it! Now say it in a sentence: `"It is {lunch's size} long."` |
| Two taken off by hand, no method | `It is 7 long.`, not done | **Grace:** Right answer! But teach the carrot to be bitten: give it a `bite` method. |
| `State "It is 7 long.".` | Prints the right line, but isn't done | **Grace:** You counted that yourself! Leave a hole, and let the carrot say it: `{lunch's size}`. |
| A `bite` that takes two, cast once | `It is 7 long.`, not done | **Hopper:** Seven! But that was one *big* bite, and I want two. One off each time! |

*Done:*

> **Hopper:** Seven long! Two bites, and the rest is for later.

*Hopper hops to lunch and takes two bites, and it gets shorter by two. He hops home.*

> **Grace:** You taught a carrot to be bitten, and to keep count.

## Before it ends

> **Hopper:** Do you think *real* rabbits save some for later?
>
> **Grace:** You just did.
>
> **Hopper:** ...I want the rest now.

*The map opens.*

---

## For the Field Guide

**Method** (instruction): A function written inside an object, and cast on one of them. `cast maria's croak` casts the `croak` of `maria`.

```cufet
Define object frog with (the text name):
    Bind text to croak:
        Return "{one's name} says ribbit.".
    Done.
Done.
Define maria as a new frog { the name "Maria" }.
State cast maria's croak.
```
Says: `Maria says ribbit.`

**One** (value): Inside a method, the object it was cast on. A change to `one's` field changes that object.

```cufet
Define object pond with (the number lilies):
    Bind void to grow:
        One's lilies becomes one's lilies + 1.
    Done.
Done.
Define home as a new pond { the lilies 3 }.
Cast home's grow.
State home's lilies.
```
Says: `4`

## Decided (2026-12-23)

- **The rabbits need it.** As in Objects, Hopper cannot hold it in his head: he loses count of his bites while chewing, so the carrot keeps count. The exercise is unchanged; what changed is the reason, and that Hopper takes the two bites on screen once the program has said how much is left.
