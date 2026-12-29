namespace Cufet.Interpreter;

public sealed partial class TypeChecker
{
    // ── Failures (recoverable errors as values) ───────────────────────────────

    private CufetType InferFailureLiteral(FailureLiteral lit)
    {
        var msgType = InferType(lit.Message);
        if (msgType != null && msgType != CufetType.Text)
            throw TypeError(
                "a failure message must be text",
                null, lit.Line, lit.Column,
                $"use a {FormatType(msgType)} as the failure message",
                "A message is any text — a literal, an interpolation naming what went wrong, or a "
                + "variable holding one.");

        if (lit.Category != null)
        {
            var catType = InferType(lit.Category);
            if (catType != null && catType != CufetType.Text)
                throw TypeError(
                    "a failure category must be text",
                    null, lit.Line, lit.Column,
                    $"use a {FormatType(catType)} as the failure category",
                    "Write the category as a text literal, e.g. of category \"bad-input\".");
        }

        return CufetType.FailureMarker;
    }

    /// <summary>The refusal for something that can fail with nothing to handle it.</summary>
    /// <remarks>
    /// ★ Inside a handler it says where it is. A `Try to:` line copied into its own `In case of
    /// failure:` was told "you must handle the failure", which its writer had just done: the failure
    /// before it was handled, and this is another one (2026-12-26, met playing the tutorial).
    /// </remarks>
    private TypeException NotHandled(string what, int line, int column, string action, string fix, string where = "") =>
        _handlerAround is null
            ? TypeError($"{what} can fail — you must handle the failure{where}", null, line, column, action, fix)
            : TypeError($"{what} can fail here too",
                $"This is inside '{_handlerAround}', and the 'Try' above it only covers its own lines",
                line, column, action, fix);

    // "X but on failure Y" → plain T.
    // Checks that X is FailureType(T) and Y is assignable to T; returns T.
    private CufetType? InferFailureFallback(FailureFallback ff)
    {
        var savedCtx = _inFailureHandledContext;
        _inFailureHandledContext = true;
        var fallibleType = InferType(ff.Fallible);
        _inFailureHandledContext = savedCtx;
        var defaultType  = InferType(ff.Default);

        if (fallibleType is FailureType f)
        {
            if (defaultType != null && !IsAssignable(f.Inner, defaultType))
                throw TypeError(
                    $"the value after 'but on failure' is a {FormatType(defaultType)}, and a {FormatType(f.Inner)} belongs there",
                    null, ff.Line, ff.Column,
                    $"use a {FormatType(defaultType)} in place of a {FormatType(f.Inner)}",
                    $"Give a {FormatType(f.Inner)} to use when it fails.");
            return f.Inner;
        }
        if (fallibleType is FailureMarkerType)
            return defaultType; // always-failure: result is always the default
        if (fallibleType != null)
            throw TypeError(
                $"this is a {FormatType(fallibleType)}, and it can never fail",
                null, ff.Line, ff.Column,
                $"use 'but on failure' on a {FormatType(fallibleType)}",
                "Remove 'but on failure' and what comes after it.");
        return null;
    }

    // "X or pass the failure off" → T (strips FailureType wrapper).
    // Requires the enclosing function to also be declared fallible.
    private CufetType? InferFailurePropagate(FailurePropagate fp)
    {
        var savedCtx = _inFailureHandledContext;
        _inFailureHandledContext = true;
        var fallibleType = InferType(fp.Fallible);
        _inFailureHandledContext = savedCtx;

        if (fallibleType is FailureType f)
        {
            if (_expectedReturnType is not FailureType)
                throw NowhereToPassItOff(fp.Line, fp.Column);
            return f.Inner;
        }
        if (fallibleType is FailureMarkerType)
        {
            if (_expectedReturnType is not FailureType)
                throw NowhereToPassItOff(fp.Line, fp.Column);
            return null;
        }
        if (fallibleType != null)
            throw TypeError(
                $"this is a {FormatType(fallibleType)}, and it can never fail",
                null, fp.Line, fp.Column,
                $"pass off the failure of a {FormatType(fallibleType)}",
                "Remove 'or pass the failure off'.");
        return null;
    }

