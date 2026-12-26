# Garden: Maps (draft)

A place in the garden, between the vegetable beds, reached from Records on the map (and one day from Unions). Built 2026-12-25 at `?at=maps`.

Records ends by asking for it: "What if we wrote down what's in *every* row?" Nothing here needs a record, though, or anything Records' story said: a player may come here without it. It leans on lesson 7's series and `For each`, and on lesson 9's `void` and `but void is`, which gets a real job here: a map can't promise that a key is there.

The rabbits need it: Hopper looks everywhere for the beans, so Grace writes down where everything is. Then he wants his supper, and what the program prints is where he goes for it.

★ The places are text ("by the wall"), not row numbers, so that what to say for something missing is a word anybody would use: "nowhere". A missing row number would have to be some number, and that is what went wrong in the first version of Text.

★ Grace's own lines stay as they are, so the peas are moved by the program and not by editing the map. She asks for that, and the task says it too.

## Opening

*Between the vegetable beds, at dusk.*

> **Hopper:** I can't find the beans! I looked in *every* row. I looked behind the shed.
>
> **Grace:** They're by the wall.
>
> **Hopper:** They were by the wall the *whole time*?
>
> **Grace:** I'll write down where everything is. Then you can just look it up.

## Beat 1: looking something up (Predict)

*Grace writes:*

```cufet
Define garden as a map with (
    "clover" : "in row three",
    "peas" : "behind the shed",
    "beans" : "by the wall").
State the entry for "beans" in garden.
```

> **Grace:** What do you think it says, friend?

Options: `by the wall` (right), `beans`, `in row three`.

- `by the wall`: **Hopper:** By the wall! And it only took a second!
- `beans`: **Grace:** `"beans"` is what we're looking for. The map gives back what's written beside it.
- `in row three`: **Grace:** That's the clover. It doesn't matter who comes first: the map looks for `"beans"`.

*Whichever they chose:*

> **Grace:** A **map** keeps things in pairs. The first of each pair is the **key**, and what comes after the colon is its **entry**.
>
> **Grace:** `the entry for "beans" in garden` finds the key, and gives you its entry.

*Found: Map.*

## Beat 2: something that isn't there (Predict)

> **Hopper:** Ooo! Now ask it where the *cake* is!

*Hopper changes the last line:*

```cufet
State the entry for "cake" in garden.
```

> **Hopper:** What will it say?

Options: `void` (right), `nowhere`, `cake`.

- `void`: **Hopper:** Nothing? You didn't write down the *cake*?
- `nowhere`: **Grace:** That's how you or I would say it. Cufet's word for nothing is `void`.
- `cake`: **Grace:** The map gives back what's written beside the key, and nobody wrote down any cake.

*Whichever they chose:*

> **Grace:** A map can't promise you an entry. The key may be there, or it may not, so what you get is voidable.
>
> **Grace:** And you already know what to do with that, friend: `but void is` works here too.

## Beat 3: telling it something new (Will it run?)

> **Hopper:** What if I just *tell* it?

*Hopper adds a line above the last one:*

```cufet
In garden, the entry for "cake" becomes "right here".
```

> **Hopper:** There's no cake in the map yet. Is that allowed?

*It runs, and says `right here`.*

- Runs: **Hopper:** It says there's cake! *Right here!*
- Refused: **Hopper:** It worked! It says there's cake! *Right here!*

*Whichever they chose:*

> **Grace:** `In garden` says which map, and `becomes` gives the key a new entry. If the key isn't there yet, it's added.
>
> **Hopper:** ...There's no cake here.
>
> **Grace:** Saying it doesn't make it grow, Hopper.

*Found: Entry.*

## Beat 4: a whole supper (Predict)

> **Hopper:** Fine. Beans, then. And clover!

*Grace writes, under the map:*

```cufet
Define supper as a series with ("beans", "clover").
For each snack in supper, repeat:
    State the entry for snack in garden.
Done.
```

> **Grace:** I've taken the cake out. What will this say?

Options: `by the wall`, then `in row three` (right); `in row three`, then `by the wall`; `void`, then `void`.

- right: **Hopper:** That's supper! Both of it!
- the other way round: **Grace:** The clover is first in the map, but we went through `supper`, and that starts with the beans.
- `void`, `void`: **Grace:** There are no quote marks around `snack`, so it's a variable. First it's `"beans"`, and then it's `"clover"`.

*Whichever they chose:*

> **Grace:** The key can be a variable. So one line can look up a whole supper, however long it is.

## Beat 5: a new supper (Make)

*Grace leaves the map, and changes the supper:*

```cufet
Define supper as a series with ("peas", "cake", "clover").
```

> **Hopper:** Peas first tonight! Then cake. Then clover.
>
> **Grace:** There *is* no cake, Hopper. And the farmer's moved the peas. They're by the gate now.
>
> **Hopper:** Ask about the cake anyway!
>
> **Grace:** Leave my lines as they are, friend, and write what's new underneath.

