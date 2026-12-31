namespace Cufet.Interpreter;

public sealed partial class TypeChecker
{
    // ── Rabbits (block-scoped memory regions) ────────────────────────────────

    // "Pull a rabbit [as <name>]. ... Done."
    // Increments _rabbitDepth so every variable defined inside inherits that depth.
    // Downward-only enforcement:
    //   • Returning the rabbit → caught in CheckReturn (RabbitType guard).
    //   • A rabbit parameter declared with 'given (the rabbit r)' is RabbitType in the callee's
    //     scope; any attempt to return it hits the same CheckReturn guard.
    // Outward-only store invariant (CheckRegionStore):
    //   • Called at every store site (Becomes, SeriesAdd, SeriesSet, MapSet, field sets).
    //   • source.depth > target.depth → error (shorter-lived into longer-lived).
    /// <summary>The rabbit's object type, from the prelude — the one every rabbit binding has.</summary>
    /// <remarks>
    /// Looked up rather than cached: the registered ObjectType is REPLACED as the checker fills
    /// things in, so a held reference goes stale — the same trap the book layers have. The
    /// fallback keeps a checker running on a program assembled without the prelude (the tests
    /// that build one by hand) rather than crashing on a missing name.
    /// </remarks>
    private CufetType RabbitObjectType() =>
        _objectDefs.TryGetValue(RabbitModuleName, out var rabbitType)
            ? rabbitType
            : new ObjectType(RabbitModuleName, [], [], []);

    // The mode of every rabbit open around the code being checked, innermost last, with a task
    // body of an automatic rabbit marked as such — a task given to that rabbit from INSIDE one of
    // its own tasks would arrive after the rabbit already chose, so it is refused.
    private readonly List<(string? Mode, bool InTask)> _rabbitModes = [];
    // Where each open rabbit's own scope sits in _scopes, parallel to the list above.
    private readonly List<int> _rabbitScopes = [];

    private void CheckPullRabbit(PullRabbitStatement prs)
    {
        _rabbitModes.Add((prs.Mode, false));
        _heldToDone.Add(prs.Mode == "automatic" ? HeldToDone(prs.Body) : null);
        _rabbitScopes.Add(_scopes.Count);
        try { CheckPullRabbitBody(prs); }
        finally { _rabbitModes.RemoveAt(_rabbitModes.Count - 1); _heldToDone.RemoveAt(_heldToDone.Count - 1); _rabbitScopes.RemoveAt(_rabbitScopes.Count - 1); }
    }

    private void CheckPullRabbitBody(PullRabbitStatement prs)
    {
        _rabbitDepth++;
        EnterScope();
        if (prs.Name != null)
            Scope[prs.Name] = new TypeInfo(
                RabbitObjectType(),
                new VariableReference(prs.Name, prs.Line, prs.Column),
                prs.Line,
                RabbitDepth: _rabbitDepth);
        try { CheckBlock(prs.Body); }
        finally { ExitScope(); _rabbitDepth--; }
    }

    private const string OwnCopyInATask =
        "A task gets its own copy of whatever it uses from outside, so the change would be made to the copy, and nothing outside would see it";
    private const string SendItBack =
        "Give the new value back with 'Return', and ask for it with 'the awaited result of …'. Or send it through a channel.";

