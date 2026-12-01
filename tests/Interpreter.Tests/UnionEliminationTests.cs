using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// What is left of a union once some of its cases are ruled out, and what may go into one.
/// </summary>
/// <remarks>
/// Found 2026-11-28, fixed 2026-11-30. A tested UNION removed nothing from what was left, since no
/// one case equals the whole list, so neither `is not a (A or B)` nor the `Otherwise` of
/// `is a (A or B)` narrowed. A voidable was refused by a union with a void case, every value of it
/// being one the union holds. And a judgement over an open catalogue with no `Otherwise` said it
/// "does not cover open union", which names nothing an arm could cover.
/// </remarks>
public class UnionEliminationTests
{
    private static string Run(string source)
    {
        var program = new Parser(new CufetLexer(source).Tokenize()).Parse();
        program = new TypeChecker().Check(program);
        var output = new StringWriter();
        new Interpreter(output).Execute(program);
        return output.ToString().Replace("\r\n", "\n").TrimEnd('\n');
    }

    private static string Refusal(string source) =>
        Assert.ThrowsAny<TypeException>(() =>
            new TypeChecker().Check(new Parser(new CufetLexer(source).Tokenize()).Parse())).Message;

    private const string Spots = "Define spots as a series of (number or text or fact) with (1, \"a\", true).\n";

    [Fact]
    public void IsNotATestedUnion_LeavesTheOtherCases() => Assert.Equal("fact true", Run(Spots + """
        For each v in spots, repeat:
            If v is not a (number or text):
                If v, state "fact true".
            Done.
        Done.
        """));

    [Fact]
    public void TheOtherwiseOfATestedUnion_LeavesTheOtherCases() => Assert.Equal("nt\nnt\nfact true", Run(Spots + """
        For each v in spots, repeat:
            If v is a (number or text), state "nt".
            Otherwise:
                If v, state "fact true".
            Done.
        Done.
        """));

    [Fact]
    public void AVoidable_GoesIntoAUnionWithAVoidCase() => Assert.Equal("(1, why, void)\n2\nwhy!\nnone\n(void, 3)", Run("""
        Define items as a catalogue of (number or text or void).
        Define ages as a map from text to (number or text) with ("x" : 1, "y" : "why").
        Insert (the entry for "x" in ages) into items.
        Insert (the entry for "y" in ages) into items.
        Insert (the entry for "z" in ages) into items.
        State items.
        For each v in items, repeat:
            Judge v, where it is:
                A number, state it + 1.
                A text, state it joined to "!".
                A void, state "none".
            Done.
        Done.
        Define counts as a map from text to number with ("a" : 3).
        Define slots as a catalogue of (number or fact or void).
        Insert (the entry for "q" in counts) into slots.
        Insert (the entry for "a" in counts) into slots.
        State slots.
        """));

    [Fact]
    public void AVoidable_StaysOutOfAUnionWithNoVoidCase()
    {
        string said = Refusal("""
            Define items as a catalogue of (number or text).
            Define ages as a map from text to number with ("x" : 1).
            Insert (the entry for "x" in ages) into items.
            """);
        Assert.Contains("items holds (number or text) values", said);
    }

    [Fact]
    public void AJudgementOverAnOpenCatalogue_AsksForItsOtherwise()
    {
        string said = Refusal("""
            Define items as a catalogue with (1, "a").
            For each v in items, repeat:
                Judge v, where it is:
                    A number, state it.
                    A text, state it.
                Done.
            Done.
            """);
        Assert.Contains("this judgement has no 'Otherwise'", said);
        Assert.Contains("can hold a value of any type", said);
        Assert.DoesNotContain("open union", said);
    }
}
