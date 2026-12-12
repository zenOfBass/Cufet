# Cufet Design Decisions

Why Cufet is the way it is.

This is the record of decisions that are **settled** — the reasoning behind them, and in several cases the alternative that was tried and rejected. It exists so that a question answered once does not have to be answered again, and so that a future reader (including a future me) can tell a deliberate choice from an accident.

It is not a specification. [GRAMMAR.md](GRAMMAR.md) states the rules precisely and [REFERENCE.md](REFERENCE.md) explains how to use them. It is not a history either — [CHANGELOG.md](../CHANGELOG.md) records what changed and when. This file answers only *why*.

Where a decision has a cost, the cost is stated.

---

## The pillars

Every decision below follows from one of these. A decision that follows from none means either a pillar is missing or the decision is inconsistent.

1. **Teaching and systems, both.** Cufet serves learners (readable surface, warm errors, forgiving defaults) and systems programmers (static types, real memory, no hidden costs, a native backend) at once. When the two pull apart, the tension is named and decided explicitly, never drifted into.
2. **The circle.** What a learner uses on day one is made of the same things they later build: a book is an object, a rabbit is a module. Every facility is checked against *could a user eventually have written this?* A "no" is allowed, but it is a named cost.
3. **Roles readable by eye.** Every uppercase word is a keyword and every lowercase word a name; `{}` is the object world and `()` the data world. A word is reserved only when nothing beside it could tell it from a name, since a reserved word is taken from every program.
4. **One language, two backends.** The interpreter and the compiler run one language: what a program prints is what it means. What the two can't agree on is refused, not left to differ.
5. **Lifetime is the only asymmetry.** A module may own a lifetime and a book may not. Regions are depth arithmetic, and a refusal goes where the hazard is, not where it might be.
6. **Foreign code is an inert value behind one marker.** C enters as a value, an `address`, inside the rabbit block, and is never modelled.

## Books, modules and lifetime

- **A module may own a lifetime; a book may not.** Every other line between them, such as statelessness or instantiation, proved true of both when measured, so lifetime is the one asymmetry. A person must be able to write a module that owns a lifetime, not only pull the one the compiler provides.
- **`and region` makes a rabbit the first instance of the rule, not an exception.** `Define object workspace with () and region.` opens an arena on `Pull`, can bury, and keeps the outward-only invariant. `Prelude/rabbit.cufe` says `and region` too, so a rabbit's regionhood is a line of Cufet, not a branch in the compiler. It cost one depth increment, because every rule that keeps a rabbit sound is depth arithmetic.
- **`bury` and `unbury` are the floor.** The compiler provides them, as it does `If`: any region gets them, but no one writes them.
- **A type gets no suspension verb.** A body containing `bury` already says its function is a generator. A verb meaning "calling this suspends my caller" would need a second marker, and each of the three spellings tried borrowed a precedent's surface without its slot.

---

## Surface syntax

How the language reads on the page.

- **Arithmetic uses symbols; logic uses words.** That is how literate people write each; `and`, `or`, `not` and `xor` have no symbol form.

- **Comparison has both forms, accepted everywhere.** `x = y` and `x is y` are one operation. One held as a value reads as math, and one in a condition reads as a sentence; REFERENCE teaches that as style, and the checker doesn't enforce it.

- **Names start lowercase; only keywords start uppercase** (pillar 3). Keywords are case-insensitive, but an uppercase-initial word that isn't one is refused, so every uppercase word on the page is provably a keyword. Proper nouns live in text: `alice` holds `"Alice"`.

- **`{}` is the object world; `()` the data world.** Objects and interfaces use braces; records, series and arguments use parentheses.

- **`one` is the self-reference in a method.** The third person reads as English. Prose about the language puts it in code font, since "one" is also a pronoun.

- **Possessive is always `'s`**, even after an *s* (`series's`): one rule, no exception.

- **`Increment` and `Decrement` name the target once.** 35% of the `becomes` statements in `examples/` were `X becomes X + …`, and naming the target twice is where a typo hides. The target must be a name or a possessive chain, since the rewrite evaluates it twice. Not "increase": a keyword can never be a name, and "increase" is an everyday noun.

- **A comma takes one thing inline; a colon opens a block.** One rule for every body. A body whose header declares its type (`Bind number to …`) may drop `Return`; a task's header declares nothing, so a task keeps it. `Try` and a function with no name keep the block: a handler is the part least worth compressing, and a function with no name sits in argument lists, where a comma already separates.

- **`Judge` covers every value, by proof or by `Otherwise`.** No set of values can be proved to exhaust a type, so a value judgement always needs `Otherwise`. Type arms and value arms don't mix: a value arm narrows nothing, and the two would have to say which wins when both match. A dead arm warns rather than refuses.

- **A word is reserved only when nothing beside it can tell it from a name** (pillar 3). A word stays a name where its phrase has a mandatory neighbour (`a channel OF`), a slot no value fills (`and region`), or a type that decides (`the length of` text). `catalogue`, `the arguments`, `position` and `alphabetic` have none of these, so they stay reserved: deciding by what's in scope would make a line's meaning depend on the lines above it.

- **A line break in text is `\n`, and a character is a code point** (pillar 4). Otherwise a program's meaning would depend on how the tree was checked out, or on the backend (UTF-16 interpreted, UTF-8 compiled). Graphemes would need Unicode tables the emitted C doesn't carry. `<<…>>` turns off escapes and holes together, since `"` and `{` are the two characters a quoted literal can't hold plainly.

- **`bits` is a pattern, not a quantity.** `0o755` is three permission triples, so nothing converts implicitly either way, and the gates never work on `number`: `not 0xFF` is `0x00`, and C's `a & b == c` bug is a type error. A result takes the left operand's base and width, since in bit code the left side is the accumulator. A result with no representation raises rather than failing, as dividing by zero does, so a mask needs no unwrap. The ceiling is 64 bits, which holds every flag set, file mode and address; anything wider belongs behind a foreign boundary.

---

## Absence, and the type system

What it means for a value not to be there, and how types relate.

- **No null; absence is `void`.** Every value is initialized. `void` is one holdable empty value, used both for "gives back nothing" and "found nothing", and `voidable T` is a T or void. One word for absence keeps the vocabulary small and makes a misused void an ordinary type error.

- **Narrowing is on a variable, not an expression.** A lookup worth checking is worth naming, so the checker narrows the named variable rather than tracking expressions and whatever might change them, which is unsound against a mutable map unless done very carefully.

- **Records are structural; objects are nominal.** A record is data, the same type as any record of its shape; an object is a thing, the same type only as an object of its name.

- **Records and objects copy; series and maps share.** A record or an object is a bounded thing and a series or a map an unbounded collection, and people expect the two to behave differently. Every place a value is stored follows this one rule: `Define`, `becomes`, an argument, an item, an entry, a field, a capture, a loop's variable and a `Judge`'s `it`. A place that broke it would be the one to remember.

