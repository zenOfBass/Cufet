using System.Diagnostics;
using System.ComponentModel;

namespace Cufet.Interpreter;

public sealed partial class Interpreter
{
    // Implicit pipe channels — set around each stage's execution, null outside a pipe.
    // Sequential (buffered) v1: producer fills outputChan to completion, then consumer drains it.
    private ChannelValue? _pipeInputChan;
    private ChannelValue? _pipeOutputChan;

    private void ExecutePipe(PipeExpression pipe)
    {
        var stages = FlattenPipe(pipe);

        if (stages.TrueForAll(s => s is RunExpression))
            ExecuteSubprocessPipe(stages, pipe.Line);
        else
            ExecuteTaskPipe(stages, pipe.Line);
    }

    // ── Task pipe ────────────────────────────────────────────────────────────────
    // Runs N stages sequentially: producer fills an output channel, then consumer drains it.
    // N stages need N-1 channels (one between each adjacent pair).

    private void ExecuteTaskPipe(List<IExpression> stages, int line)
    {
        var channels = Enumerable.Range(0, stages.Count - 1).Select(_ => new ChannelValue(null)).ToList();

        var savedInput  = _pipeInputChan;
        var savedOutput = _pipeOutputChan;

        try
        {
            for (int i = 0; i < stages.Count; i++)
            {
                _pipeInputChan  = i == 0               ? null           : channels[i - 1];
                _pipeOutputChan = i == stages.Count - 1 ? null           : channels[i];

                var funcVal = Evaluate(stages[i]);
                if (funcVal is not FunctionValue func)
                    throw new RuntimeException(
                        $"Pipe stage {i + 1} is not a function (line {line}).");

                ExecuteCall(func, $"pipe stage {i + 1}", [], line);

                // Signal to the next stage that no more values are coming.
                if (i < channels.Count)
                    channels[i].Close(++_channelStamp);
            }
        }
        finally
        {
            _pipeInputChan  = savedInput;
            _pipeOutputChan = savedOutput;
        }
    }

    // ── Subprocess pipe ──────────────────────────────────────────────────────────
    // `run A | run B | …`: every stage at once, each one's output handed to the next as it comes.

    private void ExecuteSubprocessPipe(List<IExpression> stages, int line) =>
        RunSubprocessPipeline(stages, line, live: true);

    private object EvaluatePipeExpr(PipeExpression pipe)
    {
        var stages = FlattenPipe(pipe);
        if (stages.TrueForAll(s => s is RunExpression))
            return EvaluateSubprocessPipeExpr(stages, pipe.Line);
        throw new RuntimeException(
            $"Task pipes cannot be used as values (line {pipe.Line}) — only 'run A | run B' subprocess pipes can be used in expression position.");
    }

    // Returns the same RecordValue shape as EvaluateRunExpr so both single and piped 'run'
    // expressions are handled identically by all downstream machinery.
    private object EvaluateSubprocessPipeExpr(List<IExpression> stages, int line)
    {
        var (output, errors, exitCode) = RunSubprocessPipeline(stages, line, live: false);
        return new RecordValue(
            [],
            [
                ("errors",    (object)errors),
                ("exit-code", (object)(decimal)exitCode),
                ("output",    (object)output),
            ]
        );
    }

    /// <summary>
    /// Runs a pipe of programs, all at once, the way a shell does. <paramref name="live"/> is the
    /// statement form: the last program's output and every program's errors go out as they arrive,
    /// and nothing is kept. Otherwise both are kept and handed back, the errors joined in stage
    /// order whatever order they arrived in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★★ <b>Each program's output passes through THIS process on its way to the next one</b>, and
    /// that is what lets the two backends agree on a pipe whose end stops reading
    /// (<c>yes | head -1</c>). When the next program has ended, handing it more output fails; the
    /// program that wrote it is then STOPPED, and its exit status does not count, because it ended
    /// for the pipe's sake rather than its own. Straight OS-to-OS pipes would leave the writer to
    /// find out for itself, and how it finds out is the platform's: SIGPIPE on Linux (status 141),
    /// a write error and any exit code it likes on Windows, exit 1 for a program that ignores
    /// SIGPIPE. The compiled runtime (<c>cufet_run_pipeline</c>) passes output through itself for
    /// the same reason, and decides "stopped" by the same test.
    /// </para>
    /// <para>
    /// A program that never writes again after the next one ends is not stopped: it finishes, and its
    /// status counts. A shell's pipeline waits for every stage too.
    /// </para>
    /// <para>
    /// ★ <b>Started last to first.</b> When one cannot be started, the stages before it have never
    /// run — and the first stage is the one that can read this program's own input, or act before
    /// the failure is known. The stages after it were started, but are waiting on input nobody has
    /// given them, and are stopped with none.
    /// </para>
    /// </remarks>
    private (string Output, string Errors, int ExitCode) RunSubprocessPipeline(List<IExpression> stages, int line, bool live)
    {
        // ⚠ The FIRST stage may say `with input`, and every later one may not — the checker refuses
        // that, because a later stage is already fed by the one before it and a program has one
        // stdin. Seeding the first stage from it is the whole of `cmd < file | other`.
        string? firstInput = stages.Count > 0 && stages[0] is RunExpression { Input: not null } fed
            ? (string)Evaluate(fed.Input!)
            : null;

        // Every program and argument is worked out before anything starts, left to right.
        int n = stages.Count;
        var programs  = new string[n];
        var arguments = new string[n][];
        for (int i = 0; i < n; i++)
        {
            var run = (RunExpression)stages[i];
            programs[i]  = (string)Evaluate(run.Program);
            arguments[i] = RunArguments(run.Args, run.ArgsSeries);
        }
        return RunPrograms(programs, arguments, firstInput, line, live);
    }

