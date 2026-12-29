using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>A channel as a value: printed, compared, kept in other values, and sent on inside them.</summary>
/// <remarks>
/// ★ Before 2026-12-28 the interpreter printed a channel as its .NET class name and the compiler
/// refused it, so an object with a channel for a field could not be built at all. What makes one
/// safe to keep is that it counts its holders (cufet_chan_hold): each program below that carries a
/// channel past the rabbit or the task that made it read freed memory without that.
/// </remarks>
public class PipelineChannelValueTests : PipelineTestBase
{
    private static void AssertBoth(string expected, string source)
    {
        Assert.Equal(expected, Interpret(source).Replace("\n", "|"));
        Assert.Equal(expected, Compile(source).Replace("\n", "|"));
        if (OperatingSystem.IsLinux()) Assert.Equal(expected, CompileSanitized(source).Replace("\n", "|"));
    }

    // ── Printing and comparing ────────────────────────────────────────────────

    [Fact]
    public void AChannel_PrintsAsOne_WhateverIsInIt() =>
        AssertBoth("<channel>|<channel>", """
            Define c as a channel of number.
            State c.
            Send 1 through c.
            Close c.
            State c.
            """);

    [Fact]
    public void AChannel_PrintsInsideWhateverHoldsIt() =>
        AssertBoth("post(box: <channel>, name: x)|(<channel>, <channel>)|map {a: <channel>}|record(1, box: <channel>)|<channel>|void", """
            Define object post with (the text name, the channel of number box).
            Bind voidable channel of number to found, given (the number n):
                If n is 1, return a channel of number.
                Return void.
            Done.
            Define c as a channel of number.
            State a new post { the name "x", the box c }.
            State a series with (c, c).
            State a map with ("a": c).
            State a record with (1, the box c).
            State cast found on (1).
            State cast found on (2).
            """);

    [Fact]
    public void TheTwoStreams_PrintAsStreams() =>
        AssertBoth("<readable stream of text>|<writable stream of text>|true", """
            State the input.
            State the output.
            Define out as the output.
            State out is the output.
            """);

    [Fact]
    public void AChannel_IsOnlyEverItself() =>
        AssertBoth("true|false|true|false", """
            Define object post with (the channel of number box).
            Define c as a channel of number.
            Define same as c.
            Define other as a channel of number.
            State same is c.
            State other is c.
            Define p as a new post { the box c }.
            Define q as a new post { the box same }.
            Define r as a new post { the box other }.
            State p is q.
            State p is r.
            """);

    // The word alone was printed, and the call that gives the value never made.
    [Fact]
    public void WhatPrintsAsAPlaceholder_IsStillWorkedOut() =>
        AssertBoth("made|<channel>|bound|<function>|no", """
            Bind channel of number to made:
                State "made".
                Return a channel of number.
            Done.
            Bind number function to bound:
                State "bound".
                Bind number to one-more:
                    Return 1.
                Done.
                Return one-more.
            Done.
            Bind channel of number or failure to failing:
                Return a failure "no".
            Done.
            State cast made.
            State cast bound.
            Try to:
                State cast failing.
            Done.
            In case of failure:
                State the message of the failure.
            Done.
            """);

    // ── What it carries is part of its type ───────────────────────────────────

    [Fact]
    public void IsA_AsksWhatTheChannelCarries() =>
        AssertBoth("numbers|words|maybes|plain|true|false", """
            Define c as a channel of number.
            Define all as a series of (channel of number or channel of text or channel of voidable number or text)
                with (c, a channel of text, a channel of voidable number, "plain").
            For each one-of in all, repeat:
                If one-of is a channel of text, state "words".
                Otherwise if one-of is a channel of number, state "numbers".
                Otherwise if one-of is a channel of voidable number, state "maybes".
                Otherwise, state one-of.
            Done.
            State c is a channel of number.
            State c is a channel of text.
            """);

    // ── Used through what holds it ────────────────────────────────────────────

    [Fact]
    public void ATask_SendsThroughAFieldASeriesAndARecord() =>
        AssertBoth("1|void|2|3", """
            Define object post with (the text name, the channel of number box).
            Pull a rabbit.
                Define p as a new post { the name "x", the box a channel of number }.
                Define outs as a series with (a channel of number, a channel of number).
                Define r as a record with (the box the last of outs).
                Have rabbit start a task:
                    Send 1 through p's box.
                    Close p's box.
                    Send 2 through the first of outs.
                    Send 3 through r's box.
                Done.
                State the delivery from p's box.
                State the delivery from p's box.
                State the delivery from the first of outs.
                State the delivery from the last of outs.
            Done.
            """);

    [Fact]
    public void AnAsk_CarriesTheChannelItsAnswerGoesTo() =>
        AssertBoth("42|sum", """
            Define object ask with (the number n, the channel of number back).
            Pull a rabbit.
                Define asks as a channel of ask.
                Define lines as a channel of channel of text.
                Have rabbit start a task:
                    Define got as the delivery from asks.
                    If got is not void, send got's n * 2 through got's back.
                    Define line as the delivery from lines.
                    If line is not void, send "sum" through line.
                Done.
                Define answer as a channel of number.
                Define reply as a channel of text.
                Send a new ask { the n 21, the back answer } through asks.
                Send reply through lines.
                State the delivery from answer.
                State the delivery from reply.
            Done.
            """);

    // ── Kept past the rabbit or the task that made it ─────────────────────────