- **Objects are flat: no inheritance, no subtyping, no variance.** Inheritance's cost is hidden coupling and a rigid hierarchy; its benefit, polymorphism, comes from interfaces, and reuse from composition and embedding. Embedding promotes members without making a subtype, and conforming to an interface is a flat check, so a function's signature always matches exactly.

- **`as` for embedding, `is` for an interface.** `and as a person` says a customer works as a person, which is honest for composition; `is greetable` claims a kind, which is honest for an interface.

- **Signatures match exactly, and blanks have no variance** (pillar 1). Without a type hierarchy exact matching is enough, and it is the case variance would widen from if subtyping ever came. A blank is filled by one structural match per argument and means one type everywhere in a call: variance is the part of generics nobody can explain to a learner.

- **No enums: a closed union is one.** What is worth having is the proof that every case is handled, and `Judge` over a closed union gives it: a missing case is an error that names it. A second closed-set mechanism would split exhaustiveness into two stories. A case that carries nothing is written `Define object red.`, so the ceremony that would have made someone ask for enums is gone. No ordinal or ordering either; a method gives one to whoever wants it.

- **An interface is a parameter type and nothing else, which is what makes it free.** Each call's argument is a concrete conformer, so each gets its own copy of the function: no vtables, no tags, no dispatch at run time. To hold mixed conformers, a closed union names the types and `Judge` narrows back.

- **Versions of one name are told apart by argument types, and by conditions only where overlap is decidable.** Every version gives back one type, since a caller must know what it gets. Two versions that could both apply are refused, never ranked: a refused program is a message, and an accepted ambiguous one is a silent wrong answer. Overlap between arbitrary conditions is undecidable; for equality, inequality and type tests against literals it is a comparison, so that is the fragment allowed, and a fallback is required rather than inferred.

- **A body does not see top-level data.** A function that read a global would depend on the order the program runs in; a parameter makes the dependency visible. A `permanently` value is exempt because it cannot change, contents included: what moves out of it is a copy, and a method that would change it is refused. Nested functions are the tool for helpers that share changing data.

- **A pulled file may declare, not act.** Pulling runs the file, so anything it did would happen inside your pull, before your first line; a file is a program or a library. `Define` stays allowed because constants are how a library is written. A `Define` whose value acts still runs, and closing that would need an effect system.

---

## Objects: lifetime and accessors

What an object owns, and what a property may do.

- **An unmaker is the infallible backstop; cleanup that can fail is a method.** `unmake` swallows every outcome, so flushing a writer or committing a transaction is a fallible `close`, `flush` or `commit`, handled by the caller before the object's block ends.

- **An unmaker closes what the object opened, not what it borrowed.** A resource handed in belongs to the caller; closing it would close it twice.

- **An unmaker fires per binding, at the end of a block, last made first.** So it does not fire for a binding in a function's own frame or at the top level, and it may fire more than once for one object. Objects are values with no identity, so an unmaker is a hook on a binding and N copies mean N unmakings; sparing "the returned binding" would need the identity the language declines. Firing at a frame's end would unmake a local while it is being returned. A repeat is observable but safe, because unmaking is not freeing: the arena owns the memory. Changing this means taking on escape analysis, a way to say "this binding is spent", not writing a narrow rule.

- **A field may have a default; a parameter may not.** Every field is still set on every object, so an object has no unset state; a default only changes who wrote the value down. It is an expression filled in at each construction site, so `with default a series of number` gives every object its own. A parameter's count is read by overload dispatch, so an optional tail would change what "the same signature" means, and that wants deciding before the spelling is copied across.

- **Setters cannot fail.** A setter may clamp, convert, normalize or ignore a value, but refusing one belongs to the caller, before the assignment, so `becomes` is infallible everywhere.

- **Four-valued logic is not core.** A wire's unknown and floating states are the state of a wire, so they belong to the logic-gates book; in core they would be a rival spelling of "not exactly true".

---

## The standard library, and what earns a place in the grammar

Which capabilities are spelled into the language and which are pulled from a book.

- **Common things are grammar, rare things are books, and there are no namespaces.** What nearly every program uses (text, numbers, collections, control flow) needs no import and no prefix; anything rarer is pulled as a book. A namespace would be a fourth organizer beside functions, objects and scope, adding prefixes without adding anything those three lack, and it is a compiler fiction nobody could write (pillar 2). A book is a value that conforms to `module`, as a car is a vehicle; what separates a book from a module is lifetime (*Books, modules and lifetime*).

- **Text sorts by code point, and `<` on text is refused.** Code-point order is the same on every machine by construction. A locale-aware order would vary by machine, and every machine the suite runs on is en-US, so a difference would ship unseen (pillar 4). `"apple" is less than "Banana"` is false by code point and true in every dictionary a learner has met, so offering `<` would teach the wrong rule silently (pillar 1); ordering lives in `sorted`, where it is the stated point.

- **An `Otherwise` arm must do something: there is no no-op statement.** Coverage means the remaining cases were thought about, and a no-op is the `catch {}` of case dispatch.

- **Passing a failure on is written at each call.** Implicit propagation would undo the rule that a failure is never dropped or handed on silently, which is what makes an unhandled one a static error. The cost is real only where nearly every function can fail: about one line in 15 of the front end written in Cufet, against 8 calls in all of `examples/`.

- **No `is any of`; if one ever comes, it is a comparison, not a value.** `If x is 1 or x is 2` says it today. A junction held as a value threads in an undefined order, which two backends could not agree on (pillar 4).

- **Text is opaque, and casing is invariant.** Nothing indexes a character out of a text; a sequence you can index is a `chase`, from `collections`. `in uppercase` leaves `ß` as `ß`, since casing by locale would vary by machine (*Two backends, one language*).

- **No `sum`.** Addition is `+`, and a `sum` would be a second way to say it.

- **`chance` is apart from `math`: effectful against pure.** `math` gives the same outputs for the same inputs and `chance` holds state, and keeping them apart keeps that line visible for testing and for threads. `chance` has no members: its forms are grammar, and pulling it licenses them. It still has a Cufet layer, so no book sits outside the rule that a module is an object.

- **There is no iterator: a stash is one.** It gives values one at a time and goes wherever a value goes, so a separate steppable thing would be a second way to say it, and `For each` over a stash is one more source for the loop. `For each` over an object of your own stays refused: a real structure has several orders (a tree at least three), so the walk is named, and a named walk is a stash. The name is Turing's: he buried silver near Bletchley, kept the enciphered directions, and never found it again. The note travelled and the silver stayed, which is why a stash carried out of its region is refused.

