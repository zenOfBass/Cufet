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
public class PipelineStreamTests : PipelineTestBase
{

    [Fact]
    public void With_ReadLine_EofIsVoid_MatchesInterpreter()
    {
        // read a line from a stream → voidable text; void at end-of-stream (a present empty line
        // is "", not void).
        AssertFileOracle("""
            Try to:
                With the file "{PATH}" open for writing as out:
                    write "only-line" to out.
                Done.
                With the file "{PATH}" open for reading as inp:
                    Define a1 as read a line from inp.
                    Define a2 as read a line from inp.
                    If a1 is void, state "1-void". Otherwise, state a1.
                    If a2 is void, state "2-void". Otherwise, state a2.
                Done.
            Done.
            In case of failure:
                State "failed: " joined to the message of the failure.
            Done.
            """);
    }

    [Fact]
    public void With_WriteThenReturn_FlushesOnAllExits_MatchesInterpreter()
    {
        // The data-loss proof: a write inside a With block must be flushed+closed on EVERY exit —
        // normal end, return-out-of-block, propagated-failure, and Try-failure-goto. A skipped
        // fclose would lose the buffered write; reading the file back proves it landed.
        // ⚠ Since 2026-11-27 a `With` has to sit inside a Try, and `or pass the failure off` is not
        // written inside one, so the "propagated" exit is a failure caught in the function and handed
        // on with `Return a failure.` — the block is still left by a failure partway through.
        AssertFileOracle("""
            Bind text to write-then-return, given (the text loc):
                Try to:
                    With the file loc open for writing as out:
                        write "RETURN-DATA" to out.
                        return "bailed".
                    Done.
                Done.
                In case of failure:
                    Return "open failed".
                Done.
                return "normal".
            Done.
            State cast write-then-return on ("{PATH}").
            State (read all from the file "{PATH}" but on failure "LOST").

            Bind text or failure to write-then-propagate, given (the text loc):
                Try to:
                    With the file loc open for writing as out:
                        write "PROPAGATE-DATA" to out.
                        Define x as read all from the file "no-such-qq.txt".
                        write " unreached" to out.
                        return "ok".
                    Done.
                Done.
                In case of failure:
                    Return a failure.
                Done.
                return "normal".
            Done.
            Try to:
                State cast write-then-propagate on ("{PATH2}").
            Done.
            In case of failure:
                State "caught".
            Done.
            State (read all from the file "{PATH2}" but on failure "LOST").

            Try to:
                With the file "{PATH3}" open for writing as out:
                    write "TRYGOTO-DATA" to out.
                    Define y as read all from the file "no-such-qq.txt".
                    write " unreached" to out.
                Done.
            Done.
            In case of failure:
                State "try-caught".
            Done.
            State (read all from the file "{PATH3}" but on failure "LOST").
            """);
    }

    [Fact]
    public void With_NestedReturn_ClosesBothLifo_MatchesInterpreter()
    {
        // A return out of a nested With closes both files (LIFO); code after the inner block is
        // unreached, so the outer file holds only what was written before the inner block.
        AssertFileOracle("""
            Bind text to nested, given (the text locone, the text loctwo):
                Try to:
                    With the file locone open for writing as outA:
                        write "AAA" to outA.
                        With the file loctwo open for writing as outB:
                            write "BBB" to outB.
                            return "inner".
                        Done.
                        write " unreachedA" to outA.
                    Done.
                Done.
                In case of failure:
                    Return "open failed".
                Done.
                return "normal".
            Done.
            State cast nested on ("{PATH}", "{PATH2}").
            State (read all from the file "{PATH}" but on failure "LOST-A").
            State (read all from the file "{PATH2}" but on failure "LOST-B").
            """);
    }