    // "Have rabbit start a task [as <name>]: ... Done."
    // Static checks:
    //   1. Must be inside an active rabbit (_rabbitDepth > 0) — enforced redundantly here
    //      and in the parser (parse error fires first; this is a belt-and-suspenders guard).
    //   2. Task body type-checks as a scope at the current rabbit depth. The task is
    //      structured (joins before its rabbit's Done.), so it is shorter-lived than the
    //      rabbit → no new soundness machinery needed.
    //   3. (slice 4) Return type inferred from the task body (same _inferringLambdaReturn
    //      machinery as lambdas). If the body has failure returns, _overloadBodyIsFallible
    //      is set so the inferred type is wrapped in FailureType(T). The result type is
    //      stored on a TaskHandleType bound to the task's name in the enclosing scope.
    private void CheckLaunchTask(LaunchTaskStatement lts)
    {
        if (_rabbitDepth == 0)
            throw TypeError(
                "'Have rabbit start a task' requires an active rabbit",
                null, lts.Line, lts.Column,
                "spawning a task outside any rabbit scope",
                "Wrap the task spawn in 'Pull a rabbit. ... Done.'");

        // ★ A named rabbit has to BE one, and has to be the one that will join the task. A task is
        // joined by its rabbit's `Done.`, so naming an OUTER rabbit from an inner block would mean a
        // task outliving the block it was written in — a lifetime extension, not a spelling.
        // Refused for now rather than half-built; the rule the user set is that agents sharing work
        // share a block, and this keeps the structured-join guarantee exactly as it was.
        if (lts.RabbitName is { } named)
        {
            if (!TryLookup(named, out var info) || !IsRabbitType(info!.Type))
                throw TypeError(
                    $"'{named}' is not a rabbit",
                    "Only a rabbit can be given a task",
                    lts.Line, lts.Column,
                    $"give a task to '{named}'",
                    $"Name a rabbit pulled with 'Pull a rabbit as {named}.', or write "
                  + "'Have rabbit start a task' for the enclosing one.");

            if (info.RabbitDepth != _rabbitDepth)
                throw TypeError(
                    $"'{named}' is not the rabbit this block belongs to",
                    $"A task is joined by its rabbit's 'Done.', so '{named}' would have to outlive this block",
                    lts.Line, lts.Column,
                    $"give work to a rabbit pulled further out",
                    "Give the task to the rabbit pulled in this block, or move the work out to where "
                  + $"'{named}' was pulled.");
        }

        // ★★ A task may not CHANGE what it captured, and the refusal lives HERE so that `check`,
        // the interpreter and the compiler all give one answer. It was the code generator's alone
        // until 2026-09-19, and the three tools disagreed: MEASURED on `tally becomes tally + 5`
        // inside a task, `check` passed, the interpreter printed 5 (it hands a task body the LIVE
        // enclosing binding), and `build` refused. One program, three answers.
        //
        // ⚠ Only an OBSERVABLE write is refused — something outside the task reads the name
        // afterwards — because that is the case where the backends genuinely differ. A write
        // nothing reads still only warns, from the compiler, where saying so costs nothing:
        // refusing it would be a rule wider than its reason.
        // ★ Not for an automatic rabbit's task: it runs on the rabbit's own flow, with nothing
        // beside it, so a change to what it uses lands where everyone sees it. See CheckTaskMode.
        // ★ What it changes by hand here; what it hands to a function below, once the body has been
        // checked and the kind of each value handed over is known.
        void RefuseChange(string captured)
        {
            if (lts.Binder == null && TaskCaptures.WriteIsObservable(_wholeProgram, lts.Body, captured))
                throw TypeError(
                    $"this task changes '{captured}', which was made outside the task",
                    OwnCopyInATask,
                    lts.Line, lts.Column,
                    $"change '{captured}' from inside a task",
                    SendItBack);
        }
        foreach (var captured in TaskCaptures.Of(lts.Body, n => TryLookup(n, out _)))
            if (TaskCaptures.MayMutate(lts.Body, captured, calls: false)) RefuseChange(captured);

        // ★★ Nor through a function value it captured. A task gets its own copy of a function value
        // and of what it captured, as of every other capture (since 2026-12-17), so one whose body
        // changes a name it captured changes the task's copy, and nothing outside sees it: the
        // reason the change is refused above. Until then a function value crossed as itself, its env
        // SHARED, and the change raced the other thread: MEASURED 2026-12-10, found by
        // docs/soundness/model/ (`tasks`), a lambda that inserted a series it made into a series from
        // the rabbit, cast by a task, read freed memory under AddressSanitizer. Judged by the lambda the name was defined as: one that
        // stores a series cannot be given another name or kept anywhere else (the closure rules).
        // One that changes only numbers or text cannot be kept in a series or handed back either
        // (ChangesCaptured, 2026-12-11); one handed in as a parameter is judged where it is handed
        // over, by the parameter's Tasked mark set here (SOUNDNESS §8).
        if (lts.Binder == null)
            foreach (var captured in TaskCaptures.Of(lts.Body, n => TryLookup(n, out _)))
            {
                // A function parameter: what it changes is judged where it is handed over (Tasked).
                if (FunctionParameter(captured) is { } handedIn) handedIn.Owner.Summary?.Tasked.Add(handedIn.Index);
                if (TryLookup(captured, out var held) && held!.Type is FunctionType
                    && held.EstablishingExpr is LambdaLiteral made
                    && ChangedThrough(made.Body, made.Parameters.Select(p => p.Name)).FirstOrDefault() is { } changed)
                    throw TypeError(
                        $"this task uses '{captured}', a function that changes '{changed}' from outside the task",
                        "A task gets its own copy of a function value and of what it captured — so the change would be made to the task's copy, "
                      + "and nothing outside the task would see it",
                        lts.Line, lts.Column,
                        $"use '{captured}' inside a task",
                        "Make the change outside the task, from what the task sends back or returns.");
                // ★ One that changes what it captured less plainly (2026-12-16, SOUNDNESS §8): known once
                // every body has been checked, for a function the program names. One that GIVES BACK what
                // it captured was refused too, while the task would have held the other thread's very
                // series; it holds its own copy now (2026-12-17).
                if (held is not { IsPulledModule: false }) continue;
                if (held.Type is FunctionType function && IsNamedFunction(captured, held))
                    _taskUses.Add((function.Stores, captured, lts.Line, lts.Column));
            }

        var guardType = CheckTaskMode(lts);

        bool bodyIsFallible = HasDirectFailureReturn(lts.Body);

        var prevInFunction       = _inFunction;
        var prevExpectedReturn   = _expectedReturnType;
        var prevFunctionLine     = _functionDeclarationLine;
        var prevInferring        = _inferringLambdaReturn;
        var prevOverloadFallible = _overloadBodyIsFallible;
        var prevSaysItFails      = _returnsSayItFails;
        var prevFailureReturned  = _failureReturned;

        _inFunction              = true;
        _expectedReturnType      = null;
        _inferringLambdaReturn   = true;
        _functionDeclarationLine = lts.Line;
        _overloadBodyIsFallible  = bodyIsFallible;
        _returnsSayItFails       = true;
        _failureReturned         = false;

        CufetType? inferredResultType = null;
        EnterScope();
        bool markedTask = false;
        if (_rabbitModes.Count > 0 && _rabbitModes[^1].Mode == "automatic")
        {
            _rabbitModes[^1] = (_rabbitModes[^1].Mode, true);
            markedTask = true;
        }
        var narrowed = markedTask ? NarrowForDone(_heldToDone[^1]!.Value) : null;
        int givenBefore = _given.Count;
        // Not an automatic rabbit's, which runs on the rabbit's own flow.
        if (lts.Binder == null) _openTasks.Add(new OpenTask(lts.Body, TypeInfo.LastSerial));
        if (lts.Binder is { } binder && guardType != null)
            Scope[binder] = new TypeInfo(guardType, new DeliveryExpression(lts.Source!, lts.Line, lts.Column),
                                         lts.Line, false, _rabbitDepth);
        try
        {
            CheckBlock(lts.Body);
            inferredResultType = _expectedReturnType ?? (_failureReturned ? CufetType.FailureMarker : null);
        }
        finally
        {
            if (lts.Binder == null) _openTasks.RemoveAt(_openTasks.Count - 1);
            _inFunction              = prevInFunction;
            _expectedReturnType      = prevExpectedReturn;
            _functionDeclarationLine = prevFunctionLine;
            _inferringLambdaReturn   = prevInferring;
            _overloadBodyIsFallible  = prevOverloadFallible;
            _returnsSayItFails       = prevSaysItFails;
            _failureReturned         = prevFailureReturned;
            if (markedTask) _rabbitModes[^1] = (_rabbitModes[^1].Mode, false);
            ExitScope();
            if (narrowed != null) { PutAllNarrowings(narrowed); EndNarrowingsGivenSince(givenBefore); }
        }

        lts.Changes = [.. TaskCaptures.Of(lts.Body, n => TryLookup(n, out _))
            .Where(name => TaskCaptures.MayMutate(lts.Body, name, handing: HandingOf(name)))];
        foreach (var captured in lts.Changes) RefuseChange(captured);
        // A method it casts on something captured is judged once every body has been checked.
        if (lts.Binder == null)
            foreach (var captured in TaskCaptures.Of(lts.Body, n => TryLookup(n, out _)))
                foreach (var cast in MethodsCastOn(lts.Body, captured)) _castsInTasks.Add((lts, captured, cast));

        // A task that returns a value on some path must return on every path — same rule as
        // lambdas (whose result type is likewise inferred). Otherwise a task could fall off its
        // end without setting a result, and awaiting it would have no value to give back. Tasks
        // with no returns stay fire-and-forget (inferredResultType == null) and are exempt.
        if (inferredResultType != null && !DefinitelyReturns(lts.Body))
            throw TypeError(
                $"this task is inferred to give back a {FormatType(inferredResultType)}, but it can reach its end without returning one",
                null,
                lts.Line, lts.Column,
                "start a task that might not return a value",
                "Make sure every path through the task ends with a return statement — or remove the returns to make it fire-and-forget.");

        // ⚠ PROVISIONAL — not a principle. A named task may not give back a function, or anything
        // holding one. Compiled, a function made inside a task belongs to that task's arena, gone
        // once the task ends, so the compiler refused it while the interpreter ran it. Nothing in
        // the repository did it (2026-11-28), so it is refused in both rather than built. If someone
        // asks for it, lifting this means copying a closure out of a task — that is the real work.
        if (lts.Name != null && inferredResultType != null && ResultHoldsFunction(inferredResultType, []))
            throw TypeError(
                $"'{lts.Name}' gives back a {FormatType(inferredResultType)}, and what a named task gives back cannot hold a function",
                null,
                lts.Line, lts.Column,
                "give back a function from a task",
                "A function made inside a task belongs to that task, which is gone once it ends. Give back what the "
              + "function would work out instead, or make the function outside the task.");

        lts.Gives = inferredResultType ?? CufetType.Void;
        if (lts.Name != null)
            Scope[lts.Name] = new TypeInfo(
                new TaskHandleType(inferredResultType),
                new VariableReference(lts.Name, lts.Line, lts.Column),
                lts.Line);
    }

