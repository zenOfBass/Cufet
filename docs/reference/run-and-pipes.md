# Run and pipes

## Purpose

`run` starts another program and waits for it. `|` joins stages into a pipe: functions that pass values along, or programs that pass text along.

## Syntax

```
run <program>
run <program> with arguments (<text>, …)
run <program> with arguments <series of text>
run <program> with input <text>
run <program> with the terminal
Run <program> with arguments (…).
<stage> | <stage> | <stage>.
run <program> | run <program>.
run <series of series of text>
Output <value>.
For each <name> from the input:
    <statements>
Done.
```

## Semantics

**`run <program>`** as a value runs it, waits, and gives back `result or failure`. The result is a record with `output` and `errors` (text) and `exit-code` (a number), read as `the output of result`. Failing to start the program is a failure (`"not-found"`, `"permission-denied"`, `"io-error"`); a program that runs and exits nonzero is an ordinary result.

**Arguments** go to the program each as it is, with no shell, so nothing in one is ever run as a command. `(` straight after `arguments` opens a written-out list; anything else is the whole list, a `series of text`. `with arguments (argv)`, a series in brackets, is refused.

**`with input <text>`** gives the program that text as its standard input, then the end of input. Without it, the program reads what this one reads.

**`with the terminal`** gives the program this one's standard input, output and errors, for a program that draws on the screen; only `exit-code` is filled. `Run <program> …` as a statement does the same and gives back nothing. Both still fail to launch, so both are handled. `Run "vim" with the terminal.` is refused, and so is `with the terminal` inside a pipe, or with `with input`.

**A task pipe** joins functions: `producer | doubler | consumer.`. A stage is a function with no parameters, or a function value. `Output <value>.` sends a value to the next stage, and `For each <name> from the input:` takes them one at a time, ending when the stage before has finished. A stage ends its stream by returning. A task pipe is a statement, and needs no rabbit.

**A stage's body is checked at the pipe**, with the type the stage before it outputs, and one stage is used with one input type in a program. A stage used in no pipe has an unchecked consumer loop, and running one outside a pipe stops the program, as `Output` outside a stage does.

**Interpreted**, each stage runs to its end before the next starts; **compiled**, the stages run at once. What a linear pipe prints is the same either way.

**A subprocess pipe** joins `run`s, as a shell does: they all start at once, and what each one writes is handed to the next as it comes. Only the first may take `with input`. It need not be handled: a failure to launch ends the program.

- As a value it gives back the record one `run` does: the last program's `output`, every program's `errors` in the order the programs are written, and as `exit-code` the last nonzero status.
- As a statement, the last program writes straight to this program's output and every program to its errors, as they go. Which program's errors come first is not promised.
- When a program ends, one before it that still has output to hand on is stopped, so `yes | head` finishes. Its status does not count toward `exit-code`.
- If a program cannot be started, the pipe fails. The programs before it are never started, and the ones after it are stopped before any input has reached them.
- Ctrl+C reaches every program. If this program does not handle interrupts, they are all stopped with it; if it does, each answers the interrupt itself, and the pipe waits for them.


**A pipe built when the program runs** is a `series of series of text` given to `run`: each inner series is a program followed by its arguments, and the list runs as a written pipe does. `with input` feeds the first program; `with arguments` and `with the terminal` are refused. An empty list, or a program with no name, is a `"not-found"` failure, because neither can be known before the program runs. A list cannot be one stage of a written pipe. That is refused because nothing has needed it yet, and may be lifted.

A pipe is all functions or all `run`s, never a mix.

## Examples

```cufet
Bind void to emit-numbers:
    For each n in range 1 to 4, output n.
Done.

Bind void to keep-even:
    For each n from the input:
        If n % 2 is 0, output n.
    Done.
Done.

Bind void to show:
    For each n from the input:
        State "kept {n}".
    Done.
Done.

emit-numbers | keep-even | show.
```
```output
kept 2
kept 4
```

Running a program, handled:

```cufet
Try to:
    Define result as run "git" with arguments ("log", "--oneline", "-5").
    State the output of result.
    If the exit-code of result is not 0, state "stderr: {the errors of result}".
Done.
In case of failure:
    State "git not available".
Done.
```

Refused: a series in brackets.

```cufet-refused
Define argv as a series of text with ("-l").
Try to:
    Run "ls" with arguments (argv).
Done.
In case of failure:
    State "no ls".
Done.
```

## See also

[`Try`](try.md) · [Failure](failure.md) · [`For each`](for-each.md) · [`State`](state.md) · [Files and directories](files-and-directories.md) · [Tasks](tasks.md)