    [Fact]
    public void Stdin_ReadLineAndLines_MatchesInterpreter()
    {
        // `the input` is stdin; read a line + read all lines consume it. Both backends fed the
        // same input via the harness.
        const string src = """
            Define first as read a line from the input.
            State "first: " joined to (first but void is "EOF").
            Define rest as read all lines from the input.
            State the number of rest.
            For each ln in rest, repeat:
                State "got: " joined to ln.
            Done.
            """;
        Assert.Equal(InterpretRaw(src, "hello\nworld\nthree\n"), CompileRaw(src, "hello\nworld\nthree\n"));
    }

    // ── `the output` — standard output as a writable stream ───────────────────────
    //
    // ★★ The other half of `the input`, and the only thing that was missing: `State` always ends
    // a line, so nothing could write PART of one. Everything it is built from — the statement, the
    // type, the direction check — already existed for file streams.

    [Fact]
    public void Output_WritesWithoutEndingTheLine_MatchesInterpreter()
    {
        const string src = """
            Write "one" to the output.
            Write " two" to the output.
            State " three".
            """;
        // ⚠ RAW. This is a test about which bytes come out, so normalizing them first would
        // remove the thing being measured — one line, not three.
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
        Assert.StartsWith("one two three", InterpretRaw(src));
    }

    /// <remarks>
    /// ★★ THE REASON `the output` FLUSHES. A prompt is written, then the program BLOCKS on a read;
    /// if the write is sitting in a buffer, the reader is staring at nothing while the program
    /// waits for them. It is why `terminals`'s `put` was an axiom that called `fflush` by hand,
    /// and the stream now owes the same promise.
    ///
    /// ⚠ What this can and cannot see: the harness feeds stdin from a string, so nothing here
    /// would DEADLOCK if the flush were dropped — what it pins is that the prompt is in the output
    /// at all and in the right order, on both backends.
    /// </remarks>
    [Fact]
    public void Output_PromptThenRead_KeepsTheOrder_MatchesInterpreter()
    {
        const string src = """
            Write "name> " to the output.
            Define who as read a line from the input.
            State (who but void is "nobody").
            """;
        Assert.Equal(InterpretRaw(src, "ada" + (char)10), CompileRaw(src, "ada" + (char)10));
        Assert.StartsWith("name> ada", InterpretRaw(src, "ada" + (char)10));
    }

    /// <remarks>
    /// ★★★ THE FLUSH, PINNED BY READING THE PROMPT BEFORE ANSWERING IT. The test above cannot
    /// see it: a batch capture reads everything after the process exits, and exit flushes the
    /// buffer anyway — so dropping the flush left all four of those green. MEASURED by sabotage
    /// 2026-09-22, which is the only reason this test exists.
    ///
    /// ★ What a flush actually buys is TIMING, so the only way to test it is to be the person at
    /// the keyboard: write nothing to the child, and insist the prompt has already arrived. With
    /// stdout redirected it is block-buffered, so six unflushed bytes will not show up — the
    /// failing direction is decided, not racy.
    ///
    /// ⚠ Both backends, because they flush by different means: the interpreter calls Flush on the
    /// stream it was handed, the compiled program calls fflush when the FILE* is stdout.
    /// </remarks>
    [Fact]
    public void Output_PromptArrivesBeforeTheAnswerIsTyped_OnBothBackends()
    {
        const string src = """
            Write "name> " to the output.
            Define who as read a line from the input.
            State (who but void is "nobody").
            """;

        var file = Path.Combine(TestScratch.Root, "prompt-" + Guid.NewGuid().ToString("N") + ".cufe");
        File.WriteAllText(file, src);
        var binary = CompileToBinary(src);
        try
        {
            AssertPromptComesFirst(CufetBinary.Path, file);
            AssertPromptComesFirst(binary, null);
        }
        finally
        {
            try { File.Delete(file); }   catch { }
            try { File.Delete(binary); } catch { }
        }
    }