    /// <summary>
    /// <c>run &lt;series of series of text&gt;</c>: a pipe whose programs are known only when the
    /// program runs, each inner series one program and its arguments. Run as a written pipe is.
    /// </summary>
    /// <remarks>
    /// ⚠ The two ways a list can name nothing to run are failures, as a program that is not there
    /// is, because neither can be known before the program runs. The compiled runtime words them
    /// identically (<c>cufet_run_pipe_list</c>).
    /// </remarks>
    private (string Output, string Errors, int ExitCode) RunPipeList(CufetSeries list, string? firstInput, int line, bool live)
    {
        var stages = list.Select(stage => ((CufetSeries)stage).Select(word => (string)word).ToArray()).ToArray();
        if (stages.Length == 0)
            throw new FailureUnwind(new FailureValue("a pipe from a list has no programs in it", "not-found"));
        for (int i = 0; i < stages.Length; i++)
            if (stages[i].Length == 0)
                throw new FailureUnwind(new FailureValue($"program {i + 1} of the pipe has no name", "not-found"));
        return RunPrograms(stages.Select(s => s[0]).ToArray(), stages.Select(s => s[1..]).ToArray(), firstInput, line, live);
    }

    private (string Output, string Errors, int ExitCode) RunPrograms(string[] programs, string[][] arguments, string? firstInput, int line, bool live)
    {
        int n = programs.Length;
        var procs = new Process?[n];
        try
        {
            for (int i = n - 1; i >= 0; i--)
                procs[i] = StartPipeStage(programs[i], arguments[i], feedsStdin: i > 0 || firstInput != null, line);
        }
        catch
        {
            foreach (var started in procs)
                if (started is not null) StopStage(started, wait: true);
            foreach (var started in procs) started?.Dispose();
            throw;
        }

        try
        {
            var cut     = new bool[n];          // stopped because the next stage had ended
            var errors  = new System.Text.StringBuilder[n];
            var output  = new System.Text.StringBuilder();
            var writing = new object();         // live: one writer at a time onto _out and _err
            var work    = new List<Task>();

            if (firstInput is not null)
            {
                var first = procs[0]!;
                work.Add(Task.Run(() =>
                {
                    // A first stage that ends without reading all of its input is not an error.
                    try { first.StandardInput.Write(firstInput); first.StandardInput.Close(); }
                    catch (IOException) { }
                    catch (ObjectDisposedException) { }
                }));
            }

            for (int i = 0; i < n - 1; i++)
            {
                int stage = i;
                work.Add(Task.Run(() => cut[stage] = HandOn(procs[stage]!, procs[stage + 1]!)));
            }

            for (int i = 0; i < n; i++)
            {
                var sb = errors[i] = new System.Text.StringBuilder();
                var reader = procs[i]!.StandardError;
                work.Add(Task.Run(() => Drain(reader, chunk =>
                {
                    if (live) lock (writing) _err.Write(chunk);
                    else sb.Append(chunk);
                })));
            }

            var lastOut = procs[n - 1]!.StandardOutput;
            work.Add(Task.Run(() => Drain(lastOut, chunk =>
            {
                if (live) lock (writing) _out.Write(chunk);
                else output.Append(chunk);
            })));

            bool interrupted = false;
            while (!procs.All(p => p!.HasExited))
            {
                // ★ A program in charge of its own interrupts is not in charge of its CHILDREN’s. The
                // terminal delivered the signal to them too, and what they do about it is their own
                // business — a shell waits for them to go, which is what bash does. Killing them here
                // would override their own answer. A program that does not handle interrupts has
                // every stage stopped, as a single `run` has its one child stopped.
                if (_interruptRequested && !_programHandlesInterrupts)
                {
                    foreach (var p in procs) StopStage(p!, wait: false);
                    interrupted = true;
                    break;
                }
                procs[n - 1]!.WaitForExit(20);
            }
            foreach (var p in procs) p!.WaitForExit();
            Task.WaitAll([.. work]);
            if (interrupted) throw new InterruptUnwind();

            // pipefail: the last non-zero status, from a stage that ended on its own.
            int exitCode = 0;
            for (int i = 0; i < n; i++)
                if (!cut[i] && procs[i]!.ExitCode != 0)
                    exitCode = procs[i]!.ExitCode;

            return (output.ToString(), string.Concat(errors.Select(e => e.ToString())), exitCode);
        }
        finally
        {
            foreach (var p in procs) p?.Dispose();
        }
    }

