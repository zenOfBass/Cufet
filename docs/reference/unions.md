# Unions

## Purpose

A union holds one value of any of several listed types.

## Syntax

```
(<type> or <type> or …)
the (<type> or <type>) <name>
```

## Semantics

**A closed union** lists its types. An **open union** takes any type: an open catalog or atlas holds one.

**Where one comes from**: a declared type, `Define the (number or text) x as 42.`; two sides of a `when` of different types; a catalog's or an atlas's items; a `Judge` or `If` that narrows only part of one.

**Without narrowing**, a union can be stored, passed, compared with `is` and `is not`, and put in a catalog or an atlas. Anything that needs one type, such as arithmetic or `the length of`, needs it narrowed first.

**Narrowing**:

- `x is a <type>` (or `is an`) narrows `x` in the arm that follows, and `Otherwise` to what is left, for a closed union. `x is not a <type>` is the other way round. A union may be tested at once: `is not a (number or text)`.
- A group of tests on one variable, `x is a number or x is a fact`, narrows to those cases, and `Otherwise` to the rest.
- `Judge` narrows `it` in each arm, and checks every case of a closed union is covered.
- An open union's `Otherwise` is not narrowed.
- Narrowing belongs to a variable, and ends when it is given a value that might not pass the test.

**`(<type> or void)`** is `voidable <type>`. A union with several types and `void` is a union with a void case.

**A closed union of objects with no fields** is an enumeration.

**Printing** gives the value it holds.

## Examples

```cufet
Define the (number or text or fact) x as "abc".
If x is a number, state x + 1.
Otherwise if x is a text, state the length of x.
Otherwise, state x converted to text.

x becomes 41.
If x is not a (text or fact), state x + 1.
```
```output
3
42
```

Refused: a union used as one of its types.

```cufet-refused
Define the (number or text) x as 42.
State x + 1.
```

## See also

[`is a`](is-a.md) · [`Judge`](judge.md) · [`If`](if.md) · [Voidable values](voidable.md) · [catalog and atlas](catalog-and-atlas.md) · [Define shorthand](define-shorthand.md)
