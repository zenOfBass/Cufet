using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

// What a writer reaches for because the rest of the language reads that way (2026-12-27): `'s` on a
// record, `cast` without brackets — and, for what stays refused, a whole value in a hole among it, the
// line to write. Found by the people and the play-testers who wrote the tutorial's programs.
//
// ★ A refusal that names a line to write is held to it: the line is TYPED IN and run.
public class WrittenAsItReadsTests
{
    private static string Run(string source)
    {
        var output = new StringWriter();
        var program = new Parser(new CufetLexer(source).Tokenize()).Parse();
        // ⚠ What Check RETURNS is run: the checker prepends the prelude and splices lowerings.
        new Interpreter(output).Execute(new TypeChecker().Check(program));
        return output.ToString().Replace("\r\n", "\n").TrimEnd('\n');
    }

    private static string Refusal(string source)
    {
        try { Run(source); }
        catch (Exception ex) when (ex is ParseException or TypeException) { return ex.Message; }
        throw new Xunit.Sdk.XunitException($"nothing refused: {source}");
    }

    private const string Plan = "Define plan as a record with (the row 3, the who \"Grace\").\n";
    private const string Dig =
        "Bind number or failure to dig, given (the text spot):\n    If spot is \"wall\", return a failure \"stones\".\n    Return 20.\nDone.\n";

    private static string Caught(string line) =>
        $"{Dig}Try to:\n    State cast dig on (\"wall\").\nDone.\nIn case of failure:\n    {line}\nDone.";

    // ── `'s`, on anything with named fields ─────────────────────────────────

    [Fact]
    public void ARecordsField_IsReadAndSetWithApostropheS() =>
        Assert.Equal("3\nGrace!\n7\nrecord(row: 7, who: Grace)", Run(Plan
            + "State plan's row.\nState plan's who joined to \"!\".\nplan's row becomes 5.\nIncrement plan's row by 2.\n"
            + "State plan's row.\nState plan."));

    [Fact]
    public void ARecordStaysACopy_WhenSetWithApostropheS() =>
        Assert.Equal("3\n9", Run(Plan + "Define other as plan.\nother's row becomes 9.\nState plan's row.\nState other's row."));

    /// <summary>`the first of r` is a position; a field NAMED `first` had no way to be read.</summary>
    [Fact]
    public void AFieldNamedFirst_IsReadWithApostropheS() =>
        Assert.Equal("7\n1", Run("Define r as a record with (1, the first 7).\nState r's first.\nState the first of r."));

    [Fact]
    public void AFieldOfAField_AndOfAnItem_AreReadWithApostropheS() =>
        Assert.Equal("4\n2", Run(
            "Define r as a record with (the inner a record with (the deep 4)).\nState r's inner's deep.\n"
          + "Define rs as a series with (a record with (the n 1), a record with (the n 2)).\nState (item 2 of rs)'s n."));

    [Theory]
    [InlineData("State the failure's message.", "stones")]
    [InlineData("State the failure's category but void is \"none\".", "none")]
    public void AFailuresFields_AreReadWithApostropheS(string line, string prints) => Assert.Equal(prints, Run(Caught(line)));

    [Fact]
    public void AnExceptionsMessage_IsReadWithApostropheS() =>
        Assert.NotEqual("", Run("Try to:\n    State 1 / 0.\nDone.\nIn case of exception:\n    State the exception's message.\n    Suppress the exception.\nDone."));

    [Fact]
    public void APairsKeyAndValue_AreReadWithApostropheS() =>
        Assert.Equal("a\n1", Run("Define m as a map with (\"a\": 1).\nFor each pair in m, repeat:\n    State pair's key.\n    State pair's value.\nDone."));

    [Fact]
    public void AFieldThatIsNotThere_IsRefusedAlikeByBothForms()
    {
        Assert.Contains("this record has no field named 'rows'", Refusal(Plan + "State plan's rows."));
        Assert.Contains("Did you mean 'row'?", Refusal(Plan + "State plan's rows."));
        Assert.Contains("field 'row' holds a number, not a text", Refusal(Plan + "plan's row becomes \"x\"."));
    }

    [Theory]
    [InlineData("Define w as \"abc\".\n", "State w's length.", "the length of w", "3")]
    [InlineData("Define m as a map with (\"a\": 1).\n", "State m's size.", "the size of m", "1")]
    [InlineData("Define s as a series with (4, 5).\n", "State s's length.", "the number of s", "2")]
    [InlineData("Define s as a series with (4, 5).\n", "State s's last.", "the last of s", "5")]
    public void WhatTheOfMeasures_IsNoField_AndTheRefusalSaysWhatToWrite(string defined, string use, string write, string prints)
    {
        Assert.Contains($"Write '{write}'.", Refusal(defined + use));
        Assert.Equal(prints, Run($"{defined}State {write}."));
    }

