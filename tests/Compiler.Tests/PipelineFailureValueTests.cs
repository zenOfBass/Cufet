using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>A failure as a value: held in a variable, kept in other values, and carried out of a rabbit.</summary>
/// <remarks>
/// ★ Before 2026-12-28 the docs showed `Define err as a failure "…".` and the compiler refused it: a
/// failure could be made only where a function returned one. Its message and its category are texts,
/// so it is copied where a text is: the programs that carry one past its rabbit read freed memory
/// without that.
/// </remarks>
public class PipelineFailureValueTests : PipelineTestBase
{
    private static void AssertBoth(string expected, string source)
    {
        Assert.Equal(expected, Interpret(source).Replace("\n", "|"));
        Assert.Equal(expected, Compile(source).Replace("\n", "|"));
        if (OperatingSystem.IsLinux()) Assert.Equal(expected, CompileSanitized(source).Replace("\n", "|"));
    }

    [Fact]
    public void AFailure_IsHeldAndReadAndPrinted() =>
        AssertBoth("<failure>|not found|void|busy 2 of 3|line|<failure>|loose", """
            Define plain as a failure "not found".
            State plain.
            State the message of plain.
            State the category of plain.
            The plain becomes a failure "busy {1 + 1} of 3" of category "line".
            State plain's message.
            State the category of plain but void is "-".
            State a failure "x".
            State the message of (a failure "loose").
            """);

    /// <remarks>★ A task's type is read off its returns, and one holding a failure said "you declared
    /// that this gives back a failure" of a task that declared nothing (2026-12-30).</remarks>
    [Fact]
    public void ReturnedFromAVariable_ItFailsTheTask_WhicheverReturnComesFirst() =>
        AssertBoth("failed|fine|0", """
            Pull a rabbit.
                Have rabbit start a task as job:
                    Define why as a failure "stones".
                    If 1 is 2, return "fine".
                    Return why.
                Done.
                State the awaited result of job but on failure "failed".
                Have rabbit start a task as other:
                    Define why as a failure "stones".
                    If 1 is 2, return why.
                    Return "fine".
                Done.
                State the awaited result of other but on failure "failed".
                Have rabbit start a task as third:
                    Judge 3, where it is:
                        3, return a failure "three".
                        Otherwise, return 4.
                    Done.
                Done.
                State the awaited result of third but on failure 0.
            Done.
            """);

    [Fact]
    public void ReturnedFromAVariable_ItFailsTheOperator() =>
        AssertBoth("12|0", """
            Define object rope with (the number feet).
            Bind overloading +, given (the lhs is a rope, the rhs is a rope):
                Define why as a failure "too long".
                If lhs's feet is greater than 5, return why.
                Return lhs's feet + rhs's feet.
            Done.
            Define a-rope as a new rope { the feet 3 }.
            Define b-rope as a new rope { the feet 9 }.
            State a-rope + b-rope but on failure 0.
            State b-rope + a-rope but on failure 0.
            """);

    [Fact]
    public void ReturnedFromAVariable_ItFailsTheCall() =>
        AssertBoth("1|bad 2 (kind)|ok|bad 0 (-)", """
            Bind number or failure to picked, given (the number n):
                Define e as a failure "bad {n}" of category "kind".
                If n is 1, return n.
                Return e.
            Done.
            Bind void or failure to checked, given (the number n):
                Define e as a failure "bad {n}".
                If n is 0, return e.
            Done.
            Try to:
                State cast picked on (1).
                State cast picked on (2).
            Done.
            In case of failure:
                State "{the message of the failure} ({the category of the failure but void is "-"})".
            Done.
            Try to:
                Cast checked on (1).
                State "ok".
                Cast checked on (0).
            Done.
            In case of failure:
                State "{the message of the failure} ({the category of the failure but void is "-"})".
            Done.
            """);

    // Interpreted, the failure itself came back, where the checker had promised a number.
    [Fact]
    public void ButOnFailure_GivesTheStandInForOneHeld() =>
        AssertBoth("6|called|6|passed", """
            Bind text to loud:
                State "called".
                Return "m".
            Done.
            Bind number or failure to handed-on:
                Define e as a failure "passed".
                Return (e or pass the failure off).
            Done.
            Define e as a failure "x".
            State (e but on failure 5) + 1.
            State ((a failure (cast loud)) but on failure 5) + 1.
            Try to:
                State cast handed-on.
            Done.
            In case of failure:
                State the message of the failure.
            Done.
            """);

    [Fact]
    public void TwoAreEqual_WhenTheySayTheSame() =>
        AssertBoth("true|false|false|true|false|true", """
            Define e as a failure "x" of category "k".
            State e is (a failure "x{""}" of category "k").
            State e is (a failure "x" of category "j").
            State e is (a failure "x").
            State (a failure "x") is (a failure "x").
            State (a failure "x") is (a failure "y").
            State (a record with (1, the why e)) is (a record with (1, the why a failure "x" of category "k")).
            """);

    [Fact]
    public void ItsMessageIsWorkedOutBeforeItsCategory() =>
        AssertBoth("m|c|m|m2|c2|0|m3|<failure>", """
            Bind text to say, given (the text t):
                State t.
                Return t.
            Done.
            Bind number or failure to fails:
                Return a failure (cast say on ("m2")) of category (cast say on ("c2")).
            Done.
            Define e as a failure (cast say on ("m")) of category (cast say on ("c")).
            State the message of e.
            State (cast fails but on failure 0).
            State a failure (cast say on ("m3")).
            """);

