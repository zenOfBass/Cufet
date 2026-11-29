using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// An `If` arm whose `is a` can never come out true is warned of — advice, not a refusal: the
/// program is well defined and the arm is simply never entered (ruled 2026-11-28). The checker
/// says it, because only checking knows what the name holds. The checker-parity list holds the
/// Cufet checker to the same warnings.
/// </summary>
public class ArmThatCannotRunTests
{
    private static List<(int Line, string Message)> Warnings(string source)
    {
        var checker = new TypeChecker();
        checker.Check(new Parser(new CufetLexer(source).Tokenize()).Parse());
        return checker.Diagnostics.Items.Select(d => (d.Line, d.Message)).ToList();
    }

    [Fact]
    public void APlainValue_AnIsNotA_AndEitherSideOfAnAnd()
    {
        var said = Warnings("""
            Define n as 1.
            If n is a text:
                State "text".
            Done.
            If n is not a number:
                State n + 1.
            Done.
            If n > 0 and n is a fact:
                State "fact".
            Done.
            """);
        Assert.Equal([2, 5, 8], said.Select(w => w.Line));
        Assert.Contains("'n' holds a number, which is never a text", said[0].Message);
        Assert.Contains("which is always a number", said[1].Message);
        Assert.Contains("test for something 'n' might not be", said[1].Message);
        Assert.Contains("never a fact", said[2].Message);
    }

    [Fact]
    public void AVoidableAndAClosedUnion_WhenNoCaseCanPass()
    {
        var said = Warnings("""
            Define m as a map with ("a" : 1).
            Define got as the entry for "a" in m.
            If got is a text:
                State "text".
            Done.
            Define items as a catalogue of (number or text) with (1, "two").
            For each v in items, repeat:
                If v is a fact:
                    State "fact".
                Done.
            Done.
            """);
        Assert.Equal([3, 8], said.Select(w => w.Line));
        Assert.Contains("'got' holds a voidable number", said[0].Message);
        Assert.Contains("'v' holds a (number or text)", said[1].Message);
    }

    [Fact]
    public void ATestThatCanGoEitherWay_IsNotWarnedOf()
    {
        // A voidable union holds each of its cases: `is a text` on one is a real test. Taking the
        // inner union as a single case said "never a text" of examples/parsing/config.cufe.
        Assert.Empty(Warnings("""
            Define interface greeter for the text function greet.
            Define object cat with (the text name) and greeter.
            Bind text to greet unto cat:
                Return one's name.
            Done.
            Bind text to which, given (the greeter g):
                If g is a cat, return "cat".
                Return "other".
            Done.
            State cast which on (a new cat { the name "tom" }).
            Define items as a catalogue of (number or text) with (1, "two").
            For each v in items, repeat:
                If v is a text, state v.
            Done.
            Define table as a map from text to (text or number or fact).
            In table, the entry for "k" becomes "v".
            Define found as the entry for "k" in table.
            If found is a text, state found.
            """));
    }

    [Fact]
    public void ABodyCheckedTwice_SaysItOnce_AndInLineOrder()
    {
        var said = Warnings("""
            Bind number to later-one, given (the text t):
                If t is a number, return 1.
                Return 2.
            Done.
            Bind number to earlier-one, given (the number n):
                If n is a text, return 1.
                Return cast later-one on ("x").
            Done.
            State cast earlier-one on (3).
            State cast later-one on ("y").
            """);
        Assert.Equal([2, 6], said.Select(w => w.Line));
    }

    [Fact]
    public void AnInterfaceParameterPassedOn_SaysSo()
    {
        var refused = Assert.ThrowsAny<TypeException>(() => Warnings("""
            Define interface greeter for the text function greet.
            Define object cat with (the text name) and greeter.
            Bind text to greet unto cat:
                Return one's name.
            Done.
            Bind text to again, given (the greeter g, the number n):
                If n is 0, return cast greet on g.
                Return cast again on (g, n - 1).
            Done.
            State cast again on (a new cat { the name "tom" }, 2).
            """)).Message;
        Assert.Contains("an interface parameter cannot be passed on", refused);
        Assert.DoesNotContain("but you passed a greeter", refused);
    }
}
