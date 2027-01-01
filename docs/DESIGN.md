# Cufet Design Decisions

Why Cufet is the way it is.

This is the record of decisions that are **settled** — the reasoning behind them, and in several cases the alternative that was tried and rejected. It exists so that a question answered once does not have to be answered again, and so that a future reader (including a future me) can tell a deliberate choice from an accident.

It is not a specification. [GRAMMAR.md](GRAMMAR.md) states the rules precisely and [REFERENCE.md](REFERENCE.md) explains how to use them. It is not a history either — [CHANGELOG.md](../CHANGELOG.md) records what changed and when. This file answers only *why*.

Where a decision has a cost, the cost is stated.

---

## The pillars

Every decision below follows from one of these. A decision that follows from none means either a pillar is missing or the decision is inconsistent.

"That's how we've always done it" is not a reason, whether it was another language that did it or this one. A precedent counts only when what made it work there is true here.

1. **Teaching and systems, both.** Cufet serves learners (readable surface, warm errors, forgiving defaults) and systems programmers (static types, real memory, no hidden costs, a native backend) at once. When the two pull apart, the tension is named and decided explicitly, never drifted into.
2. **The circle.** What a learner uses on day one is made of the same things they later build: a book is an object, a rabbit is a module. Every facility is checked against *could a user eventually have written this?* A "no" is allowed, but it is a named cost.
3. **Roles readable by eye.** Every uppercase word is a keyword and every lowercase word a name; `{}` is the object world and `()` the data world. A word is reserved only when nothing beside it could tell it from a name, since a reserved word is taken from every program.
4. **One language, two backends.** The interpreter and the compiler run one language: what a program prints is what it means. What the two can't agree on is refused, not left to differ.
5. **Lifetime is the only asymmetry.** A module may own a lifetime and a book may not. Regions are depth arithmetic, and a refusal goes where the hazard is, not where it might be.
6. **Foreign code is an inert value behind one marker.** C enters as a value, an `address`, inside the rabbit block, and is never modeled.
7. **Formal soundness is a necessity, not a luxury.** A program the checker accepts can't corrupt memory or read a value as something it isn't. The goal is to prove that of all of Cufet, compiler included. What isn't proved yet is tested and named as unproved, and a hole is a bug however rare the program that finds it.
8. **No half measures.** A feature works everywhere it can be written, on both backends, or it is refused with a reason. Anything worth half doing is worth finishing.

## Books, modules and lifetime

- **A module may own a lifetime; a book may not.** Every other line between them, such as statelessness or instantiation, proved true of both when measured, so lifetime is the one asymmetry. A person must be able to write a module that owns a lifetime, not only pull the one the compiler provides.
- **`with region` makes a rabbit the first instance of the rule, not an exception.** `Define object workspace with region.` opens an arena on `Pull`, can bury, and keeps the outward-only invariant. `Prelude/rabbit.cufe` says `with region` too, so a rabbit's regionhood is a line of Cufet, not a branch in the compiler. It cost one depth increment, because every rule that keeps a rabbit sound is depth arithmetic.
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

