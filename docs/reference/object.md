# object

## Purpose

An object is a value of a type declared with `Define object`: named fields, and methods that act on them. A record is known by its shape; an object by its name.

## Syntax

```
a new <type> { the <field> <value>, … }
a new <type>
the <type> <name>
<object>'s <field>
the <field> of <object>
```

## Semantics

**Made** with `a new <type> { … }`, giving every field without a default, or by a named maker. An object with no fields to give drops the `{ }`.

**Fields** are read with `'s` or `the … of`, and methods called with `Cast`. Inside a method, the object is `one`.

**A value.** Assigning, passing, or taking one out of a series copies it, fields and embedded objects with it; a series or map field is shared with the original. A method called on a variable, a field or an item changes that object, not a copy. An object nothing holds, such as a call's result, is a value of its own.

**Its type is its name.** Two types with the same fields and different names are different types, and a value of one is not accepted where the other is.

**Equality**: the same type, and every field equal, embedded ones included. Objects of different types cannot be compared.

**Printing** gives its type and fields: `point(x: 1, y: 2)`.

## Examples

```cufet
Define object point with (the number x, the number y).
Define p as a new point { the x 1, the y 2 }.
Define q as p.
q's x becomes 5.
State p.
State q.
State p = a new point { the x 1, the y 2 }.
```
```output
point(x: 1, y: 2)
point(x: 5, y: 2)
true
```

Refused: two object types with the same fields.

```cufet-refused
Define object point with (the number x).
Define object spot with (the number x).
Define the point p as a new spot { the x 1 }.
```

## See also

[Define object](define-object.md) · [Methods](methods.md) · [Getters and setters](getters-and-setters.md) · [record](record.md) · [interface](interface.md) · [Unions](unions.md)
