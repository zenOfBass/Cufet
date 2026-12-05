# address

## Purpose

An `address` is a C pointer held by Cufet: got from C, handed back to C, and never read through except as text.

## Syntax

```
voidable address
the address <name>
the text at <address>
… as [ … ], and free it with <axiom>.
```

## Semantics

**It only comes from C**: a C axiom declared `voidable address` gives one. There is no address-of operator, and one type of address: a `char*` and a `FILE*` are the same type here. NULL arrives as `void`.

**Held only inside a rabbit.** Holding one outside any rabbit's block is refused, and so is storing one where it would outlive the rabbit open where it was got: in a series, a map or a variable made further out.

**`the text at <address>`** is the only read through one. It copies the C string into the rabbit's region, as a `voidable text`; a void address reads as `void`.

**`and free it with <axiom>`**, on the declaration that acquires it, names an axiom taking one `address` that releases it. It runs on every way out of the block, an exception included. A void result is not freed, an axiom with no such clause is never freed, and nothing checks the named axiom is the right one.

**Printing** gives `<address>`.

## Examples

```cufet
Pull a book on the c-language.
    Define c-language number release, given (the address held), as [(free(the held), 0)].
    Define c-language voidable address copy-of, given (the text word), as [strdup(the word)], and free it with release.

    Pull a rabbit.
        Define held as cast copy-of on ("hello").
        State the text at held but void is "-".
    Done.
Done.
```

Refused: an address held outside a rabbit.

```cufet-refused
Pull a book on the c-language.
    Define c-language voidable address copy-of, given (the text word), as [strdup(the word)].
    Define held as cast copy-of on ("hello").
Done.
```

## See also

[Foreign source (axiom)](foreign-source.md) · [Pull a rabbit](pull-a-rabbit.md) · [Regions](regions.md) · [axiom](axiom.md)