- **Every scoped thing is pulled the same way.** Books, rabbits, modules and regions alike: `Pull <thing>.` opens a block, `Done.` closes it, and what was pulled is in scope only inside.

- **How a pull is spelled says what kind of thing it is.** `a book on math` is something you consult; `Pull greeting-kit` is something you hold one of. No module's name can be reserved in advance, so `book` and every module name stay ordinary names. A module that declares no interface hands out everything, since a module is an object; an interface declares what is offered. A name made with `as` belongs to the block that makes it.

- **Matrix arithmetic is operators.** `m + n` is the one way to add matrices. Book functions built first would have had to be retired once overloading arrived, so overloading came first. `*` is the matrix product; an elementwise product would be a named function.

### The pattern engine is an automaton, written in Cufet

One engine per backend, .NET's and POSIX's, would be two dialects that disagree about greediness, classes and empty matches on inputs nobody tested; one engine spliced in before either backend sees the program has nothing to diverge from (pillar 4). A backtracking engine can hang on an innocent pattern, and its usual defence, a timeout, is nondeterministic; written in Cufet, its worst case is not slow but never finishing. So backreferences, lookahead and lookbehind are out for good, since they need backtracking. Captures are only not yet: an automaton can carry them.

A book on a language does not choose its contents. `[a-z]` and `{2,5}` mean what they mean in every regex: what Cufet invents waits for a need, but what a book covers follows the language it names.

### Named loops stay out, and patterns are why

`Stop.` and `Skip.` act on the innermost loop, and no label points them further out. Across 48 examples and 3 tools (2026-09-13) no use wanted an outer loop: the deepest nesting leaves with `return`, and moving a nested search into a function of its own usually reads better than a label would. Two programs written to find a witness failed for different reasons. One's loops accumulate, so there is nothing to leave early; the other, a CSV validator, never nested at all, because the character scanning that would have nested is what a pattern does. A pattern removes the nested scan a continue-outer needs.

What could still carry a label is readability: in a triple-nested loop, a reader has to count which loop `Stop.` means.

---

## The build description, and what a project is

- **A blueprint produces a plan; it performs nothing.** Running it compiles nothing: it gives back a value, and `cufet build` walks it. So a whole graph can be refused before anything touches disk, and a tool can list a project's targets without building.

- **The graph is never written down.** A step declares `needs` and `makes`, and a step that needs what another makes runs after it. Inputs have to be declared anyway for staleness, so declaring edges too would state one fact twice, with nothing to catch the two disagreeing.

- **A step is a record, and `step` names its shape.** Record typing is structural, so a book hands out the shape with no native machinery, and `a record with (the name …, …)` builds one.

- **`Pull a book on blueprints.` is a gate, not a library.** It lets a file say it is a blueprint, so `cufet build` refuses one that doesn't, rather than treating a function's name as magic.

- **A book, not core.** A build vocabulary in the language would spend permanent surface; a build script is an ordinary program using an ordinary library. A blueprint computes its own paths, and never declares a library, since libraries are pulled by the programs that are built.

- **Two shortcuts were declined.** Inferring `makes` from `runs` would teach the build book one program's behaviour and go silently wrong if that changed, and `needs` cannot be inferred that way at all. A step constructor in the book would be the first item of the vocabulary declined above; a helper written in the blueprint itself does the job.

- **A project is a directory holding `blueprint.cufe`, and only its location is read.** Every tool that resolves a pull needs the project root, and none should run a build description to import a book: finding a file is a walk up the tree, running one is arbitrary code.

### Staleness is by content

- **A content hash, never timestamps.** A timestamp answers "was this touched", a build wants "is this different", and git does not keep modification times, so a timestamp's answer depends on how the tree arrived. The usual fast path, hashing only when the size or time changed, brings the timestamp's error back, so it is not to be added. The hash is FNV-1a, written out on both backends rather than taken from a platform.

- **A build that rebuilds too often looks exactly like one that works**, so each way of going stale is tested on its own.

### A blueprint can maintain itself

`the contents of the directory` is sorted the same on both backends, so a blueprint can make a step per file, and `cufet pulls <file>` reports what a file brings in, from what the loader resolved. The build file is a program, so the convention is a loop and the exception an `If`, with no config format. `pulls` is a command rather than a book member or an axiom, because answering it means parsing Cufet, which the C runtime cannot do.

### Where a book comes from, and what a pin is

- **One book per name in a program, wherever it came from.** A book's name is its namespace, so two versions of one book cannot coexist, and Cufet needs version selection, never isolation. `books/` is per project and flat: one file per name.

- **Pins are exact, so there is no resolver.** Two pins of one book at different commits are refused, naming both.

- **Dependencies are derived, not declared.** `Pull a book on canvas.` is the declaration, and a pin carries only what cannot be derived: where the book came from.

- **A book is a project when you develop it and a file when you consume it.** Only the `.cufe` lands in `books/`, since a blueprint there would make it a project root.

- **A source is a git repository and a commit.** A checksum of the content cannot survive git rewriting line endings on a clone; a commit names the commit rather than the working tree, and stays true whoever fetched it. The cost is `git` on the PATH, its errors in git's words, and line-ending settings that can make a fetched book's bytes differ, which rebuilds when nothing changed.

- **The installer runs a fetched blueprint; the loader never does.** "Only its location is read" binds what imports, not a build-time tool, so a blueprint may compute its pins. Because it may, what was pinned is kept in `.cufet-pins`, the tool's own file, never written back into the blueprint.

### A directory is a namespace

- **Inside a project, each directory is a namespace named after itself.** Its files contribute their top-level declarations, another directory's are reached by qualifying them (`terminals's read-key`), and nothing is pulled. A name repeated at the top level of one directory is refused.

- **`Pull` remains for a region's lifetime and for a book in `books/`**, the two boundaries a qualification cannot cross.

- **The file list cannot live in the blueprint.** The editor, `check` and `run` resolve names without running anything, and reading a plan means running it.

- **What a directory offers is its declarations.** A type or a `permanently` value is a name of the directory; a plain `Define` is a program's working variable and is not. Only the file you run runs: a neighbour contributes declarations, since two programs sharing a directory is ordinary. The blueprint is in no namespace, and a directory does not qualify itself.

- **A qualified name is rewritten before the hoist** into one name no one can write (`read-key in terminals`), so the checker and both backends meet an ordinary declaration and none learns that directories exist. The rewrite runs before any scope exists, so a declaration taking a directory's name is refused; a parameter or a loop variable of that name is not.

### The tree the blueprint draws

- **A folder is two things, how files are organised and a namespace wall, and at size they pull apart.** So the blueprint may draw the tree, folders only, and the drawing says which each folder is: at the left edge, its own namespace; indented under another, part of it.

- **The drawing is data, read and never run.** `tree`'s body is one `Return` of written-out text, parsed as a drawing, so resolving a name still runs nothing. Once there is a tree it names every source folder, since a partial one would be read as the whole.

- **The programmer keeps it right.** An editor may maintain it on a move or a rename, but not infer it: fold or wall is intent.

### A folded folder keeps its own names

One name means one thing wherever it can be reached, and names running short are cured by putting fewer in reach. A file sees its own folder and each folder above it by plain name; a sibling, or a folder beneath, is reached by qualifying it. A folder and one above it may not share a name, since the nearer would win silently. A local may take a sibling's function name, since that name is not in reach.

---

## Tooling

What the toolchain is, and what it declines to become.

- **`cufet page` writes a book's page, and is small because the language did the work.** A signature is English, so a page copies the declaration out; a book is an object, so its members are a list the checker already holds. It prints to stdout and decides nothing about where a page lives, as `check`, `tokens` and `pulls` report and let you redirect.

- **The bundled books keep `BOOKS.md`.** It holds an inventory and book-level behaviour, while the `///` comments carry each member's meaning, so there was nothing to generate away. `BookDocumentationTests` keeps the inventory true in both directions.