    /// <summary>`or pass the failure off` with nobody to pass it to: outside any function, or in one
    /// that doesn't say it can fail. Shared by the expression and the statement.</summary>
    private TypeException NowhereToPassItOff(int line, int column) =>
        _inFunction
            ? TypeError(
                "'or pass the failure off' hands the failure to whoever called this function, and this function doesn't say it can fail",
                null, line, column,
                "pass a failure off from a function that can't fail",
                "Say that it can: 'Bind number or failure to …' when it gives back a number, 'Bind void or failure to …' when it gives nothing back. "
              + "Or deal with the failure here, with 'but on failure' or 'Try to:'.")
            : TypeError(
                "'or pass the failure off' hands the failure to whoever called the function it is in, and this line isn't in a function",
                null, line, column,
                "pass a failure off with no function around it",
                "Deal with the failure here, with 'but on failure' or 'Try to:'.");

    /// <summary>The ways to deal with a failure that work on this line, passing it off among them only
    /// where there is a caller to pass it to.</summary>
    private string WaysToHandle() =>
        "Say what to use instead, with 'but on failure', or put the line inside 'Try to:', with 'In case of failure:' after it."
      + (_expectedReturnType is FailureType ? " Or hand the failure to whoever called this function, with 'or pass the failure off'." : "");

    /// <summary>`Cast … or pass the failure off.` — the statement form of propagation.</summary>
    /// <remarks>
    /// ★ The same three rules the expression form keeps, said for a call made for its effect: the
    /// callee must be able to fail, the function around it must be able to fail too, and a Try is
    /// already where a failure goes, so the words would be dead inside one.
    /// </remarks>
    private void CheckPassOffStatement(CastStatement cs, FunctionType? funcType, string displayName)
    {
        if (funcType?.ReturnType is not FailureType)
            throw TypeError(
                $"{displayName} can never fail — there is no failure to pass off",
                null, cs.Line, cs.Column,
                "pass off the failure of a call that cannot fail",
                "Remove 'or pass the failure off' and end the line after the call.");
        if (_inTryBlock)
            throw TypeError(
                "inside 'Try to:', a failure already goes to 'In case of failure'",
                null, cs.Line, cs.Column,
                "pass a failure off from inside a Try",
                "Remove 'or pass the failure off' — the Try handles it — or move the call out of the Try.");
        if (_expectedReturnType is not FailureType)
            throw NowhereToPassItOff(cs.Line, cs.Column);
    }

    // ── File I/O ─────────────────────────────────────────────────────────────

    // read all from the file "<path>"       → text or failure (FailureType(Text))
    // read all lines from the file "<path>" → series of text or failure (FailureType(SeriesType(Text)))
    // Inside a Try body (_inTryBlock): auto-unwrap to the success type.
    // Inside handled context (_inFailureHandledContext): return FailureType (caller handles it).
    // Otherwise: static error — must handle the failure.
    private CufetType InferFileReadExpr(FileReadExpression fe)
    {
        var pathType = InferType(fe.Path);
        if (pathType != null && pathType != CufetType.Text)
            throw TypeError(
                "a file path must be text",
                null, fe.Line, fe.Column,
                $"use a {FormatType(pathType)} as a file path",
                "Write the path as a text literal like \"config.txt\", or use a text variable.");

        CufetType successType = fe.Form == FileReadForm.AllLines
            ? new SeriesType(CufetType.Text)
            : CufetType.Text;

        if (_inTryBlock)
            return successType; // inside Try body: failure branch not taken, unwrap to T

        if (!_inFailureHandledContext)
            throw NotHandled(
                "reading from a file", fe.Line, fe.Column,
                "use a file read's result without handling the failure",
                "Wrap the read in a 'Try to: / In case of failure:' block, use 'but on failure <default>', or use 'or pass the failure off'.");

        return new FailureType(successType);
    }

    // ── Directory traversal ──────────────────────────────────────────────────────

