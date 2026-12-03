# Foreign source (axiom)

## Purpose

`Pull a book on the c-language.` admits C source, written in square brackets and held as a value, an axiom. Cufet cannot check it, and takes it as given.

## Syntax

```
Pull a book on the c-language.
    Define c-language <type> <name>, given (the <type> <name>, …), as [<C>].
    Define c-language <name> as [<C>].
    Define c-language <name>, given (the term <name>, the c-language axiom <name>), as [<C>].
    … as [<C>], and free it with <axiom>.
    cast <name> on (<argument>, …)
    <name> on (<argument>, …)
Done.
```

## Semantics

**The brackets** hold foreign source, and appear nowhere else in Cufet. Inside them nothing is Cufet: no holes, no escapes, no comments. Brackets nest; `\]` writes a lone one.

**The tag** `c-language` says who reads the source, and cannot be left out. The full spelling is `Define the c-language number axiom get-pid as […]`; the article and `axiom` may drop.

**Three kinds, by what the declaration says it gives back:**

- **Says a result**: something to run, with `cast`. As a statement, `Cast x on (…).` drops the result. The source is spliced where an expression goes, so a loop needs C's statement-expression, `({ … })`.
- **Says nothing, takes nothing**: a preamble, pasted once above every other axiom, so its declarations are shared. Never run.
- **Says nothing, takes parameters**: source with holes. `x on (…)`, without `cast`, fills the holes and gives the source back unrun, for a program that writes C.

**Parameters** are reached in the source by their article: `the subject`. Values cross, never source text: a `number` is a `long long`, range-checked; a `text` a `const char*`, UTF-8, valid for the call; a `fact` an `int`, 1 or 0. A parameter the source never mentions is refused. A reserved word cannot be one.

**Results**: `number` for any C whole number, exact; `fact` for anything with a truth value; `voidable number` for a `float` or `double`, to 17 significant digits, with NaN, an infinity or an unrepresentable magnitude as `void`; `voidable address` for a pointer; `voidable text` for a `char*`, copied, with NULL as `void`. A text result must be `voidable text`. The wrong numeric kind is refused by the C compiler.

**Holes**, in source with holes: `the term <name>` takes a text that must be a C name; `the c-language axiom <name>` takes complete C source; a `text`, `number` or `fact` goes in as a C literal, quoted and escaped. A hole counts only where no letter, digit, `_` or `-` follows it.

**Addresses** may be held only inside a rabbit, and `and free it with <axiom>` releases one on every way out of the block (see address).

**What it reaches**: the C standard library, plus POSIX on Unix and Win32 and winsock on Windows, with no `#include` to write. A library of your own cannot be linked yet.

**Running one needs a C toolchain**, on both backends. Every axiom a program can run is built before it starts, so one that does not compile means no output at all. Where there is no toolchain, such as the web playground, the program refuses to run. C's own global state belongs to one process: the interpreter's, or the compiled program's.

**An axiom binding is permanent**, so a function body may use it.

## Examples

```cufet
Pull a book on the c-language.
    Define c-language helpers as [static int twice(int x) { return x * 2; }].
    Define c-language number four as [twice(2)].
    Define c-language number sum-to, given (the number top),
        as [({ int s = 0; for (int i = 1; i <= (int)the top; i++) s += i; s; })].
    Define c-language voidable text describe, given (the number code), as [strerror(the code)].

    State cast four.
    State cast sum-to on (10).
    State (cast describe on (0)) is not void.
Done.
```
```output
4
55
true
```

Source with holes, filled and kept:

```cufet
Pull a book on the c-language.
    Define c-language eq-function, given (the term type-c, the term eq-name, the c-language axiom test),
        as [static int the eq-name(the type-c a, the type-c b) { return the test; }].
    State eq-function on ("int", "int_eq", [a == b]) converted to text.
Done.
```
```output
static int int_eq(int a, int b) { return a == b; }
```

Refused: an axiom without its tag.

```cufet-refused
Pull a book on the c-language.
    Define get-pid as [getpid()].
Done.
```

## See also

[axiom](axiom.md) · [address](address.md) · [cufet](cufet.md) · [regex](regex.md) · [Pull a rabbit](pull-a-rabbit.md)
