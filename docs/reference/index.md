# The Cufet Language Reference

One page for each statement, type, operator and book, each with the same parts: Purpose, Syntax, Semantics, Examples and See also. Every example runs, and its output is checked against a real run.

## Basic elements

[Comments](comments.md) · [Permanence](permanence.md) · [Regions](regions.md)

## Types

- **Simple:** [number](number.md) · [text](text.md) · [fact](fact.md) · [bits](bits.md) · [range](range.md)
- **Collections:** [series](series.md) · [map](map.md) · [set](set.md) · [chase](chase.md) · [matrix](matrix.md) · [record](record.md) · [catalogue and atlas](catalogue-and-atlas.md)
- **Objects and functions:** [object](object.md) · [interface](interface.md) · [function](function.md)
- **Absence, choice and failure:** [Voidable values](voidable.md) · [Unions](unions.md) · [Failure](failure.md)
- **Concurrency and C:** [channel](channel.md) · [stash](stash.md) · [axiom](axiom.md) · [address](address.md)

## Operators and expressions

- [Arithmetic](arithmetic.md) · [Comparison](comparison.md) · [Logic and gates](logic-and-gates.md)
- [`when … otherwise`](when-otherwise.md) · [`but void is`](but-void-is.md) · [`but on failure` and `or pass the failure off`](but-on-failure.md)
- [`is a`](is-a.md) · [`converted to`](converted-to.md) · [Text operations](text-operations.md) · [Holes in text](holes-in-text.md) · [Access](access.md) · [Sorting](sorting.md)

## Statements

- **Variables and values:** [`Define`](define.md) · [`becomes`](becomes.md) · [`Increment` and `Decrement`](increment-and-decrement.md) · [`State`](state.md)
- **Choosing:** [`If`](if.md) · [`Judge`](judge.md)
- **Looping:** [`While`](while.md) · [`Repeat … Until`](repeat-until.md) · [`For each`](for-each.md)
- **Collections:** [`Insert`](insert.md) · [`Remove`](remove.md)
- **Functions:** [`Bind`](bind.md) · [Methods](methods.md) · [Getters and setters](getters-and-setters.md) · [Operator overloads](operator-overloads.md) · [`Cast`](cast.md) · [`Return`](return.md)
- **Types:** [Define object](define-object.md) · [Define interface](define-interface.md) · [Define shorthand](define-shorthand.md)
- **Flow:** [`Bury` and `unbury`](bury-and-unbury.md) · [`Try`](try.md)
- **Pulls and tasks:** [Pull](pull.md) · [Pull a rabbit](pull-a-rabbit.md) · [Tasks](tasks.md) · [`Send` and `Close`](send-and-close.md)
- **The outside world:** [Input](input.md) · [Files and directories](files-and-directories.md) · [`Run` and pipes](run-and-pipes.md) · [Signals](signals.md) · [Exit](exit.md)

## Books

[math](math.md) · [collections](collections.md) · [chance](chance.md) · [Foreign source (axiom)](foreign-source.md) · [cufet](cufet.md) · [regex](regex.md) · [blueprints](blueprints.md)
