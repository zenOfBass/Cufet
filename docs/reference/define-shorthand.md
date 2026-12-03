# Define shorthand

## Purpose

`Define shorthand` gives a type a second name.

## Syntax

```
Define shorthand <name> as <type>.
```

## Semantics

**`<type>`** is any type: a union, a series, a function type, a record shape.

**It is the same type** as what it names, wherever either is written. It may be used inside another type: `(shape or void)`, `a series of shape`.

**Where it is seen**: as an object type is, everywhere in the program, across a folder's files in a project, and kept inside a book.

**Refused:** a second shorthand of one name; one named like an object or an interface; two that name each other; and `a new <shorthand>`, since a shorthand names a type and is not an object.

`shorthand` is a reserved word.

## Examples

```cufet
Define object circle with (the number radius).
Define object square with (the number side).
Define shorthand shape as (circle or square).

Bind number to area, given (the shape figure):
    Judge figure, where it is:
        A circle, return it's radius * it's radius * 3.
        A square, return it's side * it's side.
    Done.
Done.

Define all as a series of shape with (a new circle { the radius 2 }, a new square { the side 3 }).
For each one-shape in all, state cast area on (one-shape).
```
```output
12
9
```

Refused: making one.

```cufet-refused
Define object circle with (the number radius).
Define object square with (the number side).
Define shorthand shape as (circle or square).
Define s as a new shape { the radius 1 }.
```

## See also

[Unions](unions.md) · [Define object](define-object.md) · [`Judge`](judge.md)
