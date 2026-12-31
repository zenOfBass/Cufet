# Methods

## Purpose

A method is a function that belongs to an object type, and is called on an object of it, which it reaches as `one`.

## Syntax

```
Define object <type> with (…):
    Bind <type> to <name>, given (…):
        <statements>
    Done.
Done.

Bind <type> to <name> unto <type>, given (…):
    <statements>
Done.
```

## Semantics

**`one`** is the object the method was called on: not a copy, wherever that object is held, a variable, a field or an item of a series. A change to `one's <field>` changes that object.

**A field** is reached only as `one's <field>`. A bare field name is refused.

**What a method sees**: `one`, its parameters, and the functions and `permanently` constants visible where the object is defined. Nothing of the block the method is written in.

**`unto <type>`** attaches a method from outside the object's body, anywhere in the file, before or after the definition. It is the same as a method written inside. `unto` comes straight after the name, before `given`.

**One name per object.** An object cannot have two methods of one name, wherever they are written. Different objects can each have one, and a method may share a free function's name.

**A type with a blank.** `unto stack` gives the method to every filling, written against the blank; `unto stack of number` gives it to that filling alone. A filling cannot redeclare a method its template already gives it.

**`unto <interface>`** gives a default method to every object that conforms (see Define interface).

**Calling one**: `Cast <method> on (<object>, …)` or `Cast <object>'s <method> on (…)` (see Cast). A method on an embedded object is reached through the one embedding it.

**On a permanent object**, a method runs on a copy, and a method that changes `one` is refused (see Permanence). The same goes for a method cast in a task on an object made outside it (see Tasks).

**A method may bury**, as a function does, and its state belongs to the object it was called on.

## Examples

```cufet
Define object stack with (the series of number items):
    Bind void to push, given (the number value):
        Insert value into one's items.
    Done.
    Bind number to pop:
        Define top as the last of one's items.
        Remove the last item from one's items.
        Return top.
    Done.
Done.

Bind fact to is-empty unto stack, the number of one's items is 0.

Define s as a new stack { the items a series of number }.
Cast s's push on (1).
Cast push on (s, 2).
State cast s's pop.
State cast is-empty on (s).
```
```output
2
false
```

A method for every filling of a blank, and one for a single filling:

```cufet
Define object box of element with (the series of element items).

Bind number to counted unto box, the number of one's items.

Bind number to total unto box of number:
    Define sum as 0.
    For each n in one's items, increment sum by n.
    Return sum.
Done.

Define b as a new box of number { the items a series of number with (2, 3) }.
State cast counted on (b).
State cast total on (b).
```
```output
2
5
```

Refused: a field by its bare name.

```cufet-refused
Define object point with (the number x):
    Bind number to doubled:
        Return x * 2.
    Done.
Done.
```

## See also

[Define object](define-object.md) · [Getters and setters](getters-and-setters.md) · [Operator overloads](operator-overloads.md) · [`Bind`](bind.md) · [`Cast`](cast.md) · [Define interface](define-interface.md) · [Permanence](permanence.md)
