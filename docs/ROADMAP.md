# Cufet Roadmap

Where Cufet is going.

| If you want to know | Read |
| --- | --- |
| What Cufet is, and why you might care | [README.md](../README.md) |
| How to use a feature | [REFERENCE.md](REFERENCE.md) |
| What is in the bundled books | [BOOKS.md](BOOKS.md) |
| Exactly what the rules are, and the sharp edges | [GRAMMAR.md](GRAMMAR.md) |
| What changed, and when | [CHANGELOG.md](../CHANGELOG.md) |
| **Why** the language is like this | [DESIGN.md](DESIGN.md) |
| How to build, test and contribute | [CONTRIBUTING.md](../CONTRIBUTING.md) |

Cufet is pre-1.0 and may still change. Versioning is semantic: feature arcs bump the minor version, and 1.0.0 will mark the point at which the language is considered stable — a program that works on 1.0 keeps working on every 1.x (DESIGN, *What 1.0 promises*). 1.0 is ready when nothing still planned would rename, reserve, refuse or change the meaning of something a program can say today; when REFERENCE and GRAMMAR describe what `check` accepts; and when both backends agree on every program either accepts. What stood between was programs `check` passes and the interpreter runs but the compiler refuses. A sweep on 2026-11-29 found none left: every hand-written checker-parity program was built and its output compared with the interpreter's, and the compiler's refusals were probed one by one. Those that remain are reached only by programs `check` refuses first, or by a fault in the compiler itself.

## Cufet in Cufet

The compiler written in Cufet is done: it builds every program in `examples/` and compiles itself to a fixed point (2026-10-26). What is left here is what waited on it.

1. **The C runtime, written in Cufet.** The compiler written in Cufet links `cufet-runtime.c` as it stands. The compiler that would build it exists; what writing the runtime in Cufet still needs is a way for Cufet to say what the runtime does in C — memory, arenas, threads — which today it reaches only through c-language axioms. Programs are held to their output, so the swap changes no test.

2. **Compile-time macros — the `cufet` tag's expander.** Hygienic, expanding to Cufet AST before the checker runs. A macro is what consumes the `cufet` tag of the BLOCKS type, and `Cite` with holes is the substitution half ([DESIGN.md](DESIGN.md#holes-in-cufet-source)). Left: syntax parameters, and generating AST from them, in both front ends and held to the same answers. Macro errors are the worst part of every language that has them, and clear errors are this language's distinguishing feature — that tax is paid deliberately, not early.

## Easier to read than to write

Found while writing and play-testing the tutorial: places where two phrases mean the same thing in English and only one of them is Cufet. Each gets one of two answers before 1.0: the other phrase works too, or its refusal gives the line to write instead.

- **`'s` and `the … of …`.** Both read an object's field: `lunch's size`, `the size of lunch`. A record and a failure take only the second, so `plan's row` and `the failure's message` are refused, and the refusal doesn't give the form that works. A record's field named `first` can't be read by name at all: `the first of r` asks for a position, and the way round that, `r's first`, is for objects only. *Open:* whether `'s` reaches every value with named fields.

- **Comparisons in words.** `is greater than 2`, `is not less than 2` and `is 2 or more` work. `is more than 2`, `is at least 2`, `is at most 2`, `is 2 or greater` and `is greater than or equal to 2` don't, and only the first of those is told what to write. *Open:* which of them to accept.

- **What a hole takes.** `State plan.` prints a record, an object, a map or a failure, and `"{plan}"` is refused. The refusal is about `converted to text`, which nobody wrote, and only a record's says what to put in the hole instead. *Open:* whether a hole takes whatever `State` prints.

- **The two stand-ins.** `but void is 0` needs its `is`, and `but on failure 0` can't have one. Each refuses the other's form without saying so.

- **Refusals about a failure.** "Propagate" and "fallible" are the compiler's words. `the failure` used outside its handler is told to write `Define the failure as <value>.`, which is the wrong advice.

- **Asking a module.** `cast f on 3` works, and `cast hopper's tug on 3` is refused until the 3 has brackets, with a message about a "receiver". *Open:* whether it works.
- **Pulling several modules on one line.** `Pull books on math, and chance.` pulls two books; `Pull hopper, and grace.` and `Pull a rabbit as anna, and a rabbit as ben.` are refused at the comma. *First, the message:* it says "expected '.', but found the mark ','", and should say that only books are pulled several at a time, and to put the second pull inside the first. *The feature waits for a program that needs it:* of 181 pulls in the examples, the tools and Cufet's own source, none puts a module or a rabbit directly inside another. If it is built, it is one rule for everything pulled by name, since a rabbit is a module: every rabbit on the line takes tasks, and their shared `Done.` waits for all the tasks before it frees anything. Nesting alone does not give that, because an outer rabbit cannot be given a task inside an inner one's block.

## Cufet in languages other than English

One Cufet underneath, and a translation as a way of seeing it: a table of whole phrases with gaps in them, and a tool that turns a program into the other language and back. Someone who knows the language writes the table and no compiler. Tried on the 93 different lines of the tutorial's nine main lessons, with rough Spanish and Japanese tables: every line came back as it was, Japanese word order included (2026-12-26). What would make a translation easier to write:

- **A list of the phrases, each with a permanent name.** It is what a translator fills in. A phrase may need a different form in different places: `is 0` is `es 0` after Spanish's *if* and `sea 0` after its *until*.

- **Names in any script.** A letter that has no capital form is refused as if it were a capital, so `数`, `수` and `عدد` can't be names. An accent typed as its own character is refused, and so are the vowel signs Hindi needs. *Open:* what tells a keyword from a name (pillar 3) where there are no capitals.