    // the contents of the directory <path>  →  series of text or failure
    // Same _inTryBlock / _inFailureHandledContext pattern as InferFileReadExpr.
    private CufetType InferDirectoryContents(DirectoryContentsExpression dce)
    {
        var pathType = InferType(dce.Path);
        if (pathType != null && pathType != CufetType.Text)
            throw TypeError(
                "a directory path must be text",
                null, dce.Line, dce.Column,
                $"use a {FormatType(pathType)} as a directory path",
                "Write the path as a text literal like \"/home/user\", or use a text variable.");

        var successType = new SeriesType(CufetType.Text);

        if (_inTryBlock) return successType;

        if (!_inFailureHandledContext)
            throw NotHandled(
                "listing a directory", dce.Line, dce.Column,
                "use a directory listing's result without handling the failure",
                "Wrap it in a 'Try to: / In case of failure:' block, use 'but on failure <default>', or use 'or pass the failure off'.");

        return new FailureType(successType);
    }

    // the path <path> exists / is a directory / is a file  →  boolean (infallible)
    private CufetType InferPathCheck(PathCheckExpression pce)
    {
        var pathType = InferType(pce.Path);
        if (pathType != null && pathType != CufetType.Text)
            throw TypeError(
                "a path must be text",
                null, pce.Line, pce.Column,
                $"use a {FormatType(pathType)} as a path",
                "Write the path as a text literal, or use a text variable.");
        return CufetType.Fact;
    }

    // write <text> to the file "<path>"  /  append <text> to the file "<path>"
    // Validates operand types; failure is runtime-only (caught by enclosing Try if present).
    // 'The current directory becomes <path>.' — only the operand needs checking. Like a file
    // write, this is a fallible STATEMENT rather than a fallible value: it is caught by an
    // enclosing Try, and aborts with its message when there is none.
    // `Exit with <n>.` — the status must be a number, and a LITERAL one must be a status a process
    // can actually carry.
    //
    // ★ 0–255 because that is what POSIX carries: a wider number is truncated to its low eight
    // bits by the operating system, so `Exit with 256.` would leave with 0 — success, from a line
    // that plainly meant failure. Refusing beats a silent resolution, which is the same call the
    // `bits` narrowing rule makes.
    //
    // ⚠ Only a literal is caught here. A computed status is checked where it runs, in the class
    // dividing by zero is in — the checker cannot know it, and a `voidable` status would force an
    // unwrap on every exit line.
    private void CheckExit(ExitStatement ex)
    {
        if (ex.Status is null) return;
        var t = InferType(ex.Status);
        if (t is not NumberType)
            throw TypeError($"an exit status must be a number, not {(t is null ? "void" : FormatType(t))}",
                            null, ex.Line, ex.Column,
                            "exit with something that is not a number",
                            "Write 'Exit with 1.' — a whole number from 0 to 255.");
        if (ex.Status is not NumberLiteral { Value: var v }) return;
        // ★ Two different mistakes, two different sentences. A fractional status is a category
        // error; a status past 255 is a number the operating system would quietly reinterpret.
        // One message covering both told someone who wrote 2.5 about the low eight bits.
        if (v != decimal.Truncate(v))
            throw TypeError($"{v} is not an exit status — a status is a whole number",
                            null, ex.Line, ex.Column,
                            "exit with a status that is not whole",
                            "Statuses run from 0 to 255 with nothing in between.");
        if (v < 0 || v > 255)
            throw TypeError($"{v} is not an exit status — they run from 0 to 255",
                            null, ex.Line, ex.Column,
                            "exit with a status outside 0 to 255",
                            "The operating system keeps only the low eight bits, so a wider "
                            + "number would leave with something else entirely.");
    }

    private void CheckCurrentDirectorySet(CurrentDirectorySetStatement cd)
    {
        var pathType = InferType(cd.Path);
        if (pathType != null && pathType != CufetType.Text)
            throw TypeError(
                "a directory path must be text",
                null, cd.Line, cd.Column,
                $"use a {FormatType(pathType)} as a directory path",
                "The path must be text (text in quote marks, or a name that holds text).");
        RequireHandledStatement("changing the current directory", cd.Line, cd.Column,
            "change the current directory without handling the failure");
    }

