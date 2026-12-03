# bits

## Purpose

`bits` is a pattern of bits, such as a mask or a set of permissions. It is not a quantity, so it is a type of its own, and bitwise operations work on it and not on `number`.

## Syntax

```
0xFF
0b1010
0o755
0xDE_AD_BE_EF
<bits> at <n> bits
the width of <bits>
```

## Semantics

**Written** as `0x` (hex), `0b` (binary) or `0o` (octal) and digits. `_` may group the digits, between two digits only; a decimal number takes none.

**The digits are the width**: each hex digit is 4 bits, each octal digit 3, each binary digit 1. `0xF` is 4 bits wide and `0x000F` 16; they are equal, since equality compares the value, but print differently. The most is 64 bits; a wider literal is refused.

**Printing** gives the base and width it was written in, hex digits in capitals.

**Gates**: `and`, `or`, `xor` and `not` (see Logic and gates). `not` flips within the value's own width.

**Arithmetic**: `+ - * / %` work on two bits values, with `/` as whole division. There is no unary minus. A result below zero or past 64 bits raises an exception.

**Shifts**: `<bits> shifted left by <n>` and `shifted right by <n>`, with `<n>` a whole, non-negative number. A left shift widens so nothing is lost; a right shift drops the low bits.

**The result** of a gate, arithmetic or a shift takes the left operand's base and width, raised to fit the value; it never narrows. **`at <n> bits`** sets the width: widening always works, narrowing that drops only zeros works, and narrowing that drops a set bit is refused, or raises an exception if the width is computed.

**Nothing converts on its own**: `0xFF = 255` is refused. `<bits> converted to number` is a plain number; `<number> converted to hex` (or `binary`, `octal`) is bits, and raises if the number is negative, not whole, or 2⁶⁴ or more. To change base, go through a number.

**Copied** when stored, and allowed anywhere a value is: a field, a series, a map key, a channel.

## Examples

```cufet
State 0xFF and 0x0F.
State 0b1100 xor 0b1010.
State not 0x00.
State 0b0001 shifted left by 3.
State 0xFF and 0b1010.
State 0b0 at 3 bits.
State 0xFF converted to number.
State 10 converted to binary.
```
```output
0x0F
0b0110
0xFF
0b1000
0x0A
0b000
255
0b1010
```

Refused: comparing bits with a number.

```cufet-refused
State 0xFF = 255.
```

## See also

[Logic and gates](logic-and-gates.md) · [Arithmetic](arithmetic.md) · [`converted to`](converted-to.md) · [number](number.md)
