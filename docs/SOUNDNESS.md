# Soundness of the region model

*Written 2026-11-13 against the checker and compiler as they stood at 0.29.0, and updated as each hole was closed and as more of the language was brought in, most recently on 2026-12-16.*

This document answers one question: **can a program that passes `cufet check` read memory after the `Done.` that freed it?**

**Where it stands.** Nineteen small programs were found that passed `cufet check` at 0.29.0, ran correctly interpreted, and read freed memory when compiled. They came from four places where the rules assumed something that is not true (section 4), and three more turned up while those were being closed (`holds-1`, `holds-2`, `text-1`). All four have been closed, and none of the twenty-two reads freed memory now on either compiler: thirteen are refused by `check`, and nine run right on both backends. What the closing is checked by, and what it is not proved for, is in sections 7 to 9.

A twenty-third, `result-5`, was found on 2026-11-19 by the model's programs run against the real tools, and is refused now. A function made its parameter's name a new series and returned it, and the result was judged as long-lived as the argument. Twenty-five of the twenty-six programs that search turned up had this shape. The last kept an item of a rabbit's series in a name outside it, which the compiler copies out, and ran right; the model does not know that copy.

Constants, chases and sets came after that, on 2026-11-24 and 25, out of none of the four: no rule had mentioned them, and the model and the random programs have none. They are at the end of section 4.

O2 and O4 as built did not hold at a call, in seven places. Found on 2026-11-25 by the random programs, once they wrote more of the language, and then by hand, and closed the same day. They are at the end of section 4, under *At a call*.

Objects were brought into the proof on 2026-12-09: their rules are in section 5, the proof in section 6, and the searches in section 7. The real checker refused every unsafe program the model made with them, and nothing was found to close. Loops, recursion, failures, function values, failures passed on to a caller, maps and tasks followed on 2026-12-10, the same way. Tasks found one more hole, closed the same day: section 7.

The rest of the document is in three parts.

1. **What is wrong.** Section 4 sets out the four obligations, with the programs that break each and what each does now. The programs are in [soundness/probes/](soundness/probes/).
2. **A repaired set of rules is sound, for a core of the language.** Section 5 gives the rules, section 6 proves that a program they accept never reaches freed memory.
3. **The proof is checked by machine, twice.** A small executable model of the compiled runtime and of both sets of rules is in [soundness/model/](soundness/model/), and searches over it look for a program the rules accept and should not. The theorem of section 6 is also proved in Lean 4, in [soundness/lean/](soundness/lean/), so that its steps are checked by a program and not only by a reader. Section 7 gives both, and section 9 what has been built from the model and what is left.

---

## 1. The claim

DESIGN.md states the invariant as *a value may escape to a longer-lived region but never inward to a shorter-lived one*. The interpreter does not need it: its values are garbage collected. The compiled program does, so the property worth proving is about the compiled program:

> **Safety.** A program the checker accepts never reads or writes an object after the arena holding it has been freed.

## 2. What the compiled runtime does

The proof stands on five facts about the generated C. Each was read from the code generator, not assumed. They are given as they were at 0.29.0, because that is the runtime sections 4 to 7 are about. F4 has changed since, and the change is described under it.

| | Fact | Where |
|---|---|---|
| F1 | There is one stack of arenas per thread. `Pull a rabbit.` pushes one, `Done.` frees the top one and everything allocated in it. | `cufet_arena_push`, `cufet_arena_pop` |
| F2 | **A function call pushes no arena.** What a function allocates lands in whatever arena was on top when it was called. | `EnterFrame`: "a plain call pushes no arena" |
| F3 | A `Return` out of one or more rabbits does not free their arenas. It hands their blocks to the arena below. | `cufet_arena_merge_down` |
| F4 | A series is a pointer to a header, and the header points at a buffer. Binding or passing a series copies the pointer, so two names share one series. Growing a series allocates a **new buffer in whatever arena the allocator currently points at**. | `cser_N_new`, `cser_N_ensure` |
| F5 | The allocator points at the top arena, unless a store has set an override to a chosen depth for its own duration. | `cufet_alloc_override`, `EmitStoreWithEscape` |

F2 and F4 are the two that matter most. F2 means a depth written down inside a function is relative to wherever the function happened to be called. F4 meant a series that was made outside a rabbit could have its buffer moved into the rabbit by a single `Insert`.

**F4 now.** A series header, a map header (a set is stored as one) and a chase header record the arena it was made in, and growing it allocates the new buffer in that arena whatever rabbit is open (`cufet_arena_here`, `cufet_arena_alloc_in`). An arena is its own heap block, so it can be named; and an arena that a `Return` merges into the one below (F3) stays behind as a stub that forwards to where its blocks went, so a series carried out of a rabbit still finds the right place. Section 9 has the reason it has to be the arena and not its depth.

## 3. The core language

The proof is about a small language that keeps what makes regions hard and leaves the rest out.

```text
type       number | series of number | series of series of number
             | box | crate | series of box
             | void function given (the series of series of number) | a series of those
             | map from number to series of number
             | text | series of text
             | node | series of node | pouch | holder
             | map from text to series of number
             | map from number to map from number to series of number | map from number to box
object     Define object box with (the series of number items).
           Define object crate with (the box inner).
           Define object node with (the series of node kids).
           Define object pouch with (the map from number to series of number rows).
           Define object holder with (the void function act given (the series of series of number)).
value      5 | a name | a series of T          (a new, empty one)
             | item 1 of x | cast f on (x, ...)
             | a new box { the items value } | a new crate { the inner value }
             | b's items | c's inner
             | a function given (the series of series of number q): ... Done
                                       (written only as a Define's value or a Return's)
             | cast h on (x, ...) or pass the failure off
             | cast h on (x, ...) but on failure value
             | (the entry for k in m) but void is value     (k is 1 or 2)
             | "t{1}"                  (a text, made where it is written)
             | a new node { the kids value } | a new pouch { the rows value }
             | a new holder { the act g }           (g a name holding a function value)
             | n's kids | p's rows | h's act | item 1 of n's kids
             | (the entry for k in p's rows) but void is value
             | "k{1}"                  (a text key, made where it is written)
             | (the entry for key in m) but void is value     (m keyed by text)
             | the value of r | the key of r                  (r a loop's row over a map)
             | the message of the exception        (a text, in an exception handler)
statement  Define x as value.          x becomes value.
           Insert value into x.        Item 1 of x becomes value.
           Insert value into item 1 of x.
           b's items becomes value.    c's inner becomes value.
           Insert value into b's items.
           Pull a rabbit. ... Done.    If ...: ... Otherwise: ... Done.
           Return value.               State x.          Cast f on (x, ...).
           Cast m on (b, x, ...).
           While ...: ... Done.        For each r in x, repeat: ... Done.
           Stop.    Skip.              (in a loop)
           Try to: ... Done. In case of failure: ... Done.
           Cast failing on ().         (in a Try: a call that fails, or not)
           Cast g on (x).              (g a function value)
           Cast h on (x, ...) or pass the failure off.
           Cast failing on () or pass the failure off.     (in an h, outside any Try)
           Try to: ... Done. In case of exception: ... Done.   (its handler may end `Suppress the exception.`)
           Cast raising on ().         (raises an exception, or not; anywhere)
           In m, the entry for k becomes value.
           n's kids becomes value.    p's rows becomes value.    h's act becomes value.
           Insert value into n's kids.
           In p's rows, the entry for k becomes value.
           Cast the act of h on (x).
           In m, the entry for key becomes value.            (m keyed by text)
           Remove k from m.            For each r in m, repeat: ... Done.
           Have rabbit start a task as t: ... Return value. Done.     (straight inside a rabbit)
           Define x as the awaited result of t.
           Define c as a channel of T.
           Have rabbit start a task: ... Send value through c. Close c. Done.
           Define x as (the delivery from c) but void is a T.
function   Bind T to f, given (...): ... Done.     first-order, sees no outer names, may call itself
           Bind T or failure to h, given (...): ... Done.  a function that may fail
           Bind void to m unto box, given (...): ... Done.     a method; `one` is the box it is cast on
```

Kept: sharing of a series between names, series inside series, rabbits to any depth, functions that are handed series and may store into them, functions that return series, a `Return` from inside a rabbit, and a branch whose arms leave a name pointing at different things. And objects: an object copied whole wherever it is stored while the series it holds is shared, an object with two fields that each lead to a series (`the series of number spare` beside `items`), an object inside an object, a series of objects, and a method that changes the very object it is cast on. And control: a loop that runs its body any number of times and is left by `Stop` and `Skip`, a function that calls itself, and a call that fails into a `Try`'s handler, each leaving rabbits early. And function values: a function with no name that captures the names around it and stores into them or into what it is given, kept in a name, a series of functions or handed back, and handed to a function that casts it. And failures that leave a function: passed off to its caller from inside its rabbits and loops, on up through callers that pass it off too, into a `Try`, or replaced by a default with `but on failure`. And maps: a map whose values are series, stored into by key, which replaces a value or grows the map, and read by key with a default. And tasks: a task started in a rabbit, which reads what it captured, a function value included, makes and changes its own, and hands a series back, awaited or through a channel. And text: a text made where it is written, kept in a name or a series of text, handed to a function and back, and stored further out than it was made. And objects of three more shapes: one that holds itself through a series (`node`, a tree to any depth), one that holds a map (`pouch`), and one that holds a function value (`holder`). And maps of other shapes: a map with text keys, a map of maps, a map of objects, a loop over a map, and removing a key. And function values of other shapes: one that gives a series of number back, one written inside another, and one that casts a function value it captured. And exceptions: raised anywhere, inside a function too, out through calls and rabbits to a `Try` with an exception handler, which suppresses it or raises it again, and the message of one stored further out than its `Try`.

Left out, and so **not covered by the theorem**: maps of the shapes section 8 names, function values of the types section 8 names, a task changing what it captured through a function value it reached through a series, an exception in a task that sends through a channel, a holder handed to a function or handed back, a method on a node, a pouch or a holder, and objects of other shapes than these. Section 8 says what each would need.

## 4. The checker's rules, and the four obligations they do not meet

The checker gives every name one number, the rabbit depth of its `Define`, and a parameter the number 0. A store is refused when the value's number is greater than the target's (`CheckRegionStore`). Only a series, map, object, matrix, channel or address can be refused; text, and anything wrapped in a record, never is. When a value is not refused but is deeper than its target, the compiler is told to copy it into the target's arena and to point the allocator there for the store (`EscapeDepthFor`).

One number is asked to do two different jobs. When a name is **read**, the number has to be an upper bound: the object is no deeper than this. When a name is **stored into**, the number has to be exact: the object lives in precisely this arena, because that is where its new contents and its new buffer must go. A number that is right as an upper bound is not right as a location, and most of what follows is that one confusion.

Any set of rules that is going to be sound has to meet four obligations. At 0.29.0 none was met completely. All four are met now.

### O1. What is read must not be deeper than the checker thinks

*Met, in both checkers. What a call hands back is as deep as the call, unless all of it comes from the function's parameters; `it` in a `Judge` is as deep as its subject. What follows is how it was.*

*Broken by a call's result.* A function that makes a series and returns it is taken to return it at depth 0. By F2 it was allocated wherever the call happened, which inside a rabbit is the rabbit.

```text
Bind series of number to make-it:
    Return a series of number with (1, 2, 3).
Done.
Define outer as a series of number.
Pull a rabbit.
    outer becomes cast make-it on ().       accepted; outer dangles after Done.
Done.
```

