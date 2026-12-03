# cufet

## Purpose

`Pull a book on cufet.` admits Cufet source held under a name: a function body to run, or a block of declarations placed where `Cite` says.

## Syntax

```
Pull a book on cufet.
    Define cufet <type> <name>, given (the <type> <name>, …), as [
        <statements>
    ].
    Define cufet <name> as [
        <declarations>
    ].
    Define cufet <name>, given (the term <name>, the <type> function <name> unto <type>, the <type> <name>), as [
        <declarations>
    ].
    Cite <name>.
    Cite <name> on (<fill>, …).
Done.
```

## Semantics

**Says a result**: a function body. Any Cufet type may come back, and it is a value like any function, cast as one.

**Says nothing**: a block of declarations, holding objects, interfaces, `Define`s and `Bind`s. Declaring it places nothing; **`Cite <name>.`** places its declarations where the `Cite` is. A type belongs to the program wherever it is placed; a value is a local there, so one block cited twice makes two separate locals. A block may be cited before its declaration. A block never cited places nothing, and its name cannot be stated, passed or read.

**What a block may use**: what belongs to the program (a function, a type, a `permanently` constant, a pulled book) and what it declares itself. Nothing else, so it cannot pick up a local from where it is cited. A block that holds a function may be cited only at the top level or directly inside a `Pull`.

**Holes.** A block's `given` names holes, and `Cite <name> on (…)` fills them and places a copy. `the term <name>` is a name the block makes, filled with a name in quotes, and must be declared by the block. `the <type> function <name>` (with `unto <type>` for a method) is a function or method the block calls, filled with its bare name. `the text <name>`, `the number <name>` and `the fact <name>` take a literal. A hole nothing uses is refused, and there is no hole for code. `on` without `Cite` does not fill cufet source.

**Checked where cited.** A mistake inside a block is reported at the block's own line once it is cited, and a fill that does not fit at the `Cite`. A block never cited is not checked.

**One name, one block**: a second under the same name is refused. A runnable one cannot be cited. `and free it with` is refused.

**Nothing reaches a backend.** The blocks are placed and removed while the program is checked, so what runs is a program of ordinary declarations.

**Folders.** A folder carries its blocks and `Cite`s: a file may cite a block from its own folder or a folder above. A pulled book carries neither.

## Examples

```cufet
Pull a book on cufet.
    Define cufet number sum-to, given (the number top), as [
        Define total as 0.
        For each step in range 1 to the top, increment total by step.
        Return total.
    ].

    Define cufet vector-shape as [
        Define object vec2 with (the number x, the number y):
            Bind number to length-squared, one's x * one's x + one's y * one's y.
        Done.
    ].
    Cite vector-shape.

    State cast sum-to on (10).
    State cast length-squared on (a new vec2 { the x 3, the y 4 }).
Done.
```
```output
55
25
```

Holes, filled at each `Cite`:

```cufet
Define object counter with (the number place):
    Bind number to step:
        Increment one's place by 1.
        Return one's place.
    Done.
Done.

Pull a book on cufet.
    Define cufet twice-over, given (the term made, the number function next unto counter, the number extra), as [
        Bind number to made unto counter:
            Cast one's next.
            Return cast one's next + extra.
        Done.
    ].
    Cite twice-over on ("two-steps", step, 0).
    Cite twice-over on ("four-steps", two-steps, 100).
Done.

Define tally as a new counter { the place 0 }.
State cast tally's four-steps.
State tally's place.
```
```output
104
4
```

Refused: a block holding a function, cited inside a function.

```cufet-refused
Pull a book on cufet.
    Define cufet helper-block as [
        Bind number to helper, 1.
    ].
    Bind void to place-it:
        Cite helper-block.
    Done.
Done.
```

## See also

[Foreign source (axiom)](foreign-source.md) · [regex](regex.md) · [Pull](pull.md) · [function](function.md)