- **A book whose surface is syntax or a native member has no page**, and says why: there's no declaration to read. Parameters can't be documented one by one, because the language has no syntax for it.

- **The REPL shells out to `cufet`.** An evaluator written in Cufet would be a third implementation of the language, and would say less about a bad line than the checker already does.

- **No language server.** The front end reports at most one error, so a resident, incremental analysis has nothing to pay for itself across. The editor already has both halves a server would give: `cufet check --json` provides the front end's own diagnostics, and `cufet tokens --json` the kind of every name, which a grammar can't tell. Go-to-definition, completion or rename would need a resident index; nothing else here does, and nobody has asked for them.

---

## What 1.0 promises

**A program that checks and runs on 1.0 checks, runs and prints the same thing on every 1.x.** New things may arrive; nothing that works stops working, and breaking that takes 2.0. So 1.0 is ready when nothing still planned would rename, reserve, refuse or change the meaning of something a program can say today; when REFERENCE and GRAMMAR describe what `check` accepts; and when both backends agree on every program either accepts.

- **The wording of a message is not part of it.** A refusal stays a refusal, but what it says may get better.
- **For a concurrent program it covers results, not scheduling.** What the language makes certain is promised — a refusal, the join at `Done.`, a channel's order, an awaited result, and output that does not depend on which task ran first. Which task ran first, and which worker took which item, is not: compiled, tasks are threads, and the interpreter runs them one at a time.
- **How a program is built is not part of it, and cannot take anything away.** Separate compilation, if it comes, only makes builds faster: a program that builds whole builds the same way, with the same output and the same refusals. Three things are sound today because the compiler sees the whole program: dispatch proves coverage by seeing every version of a name, an open union numbers its cases knowing all of them, and a generic is built once for each filling the program contains. Each stays whole-program at link time, from what every file records of itself. That is the build's work, and no program is refused for it.

## Memory and concurrency

The two arcs where soundness was the whole problem.

- **A value may move to a longer-lived region, never to a shorter one** (pillar 5). This outward-only rule is the whole safety story. Depth is an integer per name, joined by `max`, not a lifetime parameter: that's why it can be inferred, and why `f(x) = x` needs no annotation. When the checker can't tell, it takes the deeper answer, since over-strictness costs a safe program and under-strictness costs freed memory. What is proved and what is only tested is in `docs/SOUNDNESS.md`.

- **Tasks pass messages; they don't share memory.** Shared mutable state would break the region rule, since arenas are per thread and an alias across tasks is a use after free once compiled. Values are deep-copied at a channel and at a task's capture.

- **Concurrency is structured: a task can't outlive the rabbit that started it.** Tasks join at the rabbit's `Done.`, through exceptions too. So a task is a scope with a name, and the depth rules already keep its values in; nothing new had to be proved.

- **A task may not change what it captured.** The interpreter hands a task its enclosing variables live, so a silent copy would disagree with it. Sharing is unsound, since a series grown in a task would grow into the task's arena. And the pattern is a data race. So it's refused, with the message pointing at channels.

- **Interpreted, tasks take turns; compiled, they're threads** (pillar 4). Only what the language makes certain is part of a program's meaning, so tests of concurrent programs assert results, not interleavings.

- **A map's key compares by value, never by identity.** A key compared by identity would stop matching once a copy crossed to another task.

- **A task's fault reaches its rabbit.** One nobody claimed surfaces at the rabbit's `Done.`, several in the order the tasks were started, since completion order would differ between backends. Reading a result claims its failure, so the join doesn't report it again.

- **An exception doesn't become a failure by crossing to another task.** `1 / n` forces no proof that `n` isn't zero anywhere else, and shouldn't change category one thread over. The awaiter is told, since the fault is raised at the await and a `Try` there catches it, but it isn't compelled. A `return a failure` still rides in the type.

- **A rabbit with a channel is an actor.** It has an identity (`Pull a rabbit as hopper`), a mailbox (a channel), several kinds of message (a channel of a union), proof that each kind is handled (`Judge`), and a way to be stopped (`Close`). Other languages need a select because a channel there carries one type; Cufet puts the alternation in the type. A message-send shorthand was declined: an explicit channel gives an inbox and an outbox, each typed and closed on its own. See `examples/concurrency/actor-mailbox.cufe`.

- **No repeating task form.** A `While` with a `Try` inside an ordinary task does more: it survives a faulting job, keeps a tally and counts what it dropped. The repeating form's one distinctive behaviour was swallowing a fault silently, and "let it crash" doesn't apply where each turn has no state to lose. It was built once and removed; don't rebuild it without answering this.

### Composition modes for rabbits

Occam's SEQ, PAR and ALT are `sequential`, `parallel` and `automatic`.

- **An automatic rabbit's tasks are marked where they're written.** `Have dispatcher start a task for an order in orders:` names the channel in the header, hiding no branch.

- **Whatever was sent first wins**, across channels, by one counter for every send and close, never at random. The task written first was the other candidate. It loses when many orders queued before a cancel would all be served before the cancel.

- **A closed, empty channel runs its task with void**, as `the delivery from` does, so the program learns the channel finished. Changing this later would break programs silently, so anything more, such as a test for a closed channel, is added beside it.

- **No timeout**, since no program needs one yet.

- **The chosen task runs on the rabbit's own thread, at its `Done.`** Nothing runs beside it, so the capture rule's reason is absent, and the task may change the names around it, as Occam's ALT and Go's `select` allow. A `return` in it is refused, since it would leave whatever the rabbit sits in, and so is a name from a block that has already ended.

- **`parallel` is a label for what a rabbit always did; `sequential` starts each task when the one before has ended.**

---

## Foreign interoperability