The return-depth signature (DESIGN.md, hole #1) repairs the case where a function returns its *parameter*. It does not help here, because nothing flows from a parameter, and it has gaps of its own: the walk that computes it does not enter a `Judge`, does not see a parameter that was `Insert`ed into the series being returned, and treats an object literal as fresh whatever is put in it. *Also broken by a binder:* the `it` of a `Judge` arm is registered with no depth and so reads as 0.

### O2. A store needs to know exactly where its target lives

*Met, in both checkers, for a series, a map, or an object holding one: a store is judged against how long-lived its target really is, not against where the target's name was defined (section 9). Not needed for growing a series or storing a number in it: a series finds its own arena. What follows is how it was.*

*Broken by a second name.* `Define alias as keeper.` inside a rabbit gives `alias` the rabbit's depth, though the series it names lives outside. A store through `alias` is then checked against the wrong depth, and passes.

*Broken by a target that is not a plain name.* `Insert x into b's items` takes the target to live at the current depth (`ContainerDepthOf`), which is the one depth that can never refuse anything.

*Broken by an element.* A row of a table can have been made further out than the table. The `For each` name is given the table's depth and `item 1 of table` the current depth, and growing the row then moved its buffer to an arena that ends before the row does. That one is fixed, since a row grows where the row lives. Storing a *series* into such a row is still checked against the wrong depth.

### O3. A series must grow in its own region

*Met, in the runtime (F4 now).*

At 0.29.0 a growing series got a new buffer wherever the allocator pointed, and the allocator was only redirected when the checker thought the *value* was deeper than the target. So an outer series, given an outer value, inside a rabbit, grew into the rabbit:

```text
Define word as "in" joined to "ner".
Define names as a series of text.
Pull a rabbit.
    Insert word into names.                 accepted; names' buffer was freed at Done.
Done.
```

Nothing here uses a function or a second name. The model found this one; it was not among the programs written by hand.

### O4. What a function stores into its parameters is its caller's business

*Met, in both checkers and both compilers. A series, a map, or an object holding one: what a function stores into what it is given is recorded as its body is checked and judged at each cast. A text: copied, when the program runs, into the region the target lives in (section 9). What follows is how it was.*

Inside a function every parameter has depth 0 and so does every series the function makes. By F2 the second is really the caller's current arena and the first can be anything outside it. A function that stores what it made into what it was given checks clean on its own and is unsafe from any call site that sits inside a rabbit and passes something from outside.

```text
Bind void to push-into, given (the series of series of number bag):
    Define fresh as a series of number with (1, 2, 3).
    Insert fresh into bag.
Done.
Define keeper as a series of series of number.
Pull a rabbit.
    Cast push-into on (keeper).             accepted; keeper holds a freed series after Done.
Done.
```

Hole #2 in DESIGN.md is this obligation for one shape, a nested function storing a *captured* parameter. A function storing its *own* parameter is the general case.

### The programs

Every row passes `cufet check` and gives the right answer interpreted. The third column is the compiled program at 0.29.0 on Windows, over three runs of the whole set. Three of them were also built under AddressSanitizer on Linux (`result-1`, `param-1`, `alias-2`), and each reported `heap-use-after-free`, freed by `cufet_arena_pop`. The last column is the compiled program now.

| Probe | Breaks | At 0.29.0 | Now |
|---|---|---|---|
| `grow-1-outer-value-into-outer-series` | O3 | crashes, or wrong output | **right** |
| `grow-2-outer-text-into-outer-series` | O3 | wrong output | **right** |
| `alias-1-append-through-a-second-name` | O2 | wrong output | **right** |
| `element-1-grow-a-row-in-for-each` | O2 | crashes | **right** |
| `element-2-grow-an-item` | O2 | crashes | **right** |
| `param-1-helper-appends-numbers` | O4 | crashes | **right** |
| `alias-2-store-through-a-second-name` | O2 | crashes | **refused** |
| `target-1-store-into-a-field` | O2 | crashes | **refused** |
| `holds-1-field-holds-an-outer-series` | O2 | (found later) crashes | **refused** |
| `holds-2-element-of-a-local-table` | O2 | (found later) crashes | **refused** |
| `param-2-helper-stores-what-it-made` | O4 | crashes | **refused** |
| `param-3-helper-stores-text-it-made` | O4 | crashes | **right** |
| `param-4-method-stores-its-argument` | O4 | crashes | **refused** |
| `param-5-method-stores-text` | O4 | wrong output | **right** |
| `text-1-set-an-item-to-a-rabbit-text` | O4 | (found later) wrong output | **right** |
| `param-6-lambda-stores-its-argument` | O4 | crashes | **refused** |
| `param-7-nested-function-stores-its-argument` | O4 | crashes | **refused** |
| `result-1-fresh-series-from-a-call` | O1 | crashes | **refused** |
| `result-2-return-inside-a-judge` | O1 | crashes | **refused** |
| `result-3-parameter-wrapped-in-a-series` | O1 | crashes, or wrong output | **refused** |
| `result-4-parameter-wrapped-in-an-object` | O1 | crashes | **refused** |
| `binder-1-it-in-a-judge` | O1 | crashes | **refused** |
| `result-5-parameter-replaced-then-returned` | O1 | (found later) crashes | **refused** |
| `chase-1-grown-inside-a-rabbit` | O3 | (found later) wrong output | **right** |
| `chase-2-kept-by-an-outer-name` | every rule | (found later) wrong output | **refused** |
| `set-1-text-into-an-outer-set` | O4 | (found later) crashes | **right** |
| `set-2-kept-by-an-outer-name` | every rule | (found later) wrong output | **refused** |
| `loop-1-text-of-a-set-and-a-chase` | O1 | (found later) wrong output | **right** |
| `constant-1-series-read-after-its-rabbit` | constants | (found later) crashes, or wrong output | **right** |
| `constant-2-text-of-the-rabbit` | constants | refused | **right** |
| `constant-3-read-before-its-line` | constants | (found later) crashes | **stops first, as interpreted** |
| `control-nothing-escapes` | nothing | same on both | same on both |

**Constants** are in none of the four. A `permanently` constant is read by every function, and the model has none, so nothing here asked whether its rabbit was still open, or whether its line had run. Found on 2026-11-24 while testing GRAMMAR's claim that a rabbit's constant is shared. A constant a rabbit defines is now made in the program's arena (`PlaceOfConstant` in C#, `place-of-constant` in Cufet), so its depth is 0 to every rule here; one that is something the rabbit holds is the block's own, and no function reads it. The interpreter never had the hole: it stopped with `'sizes' isn't defined`, and now answers as the compiled program does. A read that could come before the constant's line asks a flag first.

**Chases and sets** were in no rule at all: the checker's list of what a region holds named neither, so a store of one was never asked about, and a chase's header named no arena to grow in. Found on 2026-11-25, while deciding what a constant of each type should do. They are in every rule a series is in now, in both checkers. Checked under AddressSanitizer on Linux: 180 programs written for this and for the constants, 124 of them accepted and built, and no read of freed memory; the same programs on 0.30.0 had 38.

"Wrong output" is the worse result: the program exits 0. Which of the two a failing row shows is chance, since both are a read of freed memory.

The five refused under O1 are fixtures too, as `escape-*.cufe`, with a sixth that returns its parameter only from inside an `If` arm. The four refused under O4 are among ten `escape-*.cufe` fixtures for that rule, beside six `*-legal.cufe` ones for the same functions cast where it is safe.

**At a call** (2026-11-25). O2 and O4 held for a store written out in a body, and not for one reached through a cast: 111 of 283 small programs the checker accepted read freed memory when compiled, and a second search found 25 more. They came from seven places:

1. a value with no name (`xs sorted`, an item, a `when`, a `but void is`) handed to a function that keeps it or hands it back, which was taken to live as long as the program;
2. a second name for an outer container handed to a function that stores into it, judged by where the name was defined;
3. an outer container reached through a record, a voidable, a union or a judgment's `it`, or through a series a function body wraps its parameter in;
4. text, or anything else that is copied, stored through a second name or an item: it was copied to where the name was made, and the container was further out;
5. a function with no name storing into a second name it captured;
6. a function value kept through a second name or a call: one that captured something lives where that lives;
7. a `permanently` series that a function stores into, or hands back for its caller to store into.

All seven are closed, in both checkers alike. What a function hands back is a name of its own now (`cast#n`), bounded by what the function can reach of what it was given; a value with no name is as deep as what it was made from; a record, a voidable and a union lead to what they hold; a copied store whose target may be further out than its name is copied to the target's own region (C#'s `HomeEscape`, the mark section 9 describes); a captured name is judged by where it may really be; a function value is judged as a container is, as deep as what it captured, or nowhere when it captured nothing; and a constant is a place of its own in a function's summary. The names these numbers are kept under are each binding's own now, not `name@line`: a line is one file's, and a name in a pulled book on the same line as a program's shared its numbers.

Checked under AddressSanitizer on Linux: 514 programs written for this, 0 reading freed memory, and the checker written in Cufet gives the same answer as C#'s to all 514. Nothing in the repository is newly refused but one line of the checker written in Cufet, which copied a tree and handed each leaf back as it was, so the copy shared the leaf's `children` with the original; the line is gone. What it costs, measured on those programs: a function that stores what it is given into a name it captured lowers that name's floor to where a parameter could be, so storing through the name later is refused inside a region; and in a program where a getter, an operator, a function with no name or one read as a value hands back a constant, a value nothing traces may be a constant.

The six that are right were only ever growing something, and the three under O2 and O4 among them show that the growth was all that was wrong with them. They are fixtures now, in `tests/fixtures/soundness/` as `*-legal.cufe`. Three of them were run under AddressSanitizer (`grow-2`, `element-1`, `param-1`), with a fourth program that returns series out of nested rabbits and grows them afterwards, and all four are clean.

**A foreign address** (2026-11-25). An address is one of the types O2 refuses to store outward, but an axiom gives back a `voidable address`, and the store rule's type test did not look inside the voidable. So an address got in an inner rabbit could be stored into a series or a name made in an outer one, and with `and free it with` it was freed at the inner `Done.` and read afterwards: measured in the interpreter, which printed garbage. Found by hand, while testing GRAMMAR's claims. The test looks through the voidable now, and an address nothing else places is taken to live in the rabbit open where it was got. Both checkers; fixtures `escape-address-*`, and the checker-parity list holds the shapes that stay legal.

## 5. Repaired rules

These are rules for the core language of section 3, written for the runtime of 0.29.0. They need **no change to that runtime**: they use the allocation override that already exists (F5), and nothing else. On the runtime as it is now they ask for more than is needed, and section 9 says which parts fall away.

### What the checker knows about a name

Write `b` for the arena that was on top when the current function was called, and `d` for the number of rabbits open inside the function at the point being checked. The top arena is then `b + d`. Call the arena an object's header sits in its **level**.

Every series-typed name has a **slot**, the value of `d` at its `Define` (0 for a parameter), and a **region**, which is one of four claims about the level of the series it names now:

| Region | Claim |
|---|---|
| `here(k)` | exactly `b + k`: made by this function, `k` rabbits in |
| `within(k)` | no deeper than `b + k` |
| `param(i)` | it is the very series passed as parameter `i` |
| `under(P)` | no deeper than one of the parameters in the set `P` |

Each region has a **bound**, the deepest it can be relative to `b`: `k` for `here(k)` and `within(k)`, and 0 for the other two, since whatever was passed in was alive at the call and so is no deeper than `b`.

To **weaken** a region is to forget that it is exact: `here(k)` becomes `within(k)`, `param(i)` becomes `under({i})`, the others stay. The **join** of two regions is the least claim both satisfy: equal regions join to themselves, two parameter regions join to `under` of both sets, and anything else joins to `within` of the larger bound.

### The rules

| | Construct | Rule |
|---|---|---|
| B1 | `a series of T` | Region `here(d)`. |
| B2 | `item 1 of x` | The region of `x`, weakened. |
| B3 | `Define x as v.` | Slot `d`. Region: that of `v`. |
| B4 | `x becomes v.` | Refused unless the bound of `v` is at most the slot of `x`. The region of `x` becomes that of `v`. |
| B5 | `Insert v into x.` and `Item 1 of x becomes v.`, where `x` is `here(k)` | Refused unless the bound of `v` is at most `k`. The store runs with the allocator pointed at depth `k`. |
| B6 | the same, where `x` is `param(i)` | Refused unless the bound of `v` is 0. The store runs with the allocator pointed at depth 0. Parameter `i` is recorded as one this function **stores into**. |
| B7 | the same, where `x` is anything else, and every store into `item 1 of x` | Refused. |
| B8 | `cast f on (a, ...)` | For each parameter `i` that `f` stores into: the argument must be `here(d)`, or else be `param(j)` with `d` = 0, and then `j` is recorded as one the caller stores into. Otherwise refused. |
| B9 | the result of that call | If `f` returns only series it made: `here(d)`. If it always returns its parameter `i`: the region of that argument. If what it returns is always reached from parameters in `P`: the join of those arguments' regions, weakened. Otherwise `within(d)`. |
| B10 | `If` | Each arm is checked from the same starting regions. Afterwards a name has the join of what the arms left it. |
| B11 | `Pull a rabbit.` ... `Done.` | The body is checked at `d + 1`. Names defined in it end with it. |
| B12 | `Return v.` | Recorded for B9: `here(k)` as "made here", `within(k)` as "no deeper than the caller", the parameter regions as themselves. A function's summary is the join over its returns. |

In B5 and B6 the value is worked out first and the allocator is pointed afterwards, so no call ever runs with the allocator redirected.

Against section 4: O1 is B1, B2 and B9, which never report a level shallower than the truth. O2 is B5 to B7, which store only where the level is exact. O3 is the allocator clause of B5 and B6. O4 is B6 with B8.

Eight of the probes can be written in the core language, and `witnesses.py` runs them. Two of them were never wrong programs, only wrongly allocated ones: these rules **accept** `grow-1` and `alias-1` and run them safely, because B5 sends the growth home. The other six (`alias-2`, `element-2`, `param-1`, `param-2`, `result-1`, `result-3`) are refused. The same functions called where they are safe, at the depth of the series they are given, are accepted.

### Objects

An object is a C struct held in its name and copied whole wherever it is stored, as GRAMMAR has it: a copy applies the same rule to each field, so an object inside an object is copied with it, and a series in a field is **shared** with the original. So an object carries a pointer into an arena exactly as a series does, and storing one stores that pointer. A name holding an object is given the region of the series the object **leads to**: a box, the series in its field; a crate, its box's. A series of boxes has a region of its own, as any series does. Only a method's receiver is not a copy: `one` is the caller's own object.

| | Construct | Rule |
|---|---|---|
| B13 | `a new box { the items v }`, `a new crate { the inner v }`, `b's items`, `c's inner` | The region of `v`, of `b`, of `c`: exactly, since a field holds the very series the object leads to. A box made with two fields that lead to series has the join of their regions, which is exact only when both are. |
| B14 | `b's items becomes v.`, `c's inner becomes v.` | As B4, against the slot of `b` (of `c`): refused unless the bound of `v` is at most it. The region of `b` becomes that of `v`; or, where `b` still leads to a series through another field, the join of its region and that of `v`. Where `b` is a method's `one`, the method is recorded as one that **sets its receiver**. |
| B15 | `Insert v into b's items.` | A store into the series the region of `b` names: B5, B6 or B7, by that region. |
| B16 | `cast m on (b, ...)`, where `m` sets its receiver | The slot of `b` must be `d`, or else `b` is the caller's own `one` with `d` = 0, and then the caller is recorded as one that sets its receiver. Otherwise refused. Afterwards the region of `b` is `within(d)`. |
| B17 | an object parameter, or an object result | As a series: `param(i)` for the series argument `i` leads to, and B9 and B12 for a result. A series of boxes is under B2 and B5 to B7 as a series of series is, with a box's region as the value's. |

B14 is B4 because a field set changes only the struct the name holds, and no other name holds that struct: an object is copied wherever it goes. The one struct two frames share is a method's receiver, which is why B16 asks where the caller holds it, as B8 asks where a stored-into series was made.

### Loops, recursion and failures

A loop may run its body any number of times, a `Stop`, a `Skip` or a failure may leave a block in the middle, and a function may call itself. Each is checked to a **fixed point**: a claim is weakened until one more pass changes nothing. Every region is one of finitely many, since its depth is bounded by the rabbits written and its parameters by those declared, and each pass can only weaken, so every fixed point is reached.

| | Construct | Rule |
|---|---|---|
| B18 | `While …, repeat: … Done.` | The body is checked from the regions at the loop's **head**: at first those before it, then joined with those at the end of a turn and at every `Skip`, until a turn changes nothing. After the loop, a name has its region at the head joined with those at every `Stop`. |
| B19 | `For each r in x, repeat: … Done.` | As B18, with `r` a name of slot `d` whose region is that of `x`, weakened: an element, as B2 has it. |
| B20 | `Stop.`, `Skip.` | The regions here are recorded for B18. |
| B21 | `Try to: … Done. In case of failure: … Done.` | The handler is checked from the regions before the `Try`, joined with those at every call in the body that may fail. After it, a name has the join of the body's end and the handler's. |
| B22 | a function that calls itself | It is checked against a summary of itself: at first empty, then grown by each pass, the parameters it stores into, whether it sets its receiver and the parameters it casts deeper (B24) unioned in, and what it returns joined, until a pass changes nothing. |

A `Stop`, a `Skip` and a failure leave every rabbit opened since the loop or the `Try` began, and the runtime frees each one as `Done.` would. That is the fact the proof needs of them, and the "does not drift arena depth" tests hold the compilers to it.

### Function values

These rules are written for the runtime as it is now, where a series grows in its own arena (section 9), and the model checks them only there.

A function value is what the compiler builds (`EmitClosure`): a pointer to its code and an **env**, a struct allocated in the arena on top where the function is written, holding a copy of each name the body captures. A copy of a series is the pointer, so the series is shared; of a box, a struct sharing its series. A function that captures nothing has no env, and lives nowhere. Casting one reads its env, copies each capture into a name of the body, and runs the body as a call is run: it pushes no arena (F2). A name the body gives a new value changes only the body's copy.

A name holding a function value has a **function region**: where its env is, as a region of section 5 (or none, when it captured nothing); which functions with no name written in this function it may hold, each with what its body stores into and the region each capture had when it was made; whether it may hold a function this function knows nothing of; and which of this function's parameters it may be. Its bound is its env's, or 0 when it has none. Two function regions join part by part.

