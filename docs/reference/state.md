# State

## Purpose

`State` prints a value on standard output, followed by the end of a line.

## Syntax

```
State <value>.
Write <text> to the output.
```

## Semantics

**`<value>`** is any expression. It is printed as follows:

| Value | Prints as |
|---|---|
| a number | its shortest form: `1.50` as `1.5`, `7 / 2` as `3.5` |
| a text | its characters, without quotes |
| a fact | `true` or `false` |
| bits | in the base and width it was written in: `0x0F` |
| a series, a set, a chase | its items in brackets: `(1, 2, 3)`, `(a, b)` |
| a map | `map {a: 1, b: 2}` |
| a record | `record(hatchback, make: Honda)`, positional fields first |
| an object | its type and fields: `vec2(x: 4, y: 6)` |
| a matrix | `matrix((1, 2), (3, 4))` |
| `void` | `void` |
| a function, an axiom, an address | `<function>`, `<axiom>`, `<address>` |
| a channel | `<channel>` |
| the input, the output | `<readable stream of text>`, `<writable stream of text>` |

**The end of the line** is the platform's: a line feed, or CRLF on Windows.

**`Write <text> to the output.`** prints text without ending the line, and is flushed at once, so a prompt shows before the program waits for an answer. A newline written inside a text is a line feed on every platform. Only text may be written.

`output` is standard output, and is defined everywhere: `Define output as …` is refused. Inside a pipe stage, `Output <value>.` sends a value to the next stage instead (see `Run` and pipes).

## Examples

Values of several types:

```cufet
State 1.50.
State "hello".
State 2 > 1.
State a series of number with (1, 2, 3).
State a map with ("a" : 1, "b" : 2).
State a record with ("hatchback", the make "Honda").
State void.
```
```output
1.5
hello
true
(1, 2, 3)
map {a: 1, b: 2}
record(hatchback, make: Honda)
void
```

Part of a line, then the rest:

```cufet
Write "Loading" to the output.
Write "..." to the output.
State " done".
```
```output
Loading... done
```

Refused: a variable named `output`.

```cufet-refused
Define output as 5.
```

## See also

[Input](input.md) · [Holes in text](holes-in-text.md) · [`converted to`](converted-to.md) · [`Run` and pipes](run-and-pipes.md)
