# Input

## Purpose

What a program is given: standard input, the arguments it was started with, and environment variables.

## Syntax

```
read a line from the input
read all from the input
read all lines from the input
the arguments
the environment variable <name>
```

## Semantics

**`input`** is standard input, a `readable stream of text`, defined everywhere; it cannot be defined as a variable.

**`read a line from the input`** is a `voidable text`: the next line without its end, or `void` once the input has ended. **`read all from the input`** is all of what is left, as text, empty at the end. **`read all lines from the input`** is a `series of text`, empty at the end.

**What follows a read** is done to what was read: `read all lines from the input sorted`, and `read a line from the input converted to number but void is 0`, which reads a number in one line. That `0` stands in for a line that isn't a number and for no line at all; to tell the two apart, read the line first and convert it on the next.

**`the arguments`** is what the program was started with, as a `series of text`: run as `cufet greet.cufe alice bob`, or compiled as `./greet alice bob`, it holds `alice` and `bob`. The program's own name is not among them; no arguments is an empty series, never `void`. Cufet does not parse flags: `--name value` is two arguments. They cannot be changed, and `arguments` is reserved.

**`the environment variable <name>`** is that variable's value, a `voidable text`, `void` when it is not set. The name may be any text, and ends before a comparison: `the environment variable "HOME" is void` tests the variable. Cufet does not set environment variables.

**A file** opened as a stream is read with the same three forms (see Files and directories). **A pipe stage** reads values from the stage before it with `For each <name> from the input:` (see `Run` and pipes).

## Examples

```cufet
State the number of the arguments.
Define home as the environment variable "ZZ-SURELY-NOT-SET".
If home is void, state "not set".
```
```output
0
not set
```

Reading a number:

```cufet
Define wanted as read a line from the input converted to number but void is 0.
State wanted + 1.
```

Echoing every line of input:

```cufet
Repeat:
    Define line as read a line from the input.
    If line is void, stop.
    State line.
Until false.
```

Refused: a variable named `input`.

```cufet-refused
Define input as 3.
```

## See also

[`State`](state.md) · [Files and directories](files-and-directories.md) · [`Run` and pipes](run-and-pipes.md) · [Voidable values](voidable.md)
