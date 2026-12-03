# Logic and gates

## Purpose

`and`, `or`, `xor` and `not` combine facts, and work bit by bit on `bits`.

## Syntax

```
<a> and <b>
<a> or <b>
<a> xor <b>
not <a>
```

## Semantics

**On facts**: `and` is true when both are, `or` when either is, `xor` when exactly one is, and `not` flips. `and` and `or` skip their right side when the left already decides; `xor` always works out both.

**On bits**: each works bit by bit, and both sides always run. `not` flips within the value's own width. The result takes the left operand's base and width (see bits).

**Both sides are facts, or both are bits.** Numbers are refused: `5 and 3` and `not 5`. So is a side of each kind: `a and b is c` groups as `a and (b is c)`, `bits and fact`, and is refused.

**Precedence**: `not` binds tightest, then `and`, then `xor`, then `or`, all looser than comparisons. `a and b xor c or d` is `((a and b) xor c) or d`.

**Always words.** There is no `&&`, `||` or `!`.

## Examples

```cufet
Define x as 4.
State x > 0 and x < 10.
State x is 0 or x is 4.
State true xor true.
State not (x is 5).

State 0xFF and 0x0F.
State 0xF0 or 0x0F.
State 0b1100 xor 0b1010.
State not 0x0.
```
```output
true
true
false
true
0x0F
0xFF
0b0110
0xF
```

Refused: a gate on numbers.

```cufet-refused
State 5 and 3.
```

## See also

[Comparison](comparison.md) · [fact](fact.md) · [bits](bits.md) · [`If`](if.md)