    [Fact]
    public void CastingAField_SaysItIsNoMethod()
    {
        Assert.Contains("'row' is a number, not a method", Refusal(Plan + "State cast plan's row on (3)."));
        const string held = "Define f as a record with (the go a function given (the number n): Return n + 1. Done).\n";
        Assert.Contains("Read the field and call what it holds: 'cast the go of f on (…)'.", Refusal(held + "State cast f's go on (3)."));
        Assert.Equal("4", Run(held + "State cast the go of f on (3)."));
    }

    // ── `cast` without brackets ─────────────────────────────────────────────

    [Fact]
    public void AMethod_IsCastOnOneThingWithoutBrackets() =>
        Assert.Equal("6\n7", Run(
            "Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\n"
          + "Pull hopper.\n    State cast hopper's tug on 3.\n    State cast hopper's tug on 3 + 1.\nDone."));

    // ── A whole value in a hole ─────────────────────────────────────────────

    // `State` prints them; a text can't be made of one. It nearly always forgot the field.
    [Theory]
    [InlineData("Define v as a record with (the plans a series of (number or text), the row 3).\n", "{v's row}", "3")]
    [InlineData("Define v as a record with (the row 3, the who \"Grace\").\n", "{v's row}", "3")]
    [InlineData("Define object carrot with (the number size).\nDefine v as a new carrot { the size 9 }.\n", "{v's size}", "9")]
    [InlineData("Define object root with (the number size).\nDefine object carrot with (the series of root kin) and as a root.\nDefine v as a new carrot { the size 9, the kin a series of root }.\n", "{v's size}", "9")]
    public void AHoleTakesAField_NotTheWholeValue(string defined, string shown, string prints)
    {
        var refused = Refusal(defined + "State \"<{v}>\".");
        Assert.Contains(" can't go in a hole", refused);
        Assert.Contains($" has no text of its own. Use one of its fields: '{shown}'.", refused);
        Assert.DoesNotContain("converted to text", refused);
        Assert.Equal($"<{prints}>", Run(defined + $"State \"<{shown}>\"."));
    }

    [Theory]
    [InlineData("Define v as a map with (\"a\": 1, \"b\": 2).\n")]
    [InlineData("Define v as a record with (1, 2).\n")]
    [InlineData("Define object carrot with (the number size).\nDefine v as a series with (a new carrot { the size 9 }).\n")]
    [InlineData("Define object carrot with module:\n    Bind number to bite, 1.\nDone.\nDefine v as a new carrot { }.\n")]
    public void WithNoFieldToGive_TheAdviceIsState(string defined)
    {
        Assert.Contains("It has no text of its own, but 'State' prints it: 'State v.'", Refusal(defined + "State \"<{v}>\"."));
        Assert.Contains("It has no text of its own, but 'State' prints it: 'State v.'", Refusal(defined + "State v converted to text."));
        Assert.NotEqual("", Run(defined + "State v."));
    }

    [Fact]
    public void ASetAndAMatrixInAHole_AreRefusedToo()
    {
        const string defined = "Pull a book on collections.\n    Define m as a matrix with ((1, 2), (3, 4)).\n    Define s as a set of number with (3, 1, 3).\n    ";
        Assert.Contains("'State m.'", Refusal(defined + "State \"{m}\".\nDone."));
        Assert.Contains("'State s.'", Refusal(defined + "State \"{s}\".\nDone."));
    }

    [Fact]
    public void AFailureInAHole_IsRefused_AndItsMessageIsNot()
    {
        var refused = Refusal(Caught("State \"It said {the failure}.\"."));
        Assert.Contains("a failure can't go in a hole", refused);
        Assert.Contains("Use its message, which is text: '{the message of the failure}'.", refused);
        Assert.DoesNotContain("converted to text", refused);
        Assert.Equal("It said stones.", Run(Caught("State \"It said {the message of the failure}.\".")));
    }

    // ── Comparisons in words Cufet doesn't use ──────────────────────────────

    [Theory]
    [InlineData("is at least 2", "is 2 or more")]
    [InlineData("is at most 2", "is 2 or less")]
    [InlineData("is more than 2", "is greater than 2")]
    [InlineData("is fewer than 2", "is less than 2")]
    [InlineData("is bigger than 2", "is greater than 2")]
    [InlineData("is 2 or greater", "is 2 or more")]
    [InlineData("is 2 or higher", "is 2 or more")]
    [InlineData("is 2 or fewer", "is 2 or less")]
    [InlineData("is greater than or equal to 2", "is 2 or more")]
    [InlineData("is less than or equal to 2", "is 2 or less")]
    [InlineData("is no more than 2", "is 2 or less")]
    [InlineData("is no less than 2", "is 2 or more")]
    [InlineData("is equal to 2", "is 2")]
    [InlineData("is not at least 2", "is less than 2")]
    [InlineData("is not more than 2", "is 2 or less")]
    [InlineData("is not greater than or equal to 2", "is less than 2")]
    public void AnotherWayToCompare_IsRefusedWithTheLineToWrite(string said, string write)
    {
        string With(string test, int hops) =>
            $"Define hops as {hops}.\nIf hops {test}, state \"yes\". Otherwise, state \"no\".";
        foreach (int hops in new[] { 1, 2, 3 })
        {
            Assert.Contains($"Write '{write}'.", Refusal(With(said, hops)));
            Run(With(write, hops));   // the line it offers is one Cufet takes
        }
    }