How code that is not Cufet is reached: C libraries, and source written in other languages. What is still to come is in [ROADMAP.md](ROADMAP.md).

### A book does not add phrases to the grammar

A phrase a book declared, live inside a pull of it, could make a statement that is valid today read differently inside the pull, which breaks the promise that a program that works keeps working. A language of its own lives inside brackets, as `regex` does, where nothing outside them changes.

### Pointers live in a rabbit block, as an `address`

- **The rabbit block is the unsafe marker** (pillar 6). It already means memory work scoped to a region, and the arena that knows when a region dies is the thing that knows when a pointer dies. So pointers exist only inside one, and leaving the block ends them, with no new keyword.

- **The type is `address`**, plain English for what it is; `pointer` is C's word. A type name need not be reserved, so `address` stays free as a field name.

- **Cufet never creates an address.** One only comes back from C and goes back into C, and there is no address-of operator.

- **There is one kind, opaque and inert.** `char*` and `FILE*` are the same type; what differs is what the writer does with it. Reading through one is an explicit act that copies into the arena, and `the text at <address>` is the only read there is: a struct's field or a scalar comes back as an axiom's ordinary return. So reading foreign memory is visible in a diff.

- **Every address from C is a `voidable address`.** NULL is C's universal failure, so every way C fails lands in the absence the language already has, and the checker will not let it be skipped.

- **A stale handle can still be handed back to C.** Refusing that would mean never letting the pointer exist, which costs `fopen`; this is where the guardrails stop.

### Freeing is the unmaker registry

A declaration names the function that releases what it returns (`and free it with fclose`), once, because `getenv` and `strdup` have the same C signature and opposite obligations, and nothing could infer which is which. The release runs on every way out of the block, as an unmaker does. A declaration that names none frees nothing: a leak is recoverable and shows in a leak checker, where a double free is corruption that surfaces somewhere else.

### The boundary conversions, and the shim

- **One number type survives the boundary; C types live only in the declaration.** An unsigned width is `bits`. A signed integer is `number`, which holds every 64-bit integer exactly, so converting is a range check that refuses loudly. `char*` is text, copied, and `bool` is `fact`. `double` is the only lossy conversion, from base 2 into base 10.

- **The shim owns the conversion rules, written once in C for both backends** (pillar 4). Two conversions of a `double` written separately would differ in the last place. The compiler knows each signature and calls directly; only the interpreter dispatches, through a few fixed imports.

- **Headers and link flags are one feature.** Headers alone would declare a library and then fail at "undefined reference", for exactly the case that motivates them.

- **Calling C ships only when both backends run it.** It is where being wrong means corrupted memory rather than a wrong number, so it is the last place to give up a second opinion. The playground's interpreter runs in wasm and cannot call C at all, so "cannot run here" is a required outcome.

### A pipeline of programs streams, through Cufet

`run A | run B` runs every stage at once, as a shell does: one backend buffering and the other streaming would differ in whether a program ends, not just in the order of its output. Each backend hands every stage's output on itself, so a stage cut off by the end of the pipe (`yes | head -1`) is stopped and its status left out the same way everywhere, where the platform alone would say SIGPIPE on Linux and something else on Windows. Stages start last to first, so a stage that cannot start is found before any earlier one has read input or acted. A pipe decided as the program runs is `run` given a series of series of text: the type says it is a pipe, so it needs no new word.

### Cufet never models a C struct

There is no C-compatible record, no layout, and no address-of. A struct is C's idea, so struct work happens in an axiom, where structs are cheap and correct, and what crosses back is a plain value. A struct that must persist is an opaque `address`, made by one axiom and freed by another. Declaring C structs in Cufet and computing their layout from alignment rules works for the plain cases and silently gets bitfields, packed structs and unions wrong.

### The shim is the compiled axioms

It is the program's axioms, compiled: pasted into the compiled program's C, and compiled and loaded by the interpreter. So calling C interpreted needs a C toolchain the first time a given set of axioms is seen, cached by content after that, and not at all for a book shipped precompiled.

### `c-language` is the tag; a bundled collection is optional

You pull `c-language` to write C axioms at all. A book of ready-made C bindings is just a module that contains axioms. If one ships, it is one book, split neither by domain nor by platform, since a program calling `tcgetattr` is POSIX-only whatever its book is called. There is no warning for a call that only one platform has: a missing function fails loudly, and the guardrails are where failures hide.

### A bounded set of signatures, not libffi, for now

The shim calls through a generated switch over the signature shapes it supports; with scalars and pointers only, every argument passes the same way. libffi becomes right the moment struct by value, varargs beyond a fixed shape, or callbacks from C into Cufet arrive. A callback is needed when the library owns the loop, and nothing wanted so far does; in the interpreter it would also need a way back in, so it would cost the two backends unequally. The trigger is the first wanted library that owns the loop.

### An axiom: foreign source as a value

The type is an **axiom**, written in square brackets, tagged by the language book it belongs to:

```
Pull a book on the c-language.
    Define a c-language axiom get-pid as [getpid()].
    Bind number to process-id, get-pid.
Done.
```

**Why `axiom`.** It names the *contract*, not the appearance. An axiom is taken as given without proof — which is exactly what this is: Cufet cannot check a C listing, cannot prove anything about it, and accepts it on trust. `listing`, `source` and `block` describe how it looks; only this one describes what the language is agreeing to. It also fits how Cufet names things — `rabbit`, `bury`, `stash`, `book` are all evocative rather than literal.

Measured before choosing: `source` appears 48 times in `examples/` and the prelude and `block` 12, against 0 for `axiom`. `block` also collides with the language's own word for a `… Done.` structure, and `expression` is a core term used 72 times in GRAMMAR and REFERENCE. `code` is a mass noun — *a code* is a cipher, which is the sense `huffmancoding.cufe` already uses it in.

**Square brackets**, which appear nowhere else in the language. They earn the last free delimiter because this is the one construct whose content is not Cufet at all: anything reusing existing punctuation would need disambiguating by context, which is what you least want around foreign text.

**The tag cannot be dropped.** `Define a c-language axiom x as […]` may shorten to `Define c-language x as […]` — the brackets say "axiom" — but not to `Define x as […]`. The brackets say *this is verbatim foreign text*; they cannot say *which* language, and the tag names the consumer. Making it inferable from what happens to be pulled would make a line's meaning depend on scope above it, and break the moment both `c-language` and `sql` are pulled.

### Naming a language book

By ear — the language's common name, qualified only where the bare name needs it:

```
Pull a book on the c-language.      ← `c` alone is a single letter
Pull a book on sql.                 ← `sql-language` says language twice
Pull a book on regex.
```

The constraint that survives in every case: `c` on its own is a single letter, which the style rule refuses, so C is qualified regardless of what the rest do.

