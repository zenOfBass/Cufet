# Signals

## Purpose

Ctrl+C (`SIGINT`) sets a flag that a program can check, so it can stop cleanly.

## Syntax

```
an interrupt is requested
Acknowledge the interrupt.
Yield.
```

## Semantics

**A program that never mentions interrupts** is stopped by Ctrl+C, and exits with status 130.

**A program that mentions them anywhere handles its own.** Ctrl+C then only sets the flag, and `an interrupt is requested` is `true` until `Acknowledge the interrupt.`. A loop with no `Yield.`, wait or check cannot be interrupted, and a second Ctrl+C always ends the program.

**An interrupt never acknowledged** ends the program cleanly, with files closed, and status 130. Compiled, a running task unwinds at its next check, its unmakers run, and its rabbit collects it.

**Where it is noticed**: `Yield.`, which also lets other tasks run; a wait on `the delivery from` or `the awaited result of`, which wakes on one; and every check of the flag.

**Other signals are not handled.** Dividing by zero is an ordinary Cufet exception, not `SIGFPE`.

**On Windows**, compiled with mingw, there are no POSIX signals: Ctrl+C always ends the program, and `an interrupt is requested` is never true.

## Examples

```cufet
While true, repeat:
    If an interrupt is requested:
        State "shutting down.".
        Acknowledge the interrupt.
        Stop.
    Done.
    Define line as read a line from the input.
    If line is void, stop.
    State line.
Done.
```

## See also

[Tasks](tasks.md) · [Exit](exit.md) · [Input](input.md)