    [Fact]
    public void AValueTooLongToShow_IsLeftOut() =>
        Assert.Contains("Write 'is … or more'.", Refusal("Define hops as 3.\nIf hops is at least hops + 1, state \"yes\"."));

    /// <summary>None of the words is reserved: a program's own names go on meaning what they did.</summary>
    [Fact]
    public void TheWordsAreStillNames() =>
        Assert.Equal("a\nb", Run("Define at as 3.\nDefine no as 3.\nDefine fewer as true.\nIf at is no, state \"a\".\nIf at is 2 or fewer, state \"b\"."));

    // ── The two stand-ins ───────────────────────────────────────────────────

    [Fact]
    public void EachStandIn_SaysHowItIsWritten()
    {
        const string garden = "Define garden as a map with (\"wall\": 3).\n";
        Assert.Contains("'but void is 0'", Refusal(garden + "State the entry for \"gate\" in garden but void 0."));
        Assert.Equal("0", Run(garden + "State the entry for \"gate\" in garden but void is 0."));
        Assert.Contains("'but on failure 0'", Refusal(Dig + "State cast dig on (\"wall\") but on failure is 0."));
        Assert.Equal("0", Run(Dig + "State cast dig on (\"wall\") but on failure 0."));
    }

    // ── Two pulls on one line ───────────────────────────────────────────────

    [Theory]
    [InlineData("Pull a rabbit as anna, and a rabbit as ben.\n    State 1.\nDone.", "'Pull a rabbit as anna.', then 'Pull a rabbit as ben.' on the next line, each with a 'Done.' of its own.")]
    [InlineData("Pull hopper, and grace.\n    State 1.\nDone.", "'Pull hopper.', then 'Pull grace.' on the next line")]
    [InlineData("Pull hopper as h and grace as g.\n    State 1.\nDone.", "'Pull hopper as h.', then 'Pull grace as g.' on the next line")]
    [InlineData("Pull a book on math, and chance.\n    State 1.\nDone.", "write 'books': 'Pull books on math, and chance.'")]
    [InlineData("Pull a book on math, and a rabbit.\n    State 1.\nDone.", "'Pull a book on math.', then 'Pull a rabbit.' on the next line")]
    public void ASecondPullOnALine_IsRefusedWithTheLinesToWrite(string source, string write) =>
        Assert.Contains(write, Refusal(source));

    // ── What a failure's refusals say ───────────────────────────────────────

    [Theory]
    [InlineData("State cast dig on (\"wall\").")]
    [InlineData("State cast dig on (\"wall\") or pass the failure off.")]
    [InlineData("State cast dig on (\"wall\") but on failure \"x\".")]
    [InlineData("State 3 but on failure 0.")]
    [InlineData("Cast dig on (\"wall\").")]
    [InlineData("Bind number to try-it:\n    Return cast dig on (\"wall\") or pass the failure off.\nDone.\nState cast try-it.")]
    [InlineData("Bind number or failure to try-it:\n    Return 3 or pass the failure off.\nDone.")]
    [InlineData("Bind number or failure to try-it:\n    Return cast dig on (\"wall\").\nDone.")]
    public void AFailuresRefusals_UseNoWordTheLessonsNeverTaught(string line)
    {
        var refused = Refusal(Dig + line);
        Assert.DoesNotContain("propagat", refused);
        Assert.DoesNotContain("fallible", refused);
        Assert.DoesNotContain("T or failure", refused);
    }

    /// <summary>Passing it off is offered only where there is a caller that takes it.</summary>
    [Fact]
    public void PassingAFailureOff_IsOfferedOnlyWhereItWorks()
    {
        Assert.DoesNotContain("or pass the failure off", Refusal(Dig + "State cast dig on (\"wall\")."));
        Assert.Contains("or pass the failure off", Refusal(Dig + "Bind number or failure to try-it:\n    Return cast dig on (\"wall\").\nDone."));
    }

    [Theory]
    [InlineData("State the failure.", "there is no failure here to speak of", "'In case of failure:'")]
    [InlineData("State the message of the exception.", "there is no exception here to speak of", "'In case of exception:'")]
    public void TheFailure_WhereNoneWasCaught_IsNotToldToDefineIt(string line, string says, string where)
    {
        var refused = Refusal(line);
        Assert.Contains(says, refused);
        Assert.Contains(where, refused);
        Assert.DoesNotContain("Define", refused);
    }
}
