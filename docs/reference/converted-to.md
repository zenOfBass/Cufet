# converted to

## Purpose

`converted to` turns a value into another type, where Cufet would never do it on its own.

## Syntax

```
<value> converted to text
<text> converted to number
<bits> converted to number
<number> converted to hex
<number> converted to binary
<number> converted to octal
<chase> converted to text
<source> converted to text
```

## Semantics

**To text**: a number, a fact, bits, a chase, or a series of any of those but a chase, or of texts. A number gives its shortest form, bits their base and digits, a series what `State` prints, `(1, 2, 3)`, and a chase its characters as one text. A record, an object, a map, a set or a matrix does not convert, though `State` prints one: convert one of its parts, `plan's row converted to text`. A failure doesn't either, since its message is a text already, and a union has to be narrowed first.

**Text to number** gives a `voidable number`. A `voidable text` converts too, and `void` gives `void`, so one `but void is` answers for both. After trimming spaces, the text must look like a Cufet number: digits, an optional leading `-`, an optional fraction and an optional exponent (`"1.24E-16"`). Anything else, or a number too large, is `void`. Too many places rounds, as the same literal would.

**Bits to number** is a plain `number`, and cannot fail.

**Number to bits**, `converted to hex` (or `binary`, `octal`), gives bits in that base. A number that is negative, not whole, or 2⁶⁴ or more raises an exception. To change a pattern's base, go through a number.

**C source** converts to its text (see axiom).

**Binding**: it binds tighter than `joined to`, and to the result of a named access: `the value of person converted to text` converts the value.

`hex`, `binary` and `octal` are not reserved words.

## Examples

```cufet
State "Score: " joined to 95 converted to text.
State a series of number with (1, 2) converted to text.
State ("42" converted to number but void is 0) + 1.
State "abc" converted to number but void is -1.
State 255 converted to hex.
State 0xFF converted to number.
State 0b1010 converted to number converted to octal.
```
```output
Score: 95
(1, 2)
43
-1
0xFF
255
0o12
```

## See also

[text](text.md) · [number](number.md) · [bits](bits.md) · [Holes in text](holes-in-text.md) · [chase](chase.md)