A mechanical `<name>-language` rule was the alternative and was not taken. It buys consistency — you always know how to spell it, and the suffix says *this is a foreign language book* at a glance — at the cost of reading redundantly wherever the name already ends in "language", which SQL and HTML both do. The judgment is per language now, so someone adding a binding decides rather than looks up.

### Splicing: values stay values, and the marker is `the`

Parameters are declared the way every Cufet function declares them, and referred to inside the axiom by **the article**:

```
Define c-language open-file, given (the text file-path, the number flags),
    as [open(the file-path, the flags)].

Define the number handle as cast open-file on (config-path, read-only).
```

**`the file-path` is never valid C or SQL.** That is what makes a symbol-free marker unambiguous — it is English sitting in code that is not English, so nothing has to be escaped or disambiguated. It also reads as the line above it: `the text file-path` in the declaration, `the file-path` in the body. `path` itself is RESERVED (`the path <p> exists`), so it cannot be a parameter name.

Rejected markers, with the reason each failed: `?` says nothing about which argument goes where; bare `x, y, z` collide with the foreign language's own identifiers and break the no-single-letter rule; `#path` collides with the C preprocessor, which a C axiom will very often open with; `{path}` is taken twice in Cufet (interpolation, object construction) and is C's commonest punctuation — `{x}` is also a valid scalar initialiser. `@path` was the best symbol and remains the fallback.

**The precedent is `run`.** `Run "grep" with arguments ("-v", "3")` passes a *list of values*, never a concatenated command string — which is why there is no shell injection there. An axiom does the same: the text is fixed at definition and only values vary at use, so an axiom cannot be assembled from strings. The C side receives a marshalled `int`; the SQL side receives a bound parameter. Neither receives text.

The parameter list also supplies what marshalling needs — the C types of the arguments — which otherwise had nowhere to come from once binding declarations were dropped.

**Known edge:** `the file-path` inside a string literal in the foreign text would be substituted — `[printf("the file-path is %s", the file-path)]` has one hole and one piece of prose. Every candidate marker shares this, so it did not separate them, but it is real.

### Splicing cannot reach `regex`, and the reason is the marker's own reason

A pattern takes no parameters — `Define regex p, given (…)` is refused, with a test. That is not a temporary limitation awaiting a slice; it follows from why `the` works everywhere else.

**The marker is unambiguous because the embedded language has a syntax that can be VIOLATED.** `the file-path` is not valid C, not valid SQL, not valid Cufet — it is English sitting in code that is not English, which is exactly what makes it impossible to mistake for the host text.

**Regex has no invalid syntax to borrow.** `the needle` is a perfectly good pattern: it matches the literal characters `the needle`. Every character sequence is a valid regex, so there is no marker — not `the`, not `@`, not any candidate weighed above — that a pattern could not also have meant literally. The property every rejected marker failed on is the property regex denies to all of them at once.

Nor does the embedded language supply one. **No regex flavour interpolates.** Perl's `/$foo/` and Ruby's `/#{foo}/` are the HOST language's interpolation applied before the engine ever sees a string; Python, Java and JS build a string and hand it over. That every one of those ecosystems also ships an escaping function — `re.escape`, `Regexp.quote`, `Pattern.quote` — is the evidence that splicing into a pattern is a known hazard rather than a feature regex offers.

So the honest consequence is the one the book already states: **a pattern is fixed where it is written.** A program cannot take a pattern on its command line, and `examples/systems/search.cufe` can never become grep. That is the guarantee working, not a gap in it — and the reason a bad pattern is refused at its declaration rather than failing on the line that uses it.

### What an axiom gives back is on its DECLARATION

```
Define c-language number add, given (the number left, the number right), as [the left + the right].
Define the c-language number axiom add, ...                    ← the same thing, spelled out
```

**The order is `c-language number axiom`, not `number c-language axiom`**, because the tag qualifies the *axiom*: this is a C-language axiom that yields a number, not a number that came from C. Both middle words drop, and every rung of the ladder still reads — `the c-language number axiom add`, `c-language number add`, `c-language axiom add`, `c-language add`.

**The alternative** took the result type from the line *using* the axiom (`Define the number fd as cast open-file on (…)`), on the reasoning that a declared type is already what a value must fit into. It works, and the cost was much larger in practice than on paper: the call had to be the **entire right-hand side of a typed binding**, so it could not appear in a condition, in an interpolation, inside arithmetic, or as an argument. Every result went through a named intermediate first — measured at one line becoming two at three of four call sites in the first real program written against it. The cost fell on *uses*, and uses are what multiply.

**And it could not be inferred from the C**, which is the tempting third answer. The C type is knowable — `_Generic` already reads it, which is why no C type is ever written down — but three things stop it deciding the *Cufet* type:

- **It is needed too early.** The checker must know the type to check `s + 1`; that happens in the front end with no toolchain in sight. Inferring would put a C compiler behind `cufet check`, which today needs none and runs where none can exist — the playground is wasm.
- **It would vary by platform.** `size_t` and `time_t` are not the same width everywhere, so the same program would have different Cufet types on different machines. That is a divergence in the language, not in a backend.
- **The C type does not determine the meaning.** `isatty` gives an `int` that is really a fact; `fopen` gives a pointer that is really a handle; `getchar` gives an `int` that is a character *or* an end. C says how many bits arrive, never what they are. Inferring would be Cufet claiming to know something it cannot, which is exactly what "taken as given without proof" refuses.

So the one party who knows says so, once, where the source is written.

**An axiom runs when it is returned or cast**, and an axiom that declares no result may be written but not run — which is what keeps composition possible, since a function assembling a SQL fragment hands one back unrun. Passing an axiom around does not run it.

### One type for code as data

Quoted Cufet and embedded foreign source live under **one type name**, tagged by language.

**The unification is real, not cosmetic: hygiene and SQL injection are the same problem.** Both are "splice this in as a **value**, never as text". One splicing rule gives macros their hygiene and SQL its parameterisation, from the same mechanism.

It is also the same shape as the pointer design one level up — a block is inert until an explicit consumer interprets it, exactly as a foreign pointer is inert until an explicit read.

**Two rules, both single:**

1. **The tag names the consumer.** A block is consumed by whoever speaks its language, at whatever moment that consumer exists. Cufet's consumer is the compiler, so a `cufet` block is consumed at compile time; a database is a runtime program, so a `sql` block is consumed at run time. They differ in *when* because they are different programs — not because blocks behave inconsistently.
2. **A block is validated as early as its language allows.** Fully for `cufet`, by the checker. As far as a supplied validator manages for the rest — which lets a SQL wrapper get better at checking over time without the language changing.

Neither timing is a choice. Running a `cufet` block at run time hits the wall below; executing a `sql` block at compile time has no database to execute against.