    [Fact]
    public void SentOutOfItsRabbit_ItLasts() =>
        AssertBoth("4|5|left", """
            Define object post with (the text name, the channel of number box).
            Define posts as a channel of post.
            Define lines as a channel of channel of number.
            Pull a rabbit.
                Define c as a channel of number.
                Define d as a channel of number.
                Send 4 through c.
                Send 5 through d.
                Send a new post { the name "x", the box c } through posts.
                Send d through lines.
                Send d through lines.
            Done.
            Define got as the delivery from posts.
            If got is not void, state the delivery from got's box.
            Define line as the delivery from lines.
            If line is not void, state the delivery from line.
            State "left".
            """);

    [Fact]
    public void ReturnedInsideAValue_ItLasts() =>
        AssertBoth("9|10|6|7", """
            Define object post with (the text name, the channel of number box).
            Bind post to made:
                Pull a rabbit.
                    Define c as a channel of number.
                    Send 9 through c.
                    Return a new post { the name "x", the box c }.
                Done.
            Done.
            Define p as cast made.
            State the delivery from p's box.
            Send 10 through p's box.
            State the delivery from p's box.
            Pull a rabbit.
                Have rabbit start a task as plain:
                    Define c as a channel of number.
                    Send 6 through c.
                    Return c.
                Done.
                Have rabbit start a task as inner:
                    Pull a rabbit.
                        Define c as a channel of number.
                        Send 7 through c.
                        Return a new post { the name "x", the box c }.
                    Done.
                Done.
                Define c as the awaited result of plain.
                State the delivery from c.
                Define q as the awaited result of inner.
                State the delivery from q's box.
            Done.
            """);

    // ── Tasks that make channels and start tasks ──────────────────────────────

    [Fact]
    public void ATask_MakesAChannelOfItsOwn() =>
        AssertBoth("1", """
            Pull a rabbit.
                Have rabbit start a task:
                    Define c as a channel of number.
                    Send 1 through c.
                    State the delivery from c.
                Done.
            Done.
            """);

    // Interpreted, one that nothing waited for never ran; compiled, gcc refused the program.
    [Fact]
    public void TheRabbit_WaitsForTasksItsTasksStarted() =>
        AssertBoth("1|2|3|over", """
            Pull a rabbit.
                Have rabbit start a task:
                    State "1".
                    Have rabbit start a task:
                        State "2".
                        Have rabbit start a task, state "3".
                    Done.
                Done.
            Done.
            State "over".
            """);

    [Fact]
    public void LeftEarly_ItWaitsForThemToo() =>
        AssertBoth("nested|5|nested|caught", """
            Bind number to leaves:
                Pull a rabbit.
                    Have rabbit start a task:
                        Have rabbit start a task, state "nested".
                    Done.
                    Return 5.
                Done.
            Done.
            State cast leaves.
            Define zero as 0.
            Try to:
                Pull a rabbit.
                    Have rabbit start a task:
                        Have rabbit start a task, state "nested".
                    Done.
                    State 1 / zero.
                Done.
            Done.
            In case of exception:
                State "caught".
                Suppress the exception.
            Done.
            """);

    [Fact]
    public void TheirFaults_AreReportedAfterThoseOfTheTasksThatStartedThem()
    {
        const string source = """
            Define zero as 0.
            Pull a rabbit.
                Have rabbit start a task:
                    Have rabbit start a task:
                        State 1 / zero.
                    Done.
                    State 2 / zero.
                Done.
                Have rabbit start a task:
                    Have rabbit start a task:
                        State 3 / zero.
                    Done.
                    State 4 / zero.
                Done.
            Done.
            """;
        const string message = "4 tasks failed.\n  Division by zero on line 7.\n  Division by zero on line 13.\n  Division by zero on line 5.\n  Division by zero on line 11.";
        Assert.Equal(message, Assert.Throws<Cufet.Interpreter.RuntimeException>(() => InterpretRaw(source)).Message);
        Assert.Equal(message, Norm(CompileExpectingStop(source)));
    }

    // The task that made the channel, and the closure around it, ends while the one it started waits.
    [Fact]
    public void AChannelOutlivesTheTaskThatMadeIt() =>
        AssertBoth("1|7|8|9", """
            Define object post with (the text name, the channel of number box).
            Bind void to digs, given (the number seven):
                Pull a rabbit.
                    Define go as a channel of fact.
                    Define out as a channel of number.
                    Have rabbit start a task as first-task:
                        Define mine as a channel of number.
                        Define held as a new post { the name "x", the box a channel of number }.
                        Define caught as a channel of number.
                        Send seven through mine.
                        Send seven + 1 through held's box.
                        Send seven + 2 through caught.
                        Bind number to taken:
                            Return (the delivery from caught) but void is 0.
                        Done.
                        Have rabbit start a task:
                            Define told as the delivery from go.
                            Send (the delivery from mine) but void is 0 through out.
                            Send (the delivery from held's box) but void is 0 through out.
                            Send cast taken through out.
                        Done.
                        Return 1.
                    Done.
                    State the awaited result of first-task.
                    Send true through go.
                    State the delivery from out.
                    State the delivery from out.
                    State the delivery from out.
                Done.
            Done.
            Cast digs on (7).
            """);

    [Fact]
    public void InASequentialRabbit_ATasksOwnTasksFollowEachOther() =>
        AssertBoth("2|second", """
            Pull a sequential rabbit.
                Have rabbit start a task:
                    Have rabbit start a task as one-task, return 1.
                    Have rabbit start a task as two-task, return 2.
                    State the awaited result of two-task.
                Done.
                Have rabbit start a task, state "second".
            Done.
            """);
}
