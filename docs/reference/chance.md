# chance

## Purpose

The `chance` book: random numbers, a random item, a shuffled series, a random fact, and seeding for a run that repeats.

## Syntax

```
Pull a book on chance.
    a random number from <low> to <high>
    a random item from <series>
    randomly shuffled <series>
    a random guess
    Seed the chance with <number>.
Done.
```

## Semantics

**Needs `Pull a book on chance.`** in scope; outside it, each form is refused. None of its words is reserved.

**`a random number from <low> to <high>`** is a whole number, both ends included. `<low>` and `<high>` may be arithmetic (`from 1 to n + 5`), not a comparison. `<low>` greater than `<high>` raises an exception.

**`a random item from <series>`** is a `voidable` item, `void` when the series is empty.

**`randomly shuffled <series>`** is a new series in a random order; the original is unchanged.

**`a random guess`** is a random `fact`.

**`Seed the chance with <number>.`** makes the sequence repeat from run to run, within one backend. The interpreter and a compiled program use different generators, so a seeded program does not give the same sequence on both. Without a seed, each run differs.

## Examples

```cufet
Pull a book on chance.
    Seed the chance with 42.
    Define roll as a random number from 1 to 6.
    State roll is 1 or more and roll is 6 or less.
    State the number of randomly shuffled range 1 to 5.
    State a random item from a series of text with ("only") but void is "-".
Done.
```
```output
true
5
only
```

Refused: chance without its pull.

```cufet-refused
State a random number from 1 to 6.
```

## See also

[Pull](pull.md) · [series](series.md)
