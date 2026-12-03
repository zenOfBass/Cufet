# axiom

## Purpose

An axiom is C source held as a value under a name. As a type, it is an axiom that can be passed around unrun, and cast where it lands.

## Syntax

```
the c-language <type> axiom <name>
the c-language <type> axiom given (the <type>, …) <name>
the c-language axiom <name>
```

## Semantics

**An axiom that says what it gives back** is something to run, and its type is written the way its declaration reads, with `given (…)` saying what it takes, as a function type does. It may be passed, kept in a series or a field, and cast wherever it lands. Which axiom runs is decided where it is cast; the source of each is still fixed where it was written.

**`the c-language axiom <name>`**, with no result and taking nothing, is complete source as a value: the kind a code hole takes, and what `converted to text` turns into its text. Source that still takes parameters, written as a type, is refused.

**An axiom with no result** cannot be written as a type to run: running it would have to produce something.

**An axiom and a function are different types**: neither fills a parameter declared as the other.

**An axiom binding is permanent**, so a function body may use it.

**Printing** an axiom to run gives `<axiom>`; source prints as its text.

**Other language books.** A `cufet` axiom that names its result is an ordinary function value, and a `regex` pattern is a `fact function given (the text)`. Neither is of an axiom type.

Declaring an axiom, and what crosses to C and back, are on Foreign source (axiom).

## Examples

```cufet
Pull a book on the c-language.
    Define c-language number length-of, given (the text subject), as [(int)strlen(the subject)].
    Define c-language number first-byte, given (the text subject), as [(int)(the subject)[0]].

    Define the jobs as a series of c-language number axiom given (the text) with (length-of, first-byte).

    For each job in the jobs, repeat:
        State cast job on ("hello").
    Done.
Done.
```
```output
5
104
```

Refused: an axiom type that says nothing about its result, but takes something.

```cufet-refused
Bind void to run-it, given (the c-language axiom given (the text) job), State 1.
```

## See also

[Foreign source (axiom)](foreign-source.md) · [cufet](cufet.md) · [regex](regex.md) · [address](address.md) · [function](function.md)
