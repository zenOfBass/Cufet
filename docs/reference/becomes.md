# becomes

## Purpose

`becomes` gives a new value to a variable that already exists, or to a place inside a value: a field, an item, a map's entry or a matrix's cell.

## Syntax

```
[The] [<type>] <name> becomes <value>.
<object>'s <field> becomes <value>.
The <field> of <object> becomes <value>.
[The] item <n> of <series> becomes <value>.
The item at (<row>, <column>) of <matrix> becomes <value>.
In <map>, the entry for <key> becomes <value>.
```

`The` may be left out before a variable: `The x becomes 2.` means `x becomes 2.`

The variable's type may be said in front of it, `The number total becomes 2.` It changes nothing.

## Semantics

**`<name>`** must be a variable that already exists, from `Define`, a parameter or a loop. Its type is fixed for life, so the value must fit it: the type of the variable's first value, or the type its `Define` declared. A value that might be void is refused for a variable that is not voidable; `but void is <default>` says what to use instead.

**`<type>`** has to be the type the variable has. `The text total becomes "a".` is refused when `total` is a number, and a union is said whole: `The (number or text) answer becomes 3.` It goes only before a whole variable, not before a field or an item.

**A permanent variable** is refused. So is a change to anything it holds.

**A variable sharing a value with another**, as two variables holding one series do, is pointed at the new value. The other variable keeps the old one. A parameter works the same way: giving it a new value leaves the caller's untouched.

**A field** is replaced in place. A field with a setter runs the setter. A `permanently` field is refused.

**An item** of a series is replaced. An item past the end stops the program.

**A map's entry** is added, or replaced if the key is already there.

**A value from a shorter-lived region** is refused: a series made inside `Pull a rabbit.` can't be given to a variable from outside it, since it is gone at the rabbit's `Done.`.

`=` compares, and never assigns. `x = 5.` as a statement is refused, pointing at `becomes`.

## Examples

A variable takes a new value of its type:

```cufet
Define total as 0.
total becomes total + 5.
The total becomes total * 2.
State total.
```
```output
10
```

A variable sharing a series with another is pointed elsewhere, and the other keeps the old value:

```cufet
Define xs as a series of number with (1).
Define ys as xs.
ys becomes a series of number with (9).
Insert 2 into xs.
State xs.
State ys.
```
```output
(1, 2)
(9)
```

A field, an item, and a map's entry:

```cufet
Define object point with (the number x).
Define p as a new point { the x 1 }.
p's x becomes 2.
State p's x.

Define xs as a series of number with (1, 2, 3).
Item 2 of xs becomes 20.
State xs.

Define ages as a map from text to number.
In ages, the entry for "ada" becomes 36.
In ages, the entry for "ada" becomes 37.
State ages.
```
```output
2
(1, 20, 3)
map {ada: 37}
```

A field with a setter runs it:

```cufet
Define object thermostat with (the number celsius):
    Set celsius given (the number v):
        State "set to " joined to v converted to text.
        One's celsius becomes v.
    Done.
Done.
Define t as a new thermostat { the celsius 20 }.
t's celsius becomes 25.
State t's celsius.
```
```output
set to 25
25
```

## See also

[`Define`](define.md) · [`Increment` and `Decrement`](increment-and-decrement.md) · [Getters and setters](getters-and-setters.md) · [Permanence](permanence.md) · [Regions](regions.md) · [Voidable values](voidable.md) · [Files and directories](files-and-directories.md) (`The current directory becomes …`)