    /// <summary>A statement that touches the filesystem can fail, so it is handled or refused.</summary>
    /// <remarks>
    /// ★ The rule `Run X.` already kept: wanting no result does not make an operation infallible.
    /// Until 2026-11-27 only the file READS were held to it — the statements predate `run` and
    /// were never brought in line — so a `Write` into a missing directory passed `check` and its
    /// failure escaped when the line ran. A statement has nowhere for `or pass the failure off` to
    /// go, so the handling is a `Try` around it, exactly as for `Run`.
    /// </remarks>
    private void RequireHandledStatement(string doing, int line, int column, string attempt)
    {
        if (_inTryBlock || _inFailureHandledContext) return;
        throw NotHandled(
            doing, line, column,
            attempt,
            "Wrap it in 'Try to: / In case of failure:'.");
    }

    // Make the directory <path>. / Remove the file <path>. / Remove the directory <path>.
    private void CheckPathAction(PathActionStatement pa)
    {
        var pathType = InferType(pa.Path);
        if (pathType != null && pathType != CufetType.Text)
            throw TypeError(
                "a path must be text",
                null, pa.Line, pa.Column,
                $"use a {FormatType(pathType)} as a path",
                "Write the path as a text literal like \"books\", or use a text variable.");

        var (doing, attempt) = pa.Kind switch
        {
            PathActionKind.MakeDirectory => ("making a directory", "make a directory without handling the failure"),
            PathActionKind.RemoveFile    => ("removing a file", "remove a file without handling the failure"),
            _                            => ("removing a directory", "remove a directory without handling the failure"),
        };
        RequireHandledStatement(doing, pa.Line, pa.Column, attempt);
    }

    private void CheckFileWrite(FileWriteStatement fw)
    {
        var valueType = InferType(fw.Value);
        if (valueType != null && valueType != CufetType.Text)
            throw TypeError(
                "you can only write text to a file",
                null, fw.Line, fw.Column,
                $"write a {FormatType(valueType)} to a file",
                "Convert the value to text first with 'converted to text', or build a text value with 'joined to'.");

        var pathType = InferType(fw.Path);
        if (pathType != null && pathType != CufetType.Text)
            throw TypeError(
                "a file path must be text",
                null, fw.Line, fw.Column,
                $"use a {FormatType(pathType)} as a file path",
                "Write the path as a text literal like \"output.txt\", or use a text variable.");

        RequireHandledStatement(fw.Append ? "appending to a file" : "writing a file", fw.Line, fw.Column,
            fw.Append ? "append to a file without handling the failure" : "write a file without handling the failure");
    }

    // With the file "<path>" open for reading/writing as <name>: ... Done.
    // Validates path type and binds the stream in block scope; open failure is runtime-only.
    private void CheckWithOpen(WithOpenStatement wos)
    {
        var pathType = InferType(wos.Path);
        if (pathType != null && pathType != CufetType.Text)
            throw TypeError(
                "a file path must be text",
                null, wos.Line, wos.Column,
                $"use a {FormatType(pathType)} as a file path",
                "Write the path as a text literal like \"data.txt\", or use a text variable.");

        RequireHandledStatement("opening a file", wos.Line, wos.Column,
            "open a file without handling the failure");

        var streamType = wos.Mode == OpenMode.Reading
            ? (CufetType)new ReadableStreamType(CufetType.Text)
            : (CufetType)new WritableStreamType(CufetType.Text);

        EnterScope();
        Scope[wos.BindingName] = new TypeInfo(streamType, new VariableReference(wos.BindingName, wos.Line, wos.Column), wos.Line);
        foreach (var stmt in wos.Body)
            CheckStatement(stmt);
        ExitScope();
    }

