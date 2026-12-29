using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Cufet.Interpreter;

public sealed partial class Interpreter
{
    // ── Failures (recoverable errors as values) ───────────────────────────────

    // ── Directory traversal ──────────────────────────────────────────────────────

    // the contents of the directory <path>  →  series of text (full paths) or failure
    // Entries are SORTED (Ordinal): the raw OS order is filesystem-dependent (NTFS happens to be
    // alphabetical, ext4 is not), so an unsorted listing is nondeterministic across machines.
    // Sorting defines the undefined — same normalize-the-unobservable move as FormatRecord's field
    // order — and makes listings deterministic given directory content (and native-oracle-testable).
    private object EvaluateDirectoryContents(DirectoryContentsExpression dce)
    {
        var path = (string)Evaluate(dce.Path)!;
        try
        {
            return Directory.GetFileSystemEntries(path)
                            .OrderBy(e => e, StringComparer.Ordinal)
                            .Select(e => (object)e)
                            .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw DirectoryIoFailure(path, ex);
        }
    }

    // the path <path> exists / is a directory / is a file  →  boolean (infallible)
    private object EvaluatePathCheck(PathCheckExpression pce)
    {
        var path = (string)Evaluate(pce.Path)!;
        return pce.Kind switch
        {
            PathCheckKind.Exists      => (object)(Directory.Exists(path) || File.Exists(path)),
            PathCheckKind.IsDirectory => (object)Directory.Exists(path),
            PathCheckKind.IsFile      => (object)File.Exists(path),
            _ => throw new InvalidOperationException($"Unknown PathCheckKind {pce.Kind}"),
        };
    }

    private static FailureUnwind DirectoryIoFailure(string path, Exception ex)
    {
        string category, message;
        if (ex is DirectoryNotFoundException)
        {
            category = "not-found";
            message  = $"the directory '{path}' was not found";
        }
        else if (ex is UnauthorizedAccessException)
        {
            category = "permission-denied";
            message  = $"permission denied reading directory '{path}'";
        }
        else
        {
            // Deterministic, platform-independent fallback (NOT ex.Message) — the same templating
            // FileIoFailure/LaunchFailure received in 9A/9C, applied here when directory-contents
            // landed natively (the native errno path reproduces this string bit-identically).
            category = "disk-error";
            message  = $"reading the directory '{path}' failed";
        }
        return new FailureUnwind(new FailureValue(message, category));
    }

    // ── File I/O ─────────────────────────────────────────────────────────────

    // Maps .NET IO exceptions to Cufet failure values at the I/O boundary.
    // Host exceptions must not surface as Cufet exceptions — file-not-found is recoverable.
    private static FailureUnwind FileIoFailure(string path, Exception ex, bool writing = false)
    {
        string category, message;
        if (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            category = "not-found";
            message  = writing
                ? $"the directory for '{path}' does not exist"
                : $"the file '{path}' was not found";
        }
        else if (ex is UnauthorizedAccessException)
        {
            category = "permission-denied";
            message  = $"permission denied accessing '{path}'";
        }
        else
        {
            // Deterministic, platform-independent fallback (NOT ex.Message, whose text is
            // host/runtime-specific and can't be reproduced by the native compiler's errno path).
            // The native backend produces this identical string for any non-ENOENT/EACCES errno.
            category = "disk-error";
            message  = $"accessing the file '{path}' failed";
        }
        return new FailureUnwind(new FailureValue(message, category));
    }

    private object EvaluateFileReadExpr(FileReadExpression fe)
    {
        var path = (string)Evaluate(fe.Path);
        try
        {
            return fe.Form switch
            {
                FileReadForm.All      => File.ReadAllText(path),
                FileReadForm.AllLines => File.ReadAllLines(path).Select(l => (object)l).ToList(),
                _ => throw new InvalidOperationException($"Unknown FileReadForm {fe.Form}"),
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileIoFailure(path, ex);
        }
    }

    // Its own templates rather than DirectoryIoFailure's, which say "reading the directory" —
    // accurate for listing, wrong for changing into one. As everywhere on this boundary, the text
    // is deterministic rather than ex.Message, because the native backend reproduces it from errno.
    private static FailureUnwind ChangeDirectoryFailure(string path, string kind)
    {
        var (category, message) = kind switch
        {
            "not-found"      => ("not-found",       $"the directory '{path}' was not found"),
            "not-a-directory"=> ("not-a-directory", $"'{path}' is not a directory"),
            "permission"     => ("permission-denied", $"permission denied entering directory '{path}'"),
            _                => ("disk-error",      $"changing to the directory '{path}' failed"),
        };
        return new FailureUnwind(new FailureValue(message, category));
    }

