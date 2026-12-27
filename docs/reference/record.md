# record

## Purpose

A record bundles fields, named or by position, with no type name: two records with the same fields are the same type.

## Syntax

```
a record with (<value>, …, the <field> <value>, …)
record like (<type>, …, the <type> <field>, …)
the record <name> with (<type>, the <type> <field>)
the <field> of <record>
<record>'s <field>
the first of <record>
item <n> of <record>
```

## Semantics

**Fields** by position come first, named ones (with `the`) after.

**The type is the shape.** Two records with the same fields and types are the same type, wherever written. Named fields match in any order, positional ones in order. A shape on its own is `record like (…)`; `the record <name> with (…)` is the form that carries a parameter's name.

**Reading**: `the make of car` or `car's make` by name, `the first of car` or `item 2 of car` by position, nested as deep as needed: `the make of the spare of car`. A field named `first` is `car's first`, since `the first of car` is a position.

**Setting**: `The make of car becomes "Toyota".`, `car's make becomes "Toyota".`, `The first of car becomes "coupe".`. A field takes only its own type.

**A position held in a variable**, `item n of car`, is only known when the program runs. Reading it gives the type of every positional field, or their union; setting it is refused unless the value fits every positional field. A position out of range stops the program.

**Copied** when stored: `Define truck as car.` makes a separate record. A series or map inside it is shared with the original.

**Equality**: two records are equal when every field is, named fields by name and the rest by position. Records of different shapes cannot be compared.

**Printing**: `record(hatchback, make: Honda, year: 2021)`.

## Examples

```cufet
Define car as a record with ("hatchback", the make "Honda", the year 2021).
State the first of car.
State car's make.
The year of car becomes 2022.
Define truck as car.
The make of truck becomes "Ford".
State car.

Bind text to make-of, given (the record vehicle with (text, the text make, the number year)):
    Return the make of vehicle.
Done.
State cast make-of on (truck).
```
```output
hatchback
Honda
record(hatchback, make: Honda, year: 2022)
Ford
```

## See also

[object](object.md) · [series](series.md) · [map](map.md) (records as keys) · [`becomes`](becomes.md) · [Access](access.md)
