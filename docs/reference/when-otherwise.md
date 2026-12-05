# when … otherwise

## Purpose

`when` chooses between two values inside an expression, as `If` chooses between statements.

## Syntax

```
<value> when <fact>, otherwise <value>
<value> when <fact>, otherwise <value> when <fact>, otherwise <value>
```

## Semantics

**Both halves are required.** `, otherwise` must follow; in a list, `x when c, y` is an unfinished `when`, not two items.

**Only the chosen side runs**, on both backends: a call on the other side does not happen.

**It binds looser than everything else**, `but void is` and `but on failure` included, so it always chooses between two whole values. It chains to the right.

**The condition** must be a `fact`.

**The type.** Two sides of one type give that type. Two sides of different types give their union; to make that an error, declare the type: `Define the number fee as …`. One type and `void` give a voidable.

**It is how a `permanently` variable** gets a value that depends on a condition.

## Examples

```cufet
Define count as 1.
Define label as "item" when count is 1, otherwise "items".
State "{count} {label}".

Define n as 2.
State "one" when n is 1, otherwise "two" when n is 2, otherwise "many".

Define member as false.
Define fee as 0 when member, otherwise 25 permanently.
State fee.

Define found as void when member, otherwise 3.
State found but void is 0.
```
```output
1 item
two
25
3
```

Refused: a side of the wrong type, once the type is declared.

```cufet-refused
Define big as true.
Define the number size as 10 when big, otherwise "small".
```

## See also

[`If`](if.md) · [`but void is`](but-void-is.md) · [Unions](unions.md) · [Permanence](permanence.md)
