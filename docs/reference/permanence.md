# Permanence

## Purpose

`permanently` fixes a variable, or a field, and everything it holds. A permanent variable at the top level is the one kind of top-level data a function may read.

## Syntax

```
Define <name> as <value> permanently.
Define object <type> with (the <type> <field> permanently, …).
```

## Semantics

**Fixed.** A permanent variable cannot be given a new value: `becomes`, `Increment` and `Decrement` on it are refused.

**Frozen.** What it holds cannot change either. Every write rooted at it is refused, at any depth: `Insert`, `Remove`, setting an item, an entry, a field or a matrix cell.

**Copied when it moves.** A permanent value given to another variable, an argument, a `Return`, an `Insert` or a loop's variable, or cast a method on, is a deep copy, which may change. A read that only looks copies nothing: an item, an entry or a field that holds no container, `the number of`, `has`, `is a`, `State`, and a loop over items that hold no container. A `Define … permanently` takes its own copy of a value another variable holds.

**A method that changes `one`** cannot be cast on a permanent value or a permanent field: it would change only the copy. A method changes `one` when its body writes into what `one` holds, through `one` or a variable that shares it; hands `one`, or anything of it holding a container, to a call; or casts a method of its own type on `one` that does. A method that only hands `one`'s contents to a helper is refused even when the helper only reads them, and the refusal says the method "may change" it: refused because nothing has needed more yet, not on principle, and it may be lifted. A getter that changes `one` cannot be read from one either.

**A permanent field** is set when the object is made, and neither it nor what it holds changes after, even inside the object's own methods, through a setter, or through an embedding. What it holds, handed on, is a copy.

**Seen by every body.** A function, a method, a getter, a setter, an unmaker, an operator overload and a pipe stage see the program's `permanently` constants, and no other top-level value. A constant made at the top level of a `Pull` block is the program's too, and is read after its `Done.`. A `permanently` inside a function body is that body's alone, and two kinds belong to their block: one whose value is something the block holds, and one made `a shadow`.

**Known before its line.** A body may be called before the line that gives a constant its value; reading it then stops the program.

**A choice of value** for a constant is written with `when … otherwise`.

**Exempt and refused.** A channel is exempt: a permanent channel is sent through and read as any other. A stash cannot be permanent; this is refused because nothing has needed it yet, and may be lifted. An axiom binding is permanent whether it says so or not.

## Examples

A constant, read in a function:

```cufet
Define max-retries as 3 permanently.
Define fee as 0 when max-retries is 0, otherwise 25 permanently.

Bind number to budget, max-retries * fee.
State cast budget.
```
```output
75
```

A copy that may change:

```cufet
Define suits as a series of text with ("clubs", "hearts") permanently.
Define mine as suits.
Insert "spades" into mine.
State suits.
State mine.
```
```output
(clubs, hearts)
(clubs, hearts, spades)
```

Refused: a change to what it holds.

```cufet-refused
Define suits as a series of text with ("clubs", "hearts") permanently.
Insert "spades" into suits.
```

Refused: a method that changes `one`, cast on a permanent object.

```cufet-refused
Define object tally with (the series of number items):
    Bind void to add, given (the number n):
        Insert n into one's items.
    Done.
Done.
Define t as a new tally { the items a series of number } permanently.
Cast t's add on (3).
```

## See also

[`Define`](define.md) · [Define object](define-object.md) · [Methods](methods.md) · [`becomes`](becomes.md) · [Regions](regions.md) · [channel](channel.md) · [stash](stash.md)
