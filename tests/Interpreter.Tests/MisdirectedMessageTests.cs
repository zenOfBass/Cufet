using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// Six refusals that sent the reader the wrong way: each blamed a word that was right, or advised
/// a fix that is itself refused. Each test holds the new message and checks the old one is gone.
/// </summary>
public class MisdirectedMessageTests
{
    private static string Refusal(string source)
    {
        var ex = Assert.ThrowsAny<Exception>(() =>
        {
            var program = new Parser(new CufetLexer(source).Tokenize()).Parse();
            new TypeChecker().Check(program);
        });
        return ex.Message;
    }

    [Fact]
    public void AnArticleAsAName_BlamesTheArticle_NotTheWordAfterIt()
    {
        var m = Refusal("Define a as 1.");
        Assert.Contains("'a' is an article", m);
        Assert.Contains("no name before 'as'", m);
        Assert.DoesNotContain("'as' is a word Cufet has taken", m);
    }

    [Fact]
    public void AReservedWordAfterAnArticle_IsStillTheReservedWord()
    {
        var m = Refusal("Define the range as 1.");
        Assert.Contains("'range' is a word Cufet has taken", m);
    }

    [Fact]
    public void AFunctionParameterWithNoName_SaysTheNameIsMissing()
    {
        var m = Refusal("""
            Bind number to hof, given (the number function given (the number)):
                Return 1.
            Done.
            """);
        Assert.Contains("a name is missing before 'given'", m);
        Assert.DoesNotContain("'given' is a word Cufet has taken", m);
    }

    [Fact]
    public void AJudgeArmWithAHole_SaysAValueArmIsWrittenOutInFull()
    {
        var m = Refusal("""
            Define x as "hi".
            Judge x, where it is:
                "{x}", state 1.
                Otherwise, state 2.
            Done.
            """);
        Assert.Contains("cannot have a '{…}' hole", m);
        Assert.DoesNotContain("expected a type", m);
    }

    [Fact]
    public void AValueInAnObjectBody_SaysItIsAField_NotAType()
    {
        var m = Refusal("""
            Define object box with (the number size):
                Define y as 2.
            Done.
            """);
        Assert.Contains("A value the object keeps is a field", m);
        Assert.DoesNotContain("declare a type", m);
    }

    [Fact]
    public void AnObjectNamedForABook_AdvisesThePullThatWorks()
    {
        var m = Refusal("Define object math with (the text word).");
        Assert.Contains("'Pull a book on math.'", m);
        Assert.DoesNotContain("'Pull math.'", m);
    }

    [Theory]
    [InlineData("State \"one\ntwo\"\nState 3.", "Line 2, column 4: this line needs a period at the end. Cufet read on into line 3")]
    [InlineData("State \"one\ntwo\"", "Line 2, column 4: this line needs a period at the end. The file ended")]
    [InlineData("State <<one\ntwo>>\nState 3.", "Line 2, column 5: this line needs a period at the end.")]
    [InlineData("If \"a\nb\" is \"c\"\n    State 1.\nDone.", "Line 2, column 7: this line needs a colon at the end")]
    [InlineData("If true:\n    State \"a\nb\"\nDone.", "Line 3, column 2: this line needs a period at the end.")]
    public void TextAcrossLines_IsMissingItsPeriodOrColonWhereItEnds(string source, string expected)
    {
        Assert.Contains(expected, Refusal(source));
    }

    [Fact]
    public void TextAcrossLines_FollowedOnItsLastLine_IsNotCalledALineEnd()
    {
        var m = Refusal("State \"one\ntwo\" State 3.");
        Assert.DoesNotContain("needs a period", m);
    }

    [Theory]
    [InlineData("Define hops as 1.\nHops is 2.", "'is' asks a question")]
    [InlineData("Define hops as 1.\nHops = 2.", "'=' compares")]
    [InlineData("Define hops as 1.\nHops is 2.5.", "'is' asks a question")]
    public void ACapitalNameChangedWithTheWordThatAsks_IsToldBoth(string source, string asking)
    {
        var m = Refusal(source);
        Assert.Contains("names start with a lowercase letter, and " + asking, m);
        Assert.Contains("write 'hops becomes …'", m);
    }

    [Fact]
    public void ACapitalNameAskedAboutBeforeAComma_IsLeftToItsOwnMessage()
    {
        // A forgotten `If`: `becomes` would be the wrong advice.
        var m = Refusal("Define hops as 1.\nHops is 2, state \"two\".");
        Assert.DoesNotContain("becomes", m);
    }

    [Fact]
    public void ARunStageAmongFunctionStages_SaysAPipeCannotMixThem()
    {
        var m = Refusal("""
            Bind void to dbl:
                For each n from the input:
                    State n.
                Done.
            Done.
            run "ls" | dbl.
            """);
        Assert.Contains("a pipe is all function stages or all 'run' stages", m);
        Assert.DoesNotContain("must be a function", m);
    }
}