    /// <summary>
    /// The rules a rabbit's mode puts on its tasks; returns what the task's delivery is called
    /// as (`voidable T`), or null for a task that waits on nothing.
    /// </summary>
    /// <remarks>
    /// ★ An automatic rabbit runs exactly ONE of its tasks — the one whose delivery was sent first —
    /// so every task it has must say what it waits on, and no other rabbit's task may. A task that
    /// may never run cannot be named, because nothing could await it.
    /// </remarks>
    private CufetType? CheckTaskMode(LaunchTaskStatement lts)
    {
        var (mode, inTask) = _rabbitModes.Count > 0 ? _rabbitModes[^1] : (null, false);
        bool automatic = mode == "automatic";

        if (automatic && inTask)
            throw TypeError(
                "this task is given to an automatic rabbit from inside one of its own tasks",
                "An automatic rabbit chooses its one task at its 'Done.', so a task started by that task would arrive after the choice",
                lts.Line, lts.Column,
                "start a task inside a task of an automatic rabbit",
                "Pull a rabbit inside the task and give the new task to that one.");

        if (lts.Binder == null)
        {
            if (automatic)
                throw TypeError(
                    "every task of an automatic rabbit waits on a channel",
                    "An automatic rabbit runs the one task whose delivery was sent first, so a task waiting on nothing could never be chosen",
                    lts.Line, lts.Column,
                    "start a task in an automatic rabbit without saying what it waits on",
                    "Say which channel it waits on and what to call the delivery: 'Have rabbit start a task for an order in orders:'.");
            return null;
        }

        if (!automatic)
            throw TypeError(
                "only a task of an automatic rabbit waits on a channel this way",
                "'for an order in orders' says the task is one of several alternatives, and only an automatic rabbit chooses between them",
                lts.Line, lts.Column,
                $"start a task for '{lts.Binder}' in a {mode ?? "parallel"} rabbit",
                "Pull the rabbit as 'Pull an automatic rabbit.', or take the value inside the task with 'the delivery from <channel>'.");

        if (lts.Name != null)
            throw TypeError(
                $"a task of an automatic rabbit cannot be named '{lts.Name}'",
                "Only one of an automatic rabbit's tasks runs, so a name could stand for a task that never ran, with no result to await",
                lts.Line, lts.Column,
                "name a task of an automatic rabbit",
                "Leave the name off. To get a value out, send it through a channel from inside the task.");

        if (TryLookup(lts.Binder, out _))
            throw TypeError(
                $"'{lts.Binder}' already names something here",
                null, lts.Line, lts.Column,
                $"call this task's delivery '{lts.Binder}'",
                "Pick a name that is not already in use for the delivery.");

        // ★ The chosen task runs at the rabbit's `Done.`, as the rabbit's own code. So a `Return`
        // in it would leave whatever the rabbit sits in, and a name from a block that ended
        // before `Done.` — the loop that offered the task, an `If` arm — is gone by then.
        if (HasOwnReturn(lts.Body))
            throw TypeError(
                "a task of an automatic rabbit cannot return",
                "The chosen task runs as the rabbit's own code at its 'Done.', so a return would leave what the rabbit sits in",
                lts.Line, lts.Column,
                "return from a task of an automatic rabbit",
                "Let the task reach its end; use 'If' and 'Otherwise' to skip the rest.");
        int rabbitScope = _rabbitScopes.Count > 0 ? _rabbitScopes[^1] : 0;
        foreach (var used in TaskCaptures.Of(lts.Body, n => TryLookup(n, out _)))
            if (ScopeOf(used) > rabbitScope)
                throw TypeError(
                    $"'{used}' ends before this automatic rabbit chooses",
                    $"The chosen task runs at the rabbit's 'Done.', and '{used}' belongs to a block that has ended by then",
                    lts.Line, lts.Column,
                    $"use '{used}' in a task of an automatic rabbit",
                    $"Define '{used}' in the rabbit's own body, or outside the rabbit.");

        var sourceType = InferType(lts.Source!);
        if (sourceType is not ChannelType ct)
        {
            if (sourceType != null)
                throw TypeError(
                    $"a task waits on a channel, but '{lts.Binder}' would come from a {FormatType(sourceType)}",
                    null, lts.Line, lts.Column,
                    $"wait on a {FormatType(sourceType)}",
                    "The expression after 'in' must be a channel.");
            return new VoidableType(CufetType.Number);
        }
        return new VoidableType(ct.ElementType);
    }

