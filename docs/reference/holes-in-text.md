# Holes in text

## Purpose

A hole, `{…}` inside a quoted text, holds an expression whose value is converted to text and put there.

## Syntax

```
"… {<expression>} …"
\{   \}
```

## Semantics

**Any expression** may be in a hole: `"{count * 2 + 1}"`, `"{item 2 of parts}"`, `"{the length of s}"`, a call.

**What converts** is what `converted to text` takes: text, a number, a fact, bits, a chase, or a series of any of those but a chase.

**What doesn't**: a record or an object, whose fields go in instead, `{plan's row}`; a map, a set or a matrix, which `State` prints on a line of its own; a value that might be void, or a union, until it is narrowed; a failure or an exception, whose message goes in instead, `{the failure's message}`; a map loop's pair, whose key and value do; and a function.

**Holes nest**: a text inside a hole may have holes of its own, `"outer {"inner {who}"}"`.

**A literal brace** is written `\{` or `\}`. An empty hole, `{}`, is refused.

**Anywhere a text goes**: a `Define`, an argument, a file path, a failure's message.

**Only quoted text** has holes. In `<<…>>`, braces are ordinary characters.

## Examples

```cufet
Define who as "world".
Define count as 3.
State "hello {who}, {count} times".
State "twice: {count * 2}".
State "nested: {"inner {who}"}".
State "a brace: \{ and \}".
State <<{"not": "a hole"}>>.
```
```output
hello world, 3 times
twice: 6
nested: inner world
a brace: { and }
{"not": "a hole"}
```

## See also

[text](text.md) · [`converted to`](converted-to.md) · [Text operations](text-operations.md) · [`State`](state.md)
