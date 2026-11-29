using Cufet.Compiler;
using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>One slice of the pipeline oracle suite — see PipelineTestBase for why it is split.</summary>
///
/// A task can read a function value it captured. `check` passed these and the interpreter ran
/// them; the compiler refused every one with "a channel of 'function' is not supported" — a
/// message about channels, for a program that has none (2026-11-28). A task's captures cross the
/// thread boundary as a channel message does, and that machinery had no case for a function.
///
/// A captured function value is handed over as it is, `{fn, env}`: the env was made where the
/// task was started or further out, and the task is joined at its rabbit's `Done.` before that
/// arena is popped. The interpreter shares it the same way. A channel and a task's result still
/// refuse one — a closure made inside a task names an env in the task's own arena.
public class PipelineTaskCapturesFunctionTests : PipelineTestBase
{
    private static void Same(string src, string expected)
    {
        Assert.Equal(expected, Interpret(src));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void ANamedFunction() => Same("""
        Bind number to dbl, given (the number n), n * 2.
        Pull a rabbit.
            Define f as dbl.
            Have rabbit start a task as t:
                Return cast f on (4).
            Done.
            State the awaited result of t.
        Done.
        """, "8");

    [Fact]
    public void AClosure_OverANumberAndOverASeries() => Same("""
        Pull a rabbit.
            Define k as 3.
            Define seen as a series of number with (1, 2, 3).
            Define add-k as a function given (the number n): Return n + k. Done.
            Define total-of as a function: Return item 1 of seen + item 2 of seen + item 3 of seen. Done.
            Have rabbit start a task as t:
                Return cast add-k on (4) + cast total-of on ().
            Done.
            State the awaited result of t.
        Done.
        """, "13");

    [Fact]
    public void OneClosure_InSeveralTasksAtOnce() => Same("""
        Pull a rabbit.
            Define k as 10.
            Define add-k as a function given (the number n): Return n + k. Done.
            Have rabbit start a task as t1:
                Return cast add-k on (1).
            Done.
            Have rabbit start a task as t2:
                Return cast add-k on (2).
            Done.
            Have rabbit start a task as t3:
                Return cast add-k on (3).
            Done.
            State the awaited result of t1.
            State the awaited result of t2.
            State the awaited result of t3.
        Done.
        """, "11\n12\n13");

    [Fact]
    public void InsideASeries_AMap_ARecordAndAnObject() => Same("""
        Bind number to dbl, given (the number n), n * 2.
        Bind number to sq, given (the number n), n * n.
        Define object box with (the number function twice given (a number)).
        Pull a rabbit.
            Define ops as a series of number function given (the number) with (dbl).
            Define named as a map with ("dbl" : dbl, "sq" : sq).
            Define pair as a record with (the label "dbl", the op dbl).
            Define b as a new box { the twice a function given (the number x): Return x * 2. Done }.
            Have rabbit start a task as t:
                Define from-map as (the entry for "sq" in named) but void is dbl.
                Define from-record as the op of pair.
                Define from-object as the twice of b.
                Return cast (item 1 of ops) on (1) + cast from-map on (3) + cast from-record on (10) + cast from-object on (100).
            Done.
            State the awaited result of t.
        Done.
        """, "231");

    [Fact]
    public void PassedOn_ToATaskInsideATask() => Same("""
        Pull a rabbit.
            Define k as 5.
            Define add-k as a function given (the number n): Return n + k. Done.
            Have rabbit start a task as outer:
                Pull a rabbit as inner-rabbit.
                    Have inner-rabbit start a task as inner:
                        Return cast add-k on (100).
                    Done.
                    Return the awaited result of inner.
                Done.
            Done.
            State the awaited result of outer.
        Done.
        """, "105");

    [Fact]
    public void InATaskThatWaitsOnAChannel_AndOneThatSendsWhatItGives() => Same("""
        Bind number to dbl, given (the number n), n * 2.
        Pull a rabbit.
            Define tag as "seen ".
            Define say as a function given (the text t): Return tag joined to t. Done.
            Define said as a channel of text.
            Have rabbit start a task:
                Send cast say on ("a") through said.
                Close said.
            Done.
            State (the delivery from said) but void is "none".
            Define orders as a channel of number.
            Send 8 through orders.
            Close orders.
            Define f as dbl.
            Pull an automatic rabbit as picker.
                Have picker start a task for an order in orders:
                    State cast f on (order but void is 0).
                Done.
            Done.
        Done.
        """, "seen a\n16");

    [Fact]
    public void ATaskNamingAFunctionAsAValue_WithNothingCaptured() => Same("""
        Bind number to dbl, given (the number n), n * 2.
        Pull a rabbit.
            Have rabbit start a task as t:
                Define f as dbl.
                Return cast f on (5).
            Done.
            State the awaited result of t.
        Done.
        """, "10");

    [Fact]
    public void ATaskGivingBackAFunction_IsStillRefused()
    {
        // A closure made in the task names an env in the task's own arena, popped as it ends. The
        // CHECKER refuses it now, in both backends — provisionally (TypeChecker.Rabbit.cs).
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as t:
                    Define k as 3.
                    Return a function given (the number n): Return n + k. Done.
                Done.
                Define f as the awaited result of t.
                State cast f on (4).
            Done.
            """;
        Assert.Contains("cannot hold a function", Assert.Throws<Cufet.Interpreter.TypeException>(() => Compile(src)).Message);
    }
}
