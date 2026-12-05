# Judge

## Purpose

`Judge` acts on what a value is: its type, or which of several literal values it holds. Every case has to be handled.

## Syntax

```
Judge <value>, where it is:
    A <type>, <statement>
    A <type> or a <type>:
        <statements>
    Done.
    <literal> or <literal>, <statement>
    Otherwise, <statement>
Done.
```

## Semantics

**`<value>`** is any expression. It is worked out once, and is `it` inside the arms.

**An arm** names types (`A number`, `A num-node`, `A number or a text`) or values, then takes a comma and one statement, or a colon and a block.

**A type arm** narrows `it` to the types it names, and only `it`: a variable the subject was read from keeps its own type. Over a closed union, arms that name every case need no `Otherwise`, and a case no arm covers is refused. Over anything else, `Otherwise` is required.

**A voidable** is its type or `void`, so `A number` and `A void` cover a `voidable number`.

**A value arm** names literals: a number (`-1` included), a text without holes, bits, `true` or `false`. A judgement on values always needs `Otherwise`, narrows nothing, and so works on a subject that is not a union.

**Every arm** of one judgement names types, or every arm names values. Mixing them is refused.

**`Otherwise`** comes last; nothing may follow it.

**The first arm that matches runs.** An arm an earlier one already covers never runs, and `cufet check` warns about it.

**A judgement whose arms all return** counts as returning.

**`it`** is a copy of a record or an object, so changing it leaves the value judged alone.

## Examples

A closed union, every case covered:

```cufet
Define the (number or text or fact) thing as 42.

Judge thing, where it is:
    A number, state it + 1.
    A text, state the length of it.
    A fact, state "a fact".
Done.
```
```output
43
```

A voidable:

```cufet
Define count as the entry for "kale" in a map with ("carrots" : 12).

Judge count, where it is:
    A number, state "{it} of them".
    A void, state "none".
Done.
```
```output
none
```

Values, with `Otherwise`:

```cufet
Define command as "bg".

Judge command, where it is:
    "cd", state "change directory".
    "fg" or "bg", state "job control: {it}".
    Otherwise, state "run {it}".
Done.
```
```output
job control: bg
```

Refused: a case left out.

```cufet-refused
Define the (number or text) thing as 42.
Judge thing, where it is:
    A number, state "a number".
Done.
```

Refused: value arms without `Otherwise`.

```cufet-refused
Define command as "cd".
Judge command, where it is:
    "cd", state "change directory".
Done.
```

## See also

[`If`](if.md) · [`is a`](is-a.md) · [Unions](unions.md) · [Voidable values](voidable.md) · [Define object](define-object.md) (an enumeration)
