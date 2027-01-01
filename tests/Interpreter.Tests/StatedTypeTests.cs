using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// A type said in front of a name: where the name is made or changed, and nowhere else (the user, 2027-01-01).
/// </summary>
/// <remarks>
/// ★ It may be said and never has to be, and it is held to the type the name has. Anywhere else the same
/// words already mean something, `(the text x)` in a record is a part named `text`, so Cufet says to
/// write the name alone.
/// </remarks>
public class StatedTypeTests
{
    private static Program Parse(string source) => new Parser(new CufetLexer(source).Tokenize()).Parse();

    private static string Run(string source)
    {
        var program = Parse(source);
        program = new TypeChecker().Check(program);
        var output = new StringWriter();
        new Interpreter(output).Execute(program);
        return output.ToString().ReplaceLineEndings("\n").TrimEnd('\n');
    }

    [Theory]
    [InlineData("Define total as 0.\nThe number total becomes 5.\nState total.", "5")]
    [InlineData("Define total as 0.\nDefine scores as a series with (92, 85).\nFor each number score in scores, repeat:\n    The number total becomes total + score.\nDone.\nState total.", "177")]
    [InlineData("Define the text fixed as \"\".\nFor each text half in \"Do not feed the rabbits.\" split by \"not \", repeat:\n    The text fixed becomes fixed joined to half.\nDone.\nState fixed.", "Do feed the rabbits.")]
    [InlineData("Define scores as a series with (1, 2).\nThe series of numbers scores becomes a series with (3, 4).\nState scores.", "(3, 4)")]
    [InlineData("Define object cat with (the number age).\nDefine tom as a new cat { the age 3 }.\nThe cat tom becomes a new cat { the age 9 }.\nState tom's age.", "9")]
    [InlineData("Define object cat with (the number age).\nDefine tom as a new cat { the age 3 }.\nDefine cats as a series with (tom).\nFor each cat one-cat in cats, state one-cat's age.", "3")]
    [InlineData("Define the (number or text) answer as 12.\nThe (number or text) answer becomes \"far\".\nState answer.", "far")]
    [InlineData("Define answers as a series of (number or text) with (1, \"a\").\nFor each (number or text) answer in answers, state answer.", "1\na")]
    [InlineData("Define the voidable text note as void.\nThe voidable text note becomes \"hi\".\nState note but void is \"none\".", "hi")]
    [InlineData("Define total as 1.\nIncrement the number total by 4.\nDecrement the number total by 2.\nState total.", "3")]
    [InlineData("Define ready as 1 is 1.\nIf ready, the fact ready becomes 1 is 2.\nState ready.", "false")]
    [InlineData("Pull a book on collections.\n    Define letters as a chase.\n    Insert \"ab\" into letters.\n    For each text letter in letters, state letter.\nDone.", "a\nb")]
    [InlineData("Pull a book on collections.\n    Define kinds as a set of text.\n    Insert \"x\" into kinds.\n    For each text kind in kinds, state kind.\nDone.", "x")]
    [InlineData("Define text as \"a\".\nThe text becomes \"b\".\nState text.\nFor each text in a series with (\"c\"), state text.", "b\nc")]
    [InlineData("Define object stack of element with (the series of element items):\n    Bind void to show-all:\n        For each element one-item in one's items, state \"item\".\n    Done.\nDone.\nDefine s as a new stack of number { the items a series with (1, 2) }.\nCast show-all on (s).", "item\nitem")]
    [InlineData("Define object stack of element with (the series of element items).\nBind element to first-of, given (the stack of element s):\n    For each element one-item in s's items, return one-item.\n    Return item 1 of s's items.\nDone.\nDefine s as a new stack of number { the items a series with (1, 2) }.\nState cast first-of on (s).", "1")]
    [InlineData("Define shorthand amount as (number or text).\nDefine the amount x as 1.\nThe amount x becomes \"two\".\nState x.", "two")]
    [InlineData("Bind number to first-of, given (the series of number xs):\n    For each number item in xs, return item.\n    Return 0.\nDone.\nState cast first-of on (a series with (7, 8)).", "7")]
    public void WhereANameIsMadeOrChanged_ItsTypeMayBeSaid(string source, string printed) => Assert.Equal(printed, Run(source));

    [Theory]
    [InlineData("Define total as 0.\nThe text total becomes 5.", "'total' is a number, not a text", "change 'total' as 'the text total'")]
    [InlineData("Define total as 0.\nIncrement the text total by 5.", "'total' is a number, not a text", "change 'total' as 'the text total'")]
    [InlineData("Define scores as a series with (1, 2).\nFor each text score in scores, state score.", "each thing in scores is a number, not a text", "go through it as 'the text score'")]
    [InlineData("Define the (number or text) answer as 12.\nThe number answer becomes 3.", "'answer' is a (number or text), not a number", "Say the type it has, 'the (number or text) answer', or only 'answer'.")]
    [InlineData("Define ages as a map with (\"tom\" : 3).\nFor each number age in ages, state \"x\".", "each thing in ages is a mapping, not a number", "A mapping has no type you can say. Write only 'age'.")]
    [InlineData("Define total as 0.\nThe big total becomes 5.", "there's no type called 'big'", "'big-total'")]
    [InlineData("Define scores as a series with (1, 2).\nFor each big score in scores, state score.", "there's no type called 'big'", "'big-score'")]
    public void TheTypeSaid_HasToBeTheOneItHas(string source, string said, string advice)
    {
        var refusal = Assert.ThrowsAny<Exception>(() => Run(source)).Message;
        Assert.Contains(said, refusal);
        Assert.Contains(advice, refusal);
        Assert.Contains("line 2", refusal);
    }

