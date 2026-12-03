# Pull

## Purpose

`Pull` brings a book or a module into scope for a block, and `Done.` takes it away. A rabbit is pulled the same way (see Pull a rabbit).

## Syntax

```
Pull a book on <book>.
    <statements>
Done.
Pull a book on <book> as <name>.
Pull books on <book>, <book>, and <book>.
Pull books on <book> as <name>, and <book>.
Pull <module>.
Pull <module> as <name>.
```

## Semantics

**A book** is a module that owns no lifetime, and is pulled `a book on <name>`, or several at once with `books on <a>, <b>, and <c>`. The bundled books are `math`, `collections`, `chance`, `blueprints`, and the language books `the c-language`, `cufet` and `regex`, which admit a syntax rather than offering members.

**A module** is an object that says `and module`, and is pulled by its name; an article before it changes nothing. A module may own a region, with `and region`, and then its `Done.` closes it, as a rabbit's does.

**The spelling must match the kind.** A book pulled plainly, or a module pulled as a book, is refused, and the refusal gives the right spelling. `Pull books on` naming one that is not a book is refused. To pull both kinds, nest the pulls.

**Members** are reached with `'s`: `math's pi`, `cast collections's maximum of (scores)`. `as <name>` renames it inside the block. A module's object types, carried in its body, are in scope by their short names for the block.

**A pull is a scope.** The pulled name and everything defined in the block are gone after `Done.` Pulls nest. A `Bind` directly inside a `Pull` body is top-level, and a constant there is the program's.

**What a module hands out.** A module that declares interfaces hands out only what they declare; one that declares none hands out every method. Inside it, through `one`, everything is reachable. A module with fields is refused when pulled: make one with `a new <type> { … }`.

**Where a pulled name is found**: a bundled book; then a module defined in this file; then `<name>.cufe` beside the file that pulls it (beside the book, when one book pulls another); then `<name>.cufe` in the project's `books` folder. The nearest wins. A name found nowhere is refused, listing the places looked. A ring of pulls is refused.

**A pulled file is a library.** Its top level may declare things, `Define` values and hold `Pull` blocks; anything else there is refused at the pull. What it declares beside its module is private to that file, so two books may each have a `helper`.

**A project** is a directory holding a `blueprint.cufe`, found by walking up from the file. Inside one, each directory is a namespace named after itself: its files share one top level with no pulls between them, and another directory's member is reached as `terminals's read-key`. A directory offers what its files declare, and their `permanently` constants. Only the file you run runs; its neighbours contribute declarations only. One name declared twice in a directory is refused, naming both files.

## Examples

Books:

```cufet
Pull books on math, and collections as c.
    State math's square-root of (16).
    State c's maximum of (a series of number with (5, 3, 9)).
Done.
```
```output
4
9
```

A module, and the types it carries:

```cufet
Define object shapes with () and module:
    Define object point with (the number across, the number up):
        Bind number to sum, one's across + one's up.
    Done.
    Bind point to origin, a new point { the across 0, the up 0 }.
Done.

Pull shapes as kit.
    Define here as a new point { the across 3, the up 4 }.
    State cast here's sum.
    State cast kit's origin.
Done.
```
```output
7
point(across: 0, up: 0)
```

Refused: a book pulled without `a book on`.

```cufet-refused
Pull math.
    State math's pi.
Done.
```

Refused: a module's type used after its block.

```cufet-refused
Define object shapes with () and module:
    Define object point with (the number across, the number up).
Done.

Pull shapes.
    Define here as a new point { the across 3, the up 4 }.
Done.
Define there as a new point { the across 1, the up 1 }.
```

## See also

[Pull a rabbit](pull-a-rabbit.md) · [Define object](define-object.md) · [Define interface](define-interface.md) · [math](math.md) · [collections](collections.md) · [chance](chance.md) · [cufet](cufet.md) · [Foreign source (axiom)](foreign-source.md) · [regex](regex.md) · [blueprints](blueprints.md)