    // write <value> to <stream> — incremental write to a writable stream.
    // Validates value is text and stream is writable; I/O failure is runtime-only.
    private void CheckWriteToStream(WriteToStreamStatement wts)
    {
        var valueType = InferType(wts.Value);
        if (valueType != null && valueType != CufetType.Text)
            throw TypeError(
                "you can only write text to a stream",
                null, wts.Line, wts.Column,
                $"write a {FormatType(valueType)} to a stream",
                "Convert the value to text first with 'converted to text', or build a text value with 'joined to'.");

        var streamType = InferType(wts.Stream);
        // ★ Writing to TEXT is a file name missing `the file`, as with reading — see InferReadExpr.
        if (streamType == CufetType.Text)
            throw TypeError(
                "you can write to a file or a stream, and this is a piece of text",
                null, wts.Line, wts.Column,
                $"write to {FormatExpr(wts.Stream)}",
                $"If it names a file, say so: 'Write … to the file {FormatExpr(wts.Stream)}.'");
        if (streamType != null && streamType is not WritableStreamType { ElementType: TextType })
            throw TypeError(
                "write expects a writable stream of text",
                null, wts.Line, wts.Column,
                $"write to a {FormatType(streamType)}",
                "Use a writable stream — open a file 'for writing' with 'With the file ... open for writing as s:'.");
    }

    // ── Process execution ─────────────────────────────────────────────────────

    // Synthetic RecordType for the result of 'run': (errors: text, exit-code: number, output: text).
    // Named fields are alphabetically ordered per RecordType convention.
    private static readonly RecordType RunResultType = new RecordType(
        positionalTypes: [],
        namedFields:
        [
            ("errors",    CufetType.Text),
            ("exit-code", CufetType.Number),
            ("output",    CufetType.Text),
        ]
    );

    // run <program> [with arguments (...)] → result or failure (FailureType(RunResultType)).
    // Inside a Try body (_inTryBlock): auto-unwrap to RunResultType.
    // Inside handled context (_inFailureHandledContext): return FailureType (caller handles it).
    // Otherwise: static error — must handle the launch failure.
    /// <summary>
    /// The argument half of both `run` forms, checked in one place.
    /// </summary>
    /// <remarks>
    /// ★ The expression and the statement differ in what they GIVE BACK, never in what they will
    /// accept. Two copies of this drifted apart once already — the statement form was written by
    /// restating the expression form’s checks rather than sharing them.
    /// </remarks>
    private void CheckRunArguments(IReadOnlyList<IExpression> args, IExpression? argsSeries,
                                   int line, int column)
    {
        if (argsSeries != null)
        {
            var seriesType = InferType(argsSeries);
            if (seriesType != null &&
                (seriesType is not SeriesType series || series.ElementType != CufetType.Text))
                throw TypeError(
                    "the arguments must be a series of text",
                    null, line, column,
                    $"use a {FormatType(seriesType)} as a program’s argument list",
                    "Every argument crosses to the program as a separate text value, so the list "
                  + "must be a series of text.");
            return;
        }

        foreach (var arg in args)
        {
            var argType = InferType(arg);
            if (argType == null || argType == CufetType.Text) continue;

            // ⚠ `with arguments (args)` is a one-element LIST holding a series, not the series
            // form — the two are told apart by the `(`, never by the type. Refusing it by name is
            // the whole reason the parser is allowed to decide on one token.
            if (args.Count == 1 && argType is SeriesType { ElementType: var only } && only == CufetType.Text)
                throw TypeError(
                    "the parentheses make this one argument, not the whole argument list",
                    null, line, column,
                    "pass a series of text inside the parentheses",
                    "Write 'with arguments <the series>' with no parentheses to pass the whole "
                  + "list, or 'with arguments (<one>, <two>)' to write the arguments out.");

            throw TypeError(
                "each argument must be text",
                null, line, column,
                $"use a {FormatType(argType)} as a program argument",
                "Arguments are passed directly to the program — each must be a text value.");
        }
    }

    /// <summary>A <c>series of series of text</c>: a pipe of programs, built when the program runs.</summary>
    internal static bool IsPipeList(CufetType? type) =>
        type is SeriesType { ElementType: SeriesType { ElementType: var element } } && element == CufetType.Text;

