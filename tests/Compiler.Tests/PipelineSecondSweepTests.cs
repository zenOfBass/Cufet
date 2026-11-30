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
