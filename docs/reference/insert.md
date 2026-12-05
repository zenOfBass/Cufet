# Insert

## Purpose

`Insert` puts a value into a series, a set or a chase: at the end, at the start, or after a given item.

## Syntax

```
Insert <value> into <series>.
Insert <value> into the start of <series>.
Insert <value> after item <n> of <series>.
Insert <value> after the <ordinal> of <series>.
```

## Semantics

**`<series>`** is any expression that gives a series, a catalogue, a set or a chase: a variable, `one's items`, `the cards of hand`.

**`<value>`** must fit what it holds: inserting a text into a series of numbers is refused. A record is checked against the series' record shape.

**Where it goes.** Without a position, at the end. `the start of` puts it first, and `after item <n> of` after that item. `<n>` is any number expression; one past the end stops the program.

**A set** holds each value once, so inserting one it holds changes nothing. A set has no positions, so `Insert … after` and `into the start of` are refused on one.

**A chase** takes a text and appends each of its characters, or a number, which is a character's code point.

**What is inserted** is stored by its own type: a record or an object is copied, and a series or a map is shared.

**A computed series**, such as `(items sorted)`, is a copy nothing holds, and inserting into it is lost without a word. Name it first.

**Refused:** inserting into a permanent value, and inserting a value from a shorter-lived region into a series that outlives it. Inserting into a collection inside a `For each` over it stops the program when it runs.

## Examples

```cufet
Define scores as a series of number with (90, 85).
Insert 100 into scores.
Insert 70 into the start of scores.
Insert 88 after item 2 of scores.
State scores.
```
```output
(70, 90, 88, 85, 100)
```

A set, and a chase:

```cufet
Pull a book on collections.
    Define seen as a set of text.
    Insert "adam" into seen.
    Insert "adam" into seen.
    State the number of seen.

    Define out as a chase.
    Insert "Hi" into out.
    Insert 33 into out.
    State out converted to text.
Done.
```
```output
1
Hi!
```

Refused: a value of the wrong type.

```cufet-refused
Define scores as a series of number.
Insert "ten" into scores.
```

## See also

[`Remove`](remove.md) · [`becomes`](becomes.md) (setting an item) · [series](series.md) · [set](set.md) · [chase](chase.md) · [Regions](regions.md) · [Permanence](permanence.md)
