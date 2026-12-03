# catalogue and atlas

## Purpose

A catalogue is a series that holds values of several types, and an atlas a map whose values may be of several types.

## Syntax

```
a catalogue of (<type> or <type>) with (<value>, …)
a catalogue with (<value>, …)
an atlas from <type> to (<type> or <type>) with (<key> : <value>, …)
an atlas
```

## Semantics

**A catalogue** is a series of a union, and an **atlas** a map whose values are a union. Each does everything a series or a map does.

**Closed or open.** A closed one lists its types, and a value outside them is refused. An open one, with no types given, takes any value: `an atlas` alone has text keys and any value.

**Reading** an item gives a union, narrowed before it is used as one type (`If … is a`, or `Judge`). An atlas lookup is a voidable union: rule out `void` first, then test the type.

**Passing an open one** where an interface is wanted is refused: name the element type.

`catalogue` and `atlas` are reserved words.

## Examples

```cufet
Define items as a catalogue of (number or text) with (42, "hello").
For each thing in items, repeat:
    Judge thing, where it is:
        A number, state it + 1.
        A text, state the length of it.
    Done.
Done.

Define mixed as an atlas from text to (number or text) with ("x" : 42, "y" : "hi").
Define v as the entry for "y" in mixed.
If v is not void:
    If v is a text, state v joined to "!".
Done.
```
```output
43
5
hi!
```

Refused: a value outside a closed catalogue's types.

```cufet-refused
Define items as a catalogue of (number or text) with (42, "hello").
Insert true into items.
```

## See also

[series](series.md) · [map](map.md) · [Unions](unions.md) · [`Judge`](judge.md) · [`is a`](is-a.md)
