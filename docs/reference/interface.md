# interface

## Purpose

An interface, as a type, is a parameter that takes any object conforming to it.

## Syntax

```
given (the <interface> <name>)
```

## Semantics

**Only a parameter's type.** A parameter typed by an interface takes any object whose type says `and <interface>` and has its methods. As the type of a field, an item, a return value or a variable it accepts no conforming value.

**Inside the function**, only the interface's methods can be cast on the parameter. It cannot be given a new value, or passed on to another function taking an interface.

**The function itself** is only called: its name read as a value is refused, and so is a function with no name taking an interface.

**Not subtyping.** No object becomes a kind of another. To hold several conforming types together, use a closed union of them, and `Judge` it back.

The interface is declared with `Define interface`, which says what it requires and how a default method is given.

## Examples

```cufet
Define interface greeter for the text function greet, given (the text name).

Define object robot with (the number id) and greeter:
    Bind text to greet, given (the text name), "BEEP, {name}".
Done.
Define object host with (the text title) and greeter:
    Bind text to greet, given (the text name), "{one's title} welcomes {name}".
Done.

Bind void to welcome, given (the greeter g), State cast greet on (g, "Ada").

Cast welcome on (a new robot { the id 7 }).
Cast welcome on (a new host { the title "The house" }).
```
```output
BEEP, Ada
The house welcomes Ada
```

Refused: an interface as a return type, accepting no conforming value.

```cufet-refused
Define interface greeter for the text function greet, given (the text name).
Define object robot with (the number id) and greeter:
    Bind text to greet, given (the text name), "BEEP".
Done.
Bind greeter to make-one, a new robot { the id 1 }.
```

## See also

[Define interface](define-interface.md) · [Define object](define-object.md) · [Unions](unions.md) · [`Judge`](judge.md)
