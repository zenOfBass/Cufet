# Try

## Purpose

`Try` runs a block, and handles a failure or an exception raised inside it.

## Syntax

```
Try to:
    <statements>
Done.
In case of failure:
    <statements>
Done.
In case of exception:
    <statements>
Done.
In case of exception (the <name>):
    <statements>
Done.
Suppress the exception.
```

## Semantics

**A failure** is an expected bad outcome that a fallible call gives back (`T or failure`). Inside `Try to:`, a failing call's value is already unwrapped, and a failure jumps to `In case of failure:`. In the handler, `the failure` is it: `the message of the failure`, and `the category of the failure`, a voidable text.

**An exception** is what should not happen in correct code: dividing by zero, an answer too large for a number, an index past the end. It jumps to `In case of exception:`. In the handler, `the exception` is it, and `the message of the exception` its text. `In case of exception (the trouble):` names it differently, for nested handlers.

**At least one handler** is required, and a `Try` may have both. A failure goes only to `In case of failure`, an exception only to `In case of exception`.

**An exception is raised again after its handler**, unless the handler says `Suppress the exception.`, always spelled that way whatever the handler named it. Then the program carries on after the `Try`, and what the handler's block opened is closed or unmade on the way out.

**A variable made in the body** is usable after the `Try` when every handler leaves, by returning, or by stopping, skipping or exiting as a guard does. A handler that can carry on past the `Try` ends the body's variables at its `Done.`, and using one after is refused. An exception handler that does not `Suppress` counts as leaving.

**Some statements can fail and give nothing back**, and must be inside a `Try`, or end `… or pass the failure off.` in a fallible function: `Run …`, `Write`/`Append … to the file`, `Make the directory`, `Remove the file`/`directory`, `With the file … open`, and `The current directory becomes …`.

**A failure is handled in one place.** Inside a `Try`, `or pass the failure off` is refused. `Return a failure.` inside `In case of failure:` hands the failure being handled on to the caller.

`Try` takes only the block form.

## Examples

```cufet
Bind number or failure to halve, given (the number n):
    If n is 0, return a failure "zero" of category "range".
    Return n / 2.
Done.

Try to:
    State cast halve on (10).
    State cast halve on (0).
    State "not reached".
Done.
In case of failure:
    State "failed: {the message of the failure}, {the category of the failure but void is "-"}".
Done.
```
```output
5
failed: zero, range
```

An exception, suppressed:

```cufet
Try to:
    State 1 / 0.
Done.
In case of exception:
    State the message of the exception.
    Suppress the exception.
Done.
State "carried on".
```
```output
Division by zero on line 2.
carried on
```

A variable from the body, used after a `Try` whose handler leaves:

```cufet
Bind number or failure to halve, given (the number n):
    If n is 0, return a failure "zero".
    Return n / 2.
Done.

Bind text to describe, given (the number n):
    Try to:
        Define half as cast halve on (n).
    Done.
    In case of failure:
        Return "no half of {n}".
    Done.
    Return "half {half}".
Done.

State cast describe on (10).
State cast describe on (0).
```
```output
half 5
no half of 0
```

Refused: a statement that can fail, outside a `Try`.

```cufet-refused
Write "hello" to the file "out.txt".
```

## See also

[Failure](failure.md) · [`but on failure` and `or pass the failure off`](but-on-failure.md) · [`Return`](return.md) · [Files and directories](files-and-directories.md) · [`Run` and pipes](run-and-pipes.md) · [Exit](exit.md)