    /// <summary>The index in _scopes of the innermost scope holding the name, or -1.</summary>
    private int ScopeOf(string name)
    {
        for (int i = _scopes.Count - 1; i >= 0; i--)
            if (_scopes[i].ContainsKey(name)) return i;
        return -1;
    }

    /// <summary>Whether a body returns from ITSELF — a return inside a function, a lambda, an
    /// object or another task it holds belongs to that.</summary>
    private static bool HasOwnReturn(object? node) => node switch
    {
        null or string => false,
        ReturnStatement => true,
        BindStatement or LambdaLiteral or LaunchTaskStatement or ObjectDefinition
            or GetterDeclaration or SetterDeclaration or UnmakerDeclaration or OperatorOverloadDeclaration => false,
        System.Collections.IEnumerable items => items.Cast<object?>().Any(HasOwnReturn),
        _ when node.GetType().Namespace == typeof(Program).Namespace && node is not CufetType
            => AstShape.PartsOf(node).Any(p => p.GetIndexParameters().Length == 0 && HasOwnReturn(p.GetValue(node))),
        _ => false,
    };

    // ── Outward-only store invariant helpers ─────────────────────────────────

    // Series, maps, sets, chases, objects, and matrices are reference types tracked by rabbit depth.
    // Value types (number, text, fact, record) may be stored anywhere without constraint.
    // ★ NOTE (ESC.1): this SHALLOW, top-level test governs the existing REJECTIONS only, and is
    // deliberately left alone — the TypeChecker is shared, so widening it would reject programs the
    // interpreter runs fine. The escape ANNOTATION below uses the structural test instead.
    // ⚠ AddressType is here and deliberately NOT in IsRegionBearing below, and the two answer
    // different questions. This one decides what gets REFUSED for outliving its rabbit, and an
    // address must be: "leaving the block ends the pointer" is the whole safety claim, and without
    // this arm a rabbit-scoped handle could be inserted into a series declared outside and read
    // after `Done.` — measured, on both backends, before this line existed. IsRegionBearing asks
    // whether the compiler must deep-COPY a value into the destination's arena, and an address must
    // never be copied anywhere: it is not arena memory, it is C's.
    // ⚠ And a VOIDABLE address too, which is what every axiom gives back: without that arm the
    // wrapper laundered the handle past this test, and an address stored into a series made in an
    // outer rabbit was read after its `and free it with` had run — measured 2026-11-25, the
    // interpreter printed freed memory. Only the address is unwrapped: a voidable series is a copy
    // of a value, and widening that would refuse programs that are sound (see ESC.1 below).
    /// <summary>A value whose region is tracked: one held by reference, or a record that holds a
    /// container, which lives where that container lives (2026-12-11, SOUNDNESS section 7, *Records*).</summary>
    /// <remarks>★ The record half was missing everywhere a depth is recorded — a call's result, a
    /// getter's, a field's — while the compiler copied a record out whole, which covered for it. Once
    /// a record's series is shared rather than copied, a record a call made in a rabbit was kept
    /// outside it and read freed memory (found by `against_cufet.py records`, seeds 128 and 129).</remarks>
    private bool TracksDepth(CufetType? t) => IsReferenceType(t) || t is RecordType && HoldsContainer(t, null);

