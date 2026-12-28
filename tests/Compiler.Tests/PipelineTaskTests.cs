using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Cufet.Compiler;
using Cufet.Interpreter;
using Xunit;
using CufetInterpreter = Cufet.Interpreter.Interpreter;
using CufetLexer = Cufet.Lexer.Lexer;
namespace Cufet.Compiler.Tests;

/// <summary>One slice of the pipeline oracle suite — see PipelineTestBase for why it is split.</summary>
public class PipelineTaskTests : PipelineTestBase
{
    // ── A task that re-raises a failure from inside a Try ─────────────────────

    // ⚠⚠ A LIVE DIVERGENCE: the interpreter ran this and the compiler refused to build it, with
    // "'a failure' is only valid where a 'T or failure' is expected". The cause was upstream of the
    // message — `InferTaskResultType`'s walk descended into If, While, RepeatUntil, ForEach and
    // PullRabbit but NOT Try, Judge or Pull, so a task whose only `return a failure` sat in a
    // handler came out typed `number` instead of `number or failure`, and the literal then reached
    // EmitAsType with a target that could not hold it.
    //
    // ★ It matters because a task CANNOT propagate: `or pass the failure off` needs a declared
    // fallible return and a task header declares nothing. Catching and re-raising is the only way
    // a task hands a helper's failure outward, so this shape is not exotic — it is the only one.
    [Fact]
    public void ATask_CanReRaiseAFailureFromInsideATry()
    {
        const string src = """
            Bind number or failure to parse-it, given (the text w):
                Define v as w converted to number.
                If v is void, return a failure "'{w}' is not a number" of category "parse".
                Return v.
            Done.

            Pull a rabbit.
                Have rabbit start a task as job:
                    Try to:
                        Return cast parse-it on ("warm").
                    Done.
                    In case of failure:
                        Return a failure "{the message of the failure}" of category "parse".
                    Done.
                Done.
                Try to:
                    State (the awaited result of job) converted to text.
                Done.
                In case of failure:
                    State "failed: {the message of the failure}".
                Done.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ★★ THE USE-AFTER-FREE, and the reason it needs its own test rather than riding on the one
    // above. The failable deep-copy across a task boundary carried the message POINTER without
    // copying it — its comment said "the tag + the STATIC message/category", true only while a
    // message could not be anything but a string literal. Once it could be BUILT, the text lived in
    // the arena of the task that raised it, and that arena is popped as the task ends.
    //
    // ⚠ It printed the right answer in one program and garbage in another of the same shape, which
    // is what a read of freed memory looks like: nothing structural differs, only whether something
    // has reused the block yet. So this runs the binary REPEATEDLY — a single green run is exactly
    // the evidence that misled me.
    [Fact]
    public void AComputedFailureMessage_SurvivesTheTaskBoundary()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as job:
                    Define what as "warm".
                    If what is "", return 0.
                    Return a failure "'{what}' is not a number" of category "parse".
                Done.
                Try to:
                    State (the awaited result of job) converted to text.
                Done.
                In case of failure:
                    State the message of the failure.
                Done.
            Done.
            """;
        for (int i = 0; i < 5; i++)
            Assert.Equal("'warm' is not a number", CompileRaw(src).Trim());
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── Awaiting a task that faulted ──────────────────────────────────────────

    // ⚠⚠ A REGRESSION, and the shape that let it through. Once a worker stopped calling exit() and
    // started unwinding, it published nothing — and the await's NULL branch had been written for a
    // task ABANDONED BY AN INTERRUPT, so it zeroed the result and handed the awaiter a fabricated
    // `0` to compute with, while the interpreter propagated the fault at the same point. The suite
    // was green through all of it because no test awaited a faulting task without a `but on
    // failure`, which is exactly the shape that produces the wrong number.
    [Fact]
    public void AwaitingAFaultedTask_DoesNotHandBackAFabricatedValue()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as job:
                    Return 1 / 0.
                Done.
                State "before await".
                State (the awaited result of job) converted to text.
                State "after await".
            Done.
            """;
        AssertFaultOracle(src);
        // The await must not produce a value at all: nothing past it runs, and no zero appears.
        Assert.DoesNotContain("after await", CompileRaw(src));
        Assert.DoesNotContain("0", CompileRaw(src));
    }

    // ★★ READING A RESULT TAKES OWNERSHIP OF THE FAILURE. Catching a task's fault at the await and
    // suppressing it must END it — the rabbit's Done. joins that same task moments later and,
    // without a read flag, announced the identical fault a second time and killed a program whose
    // author had handled everything they were given.
    [Fact]
    public void AFaultClaimedByItsAwaiter_IsNotAnnouncedAgainAtDone()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as job:
                    Return 1 / 0.
                Done.
                Try to:
                    State (the awaited result of job) converted to text.
                Done.
                In case of exception:
                    State "caught: {the message of the exception}".
                    Suppress the exception.
                Done.
                State "body finished".
            Done.
            State "program end".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
        // Handled means handled: the program runs to its end, and the message appears ONCE.
        string got = CompileRaw(src);
        Assert.Contains("program end", got);
        Assert.Equal(1, got.Split("Division by zero").Length - 1);
    }

    // ── A task's fault belongs to its rabbit, not to exit() ───────────────────

    // ★★ THE ONE THAT MATTERS. A worker used to call exit(1) straight out of cufet_raise, which
    // ends the process while the MAIN thread is still running the rabbit body — so however much
    // of that body's output had not been written simply never happened. Measured before the fix:
    // 48, 59, 61, 62, 49 and 48 lines out of 200, a different number every run, against 200 every
    // time interpreted. The count is what makes it visible; a short body hides it behind timing.
    [Fact]
    public void ATaskFault_DoesNotTruncateTheRabbitBody()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task:
                    Return 1 / 0.
                Done.
                For each n in range 1 to 200, repeat:
                    State n converted to text.
                Done.
            Done.
            """;
        AssertFaultOracle(src);
        // Not just "the same as interpreted" — the same as interpreted EVERY time. A truncation
        // that happened to land on 200 once would pass the oracle above and fail people later.
        for (int i = 0; i < 5; i++)
            Assert.Equal(200, CompileRaw(src).Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
    }

    // ★ Every fault, not the first — the rabbit's Done. is documented to wait for every task it
    // started, and reporting one of three breaks a promise already written down.
    //
    // ⚠ SPAWN order, never completion order. Compiled tasks fail in whatever order the scheduler
    // gives and interpreted ones in cooperative order, so reporting them as they arrive would make
    // the same program print different text on each backend — a nondeterministic MESSAGE, which is
    // worse than the truncation it replaced because it looks deliberate. This asserts the order,
    // which is the part a passing oracle alone would not pin.
    [Fact]
    public void EveryTaskFault_IsReportedInSpawnOrder()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task:
                    Return 1 / 0.
                Done.
                Have rabbit start a task:
                    State "middle ran".
                Done.
                Have rabbit start a task:
                    Define names as a series of text with ("a").
                    State item 5 of names.
                Done.
            Done.
            """;
        AssertFaultOracle(src);
        // The task between the two failures still runs: a fault is not a stop signal to its siblings.
        Assert.Contains("middle ran", CompileRaw(src));
    }

    // ── A fire-and-forget task's return value is dropped; its WORK is not ─────
    //
    // ★★ The compiler used to emit nothing at all for the expression in an unnamed task's
    // `Return`, so the call inside it never happened in the compiled program while it did in the
    // interpreted one. The docs say "any value it returns is dropped" — the VALUE, not the
    // evaluation, and the branch that handled a bare `return.` had swallowed both.
    //
    // ⚠ This is what an "unawaited task swallows its fault" divergence turned out to be. A task
    // ending `Return 1 / 0.` printed nothing and exited 0 compiled, against a message and exit 1
    // interpreted — which reads as a fault being discarded and is not: the division never ran.
    // Both halves are below, because the harmless one is the one that says what the bug WAS.

    [Fact]
    public void FireAndForgetTask_StillEvaluatesWhatItReturns()
    {
        const string src = """
            Bind number to noisy:
                State "side effect ran".
                Return 5.
            Done.

            Pull a rabbit.
                Have rabbit start a task:
                    State "task started".
                    Return cast noisy.
                Done.
            Done.
            State "program end".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
        Assert.Contains("side effect ran", CompileRaw(src));
    }

