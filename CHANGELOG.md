# Changelog

All notable changes to Cufet are documented here. Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versioning: feature arcs bump the minor version; 1.0.0 marks language stability.

---

## [Unreleased]

### Added

- **`Bind void to the function cheer`.** `the function` may stand before a function's name, as `the number` may in `Define the number hops as 3.`: a function is a value with a type, and this names its kind. It changes nothing. Every `Bind` with `to <name>` takes it, a method, a maker and an unmaker too. Both parsers, and the editor's colors.
- **A name's type may be said where the name is changed, and in `For each`.** `For each number score in scores` and `The number total becomes total + score.` were refused, though `Define the number total as 0.` takes the same words. So do `Increment` and `Decrement` now. It may always be left out, and it has to be the type the name has: `The text total becomes …` is refused for a number. Anywhere else a name is only its name, and the refusal says so: "'the number total' says what kind 'total' is, and that goes only where the name itself is made or changed. Here, write 'total'." Both parsers, both checkers.
- **`'s` reads a field of anything that has named ones.** `plan's row` is `the row of plan`, on a record, a failure, an exception and a map loop's pair as on an object, and `plan's row becomes 4.` sets a record's. `car's first` reads a record's field named `first`, which had no way to be read, since `the first of car` is a position. On a value with no fields, the refusal gives the line to write: `w's length` says "Write 'the length of w'." Both checkers and compilers.
- **`cast hopper's tug on 3`.** One argument may go without brackets whatever is being cast; only a plain name could be. Both parsers.

- **A number is read in one line.** `Define wanted as read a line from the input converted to number but void is 0.` converted the input itself, and was refused with a message about a stream. What follows a read is done to what was read now, so `read all lines from the input sorted` and `read a line from the input is void` work too. A text that may be void converts to a number, and void gives void, so one `but void is` answers for no text and for no number. Both parsers, both checkers, the interpreter and both compilers.

### Changed

- **A comparison in other words is told what to write.** `is at least 2`, `is at most 2`, `is more than 2`, `is no less than 2`, `is greater than or equal to 2`, `is 2 or greater`, `is 2 or fewer` and the rest were refused as a slip in the grammar. Each names the line now: "Cufet doesn't say 'is at least'. Write 'is 2 or more'." So do the two stand-ins, which refused each other's form without saying so: `but void 0` is told `but void is 0`, and `but on failure is 0` is told `but on failure 0`. Both parsers.
- **A missing `given` is named.** `Bind void to hop, (the number total):` was refused with "expected an instruction (like 'State …' or 'Define …'), but found the mark '('", and every other kind of function with a message of its own, none of which said `given`. It says "'given' is missing before '(': 'hop, given (…)'" now, without the comma too, and with another word in its place (`with (…)`, `taking (…)`). Both parsers.
- **A record or an object where text goes is shown one of its fields.** `"Row {plan}."` was told what `converted to text` takes, which nobody had written, and a join was told to convert the record, which is refused in turn. Both say "A record has no text of its own. Use one of its fields: '{plan's row}'." A map, a set, a matrix or a union, which have none, are told that `State` prints them, and a failure is told to use its message. Both checkers.
- **Keeping something past its rabbit is refused in plain words.** `The basket becomes pile.`, with the pile made inside `Pull a rabbit.` and the basket outside it, was told that "this value lives in a shorter-lived region than its destination". It says "this value is gone at the 'Done.' of the 'Pull' it was made inside, and this would keep it somewhere that lasts longer", and to make both inside that `Pull`, or the value before it. The same for a series, a map, a field and a function that stores what it is given. Nothing about what is accepted or refused has changed. Both checkers.
- **A second pull on one line says what to do.** `Pull hopper, and grace.` said "expected '.', but found the mark ','". It says that only books are pulled several at a time, and gives the two lines. Both parsers.
- **Refusals about a failure are in plain words.** "Propagate", "fallible" and "T or failure" are gone. Passing a failure off is offered only in a function that can fail, and outside any function the refusal says that nobody is there to take it. `the failure` where none was caught was told to write `Define the failure as <value>.`; it is told that a failure is known only inside `In case of failure:`. Both checkers.
- **`with module`, not `and module`.** What an object says after its name is one list now, and `with` starts it: `Define object hopper with module:`. `and` joins on whatever comes next, as it always has after fields: `with greeter and module`, `with (the text name) and greeter`. An object with no fields that embeds another starts with `as`: `Define object customer as a person.` The old way in, `Define object hopper and module:`, read as though two things were being defined, and is refused, with the word to write instead. `with () and module` still works. The same for `book`, `region` and every interface. `as a module` is told to say `with module`. Both parsers, both checkers, the bundled books, the docs and the examples. Found by playing the tutorial's lesson on modules.
- **`catalogue` is now `catalog`.** The keyword is spelled the American way, and `catalogue` is no longer a word Cufet knows: a program that says `a catalogue of …` is refused, and says `a catalog of …` now. No alias is kept; before 1.0, one way to say a thing. Both lexers, both parsers, the reserved-word list, the editor's grammar, the docs (`docs/reference/catalog-and-atlas.md`, renamed) and every example and test.
- **American spelling throughout**: color, behavior, neighbor, judgment, recognize, labeled, and the rest, in the docs, the messages Cufet prints, the code and the tutorial. A message that said "judgement" or "recognised" says "judgment" or "recognized" now.
- **Checking a program is about three times as fast.** Every program is checked with the bundled books in front of it, and the walks over the whole tree asked .NET again, at every node, what that kind of node is made of. It is looked up once for each kind now. Nothing about what is accepted or refused changes. In the browser, where it was slowest, the playground and the tutorial also run the program they have just checked, in place of checking it a second time.
- **Compiled arithmetic is far faster, division most of all.** Every sum went through 256-bit steps whatever its numbers, and a division worked its answer out one binary digit at a time, so a compiled program that did a lot of arithmetic was slower than the same program interpreted. A loop of three million passes with `+`, `-`, `*`, `/` and `%` in each took 137 seconds compiled and takes about 1. Numbers of ordinary size are worked out in 64 or 128 bits now, and the rest by long division. Every answer is the same. Both compilers, which share this code.

- **A check on a variable outlasts a new value of the same kind.** Inside `If x is not void:`, a loop that said `The x becomes x + 1.` was refused, though `x + 1` is always a number and `x` could never be void there. A check now ends only when the new value might not pass it: `The x becomes "a".` ends `If x is a number`, and `The x becomes x * 2.` does not. The same on a line of its own, in a loop, and past a block. A program that took the check to be over is refused where it guards against what can't happen, as it is before the new value: after `If n is void, return 0.` and `The n becomes n + 1.`, `n but void is 0` says "'number' can never be void". Both checkers.

### Fixed

- **A task may hand a function what is outside it when the function only reads it.** `State cast add-up on (scores).` in a task, with `scores` used again afterwards, was refused as changing `scores`, whatever `add-up` did. So was handing over a number or a channel. A function is held to what it does now, through every function it casts: one that inserts into what it is given is refused, and the message names it: "'put-in' changes what it is given." One with no body to read, such as one a parameter holds, is taken to change any series or map it is handed. The same for a function that a task uses, which may hand on what it captured to one that only reads it. Both checkers.
- **A method cast in a task is judged by what it does, however the cast is written.** `Cast snack's bite.` in a task changed the task's own copy of `snack`, and the change was lost without a word. `Cast bite on (snack).`, the same cast, was refused whatever `bite` did. Both are refused now when the method changes what it is cast on and something outside the task reads that afterwards, and both are accepted when it only reads. So is a function the task uses that casts such a method. Both checkers.
- **A task may not change what is outside it through another name.** A series and a map are shared by every variable they are given to, and only the variable's own name was looked at. So `Define mine as scores.` with `Insert 5 into mine.` in a task, or `For each row in grid, insert 5 into row.`, changed the task's own copy, and the change was lost without a word. So was one to a variable that shares its series with another one outside the task, one to a series that was handed to the function the task is in, and one to what a function made in the task hands back. All of them are refused now, and the message says which variable is the other name. Both checkers.
- **An item's number is not changed by changing the item.** `Insert 5 into item n of mine.` in a task was refused as changing `n`. Both checkers.
- **A getter that changes its object is held to the same rules as a method.** Nothing asked what a getter does. One with `Insert 6 into one's log.` in it changed a permanent object for real, and in a task its change was lost. Both are refused now. Both checkers.
- **A method that only reads can be cast on a permanent value.** One that handed what its object holds to a function was refused as one that "may change it", even when the function only read it. So was every method taken from another type with `as a`, and every one that leaves a blank. A method is followed through what it casts now, and refused when it changes its object. Both checkers.
- **A failure held in a variable says a task can fail.** A task that said `Return why.` in one place and `Return "fine".` in another, with a failure in `why`, was told that it had declared that it gives back a failure, when a task declares nothing. It gives back `text or failure`, as it does with `Return a failure "…".` The same for an operator overload, and for a failure returned inside a `Judge`. Both checkers.
- **A second `but` is told where the parentheses go.** `answer but void is "" converted to number but void is 0` was refused with "expected '.', but found the word 'but'". Both parsers.
- **Names joined with a dot are told what to write.** `friends.append("Lettuce").` was told that 'friends' on its own doesn't do anything, and `State plan.row.` the same of 'row'. Both say that a period ends an instruction, and that what belongs to `plan` is reached with `'s`: `plan's row`. Both parsers.
- **`is greater then 3` is told about `than`.** It was told to write 'is greater than then'. Both parsers.
- **`Add 4 to scores.` is told what to write, and not what Cufet used to say.** The refusal spoke of an older Cufet that a newcomer has never seen. Both lexers.
- **A task that changes something from outside it is refused in plain words.** The reason was that "captures cross a thread boundary". It says that a task gets its own copy of whatever it uses, so nothing outside would see the change, and to give the new value back with `Return`. Both checkers.
- **A missing period is reported at its own line when the next line starts with `The`.** `Define hops as 0` above `The hops becomes hops + 1.` was refused with "expected '.', but found the name 'hops'", at the second line, which had nothing wrong with it. An article is read past, so it was taken for the last word before the mistake. A block's missing colon had the same fault. Both parsers.
- **A failure can be held in a variable in a built program.** `Define err as a failure "not found".` is in the docs and worked interpreted, but the compiler refused it: a failure could be made only where a function returned one. It is a value now wherever it is interpreted: in a variable, a series, a map, a record or a choice, captured by a function or a task, and carried out of the rabbit it was made or caught in. An operator overload that returned one it held gave C that gcc refused.
- **`but on failure` on a failure in a variable gives the stand-in, interpreted.** `(err but on failure 5) + 1` handed `err` on to the sum, though the check had promised a number.
- **Two failures are equal when they say the same.** Interpreted, `is` was true only of a failure and itself. It compares the message and the category, as it compares a record's fields.
- **A function with no name that only returns a failure gives it as its value, interpreted.** The call was raised as a failure nobody handled, though the check never asked for it to be handled.
- **A channel prints as `<channel>`, and goes wherever a value does in a built program.** Interpreted, `State water.` printed the name of a .NET class. Compiled, it was refused, and so was any program with a channel in an object, a record or a series, since each of those can be printed. Both print `<channel>`, and a channel can be a field, an item, or what another channel carries, so `Define object ask with (the number n, the channel of number back).` can send a task a question and the channel to answer it on. One that is sent out of the rabbit or the task that made it lasts until nothing holds it. `x is a channel of number` asks what the channel carries: any channel passed interpreted, and none did compiled. The input and the output print in a built program too, as `<readable stream of text>` and `<writable stream of text>`.
- **A task started inside a task always runs.** Interpreted, one that nothing waited for was dropped without a word. Compiled, starting one, or making a channel straight inside a task, built C that gcc refused. The rabbit's `Done.` waits for those tasks as it does for its own.
- **`State cast f.` calls `f` whatever it gives back.** Where `f` gives a function, a compiled program printed `<function>` and never made the call, so whatever else `f` did was lost.
- **Waiting for a delivery nobody is left to send no longer hangs.** Forget the `Close` after the last `Send`, and a compiled program waited for ever, while an interpreted one crashed with a .NET error that no `Try` could catch. Both stop with an exception now: "The delivery from 'water' on line 7 will never come: nothing else is still running that could send one. Write 'Close water.' after the last 'Send', and a delivery is void once 'water' is empty." So do tasks that are waiting for each other, and an automatic rabbit with nothing coming.
- **A rabbit that is left early waits for its tasks.** By a `Return`, a `Stop`, a `Skip`, a failure or an exception, as at its `Done.`. Interpreted, the tasks were dropped without running. Compiled, they ran on after the rabbit's memory was gone, and the program could crash.
- **Sending through a closed channel stops a compiled program too.** It was let through, and a later delivery took it. The message names the channel: "'water' is closed, so nothing more can be sent through it on line 7. 'Close water.' goes after the last 'Send'."
- **Tasks that send each other things back and forth are told why they stop when interpreted.** The interpreter's tasks take turns, and the last one to wait has to go on first, so such a program can't go on. It was told that a channel was closed, which was not true. It says that its tasks take turns, and that they don't once it is built.
- **`the awaited result of left is greater than 3` compares the result.** It was read as waiting for `left is greater than 3`, and the refusal told the reader to write what they had written; `+ 1` and `joined to` after it did the same, and so did `the delivery from orders but void is 0`. Only the task, or the channel, is taken now, as `the length of x` takes only `x`, and parentheses around it are no longer needed. A channel worked out on the spot goes in parentheses itself: `the delivery from (left when early, otherwise right)`. Both parsers.
- **A method that uses its own name as a value is told so.** `Return tug * 2.` inside `tug`, where the parameter `turn` was meant, said that `tug` isn't defined and to declare it as a module. It says that `tug` is the function the line is in, and names what it was given. Another method of the same object, used or cast without `one's`, is told to write `cast one's heave`; it was told to declare a module, or a function, by that name. Both checkers. Found by playing the tutorial's lesson on modules.
- **Pulling a module that has fields is refused before the program starts.** A pull has nowhere to give the fields their values, so it was always meant to be refused, but `cufet check` said nothing: interpreted, the program ran as far as the pull and stopped, and compiled, it carried on with every field read as zero. Both checkers refuse it at the pull now, and say to take the fields out or make one with `a new counter { … }`. Three refusals that told a writer to put `with (...)` on a module say `with ()` now. Found while writing the tutorial's lesson on modules.
- **Two objects that are each `as a` the other no longer crash the check.** `Define c as a new counter { … }.` above `Define object base … and as a counter.` and `Define object counter … and as a base.` ended `cufet check` with a stack overflow, since looking for a field went from one to the other and back for ever; with the definitions first, it was refused properly. A type that contains itself is refused before any line is judged now, wherever it is used, so it is also the first thing a program with other mistakes hears about. Both checkers.
- **A position has to be a number.** `item "two" of s`, `item nope of s` with no `nope` anywhere, and `item x of s` with an `x` that might be void all passed the check and stopped the program when it ran. They are refused now, for reading, setting, inserting after and removing at. And `If x is not void, state item x of s.`, which is right, built C that gcc refused; it builds. Both checkers.
- **A check no longer spreads to another variable of the same name.** Inside `If x is a number:`, a loop's own `For each x in names`, a `Define a shadow x as "a".` or a function's own `x` was taken to be a number too, so `x * 2` was accepted on a text. A check belongs to the variable it was made on now, and a new value for the inner one no longer ends the outer one's check. Both checkers.
- **A task of an automatic rabbit no longer trusts a check that a later line undid.** The task runs at the rabbit's `Done.`, so `The x becomes "a".` written after it comes first, and a task that said `State x * 2.` on the strength of an earlier `If x is a number:` was accepted. It is refused now; check inside the task instead. Both checkers.
- **A function called through a value takes a plain value for a union or a voidable, compiled.** A function written inside another, one with no name, or one handed over, that takes `the (number or text) m` or `the voidable number m`, gave C that gcc refused when it was cast on `(1)`. The compiler written in Cufet had it right.
- **A checked variable can be used to work out its own new value.** `If x is a number, the x becomes x * 2.` was refused, with advice to check whether `x` is a number, which the line had just done; the same after `If x is not void`. The check now holds until the new value is worked out. Both checkers.
- **A loop no longer trusts a check that an earlier turn undid.** With `x` a `(number or text)`, checked before a loop as `If x is a number:`, a loop that said `State x * 2.` and then `The x becomes "a".` was accepted: interpreted, its second turn ended the program, and compiled, it printed a number out of memory. A loop that gives a checked variable a value of another kind starts without the check now, so the refusal says to check inside the loop. Both checkers.
- **A check no longer comes back after the same check inside it gave the variable a new value.** Inside `If x is a number:`, a second `If x is a number:` whose arm said `The x becomes "a".` ended only its own check, so `State x * 2.` after it was accepted, and compiled it printed a number out of memory. The new value ends both now. Both checkers.
- **A union in a hole, or with `converted to text`, says to check which kind it is.** `State "{answer}".` with a `(number or text)` listed what can be converted to text, though both of its kinds can. It says what a sum says now: "'answer' could be any of (number or text). Check which it is first: 'If answer is a number:'." So does joining a `(number or fact)` to text. Both checkers.
- **A slip inside a text's hole no longer names the parser's own token.** `State "Row {row of plan}.".` was refused with "expected 'interpolholeclose', but found the word 'of'". A hole now gets the same words as a statement does: "reading a field needs 'the' in front: 'the row of …'", and `{area(4, 5)}` is told how to call a function with `cast`. Anything else missing its `}` says "expected '}'". Both parsers.
- **A place that is not there stops a compiled `Insert` and `Remove`, as it does interpreted.** Compiled, neither looked: `Insert 5 after item 9 of xs.` on three items wrote past the end of the series' memory, and removing from an empty series left it holding -1 items. Now both say what a read says, "There's no item 9 — 'xs' has 3 items". Both compilers. A raise from inside an `Insert` also puts back where the program was allocating; compiled by `cufet build`, a `Try` around the rabbit it happened in went on to use that rabbit's memory after it was let go.
- **`Remove <value>` stops when the series does not hold the value, compiled.** It did nothing and carried on, where the interpreter stops with "Value not found in 'xs'", as its page says. Both compilers.
- **An answer too large for a number is an exception that can be caught.** `79228162514264337593543950335 + 1` ended the program: interpreted with .NET's own error, compiled by leaving with "decimal overflow", and `In case of exception` saw neither. Both now raise "The answer is larger than a number can hold", with the line. So does matrix arithmetic. A range that runs up to the largest number ends there.
- **An item of a catalog, or of a series of voidables, can be set and removed.** `Item 1 of things becomes "three".` and `Remove "two" from things.` were refused on a `catalog of (number or text)`, since the check asked for the element's type exactly. They take what `Insert` takes now. Both checkers.
- **A place past what 32 bits hold is a place that is not there.** `item n of xs` with `n` at 4294967297 gave item 1 compiled, and ended the program with .NET's own error interpreted. The same for setting an item, a record's place, a matrix's row and column, `the characters from … to …`, `the first … characters of`, and a random number's two ends. `the characters from 2 to n of t`, with `n` below 1, gives an empty text compiled too; it gave the rest of `t`.
- **`/` and `%` are right at the edge of what a number holds, compiled.** `10000000000000000000000000 / 1.0000000000000000000000000001` ended the program, and `79228162514264337593543950335 % 0.7` was wrong, since the quotient was rounded before the remainder was taken.
- **A second failure inside `In case of failure:` is told apart from the first.** A line in a handler that can fail itself, as when the `Try`'s own line is copied into it, was refused with "you must handle the failure", which the program had just done for the one before. It says "'dig' can fail here too. This is inside 'In case of failure:', and the 'Try' above it only covers its own lines." now, and the same inside `In case of exception`. Both checkers.
- **A message about `b's items` names it, compiled.** It said "the series".
- **Nested loops deep in a recursion no longer close the page.** In the browser, a program that recursed as far as it could was refused with "ran out of stack" only if there was room for the loops inside its last call, and `sudoku.cufe` had very little to spare. The room left is asked for on the way into each loop too, as it is at each call.
- **An object that holds itself prints, built by the compiler written in Cufet.** It printed without end. It stops at `(…)`, as it does interpreted and with `cufet build`.
- **A message about a series of chases names it.** It said "a series of `<unknown>`"; the same for a series of addresses. Both checkers.
- **A function that changes what it captured builds with the compiler written in Cufet.** `The x becomes "a".` in a function inside another, where `x` is the outer one's, was refused as not built yet, or gave C that gcc refused. Each call starts from its own copy now, as it does interpreted and with `cufet build`.

---

## [0.32.0] — 2026-12-18

### Added

- **A pipe built when the program runs: `run <series of series of text>`.** Each inner series is a program followed by its arguments, and the list runs as a written pipe does: every program at once, by the same rules, as a value or as a statement (`Run stages.`), and `with input` feeds the first. A written pipe fixes its programs in the source, so a program that decides them as it runs, as a shell running a typed line does, could only loop over `run … with input`, one program at a time. `tools/shell.cufe` runs a piped line this way now, so `yes | head -1` finishes there. `with arguments` and `with the terminal` are refused, since the list carries the arguments and a pipe's output goes to its next program. An empty list, or a program with no name, is a `"not-found"` failure when it runs. A list cannot be one stage of a written pipe: refused because nothing has needed it yet, and it may be lifted. Both checkers and both compilers.

### Changed

- **A record made in a rabbit, around a series, a map, a set or a chase made there, may not be kept outside it.** It was copied out whole, and the compiled copy was a different series from the interpreter's (see Fixed). It is refused now, as the series alone is: "this value lives in a shorter-lived region than its destination". So is a record given to a name in the rabbit before it is kept outside. A record or an object a function makes and stores into what it is given leads where its fields lead, so one around what the function was given is accepted, as the model has it; an object of that shape was refused before. One holding a text the function made, or given to a variable first, is still refused when the function is cast in a rabbit on something from outside. *Provisional:* copying the text, and following the variable, would let both through (ROADMAP). No program in the corpus is refused by it (measured 2026-12-11). Two tests kept a set and a chase made in a rabbit in a record outside it; they make the set and the chase outside the rabbit now. Both checkers.
- **A function with no name, or one written inside another, that changes what it captured cannot be handed on as a value.** Like one that stores into what it captured, it may not be put in a series, given a second name with `becomes`, or handed back; it may be held in a name with `Define` and cast by it, or handed straight to a function, unless that function may cast it in a task or keep it ("this function changes 'keep', which it captured, and it is handed to something that may cast it in a task"). Its env was shared wherever it went, into a task too, and a task that cast one from a series changed a series of the thread that made it: a data race, which `check` accepted. A task gets its own copy of it now (see Fixed), and the change would be lost there instead. A factory that hands back a counter it closes over is refused by this as well. Refused with "'g' changes 'keep', which it captured, so it cannot be handed on as a value". No program in the corpus is refused by either part (measured 2026-12-10 and 2026-12-11). Both checkers; SOUNDNESS, section 7.
- **In a rabbit, a row of a table made there may not be kept outside it.** `keep becomes item 1 of rows.`, with `rows` made in the rabbit and `keep` outside, was accepted and the row COPIED out, so the compiled `keep` was a different series from the interpreter's whenever the row had come from outside; the same for an entry of a map. All the checker knows of a row is that it is no deeper than its table, so it is refused now, as a call's result made in a rabbit already is. *Provisional:* a row put in the table from outside is safe to keep and is refused too; no program in the corpus is refused by the rule (measured 2026-12-10), and ROADMAP has what would let it through. Both checkers.
- **A pipe of programs runs them all at once, as a shell does.** `run A | run B` ran each program to its end and handed its whole output to the next, so `yes | head -n 1` never finished and a long pipeline held every stage's output in memory. Now every program starts together and what each writes is handed to the next as it comes, interpreted and compiled, on Linux and Windows. As a value, the record is what it was: the last program's `output`, every program's `errors` in the order the programs are written, and the last nonzero status as `exit-code`. As a statement, the last program's output and every program's errors go out as they are written, instead of after the pipe has finished. When a program ends, one before it that still has output to hand on is stopped, and its status does not count, so `yes | head` reports 0 rather than SIGPIPE's 141. A program that cannot be started fails the pipe: the programs before it never start, and the ones after it are stopped before any input reaches them. The compiler written in Cufet builds pipes the same way.
- **The grammar names a text's `{…}` with the scopes other languages' grammars use**: `meta.embedded.line` and `punctuation.section.embedded`. Nothing changes color with the bundled theme. A theme that colors code inside a string now colors it in Cufet too. The editor reads the code inside `{…}` as code rather than text again, so typing a quote there closes it.
- **The soundness proof covers objects, loops, recursion, failures, function values, failures passed on, maps, tasks with their channels, text, records, objects that hold themselves, a map or a function, maps of other shapes, function values of other shapes, and exceptions.** SOUNDNESS.md's theorem was about series alone, in straight-line code. It now takes in an object whose field leads to a series, an object with two such fields, an object inside an object, a series of objects, and a method that changes the object it is cast on: their rules in section 5, the proof in section 6, the searches in section 7. The model (`docs/soundness/model/`) has them behind the word `boxes`. 800,000 of its programs with objects found no unsafe program the repaired rules accept, and the real checker refused all 3,586 unsafe ones out of 80,000 more. It also takes in `While` and `For each` loops left by `Stop` and `Skip`, a function that calls itself, and a failure caught by a `Try`, each checked to a fixed point (rules B18 to B22), behind the words `loops`, `recursion` and `tries`. 120,000 programs with everything at once found no unsafe program the repaired rules accept, and the real checker refused all 745 unsafe ones out of 40,000 more. The rules a search did not reach are pinned by directed programs in `witnesses.py`. Function values came last (rules B23 to B27, the word `closures`): a function with no name, its env in the arena where it is written, storing into what it captured or what it is given, kept, handed back and handed over. 800,000 programs found no unsafe one B accepts, and the real checker refused all 809 unsafe ones out of 30,000 more. It refuses more safe ones than B does, 36.6% against 16.0%, mostly because it will not keep a function that stores even when it stores only into its argument; section 9 has the measure. Failures that leave a function followed (rules B28 and B29, the word `passing`): passed off out of its rabbits, which are freed, into a caller's `Try`, or replaced by a default with `but on failure`. 800,000 programs found no unsafe one B accepts. The real checker refused 685 of the 701 unsafe ones out of 30,000 more; the 16 it accepted were a bug, fixed (see Fixed). Section 8 had said a rabbit left by passing a failure off is merged down; the compiler frees it. Maps last (rules B30 and B31, the word `maps`): a map whose values are series, stored into by key and read with `but void is`. 800,000 programs found no unsafe one B accepts, and the real checker refused all 2,033 unsafe ones out of 30,000 more. They found a copy the compiled program made of an element read out of a table or a map (see Changed and Fixed). Tasks and channels close it (rules B32 to B34, the word `tasks`): a task started in a rabbit, its captures copied into its own region, its result awaited or sent through a channel and copied where it is received. 800,000 programs found no unsafe one B accepts, the real checker refused all 828 unsafe ones out of 30,000 more, and 1,500 random programs with tasks built under AddressSanitizer read no freed memory. Writing the rules found a hole: a function value a task captured shares what it captured (see Fixed). Text came after (rules B35 and B36, the word `text`): a text is never refused, but copied to where it is stored when it may be deeper. 860,000 programs found no unsafe one B accepts; of 6,300 held to the real tools, the 180 that are safe only by a copy were accepted by `check` and ran the same compiled as interpreted. Nothing else needed closing. Records came last (the word `records`): the model's objects printed as records, held to the real tools. They found a record copied out of its rabbit whole where the interpreter shares its series, and, once that was fixed, a record handed back by a call with no depth recorded at all (see Fixed and Changed). Of 15,000 programs the model called 615 unsafe as written: the real checker now refuses 602, and accepts the other 13 because a copy of a text makes them safe, and they run the same compiled as interpreted. Objects of other shapes after that (rules B37 to B39, the word `shapes`): a node that holds a series of nodes, a pouch that holds a map, and a holder that holds a function. 830,000 programs found no unsafe one B accepts, and of 30,000 held to the real tools, `check` refused 1,451 of the 1,464 unsafe; the other 13 run the same both ways, safe by a copy of a text. Writing it found an object in its own series overflowing the stack when printed, compared or sent (see Fixed). Maps of other shapes followed (rules B40 and B41, the word `mapshapes`): text keys, maps of maps and of objects, a loop over a map, and removing a key. 820,000 programs found no unsafe one B accepts, and of 30,000 held to the real tools, `check` refused 1,886 of the 2,043 unsafe; the other 157 run the same both ways, made safe by a copy. Nothing needed closing. Function values of other shapes after that (rules B42 and B43, the word `fnshapes`): a function value that gives back a series, a function with no name written inside another, and one cast by a function that captured it. 820,000 programs found no unsafe one B accepts, and of 22,000 held to the real tools, `check` refused 654 of the 658 unsafe; the other 4 run the same both ways, made safe by a copy. They found an object with a map field that would not build when nothing makes one (see Fixed). Exceptions came last (rules B44 and B45, the word `exceptions`): raised anywhere, inside a function too, caught by a `Try` that suppresses them or raises them again, and the message stored further out than its `Try`. 820,000 programs found no unsafe one B accepts, and of 22,000 held to the real tools, `check` refused 209 of the 384 unsafe; the other 175 run the same both ways, made safe by a copy of the message. Nothing needed closing. The runtime that forwards, argued in section 9 until now, is proved there over every step it takes with arenas, and checked on every sequence of those steps up to 12 (`arenas.py`). Proving it found a pulled region left open by an early exit, and the regions and handlers held in 64 slots (see Fixed). Section 9 measures what the rules cost for objects: the real checker refuses 13.6% of safe programs with objects, against 7.1% with series alone, and the refusals are of the kinds the core already has.
- **The soundness theorem is proved in Lean.** All of what SOUNDNESS.md proves on paper, for a model of the language: a program the region rules accept never reaches freed memory. The proof is in `docs/soundness/lean/`, with nothing assumed beyond Lean's own axioms, and its checker gives the same verdicts as the Python model on over 200,000 programs. SOUNDNESS.md section 7 says what it does not cover. Writing it found a race `cufet check` accepted (see Fixed).

### Fixed

- **A `Return`, `Stop`, `Skip` or failure passed off from inside a region you pulled no longer leaves its region open, compiled.** A module that says `and region` opens a region as a rabbit does, but `cufet build` did not count it among the regions such an exit leaves, so each one left it on the stack; past 64 of them the next region was written outside the stack. It printed the right answer even 200 times over, so nothing showed it. The compiler written in Cufet counted it already. A compiled program now ends with an internal error, exit status 70, if any region or `Try` handler is still open when it finishes, and the tests that build programs fail on it.
- **A function that calls itself more than 64 deep with a rabbit or a `Try` at each level runs compiled.** The regions and the `Try` handlers were each held in 64 slots with no check, so 300 levels printed 300 interpreted and corrupted memory compiled. Both grow as needed now.
- **An object with a map field builds when the program never makes one.** `Define object pouch with (the map from number to series of number rows).` and nothing that makes a pouch: `check` and the interpreter took it, and `cufet build` died in gcc on an undeclared `cvd_0`. Every declared object has its struct written, but its fields were registered only where its type was used, so a map field met first while the structs were being written registered the voidable its lookup gives too late. Every declared object's fields are registered first now. Found by the soundness model held to the real tools (`docs/soundness/model/against_cufet.py`).
- **Hovering a name in the editor shows its documentation again, at once.** Each hover ran the whole check afresh, which inside a project checks the folder, ten seconds for the compiler written in Cufet. So a hover sat on "Loading…", moving the mouse started more runs on top of it, and most gave up after twenty seconds showing nothing. The colors and the hover now share one run per edit, and a hover is a lookup in it; one that arrives while that run is going waits for it. The VS Code extension.
- **An object put into its own series can be printed, compared, sent and handed to a task.** With `Define object node with (the series of node kids).`, `Insert root into root's kids.` makes a cycle: root's kids hold a copy of root, which leads back to those same kids. `State root`, a channel carrying it and a task that captures it each followed the cycle forever, and both backends died of a stack overflow. Now a series met again inside itself prints as `(…)`, so `State root` prints `node(kids: (node(kids: (…))))`, and a map as `map {…}`. A copy keeps the cycle: the node read back out of what was received leads to what was received. A series reached twice by two routes that do not loop is still copied twice, as before. `is` between two such nodes overflowed as well: two series already being compared, met again inside themselves, are now taken as equal, since nothing on the way told them apart and what is left is the same comparison again. So two nodes each put into their own kids are the same. Interpreter and compiler. Found while modeling an object that holds itself (`docs/soundness/model/`, the word `shapes`).
- **A function can give back a record written out in its `Bind` and fail.** `Bind record with (the series of number items) or failure to made:` was refused with "expected 'to', but found the word 'or'": the record's shape was read as the whole return type, so the `or failure` any other return type may carry was never looked for. Both parsers. Found by `docs/soundness/model/against_cufet.py`, whose programs write one.
- **A record or an object made in a rabbit lives where the series in it live.** A record kept outside its rabbit was copied out whole, the series in it too, so the compiled program no longer shared a series the interpreter shares: `Insert a record with (the items outer) into keep.` in a rabbit, then `Insert 7 into outer.` after it, showed `(7)` interpreted and `()` compiled. A series made in the rabbit split the same way, and so did a record a function made and stored into what it was given. An object around a series from outside was refused, though nothing in it ends with the rabbit. Now a record or an object written out is as deep as the containers in its fields. One around a series from outside is kept with no copy, sharing it, and a text in it is still copied out. One around a series made in the rabbit is refused (see Changed). A record that holds a container has its depth recorded now wherever a series' is: what a call, a method or a getter hands back, and a field read out of a record, which lives no deeper than the record. It had none, and only the whole copy kept a record handed back by a call in a rabbit from reading freed memory once kept outside it. Both checkers and both compilers. Found by holding the model's programs, printed with records (the word `records`), to the real tools.
- **A task gets its own copy of a function value it captured, and of what that function captured.** A function value crossed into a task as itself, its env shared with the thread that made it. So a lambda that inserted a series it made into a series from the rabbit, cast by a task, left that series pointing into the task's region, gone when the task ended: `check` accepted it, and the compiled program read freed memory under AddressSanitizer. One that only READ a series its rabbit went on changing gave two answers from one program, compiled, by which thread ran first (`6` or `1799970006` over five runs, 2026-12-17). Now the function and what it captured are copied when the task starts, as everything else a task captures is, in both backends, and it reads what was there then. As with any capture, a change would be lost in the copy, so a task may not use a function it captured that changes what that function captured: "this task uses 'g', a function that changes 'keep' from outside the task", whether it changes it by its own hand, through a function it casts, through a second name, or through a function written with `Bind` inside another. One that gives back what it captured is fine: the task is handed its own copy. Both checkers; the soundness model and the Lean proof copy it too. Found by the model of tasks (`docs/soundness/model/`, the word `tasks`), and while writing the proof in Lean.
- **An element of a table from outside a rabbit, kept outside, is the very series.** Inside a rabbit, `v becomes item 1 of rows.`, `Insert item 1 of rows into keep.` and a map's entry stored the same way, with everything outside, were copied by the compiled program, which then showed `()` where the interpreter showed `(5)` after the row was added to. An element now counts as from no deeper than what it is read out of. Both checkers; found by the model's maps (`docs/soundness/model/`, the word `maps`).
- **A value kept outside its rabbit through `but on failure`, `or pass the failure off`, `but void is` or `when … otherwise` is judged as the value itself.** Inside a rabbit, `v becomes cast f on (w).` with `v` outside and `w` inside is refused, and so is `v becomes w.`, but each passed when wrapped: `v becomes (cast f on (w) but on failure v).`, `v becomes w when chance, otherwise v.`. Two blind spots met there. A call of a function that may fail had no depth recorded at all, since `series of number or failure` is no reference type; and the wrapper was taken for a value made where it stands, which a store copies. The compiler copied it and the interpreter shared it, so a later `Insert 7 into w.` showed in `v` interpreted and not compiled. Now a wrapper is as deep as its deeper side, and the depth of a fallible call is that of what it gives when it works. The same blind spot copied a wrapper of values that all live OUTSIDE the rabbit, so the compiled `v` was a copy where the interpreter's was the very series: it is not copied now. And `Return a failure "…"` no longer counts as something a function makes and hands back, which made every function that may fail look as though its result lived where it was cast. Both checkers. Found by `docs/soundness/model/against_cufet.py` with the new word `passing`; four `escape-*` fixtures and two `*-legal` ones join `tests/fixtures/soundness/`.
- **A function with no name runs where it is cast, not where it is written.** Its body was checked as though a `Try`, a `but on failure` or an `In case of exception` around where it was written were around it, and the parser let `Stop.` and `Skip.` in it leave a loop around it. So a call that may fail was accepted bare in such a function, and escaped unhandled when the function was cast after the `Try`, and `cufet build` wrote C that jumped to the `Try`'s handler from another C function and did not compile; `Stop.` became a `break` outside any loop; and `but on failure` in the function's own handler was refused as though the value were unwrapped already. Now its body starts outside every `Try` and loop. Both checkers and both parsers. Found while writing the model's generator for `passing`.
- **`the delivery` and `the entry` without the rest of their phrase say what is missing.** `State the delivery.` was told "'delivery' isn't defined" and advised to define it, as `a channel` without `of` was until 0.31.0. Each word means something only in its phrase: `the delivery from <channel>` and `the entry for <key> in <map>`. Now `a delivery needs the channel it comes from` and `an entry needs a key and a map`, each showing the phrase written out. A program's own variable of either name is untouched. Both checkers.
- **A function can read a constant of a book's type that is defined further down.** A function may read a `permanently` constant written after it, but not when the constant held a `chase` or a `set`, directly or in an object: the function was told the constant "isn't defined". The constants a function can see are gathered before any block is checked, outside every `Pull`, where a book's types are not in scope, so such a constant was passed over. Now each is gathered with its pull's book types in scope. Both checkers. Found by `docs/soundness/model/fuzz_cufet.py`, which had also fallen behind the language: it wrote into `permanently` constants, refused since 0.31.0, and declared methods inside methods. It no longer does, and four programs in five it makes now reach the compiler, where before it was one in two.

## [0.31.0] — 2026-12-07

### Changed

- **A function that takes an interface is called, never held as a value.** `Define h as hello.`, where `hello` takes a `greeter`, passed `check` and ran, and `cufet build` refused it; a function with no name taking one crashed the compiler. Both checkers refuse it now, wherever the name is read without being cast (kept, passed on, listed), and for a function with no name. An interface is a parameter type only: to hold values of more than one type, take a union of them and `Judge` it.
- **`cufet check` warns of an `If` arm that can never run.** `If n is a text:` on a number, `If n is not a number:` on one, or either side of an `and`: legal, and the arm is never entered, so it is advice and the program still runs. Said from what the name is declared to hold, so a test on an interface parameter, which differs in each copy, is not warned about. It is the checker's first warning of its own; both checkers give it.
- **Passing an interface parameter on says so.** It is refused, as before, but the refusal read "must satisfy the 'greeter' interface, but you passed a greeter". It says now that an interface parameter cannot be passed on, and to pass the object itself.
- **An object that holds its own type is refused by `cufet check`.** `Define object node with (the text label, the voidable node next).` ran interpreted and was refused by `cufet build`, since a value of it would have no fixed size; REFERENCE called the difference deliberate. Both checkers refuse it now, directly or through a `voidable`, a record, a catalog case, another object or an embedding, so the program gets one answer. Through a series, a map, a set, a channel or a function it is allowed, which is how a tree is written. Nothing in the repository relied on the interpreter's half.
- **A task's name is used only to wait for it, and a named task gives back no function — for now.** `State job.` printed `Cufet.Interpreter.Interpreter+TaskHandle`, and a task's name could be compared, kept under a second name or put in a series; a named task could give back a function. The interpreter ran all of it and `cufet build` refused it. Both checkers refuse it now, so a program gets one answer. ⚠ This is not a principle: every one of the 155 programs in the repository that names a task uses the name only in `the awaited result of`, and nothing gives a function back, so the smallest rule was taken. Either may be lifted when someone needs it.
- **A task may change the current directory, and `cufet check` warns that it races.** `cufet build` alone refused `The current directory becomes …` inside a task, while `check` and the interpreter allowed it, and the same change inside a function the task called got past the refusal. The same race after a rabbit has started a task was only ever warned. Now every backend allows it, and the warning covers a change inside a task as well as one after a task starts. A change inside a function a task calls is not warned: the check does not follow calls.
- **A record's or an object's position held in a name has a type, and a change to one is checked.** `item n of car` had no type the checker could name: `State` printed it and nothing else could use it, and `cufet build` refused it. `The item n of car becomes "b".` was not checked at all, and put a text into a number field. Now the read has the type every positional field has, or their union when they differ, and a change must fit every positional field or it is refused. Both compile.
- **`permanently` freezes what a name holds, not only the name.** Inserting into a permanent series, setting an item, an entry, a field or a matrix cell of one, and every other write rooted at it are refused, at any depth. A `permanently` field freezes what it holds the same way. Handed on, to another name, a function, a `Return`, an `Insert` or a loop, a permanent value is a copy that can change; one only looked at, as `item 1 of suits` or `the number of suits`, is not copied. A program that wrote into a permanent value copies it first (`Define mine as suits.`), or defines it without `permanently`. The tests that pinned the old meaning were rewritten.
- **A method that changes `one` can't be cast on something permanent.** It would run on a copy and lose the change. A method changes `one` when its body writes into what `one` holds, hands it to a call, or casts a method of its own type on `one` that does; nothing further away is followed. A method that hands `one`'s contents to a helper which only reads them is refused too, and the refusal says it "may change" it: refused because nothing has needed more yet, and it may be lifted.
- **A stash can't be permanent, for now.** `unbury` moves a stash on, so a frozen one could never be read. Refused because nothing has needed it yet; it may be lifted.

### Fixed

- **`a channel` without `of` says the type is missing.** `Define c as a channel.` was told "'channel' isn't defined" and advised `Define channel as <value>.`, since `channel` is a word only in `a channel of <type>`. It now says *a channel needs the type it carries* and shows `a channel of number`. A program's own variable called `channel` is untouched. Both checkers.
- **`is a` on a voidable union answers from what it holds.** `Define the voidable (number or text) v as "hi".` answered `false` to `v is a text`, and to every other case, on both backends; so did a lookup in a map or an atlas whose values are a union. The compiler written in Cufet also answered `false` to `is a number` on a plain `voidable number` holding one.
- **A set refuses `Insert … into the start of`.** It was accepted and the value went on the end, as if `the start of` had not been written; `Insert … after` a set was already refused.
- **A getter that can fail is refused.** One declared `number or failure` was accepted, and `State k's half.` printed `<failure>` with nothing handling it, where the same read of a fallible call is refused. A getter is read like a field, so it has nowhere to handle a failure: make it a method.
- **A book's type means the type only inside its pull, wherever it is written.** Only building a value was refused outside the pull: written as a type, `the matrix m` as a parameter, a `matrix` field, `a map from text to chase`, `voidable set of text`, `a series of step` and `the series of step plan` all checked clean with no pull anywhere, and so did a type test, `is a matrix` or a judgment's `A matrix` arm. The program as written is now walked once checking is done, knowing which `Pull` each type sits in; a type the program declares itself, such as its own `object step`, is its own. A blueprint's `Bind series of step to blueprint:` inside the pull still checks, now that a pulled book's types are known before signatures are gathered.
- **Two tasks inserting into a permanent series lost inserts, compiled.** Every function may read a permanent value, and `permanently` fixed only the name, so a function could insert into a permanent series. With two tasks doing that, `cufet build` kept 1,752 to 1,970 of 2,000 inserts over 15 runs, and the interpreter kept all of them. What a permanent value holds is frozen now (see Changed).
- **A permanent field's contents could change through another name.** Only a write into the field was refused: after `Define mine as b's items.`, inserting into `mine`, or passing `b's items` to a function that inserted, changed the permanent field. What a permanent field holds moves on as a copy now, as a permanent name's does.
- **A method that gives back one of its series no longer hands out a permanent object's own.** `Define xs as cast t's items-of on ().` and then `Insert 9 into xs.` changed a permanent `t` on both backends: C#'s checker took the object a method is cast on as read in place. The checker written in Cufet already copied it.
- **An object with a `series of series` field compiles with the compiler written in Cufet.** gcc refused the C: the object's writer called the series' writer before it was declared.
- **`is not a (A or B)` narrows, and so does the `Otherwise` of `is a (A or B)`.** Ruling out several cases at once left the variable as wide as it was, so in `If v is not a (number or text):` a `(number or text or fact)` was still not a fact. Both checkers now take away every case the test names.
- **A voidable goes into a union that has a `void` case.** `Insert (the entry for "x" in ages) into items.` was refused when `items` holds `(number or text or void)` and the entry is a `voidable (number or text)`, though every value it can be is one `items` holds. It is accepted, and compiles.
- **Two refusals say what they mean.** A judgment over a catalog made without its types, with no `Otherwise`, said it "does not cover open union"; it now says it has no `Otherwise`, because such a catalog can hold a value of any type. And "'box' has no positional fields." was said twice, once as the problem and again as the fix; the fix now says to access, or set, its fields by name.
- **A channel made outside a rabbit compiles.** One made at the top of a program, used by a rabbit's tasks and read after its `Done.`, one shared by two rabbits, one made in a function, and one a function gives back passed `check` and ran, and `cufet build` refused every one, because a rabbit was what freed a channel. A channel now lasts as long as a series made in the same place, and is freed when that memory is.
- **`void` held as a value compiles.** `Define x as void.`, a `channel of void` used to signal another task, a `map from text to void` and a generic filled with `void` passed `check` and ran, and `cufet build` refused every one. As the interpreter holds it, a voidable `void` is always `void`: a delivered `void` reads the same as a closed channel, and a map entry that is there the same as one that is not.
- **A generic object written inside a rabbit, a function or an `If` compiles.** `Define object holder of element with (the element held).` in a block passed `check` and ran, and gcc refused the C: the definition was left in the program with its blank, so the compiler wrote a struct whose field had the type `element`.
- **A consumer loop in a function that is never a pipe stage compiles.** `For each n from input, …` in a function used in no pipe, and never read as a value, passed `check` and ran, and the compiler guessed that it reads numbers, so gcc refused a body that used `n` as a text. It now compiles as the stop the interpreter gives when such a loop is reached.
- **A preamble gcc refuses is reported as your C.** An axiom with no result is pasted into the program as written, and when gcc refused it the message said it was a bug in the Cufet compiler. It now says gcc rejected the foreign source, as it already did for an axiom with a result.
- **A task can read a function value it captured, compiled.** A named function, a closure, a series, map or record of them, or an object's function field, read inside a task, passed `check` and ran, and `cufet build` refused it with "a channel of 'function' is not supported", in a program with no channel. The function value is handed to the task as it is, as the interpreter hands it. A named task that gives a function back is refused by `cufet check`, below.
- **A task that names a function as a value compiles.** `Define f as dbl.` inside a task body was written ahead of the code it reads, and gcc refused the C.
- **A function that takes an interface compiles wherever it is written.** One inside another function, a function with no name, a rabbit's block, a task or a `Pull a book` block passed `check` and ran, and `cufet build` crashed on it; only a top-level one was compiled. Each is copied for each kind of object it is called with, as a top-level one is, and one that reads names around it still sees them, in every copy. It can call itself with another kind of object.
- **An `If` arm that cannot be entered no longer stops a build.** `If g is a cat:`, in the copy of a function made for a dog, `If n is a text:` on a number, or `If v is a fact:` on a `(number or text)`, read the name as a type it cannot have, and `cufet build` stopped with "internal: … cannot be reached in C". The arm's body is left out of the C; its condition still runs.
- **A function in a `Pull a book` block can read what is around it, compiled.** One inside another function that read that function's parameter, or a name the block defined, passed `check` and ran, and `cufet build` refused it: "closures are not yet supported". It is a closure now, as a function written inside another function is; so is one that calls it. One that reads nothing around it is still compiled as an ordinary function.
- **Four things a catalog does compile now.** Each passed `check` and ran, and `cufet build` refused it: `x is a (text or fact)`, which is true when any listed type matches; a `Judge` over an open catalog; a closed union's value stored into a catalog with more cases, or into an open one, which is given that catalog's own numbering of its cases; and a type `Judge` over a plain value, such as a number, whose arm is chosen when the program is compiled.
- **A test of what a value is never makes its type wider.** `If n is a (number or text):` on a number narrowed `n` to the whole list, so `n + 1` inside was refused; it stays a number now. A narrowing keeps the part of what the name held that the test lets through, in an `If`, either side of an `and`, and a `Judge` arm: `If v is a (text or fact or bits):` over a `(number or text or fact)` leaves `v` a `(text or fact)`. Both checkers.
- **`1 is a (number or text)` is true.** When the value's declared type was not a union, the interpreter compared that type with the whole list and answered false. The compiled program answers true, and the two now agree.
- **Six refusals no longer send you the wrong way.** `Define a as 1.` blamed `as`; it says now that `a` is an article and there is no name. A function parameter with no name (`the number function given (the number)`) blamed `given`; it says the name goes between `function` and `given`. A Judge arm whose text has a `{…}` hole said "expected a type"; it says an arm's text is written out in full. `Define y as 2.` in an object's body talked about types and modules; it says a value the object keeps is a field. An object named `math` was told to `Pull math.`, which is itself refused; it is told `Pull a book on math.`. A `run` stage piped into a function stage was called "a record … as a pipe stage"; it says a pipe is all function stages or all `run` stages. Both front ends.
- **Three more refusals say what happened.** A name alone on a line (`hops.`) was always told `To run 'hops', write 'Cast hops.'`, even when `hops` is a number; it gives both readings now, to run it or to show it. A period or colon missing after a text that runs across lines was reported at the line the text opened on; it is reported where the text ends. `Hops is 2.` and `Hops = 2.` were told `'Hops' isn't a word Cufet knows`; they are told the name starts with a lowercase letter and the word that changes it is `becomes`. A line like `Hops is 2, state "two".`, probably a forgotten `If`, keeps the old message. Both front ends.
- **A foreign address can no longer be kept past the rabbit it was got in.** An axiom gives back a `voidable address`, and the wrapper took it past the rule that refuses an address outliving its rabbit, so one stored into a series or a name made in an outer rabbit was accepted. With `and free it with`, the inner rabbit's `Done.` freed it and the outer one then read freed memory: the interpreter printed garbage. It is refused now, in both checkers. Found while testing GRAMMAR's claims, by hand.
- **`has a key for` asks a map, and nothing else.** Anything was accepted: a set answered membership by accident, and a number was refused only when the line ran. A set is asked `has <value>`, and the refusal says so.
- **Two methods of one name in one object are refused**, as a method and an `unto` one of the same name already were. They were accepted with nothing said, and the interpreter ran the first.
- **A plain object hands out all its methods, and a region module does too.** What an interface declares limits what a MODULE hands out; it limited every object that declared one, so `x's m` was refused where `cast m on (x)` was not, and a module declared `and region` handed out nothing at all, since `region` counted as an interface with no methods.
- **An open atlas compiles.** `Define m as an atlas.` with any entry in it was refused by gcc (`unknown type name 'cun_open'`): a lookup's voidable holds the open union by value, and its struct was emitted before the union's. An open catalog was spared only because a series holds a pointer. Found while checking ROADMAP.
- **A file statement is handled, or refused, as `Run X.` is.** `Write` and `Append … to the file`, `Make the directory`, `Remove the file` and `Remove the directory`, `With the file … open`, and `The current directory becomes …` passed the checker outside any `Try`, and a failure escaped when the line ran, though file reads and `Run X.` were already refused there. They came before `run` and were never brought in line. Each now has to be inside a `Try`. Both checkers. `examples/algorithms/wordfreq.cufe` opened its file outside one, and now handles the failure; README's and REFERENCE's examples do the same.
- **A set is made only where `Pull a book on collections.` is in scope**, as a matrix and a chase are. BOOKS said so from the start, and nothing checked it: `a set of T` was accepted anywhere. Both checkers. `examples/algorithms/dijkstra.cufe` made one outside the pull, and now pulls the book around the function that does.
- **A map or a set changed in the last pass of a loop over it stops the program**, as a series does. Only the start of each pass was checked, so a change in the last pass, or the only one, went unseen, interpreted and compiled alike.
- **A record or an object is copied at every place it is stored, interpreted as well as compiled.** In seven places the interpreter shared it, so a change through one name reached the other, while a compiled program copied and left it alone: the variable of a `For each` (over a series, a catalog, a set, and a map's keys and values), a `Judge`'s `it`, a field or a position set with `becomes` (`The q of r becomes u.`), an argument to a method, the value handed to a setter, and either operand of an overload. Over a set or a map, changing the loop's variable also lost the entry it came from. A series or a map is shared in each of these, as before.
- **A type nobody defined is refused where a value is tested for it.** `x is a nubmer` was accepted and never true, and so was a `Judge` arm naming it, so the branch could not run and nothing said so. It is refused like any other undefined type, with its line. Wherever a type is undefined, the nearest one within two edits is suggested: `Did you mean 'number'?` Both checkers.
- **`Bind … unto` inside a function, a rabbit or a task compiles.** A method belongs to its type wherever it is written; interpreted it did, and the compiler refused it with `'n' can't be read from a number`. Both compilers. A local function of the same name is no longer replaced by it when interpreted, and a method reading a name of the function around it is told so, where it said the name was a top-level value.
- **A `permanently` constant no longer reaches freed memory.** Every function may read a constant, and nothing asked whether it was still there. A series defined `permanently` in a rabbit and read by a function after the rabbit's `Done.` was freed memory in a compiled program, which printed whatever was in it and exited 0; interpreted, the program stopped with `'k' isn't defined`. Now a rabbit's constant belongs to the program, as GRAMMAR has said it does, and its value lives as long: made there, or copied there when it is built from the rabbit's text. The program reads it after the block too, and a second constant of its name is refused in any block, as two at the top of the file are. One that is something the rabbit holds (`Define k as xs permanently.`) cannot move, so it stays its block's own and a function reading it is refused. Present in every version back to 0.20.0 at least. Both checkers, both compilers, the interpreter.
- **A `Return` whose value raises inside a `Try` reaches that `Try`'s handler, compiled.** The handler was closed before the value was worked out, so `Return item 1 of empty.` in a `Try` ended the program, where interpreted it was caught. A value is now worked out before anything it leaves is closed or unmade.
- **A function given with `a function …` compiles whatever its `Return`s name.** The compiler worked out what it gives back by itself, and typed as a number a loop's name, a judgment's `it`, and a name defined in a `Try`, a rabbit or a `Pull`, so gcc refused it, or the compiler did (`'value' can't be read from a number`). The checker's answer is used now. The same for a task.
- **Three more shapes compile**: a task in a method that reads `one`; and, in a function inside a `Pull a book` block, a named task, a named rabbit and a `Pull` of its own, each refused as a capture of the block.
- **A task may ask a name it captured which value to pass on**: `cast f on (a when flag, otherwise b)` was refused as a task changing `flag`. Both checkers.
- **A store reached through a cast no longer reads freed memory.** The region rules judged a store written out in a body, and a store a called function makes was judged by where each name was made, not by what it named. 136 small programs the checker accepted read freed memory when compiled, from seven places: a value with no name (`xs sorted`, an item, a `when`) handed to a function that keeps it; a second name for an outer series handed to one that stores into it; an outer series reached through a record, a voidable, a union or a series a function wraps its parameter in; text stored through a second name, copied to where the name was made rather than where the series is; a function with no name storing into a second name it captured; a function that captured something kept through a second name or a call; and a `permanently` series a function stores into or hands back. Each is refused now, or, for text, copied to where the series really is. A function that captures nothing may be kept anywhere, and is no longer refused by the compiler. Both checkers; 514 programs under AddressSanitizer, none reading freed memory. Found by the random programs (`fuzz_cufet.py`) and then by hand. One line of the checker written in Cufet was refused: it copied a tree but handed each leaf back as it was, so the copy shared the leaf with the original. It copies every node now.
- **An object type nobody makes, with a series or map field used nowhere else, compiles.** gcc refused it with `unknown type name 'cser_3'`. Present in 0.30.0.
- **A `permanently` constant in a rabbit whose value casts a function bound in that rabbit compiles.** The compiler said `'bag' has no method 'h3'`.
- **A chase and a set keep to the region rules a series keeps to.** Neither type was named in them, so nothing was refused and nothing was copied, and a compiled program read freed memory: a chase grown inside a rabbit (its buffer moved into the rabbit), a rabbit's chase or set given to an outer name or kept in one, text inserted into an outer set, and the text a `For each` over a rabbit's set or chase gives, stored outside. A chase grows in the region it was made in now; the rest are refused or copied as they are for a series. Present in every version back to 0.20.0 at least. Nothing in the repository is refused by it. Both checkers, both compilers.
- **A set inside a series, a map, an object, a record or a voidable compiles.** gcc refused it. A chase or a set can be sent through a channel, captured by a task, or handed back by one; interpreted, a chase was shared with the receiver and a set arrived as a map. `is a set of number` and `is a chase` were always false interpreted.
- **A constant read before its line has run stops the program, compiled as well as interpreted.** A function called above `Define k as … permanently.` read a zero, `(null)`, or crashed on a series that was not there. Both now stop with `'k' has no value yet on line 3. Line 2 gives it one, and that line hasn't run.` The same for a lambda named at the top of the file and cast too soon. A function made too soon stops where it is made, since it takes the constant along.
- **A function bound in a rabbit's block compiles wherever it is cast**: after the block, before it, from another function or another rabbit. The checker and the interpreter made it a free function, as GRAMMAR says, and the compiler left it a local of the block.
- **A function reading a constant of its rabbit or its `Pull a book` block can be cast after the block, interpreted.** It stopped with `'k' isn't defined`. So can a method, a getter or a setter written in a `Pull a book` block and using the book, which stopped with `'math' isn't defined`.
- **A method that uses a function of the block it is written in is refused.** It checked clean and never compiled; interpreted it worked only where that function happened to be in reach. A method belongs to its type and takes nothing of the block along, so it is told to have the function passed in or kept in a field. Functions still capture. A method also no longer reaches a local function of whoever casts it, interpreted. Both checkers.
- **A function bound inside a lambda or a task no longer decides what that gives back.** `Define g as a function given (the number q): Bind number to h: …` was refused at its own `Return`, as "declared void". Both checkers.
- **A method called on the result of a call changes only that result, interpreted as well as compiled.** `Cast (cast h's inside)'s poke.` changed the object `h` still held when interpreted. The same for a getter's result, a `when`, a `but void is`, a field set in any of these, and a getter that changes its own object. A method called on `the value of pair` in a `For each` changes the pair's value; the compiled program changed a copy of it.
- **`the <field> of <call>` makes the call once.** The interpreter made it twice, so a function that printed printed twice.
- **Two shapes compile that gcc used to refuse**: a method called on, or a field set in, an item of a series a call hands back; and a field set in a call's result.
- **The compiler written in Cufet** sets a field reached through an item, a pair or a call, reaches the object itself when a method is called on `the <field> of <object>`, and lets a getter change the object it reads.
- **`becomes` on a name nothing has given is refused before the program starts.** `The hosp becomes hops + 1.` with no `hosp` used to check clean; the program ran every line above it and stopped there. Reading an unknown name has been refused for a long time, and changing one now is too, in both checkers, with the nearest name suggested ("Did you mean 'hops'?"). Found while writing the tutorial's lesson on `becomes`.
- **A line without its period is reported at that line.** Cufet used to name the line where it noticed, which is the next line with anything on it: `State "Hi"` followed by two blank lines was refused at line 4, with `expected '.', got State "State"`. Now it is `Line 1, column 7: this line needs a period at the end. Cufet read on into line 4 looking for it.`, and at the end of a file, `… The file ended before one came.` The place is where the line's last word starts. A word too many on one line (`State 2 3.`) keeps the old message, since there the extra word is the mistake. Both parsers. Found by the tutorial's play-tests, where it was the commonest slip.
- **A word with a capital is told what it probably is.** Every such word that is no keyword got `identifier 'X' must start with a lowercase letter`, whether it was a misspelled first word (`Stat "Hello".`), words left out of quote marks (`State Hello.`), or a name with a capital (`Define Total as 1.`); neither of the first two writers had written an identifier. The word before it now decides:
  - A line's first word: `'Stat' isn't a word Cufet knows to start a line with. Did you mean 'State'?` The suggestion comes only when the word has four letters or more and is one letter off a statement's word; two letters off would answer `Say` with 'Set'.
  - Where a name belongs (after `Define`, `the`, or `to`; before `becomes`; or leading a line before `'s`): `names start with a lowercase letter: write 'total'.`
  - Anywhere else: `'Hello' starts with a capital letter, so it can't be a name. If these are words to say, put them in quote marks. If it's a name, write 'hello'.`

  Both lexers. A lexer message ending in a question no longer gets a full stop after it.
- **A missing closing quote is reported where the quote went missing.** Quoted text may run across lines, so text left open pairs with the next line's opening quote and every quote after is out of step. `State "Hello.` followed by `State "Bye".` was refused at line 2 for `'Bye'` needing quote marks, which it has; with four lines, at the end of the file, as `unterminated string literal`. Now a text that never closes is reported at the first quoted text that ran past the end of its line (`this text runs on past the end of its line. Is its closing quote mark missing?`), or at its own opening quote (`this text never ends. …`). Any other lexer refusal on the line where run-on text ended is reported the same way; a text run across lines on purpose leaves a mistake on a later line alone. Measured first: 2 of about 11,500 quoted texts in the repository run across a line on purpose. Both lexers.
- **A name written with a space in it says so.** In a `Define`, `Define my answer as 7.` is the typed form (`Define number answer as 7.`) with a type nobody defined, and was refused with `'my' is not a defined type`, with no line at all. It now says there's no type called 'my', on which line, that a name can't have a space in it, and both ways out: `'my-answer'`, or check the type's spelling. Anywhere else, `State big answer.` got `expected '.', got Identifier "answer"` and `Define my number as 7.` got `expected As, got NumberKw "number"`; now both say `'big answer' is two names side by side. A name can't have a space in it; if it's one name, write it with a dash: 'big-answer'.` A keyword counts as the second word only when the wanted word follows it, so `The hops is hops + 1.` keeps its own message. Both checkers, both parsers.
- **`is` or `as` where `becomes` belonged says to swap the word.** `The hops is hops + 1.` got `expected Becomes, got Is "is"`; now `'is' asks a question, it doesn't change anything. To give this a new value, write 'becomes' instead of 'is'.`, at the `is`. `as` gets its own: `'as' belongs to 'Define', which makes a new name. …`. One check covers every way of changing a value (a name, a field, `the … of …`, an item). An inline void body holding such an expression keeps the message about inline bodies. Both parsers.
- **An `If` question with neither a comma nor a colon is told both choices.** `If hops is greater than 3 state "Rest!".` got `expected ':', got State "state"`, the one choice that player did not want. Now `Cufet needs a comma or a colon before 'state': a comma for one instruction on this line, or a colon to start a block that ends with 'Done.'.` With nothing more on the line, it names that line, not the block's first line below: `this line needs a colon at the end, to start its block. Cufet read on into line 3 looking for it.` `then` is told `Cufet doesn't use 'then': write a comma where it is.` The same for `Otherwise` and `Otherwise if`, and for a `Judge` arm, which shares the rule. Both parsers.
- **Another language's `else` is told Cufet's word.** `Else, state "Go".` was told only that Cufet didn't know the word; now `… Cufet says 'Otherwise'.`, and `Elif`, `Elsif` and `ElseIf` are told `'Otherwise if'`. A lowercase `else` is an ordinary name, so the parser says the same only once the line is refused anyway; `else becomes 3.` still works. Both lexers, both parsers.
- **An `Otherwise` no `If` took says what it needs.** It got `expected statement keyword, got Otherwise "Otherwise"`; now `'Otherwise' has to come straight after an 'If' (after its 'Done.', in the block form), with nothing in between. Is something between them, or is the 'If' missing?` It does not name an `If`: telling which one was meant would take tracking them through nested blocks, and a wrong line is worse than none. Both parsers.
- **The parser's general refusal speaks in a reader's words, not its own.** `expected X, got Kind "lexeme"` named token kinds on both sides: `expected As, got NumberKw "number"`, `expected expression, got Eof ""`, `expected RBrace`. Now `expected 'as', but found the word 'number'.`, `expected a value, but the file ended.`, `expected '}'`, and so on: what was found is the file ending, a name, a number, a text, a word or a mark; what was wanted is a keyword as written, in quotes. Measured first by breaking the example programs 1,072 ways, half of them by cutting the file short: 699 of the 1,040 refusals came through this one template. Both parsers. The broken-programs parity test now fails if a refusal names a token kind again, so the roadmap's periodic audit runs on every build.
- **Nine hand-written refusals that the general one garbled, or that named the machinery.** A type wanted: `expected a type, like 'number', 'text', 'fact', 'series of …', or one you defined`. An unnamed field after named ones (it was told to move the wrong ones): `… move this one before them.` An empty block, which was called a loop body even in an `If`: `expected at least one instruction inside this block`. A stray character, the one refusal with no `Line N, column N:` in front: `Cufet doesn't know the character "#" here.` A `[`, `<<` or `/*` left open: `this '[' never closes: a ']' is missing.` Something that isn't a definition in an object's body, a `with` that isn't a default, `run … with` something else, and a call given too many or too few values (`'step' takes 0 values, but was given 1`). Both lexers, parsers and checkers.
- **A hole left open is reported at its `{`.** `State "Hi {name".` got `unterminated interpolation` at the end of the file, or was told its closing quote was missing, which it is not: the hole is still open, so that quote reads as the start of a text inside it. Now `this '{' never closes: a '}' is missing.` Both lexers.
- **A position or a count asked of something that is not a series is refused before the program runs.** `item 1 of 5`, `the first of` a text, `the last of` a map, `the number of` a fact: all checked clean and died when they ran, with `Expected a series on line N.`, and `the number of 5` made `cufet build` write C that gcc rejects. Now `5 is a number, not a series`, with the form that fits a text, a map, a set or a matrix. One that might be void, or a union that could be a series, has to be checked first, as REFERENCE says; the compiler refused those already. Both checkers. Found auditing the checker's messages.
- **The checker's messages, audited.** An undefined type gave no line, and now gives where its statement or definition starts, to an editor too. `For each` over a number said it "holds numbers"; inserting into one advised `Add ... to`, a form renamed long ago. A `when` that is not a fact and two refusals about `run` in a pipe had neither a line nor the usual shape. A maker is no longer called a constructor, nothing counts `field(s)`, and an unclosed hole before a character Cufet does not know (`"Hi {name!".`) is blamed on the hole. Both checkers, both lexers.
- **An item of an interface value is refused**, as a named field of one already was: one line could give a number for one object and a text for the next, and an object with no positions died when it ran and would not build. Narrow it first (`If x is a pair`). Both checkers.
- **The rest of the tutorial's list of terse refusals says what to write.** Each was found writing or play-testing the tutorial; all are in both parsers, the first in both checkers:
  - A function of the program's own called without `cast` (`State double on (3).`) was told about "source with holes" and C; now `'double' is a function, and a function runs with 'cast'`, with `To run 'double', write 'cast double on (…)'.` An axiom is still told about filling. A bare `greet.` is told `To run 'greet', write 'Cast greet.'`
  - `is greater 3`: `'greater' needs 'than' after it: 'is greater than 3'.` (`less` too); and `If hops greater than 3`: `'is' is missing before 'greater'`.
  - A `Repeat` closed with `Done.`: `a 'Repeat' block ends with 'Until' and a question, not 'Done.'`.
  - `If x, "Rest!".`: `"Rest!" on its own doesn't do anything: to give it back, write 'return "Rest!"'; to show it, 'state "Rest!"'.` (a number too).
  - `If hops is 5, then state …`: `Cufet doesn't use 'then': the comma before it is enough.`
  - A colon left off the end of a block's line (`Try to`, `For each … repeat`, a `Bind`) names that line, as a period does; `While … repeat:` with no comma is told `Cufet needs a comma before 'repeat'`.
  - A `While` or a `Bind` left open was shown a stock example — `For each`'s one-line form, or a `double` or `greet` — whatever was being written. It now names the loop or the function: `'While …, <one instruction>.'`, `'Bind … to triple …, <the value>.'`.

## [0.30.0] — 2026-11-20

### Added

- **C source can be filled and handed back as text.** Resultless C source may take parameters now, and each `the <name>` in it is a hole. `eq-function on (…)` WITHOUT `cast` fills the holes and keeps the result unrun; `converted to text` gives its text. A hole takes complete C source of the same language (`the c-language axiom test`), a TERM (`the term type-c`, a text refused when filled unless it is a C name), or a text, number or fact written out as C's own literal. Nothing pastes text in as code. The source is cut at its own holes before anything goes in, so what fills a hole is never searched for one. A bare `[…]` may be an argument or a return, taking its language from where it lands, and `Bind c-language axiom to …` hands source back from a function. Filling runs no C, so it needs no toolchain. `cast` on source, and `on (…)` on anything else, are refused with the fix. Both checkers, the interpreter, and both compilers (DESIGN *An axiom's text as a value*).
- **Cufet source has holes, filled by `Cite <name> on (…)`.** A block's `given` names them, and each `Cite` places a copy as if written out there, before the program runs. A hole takes a name the block makes (`the term level`), a function or method it calls (`the node or failure function next unto parser`), or a literal. There is no hole for code. Everything in a block is checked, cited or not: a mistake is reported at the block's own line, and a fill that does not fit at the `Cite`. This reaches what a function cannot, since a method cannot be passed. A folder now carries its blocks and `Cite`s between files, what a folder hides is hidden inside its blocks too, and a name a `Cite` makes in a folder is one of that folder's names, wherever its block sits: hidden from outside, reached by qualifying it. A block's own name is its folder's too, so a file may cite blocks from its folder and those above it, and folders beside each other may repeat a name. Both front ends (DESIGN *Holes in cufet source*).
- **Composition modes for rabbits.** A word before `rabbit` says how its tasks compose: `parallel` (the default), `sequential` (one at a time, in the order started), or `automatic`. Every task of an automatic rabbit waits on a channel (`Have dispatcher start a task for an order in orders:`), and at `Done.` the rabbit runs only the one whose delivery was sent first, across all its channels, as its own code: that task may change the names around it, so a loop can stop offering a channel once it has closed. A closed, empty channel runs its task with void. None of the three words is reserved. In the interpreter, the C# compiler, and the parser, checker and compiler written in Cufet (REFERENCE *Composition modes*, DESIGN *Composition modes for rabbits*). Example: `examples/concurrency/dispatcher.cufe`, also on the playground's menu.
- **The region model's soundness is written down, and every gap it found is closed.** `docs/SOUNDNESS.md` states what the compiled program needs, shows nineteen programs that pass `check` and read freed memory when compiled, traces them to four gaps in the rules, and proves a repaired set of rules sound for a core of the language. The programs are in `docs/soundness/probes/`, and a model that checks the proof by search is in `docs/soundness/model/`. All four gaps are closed (see Fixed). Three more programs were found on the way, and a twenty-third by running the model's programs against the real tools. None of them reads freed memory now on either compiler.

### Changed

- **Five rungs of the parser written in Cufet are one block now**, in `parser/chains.cufe`.
- **The record kinds in the compiler written in Cufet are one block now**, in `compiler/records.cufe`.
- **The compiler written in Cufet now hands its C around as source, not text.** Every function that turns an expression into C gives back a `c-language axiom`, built by filling source with holes, and shared shapes live in `compiler/axioms.cufe`. A C name goes through a term, a C string through a value hole, and no text becomes code anywhere in that path. Its statements and generated helpers are source too, and the chase runtime is one block of plain C, so the compiler no longer holds a single `\{`. Text is left only where a finished function is put together from its head and body. It still builds itself to a fixed point.

### Fixed

- **A series of functions that no function was ever put into did not build.** `Define kept as a series of void function given (the series of number).` with no function made anywhere in the program made `cufet build` throw, and the same series inside a lambda produced C that gcc refused. The function's type is now known as soon as the series is.
- **A top-level lambda that read an object, a map or a series of functions did not build.** A lambda defined at the top level of a program and reading `held's payload`, `the entry for "q" in shelves` or `item 1 of jobs` from a name defined before it stopped `cufet build` with "can't be read from a number" or "not yet supported by the compiler". The interpreter ran it.
- **Stating a delivery hung, compiled, when the task printed before it sent.** `State (the delivery from results) but void is 0.` worked out its value while holding the lock that keeps two threads' output apart, so a task that printed before its `Send` waited for that lock while the main thread waited for the send. It hung on every run; the interpreter printed both lines. The value is now worked out first. The compiler written in Cufet already did.
- **A task that failed before it sent left a wait on its channel that never ended.** Compiled, the program hung; interpreted, it stopped with a .NET "channel deadlock" and the task's own message was lost. A task that fails now closes every channel it captured, so the wait ends with void and the fault is reported at the rabbit's `Done.`. Interpreter and both compilers.
- **A task that handed on a function's result was refused as changing the function.** Inside a task, `cast f0 on (cast f1 on (…))` counted `f1` as handed to `f0`, and when `f1` changed its own parameter the task was refused with "this task changes 'f1'". Handing on a call's result is not handing on the function; a captured value handed on, directly or through a call, is still refused. Both checkers.
- **Setting an item that is not there ran the value first, compiled.** `Item 1 of names becomes cast said on (…)` on an empty `names` called `said`, and printed whatever it printed, before stopping; the interpreter stops without calling it. Both compilers now check the place before working out the value, for a series and a chase. The interpreter's message for this, for an insert after an item and for a remove, also quoted the name twice (`''names''`).
- **The VS Code extension could leave Cufet errors on a file that was no longer Cufet.** Switching a file's language while a check was still running let that check's results land after they had been cleared, on a file nothing would check again; only reloading the window removed them. A check now drops its results if its file has closed or changed language in the meantime.
- **A compiled series or map grown inside a rabbit could lose its contents at `Done.`** Growing one gave it a new buffer in whatever region was open, so a series made outside a rabbit and added to inside it kept a buffer that the rabbit then freed. It happened when what was inserted also came from outside, when the series was reached through a second name or as a row of a table, and when a function appended to a series it was given. The compiled program crashed or printed other memory; the interpreted one was always right. A series and a map now remember the region they were made in and grow there. Both compilers (`docs/SOUNDNESS.md`, obligation O3).
- **A series a function made could be kept after the rabbit it was made in had ended.** A call opens no region, so what a function makes lies in whatever region its caller has open; the checker took it to lie outside every region. `outer becomes cast make-it on ()` inside a rabbit was accepted, and the compiled program read `outer` after `Done.` had freed it. This is REFUSED now, with the same message as any other value stored where it outlives its region: what a call hands back is as deep as the call, unless all of it comes from the function's parameters, and then it is as deep as those arguments. A result whose function is not known where it is called (a function held in a name, a call to itself) counts as made. The same check now sees a `Return` inside a `Judge` arm, a parameter put into the series or object being returned, `it` in a `Judge`, which lives where its subject does, and a parameter whose name the function gives a new value before returning it. Both checkers (`docs/SOUNDNESS.md`, obligation O1).
- **A function could store a rabbit's series into something that outlives the rabbit.** Inside a function every parameter looks equally long-lived, and so does everything the function makes, so `Insert fresh into bag` checked clean in the body however `bag` was passed. Cast inside a rabbit on a `bag` from outside it, the compiled program read `bag` after `Done.` had freed what was put in it. What a function stores into what it is given is now written down as its body is checked, and judged at each cast, where both depths are known: a cast is REFUSED when it would put a shorter-lived series into a longer-lived one, with the usual message, on the line of the cast.
  - It follows a function that hands its parameter on to one that stores, a method and the object it is cast on, a method reached through an interface, and a function cast above its own `Bind`.
  - A function with no name, and one bound inside another, may store into the names around them. The cast is judged against where those names live.
  - A function handed to another function is judged where it is handed over, as though it were cast there. A function that stores nothing is handed on freely. One that stores is refused for a receiver that casts it inside a rabbit of its own.
  - A function that stores, put into a series or a field or handed back with `Return`, is refused: nothing follows it there.
  - Only a series, a map, or an object holding one counts. Numbers, and objects of numbers, are stored anywhere. A text is never refused; see the next entry.

  Nothing is refused where a function is written, and a program with no rabbit in it is not affected. Both checkers (`docs/SOUNDNESS.md`, obligation O4).
- **A text a function stored into what it was given was read after it had been freed.** A text is copied when it is stored somewhere that outlives it, but only where the checker could see the target's depth, and inside a function a parameter, the object a method is cast on and a captured name have none it can see. `Insert ("a" joined to "b") into bag` in a helper, cast inside a rabbit on an outer `bag`, printed whatever reused that memory. Such a store now copies the text, when the program runs, into the region the target itself lives in: a series' or a map's own, or, for a field of an object, the program's. Both checkers and both compilers (`docs/SOUNDNESS.md`, obligation O4).
- **Setting an item of a series copied nothing.** `Item 1 of names becomes "in" joined to "ner"` inside a rabbit, with `names` outside it, left `names` holding a text the rabbit's `Done.` freed, on the compiler written in C#. It copies as inserting does now.
- **A rabbit's series could be stored into something longer-lived through a second name, a field, or an element.** A store was judged against where the NAME of its target was defined, or, for `b's items` and `item 1 of table`, against the region open at the store. Neither is where the target lives: `Define alias as keeper.` inside a rabbit names a series from outside it, and a table made in a rabbit can hold a row that was not. Each name now also carries how long-lived the container it names is, and how long-lived the longest-lived thing reachable through it is; every store into it, and every cast that stores through it, lowers the second. A store into the container itself is judged against the first, and a store through an element or a field against the second, once the whole program has been checked, so that a later statement in a loop cannot be missed. Inside a function the same is known of each local: storing through `item 1 of table` counts as storing into whatever was put in the table. REFUSED with the usual message. Inserting a rabbit's row into a table that holds outer rows, which is a store into the table itself, is not. Both checkers (`docs/SOUNDNESS.md`, obligation O2).
- **An interpreted task read the names it used when it RAN, not when it was started.** A task started inside a loop failed with "'n' isn't defined" once the loop had ended, and a name changed after the start was seen changed (`after 3`) where the compiled program saw it as it was (`before 2`). A task now copies what it uses when it is started, in both backends, as REFERENCE already said it did.
- **The checker written in Cufet now marks a store that outlives its region**, as C#'s does (`EscapeToDepth`, and `KeyEscapeToDepth` for a map's key): a value stored from inside a rabbit into something an outer rabbit holds. Its checked tree differed from C#'s for every such store. What either compiler builds is unchanged, since the compiler written in Cufet works this out itself.
- **`cufet build` worked out a voidable compared with a plain value twice**, once to ask whether it was there and once to read it. So `If (the delivery from ch) is "a":` took two messages off the channel, and a program reading the next one waited for ever. The plain side also ran only when the voidable was present, and after it even when written first. Both sides now run once, in the order written, as interpreted.
- **A function Bound inside a task body could not be called.** Interpreted, nothing made the function, and calling it failed with "'shout' is not a method on this value". Compiled, its C came after the task that named it, and a `Return` inside it was written as the task's own. Both backends now treat it as the nested function it is, as the checker always did.
- **A task whose body pulls a rabbit and starts a task of its own did not build** with `cufet build`: the inner task's C landed inside the outer one's, and gcc refused it. The same program ran interpreted. Each task's C is now written whole and then added.
- **A `permanently` axiom could not be filled or run from a body above its declaration**, in its own file or a neighbor's, so whether a folder checked depended on which file was opened. It is now known ahead of its declaration, as any shared constant is. Its pull is still asked for at the declaration.
- **The checker written in Cufet held every value of an axiom type permanent**, so a name holding filled source could not be replaced where C#'s checker allows it. Only a declared axiom, or a name bound to one, is permanent now, as in C#.

## [0.29.0] — 2026-11-02

### Added

- **Narrowing sees through `and`.** In `If known is false and held is not void:`, `held` is a plain number inside the arm, and in `held is not void and held is greater than 3` the right side already knows it — it runs only once the left side is true. Before, the arm left `held` voidable, and the checker written in Cufet nested two `If`s instead, again and again. Both checkers decide it, and neither compiler needed a change to build it. When two sides narrow the same name, it is narrowed by neither.

- **Nested functions written together see one another.** Functions bound one after another inside a body, with no statement between them, can each call the others — so nested helpers may be mutually recursive, as top-level functions always could. A statement between two ends the group, since the later one may capture what it defines; a call across it is refused, now saying the function is bound further down the block rather than that it is not defined. Before, a nested function could call only those above it, and the Cufet lexer moved its helpers into methods to get round it. Both checkers, the interpreter and both compilers: each closure copies its captures when it is made, so a compiler declares the group first and writes each later sibling into the earlier closures once the last is made.

- **A series converts to text.** `words converted to text` and `"fruit: {words}"` give what `State words.` prints — `(pear, fig)` — for a series of numbers, facts, texts or bits, or a series of such series. Before, both were refused, so a series could be stated but never put in a hole. A series of chases is still refused: a chase prints as its letters but converts to its text, so the two would disagree. Both checkers and both compilers; the interpreter already converted by printing.

- **A character can be classified.** `ch is alphabetic`, `ch is numeric` and `ch is whitespace`, each also with `is not`, are facts: every character must be in the class, and empty text is in none. Alphabetic is any letter, uncased scripts included; numeric is decimal digits only; and whitespace is the 25 characters the lexer skips. `the code point of "A"` is 65, and a text that is not exactly one character stops the program when it runs. Before, `c in lowercase is not c in uppercase` stood in for "is a letter", and the Cufet lexer kept a table of its own. Both backends read one generated table (`CharacterClassData`, from `tools/gen-character-classes.cs`), as they do for casing. `alphabetic`, `numeric` and `whitespace` are now reserved words; `code` and `point` are not. `examples/parsing/precedence.cufe` renamed its `numeric` pattern to `all-digits`.
- **`examples/algorithms/easter.cufe` — the date of Easter, checked against a published table.** Every year from 1600 to 2099 is worked out with the anonymous Gregorian method and compared with the US Census Bureau's table (`examples/assets/easter-dates.txt`); it leaves with 1 on any disagreement, as `semver.cufe` does. The corpus's third example with an answer key nobody here wrote. All 500 years agree, in both backends and in the compiler written in Cufet.
- **`examples/algorithms/montecarlo.cufe` — estimating pi from points in a square.** The points come from Park and Miller's "minimal standard" generator, written in the program, not from `chance`, so every backend prints the same digits. It first runs the generator against the authors' published check (from 1, the 10,000th number is 1043618065), and leaves with 1 if it fails. It passes in both backends and in the compiler written in Cufet.

- **Exponents: `6.022e23`, `1E-9`, `2e+2`** — in a literal, and in a text `converted to number` (`"1.24E-16"`). `examples/algorithms/beamforming.cufe` now reads its measurements as the instrument wrote them, exponents included, where they had been rewritten by hand first. The `e` counts only when a digit, or a sign and a digit, follows it, so `2 * e` still reads a name. An exponent is notation, not range: `1e50` does not fit any more than its digits would. Both lexers, both backends.

- **`.cufe` files have an icon in VS Code's Explorer** — the playground's rabbit (Noto Emoji, OFL-1.1, its license shipped beside it in `editors/vscode/icons/`), shown wherever the file-icon theme has none of its own for Cufet.

- **A series can be reversed: `nums in reverse`.** A new series, its items last to first; the original is untouched. `in reverse` right after `sorted` still belongs to the sort. A series only: text is refused. `examples/algorithms/reversiblelogic.cufe` drops its hand-built reversal for it.

- **A name made in a `Try` outlives it when every handler leaves.** If each `In case of` handler returns, stops, skips or exits (an exception handler that never says `Suppress` counts, since it re-raises), the only way past the `Try` is through a body that ran to its end, so what the body defined can be read after it. The declare-a-placeholder-first workaround is gone from 11 places in the front end and compiler written in Cufet. A handler that can carry on keeps the old rule, and using such a name is refused with a message saying so. What the body made is unmade where its names end, in all backends.

- **A type can be given a shorter name.** `Define shorthand gate as (and-gate or or-gate).` makes `gate` another way to write that type, and nothing more: the front end puts the type back wherever the name is written, so a `gate` and the union are the same type and neither backend meets a shorthand. It may stand for any type that can be written, and be written with another. It is seen where an object is (across a project's folder, kept private by a book), and refused when declared twice, named like a type, defined in terms of itself, or made with `a new`. `shorthand` is now a reserved word. `examples/circuits/` names its six-gate union `gate` in `gates.cufe` and writes that in the 18 places it spelled the union out.

### Changed

- **An interface is declared with the keyword first: `Define interface driver for { … }.`** It was `Define driver as an interface for …`, the one declaration that read the other way round from `Define object` (and now `Define shorthand`). The old order is refused with a message that writes out the new one. Every example, doc and test is rewritten.

- **Narrowing is decided once, by the checker.** Inside `If x is not void:`, after a guard, in the `Otherwise` of a test, or in a judgment's arm, a name reads as the type its test proved — and the checker now writes that type onto each such read, where both compilers read it. They used to work every narrowing out again for themselves, so each new rule had to be written in every copy, and a copy that lagged built a program that ran interpreted and was refused compiled. `CodeGenerator` lost its own rules for it, and so did the compiler written in Cufet; the checker written in Cufet writes the same type C#'s does, held to it by the checked-tree test.

### Fixed

- **A number literal too large to hold is refused, not a crash.** `State 79228162514264337593543950336.` ended both `cufet` and `cufet build` in .NET's own `OverflowException` and stack trace, and the Cufet front end quietly read it as 0. Both lexers now refuse it at the literal, giving the largest number there is.

- **A text with more places than a number holds converts the same way in both backends.** `"0.123456789012345678901234567891" converted to number` rounded interpreted and was `void` compiled. It now rounds in both, half to even, exactly as the same literal does: the C runtime's parse is a port of the .NET one the interpreter calls, held to .NET's own answers.

- **`void when …, otherwise 3` is a voidable number.** It was typed as a union with a void case, so `but void is` on it was refused as *"'(void or number)' can never be void"*, declaring it `the (number or void)` was refused as a different type, and `is not void` did not narrow it. One type and `void` now make a voidable of that type, as `(number or void)` does written out; two or more types and `void` stay a union with a void case. Both checkers and both compilers; the compiler written in Cufet can now build such a choice.

- **`cufet build` builds a `when` chain of three or more types.** `true when a, otherwise 1 when b, otherwise "x"` was refused with *"storing one catalog's value into a catalog with different cases is not supported"*: the inner `when` is the narrower `(number or text)`, and widening it whole needed a re-tag. Each arm now widens straight into the outer union. The compiler written in Cufet already built it.

- **`cufet build` widens a plain value into a union slot everywhere the interpreter does.** A method's arguments, the non-interface arguments of a call that takes an interface, and the key of a map lookup, `has a key for`, `has an entry for`, a map entry set, a map literal and a set's `has` were written into the C as they were, so `cast tool's describe on (5)` with a `(number or text)` parameter, or `the entry for 1` in a map keyed by one, ran interpreted and was refused by gcc when built. A free function's arguments and a map's values already were.

- **`the environment variable "X" is void` tests the variable.** The name took the whole comparison, reading as `the environment variable ("X" is void)`, and was refused as comparing a text to a void — which did not point at the cause. The name now stops before a comparison, as a directory's path does in `the contents of the directory`; one built with `joined to` still works. Both parsers.

- **A condition must be true or false.** The condition of an `If`, an `Otherwise if`, a `While` and an `Until` was never checked, so `If 5, …` and `If name, …` were let through. A voidable fact was too: the interpreter stopped only when it held void, and the compiled program would not build. Each is now refused where it stands. A voidable one is told to say what void means, as in `(cast lookup on (key) but void is false)`. `when`, `and` and `not` always checked theirs. To point at the condition even when it carries no position of its own, as in `If 5`, an `If` arm, a `While` and a `Repeat … until` now record where their condition begins. Both parsers and both checkers.

## [0.28.0] — 2026-10-26

### Added

- **The compiler written in Cufet builds records, text, patterns and failures.** Records — made, read by name and by place, set, copied as the values they are, compared, and held in series and maps; text — `the length of`, `the characters from … to … of`, `contains`, `starts with` and `ends with`, `the position of`, `replace`, `trimmed`, `split by` and `converted to number`; `the arguments`; `Exit`; patterns, built from the `regex` book's own Cufet source as the `math` book is; and failures — `or failure`, `return a failure`, `or pass the failure off`, `but on failure`, `Try` with `In case of failure`, and reading a file — with a voidable narrowed after a guard that leaves, as the checker narrows it; chases — made, inserted into as text or as a code point, at the end, the start or after a place, read by place, set, removed from, looped over, compared and converted to text — a series of maps, casing, choosing a value with `when … otherwise`, `sorted`, a method called on an item of a series or a value made for the call, the first and last characters of a text, `the current directory`, `the environment variable`, path checks, a folder's contents, exceptions — `In case of exception`, raised again unless suppressed, with a `Try` left early by `Return`, `Stop`, `Skip` or a failure closing what it leaves — writing a file, `run`, and functions as values: a named function stored, passed and kept in a series, lambdas, a `Bind` inside a body — calling itself, if it likes — a function that returns a function, the captures a closure makes, and `sorted by` a function; objects with field defaults, with blanks — `a new stack of number` — and with setters, makers and function fields, and functions with a blank; a named rabbit, a region of the writer's own (`and region`), stashes — `bury` and `unbury` — a series of series or of voidables, a function written in a method that reads `one`, bits — literals, arithmetic, the gates, shifts, `converted to hex` and back, `the width of` and `at … bits` — sets, streams — `the input`, `the output`, reading a line, everything or every line, `Write … to` and `With the file … open`, its file closed however the block is left — operator overloads, and concurrency: tasks, named and awaited, failing or not, channels — sent through, closed, delivered from — what crosses a thread copied whole, every task joined at its rabbit's `Done`, interrupts, and pipes of programs — and matrices, maps keyed by a record of keys, unmakers, run on every way out of a block, and pipes of functions — `Output`, and `for each … from the input` — the chance book, and axioms: `cufet` ones, and C-language ones — what crosses each way, an address read through and given back with `and free it with`, and an axiom passed around as a value. `CompilerParityTests` now holds it to the interpreter on 440 hand-written programs and on every program in `examples/`, all 62 of them — the other 5 are libraries. Two, `markov` and `work-queue`, are held to running cleanly rather than to the same output, since the backends' random generators and the scheduler decide those. An open catalog — `a catalog` with no `of (…)` — it refuses as not built yet, rather than writing C that gcc rejects: `cufet build` gathers such a catalog's cases in a pass over the whole program first, and it has no such pass.
- **The compiler written in Cufet compiles itself.** The compiler it builds from its own source compiles that source again into the very same C, byte for byte — the fixed point a self-hosting compiler is held to — and builds every program the first one does, printing the same. `TheCompiledCompiler_CompilesItself_ToAFixedPoint` holds it.
- **The compiler written in Cufet builds the lexer, the parser and the checker written in Cufet**, and what it builds lexes, parses and checks every Cufet file in the repository exactly as C# does; `TheCompiledCompiler_BuildsTheLexer_WhichLexesAsCSharpDoes`, `TheCompiledCompiler_BuildsTheParser_WhichParsesAsCSharpDoes` and `TheCompiledCompiler_BuildsTheChecker_WhichChecksAsCSharpDoes` hold them.
- **The compiler written in Cufet frees a region at its `Done`.** A `Pull a rabbit` gets an arena of its own, and a store into something older than the rabbit sends what it makes to that older arena, as `cufet build` does. Where a rabbit hands out a value of its own, its arena is kept rather than copied out of — nothing still in use is freed, at the cost of memory kept. Before this the checker it builds ran out of memory over a long list of files.

### Changed

- **A set prints as what it holds.** `State seen.` printed `map {zoe: zoe, adam: adam}` — the map a set is stored as, naming each member twice. It now prints `(zoe, adam)`, its elements in the order they went in and spelled as a series is, since a set reads as a collection of things. The same on both backends; BOOKS.md says so, with a checked example.
- **The case table is part of the shared C runtime.** `in uppercase` and `in lowercase` read a Unicode table, and a built program carried it only when it cased text — a gate from when the runtime was pasted into every generated file. The runtime is one object now, compiled once and linked, so the table lives there in every build; a program that cases text calls into it, and the compiler written in Cufet, which links the same runtime, can case text too. The table still comes from the one the interpreter reads.
- **Running a program is part of the shared C runtime too.** `run` was built into a program only when it used it, "so non-run programs compile anywhere" — but both platforms have both forms now, and the subprocess runtime compiles cleanly with gcc on Windows and on Linux. Every build links it, so the compiler written in Cufet, which runs gcc, can be built by itself.
- **So are matrices, `chance`, signals and concurrency.** Each was built into a program only when it used it. Measured with all four in every build: no warning from gcc on Windows or Linux at `-Wall -Wextra`, no new link flag, nothing run before `main`, and about 14 KB more on a hello-world. What `main` sets up for interrupts and tasks still waits for a program that uses them; only the definitions moved — so the compiler written in Cufet can reach all four.
- **What a program with foreign source opens with is a file beside the runtime: `cufet-foreign.h`.** The headers an axiom may assume, the guards on what it gives back, and the one double-to-decimal conversion were pasted into each such program. `emit-c` and `build` now write them as a header next to `cufet-runtime.h`, and the program includes it, so the compiler written in Cufet reads the same text from the runtime folder instead of carrying a copy. The text itself is unchanged, and the interpreter's shim still compiles the same.

### Fixed

- **The checker built by the compiler written in Cufet uses half the memory it did.** Over the repository's 163 files it peaked at 4,886 MB and took 857 s, against 2,085 MB and 478 s for the same checker built by `cufet build`. Every function ran exactly as often in both; the difference was one lowering. `Insert <text> into <chase>` at the end decoded the text into a chase of its own first — 19 million of them while checking one file — where `cufet build` decodes it straight onto the chase. It does the same now: 2,291 MB and 497 s. The parity tests compare only what a program prints, so none of them saw it; `TheCompiledCompiler_BuildsTheChecker_WhichChecksAsCSharpDoes` now also holds that checker's peak memory over one large file to a ceiling, and fails on the old lowering at 4,785 MB.
- **Two tasks printing at once no longer splice their lines on Windows.** A built program locks its output for the whole of each `State`, but on Windows the lock did nothing, on the reason that a Windows build had no second thread — untrue since tasks build under mingw. Two tasks each printing 3000 series came out with about 2000 of their 6000 lines spliced, on every run. Windows now takes the C runtime's own per-stream lock; `PipelineTaskTests.TwoTasksPrinting_NeverSpliceALine` holds it.
- **`cufet build` works out operands in the order the interpreter does.** C leaves the order of a call's arguments open, and gcc took them last first: `cast add on (cast tick on (c), cast tick on (c))` printed 21 built and 12 interpreted, and `a - b` subtracted the wrong way round whenever both sides called something. A call's arguments, the two sides of an operator and of a join, a matrix's parts, the text operations, map lookups and `has a key for`, set membership, and every statement that changes a series, chase, map or set are now bound in the interpreter's order wherever two of them could do something. That order is not always the one written: the interpreter works out the thing operated on first, so `replace a with b in t` and `the characters from a to b of t` work out `t` first, `the entry for k in m` works out `m` first, and `Insert v into s` works out `s` first. No program in `examples/` had two such operands, which is why the oracle never saw it; `PipelineEvaluationOrderTests` holds it now.
- **The compiler suite takes 15 minutes again, not 21.** Twelve were last recorded. The checker's corpus test set the wall clock, at 16 minutes, and now takes 1.5. A file inside a project is checked with its whole folder, and the tree it hands back is that whole folder's: each of the compiler folder's 26 files handed back the same 3.9 MB tree and took 12 s however small it was, so a folder cost the square of its size, and the checker, compiler and parser folders were 755 s of the run's 790. The run now takes the first file of a project folder of ten files or more, which still checks and compares every file of it; what the others added was only the few lines that differ by which file is the one checked, and that file's own style advice. `CheckerParityTests.CheckedCorpus` says so, and its floors were lowered once to match. And the 440 programs `CompilerParityTests` builds with the compiler written in Cufet are built in batches by several compiler processes at once, then run and compared at once — 7.3 minutes to 3.1. The compiler suite takes 15 minutes; the floor is now `CompilerParityTests` itself, whose tests run one after another, the fixed point the longest.
- **`cufet build` runs an expression's preliminary steps where the expression is.** Some expressions need a step before their value — the temporary of `but void is` and `but on failure`, the check and jump of a fallible call inside a Try, a series, map or set literal built item by item. Those steps ran before the whole statement, so ahead of every operand written to their left, and even where the expression itself never runs: `If x is 5 and (cast f on (c) but void is 0) is 2` called `f` when `x` was not 5. Each step now runs in place, as the compiler written in Cufet always did. Two forms that `cufet build` refused for want of a place to put the step — a condition in an `Otherwise if` arm and in an `until` — now build. A set literal also pasted each item twice, as its key and its value, so an item that was a call ran twice; it runs once. `PipelineEvaluationOrderTests` holds all of it.
- **`cufet build` no longer calls a collection twice.** A series or chase reached through a call was pasted into the C twice — once for its length, once for its item — so `item 1 of cast row on (c)`, `the last of`, `Item … of … becomes`, and every chase form called `row` twice, and `Insert
  <call> into <set>` worked its value out twice. Each is worked out once now;
  `PipelineEvaluationOrderTests.ACollectionWorkedOutFromACall_IsWorkedOutOnce` holds it. The interpreter had one such slip of its own: setting a position of a chase to more than one character worked the value out a second time for the message.
- **An object with a blank keeps its field defaults.** `a new box of point { the inside … }` was refused for a missing `label` though `label` had a default: the checker filled in `box of point` without the template's defaults. The checker written in Cufet carried them, so the two checkers disagreed; `CheckerParityTests` now holds them to the same answer.
- **Calling a field that holds a function as if it were a method is refused when checked.** `cast c's apply on (10)` checked clean, though `'s` in a cast names a method: the interpreter then died looking for the method, and `cufet build` refused it. Both checkers now refuse it, pointing at `cast the apply of c on (…)`, which reads the field and calls what it holds.
- **`For each` over a stash made by a call drains that one stash.** `For each even in cast evens-of on (hopper)` called `evens-of` again on every turn, so each turn took the first value of a fresh stash and the loop never ended — on both backends, since both run the loop the checker writes for it, which is why the oracle never saw it. The stash is now made once, before the loop; a loop over a name was already right and is unchanged.
- **The compiler written in Cufet works out operands in the interpreter's order** — a series' items, which it built as calls nested in calls, a call's arguments and an operator's sides, and the text operations, map lookups, set membership and the statements that change a collection, as `cufet build` now does.

## [0.27.0] — 2026-10-11

### Added

- **A project's blueprint may draw its tree.** `Bind text to tree:` returning a drawing of the project's folders says which are namespaces and which are only for organizing files: a folder at the left edge is its own namespace, and one indented under another is part of it, so its files share that namespace's names with nothing qualified between them. The drawing is read, never run, and read strictly — tabs mixed with spaces, an indent matching no level, a folder that is not there or is drawn twice, and a source folder left out are each refused on the drawing's line. Once a project draws its tree it draws every folder with Cufet source; a project with no tree is unchanged.
- **`starts with` and `ends with`** — a text asked about one end, the same way `contains` asks about the middle: `If name ends with ".cufe", …`. Both sides are text and the answer is a fact. Neither word is reserved; each is recognized only between a text and `with`. The checker written in Cufet used it at once, in place of eight prefix tests done by counting characters.
- **`void or failure` — a call made for its effect can fail.** A close, a flush, a check: `Bind void or failure to withdraw unto ledger, …` gives nothing back when it works and a failure when it does not; a bare `Return.` or reaching `Done.` is success. Its result is not a value on either path, so using one as a value is refused before the program runs — in a `Try` as well, where it had nothing to refuse it — and so is `but on failure`. A plain `void` function that returns a failure is now pointed at `Bind void or failure to …`.
- **`Cast … or pass the failure off.` as a statement**, for any fallible call made for its effect; a value it gives back is dropped. The same rules as the expression form, each refused in its own words: the call must be able to fail, the function around it must be able to fail, and it is not written inside a `Try`. The refusal for an unhandled call now offers it, where it would be legal. ★ Found by the Cufet lexer, which bound 13 throwaway names only to reach the expression form and returned a meaningless `fact` from every scanning method; rewritten in the new forms it lost every throwaway name and every `Return true.` that meant only "it worked".
- **The Cufet parser, written in Cufet** — `self-hosting/Cufet/parser/`, the second piece of the compiler in its own language. `cufet self-hosting/Cufet/parser/parser.cufe <files…>` prints each file's syntax tree, one top-level statement per line, and `ParserParityTests` holds it to `src/Interpreter/Parser.cs` tree for tree — every node, field, name and position — over all 100 `.cufe` files in the repository, its own included. It covers the whole language the corpus uses: patterns compiled to their automata, `cufet` blocks parsed where they sit, and interface defaults expanded. The compiled parser is checked over every file; the interpreted one over a fifth of them, because interpreted the whole corpus takes two minutes. ★ It REFUSES the same way too — the same words at the same line and column — checked on broken programs made from the corpus (each file cut off at a token, and with a token deleted) and on a hand-written list for what no cut reaches: the lexer's refusals, a reserved word in a name's place, blocks left open, patterns, a `cufet` block and two interfaces supplying one default. A sweep of 7,637 such programs agreed on every one.
- **The type checker, begun in Cufet** — `self-hosting/Cufet/checker/checker.cufe`, the third piece. It says of each file what `TypeChecker.Check` says — accepted, or refused in the same words — and `CheckerParityTests` holds it to that on 1025 hand-written programs and on the corpus. It judges names and scopes, `Define` and `becomes`, operators, text and its operations, bit patterns, series, ranges, sorting, records, maps, sets, chases, matrices, the `chance` book, voidables, unions and narrowing, `Judge`, `when … otherwise`, versions of one name told apart by type or by a `when`, functions with named arguments and blanks, lambdas and function values, objects with their fields, defaults and blanks, methods, getters and setters, makers and unmakers, operator overloads, `unto` members and embedding, interfaces and conformance — a type, or a member bound `unto` one, defined inside a function or any other body is the program's, as in C# — modules and the types they carry, books and the blueprints book's records, regions, tasks, channels and stashes — the bundled books read with its own parser — the rule that keeps a region's values inside it — through calls, methods and getters too — failures — `Try`, `but on failure` and `or pass the failure off` — and input and output: files, directories, streams, running programs and piping them, and pipes of functions, and axioms: regex patterns, c-language source at its boundary, and cufet blocks placed by `Cite`. Anything it cannot judge yet it says so about, rather than accepting — and it judges every one of the 145 corpus files, each checked where it sits, as `cufet check` checks it: inside a project its folder and the folders above it are part of its program, a folder or namespace it qualifies is loaded under its own names, a book is loaded from the file beside it, and the blueprint's drawing of the tree is read and held to its rules. With `--tree` it also prints the program it hands on, which C# rewrites as it checks — the notes it writes onto the tree included, an axiom's language and what it gives back, the type an `is a` test was asked of, the function a sort keys on, the defaults an object was given, named arguments put in order, a book's types written by name made the types they are — what generics hand on: the templates taken out, the fillings in their place, each call and literal naming the filling it reached — and every burying function rebuilt as the machine of steps a stash runs on. The test compares that with C#'s, the bundled books left out, and every file and hand-written program both accept hands back the same tree: 141 corpus files and 279 programs. And it says what `cufet check` warns of a program that runs, in the same words after `ok` — a keyword opening a line in lowercase, one bare-`it` loop inside another, the directory changed after a task started, a type definition a later one replaces, and a judgment arm that can never run — held to that on 20 programs that draw a warning and the near misses beside them.
- **The compiler, begun in Cufet** — `self-hosting/Cufet/compiler/compiler.cufe`, the fourth piece. `cufet self-hosting/Cufet/compiler/compiler.cufe --runtime <folder> <files…>` parses and checks each file with the parser and checker written in Cufet, writes it as C, and builds it with gcc against the C runtime `cufet build` links. It builds `State`, `Define` and `becomes` over numbers, text and facts — arithmetic, joining, converting to text and interpolation, comparing, `and`, `or` and `not` — and `If`, `While`, `Repeat … until`, `Stop`, `Skip`, `Increment` and `Decrement`, and `Judge` over values; and functions — parameters, giving back, calls as values and as statements, recursion, and calls to one declared further down; and series of numbers, text and facts — made, ranged, looped over, reached into, changed, shared, and passed to and from functions; and objects — made, read, set, copied as the values they are, compared, nested, holding a series, and their methods, written inside the object or bound `unto` it; `Pull` blocks and regions, and series of objects, trees of them included; interfaces — a copy of a function for each object passed for one, as C# builds them — and their defaults; modules and books, pulled and called; and closed unions — `is a`, narrowing in an `If` and by elimination, `Judge` by type, and a value wrapped wherever it goes into a union; voidables, `but void is` and narrowing by `is not void`; getters; shared `permanently` constants; numbers of up to 29 digits; the `math` book, built from its own Cufet source as a module is; and maps — made, looked up as voidables, set, asked for a key or an entry, removed from, sized, and looped over in the order their keys were added — and `the <field> of <object>`. It says `unsupported` for anything else rather than writing C that might happen to work — a region frees nothing yet — and refuses a file that only declares, as `cufet build` does. `CompilerParityTests` runs every program it builds and holds it to printing exactly what the interpreter prints, on 221 hand-written programs and on 20 of the 67 in `examples/`; the C it writes is its own. A program the interpreter stops — a series or a map changed by the loop that runs over it, a missing key removed — stops built too, having printed the same.

### Changed

- **A folder folded into a namespace keeps its own names, and sees the folders above it.** A file reaches, by plain name, what its own folder and each folder above it declare; a sibling folder is reached by qualifying it — `parser's program-tree` — the same possessive that crosses into another namespace. Siblings may share a name, a local may take a sibling's function name, and a folder declaring a name a folder above it already has is refused. From outside, a namespace offers its own folder's names. The front end written in Cufet moved what its folders share — the scanner, the keyword table, the tree builders and the words for types — up into `Cufet/`. A method written `unto` a type a folder or book renames now follows the rename, as do maker and embed targets.
- **A value arm of a `Judge` is the value alone.** `Judge command, where it is:` says `it is` once, so an arm reads `"cd", state …` or `"fg" or "bg", state …` — the way a type arm already reads `A number, …`. The old spelling, `It is "cd", …`, is refused with the new one in the message.
- **Cufet written in Cufet lives in `self-hosting/`**, a project of its own, as one namespace, `Cufet/`, in three folders — `Cufet/lexer/`, `Cufet/parser/` and `Cufet/checker/`, with the tree they share in `Cufet/` itself — which its blueprint draws. The lexer came from `tools/lexer/`: its scanning became `scanner.cufe`, which gives back tokens as objects, and `lexer.cufe` is the small program that prints them.
- **A file whose declarations sit inside a `Pull` is a library, not a program.** Written inside `Pull a book on collections. … Done.` so its functions can use the book, such a file ran, printed nothing and exited 0; `cufet` and `cufet build` now refuse it as having nothing to run, the same as the declarations written without the pull. `cufet check` accepts it as before.

### Fixed

- **A built loop stops when its body changes what it loops over.** Inserting into or removing from a series, map, set or chase inside a `For each` over it stops the program with the error GRAMMAR names — and the interpreter did, but a built program ran over the items there when the loop began and carried on, printing `(1, 2, 3, 1, 2, 3)` where the interpreter stopped. The two backends' comparison never saw it, because it compares programs that finish. Now the built loop checks where the interpreter does and stops in the same words. Found by the compiler written in Cufet, which is held to the interpreter.
- **A folder reached by qualifying it no longer sees the program that reached it.** Everything a file loads becomes one program, and the loading file's names stayed plain in it — so a sibling's call to a name it never declared ran the LOADER's function of that name, silently, and a sibling's own local or method spelled like one was refused as shadowing it or as ambiguous. A bare name is found by walking up from the file that wrote it, and now that holds from both sides: such a call is refused as not defined, and what a folder declares inside its bodies keeps clear of the loader's names. The same goes for another namespace the program reaches.
- **A parameter or local in a qualified folder keeps its own name.** When a folder is loaded under a rename, every reference spelled like one of its hidden declarations was renamed with it — so a parameter `thing` beside `Define object thing` was "not defined", and a parameter `helper` beside a function `helper` became the function. A name is now renamed only where it means the declaration: a parameter, a loop's variable, a handle, a named rabbit or task, or a local `Define` or `Bind` binds it for what follows. Both were found by the compiler written in Cufet, which reaches the checker by qualifying it.
- **A refusal in a qualified folder names its functions as they were written.** A folder's file calling its own function wrongly was told `argument 1 of 'helper in lib' must be a number` — the loader's hidden name for `helper`, which the file never wrote. Type names were already put back before a refusal was shown; now functions and constants are too, in both checkers.
- **`Cast one's consume` colors `one's` as `one`, whole.** The editor's rule for `Cast <name>` took the owner of a possessive as the function — `one` came out in a function's color and its `'s` split off in another — when the function is `consume`, reached through `one`. The rule now stands back when the name owns a `'s`, and the possessive rule colors it as it does everywhere else; the same went for `Cast box's contents`.
- **`descend` is gone for good.** It was given back as a word on 2026-09-19, but the playground's grammar still painted it as a keyword and GRAMMAR still called it reserved; both now agree with the language, and the two grammar copies are identical again.
- **Compiled arithmetic no longer divides by one after every sum.** Every addition and subtraction in a compiled program — each `Increment` too — ended by normalizing its result, and when there was nothing to round that normalizing still divided by 10⁰ with a 256-step bit loop. MEASURED at 91% of the compiled Cufet checker's time; checking one of its files went from 58 seconds to 7.8. The answers are the same digit for digit, now held by a test on the edges of the shortcut.
- **A method called in the possessive form keeps a region's values inside it.** `Insert cast box's contents into keep.`, inside a rabbit, stored a series the rabbit owned in a series outside it — checked clean, and the compiled program read it after the region had ended and died with an access violation. The same call written `cast contents on (box)` was already refused; the possessive form reached the method through a resolved copy of its type that had dropped what the method's result is tied to. Found by the Cufet checker, which refused both. `escape-method-possessive.cufe` joins the soundness fixtures.
- **A method or getter called on what a call hands back builds.** `Cast (cast fresh-box)'s push on (3).` checked clean and ran interpreted, and the build failed in gcc with "lvalue required as unary '&' operand": both take their object by address, and C cannot take the address of a function's result. Such an object is now copied into a temporary first; one that is held is still the one the method changes. Found by the Cufet checker, whose dispatch rewrite adds to a node it has just looked up.
- **A refusal in a neighboring file names that file** when a program is run or built. `cufet main.cufe` refusing a line of `helper.cufe` printed "Here on line 2" and nothing else, which points into the file that was run; it now opens `In helper.cufe:`. `cufet check` always named it.
- **A file that ends where a word was expected is refused instead of crashing the parser.** A file ending just after `one's` — or any possessive — took the member name with a step past the end of the file and failed with an index error. It now says what is missing. Found by cutting corpus files short to compare the Cufet parser's refusals with the C# one's.
- **Refusals that read as expectations no longer do.** Thirteen sentences went through the "expected X, got Y" wording, so `Stop.` outside a loop said *"expected 'Stop' used outside a loop, got Stop"*, a misplaced unmaker said *"expected — unmakers must be declared…"*, and three sentences that began with "expected" said it twice. Each now says what it means.
- **Shadowing `input` or `output` no longer says "It was defined on line 0".** Both are built into every program and written nowhere; the refusal now says so.
- **`Remove <key> from <map>.` builds.** It ran interpreted, but a compiled program using it failed to build with "series operation on a non-series value" and no line. A missing key stops the program with the same message on both.
- **A map is visited in the order its keys were added, after a removal too.** Interpreted, a key added after a removal took the removed key's place: `a, b, c`, remove `a`, add `d` was visited `d, b, c`. It is now `b, c, d` on both backends, and REFERENCE says so. Found writing the type checker in Cufet.
- **A field holding an object can be given a new one.** `The one's current becomes other.` was refused as "an embedded object handle" for any field whose type is an object; only the handle of an EMBEDDED object — `the person of customer` — is refused now. And the field holds a copy on both backends: interpreted, the field and the object written into it had stayed one object, so a later change to either showed through the other, where compiled it never did. Found writing the type checker in Cufet.
- **An undefined name is no longer blamed on a bundled book's local.** A program more than about 200 lines long using an undefined `remaining` was told "'remaining' was defined on line 217, inside a block that has ended" — a local inside `math`'s own source, checked before the program. Found writing the type checker in Cufet.
- **An empty series is told a spelling that works.** `a series with ()` was advised to write `a series of numbers ()`, which does not parse; it is now told `a series of numbers`, `a series of text` or `a series of facts`.
- **A `Judge` naming every case of a union with `void` in it is accepted.** Judging a `(number or text or void)` with `A number`, `A text` and `A void` was refused as leaving "voidable text" uncovered: once one case was taken, the other two folded into a single voidable that neither remaining arm could take anything out of. Found writing the type checker in Cufet.
- **A union with `void` as one of its cases builds.** `(number or text or void)` ran interpreted but would not compile — "the compiler cannot represent a void yet" — wherever it appeared, in a variable, a parameter, a return type, a catalog or an atlas. `is a void`, `is void`, `Judge`, printing and comparing it now give the same answers compiled as interpreted.
- **A union compared with a plain value builds.** `x is 4` on a `(number or text)` ran interpreted but would not compile, and neither would comparing two unions with different cases or a union with a voidable. Each now gives the interpreter's answer: equal when both hold the same kind of value and those values are equal.
- **A union used where one of its cases is needed is told how to check which it is.** `x + 1` on a `(number or text)` said only that arithmetic needs numbers, where REFERENCE promised the refusal would name the narrowing to write; it now ends `'x' could be any of (number or text). Check which it is first: 'If x is a number:'.` The same goes for ordering, unary minus, `the length of` and `joined to`, and a value that is not a plain name is pointed at `Judge`. For `joined to` the old advice, `converted to text`, was refused in turn.
- **A getter named like one of its object's stored fields is refused**, as REFERENCE has always said. It was accepted, and the getter won every read, so the field could be set and never read back: `a new circle { the radius 2 }` then `circle's radius` gave the getter's value. A setter named like its field is still how a field gets a write hook.
- **A setter no longer lets a write past `permanently`.** With a setter on a permanent field, `c's radius becomes 2` was refused but `The radius of c becomes 2` was accepted and ran the setter. Both spellings are now refused.
- **A redefined object no longer keeps the defaults of the one it replaced.** When the second `Define object person` gave `age` no default, the first one's `with default "x"` still filled it — unchecked, since a replaced definition is not checked — so `a new person { }` passed `check` and the run failed at `bo's age + 1`. Only the winning definition's defaults count now.
- **A maker written `unto` a type is refused**, as the checker always meant it to be. The refusal sat where an `unto` Bind never reached it, so `Bind making a point to origin unto point` passed `check` as a free function, and `cast origin` then failed at run time: `'origin' is not defined`.
- **A type a module carries is named as it was written in every refusal.** Only refusals that described a type in general said `span`; the many that named one themselves said `span in spans`, the name it is lifted to — `field 'high' of 'span in spans' must be a number`. Every refusal now passes through one place that puts the written name back.
- **A generic may call a generic.** `Return cast echo on (x).` inside a function that left a blank was refused once filled — "'echo' isn't defined" — because the filled body is checked again without the templates. It now fills as any other call does, in a method body as well. And two fillings of such a function no longer share one answer about which filling they call: the compiled `echo-twice of text` was calling `echo of number`.
- **A filling made inside a function body is still there outside it.** Calling a generic from a body and then again, the same way, further down was refused: "'echo' isn't defined".
- **A generic takes named arguments.** `cast echo on (the x 5)` was refused as reaching its function "through a value"; a template's parameters are declared, and now they are matched.
- **A template may name itself through its blank, and a generic may take a filled object.** `the series of holder of element children` inside `holder of element`, and a function taking `the stack of element s`, were both refused: "'element' is not a defined type". Filling never looked inside `holder of element`, the end of the check resolved the template's own fields as though they were real, and a `stack of number` kept nothing of what filled it, so no call could read `element` off one. It now does all three.
- **Looping over a text points at the chase.** The refusal said only series, maps and stashes can be looped over, and advised defining a series; sets and chases can be too, and a chase is how a text is gone through a character at a time. It now lists all five and, for a text, says how. GRAMMAR's table of what `For each` takes gains the set and the chase.

## [0.26.0] — 2026-09-26

### Added

- **The Cufet lexer, written in Cufet** — `tools/lexer/`, the first piece of the compiler in its own language. `cufet tools/lexer/lexer.cufe <files…>` prints each file's tokens, one per line, and `LexerParityTests` holds it to `src/Lexer/Lexer.cs` token for token — type, line, column and lexeme — over every `.cufe` file in the repository, on both backends, and to the same refusal at the same place for each way a source can be refused. Comments are skipped, not carried: tokens only. Columns count characters where the C# lexer counts UTF-16 units; the test converts.

- **Lessons 2 to 13 of the tutorial — the whole curriculum**, each opening on the refusal a beginner meets first. Lesson 2 keeps several things together — series, maps and records — from a series that mixes kinds. Lesson 3 is absence: a map asked for a key it does not have, what `void` is, and `but void is`. Lesson 4 is choosing and repeating — both forms of `If`, facts, `For each` and a value `Judge` — from a block `If` left without its `Done.` before `Otherwise`. Lesson 5 is borrowing from a book: `math`, `collections`, a pull as a block that ends at its `Done.`, and a book's voidable answer handled as lesson 3 taught. Lesson 6 is words of your own — `Bind`, `Return`, `cast`, a word that gives back nothing, and handing one to `sorted by` — from `area of (4, 5)`, the call shape lesson 5 made natural. Lesson 7 is failure — `or failure` in a word's first line, `Try to:`, `but on failure`, and `or pass the failure off` — from `return a failure` added to lesson 6's `area`. Lesson 8 is objects — fields, methods, `one`, defaults, and unmakers with both of their caveats shown running — from a method that names its fields without `one`. Lesson 9 is lifetimes, taught with `Pull a rabbit.` — a region, what crosses its `Done.` and what cannot, and unmakers at its end — from a series kept past the rabbit that made it. Lesson 10 is reading and writing — files, `the arguments`, and a loop over what is typed — from a file read left unhandled. Lesson 11 is a project — a folder made one by `blueprint.cufe`, `cufet pulls`, and `cufet build` — from a second file its neighbor cannot see. Its project is `examples/garden/`, which the corpus suite runs on both backends, since a lesson spanning files cannot be checked a block at a time. Lesson 12 is a book of your own — `and book`, where a pull looks, `cufet page`, and pinning with `cufet install` — from a book file missing `and book`. Its files are `examples/planting/`. Lesson 13 is modules of your own — books, modules and regions as three claims about a lifetime — from a module pulled as a book, and ends at `Prelude/rabbit.cufe`, one line long. That file's header still said a rabbit was the only region in the language and that letting a person write one was a design mountain; both stopped being true with `and region`, and it is corrected. REFERENCE showed a module pulled as `Pull a book on …`, which is refused; also fixed. A first draft of lesson 3 led in with `converted to number` and was rewritten: void cannot be introduced on its own (`Define x as void.` makes a name that can only ever hold void), so it needs something that produces it, and a map is the plainest producer there is. Writing these lessons is what found the refusals under Fixed below that never said "void" or never said "book". The curriculum in the ROADMAP was revised alongside to thirteen lessons: collections before absence, lifetimes taught with a rabbit before a person declares one, projects before books, and a last lesson on writing modules that ends at `Prelude/rabbit.cufe`, one line long.

- **`examples/circuits/` — a four-valued logic simulator, and the first multi-file example.** Five programs sharing a directory with nothing pulled and no book anywhere: inside a project a directory is a namespace whose files see each other flatly, and `blueprint.cufe` is what makes the directory a project. `examples/` had no multi-file program until now, so the arc shipped on 2026-09-20 had exactly one witness in the repository.

  ★★ **It settles a ROADMAP question: a circuit is a VALUE, not a pipeline.** The decider is feedback — a latch is two gates wired into each other's inputs, so there is no end to push from, and a pipeline cannot express a cycle. Holding the whole state, recomputing every gate from one snapshot and repeating to a fixed point handles cycles as ordinary circuits that take more rounds, or that never settle at all; a ring oscillator is the honest example of the second, and `x` is the right answer for it rather than a hang.

  ★ **Signals are four-valued because hardware is** — `0`, `1`, `x`, `z`, with Verilog's tables. ⚠ The tables are an EXTERNAL answer key, which most of the corpus lacks: they are in the standard and nobody here invented them. `0 and x` is `0`, not `x` — a grounded input pins an AND gate low whatever the other turns out to be — and that entry is the one a from-scratch derivation gets wrong. `z` earns its place twice over: a tri-state bus needs a driver able to say "not me", and without it two drivers on one wire are always contention.

  ★ **The 4-bit ripple-carry adder is checked against arithmetic over all 256 input pairs**, so the gate-level answer is compared with something that is not the gate-level answer.

  ⚠⚠ **NAND is a primitive here, and finding out why was the sharpest thing the program taught.** An AND feeding a NOT is not the same circuit as a NAND: it has an internal wire between them, and in a latch that wire is a second state node nobody seeds. Started from rest it is floating, and on the first round it overwrites the value the latch was holding — so a latch built that way cannot remember anything. It printed `x` where it should have printed what it was given, directly under prose claiming it would remember.

- **`sorted by <function>` — sorting by a computed key.** The name after `sorted by` may now be a function that takes one element and gives back a number or text, and a function can be written in place: `words sorted by a function given (the text word): Return the length of word. Done`. A series of text could not be sorted by length before, because there was no field to name. `in reverse` and stability work as they do for fields.

  **A name that is both a field of the element and a function is refused**, rather than one of them winning. That changes one existing behavior: such a program used to sort by the field, silently. The refusal shows how to write the function in place to say which is meant.

  The key function runs exactly once per element, in order, before anything is compared, on both backends. The compiled sort computes its keys up front to match the interpreter; calling the function inside the comparison would have run it many more times, in a different order.

  **`examples/parsing/precedence.cufe` is its first real program**: it orders versions by semver.org's precedence rules and checks the result against the spec's own worked examples, kept in `examples/assets/precedence.txt`. Sorting versions as text gets `1.0.0-beta.11` before `1.0.0-beta.2` and `1.0.0` before its own pre-releases; a text key whose ordinary order is precedence gets both right.

### Changed

- **Blueprints are written as one returned series of steps.** BOOKS.md's example, `tools/blueprint.cufe` and `examples/circuits/blueprint.cufe` built their steps up one at a time (`Define work …`, `Insert … into work`, `Return work`), though returning a series literal already worked and DESIGN.md already named it the settled spelling. Steps and pins now read the same way. Building the series up is still right when the steps are computed, and BOOKS.md says so.

- **Three more reserved words given back: `length`, `size` and `contents`** — ordinary names again, as variables, parameters, record fields and loop iterators.

  ★★ **They needed a SECOND mechanism, and the audit's rule could not free them.** Their shape is `the <word> of <x>`, which NAMED FIELD ACCESS claims before the expression switch ever runs — so no lookahead frees them however mandatory the `of` is. What does is the TARGET'S TYPE, decided in the checker: text has a length, a map has a size, and on anything else the name is an ordinary field. `the rows of <matrix>` and `the width of <bits>` were already resolved exactly this way; these two just stopped being the exception. ⚠ An object with its own `length` field wins over the built-in reading, which is what makes giving the name back true rather than nominal.

  ★ **`contents` came a THIRD way**, and it generalized a rule rather than adding a case: the TARGET of a field access has to be an expression, and `the contents of the DIRECTORY <path>` puts a keyword there. `the directory <path>` is not an expression standing alone, so `contents` could never have been a field name in that shape. This is the same predicate the named-argument fix above uses, now asked at the field-access gate too.

  ⚠⚠ **Freeing a word costs its ERROR MESSAGES, and that is the half that would have gone unnoticed.** As keywords these owned their refusals — *"'the length of' works on text only … for series, use 'the number of series'"*. Freed and left alone, `the length of scores` answers *"that isn't a record or object"*: true, and it sends the reader nowhere. The messages moved with the words, word for word, and are pinned.

  ★ `TextLength` and `MapSize` are GONE as AST nodes — nothing could produce them any more, and the corpus had just deleted four dead `TokenType` members for the same reason. One representation, resolved by type, the way `rows` always was.

  ⚠ **`position` stays reserved and cannot be freed by any of the three routes.** Its shape is `the position of <needle> in <haystack>`, and the `in` that distinguishes it sits after a whole expression — nothing adjacent decides it, and the parse fails before any type is known.

- **Eight reserved words given back** — `characters`, `delivery`, `entry`, `key`, `interrupt`, `environment`, `read` and `channel` are ordinary names again, usable as variables, parameters, record fields and loop iterators.

  ★★ **No new rule was invented.** `Parser.EffectiveType` already stated the test — *only a word whose shape has a MANDATORY distinguishing token can be freed* — and these eight each have one immediately after them: `from` for `characters` and `delivery`, `for` for `entry` and `key`, `of` for `channel`, `is` for `interrupt`, `variable` for `environment`, `line`/`all` for `read`. A variable of the same name never produces that shape, so the lookahead is total.

  ★ **Four of them had already cost a rename in this repository's own code** — `channel`, `key`, `entry` and `interrupt`, the last two while writing `tools/snake/`. A reserved word is taken from every program forever, as a variable AND a field AND a parameter, whether or not any program wants the feature that asked for it.

  ⚠⚠ **`length`, `size`, `contents` and `position` were tried and deliberately left reserved.** They take a mandatory `of` too, but their shape is `the <word> of <x>` — which the NAMED FIELD ACCESS path claims before the expression switch ever runs. The prelude's own `the length of` broke on the first build and said so. Freeing them needs type-directed resolution in the checker, the interpreter and the compiler, the way `rows` and `columns` already resolve; that is a separate piece of work, not an oversight. ⚠ `range` and `replace` cannot be freed by this rule at all: their `to` and `with` come after an expression, so nothing ADJACENT distinguishes them.

### Fixed

- **A fallible call written as a statement inside `Try to:` now reaches `In case of failure`.** `Cast shallow on (0).` dropped the failure and ran the next line as though the call had worked, on both backends alike — so the oracle had nothing to compare. The same call written in a `Define` always reached the handler. Found by the Cufet-in-Cufet lexer, whose errors unwind through methods called for their effect.

- **Brackets end a possessive.** `item (one's cursor) of held` was refused with *"expected Of"*: the book-call form (`math's floor of x`) read `of held` as the argument of `one's cursor`, straight through the closing bracket.

- **A value that might be void, used where only one that is there will do, now says "void".** Five places refused this, each in its own words, and none mentioned void or `but void is`. `carrots + 1` said *"arithmetic requires numbers on both sides"* to someone who believed `carrots` was a number; ordering said much the same; assigning it advised defining a new name; a hole listed what *can* be converted to text, `chase` included; and joining advised `converted to text`, which then refused in turn. All five now say the value might be void and show the fix in the shape that was written: `(carrots but void is 0)`, `{carrots but void is 0}`, `(carrots but void is 0) converted to text`, or `The total becomes carrots but void is 0`. `If carrots is not void:` is offered as well when the value is a plain name. **The brackets are said out loud**, because `carrots but void is 0 + 1` reads the default as `0 + 1` and prints the wrong number without complaint. Found by trying to write the tutorial's lesson on absence. A refusal also quotes a map lookup, `converted to number` and `the position of` as written, where it used to say `<expression>` — of the commonest source of void there is.

- **The `Otherwise` of `If x is void` now reads `x` as present.** `If x is not void` has always narrowed its own arm; its mirror did not narrow the `Otherwise`, which is reached only when `x` is there, so `Otherwise, state "{spacing}".` was refused. Fixed in the checker and, since the compiler keeps its own copy of the rule, there too — an oracle test holds the two together.

- **`void` can be written as a type, and a voidable can be judged.** `x is a void`, `(number or void)` and a `Judge` arm `A void, …` were all refused as *"expected type name"*: everything past the parser already expected void as a type, and nothing produced one. A `Judge` over a voidable now treats it as the two cases it is, so `A number` and `A void` cover it with no `Otherwise`, and a missing one is named. The compiler had no lowering for a `Judge` whose subject is not a closed union and now tests `.has` for a voidable; an oracle test holds the two backends together. Found by writing the tutorial's lesson on choosing.

- **`at` can be used as an index.** `at` is a free name, but `item at of digits` was read as the matrix form `item at (row, column) of m` on the word alone. The matrix form now needs its bracket.

- **A book is pulled, not made.** `a new planting`, where `planting` is a book of your own, was accepted and gave a value with nothing behind it; it is now refused and says to pull it. The bundled books were already refused, but told to *"Write 'Pull math.'"* — which is itself refused, since a book is pulled as `Pull a book on math.`; that advice is corrected too.

- **A book of your own is treated like a bundled one.** Using it without a pull said *"'planting' isn't defined … Define it first"*; it now gets lesson 5's *"is a book, and it is not pulled here"*. And a book file that declares its object without `and book` was refused with a message describing that very file as where a book should go; it now says to add `and book`.

- **A voidable passed as an argument says "void".** *"Change argument 2 to a number"* was all it said; it now joins the other void refusals and shows `but void is`. All three found by writing the tutorial's lesson on books.

- **A name declared in a file beside this one says the folder is not a project.** `a new bed { … }` with `bed` defined in `beds.cufe` next door was told *"'bed' is not a defined object type … Define the object type first"*. Outside a project a folder's files do not see each other, and the refusal now says so, names the file, and says a `blueprint.cufe` makes the folder a project. The same for a function cast from a neighbor. Found by writing the tutorial's lesson on projects.

- **`If x is void, stop.` now narrows `x`, as `return` always did.** A guard whose body returns lets the lines after it treat `x` as present; `stop`, `skip` and `Exit` leave just as surely and were not counted — so REFERENCE's own input loop, `If line is void, stop.`, left `line` voidable on the next line, and a hole there was refused with advice to check first. The compiler keeps its own copy of the rule and had the same gap; both now count all four, and agree. Found by writing the tutorial's lesson on input. **A workaround for the old gap is now refused**, because it has become redundant: after `If value is void: … Exit with 2. Done.`, `value but void is 0` puts a default on something that can no longer be void, and `but void is` on a plain value is refused as it always was. Delete the default. `examples/algorithms/beamforming.cufe` carried exactly this and has been updated.

- **Reading or writing a piece of text says to add `the file`.** `read all from "notes.txt"` and `Write … to "notes.txt"` advised opening a STREAM. They now say: if it names a file, write `the file` in front of it.

- **A name used after its block ended says so.** A name defined inside an `If`, a loop or a rabbit and used after that block's `Done.` was told *"'picked' isn't defined … Define it first"* — to someone who had, two lines up. It now says the name was defined on that line, inside a block that has ended, and that a name lasts until its block's `Done.`. Found by writing the tutorial's lesson on lifetimes.

- **A method named without being called is refused before the program runs.** `State front's area.`, where `area` is a method, CHECKED CLEAN — then the interpreter died looking for a field named `area`, and the compiler refused with *"'bed' has no member 'area'"*. A possessive naming a method is now valid only as what a `cast` calls, and anywhere else says to call it: `cast front's area`. Found by writing the tutorial's lesson on objects.

- **A field used bare inside a method says to go through `one`.** `Return width * depth.` inside a method of `bed` said *"'width' isn't defined"* and advised declaring it as a MODULE. It now says `width` is a field of `bed`, reached as `one's width`.

- **Returning a failure from a word that did not say it can fail points at the declaration.** The advice was *"Change the returned value to a number"* — telling someone who wanted the word to be able to fail to stop failing. It now says to declare it `Bind number or failure to …`. Found by writing the tutorial's lesson on failure.

- **Three shapes of call and field read now say what they are.** `area(4, 5)` and `area of (4, 5)` answered *"expected '.', got LParen"* and *"got Of"*, naming a token type at someone who had written the call shape of every other language, or the one lesson 5 teaches for a book. They now say that a function of your own is called with `cast area on (…)`. `carrots of hopper` — a field read without its `the` — now says so too. Found by writing the tutorial's lesson on functions.

- **A map mixing kinds of value said "numbers values".** It now says "number values".

- **A book used where it is not pulled is called a book.** `math's square-root of (16)` with no pull — or after the pull's `Done.` — was told *"'math' isn't defined … Define it first: 'Define math as <value>.'"*, advice to make a variable named after the book. It now says `math` is a book that is not pulled here, and that a pull lasts until its `Done.`. A void refusal also quotes a book call as written, `collections's maximum of (baskets)`, instead of `<expression>`. Both found by writing the tutorial's lesson on books.

- **Keeping a value past the end of its region no longer mentions a rabbit.** The advice said *"move the container inside the rabbit block"*, from before a person could write a region, and a program whose only region was one it had declared was told about a rabbit it never pulled. It now says to declare the container inside that region, or make the value before the region opens.

- **A file `cufet` cannot read is explained in Cufet's voice, not .NET's.** Every command that takes a file (`cufet <file>`, `check`, `build`, `pulls`, `emit-c`, `tokens`, `page`) passed the runtime's own words through: *"Could not find a part of the path 'C:\…'"* for a missing folder, and a blueprint step running `cufet build x.cufe` repeated them under the step's name. Now it says whether the file or its folder is missing and where it looked, which matters because a relative path starts from where `cufet` was run. **Naming a folder instead of a file crashed `check` and `build` with a .NET stack trace**, because Windows reports that as a permission error and those commands caught only file errors; plain `cufet <folder>` claimed access was denied. All of these now say it is a folder. BOOKS.md now states that a blueprint's paths are relative to the project root, which was true but written down nowhere.

- **A blueprint step whose need is missing is refused before it runs.** BOOKS.md said a need is a path that must exist first, but the step ran anyway and failed in its own command's words, which named neither the step nor the path. Now `cufet build` stops with the step and the path, and says which of two things happened: no step makes that path, so it had to be there before the build; or the step that promised to make it ran and did not.

- **The old `Add … to` statement is told what it became.** Since `Add <x> to <series>` was renamed `Insert <x> into <series>`, `add` has been an ordinary name, so `Add 4 to scores.` reached the rule for names and was told only *"identifier 'Add' must start with a lowercase letter"* — true, and no help to anyone writing the old form. It now says `Add` became `Insert … into` and shows the rewritten line. Lowercase `add` is still an ordinary name.

- **A caught fault inside a call's argument used up the interpreter's call depth for good.** The interpreter raises its depth before evaluating a function's or method's arguments, and lowered it only once the body had run. An argument that faulted, such as `cast twice on (1 / zero)`, left the depth one level too high, and a program that caught the fault and carried on leaked a level every time. After 600 such catches, a 500-deep recursion was refused interpreted (*"went deeper than 1000 calls"*) and printed `500` compiled. The depth is now given back when an argument faults. The compiled side was never affected.

- **A noun phrase with a connective in it could not be a call argument or a record field.** `cast twice on (the entry for "a" in ages but void is 0)` was refused with *"expected expression, got For"*, and so was `the characters from 1 to 2 of <text>` and `the delivery from <channel>`. The argument list read `the entry` as a NAMED ARGUMENT called `entry` and then tried to parse `for "a" in ages` as its value.

  ★★ **The rule that settles it was already written down and already correct** — a named argument is `the <name> <value>`, so a token that cannot BEGIN a value means what came before was an expression, not a name. It was applied to the symbol operators only; the word-shaped connectives (`for`, `from`, `is`, `joined`, …) cannot begin a value either. Finishing the list is the whole fix — `Parser.CannotBeginAValue`.

  ⚠ MEASURED as PRE-EXISTING against the installed 0.25.0 before anything was changed, so it is not fallout from the reserved words given back above. ★ Found by writing `examples/circuits/`: a map lookup passed to a function is not an exotic thing to write, and it came up within minutes.

- **`GRAMMAR.md` §1 was wrong in both directions, and now has a test.** §1 opens by promising it lists every word that cannot be a variable name. MEASURED: **ten reserved words were missing from it** — the whole concurrency family, `channel` among them — so a reader checking the list before naming a variable `channel` was told it was free. Five words freed on 2026-09-12 (`at`, `rows`, `columns`, `matrix`, `filled`) were still listed as taken, along with four token names that do not exist (`At`, `RowsKw`, `ColumnsKw`, `FilledKw`). `arguments` was listed as BOTH reserved and contextual.

  ★★ `ReservedWordDriftTests` now pins §1 against the lexer in both directions, by RUNNING the lexer rather than trusting a list. ⚠ This document had drifted this way before — see the sweep recorded further down this file — which is why it gets a test and not just a correction.

- **Four dead `TokenType` members removed** — `Book`, `Books`, `Rabbit` and `Ordinal` were declared and referenced nowhere in `src`, `tests` or `editors`. They cost no name, but each carried a doc comment asserting a reservation that had been deliberately removed, directly contradicting the lexer's own comment explaining why those words are free.

  ★ The full audit found **no dead keywords** — every one of the 132 lexer literals is consumed by the parser, so the `descend` case of 2026-09-19 does not repeat.

## [0.25.0] — 2026-09-22

### Added

- **`the output`** — standard output as a `writable stream of text`, so a program can write part of a line. `Write "name> " to the output.`

  ★★ **The other half of `the input`, and almost entirely already built.** `Write <text> to
  <stream>.`, the `writable stream of text` type and the static direction check all existed for
  file streams; what was missing was the name. So reading from `the output` is refused by machinery nobody wrote for it, and `State` keeps its job — ending the line.

  ★ **It flushes on every write**, because a prompt has to appear before the read that follows it. ⚠ MEASURED: on the interpreted side that flush is insurance, since .NET already auto-flushes `Console.Out`; the COMPILED side genuinely needs it, and a test that reads the prompt before answering it fails in twenty seconds without it.

  ★ **`terminals`'s `put` is no longer C.** It was an axiom for one reason — nothing else could write to standard output — and is now a single `Write … to the output.` That also takes it out of the axiom-output hole: an axiom writes with C's own stdout, past whatever writer the interpreter was handed.

  ⚠⚠ **BREAKING: `output` is no longer available as a variable name.** `Define output as 42.` is refused, the way `Define input as …` always has been. That reverses a decision the language had deliberately made and pinned with four tests — one of them warning that if `output` ever came back a keyword, "someone's variable is painted as language syntax". It is a NAME rather than a keyword, so the warning still holds; what changed is that the name is now taken.

  ★ The contextual rule those tests really guarded is untouched: `output becomes …` still parses as a reassignment and `output | …` as the left of a pipe. Both are now refused by the TYPE checker rather than the parser, which is what proves it. ⚠ The word still means "send downstream" inside a pipe stage — `input` has always carried the same pair.

- **`terminals` hands out cursor control** — `screen-on` (make the terminal act on sequences; Windows needs telling, POSIX does not), and `screen-taken` / `screen-returned` / `home` / `cleared` / `cursor-hidden` / `cursor-shown` as TEXT to print.

  ★★ **The first place this project uses ANSI, and the line is worth seeing.** `back-up` and `redraw` move the cursor with BACKSPACES, deliberately, because every terminal that has ever existed understands one. A backspace cannot move UP — so a display of more than one line is the first thing that cannot be drawn that way.

  ★★ **`screen-taken` is the alternate screen**, what `vim` and `less` use. Drawing into the ordinary screen means sharing it: the terminal pins its viewport to the bottom, so the top of a tall picture sits above the fold and scrolling up to look is not something you can do while a game is running. A page of its own has none of that, and hands the terminal back untouched.

  ⚠ **They are TEXT, not actions**, for two reasons. One write per line never shows a half-drawn frame — same reason `back-up` builds a single string. And `put` is an axiom, whose writes the interpreter's own output never sees, so a frame drawn with it would be invisible to half the oracle.

- **Snake, in `tools/snake/`** — seven files, arrow keys, apples, and a wall that ends it. Not a language change: it is the first program written to the directory-namespace rule, and finding out what that rule costs to USE was the point of writing it.

  ★★ **One code path, playable and deterministic at once.** There is no demo mode and no `if anybody is watching`: steering is read only when a key is ALREADY waiting, so an unattended run is a game nobody steers — it goes right, eats what is in its way, hits the wall. Both backends print the identical frames, so it sits in the corpus with no skip-list entry.

  ⚠⚠ MEASURED, and it is what makes that work: with input closed, POSIX `select` reports stdin READABLE and `read-key` answers -1 at once, while Windows `_kbhit` answers 0. The two platforms disagree about whether a key is waiting and agree about what was typed — nothing — so the loop treats -1 as "stop listening" rather than as a keypress.

  ★ Apples follow a FIXED course rather than `chance`, which would put the game beside `markov.cufe` where the only thing left to check is that it builds. A snake game is hard because the snake is in the way, not because the apple is a surprise.

- **`cufet check --as=<path>` and `cufet tokens --as=<path>`** — check this text as though it were that file. The text still comes from the file given; what `--as` changes is where the program is RESOLVED and what the report is named after.

  ★★ **The file being read and the file it stands for are two questions**, and until directory namespaces they had one answer. An editor checking UNSAVED text writes it to a scratch file, and a program's neighbors, its namespaces and its `books/` folder are all found from the directory the file is in — so a scratch copy in the temp directory is a different program, checked with no project at all. MEASURED: `tools/snake/serpent.cufe` copied out of its directory answers *"'spot' is not a defined type"*; with `--as` it answers *"No problems found"*.

  ⚠ The first value-taking flag in the CLI, written `--as=<path>` so the rule "exactly one argument is not a flag, and it is the file" survives. `--as` with no value is refused.

  ★ The VS Code extension passes it for `check`, semantic tokens and hover. An UNTITLED document gets no `--as` — there is no project it belongs to yet, and that is the truth about it.

- **A directory is a namespace.** Inside a project — a tree with `blueprint.cufe` at its root — the files of one directory share a single top-level scope with nothing pulled between them, and another directory is reached by qualifying it: `terminals's read-key`. A repeated top-level name within one directory is refused, naming both files.

  ★★ **It removes a whole layer, rather than adding one.** A folder's files already are a group of declarations under one name; `and book` said that a second time, and a `Pull` between two files of one folder said it a third. The `tools/` tree migrated to this with **no pull left between any two files in the project** — and the nineteen `terminals's put` call sites in the shell and the REPL are spelled exactly as they were, because the pull line was the only thing that went.

  ★★ **`Pull`, books and modules are unchanged and still legal inside a project** — there is simply nothing left for one to do there. What they are FOR is a book in `books/`, which is someone else's code, and a region's lifetime. Both are boundaries a qualification cannot cross.

  ⚠ **Gated on a blueprint above the file**, so a `.cufe` with no project over it behaves exactly as it did. That gate is what let this land without touching `examples/`, where top-level name collisions between files in one directory are everywhere and no directory is a project.

  ⚠ **A plain `Define` is a value binding, not a name the directory offers**; `permanently` is the word that makes a constant shared. Two programs in one directory may each have their own `asking` — and neither runs the other's.

  ⚠ **Only the file you run runs.** A neighbor contributes its declarations and nothing else.

- **`terminals` hands out `key-waiting` and `read-key`** — ask whether a keypress is already there, and read one when it is. `_kbhit()` on Windows, `select()` with a zero timeout on POSIX.

  ★ **`read-key` already existed**, decoding arrows, Ctrl-C and printables to numbers a program can read without knowing what machine it is on; it was simply private, because the book's only consumer was a line editor. What is new is the non-blocking question beside it.

  ⚠ **Why it was needed at all:** `raw-on` sets `VMIN = 1`, so `read-key` WAITS. That is right for a line editor, which has nothing to do until somebody types, and wrong for a program with its own clock, which must act on every tick whether a key came or not. `typed` is still the answer whenever a whole LINE is what you want — reading keys yourself gets you none of the line editor.

- **Fields with a default** — `the number age with default 0`, in the same trailing place `permanently` goes. A construction site may leave the field out.

  ★★ **The invariant is kept, not loosened.** Every field is still set on every object — an object has no unset state. What changed is only who wrote the value down. Defaults are per-field and opt-in; a field without one is exactly as mandatory as it was.

  ⚠ **The default is filled in at each construction site, not computed once at the definition**, so `with default a series of number` gives every object its OWN series. That is the mutable-default trap answered by construction rather than by a rule, and the doc example asserting `1 / 0` is checked by the doc suite.

  ★ Neither backend learns that defaults exist: the checker fills them onto the literal and each backend appends one list. A mismatched default is refused where the TYPE is defined rather than where an object is built — that is the sentence that is wrong. `default` costs no reserved word.

- **`and region` — a lifetime a person can write.** `Define object workspace with () and region.` Pulling one opens an arena scope closed by its `Done.`, and it can be told to bury.

  ★★ **`rabbit` is now an instance of the rule rather than an exception to it.** It was the only object in the language that owned a region, and it did not get that by being a module — `Pull a rabbit` was its own AST node emitting `cufet_arena_push()`. So the settled line *a module may own a lifetime, a book may not* had no teeth: nothing else owned one. `Prelude/rabbit.cufe` says `and region` now, so its regionhood is a line in Cufet instead of a branch in the compiler.

  ★ **The soundness story cost nothing.** Every rule that keeps a rabbit sound is depth arithmetic, so one increment at a region pull buys the whole outward-only invariant — storing a region-scoped value where it would outlive its region is refused on a type you wrote exactly as it is on a rabbit.

  ★ **A bury asks whether its agent OWNS a region**, not whether it is the rabbit. That was one sentence while the rabbit was the only region; it is two now.

  ⚠ Not included: tasks. `Have <rabbit> start a task` still requires a rabbit — a region owns memory, not threads, and widening it has a structured-join guarantee to preserve.

- **`Make the directory <path>.`, `Remove the file <path>.`, `Remove the directory <path>.`** — the three things the language could not do. It could read a file, write a file and list a directory, and could neither create nor remove one.

  ★★ **The axiom campaign's second real witness, and it produced no axiom** — there was none to write. Creating a directory is not something the FFI reaches for; it is something the language simply lacked. It was found by building the package manager, which routed around it by keeping the git clone as a cache. That is a real design, and it was also a constraint wearing a decision's clothes.

  ★★ **The refusals are most of what this is.** Making does NOT create missing parents — three directories appearing because one was asked for is exactly the quiet resolution this language declines everywhere else. Removing a directory does NOT take its contents — a recursive delete is the one operation here that can destroy work nobody asked to lose. Making one already there fails rather than quietly doing nothing.

  ★ **Neither spelling cost a reserved word.** `make` is contextual, recognized only at a statement head with `directory` following, so `Define make as "Toyota".` still works. `Remove` was already spent on series mutation, and `file` / `directory` make the two readings decidable.

### Fixed

- **A book's helpers leaked if the file wrapped them in a `Pull`.** The privacy rename walked the FLAT statement list, so anything declared inside a top-level `Pull … Done.` was never renamed — and a `Bind` there is hoisted to a free function by both backends, so whoever pulled the book could call it by name.

  ⚠⚠ MEASURED on two books differing only in that wrapper: the flat one's helper was refused with "isn't defined", and the wrapped one answered `42` to the host. ★ Not a rare shape — a file keeps its declarations inside a pull precisely so a SIGNATURE can name a type that pull introduces, which is exactly how `tools/snake/screen.cufe` was written.

  ★ Both halves now ask `FlattenHoistable`, the one answer to "which scopes is hoisting transparent to", so the names gathered and the declarations renamed cannot disagree. The rename matches by REFERENCE rather than by name, because a local inside some function body may be spelled like a hidden helper and is none of the loader's business.

  ⚠ A plain `Define` inside a pull is still left alone: it is a value binding in that block, not something the host could name. Same line directory namespaces draw.

- **An axiom's newline came out CRLF interpreted and LF compiled, on Windows.** The runtime's own rule is that a TERMINATOR is written deliberately and DATA is passed through untouched, and the compiled program keeps it by putting stdout in binary mode. The interpreter's shim is loaded into its process with its OWN C runtime, which starts stdout in TEXT mode — so the bytes an axiom wrote were not the bytes that came out. The shim now sets binary mode too.

  ★ **Found the day the oracle could first see an axiom's output at all.** One program printing three `State` lines and two axiom lines came out 70 bytes interpreted and 68 compiled. The rule was written down; this path simply never honored it.

- **The editor put a diagnostic on the wrong file.** `cufet check --json` has always reported which file an error is in; the extension parsed that field and threw it away, pinning every diagnostic to the document in front of the reader at the reported LINE NUMBER.

  ⚠⚠ MEASURED: an error in `tools/snake/steering.cufe:18` was shown on line 18 of `snake.cufe`, which is a sentence in a comment. Rare while only a PULLED book's error could travel that way; constant once a directory became a namespace and every neighbor was part of the program.

  ★ A check now also takes back the entries its previous run put on OTHER files — without that a fixed error is immortal, because nothing ever overwrites it — and saving one file re-checks the other open ones, since a neighbor's diagnostics can be fixed or broken by an edit elsewhere.

- **A declaration inside a pull could not name the pulled module's carried type in its SIGNATURE.** `Pull a book on board.` around `Bind text to draw, given (the spot which):` was refused with *"'spot' is not a defined type"* — while a body two lines below could use `spot` freely. That split is what named the cause: `Pass1Hoist` walks the whole program and gathers every signature before any pull scope exists, so the short name a pull introduces was not there yet. Carried names are now rewritten to their lifted form inside a pull's body, before the hoist, so the hoist meets an ordinary top-level declaration.

  ★★ **It is what layering IS.** A view or a controller takes the model's type as a parameter, so without this a program could split into FILES but not into LAYERS. `tools/snake` had to keep its drawing in the main program and say so in a comment; the view is now its own file.

  ⚠ **A type the block declares ITSELF is left alone**, or the rewrite would silently retype it.

  ⚠ **Deferring the resolution is not the fix, and was tried first.** Leaving the name for a later pass — the way a builtin book's type is left alone — made the checker accept it and the code generator crash on the unlifted name, turning a clear refusal into an internal error.

- **An axiom's name captured every later binding of that name, compiled only.** `Define c-language number pressed as […]` put `pressed` in a table keyed on the bare name that nothing ever cleared, so a later `Define pressed as 5.` emitted the axiom's thunk in place of the local. Interpreted the program was correct; compiled, gcc refused the generated C and the message blamed the compiler.

  ★★ **The declaration could be inside a book the program merely PULLED.** `tools/terminals.cufe` declares six axiom values inside its own method bodies, so `Pull a book on terminals.` silently poisoned `written`, `attached`, `engaged`, `restored`, `key-ready` and `pressed` for the pulling program — names absent from its interface, and exactly what the loader's *"the file is what hides"* rule promises cannot happen. Plain locals in the same book never leaked; only axiom names.

  ★ **The fix is the guard its neighbors already had.** The named-function branch beside it and the deferred-module branch below it both ask whether the name still means what their map thinks. This arm did not, so it now keeps the axiom only while the binding is still an axiom.

  ⚠ Found by writing a program, and it bit for real within the hour: adding `key-waiting` to `terminals` introduced an axiom value named `ready`, and `tools/repl.cufe` has `Define ready as ""` — the REPL stopped compiling.

- **A file that declared a module and pulled it loaded ITSELF.** `workshop.cufe` declaring `Define object workshop with () and region.` and then `Pull workshop.` was refused with *"'workshop' does something at its top level, so it cannot be pulled"* — the pull had resolved to the file doing the pulling, and the message pointed at the file when the writer meant the declaration a few lines up.

  ★ **The documented order was right; a step in it never ran.** REFERENCE lists *"a bundled book, then a module defined here, then `‹name›.cufe` beside the file that pulls it"*. The loader asks the checker whether a name is already known, and that question reads the object table — which at load time holds only the prelude, because the program's own declarations are gathered later by the hoist. So "defined here" never matched anything and every pull went to disk.

  ⚠ Narrow by design: only a **module-conforming** declaration counts. A plain object sharing a name with a book still shadows it and the pull is still refused, which is long-standing behavior and measured unchanged.

  ★ Found by writing an ordinary program — an example about a `workshop` wants to live in `workshop.cufe`, which was the one name that could not work.

- **A rabbit unmade its own objects before joining its tasks.** The rabbit body's `cufet_run_unmakers_to` was emitted inside the body's block and the structured join came after it, so the compiled order was `pthread_create` → destroy the rabbit's objects → `pthread_join`. The interpreter does the opposite and is right: join first, close the scope second. The run is now deferred to after the join.

  ★ **An ordering bug in what it prints, an ownership bug in what it permits.** A rabbit-local object with an unmaker was destroyed while the tasks that could still read it were running. Only the printing half is visible to a test: a task capturing such an object printed `saw 7 / closed 7` interpreted and `closed 7 / saw 7` compiled. Deterministic rather than racy — thread start-up reliably loses to the few instructions between the create and the run — and it reproduces back to 0.23.0.

  ⚠ **Found by a test written for something else**, and by a program rather than by the suite — 1015 compiler tests had run over this for months without noticing.

- **A suspension inside a lambda was a live divergence.** `check` said the program was clean, the interpreter ran it with the suspension silently inert, and the compiler died on its own internal safety valve — *"reached the code generator untransformed"*. It is now refused when the program is checked, so both backends refuse the same program and say the same thing.

  ★★ **It fell through every net, and the net was right.** The detection walk treats a lambda as OPAQUE on purpose — a nested function's statements belong to it, not to the body being rewritten — so a suspension inside one was correctly not attributed to the enclosing function, and then nothing asked the lambda itself. Two correct rules with a gap between them.

  ⚠ **Both spellings did it**, measured on both backends. No test in the suite put a suspension inside a lambda, so the oracle could not see it.

  ★ The refusal points at the suspension rather than at the lambda — that is the line a reader goes and changes.

- **Lesson one of the tutorial taught a refusal shape the language does not have.** It said *"that message has four parts, and every refusal in Cufet has the same four"*, and named the fourth as an example. MEASURED across all 340 refusal sites: 18 say *"For example"* and 71 show a concrete shape at all — so the claim held for about one refusal in five, in the lesson whose whole subject is reading refusals.

  ★ The real shape is FIVE parts, three always present and two optional: the rule, *sometimes* why that is the rule, what you did, what to do, and *sometimes* an example. The explanation is absent in 248 of 340 and the example in 269. The lesson says so now, and says why a shorter message is not a worse one.

  ⚠⚠ **The claim had PROPAGATED from a comment that said MEASURED.** It was measured on a handful of broken programs written to choose a first lesson, then stated flatly, and from there reached the tutorial and two more comments. All four corrected; the origin now records what its sample actually was.

- **Writing into a directory that does not exist said the FILE was not found.** Nothing was being looked for — you were writing — and the thing that was missing was never named. It now says *"the directory for '‹path›' does not exist"*.

  ★ A write cannot fail because the file is missing; it creates one. So a not-found on a write can only mean the directory, and both backends tell the two apart by the OPERATION rather than by inspecting the path — which is what keeps them identical with no parent-path computation to diverge on.

## [0.24.0] — 2026-09-18

### Added

- **`cufet install` — fetches the books a project pins, the books THOSE books pin, and so on.** Each source is cloned once into `books/.cufet-cache/<name>` and the pinned file is written to `books/<name>.cufe`, where a pull already looks. A blueprint that pins nothing says so and succeeds; a directory with no blueprint is refused with where it looked.

  ★★ **A project pins what it uses and nothing else.** If a fetched book carries a `blueprint.cufe`, the books it pins are fetched too. Without this a library's private dependencies become part of every consumer's spelling — the exact thing module privacy removed at the language level, reappearing one layer down in the package manager.

  ★★ **A source is a git repo and a COMMIT**, fetched by shelling out to `git`. No registry and no network capability of Cufet's own — publishing a book is `git push` and nothing else. A commit rather than a version string (which would be a second name for the same thing) or a content checksum (which cannot survive a checkout that rewrites line endings).

  ★ `--no-checkout`, then `git show <commit>:<file>`, so the bytes come straight out of the object store and no `core.autocrlf` setting can touch them. There is no working tree at all.

  ⚠ **The clone is KEPT as a cache**, and its location is measured rather than chosen: `Write` does not create parent directories and Cufet cannot make one, so `books/` has to be created by something — and `git clone` creates its target including parents. Deleting `books/` therefore removes everything the installer made, the same escape hatch `.cufet-build` offers the build.

  ⚠⚠ **A fetched blueprint is EXECUTED** — that is how its pins are read, and it is the npm/pip postinstall hazard, taken deliberately so that a blueprint may COMPUTE its pins rather than only spell them out. Installing a book runs code from its repository, so the installer NAMES each blueprint before running it and `docs/BOOKS.md` states the hazard where a reader will meet it. ⚠ It is also a deliberate exception to `blueprint.cufe`'s own rule that only its LOCATION is read and never its contents — a rule about the LOADER, which still holds there.

  ★★ **What a pin MEANS stays in Cufet; how a pin is FETCHED moved to C#.** The `pin` type and the blueprint declaring them are the language's half, and `bp-pins` is the seam: a blueprint is asked what it pins by running it and reading the tab-separated lines it prints. The fetch is a CLOSURE over a graph, and a loop written half in each language is a loop nobody can read. ⚠ The Cufet `bp-fetch` of the previous slice was right for one flat list and stopped being right the moment it had to recurse.

  ⚠⚠ **One book per NAME, so a name pinned twice to different commits is refused**, naming both pins and who wrote each. Exact pins force a SELECTION and there is nobody but the author to make it — picking "the newer" would need an ordering commits do not have. Two books wanting the same book at the SAME commit is agreement, and costs one fetch.

  ★ **Pins cannot form a cycle**, and that is a finding rather than an untested case: a commit cannot contain its own sha, so B cannot be committed pinning an A that does not exist until B does. Exact pins are acyclic by construction, for the same reason a git history is.

  ⚠ Whether a project pins anything is asked of the PARSED file, not of the run. A blueprint with no pins has no `books` binding at all, so casting it would refuse with *"'books' isn't defined"* — a message about the language for something that is simply the ordinary case.

- **`blueprints` introduces `pin`** — one book a project depends on, held at one commit: `the name`, `the source`, `the commit`. A name for a SHAPE, the same treatment `step` gets, so a blueprint does not spell three fields out for every dependency.

  ★ A commit SHA rather than a version string or a content checksum, and that is the decision the rest of the package manager hangs off. A version string would be a second name for the commit. A content checksum cannot survive `git`: MEASURED, this repo has `core.autocrlf=true` and no `.gitattributes`, so a clone rewrites line endings and a fetched book's bytes differ from the publisher's. A sha names the commit, not the working tree.

- **`docs/TUTORIAL.md` — a way IN to the language, starting with lesson one.** It teaches DEBUGGING FIRST: the lesson opens on a program that does not work, and the refusal is read line by line before anything is fixed. The first thing anybody meets in a new language is a refusal, and Cufet's are written to be read — so lesson one is a table of a refusal's four parts.

  ★ Every program in it is run by the suite and every message beneath one is compared to what the language actually says — the refusal, the fixed version, and the interpolated version alike. A lesson cannot drift from the language without the suite going red.

  ⚠ Plain prose, no framing story, and no game. Both were considered and are recorded in the roadmap rather than built: the tutorial's job is to teach the language, and a narrative is a separate appetite that can be added to lessons that already work.

  ⚠⚠ Its first draft claimed to be verified and WAS NOT: an `output` block must open on the line IMMEDIATELY after the previous fence closes, and one blank line between them made both pairs skip in silence. Every sabotage passed. That is exactly the failure this pinning exists to prevent, met on the first document to use it, and the rule is now written where the tags are described.

- **A documented REFUSAL is now checked against what the language actually says.** `cufet-refused` proved only that a counter-example STAYS refused; the message printed beside it was quoted and believed. An `output` block placed under one is now compared to the real refusal, the mirror of the pairing that already checks a program's printed output.

  ★★ It matters most for what comes next. The tutorial is DEBUGGING-FIRST — its first lesson is a four-part error message, read line by line — so the error text is not an aside there, it is the lesson. Writing lessons against text nothing verifies would be building the one part of this project's documentation that can lie.

  ⚠ It compares the WORDS, not the layout: every non-empty line, trimmed, in order. The exception carries the message unindented, the CLI indents continuation lines when it prints, and a playground will differ again — so pinning indentation would fail a doc that shows what a reader actually SEES. A message that gains a sentence, loses a hint or renames a type still fails.

  ★ `REFERENCE.md`'s mixed-`Judge`-arms example quoted only its headline; it now carries the whole refusal, MEASURED by running it rather than transcribed.

- **`docs/BOOKS.md` is now checked against the books themselves.** Two tests: every public member of every bundled book is named in BOOKS.md, and every member BOOKS.md claims a book provides still exists. Two places telling one story means one is already lying, and nothing made these two agree.

  ★ MEASURED while writing it, and it CORRECTED the roadmap: BOOKS.md and the `///` comments do not "say the same things". BOOKS.md is an inventory plus book-level behavior; the `///` carries per-member semantics that appear nowhere in BOOKS.md. They are complementary, so generated pages for bundled books would replace nothing — the only real staleness was the inventory, which is what these pin. Public surface measured at sixteen.

  ⚠⚠ Two of the test's own bugs are recorded in it, because both looked like findings. Reading members from a CHE✅ED program lost `collections`' `unique`: a generic function's T—PLATE is dropped before either backend runs, so a member that works was not there. And pairing inline code spans across a ``` fence shifted every span after it, reporting `floor`, `exp` and `power` as undocumented while `round` and `pi` passed — from a doc that names all five identically.

- **`examples/language/pennies.cufe` and `basket.cufe` — a book that pulls what it needs.** The counterpart to `bookkeeping.cufe`, which names `math` without pulling it and leaves the debt to whoever pulls the module — the reason `ledger.cufe` has to nest `Pull a book on math.` around `Pull a bookkeeping.` Here the book is written INSIDE the pull it needs, so it keeps it, and the consumer names one book and never hears about `math`.

  ★ The pair is the two halves of one rule, side by side in the same folder: defer when the caller is meant to supply the dependency, pull it yourself when it is an implementation detail. Neither is the fallback — a name is satisfied where it is found.

  ⚠ It is a real demonstration rather than a program that happens to be in two files: with the module fix reverted, `basket.cufe` is REFUSED with *"'pennies' uses 'math', which isn't pulled here"*. MEASURED both ways before it was committed.

- **`cufet pulls <file.cufe> …` — which FILES a file brings in**, so a blueprint need not list dependencies by hand. One `<file>: <pulled>` line per pair, always prefixed however many files are asked about, and nothing at all for a file that pulls none.

  ★★ **Together with directory enumeration, a blueprint can now maintain itself completely.** MEASURED end to end: a blueprint that names no file and no dependency builds a new `.cufe` the moment it appears, rebuilds **only** the file you edited, and rebuilds **both** consumers when the book they share changes. That last pair is the whole point — under-declaring gives a stale build, over-declaring gives one that *looks* like it works, and neither happened.

  ⚠⚠ **It reports what the LOADER RESOLVED**, never a re-reading of the source. Matching `Pull ` by hand over-declares on a comment, which is harmless, and under-declares on any form it does not know — `Pull books on a, and b.`, a nested pull, a name resolved through the project's `books` folder — and an under-declared `need` is a silently stale build.

  ★ Bundled books never appear, by construction rather than by filtering: `math` and `the c-language` are spliced in without ever being paths, so they are not in the source map — which is right, because a `need` must be something that can be hashed. Transitive, because the loader is. ⚠ A file that does not type-check still reports its pulls: `pulls` asks about loading, and a build whose source is momentarily broken must still know what to watch.

### Changed

- **A pulled file is a LIBRARY: its top level may declare, but not act.** Pulling loads a file and runs it, so a `State` at a book's top level printed when somebody pulled it — before their own first line, exit 0, not a word said. Pulling somebody's library ran their program inside your block. That is now refused at the pull, naming the file and the fix.

  ★★ THE RUNNING WAS NEVER THE UN-CUFET PART; THE SILENCE WAS. So a file is a program or a library, which is what Rust and Go both answer, and needs no marker for *"only when I am the one being run"*. The witness is `tools/shell.cufe`: its machinery is worth pulling and its last line starts the shell, so nothing can borrow it. Splitting such a file needs no language feature, and inventing one when a split suffices would be a rule wider than its reason.

  ★ `Define` stays allowed, loose or `permanently`, because a constant is how a library is written. ⚠ The hole that leaves is deliberate — a `Define` whose VALUE acts still runs at pull time, and closing it needs an effect system Cufet does not have and no witness has asked for.

  ⚠⚠ The check descends through `Pull ... Done.` by asking `TypeChecker.FlattenHoistable` rather than walking again: `examples/language/pennies.cufe` keeps its ENTIRE body inside a pull, so a check that stopped at the outermost statement would refuse a file the corpus relies on.

  ★ MEASURED at zero blast radius: every pulled file in the tree and every prelude file was already declarations-only. The rule was universally observed and simply unenforced.

- **A module written inside a pull keeps it, instead of charging its caller.** A module's needs come from the block it is USED in — that is what lets a library file say `math's pi` and leave `math` to whoever pulls it — but the rule was also applied to names the module had already resolved for itself. MEASURED on the first real two-directory project: `canvas` pulls `palette` in its own file, and a program wanting `canvas` still had to write `Pull books on palette, and canvas.` though it never mentions `palette` — a private dependency made part of a public spelling.

  ★★ The rule's own justification never covered this case. It exists because a module's methods run inside the caller's block, so a name the module **cannot** resolve is the caller's to supply — and a module written inside a pull can resolve it. Deferral is untouched: a module that pulls nothing has no provider of its own and still asks its caller, which is the pattern a library file uses.

  ⚠⚠ Both halves had to move together. The checker resolved such a name all along and recorded the need anyway, because the interpreter delivered only what the CALLER pulled — so relaxing the check alone would have turned a refusal into a run-time death, which is the trade this project refuses hardest. A module now rebinds the pulls it was written inside when a method is dispatched, exactly as a function does. Each half is pinned by a test that goes red on its own.

- **A block left open now names itself and points at where it began.** `If`, `Otherwise`, a `Judge` arm, `Try`, `In case of failure`, `In case of exception` and `With … open … as` used to answer `expected Done, got Eof ""` and point at the end of the file — which is never where the mistake is. They now say *"this 'If' opens a block, and the file ended before its 'Done.'"* at the line the `If` is on, which is what `For each` has said all along.

  ★ **It needed no new analysis.** `ParseLoopBody` has always accepted the opening token; six of its seven call sites never passed one. The parser knew which construct was open the whole time.

  ⚠ **The inline-form advice is offered only where an inline form exists.** MEASURED: `If` and `While` take a comma and one statement; `Try` and `With … open … as` do not, and telling someone to write one would send them at something the parser refuses. Those are told only to close the block.

  ⚠ `In case of failure:` opens on the word `In`, so those two arms say what they are rather than naming a preposition.

  ⚠⚠ Found by writing broken programs to pick a first tutorial lesson, which is also how the wider gap surfaced: Cufet's TYPE refusals have four parts — the rule, what you did, the fix, a worked example — and its PARSE refusals mostly have one. That lands where it hurts most, since a beginner leaves a block open long before they mismatch a type. The rest is ROADMAP item 6.


- **And so does a declaration body — `Bind`, a getter, a setter, an unmaker and an overload.** The pass above reached every block STAT—ENT and left every DECLARATION body answering `expected Done, got Eof ""` at the end of the file. `Bind` is the commonest block in the language, so the gap was widest exactly where a beginner meets it first. All six now name the construct and point at its opening line, and the two that open on the word `Bind` say which kind they are: *"this 'Bind unmaking' opens a block"*.

  ★ Each offers the inline form that is right for IT — a value body's is an expression (`Bind number to double, given (the number n), n * 2.`) and a void body's is a statement (`Bind void to greet, State "hi".`), so the two `Bind` branches cannot share one example.

  ⚠ Every inline form quoted in these messages was RUN before it was written into one; the setter's shape took two tries to get right. A refusal that hands someone a line the parser would reject is worse than the mechanical message it replaces.

- **A block left open by the NEXT ARM says so too, not just one left open by the end of the file.** A block-form `If` with no `Done.` before its `Otherwise` answered `expected statement keyword, got Otherwise "Otherwise"`, blamed the `Otherwise`, and never mentioned the `If` still open two lines up. It now points at the `If` and names the arm that arrived: *"this 'If' opens a block, and 'Otherwise' arrived on line 3 before its 'Done.'"*.

  ★ THE LANGUAGE INVITES THIS ONE, which is why the message names both spellings rather than only refusing. The INLINE form takes no `Done.` at all — `examples/basics/fizzbuzz.cufe` is written that way — while the block form needs one before every arm. Two neighboring spellings disagree about it, so the refusal says what each requires.

  ⚠ `Judge` arm bodies go through the same helper and were the same hole; they are fixed with it.

  ⚠⚠ It fires ONLY where `Otherwise` genuinely continues the construct — a stray `Otherwise` inside a `For each` with no `If` open still gets the ordinary message, because reporting the loop as unclosed would be a confident wrong answer. That boundary is pinned by its own test.

- **`Define x = 3.` now teaches, instead of answering `expected As, got Equal "="`.** The educational message for `=` has existed for a long time and fired only in STAT—ENT position (`x = 5.`); the `Define` site — one keyword away, and the likelier of the two for a beginner who is still introducing names — never reached it and named a token type instead.

  ★ It leads with `as` where the statement-position message leads with `becomes`: the writer already typed `Define`, so they have said which of the two they mean, and answering with the other one first would answer a question they did not ask. Both are still offered.

  ⚠ `=` stays comparison everywhere it legitimately is one. The check sits at the `Define` keyword's own `as` slot, not in expression position, so `If x = 3, state "three".` is untouched — pinned by its own test.

- **A reserved word used as a LOOP VARIABLE now says so.** `For each entry in xs` answered `expected In, got Entry "entry"` — a token type, and the wrong slot blamed. It now gets the same sentence every other reserved-word collision gets. MEASURED on `entry`, `key` and `path`: collisions four, seven and eight, all everyday nouns, all in the position a beginner writes first.

  ★ THE EXISTING ME★AGE WAS NARROWER THAN IT LOOKED, and this is why. It fires where the parser D—ANDS an identifier; a loop's iterator name is optional, so a reserved word was never consumed at all and the failure surfaced two tokens later. The fix rests on the rule the message already rested on, read the other way round: the slot takes EVERY identifier, so a word-shaped token still sitting there is reserved by construction. No keyword table, nothing to maintain.

  ⚠ `In` and `From` are excluded, because the name really is optional — `For each in xs, state it.` and `For each line from the input, ...` are both real programs, and both are pinned.
- **A reserved word used as a name says so.** `Define key as 3.` answered *expected Identifier, got Key "key"*, leaving a reader to deduce that `key` was taken. It now says *"'key' is a word Cufet has taken, so it cannot be a name here. A reserved word can be neither a variable nor a field, anywhere in any program."*

  ★ It needs no keyword table: the lexer turns a bare word into a name unless the language has taken that word, so a WORD arriving as anything else is reserved by construction. ⚠ Letters only — a bracket or a number where a name was wanted is a different mistake and keeps the ordinary message.

  ⚠⚠ Six collisions across two sessions of writing Cufet prompted this — `a`, `one`, `channel`, `key`, `arguments`, `from` — every one an everyday noun somebody would reach for.

- **Every book that can have a page now has a complete one.** MEASURED with `cufet page`: all seven pageable books document their book and every member — `terminals` went from 0 of 11 members to 11, `bookkeeping` from 0 of 2, and `pennies` and `terminals` gained the book-level doc they never had.

  ★★ **Mostly a CONVERSION, not new prose.** These files already explained themselves in `/* */`; the work was finding where each comment stops being for a reader and starts being for a maintainer, and moving the first half to `///`. `terminals`'s key-code table was pure reader material sitting in a block comment where no page could reach it.

  ⚠ **Counting `///` occurrences is the wrong measure**, which is how `terminals` was called "well covered" at nine of them: all nine were on the `prompter` interface and not one of its eleven members had a page entry. The page is the only honest measure, which is the point of having it.

- **`cufet page <file.cufe>` — a reader's page for the book in it, as Markdown on stdout.** The book's name, how to pull it, its own documentation, then one section per member: the declaration exactly as written, and whatever the `///` above it says. Methods and getters both, because `the label of till` is as much of the surface as a method is.

  ★★ **Cheap because the language already did the work.** A Cufet signature is ENGLISH, so a page's declaration line is the declaration COPIED OUT — there is no rendering of types into prose, which is most of what a documentation generator usually is. And a book is an object, so *what is in it* is a member list the checker already holds.

  ★ **It prints and decides nothing else**, the way `check`, `tokens` and `pulls` already do. *Where a page is published* had been an open fork for weeks; printing dissolves the question rather than answering it — the tool generates, you redirect.

  ⚠ **Structure from the AST, documentation from the semantic walk.** Neither answers both questions: the AST knows which declarations are MEMBERS rather than helpers beside them in the same file, and the semantic walk knows what each name is documented as, having resolved owner-qualified doc comments for hover already.

  ⚠ A book whose surface is SYNTAX or a native member — `blueprints`, `regex`, the language books — has no Cufet declaration to read, and is told that rather than being told it is not a book.

- **`cufet install` records what it installed, in `.cufet-pins`.** One tab-separated line per book — name, source, commit — for the whole closure, sorted by name, including books the project never named. The next install reads it back and refuses a name that now resolves somewhere else, naming both, BEFORE fetching anything.

  ★★ **Not the usual lockfile argument.** A blueprint may COMPUTE its pins, so the closure is not a function of the files at all. MEASURED: one blueprint, unchanged and at one commit, pinned a different book depending on whether it ran inside a git repository. Nothing anywhere recorded what a project actually got.

  ★ **The tool's file, never `blueprint.cufe`.** Writing the closure back into the source you wrote is `go mod tidy`, and every ecosystem that keeps a lock splits the two for exactly that reason. Deleting it is the escape hatch, with no flag — the deal `.cufet-build` already offers the build. ⚠ A failed install writes nothing.

- **⚠ BREAKING: `examples/language/bookkeeping.cufe` is a book.** It owns no lifetime, so under the rule below it never was a module; `ledger.cufe` now says `Pull a book on bookkeeping.` Its name already completed *"Pull a book on ___"*, so nothing was renamed.

  ★★ **`examples/` now contains no `and module` at all, and that is the truth rather than an oversight** — a `rabbit` is the only thing in the language that owns a lifetime, and nobody can write another one yet. `ledger.cufe`'s comment says so, and teaches what the pair actually demonstrates instead: WHO OWES THE DEPENDENCY. `bookkeeping` names `math` without pulling it and leaves the debt to its caller; `pennies` is written inside the pull it needs and keeps it.

- **⚠ BREAKING: `tools/terminal.cufe` is now `tools/terminals.cufe`, and it is a book.** `Pull a terminal.` becomes `Pull a book on terminals.`, and `cast terminal's put` becomes `cast terminals's put`. It owns no lifetime, so under the rule above it was never a module.

  ★★ **The NAME was saying so before anyone noticed.** A book's name has to complete *"Pull a book on ___"*, which wants a mass noun, a plural or a proper noun — and `terminal` is a count noun. It read as something you have one of because that is what the word means. ★ It also removes a near-collision the grammar had to explain away: `terminal` is contextual in the modifier slot of `run <prog> with the terminal`, and the book no longer shares the spelling.

- **The book/module distinction no longer explains itself with the rule it retired.** Three refusal messages, the `BookInterface` definition, `REFERENCE.md` and `GRAMMAR.md` all gave *"a book is one you consult, a module is one you have one of"* as the RULE. It is not the rule — it is how the two SPELLINGS read, which is worth saying and is kept. Each site now gives lifetime as the reason and the reading as the help.

  ⚠ **Nothing went red when those messages changed**, and that is a finding: the refusal pins cover a message's TITLE and its suggested fix, and nothing pins the explanation line in between — which is the half that teaches, and the half that was wrong.

- **The bundled books declare `and book` instead of `and module`.** `math`, `collections` and `chance` said `and module` and were books anyway, because a lookup table in the checker said so. Nothing about how they are pulled changes; their declarations just stop contradicting what they are. `rabbit` keeps `and module`, and is now the only thing in the language that does.

  ★★ **That is the book/module line, settled 2026-09-17: a module may own a LIFETIME, a book may not** — and a person should be able to WRITE a lifetime-owning module, not only pull the one the compiler provides. Recorded in DESIGN under *What Cufet is for*; the unbuilt half is design mountain *a module a person can write that owns a lifetime*. ⚠ Every other candidate line was measured and collapsed the same way, by being already true of BOTH: statelessness is the floor for anything pullable, instantiation happens to bundled books too, and *consult vs hold* is crossed by `collections` and `blueprints`, which are books handing out types you make values of.

  ⚠ **`and book and module` is now refused**, in either order. A book is already a module, so the pair says nothing `and book` does not and reads as a claim to be both kinds at once — which is the one thing an object cannot be. MEASURED before the fix: both orders were accepted and the `module` was silently ignored. Refused at the DECLARATION rather than the pull, because it is the author's sentence that is wrong and a refusal at the use site would blame whoever pulled it. ⚠ A repeated marker (`and book and book`) is still accepted; that is a wider rule about duplicate interfaces and is not part of this.

- **Parse errors no longer name token types at people.** `expected Dot` is `expected '.'`, `expected Colon` is `expected ':'`, `expected Identifier` is `expected a name`. ★ Only the seven types that are jargon were translated — a keyword's internal name is the keyword, so `expected Done` and `expected As` already read correctly and are untouched.

### Fixed

- **Repinning a book to a different repository reused the old repository's clone.** The clone cache is keyed by book NAME, so a changed source left the wrong repository sitting under that name and `git show` then reported the pinned commit as one that *"does not exist"* — true of that clone, and nothing to do with what was actually wrong. The cached clone's own origin is checked against the pin now, and a mismatch throws the clone away and fetches again.

  ★ **Found by taking the escape hatch the same slice had just documented:** delete `.cufet-pins`, install again, and the next fetch was a lie. ⚠ Loud when the stale clone cannot be removed, unlike the record's own write — a record that cannot be kept costs the next install its comparison, but a stale clone that survives installs the WRONG BOOK and says nothing.

- **Nothing pinned the EXPLANATION line of a refusal, so three of them carried a retired rule.** A Cufet message is four parts — what went wrong, why, what you were trying to do, and the fix — and the pins asserted on the first and last. The middle is the half that teaches, and it said *"a book is one you consult, a module is one you have one of"* long after that stopped being the rule. MEASURED: all three were rewritten and the suite stayed green.

  ★★ **The guard already existed and was almost unused.** A ` ```cufet-refused ` block followed IMMEDIATELY by ` ```output ` compares the whole message, explanation included — built for the tutorial, with two pairs in the whole repository. The book/module refusals are documented in `REFERENCE.md` now, so a reader sees the real text and the text cannot drift from it.

  ⚠ **And the pin count has a floor**, because every pair is DERIVED from the docs: deleting a documented refusal, or putting one blank line between the two fences, does not fail the test — it silently removes a pin and the suite passes with less in it. MEASURED, twice: the same shape cost a CI-red morning in the playground, and the first floor written here was one too low because the number was assumed rather than counted, so breaking a pin still passed.

- **A book a writer declared did not satisfy a `module` parameter.** `book` is-a `module` — the one interface relationship the language has — and it was honored at a PULL but not at a PARAMETER: the conformance check asked whether the declared interfaces literally contained `module`, which an object saying `and book` does not. ⚠ The hint made it worse, advising *"Add 'and module' to its definition"* about something that already is one.

  ★ **It hid because there was nothing to catch it with.** `examples/language/pennies.cufe` was the only `and book` in the repository and nothing passed it anywhere; the test that covers this used `math`, which reached the check through its Cufet layer's `and module`. Making the bundled books declare what they are is what walked into it. Both the rule and the hint now come from `IsModuleConformer`, which already owned the subtype.

- **`cufet --help` listed neither `cufet install` nor bare `cufet build`.** Both shipped undiscoverable — and bare `build`, the project build, was the headline of 0.23.0. `--help` is the only place a person looks before reading source, so a verb missing from it is a verb they do not have. `docs/REFERENCE.md`'s command table was missing `install` too.

  ★★ **The help text had NO TEST AT ALL**, which is exactly how two verbs went missing from it. It has one now, and it is DERIVED FROM THE DISPATCH rather than from a list kept beside it: a verb added without a help line fails the day it is written. ⚠ The derivation is itself guarded against going inert, because a derived set that quietly empties passes by having nothing to check — the failure shape that cost an afternoon in the playground the same day.

- **The playground never placed `pennies.cufe`, so `basket.cufe` could not run there.** Found by CI. The build decides which corpus files are BOOKS worth seeding by matching how a module declares itself, and that pattern was anchored at COLUMN 0 — which assumes a book is declared at a file's top level. Since the module half of lexical pulls, the interesting shape is the opposite one: a book written INSIDE the pull it needs, so that it keeps it. `pennies.cufe` exists to demonstrate exactly that, its declaration is indented, and it was never copied to the site.

  ★★ **THREE derivations were wrong and two of them canceled out.** The test that picks which examples pull a book (a) matched the book name inside a COMMENT — `basket.cufe`'s opening paragraph mentions `Pull a bookkeeping.` while discussing a sibling example — and (b) could not match `Pull a book on <name>`, the spelling most of the corpus uses, because the pattern allowed "a " or "book on " but never "a book on ". So `basket.cufe` was tested as a puller of a book it does not pull, and the failure named the wrong file.

  ⚠⚠ **Fixing only those two would have made it WORSE, and the sabotage check is what showed it.** With comments correctly ignored, `basket.cufe` stopped being a puller at all, its two tests ceased to exist, and the suite went GREEN two tests lighter. Every derivation there reads FROM the seeded set, so a book that stops being seeded does not break a test — it deletes one. A guard for the other direction is now in place: every book an example pulls from another file must have been seeded, derived from the corpus (a name is a book in another file exactly when `examples/<name>.cufe` exists), so no list of bundled books has to be kept in step.

- **A book's type used as a function's RETURN TYPE no longer crashes the compiler.** `Bind series of step to plan:` checked clean, ran interpreted, and killed the compiler with an unhandled `KeyNotFoundException` and a stack trace — not a `CompilerException`, in a language whose distinguishing feature is that refusals explain themselves.

  ★★ The checker resolved the signature into its own scope and left the AST spelling `step` as an ObjectType SHELL; the compiler re-derives its types from the AST, so it met a name with nothing behind it. One type under two spellings — which is precisely what the rule already written beside the fix warns about: *no shell may survive the front end*. That rule was enforced for FILLED template shells only, and a book's type name is an unfilled one.

  ⚠⚠ `Bind series of step to blueprint:` is the shape EVERY blueprint uses, so every blueprint ever written would have crashed the compiler. It went unseen because a blueprint is never compiled: `cufet build` INTERPRETS it to get the plan, and no corpus program compiles one. A program nobody had written — the same blind spot the lexical-pull divergence had.

- **Two files answering to one book name are refused, instead of one silently winning by ORDER.** MEASURED: a library with its own `utils` beside it, and a program with a different `utils` beside that. `Pull books on utils, and alpha.` handed the library the PROGRAM's helper; swapping the two names handed the program the LIBRARY's. Same files, same program, different answer by the order the names were written — exit 0, nothing said.

  ★★ The cause is one word: the loaded set was keyed by NAME, but what has to be unique is the FILE. Two pulls of one name resolving to one file is a DIAMOND and stays legal; resolving to two is a CONFLICT, and the refusal names both paths, because the fix is to rename one and you cannot do that without being told which two they are.

  ⚠ The loader runs ahead of both backends, so this was not a divergence — both printed the same wrong answer, and the oracle is structurally blind to that.

  ★ A library still keeps its OWN helper when the program does not pull that name at all; that was measured before the fix and is unchanged by it. Privacy held right up to the collision.

- **The reference no longer promises RAII the language does not deliver.** `REFERENCE.md` described an unmaker as running *"when a binding goes out of scope"* and listed `a return` among the ways out that fire one, without saying that a function or method BODY is not a block. MEASURED in both backends: an object declared in an `If` or a loop fires its unmaker; the same object declared directly in a function body, or at the program's top level, fires nothing.

  ★★ **The behavior is SETTLED DESIGN, not a defect** — decided 2026-07 after ~19 probes, as MATCH-EXACTLY: replicate the interpreter's block-scope LIFO firing precisely, including the double-fires and both gaps, and don't "fix" any of it. ⚠ Nothing leaks: unmaking is not deallocation, the arena owns the memory and exposes no `free`, so what does not happen is a HOOK. The frame gap is load-bearing — firing at frames would unmake a returned local while it is being returned, which needs escape analysis.

  ★ **The same pass added the idempotency caveat**, which that decision called for and which had never reached the docs either: an unmaker may run more than once per logical object, so it is safe for hooks that repeat (logging, flushing, marking) and unsafe for release that cannot (closing a file by name, releasing a lock).

  ⚠ `PushBodyScope`'s comment pointed at a roadmap entry that had been deleted, so the decision sat in the code and in memory with nothing in the roadmap to surface it — and it was re-derived from scratch before being rediscovered. The entry is back, with the four reasons. Nothing about the language changed here; only what the documentation says about it.

- **A book's type used bare no longer claims you never pulled the book.** Inside `Pull a book on collections.`, `Define out as a matrix.` refused with *"'matrix' is a type, and this program has not pulled it"* and advised wrapping line 2 in the pull already sitting on line 1. The message never asked whether the book was in scope, so it was false in exactly the case where the writer had done the right thing.

  ⚠ It reached TWO of the three book-introduced types — `matrix`, and `blueprints`' `step`. `chase` escaped only because a bare `a chase` is a complete construction, so it never failed the lookup that leads to the sentence. When the book IS pulled the refusal now says what is actually missing: *"'matrix' is a type, and a type on its own isn't a value — the 'collections' book IS pulled here, so the name is in scope."* The unpulled message is unchanged.

  ★ WHY `matrix` is the one that walked into it, which is worth writing down: every other collection has a no-tail form — `a catalog`, `an atlas`, `a chase`, `a series of number`, `a set of text`, `a map from text to number` — and every one of those GROWS by insertion. A matrix has fixed dimensions and no `Insert`; cells are written with `becomes`. So there is nothing an empty one could become, and `a matrix with 2 by 3 filled with 0` is the honest spelling. The asymmetry is real and principled; only the sentence was wrong.

- **`chase` is now actually reserved inside a `collections` pull, instead of silently shadowing the name.** The reservation was DESIGNED and never enforced: `Define chase as 5.` inside the pull was accepted, and every later `chase` parsed as the TYPE, so `State chase converted to text.` printed nothing at all and `chase + 1` refused with *"with chase and number"*. The 5 was bound to a name no line in the program could read.

  ⚠ Both backends did the identical wrong thing, so the oracle was structurally blind to it — a silent wrong answer rather than a divergence. It is now a parse error at the name, in the same voice as any other reserved word, and it names where the word is still free: *"'chase' is a type while 'collections' is pulled — outside that pull it is an ordinary name."*

  ★ FOUR places already stated this rule — two parser comments, `docs/BOOKS.md`, and the 0.19.0 entry that introduced the type — and none of them enforced it. Shadowed-by-book is exactly what reserved-by-book exists to prevent.

  ⚠ The guard is keyed on words a PULL reserves, not on every contextual reclassification, so `matrix` stays an ordinary name inside the pull — it becomes a type only when `with` follows, which is the asymmetry that made `chase` need a gate in the first place. Pinned both ways.

- **A pull is LEXICAL: a function written inside one keeps it when called from outside.** ⚠⚠ A BACKEND DIVERGENCE, measured 2026-09-15. This program passed `check`, printed the right answer compiled, and died interpreted with *"'math' isn't defined … Declare it first: Define math as \<value\>"* — advice to `Define` a book it pulls four lines above:

  ```cufet
  Pull a book on math.
      Bind number to area, given (the number r): Return math's pi * r * r. Done.
  Done.

  State (cast area on (2)) converted to text.
  ```

  Hoisting is transparent to a `Pull … Done.` body, so such a function is callable from outside the block — and the interpreter carried book bindings out of the CALLER's live scope, which has none. It now records the pulls a function was written inside and rebinds them at the call. ★ The compiler was right all along and its own note says why: it emits a fresh receiver rather than the pull's binding, *precisely* so a `Bind` hoisted out of a pull body works.

  ★ All three pull kinds were affected identically — bundled book, book in another file, and a writer's own module — so the fault was never about books, but about pulling. It survived call chains and nested pulls.

  ⚠⚠ **The oracle could not see it.** Every program in the corpus calls such a function from inside the block it was written in, where the dynamic and lexical answers coincide, so the suite was green throughout. That is a SHAPE blind spot — a program nobody had written — rather than the machine blind spot already on record.

  ⚠ A RABBIT is deliberately not captured this way. Hoisting reaches into a rabbit body too, but a rabbit is a region with a lifetime rather than a capability, and handing one to a call made after the block closed is the escape the region rules exist to refuse.


- **An installed `cufet` older than the source it is building no longer reports itself as a compiler bug.** When gcc says a `cufet_` function is missing — `implicit declaration of function 'cufet_run_capture'`, or the linker's `undefined reference to` — the two halves cufet writes have come from different compilers, or the platform has no implementation. Both are the reader's to act on. The message now names the function, names the compiler's own version, and gives those two causes.

  ⚠⚠ MEASURED twice, and the second time it was this repo's own front door: `cufet build` at the root with 0.22.0 installed died on `cufet_run_capture` and announced *"★ This is a bug in the Cufet compiler, not in your program."* True of the old compiler, useless as a way of saying "yours is out of date", and it sent two separate investigations after a defect that did not exist.

  ★ Narrower than what it replaces, deliberately: every other way gcc can reject generated C really is a compiler bug, and that message is unchanged. ⚠ The check runs BEFORE the "nothing points inside the generated file, so it is your toolchain" arm, because a link error names the object file rather than the `.c` — which would have swallowed the whole link half of the case.

## [0.23.0] — 2026-09-14

### Added

- **`examples/algorithms/beamforming.cufe` — delay-and-sum over real microwave measurements, checked against an answer key C produced.** Eight antennas in a ring of radius 77 mm, swept from 1.4 to 3.2 GHz. The program beamforms six image points and compares each against `examples/assets/beamform-key.csv`, which the original C implementation wrote; it leaves with 1 on any disagreement.

  ★★ **The corpus's second external answer key, and the first written in another LANGUAGE.** `semver.cufe` checks against a specification; this checks against `long double complex` arithmetic run through `cexp` and the C library's `sqrt`. The two agree to between 2e-17 and 9e-16 across the six points — that gap is the C side's `double` phase showing through, not this language drifting — so the tolerance is pinned at 1e-14, about ten times the worst case.

  ★★ **No complex number type was needed, and that is the finding.** Only the real part of the product ever survives, and `Re[(a + bi)(cos t - i sin t)]` is `a cos t + b sin t` — two multiplies and an add. A `complex` type was weighed and declined; this is the witness that the decision holds under work it was supposed to be hard for.

  ★ **Sine and cosine are written in the example, in Cufet**, built by recurrence rather than as `x^n / n!` — factorials leave a number's range around 29!, so the naive spelling would fail on data it should handle. Accurate to 28 digits, with `sin² + cos²` exactly 1. `math` has no trigonometry, and the whole of that book is itself written in Cufet for the same reason: two native libraries would disagree in their last digit, and a phase is not somewhere a last digit can be allowed to wander.

- **`examples/parsing/readings.cufe` — a CSV validator that judges each row against the answer the row carries.** Twelve readings, three patterns, and a disagreement leaves with 1.

  ★★ **It was written to CHECK A PREDICTION**, recorded before the program existed: that the witness for named loops would be a `Skip.` — continue the outer loop — in a program that scans, and that a CSV reader was the likeliest shape. **No nested loop appeared at all.** A row's fields are judged by checks that share no rule, so nothing loops over them; and the character-level scanning that would have looped is what a pattern is for.

  ★ So the answer is stronger than the old one, and now lives in DESIGN rather than the ROADMAP: it is not that no program has happened to need a named loop, it is that **`regex` structurally removes the shape that would want one.** A continue-outer needs a nested scan, and in a language with patterns the nested scan does not get written.

- **`Pull a book on blueprints.` — a build description that is a Cufet program.** `cufet build` with no arguments reads `blueprint.cufe`, works out what is out of date, and does it. With a file it still compiles that one file, as it always has — the verb is **overloaded by arity**, which is Zig's `zig build` against `zig build-exe` without spending a second verb.

  ```cufet-fragment
  Pull a book on blueprints.
      Bind series of records like (
          the text name,
          the series of text needs,
          the series of text makes,
          the series of text runs) to blueprint:
          Define work as a series of records like (
              the text name,
              the series of text needs,
              the series of text makes,
              the series of text runs).
          Insert a record with (
              the name "shell",
              the needs a series of text with (),
              the makes a series of text with ("build/cufetsh"),
              the runs a series of text with ("cufet", "build", "tools/shell.cufe")) into work.
          Return work.
      Done.
  Done.
  ```

  ★★ **Running a blueprint performs nothing.** It defines `blueprint` and calls nothing at all, so what comes out is a PLAN and the build happens afterwards, to that plan. Every build system that survived is this shape — Zig, CMake, Bazel, Gradle; *performing* is what a `build.sh` does.

  ★★ **The graph is never written down.** A step declares what it `needs` and what it `makes`, and a step needing a path another step makes runs second. There are no edges to declare, and that is not brevity: staleness is by content hash, so `needs` must be declared regardless — writing edges as well would state one fact twice, and an edge could then claim a dependency the inputs deny, with nothing to catch it.

  ★ **The book is a GATE, not a library.** It offers no members and introduces no type; a step is a structural record, so nothing crosses the book boundary. Pulling it is how a file declares what it IS, which is what lets `cufet build` refuse one that does not — rather than treating a bare function name as magic. ⚠ `cufet build blueprint.cufe` is refused by name: under the overload it would silently compile the build description itself.

  **`blueprints's checksum of (path)`** — FNV-1a, 64-bit, over a file's bytes, giving back `voidable bits`. Void when the file cannot be read, because a build asks about inputs that do not exist yet constantly and *"nothing there to checksum"* is an answer rather than an error.

  ★★ **Content, never timestamps.** A timestamp answers *"was this touched"*; a build wants *"is this different"*. Decisive: git does not preserve modification times, so a timestamp answer depends on how the tree arrived on the machine.

  ★ **The one native member in any bundled book**, where `math` and `collections` migrated the other way — a checksum runs over every input on every build, so its cost lands on each build rather than only when a program reaches for it. ⚠ Native is not the same as platform-provided: the rule this owes is against DELEGATING, and FNV-1a is written out on both sides and pinned to **published test vectors**, so neither backend is graded by the other. It takes the PATH rather than the contents, so no byte ever crosses into Cufet — which is why hashing a binary needs no byte type and no byte-reading surface.

  ⚠ **Non-cryptographic, and 64 bits.** It detects change; it does not resist an adversary. A collision is possible in principle — around one in ten trillion at a few thousand files — and a collision is a stale build with no complaint, so it is stated rather than pretended away.

  ⚠⚠ **It is for blueprints, and nothing else.** Pulling this book is a file's declaration that it IS a build description, so reaching for `checksum` from an ordinary program is off-label. The consequence is concrete: pulling the book brings the step-walker with it, the walker runs subprocesses, and a compiled binary can only do that where `fork`/`exec` exist. A blueprint never meets this — `cufet build` runs it interpreted — but a program pulling the book for its checksum alone will interpret fine and fail to compile on Windows.

- **A step whose inputs, argv and outputs are all unchanged is SKIPPED.** `cufet build` keeps a record beside the blueprint in `.cufet-build`: one line per step, holding its argv and the checksum of every path it needs. A step runs when that line differs from what was recorded, or when anything it claims to make is no longer there.

  ★★ **Two questions, and both must agree.** The signature answers *did the inputs or the command change*; the outputs are asked after separately. Either alone is wrong — an untouched input with a deleted output has to rebuild, and an intact output with a changed input has to rebuild too.

  ★★ **The argv is part of the signature.** A step whose files are untouched but whose flags changed produces a different result, so hashing inputs alone would skip exactly the rebuild the change was made to cause.

  ★★ **Staleness travels the chain, and stops where the content stops.** A step consuming what another makes reruns when that content changes — and does NOT rerun when the producing step runs again and emits byte-identical output. Early cutoff falls out of hashing content rather than tracking which steps ran, and it is pinned by test because it could be lost by a change that looks entirely reasonable.

  ★ **A skipped step says nothing.** The output of a build with nothing to do is empty, and that emptiness is the report. ⚠ It also means a wrongly-skipped step is silent — which is why the test pins the three ways of going stale and not only the skip. **A build that rebuilds too often looks exactly like one that works.**

  The record is written after every step that succeeds, so a build that fails halfway keeps what it did and the next one carries on. A failed step records nothing and runs again. A record that cannot be written is a message, not a failure: losing it costs one rebuild.

  ⚠ **There is no rebuild-everything flag.** Deleting `.cufet-build` is the escape hatch — a real file that can be seen and removed, rather than CLI surface spent on a verb that is currently overloaded by arity and nothing else.

- **`blueprints` introduces `step`, so a blueprint no longer spells its shape out twice.** `Bind series of step to blueprint:` and `Define work as a series of step.` replace the four-field record written longhand in both places — twelve lines of type before a single step was described.

  ★★ **It is a NAME for a shape, not a new type.** Record typing is structural, so a step is still an ordinary record: `a record with (the name …, …)` builds one, and the longhand spelling remains exactly interchangeable with `step`. Neither backend learns anything, because there is nothing new to emit. Pinned by a test that passes a `step`-typed value to a longhand-typed parameter.

  ⚠ The book's own note said a book *cannot* hand out a `step` type without native machinery. That was **wider than its reason** — true of a NOMINAL type, and silent about a shape. `BookType` already carried `IntroducedTypes`, which is how `collections` hands out `matrix`.

  ⚠⚠ **A book-introduced type now resolves in a SIGNATURE, not only in a body.** Signatures are resolved in one flat pass before any pull site is walked, so the name was still unknown there and stayed a placeholder — a blueprint using it checked CLEAN and then failed where its result met the walker, reported as *"a series of step objects"*. The names are put in scope for that pass and taken away again, because a book's type is **lexically scoped to its pull** and closing the block must still take it away. Registering them program-wide broke that guarantee, and its test caught it.

- **A book may live in the project's `books` folder, so two programs can share one.** A pull now resolves beside **the file that pulls it**, then in `books/` at the project root — where a project is any directory holding a `blueprint.cufe`, found by walking up.

  ★★ **Local wins**: a `canvas.cufe` beside `paint.cufe` is the one `paint` gets, while another program still gets the project's. The shared folder is a default rather than a ceiling.

  ⚠ Only the blueprint's **location** is read, never its contents. `cufet check`, the editor and a plain run all have to resolve a pull, and none of them should execute a build description to import a book. No blueprint above a file means no project, and resolution is then exactly what it was before — a loose `.cufe` anywhere keeps meaning what it meant.

  Before this a book had to sit in the pulling file's own directory and nowhere else, so two programs in two folders could only share a book by keeping a copy each.

  ⚠ **The refusal now names where it looked.** A failed pull used to offer the bundled books and an object definition and stop — telling someone whose file was one folder off, in effect, that a book cannot be a file at all.

- **`run <program> with the terminal` compiles and runs on Windows.** The compiled runtime's launch was fenced to `__unix__ || __APPLE__`, so any program reaching for a subprocess failed to link there — including every blueprint, since pulling the `blueprints` book brings the step walker along. Windows has no `fork`/`exec` and needs neither for this form: `_spawnvp` with `_P_WAIT` runs the child to completion with stdio inherited, which is exactly what the terminal form means, and reports a missing program the same way `execvp` does.

  ⚠⚠ **The first version of it destroyed argument boundaries, and the oracle caught it the same hour.** POSIX hands argv to a child as a vector; Windows joins it into one command line that the child splits back up, and `_spawnvp` joins without quoting — so `("two words", "plain")` arrived as THREE arguments compiled and two interpreted. Not cosmetic: any program handed a path with a space in it was broken. Arguments are now quoted by the `CommandLineToArgvW` rules, pinned by a test that runs on both platforms with a child compiled on the spot.

  ★ **A second "genuinely POSIX" claim that named the missing primitive rather than the missing capability.** The skip list said *"fork/exec has no mingw equivalent to reach for"*; the same reasoning had already been wrong about pthreads and concurrency in August.

- **The capturing form runs on Windows too, and `shell` and `repl` came off the skip list.** `run <program>` with separated stdout, stderr and exit code now works there through `CreatePipe` and `CreateProcess`, with `with input` fed from a temporary file the way the POSIX side uses `tmpfile()`.

  ⚠⚠ **Neither pipe may be drained before the other.** A child that fills its stderr pipe blocks forever while the parent sits in a blocking read on stdout — the classic deadlock, and why the POSIX path uses `poll`. Windows pipes are not pollable, so the reader asks `PeekNamedPipe` which stream has bytes waiting and only ever reads what is already there. Verified at ~200 KB on both streams at once, three times the pipe buffer, with both backends byte-identical.

  ⚠ **A `cufet` older than this release still cannot build them.** The failure reads *"★ This is a bug in the Cufet compiler, not in your program"*, which is true of the old compiler and unhelpful as a way of saying "your installed cufet predates this". Worth knowing if a project's build steps run `cufet` from PATH.

  ✅ `shell.cufe` and `repl.cufe` are no longer Windows-skipped. ⚠ Worth being honest about what that pins: the example harness closes stdin immediately, so neither does real work on any platform — what is checked is that they start, see EOF and leave, identically on both backends. `subprocess-pipes.cufe` stays skipped, now for the only reason left: `echo`, `cat`, `seq`, `grep` and `wc` are not programs on Windows.

### Changed

- **`constructor` and `destructor` are now `maker` and `unmaker` everywhere a programmer can see them.** The keywords were always `making` and `unmaking` — `Bind making a graph to new-graph:`, `Bind unmaking a gate to close-gate:` — while the documentation and the checker's own messages described them in borrowed C++ vocabulary. A reader met one set of words in the syntax and a different set in the error message.

  ⚠ `unmaker` was already in circulation as an undeclared third name, and that had REFERENCE **stating one rule twice under two vocabularies, 550 lines apart**: *"a second destructor for the same type is a static error"* and *"duplicate unmaker is a static error"*. A reader who arrived at one could not grep their way to the other.

  This is visible in diagnostics: `'gate' already has a destructor` now reads `'gate' already has an unmaker`. ⚠ Internal C# identifiers and comments were deliberately left alone — a dozen of `src/`'s `constructor` mentions are real C# constructors, and renaming those would corrupt working prose to no reader's benefit.

- **Compiled tests write to one directory, `%TEMP%/cufet-tests`, instead of scattering across `%TEMP%`.** Names underneath are still unique per test, so nothing about collision-safety or parallelism changes — only the location.

  ★★ The reason is measured rather than tidiness. Every compiled test links a *novel* executable and runs it once, so on Windows it always pays first-execution antivirus scanning and never collects the discount a second run would get: **482 ms** for novel contents against **41 ms** for the same binary again, about 480 ms of a ~1.6 s test. That is fixable only by excluding the directory from real-time scanning — and while artifacts were spread across bare `%TEMP%` from eleven files, the only exclusion that would have helped was a contributor's entire temp folder.

  ⚠ **The suite had silently drifted to 13 m 41 s against the 7.6 minutes CONTRIBUTING records from 2026-08-31.** With one folder to exclude it is back to **7 m 50 s**. Nothing about the suite's structure changed, no class was split, and `-O2` stayed — measured at 10 % of one component, it was never the cost. CONTRIBUTING now carries the numbers and the one-line exclusion, because a documented baseline is only a canary if someone rereads it.

### Fixed

- **A book the program never pulls now really does cost nothing.** GRAMMAR has said so for a long time, and it was true of the book's MODULE and false of its file: `DropUnpulledLayers` dropped the module object and left behind every helper declared beside it. ★★ MEASURED — a program that was literally `State "hello".` carried the **entire pattern engine**: `cv_match_in_regex`, `cv_reach_in_regex`, `cv_accepting_in_regex`, `cv_blank_in_regex`. That has been in every compiled Cufet binary.

  ⚠ It stayed invisible because it was only dead weight. It stopped being invisible the first time a book's helper used something the runtime split TRIMS: the `blueprints` walker runs a subprocess, `cufet_run_inherit` is emitted only for a program that runs one, and every compiled program failed to link at once. Dead weight is silent until it is load-bearing.

  The drop now covers any privacy-renamed declaration — `Bind`, `Define`, object, interface — whose owning book is unpulled and unneeded, trimmed at the **last** `" in "` the way module type lifting does. `BookDroppingTests` pins both directions, because neither half means anything alone: dropping everything would pass the absence test, and dropping nothing would pass the guard that a pulled book keeps its engine.

  ⚠ **And a book pulling ITSELF no longer counts as the program pulling it.** A bundled book's helper is a free function, and a free function reaches a module only where it is written — so the `blueprints` staleness helpers pull their own book to reach `checksum`. Recorded naively, that marked the book pulled in every program on earth and undid the whole drop. The checker now knows which pull sites came from the prelude and does not count them as the program's.

## [0.22.0] — 2026-09-12

### Added

- **The `regex` book now does the regular parts of regex — the refuse-by-name table is EMPTY.** Four things landed together: the shorthand classes `\d` `\w` `\s` and their negations, counts `{2}` `{2,5}` `{2,}`, non-capturing groups `(?:…)`, and ignoring case with `(?i)` / `(?i:…)`.

  ```cufet-fragment
  Pull a book on regex.
      Define regex postcode as [^[A-Z]{2}\d{3}$].
      Define regex shouty as [(?i)warn].
      State (cast postcode on ("AB123")) converted to text.   /* true */
      State (cast shouty on ("a WaRn line")) converted to text.   /* true */
  Done.
  ```

  ★★ **Five things were once refused by name — `a*`, `[a-z]`, `^ab`, `ab$`, `a{2}` — and every one is now supported without a single written pattern changing meaning.** That is what refusing by name buys: reading `a*` as two characters, or `[a-z]` as five, would each have silently reinterpreted somebody's working program on the day the feature arrived. The table stays in the source, empty, because the next thing regex has and this book does not will need it.

  ★ **Three of the four are pure sugar** and never reach the engine: `\d` is `[0-9]`, `a{3}` is `aaa`, and under `(?i)` the character `a` is `(a|A)`. `(?:…)` needed nothing at all, because this book's groups already capture nothing — there is no way to ask for a capture, so `(ab)+` and `(?:ab)+` were always the same automaton.

  ⚠⚠ **Case folding reads the SHARED CASE TABLE, never `char.ToUpperInvariant`.** .NET's casing is ICU-backed and measured to differ per machine. A pattern is compiled once in the front end, so the platform's casing would not make the two backends disagree with each other — it would make the same pattern mean different things on different machines, which is exactly the divergence the oracle cannot see, because every machine that runs the suite is en-US.

  ⚠ **What is refused now is refused permanently, and says so differently.** Lookahead, lookbehind and backreferences are precisely the features that make a "regular expression" not regular; they need a machine that can backtrack, and backtracking is what this book declined at the start because it can hang forever on a pattern that looks fine. A reader deserves to know which kind of "no" they have hit, so the messages distinguish *cannot* from *not yet*.

  ⚠ A count is written out as that many copies, so unlike a class its cost is unbounded by what is written — `a{5000}` is refused, pointing at `+` or `*` instead.

- **Negated character classes — `[^,]`, any one character except those.** The everyday use is reading a field up to a delimiter, which had no spelling before it.

  ```cufet-fragment
  Pull a book on regex.
      Define regex first-field as [^[^,]+,].
      State (cast first-field on ("name,age")) converted to text.    /* true  */
      State (cast first-field on (",leading")) converted to text.    /* false */
  Done.
  ```

  ★★ **`[abc]` and `[^abc]` are one character apart and only one of them is sugar.** A positive class desugars to `(a|b|c)` — it says nothing the book could not already say, which is why it shipped without touching the engine at all. A negated one cannot be written out as a finite alternation, so it carries a state kind of its own. The symmetry of the spelling hides a real difference in kind.

  ★ The excluded characters pack into the existing `ch` field rather than growing the compiled record, so the four-field contract shared by `RegexPattern.State`, the prelude engine and the lowering is unchanged for a third feature running. Membership in a one-character needle is what `contains` already does, so the engine needed no new operation either.

  ⚠ A `^` is a negation ONLY at the very front of a class. Anywhere else it was an ordinary character before this landed and still is — `[a^]` admits a caret. ⚠ `[^]` is refused: excluding nothing means every character, which `.` already says more clearly.

- **`examples/parsing/semver.cufe` — the corpus's first example checked against an ANSWER KEY nobody here wrote.** It validates semantic versions, and every case in `examples/assets/versions.txt` carries the verdict the spec gives; the program compares its own answer against that and leaves with 1 if the two ever disagree.

  ★★ **This goes at the hole the oracle cannot reach.** Every other pinned example records whatever the program happened to print, so two backends agreeing proves they agree and nothing more — *agreement is not correctness*. A specification written by someone else is the only thing in this corpus that can tell the difference.

  ★ **It is also the pattern surface under real load**, and the first program to use the second half of the regex arc: anchors, `\d`, `\w`, a class ending in a dash, nested alternation, `*`, `?`, and an escaped `\.` and `\+`. All 22 cases agreed on the first run, including the ones a hand-written checker fails — `01.1.1` and `1.2.3-0123` rejected for padded numeric identifiers, `1.0.0-0A.is.legal` accepted because `0A` carries a letter.

  ⚠ It validates and cannot extract: a pattern gives back a fact, never the text it matched, so the program can say a version is well-formed and nothing about which part is the major. That is the book's shape, and for what a release checklist needs it is the whole question.

- **Anchors — `^` and `$`, which is how a pattern says "the whole thing".** Until now a pattern asked only whether a subject HELD a match, so `[[0-9]+]` was held by `abc 42` exactly as firmly as by `42` and there was no way to spell a CHECK rather than a SEARCH.

  ```cufet-fragment
  Pull a book on regex.
      Define regex is-a-number as [^[0-9]+$].
      State (cast is-a-number on ("abc 42")) converted to text.   /* false */
      State (cast is-a-number on ("42")) converted to text.       /* true  */
  Done.
  ```

  ★★ **A real program asked for this one.** `examples/parsing/logtriage.cufe` was written first, could count and flag but not validate, and ran into the limit as a refusal naming `^` rather than as a wrong answer. That is the whole argument for refusing by name, and this is the third time it has paid off in this book: `a*` was refused and repeats landed, `[a-z]` was refused and classes landed, `^ab` was refused and anchors landed. Counts are the only entry left.

  ★ **They are STATE KINDS, not flags on the pattern**, and the difference is expressiveness rather than taste. Flags would have been less work and could only anchor the very ends; as ordinary states they compose wherever anything else does, so `(^cat|dog$)` anchors each side of the alternation separately.

  ⚠ An anchor consumes nothing but depends on WHERE the subject is, which is the first thing the engine has ever needed beyond the state series itself — `reach` now carries how much has been consumed. The four-field compiled record is unchanged, so the contract shared between `RegexPattern.State`, the prelude and the lowering still holds.

- **`examples/systems/life.cufe` — Conway's Game of Life with a real screen**, clearing and redrawing in place, stepping on Enter. `examples/algorithms/gameoflife.cufe` is the matrix edition and is about the board; this one is about the terminal.

  ★★ **It could not have been written in Cufet at all until the same day it was.** Drawing in place needs an ESC character, and nothing in the language could produce one — which is how the code-point capability below came to exist. The program found the gap; the gap was not guessed at.

  ⚠ **It checks whether anyone is there, and behaves differently when nobody is.** With no input `read a line from the input` is void immediately, and it prints four generations plainly with no escape sequences at all. That is not a concession to the test harness — a tool that sprays cursor-control codes into a pipe is a tool that has not checked — and it is the same shape `search.cufe` already uses when given no arguments.

  ⚠ Only the fallback is covered by the suite; the interactive half is exercised by hand. Worth knowing rather than assuming.

- **A number inserted into a `chase` is a character's code point** — `Insert 72 into out` appends `H`. It is the one type in the language where that reading exists, and it is not a conversion: a chase holds code points, four bytes each, so naming an element by its number is naming the element. A one-character text is the other way to write the same character.

  ⚠⚠ **This existed because an ESC byte was unreachable.** A text literal escapes `\n`, `\t`, `\r`, `\\`, `\"`, `\{` and `\}` and nothing else, and nothing anywhere in the language turned a number into a character — so **clearing a terminal, the most ordinary thing a full-screen program does, required a C axiom.** That is exactly the "no ordinary capability should require an axiom" campaign, and a Game of Life with a real screen is the witness that found it.

  ★ **The digits reading stays sayable and stays explicit.** `Insert 27 converted to text` appends `2` and `7`. Nothing converts silently, and `Insert` never has — `Insert 27 into <series of text>` is refused — so no reader arrives expecting it to stringify.

  ★ The positional forms come free, because it is the same statement: `Insert 97 into the start of out` and `Insert 100 after item 3 of out` both take a code point.

  ⚠ A value outside 0–1114111, a lone surrogate, or one with a fractional part is not a character. Written out it is refused before the program runs; computed, it fails where it is evaluated, with the same words either way.

  ⚠ **BREAKING in the narrow sense that `Insert <number> into <chase>` used to be refused.** Since it was a refusal, no working program written against it changes meaning — there were none to reinterpret, which is the property refusing rather than guessing always buys.

### Changed

- **⚠ BREAKING: `.` no longer matches a line break.** It used to match one like any other character, which is not what `.` means in any regex flavor — there, `.` stops at a line break unless `(?s)` says otherwise. **`(?s)` now asks for the old behavior**, and `(?m)` arrives with it, making `^` and `$` mean each line rather than the whole subject.

  ```cufet-fragment
  Pull a book on regex.
      Define regex across as [a.b].        /* no longer matches "a", break, "b" */
      Define regex crossing as [(?s)a.b].  /* does */
      Define regex any-line as [(?m)^beta$].
  Done.
  ```

  ⚠⚠ **This one is SILENT and there is no static form to refuse.** Whether a subject contains a line break is not knowable when the pattern is read, so unlike the `range` change there is no literal case to catch — hence this entry rather than an error message. **MEASURED before changing it: not one pattern in the corpus uses an unescaped `.`** (`logtriage.cufe` escapes every dot it wants literally), and the tests that use `a.c` run single-line subjects.

  ★★ **The argument for breaking it is that the old behavior was the silent wrong answer.** Someone who knows regex writes `.` expecting it to stop at a line break, and quietly got different results on multi-line input. A book on a language does not get to choose its own contents — that is the same rule that made `^` a named refusal rather than a literal caret.

  ★ `.` needed no new state kind to fix: "any character except a line break" is exactly what a negated class already is. Only `(?m)` reached the engine, which now carries the subject so a line-wise anchor can ask whether the character just consumed was a break.

### Fixed

- **A race in error formatting: `SourceMap.Rewrite` read a mutable static twice.** It tested `SourceMap.Current` for null and then read it again inside its replacement lambda — a check-then-use — so another thread assigning the static between the two could make a perfectly ordinary type error die with a `NullReferenceException` instead.

  ⚠⚠ **The field's own remark explains why it looked safe: "one program is checked per process in the CLI."** True of the CLI, false of `dotnet test`, which checks thousands of programs in one process with test classes running in parallel.

  ★★ **The existing mitigation covered only half the problem.** A `[Collection("SourceMap")]` serializes the classes that *assign* the static, and its remark called that "the whole rule". It is not: every class that provokes a checker error is a concurrent *reader*, because every message goes through `TypeError` to `Rewrite`. The class that died assigns nothing. Expanding the collection could not have fixed it — "every class that can produce a checker error" is every class.

  ★ **It looked random and was not.** Only a message containing six or more consecutive digits ever enters that lambda, so exactly one test row was exposed: the one asserting that `1114112` is not a code point. Every other row, and every run in isolation, passed.

  ⚠ Related, and left as it is: `Rewrite` turns any six-digit run in a finished message into a line number, on the assumption such a number came from a loaded book. The code-point messages now write their bound as `U+10FFFF` rather than `1114111` so they put one fewer candidate in a reader's way.

- **A `chase` now does everything a series does, which is what its documentation already said.** `BOOKS.md` promises *"Everything a collection does, it does."* That was an unchecked claim, and six operations did not hold it up.

  **Three were refused outright** — `Remove <value> from`, `sorted`, and `sorted in reverse` — all of which work on a series of text. **Three more were worse: they ran and silently ignored the position.** `Insert "!" into the start of out` appended, and so did `Insert "!" after item 2 of out`. No error, just the wrong answer.

  ⚠⚠ **Both backends had the identical positional bug, so they agreed and the oracle saw nothing.** That is its one structural blind spot — wrong in the same way twice — and it is why the new compiled test pins ANSWERS rather than merely running each form.

  ★★ **Found by testing the documentation's claim rather than the code.** The sentence was checkable and nothing checked it: the doc fence tests run the code *samples* and say nothing about the prose around them. `EverySeriesOperation_WorksOnAChase` now walks the series surface against a chase, so the next operation a series gains fails there rather than drifting.

  ⚠ A first probe reported the three positional forms as WORKING, because it only checked whether each one ran. Testing that something runs is not testing what it does.

  ★ Sorting a chase orders by CODE POINT — the unit it stores, and the unit the compiled side stores — so both backends order the same integers and have nothing to disagree about. It gives back a copy, exactly as a series sort does. Removing by value takes exactly one character, the same rule setting a position follows.

## [0.21.1] — 2026-09-12

### Added

- **`Pull a book on regex.` — patterns, read where they are written.** A language book like `cufet` and unlike `the c-language`: Cufet reads what is in the brackets itself, so nothing is marshaled and no toolchain is reached for.

  ```cufet-fragment
  Pull a book on regex.
      Define regex greeting as [hello].
      State (cast greeting on ("hello there")) converted to text.   /* true */
  Done.
  ```

  ★★ **Checked before the program runs, which is the whole reason for the brackets.** A pattern is fixed where it is written, so a bad one is refused at its declaration rather than failing on the line that uses it. A function taking `text` could not promise that — its argument is not known until it has one.

  ★★ **One meaning, not two.** The pattern is lowered to an ordinary function before either backend sees the program, so there is nothing for an interpreter and a compiler to disagree about. Reaching for a ready-made engine on each side — .NET's and POSIX's — would have shipped two dialects differing on greediness, classes and empty matches, silently, on inputs nobody tested. That argument decided the design before any code was written.

  **What a pattern can say:** ordinary characters, `.` for any one, `*` `+` `?` for repeats, `|` for either side, `(…)` to group, and `[a-z0-9_]` for a class. It runs on a Thompson automaton written in Cufet.

  ★ **A class desugars to an alternation** — `[a-c]` is exactly `(a|b|c)` — so it needed no new state kind, no change to the compiled form and no change to the engine. What it added is a way to WRITE what was already expressible: "one or more digits" was `(0|1|2|3|4|5|6|7|8|9)+` before it, which works and which nobody would write. ⚠ The cost is states — `[a-z]` expands to 26 characters and the branches joining them — and a class over a large range is not free.

  ★★ **It cannot hang.** `a*a*a*a*b` against a long run of a's with no `b` is the input that makes a backtracking engine try every way of dividing them between the stars — exponential, and the reason "regular expression denial of service" is a phrase. The set of live states is carried forward one character at a time, so the cost is linear in the subject however the pattern is shaped. The price is backreferences, which an automaton cannot express.

  ★ **What is still refused is refused BY NAME** — anchors and counts. Refusing beats taking them literally: a refusal that says *not yet* becomes support later and every program written against it keeps meaning what it meant. That is not hypothetical, and it has now happened TWICE in this one arc — `a*` was refused that way and repeats landed, then `[a-z]` was refused that way and classes landed. Reading `a*` as two characters, or `[a-z]` as five, would have changed meaning in silence on the day each shipped. An unknown escape, an empty pattern and an empty side of a `|` are refused for the same reason.

  ⚠ A value is spliced INTO a pattern, never concatenated into it, so `Define regex p, given (…)` is refused — the same guarantee `run "grep" with arguments (…)` makes.

  ⚠⚠ **The pull gate was nearly lost to the lowering.** A pattern becomes an ordinary function in the parser, and after that there is no literal left for the checker to ask about — so a pattern was briefly writable with no `Pull a book on regex.` anywhere. Measured, not theorized. The lowered function now carries its language, which also replaced the runnable-`cufet` flag: two languages wanting one gate is the moment a boolean becomes a name.

  ⚠ `regex` is NOT reserved — a language book's name never is, because nobody can reserve `inventory` in advance. `Define regex as 5.` still works.

- **`examples/parsing/logtriage.cufe` — the first real program written with patterns.** It triages a log by the shapes its lines hold, which is the case patterns are actually for: a log is never written for the thing that reads it, and half of what matters in one is a shape rather than a word. `contains` asks whether an exact text is in there; a pattern asks whether a SHAPE is.

  ★★ **Writing it measured three edges of the design, and each ruled out an obvious program.** A pattern cannot be assembled at run time — so `search.cufe` can never become a real grep, and that is the same guarantee that makes injection impossible here. A pattern gives back a `fact` rather than the text it matched — there are no captures, so nothing can be extracted. And a pattern asks whether a subject HOLDS a match, never whether the subject IS one — so **validation has no spelling yet**: `[[0-9]+]` is held by `abc 42` exactly as firmly as by `42`.

  ★ **What survives all three is classify, count and flag**, which is what the program does rather than pretending to validate. It named the next slice on the way: anchors, already refused by name, are the whole fix for the third edge.

  ⚠ The dots in its address pattern are ESCAPED, and that is load-bearing rather than decorative: unescaped, `.` matches the `-` and `:` inside `2026-09-11 08:14:02`, and every timestamped line would have been counted as naming an address. A wrong answer with no error.

### Fixed

- **`\t` in a pattern was refused with advice that handed you the letter `t`.** The hint read *"write 't' on its own if you meant the character"* — which is wrong for someone who wanted a TAB, and wrong silently, because `t` is a perfectly good pattern that simply matches something else. It now names the character and says it needs no escape, inside a class as well as outside one.

  ★ **Nothing was missing but a spelling.** A literal tab and a literal line break both work inside a pattern already — a pattern may run across lines the way a `<<...>>` literal does — so this was never a capability gap. MEASURED both ways, and pinned by a test, because the hint now promises something that has to keep being true.

  ⚠ **Documented alongside it: matching is exact, and that includes case.** `[WARN]` does not match `warn`, and does not complain — it answers `false`. That is the one place this book can still give a WRONG ANSWER rather than a refusal, so `docs/BOOKS.md` now says so and shows the spelling that carries the choice (`[[Ww]arn]`).

- **A function's local may be named like a shared constant.** A body's parameters and locals used to share ONE scope with the top-level constants imported for it, so declaring a local named like one was refused as a same-block redeclaration — and `Define a shadow` could not rescue it, because a shadow answers an ENCLOSING name and there was no enclosing scope to answer.

  ```cufet-fragment
  Define tally as 42 permanently.

  Bind number to inner:
      Define a shadow tally as 1.    /* refused, until now */
      Return tally.
  Done.
  ```

  ⚠⚠ **The MESSAGE is why this went unnoticed.** It said *"already defined in this scope … in the same block"* about two different blocks, and offered *"choose a different name"* while never mentioning the keyword that exists for exactly this. It talked the reader out of the right fix, so the tests pin the wording as well as the behavior.

  ★ **Twelve sites, one shape** — six in the checker (functions, methods, getters, setters, unmakers, operator overloads) and six in the interpreter. The compiled backend needed no change: C's own block scoping already gives a shadow its own variable.

  ★ Found by the doc fence tests, which is what they are for. A prelude helper named a local `total`, and because the prelude is spliced into every program that made `Define total as 42 permanently.` stop compiling everywhere — including in a documented sample in GRAMMAR.md.

- **A backslash escapes a bracket inside an axiom.** The scanner counts `[` / `]` pairs to find where foreign source ends — right for C, where `argv[0]` is a subscript, and wrong for a language where `[` opens a character class. `[\[]` failed to lex at all and `[[^]]]` died on an unexpected `]`; both are now one axiom.

  ⚠ **Counting ONLY — nothing is unescaped.** The consumer still receives exactly the characters written, which is the promise the brackets make. Verified by running C rather than by reading the output: a two-backslash source string measures 3 characters on both backends, and `[a\\]` still closes because the first backslash escapes the second.

  ★ The rule is language-agnostic, which is what makes it allowable — the lexer comment used to say understanding escapes "would mean knowing which foreign language this is", true of quotes and comments and false of a backslash. That comment is corrected in the same change rather than left standing.

  ⚠ MEASURED before changing it: no axiom in `examples/`, `tools/` or the prelude contains an escaped bracket, and `"\\["` in C is backslash-escapes-backslash then a bare `[`, which counts exactly as before. It was done for `regex`, which is the first consumer to need it.

## [0.21.0] — 2026-09-11

### Added

- **`Exit.` and `Exit with <number>.` — a program chooses its own exit status.** The second slice of *the shell, scriptable in Cufet*: a script that cannot say it failed is not one a caller can build on.

  ```cufet-fragment
  If the number of the arguments is 0:
      State "usage: greet <name>".
      Exit with 2.
  Done.
  ```

  A statement, legal wherever one is — inside a function, a loop or a rabbit — and `cufet greet.cufe` leaves with the same status a compiled `./greet` does.

  ★★ **Leaving UNWINDS rather than abandons.** Every open block's destructors run on the way out, on both backends. The interpreter gets it free — `ExitScope` already sits in a `finally`, so an `Exit` propagating out runs each block's unmakers exactly as an exception does — and the compiler's `cufet_exit` runs `cufet_run_unmakers_to(0)` before `exit()`, which is what the fault path already did. That was the one thing worth being careful about: the runtime's own comment records a destructor silently not firing as a real divergence caught once before, and choosing to leave early must not become the second way to lose one.

  ★ **0 to 255, whole, and refused otherwise** — at check time when the number is written out, where it runs when it is computed. ⚠ The operating system keeps only the low eight bits, so `Exit with 256.` would leave with **0**: success, from a line that plainly meant failure. That is the silent reinterpretation the `bits` narrowing rule already refuses, in a place where the cost of getting it wrong is a build that reports green.

  ⚠ A fractional status and an out-of-range one get **different sentences**. One message covering both told someone who wrote `Exit with 2.5.` about the low eight bits, which is true of a different mistake than the one they made.

  ⚠⚠ **`exit` is now RESERVED.** `exit-code` is a single identifier to the lexer, so the field you read off a child's `run` result is untouched — `Exit with 3.` on this side and `the exit-code of` on that side are one word pointing both ways, the same shape `arguments` took. Nothing in the tree used `exit` as a name.

  ⚠ **1 and 2 are ambiguous when interpreted, and cannot be otherwise.** `cufet` itself leaves with 1 for a program it refuses and 2 for a command line it does not understand, so `cufet run.cufe` answering 1 could be either. A compiled program has no such overlap. Every interpreter shares this; it is documented rather than worked around.

- **`the arguments` — a program can read what it was invoked with.** A `series of text`, and the first slice of *the shell, scriptable in Cufet*.

  ```cufet-fragment
  For each arg in the arguments, repeat:
      State arg.
  Done.
  ```

  `cufet greet.cufe alice bob` and a compiled `./greet alice bob` both print `alice` then `bob`.

  ★★ **The program's own name is not in it, and cannot be.** Those two invocations disagree about the head — `cufet` against `./greet`, with the script path present in one and absent in the other — so there is no definition of argument zero the two backends could share. It is left out rather than defined differently on each side, which is the only reason the line above says the same thing both ways.

  ★ **A series, never a `voidable`.** The environment is a keyed lookup, so an unset name is `void`; arguments are a sequence, and none of them is an EMPTY series. The two read alike and are not the same shape, so the naming does not pretend they are. Cufet parses no flags either: `--name value` is two arguments and what they mean is the program's business.

  ⚠⚠ **`arguments` is now RESERVED, and no variable or field may be called that.** It is the only word in this area that is reserved rather than contextual, and the reason is that it has no tail: `the arguments` is the whole phrase, while `the current directory` is promoted only because `directory` must follow. `the X` is already how a variable named `X` may be written, so the accessor and an ordinary name are the same spelling in the same position — and separating them by whether such a variable is in scope would make a line's meaning depend on the scope above it, which is what `Pull math.` is refused to avoid. Nothing in the tree used the name.

  ★ `run <prog> with arguments (…)` is unaffected. One word now points both ways — what a child is handed, and what this program was handed — and the two positions never compete.

- **`examples/systems/search.cufe` — the corpus's first script.** A grep-alike: it reads `the arguments`, prints `path:line: text` for every match, and leaves with grep's own status contract — 0 matched, 1 nothing matched, 2 a file could not be read or the command line made no sense.

  ★ It exists because `the arguments` and `Exit` had shipped and no PROGRAM had used either — only tests. It also walks `read all lines from the file`, which no example had reached before.

  ★ **The 1 is the point.** `if search TODO notes.txt; then …` works only because "nothing matched" comes back as a status rather than as a sentence, and a status is the one thing a caller gets that is not text. Every other program in the corpus prints and stops.

### Changed

- **A range counts up, or is empty — it no longer turns around.** `range 1 to 0` was `1, 0`, because direction was inferred from which end was larger. It is nothing now.

  ⚠⚠ **The inference was silent in the direction that hurts.** `For each n in range 1 to the number of xs` — the most ordinary index loop there is — ran TWICE, BACKWARDS, over an empty collection instead of not running. Nothing said so; the loop body simply executed with a position of 1 and then 0.

  ★ **MEASURED before changing it: 25 ranges across the corpus and NOT ONE descending**, against three guards written purely to dodge this — two in `tools/shell.cufe`, one of them carrying a comment naming the trap, and one in the pattern engine. A feature nobody used was costing real programs a workaround apiece, which is the clearest case for a default being wrong.

  ★ **Counting down needs no syntax of its own:** `range 1 to 100 sorted in reverse`. A range is an ordinary series, so the operation that reverses one reverses this — no new keyword, and no name spent. It also matches the rule this language states elsewhere: a default is a voiceable choice, not an inferred silence.

  ⚠ **BREAKING, so it is made loud where it can be.** A range written with both ends as literals and ending below where it starts is now a static error naming `sorted in reverse` — because a program relying on the old reading would otherwise stop looping in silence. With a computed end there is nothing to refuse and empty is simply right.

  ⚠ The comment that stood over this code already SAID "a descending or zero-width range yields an EMPTY series", directly above a loop that counted down. The note and the code had disagreed long enough that the note lost.

- **The shell and the REPL quit on `Exit.` rather than `Leave.`** One word for one idea: the statement a script ends itself with is now also the line you type to end an interactive session.

  ⚠ **Breaking for anyone with the old word in their fingers.** `Leave.` is no longer special in either tool — it is an ordinary line, which in the shell means "run a program called `Leave.`" and in the REPL means a line appended to the session.

  ★ **This reverses a deliberate choice, and the reason is worth keeping.** `tools/repl.cufe` used to record that its quit word was *"the REPL's own word rather than Cufet, so it is only heard when nothing is half typed"* — chosen precisely so it could never be confused with something you meant to evaluate. Now that `Exit.` is a real statement, the two readings agree instead of competing: the session IS the program, so ending it is what the line already meant.

  ★ **The half-typed guard is what keeps that true**, and it was already there. `Exit.` is only heard as a quit when nothing is open; inside a construct it is an ordinary line, appended like any other. Measured: typing `State "one".`, then `If 1 is 1:`, `Exit.`, `Done.`, `State "after".` prints `one` and nothing else — the session now describes a program that exits inside the `If`, and replay honors it rather than second-guessing it.

### Fixed

- **A failure message is any text, not just a literal.** `a failure "'{word}' is not a reading"` works now, and so does a variable holding one. The category could always be an expression; only the message was pinned, so a failure could not name the thing that went wrong — `examples/parsing/recursivedescent.cufe` says *"expected a number"* and could not say WHICH thing was not one.

  ★ **One line, because everything downstream was already general.** The AST typed the message as an `IExpression`, the checker already refused a non-text one, and both backends already evaluated it. The parser was the only place holding it to a single token.

  ⚠ The discriminator is an allowlist of tokens that begin an expression, because bare `the failure` has to stay readable. Measured across the corpus and the tests, a bare one is only ever followed by `off`, `but`, `is`, `has`, `.`, `,` or `)` — every one a keyword or punctuation, none of them an expression start.

- **A `Try` whose body and handlers all return counts as definitely returning.** The checker refused a function whose every path plainly returned, saying it *"can reach its end without returning one"* — a false refusal, and about a program it had in front of it. `DefinitelyReturns` had arms for `Return`, `If`, `Judge`, `Pull` and `PullRabbit`, and none for `Try`.

  ⚠ A handler that SUPPRESSES without returning is still refused, and must be: suppressing is exactly the case where control continues past the `Try`.

- **A task can re-raise a failure caught from a helper — the compiler refused to build one.** `InferTaskResultType`'s walk descended into `If`, `While`, `RepeatUntil`, `ForEach` and `PullRabbit` but not `Try`, `Judge` or `Pull`, so a task whose only `return a failure` sat in a handler came out typed `number` rather than `number or failure`. The literal then reached `EmitAsType` with a target that could not hold it and died as *"'a failure' is only valid where a 'T or failure' is expected"* — while the interpreter ran the same program.

  ★ It is not an exotic shape. A task cannot PROPAGATE — `or pass the failure off` needs a declared fallible return type and a task header declares nothing — so catching and re-raising is the only way a task hands a helper's failure outward.

- **A built failure message no longer dangles across a task boundary.** The failable deep-copy carried the message pointer without copying it; its own comment said *"the tag + the STATIC message/category"*, which was true only while a message could not be anything but a literal. Once it could be built, the text lived in the arena of the task that raised it and was read after that arena was popped.

  ⚠⚠ **Introduced by the first entry above and found by the third.** Widening the message reached a copy path whose assumption nobody had reason to look at. It printed the RIGHT text in one program and garbage in another of the same shape — which is what reading freed memory looks like, and why a single green run is not evidence. Its test runs the binary five times.

- **Reading a task's result takes ownership of its failure.** Two things follow, and they are the same rule seen from either end.

  **An awaited task that faulted propagates the fault at the await.** It used to hand the awaiter a fabricated `0` and carry on. Once a worker stopped calling `exit()` and started unwinding (above), it published nothing — and the await's no-result branch had been written for a task *abandoned by an interrupt*, so it zeroed the result and gave the program a number to compute with. The result box now says which ending it was.

  **And a fault the awaiter claimed is not announced again at `Done.`** Catching a task's fault at the await and suppressing it still killed the program: the rabbit joined that same task moments later and reported the identical fault a second time. Handled meant handled everywhere except here. The box carries a read flag, the interpreter's handle a `WasRead`, and the join reports only what nobody took.

  ★ **Fire-and-forget needs no separate rule.** It has no result to read, so it is never claimed and always reports — the behavior above falls out of this sentence rather than being bolted beside it.

  ⚠ **The seam, stated plainly:** "read it and ignored it" is indistinguishable from "handled it". `but on failure 0` on an await is a real handling, and so is one that discards. That is the latitude `but on failure` already has everywhere else, so it gets no new answer here — but it is where a future complaint would land.

  ★ **Why the suite was green through all of it:** no test awaited a faulting task without a `but on failure`, which is exactly the shape that produced the wrong number. The two tests added with this are that shape and the catch-and-suppress one.

- **A fire-and-forget task ran its `Return` expression in one backend and not the other.** An unnamed task's returned VALUE is dropped — that is documented and intended. The compiler was dropping the **evaluation** with it, so the expression simply never happened:

  ```cufet-fragment
  Pull a rabbit.
      Have rabbit start a task:
          Return cast noisy.        ← `noisy` was never called in the compiled program
      Done.
  Done.
  ```

  Interpreted, `noisy` runs and prints. Compiled, the emitted task body went straight from the statement before it to `return NULL`, with nothing for the expression at all. Any side effect inside it was lost.

  ★★ **Found while starting on rabbits-as-actors, wearing a costume.** The symptom was an unawaited task that divided by zero: a message and exit 1 interpreted, complete silence and exit 0 compiled. That reads exactly like a fault being swallowed, and the roadmap entry for actors described today's behavior in those terms. It was not a swallowed fault — **the division never ran**, because it lived in a dropped expression. Reading the emitted C is what said so; every theory formed before that was about exception handling and was wrong.

  ★ **The branch conflated two cases and its own comment recorded it** — *"a bare `return.` (or a value dropped by a fire-and-forget task)"*. A bare `return.` has nothing to evaluate; the other has an expression whose value is unwanted and whose work is not. They now differ: the expression is emitted for its effects and cast to void.

  ⚠ **The existing test for this shape passed over it, one statement short.** `UnhandledFault_ InTask_RunsTheTasksUnmakers` ends immediately after the rabbit's `Done.`, so "the program died here" and "the program carried on" produce identical stdout — and `AssertFaultOracle` compares stdout only, not stderr and not the exit code. The regression tests below put a `State` after the rabbit, which is the whole difference between seeing this and not.

- **A name that is not ASCII now survives the trip into the C library on Windows.** Nine places where the compiled backend hands a path, an argument or a variable's name across were speaking the process ANSI code page while everything else in the runtime is UTF-8: `the arguments`, `the environment variable`, `the current directory` and changing it, the three path predicates, all three places a file is opened, and `the contents of the directory`.

  ⚠⚠ **The quiet ones were worse than the loud ones.** Reading a file whose name holds an accented letter said *the file was not found* while printing its name correctly — the message came from the UTF-8 literal and only the LOOKUP was converted. `Write`, though, SUCCEEDED and created a DIFFERENT FILE: its two UTF-8 bytes were read as two characters of the ANSI code page and re-encoded, so a program could write a file, read it back through the same wrong name, and never learn the name on disk was not the one it asked for. And the path predicates ANSWER rather than fail, so `the path X exists` returned false with no failure to catch.

  ★★ **Three things had to be true at once for the suite to miss all nine.** Every path and argument in the tests and the corpus was ASCII; the example harness runs compiled binaries with no arguments at all, so `the arguments` had only ever been compiled-tested EMPTY; and CI is Linux, where none of this exists because POSIX deals in the caller's own bytes. It is the mirror of the stranded output lock fixed above — that one only Linux could see.

  ★ The fix is two converters and the wide entry point at each site, so POSIX compiles to exactly the calls it always made. MEASURED, because each would otherwise be re-litigated: no extra link flag is needed, and mingw does not expand wildcards, so nothing but the encoding changes.

## [0.20.0] — 2026-09-07

### Added

- **A task's fault no longer cuts its rabbit off mid-sentence.** An unhandled fault in a task called `exit(1)` straight out of `cufet_raise` — from the *worker* thread, while the main thread was still running the rabbit body. Everything that body had not yet printed simply never happened.

  Measured on a rabbit printing 200 lines beside a task that divides by zero:

  | | stdout lines | exit |
  |---|---|---|
  | interpreted | **200**, every run | 1 |
  | compiled, before | 48 / 59 / 61 / 62 / 49 / 48 | 1 |
  | compiled, after | **200**, every run | 1 |

  A different number every run, and a clean-looking prefix each time, because `exit()` flushes what was already buffered. Nothing looked broken; there was just less of it.

  ★★ **A worker now reports to its rabbit instead of ending the process.** It records the fault in the rabbit's table — one slot per task, keyed on spawn index — and unwinds to the landing pad it already had. `Done.` raises after every thread is joined, which is what makes the body's output complete. That is the rabbit acting as the supervisor it already was: it owns the tasks and joins them, so it is the thing that should be told.

  ★ **Every fault, in SPAWN order — not the first, and not completion order.** The docs already promise `Done.` waits for every task, so reporting one of three broke a promise that was already written down. ⚠ Completion order would have been worse than the bug: compiled tasks fail in whatever order the scheduler gives and interpreted ones in cooperative order, so the same program would print different text on each backend — a nondeterministic MESSAGE, which looks deliberate in a way a truncation does not. One fault reads exactly as it did before; several read:

  ```
  2 tasks failed.
    Division by zero on line 3.
    There's no item 5 — 'names' has 1 item (you can reach items 1 through 1). This happened on line 10.
  ```

  ⚠ **The interpreter changed too, and it was the backend that was already right.** `Drain` always ran every task; only the reporting short-circuited, because the first `GetResult()` threw and the rest were never looked at. It collects now. Control flow that happens to travel as an exception — an interrupt unwind, an `Exit.` — is deliberately not collected and still propagates on its own terms.

  ⚠ Building that message identically on both sides meant dropping `Environment.NewLine` for a literal `"\n"`. It would otherwise have been a Windows-only divergence hiding inside the fix.

  ★ **The mingw landing pad is jumped to for the first time.** Its own note said it was written with the no-unwind form "for the day something does jump to it" — a fault is that day, so the `#if defined(__unix__)` that had kept the pad POSIX-only is gone.

- **The shell pipes and redirects: `sort < names | uniq | head -2`.** `tools/shell.cufe` splits a line on `|`, pulls a `<` and its filename out as the input to the whole line, and walks the segments handing each one's output to the next — an ordinary loop, because `run … with input` made one possible.

  ⚠ **A piped or redirected line goes the CAPTURING way, and job control does not reach it.** Each stage runs to completion before the next starts, so nothing streams and such a line cannot be suspended: `yes | head -1` would not finish. That is the shape Cufet's pipelines already have, and closing it means real concurrent pipes — a language question rather than a shell one. A single command with no redirect still takes the shell's own fork, which is where `vim` and `less` live.

  ⚠ The first stage of an unredirected pipeline is fed `""` — an immediate end of input rather than the keyboard. Reading the terminal there would eat the shell's own next line.

- **The shell has job control: `&`, `jobs`, `fg`, `bg`, and Ctrl-Z.** `tools/shell.cufe` now forks each job into its own process group and hands the terminal to whichever group is in front.

  ★★ **The language needed nothing, and that is the finding.** `setpgid`, `tcsetpgrp`, `waitpid(WUNTRACED)` and `kill(-pgid, …)` are all reachable from the axiom header set as it already stands, and were measured working on both backends before a line of the shell changed — including `fork` from inside the CLR, which was the risk that could have sunk the approach.

  ⚠ **A series cannot cross into an axiom**, so argv is built on the C side through a held address, one word at a time. That is what addresses are for. It carries a constraint worth knowing: an address cannot outlive its rabbit, so the vector is per-launch — and the job table, which must outlive every launch, is ordinary Cufet records.

  ⚠ **The shell no longer uses `Run`, and that is correct layering rather than a gap.** A shell needs each job in its own process group and the terminal moved between them; `Run` deliberately does neither. `run … with the terminal` remains right for its real audience — a program opening an editor and reading its exit code. The shell is the special case underneath it.

  ★ **State is polled once per prompt, not caught with SIGCHLD.** A handler would mean an axiom installing one beside Cufet's own signal machinery, for news that is only ever read at the prompt anyway. And it asks about one job at a time, because only one number crosses back from an axiom and the shell already knows which pid it asked about.

  ⚠ **SIGTTOU and SIGTTIN are ignored by the shell**, without which it stops itself: handing the terminal over and taking it back are both writes to the foreground group, and a process not already in front is stopped for doing that — at the exact moment it was reclaiming control.

  ⚠⚠ **Interpreted, the shell still runs on Windows — with stop and resume missing.** Process groups and SIGTSTP have no Windows equivalent, so Ctrl-Z and `bg` are unavailable there while launching, `&`, `jobs`, `fg`, pipes and `<` all work. The split lives in one `jobs-support` axiom, following the shape `tools/terminal.cufe` already used for `isatty` and raw mode. Writing the POSIX calls straight into the axioms made `cufet tools/shell.cufe` fail on Windows with a gcc error about `SIGTTOU` before the shell could print a prompt.

  ⚠ Ctrl-Z and the terminal handover are **not exercised by any test**, because both need a real terminal and a person at it. What they rest on is verified: stopped jobs are remembered, `fg` and `bg` resume, and `tcgetpgrp` answers under a pty. `fg` and `bg` are bare — they take the most recent job.

- **`run <prog> with input <text>` — feed a child's standard input, and a shell can write its own pipelines.** There was no way at all for a program to supply a child's stdin: the only path was to be a later stage of a `|` pipeline, and a pipeline is written into the source. A shell cannot write one — it learns how many commands there are when someone types them.

  ★★ **It needed no new stream kind, because a Cufet pipeline was never OS pipes.** `cufet_run_capture` takes stdin as *text* and writes it to a temporary file, so `run A | run B` already runs A to completion and feeds its output to B. One modifier was the whole gap, and both outstanding shell features fall out of it. A redirect is a file read:

  ```cufet
  Define body as read all from the file "notes.txt".
  Define counted as run "wc" with arguments ("-l") with input body.
  ```

  and a pipeline whose length is not known until it runs is an ordinary loop:

  ```cufet
  Define stages as a series of text with ("sort", "uniq", "head").
  Define carried as body.
  For each stage in the stages, repeat:
      Define step as run stage with input carried.
      The carried becomes the output of step.
  Done.
  ```

  ⚠ **`with input ""` and no `with input` are different**, and the difference is load-bearing: the first hands the child an immediate end of input, the second leaves it reading wherever this program reads. A child asked to count what it is given must see nothing rather than wait.

  ⚠ Only the **first** stage of a written `|` may say it — every later one is already fed, and a program has one standard input. And it cannot be said with `with the terminal`: one hands the child the real keyboard, the other types for it.

  ⚠ `input` is not a free word — it is already **bound** at global scope to this program's own standard input stream, which is different from being reserved. The modifier neither takes that name nor shadows it.

- **`run <prog> with the terminal` — hand the child the terminal and still get its exit code.** A shell wants to open an editor and then ask whether it saved, and that was unspellable: the expression `run` captures the output through a pipe, so anything that draws cannot start, while the statement `Run` hands over the terminal and returns nothing at all.

  ```cufet
  Try to:
      Define outcome as run "vim" with the terminal with arguments ("notes.txt").
      If the exit-code of outcome is 0:
          State "editor saved cleanly".
      Done.
      Otherwise:
          State "editor exited with a problem".
      Done.
  Done.
  In case of failure:
      State "vim is not installed".
  Done.
  ```

  ★ **The same `result` record, not a new type.** `output` and `errors` come back `""`, which is honest rather than arbitrary — they are empty *because* they went to the terminal instead of into a pipe. Only `exit-code` carries anything, which is the one thing the statement form cannot give you. A bare number would have split `run`-as-expression into two return shapes a reader has to remember, and an ambient `$?` was refused outright: Cufet has no other implicit-global state.

  ★ **The two modifiers are independent and compose in either order**, including `with arguments <series> with the terminal` — the case expected to fight the parser, because a series expression then sits directly before a `with`, which is also how a record shape is spelled. It parses. Order-freedom cost one loop where the old code had one `if`.

  ⚠ **`terminal` is contextual, never reserved.** Matched by lexeme in the run-modifier slot, the same treatment `at … bits`, the type names, `axiom` and the `random` family get. `Define terminal as 5.` stays legal and the bundled `terminal` module keeps its name.

  ⚠ **Two refusals, both because the alternative is silent.** `Run "vim" with the terminal.` is rejected with a message showing where to put the exit code — accepting it would discard the only thing the modifier is for. And a piped stage cannot say it, because a pipe carries the child's output to the next stage while this sends it to the screen: the same bytes, two places.

  ⚠ The child inherits **this program's own** stdin, stdout and stderr — a terminal when this program has one, a pipe when it does not. `with the terminal` is the right name for the common case; the promise is that the child gets what this program has.

  ⚠ A child killed by a signal reports **128 + the signal number**, so Ctrl-C gives 130. That is not a new rule: both backends already derived it that way, and the compiled runtime's two launch paths now share one `cufet_exit_status` so they cannot drift apart on it.

- **The playground has the examples in it.** 33 of the corpus's 38 programs, in a menu, grouped by the folders they already live in — `basics`, `algorithms`, `parsing`, `structures`, `language`, `concurrency`, `systems` — which read as an order to meet them in. Picking one loads it into the editor. The corpus is the best account of what the language can do, and until now none of it was reachable from the page that exists to show the language off.

  ★ **A menu, not a dropdown, and it lives in the page header.** A native `<select>` reads as a setting you are changing; this is navigation — you are going to look at something. So it is a disclosure button carrying three drawn rules and the word *Examples*, opening a grouped panel: the glyph says it opens, the word says what is behind it. Arrow keys walk it, Escape closes it and returns focus to the button, and a click anywhere else dismisses it.

  ⚠ It sits in the header rather than in a pane **because of what a narrow screen does**: stacked, the panes go one above the other, so a menu belonging to a pane lands halfway down the document under the editor. In the header it is in the same corner at every width. It is also the last thing in the nav, which the panel depends on — the panel is anchored to its right edge, so from anywhere else it opens leftward off a phone.

  ★ **The editor's gutter is narrower**, which is a phone fix that helps everywhere. Monaco reserves width for five digits of line number, a decorations strip nothing draws in, and a glyph margin for breakpoints this page cannot set — and on a phone that width comes straight out of the code. Narrower still below 820px, where folding's gutter costs more than folding is worth; `matchMedia` answers again when the phone is turned sideways.

  ★ **Run still runs the file in the editor**, because that is what `cufet <file>` does. No notion of a "main file" had to be invented: a program's siblings are reached by `Pull`, not by a manifest, so picking a different example is the whole of switching programs. Picking a library and running it gives the *"declares things but never does anything"* refusal for free.

  ★ Multi-file examples work: `ledger.cufe` pulls `bookkeeping.cufe`, which is already placed at boot. Picking does NOT run — reading something and running it are two decisions.

  ⚠ **Four are left out, for two different reasons, because a list of examples promises that the things on it work.** `foreign`, `foreign-memory` and `subprocess-pipes` need a C compiler or real processes, and are selected out by scanning for the CONSTRUCT anchored at the start of a line, never the bare word: `examples/language/axioms.cufe` discusses C axioms at length in its opening comment while using none, and a word search drops a working example with nobody the wiser. Measured, that scan picks exactly the three the runtime reports as unable to run here.

  The other two are behavioral and no scan could see either. `sudoku.cufe` starts fine and cannot FINISH: it needs more stack than a browser has, prints a partial board and stops. `gameoflife.cufe` runs perfectly and finishes — it is left out because it prints one board per generation and the point is watching them ARRIVE. A terminal writes output as it goes; this page buffers a run and paints it once, so the animation becomes a static wall of boards.

  ★★ **An exclusion says whether the runtime can CHECK it.** Three are refused outright and the test fails if they ever stop being refused, so the entry cannot go stale. `gameoflife` is a judgment about presentation that nothing can verify, and it is marked `verifiable: false` rather than dressed up as a fact — with the two smaller things that CAN be held to it: the reason is written down, and the program must still run, so a real breakage cannot hide behind an exclusion made for a different reason.

  ★★ **And the test holds the scan to that, in both directions** — every listed example must actually run, and every example left off must actually be unable to. The second half is the one no one would check by hand: an over-matching scan just leaves a row out, and the picker still looks fine.

- **The playground shows squiggles.** `Check` has been exported since the playground was built and **nothing ever called it** — the machinery worked, and the page had no diagnostics for its entire life. The editor now asks on boot, on every edit (debounced), and again once a run releases the runtime.

  ★ **The same diagnostics as the extension, from the same code.** `Check` answers one JSON object per line — the shape `cufet check --json` already emits — and the page parses it exactly as `editors/vscode/extension.js` does, down to the rule for where the mark goes: underline the code on the line rather than its leading indentation, and never draw a zero-width range, because an invisible squiggle is worse than none.

  ★ **Style advice reaches the page for the first time.** The old `Check` returned only the first exception, so the linter's warnings — *this line opens with 'state' — write 'State'* — could not arrive however the page asked. Warnings now come through with `"severity":"warning"`.

  ⚠ **Style is judged only on a program that parses and type-checks**, which is the CLI's rule and its reasoning: advising someone on how a line reads while it is still wrong buries the thing they actually need to fix. A program with both faults reports only the error.

  ⚠ No `column` is emitted, though the CLI has one — the extension ignores it and draws by line, so a field nothing reads would be invented surface.
- **`Judge` arms can name a VALUE, not only a type.** `It is "cd"`, `It is "fg" or "bg"`, `It is -1` — the header states `where it is` once, and each arm completes it with a constant instead of a noun. Arm values are literals (number, text, a bit pattern, `true`/`false`), because a case has to be a fixed thing you can read beside the others.

  ★★ **The trigger was `tools/shell.cufe`, and it has been rewritten to use this.** Its command dispatch was four `If cmd is "…"` blocks, each setting a mutable `builtin` flag whose only job was to let a fifth block mean "none of the above". The flag is gone: the four are arms and the fifth is the `Otherwise`. That flag is the signature of a construct being routed around, which is the trigger this entry sat behind on the roadmap — nothing had wanted to judge a value until the shell did.

  ⚠ **`Otherwise` is required, and always will be.** No set of values can be proved to exhaust a type, so a value judgment defaults its coverage rather than proving it. That requirement is the whole of what it buys over an `If` chain, which can silently do nothing.

  ⚠ **One kind of arm per judgment.** Mixing a type arm with a value arm is refused: a judgment dispatching on a tag *and* on a value would have to answer what happens when both could match, and nothing has needed to ask. Refusing it now takes nothing back later.

  ★ **A value arm narrows nothing**, and that is what makes it cheap everywhere. Matching `"cd"` says nothing about the subject's type that its declaration did not, so `it` reads at the subject's own type — which is why a value judgment works on a subject that is not a closed union, why the native backend needs no tag to dispatch on, and why a `bury` inside one is a plain resumption with no narrowing to restore.

- **The linter reports a `Judge` arm that can never run.** An arm naming what an earlier arm already named is dead — the first match wins — and until now nothing said so. Both kinds of arm, because they fail identically: `A number` twice and `It is "cd"` twice are one mistake with two spellings. A grouped arm counts as having taken everything it names, so `A number or a text` followed by `A text` is reported too, and two bit patterns written in different bases are one value.

  ★ **Advice, not a refusal, and deliberately.** The meaning is not in doubt and the first-match rule is the one an `Otherwise if` chain already follows, so refusing it would break programs to say something a warning says just as well. What earns the warning is that `Judge` is the construct whose promise is that its arms are the cases you thought about — and it already refuses an arm written *after* `Otherwise` on exactly these grounds.

  ⚠ **This was never specific to value arms.** Duplicate TYPE arms have always been accepted in silence; the value arms added in this release simply inherited it. Measured across the 41 programs in `examples/` and `tools/`: no dead arm anywhere, so nothing in the corpus changes.

- **Documentation comments: `///` and `/** … */`.** Read as documentation rather than as a note to whoever opens the file, and carried on the declaration below them by the trivia the lexer already keeps. A doc comment's content is **Markdown** — not an XML tag vocabulary, because the signature is already English and the docs this project writes are already Markdown.

  ★ **Nothing downstream had to change.** Comments ride on the following token, so the parser still cannot notice that comments exist, and no `SkipNoise` site is involved.

  ⚠ **Two carve-outs, so an ordinary comment cannot become documentation by accident.** Four or more slashes stays an ordinary comment — `////////` is a divider somebody drew, and a divider quietly landing in a generated page is the one way this marker misfires. And `/**/` stays an empty ordinary comment rather than a doc comment nobody closed, which otherwise fails the whole file with an unterminated-comment error pointing at a comment that is fine. Both spellings were unused across the corpus (measured: 0 occurrences of each), so nothing existing changes meaning.

  ⚠ **A doc block drops the leading `*` on its continuation lines**, along with the whitespace before it and one space after. This is the only place the lexer touches a comment's inside, and it removes a marker rather than reformatting: the content is Markdown, where `  * more text` is a **bullet list item**, so keeping the star would render a paragraph as a list. Anything past that one space is kept, so a nested list or an indented code block is still the author's. Ordinary block comments are untouched, exactly as before.

  ★ **The feature has an example.** `examples/language/documentation.cufe` documents a small bill-splitting pair, and says what a doc comment is FOR: the signature is already English, so what is left worth writing is *why*, and *what can go wrong*. Its own file header is an ordinary `//`, because `///` documents a DECLARATION — something you can call, construct or pull — and a file is not one of those.

  ⚠ **Generated pages are still unbuilt.** Hover reads these today; pages wait on there being other people's books worth pointing at.

- **Hover shows a name's documentation, in the editor.** Put the cursor on a function or a type — at a call as readily as at its declaration — and the `///` or `/** … */` comment above its declaration comes back as rendered Markdown.

  ★★ **The editor does no name resolution, and that is the design.** `cufet tokens --json` already answers positionally, so each name occurrence now carries the documentation of whatever it REFERS to — usages included. Hover is a lookup in a stream the extension already reads. An editor-side resolver would be a second implementation of scoping that could disagree with the colors; this one cannot, because it is the same answer arriving on the same token.

  ⚠ **Functions and types only**, and the restriction is load-bearing rather than a limit of effort. The doc table is keyed by the name as written, so a parameter that happens to share a documented function's name would otherwise answer for it — and a hover card with the wrong documentation is worse than none.

  ⚠ `doc` is omitted from the JSON rather than emitted as null. Nearly every token has none, and a null field on each would be most of the stream.

- **The bundled books are documented, and hover shows it.** `math`, `collections`, `chance` and `rabbit` now carry `///` documentation on the module and on every member, and an editor shows it wherever the name is used — at the `Pull`, and at each `‹book›'s ‹member›`.

  ⚠⚠ **A bundled book's documentation is read from its OWN source, against its OWN tokens.** The prelude is lexed and parsed separately by the checker, so its declarations carry the prelude's line numbers — looking those positions up in the program's token list finds another file's word, or nothing. Documenting a bundled book used to produce silence for exactly this reason, and the fault was invisible: the comment was there, the mechanism ran, and the answer was empty.

  ★★ **Member documentation is keyed by OWNER, not by name.** `math` has a member called `round`; so might your program. Measured, by removing the owner lookup: a program with its own `round` calling `math's round` was handed *its own* documentation on the book's function — a confidently wrong hover card, which is worse than none. Getters are qualified for the same reason and answer **only** through an owner: `amount`, `note`, `share`, `pi` are too ordinary to speak for themselves.

  ★ **`rabbit` is a book like any other and now reads as one.** `Pull a rabbit as hopper.` emitted no token for `rabbit` at all, so it was the one pulled book that could be neither colored nor asked about. It is a region like `math`, because that is what it is.

  ⚠ **An alias still answers nothing.** `Pull greeting-kit as kit.` — the table is keyed by the name declared and an alias is a different word, so hovering it is a miss rather than a wrong answer. Pinned by a test, so it cannot start answering in silence.

- **A blank `///` line is a paragraph break.** It used to be dropped, which joined every paragraph with a single newline — and a single newline in Markdown is ordinary whitespace, so a doc written in paragraphs rendered as one run-on block. Invisible in the JSON, wrong in the only place it is ever read.

- **A module hands out what its interface declares.** Every member used to be public API, permanently — a module author had no way to say *this is my helper, do not call it*. Declaring an interface now says what you offer, and only that is reachable from outside.

  ```
  Define object greeting-kit with () and greeter and module: ...

  Pull greeting-kit.
      State cast greeting-kit's greet on ().     ← in `greeter`, so reachable
      State cast greeting-kit's helper on ().    ← refused
  Done.
  ```

  ★ **Declaring nothing hands out everything**, and that is a decision rather than a default: a module IS an object, and an object exposes its methods. The interface is a positive declaration of what you offer rather than a marker on what you keep — which is why no module written before this changed meaning. Measured: not one module in the corpus conformed to a non-marker interface, so nothing existing was affected.

  ⚠ **`one` is inside; everything else is outside.** A helper has to stay reachable from the thing it helps, or the feature would forbid the use it exists to allow. ★ That rule also closes a hole a name-based check would have left wide open: a module pulled under an ALIAS is still restricted, where "is the target spelled like the module?" would have let `kit's helper` straight through.

  ★ **`terminal` is the first module to hide anything**, and it is why this was worth doing: eleven members, of which the shell and the REPL use five. The other six — key decoding, redrawing the line, measuring a shared prefix — are how the line editor works, and were reachable by anyone. It now declares `prompter` and hands out those five.

  ⚠ The refusal names what IS available, because "no" without "instead" is half an answer.

- **A bundled book has its own file scope, private to it.** `math`, `collections`, `chance` and `rabbit` are now given the same file-privacy rename the loader has always applied to an external book — a top-level name in `math.cufe` becomes `log-two in math`, which cannot collide with anything a program declares and cannot be written by one. **The two kinds of book agree.**

  ★ **`log 2` is written once instead of three times.** That constant appeared twice in `exp` and once in `log`, 28 digits each, because a bundled book had nowhere to put a helper — the roadmap entry had recorded exactly that cost.

  ⚠⚠ **The blocker was not what the roadmap said it was.** Privacy was only half: a bundled book's bodies imported **nothing** from the top level, so its own file scope was invisible whether private or not. That guard was written for a real bug — the prelude is prepended to the writer's program, and a program declaring `Bind number to total` broke `log`, whose running sum is called `total`. It is now narrowed from "import nothing" to "import your own", which is safe **only because** the names are privatized: a name with a space in it is one no program can write, so importing it can collide with nothing. The two halves do not work apart.

  ⚠ Its own top-level DATA stays hidden, exactly as a writer's does. Bodies see functions and `permanently` constants; the rule about not reading mutable top-level state is not a privilege a book opts out of.

  ★ The prelude is now parsed **per book** rather than as one concatenated blob, which is what makes a per-book rename possible at all — and it means an error inside a bundled book reports a line in the file that wrote it.

  ⚠⚠ **A book checked ON ITS OWN imports its whole top level**, because there is no host to hide from — `cufet check src/Interpreter/Prelude/math.cufe` checks the book AS the program, and nothing privatizes it there. Asking for the renamed name on that path reported `'log-ten' isn't defined` on the very file that defines it, four lines up. **Nothing in the suite checked a bundled book the way the editor does**, so the whole suite stayed green while the extension put a squiggle on `math.cufe`; there is now a test that checks each one on its own.

  ⚠⚠ **It also exposed a latent flaw in "there is nothing to run".** That check asks whether every statement is a declaration — of the CHECKED program, which has the prelude spliced into it. It only ever looked right because the bundled books held nothing but declarations, so the first `Define … permanently.` at a book's file scope made **every program on earth** look like it had something to run, and `cufet build` stopped refusing a file that only declares. The question is about what the author wrote, so the prelude is now subtracted before it is asked.
- **`a set of T` — membership without a value.** Needs `Pull a book on collections.` in scope, the same as `matrix`.

  ```
  Define seen as a set of text.
  Insert "adam" into seen.
  If seen has "adam", state "known".
  For each name in seen, repeat: … Done.
  ```

  ★ **The trigger was `dijkstra.cufe`**, which declared `a map from text to number`, wrote `1` into it and never read the value — a set with a placeholder stapled on. It is now a set, and it is the only program in the corpus that was doing this.

  ★★ **A set is a MAP WITH THE VALUE REMOVED, and is stored as exactly that** — the element keyed to itself, on both backends. Which types may be an element, how they compare, and that iteration follows **insertion order** are the map's answers already, so none of it was decided twice. That order was measured on both backends before any of this was written, because a set whose order differed between them would be an oracle divergence waiting rather than a feature.

  ⚠ **Not sugar over a map, and the difference matters.** There is no unit type to put in the value slot, so sugar would have to store a placeholder number — exactly the workaround being replaced — and every message would name a value nobody wrote. `SetType` is its own type at the type level and a map only underneath.

  **`Insert` is idempotent**, which is what a set means: inserting what is already there is not an error and not a second copy. ⚠ And it takes no position — `Insert X after the first item of <set>` is refused, because a set has no positions.

  ★ Three refusals name the WORD they want rather than the type they got: `the size of <set>` says write `the number of`; `<map> has X` says write `has a key for`; and the reverse.

  ⚠ **There is no removal.** Nothing in the corpus takes anything back out of a set, and a spelling invented without a caller is one that has to be lived with. Adding it later is free; taking it away would not be.

### Fixed

- **A module's refusal leaked the loader's lifted name.** The first version of the message above said *"'terminal' declares 'prompter in terminal'"* — a synthesized name nobody wrote, produced by the book loader's file-privacy rename. `ModuleTypeLifting.DisplayName` exists for exactly this, and its own remarks record that the same leak shipped once before unnoticed; a new message is a new chance to forget it.

- **Tail recursion runs in constant space, on every compiler and every optimization level.** A `Return cast <this same function> on (…)` — where nothing has to run between the call and the return — is now emitted as an assignment to the parameters and a jump to the top of the function. No call, so no stack frame. A 50,000-deep accumulator that previously exhausted the stack now costs one frame.

  ★★ **It was CI that found this, and the test was right.** `TailRecursion_IsStillFlattenedIntoALoop` passed on a machine with gcc 16 and failed on GitHub's older gcc, with nothing changed between them. The test was asserting that *gcc* flattened the self-call — someone else's optimizer — and it happened to.

  ⚠⚠ **The generated C never asked for a tail call.** A number comes back through a hidden pointer, because `CufetDec` is 24 bytes, so the callee's result is copied into the caller's slot *after the call returns*. Measured: `__attribute__((musttail))` on that shape is refused outright — *"cannot tail-call: return value used after call"* — while the same function returning a fact is accepted and loops at `-O0`. A new enough gcc saw through the copy and jumped anyway; an older one could not, so the same program ran forever on one machine and died on another.

  ⚠ **Applies to a direct self-call only, and only when nothing must run first** — no unmakers to run, no files to close, no exception frame or rabbit arena to leave. That is asked of the generated cleanup itself rather than guessed at, so the rewrite happens exactly where the ordinary path would have emitted a bare `return f(x);`. A program that uses unmakers anywhere keeps ordinary recursion, because the unmaker frame is emitted program-wide.

  ★ **The test that pins it is no longer Linux-only.** It was gated because mingw did not flatten this; the flattening is now the compiler's own, so it holds on Windows too — and a regression goes red on any machine that runs the suite instead of waiting for CI.

- **The deployed playground was dead for ten minutes after every push.** Reported from the live site: the page loads, the editor works, and the Run button stays disabled for ten or eleven minutes. The console said why — every one of our assemblies blocked by Subresource Integrity:

  ```
  Failed to find a valid digest in the 'integrity' attribute for resource
  '.../Cufet.Interpreter.wasm' ... The resource has been blocked.
  ```

  ★ **GitHub Pages serves everything with `Cache-Control: max-age=600`.** After a deploy the browser holds the PREVIOUS `dotnet.boot.js` for up to those 600 seconds while fetching the NEW `.wasm` files, so the old manifest's SHA-256 values are checked against new bytes and fail. 600 seconds is exactly the ten to eleven minutes observed. The runtime now starts with `disableIntegrityCheck`.

  ★ **Only OUR three assemblies ever failed, and that is what identified it** — the framework ones are byte-identical build to build, so a stale manifest still describes them correctly. Confirmed twice over: the served bytes hash to exactly what the deployed manifest asks for, so the two agreed and the browser was comparing against something older; and ticking DevTools' *Disable cache* made the page load immediately.

  ⚠ **What this gives up.** SRI defends against the HOST serving tampered assemblies. Transport is still authenticated by HTTPS, the page carries no credentials and no user data, and the alternative is a public playground reliably broken for ten minutes after every push. Blazor ships the same trade as `BlazorCacheBootResources=false`.

- **Seeding a file can no longer keep the interpreter from starting.** The worker places the files examples read *before* it reports ready — deliberately, because the page auto-runs the instant it hears that, so seeding afterwards is a race. But that put four network fetches on the critical path to a usable page, and nothing capped them: a stalled request held the Run button dead with no explanation.

  Each fetch is now aborted on a five-second deadline and the whole step is raced against the same one, so a chain of slow-but-not-stalled requests cannot add up either. Past it the worker starts anyway and says in the console what it could not place.

  ⚠ This was written while chasing the ten-minute stall above and is NOT what caused it — the cause was SRI. It stays because the failure mode it closes is real and was mine to introduce: a nicety must never be able to hold the point of the page hostage.

- **The playground paints the program as soon as it has a grammar, instead of waiting for the browser to feel idle.** Reported from a phone: the starter program arrived with every keyword, number and mark in the default foreground and only the *names* colored — the semantic layer painting onto a syntactic layer that was not there. It stayed that way. Loading an example fixed it, and so did scrolling.

  ★ **Registering a tokenizer against a model that already exists does not reliably repaint it.** Monaco repaints synchronously only the line ranges an attached view has already reported, and hands everything else to a background pass inside `requestIdleCallback`. A phone booting a 4.9 MB runtime need never grant an idle slot — which is why waiting did nothing, and why scrolling, which reports a range, worked. The page now calls `forceTokenization` once the grammar is registered.

  ⚠ **`forceTokenization` is not in `monaco.d.ts`.** It is load-bearing inside Monaco but unexposed, so reaching it takes a cast — a deliberate bet on an internal, and the reason `monaco-editor` is pinned to an exact version rather than a range. If a future version moves it, the page says so in the console rather than quietly going back to waiting.

  ⚠⚠ **Building the editor *after* the grammar instead does not fix this**, which was measured by doing it: the model's token store is built before any view is attached, so there is still nothing to paint synchronously and the work still falls to the same idle pass. The tokenizer's presence was never the missing piece — something asking for the lines was. That attempt also turned the editor's `theme: 'vs-dark'` placeholder into an override, because `create` calls `setTheme` whenever the option is a string, and handed the page Monaco's stock palette with Arctic Candy Darker loaded and ignored. Both are recorded at the two lines they would bite again.

  ⚠ Measured on Opera for Android; Chrome for Android was never affected, and neither was any desktop browser at any window width. A browser that grants the idle slot promptly hid this completely, which is the whole reason it survived to be found on a phone.

- **A compiled program that runs out of stack says so, instead of vanishing.** Measured before: on Windows, exit code `0xC00000FD` and not one character on either stream; on Linux, a segfault whose only word — "Segmentation fault" — comes from the *shell* and disappears the moment the program is run from anything but an interactive one. The interpreted form has always explained itself. Now both do, and a compiled program ends with exit 1 like any other Cufet refusal.

  ★★ **It is caught rather than predicted, and that was measured rather than reasoned.** Any per-call check has to take the address of a local, and gcc will not reuse the frame of a function whose local's address was taken — so any check silently disables tail-call flattening. One self-recursive function at `-O2`, three ways:

  | | result |
  |---|---|
  | no check at all | flattened into a loop, ran forever on no stack whatsoever |
  | depth counter | segfault — the counter *caused* the crash it was meant to report |
  | how-much-room-is-left check | grew the stack until it tripped — flattening lost |

  Both checks turn a program that runs in constant space into one that dies. Asking the operating system afterwards costs nothing per call, so the generated code is byte-for-byte what it was.

  ⚠ **The two backends now differ in three ways here, all deliberate and all written down in DESIGN.md**: how deep they go, what they say, and whether it can be caught. The interpreter refuses at a fixed depth with an ordinary exception that `In case of exception` catches and `Suppress the exception.` continues past; a compiled program uses the room it actually has and then ends, naming no function and no line — a signal handler may only call a short list of async-signal-safe things and has no idea which Cufet function it was in.

  ⚠ Only a fault near the faulting thread's own stack is reported this way, and the bounds are read per thread because a rabbit runs on its own. Anything else dies exactly as it did before: laying a calm Cufet sentence over a genuine bad pointer would be worse than the silence this replaces.

  ⚠ Two things here were settled by running the suite on both platforms rather than by reasoning, and neither was visible on the machine the work was done on. The handler's own small stack is **malloc'd with a pthread-key destructor, not thread-local** — as `_Thread_local` it added 32 KB to every thread's TLS block and produced seven AddressSanitizer failures under WSL, naming that buffer's size exactly. And on Windows, `TerminateProcess` rather than `ExitProcess`, because ExitProcess runs the C runtime's shutdown on the stack that just ran out and faults partway, so the message came out and the program then reported an access violation.

- **The runtime cache verifies the object it hands out instead of trusting the path.** On 2026-09-02 a suite run under WSL produced 32 failures, every one an `undefined reference to cufet_dec_lit` and friends, and `rm -rf ~/.cache/cufet` cured all of them. That reads as a code-generator regression and is not one, and it cost most of an hour before the cache was suspected at all.

  ★★ **The mechanism was never identified and these guards do not need it.** What the failure *was* is now measured: a symbol-poor object. An object compiled from empty source is a well-formed 936-byte ELF with no defined symbols that the linker accepts without a word, and every runtime call then comes back undefined — that wording exactly. A merely truncated object cannot be it, because `ld` says `file too short` for those. So the entry was a real object built from nothing much, and the whole class is "the object does not define what the program is about to call".

  ★ **That class is checkable directly, and now is, twice.** When an object is built, the cache generates a few lines of C that take the address of every function the runtime defines and asks gcc to link it — an object defining nothing fails there, at the moment it is made. And every time one is reused, its bytes are checked against a SHA-256 recorded when it passed, which covers an object that was good when built and was damaged or replaced afterwards.

  ⚠ It uses gcc and nothing else, deliberately: `nm` would be a second tool a person has to install, and this cache exists to protect the property that gcc is the only one. It costs one gcc invocation per cache **miss** and none on a hit.

  ⚠⚠ **A function inside `#if` is never promised to the linker**, and that rule was learned the hard way within the hour. The stack guard above added a POSIX branch and a Windows branch; the enumerator ignored preprocessor lines, so on Windows the probe asked for a function that build never compiles. Every object failed a check it could not pass, the cache silently stopped working, and the Windows suite went from seven minutes to twenty-nine. A guard that cries wolf is worse than no guard — it disables the thing it was guarding.

  ⚠ A note in `RuntimeCache` blamed the rest of the toolchain — glibc, binutils, system headers — for sitting outside the key. That was checked and does not hold: every conditional in the runtime is `_WIN32`, `__unix__` or `__APPLE__`, none of which a library upgrade can move. The note is corrected rather than left standing as a plausible wrong answer.

- **Seven files carried a byte-order mark they were never meant to have.** The 0.19.0 version bump wrote them through a step that strips a BOM when reading and adds one when writing, so `editors/vscode/package.json`, both playground manifests and the four `.csproj` files each gained three bytes at the front. `JSON.parse` refuses a BOM outright, which took the VS Code extension down with `Unexpected token '﻿', "﻿{ "name"... is not valid JSON`.

  ⚠ Every one of the seven now differs from its 0.18.0 form by the version number and nothing else. The encoding was never a decision — it was a tool's default leaking into the tree.

- **A series of functions can now be passed, held in a field, and returned.** `a series of number function given (the number)` could be DEFINED and walked with `For each`, and nothing else. In every other position it was refused — with `void` a parse error naming the token, and otherwise a mismatch describing a type nobody had written:

  ```
  Change the value to a series of numbers function given (number).
  ```

  ★★ **Two implementations of one clause, which is how they drifted.** The series LITERAL parser knew about function element types and the series ANNOTATION parser did not, so the same words meant different things either side of a `Define`. They now share one `ParseElementType`, and a type that can be built can be declared.

  ★ **No new spelling was needed — both readings already had one, and the NAME is what divides them:**

  ```
  the series of number function make given (the number)   a function RETURNING a series
  the series of number function given (the number) ops    a SERIES of functions
  ```

  A function element type states its own `given`, so its name has nowhere to go but after the whole type; a function-typed parameter puts its name straight after `function`. One token of lookahead separates them, so **nothing that parsed before this changed meaning** — the fix is purely additive. ⚠ The cost is that a function element type must carry its `given` clause wherever a name follows it. In a literal nothing follows, so there it stays optional.

  ★ **Found by writing a program rather than by a test.** An Observer *is* a series of functions, and `examples/language/patterns.cufe` — written to exercise function values — is the first program in the corpus to pass one anywhere. The unit tests covered function values well (15 declarations in `PipelineClosureTests`, 49 in `InterpreterTests`) but the oracle only compares whole programs, and no whole program had ever asked one to cross a boundary. `REFERENCE` documented the type with exactly a `Define` and a `For each` — the only two positions where it worked — so the docs were not wrong either, just never shown crossing.

## [0.19.0] — 2026-09-04
### Added
- **A module can carry a type, so a type can cross a file boundary.** An object body took only `Bind`, `Get` and `Set`, and a loaded file shares nothing but its module — so a type declared in one file could not be used in another by any route.

  ```cufet-fragment
  Define object shapes with () and module:
      Define object point with (the number across, the number up):
          Bind number to sum:
              Return one's across + one's up.
          Done.
      Done.
  Done.
  ```
  ```cufet-fragment
  Pull a shapes.
      Define here as a new point { the across 3, the up 4 }.   ← bare, exactly like `matrix`
  Done.
  ```

  ★ **The surface came from the language.** `matrix` already arrived bare inside `Pull a book on collections.` and was refused outside it, so a carried type reads the same way and needed no new spelling. The machinery under it was already general: `RegisterScopedType` and `TryLookupScopedType` had one entry, and now take any module's.

  ★ **Members are what an object HAS; declarations are what a module CARRIES.** A type is not reached with `'s` and no interface can require one, so only a module may carry one. Lifted to the top level under a name with a space in it — the loader's unwritable-name trick — so both backends see an ordinary object type and neither learns modules can hold types.

- **`book` is a subtype of `module`, and either spelling reaches another file.** A book is a module you consult; a module is one you have one of. Declared `and book`, and the spelling at the pull must match what the thing is.

  ⚠ **Breaking.** A module pulled with `Pull a book on ‹name›.` must now declare `and book`, or be pulled with the plain form. The bundled books already enforced this half — `Pull math.` has been refused since 0.15.0 — but a writer had no way to say which kind theirs was, so the rule could not generalize.

  ★ **The loader stopped being gated on the book form.** One word was carrying two things: what the thing IS, and whether it might live elsewhere. Splitting a module into its own file no longer means calling it a book.

  ⚠ `Pull books on ‹a›, and ‹b›.` applies one spelling to every name, so they must all be books. Mixed kinds nest instead — and the refusal for a module's unmet dependency now spells each pull by what it is, because it used to advise `Pull books on math, and ‹module›.`, which the new rule refuses the moment a reader follows it.

- **The prompt lands on a fresh line after an interrupted command.** The terminal echoes `^C` wherever the cursor was and nothing ends that line, so the next prompt was drawn onto the end of it: `^Ccufetsh$`.

  ★ **It needs no exit status.** bash knows to do this by reading the child’s wait status and seeing it was killed — which Cufet’s launching form cannot report, and giving it a way to would be a language question with no spelling yet. The shell already knows a different way: the interrupt flag is recorded during a child, so the poll it already runs is enough.

- **`tools/shell.cufe` expands patterns.** `*` for any run of characters, `?` for exactly one, in any argument. Written in Cufet, in the shell — no language change: `the contents of the directory` was already there, and `run` learned to take a series of arguments this morning, which is what a pattern needs when nobody knows yet how many names it stands for.

  ★ **A word that matches nothing stands as itself**, which looks like giving up and is what every shell does: a pattern meant for the program rather than for the shell has to survive the trip, and a typo is better reported by whatever was asked for the file.

  ⚠ A leading dot matches only when it was asked for — the one place the pattern language deliberately does not mean what it says. Results are sorted, because the listing promises no order and a command line that shuffles between runs is its own kind of bug.

- **The line editor moved into `tools/terminal.cufe`, and the shell uses it.** Arrows, Home/End, Ctrl-U and a history of what was typed were written for the REPL and lived inside it; they are methods on the `terminal` book now, and `tools/shell.cufe` pulls the same ones. The shell also has a prompt, printed only when `interactive` says a person is actually typing.

  ★ **This is what the book was FOR**, in its own header: "a separate file because the shell needs the same things — a prompt that leaves the cursor where it is, and later raw mode, keys and history. Written once here, pulled there." The shell contains no editing code.

  ⚠ **Raw mode is released around every launch and on the way out.** It is a property of the TERMINAL, not of this process, so a child launched while it is on inherits no echo, no line editing and no Ctrl-C — `cat` would take keys one at a time in silence and could not be interrupted. Handing the terminal to a child means handing it over as found.

- **`chase` — a mutable character buffer, from the `collections` book.** `text` is an immutable value, so building one a piece at a time is quadratic: every join rebuilds the whole string. This is the thing you build IN, crossed to `text` once at the end.

  ```cufet
  Pull a book on collections.
      Define out as a chase.
      Insert "he" into out.
      Insert "llo" into out.
      State the number of out.          ← 5
      State out.                        ← (h, e, l, l, o)
      State out converted to text.      ← hello
  Done.
  ```

  ★★ **RESERVED BY BOOK, which is new here.** A bare `a chase` has no mandatory tail, so nothing in the line itself can tell the type from a variable of that name — and the parser already states the rule that forces: `catalog` and `atlas` had to be reserved outright for exactly this. What tells them apart instead is that the book introducing it was PULLED. Outside that pull `chase` is an ordinary name, so a word is not spent language-wide for one construct.

  ⚠ The cost, stated plainly: inside a `collections` pull, `Define chase as 5.` is gone. That is stricter than `matrix`, which becomes a type only when `with` follows it.

  ★ **The collection surface is complete**: `Insert`, `item n of`, setting a position in place, `Remove` by position, `For each`, `the number of`, comparison by content, and printing. Reading and setting share the SERIES bounds checks, so an out-of-range message is word for word the one a series gives — a second copy for the second collection is how two things that should read alike drift apart.

  ⚠ Setting a position takes exactly one character, refused when it runs since a text’s length is not known before then. `Insert` is the operation that takes however many.

  ★ **A name that is a type elsewhere now says so.** `Define out as a chase.` without the pull used to report `'chase' isn't defined` — literally true and useless, because the writer was never reaching for a variable. It now names the book, read off the book table rather than a list of special cases, so a type a future book introduces gets the same sentence for free.

  ★ **It follows COLLECTION conventions, not text ones** — `Insert`, `the number of`, printing that looks like a collection, comparison by content. No parallel copy of text’s API: the moment it grows one the split stops meaning anything. `converted to text` is an explicit copy, and the buffer lives on independent — not a consuming move, and not a view, since a `text` that changed under you would break the one thing `text` promises.

  ⚠ **Four bytes per character on BOTH backends, spelled `int32_t` rather than `int`.** A C# string is UTF-16 and C text is UTF-8, so if either side had counted its own storage units the two would disagree about what "the second character" means for anything outside ASCII. Both store code points instead.

  ★★ **Three defects the exhaustiveness guard found, and nothing else would have.** Registering the new type surfaced a missing equality arm in the compiler and a `FormatType` falling through to `<unknown>`; chasing the first found that the interpreter’s structural-equality arm matches `List<object>`, which this is not — so a buffer compared by REFERENCE while a series of the same shape compared by content. The oracle separately caught a compiled `State` that computed the line and threw it away, printing blank where the interpreter printed the buffer.

- **`run` takes its arguments as a series, so a program can build a command line it could not know in advance.** `with arguments` still accepts a written-out list; it now also accepts one expression of type `series of text`.

  ```cufet
  Try to:
      Define argv as a series of text with ("--oneline", "-5").
      Define result as run "git" with arguments argv.
      State the output of result.
  Done.
  In case of failure:
      State "git not available".
  Done.
  ```

  ★★ **The list used to be fixed when the program was COMPILED**, which is no constraint at all for a program that knows what it runs, and fatal for one that reads a command line and then obeys it. `tools/shell.cufe` branched on `n is 1 / 2 / 3` and answered a fourth word with "too many arguments"; it is now four lines with no ceiling, and the whitelist of six permitted commands went with it — a program that does not exist is a launch failure and already says so.

  ★ **One token tells the two forms apart**: a `(` after `arguments` opens the written-out list, anything else is the whole list. Never the TYPE — so `with arguments (argv)` is a one-element list holding a series, and is refused by name rather than quietly meaning the other thing. A reader can tell which form is written without knowing what `argv` holds.

  ⚠ Empty is not missing: an empty series launches the program with no arguments.

- **`Run <program>.` in statement position launches it with this terminal.** Written on its own, nothing is captured: the child inherits this program’s stdin and stdout, so its output streams as it happens and a program that draws — `vim`, `less`, `top` — has a real terminal to ask about.

  ```cufet
  Try to:
      Run "vim" with arguments ("notes.txt").
  Done.
  In case of failure:
      State "vim is not installed".
  Done.
  ```

  ★ **The distinction the language already draws.** A statement runs something for its effect, an expression for its value — `Cast f on (x).` beside `Define y as cast f on (x).` is the pair this copies. Nothing was renamed and no existing program changed meaning: the position was a parse error before, so the form added no surface.

  ★★ **The difference is who gets the terminal, not what happens to the text.** The expression form hands the child a pipe, which is why its output arrives all at once when it exits and why an interactive program cannot start. Capturing the result and discarding it would have bought neither.

  ⚠ Still fallible and still must be handled — the program may not exist either way. It hands back nothing, so there is no exit code to read: a program that runs and exits nonzero is an ordinary outcome this form does not report.

  ⚠ Output ordering needed a flush on both backends. A parent’s `printf` sits in a buffer that the child does not share, so anything stated before the launch could appear after the child’s own output. Windows structurally cannot see this — it was caught compiling under WSL gcc.

- **Every example is swept through the playground before it deploys.** The bug that reached a visitor was `Process_PlatformNotSupported` — a .NET resource key, shown by a language whose whole claim is readable messages. It was found by sweeping the corpus by hand, and nothing would have caught the next one. Now 38 examples run through the real wasm build on every CI run, in about half a minute.

  ★ **The assertions are deliberately weak, and that is the design.** Most examples cannot produce their command-line output in a browser and should not be expected to — `foreign.cufe` says it cannot run C here, the subprocess and task examples have no processes. Holding them to the CLI would mean a second set of browser-specific expectations to drift, so the sweep asks only what is true of every example: **no leaked host vocabulary, and no unexpected death.** Exact output is still compared where a `.expected` exists.

  ⚠ One process per example — a program that kills the runtime poisons it for everything after, which is how the first hand-run reported seven "leaks" that were all echoes of one crash.

  ⚠ `sudoku.cufe` is the single known death, listed with its reason, and the suite **fails if it ever stops dying** — a stale skip makes the suite assert something false, and nobody goes looking for skips that have started passing.

  ★ Verified by reintroducing the original bug at its real site. The first attempt disabled two of the four launch sites and nothing failed: `subprocess-pipes.cufe` goes through the PIPE path, which is separate. With all four disabled the sweep named it — `leaked host vocabulary: "Process_PlatformNotSupported"`.

- **A book in another file now loads in the playground, so the module system can demonstrate itself.** `examples/language/ledger.cufe` — a program written across two files, holding a type declared in the other one — failed on the page that exists to show the language off, with *"there is nothing named 'bookkeeping' to pull."* It now runs, and matches its recorded output exactly.

  ★ The cause was one missing property. `SourceDirectory` is what lets the loader reach `‹name›.cufe`; the CLI sets it from the directory of the file it was handed, and the playground set nothing, so the loader never ran. It is now `"."` — a PASTED program has no directory of its own, so the runtime's working directory plays that part and its books sit beside it there, exactly as siblings do in a checkout.

  ⚠ **Books are seeded by basename, assets keep their folders**, and the difference is not an inconsistency: an asset is addressed by the path a program *writes* (`examples/assets/config.txt`, relative to a checkout root), a book by the name a program *pulls*. Which file is a book is derived from how it declares itself, anchored at column 0 — matching `and module` anywhere would also catch `ledger.cufe`, which only mentions the phrase in its opening comment.

  ⚠ This was also a trap waiting for a file UI: without it, letting someone create a `.cufe` file and pull it would have answered "there is nothing named ... to pull", which reads as a language bug rather than a missing playground feature.

- **The playground has a test, and CI runs it before deploying.** It had none — the front end has no DOM to assert on, and asserting on Monaco would mostly assert on Monaco. What is testable without a browser is the runtime surface the page talks to, and the seeding path above is the part that fails SILENTLY: nothing throws, the examples just go back to reporting `not found`.

  `playground/test/examples.test.mjs` drives the real wasm build under node — no stand-in runtime — seeds from the same manifest `worker.js` reads, and for each example asserts it finds its files; where a pinned `examples/expected/*.expected` exists, it asserts the output matches that too, so the playground is held to the output the language already promises rather than a second expectation that could drift.

  ★ **The set of examples is DERIVED, never listed** — an example counts if its source reads a file, so a new one is covered the day it is written. ⚠ And the derivation can be wrong in exactly the way a list can: the first draft matched only the whole-file reads and silently missed `wordfreq.cufe`, which opens a stream. A test now asserts the derivation matched something at all, because an empty set passes every assertion below it.

- **The examples that read a file now run in the playground.** `examples/parsing/config.cufe` and `examples/algorithms/wordfreq.cufe` read files that exist in a checkout and not in a browser, so both met a truthful `not found` and could not demonstrate themselves on the page that exists to demonstrate them. The playground now has those files before a program looks for them — `wordfreq` produces output byte-identical to the CLI's.

  ★★ **Almost nothing had to be built, and that was measured before anything was designed.** There is ALREADY a filesystem in the browser: Emscripten gives the runtime an in-memory one and .NET's File APIs sit on it. A Cufet program can write a file and read it back under wasm today, and listing, appending and existence checks all work. The roadmap called for "an in-memory filesystem for the playground"; what was actually missing was that **it starts empty**.

  ★ Served as ordinary static files rather than embedded in the wasm — so the download every visitor pays for does not move, and changing a text file does not need a `dotnet publish`. The path under `site/` matches the path a program asks for, which makes the manifest a plain list with no mapping table to get wrong.

  ⚠ **Seeded before the runtime reports ready**, which is the whole ordering. The page auto-runs a program the instant it is told the runtime is up; seeding afterwards would leave a window where a program looks for a file still on its way — an example that fails *sometimes*.

  ⚠ Parent directories are created by the HOST placing the file, which is not the language being lenient: Cufet has no directory-creating operation, and `Write` to a path whose directory is missing fails on a real OS exactly as it does here. That agreement is deliberate.

- **A book may live in another file.** `Pull a book on ‹name›.` now resolves a bundled book, then a module defined here, then `‹name›.cufe` beside the file being run:

  ```
  Pull a book on greeting-kit.
      State cast greeting-kit's greet on ("world").
  Done.
  ```

  ★★ **Not a new mechanism.** `Pull` already resolved a bundled book and a module defined in the same file — and a module is an object claiming the `module` interface, while a book is a module the language ships with. This adds a third place to look for the same object. The region, the member access and the scope ending at `Done.` were all decided when modules were.

  ★ **Resolved and compiled TOGETHER**, as one program. That keeps whole-program visibility, which dispatch coverage, the bounded open-union tag set and monomorphization all depend on — so versions of a name across files needed no design change. Separate compilation is a different feature, buys only build speed, and is deferred.

  ⚠ **A loaded file is lexed at an offset**, because tokens and exceptions carry a line and no file. The line then appears twice in an error — the reporter’s header and the prose — and 163 places in the front end write one into a message, so the resolution is applied to the composed message rather than at each of them. A single-file program allocates no block, so nothing it prints can change.

  ⚠ A ring of books is refused and the message names the ring. A book pulled by two others loads once. A missing file falls through to the refusal `Pull` already had.

- **A loaded file’s top level belongs to that file.** What it declares beside its module — a helper function, a constant, a type — is reachable inside that file and nowhere else.

  ★★ **No `private` keyword; the file is what hides.** A module’s members are reached through its name because a module is an object, and everything else is the author’s working material. This is the case that already bit once: an overflow-guarded multiply wanted in two places inside `math` was inlined twice, magic constant and all, rather than become a permanent public member.

  ★ Two books may each have a `helper`. Before this both hoisted to program scope and the duplicate-name refusal fired on two declarations in two files a reader never saw together.

  ⚠ Done by renaming to something unwritable — the trick monomorphization and dispatch versions both use — so the checker learns no new scope. The file’s own references are renamed with it, and the rewrite rides on the reflection walk rather than a hand-written list of node kinds.

### Changed
- **The playground front end is TypeScript, checked strictly.** Not because the JavaScript was buggy — measurably it was not. The playground's bug history is almost entirely C#-side, and its one substantial JS bug (semantic tokens never reaching the screen) had three causes — a Monaco contribution never imported, a setting whose default made `semanticHighlighting: true` inert, and a provider result cached before the runtime could answer. **Types catch none of those.** This is for the code that comes next: a documentation site and an in-browser filesystem are an application with state, and 466 lines is the cheapest this move will ever be.

  ★ **The one thing it does catch today is worth the whole exercise.** The page and the worker talk over `postMessage`, which is untyped in both directions, and the worker picked its entry point with a ternary chain whose fallthrough is `Run` — so a misspelled request kind did not fail, it **ran the visitor's program**. `web/protocol.ts` is now the wire format, imported by both ends, and `askRuntime('token', …)` is a build error.

  ⚠ **esbuild strips types; it does not check them.** It was already a dependency and compiles TypeScript natively, which made the migration cheap — but on its own it would have made the types decorative. `build.mjs` runs `tsc --noEmit` first and refuses to build the bundle on an error.

  ⚠ **`worker.js` stays JavaScript on purpose.** The csproj names it in `WasmMainJSPath`, so `dotnet publish` copies it by that name before the node build runs at all; converting it would make the .NET publish depend on `build.mjs`. It carries `// @ts-check` and JSDoc instead, and is checked against the same `protocol.ts`.

  ★ Verified by stripping types from the new file and diffing against the old one: the only differences are the intended ones — a helper that names a missing element id instead of failing later on null, two `noUncheckedIndexedAccess` guards, `worker` null-checks that state an invariant the types could not see, and the boot notice separated from the reply lookup it used to fall through by accident. The bundle grew 124 bytes on 2.74 MB.

### Fixed
- **A program that killed the runtime showed `[object Object]`, and bricked the page.** Reported from the deployed playground on `examples/algorithms/sudoku.cufe`. One symptom, two faults:

  ★ **Emscripten throws an `ExitStatus` object, not an `Error`** — so `String(e)` is literally `"[object Object]"`, while the text sits on `.message`. The worker was doing `String(e)`.

  ⚠⚠ **And the runtime was then gone.** Measured: after such an exit, every later run throws too — while the page kept `booted` true and went on asking a corpse. One deep program made the playground useless until a reload, and nothing said so. The page now replaces the worker, the same recovery Stop already performed, so the next run works.

  The message states the fact and does not diagnose, for the same reason the depth message does: an exit says the runtime is gone, never why. Deep recursion is named as *one known* cause — this page allows far less stack than the command line — without claiming it is the cause this time.

  ★ Both facts the fix rests on are pinned by a test in its own process (killing the runtime poisons everything after it), and a second test guards our own use of them — without it, reverting to `String(e)` brings the bug back with every test still passing.

- **Editing an example while the suite ran was reported as a behavior change.** A full run takes several minutes, most of it gcc, and the files under test are ordinary source files sitting open in an editor. One typed character during a run produced a failure that said *"Both backends agree, so this is not a divergence — the program's behavior changed"* — true, useless, and worth about twenty minutes.

  The oracle now hashes the corpus when the run starts, and any assertion about to fail asks first whether the corpus moved. If it did, it says so and names the files instead of blaming the program or a backend.

  ★ **Assets are included, and that is the case that matters most.** Both backends run with the working directory at the repo root, so a program reading `examples/assets/sample.txt` reads the real file — and an edit landing *between* the compiled run and the interpreted one produces a divergence no backend caused. That failure accuses the compiler.

  ⚠ Hashing happens only on the failure path. Checking every row would hash the corpus once per example for a condition that is almost never true, and a guard that slows the suite it protects gets deleted. `examples/expected/` is excluded — `CUFET_EXAMPLE_EXPECTED=1` rewrites those during a run on purpose.
- **83 tests reported green without ever running.** Every Linux-only compiler test opened with `if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return;` — which xUnit records as a **pass**. A Windows run said 861 green with 83 of them never executed, and the total gave no hint. One test sat in that set and had never run once until CI caught it.

  They now carry `[LinuxFact]`, which sets `Skip` from the constructor so xUnit reports them honestly. The same trap existed in the other direction — one Windows-only test silently passing on Linux — and it has `[WindowsFact]`.

  ```
  Windows   779 passed, 83 skipped, 862 total
  Linux     861 passed,  1 skipped, 862 total
  ```

  ★ **No new dependency and no conditional compilation.** `Skip` is read at discovery, so the body never runs and the reason travels with the result. Measured first: xUnit 2.4.2 does NOT honor the dynamic-skip token on a plain `[Fact]`, so that route would have needed a custom runner — setting the property on a `FactAttribute` subclass needs nothing.

  ⚠ **Skipping is not covering**, and the guidance that should have caught this was scoped too narrowly: CONTRIBUTING said to run WSL before claiming a *concurrency or memory-safety* change green, while the gates also cover **subprocess** and **signals** — and the test that slipped through to CI was a subprocess one. Corrected, with the command to run.

  ★ A structural test (`NoTest_GatesItselfWithASilentEarlyReturn`) now fails the day someone writes the old shape again. It strips comments before matching — its first run flagged the documentation that quotes the bad pattern, which is a fair thing for it to have found.
- **Deep recursion in the playground killed the page and showed nothing at all.** Not an error, not the output printed before it — the Mono runtime was gone and the visitor was left with a dead editor and whatever they had typed. A .NET `StackOverflowException` cannot be caught, so the playground's own `catch` never ran.

  The interpreter has always had a call-depth limit, defaulting to 1000, and nobody set it. The CLI never needs to: it runs on a 16 MB thread. A browser gives whatever stack wasm has, and the real stack died long before 1000 — so the limit that exists to make this readable was never reached. The playground now asks for a depth it can survive.

  ★ **MEASURED, not chosen.** A minimal recursive function returns at depth 275 and kills the runtime at 300; a body nesting a few calls inside arithmetic dies between 140 and 150. The ceiling is not one number — it is how many C# frames one Cufet call costs, which varies with the program. Depths 300, 900 and 5000 now print a message instead of killing the page.

  ⚠⚠ **It catches runaway recursion and nothing more, and that is worth stating because the obvious reading is wrong.** `examples/algorithms/sudoku.cufe` still kills the page, and a lower number would not save it: sudoku never reaches that call depth. Its stack goes on nested statement frames *between* calls — loops and conditionals inside the body — which a call count does not see. Covering that means measuring the stack itself rather than proxying it.

  ⚠ **Raising the wasm stack does not work, and was measured rather than assumed.** `-s STACK_SIZE=` was confirmed to reach the emcc link (in `emcc-link.rsp`, via the SDK's own `$(EmccStackSize)`), and **1 MB and 16 MB produce the same ceiling** — so the emscripten stack is not the binding limit and this cannot be fixed from the csproj.

- **A depth limit accused a correct program of infinite recursion.** Five sites said "caused infinite recursion" or "called itself too many times — is it missing a base case?", each with its own wording and no shared constant. They now state the fact and stop:

  ```
  'solve' went deeper than 200 calls (line 14).
  ```

  ★★ **The diagnosis was a guess about cause, and it is the wrong guess whenever the real cause is a smaller host.** A limit is reached both by a program with no base case and by a correct one in a browser, and the message cannot tell them apart — so it must not claim to. The depth is in the text because it is the one thing the reader cannot otherwise find out, and it differs by host.

  ★ The name stays, because it says *which* call. The five wordings are now one builder, so the next site cannot invent a sixth.
- **Running a program in the playground showed `Process_PlatformNotSupported`.** A .NET resource key, reaching a reader of a language whose whole claim is that its messages are readable. A browser has no processes, so `Process.Start` throws `PlatformNotSupportedException`, which none of the four launch sites caught — and the playground only catches Cufet’s own exception types, so it went straight through to JavaScript.

  It now says what is missing and where it would work:

  ```
  This program runs 'echo', which cannot run here (line 2).

  Starting a program needs an operating system with processes. Run this from a terminal, or
  build it with 'cufet build', to reach one.
  ```

  ★★ **A RuntimeException, not a Cufet failure**, and the difference is the whole point. A failure says *this launch did not work* and is something a program handles and carries on from; this says *no launch can work here*, which nothing can handle — handing it back as a failure would invite a shell to loop forever printing one. The same shape as `CannotRunForeignSource`, which already answers "this environment cannot do that" for a missing C toolchain.

  ⚠⚠ **The pipe form needed a second fix, and it was not the catch.** On a platform with no processes it is `new ProcessStartInfo` that throws, not `Process.Start` — and the pipe path built its `ProcessStartInfo` ABOVE the try, where no catch could see it. The standalone form only worked because it happened to build its own inside. So the first fix left pipes leaking, and a guard anchored on `Process.Start` passed the whole time.

  ★ **The guard now measures structure, not proximity.** Inside the try, the `ProcessStartInfo` is indented one level deeper than the `catch`; outside, they are level. A window that merely looked for a nearby catch passed on the broken code twice.

  ★ Measured against the real wasm build, not inferred: all 38 examples were run through the playground’s own `Runtime.Run`, each in a fresh process, and nothing else escapes as a .NET exception.

- **Ctrl-C during a launched program tore down a shell that was handling it.** The `run` family unwound on the interrupt flag unconditionally, skipping the rule the statement checkpoint states: *handle interrupts and you are in charge of them; ignore them and Ctrl-C behaves the way it does everywhere else.* So a program that polls `an interrupt is requested` was torn down the moment it launched anything, and the documented `If an interrupt is requested:` pattern could never survive a launch.

  ⚠ It showed up as `tools/shell.cufe` EXITING when Ctrl-C stopped a child — the terminal signals every process attached to it, so the interrupt arrives at the shell too. A shell that takes that as its own quits every time you stop a `ping`.

  ★ **Nothing was decided here that the language had not already decided.** A program that never mentions interrupts is stopped by one, launch or no launch — unchanged, and right for a script. Five sites in `Interpreter.Failures.cs` and `Interpreter.Pipes.cs` now ask the same question the checkpoint asks. The child is no longer killed on the parent’s behalf either: the terminal already signaled it, and what it does about that is its own answer.

  ⚠ **And the second press killed it anyway.** The escape that lets the OS have a process on a second Ctrl-C rested on an assumption written in its own comment — *a program that handles interrupts acknowledges, so it never reaches this path*. A launch is exactly when it cannot: the shell has nothing to acknowledge until the child it is WAITING FOR has gone, so every press after the first was counted as a second one. While a launched child holds the terminal, an interrupt is now neither recorded nor counted by the parent.

  ⚠ **The first version of that shield diverged the backends, and the suite could not have said so.** Not recording the interrupt at all was wider than its own reason: the compiled runtime has no second-press escape, so its handler went on setting the flag while the interpreter had stopped. The same program interrupted at the same moment then answered `an interrupt is requested` differently on the two backends. Only the ESCAPE ever needed narrowing — the flag is recorded either way now.

  ★★ **Measuring it needed a real terminal, and the first attempt to measure it was wrong.** A signal sent to the interpreter from a background process group never arrives — .NET surfaces `Console.CancelKeyPress` only with a controlling terminal — so a harness without a pty compares a delivered signal against an undelivered one and reports a difference that is entirely its own. Under `script -qec` both backends print the same five lines; with the wide shield restored, the interpreter alone prints `flag: clear`. **No test in the suite can press a key, so this whole class of behavior is outside what the oracle can check.**

  ⚠ That narrows a guarantee, deliberately: "a second Ctrl-C always terminates" does not hold while a child has the terminal. It is what bash does — bash does not die from Ctrl-C either — but a child that ignores the signal and never exits is one the parent waits with.

  ⚠ **Compiled, the wait was worse.** The SIGINT handler is installed without `SA_RESTART`, so an interrupt makes `waitpid` return `EINTR` — and the return value was ignored, reporting the launch as finished while the child was very possibly still running. `cufet_wait_for` retries.

- **A flaky interpreter test, diagnosed rather than retried.** `BookLoadingTests` reported a loaded book’s error as `line 100003` — the raw virtual line — instead of `line 3`, on some runs of the full suite and never in isolation.

  ★★ **Not a product bug, and not parallelism in general.** `SourceMap.Current` is a mutable static, which is right for the CLI: one program is checked per process. Tests are not one program per process, and xUnit runs test CLASSES in parallel — so a second class assigning it while the first composed a message left that message unresolved. Both classes now share one xUnit collection.

  ★ **It was not a race until there were two writers.** `BookLoadingTests` had the static to itself until `ModuleCarriedTypeTests` landed the day before, which dates the flake exactly. Measured: 3 of 6 runs red with the classes free to overlap, 5 of 5 green once serialized.

- **A file that declares things and does nothing built a do-nothing binary.** `cufet build` on a book produced an executable that started and finished, and running one printed nothing and exited 0 — the same silence a program that worked would give. Both verbs now refuse it and say why, exiting 2 with the other usage mistakes.

  ★★ **Cufet has no `main`: the top-level statements ARE the program.** So "every item at the top level is a declaration" is not a heuristic about intent — it is the literal statement that there is nothing to execute.

  ★ **`check` deliberately still accepts it**, and that is what makes the rule right rather than merely strict. Checking a library is exactly what a library author wants, and a book is compiled as part of whatever pulls it. The mistake is only ever in asking THIS file to be a program, never in the file — put the rule in the checker instead and `cufet check` would stop working on every book in the repo.

- **`cufet emit-c <file.cufe>` crashed instead of emitting.** The output name is optional, and the check for extra arguments sliced past a third argument that a two-argument command does not have — so the documented spelling threw an `ArgumentOutOfRangeException` before reaching the compiler. `cufet emit-c <file.cufe> <out.c>` was unaffected, which is why it survived.

- **An interface escaped a loaded file’s privacy.** A file’s top level belongs to that file — its helper functions, constants and types are renamed out of reach when it is loaded. Interfaces were not: the privacy pass had a case for every other declaration kind and none for them, so one written beside a module was visible to whoever loaded the file.

  ⚠ **Breaking**, for a program that had come to rely on it — declare the interface in the file that uses it.

  ★ Three places, not one, and the first two each looked like a fix. Adding it to the hide list changed nothing (a second switch does the renaming); renaming the declaration closed the escape and left the file unable to use its OWN interface, because conformance is a list of STRINGS that neither the type substitution nor the reflective walk reaches. Interfaces in type position needed a third.

- **A private type printed its internal name.** A type declared beside a module in a loaded file showed as `tally in privkit(count: 5)` — the file-privacy rename leaking into output, since 0.18.0.

  ⚠ **Both backends leaked identically, so the oracle was structurally blind to it.** Agreement was never the thing that was wrong. Fixed in one shared `DisplayName` both backends call, trimmed at the last `" in "` so a carried generic keeps its real name.
- **`cufet check` said "No problems found" for a program that died on an undefined name.**

  ```
  State cast totally-undefined-name on (5).

  $ cufet check gap.cufe
  No problems found.                                          ← exit 0
  $ cufet gap.cufe
  'totally-undefined-name' is not a method on this value.     ← dies
  ```

  ⚠ A free cast of a name bound nowhere handed back a null type and a note saying run time would catch it. The hole was wide — ANY name, so long as the first argument was not an object. A checker reporting nothing about a program that cannot run is the one thing this language is for.

  ★ **The reason recorded for leaving it was wrong.** A test comment said a zero-argument call to an undefined name was "not statically provable". Nothing about such a name resolves later: axioms, generic fillings, method dispatch and ordinary bindings are each settled before the checker reaches that point. It held only because the checker declined to look.

  ★★ **Closing it found two wrong samples in REFERENCE**, both of which had type-checked only because of the hole — a "Calling:" block tagged as a runnable program while calling functions declared in a different block, and a lambda example calling an `apply` that was never declared anywhere. The doc fence gate caught both the moment the checker started looking.

## [0.18.0] — 2026-08-30

**One name can have several answers, and the language never guesses which you meant.** Several functions may share a name when the type of an argument tells them apart, when a `when` condition does, or when both do across more than one argument — and the whole of it is built out of `Judge` and `If`, so neither backend learns that dispatch exists. Two versions that could both apply are refused rather than ranked, which is the answer Cufet already gives every ambiguity: there is no priority rule to learn, because the question of which one wins is never asked. Around it, rules the language had already stated reach the last places they did not — `the` marks a named argument the way it marks a field, an overload names an ORDERED pair of operand types, a map key is a scalar or a record of them, and a type that carries nothing says so once. Two of the defects closed here were divergences between the backends, and one was a name silently overwriting another with nothing said.

### Added
- **Several functions may share a name when one argument's type tells them apart:**

  ```
  Bind number to eval, given (the num-node node): Return node's value. Done.
  Bind number to eval, given (the add-node node): Return node's left + node's right. Done.
  Bind number to eval, given (the neg-node node): Return 0 - node's operand. Done.

  For each n in nodes, repeat:        // nodes: a catalog of (num-node or add-node or neg-node)
      State cast eval on (n).
  Done.
  ```

  ★★ **The union case is the feature**, as opposed to overloading. Every element above is statically the union — nothing at the call site says which node it holds — so the version is chosen from the tag the value carries. That is the shape a lexer, parser or type checker is made of, and writing one was the reason this was on the roadmap.

  ★★ **Expanded in the front end, before the hoist.** Each version becomes an ordinary function under an unwritable name (`eval given num-node` — spaces, the same trick monomorphization uses), and the name the writer called becomes an ordinary function whose body is a `Judge` over the union of the versions' types. Neither backend learns that dispatch exists.

  ★ **The dispatcher is a `Judge` because `Judge` already does this job** — it reads the tag, it narrows the subject per arm, and it proves the arms cover every case. The arms are generated from the versions, so coverage cannot fall out of step with them, and a call passing a wider union than the versions cover is refused by ordinary assignability, naming the case that has no version.

  ⚠ Every version must agree on arity and on what it gives back. The return type is not an implementation convenience: a caller has to know what it gets back without knowing which version ran, and the alternative is handing every caller a union to judge.

  ★★ **More than one argument may dispatch.** Each becomes a `Judge`, nested, with the innermost arm running that combination's versions — so a type checker can dispatch on (node, expected type) with neither known at the call.

  ⚠ **Coverage stops being free at two.** With one dispatched argument the versions ARE the cases and the dispatcher's parameter is their union, so nothing callable is unclaimed. With two, the parameters admit every PAIR and only the pairs someone wrote have a version — so every combination must have one, and a missing pair is named at the declaration rather than surfacing as a `Judge` that fails to cover its union.

  ⚠ Each nested level binds its narrowed subject to a local before descending: `Judge` narrows `it` and nothing else, so the inner one rebinds it and the outer argument's narrowed type would otherwise be gone by the time the leaf runs.

  ⚠ Refused: two versions claiming one combination.

- **A version may carry a `when` condition**, and the versions of one signature are told apart by theirs:

  ```
  Bind number to fold, given (the add-node node) when node's left is 0 and node's right is not 0:
      Return node's right.
  Done.

  Bind number to fold, given (the add-node node) when node's right is 0:
      Return node's left.
  Done.

  Bind number to fold, given (the add-node node):
      Return node's left + node's right.
  Done.
  ```

  ★★ **Overlap is REFUSED, never resolved.** `left is 0` on its own would overlap `right is 0` — both hold on `0 + 0` — so the first excludes it by hand. There is no priority rule, no declaration-order tiebreak and no specificity system: CLOS resolves this with `prefer-method` and Julia with a subtype lattice, and Cufet refuses, which is the answer it already gives every other ambiguity. The question "which of these two wins" is never asked.

  ★★ **Which turns an undecidable problem into a bounded one.** Whether two arbitrary boolean expressions can both hold is undecidable; for the fragment allowed here it is a comparison of atoms — equality against a literal, a type test, either negated, combined with `and`, `or` and `xor`. Ordering and arithmetic are out: they need interval reasoning rather than comparison.

  ⚠ **The atom set is closed under negation, and that is load-bearing.** Refusing overlap means a writer excludes the narrower case by hand, and excluding a conjunction needs a disjunction — so without `or` the design would refuse overlap and then withhold the only way to write around it. `xor` carries no expressive power and is in for consistency: `and`, `xor` and `or` are one family on one precedence line.

  ⚠ **A fallback is required rather than inferred**, even when the conditions look complementary. Proving a set of them covers every case is tautology checking, which the fragment does not promise. Both boundaries can be widened later without changing what any program means today.

  ⚠ The check is sound and deliberately incomplete — it refuses some genuinely disjoint pairs, such as `is not a red` beside `is not a green` over a `(red or green)`. A refused program is a message; an accepted ambiguous one is a silent wrong answer.

- **Named arguments at a call site** — `cast area on (the width 3, the height 4)`, in any order:

  ```
  Bind number to take-half, given (the number whole, the number divisor):
      Return whole / divisor.
  Done.

  State cast take-half on (the divisor 2, the whole 16).
  State cast take-half on (16, the divisor 2).
  ```
  ```
  8
  8
  ```

  ★ **No new surface.** REFERENCE already stated the rule generally — *"wherever a field could be positional instead, `the` is what says a name follows"* — and object and record literals already implemented it. An argument list was the third place a value could be positional or named, and the one place the marker did nothing.

  ★ **The ambiguity was already solved.** `IsNamedFieldStart`, which literals use, tells `the width 3` from `the width of box`, including the case where `-` decides it: `(the offset -1)` passes negative one and `(the offset - 1)` is a subtraction, on the spacing rule GRAMMAR already states.

  ⚠ **One rule an argument list needs and a literal does not:** a named argument must have a value after the name. `(the width)` in a literal has no other reading, but `cast twice on (the width)` is an ordinary call passing a variable and always was — so a `,` or `)` after the name means the whole thing was an expression.

  ★★ **The names come from the DECLARATION, not the type.** `FunctionType` carries them as a non-equality field, so `given (the number width)` and `given (the number w)` are still the same type. A call reaching its function through a value — a parameter, a field, another call's result — carries the parameter types but not their names, and is refused with that said plainly rather than matched against whichever declaration happened to be nearby.

  ⚠ **Neither backend learns them.** The checker reorders into the callee's parameter order and empties the named list, so the compiler emits the positional call it always has. That ordering is also required: it happens before the generic machinery, which reads arguments by position to decide which body a call reaches.

  Works on free functions, constructors, and methods in both call forms — `cast crate's scaled on (the bias 1, the factor 10)` and `cast scaled on (crate, the bias 1, the factor 10)` — and on `Cast` as a statement.

- **A matrix scales by a number** — `m * 2` and `2 * m` — and needs no failure handling:

  ```
  Pull a book on collections.
      Define m as a matrix with ((1, 2), (3, 4)).
      State m * 2.
  Done.
  ```
  ```
  matrix((2, 4), (6, 8))
  ```

  ★★ **Scaling is the one matrix operation that cannot fail**, because there are no dimensions to disagree — so it gives a plain `matrix` rather than `matrix or failure`. `+`, `-` and the matrix product stay fallible, and that asymmetry is deliberate: making scaling fallible for consistency with its neighbors would force a `Try` around an operation with no failure in it, which teaches a reader the opposite of the truth. Nothing about `*` promises a failure; the dimensions do.

  ★ Both orders, because `2M` and `M2` are the same thing wherever matrices are written. ⚠ That is not the operator-overload rule, which names an ORDERED pair — a writer's `-` and `/` are not commutative and the language cannot know which of theirs is. This is built-in multiplication by a scalar, commutative by definition.

  ⚠ It does NOT go through operator overloading, which the roadmap had assumed for a long time. `matrix` is a BUILT-IN the `collections` book puts in scope, not an object type, and overloads only register on object types — so mixed-type dispatch never reached it. Matrix arithmetic is a built-in rule with native evaluation beside it, and this is one more arm.

  ⚠ Only `*`. `m + 2` has no meaning — adding a scalar to every element is a different operation with a different name in every language that has both.

- **A type that carries nothing says so once.** `with ()` may be dropped from a definition with no fields, and `{ }` from a literal with nothing in it:

  ```
  Define object red.
  Define light as a new red.
  ```

  Both were parse errors — *"expected With, got Dot"* and *"expected LBrace, got Dot"*. The long forms still mean what they meant; this is a shorthand, not a replacement. ★ It is the same rule maps already follow, where `a map from text to number.` is an empty typed map.

  ★★ **What it is for: a closed union of empty objects is an enumeration**, and a stronger one than a separate `enum` construct would be, because `Judge` over a closed union PROVES every case is handled — `Otherwise` becomes optional and a missing case is a static error naming the case:

  ```
  Define object red.
  Define object green.
  Define object blue.

  Bind text to name-of, given (the (red or green or blue) light):
      Judge light, where it is:
          A red, return "red".
          A green, return "green".
          A blue, return "blue".
      Done.
  Done.
  ```

  DESIGN records enums as declined for exactly that reason — a second closed-set mechanism would fork `Judge` and give the language two stories about exhaustiveness instead of one. The `with ()` on every empty case was the friction that would have made someone ask for them anyway, and it turned out to be a parser tweak rather than a feature.


- **`unto` works on a definition that leaves a blank, both ways.** Naming the template attaches the member to every filling; naming one filling attaches it to that filling alone:

  ```
  Define object stack of element with (the series of element items).

  Bind number to counted unto stack:              ← every filling gets this
      Return the number of one's items.
  Done.

  Bind number to total unto stack of number:      ← only a stack of number
      Define the sum as 0.
      For each item in one's items, repeat:
          The sum becomes the sum + item.
      Done.
      Return the sum.
  Done.
  ```

  ★ The template form is not a new capability — a body written against a blank is exactly what a method INSIDE the template already is, and `unto` has always meant "this member, written elsewhere". Refusing it was the one place the language broke that equivalence, and it broke it by crashing (see *Fixed*).

  ★ The filling form is the one that adds something: `total` can add its items up, which no body written for every filling could do, because only there is `element` known to be a number. `cast total on <a stack of text>` is refused — that type does not have it. A filling cannot redeclare a member the template already gives it; that is reported when the filling is made, which is the first moment both member sets exist.

  ⚠ **Neither backend changed.** A template's `unto` member is merged into the template and substituted per filling; a filling's is merged into that filling when it is made. By the time either backend sees the program both are ordinary methods on ordinary objects — the same move monomorphization already makes.

### Changed
- **An operator overload names an ORDERED PAIR of operand types.** Both operands had to be the same object type, so `u * 2` — scaling the very `vec2` REFERENCE uses in its own overload example — was refused. That is the next thing anyone tries after the documented `u * w` dot product.

  ```
  Bind overloading *, given (the lhs is a vec2, the rhs is a number):   ← u * 3
  Bind overloading *, given (the lhs is a number, the rhs is a vec2):   ← 3 * u
  ```

  ★★ **Ordered, deliberately.** Declaring one does not declare the other. Making a single declaration cover both orders would have to special-case `+` and `*`, because `2 - u` is not `u - 2` and `2 / u` is not `u / 2` — a second rule to remember in exchange for saving a line. Ordered pairs also keep the property REFERENCE already claimed: never more than one candidate, and never any ambiguity about which applies.

  ⚠ **The one restriction: a pair that already means something cannot be overloaded** — exactly `number op number` and `bits op bits`, which are built-in arithmetic. The overload lookup runs before the numeric path, so declaring one would capture `1 * 2` and multiplication would stop meaning multiplication.

  ★ No wider than that. `text * number` and `text + text` are errors today, so a program that wants them may have them; `"ab" * 3` giving `ababab` is a program's business. Whether `+` on text is good style when `joined to` exists is the writer's call, not the checker's.

  "One overload per type and operator" is now "one per ordered pair and operator", so a type may take part in several: `vec2 * number`, `number * vec2` and `vec2 * vec2` coexist.

  ⚠ The parser already read both operand type names and merely ASSERTED they matched — that assertion was the feature's entire absence.

- **Every code block in the docs now says what it is, and the suite holds it to that.** All 388 fences were untagged, so nothing could tell a runnable program from expected output from an illustration from a deliberate counter-example — and 155 of them failed `check` with no way to judge which failures were correct.

  | Fence | Promise |
  |---|---|
  | ` ```cufet ` | a program: it must check clean, and if an ` ```output ` block follows, it must PRINT that |
  | ` ```cufet-fragment ` | an illustration: it must PARSE, or fail only by running out of input, needing surroundings it does not show, or being an expression rather than a statement |
  | ` ```cufet-refused ` | a counter-example: it must STAY refused |
  | ` ```output ` | what the block immediately above it prints |

  ★★ **The output assertion is what catches a doc that is merely WRONG**, as opposed to one that stopped compiling — the failure mode nothing could see before. It found a channels sample documented as printing `30` that printed `20`: a stray `Define got as the delivery from results.` swallowed the first value before the loop ever saw it.

  ★ **The counter-example assertion is the other thing nothing could check**: a block that demonstrates a refusal and quietly starts working looks exactly like one that still fails.

  ⚠ This REPLACED a hash baseline of blocks that happened to pass on some past day, now deleted. It had two holes: editing a block changed its hash, so it silently left coverage until someone regenerated the file; and it could not judge a failure at all.

  `tools/doc-tag.py` proposes tags for untagged fences. ⚠ It claims `cufet-refused` only where a person wrote it in the annotation, because the mistakes are not symmetric — a wrong `refused` is silent forever, a wrong `fragment` fails on the next run with its reason attached.

- **`In case of exception:` takes no binding, and names one when you want it to.** The parentheses were mandatory and could hold exactly one word, so a required phrase said the same thing at every occurrence:

  ```
  In case of exception:                     ← bound as 'the exception'
  In case of exception (the trouble):       ← bound as 'the trouble'
  In case of exception (the exception):     ← the same as the bare form, said out loud
  ```

  ★ The two arms of one `Try` had disagreed, and the one that DEMANDED more said less — `In case of failure:` has always taken no binding. ★ The pair this restores already exists for loops: `For each item in items` names the iterand, bare `it` is the implicit one. Naming is what nested handlers want, so an inner one does not shadow a name the outer one is still using.

  ⚠ `exception` lexes as a keyword rather than an identifier, and every existing program writes `(the exception)`, so the slot takes an identifier or that one word. Non-breaking.


- **A map key is now "a scalar, or a record of keys".** It was "text, number, or fact", which was too blunt in one direction and explained itself with something FALSE in the other — it told the reader that a record is a reference type whose identity changes when copied. A record is neither: the checker's own `IsReferenceType` is series/map/object/matrix/channel/address, records are absent from it, they deep-copy on binding, and they compare structurally. The refusal was right about records by accident and wrong about the reason, which is why no workaround for it ever felt principled.

  ```
  Define grid as a map from record like (number, number) to text.
  In grid, the entry for a record with (2, 3) becomes "treasure".
  State the entry for a record with (2, 3) in grid.          ← "treasure"
  ```

  A `(row, column)` pair is the commonest compound key there is and it was refused. Bit patterns are keys too, and compare on value alone: `0xA` finds what `0b1010` stored.

  ★ **The reason a series is refused, stated correctly:** not that its identity changes, but that it is MUTABLE — alter the key after storing under it and the entry can never be found again. A record is safe for the mirrored reason: it is deep-copied when bound, so the map holds a key nobody else can reach in and alter. A record HOLDING a series is still refused, and the message names the offending field rather than blaming the record.

  ⚠ **The hash is the load-bearing part, and the two backends do not agree by construction.** The interpreter's map is a Dictionary — it hashes, then compares — while the compiler's is a linear scan calling its own `_eq`. Equality here is `ValuesEqual`, the same function `is` uses, so a key the language calls equal is a key the map finds; the hash has to be kept in step with it or the map finds NOTHING and reports no error. Two cases carry the risk and both are locked by tests: a bit pattern hashes on value alone (ignoring base and width, as its equality does), and a record's named fields hash commutatively (because they compare regardless of written order).

  ★ **A record shape can be written where a type goes**, as `record like (…)` — so a map keyed by one can be declared empty, and a parameter or field can be annotated with one. `like` rather than `with`, and the two are not rivals: `with` accompanies a NAME being declared, with the name between the word and the shape (`given (the record spot with (…))`), while `like` is what a shape uses standing alone — which is how `series of records like (…)` has always been written.

  ★ **The wrappers are keys too** when what they hold is: `a map from voidable number to text`, and `a map from (number or text) to text` for a table that files `7` and `"seven"` alike. An OPEN union is refused — it can hold anything ever widened into it, so it is refused for exactly the reason its cases would be, without being able to name which one. `T or failure` stays refused on a judgment rather than on mechanics: a failure is what an operation hands back when it cannot answer, not a value anyone looks something up by.

### Fixed
- **A nested `Judge` whose inner arm used `it` did not compile.** `Judge` binds its subject to `it`, so nesting two rebinds the name — but the compiler's narrowing table is keyed by name and COMPOSES accesses, which is right for one binding narrowed twice and wrong for a rebinding. The outer arm's `.val.c0` was prefixed onto the inner arm's, emitting `(cv_it).val.c0.val.c0` and reaching for a member of a type that has none; gcc refused the program.

  ★★ **Only ever visible as a divergence.** The interpreter shadows `it` properly and ran these correctly, so no interpreter test could have gone red. The generator's own note says C's scoping carries the shadowing for a nested `Judge` — true of the emitted local, and these side tables were the part of it C could not carry.

  ⚠ The inner arm has to USE `it` to hit it. Reading a local bound from the outer arm compiles fine, which is why existing nested-`Judge` coverage never met it.

- **Two functions could share a name, and the later one silently won.** The hoist wrote the scope entry with no occupancy check, so a file declaring `eval` twice type-checked clean — `check` reported *"No problems found"* — and every call reached the second declaration:

  ```
  Bind number to eval, given (the number n): Return n. Done.
  Bind number to eval, given (the number n): Return n * 2. Done.
  State cast eval on (5).          → 10
  ```

  ⚠ It was the one place in the language where two readings collapsed into one without a word. Everywhere else is a refusal — two overloads on an ordered pair, a name that is both a method and a free function, a `Judge` that misses a case of a closed union.

  ★ That silent behavior had a worse symptom on differing parameter types, which is the shape dispatch now gives a meaning to: with `eval` declared for two node types, passing the first one was refused with *"argument 1 of 'eval' must be a add-node"* — an error about the declaration the writer was not calling.

  ★★ It also surfaced a collision nobody could see. Two `Pull` blocks each declaring a `helper` are hoisted into the same top-level scope, so a call inside the FIRST block reached the SECOND block's body. The blocks look independent and were not.

  ⚠ Methods are untouched — two types may each have a `speak`, since a method is reached through its owner. So is a function declared inside a body, which is not hoisted and shadows the way a local binding does.

- **The compiler emitted one C symbol per operand type, not per PAIR.** With mixed-type overloads that is a duplicate definition the moment two of them share a left type and operator — `vec2 * number` and `vec2 * vec2` both became `cop_vec2_mul`, and gcc refused the program with *"conflicting types"*. The symbol carries both operand names now.

- **Eleven documented samples were wrong, and the fence tags found all of them.** Seven were a missing article inside an interpolation — `{message of the failure}` and `{errors of result}`, where the named-access form is `the message of …`; those do not parse, and they sat in the docs invisibly because 155 other blocks also failed. The rest:

  - a channels example documented as printing `30` that printed `20`
  - `is a directorys, tate "directory"` — two typos in one line
  - `run "echo" "hello"`, where arguments need `with arguments (…)`
  - `Define x as (number or text).` — a type written where a value goes
  - `Define a as …` and `Define b as …` — `a` and `b` are ARTICLES, so `Define a as` reads as `Define <article> as` and the name is never seen. (Single-letter names are against the house style anyway, which is why nothing else in the corpus hit this.)

- **Printing a failure or an exception leaked a C# class name, and the two backends disagreed.** `State the failure.` checked clean — *"No problems found"* — then the interpreter printed `Cufet.Interpreter.Interpreter+FailureValue` while the compiler refused to build at all. Both arms, the same way, with nothing catching either.

  They were the only two gaps in the interpreter's `Format` list, falling through to `val.ToString()`. Both now print a placeholder — `<failure>`, `<exception>` — following the convention every other opaque value already uses (`<function>`, `<axiom>`, `<address>`), and the compiler prints the same. What is worth reading is still reached by name: `the message of the failure`, `the message of the exception`.

  ★ Same defect and same fix as `State` on a function in 0.17.0, which is what said which direction to resolve it in: the placeholder, matched on both sides, rather than a refusal.

- **REFERENCE showed an exception example that could not run.** It had `State "runtime error: {exception}"` annotated *"← bound as text"*, and interpolating an exception is refused — *"'converted to text' doesn't work on exceptions"*. The idiom is `the message of the exception`, which is what the chapter shows now.

- **`the number of` on a map or a text died at RUNTIME**, with *"Expected a series for 'the number of'"* — a message thrown by the evaluator, carrying none of the writer's program. Both have their own word (`the size of` for a map, `the length of` for a text) and the reverse direction has always said so at check time: `the size of <series>` is a type error that names `the number of`. Now both directions are, and both name the right word.

- **An expression could not begin with `the` inside a record literal.** `a record with (the row + 1, 2)` did not parse: `the row` was read as the start of a NAMED FIELD, so `+ 1` had to be its value, and the error pointed at the operator — *"expected expression, got Plus"* — rather than at the reading that went wrong. An operator cannot begin a value, so meeting one straight after the name now settles which reading was meant.

  ★ **`-` is settled by the rule the language already states about it.** It is the one operator that can also BEGIN a value, so `a record with (the offset -1)` is a named field holding negative one while `a record with (the row - 1, 9)` is the subtraction. GRAMMAR has always said binary `-` is written with spaces around it, because `grand-total` is one name — that rule settles this position too, so the parser reads what was written rather than guessing what was meant.


- **A generic type of your own could not be WRITTEN down.** It could be inferred anywhere — `Define counts as a new stack of number { … }` has always worked — but naming it as a type was refused in three of the four places a type can go:

  ```
  Define the stack of number counts as …          ← expected Identifier, got Article "the"
  given (the stack of number box)                 ← expected type name …, got Article "the"
  Bind stack of number to make:                   ← parsed, then refused a CORRECT return
  ```

  Two separate defects, one per stage. The **parser** was guessing: `the stack of number counts` and `the city of alice` are the same tokens, and a lookahead decided between them by scanning for `of`. It guessed *field access*, so it preserved the leading article, and the type parse then died on a `the` it should never have been shown. The **checker** never resolved a WRITTEN type the way it resolves an inferred one, so a filled generic stayed the shell the parser produced — `stack of number` compared unequal to the instantiation of itself, and no value in the language could satisfy it. That one is the worse shape: it parses, and a correct program is refused with *"declared to give back a stack"*, naming a type nobody wrote.

  ★★ **The fix for the first is to stop guessing.** The parser now marks the positions where a type is being read and does not consult the guess in any of them — long tracked as *Approach B*, and the reason it was worth doing rather than excluding one more shape is that the guess lives inside `SkipNoise()`, which is called **633 times**. It was never firing at "two call sites"; it fired at every noise-skip in the parser, including all of them that precede a type. An exclusion list was being asked to describe 633 positions.

  ⚠ **Why nothing caught it:** every generic annotation in `tests/` and `examples/` is `series of number` — a BUILT-IN, which leads with its own keyword and so never met the fault. The user-defined half was unexercised, and the debt had been filed for two months as "theoretical fragility" on the strength of that silence.

- **`unto` a generic template killed the type checker.** `Bind number to doubled unto stack:`, where `stack` is `Define object stack of element`, exited with a raw `KeyNotFoundException` and a stack trace instead of a diagnostic. The template's NAME satisfied the "is this a defined object type" guard — that guard matches definitions by name, and a template has one — and the lookup immediately after went to the registry a template is never in, because a template is held aside and instantiated once per filling. Accepted by one check and missing from the next.

  ★ It is now **supported** rather than refused — see *Added* above. The refusal was drafted first and then reconsidered: `unto` means "this member, written elsewhere", and a body written against a blank is what a method inside a template already is, so refusing it was the language breaking its own equivalence rather than protecting anything.

## [0.17.0] — 2026-08-28

**Code is a value, and one rule governs both languages you can hold.** Cufet calls C: an axiom holds foreign source, takes parameters, hands back a number, a double, an unsigned word, text or an opaque address, and frees what it acquired. The same brackets hold Cufet, and the same rule decides what happens to either — **says what it gives back, so you run it; says nothing, so it is source, and `Cite` places it.** An axiom is a value in its own right: passed as a parameter, kept in a series, held in an object field, run wherever it lands. Coroutines finished alongside it, with `For each` over a stash and a method that can bury.

### Added
- **A `cufet` block can hold VALUES, and that is where `Cite` earns its keep.** A type belongs to the program wherever it is written, so citing a block of objects places nothing a plain declaration would not have. A value lands at the site that cited it — so one block, cited twice, makes two independent locals:

  ```
  Pull a book on cufet.
      Define cufet counters as [
          Define the tally as 0.
      ].

      Bind number to first:
          Cite counters.
          The tally becomes the tally + 5.
          Return the tally.       ← 5
      Done.

      Bind number to second:
          Cite counters.
          Return the tally.       ← 0, its own
      Done.
  Done.
  ```

  ★★ Neither half is a rule this feature invents. Both fall out of what the language already says about where a declaration belongs, which is why splicing the statements in at the cite site is the entire mechanism.

  ⚠ **A block may only reach for names that belong to the PROGRAM** — a function, a type, a `permanently` constant, a pulled book — plus what it declares itself. Anything else is refused at the block's own line. That is what makes capture impossible by construction: a name the block did not declare would otherwise mean whatever the site that cited it happened to have, and one block cited in two places would be two different programs. A lambda written inside a block is checked the same way, with its own parameters added — a lambda captures by design, so it is exactly where a capture would hide.

  ★★ **A block may hold a FUNCTION, and one that does may only be cited where functions belong** — at the top level, or directly inside a `Pull` block. That is Q1 for a body, and it is a placement rule rather than a second analysis: placed where functions live, a `Bind` is a free function, and this language has always refused a free function that reads the data around it. Placed inside another body it would be a closure over the body citing it, which is exactly the capture Q1 exists to prevent. So nothing examines such a body — the scope it lands in decides, and the rule that decides is one that was already there.

  Everything else a block holds goes anywhere: a type belongs to the program wherever it is written, and a value is *meant* to land at the cite site. A function is the one thing whose meaning would change with the company it keeps.

- **A `cufet` axiom that says what it gives back is something you RUN** — the rule the `c-language` tag already follows, now the rule for both tags:

  ```
  Pull a book on cufet.
      Define cufet number sum-to, given (the number top), as [
          Define the total as 0.
          For each step in range 1 to the top, repeat:
              The total becomes the total + step.
          Done.
          Return the total.
      ].
      State cast sum-to on (10).      ← 55
  Done.
  ```

  ★★ **Says what it gives back ⇒ run it; says nothing ⇒ source, placed by `Cite`.** One rule read off the declaration, for both tags, so parameters need no new spelling: they arrive on the call exactly as C's do.

  ★ A runnable axiom's body is a BODY, so it holds what a function body holds — a loop, a condition, its own locals. It is also a value like any function: bind it to another name and run it there.

  ★ It has **no crossing restriction**, and none is missing. A `c-language` axiom gives back a number, a fact or a voidable text because those are what survive the boundary; nothing crosses one here, so `Define cufet series of number …` is fine.

  ★ A runnable cufet axiom is lowered to an ordinary function by the PARSER, which is what gives it everything a function has without either backend learning that cufet axioms exist — the same claim the block half makes.

  ⚠ Source still takes no parameters, and citing a runnable axiom is refused — saying which of the two it is, rather than claiming the name is undeclared. ⚠ `and free it with` is refused on a cufet axiom, and it is the only thing the two tags differ on at a declaration: a release clause hands memory back to the language that allocated it, and nothing crossed a boundary here.

- **A `c-language` axiom can hold a loop, and now the docs say so.** It always could — the source is spliced where an expression goes, so C's own way of putting statements there works:

  ```
  Define c-language number sum-to, given (the number top),
      as [({ int s = 0; for (int i = 1; i <= (int)the top; i++) s += i; s; })].
  ```

- **An axiom's result type may be any type the tag can carry.** The parse used to accept five words in that position (`number`, `text`, `fact`, `bits`, `void`/`voidable`), which is why a cufet axiom could not give back a series. A language book's name in type position can only be an axiom tag, so there is nothing to guess. ★ For the `c-language` tag this turns a wrong result from a parse error about a stray token into the sentence that exists to explain it — *"a c-language axiom cannot give back a series of numbers yet"*.

- **Cufet source can be held as an axiom and placed with `Cite`** — the same surface a foreign axiom uses, with a different mechanism behind it:

  ```
  Pull a book on cufet.
      Define cufet vector-shape as [
          Define object vec2 with (the number x, the number y):
              Bind number to length-squared:
                  Return one's x * one's x + one's y * one's y.
              Done.
          Done.
      ].

      Cite vector-shape.

      Define the arrow as a new vec2 { the x 3, the y 4 }.
      State cast length-squared on (the arrow).       ← 25
  Done.
  ```

  ★ `[ … ]` says *the text inside is not the program around it*, and that stays true for a `cufet` tag — the source is parsed, but it is not PLACED until a `Cite` says where. A block holds DECLARATIONS: an object and an interface are what it may hold so far. Declaring a block places nothing; the name holds source rather than a value, so it cannot be stated, passed or read.

  ★★ Where a cited declaration lands is not a rule of its own. A type declaration belongs to the program wherever it is written, so splicing at the cite site is the whole mechanism — an object cited inside a function is usable after that function, on both backends, because that is what the language already said about declarations.

  ★ Nothing about it reaches a backend. Blocks are placed and then removed while the program is still being checked, the same rule that lets no template and no `stash of T` survive the front end — so what runs is a program of ordinary declarations.

  ⚠ A message from inside a block reports the line it occupies in the file that holds it. A lexer starts at line 1 and a block does not, so the fragment's position is carried into every token and every refusal the block produces — without which every complaint from inside one would point at a line of nowhere, which reads like a real position and is not one.

  ⚠ One name holds one block; a second under the same name is refused rather than shadowed. And a block cannot say what it gives back, take a `given` clause, or name a release — those three shapes mean *run me*, and Cufet source is placed rather than run.

  ⚠ An interface DEFAULT written outside a block does not yet find a cited interface: defaults are expanded by the parser, which runs before anything is cited. A conformer writing its own method works.

### Changed
- **The playground drops ICU, and its download is 35% smaller** — 4.38 MB compressed down to 2.86 MB, a saving of 1.52 MB. The note that deferred this estimated "roughly 200 KB"; it counted the two `.dat` files and missed that linking ICU out shrinks the native runtime as well.

  ★ It had been deferred for two reasons and both had expired. The first was that it could not be built locally, because the emscripten relink it forces cannot handle a space in the build path — the checkout moved to a space-free path, so the blocker was the PATH, never the flag. The second was that it "changes culture-sensitive formatting", which turned out to be pointing at the number-literal fault above rather than at a risk: with parsing and printing pinned to the invariant culture, there is nothing culture-sensitive left for it to change.

- **The reference is split, and the four long docs moved into `docs/`.** Books have their own document now: [BOOKS.md](docs/BOOKS.md) holds `math`, `collections`, `chance`, `matrix`, and foreign source — because `Pull a book on the c-language.` is the same construct as `Pull a book on math.`, so a language book is documented where books are. `Pull` itself stays in REFERENCE: pulling is a module mechanism one level above books. REFERENCE, GRAMMAR, DESIGN and ROADMAP now live under `docs/`; README, CHANGELOG, CONTRIBUTING, LICENSE and NOTICE stay at the root. **Any link to the old top-level paths needs updating.**

- **A bundled book is pulled as a book.** `Pull math.` is refused; write `Pull a book on math.` (or `Pull books on math, and collections.`). The plain `Pull <name>.` form is for a module you defined. Programs using the old spelling must change.

  ```
  That doesn't work: 'math' is a book, so it is pulled as one.
  The plain form is for a module you defined; a book is a library the language ships.
    Write 'Pull a book on math.' — or 'Pull books on math, and <other>.' for several at once.
  ```

  ⚠ **This reverses something 0.16.0 shipped, and it was never a decision.** The general `Pull <module>` branch swallowed bundled names on its way past, and a test then pinned the accident — it was called `ABookIsPulledByTheSameFormAsAModule` and its note called the plain form "the point of the whole exercise". Pulling *is* one mechanism and asks the same question everywhere; what it should not do is hide which KIND of thing is being pulled. A library the language ships and an object you wrote are not the same thing, and the noun is what reads besides: *a book on math* is English, *a math* is not.

  ★ Also corrected in GRAMMAR and REFERENCE: a book was described as conforming "by CONSTRUCTION (its members are native)". **That stopped being true in 0.16.0** — `math` has no native part left and `collections`'s only native piece is the `matrix` type. What makes something a book is that it is a **library**, not how it is implemented.

- **A body resolves the names it can see where it is WRITTEN — plus any MODULE its caller pulled.** Deferring an unresolved name in a function or method body exists for one reason: a pulled module is a capability of the block that uses the body, which is what lets a module's method say `math's pi` and leave `math` to whoever pulls it. That reason only ever covered module names. It was applied to *every* name, so a plain typo was indistinguishable from a capability and waited until the line ran to say so:

  ```
  Bind number to sneaky:
      Return borrowed + 1.        ← `borrowed` is a local of the CALLER
  Done.
  ```

  That is dynamic scoping, it checked clean, and nothing ever wanted it. It is a static error now. The lexical half of the rule was already in force — a body using a top-level constant declared further down was refused, with a message recommending closures — so this finishes a rule the error messages already assumed.

  ★ **"Module" means DECLARED**: a bundled book, or an object marked `and module`. An **alias is not one**. `Pull math as m.` makes `m` an ordinary name in that block, so a body written inside the pull still sees it; a body written outside does not. Measured before choosing: no aliased pull exists anywhere in the prelude or the examples, and both aliased-pull tests declare their function inside the pull. The one shape this removes worked only while every caller happened to pick the same alias — rename it at one call site and the function breaks with nothing to point at.

  ⚠ **Known gap, now bounded.** A module's needs are checked at its pull but are not transitively closed: a module reaching `math` only through a free function it calls is still missed, as is a function reached through a variable rather than by name. That surface used to be every name; it is now module names only.

- **One ownership story: every nonlocal exit releases the same four things, through one place.** A jump out of a block has to run unmakers, close files, pop exception pads and pop rabbit arenas — always those four, always in that order. That was written out longhand at **nine** sites, with four parallel per-loop stacks feeding them and two handler records carrying four loose cleanup fields each. Nothing checked that the nine agreed, and twice they did not: `FailureGotoBody`'s own comment records the first time (*"three of the four were already out of step when arenas were added"*), and `Suppress` was the second — see below.

  There is now one `CleanupPoint` — a mark taken where a jump will land — and one `UnwindTo(point)`:

  ```
  _loopExits.Add(HereCleanup());                          // was three Adds and a conditional fourth
  sb.AppendLine($"{indent}{UnwindTo(LoopExit)}break;");   // was four nested calls
  ```

  ★ The invariant is structural now rather than remembered: a new kind of releasable thing is one field on `CleanupPoint` and one term in `UnwindTo`, and every site gets it, because no site spells the parts out any more.

  ⚠ It also removed a shape that could not be right: the four per-loop stacks were pushed at three different places, and the unmaker one only when the program had unmakers — so they could hold **different lengths**. Nothing indexed them together, so nothing had gone wrong yet. One list of marks cannot have that shape.

### Fixed
- **A number literal meant different things on different machines — silently.** The interpreter parsed literals and printed numbers with the AMBIENT culture, so on a German machine `1.5` was read as fifteen and `1234.75` as 123475: wrong arithmetic, wrong output, no error. On a French machine the same literal threw a raw FormatException out of the parser.

  ⚠ **The compiler never had the fault** — it emits a literal as raw decimal bits, and C's own formatting is locale-independent — so one program printed `1.5` compiled and `15` interpreted. A DIVERGENCE, and one no oracle here could have caught: every machine that runs the suite is en-US. It was reachable by anyone outside the English-speaking world who typed a decimal point, and by every visitor to the playground, where the culture is the browser's.

  ★ Parsing, printing and the literal echoed back inside a refusal are all pinned to the invariant culture now. The rule is the one the language already states about line endings: a program cannot mean two things depending on where it is opened. `CultureTests` walks the interpreter through three locales, and the oracle suite asserts the two backends agree under a comma one.

- **The playground refused every program**, including a nine-line average, with *"ObjectDefinition. has no matching property — AstRebuilder can only rebuild positional records"* — an empty name where a name should be, about a construct the program never used. Two faults, one of each kind:

  ⚠ **A pass that did nothing walked everything.** `CiteExpansion.WithoutBlocks` ran unconditionally at the end of every check, so every program went through the reflective rebuild whether or not it held a cufet block. It now guards itself the way `Expand` always has. "Does nothing" and "walks every node doing nothing" are not the same thing on every platform.

  ⚠ **And underneath it, that rebuild cannot work in a trimmed build at all.** Trimming strips parameter NAMES, and the front end matches constructor parameters to properties by name. Measured on the published assembly: `ObjectDefinition`'s twelve-parameter constructor comes out of the linker with four unnamed rows. That reaches everything the front end rewrites — generics and stashes as much as cufet blocks — so the playground has been unable to run any of them, and was so before this release. The interpreter is now rooted against trimming, which costs 207,433 bytes of a 9.4 MB payload; the figures and the rejected alternative are in the playground csproj.

- **`permanently` was unusable inside any block, and reading such a constant gave three different answers.** A rabbit block is where most programs put their constants, and this is the fix the language's own refusal for the non-constant case tells a reader to make — *"Declare it `Define x as <value> permanently.` if it never changes"*:

  ```
  Pull a rabbit.
      Define the limit as 10 permanently.
      Bind number to bumped:
          Return the limit + 1.
      Done.
      State cast bumped on ().          ← 11
  Done.
  ```

  Three components disagreed, and every disagreement was reachable:

  ⚠ **The declaration refused ITSELF.** The checker registers a shared constant globally before any body is checked; the `Define` then met that entry, one scope deeper, as an outer binding — *"'limit' already exists in an enclosing scope. It was defined on line 2"*, naming its own line. It hid at the top level, where the same-scope guard happens to cover the outer check too.

  ⚠ **Reading one from a function DIVERGED.** Compiled inside a rabbit block it printed an answer; interpreted, it died at run time saying the name was never defined. The interpreter decided what counted as shared from the SCOPE-STACK DEPTH at the moment the `Define` ran — a rule wider than its reason, written to exclude a constant local to a function and excluding a rabbit block with it. It now reads the answer off the program, through the same walk the checker uses.

  ⚠ **Inside a book pull the compiler refused it outright** as a closure capture. A shared constant lives at C file scope, so reading one closes over nothing — but a block-scope constant was never given that storage, and the capture check did not know about shared constants either.

  ★ The interpreter's byte-identical copy of the walk that decides which scopes hoisting is transparent to is gone; both backends ask the checker's. That duplication is precisely where the two halves of this rule drifted apart.

  ★ A `permanently` inside a FUNCTION body is still shared with nothing — that is the narrow rule the wide one was written for, and it is unchanged.

- **An object defined inside a function, inside a `Pull` block, was refused by the compiler** and ran perfectly interpreted. The pull-scope capture check walked into the object's method bodies and reported `one` — the receiver pronoun, bound by the method and declared by nobody — as a capture of the enclosing function. The bodies are still walked; `one` and each member's own parameters are bound first, so a method genuinely reaching for an enclosing local is still caught.

- **Any method called by the free-cast form, inside a function inside a `Pull` block, was refused by the compiler** — `cast sum on (the here)` failed with "captures 'sum' from the pull scope", for a name that is not a variable and cannot be one. Object members are now known to that check, the way free functions already were. ★ The possessive spelling (`the here's sum`) was never affected, because there the member is a bare string the walk cannot see — the same asymmetry the free-cast form had for generic methods, and why this went unnoticed.

  ⚠ Both were shipped divergences, and the oracle suite could not have found either: no case had put an object definition, a `Pull` block and a function together, and none had called a method by the free-cast spelling inside one.

- **An axiom that says nothing about its result is now SOURCE** — pasted once, above every wrapper, so what it declares is in scope for the axioms that follow:

  ```
  Pull a book on the c-language.
      Define c-language helpers as [static int twice(int x) { return x * 2; }].
      Define c-language number four as [twice(2)].
      State cast four.                    ← 4
  Done.
  ```

  ★ That form was always legal to write and had no meaning — the docs said it "may be written but not run" and left it there. ⚠ It was worse than inert: the resultless axiom was dropped while an axiom CALLING what it declared was emitted anyway, so the program checked clean and produced C naming an undefined function, reported against the author's own C for a helper they had written down. Both backends, and only when gcc ran.

  ★ This is also how two axioms share a helper. One declared inside an axiom belongs to that axiom alone; joining axioms together to share one stays refused, because it would merge their parameter lists and leave the article substitution rewriting someone else's text.

  ⚠ A resultless axiom takes no parameters — a parameter's value comes from a call, and nothing calls this. That was refused too, for the same reason: it spliced a parameter name into a file-scope declaration, which checked clean and would not build.

- **An axiom is a value: it can be passed around unrun and run wherever it lands.** A parameter, an object field, a series element — and which axiom runs is decided at run time:

  ```
  Pull a book on the c-language.
      Define c-language number length-of, given (the text subject), as [(int)strlen(the subject)].
      Define c-language number first-byte, given (the text subject), as [(int)(the subject)[0]].

      Define the jobs as a series of c-language number axiom given (the text) with (length-of, first-byte).

      For each job in the jobs, repeat:
          State cast job on ("hello").        ← 5, then 104
      Done.
  Done.
  ```

  An axiom is now writable as a **type**, and `given (…)` says what running it takes — the same spelling a function type uses (`number function given (the number)`) and the same parser, so the two cannot drift. The foreign text is still fixed where it was written: nothing is assembled from strings, and what moves is the axiom itself.

  Along the way, `Define alias as answer.` binds an axiom to a name and runs it from there; a chain of names is followed back to the source, so both names reach one wrapper.

  ⚠ **An axiom written as a type must say what it gives back**: the C wrapper's return type is built from exactly that, so `the c-language axiom job` has no signature to be. An axiom and a function also stay different types, whatever they share underneath.

- **Foreign pointers, as an `address`** — opaque, rabbit-scoped, and never dereferenced implicitly. A pointer comes back from C as a `voidable address` and goes back into C as an `address`, and that is all it does:

  ```
  Pull a book on the c-language.
      Define c-language voidable address open-dir, given (the text folder), as [opendir(the folder)].
      Define c-language number close-dir, given (the address handle), as [closedir((DIR*)the handle)].

      Pull a rabbit.
          Define handle as cast open-dir on ("logs").
          If handle is not void, cast close-dir on (handle).
      Done.
  Done.
  ```

  **There is one kind**, so `char*` and `FILE*` are the same type: what differs is not the value but what you do with it. There is no address-*of* operator and Cufet never creates one — an address only ever comes from C and goes back to C, which is why no layout question exists.

  **A pointer may only be held inside a rabbit, and cannot outlive one.** That block needed no new keyword to become the unsafe marker: a rabbit already means region-scoped memory work, and a pointer is a rabbit responsibility, because the arena that knows when a region dies is what knows when the pointer dies. Holding one outside is a static error, and so is storing one into anything that outlives the block — an address is a reference type to the region model, so the escape check that already guards a series or a map guards this too. NULL is void, as everywhere else here.

  **`the text at <address>` is the one read there is**, and it always copies:

  ```
  Define c-language voidable address next-found, given (the address held),
      as [({ struct dirent* e = readdir((DIR*)the held); e ? e->d_name : (char*)0; })].

  State the text at found but void is "?".
  ```

  It yields `voidable text` — rabbit-owned, never a view into foreign memory, so the bytes survive C freeing or overwriting the block they came from. Reading through a void address is void rather than a crash. Reading a struct or a scalar was considered and is unnecessary: an axiom can project a field or declare a local and hand it back, so those come home as ordinary results. Text is the one case with no single-expression answer on the C side.

  Neither word is reserved: `text` was always contextual and `at` is already matched this way for `<bits> at <n> bits`, so the pair is what makes the phrase unmistakable and both stay usable as ordinary names.

  **`and free it with <name>` names the axiom that releases it**, and the release then happens on every way out of the block — reaching its `Done.`, a `Stop`, a `return`, or an exception nobody catches:

  ```
  Define c-language number shut, given (the address held), as [fclose((FILE*)the held)].
  Define c-language voidable address open-one, given (the text file-path),
      as [fopen(the file-path, "rb")], and free it with shut.
  ```

  It rides the destructor registry, so it needed no new cleanup machinery — LIFO at the block's exit, and run by `cufet_raise` on the way out of an uncaught fault, were both already true. Measured: 1200 handles opened and freed where 509 is the limit, including a version where every single one is abandoned by an exception.

  The clause has to be on the acquiring declaration because nothing else can carry it — `getenv` and `strdup` hand back the same type with opposite obligations, and Cufet never reads the foreign text, so the person who wrote it is the only possible source of the fact. ⚠ **Saying nothing frees nothing:** a leak is recoverable and visible, where a double free is corruption that surfaces somewhere else entirely. Nothing checks that the named function is the *right* one.

  It costs no reserved word — `it`, `with` and `and` were already tokens, and `free` is recognized by lexeme after `, and`, where nothing else can appear, so it stays usable as an ordinary name.

  An address prints as `<address>`, never as its value — the two backends are two processes, so a printed handle could not agree between them however correct both were.

- **An axiom can be called as a statement**, for its effect: `Cast close-dir on (handle).` The answer is discarded, which is what a statement means.

  It used to be refused, and by a message that was not true — *"'close-dir' holds a c-language number axiom, not a function — you can only cast functions... Only functions can be cast"* — when every axiom call is written as a cast. The expression form had the hook and the statement form did not, so the writer was told to bind a result they had deliberately thrown away. Every check the expression form makes still applies: the language must be pulled, the arguments must fit, and the axiom is still built before the program runs.

- **Foreign source can hand back a `double`**, declared as a `voidable number` — `[sqrt(2.0)]` is `1.4142135623730951`. This is the boundary's one lossy conversion, and the only one that could have differed between the two backends: `number` is base-10 and a `double` is base-2.

  So it is written **once**, in C that both backends compile, and it hands back the coefficient, scale and sign a decimal is made of rather than the `double` itself. Neither backend converts anything — both assemble the same three numbers — and 17 significant digits cross, which is what a `double` round-trips in.

  **A value with no decimal becomes void**: NaN, an infinity, or a magnitude outside a decimal's range. That is not a new rule but `math`'s existing one — `square-root of (-4)` and `log of (0)` are both void already.

  ⚠ The two number guards are **disjoint**. A floating value declared `number`, or a whole one declared `voidable number`, is refused by the C compiler rather than converted: `number` is exact and `voidable number` is not, so which you meant is a real question.

  ⚠ **Passing a fractional value INTO foreign source is still refused** — a `number` argument arrives as a range-checked `long long`, so `[pow((double)the base, (double)the exponent)]` works for whole arguments and 0.5 does not cross. That direction waits for a use case.

- **Foreign source can hand back an unsigned 64-bit value** — `size_t` and `unsigned long long`, which is how most of libc reports a length. `[strlen(the subject)]` and `[sizeof(long long)]` are written as they would be in C, with no cast to get past the boundary.

  They were refused before, because a value in [2^63, 2^64) taken through a `long long` reads back negative — silently, and only for large inputs. The wrapper now hands back the bits together with one bit saying how to read them, decided at C compile time by the expression's own type (`CUFET_C_UNSIGNED`), so `(unsigned long long)-1` arrives as 18446744073709551615 rather than as -1. Both backends reconstruct the same decimal from the same pair, and a decimal holds every 64-bit integer — signed or unsigned — exactly, so neither rounds.

  A `double` is still refused: base-2 against a base-10 decimal is a conversion with rounding to decide, not a widening.

- **Foreign source — an `axiom`, and the first slice of the C FFI.** Cufet can call C, on both backends:

  ```
  Pull a book on the c-language.
      Define c-language number get-pid as [getpid()].
      State cast get-pid.
  Done.
  ```

  `axiom` names the **contract** rather than the appearance: it is taken as given without proof, which is exactly what Cufet does with a C listing it cannot check. Square brackets are the delimiter because they appear nowhere else in the language — this is the one construct whose contents are not Cufet at all, so nothing about them needs disambiguating by context. Bracket pairs nest and survive, which is what makes `[argv[0]]` lex.

  The tag can be shortened (`Define a c-language axiom x as […]` → `Define c-language x as […]`) but never dropped. The brackets say *this is verbatim foreign text*; they cannot say *which* language, and the tag names who reads it — inferring it from what happens to be pulled would make a line's meaning depend on the scope above it.

  **What crosses so far is a C whole number into a `number`, and that is deliberate:** it is the one direction that cannot be lossy, since a decimal with 28–29 significant digits holds every 64-bit integer exactly. A `double`, or an unsigned value that can exceed `long long`, is **refused** rather than cast — the second would come back negative, silently, which is the failure mode this project keeps refusing.

  ★ **Both backends put the same wrapper around an axiom**, from one place (`ForeignC`). The compiled backend pastes the text into its own C; the interpreter compiles it into a small shared library and calls it. Two wrappers would have meant one program with two answers, both looking right — the same reasoning the shared case table records.

  ⚠ **It needs a C toolchain on either backend**, which is the price of the interpreter staying an oracle here. The interpreter's shim caches by content, so `gcc` runs once per distinct axiom per machine rather than once per run. Where there is no toolchain at all — the playground runs the interpreter in wasm — the program refuses to run and says so, which is a required outcome rather than an oversight.

  ⚠ **gcc complaining about an axiom is now the author's message, not a bug report.** "Every line gcc reads was written by this compiler" acquired its first exception, and reporting it the old way would send someone hunting a cufet bug that is not there.

  An axiom's name may be used in exactly one place — returned. Reaching for one anywhere else is refused when the program is checked: `State get-pid.` used to check clean, print a C# object interpreted, and emit C that would not build. Three answers to one program.

  **An axiom is given a platform-guarded header set and writes no `#include`.** The C standard library everywhere, POSIX on Unix (`<termios.h>`, `<poll.h>`, `<sys/socket.h>`, `<sys/wait.h>` and the rest), Win32 and winsock on Windows. The split was measured with `gcc -fsyntax-only` on both toolchains rather than remembered: Linux has every header in the set and mingw has none of the ten POSIX-only ones, so guessing it would have failed every Windows build of an axiom-bearing program at the include rather than at the axiom.

  ★ **A fixed set rather than letting a writer name headers, and the reason is linking.** Everything in the set links by default — libc and POSIX need no flag, and mingw links kernel32/user32/advapi32 for `<windows.h>` on its own. A third-party library does not: `#include <sqlite3.h>` gets declarations and then fails with "undefined reference". Header control on its own would ship a feature that cannot work for the case that makes someone want it, so if it comes it comes as headers **and** link flags together.

  Windows sockets needed exactly that treatment: `-lws2_32` is now on the link line, because `socket()` is in libc on Linux and in a separate library here. Without it an axiom calling it compiled and then failed with `undefined reference to __imp_socket`.

  ⚠ **Foreign state is per-process, and the two backends are two processes.** A compiled program is its own; the interpreter calls C inside the process running the interpreter. Anything C remembers globally — winsock initialization, `errno`, a library's one-time setup — can differ between running a program and building it. Found by a test that asserted `socket()` succeeded: it does in the .NET test host, which has already initialized winsock, and does not in a fresh binary. Both backends were right, and the test was wrong to reach across.

  ★ **Every axiom a program can run is built before the program starts, on both backends.** The compiled backend meets them all at build time and refuses the whole program if one will not compile; the interpreter used to compile each on first use, so a bad axiom late in a file printed all the earlier output and then failed, where building it printed nothing. Two answers to one program. Both now produce no output at all.

  ⚠ The set is the returns that RUN an axiom, not every axiom written down — which is exactly what the compiler emits a wrapper for. An axiom declared and never returned is built by neither, so preparing it would refuse a program that builds perfectly well: the same divergence pointing the other way, and there is a test for each direction.

  **An axiom takes parameters, and reaches them by the article.** Until now an axiom could only be a constant C expression, which meant no real binding was possible — no `open`, no `read`, no `ioctl`:

  ```
  Define c-language number open-read-only, given (the text file-path),
      as [open(the file-path, O_RDONLY)].

  Define fd as cast open-read-only on ("/etc/hostname").
  ```

  ★ `the file-path` is never valid C or SQL, which is what makes a **symbol-free** marker unambiguous: it is English sitting in code that is not English, so nothing has to be escaped. It also reads as the line that declares it.

  ★ **Only values cross, never text.** C receives a marshaled `long long`, `const char*` or `int` — the axiom is fixed where it is written and cannot be assembled from strings, the same way `Run "grep" with arguments (…)` passes a list rather than a command line.

  ⚠ A `number` is **range-checked** on the way in, not truncated: `cast double-it on (3.50)` raises rather than quietly handing C a 3. The message lives once, in `ForeignC`, and the emitted runtime quotes it — so both backends refuse in the same words, which the oracle compares byte for byte.

  ⚠ A declared parameter the source never mentions is refused. Only declared names are substituted, so a misspelled `the paht` would otherwise reach gcc as a stray `the` — a complaint about the writer's spelling, phrased in a language they were not writing.

  ⚠ **A reserved word cannot be a parameter name**, and `path` is one, so `given (the text path)` does not parse. `file-path` does.

  **What an axiom gives back is declared where the axiom is written** — `c-language number add` reads as what it is, a C-language axiom that yields a number. The tag qualifies the *axiom*, not the number, and both middle words drop: `the c-language number axiom add` → `c-language number add` → `c-language axiom add` → `c-language add`.

  ★ **This replaced taking the type from the line that USED the axiom**, which shipped earlier the same day and cost far more in practice than on paper: a call had to be the entire right-hand side of a typed binding, so it could not sit in a condition, an interpolation, arithmetic, or an argument list. Measured at one line becoming two at three of four call sites in the first real program written against it — the cost fell on *uses*, which are what multiply. A call now composes anywhere an ordinary call does.

  ★ **It is not inferred from the C, and could not be.** The C type is knowable — `_Generic` already reads it, which is why no C type is ever written down — but it is needed before any toolchain exists (`cufet check` needs none, and the playground is wasm), it would vary by platform (`size_t` is not one width), and above all **it does not determine the meaning**: `isatty` gives an `int` that is a fact, `fopen` a pointer that is a handle, `getchar` an `int` that is a character or an end. C says how many bits arrive, never what they are.

  ⚠ An axiom that says nothing about its result may be **written but not run**, which is what keeps room for handing one around unrun. And a use whose type does not fit is now refused by the ordinary type-mismatch message rather than a special one — foreign source stopped needing its own error there.

  **A `fact` and a `voidable text` cross back, not just a number** — so C can finally hand Cufet a string:

  ```
  Define c-language voidable text describe, given (the number code), as [strerror(the code)].

  State (cast describe on (2)) but void is "no idea".      ← No such file or directory
  ```

  ⚠ **A text result must be declared `voidable text`.** C says nothing is there by handing back nothing — `getenv` on an unset name is the everyday case — so NULL lands in the mechanism the language already has rather than in a promise C cannot keep. A plain `text` is refused, and says why.

  ⚠ **The text is COPIED out of C's memory, never aliased**, on both backends: into the arena when compiled, into a managed string when interpreted. `strerror` hands back a buffer the next call overwrites and anything allocated dies when its owner says so, so a Cufet text pointing at either would change under the program.

  ★ Both backends now compile the **same wrapper function, byte for byte**, from one builder — the splice, the guard, the C types and the call are decided once and compiled twice, rather than described twice and compiled once each.

  ⚠ Two bugs found by writing programs against it, both invisible to reading: an axiom containing a **top-level comma** (C's comma operator) broke the boundary guards, because a one-parameter macro splits its argument before expanding — the macros are variadic now. And the interpreter had a **use-after-free**: an axiom can hand back a pointer it was *given* (`[the subject]`), and the argument buffers were released before the text was copied out.

  Still design and not built: `address`, `the text at`, `released by`, and passing an axiom around unrun. See [DESIGN.md](docs/DESIGN.md#foreign-interoperability), which carries the reasoning and the rejected alternatives for all of it.

- **`For each` over a stash.** The last mile of coroutines. Suspend and resume shipped in 0.13.0, but *consuming* a stash still cost a six-line drain loop — and that loop appeared three times in `examples/language/stashes.cufe`, the feature's own example. Now:

  ```
  Define found as cast long-words-in on (hopper, a series with ("a", "rabbit", "in", "the")).
  For each word in found, repeat:
      State word.
  Done.
  ```

  It is the same loop a series takes. `Stop` ends it, `Skip` moves to the next value, and the iterator holds the **plain buried type** rather than a `voidable` of it — reaching the body is itself the proof there was a value. Over an endless stash the loop is endless, so `Stop` ends it. A spent stash ends it on its own.

  ★ **Neither backend learned anything.** The loop is rewritten in the front end into the drain people wrote by hand, so what runs is `Repeat until` holding a `Define` and an `If` — statements both backends have run since long before stashes existed. The checker checks the rewritten loop rather than the written one, so there is no second semantics to keep in step.

  ★ Inside a burying body this is **delegation** — one stash consumed while another is produced — which is why the rewrite runs *before* the state-machine builder: what gets linearized is statements the machine already knows how to step.

  ⚠ No `Stop` collision, and none was possible: the rewrite's own `Stop` fires before the body is reached. The worry was that the two would meet; they cannot.

  This needed no interface, no conformance and no new declaration syntax. `For each` over a user-defined type was dropped in 0.11.0 because an interface can be neither a return type nor generic, so nothing could declare "hands back something steppable" — but coroutines did not produce an open family of steppable things. They produced **one concrete type**, `stash of T`.

- **A method can bury.** Found by writing a program with the loop above: a `bury` inside an object's method said *"declared to give back a number, but it can reach its end without returning one"* — blaming a missing `Return` in a method that was never going to return one. Behind the message, nothing supported it: methods were never registered as burying, and the rewrite did not walk into object definitions at all.

  ```
  Define object ticker with (the number first-beat):
      Bind number to ticks, given (the rabbit helper):
          Define next as one's first-beat.
          Repeat:
              Have helper bury next.
              The next becomes next + 1.
          Until false.
      Done.
  Done.
  ```

  ★ **The state belongs to the INSTANCE.** One method becomes two *methods* — not two functions — so the dispatch still reads `one's <field>`, and the closure the factory hands back captures the receiver. Two tickers give two stashes that share nothing, which is the rule two casts of one function already followed.

  `unto` methods bury too, and needed their own arm: an `unto` method is never moved into its type's method list, only its signature is registered, so both halves of the rewrite have to keep the `unto` or they land as free functions with no receiver.

  ⚠ "Does this bury" is answered per `(type, method)`, never per name. Two types may each have a `ticks` with only one of them burying.

  ★ Also fixed by the same recursion: a burying function nested inside an **ordinary** method was not rewritten either, and its `bury` survived to a backend.

- **An error message could print `<unknown>`.** `the text at <a name that resolves to nothing>` reported *"reads through a foreign address, and this is a `<unknown>`"* — the discard arm of the type formatter, in front of a reader. The name-resolution pass answers null for a name it cannot resolve, on purpose, and that null reached the message.

  ⚠ The test that stops internal vocabulary reaching a reader could not catch it: it scans string literals and strips interpolation holes, and `<unknown>` arrives through a hole. The null case is refused with its own sentence now — refused, not skipped, because with the name genuinely in scope this is the only check that stops the program.

- **Redefining a type is allowed, the last one wins, and the linter says so.** It was already the behavior; what was broken is that the *superseded* definition's body was still checked, against the **winner's** shape:

  ```
  Define object point with (the number x):
      Bind number to shown: Return one's x. Done.     ← "'point' has no field named 'x'"
  Done.

  Define object point with (the number y): … Done.
  ```

  Correct code, blamed on line 2 for a definition further down the file — and dead code at that, since nothing dispatches to it and its methods are never emitted. A superseded definition is not checked at all now.

  ★ Allowed rather than refused, because the language had already made this call once: a nested bare `it` shadows the outer one, and the linter's answer is *"that is well defined — the innermost wins — but a reader has to track which is which."* Same shape, same answer. The new rule names both lines and points at the superseded definition, which is the one to remove.

- **A type can be declared anywhere, including inside a function.** `Define object` in a function body, a loop, an `If` arm or a `Try` block is registered like any other type declaration:

  ```
  Bind number to make-and-measure, given (the number side):
      Define object square with (the number edge):
          Bind number to area: Return one's edge * one's edge. Done.
      Done.
      Define the shape as a new square { the edge side }.
      Return cast area on (the shape).
  Done.
  ```

  ⚠ It used to be silently ignored, and the USE failed four lines later with *"'square' is not a defined object type — define the object type first"*, telling the writer to declare what they had just declared.

  ★ The rule it makes good is one the language already followed everywhere else: a **type** declaration belongs to the program wherever it is written, while a **value** binding does not. `Define x as 5.` inside a block is still local to that block, and a nested `Bind` is still a closure rather than a free function.

- **A generic method is reachable by both call spellings.** `cast <method> on (<receiver>, …)` — the form README teaches for calling a method — could not reach one that left a blank:

  ```
  Define object box with (the number tag):
      Bind element to twice-of, given (the element value): Return value * 2. Done.
  Done.

  Define the crate as a new box { the tag 1 }.
  State cast twice-of on (the crate, 21).        ← was "'box' has no methods"
  ```

  Only the possessive form (`cast the crate's twice-of on (21)`) filled the blank, so the free form found nothing and reported that the type had no methods at all — for a method it plainly has, with a filling that plainly works. ⚠ An ordinary method is untouched: filling answers null when the member left no blank, and normal dispatch proceeds.

- **Generic errors point at the call that filled the blank, not at the body.** A body written once is right for every filling but the bad one, so being told to fix it was misleading:

  ```
  gen.cufe:10:7: error: 'doubled-first' does not work when it fills 'element' with text.
    Here on line 10, you're trying to call 'doubled-first' with those types.

    Its body is what refuses them:
      That doesn't work: arithmetic requires numbers on both sides.
      Here on line 3, you're trying to use * with text and number.
  ```

  A filled body is checked by a separate pass over a spliced program, and that pass had never seen the call that caused it. The filling site now travels with the filling, and the body's own explanation is kept underneath.

  ★ All three ways a blank gets filled are covered: a free function's call, a generic **method's** call, and a generic **object's** literal. The third had no call site to carry — an object's blanks are filled during type resolution — so the `a new holder of text { … }` that asked for the filling leaves its position for the filler to read, and its methods report there.

- **`x is the <name>` silently answered false, for every value of every type.** `a`, `an` and `the` all lex as one article token, and the `is` parse treated any of them as the start of `is a <type>` — so `the phrase` was read as a TYPE annotation and the comparison became "is this value of type `phrase`?". `x is not the <name>` was the same arm, always true.

  ```
  Define the phrase as "hello".
  Define plain as "hello".
  If plain is the phrase, …        ← was false, now true
  ```

  ⚠ It hit **idiomatic** code hardest, which is why it lasted: the style is to lead a name with `The`, so `the phrase` is the natural way to write it and `x is the phrase` the natural way to compare against it. And the negative form is invisible whenever the values genuinely differ, so a guard written that way let everything through while looking correct. Both backends were identically wrong — the front end is shared — so no oracle test could see it.

  ★ Only `a`/`an` introduce a type test now, which is the form GRAMMAR always documented. Nothing in the examples, tests or docs used `is the <type>`.

- **A `Bind` inside a pull block inside a rabbit did not compile**, and said so with a message that was untrue: *"'doubled' is declared further down this block"* about a function declared four lines above the call. Interpreted, it ran.

  ★ The fault was the walk, not the ordering. Binds in a pull body are hoisted to free functions, and the pull emitter skips them because of that — but the collector doing the hoisting matched `PullStatement` and recursed only into its body, so a pull nested inside a rabbit was never reached and its Binds were emitted nowhere. Discovery now uses the reflection walk, which descends through every construct. Either nesting alone always worked, which is what hid it.

- **`State` on a function or an axiom refused to compile while the interpreter printed it.** The statement carried a per-type switch of its own that duplicated `WriteCall` arm for arm, and it had drifted twice already — addresses and unions were each patched back into agreement after the fact, the first caught only by the oracle. `WriteCall` knew how to print a callable and that switch did not, so one backend printed `<function>` and the other refused the build.

  ★ Fixed by deleting the switch rather than adding arms to it: every `cufet_print_X` it called is defined as `cufet_write_X(v); cufet_nl();`, so `State` is now `WriteCall` plus a newline and the two cannot drift again.

- **A function reaching a module it never pulled checked clean and then failed three different ways.** `cufet check` said "No problems found"; the interpreter died with *"'math' isn't defined — Declare it first: Define math as <value>"*, which is not how you get `math`; and the compiler said *"'square-root' can't be read from a number"*, blaming a number that appears nowhere in the program. All three measured on one file.

  ```
  Bind number to rooted, given (the number x):
      Return math's square-root of (x).        ← now refused where it is written
  Done.
  ```

  ★ A **module's** body may still reach for a module its caller pulled — that is what a pull is for, and it is verified at the pull site. The permission was simply wider than its own reason: a module is pulled into a block and its methods inherit what that block pulled, while nothing pulls a plain function into anything. A function written outside a pull now pulls what it needs, and one written inside a pull is unaffected.

- **`and free it with` leaked an acquisition nobody named.** The release was registered against the `Define` that caught the result, so `Cast open-one on ("f").` opened a handle and registered nothing — and neither did an acquisition used inline in a condition. Both backends leaked identically, which is why no oracle test could see it. Release is now registered at the **acquisition**, so it fires once per call however the call was reached.

  ★ That also removes a limitation rather than adding a rule: an axiom carrying a release clause can be passed around like any other, because a value-carried call no longer needs a binding to hang the registration on. And it is the safer of the two places by construction — names multiply and can reach one pointer, while an allocation happens once.

- **`State` on an axiom printed C# internals.** The value an axiom name holds is its literal, and the interpreter had no arm for it, so printing one produced `AxiomLiteral { Source = …, Line = …` — source text, line and column — while the compiled backend refused the same program at build time. An axiom now reads as `<axiom>`, beside `<function>`.


- **A typo in an axiom killed the interpreter's host process on Linux**, instead of being reported. A Windows DLL must resolve every symbol at link time, so `[not_a_real_function()]` failed the shim build there and was correctly blamed on the author's C. An ELF shared object has no such rule: it linked clean, loaded, and the process died on the call with `symbol lookup error` — under CI, taking the whole test host with it. The shim is now linked with `--no-undefined` (`-undefined,error` on macOS), so both platforms refuse it at build time.

  Caught by GitHub Actions against a suite that was green on Windows, which is the shape a one-platform developer cannot see. ⚠ `-lm` had to come with it: refusing undefined symbols means everything must resolve at link time, and on glibc `sqrt` and `pow` still live in libm for the linker even though the runtime merged it into libc — measured on glibc 2.44, where the `double` axioms stopped linking the moment the flag went on.

- **A compiled program skipped its destructors when an exception went uncaught**, where the interpreter ran them. `cufet_raise` with no handler installed printed its message and called `exit(1)` without unwinding, so an object made inside a block that then faulted was never unmade — invisible until the destructor does something, which is exactly when it matters. The path where a handler *does* exist had always run the pending unmakers first; the no-handler path now does too, for the faulting thread's whole pending set.

- **A task's own objects were never unmade in a compiled program**, and not only when the task died — one that ran to completion skipped them just as thoroughly. A task body was emitted as a function frame, and a frame's own `Define`s do not register a destructor at all, so no exit path had anything to run. The interpreter treats a task body as the block it is written as, and the compiler now does the same. A function body is unchanged: its own top-level `Define`s still do not fire, on either backend.

- **Catching an exception crashed 4% of the time on Windows.** Not a rare edge — a compiled program that raises and catches once died with an access violation in roughly one run in twenty-five, on every Windows build. Measured at **121 crashes in 3000 serial runs** of a single binary.

  On x86-64 mingw-w64, `setjmp(b)` expands to `_setjmp((b), __builtin_frame_address(0))`, and that saved frame pointer makes `longjmp` perform a full SEH unwind through ntdll's `RtlUnwindEx`. At `-O2` the unwinder reads stack memory it cannot validate and faults depending on what happens to be lying there — which is why it looked random. The generated pad now passes a NULL context (`CUFET_PLAIN_SETJMP`), so `longjmp` restores registers and skips the unwind: **3000 runs, 0 crashes.**

  ★ Skipping the unwind is not a workaround; it is what the runtime already assumed. The unwinder exists to run `__finally` blocks and C++ destructors between the jump and its target, and generated Cufet C has neither — `cufet_raise` runs the unmakers, closes the files and pops the arenas itself before it jumps. There was never anything for `RtlUnwindEx` to do.

  ⚠ **It had been dismissed as a flaky test for weeks.** One test compiled such a program, ran it once, and passed 96% of the time; the failures read as parallelism or antivirus, and a retry was nearly added to paper over it. **No test in the suite could have caught it**, because every one of them compiles once and runs once — so the fix ships with a test that compiles once and runs the same binary 300 times. That shape is the durable part; the bug is not the last defect that will only appear in a fraction of runs.

  The interrupt landing pad's mingw branch had the same spelling and is fixed with it. Nothing jumps to that pad on Windows today, so it was latent rather than live.

- **`Suppress` released arenas and nothing else.** A destructor on an object made inside an exception handler never ran when the handler suppressed — a live divergence, since the interpreter unwinds the handler block and runs it:

  ```
  In case of exception (the exception):
      Define inside as a new noisy { the tag "in-handler" }.
      Suppress the exception.
  Done.
  ```
  > interpreter: `before / handling / unmade: in-handler / after` compiled: `before / handling / after`

  `Suppress` is a nonlocal exit out of the handler block, and the code said so — *"exactly like Stop out of a loop"*. `Stop` does all four releases; this did one. Files opened in the handler were likewise never closed. Found by reading the sites while scoping the refactor above, which is the refactor's own argument.

- **★ The CLI silently dropped arguments it did not understand.** `cufet build a.cufe -o out.exe` wrote the binary beside the SOURCE and said nothing — `-o` is not a flag this CLI has, and a whole session's binaries went somewhere other than where they were asked for before anyone noticed. A mistyped `--jsno` on `check` disabled JSON just as quietly, and a second file argument was read by nobody. Every verb refuses what it cannot use now, and exits **2** — 0 and 1 are the program's own answers (it ran, it did not), so a mistake in the *command* has to be a third thing.

  ```
  build: don't know what to do with '-o out.exe' — 'cufet build <file.cufe>'.
    '-o' is not a flag build takes. Run 'cufet --help' for the flags each command has.
  ```

  ★ **One place keeps the silence, deliberately:** arguments after a source file (`cufet script.cufe one two`). The language has no way to read them yet, but that is exactly where program arguments would arrive if they are ever added, and refusing now would only have to be un-refused later.

  ⚠ The CLI had **no tests at all** — no test project referenced it — which is why this survived. It has some now, driving the real executable as a subprocess.

- **`Suppress.` was documented but does not parse.** REFERENCE showed the short form; the parser has always required `Suppress the exception.`

- **★ A module's dependency was only checked when the module was defined BEFORE the pull.** The check ran at the pull, so it could only see modules already checked. Flip the two and the identical program passed checking and died at run time — advising `Define math as <value>` for something you pull. Verification is deferred to the end of checking now, when every module's needs are known, with the names visible at each pull SNAPSHOT so a later `Define` cannot retroactively satisfy a dependency the pull needed earlier. Neither path had a test; both do now.

- **A top-level closure could not see the local it captured.** A lambda inside a function took its whole enclosing scope; a lambda at the top level took only functions and constants and left ordinary locals "to the capture machinery" — which meant to the deferral above. So the checker never saw the very name the closure captured, in a program as plain as `Define f as a function: Return the number of nums. Done.` sitting beside its `nums`. A closure captures what is lexically in scope; that is what makes it a closure rather than a lookup. Both nesting levels take the whole scope now.

- **`x is not void` kept its narrowing across a bury — a live backend divergence.** A burying body is cut into blocks at each `bury`, and an arm's condition is carried into its block as a guard so the narrowing survives the cut. Only `x is a <type>` was recognized as narrowing; `x is not void` — the other narrowing form, which both front ends already treat as one — was not. So the arm's block ran with the name back at the `voidable T` its slot holds:

  ```
  Define value as unbury inner.
  If value is not void:
      If value is greater than 12:      ← compiler: "Binary operator 'Gt' on a 'voidable number'"
  ```

  The interpreter narrows by **value** and ran the program correctly; the compiler refused it, or in the `bury value + 1` shape emitted C that gcc rejected. No `For each` involved — the shape is the hand-written drain and was already broken. Found while building the loop above, which walks straight into it.

  ⚠ Worth the note for its shape: a front-end rewrite that drops a guard surfaces as a **backend divergence**, and only the compiler can see it. An interpreter-side test of this cannot go red, so the regression test lives in the pipeline oracle suite.

- **★ A name shadowed at a different type stayed shadowed after the block — the compiler's second divergence of the day, and also older than anything in this release.** The C was right: the inner declaration sits in an inner brace and the outer variable comes back at the closing one. The compiler's type table did not come back with it, so the first read *after* the block reached the outer variable through the inner type's accessor:

  ```
  Define value as 99.
  Repeat:
      Define a shadow value as cast maybe-num on (7).   ← voidable number
      State value.
      Stop.
  Until false.
  State value.                                          ← cvd_0_write(cv_value) on a CufetDec
  ```

  gcc refused the program; the interpreter, whose scopes really do pop, printed `7` then `99`. Found because a stash loop shadows its iterator the way a series loop always has — but no stash is needed to hit it, and `Define a shadow` at a new type was enough.

- **A stash could not be named in a type error.** `FormatTypePlural` had no `StashType` arm, so every message that reached for one said `<unknown>` — including the refusal for looping over a stash, which read *"counter holds `<unknown>`"*. `FormatType` had always had its arm.

- **A generic blank inside a `stash of T` parameter could not be filled in.** `Unify` matches a blank against an argument and had arms for series, voidable, failable, channel, both streams and map — not for a stash. Its catch-all answers "matched", so `stash of thing` matched `stash of number` and bound nothing, and the blank was reported as one *"nothing passed in says what fills it"*. `series of thing` worked throughout, which is what made it read as a rule about blanks rather than a missing case. Generics and coroutines compose now.

- **A stash answered "not region-bearing".** `IsRegionBearing` decides the escape *annotation*, and had no `StashType` arm — so it said `false` where the closure a stash lowers to says `true`. Latent rather than live: the compiler's own closure-escape rule catches the escaping program first, which is now pinned by a test so it stays caught. ★ Three type switches in one day were missing the same arm; a stash is a container like any other and wants looking for.

- **A module's missing dependency is caught by the checker, at the pull.** Found by writing a module from outside the prelude for the first time — the bundled books never hit it, because all three are self-contained and use nothing.

  A module resolves names in the block it is USED in, so `geometry` needing `math` is a requirement on whoever pulls it. Forget it and you got three answers to one program: `check` said *No problems found*, the interpreter died pointing at a line INSIDE `geometry`, and the compiler said *"field access on 'number' is not yet supported"* — blaming itself for a scoping mistake. Now:

  ```
  That doesn't work: 'geometry' uses 'math', which isn't pulled here.
    A module's dependencies come from the block it is used in, not the one it is written in.
    Pull them together: 'Pull books on math, and geometry.'
  ```

  Nothing new to declare: the checker records what a module's body reaches for and verifies it at each pull. It also catches the subtler case where a module *resolves* its dependency at its own definition and is then called somewhere that dependency is not live.

- **An unresolved name is a static error where the scope is FINAL.** `State mystery.` used to check clean and fail at run time. It is refused now — at the top level, after a `Done.`, or anywhere nothing can arrive later to define the name.

  ⚠ **A detached body still defers, and that is not laziness.** A method or function resolves names in the scope it is CALLED from, so `math's pi` inside an ordinary object's method is legitimate whenever the caller pulled `math`. Refusing there would break working programs. Doing for every object and free function what is now done for modules — recording needs, checking them at each call site — is the other half, and is not built.

  ★ **What it flushed out is the measurement the *self-verifying docs* item was missing: 54 of the 190 pinned doc blocks are FRAGMENTS, not programs.** They reference names no fence defines (`Increment i by 1.`), so they never ran — they passed `check` only because unresolved names were tolerated. The baseline is re-pinned at 136, which is what is actually true.

- **The compiler stopped blaming itself for a scoping mistake.** `field access on 'number' is not yet supported by the compiler` came from an unresolved name falling back to `number` and then having a member read off it. It says `'square-root' can't be read from a number — it has no such member` now, which points at the program.

## [0.16.0] — 2026-08-20

**Everything pullable is an object.** A book is a module, a rabbit is a module, and a writer's own object is a module on exactly the same terms — there is no privileged builtin category left. Both bundled books are written in Cufet, transcendentals and all; a rabbit is an object defined in one line of it; and all three pass as `module` values by *inheritance*, because nothing in the checker asks which kind arrived.

### Added
- **The whole `math` book is written in Cufet, transcendentals included — and the libm caveat is retired.** Slice 3 of the 0.16.0 arc is complete. `square-root`, `log`, `exp` and `power` are computed on the decimal itself, in `Prelude/math.cufe`; nothing in either bundled book touches a `double` any more, and neither book has a native member left.

  **What that buys, and it is the point of the whole slice:** the two backends no longer share a platform library, they run the *same algorithm on the same arithmetic*, so they agree **by construction**. The documented platform-owned caveat — `power` with a fractional exponent differing in its last digit between ucrt and glibc, because .NET's `Math.Pow` *is* the platform's libm — is gone, and the family it made untestable is now asserted (`Book_Math_Power_FormerlyLibmDivergentFamily`).

  - `square-root` is Newton–Raphson, after scaling into `[1, 100)` by **even** powers of ten so the root scales by an exact power of ten. It stops when the iteration stops descending, which is exact and needs no epsilon. Measured: `√2` and `√10` correct in all 28 digits.
  - `log` reduces by powers of ten and then of two, and sums the `atanh` series that converges fastest near 1.
  - **`exp` is a new member** — `math`'s eleventh. `power` needs it, and a math book without the companion to `log` would be an odd thing to ship; it reduces onto a power of two and sums the ordinary series.
  - `power` gives an **exact** answer for a whole-number exponent by repeated squaring — which is also the only path a negative base can take — and `x^0.5` is routed to `square-root`. Everything else is `exp(y · log x)`.
  - **Accuracy, measured rather than claimed:** `square-root` and `exp` came out correctly rounded on every value checked; `log` is within ~2 units in the last place at 28 digits. Whole-number powers are exact, so they are *more* accurate than the double-backed versions they replace. What is guaranteed absolutely is that both backends give the same answer.
  - **The transcendentals return far more precision.** `math's square-root of (2)` was `1.4142135623731` (the double bridge's 15 significant digits) and is now `1.4142135623730950488016887242`. Perfect squares are unchanged.
  - **★ One old answer was not merely imprecise, it was wrong.** `power of (2, 50)` returned `1125899906842620`; the value is `1125899906842624`. A double carries 15 significant digits and that needs 16, so the last one was lost — and a test pinned the wrong number, faithfully recording what the implementation did. Whole-number powers are exact now.
  - **~120 lines of C runtime deleted**: the entire decimal↔double bridge, which existed only to replicate .NET's `DecCalc` conversions bit-for-bit so the two backends could agree about doubles. With no doubles left, there is nothing to agree about.
  - **A book nobody pulls is dropped from the program.** The prelude is prepended to every program, so once the books were written in Cufet a one-line `State "hi".` began carrying all of `math` and `collections` into its emitted C — 20 KB of program against 54 KB of runtime, which is the ratio the runtime split exists to prevent. A layer's members are reachable only through a `Pull`, so a book that is never pulled is dropped whole; that one line is back to 210 bytes. The pull sites are collected by the type checker as it resolves them, so there is no separate AST walk to keep in step.

- **★ `math` is half in Cufet: `floor`, `ceiling`, `round`, and decimal-precise `pi` and `e`.** The start of slice 3 of the 0.16.0 arc. The three rounding members are pure decimal arithmetic in `Prelude/math.cufe` (`x % 1` is the fractional part; halves still round away from zero), with identical outputs to the native copies they delete. The constants are **getters on the book's Cufet layer** — the first layer getters, with the compiler routing `math's pi` to a getter call before any native constant — and they are now correct to 28 fractional digits.

  - **`pi` and `e` print differently.** They were `(decimal)Math.PI` — double-derived, ~15 significant digits; they are now decimal-precise (`3.1415926535897932384626433833`). More digits, all of them right.
  - Still native, deliberately: `square root`, `log` and `power` (the arc's remaining pure-decimal numerics work) and `absolute value` — a **multi-word member name**, which a Cufet method cannot yet carry; how the layer spells multi-word members is an open decision the transcendentals also need.
  - Also fixed on the way: the CLI treats a `.cufe` file inside a `Prelude` directory AS the prelude — its own statements get the prelude's standing and the embedded copy is not prepended on top — so linting the language's own source no longer trips the bundled-book guards it exists to justify.

- **The whole `collections` book is written in Cufet.** Slice 2 of the 0.16.0 arc: `minimum`, `maximum`, `average` and `transpose` moved into `Prelude/collections.cufe` beside `unique`, and their native copies are deleted — the native side of the book now introduces the `matrix` type and nothing else. Behavior is preserved exactly, pinned by the existing tests: first-of-ties for `minimum`/`maximum`, void on an empty series, and the exact-decimal average (one running sum, one division — `average of (0.1, 0.2, 0.3)` is still exactly `0.2`).

  - **The pre-blanks special dispatch path is gone entirely** (`IsCollectionsAggregateCast` and its bespoke inference). It existed because the aggregates' types could not be written before blanks; they can now, so the members are ordinary methods and the checker has one less way to call something. The bespoke educational errors it carried are replaced by the standard argument-type refusals.
  - **A book's Cufet layer checks with the book's own introduced types in scope** — `transpose` constructs a matrix, and `matrix` is otherwise only in scope inside a pull. Scoped to the book's own source: only the prelude can define an object under a book's name.

- **The first book member written in Cufet — `unique` — and the merge machinery every later one rides on.** Slice 1 of the 0.16.0 arc (*everything pullable is an object*; see ROADMAP).

  - **The prelude is real now.** `src/Interpreter/Prelude/collections.cufe` is embedded in the checker and prepended to every program, so both backends meet its definitions as ordinary statements. The hook existed since 0.15.0's generic-method work; this fills it.
  - **A book and its Cufet layer resolve as ONE module, member by member.** The prelude defines `Define object collections with () and module:` under the book's own name; a member the layer defines is ordinary (generic) method dispatch through the pulled binding, and everything it does not define — `transpose`, `minimum`, `maximum`, `average`, the `matrix` type — is still the native book's, through the same name. Half-migrated is a supported state, which is what lets the members move one at a time with the oracle watching.
  - **The native `unique` is deleted in the same change**, on the test-reaches-its-path rule: a shadowed native member would answer identically and prove nothing, so deletion is what makes every existing `unique` test proof that the Cufet path runs. Its pre-blanks special-case typing path (`IsCollectionsAggregateCast`) shrinks to the three numeric aggregates.
  - **A bundled book's name is refused as an object name.** `Define object math …` used to be legal and simply unpullable — the book silently shadowed it at the pull site. It is now refused at the definition with a message that names the book. The wall has no side doors: `a new collections { }` is refused too (**`Pull` is the only constructor** — a book is a scope-thing, and its construction is the bracket), and `unto` may not target a bundled book, which would otherwise splice a writer's member straight onto its Cufet layer.
  - Fixed in passing: the compiler resolved a pulled name against object definitions FIRST while the checker and interpreter tried the books first — a latent three-way divergence that the merge rule replaces with one order everywhere.
  - Fixed in passing, and latent since blanks shipped: **an unused template compiled to broken C.** Templates were stripped from the program only on the instantiation-splice path, so a generic method (or function, or object) that no call ever filled stayed in the emitted program with its blank as an unknown C type. The prelude turned that from an unlikely program into every program — the full suite caught it within seconds of the prelude landing — and templates are now dropped unconditionally at the end of the check.
  - Fixed in passing, same class: **a filling by a structural type emitted an illegal C name.** `unique of record (age: number, name: text)` is a fine member name — deliberately un-typeable by a writer, which is what makes it collision-proof — but the C-identifier mangler only flattened hyphens and spaces, so the parentheses and colons reached gcc. Exotic characters now flatten with a stable FNV-1a hash appended, so two different shapes can never collide into one symbol.
  - Fixed in passing, in the tests: **24 test helpers executed the program they PARSED, not the program `Check` returned.** The gap was recorded when stashes made Check return a program ("a helper that runs `parsed` instead silently tests nothing") and each new lowering got its own corrected helper — the old ones were left because unlowered stashes refuse loudly. The prelude is the first thing they miss silently, so five `unique` tests failed the moment it landed; every helper now runs the returned program.

- **A METHOD can leave a blank, so a book can be written in Cufet.** A module's members are methods, so generic free functions were not enough on their own:

  ```
  Define object kit with () and module:
      Bind series of element to unique, given (the series of element xs):
          …
      Done.
  Done.

  Pull kit.
      State cast kit's unique on (a series of number with (1, 2, 2, 3, 1)).   → (1, 2, 3)
      State cast kit's unique on (a series of text with ("a", "b", "a")).     → (a, b)
  Done.
  ```

  Each filling becomes a real member under its filled name and is spliced onto the definition, so both backends emit it as an ordinary method. ⚠ Blanks on methods are detected only once every type NAME is registered — scanning earlier consults a half-built table, and a method taking a type defined further down the file would read as a blank rather than as the type it is.

- **A FUNCTION can leave a blank too.** The signature introduces it, and the call fills it from the arguments:

  ```
  Bind series of element to first-two, given (the series of element xs):
      Define out as a series of element.
      Insert the first of xs into out.
      Insert item 2 of xs into out.
      Return out.
  Done.

  State the number of (cast first-two on (nums)).     ← nums is a series of number
  State the first of (cast first-two on (words)).     ← words is a series of text
  ```

  A function has no slot to declare a blank in the way an object does, so its **signature** does it: a type name that names nothing, appearing at least **twice**. ⚠ Twice is the whole safety argument — a typo mentions its mistake once, so `given (the nubmer n)` stays an unknown type instead of quietly turning the function generic. Every real case uses its blank twice by nature, because the point is that two positions agree. `voidable element` works too, which is `minimum`'s and `maximum`'s shape.

  **This is the language's first real inference**, and it is deliberately the shallowest kind: one structural match per argument, no unification variables, no ordering, no backtracking. A blank either means the same type everywhere it appears or the call is refused by name — *"'pick' can't take both a number and a text for the same blank"*. A blank no argument mentions is refused too, since there is nothing to read it from.

- **A definition can leave a blank — `Define object stack of element`.** The writer names the blank, and `of` marks it: the slot after the type's own name.

  ```
  Define object stack of element with (the series of element items):
      Bind void to push, given (the element value):
          Insert value into one's items.
      Done.
  Done.

  Define counts as a new stack of number { the items a series of number }.
  Define names  as a new stack of text   { the items a series of text }.
  ```

  The use site needed nothing invented — `a stack of number` already reads like `a series of number`. Marking the blank by POSITION rather than by a keyword is what keeps a mistyped type name an error instead of quietly becoming a blank.

  **Filling happens in the front end.** `stack of number` becomes an ordinary definition named for its filling, spliced into the program, and the template is dropped before either backend runs — the same rule that lets no `stash of T` survive. So the interpreter sees an object and the compiler emits a struct, and the topological sort, the deep-copy family and the escape analysis all keep working untouched. Two fillings are two types, each with its own methods and its own element type, which is the point of monomorphizing rather than boxing.

  The filled-in name contains spaces (`stack of number`) deliberately: a writer cannot type one, so it cannot collide with anything they write.

  **More than one blank works**, since the writer names each: `Define object pair of left-thing of right-thing`, written `a pair of number of text`. Naming them is what makes that possible — a single fixed placeholder word could only ever have marked one.

- **A group of type tests narrows to the sub-union.** `x is a A or x is a B` now narrows `x` to `(A or B)` in the branch, and the `Otherwise` eliminates through it to whatever is left:

  ```
  If x is a number or x is a fact:
      Judge x, where it is:            ← no Otherwise needed: text is ruled out
          A number, state "n".
          A fact, state "f".
      Done.
  Done.
  Otherwise:
      State the length of x.           ← x is a text here
  Done.
  ```

  Every operand must be a positive test on the same name; a mixed disjunction narrows nothing. The two front ends keep the answer in different shapes and have to agree: the checker narrows to the sub-union type, while the compiler keeps a **set of indices** into the representation union — a sub-union's own case order need not match the subject's, so substituting a narrower type there would make every emitted member access index the wrong case.

- **A `bury` inside a judgment arm**, grouped arms and `Otherwise` included:

  ```
  Bind number to sizes, given (the rabbit helper, the series of (number or text) items):
      For each thing in items, repeat:
          Judge thing, where it is:
              A number, have helper bury it + 100.
              A text, have helper bury the length of it.
          Done.
      Done.
  Done.
  ```

  An arm carries two things across a resumption where an `If` arm carries one. The narrowing is a guard, as it already was for `If`. The **binding** is what made this different — `it` is not a condition that can be restated — so `it` becomes an ordinary local: it earns a hoisting slot, the subject is evaluated once, and every re-entry restores `it` from its slot rather than re-evaluating a subject that may have moved on.

  A **grouped** arm states itself as a disjunction, and an `Otherwise` names whichever cases the arms left — so both rest on the narrowing above rather than on anything stash-specific.

  Two shapes are refused. A judgment on a **non-union** subject cannot have a burying `Otherwise`, because the leftover cases have to be named and only a closed union lists them. And a **nested** `Judge` rebinds `it` at a narrower type, which the existing one-name-one-type rule for burying bodies already refuses — bind the inner subject to a name of its own.

- **A function-valued object field.** `the number function twice given (a number)` now writes in an object or record-shape header, on both backends:

  ```
  Define object box with (the number function twice given (a number), the void function log).

  Define b as a new box {
      the twice a function given (the number x): Return x * 2. Done,
      the log   a function: State "logged". Done
  }.

  Define t as the twice of b.
  State cast t on (6).
  ```

  The emitter already handled this — a `stash of T` field, which shipped earlier, normalizes to the same `FunctionType` — so the missing half was purely the parser. The postfix `function` is not part of `ParseTypeAnnotation` (a bare `void` is not a type), so each position that admits a function type consumes it itself, and the field header was the one that never did. The field NAME sits between `function` and `given (…)`, the same order a function-typed parameter uses, so the type cannot be completed before the name is read. `void` is accepted there only as a return type.

- **Modules — a writer's own object can be `Pull`ed.** A module is an object that says it is one, and `Pull` brings it into scope. A book is a module that ships with the language; there is no privileged category any more.

  ```
  Define object greeting-kit with () and module:
      Bind text to greet, given (the text who):
          Return "hello, " joined to who.
      Done.
  Done.

  Pull greeting-kit.
      State cast greeting-kit's greet on ("world").
  Done.
  ```

  **It is not new syntax.** `Pull a rabbit.` was always `Pull <name>`, and articles are noise, so `Pull greeting-kit.`, `Pull a greeting-kit.` and `Pull greeting-kit as kit.` are one form. What changed is that the name no longer has to be one the language shipped. `Pull a book on <name>` stays for the bundled three, whose names read badly without the noun.

  `module` is a **marker interface** — it requires no methods, only the claim, so that being pullable is something an author declares rather than something every object accidentally has. An object that does not conform is refused at the pull site, and the message names the fix. No requirement will be added to it until a real one arises; a contract is the hardest thing to loosen once things depend on it.

  Pulling **instantiates**, matching `Pull a rabbit as den.`, which keeps a book's singleton-ness a property of books rather than of the mechanism. A module with fields is refused — a pull site has nowhere to put their values.

  **The bundled books answer to the same form** — `Pull math.`, `Pull collections as c.` — which is what makes "a book is a module" a fact rather than a turn of phrase. One question is asked of everything at the pull site: *is this a module?* A book conforms by CONSTRUCTION (its members are native, so there is no `Define object` to carry an `and module` clause); a writer's object conforms by DECLARATION. That is a difference in how a conformer is built, not in what the contract asks.

  ⚠ **Rabbits are not a conformer yet.** `Pull a rabbit` still travels its own branch, because a rabbit is not an object — which is the next piece, and the one that puts `bury` and `unbury` where they belong.

- * Stashes — `Bury` and `unbury`.** A function can stop in the middle of what it is doing, hand one value out, and pick up from that exact line when someone asks for the next one.

  ```
  Bind number to counting-up, given (the number first-value):
      Define next as first-value.
      Repeat:
          Bury next.
          The next becomes next + 1.
      Until false.
  Done.

  Define counter as cast counting-up on (3).
  State unbury counter.       // 3
  State unbury counter.       // 4
  ```

  **Two words and a type name, and nothing marks the declaration.** A function becomes stash-producing by *containing* a `bury`, exactly as a body containing `return a failure` makes it fallible; `cast` still means invoke, and its result type becomes `stash of T`. `unbury s` gives back `voidable T`, so a spent stash reports itself as void and there is no second way to ask.

  A stash is not a collection. A series *has* its items; a stash *produces* them, one resumption at a time, and cannot be counted, indexed or re-read — which is what lets `counting-up` above be endless without being a mistake.

  `If`, `While`, `Repeat until`, `For each` over a series, `Stop` and `Skip` all work inside a burying body: it is rewritten into a state machine whose step number is the program counter, and every local that outlives a resumption is stored beside it. Loop counters, iterators and part-built series all survive.

  **A stash is a VALUE, not a special form.** It goes wherever a value goes — a local, a parameter, an element of a series — and that is what lets one stash *delegate* to another:

  ```
  Bind void to take-three, given (the stash of number source, the text label): … Done.

  Define many as a series of stash of number.
  Insert (cast counting-up on (1)) into many.
  ```

  No vtable is implied, because a stash lowers to a **closure** — two pointers, one uniform shape, so every `stash of T` is the same size. The front end keeps `stash of T` and its closure type as distinct spellings (it is what makes an error say "stash of number", and what stops a stash being `cast` directly rather than unburied) and substitutes one for the other on the way out, so no `StashType` reaches either backend.

  ⚠ **Not yet:** a `stash of T` as an object FIELD interprets but does not compile — the generated C declares object structs before closure structs and the two can refer to each other, so it needs forward declarations that are not emitted. And a bury inside a judgment, a `Try`, a rabbit block, a for-each over a map, or an `If` that tests a type is refused at check time, with a message saying which and why: each carries something — a narrowing, a handler, a region — that a step number cannot restore, and a refusal both backends share is the only answer the no-divergence rule allows.

  The naming is Turing's: the ACE design used *bury* and *unbury* for subroutine linkage.

- **★ An interface can supply a DEFAULT method** — most of what traits give, with no new keyword and no new construct. `Bind <type> to <name> unto <interface>` was a static error; it now gives every conforming type that method.

  ```
  Bind text to describe unto shape:
      Return "area {(cast area on one) converted to text}".
  Done.
  ```

  A conformer that writes no `describe` still has one. Inside a default, `one` is the *conforming object* — so a default reaches that type's own fields, and specializes per conformer.

  **A default satisfies conformance**, so an interface's method list is what a conformer ends up with rather than what it must write. A type's own method beats the default, whether nested, `unto`, or promoted through an embedded type. Two interfaces supplying the same defaulted name to one type is refused unless that type writes its own. Interfaces still do not conform to interfaces.

  Monomorphization is untouched: the defaults are expanded into ordinary per-conformer methods in the parser, so the type checker, interpreter and code generator never learn the feature exists — no vtable, no type tag, nothing relaxed.

### Changed
- **The arc's finish line: a writer's object, a rabbit and a book are all `module` VALUES.** `given (the module m)` accepts all three on identical terms, on both backends — and they pass by **inheritance**, not by any decision made about them. A module is an object, an object is first class, so a module is first class. Nothing in the checker asks which *kind* of module arrived, which is the whole of what this arc was for.

  A book reaching that point took one change with a long run-up: **a pulled book binds at its Cufet layer** — an ordinary object — rather than at `BookType`. That is only honest because slices 1–3 moved every book member into Cufet first, so the layer *is* the book; a `BookType` is not an object, so conformance had nothing to inherit from. `chance` gained a layer of its own (`Prelude/chance.cufe`, carrying nothing, because its whole surface is syntax rather than members) so that no book is left outside the rule.

  ⚠ One thing this quietly fixed: `IsChancePulled` looked for a `BookType` in scope, so once the layer was what got bound it found nothing and every `a random number` would have refused itself. It asks by name over either shape now.

- **★ A writer's own module reaches inside a function written in its pull, as a book always could.** A pulled module is a lexical *capability*, not a local — it is in scope for everything written in that block. Both backends decided that by asking "is this a book", so a book survived into a detached body and a writer's module was dropped: interpreted it failed with *'kit' isn't defined*, and the checker refused it before anyone noticed the backends disagreed.

  They ask whether the binding came from a `Pull` now, which is what was meant all along. The asymmetry had been invisible because the only modules anyone wrote were bundled books.

- **A rabbit is an object, defined in Cufet — and a rabbit now passes as a `module` value.** Slice 4 of the 0.16.0 arc, which carried slice 5's headline with it: `given (the module m)` accepts a rabbit, a book, and a writer's own object on identical terms, on both backends. That was never a separate decision — a module is an object, an object is first class, so a module is first class **by inheritance**, and making the rabbit an object is what let the inheritance happen.

  Its definition lives in `Prelude/rabbit.cufe` and is one line: `Define object rabbit with () and module.` That became possible only once `rabbit` stopped being a reserved word, and it is deliberately contentless — a rabbit has no fields, and its verbs are the language's floor rather than methods with Cufet bodies. `bury` suspends the function around it, which is a rewrite of that function rather than a call, so the compiler provides it exactly as it provides `If`; when the compiler is itself written in Cufet, that provision moves with it.

  - **`given (the rabbit r)` needs no special case anywhere.** `rabbit` is an identifier naming an object type, so it resolves down the same path as `person` or `stack of number` — the parser arm that produced a marker type is deleted rather than rerouted.
  - **`State hopper.` prints `rabbit()`**, not `<rabbit hopper>`. It used to print its *binding's* name, which nothing else in the language does — `Define x as 5. State x.` prints `5`, not `x`.
  - **Four ways to get a rabbit without its region are refused**: `a new rabbit { }`, redefining the name, `unto rabbit`, and `Pull a book on rabbit.` **`Pull` is the only constructor**, and for a rabbit that is load-bearing rather than tidy — pulling is what opens the region, so any other route hands back a rabbit standing on no ground.
  - The compiler binds a rabbit as the ordinary object struct the prelude already makes it declare. That is also what unblocked passing one to an interface parameter: monomorphization specializes on a concrete object type, and a marker type was not one.

- **`book` and `books` are no longer reserved words either.** `For each book in books, repeat:` is a line this language could not write — in a program about a library, which is the first thing anyone would try. Both words are ordinary identifiers now, and a writer may even define a module named `book` and pull it with `Pull book.`

  They appear in exactly **one** spelling, `Pull a book on <name>.`, and a word spent on a single construct is a name every writer loses forever. The `on` is what makes them decidable without reserving anything: `Pull a book on math.` and `Pull book.` differ in their *second* token, so one look settles which is meant. Both book spellings still read exactly as before.

  ⚠ The two book branches had to move **ahead of** the general `Pull <module>` form in the parser. That branch is gated on an identifier, and `book` is one now — it would otherwise swallow the word as a module's name and then meet `on` where it wanted a `.`

- **`rabbit` is no longer a reserved word.** It is a module's *name*, and no other module's name is reserved — `math`, `collections` and `chance` are ordinary identifiers and always were. What the books reserve is grammar (`book`, `books`, `on`), never identity; the rabbit was the one module whose own name was a keyword, and that was the last thing making it a privileged builtin rather than a module that ships in the box.

  `Pull rabbit.` now works, so the general form `Pull <name> [as <alias>]` reaches a rabbit on exactly the terms it reaches a book or a writer's own module. A writer may also use `rabbit` for their own names.

  ⚠ **Nothing else changed**: the word is still recognized where the parser needs it — pulling a rabbit opens a region, and `Have rabbit …` addresses the enclosing one — but *recognizing a name is not reserving a word*. The whole suite passed unchanged, which is the proof.

- **★ A rabbit is never compared.** `hopper is grace` used to type-check, interpret to `false`, and emit C that gcc rejected. It is refused now, in the shared front end so both backends refuse alike — including `hopper is hopper`, since the refusal is about what a rabbit *is* rather than about which two you named.

  A rabbit denotes a region with a lifetime of its own, not a value that can match another. Refusing makes no claim and can become an answer the day something needs to tell rabbits apart; answering could not be taken back.

- **`math`'s two multi-word members are hyphenated — `square-root` and `absolute-value`.** `math's square root of (144)` is now `math's square-root of (144)`.

  The decision behind it is not about spelling. A book could name a member something a writer **cannot** name a member on their own module, because an identifier holds no spaces — one more way a bundled book was a privileged category, which is exactly what the 0.16.0 arc exists to delete. Hyphenated compounds are also what every multi-word name in Cufet already looks like (`add-edge`, `grand-total`, `parse-factor`, `how-many`); `square root` was the outlier.

  Three things fall out of it, and they are the reason it was worth doing:

  - **`absolute-value` is written in Cufet now**, since it is finally spellable. The whole of `math` is Cufet except `square-root`, `log` and `power` — the three double-backed transcendentals, which are the arc's remaining numerics work.
  - **The parser stopped guessing.** A possessive member name is ONE token again. It used to accumulate consecutive identifiers after `'s` — a greedy lookahead that existed solely to spell those two names, and that decided how much to swallow by scanning ahead. It is the same family as the `IsNamedAccessPattern` fragility the roadmap tracks, removed rather than bounded.
  - **~25 lines of dead C runtime are gone.** `cufet_math_floor`, `_ceiling`, `_round` and `_abs` had no call site left once those members became Cufet; they were still being emitted. The math runtime is now just the decimal↔double bridge the three transcendentals need.

  Sweeping the docs for the rename also turned up a sample that had **never** been valid — GRAMMAR showed `Define r as the square-root of 16.`, with no possessive, which is not how a book member is reached. Corrected, and the doc-block baseline regenerated: it now pins **190** samples, up from 186, the rest being blocks that had been checking clean since the generics docs landed without ever being recorded.

- **★ Compiled programs are optimized.** `build` passes `-O2`. Until now it passed no `-O` flag at all, so "compiles to a native binary" was delivering an unoptimized one.

  **Always on, with no opt-out** — the Go answer rather than the Rust one. There is no debug build and no `--release`, because the common failure of the opt-in design is someone benchmarking the default build, getting a bad number, and concluding the language is slow. Nothing is lost by having no flag: `emit-c` already hands over the source, and anyone who wants `-O0` — stepping through generated C in a debugger, triaging a suspected miscompilation — needs that source anyway. Measured cost to the test suite: 17 seconds.

  ⚠ `-O2` is what turns latent undefined behavior into a wrong answer, so it ships with sanitizer coverage rather than on its own:

  - The sanitized test harness now compiles with `-fsanitize=address,undefined` and `-fno-sanitize-recover=undefined`, so a UBSan finding **aborts** instead of printing to stderr and letting a stdout-comparing test pass.
  - **Every example now runs under ASan + UBSan + LeakSanitizer on Linux**, as part of the oracle test that already built and ran them — so it costs no extra compiles. The examples are the only realistic programs the suite has; the other sanitized tests are small and aimed at features somebody already suspected.

  Both were clean on first run (Linux gcc 16.1.1), including the three POSIX-only examples that cannot build under mingw at all.

- **★ The C runtime is its own translation unit, not 950 lines pasted into every file.** `emit-c` now writes three files — your program, plus `cufet-runtime.c` and `cufet-runtime.h` beside it — and they still compile anywhere with `gcc out.c cufet-runtime.c -o program`.

  The point is readability and a missing rule, in that order. Emitted C was measured at **79% runtime for a typical example and 98.9% for a small one** (`fibonacci`: 578 bytes of program in a 51 KB file); `huffmancoding` went from 72 KB to 22 KB. And because a single file had to define every runtime symbol above its first use, the emitter carried an ordering rule per block — the direct cause of three "symbol emitted above its own declaration" defects in one session, each fixed by moving code rather than by fixing a rule. The fixed runtime is now emitted before anything generated, unconditionally, and that class is gone.

  `build` compiles the runtime once and caches the object under the user cache directory (`CUFET_CACHE_DIR` overrides; keyed by the runtime source, the gcc version and the flags, so a compiler upgrade invalidates it). **The cache is never required** — if it cannot be written the runtime is compiled alongside the program, so `gcc` remains the only thing anyone must install. Measured saving is ~150 ms of gcc's ~500 ms; the remaining ~220 ms is link overhead that caching cannot touch.

  Also fixed in passing: `build` wrote its intermediate `<name>.c` beside the source and deleted it afterwards, which destroyed a hand-written `<name>.c` if one existed. It uses a temporary directory now.

### Fixed
- **★ Stating a book printed a C# class name.** `State math.` gave `Cufet.Interpreter.Interpreter+BookValue` interpreted, while the compiler printed `math()` — a divergence and internal vocabulary shown to a reader, in one. `Format` had no arm for a book, so it fell through to `val.ToString()`.

  A module now prints as the object it is, everywhere: `math()`, `greeting-kit()`. There is never anything inside the parentheses, because a module with fields is refused at the pull.

  ⚠ **The same fallthrough leaked `MatrixValue` once before** — there is a comment recording it three lines away. Twice is a pattern: a catch-all that ends in `ToString()` turns every type nobody remembered into a host type name printed at the user.

- **`is` on a rabbit or a function value emitted C that gcc refused.** Both type-checked and ran interpreted, so `Pull a rabbit as hopper. … State hopper is grace.` printed `false` and then would not build — *invalid operands to binary ==*.

  The cause was the shape of the emitter rather than a missing type. Equality sent records, objects and series to `EqCall` and let a **catch-all** handle everything else with `==`, on the assumption that what was left were facts and maps. Anything else the checker permitted arrived at `==` applied to a C struct. `EqCall` even had a correct rabbit arm — nothing reached it, because a direct `is` never went there.

  All equality now goes through `EqCall`, the one place that knows how each type compares, and whose default arm refuses by name. ⚠ **The catch-all was the bug**: it assumed what was left instead of saying it, so every type added since had joined it silently. A type nobody has taught it now fails loudly instead of miscompiling.

- **A bundled book's code could collide with names in the program that used it.** The prelude is prepended to the program, and a method body imports the top-level functions and constants around it — so a book's own local shared a scope with the writer's names. A program declaring `Bind number to total` broke `log`, whose running sum is called `total`, with *'total' is already defined*.

  A book's Cufet layer now imports nothing from the writer's top level, on both backends. That is the rule rather than a renaming: a book is written without sight of the program that pulls it, so nothing in the program should be able to reach inside it. ⚠ The failure was invisible until the books were written in Cufet — native members had no Cufet scope to collide with.

- **A compiled division left its quotient in the wrong form, and it hid behind printing.** `cufet_div` always reduced to scale 28 and never stripped the trailing zeros, so `11 / 10` was carried as `1.1000…0` where .NET leaves `1.1`. Both backends *printed* `1.1` — the formatter strips trailing zeros too — so the difference was invisible until some later operation on that value overflowed at one scale and not the other. Found by exactly that route: `power of (1.1, 3)` worked with a literal and failed with a computed `11 / 10`.

  A quotient is now left in minimal form, matching the oracle. ⚠ **Worth remembering as a shape:** a divergence that the printer normalizes away is invisible to every output-comparing test in the suite, and only becomes visible when it changes whether something *fails*.

- **An object used as a series element brings its own field types.** This interprets and would not compile — no generics involved:

  ```
  Define object holder with (the series of number items).
  Define many as a series of holder.
  State the number of many.
  ```

  `RegisterNestedRecords` recursed into a **record's** field types but had no case for an object, so registering `series of holder` never registered the `series of number` inside it, and the emitted struct referenced an undeclared one. What hid it: the discovery pass registers the inner series whenever the body touches it, which nearly every program does — it takes a field the program never *reads* for the gap to show. Found while probing generic objects, which have that shape.

- **The type-substitution walk no longer chokes on an enum.** Four enums live in the AST's namespace (`ReadForm`, `FileReadForm`, `PathCheckKind`, `OpenMode`), an enum has no constructor, and the walk's rebuild called `GetConstructors().First()` on one — so the type checker threw *"Sequence contains no elements"* instead of checking the program.

  ⚠ Reachable before this release: the walk runs for any program containing a `bury`, so a burying program that also opened a file or read `the input` would have crashed. It survived because those two features were each well covered and never crossed in one test.

- **The `Otherwise` of a negated type test now narrows.** `If x is not a text: … Otherwise: …` reaches its `Otherwise` exactly when x IS a text, and both front ends now say so:

  ```
  Bind void to show, given (the (number or text) v):
      If v is not a text:
          State v + 1.
      Done.
      Otherwise:
          State the length of v.
      Done.
  Done.
  ```

  This had to land in both at once. The checker narrowed a negated test's then-branch only, so the program was rejected before either backend saw it; the compiler's else-arm narrowing additionally required every arm to be un-negated, so fixing the checker alone would have emitted C reading the subject at its full union type. It narrows for a **lone** arm only — with several arms, reaching the else no longer implies this test was the one that failed.

- **Burying is commanded: `Have <rabbit> bury <value>.`** There is no bare `Bury x.` any more. A rabbit is the agent you summon to do memory work, burying *is* memory work, so a rabbit does it and a burying function takes one as a parameter.

  ```
  Bind number to counting-up, given (the rabbit helper, the number first-value):
      Define next as first-value.
      Repeat:
          Have helper bury next.
          The next becomes next + 1.
      Until false.
  Done.

  Pull a rabbit as den.
      Define counter as cast counting-up on (den, 3).
      State unbury counter.       // 3
  Done.
  ```

  **The point is where the ownership lives.** A stash's state has to sit in some region, and it always did — the region simply happened to be whichever one was current. Now the agent that owns it is named at the call site, so "this stash belongs to that rabbit and dies when it does" is something you can read rather than something you have to know.

  `unbury` does NOT take a rabbit: `unbury s` already names the stash, and the stash knows its own ground. `bury` and `unbury` also do not match in shape — one is a statement, the other an expression (`Define x as unbury s.`) — which is honest about their being different kinds of thing.

  ⚠ The bare `Bury` spelling is kept in the parser for one purpose: to say what to write instead.

- **★ A rabbit is a value the compiler can represent.** `State den.` and `given (the rabbit r)` type-checked and interpreted, and had **no C representation at all** — `RabbitType` appeared once in the whole code generator, in the function that formats type names for error messages. Nothing had noticed, because nothing had ever passed a rabbit anywhere.

  ```
  Bind void to inspect, given (the rabbit r):
      State r.
  Done.

  Pull a rabbit as den.
      Cast inspect on (den).       // <rabbit den>
  Done.
  ```

  The representation matches the interpreter rather than improving on it: a rabbit is its **name and nothing else**, exactly as `RabbitValue` is. Giving it the arena depth was tempting — the compiler identifies regions by depth, and rabbit-scoped pointers will want it — but inventing state the oracle does not have is how two backends drift. It goes in when something reads it.

  Also fixed at the same time: a named rabbit's name was known to the checker and to nothing else, so the pull site now binds it.

- **Tasks and channels compile and run on Windows.** They had been POSIX-only since the concurrency arc shipped, and the recorded reason — "mingw has no pthreads" — was simply not true: **mingw-w64 ships winpthreads**, and the bundled gcc compiles and runs a pthreads program fine.

  What actually blocked it was in our own emitted C. The threading runtime was fenced to `__unix__ || __APPLE__`, so on Windows none of it was emitted while the generator still produced task code referring to `pthread_t`; and that runtime leans on the interrupt landing pad, which existed only in the POSIX branch. Widening the fence and giving the mingw branch a plain `setjmp` pad (behind one `CUFET_SETJMP` macro) was the whole fix.

  Windows keeps its documented interrupt behavior: no POSIX signals, so the pad is never jumped to, `setjmp` returns 0, the body runs, and Ctrl-C stays default-terminate.

  `parallelsum` and `channel-deepcopy` now match the interpreter exactly on Windows; `work-queue` differs only in how work splits across workers, which is the non-determinism already documented for Linux (real threads share out, a cooperative scheduler does not) with identical totals. All three came off the Windows skip list, which now holds only `fork`/`exec` programs — genuinely POSIX, with no mingw equivalent to reach for.

- **★ A rabbit can be given work BY NAME.** `Have den start a task as job: … Done.` — previously only the bare `rabbit` keyword was accepted, which made `Pull a rabbit as den.` half-wired: the name bound a value you could print and pass, but not the one form that actually takes a rabbit.

  A rabbit is an agent you summon and hand a job to, so naming one where you give it work is what the name is for. The keyword still means "the enclosing one" and the two forms mix freely.

  ⚠ Naming a rabbit pulled further out is refused, and that is a lifetime rule rather than a spelling one: a task is joined by its rabbit's `Done.`, so an outer rabbit's task would have to outlive the block it was written in. That is a real feature and not one to acquire by accident while adding a name.

- **★ `is not a <type>` narrows in the compiled backend.** A divergence in ordinary code, with no stash, module or closure involved:

  ```
  Define things as a series of (number or text) with (1, "two").
  For each thing in things, repeat:
      If thing is not a text:
          State "number: " joined to (thing converted to text).
      Done.
  Done.
  ```

  The checker narrows that arm, so the program interprets. The compiler did not, so it read `thing` at the full union type and the generated C would not build. A negated test is elimination applied to the *then* branch, which is the mirror of the else-arm narrowing already there — so it now uses the same reachable-case set and the same payload access.

  ⚠ The `Otherwise` of a negated test still does not narrow, and that one is a FRONT-END asymmetry: the checker narrows `is not a <type>` in the then-branch only, so such a program is rejected before either backend sees it.

- **★ A `Bury` inside a type test keeps its narrowing.** `If thing is a text: Bury thing. Done.` inside a burying function was refused; it now works on both backends.

  Splitting an `If` arm into its own resumable block left the narrowing behind — the block resumed with the subject back at its declared union type, and the generated C would not build. Each block now records the conditions it was entered under and **re-tests them on entry**. That is not a real branch: every hoisted local is restored from its slot first, so the subject holds exactly what it held when the arm was chosen and the condition gives exactly the answer it gave then. It is a restatement for the type checker and the code generator, not a decision.

  The `Otherwise` of a type test works too, guarded by the negated test — which is only possible because of the compiler fix above. It was refused until that landed, and then lifted with **no stash-specific code at all**: a refusal whose stated reason lives in another component is one that disappears when that component is fixed.

- **★ A closure — and so a stash — can be an object FIELD.** It interpreted correctly and refused to compile, with gcc reporting `unknown type name 'cfn_0'` under a "this is a bug in the Cufet compiler" banner.

  The cause was emission ORDER, not representation. Object structs were written in one phase and closure structs in a later one, so an object holding a closure named a type that did not exist yet. The dependency runs both ways — a closure's parameter may be a record, a record's field may be a closure — so two fixed phases cannot express it, and a forward declaration cannot help either, because a by-value struct member needs a complete type. Closures now take part in the **same topological sort** as records, objects, voidables, failables and unions.

  ⚠ Still not writable: an ordinary function-valued field (`the number function maker`) is rejected by the parser, which is a separate gap from the one fixed here.

- **`check --native` handed the code generator the wrong program.** It ran the generator on the tree as WRITTEN rather than the one that runs, so every correct stash program came back with an internal "a 'bury' reached the code generator untransformed". The linter still reads the original — style advice is about what you wrote — and only the back end gets the lowering.

- **★ `in uppercase` / `in lowercase` are full Unicode on both backends.** `"héllo" in uppercase` was `HÉLLO` interpreted and `HéLLO` compiled — the emitted C cased one byte at a time, so everything outside `A–Z` passed through. This was the last known divergence.

  Both backends now read **one** generated table (`src/Interpreter/CaseTableData.cs`, from `tools/gen-case-table.cs`) rather than casing text twice. Generating the C table from .NET would have made them agree only at generation time, since the interpreter would still ask ICU at run time; sharing the table makes drift impossible instead of detectable, and pins casing to a stated Unicode version rather than to whichever .NET is installed.

  Full coverage rather than a documented subset: the mapping run-length-encodes into 380 runs, so carrying all 2,877 mappings is cheaper than any boundary would have been. The table is emitted only into programs that actually case text.

  Note this is *simple* case mapping, and strictly 1:1 — `ß` stays `ß`, the `ﬁ` ligature stays whole, and invariant rules leave the Turkish pair `ı`/`İ` alone rather than picking a locale.

## [0.15.0] — 2026-08-12
### Added
- **★ A bits value's width is data.** Read it with `the width of p`; state one with `<value> at <n> bits`.

  ```
  State the width of 0x0F.        → 8
  State 0b0 at 3 bits.            → 0b000
  State 0b101 at 8 bits.          → 0b00000101
  ```

  A width was always carried — it drives the leading zeros when a value prints — but nothing could read it, and it was only ever raised to fit the value, so `0b0 shifted left by 2` stayed `0b0`. Widening always works; narrowing is refused when it would drop a set bit, at check time when both the value and the width are literal and at run time otherwise.

  **No new reserved words.** `the width of p` already parsed as a named-field access and is resolved in the type checker, so `width` is still a legal field name; `at` and `bits` are matched by lexeme in that position, as `item at (r, c)` already is.

- **★ `Increment` / `Decrement` — self-referential arithmetic that names the target once.**

  ```
  Increment i by 1.
  Decrement remaining by 1.
  Increment one's tally by 3.
  Increment total by item at (rr, cc) of board.
  ```

  35% of the `becomes` statements in `examples/` were `X becomes X + …`, which is where a typo hides. Pure parser sugar for `X becomes X + <amount>`, so no backend changed. The amount is any expression; the target must be a plain name or a possessive chain, since the desugaring names it twice. Numeric only — growing a series is `Insert`. 41 statements in `examples/` now use it.

  Not `Increase`/`Decrease`: every keyword is barred from being an identifier, and `increase` is an everyday noun of the kind that already costs users names.

- **★ Inline forms for every block construct — one rule.** A **comma** takes one thing; a **colon** takes a block closed by `Done.` `If` and `Judge` already worked this way; functions, getters, setters, constructors, operator overloads, destructors and loops now do too.

  ```
  Bind number to double, given (the number amount), amount * 2.
  Get area as number, one's radius * one's radius * 3.
  Set radius given (the number r), one's radius becomes r.
  For each n in items, State n.
  ```

  A body that returns a value takes an **expression**, with `Return` implicit; a void body takes a **statement**. Loops are separated by `repeat:` rather than the comma, which their header already uses. `Try`, `Pull a rabbit` and lambdas are outside the rule — a lambda sits in argument lists where the comma is already the separator.

  An inline body parses to an ordinary one-statement body, so the AST, both backends and every existing program are unaffected.

- **★ Shared constants — a top-level `permanently` binding is visible inside any function or method.**

  ```
  Define max-retries as 3 permanently.
  Bind number to budget:
      Return max-retries * 2.       ← an error before this
  Done.
  ```

  **The rule was broader than its own justification.** Top-level functions could not see top-level data, to keep data flow explicit and prevent hidden mutation — the error message said so. But a `permanently` binding **cannot be mutated**, so none of that reasoning applied to it. Only the immutable half comes back; an ordinary top-level binding is still refused, because that is the hidden global mutable state the rule exists to prevent.

  This is what `static` would have been, minus the part worth refusing. Static *methods* already exist as top-level functions and static *factories* as named constructors; only shared data was missing, and only its immutable half should return.

  **Every detached body reads them, not just top-level functions** — methods, getters, setters, destructors, operator overloads and pipe stages all leave the top-level scope in exactly the way a function does, so they all see exactly what a function sees. Each backend now states that rule in one place rather than at each body kind: `TypeChecker.ImportTopLevelVisible` decides what is legal, `Interpreter.ImportTopLevelVisible` keeps the runtime in step, and `CodeGenerator.SeedSharedConstantTypes` gives the C generator the constant's type. A lambda literal is deliberately excluded — it *captures* its enclosing scope, so nothing is hidden from it in the first place.

  **The mutable half is now refused by the checker in those bodies too.** It was hidden but unresolved, and an unresolved name infers to nothing, so a method reading top-level data passed `check` in silence and failed later — at run time interpreted, at `gcc` compiled, with the compiler blaming itself for a program that was simply invalid.

  **Compiled, a shared constant is a file-scope global assigned at the top of `main`** — not a local of `main`, which no function could see. Declared rather than initialized in place because a Cufet initializer is not a C constant expression (a number is built by `cufet_dec_lit`), and assigning at the top of `main` is safe since nothing can call a function before `main` starts. The compiler identifies them **by reference, not by name**, so a `permanently` local deeper in the program may share a name and stays a local. Their *types* are registered before any body is emitted, since bodies emit before `main`: without that a text constant fell back to number and `State greeting` emitted `cufet_print_number` on a `const char*`.

  Pairs with read-only fields below — both are `permanently` earning its keep.

- **★ Read-only fields — `permanently` on an object field.**

  ```
  Define object user with (the text id permanently, the text name).
  Define alice as a new user { the id "u-1", the name "Alice" }.
  The alice's id becomes "u-2".        ← refused
  ```

  Set when the object is made, never written after. **Nothing else in the language expressed that invariant.** A setter cannot: setters are infallible and transform-only, so one guarding an id could only ignore a bad write, never reject it — which is worse than no protection, because it looks like protection.

  It reuses a word rather than importing one. `permanently` already fixes a binding and is already documented as shallow — it fixes the binding, not the contents — and a field carries the same rule, so there is no `readonly` or `final` to learn.

  The refusal covers every route into the field, each of which would otherwise have been a silent way around it:
  - **From inside the type's own method** — `one's id becomes …`, the write its author is most likely to reach for.
  - **Through an embed.** A promoted field belongs to the embedded type while the write goes through the outer object, whose own permanent set says nothing about it. Checking only the outer type would have made embedding a laundering route.
  - **Through a setter.** Checked *before* the setter branch, so declaring a setter cannot turn a permanent field back into a mutable one.

  Pairs with the conditional expression above: `a new account { the fee 0 when member is true, otherwise 25 }` — `when` supplies the value and `permanently` fixes it. Before both landed there was no way to choose a permanent field's value at all.

  Carried as a **name-keyed set** beside `NamedFields` rather than folded into that tuple, which is read in ~98 places across 14 files; a name set cannot fall out of step with the field list the way a parallel positional list could. Four separate places rebuild `ObjectType` and all four forward it — dropping any one loses the feature silently.

- **★ A conditional expression — `<value> when <condition>, otherwise <value>`.**

  ```
  Define label as "item" when count is 1, otherwise "items".
  Define fee as 0 when member is true, otherwise 25 permanently.
  ```

  **This closes a hole rather than adding a second spelling.** A value depending on a condition previously had to be declared and then mutated — `Define label as "items".` followed by `If count is 1, the label becomes "item".` — which forces a **mutable** binding. So a `permanently` binding could not be conditionally initialized **at all**: immutability was unavailable at exactly the point a value depends on a condition. Nothing else in the language does this job.

  `when` is the only new reserved word; `otherwise` already was one, and the comma before it is what `If x is 1, state "one".` already does.

  - **Exactly one arm evaluates**, on both backends — a C ternary compiled, a single `Evaluate` interpreted. A call or a `State` in the untaken arm does not happen, tested with the effect on each side in turn.
  - **`, otherwise` is mandatory, and that is what removes the ambiguity.** A comma inside an argument or element list cannot be confused with the conditional's, because a half-written `f(x when c, y)` has no valid reading as two arguments — it is an unfinished conditional and says so. No lookahead, no backtracking. So `("small" when n is 1, otherwise "big", "fixed")` is deterministically two elements. Legal, and left legal: it reads worse than naming the value first, but that is a style question, not a grammar one.
  - **Binds loosest of everything**, including `but void is` and `but on failure`, so it always chooses between two whole values.
  - **Right-associative**, so `a when p, otherwise b when q, otherwise c` is a fallback ladder.
  - **The arms may differ in type**, giving their union — the same inference `a catalog with (1, "two")` already performs. Refusing here would have made the conditional narrower than the collection literal beside it, and would have reopened the hole for every pair of arms that did not happen to match. Strictness stays available through the existing annotation: `Define the number fee as 0 when member is true, otherwise 25.`

- **★ Two tests for gaps found by the first mutation run measured against the WHOLE suite.** Mutation sampling had only ever run on Windows, where the 73 pthread tests do not exist, so every previous score was taken against 87% of the suite. Run on Linux — same method, same fixed seed, 20 mutants — it caught **13 of 18** (two more did not compile and are discarded, since a fault the compiler rejects is not one the suite could have caught).

  Four survived. Two are **equivalent mutants**, catchable by nothing: `power > 28` → `>= 28` assigns 28 to an `int` already holding 28, and `ValuesEqual`'s null guard is unreachable — a probe that threw on that line ran all 1947 tests without firing. Discounting those, **13/16**.

  The other two were real, and both hid the same way — **the code was emitted but never called**:
  - `cufet_parse_number`'s overflow guard, `coef > max96`, where `max96` is 2⁹⁶−1. Nothing converted text at either side of the decimal maximum, so the boundary could move by one digit of magnitude and stay green. Moving it makes the interpreter parse `79228162514264337593543950335` while the compiled binary calls it unparseable — a divergence `check --native` reports nothing about.
  - `EqCall`'s `FunctionType` arm, which compares a function value's `fn` and `env` pointers. `Closure_SeriesOfFunctions` builds a series of functions and its own comment says function equality was "added for the series" — but it only ever *casts* an element, never compares the series, so the arm was emitted and never reached. Comparing two series built from the same functions is what reaches it.

  Both verified by reintroducing the mutation and watching the new test fail.

- **The mutation harness runs on Linux.** Process-group kill (`setsid` + `killpg`) rather than `taskkill /T /F`, an ext4 workspace under `$HOME` rather than the 9p mount, and a **baseline gate**: all three tiers must pass on the unmutated copy before anything is scored, because a suite that is red for an unrelated reason scores every mutant as caught and reports a perfect number that means nothing. It still mutates a COPY; the live repo is only ever read.

  One mutant **HUNG** rather than being caught: making `void is void` return false wedges the interpreter suite instead of failing it. That is its own verdict — not caught, since nothing reports, but not silent either. In CI it looks like a hang, not a failure.

### Changed
- **★ `Add <x> to <series>` is now `Insert <x> into <series>`.** There is no alias.

  ```
  Insert 100 into scores.
  Insert 100 into the start of scores.
  Insert 100 after the second item of scores.
  ```

  `Add 1 to tally.` read as arithmetic when the elements were numbers, and `insert` is the verb that actually covers all four positional forms. `into` rather than `to` because `in` is an expression operator (`in uppercase`) — with `in` as the separator, `Insert word in uppercase in words.` would have no readable boundary. `add` is a free identifier again; `insert` and `into` are now reserved.

### Fixed
- **A top-level `Define`d lambda could not be called from a function or a method when compiled** — `'doubler': unresolved call`, while the interpreter ran it. It was emitted as a local of `main`, so no other function could reach it. Now hoisted to file scope like a shared constant. Aliases (`Define f as doubler.`) too.

- **A shared constant of series or map type did not compile at all** — its declaration named a generated C type and was emitted above that type's definition. Scalars were unaffected, which is why it went unnoticed.

- **One program, three answers: a top-level function reading top-level data.** The rule — top level functions see other functions but not top-level data — lived only in the **interpreter**, and only at **run time**. So:

  | | |
  |---|---|
  | `cufet check` | "No problems found" |
  | interpreted | refused, with a good teaching message |
  | compiled | `cv_max_retries` undeclared → **"★ This is a bug in the Cufet compiler, not in your program."** |

  The compiled message is the worst part. It is *technically* true — the compiler should not have emitted that C — but it sends the reader hunting for a defect in Cufet when their program was invalid and three tools failed to say so.

  It hid because isolating the scope was silent: the checker removes top-level data from a top-level function's scope, and an unresolved name **infers to null rather than erroring**, so the check passed with nothing to report.

  Fixed by recording which names the isolation removed and refusing a reference to one **at check time**, with the interpreter's original wording — which was already the clearest thing about this. Both backends run the checker, so they now refuse identically and `check` regains its contract of catching what will not run.

  A genuinely undefined name is deliberately left alone: it still infers to null and is reported by the interpreter, because "never defined anywhere" is a different case from "deliberately hidden from this scope". `GenuineUndefined_GivesPlainError` stays on the runtime path to prove the new refusal is specific rather than catching every unresolvable name.

  Groundwork for shared constants, which is now just relaxing this one static rule for `permanently` bindings.

- **The test suite could hang forever, on both backends, for one reason: "no input supplied" silently meant "inherit whatever the host has" instead of "EOF".** Found by running the suite interactively through `wsl.exe`, which is the only launch that hands it a live pipe — a pipe nobody writes to and nobody closes. Measured: **2h15m** with a single compiled binary parked in `pipe_read` having used zero CPU, the whole run stopped behind it.

  It could not appear on Windows, where the inherited handle gives EOF. It could not appear in CI or under the mutation harness, both of which redirect from `/dev/null`. Only a real terminal exposed it, which is why a green CI and a green local run had both been true for months.

  The same mistake existed once per backend, reached by different mechanisms:
  - **Compiled** — six places start a compiled binary, each with its own hand-rolled `ProcessStartInfo`, and five did not redirect stdin, so the child inherited the test host's. All six now redirect and close it; the close is what turns a read into EOF.
  - **Interpreted** — `Interpreter`'s constructor does `_in = input ?? Console.In`, which is correct for the CLI and wrong for a test, and ~30 helpers build an interpreter with no reader. Fixed **once**, with a `[ModuleInitializer]` per test assembly setting `Console.SetIn( TextReader.Null)`, rather than at 30 call sites — so a helper written tomorrow inherits it.

- **A guard so launcher number seven cannot forget.** `EveryCompiledBinaryLauncher_ClosesStdin` fails when a `new ProcessStartInfo(binPath)` appears without redirecting and closing stdin, and names the file and line. Verified by reverting one launcher. Patching five of six by hand is the same shape as the arm-record walk bug — one rule, N copies, one forgotten, silent when wrong — so it gets the same treatment.

---

## [0.14.0] — 2026-08-09

0.13.0 made Cufet account for every case. **0.14.0 makes the two backends prove they agree.** Every example is now an oracle test, the whole suite runs on Linux, and the harness that resulted found two places where a compiled program and an interpreted one had been quietly disagreeing. The language gained verbatim text and a writable matrix cell; most of the work went underneath.

### Added
- **Verbatim text — `<<...>>`.** A second spelling for a text literal in which **nothing** is interpreted: no escape sequences, and no interpolation holes.

  ```
  State <<C:\Users\me>>.
  State <<{"name": "x"}>>.
  State <<^\d{3}-\d{4}$>>.
  ```

  `"` and `{` are the two characters a quoted literal cannot hold plainly, and they are exactly what JSON, regular expressions, Windows paths and Cufet samples inside documentation are made of. Inside `<<...>>` both are ordinary characters — a lone `\` is a backslash, and `\q` is two characters rather than the lexer error it is in a quoted literal.

  Nesting is depth-counted over `<<` and `>>`, the way block comments already count `/*` and `*/`, so text containing the delimiters can still be wrapped: `<<a <<b>> c>>` is `a <<b>> c`. It may run across lines. There is **no interpolation** inside it — that is the trade for total literalness, and `joined to` covers what a hole would have done.

  A verbatim literal is a **spelling, not a type**. It lexes to the same token a quoted literal does, so nothing downstream can tell — or needs to tell — which form produced the text, and every text operation works on one unchanged.

- **A line break inside a text literal is one `\n`**, whatever the file is stored as, for `"..."` as well as `<<...>>`. A CRLF source no longer puts a `\r` into the text.

  This is a language rule rather than a lexer convenience. Without it the same program means different things depending on how the working tree was checked out — `the length of` differs, and a comparison against `"a\nb"` succeeds on one machine and fails on another. A language that already makes "a character is a Unicode code point" a rule binding on both backends cannot leave this one to git's autocrlf setting. It matters most for verbatim text, where a multi-line literal is the ordinary way to write one and there is no escape to reach for instead.

  A **lone** `\r` is not a line break on any platform Cufet targets, so one written deliberately is kept as a carriage return.

  ★ **The `exactly` modifier that was planned alongside this is dropped, not deferred.** The two were designed as independent switches — `<<...>>` turning escapes off, `exactly` turning interpolation off — which would have given four combinations. It does not survive contact: with escapes off there is no `\{`, so a form that kept interpolation could express a literal `"` but not a literal `{`, and the flagship case (JSON) is made of both. Restoring it needs a `{{` doubling rule, which puts a meta-sequence back into the one form whose whole promise is that it has none. The remaining cell — escapes on, interpolation off — saves two backslashes over `\{x\}` and costs a reserved word. `exactly` stays available as an ordinary name.

  ⚠ **The one corner:** `<<a>>>` closes at the first `>>`, so text *ending* in `>` needs the quoted form (`"a>"`). Nothing else changes: `a < b` and `a <= b` lex exactly as before, since `<<` was only claimable because two comparisons in a row is not an expression Cufet has.

- **A matrix cell can be written.** `The item at (row, column) of m becomes 7.` — the write half of an accessor that until now could only read:

  ```
  Pull a book on collections.
      Bind void to light, given (the matrix board, the number r, the number c):
          The item at (r, c) of board becomes 1.
      Done.
      Define board as a matrix with 2 by 2 filled with 0.
      Cast light on (board, 2, 1).
      State board.
  Done.
  ```

  A matrix has always been listed among the **reference types**, whose entry reads "element mutations are reflected everywhere" — a promise with no syntax behind it. A matrix you cannot write to is a series of series with worse ergonomics, which is the opposite of why the type exists. A write is visible through every name for that matrix, and a matrix passed to a function is the caller's matrix, so a board can be updated in place.

  Cells hold numbers and nothing else. Out-of-range indices fault with the same message the read gives, on both backends.

- **★ Every example is now an oracle test.** All 20 programs in `examples/` run on both backends under `dotnet test`, and the compiled output must equal the interpreted output exactly. Until now they were checked by hand, once, and trusted thereafter — nothing in the suite ran them.

  They have been the project's most productive bug-finders: two days of ordinary programs turned up a compiler crash, a live divergence, and a type the compiler could not name. Each one is now a permanent regression test on both backends, so writing the next example is also writing the next test — verified by dropping a new file in and watching the count rise with no wiring.

  Directory-enumerated, following the soundness-fixture pattern, and guarded the same way: a corpus check fails if the enumeration ever breaks, since a directory-driven suite that finds nothing still goes green. Examples run with the working directory at the **repository root**, because that is where a reader runs them and `wordfreq.cufe` opens its sample by a root-relative path.

  Five concurrency and subprocess programs cannot be built under mingw (pthreads, `sigaction`, `fork`). They are skipped **with a reason each**, and still held to the shared front end by a second theory — a platform gap never becomes a blind spot in the language.

- **An example can pin its output, not just its agreement.** An `examples/expected/<name>.expected` file makes the harness assert the output matches it exactly. Opt-in — no file, no assertion — and written for `config`, `huffmancoding`, `json`, `sudoku`, `recursivedescent` and `rawtext`.

  The pins sit in their own directory rather than beside the programs: `examples/` is read by people looking for programs, and one fixture per example halves the signal in that listing. `assets/` already established that support material for the examples belongs in a subdirectory of them.

  ★ **Because agreement is not correctness.** The oracle proves the two backends say the same thing; it cannot tell whether that thing is right. `config.cufe` carries a deliberately malformed line so its error path runs, and if that warning ever stopped appearing both backends would agree on the new output and the test would still pass. Verified by deleting the malformed line: the build now fails and shows the missing warning. A second check refuses a `.expected` for an example that never runs — a missing one, or a non-deterministic one like `markov` — so the file cannot become an assertion nobody evaluates. A third holds the pin count, because a deleted `.expected` takes its assertion with it silently: the comparison is opt-in, so no file means no check and the run stays green. Verified by moving one out and watching the count guard fail.

- **Documented samples are held to the front end.** `DocBlockTests` extracts every fenced block from README, GRAMMAR and REFERENCE, runs the ~238 that look like programs, and records the 157 that check clean. A recorded sample that stops checking fails the build, naming its file and line.

  A change detector rather than a gate: the other 81 failures are mostly correct — GRAMMAR is a constraints reference full of deliberate counter-examples, and many blocks are fragments. Judging those needs a fence convention the docs do not have; see ROADMAP.

  **Two checks, because one has a blind spot.** Hashing block text catches an unchanged sample the language broke underneath, and can say which. It cannot see an *edit* — a rewritten block gets a new hash and simply drops out of the baseline, so breaking a sample by rewriting it looked exactly like rewriting it legitimately, and the first version of this test passed while a sample was broken. A count check closes that. Both were verified by reintroducing the failure each is meant to catch.

- **Exhaustiveness tests, against the bug class that produced three of the fixes below.** Every one was a hand-written switch over types or AST nodes, missing an arm, whose default returned a plausible wrong answer rather than failing. Four tests, each verified by reintroducing the bug it is meant to catch:
  - `EveryCufetType_HasAName` — no `CufetType` may fall through to `FormatTypeName`'s `"value"`. That fallback *is* what "printing a 'value' is not yet supported" was.
  - `EveryCufetType_HasAFactory` — a new type has no test instance, so it fails until someone adds one and checks the per-type switches.
  - `EveryBodyBearingNode_HasBeenConsidered` — a new AST node with a statement body cannot appear without failing, and the failure names the hand-written descents to revisit. Removing `Judge` from its list reproduces the exact miss that shipped.
  - `EveryCufetType_IsNamedByTheFrontEndToo` — the same totality for the checker's `FormatType`.

  Deliberately **not** an audit of every walk against every node: several omissions are correct — `InferBodyReturnType` stops at a nested `BindStatement` on purpose. The tests close the door new constructs came through rather than judging the existing ~60 walk-by-node cells, which is a separate job needing a reason per cell.

- **★ A structural guard against the arm-record walk bug — the most-repeated bug in this codebase, seven instances.** A generic walk that descends with `if (child is IExpression or IStatement)` reads as complete and is not: `ConditionArm` (every `If`/`Otherwise` arm) and `JudgeArm` implement neither interface, so it steps over the condition *and* the body of every `If` and every judgment. Two of the seven shipped as live divergences.

  All six reflection walks in `src/` are correct today; the point is the seventh. Two tests, in `ExhaustivenessTests`:
  - `ReflectionWalks_DoNotGateDescentOnTheInterfaces` — finds every member containing the walk fingerprint (`GetType().GetProperties()`) and fails if it gates descent on either interface. Gating on the namespace is right; gating on **nothing** is also right, and two walks do that — descending into everything only over-approximates, which is the safe direction. Members are delimited by declaration lines at class indentation rather than by brace matching, because `CodeGenerator.cs` emits C and its string literals are full of braces.
  - `EveryReflectionWalk_IsAccountedFor` — a seventh walk fails until it is shown to see inside `ConditionArm` and `JudgeArm`, and the message says how to write that test.

  Both verified by reintroducing the bug: the interface gate put back in `CollectRefsDefs` names the member, line, and matched text; a dummy seventh walk fails the inventory.

- **Two tests for open-union discovery inside arms**, closing the last of the three walks that carried the hole to have no behavioral coverage. A catalog first mentioned inside an `If` arm and inside a `Judge` arm — mentioned *nowhere else*, since a program that also names one at the top level is rescued by that other mention and stays green with the bug back. Verified: with the interface gate restored in `ProgramUsesOpenUnion` the pre-pass never runs, `cun_open` is emitted with an empty case set, and gcc rejects it.

### Changed
- **★ CI now runs the whole suite on Linux — `.github/workflows/full-suite.yml`.**

  **73 of the 549 compiler tests — 13% — have never run automatically.** They open with `if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return;` because subprocesses, concurrency, signals and every AddressSanitizer sweep need pthreads, fork/exec and sigaction, which the mingw toolchain on the development machine does not have. Five of the twenty-six examples are skipped there for the same reason. Until now they ran only when someone remembered to go through WSL by hand.

  That was the largest blind spot left — not a thin patch of coverage but an entire platform, and the one where the riskiest code lives: a fault in arena escape, in a pthread's lifetime, or in fork/exec is a memory-safety bug rather than a wrong answer.

  It also qualifies the mutation-testing figure below. 14/18 was measured on a machine where 13% of the suite does not execute, and one survivor sat in a POSIX `poll` loop Windows never reaches.

  **It found something before its first run.** WSL was reachable after all — the failure earlier was `wsl` resolving to the zero-byte `WindowsApps` execution-alias stub rather than the real `C:\Windows\System32\wsl.exe`. There is no dotnet inside WSL, so the xUnit suite still cannot be run there, but `emit-c` plus real Linux gcc previews the codegen half. All five POSIX-only examples **compile** under gcc 15.1.1, and `channel-deepcopy` and `parallelsum` match the interpreter exactly. `work-queue.cufe` does not, and never will: the totals agree (930, every item processed exactly once) while the per-worker split is the scheduler's to choose — 30/0/0 from the interpreter's cooperative scheduler against 9/17/4 from real pthreads. That is the oracle rule's narrow platform-owned exception, so it joins `markov` under the weaker bar of building and running cleanly on both backends.

  Still unpreviewable from here: `shell.cufe` and `subprocess-pipes.cufe`, whose *interpreted* output is itself platform-dependent (`cmd` versus `sh`), so Windows cannot stand in for the comparison CI will make. If the first run finds anything, expect it there.

  Deliberately its own workflow rather than part of the deploy: `playground.yml` gates publishing the site, and a failure in newly-exercised tests must not stand between a fix and a published page. **Expect red before green** — 73 tests are about to run for the first time, and failures there are the return on building it. Every job in both workflows now carries `timeout-minutes`, because mutation testing measured that 1 in 23 injected faults makes a test *hang* rather than fail, and GitHub's default job limit is six hours.

- **★ The test suite runs in half the time — `PipelineTests` split into 17 classes.** The full run went from **~600s to 318s**, with every one of the 2173 tests unchanged and still passing.

  xUnit 2.4.2 parallelizes across *collections*, and by default a collection is a class — so tests inside one class run strictly sequentially. All 429 compiler tests lived in a single 8,800-line class, which pinned them to one core. Measured before touching anything: `PipelineTests` alone was **7m01s of a 7m05s assembly**, so it was not merely the slowest part, it was the entire runtime; the other 116 tests finished beside it in seconds.

  The split is by theme, into classes of ~30 tests each. Balance is the constraint that matters — the suite is only as fast as its largest class, and whatever is still running at the end has the machine to itself. `PipelineTestBase` holds the shared helpers.

  **What the measurements said, including the parts that did not work.** A first cut left one class at 91 tests and another at 4; rebalancing to a ~35 maximum bought **10 seconds**, so imbalance was not the limit. The remaining ceiling is the machine: gcc is CPU-bound and this is a **4-core** box, and every generated binary is written and executed under real-time antivirus. Excluding the build temp directory is the next lever, and it belongs to the machine rather than to the repo.

  ⚠ **It also exposed a latent race, which is now fixed.** Every harness built its temp paths as `Path.GetTempFileName()`, deleted the file, and reused the stem for `<stem>.c` and `<stem>.exe`. That name is unique only *because* the file exists — deleting it hands the name straight back, so two tests can be given the same one. Serially it never mattered; at 17-way parallelism the example suite failed roughly **one run in three**. All eight sites now build a stem that is unique by construction (`cufet-<guid>`), with no file created and no name to reuse: **0 failures in 6 runs**, where the same loop had reproduced it twice.

- **Four tests added for gaps that mutation testing found.** A fault was injected into the code generator at each of these points and **nothing went red**.

  - **Bits ordering at equality.** `Lte` emitted `<=`; changing it to `<` survived, because nothing compared two bits values that were *equal* — the only input where the two differ.
  - **Matrix equality inside a container.** Equality has two lowerings: `EmitBinary` for a bare `is`, and `EqCall` for a value compared as part of something else. The survivor was in `EqCall`, so a test of `m is n` does not reach it — written first, that test passed happily with the mutation reintroduced. A matrix inside a record is what reaches it.
  - **`cufet_dec_from_dbl` either side of `power == -1`**, a boundary with no coverage at all.

  ★ **One of the four "gaps" turned out not to be one.** The `power == -1` mutant is **equivalent**: inverting it divides by 10, but such a value is necessarily above 1e14, so the next line's `dbl < 1e14` bump multiplies by 10 and increments `power` straight back. Both paths reach the same mantissa and scale, so no test can tell them apart. It was misfiled as a coverage gap until the test was written and *failed to fail* — which is why each of these was checked by reintroducing its own mutation rather than by trusting the analysis. That correction moves the sample's score from 14/19 to **14/18**.

- **Four more hand-written walks converted to the shared `AstSearch`.** `ProgramUsesConcurrency` (whose own comment already recorded losing concurrency inside a book pull), `CollectInterfaceDefs`, `CollectObjectDefs` and `MergeUntoMethods` — the last of which was silently dropping `unto` methods declared inside a book pull. A generic walk has no list to fall behind, which beats a test that reports the list went stale.
- **`FormatTypeName` can now name every type.** Seven — mapping, both stream types, rabbit, failure, exception and book — used to be reported as `'value'`.

### Fixed
- **★ A task never captured a variable it used only inside an `If` or `Judge` arm.** The emitted C said `cv_<name> undeclared` and gcc refused it.

  `CollectRefsDefs` — the free-variable analysis that decides what a task or closure captures — walked children by matching `IExpression`/`IStatement`. **`ConditionArm` and `JudgeArm` implement neither.** They are plain records that *hold* statements, so the walk stepped straight over the condition and the body of every `If` arm and every judgment. `AstSearch` had already been corrected for exactly this and even names both records in its comment; this was a separate hand-written walk that never got converted, so it is now keyed on the namespace too.

  It hid because a body that mentions the variable anywhere else is rescued by that other mention — the same reason the `BecomesStatement` case above it survived so long. The work-queue collector broke because `If count is n, Stop.` was its *only* use of `n`; the producer in the same program captured `n` correctly from a `While` condition. `Otherwise` bodies were never affected, since `ElseBody` is an ordinary property rather than an arm.

  ★ **Found by the first run of the new Linux CI job**, in two tests that had never executed anywhere — `Concurrency_FanOut_WorkQueue_EachItemProcessedOnce` and its ASan twin. It was reproduced and fixed on Windows without needing Linux at all, because *code generation* runs on both platforms; those tests are Linux-only merely because mingw cannot build pthreads. The regression tests therefore assert on the **emitted C**, so a relapse fails on the development machine rather than waiting for CI.

  The gcc failure also arrived correctly labeled "This is a bug in the Cufet compiler, not in your program" — the message added hours earlier, on its first real encounter.

- **★ One `State` is now ONE line, even from two threads.** A `State` writes in several calls — the value, then the terminator, and a series or record writes every element and separator separately — so a concurrent `State` on another thread spliced itself between them. Output came out as `side effectdone` followed by both newlines, in **4-8% of runs** of a two-thread program.

  The statement now holds the stream lock for its whole emission, which is what that lock is for: stdio takes it per call anyway, so an unthreaded program pays one uncontended lock per line. It is a no-op off POSIX, where there is no second thread to race. Measured on the program that produced the splicing: **300/300 clean**, from 12-25 torn per 300 before.

  ⚠ **Ordering is a separate question and is NOT guaranteed.** A task that prints and is never awaited races the main thread by construction; the lock stopped the *tearing*, not the race. The test that caught this asserted an exact string on two lines nothing sequences, so it was asserting a coincidence — it passed for months, then failed in CI. It now compares the lines order-independently through `AssertSameLinesInAnyOrder`, whose comment is explicit that this is only for output nothing orders, and never a way to soften a real divergence. A scan of the other concurrency tests found no second instance: every other task-printing test has an await or a channel between the writes, so its order is real and its exact assertion stays.

- **★ A refusal described a shipped feature as missing, in this project's private vocabulary.** Registering a union struct refused an open one with *"open catalogs … are not yet supported by the compiler … Open unions are the CAT.2 slice."*

  Open catalogs **are** supported — `a catalog with (1, "two", 3)` builds and runs — so the message would have sent a reader rewriting working code, and "the CAT.2 slice" names nothing anyone can look up. It is also a **backstop rather than a limitation**: reaching it means a caller routed an open union into the closed-union builder, which is a defect here. It now says so, in the same terms a rejected `gcc` build does.

  Found by the **error-message audit** the roadmap had deferred. That sweep also named a category the item did not anticipate: several refusals say "not yet supported by the compiler" while guarding paths that are simply unreachable — `unto` methods and function-value calls both compile today, and their refusals sit on branches a correct caller never takes. A backstop that apologizes like a limitation teaches a reader to work around something that is not there. `UserFacingMessages_DoNotLeakInternalVocabulary` now runs the vocabulary half of the audit on every build, so "periodic" no longer depends on remembering.

- **A task published its result BEFORE running its own unmakers, so an awaiter raced the cleanup.** `the awaited result of` woke the waiting thread while the task thread was still executing destructors.

  An unmaker is **user code** — it can print, write a file, close a handle — so this is not an internal ordering detail. Measured over 200 runs of one task whose unmaker prints a line: **185** in the interpreter's order, **1** reversed, and **14 with the two lines torn into each other** (both texts emitted, then both newlines), because two threads were writing at once. After the fix, **200/200**.

  The emitted C said it plainly — `cufet_rbox_publish(...)` then `cufet_run_unmakers_to(...)`. The comment beside it argued that publishing early was safe because the returned envelope is self-contained heap; true about memory, and beside the point, since publishing is what releases the awaiter. Both publish sites now clean up first — the value-returning `return` and the fall-off-the-end path — and publish still precedes `free(cf_a)`, which owns the box.

  **`the awaited result of` now means the task is finished, cleanup included**, which is what a structured join should have meant all along.

  Caught by the Linux CI job on a later push, as an intermittent failure of `Unmaker_InsideConcurrentTask_FiresOnItsOwnThread`. Verified by re-emitting the C and running it 200 times under WSL, and the concurrency examples were re-checked under gcc **and ASan** — all clean — because this reorder touches every task return and almost none of that surface runs on Windows.

- **The capture-write refusal missed any write one `If` or `Judge` arm deep — a LIVE DIVERGENCE.**

  ```
  Define tally as 0.
  Pull a rabbit.
      Have rabbit start a task as bump:
          If 1 is 1:
              tally becomes tally + 5.      ← never refused
          Done.
          return 1.
      Done.
      State the awaited result of bump.
  Done.
  State tally.
  ```

  `cufet check --native` reported **no problems**, the interpreter printed **5**, and the compiled binary printed **0**. Take the `If` away and the same write is refused, as it has been since TCAP shipped — the refusal exists precisely because the interpreter hands a task the live enclosing binding while the compiler hands it a copy.

  `TaskBodyMayMutate` had the same arm-record hole as `CollectRefsDefs` above, and this one does not fail loudly: a missed write is not a compile error, it is a program that quietly means two different things. **This walk must over-approximate** — a missed write ships a divergence, an extra refusal costs only a clean error — so it now descends into everything in the AST namespace.

  Found by **auditing for the same hole** once CI exposed the first one, which also turned up `ProgramUsesOpenUnion` (open-union discovery would have missed a union first seen inside an arm); fixed the same way. Two further reflection walks were checked and were already safe, descending unconditionally. **That makes seven instances of this one bug class**, so the rule is worth stating plainly: a walk over the AST must key on the **namespace**, never on `IExpression`/`IStatement`, because `ConditionArm` and `JudgeArm` implement neither.

- **★ Compiled, narrowing again inside a Judge's grouped arm emitted C that would not compile.**

  ```
  Judge thing, where it is:
      An alpha or a beta:
          If it is an alpha, return it's source.
          Otherwise, return it's body.       ← 'cun_0' has no member named 'cv_body'
      Done.
      A gamma, return it's tag.
  Done.
  ```

  A grouped arm leaves `it` a union, so the arm narrows its **type** without changing its **representation** — the C variable is still the subject's whole union struct. Narrowing again inside the arm is exhaustive to the checker, which eliminates from the arm's two cases and lands on one. The compiler eliminated from the subject's three, found two left, declined to narrow, and then emitted the field access against the union anyway.

  The fix records which cases an arm leaves reachable and eliminates from that, while every emitted access still indexes the representation union — a set rather than a substituted narrower type, because an arm's case order need not match the subject's and a sub-union's own indices would reach the wrong member. Three cases is the smallest shape that shows the bug: with two, the arm covers everything and the two elimination sets agree.

  ⚠ **`cufet check --native` reported no problems on it.** Its job is to run codegen and report what the compiler refuses, but it only reports what codegen *throws* on — here codegen ran to completion and produced C that gcc rejects, so the editor, the check verb and any front-end CI pass all said clean and the failure appeared only at `build`. The narrowing bug is fixed; **that gap is not**, and it is the more general problem.

- **★ The code generator could emit C that would not build, without saying anything.** The member access it emits ended in a catch-all — *anything that gets here is a record* — so whatever arrived got the record shape. A union arrived (the Judge bug above) and the result was C naming a struct member that does not exist.

  The catch-all is gone. Every type the checker permits `'s` on has an explicit arm, and anything else is **refused** instead of emitted. That matters beyond the one bug: `cufet check --native` reports what the generator refuses, so a refusal becomes a warning on the responsible line in the editor, while a bad emission is a build failure with nothing to act on.

  ⚠ **Said plainly in `REFERENCE.md` and in `--help`: a clean `--native` is not a promise the build will succeed.** It reports refusals, and it cannot report a defect *in* the generator, because from the generator's side emitting bad code looks like success. `cufet build` is the only proof.

- **A failed `gcc` build now says it is a compiler bug.** Every line `gcc` reads was written by `cufet`, so an error pointing inside the generated file is never the author's to fix. It used to print `gcc compilation failed:` and paste a complaint about identifiers like `cun_0`, which names nothing in the source and reads as though the program were at fault. It now says the defect is in Cufet, keeps `gcc`'s own words, and points at `emit-c` for reporting it. An error that does *not* point into the generated file is a toolchain problem and is still reported as one.

- **★ Compiled, a newline INSIDE a text value was rewritten on Windows.** `State "a\nb".` printed `61 0a 62` interpreted and `61 0d 0a 62` compiled — a live divergence, present since escape sequences existed.

  Windows opens stdout in **text mode**, where the C runtime turns every `\n` on its way out into `\r\n`. That is right for a line terminator and wrong for data: a `\n` the program put inside a text value is content, and rewriting it made the compiled backend print something the interpreter did not. Stdout is now opened in **binary** — nothing is rewritten — and the terminator `State` appends is explicit, still `\r\n` on Windows to match the interpreter's `WriteLine`. Eleven by-hand terminator sites became one `cufet_nl()`. Files were never affected: both backends were already byte-clean there, the compiler through `fopen(…, "wb")` and the interpreter through `Write`. Subprocess output forwarded to stdout was being mangled the same way and is fixed with it.

  Measured before committing to it: pointing all 379 oracle assertions and the example harness at raw output surfaced **exactly one** divergence across 562 tests — this one. Nothing else was hiding.

  **Every survivor from the sample has now been resolved**, each by experiment rather than by reading the code — five equivalent (`845` bits width, `1453` POSIX `poll`, `6808` range direction, `1542` the decimal `power == -1` case, and `Interpreter.Core.cs:1710`, whose null guard is unreachable because embed-ness is fixed by an object's type), and three genuine gaps now tested. The last of them, `6967`, turned out to be observable **only in the wording of a refusal**: the two stream types are otherwise indistinguishable to the code generator, since the `fopen` mode is decided separately — and mutating *that* is caught, because it truncates the file being read. A refusal naming the wrong type sends a reader hunting for a bug they never wrote, so it is pinned. `GeneratedC_UsesTheNewlineMacro` now refuses a by-hand newline in the emitted C, because a new `State` arm would otherwise reintroduce it silently; verified by putting the bug back at one site and watching both it and the behavioral test fail.

- **★ The CLI mangled every non-ASCII character it printed.** `State "héllo 👍".` came out as `h?llo ??` interpreted and correctly compiled — a real divergence, because the CLI wrote through the console's default encoding, a legacy code page on Windows, while a compiled binary writes UTF-8 bytes directly. Now set explicitly, and a redirected stdout gets it too.

  ★ **The test suite could not have caught this**, which is worth recording. Its interpreter side writes to an in-memory `StringWriter` and its compiled side reads the binary with `StandardOutputEncoding` already UTF-8, so both are lossless in-process and only the console ever lost anything.

- **★ An object declared inside a book pull crashed the compiler.** `CollectObjectDefs` was a hand-written switch over block-bearing statements with no arm for `PullStatement`, so this was never registered — and `build` died with a raw `KeyNotFoundException` rather than any Cufet-level error. `check --native` passed it, because nothing on the check path looks the definition up:

  ```
  Pull a book on collections.
      Define object flagset with (the text name, the bits mask).
      Define modes as a series of flagset with (…).
  Done.
  ```

  Now collected with the shared reflection walk (`AstSearch.Visit`), which has no list to fall behind — the third instance in two days of a hand-written per-node switch quietly returning less than the truth.
- **★ `bits` worked as a scalar and broke inside every container.** `State`, interpolation, `is`, ordering and function parameters were all fine; putting a `bits` in a series, record, object, map, voidable, union or channel was not. Declaring an object with a `bits` field was enough on its own, and the error blamed printing:

  ```
  Define object holder with (the bits pattern, the number width).
  State "nothing to do with it".      ← "printing a 'value' is not yet supported"
  ```

  `bits` was missing an arm in **seven** per-type switches across both backends — `TypeSig`, `WriteCall`, `EqCall`, `IsChanPod`, the channel element list, `StaticKindMatches`, `RuntimeIsType`, `StaticMatch` and `IsRegionBearing`. Two were worse than a refusal: **`is a bits` silently answered `false`**, because `RuntimeIsType` fell through to its default arm; and **`channel of bits` was a live divergence**, running interpreted and refused by the compiler. `FormatTypeName` could not name the type either, which is why the message said `'value'`.

  This is the second instance in two days of a hand-written per-type switch quietly returning a plausible wrong answer — see the `Judge` entry below.
- **★ Ctrl-C did nothing to an interpreted program that did not poll for it.** The key handler set `e.Cancel = true` on every program, taking the OS kill away — and the flag was then read only at `Yield.`, a channel receive, a task await, a subprocess wait, or an explicit poll. A loop of ordinary statements reached none of them, so a running program could not be stopped from its own terminal at all. Two changes, and a rule:
  - **Every statement is now an interrupt checkpoint** — but only for a program that never mentions interrupts. Handle them and you are in charge of them; ignore them and Ctrl-C behaves the way it does everywhere else. The rule is decided once, from the whole program, because a rule that changed with position could not be reasoned about from a terminal.
  - **A second Ctrl-C always terminates.** Canceling the kill is only defensible while something can still act on the flag.
  - An interrupted run now unwinds cleanly and exits **130**, as the reference already specified, instead of escaping as an unhandled exception and printing a .NET stack trace.
- **The linter told you to capitalize the middle of a sentence.** A one-line `If` whose body wraps puts that body at the left margin of a line nobody else opened, and the capitalization rule read leftmost-on-its-line as first-in-its-sentence:

  ```
  If name is "world",
      cast greet on (name).      ← "this line opens with 'cast' — write 'Cast'"
  ```

  The rule now asks what came before: a `.` ended the previous statement and a `:` opened a block, so a sentence really does begin — but a `,` means one is already under way.
- **A poll inside a `Judge` was invisible to the compiler.** Both backends decide whether a program handles its own interrupts by searching the AST; the compiler's search was a switch with an arm per statement type, written before `Judge` existed. A judgment's arms were never searched, so such a program compiled with no signal substrate while the interpreter handled it cooperatively. Both now use one reflection walk (`AstSearch.Contains`), which searches new node types without anyone having to remember them.
- **★ Widening stopped dead at a wrapper.** A case type widens into its union — but not when the union sat inside `or failure` or `voidable`, which is the most natural return type a recursive-descent parser has: every branch yields one node kind, and any branch can fail.

  ```
  Bind (num-node or add-node or mul-node) or failure to parse-factor:
      Return a new num-node { the value 1 }.      ← refused
  Done.
  ```

  `IsAssignable`'s wrapper arms compared against the inner type instead of recursing into it. They recurse now — and **three** places had the same shape. The moment the checker stopped refusing, the compiler emitted the bare object where the union struct belongs (`incompatible types when initializing`), and `but on failure` emitted an unwidened default, so the two arms of its ternary disagreed (`type mismatch in conditional expression`). Both compiler halves now widen through the wrapper the way `but void is` already did. `check --native` passed all three; only a build caught them.

- **★ No book was usable inside a function.** Every book — `math`, `collections`, `chance` — was dropped by function isolation, so a function written inside the pull that opened it could not reach it:

  ```
  Pull a book on math.
      Bind number to root-of, given (the number n):
          Return math's square root of (n) but void is 0.   ← "'math' isn't defined"
      Done.
  Done.
  ```

  A pulled book is a lexical capability, not a local you might close over by accident, so it survives isolation now — the same reasoning that kept a book's *types* visible, one entry below. The two halves had to move together: fixing only the checker turned `chance`'s static refusal into `math` failing at **runtime**, which reads like the pull never happened. That left books good for little but top-level code, which is not what a standard library is for.

- **A book's types were invisible inside a function body.** Function isolation cleared the type scopes along with the value scopes, so `a matrix with 3 by 3` was a static error inside a function written within `Pull a book on collections.` — while `given (the matrix m)` in the same signature was accepted, because an annotation resolves `matrix` in the parser and never consults scope. A book's scope is lexical; only value bindings are isolated now.

- **The playground's semantic-token layer never reached the screen.** Three separate things had to be true and none of them was, which is why the registration side kept auditing clean:
  - `registerDocumentSemanticTokensProvider` only fills a registry. What *reads* that registry is an editor contribution, and `editor.api` — the entry chosen to avoid shipping ninety grammars — imports exactly one contribution, and it is not this one. It is now imported explicitly.
  - The feature then asks whether semantic coloring is enabled. The setting defaults to `configuredByTheme`, and a standalone Monaco theme hard-codes that flag to `false` and never reads it off the theme data — so `semanticHighlighting: true` on `defineTheme` was inert. The setting is now set directly, and the page says so in the console if it fails to take.
  - Monaco asks once per model revision, and the first ask lands seconds before the .NET runtime in the worker can answer. That null was never invalidated. The provider now carries an `onDidChange` that fires when the runtime becomes answerable.
- **A possessive owner kept the grammar's color on its `'s`.** The TextMate grammar scopes `rex's` as one word on purpose; the semantic token stopped at `rex`, so the name visibly changed color halfway through. The producer now widens an owner's token to cover its marker.
- **The playground's build now warns when its AppBundle is older than `src/`.** The bundle carries a compiled interpreter, so an un-republished change shipped as though it had been applied — the page loads, runs, and quietly answers with an older front end, which reads as a fix that did not work.
- **`Judge`, `where` and `Descend` were not colored** — the 0.13.0 keywords never reached the TextMate grammar. A judgment's arm cases are now classified as types, too, which is the one place a bare type name opens a statement.

---

## [0.13.0] — 2026-08-03

0.12.0 made Cufet explain itself. **0.13.0 makes it account for every case** — a judgment the compiler proves total, text positions the two backends finally agree on, and a linter that names what a pass over the source can decide and stays quiet where it cannot.

### Added
- **`Judge` — an exhaustive case construct.** Dispatch on what a value *is*, with coverage the compiler can prove:

  ```
  Judge node, where it is:
      A num-node, return the value of it.
      An add-node or a mul-node, return cast fold on (it).
      Otherwise, return 0.
  Done.
  ```

  The subject and verb are stated once in the header so each arm completes the sentence. It is evaluated **once**, bound to `it`, and `it` is **narrowed** inside each arm — so `the length of it` is legal in an `A text` arm and nowhere else. A grouped arm does not narrow, because an arm covering two cases cannot know which one arrived.

  ★ **Coverage is total, by proof or by default.** Over a **closed union** whose arms cover every case, `Otherwise` is optional and a missing case is a static error. For any other subject, `Otherwise` is required. Control can never fall off the end of a `Judge` — the same discipline `voidable` applies to absence, and stricter than C#, where a non-exhaustive switch expression is a warning that throws at runtime.

  **The subject may be an expression.** Narrowing is variable-level, so `If` cannot narrow a value produced by an expression — you have to name it first. `Judge` names it, as `it`.

  `or` groups cases, which is what C-style fall-through is overwhelmingly used for; no fall-through machinery is needed for it. Arms take the comma form for one statement or a colon and `Done.` for a block, exactly as `If` does. A judgment whose arms all return counts as returning, so it works as a function's whole body.

  ⚠ **The native backend takes closed unions only.** A `Judge` over any other subject interprets and is **refused cleanly** by the compiler; value arms would compare values rather than dispatch on a tag. `Descend.` — explicit fall-through — is reserved and not yet accepted.

- **A style linter, reporting through `check`.** Legal code that reads worse than it needs to. It cannot produce an error — the checker answers "will this run", this answers "is this how you would want to have written it", and the second question has no right to stop the first. Warnings are non-fatal, so `check` still exits 0; `--strict` promotes them for a CI gate.

- **First rule: start a line with a capital letter.** A statement reads as a sentence. Keywords are case-insensitive, so `for each x in xs, repeat:` and `For each …` are the same program — which is exactly why this belongs to a linter and not the parser.

  ★ Only the half that needs no judgment ships. A line opening with a **keyword** can always be capitalized and the fix is unambiguous. A line opening with a **variable's own name** is left alone: capitalizing it would rename it, so only an article could supply the capital, and whether `The total becomes 5.` reads better than `total becomes 5.` is a judgment this pass cannot make. That half is deliberately unimplemented rather than implemented badly.

  The distinction is genuinely contextual, so the parser records it rather than the linter guessing: `output 7.` opens with a keyword, while `output becomes 10.` opens with a variable that happens to share the spelling. Suggesting a capital on the second would not improve it — it would break it.

  The judgment half is now **settled rather than pending**: it stays advice for a human and is never flagged. Whether an article reads naturally depends on whether the name is a noun, and `The got becomes 5.` is not English. The fix there is to rename the variable, which no pass over the source is entitled to suggest.

- **Second rule: nested bare-`it` loops.** `For each in xs, repeat:` binds the element to `it`, and two of those nested is legal with no doubt about its meaning — the innermost binding wins, like any other shadowing. But the reader has to hold which `it` is which, and the source stopped saying. Reported at the **inner** loop, because naming that one leaves the outer loop reading exactly as it did. A named loop in between does not break the chain; two loops side by side are not nested and say nothing.

- **Third rule: change the current directory before starting tasks.** Tasks resolve relative paths against the process's current directory, and there is one of those for the whole process. A rabbit that changes it while its own tasks are already running is a race — which directory a task sees depends on when it happens to run.

  ★ A warning rather than a refusal, and only for the ordering that is actually wrong. The compiler already refuses this *inside* a task and its message recommends changing the directory **before** spawning; flagging that recommended ordering would mean the two tools contradict each other. A change made before the first task starts is silent — it is the fix, not the fault.


- **`from <map>, the entry for <key>`** — the map-first way to read an entry, alongside the existing `the entry for <key> in <map>`. `from the map ages, …` is accepted too.

  This closes a real asymmetry rather than adding a synonym: **writing** an entry has only the map-first order — `In ages, the entry for "alice" becomes 30` — and there is no trailing form for it. So before this, reading and writing the same entry had to be said in opposite orders, with neither operation offering the other's. It was in the original map spec as the "optional leading form", and was documented in REFERENCE without ever being built.

  Parser-only: it produces the same lookup node as the trailing form, so both backends got it with no codegen change, and `check --native` and the compiled binary agree by construction.

### Changed
- **The linter now reads the AST as well as the token stream.** Its first rule judges how a line looks before it means anything, which tokens answer; the rules after it judge shape — one loop inside another, a statement ordered after a statement — which they cannot. `Linter.Lint` takes the parsed program alongside the tokens.

  The shared walk descends into method, getter and setter bodies hanging off an object definition, which no pass had reached before, and marks function-like bodies as new scopes so a rule tracking "am I inside an X" forgets on the way in. That flag is defensive today — the parser refuses a function declared inside a block — and is kept so the rules stay correct if local functions land.

- **A REFERENCE chapter on recursive shapes** — how to write a node that holds nodes, why a field holding its own type by value cannot close, and why a container can. The refusal for the by-value form has existed since 0.11.0, but its error message was the only place the working alternative was written down.

  It documents the backend split honestly: a self-referential field **runs interpreted** — the interpreter never needs a fixed layout — and the native compiler refuses it. `check --native` reports that as a warning and still exits 0, so it is caught before `build`.

### Fixed
- **A value passed to a union-typed parameter did not compile.** Widening a narrower value into a voidable, union or failable is the language's one implicit coercion, and it was applied at every slot except one: a call argument emitted the raw expression instead of coercing to the parameter's declared type. So an object handed to a `(number or box)` parameter produced C that assigned the object struct straight into the union struct.

  The checker accepted it and `check --native` reported **"No problems found"** and exited 0 — only `gcc` refused it. Arguments are now emitted **as their parameter's type**, with a fallback to the previous behavior where the signature is unknown.

  ★ This class is invisible to the oracle. The compiler suite proves compiled output equals interpreted output, and here there was no binary to compare — the build died first. Both bugs of this shape so far (this and nested `voidable`) were found by writing a program in Cufet, not by testing.

- **`output` and `seed` are colored by the parse, not by their spelling.** Both open a statement while lexing as ordinary identifiers, so a program may equally name a variable either one. That question is not answerable by a regex, and two attempts to answer it in the TextMate grammar each failed in a different direction: coloring the word repainted someone's variable as language syntax, and coloring only the **capitalized** spelling gave one statement two different colors depending on whether its line had been capitalized yet.

  The semantic-token pass has the parse, so it simply knows which one an occurrence is. A `keyword` kind joins the legend — the first that is not a name — and the statement is colored identically however it is written, while a variable called `output` stays a variable at every use. The grammar now deliberately carries **no** rule for either word, with a comment saying why, so the next person does not add one back.

- **The VS Code extension kept showing diagnostics for text that was already gone.** When a file changes outside the editor — a git checkout, another tool, a formatter — VS Code reloads the buffer and fires `onDidChangeTextDocument`, but the handler discarded it unless `checkOn` was set to `type`, and the default is `save`. So the squiggle survived until the next save, pointing at a line that had been fixed. A change that leaves the buffer **clean** cannot have come from typing, so it now re-checks whatever the mode. A stale warning is worse than no warning: it costs the reader a hunt for something that is not there.

- **An unresolved call blamed a typo for what was a forward reference.** A `Bind` nested inside a rabbit is a closure and the compiler emits it where it stands, so it cannot call a name declared further down the same block — and two nested functions that call each other cannot both come first. The refusal is legitimate; the message was not. It read *"'is-odd': unresolved call — not a known function or method"* about a function declared six lines below, sending the reader to hunt for a misspelling instead of moving the pair to the top level, where mutual recursion works on both backends. Found by writing a program in Cufet rather than by inspection.

  A name that genuinely is bound nowhere keeps the blunt message, so the fix does not trade one misleading sentence for another. GRAMMAR now records the nested-versus-top-level distinction, which it previously left to be discovered.

- **Text positions disagreed between the backends on any non-ASCII string.** The interpreter counted UTF-16 code units and the native compiler counted bytes, so the same program gave different answers depending on which backend ran it — the exact thing the no-divergence rule exists to forbid, and not one of the documented platform exceptions.

  ```
  the length of "héllo"     interpreted 5   compiled 6     → now 5
  the length of "👍"        interpreted 2   compiled 4     → now 1
  the characters from 3 to 5 of "héllo"     "llo" vs mojibake
  the position of "llo" in "héllo"          3 vs 4
  ```

  **A character is now a Unicode code point, on both sides.** Note the `👍` row: the interpreter was wrong too, so this was not a matter of making C agree with .NET — a UTF-16 code unit is no more a character than a byte is. Both backends changed.

  Four operations were affected: `the length of`, `the characters from`, `the first`/`last N characters`, and `the position of`. The rest needed nothing, because UTF-8 is self-synchronizing — one character's bytes cannot occur inside another, so `contains`, `split`, `replace` and `joined to` already gave identical results.

  Code points rather than grapheme clusters: segmenting what a reader sees as one character needs the Unicode tables, which the emitted C will not carry. `e` plus a combining accent therefore counts as 2, and REFERENCE says so.

  ★ **The oracle was never at fault — its test data was.** The compiler suite already asserts compiled output equals interpreted output for every program, and it would have caught this on day one had any test string held a character outside ASCII, where a byte, a code unit and a character are all the same thing. Non-ASCII cases are now in the suite, plus interpreter tests asserting the values outright, since an oracle alone cannot catch both sides being wrong the same way.

- **Highlighting split capitalized words down the middle.** The grammar's catch-all identifier rule matched `[a-z][A-Za-z0-9-]*` with no leading boundary, so in `Output` the engine failed at `O`, succeeded at `u`, and colored `utput` as a variable — leaving the capital unscoped. It could not bite before this release: every capitalized word was already claimed by a keyword rule, and making `output` and `seed` capitalizable created the first ones that were not. Anchored with `(?<![\w-])`, the same guard the neighboring rules already used. Both editors read this one file, so the fix reaches the extension and the playground together.

- **`Output` and `seed` were colored inconsistently, each wrong in the opposite direction.** `output` was in no keyword rule, so the statement form went uncolored; `seed` was in the case-insensitive statement-verb list, so a variable named `seed` was painted as a keyword — the precise thing that word was unreserved to allow.

  Both now match **capitalized only, case-sensitively**. An identifier must start lowercase, so `Output` can only ever be the statement and that half is decidable with no context. The lowercase spelling is genuinely ambiguous, and it falls through to the identifier rule and reads as a name — the safer of the two available wrongs, since repainting someone's variable as a keyword suggests a word is reserved when the point of unreserving it was that it is not.


- **`tools/doc-sweep.py`** — extracts every fenced code block from README, GRAMMAR and REFERENCE and runs `cufet check` on it, grouping failures by error shape. `--strict` exits 1 for CI. This is the sweep below, kept rather than thrown away: doc rot accumulates silently, and reading does not catch it.

- **Every code block in README, GRAMMAR and REFERENCE was extracted and run.** 262 blocks; the ones that are real programs now execute. Six were broken, and they fall into three kinds:

  - **A form that was documented but never built.** `Define x as from ages, the entry for "k".` — the "leading-from form" for map lookup. No parser support, no mention in GRAMMAR, and it does not parse. Removed.
  - **Samples naming things with reserved words**, which a reader copying them cannot run: `Bind number to add …` (`add` opens a statement), `Define a as a matrix …` (`a` is an article), and `Define contents as read all …` (`contents` is a keyword).
  - **Possessive access on a record.** README and REFERENCE both showed `result's output` for a subprocess result, but `run` returns a *record* and `'s` requires an object. The working form is `the output of result`. REFERENCE now says so explicitly.

  Also removed a note describing a `converted to text` parser quirk in possessive position: it does not reproduce, and the expression it warned about is a type error for a separate reason.

  ★ The lesson is the one the sweep exists for — every one of these had been read many times and none had been run.

- **The README pipe example mixed two loop forms.** A pipe consumer takes `For each n from the input:`; the sample wrote `, repeat:`, which is the series form, so it did not parse.

- **The REFERENCE example for reading a file line-by-line did not run.** It opened the stream `as stream` — and `stream` is a reserved word, so the sample every reader would copy failed on its first line with *"expected Identifier, got Stream"*. The feature was fine; only its example was broken.

- **The refusal for `read a line from the file "…"` said the wrong thing twice.** It claimed line-by-line file reading was "not yet supported" — it has been all along, through `With the file … open for reading as …` — and it pointed at `read all`, which loads the entire file, the one thing someone asking for a single line is trying to avoid. It now explains that a path has nowhere to remember how far you have read, and names the form that does.

## [0.12.0] — 2026-08-01

0.11.0 made Cufet usable by someone who is not its author. **0.12.0 makes it explain itself.**

Diagnostics now know where they point — every token and AST node carries a column, and a type error reports its position as data rather than by reading its own message back with a regex. An editor can ask what each *name* is, which is the one thing a grammar of regular expressions can never answer in a language whose surface is English. And a warning is finally something other than an error that changed its mind: `check` distinguishes "this will not run" from "this will run, and here is something worth knowing", which is what let a task's discarded write become a note instead of a refusal.

Two words came back to programs that never asked for them — `seed` is no longer reserved, and `Output` may be capitalized, which removed the last statement unable to start with a capital.

One new language feature: a type may be written in front of the name. `Define the (number or text) x as 42.` — and with it, a union-typed variable became expressible at all.

### Added
**Explicit typing**

- **`Define the text name as "Nathan".`** — a type may be written between the article and the name, the same `the <type> <name>` shape parameters and object fields have always used. One rule, in one more place, rather than a second way to spell a declaration.

- **A union is written the same way**, which is what the form is really for: `Define the (number or text) x as 42.` The binding's type is the one declared, not the one the first value happens to have, so `x becomes "hello"` is legal afterwards and both branches of `is a` narrow. Without this a union-typed local could not be written at all — unions only reached a variable through a parameter or a container element.

- The value **widens into the declared type** using the language's one implicit coercion, the same one `becomes` and `return` already perform. A value that does not fit is an error at the declaration, naming both types.

**`seed` is no longer reserved**

- `Define seed as 42.` works. `seed` was the last piece of chance-book vocabulary still taken from every program in the language — `random`, `randomly`, `shuffled` and `guess` have long been contextual, on the principle that a book does not get to claim a name from programs that never pull it.

- It was held back because `Seed the chance with <n>.` is capitalized and an identifier must start lowercase. Capitalized contextual statement words removed that obstacle, so the word goes back — and it is one the code most likely to pull this book will reach for.

- The statement is recognized by the **`chance` that must follow it**, which is exact rather than approximate: no statement form is `<variable> <name>`, so a variable called `seed` can never be followed by `chance`. `Define seed as 42.`, `seed becomes 43.` and `Seed the chance with seed.` all coexist in one program. Using the statement without pulling the book reports exactly what it did before — that check lives in the type checker and was not touched.

**`Output` may be capitalized**

- `Output 7.` now lexes, and means exactly what `output 7.` means. `output` opens a statement but is deliberately not reserved, so a program can still call a variable `output` — which left it as the one statement in the language that could not begin with a capital, right as a style rule asking for exactly that comes into view.

  It costs nothing to allow, which is the point: an identifier must start lowercase, so `Output` was never available as a name to take away. Reserving the lowercase form would have taken one from every program. The capital is meaningful only in the statement position — `Output` is not a second spelling of a variable named `output`.

**Semantic tokens**

- **`cufet tokens --json <file>`** reports what each *name* in a program is — variable, function, type, parameter, property, or namespace — as one JSON object per line with a position and length. This is the layer a TextMate grammar cannot reach: a regex over one line cannot tell a function from a variable in a language whose surface is English, and in Cufet most of a line is bare words.

- **Both editors consume it.** The VS Code extension and the playground register semantic-token providers over the existing grammar, so keywords, strings and comments keep the colors they had and names gain their own. The kinds come from the real front end, so the coloring agrees with the type checker by construction rather than by resemblance.

- Names inside an interpolated string are colored too — `"{total} sold"` shows `total` as the variable it is, which is precisely the case no grammar can see.

**Warnings**

- **A diagnostic can now be a warning** — true, worth saying, and not a reason to stop. Errors are still exceptions, because a program that does not type-check cannot run; a warning is collected instead and the pass carries on.

- **`check` exits 0 when the program will run.** An error exits 1 as before; warnings alone no longer do. **`--strict`** makes any warning exit 1, for a CI gate that wants the stricter reading.

- **`check --native` reports compatibility as a real warning.** It always called these warnings — the interpreter runs those programs happily — but exited 1 anyway. Now the severity and the exit code agree. Running and building print warnings to stderr and carry on.

- **A task may write to a captured variable when nothing outside it ever looks.** Writing to a capture used to be refused outright, and rightly: the interpreter hands a task the live enclosing binding while the compiler hands it a copy, so the write is visible in one and discarded in the other. But that only *differs* if something reads the binding afterwards. When nothing does, both backends print the same thing, and the program now compiles with a warning saying the write is discarded.

  ★ The check is deliberately blunt: any mention of the name anywhere outside the task — a read, a write, a mention on a branch that never runs — brings the refusal back. Over-approximating is the safety argument. Being wrong can only keep a refusal that was not strictly necessary; it can never let a divergence through.

**Column-precise diagnostics**

- Every token and AST node now carries a **column** alongside its line, and diagnostics report `file:line:column:` instead of line alone. `check --json` gains a `column` field, and the VS Code problem matcher reads it.

- Type errors now carry their position **structurally** rather than having the line scraped back out of the message text — the groundwork the column data sits on. The one exception is the known `ResolveParamType` unknown-type-name error, which has no expression in scope and stays on the line-only fallback.

**The current directory**

- **`the current directory`** reads it, as `voidable text` — void only when the process has none to report, which means it was removed underneath it. Voidable for the same reason `the environment variable` is: the answer comes from the OS, and the OS is allowed to have none.

- **`The current directory becomes <path>.`** changes it. A fallible *statement*, like writing to a file — a bad path is a handled failure, not the end of the program, which is what lets a shell implement `cd` without a typo ending the session.

- **`current` is not reserved.** It is promoted to a keyword only when `directory` immediately follows, so `Define current as 0.` and `given (the number current)` keep working. This matters more than it did for the alternative spelling — `current` is a far more tempting variable name than `working`, so the shorter phrase is also the safer one.

- **Four failure categories**, of which one is new: `not-found`, **`not-a-directory`**, `permission-denied`, `disk-error`. Changing into a file is an ordinary typo and now says so rather than hiding inside a generic error.

  ★ That category cost something to make honest. .NET collapses "no such directory" and "that is a file" into one `IOException`, while POSIX `chdir` separates them as `ENOENT` and `ENOTDIR` — and Windows reports `ENOENT` for both anyway. So **both backends now `stat` the path before changing into it**, which is what makes the category agree everywhere rather than only on Linux.

- **Refused inside a task.** A process has exactly one working directory, so changing it from a task races every other task resolving a relative path — with the rabbit's join providing no ordering between them. Two well-defined answers is the never-ship class, not the platform-owned exception, and the cooperative interpreter would have hidden it by running deterministically. The compiler refuses with an explanation. Reading from a task stays allowed.

**An empty map no longer needs `with ()`**

- **`Define ages as a map from text to number.`** now builds an empty typed map, the same way `a series of number.`, `a catalog of (number or text).` and `an atlas from text to (number or text).` already did. Map was the only container that still demanded the empty parentheses — and `atlas`, the map analog, did not.

  Purely additive: `with ()` keeps working and no existing program is affected. The clause is still required when the types are absent, because `a map.` has neither an annotation nor entries to infer from.

  Found by writing the examples in the sugared style and noticing where it stopped working — the kind of gap that only shows up when someone uses the language uniformly rather than feature by feature.

**A task can await another task**

- `the awaited result of <name>` now works **inside a task body**, not only in the rabbit body, and **several tasks may await the same task**. Work can be staged rather than only fanned out. The interpreter always allowed this; only the native backend refused, so the oracle already defined the answer.

- **The compiler's await no longer joins.** A named task publishes its result to a small box (mutex, condvar, envelope); awaiters wait on the box and deep-copy into their own arena, and `pthread_join` happens exactly once, in the rabbit's `Done.` teardown that the structured guarantee requires anyway.

  ★ That change is what makes N awaiters correct **by construction** rather than by guarding. The old design's check-then-join guard was sound only while exactly one thread could run it; with two tasks awaiting one task, a mutex around it would have had to be held across the join, which reintroduces the deadlock the language's own scoping rules had just made impossible. Removing the join removed the whole class.

- **No deadlock is possible.** Awaiting a task requires its name to be in scope, so it was declared earlier — the wait graph is a DAG by construction, and the forward reference a cycle would need is a type error. Nothing had to be built to detect this; the scoping rule already guaranteed it.

- Ownership moved with it: the result envelope now lives in the box until `Done.` frees it through the recorded deep-free, instead of being freed at an await that may never happen. A reference-typed result nobody reads still frees deeply.

- Verified on Linux: oracle-matched across number, text, series, an object holding a series, a fallible result, a three-deep chain and two tasks awaiting one — **ASan/LSan clean and TSan clean** on every one.

### Fixed
- **A voidable no longer nests, and the annotation that nested one no longer miscompiled.** `voidable voidable T` is now simply `voidable T` — there is one absent value, so a second layer of "or nothing" adds no state a program could observe.

  ★ It was reachable, and it was the failure the no-divergence rule exists to forbid. Writing `Define the voidable voidable number x as the entry for "k" in m.` type-checked, ran correctly interpreted, and passed `check --native` — then died at gcc, handing the map's inner voidable struct to a binding that wanted the outer one. Every layer behaved reasonably on its own: the parser recursed on `voidable`, the checker admitted the value because it matched the target's inner type, and the compiler passed an already-voidable value straight through because nothing could ever need wrapping.

  Fixed where the shape is made rather than where it broke: `VoidableType` now collapses nesting in its constructor, so any depth flattens by induction and the invariant the compiler already relied on is true by construction. The whole suite passed unchanged, which is its own evidence — every consumer was already written as though a voidable could not nest.

- **Concurrency and signals inside a `Pull a book on …` block were invisible to the compiler.** Both discovery pre-passes recursed into rabbits, loops, ifs, tries, with-blocks and binds — and neither had an arm for the *book* pull, which is a compile-time scope whose body is still ordinary program text. So the substrate was never emitted, the rabbit never established its context, and a channel declared inside it was refused with *"a channel has to be created inside a rabbit"* — while sitting in one.

  A refusal is a legitimate place to ship, but only when it is *true*; this one was simply wrong, and the same program interpreted fine. It bit hardest with `matrix`, whose type only exists inside `Pull a book on collections.` — so **any** concurrent matrix program hit it.

  Both pre-passes were fixed together rather than only the one that surfaced: a fix that closes the case you noticed is not a fix.

- **A plain value now widens into an optional field.** `a new holder { the maybe 5 }` and `the maybe void` were rejected when the field was declared `voidable number`, even though `becomes` on a local and `return` widened correctly — object and record field slots were the one place the language's single implicit coercion did not reach. Construction, field-set, and a value handed to a user setter now all accept a plain `T` (or `void`) into a `voidable T`, union, or failable field, the way every other assignment does.

  The type checker was the side rejecting these programs; the compiler already carried the widening emitter and now uses it at the same sites, so both backends stay in agreement rather than the checker allowing what the generated C would then reject.

---

## [0.11.0] — 2026-07-28

0.10.0 made Cufet compile. **0.11.0 makes it usable by someone who is not its author.**

There is now a **playground** at <https://zenofbass.github.io/Cufet/> — the interpreter compiled to WebAssembly, so a stranger can run Cufet ten seconds after reading about it, with nothing installed and nothing sent to a server. There is a **VS Code extension**, and `cufet` is an **installed command** rather than a `dotnet run` incantation. Comments are spelled the way every other language spells them.

And there is one new type. `bits` is the first full value type since failures, and the first built entirely in this release: literals, gates, shifts, arithmetic, and conversions.

### Added
**A browser playground**

- **[`playground/`](playground/)** — the interpreter compiled to `browser-wasm` and served as a static page. Nothing executes on a server, deliberately: Cufet can spawn subprocesses and touch the filesystem, so running strangers' programs server-side would be a real security hole rather than a theoretical one. Deployed by GitHub Actions on every push.

- **The editor is Monaco, fed the same TextMate grammar the VS Code extension uses** — through `vscode-textmate` over an Oniguruma engine compiled to WebAssembly, rather than hand-ported to Monaco's own Monarch format. One grammar, so the editor and the page cannot drift apart. It is also what lets a VS Code color theme work at all, since themes are scope→color rules that Monarch could not consume.

- **Cufet runs in a Web Worker, not on the page.** The interpreter executes synchronously, so on the UI thread a non-terminating program would kill the tab outright — and a playground is exactly where someone writes an accidental infinite loop. Stop works by terminating the worker, which is the only thing that can interrupt synchronous WebAssembly from outside; a cooperative flag would need `SharedArrayBuffer` and headers GitHub Pages cannot send.

- Set in **JetBrains Mono** (OFL-1.1) and colored with **Arctic Candy Darker** by [Kenan Salar](https://github.com/KenanSalar) (MIT), both vendored with their licenses. The page chrome is generated from the same theme file as the editor, so the two cannot disagree.

**`bits` — a bit-pattern type**

- **`0x` hex, `0b` binary, `0o` octal literals**, with `_` grouping digits. A value prints in the base it was written in: `State 0o755.` prints `0o755`. No bare-zero octal — `0755` is seven hundred and fifty-five, not 493.

- **`bits` is not `number`, and does not convert to it implicitly.** `0xFF = 255` is a type error. A bit pattern is not a quantity: `0o755` is three permission triples, and treating it as a decimal is a category error. This is what makes the coming bitwise operators well behaved — they will live on `bits` and be absent from `number`, so `not 5` cannot be written and cannot surprise anyone with `-6`.

- **★ Leading zeros are significant.** The width comes from the digit count, so `0xF` is 4 bits and `0x0F` is 8, and they print differently while comparing equal. This is deliberately unlike C, Java, Rust, Go and Python, where the two are identical and width belongs to the declared type. It is what will let `not 0xFF` be `0x00` rather than `-6` — the type is unsigned and never negative.

- **Ceiling is 64 bits**, which covers every C flag set, file mode and address. Wider is cryptography or scientific computing — a different domain, and one for a foreign-function boundary rather than for distorting this type.

**`bits` — the gates**

- **`and`, `or`, `not` and `xor` on bit patterns.** A 32-bit AND *is* 32 AND gates side by side, so the same words serve a `fact` (one bit) and a `bits` value (N of them) — they are already the gate names, already English, and already keywords. Only `xor` is new, and it works on facts too, where it was missing.

- **Gates refuse `number`.** `5 and 3` and `not 5` are type errors: a quantity has no bits to combine. This is what makes `not 0xFF` equal `0x00` — the `-6` that a signed reading of a decimal would produce is now unwriteable.

- **A result takes the LEFT operand's base and width**, because in real bit code the left operand is the accumulator (`flags or MASK`, `flags and not MASK`). So `0xFF and 0b1010` is `0x0A` while `0b1010 and 0xFF` is `0b1010`. Results widen when the value needs more room and never truncate — narrow deliberately with an `and`.

- **Precedence is `and` > `xor` > `or`**, mirroring `&` > `^` > `|`.

- **`and`/`or` short-circuit on facts and cannot on bits** — combining two patterns needs both patterns. The same word taking a different evaluation strategy by operand type is the same deliberate exception matrix arithmetic already makes for `+` and `*`.

- **C's most famous precedence bug is a type error here.** In C, `a & b == c` silently parses as `a & (b == c)` and computes nonsense. Cufet has the same precedence, but the mis-parse yields `bits and fact` and is refused at compile time. Keeping bit patterns out of `number` closes that footgun for free.

**`bits` — shifts**

- **`n shifted left by 3` / `shifted right by 3`.** Shifting is wiring rather than a gate — it moves bits instead of combining them — so it is a trailing transform in the `sorted` / `trimmed` family, not an operator.

- **The amount is a `number`, not bits**, because it counts *positions*: a quantity, like the `3` in `item 3 of s`. It must be whole and non-negative, and both are checked.

- **Left shifts widen, right shifts discard the low bits.** The second is the one place something genuinely falls off, and it is the operation rather than a failure of representation. Unsigned means there is no arithmetic-versus-logical right shift to choose between. Shifting left past the ceiling raises, like a multiply overflow.

- **`left` and `right` are not reserved words.** They are matched by lexeme in this shape only, so `the left of node` and `Define left as 7.` keep working. A binary tree should not have to surrender its field names to spell one operator.

  (In the emitted C, shifting by at least the operand width is undefined behavior, so the generated code writes the answer out explicitly rather than trusting the hardware.)

**`bits` — arithmetic, ordering, and equality**

- **`+ - * / %` on bit patterns, with `/` as integer division** — the same surface meaning something different per operand type, as matrix arithmetic already does. Building a mask (`(1 shifted left by n) - 1`) needs subtraction and address work needs addition, so leaving arithmetic out would have hobbled the type.

- **Ordering comparisons** (`<`, `>`, `<=`, `>=` and the word forms) work on bits, which are unsigned and therefore well ordered.

- **A result with no representation raises**, exactly as division by zero already does: `0x00 - 0x1` would be negative, and `0xFFFFFFFFFFFFFFFF + 0x1` does not fit in 64 bits. Deliberately not value-level failures — a failure would ride in the type as `bits or failure` and force an unwrap after every masking expression, which is why divide-by-zero is not one.

- **Unary minus is refused** on bits, which are unsigned. The message points at `not`.

**`bits` — conversions, completing the type**

- **`n converted to hex` / `to binary` / `to octal`**, and back with `converted to number` or `converted to text`. Postfix transforms, consistent with `converted to text` — the crossing between a quantity and a pattern is explicit in both directions, since there is no implicit conversion.

- **`bits converted to number` can never fail**, because 64 bits always fits a number's 96-bit mantissa. So it yields a plain `number`, not the voidable that `text converted to number` gives. Total one way, checked the other.

- Going the other way **raises** on a fraction, a negative, or a value past 2⁶⁴ — matching arithmetic overflow rather than becoming a voidable, since these are programming errors and a voidable would force an unwrap at every crossing.

- **This is what makes a computed value showable in hex** — `total converted to hex` — which a literal-only notation never could. It recovers the one advantage the rejected display-only design had, while keeping the type.

- `hex`, `binary` and `octal` are not reserved words.

- A full **REFERENCE chapter**, held back deliberately until the type was whole.

**Book vocabulary no longer costs every program a name**

- **Nine words freed:** `at`, `filled`, `guess`, `shuffled`, `rows`, `columns`, `matrix`, `random`, `randomly`. They are now recognized by *shape* in the one position that needs them, and are ordinary names everywhere else — so `Define rows as 5.` and `given (the number rows, the number columns)` both work, in a language where they were previously forbidden.

  A reserved word is taken from every program, whether or not it pulls the book that wanted it. Reserving `guess` for the chance book meant no program anywhere could have a variable called `guess`, and the cost compounded with each book added.

- **`the rows of x` is now resolved by the type of `x`** — a matrix's row count, or a record's field. The parser cannot tell them apart, so the decision moved to the type checker, where `the key of mapping` already lives. A reader never had the ambiguity. **This deleted the `MatrixRows` and `MatrixColumns` AST nodes**, so the change is net less code.

- **Two rules emerged for when a word can go contextual**, and three words fail them:
  - Its shape needs a **mandatory distinguishing token**. `catalog` and `atlas` have optional tails (`a catalog` alone is valid), so nothing separates them from a variable name.
  - A **statement-initial** word must be conventionally lowercase, since statement keywords are capitalized and identifiers must start lowercase. `Seed the chance with 5.` is capitalized, so freeing `seed` would have changed how the statement is written.

  Those three stay reserved, deliberately and for stated reasons rather than by omission.

**`cufet` is a command now**

- Packaged as a **.NET global tool**, so `cufet myprogram.cufe` replaces `dotnet run --project src\App\Cufet.App.csproj -- myprogram.cufe`. The SDK already keeps its tools directory on `PATH`, so installing needs no shell configuration and no administrator rights, and it behaves identically on Windows, macOS and Linux.

  This is also what makes the editor extension useful outside this repository. It looks for a local build first — so your working copy wins while you are developing the compiler — and falls back to `cufet` on `PATH`. Without an installed `cufet`, a `.cufe` file opened anywhere else had nothing to run and got no diagnostics at all.

  The assembly is still `Cufet.App`, so the development build path is unchanged.

- **`cufet --help` and `cufet --version`.** Anything that is not a recognized verb is treated as a filename, so a mistyped verb used to surface as an unhandled `FileNotFoundException` and a stack trace. A missing file now reports the problem and points at `--help`, exiting 2. Tolerable behavior for a `dotnet run` incantation; not for a command people type.

**Editor support — syntax highlighting and error squiggles**

- **`editors/vscode/`** — a Visual Studio Code extension. A TextMate grammar for highlighting, and a checker that turns the front end's own diagnostics into squiggles. No build step and no dependencies: link the directory into your extensions folder and reload. Comments nest in the editor the way they nest in the lexer, string interpolation highlights the expression inside the hole, and `wordPattern` knows that hyphens are identifier characters, so double-clicking `add-edge` selects all of it.

  The grammar assigns *scopes* and never colors — so it fits whatever theme you already use. Articles and prepositions (`a`, `the`, `of`, `to`, `as`, `with`, …) are deliberately given no scope at all: Cufet reads like English because it is full of them, and coloring them would turn every line into a wall of keyword.

  One consequence worth having: because hyphens bind into identifiers, `count - 1` shows the `-` as an operator while `count-1` stays one flat name. The sharp edge is now visible in the editor instead of waiting to surprise you.

- **`cufet check [--json] [--native] <file>`** — lexes, parses and type-checks a program and reports what fails, *without running it*. `Interpret` finds the same errors, but finding them by running the program is not an option for an editor when the program reads input, writes files, or takes a minute.

  Reports as `path:line: error: message` (which the extension's `$cufet` problem matcher parses), or as one JSON object per diagnostic under `--json`, which keeps the multi-line body of a type error intact instead of flattening it. `--native` additionally runs code generation and reports what the native compiler refuses — as **warnings**, not errors, because those programs interpret fine. Exits 0 clean, 1 for problems, 2 if the file could not be read.

### Changed
- **Comments are now `//` and `/* ... */`, replacing `[[ ... ]]`.** Two things drove this. The first is that Cufet had **no line comment at all** — every passing note, every temporarily disabled line, paid for an opening *and* a closing delimiter. That is friction on every line of every program, and it is what a newcomer feels first. The second is conventionality: an unfamiliar delimiter is a cost paid by every reader arriving from any other language, and it buys nothing that `//` does not. Every character of this is a straight swap; no program changes meaning, only its spelling.

  **Block comments still nest.** An inner `/*` opens a nested comment, and the outer one ends only at the `*/` that closes it. C's do not, which is why commenting out a block that already contains a comment silently ends the comment early, lets the rest be read as code, and reports the leftover `*/` as an unexpected character. Rust, Swift and D all nest theirs for exactly this reason, so this is the familiar surface with the better semantics rather than a departure from it. (Nesting itself was added earlier in this unreleased cycle, under the old delimiters.)

  **Division is untouched.** `/` is a single-character token with no lookahead of its own, so a source `//` could only ever have parsed as division by a unary slash — not an expression Cufet has. Nothing valid was taken away, and `6 / 2` and `6/2` both still divide.

  `[` and `]` are now unused in Cufet's surface syntax entirely, and are free for future use.

  Updated with it: the lexer, GRAMMAR and REFERENCE, every example and soundness fixture, the VS Code extension's grammar and language configuration, and the playground's editor config.

- **Documentation restructured so each file answers one question.** ROADMAP.md had grown to 1417 lines and was answering five at once — it listed number-base literals under *Planned* the day after they shipped, and described a REPL as worth considering against a settled decision that a playground beats one. It drifted precisely *because* it restated the other documents.

  **[DESIGN.md](docs/DESIGN.md) is new** and holds the "why" — what Cufet is for, and the decisions that follow from it. ROADMAP.md is now 206 lines and records **only what is not yet done**; when something ships it is deleted from the roadmap, because its record is the changelog entry and its rationale is DESIGN.md. Implementation invariants and known limitations moved to CONTRIBUTING.md. Nothing restates anything else, which is the only thing that actually prevents drift.

---

### Fixed
- **Equality on bits compared base and width as well as value**, so `0xFF = 0x00FF` came back `false` when the two are the same pattern written two ways. Both backends were affected; the runtime representation is a value struct on each side and default structural equality took all three fields. Equality and ordering now compare the value alone — the one place width must not be load-bearing. Introduced by the literals slice, which never compared across widths.

- **The interpreter's entire subprocess test surface only ever ran on Windows.** Fifteen tests hard-coded `cmd` with `/C`, plus `findstr`, so on Linux every one of them turned into a launch failure — `run`, argument passing, exit codes, stderr capture and subprocess pipes had no passing coverage on the platform Cufet's compiler actually targets. The programs are now chosen per-OS in one place, `tests/Interpreter.Tests/PlatformCommands.cs`, so the next test to launch something cannot quietly reintroduce it.

  Found by the first CI run ever executed on this repository, which is the point of having one. One test needed real thought rather than translation: the case asserting each argument arrives as a *separate* OS argument would have passed while testing nothing under `sh -c`, since `sh -c echo passed-arg` makes the argument into `$0` and prints an empty line.

- **A GitHub Actions workflow** now tests the front end and deploys the playground. Its first version carried a `paths:` filter that omitted `tests/`, so the commit fixing the tests it gates on did not trigger it — a filter that skips a run is indistinguishable from one that works, so the filter is gone.

## [0.10.0] — 2026-07-25

The **native compiler** era. Cufet now has two backends: the tree-walking interpreter (the reference implementation) and a compiler that emits C and invokes gcc to produce a real executable. Every committed grammar feature compiles — verified by a mechanical sweep for AST nodes with no codegen references.

The interpreter is the **oracle**: the compiler's test suite compiles each program, runs the binary, and asserts its output equals the interpreter's. Where the two disagreed, one of them was wrong — that discipline surfaced and closed roughly a dozen latent bugs in the language itself, several of which predated the compiler entirely.

### Added
**Comments — `[[ ... ]]`**
- `[[` opens a comment; the first `]]` closes it. Everything between is stripped by the lexer before tokenization — dots, keywords, newlines, and any Cufet syntax inside are all ignored. Single delimiters cover both single-line and multi-line comments.
- Non-nesting in this release: the first `]]` closed the comment regardless of any `[[` inside. (Changed immediately after — see Unreleased.)
- Unterminated comment (`[[` with no `]]` before EOF) is a `LexerException` naming the opening line.
- `[` and `]` are otherwise completely unused in Cufet's surface syntax — zero collision risk with any existing construct.

**The native compiler — `build` and `emit-c`**
- `build <file.cufe>` compiles to a native binary through a C intermediate. `emit-c <file.cufe> [out.c]` emits the C without invoking gcc, for cross-toolchain builds and inspection.
- The entire front end (Lexer → Parser → TypeChecker) is **shared**. A program that type-checks does so identically in both backends; `Cufet.Compiler` consumes the same AST.
- Requires gcc on `PATH`. No external libraries and no compiler flags beyond `-pthread` and `-lm` — the emitted C is self-contained.

**Exact decimal arithmetic in compiled code**
- `number` compiles to `CufetDec`, a self-contained software decimal that is bit-identical to .NET's `System.Decimal` — including round-half-to-even, the 28-digit scale, and overflow behavior. Chosen over `double` (which would have made compiled arithmetic silently disagree with interpreted) and over libmpdec (IEEE-754 decimal, a different format, plus a link dependency).
- Math-book transcendentals (`square root`, `log`, `power`) are double-backed, matching the interpreter, which is itself double-backed. Documented consequence: fractional `power` can differ in the last digit across platforms, because .NET's `Math.Pow` *is* the platform libm. This is genuinely platform-owned, not a divergence to fix.

**The full data model, compiled**
- Text (immutable, arena-allocated), series (per-element-type), maps, records (structural value structs), objects (nominal value structs, with embedding, getters, setters, `unto` methods, named constructors, and value equality), `voidable T`, `T or failure`, matrices, and catalog/atlas (union types).
- Records and objects are C value structs, so Cufet's value semantics fall out of C's assignment-copies rule rather than needing runtime support.
- Unions compile to a tagged struct; `is a <case>` is a genuine runtime tag check. This is the one place the language needs runtime type identity — interfaces do not (below).

**Memory: arenas and escape analysis**
- `Pull a rabbit.` opens an arena; `Done.` pops it. Allocation is a bump-tracked pointer list, thread-local so concurrent tasks never contend.
- Values that would outlive their region are deep-copied into the destination's arena at the point of storage. The type checker computes the destination depth and annotates the store; the compiler performs the copy. Closure captures that escape are copied the same way, including the environment record itself.
- A region is released on every way out of it, not just `Done.` — `return`, `Stop`, `Skip`, `Suppress`, a failure unwind, an exception. Returning a value out of a region hands that region's memory to the caller's instead of freeing it, so the value stays valid and is reclaimed one level out; a long-running loop whose body opens a region stays flat.

**Concurrency — true parallelism**
- Tasks compile to pthreads with a structured join: a rabbit joins every task it spawned before popping its arena, so a task provably cannot outlive its region.
- Channels are mutex/condvar queues. Values crossing a thread boundary are deep-copied through a heap bridge, so the message owns its memory in transit and neither thread's arena is entangled with the other's.
- Streaming pipes run every stage as a concurrent thread. Interrupts use `sigaction` with a minimal async-signal-safe handler plus cooperative checkpoints, so a thread blocked in a channel receive can now actually be woken — something the cooperative interpreter cannot do.
- Compiled concurrent programs are validated against **order-independent invariants** rather than interleaving order, and under ThreadSanitizer.
- **A task can capture any type**, not just numbers, facts, and channels. A captured series, map, object, record, text, or catalog is deep-copied across the thread boundary the same way a channel message is, so the two threads' memory stays completely separate. A task that would *change* anything it captured is refused, and pointed at channels instead: the change could not be seen outside, and two tasks changing one captured value is a genuine race that only shows up once the tasks really run in parallel. This covers plain numbers too, and there it closed a real disagreement — a task doing `tally becomes tally + 5` produced 5 interpreted and 0 compiled, because the interpreter hands task bodies the live enclosing variable while a compiled task writes its own copy. Nothing about a value being small makes the write meaningful; the task still cannot show it to anyone.

**I/O, exceptions, and the standard library**
- Files, streams and `With ... open`, stdin/stdout, subprocess `run`, and shell pipes — compiled to POSIX `fork`/`execvp`/`pipe`/`waitpid` with no shell involved.
- `In case of exception` / `Suppress` compile to a setjmp/longjmp stack over software-detected faults (Cufet's numbers are software decimals, so division by zero is a check, not a hardware trap). Cleanup registries ensure files, channels, and arenas are released across a nonlocal jump.
- Books (`math`, `collections`, `chance`, matrix, `sorted`) are compile-time resolved builtins — no dynamic linking.

**Closures, interfaces, operators, destructors**
- Closures compile to a `{function pointer, environment}` pair; captures are stored by value, which reproduces the interpreter's capture semantics without extra machinery.
- **Interfaces are monomorphized.** Cufet's interface polymorphism exists only at the function-parameter position and the argument is always a concrete conformer, so the compiler emits one specialization per conformer passed. No vtables, no type tags.
- Operator overloading (`+ - * /` on a single object type) resolves at compile time to a direct call — exact nominal match with one candidate, so there is nothing to rank.
- Destructors (`unmaking`) fire at block scope exit, LIFO, on every exit path including `return`, `Stop`, failure propagation, and exception unwind.

### Changed
- **Record and object fields now print in sorted order** in both backends. Previously the construction order was observable, so two structurally-equal records could print differently.
- **Container insertion now copies value types.** Adding a record or object to a series or map copies it, matching `Define` and argument binding. Binding is binding — storing a value into a container is the same operation as naming it.
- **Argument binding copies records and objects**, closing the one site among four that shared them and let a mutated parameter leak back to the caller.
- **Remove-by-value and `contains` use value equality**, not reference identity, so a record equal to the stored one is found.
- **Directory listings are sorted** (ordinal) in both backends; raw OS order is filesystem-dependent.
- **I/O error messages are deterministic templates** rather than the host exception's text, so both backends report identically.
- **`is a` is element-aware for containers.** A `series of text` no longer matches `is a series of number`. The interpreter survived that (it is dynamically typed and simply read the element back); a compiler could not, since it would reinterpret the payload at the annotated type. The check is now answered from the declared type in both backends, which also decides the empty-container case that no runtime value can answer.
- Matrix values now print as `matrix((1, 2), (3, 4))`; the interpreter previously leaked the host type name.

### Fixed
Latent language and soundness bugs surfaced by holding the two backends against each other:

- **Series indexing was unchecked in compiled code** — out-of-bounds was undefined behavior. Now a bounds check that raises a catchable exception with the interpreter's exact message.
- **Exception messages could dangle.** A message allocated in a nested arena was freed by the catch before the handler read it, and the freed block was promptly reused — a message would read back as whatever string was concatenated next. Messages are now allocated in the target handler's own arena.
- **Values escaping a region were a use-after-free on the normal path.** The outward-store invariant covered series, maps, and objects but not `text`, and any value-typed wrapper (a record, a voidable) laundered even a covered type past the check. The test is now structural over the whole shape.
- **Jumping out of a region corrupted the arena stack.** A `return`, `Stop`, `Skip`, `Suppress`, or failure unwind that left a `Pull a rabbit` skipped the rabbit's `Done.`, so the arena depth was left one level too high — climbing by one on every such exit until, after 64 of them, the next region pushed past the end of the arena table. Any program with a helper that returns from inside a region and is called in a loop crashed. Regions now unwind alongside files, handlers, and destructors on every exit path: a jump that carries nothing out releases them, one carrying a failure message moves the message outward first, and a `return` hands its region's memory to the caller's — never copying, because a returned value may be the caller's own and the two backends must keep sharing it.
- **A container living outside a region, grown from inside one, was freed with that region.** Adding to a `series of number` or a `map from number to number` declared outside a `Pull a rabbit` moved the container's own storage into the rabbit, so it dangled after `Done.` — even though every element was a plain value. `examples/parallelsum.cufe` was a use-after-free. Two things hang off the escape annotation, copying the stored value and relocating the container's growth, and it was gated on the condition only the first needs.
- **A map key built inside a region and stored in a longer-lived map was freed with that region.** A map is the only place in the language that stores two values at once, and only the value half was ever checked for escape.
- **Some refusal messages talked about the compiler's internals instead of your program.** Trying to await one task's result from inside another reported `'TaskHandleType' is not yet supported by the compiler (slice 5B: records + objects + text)` — an internal class name, an internal slice number, and a list of unrelated features. It now says that a task cannot await another task's result yet, names the task you referred to, and tells you to await it from the rabbit body or pass the value through a channel. The same pass removed every other mention of internal slice numbers from user-facing errors, and gave every type a real Cufet name, so no message prints an implementation class name any more — the few remaining "this construct isn't handled" fallbacks now name the construct in the language's own words.
- **`range` could not be used as a value.** `range 1 to 5` worked as the thing a `For each` loops over, but not as something you could name — `Define halves as range 1 to 2 counting by 0.5.`, an example in the reference itself, would not compile. It now produces a series like any other expression, using the same stepping and direction logic as the loop form so the two cannot drift apart. A `counting by` step that computes to zero or a negative number now also raises the same error compiled as interpreted, instead of looping forever; a literal zero was already caught before the program ran.
- **An empty collection did not know what it was meant to hold.** `is a` recurses into a collection's elements to answer precisely, but an empty one has no elements — so an empty `series of text` answered yes to `is a series of number` as readily as to its own type. That was only reachable through a catalog, where the declared type cannot narrow it, and it made compiled and interpreted programs take different branches, so narrowing a catalog that could hold two different collection types was refused outright. Collections now remember the element type they were created with, so an empty one answers from that. Both backends agree, and the refusal is gone.
- **Pipe stages were never type-checked against each other — or, in a consumer's case, at all.** `for each n from the input:` gives the iterator no type, so a stage's input type can only come from the stage before it, and nothing was carrying it across. A producer emitting numbers into a stage that treated them as text got past the front end entirely and failed much later and much worse: interpreted, as a raw .NET exception with a stack trace; compiled, as a `gcc` error about generated C. The type checker now walks each pipe in order, carries every stage's output type into the next as its input, and checks the body against it — so the mismatch is an ordinary Cufet type error on the offending line. Reusing one stage function at two different element types is now also a front-end error rather than a compiler-only refusal.
- **Ctrl-C was ignored while a task was running.** Only the main thread and streaming-pipe stages had somewhere to unwind to, so an interrupt inside a `Have rabbit start a task` body did nothing at all — and the main thread, waiting at the rabbit's `Done.`, never looked at the interrupt flag either. The program simply kept going. Tasks now unwind like any other thread: the task stops where it is, its destructors run and its files close, the rabbit reaps it at the join, and the program exits. A task blocked waiting on a channel used to treat the interrupt as "the channel closed" and carry on with a value it never received; it now stops. Awaiting a task that was interrupted no longer reads from nothing. Streaming-pipe stages, which could already be interrupted, now run their destructors and close their files on the way out too.
- **Closures that only wrote to a captured variable never captured it**, and a nested lambda parameter could mask a same-named outer variable across the whole enclosing body. Both emitted an undeclared C variable.
- **If/While conditions with preparatory steps were never flushed**, miscompiling any condition that needed one (environment variable, map lookup, channel delivery).
- **Guard-return narrowing** (`If n is void, return failure.` then using `n` as a plain `T`) now works in both backends — the natural error-handling idiom the docs lean on.
- Failure propagation inferred the wrong result type for non-numeric inners; task result types fell back to `number` for reference results.

### Notes
- Some compiler tests are Linux-only: POSIX features (concurrency, subprocess, signals) cannot be built by mingw, and the sanitizer runs are Linux-only.
- Compiled concurrent programs are genuinely parallel, so the interpreter's deterministic interleaving is not a specification. Concurrency tests assert order-independent invariants.

---

## [0.9.0] — 2026-07-03

The complete concurrency core is built, sound, and hardened by five tests programs. All test findings are resolved. The interpreter-era language is now complete — native backend is the next era.

### Added
**★ Cooperative concurrency core ★ — the headline**
- **Scheduler (`CufetScheduler`)** — cooperative, C# async/await, custom `SynchronizationContext`. All continuations routed to a single per-thread FIFO queue; no interpreter-internal data races. Sequential programs run unchanged.
- **Structured tasks** — `Have rabbit start a task [as <name>]: … Done.` Spawn + join-at-Done. A task cannot outlive its spawning rabbit. Sound by construction: inherits the region model's outward-only invariant — no new soundness machinery. `TaskLocalSeriesCannotEscapeToOuterScope` confirms the static error fires from inside a task body.
- **Channels** — `a channel of T`; `Send <value> through <channel>.`; `the delivery from <channel>` (→ `voidable T`; void on closed-empty channel); `Close <channel>.` (idempotent; send-after-close is a runtime error). **Values deep-copied at send** — the cross-task aliasing guarantee. Type-checked: wrong type to Send, non-channel to Send/delivery/Close are all static errors.
- **Task results** — named tasks may `return <value>.` inside their body; `the awaited result of <name>` collects the result. Suspends if the task is running; immediate if already done; cached on double-await. Fallible task results (`return a failure …`) infer `T or failure`; unhandled fallible result is a static error. Void-returning tasks cannot be awaited for a result (static error).
- **`Yield.` + SIGINT-at-yield** — `Yield.` is a cooperative scheduler yield and interrupt checkpoint. The scheduler drain loop checks `_interruptRequested` at each dequeue; blocked receives and awaits also wake on interrupt. Programs that yield naturally are interruptible without polling. Renames `an interrupt has been requested` → `an interrupt is requested` (old form is a parse error).

**Streaming task pipes**
- **Task pipes** — `producer | consumer.` pipelines two or more `void`-returning functions. `output <value>.` (contextual keyword inside a stage) emits to the implicit output channel; `for each <name> from the input, repeat:` reads from it. Producer runs to completion, then consumer drains. Stage references may be variables holding function values.
- **Subprocess pipe enhancement** — `run "a" | run "b"` in expression position returns a result record (`output`, `errors`, `exit-code`). Exit code is the rightmost non-zero stage. Launch failure is a catchable Cufet failure; non-zero exit is observable but not auto-fatal.

**Map key value-type constraint**
- Map keys must be value types (`text`, `number`, or `fact`). Declaring a map with a reference-type key (object, series, map) is a static `TypeException` with an educational message explaining why reference identity breaks under deep-copy (lookups silently always-miss; the map behaves empty, computing wrong answers with no error). Runtime guard in `ExecuteMapSet` as a safety net for any dynamic path that reaches runtime. Root cause of the Dijkstra silent-wrong-answer bug.

**Trap-cleanup sweep**
- `true` / `false` — fact literals; `return true.` and `if flag is true` now work without defining `true`/`false` as variables.
- Ordinals (`first`, `second`, …, `tenth`, `last`) are now contextual identifiers — recognized as positional accessors only in `the <ordinal> of <series>` shape; valid as variable names, parameter names, and field names everywhere else.
- Negated word-comparisons — `is not greater than`, `is not less than`, `is not N or more`, `is not N or less` are valid in both condition and expression position.
- Comparison unification — symbol forms (`= < > <= >=`) and word forms (`is`, `is greater than`, etc.) work in **both** condition and expression position. The positional restriction is retired; word forms remain idiomatic in conditions.
- `=` in a stand-alone statement now produces an educational error ("did you mean `becomes`?") rather than a confusing parse failure.
- Top-level data referenced inside a top-level function now produces an educational error naming the variable and explaining the scoping rule.

**Series literal in expression position**
- `a series of number with (1, 2, 3)` is now valid in expression position (as a function argument, in `but void is (…)`, etc.). Found during the channel-deepcopy testing; wired into `ParseCorePrimary`.

### Changed
- Test count: 1187 interpreter + 140 lexer (1327 total). New tests live in dedicated files: `SchedulerTests`, `TaskSpawnTests`, `ChannelTests`, `TaskResultTests`, `YieldTests`, `PipeTests`, `ComparisonUnificationTests`, `BooleanLiteralTests`, `OrdinalIdentifierTests`, `NegatedWordComparisonTests`, `EqualSignStatementErrorTests`, `TopLevelDataScopeErrorTests`.
- ROADMAP.md: concurrency + pipes moved from Planned to What's built; concurrency arc narrative added to Design decisions; forward roadmap updated (native backend is next); Known minor issues concurrency/SIGINT sections updated; test count and table updated.
- README.md / REFERENCE.md: bumped to 0.9.0.

### Test campaign (five test, every finding resolved)
| Program | Finding | Resolution |
|---|---|---|
| `parallelsum` | Top-level function can't read top-level `Define` data | Educational runtime error explaining the scoping rule |
| `channel-deepcopy` | Deep-copy safety validated under nested structures | ✅ guarantee earned; also found series-literal-in-expression gap → wired into `ParseCorePrimary` |
| `subprocess-pipes` | stderr silently discarded; exit codes silently ignored | `errors` field added to result record (F2); result record with `exit-code` (F1) = command substitution |
| `work-queue` | Coordination correctness validated; fan-out distribution imbalanced under cooperative scheduler | ✅ correctness confirmed; fan-out imbalance is a named interpreter-era characteristic → "verify at native" note |
| `dijkstra` | Silent object-as-map-key miss (reference identity lost under deep-copy) | Map keys constrained to value types (Option C — educational type error) |

The recurring signal: every finding was a gap, ergonomic wart, or interpreter-era characteristic — never a core soundness or correctness bug. The foundations held; the programs sanded edges.

---

## [0.8.0] — 2026-06-28

The deferred-features ledger is cleared and the region model is sound. This release closes all six items from the gap-list, completes the three-hole adversarial soundness arc, and ships matrix arithmetic as the first exercise of operator overloading.

### Added
**Eagér type resolution — ObjectType placeholder leak killed**
- Parser-created `ObjectType` shells (used in annotations) no longer leak into type inference. `ResolveParamType` is now fully recursive (recurses into `SeriesType`, `VoidableType`, `FailureType`, `MapType`, `FunctionType`, `RecordType`, etc.). `Pass2ResolveTypes` eagerly resolves all type references inside `_objectDefs` after hoisting, so no placeholder survives to inference time. `InferType` wraps its result through `ResolveParamType` as a final backstop. Book-introduced types (`matrix` after `Pull collections`) resolved correctly in all positions.

**`is more than` educational error**
- Using `is more than` in a condition (instead of `is greater than`) now produces a targeted compile-time diagnostic explaining the correct keyword, rather than a confusing parse error.

**Series operations unified to IExpression**
- All five series AST nodes (`SeriesLength`, `SeriesAdd`, `SeriesRemoveAt`, `SeriesRemoveValue`, `SeriesSet`) now hold `IExpression Series` instead of `string SeriesName`. Series operations now work directly on possessive expressions (`one's cards`), eliminating the alias-preamble pattern inside object methods. Parser uses `ParseCorePrimary()` for the series target (not `ParsePostfix()`, which would have greedily consumed postfix operators). TypeChecker throws a static error for `Add x to (a+b)` and similar non-series targets.

**Parser keyword-allowlist (Approach C)**
- `IsNamedAccessPattern()` lookahead exclusion list replaced by a principled set-based check: any token that is not `Identifier`, `Category`, or `Key` is excluded as a field name. Two narrow exceptions: `Category` (for `the category of the failure`) and `Key` (for `the key of mapping`). No new keyword can ever mis-fire as a field name — the n-queens `the series of number board` class of bug is dead. Approach B (explicit type-annotation contexts, the proper architectural fix) is tracked as deferred pre-native parser-hardening.

**`chance` book — effectful randomness**
- `Pull a book on chance.` enables: `a random number from low to high` (whole numbers; `low > high` runtime error), `a random item from series` (→ `voidable T`; empty → void), `randomly shuffled series` (non-mutating Fisher-Yates copy), `a random guess` (50/50 fact). `Seed the chance with N.` reseeds for reproducibility. Per-interpreter RNG for free test isolation. `chance` is intentionally separate from `math` — effectful vs. pure is a named structural distinction. Dedicated AST nodes (not book-function dispatch) give access to the interpreter's `_rng` instance field.

**`Pull … Done.` unification**
- Books, rabbits, and other acquired resources share a unified `Pull <thing>: … Done.` scoped-block syntax. `Pull a book on X.` (dot) remains the scope-local form. Plural form: `Pull books on X, Y, and Z.` pulls multiple books in one statement. `Pull` scope is hoisted correctly for nested declarations.

**Value-vs-reference `Define` semantics documented**
- The principled split (records/objects: value-typed, copy on assignment; series/maps: reference-typed, share the live instance) is now explicitly documented in GRAMMAR.md and REFERENCE.md, including the `Define alias as original.` vs. `Define copy as original.` disambiguation.

**Region-model soundness — three-hole adversarial arc**
- Three holes in the outward-only invariant were found adversarially and closed. See DESIGN.md for the full narrative. In brief:
  - *Hole #1 (function-call depth laundering):* `ReturnDepthSignature` on `FunctionType`, computed by `ComputeReturnDepthSignature` at `CheckBind` time; `ValueDepthOf` reads the signature and takes `max(subset)` of argument depths.
  - *Hole #3 (methods/getters residue of #1):* same machinery extended to method/getter bodies with receiver as a depth source (`ReceiverDepthIndex = -1`); `_possessiveDepthCache` / `_rnaDepthCache` populated from `InferPossessiveAccess` / `InferRecordNamedAccess`.
  - *Hole #2 (capture-store laundering):* `TypeInfo.IsParameter` flag set at all parameter-registration sites; nested-scope import upgrades any captured `IsParameter && IsReferenceType` to `RabbitDepth = int.MaxValue`; existing `CheckRegionStore` rejects the outward store with no new logic.
  - No known remaining pre-native soundness gaps.

**Matrix arithmetic (+, -, *) — collections-book operator overloads**
- `m + n` — element-wise addition; identical dimensions required; `matrix or failure` (category `"dimension-mismatch"`).
- `m - n` — element-wise subtraction; identical dimensions required; `matrix or failure`.
- `m * n` — matrix product (standard triple-loop dot product); requires `left.columns == right.rows`; yields `m×p` from `m×n * n×p`; `matrix or failure`.
- All three are strictly fallible: must be inside `Try to:` or `but on failure
  <default>`, else a static `TypeException`. Scope-locality enforced by type:
  `MatrixType` only in scope inside `Pull a book on collections.`.
- `matrix / matrix` falls through to "arithmetic requires numbers" type error (matrix inversion deferred; will be a named `collections` function if added).

### Changed
- Test count: 1003 interpreter + 140 lexer (1143 total).
- ROADMAP.md: operator overloading and matrix arithmetic moved from Planned to What's built; chance and Pull mechanism documented in What's built; soundness arc added to Design decisions; forward roadmap updated.
- README.md / REFERENCE.md: bumped to 0.8.0.
- GRAMMAR.md §5: matrix arithmetic section added (operators, dimension rules, fallibility, not-defined cases).

---

## [0.7.0] — 2026-06-23
### Added
- **Operator overloading** — user-defined `+`, `-`, `*`, etc. for object types; fallible overloads (`T or failure`) supported; strict-fallible rule enforced at call sites.
- **Books / `Pull` mechanism** — `Pull a book on <name>.` scope-local import; `BookType` with possessive member access; bundled books registered statically.
- **`math` book** — `absolute value`, `square root`, `floor`, `ceiling`, `round`, `log`, `power`, `sine`, `cosine`, `tangent`, `pi`, `e`; partial functions return `voidable number`.
- **`collections` book — `matrix` type** — literal `a matrix with ((r1), (r2), …)`; `the item at (row, column) of m` (1-based); `a matrix with N by M`; `the rows of` / `the columns of`; type annotation `the matrix m`. Op-set (arithmetic) deferred to 0.8.0.
- **Possessive chaining and multi-word book member names** — `math's absolute value of x`; `of (e1, e2)` multi-arg form.
- **Parser restructure** — `ParseCorePrimary` / `ParsePostfix` / `ParseNegation` split to fix postfix-eating in recursive target-of parses.
- **`_typeScopes` parallel scope chain** — enables type-introducing books; `RegisterScopedType` / `TryLookupScopedType` helpers; always in sync with `_scopes`.
- **Destructors / RAII** — `Bind unmaking a <type> to <name>:` fires in LIFO order at scope exit; infallible; one destructor per type.
- **Named constructors** — `Bind making a <type> to <name>[, given (…)]:` and fallible form `Bind making a <type> or failure to <name>:`; called via `Cast`.
- **Getters and setters** — `Get <name> as <type>:` / `Set <name> given (…):` inside object bodies; uniform access property; `unto` forms for outside-body declaration; setter self-write bypass.

---

## [0.6.0] — 2026-06-21
### Added
- **Union types and narrowing** — `(A or B or C)` closed unions; `is a <type>` / `is not a <type>` runtime type tests; in-branch narrowing; narrowing by elimination in `Otherwise`; open unions (`catalog`, `atlas`); `catalog` (heterogeneous series) and `atlas` (heterogeneous map).
- **Object interfaces / polymorphism** — `Define <name> as an interface for {…}`; explicit conformance (`and <interface>` on object definition); static conformance check; interface type as parameter type.
- **`unto` methods** — methods declared outside the object body; hoisted / order-independent; identical in every way to nested methods.
- **String interpolation** — `{expr}` inside string literals; lexer-side split; desugars to `joined to` / `converted to text` chain; `\{`/`\}` for literal braces.
- **`or pass the failure off`** — failure propagation operator; propagates to the caller (which must itself return a failable type).
- **`In case of exception`** — runtime exception handler; `the exception` binding; `Suppress.` to swallow; default re-raise.
- **Embedding / composition** — `and as a <type>` on object definition; transitive member promotion; flat construction; embed-handle escape hatch; collision → error.
- **Cooperative SIGINT** — `an interrupt has been requested` / `Acknowledge the interrupt.`; per-signal flag; not preemptive (preemption deferred to concurrency arc).
- **Directory traversal** — `the contents of the directory path`; `the path "x" exists` / `is a directory` / `is a file`.
- **Environment variables** — `the environment variable "NAME"` → `voidable text`.
- **`permanently` constants** — trailing adverb; shallow; static enforcement only.

---

## [0.5.0] — 2026-06-20
### Added
- **File I/O** — `read all from the file <path>`, `read all lines from the file
  <path>`, `write … to the file <path>.`, `append … to the file <path>.`; failure
  categories `"not-found"`, `"permission-denied"`, `"disk-error"`.
- **File streams** — `With the file <path> open for reading/writing as <name>: … Done.`; RAII scoped; direction statically enforced.
- **Process execution** — `run <program>` / `run <program> with arguments (…)`; result record (`output`, `errors`, `exit-code`); `result or failure`; no shell injection.
- **Standard input** — `read a line from the input` (→ `voidable text`), `read all from the input`, `read all lines from the input`; `the input` pre-defined.
- **Voidable type + narrowing** — `void`, `voidable T`; `is void` / `is not void`; variable-level narrowing; `but void is <default>` inline fallback; `VoidableType` in the type system.
- **`failure T` and `Try to:` / `In case of failure:`** — failable values; inline `but on failure <default>`; block form with both handlers; `a failure "message" of category "tag"` literal; strict-fallible enforcement.
- **Text → number conversion** — `converted to number` → `voidable number`; always failable by type.
- **Text operations** — `split by`, `contains`, `the position of … in …` (→ `voidable number`), substring (`the characters from N to M of`, `the first/last N characters of`, `to the end of`); `replace <old> with <new> in <text>`; `in uppercase` / `in lowercase`; `trimmed`.
- **String escape sequences** — `\n` `\t` `\r` `\\` `\"` `\{` `\}`.
- **Range stepping** — `range 1 to 10 counting by 2`; positive magnitude; direction from start/end; endpoint included only if step lands exactly.
- **`Define a shadow x`** — deliberate shadowing opt-in.
- **Closures and lambdas** — `a function given (…): … Done` anonymous function expressions; inferred return type; same capture rule as closures.
- **Records** — `a record with (…)`; positional + named fields; structural typing; value semantics (deep copy); record shapes in annotations; empty `series of records like (…)`.

---

## [Pre-0.5.0]

The core language was established in versions 0.1.0–0.4.x:
- **0.1.x** — `Define`/`becomes`, arithmetic, `State`, conditionals (`If`/`Otherwise`), `While`, `For each`, `Stop.`/`Skip.`; lexical scope; `Done.`-bounded blocks.
- **0.2.x** — Series (homogeneous, mutable, `Add`/`Remove`, ordinal access, `sorted`); maps (`a map from T to V`, `the entry for K in M`, `has a key for`); ranges.
- **0.3.x** — Functions (`Bind`); recursion + depth limit; first-class function values; function types in annotations.
- **0.4.x** — Objects (nominal typing, `Define object`, `a new T {…}`, methods, `Cast`, possessive access, value semantics); `joined to` / `converted to text` / `the length of`; maps fully rounded out; voidable-valued maps.