- **`'s` reads any field that has a name**, whatever holds it: an object, a record, a failure, an exception, a map loop's pair. `plan's row` and `the row of plan` are the same read. What `the … of` measures, `the length of word`, is no field, so it has one form, and the refusal of the other gives it.

- **One wording per comparison.** `is at least 2` and its like are refused with the line to write, `is 2 or more`, not accepted beside it. A wording accepted at 1.0 can never be taken back; one refused with its fix costs a writer one try.

- **A hole takes less than `State` prints.** `State` is for looking at a value; a text is kept, compared and shown to people. `"Row {plan}."` nearly always forgot the field, so a record, an object, a map, a set or a matrix is refused there, and the refusal gives the line to write. How one prints stays free to change.

- **`Increment` and `Decrement` name the target once.** 35% of the `becomes` statements in `examples/` were `X becomes X + …`, and naming the target twice is where a typo hides. The target must be a name or a possessive chain, since the rewrite evaluates it twice. Not "increase": a keyword can never be a name, and "increase" is an everyday noun.

- **A comma takes one thing inline; a colon opens a block.** One rule for every body. A body whose header declares its type (`Bind number to …`) may drop `Return`; a task's header declares nothing, so a task keeps it. `Try` and a function with no name keep the block: a handler is the part least worth compressing, and a function with no name sits in argument lists, where a comma already separates.

- **`Judge` covers every value, by proof or by `Otherwise`.** No set of values can be proved to exhaust a type, so a value judgment always needs `Otherwise`. Type arms and value arms don't mix: a value arm narrows nothing, and the two would have to say which wins when both match. A dead arm warns rather than refuses.

- **A word is reserved only when nothing beside it can tell it from a name** (pillar 3). A word stays a name where its phrase has a mandatory neighbor (`a channel OF`), a slot no value fills (`with region`), or a type that decides (`the length of` text). `catalog`, `the arguments`, `position` and `alphabetic` have none of these, so they stay reserved: deciding by what's in scope would make a line's meaning depend on the lines above it.

- **A line break in text is `\n`, and a character is a code point** (pillar 4). Otherwise a program's meaning would depend on how the tree was checked out, or on the backend (UTF-16 interpreted, UTF-8 compiled). Graphemes would need Unicode tables the emitted C doesn't carry. `<<…>>` turns off escapes and holes together, since `"` and `{` are the two characters a quoted literal can't hold plainly.

- **`bits` is a pattern, not a quantity.** `0o755` is three permission triples, so nothing converts implicitly either way, and the gates never work on `number`: `not 0xFF` is `0x00`, and C's `a & b == c` bug is a type error. A result takes the left operand's base and width, since in bit code the left side is the accumulator. A result with no representation raises rather than failing, as dividing by zero does, so a mask needs no unwrap. The ceiling is 64 bits, which holds every flag set, file mode and address; anything wider belongs behind a foreign boundary.

---

## Absence, and the type system

What it means for a value not to be there, and how types relate.

- **No null; absence is `void`.** Every value is initialized. `void` is one holdable empty value, used both for "gives back nothing" and "found nothing", and `voidable T` is a T or void. One word for absence keeps the vocabulary small and makes a misused void an ordinary type error.

- **Narrowing is on a variable, not an expression.** A lookup worth checking is worth naming, so the checker narrows the named variable rather than tracking expressions and whatever might change them, which is unsound against a mutable map unless done very carefully. It ends when a new value might not pass the test, not at every new value: ending it at every one refused `While x is less than 10, repeat: The x becomes x + 1.` inside `If x is not void`, where nothing can go wrong.

- **Records are structural; objects are nominal.** A record is data, the same type as any record of its shape; an object is a thing, the same type only as an object of its name.

- **Records and objects copy; series and maps share.** A record or an object is a bounded thing and a series or a map an unbounded collection, and people expect the two to behave differently. Every place a value is stored follows this one rule: `Define`, `becomes`, an argument, an item, an entry, a field, a capture, a loop's variable and a `Judge`'s `it`. A place that broke it would be the one to remember.

- **Objects are flat: no inheritance, no subtyping, no variance.** Inheritance's cost is hidden coupling and a rigid hierarchy; its benefit, polymorphism, comes from interfaces, and reuse from composition and embedding. Embedding promotes members without making a subtype, and conforming to an interface is a flat check, so a function's signature always matches exactly.

- **`with` starts what an object says about itself, and `and` carries it on.** When the fields became optional, `and` was left with nothing before it: `Define object hopper and module` read as two things being defined. So the first one takes `with` (`hopper with module`), or `as` when it embeds (`customer as a person`), and a bare `and` is refused.

- **`as` for embedding, `is` for an interface.** `as a person` says a customer works as a person, which is honest for composition; `is greetable` claims a kind, which is honest for an interface.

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

