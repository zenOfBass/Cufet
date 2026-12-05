# is a

## Purpose

`is a` tests which type a value holds, and narrows a variable to that type where the test is true.

## Syntax

```
<value> is a <type>
<value> is an <type>
<value> is not a <type>
<value> is a (<type> or <type>)
<value> is void
<value> is not void
```

## Semantics

**It gives a `fact`**: true when the value holds that type. `void` names a type here: `x is a void` tests for absence, as `x is void` does.

**Narrowing.** In `If <name> is a <type>`, the variable has that type in the arm that follows, and, for a closed union, `Otherwise` has what is left. `is not a` narrows the arm to everything else, and a lone arm's `Otherwise` to the type tested. A union may be tested at once: `is a (number or text)`.

**A group of tests on one variable**, `x is a number or x is a fact`, narrows to those cases, and `Otherwise` to the rest. Tests on different variables, or a negated one in a group, narrow nothing.

**Each side of an `and`** is checked knowing what the sides before it proved: `x is a number and x > 5`.

**What narrows** is a variable. To narrow what an expression gives, put it in a variable first, or `Judge` it.

**A test that can never be true**, such as `n is a text` on a number, is allowed, and `cufet check` warns that the arm cannot run.

## Examples

```cufet
Define the (number or text or fact) x as 42.

If x is a number, state x + 1.
Otherwise if x is a text, state the length of x.
Otherwise, state x converted to text.

If x is not a (text or fact), state x * 2.

If x is a number and x is greater than 40, state "big".
```
```output
43
84
big
```

Refused: a union used as one type without a test.

```cufet-refused
Define the (number or text) x as 42.
State the length of x.
```

## See also

[Unions](unions.md) · [Voidable values](voidable.md) · [`If`](if.md) · [`Judge`](judge.md) · [Comparison](comparison.md)
