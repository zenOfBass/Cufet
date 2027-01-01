# Cufet Language Reference

The complete reference for Cufet `0.32.0`. For a quick introduction and taste of the language, see [README.md](../README.md). For the reasoning behind the design, see [DESIGN.md](DESIGN.md); for what comes next, see [ROADMAP.md](ROADMAP.md). For reserved words, sharp edges, and the constraints worth knowing before you hit them, see [GRAMMAR.md](GRAMMAR.md). The books Cufet ships with have their own reference in [BOOKS.md](BOOKS.md).

Cufet either runs interpreted or compiles to a native binary, and the two share a front end. **Everything here applies to both** unless it says otherwise, where the difference arises.

---

## Contents

- [Cufet Language Reference]
  - [Contents]
  - [Part I. Basics](#part-i-basics)
    - [Statements](#statements)
      - [Explicit types](#explicit-types)
    - [Identifiers](#identifiers)
    - [Comments](#comments)
    - [Constants](#constants)
    - [Arithmetic](#arithmetic)
    - [Facts (boolean literals)](#facts-boolean-literals)
    - [Comparisons](#comparisons)
    - [Logic](#logic)
  - [Part II. Control flow](#part-ii-control-flow)
    - [Conditionals](#conditionals)
    - [`Judge` — handling every case](#judge--handling-every-case)
    - [Loops](#loops)
      - [For-each loops](#for-each-loops)
    - [Stashes (`Bury` and `unbury`)](#stashes-bury-and-unbury)
      - [What a burying body cannot do yet](#what-a-burying-body-cannot-do-yet)
      - [A stash is a value](#a-stash-is-a-value)
      - [Where a stash is buried](#where-a-stash-is-buried)
    - [Scope](#scope)
  - [Part III. Data](#part-iii-data)
    - [Text](#text)
    - [Range](#range)
    - [Series (collections)](#series-collections)
    - [Maps](#maps)
    - [Records](#records)
    - [Catalog and atlas (heterogeneous collections)](#catalog-and-atlas-heterogeneous-collections)
    - [Bit patterns (`bits`)](#bit-patterns-bits)
      - [Writing one](#writing-one)
      - [Width comes from the digit count](#width-comes-from-the-digit-count)
      - [Gates](#gates)
      - [The left operand decides how the result looks](#the-left-operand-decides-how-the-result-looks)
      - [Arithmetic](#arithmetic-1)
      - [Shifts](#shifts)
      - [Crossing over](#crossing-over)
      - [Storing one](#storing-one)
  - [Part IV. Objects and functions](#part-iv-objects-and-functions)
    - [Objects](#objects)
      - [Embedding (composition)](#embedding-composition)
      - [Interfaces (polymorphism)](#interfaces-polymorphism)
      - [Methods defined outside the object body (`unto`)](#methods-defined-outside-the-object-body-unto)
      - [Getters and setters](#getters-and-setters)
      - [Named makers](#named-makers)
      - [Unmakers](#unmakers)
      - [Recursive shapes](#recursive-shapes)
    - [Operator overloading](#operator-overloading)
    - [Functions](#functions)
      - [Closures](#closures)
      - [Lambda literals (anonymous functions)](#lambda-literals-anonymous-functions)
    - [Sorting](#sorting)
  - [Part V. The type system](#part-v-the-type-system)
    - [Type system](#type-system)
    - [Voidable values (`void` and `voidable T`)](#voidable-values-void-and-voidable-t)
    - [Union types and narrowing](#union-types-and-narrowing)
      - [`is a <type>` / `is not a <type>`](#is-a-type--is-not-a-type)
      - [In-branch narrowing](#in-branch-narrowing)
    - [Shorthands](#shorthands)
    - [Error handling (failures and exceptions)](#error-handling-failures-and-exceptions)
      - [Failure values (`failure T`)](#failure-values-failure-t)
      - [Block form: `Try to`](#block-form-try-to)
  - [Part VI. Input and output](#part-vi-input-and-output)
    - [Input and output](#input-and-output)
      - [Reading from standard input](#reading-from-standard-input)
      - [File I/O](#file-io)
      - [Process execution](#process-execution)
      - [Environment variables](#environment-variables)
      - [The current directory](#the-current-directory)
      - [Directory traversal](#directory-traversal)
  - [Part VII. Systems programming](#part-vii-systems-programming)
    - [Regions (`Pull a rabbit`)](#regions-pull-a-rabbit)
      - [The outward-only rule](#the-outward-only-rule)
      - [Two backends, one rule](#two-backends-one-rule)
      - [When to reach for one](#when-to-reach-for-one)
    - [Concurrency (tasks and channels)](#concurrency-tasks-and-channels)
      - [Tasks](#tasks)
      - [Channels](#channels)
      - [What crosses a boundary, and what a task may touch](#what-crosses-a-boundary-and-what-a-task-may-touch)
      - [Interpreted versus compiled](#interpreted-versus-compiled)
    - [Streaming pipes](#streaming-pipes)
    - [Signal handling](#signal-handling)
  - [Part VIII. Modules](#part-viii-modules)
    - [Modules (`Pull`)](#modules-pull)
      - [What a module carries](#what-a-module-carries)
      - [Books and modules](#books-and-modules)
    - [Books, matrices, and foreign source](#books-matrices-and-foreign-source)
  - [Part IX. Compiling](#part-ix-compiling)
    - [Compiling to a native binary](#compiling-to-a-native-binary)
      - [What you get](#what-you-get)
      - [Where the two differ](#where-the-two-differ)
      - [Platform notes](#platform-notes)

---

## Part I. Basics

### Statements

| Syntax | Meaning |
|---|---|
| `State expr.` | Print a value |
| `Define name as expr.` | Declare a variable (error if already defined) |
| `Define the <type> name as expr.` | Declare it with an explicit type |
| `name becomes expr.` | Reassign a variable (error if not declared). Its type may be said: `The number total becomes 5.` |
| `Increment name by expr.` | Add to it in place — `name becomes name + expr` |
| `Decrement name by expr.` | Subtract from it in place |

```cufet-fragment
Increment i by 1.                              ← the i becomes i + 1
Increment one's tally by 3.                    ← a field, from inside a method
Increment total by item at (rr, cc) of board.  ← the amount is any expression
```

`Increment` and `Decrement` take a name or a possessive chain, and numbers only; a series grows with `Insert`.

The articles `a`, `an` and `the` can almost always be left out: `Define the total as 0.` is `Define total as 0.` The exception is a field that could be positional, where `the` says a name follows:

```cufet
Define object point with (text, number).            ← positional: type only
Define object card  with (the text suit).           ← named: the + type + name

Define p as a new point { "origin", 5 }.            ← positional values
Define c as a new card  { the suit "hearts" }.      ← named values

Define r as a record with ("hatchback", the make "Honda").   ← both at once
```

Without `the`, `make "Honda"` would be two positional values. So `{ the suit suit }` reads as `the`, the field `suit`, then the variable `suit`.

Keywords are the same in any case (`Cast`, `cast`, `CAST`); names are not.

#### Explicit types

A type may come between the article and the name:

```cufet
Define the text name as "Nathan".
Define the (number or text) x as 42.
The x becomes "hello".                     ← fine: x holds either
```

Without one, a name's type is that of its first value, so `Define x as 42.` makes a number. With one, the value only has to fit the type, which is the only way to make a union-typed name. A value that does not fit is refused.

The type may be said again where the name is changed, and in a `For each`, where it says what each thing is:

```cufet
Define scores as a series with (92, 85).
Define total as 0.
For each number score in scores, repeat:
    The number total becomes total + score.
Done.
```

It changes nothing there, and has to be the type the name has. Anywhere else a name is only its name: `State the number total.` is refused, and told to write `total`.

---

### Identifiers

- A name starts with a lowercase letter, and may have dashes inside: `receipt-total`. A word starting with a capital is always a keyword.
- `a - b` subtracts; `a-b` is one name.
- `a`, `an` and `the` cannot be names.

### Comments

`//` runs to the end of the line, and `/* … */` is a block:

```cufet
// this is a comment

Define x as 5.   // inline comment after a statement

/* a longer comment
   spanning multiple
   lines */
Define y as 10.
```

- **Block comments nest**, unlike C's, so a block that already holds comments can be commented out whole.
- A `/*` inside a `//` comment, and comment markers inside a text, are just text: `State "http://example.com".` prints the whole address.
- `6/2` still divides.
- A `/*` that never closes is refused, naming the line the outermost one opened on.

---

### Constants

`permanently` at the end of a `Define` fixes the name and everything it holds: `becomes` and `Increment` are refused on it, and so is any change to what it holds.

```cufet
Define max-retries as 3 permanently.
Define greeting as "Hello!" permanently.
```

**A top-level constant can be read inside functions and methods**, as ordinary top-level data cannot:

```cufet-refused
Define max-retries as 3 permanently.
Define counter as 3.

Bind number to budget:
    Return max-retries * 2.     ← fine
Done.

Bind number to wrong:
    Return counter * 2.         ← refused: top-level data is not visible
Done.
```

A constant made inside `Pull a rabbit.` or `Pull a book on …` is shared the same way, and can be read after the block's `Done.`. Calling a function before the line that gives a constant its value stops the program.

```cufet
Pull a rabbit.
    Define suits as a series of text with ("clubs", "hearts") permanently.
Done.
Bind number to suit-count:
    Return the number of suits.
Done.
State cast suit-count.
```
```output
2
```

Inserting into a permanent series, setting an entry of a permanent map or a field of a permanent object, and casting a method that changes the object are all refused:

```cufet-refused
Define suits as a series of text with ("clubs", "hearts") permanently.
Insert "spades" into suits.     ← refused: what a permanent name holds can't change
```

A permanent value handed on, to another name, a function or a loop, is a copy, and the copy can change. Only looking at it, as `item 1 of suits` or `the number of suits` do, copies nothing.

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

A channel can be permanent and is still sent through. A stash can't be permanent.

---

### Arithmetic

Standard `+ - * / %` with `()` and conventional precedence. Unary `-` supported. Uses `decimal` — no floating-point surprises.

`%` is modulo (remainder). Binary `-` requires surrounding whitespace to distinguish it from a dash inside an identifier: `a - b` is subtraction, `a-b` is one identifier.

Results print in their minimal form regardless of scale picked up along the way — `1.5 + 0.5` displays as `2`, not `2.0`.

A number literal can carry an **exponent**: `6.022e23`, `1E-9`, `2e+2`. It means exactly the number written out in full, so `1.5e3` is `1500`. The `e` counts only when a digit follows it (or a sign and then a digit), so `2 * e` still reads a name called `e`.

A number holds up to 28 places after the point and 29 digits in all. A literal with **more places than that rounds**, to the nearest, half to even, so `1e-40` is `0`. A literal **larger** than the largest number, `79228162514264337593543950335` (about `7.9e28`), is refused. An exponent is notation, not range: `1e50` does not fit any better than its fifty-one digits would. Arithmetic whose **answer** is larger than that raises an exception, as division by zero does.

---

### Facts (boolean literals)

`true` and `false` are the two `fact` values. Comparisons, `and`, `or`, `not`, `contains`, `has a key for` and the like give facts too.

```
Define flag as true.
If result is false, State "failed".
Define b as (x > 5).
```

---

### Comparisons

Symbols and words both compare, giving a `fact`, and either works anywhere:

```cufet-fragment
State 3 > 1.              → true
If x < 10, State "small".
If x is not 3:
If x is greater than 10:
Define in-range as (x is 5 or more).
```

The symbols are `=`, `<`, `>`, `<=` and `>=`; the words are `is`, `is not`, `is greater than`, `is less than`, `is N or more` and `is N or less`. `=` only compares: setting is `becomes`.

---

### Logic

`and`, `or`, and `not` combine conditions. These are always words (no `&&`/`||`/`!`).

```cufet-fragment
If x is greater than 0 and x is less than 10, state "in range".
If x is 0 or x is 100, state "edge".
If not (x is 5), state "not five".
```

Conventional precedence: `not` binds tightest, then `and`, then `or`; all looser than comparisons. Evaluation short-circuits (`and` skips its right side if the left is false; `or` skips if the left is true).

---

## Part II. Control flow

### Conditionals

**Inline — comma, one statement, works anywhere:**
```cufet-fragment
If x is 1, state "one".

If x is 1, state "one". Otherwise, state "other".

If x is 1, state "one".
Otherwise if x is 2, state "two".
Otherwise, state "other".
```

**Block — colon, `Done.`-closed, any number of statements:**
```cufet-fragment
If x is 1:
    State "one".
    State "also one".
Done.

If x is 1, state "one".
Otherwise, state "other".
```

Comma after the condition → inline single statement. Colon after the condition → `Done.`-terminated block.

---

### Conditional values — `when` / `otherwise`

`If` chooses which statement runs; `when` chooses which value you get, inside an expression. Both halves are required:

```cufet-fragment
Define label as "item" when count is 1, otherwise "items".
Define fee as 0 when member is true, otherwise 25 permanently.
Define name as "one" when count is 1,
    otherwise "two" when count is 2,
    otherwise "many".
```

- It is how a `permanently` name gets a value that depends on a condition.
- Only the chosen side runs: a call in the other side does not happen.
- `when` binds looser than everything else, `but void is` included, so it always chooses between two whole values.
- Two sides of different types give a union. To make a mismatch an error instead, give the type: `Define the number fee as …`.
- One type and `void` give a voidable, so `but void is` works on it; several types and `void` give a union with a void case:

```cufet
Define flag as false.
Define found as void when flag is true, otherwise 3.
State found but void is 0.
```
```output
3
```

---

### `Judge` — handling every case

`Judge` acts on what a value **is**. The header says the subject once, and each arm finishes the sentence:

```cufet
Define the (number or text or fact) thing as 42.

Judge thing, where it is:
    A number, state "a number".
    A text, state "some text".
    A fact, state "a fact".
Done.
```
```output
a number
```

**Every case is handled.** Over a closed union, arms naming every case need no `Otherwise`, and a missing case is refused ("this judgment does not cover fact"). Anything else needs `Otherwise`:

```cufet-fragment
Judge thing, where it is:
    A number, state "a number".
    Otherwise, state "not a number".
Done.
```

**A voidable is its value or `void`**, so naming both covers it:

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

`void` names a type anywhere one is expected: `x is a void` tests for absence, and `(number or void)` is `voidable number`.

**`it` is the subject, narrowed to the arm's type**, so the arm can use it as that type. A grouped arm, `A number or a fact, …`, narrows only to the group. The subject may be any expression, which `If` cannot narrow:

```cufet-fragment
Judge item 1 of words, where it is:
    A text, state the length of it.        ← it is text here
    Otherwise, state "not text".
Done.
```

**An arm may name a value instead of a type**:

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

- A judgment on values always needs `Otherwise`, and narrows nothing, so it works on a subject that is not a union.
- An arm's value is a literal: a number, text, a bit pattern, `true` or `false`.
- One judgment cannot mix value arms and type arms.

**Arms** take a comma for one statement, or a colon and `Done.` for a block, as `If` does.

- Nothing may follow `Otherwise`.
- An arm that an earlier one already covers never runs; `cufet check` warns.
- A judgment whose arms all return counts as returning.
- An arm that means "do nothing" still has to say something: there is no empty statement.

---

### Loops

```cufet-fragment
While x is less than 10, repeat:
    The x becomes x + 1.
Done.

Repeat:
    The x becomes x + 1.
until x is 10 or more.
```

`Stop.` breaks the innermost loop. `Skip.` continues to the next iteration. Both are parse errors outside a loop.

#### For-each loops

```cufet-fragment
For each score in scores, repeat:
    State the score.
Done.
```

```cufet-fragment
For each in scores, repeat:
    State it.
Done.
```

The named form binds the current element to a new name. The bare-`it` form binds it to `it` — the innermost loop wins when nested. Both restore the previous binding when the loop exits.

Mutating the series being iterated is a runtime error. Use `While` with an index if you need to change the series as you go.

`Stop.` and `Skip.` work the same as in `While` loops.

---

### Stashes (`Bury` and `unbury`)

A function can stop partway, hand one value out, and carry on from the same line when the next is asked for. A rabbit does the burying: `Have <rabbit> bury <value>.` pauses, and `unbury` resumes. A burying function takes the rabbit as a parameter:

```cufet
Bind number to counting-up, given (the rabbit helper, the number first-value):
    Define next as first-value.
    Repeat:
        Have helper bury next.
        The next becomes next + 1.
    Until false.
Done.

Pull a rabbit as hopper.
    Define counter as cast counting-up on (hopper, 3).
    State unbury counter.       // 3
    State unbury counter.       // 4
    State unbury counter.       // 5
Done.
```

- A function that contains a `bury` gives back a `stash of` its declared type when cast. Its declared type is what it buries, and it has no `Return`.
- There is no bare `Bury x.`: a rabbit always does it.
- `unbury <stash>` gives a `voidable T`. Once the function has reached its end it is `void`, and stays `void`.
- Each cast makes its own stash, with its own place.
- A stash is not a collection: it cannot be counted, indexed or read twice. That is why `counting-up` may go on for ever.

**`For each` takes everything left**, until the stash is spent. The loop's name holds a plain value, not a voidable one. Over an endless stash, `Stop` ends it:

```cufet-fragment
Define counter as cast counting-up on (hopper, 3).
For each value in counter, repeat:
    If value is greater than 5:
        Stop.
    Done.
    State value.
Done.
```

`If`, `While`, `Repeat until`, `For each`, `Stop` and `Skip` all work inside a burying body, and every local survives a resumption. A `For each` over one stash inside a burying body hands its values on (delegation).

#### What a burying body cannot do yet

Each of these is refused when the program is checked.

| Shape | Instead |
| --- | --- |
| `Bury` in the `Otherwise` of a judgment whose arms name types, over a subject that is not a union | Make the subject a closed union, so the leftover cases have names. A judgment whose arms name values is fine. |
| A `Judge` inside another, in a burying body | Give the inner subject a name of its own. |
| `Bury` inside `Try to` or a rabbit block | — |
| `Bury` inside `For each` over a map | Loop over a series. |
| `Define a shadow` anywhere in the body | — |
| A `bury` inside a lambda | Give the body a name. |
| One name with two types in the body | Use two names. |

#### A stash is a value

A `stash of T` goes wherever a value does: a name, a parameter, an item of a series, a field of an object.

```cufet-fragment
Bind void to take-three, given (the stash of number source, the text label):
    Define taken as 0.
    While taken is less than 3, repeat:
        State label joined to ": " joined to ((unbury source but void is 0) converted to text).
        The taken becomes taken + 1.
    Done.
Done.

Define many as a series of stash of number.
Insert (cast counting-up on (hopper, 1))   into many.
Insert (cast counting-up on (hopper, 10))  into many.
For each one-stash in many, repeat: State unbury one-stash. Done.   // 1, 10
For each one-stash in many, repeat: State unbury one-stash. Done.   // 2, 11
```

A `bury` inside a type test or a judgment keeps its narrowing when it resumes:

```cufet
Bind number to sizes, given (the rabbit helper, the series of (number or text) items):
    For each thing in items, repeat:
        Judge thing, where it is:
            A number, have helper bury it + 100.
            A text, have helper bury the length of it.
        Done.
    Done.
Done.
```

#### A method can bury

A method buries as a function does, and reads its own object through `one`, so each object's stash starts from what that object holds:

```cufet
Define object ticker with (the number first-beat):
    Bind number to ticks, given (the rabbit helper):
        Define next as one's first-beat.
        Repeat:
            Have helper bury next.
            The next becomes next + 1.
        Until false.
    Done.
Done.

Pull a rabbit as hopper.
    Define low  as a new ticker { the first-beat 1 }.
    Define high as a new ticker { the first-beat 100 }.
    Define low-beats  as cast ticks on (low, hopper).
    Define high-beats as cast ticks on (high, hopper).
    State unbury low-beats.     // 1
    State unbury high-beats.    // 100
    State unbury low-beats.     // 2
Done.
```

A method written with `unto` buries the same way. Two types may each have a method of one name, one burying and one not.

#### Where a stash is buried

**A stash lives in the region of the rabbit that buried it, and is gone with it.** It can be unburied, passed inward and kept in a series inside that rabbit's block; carrying it out of the block and unburying it later is refused:

```cufet-fragment
Pull a rabbit as hopper.
    Define counter as cast counting-up on (hopper, 1).
    State unbury counter.                  // 1
    Cast take-three on (counter, "passed").  // handed inward — fine
Done.
```

---

### Scope

Every block ending in `Done.` is a scope: what is defined inside it does not exist outside. A block can read and change the names around it.

```cufet
Define x as 10.
If x is greater than 5, x becomes 20.         ← changes the outer x
State x.                                      → 20
```

```cufet-refused
Define x as 10.
If x is greater than 5, define y as 99.       ← y lives only inside this block
State y.                                      ← refused: y isn't defined here
```

**Defining a name that already exists outside the block is refused**, unless you say `a shadow`; and `a shadow` with nothing to hide is refused too:

```cufet
Define x as 10.
If x is greater than 5:
    Define a shadow x as 99.    ← exists only inside this block
    State x.                    → 99
Done.
State x.                        → 10
```

A `For each` name, and `the failure` or `the exception` in a handler, belong to their block, even when an outer name is the same:

```cufet
Define n as 7.
For each n in range 1 to 3, repeat:
    State n.              ← 1, 2, 3
Done.
State n.                  → 7
```

---

## Part III. Data

### Text

`+` does not join text, and nothing becomes text without being asked.

**Joining**, `joined to`:
```cufet-fragment
Define greeting as "hello" joined to " world".          → "hello world"
Define full-name as first joined to " " joined to last.
```
Both sides must be text.

**Converting to text**, `converted to text`:
```cufet-fragment
State "Player: " joined to score converted to text.     → "Player: 95"
```
It takes a number, fact, bits, a chase, or a series of those or of texts, but not of chases (a series becomes what `State` prints, `(1, 2, 3)`). It binds tighter than `joined to`, and to the result of a named access: `the value of person converted to text` converts the value.

**Interpolation**, `{…}` inside a text literal, holds any expression and converts its value for you:

```cufet
Define who as "world".
Define count as 3.
State "hello {who}, {count} times".
```
```output
hello world, 3 times
```

```cufet-fragment
State "arithmetic: {count * 2 + 1}".          → arithmetic: 7
State "an element: {item 2 of parts}".
State "even a nested string: {"inner {who}"}".
```

- A hole takes what `converted to text` takes. That is narrower than `State`: a record, an object, a map, a set, a matrix or a union prints, but cannot go in a hole. Put a field there instead, `{plan's row}`, or a failure's message, `{the message of the failure}`.
- `\{` and `\}` write a literal brace. An empty hole, `{}`, is refused.
- It works anywhere a text does, not only in `State`: `"logs/{who}.txt"`.

**Verbatim text**, `<<…>>`, interprets nothing: no escapes, no holes. It is for text full of `"`, `{` and `\`, such as JSON, regular expressions and Windows paths:

```cufet
State <<C:\Users\me>>.
State <<{"name": "x"}>>.
State <<^\d{3}-\d{4}$>>.
```
```output
C:\Users\me
{"name": "x"}
^\d{3}-\d{4}$
```

- It is ordinary text, and everything in this section works on it.
- `<<` and `>>` nest, so text containing them can be wrapped: `<<a <<b>> c>>` is `a <<b>> c`.
- It may run across lines. A line break in any literal is one `\n`, whatever the file's line endings, so a CRLF checkout means the same program.
- Text ending in `>` needs the quoted form: `<<a>>>` closes at the first `>>`.

**Length**, `the length of "hello"`, is 5.

**What a character is.** Every length and position here counts Unicode code points, on both backends: `the length of "héllo"` is 5 and `the length of "👍"` is 1. An `é` written as `e` plus a combining accent counts as 2.

**Converting text to a number**, `converted to number`, gives a `voidable number`, since the text may not be one:
```cufet
Define n as "42" converted to number.
If n is not void, state n.                                 → 42
Otherwise, state "not a number".

Define m as ("abc" converted to number but void is 0).     → 0
```
A text that may be void converts too, and void gives void.

After trimming spaces, it must look like a Cufet number: digits, an optional leading `-`, an optional fraction and an optional exponent (`"1.24E-16"`). Anything else, or a number too large, is void. Too many places rounds, as the same literal would.

**Splitting**, `split by`, gives a `series of text`:
```cufet
Define parts as "a,b,c" split by ",".          → "a", "b", "c"
For each part in "alice:bob:carol" split by ":", repeat:
    State part.
Done.
```
Nothing is collapsed: `"a,,b" split by ","` is `"a", "", "b"`, and a text without the delimiter is one item. `split by ""` is refused.

**Searching:**
```cufet
If "hello" contains "ell", state "yes".                      → yes
If "notes.cufe" ends with ".cufe", state "a Cufet file".     → a Cufet file
If "error: no file" starts with "warn", state "a warning".   → (nothing)
Define p as the position of "ell" in "hello".                → 2
Define q as the position of "z" in "hello".                  → void
```
`the position of` counts from 1, and is void when the text is not there.

**Part of a text**, counting from 1 and including both ends:
```cufet
State the characters from 2 to 4 of "hello".         → "ell"
State the first 3 characters of "hello".             → "hel"
State the last 3 characters of "hello".              → "llo"
State the characters from 3 to the end of "hello".   → "llo"
```
- Past the end is cut short: `the characters from 2 to 99 of "hi"` is `"i"`.
- A range that runs backwards, or `the first 0 characters`, is `""`.
- A position of 0 or less is refused, when the program is checked if it is written out, and where it runs otherwise.

**Replacing**, every occurrence:
```cufet
Define s as replace "a" with "X" in "banana".         → "bXnXnX"
Define deleted as replace "x" with "" in "axbx".       → "ab"
```
Replacing with `""` deletes; replacing `""` is refused.

**Case and trimming:**
```cufet
State "Hello" in uppercase.        → "HELLO"
State "ΑΣΠΙΔΑ" in lowercase.       → "ασπιδα"
State " hello " trimmed.           → "hello"
```
- Case uses the same Unicode rules on both backends, with no locale. One character always becomes one: `ß` stays `ß`, and the Turkish `ı` and `İ` are left alone.
- `trimmed` strips spaces, tabs and newlines from both ends. These chain: `raw trimmed in uppercase`.

**Character classes**, `is alphabetic`, `is numeric`, `is whitespace`, and each with `is not`:
```cufet
State "héllo" is alphabetic.       → true
State "2026" is numeric.           → true
State " \t" is whitespace.         → true
State "a1" is alphabetic.          → false
State "" is numeric.               → false
```
- Every character must be in the class, and empty text is in none.
- Alphabetic is a letter in any script (`中` is one). Numeric is a decimal digit in any script (`٣` is one, `½` is not), so `"1.5"` and `"-3"` are not numeric.
- `alphabetic`, `numeric` and `whitespace` are reserved words.

**Code point**, `the code point of "A"`, is 65. The text must be exactly one character, or the program stops where it runs.

---

### Range

`range <start> to <end>` is the `series of number` from start to end, both included. It is how Cufet counts: there is no separate counting loop.

```cufet
For each n in range 1 to 100, repeat:
    State n.
Done.

Define hundred as range 1 to 100.        ← anywhere a series goes
```

- An end below the start gives an empty series, so `range 1 to the number of xs` is right for an empty `xs`. Written out with both ends as numbers, such as `range 100 to 1`, it is refused.
- To count down, reverse it: `(range 1 to 100) sorted in reverse`, with the brackets.

**`counting by <step>`** changes the step from 1:
```cufet
For each n in range 1 to 10 counting by 2, repeat:
    State n.
Done.                                       → 1, 3, 5, 7, 9

Define halves as range 1 to 2 counting by 0.5.    → 1, 1.5, 2
```

- The step is positive, and a range only counts up.
- The end is included only if a step lands on it.
- A step of 0 or less is refused, when the program is checked if it is written out, and where it runs otherwise.

---

### Series (collections)

A series is an ordered list of one type, and is shared, not copied, when stored.

```cufet-fragment
Define scores as a series with (90, 85, 70).
Define tags   as a series of text with ("sedan", "coupe").
Define fleet  as a series of records like (the text make, the number year).   ← empty
```

The type is worked out from the items; an empty series says it after `of`.

```cufet-fragment
State the first of scores.                    ← also: the third of, the last of
State item n of scores.                       ← n is any expression
State the number of scores.

Insert 100 into scores.                       ← at the end
Insert 100 into the start of scores.
Insert 100 after item n of scores.
Remove the first item from scores.            ← by position
Remove 85 from scores.                        ← the first item equal to it
The item n of scores becomes 100.
```

A position is a number: anything else is refused, and so is one that might be void. A position past the end is an error where it runs.

---

### Maps

A map holds values of one type under keys of one type, and is shared, like a series.

```cufet-fragment
Define ages as a map with ("alice" : 30, "bob" : 25).           ← types worked out
Define ages as a map from text to number with ("alice" : 30).   ← types given
Define ages as a map from text to number.                       ← empty
```

`with ()` may be left off once the types are given; `a map.` alone is refused, since nothing says its types.

**Reading** gives a `voidable` value, since the key may be missing. Name it, check it, use it:
```cufet-fragment
Define alice-age as the entry for "alice" in ages.        ← or: from ages, the entry for "alice"
If alice-age is not void, state alice-age.
Otherwise, state "Sorry, no entry.".
```

**Changing, removing and counting:**
```cufet-fragment
In ages, the entry for "alice" becomes 30.
Remove "alice" from ages.
State the size of ages.
If ages has a key for "alice", state "still there".
```

**Iterating** gives each entry as a `mapping`, in the order its key was first added; a removed key leaves the rest in order, and a new one goes on the end:
```cufet-fragment
For each mapping in ages, repeat:
    State the key of mapping.
    State the value of mapping.
Done.
```

**Keys** may be a number, text, a fact, bits, a record of those (as deep as you like), or a voidable or closed union of them:

```cufet
Define grid as a map from record like (number, number) to text.
In grid, the entry for a record with (2, 3) becomes "treasure".
State the entry for a record with (2, 3) in grid.               ← "treasure"
```

- A record key is compared by its contents, in any field order, and bits by value: `0xA` finds what `0b1010` stored.
- A series, map, object, matrix, open union, or record holding one cannot be a key, because it could be changed after being used as one.
- A record shape on its own is written `record like (…)`. `with` is the form that carries a name: `given (the record spot with (number, number))`.

**A map's values may be voidable** (`a map from text to voidable number`). A lookup is still one voidable, so `void` may mean the key is missing or its value is void; `has a key for` tells them apart, and `has an entry for` is true only when the value is not void.

---

### Records

A record bundles fields, named or by position, with no type name: two records with the same fields are the same type.

```cufet
Define car as a record with ("hatchback", the make "Honda", the year 2021).
```

Fields by position come first, named ones (with `the`) after.

```cufet-fragment
State the first of car.             ← by position: "hatchback"
State the make of car.              ← by name: "Honda"
State car's make.                   ← the same field
State the make of the spare of car. ← nested
The make of car becomes "Toyota".
The first of car becomes "coupe".
```

- A field can only be set to its own type.
- `car's make becomes "Toyota".` sets a field too. A field named `first` is reached as `car's first`, since `the first of car` is a position.
- A record is copied when stored: `Define truck as car.` makes a separate record.
- Two records are equal when every field is, named fields by name and the rest by position. Records of different shapes cannot be compared.

**A position held in a name**, `item n of car`, is only known when the program runs. Reading it gives the type every positional field has, or their union, narrowed like any other:

```cufet
Define pair as a record with ("a", 2).
For each n in a series of number with (1, 2), repeat:
    Define v as item n of pair.
    If v is a number, state v + 1.
    If v is a text, state v joined to "!".
Done.
```
```output
a!
3
```

Setting one is refused unless the value fits every positional field: `The item n of pair becomes "b".` is refused. A position out of range stops the program where it runs. The same holds for an object's positional fields.

**A record type** is written `record like (…)` on its own, or `record <name> with (…)` with a name:
```cufet
Bind text to make-of, given (the record vehicle with (text, the text make)):
    Return the make of vehicle.
Done.

Define inventory as a series of records like (the text make, the number year).
Insert a record with (the make "Ford", the year 2022) into inventory.
```

A series given records works out their shape; an empty one says it with `like (…)`. `Insert` checks each record fits.

---

### Catalog and atlas (heterogeneous collections)

A **catalog** is a series of a union, and an **atlas** a map whose values are a union. Each is closed, listing its types, or open, taking any:

```cufet-fragment
Define items as a catalog of (number or text) with (42, "hello").
Define open-items as a catalog with (42, "hello", (1 = 1)).
Define mp as an atlas from text to (number or text) with ("x" : 42, "y" : "hello").
Define anything as an atlas.                     ← text keys, any value
```

- Everything a series or map does, they do. A value outside a closed one's types is refused.
- An item read from one is a union, narrowed before it is used as one type; an atlas lookup is a voidable union:

```cufet-fragment
Define v as the entry for "x" in mp.   ← voidable (number or text)
If v is not void:
    If v is a number, state v + 1.
Done.
```

---

### Bit patterns (`bits`)

**A bit pattern is not a quantity.** `0o755` is three permission triples, not seven hundred and fifty-five, so `bits` is its own type, and bitwise operations work on it and not on `number`.

#### Writing one

```cufet
Define mask as 0xFF.    // hex
Define flag as 0b1010.  // binary
Define mode as 0o755.   // octal
```

- `_` groups digits and is dropped: `0xDE_AD_BE_EF`. It is allowed only in these bases.
- `0755` is a decimal number; octal must say `0o`.
- A value prints in the base it was written in, with hex digits in uppercase.

#### Width comes from the digit count

Unlike most languages, the digits are the width:

```cufet
State 0xF.    // 0xF    — 4 bits
State 0x0F.   // 0x0F   — 8 bits
State 0x000F. // 0x000F — 16 bits
```

They are equal, since equality is on the value, but print differently, and the width is what `not` flips within. The most is 64 bits.

#### Gates

`and`, `or`, `xor` and `not` work on a `fact` and on `bits`:

```cufet
State 0xFF and 0x0F.       // 0x0F  — mask
State 0xF0 or 0x0F.        // 0xFF  — set
State 0b1100 xor 0b1010.   // 0b0110
State not 0xFF.            // 0x00
Define flags as 0b1111.
State flags and not 0b0100. // 0b1011  — clear a bit
```

- `and` binds tighter than `xor`, and `xor` than `or`.
- Gates refuse numbers: `5 and 3` and `not 5` are refused. So does C's precedence slip, `a and b is c`, which is `bits and fact`.

#### The left operand decides how the result looks

```cufet
State 0xFF and 0b1010.   // 0x0A
State 0b1010 and 0xFF.   // 0b1010
```

The result takes the left operand's base and width, and widens when its value needs more room; it never truncates, and does not narrow again.

#### Arithmetic

`+ - * / %` and ordering work, with `/` as whole division: `0x07 / 0x02` is `0x03`. There is no unary minus. A result that cannot be held — below zero, or past 64 bits — raises an exception, as division by zero does.

#### Shifts

```cufet
State 0b0001 shifted left by 3.   // 0b1000
State 0xFF shifted right by 4.    // 0x0F
```

- The amount is a number, whole and not negative.
- A left shift widens so nothing is lost; a right shift drops the low bits.
- A shift widens only as far as the value grows. `0b0 shifted left by 2` is `0b0`, not `0b000`: write `0b0 at 3 bits` when the leading zeros matter.
- `left` and `right` are not reserved.

#### Crossing over

Nothing converts on its own:

```cufet
State 255 converted to hex.      // 0xFF
State 10 converted to binary.    // 0b1010
State 0xFF converted to number.  // 255
State 0xFF converted to text.    // "0xFF"
```

- `converted to number` always works, so it gives a plain number.
- A number converted to bits raises if it is not whole, is negative, or is past 2⁶⁴.
- To change a pattern's base, go through a number: `x converted to number converted to binary`.
- `hex`, `binary` and `octal` are not reserved.

#### Storing one

`bits` goes anywhere a value does — a field, a series, a map, a voidable, a union, a channel:

```cufet
Pull a book on collections.
    Define object flagset with (the text name, the bits mask).

    Define modes as a series of flagset with (
        a new flagset { the name "read", the mask 0b100 },
        a new flagset { the name "write", the mask 0b010 }).

    Define by-name as a map from text to bits with ("exec" : 0b001).

    For each mode in modes, repeat:
        State "{mode's name} = {mode's mask}".
    Done.
    State the entry for "exec" in by-name but void is 0b0.
Done.
```
```
read = 0b100
write = 0b010
0b001
```

**A width is data.** `the width of` reads it, and `at … bits` sets it; widening always works, and narrowing is refused when it would drop a set bit:

```cufet
State the width of 0x0F.
State 0b0 at 3 bits.
State 0b00000001 at 2 bits.
```
```output
8
0b000
0b01
```

[`examples/systems/permissions.cufe`](../examples/systems/permissions.cufe) is a worked Unix-permissions program.

---

## Part IV. Objects and functions

### Objects

An object is a named type with fields and methods. A record is identified by its shape; an object by its name.

```cufet
Define object vehicle with (the text make, the number year):
    Bind void to describe:
        State one's make.
    Done.
Done.
```

Inside a method, `one` is the object it was called on (`one's make`).

An object with no fields drops `with ()`, and one with nothing to set drops the `{ }`. A closed union of such objects is an enumeration, and `Judge` checks that every case is handled:

```cufet
Define object red.
Define object green.
Define object blue.

Bind text to name-of, given (the (red or green or blue) light):
    Judge light, where it is:
        A red, return "red".
        A green, return "green".
        A blue, return "blue".
    Done.
Done.

State cast name-of on (a new green).
```
```output
green
```

**Making, reading and calling:**
```cufet-fragment
Define car as a new vehicle { the make "Honda", the year 2021 }.
State car's make.                       ← or: the make of car
The year of car becomes 2022.
Cast describe on car.                   ← or: Cast car's describe.
Cast steer on (car, 90).                ← or: Cast car's steer on (90).
```

- A method is called like a function, with the object as its first argument.
- `the first of` reaches a positional field, one declared without a name (`with (text, the number year)`). `vehicle` has none, so `the first of car` is refused.
- Objects are values: assigning one copies it. Inside a method, `one's year becomes …` changes the object the method was called on.
- Two objects with the same fields and different names are different types.
- Two objects are equal when they are the same type and every field is equal, including embedded ones. Objects of different types cannot be compared.

**Leaving a blank.** A definition can leave a type to be filled in later, named after `of`:

```cufet
Define object stack of element with (the series of element items):
    Bind void to push, given (the element value):
        Insert value into one's items.
    Done.
Done.

Define counts as a new stack of number { the items a series of number }.
Define names  as a new stack of text   { the items a series of text }.

Cast push on (counts, 5).
Cast push on (names, "alice").
State the first of names's items.        → "alice"
```

- Each filling is its own type: `counts` holds numbers, `names` text, and neither takes the other's.
- There may be several blanks, each named: `Define object pair of left-thing of right-thing with (…)`, made as `a new pair of number of text { … }`.
- `a stack` on its own is refused: it does not say what it holds.

**A function can leave a blank too.** A type name that names nothing, used at least twice in the signature, is a blank, filled in from what the call passes:

```cufet
Bind series of element to first-two, given (the series of element xs):
    Define out as a series of element.
    Insert the first of xs into out.
    Insert item 2 of xs into out.
    Return out.
Done.

Define nums as a series of number with (1, 2, 3).
Define words as a series of text with ("a", "b", "c").

State the number of (cast first-two on (nums)).      → 2
State the first of (cast first-two on (words)).      → "a"
```

A name used once is a misspelled type, not a blank. A blank must appear in something passed in, and means one type throughout a call.

**A field may hold a function**, written as a function-typed parameter is: the return type, `function`, the field's name, then `given (…)`:
```cufet
Define object box with (the number function twice given (a number), the void function log).

Define b as a new box {
    the twice a function given (the number x): Return x * 2. Done,
    the log   a function: State "logged". Done
}.

Define t as the twice of b.
State cast t on (6).                    → 12
```
`void` is allowed there as the return type, but not as a field's type on its own.

**A read-only field** has `permanently` after its name. It is set when the object is made and never changes after, and neither does what it holds, even inside the object's own methods, through a setter, or through an embedding. What it holds, handed on, is a copy:
```cufet-refused
Define object user with (the text id permanently, the text name).

Define alice as a new user { the id "u-1", the name "Alice" }.
The alice's name becomes "Alicia".      ← fine, name is an ordinary field
The alice's id becomes "u-2".           ← refused, id is permanent
```

**A field with a default**, `with default <value>`, may be left out when an object is made:

```cufet
Define object person with (
    the text name,
    the number age with default 0,
    the text city with default "nowhere").

Define ada as a new person { the name "Ada", the age 36, the city "London" }.
Define bo  as a new person { the name "Bo" }.
State "{ada's name}, {ada's age}, {ada's city}".
State "{bo's name}, {bo's age}, {bo's city}".
```
```output
Ada, 36, London
Bo, 0, nowhere
```

A field without a default must still be given. A default of the wrong type is refused where the object is defined.

⚠ The default is worked out again for each object made, so a default that builds something gives each object its own:

```cufet
Define object basket with (
    the text label,
    the series of number items with default a series of number).

Define one-basket as a new basket { the label "a" }.
Define two-basket as a new basket { the label "b" }.
Insert 7 into one-basket's items.
State "{the number of one-basket's items} / {the number of two-basket's items}".
```
```output
1 / 0
```

#### Embedding (composition)

An object can embed another, and its fields and methods are reached through it:

```cufet-fragment
Define object customer with (the number balance) and as a person.

Define alice as a new customer { the balance 100, the name "Alice", the age 30 }.
State the name of customer.             ← the embedded person's name
Cast greet on customer.                 ← the embedded person's method
```

- Making one takes its own fields and the embedded ones together, in one `{ … }`.
- An object with no fields of its own starts with `as`: `Define object regular as a person.`
- A name in both is refused; reach the embedded one as `the name of the person of customer`.
- It is not subtyping: a `customer` is not accepted where a `person` is.

#### Interfaces (polymorphism)

An interface is a set of methods an object must have:

```cufet
Define interface driver for {
    The void function steer, given (the number angle),
    The void function brake,
    The void function accelerate, given (the number amount)
}.
```

A single-method interface may drop the braces:
```cufet
Define interface greeter for the void function greet, given (the text name).
```

An object says it conforms, and the checker holds it to that. A parameter typed by an interface takes any object that conforms:
```cufet-fragment
Define object street-racer with (the text name) and driver.

Bind void to take-lap, given (the driver racer):
    Cast steer on (racer, 90).
    Cast accelerate on (racer, 100).
Done.
```

An object with no fields says it with `with`, and `and` joins on anything more: `Define object robot-driver with driver.`, `Define object robot-driver with driver and greeter.`

An interface is a parameter type only, not subtyping: no object becomes a kind of another.

**Default methods.** `unto <interface>` gives a method a body that every conforming object gets, unless it writes its own:

```cufet
Define interface shape for {
    The number function area,
    The text function describe
}.

Bind text to describe unto shape:                  ← every conformer gets this
    Return "area {(cast area on one) converted to text}".
Done.

Define object square with (the number side) and shape.
Bind number to area unto square:
    Return one's side * one's side.
Done.

State cast describe on (a new square { the side 5 }).   → "area 25"
```

- Inside a default, `one` is the conforming object, so it reaches that object's own fields and methods. A method is reached by calling it: `cast area on one`, not `one's area`.
- An object's own method, written in it, `unto` it or embedded, beats the default.
- Two interfaces giving one object the same default is refused, unless the object writes its own.
- An interface cannot conform to another.

#### Methods defined outside the object body (`unto`)

`unto <type>` attaches a method to an object from anywhere in the file, before or after its definition. It is the same as a method written inside:

```cufet
Define object person with (the text name, the number age).

Bind void to greet unto person:
    State "Hi, I'm " joined to one's name.
Done.

Bind number to birthday unto person:
    One's age becomes one's age + 1.
    Return one's age.
Done.
```

- `unto <type>` comes right after the name: `Bind void to steer unto racer, given (the number angle): … Done.`
- Only your own object types and interfaces take one; `unto` an undefined name is refused.
- One object cannot have two methods of the same name, wherever they are written. Different objects can.
- On a definition with a blank, `unto stack` gives the method to every filling, written against the blank, and `unto stack of number` gives it to that filling alone, written against the real type:

  ```cufet
  Define object stack of element with (the series of element items).

  Bind number to counted unto stack:              ← every filling gets this
      Return the number of one's items.
  Done.

  Bind number to total unto stack of number:      ← only a stack of number
      Define the sum as 0.
      For each item in one's items, repeat:
          The sum becomes the sum + item.
      Done.
      Return the sum.
  Done.
  ```

  A filling cannot redeclare a method its template already gives it.

#### Getters and setters

A **getter** is a computed property, read like a field:

```cufet-fragment
Define object circle with (the number radius):
    Get area as number:
        Return one's radius * one's radius * 3.14159.
    Done.
Done.

State circle's area.         ← or: the area of circle
```

A **setter** runs when a property is set:

```cufet-fragment
Define object temp-sensor with (the number celsius):
    Set display given (the number v):
        One's celsius becomes v.
    Done.
Done.

The display of sensor becomes 100.    ← runs the setter
```

- Outside the object body: `Get <name> unto <type> as <type>:` and `Set <name> unto <type> given (…):`.
- A getter must give back a value, cannot share a name with a field, and cannot fail.
- A getter may change its object. One that does cannot be read from something permanent, nor in a task from an object made outside it, as with a method.
- A setter cannot fail either. It may clamp, convert or ignore a value; a value that must be refused is refused by the caller first.
- Inside a setter, `one's <its name> becomes X` writes the stored field directly, without running the setter again.

A getter and a setter of the same name make a property you can read and write, which need not be stored anywhere:

```cufet
Define object temp-sensor with (the number celsius):
    Get fahrenheit as number:
        Return one's celsius * 1.8 + 32.
    Done.
    Set fahrenheit given (the number f):
        One's celsius becomes (f - 32) / 1.8.
    Done.
Done.

Define sensor as a new temp-sensor { the celsius 100 }.
State sensor's fahrenheit.             ← 212, computed by the getter

The fahrenheit of sensor becomes 32.   ← runs the setter
State sensor's celsius.                ← 0, written through
State sensor's fahrenheit.             ← 32, read back
```

#### Named makers

A named maker is a function that builds an object, declared with `making a <type>`:

```cufet-fragment
Define object point with (the number x, the number y).

Bind making a point to origin:
    Return a new point { the x 0, the y 0 }.
Done.

Bind making a point or failure to from-pair, given (the text s):
    Define parts as s split by ",".
    If the number of parts is not 2, return a failure "expected x,y".
    Define x as item 1 of parts converted to number.
    Define y as item 2 of parts converted to number.
    If x is void or y is void, return a failure "non-numeric coordinates".
    Return a new point { the x x, the y y }.
Done.

Define origin-pt as cast origin.
Define p as cast from-pair on ("3,4").
```

It is called like any function, may be fallible (`making a <type> or failure`), and a type may have several. `a new point { … }` still works.

#### Unmakers

An unmaker runs when a **name** holding the object goes out of scope, at the `Done.` of the block it was defined in:

```cufet-fragment
Bind unmaking a conn to disconnect:
    State "closing " joined to one's host.
    Cast close on one.
Done.

If 1 is 1:
    Define db as cast open-conn on ("localhost").
    Cast query on (db, "SELECT 1").
Done.                              ← the unmaker runs here
```

- `Bind unmaking a <type> to <name>: … Done.` is written at the top level, takes no parameters, and there is one per type.
- It cannot fail. Cleanup that can fail belongs in a method called before the block ends.
- Several in one block run newest first.
- Every way out of the block runs them: its `Done.`, `Stop.`, `return`, an exception caught further out, and one that ends the program.
- A task body is a block: what it defines is unmade at its `Done.`, whether it finishes or faults.
- `one` is the object being unmade.
- Unmake what you opened, not what you were given: closing a resource passed in from outside closes it twice.
- ⚠ **A function's or method's own body is not a block, and nor is the program's top level.** What they define directly is never unmade, so a function that opens a resource and lets it go leaks it. Put the definition in an `If`, a loop or a rabbit, and it is unmade at that `Done.`. DESIGN, *Objects: lifetime and accessors*, says why.
- ⚠ **It belongs to the name, not to the object, so it may run more than once.** `Define copy as original.` makes two names and runs it twice. A value given back out of its block is unmade on the way out and handed over anyway. An object with no name of its own (a temporary, an item of a series, a field) is never unmade. So an unmaker should be safe to repeat — logging, flushing, setting a flag — and a release that is not, such as closing a file or a lock, belongs in a method called where you can see it.

---

#### Recursive shapes

An object cannot hold its own type by value, even through `voidable`, a record or a catalog case: its fields are stored inline, so it would have no end. This is refused:

```cufet-refused
Define object node with (the text label, the voidable node next).
```

Hold the children in a series instead. A series is a reference, so the type closes:

```cufet
Define object node with (the text label, the series of node children).
```

A tree evaluating `2 + 3 * 4`, from [`examples/structures/arbtree.cufe`](../examples/structures/arbtree.cufe):

```cufet
Define object expr with (the text kind, the number value, the series of expr kids).

Bind number to eval, given (the expr e):
    If the kind of e is "num", return the value of e.
    Define lv as Cast eval on (item 1 of the kids of e).
    Define rv as Cast eval on (item 2 of the kids of e).
    If the kind of e is "add", return lv + rv.
    If the kind of e is "mul", return lv * rv.
    Return 0.
Done.

Define three as a new expr { the kind "num", the value 3, the kids a series of expr }.
Define four  as a new expr { the kind "num", the value 4, the kids a series of expr }.
Define product as a new expr { the kind "mul", the value 0,
                               the kids a series of expr with (three, four) }.
```

- A leaf is a node with an empty series of children.
- `Insert kid into the children of parent.` adds a child later.
- ⚠ A child is stored as a copy. Changing `kid` after inserting it does not change the one in the tree, so finish a subtree before attaching it.

For a plain sequence, a series is simpler than a chain of one-child nodes.

---

### Operator overloading

`+`, `-`, `*` and `/` can be given a meaning for an object type:

```cufet
Define object vec2 with (the number x, the number y).

Bind overloading +, given (the lhs is a vec2, the rhs is a vec2):
    Return a new vec2 { the x lhs's x + rhs's x, the y lhs's y + rhs's y }.
Done.

Bind overloading *, given (the lhs is a vec2, the rhs is a vec2):
    Return lhs's x * rhs's x + lhs's y * rhs's y.
Done.

Define u as a new vec2 { the x 1, the y 2 }.
Define w as a new vec2 { the x 3, the y 4 }.
State u + w.
State u * w.
```
```output
vec2(x: 4, y: 6)
11
```

- Only those four. Comparisons and `is` keep one meaning everywhere.
- The two operand types are in order: `vec2 * number` and `number * vec2` are separate declarations, each written when wanted.
- `number op number` and `bits op bits` cannot be overloaded; every other pair can, `text + text` included.
- One overload per operator and ordered pair.
- It gives back whatever its body returns, and may be fallible, then handled like any fallible call.
- It is written at the top level, not inside the object.

---

### Functions

```cufet
Bind number to plus, given (the number x, the number y):
    Return x + y.
Done.

Bind void to greet, given (the text name):
    State name.
Done.

Bind number to get-ten:
    Return 10.
Done.
```

`Bind` names a function: the type it gives back first, then its parameters after `given` (left out when there are none). Functions may be written in any order and may call themselves. `the function` may stand before the name, as `the number` may in a `Define`: `Bind void to the function greet, given (the text name):` is the same function.

```cufet-fragment
State cast plus on (3, 4).         ← as a value
Cast greet on ("hello").           ← as a statement
```

`Cast` calls anything that is a function: a name, a variable, an item of a series, or a method.

- `Return value.` gives back a value; `Return.` leaves a `void` function early.
- A function that gives back a value must do so on every path, or it is refused.

**Named arguments**, `the <name> <value>`, may come in any order, after any positional ones:

```cufet
Bind number to take-half, given (the number whole, the number divisor):
    Return whole / divisor.
Done.

State cast take-half on (the divisor 2, the whole 16).
State cast take-half on (16, the divisor 2).
```
```output
8
8
```

A name that is not a parameter, one given twice, or one left out is refused. A function reached through a value (a parameter, a field, a call's result) takes positional arguments only.

**Several versions of one name** may be written, when argument types tell them apart:

```cufet
Define object num-node with (the number value).
Define object add-node with (the number left, the number right).

Bind number to eval, given (the num-node node):
    Return node's value.
Done.

Bind number to eval, given (the add-node node):
    Return node's left + node's right.
Done.

Define nodes as a catalog of (num-node or add-node) with (
    a new num-node { the value 1 },
    a new add-node { the left 2, the right 3 }).

For each n in nodes, repeat:
    State cast eval on (n).
Done.
```
```output
1
5
```

- The version is chosen from what the value is when the call runs.
- Every version takes the same number of arguments and gives back the same type. Two with the same types are refused.
- When more than one argument tells them apart, every combination needs a version; a missing one is refused, naming it.
- The versions decide what the name accepts: passing a type with no version is refused.

**A version may carry a condition**, `when`, and one version must carry none; it runs when no condition holds:

```cufet
Define object add-node with (the number left, the number right).

Bind number to fold, given (the add-node node) when node's left is 0 and node's right is not 0:
    Return node's right.
Done.

Bind number to fold, given (the add-node node) when node's right is 0:
    Return node's left.
Done.

Bind number to fold, given (the add-node node):
    Return node's left + node's right.
Done.

State cast fold on (a new add-node { the left 0, the right 9 }).
State cast fold on (a new add-node { the left 2, the right 3 }).
```
```output
9
5
```

- Two conditions that could both hold are refused; nothing decides between them. Above, the first says `and node's right is not 0` so it cannot overlap the second.
- A condition is equality with a literal (`node's left is 0`) or a type test (`node is a num-lit`), either negated, joined by `and`, `or` and `xor`. Ordering and arithmetic are refused.

**Functions are values.** One held in a name keeps its full type, so a call with the wrong arguments is refused through any name:
```cufet-fragment
Define op as plus.
State cast op on (3, 4).           → 7
```

A parameter may take a function, and a function may give one back:
```cufet
Bind number to apply, given (the number x, the number function f given (the number)):
    Return cast f on (x).
Done.

Bind number to double, given (the number x): return x * 2. Done.

State cast apply on (5, double).   → 10

Bind number function given (the number) to get-doubler:
    Return double.
Done.

Define fn as cast get-doubler on ().
State cast fn on (5).              → 10
```

A series of functions works like any series, and can be passed, held in a field and given back:
```cufet-fragment
Define ops as a series of number function given (the number) with (double, triple).

State cast the first of ops on (5).          → 10

Bind number to apply-all, given (the series of number function given (the number) ops, the number seed):
    Define acc as seed.
    For each op in ops, repeat: The acc becomes cast op on (acc). Done.
    Return acc.
Done.
```

Where the name sits tells two types apart:

- `the series of number function make given (the number)`: a function that gives back a series of numbers. The name comes straight after `function`.
- `the series of number function given (the number) ops`: a series of functions. The name comes after the whole type.

#### Closures

A function written with `Bind` inside another function or method captures the names around it:

```cufet
Bind number function given (the number) to make-adder, given (the number n):
    Bind number to adder, given (the number x):
        Return x + n.
    Done.
    Return adder.
Done.

Define add-five as cast make-adder on (5).
State cast add-five on (10).          → 15
```

A captured number, text, fact, object or record is a copy taken when the function is made: later changes to either side are not seen by the other. A captured series or map is shared:

```cufet
Define object box with (the number size).
Define b as a new box { the size 1 }.
Define seen as a series of number.
Define poke as a function:
    The size of b becomes 99.
    Insert 99 into seen.
Done.
Cast poke.
State b.
State seen.
```
```output
box(size: 1)
(99)
```

#### Lambda literals (anonymous functions)

`a function given (…): … Done` is a function with no name, usable anywhere a function value is:

```cufet
Bind number to apply, given (the number value,
                            the number function transform given (the number)):
    Return cast transform on (value).
Done.

Define double as a function given (the number x): Return x * 2. Done.
State cast double on (5).

State cast apply on (10, a function given (the number x): Return x * 2. Done).
```
```output
10
20
```

Its body always ends with `Done`. What it gives back is worked out from its body, and it captures as a closure does.

---

### Sorting

`sorted` gives a new, sorted series and leaves the original alone. Numbers sort by value, text by character code; the sort is stable.

```cufet
Define nums as a series of number with (5, 1, 4, 1, 3).
State nums sorted.
State nums sorted in reverse.

Define steps as a series of text with ("wake", "dress", "leave").
State steps in reverse.
```
```output
(1, 1, 3, 4, 5)
(5, 4, 3, 1, 1)
(leave, dress, wake)
```

`in reverse` on its own gives the items last to first; after `sorted` it makes the sort descending. It works on a series, not on text.

A series of records or objects sorts by a field, `sorted by the <field>`, or by a function giving a number or text for each item, named or written in place:

```cufet
Define object person with (the text name, the number age).

Define folks as a series of person.
Insert a new person { the name "Ada", the age 36 } into folks.
Insert a new person { the name "Bo", the age 24 } into folks.

For each p in folks sorted by the age, repeat:
    State p's name.
Done.

Bind number to size-of, given (the text word): Return the length of word. Done.
Define words as a series of text with ("pear", "apple", "fig", "kiwi").
State words sorted by size-of.
State words sorted by a function given (the text word): Return the length of word. Done in reverse.
```
```output
Bo
Ada
(fig, pear, kiwi, apple)
(apple, pear, kiwi, fig)
```

A name that is both a field and a function is refused after `sorted by`; write the function in place.

> ⚠ `Insert x into (items sorted)` inserts into a copy nothing holds, and nothing says so. Sort into a name first.

---

## Part V. The type system

### Type system

The checker runs before a program does, so a value of the wrong type, a function that may not return, an unhandled `void` or failure, an un-narrowed union, a missing method and the like are refused before anything runs. Each section says what its own constructs refuse.

**Records go by shape:** two records with the same fields and types are the same type, wherever they were written. Named fields match in any order, positional ones in order.

**Objects go by name:** two objects with the same fields and different names are different types.

**Records and objects are copied** when stored; **series and maps are shared**.

⚠ So passing a map to a function lets it change the caller's map, and `Define copy as original.` names the same map twice. To get a separate one, build a new map and copy the entries across.

**An item taken out of a series** is a copy if it is a record or an object, so changing it leaves the series alone; put it back to change the series:

```cufet
Define deck as a series of records like (the text suit, the text rank) with (
    a record with (the suit "Clubs",    the rank "Ace"),
    a record with (the suit "Diamonds", the rank "2")
).
Define card as item 1 of deck.
The suit of card becomes "Spades".
State the suit of item 1 of deck.    ← Clubs: card is a copy
Item 1 of deck becomes card.
State the suit of item 1 of deck.    ← Spades: the item was replaced
```

A series inside a series is shared, and so is a series or map inside a copied record.

A refusal names what is wrong, where, and how to fix it:

```
That doesn't work: 'scores' holds numbers.
You defined it on line 1 as a series of numbers, so it can only accept numbers.
Here on line 4, you're trying to add a text value to it.

Change the value to a number, or define a separate series that holds text.
```

---

### Voidable values (`void` and `voidable T`)

Cufet has no null. `void` is a value meaning "nothing", and `voidable T` is a `T` or `void`. A map lookup that misses gives `void`, and so does a `void` function.

```cufet-fragment
Define maybe-score as 95.        ← a number is a valid voidable number
Define maybe-score as void.
```

- A `T` goes wherever a `voidable T` does, but not the other way: the `void` case must be handled first.
- A voidable `void` is always `void`. So `the entry for "a" in seen`, on a `map from text to void`, is `void` whether `"a"` is there or not (`has a key for` tells them apart), and `the delivery from` a `channel of void` is `void` whether a `void` was sent or the channel closed. Waiting on that delivery is how one task signals another.

**Handling it:**
```cufet-fragment
If maybe-score is not void, state maybe-score.  ← a plain number here
Otherwise, state "no score".
Define n as (the entry for "alice" in ages but void is 0).
```

- `is not void` narrows a name to its plain type in the arm, until it is given a value that might be void.
- A one-line guard that leaves narrows the rest of its block: after `If x is void, return …`, `x` is plain. `If x is void or y is void, return …` narrows both.
- Each side of an `and` is checked knowing what the sides before it proved:

```cufet
Bind void to report, given (the voidable number score, the fact counted):
    If counted and score is not void and score is greater than 5:
        State score + 1.
    Done.
Done.
Cast report on (7, true).
```
```output
8
```

- To narrow what an expression gives, such as a map lookup, name it first.

---

### Union types and narrowing

A union holds one of several listed types:

```cufet-fragment
Define the (number or text) x as 42.
```

Without narrowing, a union can only be stored, passed, compared with `is` and `is not`, and put in a catalog or atlas. Anything that needs one type, such as arithmetic or `the length of`, needs it narrowed first.

#### `is a <type>` / `is not a <type>`

`is a` (or `is an`) tests the type a value holds, and narrows it in the arm that follows:

```cufet
Define the (number or text or fact) x as 42.

If x is a number, state x + 1.
Otherwise if x is a text, state the length of x.
Otherwise, state x converted to text.    ← x is a fact here
```

#### In-branch narrowing

- **`Otherwise` gets what the arms ruled out**, for a closed union: after `is a number` on a `(number or text)`, it is a text.
- **`is not a <type>`** narrows its arm to everything else, and a lone arm's `Otherwise` to the type tested. A tested union works the same way: `is not a (number or text)` leaves the other cases.
- **A group of tests on one name**, `x is a number or x is a fact`, narrows to those cases, and `Otherwise` to the rest. Tests on different names, or a negated one, narrow nothing.
- An open union's `Otherwise` is not narrowed.
- Narrowing belongs to a variable, and ends when it is given a value that might not pass the test: `The x becomes x + 1.` leaves a number a number. Another variable of the same name, such as a shadow or a loop's own, is not narrowed by it. To narrow what an expression gives, name it first, or `Judge` it.

---

### Shorthands

A **shorthand** is a second name for a type:

```cufet
Define object circle with (the number radius).
Define object square with (the number side).
Define shorthand shape as (circle or square).

Bind number to area, given (the shape figure):
    Judge figure, where it is:
        A circle, return it's radius * it's radius * 3.
        A square, return it's side * it's side.
    Done.
Done.

Define all as a series of shape with (a new circle {the radius 2}, a new square {the side 3}).
For each one-shape in all, repeat:
    State cast area on (one-shape).
Done.
```
```output
12
9
```

- It is the same type as what it names, wherever either is written. It may name any type, and be used inside another: `(shape or void)`.
- It is seen where an object would be: across a folder's files in a project, and kept inside a book.
- Refused: a second shorthand of one name, one named like an object or interface, two that name each other, and `a new shape`.
- `shorthand` is a reserved word.

---

### Error handling (failures and exceptions)

Cufet keeps two kinds of bad outcome apart:

- **A failure** is expected, and part of what a function promises: a file not found, an invalid setting. Its caller must handle it.
- **An exception** is what should not happen in correct code: dividing by zero, an answer too large for a number, an index past the end.

#### Failure values (`failure T`)

`T or failure` is a `T`, or a failure carrying a message and an optional category. It is handled the way a voidable is:

```cufet-fragment
Define err as a failure "not found" of category "not-found".
Define n as (cast parse-int on (raw) but on failure 0).      ← a stand-in value
```

A failure in a variable is a value: `the message of err` and `the category of err` read it, `Return err.` fails the call, and a series or a record can hold it. It prints as `<failure>`, and two are equal when their messages and categories are.

**`or pass the failure off`** hands a failure on to the caller, whose own return type must be failable:
```cufet
Bind number or failure to to-positive, given (the number n):
    If n is 0 or less, return a failure "must be positive" of category "range".
    Return n.
Done.

Bind number or failure to double-positive, given (the number n):
    Define p as cast to-positive on (n) or pass the failure off.
    Return p * 2.
Done.
```

A failable value that is not handled, stood in for or passed off is refused when the program is checked.

**`void or failure`** is for a call made for its effect: nothing comes back when it works. `Return.` or reaching `Done.` is success, and the call is a statement, in a `Try` or ending `… or pass the failure off.`:

```cufet
Define object ledger with (the number balance).

Bind void or failure to withdraw unto ledger, given (the number amount):
    If amount is greater than one's balance, return a failure "only {one's balance} left".
    Decrement one's balance by amount.
Done.

Bind void or failure to withdraw-both unto ledger, given (the number first, the number second):
    Cast one's withdraw on (first) or pass the failure off.
    Cast one's withdraw on (second) or pass the failure off.
Done.

Define account as a new ledger { the balance 10 }.
Try to:
    Cast account's withdraw-both on (4, 9).
Done.
In case of failure:
    State "{the message of the failure}, and {account's balance} is still there".
Done.
```
```output
only 6 left, and 6 is still there
```

- Its result is not a value: `Define x as cast withdraw on (…)` and `but on failure` are refused.
- `… or pass the failure off.` ends any fallible call made for its effect, dropping a value if it has one.
- A plain `void` function cannot `return a failure`.

#### Block form: `Try to`

`Try to:` handles several statements together:

```cufet
Try to:
    Define body as read all from the file "data.txt".
    State body.
Done.
In case of failure:
    State "could not open file: {the message of the failure}".
Done.
```

- In the handler, `the failure` is the failure: `the message of the failure`, and `the category of the failure`, a voidable text.
- A message may be any text, including an interpolation: `a failure "'{w}' is not a number"`.
- At least one handler is required. A failure goes only to `In case of failure`, an exception only to `In case of exception`, and a `Try` may have both.

**A name made in the body is usable after the `Try` when every handler leaves**, by returning or by stopping, skipping or exiting as a guard does:

```cufet
Bind number or failure to halve, given (the number n):
    If n is 0, return a failure "zero".
    Return n / 2.
Done.

Bind text to describe, given (the number n):
    Try to:
        Define half as cast halve on (n).
    Done.
    In case of failure:
        Return "no half of {n}".
    Done.
    Return "half {half}".
Done.

State cast describe on (10).
State cast describe on (0).
```
```output
half 5
no half of 0
```

A handler that can carry on past the `Try` ends the body's names at its `Done.`, and using one after is refused. An exception handler that does not `Suppress` counts as leaving.

**`In case of exception`** catches what the checker cannot rule out:
```cufet
Try to:
    State 1 / 0.
Done.
In case of exception:
    State the message of the exception.    ← "Division by zero on line 2."
Done.
```

- In the handler, `the exception` is what was raised; `the message of the exception` is its text, and printing it gives `<exception>`.
- It can be given another name, for nested handlers: `In case of exception (the trouble):`.
- **An exception is raised again after its handler, unless the handler says `Suppress the exception.`** (always spelled that way, whatever the handler named it). Then the program carries on after the `Try`, and what the handler opened is closed or unmade on the way out.

---

## Part VI. Input and output

### Input and output

#### Reading from standard input

`input` is standard input, a `readable stream of text`. There are three ways to read it:

```cufet
Define line  as read a line from the input.      ← voidable text (void at EOF)
Define all   as read all from the input.         ← text (empty string at EOF)
Define lines as read all lines from the input.   ← series of text (empty at EOF)
```

`read a line` strips the trailing newline; `void` means the input has ended. What follows a read is done to what was read, so a number is read in one line. The 0 stands in for an answer that isn't a number, and for no answer at all:
```cufet
Define wanted as read a line from the input converted to number but void is 0.
```

The usual loop:
```cufet
Repeat:
    Define line as read a line from the input.
    If line is void, stop.
    State line.
Until false.
```

#### Writing to standard output

`output` is standard output, a `writable stream of text`. `State` always ends a line; `Write … to the output.` writes part of one, and is flushed at once, so a prompt shows before the program waits for an answer:

```cufet
Write "Loading" to the output.
Write "..." to the output.
State " done".
```
```output
Loading... done
```

⚠ `State` ends its line the way the platform does (CRLF on Windows), but a newline written inside a text is passed through as it is: `Write "a\nb" to the output.` sends a bare line feed everywhere.

Neither `input` nor `output` can be defined as a variable.

#### File I/O

**Reading a whole file** gives `text or failure` (`read all from the file <path>`) or `series of text or failure` (`read all lines from the file <path>`), so it is handled:
```cufet
Try to:
    Define text as read all from the file "notes.txt".
    State text.
Done.
In case of failure:
    State "could not read: {the message of the failure}".
Done.
```

Failure categories: `"not-found"`, `"permission-denied"`, `"disk-error"`.

**Writing, making and removing** are statements, and each can fail, so each goes inside a `Try`; outside one it is refused when the program is checked.
```cufet
Try to:
    Write "hello\n" to the file "out.txt".      ← overwrite (create or truncate)
    Append "more\n" to the file "out.txt".      ← append to end
    Make the directory "notes".
    Remove the file "out.txt".
    Remove the directory "notes".
Done.
In case of failure:
    State "{the message of the failure}".
Done.
```

- A write creates the file, never the directory it is in.
- `Make the directory` does not make missing parents, and fails if the directory is already there.
- `Remove the directory` fails on a directory that still has anything in it.

Failure categories: `"not-found"`, `"already-there"`, `"not-empty"`, `"permission-denied"`, `"disk-error"`.

**A file opened as a stream** — `With the file <path> open for reading as <name>:` (or `for writing`) — is read line by line or written a piece at a time, and closed on every way out of the block, including a failure, an exception or `Stop`:

```cufet
Try to:
    With the file "data.txt" open for reading as src:
        Define first as read a line from src.
        State first.
        Define second as read a line from src.   ← the stream remembers where it got to
        State second.
    Done.
    With the file "out.txt" open for writing as log:
        Write "Line 1\n" to log.
    Done.
Done.
In case of failure:
    State "could not open it: {the message of the failure}".
Done.
```

- A readable stream takes all three read forms, as `the input` does, and can be passed to a function as `the readable stream of text src`.
- Reading from a writable stream, or writing to a readable one, is refused when the program is checked.
- A line can only be read from an open stream, never from a path: `read a line from the file "x"` is refused.

#### Process execution

`run <program>` runs a program, waits for it, and gives back a record:

```cufet
Try to:
    Define result as run "git" with arguments ("log", "--oneline", "-5").
    State the output of result.
    If the exit-code of result is not 0, state "stderr: {the errors of result}".
Done.
In case of failure:
    State "git not available".
Done.
```

| Field | Type | Meaning |
|---|---|---|
| `output` | `text` | everything written to stdout |
| `errors` | `text` | everything written to stderr |
| `exit-code` | `number` | the process exit code |

- It is `result or failure`. Failing to start the program (not found, not permitted) is a failure, with category `"not-found"`, `"permission-denied"` or `"io-error"`; a program that runs and exits nonzero is an ordinary result.
- It is a record, so its fields are read as `the output of result` or `result's output`.
- Each argument goes to the program as it is. No shell is involved, so nothing in an argument is ever run as a command.
- `with arguments` also takes a `series of text`, for a list only known when the program runs: `run "git" with arguments argv`. An empty series launches the program with none. `with arguments (argv)`, in brackets, is a list of one argument, and is refused.

**Three forms, by who gets the terminal:**

| Form | Position | Terminal | Gives back |
|---|---|---|---|
| `run <prog> …` | expression | no — Cufet captures the output | `result or failure` |
| `run <prog> with the terminal …` | expression | yes | `result or failure`, only `exit-code` filled |
| `Run <prog> …` | statement | yes | nothing; still handled |

A program that draws on the screen — `vim`, `less`, `top` — needs one of the last two:

```cufet
Try to:
    Define outcome as run "vim" with the terminal with arguments ("notes.txt").
    If the exit-code of outcome is 0, state "editor saved cleanly".
Done.
In case of failure:
    State "vim is not installed".
Done.
```

- With the terminal, the child gets this program's own stdin, stdout and stderr: a terminal when there is one, a pipe when this program is itself piped.
- `with the terminal` and `with arguments` may be written in either order. `Run "vim" with the terminal.` is refused (a statement has nowhere to put the exit code), and so is `with the terminal` inside a `|` pipe.

**`with input <text>`** gives the child that text as its standard input, then end of input. Without it, the child reads whatever this program reads; `with input ""` is an empty input, not the same thing.

```cufet
Try to:
    Define shouted as run "tr" with arguments ("a-z", "A-Z") with input "hello there".
    State the output of shouted.
Done.
In case of failure:
    State "tr is not installed".
Done.
```

**`run A | run B`** is a pipe of programs, as a shell has it: they all start at once, and what each one writes is handed to the next as it comes.

```cufet
Try to:
    Define counted as run "seq" with arguments ("1", "5") | run "grep" with arguments ("-v", "3") | run "wc" with arguments ("-l").
    State the output of counted.
Done.
In case of failure:
    State "one of them is missing".
Done.
```

- As a value it gives back the record one `run` does: the last program's `output`, every program's `errors` joined in the order the programs are written, and as `exit-code` the last nonzero status (what a shell calls `pipefail`).
- As a statement, `Run A | run B.`, the last program writes straight to this program's output and every program to its errors, as they go. Which program's errors come first is not promised.
- When a program ends, one before it that still has output to hand on is stopped, so `Run "yes" | run "head" with arguments ("-n", "1").` finishes. A program stopped that way ended for the pipe's sake, and its status does not count toward `exit-code`.
- If a program cannot be started, the pipe fails. The programs before it are never started, and the ones after it are stopped before any input has reached them.
- Ctrl+C reaches every program. If this program does not handle interrupts, they are all stopped with it; if it does, each is left to answer the interrupt itself, and the pipe waits for them.
- Only the first program may take `with input`, and no run takes both `with input` and `with the terminal`.

**A pipe built when the program runs** is a `series of series of text` given to `run`. Each inner series is one program, followed by its arguments, and the list runs as a written pipe does, by the same rules:

```cufet
Define stages as a series of series of text.
Insert (a series of text with ("sort")) into stages.
Insert (a series of text with ("uniq")) into stages.
Insert (a series of text with ("head", "-n", "2")) into stages.
Try to:
    Define kept as run stages with input "delta
alpha
charlie
alpha
".
    State the output of kept.
Done.
In case of failure:
    State "one of them is missing".
Done.
```

- It is given back as the record a pipe gives, or run as a statement, `Run stages.`, which shows what the last program writes as it comes.
- `with input` feeds the first program. The arguments are in the list, so `with arguments` is refused, and so is `with the terminal`.
- An empty list, or a program with no name, is a failure, with category `"not-found"`: neither can be known until the program runs.
- A list is a whole pipe, so it cannot be one stage of a written one. That is refused because nothing has needed it yet, and may be lifted.

#### The exit status

`Exit.` ends the program with status 0, and `Exit with <number>.` with the status named. Both backends leave with the same status.

```cufet
State "checking".
Exit with 0.
State "never reached".
```
```output
checking
```

- A status is a whole number from 0 to 255; anything else is refused, when the program is checked if it is written out, and where it runs if it is computed.
- Every open block's unmakers still run on the way out.
- Falling off the end of the program is already 0.

[`examples/systems/search.cufe`](../examples/systems/search.cufe) uses grep's contract: 0 when something matched, 1 when nothing did, 2 when a file could not be read.

⚠ Interpreted, 1 and 2 are ambiguous: `cufet` itself leaves with 1 for a program it refuses and 2 for a command line it does not understand. A script that needs to tell them apart should use a status above 2.

#### Program arguments

`the arguments` is what the program was started with, as a `series of text`:

```cufet
Pull a book on collections.
    Define seen as a set of text.
    For each arg in the arguments, repeat:
        Insert arg into seen.
    Done.
    State the number of the arguments.
Done.
```
```output
0
```

Run as `cufet greet.cufe alice bob`, or compiled as `./greet alice bob`, it prints `2`.

- The program's own name is not among them.
- No arguments is an empty series, never `void`.
- Cufet does not parse flags: `--name value` is two arguments.
- They cannot be changed, and `arguments` is a reserved word.

#### Environment variables

`the environment variable "NAME"` is that variable's value, as `voidable text` — `void` when it is not set:

```cufet
Define home as the environment variable "HOME".
If home is not void, state "home is {home}".
Otherwise, state "HOME is not set".

Define path-val as the environment variable "PATH" but void is "".
```

The name may be any text, and ends before a comparison: `the environment variable "HOME" is void` tests the variable. Cufet does not set environment variables.

#### The current directory

`the current directory` is `voidable text`; it is void only if the directory was removed while the program ran.

```cufet
Define here as the current directory but void is "(unknown)".
State here.
```

`The current directory becomes <path>.` changes it, for every relative path afterwards — file reads and writes, directory listings, and programs started with `run`. It can fail, so it goes inside a `Try`:

```cufet
Try to:
    The current directory becomes "/tmp".
    Write "notes" to the file "scratch.txt".   /* relative to /tmp now */
Done.
In case of failure:
    State "could not move there: {the message of the failure}".
Done.
```

| Category | When | Message |
| --- | --- | --- |
| `not-found` | nothing is there | `the directory '<p>' was not found` |
| `not-a-directory` | it exists, but is a file | `'<p>' is not a directory` |
| `permission-denied` | it exists, but you may not enter | `permission denied entering directory '<p>'` |
| `disk-error` | anything else | `changing to the directory '<p>' failed` |

**Change it before starting tasks.** A program has one current directory, so changing it inside a task, or after a rabbit has started one, races every running task that uses a relative path. `cufet check` warns about both, but not about a change inside a function a task calls.

> **Windows paths in a quoted literal need doubled backslashes.** `"C:\Windows"` is refused, because `\W` is not an escape. Write `<<C:\Windows>>`, `"C:\\Windows"`, or `"C:/Windows"`, which Windows accepts everywhere Cufet passes a path.

#### Directory traversal

`the contents of the directory <path>` is `series of text or failure`: each entry inside it, files and directories, as the path you gave joined to the entry's name (`notes` gives `notes/todo.txt`). The entries are sorted, the same way on both backends, and `.` and `..` are left out.

```cufet
Try to:
    Define entries as the contents of the directory "/tmp".
    For each entry-name in entries, repeat:
        State entry-name.
    Done.
Done.
In case of failure:
    State "cannot read: {the message of the failure}".
Done.
```

Failure categories: `"not-found"`, `"permission-denied"`.

Three tests on a path give a `fact`, and never fail:

| Test | `true` when |
|---|---|
| `the path p exists` | something is there |
| `the path p is a file` | a regular file is there |
| `the path p is a directory` | a directory is there |

Something that is neither, such as a device or a broken link, exists but is neither a file nor a directory.

---

## Part VII. Systems programming

### Regions (`Pull a rabbit`)

`Pull a rabbit.` opens a region, and its `Done.` frees everything made inside:

```cufet
Define totals as a series of number.

Pull a rabbit.
    Define scratch as a series of number with (1, 2, 3, 4, 5).
    Define sum as 0.
    For each n in scratch, repeat:
        The sum becomes sum + n.
    Done.
    Insert sum into totals.
Done.

State totals.        ← (15)
```

`scratch` is gone after `Done.`; the value stored in `totals` is kept. A rabbit can be named (`Pull a rabbit as workspace.`), and the name passed to a function.

#### The outward-only rule

**A value may be stored somewhere that lives longer than it, but not somewhere that lives shorter.** Storing a value from inside a region into something that outlives the region is refused, even through a function:

```cufet-fragment
Bind series of number to smuggle, given (the series of number s):
    Return s.
Done.

Define outer as a series of number.
Pull a rabbit.
    Define inner as a series of number with (1, 2, 3).
    The outer becomes Cast smuggle on (inner).    ← refused
Done.
```

Returning a value out of a region is allowed; it stays valid for the caller.

#### Two backends, one rule

Compiled, a region is a block of memory freed all at once, on every way out of it: `Done.`, `return`, `Stop`, `Skip`, `Suppress`, a failure, an exception or an interrupt. Interpreted, the same rule is enforced, so a program means the same either way.

#### When to reach for one

- **In a long loop.** A rabbit inside the loop body frees each pass's working memory at the end of that pass; without one, a compiled program keeps it until the block around the loop ends.
- **For concurrency.** Tasks run inside a rabbit (below).

---

### Concurrency (tasks and channels)

#### Tasks

`Have rabbit start a task: … Done.` runs a block alongside the rest. It is written inside a rabbit, and **the rabbit's `Done.` waits for every task it started**, so no task outlives the block that started it.

⚠ **Which task runs first is not promised**, nor which worker takes which item. Compiled, each task is a thread; interpreted, tasks take turns. What is promised is the join at `Done.`, a channel's order and an awaited result, so output that depends on which task ran first may differ between runs and between the backends.

A task can be given to a rabbit by name, `Have hopper start a task: … Done.`; `rabbit` means the one around it. Naming a rabbit pulled further out is refused, since the task would outlive the block it is written in.

A task named with `as <name>` can `return` a value, collected with `the awaited result of <name>`:

```cufet
Pull a rabbit.
    Have rabbit start a task as left:
        Return 1 + 2 + 3.
    Done.
    Have rabbit start a task as right:
        Return 4 + 5 + 6.
    Done.
    State (the awaited result of left) + (the awaited result of right).
Done.
```
```output
21
```

- An unnamed task's result is dropped; it is still joined at `Done.`.
- A task started inside a task, in no rabbit of its own, belongs to the same rabbit, and its `Done.` waits for that one too.
- A rabbit left early, by a `Return`, a `Stop`, a `Skip`, a failure or an exception, waits for its tasks first too.
- A task may be awaited more than once, and by other tasks, each getting its own copy. The body runs once.
- A task can only await one started before it, so tasks cannot wait on each other in a circle.
- For now, a task's name is used only in `the awaited result of`, and a named task cannot give back a function.

#### When a task goes wrong

**A failure is in the type.** A task that can `return a failure` gives `T or failure`, and the await must handle it:

```cufet
Pull a rabbit.
    Have rabbit start a task as risky:
        If 1 is 2, return 1.
        Return a failure "the well ran dry" of category "supply".
    Done.
    Define answer as (the awaited result of risky) but on failure 99.
    State answer converted to text.
Done.
```
```output
99
```

**An exception is raised where the task is awaited**, so a `Try` around the await catches it:

```cufet
Pull a rabbit.
    Have rabbit start a task as job:
        Return 1 / 0.
    Done.
    Try to:
        State (the awaited result of job) converted to text.
    Done.
    In case of exception:
        State "caught: {the message of the exception}".
        Suppress the exception.
    Done.
Done.
```
```output
caught: Division by zero on line 3.
```

**A fault nobody awaited is reported at the rabbit's `Done.`**, after every task has been joined. An awaited task's fault belongs to whoever awaited it and is not reported again. Several faults are reported together, in the order the tasks were started, with those of tasks that a task started after the rabbit's own.

#### Channels

A channel is a typed queue between tasks. `Send <value> through <channel>.` puts a value in; `the delivery from <channel>` takes one out, as `voidable T`, and is void once the channel is closed and empty:

```cufet
Pull a rabbit.
    Define results as a channel of number.
    Have rabbit start a task:
        Send 10 through results.
        Send 20 through results.
        Close results.
    Done.
    Define total as 0.
    Define arrival as the delivery from results.
    While arrival is not void, repeat:
        The total becomes total + (arrival but void is 0).
        The arrival becomes the delivery from results.
    Done.
    State total.
Done.
```
```output
30
```

- Closing twice is harmless; sending after a close is an error when it runs.
- A channel prints as `<channel>`, and is equal only to itself.
- A channel can be a field, an item, or what another channel carries. It is shared, never copied, so a value can carry the channel its answer should go to, and it lasts as long as anything holds it.
- A waiting delivery wakes when a value arrives, when the channel closes, or when the program is interrupted.
- When nothing is left running that could send one, a waiting delivery stops with an exception, and so does an automatic rabbit. It means a `Close` is missing, or that tasks are waiting for each other.
- A channel can be made anywhere, and lasts as long as a series made in the same place. One made at the top of the program can collect what a rabbit's tasks send and be read after its `Done.`, and a function can make one and give it back:

```cufet
Define results as a channel of number.
Pull a rabbit.
    Have rabbit start a task:
        Send 41 through results.
    Done.
Done.
State ((the delivery from results) but void is 0) + 1.
```
```output
42
```

#### Composition modes

A word before `rabbit` says how its tasks run. The rabbit's own statements run in order in every mode. None of the words is reserved.

- **`parallel`**: every task at once. The default: `Pull a rabbit.` is `Pull a parallel rabbit.`
- **`sequential`**: one at a time, in the order they were started.
- **`automatic`**: every task waits on a channel, and only one of them runs.

**An automatic rabbit** waits on several channels at once and takes whichever has something. Each task names its channel and its delivery:

```cufet
Pull a rabbit.
    Define orders as a channel of text.
    Define cancels as a channel of number.
    Send 17 through cancels.
    Send "kale" through orders.
    Send "carrots" through orders.
    For each turn in range 1 to 3, repeat:
        Pull an automatic rabbit as dispatcher.
            Have dispatcher start a task for an order in orders:
                State "packing {order but void is "nothing"}".
            Done.
            Have dispatcher start a task for a ticket in cancels:
                State "canceling ticket {ticket but void is 0}".
            Done.
        Done.
    Done.
Done.
```
```output
canceling ticket 17
packing kale
packing carrots
```

- At its `Done.` it waits until a channel has something, runs that task, and ends. A loop around it keeps it serving.
- The task runs as the rabbit's own code, with nothing beside it, so it may change the names around it. It cannot `return`, or use a name from a block that has ended by then.
- Whatever was sent first wins, across all the channels, whatever order the tasks are written in.
- Two tasks on the same channel: the one written first takes the item.
- A closed, empty channel is ready too, and its delivery is void, so a loop should stop offering that task once it has seen the void:

```cufet
Pull a rabbit.
    Define orders as a channel of text.
    Define cancels as a channel of number.
    Send "kale" through orders.
    Close orders.
    Send 17 through cancels.
    Define orders-open as true.
    Define handled as 0.
    While handled is less than 2, repeat:
        Pull an automatic rabbit as dispatcher.
            If orders-open:
                Have dispatcher start a task for an order in orders:
                    If order is void:
                        The orders-open becomes false.
                    Done.
                    Otherwise:
                        State "packing {order}".
                        Increment handled by 1.
                    Done.
                Done.
            Done.
            Have dispatcher start a task for a ticket in cancels:
                State "canceling ticket {ticket but void is 0}".
                Increment handled by 1.
            Done.
        Done.
    Done.
Done.
```
```output
packing kale
canceling ticket 17
```

**The one task runs at the rabbit's `Done.`**, after every other line of the block. So a test above it counts in the task only if no line of the block gives the variable a value that might not pass; otherwise test inside the task.

An automatic rabbit refuses a task that waits on nothing, a named task, a task given to it from inside one of its own tasks, and `for … in …` on any other rabbit's task.

**A sequential rabbit:**

```cufet
Pull a sequential rabbit.
    Have rabbit start a task:
        State "first".
    Done.
    Have rabbit start a task:
        State "second".
    Done.
Done.
```
```output
first
second
```

Every task still runs when one fails, and the faults are reported together at `Done.`. A task that fails closes every channel it captured, so whoever waits on one gets void.

#### What crosses a boundary, and what a task may touch

**A value is copied when it crosses between tasks**, on a channel send and when a task captures a name from outside it.

A task may read anything around it, but may **not change** what it captured, a number as much as a series, when something outside reads it afterwards:

```cufet-refused
Define data as a series of number with (1, 2, 3).
Define tally as 0.
Pull a rabbit.
    Have rabbit start a task:
        Insert 99 into data.        ← refused
        The tally becomes tally + 1.   ← refused too
    Done.
Done.
State data.
State tally.
```

The task holds its own copy, so the change would never be seen, and two tasks doing it at once would race. Send the result back through a channel, or `return` it from a named task. A change nothing outside reads is allowed, and `cufet build` warns about it. A task in an automatic rabbit may change what it uses.

Another name doesn't get around this. A series or a map is shared by every variable it is given to, so changing it through one of those is refused as well:

```cufet-refused
Define grid as a series with (a series with (1), a series with (2)).
Pull a rabbit.
    Have rabbit start a task:
        For each row in grid, insert 5 into row.      ← refused: 'row' is something in 'grid'
    Done.
Done.
State grid.
```

The same goes for a series that was handed to the function the task is in, since whoever cast the function still has it. An object is a copy when it is given to a variable, so its own fields can be changed there, but not a series that it holds. To work on a series, make one in the task and put the values in it.

A function handed something from outside is judged by what it does with it. One that only reads is fine, and one that changes it, or hands it to something that does, is refused:

```cufet
Bind number to add-up, given (the series of number numbers):
    Define total as 0.
    For each one-number in numbers, the total becomes total + one-number.
    Return total.
Done.
Define scores as a series with (1, 2, 3).
Pull a rabbit.
    Have rabbit start a task:
        State cast add-up on (scores).
    Done.
Done.
State scores.
```
```output
6
(1, 2, 3)
```

A function that a parameter holds has no body to read, so it is taken to change any series, map or set it is handed.

A method is judged the same way. Cast on an object from outside the task, one that changes its object is refused, and one that only reads is fine, whether it is written `cast snack's bite` or `cast bite on (snack)`. A getter is judged the same way:

```cufet-refused
Define object carrot with (the number petals):
    Bind void to bite:
        The one's petals becomes one's petals - 1.
    Done.
Done.
Define snack as a new carrot { the petals 5 }.
Pull a rabbit.
    Have rabbit start a task:
        Cast snack's bite.          ← refused: 'bite' changes 'snack'
    Done.
Done.
State snack's petals.
```

A function the task captures is copied too, with its own copy of what it captured. A task may use one that reads them, or gives one of them back, but not one that changes them, for the same reason:

```cufet-refused
Define scores as a series of number with (1, 2, 3).
Define add-score as a function given (the number s): Insert s into scores. Done.
Pull a rabbit.
    Have rabbit start a task:            ← refused: 'add-score' changes 'scores'
        Cast add-score on (4).
    Done.
Done.
```

Make the change outside the task, from what the task sends back or returns.

A name the task defines itself is its own:

```cufet
Define step as 5.
Pull a rabbit.
    Have rabbit start a task as run-it:
        Define total as 0.          ← the task's own; fine to change
        Define i as 0.
        While i is less than 4, repeat:
            The total becomes total + step.   ← reads the capture; fine
            The i becomes i + 1.
        Done.
        Return total.
    Done.
    State the awaited result of run-it.
Done.
```
```output
20
```

#### Interpreted versus compiled

Interpreted, tasks take turns, switching only at `Yield.` and at a channel wait. Compiled, each task is a thread and they run at once. So no order is promised: write a concurrent program to depend on its total result, not on which task ran when. [GRAMMAR.md](GRAMMAR.md) lists what taking turns does, including why a shared work queue is not spread across workers when interpreted.

---

### Streaming pipes

`producer | consumer.` joins functions into a pipeline. A stage sends a value on with `Output <value>.` and takes them with `For each <name> from the input:`:

```cufet
Bind void to emit-numbers:
    Output 1.
    Output 2.
    Output 3.
    Output 4.
Done.

Bind void to keep-even:
    For each n from the input:
        If n % 2 is 0, output n.
    Done.
Done.

Bind void to show:
    For each n from the input:
        State "kept {n converted to text}".
    Done.
Done.

emit-numbers | keep-even | show.
```
```output
kept 2
kept 4
```

- A stage ends its stream by returning. A pipe needs no rabbit around it.
- Interpreted, each stage runs to its end before the next starts; compiled, the stages run at once. What a linear pipe prints is the same either way.
- A pipe is all functions or all `run`s, not a mix.
- A stage function takes one input type in the whole program.

**A stage's body is checked at the pipe**, with the type the stage before it outputs, so `State the length of n.` after a stage that outputs numbers is refused there. A stage used in no pipe has an unchecked consumer loop, and a stage reached through a function value leaves those after it unchecked. Running a consumer loop outside a pipe stops the program.

---

### Signal handling

Ctrl+C (`SIGINT`) sets a flag that a program can check:

```cufet
While 1 is 1, repeat:
    If an interrupt is requested:
        State "shutting down.".
        Acknowledge the interrupt.
        Stop.
    Done.

    Define line as read a line from the input.
    If line is void, stop.
    State line.
Done.
```

- `an interrupt is requested` is true from a `SIGINT` until `Acknowledge the interrupt.`
- `Yield.` lets other tasks run, and is a point where an interrupt is noticed. A wait on `the delivery from` or `the awaited result of` also wakes on one.

#### How far an interrupt reaches

- **A program that never mentions interrupts** is stopped by Ctrl+C, exiting with 130.
- **A program that mentions them anywhere handles its own.** Ctrl+C then only sets the flag, and a loop with no `Yield.`, wait or check cannot be interrupted. A second Ctrl+C always ends it.
- An interrupt never acknowledged ends the program cleanly, with files closed, and status 130. Compiled, a running task unwinds at its next check, its unmakers run, and its rabbit collects it.
- Other signals are not handled. Dividing by zero is an ordinary Cufet exception, not `SIGFPE`.

---

## Part VIII. Modules

### Modules (`Pull`)

**A module is an object that says it is one, and `Pull` brings it into scope.** A book is a module that ships with the language. An object becomes pullable by conforming to `module`, which asks for no methods:

```cufet
Define object greeting-kit with module:
    Bind text to greet, given (the text who):
        Return "hello, " joined to who.
    Done.
Done.

Pull greeting-kit.
    State cast greeting-kit's greet on ("world").
Done.
```

- Pulling an object that does not conform is refused.
- `Pull greeting-kit.` and `Pull a greeting-kit.` are the same, and `Pull greeting-kit as kit.` names it `kit` inside the block. `Pull a rabbit.` is this same form.
- A pull is a scope: the name is gone after `Done.`
- Pulling makes one, so a module with fields is refused: a pull has nowhere to put their values. Make one of those with `a new <type> { … }`.

**A module may live in another file.** A pull looks for a bundled book, then a module defined in this file, then `‹name›.cufe` beside the file that pulls it, and last the project's shared `books` folder:

```cufet-fragment
Pull greeting-kit.                  ← loads greeting-kit.cufe if nothing here is called that
    State cast greeting-kit's greet on ("world").
Done.
```

- "Beside the file that pulls it" means beside the book, when one book pulls another, so a folder holding a book and what it needs works wherever it is put.
- A module may pull another; a ring of them is refused.
- **A file's top level belongs to that file.** What a loaded file declares beside its module (a helper, a constant, a type) is reachable only inside it, so two books may each have a `helper`:

```cufet-fragment
Pull a book on kit.
    State cast kit's use on (1).       ← the module: yours to call
Done.
State cast helper on (10).             ← refused: kit.cufe's own helper
```

**A project is a directory with a `blueprint.cufe` in it**, found by walking up from the file. Books more than one of its programs need go in `books/` at its root:

```
myproject/
    blueprint.cufe          ← this is what makes it a project
    books/
        canvas.cufe         ← both programs below can pull it
    paint/
        paint.cufe
    game/
        game.cufe
```

- A `canvas.cufe` beside `paint.cufe` is the one `paint` gets; `game` still gets the project's.
- The blueprint is found, not run, so `cufet check` and the editor resolve pulls without running anything.
- A file with no blueprint above it is in no project, and pulls only from beside itself.

#### A project, and its directories

**Inside a project, each directory is a namespace named after itself.** Its files share one top-level scope, with no pulls between them:

```cufet-fragment
Bind number to width:                  ← tools/snake/board.cufe
    Return 20.
Done.
```
```cufet-fragment
State "the field is {cast width} across".   ← tools/snake/snake.cufe, no pull
```

Another directory is reached through its name:

```cufet-fragment
State cast terminals's read-key.       ← tools/snake/snake.cufe reaching tools/terminals/
```

- A directory offers what its files declare: functions, object types, interfaces and `permanently` constants. A plain top-level `Define` belongs to its own file.
- ⚠ **Only the file you run runs.** Its neighbors contribute their declarations and nothing else, so two programs can share a directory.
- One name declared twice in a directory is refused, naming both files.
- A name that is also a directory of the project is refused. A directory's own names are used bare inside it: `put`, not `terminals's put`.
- Books, modules and `Pull` still work inside a project. They are for a book in `books/` and for a region's lifetime.

#### Drawing the tree

By default each folder is its own namespace. The blueprint may draw the project's tree to fold folders together:

```cufet-fragment
Pull a book on blueprints.
    Bind text to tree:
        Return <<
front-end
    lexer
    parser
    checker
snake
terminals
>>.
    Done.
Done.
```

- A folder at the left edge is a namespace; one indented under another belongs to it. A file in `front-end/checker/` uses what `checker/` and `front-end/` declare by their plain names, and reaches a sibling as `parser's program-tree`. From outside, `front-end's …` reaches what `front-end/` declares.
- Siblings may share a name; a folder may not declare one a folder above it already has. A local may take a sibling's function name.
- Once there is a tree, it must draw every folder with Cufet source in it or beneath it. Folders with none, such as `.git`, are not drawn, and `books/` is not part of it.
- `tree` must be `Return` of a written-out text, and is read, never run.
- Tabs mixed with spaces, an indent matching no level above it, a folder that is not there, a folder drawn twice and a source folder left out are each refused, on the drawing's line.

#### What a module carries

**A module may hold type declarations as well as members**, which is how a type crosses a file boundary:

```cufet-fragment
Define object shapes with module:
    Define object point with (the number across, the number up):
        Bind number to sum:
            Return one's across + one's up.
        Done.
    Done.

    Bind point to origin:
        Return a new point { the across 0, the up 0 }.
    Done.
Done.
```

Pulling it brings the type into scope by its short name, for the length of the block:

```cufet-fragment
Pull a shapes.
    Define here as a new point { the across 3, the up 4 }.
    State cast here's sum.                                   → 7
Done.

Define there as a new point { the across 1, the up 1 }.      ← refused: not in scope
```

- A type is not reached with `'s`, and only a module may carry one; an ordinary object that tries is refused.
- Two modules may each carry a `point`.
- The files of a program are compiled together, as one program.

#### Books and modules

**A book is a module that owns no lifetime.** It says so with `with book`, and is pulled with `Pull a book on ‹name›.`:

```cufet
Pull a book on math.
    State math's pi.
Done.
```

**A region is a module that owns one.** It says so with `with region`, and pulling it opens a lifetime its `Done.` closes:

```cufet
Define object workspace with region.

Pull workspace as bench.
    Define scratch as a series of number with (1, 2, 3).
    State the number of scratch.
Done.
```

- A rabbit is a region (`Prelude/rabbit.cufe` says `with region`). A region you write can be told to bury, and follows the rabbit's rules: a value made inside it cannot be stored where it would outlive it.
- The spelling must match the kind. A book pulled with the plain form (`Pull math.`), and a module pulled as a book (`Pull a book on ledger-kit.`), are refused, and each refusal gives the right spelling.
- `with book and module` is refused (a book is already a module), and so is `with book and region`. `with module and region` is allowed.
- `Pull books on ‹a›, and ‹b›.` pulls several, all books.
- Nothing about the bundled books is special: `math` is a book because it says so.

### Books, matrices, and foreign source

Books have a reference of their own: **[BOOKS.md](BOOKS.md)**.

- [Books (the standard library)](BOOKS.md#books-the-standard-library) — `math`, `collections` and `chance`, and what pulling one gives you
- [Matrix](BOOKS.md#matrix) — a `collections` member, documented with the book it comes from
- [Foreign source (`axiom`)](BOOKS.md#foreign-source-axiom) — `Pull a book on the c-language.` is a book with no members: it admits C source held as a value
- [Patterns (`regex`)](BOOKS.md#patterns-regex) — `Pull a book on regex.` admits patterns in brackets, read at check time rather than when the line runs

---

## Part IX. Compiling

### Compiling to a native binary

A program can be run directly, or compiled to C and built by `gcc` into an executable with no runtime behind it.

```
cufet program.cufe                  run it (interpreted)
cufet build program.cufe            compile to a native binary
cufet build                         build the PROJECT, from its blueprint.cufe
cufet install                       fetch the books that blueprint PINS
cufet emit-c program.cufe out.c     emit the C, without invoking gcc
cufet pulls program.cufe            list the FILES it brings in
cufet page book.cufe                write a reader's page for the book in it
```

- `build` needs `gcc` on your `PATH`; the C it writes needs nothing beyond `-O2`, `-pthread` and `-lm`. Builds are always optimized.
- `cufet build` with no file builds what `blueprint.cufe` describes ([BOOKS.md](BOOKS.md#blueprints-blueprints)); `cufet build blueprint.cufe` is refused.
- A file whose top level only declares things has nothing to run, and `build` and `run` refuse it. `check` accepts it, so a library can be checked.
- `install` fetches the books the blueprint pins, with `git`, into `books/` ([BOOKS.md](BOOKS.md#pinned-books-cufet-install)). ⚠ Reading a fetched book's pins runs its blueprint, so installing a book runs code from its repository; `install` names each blueprint before running it.
- `emit-c` writes your program to `out.c`, and `cufet-runtime.c` and `cufet-runtime.h` beside it, to compile yourself: `gcc out.c cufet-runtime.c -o program -pthread -lm`. `build` compiles the runtime once and keeps it in your user cache directory (`CUFET_CACHE_DIR` moves it); if that cannot be written, the build still succeeds.

**`pulls`** prints one `<file>: <pulled>` line for every file a program brings in, so a blueprint need not list them by hand:

```
$ cufet pulls shell.cufe repl.cufe
shell.cufe: repl.cufe
shell.cufe: terminals/terminals.cufe
repl.cufe: shell.cufe
repl.cufe: terminals/terminals.cufe
```

It reports what was actually loaded, including neighbors in the same directory and files pulled by pulled files, but not bundled books. It works on a file that does not type-check.

**`check --as=<path>`** (and `tokens --as=`) checks a file as though it were at another path, since neighbors and books are found from where a file is. An editor uses it for unsaved text.

**`cufet check --native`** also runs the compiler, without `gcc`, and reports what it would refuse. Only `cufet build` proves a program builds. If `gcc` refuses the C, that is a bug in Cufet, and the message says so.

Both ways of running share the lexer, parser and checker, so a program is accepted or refused, with the same messages, either way.

#### What you get

A compiled program is an ordinary executable. A `number` is the same exact decimal as when interpreted, so arithmetic means the same; a region is a real block of memory, and a task a real thread.

#### Where the two differ

Compiled output should equal interpreted output, and the test suite checks it; where they disagree, one of them has a bug. The exceptions:

- **Concurrency**: tasks take turns when interpreted and run at once when compiled, so no order is promised.
- **Seeded randomness** repeats within one backend, not across them.

#### Platform notes

On Windows, compiled with mingw, tasks and subprocesses work as elsewhere, but there are no POSIX signals: Ctrl+C always ends the program, and `an interrupt is requested` is never true.
