using Cufet.Interpreter;
using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>Waiting for what never comes, and leaving a rabbit before its `Done.`.</summary>
/// <remarks>
/// ★ Before 2026-12-28 a wait on a channel nobody was left to send to hung compiled, and crashed the
/// interpreter with a .NET message no `Try` could catch. A rabbit left early dropped its tasks
/// interpreted; compiled they ran on, writing to a stack frame and channels that were gone, which
/// crashed one run in three. A program here that hangs fails by RunBinary's limit.
/// </remarks>
public class PipelineDeadEndTests : PipelineTestBase
{
    private const string NeverComes = "The delivery from 'wire' on line {0} will never come: nothing else is still running that could send one. " +
        "Write 'Close wire.' after the last 'Send', and a delivery is void once 'wire' is empty.";

    /// <summary>The program stops with this message, the same on both backends.</summary>
    private static void AssertStops(string message, string source)
    {
        Assert.Equal(message, Assert.Throws<RuntimeException>(() => InterpretRaw(source)).Message);
        Assert.Equal(message, Norm(CompileExpectingStop(source)));
    }

    private static void AssertBoth(string expected, string source)
    {
        Assert.Equal(expected, Interpret(source).Replace("\n", "|"));
        Assert.Equal(expected, Compile(source).Replace("\n", "|"));
    }

    // ── Nobody left to send ───────────────────────────────────────────────────

    [Fact]
    public void AForgottenClose_StopsWithTheChannelAndTheLine() =>
        AssertStops(string.Format(NeverComes, 7), """
            Pull a rabbit.
                Define wire as a channel of text.
                Have rabbit start a task, send "apple" through wire.
                Define arrival as the delivery from wire.
                While arrival is not void, repeat:
                    State arrival.
                    The arrival becomes the delivery from wire.
                Done.
            Done.
            """);

    [Fact]
    public void NoTaskAtAll_StopsToo() =>
        AssertStops(string.Format(NeverComes, 2), """
            Define wire as a channel of number.
            State the delivery from wire but void is 0.
            """);

    [Fact]
    public void AChannelThatIsNotAVariable_IsNotNamed() =>
        AssertStops("The delivery on line 4 will never come: nothing else is still running that could send one. " +
                    "Close the channel after the last 'Send', and a delivery is void once it's empty.", """
            Bind channel of number to made:
                Return a channel of number.
            Done.
            State (the delivery from (cast made)) but void is 0.
            """);

    // Both are told, whichever is first: the other's channel closing on its way out is no answer.
    [Fact]
    public void TwoTasksWaitingOnEachOther_AreBothTold() =>
        AssertStops("2 tasks failed.\n  " + string.Format(NeverComes, 5) + "\n  " + string.Format(NeverComes, 9).Replace("'wire", "'cord").Replace("Close wire", "Close cord"), """
            Pull a rabbit.
                Define wire as a channel of number.
                Define cord as a channel of number.
                Have rabbit start a task:
                    Define got as the delivery from wire but void is 0.
                    Send got through cord.
                Done.
                Have rabbit start a task:
                    Define got as the delivery from cord but void is 0.
                    Send got through wire.
                Done.
            Done.
            """);

    // The await waits for the task, which waits for a send that comes after the await.
    [Fact]
    public void ATaskAwaitedBeforeItsSend_HandsItsExceptionToTheAwait() =>
        AssertBoth("caught: " + string.Format(NeverComes, 4) + "|on", """
            Pull a rabbit.
                Define wire as a channel of number.
                Have rabbit start a task as digger:
                    Return the delivery from wire but void is 0.
                Done.
                Try to:
                    State the awaited result of digger.
                Done.
                In case of exception:
                    State "caught: {the message of the exception}".
                    Suppress the exception.
                Done.
                State "on".
            Done.
            """);

    [Fact]
    public void AnAutomaticRabbitWithNothingComing_Stops() =>
        AssertStops("The automatic rabbit on line 4 is waiting for a delivery that will never come: nothing else is still running " +
                    "that could send one. Close a channel after the last 'Send', and its task gets void once it's empty.", """
            Pull a rabbit.
                Define orders as a channel of text.
                Define cancels as a channel of number.
                Pull an automatic rabbit as dispatcher.
                    Have dispatcher start a task for an order in orders, state "order".
                    Have dispatcher start a task for a cancel in cancels, state "cancel".
                Done.
            Done.
            """);