    /// <summary>Starts a program, insists on the prompt, and only then answers it.</summary>
    private static void AssertPromptComesFirst(string command, string? argument)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(command)
        {
            RedirectStandardOutput = true,
            RedirectStandardInput  = true,
            UseShellExecute        = false,
        };
        if (argument is not null) psi.ArgumentList.Add(argument);

        using var proc = System.Diagnostics.Process.Start(psi)!;

        // ⚠ Exactly the prompt's length. Asking for more would block waiting for the answer this
        // has not sent yet, which would fail a WORKING program.
        var buffer  = new char[6];
        var reading = Task.Run(() => proc.StandardOutput.ReadBlock(buffer, 0, buffer.Length));

        if (!reading.Wait(TimeSpan.FromSeconds(20)))
        {
            try { proc.Kill(entireProcessTree: true); } catch { }
            Assert.Fail($"{Path.GetFileName(command)}: the prompt never arrived — it is sitting in a "
                      + "buffer while the program waits for input that a person could not know to type.");
        }

        Assert.Equal("name> ", new string(buffer, 0, reading.Result));

        proc.StandardInput.Write("ada" + (char)10);
        proc.StandardInput.Close();
        Assert.Contains("ada", proc.StandardOutput.ReadToEnd());
        proc.WaitForExit(20_000);
    }

    /// <remarks>
    /// ⚠ A TERMINATOR and DATA are different things, and this is where a reader meets that for
    /// the first time. `State` ends its line the way the platform does — CRLF on Windows — while a
    /// newline INSIDE a text is a byte the program chose and is passed through untouched. The two
    /// backends must agree about both, which is the whole of the rule the runtime already states.
    /// </remarks>
    [Fact]
    public void Output_ADataNewline_IsNotATerminator_MatchesInterpreter()
    {
        const string src = """
            Write "a\nb" to the output.
            State "".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
        Assert.StartsWith("a" + (char)10 + "b", InterpretRaw(src));
    }

    /// <remarks>★ What follows a read is done to what was read: it was done to the input itself, and
    /// refused (2026-12-30). Void converts to void, so one `but void is` answers for both.</remarks>
    [Fact]
    public void ANumber_IsReadInOneLine()
    {
        const string src = """
            Define hops as read a line from the input converted to number but void is 0.
            State hops.
            Define again as (read a line from the input) converted to number but void is -1.
            State again.
            Define shout as read a line from the input is void.
            State shout.
            Define rest as read all lines from the input sorted.
            State rest.
            State read a line from the input converted to number but void is -2.
            """;
        const string typed = "7\nabc\nhello\npear\napple\n";
        Assert.Equal("7\n-1\nfalse\n(apple, pear)\n-2", Interpret(src, typed));
        Assert.Equal(InterpretRaw(src, typed), CompileRaw(src, typed));
    }

    [Fact]
    public void ATextThatMayNotBeThere_ConvertsToANumber()
    {
        const string src = """
            Define ages as a map with ("ann": "12", "bob": "x").
            For each who in a series with ("ann", "bob", "cy"), repeat:
                State ((the entry for who in ages) converted to number) but void is 0.
            Done.
            Define words as read all from the input split by " ".
            State words.
            """;
        Assert.Equal("12\n0\n0\n(one, two)", Interpret(src, "one two"));
        Assert.Equal(InterpretRaw(src, "one two"), CompileRaw(src, "one two"));
    }

    [Fact]
    public void AStreamInAField_IsReadInOneLine()
    {
        const string src = """
            Define object well with (the readable stream of text source).
            Define hole as a new well { the source the input }.
            State read a line from hole's source converted to number but void is 0.
            Bind voidable text to next, given (the readable stream of text src):
                Return read a line from src.
            Done.
            State cast next on (the input) but void is "none".
            """;
        Assert.Equal("7\nabc", Interpret(src, "7\nabc\n"));
        Assert.Equal(InterpretRaw(src, "7\nabc\n"), CompileRaw(src, "7\nabc\n"));
    }

    /// <remarks>
    /// ★ The direction check was already there for file streams, so `the output` inherits it — no
    /// code was written to refuse this. The test exists because inheriting a refusal is exactly
    /// the kind of thing that is true until somebody adds a special case.
    /// </remarks>
    [Fact]
    public void Output_CannotBeReadFrom()
    {
        var refused = Assert.ThrowsAny<Exception>(
            () => Interpret("Define line as read a line from the output."));
        Assert.Contains("readable stream of text", refused.Message);
    }

    // ── Slice 9C: subprocess (run) + pipes ──
    // POSIX-only (fork/exec/pipe/waitpid). LINUX-ONLY tests: on Windows the compiled binary can't
    // build (mingw has no fork), so skip — on CI Linux both interpreter (.NET) and binary run in
    // the same environment, so command resolution matches. Commands stay trivial + deterministic
    // (echo/true/false/cat/printf) so the output is environment-independent.

    [LinuxFact]
    public void Subprocess_Run_MatchesInterpreter()
    {
        // Launch-failure vs ran-but-nonzero: `false` is a SUCCESS record with exit-code 1; a
        // nonexistent command is a launch FAILURE (→ but-on-failure / the OS-error bridge).
        const string src = """
            Try to:
                Define r as run "echo" with arguments ("hello world").
                State "output=[" joined to (the output of r) joined to "]".
                State "exit=" joined to (the exit-code of r converted to text).
                State "errlen=" joined to (the length of (the errors of r) converted to text).
                Define t as run "true".
                State "true-exit=" joined to (the exit-code of t converted to text).
                Define f as run "false".
                State "false-exit=" joined to (the exit-code of f converted to text).
            Done.
            In case of failure:
                State "launch-failed".
            Done.
            Define fb as run "no-such-command-zzz" but on failure (a record with (the errors "", the exit-code 0, the output "LAUNCHFAIL")).
            State the output of fb.
            Try to:
                Define x as run "no-such-command-zzz".
                State the output of x.
            Done.
            In case of failure:
                State "cat: " joined to (the category of the failure but void is "none").
                State "msg: " joined to the message of the failure.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Subprocess_RunWithArgumentSeries_MatchesInterpreter()
    {
        // `with arguments <series>` — the list is decided at RUN time, so the C argv is an arena
        // block sized from the series rather than an array literal. Covers all three emitters that
        // build one: the capturing form, a PIPE STAGE, and the launching statement.
        //
        // ★★ The pipe stage is the one that mattered. The interpreter builds a stage's arguments in
        // its own loop in Interpreter.Pipes.cs, separately from the standalone form, so it went on
        // passing NO arguments after the standalone form learned the series — while the compiler,
        // whose stages share one argv builder, was already right. A divergence only the oracle sees.
        const string src = """
            Try to:
                Define argv as a series of text with ("hello", "world").
                Define r as run "echo" with arguments argv.
                State "output=[" joined to (the output of r trimmed) joined to "]".

                Define built as a series of text.
                Insert "one" into built.
                Insert "two" into built.
                Define r2 as run "echo" with arguments built | run "cat".
                State "piped=[" joined to (the output of r2 trimmed) joined to "]".

                Define none as a series of text.
                Define t as run "true" with arguments none.
                State "empty-exit=" joined to (the exit-code of t converted to text).
            Done.
            In case of failure:
                State "launch-failed".
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));

        // ⚠⚠ The LAUNCHING form cannot be compared, and this is a fact about the two HARNESSES
        // rather than about the backends. It hands the child this program's own stdout: interpreted,
        // that is the real console and not the TextWriter InterpretRaw injects, so the harness never
        // sees the line; compiled, CompileRaw captures the binary's stdout and the child inherits
        // exactly that, so it does. Putting one inside the compared source made the oracle report a
        // divergence that was never in the language.
        //
        // ⚠ It failed only on CI. This test returns early off Linux, so on a Windows machine it is
        // a no-op that reports as passing — "the filter went green" is not evidence it ran.
        const string launched = """
            Try to:
                Define argv as a series of text with ("hello", "world").
                Run "echo" with arguments argv.
            Done.
            In case of failure:
                State "launch-failed".
            Done.
            """;
        Assert.Equal("hello world\n", CompileRaw(launched));
    }

    [LinuxFact]
    public void Subprocess_Pipe_MatchesInterpreter()
    {
        // run X | run Y: every stage at once, stdout → next stdin as it comes, pipefail exit
        // (rightmost nonzero), stderr in stage order; a stage's launch failure fails the whole pipe.
        const string src = """
            Try to:
                Define r as run "echo" with arguments ("hello") | run "cat".
                State "piped=[" joined to (the output of r) joined to "]".
                Define r2 as run "printf" with arguments ("one\ntwo\nthree\n") | run "cat".
                State "lines=" joined to (the number of (the output of r2 split by "\n") converted to text).
                Define r3 as run "true" | run "false".
                State "pipefail-exit=" joined to (the exit-code of r3 converted to text).
            Done.
            In case of failure:
                State "pipe-failed".
            Done.
            Try to:
                Define r4 as run "no-such-zzz" | run "cat".
                State the output of r4.
            Done.
            In case of failure:
                State "pipe-launch-failed: " joined to the message of the failure.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Subprocess_BarePipeStatement_MatchesInterpreter()
    {
        // Bare `run X | run Y.` statement → final stdout goes to stdout (the shell pattern).
        const string src = """
            run "echo" with arguments ("streamed to stdout") | run "cat".
            State "after".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── Streaming pipes: what running every stage at once has to answer ─────────────────────────
    //
    // ★ Each asserts the expected text AND that the two backends agree, because agreeing alone would
    // pass two backends that are wrong the same way. A buffered pipe HANGS on the first two (`yes`
    // never ends), which is the failure these exist to catch.

    [LinuxFact]
    public void Subprocess_PipeWhoseEndStopsReading_Finishes_AndTheStoppedStageDoesNotCount()
    {
        // `yes` is stopped once `head` has ended. Its status — SIGPIPE's 141, had it found out for
        // itself — is not the pipe's: it ended for the pipe's sake.
        const string src = """
            Try to:
                Define r as run "yes" | run "head" with arguments ("-n", "2").
                State "output=[{the output of r}] exit={the exit-code of r}".
            Done.
            In case of failure:
                State "failed".
            Done.
            """;
        string interpreted = InterpretRaw(src);
        Assert.Equal("output=[y\ny\n] exit=0\n", interpreted);
        Assert.Equal(interpreted, CompileRaw(src));
    }

    [LinuxFact]
    public void Subprocess_PipeStatementWhoseEndStopsReading_Finishes()
    {
        const string src = """
            Try to:
                Run "yes" | run "head" with arguments ("-n", "3").
            Done.
            In case of failure:
                State "failed".
            Done.
            State "after".
            """;
        string interpreted = InterpretRaw(src);
        Assert.Equal("y\ny\ny\nafter\n", interpreted);
        Assert.Equal(interpreted, CompileRaw(src));
    }

    [LinuxFact]
    public void Subprocess_AStageThatIgnoresSigpipe_IsStoppedTheSameWay()
    {
        // ★ The case that decided the design: a program that ignores SIGPIPE gets a write error
        // instead, and exits 1 by its own choice. Straight OS pipes would have left that 1 in the
        // compiled pipe's exit-code; handing each stage's output on through the parent lets both
        // backends see the hop fail and stop the stage themselves.
        const string src = """
            Try to:
                Define r as run "python3" with arguments ("-c", "import signal\nsignal.signal(signal.SIGPIPE, signal.SIG_IGN)\nwhile True: print('y', flush=True)") | run "head" with arguments ("-n", "1").
                State "output=[{the output of r}] exit={the exit-code of r}".
            Done.
            In case of failure:
                State "failed: {the message of the failure}".
            Done.
            """;
        string interpreted = InterpretRaw(src);
        Assert.Equal("output=[y\n] exit=0\n", interpreted);
        Assert.Equal(interpreted, CompileRaw(src));
    }

    [LinuxFact]
    public void Subprocess_AStageThatEndsOnItsOwn_StillCounts()
    {
        // `false` writes nothing and ends before `true` does: not stopped, so its 1 is the pipe's.
        const string src = """
            Try to:
                Define r as run "false" | run "true".
                State "exit={the exit-code of r}".
            Done.
            In case of failure:
                State "failed".
            Done.
            """;
        string interpreted = InterpretRaw(src);
        Assert.Equal("exit=1\n", interpreted);
        Assert.Equal(interpreted, CompileRaw(src));
    }

    [LinuxFact]
    public void Subprocess_PipeErrors_AreJoinedInStageOrder()
    {
        // Both stages write to their errors, and the second may well get there first now that they
        // run at once. `errors` still reads stage by stage.
        const string src = """
            Try to:
                Define r as run "cat" with arguments ("missing-one") | run "cat" with arguments ("-", "missing-two").
                State "errors=[{the errors of r}] exit={the exit-code of r}".
            Done.
            In case of failure:
                State "failed".
            Done.
            """;
        string interpreted = InterpretRaw(src);
        Assert.Equal("errors=[cat: missing-one: No such file or directory\ncat: missing-two: No such file or directory\n] exit=1\n", interpreted);
        Assert.Equal(interpreted, CompileRaw(src));
    }

    [LinuxFact]
    public void Subprocess_AStageThatCannotStart_FailsThePipe_BeforeAnyStageBeforeItRuns()
    {
        // Started last to first: `no-such-zzz` is found missing before `touch` is ever started, so
        // the marker is never made. `wc`, started before it, has had no input and is stopped
        // without printing anything. Started first to last, `touch` would run before the failure
        // was known — and a first stage is the one that can read this program's own input.
        string marker = Path.Combine(Path.GetTempPath(), "cufet-pipe-marker-" + Guid.NewGuid().ToString("N"));
        string src = $$"""
            Try to:
                Run "touch" with arguments ("{{marker}}") | run "no-such-zzz" | run "wc" with arguments ("-l").
            Done.
            In case of failure:
                State "caught: {the message of the failure}".
            Done.
            """;
        try
        {
            string interpreted = InterpretRaw(src);
            Assert.Equal("caught: the program 'no-such-zzz' was not found\n", interpreted);
            Assert.False(File.Exists(marker), "interpreted, the stage before the missing one was started");
            Assert.Equal(interpreted, CompileRaw(src));
            Assert.False(File.Exists(marker), "compiled, the stage before the missing one was started");
        }
        finally { File.Delete(marker); }
    }

    [LinuxFact]
    public void Subprocess_PipeFromAList_RunsAsAWrittenPipeDoes()
    {
        // `run <series of series of text>`: a pipe whose programs are known only when it runs, as a
        // shell's typed line is. As a value, as a statement, fed with `with input`, and with an end
        // that stops reading.
        const string src = """
            Define stages as a series of series of text.
            Insert (a series of text with ("seq", "1", "9")) into stages.
            Insert (a series of text with ("grep", "-v", "3")) into stages.
            Insert (a series of text with ("wc", "-l")) into stages.
            Define endless as a series of series of text.
            Insert (a series of text with ("yes")) into endless.
            Insert (a series of text with ("head", "-n", "2")) into endless.
            Define shout as a series of series of text.
            Insert (a series of text with ("tr", "a-z", "A-Z")) into shout.
            Try to:
                Define counted as run stages.
                State "counted=[{the output of counted}] exit={the exit-code of counted}".
                Run stages.
                Run endless.
                Define shouted as run shout with input "fed in".
                State "shouted=[{the output of shouted}]".
            Done.
            In case of failure:
                State "failed: {the message of the failure}".
            Done.
            """;
        string interpreted = InterpretRaw(src);
        Assert.Equal("counted=[8\n] exit=0\n8\ny\ny\nshouted=[FED IN]\n", interpreted);
        Assert.Equal(interpreted, CompileRaw(src));
    }

    // ── CONC.A+B: threads + structured join + thread-local arena + channels ──
    // LINUX-ONLY (pthreads; mingw has no fork/threads). The interpreter is NOT a bit-oracle here
    // (cooperative → it deadlocks/masks races), so we assert the DETERMINISTIC INVARIANT the
    // parallel result must satisfy regardless of interleaving — not Compile == Interpret.

    [LinuxFact]
    public void Concurrency_ParallelSum_AggregateInvariant()
    {
        // N tasks each send their i into a channel; main collects N and sums. Order-independent:
        // total == 1+2+…+8 == 36, whatever order the threads actually run.
        const string src = """
            Pull a rabbit.
                Define ch as a channel of number.
                Define n as 8.
                For each i in the range 1 to n, repeat:
                    Have rabbit start a task:
                        Send i through ch.
                    Done.
                Done.
                Define total as 0.
                For each k in the range 1 to n, repeat:
                    Define d as the delivery from ch.
                    total becomes total + (d but void is 0).
                Done.
                State total.
                Close ch.
            Done.
            """;
        Assert.Equal("36", Compile(src));
    }

    [LinuxFact]
    public void Concurrency_DeepCopyAtSpawn_ClosesParentMutationRace()
    {
        // The parent mutates a captured variable AFTER spawning; deep-copy-at-spawn means the task
        // sees its spawn-time snapshot (5), not the parent's later 999. (The cooperative interpreter
        // masks this race and would yield 999 — the divergence true parallelism exposes.)
        const string src = """
            Pull a rabbit.
                Define ch as a channel of number.
                Define x as 5.
                Have rabbit start a task:
                    Send x through ch.
                Done.
                x becomes 999.
                Define d as the delivery from ch.
                State d but void is -1.
            Done.
            """;
        Assert.Equal("5", Compile(src));
    }

    [LinuxFact]
    public void Concurrency_FanOut_WorkQueue_EachItemProcessedOnce()
    {
        // The correctness invariant: 20 items each processed exactly once by SOME worker ⇒ the
        // fanned-in sum is 2·(1+…+20) == 420, whatever the (nondeterministic) work distribution.
        // Proves the shared-channel dequeue under N-worker contention never double-delivers or drops.
        Assert.Equal("420", Compile(FanOutWorkQueue));
    }

    [LinuxFact]
    public void Concurrency_FanOut_WorkQueue_MemorySafety_ASan()
    {
        // The sharpest memory test: N workers contending on one channel + a results channel + a
        // collector series, all under ASan/LSan. close-with-contention wakes every blocked worker
        // (broadcast → void → exit), the structured join reaps all five tasks, every channel/arena
        // frees. Zero leaks / UAF, and the aggregate invariant still holds.
        Assert.Equal("420", CompileSanitized(FanOutWorkQueue));
    }

    // ── Arc 1A: book substrate + exact-decimal math + `sorted` ──
    // Books are builtin + compile-time-resolved. These are ordinary Compile == Interpret oracle
    // tests and run on BOTH platforms (no POSIX). Math totals are exact-decimal (bit-identical to
    // the interpreter's decimal overloads); `sorted` is a stable natural/by-field sort.

    [Fact]
    public void Book_Math_ExactFunctions()
    {
        const string src = """
            Pull a book on math.
                State math's floor of 3.99.
                State math's floor of -3.1.
                State math's ceiling of 3.01.
                State math's ceiling of -3.9.
                State math's round of 2.5.
                State math's round of -2.5.
                State math's round of 2.4.
                State math's absolute-value of -7.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }
}