**DSLs bottom out in FFI. They never get their own execution path** — that is the specific discipline that keeps this from becoming JNI plus JDBC plus annotations, three mechanisms where one belongs. A SQL wrapper contributes *syntax and validation*; FFI carries it.

### An axiom's text as a value

**The problem:** the compiler written in Cufet builds its C as quoted text, so every C brace is `\{` or `\}` — 306 lines, 194 of them with a hole as well. The axiom already has the splicing marker that needs no escaping. What it lacks is a way to hand back its TEXT instead of running.

**One mechanism serves this and macros**, and this comes first. A compile-time macro is the same filled source consumed by the compiler instead of turned into text; it comes later, run by the shipped interpreter, and the Cufet-written front end refuses a macro-using program as unsupported rather than growing an evaluator.

**A source axiom takes parameters, and filling it is `on` without `cast`:**

```
Pull a book on the c-language.
    Define c-language eq-function, given (the term type-c, the term eq-name, the c-language axiom test), as [
        static int the eq-name(the type-c a, the type-c b) {
            if (a.has != b.has) return 0;
            if (!a.has) return 1;
            return the test;
        }
    ].
    Define c-language value-equal, given (the term eq-name), as [the eq-name(a.value, b.value)].

    Define fragment as eq-function on (type-c, "{type-c}_eq", value-equal on ("{inner-c}_eq")).
    Insert fragment converted to text into out.
Done.
```

- **`cast x on (…)` fills and runs; `x on (…)` fills and keeps.** Measured: a bare `on` after a name meant nothing in an expression (the parser read `on` only after `cast`, in `but on failure` and in `Pull a book on`), so nothing is reserved and no program changes meaning. The bare form is allowed only on an axiom that declares no result; anywhere else it is refused and names `cast`. Forgetting `cast` on an ordinary call is therefore loud, never a fragment by accident.
- **Filling gives back an UNRUN AXIOM, not text.** That is what lets it fill another axiom's code hole — the "function assembling a SQL fragment hands one back unrun" above. `converted to text`, which gave `<axiom>`, gives the filled source; it is the only step that makes text.
- This lifts "a resultless axiom takes no parameters". The reason for that rule was that nothing calls a preamble; filling one is now the call.

**Three kinds of hole, decided by the parameter:**

| declared | takes | goes in as |
| --- | --- | --- |
| `the c-language axiom test` | another axiom of the SAME language that takes nothing — a filled one, or one with no parameters | its source, as written |
| `the term type-c` | text | itself — refused when filled unless it is a valid identifier of the language |
| `the text x`, `the number n`, … | a value | the language's own literal — quoted and escaped |

**There is no "trust this text" door.** Text reaches code only as another axiom or as a term that passed the identifier check, so "values stay values, never text" holds by default, and the injection argument above survives intact. It has a cost, measured: the compiler passes C around as TEXT far beyond the brace lines (`cast c-equal on (inner, "a.value", "b.value")`), and every such piece becomes an axiom, `[a.value]`.

**`term` is a mark, not a type.** A term is plain text; only the `given` says it enters as a name. A separate type was weighed: it would move the refusal from where the name is FILLED to where it is MADE — a few lines apart in the compiler, whose names are all assembled at run time — for a whole new type. The word is from logic, and from Spinoza's *Ethics*, where the axioms come from: a term is a word standing for a thing. `definition` was closer still and lost to `Define`; `lemma` and `postulate` name assumptions, not names.

**A bare `[…]` may be an argument, and takes its language from the hole it fills** — `cast c-equal on (inner, [a.value], [b.value])`. A NAMED axiom with no result and no parameters stays a preamble, pasted above every wrapper, so a small fragment cannot be named: `a.value` at file scope does not build. A bare one had been refused (nothing named its language), so no program changed meaning.

**`on` fills only `c-language` source.** Cufet source is filled at compile time, by `Cite`: see *Holes in cufet source*, below.

**No gluing syntax.** A hole counts only where no letter, digit, `_` or `-` follows it, so `the type-c_eq` fills nothing and stays as written — and when that is the name's only appearance, the unused-parameter refusal says so. A glued name is built in Cufet, where text holes already build names, and passed as its own term: `"{type-c}_eq"`. The cost is one parameter per glued name.

**This answers the recorded reason splicing was declined.** Splicing one axiom into another was refused because the outer substitution would search the inner text, merging two parameter lists. Holes are filled in **one pass over the axiom's own text**; what is pasted in is never searched.

### Holes in cufet source

The same axiom with its other consumer: the tag names who reads it, and for `cufet` that is the compiler, so the fill happens at compile time and leaves ordinary declarations.

**The need, measured:** 1,286 declarations across `self-hosting/`, `examples/` and `tools/` held 23 families of near-copies (56 declarations). Most differ in a string, a number or their own name, and an ordinary function folds those. What it cannot fold is a difference in WHICH METHOD is called: a method cannot be passed, and a lambda calling one works on a snapshot of the object, so a parser's step through it is lost (measured: it printed `1` and then `0`). The parser's ladder was five such copies. It is the first use, in `parser/chains.cufe`.

**A name hole says what it is.** Holes in C source need no types, since Cufet never reads C. Cufet source is checked, and `cast one's next` means nothing until `next` is known. So a name a block MAKES is a `term`, and its own declaration says what it is; a name it CALLS states its type.

**This settles the macro entry's open question — typed holes want types before expansion, and expansion runs before the checker — without moving either.** A hole's type is compared with the name that fills it as each `Cite` is placed, so the blame lands on the `Cite`. Past that, a body right against the hole is right for every name that fits, and the filled copies are ordinary code holding the block's own lines, so checking them IS checking the block, blamed where it was written. Only a block nothing cites needs anything more: a throwaway copy of the program with the block standing in its own place, a stand-in declared for each hole.

**Different from a generic on purpose.** A generic's body is checked only when filled, because `element` could be anything and there is nothing to check against. A hole states what it is, so that reason does not reach it.

**No code hole yet, and nothing wants one.** Every family above varies by a name or a literal. A hole taking a Cufet fragment is the next tier and has its own question: what type a fragment has.

### Runtime `eval` of Cufet stays out — the reason that actually holds

Fexprs were already ruled out on Wand's result: no two expressions are ever equivalent, which takes out `check`, monomorphization, and any compiled backend that is not an embedded interpreter.

That is true but it is **not the decisive reason**, and the decisive one should be on record because it survives disagreeing with the theory:

> A compiled Cufet binary is standalone C from gcc. Running a Cufet block at run time would require **a Cufet interpreter written in C**.

"We already have an interpreter" does not transfer — that one is C#, and the compiled artifact deliberately does not depend on .NET. So the options are a second interpreter in C (three implementations to keep bit-identical, when two is already the hardest thing here), or compiled binaries that refuse `eval` (a divergence), or not having it.