    [Fact]
    public void OtherValuesHoldIt() =>
        AssertBoth("(<failure>, <failure>)|b1 k|map {a: <failure>}|record(1, why: <failure>)|<failure>|big|<failure>|(1, <failure>, t)", """
            Define all as a series with (a failure "a").
            Insert a failure "b{1}" of category "k" into all.
            State all.
            State "{the message of item 2 of all} {the category of item 2 of all but void is "-"}".
            State a map with ("a": a failure "x").
            State a record with (1, the why a failure "x").
            Define n as 2.
            Define either as (a failure "big") when n is 2, otherwise 3.
            State either.
            If either is a number, state "a number".
            Otherwise, state the message of either.
            Define maybe as (a failure "big") when n is 2, otherwise void.
            State maybe.
            Pull a book on collections.
                State a catalog with (1, a failure "x", "t").
            Done.
            """);

    // ── Past the rabbit it was made in ────────────────────────────────────────

    private const string WrittenOver = """

        Pull a rabbit.
            State "over {1}{2}{3}{4}".
        Done.

        """;

    [Fact]
    public void MadeInARabbit_ItOutlivesIt() =>
        AssertBoth("over 1234|two 2 (k2)|over 1234|three 3 (-)|over 1234|(<failure>, <failure>)|in 5 (c5)", $$"""
            Define kept as a failure "one".
            Pull a rabbit.
                The kept becomes a failure "two {1 + 1}" of category "k{2}".
            Done.{{WrittenOver}}State "{the message of kept} ({the category of kept but void is "-"})".
            Pull a rabbit.
                Define made as a failure "three {1 + 2}".
                The kept becomes made.
            Done.{{WrittenOver}}State "{the message of kept} ({the category of kept but void is "-"})".
            Define all as a series with (a failure "a").
            Pull a rabbit.
                Insert a failure "in {5}" of category "c{5}" into all.
            Done.{{WrittenOver}}State all.
            State "{the message of item 2 of all} ({the category of item 2 of all but void is "-"})".
            """);

    // The checker took a caught failure for one from outside every rabbit, so nothing copied it.
    [Fact]
    public void CaughtInARabbit_ItOutlivesIt() =>
        AssertBoth("over 1234|deep 2 (c2)", $$"""
            Bind number or failure to fails, given (the number n):
                Return a failure "deep {n}" of category "c{n}".
            Done.
            Define kept as a failure "none".
            Pull a rabbit.
                Try to:
                    State cast fails on (2).
                Done.
                In case of failure:
                    The kept becomes the failure.
                Done.
            Done.{{WrittenOver}}State "{the message of kept} ({the category of kept but void is "-"})".
            """);

    [Fact]
    public void AFunctionKeepsTheOneItCaptured() =>
        AssertBoth("held 1 c1|held 2 c2", """
            Bind text function to maker, given (the number n):
                Define e as a failure "held {n}" of category "c{n}".
                Bind text to inner:
                    Return "{the message of e} {the category of e but void is "-"}".
                Done.
                Return inner.
            Done.
            Define first-of as cast maker on (1).
            Define second-of as cast maker on (2).
            State cast first-of.
            State cast second-of.
            """);

    [Fact]
    public void ATaskIsGivenOne_AndGivesOneBack() =>
        AssertBoth("held 1 c|(<failure>, <failure>)|b2|written|held 2|3", """
            Pull a rabbit.
                Define e as a failure "held {1}" of category "c".
                Have rabbit start a task:
                    State "{the message of e} {the category of e but void is "-"}".
                Done.
            Done.
            Pull a rabbit.
                Define all as a series with (a failure "a", a failure "b{2}").
                Have rabbit start a task as t:
                    Return all.
                Done.
                Define back as the awaited result of t.
                State back.
                State the message of item 2 of back.
            Done.
            For each n in a series with (1, 2, 3), repeat:
                Pull a rabbit.
                    Have rabbit start a task as t:
                        Define e as a failure "held {n}".
                        If n is 1, return a failure "written".
                        If n is 2, return e.
                        Return n.
                    Done.
                    Try to:
                        State the awaited result of t.
                    Done.
                    In case of failure:
                        State the message of the failure.
                    Done.
                Done.
            Done.
            """);

    // Built, the held one was taken for the overload's value, and gcc refused the C.
    [Fact]
    public void AnOverloadReturnsOneItHolds() =>
        AssertBoth("7|one|too much 2 (m)", """
            Define object money with (the number n).
            Bind overloading +, given (the lhs is a money, the rhs is a money):
                If lhs's n is 1, return a failure "one".
                Define e as a failure "too much {lhs's n}" of category "m".
                If lhs's n is 2, return e.
                Return a new money { the n lhs's n + rhs's n }.
            Done.
            For each n in a series with (3, 1, 2), repeat:
                Try to:
                    Define sum as (a new money { the n n }) + (a new money { the n 4 }).
                    State sum's n.
                Done.
                In case of failure:
                    Define said as the message of the failure.
                    If the category of the failure is void, state said.
                    Otherwise, state "{said} (m)".
                Done.
            Done.
            """);

    // A function with no name says nowhere that it can fail, so what it gives is the failure itself.
    // Interpreted, it was raised, and nothing in the program could have been asked to handle it.
    [Fact]
    public void AFunctionWithNoName_GivesOneAsItsValue() =>
        AssertBoth("ran 1|ran 2|x2|ran 3|10", """
            Define f as a function given (the number n):
                State "ran {n}".
                Return a failure "x{n}".
            Done.
            Cast f on (1).
            Define e as cast f on (2).
            State the message of e.
            State (cast f on (3) but on failure 9) + 1.
            """);
}