- **There is no iterator: a stash is one.** It gives values one at a time and goes wherever a value goes, so a separate steppable thing would be a second way to say it, and `For each` over a stash is one more source for the loop. `For each` over an object of your own stays refused: a real structure has several orders (a tree at least three), so the walk is named, and a named walk is a stash. The name is Turing's: he buried silver near Bletchley, kept the enciphered directions, and never found it again. The note traveled and the silver stayed, which is why a stash carried out of its region is refused.

- **Every scoped thing is pulled the same way.** Books, rabbits, modules and regions alike: `Pull <thing>.` opens a block, `Done.` closes it, and what was pulled is in scope only inside.

- **How a pull is spelled says what kind of thing it is.** `a book on math` is something you consult; `Pull greeting-kit` is something you hold one of. No module's name can be reserved in advance, so `book` and every module name stay ordinary names. A module that declares no interface hands out everything, since a module is an object; an interface declares what is offered. A name made with `as` belongs to the block that makes it.

- **Matrix arithmetic is operators.** `m + n` is the one way to add matrices. Book functions built first would have had to be retired once overloading arrived, so overloading came first. `*` is the matrix product; an elementwise product would be a named function.

### The pattern engine is an automaton, written in Cufet

One engine per backend, .NET's and POSIX's, would be two dialects that disagree about greediness, classes and empty matches on inputs nobody tested; one engine spliced in before either backend sees the program has nothing to diverge from (pillar 4). A backtracking engine can hang on an innocent pattern, and its usual defense, a timeout, is nondeterministic; written in Cufet, its worst case is not slow but never finishing. So backreferences, lookahead and lookbehind are out for good, since they need backtracking. Captures are only not yet: an automaton can carry them.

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

- **Two shortcuts were declined.** Inferring `makes` from `runs` would teach the build book one program's behavior and go silently wrong if that changed, and `needs` cannot be inferred that way at all. A step constructor in the book would be the first item of the vocabulary declined above; a helper written in the blueprint itself does the job.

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

- **What a directory offers is its declarations.** A type or a `permanently` value is a name of the directory; a plain `Define` is a program's working variable and is not. Only the file you run runs: a neighbor contributes declarations, since two programs sharing a directory is ordinary. The blueprint is in no namespace, and a directory does not qualify itself.

- **A qualified name is rewritten before the hoist** into one name no one can write (`read-key in terminals`), so the checker and both backends meet an ordinary declaration and none learns that directories exist. The rewrite runs before any scope exists, so a declaration taking a directory's name is refused; a parameter or a loop variable of that name is not.

### The tree the blueprint draws

- **A folder is two things, how files are organized and a namespace wall, and at size they pull apart.** So the blueprint may draw the tree, folders only, and the drawing says which each folder is: at the left edge, its own namespace; indented under another, part of it.

- **The drawing is data, read and never run.** `tree`'s body is one `Return` of written-out text, parsed as a drawing, so resolving a name still runs nothing. Once there is a tree it names every source folder, since a partial one would be read as the whole.

- **The programmer keeps it right.** An editor may maintain it on a move or a rename, but not infer it: fold or wall is intent.

### A folded folder keeps its own names

One name means one thing wherever it can be reached, and names running short are cured by putting fewer in reach. A file sees its own folder and each folder above it by plain name; a sibling, or a folder beneath, is reached by qualifying it. A folder and one above it may not share a name, since the nearer would win silently. A local may take a sibling's function name, since that name is not in reach.

---

## Tooling

What the toolchain is, and what it declines to become.

- **`cufet page` writes a book's page, and is small because the language did the work.** A signature is English, so a page copies the declaration out; a book is an object, so its members are a list the checker already holds. It prints to stdout and decides nothing about where a page lives, as `check`, `tokens` and `pulls` report and let you redirect.

- **The bundled books keep `BOOKS.md`.** It holds an inventory and book-level behavior, while the `///` comments carry each member's meaning, so there was nothing to generate away. `BookDocumentationTests` keeps the inventory true in both directions.

- **A book whose surface is syntax or a native member has no page**, and says why: there's no declaration to read. Parameters can't be documented one by one, because the language has no syntax for it.

