# Define interface

## Purpose

`Define interface` names a set of methods. An object that says it conforms must have them, and a parameter typed by the interface takes any object that does.

## Syntax

```
Define interface <name> for {
    The <type> function <method>, given (the <type> <name>, …),
    …
}.
Define interface <name> for the <type> function <method>, given (…).
Define object <type> with (…) and <interface>.
Bind <type> to <method> unto <interface>:
    <statements>
Done.
```

## Semantics

**Each entry** is a method: what it gives back, `function`, its name, and its parameters. A single-method interface drops the braces.

**Conforming.** `and <interface>` after an object's fields says it conforms. The checker refuses an object that says so and lacks a method, or has one with the wrong parameters or result. An object may conform to several.

**A parameter type, and nothing else.** An interface may be the type of a function's parameter, which then takes any conforming object. As the type of a field, an item, a return value or a variable it accepts no conforming value. An interface parameter cannot be given a new value, or passed on to another function taking an interface.

**A function that takes an interface** is only called. Its name read as a value, kept, passed or put in a series, is refused, and so is a function with no name that takes one.

**It is not subtyping.** No object becomes a kind of another. To hold different conformers together, use a closed union of the object types, and `Judge` it back.

**A default method**, `Bind <type> to <method> unto <interface>`, is given to every conforming object that does not write its own. Inside it, `one` is the conforming object, and a method is reached by calling it: `cast area on one`. An object's own method, written in it, `unto` it or embedded, wins over the default. Two interfaces giving one object the same default is refused, unless the object writes its own.

**An interface cannot conform to another.**

**A module that declares interfaces** hands out only what they declare (see Pull).

## Examples

```cufet
Define interface shape for {
    The number function area,
    The text function describe
}.

Bind text to describe unto shape, "area {(cast area on one) converted to text}".

Define object square with (the number side) and shape.
Bind number to area unto square, one's side * one's side.

Define object circle with (the number radius) and shape.
Bind number to area unto circle, one's radius * one's radius * 3.
Bind text to describe unto circle, "a circle".

Bind void to report, given (the shape s), State cast describe on (s).

Cast report on (a new square { the side 5 }).
Cast report on (a new circle { the radius 1 }).
```
```output
area 25
a circle
```

Refused: an object that says it conforms and lacks a method.

```cufet-refused
Define interface greeter for the void function greet, given (the text name).
Define object robot with (the number id) and greeter.
```

Refused: an interface as a variable's type.

```cufet-refused
Define interface greeter for the void function greet, given (the text name).
Define object robot with (the number id) and greeter:
    Bind void to greet, given (the text name), State name.
Done.
Define the greeter g as a new robot { the id 1 }.
```

## See also

[Define object](define-object.md) · [Methods](methods.md) · [Unions](unions.md) · [`Judge`](judge.md) · [Pull](pull.md) (modules)