| | Construct | Rule |
|---|---|---|
| B23 | `a function given (… q): … Done` | Its body is checked as a function given `q` and its captures, which says which of them it **stores into** (B6). Its region: the function itself; its env `here(d)`, joined with the regions of what it captures, or none when it captures nothing. |
| B24 | `Cast g on (x).` | For each function `g` may hold and each thing it stores into: `x`, or a capture, by the region the capture had when the function was made. That region must be `here(d)`, or be `param(j)` with `d` = 0, and then `j` is recorded as stored into. If `g` may hold a function not known here, `x` is held to the same. If `g` may be a parameter and `d` > 0, that parameter is recorded as one this function **casts deeper**. |
| B25 | `Insert g into x.`, `Item 1 of x becomes g.`, `Return g.`, where `x` is a series of functions | Refused if `g` may hold a function that stores into what it captured. A parameter `g` may be is recorded as cast deeper. What is returned is a function not known to the caller, with the region of its env (B9, B12). |
| B26 | `cast f on (…, g, …)`, where `f` takes a function | Each capture a function `g` may hold stores into is judged as by B24, as though `g` were cast here. If `f` casts that parameter deeper, `g` may not hold a function that stores into what it captured. If `f` casts it deeper, or `d` > 0, a parameter `g` may be is recorded as cast deeper by this function too. |
| B27 | a function parameter; `item 1 of x` and a `For each` name, where `x` is a series of functions; a call's function result | A function not known here. A parameter is `param(i)`, and may be parameter `i`; an element has the region of B2; a result, that of B9. |

So a function that stores into what it captured is held only by names of the function it was written in, and by parameters of the functions it is handed to that cast it at their top, and every cast of it is judged against where its captures were. A function that stores only into what it is given needs nothing of the sort: wherever it goes, the cast that reaches it judges the argument (B24's last clause).

### Failures passed on

A function that may fail (`Bind T or failure to h`) hands its failure to its caller with `or pass the failure off`. The failure leaves the function as a `Return` would, but carries no value, only its message; every rabbit it leaves on the way is **freed**, as `Done.` frees it. The compiler copies the message out to the function's base arena first and then pops each rabbit (`ESC.3` in `CodeGenerator.cs`), where a `Return` of a value merges them down instead. In the caller, the call is one that may fail: inside a `Try`, it fails into the handler (B21); written with `or pass the failure off`, the failure goes on up; with `but on failure`, the default is the value instead. Passing a failure off is not allowed inside a `Try`, nor where there is no caller.

| | Construct | Rule |
|---|---|---|
| B28 | `cast h on (…) but on failure v` | The join of the call's region (B9) and that of `v`, which is worked out after the call. |
| B29 | `cast h on (…) or pass the failure off`, `Cast failing on () or pass the failure off.` | The call as B8 and B9 have it. Nothing is recorded for a `Try`: the failure leaves this function. |

B21 needs nothing new: a call of `h` written bare, inside a `Try`, is one of "the calls in the body that may fail", and its regions are joined into the handler's start after the call's own effects (B8, B16), since a failing call has done those and given nothing back.

### Maps

A map is a header and two buffers, its keys and its values, allocated and grown together (`cmap_N_ensure`). On the runtime of 0.29.0 they grow where the allocator points, as a series' buffer does; on the runtime as it is now, in the arena the header names (section 9). A value stored is kept as it is: a series, by its pointer. Putting a key the map has replaces its value where it is; putting a new one grows both buffers. Reading a key it does not have gives `void`, so a read has a default.

| | Construct | Rule |
|---|---|---|
| B30 | `In m, the entry for k becomes v.` | A store into the map: B5, B6 or B7, by the region of `m`, as `Insert v into m.` would be. |
| B31 | `(the entry for k in m) but void is v` | The region of `m`, weakened, as an element's is (B2), joined with that of `v`. |

A map parameter, a map result, `m becomes v.` and a map held by a name are as a series' (B3, B4, B6, B8, B9, B12). So a map is checked exactly as a series of series is: what it may hold is no deeper than it, and it is stored into only where its level is known exactly.

### Tasks and channels

A task runs on a thread of its own, in an arena of its own (`EmitLaunchTask`). What it can see of the names around it is **deep-copied** into that arena when it starts, a function value too, with its own copy of what it captured (since 2026-12-17; until then a function value crossed as itself, its env shared with the thread that made it). What it hands back, by `Return` to an awaiter or `Send` through a channel, is deep-copied to the heap, then into the arena on top where it is received; the task's arena goes when the task ends, and the task is joined at its rabbit's `Done.`. So nothing passes between two threads but by a copy. A channel is the exception: it is shared, in no arena, and counts its holders. Each arena and each envelope that has a copy of a value with a channel in it holds that channel, and the last to go frees it (`cufet_chan_hold`, since 2026-12-28; until then only its own rabbit held it, and the compiler refused most values with a channel in them).

| | Construct | Rule |
|---|---|---|
| B32 | `Have rabbit start a task: … Done.` | Its body is checked as a function's whose every name is its own copy, made at its top: `here(0)`. A function value keeps its region. A task may not change what it captured (the language's rule, which the core keeps). |
| B33 | a function value a task captured, cast, kept in a series or handed on inside the task | Refused if the function may store into what it captured, or casts one it captured that may; or may be a parameter handed in. One that casts such a function is not kept in a series outside a task either, since nothing follows it there. |
| B34 | `the awaited result of t`, `(the delivery from c) but void is v` | `here(d)`: a copy made here. |

B33 is what a copy would lose. A task gets its own copy of a function value it captured and of what that function captured, so a change through it would change the task's copy, and nothing outside the task would see it: refused, as a change to any other capture is. It is not needed for memory, and the theorem does not use it: a store through such a function lands in the task's own copy, in the task's arena, and goes with it. Until 2026-12-17 the function crossed as itself, and a store through it reached the other thread's series, which then led into the task's arena after it was freed (section 7). A function that gives back what it captured was refused too from 2026-12-16 to 2026-12-17, when it would have handed the task the other thread's own series; it hands the task its own copy now, and `GIVEN_BACK` in `witnesses.py` holds those programs, accepted and safe.

### Text