- **The REPL shells out to `cufet`.** An evaluator written in Cufet would be a third implementation of the language, and would say less about a bad line than the checker already does.

- **No language server.** The front end reports at most one error, so a resident, incremental analysis has nothing to pay for itself across. The editor already has both halves a server would give: `cufet check --json` provides the front end's own diagnostics, and `cufet tokens --json` the kind of every name, which a grammar can't tell. Go-to-definition, completion or rename would need a resident index; nothing else here does, and nobody has asked for them.

---

## What 1.0 promises

**A program that checks and runs on 1.0 checks, runs and prints the same thing on every 1.x.** New things may arrive; nothing that works stops working, and breaking that takes 2.0.

- **The wording of a message is not part of it.** A refusal stays a refusal, but what it says may get better.
- **For a concurrent program it covers results, not scheduling.** What the language makes certain is promised — a refusal, the join at `Done.`, a channel's order, an awaited result, and output that does not depend on which task ran first. Which task ran first, and which worker took which item, is not: compiled, tasks are threads, and the interpreter runs them one at a time.
- **How a program is built is not part of it, and cannot take anything away.** Separate compilation, if it comes, only makes builds faster: a program that builds whole builds the same way, with the same output and the same refusals. Three things are sound today because the compiler sees the whole program: dispatch proves coverage by seeing every version of a name, an open union numbers its cases knowing all of them, and a generic is built once for each filling the program contains. Each stays whole-program at link time, from what every file records of itself. That is the build's work, and no program is refused for it.

## Memory and concurrency

The two arcs where soundness was the whole problem.

- **A value may move to a longer-lived region, never to a shorter one** (pillar 5). This outward-only rule is the whole safety story. Depth is an integer per name, joined by `max`, not a lifetime parameter: that's why it can be inferred, and why `f(x) = x` needs no annotation. When the checker can't tell, it takes the deeper answer, since over-strictness costs a safe program and under-strictness costs freed memory. What is proved and what is only tested is in `docs/SOUNDNESS.md`.

- **Tasks pass messages; they don't share memory.** Shared mutable state would break the region rule, since arenas are per thread and an alias across tasks is a use after free once compiled. Values are deep-copied at a channel and at a task's capture. A channel is the one thing two tasks share. It lives in no arena: it counts its holders, so a value that carries one can leave the rabbit that made it. One sent through itself, inside an object, holds itself, and a built program doesn't free it.

- **Concurrency is structured: a task can't outlive the rabbit that started it.** Tasks join at the rabbit's `Done.`, and before any other way out of it, an exception included. So a task is a scope with a name, and the depth rules already keep its values in; nothing new had to be proved.

- **A wait that nothing can end is an exception.** When every task is waiting and none of the waits can end, each wait on a channel stops, all at the same moment, so what one of them closes on its way out changes nobody's answer. A wait for a task's result, or for a rabbit's tasks, ends when the task does, so it says nothing of its own. It is an exception and not a failure, since it is a mistake in the program and not something that can go wrong.

- **A task may not change what it captured.** The interpreter hands a task its enclosing variables live, so a silent copy would disagree with it. Sharing is unsound, since a series grown in a task would grow into the task's arena. And the pattern is a data race. So it's refused, with the message pointing at channels. A function a task captured is held to the same: it is copied with what it captured, so a change through it would be lost too, and a task may not use one that changes what it captured. Reading through one, or using what it gives back, is allowed. Nor through another name for it, or a function it hands it to. Which names may share a series is asked of the region rules, which already follow that over the whole program, so there is no second answer to disagree with. And a function is held to what it does, not to what it could do, so a task may ask one that only reads.

- **Interpreted, tasks take turns; compiled, they're threads** (pillar 4). Only what the language makes certain is part of a program's meaning, so tests of concurrent programs assert results, not interleavings.

- **A map's key compares by value, never by identity.** A key compared by identity would stop matching once a copy crossed to another task.

