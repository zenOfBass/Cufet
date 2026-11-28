using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// A test of what a value is narrows it to the part of what it held that the test lets through.
/// `If n is a (number or text):` on a number used to narrow `n` to the whole list, so `n + 1`
/// inside was refused. The checker-parity list holds the Cufet checker to the same answers.
/// </summary>
public class NarrowingNeverWidensTests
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

    [Fact]
    public void APlainNumber_StaysANumber_InEveryPlaceThatNarrows()
    {
        Assert.Equal("2\n3\ntrue\n4", Run("""
            Define n as 1.
            If n is a (number or text):
                State n + 1.
            Done.
            If n is a (number or text) and n > 0:
                State n + 2.
            Done.
            State (n is a (number or text)) and (n + 1 > 0).
            Judge n, where it is:
                A number or a text, state it + 3.
                Otherwise, state "other".
            Done.
            """));
    }

    [Fact]
    public void AVoidable_IsWhatItHoldsUnlessTheTestLetsVoidThrough()
    {
        Assert.Equal("5", Run("""
            Define m as a map with ("a" : 1).
            Define got as the entry for "a" in m.
            If got is a (number or text):
                State got + 4.
            Done.
            """));
        Assert.Contains("might be void", Refusal("""
            Define m as a map with ("a" : 1).
            Define got as the entry for "a" in m.
            If got is a (number or void):
                State got + 5.
            Done.
            """));
    }

    [Fact]
    public void AClosedUnion_KeepsOnlyTheCasesTheTestLetsThrough()
    {
        Assert.Contains("with (text or fact) and number", Refusal("""
            Define items as a catalogue of (number or text or fact) with (1, "two", true).
            For each v in items, repeat:
                If v is a (text or fact or bits):
                    State v + 1.
                Done.
            Done.
            """));
    }
}
