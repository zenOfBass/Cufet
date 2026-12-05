# Define

## Purpose

`Define` creates a variable and gives it a value. The variable lasts until the end of the block it is written in.

## Syntax

```
Define [a shadow] [the <type>] <name> as <value> [permanently].
```

The articles `a` and `the` may be left out: `Define shadow x as 2.` means `Define a shadow x as 2.`, and `Define text greeting as "hi".` means `Define the text greeting as "hi".`

## Semantics

**`<name>`** starts with a lowercase letter and may have dashes inside: `receipt-total`. `a`, `an` and `the` cannot be names.

**`<value>`** is any expression. Without a type, the variable takes the value's type, for life: after `Define x as 42.`, giving `x` a text is refused.

A value that can fail must be handled where it is defined, with `but on failure <default>`, `or pass the failure off`, or a `Try` around it.

An object is copied, so changing the copy leaves the original alone. A series or a map is shared: both variables reach the same one.

**`the <type>`** declares the variable's type. The value must fit it, and widens into it. It is the only way to give a variable a union type, such as `(number or text)`.

**`permanently`** fixes the variable and freezes what it holds: `becomes`, `Increment` and `Decrement` on it are refused, and so is any change to what it holds, such as an `Insert`, setting an item, an entry or a field, or casting a method that changes it. Handed on, it is a copy that can change; only looked at, it is not copied. A permanent variable at the top level can be read inside functions and methods, where other top-level variables cannot. A stash can't be permanent.

**`a shadow`** defines a variable whose name already exists in an enclosing block. The new variable may have a different type, and lasts until the block's `Done.`; the outer variable is untouched. `a shadow` with nothing to hide is refused.

**Scope.** The variable exists from its `Define` until the `Done.` of the block it is in. It is refused:

- before its `Define`, even later in the same block;
- a second time in the same block;
- inside a block, when an enclosing block has a variable of the same name, unless it is `a shadow`;
- inside an object's body. A value an object keeps is a field, declared in its `with (…)`.

A function's body does not see the top-level variables around it, except permanent ones, so defining one of the same name there is not a clash.

## Examples

A variable takes its value's type:

```cufet
Define total as 0.
Define greeting as "Hello".
total becomes total + 5.
State greeting.
State total.
```
```output
Hello
5
```

A declared type, here a union:

```cufet
Define the (number or text) answer as 42.
answer becomes "forty-two".
State answer.
```
```output
forty-two
```

A constant, read inside a function:

```cufet
Define max-retries as 3 permanently.

Bind number to budget:
    Return max-retries * 2.
Done.
State cast budget.
```
```output
6
```

A shadow, inside an `If`:

```cufet
Define x as 10.
If x is greater than 5:
    Define a shadow x as "inner".
    State x.
Done.
State x.
```
```output
inner
10
```

An object is copied, a series shared:

```cufet
Define object point with (the number x).
Define p as a new point { the x 1 }.
Define q as p.
q's x becomes 9.
State p's x.

Define xs as a series of number with (1).
Define ys as xs.
Insert 2 into ys.
State xs.
```
```output
1
(1, 2)
```

A permanent series handed on is a copy:

```cufet
Define suits as a series of text with ("clubs", "hearts") permanently.
Define mine as suits.
Insert "spades" into mine.
State suits.
State mine.
```
```output
(clubs, hearts)
(clubs, hearts, spades)
```

Refused: a variable defined twice in one block.

```cufet-refused
Define x as 1.
Define x as 2.
```

Refused: a change to what a permanent variable holds.

```cufet-refused
Define suits as a series of text with ("clubs", "hearts") permanently.
Insert "spades" into suits.
```

## See also

[`becomes`](becomes.md) · [`Increment` and `Decrement`](increment-and-decrement.md) · [Union types](unions.md) · [Voidable values](voidable.md) · [Failures](failure.md)