Note the distinction the earlier framing missed: an explicit `eval` is **not** a fexpr. A fexpr makes *every* call site potentially non-evaluating, which is what collapses the theory; an explicit `eval` is visible where it is used and leaves reasoning about the rest of the program intact. `check` and monomorphization would survive it. The C-interpreter cost is what does not.

**The umbrella survives intact anyway:** a `cufet` block need not exist at run time at all, because a macro consumes it before the checker.

⚠ **Monomorphization is load-bearing, not speculative** — the prelude ships `Bind series of element to unique, given (the series of element xs)`, so every program that calls `unique` monomorphizes. It is the mechanism generics run on.

---

## Two backends, one language

Why the interpreter and the compiler must agree, and what that agreement is standing in for.

- **The interpreter is the oracle, and every disagreement is a bug — settled.** A program's compiled output must equal its interpreted output, and a divergence never ships as a documented caveat. [CONTRIBUTING.md](../CONTRIBUTING.md) states the rule as practice; this is the reasoning under it.

  *Why agreement rather than conformance.* Two implementations of a language are normally only obliged to satisfy its specification, and are free to differ wherever the specification is silent — which is why GCC, Clang and MSVC are all correct C++ compilers that produce different programs. That freedom is not available here, for a plain reason: **Cufet has no written formal semantics.** The interpreter is the definition. Agreement is not a stylistic preference between two peers; it is how a second implementation is checked against the only definition that exists.

  *Why there is nowhere for them to legitimately differ.* The C++ answer works because C++ has a category called undefined behaviour — a place the specification deliberately declines to look, where implementations may diverge and remain conforming. Cufet has no such category, and that is itself a teaching decision. "This is undefined; consult your implementation" teaches a learner a rule that holds until it silently doesn't, which is the single worst thing a teaching language can do. Having refused the category, the project cannot also claim the latitude that comes with it. The narrow exception is behaviour that is genuinely platform-owned — last-ULP `pow`, filesystem enumeration order, **running out of stack** — where there is no single right answer to converge on.

  *Running out of stack, in full, because it is the widest of those exceptions.* The interpreter refuses at a fixed call depth and raises an ordinary exception: `In case of exception` catches it, `Suppress the exception.` continues, and the program exits 0. A compiled program instead runs until the machine's real stack is gone, and then prints that it ran out and exits 1 — uncatchable, and naming no function or line. So the two differ in **how deep**, in **what is said**, and in **whether it can be caught**.

  The depth is the easy part: a compiled program should be allowed the room it actually has rather than be held to a number chosen for an interpreter. The other two are the price of *catching* the overflow rather than *predicting* it, and predicting it was measured and rejected. Any per-call check has to take the address of a local, and gcc will not reuse the frame of a function whose local's address was taken — so a depth counter and a how-much-room-is-left test both disable tail-call flattening. Measured on one self-recursive function at `-O2`: with no check it flattened into a loop and ran forever on no stack at all; with a depth counter it segfaulted; with a headroom check it grew the stack until it tripped. **Either check turns a program that runs in constant space into one that dies.** Refusing to break those programs is worth a coarser message and an uncatchable end, on the grounds that running out of stack is a defect rather than a condition anyone plans around.

  ⚠ **That measurement was of gcc's willingness, and it was not ours to rely on.** Emitted C returns a number through a hidden pointer — `CufetDec` is 24 bytes — so the callee's result is copied into the caller's slot *after the call comes back*, and `return f(x)` is therefore not a tail call at all. Measured 2026-09-06: `__attribute__((musttail))` on that shape is refused outright — *"cannot tail-call: return value used after call"* — while the same function returning a fact is accepted and loops with no optimiser at all. A recent gcc at `-O2` sees through the copy and jumps anyway; an older one does not, so the same program ran in constant space on one machine and died on another.

  **The compiler now emits the loop itself.** A `return <call to this same function>`, where nothing has to run between the call and the return, becomes an assignment to the parameters and a jump to the top of the function — no call, so no frame. It holds at every `-O` level and on mingw, which is why the test that pins it is no longer Linux-only. The reasoning above is unchanged and still decides the general case: a per-call check would still take a local's address, and gcc's own flattening of every shape this rewrite does not cover still depends on it not being there.

  What is NOT accepted here is silence: a compiled program that overflows unguarded exits `0xC00000FD` on Windows with nothing on either stream, and segfaults on Linux where the only word — "Segmentation fault" — comes from the shell and vanishes the moment the program is run from anything else.

  *What the rule buys.* Every disagreement has a known location and a forced resolution: make it precise on both sides, or make the compiler **refuse**. A `CompilerException` is an honest admission that one backend cannot yet do what the other does; silence is a program that means two things.

  *The cost, stated plainly.* Making the interpreter the definition makes an interpreter bug correct by construction. Nothing in the discipline can catch "both backends agree, and both are wrong" — that needs a reader with an opinion about what the program *should* do, and the rule offers no help in forming one.

  *What agreement does not prove.* Output-equality over a finite suite samples observational equivalence over exactly one observable, on exactly the programs someone thought to write. Task interleaving, timing, memory use, stack-depth limits and non-terminating programs all escape it, and two backends can agree on every printed line while differing on all of them. `chance` already forced the edge into the open: random output cannot be compared for equality at all, so those tests assert invariants the program checks about itself. That is what every one of these tests is really doing — the rest just have the luxury of an invariant that reads as "the same bytes".

  *The path from "tested to agree" to "both conform", for whoever wants it.* Widen the observables (exit status, stderr, filesystem effects — partly done). Widen the inputs, by generating programs rather than writing them. And eventually write the semantics down, so both implementations are checked against a definition instead of against each other. [REFERENCE.md](REFERENCE.md) is the closest thing that exists today, and the gap is exact: it describes what each construct does, rather than defining it.

- **Narrowing is decided once, by the checker.** The checker writes the type a narrowing gives a read onto the read (`VariableReference.NarrowedType`, printed `:NarrowedType`), a judgement's `it` included, and both compilers read it. Working every narrowing out again in each compiler made each new rule a change in every copy, and MEASURED, each first fix CREATED a divergence (runs interpreted, refused compiled) until the other copy caught up: three in one week, with four copies once the compiler was written in Cufet.

  What a compiler keeps is only how its C REACHES a type: a voidable's value, then a union's case member. A union narrowed to fewer of its cases is a representation choice each makes for itself — C#'s keeps the union it was declared as, the Cufet one converts to the smaller union.

  Measured before the switch, by having C#'s compiler log every read where its own answer and the checker's differed: across the compiler suite the one real disagreement was a shared node — two fillings of a generic shared one variable read, so the type the checker wrote was the last filling's. A filling's reads are fresh nodes now, as its calls already were.
