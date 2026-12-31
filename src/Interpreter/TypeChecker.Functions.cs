namespace Cufet.Interpreter;

public sealed partial class TypeChecker
{
    // ── Return-depth signature inference ─────────────────────────────────────────
    // Says where what a function returns can LIVE, in terms a call site can evaluate:
    //   a parameter index   — it may be that argument, or something reached through it;
    //   ReceiverDepthIndex  — the same for the receiver of a method or getter;
    //   FreshDepthIndex     — it may be something the function MADE, or anything this walk cannot
    //                         trace to a parameter.
    //
    // ★ FreshDepthIndex is the half that was missing (docs/SOUNDNESS.md, obligation O1). A call
    // pushes no arena, so what a function makes lands in whatever region its CALLER has open —
    // inside a rabbit, that rabbit. "No parameter flows to the return" used to be read as depth 0,
    // which let `outer becomes cast make-it on ()` keep a rabbit's series after its `Done.`.
    //
    // ⚠ The walk reaches every `Return`, `Define` and `becomes` in the body WHATEVER holds them. It
    // used to name the statements it entered — `If`, the loops, `Try`, a rabbit — and a `Return`
    // inside anything else (a `Judge` arm was the measured one) contributed nothing. Enumerating
    // the containers is the thing that goes stale, so this asks the tree instead and stops only at
    // a body that returns for ITSELF. It is not flow-sensitive: a name carries everything it was
    // ever given, which can only over-state.
    private IReadOnlyList<int> ComputeReturnDepthSignature(BindStatement bind, bool includeReceiver = false)
    {
        var paramIdx     = new Dictionary<string, int>(StringComparer.Ordinal);
        var refParamIdxs = new HashSet<int>();
        for (int i = 0; i < bind.Parameters.Count; i++)
        {
            paramIdx[bind.Parameters[i].Name] = i;
            if (TracksDepth(ResolveParamType(bind.Parameters[i].Type)))
                refParamIdxs.Add(i);
        }
        if (includeReceiver)
        {
            // 'one' is the receiver — always a reference type (ObjectType).
            paramIdx["one"] = ReceiverDepthIndex;
            refParamIdxs.Add(ReceiverDepthIndex);
        }
        return ReturnDepthsOf(bind.Body, paramIdx, refParamIdxs);
    }

    // Getter variant: no explicit params, only the receiver ('one') as a depth source.
    private IReadOnlyList<int> ComputeGetterReturnDepthSignature(GetterDeclaration getter)
    {
        var paramIdx     = new Dictionary<string, int>(StringComparer.Ordinal) { ["one"] = ReceiverDepthIndex };
        var refParamIdxs = new HashSet<int> { ReceiverDepthIndex };
        return ReturnDepthsOf(getter.Body, paramIdx, refParamIdxs);
    }

    private IReadOnlyList<int> ReturnDepthsOf(
        IReadOnlyList<IStatement> body, Dictionary<string, int> paramIdx, HashSet<int> refParamIdxs)
    {
        var localDepths = LocalDepthsOf(body, paramIdx, refParamIdxs, null, out var nodes);
        var result = new HashSet<int>();
        foreach (var node in nodes)
            if (node is ReturnStatement { Value: { } returned })
                result.UnionWith(SymbolicExprDepth(returned, paramIdx, refParamIdxs, localDepths));
        return result.OrderBy(x => x).ToList();
    }

    /// <summary>Where each name a body gives a value to can come from.</summary>
    /// <remarks><paramref name="captured"/> is null for the return signature and the body's captured
    /// names for the store rule; see SymbolicExprDepth.</remarks>
    private Dictionary<string, HashSet<int>> LocalDepthsOf(
        IReadOnlyList<IStatement> body, Dictionary<string, int> paramIdx, HashSet<int> refParamIdxs,
        Dictionary<string, int>? captured, out List<object> nodes)
        => LocalDepthsOf(body, paramIdx, refParamIdxs, captured, out nodes, null, out _);

