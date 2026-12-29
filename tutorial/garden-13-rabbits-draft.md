# Garden: Rabbits (draft)

A place in the garden, reached from Modules on the map. Built 2026-12-27 at `?at=rabbits`.

★ It leans on Modules' `Pull` and its `Done.`, and on the nine lessons. `a series of text` with nothing in it, and `Insert`, are shown here for the first time. Nothing Modules' story said is needed.

★ The rabbits need it: the farmer mustn't find a mess, so the pile has to be tidied away, and they want the beans that are in it. What is in the basket at the end is what they eat.

★ What is on the ground is what is in the program, thing for thing, and the rabbit that is pulled is on the stage: a small brown one that hops through behind the other two and tidies everything up. The first time, that is the beans as well.

★ Taught: what is made in a rabbit's block is gone at its `Done.`; what was made before it stays, and keeps what is put in it; and a series made inside can't be kept whole. Named rabbits, tasks, and what a rabbit does for memory are left for later places.

## Opening

*In the garden, at dusk. Nothing is picked yet.*

> **Hopper:** The *beans* are ripe! Let's pick some!
>
> **Grace:** You'll leave pods all over the ground, Hopper. The farmer will know we've been here.
>
> **Hopper:** So who's going to tidy *up?*
>
> **Grace:** We'll pull a rabbit.
>
> **Hopper:** *I'm* a rabbit!
>
> **Grace:** A different one, Hopper.

## Beat 1: a rabbit tidies up (run it)

*Grace writes:*

```cufet
Pull a rabbit.
    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").
    State pile.
Done.
```

> **Grace:** First comes the rabbit: `Pull a rabbit.` Then comes our pile, with everything we pick. And at the `Done.`, the rabbit tidies up.

*The player runs it. If they wait:* **Hopper:** Press Run! I want to see who *comes!*

*A small brown rabbit hops in. A pile lands on the ground in front of it: pod, bean, pod, bean, stalk. The rabbit tidies up everything, the beans too, and hops off.*

> **Hopper:** It tidied up the *beans!*
>
> **Grace:** It tidies up everything. When it gets to its `Done.`, whatever was made since it came is gone.
>
> **Hopper:** Maybe it left *one.* I'll look.

## Beat 2: gone at its `Done.` (Will it run?)

*Hopper writes:*

```cufet
Pull a rabbit.
    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").
Done.
State pile.
```

Options: Runs; Refused (right).

- Runs: **Grace:** It would, if there were still a pile. But Hopper's line comes after the `Done.`
- Refused: **Hopper:** There *isn't* any pile!

*Whichever they chose:*

> **Grace:** The pile was made after the rabbit came, so it went when the rabbit did. After the `Done.`, there's nothing called `pile`.

*Found: Rabbit.*

> **Hopper:** But I *wanted* the beans!
>
> **Grace:** Then let's pick some more. And this time, we'll bring a basket.

*An empty basket stands on the ground between the rabbits.*

## Beat 3: a basket from before it came (Predict)

*Grace writes:*

```cufet
Define basket as a series of text.
Pull a rabbit.
    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").
    Insert the second of pile into basket.
Done.
State basket.
```

> **Grace:** The first line is our basket: a series, with nothing in it yet. `Insert` puts something in it.
>
> **Hopper:** And *then* the rabbit tidies up?

Options: `(bean)` (right); `()`; `(pod, bean, pod, bean, stalk)`.

*A small brown rabbit hops in. A pile lands on the ground in front of it: pod, bean, pod, bean, stalk. One bean goes in the basket. The rabbit tidies up the rest, and hops off. The basket stays.*

- `(bean)`: **Hopper:** It's still *there!*
- `()`: **Grace:** It would be empty, if the rabbit had tidied the basket. But the basket was there before the rabbit came.
- `(pod, bean, pod, bean, stalk)`: **Grace:** That's the whole pile. Only one thing went in the basket: the second one.

*Whichever they chose:*

> **Grace:** The basket was made before the rabbit came, so it isn't the rabbit's to tidy. What we put in it is ours.

*Found: Insert.*

*The basket is empty again.*

