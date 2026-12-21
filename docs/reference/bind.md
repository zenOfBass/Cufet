# Bind

## Purpose

`Bind` defines a function: a named body that takes parameters and may give back a value.

## Syntax

```
Bind <type> to <name>, given (the <type> <parameter>, …):
    <statements>
Done.
Bind <type> to the function <name>, given (…):
    <statements>
Done.
Bind <type> to <name>:
    <statements>
Done.
Bind <type> to <name>, given (…), <expression>.
Bind void to <name>, given (…), <statement>
Bind <type> to <name>, given (…) when <condition>:
    <statements>
Done.
Bind making a <type> to <name>, given (…):
    <statements>
Done.
```

## Semantics

**`<type>`** is what the function gives back: any type, `void` for nothing, or `<type> or failure` for a function that may fail.

**`the function`** may stand before the name, as `the number` may in `Define the number hops as 3.`: `Bind void to the function cheer`. It changes nothing, and every `Bind` with `to <name>` takes it.

**`given (…)`** lists the parameters, each `the <type> <name>`, and is left out when there are none.

**A body that gives back a value** must `Return` one on every path, or it is refused. The inline form takes an expression after the comma, and the `Return` is implied. A `void` function's inline form takes a statement.

**Order.** Functions may be written in any order, and may call themselves and each other.

**What a body sees**: its parameters, the program's functions, and its `permanently` constants. Other top-level variables are not visible, and reading one is refused. A function written inside another function sees everything around it, and captures it (see function).

**Where it may be written**: at the top level, directly inside a `Pull` block (where it is top-level), inside another function, and as a method in an object. Inside an `If`, a loop, a `Try` or a `With` it is refused.

**Several versions of one name** may be written when their parameter types tell them apart. A call picks one by what its arguments are when it runs. Every version takes the same number of arguments and gives back the same type; two with the same types are refused; and when more than one argument tells them apart, every combination needs a version.

**`when <condition>`** after `given (…)` tells versions with one signature apart. Exactly one has no condition, and runs when none holds. A condition is equality or inequality with a literal (`n is 0`), a type test (`n is a leaf`), and `and`, `or` or `xor` over those. Two conditions that could both hold are refused.

**A blank.** A type name that names nothing, used at least twice in the signature, is a blank filled in from each call: `given (the series of element xs)` with a return type of `element`. A blank must appear in a parameter, and means one type throughout a call. Used once, it is a misspelt type, refused.

**`Bind making a <type>`** is a named maker: a function that gives back a new object of that type, called like any function. It may be fallible (`making a point or failure`), and a type may have several.

**Methods** (`Bind … unto <type>`, or a `Bind` in an object's body), operator overloads (`Bind overloading …`) and unmakers (`Bind unmaking …`) have pages of their own.

## Examples

```cufet
Bind number to plus, given (the number x, the number y):
    Return x + y.
Done.

Bind void to greet, given (the text name), State "hello, {name}".

Bind number to factorial, given (the number n):
    If n is 1 or less, return 1.
    Return n * cast factorial on (n - 1).
Done.

State cast plus on (3, 4).
Cast greet on ("Ada").
State cast factorial on (5).
```
```output
7
hello, Ada
120
```

Versions, chosen by what the value is:

```cufet
Define object leaf with (the number value).
Define object pair with (the number left, the number right).

Bind number to total, given (the leaf node), node's value.
Bind number to total, given (the pair node), node's left + node's right.

Define nodes as a catalogue of (leaf or pair) with (a new leaf { the value 1 }, a new pair { the left 2, the right 3 }).
For each n in nodes, state cast total on (n).
```
```output
1
5
```

A blank, filled from each call:

```cufet
Bind element to second-of, given (the series of element xs):
    Return item 2 of xs.
Done.

State cast second-of on (a series of number with (1, 2)).
State cast second-of on (a series of text with ("a", "b")).
```
```output
2
b
```

A named maker:

```cufet
Define object point with (the number x, the number y).

Bind making a point to origin, a new point { the x 0, the y 0 }.

State cast origin.
```
```output
point(x: 0, y: 0)
```

Refused: a path that gives back nothing.

```cufet-refused
Bind number to sign, given (the number n):
    If n is greater than 0, return 1.
Done.
```

Refused: top-level data read in a body.

```cufet-refused
Define counter as 3.
Bind number to doubled:
    Return counter * 2.
Done.
```

## See also

[`Cast`](cast.md) · [`Return`](return.md) · [Methods](methods.md) · [Operator overloads](operator-overloads.md) · [function](function.md) · [Failure](failure.md) · [Permanence](permanence.md)
