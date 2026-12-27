using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// What an object says after its name is one list: `with` starts it (or `as`), and `and` carries it on.
/// </summary>
/// <remarks>
/// `and` used to be the only way in. That read well after fields — `with (the text name) and crosser` —
/// and once the fields became optional it was left with nothing before it: `Define object hopper and
/// module:` sounds like two things being defined. The user's call, 2026-12-27.
/// </remarks>
public class ObjectClauseTests
{
    private static ObjectDefinition Definition(string source) =>
        new Parser(new CufetLexer(source).Tokenize()).Parse().Statements.OfType<ObjectDefinition>().First();

    private static string Run(string source)
    {
        var program = new TypeChecker().Check(new Parser(new CufetLexer(source).Tokenize()).Parse());
        var output  = new StringWriter();
        new Interpreter(output).Execute(program);
        return output.ToString().Replace("\r\n", "\n").TrimEnd('\n');
    }

    [Theory]
    [InlineData("Define object kit with module.", null, "module")]
    [InlineData("Define object kit with a module.", null, "module")]
    [InlineData("Define object kit with greeter and module.", null, "greeter module")]
    [InlineData("Define object kit as a person.", "person", "")]
    [InlineData("Define object kit as a person and greeter.", "person", "greeter")]
    [InlineData("Define object kit with greeter and as a person.", "person", "greeter")]
    [InlineData("Define object kit of element with module.", null, "module")]
    // The long way still follows the rule: `with ()` starts the list.
    [InlineData("Define object kit with () and module.", null, "module")]
    [InlineData("Define object kit with (the text name) and greeter and as a person.", "person", "greeter")]
    public void WithStartsTheList_AndAndCarriesItOn(string source, string? embeds, string says)
    {
        var defined = Definition(source);
        Assert.Equal(embeds, defined.EmbeddedTypeName);
        Assert.Equal(says, string.Join(' ', defined.ConformedInterfaces));
    }

    [Theory]
    [InlineData("Define object kit and module.", "nothing before this one to join to. Write 'with module' instead of 'and module'.")]
    [InlineData("Define object kit and a module.", "Write 'with module' instead of 'and module'.")]
    [InlineData("Define object kit and as a person.", "nothing before this one to join to. Leave the 'and' out, and start with 'as'.")]
    [InlineData("Define object kit and (the text name).", "nothing before this one to join to. Start with 'with'.")]
    [InlineData("Define object kit with (the text name) with module.", "is joined on with 'and'. Write 'and module' instead of 'with module'.")]
    [InlineData("Define object kit with greeter with module.", "is joined on with 'and'. Write 'and module' instead of 'with module'.")]
    [InlineData("Define object kit with (the text name) as a person.", "is joined on with 'and'. Write 'and as' instead of 'as'.")]
    [InlineData("Define object kit as a person with (the text name).", "The fields go first, straight after the name")]
    [InlineData("Define object kit with module with (the text name).", "The fields go first, straight after the name")]
    // Fields missing their brackets are not an interface.
    [InlineData("Define object kit with text name.", "expected '('")]
    [InlineData("Define object kit with the text name, the number age.", "expected '('")]
    [InlineData("Define object kit with name, age.", "expected '('")]
    public void TheWrongWord_IsRefusedWithTheRightOne(string source, string says) =>
        Assert.Contains(says, Assert.Throws<ParseException>(() => Definition(source)).Message);

    [Fact]
    public void AModuleIsPulled() =>
        Assert.Equal("9", Run("""
            Define object hopper with module:
                Bind number to tug, given (the number turn), 10 - turn.
            Done.
            Pull hopper.
                State cast hopper's tug on (1).
            Done.
            """));

    [Fact]
    public void AnInterfaceIsHeldTo() =>
        Assert.Equal("hello", Run("""
            Define interface greeter for { The text function greet }.
            Define object host with greeter:
                Bind text to greet, "hello".
            Done.
            Bind text to meet, given (the greeter one-met), cast one-met's greet.
            State cast meet on (a new host).
            """));

    [Fact]
    public void AnObjectWithNoFieldsOfItsOwn_EmbedsAnother() =>
        Assert.Equal("Mo", Run("""
            Define object person with (the text name).
            Define object customer as a person.
            State the name of (a new customer { the name "Mo" }).
            """));

    // `as a module` is an easy slip now that `as` can start the list. It used to be told to define
    // an object called `module`.
    [Theory]
    [InlineData("module")]
    [InlineData("book")]
    [InlineData("region")]
    public void AsAModule_IsToldToSayWith(string marker) =>
        Assert.Contains($"Write 'with {marker}' instead: 'Define object kit with {marker}:'.",
            Assert.ThrowsAny<Exception>(() => Run($"Define object kit as a {marker}.")).Message);

    // The hint names the word that would be right there: `with` first, `and` after anything else.
    [Theory]
    [InlineData("Define object host.", "a new host", "Add 'with greeter' to its definition.")]
    [InlineData("Define object host with (the text name).", "a new host { the name \"Mo\" }", "Add 'and greeter' to its definition.")]
    [InlineData("Define interface waver for { The text function wave }.\nDefine object host with waver:\n    Bind text to wave, \"hi\".\nDone.", "a new host", "Add 'and greeter' to its definition.")]
    public void AMissingInterface_IsAddedWithTheRightWord(string host, string made, string says) =>
        Assert.Contains(says, Assert.ThrowsAny<Exception>(() => Run($$"""
            Define interface greeter for { The text function greet }.
            {{host}}
            Bind text to meet, given (the greeter one-met), cast one-met's greet.
            State cast meet on ({{made}}).
            """)).Message);
}
