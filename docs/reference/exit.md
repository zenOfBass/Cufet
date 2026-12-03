# Exit

## Purpose

`Exit` ends the program, with a status the program that started it can read.

## Syntax

```
Exit.
Exit with <number>.
```

## Semantics

**`Exit.`** ends the program with status 0, and **`Exit with <number>.`** with the status named. Both backends leave with the same status.

**The status** is a whole number from 0 to 255. Anything else is refused when the program is checked if it is written out, and stops the program where it runs if it is computed.

**On the way out**, every open block's unmakers still run.

**Falling off the end** of the program is already status 0.

Interpreted, 1 and 2 are ambiguous: `cufet` itself leaves with 1 for a program it refuses and 2 for a command line it does not understand. A script that needs to tell them apart should use a status above 2.

## Examples

```cufet
State "checking".
Exit with 0.
State "never reached".
```
```output
checking
```

Refused: a status out of range.

```cufet-refused
Exit with 300.
```

## See also

[Signals](signals.md) · [`Try`](try.md) · [Define object](define-object.md) (unmakers)