    private static bool IsReferenceType(CufetType? t) =>
        t is SeriesType or MapType or SetType or ChaseType or ObjectType or MatrixType or ChannelType or AddressType
            or VoidableType { Inner: AddressType };

    // ── ESC.1 — the STRUCTURAL region-bearing test ───────────────────────────
    // `IsReferenceType` is a TOP-LEVEL test: it misses `text` entirely, and every value-typed
    // WRAPPER (record / voidable / failable / union) launders even a COVERED type past it — a
    // record holding a series is the proof, so "add text to the list" would not be a fix.
    //
    // A type is REGION-BEARING when its COMPILED representation holds an arena pointer anywhere in
    // its shape. This is exactly the complement of the compiler's `IsChanPod` ("transitively free of
    // arena pointers"), and it walks the SAME shape as the channel deep-copy families (record →
    // per-field, series → element, union → per-case). It lives here, in the shared project, so the
    // checker and the compiler consume ONE definition rather than two that can drift; a test locks
    // it against `IsChanPod`'s complement.
    //
    // ObjectType is treated as region-bearing unconditionally: its fields may be arena pointers, and
    // parser-produced "shell" ObjectTypes carry no field list, so reading fields here could answer
    // "no" for an object that actually holds a series. (Bare object stores are rejected by the
    // shallow test anyway, so this conservatism costs nothing observable.)
    public static bool IsRegionBearing(CufetType? t) => IsRegionBearing(t, new HashSet<string>());

    private static bool IsRegionBearing(CufetType? t, HashSet<string> seen) => t switch
    {
        null                     => false,
        // bits is a flat value (pattern + base + width) with no pointer in it, so it carries no
        // region. Explicit rather than left to the default arm below, whose comment enumerates
        // what falls through and would otherwise have to be read as covering scalars too.
        NumberType or BitsType or FactType => false,
        VoidType                 => false,
        TextType                 => true,   // ★ arena-allocated in the compiler; the reported UAF
        SeriesType or MapType or SetType or ChaseType => true,
        MatrixType or ChannelType => true,
        FailureMarkerType        => true,   // a message and a category, both text (2026-12-28)
        FunctionType             => true,   // a closure env is arena-allocated (ESC.4 territory)
        // ★ A stash IS a closure — it lowers to one before either backend sees it — so it has to
        // give the same answer as the line above. It gave `false` via the catch-all, which is only
        // unreachable because the compiler's own closure-escape rule catches the escaping program
        // downstream. Agreeing with the type it becomes is the point; relying on a later pass to
        // cover for this one is not.
        StashType                => true,
        ObjectType               => true,   // conservative — see the note above
        RecordType rt            => rt.PositionalTypes.Any(p => IsRegionBearing(p, seen))
                                 || rt.NamedFields.Any(f => IsRegionBearing(f.Type, seen)),
        VoidableType vt          => IsRegionBearing(vt.Inner, seen),
        FailureType ft           => IsRegionBearing(ft.Inner, seen),
        // An OPEN union can hold anything ever widened into it — conservatively region-bearing.
        UnionType ut             => ut.Cases == null || ut.Cases.Any(c => IsRegionBearing(c, seen)),
        _                        => false,  // interface / task handle / rabbit / book — no payload
    };

    /// <summary>The names, in ordinal order, that a function captured and its body may change.</summary>
    private IEnumerable<string> ChangedThrough(IReadOnlyList<IStatement> body, IEnumerable<string> parameters)
    {
        var own = parameters.ToHashSet(StringComparer.Ordinal);
        foreach (var name in TaskCaptures.Of(body, n => TryLookup(n, out _)))
            if (!own.Contains(name) && TaskCaptures.MayMutate(body, name, handing: HandingOf(name)))
                yield return name;
    }

    /// <summary>Notes what a function whose body has been checked changes of what it captured, and each
    /// method it casts on something captured, to be judged once every body has been checked.</summary>
    private void NoteChanged(StoreSummary function, IReadOnlyList<IStatement> body, IEnumerable<string> parameters,
                             Func<string, bool>? captured = null)
    {
        var own = parameters.ToHashSet(StringComparer.Ordinal);
        function.Changed.UnionWith(ChangedThrough(body, own).Where(name => captured?.Invoke(name) != false));
        foreach (var name in TaskCaptures.Of(body, n => TryLookup(n, out _)))
            if (!own.Contains(name) && captured?.Invoke(name) != false)
                foreach (var cast in MethodsCastOn(body, name)) _changedByMethod.Add((function, name, cast));
    }

    /// <summary>What a body that has been checked hands to functions of this name's value.</summary>
    /// <remarks>★ A channel is shared on purpose: what a function sends through one is no change to it.</remarks>
    private TaskCaptures.Handing HandingOf(string name) => new(
        TryLookup(name, out var info) && info!.Type is { } type
            && (type is ChannelType || !FieldHoldsContainer(type, new HashSet<string>(StringComparer.Ordinal))),
        _readsInPlace.Contains, _castOn.ContainsKey);

    /// <summary>A name the program says the function of: bound by `Bind`, or defined as one with no name,
    /// and never given another.</summary>
    private bool IsNamedFunction(string name, TypeInfo held) =>
        !held.IsParameter
        && held.EstablishingExpr is LambdaLiteral or VariableReference { Line: 0, Column: 0 }
        && (_wholeProgram == null || !ReboundNames(_wholeProgram.Statements).Contains(name));