- **A task's fault reaches its rabbit.** One nobody claimed surfaces at the rabbit's `Done.`, several in the order the tasks were started, since completion order would differ between backends. Reading a result claims its failure, so the join doesn't report it again.

- **An exception doesn't become a failure by crossing to another task.** `1 / n` forces no proof that `n` isn't zero anywhere else, and shouldn't change category one thread over. The awaiter is told, since the fault is raised at the await and a `Try` there catches it, but it isn't compelled. A `return a failure` still rides in the type.

- **A rabbit with a channel is an actor.** It has an identity (`Pull a rabbit as hopper`), a mailbox (a channel), several kinds of message (a channel of a union), proof that each kind is handled (`Judge`), and a way to be stopped (`Close`). Other languages need a select because a channel there carries one type; Cufet puts the alternation in the type. A message-send shorthand was declined: an explicit channel gives an inbox and an outbox, each typed and closed on its own. See `examples/concurrency/actor-mailbox.cufe`.

- **No repeating task form.** A `While` with a `Try` inside an ordinary task does more: it survives a faulting job, keeps a tally and counts what it dropped. The repeating form's one distinctive behavior was swallowing a fault silently, and "let it crash" doesn't apply where each turn has no state to lose. It was built once and removed; don't rebuild it without answering this.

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

### An axiom is foreign source as a value

- **It is written in square brackets, tagged by its language:** `Define a c-language axiom get-pid as [getpid()].` Square brackets appear nowhere else, and this is the one construct whose content is not Cufet at all, so it takes the last free delimiter rather than punctuation that would need reading by context.

- **`axiom` names the contract.** An axiom is taken as given without proof, which is what Cufet does with a C listing it cannot check. `source` and `block` describe how it looks, and `block` already names a `… Done.` structure.

- **The tag cannot be dropped.** The brackets say the text is foreign, not which language, and inferring the language from what is pulled would make a line's meaning depend on the scope above it, and break once two language books are pulled.

- **A language book is named by ear:** `the c-language`, since `c` alone is a single letter, and `sql` and `regex` bare. A mechanical `-language` suffix would say "language" twice wherever a name already does.

### Splicing: values stay values, and the marker is `the`

- **A parameter is named in the axiom with its article:** `[open(the file-path, the flags)]`. `the file-path` is never valid C or SQL, so the marker needs no escaping, and it reads as its declaration does. Each symbol failed: `?` says nothing about which argument, `#` is the C preprocessor, and `{}` is taken twice in Cufet and is C's commonest punctuation.

- **The text is fixed where it is written, and only values vary**, as `run` takes a list of values and never a command string. C receives a marshaled number and SQL a bound parameter; neither receives text, so an axiom cannot be assembled from strings. The one edge: `the file-path` inside a string literal in the foreign text is filled too.

- **A pattern takes no parameters.** The marker works because the embedded language has syntax it violates, and every character sequence is a valid regex, so no marker could be told from literal text; no regex flavor interpolates either. So a pattern is fixed where it is written, and a bad one is refused at its declaration.

### What an axiom gives back is on its declaration

`Define c-language number add, given (…), as [the left + the right].` The tag comes first because it qualifies the axiom: a C-language axiom that yields a number. Taking the type from the line that uses the axiom made every call the whole right side of a typed `Define`, so a call could not sit in a condition, a hole or an argument.

Inferring it from the C is ruled out three ways. The checker needs the type with no C toolchain in sight, and the playground is wasm. `size_t` and `time_t` vary by platform, which would make Cufet's own types vary (pillar 4). And C says how many bits arrive, never what they mean: `isatty`'s `int` is a fact, and `getchar`'s is a character or an end.

An axiom runs when it is returned or cast. One that declares no result may be written but not run, so it can be passed around unrun.

### One type for code as data

Quoted Cufet and foreign source are one type, tagged by language, because hygiene and SQL injection are one problem: splice in a value, never text. The tag names the consumer. Cufet's consumer is the compiler, so a `cufet` block is consumed at compile time; a database runs beside the program, so a `sql` block is consumed then. A block is checked as early as its language allows. A language of its own never gets its own way to run: it contributes syntax and validation, and calling C carries it.