    // A sequential rabbit's second task can't start until its first is done.
    [Fact]
    public void ASequentialTaskWaitingForTheNextOne_Stops() =>
        AssertStops("2 tasks failed.\n  " + string.Format(NeverComes, 3) +
                    "\n  'wire' is closed, so nothing more can be sent through it on line 4. 'Close wire.' goes after the last 'Send'.", """
            Pull a sequential rabbit.
                Define wire as a channel of number.
                Have rabbit start a task, state the delivery from wire but void is 0.
                Have rabbit start a task, send 1 through wire.
            Done.
            """);

    [Fact]
    public void ItCanBeCaught_AndTheProgramGoesOn() =>
        AssertBoth("caught|3", """
            Define wire as a channel of number.
            Try to:
                State the delivery from wire but void is 0.
            Done.
            In case of exception:
                State "caught".
                Suppress the exception.
            Done.
            Send 3 through wire.
            State the delivery from wire but void is 0.
            """);

    // ── Somebody still could ──────────────────────────────────────────────────

    // Several look-rounds long, with everyone else waiting: not a dead end.
    [Fact]
    public void ASlowSender_IsWaitedFor() =>
        AssertBoth("4000000", """
            Pull a rabbit.
                Define wire as a channel of number.
                Define back as a channel of number.
                Have rabbit start a task:
                    Define n as 0.
                    While n is less than 4000000, increment n by 1.
                    Send n through wire.
                Done.
                Have rabbit start a task, send (the delivery from wire but void is 0) through back.
                State the delivery from back but void is 0.
            Done.
            """);

    // Six takers and one maker going to sleep and waking all the time: every look has to be exact.
    [Fact]
    public void ManyTakers_NeverSeeAFalseDeadEnd() =>
        AssertBoth("25003515", """
            Pull a rabbit.
                Define jobs as a channel of number.
                Define answers as a channel of number.
                For each worker in range 1 to 6, repeat:
                    Have rabbit start a task:
                        Define job as the delivery from jobs.
                        While job is not void, repeat:
                            Send (job but void is 0) * 5 through answers.
                            The job becomes the delivery from jobs.
                        Done.
                    Done.
                Done.
                For each n in range 1 to 3162, send n through jobs.
                Close jobs.
                Define total as 0.
                For each n in range 1 to 3162, repeat:
                    The total becomes total + (the delivery from answers but void is 0).
                Done.
                State total.
            Done.
            """);

    // Back and forth: every task its own thread compiled. Interpreted they take turns, and the one
    // let in can't go on until the one that let it in does, which is said and not called a mistake.
    [Fact]
    public void BackAndForth_WorksCompiled_AndSaysWhyInterpreted()
    {
        const string src = """
            Pull a rabbit.
                Define asks as a channel of number.
                Define answers as a channel of number.
                Have rabbit start a task:
                    Define ask as the delivery from asks.
                    While ask is not void, repeat:
                        Send (ask but void is 0) + 1 through answers.
                        The ask becomes the delivery from asks.
                    Done.
                Done.
                Define n as 0.
                While n is less than 2000, repeat:
                    Send n through asks.
                    The n becomes the delivery from answers but void is 0.
                Done.
                Close asks.
                State n.
            Done.
            """;
        Assert.Equal("2000", Compile(src));
        var stopped = Assert.Throws<RuntimeException>(() => InterpretRaw(src));
        Assert.StartsWith("The delivery from 'asks' on line 8 hasn't come, and the rest of this program can't go on until it does.", stopped.Message);
        Assert.Contains("Built with 'cufet build'", stopped.Message);
    }

    // ── Sending after a close ─────────────────────────────────────────────────

    // Compiled it was let through, and a later delivery took it.
    [Fact]
    public void SendingAfterAClose_StopsOnBoth() =>
        AssertStops("'wire' is closed, so nothing more can be sent through it on line 4. 'Close wire.' goes after the last 'Send'.", """
            Define wire as a channel of text.
            Send "in time" through wire.
            Close wire.
            Send "too late" through wire.
            """);