    // Returns the rabbit depth of an expression's value.
    //   VariableReference       → stored depth from its TypeInfo.
    //   Reference-type literal  → _rabbitDepth (born here, in current rabbit).
    //   CastExpression          → depth from _castDepthCache (set by InferCastExpr using the
    //                             callee's ReturnDepthSignature + receiver depth at the call site).
    //   PossessiveAccess        → depth from _possessiveDepthCache (set by InferPossessiveAccess;
    //                             = receiver depth for fields; getter-sig-derived for getters).
    //   RecordNamedAccess       → depth from _rnaDepthCache (set by InferRecordNamedAccess;
    //                             same logic as possessive, for 'the member of obj' syntax).
    //   `but on failure`, `or pass the failure off`, `but void is`, `when … otherwise`
    //                           → the deeper of their sides.
    //   Anything else           → 0 (value type, unknown — treated as safe).
    private int ValueDepthOf(IExpression expr, CufetType? inferredType)
    {
        if (!TracksDepth(inferredType)) return 0;
        if (expr is VariableReference vr && TryLookup(vr.Name, out var ti)) return ti.RabbitDepth;
        if (expr is RecordLiteral or ObjectLiteral) return FieldsDepth(expr, inferredType, ValueDepthOf);
        if (expr is SeriesLiteral or MapLiteral or SetLiteral or ChaseLiteral or MatrixLiteral or MatrixSized
                 or ObjectLiteral or RangeExpression or ChannelCreation)
            return _rabbitDepth;
        if (expr is CastExpression cast && _castDepthCache.TryGetValue(cast, out var cachedDepth))
            return cachedDepth;
        if (expr is PossessiveAccess poss && _possessiveDepthCache.TryGetValue(poss, out var possDepth))
            return possDepth;
        if (expr is RecordNamedAccess rna && _rnaDepthCache.TryGetValue(rna, out var rnaDepth))
            return rnaDepth;
        // ★ A value that is one of two others is as deep as the deeper. Each side is judged by the
        // whole's type: the fallible or voidable side's own type is not a reference type, and would
        // say 0 — "no name, so a store copies it". That let `v becomes (cast f on (w) but on failure w).`
        // keep a call's result outside its rabbit, which the call alone may not do (SOUNDNESS §9), and
        // the compiler then copied what the interpreter shares (2026-12-10, SOUNDNESS §7).
        switch (expr)
        {
            case FailureFallback either:      return Math.Max(ValueDepthOf(either.Fallible, inferredType), ValueDepthOf(either.Default, inferredType));
            case FailurePropagate passed:     return ValueDepthOf(passed.Fallible, inferredType);
            case ButVoidDefault either:       return Math.Max(ValueDepthOf(either.Voidable, inferredType), ValueDepthOf(either.Default, inferredType));
            case ConditionalExpression either: return Math.Max(ValueDepthOf(either.Value, inferredType), ValueDepthOf(either.Alternative, inferredType));
            // ★ An element, of a series or a map, is no deeper than what it is read out of, and that is
            // all that is known of it. Taken as 0, a row of a table made in a rabbit was kept outside
            // it and COPIED, so the compiled name was a different series from the interpreter's
            // whenever the row had come from outside (2026-12-10, SOUNDNESS §7). Copying is what the
            // ruling on a call's result turned down (SOUNDNESS §9), so it is refused instead.
            // ⚠ PROVISIONAL: it refuses a row that came from outside too, which is safe to keep. A
            // second bound per name, the deepest thing stored INTO it (a ceiling, the mirror of the
            // floor in TypeChecker.Stores.cs), would refuse only a row that may be made here
            // (ROADMAP). Nobody has asked for that yet; no program in the corpus is refused by this.
            case SeriesAccess access:         return ValueDepthOf(access.Target, inferredType);
            case MapLookup lookup:            return ValueDepthOf(lookup.Map, inferredType);
        }
        // ★ An address comes only from foreign source, and the rabbit open where it was got is the
        // one whose `Done.` may free it — so one nothing else places was made HERE, never at 0.
        if (inferredType is AddressType or VoidableType { Inner: AddressType }) return _rabbitDepth;
        return 0;
    }

    // Returns the rabbit depth of a container expression (the target of a set/insert).
    // Falls back to _rabbitDepth when the target isn't a plain variable reference, so
    // complex target expressions are treated as same-depth (avoids false positives).
    private int ContainerDepthOf(IExpression expr) =>
        expr is VariableReference vr && TryLookup(vr.Name, out var ti) ? ti.RabbitDepth : _rabbitDepth;

    // ── ESC.1 — escape ANNOTATION (no rejections) ────────────────────────────
    // Same depth arithmetic as ValueDepthOf, but gated on the STRUCTURAL region test so it also
    // sees text and region-bearing wrappers. Returns the destination depth when the value would
    // outlive its own region (valueDepth > targetDepth) — i.e. when the compiler must copy it into
    // the destination's arena — and null otherwise (no escape, no copy: keeps copying TIGHT).
    // ★ TWO things hang off this annotation, and they have DIFFERENT triggers:
    //   1. deep-copying the stored VALUE into the destination's arena — only region-bearing values
    //      need it, and the compiler's EmitEscapeCopy no-ops on the rest by itself;
    //   2. redirecting the destination CONTAINER's own growth — a series/map `_ensure` realloc —
    //      into that arena, which is needed whenever the destination outlives the region we are
    //      standing in, WHATEVER its element type.
    // Gating the whole annotation on the value being region-bearing missed (2) entirely: a
    // `series of number` declared outside a rabbit and appended to inside one had its data buffer
    // reallocated into the rabbit's arena, so the series dangled after `Done.` even though every
    // element was a plain value. (Found in examples/concurrency/parallelsum.cufe.) So a non-region-bearing
    // value takes the depth of the store SITE — which is what decides (2).
    private int? EscapeDepthFor(IExpression valueExpr, CufetType? valueType, int targetDepth) =>
        EscapingFrom(valueExpr, valueType) > targetDepth ? targetDepth : null;