    /// <summary>The same, and for the store rule (<paramref name="storing"/> given) what each name
    /// holds as well: see GrowHolds. The two are worked out together, to one fixed point, since
    /// an element of a name comes from whatever that name holds.</summary>
    private Dictionary<string, HashSet<int>> LocalDepthsOf(
        IReadOnlyList<IStatement> body, Dictionary<string, int> paramIdx, HashSet<int> refParamIdxs,
        Dictionary<string, int>? captured, out List<object> nodes,
        StoreFrame? storing, out Dictionary<string, HashSet<int>> holds)
    {
        holds = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
        nodes = new List<object>();
        CollectDepthNodes(body, nodes);

        if (storing != null) storing.Holds = holds;
        // Every name the body gives a value to starts EMPTY, so that a name read before the walk
        // has reached its `Define` is not mistaken for one the walk knows nothing about.
        var localDepths = new Dictionary<string, HashSet<int>>(StringComparer.Ordinal);
        foreach (var node in nodes)
            if (DepthTargetOf(node) is { } target) localDepths.TryAdd(target.Name, []);
        if (storing != null) storing.Locals = localDepths;

        // The store rule's: a field of an object the body writes out is a name of its own, `L.f`.
        var split = storing == null ? null : WrittenObjects(nodes);
        if (split != null)
            foreach (var (name, fields) in split)
                foreach (var (field, _) in fields) localDepths.TryAdd($"{name}.{field}", []);

        // To a fixed point: a loop can carry a value from its end back to its start, and the
        // sets only ever grow, so this ends.
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (var node in nodes)
            {
                if (DepthTargetOf(node) is not { } target) continue;
                var into = localDepths[target.Name];
                foreach (var i in SymbolicExprDepth(target.Value, paramIdx, refParamIdxs, localDepths, captured))
                    changed |= into.Add(i);
            }
            if (storing != null)
                changed |= GrowHolds(storing, nodes, localDepths, holds, paramIdx, refParamIdxs, captured!, split!);
        }
        return localDepths;
    }

    /// <summary>Each name a body gives only objects written out, with the values each named field
    /// that can hold a container was written with: the store rule treats each such field as a name of its own.</summary>
    /// <remarks>An object is a struct held by value, so `copy's children` IS the series written into
    /// that field, not something the object might hold. A name given anything else by a `Define`, a
    /// `For each` or a `Judge` is not split; a later `becomes` is followed by the walk itself.</remarks>
    private Dictionary<string, List<(string Field, List<IExpression> Values)>> WrittenObjects(List<object> nodes)
    {
        var split = new Dictionary<string, List<(string Field, List<IExpression> Values)>>(StringComparer.Ordinal);
        var otherwise = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            if (node is BecomesStatement || DepthTargetOf(node) is not { } given) continue;
            if (node is not DefineStatement { Value: ObjectLiteral literal })
            {
                otherwise.Add(given.Name);
                continue;
            }
            if (!split.TryGetValue(given.Name, out var fields)) split[given.Name] = fields = [];
            _objectDefs.TryGetValue(literal.TypeName, out var literalType);
            foreach (var (field, value) in literal.NamedValues)
            {
                if (!CarriedField(literalType, field).Carries) continue;
                int at = fields.FindIndex(known => known.Field == field);
                if (at < 0) fields.Add((field, [value]));
                else fields[at].Values.Add(value);
            }
        }
        foreach (var name in otherwise) split.Remove(name);
        return split;
    }

    /// <summary>The name a statement gives a value to, and the value — or null when it gives none.</summary>
    private static (string Name, IExpression Value)? DepthTargetOf(object node) => node switch
    {
        DefineStatement define   => (define.Name, define.Value),
        BecomesStatement becomes => (becomes.Name, becomes.Value),
        // An iterator is an ELEMENT of what it walks, and `it` in a `Judge` IS the subject: both
        // live no deeper than the thing they came from.
        ForEachStatement forEach => (forEach.IteratorName ?? "it", forEach.Series),
        JudgeStatement judge     => ("it", judge.Subject),
        _ => null,
    };

    /// <summary>Every statement of a body that gives a name a value or returns one, however deep.</summary>
    /// <remarks>A function, a lambda, a task and an object are not entered: what they return is
    /// theirs, and so are the names they define.</remarks>
    private static void CollectDepthNodes(object? node, List<object> found)
    {
        switch (node)
        {
            case null or string:
                return;
            case BindStatement or LambdaLiteral or LaunchTaskStatement or ObjectDefinition
                or GetterDeclaration or SetterDeclaration or UnmakerDeclaration or OperatorOverloadDeclaration:
                return;
            case System.Collections.IEnumerable items:
                foreach (var item in items) CollectDepthNodes(item, found);
                return;
        }
        if (node.GetType().Namespace != typeof(Program).Namespace || node is CufetType) return;
        if (node is ReturnStatement || DepthTargetOf(node) != null) found.Add(node);
        foreach (var property in AstShape.PartsOf(node))
            if (property.GetIndexParameters().Length == 0)
                CollectDepthNodes(property.GetValue(node), found);
    }

    // Everything this walk cannot trace: it may be any reference-typed parameter, or fresh.
    private HashSet<int> UntracedDepth(HashSet<int> refParamIdxs, Dictionary<string, int>? captured = null)
    {
        var all = new HashSet<int>(refParamIdxs) { FreshDepthIndex };
        if (captured != null) all.UnionWith(captured.Values);
        if (captured != null && _looseConstants) all.Add(ConstantIndex);
        return all;
    }

    // The set of depth sources an expression's value may come from. Empty = it lives outside every
    // region there is (a top-level constant, or no reference at all).
    private HashSet<int> SymbolicExprDepth(
        IExpression                      expr,
        Dictionary<string, int>          paramIdx,
        HashSet<int>                     refParamIdxs,
        Dictionary<string, HashSet<int>> localDepths,
        // The store rule's addition. A captured name is OuterDepthIndex, and stays that even where
        // the body gives it a new value. The return signature passes null and is as it was: there a
        // captured name is untraced, which a call site reads as "as deep as the call".
        Dictionary<string, int>?         captured = null)
    {
        switch (expr)
        {
            case VariableReference vr:
                if (paramIdx.TryGetValue(vr.Name, out var pi))
                {
                    // A parameter is the argument only until the body gives its name a new value:
                    // `p becomes a series of number` then `Return p` returns something made HERE
                    // (`result-5`, found by docs/soundness/model/against_cufet.py).
                    var argument = refParamIdxs.Contains(pi) ? new HashSet<int> { pi } : [];
                    if (localDepths.TryGetValue(vr.Name, out var reassigned)) argument.UnionWith(reassigned);
                    return argument;
                }
                if (captured != null && captured.TryGetValue(vr.Name, out var capturedAs))
                {
                    var outer = new HashSet<int> { capturedAs };
                    if (localDepths.TryGetValue(vr.Name, out var given)) outer.UnionWith(given);
                    return outer;
                }
                if (localDepths.TryGetValue(vr.Name, out var ld))
                    return new HashSet<int>(ld);   // copy to avoid aliasing
                // A top-level constant is made before any region opens, and it is all a function's
                // body can see of the top level. Any other name — one captured from an enclosing
                // function, or bound by a statement this walk does not model — is not traced.
                if (TraceLookup(vr.Name, out var seen) && seen!.Shared && !seen.IsParameter)
                    return captured != null && HoldsConstant(seen) ? [ConstantIndex] : [];
                // A function with a name is no block's, but for one bound in a body: made here.
                if (captured != null && seen is { Type: FunctionType })
                    return IsFreeFunction(vr.Name, seen) ? [] : [FreshDepthIndex];
                return UntracedDepth(refParamIdxs, captured);

            // Made here, with what it captured; one that captured nothing is in no region at all.
            case LambdaLiteral written when captured != null:
                return _capturing.Contains(written) ? [FreshDepthIndex] : [];

            case CastExpression cast:
                if (cast.Function is VariableReference funcVr
                    && TraceLookup(funcVr.Name, out var callTi)
                    && callTi!.Type is FunctionType callFt
                    && callFt.ReturnDepthSignature is { } calleeSig)
                {
                    var r = new HashSet<int>();
                    foreach (var cpIdx in calleeSig)
                    {
                        if (cpIdx == FreshDepthIndex)
                            r.Add(FreshDepthIndex);
                        else if (cpIdx == ReceiverDepthIndex)
                            // Which argument was the receiver is settled by dispatch, not here.
                            foreach (var arg in cast.Args)
                                r.UnionWith(SymbolicExprDepth(arg, paramIdx, refParamIdxs, localDepths, captured));
                        else if (cpIdx < cast.Args.Count)
                            r.UnionWith(SymbolicExprDepth(cast.Args[cpIdx], paramIdx, refParamIdxs, localDepths, captured));
                    }
                    return r;
                }
                // No signature: a recursive call before its own is known, a method reached some
                // other way, a function VALUE. Not traced.
                return UntracedDepth(refParamIdxs, captured);

            case SeriesAccess sa:
                // Element depth = series depth (elements are references inside the series).
                return SymbolicExprDepth(sa.Target, paramIdx, refParamIdxs, localDepths, captured);

            case MapLookup ml:
                // Value depth = map depth.
                return SymbolicExprDepth(ml.Map, paramIdx, refParamIdxs, localDepths, captured);

            // A field of an object the body writes out, for the store rule: a name of its own (O2).
            case PossessiveAccess { Target: VariableReference owner } own
                when captured != null && localDepths.TryGetValue($"{owner.Name}.{own.Member}", out var fieldIs):
                return new HashSet<int>(fieldIs);
            case RecordNamedAccess { Record: VariableReference holder } named
                when captured != null && localDepths.TryGetValue($"{holder.Name}.{named.FieldName}", out var namedIs):
                return new HashSet<int>(namedIs);

            case PossessiveAccess pa:
                // Field depth = object depth (conservative — the field might be value-typed,
                // but we can't check that here without full type resolution).
                return SymbolicExprDepth(pa.Target, paramIdx, refParamIdxs, localDepths, captured);

            case ObjectLiteral made when captured != null:
            {
                // For the store rule only. An object written out is MADE here, and holds exactly
                // what its fields were given: a field that can hold no series (a number, a text)
                // carries nothing with it. The return signature leaves a literal untraced, which
                // says it may be any parameter at all, and here that would make a function that
                // builds an object and fills it look as though it stored into its arguments.
                var holds = new HashSet<int> { FreshDepthIndex };
                foreach (var value in made.PositionalValues)
                    holds.UnionWith(SymbolicExprDepth(value, paramIdx, refParamIdxs, localDepths, captured));
                _objectDefs.TryGetValue(made.TypeName, out var madeType);
                foreach (var (name, value) in made.NamedValues)
                    if (madeType == null || FindFieldInOtOrPromoted(madeType, name) is not { } fieldType
                        || FieldHoldsContainer(fieldType, new HashSet<string>(StringComparer.Ordinal)))
                        holds.UnionWith(SymbolicExprDepth(value, paramIdx, refParamIdxs, localDepths, captured));
                return holds;
            }

            case RecordNamedAccess rna when captured != null:
                // `the items of bag`, the other spelling of the access above. For the store rule
                // only: the return signature leaves it untraced, as it always has.
                return SymbolicExprDepth(rna.Record, paramIdx, refParamIdxs, localDepths, captured);

            case ButVoidDefault either:
                return [.. SymbolicExprDepth(either.Voidable, paramIdx, refParamIdxs, localDepths, captured),
                        .. SymbolicExprDepth(either.Default, paramIdx, refParamIdxs, localDepths, captured)];
            case FailureFallback either:
                return [.. SymbolicExprDepth(either.Fallible, paramIdx, refParamIdxs, localDepths, captured),
                        .. SymbolicExprDepth(either.Default, paramIdx, refParamIdxs, localDepths, captured)];
            case ConditionalExpression either:
                return [.. SymbolicExprDepth(either.Value, paramIdx, refParamIdxs, localDepths, captured),
                        .. SymbolicExprDepth(either.Alternative, paramIdx, refParamIdxs, localDepths, captured)];
            case FailurePropagate passed:
                return SymbolicExprDepth(passed.Fallible, paramIdx, refParamIdxs, localDepths, captured);

            // `Return a failure "…"` gives the caller no value to keep: a Try, `but on failure` or
            // passing it off is what receives it, and the compiler copies its message out. Untraced,
            // it made every function that may fail look as though it returned something made here.
            case FailureLiteral:
                return [];

            case SeriesLiteral or MapLiteral or SetLiteral or ChaseLiteral or MatrixLiteral or MatrixSized or RangeExpression or ChannelCreation
                or SortExpression or SeriesReverse or TextSplit or AwaitedResultExpression or DeliveryExpression:
                // Made here, which is wherever the caller is. Whatever was put IN it is no deeper.
                return [FreshDepthIndex];

            default:
                // ⚠ This used to answer "nothing", on the reasoning that a missed flow only meant a
                // depth-0 return. A depth-0 return is the unsound answer, so a missed flow has to
                // cost a refusal instead. An object literal lands here deliberately: it is a value
                // that holds whatever its fields were given.
                return UntracedDepth(refParamIdxs, captured);
        }
    }

    // Validates a named constructor ('Bind making a <type> to <name>, given (...): ...').
    // Resolves the return type to the canonical ObjectType instance, then delegates to CheckBind.
    // A maker written `unto` a type never reaches here — it is refused where makers are hoisted.
    private void CheckConstructor(BindStatement ctor)
    {
        if (!_objectDefs.TryGetValue(ctor.ConstructsTypeName!, out var objType))
            throw TypeError(
                $"'{ctor.ConstructsTypeName}' is not a defined object type",
                null, ctor.Line, ctor.Column,
                $"declare a maker for '{ctor.ConstructsTypeName}'",
                $"Define 'object {ctor.ConstructsTypeName}' before declaring makers for it.");

        // Resolve the shell ObjectType in the return type to the canonical instance before
        // type-checking the body — otherwise IsAssignable against returned object literals fails.
        var resolvedReturn = ctor.ReturnType is FailureType
            ? (CufetType)new FailureType(objType)
            : objType;
        CheckBind(ctor with { ReturnType = resolvedReturn });
    }

    private void CheckBind(BindStatement bind)
    {
        // ⚠ A function lowered from an axiom — a runnable `cufet` block, or a `regex` pattern —
        // still owes the pull its language wants around it. The literal that would normally carry
        // that requirement is gone by now, so the flag carries it instead, and this is the same
        // check every other axiom gets.
        if (bind.FromAxiomLanguage is { } axiomLanguage)
            RequireLanguagePulled(axiomLanguage, bind.Line, bind.Column);

        // ★ A FILLED generic body: anything it refuses is refused because of the call that filled
        // it, so the error is re-anchored there. The body's own explanation is kept verbatim — it
        // is the reason, and dropping it would leave "this doesn't work" with no account of why.
        // A function is no method: nothing in it is noted as changing `one`.
        var outerChanging = _changingKey;
        _changingKey = null;
        try
        {
            if (_instantiationOrigin.TryGetValue(bind.Name, out var origin))
            {
                try { CheckBindBody(bind); }
                catch (TypeException inner) { throw FilledBodyRefused(origin, inner); }
                return;
            }
            CheckBindBody(bind);
        }
        finally { _changingKey = outerChanging; }
    }

    /// <summary>The error a call gets when the body it filled will not check.</summary>
    /// <remarks>
    /// ⚠ The POSITION becomes the call site, because that is where the fix goes — the same rule
    /// the module-needs check states for itself: "reported at the pull rather than at the call: the
    /// caller wrote this line, and the missing name belongs in it." A generic's body is written once
    /// and is right for every filling but this one.
    /// </remarks>
    private static TypeException FilledBodyRefused(
        (int Line, int Column, string Name, string Filling, string Verb) origin, TypeException inner)
    {
        var indented = string.Join("\n",
            inner.Message.Split('\n').Select(l => l.Length == 0 ? l : "  " + l));
        return new TypeException(
            $"That doesn't work: '{origin.Name}' does not work when it fills {origin.Filling}.\n"
          + $"Here on line {origin.Line}, you're trying to {origin.Verb} '{origin.Name}' with those types.\n\n"
          + $"Its body is what refuses them:\n\n{indented}",
            origin.Line, origin.Column);
    }

    private void CheckBindBody(BindStatement bind)
    {
        var saved     = SaveScopes();
        bool isNested = _inFunction; // true when we're already inside a function (closure case)
        if (isNested)
        {
            // Nested function body sees the full enclosing scope so captured variables type-check.
            // Reference-type parameters from outer scopes are upgraded to CapturedParameterDepth:
            // they were registered at RabbitDepth=0 (the outer function's perspective), but callers
            // may pass rabbit-allocated values (depth N > 0). Treating them as maximally deep causes
            // CheckRegionStore to reject any outward store — the capture-store soundness hole.
            foreach (var scope in saved.V)
                foreach (var (k, v) in scope)
                    Scope[k] = v.IsParameter && TracksDepth(v.Type)
                        ? v with { RabbitDepth = CapturedParameterDepth }
                        : v;
        }
        else
        {
            // Top-level function body: function signatures, plus top-level CONSTANTS. See
            // ImportTopLevelVisible — the rule and the reason for it live there, once.
            ImportTopLevelVisible(saved);
        }
        // ⚠⚠ The imports above land in the scope this body was given; the PARAMETERS AND LOCALS
        // go in a child of it. Without this step they all shared one dictionary, and a body that
        // declared a local named like a top-level constant was refused as a SAME-BLOCK
        // redeclaration — "already defined in this scope", pointing at the local. It is not the
        // same block, and `Define a shadow x` could not rescue it either, because shadowing
        // answers an ENCLOSING name and there was no enclosing scope to shadow.
        //
        // ★ MEASURED: `Define total as 42 permanently.` plus any function declaring a local
        // `total` was refused, in either order. The same names inside an `If` block always worked,
        // which is what located it — blocks enter a scope and function bodies did not.
        //
        // ⚠ Parameters stay WITH the locals, deliberately. Moving them out too would make
        // `Define a shadow` able to hide a parameter, which is a separate question nobody has
        // asked; this keeps that relationship exactly as it was.
        EnterScope();

        foreach (var (type, name) in bind.Parameters)
            Scope[name] = new TypeInfo(ResolveParamType(type), new VariableReference(name, 0, 0), bind.Line, IsParameter: true);

        var prevInFunction        = _inFunction;
        var prevReturnType        = _expectedReturnType;
        var prevFunctionLine      = _functionDeclarationLine;
        var prevRabbitDepth       = _rabbitDepth;
        var prevHidden            = _hiddenTopLevelData;
        // ⚠ A body of its own, so its returns are measured against its own type and are not the
        // first return of a lambda or a task it is written in.
        var prevInferring = _inferringLambdaReturn;
        _inferringLambdaReturn = false;
        var prevSaysItFails = _returnsSayItFails;
        _returnsSayItFails = false;
        var prevRecordingStash    = _recordingStashFn;
        // Only this body's own locals belong to this body's state machine. A nested Bind sets its
        // own name here (or clears it), so its locals never leak into the enclosing slot table.
        _recordingStashFn         = bind.UntoType == null && _buryingFunctions.Contains(bind.Name)
                                        ? bind.Name : null;
        _inFunction               = true;
        // Resolved for the same reason the parameters above are (and the hoisted signature in
        // Pass1Hoist): a written `stack of number` is the parser's shell until it is, and every
        // `Return` in the body would be measured against something no value can be.
        _expectedReturnType       = ResolvedDeclaredType(bind.ReturnType);
        _functionDeclarationLine  = bind.Line;
        _rabbitDepth              = 0; // function bodies start outside any rabbit region
        var storeFrame = OpenStoreFrame(
            TryLookup(bind.Name, out var ownInfo) && ownInfo!.Type is FunctionType ownType ? ownType.Stores : null,
            bind.Body, bind.Parameters.Select(p => (p.Name, (CufetType?)ResolveParamType(p.Type))), false,
            isNested ? CapturedNames(saved.V) : null);

        try
        {
            CheckBlock(bind.Body);
            // One written inside another shares what it captured just as a function with no name does.
            // Once the body is checked, when what it hands to other functions is known.
            if (storeFrame.Summary is { } ownStores && storeFrame.Captured.Count > 0)
                ownStores.Changed.UnionWith(ChangedThrough(bind.Body, bind.Parameters.Select(p => p.Name))
                                            .Where(storeFrame.Captured.ContainsKey));
            CloseStoreFrame(storeFrame);

            // Compute return-depth signature so call sites can propagate rabbit depth through
            // function calls instead of treating every return as depth-0.
            // The FunctionType for this binding is in the current scope (it was imported from
            // the outer scope for top-level functions, or registered just before CheckBind for
            // nested functions).  Mutating it here propagates to the saved outer scope because
            // FunctionType is a reference type — after RestoreScopes the caller sees the update.
            var effectiveRetType = bind.ReturnType is FailureType frt0 ? frt0.Inner : bind.ReturnType;
            if (TracksDepth(effectiveRetType)
                && TryLookup(bind.Name, out var selfTi)
                && selfTi!.Type is FunctionType selfFt)
            {
                selfFt.ReturnDepthSignature = ComputeReturnDepthSignature(bind);
                // ⚠ A function written inside a pull's block has a second type, hoisted for the
                // whole program (see RegisterNestedFunction), and a cast from another block or file
                // reaches that one. Without the signature there, what such a cast hands back looked
                // as though it might be any argument at all. MEASURED: `listed` in the checker
                // written in Cufet, cast from `stripped` in another file, made `stripped` appear to
                // store its arguments into each other; the checker written in Cufet, which keys a
                // signature by name and line, never saw it.
                foreach (var scope in saved.V)
                    if (scope.TryGetValue(bind.Name, out var same) && same.Type is FunctionType sameFt
                        && same.EstablishingLine == bind.Line && !ReferenceEquals(sameFt, selfFt))
                        sameFt.ReturnDepthSignature = selfFt.ReturnDepthSignature;
            }
        }
        finally
        {
            _inFunction               = prevInFunction;
            _expectedReturnType       = prevReturnType;
            _functionDeclarationLine  = prevFunctionLine;
            _rabbitDepth              = prevRabbitDepth;
            _hiddenTopLevelData       = prevHidden;
            _inferringLambdaReturn = prevInferring;
            _returnsSayItFails = prevSaysItFails;
            _recordingStashFn         = prevRecordingStash;
            _storeFrame               = storeFrame.Parent;
            RestoreScopes(saved);
        }

        // ★ A burying function is exempt, because reaching its end is exactly how it finishes. Its
        // declared type is what it BURIES, not what it returns — the caller gets a stash, and the
        // stash reports "spent" by handing back void. Requiring a terminal `Return` here would be
        // demanding an answer to a question the form does not ask.
        if (bind.ReturnType != null && !FailureType.IsVoidOrFailure(bind.ReturnType)
            && !_buryingFunctions.Contains(bind.Name) && !DefinitelyReturns(bind.Body))
            throw TypeError(
                $"'{bind.Name}' is declared to give back a {FormatType(bind.ReturnType)}, but it can reach its end without returning one",
                null,
                bind.Line, bind.Column,
                "define a function that might not return a value",
                "Make sure every path through the function ends with a return statement.");
    }

    // Infers and type-checks a lambda literal in one pass.
    // _inferringLambdaReturn = true causes CheckReturn to set _expectedReturnType on the
    // first return encountered (rather than validating), so locals defined before the
    // first return are already in _env when the type is determined.
    // Subsequent returns validate against the inferred type normally.
    private FunctionType InferLambdaLiteral(LambdaLiteral lambda)
    {
        // ★★ A lambda that suspends is REFUSED, and before this it was a live divergence rather
        // than a decision. `ContainsBury` treats a LambdaLiteral as opaque (see Nested), which is
        // right — a nested function's statements belong to IT — but nothing then asked the lambda
        // itself, so it fell through every net: `check` said clean, the interpreter ran the program
        // with the suspension silently inert, and the compiler died on its own safety valve with
        // "reached the code generator untransformed". MEASURED on both backends, in BOTH
        // spellings — bare `Bury x.` and `Have <rabbit> bury <x>.` behave identically.
        //
        // ★ Refused rather than built. A named body becomes a factory returning a closure; a lambda
        // IS already a closure expression, so making one stash-producing is a different lowering,
        // not a wider walk. Saying so is a slice; pretending it works was the bug.
        // ⚠ Points at the SUSPENSION, not at the lambda — that is the line a reader goes and
        // changes. One word covers both spellings, so the message needs no branch on which was
        // written.
        if (StashTransform.FindBury(lambda.Body) is { } suspension)
            throw new StashUnsupportedException(
                "a function with no name cannot hand a value out and pause",
                "use 'bury' inside a lambda",
                "Give the body a name. A 'Bind' whose body contains a 'bury' hands back a stash, "
              + "and a stash is an ordinary value — pass it wherever the lambda was going.",
                suspension.Line, suspension.Column);

        // A function with no name is only ever a value — see InterfaceTaken.
        if (InterfaceTaken(lambda.Parameters.Select(p => ResolveParamType(p.Type))) is { } iface)
            throw InterfaceFunctionValue($"a function with no name takes a {iface}",
                "write a function with no name that takes one",
                "Write it with 'Bind' and call it by its name", iface, lambda.Line, lambda.Column);

        var saved = SaveScopes();

        // ⚠ Deliberately NOT ImportTopLevelVisible: a lambda literal is not a detached body. It
        // CAPTURES its enclosing scope, so nothing is hidden from it — recording hidden names here
        // rejected `Define f as a function: Return the number of nums. Done.` sitting right beside
        // the `nums` it closes over.
        //
        // ⚠⚠ The WHOLE enclosing scope, at every nesting level. A lambda inside a function already
        // took it; a lambda at the top level took only functions and constants and left ordinary
        // locals "to the capture machinery" — which meant to the DEFERRAL, back when an unresolved
        // name in a body was allowed to be found at run time. It no longer is, so the same lambda
        // beside the same `nums` has to see it here. Capturing a name the checker cannot see was
        // always the odd half of this: what a closure captures is exactly what is lexically in
        // scope, which is what makes it a closure rather than a lookup.
        //
        // ★ A reference-typed PARAMETER is re-depthed on the way in: a captured parameter is not
        // owned by this frame's rabbit, so it is marked as coming from outside it (ESC.4).
        foreach (var scope in saved.V)
            foreach (var (k, v) in scope)
                Scope[k] = v.IsParameter && TracksDepth(v.Type)
                    ? v with { RabbitDepth = CapturedParameterDepth }
                    : v;
        foreach (var (type, name) in lambda.Parameters)
            Scope[name] = new TypeInfo(ResolveParamType(type), new VariableReference(name, 0, 0), lambda.Line, IsParameter: true);

        NoteCapturing(lambda);

        var prevInFunction        = _inFunction;
        var prevReturnType        = _expectedReturnType;
        var prevFunctionLine      = _functionDeclarationLine;
        var prevInferring         = _inferringLambdaReturn;
        var prevRabbitDepth       = _rabbitDepth;
        var prevOverloadFallible  = _overloadBodyIsFallible;
        var prevSaysItFails       = _returnsSayItFails;
        var prevHidden            = _hiddenTopLevelData;
        var prevRecordingStash    = _recordingStashFn;
        var prevInTry             = _inTryBlock;
        var prevFailureHandled    = _inFailureHandledContext;
        var prevExceptionHandler  = _inExceptionHandler;
        var prevHandlerAround     = _handlerAround;
        _recordingStashFn         = null; // a lambda's locals are its own, not the enclosing machine's
        // ★ Its body runs where it is CAST, not where it is written: a Try, a `but on failure` or an
        // exception handler around the writing is not around the running. Kept, a call that may fail
        // was let through bare and escaped unhandled, and the compiler jumped to a label in another
        // C function (2026-12-10, SOUNDNESS §7). The parser does the same for `Stop` and `Skip`.
        _inTryBlock               = false;
        _inFailureHandledContext  = false;
        _inExceptionHandler       = false;
        _handlerAround            = null;
        _inFunction               = true;
        _expectedReturnType       = null; // set by first Return via CheckReturn
        _functionDeclarationLine  = lambda.Line;
        _inferringLambdaReturn    = true;
        _rabbitDepth              = 0; // lambda bodies start outside any rabbit region
        _overloadBodyIsFallible   = false; // nested lambdas are standalone, not part of the overload
        _returnsSayItFails        = false;
        // Made before the body is checked, and given to the type afterwards: a function value
        // carries what it stores exactly as a named one does.
        var lambdaStores = new StoreSummary { IsValue = true };
        var storeFrame = OpenStoreFrame(
            lambdaStores, lambda.Body, lambda.Parameters.Select(p => (p.Name, (CufetType?)ResolveParamType(p.Type))), false,
            CapturedNames(saved.V));

        CufetType? inferredReturn = null;
        try
        {
            CheckBlock(lambda.Body);
            lambdaStores.Changed.UnionWith(ChangedThrough(lambda.Body, lambda.Parameters.Select(p => p.Name)));
            CloseStoreFrame(storeFrame);
        }
        finally
        {
            _storeFrame              = storeFrame.Parent;
            _inFunction              = prevInFunction;
            _functionDeclarationLine = prevFunctionLine;
            _inferringLambdaReturn   = prevInferring;
            inferredReturn           = _expectedReturnType; // capture before restoring
            _expectedReturnType      = prevReturnType;
            _rabbitDepth             = prevRabbitDepth;
            _overloadBodyIsFallible  = prevOverloadFallible;
            _returnsSayItFails       = prevSaysItFails;
            _hiddenTopLevelData      = prevHidden;
            _recordingStashFn        = prevRecordingStash;
            _inTryBlock              = prevInTry;
            _inFailureHandledContext = prevFailureHandled;
            _inExceptionHandler      = prevExceptionHandler;
            _handlerAround           = prevHandlerAround;
            RestoreScopes(saved);
        }

        if (inferredReturn != null && !DefinitelyReturns(lambda.Body))
            throw TypeError(
                $"this lambda is inferred to give back a {FormatType(inferredReturn)}, but it can reach its end without returning one",
                null,
                lambda.Line, lambda.Column,
                "write a lambda that might not return a value",
                "Make sure every path through the lambda ends with a return statement.");

        lambda.Gives = inferredReturn ?? CufetType.Void;
        var paramTypes = lambda.Parameters.Select(p => (CufetType)ResolveParamType(p.Type)).ToList();
        // A function that stores may be held in a name, or handed to another function, and each
        // of those takes this note back off. Anywhere else it is being kept where nothing follows
        // it, and CheckStoresAtCalls refuses it.
        _functionValues.Add((lambdaStores, "this function", lambda.Line, lambda.Column));
        return new FunctionType(paramTypes, inferredReturn)
               { ParameterNames = lambda.Parameters.Select(p => p.Name).ToList(), Stores = lambdaStores };
    }

    /// <summary>
    /// Puts a call written with named arguments into the order its callee declares.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★ Done once, in the front end, and the named list is emptied afterwards — so everything
    /// downstream, both backends included, meets an ordinary call in parameter order and never
    /// learns that named arguments exist. Emptying it is also what makes a second checking pass
    /// safe: filling a generic re-checks the same tree, and a call already in order is left alone.
    /// </para>
    /// <para>
    /// ⚠ Before the generic machinery in InferCastExpr, not after, because filling a blank reads
    /// the arguments BY POSITION to decide which body the call reaches. Out-of-order arguments
    /// would fill the blanks from the wrong values.
    /// </para>
    /// </remarks>
    private IReadOnlyList<IExpression> MergeNamedArgs(
        IExpression function, string? resolvedName,
        IReadOnlyList<IExpression> positional,
        IReadOnlyList<(string Name, IExpression Value)> named,
        int line, int col)
    {
        var display = function switch
        {
            VariableReference vr => $"'{vr.Name}'",
            PossessiveAccess pa  => $"'{pa.Member}'",
            _                    => "this function",
        };

        var (names, receiverArgs) = CalleeParameterNames(function, resolvedName, positional);
        if (names is null)
            throw TypeError(
                $"{display} can't be called with named arguments",
                "A name has to match a parameter the function DECLARES, and this call reaches its "
                + "function through a value — a parameter, a field, or another call's result — "
                + "which carries the parameter types but not what they are called",
                line, col,
                "name an argument here",
                "Pass the arguments in order instead.");

        // The receiver of a method called in the free form — `cast greet on (alice, "hi")` — is
        // argument one and is not a declared parameter, so it is carried through untouched and the
        // names are matched against what follows it.
        var slots  = new IExpression?[names.Count];
        var filled = new string?[names.Count];

        for (int i = receiverArgs; i < positional.Count; i++)
        {
            int slot = i - receiverArgs;
            if (slot >= slots.Length)
                throw TypeError(
                    $"{display} takes {Values(names.Count)}, but was given more",
                    null, line, col,
                    $"pass {Values(positional.Count - receiverArgs + named.Count)}",
                    "Remove the extra values.");
            slots[slot]  = positional[i];
            filled[slot] = "position";
        }

        foreach (var (name, value) in named)
        {
            int slot = IndexOfName(names, name);
            if (slot < 0)
                throw TypeError(
                    $"{display} has no parameter called '{name}'",
                    null, line, col,
                    $"pass a value for '{name}'",
                    names.Count > 0
                        ? $"Its parameters are {string.Join(", ", names.Select(n => $"'{n}'"))}."
                        : "It takes no parameters.");

            if (filled[slot] == "position")
                throw TypeError(
                    $"'{name}' was already given as argument {slot + receiverArgs + 1}",
                    null, line, col,
                    $"give '{name}' twice",
                    $"Remove either the positional argument or 'the {name}'.");
            if (filled[slot] == "name")
                throw TypeError(
                    $"'{name}' was given twice",
                    null, line, col,
                    $"give '{name}' twice",
                    $"Remove one of the two 'the {name}' arguments.");

            slots[slot]  = value;
            filled[slot] = "name";
        }

        for (int i = 0; i < slots.Length; i++)
            if (slots[i] is null)
                throw TypeError(
                    $"{display} has no value for '{names[i]}'",
                    null, line, col,
                    $"call {display} without a value for '{names[i]}'",
                    $"Add 'the {names[i]} <value>', or pass it in position {i + 1}.");

        var ordered = new List<IExpression>(positional.Take(receiverArgs));
        ordered.AddRange(slots!);
        return ordered;
    }

    private static int IndexOfName(IReadOnlyList<string> names, string name)
    {
        for (int i = 0; i < names.Count; i++)
            if (string.Equals(names[i], name, StringComparison.Ordinal)) return i;
        return -1;
    }

    /// <summary>
    /// What the callee calls its parameters, and how many leading arguments are its receiver.
    /// </summary>
    /// <remarks>
    /// Null names mean the call reaches a function type that was WRITTEN rather than declared, so
    /// there is nothing to match a name against. The order here mirrors ResolveForCast — method
    /// dispatch first, then an ordinary binding — so the two cannot disagree about which callee a
    /// name is being matched against.
    /// </remarks>
    private (IReadOnlyList<string>? Names, int ReceiverArgs) CalleeParameterNames(
        IExpression function, string? resolvedName, IReadOnlyList<IExpression> positional)
    {
        if (function is VariableReference vr)
        {
            string called = resolvedName ?? vr.Name;
            if (TryMethodDispatch(called, positional, 0, 0) is { } md)
                return (md.funcType.ParameterNames, 1);
            if (TryLookup(called, out var info) && info!.Type is FunctionType ft)
                return (ft.ParameterNames, 0);
            // ⚠ A TEMPLATE is reached before it is filled — the filling is read off these very
            // arguments, so it cannot exist yet. Its parameters are DECLARED, so their names are
            // known; without this a generic called with `the x 5` was told it was reached
            // "through a value". The free-cast spelling of a generic METHOD is the same case.
            if (resolvedName is null && _genericFunctions.TryGetValue(vr.Name, out var heldFunction))
                return (heldFunction.Bind.Parameters.Select(p => p.Name).ToList(), 0);
            if (resolvedName is null && positional.Count > 0
                && MemberOwnerType(InferType(positional[0])) is ObjectType freeOwner
                && _genericMethods.TryGetValue((freeOwner.Name, vr.Name), out var heldFree))
                return (heldFree.Bind.Parameters.Select(p => p.Name).ToList(), 1);
            return (null, 0);
        }

        if (function is PossessiveAccess pa && MemberOwnerType(InferType(pa.Target)) is ObjectType owner)
        {
            var member = resolvedName ?? pa.Member;
            foreach (var (methodName, signature) in owner.Methods)
                if (string.Equals(methodName, member, StringComparison.Ordinal))
                    return (signature.ParameterNames, 0);
            if (resolvedName is null && _genericMethods.TryGetValue((owner.Name, pa.Member), out var heldMethod))
                return (heldMethod.Bind.Parameters.Select(p => p.Name).ToList(), 0);
        }

        return (null, 0);
    }

    /// <summary>`1 value`, `3 values` — how many a call takes or was given, in a message.</summary>
    private static string Values(int count) => Counted(count, "value");

    /// <summary>`1 blank`, `2 blanks`.</summary>
    private static string Counted(int count, string what) => count == 1 ? $"1 {what}" : $"{count} {what}s";

    // Validates arg count and types against a resolved FunctionType.
    private void ValidateCastArgs(
        FunctionType funcType, string displayName, int declLine,
        IReadOnlyList<IExpression> args, int callLine, int callCol)
    {
        if (args.Count != funcType.ParameterTypes.Count)
            throw TypeError(
                $"{displayName} takes {Values(funcType.ParameterTypes.Count)}, but was given {args.Count}",
                $"You declared it on line {declLine} to take {Values(funcType.ParameterTypes.Count)}",
                callLine, callCol,
                $"call it with {Values(args.Count)}",
                args.Count < funcType.ParameterTypes.Count
                    ? "Add what is missing."
                    : "Remove the extra values.");

        for (int i = 0; i < args.Count; i++)
        {
            // A bare `[…]` takes its language from the code hole it fills — see TagBareAxiom.
            TagBareAxiom(args[i], ResolveParamType(funcType.ParameterTypes[i]));
            var argType  = InferType(args[i]);
            if (argType == null) continue;

            // Resolve shell ObjectType params to InterfaceType or full ObjectType as needed.
            var formalType = ResolveParamType(funcType.ParameterTypes[i]);

            if (formalType is InterfaceType ifaceT)
            {
                // Conformance check: argument must be an object type that conforms to the interface.
                //
                // ★★ `book` IS-A `module`, so a BOOK satisfies a `module` parameter — the one
                // interface relationship the language has, and it was not honored here. MEASURED
                // 2026-09-17: an object declaring `with book` was refused at a `module` parameter,
                // with a hint telling the author to "Add 'and module'" to something that already IS
                // one. ⚠ It stayed invisible because `pennies` was the only `with book` in the repo
                // and nothing passed it anywhere; making the bundled books declare `with book` is
                // what walked into it. Asked through `IsModuleConformer`, which owns that rule, so
                // the subtype is not restated here and cannot drift from the pull's own check.
                bool conforms =
                    argType is ObjectType actualOt
                 && _objectDefs.TryGetValue(actualOt.Name, out var actualObjDef)
                 && (actualObjDef.ConformedInterfaces.Contains(ifaceT.Name)
                  || (ifaceT.Name.Equals(ModuleInterface, StringComparison.OrdinalIgnoreCase)
                      && IsModuleConformer(actualObjDef.ConformedInterfaces)));

                // ★ An interface parameter passed on (GRAMMAR: refused). Said as a conformance
                // failure it read "must satisfy the 'greeter' interface, but you passed a greeter".
                if (!conforms && (argType is InterfaceType
                               || argType is ObjectType { PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0 } shell
                                  && _interfaceDefs.ContainsKey(shell.Name)))
                    throw TypeError(
                        $"argument {i + 1} of {displayName} takes a '{ifaceT.Name}', and an interface parameter cannot be passed on",
                        $"You declared {displayName} on line {declLine} with a '{ifaceT.Name}' parameter",
                        callLine, callCol,
                        $"pass on a {FormatType(argType)} parameter",
                        "An interface parameter stands for whichever object this call was given. It can be used here, "
                      + "but not passed on to another function taking an interface: pass the object itself, from where it is made.");

                if (!conforms)
                {
                    // `with` when it would be the first thing said, and `and` after anything else.
                    var hint = argType is ObjectType nonConforming
                        ? $"'{nonConforming.Name}' does not declare conformance to '{ifaceT.Name}'. "
                          + $"Add '{(SaysNothingYet(nonConforming) ? "with" : "and")} {ifaceT.Name}' to its definition."
                        : $"Only objects that conform to '{ifaceT.Name}' can be passed here.";
                    throw TypeError(
                        $"argument {i + 1} of {displayName} must satisfy the '{ifaceT.Name}' interface, but you passed a {FormatType(argType)}",
                        $"You declared {displayName} on line {declLine} with a '{ifaceT.Name}' parameter",
                        callLine, callCol,
                        $"pass a {FormatType(argType)} where a '{ifaceT.Name}' is required",
                        hint);
                }
                continue;
            }

            if (IsAssignable(formalType, argType)) continue;
            // A voidable where only a present value will do — the shared refusal, so this site says
            // "void" like the five others. "Change argument 2 to a number" was all it said, to
            // someone passing a number that might not be there. Found writing the lesson on books.
            if (argType is VoidableType { Inner: var present } && IsAssignable(formalType, present))
                throw VoidableMisuse(
                    args[i],
                    $"argument {i + 1} of {displayName} needs a {FormatType(formalType)} that is there",
                    $"pass a {FormatType(argType)} as argument {i + 1}",
                    $"'{Defaulted(args[i], present)}' in its place",
                    callLine, callCol);
            throw TypeError(
                $"argument {i + 1} of {displayName} must be a {FormatType(formalType)}, but you passed a {FormatType(argType)}",
                $"You declared {displayName} on line {declLine}, so argument {i + 1} must be a {FormatType(formalType)}",
                callLine, callCol,
                $"pass a {FormatType(argType)} as argument {i + 1}",
                $"Change argument {i + 1} to a {FormatType(formalType)}.");
        }
    }

    private CufetType? InferCastExpr(CastExpression cast)
    {
        // `eq-function on (…)` with no `cast` — fill the source and keep it.
        if (cast.Keeps) return FillSource(cast);

        // ★ An axiom call reached from anywhere that does NOT declare a type. The two places that
        // do — a `Define` with one written, and a `Return` in a typed function — intercept before
        // this and never arrive here. Everything else has nothing to decide the result from, so it
        // is refused rather than guessed: `State cast open-file on (p, f).` used to check clean and
        // then have no answer to give either backend.
        if (AxiomCalledBy(cast.Function) is { } axiom) return RunAxiomOnCast(cast, axiom);
        // ⚠ Typed as an axiom but its source is not reachable from here — a parameter, or a
        // function's result. Refused by name rather than falling through to "you can only cast
        // functions", which is not true of axioms and sent the reader looking for the wrong thing.
        //
        // ⚠⚠ TryLookup, never InferType. Inferring the function expression of EVERY cast is what
        // this looked like first, and it threw "'pick' isn't defined" across the generic-function
        // and stash suites: a template's name is not an ordinary binding, and the instantiation
        // below is what resolves it. Ask only the question that cannot fail.
        // ★ An axiom reached by name whose SOURCE is not reachable here — one that arrived through
        // a parameter, or came back from another call. That is no longer a refusal: the WRITTEN
        // type says what it takes and what it gives back, which is everything a call site needs to
        // be checked, and the value carries the rest.
        //
        // ⚠ An axiom that never declared a result is still unrunnable, and is refused BY NAME
        // rather than falling through to "you can only cast functions" — which is not true of
        // axioms, and sent the reader looking for the wrong thing.
        if (cast.Function is VariableReference axVr && TryLookup(axVr.Name, out var axInfo)
            && axInfo!.Type is AxiomType reached)
            return reached.ReturnType is null
                ? throw AxiomSourceNotReachable(reached, cast.Line, cast.Column)
                : RunAxiomValueOnCast(cast, reached);

        // ⚠ BEFORE the filling below, which reads the arguments by POSITION to decide which body
        // this call reaches. Named arguments arrive in whatever order they were written.
        if (cast.NamedArgs.Count > 0)
        {
            cast.Args = MergeNamedArgs(cast.Function, cast.ResolvedFunctionName,
                                       cast.Args, cast.NamedArgs, cast.Line, cast.Column);
            cast.NamedArgs = [];
        }

        // A function that left blanks is filled from THIS call's arguments before anything is
        // resolved — the filling is what decides which body the call reaches.
        if (cast.Function is VariableReference gvr && _genericFunctions.ContainsKey(gvr.Name))
            cast.ResolvedFunctionName = InstantiateFunction(gvr.Name, cast.Args, cast.Line, cast.Column);
        // ⚠ Never overwritten once set. Check re-enters itself on a spliced program where the
        // template is GONE and the fillings are ordinary methods, so this returns null there — and
        // assigning that would wipe the answer the first pass worked out. The side channel is the
        // only thing carrying `unique of number` across the two passes.
        else if (cast.ResolvedFunctionName is null
                 && cast.Function is PossessiveAccess gpa
                 && MemberOwnerType(InferType(gpa.Target)) is ObjectType gowner)
            cast.ResolvedFunctionName = InstantiateMethod(gowner, gpa.Member, cast.Args, cast.Line, cast.Column);

        // ★★ The same method reached by the FREE-CAST spelling — `cast twice-of on (the crate, 21)`,
        // where the receiver is the first argument. Only the possessive form filled a blank, so a
        // generic method called the way README teaches you to call a method found nothing at all
        // and failed with "'box' has no methods" — for a method the type plainly has.
        //
        // ⚠ InstantiateMethod answers null when the member left no blank, so an ordinary method
        // falls straight through to normal dispatch. Nothing here changes what a non-generic call
        // does.
        else if (cast.ResolvedFunctionName is null
                 && cast.Function is VariableReference freeVr && cast.Args.Count > 0
                 && !IsBareAxiom(cast.Args[0])
                 && MemberOwnerType(InferType(cast.Args[0])) is ObjectType freeOwner)
            cast.ResolvedFunctionName = InstantiateMethod(
                freeOwner, freeVr.Name, [.. cast.Args.Skip(1)], cast.Line, cast.Column);

        var (funcType, displayName, declLine, argsToValidate) =
            ResolveForCast(cast.Function, cast.Args, cast.Line, cast.Column,
                           out var castAxiomCallee, cast.ResolvedFunctionName);
        if (castAxiomCallee is { } castHeldAxiom)
            return castHeldAxiom.ReturnType is null
                ? throw AxiomSourceNotReachable(castHeldAxiom, cast.Line, cast.Column)
                : RunAxiomValueOnCast(cast, castHeldAxiom);
        if (funcType == null) return null;

        ValidateCastArgs(funcType, displayName, declLine, argsToValidate, cast.Line, cast.Column);
        NoteCastTerm(cast, NoteCall(funcType, displayName, argsToValidate,
                 argsToValidate.Count < cast.Args.Count ? cast.Args[0]
                 : cast.Function is PossessiveAccess calledOn ? calledOn.Target : null,
                 cast.Line, cast.Column, cast.Function, cast));

        if (funcType.ReturnType == null)
            throw TypeError(
                $"{displayName} gives nothing back — it can't be used as a value",
                $"You declared it as void on line {declLine}",
                cast.Line, cast.Column,
                "use its result as a value",
                "Cast it as a statement instead, or change its return type if you need a result.");

        // `void or failure` has no value on EITHER path, so the same holds — and it has to be said
        // here: inside a Try the unwrapped type is void, which nothing else refuses, and the line
        // only failed when it ran.
        if (FailureType.IsVoidOrFailure(funcType.ReturnType))
            throw TypeError(
                $"{displayName} gives nothing back — it can't be used as a value",
                $"You declared it as 'void or failure' on line {declLine}: it can fail, but when it works there is no result",
                cast.Line, cast.Column,
                "use its result as a value",
                "Cast it as a statement — inside 'Try to:', or ending '… or pass the failure off.' in a function that can fail.");

        // Determine the receiver for depth tracking:
        //   TryMethodDispatch consumed the receiver from args → receiver is cast.Args[0].
        //   Possessive-form method call (Cast alice's greet on (...)) → receiver is the PossessiveAccess target.
        //   Free-function call → no receiver.
        IExpression? receiverExpr = null;
        if (argsToValidate.Count < cast.Args.Count)
            receiverExpr = cast.Args[0];
        else if (cast.Function is PossessiveAccess methodPa)
            receiverExpr = methodPa.Target;

        // Inside a Try block, if control reaches the next line after a fallible call,
        // the failure branch was not taken — unwrap FailureType(T) to T automatically.
        if (_inTryBlock && funcType.ReturnType is FailureType frt)
        {
            PopulateCastDepthCache(cast, frt.Inner, funcType, argsToValidate, receiverExpr);
            return frt.Inner;
        }

        if (funcType.ReturnType is FailureType && !_inFailureHandledContext)
            throw NotHandled(
                displayName, cast.Line, cast.Column,
                "use what it gives back without saying what happens if it fails",
                WaysToHandle());

        // ★ A function that may fail gives its value through `T or failure`: what lives somewhere is
        // the T. Judged by the wrapper, a fallible call's result had no depth, and `but on failure` or
        // `or pass the failure off` kept it outside its rabbit (2026-12-10, SOUNDNESS §7).
        PopulateCastDepthCache(cast, funcType.ReturnType is FailureType fallible ? fallible.Inner : funcType.ReturnType,
            funcType, argsToValidate, receiverExpr);
        cast.GivesAFailure = funcType.ReturnType is FailureMarkerType;
        return funcType.ReturnType;
    }

    // Computes and caches the concrete rabbit depth of a CastExpression's return value.
    // Called right before returning from InferCastExpr so nested casts are already cached.
    //   sig == null  → nothing is known about the callee (a function value, a recursive call not
    //                  yet analyzed): the result may be fresh, so it lives HERE.
    //   sig == []    → the result is in no region at all; depth 0.
    //   sig == [i,…] → max depth of contributing args; ReceiverDepthIndex (-1) → receiver depth;
    //                  FreshDepthIndex → the depth of this call, since a call pushes no arena and
    //                  what the callee made is in whatever region is open here.
    // receiverExpr is the object the method was called on (null for free-function calls).
    private void PopulateCastDepthCache(
        CastExpression             cast,
        CufetType?                 effectiveRetType,
        FunctionType               funcType,
        IReadOnlyList<IExpression> argsToValidate,
        IExpression?               receiverExpr = null)
    {
        if (!TracksDepth(effectiveRetType)) return;

        var sig = funcType.ReturnDepthSignature;
        int retDepth = sig == null ? _rabbitDepth : 0;

        if (sig != null)
        {
            foreach (var pIdx in sig)
            {
                if (pIdx == FreshDepthIndex)
                    retDepth = Math.Max(retDepth, _rabbitDepth);
                else if (pIdx == ReceiverDepthIndex)
                {
                    if (receiverExpr != null)
                        retDepth = Math.Max(retDepth, LivesAt(receiverExpr));
                }
                else if (pIdx >= 0 && pIdx < argsToValidate.Count)
                    retDepth = Math.Max(retDepth, LivesAt(argsToValidate[pIdx]));
            }
        }

        _castDepthCache[cast] = retDepth;
    }

    // Resolves the function expression to (funcType, displayName, declLine, argsToValidate).
    // When method dispatch is detected, argsToValidate is args[1..] (receiver already consumed).
    // Returns (null, ...) if the type is unknown at compile time — runtime catches it.
    // Throws TypeException for known-bad: non-function type, or method/free-function ambiguity.
    private (FunctionType? funcType, string displayName, int declLine, IReadOnlyList<IExpression> argsToValidate)
        ResolveForCast(IExpression funcExpr, IReadOnlyList<IExpression> args, int callLine, int callCol,
                       out AxiomType? axiomCallee, string? resolvedName = null)
    {
        // ★ An axiom reached through anything but a bare name — an object field, a series element,
        // another call's result. Reported through an out-parameter rather than by inferring the
        // callee's type again at the call site: the type is worked out HERE either way, and the
        // note above about never inferring a cast's function expression is exactly why a second
        // InferType must not be added upstream.
        axiomCallee = null;
        if (funcExpr is VariableReference vr)
        {
            // A filled-in function is registered under its filling (`unique of text`); the name
            // written at the call site is the template's, which names no single body.
            string called = resolvedName ?? vr.Name;
            var md    = TryMethodDispatch(called, args, callLine, callCol);
            bool inEnv = TryLookup(called, out var info);

            if (md.HasValue && inEnv && info!.Type is FunctionType)
                throw TypeError(
                    $"'{vr.Name}' is both a method and a free function — this is ambiguous",
                    null,
                    callLine, callCol,
                    $"call '{vr.Name}' ambiguously",
                    $"Use the possessive form to call the method explicitly: Cast <object>'s {vr.Name} on (args).");

            if (md.HasValue)
                return (md.Value.funcType, md.Value.displayName, md.Value.declLine, args.Skip(1).ToList());

            if (inEnv)
            {
                if (info!.Type is not FunctionType ft)
                    throw TypeError(
                        $"'{vr.Name}' holds a {FormatType(info.Type)}, not a function — you can only cast functions",
                        null,
                        callLine, callCol,
                        "cast something that isn't a function",
                        "Only functions can be cast. Make sure the name you're casting refers to a function.");
                return (ft, $"'{vr.Name}'", info.EstablishingLine, args);
            }

            // Not in env and not a method.
            // If first arg is an object/interface, this must be an attempted method call — error now.
            if (args.Count > 0 && !IsBareAxiom(args[0]))
            {
                var firstArgType = InferType(args[0]);
                if (firstArgType is ObjectType ot2)
                {
                    var avail = ot2.Methods.Count > 0
                        ? $"Available methods: {string.Join(", ", ot2.Methods.Select(m => $"'{m.MethodName}'"))}."
                        : $"'{ot2.Name}' has no methods.";
                    throw TypeError(
                        $"'{ot2.Name}' has no method named '{vr.Name}'",
                        null, callLine, callCol,
                        $"call method '{vr.Name}' on a {ot2.Name}",
                        avail);
                }
                if (firstArgType is InterfaceType ifaceT2 &&
                    _interfaceDefs.TryGetValue(ifaceT2.Name, out var ifaceDef2))
                {
                    var avail = ifaceDef2.Methods.Count > 0
                        ? $"Available methods: {string.Join(", ", ifaceDef2.Methods.Select(m => $"'{m.MethodName}'"))}."
                        : $"Interface '{ifaceT2.Name}' declares no methods.";
                    throw TypeError(
                        $"interface '{ifaceT2.Name}' has no method named '{vr.Name}'",
                        null, callLine, callCol,
                        $"call method '{vr.Name}' through interface '{ifaceT2.Name}'",
                        avail);
                }
            }

            // ⚠⚠ Refused here rather than left to run time. This used to hand back a null type and
            // a note saying "runtime catches it" — so `cast nowhere on (5).` passed `cufet check`
            // with "No problems found" and then died with "'nowhere' is not a method on this
            // value". A checker that reports nothing about a program that cannot run is the one
            // thing this language is for, and the hole was wide: any name at all, so long as the
            // first argument was not an object.
            //
            // ★ Everything that legitimately resolves late has already been taken by the time
            // this is reached — axioms, generic fillings, method dispatch and ordinary bindings
            // are each handled above, and a template’s name is resolved before any of them.
            // The object's own method first: it is nearer than a block's function or another file's.
            if (MethodWithoutOne(vr.Name, callLine, callCol, "cast") is { } needsOne) throw needsOne;
            if (_hiddenTopLevelData is HiddenNames { Functions: var ofBlock } && ofBlock.Contains(vr.Name))
                throw HiddenTopLevelDataError(vr);
            if (NotAProjectYet(vr.Name, callLine, callCol, $"cast '{vr.Name}'") is { } besideIt)
                throw besideIt;
            // Bound further down, outside the group this call could reach.
            if (_boundBelow.Any(below => below.Contains(vr.Name)))
                throw TypeError(
                    $"'{vr.Name}' is bound further down this block, where it cannot be reached from here",
                    "Functions bound inside a body see one another only when they are written together, with no statement between them",
                    callLine, callCol,
                    $"cast '{vr.Name}'",
                    $"Move the 'Bind' of '{vr.Name}' up beside the function that calls it, or move what stands between them.");
            throw TypeError(
                $"'{vr.Name}' isn't defined, so there is nothing to cast",
                "A cast reaches a function, a method, or an axiom, and no declaration of this name "
              + "was found",
                callLine, callCol,
                $"cast '{vr.Name}'",
                $"Check the spelling, or declare it: 'Bind <type> to {vr.Name}, given (…):'.");
        }

        // General path: PossessiveAccess → FunctionType for method ref, etc.
        // A filled-in METHOD is registered on its type under the filling (`unique of number`), so
        // the member looked up here is that one and not the template's name.
        var lookedUp = resolvedName is not null && funcExpr is PossessiveAccess mpa
            ? new PossessiveAccess(mpa.Target, resolvedName, mpa.Line, mpa.Column)
            : funcExpr;
        _castTargetNext = lookedUp is PossessiveAccess;
        if (lookedUp is PossessiveAccess callee) _castCallees.Add(callee);
        var exprType = InferType(lookedUp);
        _castTargetNext = false;
        if (exprType == null) return (null, "this function", callLine, args);
        if (exprType is AxiomType heldAxiom)
        {
            axiomCallee = heldAxiom;
            return (null, "this axiom", callLine, args);
        }
        if (exprType is not FunctionType funcType)
            throw TypeError(
                $"this expression holds a {FormatType(exprType)}, not a function — you can only cast functions",
                null,
                callLine, callCol,
                "cast something that isn't a function",
                "Only functions can be cast.");
        return (funcType, "this function", callLine, args);
    }

    // Returns method's FunctionType (params only, no receiver) and display info when the
    // first arg's type is an object or interface that declares a method with the given name.
    // Returns null if no such method is found.
    private (FunctionType funcType, string displayName, int declLine)? TryMethodDispatch(
        string name, IReadOnlyList<IExpression> args, int callLine, int callCol)
    {
        if (args.Count == 0 || IsBareAxiom(args[0])) return null;

        var firstArgType = InferType(args[0]);
        if (firstArgType == null) return null;

        if (firstArgType is ObjectType ot)
        {
            var sig = FindMethodInOtOrPromoted(ot, name);
            if (sig == null) return null;
            return (sig, $"method '{name}' on '{ot.Name}'", callLine);
        }

        if (firstArgType is InterfaceType ifaceT &&
            _interfaceDefs.TryGetValue(ifaceT.Name, out var ifaceDef))
        {
            var ifaceSig = ifaceDef.Methods.FirstOrDefault(m => m.MethodName == name);
            if (ifaceSig == default) return null;
            return (new FunctionType(ifaceSig.ParamTypes, ifaceSig.ReturnType)
                        { Stores = new StoreSummary { Interface = ifaceT.Name, Method = name } },
                    $"method '{name}' on interface '{ifaceT.Name}'", callLine);
        }

        return null;
    }

    // Resolves CufetType references throughout the type system:
    //   - ObjectType shells (parser-produced placeholders) → full registered type or InterfaceType
    //   - Compound types (SeriesType, VoidableType, etc.) → recursively resolved inner types
    //   - Book-introduced types not yet in scope (e.g. matrix before Pull) → left as-is (soft)
    //   - Genuinely unknown type names → TypeException with a clear message (TR.3)
    // Called both from Pass2ResolveTypes (eager, no _typeScopes) and from InferType (at inference
    // time, when _typeScopes may contain pulled book types).
    /// <summary>
    /// Works out what a call fills a function's blanks with, and builds that filling.
    /// </summary>
    /// <remarks>
    /// ★★ The first real INFERENCE in the language, and the reason the ROADMAP warns about generic
    /// error quality: an object states its filling outright (`a stack of number`) while a function's
    /// is read off its arguments. It is kept as shallow as inference can be — one structural match
    /// per argument, no unification variables, no ordering, no backtracking. A blank either matches
    /// the same type everywhere it appears or the call is refused by name.
    /// </remarks>
    private string InstantiateFunction(
        string name, IReadOnlyList<IExpression> args, int line, int column)
    {
        var (template, blankNames) = _genericFunctions[name];
        var blanks = new HashSet<string>(blankNames, StringComparer.Ordinal);
        var found  = new Dictionary<string, CufetType>(StringComparer.Ordinal);

        int shared = Math.Min(args.Count, template.Parameters.Count);
        for (int i = 0; i < shared; i++)
        {
            var actual = InferType(args[i]);
            if (actual != null && !Unify(template.Parameters[i].Type, actual, blanks, found))
                throw TypeError(
                    $"'{name}' can't take both a {FormatType(found[Disagreeing(template.Parameters[i].Type, blanks)!])} " +
                    $"and a {FormatType(actual)} for the same blank",
                    $"'{name}' uses one name in more than one place in its signature, so those places have to agree",
                    line, column,
                    $"call '{name}' with arguments that disagree",
                    "Pass values whose types line up, or write a separate function for the other shape.");
        }

        var missing = blankNames.Where(b => !found.ContainsKey(b)).ToList();
        if (missing.Count > 0)
            throw TypeError(
                $"'{name}' can't tell what '{missing[0]}' is here",
                $"'{missing[0]}' is a blank in '{name}', and nothing passed in says what fills it",
                line, column,
                $"call '{name}' without saying what '{missing[0]}' is",
                "The blank is worked out from the arguments, so it has to appear in one of them.");

        string filled = name + string.Concat(blankNames.Select(b => " of " + FormatType(found[b])));
        // ⚠ ANY scope, not the innermost. The re-check meets a filling as an ordinary top-level
        // Bind, and a call from inside a body sees it only through the body's imports — asking the
        // innermost scope alone built it a second time, which then collided with the first.
        if (TryLookup(filled, out _)) return filled;
        // ⚠⚠ Built already but not visible from HERE. A filling first made inside a function body
        // was registered in that body's scope, which is gone once the body is checked, so the same
        // filling asked for again further down was "not defined". MEASURED 2026-10-02. So it is
        // entered again wherever it is asked for and cannot be seen.
        if (_instantiatedFunctions.TryGetValue(filled, out var made))
        {
            RegisterFilledFunction(filled, made, line, column);
            return filled;
        }

        // ★★ Where this filling came FROM. The body is checked by a different TypeChecker, on a
        // spliced program, and that checker has never heard of this call — so an error in the body
        // was reported at the body's own line, which is correct for the checker and useless for the
        // writer. Line 3 of a generic is not wrong; it is only wrong for what line 10 passed in.
        _instantiationOrigin[filled] = (line, column, name,
            string.Join(", ", blankNames.Select(b => $"'{b}' with {FormatType(found[b])}")), "call");

        var concrete = GenericInstantiation.FillFunction(template, filled, found);
        _instantiatedFunctions[filled] = concrete;
        _freeBinds[filled] = concrete;
        RegisterFilledFunction(filled, concrete, line, column);
        return filled;
    }

    /// <summary>A filling, in scope where it is called from.</summary>
    private void RegisterFilledFunction(string filled, BindStatement concrete, int line, int column)
    {
        var info = new TypeInfo(
            new FunctionType(concrete.Parameters.Select(p => ResolveParamType(p.Type)).ToList(),
                             concrete.ReturnType is null ? null : ResolveParamType(concrete.ReturnType))
            { ParameterNames = concrete.Parameters.Select(p => p.Name).ToList() },
            new VariableReference(filled, line, column),
            concrete.Line);
        Scope[filled] = info;
    }

    /// <summary>
    /// Fills a METHOD's blanks from the call, and registers the filling on its owning type.
    /// </summary>
    /// <remarks>
    /// ★ Same shape as a free function's, with one addition: the filling has to become a real
    /// member of the owning ObjectType and a real method on its ObjectDefinition, because both
    /// backends dispatch by looking the member up on the type.
    ///
    /// Returns the filled-in MEMBER name (`unique of number`), or null when the member is not one
    /// that left a blank — in which case ordinary dispatch handles it.
    /// </remarks>
    private string? InstantiateMethod(
        ObjectType owner, string member, IReadOnlyList<IExpression> args, int line, int column)
    {
        if (!_genericMethods.TryGetValue((owner.Name, member), out var held)) return null;

        var (template, blankNames) = held;
        var blanks = new HashSet<string>(blankNames, StringComparer.Ordinal);
        var found  = new Dictionary<string, CufetType>(StringComparer.Ordinal);

        int shared = Math.Min(args.Count, template.Parameters.Count);
        for (int i = 0; i < shared; i++)
        {
            var actual = InferType(args[i]);
            if (actual != null && !Unify(template.Parameters[i].Type, actual, blanks, found))
                throw TypeError(
                    $"'{member}' can't take two different types for the same blank",
                    $"'{member}' uses one name in more than one place in its signature, so those places have to agree",
                    line, column,
                    $"call '{member}' with arguments that disagree",
                    "Pass values whose types line up, or write a separate method for the other shape.");
        }

        var missing = blankNames.Where(b => !found.ContainsKey(b)).ToList();
        if (missing.Count > 0)
            throw TypeError(
                $"'{member}' can't tell what '{missing[0]}' is here",
                $"'{missing[0]}' is a blank in '{member}', and nothing passed in says what fills it",
                line, column,
                $"call '{member}' without saying what '{missing[0]}' is",
                "The blank is worked out from the arguments, so it has to appear in one of them.");

        string filled = member + string.Concat(blankNames.Select(b => " of " + FormatType(found[b])));
        if (owner.Methods.Any(m => m.MethodName == filled)) return filled;

        // ★ Same as a free function's filling: the body is checked elsewhere, by a pass that has
        // never seen this call, so the call travels with the filling. Keyed by OWNER as well as
        // member, because two types may fill a member of the same name.
        _instantiationOrigin[FilledMethodKey(owner.Name, filled)] = (line, column, member,
            string.Join(", ", blankNames.Select(b => $"'{b}' with {FormatType(found[b])}")), "call");

        var concrete = GenericInstantiation.FillFunction(template, filled, found);

        if (!_instantiatedMethods.TryGetValue(owner.Name, out var built))
            _instantiatedMethods[owner.Name] = built = new Dictionary<string, BindStatement>(StringComparer.Ordinal);
        built[filled] = concrete;

        var signature = new FunctionType(
            concrete.Parameters.Select(p => ResolveParamType(p.Type)).ToList(),
            concrete.ReturnType is null ? null : ResolveParamType(concrete.ReturnType))
            { ParameterNames = concrete.Parameters.Select(p => p.Name).ToList() };
        _objectDefs[owner.Name] = WithMethods(_objectDefs[owner.Name],
            [.. _objectDefs[owner.Name].Methods, (filled, signature)]);

        return filled;
    }

    /// <summary>How a filled METHOD is keyed in the origin table — owner and member together.</summary>
    internal static string FilledMethodKey(string ownerName, string filledMember) =>
        $"{ownerName}'s {filledMember}";

    /// <summary>Which blank in <paramref name="pattern"/> already has a value — for the message.</summary>
    private static string? Disagreeing(CufetType pattern, HashSet<string> blanks)
    {
        string? hit = null;
        AstRebuilder.SubstituteDeep(pattern, leaf =>
        {
            if (hit == null && leaf is ObjectType { TypeArguments.Count: 0 } shell && blanks.Contains(shell.Name))
                hit = shell.Name;
            return leaf;
        });
        return hit;
    }

    /// <summary>
    /// Matches a signature shape against an actual type, learning what each blank stands for.
    /// </summary>
    /// <remarks>
    /// ⚠ Answers TRUE for shapes it does not understand rather than guessing. A blank can only be
    /// learned where the two shapes line up; everywhere else the ordinary argument check is already
    /// the authority, and a second opinion here would only produce a worse-worded version of the
    /// same error.
    /// </remarks>
    private bool Unify(
        CufetType pattern, CufetType actual, HashSet<string> blanks, Dictionary<string, CufetType> found)
    {
        if (pattern is ObjectType { TypeArguments.Count: 0 } shell && blanks.Contains(shell.Name))
        {
            if (found.TryGetValue(shell.Name, out var already)) return already.Equals(actual);
            found[shell.Name] = actual;
            return true;
        }

        return (pattern, actual) switch
        {
            (SeriesType p, SeriesType a)                 => Unify(p.ElementType, a.ElementType, blanks, found),
            // ⚠ A stash is a container like the rest of these, and leaving it out did not fail
            // loudly: the arm below answers "matched" for any pair it does not recognize, so
            // `stash of thing` matched `stash of number` and bound NOTHING — and the blank was then
            // reported as one nothing passed in could fill. `series of thing` worked the whole time,
            // which is what made it look like a rule about blanks rather than a missing case.
            (StashType p, StashType a)                   => Unify(p.ElementType, a.ElementType, blanks, found),
            (VoidableType p, VoidableType a)             => Unify(p.Inner, a.Inner, blanks, found),
            (FailureType p, FailureType a)               => Unify(p.Inner, a.Inner, blanks, found),
            (ChannelType p, ChannelType a)               => Unify(p.ElementType, a.ElementType, blanks, found),
            (ReadableStreamType p, ReadableStreamType a) => Unify(p.ElementType, a.ElementType, blanks, found),
            (WritableStreamType p, WritableStreamType a) => Unify(p.ElementType, a.ElementType, blanks, found),
            (MapType p, MapType a)                       => Unify(p.KeyType, a.KeyType, blanks, found)
                                                          & Unify(p.ValueType, a.ValueType, blanks, found),
            // ★ `stack of element` against a `stack of number`: the filling is looked up by its
            // name, and its arguments matched one for one. A different template, or a type that is
            // no filling at all, answers "matched" like any other shape — the argument check owns it.
            (ObjectType { TypeArguments.Count: > 0 } p, ObjectType a)
                when _fillingArguments.TryGetValue(a.Name, out var made)
                     && string.Equals(made.Template, p.Name, StringComparison.Ordinal)
                     && made.Arguments.Count == p.TypeArguments.Count
                => p.TypeArguments.Zip(made.Arguments)
                       .Select(pair => Unify(pair.First, pair.Second, blanks, found))
                       .Aggregate(true, (all, one) => all & one),
            _ => true
        };
    }

    /// <summary>
    /// Fills a template's blanks on demand, once per distinct filling.
    /// </summary>
    /// <remarks>
    /// ★ The result is registered as an ORDINARY object under its filled-in name, so everything
    /// downstream — inference, the interpreter, the emitter — meets a concrete type and needs to
    /// know nothing about templates. The definition itself is also collected, because the compiler
    /// emits from the program's STATEMENTS rather than from the checker's tables; see Check.
    /// </remarks>
    private CufetType Instantiate(ObjectType filled)
    {
        var arguments = filled.TypeArguments.Select(ResolveParamType).ToList();
        string name   = GenericInstantiation.NameFor(filled.Name, arguments);

        if (_objectDefs.TryGetValue(name, out var already)) return already;

        if (!_genericObjectDefs.TryGetValue(filled.Name, out var template))
            throw new TypeException(ShowWrittenNames(
                $"That doesn't work: '{filled.Name}' does not take a filling.\n\n" +
                (_objectDefs.ContainsKey(filled.Name)
                    ? $"'{filled.Name}' is an ordinary type, so write it on its own — '{filled.Name}', not '{name}'."
                    : $"Define 'object {filled.Name} of <name>' before filling it in, or check the spelling.")));

        var blanks = template.TypeParameters!;
        if (blanks.Count != arguments.Count)
            throw new TypeException(ShowWrittenNames(
                $"That doesn't work: '{filled.Name}' leaves {Counted(blanks.Count, "blank")} to fill, " +
                $"and {arguments.Count} were given.\n\n" +
                $"It is written 'object {filled.Name} {string.Join(" ", blanks.Select(b => "of " + b))}'."));

        var concrete = GenericInstantiation.Fill(
            template, name,
            blanks.Zip(arguments).ToDictionary(p => p.First, p => p.Second, StringComparer.Ordinal));

        // ★ `unto stack of number` — members written for THIS filling and no other. They join after
        // Fill, not before, and that is the whole difference from a template's own members: they
        // were written against the concrete type, so there is no blank in them to substitute.
        // A sibling filling never sees them, which is the point.
        //
        // ⚠ Collisions are caught here rather than at the hoist, because that is the first moment
        // both member sets exist — the template's, and this filling's.
        if (_untoFillingMethods.TryGetValue(name, out var fillMethods)
            || _untoFillingGetters.TryGetValue(name, out _)
            || _untoFillingSetters.TryGetValue(name, out _))
        {
            fillMethods ??= [];
            _untoFillingGetters.TryGetValue(name, out var fillGetters);
            _untoFillingSetters.TryGetValue(name, out var fillSetters);
            foreach (var member in fillMethods.Select(m => m.Name)
                        .Concat((fillGetters ?? []).Select(g => g.Name))
                        .Concat((fillSetters ?? []).Select(t => t.Name)))
            {
                if (concrete.Methods.Any(m => m.Name == member)
                    || concrete.Getters.Any(g => g.Name == member)
                    || concrete.Setters.Any(t => t.Name == member))
                    throw new TypeException(ShowWrittenNames(
                        $"That doesn't work: '{name}' already has a member '{member}'."
                      + "\n\n"
                      + $"'{template.Name}' declares '{member}' for every filling, so "
                      + $"'{name}' has it already. Rename the one written unto '{name}'."));
            }
            concrete = concrete with
            {
                Methods = [.. concrete.Methods, .. fillMethods.Select(m => m with { UntoType = null })],
                Getters = [.. concrete.Getters, .. (fillGetters ?? []).Select(g => g with { UntoType = null })],
                Setters = [.. concrete.Setters, .. (fillSetters ?? []).Select(t => t with { UntoType = null })],
            };
        }

        // ★★ Every method of a filled OBJECT is refused, if it is refused, because of the filling —
        // its body is right for every other one. The literal that caused the filling left its
        // position in _fillingSite, because an object's blanks are filled during type resolution
        // and there is no call site to thread through it.
        if (_fillingSite is { } site)
            foreach (var filledMethod in concrete.Methods)
                _instantiationOrigin[FilledMethodKey(name, filledMethod.Name)] =
                    (site.Line, site.Column, filled.Name,
                     string.Join(", ", blanks.Zip(arguments)
                         .Select(pair => $"'{pair.First}' with {FormatType(pair.Second)}")),
                     "create");

        // Registered BEFORE its own field types are resolved, so a template that mentions itself
        // (`the voidable stack of number next`) finds the entry instead of filling forever.
        _instantiated[name] = concrete;
        _fillingArguments[name] = (filled.Name, arguments);
        // ⚠ A filling's defaults are the template's, and a literal of it may leave those fields
        // out. The hoist registers defaults for ordinary definitions only — it skips templates —
        // so without this `a new box of point { the inside … }` was refused for a missing label.
        if (concrete.FieldDefaults is { Count: > 0 } defaults) _fieldDefaults[name] = defaults;
        _objectDefs[name] = new ObjectType(
            name, concrete.PositionalTypes, concrete.NamedFields,
            concrete.Methods.Select(m => (m.Name,
                new FunctionType(m.Parameters.Select(p => p.Type).ToList(), m.ReturnType))).ToList(),
            concrete.Getters.Select(g => (g.Name, g.ReturnType)).ToList(),
            concrete.Setters.Select(s => (s.Name, s.ParamType, s.ParamName)).ToList(),
            concrete.EmbeddedTypeName, concrete.ConformedInterfaces,
            permanentFields: concrete.PermanentFields);

        // Now resolve the filled-in field and signature types, which may fill further templates.
        var positionals = concrete.PositionalTypes.Select(ResolveParamType).ToList();
        var named       = concrete.NamedFields.Select(f => (f.FieldName, ResolveParamType(f.FieldType))).ToList();
        var registered  = _objectDefs[name];
        _objectDefs[name] = new ObjectType(
            name, positionals, named,
            registered.Methods.Select(m => (m.MethodName, (FunctionType)ResolveParamType(m.Signature))).ToList(),
            registered.Getters.Select(g => (g.GetterName, ResolveParamType(g.ReturnType))).ToList(),
            registered.Setters.Select(s => (s.SetterName, ResolveParamType(s.ParamType), s.ParamName)).ToList(),
            registered.EmbeddedTypeName, registered.ConformedInterfaces,
            permanentFields: registered.PermanentFields.ToList());

        return _objectDefs[name];
    }

    private CufetType ResolveParamType(CufetType type) => type switch
    {
        // ── Compound types: recurse into inner types ──────────────────────────
        SeriesType st           => new SeriesType(ResolveParamType(st.ElementType)),
        VoidableType vt         => new VoidableType(ResolveParamType(vt.Inner)),
        FailureType ft          => new FailureType(ResolveParamType(ft.Inner)),
        MapType mt              => new MapType(ResolveParamType(mt.KeyType), ResolveParamType(mt.ValueType)),
        MappingType mt          => new MappingType(ResolveParamType(mt.KeyType), ResolveParamType(mt.ValueType)),
        // ⚠ The return-depth signature rides across with the names. InferType resolves every type
        // it infers, so a method reached as `box's contents` arrived as this COPY — and a copy
        // without the signature hands back depth 0, which let `Insert cast box's contents into
        // keep.` store a rabbit's series in an outer one: the compiled program read it after the
        // region ended and died with an access violation. `cast contents on (box)` was refused.
        FunctionType ft         => new FunctionType(
                                    ft.ParameterTypes.Select(ResolveParamType).ToList(),
                                    ft.ReturnType is null ? null : ResolveParamType(ft.ReturnType))
                                   { ParameterNames = ft.ParameterNames,
                                     ReturnDepthSignature = ft.ReturnDepthSignature,
                                     Stores = ft.Stores },
        ReadableStreamType rst  => new ReadableStreamType(ResolveParamType(rst.ElementType)),
        WritableStreamType wst  => new WritableStreamType(ResolveParamType(wst.ElementType)),
        UnionType { Cases: { } cases } => new UnionType(cases.Select(ResolveParamType).ToList()),
        RecordType rt           => new RecordType(
                                    rt.PositionalTypes.Select(ResolveParamType).ToList(),
                                    rt.NamedFields.Select(f => (f.Name, ResolveParamType(f.Type))).ToList()),

        // ★ An axiom type is still refused wherever a type is WRITTEN — a parameter, a field, an
        // element type, a return type — and this one arm confines it everywhere at once.
        //
        // ⚠ What DID change: an axiom can now be bound to a name (`Define alias as answer.`) and
        // run from there, because the checker follows the chain of names back to the source. That
        // needs no written type and no runtime representation — both names reach the same wrapper,
        // and the binding emits nothing at all.
        //
        // ⚠⚠ The backend half is still what blocks the rest, and it is not theoretical: lifting
        // this arm on its own made three shapes check clean and then fail in the code generator —
        // an axiom as a parameter, as an object field, and as a series element, plus `State
        // <axiom>` with no way to print one. "It checks but does not compile" is the divergence
        // this project spends the most effort refusing, so the arm stays until an axiom has a C
        // representation to be.
        // ⚠ An axiom that never said what it gives BACK still cannot be written down as a type, and
        // this is not a leftover of the blanket refusal that used to stand here. A written axiom
        // type has to name a C function signature, and the wrapper's return type is built from
        // exactly the result the declaration states — so an axiom with no result has no signature
        // to be. Refusing where the TYPE is written says so at a line the writer can fix, rather
        // than at whatever call site later tries to run it.
        //
        // ★ The exception is SOURCE that takes nothing, in a language whose source can be filled:
        // `the c-language axiom test` is a code hole's type, and its value is complete C text — a
        // filled axiom, or one written with no holes — not a signature (DESIGN *An axiom's text as
        // a value*). C source still taking parameters has no complete text to be.
        AxiomType { ReturnType: null } source when IsSourceValue(source) => source,
        AxiomType { ReturnType: null } silent when IsFillableLanguage(silent.Language) => throw new TypeException(
            $"That doesn't work: {silent.Language} source written as a type takes nothing. "
          + $"'{FormatType(silent)}' still has holes, and source is a value only once they are "
          + "filled — write 'the c-language axiom job' for filled source, or say the result for "
          + $"something to run: 'the {silent.Language} number axiom job'."),
        AxiomType { ReturnType: null } silent => throw new TypeException(
            $"That doesn't work: a {silent.Language} axiom written as a type has to say what it "
          + "gives back. 'the c-language axiom job' cannot be a parameter, a field, or an element "
          + "type, because nothing could be done with what running it produces. Say the result: "
          + $"'the {silent.Language} number axiom job'."),

        // ★ Otherwise an axiom IS a type — a parameter, a field, an element. Its parts are resolved
        // like any other written type: a result or a parameter may name an object or an interface,
        // and leaving those unresolved is how a written type compares unequal to the identical one
        // inferred from a declaration.
        AxiomType axiom => new AxiomType(
            axiom.Language,
            ResolveParamType(axiom.ReturnType!),
            [.. axiom.ParameterTypes.Select(ResolveParamType)]),

        // ── A FILLED template — `a stack of number` ───────────────────────────
        // Ahead of the shell cases below, which do not inspect the filling and would otherwise
        // resolve `stack of number` to the unsubstituted template.
        ObjectType { TypeArguments.Count: > 0 } filled => Instantiate(filled),

        // ── ObjectType shell resolution ───────────────────────────────────────
        ObjectType { PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0,
                    EmbeddedTypeName: null, ConformedInterfaces.Count: 0 } ot
            when _interfaceDefs.ContainsKey(ot.Name) => new InterfaceType(ot.Name),
        ObjectType { PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0,
                    EmbeddedTypeName: null, ConformedInterfaces.Count: 0 } ot
            when _objectDefs.ContainsKey(ot.Name) => _objectDefs[ot.Name],
        // `the c-language x` — a language book's name in type position is the axiom type it tags.
        // The book introduces no type of its own, so this is the one shape it can mean.
        ObjectType { PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0,
                    EmbeddedTypeName: null, ConformedInterfaces.Count: 0 } ot
            when IsLanguageBook(ot.Name) => new AxiomType(ot.Name),
        // Book-introduced types (e.g. matrix) found in the current type scope:
        ObjectType { PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0,
                    EmbeddedTypeName: null, ConformedInterfaces.Count: 0 } ot
            when TryLookupScopedType(ot.Name, out var scopedType) => scopedType,
        // A book-introduced type name with its book not pulled here. ⚠ Found 2026-12-03: this arm
        // used to leave the name as it was, for "the inference pass" to refuse — and nothing did
        // once the name sat inside a written type. `a series of matrix`, `the matrix m` as a
        // parameter, a `matrix` field and `voidable pin` all checked clean without a pull, though
        // the name means the type only inside one.
        ObjectType { PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0,
                    EmbeddedTypeName: null, ConformedInterfaces.Count: 0 } ot
            when BookIntroducing(ot.Name) is { } fromBook => throw new TypeException(
                $"That doesn't work: '{ot.Name}' is a type, and this program has not pulled it.\n"
              + $"The '{fromBook}' book introduces it, and the name means the type only inside that pull.\n\n"
              + $"Wrap it in 'Pull a book on {fromBook}. … Done.'"),
        // Genuinely unknown type name — not defined, not an interface, not a book type:
        ObjectType { PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0,
                    EmbeddedTypeName: null, ConformedInterfaces.Count: 0 } ot
            => throw new TypeException(
                $"That doesn't work: '{ot.Name}' is not a defined type.\n\n" +
                (NearestTypeName(ot.Name) is { } nearest
                    ? $"Did you mean '{nearest}'? If not, define 'object {ot.Name}' before using it as a type name."
                    : $"Define 'object {ot.Name}' before using it as a type name, or check the spelling.")),

        // Already a concrete/fully-resolved type — nothing to do.
        _ => type
    };
}
