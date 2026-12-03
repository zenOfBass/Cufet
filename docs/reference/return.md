# Return

## Purpose

`Return` ends a function, a method, a getter or a named task, giving back a value.

## Syntax

```
Return <value>.
Return.
Return a failure "<message>".
Return a failure "<message>" of category "<category>".
Return a failure.
```

## Semantics

**`Return <value>.`** ends the body, and the value must fit its declared type. A body that gives back a value must return on every path, or it is refused.

**`Return.`** leaves a `void` body early, and in a `void or failure` body it is success.

**`Return a failure "<message>".`** is allowed only where the declared type is `… or failure`. The category is optional. A plain `void` function cannot return a failure.

**`Return a failure.`** (or `Return the failure.`) inside `In case of failure:` hands on the failure being handled.

**Inside a loop or a block**, `Return` leaves all of them, and each block's unmakers run on the way out.

**In a named task**, `Return <value>.` is the task's result, collected with `the awaited result of`. An unnamed task's returned value is dropped.

**A burying body** has no `Return`: it ends by reaching its end. A `Return` at the top level of the program is refused.

## Examples

```cufet
Bind text to sign, given (the number n):
    If n is greater than 0, return "positive".
    If n is less than 0, return "negative".
    Return "zero".
Done.

Bind void to report, given (the number n):
    If n is 0, return.
    State "reporting {n}".
Done.

State cast sign on (-4).
Cast report on (0).
Cast report on (7).
```
```output
negative
reporting 7
```

A failure:

```cufet
Bind number or failure to to-positive, given (the number n):
    If n is 0 or less, return a failure "must be positive" of category "range".
    Return n.
Done.

State cast to-positive on (-3) but on failure 0.
```
```output
0
```

Refused: a `Return` outside any body.

```cufet-refused
Return 5.
```

## See also

[`Bind`](bind.md) · [Failure](failure.md) · [`Try`](try.md) · [Tasks](tasks.md) · [`Bury` and `unbury`](bury-and-unbury.md)
