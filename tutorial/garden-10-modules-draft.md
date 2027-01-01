# Garden: Modules (draft)

A place in the garden, reached from Objects on the map. Built 2026-12-26 at `?at=modules`.

★ It leans on what an object is (Objects), on lesson 7's series and `For each`, and on lesson 8's functions. A player may not have been to Methods, so a function inside an object, and `'s` before a function's name, are shown here.

The rabbits need it: an enormous turnip takes a tug of fourteen, and neither of them has that. Hopper starts hard and gets tired, and Grace starts gently and tugs harder. Each has a `tug`, and neither will give up the name. What the program prints is how hard they tug together on each turn, so they know which one it comes out on.

★ Why a module, when one `tug` could be called something else: it is Hopper's tug, and it is Grace's tug. Whose it is goes in the module's name.

★ `Done.` puts back whatever was pulled. Beat 4 says so ("*Every* time?" "Every time."), and the last line is the joke that sets up. Nobody explains it.

## Opening

*In the garden, at dusk. An enormous turnip is stuck in the ground between them, with only its leaves and its shoulders showing.*

> **Hopper:** That's the biggest turnip I've *ever* seen! And it won't come *out!*
>
> **Grace:** How hard did you tug?
>
> **Hopper:** *Really* hard! And then a bit less. And then a bit less than that.
>
> **Grace:** I go the other way. I start off gently, and tug harder every turn. Let's write them both down.

## Beat 1: the same name twice (Will it run?)

*Grace writes:*

```cufet
Bind number to tug, given (the number turn):
    Return 10 - turn.
Done.
Bind number to tug, given (the number turn):
    Return turn * 2.
Done.
State cast tug on (1).
```

> **Hopper:** The top one's mine! It's nine on the first turn, and one less every time.
>
> **Grace:** And mine's under it. It's two on the first turn, then four, then six.
>
> **Hopper:** Will it run?

Options: Runs; Refused (right).

- Runs: **Grace:** There's nothing wrong with either of them. But look what they're called.
- Refused: **Hopper:** You saw it! They've got the same *name!*

*Whichever they chose:*

> **Grace:** They're both called `tug`. When we cast it, Cufet can't tell whose we mean.
>
> **Hopper:** Then call yours something else!
>
> **Grace:** But it's *my* tug, Hopper. Call yours something else.
>
> **Hopper:** But it's *my* tug!
>
> **Grace:** ...Then we'll each keep our own.

## Beat 2: a module (Predict)

*Grace writes:*

```cufet
Define object hopper with module:
    Bind number to tug, given (the number turn):
        Return 10 - turn.
    Done.
Done.
Pull hopper.
    State cast hopper's tug on (1).
Done.
```

> **Grace:** This is a **module**: a part of a program, with a name of its own. It's called `hopper`, and the `tug` inside it is his.
>
> **Hopper:** It's *me!* What'll it say?

Options: `9` (right); `1`; `10`.

- `9`: **Hopper:** *Nine!* That's how hard I tug when I'm not tired yet.
- `1`: **Grace:** That's which turn it is. His tug is ten, take away the turn.
- `10`: **Grace:** It starts from ten, and takes the turn away. So the first one is nine.

*Whichever they chose:*

> **Grace:** It's described like an object, but it says `with module`. It has no fields, and you don't make a new one. You *pull* it.
>
> **Grace:** After `Pull hopper.`, you can use what's in there. `hopper's tug` is the `tug` that belongs to `hopper`.
>
> **Hopper:** *Pull hopper?* You're meant to pull the *turnip!*

## Beat 3: two modules, and one name in both (Predict)

*Grace writes:*

```cufet
Define object hopper with module:
    Bind number to tug, given (the number turn):
        Return 10 - turn.
    Done.
Done.
Define object grace with module:
    Bind number to tug, given (the number turn):
        Return turn * 2.
    Done.
Done.
Pull hopper.
    Pull grace.
        State cast hopper's tug on (3).
        State cast grace's tug on (3).
    Done.
