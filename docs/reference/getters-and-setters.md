# Getters and setters

## Purpose

A getter is a property worked out when it is read, and a setter runs when a property is given a value. Both are read and written as a field is.

## Syntax

```
Get <name> as <type>:
    <statements>
Done.
Get <name> as <type>, <expression>.
Set <name> given (the <type> <parameter>):
    <statements>
Done.
Set <name> given (the <type> <parameter>), <statement>
Get <name> unto <type> as <type>:
Set <name> unto <type> given (…):
```

## Semantics

**A getter** is read like a field: `circle's area`, or `the area of circle`. Its body reaches the object through `one`, and must give back a value on every path. A getter cannot fail: one declared `… or failure` is refused, since a field read has nowhere to handle one; make it a method. A getter cannot share a name with a field. One that changes its object cannot be read from something permanent (see Permanence), nor in a task from an object made outside it (see Tasks).

**A setter** runs when its name is given a value: `sensor's display becomes 100.`, or `The display of sensor becomes 100.`. It takes one parameter, the value given, and cannot fail: it may clamp, convert or ignore a value, and a value that must be refused is refused by the caller first.

**A setter named for a field** writes the stored field with `one's <field> becomes …` inside it, without running itself again.

**A getter and a setter of one name** make a property that can be read and written and need not be stored anywhere.

**Where they go**: in an object's body, or outside it with `unto <type>`, as a method can.

**A permanent field** refuses its setter too: a write through a setter named for it is refused.

## Examples

A getter, and a property with both:

```cufet
Define object temp-sensor with (the number celsius):
    Get fahrenheit as number:
        Return one's celsius * 1.8 + 32.
    Done.
    Set fahrenheit given (the number f):
        One's celsius becomes (f - 32) / 1.8.
    Done.
Done.

Define sensor as a new temp-sensor { the celsius 100 }.
State sensor's fahrenheit.
The fahrenheit of sensor becomes 32.
State sensor's celsius.
```
```output
212
0
```

A setter that clamps the value it is given:

```cufet
Define object dial with (the number level):
    Set level given (the number v):
        One's level becomes v when v is 10 or less, otherwise 10.
    Done.
Done.

Define d as a new dial { the level 1 }.
d's level becomes 50.
State d's level.
```
```output
10
```

## See also

[Methods](methods.md) · [Define object](define-object.md) · [`becomes`](becomes.md) · [Permanence](permanence.md)