    [Theory]
    [InlineData("State the number total.", "number", "total", 7)]
    [InlineData("State 1 + the number total.", "number", "total", 11)]
    [InlineData("State \"{the number total}\".", "number", "total", 9)]
    [InlineData("State the text t.", "text", "t", 7)]
    [InlineData("State the series scores.", "series", "scores", 7)]
    [InlineData("State the series of numbers scores.", "series of numbers", "scores", 7)]
    [InlineData("If the number total is 1, state \"y\".", "number", "total", 4)]
    [InlineData("Insert the number total into scores.", "number", "total", 8)]
    [InlineData("Insert 3 into the series scores.", "series", "scores", 15)]
    [InlineData("For each n in the series of numbers scores, state n.", "series of numbers", "scores", 15)]
    [InlineData("State cast twice on (the number total).", "number", "total", 22)]
    [InlineData("State the first of the series scores.", "series", "scores", 20)]
    [InlineData("State the fact ready.", "fact", "ready", 7)]
    public void AnywhereElse_CufetSaysToWriteTheNameAlone(string source, string kind, string name, int column)
    {
        var refusal = Assert.Throws<ParseException>(() => Parse(source)).Message;
        Assert.StartsWith($"Line 1, column {column}: 'the {kind} {name}' says what kind '{name}' is, and that goes only where the name itself "
                        + $"is made or changed. Here, write '{name}'.", refusal);
        Assert.Equal(kind == "number", refusal.EndsWith($"To count what is in it, write 'the number of {name}'."));
    }

    [Fact]
    public void AKindTheProgramDefines_CountsAsOne()
    {
        var refusal = Assert.Throws<ParseException>(() => Parse("Define object cat with (the number age).\nDefine tom as a new cat { the age 3 }.\nState the cat tom.")).Message;
        Assert.Contains("'the cat tom' says what kind 'tom' is", refusal);
        // And a word that is no type is a name with a space in it, as it was.
        Assert.Contains("'big total' is two names side by side", Assert.Throws<ParseException>(() => Parse("State the big total.")).Message);
    }

    // What these say was true before, and is of something else.
    [Theory]
    [InlineData("State a seris with (1, 2).", "expected '.', but found the word 'with'")]
    [InlineData("State a series wih (1, 2).", "expected '.', but found the name 'wih'")]
    [InlineData("Bind number add-up, given (the number n):\n    Return n.\nDone.", "expected 'to', but found the name 'add-up'")]
    [InlineData("Define total as 1.\nThe total becoms 2.", "two names side by side")]
    // With the type and the name read, the rest of the line gets what it gets without a type.
    [InlineData("For each number n xs, state n.", "expected 'in', but found the name 'xs'")]
    [InlineData("For each number n of xs, state n.", "expected 'in', but found the word 'of'")]
    [InlineData("For each (number or text) n of xs, state n.", "expected 'in', but found the word 'of'")]
    [InlineData("For each number in xs, state number.", "'number' is a word Cufet has taken")]
    [InlineData("Increment the number total 5.", "expected 'by', but found the number 5")]
    [InlineData("The number total is 5.", "write 'becomes' instead of 'is'")]
    [InlineData("The text note is \"x\".", "write 'becomes' instead of 'is'")]
    [InlineData("The text note as \"x\".", "write 'becomes' instead of 'as'")]
    [InlineData("The number total = 5.", "'=' is comparison, not assignment")]
    [InlineData("The number total become 5.", "'total become' is two names side by side")]
    [InlineData("The number big total becomes 5.", "'big total' is two names side by side")]
    [InlineData("The number tom's age becomes 5.", "Here, write 'tom'.")]
    [InlineData("The number row of r becomes 5.", "Here, write 'row'.")]
    [InlineData("The text name of r becomes \"x\".", "Here, write 'name'.")]
    [InlineData("The text tom's name becomes \"x\".", "Here, write 'tom'.")]
    [InlineData("Increment the number tom's age by 1.", "Here, write 'tom'.")]
    public void AnotherSlip_KeepsItsOwnMessage(string source, string said) =>
        Assert.Contains(said, Assert.Throws<ParseException>(() => Parse(source)).Message);

    // A part or a parameter may be NAMED like a kind, and then these words are no type at all.
    [Theory]
    [InlineData("Define x as \"a\".\nDefine r as a record with (the text x).\nState the text of r.", "a")]
    [InlineData("Define object cat with (the number age).\nDefine tom as a new cat { the age 3 }.\nDefine r as a record with (the cat tom).\nDefine c as the cat of r.\nState c's age.", "3")]
    [InlineData("Define x as 4.\nBind number to twice, given (the number n), n * 2.\nState cast twice on (the n x).", "8")]
    public void InParentheses_TheSameWordsNameAPart(string source, string printed) => Assert.Equal(printed, Run(source));
}
