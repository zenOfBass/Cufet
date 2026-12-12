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

## The design mountains

All need a design session before they can be ordered against anything. They are here because they are large, not because they are waiting — the order among them means nothing yet.

1. **A REPL page.** `tools/repl.cufe` keeps state by REPLAY — it re-runs the accumulated lines and shows only what the new run added — and that gets SIMPLER in the browser: `Runtime.Run(source)` already takes a whole program and returns its output, statelessly. Replay repeats side effects, and a page invites longer sessions than a terminal; every line re-runs every earlier one. Accepted natively; write it down rather than rediscover it.

2. **The project tree — the rest of it.** The blueprint's drawing of the tree is BUILT in the C# front end (why it is shaped this way: DESIGN.md, *The tree the blueprint draws*). Left: the editor's maintenance — rewrite an entry when a folder moves or is renamed, ask "own namespace, or part of its parent?" when one is created, offer the edit that fixes a reference broken by the choice, every write confirmed. Cross-folder TYPES stay a gap for folders that remain walls — `snake` cannot name a `terminals` type.

## Ongoing, no fixed slot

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

### Memory and concurrency

- **Move semantics at channel send.** A send deep-copies across the thread boundary. That is sound, and it is what keeps the two threads' arenas disentangled, but it is not free. A move — transferring ownership and invalidating the sender's binding — would avoid the copy. *Blocker:* the language has no way to express "this binding is spent."

- **Keeping a row that came from outside a rabbit.** In a rabbit, a row of a table made there may not be kept outside it (GRAMMAR, *Region rules reach calls*), because all the checker knows of a row is that it is no deeper than its table. A row that was put in the table from outside is safe to keep, and is refused too. A second bound per name, the deepest thing ever stored into it, would tell the two apart: the mirror of the floor the checker already keeps for O2, moved by the same stores, second names and calls (SOUNDNESS, section 7). *Trigger:* a program that wants it. None in the corpus is refused by the rule (measured 2026-12-10).
- **A function storing a record or an object it makes into what it is given.** One cast in a rabbit on something from outside is refused (GRAMMAR, *Region rules reach calls*): what a function makes is taken to live where it is cast, and a record or an object written out counts as made, whatever its fields hold. The model gives one the region of its fields (SOUNDNESS, B13 and section 7, *Records*), so one around a series it was given is safe to keep there. Letting it through needs the function's summary to see through a record or an object written out, as a cast already does (`ReachOf`, `reach-of`), and a text made in it copied into the target's region with its series shared (`cchan_N_homeshare`). *Trigger:* the user wants it (2026-12-11); none in the corpus is refused by the rule (measured 2026-12-11).

### Books

- **A logic-gates book.** Gates as components you wire together, over a four-valued signal. `examples/circuits/` has the signal, the gates and the settling; there, a wire is a text name, and a mistyped one is just another wire. *Blocker:* what a wire is, if not its name.