    // ── A rabbit left before its `Done.` waits for its tasks ──────────────────

    private const string Digs = """
                    Define wire as a channel of number.
                    Have rabbit start a task:
                        Define n as 0.
                        While n is less than 300000, increment n by 1.
                        State "dug".
                        Send n through wire.
                    Done.
        """;

    public static TheoryData<string, string> WaysOut => new()
    {
        { "dug|5|end", $"Bind number to dig:\n    Pull a rabbit.\n{Digs}\n        Return 5.\n    Done.\nDone.\nState cast dig.\nState \"end\"." },
        { "dug|end", $"For each turn in range 1 to 3, repeat:\n    Pull a rabbit.\n{Digs}\n        Stop.\n    Done.\nDone.\nState \"end\"." },
        { "dug|dug|end", $"For each turn in range 1 to 2, repeat:\n    Pull a rabbit.\n{Digs}\n        Skip.\n    Done.\nDone.\nState \"end\"." },
        { "dug|no|end", $"Bind number or failure to third:\n    Return a failure \"no\".\nDone.\nTry to:\n    Pull a rabbit.\n{Digs}\n        State cast third.\n    Done.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.\nState \"end\"." },
        { "dug|no|end", $"Bind number or failure to third:\n    Return a failure \"no\".\nDone.\nBind number or failure to dig:\n    Pull a rabbit.\n{Digs}\n        Return cast third or pass the failure off.\n    Done.\nDone.\nTry to:\n    State cast dig.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.\nState \"end\"." },
        { "dug|caught|end", $"Define zero as 0.\nTry to:\n    Pull a rabbit.\n{Digs}\n        State 1 / zero.\n    Done.\nDone.\nIn case of exception:\n    State \"caught\".\n    Suppress the exception.\nDone.\nState \"end\"." },
        // The task can only ever wait: it is told, and the exception that left is the one that counts.
        { "caught|end", "Define zero as 0.\nTry to:\n    Pull a rabbit.\n        Define wire as a channel of number.\n        Have rabbit start a task, state the delivery from wire but void is 0.\n        State 1 / zero.\n    Done.\nDone.\nIn case of exception:\n    State \"caught\".\n    Suppress the exception.\nDone.\nState \"end\"." },
    };

    [Theory, MemberData(nameof(WaysOut))]
    public void LeavingEarly_WaitsForTheTasks(string expected, string source) => AssertBoth(expected, source);

    // As at the `Done.` it skipped, and so past the `Try` that is inside the rabbit.
    [Fact]
    public void ATasksExceptionInARabbitLeftEarly_IsRaisedWhereTheRabbitEnds() =>
        AssertBoth("right: Division by zero on line 4.|7|0.5|5", """
            Bind number to dig, given (the number zero):
                Try to:
                    Pull a rabbit.
                        Have rabbit start a task, state 1 / zero.
                        Try to:
                            Return 5.
                        Done.
                        In case of exception:
                            State "wrong".
                            Suppress the exception.
                        Done.
                    Done.
                Done.
                In case of exception:
                    State "right: {the message of the exception}".
                    Suppress the exception.
                Done.
                Return 7.
            Done.
            State cast dig on (0).
            State cast dig on (2).
            """);

    // A channel made in a rabbit and carried out by a `Return` outlives it.
    private const string ChannelCarriedOut = """
        Bind channel of number to filled:
            Pull a rabbit.
                Define wire as a channel of number.
                Pull a rabbit.
                    Have rabbit start a task, send 50 through wire.
                    Return wire.
                Done.
            Done.
        Done.
        Define mine as cast filled.
        Define pad as a series of number.
        For each n in range 1 to 2000, insert n into pad.
        State the delivery from mine but void is 0.
        """;

    [Fact]
    public void AChannelReturnedThroughRabbits_IsStillOpen() => AssertBoth("50", ChannelCarriedOut);

    [LinuxFact]
    public void LeavingEarly_TouchesNothingFreed()
    {
        foreach (var way in WaysOut)
            Assert.Equal(((string)way[0]).Replace('|', '\n'), CompileSanitized((string)way[1]));
        Assert.Equal("50", CompileSanitized(ChannelCarriedOut));
    }
}