> **Hopper:** I ate it. Now I want the *whole pile!*

## Beat 4: not the whole pile (Will it run?)

*Hopper writes:*

```cufet
Define basket as a series of text.
Pull a rabbit.
    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").
    The basket becomes pile.
Done.
State basket.
```

Options: Runs; Refused (right).

- Runs: **Grace:** It looks like it should. But whose pile is it?
- Refused: **Hopper:** Why *not?*

*Whichever they chose:*

> **Grace:** That doesn't put anything in the basket. It says the pile *is* the basket now. And the pile's about to be tidied away.
>
> **Hopper:** So I have to put things in one at a *time?*
>
> **Grace:** One at a time. And just the beans, please.

## Beat 5: just the beans (Make)

*Hopper writes:*

```cufet
Pull a rabbit.
    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").
Done.
```

> **Grace:** Go through the pile for us, friend. Put the beans in a basket, and leave the rest for the rabbit.
>
> **Hopper:** And then say what's *in* there!

*Task: "Make a basket the rabbit won't tidy away. Go through the pile, and put every `"bean"` in the basket. When the rabbit has gone, say what's in the basket." Make it say:*

```output
(bean, bean)
```

*Done when it says two beans and nothing else from the pile, the pile is made by the rabbit with everything still in it, the program goes through the pile, and what is said comes after the rabbit's `Done.` and isn't typed there.*

### The hint ladder

1. > **Grace:** The basket has to be there before the rabbit comes: `Define basket as a series of text.`, above `Pull a rabbit.`
2. > **Hopper:** Go through it with `For each thing in pile, repeat:`! And `If thing is "bean", insert thing into basket.` **Grace:** That goes before the rabbit's `Done.`, and saying what's in the basket goes after it.
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define basket as a series of text.`
   > `Pull a rabbit.`
   > `    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").`
   > `    For each thing in pile, repeat:`
   > `        If thing is "bean", insert thing into basket.`
   > `    Done.`
   > `Done.`
   > `State basket.`

### Reactions

The programs are in `playground/test/tutorial.test.mjs`, under the same names.

