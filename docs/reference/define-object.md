# Define object

## Purpose

`Define object` declares an object type: a named type with fields, and methods that act on them.

## Syntax

```
Define object <name> with (<field>, …).
Define object <name> with (<field>, …):
    <methods, getters and setters>
Done.
Define object <name>.
Define object <name> of <blank> with (…).
Define object <name> with <interface>.
Define object <name> as a <type>.
Define object <name> with (…) and <interface> and as a <type>.

<field> is one of:
    the <type> <name>
    the <type> <name> permanently
    the <type> <name> with default <value>
    <type>
```

## Semantics

**Fields** are declared in the `with (…)` header, and nowhere else: a `Define` in the body is refused. `the <type> <name>` is a named field; a bare `<type>` is positional, with no name. Positional fields come first, named ones after.

**The body** holds methods (`Bind`), getters (`Get`) and setters (`Set`). An object with no methods has no body; one with no fields drops `with ()`.

**Making one**: `a new <name> { the <field> <value>, … }` gives fields by name, positional ones first in order. Every field without a default must be given. An object with nothing to give drops the `{ }`. A named maker hides the literal (see Bind).

**Reading a field**: `p's x` or `the x of p`. A positional field is `the first of p`, `item 2 of p`. Setting one is `p's x becomes …` (see becomes).

**`permanently`** after a field fixes it: it is set when the object is made, and neither it nor what it holds changes after (see Permanence). **`with default <value>`** lets the field be left out, and the default is worked out again for each object made, so a default that builds a series gives each object its own.

**An object is a value**: assigning one, passing it, or taking it out of a series copies it. A series or map field is shared with the original. Inside a method, `one` is the object itself, not a copy.

**Equality.** Two objects are equal when they are the same type and every field is, embedded ones included. Objects of different types cannot be compared. Two types with the same fields and different names are different types.

**An enumeration** is a closed union of objects with no fields, which `Judge` can check case by case.

**A blank.** `of <blank>` after the name leaves a type to fill: `Define object stack of element with (the series of element items).` Each filling, `a stack of number`, is its own type; `a stack` alone is refused. Several blanks are written `of left-thing of right-thing`.

**What follows the name** is one list. `with` starts it, with the fields or with an interface, or `as` does, and each thing after that is joined with `and`: `with greeter and as a person`. The fields come first.

**`with <interface>`** says the object conforms, and the checker holds it to that (see Define interface). **`with module`**, **`with book`** and **`with region`** make it pullable (see Pull).

**Embedding.** `as a <type>` embeds another object: its fields and methods are reached through the embedding one, and it is made in the same `{ … }`. A name in both is refused. It is not subtyping: the embedding type is not accepted where the embedded one is.

**A field of the object's own type** is refused, directly or through a voidable, a failable, a record, a catalog case or an embedding, since the object would have no end. Through a series, a map, a set, a channel or a function it is allowed.

**A function field** is written as a function parameter is: `the number function twice given (a number)`.

**Where it may be written**: anywhere. An object type belongs to the program wherever it is declared, and is usable before and after that place. Declaring one name twice makes the second the type, and `cufet check` warns that nothing reaches the first.

**An unmaker**, `Bind unmaking a <type> to <name>: … Done.`, runs when a variable holding such an object goes out of scope at its block's `Done.`, and on every other way out of the block. It is written at the top level, takes no parameters, cannot fail, and there is one per type. It belongs to the variable, not to the object, so it may run more than once; a function's own body and the program's top level are not blocks, so what they define is never unmade.

## Examples

```cufet
Define object vehicle with (the text make, the number year, the text color with default "gray"):
    Bind text to describe:
        Return "{one's year} {one's make}, {one's color}".
    Done.
Done.

Define car as a new vehicle { the make "Honda", the year 2021 }.
The year of car becomes 2022.
State cast car's describe.
State car.
```
```output
2022 Honda, gray
vehicle(color: gray, make: Honda, year: 2022)
```

Copied when assigned:

```cufet
Define object point with (the number x).
Define p as a new point { the x 1 }.
Define q as p.
q's x becomes 9.
State p's x.
```
```output
1
```

An enumeration:

```cufet
Define object red.
Define object green.

Bind text to name-of, given (the (red or green) light):
    Judge light, where it is:
        A red, return "red".
        A green, return "green".
    Done.
Done.

State cast name-of on (a new green).
```
```output
green
```

Positional fields, and embedding:

```cufet
Define object person with (the text name).
Define object customer with (the number balance) and as a person.

Define ada as a new customer { the balance 100, the name "Ada" }.
State the name of ada.

Define object pair with (text, number).
Define p as a new pair { "origin", 5 }.
State the first of p.
```
```output
Ada
origin
```

An unmaker:

```cufet
Define object conn with (the text host).
Bind unmaking a conn to disconnect, State "closing {one's host}".

If true:
    Define db as a new conn { the host "localhost" }.
    State "using {db's host}".
Done.
```
```output
using localhost
closing localhost
```

Refused: a field holding the object itself.

```cufet-refused
Define object node with (the text label, the voidable node next).
```

## See also

[Methods](methods.md) · [Getters and setters](getters-and-setters.md) · [object](object.md) · [Define interface](define-interface.md) · [`Bind`](bind.md) (named makers) · [Pull](pull.md) (modules) · [Permanence](permanence.md) · [Define shorthand](define-shorthand.md)