    /// <summary>
    /// What a run is given to run: a program's name, or — a <c>series of series of text</c> — a
    /// whole pipe, each inner series one program and its arguments.
    /// </summary>
    /// <remarks>
    /// ★ The list form exists for a pipe whose programs are known only when the program runs: a
    /// shell running the line it was typed (2026-12-08). <c>run A | run B</c> fixes its stages in
    /// the source. A list carries each program's arguments inside it, so <c>with arguments</c> has
    /// nowhere to go; and a pipe's output goes to its next stage, so it cannot be given the terminal.
    /// </remarks>
    private void CheckRunProgram(IExpression program, IReadOnlyList<IExpression> args, IExpression? argsSeries,
                                 bool withTerminal, int line, int column, string example)
    {
        var programType = InferType(program);
        if (IsPipeList(programType))
        {
            if (args.Count > 0 || argsSeries != null)
                throw TypeError(
                    "a pipe from a list carries each program's arguments in the list",
                    "Each inner series is one program and its arguments, in order",
                    line, column,
                    "give a pipe from a list 'with arguments'",
                    "Put each program's arguments after its name, in its own series: (\"grep\", \"-v\", \"3\").");
            if (withTerminal)
                throw TypeError(
                    "a pipe from a list cannot say 'with the terminal'",
                    "A pipe carries each program's output to the next one, and 'with the terminal' "
                    + "sends it to the screen instead",
                    line, column,
                    "give a pipe the terminal",
                    "Drop 'with the terminal'. Written as a statement, 'Run <the list>.', the last program's output goes to the screen as it comes.");
            return;
        }
        if (programType != null && programType != CufetType.Text)
            throw TypeError(
                "the program to run must be text",
                null, line, column,
                $"use a {FormatType(programType)} as the program name",
                $"Write the program name as a text literal like \"{example}\", or use a text variable.");

        CheckRunArguments(args, argsSeries, line, column);
    }

    private CufetType InferRunExpr(RunExpression run)
    {
        CheckRunProgram(run.Program, run.Args, run.ArgsSeries, run.WithTerminal, run.Line, run.Column, "ls");

        if (run.Input != null)
        {
            // ⚠⚠ A contradiction, not a limitation. `with the terminal` gives the child the real
            // keyboard; `with input` types for it. Both asks are about the same descriptor, so the
            // refusal names which one to drop rather than quietly letting one win.
            if (run.WithTerminal)
                throw TypeError(
                    "a run cannot say both 'with the terminal' and 'with input'",
                    null, run.Line, run.Column,
                    "give the child the keyboard and type for it at the same time",
                    "'with the terminal' hands the child the real keyboard; 'with input' feeds it "
                    + "text instead. Drop 'with the terminal' to feed it, or drop 'with input' to "
                    + "let someone type.");

            var inputType = InferType(run.Input);
            if (inputType != null && inputType != CufetType.Text)
                throw TypeError(
                    "the input fed to a program must be text",
                    null, run.Line, run.Column,
                    $"feed a {FormatType(inputType)} to a program",
                    "A child reads bytes, so 'with input' takes text. Convert it first if you have "
                    + "something else.");
        }

        if (_inTryBlock)
            return RunResultType;

        if (!_inFailureHandledContext)
            throw NotHandled(
                "running a program", run.Line, run.Column,
                "use a run result without handling the launch failure",
                "Wrap in 'Try to: / In case of failure:', use 'but on failure <default>', or use 'or pass the failure off'.");

        return new FailureType(RunResultType);
    }

    /// <summary>
    /// `run &lt;program&gt;.` as a statement — launched for its effect, nothing kept.
    /// </summary>
    /// <remarks>
    /// ★ The same rules as the expression form, minus the result: the program and each argument
    /// must be text, and the launch can fail so it must be handled. Sharing the checks rather than
    /// restating them is the point — the two forms differ in what they GIVE BACK and in who gets the
    /// terminal, not in what they will accept.
    /// </remarks>
    private void CheckRunStatement(RunStatement run)
    {
        CheckRunProgram(run.Program, run.Args, run.ArgsSeries, withTerminal: false, run.Line, run.Column, "vim");

        // ⚠ Handled the same way as the expression form. Wanting no result does not make a launch
        // infallible — the program may not exist either way.
        if (_inTryBlock || _inFailureHandledContext) return;
        throw NotHandled(
            "running a program", run.Line, run.Column,
            "run a program without handling the launch failure",
            "Wrap it in 'Try to: / In case of failure:'.");
    }