### An axiom's text as a value

- **`cast x on (…)` fills and runs; `x on (…)` fills and keeps.** Filling gives back an unrun axiom, so it can fill another axiom's hole, and `converted to text` is the only step that makes text. A bare `on` meant nothing before, so no program changed meaning; on anything but an axiom that declares no result it is refused, naming `cast`.

- **A hole is one of three kinds, decided by its parameter:** another axiom of the same language, pasted as written; a `term`, text that must be a valid identifier of the language; or a value, written as the language's own literal. There is no door for trusted text, so values stay values.

- **`term` is a mark, not a type.** It only says the text enters as a name. The word is from logic, and from Spinoza, where the axioms come from.

- **A hole counts only where no letter, digit, `_` or `-` follows it**, so there is no gluing syntax: a glued name is built in Cufet and passed as its own term. Holes are filled in one pass over the axiom's own text, so what is pasted in is never searched.

- **A bare `[…]` may be an argument**, taking its language from the hole it fills.

### Holes in cufet source

The same axiom with its other consumer: for `cufet`, the compiler fills it at compile time (`Cite x on (…)`), leaving ordinary declarations. What it folds that a function cannot is which method is called: a method cannot be passed, and a lambda calling one works on a copy of the object. A name the block makes is a `term`, and a name it calls states its type, so each `Cite` is checked where it is placed and the filled copies are ordinary code. It is not a generic: a generic's body waits for its filling because a blank could be anything, while a hole says what it is. No hole takes a Cufet fragment yet; nothing has needed one.

### Running Cufet at run time stays out

A compiled program is standalone C, so running Cufet at run time would need a Cufet interpreter written in C: a third implementation to keep identical, or compiled programs that refuse `eval`, which is a divergence (pillar 4). An explicit `eval` is not a fexpr, and `check` would survive one; the interpreter in C is what does not. A `cufet` block need not exist at run time at all, since the compiler consumes it.

---

## Two backends, one language

Why the interpreter and the compiler must agree, and what that agreement is standing in for.

- **The interpreter is the oracle, and every disagreement is a bug** (pillar 4). Compiled output must equal interpreted output, and a divergence never ships as a documented caveat. Cufet has no written formal semantics, so the interpreter is the definition, and agreement is how a second implementation is checked against the only definition there is. There's no undefined behavior to differ inside: "consult your implementation" teaches a rule that holds until it silently doesn't. The exceptions are what the platform genuinely owns: the last place of `pow`, the order a directory lists in, and running out of stack.

- **Every disagreement has a forced resolution:** make it exact on both sides, or make the compiler refuse. A refusal admits that one backend can't yet do what the other does; silence is a program that means two things.

- **Running out of stack is caught, not predicted.** The interpreter refuses at a fixed depth with an ordinary exception, which `In case of exception` catches. A compiled program uses the room it has, then says it ran out and exits 1, uncatchable. Predicting overflow would take a check on every call, and any such check takes a local's address, which stops gcc turning a tail call into a loop, so a program that ran in constant space would die. The compiler itself turns a function's call to itself in tail position into a jump, at every optimization level, so that case never depends on gcc. What isn't accepted is silence: an overflow always says so.

- **What agreement costs, and doesn't prove.** Making the interpreter the definition makes an interpreter bug correct, and nothing in the rule catches two backends agreeing on a wrong answer. Comparing output over a written suite samples one observable on the programs someone thought of; interleaving, timing, memory and programs that never end all escape it. A random program can't be compared at all, so its tests assert what it checks about itself. The way from "tested to agree" to "both conform" is wider observables, generated programs, and in the end a written semantics.

- **Narrowing is decided once, by the checker.** It writes the type a narrowing gives each read onto the read, and both compilers read it. Working narrowing out again in each compiler made every new rule a change in every copy, and each first fix opened a divergence until the other copies caught up. A compiler keeps only how its C reaches a type.
