# Cufet Language Reference

The complete reference for Cufet `0.30.0`. For a quick introduction and taste of the language, see [README.md](../README.md). For the reasoning behind the design, see [DESIGN.md](DESIGN.md); for what comes next, see [ROADMAP.md](ROADMAP.md). For reserved words, sharp edges, and the constraints worth knowing before you hit them, see [GRAMMAR.md](GRAMMAR.md). The books Cufet ships with have their own reference in [BOOKS.md](BOOKS.md).

Cufet either runs interpreted or compiles to a native binary, and the two share a front end. **Everything here applies to both** unless it says otherwise; the few deliberate differences are marked where they arise and summarised under [Compiling to a native binary](#compiling-to-a-native-binary).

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
    - [Catalogue and atlas (heterogeneous collections)](#catalogue-and-atlas-heterogeneous-collections)
    - [Bit patterns (`bits`)](#bit-patterns-bits)
      - [Writing one](#writing-one)
      - [Width comes from the digit count](#width-comes-from-the-digit-count)
      - [Gates](#gates)
      - [The left operand decides how the result looks](#the-left-operand-decides-how-the-result-looks)
      - [Arithmetic](#arithmetic-1)
      - [Shifts](#shifts)
      - [Crossing over](#crossing-over)
      - [A free consequence worth knowing](#a-free-consequence-worth-knowing)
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
      - [Restrictions](#restrictions)
      - [How stage types are checked](#how-stage-types-are-checked)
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
| `name becomes expr.` | Reassign a variable (error if not declared) |
| `Increment name by expr.` | Add to it in place — `name becomes name + expr` |
| `Decrement name by expr.` | Subtract from it in place |

**`Increment` and `Decrement` name the target once**, which is the whole point — `X becomes X + 1` repeats the name, and that is where a typo hides:

```cufet-fragment
Increment i by 1.                              ← the i becomes i + 1
Decrement remaining by 1.
Increment one's tally by 3.                    ← a field, from inside a method
Increment total by item at (rr, cc) of board.  ← the amount is any expression
```

The target must be a plain name or a possessive chain, because the desugaring names it twice. Numeric only: growing a series is `Insert`, and the two never read alike.

Articles (`a`, `an`, `the`) are noise **almost** everywhere — `Define the total as 0.` and `Define total as 0.` are identical, and so are `given (the number n)` and `given (number n)`.

**The exception: `the` is the named-field marker.** Wherever a field could be *positional* instead, `the` is what says a name follows — and there it is required, not decoration:

```cufet
Define object point with (text, number).            ← positional: type only
Define object card  with (the text suit).           ← named: the + type + name

Define p as a new point { "origin", 5 }.            ← positional values
Define c as a new card  { the suit "hearts" }.      ← named values

Define r as a record with ("hatchback", the make "Honda").   ← both at once
```

That last line is why it cannot be dropped: without `the`, `make "Honda"` is indistinguishable from two positional values. So `{ the suit suit }` is not a stutter — it is `the` (a name follows), `suit` (the field), `suit` (the variable), which only reads oddly because the two share a name.

Everywhere a name is the *only* possibility — parameters, `Define`, `In m, entry for k becomes v` — the article stays pure noise.

#### Explicit types

A type may be written between the article and the name — the same `the <type> <name>` shape used by parameters and object fields:

```cufet
Define the text name as "Nathan".
Define the number attempts as 0.
```

Without one, a variable's type is whatever its first value was. With one, the type is what you declared and the value only has to **fit** it — the same single implicit widening `becomes` and `return` perform. That difference is the whole point, and it matters most for a union:

```cufet
Define the (number or text) x as 42.
The x becomes "hello".                     ← legal: x holds either
```

`Define x as 42.` would make `x` a number, and the reassignment a type error. A union-typed variable can only be written this way.

A value that does not fit is an error at the declaration, naming both types.

Keywords are case-insensitive (`Cast`, `cast`, and `CAST` are the same). Identifiers are not (see [Identifiers](#identifiers)).

---

### Identifiers

- Must start with a lowercase letter (`total`, `my-var`, `x2`).
- Internal dashes allowed: `receipt-total` is one identifier.
- `Total` (uppercase-initial) is a lexer error — uppercase-initial is reserved for keywords. (Keywords themselves are case-insensitive, but a non-keyword word must start lowercase, so every uppercase-initial word in a program is provably a keyword and every lowercase one is a name — roles are parseable by eye.)
- Binary `-` requires surrounding whitespace: `a - b` is subtraction; `a-b` is an identifier.
- `a`, `an`, `the` are reserved as noise (articles) and cannot be used as identifiers.

### Comments

Cufet has two comment forms, spelled the way C, Rust, Go and JavaScript spell them: `//` to the end of a line, and `/* ... */` for a block. Everything inside either — including newlines, `.`s, and any Cufet syntax — is stripped by the lexer before parsing.

```cufet
// this is a comment

Define x as 5.   // inline comment after a statement

/* a longer comment
   spanning multiple
   lines */
Define y as 10.
```

**`//` needs no terminator.** It ends at the newline, or at end of file if it is the last line.

**Block comments nest.** An inner `/*` opens a nested comment, and the outer one ends only at the `*/` that closes it — so you can comment out a block that already contains comments, which is the usual reason to reach for a block comment at all:

```
/* disabled while I test something else

Bind number to helper, given (the number n):
    /* double it */
    Return n * 2.
Done.

*/
```

Everything above is commented out, including the inner `/* double it */`. This is the one place Cufet's comments differ from C's, and it is the difference Rust, Swift and D also make: C's non-nesting block comment ends at the first `*/`, which breaks exactly the case above.

**They do not interfere with each other.** A `/*` inside a `//` comment does not open a block, and a `//` inside a block comment is just text. Comment markers inside a string literal are text too — `State "http://example.com".` prints the whole URL.

**Division is unaffected.** `/` is a single-character token, so `6 / 2` and `6/2` both divide.

**Unterminated comment.** A `/*` with no matching `*/` before end of file is a lexer error naming the line the **outermost** comment opened on — the one you have to go find:

```
/* forgot to close
```
→ `Line N, column N: this '/*' never closes: a '*/' is missing.`

---

### Constants

`Define name as value permanently.` — the trailing adverb locks the binding:

```cufet
Define max-retries as 3 permanently.
Define pi as 3.14159 permanently.
Define greeting as "Hello!" permanently.
```

A permanent binding can never be reassigned — `max-retries becomes 4.` is a static type error that names both the declaration line and the violation.

**A top-level constant is shared** — functions and methods can read it, unlike ordinary top-level data:

```cufet-refused
Define max-retries as 3 permanently.
Define counter as 3.

Bind number to budget:
    Return max-retries * 2.     ← fine
Done.

Bind number to wrong:
    Return counter * 2.         ← refused: top-level data is not visible
Done.

Define object job with (the number tries):
    Bind fact to exhausted:
        Return one's tries is greater than max-retries.   ← fine: methods see it too
    Done.
Done.
```

Every body that leaves the top-level scope reads them on the same terms — a function, a method, a getter, a setter, an unmaker, an operator overload, a pipe stage.

A constant written in `Pull a rabbit.` or `Pull a book on …` is shared in the same way, and can be read after the block's `Done.`:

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

Calling a function before the line that gives a constant its value stops the program.

The difference is mutation, not scope. Functions are kept away from top-level data so data flow stays explicit and nothing can be changed behind your back — and a permanent binding cannot be changed at all, so it is safe to share. For anything mutable, pass it in as a parameter.

**Shallow by construction:** `permanently` fixes the *binding*, not the *contents*. A permanent series or map can still add and remove elements; a permanent object can still mutate its fields — those operations go through `Insert`/`Remove`/field-set, not `becomes`, so they are not touched by the constant rule. Only `becomes` on the name itself is locked — and `Increment`, which is `becomes` in disguise, is locked with it.

---

### Arithmetic

Standard `+ - * / %` with `()` and conventional precedence. Unary `-` supported. Uses `decimal` — no floating-point surprises.

`%` is modulo (remainder). Binary `-` requires surrounding whitespace to distinguish it from a dash inside an identifier: `a - b` is subtraction, `a-b` is one identifier.

Results print in their minimal form regardless of scale picked up along the way — `1.5 + 0.5` displays as `2`, not `2.0`.

A number literal can carry an **exponent**: `6.022e23`, `1E-9`, `2e+2`. It means exactly the number written out in full, so `1.5e3` is `1500`. The `e` counts only when a digit follows it (or a sign and then a digit), so `2 * e` still reads a name called `e`.

A number holds up to 28 places after the point and 29 digits in all. A literal with **more places than that rounds**, to the nearest, half to even, so `1e-40` is `0`. A literal **larger** than the largest number, `79228162514264337593543950335` (about `7.9e28`), is refused. An exponent is notation, not range: `1e50` does not fit any better than its fifty-one digits would.

---

### Facts (boolean literals)

`true` and `false` are **keywords** that produce `fact` values — the boolean type. They work exactly like number or text literals: anywhere a `fact` is valid.

```
Define flag as true.
Define done as false.
Return true.
Return false.
If result is false, State "failed".
While keep-going is true, repeat: ... Done.
Send true through ch.             ← channel of fact
Define b as (x > 5).              ← comparison also produces a fact
```

`fact` is the type produced by comparisons, logic operators, `contains`, `has a key for`, `an interrupt is requested`, and `a random guess` — `true`/`false` are simply the literal forms of that same type.

---

### Comparisons

Both **symbol forms** and **word forms** work in both expression position and condition position — they are the same operation (compare, produce a `fact`).

**Symbol forms** (`=` `<` `>` `<=` `>=`) — terse, math-style:
```cufet-fragment
State 3 > 1.              → true
State 1 = 1.              → true
If x < 10, State "small".
While count < bound, repeat:
Define big as x > 100.
```

**Word forms** (`is`, `is not`, `is greater than`, `is less than`, `is N or more`, `is N or less`) — verbose, sentence-style:
```cufet-fragment
If x is 5:
If x is not 3:
If x is greater than 10:
If x is less than 10:
While x is less than bound, repeat:
Define in-range as (x is 5 or more).
```

`=` is equality only — assignment is `becomes`, declaration is `Define ... as`. Word forms are the **idiomatic, recommended** style for `If`/`While` conditions because they read like English. Symbol forms are natural in expression position. Either works anywhere.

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

`If` chooses which **statement** runs. `when` chooses which **value** you get, in the middle of an expression:

```cufet-fragment
Define label as "item" when count is 1, otherwise "items".
State "You have {count converted to text} {label}.".
```

Both halves are required — a `when` always has an `otherwise`.

The reason it exists is immutability. Without it, a value that depends on a condition has to be declared and then changed:

```cufet-fragment
Define label as "items".
If count is 1, the label becomes "item".
```

That needs `label` to be mutable, so a `permanently` binding could not be conditionally initialised at all. With `when`, it can:

```cufet-fragment
Define fee as 0 when member is true, otherwise 25 permanently.
```

**Only the chosen side runs.** If the untaken arm calls a function, that call does not happen:

```cufet-fragment
Define picked as 1 when flag is true, otherwise cast expensive on (2).
```

**They chain**, falling through left to right:

```cufet-fragment
Define name as "one" when count is 1,
    otherwise "two" when count is 2,
    otherwise "many".
```

**The two sides may be different types**, in which case the result is a union — the same thing `a catalogue with (1, "two")` does. If you would rather a mismatch be an error, say the type:

```cufet-fragment
Define the number fee as 0 when member is true, otherwise 25.
```

**One type and `void` make a voidable**, which is what `(number or void)` means written as a type, so `but void is` and `is not void` work on it:

```cufet
Define flag as false.
Define found as void when flag is true, otherwise 3.
State found but void is 0.
```
```output
3
```

Two or more types with `void` make a union with a void case, as `(number or text or void)` does.

`when` binds looser than everything else, so it always picks between two whole values — including across `but void is`:

```cufet-fragment
Define parsed as raw but void is 0 when shout is true, otherwise 99.
```

A conditional is legal inside an argument or element list, but it reads better named first:

```cufet-fragment
Define label as "item" when count is 1, otherwise "items".
Cast show on (label).
```

---

### `Judge` — handling every case

`Judge` dispatches on what a value **is**. The subject and verb are stated once in the header, and each arm completes the sentence:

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

**Coverage is total — by proof or by default.** A judgement over a **closed union** whose arms cover every case needs no `Otherwise`; the checker has proved nothing is left. Miss one and it refuses:

```cufet-fragment
Judge thing, where it is:
    A number, state "a number".
    A text, state "some text".
Done.
```
```
That doesn't work: this judgement does not cover fact.
```

**A voidable is judged as the two cases it is** — the value, or `void` — so naming both covers it, and `it` is the plain value in the first arm:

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

`void` names a type wherever one is expected: `x is a void` tests for absence, and `(number or void)` is the same type as `voidable number`.

For anything else, `Otherwise` is required. Either way, control can never fall off the end of a `Judge`. It is the same discipline `voidable` applies to absence: handle it, or say what happens instead.

```cufet-fragment
Judge thing, where it is:
    A number, state "a number".
    Otherwise, state "not a number".
Done.
```

**Arms** take the comma form for one statement, or a colon and `Done.` for a block — the same rule `If` follows. `or` groups cases:

```cufet-fragment
Judge thing, where it is:
    A number or a fact, state "not text".
    Otherwise, state "text".
Done.
```

**`it` is the subject, narrowed.** Inside an arm, `it` is that arm's type, so type-specific operations are legal there:

```cufet-fragment
Judge thing, where it is:
    A text, state the length of it.        ← it is text here
    Otherwise, state "not text".
Done.
```

A **grouped** arm narrows only as far as the group: an arm covering two cases cannot know which one arrived, so `it` is the sub-union it names and must be tested again before type-specific use. **An arm may name a value instead of a type.** The header says `where it is` once, and where a type arm completes it with a noun, a value arm completes it with a constant:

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

`Otherwise` is **required** in a value judgement and always will be: no set of values can be proved to exhaust a type, so its coverage is defaulted rather than proved. That requirement is the whole of what a value judgement buys over a chain of `If`s — the chain can silently do nothing.

A value arm **narrows nothing**. Matching `"cd"` says nothing about the subject's type that its declaration did not, so `it` reads at the subject's own type throughout the arm — which is why a value judgement works on a subject that is not a union at all.

**Arm values are literals**: a number (`-1` included), text, a bit pattern, `true` or `false`. Not an expression, and not an interpolated string. An arm is a case, and a case has to be a fixed thing you can read beside the others.

**One kind of arm per judgement.** A judgement that dispatched on a tag *and* on a value would have to answer what happens when both could match, so mixing is refused:

```cufet-refused
Define command as "cd".

Judge command, where it is:
    "cd", state "change directory".
    A text, state "some words".
    Otherwise, state "something else".
Done.
```
```output
That doesn't work: this judgement mixes arms that match a type with arms that match a value.
  The first arm matches a value, so every arm in this judgement has to.
  Here on line 5, you're trying to match a type and a value in one judgement.

  Split it into two judgements, or test the odd case with an 'If' inside the arm it belongs to.
```


> **The subject may be an expression.** Narrowing is variable-level, so `If` cannot narrow a value produced by an expression — you have to name it first. `Judge` names it for you, as `it`:
>
> ```
> Judge item 1 of words, where it is:
>     A text, state the length of it.
>     Otherwise, state "not text".
> Done.
> ```

- Nothing may follow the `Otherwise` arm; an arm after the default could never run.
- An arm naming what an earlier arm already covers is legal and dead — the first match wins. The linter reports it; it is not refused, because the meaning is not in doubt.
- A judgement whose arms all return counts as returning, so it satisfies the every-path-returns rule on its own.
- There is no no-op statement, so an arm that means "ignore this case" still has to say something.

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

A function can stop in the middle of what it is doing, hand one value out, and carry on from that exact line when someone asks for the next one.

Burying is memory work, and a **rabbit** is the agent that does memory work — so you tell one to do it. `Have <rabbit> bury <value>.` is the pause; `unbury` is the wake-up. A burying function takes the rabbit as a parameter, and the caller hands one over:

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

There is no bare `Bury x.` A rabbit is always the one doing it, which is what puts the ownership of the buried state somewhere you can see rather than leaving it ambient.

**Nothing marks the declaration.** A function is stash-producing because its body *contains* a `bury` — the same way a body containing `return a failure` makes a function fallible. `cast` still means invoke; what changes is the result type. `Bind number to counting-up` therefore hands back a `stash of number`, and its declared type says what it **buries**, not what it returns. A burying function has no `Return`.

`unbury <stash>` gives back a `voidable T`. When the function reaches its end there is nothing left to bury, so the answer is `void` — and stays `void` however often you ask.

```cufet-fragment
Define found as cast long-words-in on (hopper, a series with ("a", "rabbit")).
State unbury found.   // "rabbit"
State unbury found.   // void — spent, and spent for good
```

**`For each` takes them all.** Asking until the answer is `void` is what draining a stash always means, so the loop says it:

```cufet-fragment
Define found as cast long-words-in on (hopper, a series with ("a", "rabbit")).
For each word in found, repeat:
    State word.
Done.
```

It is the same loop a series takes. `Stop` ends it, `Skip` moves on to the next value, and `word` holds a plain `text` rather than a `voidable text` — reaching the body is itself the proof that there was one. Over an endless stash the loop is endless too, so `Stop` is what ends it:

```cufet-fragment
Define counter as cast counting-up on (hopper, 3).
For each value in counter, repeat:
    If value is greater than 5:
        Stop.
    Done.
    State value.
Done.
```

**A stash is not a collection.** A series *has* its items; a stash *produces* them, one resumption at a time. You cannot count one, index one, or read one twice. That is exactly what lets `counting-up` above be endless without being a mistake — nothing in it says how many, and the loop only runs when somebody asks.

Every cast makes a separate stash with its own place to stand:

```cufet-fragment
Define one-counter   as cast counting-up on (hopper, 1).
Define other-counter as cast counting-up on (hopper, 100).
State unbury one-counter.     // 1
State unbury other-counter.   // 100
State unbury one-counter.     // 2
```

`If`, `While`, `Repeat until`, `For each` over a series or a stash, `Stop` and `Skip` all work inside a burying body, and every local survives a resumption — a loop counter, a for-each's place in its series, a series being built up item by item. A `For each` over a stash inside a burying body is **delegation**: one stash consumed while another is produced.

#### What a burying body cannot do yet

Each of these is refused when the program is checked, so both backends refuse the same programs.

| Shape | Why |
| --- | --- |
| `Bury` inside the `Otherwise` of a judgement whose arms name **types** over a **non-union** subject | The leftover cases have to be named to resume into them, and only a closed union says what they are. A judgement whose arms name VALUES is exempt: it narrowed nothing on the way past, so there is nothing to restore. |
| A nested `Judge` inside a burying body | The inner one rebinds `it` at a narrower type, and one name holds one type here. Bind the inner subject to a name of its own. |
| `Bury` inside `Try to` or a rabbit block | A handler and a region are context a resumption cannot restore. |
| `Bury` inside `For each` over a map | Resuming means counting back to where the loop was, and a map's entries have no position to count to. Loop over a series. |
| `Define a shadow` anywhere in the body | The body is flattened into one set of state, so a shadow would land on the name it was written to hide. |
| A suspension inside a **lambda** | A named body becomes a factory handing back a closure; a lambda already IS one, so suspending it is a different lowering rather than a wider walk. Give the body a name — the stash it hands back goes wherever the lambda was going. |
| One name at two types in the body | Sibling blocks become one place to store it, and one place holds one type. |

#### A stash is a value

A `stash of T` goes wherever a value goes: a local, a parameter, an element of a series. It is one thing you can hold, hand over, and keep a collection of.

```cufet-fragment
Bind void to take-three, given (the stash of number source, the text label):
    Define taken as 0.
    While taken is less than 3, repeat:
        State label joined to ": " joined to ((unbury source but void is 0) converted to text).
        The taken becomes taken + 1.
    Done.
Done.

Define counter as cast counting-up on (hopper, 7).
Cast take-three on (counter, "seven").
```

A series of them works, and each keeps its own place:

```cufet-fragment
Define many as a series of stash of number.
Insert (cast counting-up on (hopper, 1))   into many.
Insert (cast counting-up on (hopper, 10))  into many.
For each one-stash in many, repeat: State unbury one-stash. Done.   // 1, 10
For each one-stash in many, repeat: State unbury one-stash. Done.   // 2, 11
```

That is also what lets one stash **delegate** to another — hold it and pass its values along:

```
Bind number to squares-and-cubes, given (the rabbit helper, the number upto):
    Define inner as cast squares on (helper, upto).
    For each value in inner, repeat:
        Have helper bury value.
    Done.
    ...
Done.
```

**A bury inside a type test keeps its narrowing:**

```cufet-fragment
Bind text to texts-only, given (the series of (number or text) things):
    For each thing in things, repeat:
        If thing is a text:
            Have helper bury thing.        // `thing` is a text here, as it would be anywhere else
        Done.
    Done.
Done.
```

The arm's condition is carried into the resumed block and re-tested there. That is not a real branch — every local is restored before it runs, so the test gives the answer it gave the first time; it exists so the type is known again.

**A judgement works the same way, when each arm names one type:**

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

`it` is kept the way any other local is kept, so the subject is evaluated once and restored on each resumption rather than worked out again. A **grouped** arm works the same way — it states itself as `it is a number or it is a fact` — and so does an `Otherwise`, which names whichever cases the arms left.

A stash can also be an object **field**:

```cufet
Define object ticker with (the stash of number source, the text name):
    Bind void to report:
        Define held as one's source.
        State one's name joined to ": " joined to ((unbury held but void is 0) converted to text).
    Done.
Done.
```

#### A method can bury

A method buries on exactly the same terms as a function: it takes a rabbit, its declared type is what it *buries*, and it has no `Return`. What it adds is `one` — the body reads its own object's fields, so the stash starts from whatever that instance holds:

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

**The state belongs to the instance, not to the type.** Each cast makes its own stash over its own receiver, so two tickers keep two places and neither knows about the other — the same rule that already held for two casts of one function.

A method declared outside its object body with `unto` buries the same way:

```cufet-fragment
Bind number to every-other unto ticker, given (the rabbit helper):
    Define next as one's first-beat.
    Repeat:
        Have helper bury next.
        The next becomes next + 2.
    Until false.
Done.
```

Two types may each have a burying method of the same name, and one of them may not bury at all — a method belongs to its type, and so does the answer to "does this bury".

#### Where a stash is buried

**A stash lives in the region whose rabbit buried it, and dies with that region.** The rabbit is not decoration: it is the agent doing the work, and the ground it stands on is the ground the buried state sits in. That is why a burying function takes one — the ownership arrives with the job.

A stash is usable for as long as you stay in the burrow:

```cufet-fragment
Pull a rabbit as hopper.
    Define counter as cast counting-up on (hopper, 1).
    State unbury counter.                  // 1
    Cast take-two on (counter, "passed").  // handed inward — fine

    Define many as a series of stash of number.
    Insert (cast counting-up on (hopper, 100)) into many.
    For each one-stash in many, repeat: State unbury one-stash. Done.
Done.
```

**What you bury in a burrow does not come out of it.** Once the block ends the ground is gone, and so is everything buried in it — carrying the stash out and unburying it later is refused, the same way any closure over rabbit-scoped state is. That is not a restriction bolted onto stashes; it is what burying somewhere *means*.

The name is Turing's, and so is the lesson. He converted his savings to silver, buried it in the woods near Bletchley, and wrote down enciphered directions — then never found it again. The note travelled; the silver did not. A stash is the same shape: the value you hold is the note, and what it points at stays in the ground you buried it in.

---

### Scope

Every `Done.`-bounded block — an `If` arm, a `While` body, a `For each` body, a `Repeat...until` body, a function body — introduces a **lexical scope**. Names declared inside a block do not exist outside it.

**Inner blocks can freely read and modify outer variables:**
```cufet
Define x as 10.
If x is greater than 5, x becomes 20.         ← modifies the outer x
State x.                                      → 20
```

**Inner declarations are local — they do not leak out:**
```cufet-refused
Define x as 10.
If x is greater than 5, define y as 99.       ← y lives only inside this block
State y.                                      ← error: y isn't defined here
```

**Shadowing an outer name via `Define` is a static error by default:**
```cufet-refused
Define x as 10.
If x is greater than 5, define x as 99.       ← TypeException: x already exists in an enclosing scope
```

**Deliberate shadowing requires the `shadow` keyword:**
```cufet
Define x as 10.
If x is greater than 5:
    Define a shadow x as 99.    ← explicit opt-in; shadow x exists only inside this block
    State x.                    → 99
Done.
State x.                        → 10  (outer x is unchanged)
```

Using `a shadow` when no outer name exists is also a static error — the keyword asserts that something is being deliberately overridden.

**For-each iterators are block-local automatically**, even if the name matches an outer variable:
```cufet
Define n as 7.
For each n in range 1 to 3, repeat:
    State n.              ← 1, 2, 3  (the iterator)
Done.
State n.                  → 7  (outer n is restored)
```

**`Try` handler bindings** (`the failure`, `the exception`) are also block-local to their respective handler bodies.

---

## Part III. Data

### Text

`text` values are joined, measured, and built from other values with explicit constructs. `+` is **not** overloaded for concatenation — joining has its own word, and converting a non-text value to text is always explicit (no hidden coercion).

**Joining** — `joined to`, left-associative, chains:
```cufet-fragment
Define greeting as "hello" joined to " world".          → "hello world"
Define full-name as first joined to " " joined to last.
```
Both sides must be `text`. Joining a non-text value directly is a static type error — convert it first.

**Converting to text** — `converted to text`, a postfix construct:
```cufet-fragment
State "Player: " joined to score converted to text.     → "Player: 95"
Define label as score converted to text.                → "95"
```
Works on numbers, facts and bits (all total — every one of them has a text form), and on a series of those or of texts, which converts to what `State` prints: `(1, 2, 3)`. It binds tighter than `joined to`, so `"x: " joined to n converted to text` reads as `"x: " joined to (n converted to text)`.

`converted to` binds to the **result** of a named access, not to its target — `the value of person converted to text` converts the value, as you would expect.

**Interpolation** — `{...}` inside a text literal, which is usually what you want instead of a chain of `joined to`:

```cufet
Define who as "world".
Define count as 3.
State "hello {who}, {count} times".
```
```output
hello world, 3 times
```

A hole holds **any expression**, and its value is converted to text for you — so `{count}` needs no `converted to text`:

```cufet-fragment
Define pat as 0x0F.
Define parts as a series of text with ("a", "b").
State "arithmetic: {count * 2 + 1}".
State "a call: {the length of who}".
State "an element: {item 2 of parts}".
State "a pattern: {pat}".
State "even a nested string: {"inner {who}"}".
```
```
arithmetic: 7
a call: 5
an element: b
a pattern: 0x0F
even a nested string: inner world
```

**A hole takes what `converted to text` takes** — text, number, fact, bits, a chase, and a series of texts, numbers, facts or bits (or a series of such series). A series becomes the text `State` prints for it:

```cufet
Define parts as a series of text with ("a", "b").
Define grid as a series of series of number with (a series of number with (1, 2), a series of number with (3)).
State "the parts: {parts}".
State "the grid: " joined to grid converted to text.
```
```output
the parts: (a, b)
the grid: ((1, 2), (3))
```

That is still narrower than `State`, which prints anything:

```cufet-refused
Define spots as a series of (number or text) with (1, "a").
State spots.
State "the spots: {spots}".
```
```output
That doesn't work: 'converted to text' doesn't work on series of (number or text) values.
Here on line 3, you're trying to convert a series of (number or text) values to text.

Only numbers, facts, bits, a chase and a series of numbers, facts, texts or bits can be converted to text.
```

Write `\{` and `\}` for a literal brace. An empty hole is a parse error rather than an empty string, because it is always a mistake:

```
State "literal braces: \{not a hole\}".     → literal braces: {not a hole}
State "nothing here: {}".                   ← PARSE ERROR: nothing between the braces
```

Interpolation is part of the text literal, so it works **anywhere a text expression does** — not just in `State`:

```cufet-fragment
Define greeting as "hello {who}".
With the file "logs/{who}.txt" open for writing as log:
    Write greeting to log.
Done.
```

**Verbatim text** — `<<...>>`, where **nothing** is interpreted:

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

`"` and `{` are the two characters a quoted literal cannot hold plainly, and they are exactly what JSON, regular expressions, Windows paths and Cufet samples inside documentation are made of. Inside `<<...>>` both are ordinary characters: there are no escape sequences, so a lone `\` is a backslash and `\q` is two characters rather than an error, and there are no interpolation holes, so `{x}` is three characters.

The two forms produce the same kind of value. A verbatim literal is a **spelling**, not a type — everything in this section works on one:

```cufet
Define pattern as <<\d+>>.
State the length of pattern.               → 3
State pattern joined to <<$>>.             → \d+$
If pattern contains <<\d>>, state "yes".   → yes
```

**Nesting** is depth-counted over `<<` and `>>`, the way block comments count `/*` and `*/` — so text that already contains the delimiters can still be wrapped:

```
State <<a <<b>> c>>.        → a <<b>> c
```

It may run across lines, and the line breaks are part of the text:

```cufet
Define note as <<first line
second line>>.
```

**A line break in a literal is one `\n`**, whatever the file is stored as. A CRLF source does not put a `\r` into the text, so `the length of note` is 22 on every platform and a checkout that converts line endings cannot change what a program means. This holds for `"..."` too; it matters most here, because a multi-line verbatim literal is the ordinary way to write one and there is no escape to reach for instead. (A *lone* `\r` is not a line break, so one you write deliberately is kept.)

**There is no interpolation here** — that is the trade for total literalness. Join instead, which is what a hole is doing anyway:

```cufet
Define name as "world".
State <<hello, >> joined to name.          → hello, world
```

> **Text ending in `>` needs the quoted form.** `<<a>>>` closes at the first `>>` and leaves a stray `>` behind. Write `"a>"`. This is the one thing the verbatim form cannot spell.

**Length** — `the length of`, the character count:
```cufet-fragment
State the length of "hello".          → 5
Define n as the length of greeting.
```

> **What a character is.** Every position and count in this section — `the length of`, `the characters from`, `the first`/`last N characters`, and the position `the position of` returns — is measured in **Unicode code points**, identically on both backends.
>
> ```
> State the length of "héllo".         → 5   (six bytes)
> State the length of "👍".            → 1   (four bytes)
> State the characters from 2 to 2 of "héllo".   → "é"
> ```
> A code point is not always what a reader would call one character. `é` can be written as the single code point U+00E9 or as `e` followed by a combining acute, and the second counts as
> **2**. Counting what the eye sees means grapheme clusters, which need the Unicode segmentation tables — a dependency Cufet will not carry into the C it emits. Code points are exact, implementable the same way on both sides, and stated here rather than left to be discovered.

**Converting text to number** — `converted to number`, the inverse of `converted to text`:
```cufet
Define n as "42" converted to number.
If n is not void, state n.                                 → 42
Otherwise, state "not a number".

Define m as ("abc" converted to number but void is 0).     → 0
```
Parsing can fail (`"hello"` isn't a number), so the result is **always a `voidable number`** — even for an obviously valid literal — and must be handled like any other voidable (see [Voidable values](#voidable-values-void-and-voidable-t)). A text value converts successfully iff, after trimming surrounding whitespace, it looks like a Cufet number literal: digits, an optional leading `-`, an optional decimal point followed by more digits, and an optional exponent (`"1.24E-16"`). Anything else — empty text, trailing garbage, multiple decimal points — produces `void`, and so does a number too large to hold. Too many places **rounds**, exactly as the same literal would (see [Arithmetic](#arithmetic)).

**Splitting** — `split by`, into a `series of text`:
```cufet
Define parts as "a,b,c" split by ",".          → "a", "b", "c"
For each part in "alice:bob:carol" split by ":", repeat:
    State part.
Done.
```
The delimiter not being found yields a single-element series holding the whole text. Consecutive, leading, and trailing delimiters produce empty strings — `"a,,b" split by ","` is `"a", "", "b"`; nothing is collapsed or trimmed automatically. An empty delimiter (`split by ""`) is a static error.

**Contains** — `contains`, a boolean substring test:
```cufet
If "hello" contains "ell", state "yes".          → yes
```

**Starts with / ends with** — the same question, asked of one end:
```cufet
If "notes.cufe" ends with ".cufe", state "a Cufet file".     → a Cufet file
If "error: no file" starts with "warn", state "a warning".   → (nothing)
```
Both sides are text, and the answer is a `fact`. Neither word is reserved — each is recognised only between a text and `with` — so `starts` and `ends` stay free as names.

**Finding a position** — `the position of <substring> in <text>`, **1-based**:
```cufet
Define p as the position of "ell" in "hello".    → 2
Define q as the position of "z" in "hello".      → void
```
Returns the position of the first occurrence, or `void` if the substring isn't present — a `voidable number`, handled like any other voidable. There's no `-1` sentinel.

**Substring** — four forms, all **1-based and inclusive**, always returning plain `text` (never voidable — out-of-range inputs clamp rather than fail):
```cufet
State the characters from 2 to 4 of "hello".         → "ell"
State the first 3 characters of "hello".             → "hel"
State the last 3 characters of "hello".              → "llo"
State the characters from 3 to the end of "hello".   → "llo"
```
- An out-of-range-high end **clamps** to what's there: `the characters from 2 to 99 of "hi"` is `"i"`; `the first 10 characters of "hi"` is `"hi"`.
- A backwards range (end before start) yields `""`: `the characters from 5 to 2 of "hello"` is `""`.
- `the first 0` / `the last 0` characters is `""`.
- A character position of `0` or negative is a **mistake, not a clamp case** — it's a static error when the position is a literal, and a runtime error otherwise: `the characters from 0 to 3 of "hello"` doesn't run.
- `the first of <series>` / `the last of <series>` (series ordinal access, see [Series](#series-collections)) are unaffected — the count-and-`characters` shape is what distinguishes the substring forms from plain ordinal access.

**Replacing** — `replace <old> with <new> in <text>`, all occurrences:
```cufet
Define s as replace "a" with "X" in "banana".         → "bXnXnX"
Define deleted as replace "x" with "" in "axbx".       → "ab"
```
An empty replacement is deletion (allowed). An empty target is a static error (when literal — runtime otherwise) — replacing "nothing" is meaningless, the same reasoning as `split by`'s empty-delimiter error. If `<old>` isn't found, the text comes back unchanged.

**Case** — `<text> in uppercase` / `<text> in lowercase`:
```cufet
State "Hello" in uppercase.        → "HELLO"
State "Hello" in lowercase.        → "hello"
```
Uses default (invariant, culture-independent) case rules — not locale-sensitive. Only upper/lower this slice; title-case and capitalize-first are deferred.

**Full Unicode, identically on both backends.** `"héllo" in uppercase` is `HÉLLO` whether you run it or build it: the two read one shared case table rather than casing text twice, so they cannot drift apart.

```cufet
State "héllo" in uppercase.        → "HÉLLO"
State "ΑΣΠΙΔΑ" in lowercase.       → "ασπιδα"
State "МОСКВА" in lowercase.       → "москва"
```

> **Note:** this is *simple* case mapping, so one character always becomes exactly one character. `ß` stays `ß` rather than becoming `SS`, the `ﬁ` ligature stays whole, and the Turkish pair `ı`/`İ` is left alone rather than mapped to a side — invariant rules do not pick a locale, and picking one silently would be worse than leaving them. Casing never changes a text's length in characters.

> **Note:** `in` is also used to lead the map-set statement (`In ages, the entry for "x" becomes ...`) and inside `the entry for K in M` / `the position of S in T`. These don't collide: `in uppercase`/`in lowercase` is only recognized when `in` is immediately followed by `uppercase` or `lowercase` — any other use of `in` is left alone for its own construct.

**Trimming** — `<text> trimmed`, strips whitespace from both ends:
```cufet
State " hello " trimmed.           → "hello"
```
Standard whitespace (spaces, tabs, newlines). Leading-only / trailing-only trim are deferred. All three operations chain naturally with each other and with the rest of the text toolkit: `raw trimmed in uppercase`.

**Character classes** — `<text> is alphabetic`, `<text> is numeric`, `<text> is whitespace`, and each with `is not`:
```cufet
State "héllo" is alphabetic.       → true
State "2026" is numeric.           → true
State " \t" is whitespace.         → true
State "a1" is alphabetic.          → false
State "" is numeric.               → false
```
Every character has to be in the class, and empty text is in none. Alphabetic means any letter, in any script, whether or not it has a case: `中` and `ب` are alphabetic. Numeric means decimal **digits** only, in any script (`٣` is one), so `½` and `Ⅻ` are not numeric. Neither are `"1.5"` or `"-3"`: `is numeric` asks about characters, not whether the text converts to a number. Whitespace is the 25 characters Cufet itself skips as space. Both backends read one table, as casing does, so the answers cannot differ between running and building.

`alphabetic`, `numeric` and `whitespace` are reserved words.

**Code point** — `the code point of <text>`, the number Unicode gives a character:
```cufet
State the code point of "A".       → 65
State the code point of "é".       → 233
```
The text must be exactly one character. Anything else stops the program when it runs, since a text's length is usually not known before then. `code` and `point` are not reserved.

---

### Range

`range <start> to <end>` produces a materialized `series of number` — sugar so you don't build a numeric span by hand:
```cufet
For each n in range 1 to 100, repeat:
    State n.
Done.

Define hundred as range 1 to 100.        ← also valid anywhere a series goes
```

- `start` and `end` are number expressions (`range 1 to n`, `range x to y`).
- The optional article reads naturally: `range 1 to 100` or `the range 1 to 100`.
- **Inclusive of both ends:** `range 1 to 100` is `1, 2, ..., 100`.
- **Ends below where it starts ⇒ EMPTY.** With `n` at 0, `range 1 to n` is nothing at all, which is what makes `For each n in range 1 to the number of xs` right over an empty series. It does not turn around. (Written out with both ends as numbers, it is refused instead: see below.)
- **To count down, say so:** `(range 1 to 100) sorted in reverse`. A range is an ordinary series, so the operation that reverses one is the operation that reverses this. The brackets are needed: without them, `sorted in reverse` reads as part of the end, `100`.
- It produces an ordinary `series of number` — all series operations apply.

**A range written with both ends as literals, ending below where it starts, is refused** rather than quietly being empty, because it can only be a mistake. Where the fault is visible on the line, it is said out loud.

```cufet-refused
For each n in range 100 to 1, repeat:
    State n.
Done.
```

With a computed end there is nothing to refuse and empty is simply the right answer.

A range plus `for each` covers everything a C-style counter loop would: there is no separate index-loop construct, because iterating `range 1 to 100` is the same thing, read more plainly.

**Stepping** — `counting by <step>` is an optional suffix that changes the increment from the default of 1:
```cufet
For each n in range 1 to 10 counting by 2, repeat:
    State n.
Done.                                       → 1, 3, 5, 7, 9

Define halves as range 1 to 2 counting by 0.5.    → 1, 1.5, 2
```
- `step` is always a **positive magnitude**, and a range only ever counts up — the step says by how much, never which way. `range 10 to 1 counting by 2` is not a descent; with both ends written out like that it is **refused**, on the same rule as a range without a step. Reverse the result to go down.
- The end is included only if the step lands on it exactly; otherwise the range stops at the last value still within bounds (`range 1 to 10 counting by 2` is `1, 3, 5, 7, 9` — `10` is skipped).
- Decimal steps are allowed.
- `counting by 0` or a negative step is an error — caught statically when the step is a literal, at runtime otherwise.

---

### Series (collections)

Ordered, homogeneous collections.

**Literals:**
```cufet-fragment
Define scores as a series with (90, 85, 70).
Define tags   as a series of text with ("sedan", "coupe").
Define ops    as a series of number function given (the number) with (double, triple).
```

The element type is inferred from the elements, or declared explicitly after `of`. Empty series require an explicit annotation:
```cufet
Define log    as a series of text.
Define counts as a series of numbers.
Define fleet  as a series of records like (the text make, the number year).
```

**Access:**
```cufet-fragment
State the first of scores.
State the third of scores.
State the last of scores.
State item 2 of scores.
State item n of scores.        ← n is any expression
```

**Length:**
```cufet-fragment
State the number of scores.
```

**Mutation:**
```cufet-fragment
Insert 100 into scores.                       ← append
Insert 100 into the start of scores.          ← prepend
Insert 100 after the second item of scores.   ← insert after position
Insert 100 after item n of scores.

Remove the first item from scores.         ← by position
Remove item n from scores.
Remove 85 from scores.                     ← by value (first occurrence)
```

**Element assignment:**
```cufet-fragment
The first of scores becomes 100.
The item n of scores becomes 100.
The last of scores becomes 100.
```

Out-of-bounds access or assignment produces a readable runtime error.

Series are **reference-typed** — assigning a series to a new name shares it (in contrast to records and objects, which copy). See [Type system](#type-system).

---

### Maps

Typed key→value collections. Keys are one type, values are one type (homogeneous, like series).

**Type:** `a map from text to number` — text keys, number values.

**What may be a key: a scalar, or a record of keys.** A number, text, a fact, a bit pattern, or a record whose every field is one of those — nested as deep as you like:

```cufet
Define grid as a map from record like (number, number) to text.
In grid, the entry for a record with (2, 3) becomes "treasure".
State the entry for a record with (2, 3) in grid.               ← "treasure"
```

**A record SHAPE is written `record like (…)`** wherever it stands on its own — as a map key here, and as a series element in `a series of records like (number, number)`. The `with` form is the one that carries a name, and the name sits between the word and the shape: `given (the record spot with (number, number))` declares a parameter called `spot`.

**A wrapper is a key when what it holds is** — `a map from voidable number to text`, or `a map from (number or text) to text` for a table that files `7` and `"seven"` alike. An *open* union is refused, because it can hold anything ever widened into it.

A record key is compared by its CONTENTS, so a second record holding the same values finds the same entry. Named fields compare regardless of the order they were written, exactly as they do under `is`, and a bit pattern compares on its value alone — `0xA` finds what `0b1010` stored.

A series, a map, an object or a matrix cannot be a key, and a record holding one cannot either. The reason is that they can be **changed** after they are used as a key: alter the key and the entry it was stored under can never be found again. A record is safe for the mirrored reason — it is deep-copied when bound, so the map holds a key nobody else can reach in and alter.

**Construction:**
```cufet-fragment
Define ages as a map with ("alice" : 30, "bob" : 25).           ← populated, inferred types
Define ages as a map from text to number with ("alice" : 30).   ← populated, typed
Define ages as a map from text to number with ().               ← empty, typed
Define ages as a map from text to number.                       ← empty, typed (same thing)
```

**`with ()` is optional once the types are given** — `a map from text to number.` is an empty typed map, matching `a series of number.`, `a catalogue of (number or text).` and `an atlas from text to (number or text).`, which all read the same way. The clause is still required without the types, since `a map.` has neither an annotation nor entries to infer from.

**Lookup** — returns `voidable <value-type>` (the key might be absent):
```cufet-fragment
Define alice-age as the entry for "alice" in ages.        ← a voidable number
Define alice-age as from ages, the entry for "alice".     ← the same, map first
Define alice-age as from the map ages, the entry for "alice".   ← explicit form
```

The map-first form exists because **writing** a map has only that order — `In ages, the entry for "alice" becomes 30` — so without it, reading and writing the same entry would have to be said in opposite orders.

**Set** — reuses `becomes`:
```cufet-fragment
In ages, the entry for "alice" becomes 30.
```

**Presence:**
```
If ages has a key for "alice", ...        ← is the key present?
If ages has an entry for "alice", ...     ← is the value present (not void)?
```
For an ordinary (non-voidable-valued) map these two questions always agree — a present key always has a real value. They only **diverge** for a voidable-valued map (below): a key can be present with its value explicitly `void`, in which case `has a key` is true but `has an entry` is false.

**Voidable values** — a map's value type can itself be `voidable V`:
```cufet
Define ages as a map from text to voidable number.
In ages, the entry for "alice" becomes 30.
In ages, the entry for "bob" becomes void.        ← present key, void value
```
A lookup always returns a **flat** `voidable V` — never `voidable voidable V`, even when the map's value type is already voidable. The nesting never surfaces. This means a plain lookup can't tell "key absent" apart from "key present, but its value is void" — both produce `void`. Distinguish them with `has a key` first, then look up:
```cufet-fragment
If ages has a key for "bob":
    Define v as the entry for "bob" in ages.      ← void here means the VALUE is void
    If v is not void, state v.
    Otherwise, state "present, but void".
Done.
Otherwise, state "no such key".
```

**Remove and size:**
```cufet-fragment
Remove "alice" from ages.
State the size of ages.
```

**Iterate** — each element is a `mapping` (a key/value pair), in the order the keys were first added. Removing a key leaves the rest in that order, and a key added afterwards goes on the end:
```cufet-fragment
For each mapping in ages, repeat:
    State the key of mapping.
    State the value of mapping.
Done.
```

Maps are **reference-typed** (like series).

**The canonical lookup pattern** — name the lookup, check it, use it:
```cufet-fragment
Define alice-age as the entry for "alice" in ages.
If alice-age is not void, state alice-age.
Otherwise, state "Sorry, no entry.".
```

---

### Records

Anonymous, structural data — a bundle of named and/or positional fields.

**Construction:**
```cufet
Define car as a record with ("hatchback", the make "Honda", the year 2021).
```

Positional fields come first; named fields (introduced with `the`) come after. Mixed order is a parse error.

**Access:**
```cufet-fragment
State the first of car.             ← positional: "hatchback"
State the make of car.              ← named: "Honda"
State the make of the spare of car. ← chained / nested access
```

**Mutation:**
```cufet-fragment
The make of car becomes "Toyota".         ← named field
The first of car becomes "coupe".         ← positional ordinal
The item n of car becomes "coupe".        ← positional parametric
```

Assigning the wrong type to a field is a static type error.

**A position held in a name** — `item n of car` — is only known when the program runs, so the checker cannot tell which field it is. Reading one gives the type every positional field has, or, when they differ, their union, which you narrow like any other:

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

Changing one is refused unless the new value fits every positional field: `The item n of pair becomes "b".` is refused, because the second field holds a number. A position out of range stops the program when it runs, as a series item does. The same holds for an object's positional fields.

**Value semantics** — records copy on assignment; assigning a record to a new name gives an independent copy:
```cufet-fragment
Define truck as car.
The make of truck becomes "Toyota".
State the make of car.              → Honda    (unchanged)
```

**Records in function annotations:**
```cufet
Bind text to make-of, given (the record vehicle with (text, the text make)):
    Return the make of vehicle.
Done.
```

**Series of records:**
```cufet
Define fleet as a series with (
    A record with (the make "Honda",  the year 2021),
    A record with (the make "Toyota", the year 2019)).

Define inventory as a series of records like (the text make, the number year).
Insert a record with (the make "Ford", the year 2022) into inventory.
```

A populated series infers its shape from the elements; an empty one declares it with `like (...)`. Either way, `Insert` enforces structural matching.

**Equality:**
```cufet-fragment
If rec1 is rec2, state "same".
If rec1 is not rec2, state "different".
```
Two records are equal iff all fields are equal by value — named fields compared by name (order-insensitive), positional fields by position, recursively. Records of different shapes can't be compared: a compile-time type error. Series fields compare element-wise by value.

---

### Catalogue and atlas (heterogeneous collections)

**Catalogue** — a series whose element type is a union: a heterogeneous ordered collection.

**Closed** (declared element type):
```cufet-fragment
Define items as a catalogue of (number or text) with (42, "hello").
Define items as a catalogue of (number or text).    ← empty
```

**Open** (any element type):
```cufet-fragment
Define items as a catalogue with (42, "hello", (1 = 1)).
Define items as a catalogue.   ← empty open catalogue
```

Retrieval yields a union value — narrow before using type-specifically:
```cufet-fragment
Define first as the first of items.
If first is a number, state first + 1.
Otherwise, state the length of first.
```

All series operations apply: ordinal and parametric access, `the number of`, `Insert`, `Remove`, `for each`, element assignment. `Insert` enforces the declared union type; inserting a value outside the union is a static type error. Open catalogues accept any element type.

---

**Atlas** — a map whose value type is a union: a heterogeneous typed key→value collection.

**Closed** (declared key and value type):
```cufet-fragment
Define mp as an atlas from text to (number or text) with ("x" : 42, "y" : "hello").
Define mp as an atlas from text to (number or text).    ← empty
```

**Open** (text keys, any value):
```cufet
Define mp as an atlas.
```

Retrieval yields a `voidable (union)` — the absent-key void composes with the union value type:
```cufet-fragment
Define v as the entry for "x" in mp.   ← voidable (number or text)
If v is not void:
    If v is a number, state v + 1.
Done.
```

All map operations apply: `the entry for`, `has a key for`, `has an entry for`, `becomes` (set), `Remove`, `the size of`, `for each`. Value-setting enforces the declared union type; the open atlas accepts any value, under a text key.

Atlases are **reference-typed** (like maps and series).

---

### Bit patterns (`bits`)

A **bit pattern is not a quantity.** `0o755` is three permission triples, not "seven hundred and fifty-five"; `0xFF` is eight set bits, not a count of anything. So `bits` is its own type, and bitwise operations live here and are absent from `number`.

That separation is what keeps the type well behaved. In a language where you flip the bits of a decimal, `not 5` comes out as `-6` — correct, and baffling. Here it cannot be written at all.

#### Writing one

```cufet
Define mask as 0xFF.    // hex
Define flag as 0b1010.  // binary
Define mode as 0o755.   // octal
```

`_` groups digits and is dropped: `0xDE_AD_BE_EF`, `0b1010_1010`. It is allowed **only** in these bases — grouping here is structural (nibbles, bytes, permission triples), while in decimal it is cosmetic and in a fraction it marks nothing.

There is **no bare-zero octal**: `0755` is seven hundred and fifty-five. Octal must say `0o`.

A value **prints in the base it was written in**, and hex digits print uppercase.

#### Width comes from the digit count

This is the one rule that is unlike other languages. In C, Java, Rust, Go and Python, `0x0F` and `0xF` are the same value and width belongs to the declared type. Here the digits *are* the width:

```cufet
State 0xF.    // 0xF    — 4 bits
State 0x0F.   // 0x0F   — 8 bits
State 0x000F. // 0x000F — 16 bits
```

They compare **equal** — equality is on the value — but they display differently, and the width is what `not` flips within. Zero-padding hex to a byte boundary is already a habit; here it carries meaning.

The ceiling is **64 bits**, which covers every C flag set, file mode and address there is.

#### Gates

A 32-bit AND *is* 32 AND gates side by side, so the same words serve a `fact` (one bit) and a `bits` value (N of them):

```cufet
State 0xFF and 0x0F.       // 0x0F  — mask
State 0xF0 or 0x0F.        // 0xFF  — set
State 0b1100 xor 0b1010.   // 0b0110
State not 0xFF.            // 0x00
```

Clearing a bit is `and not`, which is the only clean way to unset one:

```cufet
Define flags as 0b1111.
State flags and not 0b0100. // 0b1011
```

`xor` works on facts too. Precedence is `and` > `xor` > `or`.

**Gates refuse numbers.** `5 and 3` and `not 5` are type errors.

#### The left operand decides how the result looks

In real bit code the left operand is the accumulator — `flags or MASK` — so its base and width are the ones that survive:

```cufet
State 0xFF and 0b1010.   // 0x0A
State 0b1010 and 0xFF.   // 0b1010
```

A result **widens** when the value needs more room and never truncates. It does not shrink back afterwards, so a value that has grown stays wide.

#### Arithmetic

`+ - * / %` all work, with **`/` as integer division** — `0x07 / 0x02` is `0x03`, where `7 / 2` is `3.5`. Ordering comparisons work too. Unary minus is refused: bits are unsigned.

A result with **no representation raises**, exactly as division by zero does — `0x00 - 0x1` would be negative, `0xFFFFFFFFFFFFFFFF + 0x1` does not fit. They are exceptions rather than value-level failures, because a failure would ride in the type as `bits or failure` and force an unwrap after every masking expression.

#### Shifts

```cufet
State 0b0001 shifted left by 3.   // 0b1000
State 0xFF shifted right by 4.    // 0x0F
```

The amount is a **number** — it counts positions, a quantity, like the `3` in `item 3 of s`. It must be whole and non-negative.

Left shifts widen so nothing is lost; **right shifts discard the low bits**, which is what a right shift is rather than a failure. Being unsigned, there is no arithmetic-versus-logical right shift to choose between.

`left` and `right` are **not reserved** — `the left of node` still works.

> **A shift does not add width the value does not occupy.** A result's width is the same rule everything else follows — the left operand's width, raised to fit the value — so a shift widens only when the value grows into the new positions. Leading zeros survive when there is a width to inherit them from, and cannot appear when there is not:
>
> ```
> State 0b00001111 shifted left by 2.   // 0b00111100 — width 8 inherited, zeros kept
> State 0b1 shifted left by 2.          // 0b100
> State 0b0 shifted left by 2.          // 0b0        — NOT 0b000
> ```
> The last one is the edge. `0b0` is one digit wide, the value stays zero however far it is shifted, and a width is only ever carried by the pattern — so there is nothing to widen. When the leading zeros are the point, say the width: `0b0 at 3 bits` is `0b000`.
> This matters most when a program computes codes of varying length — a Huffman table, a bit-packer — where the width is data rather than decoration. `the width of` reads a width back as a number, and `at … bits` states one: see *A width is data*, below.

#### Crossing over

No implicit conversion, in either direction:

```cufet
State 255 converted to hex.      // 0xFF
State 10 converted to binary.    // 0b1010
State 0xFF converted to number.  // 255
State 0xFF converted to text.    // "0xFF"
```

`bits converted to number` **can never fail** — 64 bits always fits a number's 96-bit mantissa — so it gives a plain number rather than a voidable. The other direction raises if the number is not whole, is negative, or is past 2⁶⁴.

This is what lets a **computed** value be shown in hex:

```cufet
Define total as 200 + 55.
State total converted to hex.  // 0xFF
```

To restate a pattern in a different base, route through a number: `x converted to number converted to binary`.

`hex`, `binary` and `octal` are not reserved words.

#### A free consequence worth knowing

C's most famous precedence bug is `a & b == c`, which silently parses as `a & (b == c)`. Cufet has the same precedence, but the mis-parse produces `bits and fact` — **a type error**, caught at compile time rather than computing quietly wrong answers.

#### Storing one

A `bits` goes anywhere a value goes — an object field, a series element, a map value, a `voidable`, a union case, a channel. Carrying a pattern alongside something else is the usual shape, because a pattern on its own rarely says what it is *for*:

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

**A width is data.** A program reads it back with `the width of`, and states one with `at … bits` — the only way to ask for leading zeros no operand held. Widening always works; narrowing is refused when it would drop a set bit.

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

See [`examples/systems/permissions.cufe`](../examples/systems/permissions.cufe) for a worked Unix-permissions program using all of this.

---

## Part IV. Objects and functions

### Objects

Named, nominal types that bundle data with behavior. Where records are *data* (interchangeable by shape), objects are *things* (identity by name).

**Definition:**
```cufet
Define object vehicle with (the text make, the number year).
```

With methods:
```cufet
Define object vehicle with (the text make, the number year):
    Bind void to describe:
        State one's make.
    Done.
Done.
```

Inside a method body, `one` refers to the receiver object (`one's make`).

**A type that carries nothing says so once.** `with ()` may be dropped when there are no fields, and so may the `{ }` when there is nothing to put in it — the same rule maps already follow, where `a map from text to number.` is an empty typed map:

```cufet
Define object red.
Define light as a new red.
```

That is what makes a closed union usable as an **enumeration**, and a stronger one than a separate `enum` construct would be — `Judge` over a closed union proves every case is handled, so `Otherwise` is optional and a missing case is a static error:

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

**Instantiation** — `{}` literal:
```cufet-fragment
Define car as a new vehicle { the make "Honda", the year 2021 }.
```

**Access:**
```cufet-fragment
State car's make.               ← possessive: "Honda"
State the make of car.          ← named: "Honda"
```

`the first of` reaches a positional field, one declared without a name (`with (text, the number year)`). `vehicle` has none, so `the first of car` is refused.

**Leaving a blank** — a definition can leave the type of something to be said later. The blank is a name you choose, and `of` marks it:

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

`a stack of number` reads like `a series of number` because it is the same shape. Each filling is its own type: `counts` holds numbers and `names` holds text, and neither can take the other's.

More than one blank works, since you name each:

```cufet
Define object pair of left-thing of right-thing with (
    the left-thing one-side, the right-thing other-side).

Define p as a new pair of number of text { the one-side 7, the other-side "seven" }.
```

A definition with a blank is not itself a type — `a stack` on its own is refused, because it does not say what it holds.

**A function can leave a blank too.** There is no slot to name it in, so the signature introduces it: a type name that names nothing, used at least **twice**. The call works out what fills it:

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

Used **once**, a name is a spelling mistake rather than a blank — `given (the nubmer n)` is an unknown type, as it should be. A blank must also appear in something you pass in, since that is where its filling is read from; and it has to mean the same type everywhere it appears in one call.

**Function-valued fields** — a field may hold a function, written the way a function-typed parameter is: the return type, `function`, the field name, then an optional `given (…)`:
```cufet
Define object box with (the number function twice given (a number), the void function log).

Define b as a new box {
    the twice a function given (the number x): Return x * 2. Done,
    the log   a function: State "logged". Done
}.

Define t as the twice of b.
State cast t on (6).                    → 12
```
The name sits between `function` and `given`. `void` is available there as the return type (`the void function log`) but is not a field type on its own.

**Read-only fields** — `permanently` after the field name, the same place it goes on a `Define`:
```cufet-refused
Define object user with (the text id permanently, the text name).

Define alice as a new user { the id "u-1", the name "Alice" }.
The alice's name becomes "Alicia".      ← fine, name is an ordinary field
The alice's id becomes "u-2".           ← refused, id is permanent
```

The field is set when the object is made and never changes after. It is per-field, so other fields on the same object stay writable, and it is the same `permanently` that fixes a binding — shallow in the same way, fixing the field rather than what it holds.

A setter cannot be used to get around it, and that is deliberate: setters are infallible, so one guarding an id could only ignore a bad write rather than refuse it out loud. The same refusal applies inside the object's own methods (`one's id becomes …`) and to a field inherited through an embed.

**Fields with a default** — `with default <value>` after the field name, the same trailing place `permanently` goes. A construction site may then leave the field out:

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

**An object still has no unset state.** Every field is set on every object — what changed is only who wrote the value down. Defaults are per-field and opt-in: a field without one is exactly as mandatory as it was, and leaving it out is the same refusal it always was.

⚠ **The default is filled in at each construction site, not computed once.** So a default that builds something gives every object its own:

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

The default may be any expression of the field's type, and a mismatched one is refused **where the type is defined** rather than where an object is built — that is the sentence that is wrong. `default` is not a reserved word; nothing else can follow a field's name, so it costs no name.

Pairs with `when` for the value:
```cufet-fragment
Define account-fee as a new account { the fee 0 when member is true, otherwise 25 }.
```

**Method dispatch:**
```cufet-fragment
Cast describe on car.                   ← verb-first, no extra args
Cast car's describe.                    ← possessive
Cast steer on (car, 90).                ← with arguments: object first, then params
Cast car's steer on (90).               ← possessive form with arguments
```

A method call uses the same syntax as a function call — the object is the first argument in `on (...)`, with the method's declared parameters following.

**Mutation** — value-on-assignment, mutable-in-place (the same "struct model" as records):
```
The year of car becomes 2022.           ← direct
```
Inside a mutating method, `one's year becomes ...` changes the actual instance the method was called on. Assigning a value to a copy leaves the original unchanged.

**Nominal typing** — two objects with identical fields but different names are different types. Unlike records, shape alone is not identity; the type name is.

**Value semantics** — objects copy on assignment, the same as records.

**Equality:**
```cufet-fragment
If car1 is car2, state "same car".
If alice is not bob, state "different people".
```
Two objects are equal iff they are the same type and all fields are equal by value — including all promoted (embedded) fields, compared recursively through the embedding chain. Objects of different types can't be compared: a compile-time type error.

#### Embedding (composition)

An object can embed another and promote its fields and methods — composition that gives the convenience of reuse without inheritance:

```cufet-fragment
Define object customer with (the number balance) and as a person.
```

`customer` embeds a `person` and promotes its members. Access reaches through automatically (transitively, through any chain):
```cufet-fragment
State the name of customer.             ← reaches the embedded person's name
Cast greet on customer.                 ← reaches the embedded person's method
```

Construction is **flat** — the object's own fields and all promoted fields are supplied together in one `{...}`:
```cufet-fragment
Define alice as a new customer {
    The balance 100,
    The name "Alice",
    The age 30
}.
```

A name collision between an object's own member and a promoted one is a compile-time error; disambiguate via the type-name handle (`the name of the person of customer`).

Embedding **promotes members; it is not subtyping** — a `customer` is not accepted where a `person` is expected.

#### Interfaces (polymorphism)

An interface is a contract — a set of method signatures an object must have. It provides polymorphism without a hierarchy.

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

An object declares conformance explicitly, and it is statically enforced:
```cufet-fragment
Define object street-racer with (the text name) and driver.
```

An interface name is usable as a type — a parameter typed by an interface accepts any conforming object:
```cufet-fragment
Bind void to take-lap, given (the driver racer):
    Cast steer on (racer, 90).
    Cast accelerate on (racer, 100).
Done.
```

Conformance **is a flat compile-time check, not subtyping** — no variance is introduced; objects do not become subtypes of one another.

**Default methods.** An interface can supply a body as well as a signature, with `unto <interface>`. Every conforming type gets it, and a type that writes its own version wins:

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

`square` never writes a `describe` and still has one. Inside a default, `one` is the *conforming object*, not the interface — so a default reaches that type's own fields and methods, and specialises per conformer. Call a contract method with `cast area on one`; `one's area` without `cast` is refused, because a method is used by calling it.

- **A default satisfies conformance** — an interface's method list is what a conformer ends up with, not what it must write.
- **A type's own method beats the default**, whether nested, `unto`, or promoted through an embedded type.
- **Two interfaces supplying the same defaulted name to one type is refused**, unless the type writes its own — which beats both.
- **Interfaces do not conform to interfaces.** No hierarchy, deliberately.

> **Note:** the default's body lives in its own `Bind … unto` block, which is hoisted and may sit anywhere in the file — so reading the interface's method list does not tell you which methods already have bodies. Putting defaults next to their interface is a strong suggestion, not a rule.

#### Methods defined outside the object body (`unto`)

A method can be declared *outside* its object's definition — attached with `unto <type>` — for code organization (grouping related methods elsewhere, splitting a large type across locations). It is **identical in every way** to a method nested in the definition; only the declaration location differs:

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

- `unto <type>` goes right after the method name, before the optional `, given (...)` parameter clause: `Bind void to steer unto racer, given (the number angle): ... Done.`
- Sees `one` (the receiver) and the object's fields exactly like a nested method. Called identically too — `Cast greet on alice`, `Cast alice's greet` — indistinguishable at the call site from a nested method.
- **Hoisted, order-independent** — the `unto` method may appear before or after `Define object <type>` in the file.
- **Your own object types and interfaces only.** `unto` on an undefined name is a static error. This is not foreign-type extension and not overloading. `unto <interface>` means something different — it supplies a *default* for every conformer, described under [Interfaces](#interfaces-polymorphism) above, rather than attaching a method to one type.
- **Method names are unique per type, regardless of where declared.** Two methods of one name on the *same* type are a static error, whether both are nested, both are `unto`, or one of each. The same name `unto` *different* types is fine — there's no shared namespace across types.
- **Satisfies interface conformance** exactly as a nested method would — the conformance check looks for "does the type have a matching method?", not "where was it declared?"
- **A definition that leaves a blank takes `unto` two ways.** Naming the template attaches the member to every filling; naming one filling attaches it to that filling alone:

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

  A member written unto the template is written against the blank, exactly like one nested in the definition, and `element` is replaced per filling. A member written unto one filling is written against the concrete type — which is what lets `total` add its items up, something no body written for every filling could do. `cast total on <a stack of text>` is refused: that type does not have it.

  A filling cannot redeclare a member the template already gives it — the same "unique per type" rule as everywhere else, reported when the filling is made.

#### Getters and setters

A **getter** is a computed read-only property. Callers access it exactly like a stored field — no distinction at the call site (Dart-style uniform access):

```cufet-fragment
Define object circle with (the number radius):
    Get area as number:
        Return one's radius * one's radius * 3.14159.
    Done.
Done.

State circle's area.         ← calls the getter; indistinguishable from a field
State the area of circle.    ← same
```

- `Get <name> as <type>:` declares a getter inside the object body. `Get <name> unto <type> as <type>:` declares it outside (same semantics, pure organization).
- The body must return a value. `Get ... as void:` is a parse error.
- A getter name cannot collide with a stored field on the same type — a static error.
- Getters are **infallible** — no `return a failure`.

A **setter** intercepts assignments to a named property:

```cufet-fragment
Define object temp-sensor with (the number celsius):
    Set display given (the number v):
        One's celsius becomes v.
    Done.
Done.

The display of sensor becomes 100.    ← fires the setter
```

- `Set <name> given (the <type> <param>):` intercepts `obj's <name> becomes value` and `the <name> of obj becomes value`. `Set <name> unto <type> given (...):` is the outside-body form.
- **Infallible** — a setter may clamp, convert, normalize, or ignore a value by returning before it writes one, but it cannot fail. A bad value that has to be refused out loud is refused by the caller, before the assignment.
- Inside the setter body, `one's <this-name> becomes X` writes directly to the underlying storage, bypassing the setter (no infinite recursion).

**Give both the same name and you have a two-way property.** Nothing special is needed — a getter and a setter declared on one name simply meet, and the property becomes readable and writable. It need not correspond to any stored field:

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

The fahrenheit of sensor becomes 32.   ← fires the setter
State sensor's celsius.                ← 0, written through
State sensor's fahrenheit.             ← 32, read back
```

`fahrenheit` is stored nowhere. The object holds one number, `celsius`, and the pair presents a second view of it that reads and writes like an ordinary field. This is the whole of what other languages call a property, and it falls out of the two declarations rather than needing a third form.

Either half may stand alone: a getter with no setter is read-only (`circle's area` above), and a setter with no getter is write-only.

#### Named makers

A named maker is a function that builds and returns an object — a *constructor*, in the C++ or Java sense. It is declared with `making a <type>` in the return-type slot:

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

- `Bind making a <type> to <name>[, given (<params>)]:` — the implicit return type is `<type>`.
- Fallible form: `Bind making a <type> or failure to <name>:` — the body may `return a failure ...`.
- Called via the standard `Cast <name> on (args)` syntax — no new call syntax.
- A type can have multiple named makers; the `{...}` literal is still available.

#### Unmakers

An unmaker runs automatically when a **binding** goes out of scope — a *destructor*, or Rust's `Drop`. It is RAII at the `Done.` that closes the block the name was declared in:

```cufet-fragment
Bind unmaking a conn to disconnect:
    State "closing " joined to one's host.
    Cast close on one.
Done.

If 1 is 1:
    Define db as cast open-conn on ("localhost").
    Cast query on (db, "SELECT 1").
Done.                              ← unmaker fires here, before leaving the block
```

Rules:

- `Bind unmaking a <type> to <name>: ... Done.` — top-level only, no parameters.
- **One per type** — a second unmaker for the same type is a static error.
- **Infallible** — `return a failure` in the body is a static error. For cleanup that *can* fail, expose a fallible method (`close`/`flush`/`commit`) and call it *before* the scope ends. Relying on the unmaker for fallible cleanup risks silent data loss — the unmaker swallows all outcomes.
- **LIFO order** — when multiple objects in the same scope have unmakers, they fire in reverse definition order (last-defined, first-destroyed).
- **Every way out of the block fires them** — reaching its `Done.`, a `Stop.`, a `return`, an exception caught further out, and an exception that is never caught and ends the program. A dying program still unmakes what the blocks it is leaving hold.
- **A task body is a block** — an object defined at the top of `Have <rabbit> start a task:` is unmade at that task's `Done.`, whether the task finishes or faults.
- ⚠ **A function or method BODY is NOT a block, and its own `Define`s are never unmade.** Neither is the program's top level. The same object declared in an `If` or a loop fires its unmaker, and declared directly in a function body fires nothing — in both backends. Only the task body above is the exception. So a function that opens a resource and lets it fall out of scope LEAKS it, which is the case this feature exists for. The workaround is a block: wrap the binding in `If`, a loop, or a rabbit, and it fires at that `Done.` This is a known limitation with a prerequisite of its own — a value being RETURNED is not exempt from its scope's unmakers today, so simply firing them here would destroy what a function hands back. See DESIGN, *Objects: lifetime and accessors*, for the four reasons this is the behaviour rather than a bug.
- **`one` is the object being destroyed** — its fields and methods are accessible via `one's <field>` and `Cast <method> on one`.
- **Ownership rule** — destroy what you opened, not what you borrowed. A resource passed in from outside is the caller's responsibility; closing it in the unmaker is a double-close bug.
- **It is a hook on the BINDING, not on the object** — which is what the ownership rule above is really telling you, and it is worth saying outright. `Define copy as original.` copies the object, so two names exist and the unmaker fires **twice**. An object reached without a `Define` — a temporary, an element of a series, a field of another object — has no declaring block, so its unmaker **never** fires. Cufet does not track who owns a resource; you do.
- ⚠ **An unmaker may run MORE THAN ONCE per logical object, so write it to be ID—POTENT.** A copy fires it twice; a value returned out of the block it was declared in is unmade on the way out and handed over anyway. **Safe** for hooks that can repeat — logging, flushing, marking, setting a flag. **Unsafe** for release that cannot — closing a file by name, releasing a lock, decrementing a count. For those, expose a method and call it where you can see it happen. This follows from what an unmaker IS: a per-binding scope-exit hook, not an ownership destructor. Cufet objects are value types with no identity, so there is no unique owner to give the release to, and unmaking is not deallocation — the arena owns the memory and exposes no `free`, which is why a repeat is observable but never a double-free.

---

#### Recursive shapes

A tree needs a node that holds nodes. Written directly, that is refused:

```cufet-refused
Define object node with (the text label, the voidable node next).
```

An object is a **value** — its fields are stored inline, one after another. A node containing a node contains a node, and so on with no end, so the type has no finite size. Wrapping it in `voidable` changes nothing: `voidable node` still has to reserve room for a whole node. The same is true of a record containing one, or a catalogue case.

**Hold the children in a container instead.** A series is a *reference* — the object stores a pointer to elements that live elsewhere — so the type closes:

```cufet
Define object node with (the text label, the series of node children).
```

That is the whole rule. The indirection is what makes a recursive shape possible, and a container is how Cufet spells indirection.

**A worked tree**, evaluating `2 + 3 * 4` — this is [`examples/structures/arbtree.cufe`](../examples/structures/arbtree.cufe):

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

Three things fall out of the shape:

- **A leaf is a node with no children**, not a different type. `a series of expr` with no `with (…)` is the empty one.
- **Children can be attached later.** A node's `children` is an ordinary series, so `Insert kid into the children of parent.` works and the tree can be grown top-down.
- **But a child is stored by copy.** Objects are values, and a series holds what it was given — not a link to it. So this prints `after` then `before`:

  ```cufet-fragment
  Insert kid into the children of parent.
  The kid's label becomes "after".
  State kid's label.                                    ← after
  State the label of item 1 of the children of parent.  ← before
  ```

  Finish a subtree before attaching it. Editing a node after it is in the tree edits the one you are holding, not the one the tree has.

**`cufet check` refuses the `voidable` shape**, so a program says no in the same words however it is run:

```
That doesn't work: 'node' contains itself, and a value of it would have no fixed size. …
Hold the nested values in a container instead: 'the series of node children' works,
because a series is a reference.
```

**For a plain sequence, use a series.** The recursive shape earns its keep when a node branches — a tree, an expression, a nested document. A linked list of one-child nodes is a series written the hard way.

---

### Operator overloading

`+`, `-`, `*`, and `/` can be given a meaning for a user-defined object type:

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

The rules are deliberately narrow, which is what keeps the feature predictable:

- **Only `+ - * /`.** Comparisons and `is` are not overloadable, so equality keeps one meaning everywhere — including inside `unique`, map keys, and `sorted`.
- **The operand types are an ORDERED PAIR.** `vec2 * number` declares that and only that — `number * vec2` is a separate declaration, written when you want it:

  ```
  Bind overloading *, given (the lhs is a vec2, the rhs is a number):   ← u * 3
  Bind overloading *, given (the lhs is a number, the rhs is a vec2):   ← 3 * u
  ```

  Ordered, because swapping is not a shorthand anyone could have: `2 - u` is not `u - 2`, and `2 / u` is not `u / 2`. There is still no conversion or promotion, so there is never more than one candidate and never any ambiguity about which one applies.
- **A pair that already means something cannot be overloaded.** That is exactly two: `number op number` and `bits op bits`, which are built-in arithmetic. Everything else is free — `text * number` and `text + text` are errors today, so nothing is shadowed by giving them a meaning. Whether `+` on text is good style when `joined to` exists is the writer's call, not the checker's.
- **One overload per ordered pair and operator**, enforced by the type checker. A type may take part in several — `vec2 * number`, `number * vec2` and `vec2 * vec2` coexist.
- **Built-ins cannot be shadowed** — `number + number` always means addition.
- **The return type is whatever the body returns.** A dot product returning `number`, as above, is fine.
- **An overload may fail.** Returning `a failure` makes it fallible, and it then composes with `Try to:`, `but on failure`, and `or pass the failure off` like any other fallible call. This is exactly how matrix arithmetic is built.

Declarations are free-standing and top-level, not members of the object.

---

### Functions

**Declaration:**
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

`Bind` declares a named function. The return type comes first (`number`, `void`, or a function type). Parameters follow `given`. Functions with no parameters omit `given` entirely. Functions are top-level and hoisted, so they may be defined in any order and may recurse.

**Calling:**
```cufet-fragment
State cast plus on (3, 4).         ← in expression position
Cast greet on ("hello").           ← as a statement (void or discarded result)
```

`Cast` works on any expression that evaluates to a function — a name, a variable, a series element, or a method.

**Named arguments** — the same `the <name> <value>` form object and record literals use. They may be given in any order:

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

Positional arguments must all come first; once one is named, the ones after it must be too, because position no longer says which parameter is meant. Naming one that is not a parameter, giving one twice, or leaving one out is a static error naming the parameter.

The names come from the **declaration**, so a call reaching its function through a value — a parameter, a field, another call's result — stays positional: the value carries the parameter types, but not what they are called.

**Several versions of one name** — when exactly one argument's type tells them apart:

```cufet
Define object num-node with (the number value).
Define object add-node with (the number left, the number right).

Bind number to eval, given (the num-node node):
    Return node's value.
Done.

Bind number to eval, given (the add-node node):
    Return node's left + node's right.
Done.

Define nodes as a catalogue of (num-node or add-node) with (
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

Each element of that catalogue is a `(num-node or add-node)` — nothing at the call says which — so the version is chosen from what the value actually is.

Every version must take the same number of arguments and give back the same type, so a caller knows what it gets without knowing which version ran. Two versions claiming the same types is an error.

**More than one argument may tell them apart**, and then every combination needs a version — four of them for two arguments carrying two types each. A missing combination is an error naming it, because a call could pass that pair and nothing would run.

The versions decide what the name accepts: `eval` above takes a `(num-node or add-node)`, and passing anything else is an ordinary type error naming the case that has no version.

**A version may carry a condition** with `when`, and one version must carry none — it runs when no condition holds:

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

**Two conditions that could both hold are an error.** Above, `left is 0` on its own would overlap `right is 0` — both hold on `0 + 0` — so the first says `and node's right is not 0` to exclude it. The language never decides which of two overlapping versions wins; it refuses them.

A condition is built from equality against a literal (`node's left is 0`), a type test (`node is a num-lit`), either of them negated, and `and`, `or` and `xor`. Ordering and arithmetic are not part of it: `when node's left is greater than 3` is refused, because whether two such conditions overlap is not something the checker can decide by comparing them.

**Early exit:**
```cufet-fragment
Return value.    ← return a value
Return.          ← void early exit
```

A non-`void` function must return a value on every path; one that can fall off its end without returning is a compile-time error.

**Functions are first-class values:**
```cufet-fragment
Define op as plus.
State cast op on (3, 4).           → 7
```

A function assigned to a variable carries its full type. The type checker catches calling the wrong signature through any alias.

**Function-typed parameters:**
```cufet
Bind number to apply, given (the number x, the number function f given (the number)):
    Return cast f on (x).
Done.

Bind number to double, given (the number x): return x * 2. Done.

State cast apply on (5, double).   → 10
```

The parameter type `the number function f given (the number)` declares that `f` must be a function taking a number and returning a number. Passing the wrong signature is a static type error.

**Functions as return values:**
```cufet
Bind number to double, given (the number n): Return n * 2. Done.

Bind number function given (the number) to get-doubler:
    Return double.
Done.

Define fn as cast get-doubler on ().
State cast fn on (5).              → 10
```

The return type `number function given (the number)` declares that this function returns a function. Closures and lambda literals can be returned too — see [Closures](#closures) and [Lambda literals](#lambda-literals-anonymous-functions) below.

**Series of functions:**
```cufet-fragment
Define ops as a series of number function given (the number) with (double, triple).

State cast the first of ops on (5).          → 10

For each op in ops, repeat:
    State cast op on (5).
Done.
```

A series whose element type is a function type. All the usual series operations apply — access, add, remove, for-each — and any accessed element can be `Cast` directly. It can also be **passed, held in a field, and returned**. The type is spelled exactly as above, with the parameter or field name after the whole type rather than inside it:

```cufet-fragment
Bind number to apply-all, given (the series of number function given (the number) ops, the number seed):
    Define acc as seed.
    For each op in ops, repeat: The acc becomes cast op on (acc). Done.
    Return acc.
Done.

Define object bell with (the series of void function given (the text) ringers).

Bind series of number function given (the number) to the-ops:
    Return a series of number function given (the number) with (double, triple).
Done.
```

**Where the name sits is what tells two readings apart**, and both are real:

- `the series of number function make given (the number)` — a parameter taking a function that RETURNS a series of numbers. The name sits straight after `function`.
- `the series of number function given (the number) ops` — a parameter taking a SERIES of functions. The function type states its own `given`, so the name follows the whole type.



#### Closures

A function declared with `Bind` *inside* another function or method body captures the enclosing variables at the point of declaration:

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

Capture follows the same value/reference split used everywhere else in Cufet: values (`number`, `text`, `fact`, objects and records) are captured as a snapshot at declaration time, so later changes to the outer variable don't affect an already-created closure, and a change the closure makes to its copy doesn't reach the outer variable; series and maps capture the live instance, so mutations through the closure are visible in the outer scope and vice versa.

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

A function literal written inline, with no name — usable anywhere a function value goes: assigned, passed as an argument, returned, or stored in a series.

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

The body is always `Done`-terminated (there's no inline single-statement form). The return type is **inferred from the body** — there's no syntax to declare it. Lambdas capture enclosing variables under the same rule as [Closures](#closures) above, and always carry their captured environment.

---

### Sorting

`sorted` is a postfix operator on a series. It returns a **new** series; the original is untouched.

```cufet
Define nums as a series of number with (5, 1, 4, 1, 3).
State nums sorted.
State nums sorted in reverse.

Define words as a series of text with ("pear", "apple", "fig").
State words sorted.
```
```output
(1, 1, 3, 4, 5)
(5, 4, 3, 1, 1)
(apple, fig, pear)
```

**A series in reverse** is its items last to first, sorted or not, again as a new series:

```cufet
Define steps as a series of text with ("wake", "dress", "leave").
State steps in reverse.
State steps sorted in reverse.
```
```output
(leave, dress, wake)
(wake, leave, dress)
```

`in reverse` right after `sorted` belongs to the sort, so `sorted in reverse` is still a descending sort. It works on a series only; text is not reversed.

Numbers sort numerically and text sorts ordinally. For a series of records or objects, sort by a field with `sorted by the <field>`:

```cufet
Define object person with (the text name, the number age).

Define folks as a series of person.
Insert a new person { the name "Ada", the age 36 } into folks.
Insert a new person { the name "Bo", the age 24 } into folks.

For each p in folks sorted by the age, repeat:
    State p's name.
Done.
```
```output
Bo
Ada
```

The sort is **stable** — equal elements keep their original relative order — and `in reverse` composes with `by the <field>`.

To sort by something that is not a field, sort **by a function**: one that takes an element and gives back a number or text. Name it, or write it in place:

```cufet
Bind number to size-of, given (the text word): Return the length of word. Done.

Define words as a series of text with ("pear", "apple", "fig", "kiwi").
State words sorted by size-of.
State words sorted by a function given (the text word): Return the length of word. Done in reverse.
```
```output
(fig, pear, kiwi, apple)
(apple, pear, kiwi, fig)
```

The function is called once on each element, in order, before anything is compared. If a name is both a field of the element and a function, `sorted by` it is refused — write the function in place to say which you mean.

> ⚠ Because `sorted` produces a copy, `Insert x into (items sorted)` inserts into a temporary and the result is lost — silently: nothing refuses it. Sort into a variable first if the sorted copy is what you mean to change.

---

## Part V. The type system

### Type system

Cufet has a static type checker that runs before execution. It catches:

- Arithmetic on non-numbers
- Comparing values of different types
- Assigning a value of the wrong type to a variable
- Passing the wrong argument types to a function
- Passing a function with the wrong signature
- Returning the wrong type from a function
- Functions that might not return on every path
- Using a `voidable` value where a plain (non-void) value is required without handling the void case
- Using type-specific operations (arithmetic, `the length of`, etc.) on an un-narrowed union value — narrow with `is a <type>` first
- Adding a value to a catalogue that doesn't match the declared union element type
- Setting an atlas value that doesn't match the declared union value type
- Calling a method that doesn't exist on an object
- Accessing a non-series with series operations
- Adding or removing the wrong element type from a typed series
- Assigning the wrong type to a record or object field
- Passing a record that doesn't match the declared shape
- Adding a record to a series whose shape it doesn't match
- An object that claims an interface but doesn't satisfy its contract
- Comparing records of incompatible shapes, or objects of different types, with `is`
- Joining a non-text value with `joined to`, or using the wrong key/value types with a map
- Converting a non-text value with `converted to number`
- A `range ... counting by` step that is zero or negative (when known at compile time; a runtime check catches the rest)
- Using `split by`, `contains`, `the position of ... in ...`, or any substring form on a non-text value
- An empty delimiter in `split by`
- A character position of zero or negative in a substring form (when known at compile time; a runtime check catches the rest)
- Using `replace`, `in uppercase`/`in lowercase`, `trimmed`, `is alphabetic`/ `is numeric`/`is whitespace`, or `the code point of` on a non-text value
- An empty target in `replace ... with ... in ...`
- Declaring a name already declared in the same scope
- Declaring a name that exists in an enclosing scope without the `shadow` keyword
- Using `Define a shadow x` when no outer `x` exists
- `unto` naming an undefined type (an interface is fine — it supplies a default)
- Two interfaces supplying the same defaulted method name to one type, unless that type writes its own
- Two methods of one name on the same object type, nested or `unto`
- `has a key for` asked of anything but a map, and `has` asked of anything but a set
- A set made outside `Pull a book on collections.`
- Reassigning a `permanently` binding with `becomes`
- Dropping a failable (`failure T`) value without handling it (fallback, propagation, or enclosing `Try`) — unhandled failure is always a static error
- Reading from a `writable stream of text`, or writing to a `readable stream of text` — stream direction is statically enforced
- File reads (`read all from the file`, `read all lines from the file`) and process execution (`run`) outside a `Try` block or propagation context — their failable return types must be handled
- A file statement outside a `Try` — `Write`/`Append … to the file`, `Make the directory`, `Remove the file`/`directory`, `With the file … open`, and `The current directory becomes …`
- Declaring a second unmaker (`Bind unmaking a <type>`) for a type that already has one — duplicate unmaker is a static error
- Using `return a failure` inside an unmaker body — unmakers are infallible
- `Get ... as void:` — getters must return a typed value; void is a parse error

**Records use structural typing** — shape is identity. Two records with the same fields and types are the same type regardless of where they were declared. Named fields match order-insensitively; positional fields match by order.

**Objects use nominal typing** — the type name is identity. Two objects with identical fields but different names are different types.

**Assignment semantics differ by kind:** records and objects are value-typed (copy on assignment); series and maps are reference-typed (share). Records and objects are bounded "things"; series and maps are unbounded "collections" — and the copy-vs-share intuition differs accordingly.

⚠ A shared map is easy to be caught by, because the sharing crosses a call: passing a map to a function lets that function change the caller's map, and `Define copy as original.` gives a second name rather than a second map. To get a private one, build it and copy the entries across — there is no copying form.

**Taking an item out of a series** goes by the item's type. A record or an object comes out as a copy, so changing it leaves the series alone, and to change the series you put it back:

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

A series inside a series comes out shared, so changing it changes the one inside.

**A copied record still shares a series or a map it holds.** The fields are copied by the same rule, so a number or a text in the copy is its own, and a series in it is the same series.

Type errors name the violation, the line, and the fix:

```
That doesn't work: 'scores' holds numbers.
You defined it on line 1 as a series of numbers, so it can only accept numbers.
Here on line 4, you're trying to add a text value to it.

Change the value to a number, or define a separate series that holds text.
```

---

### Voidable values (`void` and `voidable T`)

Cufet has no null. Absence is expressed with a first-class empty value, `void`, and a type that admits it, `voidable T`. This is how "a value, or nothing" is said — explicitly, and checked.

**`void`** is a real, holdable value (it prints as `void`). A `void`-returning function produces it; a map lookup that misses produces it.

**`voidable T`** is "a `T`, or `void`":
```cufet-fragment
Define maybe-score as 95.        ← a number is a valid voidable number (present case)
Define maybe-score as void.      ← the absent case
```
Usable in any annotation position — parameters, return types, series elements, record/object fields:
```
Bind voidable number to find-score, given (the text name):
    ...
Done.
```

**Type rules:**
- A plain `T` widens to `voidable T` automatically (a `number` is accepted where a `voidable number` is wanted) — one-way.
- `void` is the empty case of any `voidable T`.
- A `voidable T` does **not** collapse to `T`. Using one where a plain `T` is required is a static type error — you must handle the void case first.
- A voidable `void` is always `void`: there is nothing to tell a held `void` from an absent one. So `the entry for "a" in seen`, on a `map from text to void`, is `void` whether `"a"` is there or not (`seen has a key for "a"` tells them apart), and `the delivery from` a `channel of void` is `void` whether a `void` was sent or the channel was closed. Waiting on that delivery is how one task signals another that something has happened.

**Testing and handling:**

`is void` / `is not void` — a boolean test:
```cufet-fragment
If maybe-score is not void, state maybe-score.  ← narrowed to a plain number here, safe to use directly
Otherwise, state "no score".
```
Inside a branch that has checked a **variable** is not void, the checker narrows that variable to its plain `T`, so it can be used directly. Narrowing is keyed on the variable and is cleared if the variable is reassigned within the branch.

**Guard narrowing** — an exiting guard narrows the *fall-through* path. When a one-line `If x is void, return …` (no `Otherwise`) whose body always returns is passed, the statements after it run only when `x` was **not** void, so `x` is narrowed to plain `T` from that point to the end of the block:
```cufet
Bind number or failure to parse-age, given (the text raw):
    Define n as raw converted to number.
    If n is void, return a failure "not a number".
    Return n.                        ← n is a plain number here, not voidable
Done.
```
A disjunctive guard narrows every variable it names: after `If x is void or y is void, return …`, both `x` and `y` are non-void on the fall-through. The narrowing lives only in the block that contains the guard — a guard nested inside an `If`-arm says nothing about the path where that arm was skipped, so it never leaks past the arm.

**Through `and`** — every side of an `and` holds in its arm, so what each side proves does too. The right side of an `and` runs only once the left side is true, so it is checked knowing what the left proved:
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
When two sides narrow the same variable, it is narrowed by neither.

> To narrow a value produced by an expression (like a map lookup), name it first — `Define s as the entry for "alice" in ages.` then check `s`. A bare literal buried inside a lookup is a value worth naming anyway; narrowing follows the named binding.

`but void is <default>` — an inline fallback that always yields a plain `T`:
```cufet-fragment
Define n as (the entry for "alice" in ages but void is 0).
```

---

### Union types and narrowing

A **union type** is a value that can be one of several listed types. Declared with `or` in parentheses:

```cufet-fragment
Define the (number or text) x as 42.
Define the (number or text or fact) y as 42.
```

**Type-agnostic operations** — without narrowing, only operations that work on every case are allowed: assignment, `becomes`, passing to a union-typed parameter, storing into a catalogue or atlas, and equality comparison (`is`/`is not`) with any value — equal when both hold the same kind of value and those values are equal.

**Type-specific operations** — arithmetic, `the length of`, and anything that only makes sense for one type — require narrowing first. Using them on an un-narrowed union is a static type error that names the expected narrowing form.

#### `is a <type>` / `is not a <type>`

The runtime type-test, generalizing `is void`:

```cufet-fragment
If x is a number, state x + 1.
If x is not a text, state "not text".
```

Works with any type name: `is a number`, `is a text`, `is a fact`, object type names, etc. `is an <type>` is accepted wherever the article fits. Both forms are identical.

#### In-branch narrowing

After a successful `is a <type>` check, the value is that type inside the branch — type-specific operations are legal there:

```cufet
Define the (number or text) x as 42.

If x is a number, state x + 1.      ← x is a number here; arithmetic is legal
Otherwise, state the length of x.   ← x is a text here (narrowed by elimination)
```

**Narrowing by elimination** — for a **closed** union, the `Otherwise` arm automatically narrows to the remaining case(s). After `if x is a number` on a `(number or text)` union, `Otherwise` knows `x` is `text`.

For a three-case union, two tested arms leave the third for `Otherwise`:

```cufet
Define the (number or text or fact) x as 42.

If x is a number, state x + 1.
Otherwise if x is a text, state the length of x.
Otherwise, state x converted to text.    ← x is a fact here
```

**`is not a <type>`** narrows the true branch to the complement — for a `(number or text)` union, `if x is not a number` narrows `x` to `text` in the true branch. Its `Otherwise` narrows the other way, to the type that was tested: reaching it means `x` **is** a number. That holds for a lone arm only — after several arms, reaching the `Otherwise` no longer says which test failed.

**A group of tests on one value** narrows to the sub-union it names, and the `Otherwise` gets whatever is left:

```cufet
Define the (number or text or fact) x as 42.

If x is a number or x is a fact:
    Judge x, where it is:                ← no Otherwise needed: text is ruled out
        A number, state "n".
        A fact, state "f".
    Done.
Done.
Otherwise:
    State the length of x.               ← x is a text here
Done.
```

Every operand has to be a positive test on the **same** name. A mixed disjunction narrows nothing, because reaching the arm would not imply any one of its parts.

**Open unions** — `Otherwise` after an open union check is *not* narrowable; only agnostic operations are legal there. Open is sound (narrowing still required), never `any`.

Narrowing is **variable-level** — the same rule as voidable narrowing. The narrowed type clears when the variable is reassigned. To narrow a value produced by an expression, name it first.

---

### Shorthands

A **shorthand** is another way to write a type. It names the type once, and every place that writes the name means exactly that type:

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

**It is the type, not a new one.** A `shape` and a `(circle or square)` are the same type everywhere, so either can be given where the other is expected, and a `Judge` over a `shape` must cover both cases. A shorthand may stand for any type that can be written (a union, a series, a map, a function type), and may be written with another: `(shape or void)` and `(shape or line)` are the unions you would get by writing every member out.

**It is seen where an object would be.** A shorthand belongs to the program wherever it is written. Inside a project, the files of a folder see each other's shorthands; a book keeps its own to itself.

**Refused:** a second shorthand of the same name; a shorthand named like an object or an interface; one that comes back round to itself (`ring` written with `loop`, and `loop` with `ring`); and `a new shape`, since only an object can be made.

`shorthand` is a reserved word.

---

### Error handling (failures and exceptions)

Cufet distinguishes two kinds of bad outcome:

- **Failures** — expected, recoverable outcomes that are part of a function's contract. A file not being found is a failure. A config value being invalid is a failure. These are things a caller should plan for.
- **Exceptions** — unexpected outcomes the type system can't prevent at compile time. Divide-by-zero is an exception. An out-of-bounds access with a runtime index is an exception. These are things that should not happen in correct code.

The two paths are handled separately and cannot be mixed up.

#### Failure values (`failure T`)

`failure T` is "either a plain `T` or a failure." A failure carries a text message and an optional category tag. The parallel to `voidable T` is exact: same inline-fallback syntax, same propagation operator, same block form.

**Failure literal:**
```cufet-fragment
Define err as a failure "not found" of category "not-found".
Define err as a failure "something went wrong".       ← category is optional
```

**Inline fallback — `but on failure <default>`** — collapses `failure T` to plain `T`, like `but void is` for voidable:
```cufet-fragment
Define n as (cast parse-int on (raw) but on failure 0).
```

**Propagation — `or pass the failure off`** — re-raises the failure to the caller. The function must itself declare a failable return type:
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

**A call made for its effect can fail too — `void or failure`.** A close, a flush, a check: nothing comes back when it works, and a failure when it does not. A bare `Return.` or reaching `Done.` is success. The call is a statement — in a `Try`, or passed off to the caller by ending the line with the same words:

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

- **Its result is not a value**, on either path — `Define x as cast withdraw on (…)` is refused, in a `Try` or out of one, and so is `but on failure`, which would have nothing to stand in for.
- **`… or pass the failure off.` ends any fallible call**, not only one to `void or failure` — a `number or failure` called for its effect drops the number and passes the failure on.
- **A plain `void` function cannot fail.** `Return a failure` in one is refused, pointing at `Bind void or failure to …`.

**Unhandled failure is a static error** — dropping a failable value without a fallback, a propagation, or a `Try` block is caught by the type checker, not at runtime.

#### Block form: `Try to`

For multiple statements that may produce failures, `Try to:` handles them as a group:

```cufet
Try to:
    Define body as read all from the file "data.txt".
    State body.
Done.
In case of failure:
    State "could not open file: {the message of the failure}".
Done.
```

**A name made in the body outlives it when every handler leaves** (returns, or stops, skips or exits as a guard does), because then the only way to the next line is through a body that ran to its end:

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

An exception handler re-raises unless it says `Suppress the exception.`, so one that never can counts as leaving. A handler that can carry on past the `Try` keeps the old rule: the body's names end at its `Done.`, and using one after it is refused. What the body made is unmade where its names end, as if it had been written in the block around the `Try`.

Inside `In case of failure:`, `the failure` is bound to the failure value. Access its fields with named access:
```cufet-fragment
In case of failure:
    State the message of the failure.
    State the category of the failure.    ← text, or void if no category was given
Done.
```

**A failure message is any text**, not only a literal — an interpolation is how a failure names what went wrong:

```cufet
Bind number or failure to parse-it, given (the text w):
    Define v as w converted to number.
    If v is void, return a failure "'{w}' is not a number" of category "parse".
    Return v.
Done.
Try to:
    State cast parse-it on ("warm") converted to text.
Done.
In case of failure:
    State the message of the failure.
Done.
```
```output
'warm' is not a number
```

**`In case of exception`** — catches runtime exceptions (divide-by-zero, dynamic out-of-bounds, etc.) that the type system can't statically prevent:
```cufet
Try to:
    State 1 / 0.
Done.
In case of exception:
    State the message of the exception.    ← "Division by zero on line 2."
Done.
```

Inside the handler, `the exception` is bound to what was raised, and its text is reached the same way a failure's is — `the message of the exception`. The value itself is opaque: printing it gives `<exception>`, as printing a function gives `<function>`.

**The binding can be renamed, and the parentheses are optional.** Bare, it is called `the exception`; naming it is what nested handlers want, so the inner one does not shadow a name the outer one is still using:

```cufet-fragment
In case of exception:                     ← bound as 'the exception'
In case of exception (the trouble):       ← bound as 'the trouble'
In case of exception (the exception):     ← the same as the bare form, said out loud
```

It is block-local to the handler either way. This is the pair `For each` already has: `For each item in items` names the iterand, and bare `it` is the implicit one.

Exceptions **re-raise by default** after the handler runs. `Suppress the exception.` (only valid inside `In case of exception`) swallows the exception and continues execution after the `Try`:
```cufet-fragment
In case of exception (the exception):
    State "ignoring: {the message of the exception}".
    Suppress the exception.
Done.
```

`Suppress the exception.` is written that way whatever the handler named what it caught: after `In case of exception (the trouble):` it is still `Suppress the exception.`, and `Suppress the trouble.` is refused. The exception itself cannot go in a text hole; its message can.

Leaving the handler this way releases everything the handler opened — objects with unmakers are unmade, files opened inside it are closed — exactly as `Stop` does on the way out of a loop.

Both handlers can appear in the same `Try`:
```
Try to:
    ...
Done.
In case of failure:
    ...
Done.
In case of exception (the exception):
    ...
Done.
```

At least one handler is required. The two paths are independent — a failure goes only to `In case of failure`; an exception goes only to `In case of exception`.

---

## Part VI. Input and output

### Input and output

#### Reading from standard input

The pre-defined name `input` holds standard input as a `readable stream of text`. Three read forms cover common patterns:

```cufet
Define line  as read a line from the input.      ← voidable text (void at EOF)
Define all   as read all from the input.         ← text (empty string at EOF)
Define lines as read all lines from the input.   ← series of text (empty at EOF)
```

`read a line from the input` strips the trailing newline and returns `voidable text` — `void` signals end-of-input. The typical read loop:
```cufet
Repeat:
    Define line as read a line from the input.
    If line is void, stop.
    State line.
Until false.
```

(`until false` is the standard idiom for a loop that exits only via `Stop.`)

`read all from the input` drains all of stdin and returns it as one `text` value (empty input → `""`; never void). `read all lines from the input` splits on newlines and returns a `series of text` (empty input → empty series).

#### Writing to standard output

The pre-defined name `output` holds standard output as a `writable stream of text` — the other half of `the input`. `State` always ends a line; this is how you write part of one:

```cufet
Write "Loading" to the output.
Write "..." to the output.
State " done".
```
```output
Loading... done
```

**It costs no new anything.** `Write <text> to <stream>.` already existed for file streams, and so did the type — so reading from `the output` is refused by the direction check that was already there:

```cufet-refused
Define line as read a line from the output.
```
```output
That doesn't work: read expects a readable stream of text.
Here on line 1, you're trying to read from a writable stream of text.
Use a readable stream of text as the source — 'the input' is always available, or use 'With the file ... open for reading as s:' for a file stream.
```

**It flushes on every write**, so a prompt reaches the reader before the program blocks waiting for their answer:

```cufet-fragment
Write "name> " to the output.
Define who as read a line from the input.
```

⚠ **A TERMINATOR is not the same as DATA**, and this is where that first shows. `State` ends its line the way the platform does — CRLF on Windows — while a newline written INSIDE a text is a byte you chose and is passed through untouched. So `Write "a\nb" to the output.` sends a bare line feed on every platform, and `State "a"` does not.

`Define output as …` is refused, exactly as `Define input as …` is: the name is taken. The word also means "send this value downstream" inside a pipe stage, which `input` has always done too — `for each s from input, … output s` — and the two readings are decided by where they appear.

#### File I/O

**Reading an entire file** — returns a failable value; must be handled:
```cufet
Try to:
    Define text as read all from the file "notes.txt".
    State text.
Done.
In case of failure:
    State "could not read: {the message of the failure}".
Done.
```

`read all from the file <path>` returns `text or failure`. `read all lines from the file <path>` returns `series of text or failure`. The path is any text expression (literal, variable, or interpolated string).

Failure categories: `"not-found"`, `"permission-denied"`, `"disk-error"`.

**Writing to a file:**
```cufet
Try to:
    Write "hello\n" to the file "out.txt".      ← overwrite (create or truncate)
    Append "more\n" to the file "out.txt".      ← append to end
Done.
In case of failure:
    State "could not write: {the message of the failure}".
Done.
```

Write and append complete silently on success. Either can fail, so each is written inside a `Try`, as `Run X.` is; outside one it is refused when the program is checked.

**A write creates the FILE, never the directory.** Writing into a directory that is not there fails with *"the directory for 'notes/today.txt' does not exist"* — nothing was being looked for, so it names the thing you can go and make.

**Making and removing:**
```cufet
Try to:
    Make the directory "notes".
    Remove the file "notes/today.txt".
    Remove the directory "notes".
Done.
In case of failure:
    State "{the message of the failure}".
Done.
```

All three are fallible, like every other filesystem operation, so each goes inside a `Try`; they complete silently on success. Failure categories: `"not-found"`, `"already-there"`, `"not-empty"`, `"permission-denied"`, `"disk-error"`.

**The refusals are most of what these are**, and both are the language's ordinary character applied to the filesystem:

- **`Make the directory` does not create missing parents.** `Make the directory "a/b/c".` when `a` is not there fails rather than making three directories because one was asked for. A step that could mean two things refuses instead of guessing.
- **`Remove the directory` does not take the contents with it.** A directory with anything in it fails with *"still has things in it"*. A recursive delete is the one operation here that can destroy work nobody asked to lose, so emptying a directory is a loop you write on purpose.
- Making one that is **already there** fails too, rather than quietly doing nothing — so a program that means *"make sure this exists"* asks `the path … exists` and says so.

`Remove` is the same word series mutation uses (`Remove <x> from <series>`); `file` and `directory` are what make the two readings decidable, so neither cost a new keyword.

**Scoped file streams — `With the file ... open for reading/writing as`:**

For reading line-by-line, or writing incrementally, open the file as a stream and let Cufet close it automatically:

```cufet
Try to:
    With the file "data.txt" open for reading as src:
        Define first as read a line from src.
        State first.
        Define second as read a line from src.   ← the stream remembers where it got to
        State second.
    Done.
Done.
In case of failure:
    State "could not read: {the message of the failure}".
Done.
```

**A line can only be read from an open stream, never from a path.** A path has nowhere to remember how far you have read, so `read a line from the file "x"` would hand back the first line every time — it is refused, and the error names this form. Reading a whole file at once (`read all from the file "x"`) needs no stream, because there is no position to keep.

```cufet
Try to:
    With the file "out.txt" open for writing as log:
        Write "Line 1\n" to log.
        Write "Line 2\n" to log.
    Done.
Done.
In case of failure:
    State "could not write: {the message of the failure}".
Done.
```

`With the file <path> open for reading as <name>: ... Done.` opens the file, binds it to `<name>` (a `readable stream of text`) for the duration of the block, and closes it on every exit path — including failures, exceptions, and `Stop.` inside the block. `for writing` binds a `writable stream of text`.

Stream direction is **statically enforced**: reading from a writable stream, or writing to a readable stream, is a static type error.

Opening can fail (the file is not found, or not permitted), so a `With the file` goes inside a `Try`, as every other file statement does; the failure reaches its handler.

**Stream reads support all three read forms** — a `readable stream of text` works anywhere `the input` works:
```cufet
Try to:
    With the file "lines.txt" open for reading as s:
        Define lines as read all lines from s.
        For each line in lines, repeat:
            State line.
        Done.
    Done.
Done.
In case of failure:
    State "could not read: {the message of the failure}".
Done.
```

**Passing a stream to a function:**
```cufet
Bind void to process, given (the readable stream of text src):
    Define line as read a line from src.
    State line.
Done.
```

#### Process execution

`run <program>` runs an external program synchronously and collects its output:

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

The result is a **record**, so its fields are read with `the <field> of <record>`. Possessive `'s` is for objects and is a static error here.

`run <program>` and `run <program> with arguments (<arg1>, <arg2>, ...)` return a result record with three fields:

| Field | Type | Meaning |
|---|---|---|
| `output` | `text` | everything written to stdout |
| `errors` | `text` | everything written to stderr |
| `exit-code` | `number` | the process exit code |

The return type is `result or failure`. A **launch failure** (program not found, permission denied) is a Cufet failure. A program that **runs and exits nonzero** is not a failure — it is a normal result; check `exit-code` or `errors` to decide what to do.

Failure categories: `"not-found"`, `"permission-denied"`, `"io-error"`.

Arguments are passed as individual strings to the OS — no shell is invoked and shell injection is structurally impossible. The program name is any text expression.

**The argument list may be a series instead**, when the program does not know until it runs how many arguments there will be:

```cufet
Try to:
    Define argv as a series of text with ("--oneline", "-5").
    Define result as run "git" with arguments argv.
    State the output of result.
Done.
In case of failure:
    State "git not available".
Done.
```

The series must be a `series of text`, and an empty one is not a missing one — the program still launches, with no arguments.

**A `(` after `arguments` always opens the written-out list.** So `with arguments (argv)` is a list of ONE argument that happens to be a series, not the series form, and is refused as such:

```cufet-refused
Try to:
    Define argv as a series of text with ("a").
    Define result as run "echo" with arguments (argv).
    State the output of result.
Done.
In case of failure:
    State "no".
Done.
```

The forms are told apart by that one token and never by the type, so that a reader can see which one is written without knowing what `argv` holds.

**As a statement, it launches the program with this terminal.** Written on its own — `Run <program>.` — nothing is captured and nothing comes back:

```cufet
Try to:
    Run "vim" with arguments ("notes.txt").
Done.
In case of failure:
    State "vim is not installed".
Done.
```

This is the same distinction the language draws everywhere else: a statement runs something for its **effect**, an expression for its **value** — `Cast f on (x).` beside `Define y as cast f on (x).` is the pair it copies.

The difference between the two forms is **who gets the terminal**, not what happens to the text. The expression form hands the child a pipe, so its output arrives all at once when it exits and a program that draws — `vim`, `less`, `top` — has no terminal to ask about. The statement form gives the child this program’s own stdin and stdout, so output streams as it happens and an interactive program works.

Both wait for the child, and both are fallible for the same reason — the program may not exist — so the statement form must be handled too. What it does **not** give back is the result record, so there is no exit code to read: a program that runs and exits nonzero is an ordinary outcome the statement form does not report.

**`with the terminal` gives the child the terminal AND gives you the exit code back.** It is an expression, so it produces the same `result or failure` the plain `run` produces — but the child draws on the real screen exactly as under the statement form:

```cufet
Try to:
    Define outcome as run "vim" with the terminal with arguments ("notes.txt").
    If the exit-code of outcome is 0:
        State "editor saved cleanly".
    Done.
    Otherwise:
        State "editor exited with a problem".
    Done.
Done.
In case of failure:
    State "vim is not installed".
Done.
```

`the output of outcome` and `the errors of outcome` are `""` here, and that is honest rather than arbitrary: they are empty **because** they went to the terminal instead of into a pipe. Only `the exit-code of outcome` carries anything, which is the whole reason the form exists — it is the one thing the statement form cannot give you.

The two modifiers are independent and may be written in either order — `run "vim" with the terminal with arguments ("notes.txt")` and `run "vim" with arguments ("notes.txt") with the terminal` mean the same thing — and `with arguments <series>` composes with it just as it does with the plain form.

> The child inherits **this program's own** stdin, stdout and stderr. That is a terminal when this program has one, and a pipe when it does not — under CI, or when this program's own output is piped somewhere. `with the terminal` is the right name for the common case, but the promise is
> *the child gets what this program has*.

A run inside a pipe cannot say `with the terminal`: a pipe carries the child's output to the next stage, and this sends it to the screen instead, so the two ask for the same bytes. And the statement form does not take it — `Run "vim" with the terminal.` is refused, because the modifier exists to hand back an exit code and a statement has nowhere to put one.

**`with input <text>` feeds the child's standard input.** Without it a child reads whatever this program reads; with it, it reads the text you give it and then sees end of input:

```cufet
Try to:
    Define shouted as run "tr" with arguments ("a-z", "A-Z") with input "hello there".
    State the output of shouted.
Done.
In case of failure:
    State "tr is not installed".
Done.
```

`with input ""` and no `with input` at all are **different**: the first hands the child an immediate end of input, the second leaves it reading from wherever this program reads. A child asked to count what it is given must see nothing rather than wait for a keyboard.

Two things follow from it. **A redirect is a file read:**

```cufet-fragment
Define body as read all from the file "notes.txt" or pass the failure off.
Define counted as run "wc" with arguments ("-l") with input body.
```

**And a pipeline whose length is not known until the program runs** is an ordinary loop — which is what `run A | run B` cannot be, because that is written into the source:

```cufet
Define stages as a series of text with ("sort", "uniq", "head").
Try to:
    Define carried as "delta
alpha
charlie
bravo
".
    For each stage in the stages, repeat:
        Define step as run stage with input carried.
        The carried becomes the output of step.
    Done.
    State carried.
Done.
In case of failure:
    State "one of them is missing".
Done.
```

Only the **first** stage of a written `|` pipeline may say `with input` — every later stage is already fed by the one before it, and a program has one standard input. And a run cannot say both `with input` and `with the terminal`: one hands the child the real keyboard, the other types for it.

So there are three forms, and the axis is who is connected to the terminal:

| Form | Position | Terminal | Gives back |
|---|---|---|---|
| `run <prog> …` | expression | no — Cufet pipes and captures | `result or failure`, `output`/`errors` filled |
| `run <prog> with the terminal …` | expression | yes — the child gets it | `result or failure`, `exit-code` only |
| `Run <prog> …` | statement | yes — the child gets it | nothing; still fallible |

#### The exit status

`Exit.` ends the program with status 0. `Exit with <number>.` ends it with the status named:

```cufet
State "checking".
Exit with 0.
State "never reached".
```
```output
checking
```

It is a statement, legal wherever one is — inside a function, a loop, or a rabbit. A caller sees the same status whether the program was interpreted or compiled: `cufet check.cufe` and a compiled `./check` both leave with what the program said.

- **Statuses run from 0 to 255**, whole. Anything else is refused — at check time when the number is written out, and where it runs when it is computed. The operating system keeps only the low eight bits, so `Exit with 256.` would leave with **0** — success, from a line that plainly meant otherwise. Refusing beats that silent reinterpretation, the same call the `bits` narrowing rule makes.
- **Leaving UNWINDS.** Every open block's unmakers still run on the way out, so a program that chooses to leave early is not the one way out that loses an `unmaking`. A `Pull a rabbit` holding a connection closes it whether the program falls off the end or exits from the middle.
- **Nothing after it runs**, including in the blocks it is leaving through.
- **Falling off the end is already 0**, so a bare `Exit.` is for leaving *early* and successfully.

See [`examples/systems/search.cufe`](../examples/systems/search.cufe) for a worked script that uses the whole contract — 0 when something matched, 1 when nothing did, 2 when a file could not be read — which is grep's, and the reason a status has to be a status rather than a sentence.

⚠ **1 and 2 are ambiguous when interpreted, and cannot be otherwise.** `cufet` itself leaves with 1 for a program it refuses and 2 for a command line it does not understand, so `cufet run.cufe` answering 1 could be either. A compiled program has no such overlap. Every interpreter shares this; a script that needs the distinction should pick a status of its own above 2.

#### Program arguments

`the arguments` is what this program was invoked with — a `series of text`:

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

Run as `cufet greet.cufe alice bob`, that prints `2`. A compiled `./greet alice bob` prints `2` as well, and that agreement is what shapes the rest of the rule.

- **The program's own name is not among them, and cannot be.** `cufet greet.cufe alice bob` and `./greet alice bob` disagree about the head — `cufet` against `./greet`, with the script path present in one and absent in the other. There is no definition of argument zero the two could share, so it is left out rather than defined differently on each side.
- **A series, never a `voidable`.** No arguments is an EMPTY series, so a program can walk them without asking whether they are there. This is where they differ from the environment: a lookup can miss, a sequence can only be short.
- **They arrive as written.** Cufet does not parse flags — `--name value` is two arguments, and what they mean is the program's business.
- Read-only.

**`arguments` is a reserved word**, so it cannot name a variable or a field. It is the one word in this area that is reserved rather than contextual: `the arguments` stands alone with nothing after it to key on, and `the X` is already how a variable named `X` may be written — so the two would be the same spelling in the same position.

#### Environment variables

`the environment variable "NAME"` reads a process environment variable by name, returning `voidable text`:

```cufet
Define home as the environment variable "HOME".
If home is not void, state "home is {home}".
Otherwise, state "HOME is not set".

Define path-val as the environment variable "PATH" but void is "".
```

- Returns `voidable text` — `void` if the variable is not set.
- The name is any text expression (literal, variable, interpolated string, or one built with `joined to`). It stops before a comparison, so `the environment variable "HOME" is void` tests the variable.
- Read-only — Cufet does not expose setting environment variables.

#### The current directory

**Read it** — `the current directory` returns `voidable text`:

```cufet
Define here as the current directory but void is "(unknown)".
State here.
```

It is voidable for the same reason the environment variable is: the answer comes from the operating system, and the operating system is allowed to have none. In practice `void` means the directory was removed out from under the running process. Every ordinary program gets a value.

**Change it** — `The current directory becomes path.` is a statement, and a fallible one:

```cufet
Try to:
    The current directory becomes "/tmp".
    Write "notes" to the file "scratch.txt".   /* relative to /tmp now */
Done.
In case of failure:
    State "could not move there: {the message of the failure}".
Done.
```

Failure categories, and the message each produces:

| Category | When | Message |
| --- | --- | --- |
| `not-found` | nothing is there | `the directory '<p>' was not found` |
| `not-a-directory` | it exists, but is a file | `'<p>' is not a directory` |
| `permission-denied` | it exists, but you may not enter | `permission denied entering directory '<p>'` |
| `disk-error` | anything else | `changing to the directory '<p>' failed` |

- **It affects relative paths** for everything afterwards — file reads and writes, directory listings, and subprocesses launched with `run`, which inherit it.
- **A failure is recoverable.** A bad path costs you a handled failure, not the program, which is what lets [`tools/shell.cufe`](../tools/shell.cufe) implement `cd` without a typo ending the session.
- **Change it before starting tasks.** A process has exactly one working directory, so changing it inside a task, or after a rabbit has started one, races every running task that resolves a relative path. `cufet check` warns about both; change it in the rabbit body before starting tasks, or pass the directory in and build full paths. A change inside a function that a task calls is not warned. (Reading it from a task is fine.)

> **Windows paths in a quoted literal need doubled backslashes.** `"C:\Windows"` is a *lexer* error, because `\W` is not a recognised escape. Write `<<C:\Windows>>`, where nothing is escaped at all, or `"C:\\Windows"`, or — often nicest — `"C:/Windows"`, which Windows accepts everywhere Cufet passes a path through.

#### Directory traversal

**List a directory** — `the contents of the directory path` returns the entries (files and subdirectories) inside it as a `series of text or failure`. Each entry is the **path you asked for, joined to the entry's name** with the platform's separator — so listing `"notes"` gives `notes/todo.txt`, ready to hand straight back to a file read. A trailing separator on what you pass is not doubled.

**The order is sorted**, ordinal, and the same on both backends. The order an operating system hands entries back in depends on the filesystem, so sorting defines what would otherwise be undefined — the same call made everywhere else a result could differ by machine. `.` and `..` are never included.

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

**Path existence and kind tests** — three boolean predicates (all return `fact`, never fail, never void):

```cufet-fragment
If the path "/tmp/myfile" exists:
    If the path "/tmp/myfile" is a file, state "regular file".
    Otherwise if the path "/tmp/myfile" is a directory, state "directory".
Done.
```

| Test | Returns `true` when |
|---|---|
| `the path expr exists` | the path names any existing filesystem entry |
| `the path expr is a file` | the path names an existing regular file |
| `the path expr is a directory` | the path names an existing directory |

The path expression is any `text`. A path that exists but is neither a regular file nor a directory (device node, dangling symlink, etc.) makes `exists` true but both `is a file` and `is a directory` false.

---

## Part VII. Systems programming

### Regions (`Pull a rabbit`)

A **region** — a "rabbit" — is a block whose reference-typed values all live and die together. `Pull a rabbit.` opens one; `Done.` closes it and releases everything created inside.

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

`scratch` is gone after `Done.`; `totals` is not, and the value added to it survives.

A rabbit may be named. The name is a handle you can pass to a function so the callee allocates in *your* region:

```cufet
Pull a rabbit as workspace.
    Define note as "built" joined to " inside".
    State note.
Done.
```

#### The outward-only rule

**A value may be stored somewhere longer-lived than itself, never somewhere shorter-lived.** That single rule is the whole safety story. The type checker enforces it from the static block structure — there is no garbage collector and no borrow checker.

Storing outward is fine, and is what the example above does. Storing *inward* — parking a value in a container that will outlive the region the value came from, in a way that would leave the container pointing at released memory — is a compile-time error:

```cufet-fragment
Bind series of number to smuggle, given (the series of number s):
    Return s.
Done.

Define outer as a series of number.
Pull a rabbit.
    Define inner as a series of number with (1, 2, 3).
    The outer becomes Cast smuggle on (inner).    ← REJECTED
Done.
```

The error names the region mismatch, and it is caught even though the value was laundered through a function's return value.

Returning a value out of a region is allowed and does the safe thing: the value stays valid for the caller.

#### Two backends, one rule

Interpreted, "released at `Done.`" is modelled semantically — values simply become unreachable and .NET's collector reclaims them whenever it likes. Compiled, the region is a real bump-allocated arena, thread-local, freed in one shot. A region is released on **every** exit from it, not only the normal one: `Done.`, `return`, `Stop`, `Skip`, `Suppress`, a failure unwind, an exception, an interrupt.

The rule above is what makes the compiled version safe, which is why it is enforced even though the interpreter would forgive breaking it.

#### When to reach for one

- **Long-running loops.** Put a rabbit *inside* the loop body and each iteration's working memory is released at the end of that iteration. Without one, a compiled program's allocations accumulate until the enclosing block ends.
- **Concurrency.** A rabbit is also the structured-concurrency boundary — see below.

---

### Concurrency (tasks and channels)

#### Tasks

`Have rabbit start a task: … Done.` runs a block concurrently. It must appear inside a rabbit, and **the rabbit's `Done.` waits for every task it started**. A task therefore cannot outlive the region that launched it.

⚠ **Which task runs first is not promised**, and neither is which worker takes which item. Compiled, each task is a thread; interpreted, tasks take turns. What is promised is everything the language makes certain: the join at `Done.`, a channel's order, an awaited result. Output that depends on the order tasks ran in may differ between runs and between the two backends.

**You can name the rabbit you are giving work to** — `Have hopper start a task: … Done.` — which is what a rabbit's name is for: a rabbit is an agent you summon and hand a job. The bare `rabbit` keyword still means the enclosing one, and the two forms mix freely.

Naming a rabbit pulled *further out* is refused. The task would be joined by that rabbit's `Done.`, so it would have to outlive the block it was written in. Give the work to the rabbit pulled in this block, or move the work out to where that rabbit lives.

Name a task with `as <name>` and it can `return` a value, which you collect with `the awaited result of <name>`:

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

An unnamed task is fire-and-forget: it still joins at `Done.`, but any value it returns is dropped. Awaiting the same task twice is fine — the body runs once either way.

**A task can await another task**, so work can be staged rather than only fanned out:

```cufet
Pull a rabbit.
    Have rabbit start a task as fetch:
        Return 21.
    Done.
    Have rabbit start a task as double-it:
        Define v as the awaited result of fetch.
        Return v * 2.
    Done.
    State the awaited result of double-it.
Done.
```
```output
42
```

Several tasks may await the same task; each gets its own copy of the result.

**A task can only await one declared before it**, because the name has to be in scope — which also means a cycle of tasks waiting on each other cannot be written, so this cannot deadlock. Awaiting a task declared later is a type error, not a hang.


#### When a task goes wrong

A task can end badly in two ways, and Cufet keeps them apart exactly as it does everywhere else.

**A deliberate failure rides in the type.** A task whose body can `return a failure` has the result type `T or failure`, and the await must handle it — the same strict rule any fallible call obeys:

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

Without the `but on failure` that is refused where it is written: *"this task can fail — you must handle the failure at the await site."*

**An exception travels to whoever awaits it.** A fault the task did not choose — a division by zero, an index past the end — is raised at the await, so a `Try` around the await catches it just as it would catch the same expression written locally:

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

⚠ **An exception does not become a failure by crossing a task boundary.** `1 / 0` is an exception wherever it runs, and awaiting is not the one place in the language where a possible exception is forced into a type.

**And a fault nobody claimed surfaces at the rabbit's `Done.`** — reported after every task has been joined, so the body's output is complete first:

- **Reading a result takes ownership of its failure.** A task whose result was awaited is that awaiter's business, so `Done.` does not announce it a second time. Catching a task's fault at the await and suppressing it ends it.
- A fire-and-forget task has no result to read, so its fault is never claimed and always reports.
- Several failing tasks are reported together, in the order they were **started** — never the order they failed, which would differ between a compiled run and an interpreted one.

#### Channels

A channel is a typed queue for passing values between tasks. `Send <value> through
<channel>.` puts one in; `the delivery from <channel>` takes one out, yielding
`voidable T` — void once the channel is closed and empty, which is how a receiver knows to stop.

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

`Close` is idempotent; sending after a close is a runtime error. A blocked receive wakes when a value arrives, when the channel closes, or when the program is interrupted.

A channel can be made anywhere, not only inside a rabbit. It lasts as long as a series made in the same place: one made at the top of the program lasts for the whole program, so it can collect what a rabbit's tasks send and be read after that rabbit's `Done.`. A function can make one and give it back. As with a series, a channel made inside a rabbit cannot be stored anywhere that outlives that rabbit.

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

A word between the article and `rabbit` says how its **tasks** compose. The rabbit's own statements are ordinary sequential code in every mode.

- **`parallel`**: every task runs at once. This is the default, and `Pull a rabbit.` means `Pull a parallel rabbit.`
- **`sequential`**: one task at a time, in the order they were started. Each starts once the one before it has ended.
- **`automatic`**: every task waits on a channel, and only **one** of them runs.

None of the three words is reserved. Each is a mode only where `rabbit` follows it.

**An automatic rabbit** is how a program waits on several channels at once and takes whichever has something. Each of its tasks names the channel it waits on and what to call the delivery:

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
                State "cancelling ticket {ticket but void is 0}".
            Done.
        Done.
    Done.
Done.
```
```output
cancelling ticket 17
packing kale
packing carrots
```

- The rabbit runs its body, then waits at its `Done.` until one of the channels has something, runs the matching task with it, and ends. The loop around it is what keeps it serving.
- **The chosen task runs as the rabbit's own code**, at its `Done.`, as an Occam ALT's branch does. Nothing runs beside it, so unlike any other task it **may change the names around it**. That is also why it cannot `return`, and cannot use a name from a block that has ended by `Done.`, such as the loop that offered it.
- **Whatever was sent first wins.** When several channels hold something, the task that runs is the one whose delivery went in earliest, across all of them. The order the tasks are written in does not matter. Ticket 17 was sent before either order, so it is handled first.
- **A closed, empty channel is ready too.** Its task runs, and the delivery is void, exactly as `the delivery from` gives once a channel is closed and empty. So the delivery is `voidable T`, and the task handles the void case. A closed channel counts as of the moment it was closed, so it stays ready on every later round. A loop stops offering that task once it has heard the void:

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
                State "cancelling ticket {ticket but void is 0}".
                Increment handled by 1.
            Done.
        Done.
    Done.
Done.
```
```output
packing kale
cancelling ticket 17
```

- Two tasks waiting on the same channel see the same item, and the one written first takes it.

What an automatic rabbit refuses:

- a task that waits on nothing, since it could never be chosen;
- `for … in …` on a task of any other rabbit;
- a name on its task (`as packer`), since a task that never ran has no result to await;
- a task given to it from inside one of its own tasks, which would arrive after it chose;
- a `return` in its task, or a name from a block that has ended by its `Done.`.

**A sequential rabbit** runs its tasks in the order they were started:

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

Every task still runs when one fails, and the faults are reported together at `Done.`, as a parallel rabbit's are. A task that fails closes every channel it captured, as if it had written `Close`: whoever waits on one gets void, as from any closed channel, and goes on to `Done.`, where the fault is reported.

#### What crosses a boundary, and what a task may touch

**Values are deep-copied when they cross between tasks** — both on a channel send and when a task captures a variable from outside itself. Each side ends up owning its own memory, which is what keeps one task's region from becoming entangled with another's.

A task may freely **read** anything from the enclosing scope, of any type. A task may **not change** something it captured — and this holds for a plain number just as much as for a series:

```cufet-refused
Define data as a series of number with (1, 2, 3).
Define tally as 0.
Pull a rabbit.
    Have rabbit start a task:
        Insert 99 into data.        ← REJECTED when checked
        The tally becomes tally + 1.   ← REJECTED too, for the same reason
    Done.
Done.
State data.
State tally.
```

Both backends refuse this when the program is checked, because something outside the task reads the name afterwards. The reason is worth knowing: the task holds its own copy, so the change could never be seen outside — and two tasks doing it at once is a straightforward data race. A change nothing outside reads is not refused, since it cannot be seen; `cufet build` warns about it. In an automatic rabbit a task may change what it uses. Send the result back through a channel, or `return` it from a named task and await it.

This is about *writing* to a capture, not about captures being restricted. Reading one is free, and a counter the task defines itself is a local, not a capture:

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

This is the one part of the language where the two backends deliberately differ. Interpreted, tasks are **cooperative**: one runs at a time, interleaving only at `Yield.` and at blocking channel operations. Compiled, each task is a **real OS thread** and they run genuinely in parallel.

So **no particular interleaving is specified**. Write concurrent programs to depend on the aggregate result, not the order — the same discipline the compiler's own tests use, which assert order-independent invariants and run under ThreadSanitizer. See [GRAMMAR.md](GRAMMAR.md) for the cooperative scheduler's specific artefacts, including why fan-out work-queues do not distribute when interpreted.

---

### Streaming pipes

`producer | consumer.` connects functions into a pipeline. A stage emits with `output
<value>.` and consumes with `for each <name> from the input:`.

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

A stage ends its output stream by returning, which tells the next stage downstream that the values have run out. Stages need no enclosing rabbit — a pipe spawns its stages, joins them, and cleans up its channels on its own.

Interpreted, a pipe is buffered: each stage runs to completion and the next drains the buffer. Compiled, every stage is its own thread and values stream through as produced. The observable output order is the same either way, because each channel is FIFO.

#### Restrictions

- **A pipe is all function stages or all `run` stages** — the subprocess form (`run "ls" | run "wc"`, covered under Process execution) cannot be mixed with function stages. Doing so is refused.
- **A stage function may be used at one input element type** across the whole program. Feeding the same function numbers in one pipe and text in another is a type error.

#### How stage types are checked

`for each n from the input:` gives the iterator no type, so a stage's input type can only come from the stage before it. The type checker walks each pipe left to right, carrying every stage's output type into the next as its input, and checks that stage's body against it:

```cufet-refused
Bind void to emit-nums:
    Output 1.
Done.

Bind void to shout:
    For each n from the input:
        State the length of n.      ← type error: 'the length of' works on text only
    Done.
Done.

emit-nums | shout.
```

The consequence to be aware of: **a consumer body is checked at the pipe, not where it is written.** A stage function never used in a pipe has an unchecked `from the input` body. And stages reached indirectly — a lambda, or a function held in a variable — stop the chain, leaving stages after them unchecked rather than wrongly reported.

---

### Signal handling

Cufet provides **cooperative (poll-based) interrupt handling**. When the process receives `SIGINT` (e.g. Ctrl+C), a flag is set; the program checks it at controlled points:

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

- **`an interrupt is requested`** — `fact`; true when a `SIGINT` has arrived since the last `Acknowledge the interrupt.` (or since program start). Stays true until acknowledged.
- **`Acknowledge the interrupt.`** — statement; clears the pending interrupt flag. Subsequent checks return false until the next `SIGINT`.
- **`Yield.`** — yields to the scheduler and acts as an interrupt checkpoint. Blocked `the delivery from` and `the awaited result of` also wake on interrupt, so a program that yields or blocks naturally is interruptible without polling `an interrupt is requested`.

#### How far an interrupt reaches

The polling constructs above behave identically on both backends.

**A program that never mentions interrupts is interrupted for you.** If neither `an interrupt is requested` nor `Acknowledge the interrupt.` appears anywhere in it, Ctrl-C stops it: interpreted, every statement is a checkpoint; compiled, the default signal disposition applies. Either way the program ends and exits 130.

**A program that does mention them is in charge of its own.** Ctrl-C then only sets the flag, and nothing unwinds until the program polls — which is the entire point of cooperative handling, and the reason the rule is decided from the whole program rather than statement by statement. A poll anywhere puts you in charge everywhere.

The practical consequence, if you handle interrupts: a tight loop that contains no `Yield.`, no blocking call and no poll cannot be interrupted mid-loop. **A second Ctrl-C always terminates**, so a program in that state is never unkillable from its terminal.

**Compiled, interruption is genuinely preemptive.** The runtime installs a real `sigaction` handler whose only job is to set a flag (so it is async-signal-safe), and each thread establishes a landing pad it unwinds to at its next checkpoint. In practice:

| Situation | Interpreted | Compiled |
|---|---|---|
| Loop containing `Yield.` | interruptible | interruptible |
| Tight loop in a program that never mentions interrupts | interruptible — every statement is a checkpoint | interruptible — the default signal disposition applies |
| Tight loop in a program that handles its own interrupts | not interruptible until it polls; a second Ctrl-C terminates | not interruptible until it polls; a second Ctrl-C terminates |
| Blocked on `the delivery from` | interruptible | interruptible — a real blocked thread genuinely wakes |
| Inside a running task | interruptible at its checkpoints | interruptible; the task unwinds, its unmakers run, its files close, and the rabbit reaps it at the join |
| Waiting at a rabbit's `Done.` for tasks | n/a | the wait ends as its tasks unwind, and the program then tears down |

An interrupt that is never acknowledged tears the program down cleanly — open files are flushed and closed, channels freed, regions released — and exits with status 130, the conventional `128 + SIGINT`.

Handling signals **other than `SIGINT`** is not a language feature on either backend. Note also that arithmetic faults never arrive as `SIGFPE`: `number` is a software decimal, so division by zero is a checked condition raised as an ordinary catchable Cufet exception. See the error-handling section.

---

## Part VIII. Modules

### Modules (`Pull`)

**A module is an object that says it is one, and `Pull` brings it into scope.** That is the whole idea. A book is a module that ships with the language; there is no privileged category.

An object declares itself pullable by conforming to `module`:

```cufet
Define object greeting-kit with () and module:
    Bind text to greet, given (the text who):
        Return "hello, " joined to who.
    Done.
Done.

Pull greeting-kit.
    State cast greeting-kit's greet on ("world").
Done.
```

`module` is a **marker** — it requires no methods at all. It exists so that being pullable is something an author *claims* rather than something every object turns out to have. An object that does not conform is refused at the pull site, and the message names the fix.

**Articles are noise**, so `Pull greeting-kit.` and `Pull a greeting-kit.` are the same statement, and the name can be aliased exactly as a rabbit's can:

```cufet-fragment
Pull greeting-kit as kit.
    State cast kit's greet on ("aliased").
Done.
```

`Pull a rabbit.` is this same form, with a name the language ships.

**A module may live in another file.** A pull looks for a bundled book, then for a module defined here, then for `‹name›.cufe` **beside the file that pulls it**, and finally in the project's shared `books` folder:

```cufet-fragment
Pull greeting-kit.                  ← loads greeting-kit.cufe if nothing here is called that
    State cast greeting-kit's greet on ("world").
Done.
```

**Beside the file that pulls it** — which, when one book pulls another, means beside *that book* rather than beside whatever program started things. A folder holding a book and what it needs works wherever you put it.

**A project is a directory with a `blueprint.cufe` in it**, found by walking up from the file. Books that more than one of its programs need go in `books/` at the root:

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

**Local wins.** A `canvas.cufe` sitting beside `paint.cufe` is the one `paint` gets, and `game` still gets the project's. The shared folder is a default, not a ceiling.

Only the blueprint's *location* is read; it is never run. Finding a file is a walk up the tree, and `cufet check`, the editor and a plain `cufet run` all resolve pulls without executing anything. No blueprint above a file means no project, and a pull then looks only beside the pulling file — so a loose `.cufe` anywhere on disk keeps meaning exactly what it meant.

**Either spelling reaches a file.** `Pull a book on ‹name›.` and `Pull a ‹name›.` both load one; which you write depends on what the thing IS, not on where it lives — see [Books and modules](#books-and-modules) below.

That file declares its module the same way any file would, and nothing else changes: members are reached through the name, and the binding ends at `Done.` A module may pull another; a ring of them is refused, and the message names the ring.

**A file’s top level belongs to that file.** What a loaded file declares beside its module — a helper function, a constant, a type — is reachable inside that file and nowhere else:

```cufet-fragment
Pull a book on kit.
    State cast kit's use on (1).       ← the module: yours to call
Done.
State cast helper on (10).             ← refused: kit.cufe’s own helper
```

So a book author keeps working material without marking anything private, and two books may each have a `helper` without colliding. There is no `private` keyword — for a PULLED book, the file is what hides. Inside a project it is the directory; see below.

#### A project, and its directories

**A project is a directory tree with `blueprint.cufe` at its root**, and inside one **each directory is a namespace named after itself**. The files of a directory share a single top-level scope, and nothing is pulled between them:

```cufet-fragment
Bind number to width:                  ← tools/snake/board.cufe
    Return 20.
Done.
```
```cufet-fragment
State "the field is {cast width} across".   ← tools/snake/snake.cufe, no pull
```

Another directory of the same project is reached by **qualifying** it — the directory's own name, and the member you want:

```cufet-fragment
State cast terminals's read-key.       ← tools/snake/snake.cufe reaching tools/terminals/
```

**A folder's files already are a group of declarations under one name.** `and book` said that a second time, and a `Pull` between two files of one folder said it a third. Books, modules and `Pull` all still work inside a project and nothing refuses them — there is simply nothing left for one to do. What they are FOR is a book in `books/`, which is somebody else's code, and a region's lifetime: both are boundaries a qualification cannot cross.

**What a directory offers is what its files DECLARE** — functions, object types and interfaces, plus any `permanently` constant. A plain `Define` at a file's top level is a value binding in that file's own body, not a name the directory hands out; two programs in one directory may each have their own `Define asking as …` and neither sees the other's.

⚠ **Only the file you RUN runs.** A neighbour contributes its declarations and nothing else, which is why two programs may share a directory — each of them starts something on its last line.

**A repeated top-level name within one directory is refused**, naming both files. There is nothing between them to keep two apart, so the second would silently replace the first.

**A name that is also a directory of the project is refused**, because `terminals's read-key` would then have two readings. A directory cannot qualify ITSELF: inside `tools/terminals/`, its own names are already in scope, so write `put` rather than `terminals's put`.

**No blueprint above a file means no project**, and everything above is then exactly as it was: a loose `.cufe` has no neighbours and pulls its books beside itself.

#### Drawing the tree

A folder is two things by default: how files are organised, and a namespace wall. **The blueprint may draw the project's tree** to say which, for every folder with Cufet source in it:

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

**A folder at the left edge is its own namespace; one indented under another belongs to it.** A folded folder keeps its own names and sees the folders above it: a file in `front-end/checker/` reaches what `checker/` declares and what `front-end/` declares, by their plain names. A sibling — `front-end/parser/` — is reached by qualifying it, `parser's program-tree`, the same possessive that crosses into another namespace. So every name written bare is found by walking UP the tree from the file. `snake` and `terminals` stay walls, as before.

- **Siblings may share a name**; a folder may not declare one that a folder above it already has — the nearer would win without a word, which is the reason a local has to say `a shadow`.
- **A local may take a sibling's function name**, since that function is not a name the file sees bare.
- **From outside**, `front-end's …` reaches what `front-end/` itself declares.

- **Folders only.** The filesystem lists the files; a file joins its folder by being there.
- **Every folder, once there is a tree** — every folder with Cufet source in it or beneath it, so the drawing can be trusted to be the whole project. Folders with no Cufet source (build output, `.git`) are not drawn, and `books/` belongs to the pins.
- **Read, never run.** `tree` must be `Return` of a written-out text; anything else in its body is refused, because resolving a name executes nothing.
- **The drawing is read strictly**, since it is the one place indentation means something: tabs mixed with spaces, an indent matching no level above it, a folder that is not there, a folder drawn twice and a source folder left out are each refused, on the drawing's line.
- **No tree, no change** — every folder is its own namespace.

#### What a module carries

**A module may hold TYPE declarations as well as members**, and that is the only way a type crosses a file boundary — a file's top level is private, and an object body otherwise takes only `Bind`, `Get` and `Set`:

```cufet-fragment
Define object shapes with () and module:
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

Pulling it brings the type into scope **by its short name**, for the length of the block — the same way `matrix` arrives with `collections`:

```cufet-fragment
Pull a shapes.
    Define here as a new point { the across 3, the up 4 }.
    State cast here's sum.                                   → 7
Done.

Define there as a new point { the across 1, the up 1 }.      ← refused: not in scope
```

**Members are what an object HAS; declarations are what a module CARRIES.** A type is not a member — it is not reached with `'s` and no interface can require one — so only a module may carry one, and an ordinary object that tries is refused with a message naming the fix.

Two modules may each carry a `point` without colliding.

The files are resolved and compiled **together**, as one program. Cufet has no separate compilation, and multi-file is about writing a program across files rather than building them independently.

#### Books and modules

**A book is a module that owns no LIFETIME** — what another language would have made a header file. It says so with `and book`, and every book is a module. The surface then reads the difference: you consult a book, and you have one of a module.

```cufet
Pull a book on math.
    State math's pi.
Done.
```

`Pull math.` is refused, and so is `Pull a book on ‹a module you hold one of›.` Pulling is one mechanism and asks the same question everywhere, but the surface says which KIND of thing you are pulling. The noun is what reads: *a book on math* is English, *a math* is not.

Nothing about the bundled books is privileged here — `math` is a book because it says it is one, and anybody's module can say the same.

**A region is a module that OWNS one.** It says so with `and region`, and pulling it opens a lifetime that its `Done.` closes — values made inside live in that region and are gone after:

```cufet
Define object workspace with () and region.

Pull workspace as bench.
    Define scratch as a series of number with (1, 2, 3).
    State the number of scratch.
Done.
```

**A rabbit is one of these, not an exception to them.** `Prelude/rabbit.cufe` says `and region` like any other, so the thing a rabbit does is a thing the language offers rather than a power one built-in type was given. A region you wrote can be told to bury, and the stash it hands back is an ordinary `stash of T`:

```cufet-fragment
Bind number to counting-up, given (the workspace bench, the number first-value):
    Define next as first-value.
    Repeat:
        Have bench bury next.
        The next becomes next + 1.
    Until false.
Done.
```

**The region rules are the rabbit's rules, because they are one set of rules.** A value made inside a region may not be stored where it would outlive it — *"this value lives in a shorter-lived region than its destination"* — and that is enforced for your region exactly as it is for a rabbit.

**`and book and region` is refused.** A book owns no lifetime and a region is nothing but one, so they are opposite claims. `and module and region` is allowed but says one thing twice.

`Pull books on ‹a›, and ‹b›.` applies one spelling to every name, so all of them must be books. A book and a module you hold one of are pulled by different words, so they nest rather than sharing a statement.

**The spelling must match, and the refusal says which way round it went.** A bundled book pulled with the plain form:

```cufet-refused
Pull math.
    State math's pi.
Done.
```
```output
That doesn't work: 'math' is a book, so it is pulled as one.
The plain form is for a module you have one of; a book owns no lifetime, so it is consulted rather than held.
Here on line 1, you're trying to pull 'math' with the plain form.

Write 'Pull a book on math.' — or 'Pull books on math, and <other>.' for several at once.
```

A book you declared yourself, the same way round:

```cufet-refused
Define object trigonometry with () and book:
    Bind number to answer: Return 1. Done.
Done.

Pull a trigonometry.
    State trigonometry's answer.
Done.
```
```output
That doesn't work: 'trigonometry' is a book, so it is pulled as one.
'trigonometry' says 'and book', so it owns no lifetime of its own — which is why it is consulted rather than held.
Here on line 5, you're trying to pull 'trigonometry' as though you had one of it.

Write 'Pull a book on trigonometry.' instead.
```

And a module pulled as a book, which is the other direction — note that the fix offers both ways out, because only the author knows which one is meant:

```cufet-refused
Define object ledger-kit with () and module:
    Bind number to answer: Return 1. Done.
Done.

Pull a book on ledger-kit.
    State ledger-kit's answer.
Done.
```
```output
That doesn't work: 'ledger-kit' is not a book.
'ledger-kit' is a module: it may own a lifetime of its own, so you have one of it rather than consulting it.
Here on line 5, you're trying to pull 'ledger-kit' as a book.

Write 'Pull a ledger-kit.' instead — or add 'and book' to its definition if it owns no lifetime.
```

**Saying both is refused**, in either order. A book is already a module, so the pair adds nothing and reads as a claim to be both kinds at once:

```cufet-refused
Define object almanac with () and book and module:
    Bind text to motto: Return "steady". Done.
Done.

Pull a book on almanac.
    State almanac's motto.
Done.
```
```output
That doesn't work: 'almanac' says both 'book' and 'module', and a book is already a module.
'book' is the narrower kind: a module may own a lifetime and a book may not, so saying both adds nothing and claims two answers to one question.
Here on line 1, you're trying to declare 'almanac' as a book and a module at once.

Say 'and book' on its own if 'almanac' owns no lifetime, or 'and module' on its own if it owns one.
```

**Pulling instantiates.** `Pull a rabbit as hopper.` makes a region rather than naming a shared one, and a module is the same — so a module with fields is refused, because a pull site has nowhere to put their values. Build one of those with `a new <type> { … }` instead.

A pull is a **scope**: the binding is gone after `Done.`

### Books, matrices, and foreign source

Books have a reference of their own: **[BOOKS.md](BOOKS.md)**.

- [Books (the standard library)](BOOKS.md#books-the-standard-library) — `math`, `collections` and `chance`, and what pulling one gives you
- [Matrix](BOOKS.md#matrix) — a `collections` member, documented with the book it comes from
- [Foreign source (`axiom`)](BOOKS.md#foreign-source-axiom) — `Pull a book on the c-language.` is a book with no members: it admits C source held as a value
- [Patterns (`regex`)](BOOKS.md#patterns-regex) — `Pull a book on regex.` admits patterns in brackets, read at check time rather than when the line runs

---

## Part IX. Compiling

### Compiling to a native binary

Cufet runs two ways. Interpreted, it executes directly. Compiled, it emits C, invokes `gcc`, and produces a native executable with no managed runtime — no .NET, no garbage collector, no interpreter loop.

```
cufet program.cufe                  run it (interpreted)
cufet build program.cufe            compile to a native binary
cufet build                         build the PROJECT, from its blueprint.cufe
cufet install                       fetch the books that blueprint PINS
cufet emit-c program.cufe out.c     emit the C, without invoking gcc
cufet pulls program.cufe            list the FILES it brings in
cufet page book.cufe                write a reader's page for the book in it
```

**`pulls` exists so a blueprint need not list dependencies by hand.** It prints one `<file>: <pulled>` line per pair, always prefixed, however many files you ask about:

```
$ cufet pulls shell.cufe repl.cufe
shell.cufe: repl.cufe
shell.cufe: terminals/terminals.cufe
repl.cufe: shell.cufe
repl.cufe: terminals/terminals.cufe
```

**A NEIGHBOUR is a dependency too**, which is why each of those two names the other: they share a directory, so each is part of the other's program and a change to one really does make the other's build stale. Nothing in either file says so — that is the point of generating the list.

**`check` and `tokens` also take `--as=<path>`** — check this text as though it were that file. An editor checking UNSAVED text has to write it somewhere, and a program's neighbours, its namespaces and its `books/` folder are found from the directory the file is IN — so a scratch copy elsewhere is a different program. The text comes from the file given; `--as` only says where it belongs and what to name the report after.

It reports what the **loader resolved**, not a re-reading of your source, so it cannot disagree with what a build actually loads. Bundled books never appear — `math` and `the c-language` are spliced in without being paths, and a build `need` has to be something that can be hashed. It is **transitive**, because a file pulled by a file you pull is equally a reason to rebuild.

A file that does not type-check still reports its pulls. `pulls` is a question about loading, and a build whose source is momentarily broken must still know what to watch.

**`build` is overloaded by arity.** With a file it compiles that one file; with nothing it reads `blueprint.cufe` and does what the build description says — see [BOOKS.md](BOOKS.md#blueprints-blueprints). `cufet build blueprint.cufe` is refused by name, because under the overload it would quietly compile the build description itself into a binary.

**`install` reads the PINS in that same blueprint** — each one a book, a git source and an exact commit — clones each source once into `books/.cufet-cache/`, and writes the pinned file to `books/`, where a pull already looks. Books that a fetched book pins are fetched too, so a project pins what it uses and not what its books use. Full detail, including the `pin` shape, is in [BOOKS.md](BOOKS.md#pinned-books-cufet-install).

⚠ **Reading a fetched book's pins RUNS its blueprint**, so installing a book runs code from its repository. That is the npm/pip postinstall hazard, taken deliberately so a blueprint may compute its pins; `install` names each blueprint before it runs one. `install` requires **`git` on your `PATH`**, and nothing else — there is no registry, and publishing a book is `git push`.

`build` requires **`gcc` on your `PATH`**. Nothing else — the generated C is self-contained, with no external libraries and no flags beyond `-O2`, `-pthread` and `-lm`.

**A file with nothing to run is refused, by both verbs.** Cufet has no `main` — the top-level statements are the program — so a file whose top level is only declarations would start and finish having done nothing:

```
$ cufet build terminals.cufe
build: 'terminals.cufe' declares things but never does anything — there is nothing to run.
  Every item at its top level is a declaration, so the program would start and finish
  having done nothing. A file like this is a library: pull it from the program you are
  building, and build that.                                              ← exit 2
```

`check` still accepts such a file, and that is deliberate: checking a library is exactly what a library author wants, and a book is compiled as part of whatever pulls it. The mistake is in asking that file to BE a program, never in the file.

**Builds are always optimized.** There is no debug build and no `--release`: a compiled Cufet program is the fast one, every time. If you need an unoptimized build — stepping through the generated C in a debugger, say — use `emit-c` and compile it yourself with whatever flags you want. `emit-c` is the escape hatch for cross-toolchain builds and for reading what was generated.

**The runtime is a separate translation unit.** `emit-c program.cufe out.c` writes three files — `out.c` (your program), plus `cufet-runtime.c` and `cufet-runtime.h` beside it. Compile them together anywhere:

```
gcc out.c cufet-runtime.c -o program -pthread -lm
```

Keeping the runtime out of `out.c` is what makes that file readable. `build` compiles the runtime once and caches the object under your user cache directory (`%LOCALAPPDATA%\cufet` on Windows, `$XDG_CACHE_HOME/cufet` or `~/.cache/cufet` elsewhere; `CUFET_CACHE_DIR` overrides it), so later builds only compile your program. **The cache is never required** — if it cannot be written, the runtime is compiled alongside your program and the build succeeds anyway.

The lexer, parser, and type checker are shared, so a program that type-checks does so identically either way, and every error message you have seen in this document is the same in both.

**Checking native compatibility ahead of time** — `cufet check --native` runs the code generator without invoking `gcc` and reports what it **refuses**, as warnings, since those programs still interpret:

```
cufet check --native program.cufe
```

> **A clean `--native` is not a promise the build will succeed.** It reports refusals, and a refusal is the code generator saying so out loud. It cannot report a defect *in* the generator — code that is emitted but does not compile — because from the generator's side that looks like success. `cufet build` is the only thing that proves a program builds, because only `gcc` reads the result.
> If `build` fails on the generated C, that is a **bug in Cufet, not in your program** — every line `gcc` saw was written by the compiler — and it says so, with `emit-c` to get the generated source to report alongside it.

#### What you get

A compiled program is an ordinary native executable. Its sections are real: functions you `Bind` become machine symbols, a text value bound `permanently` sits in read-only data, and each thread's region stack is thread-local storage.

`number` compiles to an exact software decimal that is bit-for-bit identical to the interpreter's, so arithmetic does not quietly change meaning when you compile. Regions become real bump-allocated arenas. Tasks become real threads.

#### Where the two differ

Compiled output is expected to equal interpreted output — that is enforced by the test suite, which compiles each program, runs the binary, and compares. Where they disagree, one of them is a bug rather than a documented difference.

The exceptions are few and each is noted where it arises:

- **Concurrency scheduling** — cooperative when interpreted, genuinely parallel when compiled. No interleaving is specified.
- **Seeded randomness** is reproducible within a backend, not across them.

#### Platform notes

Concurrency and subprocesses build and run on Windows with mingw as they do on Linux and macOS. Signal handling is the exception: mingw has no POSIX signals, so a program compiled there is always ended by Ctrl-C — `an interrupt is requested` never becomes true, and `Acknowledge the interrupt.` has nothing to clear.