    private void CheckTryStatement(TryStatement trySt)
    {
        if (trySt.FailureHandler == null && trySt.ExceptionHandler == null)
            throw TypeError(
                "a 'Try' block must have at least one handler",
                null, trySt.Line, trySt.Column,
                "write a Try block with no handlers",
                "Add 'In case of failure:' and/or 'In case of exception (the exception):' after the Try body.");

        // Body: only set _inTryBlock when there IS a failure handler, so CastExpression results
        // of FailureType(T) auto-unwrap to T. Without a failure handler, fallible calls inside
        // the body must be handled explicitly ('but on failure' / 'or pass the failure off').
        var savedInTryBlock = _inTryBlock;
        _inTryBlock = trySt.FailureHandler != null;
        var savedHandlerAround = _handlerAround;
        _handlerAround = null;
        EnterScope();
        Dictionary<string, TypeInfo> made;
        try { CheckBlock(trySt.Body); }
        finally { made = new Dictionary<string, TypeInfo>(Scope); ExitScope(); _inTryBlock = savedInTryBlock; _handlerAround = savedHandlerAround; }

        // Failure handler: bind "the failure" as FailureMarkerType.
        if (trySt.FailureHandler != null)
        {
            EnterScope();
            // ⚠ It lives where the `Try` does: the words of one caught inside a rabbit end with it.
            Scope["the failure"] = new TypeInfo(CufetType.FailureMarker,
                new VariableReference("the failure", trySt.Line, trySt.Column), trySt.Line, RabbitDepth: _rabbitDepth);
            _handlerAround = "In case of failure:";
            try { CheckBlock(trySt.FailureHandler); }
            finally { ExitScope(); _handlerAround = savedHandlerAround; }
        }

        // Exception handler: bind "the exception" as ExceptionMarkerType; set _inExceptionHandler.
        if (trySt.ExceptionHandler != null)
        {
            EnterScope();
            // The clause chooses the name; `exception` is what it is called when nothing said
            // otherwise. Bound with the article, the way `the failure` is beside it.
            var exceptionBinding = trySt.ExceptionBindingKey;
            Scope[exceptionBinding] = new TypeInfo(CufetType.ExceptionMarker,
                new VariableReference(exceptionBinding, trySt.Line, trySt.Column), trySt.Line);
            var savedInEx = _inExceptionHandler;
            _inExceptionHandler = true;
            _handlerAround = "In case of exception";
            try { CheckBlock(trySt.ExceptionHandler); }
            finally { _inExceptionHandler = savedInEx; _handlerAround = savedHandlerAround; ExitScope(); }
        }

        // What the body made outlives it when nothing but the body can reach the next statement —
        // the handlers are checked first, so none of them can read a name the body may not have made.
        if (KeepsBodyNames(trySt))
            foreach (var (name, info) in made)
                Scope[name] = info;
        else if (!_inPrelude && !_checkingBookLayer)
            foreach (var (name, info) in made)
                if (info.EstablishingLine > 0) _endedInATry.Add(name);
    }

    /// <summary>Whether the names a `Try` body defines are still defined after it.</summary>
    /// <remarks>
    /// ★ They are when every handler LEAVES — returns, or stops, skips or exits as a guard does — so
    /// the only way to the statement after the `Try` is through a body that ran to its end. The
    /// reasoning is the guard's: after `If x is void, return.`, x is not void.
    ///
    /// ★ An exception handler re-raises unless it says `Suppress.`, so one that never can is leaving
    /// already; one that can must leave some other way on every path.
    ///
    /// ⚠ The one definition, read by the checker, the interpreter and the compiler alike: each has to
    /// keep exactly the names the others do.
    /// </remarks>
    public static bool KeepsBodyNames(TryStatement trySt)
    {
        static bool Leaves(IReadOnlyList<IStatement> handler) =>
            DefinitelyReturns(handler) || LeavesTheBlock(handler);
        return (trySt.FailureHandler == null || Leaves(trySt.FailureHandler))
            && (trySt.ExceptionHandler == null || Leaves(trySt.ExceptionHandler)
                || !AstSearch.Contains(trySt.ExceptionHandler, node => node is SuppressStatement));
    }
}