    /// <summary>A record or an object made here lives as deep as the deepest thing in its fields: as deep
    /// as the series it was given, by <paramref name="depthOf"/>, and no deeper than the program for one
    /// that holds nothing in a region.</summary>
    /// <remarks>★ It used to be taken as made HERE, as a series written out is. A record was then copied
    /// out of a rabbit whole, the series in it too, so the compiled program no longer shared a series the
    /// interpreter shares; and an object was refused, though nothing in it dies with the rabbit
    /// (2026-12-11, SOUNDNESS section 7, *Records*). A copy of one shares its series (GRAMMAR, *Value vs.
    /// reference semantics*), so a series in it from outside is still that series outside.
    /// ⚠ What this does not read is taken as made here, as before: a field that is a voidable, a union or
    /// a failure holding something in a region, a default filled in for a field that holds one, an
    /// object that embeds another, and one of a template.</remarks>
    private int FieldsDepth(IExpression expr, CufetType? type, Func<IExpression, CufetType?, int> depthOf)
    {
        var parts = new List<(IExpression, CufetType?)>();
        if (expr is RecordLiteral record && type is RecordType recordType)
        {
            if (record.PositionalFields.Count != recordType.PositionalTypes.Count) return _rabbitDepth;
            for (int i = 0; i < record.PositionalFields.Count; i++) parts.Add((record.PositionalFields[i], recordType.PositionalTypes[i]));
            foreach (var (name, value) in record.NamedFields)
            {
                int at = recordType.NamedFields.ToList().FindIndex(f => f.Name == name);
                if (at < 0) return _rabbitDepth;
                parts.Add((value, recordType.NamedFields[at].Type));
            }
        }
        else if (expr is ObjectLiteral made && made.TypeArguments is not { Count: > 0 }
                 && _objectDefs.TryGetValue(made.TypeName, out var def) && def.EmbeddedTypeName == null)
        {
            if (made.PositionalValues.Count != def.PositionalTypes.Count) return _rabbitDepth;
            for (int i = 0; i < made.PositionalValues.Count; i++) parts.Add((made.PositionalValues[i], def.PositionalTypes[i]));
            foreach (var (name, _) in made.FilledDefaults ?? [])
            {
                int at = def.NamedFields.ToList().FindIndex(f => f.FieldName == name);
                if (at < 0 || IsRegionBearing(def.NamedFields[at].FieldType)) return _rabbitDepth;
            }
            foreach (var (name, value) in made.NamedValues)
            {
                int at = def.NamedFields.ToList().FindIndex(f => f.FieldName == name);
                if (at < 0) return _rabbitDepth;
                parts.Add((value, def.NamedFields[at].FieldType));
            }
        }
        else return _rabbitDepth;
        int depth = 0;
        foreach (var (value, fieldType) in parts)
        {
            if (fieldType is VoidableType or UnionType or FailureType && IsRegionBearing(fieldType)) return _rabbitDepth;
            depth = Math.Max(depth, IsRegionBearing(fieldType) ? depthOf(value, fieldType) : 0);
        }
        return depth;
    }

    private int EscapingFrom(IExpression valueExpr, CufetType? valueType) =>
            !IsRegionBearing(valueType) ? _rabbitDepth
            : valueExpr is RecordLiteral or ObjectLiteral ? FieldsDepth(valueExpr, valueType, EscapingFrom)
            : valueType is FunctionType ? LivesAt(valueExpr)
            // ★ One of two values is from wherever the deeper side is, each side judged by the whole's
            // type, as in ValueDepthOf. Taken as BORN HERE, `v becomes (cast f on (outer) but on
            // failure outer).` in a rabbit was copied out, and the compiled `v` was no longer the
            // `outer` the interpreter shows (2026-12-10).
            : valueExpr is FailureFallback ff ? Math.Max(EscapingFrom(ff.Fallible, valueType), EscapingFrom(ff.Default, valueType))
            : valueExpr is FailurePropagate fp ? EscapingFrom(fp.Fallible, valueType)
            : valueExpr is ButVoidDefault bv ? Math.Max(EscapingFrom(bv.Voidable, valueType), EscapingFrom(bv.Default, valueType))
            : valueExpr is ConditionalExpression ce ? Math.Max(EscapingFrom(ce.Value, valueType), EscapingFrom(ce.Alternative, valueType))
            // An element is from no deeper than what it is read out of: one of an outer table is not
            // copied out of a rabbit, and is the very series the interpreter shows (2026-12-10).
            : valueExpr is SeriesAccess sa ? EscapingFrom(sa.Target, valueType)
            : valueExpr is MapLookup ml ? EscapingFrom(ml.Map, valueType)
            : valueExpr is VariableReference vr && TryLookup(vr.Name, out var ti) ? ti.RabbitDepth
            : valueExpr is CastExpression cast && _castDepthCache.TryGetValue(cast, out var cd) ? cd
            : valueExpr is PossessiveAccess poss && _possessiveDepthCache.TryGetValue(poss, out var pd) ? pd
            : valueExpr is RecordNamedAccess rna && _rnaDepthCache.TryGetValue(rna, out var rd) ? rd
            // Anything else (a literal, a concatenation, a conversion, …) is BORN HERE, so it
            // belongs to the region currently open.
            : _rabbitDepth;

