using Cufet.Compiler;
using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>One slice of the pipeline oracle suite — see PipelineTestBase for why it is split.</summary>
///
/// Three programs `check` passed and the interpreter ran, for which `cufet build` wrote C that gcc
/// refused. Found 2026-11-29 by building every hand-written parity program and comparing it with
/// the interpreter.
public class PipelineSecondSweepTests : PipelineTestBase
{
    private static void Same(string src, string expected)
    {
        Assert.Equal(expected, Interpret(src));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── A generic object written inside a block ──────────────────────────────
    // Its fillings were spliced in at the top level, but the TEMPLATE stayed where it was written,
    // and the compiler emitted a struct whose field was the blank: gcc refused `cd_element`.

    [Fact]
    public void AGenericObject_DefinedInARabbit() => Same("""
        Pull a rabbit.
            Define object holder of element with (the element held).
            Define h as a new holder of number { the held 2 }.
            State h's held.
        Done.
        """, "2");

    [Fact]
    public void AGenericObject_DefinedInAFunction_UsedThere() => Same("""
        Bind void to setup:
            Define object holder of element with (the element held).
            Define h as a new holder of text { the held "x" }.
            State h's held.
        Done.
        Cast setup.
        """, "x");

    [Fact]
    public void AGenericObject_DefinedInAFunction_UsedOutsideIt() => Same("""
        Bind void to setup:
            Define object holder of element with (the element held).
        Done.
        Define h as a new holder of number { the held 2 }.
        State h's held.
        """, "2");

    [Fact]
    public void AGenericObject_DefinedInAnIf() => Same("""
        If 1 is 1:
            Define object holder of element with (the element held).
            Define h as a new holder of text { the held "x" }.
            State h's held.
        Done.
        """, "x");

    // ── A consumer loop in a function that is never a stage ──────────────────
    // GRAMMAR: "A stage used in no pipe has an unchecked consumer loop." The compiler guessed a
    // number for what it reads, and gcc refused a body that used it as a text.

    [Fact]
    public void AConsumerLoop_InAFunctionNeverCalled() => Same("""
        Bind void to show:
            For each n from input, state n joined to "!".
        Done.
        State 1.
        """, "1");

    [Fact]
    public void AConsumerLoop_InAFunctionCalledDirectly_StopsTheProgram_OnBothBackends()
    {
        const string src = """
            Bind void to show:
                For each n from input, state n joined to "!".
            Done.
            Cast show.
            """;
        var interpreted = Assert.Throws<Cufet.Interpreter.RuntimeException>(() => Interpret(src)).Message;
        Assert.Contains("'for each from the input' used outside of a pipe on line 2", interpreted);
        Assert.Contains("'for each from the input' used outside of a pipe on line 2", CompileExpectingStop(src));
    }

    [Fact]
    public void AConsumerLoop_StillRuns_InANamedStage_AndInOneReachedThroughAValue()
    {
        Same("""
            Bind void to producer:
                Output "a".
                Output "b".
            Done.
            Bind void to consumer:
                For each n from input, state n joined to "!".
            Done.
            producer | consumer.
            """, "a!\nb!");
        Same("""
            Bind void to producer:
                Output 1.
                Output 2.
            Done.
            Bind void to consumer:
                For each n from input, state n * 10.
            Done.
            Define f as consumer.
            producer | f.
            """, "10\n20");
    }

    // ── A position chosen at run time (ruled 2026-11-29) ─────────────────────
    // `item n of` a record or object: the compiler refused every one ("needs a constant index").
    // A read is now any of the positions' types, a write must fit every position (the checker's
    // half is in Interpreter.Tests/PositionChosenAtRunTimeTests), and both compile to a switch.

    [Fact]
    public void APositionChosenAtRunTime_ReadsAndWrites()
    {
        Same("""
            Define x as a record with (1, 2, 3).
            Define total as 0.
            For each n in a series of number with (1, 2, 3), repeat:
                The total becomes total + item n of x.
            Done.
            State total.
            Define n as 2.
            The item n of x becomes 20.
            State x.
            """, "6\nrecord(1, 20, 3)");
        Same("""
            Define car as a record with ("a", 2).
            For each n in a series of number with (1, 2), repeat:
                Define v as item n of car.
                If v is a number, state v + 1.
                If v is a text, state v joined to "!".
                State item n of car.
            Done.
            """, "a!\na\n3\n2");
        Same("""
            Define object pair with ((number or text), (number or text)).
            Define p as a new pair { 1, "a" }.
            Define n as 2.
            The item n of p becomes 5.
            State item 2 of p.
            State item n of p.
            Define object duo with (number, text).
            Define d as a new duo { 7, "b" }.
            For each m in a series of number with (1, 2), repeat:
                State item m of d.
            Done.
            """, "5\n5\n7\nb");
        Same("""
            Define r as a record with (a series of number with (1, 2), a series of number with (3)).
            Define n as 2.
            State item 1 of (item n of r).
            Define half as 1.5.
            State item half of r.
            """, "3\n(1, 2)");
    }

    [Theory]
    [InlineData("Define x as a record with (1, 2).\nDefine n as 5.\nState item n of x.\n", "This record has 2 positional field(s); there is no position 5 (line 3).")]
    [InlineData("Define x as a record with (1, 2).\nDefine n as 0.\nThe item n of x becomes 3.\n", "This record has 2 positional field(s); there is no position 0 (line 3).")]
    [InlineData("Define object pair with (number, text).\nDefine p as a new pair { 1, \"a\" }.\nDefine n as 3.\nState item n of p.\n", "Object 'pair' has no positional field at position 3 (line 4).")]
    public void APositionOutOfRange_StopsWithTheSameWords(string src, string expected)
    {
        Assert.Contains(expected, Assert.Throws<Cufet.Interpreter.RuntimeException>(() => Interpret(src)).Message);
        Assert.Contains(expected, CompileExpectingStop(src));
    }

    // ── `void` as a value (ruled 2026-11-29) ─────────────────────────────────
    // A name holding void, a channel of void used as a signal, a map from text to void and a
    // generic filled with void all passed `check` and ran; the compiler refused every one. And, as
    // the interpreter holds it, a voidable void is always void: a delivered `void` and a closed
    // channel read the same, as does an entry that is there and one that is not.

    [Fact]
    public void VoidAsAValue_InANameAMapAndAGeneric()
    {
        Same("""
            Bind number to or-zero, given (the voidable number n), n but void is 0.
            Define x as void.
            Define y as x.
            State x.
            State x is void.
            State x is y.
            State cast or-zero on (x).
            Define object holder of element with (the element held).
            Define h as a new holder of void { the held void }.
            State h's held.
            """, "void\ntrue\ntrue\n0\nvoid");
        Same("""
            Define seen as a map from text to void.
            In seen, the entry for "a" becomes void.
            In seen, the entry for "b" becomes void.
            State the size of seen.
            State seen.
            State seen has a key for "a".
            State seen has a key for "z".
            State (the entry for "a" in seen) is void.
            State (the entry for "z" in seen) is void.
            """, "2\nmap {a: void, b: void}\ntrue\nfalse\ntrue\ntrue");
    }

    [Fact]
    public void AChannelOfVoid_IsASignal_AndADeliveredVoidReadsAsVoid()
    {
        Same("""
            Pull a rabbit.
                Define ready as a channel of void.
                Define results as a channel of number.
                Have rabbit start a task:
                    Define signal as the delivery from ready.
                    Send 42 through results.
                Done.
                Send void through ready.
                State (the delivery from results) but void is 0.
            Done.
            """, "42");
        Same("""
            Pull a rabbit.
                Define finished as a channel of void.
                Have rabbit start a task:
                    Send void through finished.
                    Send void through finished.
                    Close finished.
                Done.
                Define count as 0.
                While (the delivery from finished) is not void, repeat:
                    Increment count by 1.
                Done.
                State count.
            Done.
            """, "0");
    }

    // ── A channel made outside any rabbit (ruled 2026-11-30) ─────────────────
    // `check` and the interpreter allowed one at the top level or in a function; the compiler
    // refused it, because a rabbit was what freed a channel. It now lives as long as the arena
    // current where it was made, as a series made there does, and goes when that arena is popped.

    private const string ChannelsOutsideARabbit = """
        Define results as a channel of number.
        Pull a rabbit.
            Have rabbit start a task:
                Send 41 through results.
            Done.
        Done.
        State ((the delivery from results) but void is 0) + 1.
        Define mailbox as a channel of text.
        Pull a rabbit.
            Have rabbit start a task:
                Send "hello" through mailbox.
            Done.
        Done.
        Pull a rabbit.
            Have rabbit start a task:
                State (the delivery from mailbox) but void is "none".
            Done.
        Done.
        Bind number to via-channel, given (the number n):
            Define c as a channel of number.
            Send n through c.
            Close c.
            Return (the delivery from c) but void is 0.
        Done.
        Define total as 0.
        For each n in a series of number with (1, 2, 3, 4, 5), repeat:
            The total becomes total + cast via-channel on (n).
        Done.
        State total.
        Bind channel of text to made:
            Define c as a channel of text.
            Send "inner" through c.
            Return c.
        Done.
        Define outer as cast made.
        State (the delivery from outer) but void is "none".
        Pull a rabbit.
            Define c as cast made.
            State (the delivery from c) but void is "none".
        Done.
        Define left as a channel of text.
        Send "never read" through left.
        """;

    [Fact]
    public void AChannelMadeOutsideARabbit_AtTheTopAndInAFunction() =>
        Same(ChannelsOutsideARabbit, "42\nhello\n15\ninner\ninner");

    [LinuxFact]
    public void AChannelMadeOutsideARabbit_IsFreedExactlyOnce_ASan() =>
        Assert.Equal(Interpret(ChannelsOutsideARabbit), CompileSanitized(ChannelsOutsideARabbit));

    // ── What is left of a union, and a voidable going into one (2026-11-30) ──
    // The checker's half is in Interpreter.Tests/UnionEliminationTests; these are what it lets through.

    [Fact]
    public void ATestedUnion_Narrows_AndAVoidableGoesIntoAUnionWithAVoidCase()
    {
        Same("""
            Define spots as a series of (number or text or fact) with (1, "a", true).
            For each v in spots, repeat:
                If v is not a (number or text):
                    If v, state "fact true".
                Done.
                If v is a (number or text), state "nt".
                Otherwise:
                    If v, state "again".
                Done.
            Done.
            """, "nt\nnt\nfact true\nagain");
        Same("""
            Define items as a catalogue of (number or text or void).
            Define ages as a map from text to (number or text) with ("x" : 1, "y" : "why").
            Insert (the entry for "x" in ages) into items.
            Insert (the entry for "y" in ages) into items.
            Insert (the entry for "z" in ages) into items.
            State items.
            Define counts as a map from text to number with ("a" : 3).
            Define slots as a catalogue of (number or fact or void).
            Insert (the entry for "q" in counts) into slots.
            Insert (the entry for "a" in counts) into slots.
            State slots.
            """, "(1, why, void)\n(void, 3)");
    }

    // ── A preamble whose C is wrong ──────────────────────────────────────────
    // `1 + 1` is not C at file scope, so gcc is right to refuse it — but it was reported as "a bug
    // in the Cufet compiler, not in your program". A preamble is the author's C, as a wrapped
    // axiom is, and is now reported the same way.

    [Fact]
    public void APreambleGccRefuses_IsReportedAsTheAuthorsC()
    {
        const string src = """
            Pull a book on the c-language.
                Define c-language axiom as [1 + 1].
                State 1.
            Done.
            """;
        var message = Assert.Throws<CompilerException>(() => Compile(src)).Message;
        Assert.Contains("gcc rejected the foreign source in this program", message);
        Assert.DoesNotContain("bug in the Cufet compiler", message);
    }

    [Fact]
    public void AnErrorAfterAPreamble_IsNotBlamedOnIt()
    {
        // The bracket closes: a line after it is cufet's own C. Checked on the text, since a
        // program cannot make cufet write bad C on purpose.
        string c = "/* c axiom: x */\n" + Cufet.Interpreter.ForeignC.PreambleStarts + "\nint x;\n"
                 + Cufet.Interpreter.ForeignC.PreambleEnds + "\nint main() { oops }\n";
        Assert.False(Cufet.Interpreter.ForeignC.BlamesForeignPreamble("p.c:5:14: error: 'oops' undeclared", "p.c", c));
        Assert.True(Cufet.Interpreter.ForeignC.BlamesForeignPreamble("p.c:3:1: error: bad", "p.c", c));
    }
}
