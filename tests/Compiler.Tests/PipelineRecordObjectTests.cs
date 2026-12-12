using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Cufet.Compiler;
using Cufet.Interpreter;
using Xunit;
using CufetInterpreter = Cufet.Interpreter.Interpreter;
using CufetLexer = Cufet.Lexer.Lexer;
namespace Cufet.Compiler.Tests;

/// <summary>One slice of the pipeline oracle suite — see PipelineTestBase for why it is split.</summary>
public class PipelineRecordObjectTests : PipelineTestBase
{

    /// <summary>
    /// An object used as a series ELEMENT brings its own field types with it.
    /// </summary>
    /// <remarks>
    /// ★ A plain divergence, found sideways — it interprets and would not compile, with no generics
    /// involved at all. `RegisterNestedRecords` recursed into a record's fields but had no case for
    /// an object, so registering `series of holder` never registered the `series of number` inside
    /// holder, and the emitted struct referenced an undeclared `cser_1`.
    ///
    /// ⚠ What hid it: the DISCOVERY pass registers the inner series whenever the body touches it,
    /// which nearly every program does. It takes a field the program never READS — declared in the
    /// struct, reached by nothing else — before the gap is visible. It surfaced while probing
    /// generics, because a filled template happens to have exactly that shape.
    /// </remarks>
    [Fact]
    public void AnObjectWithAnUnreadSeriesField_AsASeriesElement_Compiles()
    {
        const string src = """
            Define object holder with (the series of number items).
            Define many as a series of holder.
            State the number of many.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// An object DECLARED and never made still has its struct written, so a map field's lookup
    /// voidable must be registered before the structs are; registered only where the type was used,
    /// it was met while they were being written, and gcc found `cvd_0` undeclared (2026-12-12).
    /// </summary>
    [Theory]
    [InlineData("Define object pouch with (the map from number to series of number rows).\nState \"x\".")]
    [InlineData("Define object pouch with (the map from text to number rows, the series of map from number to text pages).\nDefine object box with (the series of number items).\nState \"y\".")]
    public void AnObjectWithAMapField_NeverMade_Compiles(string src)
    {
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>A generic METHOD on a module — the shape a book written in Cufet has.</summary>
    /// <remarks>
    /// ★ The compiler resolves a method by looking the member up on its type, and a filling is a
    /// member under its filled name (`unique of number`). Every place that does that lookup had to
    /// agree — the emitter AND the return-type inference, which was still reading the written name
    /// and failed with "'kit' has no method 'unique'" long after the interpreter was happy.
    /// </remarks>
    [Fact]
    public void GenericMethodOnAModule_MatchesInterpreter()
    {
        const string src = """
            Define object kit with () and module:
                Bind series of element to unique, given (the series of element xs):
                    Define out as a series of element.
                    For each x in xs, repeat:
                        Define seen as false.
                        For each y in out, repeat:
                            If y is x:
                                The seen becomes true.
                            Done.
                        Done.
                        If seen is false:
                            Insert x into out.
                        Done.
                    Done.
                    Return out.
                Done.
            Done.

            Pull kit.
                State cast kit's unique on (a series of number with (1, 2, 2, 3, 1)).
                State cast kit's unique on (a series of text with ("a", "b", "a")).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>A FUNCTION that leaves a blank — one body, two fillings, in the generated C.</summary>
    /// <remarks>
    /// ★ The filling is read off the argument, then the function is emitted once per filling under
    /// a name naming it (`first-two of number`) and the template is dropped. Only `Interpret ==
    /// Compile` shows whether the call site reached the right one of the two bodies — the checker
    /// alone would be happy either way.
    /// </remarks>
    [Fact]
    public void GenericFunction_TwoFillings_MatchInterpreter()
    {
        const string src = """
            Bind series of element to first-two, given (the series of element xs):
                Define out as a series of element.
                Insert the first of xs into out.
                Insert item 2 of xs into out.
                Return out.
            Done.

            Bind voidable element to first-or-none, given (the series of element xs):
                If the number of xs is 0:
                    Return void.
                Done.
                Return the first of xs.
            Done.

            Define nums as a series of number with (1, 2, 3).
            Define words as a series of text with ("a", "b", "c").
            State the number of (cast first-two on (nums)).
            State the first of (cast first-two on (words)).
            State (cast first-or-none on (nums)) but void is 0.
            State (cast first-or-none on (words)) but void is "none".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>A generic that calls a generic — from a function body and from a method body.</summary>
    /// <remarks>
    /// ⚠ Refused until 2026-10-02 with "'echo' isn't defined": a filled body is checked again on
    /// the spliced program, where the templates are gone, and a call inside it carried no filling of
    /// its own. Here `echo of text` is made ONLY from inside other fillings, never at the top level.
    /// </remarks>
    [Fact]
    public void AGenericCallingAGeneric_FillsFromInsideTheFilling()
    {
        const string src = """
            Bind element to echo, given (the element x):
                Return x.
            Done.

            Bind element to echo-twice, given (the element x):
                Return cast echo on (cast echo on (x)).
            Done.

            Define object box with (the number size):
                Bind element to pass-along, given (the element x):
                    Return cast echo-twice on (x).
                Done.
            Done.

            State cast echo-twice on (5) + 1.
            Define b as a new box { the size 1 }.
            State cast b's pass-along on ("passed") joined to "!".
            """;
        Assert.Equal("6\npassed!\n", InterpretRaw(src).ReplaceLineEndings("\n"));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>A filling first made inside a function body, asked for again outside it.</summary>
    /// <remarks>
    /// ⚠ "'echo' isn't defined" until 2026-10-02: the filling was entered in the body's scope only,
    /// so the second call found it already built and could not see it.
    /// </remarks>
    [Fact]
    public void AFillingMadeInsideABody_IsStillThereOutsideIt()
    {
        const string src = """
            Bind element to echo, given (the element x):
                Return x.
            Done.

            Bind number to user, given (the number n):
                Return cast echo on (n) + 1.
            Done.

            State cast user on (2).
            State cast echo on (7) + 1.
            """;
        Assert.Equal("3\n8\n", InterpretRaw(src).ReplaceLineEndings("\n"));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>A generic called with named arguments — function and method alike.</summary>
    /// <remarks>
    /// ⚠ Refused until 2026-10-02 as reaching its function "through a value": the template's name
    /// is not in scope before it is filled, though its parameters are declared and named.
    /// </remarks>
    [Fact]
    public void AGeneric_TakesNamedArguments()
    {
        const string src = """
            Bind element to pick, given (the fact first-one, the element yes, the element no):
                If first-one, return yes.
                Return no.
            Done.

            Define object box with (the number size):
                Bind element to echo, given (the element x):
                    Return x.
                Done.
            Done.

            State cast pick on (the no 2, the yes 1, the first-one false) + 10.
            Define b as a new box { the size 1 }.
            State cast b's echo on (the x "named") joined to "!".
            State cast echo on (b, the x 3) + 1.
            """;
        Assert.Equal("12\nnamed!\n4\n", InterpretRaw(src).ReplaceLineEndings("\n"));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── A definition that leaves a blank ──
    //
    // ★★ Filling happens in the FRONT END: `a stack of number` becomes an ordinary definition named
    // `stack of number`, spliced into the program, and the template itself is DROPPED before either
    // backend runs — the same rule that lets no `StashType` survive. So the compiler never learns
    // what a template is, and this test is really asking whether that stayed true.
    //
    // ⚠ It caught two things a checker-only test could not. The filled-in name contains spaces
    // (`stack of number`), which is what makes it impossible for a writer to collide with and
    // equally impossible for C to accept — the struct, method, getter and setter names all had to
    // learn to flatten it. And the template leaking through emitted a struct for `stack` whose
    // field type was an undefined `element`.

    [Fact]
    public void GenericObject_TwoFillings_MatchInterpreter()
    {
        const string src = """
            Define object stack of element with (the series of element items):
                Bind void to push, given (the element value):
                    Insert value into one's items.
                Done.
                Bind number to how-many:
                    Return the number of one's items.
                Done.
            Done.

            Define counts as a new stack of number { the items a series of number }.
            Cast push on (counts, 5).
            Cast push on (counts, 7).

            Define names as a new stack of text { the items a series of text }.
            Cast push on (names, "alice").

            State cast how-many on (counts).
            State cast how-many on (names).
            State the first of names's items.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>A template that names itself through its blank — a linked list.</summary>
    /// <remarks>
    /// ⚠ Refused until 2026-10-03 with "'element' is not a defined type": filling never looked
    /// inside `holder of element`, and the end of the check resolved the template's own fields.
    /// The children sit in a series because a type holding itself INLINE is the compiler's own
    /// refusal, blank or no blank.
    /// </remarks>
    [Fact]
    public void ATemplateMayNameItselfThroughItsBlank()
    {
        const string src = """
            Define object holder of element with (the element held, the series of holder of element children).

            Define leaf as a new holder of number { the held 2, the children a series of holder of number }.
            Define root as a new holder of number { the held 1, the children a series of holder of number }.
            Insert leaf into root's children.
            State (the first of root's children)'s held + root's held.
            Define word as a new holder of text { the held "w", the children a series of holder of text }.
            State word's held.
            """;
        Assert.Equal("3\nw\n", InterpretRaw(src).ReplaceLineEndings("\n"));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>A function whose blank sits inside a filled object — `the stack of element s`.</summary>
    /// <remarks>
    /// ⚠ Refused until 2026-10-03: `element` was counted once, so it was no blank at all; and a
    /// resolved `stack of number` kept nothing of what filled it, so no call could read `element`
    /// off one. Now each filling remembers its parts.
    /// </remarks>
    [Fact]
    public void AGenericFunction_MayTakeAFilledObject()
    {
        const string src = """
            Define object stack of element with (the series of element items).

            Bind element to first-of, given (the stack of element s):
                Return item 1 of s's items.
            Done.

            Define counts as a new stack of number { the items a series of number with (4) }.
            Define words as a new stack of text { the items a series of text with ("w") }.
            State cast first-of on (counts) + 1.
            State cast first-of on (words) joined to "!".
            """;
        Assert.Equal("5\nw!\n", InterpretRaw(src).ReplaceLineEndings("\n"));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// A method or a getter called on what a call hands back — not on anything held.
    /// </summary>
    /// <remarks>
    /// Both take their object by address, and C cannot take the address of a function's result:
    /// `Cast (cast fresh-box)'s push on (3).` checked clean and ran interpreted, and the build
    /// failed in gcc with "lvalue required as unary '&amp;' operand". Found by the Cufet checker,
    /// whose dispatch rewrite adds to a node it has just looked up. The last three lines are the
    /// other half: a HELD object is still the one the method changes.
    /// </remarks>
    [Fact]
    public void AMethodOrGetter_OnWhatACallHandsBack_Compiles()
    {
        const string src = """
            Define object box with (the series of number items, the number count).
            Bind void to push unto box, given (the number n):
                Insert n into one's items.
                The one's count becomes one's count + 1.
            Done.
            Bind number to tally unto box:
                Return the number of one's items.
            Done.
            Get doubled unto box as number:
                Return one's count * 2.
            Done.
            Bind box to fresh-box:
                Return a new box { the items a series with (7), the count 5 }.
            Done.
            Cast (cast fresh-box)'s push on (3).
            State cast (cast fresh-box)'s tally.
            State (cast fresh-box)'s doubled.
            Define kept as cast fresh-box.
            Cast kept's push on (4).
            State kept's count.
            State kept's doubled.
            """;
        Assert.Equal("1\n10\n6\n12\n", InterpretRaw(src).ReplaceLineEndings("\n"));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_PositionalAccess_MatchesInterpreter()
    {
        const string src = "Define point as a record with (3, 4). State the first of point. State the second of point.";
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_FieldsCanonicalPrintOrder_MatchesInterpreter()
    {
        // Fields written in non-sorted order still print sorted (canonical), matching the interpreter.
        const string src = "State a record with (the name \"Zed\", the age 9, the city \"Tulsa\").";
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_NamedFieldSet_MatchesInterpreter()
    {
        const string src = """
            Define alice as a record with (the name "Alice", the age 30).
            the age of alice becomes 31.
            State alice.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_PositionalFieldSet_MatchesInterpreter()
    {
        const string src = "Define point as a record with (3, 4). the first of point becomes 10. State point.";
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_ValueSemantics_DefineCopies_MatchesInterpreter()
    {
        // Define copies (value semantics): mutating the copy leaves the original untouched.
        const string src = """
            Define alice as a record with (the name "Alice", the age 30).
            Define bob as alice.
            the name of bob becomes "Bob".
            the age of bob becomes 99.
            State alice.
            State bob.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_Nested_MatchesInterpreter()
    {
        // A record field that is itself a record — deep-copied inline (value struct).
        const string src = """
            Define alice as a record with (the name "Alice", the age 30).
            Define row as a record with (the person alice, the score 95).
            State row.
            State the name of the person of row.
            State the score of row.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_WithSeriesField_MatchesInterpreter()
    {
        // A record holding a series (reference type) — the struct carries a CufetSeries*.
        const string src = """
            Pull a rabbit.
                Define team as a record with (the label "A", the scores a series of number with (10, 20, 30)).
                State team.
                State the first of the scores of team.
                Insert 40 into the scores of team.
                State team.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_TextFieldEquality_MatchesInterpreter()
    {
        // Text-as-stored-data: text field compared by value (strcmp), not pointer.
        const string src = """
            Define alice as a record with (the name "Alice", the age 30).
            If the name of alice is "Alice", state "match". Otherwise, state "no".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_ReturnedFromFunction_MatchesInterpreter()
    {
        // A function that builds and returns a record (record return type, by value).
        const string src = """
            Bind the record result with (the text name, the number age) to make-person, given (the text n, the number years):
                return a record with (the name n, the age years).
            Done.
            Define p as cast make-person on ("Alice", 30).
            State p.
            State the age of p.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_ReadOnlyParam_MatchesInterpreter()
    {
        // A function reading (not mutating) a record param — by-value matches the oracle.
        const string src = """
            Bind number to get-age, given (the record p with (the text name, the number age)):
                return the age of p.
            Done.
            Define alice as a record with (the name "Alice", the age 42).
            State cast get-age on (alice).
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void AnObjectInItsOwnSeries_PrintsComparesAndCrossesATaskWithItsCycle()
    {
        // ★ A node put into its own kids made a cycle that every walk followed forever: State, a channel and a
        // task's capture overflowed the stack on both backends (2026-12-11). A series met again inside itself
        // prints `(…)`, and a copy keeps the cycle: the node read back out of what was received sees what is
        // inserted into what was received. The answers are stated.
        const string printed = """
            Define object node with (the series of node kids).
            Define root as a new node { the kids a series of node }.
            Insert root into root's kids.
            State root.
            """;
        Assert.Equal("node(kids: (node(kids: (…))))", InterpretRaw(printed).Trim());
        Assert.Equal(InterpretRaw(printed), CompileRaw(printed));
        const string crossed = """
            Define object node with (the series of node kids).
            Define root as a new node { the kids a series of node }.
            Insert root into root's kids.
            Pull a rabbit.
                Define c as a channel of node.
                Have rabbit start a task:
                    Send root through c.
                    Close c.
                Done.
                Define got as (the delivery from c) but void is a new node { the kids a series of node }.
                Insert (a new node { the kids a series of node }) into got's kids.
                Define first as item 1 of got's kids.
                State the number of first's kids.
                State the number of root's kids.
                Have rabbit start a task as t:
                    Define again as item 1 of root's kids.
                    Return the number of again's kids.
                Done.
                State the awaited result of t.
                State the number of root's kids.
                State got.
            Done.
            """;
        Assert.Equal("2\n1\n1\n1\nnode(kids: (node(kids: (…)), node(kids: ())))", InterpretRaw(crossed).Trim().Replace("\r", ""));
        Assert.Equal(InterpretRaw(crossed), CompileRaw(crossed));
        // Compared: two series already being compared, met again inside themselves, are the same.
        const string compared = """
            Define object node with (the series of node kids).
            Define a1 as a new node { the kids a series of node }.
            Insert a1 into a1's kids.
            Define b1 as a new node { the kids a series of node }.
            Insert b1 into b1's kids.
            If a1 is b1, state "same". Otherwise, state "differ".
            If a1 is a1, state "same". Otherwise, state "differ".
            Define c1 as a new node { the kids a series of node }.
            Insert c1 into c1's kids.
            Insert (a new node { the kids a series of node }) into c1's kids.
            If a1 is c1, state "same". Otherwise, state "differ".
            Define d1 as a new node { the kids a series of node }.
            Insert a1 into d1's kids.
            If a1 is d1, state "same". Otherwise, state "differ".
            Define e1 as a new node { the kids a series of node with (a new node { the kids a series of node }) }.
            Define f1 as a new node { the kids a series of node with (a new node { the kids a series of node }) }.
            If e1 is f1, state "same". Otherwise, state "differ".
            Insert (a new node { the kids a series of node }) into f1's kids.
            If e1 is f1, state "same". Otherwise, state "differ".
            """;
        Assert.Equal("same\nsame\ndiffer\nsame\nsame\ndiffer", InterpretRaw(compared).Trim().Replace("\r", ""));
        Assert.Equal(InterpretRaw(compared), CompileRaw(compared));
        // Deeper than the 32 places a compiled walk has of its own, so it grows and gives them back.
        const string deep = """
            Define object node with (the series of node kids).
            Define top as a new node { the kids a series of node }.
            Insert top into top's kids.
            Define n as 0.
            While n is less than 40, repeat:
                top becomes a new node { the kids a series of node with (top) }.
                n becomes n + 1.
            Done.
            Pull a rabbit.
                Define c as a channel of node.
                Have rabbit start a task:
                    Send top through c.
                    Close c.
                Done.
                Define got as (the delivery from c) but void is a new node { the kids a series of node }.
                State got.
            Done.
            State top.
            """;
        Assert.Equal(InterpretRaw(deep), CompileRaw(deep));
    }

    [Fact]
    public void ARecordWrittenOutAsAReturnType_MayBeAFailure()
    {
        // `Bind record with (…) or failure to …` did not parse: the record shape returned before the `or`
        // (2026-12-11). Returned, failed with a default, caught by a Try and passed off; the answer is stated.
        const string src = """
            Define chance as false permanently.
            Bind record with (the series of number items, the text label) or failure to made, given (the number n):
                If n is 0, return a failure "none".
                Return a record with (the items (a series of number with (n)), the label "n{n}").
            Done.
            Define got as cast made on (3) but on failure a record with (the items (a series of number), the label "-").
            State the items of got.
            State the label of got.
            Define other as cast made on (0) but on failure a record with (the items (a series of number), the label "none").
            State the label of other.
            Try to:
                Define third as cast made on (0).
                State the label of third.
            Done.
            In case of failure:
                State "caught {the message of the failure}".
            Done.
            Bind void or failure to passes:
                Define fourth as cast made on (0) or pass the failure off.
                State the label of fourth.
            Done.
            Try to:
                Cast passes on ().
            Done.
            In case of failure:
                State "passed {the message of the failure}".
            Done.
            """;
        Assert.Equal("(3)\nn3\nnone\ncaught none\npassed none", InterpretRaw(src).Trim().Replace("\r", ""));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Series_OfRecords_MatchesInterpreter()
    {
        // Series of records (slice 8): value-type elements copy on insert (binding is binding),
        // remove-by-value uses value equality (same as `is`), and series equality is element-wise.
        const string src = """
            Define people as a series with (a record with (the name "Alice", the age 30), a record with (the name "Bob", the age 25)).
            State people.
            Insert a record with (the name "Carol", the age 40) into people.
            State the number of people.
            For each p in people, repeat:
                State the name of p.
            Done.
            Remove a record with (the name "Bob", the age 25) from people.
            State the number of people.
            Define pa as a series with (a record with (the x 1)).
            Define pb as a series with (a record with (the x 1)).
            If pa is pb, state "eq". Otherwise, state "neq".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Series_OfRecords_InsertCopies_MatchesInterpreter()
    {
        // The element is COPIED into the series (value semantics) — mutating the original record
        // afterward does not change the stored element. Interpreter and compiler both copy now.
        const string src = """
            Define r as a record with (the x 1).
            Define s as a series with (r).
            The x of r becomes 99.
            State s.
            State r.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Record_MutatedParam_NoLeak_MatchesInterpreter()
    {
        // Binding is binding: a record arg is copied, so a function mutating its param
        // does NOT change the caller's record — and compiled matches interpreted exactly
        // (both copy). This was the pre-fix divergence; it's now locked shut.
        const string src = """
            Bind the record result with (the text name, the number age) to make-older, given (the record p with (the text name, the number age)):
                the age of p becomes the age of p + 1.
                return p.
            Done.
            Define alice as a record with (the name "Alice", the age 30).
            Define older as cast make-older on (alice).
            State alice.
            State older.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// The rest of the places a value is stored, each of which copies a record or an object
    /// (2026-11-24). The interpreter shared in every one of these and the compiled program copied,
    /// so the two printed different answers. The answer is stated, so agreeing on a wrong one fails.
    /// </summary>
    [Theory]
    // a loop over records
    [InlineData("Define s as a series of records like (the number n) with (a record with (the n 1)).\nFor each r in s, repeat:\n    The n of r becomes 9.\n    State the n of r.\nDone.\nState the n of item 1 of s.",
        "9\n1")]
    // a loop over objects, changed by a method
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine s as a series of box with (a new box { the n 1 }).\nFor each r in s, repeat:\n    Cast r's poke.\n    State the n of r.\nDone.\nState the n of item 1 of s.",
        "9\n1")]
    // the other way: the item is set, the loop's own is not
    [InlineData("Define s as a series of records like (the number n) with (a record with (the n 1)).\nFor each r in s, repeat:\n    The n of item 1 of s becomes 9.\n    State the n of r.\nDone.\nState the n of item 1 of s.",
        "1\n9")]
    // a loop inside a loop
    [InlineData("Define s as a series of series of records like (the number n) with (a series of records like (the number n) with (a record with (the n 1))).\nFor each row in s, repeat:\n    For each r in row, repeat:\n        The n of r becomes 9.\n    Done.\nDone.\nState the n of item 1 of item 1 of s.",
        "1")]
    // a catalogue, narrowed
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine s as a catalogue with (a new box { the n 1 }).\nFor each r in s, repeat:\n    If r is a box:\n        The n of r becomes 9.\n    Done.\nDone.\nDefine got as item 1 of s.\nIf got is a box, state the n of got.",
        "1")]
    // a map's value
    [InlineData("Define m as a map from text to record like (the number n).\nIn m, the entry for \"k\" becomes a record with (the n 1).\nFor each pair in m, repeat:\n    The n of the value of pair becomes 9.\n    State the n of the value of pair.\nDone.\nDefine got as the entry for \"k\" in m.\nIf got is not void, state the n of got.",
        "9\n1")]
    // a map's key, which the map would lose
    [InlineData("Define m as a map from record like (the number n) to number.\nIn m, the entry for a record with (the n 1) becomes 5.\nFor each pair in m, repeat:\n    The n of the key of pair becomes 9.\nDone.\nState the entry for a record with (the n 1) in m.",
        "5")]
    // a set's element, which the set would lose
    [InlineData("Pull a book on collections.\n    Define s as a set of record like (the number n).\n    Insert a record with (the n 1) into s.\n    For each r in s, repeat:\n        The n of r becomes 9.\n    Done.\n    State s has a record with (the n 1).\nDone.",
        "true")]
    // a series inside a series is still shared
    [InlineData("Define s as a series of series of number with (a series of number with (1)).\nFor each row in s, repeat:\n    Insert 2 into row.\nDone.\nState the number of item 1 of s.",
        "2")]
    // and so is a series an object holds
    [InlineData("Define object hold with (the series of number xs).\nDefine s as a series of hold with (a new hold { the xs a series of number with (1) }).\nFor each r in s, repeat:\n    Insert 2 into the xs of r.\nDone.\nState the number of the xs of item 1 of s.",
        "2")]
    // a record's field
    [InlineData("Define u as a record with (the n 1).\nDefine r as a record with (the q a record with (the n 5)).\nThe q of r becomes u.\nThe n of u becomes 9.\nState the n of the q of r.",
        "1")]
    // a record's position
    [InlineData("Define u as a record with (the n 1).\nDefine r as a record with (a record with (the n 5), 2).\nItem 1 of r becomes u.\nThe n of u becomes 9.\nState the n of item 1 of r.",
        "1")]
    // an object's field, by 'of'
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine object holder with (the box held).\nDefine u as a new box { the n 1 }.\nDefine h as a new holder { the held a new box { the n 5 } }.\nThe held of h becomes u.\nThe n of u becomes 9.\nState the n of the held of h.",
        "1")]
    // a method's argument
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nBind void to push unto box, given (the box other):\n    The n of other becomes 9.\nDone.\nDefine u as a new box { the n 1 }.\nDefine v as a new box { the n 1 }.\nCast v's push on (u).\nState the n of u.",
        "1")]
    // a setter's value
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine object holder with (the box held).\nSet held unto holder given (the box wanted):\n    The n of wanted becomes 9.\n    One's held becomes wanted.\nDone.\nDefine u as a new box { the n 1 }.\nDefine h as a new holder { the held a new box { the n 5 } }.\nThe held of h becomes u.\nState the n of u.\nState the n of the held of h.",
        "1\n9")]
    // an overload's operands
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nBind overloading +, given (the lhs is a box, the rhs is a box):\n    The n of lhs becomes 8.\n    The n of rhs becomes 9.\n    Return a new box { the n 3 }.\nDone.\nDefine u as a new box { the n 1 }.\nDefine v as a new box { the n 2 }.\nDefine w as u + v.\nState the n of u.\nState the n of v.",
        "1\n2")]
    // Judge's it, over a name
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine the (box or number) u as a new box { the n 1 }.\nJudge u, where it is:\n    A box:\n        The n of it becomes 9.\n        State the n of it.\n    Done.\n    A number, state \"no\".\nDone.\nIf u is a box, state the n of u.",
        "9\n1")]
    // Judge's it, by a method
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine the (box or number) u as a new box { the n 1 }.\nJudge u, where it is:\n    A box:\n        Cast it's poke.\n        State the n of it.\n    Done.\n    A number, state \"no\".\nDone.\nIf u is a box, state the n of u.",
        "9\n1")]
    // Judge's it, over a voidable
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine m as a map from text to box.\nIn m, the entry for \"k\" becomes a new box { the n 1 }.\nDefine u as the entry for \"k\" in m.\nJudge u, where it is:\n    A box:\n        The n of it becomes 9.\n    Done.\n    A void, state \"no\".\nDone.\nIf u is not void, state the n of u.",
        "1")]
    // If narrows the same name, which is changed
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine the (box or number) u as a new box { the n 1 }.\nIf u is a box:\n    Cast u's poke.\nDone.\nIf u is a box, state the n of u.",
        "9")]
    // a method on a call's result
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine object holder with (the box held):\n    Bind box to inside:\n        Return one's held.\n    Done.\n    Bind holder to me:\n        Return one.\n    Done.\n    Get inner as box:\n        Return one's held.\n    Done.\nDone.\nDefine h as a new holder { the held a new box { the n 1 } }.\nCast (cast h's inside)'s poke.\nCast poke on (cast h's inside).\nState the n of the held of h.",
        "1")]
    // a method on a field of a call's result
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine object holder with (the box held):\n    Bind box to inside:\n        Return one's held.\n    Done.\n    Bind holder to me:\n        Return one.\n    Done.\n    Get inner as box:\n        Return one's held.\n    Done.\nDone.\nDefine h as a new holder { the held a new box { the n 1 } }.\nCast ((cast h's me)'s held)'s poke.\nState the n of the held of h.",
        "1")]
    // a method on a getter's result
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine object holder with (the box held):\n    Bind box to inside:\n        Return one's held.\n    Done.\n    Bind holder to me:\n        Return one.\n    Done.\n    Get inner as box:\n        Return one's held.\n    Done.\nDone.\nDefine h as a new holder { the held a new box { the n 1 } }.\nCast (h's inner)'s poke.\nState the n of the held of h.",
        "1")]
    // a method on a default
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine m as a map from text to box.\nIn m, the entry for \"k\" becomes a new box { the n 1 }.\nDefine d as a new box { the n 3 }.\nCast ((the entry for \"k\" in m) but void is d)'s poke.\nCast ((the entry for \"z\" in m) but void is d)'s poke.\nState the n of ((the entry for \"k\" in m) but void is d).\nState the n of d.",
        "1\n3")]
    // a method on a when
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine u as a new box { the n 1 }.\nDefine v as a new box { the n 1 }.\nCast (u when true, otherwise v)'s poke.\nState the n of u.",
        "1")]
    // a getter that changes its object, on a call's result
    [InlineData("Define object box with (the number n):\n    Get up as number:\n        One's n becomes 9.\n        Return 5.\n    Done.\nDone.\nDefine object holder with (the box held):\n    Bind box to inside:\n        Return one's held.\n    Done.\nDone.\nDefine h as a new holder { the held a new box { the n 1 } }.\nState (cast h's inside)'s up.\nState the n of the held of h.\nState (h's held)'s up.\nState the n of the held of h.",
        "5\n1\n5\n9")]
    // a field of a call's result, set
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine object holder with (the box held):\n    Bind box to inside:\n        Return one's held.\n    Done.\n    Bind holder to me:\n        Return one.\n    Done.\n    Get inner as box:\n        Return one's held.\n    Done.\nDone.\nDefine h as a new holder { the held a new box { the n 1 } }.\nThe n of (cast h's inside) becomes 9.\nState the n of the held of h.",
        "1")]
    // a method on an item of a call's result, which the series keeps
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nBind series of box to give, given (the series of box s):\n    Return s.\nDone.\nDefine s as a series of box with (a new box { the n 1 }).\nCast (item 1 of cast give on (s))'s poke.\nState the n of item 1 of s.",
        "9")]
    // a field of an item of a call's result
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nBind series of box to give, given (the series of box s):\n    Return s.\nDone.\nDefine s as a series of box with (a new box { the n 1 }).\nThe n of item 1 of (cast give on (s)) becomes 9.\nState the n of item 1 of s.",
        "9")]
    // a method on a field, by 'of' and by 's
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine object holder with (the box held):\n    Bind box to inside:\n        Return one's held.\n    Done.\n    Bind holder to me:\n        Return one.\n    Done.\n    Get inner as box:\n        Return one's held.\n    Done.\nDone.\nDefine h as a new holder { the held a new box { the n 1 } }.\nCast (the held of h)'s poke.\nState the n of the held of h.\nThe n of the held of h becomes 2.\nCast (h's held)'s poke.\nState the n of the held of h.",
        "9\n9")]
    // a method on a series' first, and on a record's field
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine s as a series of box with (a new box { the n 1 }).\nCast (the first of s)'s poke.\nState the n of item 1 of s.\nDefine r as a record with (the held a new box { the n 1 }).\nCast (the held of r)'s poke.\nState the n of the held of r.",
        "9\n9")]
    // a method on a pair's value, kept by the pair
    [InlineData("Define object box with (the number n).\nBind void to poke unto box:\n    One's n becomes 9.\nDone.\nDefine m as a map from text to box.\nIn m, the entry for \"k\" becomes a new box { the n 1 }.\nFor each pair in m, repeat:\n    Cast (the value of pair)'s poke.\n    State the n of the value of pair.\nDone.\nState the n of ((the entry for \"k\" in m) but void is a new box { the n 7 }).",
        "9\n1")]
    // the field of a call is the call's, once
    [InlineData("Bind the record result with (the number n) to make:\n    State \"made\".\n    Return a record with (the n 1).\nDone.\nState the n of cast make.",
        "made\n1")]
    public void EveryPlaceAValueIsStored_CopiesIt_OnBothBackends(string source, string printed)
    {
        Assert.Equal(printed, InterpretRaw(source).Replace("\r\n", "\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>A method belongs to its type wherever its `unto` is written, as an object's own do.</summary>
    /// <remarks>It interpreted in a function or a rabbit and never compiled (2026-11-24): the compiler
    /// made a local function of it, whose `one` was nothing.</remarks>
    [Theory]
    // in a function, used inside it
    [InlineData("Define object box with (the number n).\nBind void to f:\n    Bind number to twice unto box:\n        Return one's n * 2.\n    Done.\n    Define b as a new box { the n 2 }.\n    State cast b's twice.\nDone.\nCast f.",
        "4")]
    // used outside it, and before it
    [InlineData("Define object box with (the number n).\nDefine b as a new box { the n 2 }.\nState cast b's twice.\nBind void to f:\n    Bind number to twice unto box, one's n * 2.\nDone.",
        "4")]
    // changing its object
    [InlineData("Define object box with (the number n).\nBind void to f:\n    Bind void to bump unto box:\n        One's n becomes 9.\n    Done.\nDone.\nDefine b as a new box { the n 2 }.\nCast b's bump.\nState b's n.",
        "9")]
    // taking a value, calling a function and reading a constant
    [InlineData("Define object box with (the number n).\nDefine k as 5 permanently.\nBind number to inc, given (the number q), q + k.\nBind void to f:\n    Bind number to grown unto box, given (the number step), cast inc on (one's n + step).\nDone.\nDefine b as a new box { the n 2 }.\nState cast b's grown on (4).",
        "11")]
    // in a function in a function
    [InlineData("Define object box with (the number n).\nBind void to f:\n    Bind void to g:\n        Bind number to twice unto box, one's n * 2.\n        Define b as a new box { the n 3 }.\n        State cast b's twice.\n    Done.\n    Cast g.\nDone.\nCast f.",
        "6")]
    // between two local functions
    [InlineData("Define object box with (the number n).\nBind number to f:\n    Bind number to g:\n        Return 1.\n    Done.\n    Bind number to twice unto box, one's n * 2.\n    Bind number to h:\n        Return cast g + 1.\n    Done.\n    Define b as a new box { the n 3 }.\n    Return cast h + cast b's twice.\nDone.\nState cast f.",
        "8")]
    // beside a local function of its name
    [InlineData("Define object box with (the number n).\nBind number to f:\n    Bind number to twice, given (the number k), k * 2.\n    Bind number to twice unto box, one's n * 20.\n    Define b as a new box { the n 3 }.\n    Return cast twice on (1) + cast b's twice.\nDone.\nState cast f.",
        "62")]
    // in a lambda
    [InlineData("Define object box with (the number n).\nDefine g as a function given (the number q):\n    Bind number to twice unto box, one's n * 2.\n    Return q.\nDone.\nDefine b as a new box { the n 2 }.\nState cast b's twice.\nState cast g on (1).",
        "4\n1")]
    // a getter and a setter
    [InlineData("Define object box with (the number n).\nBind void to f:\n    Get twice unto box as number, one's n * 2.\n    Set n unto box given (the number k):\n        One's n becomes k + 1.\n    Done.\nDone.\nDefine b as a new box { the n 2 }.\nThe n of b becomes 4.\nState b's twice.",
        "10")]
    // in a rabbit, and after it
    [InlineData("Define object box with (the number n).\nPull a rabbit.\n    Bind number to twice unto box, one's n * 2.\n    Define b as a new box { the n 2 }.\n    State cast b's twice.\nDone.\nDefine c as a new box { the n 3 }.\nState cast c's twice.",
        "4\n6")]
    // in a rabbit in a function
    [InlineData("Define object box with (the number n).\nBind void to f:\n    Pull a rabbit.\n        Bind number to twice unto box, one's n * 2.\n    Done.\nDone.\nDefine b as a new box { the n 2 }.\nState cast b's twice.",
        "4")]
    // in a task
    [InlineData("Define object box with (the number n).\nPull a rabbit.\n    Have rabbit start a task:\n        Bind number to twice unto box, one's n * 2.\n    Done.\nDone.\nDefine b as a new box { the n 2 }.\nState cast b's twice.",
        "4")]
    // one that buries
    [InlineData("Define object box with (the number n).\nBind void to f:\n    Bind number to ticks unto box, given (the rabbit hopper):\n        Have hopper bury one's n.\n        Have hopper bury 7.\n    Done.\nDone.\nPull a rabbit as hopper.\n    Define b as a new box { the n 2 }.\n    For each t in cast b's ticks on (hopper), state t.\nDone.",
        "2\n7")]
    public void AMethodWrittenUntoItsTypeInABody_IsTheTypes_OnBothBackends(string source, string printed)
    {
        Assert.Equal(printed, InterpretRaw(source).Replace("\r\n", "\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>A function bound inside a lambda or a task returns for itself, and not for them.</summary>
    [Theory]
    [InlineData("Define g as a function given (the number q):\n    Bind number to h:\n        Return 5.\n    Done.\n    Return q + cast h.\nDone.\nState cast g on (1).",
        "6")]
    [InlineData("Define g as a function given (the number q):\n    Bind text to h, \"five\".\n    Return q.\nDone.\nState cast g on (1).",
        "1")]
    [InlineData("Pull a rabbit.\n    Have rabbit start a task as sum:\n        Bind number to h, 5.\n        Return cast h + 1.\n    Done.\n    State the awaited result of sum.\nDone.",
        "6")]
    public void AFunctionInsideALambdaOrATask_ReturnsForItself(string source, string printed)
    {
        Assert.Equal(printed, InterpretRaw(source).Replace("\r\n", "\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>A function bound in a rabbit's block is a free function, as one in a book's block is.</summary>
    [Theory]
    // inside
    [InlineData("Pull a rabbit.\n    Bind number to f:\n        Return 5.\n    Done.\n    State cast f.\nDone.",
        "5")]
    // after its block
    [InlineData("Pull a rabbit.\n    Bind number to f:\n        Return 5.\n    Done.\nDone.\nState cast f.",
        "5")]
    // before its block
    [InlineData("State cast f.\nPull a rabbit.\n    Bind number to f:\n        Return 5.\n    Done.\nDone.",
        "5")]
    // from a top-level function, cast inside
    [InlineData("Pull a rabbit.\n    Bind number to f:\n        Return 5.\n    Done.\n    State cast g.\nDone.\nBind number to g:\n    Return cast f.\nDone.",
        "5")]
    // from another rabbit
    [InlineData("Pull a rabbit.\n    Bind number to f:\n        Return 5.\n    Done.\nDone.\nPull a rabbit.\n    State cast f.\nDone.",
        "5")]
    // a maker
    [InlineData("Define object box with (the number n).\nPull a rabbit.\n    Bind making a box to small, given (the number k), a new box { the n k }.\nDone.\nDefine b as cast small on (3).\nState b's n.",
        "3")]
    // recursive, and two calling each other
    [InlineData("Pull a rabbit.\n    Bind number to f, given (the number q):\n        If q is 0, return 0.\n        Return cast g on (q - 1) + 1.\n    Done.\n    Bind number to g, given (the number q):\n        If q is 0, return 0.\n        Return cast f on (q - 1) + 1.\n    Done.\nDone.\nState cast f on (3).",
        "3")]
    // as a value
    [InlineData("Define g as a function given (the number q): Return q. Done.\nPull a rabbit.\n    Bind number to f, given (the number q):\n        Return q + 5.\n    Done.\n    The g becomes f.\nDone.\nState cast g on (1).",
        "6")]
    // taking an interface
    [InlineData("Define interface greeter for the text function hi.\nDefine object host with (the number n) and greeter:\n    Bind text to hi, \"hi\".\nDone.\nPull a rabbit.\n    Bind text to say, given (the greeter g), cast g's hi.\nDone.\nDefine b as a new host { the n 1 }.\nState cast say on (b).",
        "hi")]
    // in a rabbit in a book's block, using the book
    [InlineData("Pull a book on math.\n    Pull a rabbit.\n        Bind number to f:\n            Return math's pi.\n        Done.\n    Done.\nDone.\nState cast f.",
        "3.1415926535897932384626433833")]
    // a method of the book's block, after it
    [InlineData("Define object box with (the number n).\nPull a book on math.\n    Bind number to pied unto box, one's n * math's pi.\n    Get tau unto box as number, math's pi * 2.\nDone.\nDefine b as a new box { the n 1 }.\nState cast b's pied.\nState b's tau.",
        "3.1415926535897932384626433833\n6.2831853071795864769252867666")]
    // a method of a book's block in a function
    [InlineData("Define object box with (the number n).\nBind void to g:\n    Pull a book on math.\n        Bind number to pied unto box, one's n * math's pi.\n    Done.\nDone.\nDefine b as a new box { the n 1 }.\nState cast b's pied.",
        "3.1415926535897932384626433833")]
    // casting a lambda of the block
    [InlineData("Pull a rabbit.\n    Define g as a function given (the number q): Return q + 1. Done.\n    Bind number to f, cast g on (1).\n    Bind number to f2, cast f + 1.\n    State cast f2.\nDone.",
        "3")]
    public void AFunctionOfARabbitsBlock_IsCastAnywhere_OnBothBackends(string source, string printed)
    {
        Assert.Equal(printed, InterpretRaw(source).Replace("\r\n", "\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>A constant written in a block is the program's, and lives as long.</summary>
    [Theory]
    // a series, read after its rabbit
    [InlineData("Pull a rabbit.\n    Define k as a series of number with (1, 2) permanently.\nDone.\nBind number to f:\n    Return the number of k.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "2")]
    // by a function of the rabbit
    [InlineData("Pull a rabbit.\n    Define k as a series of number with (1, 2) permanently.\n    Bind number to f:\n        Return the number of k.\n    Done.\n    State cast f.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "2\n2")]
    // a number
    [InlineData("Pull a rabbit.\n    Define k as 5 permanently.\n    Bind number to f, k.\nDone.\nState cast f.",
        "5")]
    // in a book's block
    [InlineData("Pull a book on math.\n    Define k as a series of number with (1, 2) permanently.\n    Bind number to f:\n        Return the number of k.\n    Done.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "2")]
    // text made there
    [InlineData("Pull a rabbit.\n    Define w as \"a\" joined to \"b\".\n    Define k as w joined to \"c\" permanently.\n    Bind text to f, k.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "abc")]
    // text of the rabbit
    [InlineData("Pull a rabbit.\n    Define w as \"a\" joined to \"b\".\n    Define k as w permanently.\n    Bind text to f, k.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "ab")]
    // a series of the rabbit's text
    [InlineData("Pull a rabbit.\n    Define w as \"a\" joined to \"b\".\n    Define k as a series of text with (w, \"c\") permanently.\n    Bind text to f, item 1 of k.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "ab")]
    // a number read off the rabbit's series
    [InlineData("Pull a rabbit.\n    Define xs as a series of number with (1, 2).\n    Define k as the number of xs permanently.\n    Bind number to f, k.\nDone.\nState cast f.",
        "2")]
    // what a call made
    [InlineData("Bind series of number to mk, a series of number with (1, 2).\nPull a rabbit.\n    Define k as cast mk permanently.\n    Bind number to f:\n        Return the number of k.\n    Done.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "2")]
    // an object
    [InlineData("Define object crate with (the series of number xs).\nPull a rabbit.\n    Define k as a new crate { the xs a series of number with (1, 2) } permanently.\n    Bind number to f:\n        Return the number of k's xs.\n    Done.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "2")]
    // a closure
    [InlineData("Bind number function given () to mk, given (the text w):\n    Return a function: Return the length of w. Done.\nDone.\nPull a rabbit.\n    Define k as cast mk on (\"abc\" joined to \"d\") permanently.\n    Bind number to f, cast k.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "4")]
    // given its items there, among them the rabbit's, and read after (it was inserted into, there and
    // after, until a permanent series became one that cannot change — 2026-12-01)
    [InlineData("Pull a rabbit.\n    Define w as 4.\n    Define k as a series of number with (1, 2, w, 7) permanently.\nDone.\nBind number to f:\n    Return the number of k.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "4")]
    // the rabbit's text inserted
    [InlineData("Pull a rabbit.\n    Define w as \"x\" joined to \"y\".\n    Define names as a series of text with (\"a\", w) permanently.\nDone.\nBind text to f, item 2 of names.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "xy")]
    // read by the program after
    [InlineData("Pull a rabbit.\n    Define x as 2.\n    Define k as x + 1 permanently.\nDone.\nState k.",
        "3")]
    // another name for one
    [InlineData("Pull a rabbit.\n    Define k as a series of number with (1, 2) permanently.\n    Pull a rabbit.\n        Define j as k permanently.\n        Bind number to f:\n            Return the number of j.\n        Done.\n    Done.\nDone.\nDefine junk as a series of text.\nDefine z as 0.\nWhile z is less than 200, repeat:\n    Insert \"junk{z}\" into junk.\n    Increment z by 1.\nDone.\nState cast f.",
        "2")]
    // another name for the rabbit's series, read in the block
    [InlineData("Pull a rabbit.\n    Define xs as a series of number with (1, 2).\n    Define k as xs permanently.\n    Insert 5 into xs.\n    State the number of k.\nDone.",
        "2")]   // a copy of its own: what xs is given later is not the constant's (it was 3 until 2026-12-01)
    // one hiding the program's
    [InlineData("Define k as 1 permanently.\nBind number to f, k.\nPull a rabbit.\n    Define a shadow k as 2 permanently.\n    State k.\n    State cast f.\nDone.",
        "2\n1")]
    // in a task
    [InlineData("Pull a rabbit.\n    Define k as \"a\" joined to \"b\" permanently.\n    Have rabbit start a task:\n        State k.\n    Done.\nDone.",
        "ab")]
    // cast before it is given, and caught
    [InlineData("Try to:\n    State cast f.\nDone.\nIn case of exception:\n    State \"stopped\".\n    Suppress the exception.\nDone.\nDefine k as 5 permanently.\nBind number to f, k.\nState cast f.",
        "stopped\n5")]
    // a parameter of its name
    [InlineData("State cast f on (2).\nDefine k as 5 permanently.\nBind number to f, given (the number k), k.",
        "2")]
    public void AConstantOfABlock_IsTheProgramsOnBothBackends(string source, string printed)
    {
        Assert.Equal(printed, InterpretRaw(source).Replace("\r\n", "\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>What a method sees of the block it is written in is what the program has.</summary>
    [Theory]
    // the function around it
    [InlineData("Define object box with (the number n).\nBind number to f, given (the number q):\n    Bind number to plus unto box, cast f on (0).\n    Return q.\nDone.\nDefine b as a new box { the n 1 }.\nState cast b's plus.",
        "0")]
    // a function of the rabbit's block
    [InlineData("Define object box with (the number n).\nPull a rabbit.\n    Bind number to g:\n        Return 1.\n    Done.\n    Bind number to plus unto box, one's n + cast g.\n    Define b as a new box { the n 1 }.\n    State cast b's plus.\nDone.\nDefine c as a new box { the n 2 }.\nState cast c's plus.",
        "2\n3")]
    // a function of a book's block
    [InlineData("Define object box with (the number n).\nPull a book on math.\n    Bind number to g:\n        Return 1.\n    Done.\n    Bind number to plus unto box, one's n + cast g.\nDone.\nDefine b as a new box { the n 2 }.\nState cast b's plus.",
        "3")]
    // its type's own method, named as a local function is
    [InlineData("Define object box with (the number n).\nBind number to g unto box, one's n.\nBind void to f:\n    Bind number to g:\n        Return 1.\n    Done.\n    Bind number to more-of unto box, cast g on (one).\n    Define b as a new box { the n 2 }.\n    State cast b's more-of.\nDone.\nCast f.",
        "2")]
    public void AMethodWrittenInABlock_SeesTheProgramsFunctions(string source, string printed)
    {
        Assert.Equal(printed, InterpretRaw(source).Replace("\r\n", "\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>A constant read before its line has run stops both backends, in the same words.</summary>
    [Theory]
    // a number
    [InlineData("State cast f.\nDefine k as 5 permanently.\nBind number to f, k.", "k", 3, 2)]
    // a series
    [InlineData("State cast f.\nDefine k as a series of number with (1, 2) permanently.\nBind number to f:\n    Return the number of k.\nDone.", "k", 4, 2)]
    // a text
    [InlineData("State cast f.\nDefine k as \"a\" permanently.\nBind text to f, k.", "k", 3, 2)]
    // read by the program
    [InlineData("State k.\nDefine k as 5 permanently.", "k", 1, 2)]
    // in a rabbit
    [InlineData("State cast f.\nPull a rabbit.\n    Define k as a series of number with (1, 2) permanently.\nDone.\nBind number to f:\n    Return the number of k.\nDone.", "k", 6, 3)]
    // a closure made too soon
    [InlineData("Cast f.\nDefine k as 5 permanently.\nBind void to f:\n    Define h as a function given (the number q):\n        Return q + k.\n    Done.\n    State cast h on (1).\nDone.", "k", 4, 2)]
    // a function bound in a function
    [InlineData("Cast f.\nDefine k as 5 permanently.\nBind void to f:\n    Bind number to h:\n        Return k.\n    Done.\n    State cast h.\nDone.", "k", 4, 2)]
    // a method
    [InlineData("Define object box with (the number n):\n    Bind number to plus, one's n + k.\nDone.\nDefine b as a new box { the n 1 }.\nState cast b's plus.\nDefine k as 5 permanently.", "k", 2, 6)]
    // a task
    [InlineData("Cast f.\nDefine k as 5 permanently.\nBind void to f:\n    Pull a rabbit.\n        Have rabbit start a task:\n            State k.\n        Done.\n    Done.\nDone.", "k", 5, 2)]
    // a voidable one
    [InlineData("State cast f.\nDefine the voidable number k as 5 permanently.\nBind number to f:\n    If k is void, return 0.\n    Return k.\nDone.", "k", 4, 2)]
    // a lambda the program names
    [InlineData("State cast f.\nDefine g as a function given (the number q): Return q. Done.\nBind number to f, cast g on (1).", "g", 3, 2)]
    public void AConstantReadBeforeItsLine_StopsBothBackends(string source, string name, int line, int givenOn)
    {
        string says = $"'{name}' has no value yet on line {line}. Line {givenOn} gives it one, and that line hasn't run.";
        Assert.Equal(says, Assert.Throws<RuntimeException>(() => InterpretRaw(source)).Message);
        Assert.Contains(says, CompileExpectingStop(source));
    }

    /// <summary>A chase or a set stored into, grown or handed on across a rabbit, as a series is.</summary>
    [Theory]
    // text chase each
    [InlineData("Pull books on collections, and math.\n    Define g as \"q\".\n    Pull a rabbit.\n        Define c as a chase.\n        Insert \"xy\" joined to \"z\" into c.\n        For each ch in c, the g becomes ch.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g.\nDone.\n",
        "z")]
    // text set each
    [InlineData("Pull books on collections, and math.\n    Define g as \"q\".\n    Pull a rabbit.\n        Define s as a set of text.\n        Insert \"xy\" joined to \"z\" into s.\n        For each ch in s, the g becomes ch.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g.\nDone.\n",
        "xyz")]
    // text each inserted
    [InlineData("Pull books on collections, and math.\n    Define g as a series of text with (\"q\").\n    Pull a rabbit.\n        Define s as a set of text.\n        Insert \"xy\" joined to \"z\" into s.\n        For each ch in s, insert ch into g.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g.\nDone.\n",
        "(q, xyz)")]
    // text chase each inserted
    [InlineData("Pull books on collections, and math.\n    Define g as a series of text with (\"q\").\n    Pull a rabbit.\n        Define s as a chase.\n        Insert \"xyz\" into s.\n        For each ch in s, insert ch into g.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g.\nDone.\n",
        "(q, x, y, z)")]
    // set insert text
    [InlineData("Pull books on collections, and math.\n    Define g as a set of text.\n    Pull a rabbit.\n        Define w as \"xy\" joined to \"z\".\n        Insert w into g.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g has \"xyz\".\nDone.\n",
        "true")]
    // set insert in fn
    [InlineData("Pull books on collections, and math.\n    Bind void to put, given (the set of text s):\n        Pull a rabbit.\n            Define w as \"xy\" joined to \"z\".\n            Insert w into s.\n        Done.\n    Done.\n    Define g as a set of text.\n    Pull a rabbit.\n        Cast put on (g).\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g has \"xyz\".\nDone.\n",
        "true")]
    // set insert in fn, no rabbit
    [InlineData("Pull books on collections, and math.\n    Bind void to put, given (the set of text s):\n        Insert \"xy\" joined to \"z\" into s.\n    Done.\n    Define g as a set of text.\n    Pull a rabbit.\n        Cast put on (g).\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g has \"xyz\".\nDone.\n",
        "true")]
    // set each stored in set
    [InlineData("Pull books on collections, and math.\n    Define g as a set of text.\n    Pull a rabbit.\n        Define s as a set of text.\n        Insert \"xy\" joined to \"z\" into s.\n        For each ch in s, insert ch into g.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g has \"xyz\".\nDone.\n",
        "true")]
    // set in record: the set is from outside the rabbit, so the record is too, and shares it (one made in the rabbit is refused, 2026-12-11)
    [InlineData("Pull books on collections, and math.\n    Define g as a record with (the s a set of number with (1)).\n    Define s as a set of number with (4).\n    Pull a rabbit.\n        Insert 5 into s.\n        The g becomes a record with (the s s).\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    Define got as the s of g.\n    State got has 5.\nDone.\n",
        "true")]
    // set grow in fn
    [InlineData("Pull books on collections, and math.\n    Bind void to put, given (the set of number s, the number n):\n        Insert n into s.\n    Done.\n    Define g as a set of number with (1).\n    Pull a rabbit.\n        For each n in range 1 to 40, cast put on (g, n).\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g has 40.\n    State the number of g.\nDone.\n",
        "true\n40")]
    // chase grow
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        For each n in range 1 to 40, insert \"ab\" into g.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g converted to text.\nDone.\n",
        "abababababababababababababababababababababababababababababababababababababababab")]
    // chase grow in fn
    [InlineData("Pull books on collections, and math.\n    Bind void to put, given (the chase c):\n        Insert \"ab\" into c.\n    Done.\n    Define g as a chase.\n    Pull a rabbit.\n        For each n in range 1 to 40, cast put on (g).\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g converted to text.\nDone.\n",
        "abababababababababababababababababababababababababababababababababababababababab")]
    // chase grow in fn rabbit
    [InlineData("Pull books on collections, and math.\n    Bind void to put, given (the chase c):\n        Pull a rabbit.\n            For each n in range 1 to 40, insert \"ab\" into c.\n        Done.\n    Done.\n    Define g as a chase.\n    Pull a rabbit.\n        Cast put on (g).\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g converted to text.\nDone.\n",
        "abababababababababababababababababababababababababababababababababababababababab")]
    // chase insert start
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        For each n in range 1 to 40, insert \"ab\" into the start of g.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g converted to text.\nDone.\n",
        "abababababababababababababababababababababababababababababababababababababababab")]
    // chase insert point
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        For each n in range 1 to 40, insert 65 into g.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g converted to text.\nDone.\n",
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    // chase second name
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Define h as g.\n    Pull a rabbit.\n        For each n in range 1 to 40, insert \"ab\" into h.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g converted to text.\nDone.\n",
        "abababababababababababababababababababababababababababababababababababababababab")]
    // chase field grow
    [InlineData("Pull books on collections, and math.\n    Define object box with (the chase c).\n    Define g as a new box { the c a chase }.\n    Pull a rabbit.\n        Define h as g's c.\n        For each n in range 1 to 40, insert \"ab\" into h.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    Define got as g's c.\n    State got converted to text.\nDone.\n",
        "abababababababababababababababababababababababababababababababababababababababab")]
    // chase method grow
    [InlineData("Pull books on collections, and math.\n    Define object box with (the chase c):\n        Bind void to add:\n            Insert \"ab\" into one's c.\n        Done.\n    Done.\n    Define g as a new box { the c a chase }.\n    Pull a rabbit.\n        For each n in range 1 to 40, cast g's add.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    Define got as g's c.\n    State got converted to text.\nDone.\n",
        "abababababababababababababababababababababababababababababababababababababababab")]
    // chase sorted
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        Define c as a chase.\n        Insert \"cab\" into c.\n        The g becomes c sorted.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g converted to text.\nDone.\n",
        "abc")]
    // chase in record: from outside the rabbit, so the record shares it (one made in the rabbit is refused, 2026-12-11)
    [InlineData("Pull books on collections, and math.\n    Define g as a record with (the c a chase).\n    Define c as a chase.\n    Pull a rabbit.\n        Insert \"abc\" into c.\n        The g becomes a record with (the c c).\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    Define got as the c of g.\n    State got converted to text.\nDone.\n",
        "abc")]
    // chase returned from rabbit fn
    [InlineData("Pull books on collections, and math.\n    Bind chase to mk:\n        Pull a rabbit.\n            Define c as a chase.\n            Insert \"abc\" into c.\n            Return c.\n        Done.\n    Done.\n    Define g as a chase.\n    Pull a rabbit.\n        State \"x\".\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    Define k as cast mk.\n    For each n in range 1 to 40, insert \"ab\" into k.\n    State k converted to text.\nDone.\n",
        "x\nabcabababababababababababababababababababababababababababababababababababababababab")]
    // set returned from rabbit fn
    [InlineData("Pull books on collections, and math.\n    Bind set of text to mk:\n        Pull a rabbit.\n            Define c as a set of text.\n            Insert \"ab\" joined to \"c\" into c.\n            Return c.\n        Done.\n    Done.\n    Define g as a chase.\n    Pull a rabbit.\n        State \"x\".\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    Define k as cast mk.\n    For each n in range 1 to 40, insert \"w{n}\" into k.\n    State k has \"abc\".\n    State k has \"w40\".\nDone.\n",
        "x\ntrue\ntrue")]
    // closure captures chase
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        Define add as a function: Insert \"abcdefghijklmnopqrstuvwxyz\" into g. Return 1. Done.\n        State cast add.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g converted to text.\nDone.\n",
        "1\nabcdefghijklmnopqrstuvwxyz")]
    // chase const
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        Define k as a chase permanently.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    Define mine as k.\n    Insert \"abc\" into mine.\n    For each n in range 1 to 40, insert \"ab\" into mine.\n    State mine converted to text.\nDone.\n",
        "abcabababababababababababababababababababababababababababababababababababababababab")]
    // set const of rabbit text
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        Define w as \"xy\" joined to \"z\".\n        Define k as a set of text with (w) permanently.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State k has \"xyz\".\nDone.\n",
        "true")]
    // set state
    [InlineData("Pull books on collections, and math.\n    Define g as a series of set of number with (a set of number with (4, 5)).\n    Pull a rabbit.\n        State \"x\".\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g.\nDone.\n",
        "x\n((4, 5))")]
    // set in voidable state
    [InlineData("Pull books on collections, and math.\n    Define the voidable set of number g as a set of number with (4, 5).\n    Pull a rabbit.\n        State \"x\".\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State g.\nDone.\n",
        "x\n(4, 5)")]
    // set of text beside series of text
    [InlineData("Pull books on collections, and math.\n    Define g as 1.\n    Pull a rabbit.\n        Define c as a channel of set of text.\n        Define d as a channel of series of text.\n        Send (a set of text with (\"a\", \"a\")) through c.\n        Send (a series of text with (\"b\", \"b\")) through d.\n        State the delivery from c.\n        State the delivery from d.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State \"x\".\nDone.\n",
        "(a)\n(b, b)\nx")]
    // chase through a channel
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        Define c as a channel of chase.\n        Define w as a chase.\n        Insert \"abc\" into w.\n        Send w through c.\n        Insert \"d\" into w.\n        Define got as the delivery from c.\n        If got is not void:\n            Insert \"z\" into got.\n            State got converted to text.\n        Done.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State \"x\".\nDone.\n",
        "abcz\nx")]
    // empty chase through a channel
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        Define c as a channel of chase.\n        Define w as a chase.\n        Send w through c.\n        Define got as the delivery from c.\n        If got is not void:\n            Insert \"abc\" into got.\n            State got converted to text.\n        Done.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State \"x\".\nDone.\n",
        "abc\nx")]
    // task captures chase
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        Define w as a chase.\n        Insert \"abc\" into w.\n        Have rabbit start a task:\n            State w converted to text.\n        Done.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State \"x\".\nDone.\n",
        "abc\nx")]
    // task captures set
    [InlineData("Pull books on collections, and math.\n    Define g as a chase.\n    Pull a rabbit.\n        Define w as a set of text with (\"a\").\n        Have rabbit start a task:\n            State w has \"a\".\n        Done.\n    Done.\n    Define junk as a series of text.\n    Define z as 0.\n    While z is less than 200, repeat:\n        Insert \"junk{z}\" joined to \"x\" into junk.\n        Insert \"{z}\" joined to \"y\" into junk.\n        Increment z by 1.\n    Done.\n    State \"x\".\nDone.\n",
        "true\nx")]
    // a set asked what it is
    [InlineData("Pull a book on collections.\n    Define s as a set of number with (4).\n    State s is a set of number.\n    State s is a set of text.\n    Define e as a set of text.\n    State e is a set of number.\n    Define c as a chase.\n    State c is a chase.\n    Define the (set of number or text) u as \"q\".\n    The u becomes s.\n    If u is a set of number, state u has 4.\nDone.",
        "true\nfalse\nfalse\ntrue\ntrue")]
    public void AChaseOrASetAcrossARabbit_IsSafeOnBothBackends(string source, string printed)
    {
        Assert.Equal(printed, InterpretRaw(source).Replace("\r\n", "\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>Programs the interpreter ran and the compiler refused, or ran otherwise (2026-11-25, docs/soundness/model/fuzz_cufet.py).</summary>
    [Theory]
    // pair in top lambda
    [InlineData("Define m as a map from text to text.\nIn m, the entry for \"k\" becomes \"v\".\nDefine f as a function:\n    For each row in m, repeat:\n        Define q as the value of row.\n        State q.\n    Done.\n    Return 1.\nDone.\nState cast f.\n",
        "v\n1")]
    // pair key in top lambda
    [InlineData("Define m as a map from text to text.\nIn m, the entry for \"k\" becomes \"v\".\nDefine f as a function:\n    For each row in m, repeat:\n        Define q as the key of row.\n        State q.\n    Done.\n    Return 1.\nDone.\nState cast f.\n",
        "k\n1")]
    // pair returned in lambda
    [InlineData("Define m as a map from text to text.\nIn m, the entry for \"k\" becomes \"v\".\nDefine f as a function:\n    For each row in m, repeat:\n        Return the value of row.\n    Done.\n    Return \"x\".\nDone.\nState cast f.\n",
        "v")]
    // pair in lambda in fn
    [InlineData("Bind void to g:\n    Define m as a map from text to text.\n    In m, the entry for \"k\" becomes \"v\".\n    Define f as a function:\n        For each row in m, repeat:\n            Return the value of row.\n        Done.\n        Return \"x\".\n    Done.\n    State cast f.\nDone.\nCast g.\n",
        "v")]
    // pair in task
    [InlineData("Define m as a map from text to text.\nIn m, the entry for \"k\" becomes \"v\".\nPull a rabbit.\n    Have rabbit start a task as t:\n        For each row in m, repeat:\n            Return the value of row.\n        Done.\n        Return \"x\".\n    Done.\n    State the awaited result of t.\nDone.\n",
        "v")]
    // chase each returned in lambda
    [InlineData("Pull a book on collections.\n    Define c as a chase.\n    Insert \"ab\" into c.\n    Define f as a function:\n        For each row in c, repeat:\n            Return row.\n        Done.\n        Return \"x\".\n    Done.\n    State cast f.\nDone.\n",
        "a")]
    // set each returned in lambda
    [InlineData("Pull a book on collections.\n    Define c as a set of text with (\"ab\").\n    Define f as a function:\n        For each row in c, repeat:\n            Return row.\n        Done.\n        Return \"x\".\n    Done.\n    State cast f.\nDone.\n",
        "ab")]
    // series each returned in lambda
    [InlineData("Define c as a series of text with (\"ab\").\nDefine f as a function:\n    For each row in c, repeat:\n        Return row.\n    Done.\n    Return \"x\".\nDone.\nState cast f.\n",
        "ab")]
    // judge it returned in lambda
    [InlineData("Define the (series of number or text) c as \"ab\".\nDefine f as a function:\n    Judge c, where it is:\n        A text, return it.\n        A series of number, return \"n\".\n    Done.\nDone.\nState cast f.\n",
        "ab")]
    // defined in try returned in lambda
    [InlineData("Define f as a function:\n    Try to:\n        Define w as \"abc\".\n        Return w.\n    Done.\n    In case of exception:\n        Return \"x\".\n    Done.\nDone.\nState cast f.\n",
        "abc")]
    // defined in rabbit returned in lambda
    [InlineData("Define f as a function:\n    Pull a rabbit.\n        Define w as \"ab\" joined to \"c\".\n        Return w.\n    Done.\nDone.\nState cast f.\n",
        "abc")]
    // defined in book returned in lambda
    [InlineData("Define f as a function:\n    Pull a book on math.\n        Define w as math's pi.\n        Return w.\n    Done.\nDone.\nState cast f.\n",
        "3.1415926535897932384626433833")]
    // book fn local task
    [InlineData("Pull a book on collections.\n    Bind void to f0:\n        Pull a rabbit.\n            Have rabbit start a task as t6:\n                Return \"x\".\n            Done.\n            Define v as the awaited result of t6.\n            State v.\n        Done.\n    Done.\n    Cast f0.\nDone.\n",
        "x")]
    // one in a task
    [InlineData("Define object box with (the text w).\nBind void to say unto box:\n    Pull a rabbit.\n        Have rabbit start a task:\n            State one's w.\n        Done.\n    Done.\nDone.\nDefine b as a new box { the w \"hi\" }.\nCast b's say.\n",
        "hi")]
    // one in a task, named
    [InlineData("Define object box with (the text w).\nBind text to say unto box:\n    Pull a rabbit.\n        Have rabbit start a task as t:\n            Return one's w.\n        Done.\n        Return the awaited result of t.\n    Done.\nDone.\nDefine b as a new box { the w \"hi\" }.\nState cast b's say.\n",
        "hi")]
    // one in a lambda in a task
    [InlineData("Define object box with (the text w).\nBind void to say unto box:\n    Pull a rabbit.\n        Have rabbit start a task:\n            Define f as a function: Return one's w. Done.\n            State cast f.\n        Done.\n    Done.\nDone.\nDefine b as a new box { the w \"hi\" }.\nCast b's say.\n",
        "hi")]
    // book fn: pull in it
    [InlineData("Pull a book on collections.\n    Bind void to f0:\n        Pull a book on math.\n            State math's pi.\n        Done.\n    Done.\n    Cast f0.\nDone.\n",
        "3.1415926535897932384626433833")]
    // book fn: named rabbit
    [InlineData("Pull a book on collections.\n    Bind void to f0:\n        Pull a rabbit as hopper.\n            State hopper.\n        Done.\n    Done.\n    Cast f0.\nDone.\n",
        "rabbit()")]
    // book fn: exception
    [InlineData("Pull a book on collections.\n    Bind void to f0:\n        Define e as a series of number.\n        Try to:\n            State item 1 of e.\n        Done.\n        In case of exception (the trouble):\n            State the message of the trouble.\n            Suppress the exception.\n        Done.\n    Done.\n    Cast f0.\nDone.\n",
        "There's no item 1 — 'e' is empty. This happened on line 5.")]
    // lambda returns bare
    [InlineData("Define f as a function given (the number n):\n    If n is 1, return.\n    State n.\nDone.\nCast f on (3).\nCast f on (1).\n",
        "3")]
    // a return that raises inside its Try
    [InlineData("Bind number to f, given (the series of number e):\n    Try to:\n        Return item 1 of e.\n    Done.\n    In case of exception:\n        Suppress the exception.\n    Done.\n    Return 7.\nDone.\nState cast f on (a series of number).\nState cast f on (a series of number with (3)).",
        "7\n3")]
    // and inside a handler
    [InlineData("Bind number to f, given (the series of number e):\n    Try to:\n        Try to:\n            Return item 1 of e.\n        Done.\n        In case of exception:\n            Return item 2 of e.\n        Done.\n    Done.\n    In case of exception:\n        Suppress the exception.\n    Done.\n    Return 7.\nDone.\nState cast f on (a series of number).",
        "7")]
    // a return worked out before what it leaves is unmade
    [InlineData("Define object box with (the text w).\nBind unmaking a box to drop:\n    State \"gone\".\nDone.\nBind text to said, given (the box b):\n    State \"saying\".\n    Return b's w.\nDone.\nBind text to f:\n    If true:\n        Define b as a new box { the w \"hi\" }.\n        Return cast said on (b).\n    Done.\n    Return \"x\".\nDone.\nState cast f.",
        "saying\ngone\nhi")]
    // a task that asks a captured name which to pass
    [InlineData("Define chance as true.\nBind number to f, given (the number n), n + 1.\nPull a rabbit.\n    Have rabbit start a task:\n        State cast f on (2 when chance, otherwise 3).\n    Done.\nDone.\nState chance.",
        "3\ntrue")]
    public void AProgramTheRandomSearchFound_AgreesOnBothBackends(string source, string printed)
    {
        Assert.Equal(printed, InterpretRaw(source).Replace("\r\n", "\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    [Fact]
    public void Series_MutatedParam_Shares_MatchesInterpreter()
    {
        // The region-model flip side: a series arg is shared, so mutating it inside a
        // function IS visible to the caller — compiled and interpreted agree on that too.
        const string src = """
            Bind void to grow, given (the series of number s):
                Insert 99 into s.
            Done.
            Pull a rabbit.
                Define xs as a series of number with (1, 2, 3).
                Cast grow on (xs).
                State xs.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── Slice 5B: objects (nominal value structs + methods, direct dispatch) ──

    [Fact]
    public void Object_ConstructAccessAndPrint_MatchesInterpreter()
    {
        const string src = """
            Define object person with (the text name, the number age).
            Define alice as a new person { the name "Alice", the age 30 }.
            State alice.
            State alice's name.
            State the age of alice.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_VoidMutatingMethod_MatchesInterpreter()
    {
        // `one's age becomes ...` mutates the receiver in place (receiver passed by pointer).
        const string src = """
            Define object person with (the text name, the number age):
                Bind void to birthday:
                    one's age becomes one's age + 1.
                Done.
            Done.
            Define alice as a new person { the name "Alice", the age 30 }.
            Cast birthday on alice.
            State the age of alice.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_ValueReturningMethod_MatchesInterpreter()
    {
        const string src = """
            Define object person with (the text name, the number age):
                Bind number to doubled-age:
                    return one's age * 2.
                Done.
            Done.
            Define alice as a new person { the name "Alice", the age 21 }.
            State cast alice's doubled-age.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_MethodWithArgs_MatchesInterpreter()
    {
        // Method dispatch with extra args: receiver first, params follow.
        const string src = """
            Define object person with (the text name, the number age):
                Bind number to age-in, given (the number years):
                    return one's age + years.
                Done.
            Done.
            Define alice as a new person { the name "Alice", the age 30 }.
            State cast age-in on (alice, 5).
            State cast alice's age-in on (10).
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_ValueSemantics_DefineCopies_MatchesInterpreter()
    {
        // Objects are value structs: a copy is fully independent (methods on one don't
        // touch the other), matching the interpreter's deep-copy on Define.
        const string src = """
            Define object person with (the text name, the number age):
                Bind void to birthday:
                    one's age becomes one's age + 1.
                Done.
            Done.
            Define alice as a new person { the name "Alice", the age 30 }.
            Define bob as alice.
            the name of bob becomes "Bob".
            Cast birthday on bob.
            State alice.
            State bob.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_MutatedParam_NoLeak_MatchesInterpreter()
    {
        // Binding is binding: an object arg is copied, so a function mutating its param
        // (via a method) does NOT change the caller's object. Compiled == interpreted.
        const string src = """
            Define object person with (the text name, the number age):
                Bind void to birthday:
                    one's age becomes one's age + 1.
                Done.
            Done.
            Bind void to age-it, given (the person p):
                Cast birthday on p.
            Done.
            Define alice as a new person { the name "Alice", the age 30 }.
            Cast age-it on (alice).
            State the age of alice.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_AsFunctionReturn_MatchesInterpreter()
    {
        const string src = """
            Define object person with (the text name, the number age).
            Bind the person to make-alice:
                return a new person { the name "Alice", the age 30 }.
            Done.
            Define alice as cast make-alice.
            State alice.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_AsRecordField_MatchesInterpreter()
    {
        // A record whose field is an object (value struct nested in a value struct).
        const string src = """
            Define object person with (the text name, the number age).
            Define alice as a new person { the name "Alice", the age 30 }.
            Define row as a record with (the who alice, the score 95).
            State row.
            State the age of the who of row.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_Embedding_MatchesInterpreter()
    {
        // Composition-with-promotion: promoted field/method access, embed handle, promoted
        // set, and print (own fields then embedded object) — all bit-identical.
        const string src = """
            Define object animal with (the text name, the number legs):
                Bind text to describe:
                    return one's name.
                Done.
            Done.
            Define object dog with (the number age) and as an animal.
            Define rex as a new dog { the age 3, the name "Rex", the legs 4 }.
            State rex.
            State the name of rex.
            State rex's name.
            State the age of rex.
            State cast rex's describe.
            State the animal of rex.
            the name of rex becomes "Max".
            State rex.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── Slice 5B object core: equality, unto, constructors, getters/setters ──

    [Fact]
    public void RecordEquality_Structural_MatchesInterpreter()
    {
        // Structural: field order at construction doesn't matter; series fields element-wise.
        const string src = """
            Define alice as a record with (the name "Alice", the age 30).
            Define alice2 as a record with (the age 30, the name "Alice").
            Define bob as a record with (the name "Bob", the age 30).
            If alice is alice2, state "eq". Otherwise, state "ne".
            If alice is not bob, state "ne2". Otherwise, state "eq2".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void ObjectEquality_Nominal_MatchesInterpreter()
    {
        const string src = """
            Define object person with (the text name, the number age).
            Define p1 as a new person { the name "Alice", the age 30 }.
            Define p2 as a new person { the name "Alice", the age 30 }.
            Define p3 as a new person { the name "Alice", the age 31 }.
            If p1 is p2, state "eq". Otherwise, state "ne".
            If p1 is p3, state "eq2". Otherwise, state "ne2".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void RecordEquality_SeriesField_MatchesInterpreter()
    {
        const string src = """
            Define t1 as a record with (the items a series of number with (1, 2, 3)).
            Define t2 as a record with (the items a series of number with (1, 2, 3)).
            Define t3 as a record with (the items a series of number with (1, 2, 4)).
            If t1 is t2, state "eq". Otherwise, state "ne".
            If t1 is t3, state "eq2". Otherwise, state "ne2".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_UntoMethods_MatchesInterpreter()
    {
        const string src = """
            Define object person with (the text name, the number age).
            Bind void to birthday unto person:
                one's age becomes one's age + 1.
            Done.
            Bind number to age-plus unto person, given (the number d):
                return one's age + d.
            Done.
            Define alice as a new person { the name "Alice", the age 30 }.
            Cast birthday on alice.
            State the age of alice.
            State cast age-plus on (alice, 100).
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_NamedConstructor_MatchesInterpreter()
    {
        const string src = """
            Define object person with (the text name, the number age).
            Bind making a person to teen, given (the text n):
                return a new person { the name n, the age 13 }.
            Done.
            Define alice as cast teen on ("Alice").
            State alice.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_GettersSetters_MatchesInterpreter()
    {
        // Getter computes (no stored field); setter intercepts + clamps; self-write bypass.
        const string src = """
            Define object circle with (the number radius):
                Get area as number:
                    return one's radius * one's radius * 3.
                Done.
                Set radius given (the number r):
                    If r < 0, one's radius becomes 0.
                    Otherwise, one's radius becomes r.
                Done.
            Done.
            Define c as a new circle { the radius 2 }.
            State c's area.
            State the area of c.
            c's radius becomes 5.
            State c's radius.
            State c's area.
            c's radius becomes -3.
            State c's radius.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_PositionalAccessOnNamedFields_ThrowsCleanly()
    {
        // Named-field objects have no positional slots — the interpreter errors, and the
        // compiler must reject cleanly (not emit broken C).
        const string src = """
            Define object person with (the text name, the number age).
            Define alice as a new person { the name "Alice", the age 30 }.
            State the first of alice.
            """;
        var tokens  = new CufetLexer(src).Tokenize();
        var program = new Parser(tokens).Parse();
        try { new TypeChecker().Check(program); } catch (TypeException) { return; } // TC may reject first
        Assert.Throws<CompilerException>(() => new CodeGenerator().Generate(program));
    }

    [Fact]
    public void Object_TransitiveEmbedding_MatchesInterpreter()
    {
        // Multi-level embedding (employee → person → address): promoted access + set reach
        // through two levels; equality recurses the whole chain.
        const string src = """
            Define object address with (the text city).
            Define object person with (the text name) and as an address.
            Define object employee with (the number salary) and as a person.
            Define e as a new employee { the salary 100, the name "Alice", the city "Tulsa" }.
            State e.
            State the city of e.
            the city of e becomes "Norman".
            State the city of e.
            Define e2 as a new employee { the salary 100, the name "Alice", the city "Norman" }.
            If e is e2, state "eq". Otherwise, state "ne".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Object_Interface_ConformanceWithoutDispatch_Compiles()
    {
        // Interface conformance needs no representation change — a conforming object is an ordinary
        // value struct. Declaring conformance (and never calling through the interface) compiles and
        // runs; the conformer's method is a normal direct-dispatch method. (Was: a deferred throw.)
        const string src = """
            Define interface greeter for the void function greet.
            Define object robot with (the text id) and greeter:
                Bind void to greet:
                    State one's id.
                Done.
            Done.
            Define r as a new robot { the id "R2" }.
            Cast r's greet on ().
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── Slice 5C: voidable (uniform tagged struct cvd_N { int has; T val; }) ──

    [Fact]
    public void Voidable_Number_MatchesInterpreter()
    {
        // Present → value, absent → "void"; is void / is not void; but void is (value / default).
        const string src = """
            Bind voidable number to half-if-even, given (the number n):
                If n % 2 is 0, return n / 2.
                return void.
            Done.
            Define x as cast half-if-even on (4).
            Define y as cast half-if-even on (3).
            State x.
            State y.
            If x is void, state "x-void". Otherwise, state "x-present".
            If y is void, state "y-void". Otherwise, state "y-present".
            If x is not void, state "x-notvoid". Otherwise, state "x-isvoid".
            State x but void is 0.
            State y but void is 99.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// A filled generic WRITTEN as a type — a `Define`'s annotation, a parameter, a return type —
    /// holds the oracle, not just the checker.
    /// </summary>
    /// <remarks>
    /// ★★ Every shape here was refused outright before this test existed, by the front end both
    /// backends share, so the oracle could not have caught any of it: neither side ran. That is the
    /// shape of blind spot worth naming — a program that does not reach either backend is not a
    /// program the two backends can be compared on.
    ///
    /// ⚠ Nothing in the corpus wrote a USER-DEFINED generic in an annotation. Every generic
    /// annotation anywhere in tests/ or examples/ is `series of number` — a built-in, which leads
    /// with its own keyword and so never met the fault.
    /// </remarks>
    [Fact]
    public void AFilledGeneric_WrittenAsAType_AgreesOnBothBackends()
    {
        const string src = """
            Define object stack of element with (the series of element items):
                Bind void to push, given (the element value):
                    Insert value into one's items.
                Done.
                Bind number to how-many:
                    Return the number of one's items.
                Done.
            Done.

            Bind stack of number to make-counts:
                Return a new stack of number { the items a series of number }.
            Done.

            Bind number to tally-up, given (the stack of number box):
                Return cast how-many on (box).
            Done.

            Define the stack of number counts as cast make-counts on ().
            Cast push on (counts, 5).
            Cast push on (counts, 7).
            State cast tally-up on (counts).

            Define the stack of text names as a new stack of text { the items a series of text }.
            Cast push on (names, "Ada").
            State cast how-many on (names).
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// `unto` a template and `unto` one filling, held to the oracle.
    /// </summary>
    /// <remarks>
    /// ★ Neither reaches the backends as anything unusual: a template's `unto` member is merged
    /// into the template and substituted per filling, and a filling's is merged into that filling
    /// when it is made. By the time either backend sees the program, both are ordinary methods on
    /// ordinary objects — which is the same move monomorphization already makes, and the reason
    /// this needed no compiler change at all.
    /// </remarks>
    [Fact]
    public void UntoOnATemplateAndOnOneFilling_AgreeOnBothBackends()
    {
        const string src = """
            Define object stack of element with (the series of element items):
                Bind void to push, given (the element value):
                    Insert value into one's items.
                Done.
            Done.

            Bind number to counted unto stack:
                Return the number of one's items.
            Done.

            Bind number to total unto stack of number:
                Define the sum as 0.
                For each item in one's items, repeat:
                    The sum becomes the sum + item.
                Done.
                Return the sum.
            Done.

            Define counts as a new stack of number { the items a series of number }.
            Cast push on (counts, 5).
            Cast push on (counts, 7).

            Define names as a new stack of text { the items a series of text }.
            Cast push on (names, "Ada").

            State cast counted on (counts).
            State cast total on (counts).
            State cast counted on (names).
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// A record and a bit pattern as map keys, held to the oracle.
    /// </summary>
    /// <remarks>
    /// ⚠⚠ This is the test that matters most for this rule, because the two backends do NOT agree
    /// by construction. The interpreter's map is a Dictionary — it HASHES the key, then compares.
    /// The compiler's map is a linear scan calling its own `_eq`. Nothing whatsoever makes a hash
    /// and a scan answer alike; they agree only if the hash is kept in step with the equality it
    /// is paired with, and when it is not the interpreter finds NOTHING while the compiler finds
    /// the entry. No error either side — just two different answers.
    ///
    /// ★ Every lookup below deliberately uses a value that is EQUAL to the stored key without
    /// being the same one: a second record with the same contents, named fields written in the
    /// other order, and a bit pattern written in a different base.
    /// </remarks>
    [Fact]
    public void RecordAndBitPatternMapKeys_AgreeOnBothBackends()
    {
        const string src = """
            Define spot as a record with (1, 2).
            Define grid as a map with (spot : "here").
            Define other as a record with (1, 2).
            State the entry for other in grid.
            State grid has a key for other.

            Define cell as a record with (the row 3, the col 4).
            Define board as a map with (cell : "corner").
            Define flipped as a record with (the col 4, the row 3).
            State the entry for flipped in board.

            Define flags as a map with (0b1010 : "ten").
            State the entry for 0xA in flags.

            Define tag as a record with ("north", 3, true).
            Define tags as a map with (tag : "found").
            Define same as a record with ("north", 3, true).
            State the entry for same in tags.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// A closed union of empty objects, used as an enumeration, on both backends.
    /// </summary>
    /// <remarks>
    /// ★ Neither backend learns anything new here: an object with no fields was always legal, and
    /// `Judge` over a closed union already dispatched on a tag. What changed is only that the
    /// empty shape and the empty literal no longer have to be written out — so this test is really
    /// asking whether the SHORTHAND lowers to the same program the long form did.
    /// </remarks>
    [Fact]
    public void AnEnumerationOfEmptyObjects_AgreesOnBothBackends()
    {
        const string src = """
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

            State cast name-of on (a new red).
            State cast name-of on (a new green).
            State cast name-of on (a new blue).
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// A nested `Judge` whose inner arm uses `it` — hand-written, no dispatch involved.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⚠⚠ A COMPILER bug this feature uncovered, and older than it. `Judge` binds its subject to
    /// `it`, so nesting two rebinds the name — but the compiler's narrowing table is keyed by name
    /// and COMPOSES accesses, which is right for one binding narrowed twice and wrong here. The
    /// outer arm's `.val.c0` was prefixed onto the inner arm's, emitting `(cv_it).val.c0.val.c0`
    /// and reaching for a member of a type that has none. gcc refused the program.
    /// </para>
    /// <para>
    /// ★★ Only ever visible as a DIVERGENCE. The interpreter shadows `it` properly, so it runs
    /// this correctly and no interpreter test could go red — which is what the oracle is for. The
    /// inner arm has to USE `it`: reading only a local bound from the outer arm compiles fine, and
    /// that is why the existing nested-Judge coverage never caught it.
    /// </para>
    /// </remarks>
    [Fact]
    public void ANestedJudgeUsingIt_AgreesOnBothBackends()
    {
        const string src = """
            Define object num-node with (the number value).
            Define object add-node with (the number left, the number right).
            Define object int-type.
            Define object text-type.

            Bind text to want-int, given (the int-type w): Return "int". Done.
            Bind text to want-text, given (the text-type w): Return "text". Done.

            Bind text to check, given (the (num-node or add-node) node, the (int-type or text-type) want):
                Judge node, where it is:
                    A num-node:
                        Define held as it.
                        Judge want, where it is:
                            A int-type, return "num/{cast want-int on (it)} {held's value}".
                            A text-type, return "num/{cast want-text on (it)}".
                        Done.
                    Done.
                    A add-node:
                        Judge want, where it is:
                            A int-type, return "add/{cast want-int on (it)}".
                            A text-type, return "add/{cast want-text on (it)}".
                        Done.
                    Done.
                Done.
            Done.

            State cast check on (a new num-node { the value 7 }, a new int-type).
            State cast check on (a new num-node { the value 7 }, a new text-type).
            State cast check on (a new add-node { the left 1, the right 2 }, a new int-type).
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// Dispatch on TWO arguments' types, on both backends.
    /// </summary>
    /// <remarks>
    /// ★ Neither argument's type is known at the call — both are catalogue elements — so the
    /// version comes from two tags read in turn, which the front end lowers to nested `Judge`s.
    /// ⚠ Each nested `Judge` rebinds `it`, so the outer argument's narrowed value is bound to a
    /// local before descending. This test is what would catch that binding being dropped: the
    /// versions declare narrow types, and only the bound local still carries one.
    /// </remarks>
    [Fact]
    public void DispatchOnTwoArguments_AgreesOnBothBackends()
    {
        const string src = """
            Define object num-lit with (the number value).
            Define object text-lit with (the text value).
            Define object int-type.
            Define object text-type.

            Bind text to check, given (the num-lit node, the int-type want):
                Return "num/int {node's value}".
            Done.

            Bind text to check, given (the num-lit node, the text-type want):
                Return "want text, got {node's value}".
            Done.

            Bind text to check, given (the text-lit node, the int-type want):
                Return "want number, got {node's value}".
            Done.

            Bind text to check, given (the text-lit node, the text-type want):
                Return "text/text {node's value}".
            Done.

            Define nodes as a catalogue of (num-lit or text-lit) with (
                a new num-lit { the value 7 }, a new text-lit { the value "x" }).
            Define wants as a catalogue of (int-type or text-type) with (
                a new int-type, a new text-type).

            For each n in nodes, repeat:
                For each w in wants, repeat:
                    State cast check on (n, w).
                Done.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// Dispatch by a `when` condition, composed with dispatch on type, on both backends.
    /// </summary>
    /// <remarks>
    /// ★ The conditions are shown pairwise disjoint at check time, so the `If` chain the front end
    /// generates gives the same answer in any order — which is what makes lowering order-independent
    /// dispatch to an ordinary ordered chain honest.
    /// ⚠ The condition is rewritten onto the narrowed subject before it reaches the chain: inside
    /// the generated `Judge` arm the parameter still holds the whole union.
    /// </remarks>
    [Fact]
    public void DispatchByCondition_AgreesOnBothBackends()
    {
        const string src = """
            Define object num-node with (the number value).
            Define object add-node with (the number left, the number right).

            Bind text to describe, given (the num-node node) when node's value is 0:
                Return "zero".
            Done.

            Bind text to describe, given (the num-node node):
                Return "number {node's value}".
            Done.

            Bind text to describe, given (the add-node node) when node's left is 0 xor node's right is 0:
                Return "one-identity".
            Done.

            Bind text to describe, given (the add-node node):
                Return "sum".
            Done.

            Define nodes as a catalogue of (num-node or add-node) with (
                a new num-node { the value 0 },
                a new num-node { the value 7 },
                a new add-node { the left 0, the right 3 },
                a new add-node { the left 0, the right 0 },
                a new add-node { the left 1, the right 3 }).

            For each n in nodes, repeat:
                State cast describe on (n).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// Dispatch on one argument's type, on both backends.
    /// </summary>
    /// <remarks>
    /// ★ Neither backend learns dispatch exists. The front end renames each version and builds a
    /// dispatcher whose body is an ordinary `Judge`, so what reaches the compiler is functions and
    /// a tag switch it has emitted since closed unions shipped.
    /// ⚠ The `For each` is the half that matters: every element is statically the union, so the
    /// version is chosen from the tag the value carries rather than from anything at the call site.
    /// </remarks>
    [Fact]
    public void DispatchOnArgumentType_AgreesOnBothBackends()
    {
        const string src = """
            Define object num-node with (the number value).
            Define object add-node with (the number left, the number right).
            Define object neg-node with (the number operand).

            Bind number to eval, given (the num-node node):
                Return node's value.
            Done.

            Bind number to eval, given (the add-node node):
                Return node's left + node's right.
            Done.

            Bind number to eval, given (the neg-node node):
                Return 0 - node's operand.
            Done.

            State cast eval on (a new add-node { the left 3, the right 4 }).

            Define nodes as a catalogue of (num-node or add-node or neg-node) with (
                a new num-node { the value 1 },
                a new add-node { the left 2, the right 3 },
                a new neg-node { the operand 4 }).
            For each n in nodes, repeat:
                State cast eval on (n).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// Named arguments at a call site, on both backends.
    /// </summary>
    /// <remarks>
    /// ★ Neither backend learns them. The checker puts the call in the order the callee declares
    /// and empties the named list, so what reaches the compiler is the ordinary positional call it
    /// has always emitted. What this asks is whether the reorder lands on the same program.
    /// ⚠ Division, not multiplication: swapping the arguments of a commutative operation prints
    /// the same thing either way, so it would agree even with the reorder broken on both sides.
    /// </remarks>
    [Fact]
    public void NamedArguments_AgreeOnBothBackends()
    {
        const string src = """
            Define object box with (the number w):
                Bind number to scaled, given (the number factor, the number bias):
                    Return one's w * factor + bias.
                Done.
            Done.

            Bind number to take-half, given (the number whole, the number divisor):
                Return whole / divisor.
            Done.

            State cast take-half on (the divisor 2, the whole 16).
            State cast take-half on (16, the divisor 2).

            Define crate as a new box { the w 2 }.
            State cast crate's scaled on (the bias 1, the factor 10).
            State cast scaled on (crate, the bias 1, the factor 10).
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>
    /// Mixed-type operator overloads, in both orders, on both backends.
    /// </summary>
    /// <remarks>
    /// ⚠ The compiler's C symbol for an overload used to be built from ONE operand type
    /// (`cop_vec2_star`). With `vec2 * number` and `number * vec2` both declarable that emits the
    /// same symbol twice, so the name carries both sides now. This test is what would catch a
    /// regression there: `vec2 * number` and `vec2 * vec2` SHARE a left type and operator, which
    /// is exactly the pair a left-name-only symbol would collapse into one function.
    /// </remarks>
    [Fact]
    public void MixedTypeOperatorOverloads_AgreeOnBothBackends()
    {
        const string src = """
            Define object vec2 with (the number x, the number y).

            Bind overloading +, given (the lhs is a vec2, the rhs is a vec2):
                Return a new vec2 { the x lhs's x + rhs's x, the y lhs's y + rhs's y }.
            Done.

            Bind overloading *, given (the lhs is a vec2, the rhs is a number):
                Return a new vec2 { the x lhs's x * rhs, the y lhs's y * rhs }.
            Done.

            Bind overloading *, given (the lhs is a number, the rhs is a vec2):
                Return a new vec2 { the x lhs * rhs's x, the y lhs * rhs's y }.
            Done.

            Bind overloading *, given (the lhs is a vec2, the rhs is a vec2):
                Return lhs's x * rhs's x + lhs's y * rhs's y.
            Done.

            Define u as a new vec2 { the x 1, the y 2 }.
            Define w as a new vec2 { the x 3, the y 4 }.
            State u + w.
            State u * 3.
            State 10 * u.
            State u * w.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>Scaling a matrix by a number, on both backends.</summary>
    /// <remarks>
    /// ⚠ The compiler had to grow a SEPARATE path for this, not a variant of the existing one:
    /// `matrix + matrix` routes through a failable struct and a check-goto because a dimension
    /// mismatch is a failure, and scaling has none — so it is a plain expression returning a plain
    /// `CufetMatrix*`. Sending it through the fallible machinery would have compiled and then
    /// demanded a `Try` the front end never asked for.
    /// </remarks>
    [Fact]
    public void ScalingAMatrix_AgreesOnBothBackends()
    {
        const string src = """
            Pull a book on collections.
                Define m as a matrix with ((1, 2), (3, 4)).
                State m * 2.
                State 3 * m.
                Define doubled as m * 2.
                State doubled * 2.
                Try to:
                    State m * m.
                Done.
                In case of failure:
                    State the message of the failure.
                Done.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void NamedAccess_MeansWhatTheOPERANDsTypeSaysItMeans()
    {
        // ★★ ONE SYNTAX, SEVEN MEANINGS, chosen by the type of the thing on the right. `the rows of`
        // is a matrix's row count or a record's field called `rows`; `the message of` is a failure's,
        // an exception's, or a field somebody named `message`. The parser cannot tell them apart and
        // is not asked to — the checker resolves it where the type is known.
        //
        // ⚠⚠ THE FAILURE THIS GUARDS is a dispatch that matches on the NAME before the type. Every
        // one of these words is an ordinary noun somebody will want as a field, and a checker that
        // reached for the built-in meaning first would quietly hand back the wrong thing rather than
        // refusing — the worst shape a bug can take in a language whose argument is its messages.
        //
        // ⚠ Before this, `rows`, `columns` and `value` were pinned as record fields somewhere and
        // `message`, `category`, `key` and `width` were not — so half the switch was resting on
        // nothing. They are all here now, each beside the built-in meaning it has to stay clear of.
        const string src = """
            Pull a book on collections.
                Define grid as a matrix with 2 by 3 filled with 0.
                Define mine as a record with (the rows "a few", the columns "several",
                                              the message "hand-written", the category "mine",
                                              the key "spare", the value "kept", the width "narrow").

                State the rows of grid.
                State the rows of mine.
                State the columns of grid.
                State the columns of mine.
                State the message of mine.
                State the category of mine.
                State the key of mine.
                State the value of mine.
                State the width of mine.

                Define tagged as 0b1011 at 8 bits.
                State the width of tagged.

                Try to:
                    State 1 / 0.
                Done.
                In case of exception:
                    State the message of the exception.
                    Suppress the exception.
                Done.

                Try to:
                    Define gone as read all from the file "no-such-file-here-zzz".
                    State gone.
                Done.
                In case of failure:
                    State the category of the failure but void is "none".
                Done.
            Done.
            """;

        // The record's own answers, never the built-in ones — and the built-in ones where there is
        // no field to shadow them.
        Assert.Equal(
            "2\na few\n3\nseveral\nhand-written\nmine\nspare\nkept\nnarrow\n8\n"
            + "Division by zero on line 21.\nnot-found",
            Interpret(src));

        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ★ A field holding an object may be given a new one. It used to be refused as "an embedded
    // object handle" — the rule meant the EMBED handle and caught every object-typed field — and
    // behind the refusal the backends disagreed: interpreted, the field and the value written into
    // it stayed ONE object, while compiled it was a copy. Pinned outright, so neither drifts alone.
    [Fact]
    public void AFieldHoldingAnObject_CanBeGivenANewOne_AndHoldsACopy()
    {
        const string src = """
            Define object leaf with (the text word).
            Define object holder with (the leaf current).
            Bind void to swap unto holder, given (the leaf other):
                The one's current becomes other.
            Done.
            Define h as a new holder { the current a new leaf { the word "a" } }.
            Define x as a new leaf { the word "b" }.
            The h's current becomes x.
            The x's word becomes "z".
            State h's current's word.
            Cast h's swap on (x).
            State h.
            The x's word becomes "w".
            State h's current's word.
            """;
        Assert.Equal("b\nholder(current: leaf(word: z))\nz", Interpret(src));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Theory]
    [InlineData("Define c as a new customer { the id 1, the name \"a\" }.\nThe c's person becomes a new person { the name \"b\" }.")]
    [InlineData("Define object shop with (the text title) and as a customer.\nDefine s as a new shop { the title \"t\", the id 1, the name \"a\" }.\nThe s's person becomes a new person { the name \"b\" }.")]
    public void TheEmbedHandle_StillCannotBeReplaced(string rest)
    {
        // The embedded object IS part of the outer one, reached through its type's name — here and
        // through a chain of embeddings.
        var src = "Define object person with (the text name).\n"
                + "Define object customer with (the number id) and as a person.\n" + rest;
        var ex = Assert.ThrowsAny<Exception>(() => Interpret(src));
        Assert.Contains("'person' is an embedded object handle", ex.Message);
    }
}
