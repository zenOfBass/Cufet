# Cast

## Purpose

`Cast` calls a function, a method or an axiom: as a statement, or, written `cast`, as a value.

## Syntax

```
Cast <function> on (<argument>, …).
Cast <function>.
cast <function> on (<argument>, …)
Cast <method> on (<object>, <argument>, …).
Cast <object>'s <method> on (<argument>, …).
Cast <function> on (the <parameter> <value>, …).
Cast <function> on (…) or pass the failure off.
```

## Semantics

**`<function>`** is anything that holds a function: its name, a variable holding a function value, an item of a series of functions, a field, or a method.

**`on (…)`** gives the arguments in order, and is left out when there are none. A single argument may be written without brackets: `Cast describe on car.`

**As a value**, `cast f on (…)` gives what the function gives back, and may stand anywhere an expression does. A function that gives back nothing cannot be used as a value. **As a statement**, a value it gives back is dropped.

**A method** is called with the object first: `Cast steer on (car, 90).`, or `Cast car's steer on (90).` Inside a method, `Cast one's other-method.` calls another method on the same object.

**Named arguments**, `the <parameter> <value>`, may come in any order after the positional ones. A name that is not a parameter, one given twice, or one left out is refused. A function reached through a value (a parameter, a field, a call's result) takes positional arguments only.

**Arguments are stored as values are**: a record or an object is copied, and a series or a map is shared, so a function may change the caller's series.

**Versions.** When several functions share the name, the one called is chosen by what the arguments are when the call runs.

**A call that may fail** gives `T or failure`, which must be handled: `but on failure <default>`, `or pass the failure off`, or a `Try`. A call made only for its effect, from a function giving `void or failure`, is a statement inside a `Try` or ending `… or pass the failure off.`.

## Examples

```cufet
Bind number to take-half, given (the number whole, the number divisor), whole / divisor.

State cast take-half on (16, 2).
State cast take-half on (the divisor 2, the whole 16).
State cast take-half on (16, the divisor 4).
```
```output
8
8
4
```

A method, both ways, and a function value:

```cufet
Define object counter with (the number count):
    Bind void to add, given (the number n):
        Increment one's count by n.
    Done.
Done.

Define c as a new counter { the count 0 }.
Cast add on (c, 2).
Cast c's add on (3).
State c's count.

Bind number to double, given (the number n), n * 2.
Define op as double.
State cast op on (21).
```
```output
5
42
```

A series passed to a function is shared:

```cufet
Bind void to grow, given (the series of number xs):
    Insert 9 into xs.
Done.

Define mine as a series of number with (1).
Cast grow on (mine).
State mine.
```
```output
(1, 9)
```

Refused: a function that gives back nothing, used as a value.

```cufet-refused
Bind void to shout, given (the text word), State word.
Define result as cast shout on ("hi").
```

## See also

[`Bind`](bind.md) · [Methods](methods.md) · [function](function.md) · [Failure](failure.md) · [`but on failure` and `or pass the failure off`](but-on-failure.md) · [Foreign source (axiom)](foreign-source.md)