    // ── Where a shared constant lives ────────────────────────────────────────

    /// <summary>
    /// Where the value of a `permanently` constant lives, so that a body may read it after its block.
    /// </summary>
    /// <remarks>
    /// ★ A constant written in a rabbit is read by functions, and a function can be called after the
    /// rabbit's `Done.`. Left in the rabbit, a series read that way was freed memory (2026-11-24). So
    /// it lives with the program: made there when its line makes it, copied there when all it took from
    /// the region is text, which cannot change. A series or a map the region holds cannot be moved
    /// without becoming a different one, and that constant stays its block's own: every reader in the
    /// block has it, and a function, which may outlive the block, does not.
    /// </remarks>
    private ConstantPlace? PlaceOfConstant(DefineStatement define, CufetType type, bool hoisted)
    {
        if (!_sharedDefines.Contains(define)) return null;
        // A constant that hides the program's own cannot take its place.
        if (define.Shadow) return ConstantPlace.OfItsBlock;
        if (_rabbitDepth == 0 || !HeldInRegion(type)) return null;

        var refs = new HashSet<string>(StringComparer.Ordinal);
        var defs = new HashSet<string>(StringComparer.Ordinal);
        TaskCaptures.CollectRefsDefs(define.Value, refs, defs);
        var held = new List<CufetType>();
        foreach (var name in refs)
            if (TryLookup(name, out var info) && info.RabbitDepth > 0 && !info.IsPulledModule
                && HeldInRegion(info.Type) && !IsProgramFunction(name, info))
                held.Add(info.Type);
        if (held.Count == 0) return ConstantPlace.Made;
        if (CopiesOut(type, []) && (IsContainerFree(type) || held.All(IsContainerFree))) return ConstantPlace.Copied;
        if (!hoisted) return ConstantPlace.OfItsBlock;
        // Registered for the whole program by a reading of its value that its own line does not bear
        // out: a name it uses is shadowed here.
        throw TypeError(
            "this value is gone at the 'Done.' of the 'Pull' it was made inside, and this would keep it somewhere that lasts longer",
            null, define.Line, define.Column,
            $"keep it in '{define.Name}', which lives as long as the program",
            "Make both inside that 'Pull', so they end together at its 'Done.', "
          + "or make this value before the 'Pull', so it lasts as long as what keeps it.");
    }

    /// <summary>A value of this type can hold something a region owns.</summary>
    private static bool HeldInRegion(CufetType? type) => type switch
    {
        NumberType or BitsType or FactType or VoidType or BookType => false,
        RecordType record     => record.PositionalTypes.Any(HeldInRegion) || record.NamedFields.Any(f => HeldInRegion(f.Type)),
        VoidableType voidable => HeldInRegion(voidable.Inner),
        UnionType { Cases: { } cases } => cases.Any(HeldInRegion),
        _ => true,
    };

    /// <summary>A value of this type holds nothing two names could share and one of them change.</summary>
    private bool IsContainerFree(CufetType type) =>
        !FieldHoldsContainer(type, new HashSet<string>(StringComparer.Ordinal));

    /// <summary>A value of this type can be copied whole into another region.</summary>
    private bool CopiesOut(CufetType? type, HashSet<string> seen) => type switch
    {
        NumberType or BitsType or FactType or VoidType or TextType or ChaseType or MatrixType or FailureMarkerType => true,
        SetType set           => CopiesOut(set.ElementType, seen),
        SeriesType series     => CopiesOut(series.ElementType, seen),
        MapType map           => CopiesOut(map.KeyType, seen) && CopiesOut(map.ValueType, seen),
        VoidableType voidable => CopiesOut(voidable.Inner, seen),
        RecordType record     => record.PositionalTypes.All(t => CopiesOut(t, seen))
                              && record.NamedFields.All(f => CopiesOut(f.Type, seen)),
        UnionType { Cases: { } cases } => cases.All(one => CopiesOut(one, seen)),
        ObjectType written    => !seen.Add(written.Name)
                              || _objectDefs.TryGetValue(written.Name, out var made)
                                 && made.PositionalTypes.All(t => CopiesOut(t, seen))
                                 && made.NamedFields.All(f => CopiesOut(f.FieldType, seen))
                                 && (made.EmbeddedTypeName is not { } embedded
                                     || _objectDefs.TryGetValue(embedded, out var inner) && CopiesOut(inner, seen)),
        _ => false,
    };

    // Core check: source depth > target depth means a shorter-lived value would be stored
    // in a longer-lived container — a future use-after-free in the native backend.
    // `action` fills the "you're trying to ..." slot in the error message.
    private void CheckRegionStore(IExpression valueExpr, CufetType? valueType, int targetDepth, int line, int col, string action)
    {
        var valueDepth = ValueDepthOf(valueExpr, valueType);
        if (valueDepth <= targetDepth) return;
        throw ShorterLived(line, col, action);
    }

    // ⚠ The advice names no RABBIT. It used to, from before `with region` let anyone write a
    // region, and a program whose only region was one it declared was told about a rabbit it
    // had never pulled. Both fixes are measured to work.
    private static TypeException ShorterLived(int line, int col, string action) =>
        TypeError(
            "this value is gone at the 'Done.' of the 'Pull' it was made inside, and this would keep it somewhere that lasts longer",
            null, line, col,
            action,
            "Make both inside that 'Pull', so they end together at its 'Done.', "
          + "or make this value before the 'Pull', so it lasts as long as what keeps it.");
}
