using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

// A name followed by `(` or `of` where a statement should have ended.
//
// ⚠ All three answered `expected '.', got LParen "("` or `got Of "of"` — a token type named at a
// beginner. Found by writing the tutorial's lesson on functions: `area of (4, 5)` is the natural
// guess straight after `math's square-root of (16)`, and `area(4, 5)` is what every other language
// taught. What follows `of` tells the two `of` mistakes apart.
public class CallShapeErrorTests
{
    private static ParseException ParseFails(string source)
    {
        var tokens = new CufetLexer(source).Tokenize();
        return Assert.Throws<ParseException>(() => new Parser(tokens).Parse());
    }

    private const string Area =
        "Bind number to area, given (the number width, the number depth):\n"
      + "    Return width * depth.\nDone.\n";

    // Played by the user, 2027-01-01: `given` was missing, and Cufet "expected an instruction". Each kind of
    // function failed in a way of its own, and none of them said `given`.
    [Theory]
    [InlineData("Bind void to hop, (the number total):\n    State total.\nDone.", 19)]
    [InlineData("Bind void to hop (the number total):\n    State total.\nDone.", 18)]
    [InlineData("Bind text to hop, (the number total):\n    Return \"a\".\nDone.", 19)]
    [InlineData("Bind number to hop, (the series of numbers days):\n    Return 1.\nDone.", 21)]
    [InlineData("Bind number to hop, (the number total), total * 2.", 21)]
    [InlineData("Bind void to hop, (the number total), state total.", 19)]
    [InlineData("Bind void to hop, (the number total, the void function next given (the number)):\n    State total.\nDone.", 19)]
    [InlineData("Bind void to hop, with (the number total):\n    State total.\nDone.", 24)]
    [InlineData("Bind void to hop, givn (the number total):\n    State total.\nDone.", 24)]
    [InlineData("Bind void to hop on (the number total):\n    State total.\nDone.", 21)]
    [InlineData("Bind void to hop, ():\n    State 1.\nDone.", 19)]
    public void AParameterListWithNoGiven_SaysGivenIsMissing(string source, int column)
    {
        Assert.Equal($"Line 1, column {column}: 'given' is missing before '(': 'hop, given (…)'.", ParseFails(source).Message);
    }

    [Theory]
    [InlineData("Define object carrot with (the number size):\n    Bind void to hop, (the number by):\n        One's size becomes one's size + by.\n    Done.\nDone.", 2)]
    [InlineData("Define object carrot with (the number size).\nBind void to hop unto carrot, (the number by):\n    One's size becomes one's size + by.\nDone.", 2)]
    [InlineData("Define object carrot with (the number size).\nBind making a carrot to hop, (the number size):\n    Return a new carrot { the size size }.\nDone.", 2)]
    public void AMethodAndAMakerWithNoGiven_SayItToo(string source, int line)
    {
        var said = ParseFails(source).Message;
        Assert.StartsWith($"Line {line}, column ", said);
        Assert.EndsWith("'given' is missing before '(': 'hop, given (…)'.", said);
    }

    [Theory]
    [InlineData("Bind number to half, (10 / 2).")]
    [InlineData("Bind number to half, (10 / 2) * 3.")]
    [InlineData("Bind number to half, ((10 / 2) + (3 * 4)).")]
    [InlineData("Bind text to size, (\"big\") when 3 is greater than 2, otherwise \"small\".")]
    [InlineData("Bind void to check, if (3 is 3), state \"yes\".")]
    [InlineData("Bind void to check, if (3 is 3):\n    State \"yes\".\nDone.")]
    [InlineData("Bind number to half, given (the number n), (n / 2).")]
    public void AnInlineBodyThatOpensWithABracket_IsNoParameterList(string source)
    {
        new Parser(new CufetLexer(source).Tokenize()).Parse();
    }

    [Fact]
    public void BracketsAfterAName_SayHowToCall()
    {
        var ex = ParseFails(Area + "State area(4, 5).");
        Assert.Contains("'area(' looks like a call", ex.Message);
        Assert.Contains("'cast area on (…)'", ex.Message);
        Assert.DoesNotContain("found the mark '('", ex.Message);
    }

    [Fact]
    public void OfWithBrackets_SaysThatIsTheBookForm()
    {
        var ex = ParseFails(Area + "State area of (4, 5).");
        Assert.Contains("is how a BOOK's member is called", ex.Message);
        Assert.Contains("'cast area on (…)'", ex.Message);
        Assert.DoesNotContain("found the word 'of'", ex.Message);
    }

    [Fact]
    public void OfWithAName_SaysAFieldNeedsThe()
    {
        var ex = ParseFails(
            "Define hopper as a record with (the name \"Hopper\", the carrots 12).\n"
          + "State carrots of hopper.");
        Assert.Contains("reading a field needs 'the' in front: 'the carrots of …'", ex.Message);
    }

    // ⚠ In a hole, the same slips were refused with "expected 'interpolholeclose'": the token's own
    // name. Found writing the tutorial's records lesson (2026-12-23). A hole ends where a statement
    // would, so they get the same words.
    [Fact]
    public void OfWithAName_InAHole_SaysAFieldNeedsThe()
    {
        var ex = ParseFails(
            "Define plan as a record with (the row 3, the hops 12).\n"
          + "State \"Row {row of plan}.\".");
        Assert.Contains("reading a field needs 'the' in front: 'the row of …'", ex.Message);
        Assert.DoesNotContain("interpol", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BracketsAfterAName_InAHole_SayHowToCall()
    {
        var ex = ParseFails(Area + "State \"It is {area(4, 5)}.\".");
        Assert.Contains("'area(' looks like a call", ex.Message);
    }

    [Fact]
    public void AnythingElseInAHole_NamesTheClosingBrace()
    {
        var ex = ParseFails("State \"{1 2}\".");
        Assert.Contains("expected '}'", ex.Message);
        Assert.DoesNotContain("interpol", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AnUnrelatedMissingDot_KeepsItsOwnWords()
    {
        // Only the three shapes are reworded; a plain missing '.' still says so.
        var ex = ParseFails("State 1 2.");
        Assert.Contains("expected '.'", ex.Message);
    }
}