    // 'The current directory becomes <path>.' — a fallible statement, like writing to a file.
    //
    // The existence checks run BEFORE SetCurrentDirectory because .NET collapses "no such
    // directory" and "that is a file" into the same IOException, while POSIX chdir distinguishes
    // them as ENOENT and ENOTDIR. Checking here is what lets both backends produce the same
    // category — `cd` onto a file is an ordinary typo and deserves to say so.
    private void ExecuteCurrentDirectorySetStatement(CurrentDirectorySetStatement cd)
    {
        var path = (string)Evaluate(cd.Path);

        if (!Directory.Exists(path))
            throw ChangeDirectoryFailure(path, File.Exists(path) ? "not-a-directory" : "not-found");

        try
        {
            Directory.SetCurrentDirectory(path);
        }
        catch (UnauthorizedAccessException)
        {
            throw ChangeDirectoryFailure(path, "permission");
        }
        catch (Exception ex) when (ex is IOException or ArgumentException)
        {
            throw ChangeDirectoryFailure(path, "other");
        }
    }

    // ★★ THE THREE THINGS THE LANGUAGE COULD NOT DO. `Write` creates a file, so making one was
    // never the gap — making a DIRECTORY was, and removing either.
    //
    // ⚠ MakeDirectory refuses when the parent is missing, rather than creating the chain. Cufet
    // declines quiet resolutions everywhere else, and three directories appearing because one was
    // asked for is exactly that. ⚠ RemoveDirectory refuses a directory with anything in it: a
    // recursive delete is the one operation here that can destroy work nobody asked to lose.
    private void ExecutePathActionStatement(PathActionStatement pa)
    {
        var path = (string)Evaluate(pa.Path);
        try
        {
            switch (pa.Kind)
            {
                case PathActionKind.MakeDirectory:
                    // ⚠ Directory.CreateDirectory makes the whole chain AND succeeds on one that is
                    // already there, so neither refusal comes free — both are asked for here.
                    if (Directory.Exists(path) || File.Exists(path))
                        throw PathActionFailure("already-there", $"'{path}' is already there");
                    var parent = Path.GetDirectoryName(Path.GetFullPath(path));
                    if (parent is not null && !Directory.Exists(parent))
                        throw PathActionFailure("not-found",
                            $"the directory for '{path}' does not exist");
                    Directory.CreateDirectory(path);
                    break;

                case PathActionKind.RemoveFile:
                    if (!File.Exists(path))
                        throw PathActionFailure("not-found", $"the file '{path}' was not found");
                    File.Delete(path);
                    break;

                case PathActionKind.RemoveDirectory:
                    if (!Directory.Exists(path))
                        throw PathActionFailure("not-found",
                            $"the directory '{path}' was not found");
                    if (Directory.GetFileSystemEntries(path).Length > 0)
                        throw PathActionFailure("not-empty",
                            $"the directory '{path}' still has things in it");
                    Directory.Delete(path);
                    break;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileIoFailure(path, ex);
        }
    }

    private static FailureUnwind PathActionFailure(string category, string message) =>
        new(new FailureValue(message, category));

    private void ExecuteFileWriteStatement(FileWriteStatement fw)
    {
        var value = (string)Evaluate(fw.Value);
        var path  = (string)Evaluate(fw.Path);
        try
        {
            if (fw.Append)
                File.AppendAllText(path, value);
            else
                File.WriteAllText(path, value);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // ⚠⚠ A WRITE CANNOT FAIL BECAUSE THE FILE IS MISSING — it creates one. So a not-found
            // here can only mean the DIRECTORY is not there, and saying "the file was not found"
            // while writing answered a question nobody asked. Told apart by the OPERATION rather
            // than by inspecting the path, which is what keeps the compiled backend identical:
            // there is no parent-path computation for the two to disagree about.
            throw FileIoFailure(path, ex, writing: true);
        }
    }

    // "With the file '<path>' open for reading/writing as <name>: ... Done."
    // Opens the file, binds the stream, executes the body, then closes on every exit path.
    private void ExecuteWithOpen(WithOpenStatement wos)
    {
        var path = (string)Evaluate(wos.Path);

        if (wos.Mode == OpenMode.Reading)
        {
            StreamReader reader;
            try { reader = new StreamReader(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { throw FileIoFailure(path, ex); }

            EnterScope();
            Scope[wos.BindingName] = new ReadableStreamValue(reader);
            try
            {
                foreach (var stmt in wos.Body)
                    Execute(stmt);
            }
            finally
            {
                ExitScope();
                reader.Dispose();
            }
        }
        else
        {
            StreamWriter writer;
            try { writer = new StreamWriter(path, append: false); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { throw FileIoFailure(path, ex); }

            EnterScope();
            Scope[wos.BindingName] = new WritableStreamValue(writer);
            try
            {
                foreach (var stmt in wos.Body)
                    Execute(stmt);
            }
            finally
            {
                ExitScope();
                writer.Dispose(); // flushes and closes
            }
        }
    }

    // "write <value> to <stream>" — incremental text write; no newline added.
    private void ExecuteWriteToStream(WriteToStreamStatement wts)
    {
        var text = (string)Evaluate(wts.Value);
        var sv   = (WritableStreamValue)Evaluate(wts.Stream);
        try
        {
            sv.Writer.Write(text);
            if (sv.Flushes) sv.Writer.Flush();
        }
        catch (IOException ex)
        { throw new FailureUnwind(new FailureValue(ex.Message, "disk-error")); }
    }

    // ── Process execution ─────────────────────────────────────────────────────

    /// <summary>
    /// The argument list of either `run` form. Exactly one of the two is populated: a literal
    /// list written at the call, or one expression yielding the whole list at run time.
    /// </summary>
    private string[] RunArguments(IReadOnlyList<IExpression> args, IExpression? argsSeries)
    {
        if (argsSeries == null) return args.Select(a => (string)Evaluate(a)).ToArray();
        var series = (CufetSeries)Evaluate(argsSeries);
        return series.Select(v => (string)v).ToArray();
    }

    private object EvaluateRunExpr(RunExpression run)
    {
        // A series of series of text is a whole pipe, built when the program runs.
        var named = Evaluate(run.Program);
        if (named is CufetSeries list)
        {
            var fed = run.Input == null ? null : (string)Evaluate(run.Input);
            var (output, errors, exitCode) = RunPipeList(list, fed, run.Line, live: false);
            return new RecordValue([], [
                ("errors",    (object)errors),
                ("exit-code", (object)(decimal)exitCode),
                ("output",    (object)output),
            ]);
        }
        var program = (string)named;
        var args    = RunArguments(run.Args, run.ArgsSeries);
        // Evaluated out here beside the program and the arguments, not inside the try: a fault while
        // working out WHAT to feed the child is the program's own, not a launch that failed.
        var inputText = run.Input == null ? null : (string)Evaluate(run.Input);
        try
        {
            // ⚠ Same hazard the launching statement names: the child writes to the same descriptor
            // this program writes through, so anything still buffered here would arrive after the
            // child's output rather than before it. Only the terminal form shares a descriptor.
            if (run.WithTerminal) _out.Flush();

            var psi = new ProcessStartInfo(program)
            {
                // ★★ THE WHOLE DIFFERENCE BETWEEN THE TWO EXPRESSION FORMS, in two flags. Capturing
                // gives the child pipes and keeps the terminal for Cufet, which is why nothing
                // appears until it exits and why anything that draws cannot start. `with the
                // terminal` redirects nothing, so the child gets this program's own stdin, stdout
                // and stderr — a terminal when there is one, and a pipe when there is not.
                RedirectStandardOutput = !run.WithTerminal,
                RedirectStandardError  = !run.WithTerminal,
                // ⚠ Only redirected when there is something to write. Left alone, the child reads
                // whatever this program reads — which is what every form did before `with input`,
                // and what a pipeline's FIRST stage still does when nothing feeds it.
                RedirectStandardInput  = run.Input != null,
                UseShellExecute        = false,
            };
            // Each argument added individually — no shell, no injection possible.
            // ProcessStartInfo.ArgumentList passes each string as a separate OS-level argument.
            foreach (var arg in args)
                psi.ArgumentList.Add(arg);

            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException($"Process.Start returned null for '{program}'");

            // ⚠ Written and CLOSED before the reads start. A child that reads to end-of-input — the
            // ordinary case, and every stage of a pipeline — never sees one if the descriptor stays
            // open, so it waits forever while this program waits for its output. Closing is what
            // ends the exchange.
            if (run.Input != null)
            {
                proc.StandardInput.Write(inputText);
                proc.StandardInput.Close();
            }

            // Read stdout and stderr concurrently — sequential reads deadlock when the process
            // fills one pipe buffer while Cufet is blocked draining the other. Nothing to read on
            // the terminal form: those streams belong to the child, not to a pipe.
            var stdoutTask = run.WithTerminal ? null : Task.Run(() => proc.StandardOutput.ReadToEnd());
            var stderrTask = run.WithTerminal ? null : Task.Run(() => proc.StandardError.ReadToEnd());

            // ★ While the child holds the terminal, an interrupt belongs to IT and not to this
            // program — the same bookkeeping the launching statement does, for the same reason.
            if (run.WithTerminal) EnterForegroundChild();
            try
            {
            // Poll instead of blocking: lets Ctrl-C kill the child tree and unwind.
            // Needed because redirecting stdout/stderr can detach the child from the console
            // process group, preventing Windows from forwarding Ctrl-C automatically.
            while (!proc.WaitForExit(50))
            {
                // ★ A program in charge of its own interrupts is not in charge of the CHILD’s. The terminal
                // delivered the signal to it too, and what it does about that is its own business — a shell
                // waits for it to go and prints a fresh prompt, which is what bash does. Killing it here
                // would override the child’s own answer.
                if (_interruptRequested && !_programHandlesInterrupts)
                {
                    proc.Kill(entireProcessTree: true);
                    break;
                }
            }
            if (stdoutTask != null && stderrTask != null) Task.WaitAll(stdoutTask, stderrTask);
            // ⚠⚠ The rule the statement checkpoint in Interpreter.Core.cs states, which this path used
            // to skip: unwinding unconditionally tore a program down before it could poll, so
            // `If an interrupt is requested:` could never survive a launch. Ignore interrupts and Ctrl-C
            // behaves as it does everywhere else; handle them and you are in charge of them here too.
            if (_interruptRequested && !_programHandlesInterrupts) throw new InterruptUnwind();

            // ⚠ `output` and `errors` are empty on the terminal form, and that is honest rather than
            // arbitrary: they are empty BECAUSE they went to the terminal instead of into a pipe.
            // Only `exit-code` carries anything, which is the whole reason the form exists.
            return new RecordValue(
                [],
                [
                    ("errors",    (object)(stderrTask?.Result ?? "")),
                    ("exit-code", (object)(decimal)proc.ExitCode),
                    ("output",    (object)(stdoutTask?.Result ?? "")),
                ]
            );
            }
            finally { if (run.WithTerminal) LeaveForegroundChild(); }
        }
        // ⚠ BEFORE the launch-failure catch, and routed somewhere else entirely. A platform with
        // no processes is not a launch that failed — see CannotRunPrograms. Left uncaught it
        // reached a playground reader as `Process_PlatformNotSupported`, a .NET resource key.
        catch (PlatformNotSupportedException)
        {
            throw CannotRunPrograms(program, run.Line);
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException
                                    or DirectoryNotFoundException or UnauthorizedAccessException)
        {
            throw LaunchFailure(program, ex);
        }
    }

    /// <summary>
    /// `run &lt;program&gt;.` — launch it, let it have the terminal, wait, keep nothing.
    /// </summary>
    /// <remarks>
    /// ★★ The whole difference from the expression form is the three lines NOT here: no
    /// <c>RedirectStandardOutput</c>, no <c>RedirectStandardError</c>, no reader tasks. The child
    /// inherits this process’s console, so its output streams as it happens and a program that draws
    /// — vim, less, top — has a real terminal to ask about. Capturing and discarding would have done
    /// neither: by the time there is text to discard, the child has already been handed a pipe.
    /// </remarks>
    private void ExecuteRunStatement(RunStatement run)
    {
        // A series of series of text is a whole pipe: run live, as `Run A | run B.` is.
        var named = Evaluate(run.Program);
        if (named is CufetSeries list)
        {
            RunPipeList(list, null, run.Line, live: true);
            return;
        }
        var program = (string)named;
        var args    = RunArguments(run.Args, run.ArgsSeries);
        try
        {
            // ⚠ Same hazard as the compiled path: the child writes to the same descriptor this
            // program writes through, so anything still buffered here would arrive after the
            // child’s output rather than before it.
            _out.Flush();

            var psi = new ProcessStartInfo(program) { UseShellExecute = false };
            // Each argument added individually — no shell, no injection possible.
            foreach (var arg in args)
                psi.ArgumentList.Add(arg);

            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException($"Process.Start returned null for '{program}'");

            // ★★ This form hands the child the TERMINAL, so from here until it exits an interrupt
            // belongs to the child and not to this program. Only the launching form does this: the
            // capturing form gives the child a pipe and keeps the terminal for itself.
            EnterForegroundChild();
            try
            {
            // ⚠ Polled rather than blocked, for the same reason the expression form polls: a blocked
            // wait cannot notice Ctrl-C, and the child must be taken down with the program.
            while (!proc.WaitForExit(50))
            {
                // ★ A program in charge of its own interrupts is not in charge of the CHILD’s. The terminal
                // delivered the signal to it too, and what it does about that is its own business — a shell
                // waits for it to go and prints a fresh prompt, which is what bash does. Killing it here
                // would override the child’s own answer.
                if (_interruptRequested && !_programHandlesInterrupts)
                {
                    proc.Kill(entireProcessTree: true);
                    break;
                }
            }
            // ⚠⚠ The rule the statement checkpoint in Interpreter.Core.cs states, which this path used
            // to skip: unwinding unconditionally tore a program down before it could poll, so
            // `If an interrupt is requested:` could never survive a launch. Ignore interrupts and Ctrl-C
            // behaves as it does everywhere else; handle them and you are in charge of them here too.
            if (_interruptRequested && !_programHandlesInterrupts) throw new InterruptUnwind();
            }
            finally { LeaveForegroundChild(); }
        }
        // ⚠ BEFORE the launch-failure catch, and routed somewhere else entirely. A platform with
        // no processes is not a launch that failed — see CannotRunPrograms. Left uncaught it
        // reached a playground reader as `Process_PlatformNotSupported`, a .NET resource key.
        catch (PlatformNotSupportedException)
        {
            throw CannotRunPrograms(program, run.Line);
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException
                                    or DirectoryNotFoundException or UnauthorizedAccessException)
        {
            throw LaunchFailure(program, ex);
        }
    }

    // Maps .NET process-launch exceptions to Cufet failure values at the launch boundary.
    // Host launch-exceptions must not propagate into Cufet — a missing program is recoverable.
    /// <summary>This environment has no processes at all — not a launch that failed.</summary>
    /// <remarks>
    /// <para>
    /// ★★ A RuntimeException, not a Cufet FAILURE, and the difference is the whole point. A failure
    /// says <em>this launch did not work</em> and is something a program can handle and carry on
    /// from; this says <em>no launch can work here</em>, which nothing can handle. Handing it back
    /// as a failure would invite a shell to loop forever printing one.
    /// </para>
    /// <para>
    /// ★ The same shape as <c>CannotRunForeignSource</c>, deliberately: both are "this program
    /// cannot run in this environment", both name what is missing, and both say where it would
    /// work. The playground catches RuntimeException already, so this replaces a raw .NET
    /// <c>PlatformNotSupportedException</c> reaching a reader as `Process_PlatformNotSupported` —
    /// an internal resource key, in a language whose whole claim is that its messages are readable.
    /// </para>
    /// </remarks>
    private static RuntimeException CannotRunPrograms(string program, int line) =>
        new($"This program runs '{program}', which cannot run here (line {line}).\n\n"
          + "Starting a program needs an operating system with processes. Run this from a "
          + "terminal, or build it with 'cufet build', to reach one.");

    private static FailureUnwind LaunchFailure(string program, Exception ex)
    {
        int w32Code = ex is Win32Exception w32 ? w32.NativeErrorCode : -1;
        string category, message;
        if (ex is FileNotFoundException or DirectoryNotFoundException || w32Code is 2 or 3)
        {
            category = "not-found";
            message  = $"the program '{program}' was not found";
        }
        else if (ex is UnauthorizedAccessException || w32Code == 5)
        {
            category = "permission-denied";
            message  = $"permission denied executing '{program}'";
        }
        else
        {
            // Deterministic, platform-independent fallback (NOT ex.Message) so the native compiler's
            // errno path reproduces it bit-identically — same principle as FileIoFailure.
            category = "io-error";
            message  = $"running the program '{program}' failed";
        }
        return new FailureUnwind(new FailureValue(message, category));
    }

    private object EvaluateCastExpr(CastExpression cast)
    {
        // Foreign source, not a Cufet function — there is no body to call into, so nothing below
        // applies to it: an axiom is not fallible and has no failure to route.
        if (cast.Keeps) return FillSource(cast, cast.RunsAxiom!);
        if (cast.RunsAxiom is { } axiom) return RunAxiomCall(cast.Args, axiom, cast.Line);

        // ★ An axiom that arrived as a VALUE — through a parameter, a field, a series element. The
        // checker could not name its source, so the source is fetched from the value here. Nothing
        // else differs: what is held IS the literal, so the same RunAxiomCall does the rest.
        if (cast.RunsAxiomValue)
            return RunAxiomCall(cast.Args, HeldAxiom(cast.Function, cast.Line), cast.Line);

        var result = ExecuteCallExpr(CalledFunction(cast.Function, cast.ResolvedFunctionName, cast.Line, cast.Column),
                                     cast.Args, cast.Line)
            ?? throw new RuntimeException(
                $"{FuncDisplayName(cast.Function)} gives nothing back — it can't be used as a value (line {cast.Line}).");
        if (result is FailureValue fv && !cast.GivesAFailure)
            throw new FailureUnwind(fv);
        return result;
    }

    private object EvaluateFailureLiteral(FailureLiteral lit)
    {
        var message  = (string)Evaluate(lit.Message);
        var category = lit.Category != null ? (string)Evaluate(lit.Category) : null;
        return new FailureValue(message, category);
    }

    private object EvaluateFailureFallback(FailureFallback ff)
    {
        try
        {
            var value = Evaluate(ff.Fallible);
            // ★ A failure held in a variable has not been raised, so nothing unwinds. It used to be
            // handed back as it was, where the checker had promised the stand-in (2026-12-28).
            if (value is not FailureValue) return value;
        }
        catch (FailureUnwind) { }
        return Evaluate(ff.Default);
    }

    private object EvaluateFailurePropagate(FailurePropagate fp)
    {
        try
        {
            var value = Evaluate(fp.Fallible);
            return value is FailureValue held ? throw new ReturnException(held) : value;
        }
        catch (FailureUnwind fu)
        {
            throw new ReturnException(fu.Value);
        }
    }

    private void ExecuteTryStatement(TryStatement trySt)
    {
        FailureUnwind?    caughtFailure = null;
        RuntimeException? caughtEx      = null;

        EnterScope();
        bool finished = false;
        if (trySt.ExceptionHandler != null) _catching++;
        try
        {
            foreach (var s in trySt.Body)
                Execute(s);
            finished = true;
        }
        catch (FailureUnwind fu) when (trySt.FailureHandler != null)
        {
            caughtFailure = fu;
        }
        catch (RuntimeException re) when (trySt.ExceptionHandler != null)
        {
            caughtEx = re;
        }
        finally
        {
            if (trySt.ExceptionHandler != null) _catching--;
            // A body that ran to its end hands what it made to the enclosing block when the checker
            // keeps those names (TypeChecker.KeepsBodyNames) — unmade there, as if written there.
            if (finished && TypeChecker.KeepsBodyNames(trySt)) ExitScopeIntoEnclosing();
            else ExitScope();
        }

        if (caughtFailure != null)
        {
            EnterScope();
            Scope["the failure"] = caughtFailure.Value;
            try
            {
                foreach (var s in trySt.FailureHandler!)
                    Execute(s);
            }
            finally { ExitScope(); }
            return;
        }

        if (caughtEx != null)
        {
            EnterScope();
            Scope[trySt.ExceptionBindingKey] = new ExceptionValue(caughtEx.Message);
            bool suppress = false;
            try
            {
                foreach (var s in trySt.ExceptionHandler!)
                    Execute(s);
            }
            catch (SuppressSignal)
            {
                suppress = true;
            }
            finally { ExitScope(); }
            if (!suppress) throw caughtEx; // re-raise by default
        }
    }
}
