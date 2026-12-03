# Text operations

## Purpose

Joining, measuring, searching, cutting, replacing, splitting, changing case and trimming text, and asking what kind of characters it holds.

## Syntax

```
<text> joined to <text>
the length of <text>
<text> contains <text>
<text> starts with <text>
<text> ends with <text>
the position of <text> in <text>
the characters from <n> to <m> of <text>
the characters from <n> to the end of <text>
the first <n> characters of <text>
the last <n> characters of <text>
replace <text> with <text> in <text>
<text> split by <text>
<text> in uppercase
<text> in lowercase
<text> trimmed
<text> is alphabetic
<text> is numeric
<text> is whitespace
the code point of <text>
```

## Semantics

**Characters** are Unicode code points, on both backends, and every length and position counts them, from 1.

**`joined to`** puts two texts together; both sides must be text. It binds looser than `converted to`.

**`contains`**, **`starts with`**, **`ends with`** give a fact. **`the position of`** gives where the first match starts, as a `voidable number`, `void` when it is not there.

**Cutting** includes both ends. Past the end is cut short: `the characters from 2 to 99 of "hi"` is `"i"`. A range that runs backwards, or `the first 0 characters`, is `""`. A position of 0 or less is refused when written out, and stops the program where it runs otherwise.

**`replace … with … in …`** replaces every occurrence. Replacing with `""` deletes; replacing `""` is refused.

**`split by`** gives a `series of text`. Nothing is collapsed: `"a,,b" split by ","` is `"a", "", "b"`, and a text without the separator is one item. `split by ""` is refused.

**Case** uses the same Unicode rules on both backends, with no locale, and one character always becomes one: `ß` stays `ß`. **`trimmed`** strips spaces, tabs and newlines from both ends. These trail the text and chain: `raw trimmed in uppercase`.

**The character classes** are true when every character is in the class; empty text is in none. Alphabetic is a letter in any script; numeric is a decimal digit in any script, so `"1.5"` and `"-3"` are not numeric. Each also has `is not`.

**`the code point of`** a one-character text is its number; any other text stops the program where it runs.

`alphabetic`, `numeric`, `whitespace`, `position`, `uppercase`, `lowercase` and `trimmed` are reserved words.

## Examples

```cufet
Define s as "  Hello, World  " trimmed.
State s.
State the length of s.
State s contains "World".
State the position of "o" in s but void is 0.
State the characters from 1 to 5 of s.
State the last 5 characters of s.
State replace "l" with "L" in s.
State s in uppercase.
State "a,,b" split by ",".
State "2026" is numeric.
State the code point of "A".
```
```output
Hello, World
12
true
5
Hello
World
HeLLo, WorLd
HELLO, WORLD
(a, , b)
true
65
```

Refused: joining a number.

```cufet-refused
State "count: " joined to 3.
```

## See also

[text](text.md) · [Holes in text](holes-in-text.md) · [`converted to`](converted-to.md) · [chase](chase.md) · [regex](regex.md)
