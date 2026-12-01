using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// `item n of` a record or an object, where `n` is not written as a number (ruled 2026-11-29).
/// </summary>
/// <remarks>
/// The checker cannot say which field `n` names. A READ gives any of the positions' types: the one
/// type when they share it, their union otherwise, narrowed like any other union. It was "type
/// unknown", which only `State` could use. A WRITE must fit every position. Nothing checked it, and
/// `The item n of car becomes "b".` put a text into a number field.
/// </remarks>
public class PositionChosenAtRunTimeTests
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
    public void AReadFromPositionsOfOneType_IsThatType() => Assert.Equal("6", Run("""
        Define x as a record with (1, 2, 3).
        Define total as 0.
        For each n in a series of number with (1, 2, 3), repeat:
            Define v as item n of x.
            The total becomes total + v.
        Done.
        State total.
        """));

    [Fact]
    public void AReadFromPositionsOfSeveralTypes_IsTheirUnion_AndNarrows() => Assert.Equal("a!\n3", Run("""
        Define car as a record with ("a", 2).
        For each n in a series of number with (1, 2), repeat:
            Define v as item n of car.
            If v is a number, state v + 1.
            If v is a text, state v joined to "!".
        Done.
        """));

    [Fact]
    public void AReadFromPositionsOfSeveralTypes_IsNotUsableUnnarrowed()
    {
        string said = Refusal("""
            Define car as a record with ("a", 2).
            Define n as 2.
            State item n of car + 1.
            """);
        Assert.Contains("(text or number)", said);
    }

    [Fact]
    public void AnObjectsPositions_ReadTheSameWay() => Assert.Equal("1\na", Run("""
        Define object pair with (number, text).
        Define p as a new pair { 1, "a" }.
        For each n in a series of number with (1, 2), repeat:
            Define v as item n of p.
            State v.
        Done.
        """));

    [Fact]
    public void AWriteThatFitsEveryPosition_IsAllowed() => Assert.Equal("record(1, 20, 3)\n5", Run("""
        Define x as a record with (1, 2, 3).
        Define n as 2.
        The item n of x becomes 20.
        State x.
        Define object pair with ((number or text), (number or text)).
        Define p as a new pair { 1, "a" }.
        The item n of p becomes 5.
        State item 2 of p.
        """));

    [Theory]
    [InlineData("Define object box with (the number width).\nDefine b as a new box { the width 2 }.\nState the first of b.\n", "'box' has no positional fields", "Access its fields by name instead.")]
    [InlineData("Define r as a record with (the width 2).\nDefine n as 1.\nState item n of r.\n", "'r' has no positional fields", "Access its fields by name instead.")]
    [InlineData("Define r as a record with (the width 2).\nThe first of r becomes 3.\n", "r has no positional fields", "Set its fields by name instead.")]
    public void NoPositionalFields_IsSaidOnce(string source, string said, string fix)
    {
        // The fix line repeated the problem: "'box' has no positional fields." twice (2026-11-30).
        string message = Refusal(source);
        Assert.Contains(said, message);
        Assert.Contains(fix, message);
        Assert.Equal(1, message.Split("has no positional fields").Length - 1);
    }

    [Theory]
    [InlineData("Define car as a record with (\"a\", 2).\nDefine n as 2.\nThe item n of car becomes \"b\".\n", "a position of car holds a number, and a text cannot go there")]
    [InlineData("Define object pair with (number, text).\nDefine car as a new pair { 1, \"a\" }.\nDefine n as 1.\nThe item n of car becomes 5.\n", "a position of car holds a text, and a number cannot go there")]
    public void AWriteThatMisfitsAPosition_IsRefused(string source, string expected)
    {
        string said = Refusal(source);
        Assert.Contains(expected, said);
        Assert.Contains("what is stored must fit every position", said);
    }
}