    // ★ The same defect wearing the costume it was found in. A statement AFTER the rabbit is what
    // makes it visible at all: without one, "the program died here" and "the program carried on"
    // produce identical stdout, which is why the existing dying-cleanup test passed over it.
    [Fact]
    public void FireAndForgetTask_ThatFaults_DoesNotSilentlyCarryOn()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task:
                    State "task ran".
                    Return 1 / 0.
                Done.
            Done.
            State "program end".
            """;
        AssertFaultOracle(src);
        Assert.DoesNotContain("program end", CompileRaw(src));
    }


    [Fact]
    public void Exception_NestedInnermostWins_ThenReRaisesOutward()
    {
        // The inner handler catches first; without Suppress it re-raises the SAME exception to the
        // outer handler (same message). The statement after the inner Try is not reached.
        const string src = """
            Try to:
                Try to:
                    Define z as 5 / 0.
                Done.
                In case of exception (the exception):
                    State "inner caught".
                    State the message of the exception.
                Done.
                State "not reached".
            Done.
            In case of exception (the exception):
                State "outer caught the re-raise".
                State the message of the exception.
                Suppress the exception.
            Done.
            State "after nesting".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Exception_ComposesWithFailureHandler()
    {
        // One Try, BOTH handlers: a value failure routes to In case of failure; a runtime fault
        // routes to In case of exception. The two mechanisms (goto vs longjmp) stay independent.
        const string src = """
            Bind the number or failure to risky, given (the fact which):
                If which, return a failure "a value failure" of category "biz".
                return 5.
            Done.
            Try to:
                Define r1 as cast risky on (true).
                State "no failure".
            Done.
            In case of failure:
                State "failure handler: " joined to the message of the failure.
            Done.
            In case of exception (the exception):
                State "exception handler (wrong)".
                Suppress the exception.
            Done.
            Try to:
                Define r2 as cast risky on (false).
                State r2.
                Define r3 as r2 / 0.
            Done.
            In case of failure:
                State "failure handler (wrong)".
            Done.
            In case of exception (the exception):
                State "exception handler: " joined to the message of the exception.
                Suppress the exception.
            Done.
            State "end".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Exception_CleanupOnLongjmp_FileFlushedAndClosed()
    {
        // ★ The crux: a fault INSIDE a With-open block, caught by an OUTER handler — the longjmp
        // jumps past the emit-time fclose, so the RUNTIME registry must flush+close the file. The
        // read-back proves no data loss (the 9B proof, applied to the nonlocal-jump path).
        var path = (TestScratch.Root.Replace('\\', '/').TrimEnd('/')) + "/cufet-eprime-" + Guid.NewGuid().ToString("N")[..8] + ".txt";
        try
        {
            string src = $"""
                Try to:
                    With the file "{path}" open for writing as out:
                        write "written before the fault" to out.
                        Define x as 1 / 0.
                        write "never written" to out.
                    Done.
                Done.
                In case of failure:
                    State "could not open it".
                Done.
                In case of exception (the exception):
                    State "caught: " joined to the message of the exception.
                    Suppress the exception.
                Done.
                Try to:
                    Define back as read all from the file "{path}".
                    State back.
                Done.
                In case of failure:
                    State "read failed".
                Done.
                """;
            Assert.Equal(InterpretRaw(src), CompileRaw(src));
        }
        finally { try { File.Delete(path); } catch { } }
    }

    [Fact]
    public void Exception_Uncaught_KeepsPrintExitBehavior()
    {
        // No handler → the pre-exception behavior is unchanged: message to stderr, exit 1. The
        // interpreter throws RuntimeException; the compiled binary prints what ran before the fault.
        const string src = """
            State "before".
            Define x as 1 / 0.
            State "after".
            """;
        Assert.Throws<RuntimeException>(() => Interpret(src));
        Assert.Equal("before", Compile(src));
    }

    [Fact]
    public void Exception_LoopScopedTry_SuppressAndContinue()
    {
        // A Try inside a loop: each iteration's handler catches independently; setjmp-modified
        // locals (the counter) survive the longjmps (gcc's returns_twice conservatism, verified).
        const string src = """
            Define counter as 0.
            While counter is less than 3, repeat:
                Try to:
                    Define q as 1 / (counter - 1).
                    State q.
                Done.
                In case of exception (the exception):
                    State "loop caught".
                    Suppress the exception.
                Done.
                counter becomes counter + 1.
            Done.
            State "done".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Exception_MemorySafety_ASan()
    {
        // The registries free exactly-once across the longjmp (no double-close/free; arena pops).
        const string src = """
            Try to:
                Define xs as a series with (1, 2, 3).
                State item 99 of xs.
            Done.
            In case of exception (the exception):
                State "caught oob".
                Suppress the exception.
            Done.
            State "done".
            """;
        Assert.Equal(Interpret(src), CompileSanitized(src));
    }

    [LinuxFact]
    public void Sort_MemorySafety_ASan()
    {
        // `sorted` builds a NEW arena series (non-mutating); it must free cleanly at scope exit.
        const string src = """
            Define nums as a series with (5, 3, 8, 1, 9, 2, 7).
            Define s as nums sorted.
            State s.
            """;
        Assert.Equal(Interpret(src), CompileSanitized(src));
    }

    [LinuxFact]
    public void SortByFunction_MemorySafety_ASan()
    {
        // The by-function sort builds a SECOND arena series, of keys, beside the result — and here
        // the keys are texts the key function made, so both must free cleanly at scope exit.
        const string src = """
            Define words as a series of text with ("pear", "apple", "fig").
            Define s as words sorted by a function given (the text word): Return word in uppercase. Done.
            State s.
            """;
        Assert.Equal(Interpret(src), CompileSanitized(src));
    }

    // ── CONC.C: named tasks + `the awaited result of` (result crosses task → awaiter) ──
    // LINUX-ONLY (pthreads). Unlike the channel spawn-collect pattern, an AWAIT drains the
    // cooperative interpreter deterministically (no deadlock) and the awaited VALUE is
    // deterministic regardless of timing — so these ARE true Compile == Interpret oracle tests.

    // ── Awaits inside tasks (result boxes) ───────────────────────────────────
    // A named task publishes its result to a box; awaiters wait on the box and deep-copy into
    // their own arena. Nobody joins at an await site — pthread_join happens once, in the rabbit's
    // Done. teardown. That is what makes the two-awaiters case below safe BY CONSTRUCTION: a
    // check-then-join guard is only sound while exactly one thread can run it.
    //
    // A cycle cannot be written: awaiting a task needs its name in scope, so it was declared
    // earlier, so the wait graph is a DAG and the front end rejects the forward reference a cycle
    // would require. There is no deadlock case to test because there is no deadlock to have.

    [LinuxFact]
    public void Concurrency_TwoTasksAwaitTheSameTask_MatchesInterpreter()
    {
        // THE case the previous design could not express. Both awaiters get their own arena copy
        // of one published envelope; 5*2 + 5*3 = 25.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as base-task:
                    return 5.
                Done.
                Have rabbit start a task as left-task:
                    Define v as the awaited result of base-task.
                    return v * 2.
                Done.
                Have rabbit start a task as right-task:
                    Define w as the awaited result of base-task.
                    return w * 3.
                Done.
                State (the awaited result of left-task) + (the awaited result of right-task).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_AwaitChainThreeDeep_MatchesInterpreter()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as one-task:
                    return 1.
                Done.
                Have rabbit start a task as two-task:
                    Define a-val as the awaited result of one-task.
                    return a-val + 1.
                Done.
                Have rabbit start a task as three-task:
                    Define b-val as the awaited result of two-task.
                    return b-val + 1.
                Done.
                State the awaited result of three-task.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_AwaitInsideTask_NestedReference_DeepCopies()
    {
        // The crux: an object holding a series crosses task → task. Arenas are thread-local, so a
        // shallow copy would dangle the moment the producing task pops its arena — which ASan
        // catches. Reading 4 back means the copy went all the way through.
        const string src = """
            Define object box with (the series of number nums, the text label):
            Done.
            Pull a rabbit.
                Have rabbit start a task as maker:
                    Define b as a new box { the nums (a series of number with (1, 2, 3, 4)), the label "b" }.
                    return b.
                Done.
                Have rabbit start a task as reader:
                    Define got as the awaited result of maker.
                    return the number of (the nums of got).
                Done.
                State the awaited result of reader.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_AwaitInsideTask_TextResult_MatchesInterpreter()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as maker:
                    return "hello".
                Done.
                Have rabbit start a task as user:
                    Define s as the awaited result of maker.
                    return s joined to " world".
                Done.
                State the awaited result of user.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_AwaitInsideTask_FallibleResult_MatchesInterpreter()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as risky:
                    If 1 is 2, return 1.
                    return a failure "nope" of category "test".
                Done.
                Have rabbit start a task as handler:
                    Define v as (the awaited result of risky) but on failure 99.
                    return v.
                Done.
                State the awaited result of handler.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_NamedTaskNeverAwaited_StillFreesItsResult()
    {
        // Ownership moved: the envelope now lives in the box until Done. frees it through the
        // recorded freeenv, rather than being freed at an await that may never happen. A
        // reference-typed result nobody reads must still free deeply — LSan is the real assertion.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as ignored:
                    return "never read".
                Done.
                Have rabbit start a task as loud:
                    return 7.
                Done.
                State the awaited result of loud.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_AwaitedResult_Number()
    {
        // A named task computes a value and returns it; the awaiter joins, deep-copies the
        // heap-bridged result into itself, and prints it. Deterministic result: 42.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as fetcher:
                    Define x as 21 + 21.
                    return x.
                Done.
                Define answer as the awaited result of fetcher.
                State answer.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_DoubleAwait_CachesResult()
    {
        // Awaiting the same task twice joins it ONCE (guarded by the joined-flag) and reads the
        // cached result the second time — the task body ("task ran") runs exactly once. Proves
        // no double pthread_join (undefined) and no double-free of the result bridge.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as counter:
                    State "task ran".
                    return 7.
                Done.
                Define r1 as the awaited result of counter.
                Define r2 as the awaited result of counter.
                State r1.
                State r2.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_TwoTasks_AwaitBoth()
    {
        // Two named tasks, each result crosses its own task → awaiter boundary; the awaiter sums
        // them (5 + 10 == 15). Each join synchronizes its own result independently.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as t1:
                    return 5.
                Done.
                Have rabbit start a task as t2:
                    return 10.
                Done.
                Define r1 as the awaited result of t1.
                Define r2 as the awaited result of t2.
                State r1 + r2.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_FallibleTask_HandledAtAwaitSite()
    {
        // A task whose result is `number or failure`: the failing path returns a failure, and the
        // awaited result flows through the SAME fallible machinery as a fallible call — `but on
        // failure` supplies the default (99). Reuses slice-6 `cfl_N` end to end.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as risky:
                    return a failure "task failed" of category "err".
                    return 0.
                Done.
                Define r as the awaited result of risky but on failure (99).
                State r.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_NeverAwaitedNamedTask_ASan_FreesResultBridge()
    {
        // A named task that returns a value but is NEVER awaited still runs and joins at the
        // rabbit's Done.; the structured teardown captures + frees its heap-bridged result so it
        // does not leak. ASan/LSan must be clean (the free-on-all-paths proof for un-awaited results).
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as sideEffect:
                    State "side effect ran".
                    return 0.
                Done.
            Done.
            """;
        Assert.Equal(Interpret(src), CompileSanitized(src));
    }

    // ── Text/reference task results (channel-of-T follow-on: `the awaited result of` beyond num/fact) ──
    // The task→awaiter boundary is the third direction of the SAME heap bridge as a channel send: on
    // return the result is deep-copied to a malloc'd envelope (channel-of-T copy-family), pthread_exit'd,
    // and the await joins → arena-copies into the awaiter → frees the envelope. An await drains the
    // interpreter deterministically, so the awaited VALUE is deterministic ⇒ true Compile==Interpret.

    [LinuxFact]
    public void Concurrency_AwaitedResult_Text()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as greeter:
                    Define s as "hello " joined to "world".
                    return s.
                Done.
                Define got as the awaited result of greeter.
                State got.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_AwaitedResult_Series()
    {
        // The result is a series (reference type). The task's arena is popped after return, so the
        // heap bridge + arena copy must be genuinely deep — a shallow copy would be a use-after-free
        // (ASan would catch it); a clean, correct read proves the deep copy crossed arena-independently.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as maker:
                    Define xs as a series of number with (1, 2, 3).
                    return xs.
                Done.
                Define got as the awaited result of maker.
                State "len=" joined to ((the number of got) converted to text) joined to " first=" joined to ((the first of got) converted to text).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_AwaitedResult_ObjectWithSeriesField_DeepCopy()
    {
        // The crux of a GENUINELY-deep result copy: an object whose field is a series. The whole
        // nested structure must cross the task→awaiter boundary and survive the task's arena teardown.
        const string src = """
            Define object bundle with (the text label, the series of number nums).
            Pull a rabbit.
                Have rabbit start a task as maker:
                    Define ns as a series of number with (10, 20, 30).
                    Define b as a new bundle { the label "made", the nums ns }.
                    return b.
                Done.
                Define got as the awaited result of maker.
                State (the label of got) joined to " nums-len=" joined to ((the number of (the nums of got)) converted to text).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_AwaitedResult_Map()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as maker:
                    Define m as a map from text to number with ("a" : 1, "b" : 2).
                    return m.
                Done.
                Define got as the awaited result of maker.
                State "size=" joined to ((the size of got) converted to text) joined to " a=" joined to ((the entry for "a" in got but void is 0) converted to text).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_DoubleAwait_ReferenceResult()
    {
        // Double-await of a REFERENCE result: the body ("ran") runs exactly once, the join happens
        // once, and the cached arena copy is read on both awaits — no double-join, no double-free.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as maker:
                    State "ran".
                    return a series of text with ("a", "b").
                Done.
                Define r1 as the awaited result of maker.
                Define r2 as the awaited result of maker.
                State (the first of r1).
                State (the second of r2).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_FallibleTask_TextInner_ComposesWithButOnFailure()
    {
        // A `text or failure` task result: the wrapper (cfl) composes with the reference inner (text)
        // — the deep-copy family handles the inner T while the failable machinery (5C/6) is untouched.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as risky:
                    If 1 is 2, return a failure "nope" of category "err".
                    return "recovered text".
                Done.
                Define got as the awaited result of risky but on failure ("defaulted").
                State got.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Concurrency_NeverAwaitedReferenceResult_ASan_FreesNestedBridge()
    {
        // A named task whose REFERENCE result is never awaited: the Done.-join teardown must free the
        // whole heap bridge THROUGH the slot's freeenv (not just the envelope pointer), so the nested
        // series allocations free too. ASan/LSan clean = the free-on-all-paths proof for reference results.
        //
        // ★ Order-independent, because this program does not order its two lines. The task prints
        // and is never awaited, and `State "done"` runs BEFORE the rabbit's join — so nothing
        // sequences the task thread against the main one. The cooperative interpreter always yields
        // "done" first; real threads mostly agree and sometimes do not. Asserting the exact string
        // was asserting a coincidence, and it duly failed in CI after passing for months.
        //
        // What the test is actually for — the free-on-all-paths proof under ASan — is untouched.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as maker:
                    State "side effect".
                    return a series of text with ("x", "y", "z").
                Done.
                State "done".
            Done.
            """;
        AssertSameLinesInAnyOrder(Interpret(src), CompileSanitized(src));
    }

    // ── The rabbit's scope closes AFTER its tasks are joined ──────────────────

    // ⚠⚠ A LIVE DIVERGENCE, found 2026-09-20 and reaching back at least to 0.23.0. The rabbit
    // body's `cufet_run_unmakers_to` was emitted INSIDE the body's block, and the structured join
    // came after it — so the emitted order was
    //
    //     pthread_create(...);
    //     cufet_run_unmakers_to(cf_um2);   /* the rabbit's objects destroyed HERE */
    //     for (...) pthread_join(...);     /* while its tasks were still running */
    //
    // The interpreter does the opposite, and is right: ExecutePullRabbit joins, THEN ExitScope.
    // So a rabbit-local object with an unmaker was destroyed while the tasks that could still be
    // reading it ran, and its destructor's output came out ahead of theirs.
    //
    // ★ It is an ORDERING bug in what it prints and an OWNERSHIP bug in what it permits, and the
    // print is the only half a test can see — which is why this pins the print. Deterministic, not
    // a race: six runs gave `closed 7 / saw 7` every time, because thread start-up reliably loses
    // to the handful of instructions between the create and the run.
    [Fact]
    public void ARabbitsOwnObjects_AreUnmadeAfterItsTasksAreJoined()
    {
        const string src = """
            Define object gate with (the number id).
            Bind unmaking a gate to close-gate, State "closed {one's id}".

            Pull a rabbit.
                Define shared as a new gate { the id 7 }.
                Have rabbit start a task:
                    State "saw {shared's id}".
                Done.
            Done.
            State "after".
            """;
        Assert.Equal("saw 7\nclosed 7\nafter\n".ReplaceLineEndings(), InterpretRaw(src).ReplaceLineEndings());
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ★ THE SIBLING BRANCH. Deferring the run above splits the rabbit's scope-close into two
    // paths — one after the join, one for a program with no tasks anywhere — and only the first
    // had a test. MEASURED by deleting the no-task path: every task and cleanup test stayed GREEN,
    // which is the whole argument for this one existing. A rabbit with no task in sight must still
    // unmake what it made.
    //
    // ⚠ `_usesConcurrency` is PROGRAM-wide, not per-rabbit, so this program must contain no task
    // at all to reach that branch — adding one anywhere routes it through the join path instead.
    [Fact]
    public void ARabbitWithNoTasksAtAll_StillUnmakesWhatItMade()
    {
        const string src = """
            Define object gate with (the number id).
            Bind unmaking a gate to close-gate, State "closed {one's id}".

            Pull a rabbit.
                Define shared as a new gate { the id 7 }.
                State "inside {shared's id}".
            Done.
            State "after".
            """;
        Assert.Equal("inside 7\nclosed 7\nafter\n".ReplaceLineEndings(), InterpretRaw(src).ReplaceLineEndings());
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ★ One State is one line, from two tasks at once — on Windows too. The runtime's stream lock
    // was a no-op there, on the reason that a Windows build had no second thread; mingw's
    // winpthreads gives it real ones, and this program came out with about 2000 of its 6000 lines
    // spliced, on every run. A series is several writes, which is what gives a splice room.
    [Fact]
    public void TwoTasksPrinting_NeverSpliceALine()
    {
        const string src = """
            Pull a rabbit.
                Have rabbit start a task:
                    For each n in range 1 to 3000, repeat:
                        State a series of text with ("left", "left", "left").
                    Done.
                Done.
                Have rabbit start a task:
                    For each n in range 1 to 3000, repeat:
                        State a series of text with ("right", "right", "right").
                    Done.
                Done.
            Done.
            """;
        AssertSameLinesInAnyOrder(InterpretRaw(src), CompileRaw(src));
    }

    // ★★ A task copies what it uses when it is STARTED. Interpreted, the body runs later — at the
    // rabbit's `Done.` here — and it used to read the live names then, so a task started inside a
    // loop failed with "'n' isn't defined" once the loop had ended. Compiled always worked. A
    // sequential rabbit keeps the output in order on real threads.
    [Fact]
    public void ATaskStartedInALoop_ReadsTheLoopVariable()
    {
        const string src = """
            Pull a sequential rabbit.
                For each n in range 1 to 3, repeat:
                    Have rabbit start a task:
                        State "task {n}".
                    Done.
                Done.
            Done.
            """;
        Assert.Equal("task 1\ntask 2\ntask 3", Interpret(src));
        Assert.Equal(Interpret(src), Compile(src));
    }

    // ★ A function Bound inside a task body. Interpreted, nothing hoists a Bind out of a task, so
    // the function was never made ("'shout' is not a method on this value"); compiled, its C came
    // after the task that named it, and its `Return` was written as the task's. It recurses and
    // captures here, so both halves of a closure are reached.
    [Fact]
    public void AFunctionBoundInsideATask_CanBeCalled()
    {
        const string src = """
            Pull a rabbit.
                Define mark as "!".
                Have rabbit start a task:
                    Bind text to shout, given (the text word, the number times):
                        If times is 0, return word.
                        Return cast shout on ("{word}{mark}", times - 1).
                    Done.
                    State cast shout on ("hey", 3).
                Done.
            Done.
            """;
        Assert.Equal("hey!!!", Interpret(src));
        Assert.Equal(Interpret(src), Compile(src));
    }

    // The same inside an automatic rabbit's chosen task, which runs as the rabbit's own code.
    [Fact]
    public void AFunctionBoundInsideAnAutomaticRabbitsTask_CanBeCalled()
    {
        const string src = """
            Pull a rabbit.
                Define words as a channel of text.
                Send "hello" through words.
                Pull an automatic rabbit.
                    Have rabbit start a task for a word in words:
                        Bind text to shout, given (the text said):
                            Return "{said}!".
                        Done.
                        State cast shout on (word but void is "").
                    Done.
                Done.
            Done.
            """;
        Assert.Equal("hello!", Interpret(src));
        Assert.Equal(Interpret(src), Compile(src));
    }

    // The other half of the same bug: a name changed after the task started was seen changed
    // interpreted and unchanged compiled.
    [Fact]
    public void ATask_SeesWhatItUsed_AsItWasWhenStarted()
    {
        const string src = """
            Pull a rabbit.
                Define word as "before".
                Define scores as a series of number with (1, 2).
                Have rabbit start a task:
                    State "{word} {the number of scores}".
                Done.
                The word becomes "after".
                Insert 3 into scores.
            Done.
            """;
        Assert.Equal("before 2", Interpret(src));
        Assert.Equal(Interpret(src), Compile(src));
    }

    // A task handing on a function's RESULT does not hand on the function: `cast f1 on (…)` as an
    // argument was counted as changing f1, and the task was refused (2026-11-19, fuzz_cufet.py).
    [Fact]
    public void Task_HandingOnACallsResult_IsNotChangingTheFunction()
    {
        const string src = """
            Bind series of number or failure to f0, given (the series of number p0, the series of number p1):
                Return p0.
            Done.
            Bind series of number or failure to f1, given (the series of text p0):
                Define v3 as (a series of number).
                Try to:
                    Insert "x" into p0.
                Done.
                In case of failure:
                    State p0.
                Done.
                Return (cast f0 on (v3, (a series of number)) but on failure (a series of number)).
            Done.
            Pull a rabbit.
                Define ch27 as a channel of series of number.
                Have rabbit start a task:
                    Send (cast f0 on ((cast f1 on ((a series of text)) but on failure (a series of number)), (a series of number with (1, 2))) but on failure (a series of number)) through ch27.
                    Close ch27.
                Done.
                State (the delivery from ch27) but void is (a series of number).
            Done.
            Pull a rabbit.
                Define v28 as (cast f1 on ((a series of text)) but on failure (a series of number)).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ★ `State (the delivery from …)` worked out its value INSIDE the output lock, so a task that
    // printed before it sent waited for the lock while the main thread waited for the send: compiled,
    // it hung on every run (2026-11-19, found by docs/soundness/model/fuzz_cufet.py).
    [Fact]
    public void StatingADelivery_WhileTheTaskPrints_DoesNotHang()
    {
        const string src = """
            Pull a rabbit.
                Define results as a channel of number.
                Have rabbit start a task:
                    State "working".
                    Send 1 through results.
                    Close results.
                Done.
                State (the delivery from results) but void is 0.
            Done.
            """;
        Assert.Equal("working|1", string.Join("|", InterpretRaw(src).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r'))));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ★ A task that fails closes every channel it captured, so a wait on one ends with void and the
    // program reaches `Done.`, where the fault is reported. Interpreted it crashed with a .NET
    // "channel deadlock" and lost the message; compiled it hung (2026-11-19, fuzz_cufet.py).
    [Fact]
    public void ATaskThatFailsBeforeItSends_ClosesItsChannels()
    {
        const string src = """
            Pull a rabbit.
                Define results as a channel of number.
                Have rabbit start a task:
                    Define empty as a series of number.
                    State item 1 of empty.
                    Send 1 through results.
                    Close results.
                Done.
                State (the delivery from results) but void is 0.
            Done.
            """;
        var e = Assert.Throws<RuntimeException>(() => InterpretRaw(src));
        Assert.Contains("There's no item 1", e.Message);
        AssertFaultOracle(src);
    }
    // What comes after the task or the channel is said of the result or the delivery (2026-12-27).
    [LinuxFact]
    public void AResultAndADelivery_ComparedAndAddedTo_WithoutParentheses()
    {
        const string src = """
            Define wire as a channel of number.
            Pull a rabbit.
                Have rabbit start a task as left, return 5.
                Have rabbit start a task as right, return 7.
                If the awaited result of left is less than the awaited result of right, state "right".
                State the awaited result of left + the awaited result of right.
                Send the awaited result of left through wire.
                Send 9 through wire.
                Close wire.
            Done.
            State the delivery from wire but void is 0.
            While the delivery from wire is not void, state "one more".
            State the delivery from wire but void is 0.
            """;
        Assert.Equal("right\n12\n5\none more\n0", InterpretRaw(src).Replace("\r\n", "\n").Trim());
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }
}
