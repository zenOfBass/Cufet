# Failure

## Purpose

A failure is an expected bad outcome that a function promises it may give: a file not found, an invalid setting. `<type> or failure` is a value or a failure, and the caller must handle it.

## Syntax

```
<type> or failure
void or failure
a failure "<message>"
a failure "<message>" of category "<category>"
the message of <failure>        <failure>'s message
the category of <failure>       <failure>'s category
```

## Semantics

**A failure carries** a message, any text including a hole, and an optional category, a voidable text.

**A failure and an exception are kept apart.** A failure is part of what a function promises, and is in its type. An exception is what should not happen in correct code, such as dividing by zero, and is caught only by `In case of exception`.

**It must be handled.** A failable value that is not handled is refused when the program is checked. The ways to handle one:

- `<value> but on failure <default>` gives a stand-in value.
- `<value> or pass the failure off` hands it to the caller, whose own type must be failable.
- `Try to:` with `In case of failure:` handles a block of them.

**`void or failure`** is for a call made only for its effect: nothing comes back when it works. `Return.` or reaching `Done.` is success. Its call is a statement, inside a `Try` or ending `… or pass the failure off.`; `Define x as cast …` and `but on failure` on it are refused.

**Making one**: `Return a failure "<message>".`, or `Define err as a failure "…".`. A plain `void` function cannot return a failure.

**In a variable** a failure is a value like any other: `Return err.` fails the call, and it can be an item of a series or a field of a record. It prints as `<failure>`, and two are equal when their messages and their categories are. `but on failure` on one always gives the stand-in. No type is written for it, so a parameter or an object's field cannot be one.

**Where they come from** besides your own functions: reading a file, the contents of a directory, `run`, matrix arithmetic, and the statements on Files and directories.

## Examples

```cufet
Define object ledger with (the number balance).

Bind void or failure to withdraw unto ledger, given (the number amount):
    If amount is greater than one's balance, return a failure "only {one's balance} left" of category "funds".
    Decrement one's balance by amount.
Done.

Define account as a new ledger { the balance 10 }.
Try to:
    Cast account's withdraw on (4).
    Cast account's withdraw on (9).
Done.
In case of failure:
    State "{the message of the failure} ({the category of the failure but void is "-"})".
Done.
```
```output
only 6 left (funds)
```

Kept for later:

```cufet
Bind number or failure to pick, given (the number row):
    If row is 2, return a failure "row 2 is frozen" of category "frost".
    Return row * 10.
Done.

Define last-trouble as a failure "nothing yet".
For each row in a series with (1, 2, 3), repeat:
    Try to:
        State cast pick on (row).
    Done.
    In case of failure:
        The last-trouble becomes the failure.
    Done.
Done.
State the message of last-trouble.
```
```output
10
30
row 2 is frozen
```

Refused: a failable value not handled.

```cufet-refused
Bind number or failure to parse, given (the text t):
    Return a failure "no".
Done.
Define n as cast parse on ("x").
State n + 1.
```

## See also

[`Try`](try.md) · [`but on failure` and `or pass the failure off`](but-on-failure.md) · [`Return`](return.md) · [Files and directories](files-and-directories.md)
