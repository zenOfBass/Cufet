# chase

## Purpose

A chase is a text you can change: characters built up in place, then turned into a `text` once at the end. It comes from the `collections` book.

## Syntax

```
a chase
Insert <text> into <chase>.
Insert <code point> into <chase>.
<chase> converted to text
```

## Semantics

**Needs `Pull a book on collections.`** in scope; outside it, `chase` is an ordinary word.

**A collection of characters.** It does what a series does: `Insert` (a text appends each of its characters), `Remove` (by position, or the first of one character), `item <n> of`, `Item <n> of … becomes`, `the number of`, `For each`, and `sorted` and `sorted in reverse` (by code point, giving a new chase). It grows no text operations: no `trimmed`, no holes.

**A character** is a one-character text, from `item <n> of` and in a `For each`. Setting a position, or removing a value, takes exactly one character; a longer text stops the program where it runs.

**A number inserted is a code point**: `Insert 72 into c.` appends `H`. This is the one place a number names a character, and it is how a character with no escape, such as ESC (27), is written. A code point outside 0 to U+10FFFF, a lone surrogate, or a fraction is refused when written out, and stops the program where it runs when computed. To append a number's digits, convert it first: `Insert 27 converted to text into c.`

**`converted to text`** gives a copy as a `text`; the chase lives on, unchanged.

**Printing** shows it as the collection it is, `(h, e, l, l, o)`. **Equality** compares content. **Shared** when stored, and dies with its region.

## Examples

```cufet
Pull a book on collections.
    Define out as a chase.
    Insert "wörld" into out.
    Item 1 of out becomes "W".
    Insert 33 into out.
    State item 2 of out.
    State the number of out.
    State out converted to text.
    State out.
Done.
```
```output
ö
6
Wörld!
(W, ö, r, l, d, !)
```

Refused: a chase without the book.

```cufet-refused
Define out as a chase.
```

## See also

[collections](collections.md) · [text](text.md) · [series](series.md) · [`Insert`](insert.md) · [`For each`](for-each.md)