    private Process StartPipeStage(string program, string[] args, bool feedsStdin, int line)
    {
        // ⚠⚠ INSIDE the try, and this is not tidiness. On a platform with no processes it is
        // `new ProcessStartInfo` that throws, not Process.Start — so with this above the try, the
        // catch below could never see it and a pipe went on leaking `Process_PlatformNotSupported`
        // after the standalone form was fixed.
        try
        {
            var psi = new ProcessStartInfo(program)
            {
                // Without `with input`, the first stage reads whatever this program reads.
                RedirectStandardInput  = feedsStdin,
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute        = false,
            };
            foreach (var arg in args)
                psi.ArgumentList.Add(arg);
            return Process.Start(psi)
                ?? throw new RuntimeException($"Failed to start '{program}' (line {line}).");
        }
        // ⚠ BEFORE the launch-failure catch, and routed somewhere else entirely. A platform with no
        // processes is not a launch that failed — see CannotRunPrograms. Left uncaught it reached a
        // playground reader as `Process_PlatformNotSupported`, a .NET resource key.
        catch (PlatformNotSupportedException)
        {
            throw CannotRunPrograms(program, line);
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException
                                    or DirectoryNotFoundException or UnauthorizedAccessException)
        {
            throw LaunchFailure(program, ex);
        }
    }

    /// <summary>
    /// Hands everything <paramref name="from"/> writes to <paramref name="to"/>, then ends
    /// <paramref name="to"/>'s input. True when <paramref name="to"/> had ended first and
    /// <paramref name="from"/> was stopped for it.
    /// </summary>
    private static bool HandOn(Process from, Process to)
    {
        var source = from.StandardOutput.BaseStream;
        var sink   = to.StandardInput.BaseStream;
        var buffer = new byte[65536];
        while (true)
        {
            int got = source.Read(buffer, 0, buffer.Length);
            if (got == 0) break;
            try
            {
                sink.Write(buffer, 0, got);
                sink.Flush();
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                StopStage(from, wait: false);
                return true;
            }
        }
        try { to.StandardInput.Close(); }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException) { }
        return false;
    }

    private static void Drain(StreamReader reader, Action<string> take)
    {
        var buffer = new char[8192];
        int got;
        while ((got = reader.Read(buffer, 0, buffer.Length)) > 0)
            take(new string(buffer, 0, got));
    }

    private static void StopStage(Process process, bool wait)
    {
        try
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            if (wait) process.WaitForExit();
        }
        catch (InvalidOperationException) { }   // it ended on its own in between
    }

    // ── output statement ─────────────────────────────────────────────────────────
    // Sends a value into the implicit output channel. Only valid inside a pipe stage.

    private void ExecuteOutputStatement(OutputStatement os)
    {
        if (_pipeOutputChan == null)
            throw new RuntimeException(
                $"'output' used outside of a pipe on line {os.Line} — 'output' can only appear inside a function that is used as a pipe stage.");

        var value = Evaluate(os.Value);
        _pipeOutputChan.Enqueue(DeepCopyForChannel(value), ++_channelStamp);
    }

    // ── for each … from the input ────────────────────────────────────────────────
    // Drains the implicit input channel until it is closed. Only valid inside a pipe stage.

    private void ExecuteForEachFromInput(ForEachFromInputStatement fe)
    {
        if (_pipeInputChan == null)
            throw new RuntimeException(
                $"'for each from the input' used outside of a pipe on line {fe.Line} — this loop can only appear inside a function that is used as a pipe stage.");

        string iterKey = fe.IteratorName;

        while (true)
        {
            // Wait until a value is available or the channel is closed.
            while (!_pipeInputChan.HasValue && !_pipeInputChan.IsClosed)
            {
                // Yield cooperatively if the scheduler is running; otherwise spin
                // (safe in buffered v1 because producer runs to completion first).
                _scheduler?.DrainOne();
                if (_interruptRequested) throw new InterruptUnwind();
            }

            if (!_pipeInputChan.HasValue && _pipeInputChan.IsClosed)
                break; // channel drained and closed — consumer is done

            var item = _pipeInputChan.Dequeue();

            EnterScope();
            Scope[iterKey] = item;
            bool stopped = false;
            try { foreach (var s in fe.Body) Execute(s); }
            catch (StopException)  { stopped = true; }
            catch (SkipException)  { /* next item */ }
            finally { ExitScope(); }

            if (stopped) break;
        }
    }

    // ── helpers ──────────────────────────────────────────────────────────────────

    private static List<IExpression> FlattenPipe(PipeExpression pipe)
    {
        var stages = new List<IExpression>();
        void Flatten(IExpression e)
        {
            if (e is PipeExpression p) { Flatten(p.Left); Flatten(p.Right); }
            else stages.Add(e);
        }
        Flatten(pipe);
        return stages;
    }
}