Done.
```

> **Grace:** Now there's a module for me, too. One pull can go inside another, and then you can use us both.
>
> **Hopper:** It's the third turn! Type what they'll say!

*The player types what it will say: `7` and `6`. A wrong guess is never a fail.*

- both right: **Hopper:** Both of them! You didn't mix us up *once!*
- the first wrong: **Hopper:** Mine's ten, take away the turn. So that's *seven!*
- the second wrong: **Grace:** Mine's the turn, times two. So on the third one, it's six.

*Whatever they guessed:*

> **Grace:** Both of them are called `tug`, and it doesn't matter anymore. `hopper's` and `grace's` say whose it is.

## Beat 4: putting them back (Will it run?)

*Hopper writes:*

```cufet
Define object hopper with module:
    Bind number to tug, given (the number turn):
        Return 10 - turn.
    Done.
Done.
Define object grace with module:
    Bind number to tug, given (the number turn):
        Return turn * 2.
    Done.
Done.
Pull hopper.
    Pull grace.
        State cast grace's tug on (1).
    Done.
    State cast hopper's tug on (1).
Done.
```

> **Hopper:** I moved mine down a bit! Now it's after a `Done.` Will it run?

Options: Runs (right); Refused.

- Runs: **Hopper:** It does! That `Done.` was *hers!*
- Refused: **Grace:** It would be, for me! But that `Done.` goes with `Pull grace.`, so Hopper's still out.

*Whichever they chose:*

> **Grace:** A `Done.` puts back whatever you pulled. The one that goes with `Pull grace.` puts me back, and the last one puts Hopper back.
>
> **Hopper:** *Every* time?
>
> **Grace:** Every time.

*Found: Module, Pull a module.*

## Beat 5: both together (Make)

*Hopper writes:*

```cufet
Define object hopper with module:
    Bind number to tug, given (the number turn):
        Return 10 - turn.
    Done.
