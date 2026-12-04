# blueprints

## Purpose

The `blueprints` book makes a file a build description: `blueprint.cufe`, which says what `cufet build` does and which books `cufet install` fetches.

## Syntax

```
Pull a book on blueprints.
    Bind series of step to blueprint:
        Return a series of step with (a record with (the name …, the needs …, the makes …, the runs …), …).
    Done.
    Bind series of pin to books:
        Return a series of pin with (a record with (the name …, the source …, the commit …), …).
    Done.
    Bind text to tree, <<…>>.
    blueprints's checksum of (<path>)
Done.
```

## Semantics

**Two shapes.** A `step` is a record of `the text name`, `the series of text needs`, `the series of text makes` and `the series of text runs`; a `pin` is `the text name`, `the text source` and `the text commit`. Each is a name for that record shape, not a new type: a step is built with `a record with (…)`. Like any book's type, each name means the type only inside the pull.

**`blueprint`** gives the steps. `runs` is the command, program first. `needs` are paths that must exist first; `makes` are paths it produces, which is how another step comes to need it. The order is worked out from those; there are no edges to write. Every path is relative to the project's root, the folder holding `blueprint.cufe`.

**`cufet build`**, with no file, reads `blueprint.cufe` in the folder it runs from and does what it describes. A step runs when its command or the checksum of anything it needs has changed since it last ran, or when something it makes is gone; otherwise it is skipped, saying nothing. The record is kept in `.cufet-build`. A need that is not there stops the build, naming the step and the path; steps that need each other are refused. `cufet build blueprint.cufe` is refused.

**`books`** gives the pins. `cufet install` clones each source with `git`, reads the named commit, and writes `books/<name>.cufe`. A fetched book's own pins are followed, and its blueprint is run to read them, so installing a book runs code from its repository.

**`tree`** draws the project's namespaces, when its folders should fold together: a folder at the left edge is a namespace, and one indented under another belongs to it. It must return a written-out text, and is read, never run.

**`blueprints's checksum of (<path>)`** is FNV-1a, 64-bit, over the file's bytes, as `voidable bits`: `void` when the file cannot be read. It detects change, and does not resist an adversary.

**Running a blueprint** as a program performs nothing: it defines `blueprint` and calls nothing.

## Examples

```cufet
Pull a book on blueprints.
    Bind series of step to blueprint:
        Return a series of step with (
            a record with (
                the name "shell",
                the needs a series of text with ("tools/shell.cufe"),
                the makes a series of text with ("build/cufetsh"),
                the runs a series of text with ("cufet", "build", "tools/shell.cufe")),
            a record with (
                the name "smoke",
                the needs a series of text with ("build/cufetsh"),
                the makes a series of text,
                the runs a series of text with ("build/cufetsh", "--version"))).
    Done.
Done.
```

Refused: `step` outside the pull.

```cufet-refused
Define steps as a series of step.
```

Refused: the checksum outside the pull.

```cufet-refused
Define mark as blueprints's checksum of ("blueprint.cufe").
```

## See also

[Pull](pull.md) · [Files and directories](files-and-directories.md) · [`Run` and pipes](run-and-pipes.md)