| When | The rabbits say |
| --- | --- |
| Looking for the pile when it has gone | **Grace:** The pile's gone by then: that line comes after the rabbit's `Done.` Go through the pile before it. |
| Looking for the pile before it is made | **Grace:** There's no pile yet, at that line. Go through it after the program has made it, and before the rabbit's `Done.` |
| A basket the rabbit tidied | **Grace:** The basket was made after the rabbit came, so it went with the pile. Make it before `Pull a rabbit.` |
| Something else that has gone | **Grace:** That was made inside a block, and it's gone at the block's `Done.` What you want to keep has to be made before it. |
| The basket becomes another basket | **Grace:** The rabbit was here when that was made, so it's about to be tidied away too. `Insert` each bean straight into the basket you had before it came. |
| The basket becomes the pile | **Grace:** That says the pile is the basket now, and the pile's about to be tidied away. Go through it, and `Insert` the beans one at a time. |
| The pile in the basket | **Hopper:** The whole pile won't *fit!* Go through it, and put the beans in one at a time. |
| A basket that says nothing about what goes in it | **Grace:** There's nothing in it yet, so say what will be: `a series of text`. |
| A series with nothing | **Grace:** A series with nothing in it says what it will hold: `a series of text`. |
| The basket put in the bean | **Hopper:** You're putting the basket in the *bean!* **Grace:** The other way around: `insert thing into basket`. |
| A basket for one thing | **Grace:** A basket has to hold more than one thing, so make it a series: `Define basket as a series of text.` |
| A second basket | **Grace:** You already have one of those. `Define` makes a new one. To put something in the one you have, use `Insert`. |
| A basket for something else | **Grace:** Everything in the pile is a text, so the basket has to hold text: `a series of text`. |
| A bean without quote marks | **Grace:** A bean in the pile is a text, so it needs its quote marks: `"bean"`. |
| Asking about the whole pile | **Grace:** That asks if the whole pile is a bean. Ask about one thing at a time, with the name your `For each` gives it. |
| A loop that never says repeat | **Hopper:** The `For each` line ends with `, repeat:`! |
| One Done too few | **Grace:** One block never ends. The rabbit's needs a `Done.`, and so does each line that ends with `:`. |
| Put in, and not where | **Grace:** Insert it where? Say so: `insert thing into basket`. |
| In, and not into | **Hopper:** It's `into`! `insert thing into basket`. |
| Another word for Insert | **Grace:** The word for putting something in a series is `Insert`: `insert thing into basket`. |
| Another way to pull a rabbit | **Hopper:** It's `Pull a rabbit.`, with a period! That's how you *get* one. |
| Nothing in the basket | **Grace:** There's nothing in the basket. The beans in the pile are called `"bean"`, spelled just like that. Does anything put them in? |
| Nothing said | **Hopper:** What's in the *basket?* It never said! |
| Beans said, and never kept | **Grace:** Those are the beans, but the rabbit still gets them. Make a basket before it comes, and `Insert` each bean into the basket. |
| Said by the rabbit | **Grace:** That's right, but the rabbit's still here when it says so. Will the basket be there when it's gone? Say it after the last `Done.` |
| The answer, and no pile | **Hopper:** You just *said* beans! We didn't *pick* any! **Grace:** Start with `Pull a rabbit.` and the pile, the way they were, and go through the pile. |
| No rabbit | **Grace:** Now there's nobody to tidy up! Make the pile after `Pull a rabbit.`, and it'll be gone at the `Done.` |
| A pile the rabbit leaves | **Grace:** The pile was there before the rabbit came, so the rabbit won't tidy it! Make it after `Pull a rabbit.` |
| A different pile | **Grace:** That isn't what we picked. Leave the pile the way it was, pods and all, and let the program find the beans. |
| Beans typed out | **Hopper:** You just *said* beans! I want the ones from the *pile!* |
| Beans picked by hand | **Grace:** That's both of them, but you had to look for them yourself. Go through the pile with `For each`, and let the program look. |
| A word put in, and not the thing | **Hopper:** That's not one of the beans we *picked!* **Grace:** It's a word you typed. When the thing is a bean, put in the thing itself: `insert thing into basket`. |
| Said once for every bean | **Grace:** It says what's in the basket each time something goes in. Say it once, after the last `Done.` |
| The whole pile kept | **Grace:** That's everything, stalk and all. Ask about each one before it goes in: is it a `"bean"`? |
| The stalk kept | **Hopper:** There's a *stalk* in my beans! **Grace:** It isn't a pod, so it got in. Ask if it *is* a bean. |
| One bean | **Hopper:** That's *one* bean! There's two of us! |
| Pods and not beans | **Hopper:** Those are all the things that *aren't* beans! |
| More than beans | **Grace:** There's more than beans in there. Ask about each one before it goes in: is it a `"bean"`? |
| How many, and not the beans | **Hopper:** That's how *many!* I can't eat a *two!* **Grace:** Keep the beans themselves: `insert thing into basket`. |

*Done:*

> **Hopper:** Two beans! That's one *each!*

*A small brown rabbit hops in. A pile lands on the ground in front of it: pod, bean, pod, bean, stalk. The two beans go in the basket. The rabbit tidies up the rest, and hops off. The basket stays.*

*Hopper and Grace hop to the basket, eat a bean each, and hop home.*

*Grace picks up the basket.*

> **Grace:** I've got the basket. Nobody would know we'd been here.
>
> **Hopper:** That rabbit never said a *word.* Where does it *go?*
>
> **Grace:** Back to wherever you pull them from.
>
> **Hopper:** ...Do you think they have *beans* there?

*Hopper goes off.*

*Grace goes off.*

*The map opens.*

---

## For the Field Guide

Numbered after Files (Rabbits is three places from Void, by way of Objects and Modules).

**Rabbit** (instruction): `Pull a rabbit.` starts a block that tidies up after itself. What is made in the block is gone at its `Done.` What was made before it stays, and so does anything put in it.

**Insert** (instruction): Puts something at the end of a series. A series with nothing in it yet has to say what it will hold, as in `a series of text`.
