# but on failure and or pass the failure off

## Purpose

`but on failure` gives a stand-in value for a failure, and `or pass the failure off` hands the failure to the caller.

## Syntax

```
<fallible> but on failure <default>
<fallible> or pass the failure off
Cast <function> on (…) or pass the failure off.
```

## Semantics

**`<fallible>`** is an expression of a type `<type> or failure`: a fallible call, a file read, `run`, matrix arithmetic.

**`but on failure <default>`** gives the value, or the default when it is a failure. The default must fit the type, and the result is the plain type. It does not apply to a `void or failure` call, which has no value.

**`or pass the failure off`** gives the value, or ends the function at once, handing the failure to its caller. The function around it must itself be failable, and it may not be inside a `Try`, where the failure goes to `In case of failure` instead.

**As a statement**, `Cast <function> on (…) or pass the failure off.` makes a fallible call for its effect, dropping a value if it has one. It is how a `void or failure` call is made outside a `Try`.

**Binding**: both bind looser than the expression before them, and tighter than `when`.

## Examples

```cufet
Bind number or failure to to-positive, given (the number n):
    If n is 0 or less, return a failure "must be positive".
    Return n.
Done.

Bind number or failure to double-positive, given (the number n):
    Define p as cast to-positive on (n) or pass the failure off.
    Return p * 2.
Done.

State cast double-positive on (4) but on failure 0.
State cast double-positive on (-4) but on failure 0.
```
```output
8
0
```

Refused: passing a failure off from a function that cannot fail.

```cufet-refused
Bind number or failure to to-positive, given (the number n):
    If n is 0 or less, return a failure "must be positive".
    Return n.
Done.
Bind number to doubled, given (the number n):
    Return (cast to-positive on (n) or pass the failure off) * 2.
Done.
```

## See also

[Failure](failure.md) · [`Try`](try.md) · [`but void is`](but-void-is.md) · [`Return`](return.md)
