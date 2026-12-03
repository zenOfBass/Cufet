# Comments

## Purpose

Comments are text the program ignores: notes for a reader, and documentation an editor shows wherever the name it documents is used.

## Syntax

```
// to the end of the line
/* a block, which may span lines */
/// documentation for the declaration below
/** documentation, as a block */
```

## Semantics

**`//`** runs to the end of the line, and may end the file.

**`/* … */`** may span lines, and nests: an inner `/*` needs its own `*/`, so a block that already holds comments can be commented out whole. One that never closes is refused, naming the line the outermost one opened on.

**Inside other things**: a `/*` in a `//` comment opens nothing, `//` in a block comment is text, and comment marks inside a text are text: `State "http://example.com".` prints the whole address. `6/2` still divides.

**Documentation**, `///` and `/** … */`, belongs to the declaration below it, and its content is Markdown. An editor shows it at a function's declaration and every call, at every place a type's name is written, at a `Pull` of a documented book and every `<book>'s <member>`. `////` (four or more slashes) and `/**/` are ordinary comments.

**In a doc block**, a blank `///` line is a paragraph break, and in `/** … */` a leading `*` on a continuation line, with the space before it and one after, is removed.

**A name a book was pulled under** (`Pull greeting-kit as kit.`) shows no documentation.

## Examples

```cufet
// a whole line
Define x as 5.   // after a statement

/* a block
   /* nested inside it */
   still the block */
State x.
State "not // a comment".

/// Twice the number given.
Bind number to double, given (the number n), n * 2.
State cast double on (x).
```
```output
5
not // a comment
10
```

Refused: a block comment that never closes.

```cufet-refused
/* opened
State 1.
```

## See also

[text](text.md) · [Bind](bind.md) · [Pull](pull.md)
