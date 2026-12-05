# function

## Purpose

A function is a value: held in a variable, passed, kept in a series or a field, given back, and cast. A function with no name is written in place.

## Syntax

```
the <type> function <name> given (the <type>, …)
a function given (the <type> <name>, …): <statements> Done
a function: <statements> Done
the series of <type> function given (the <type>) <name>
```

## Semantics

**A function's type** is what it gives back and what it takes: `the number function f given (the number)` is a parameter `f` taking a function from a number to a number. One held in a variable keeps its full type, so a call with the wrong arguments is refused through any variable.

**A named function as a value**: its name, without `cast`. `Define op as plus.` holds it, and `cast op on (3, 4)` calls it.

**A function with no name**, `a function given (…): … Done`, is usable anywhere a function value is. Its body always ends with `Done`, without a period. What it gives back is worked out from its body.

**Capturing.** A function with no name, or one bound inside another function, captures the variables around it. A captured number, text, fact, record or object is a copy taken when the function is made, so later changes on either side are not seen by the other. A captured series or map is shared.

**Where the name sits** tells two types apart: `the series of number function make given (the number)` is a function giving a series of numbers, and `the series of number function given (the number) ops` is a series of functions.

**A field** may hold a function, written as a parameter's type is: `the void function log` (`void` is allowed only as such a return type).

**Through a value** a function takes positional arguments only.

**Printing** gives `<function>`.

## Examples

```cufet
Bind number to apply, given (the number x, the number function f given (the number)):
    Return cast f on (x).
Done.

Bind number to double, given (the number x), x * 2.

State cast apply on (5, double).
State cast apply on (5, a function given (the number x): Return x + 100. Done).

Define ops as a series of number function given (the number) with (double, a function given (the number x): Return x * x. Done).
For each op in ops, state cast op on (3).
```
```output
10
105
6
9
```

A closure, and what it shares:

```cufet
Bind number function given (the number) to make-adder, given (the number n):
    Bind number to adder, given (the number x), x + n.
    Return adder.
Done.

Define add-five as cast make-adder on (5).
State cast add-five on (10).

Define seen as a series of number.
Define count as 0.
Define note as a function:
    Insert 1 into seen.
Done.
Cast note.
State seen.
```
```output
15
(1)
```

Refused: a call with the wrong arguments, through a variable.

```cufet-refused
Bind number to double, given (the number x), x * 2.
Define op as double.
State cast op on ("two").
```

## See also

[`Bind`](bind.md) · [`Cast`](cast.md) · [Sorting](sorting.md) (key functions) · [Foreign source (axiom)](foreign-source.md)