- **A name that is a keyword in the other language.** Spanish would take `texto`, `número`, `serie` and `segundo` from every program, and an English program's names may be any of its words. *Open:* how a name that collides is written.

- **Phrases that keep what was written.** `Increment hops by 1.` is stored as the `becomes` it stands for, so it can't be turned back. The tool has to keep comments and line breaks as they are.

- **English after the parser.** `true`, `void` and `record(row: 3)` in what a program prints, the names of a book's members, and refusals written as sentences where they are raised. A refusal with a permanent name and its details would let the wording live in a table too.

- **Marks and digits.** `。` and `「」` aren't known. A Spanish decimal comma can't be told from the comma in `(2, 5)`, so numbers would stay as they are. `٣` is accepted as a digit and then refused as larger than a number can hold.

- **Languages written without spaces.** Six of the 93 lines could be read two ways in Japanese with the spaces taken out, and none with them left in.

## Ongoing, no fixed slot

**Proving all of Cufet sound** ([DESIGN.md](DESIGN.md#the-pillars), pillar 7). The region rules are proved in Lean, on a model of the language ([SOUNDNESS.md](SOUNDNESS.md)). The rest is tested: narrowing, the two checkers themselves, and the C the compilers write. *Open:* the route. Proving the compilers covers every program at once, and every change to a compiler means repairing its proof. Having the compiler optionally emit Lean, a proof for each program it builds, leaves the compiler untrusted and can grow a step at a time: memory, then types and narrowing, then that the C does what the program says. Both need a written semantics of Cufet first, and of the C it generates later.

**Auditing the checker's messages.** The parser's refusals are kept to a reader's words by a test that breaks programs and reads what comes back. Nothing does that for the checker's, which need programs that parse and make no sense, so they are read over now and then.

**An axiom's output bypasses the interpreter's writer.** The interpreter calls an axiom in its own process, so one that prints writes to the real stdout and not to the writer the interpreter was given. Under `cufet` both are the same stream; it matters only where the writer captures, which is the blueprint run in `App/Program.cs` and the pipeline tests (`InterpretRaw`).

## Deferred

### Language

- **Expression-level flow-narrowing.** Narrowing works on *variables* today (`If maybe-x is not void: … maybe-x`). Narrowing a value produced by an *expression* — say re-reading `the entry for "alice" in ages` inside an already-checked branch without naming it — is not supported. *Blocker:* the checker would have to track which expression was checked and invalidate on mutation, which is unsound against mutable maps unless done very carefully. "Name your lookups" covers the need meanwhile.

### Types and object

- **Reference-semantics opt-in.** Objects are value-typed, and stay so inside a map or a series. An explicit way to ask for shared semantics has no syntax. *Blocker:* its own design session; it interacts with the region model, which is what currently makes value semantics free.

- **Fallible setters.** A setter can clamp or ignore a value, and cannot refuse one out loud, so an object has no way to protect itself from a bad assignment. *Blocker:* a design session, on what `becomes` asks of the writer when a property's setter can fail.

### Tooling

- **Separate compilation.** Compiling files independently and linking the results, rather than resolving them and compiling together. *Ruled:* it may not refuse a program that builds whole (DESIGN, *What 1.0 promises*). So the three things that are sound only because the whole program compiles at once stay whole-program at LINK time, from what each file records: dispatch proves coverage over every file's versions of a name, an open union's case numbers are given when the files are linked, and a generic is built late, once for each filling any file records.

  **The trigger:** builds getting slow enough to notice. A small program takes about 2 seconds, and the compiler written in Cufet 53 (measured 2026-11-23).

- **The project tree — the rest of it.** The blueprint's drawing of the tree is BUILT in the C# front end (why it is shaped this way: DESIGN.md, *The tree the blueprint draws*). Left: the editor's maintenance — rewrite an entry when a folder moves or is renamed, ask "own namespace, or part of its parent?" when one is created, offer the edit that fixes a reference broken by the choice, every write confirmed. Cross-folder TYPES stay a gap for folders that remain walls — `snake` cannot name a `terminals` type.

### Memory and concurrency

- **Move semantics at channel send.** A send deep-copies across the thread boundary. That is sound, and it is what keeps the two threads' arenas disentangled, but it is not free. A move — transferring ownership and invalidating the sender's binding — would avoid the copy. *Blocker:* the language has no way to express "this binding is spent."

- **Keeping a row that came from outside a rabbit.** In a rabbit, a row of a table made there may not be kept outside it (GRAMMAR, *Region rules reach calls*), because all the checker knows of a row is that it is no deeper than its table. A row that was put in the table from outside is safe to keep, and is refused too. A second bound per name, the deepest thing ever stored into it, would tell the two apart: the mirror of the floor the checker already keeps for O2, moved by the same stores, second names and calls (SOUNDNESS, section 7). *Trigger:* a program that wants it. None in the corpus is refused by the rule (measured 2026-12-10).
- **A record or an object a function makes, holding a text it made or kept in a variable first.** A function storing one into what it is given is refused when cast in a rabbit on something from outside (GRAMMAR, *Region rules reach calls*): the text lives where the function is cast, and a variable is judged by where it was defined. One holding only what the function was given is accepted. Letting these through needs the text copied to where the target's series lives, with its containers shared (`cchan_N_homeshare`, which a store outside a function already uses), and the store summary to follow a variable to the record it was given (`IsOf`, `is-of`). *Trigger:* the user wants it (2026-12-11); none in the corpus is refused by the rule (measured 2026-12-11).

### Books

- **A logic-gates book.** Gates as components you wire together, over a four-valued signal. `examples/circuits/` has the signal, the gates and the settling; there, a wire is a text name, and a mistyped one is just another wire. *Blocker:* what a wire is, if not its name.