*Task: "Under Grace's lines, move the peas: their entry in `garden` becomes "by the gate". Then go through `supper`, and say where each thing is, or "nowhere" if the map doesn't have it." Done when it says this, judged on the words only, Grace's three pairs and her `supper` are as they were, a line changes `garden`, and a loop asks the map without the places or the cake written in it:*

```output
by the gate
nowhere
in row three
```

### The hint ladder

1. > **Grace:** Two parts: a line that moves the peas, and then a loop that goes through `supper`.
2. > **Hopper:** The peas are just like my cake: `In garden, the entry for "peas" becomes`! And in the loop, `but void is "nowhere"` goes on the end.
3. > **Grace:** Here it is. Type it yourself, under my lines:
   >
   > `In garden, the entry for "peas" becomes "by the gate".`
   > `For each snack in supper, repeat:`
   > `    State the entry for snack in garden but void is "nowhere".`
   > `Done.`

### Reactions

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `State "{snack}: {the entry for snack in garden but void is "nowhere"}".` | Right, and is done | **Grace:** You said what each one is, too. Now nobody can mix them up. |
| `The entry for "peas" becomes "by the gate".`, `The peas becomes …`, `garden["peas"] = …`, `The entry for "peas" in garden = …`, `Change …` or `Insert …` | `Line 6, column 11: expected 'becomes', but found the word 'for'.` | **Grace:** To change what a map says, name the map first: `In garden, the entry for "peas" becomes`, and then where they are now. |
| `In garden the entry for "peas" becomes …`, no comma | `Line 6, column 15: expected ',', but found the name 'entry'.` | **Grace:** A comma goes after `In garden`. |
| `In garden, the entry for "peas" is "by the gate".`, or `=` | `Line 6, column 49: expected 'becomes', but found the mark '.'.` | **Grace:** A new entry uses `becomes`, the same as a variable does. |
| `In garden, "peas" becomes …` | `Line 6, column 12: expected 'entry', but found the text "peas".` | **Grace:** Say it in full: `the entry for "peas"`. |
| `the entry for peas` | `'peas' isn't defined.` and more | **Hopper:** The keys are text! Quote marks: `"peas"`. |
| `becomes by the gate` | `Line 6, column 41: expected a value, but found the word 'by'.` | **Hopper:** `"by the gate"` is text. Quote marks! |
| `garden's snack`, `the snack of garden`, `the entry of snack`, `garden[snack]`, `garden.get(snack)` and the like | `possessive access ('s) requires an object, but got a map from text to text.` and more | **Hopper:** It's `the entry for snack in garden`! The key first, and then the map. |
| `the entry for snack but void is "nowhere"`, and no map | `Line 8, column 52: expected 'in', but found the mark '.'.` | **Grace:** And which map is it in? `the entry for snack in garden`. |
| `The entry for snack in garden but void is "nowhere".`, with no `State` | `Line 8, column 15: expected 'becomes', but found the word 'for'.` | **Hopper:** You asked, but nobody's saying it! `State` goes in front. |
| `State the entry for snack in garden. but void is "nowhere".` | `Line 8, column 42: expected an instruction (like 'State …' or 'Define …'), but found the word 'but'.` | **Grace:** The period ends the line, so `but void is` was left outside. Move the period to the very end. |
| A function that reads `garden` | `'garden' is a top-level value, but function and method bodies can't see top-level data.` and more | **Grace:** A function only knows what you hand it, and nobody handed it the garden. You don't need one here: a loop will do. |
| `For each snack in garden, repeat:` | `this map uses text keys.` and more | **Grace:** That goes through the whole garden. Go through `supper`, and look each thing up. |
| `the entry for supper in garden` | `this map uses text keys.` and more | **Grace:** `supper` is the whole list, and a key is only one thing. Go through it with `For each`, and look up one at a time. |
| `"{the entry for snack in garden}"`, with no `but void is` | `'the entry for snack in garden' might be void, and void has no text to convert to.` | **Grace:** It might not be in the map at all, so the hole has to say what to use then. `but void is "nowhere"` goes inside it, on the end. |
| `but void "nowhere"` | `Line 8, column 50: expected 'is', but found the text "nowhere".` | **Grace:** It's `but void is`, with "is". |
| `or "nowhere"`, `otherwise "nowhere"` | `'or' needs both sides to be the same kind of thing.` and more | **Grace:** For when there's nothing, it's `but void is`, and then what to say instead. |
| `but void is nowhere` | `'nowhere' isn't defined.` and more | **Hopper:** `"nowhere"` is a word to say. Quote marks! |
| Runs Grace's lines as they are | Runs, and says nothing | **Hopper:** That's only what Grace wrote! Move the peas first, underneath. |
| Only the line that moves the peas | Runs, and says nothing | **Grace:** The peas have moved. Now go through `supper`, and say where each thing is. |
| The loop, with no `State` in it | Runs, and says nothing | **Hopper:** You looked them all up, but nobody said where they are! `State` it. |
| Changes `"behind the shed"` in the map itself | Says the right places, but isn't done | **Grace:** You changed my lines! Put them back, and move the peas underneath, on a line of their own. That's how you change a map once it's made. |
| `State garden.` | Says `map {clover: in row three, peas: by the gate, beans: by the wall}` | **Hopper:** That's the whole garden! I only want my supper. |
| `State snack.` in the loop | Says `peas`, `cake`, `clover` | **Hopper:** That's my supper! But *where* is it? Look each one up in `garden`. |
| `the entry for "snack"` | Says `nowhere`, `nowhere`, `nowhere` | **Grace:** With quote marks, it looks for something called "snack", every time. Take them off, so it's the variable. |
| No `but void is` | Says `by the gate`, `void`, `in row three` | **Grace:** The peas and the clover are right. But `void` isn't much of a place. Put `but void is` on the end, and then what to say instead. |
| `State the entry for "peas" in garden.`, and no loop | Says `by the gate` | **Hopper:** That's the peas! Now the rest. Go through `supper`, and look up whichever snack's turn it is. |
| Quote marks round the whole lookup | Says the words of it, three times | **Hopper:** It only said the words! Take off the quote marks round all that. Only `"nowhere"` needs them. |
| The right answer, under a loop that was nearly right | Says six places, and the last three are right | **Grace:** That went through supper twice, and the second time was right. Take the first loop out. |
| `the entry for "cake"` in the loop | Says `nowhere`, `nowhere`, `nowhere` | **Hopper:** That's the same one three times! Look up `snack`, and it's a new one each time round. |
| `the entry for "Peas"` | Says `behind the shed`, `nowhere`, `in row three` | **Grace:** To a map, `"Peas"` and `"peas"` are two different keys. Mine has a small p. |
| `Define peas as "by the gate".` | Says `behind the shed`, `nowhere`, `in row three` | **Grace:** That made a new variable, and the map never heard about it. Change its entry: `In garden, the entry for "peas" becomes`. |
| `In garden, the entry for "pea" becomes …` | Says `behind the shed`, `nowhere`, `in row three` | **Grace:** That gave the map something new, and its peas are still where they were. My word for them is `"peas"`. |
| Moves the peas after the loop | Says `behind the shed`, `nowhere`, `in row three` | **Grace:** The peas moved after you looked. Put that line above the loop. |
| The loop, and nothing that moves the peas | Says `behind the shed`, `nowhere`, `in row three` | **Hopper:** That's where the peas *were*! The farmer moved them. Tell `garden` first. |
| `Remove "peas" from garden.` | Says `nowhere`, `nowhere`, `in row three` | **Grace:** Now the map has no peas at all, and they're only by the gate. Give them a new entry, with `becomes`. |
| Changes `supper`, or goes through a list of their own | Says the right places, but isn't done | **Hopper:** That's somebody else's supper! Go through `supper`, just the way Grace wrote it. |
| A second map written out | Says the right places, but isn't done | **Grace:** Right places! But when one thing moves, you don't need a whole new map. Change the one entry in `garden`, with `becomes`. |
| The places typed out | Says the right places, but isn't done | **Grace:** Right places! But you looked them up yourself. Let the map do it: `the entry for snack in garden`. |
| Three lookups, and no loop | Says the right places, but isn't done | **Grace:** Right places! But tomorrow's supper will be something else. Go through `supper` with `For each`, and it won't matter what's in it. |
| `If snack is "cake", state "nowhere".` | Says the right places, but isn't done | **Grace:** You knew there was no cake. Let the map find that out: `but void is "nowhere"`. |
| `If … is void, state "nowhere".`, and then the lookup, with no `Otherwise` | Says `nowhere`, and then `void` | **Grace:** The cake is said twice, as `nowhere` and as `void`. Say one thing or the other: `but void is` does both jobs in one line. |
| `State "They are {…}".`, or something else said too | Says the right places and more, and isn't done | **Hopper:** That's them! But there's more there than I asked for. Just the places! |

*Done:*

> **Hopper:** By the gate, nowhere, row three. ...Which one was nowhere?
>
> **Grace:** The cake.
>
> **Hopper:** I'll look anyway.

*Hopper hops off for his supper.*

> **Grace:** There's a whole garden in that map, friend, and you asked it for just what we wanted.

*Then he's back.*

> **Hopper:** No cake. The peas were *very* good, though.
>
> **Grace:** *Were?*
>
> **Hopper:** ...We might need to change the map again.

*The map opens.*

---

## For the Field Guide

Numbered after Text and before Methods (both are two places from Void, and Maps comes first by name).

**Map** (value): Things kept in pairs: a **key**, and what is kept under it. `a map with (…)` makes one, and `the entry for … in` looks a key up.

**Entry** (value): What a map keeps under a key. It is voidable, because the key may not be there. `becomes` gives a key a new entry, or adds the key.