A text is made in the arena that is current where it is written, and is never changed after: nothing is ever stored *into* one. So a text has a level and a region as a series does, by B1 to B4, B9 and B12, and holds nothing. Where a series that may be too deep is refused, a text is **copied** instead, to where it is stored (`cchan_N_escapecopy` to an arena whose depth the checker knows, `cchan_N_homecopy` to the arena the target series' header names, found when the program runs). On the runtime as it is now, where a series grows in its own arena.

| | Construct | Rule |
|---|---|---|
| B35 | `Insert t into x.` and `Item 1 of x becomes t.`, `t` a text | If `x` is `here(k)`: when the bound of `t` is more than `k`, `t` is copied to depth `k` first. If `x` is anything else, `t` is copied into the arena `x` lives in. Never refused, and `x` is not recorded as stored into. |
| B36 | `x becomes t.`, `t` a text | When the bound of `t` is more than the slot of `x`, `t` is copied to depth slot first, and `x` is `here(slot)`. Otherwise B4. |

### Objects of other shapes

A node, a pouch and a holder are each a struct of one field, held and copied as a box is. A node's field is a series of nodes, so a tree is series inside series, each node held by value in its parent's buffer and leading to a series of its own; a pouch's field is a map; a holder's is a function value, whose region is that of its env (B23). Each is therefore the box of B13 to B17 with another field, and each rule below is a rule already given, applied through the object.

| | Construct | Rule |
|---|---|---|
| B37 | `a new node { the kids v }`, `a new pouch { the rows v }`, `a new holder { the act g }`, `n's kids`, `p's rows`, `h's act` | As B13: the region of `v`, of `g`, of the object, exactly. Setting the field (`n's kids becomes v.`) is B14. |
| B38 | `item 1 of n's kids` | An element of the series the region of `n` names: B2, weakened. |
| B39 | `Insert v into n's kids.`, `In p's rows, the entry for k becomes v.`, `(the entry for k in p's rows) but void is v`, `Cast the act of h on (x).` | B15 for a node. B30 and B31 for a pouch, by the region of `p`. B24 for a holder, with the region of `h` as the region of the function. |

### Maps of other shapes

A map with text keys holds a text beside each value; a map of maps or of boxes holds a map or a box as its value, as a series of them does. A loop over a map binds a row, its key and value read out of the map. Removing a key closes up both buffers and allocates nothing.

| | Construct | Rule |
|---|---|---|
| B40 | `For each r in m`, `the value of r`, `the key of r` | A row is an element of the map (B2): the loop binds it with the region of `m`, weakened, and its value and key have that region. The body is checked to a fixed point as B19's. |
| B41 | `In m, the entry for key becomes v.`, `m` keyed by text | The value is stored as B30 stores it. The key is a text, stored as B35 stores one: copied to the level of `m` when that is known and the key may be deeper, else into the arena `m` lives in. Never refused for the key. |

A map of maps or of boxes is under B30 and B31 with the value's region, as a series of series is under B5 and B2. `Remove k from m.` changes no region and is never refused.

### Function values of other shapes

A function with no name may give a series of number back, may capture a function value and cast it, and may have another written inside it. One written inside another is made where the outer one runs, so its env is in the arena on top where the outer one is cast. A value given back leaves the body as a call's `Return` does: a `Return` out of a rabbit of the body merges it down.

| | Construct | Rule |
|---|---|---|
| B42 | a function with no name that captures a function value `g` | In its body `g` is a function not known that is a parameter (B27), so a cast of it there is judged as B24 judges one, and handing it on as B26. Checking the body says which captured functions it casts, and which it casts below its top, keeps or hands on so. Where it is written, one of the latter that stores into what it captured is refused, as B26 refuses one handed to a function that casts it deeper. Where it is cast, B24 also judges each store into what was captured by each function it casts, and by those they cast, against the regions their captures had when they were made. A function that casts one that stores into what it captured stores into what it captured, for B25 and B26; and it may be any parameter its captured functions may be. |
| B43 | `cast g on (x)`, where `g` gives a value back | For each function `g` may hold, the result B9 gives a call's: made in the body, `here(d)`; its argument, the region of `x`; a capture, the region the capture had when the function was made; reached through one of these, that region weakened. For a function not known, at most the deepest of here, `x` and its env. |

A function with no name written inside another is under B23 in the outer one's frame, where `here(0)` is the arena on top where the outer one is cast: what the inner one stores into, the outer one's checking finds, as it finds a call's.

### Exceptions

An exception is raised by the runtime, never written: dividing by zero, an item past the end, a task's exception where the task is awaited. It may be raised anywhere, inside a function too, and goes out through calls and rabbits to the innermost `Try` with `In case of exception`. Every rabbit it leaves is **freed**, as one a failure passed off leaves is: the runtime's `longjmp` lands where the arena on top is the `Try`'s and pops every one above it. The message is then copied into the `Try`'s arena (`cufet_raise`, `cufet_exc_arena`); a task's is copied out of the task's arena to the heap first, and from there into the `Try`'s arena where the task is awaited. A handler that does not say `Suppress the exception.` raises it again at its end.

| | Construct | Rule |
|---|---|---|
| B44 | `Try to: … Done. In case of exception: … Done.` | The handler is checked from the regions before the `Try`, joined with those before each statement of the body, at any depth of it, and at the end of each block in it. A handler that does not suppress raises again at its end, so the regions there are joined into the `Try` around it, as those of its body are. After the `Try`, a name has its region at the body's end, joined with that at the handler's end if the handler suppresses. |
| B45 | `the message of the exception` | A text made at the `Try`'s level: `here(d)`, with `d` the `Try`'s depth. Stored further out, it is copied (B36). |

B44 is B21 with every statement a place to fail from, since any may raise: a raise inside a call, or inside the statement's own value, is somewhere in the middle of it. A statement of the core changes the region of one name at most, so each name there has the region it had before the statement or the one after, and the join of the two is true of either.

## 6. The theorem

This is the proof as a person reads it. The same theorem is proved in Lean, and section 7 says what that version states and what it leaves out (*The proof in Lean*).

### The state

A state of a running program is: the stack of arenas, with levels 0 to `t`; the objects, each a series with a level, a buffer level and a list of elements; and the stack of function frames, each with its base `b`, its open rabbits, and its names. For a frame that is waiting on a call, read `d` as the depth of that call, so the frame above has base `b + d`.

A state is **well formed** when all of these hold.

- **W1, buffers stay home.** Every object's buffer is at the object's own level.
- **W2, pointers go down.** If a series holds another, the one held is at the same level or a shallower one.
- **W3, slots.** In every frame, the series a name holds is no deeper than `b` + its slot, and its slot is at most the frame's `d`.
- **W4, regions are true.** In every frame, each name's region, as the checker computed it for the point the frame has reached, is a true claim about the series the name holds.
- **W5, stored-into parameters are at the base.** In every frame, each parameter the function stores into was passed a series at level exactly `b`. Every parameter was passed a series no deeper than `b`.

**Lemma 1 (nothing dangles).** In a well-formed state every object reachable from any name in any frame is at a level between 0 and `t`, so is alive.

*Proof.* A name in the running frame holds a series at level at most `b` + slot ≤ `b + d` = `t`, by W3. A name in a waiting frame holds one at most at that frame's `b + d`, which is the base of the frame above and so at most `t`. Everything reached from there is no deeper, by W2. Arenas 0 to `t` are exactly the ones not freed. ∎

**Lemma 2 (bounds).** In a well-formed state, a value whose region has bound `k` is at level at most `b + k`, and `k` ≤ `d`.

*Proof.* For `here` and `within` the first part is W4. For `param(i)` and `under(P)` the bound is 0, and by W5 every parameter is at level at most `b`. For the second part: B1 gives `d`; a name's region was given by B3 or B4, and both leave its bound at most its slot, which is at most `d` by W3; B2 does not raise a bound; B9 gives `d` or a join of arguments' regions; B10 takes a maximum. ∎

### The steps

**Lemma 3 (values).** In a well-formed state, working out a value the checker accepted reaches no freed object, leaves the state well formed, and gives a value for which the region the checker computed is true.

*Proof.* A name: Lemma 1, and W4. A new series: it is allocated at `t` = `b + d` with no override in force, so `here(d)` is true, and it holds nothing, so W1 and W2 are untouched. `item 1 of x`: the series `x` holds is alive by Lemma 1, and by W2 its first element is no deeper than it is. If `x` is `here(k)` or `within(k)` the element is at most `b + k`, which is `within(k)`. If `x` is `param(i)` the element is no deeper than parameter `i`, which is `under({i})`; `under(P)` likewise. A call: Lemma 5. ∎

**Lemma 4 (statements).** If a well-formed state runs one statement the checker accepted, it reaches no freed object and the state after is well formed, with the regions the checker computed for the point after the statement.

*Proof,* by cases, using Lemma 3 for the value first.

*Define.* The new name has slot `d`, and any live series is at most `t` = `b + d`: W3. Its region is the value's: W4.

*Becomes (B4).* The value is at most `b` + its bound by Lemma 2, and B4 made that at most `b` + the slot of `x`: W3. Its region is the value's: W4. No object changed.

*A store into `here(k)` (B5).* The target is at level exactly `b + k` by W4, and is alive. The value is at most `b` + its bound ≤ `b + k`, so putting it in the target keeps W2. If the series grows, the new buffer is allocated at depth `k`, which is the target's own level: W1. That arena exists because `k` ≤ `d` by Lemma 2. No name's region changed, and no level changed, so W3 to W5 stand.

*A store into `param(i)` (B6).* B6 recorded `i` as stored into, so by W5 the target is at level exactly `b`. The value has bound 0, so it is at most `b`: W2. Growth is allocated at depth 0, which is `b`: W1.

*A rabbit (B11).* The push makes `t + 1` the top and the body runs at `d + 1`, well formed by induction on the body. At `Done.` the names defined inside are gone. Every remaining name of this frame has slot at most `d`, so holds a series at most at `b + d` = `t − 1` by W3; names of waiting frames hold series at most at this frame's `b`; and by W2 nothing at level `t − 1` or below holds anything at level `t`. So no remaining name reaches arena `t`, and freeing it frees nothing reachable. The remaining regions are claims about levels at most `t − 1`, which did not move.

*If (B10).* The arm that ran leaves its regions true by induction. A join is a weaker claim than either side, so the joined regions are true as well.

*Return (B12).* By F3 each arena of this frame above `b` is merged into the one below, so every object above level `b` is now at `b` and no other level moved. Moving levels this way cannot turn "same or shallower" into "deeper", so W1 and W2 stand. The frame is gone. Waiting frames hold only series at most at `b`, untouched.

*State, and a call written as a statement.* `State x` reads only what Lemma 1 says is alive. A call is Lemma 5. ∎

**Lemma 5 (calls).** Suppose a well-formed state calls `f`, accepted by the checker, with arguments accepted by B8. Then the call reaches no freed object; when it returns the state is well formed for the caller; and the region B9 gives the result is true.

*Proof.* The new frame has base `b′` = `t`. Each argument is alive, so at most `b′`. Each parameter has slot 0 and region `param(i)`, true by construction: W3, W4. For W5, take a parameter `i` that `f` stores into. B8 required the argument to be `here(d)`, which by W4 is at level `b + d` = `t` = `b′`; or to be the caller's `param(j)` with `d` = 0, in which case `j` was recorded as stored into by the caller, the caller's own W5 puts it at the caller's `b`, and `b′` = `b + 0`. So the callee starts well formed, and by Lemma 4 on each statement of its body it stays so, by induction on the length of the run. A recursive call is one more step of the same run, which is why the induction is on the run and not on the shape of the program.

On return, the top is `b′` again (a `Return` merges, an ordinary end leaves no rabbit open). No object that existed before the call changed level. The caller's names hold what they held. So W3 and W4 hold for the caller as before, and W1, W2 held throughout.

The result. If every `Return` in `f` gave a `here(k)` value, the value was at `b′ + k` and the merge put it at `b′` = `b + d`: `here(d)`. If every `Return` gave `param(i)`, the result is the argument itself, with the argument's region. If every `Return` gave a value under parameters in `P`, it is no deeper than one of those arguments, which is the join of their regions weakened. Otherwise it was alive at the return, so at most `b′`: `within(d)`. ∎

**Theorem.** A core program accepted by rules B1 to B12 never reads or writes a freed object.

*Proof.* The starting state, with one arena, one frame and no names, is well formed. By Lemmas 4 and 5, every state the run reaches is well formed and no step reaches a freed object. ∎

### Objects

The proof carries over with a change of words. Where it says a name **holds** a series, read that the name **leads to** it: the series it holds, or the one its box's field holds, or its crate's box's. W3 and W4 then speak of objects as well, and two invariants are added.

- **W2′, objects in series.** If a series holds boxes, every series they lead to is at the series' own level or a shallower one.
- **W6, a receiver is held at the base.** In every frame of a method that sets its receiver, `one` is the struct held by a name of a waiting frame, and that name's level, its frame's `b` plus its slot, is exactly this frame's `b`.

For a waiting frame, the region W4 speaks of for a method's receiver is the one B16 gives after the call.

**Lemma 3, objects.** `a new box { the items v }` holds the very series `v` gives, so the region of `v` is true of it, and a crate likewise. `b's items` is the series the struct holds, which is what the region of `b` claims, and `c's inner` is a copy of the box the crate holds, leading where it leads: B13.

**Lemma 4, objects.**

*A field set (B14), on a name of this frame.* Only the struct the name holds changes, and no other name holds that struct: `Define`, `becomes`, an argument, a `Return` and a store all copy an object. The value is at most `b` + its bound, which B14 made at most `b` + the slot of the name: W3. Its region is the value's, or the join of that and its old one when another field still leads to a series, which the old region was already true of: W4. No series changed level or contents.

*A field set on `one`.* B14 compared the value against the slot of `one`, which is 0, so the value is at most `b`. By W6 the struct is held by a name at level exactly `b`, so W3 holds for that name, and the `within(d)` B16 gives it in its frame is true, since that frame's `b + d` is this frame's `b`.

*`Insert v into b's items.`* The series stored into is the one the region of `b` describes, truly by W4, so this is B5's case or B6's.

*A series of boxes.* Storing a box into one is storing what it leads to, judged by B5 to B7 with the box's region: W2′, as they keep W2. An element read is weakened by B2, which W2′ makes true.

*At `Done.`* As before. Every remaining name leads to series at most at `b + d`, by W3, and by W2 and W2′ nothing reached from them is deeper.

**Lemma 5, objects.** An object argument is copied into the callee, and the copy leads to the series the argument does, so `param(i)` is true of it, and a store into its field's series is a store into `param(i)`, which B6 and B8 already govern. For a method that sets its receiver, B16 required the receiver's name to have slot `d`, so its level is `b + d` = `b′`: W6 for the callee. Or the receiver is the caller's own `one` with `d` = 0, held at the caller's `b` by the caller's W6, and that is `b′`. When the call returns, whatever the method left in the receiver is at most `b′` = `b + d`, so the `within(d)` B16 gives it is true.

**Theorem, with objects.** A program of the core language with the objects of section 3, accepted by rules B1 to B17, never reads or writes a freed object.

*Proof.* As before, with the cases above. ∎

### Loops, recursion and failures

Three facts carry these. A join is a weaker claim than either side, so it is true whenever one side is. A region at a fixed point is the join of every region it was joined with. And a block left early by `Stop`, `Skip` or a failure frees each rabbit it leaves, as `Done.` does.

**Leaving early.** When a `Stop`, a `Skip` or a failure leaves rabbits, each arena it frees is one the rabbit case of Lemma 4 already frees at `Done.`, with the same names gone and the same remaining names, so that case's argument holds at any exit as at the end. The regions the checker recorded at the exit are true there, by Lemma 4 on the statements before it.

**Loops (B18 to B20).** Claim: at the start of every turn, the regions at the head are true. Before the first turn they are the regions before the loop, true by induction. A turn starts either after a turn that ended, whose end regions are true by Lemma 4 on its body and were joined into the head, or after a `Skip`, whose regions are true by *leaving early* and were joined in too; the head being a fixed point, it is weaker than both, so true. The body is then checked from the head, so Lemma 4 holds of it. The loop ends at a turn's start, where the head is true, or at a `Stop`, whose regions are true and were joined into what B18 gives after the loop. For each (B19): `r` holds an element of `x`, which W2 and W2′ make no deeper than `x`, so the weakened region of `x` is true of it; its slot is `d`, where the name is defined: W3.

**Failures (B21).** A failure comes from one of the calls B21 joined into the handler's start, so the handler starts from true regions, and the body's rabbits it left are freed by *leaving early*. The `Try` ends at the body's end or the handler's, both true, and the join after it is true.

**Recursion (B22).** Lemma 5 is by induction on the run, not on the program, so a call of `f` from inside `f` is one more step of it. What changes is the summary the caller relies on: that `f` stores only into the parameters its summary names, sets its receiver only if it says so, casts deeper only the parameters it names, and returns what its summary says. The summary B22 settles on is one that checking `f`'s body against it gives back unchanged. So, by induction on the length of the run, every call that has returned kept to it: the body was checked against the summary, every call inside the body that has returned kept to it, and one more pass of the body adds nothing to it.

**Theorem, with loops, recursion and failures.** A program of the core language with the objects of section 3, loops, recursion and calls that fail into a `Try`, accepted by rules B1 to B22, never reads or writes a freed object.

*Proof.* As before, with the cases above. ∎

### Function values

A function value **leads to** its env, and through it to what it captured, so W2 and W3 speak of envs as they do of series. Three invariants are added.

- **W7, an env holds nothing deeper than itself.** What an env holds is at the env's level or a shallower one.
- **W8, known functions are as recorded.** For a name whose region lists a function with no name, if the name holds that function, its body stores into nothing but what B23 found, and each capture it stores into is the series the recorded region was true of when the function was made.
- **W9, a function not known stores into nothing it captured,** with one exception: in a frame of a function that is handed one through a parameter it does not cast deeper, where every capture it stores into is at exactly this frame's `b`.

**Lemma 3, a function with no name (B23).** Its env is allocated at `t` = `b + d`, which `here(d)` claims. Each capture is the value a name of this frame holds, at most `b + d` by W3, so W7 holds, and joining the captures' regions into `here(d)` makes a claim true of everything the value leads to. W8: the body was checked by B23, and a copy of a series is that series, which the env holds until the env is gone, since nothing writes into an env.

**Lemma 4, function values.**

*`Cast g on (x)` (B24).* The env is alive by Lemma 1, since `g` leads to it. The body runs as a call with base `b′` = `t` (F2) whose parameters are `x` and the captures, each alive and so at most `b′`. By Lemma 5's argument the run is safe if W5 holds for it: each parameter the body stores into is at exactly `b′`. For `x`, B24 asked `here(d)`, which is level `b + d` = `b′`, or the caller's `param(j)` at `d` = 0, at its `b` = `b′` by its own W5. For a capture of a function the region lists, W8 says it is the series the recorded region is true of, and B24 asked the same of that region. A function not known stores into no capture, by W9, except where it is a parameter not cast deeper, at this frame's top, so `b′` is this frame's `b`, where W9 puts each capture it stores into.

*Storing one, and `Return` (B25).* A function that stores into what it captured never reaches a series or a caller, so every function value read from a series or a call stores into nothing it captured: W9. Storing one is otherwise a store of what it leads to, judged by B5 to B7 by its env's region: W2 and W3.

*At `Done.`* An env is an object in its arena like any other, and by W3 and W7 no remaining name leads into the arena freed.

**Lemma 5, handing one over (B26).** A function value passed is not copied: the callee's parameter holds the same code and env. For one that stores into what it captured, B26 asked each such capture to be `here(d)` (or `param(j)` at `d` = 0, passed up), so at level `b + d` = `b′`, the callee's base; and the callee does not cast that parameter deeper, nor keep it, nor hand it on deeper, so every cast of it inside the callee is at the callee's top: W9 for the callee. A parameter of the caller handed on keeps its exception only if the callee does not cast it deeper and the caller hands it on at its own top, which is what B26 records otherwise.

**Theorem, with function values.** A program of the core language with the objects of section 3, loops, recursion, calls that fail into a `Try`, and function values, accepted by rules B1 to B27 on the runtime that grows a series in its own arena, never reads or writes a freed object.

*Proof.* As before, with the cases above. ∎

### Failures passed on

**Leaving a function.** A failure passed off leaves the callee's frame from the middle of its body. Up to that point the callee ran as Lemma 5 has it, so its stores were where its summary says (W5), and each rabbit it leaves is freed by *leaving early*. Nothing it made at its base crosses but the message, which is text and outside the core; no name of the caller is given anything. So in the caller the failing call is a call that has had its effects (B8, B16) and returned nothing.

**In the caller.** Inside a `Try` (B21), the handler starts from a join that includes the regions after those effects, so from true regions, and the caller's rabbits the failure leaves are freed by *leaving early*. Passed off again (B29), it leaves the caller the same way, and so on up to a `Try`, which there must be, since the program's top cannot pass one off. With `but on failure` (B28), the name is given the call's result, true by B9, or the default, true by Lemma 4 on its expression, worked out at the same `d` after the call; the join is true of either.

**Theorem, with failures passed on.** A program of the core language with the objects of section 3, loops, recursion, failures that fail into a `Try`, are passed off to a caller or replaced by a default, and function values, accepted by rules B1 to B29 on the runtime that grows a series in its own arena, never reads or writes a freed object. Without function values, B1 to B22 with B28 and B29 suffice on the runtime of 0.29.0 too.

*Proof.* As before, with the cases above. ∎

### Maps

A map is an object of the state as a series is, with two buffers in place of one and a key beside each element. W1 to W5 read the same, a map's values being its elements: W1 holds of both buffers, since they are only ever allocated together, in one arena, by the one `ensure`.

**Lemma 4, maps.** *A store (B30).* A key the map has: its value is replaced and nothing is allocated, the case of `Item 1 of x becomes v` (B5 to B7). A new key: both buffers grow, where B5 or B6 pointed the allocator, or, on the runtime as it is now, in the header's arena; then the value is stored. Either way the case of `Insert`. *A read (B31).* The value read is an element of the map, which W2 makes no deeper than the map, so the weakened region of `m` is true of it; or it is the default, true by Lemma 4 on its expression; the join is true of either.

**Theorem, with maps.** The theorems above hold with maps from number to series of number added, by rules B30 and B31 beside the others.

*Proof.* As before, with the cases above. ∎

### Tasks and channels

Each thread has its own stack of arenas and its own frames, and W1 to W9 are read per thread, over its own stack. One invariant is added.

- **W10, threads keep apart.** Nothing in one thread's arenas, frames or names leads into another thread's arenas.

**Lemma 6, a copy is whole.** A deep copy of a value into an arena (the heap, for the envelope) leads into no arena but that one. By induction on the type, from `EmitChanCopyBody`: a number, a fact or `bits` has no pointer; a text's bytes are copied; a series, a map, a set, a chase and a matrix are a new header and new buffers in the arena, each element copied; an object, a record, a voidable, a failure and a union are copied field by field, or case by case; a function value is a new env in the arena, holding a copy of each thing it captured (`EmitEnvOps`). A channel is in no arena, and the copy holds it for as long as the copy lasts.

**Lemma 4, tasks.** *Starting one (B32).* Its arena is new, at level 0 of the new thread's stack, and its names are copies (Lemma 6) made there: `here(0)` is true of each, W1 to W5 hold in its first frame, and W10 holds by Lemma 6. *Inside it.* As any function body, by the cases before: a function value it captured is its own copy, so a cast of one is a cast in its own frame. *Its end.* What it hands back is copied to the heap (Lemma 6) before its arena goes; by W10 nothing outside the task leads into that arena, so freeing it frees nothing reachable. *Receiving (B34).* The envelope is copied into the arena on top, at level `b + d`: `here(d)` is true of it, and it leads into nothing that goes before that arena does. *The join.* The rabbit's `Done.` waits for its tasks before it frees its arena.

**Theorem, with tasks.** The theorems above hold with tasks started in a rabbit, awaited or sending through a channel, by rules B32 to B34 beside the others.

*Proof.* As before, with the cases above. ∎

### Text

A text is an object with a level that holds nothing, so W1 and W2 say nothing of what is inside it, and the proof reads "series" as "series or text" wherever a name holds one: a new text is B1's case, a name's is W3 and W4, an element of a series of text is B2's, and a call, a `Return`, a rabbit's end, a task and a function value's env carry a text as they carry a series. What is new is the store.

**Lemma 7, a copy lands where it is sent.** A copy of a text into an arena that is alive is a new object at that arena's level, and leads to nothing (Lemma 6). The copy is made after the value is worked out, so no call runs while it is redirected.

**Lemma 4, text.** *A store into `here(k)` (B35).* The target is at level exactly `b + k` by W4, alive by Lemma 1, and `k` ≤ `d` by Lemma 2, so arena `b + k` exists. If the bound of `t` is at most `k`, `t` is at most `b + k` by Lemma 2; else the copy is at exactly `b + k` by Lemma 7. Either way what is stored is no deeper than the target: W2. Growth goes to the target's own arena: W1. *A store into anything else (B35).* The target is alive by Lemma 1, and the arena its header names is the one it lives in, after any merge that moved it, by F3 and F4 as it is now (section 2), whose merged arena forwards. The copy is at exactly that level, by Lemma 7: W2. No parameter is stored into by a series, so W5 is untouched, which is why B35 records none. *Becomes (B36).* Copied, the text is at exactly `b` + the slot of `x`, so `here(slot)` is true of it and W3 holds; not copied, it is B4's case. ∎

**Theorem, with text.** The theorems above hold with text and series of text, by rules B35 and B36 beside the others.

*Proof.* As before, with the cases above. ∎

### Objects of other shapes

W4 speaks of what a name leads to, and a node, a pouch and a holder lead where their one field does: the series of a node's kids, a pouch's map, a holder's env and what it captured. W2′ is read for a series of nodes as for a series of boxes: every series a node in it leads to is at the series' own level or a shallower one. Since a node in a series leads to a series of nodes that W2′ speaks of in turn, everything reached from a tree's root, to any depth, is at most at the root's level, by induction on the number of steps from the root.

**Lemma 3, objects of other shapes.** A new node, pouch or holder holds the very series, map or function value it was given, and its field is that one: B37 as B13. `item 1 of n's kids` is a node in the series `n` leads to, and by W2′ what it leads to is at most at that series' level, which is what B38's weakened region claims, as B2's for an item.

**Lemma 4, objects of other shapes.** *A field set (B14).* B14's case: only the struct the name holds changes. *`Insert v into n's kids.`* The series stored into is the one the region of `n` describes, truly by W4, so this is B15's case, and the node stored keeps W2′ as a box does. *A pouch.* A store by key into `p's rows`, or a read of one, is B30's or B31's case on the map `p` leads to. *`Cast the act of h on (x).`* The function cast is the one the region of `h` names, truly by W4 and, for a function written in this program, W8; so this is B24's case, on the same env.

**Lemma 5, objects of other shapes.** A node or a pouch passed to a function, or handed back, is copied and leads where the original does, as a box (B17). No holder crosses a call: none is a parameter or a result in the core.

**Theorem, with objects of other shapes.** A program of the core language with the objects of section 3, accepted by rules B1 to B39, never reads or writes a freed object.

*Proof.* As before, with the cases above. ∎

### Maps of other shapes

W2 already speaks of a map's values; for a map of maps or of boxes it reads as W2′ does for a series of boxes, and by induction on the steps from the outer map, everything reached through it is at most at its level. A map's keys are added to what W2 speaks of: every text key a map holds is at the map's level or a shallower one.

**Lemma 3, maps of other shapes.** A row's value and key were read out of `m`, so by W2 they are at most at the level of `m`, which is what B40's weakened region claims.

**Lemma 4, maps of other shapes.** *A put with a text key (B41).* The value is B30's case. The key, copied, is at exactly the map's level by Lemma 7; not copied, it is at most that level by Lemma 2, which is when B41 copies nothing. Either way W2 holds for the keys. *Removing a key.* Nothing is allocated and nothing gains an entry, so no invariant can break; what is removed stays wherever it was. *A loop over a map.* As B19's loop: each turn starts from regions the fixed point makes true, by Lemma 3 for the row.

**Theorem, with maps of other shapes.** A program of the core language with the maps of section 3, accepted by rules B1 to B41, never reads or writes a freed object.

### Function values of other shapes

A function value captured by another is copied into its env as itself: the same code and the same env. So W7 holds of the outer env if it holds of the inner one, which is at most at the level of the name it was read from, and W8 reads for a captured function as it does for the function itself.

**Lemma 3, function values of other shapes (B43).** A cast pushes no arena (F2), so what the body makes is in the arena on top where it is cast, or in one merged into it by a `Return` out of a rabbit of the body: `here(d)`. Its argument is `x`. A capture it gives back is the series the recorded region was true of, by W8; one reached through it is at most at that level, by W2. A function not known reaches nothing but its argument, what its env holds, which W7 puts at most at the env's level, and what it makes.

**Lemma 4, function values of other shapes (B42).** *A cast of `h`, which casts a captured `g`.* Inside `h`, `g` runs as a parameter function runs in the frame of a callee (Lemma 5, B26): cast at `h`'s top, its base is the base of `h`'s cast. A store `g` makes into its own captures is then judged by B24 where `h` is cast, against the regions W8 makes true of them; and so on down for what `g` casts, since every function in that chain was written in a frame `h`'s cast can see the regions of. Cast below `h`'s top, or kept, or handed on so, `g` would run deeper than anything B42 can judge, and B42 refused it if it stores into what it captured. `h` itself counts as storing into what it captured, so B25 keeps it out of a series and away from a caller, and B26 judges it where it is handed over: W9. *A function written inside another.* B23 in the outer one's frame: Lemma 3 of *Function values* with `b′` for `b`, and the stores the inner one makes are among those checking found in the outer one's body, which B24 judges where the outer one is cast.

**Theorem, with function values of other shapes.** A program of the core language with the function values of section 3, accepted by rules B1 to B43, never reads or writes a freed object.

*Proof.* As before, with the cases above. ∎

### Exceptions

**Leaving early, by an exception.** An exception leaves statements, rabbits and frames from the middle, as a failure passed off does, and stops at the innermost `Try` with an exception handler that it is inside. Each rabbit it leaves is freed by *leaving early*. Each frame it leaves ran as Lemma 5 has it up to that point, so the call it leaves in the caller has had at most its own effects (B8, B16) and has given nothing back.

**Lemma 3, exceptions (B45).** The message is a new text in the arena on top at the `Try`, at level `b + d`, put there after the pops. That arena goes no earlier than the handler's end, since the handler runs at the `Try`'s level and opens only rabbits above it: `here(d)` is true of the message.

**Lemma 4, exceptions (B44).** The handler runs from the state at the raise, with the rabbits deeper than the `Try` freed and their names gone. The raise is in the body, at some depth of it, or in a function it calls, or at the end of a handler inside it that did not suppress. A raise between statements, at a block's end or at such a handler's end has its regions joined in as they are; one inside a statement leaves each of the `Try`'s names with its region before the statement or after it, both joined in; and by Lemma 4 on the body's statements up to there, those regions were true. The join is weaker than each, so the handler starts from true regions. After the `Try`, the program has come from the body's end, or from the end of a handler that suppressed, and the join is true of both. A handler that does not suppress leaves its `Try` as an exception from its end, which the `Try` around it has joined in.

**Theorem, with exceptions.** A program of the core language with the exceptions of section 3, accepted by rules B1 to B45, never reads or writes a freed object.

*Proof.* As before, with the cases above. ∎

### What the proof depends on

Facts F1 to F5, and one thing asked of the compiler: that the allocator override is in force only while the store itself runs, never while the value being stored is worked out. Today's compiler does not do that. For `Insert`, the value's expression is emitted inside the statement that `EmitStoreWithEscape` wraps, so a call in it runs with the allocator redirected, and what the callee thinks it made "here" lands somewhere shallower. B1 and B9 are false of such a call, so the value would have to be worked out into a temporary first.

On the runtime as it is now, growth no longer uses the override at all, so rules B5 and B6 would not set it and this dependency goes. The override is still what carries an escape *copy* to its destination, and a call inside a store still runs under it.

## 7. The mechanical check

A proof on paper can be wrong in the same way the rules it replaces were wrong, so the model in [soundness/model/](soundness/model/) tests it three ways.

`regions.py` holds a machine that follows F1 to F5, and two checkers: **A**, today's rules as section 4 describes them, and **B**, the rules of section 5. `search.py` generates random well-typed core programs, asks each checker whether it accepts, and runs every accepted program down every path of its `If`s, once with every growth reallocating and once with none. After every statement it walks everything reachable from every name in every frame. Reaching a freed object is a failure.

Every search below was run again on 2026-12-16 and 17, after the fixes to the model that writing the proof in Lean brought, and the counts of programs accepted are from that run. The programs held to the real tools were not run again: those counts are of the day each was made.

**The search.** Three runs of 400,000 programs each. "Tight" is a second generator that uses few names and mostly reuses them, so that statements act on each other more often.

| | ordinary, seed 7 | ordinary, seed 11 | tight, seed 13 |
|---|---:|---:|---:|
| programs generated | 400,000 | 400,000 | 400,000 |
| accepted by A (today) | 359,735 | 359,401 | 381,502 |
| accepted by A, and unsafe | 6,801 | 6,780 | 4,617 |
| accepted by B (repaired) | 312,890 | 312,479 | 344,559 |
| **accepted by B, and unsafe** | **0** | **0** | **0** |
| accepted by B, with a rabbit in it | 285,526 | 285,078 | 308,642 |
| accepted by B, with a function storing into a parameter | 89,970 | 89,417 | 60,954 |

The last two rows are there so that "B accepted nothing unsafe" cannot be read as "B accepted nothing interesting".

**Does the model match the real compiler?** Checker A in the model accepts unsafe programs of the same shapes as the probes of section 4, found without being told where to look. One of them, an outer value inserted into an outer series inside a rabbit, was found by the model first and confirmed on the real compiler afterwards (`grow-1`, `grow-2`).

**Is each rule needed, and could the search see it missing?** A search that finds nothing proves little unless it can be shown to find something. So each rule of B was removed in turn, and the search run again. The number is how many random programs it took before one was accepted and unsafe (seed 5).

| Rule | Removed | First unsafe program accepted: ordinary | tight |
|---|---|---:|---:|
| B5 | a store into a series made here does not compare levels | 14 | 57 |
| B5, B6 | growth is not sent to the series being grown | 3 | 7 |
| B6 | a store into a parameter is not recorded for the caller | 19 | 41 |
| B7 | a store is allowed where the level is not known exactly | 1,253 | 4,526 |
| B8 | a stored-into parameter may be passed from any depth | 19 | 41 |
| B9 | a fresh result is taken to be at depth 0, as today | 23 | 644 |
| B2 | an element of a parameter is taken to be the parameter | 42,569 | not in 400,000 |
| B2 | an element is taken to live exactly where its series does | 61,276 | 26,134 |
| B4 | a reassignment does not compare the value against the slot | 23 | 161 |
| B10 | after an `If`, the first arm is believed | 345,745 | 42,891 |

Every removal lets an unsafe program through, and the search finds it. The rarer ones are also pinned by directed programs in `witnesses.py`, each refused by B and accepted-and-unsafe once its rule is gone. The numbers say how hard a search has to look: a rule that takes 40,000 programs to miss is one that 400,000 programs test about ten times.

**Objects.** The model's programs gain a box, a crate and a series of boxes, and a method that sets `one`'s field, when the search is asked for them (`boxes`); without that word it makes exactly the programs it always did, and its numbers for seed 21 on the forwarding runtime are those of section 9 to the digit. Checker A has no objects, so only B is judged. On the runtime that forwards (2026-12-09):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 333,586 | 359,358 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, with a field set, a method or a store into a series of boxes | 206,623 | 213,766 |

Each object rule removed in turn (seed 5):

| Rule | Removed | First unsafe program accepted: ordinary | tight |
|---|---|---:|---:|
| B14 | a field set does not compare the value against the object's slot | 35 | 137 |
| B14 | a method that sets `one`'s field is not recorded for the caller | 164 | 2,448 |
| B16 | the caller does not check where the receiver is held | 164 | 2,448 |
| B17 | an object parameter or result carries no region | 2,871 | 975 |
| B16 | after such a method, the receiver is believed unchanged | not in 400,000 | not in 400,000 |
| B14 | with two series fields, a field set gives the object the value's region alone | not in 400,000 | — |

The last two rules are ones no random program reached. The first takes a box held inside a rabbit that leads to a series from outside it, a method giving it a series of the rabbit's, and then the box stored outward. The second takes a box made inside a rabbit, one of its two fields set to a series from outside, and then the box stored outward, still leading into the rabbit through the other. `witnesses.py` holds both programs (`receiver-keeps-region`, `field-replaces`), each refused by B and accepted-and-unsafe without its rule, and the real checker refuses both.

With the second field: 20,000 programs (seed 71), of which B accepted 16,556 and none unsafe; and held to the real tools, 10,000 (seed 72), of which the model called 600 unsafe, all refused by `check`.

The real tools were held to the same programs (`against_cufet.py ... boxes`): 80,000 of them, seeds 33, 34, 43 and 44, two of them tight. The model called 3,586 unsafe, and `check` refused every one, for a region. To show those were not refused for their series alone, each was run again with its object operations taken out: between two in five and half of them (four samples) then became safe, so it was the objects that made them unsafe, and the checker that refused them.

**Loops, recursion and failures.** The search gains `While` and `For each` loops with `Stop` and `Skip` (`loops`), functions that call themselves (`recursion`), and a `Try` around calls to a function that may fail (`tries`); each word adds its constructs and leaves the rest as they were. On the runtime that forwards (2026-12-10), each alone:

| | loops, seed 82 | recursion, seed 92 | tries, seed 96 |
|---|---:|---:|---:|
| programs generated | 20,000 | 20,000 | 20,000 |
| accepted by B | 18,440 | 17,582 | 17,935 |
| **accepted by B, and unsafe** | **0** | **0** | **0** |

And everything at once, objects with both fields included:

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 60,000 | 60,000 |
| accepted by B | 52,002 | 54,888 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, with an object operation | 32,209 | 32,854 |
| accepted by B, with a loop | 43,557 | 44,630 |
| accepted by B, with a `Try` whose body may fail | 19,616 | 20,100 |
| accepted by B, with a function that calls itself | 27,945 | 20,934 |

Each rule removed in turn (seed 5):

| Rule | Removed | First unsafe program accepted |
|---|---|---:|
| B18 | a loop body is checked once, from the regions before the loop | not in 100,000 |
| B18, B20 | what a name holds at a `Stop` is not joined into the regions after the loop | not in 100,000 |
| B19 | a `For each` name is taken to live exactly where its series does | not in 100,000 |
| B21 | a handler is checked from the regions before the `Try`, not those where it may fail | not in 400,000 (tight) |
| B22 | a function that calls itself is checked once, against an empty summary of itself | not in 200,000 |

The search reached none of these. Each witness needs several steps in a row (a name given something deeper on one turn, at a `Stop` or before a failing call, and then stored outward), which may be why, though that was not measured. So each is pinned by a directed program in `witnesses.py` instead (`loop-one-pass`, `stop-not-joined`, `row-exact`, `fail-not-joined`, `recursion-one-pass`), refused by B and accepted-and-unsafe without its rule. `row-exact` is unsafe only on the runtime that does not forward, since on the one that does an element of an outer series never lives in a rabbit. The real checker refuses the four others: `recursion-one-pass` for B22's own reason ("reaches 'f0', which stores something it makes into argument 2"), and the three about loops and failures by its rule that a name is judged at the depth of its `Define`, which is stricter than B18 to B21 and so refuses them before they matter.

Held to the real tools, 10,000 programs each: with loops (seed 83) the model called 275 unsafe, 77 of them unsafe only because of a loop; with recursion (seed 93), 357; with failures (seed 97), 304, 17 of them only through a failure. And everything at once, 20,000 programs (seed 103) and 20,000 tight (seed 104): 417 and 328 unsafe. `check` refused every one, for a region.

**Function values.** With `closures` the search writes functions with no name that capture up to two names around them and store into them or into their argument, keeps them in names and series of functions, hands them back and hands them to functions that cast them, in rabbits or not. It runs only on the runtime that forwards (2026-12-10):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 323,559 | 366,455 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, casting a function with no name | 143,430 | 162,724 |
| accepted by B, handing a function value to a function | 11,943 | 7,301 |

With everything else as well, 60,000 programs (seed 17): B accepted 47,838, none unsafe.

Each rule removed in turn (seed 5; ordinary in 20,000 programs, tight in 100,000):

| Rule | Removed | First unsafe program accepted: ordinary | tight |
|---|---|---:|---:|
| B23 | a function value lives where what it captured lives, its env forgotten | 189 | 5,530 |
| B24 | a cast does not judge what the function stores into what it captured | 7,857 | 37,703 |
| B24 | a cast of a known function does not judge what it stores into its argument | 2,552 | 16,349 |
| B24 | a cast of a function not known does not judge its argument | 2,652 | 79,005 |
| B25 | a function that stores into what it captured may be kept in a series or returned | not in 20,000 | not in 100,000 |
| B26 | such a function may be handed to one that casts it deeper or keeps it | not in 20,000 | not in 100,000 |
| B26 | a function handed over is not judged as though cast where it is handed | not in 20,000 | not in 100,000 |
| B27 | a call that gives back a function it was given is taken to give back only that one | not in 20,000 | not in 100,000 |

B25 and B26 need a function that stores into what it captured, which few random functions are, and then a particular use of it. `witnesses.py` pins each (`storer-kept`, `handover-deep-unchecked`, `handover-captures-unchecked`), refused by B and accepted-and-unsafe without its rule, beside three legal programs B accepts. The real checker refuses all three witnesses, each for B's own reason: the function "cannot be handed on as a value", is handed "to something that may cast it in a shorter-lived region", or is handed over "inside a region, with a container from outside that region in reach". Two of the legal programs build and run clean under AddressSanitizer; the third, a function capturing nothing that stores into its argument, kept in a series, the real checker refuses (section 9).

Held to the real tools, 10,000 programs each: with function values (seed 113) the model called 405 unsafe, tight (seed 114) 194, and with everything else as well (seed 115) 210. `check` refused every one, for a region. How many of them were unsafe because of a function value was not measured.

**Failures passed on.** With `passing` the search writes functions that may fail, which pass a failure off from inside their rabbits, loops and `Try` handlers, and calls of them that fail into a `Try`, pass the failure on again, or give a default with `but on failure` (2026-12-10):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 361,319 | 383,119 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, passing a failure off | 83,471 | 46,794 |
| accepted by B, with a call failing into a `Try` | 33,643 | 20,337 |
| accepted by B, with `but on failure` | 28,000 | 16,234 |

These ran on the runtime that forwards; 20,000 more with objects on the runtime of 0.29.0 (seed 23) gave none unsafe either. With everything else as well, 60,000 programs (seed 19): B accepted 48,084, none unsafe.

Each rule removed in turn (tight, seed 5, 100,000 programs): without B28's join, an unsafe program is accepted at program 27,462. Without B21's join of a failing call, and without B21's join at all, none is found, as before; `witnesses.py` pins both (`call-not-a-fail-point`, `fail-not-joined`), and `fallback-not-joined` too, beside two legal programs B accepts. The real checker refuses the two new witnesses by its rule that a name is judged at the depth of its `Define`, which refuses `w` even when the default is `v` from outside. The two legal programs build and run clean under AddressSanitizer.

Held to the real tools, 10,000 programs each: with `passing` (seed 116) the model called 308 unsafe and `check` refused 298; tight (seed 117), 149 and 144; with everything else as well (seed 118), 244 and 243. Run again after the fixes below: 308, 149 and 253 unsafe, and `check` refused every one. **The first time, `check` accepted 16**, and each has a call wrapped in `but on failure` or `or pass the failure off`. All 16 ran the same on both backends, but the shape is a bug, written down by hand from them: inside a rabbit, `v5 becomes cast h0 on (w).` with `v5` outside is refused, as section 9's ruling has it, while `v5 becomes (cast h0 on (w) but on failure w).` and `v5 becomes cast h0 on (w) or pass the failure off.` are accepted. The compiler copies the value out, so nothing freed is read, but with `h0` handing back its argument, the interpreter shows `v5` as `w` and the compiled program a copy of it: after `Insert 7 into w.`, `(7)` interpreted and `()` compiled. `but void is` and `when … otherwise` had the same blind spot, and so did the copy the compiler makes: a wrapper of values that all live outside was copied out as though made in the rabbit. Found and fixed 2026-12-10, in both checkers; the fixtures are `escape-fallible-call-kept-through-*`, `escape-choice-kept-through-when`, `escape-voidable-kept-through-but-void`, `fallible-call-result-kept-legal` and `choice-of-outer-values-kept-legal`.

Found while writing the generator, not by the search: a function with no name written inside a `Try` or a loop is checked as though its body were inside that `Try` or loop, though it runs where it is cast. A bare call that may fail was accepted in it and then escaped unhandled; `Stop.` was accepted in it, and the C written for it did not compile. Not about regions; fixed the same day, in both checkers and both parsers.

**Maps.** With `maps` the search writes a map from number to series of number, stored into by key with a key it has or a new one, and read with `but void is` (2026-12-10):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 324,820 | 350,373 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, storing into a map | 76,306 | 63,689 |
| accepted by B, reading an entry of a map | 96,016 | 81,386 |

On the runtime of 0.29.0, 100,000 more (seed 29): B accepted 74,813, none unsafe. With everything else as well, 60,000 (seed 23): B accepted 46,845, none unsafe.

Each rule removed in turn (tight, seed 5, 100,000 programs): without B31's join, an unsafe program is accepted at program 27. Without B31's weakening none is found; it matters only on the runtime of 0.29.0, where an entry that is grown grows where the allocator points, and `witnesses.py` pins it (`entry-keeps-exact`) and the join too (`entry-default-not-joined`), beside two legal programs B accepts. The real checker refuses `entry-default-not-joined`, and accepts `entry-keeps-exact`, which builds and runs clean under AddressSanitizer: on the runtime as it is now an entry grows at home. One of the two legal programs did not run the same: an entry of a map from outside, stored into the same map inside a rabbit, was copied by the compiled program and shared by the interpreter. The same was true of `item 1 of x` with `x` from outside, stored anywhere outside: the copy rule took an element for something made in the rabbit. It counts an element as from no deeper than what it is read out of now. And a row of a table made in the rabbit, which was copied too, is refused now, as a call's result made there is (section 9): all the checker knows of a row is that it is no deeper than its table. That refuses a row that came from outside as well, which is safe; it is marked provisional, and ROADMAP has what would let it through. No program in the corpus, the probes, or the interpreter's and the compiler's region tests is refused by it (measured 2026-12-10).

Held to the real tools, 10,000 programs each: with `maps` (seed 119) the model called 955 unsafe, tight (seed 120) 760; with everything else as well (seed 121, on the build with the element rule), 318. `check` refused every one, for a region.

**Tasks and channels.** With `tasks` the search starts a task inside a rabbit, from a block of the statements above that reads what it captured and stores only into its own, and either awaits its result or has it sent through a channel; the result is a series or a series of series (2026-12-11):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 365,582 | 384,926 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, with a task | 231,697 | 231,078 |

On the runtime of 0.29.0, 100,000 more (seed 29): B accepted 81,131, none unsafe. With everything else as well, 60,000 (seed 25): B accepted 47,637, none unsafe, 16,985 of them with a task.

Each rule removed in turn (tight, seed 5, 100,000 programs): without B34, so that what a task gives back is taken to live outside every rabbit, an unsafe program is accepted at program 15,545. Without any of B33's three parts (casting such a function, handing it on, keeping it) none is found in 100,000, and none can be: the task changes its own copy (section 5). Each is still refused by B, as the language refuses it. `witnesses.py` pins all four (`awaited-at-zero`, `task-casts-storer`, `task-hands-storer`, `task-keeps-parameter`), beside a legal program B accepts in which a task reads what it captured, through a function value too. The real checker refuses both witnesses; the legal program is accepted, and builds and runs the same under AddressSanitizer as interpreted.

**A hole, found while writing the rules, not by the search.** A function value crosses into a task as itself: its captures are not copied, as the task's other captures are. A task that cast a function written outside it, which stored a series into one of its captures, was accepted; the series was made in the task's arena, freed when the task ended, and the compiled program then read it: heap-use-after-free under AddressSanitizer. Closed 2026-12-10, in both checkers, by B33: a task may not cast a function it captured that changes anything it captured. The fixtures are `escape-task-casts-a-function-that-stores-into-its-capture`, `escape-task-casts-a-function-that-changes-its-capture` and `task-reads-through-a-captured-function-legal`. B33 as the checker first had it asked only of a function the task captured by name, defined as a function with no name. A function that changes only numbers or text in what it captured could still reach a task two ways, kept in a series of functions or handed in as a parameter, and race the thread that made it: not a read of freed memory, but a race on a series' buffer, which C does not define. Both are refused since 2026-12-11: such a function cannot be handed on as a value, as B25 has it for one that stores, and one handed straight to a function is refused where it is handed if that function may cast the parameter in a task, or keep it, which is B33's "may be a parameter". Neither refuses a program in the corpus. The fixtures are `escape-function-that-changes-its-capture-kept-in-a-series` and `escape-function-that-changes-its-capture-handed-to-a-task`.

**The same race, four more ways (2026-12-16).** Found while formalizing B43, by asking what a task may do with what a captured function gives back: the model accepted it, and so did `check`. A task could still change a number or a series of number of the thread that made it through a captured function that gives the series back; through one that casts another which changes it; through one that changes it by a second name of its own; and through a function written with `Bind` inside another, which the check did not look at. Compiled, a task and its rabbit each inserting 200,000 numbers lost between 12,000 and 32,000 of them, differently on every run. A series of series was not at risk: storing what the task made was refused already, for its region. Closed in both checkers: what each function changes of what it captured is now followed through the functions it casts and the names it gives things, and a task may not use one that gives a capture back. A function nothing names there is judged by the type it gives back. No program in the corpus is refused. Still accepted then: a captured function that only READ something the other thread was changing. Compiled, a task that cast one while its rabbit went on inserting printed `6` or `1799970006` from one program, by which thread ran first (2026-12-17). Since then a task gets its own copy of a function value and of what it captured, in both backends, which closes the read; a change through such a function is still refused, since it would be lost in the copy, and one that gives back what it captured is accepted again. The fixtures are the three `escape-task-…` added on 2026-12-16, `task-casts-functions-that-give-back-nothing-captured-legal`, `task-reads-a-series-its-rabbit-changes-legal`, `task-changes-what-a-captured-function-gives-back-legal` and `task-casts-a-function-from-a-series-that-gives-back-its-capture-legal`.

Held to the real tools, 10,000 programs each: with `tasks` (seed 122) the model called 348 unsafe, tight (seed 123) 183, and with everything else as well (seed 124), 297. `check` refused every one, all for a region but three in seed 122 and three in seed 124: in seed 122 because the task changed something it captured, which `check` refuses before it looks at regions; in seed 124 one of that kind, and two for a `but on failure` on a call that cannot fail, which the generator should not write. And 1,500 random programs of the wider language with tasks, built under AddressSanitizer (`fuzz_cufet.py`, seed 11, 2026-12-11): 1,176 accepted and run the same by both backends, none reading freed memory; 324 refused, 308 of them for a region, 14 for a task changing what it captured, and 2 for a constant the generator meant to define and never did.

**Text.** With `text` the search makes texts (`"t{1}"`) and series of text, kept in names, stored into series by `Insert` and `Item 1 of x becomes`, given to a name with `becomes`, read by `item 1 of`, and handed to functions and back (2026-12-11):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 372,758 | 388,165 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, copying a text | 55,118 | 32,071 |

With everything else as well, 60,000 (seed 27): B accepted 48,292, none unsafe, 2,396 of them copying a text.

Each rule removed in turn (tight, seed 5, 20,000 programs): without B35's copy, an unsafe program is accepted at program 49; with a copy into the frame's base for a target not known exactly, in place of the target's own arena, at program 3,043; without B36's copy, at program 73.

Held to the real tools, the question is not whether `check` refuses, since a text is never refused, but whether the compiled program copies where B does. Of 6,300 programs (seeds 125, 126 and 127, the last tight), the model called 310 unsafe as written, with no copies made. `check` refused 130 of them, all for a region; why each was unsafe was not looked into. It accepted 180, and every one is safe with the copies B asks for; each was built and run with `chance` true and false, after a churn that hands freed memory out again, and ran the same as interpreted.

**Records.** With `records` the search prints its boxes as records: `a record with (the items (…))`, `the items of b`, and a crate as a record holding one. A record is copied where it is stored and shares the series in it, as an object does, so the values and B's rules are the box's and its numbers are those above; only the real tools' code differs (2026-12-11). Held to them, 5,000 programs each (seed 128; tight, seed 129; with everything else as well, seed 130), the checker as it was accepted 109, 114 and 20 programs the model called unsafe. None read freed memory: a record kept outside its rabbit was copied out whole, series and all. But the compiled program then kept a different series from the one the interpreter keeps, and printed `()` where the interpreter printed `(7)`. An object in the same place was refused, though nothing in it ends with the rabbit.

The rule now is the model's: a record or an object written out lives as deep as the containers in its fields (`FieldsDepth` in C#, `fields-depth` in Cufet), and a store's copy of one copies its text and shares its containers (`cchan_N_escapeshare`, `cchan_N_homeshare`). On that build the same seeds found 5 programs that `check` accepted and that read freed memory compiled. A record that a call handed back, or that was read out of a field of a record, had no depth recorded at all, since only a reference type's was; the old whole copy had hidden that. A record that holds a container now has its depth recorded wherever a reference type's is (`TracksDepth`, `tracks-depth`). Then the model called 275, 186 and 154 unsafe. `check` refused all 275 and all 186. In seed 130 it refused 141, one of them for a reason other than a region, and accepted 13, each running the same compiled as interpreted: 12 safe only by a copy of a text, and one whose text the real compiler copies where B refuses the program for another reason.

**Objects of other shapes.** With `shapes` the search makes nodes, and with `maps` and `closures` pouches and holders: each made from what it is given, its field read, set and stored into, a node read out of a node's kids, an entry read from a pouch, and a holder's function cast (2026-12-11):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 305,308 | 349,419 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, with a node | 182,875 | 175,968 |
| accepted by B, with a pouch | 123,162 | 115,309 |
| accepted by B, with a holder | 17,320 | 18,302 |

With everything else as well, 30,000 (seed 31): B accepted 23,903, none unsafe.

Each rule removed in turn (tight, seed 5, 100,000 programs): without B14's bound on these fields, an unsafe program is accepted at program 144. Without B38's weakening none is found in 100,000; `witnesses.py` pins it (`kid-keeps-exact`), beside a tree grown in a rabbit from nodes made outside it, which B accepts and which is safe.

Held to the real tools, 10,000 programs each: the model called 707 unsafe in seed 140 and 481 in seed 141 (tight), and `check` refused every one. With everything else as well, seed 142: of 276 unsafe, `check` refused 263; the other 13 run the same compiled as interpreted, 12 of them safe only by a copy of a text, and one whose text the real compiler copies where B refuses the program for another reason.

Writing the model found a fault outside what this section measures: a node put into its own kids makes a cycle, and printing it, comparing it and copying it into a task each followed the cycle until the stack ran out, on both backends. It is fixed (CHANGELOG), and the model takes a copy that meets a cycle as the run stopping.

**Maps of other shapes.** With `mapshapes` the search makes maps with text keys, maps of maps and maps of objects: stored into and read by key, a key made in a rabbit and stored further out, a loop over a map's rows, and a key removed (2026-12-12):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 320,216 | 341,140 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, with a text key | 13,543 | 13,719 |
| accepted by B, with a map of maps | 95,747 | 95,344 |
| accepted by B, with a map of objects | 96,489 | 95,610 |
| accepted by B, looping over a map | 33,221 | 30,582 |
| accepted by B, removing a key | 51,269 | 48,468 |

With everything else as well, 20,000 (seed 33): B accepted 15,779, none unsafe.

Each rule removed in turn (tight, seed 5, 100,000 programs): without B41's copy, an unsafe program is accepted at program 4,791, a text key made in a rabbit stored into a map made outside it. Without B40's weakening none is found in 100,000; `witnesses.py` pins it (`map-row-exact`), beside a loop over a map that B accepts and that is safe.

Held to the real tools, 10,000 programs each: the model called 953 unsafe as written in seed 150 and 759 in seed 151 (tight), and `check` refused 858 and 706; the other 95 and 53 are made safe by a copy and run the same compiled as interpreted. With everything else as well, seed 152: of 331 unsafe, `check` refused 322, two of them for another reason, and the other 9 are safe by a copy and run the same both ways. None accepted was wrong.

**Function values of other shapes.** With `fnshapes` the search makes function values that give back a series, functions with no name written inside others, and a function cast inside another that captured it (2026-12-12):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 326,945 | 365,556 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, a function value giving back | 75,816 | 84,309 |
| accepted by B, a function inside a function | 100,029 | 101,892 |
| accepted by B, casting a captured function | 33,047 | 32,130 |

With everything else as well, 20,000 (seed 35): B accepted 16,734, none unsafe.

Each rule removed in turn (tight, seed 5, 100,000 programs): without B43, an unsafe program is accepted at program 11,115, a new series given back by a function value cast in a rabbit and stored into a series from outside it. Without any of B42's three parts none is found in 100,000; `witnesses.py` pins them (`captured-cast-unjudged`, `captured-deep-unchecked`, `casts-not-storers`), beside three programs B accepts that are safe.

Held to the real tools, 10,000 programs each: the model called 396 unsafe in seed 160 and 200 in seed 161 (tight), and `check` refused every one. With everything else as well, 2,000 (seed 162): of 62 unsafe, `check` refused 58; the other 4 are safe by a copy and run the same both ways. None accepted was wrong. Holding it to the real tools found an object with a map field that would not build when the program never makes one (CHANGELOG).

**Exceptions.** With `exceptions` the search raises an exception anywhere, inside a function too, and catches it in a `Try` whose handler suppresses it or raises it again; with `text`, the handler stores the message (2026-12-12):

| | ordinary, seed 7 | tight, seed 13 |
|---|---:|---:|
| programs generated | 400,000 | 400,000 |
| accepted by B | 379,715 | 391,940 |
| **accepted by B, and unsafe** | **0** | **0** |
| accepted by B, raising into a `Try` | 166,462 | 151,731 |
| accepted by B, raising out of a function | 115,588 | 69,553 |
| accepted by B, raising again | 182,315 | 169,676 |
| accepted by B, storing the message | 75,583 | 81,811 |

With everything else as well, 20,000 (seed 37): B accepted 17,029, none unsafe.

Each rule removed in turn (tight, seed 5, 100,000 programs): without B45, an unsafe program is accepted at program 536, the message stored into a series from outside the rabbit its `Try` is in. Without any of B44's three parts none is found in 100,000; `witnesses.py` pins them (`raise-not-joined`, `raise-only-where-written`, `suppress-not-joined`), beside three programs B accepts that are safe.

Held to the real tools, 10,000 programs each: the model called 217 unsafe as written in seed 170 and 131 in seed 171 (tight), and `check` refused 111 and 63; the other 106 and 68 are made safe by a copy of the message and run the same compiled as interpreted. With everything else as well, 2,000 (seed 172): of 36 unsafe, `check` refused 35, and the other is safe by a copy and runs the same both ways. None accepted was wrong.

The limits of the searches are the limits of any search: it covers small programs in the core language, it is not exhaustive, and it shares the model's reading of the runtime. It is evidence for the proof, not a replacement for it.

### The proof in Lean

The theorem is proved in Lean 4 (2026-12-12 to 2026-12-16), for everything section 6 covers: both runtimes, and rules B1 to B45. It is `Cufet.sound`, in [soundness/lean/CufetSound/Theorem.lean](soundness/lean/CufetSound/Theorem.lean):

> A typed program that checker B accepts, run with the copies and the growth it asks for, never reaches a freed object, whatever the program's choices, and whether growth moves a buffer or not.

Nothing in it is left unproved, and it rests only on Lean's own three axioms (`propext`, `Classical.choice`, `Quot.sound`). It uses no library but Lean's.

What it does not say:

- **It is about the model, not the compiler.** The machine and checker B are written again in Lean, and the theorem is about those. They are held to the Python model by running both on the same programs (`export.py` and `difftest`): 162,231 programs on 2026-12-16, and 45,910 more on 2026-12-17, once both copied a function value into a task, with the same verdict and the same annotations on every one. The model is held to the real tools by the runs above.
- **The runtime is simplified where the model's is.** A task runs to its end where it starts, rather than beside its rabbit, and an arena merged into another is taken to move its objects there in one step. That the runtime's forwarding amounts to that is proved in section 9, on paper, and not in Lean.
- **A run has limits.** As in the Python model, a `While` takes at most three turns, a run at most 400 statements, and calls nest about forty deep. A run that meets a limit stops there and counts as safe, as one that takes an item of an empty series does. The lemma about a loop is proved for any number of turns.
- **The program has to be typed.** Every name is declared once and holds a value of its type, which the real checker sees to before any rule about regions is asked.
- **It is about freed memory only.** Whether a task's change would be lost in its copy, which B33 refuses, is not what it says, and the proof does not use B33 (section 5, *Tasks and channels*).

Writing the proof found two holes in the model's checker that no search had, each a rule of section 5 that the model did not follow, or that was written too narrowly. A call that gives back a function it was given was taken to give back only that one (B27), and a function that stores into what it captured could be handed on by a task, or kept, as long as the task did not cast it itself (B33). The real checker refused both already. It also found the races of *Tasks and channels* above, which the real checker did accept. The directed programs for these are in `witnesses.py` (`result-function-known`, `task-hands-storer`, `task-keeps-parameter`), with one for `Skip` (`skip-not-joined`), which nothing had pinned. On 2026-12-17 the runtime came to copy a function value into a task with what it captured, and the proof follows it: the machine makes the copy a new env at the task's top, with a copy of each thing it captured (`copyF_ok` in `Copy.lean`), and the checker takes what a captured function gives back of its captures to be at the task's top.

## 8. What is not covered

The theorem is about the core, with the objects, loops, recursion, failures, function values, failures passed on, maps, tasks, channels and text of section 3. For each thing left out, this is what a proof would have to add. None of it has been done.

- **Objects of other shapes.** A record is a struct copied by the same rule and has no methods, so it is the box without B16. The model has no record of its own: it prints its boxes as records, which holds the real tools to the box's rules (section 7, *Records*). An object holding a map, a function value or itself through a series is in the model (section 7, *Objects of other shapes*). Left out: a holder handed to a function or handed back, a method on a node, a pouch or a holder, and objects that mix these shapes.
- **Maps of other shapes.** Text keys, maps of maps and of objects, a loop over a map and removing a key are in the model (section 7, *Maps of other shapes*). Left out: a key that is a record or an object, a map of function values, and a set, which is stored as a map of each value to itself.
- **Function values of other shapes.** One that gives a series of number back, one written inside another, and one that casts a function value it captured are in the model (section 7, *Function values of other shapes*). Left out: function values of other types (given anything but one series of series, or giving back anything but a series of number), and one that gives a value back handed to a function, kept in a series or handed back. Each is the same rules over other types, B43 for its result and B25 and B26 for where it goes; that is argued, not searched.
- **Exceptions.** A raise anywhere, a `Try` with an exception handler that suppresses it or raises it again, and its message are in the model (section 7, *Exceptions*). Left out: an exception in a task that sends through a channel, which the runtime raises at its rabbit's `Done.`, after the rest of the rabbit has run; the model raises it at the task. B44 has the regions at the rabbit's end joined in, as the end of a block of the body, so that case is argued, not searched. (This bullet said until 2026-12-10 that a rabbit left by passing a failure off is merged down as a `Return`'s is; the compiler frees it, and section 5 has that now.)

## 9. What the repaired rules cost, and what was built instead

The rules of section 5 were chosen to need no runtime change, and that has a price. On the runtime of 0.29.0 they refuse three things that are ordinary:

1. **Calling a function that stores into its parameter, from inside a rabbit, on a series from outside.** This was `param-1`. It was unsafe, and with that runtime there was no safe way to compile it, so the refusal was correct.
2. **Growing or storing into an element.** `Insert 5 into item 1 of table`, and `Insert 5 into row` inside `For each row in table`. The checker cannot know where an element lives, only that it is no deeper than the series it came from (`element-1`, `element-2`).
3. **Storing into a series whose region was joined across an `If`.**

In the model's random programs, B refuses about one program in six that would in fact have run safely. The rules of 0.29.0 refuse about one in sixteen, and accept unsafe ones.

The second refusal is the one that would hurt real programs: a table of rows is the commonest nested shape there is. It comes entirely from O3. If the series header records which arena it was allocated in, a growing series can always put its new buffer there, and O3 is met by the runtime instead of by the checker. B5 and B6 then need exact levels only for stores of *series into series*; a number can be stored into any series at all.

That variant was put in the model first (`regions.HOME`), and the search run on it, 60,000 programs, seed 21:

| Runtime | B accepts | B accepts, and unsafe | B refuses, though safe as written | A accepts, and unsafe |
|---|---:|---:|---:|---:|
| 0.29.0 | 46,804 | 0 | 9,032 | 1,034 |
| header remembers its arena, a merged arena forwards | 53,374 | **0** | 3,865 | 212 |
| header remembers only its depth | 53,374 | **82** | 3,864 | 294 |

Two things to read off it. The runtime change alone removes about four fifths of what the rules of 0.29.0 get wrong, and no program is refused for it. And the cheap version of it is unsound: a `Return` out of a rabbit merges that rabbit's arena into the one below (F3), so a series made inside and returned is no longer at the depth it remembers, and its next growth inside some later rabbit lands in that rabbit. The header has to name the arena, and a merged arena has to forward to the one it was merged into.

### What was built

The second row. Both compilers give a series and a map header its arena and grow it there, and `cufet_arena_merge_down` leaves a forwarding stub. That is "F4 now" in section 2, and it is why six probes are right. Nothing was refused that was accepted before.

It is proved here, over every step the runtime takes with arenas, and checked on a model of the C that tries every sequence of those steps up to a length (`docs/soundness/model/arenas.py`), besides the model's search and the test suite.

**The state.** Each thread has its own stack of arenas (`cufet_arenas`, `_Thread_local`). An arena is a heap block holding the list of blocks allocated in it, a `fwd`, and the clean-ups to run when it goes. An arena on the stack is *open*; one a merge has emptied is a *stub*; one freed is gone. A container (a series, a map, which a set is stored as, or a chase) is a header and its buffers, and the header records an arena, `home`. Its *chain* is `home` and each `fwd` after it; its *end* is the arena the chain stops at.

**Claim.** On every thread, after every step:

- **I1.** Every open arena is live and forwards nowhere.
- **I2.** Every stub is live, and is one of the blocks of the arena at the end of its own chain.
- **I3.** The chain of every live header meets no freed arena, and ends at the arena whose blocks hold the header.

So growing a container, or copying a value into it, allocates in the arena that holds its header, which is W1 of section 6: `cufet_arena_alloc_in` and `cufet_alloc_home` each walk the chain first.

**What the runtime does to arenas**, read from the code generator, every case of it:

- **Opened** (`cufet_arena_push`), by a rabbit and by a pull of a module that says `with region`. A new arena goes on top.
- **Freed** (`cufet_arena_pop`), at `Done.` and by every way out of the block that carries no value: `Stop`, `Skip`, a failure that goes to a handler or is passed off, a `Try`'s catch popping down to the depth it recorded, an interrupt, and the end of `main`, of a task and of a pipe stage. The top arena and every block it holds are freed, stubs among them.
- **Merged** (`cufet_arena_merge_down`, F3), by a `Return` out of the block. Every block of the top arena `a` moves to the one below, `p`; `a` becomes a stub with `fwd = p`, and is made one of `p`'s blocks.
- **Allocated in.** `cufet_arena_alloc` allocates at the end of `cufet_alloc_home`'s chain if that is set, else at the override's depth if that is set, else in the top arena, and `cufet_arena_here` names the same arena by the same rule. `cufet_arena_alloc_at` allocates at a depth on the stack, for an exception's or a failure's message. `cufet_arena_alloc_in` allocates at the end of a header's chain, or as `cufet_arena_alloc` does for a header with no arena.
- **A header made.** A container's `_new`, and a copy of one made with the arena allocator, allocate the header with `cufet_arena_alloc` and record `cufet_arena_here()` (`CopyHome`), with nothing in between.

**Two facts the cases use.** *Balance:* every arena opened is freed or merged exactly once, by the block that opened it, so the arena an exit frees or merges is the one its block opened, and no merge is asked of a thread's bottom arena. A pull of a region broke this until 2026-12-12 (CHANGELOG); `main` now checks at its end that only its own arena is open (`cufet_unbalanced`), and the tests that build programs fail when it is not. *Redirection is brief:* the override and `cufet_alloc_home` are set for one store and restored after it, and the store opens and frees arenas only in pairs above the depth it started at, so the arena either names stays open while it is set.

**Proof,** by induction over the steps. At the start a thread has one open arena and no header.

- *Opened.* The new arena is live and forwards nowhere (I1). No chain and no block changes.
- *Freed,* the top arena `t`. By I2 a stub is a block of the end of its own chain, so the stubs freed with `t` are exactly those whose chains end at `t`, and every other stub lives (I2). A header in `t` is freed with it. A header that lives is in some other arena `x`, and its chain ends at `x` by I3, so every stub on that chain is a block of `x`, not of `t`: none is freed, and the chain still ends at `x` (I3). The open arenas below `t` are untouched (I1). That no live chain reaches a freed arena is also why a freed arena's address, handed out again for a new one, cannot be mistaken for it.
- *Merged,* `a` into `p`. `a` was open, so by I1 no chain passed through it: the chains that met `a` ended there. Each now ends at `p`, which holds every block `a` held, the headers whose chains those are and the stubs among them (I2, I3). `a` is live and is a block of `p`, the end of its own chain (I2). No other chain changes. A merge of a thread's bottom arena would free it instead, and by balance none is asked for.
- *A header made,* in the arena `cufet_arena_alloc` chose. Its `home` is the arena `cufet_arena_here` chose, by the same rule from the same state, so its chain is that arena alone, or one that ends there (I3). Under `cufet_alloc_home` that arena is the end of a live header's chain, open by I3 and kept open while it is set.
- *Allocated in.* `cufet_arena_alloc_in` walks the header's chain, which by I3 meets no freed arena and ends at the header's own arena: the buffer goes there (W1). Every other allocation adds a block to an open arena and changes no chain. ∎

**Threads.** The claim is per thread, since each thread's arenas are its own. A value crosses only as a copy: deep-copied to the heap (`cchan_N_heapenv`), and deep-copied again into the receiving thread's arena where it is received, awaited or given to a task (`cchan_N_arenacopy`), the copy recording that arena. A header on the heap records no arena and is never grown, only copied out and freed. What a task captures is copied into its own arena the same way, all but a function value, whose env is shared. So the claim needs one thing of the checker: that no thread grows a container held in another thread's arenas, or copies into one. The language refuses a task that changes what it captured, and section 3 leaves out the one way around that the model does not have, a function value reached through a series.

**Checked mechanically.** `arenas.py` follows the C's steps on one thread: it opens, frees and merges arenas, makes headers and grows them, and sets the override and `cufet_alloc_home` for a store. It tries every sequence of those up to 12 steps, three arenas deep with three headers, and checks I1 to I3 and W1 after each step: 350,070 states, and the invariants hold in all of them. Four runtimes that are not the one built are each caught within four steps: a header that remembers only its depth (the third row of the table above), a stub freed at the merge, growth that does not follow `fwd`, and a header that records the top arena when the allocation went elsewhere.

This is the runtime half. W2 to W5 are about what the checker allows, and section 6's argument for them uses W1 only as a fact about where buffers are. It needs no change for this runtime, which asks less of the checker than the one it was written for.

Then O1, in both checkers, which is rule B9 fitted to the checker as it is. The checker keeps its one number per name; a function's return-depth signature gained a third kind of entry beside "this parameter" and "the receiver", meaning "something the function made, or anything not traced to a parameter". A call whose signature holds it is as deep as the call. The walk that builds the signature no longer names the statements it enters: it reaches every `Return`, `Define` and `becomes` of a body and stops only at a body that returns for itself, and anything it cannot trace counts as made. That is coarser than B9, which can tell "exactly here" from "no deeper than here", and the difference costs nothing until a store needs the exact answer, which is O2.

What it refused that was accepted before, measured: none of the 229 programs in the repository, and three of the 1,128 hand-written programs the two checkers are compared on. All three were the hole itself, written down earlier as accepted: a series a call made inside a rabbit, inserted into a series outside it.

Then O4, in both checkers, which is B6 with B8 fitted to the checker as it is, and carried further than the core language goes.

- **A pair.** As a body is checked, each store of a series, a map, or an object holding one is written down as a pair of places: where the value may come from and where it may go. A place is a parameter, the object a method is cast on, "something this body makes", or a name the body captured, with that name's depth where the body was written. The walk of O1 says which.
- **At a cast**, each pair of the function cast is judged with the real depths: an argument's, the depth of the cast for what the function makes, a captured name's own. The source may not be deeper than the target. This is done after every body has been checked, so the order functions are written in does not matter, and a function that hands its parameter to one that stores takes that store as its own.
- **A captured depth** is counted in the body the function was written in. A cast from that body compares it directly. A function written beside it captures the same names and takes the pair over. A parameter of the body around is carried up as that body's parameter. From anywhere else the two counts cannot be compared, and the store is refused in the body.
- **A function handed to another function** is judged where it is handed over, as though it were cast there on anything the receiver is given or makes. That is wrong only if the receiver casts it somewhere deeper, so each function records which of its function parameters it casts inside a rabbit of its own, or keeps, or hands on to a function that does, and a function that stores is refused for such a parameter. A function that stores nothing is not looked at.
- **Kept where nothing follows it**, in a series or a field or handed back, a function that stores is refused.

Nothing is refused where a function is written. The first version of this rule did refuse there: a function with no name could store into nothing it captured, and a function that stored into its parameters could not be a value at all. That was sound and refused ordinary programs with no rabbit in them, a closure gathering rows into a list being one, so it was taken out.

What it refused that was accepted before, measured on the rule as built: none of the 235 programs in the repository and none of the 1,134 hand-written programs. That is no evidence that the refusals are rare, only that neither corpus holds the shapes; 45 programs written for the rule, accepted and refused, are in the parity list now.

It is not proved as built. The model has function values now (B23 to B27), with rules coarser than these in one direction and finer in another: they ask a store into a captured name to be exact where the pairs ask only that the source be no deeper, and they let a function that stores into its argument be kept, judging the argument at each cast, where the real checker refuses to keep any function that stores. Section 7 holds the real tools to the model's programs with function values; section 9 measures the difference.

Then O2, in both checkers. B5 to B7 refuse every store whose target is not known exactly; this keeps two lower bounds instead and refuses only what goes below them.

- **Two more numbers for a name**, beside the depth it was defined at: how deep the container it names is (a second name takes this from the name it stands for), and how deep the shallowest thing reachable through it is. Both only ever go down.
- **What lowers the second:** a store into the name, by any path; a new value for it; and a cast, by what its callee really stores between its arguments (every pair of them, where the callee is not known).
- **The judgment:** a store into the container a plain name names is held to the first number; a store through an element or a field, to the second. It is made after the whole program has been checked, against the numbers as they ended, because a statement further down a loop can lower a number that a store further up depends on.
- **Inside a function** every depth is 0 and the numbers say nothing, so the walk of O4 keeps, for each local, what has been stored into it. A store through an element or a field of a local is a store into any of those; a store into the local itself is not.

`holds-1` and `holds-2` were written while fitting this: the first two programs of this obligation could be refused by reading a second name's depth from the name it stands for and a field's from its object, and that alone would have left both of these accepted.

- **A field of an object written out** into a name, and given no other kind of value, is a name of its own, in both of the above: an object is held by value, so `copy's children` IS the series written into that field, not something the object might hold. Without this a function that writes a node out and inserts copies of its argument's children into the node's own field was taken to store into its argument; `copied-node` in the checker written in Cufet is that shape.

Known to be coarser than it need be, and refusing a program that is safe: an object made from an argument (not written out), then a method that grows the object's own field (from O4).

It is not in the model and not proved.

Then text, O4's second half. A text, or anything else held in a region that holds no container, is never refused: one stored where it would outlive its region is copied to where it is stored. That needs the depth of the target, and inside a body a parameter, the object a method is cast on and a captured name have none the body can know.

- **The checkers** mark such a store `-1` (`HomeEscape` in C#) where the walk of O4 finds that its target may be something from outside the body, or something that outlives every region. Both checkers decide it at the end of the check, as they decide the stores of a series.
- **The compilers**, for a store marked `-1`, copy the value into the region the target lives in, found when the program runs: a series' or a map's own arena, which its header has recorded since O3, or the program's own arena for a field of an object, which records none. A field's copy is therefore kept until the program ends.
- **Setting an item** (`Item 1 of names becomes …`) copied nothing at all, even outside any function, where every other store copied; `text-1` is that program, and it read freed memory on the compiler written in C#. It copies as inserting does now.

What is left is what no test can show: section 6 proves the core, on paper and in Lean, the arena that forwards is proved above, and O2 and O4 as built are checked by the probes, the suite and the model's random programs run against the real tools (`docs/soundness/model/against_cufet.py`), not by proof. That search's first run, on 2026-11-19, found `result-5`.

The model knows only the core, so the rules of the full language are searched a second way (`docs/soundness/model/fuzz_cufet.py`): random programs written straight in Cufet, with text, maps, an object with fields, a method and a getter, functions as values, closures, a series of functions and functions nested in functions, tasks (awaited, and sending through a channel), fallible functions and `Try`. Each one `check` accepts is built under AddressSanitizer and run both ways, which reports any read of freed memory on the first run, with no model to be wrong. Its runs on 2026-11-19 found no read of freed memory. They found bugs that were not about regions — in the compilers, in a task's capture check, and in a task that fails before it sends — all fixed (CHANGELOG). After the first fixes, 4,000 programs had 2,917 accepted and run clean and 1,056 refused by the region rules; with tasks and `Try` added, 1,000 more had 755 accepted and run clean.

**What objects cost.** Measured on 2026-12-09 by giving the real checker programs the model calls safe, with and without objects (seeds 52 and 53):

| | safe programs | refused by `check` | of them, for an object operation |
|---|---:|---:|---:|
| series only | 956 | 68 (7.1%) | — |
| with objects | 949 | 129 (13.6%) | 38 |

Checker B in the model refuses 6.8% of safe series programs (section 9's search, seed 21) and 11.6% of safe programs with objects (section 7's, seed 7), so the real checker tracks the repaired rules for objects as it does for series. Programs with objects refuse more because they hold more stores. The refused programs, shrunk, are the kinds the core already has: a store that would leave a value dangling, in a function never called or of a value never read again. In one place the real checker is stricter than B, for series and objects alike: it judges a name by the rabbit it was defined in, so `Define ys as xs.` followed by `xs becomes ys.` inside a rabbit is refused, though `ys` names the series from outside.

**What function values cost.** Measured on 2026-12-10 the same way, on programs the model calls safe that cast a function value (seed 54):

| | safe programs | refused by `check` | refused by B |
|---|---:|---:|---:|
| casting a function value | 867 | 317 (36.6%) | 139 (16.0%) |

Here the real checker refuses more than twice what B does: 182 programs it alone refuses, 4 that B alone does. Of 121 safe programs `check` refused in another sample of 300 (seed 7), 55 were refused because a function that stores into what it is given or captured "cannot be handed on as a value": given a new name with `becomes`, put in a series, or handed back, even when all it stores into is its own argument. B keeps such a function and judges its argument at each cast instead (B24). That is the difference in the two rules, and it is the real checker that is the stricter, so it is a cost and not a hole. The 4 B alone refuses are its exact store into a parameter (B6, B8), which the real checker relaxes as O2 is relaxed above.

These rules refuse programs that are accepted today, so they are a change to the language. The one question that was open in them is settled: a function called inside a rabbit that returns a series it made, kept in a name outside, is refused and not copied out. Copying would keep the program and make the name outside a different series from the one the function returned, which the interpreter would not show.

## 10. Running it again

```text
pwsh -File docs/soundness/probes/run.ps1             the probes, on the installed cufet
pwsh -File docs/soundness/probes/run.ps1 -Cufet <path>     the same, on a build of your choosing
python docs/soundness/model/search.py 400000 7       both checkers over 400,000 programs, seed 7
python docs/soundness/model/search.py mutants 400000 5
python docs/soundness/model/search.py 60000 21 forward   the same, on a runtime where a series grows at home
python docs/soundness/model/search.py boxes forward 400000 7   checker B over programs with objects
python docs/soundness/model/search.py boxes forward mutants 400000 5   and each object rule removed in turn
python docs/soundness/model/witnesses.py             the directed programs, and the probes in the core
python docs/soundness/model/against_cufet.py 200000 11   the model's programs, held to the real check and build
python docs/soundness/model/against_cufet.py 20000 33 boxes   the same, with objects
python docs/soundness/model/search.py boxes spare loops recursion tries forward 60000 7   everything at once
python docs/soundness/model/search.py loops forward mutants 100000 5   each loop rule removed in turn
python docs/soundness/model/against_cufet.py 20000 103 boxes spare loops recursion tries   everything, held to the real tools
python docs/soundness/model/search.py closures forward 400000 7   checker B over programs with function values
python docs/soundness/model/search.py closures forward mutants 20000 5   and each of their rules removed in turn
python docs/soundness/model/against_cufet.py 10000 113 closures   the same, held to the real tools
python docs/soundness/model/search.py passing forward 400000 7   checker B over programs whose functions may fail
python docs/soundness/model/search.py passing forward tight mutants 100000 5   and each of their rules removed in turn
python docs/soundness/model/against_cufet.py 10000 116 passing   the same, held to the real tools
python docs/soundness/model/search.py maps forward 400000 7   checker B over programs with maps
python docs/soundness/model/against_cufet.py 10000 119 maps   the same, held to the real tools
python docs/soundness/model/search.py tasks forward 400000 7   checker B over programs with tasks
python docs/soundness/model/search.py tasks forward tight mutants 100000 5   and each of their rules removed in turn
python docs/soundness/model/against_cufet.py 10000 122 tasks   the same, held to the real tools
python docs/soundness/model/search.py text forward 400000 7   checker B over programs with text
python docs/soundness/model/search.py text forward tight mutants 20000 5   and each of their rules removed in turn
python docs/soundness/model/against_cufet.py 3000 126 text   the same, held to the real tools
python docs/soundness/model/against_cufet.py 5000 128 records   boxes printed as records, held to the real tools
python docs/soundness/model/search.py shapes maps closures forward 400000 7   checker B over nodes, pouches and holders
python docs/soundness/model/search.py shapes maps closures forward tight mutants 100000 5 kid-keeps-exact shape-field-no-bound   and their two rules removed
python docs/soundness/model/against_cufet.py 10000 140 shapes maps closures   the same, held to the real tools
python docs/soundness/model/search.py mapshapes maps text boxes forward 400000 7   checker B over maps of other shapes
python docs/soundness/model/search.py mapshapes maps text boxes forward tight mutants 100000 5 key-no-copy map-row-exact   and their two rules removed
python docs/soundness/model/against_cufet.py 10000 150 mapshapes maps text boxes   the same, held to the real tools
python docs/soundness/model/search.py closures fnshapes forward 400000 7   checker B over function values of other shapes
python docs/soundness/model/search.py closures fnshapes forward tight mutants 100000 5 captured-cast-unjudged captured-deep-unchecked casts-not-storers fv-result-at-zero   and their four rules removed
python docs/soundness/model/against_cufet.py 10000 160 closures fnshapes   the same, held to the real tools
python docs/soundness/model/search.py exceptions tries text forward 400000 7   checker B over exceptions
python docs/soundness/model/search.py exceptions tries text forward tight mutants 100000 5 raise-not-joined raise-only-where-written suppress-not-joined message-at-zero   and their four rules removed
python docs/soundness/model/against_cufet.py 10000 170 tries text exceptions   the same, held to the real tools
cd docs/soundness/lean; lake build                   the proof in Lean (Lean 4.36.0, through elan)
python docs/soundness/lean/export.py 8000 1 tight boxes tries exceptions > cases.txt   programs, with the model's verdicts
docs/soundness/lean/.lake/build/bin/difftest cases.txt   the Lean checker and machine, held to them
python docs/soundness/model/arenas.py 12   the runtime that forwards, every sequence of its steps up to 12
python docs/soundness/model/arenas.py mutants 8   and four runtimes that are not it, each caught
python docs/soundness/model/fuzz_cufet.py 1000 3 6        the whole language, built under ASan in WSL, 6 at once
```

A probe is fixed when `check` refuses it or the compiled program agrees with the interpreted one. Every probe is also in `tests/fixtures/soundness/`, as it is or as a program of the same shape: `*-legal.cufe` for one that runs right, `escape-*.cufe` for one that is refused. The probes here keep the churn that makes a read of freed memory show on Windows; the fixtures are what the suite holds both backends to.
