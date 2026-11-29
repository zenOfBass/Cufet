using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// An interface is a parameter type only, so a function that takes one is called, never held as a
/// value. The interpreter ran `Define h as hello.` and then cast `h` on a cat and on a dog; the
/// compiler refused it, and crashed on a function with no name that took one. The checker-parity
/// list holds the Cufet checker to the same refusals.
/// </summary>
public class InterfaceFunctionValueTests
{
    private const string Greeters = """
        Define interface greeter for the text function greet.
        Define object cat with (the text name) and greeter.
        Bind text to greet unto cat:
            Return one's name.
        Done.
        Define object dog with (the text name) and greeter.
        Bind text to greet unto dog:
            Return "woof " joined to one's name.
        Done.
        Bind text to hello, given (the greeter g):
            Return cast greet on g.
        Done.

        """;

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
    public void ACallIsStillFine()
    {
        Assert.Equal("tom\nwoof rex", Run(Greeters + """
            State cast hello on (a new cat { the name "tom" }).
            State cast hello on (a new dog { the name "rex" }).
            """));
    }

    [Fact]
    public void ItsNameAsAValue_IsRefused_AndTheRefusalNamesAUnion()
    {
        string said = Refusal(Greeters + "Define h as hello.\n");
        Assert.Contains("'hello' takes a greeter, which is an interface", said);
        Assert.Contains("Call 'hello' directly", said);
        Assert.Contains("like '(cat or dog)'", said);
    }

    [Fact]
    public void PassedOrListed_IsRefusedAtTheName()
    {
        Assert.Contains("'hello' takes a greeter", Refusal(Greeters + """
            Bind void to use-it, given (the text function f given (the greeter)):
                State cast f on (a new cat { the name "tom" }).
            Done.
            Cast use-it on (hello).
            """));
        Assert.Contains("'hello' takes a greeter", Refusal(Greeters +
            "Define fs as a series of text function given (the greeter) with (hello).\n"));
    }

    [Fact]
    public void AFunctionWithNoNameThatTakesOne_IsRefused()
    {
        Assert.Contains("a function with no name takes a greeter", Refusal(Greeters +
            "Define h as a function given (the greeter g): Return cast greet on g. Done.\n"));
    }
}