Done.
Define turns as a series with (1, 2, 3, 4, 5).
```

> **Grace:** A turnip that size takes a tug of *fourteen*.
>
> **Hopper:** The most I can do is nine!
>
> **Grace:** And I'd have to tug for *seven* turns. So let's both do it at once.
>
> **Grace:** Give me a module too, friend, and add us up. How hard do we tug together, on each turn?

*Task: "Write a module called `grace`, with a `tug` that gives back `turn * 2`. Then pull both modules, go through `turns`, and say how hard the two of them tug together on each one." Done when it says this, judged on the words only, Hopper's module and the turns are as they were, Grace's module has a `tug` that doubles the turn, both are pulled and asked, and a loop goes through the turns:*

```output
11
12
13
14
15
```

### The hint ladder

1. > **Grace:** Start with my module. It's just like Hopper's, with my name on it, and `turn * 2` where he has `10 - turn`.
2. > **Hopper:** Then pull us *both*, one inside the other, and put the `For each` in the middle! Each time around, it's my tug `+` Grace's tug.
3. > **Grace:** Here it is. Type it yourself, under Hopper's lines:
   >
   > `Define object grace with module:`
   > `    Bind number to tug, given (the number turn):`
   > `        Return turn * 2.`
   > `    Done.`
   > `Done.`
   > `Pull hopper.`
   > `    Pull grace.`
   > `        For each turn in turns, repeat:`
   > `            State cast hopper's tug on (turn) + cast grace's tug on (turn).`
   > `        Done.`
   > `    Done.`
   > `Done.`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| The turns said too (right, and is done) | **Grace:** And you said more than I asked for! Now we can't lose count. |
| Grace's tug in Hopper's module | **Hopper:** That's *my* module! It's already got a `tug` in it. Grace needs one of her own. |
| A module with fields | **Grace:** A module has no fields, so it doesn't need the parentheses. It's just `Define object grace with module:`. |
| A rabbit with a capital | **Hopper:** In a program, our names start *small!* It's `hopper`, and `grace`. |
| A module named with a capital | **Grace:** Names start small, a module's too. And this one's mine, so it's `grace`. |
| Grace's module inside Hopper's | **Hopper:** Hey, you've put Grace inside *my* module! Mine needs its last `Done.` before hers starts. |
| A self in the module | **Grace:** There's no `self` in Cufet, and we don't need one. The turn is handed to my `tug`, so it's just `turn`: `Return turn * 2.` |
| The module said another way | **Grace:** That line goes like this: `Define object grace with module:`. |
| A module with no colon | **Grace:** That line ends with a colon, and what belongs to the module goes on the lines under it. |
| An object that is no module | **Hopper:** That's an object, but it isn't a module yet! Put `with module` after its name: `Define object grace with module:`. |
| A book of Grace | **Grace:** I'm not a book! Mine says `with module`, just like Hopper's. |
| Two loose tugs again | **Grace:** That's two of them side by side again, with one name. Put mine in a module called `grace`. |
| No function in the module | **Grace:** That needs to go in a function, and the function goes in the module: `Bind number to tug, given (the number turn):`. |
| The module missing a Done | **Hopper:** There's a `Done.` missing up there! The `tug` needs one, and so does the module it's in. |
| A tug with no Bind | **Grace:** A function starts with `Bind`: `Bind number to tug, given (the number turn):`. |
| A tug that says no kind | **Grace:** Say what it gives back first, and then its name: `Bind number to tug`. |
| A tug by another name | **Hopper:** Call it `tug`, the same as mine! It's in Grace's own module, so nobody will mix them up. |
| A tug with no turn to go by | **Grace:** My `tug` has to be told which turn it is: `Bind number to tug, given (the number turn):`. |
| The tug where the turn goes | **Grace:** Look inside my `tug`. It gives back the *turn*, times two: `Return turn * 2.` |
| A tug that is no number | **Grace:** How hard I tug is a number, so it's `Bind number to tug`. |
| A tug that gives nothing back | **Hopper:** It worked out the number, and then it kept it! A function hands it over with `Return`. |
| Two in one pull | **Grace:** One at a time! `Pull hopper.` first, and then `Pull grace.` inside it. |
| A colon after a pull | **Grace:** A pull ends with a period, though it has a `Done.` too: `Pull hopper.` |
| Pulled like a book | **Hopper:** Do I *look* like a book? It's just `Pull hopper.`! |
| Any old rabbit pulled | **Hopper:** That's any old rabbit. We want *me!* `Pull hopper.` |
| The word module in a pull | **Grace:** Its name is all it needs: `Pull hopper.` |
| Only the tug pulled | **Grace:** You pull the whole module, and ask it for the `tug` afterward: `Pull hopper.` |
| A name pulled in quote marks | **Hopper:** My name isn't something to say here, so it has no quote marks! `Pull hopper.` |
| Another word for Pull | **Hopper:** The word is `Pull`! `Pull hopper.` |
| A tug after the Done | **Grace:** One of us has gone back by then. Whatever asks for a `tug` goes before that module's `Done.` |
| Pulled one after the other | **Grace:** What you define after a pull is gone at its `Done.` Put one pull inside the other, and you can use us both at once. |
| Nothing by that name to pull | **Grace:** There's no module by that name. Check that it's spelled the same way in both places. |
| Somebody not pulled | **Grace:** You can't use what's in a module until you pull it, and there are two of us. `Pull hopper.`, and then `Pull grace.` inside it. |
| A pull or a loop without its Done | **Hopper:** Count the `Done.`s at the end! The loop needs one, and so does each pull. |
| One Done more than the blocks | **Grace:** There's one `Done.` too many. At the end you need three: for the loop, and for each pull. |
| A name and a tug with no 's | **Hopper:** It's *my* tug, so it needs an `'s`: `hopper's tug`! |
| Nobody's tug | **Grace:** *Whose* tug? There are two of them: `hopper's tug`, and `grace's tug`. |
| A tug with no cast | **Hopper:** A `tug` is a function, so it needs a `cast`: `cast hopper's tug on (turn)`! |
| The tug of somebody | **Grace:** With a function, it's said the other way around: `cast hopper's tug on (turn)`. |
| A tug with no on | **Grace:** The turn goes after an `on`: `cast hopper's tug on (turn)`. |
| A tug on no turn | **Hopper:** On *which* turn? It matters! `cast hopper's tug on (turn)`. |
| A curly mark in hopper's | **Hopper:** That mark's the curly kind! Cufet needs the straight one: `hopper's`. |
| And for adding | **Grace:** To add two numbers up, put a `+` between them. |
| The tugs in quote marks | **Grace:** In quote marks they're words, and words can't be added up. Take the quote marks off, and the curly brackets too. |
| Made new, and refused | **Grace:** You don't make a new one of a module. You pull it: `Pull grace.` |
| All the turns at once | **Hopper:** That's all five turns at once! Go through `turns` with `For each`, and ask about one `turn`. |
| No loop through the turns | **Grace:** There's no `turn` yet. The loop makes one each time around: `For each turn in turns, repeat:`. |
| A hole round the sum | **Grace:** A hole only goes inside quote marks. A number doesn't need one, so leave the curly brackets off. |
| Nothing under the turns | **Hopper:** That's only my half! Grace needs a module of her own, underneath. |
| Hopper's half changed | **Hopper:** Something's different up there! Put my module and the `turns` back the way they were, and write yours underneath. |
| A module, and nobody pulled | **Grace:** That's my module! Now pull us both, and go through `turns`. |
| Tugged, and never said | **Hopper:** We tugged and *tugged*, and nobody said how hard! It needs a `State`. |
| Made new, and no module | **Grace:** That's an object, and I asked for a module: `Define object grace with module:`. Then you don't have to make a new one. You just pull it. |
| Made new, and not pulled | **Grace:** That works, but there's only one of me! You don't have to make a module. Pull it: `Pull grace.` |
| A module with another name | **Grace:** That's a good module! But it's mine, so call it `grace`. |
| Grace's tug left loose | **Grace:** That's how I tug! But it isn't in anything, so nobody can tell it's mine. Put it in a module called `grace`. |
| The tugs worked out by hand | **Grace:** Right numbers! But my half isn't anywhere. Write me a module called `grace`, with a `tug` in it, and ask for that. |
| Not how Grace tugs | **Grace:** That isn't how I tug. It's two on the first turn, then four, then six. So my `tug` gives back `turn * 2`. |
| Somebody never asked | **Grace:** Right numbers! But you did some of the tugging yourself. Ask for `hopper's tug` and `grace's tug`, and add those. |
| Asked, and never used | **Hopper:** You asked us how hard we tug, and then you didn't *use* it! Add up what we gave you. |
| One turn after another | **Grace:** Right numbers! But the next turnip might take *twenty* turns. Go through `turns` with `For each`, and it won't matter. |
| Only the turn it comes out | **Hopper:** You found it already! But show us all the turns, so we can see it coming. |
| Stopped at fourteen | **Hopper:** You stopped when it's out! That's clever. But say the last turn too, in case it hangs on. |
| Only one of the turns | **Grace:** That's one turn. Go through `turns` with `For each`, and say how hard we tug on every one. |
| The same turn every time | **Hopper:** That's the same turn, five times over! Give each `tug` the `turn` it's on. |
| Only one rabbit | **Grace:** That's only one of us. Add the two tugs together, on each turn. |
| Both tugs, and not added | **Hopper:** That's how hard we *each* tug! But we're doing it together, so add them up with a `+`. |
| Hopper twice | **Hopper:** That's *two* of me! One of those is meant to be `grace's tug`. |
| Grace twice | **Grace:** That's two of me. One of those should be `hopper's tug`. |
| One tug taken from the other | **Grace:** That takes one tug away from the other. We're both pulling the same way, so add them. |
| Every turn in one number | **Hopper:** *Sixty-five?* That's all the turns added up! Say how hard we tug on each one. |
| Each turn on top of the last | **Grace:** That keeps the turns before, and adds to them. Each turn is a new tug, so start again each time around. |
| The turns all on one line | **Grace:** Those are the right numbers, all in one go. Say each one on a line of its own. |
| The words of the tugs | **Hopper:** It only said the words! Take off the quote marks, and it'll work them out. |
| The tugs and more | **Grace:** Everything we need is there, and then some. Say one line for each turn. |

*Done:*

> **Grace:** Eleven, twelve, thirteen, *fourteen*. That's the fourth turn.
>
> **Hopper:** Only *four?* Come on, come on!

*They hop to the turnip, one on each side, and heave together. It rises a little on the second and the third, and comes out on the fourth. They jump, and hop home.*

> **Grace:** It's *out!* There. All d—
>
> **Hopper:** *Don't say it!*

*The map opens.*

---

## For the Field Guide

Numbered after Methods and before Unions (Modules is two places from Void, by way of Objects).

**Module** (value): A part of a program, with a name of its own. It is an object with no fields, and `with module` after its name. What is inside belongs to it, so two modules can each have a function with the same name.

**Pull a module** (instruction): Brings a module out, so that what is in it can be used by the module's name and `'s`. Its `Done.` puts the module back. One pull can go inside another.
