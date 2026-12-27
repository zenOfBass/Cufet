using System.Text;
using Cufet.Interpreter;
using Cufet.Lexer;

namespace Cufet.Compiler;

/// <summary>Every statement, lowered to C</summary>
/// <remarks>
/// <para>Every statement, lowered to C — blocks and scopes, If and Judge, the four For-each forms, Try, pipes and tasks.</para>
/// <para>
/// ★ One class across several files, carved along the boundaries the generator already drew
/// for itself — these were its own section banners, not lines chosen by whoever split it. The
/// state they all share (the struct registries, the arena depth, the pre-emit buffer) stays in
/// <c>CodeGenerator.cs</c>, because it is what the halves talk to each other through.
/// </para>
/// </remarks>
public sealed partial class CodeGenerator
{
    // ── ESC.2 — copy an escaping value into the destination's arena ──────────
    // `escapeToDepth` is the checker's annotation: the destination's RABBIT depth. Returns the
    // value expression wrapped in a deep copy targeting that depth, or the expression unchanged
    // when there's no escape (keeps copying tight — non-escaping and non-region-bearing values are
    // never touched). Types the copy family can't express (e.g. closures — ESC.4) pass through.
    // The arena depth (as a C expression) for a checker RABBIT depth in the current frame.
    private string EscapeArenaDepth(int rabbitDepth) =>
        _frameArenaBase == null ? rabbitDepth.ToString() : $"{_frameArenaBase} + {rabbitDepth}";

    // Wraps a container-growing store (series append/insert, map put) in the allocation override, so
    // the CONTAINER'S OWN growth (`_ensure`'s realloc) lands in the destination's arena too — not
    // just the value. Without this the backing array itself is freed by the inner rabbit's Done.
    /// <summary>
    /// Opens a block that has worked out the series and the checked 1-based place of an item set, in
    /// the interpreter's order: the series, its length, the place, the check. The value comes after,
    /// emitted by the caller inside the block, which the caller closes.
    /// </summary>
    private ((string Series, string Index), string Block) CheckedPlace(StringBuilder sb, string indent, SeriesSetStatement ss)
    {
        string name = SeriesDisplayName(ss.Series);
        int id = _freshId++;
        string series = EmitExpr(ss.Series);
        FlushPreEmits(sb, indent);
        string? index = ss.Index == null ? null : EmitExpr(ss.Index);
        FlushPreEmits(sb, indent);
        string check = index == null
            ? $"cufet_last_check(cf_n{id}, \"{name}\", {ss.Line})"
            : $"cufet_idx_check(cufet_to_int({index}), cf_n{id}, \"{name}\", {ss.Line})";
        sb.AppendLine($"{indent}{{ __auto_type cf_ss{id} = {series}; int cf_n{id} = (cf_ss{id})->len; long long cf_at{id} = {check};");
        return (($"cf_ss{id}", $"cf_at{id}"), indent + "  ");
    }

    private void EmitStoreWithEscape(StringBuilder sb, string indent, int? escapeToDepth, string stmt)
    {
        if (escapeToDepth is not { } d || d == TypeChecker.HomeEscape) { sb.AppendLine($"{indent}{stmt}"); return; }
        int id = _freshId++;
        sb.AppendLine($"{indent}{{ int cf_ov{id} = cufet_alloc_override; cufet_alloc_override = {EscapeArenaDepth(d)};");
        sb.AppendLine($"{indent}  {stmt}");
        sb.AppendLine($"{indent}  cufet_alloc_override = cf_ov{id}; }}");
    }

    /// <remarks><paramref name="home"/> is the C expression of the arena the target lives in, for a
    /// store the checker marked <see cref="TypeChecker.HomeEscape"/>: a series' or a map's own, or
    /// the program's (`cufet_arenas[0]`) for a field, which records none.</remarks>
    /// ★ <paramref name="deep"/>: everything in it is copied. Otherwise a record or an object keeps the
    /// series and maps in it, which a store shares (GRAMMAR, *Value vs. reference semantics*), and only
    /// its text is copied; the checker refuses the store when one of those lives deeper than the target.
    private string EmitEscapeCopy(string valueExpr, CufetType? valueType, int? escapeToDepth, string? home = null, bool deep = false)
    {
        if (escapeToDepth is not { } d || valueType == null) return valueExpr;
        if (!TypeChecker.IsRegionBearing(valueType)) return valueExpr;
        if (d == TypeChecker.HomeEscape && home == null) return valueExpr;
        // A CLOSURE value escaping through a store is the indirect case: its env is an opaque void*,
        // so it can't be deep-copied here — its captures had to be copied at CREATION (ESC.4, when
        // the env struct type is known). A closure that escapes must therefore be created directly in
        // the escaping store; refuse the indirect form loudly rather than dangle.
        if (valueType is FunctionType)
            throw new CompilerException(
                "a closure that captures a region-scoped value can only escape its region when it is " +
                "created directly in the escaping store (e.g. `outer becomes a function: … Done.`), not " +
                "stored via an intermediate variable first. Inline the closure at the point it escapes.");
        int idx;
        try { idx = RegisterChanElem(valueType, isTop: false); }
        catch (CompilerException) { return valueExpr; }   // not copy-expressible yet
        _escapeElems.Add(TypeSig(valueType));
        bool shares = !deep && valueType is RecordType or ObjectType;
        if (shares) _escapeShareElems.Add(TypeSig(valueType));
        string kind = shares ? "share" : "copy";
        return d == TypeChecker.HomeEscape
            ? $"cchan_{idx}_home{kind}({valueExpr}, {home})"
            : $"cchan_{idx}_escape{kind}({valueExpr}, {EscapeArenaDepth(d)})";
    }

    /// <summary>A permanent value handed on (<c>VariableReference.CopiedOut</c>): a deep copy of it.</summary>
    /// <remarks>
    /// ★ Made in the PROGRAM'S region, arena 0, whatever frame or rabbit this is. The region checks
    /// took the read for the constant itself, which lives that long; a copy that lived less could
    /// be kept somewhere that outlives it. ⚠ So a copy made in a loop is kept until the program
    /// ends — the price of not teaching the region checks a second kind of read.
    /// ⚠ A type the copy families cannot express is refused here, loudly: sharing it instead would
    /// be the very hole this closes.
    /// </remarks>
    private string EmitCopyOfPermanent(VariableReference read)
    {
        string held = NarrowedRead(read) is { } narrowed
            ? $"({NameRead(read.Name, read.Line)}){narrowed.Access}"
            : NameRead(read.Name, read.Line);
        return EmitCopyOfPermanent(held, read.NarrowedType ?? TypeOf(read));
    }

    /// <summary>The same for a permanent field (<c>PossessiveAccess.CopiedOut</c>), or any read already emitted.</summary>
    private string EmitCopyOfPermanent(string held, CufetType? type)
    {
        if (type is null || !TypeChecker.IsRegionBearing(type)) return held;
        int idx = RegisterChanElem(type, isTop: false);
        _escapeElems.Add(TypeSig(type));
        return $"cchan_{idx}_escapecopy({held}, 0)";
    }

    private (int Depth, string? Base, string? ArenaBase, int Rabbit) EnterFrame(StringBuilder sb, string indent)
    {
        var saved = (_scopeDepth, _frameUnmakerBase, _frameArenaBase, _rabbitDepth);
        _scopeDepth = 0;
        // A frame body starts outside any rabbit region (the checker resets rabbit depth per frame),
        // so the destination-depth arithmetic here lines up with the checker's EscapeToDepth.
        _rabbitDepth = 0;
        if (UsesUnmakers)
        {
            string v = $"cf_umb{_freshId++}";
            sb.AppendLine($"{indent}int {v} = cufet_num; (void){v};");
            _frameUnmakerBase = v;
        }
        else _frameUnmakerBase = null;
        // ESC.2 — this frame's base arena depth: a plain call pushes no arena, so the frame starts
        // at whatever depth the caller was at, and rabbit depth `d` inside it is base + d.
        string ab = $"cf_ab{_freshId++}";
        sb.AppendLine($"{indent}int {ab} = cufet_arena_top; (void){ab};");
        _frameArenaBase = ab;
        return saved;
    }

    private void ExitFrame((int Depth, string? Base, string? ArenaBase, int Rabbit) saved)
    {
        _scopeDepth = saved.Depth;
        _frameUnmakerBase = saved.Base;
        _frameArenaBase = saved.ArenaBase;
        _rabbitDepth = saved.Rabbit;
    }

    // A BLOCK scope (rabbit / book / try-arm / with / if-arm / pipe-consumer) — the interpreter's
    // EnterScope/RunScopeUnmakers-at-ExitScope. Unmakeable objects Defined inside fire their unmakers
    // LIFO at this block's NORMAL exit; nonlocal exits (return/Stop/goto/exception) fire via the
    // run-to-snapshot at their own target. `_scopeDepth++` marks "inside a block" so Defines register.
    // <paramref name="withSnap"/> is handed this block's unmaker snapshot once it exists and before
    // the body is emitted, for a nonlocal exit inside the body that has to run back to it —
    // `Suppress`, which jumps to the handler's end and so past the normal run below.
    /// <param name="deferUnmakerRun">
    /// Emit the block but NOT its closing `cufet_run_unmakers_to`, leaving the caller to place it.
    /// ⚠ Passed only by a RABBIT, whose scope must not close until its tasks have been joined —
    /// the caller is then responsible for emitting the run on every path that reaches the end of
    /// the block. See the PullRabbitStatement case.
    /// </param>
    private void EmitScopedBlock(StringBuilder sb, IReadOnlyList<IStatement> body, string indent,
                                 Action<string?>? withSnap = null, bool deferUnmakerRun = false)
    {
        if (!UsesUnmakers) { withSnap?.Invoke(null); EmitBlock(sb, body, indent); return; }
        _scopeDepth++;
        string snap = $"cf_um{_freshId++}";
        sb.AppendLine($"{indent}int {snap} = cufet_num;");
        withSnap?.Invoke(snap);
        EmitBlock(sb, body, indent);
        // If the block always returns, the return path already ran these — skip the (unreachable) run.
        if (!deferUnmakerRun && !BlockAlwaysExits(body))
            sb.AppendLine($"{indent}cufet_run_unmakers_to({snap});");
        _scopeDepth--;
    }

    private void EmitBlock(StringBuilder sb, IReadOnlyList<IStatement> body, string indent)
    {
        // ⚠ A SHADOWING `Define` hides an outer name for this block only, and C agrees — the inner
        // declaration is emitted in an inner brace and the outer variable comes back at the closing
        // one. `_varTypes` did not come back with it: the shadowed entry stayed, so the first read
        // AFTER the block emitted the inner type's accessor against the outer variable.
        // `Define a shadow value as <voidable number>.` over an outer `number` compiled to
        // `cvd_0_write(cv_value)` on a `CufetDec` and gcc refused the program — while the
        // interpreter, whose scopes really do pop, ran it. No stash and no `For each` involved.
        //
        // ★ Only shadowing defines need this. A non-shadowing one cannot have an outer entry to
        // lose: the checker refuses redeclaring a name an enclosing scope already holds.
        var shadowed = new List<(string Name, CufetType? Type, int Depth, bool HadDepth)>();

        for (int at = 0; at < body.Count; at++)
        {
            var stmt = body[at];
            if (stmt is DefineStatement { Shadow: true } shadow)
                shadowed.Add((shadow.Name,
                              _varTypes.TryGetValue(shadow.Name, out var outerType) ? outerType : null,
                              _varRabbitDepth.TryGetValue(shadow.Name, out var outerDepth) ? outerDepth : 0,
                              _varRabbitDepth.ContainsKey(shadow.Name)));

            // ★ Nested functions written together see one another (the checker's group). Each is a
            // closure that copies its captures when it is made, so one cannot capture a sibling not
            // made yet: the group's locals are declared first, each Bind assigns its own, and once
            // the last is made every capture of a later sibling is written into the earlier env.
            if (IsNestedFunction(stmt) && (at == 0 || !IsNestedFunction(body[at - 1])))
            {
                var group = body.Skip(at).TakeWhile(IsNestedFunction).Cast<BindStatement>().ToList();
                if (group.Count > 1)
                {
                    var saved = _bindGroup;
                    _bindGroup = (group.Select(b => b.Name).ToHashSet(), []);
                    foreach (var member in group)
                    {
                        var ft = NestedFunctionType(member);
                        _varTypes[member.Name] = ft;
                        sb.AppendLine($"{indent}{EmitCType(ft)} {MangleName(member.Name)};");
                    }
                    foreach (var member in group) EmitStatement(sb, member, indent);
                    foreach (var (env, name) in _bindGroup.Value.Patches)
                        sb.AppendLine($"{indent}{env}->{MangleName(name)} = {MangleName(name)};");
                    _bindGroup = saved;
                    at += group.Count - 1;
                    continue;
                }
            }

            EmitStatement(sb, stmt, indent);
        }

        // Innermost first, so nested shadows of one name unwind in the order they were taken.
        for (int i = shadowed.Count - 1; i >= 0; i--)
        {
            var (name, type, depth, hadDepth) = shadowed[i];
            if (type != null) _varTypes[name] = type; else _varTypes.Remove(name);
            if (hadDepth) _varRabbitDepth[name] = depth; else _varRabbitDepth.Remove(name);
        }
    }

    // Every path through `body` ends at a return. Mirrors the type checker's DefinitelyReturns
    // (loops don't count — they may run zero times).
    private static bool BlockAlwaysExits(IReadOnlyList<IStatement> body)
    {
        foreach (var s in body)
        {
            if (s is ReturnStatement) return true;
            // ★ Leaving the loop, the turn or the program makes the fall-through as conditional as
            // a return does — the checker's LeavesTheBlock, mirrored. Without it `If line is void,
            // stop.` narrowed `line` in the interpreter and not here, and a hole on the next line
            // refused to compile while it ran interpreted.
            if (s is StopStatement or SkipStatement or ExitStatement) return true;
            if (s is IfStatement { ElseBody: not null } ifs
                && ifs.Arms.All(a => BlockAlwaysExits(a.Body)) && BlockAlwaysExits(ifs.ElseBody))
                return true;
        }
        return false;
    }

    private void EmitStatement(StringBuilder sb, IStatement stmt, string indent)
    {
        // ★ A safety valve, not a refusal. StashTransform rewrites every burying function into an
        // ordinary object with a `next` method before either backend sees it, so there is nothing
        // here to lower. Reaching this means a caller generated from the PRE-transform program —
        // `Check` returns the rewritten one; use its return value.
        if (stmt is BuryStatement buried)
            throw new CompilerException(
                $"Internal: a 'bury' on line {buried.Line} reached the code generator untransformed. "
                + "Generate from the program returned by TypeChecker.Check.");

        switch (stmt)
        {
            case StateStatement s:
            {
                string valExpr = EmitExpr(s.Value);
                FlushPreEmits(sb, indent);
                var t = TypeOf(s.Value);
                // ★★ ONE switch, not two. This was a per-type switch of its own that duplicated
                // WriteCall arm for arm, and it drifted twice — `AddressType` and `UnionType` were
                // each patched back by routing them here after the fact, the first of them caught
                // only by the oracle. Every `cufet_print_X` it used to call is defined as
                // `cufet_write_X(v); cufet_nl();`, so the duplication bought nothing and cost a
                // whole class of divergence.
                //
                // ★ Collapsing it also closes what the drift was still hiding: WriteCall knows how
                // to print a `function` and an `axiom` and this switch did not, so `State` on either
                // refused to compile while the interpreter printed `<function>` / `<axiom>`. Two
                // backends, two answers, and the fix was deleting a switch rather than adding arms.
                // Locked for the whole statement: a State is several writes, and a concurrent State
                // on another thread used to splice itself between them. See cufet_out_lock.
                // ★ The value is worked out BEFORE the lock is taken. Inside it, `State (the delivery
                // from results)` held the lock while it waited, and a task that printed before it
                // sent waited for the lock: the program hung, every run, where the interpreter printed
                // both lines (2026-11-19, found by fuzz_cufet.py). Only the writing needs the lock.
                // ⚠ Only when the writing READS the value: some print a fixed text (`<exception>`)
                // and never touch it, and a bound exception has no C variable to read.
                int sv = _freshId++;
                string held = $"cf_sv{sv}";
                string write = WriteCall(held, t);
                if (write.Contains(held))
                    sb.AppendLine($"{indent}{{ __auto_type {held} = {valExpr}; cufet_out_lock(); {write}; cufet_nl(); cufet_out_unlock(); }}");
                else
                    sb.AppendLine($"{indent}cufet_out_lock(); {WriteCall(valExpr, t)}; cufet_nl(); cufet_out_unlock();");
                break;
            }

            // An axiom binding stores nothing. Foreign source has no runtime representation here:
            // the text is pasted into this file's C where it is run, and the name exists so the
            // run has something to say. See EmitAxiomCall.
            //
            // ★ `Define alias as answer.` binds one axiom name to another and is the same
            // COMPILE-TIME alias — the checker follows the chain to the literal, so both names
            // reach the same wrapper and neither needs a value at run time. Keyed on the TYPE
            // rather than on the value being a literal, which is what makes the second form work:
            // its value is a VariableReference, and emitting it produced `CufetDec cv_alias =
            // cv_answer;` against a `cv_answer` that never existed — checked clean, would not
            // build, which is the divergence the axiom guard used to prevent by refusing the
            // program outright.
            // ⚠ The binding is RECORDED even though nothing is emitted. `TypeOf` falls back to
            // `number` for a name it does not know, so without this `Define alias as answer.`
            // re-derived `answer` as a number and emitted `CufetDec cv_alias = cv_answer;` —
            // against a `cv_answer` that never existed, because an axiom emits no value.
            case DefineStatement { Value: AxiomLiteral lit } axd:
                _varTypes[axd.Name] = new AxiomType(lit.Language ?? "", lit.ReturnType,
                                                    [.. lit.Parameters.Select(p => p.Type)]);
                // ★ The literal is kept as well as the type, because an axiom used as a VALUE has
                // to be turned into a thunk, and a thunk needs the SOURCE. The binding still emits
                // nothing: the value is built where it is used, not stored here.
                _axiomLiterals[axd.Name] = lit;
                break;
            case DefineStatement axiomAlias when TypeOf(axiomAlias.Value) is AxiomType aliased:
                _varTypes[axiomAlias.Name] = aliased;
                // `Define alias as answer.` — both names reach the same source, and the alias needs
                // it for exactly the same reason the original does.
                if (axiomAlias.Value is VariableReference { Name: var aliasOf }
                    && _axiomLiterals.TryGetValue(aliasOf, out var aliasedLiteral))
                    _axiomLiterals[axiomAlias.Name] = aliasedLiteral;
                break;

            case DefineStatement d:
            {
                // An explicit annotation is the binding's type, so the value widens into it —
                // the same coercion `becomes` and `return` already do.
                var vt = d.DeclaredType ?? TypeOf(d.Value);
                string valExpr = d.DeclaredType != null ? EmitAsType(d.Value, d.DeclaredType) : EmitExpr(d.Value);
                FlushPreEmits(sb, indent);
                _varTypes[d.Name] = vt;
                _varRabbitDepth[d.Name] = _rabbitDepth;   // ESC.4 — declaring depth for capture-escape
                // 'permanently' fixes the binding — const on the value's C type. Series/maps
                // are arena pointers; leave those non-const (const applies to value types).
                bool constable = vt is NumberType or FactType or TextType or RecordType;
                string decl = (d.Permanent && constable) ? "const " + EmitCType(vt) : EmitCType(vt);

                // ★ A shared constant lives at FILE scope, because a top-level function may read
                // it and a local in main is invisible to one. Declared there and ASSIGNED here,
                // rather than initialized in place: a Cufet initializer is not a C constant
                // expression (a number is built by cufet_dec_lit), so a static initializer would
                // not compile. Assigning at the top of main is safe because nothing can call a
                // function before main starts.
                if (_sharedConstants.Contains(d))
                {
                    string shared = MangleName(d.Name), id = CIdent(d.Name);
                    _sharedConstDecls.Add($"static {EmitCType(vt)} {shared};");
                    // ★ In the program's region, so a function called after the rabbit's `Done.` still
                    // finds it: made there, or copied there when it is built from the rabbit's text.
                    if (d.Place == ConstantPlace.Made)
                        sb.AppendLine($"{indent}{{ int cf_ov = cufet_alloc_override; cufet_alloc_override = 0; "
                                    + $"{shared} = {valExpr}; cufet_alloc_override = cf_ov; }}");
                    else
                        sb.AppendLine($"{indent}{shared} = {(d.Place == ConstantPlace.Copied ? EmitEscapeCopy(valExpr, vt, 0, deep: true) : valExpr)};");
                    _varRabbitDepth[d.Name] = 0;
                    if (_constLines.ContainsKey(d.Name) && !_constAlwaysSet.Contains(d.Name))
                    {
                        _sharedConstDecls.Add($"static int cvon_{id}; static void* const cvat_{id} = &{shared};");
                        sb.AppendLine($"{indent}cvon_{id} = 1;");
                    }
                    if (_inMain) _constSetInMain.Add(d.Name);
                    break;
                }

                sb.AppendLine($"{indent}{decl} {MangleName(d.Name)} = {valExpr};");
                // UNMK: register the unmaker for a Define'd unmakeable object — ONLY inside a block
                // scope (matching the interpreter's _scopeDefOrder appending only on Define + firing
                // only at block ExitScope; a top-level or frame-level Define never fires). Fires LIFO
                // at the enclosing block's exit; value-copies register independently (double-fire).
                if (UsesUnmakers && _scopeDepth > 0 && vt is ObjectType uot && _unmakeDefs.ContainsKey(uot.Name))
                    sb.AppendLine($"{indent}cufet_reg_unmaker(&{MangleName(d.Name)}, {UnmakerCName(uot.Name)});");
                // ⚠ `and free it with <name>` is NOT registered here. It rides the same registry
                // an unmaker does, but it is registered at the ACQUISITION — see EmitForeignAddress
                // for why anchoring it to the binding leaked, and why the binding is the more
                // dangerous of the two places.
                break;
            }

            case BecomesStatement b:
            {
                // Coerce so `x becomes 5` / `x becomes void` widens into x's voidable type.
                _varTypes.TryGetValue(b.Name, out var targetType);
                // ESC.4: a closure literal on the RHS handles its own capture-escape at creation (its
                // env is opaque afterwards). Thread the depth in, and don't re-copy the built cfn.
                bool rhsClosure = b.Value is LambdaLiteral;
                if (rhsClosure) _closureEscapeDepth = b.EscapeToDepth;
                string valExpr = EmitAsType(b.Value, targetType);
                _closureEscapeDepth = null;
                // ESC.2: if the checker flagged this store as escaping (the value belongs to a
                // shorter-lived rabbit than the destination), deep-copy it into the destination's arena.
                if (!rhsClosure)
                    valExpr = EmitEscapeCopy(valExpr, targetType ?? TypeOf(b.Value), b.EscapeToDepth);
                FlushPreEmits(sb, indent);
                sb.AppendLine($"{indent}{MangleName(b.Name)} = {valExpr};");
                break;
            }

            case ReturnStatement ret:
                if (_currentTaskReturn is { } tctx)
                {
                    // Inside a named task's thread function: a return heap-bridges the value across the
                    // task→awaiter boundary. The value is DEEP-COPIED to a malloc'd envelope (heapenv,
                    // via the channel-of-T copy-family) BEFORE the task's arena is torn down, so the
                    // returned envelope is self-contained for any T (POD results copy identically — the
                    // envelope is just malloc + a struct copy, matching CONC.C's scalar path exactly).
                    if (ret.Value != null && tctx.ResultCType != null && tctx.ResultType != null)
                    {
                        string retExpr = EmitAsType(ret.Value, _currentReturnType);
                        FlushPreEmits(sb, indent);
                        int rid = _freshId++;
                        sb.AppendLine($"{indent}void* cf_tret{rid} = {ChanHeapEnv(tctx.ResultType)}({retExpr});");
                        // PUBLISHED to the result box rather than returned. The thread's return value
                        // is no longer how a result travels: awaiters read the box, and pthread_join
                        // happens once at the rabbit's Done.
                        //
                        // ★ CLEAN UP FIRST, THEN PUBLISH. Publishing RELEASES THE AWAITER, and an
                        // unmaker is user code — it can print, write a file, close a handle. This
                        // used to publish first, on the reasoning that the envelope is
                        // self-contained heap so the arena pops could not hurt it. True as far as
                        // memory goes, and beside the point: the awaiting thread woke and ran
                        // alongside this thread's unmakers. Measured over 200 runs of a task whose
                        // unmaker prints — 185 in the interpreter's order, 1 reversed, and 14 with
                        // the two lines TORN INTO EACH OTHER (both texts, then both newlines).
                        //
                        // `the awaited result of` has to mean the task is finished, cleanup and all.
                        // ESC.3: the result is already on the heap, so rabbits this return jumps out
                        // of are genuinely reclaimed before the task's own arena goes — and the
                        // envelope outlives every pop below. Publish must still precede free(cf_a),
                        // which owns the box pointer being published to.
                        sb.AppendLine($"{indent}{UnwindTo(FrameExit)}cufet_arena_pop();");
                        sb.AppendLine($"{indent}cufet_rbox_publish(cf_a->cf_selfbox, cf_tret{rid});");
                        sb.AppendLine($"{indent}free(cf_a); return NULL;");
                    }
                    else
                    {
                        // A bare `return.`, or a fire-and-forget task's `return <expr>`: no result box
                        // to publish to.
                        //
                        // ⚠⚠ A dropped VALUE is not a dropped EVALUATION, and conflating the two was a
                        // live divergence. This branch used to emit nothing for the expression at all, so
                        // `Return cast noisy.` in an unnamed task never called `noisy` in the compiled
                        // program while it did in the interpreted one — a print vanished, and so did a
                        // fault, which is why an unawaited task that divided by zero looked like it was
                        // swallowing the error. Nothing was being swallowed; the division never ran.
                        //
                        // ★ Emitted for its effects and cast to void, which is exactly what the docs mean
                        // by "any value it returns is dropped": the VALUE goes, the work does not.
                        if (ret.Value != null)
                        {
                            string dropped = EmitExpr(ret.Value);
                            FlushPreEmits(sb, indent);
                            sb.AppendLine($"{indent}(void)({dropped});");
                        }
                        sb.AppendLine($"{indent}{UnwindTo(FrameExit)}cufet_arena_pop(); free(cf_a); return NULL;");
                    }
                    break;
                }
                // ★★ `return <a call to myself>` becomes a JUMP to the top of this function, when
                // nothing has to run between the call coming back and the return. See _tailSelf for
                // why this is not left to gcc.
                if (ret.RunsAxiom is null && ret.Value is CastExpression selfCall
                    && TryEmitSelfTailCall(sb, selfCall, indent))
                    break;

                // `void or failure` succeeding: the tagged struct with nothing set, which is success.
                if (ret.Value == null && FailureType.IsVoidOrFailure(_currentReturnType))
                    sb.AppendLine($"{indent}{UnwindTo(FrameExit)}return ({EmitCType(_currentReturnType)}){{0}};");
                else if (ret.Value == null)
                    sb.AppendLine($"{indent}{UnwindTo(FrameExit)}return;");
                else
                {
                    // Coerce so `return <T>` / `return void` widens into a voidable return type.
                    // Value is materialized first (preemits), THEN open files close (a returned
                    // arena value never references a FILE*), THEN return.
                    string retExpr = ret.RunsAxiom is { } runsAxiom
                        ? EmitAxiomCall(runsAxiom, null, ret.Line)
                        : EmitAsType(ret.Value, _currentReturnType);
                    FlushPreEmits(sb, indent);
                    // ESC.3 — returning out of one or more rabbits. Bind the value to a temp FIRST so
                    // it is fully materialized before any region is unwound (the return expression
                    // would otherwise be evaluated after the cleanup prefix). A value that can point
                    // into those regions merges them outward (no copy, so aliasing is preserved);
                    // anything else — a number, a fact — reclaims them outright.
                    var retType = _currentReturnType ?? TypeOf(ret.Value);
                    bool mergeArenas = ReturnCarriesArenaData(retType);
                    // The temp is needed whenever anything is undone on the way out, not only a region: a
                    // value worked out after its `Try` was closed raised past that Try's own handler
                    // (2026-11-25, found by docs/soundness/model/fuzz_cufet.py).
                    string unwind = UnwindTo(FrameExit, mergeArenas);
                    if (unwind.Length > 0 && retType is not (null or VoidType))
                    {
                        int rvid = _freshId++;
                        sb.AppendLine($"{indent}{EmitCType(retType)} cf_rv{rvid} = {retExpr};");
                        retExpr = $"cf_rv{rvid}";
                    }
                    sb.AppendLine($"{indent}{unwind}return {retExpr};");
                }
                break;

            case CastStatement cs:
            {
                // Void free-function call, void method dispatch, or an axiom called for its EFFECT
                // (statement position). The axiom's value is emitted and then dropped, which is
                // what a statement means — and `(void)` says so to a C compiler that would
                // otherwise warn about an unused result.
                string call = cs.RunsAxiom is { } effectAxiom
                    ? "(void)" + EmitAxiomCall(effectAxiom, cs.Args, cs.Line)
                    : cs.RunsAxiomValue
                    ? "(void)" + EmitIndirectCall(cs.Function, cs.Args)
                    // ⚠ A fallible call is allowed as a statement only inside a Try, and its failure
                    // must reach that Try's handler — the expression form's check-and-goto does it.
                    // Emitting the bare call dropped the failure and ran the next line.
                    // `or pass the failure off.` — the expression form's check-and-return, value dropped.
                    : cs.PassesFailureOff
                    ? "(void)" + EmitFailurePropagate(new FailurePropagate(AsCastExpression(cs), cs.Line, cs.Column))
                    : FallibleReturnType(AsCastExpression(cs)) is not null
                    ? "(void)" + EmitCastExpr(AsCastExpression(cs))
                    : EmitCall(CalledFunction(cs.Function, cs.ResolvedFunctionName, cs.Line, cs.Column), cs.Args);
                FlushPreEmits(sb, indent);
                sb.AppendLine($"{indent}{call};");
                break;
            }

            case CurrentDirectorySetStatement cd:
                EmitCurrentDirectorySet(sb, cd, indent);
                break;
            case FileWriteStatement fw:
                EmitFileWrite(sb, fw, indent);
                break;
            case PathActionStatement pa:
                EmitPathAction(sb, pa, indent);
                break;

            case WithOpenStatement wos:
                EmitWithOpen(sb, wos, indent);
                break;

            case PipeExpression pipeStmt when !FlattenPipeAll(pipeStmt).TrueForAll(s => s is RunExpression):
                // A TASK pipe (function stages connected by channels) — distinct from a subprocess
                // pipe. Spawns each stage as a thread streaming through channels (CONC.D).
                EmitTaskPipe(sb, FlattenPipeAll(pipeStmt), indent);
                break;

            case PipeExpression pipeStmt:
            {
                // Bare `run X | run Y.` statement — run the pipeline LIVE: the last stage writes
                // straight to stdout and every stage to stderr, as they go (the shell pattern), so
                // nothing comes back to print. A launch failure routes to the enclosing Try, or aborts.
                string raw = EmitRunRaw(pipeStmt, live: true);
                FlushPreEmits(sb, indent);
                if (_currentTryHandler is { } h)
                    sb.AppendLine($"{indent}if ({raw}.is_failure) {{ {FailureGotoBody(h, $"{raw}.message", $"{raw}.category")} }}");
                else
                    sb.AppendLine($"{indent}if ({raw}.is_failure) {{ fprintf(stderr, \"%s\\n\", {raw}.message); exit(1); }}");
                break;
            }

            case RunStatement listRun when IsPipeList(TypeOf(listRun.Program)):
            {
                // `Run <series of series of text>.` — a pipe built when the program runs, run LIVE as
                // `Run A | run B.` is. A launch failure routes to the enclosing Try, or aborts.
                string raw = EmitRunRaw(new RunExpression(listRun.Program, [], null, listRun.Line, listRun.Column), live: true);
                FlushPreEmits(sb, indent);
                if (_currentTryHandler is { } h)
                    sb.AppendLine($"{indent}if ({raw}.is_failure) {{ {FailureGotoBody(h, $"{raw}.message", $"{raw}.category")} }}");
                else
                    sb.AppendLine($"{indent}if ({raw}.is_failure) {{ fprintf(stderr, \"%s\\n\", {raw}.message); exit(1); }}");
                break;
            }

            case RunStatement runStmt:
            {
                // ★ Launched for its effect: the child inherits stdio, so nothing is captured and
                // there is no record to build. Only the launch can fail — a nonzero exit is an
                // ordinary outcome the statement form simply does not report.
                int rid = _freshId++;
                string prog = $"cf_rp{rid}";
                _preEmits.Add($"const char* {prog} = {EmitExpr(runStmt.Program)};");
                EmitRunArgv(prog, runStmt.Args, runStmt.ArgsSeries, $"cf_ra{rid}");
                FlushPreEmits(sb, indent);
                sb.AppendLine($"{indent}{{ CufetFailure cf_re{rid};");
                // NULL: a statement has nowhere to put an exit code, and says so by not asking.
                sb.AppendLine($"{indent}  if (!cufet_run_inherit({prog}, cf_ra{rid}, &cf_re{rid}, NULL)) {{");
                if (_currentTryHandler is { } rh)
                    sb.AppendLine($"{indent}    {FailureGotoBody(rh, $"cf_re{rid}.message", $"cf_re{rid}.category")}");
                else
                    sb.AppendLine($"{indent}    fprintf(stderr, \"%s\n\", cf_re{rid}.message); exit(1);");
                sb.AppendLine($"{indent}  }} }}");
                break;
            }

            case WriteToStreamStatement wts:
            {
                // write <text> to <stream> — incremental, no newline added (fputs).
                string v = EmitExpr(wts.Value);
                FlushPreEmits(sb, indent);
                string strm = EmitExpr(wts.Stream);
                FlushPreEmits(sb, indent);

                // ★★ FLUSHED WHEN IT IS THE STANDARD OUTPUT, and the test is a pointer compare at
                // RUN time rather than a look at what was written. A stream reaches here as a
                // FILE*, and it may have arrived through a parameter — `given (the writable stream
                // of text where)` called with `the output` — so asking the syntax which stream this
                // is would answer correctly only when the answer was already obvious.
                //
                // ⚠ A prompt is why it matters: `Write "Name? " to the output.` then a read has to
                // SHOW the question before it waits. A file has no reader waiting mid-write, so it
                // pays nothing.
                //
                // ⚠ Bound to a local first: `strm` is an expression, and naming it twice would
                // evaluate it twice.
                sb.AppendLine($"{indent}{{ FILE* cufet_ws = {strm};");
                sb.AppendLine($"{indent}  fputs({v}, cufet_ws);");
                sb.AppendLine($"{indent}  if (cufet_ws == stdout) fflush(cufet_ws); }}");
                break;
            }

            case OutputStatement os:
            {
                // `output <v>` inside a pipe stage → deep-copy `v` to a heap envelope and send it into
                // the stage's (thread-local) output channel — the same A+B heap bridge, for any T.
                var oe = TypeOf(os.Value) ?? TNumber;
                RegisterChanElem(oe, isTop: true);
                _usesConcurrency = true;
                string v = EmitExpr(os.Value);
                FlushPreEmits(sb, indent);
                sb.AppendLine($"{indent}cufet_chan_send(cufet_pipe_out, {ChanHeapEnv(oe)}({v}));");
                break;
            }

            case ForEachFromInputStatement fi:
                EmitForEachFromInput(sb, fi, indent);
                break;

            // A method of its type, wherever it is written — MergeUntoMethods has it already, and the
            // type's own methods are emitted with the type. Emitted here as a local closure, its `one`
            // was nothing: "'n' can't be read from a number".
            case BindStatement { UntoType: not null }:
                break;

            case BindStatement nb:
            {
                // A nested Bind (inside a function/lambda body) is a NAMED local closure — desugar to
                // `name := <closure value>` and store it in a local so calls dispatch indirectly.
                // (Top-level binds are emitted separately and skipped by the main loop; this case only
                // fires for nested ones.) Recursion (the body calling its own name) throws in CL.2.
                var ft = NestedFunctionType(nb);
                _varTypes[nb.Name] = ft;   // so a later `cast name on (…)` resolves as an indirect call
                // In a group its local is declared already, and the siblings still to come are not
                // captured yet — EmitBlock writes them in once they are made.
                bool grouped = _bindGroup is { } g && g.Members.Contains(nb.Name);
                if (grouped) _bindGroup!.Value.Members.Remove(nb.Name);
                if (TakesInterface(ft))   // copied per conformer at its calls: its local is its env
                {
                    string env = EmitIfaceClosureSite(nb);
                    FlushPreEmits(sb, indent);
                    string local = MangleName(nb.Name);
                    sb.AppendLine(grouped ? $"{indent}{local} = {env};" : $"{indent}void* {local} = {env}; (void){local};");
                    break;
                }
                string val = EmitClosure(nb.Parameters, nb.Body, nb.Line, nb.Name, nb.ReturnType ?? CufetType.Void);
                FlushPreEmits(sb, indent);
                sb.AppendLine(grouped ? $"{indent}{MangleName(nb.Name)} = {val};"
                                      : $"{indent}{EmitCType(ft)} {MangleName(nb.Name)} = {val};");
                break;
            }

            case PullRabbitStatement prs:
            {
                // A rabbit is an arena scope AND the structured-concurrency boundary: it tracks
                // the pthreads + channels created inside it, joins all tasks and frees all channels
                // at Done. (before arena_pop) — so tasks provably can't outlive their rabbit.
                var inner = indent + "    ";
                string n = (_taskCounter++).ToString();
                sb.AppendLine($"{indent}cufet_arena_push();");
                sb.AppendLine($"{indent}{{");
                if (_usesConcurrency)
                {
                    sb.AppendLine($"{inner}pthread_t cf_thr{n}[CUFET_TASK_MAX]; int cf_nthr{n} = 0;");
                    sb.AppendLine($"{inner}cufet_chan* cf_chan{n}[CUFET_TASK_MAX]; int cf_nchan{n} = 0;");
                    // cf_rbox[k] = slot k's result box (named tasks; NULL for fire-and-forget). The box
                    // owns the result envelope and knows how to free it deeply, so the teardown below
                    // reclaims a never-awaited result the same way an awaited one is reclaimed.
                    //
                    // There is no longer a cf_jflag: with awaits reading boxes instead of joining,
                    // the teardown joins EVERY task unconditionally, which is both simpler and the
                    // only thing that stays correct once several tasks may await the same task.
                    sb.AppendLine($"{inner}cufet_rbox* cf_rbox{n}[CUFET_TASK_MAX] = {{0}};");
                    // One slot per task, in spawn order — a worker writes its unhandled fault here
                    // instead of calling exit(), and the join below reports whatever is in it.
                    sb.AppendLine($"{inner}char* cf_fault{n}[CUFET_TASK_MAX] = {{0}};");
                    sb.AppendLine($"{inner}(void)cf_thr{n}; (void)cf_chan{n}; (void)cf_rbox{n};");
                    // An automatic rabbit's offered tasks: the channel each waits on, and which task.
                    if (prs.Mode == "automatic")
                        sb.AppendLine($"{inner}cufet_chan* cf_altch{n}[CUFET_TASK_MAX]; int cf_altid{n}[CUFET_TASK_MAX]; int cf_nalt{n} = 0;");
                    _rabbitCtx.Add(n);
                    _rabbitCtxMode[n] = prs.Mode;
                }
                // ★ A NAMED rabbit is a value in its block, matching the interpreter, which binds a
                // `RabbitValue` under the same name. Without this the name existed to the checker
                // and to nothing else, so `State den.` or `given (the rabbit r)` type-checked, ran
                // interpreted, and had no C to emit.
                CufetType? savedRabbitVar = null;
                bool hadRabbitVar = false;
                if (prs.Name is { } rabbitName)
                {
                    // ★ A rabbit is an ordinary OBJECT now (`Prelude/rabbit.cufe`), so its C is the
                    // struct the prelude's definition already makes the emitter declare, and it
                    // needs no type of its own here. That is what lets a rabbit reach an interface
                    // parameter: monomorphization specializes on a concrete object type, and a
                    // marker type was not one.
                    var rabbitType = ObjType(TypeChecker.RabbitModuleName);
                    sb.AppendLine($"{inner}{EmitCType(rabbitType)} {MangleName(rabbitName)} = {{0}};");
                    sb.AppendLine($"{inner}(void){MangleName(rabbitName)};");
                    hadRabbitVar = _varTypes.TryGetValue(rabbitName, out savedRabbitVar);
                    _varTypes[rabbitName] = rabbitType;
                }

                // ⚠⚠ The rabbit's scope must not close until its tasks are JOINED. Emitted inline,
                // the body's `cufet_run_unmakers_to` landed BEFORE the join below — so a rabbit-local
                // object was unmade while the tasks that could still be reading it were running, and
                // its destructor's output came out ahead of theirs. MEASURED 2026-09-20: a task
                // capturing an object with an unmaker printed `saw 7 / closed 7` interpreted and
                // `closed 7 / saw 7` compiled, deterministically, back to 0.23.0. So the run is
                // DEFERRED here and re-emitted after the join, which is where the interpreter does
                // it — JoinTasks first, ExitScope second.
                string? rabbitSnap = null;
                _rabbitDepth++;   // this rabbit pops its arena at Done. (independent of concurrency) —
                // Binds hoisted at Generate time are free functions already.
                EmitScopedBlock(sb, prs.Body.Where(s => s is not BindStatement b || !_rabbitBinds.Contains(b)).ToList(),
                                inner,                                  // so a region-capturing closure
                                s => rabbitSnap = s, deferUnmakerRun: true);  // created here can dangle
                // ★ An automatic rabbit chooses here, at its `Done.` — still at its own depth and
                // with its own names in scope, since the chosen body runs as its own code.
                if (prs.Mode == "automatic" && _usesConcurrency) EmitOfferedChoice(sb, n, inner);
                _rabbitDepth--;
                // The caller now owes the run on every path reaching the end of the block — except
                // when the body always exits, where EmitScopedBlock would have skipped it too.
                bool owesUnmakerRun = rabbitSnap != null && !BlockAlwaysExits(prs.Body);

                if (prs.Name is { } boundRabbit)
                {
                    if (hadRabbitVar) _varTypes[boundRabbit] = savedRabbitVar!;
                    else _varTypes.Remove(boundRabbit);
                }
                if (_usesConcurrency)
                {
                    _rabbitCtx.RemoveAt(_rabbitCtx.Count - 1);
                    // Structured join: reap EVERY task — no exceptions now, because no await joins.
                    // Then free each result box, which frees the envelope through its own freeenv, so
                    // a reference-typed result's nested heap goes too whether it was awaited N times
                    // or never. Freeing after the join is what makes it safe: no task can still be
                    // publishing, and no awaiter can still be reading, once every thread has been
                    // reaped and this is the only thread left in the rabbit.
                    // A sequential rabbit's tasks each joined the one before, so joining the last
                    // reaps them all — and joining any thread twice is undefined.
                    sb.AppendLine(prs.Mode == "sequential"
                        ? $"{inner}if (cf_nthr{n} > 0) pthread_join(cf_thr{n}[cf_nthr{n} - 1], NULL);"
                        : $"{inner}for (int cf_ji = 0; cf_ji < cf_nthr{n}; cf_ji++) pthread_join(cf_thr{n}[cf_ji], NULL);");
                    // ★ AFTER every thread is reaped and BEFORE the boxes are freed: the rabbit is the
                    // supervisor, and this is the point where it has the whole picture and nothing is
                    // still running. Raising here is what makes the body's output complete first.
                    sb.AppendLine($"{inner}cufet_raise_task_faults(cf_fault{n}, cf_rbox{n}, cf_nthr{n});");
                    // ★ HERE is where the rabbit's own scope closes — after every task is reaped,
                    // matching the interpreter's JoinTasks-then-ExitScope. A fault raised on the
                    // line above never reaches this, and does not need to: cufet_raise runs the
                    // pending unmakers itself on the way out.
                    if (owesUnmakerRun) sb.AppendLine($"{inner}cufet_run_unmakers_to({rabbitSnap});");
                    sb.AppendLine($"{inner}for (int cf_bi = 0; cf_bi < cf_nthr{n}; cf_bi++) cufet_rbox_free(cf_rbox{n}[cf_bi]);");
                    sb.AppendLine($"{inner}for (int cf_ci = 0; cf_ci < cf_nchan{n}; cf_ci++) cufet_chan_free_if_live(cf_chan{n}[cf_ci]);");
                    // INT.1 — the join above is the one place this thread parks for an unbounded
                    // time, and pthread_join is not a checkpoint. An interrupt delivered while
                    // tasks were running unwinds THEM (their own pads), but this thread would sail
                    // on with the flag still set and never tear down. Check as soon as the join
                    // releases, so Ctrl-C during a task actually ends the program.
                    sb.AppendLine($"{inner}cufet_checkpoint();");
                }
                else if (owesUnmakerRun)
                {
                    // No tasks anywhere in this program, so there is nothing to join and the scope
                    // closes exactly where EmitScopedBlock would have closed it.
                    sb.AppendLine($"{inner}cufet_run_unmakers_to({rabbitSnap});");
                }
                sb.AppendLine($"{indent}}}");
                sb.AppendLine($"{indent}cufet_arena_pop();");
                break;
            }

            case SendStatement snd:
            {
                // `Send v through ch` → deep-copy v to a heap envelope + enqueue it (the A+B bridge,
                // for any T). The element type is the channel's declared element type (authoritative).
                var se = (TypeOf(snd.Channel) as ChannelType)?.ElementType ?? TNumber;
                RegisterChanElem(se, isTop: true);
                _usesConcurrency = true;
                string val = EmitAsType(snd.Value, se);
                FlushPreEmits(sb, indent);
                string ch = EmitExpr(snd.Channel);
                FlushPreEmits(sb, indent);
                sb.AppendLine($"{indent}cufet_chan_send({ch}, {ChanHeapEnv(se)}({val}));");
                break;
            }

            case CloseStatement cls:
            {
                _usesConcurrency = true;
                string ch = EmitExpr(cls.Channel);
                FlushPreEmits(sb, indent);
                sb.AppendLine($"{indent}cufet_chan_close({ch});");
                break;
            }

            case LaunchTaskStatement lts:
                EmitLaunchTask(sb, lts, indent);
                break;

            case YieldStatement:
                // `Yield.` — a cooperative interrupt checkpoint (CONC.E). In the interpreter it also
                // hands the scheduler a turn; natively the OS scheduler does that, so this is purely
                // the interrupt check: if a SIGINT is pending, unwind to this thread's landing pad.
                _usesSignals = true;
                sb.AppendLine($"{indent}cufet_checkpoint();");
                break;

            case AcknowledgeInterruptStatement:
                // `Acknowledge the interrupt.` — clear the flag, so a cooperatively-handled interrupt
                // does not later unwind at a checkpoint (mirrors the interpreter's _interruptRequested=false).
                _usesSignals = true;
                sb.AppendLine($"{indent}cufet_interrupted = 0;");
                break;

            case SeedChanceStatement ss:
            {
                // `Seed the chance with N.` — reseed the PRNG (seed truncated to integer, like the
                // interpreter's (int)(decimal) cast). Guarantee: self-consistent WITHIN this backend.
                string seed = EmitExpr(ss.Seed);
                FlushPreEmits(sb, indent);
                sb.AppendLine($"{indent}cufet_rng_seed(cufet_to_int({seed}));");
                break;
            }

            case PullStatement ps:
            {
                // `Pull a book on <name>. … Done.` — books are BUILTIN + compile-time-resolved, so this
                // is purely a scope: register each alias (localName → book) for member-dispatch routing,
                // emit the body in a C block (scopes body-locals like the interpreter's EnterScope), then
                // unregister. No arena push (books allocate nothing), no runtime book value, no linking.
                // ★★ A REGION pull is the one that allocates. `with region` says this module owns a
                // lifetime, so its block is an arena scope exactly as a rabbit's is — the same
                // push/pop, because it is the same thing. Everything else here is unchanged: the
                // alias registration and the C block are what a module pull already was.
                //
                // ⚠ No concurrency bookkeeping, unlike PullRabbitStatement above. Tasks are spawned
                // with `Have <rabbit> start a task`, which still names a rabbit; a user's region
                // owns memory, not threads. Widening that is a separate decision with its own
                // structured-join guarantee to preserve.
                bool opensRegion = ps.Books.Any(b =>
                    _objectDefs.TryGetValue(b.BookName, out var d)
                    && TypeChecker.IsRegionConformer(d.ConformedInterfaces));

                var added = new List<string>();
                if (opensRegion) sb.AppendLine($"{indent}cufet_arena_push();");
                sb.AppendLine($"{indent}{{");
                foreach (var (bookName, localName) in ps.Books)
                {
                    // ★ A MODULE — an object type the writer defined — rather than a bundled book.
                    // Pulling INSTANTIATES it and binds the name, after which `name's member` is
                    // ordinary method dispatch and needs nothing from the book routing below. The
                    // three builtins are not a category; they are the three that ship.
                    //
                    // A bundled book with a Cufet LAYER is both at once: the layer's object is
                    // instantiated and bound, AND the book alias is registered, so per member the
                    // cast routing picks whichever side defines it.
                    if (_objectDefs.TryGetValue(bookName, out var moduleDef))
                    {
                        var moduleType = ObjType(moduleDef.Name);
                        _varTypes[localName] = moduleType;
                        sb.AppendLine($"{indent}    {EmitCType(moduleType)} {MangleName(localName)} = "
                                    + $"({EmitCType(moduleType)}){{0}};");
                        if (!BuiltinBookNames.Contains(bookName)) continue;
                    }
                    _bookAliases[localName] = bookName.ToLowerInvariant();
                    added.Add(localName);
                }
                // Binds in the body were HOISTED to free functions at Generate time — skip them here,
                // except one that captures, which is a closure made in place.
                // ⚠ Counted as a rabbit is, because every early exit pops or merges `_rabbitDepth`
                // arenas: uncounted, a `Return`, `Stop`, `Skip` or failure passed off from inside left
                // this arena on the stack, and the 65th such exit wrote past `cufet_arenas`
                // (2026-12-12, found proving the forwarding arena; the compiler in Cufet counted it).
                if (opensRegion) _rabbitDepth++;
                EmitScopedBlock(sb, ps.Body.Where(s => s is not BindStatement b || _pullClosures.Contains(b)).ToList(),
                                indent + "    ");
                if (opensRegion) _rabbitDepth--;
                sb.AppendLine($"{indent}}}");
                if (opensRegion) sb.AppendLine($"{indent}cufet_arena_pop();");
                foreach (var l in added) _bookAliases.Remove(l);
                break;
            }

            case SeriesInsertStatement sa:
            {
                // ★ A chase takes the characters of a text, however many. Before SeriesStructOf,
                // which would refuse a target that is not a series.
                if (TypeOf(sa.Series) is ChaseType)
                {
                    _usesChase = true;

                    // ★ A NUMBER is the character's code point — the second literal form a
                    // character has. Everything below is shared with the text form, so the only
                    // difference is which helper puts the characters in.
                    bool byPoint = TypeOf(sa.Value) == TNumber;
                    // The chase, then the value, then the place — the interpreter's order. The
                    // chase is read twice where there is a place, for its length.
                    bool placed = !sa.ToStart && sa.AfterIndex != null;
                    var chOperands = new List<IExpression> { sa.Series, sa.Value };
                    var chEmitted = new List<string> { EmitExpr(sa.Series) };
                    FlushPreEmits(sb, indent);
                    chEmitted.Add(EmitExpr(sa.Value));
                    FlushPreEmits(sb, indent);
                    if (placed)
                    {
                        chOperands.Add(sa.AfterIndex!);
                        chEmitted.Add(EmitExpr(sa.AfterIndex!));
                        FlushPreEmits(sb, indent);
                    }
                    string chNm = SeriesDisplayName(sa.Series);

                    // ⚠⚠ POSITION is honored here, and was not until 2026-09-12 — this emitted a
                    // bare append for every form, so `Insert "!" into the start of out` appended.
                    // The interpreter had the identical bug, so the two backends AGREED and the
                    // oracle saw nothing: the blind spot is always "wrong in the same way twice".
                    string chInserted = InOrder(chOperands, chEmitted, p =>
                    {
                        string at = sa.ToStart ? "0"
                                  : !placed ? $"({p[0]})->len"
                                  : $"(int)cufet_idx_check(cufet_to_int({p[2]}), ({p[0]})->len, \"{chNm}\", {sa.Line})";
                        if (byPoint) return $"cufet_chase_insert_point({p[0]}, {at}, cufet_code_point({p[1]}, {sa.Line}))";
                        return !sa.ToStart && !placed
                            ? $"cufet_chase_append({p[0]}, {p[1]})"
                            : $"cufet_chase_insert({p[0]}, {at}, {p[1]})";
                    }, pastedTwice: true);
                    sb.AppendLine($"{indent}{chInserted};");
                    break;
                }
                // ★ A SET takes the same verb and stores the value as its own key. `_put` is
                // idempotent, which is exactly what a set means — inserting what is already there
                // changes nothing rather than adding a second copy. Before SeriesStructOf, which
                // would refuse a target that is not a series.
                if (TypeOf(sa.Series) is SetType setTargetType)
                {
                    var setAsMap    = SetStorage(setTargetType);
                    string setName  = RegisterMapStruct(setAsMap);
                    // The set, then the value — the interpreter's order. The value is put as its
                    // own key, so it is pasted twice.
                    string setExpr = EmitExpr(sa.Series);
                    FlushPreEmits(sb, indent);
                    string setValue = EmitAsType(sa.Value, setAsMap.ValueType);
                    FlushPreEmits(sb, indent);
                    string put = InOrder(new[] { sa.Series, sa.Value }, new[] { setExpr, setValue }, both =>
                    {
                        // An element from a shorter-lived region is copied to where the set is.
                        string copied = EmitEscapeCopy(both[1], setAsMap.ValueType, sa.EscapeToDepth, $"({both[0]})->home");
                        return copied == both[1] ? $"{setName}_put({both[0]}, {both[1]}, {both[1]})"
                             : $"({{ __auto_type cf_sel = {copied}; {setName}_put({both[0]}, cf_sel, cf_sel); }})";
                    }, pastedTwice: true);
                    sb.AppendLine($"{indent}{put};");
                    break;
                }

                string ser = SeriesStructOf(sa.Series);
                // Coerce into the series' ELEMENT type so adding to a catalog widens into the union.
                var saElem = (TypeOf(sa.Series) as SeriesType)?.ElementType;
                // The series, then the value, then the place — the interpreter's order, though
                // the value is written first.
                var insOperands = new List<IExpression> { sa.Series, sa.Value };
                var insEmitted = new List<string> { EmitExpr(sa.Series) };
                FlushPreEmits(sb, indent);
                bool insHome = sa.EscapeToDepth == TypeChecker.HomeEscape;
                insEmitted.Add(insHome ? EmitAsType(sa.Value, saElem)
                                       : EmitEscapeCopy(EmitAsType(sa.Value, saElem), saElem, sa.EscapeToDepth));   // ESC.2
                FlushPreEmits(sb, indent);
                if (!sa.ToStart && sa.AfterIndex != null)
                {
                    insOperands.Add(sa.AfterIndex);
                    insEmitted.Add(EmitExpr(sa.AfterIndex));
                    FlushPreEmits(sb, indent);
                }
                string inserted = InOrder(insOperands, insEmitted, p =>
                {
                    string value = insHome ? EmitEscapeCopy(p[1], saElem, sa.EscapeToDepth, $"({p[0]})->home") : p[1];
                    return sa.ToStart ? $"{ser}_prepend({p[0]}, {value})"
                         : sa.AfterIndex == null ? $"{ser}_append({p[0]}, {value})"
                         : $"{ser}_insert({p[0]}, cufet_to_int({p[2]}), {value}, \"{SeriesDisplayName(sa.Series)}\", {sa.Line})";
                }, pastedTwice: insHome);
                EmitStoreWithEscape(sb, indent, sa.EscapeToDepth, $"{inserted};");
                break;
            }

            case SeriesRemoveAtStatement sra when TypeOf(sra.Series) is ChaseType:
            {
                _usesChase = true;
                string chSer = EmitExpr(sra.Series);
                FlushPreEmits(sb, indent);
                string chNm = SeriesDisplayName(sra.Series);
                if (sra.Index == null)
                {
                    sb.AppendLine($"{indent}cufet_chase_remove_at({chSer}, CUFET_LAST, \"{chNm}\", {sra.Line});");
                    break;
                }
                string chIdx = EmitExpr(sra.Index);
                FlushPreEmits(sb, indent);
                string chRemoved = InOrder(new[] { sra.Series, sra.Index }, new[] { chSer, chIdx },
                    both => $"cufet_chase_remove_at({both[0]}, cufet_to_int({both[1]}), \"{chNm}\", {sra.Line})");
                sb.AppendLine($"{indent}{chRemoved};");
                break;
            }

            case SeriesRemoveAtStatement sra:
            {
                string ser = SeriesStructOf(sra.Series);
                string serNm = SeriesDisplayName(sra.Series);
                string serExpr = EmitExpr(sra.Series);
                FlushPreEmits(sb, indent);
                if (sra.Index == null)
                    sb.AppendLine($"{indent}{ser}_remove_at({serExpr}, CUFET_LAST, \"{serNm}\", {sra.Line});");
                else
                {
                    string idxExpr = EmitExpr(sra.Index);
                    FlushPreEmits(sb, indent);
                    string removed = InOrder(new[] { sra.Series, sra.Index }, new[] { serExpr, idxExpr },
                        both => $"{ser}_remove_at({both[0]}, cufet_to_int({both[1]}), \"{serNm}\", {sra.Line})");
                    sb.AppendLine($"{indent}{removed};");
                }
                break;
            }

            case SeriesRemoveValueStatement srv when TypeOf(srv.Series) is ChaseType:
            {
                // ⚠ Matched before the series case, the way every chase site is — a chase is not
                // a series struct and SeriesStructOf would not know what to build.
                string chaseExpr = EmitExpr(srv.Series);
                string oneExpr = EmitExpr(srv.Value);
                FlushPreEmits(sb, indent);
                string chDropped = InOrder(new[] { srv.Series, srv.Value }, new[] { chaseExpr, oneExpr },
                    both => $"cufet_chase_remove_value({both[0]}, {both[1]}, \"{SeriesQuotedName(srv.Series)}\", {srv.Line})");
                sb.AppendLine($"{indent}{chDropped};");
                break;
            }

            case SeriesRemoveValueStatement srv when TypeOf(srv.Series) is MapType removeFrom:
            {
                // `Remove <key> from <map>.` Map, then key — the interpreter's evaluation order.
                string mapExpr = EmitExpr(srv.Series);
                string keyExpr = EmitAsType(srv.Value, removeFrom.KeyType);
                FlushPreEmits(sb, indent);
                string unkeyed = InOrder(new[] { srv.Series, srv.Value }, new[] { mapExpr, keyExpr },
                    both => $"{RegisterMapStruct(removeFrom)}_remove({both[0]}, {both[1]}, {srv.Line})");
                sb.AppendLine($"{indent}{unkeyed};");
                break;
            }

            case SeriesRemoveValueStatement srv:
            {
                string ser = SeriesStructOf(srv.Series);
                // The series, then the value — the interpreter's order.
                string serExpr = EmitExpr(srv.Series);
                FlushPreEmits(sb, indent);
                string valExpr = EmitAsType(srv.Value, (TypeOf(srv.Series) as SeriesType)?.ElementType);
                FlushPreEmits(sb, indent);
                string dropped = InOrder(new[] { srv.Series, srv.Value }, new[] { serExpr, valExpr },
                    both => $"{ser}_remove_value({both[0]}, {both[1]}, \"{SeriesQuotedName(srv.Series)}\", {srv.Line})");
                sb.AppendLine($"{indent}{dropped};");
                break;
            }

            case MatrixSetStatement ms:
            {
                // Matrix, then row, then column, then value — the interpreter's evaluation order,
                // so a program whose indices have side effects sequences the same on both.
                var operands = new[] { ms.Matrix, ms.Row, ms.Col, ms.Value };
                string stored = InOrder(operands, operands.Select(EmitExpr).ToList(),
                    sides => $"cufet_mat_set({sides[0]}, cufet_to_int({sides[1]}), cufet_to_int({sides[2]}), {sides[3]}, {ms.Line})");
                FlushPreEmits(sb, indent);
                sb.AppendLine($"{indent}{stored};");
                break;
            }

            case SeriesSetStatement ss when TypeOf(ss.Series) is RecordType or ObjectType:
            {
                // Positional field assignment on a record/object: the Nth of x becomes v.
                if (ss.Index is not NumberLiteral)
                {
                    var holder = TypeOf(ss.Series)!;
                    var positions = PositionsOf(holder);
                    string target = AddressableReceiver(ss.Series);
                    FlushPreEmits(sb, indent);
                    string stores = PositionSwitch(ss.Index, holder, ss.Line,
                        i => $"({target}).p{i - 1} = {EmitAsType(ss.Value, positions[i - 1])}", null);
                    FlushPreEmits(sb, indent);
                    sb.AppendLine($"{indent}{stores}");
                    break;
                }
                string baseExpr = AddressableReceiver(ss.Series);
                string valExpr  = EmitExpr(ss.Value);
                FlushPreEmits(sb, indent);
                int idx0 = TypeOf(ss.Series) is ObjectType sot
                    ? ObjectPositionalIndex(sot.Name, ss.Index)
                    : LiteralIndex(ss.Index) - 1;
                sb.AppendLine($"{indent}({baseExpr}).p{idx0} = {valExpr};");
                break;
            }

            // ★ The place is CHECKED before the value is worked out, as the interpreter does: on an
            // item that is not there, a value that prints or calls must not have run. Binding all three
            // and checking at the store let `Item 1 of empty becomes cast said on (…)` run `said`
            // compiled and not interpreted (2026-11-19, found by docs/soundness/model/fuzz_cufet.py).
            case SeriesSetStatement ss when TypeOf(ss.Series) is ChaseType:
            {
                _usesChase = true;
                var (at, block) = CheckedPlace(sb, indent, ss);
                string chValue = EmitExpr(ss.Value);
                FlushPreEmits(sb, block);
                sb.AppendLine($"{block}cufet_chase_set({at.Series}, (int){at.Index}, {chValue}, {ss.Line}); }}");
                break;
            }

            case SeriesSetStatement ss:
            {
                var (at, block) = CheckedPlace(sb, indent, ss);
                var setElem = (TypeOf(ss.Series) as SeriesType)?.ElementType;
                string setValue = EmitAsType(ss.Value, setElem);
                FlushPreEmits(sb, block);
                string value = EmitEscapeCopy(setValue, setElem, ss.EscapeToDepth, $"({at.Series})->home");
                sb.AppendLine($"{block}({at.Series})->data[{at.Index} - 1] = {value}; }}");
                break;
            }

            case RecordNamedSetStatement rns:
                // the <field> of <record/object> becomes <value> — routes through a setter
                // if the member has one, else a raw in-place field write (value semantics).
                EmitMemberSet(sb, indent, rns.Record, rns.FieldName, rns.Value, rns.EscapeToDepth);
                break;

            case PossessiveSetStatement pss:
                // alice's age becomes 31 / one's age becomes 31 — same, setter-aware.
                EmitMemberSet(sb, indent, pss.Target, pss.Member, pss.Value, pss.EscapeToDepth);
                break;

            case MapSetStatement mss:
            {
                // In m, the entry for k becomes v — scan-update-or-append (cmap put).
                string name    = MapName(mss.Map);
                var    valType = ((MapType)TypeOf(mss.Map)).ValueType;
                string mapExpr = EmitExpr(mss.Map);
                var    keyType = ((MapType)TypeOf(mss.Map)).KeyType;
                bool keyHome = mss.KeyEscapeToDepth == TypeChecker.HomeEscape;
                bool valHome = mss.EscapeToDepth == TypeChecker.HomeEscape;
                string keyExpr = keyHome ? EmitAsType(mss.Key, keyType)
                                         : EmitEscapeCopy(EmitAsType(mss.Key, keyType), keyType, mss.KeyEscapeToDepth);   // ESC.3
                string valExpr = valHome ? EmitAsType(mss.Value, valType)
                                         : EmitEscapeCopy(EmitAsType(mss.Value, valType), valType, mss.EscapeToDepth);   // ESC.2
                FlushPreEmits(sb, indent);
                // The map, then the key, then the value — the interpreter's order.
                string put = InOrder(new[] { mss.Map, mss.Key, mss.Value }, new[] { mapExpr, keyExpr, valExpr },
                    all => $"{name}_put({all[0]}, "
                         + $"{(keyHome ? EmitEscapeCopy(all[1], keyType, mss.KeyEscapeToDepth, $"({all[0]})->home") : all[1])}, "
                         + $"{(valHome ? EmitEscapeCopy(all[2], valType, mss.EscapeToDepth, $"({all[0]})->home") : all[2])})",
                    pastedTwice: keyHome || valHome);
                EmitStoreWithEscape(sb, indent, mss.EscapeToDepth, $"{put};");
                break;
            }

            case ObjectDefinition:
            case GetterDeclaration:
            case SetterDeclaration:
            case OperatorOverloadDeclaration:
            case UnmakerDeclaration:
            // An interface has NO runtime representation at all — it only constrains which concrete
            // types may reach an interface parameter, and those parameters are monomorphized away.
            case InterfaceDefinition:
                break;   // declarations — structs, methods, getters, setters, overloads, unmakers emitted in the prelude

            case IfStatement ifStmt:
                EmitIf(sb, ifStmt, indent);
                break;

            case JudgeStatement judge:
                EmitJudge(sb, judge, indent);
                break;

            case WhileStatement ws:
            {
                // A condition's preliminary steps stay inside it (see EmitExpr), so they run again
                // on every check.
                string wcond = EmitExpr(ws.Condition);
                sb.AppendLine($"{indent}while ({wcond}) {{");
                EmitLoopBody(sb, ws.Body, indent + "    ");
                sb.AppendLine($"{indent}}}");
                break;
            }

            case RepeatUntilStatement ru:
            {
                sb.AppendLine($"{indent}do {{");
                EmitLoopBody(sb, ru.Body, indent + "    ");
                string rcond = EmitExpr(ru.Condition);
                sb.AppendLine($"{indent}}} while (!({rcond}));");
                break;
            }

            // ⚠ No UnwindTo here, unlike Stop and Skip. Those jump to a point INSIDE this program
            // and must hand the arenas back on the way; this one ends the process, and
            // cufet_exit runs the whole thread's unmakers before it does.
            case ExitStatement ex:
                sb.AppendLine(ex.Status is null
                    ? $"{indent}cufet_exit(cufet_dec_from_ll(0), {ex.Line});"
                    : $"{indent}cufet_exit({EmitExpr(ex.Status)}, {ex.Line});");
                break;

            case StopStatement:
                sb.AppendLine($"{indent}{UnwindTo(LoopExit)}break;");
                break;

            case SkipStatement:
                sb.AppendLine($"{indent}{UnwindTo(LoopExit)}continue;");
                break;

            case TryStatement ts:
                EmitTryStatement(sb, ts, indent);
                break;

            case SuppressStatement:
                // `Suppress the exception.` — mark suppressed and exit the handler immediately
                // (the interpreter's SuppressSignal unwinds the rest of the handler block too).
                if (_currentExcHandler is not { } eh)
                    throw new CompilerException("'Suppress' is only valid inside an 'In case of exception' handler.");
                // ESC.3: Suppress can sit inside a rabbit opened within the handler — the jump to the
                // handler's end must release those regions, exactly like Stop out of a loop.
                //
                // ⚠ "Exactly like Stop out of a loop" is FOUR things, not one. This released arenas
                // only, so a destructor on an object made inside the handler never ran, a file
                // opened there was never closed, and a pad pushed there was never popped. The
                // destructor case was a live divergence: the interpreter unwinds the handler block
                // and runs it. Same quartet, same order, as every other nonlocal exit.
                sb.AppendLine($"{indent}{eh.SupVar} = 1; " +
                              $"{UnwindTo(eh.Exit)}goto {eh.DoneLabel};");
                break;

            case ForEachStatement fe when fe.Series is RangeExpression range:
                EmitForEachRange(sb, fe, range, indent);
                break;

            // ⚠ BEFORE the map arm, which it would otherwise match: TypeOf normalizes a set to a
            // MapType, so only the RAW type still says which of the two was written.
            case ForEachStatement fe when TypeOf(fe.Series) is SetType:
                EmitForEachSet(sb, fe, indent);
                break;

            case ForEachStatement fe when TypeOf(fe.Series) is MapType:
                EmitForEachMap(sb, fe, indent);
                break;

            case ForEachStatement fe when TypeOf(fe.Series) is ChaseType:
                EmitForEachChase(sb, fe, indent);
                break;

            case ForEachStatement fe:
                EmitForEachSeries(sb, fe, indent);
                break;

            default:
                throw new CompilerException(
                    $"'{NodeName(stmt)}' is not yet supported by the compiler.");
        }
    }

    // A Judge over a VOIDABLE — `A number, …` / `A void, …` — is one test, not a tag dispatch: the
    // checker treats the subject as the two-case union it is, and here the case is `.has`. The arm
    // naming the inner type reads `it` through `.val`; the arm naming void leaves it as it is.
    // `it` is saved and restored exactly as the union path does it, for the same nested-Judge reason.
    private void EmitVoidableJudge(StringBuilder sb, JudgeStatement judge, string indent, VoidableType subjType)
    {
        string subjExpr = EmitExpr(judge.Subject);
        FlushPreEmits(sb, indent);
        string inner = indent + "    ";
        string body  = inner + "    ";
        string itName = MangleName("it");

        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}{EmitCType(subjType)} {itName} = {subjExpr};");

        bool hadIt = _varTypes.TryGetValue("it", out var prevIt);
        _varTypes["it"] = subjType;

        string keyword = "if";
        foreach (var arm in judge.Arms)
        {
            bool present = arm.Cases.Any(c => c is not VoidType);
            bool isVoid  = arm.Cases.Any(c => c is VoidType);
            string test = present && isVoid ? "1" : present ? $"({itName}).has" : $"!({itName}).has";
            sb.AppendLine($"{inner}{keyword} ({test}) {{");
            EmitScopedBlock(sb, arm.Body, body);
            keyword = "} else if";
        }
        if (judge.OtherwiseBody != null)
        {
            sb.AppendLine($"{inner}}} else {{");
            EmitScopedBlock(sb, judge.OtherwiseBody, body);
        }
        sb.AppendLine($"{inner}}}");
        sb.AppendLine($"{indent}}}");

        if (hadIt) _varTypes["it"] = prevIt!; else _varTypes.Remove("it");
    }

    // Judge lowers to a tag dispatch over the subject's union, evaluated ONCE into a C local.
    //
    // ★ That local is literally `cv_it`. Declaring it inside a fresh C block means a nested Judge
    // shadows an outer one exactly the way Cufet's `it` does, with no name generation and no
    // bookkeeping — C's own scoping carries the semantics.
    private void EmitJudge(StringBuilder sb, JudgeStatement judge, string indent)
    {
        var subjType = TypeOf(judge.Subject);

        // The checker has already refused a judgment that mixes the two kinds, so the first arm
        // speaks for all of them.
        if (judge.Arms.Count > 0 && judge.Arms[0].IsValueArm)
        {
            EmitValueJudge(sb, judge, indent, subjType);
            return;
        }

        if (subjType is VoidableType judgedVoidable)
        {
            EmitVoidableJudge(sb, judge, indent, judgedVoidable);
            return;
        }

        // An open union dispatches on its tag the same way: its cases are the whole program's set,
        // and an arm for a type never widened into it matches nothing.
        if (subjType is not UnionType subjUnion)
        {
            EmitStaticJudge(sb, judge, indent, subjType);
            return;
        }

        var allCases = UnionCases(subjUnion);
        string subjExpr = EmitExpr(judge.Subject);
        FlushPreEmits(sb, indent);

        string inner = indent + "    ";
        string body  = inner + "    ";
        string itName = MangleName("it");

        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}{EmitCType(subjType)} {itName} = {subjExpr};");

        bool hadIt = _varTypes.TryGetValue("it", out var prevIt);
        _varTypes["it"] = subjType;

        // ⚠⚠ `it` is REBOUND here, not narrowed further: a nested Judge's `it` is a different value
        // in a different C local, and every read of it is reached from THIS subject's type. When a
        // name-keyed table carried the narrowing, an outer arm's `.val.c0` was prefixed onto the inner
        // arm's, emitting `(cv_it).val.c0.val.c0` — a defect that could only ever appear as a
        // DIVERGENCE, since the interpreter shadows properly.

        string keyword = "if";

        foreach (var arm in judge.Arms)
        {
            var indices = arm.Cases
                .Select(c => MatchCaseInList(allCases, c))
                .Where(k => k >= 0)
                .ToList();

            string test = indices.Count == 0
                ? "0"
                : string.Join(" || ", indices.Select(k => $"(({itName}).tag == {k})"));

            sb.AppendLine($"{inner}{keyword} ({test}) {{");

            // What `it` reads as in the arm, the checker wrote onto each read of it.
            EmitScopedBlock(sb, arm.Body, body);
            keyword = "} else if";
        }

        if (judge.OtherwiseBody != null)
        {
            sb.AppendLine($"{inner}}} else {{");
            EmitScopedBlock(sb, judge.OtherwiseBody, body);
        }

        sb.AppendLine($"{inner}}}");
        sb.AppendLine($"{indent}}}");

        if (hadIt) _varTypes["it"] = prevIt!; else _varTypes.Remove("it");
    }

    // A type judgment over a value that is neither a union nor a voidable: its type is known here,
    // so the arm is chosen here — the first whose type matches, else `Otherwise`. The arms that
    // cannot match are not emitted at all, since their reads of `it` are typed as something `it`
    // is not. The subject is still worked out, once, as the interpreter does.
    private void EmitStaticJudge(StringBuilder sb, JudgeStatement judge, string indent, CufetType subjType)
    {
        string subjExpr = EmitExpr(judge.Subject);
        FlushPreEmits(sb, indent);
        string inner  = indent + "    ";
        string itName = MangleName("it");

        var chosen = judge.Arms.FirstOrDefault(arm => arm.Cases.Any(c =>
            StaticKindMatches(subjType, c is VoidableType cv ? cv.Inner : c)))?.Body
            ?? judge.OtherwiseBody;

        bool hadIt = _varTypes.TryGetValue("it", out var prevIt);
        _varTypes["it"] = subjType;
        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}{EmitCType(subjType)} {itName} = {subjExpr};");
        sb.AppendLine($"{inner}(void){itName};");
        if (chosen != null) EmitScopedBlock(sb, chosen, inner);
        sb.AppendLine($"{indent}}}");
        if (hadIt) _varTypes["it"] = prevIt!; else _varTypes.Remove("it");
    }

    // A VALUE judgment is an ordinary if/else-if chain over `it`, and that is the whole of it.
    // There is no tag to switch on, and — because a value arm narrows nothing — none of the
    // narrowing machinery the type path above has to carry.
    private void EmitValueJudge(StringBuilder sb, JudgeStatement judge, string indent, CufetType subjType)
    {
        string subjExpr = EmitExpr(judge.Subject);
        FlushPreEmits(sb, indent);

        string inner  = indent + "    ";
        string body   = inner + "    ";
        string itName = MangleName("it");

        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}{EmitCType(subjType)} {itName} = {subjExpr};");

        // ⚠⚠ `it` is REBOUND here and the side tables are keyed by NAME, so an enclosing
        // judgment's narrowing of `it` has to be dropped or it is composed onto this one's
        // accesses. Nothing in a value arm narrows — but a value judgment nested inside a TYPE
        // judgment's arm inherits that arm's `.val.cN` unless it is cleared, which is the defect
        // the type path documents, reached from the other side. It could only ever show up as a
        // DIVERGENCE: the interpreter shadows `it` properly, so no interpreter test can go red.
        bool hadIt = _varTypes.TryGetValue("it", out var prevIt);
        _varTypes["it"] = subjType;

        string keyword = "if";
        foreach (var arm in judge.Arms)
        {
            // ★ The test is the `is` operator's OWN emission, built from the same node the front
            // end would build for `it is <value>`. Every type's equality comes along with it —
            // text by strcmp, numbers by cufet_cmp, facts as ints — and cannot drift from what the
            // interpreter does, because both sides are calling the tested pair.
            var tests = arm.Values!.Select(v => EmitExpr(new BinaryExpression(
                new VariableReference("it", arm.Line, arm.Column),
                TokenType.Equal, v, arm.Line, arm.Column))).ToList();


            sb.AppendLine($"{inner}{keyword} ({string.Join(" || ", tests)}) {{");
            EmitScopedBlock(sb, arm.Body, body);
            keyword = "} else if";
        }

        if (judge.OtherwiseBody != null)
        {
            sb.AppendLine($"{inner}}} else {{");
            EmitScopedBlock(sb, judge.OtherwiseBody, body);
        }

        sb.AppendLine($"{inner}}}");
        sb.AppendLine($"{indent}}}");

        if (hadIt) _varTypes["it"] = prevIt!; else _varTypes.Remove("it");
    }

    /// <summary>Whether a condition is false before it runs: an `is a` that cannot hold of what is
    /// tested, alone or as one side of an `and`.</summary>
    /// <remarks>
    /// ★ An arm behind one is never entered, so its body is left out: the condition is still
    /// emitted, for anything it does. Its reads are narrowed to a type the value cannot have, and
    /// C has no way to reach that — "internal: … cannot be reached in C". It happens in a copy of a
    /// function taking an interface (`If g is a cat:` in the copy for a dog) and on a plain value
    /// (`If n is a text:` on a number). Ruled 2026-11-28: the compiler skips the body.
    /// </remarks>
    private bool KnownFalse(IExpression condition) => condition switch
    {
        IsTypeCheck tc => KnownIsType(tc) is false,
        BinaryExpression { Op: TokenType.And } both when TypeOf(both.Left) is not BitsType
            => KnownFalse(both.Left) || KnownFalse(both.Right),
        _ => false,
    };

    /// <summary>What an `is a` says before it runs, or null when only the value can say.</summary>
    /// <remarks>
    /// Every case the tested name can hold is asked, as the checker's `Meet` asks them: none passes,
    /// and the test is false; all pass, and it is true. A voidable holds its inner type and void; a
    /// closed union its cases. An open union could hold anything, so only the value can say.
    /// </remarks>
    private bool? KnownIsType(IsTypeCheck tc)
    {
        var tt = TypeOf(tc.Target);
        IReadOnlyList<CufetType> tested = tc.Type is UnionType { Cases: { } listed } ? FlatCases(listed) : [tc.Type];
        // ⚠ Opened all the way down: a voidable union holds each of its cases or void, not the union
        // as one case — taken whole, `voidable (text or number)` was "never a text", and the arm
        // that read one would have been left out.
        var held = new List<CufetType>();
        bool Open(CufetType t)
        {
            switch (t)
            {
                case UnionType { Cases: null }: return false;
                case UnionType { Cases: { } each }: return each.All(Open);
                case VoidableType v: held.Add(CufetType.Void); return Open(v.Inner);
                default: held.Add(t); return true;
            }
        }
        if (!Open(tt)) return null;
        bool Passes(CufetType one) => one is VoidType
            ? tested.Any(t => t is VoidType or VoidableType)
            : tested.Any(t => t is not VoidType && StaticKindMatches(one, t is VoidableType tv ? tv.Inner : t));
        int passing = held.Count(Passes);
        bool? holds = passing == 0 ? false : passing == held.Count ? true : null;
        return holds is { } answer ? (tc.Negated ? !answer : answer) : null;
    }

    private void EmitIf(StringBuilder sb, IfStatement ifStmt, string indent)
    {
        var inner = indent + "    ";
        var first = ifStmt.Arms[0];
        string cond0 = EmitExpr(first.Condition);
        sb.AppendLine($"{indent}if ({cond0}) {{");
        if (!KnownFalse(first.Condition)) EmitScopedBlock(sb, first.Body, inner);

        for (int i = 1; i < ifStmt.Arms.Count; i++)
        {
            var arm = ifStmt.Arms[i];
            string condN = EmitExpr(arm.Condition);
            sb.AppendLine($"{indent}}} else if ({condN}) {{");
            if (!KnownFalse(arm.Condition)) EmitScopedBlock(sb, arm.Body, inner);
        }

        if (ifStmt.ElseBody != null)
        {
            sb.AppendLine($"{indent}}} else {{");
            EmitScopedBlock(sb, ifStmt.ElseBody, inner);
        }

        sb.AppendLine($"{indent}}}");
    }

    // Range semantics mirror the interpreter exactly:
    //   - inclusive both bounds
    //   - ascending when start <= end, descending otherwise
    //   - step is a positive magnitude; direction determined by start/end
    // The loop counter and bounds are decimals so fractional ranges stay exact.
    // cf_ temporaries (not cv_) avoid collision with user-declared variables.
    private void EmitForEachRange(StringBuilder sb, ForEachStatement fe, RangeExpression range, string indent)
    {
        var inner      = indent + "    ";
        var loopIndent = inner  + "    ";
        int id = _forCounter++;
        string s  = $"cf_s{id}";
        string e  = $"cf_e{id}";
        string st = $"cf_st{id}";
        string d  = $"cf_d{id}";
        string iterName = MangleName(fe.IteratorName ?? "it");

        sb.AppendLine($"{indent}{{");
        string startExpr = EmitExpr(range.Start); FlushPreEmits(sb, inner);
        sb.AppendLine($"{inner}CufetDec {s}  = {startExpr};");
        string endExpr = EmitExpr(range.End); FlushPreEmits(sb, inner);
        sb.AppendLine($"{inner}CufetDec {e}  = {endExpr};");
        string stepExpr = range.Step != null ? EmitExpr(range.Step) : "cufet_dec_from_ll(1)";
        FlushPreEmits(sb, inner);
        sb.AppendLine($"{inner}CufetDec {st} = {stepExpr};");
        // Same non-positive-step guard the value form uses — the interpreter raises on both, and
        // without it a zero step spins here forever.
        sb.AppendLine($"{inner}{RangeStepGuard(st, range.Line)}");
        // ⚠ Ascending or EMPTY — a range that ends below where it starts does not count down.
        // See EvaluateRangeExpr for the measurement that changed it; both backends had the
        // inferred-direction behavior and both had to lose it together.
        sb.AppendLine($"{inner}int {d} = 1;");
        sb.AppendLine($"{inner}for (CufetDec {iterName} = {s}; {d} && cufet_cmp({iterName}, {e}) <= 0; {d} = cufet_range_next(&{iterName}, {st})) {{");
        // Track the loop variable's type (a number) so it resolves in the body — and so a task
        // spawned in the body can capture it (consistent with the series/map foreach).
        string raw = fe.IteratorName ?? "it";
        var saved = _varTypes.TryGetValue(raw, out var prev) ? prev : null;
        _varTypes[raw] = TNumber;
        _varRabbitDepth[raw] = _rabbitDepth;   // ESC.4
        EmitLoopBody(sb, fe.Body, loopIndent);
        if (saved != null) _varTypes[raw] = saved; else _varTypes.Remove(raw);
        sb.AppendLine($"{inner}}}");
        sb.AppendLine($"{indent}}}");
    }

    // For each loop over a materialized series (non-range).
    // cf_ temporaries avoid collisions with user variables.
    /// <summary>For each character of a chase — each bound as a one-character text.</summary>
    /// <remarks>
    /// ★ The same shape as the series loop beside it, differing only in the element: `->data` here
    /// is code points, and what the body sees has to be the text a character is spelled as.
    /// </remarks>
    private void EmitForEachChase(StringBuilder sb, ForEachStatement fe, string indent)
    {
        _usesChase = true;
        var inner      = indent + "    ";
        var loopIndent = inner  + "    ";
        int id = _forCounter++;
        string buf = $"cf_ch{id}";
        string idx = $"cf_i{id}";
        string rawName  = fe.IteratorName ?? "it";
        string iterName = MangleName(rawName);

        string bufExpr = EmitExpr(fe.Series);
        FlushPreEmits(sb, indent);

        var savedType = _varTypes.TryGetValue(rawName, out var prev) ? prev : null;
        _varTypes[rawName] = CufetType.Text;
        _varRabbitDepth[rawName] = _rabbitDepth;

        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}CufetChase* {buf} = {bufExpr};");
        sb.AppendLine($"{inner}int {buf}_n = {buf}->len;");
        sb.AppendLine($"{inner}for (int {idx} = 0; ; {idx}++) {{");
        sb.AppendLine($"{loopIndent}{ModifiedDuringLoop(fe, "The chase", $"{buf}->len", $"{buf}_n")}");
        sb.AppendLine($"{loopIndent}if ({idx} >= {buf}_n) break;");
        sb.AppendLine($"{loopIndent}const char* {iterName} = cufet_chase_at({buf}, {idx} + 1);");
        EmitLoopBody(sb, fe.Body, loopIndent);
        sb.AppendLine($"{inner}}}");
        sb.AppendLine($"{indent}}}");

        if (savedType != null) _varTypes[rawName] = savedType; else _varTypes.Remove(rawName);
    }

    /// <summary>
    /// The refusal a loop gives when its body inserts into or removes from what it loops over —
    /// in the interpreter's words, at the interpreter's places.
    /// </summary>
    /// <remarks>
    /// ⚠⚠ MISSING UNTIL 2026-10-08, and the oracle could not see it: every loop here snapshotted the
    /// length and never looked again, so `Insert it into xs.` inside a loop over `xs` ran the loop
    /// over the items there when it began and carried on, where the interpreter stops with this
    /// error and GRAMMAR says it does. The oracle compares programs that finish. The compiler written
    /// in Cufet, held to the interpreter, found it.
    /// ★ Where it is checked follows the interpreter exactly: before each pass and once more after
    /// the last — a `Stop` leaves without it. A set and a map were checked before each pass only until
    /// 2026-11-25, so a change made in the last pass, or the only one, went unseen on both backends.
    /// </remarks>
    private static string ModifiedDuringLoop(ForEachStatement fe, string unnamed, string length, string start)
    {
        string display = fe.Series is VariableReference named ? $"'{named.Name}'" : unnamed;
        string message = $"{display} was modified during a for-each loop on line {fe.Line} — collect into a separate series, or use a While loop if you need to change it while looping.";
        return $"if ({length} != {start}) cufet_raise({EscapeStringLiteral(message)});";
    }

    private void EmitForEachSeries(StringBuilder sb, ForEachStatement fe, string indent)
    {
        var inner      = indent + "    ";
        var loopIndent = inner  + "    ";
        var st         = (SeriesType)TypeOf(fe.Series);
        string name    = RegisterSeriesStruct(st);
        var elem       = st.ElementType;
        int id = _forCounter++;
        string ser = $"cf_ser{id}";
        string idx = $"cf_i{id}";
        string rawName  = fe.IteratorName ?? "it";
        string iterName = MangleName(rawName);

        string serExpr = EmitExpr(fe.Series);
        FlushPreEmits(sb, indent);

        // The iterator's type is the element type — track it so the body's TypeOf resolves
        // print/access/equality correctly (mirrors the map-pair foreach).
        var savedType = _varTypes.TryGetValue(rawName, out var prev) ? prev : null;
        _varTypes[rawName] = elem;
        _varRabbitDepth[rawName] = _rabbitDepth;   // ESC.4

        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}{name}* {ser} = {serExpr};");
        sb.AppendLine($"{inner}int {ser}_n = {ser}->len;");
        sb.AppendLine($"{inner}for (int {idx} = 0; ; {idx}++) {{");
        sb.AppendLine($"{loopIndent}{ModifiedDuringLoop(fe, "The series", $"{ser}->len", $"{ser}_n")}");
        sb.AppendLine($"{loopIndent}if ({idx} >= {ser}_n) break;");
        sb.AppendLine($"{loopIndent}{EmitCType(elem)} {iterName} = {ser}->data[{idx}];");
        EmitLoopBody(sb, fe.Body, loopIndent);
        sb.AppendLine($"{inner}}}");
        sb.AppendLine($"{indent}}}");

        if (savedType != null) _varTypes[rawName] = savedType; else _varTypes.Remove(rawName);
    }

    // For each pair in a map — iterates the association list in insertion order, binding the
    // pair's key/value to cv_<pair>_key / cv_<pair>_value (see EmitMemberAccess for MappingType).
    // A set yields its ELEMENTS. Same walk as a map — the stored arrays, so insertion order — but
    // one name bound instead of a key/value pair, because a set has no values to pair them with.
    private void EmitForEachSet(StringBuilder sb, ForEachStatement fe, string indent)
    {
        var inner      = indent + "    ";
        var loopIndent = inner  + "    ";
        var st = (SetType)TypeOf(fe.Series);
        var mt = SetStorage(st);
        var elementType = st.ElementType;
        string name = RegisterMapStruct(mt);
        int id = _forCounter++;
        string m = $"cf_m{id}", idx = $"cf_i{id}";
        string iterName = fe.IteratorName ?? "it";
        string member = MangleName(iterName);

        string setExpr = EmitExpr(fe.Series);
        FlushPreEmits(sb, indent);

        var savedType = _varTypes.TryGetValue(iterName, out var prev) ? prev : null;
        _varTypes[iterName] = elementType;
        _varRabbitDepth[iterName] = _rabbitDepth;   // ESC.4

        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}{name}* {m} = {setExpr};");
        sb.AppendLine($"{inner}int {m}_n = {m}->len;");
        sb.AppendLine($"{inner}for (int {idx} = 0; ; {idx}++) {{");
        sb.AppendLine($"{loopIndent}{ModifiedDuringLoop(fe, "The set", $"{m}->len", $"{m}_n")}");
        sb.AppendLine($"{loopIndent}if ({idx} >= {m}_n) break;");
        sb.AppendLine($"{loopIndent}{EmitCType(mt.ValueType)} {member} = {m}->vals[{idx}];");
        EmitLoopBody(sb, fe.Body, loopIndent);
        sb.AppendLine($"{inner}}}");
        sb.AppendLine($"{indent}}}");

        if (savedType != null) _varTypes[iterName] = savedType;
        else _varTypes.Remove(iterName);
    }

    private void EmitForEachMap(StringBuilder sb, ForEachStatement fe, string indent)
    {
        var inner      = indent + "    ";
        var loopIndent = inner  + "    ";
        var mt = (MapType)TypeOf(fe.Series);
        string name = RegisterMapStruct(mt);
        int id = _forCounter++;
        string m = $"cf_m{id}", idx = $"cf_i{id}";
        string pair = MangleName(fe.IteratorName ?? "it");

        string mapExpr = EmitExpr(fe.Series);
        FlushPreEmits(sb, indent);

        var savedType = _varTypes.TryGetValue(fe.IteratorName ?? "it", out var prev) ? prev : null;
        _varTypes[fe.IteratorName ?? "it"] = new MappingType(mt.KeyType, mt.ValueType);
        _varRabbitDepth[fe.IteratorName ?? "it"] = _rabbitDepth;   // ESC.4

        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}{name}* {m} = {mapExpr};");
        sb.AppendLine($"{inner}int {m}_n = {m}->len;");
        sb.AppendLine($"{inner}for (int {idx} = 0; ; {idx}++) {{");
        sb.AppendLine($"{loopIndent}{ModifiedDuringLoop(fe, "The map", $"{m}->len", $"{m}_n")}");
        sb.AppendLine($"{loopIndent}if ({idx} >= {m}_n) break;");
        sb.AppendLine($"{loopIndent}{EmitCType(mt.KeyType)} {pair}_key = {m}->keys[{idx}];");
        sb.AppendLine($"{loopIndent}{EmitCType(mt.ValueType)} {pair}_value = {m}->vals[{idx}];");
        EmitLoopBody(sb, fe.Body, loopIndent);
        sb.AppendLine($"{inner}}}");
        sb.AppendLine($"{indent}}}");

        if (savedType != null) _varTypes[fe.IteratorName ?? "it"] = savedType;
        else _varTypes.Remove(fe.IteratorName ?? "it");
    }

    // Try to: <body>. In case of failure: <handler>. In case of exception: <handler>. — the two
    // handler paths are INDEPENDENT (matching the interpreter's ExecuteTryStatement): failures are
    // values (goto machinery, slice 6); exceptions are runtime faults (setjmp/longjmp, E-prime).
    // A fault in the FAILURE handler is NOT caught by the sibling exception handler (C# catch
    // semantics) — the failure path uninstalls this Try's jmp_buf on entry.
    private void EmitTryStatement(StringBuilder sb, TryStatement trySt, string indent)
    {
        if (trySt.ExceptionHandler == null && trySt.FailureHandler == null)
            throw new CompilerException("a Try block needs an 'In case of failure' or 'In case of exception' handler.");

        int id = _forCounter++;
        var inner = indent + "    ";
        bool hasExc  = trySt.ExceptionHandler != null;
        bool hasFail = trySt.FailureHandler != null;
        string label = $"try{id}_handler", end = $"try{id}_end", failVar = $"cf_fail{id}";
        string catchL = $"exc{id}_catch", doneL = $"exc{id}_done";
        string sup = $"cf_sup{id}", xmsg = $"cf_xmsg{id}";
        // ★ When every handler leaves, what the body defines outlives it (TypeChecker.KeepsBodyNames),
        // so the Try opens no C block of its own: the body's variables are the enclosing block's, and
        // so are their unmakers. The labels and snapshots are numbered, so none of them can collide.
        bool keeps = TypeChecker.KeepsBodyNames(trySt);
        if (keeps) inner = indent;

        if (!keeps) sb.AppendLine($"{indent}{{");
        // One unmaker snapshot for this Try: the failure-goto runs to it, the body's normal exit runs
        // to it, and (for the exc path) cufet_exc_um records it so cufet_raise unwinds to it.
        string? umSnap = null;
        if (UsesUnmakers) { umSnap = $"cf_umt{id}"; sb.AppendLine($"{inner}int {umSnap} = cufet_num;"); }
        if (hasFail)
            sb.AppendLine($"{inner}CufetFailure {failVar};");
        if (hasExc)
        {
            // Runtime cleanup snapshots — set BEFORE setjmp and never modified, so they are safe
            // to read after the longjmp without volatile (C11 7.13.2.1 clobbers only locals
            // MODIFIED between setjmp and longjmp).
            sb.AppendLine($"{inner}int cf_xf{id} = cufet_nfiles;");
            if (_usesConcurrency)
                sb.AppendLine($"{inner}int cf_xc{id} = cufet_nlive;");
            sb.AppendLine($"{inner}int cf_xa{id} = cufet_arena_top;");
            // ★ And where allocations were going. A store that escapes a rabbit sets that for its own
            // length, and a raise from inside one jumped past the line that puts it back: whatever
            // ran next was allocated in an arena the catch below had just popped.
            sb.AppendLine($"{inner}int cf_xo{id} = cufet_alloc_override;");
            sb.AppendLine($"{inner}int {sup} = 0; (void){sup};");
            sb.AppendLine($"{inner}const char* {xmsg} = 0; (void){xmsg};");
            // ⚠ CUFET_PLAIN_SETJMP, never bare `setjmp` — on Windows the bare form makes the
            // matching longjmp unwind through ntdll and crash ~4% of the time. See the macro.
            sb.AppendLine($"{inner}if (CUFET_PLAIN_SETJMP(cufet_exc_bufs[++cufet_exc_top]) != 0) goto {catchL};");
            // Record the unmaker-registry depth for THIS Try, so cufet_raise runs the pending
            // unmakers (LIFO, while their C-stack objects are still live) down to here before longjmp.
            if (UsesUnmakers) sb.AppendLine($"{inner}cufet_exc_um[cufet_exc_top] = {umSnap};");
            // Record THIS Try's arena depth so cufet_raise can copy the message into an arena the
            // catch below never pops (the catch pops only arenas DEEPER than cf_xa).
            sb.AppendLine($"{inner}cufet_exc_arena[cufet_exc_top] = cf_xa{id};");
            _excOpen++;
        }

        var savedHandler = _currentTryHandler;
        if (hasFail)
            // failure-goto pops NESTED exc handlers + NESTED rabbit arenas only
            _currentTryHandler = (label, failVar, HereCleanup(umSnap));
        // The Try body is a block scope: register its Defines, fire (LIFO) at normal completion.
        // ★ Kept names are registered all the same — a failure part-way unmakes what the body made,
        // as the interpreter's scope does — but a body that finishes hands them on, as
        // Interpreter.ExitScopeIntoEnclosing does: to an enclosing block, which unmakes them at its
        // end, or to a frame or the top level, which unmakes nothing, so they are dropped unrun.
        if (UsesUnmakers) _scopeDepth++;
        EmitBlock(sb, trySt.Body, inner);
        if (UsesUnmakers && !BlockAlwaysExits(trySt.Body))
        {
            if (!keeps) sb.AppendLine($"{inner}cufet_run_unmakers_to({umSnap});");
            else if (_scopeDepth == 1) sb.AppendLine($"{inner}cufet_num = {umSnap};");
        }
        if (UsesUnmakers) _scopeDepth--;
        if (hasFail)
            _currentTryHandler = savedHandler;

        if (hasExc) { _excOpen--; sb.AppendLine($"{inner}cufet_exc_top--;"); }   // normal completion uninstalls
        sb.AppendLine($"{inner}goto {end};");

        if (hasFail)
        {
            sb.AppendLine($"{inner}{label}:;");
            if (hasExc)
                sb.AppendLine($"{inner}cufet_exc_top--;");   // a fault in the failure handler goes OUTWARD
            var savedFailVar = _currentFailVar;
            var savedType    = _varTypes.TryGetValue("the failure", out var prev) ? prev : null;
            _currentFailVar = failVar;
            _varTypes["the failure"] = TFailMarker;
            EmitScopedBlock(sb, trySt.FailureHandler!, inner);
            _currentFailVar = savedFailVar;
            if (savedType != null) _varTypes["the failure"] = savedType; else _varTypes.Remove("the failure");
            sb.AppendLine($"{inner}goto {end};");
        }

        if (hasExc)
        {
            sb.AppendLine($"{inner}{catchL}:;");
            sb.AppendLine($"{inner}cufet_exc_top--;");
            sb.AppendLine($"{inner}{xmsg} = cufet_exc_msg;");
            // ★ Runtime cleanup: close files / free channels / pop arenas the longjmp jumped past
            // (the 9B close-on-all-paths discipline, extended to nonlocal jumps via the registries).
            sb.AppendLine($"{inner}cufet_close_files_from(cf_xf{id});");
            if (_usesConcurrency)
                sb.AppendLine($"{inner}cufet_free_chans_from(cf_xc{id});");
            sb.AppendLine($"{inner}while (cufet_arena_top > cf_xa{id}) cufet_arena_pop();");
            sb.AppendLine($"{inner}cufet_alloc_override = cf_xo{id};");
            var savedExcH = _currentExcHandler;
            var savedExcV = _currentExcVar;
            // ⚠ The handler's binding may have been RENAMED — `In case of exception (the trouble):`
            // — and this table is keyed by the name the body will actually reference. Reading
            // `"the exception"` unconditionally left a chosen name untyped, and the reference then
            // fell through to the default type: `the message of the trouble` was refused as
            // "reading 'message' from a number". The AST computes the key, so both backends and
            // the checker read one definition of it.
            var excKey = trySt.ExceptionBindingKey;
            var savedExcT = _varTypes.TryGetValue(excKey, out var pex) ? pex : null;
            // Marked at handler ENTRY — no statement of the handler has been emitted yet, so these
            // are the depths `Suppress` has to unwind back down to. The snapshot arrives from the
            // scoped block itself, which is the only place it exists.
            _currentExcHandler = (sup, doneL, HereCleanup());
            _currentExcVar = xmsg;
            _varTypes[excKey] = TExcMarker;
            EmitScopedBlock(sb, trySt.ExceptionHandler!, inner,
                snap => _currentExcHandler = (sup, doneL, HereCleanup(snap)));
            _currentExcHandler = savedExcH;
            _currentExcVar = savedExcV;
            if (savedExcT != null) _varTypes[excKey] = savedExcT; else _varTypes.Remove(excKey);
            sb.AppendLine($"{inner}{doneL}:;");
            // RE-RAISE BY DEFAULT unless the handler executed `Suppress.` — the distinctive rule.
            sb.AppendLine($"{inner}if (!{sup}) cufet_raise({xmsg});");
        }

        sb.AppendLine($"{inner}{end}:;");
        if (!keeps) sb.AppendLine($"{indent}}}");
    }

    // Emits all accumulated pre-emit lines (series literal constructions, etc.)
    // then clears the list. Must be called before emitting the statement that
    // uses the expression returned from EmitExpr.
    private void FlushPreEmits(StringBuilder sb, string indent)
    {
        foreach (var line in _preEmits)
            sb.AppendLine($"{indent}{line}");
        _preEmits.Clear();
    }

    /// <summary>
    /// Full static type of an expression, with every stash already read as the closure it is.
    /// </summary>
    /// <remarks>
    /// ★ The normalization is here, at the one funnel, rather than at each of the places that go on
    /// to ask what a type IS. A `stash of T` reaches the back end by two routes — a written
    /// annotation on a parameter or a field, and the closure `cast` of a burying function produces —
    /// and everything downstream (assignment, calls, which C struct a series holds) compares the two
    /// for equality. Normalizing once means none of that code learns the word "stash"; normalizing
    /// at the use sites would mean remembering to, every time, forever.
    /// </remarks>
    /// <summary>A call to this axiom's wrapper, emitting the wrapper the first time it is needed.</summary>
    /// <remarks>
    /// ★ The foreign text is pasted into this program's own C, which is all "compiling an axiom"
    /// means for this backend — there is no marshaling layer and no dynamic dispatch, because the
    /// signature is known here and gcc can see both sides at once. The interpreter reaches the same
    /// place the long way round, through a shim built out of the same wrapper.
    /// </remarks>
    /// <summary>The `void(*)(void*)` the unmaker registry needs, wrapping a release axiom.</summary>
    /// <remarks>
    /// ★ A thunk exists because the registry's shape is fixed and a release axiom's is not:
    /// `closedir` gives back an `int`, `free` gives back nothing, and the registry wants neither.
    /// Discarding the answer here is what lets one registry serve destructors and foreign handles
    /// alike — which is why this whole clause needed no new cleanup machinery.
    ///
    /// ⚠ The release axiom's own wrapper is emitted here too. It may be named ONLY by
    /// `and free it with`, never called by hand, so nothing else would have emitted it.
    /// </remarks>
    private string EmitReleaseThunk(AxiomLiteral release)
    {
        string language = release.Language ?? "foreign";
        string key = ForeignC.Identity(language, release.Source, release.Parameters);
        if (_releaseThunks.TryGetValue(key, out var existing)) return existing;

        string fnName = ForeignC.FunctionName(language, release.Source, release.Parameters);
        if (!_axiomFnNames.ContainsKey(key))
        {
            _axiomFnNames[key] = fnName;
            _axiomFns.Append(ForeignC.Wrapper(fnName, "static ", language, release.Source,
                                              release.Parameters, release.ReturnType!));
        }
        string thunk = fnName + "_release";
        _releaseThunks[key] = thunk;
        _axiomFns.AppendLine($"static void {thunk}(void* cufet_held) {{ (void){fnName}(cufet_held); }}");
        return thunk;
    }

    // Release thunks already emitted, by the axiom they wrap — one per distinct release axiom.
    private readonly Dictionary<string, string> _releaseThunks = new(StringComparer.Ordinal);

    // The source behind every name bound to an axiom, including aliases. Needed only to build an
    // axiom VALUE — a direct call carries its literal on the AST node the checker resolved.
    private readonly Dictionary<string, AxiomLiteral> _axiomLiterals = new(StringComparer.Ordinal);

    // Axiom-value thunks already emitted, keyed the same way wrappers are.
    private readonly Dictionary<string, string> _axiomValueThunks = new(StringComparer.Ordinal);

    /// <summary>The callable shape an axiom presents to Cufet — what its value struct is built from.</summary>
    /// <remarks>
    /// ⚠ NOT a claim that an axiom IS a function. The two stay separate types in the front end (a
    /// function has a body you can read; an axiom is text taken on faith, and its language is part
    /// of what it is). This is only the C LAYOUT question, and for that they are the same two
    /// pointers — which is what lets an axiom be passed, stored and called with no new machinery.
    /// </remarks>
    private static FunctionType AsFunctionType(AxiomType axiom) =>
        new([.. axiom.ParameterTypes], axiom.ReturnType);

    /// <summary>An axiom as a VALUE — `{thunk, NULL}`, the same struct a function value is.</summary>
    /// <remarks>
    /// ★★ The thunk is where the boundary lives. Its parameters are CUFET types, its body marshals
    /// them into C, calls the wrapper, and converts the result back — exactly what a direct call
    /// emits inline, and through the same two helpers, so a call through a value and a call by name
    /// cannot mean different things.
    ///
    /// ⚠ The conversions can add pre-emitted statements (an arena copy for a text, a NULL test for
    /// an address). Those belong to the THUNK's body, not to whatever statement happened to be
    /// under construction when the value was built, so `_preEmits` is swapped out around it the way
    /// EmitClosure swaps it for a lambda body.
    /// </remarks>
    private string EmitAxiomValue(AxiomLiteral axiom, int line)
    {
        // ★ SOURCE as a value is its text — a C string, not a thunk (DESIGN *An axiom's text as a
        // value*). Only C source that takes nothing reaches here; a bare `[…]` argument is one.
        if (axiom.ReturnType is null) return EscapeStringLiteral(axiom.Source);

        string language = axiom.Language ?? "foreign";
        string key = ForeignC.Identity(language, axiom.Source, axiom.Parameters, axiom.ReturnType);
        var shape = new FunctionType([.. axiom.Parameters.Select(p => p.Type)], axiom.ReturnType);
        string cfn = RegisterFuncStruct(shape);

        if (!_axiomValueThunks.TryGetValue(key, out var thunk))
        {
            string fnName = EnsureAxiomWrapper(axiom);
            // ⚠ NOT the ForeignC.FunctionPrefix the wrappers use, and that is load-bearing twice
            // over: that prefix is how a gcc complaint about the AUTHOR'S C is told apart from a
            // code-generator bug (see GccInvoker.BuildFailureMessage), and it is what WrapperCount
            // counts in the tests. A thunk is cufet's own code, so it takes cufet's own `cv_`.
            thunk = $"cv_axiomvalue{_axiomValueThunks.Count}";
            _axiomValueThunks[key] = thunk;

            var savedPre = new List<string>(_preEmits);
            _preEmits.Clear();
            var marshaled = axiom.Parameters
                .Select((p, i) => ForeignArgumentFrom(p.Type, $"p{i}", line))
                .ToList();
            string body = ForeignResultFrom(axiom, $"{fnName}({string.Join(", ", marshaled)})");
            var inner = new List<string>(_preEmits);
            _preEmits.Clear();
            _preEmits.AddRange(savedPre);

            var decls = new[] { "void* cufet_env" }
                .Concat(axiom.Parameters.Select((p, i) => $"{EmitCType(p.Type)} p{i}"));
            var fn = new System.Text.StringBuilder();
            fn.AppendLine($"static {EmitCType(axiom.ReturnType)} {thunk}({string.Join(", ", decls)}) {{");
            fn.AppendLine("    (void)cufet_env;");
            foreach (var statement in inner) fn.AppendLine("    " + statement);
            fn.AppendLine($"    return {body};");
            fn.AppendLine("}");
            _axiomFns.Append(fn);
        }

        return $"({cfn}){{ .fn = {thunk}, .env = NULL }}";
    }

    private string EmitAxiomCall(AxiomLiteral axiom, IReadOnlyList<IExpression>? args, int line)
    {
        string fnName = EnsureAxiomWrapper(axiom);

        // ★ Marshaled per parameter, from the CUFET type the checker put on the declaration —
        // the writer names no C type anywhere, and this is the only place one is chosen.
        var marshaled = axiom.Parameters
            .Select((p, i) => ForeignArgumentFrom(p.Type, EmitExpr(args![i]), line))
            .ToList();
        return ForeignResultFrom(axiom, $"{fnName}({string.Join(", ", marshaled)})");
    }

    /// <summary>The wrapper function for this axiom, emitted once and named.</summary>
    /// <remarks>
    /// ★★ The wrapper text comes from ForeignC, so this is byte-for-byte the function the
    /// interpreter's shim compiles. Splicing, the guard and the call all happen once, in one place,
    /// for both backends.
    ///
    /// ★ Keyed on IDENTITY, not on the name: two names for the same source are one wrapper, and the
    /// same source written twice is one wrapper too.
    /// </remarks>
    private string EnsureAxiomWrapper(AxiomLiteral axiom)
    {
        string language = axiom.Language ?? "foreign";
        string key = ForeignC.Identity(language, axiom.Source, axiom.Parameters);
        if (_axiomFnNames.TryGetValue(key, out var existing)) return existing;

        string fnName = ForeignC.FunctionName(language, axiom.Source, axiom.Parameters);
        _axiomFnNames[key] = fnName;
        _axiomFns.Append(ForeignC.Wrapper(fnName, "static ", language, axiom.Source,
                                          axiom.Parameters, axiom.ReturnType!));
        return fnName;
    }

    /// <summary>What comes back from a wrapper, as the Cufet value the declaration promised.</summary>
    /// <remarks>
    /// ⚠ Takes the call as C TEXT rather than as an AST node, because it is used from two places
    /// that have nothing else in common: a direct call, where the arguments are expressions, and an
    /// axiom-value thunk, where they are that thunk's own C parameters. Writing the conversion
    /// twice is how the two would come to disagree about what a `voidable text` costs.
    /// </remarks>
    private string ForeignResultFrom(AxiomLiteral axiom, string call) => axiom.ReturnType switch
    {
        NumberType => $"cufet_dec_from_foreign({call})",
        FactType   => call,                       // already the 1/0 a Cufet fact is in C
        VoidableType { Inner: NumberType } => EmitForeignReal(call),
        VoidableType { Inner: AddressType } => EmitForeignAddress(call, axiom.ReleaseAxiom),
        _          => EmitForeignText(call),      // voidable text — copied out of C's memory
    };

    /// <summary>`the text at &lt;address&gt;` — copied into the arena, as a `voidable text`.</summary>
    /// <remarks>
    /// ★ The SAME arena copy an axiom's `voidable text` result gets, and for the same reason: the
    /// bytes belong to C, which may free or overwrite them whenever it likes. What differs is only
    /// where the pointer came from — a result there, an address the program was holding here.
    ///
    /// ⚠ Reading through a VOID address is void, not a crash. A voidable address carries its own
    /// `has`; one narrowed out of its voidable is the bare pointer, and that is the only difference
    /// between the two branches below.
    ///
    /// ⚠ The address expression is emitted ONCE, into a local. Written inline it would appear twice
    /// in the voidable branch — and `the text at (cast copy-of on ("x"))` would then allocate twice
    /// and read the second one, which is a leak and a different answer.
    /// </remarks>
    private string EmitForeignTextAt(ForeignTextAt read)
    {
        var addressType = TypeOf(read.Address);
        string cvd = RegisterVoidableStruct(new VoidableType(TText));
        int id = _freshId++;
        string held = $"cf_th{id}";
        _preEmits.Add($"{EmitCType(addressType)} {held} = {EmitExpr(read.Address)};");
        string raw = addressType is VoidableType
            ? $"{held}.has ? (const char*){held}.val : (const char*)0"
            : $"(const char*){held}";
        _preEmits.Add($"const char* cf_ta{id} = {raw};");
        _preEmits.Add($"const char* cf_tc{id} = cf_ta{id} ? cufet_arena_str_at(cufet_arena_top, cf_ta{id}) : (const char*)0;");
        return $"(cf_tc{id} ? ({cvd}){{ .has = 1, .val = cf_tc{id} }} : ({cvd}){{ .has = 0 }})";
    }

    /// <summary>A pointer from foreign source, as the `voidable address` the declaration asked for.</summary>
    /// <remarks>
    /// ★ NOT copied, unlike a text — the pointer IS the value. Nothing is read through it here or
    /// anywhere else without the writer saying so, which is the whole of what makes it inert.
    ///
    /// ★ NULL becomes void, the same as every other absence crossing this boundary: `fopen`,
    /// `malloc`, `getenv` and `opendir` all report failure that way, so every way C can fail lands
    /// in the mechanism the language already has.
    /// </remarks>
    private string EmitForeignAddress(string call, AxiomLiteral? release)
    {
        string cvd = RegisterVoidableStruct(new VoidableType(AddressType.Instance));
        int id = _freshId++;
        _preEmits.Add($"void* cf_fa{id} = {call};");

        // ★★ `and free it with <name>` is registered HERE, at the acquisition, and that is the
        // whole of what makes it work. It used to be registered against the `Define` that caught
        // the result, which anchored a property of the AXIOM to a property of the CALL SITE — and
        // three things fell out of that:
        //
        //   1. An acquisition nobody named leaked. `Cast copy-of on ("x").` called strdup and
        //      registered nothing, as did one used inline in a condition. Measured in emitted C.
        //   2. An axiom with a release clause could not be passed around, because a call reached
        //      through a value has no `Define` to hang the registration on.
        //   3. It was the more dangerous half of the trade it claimed to be making. Registering
        //      per BINDING is what risks a double free, since names multiply and can reach one
        //      pointer; registering per ACQUISITION happens exactly once per malloc by
        //      construction. The old comment had this backwards.
        //
        // ⚠ The RAW pointer is registered, not the `voidable address` struct around it, and a NULL
        // one is not registered at all — `closedir(NULL)` is undefined, and "C had nothing to give"
        // is not a thing to free.
        //
        // ★ The registry is a thread-local stack pushed at whatever point this runs, so a call
        // inside an axiom-value thunk pushes onto the CALLER's block exactly as a direct call does.
        // That is why the value case needed no separate machinery.
        if (release is { } freeIt)
            _preEmits.Add($"if (cf_fa{id}) cufet_reg_unmaker(cf_fa{id}, {EmitReleaseThunk(freeIt)});");

        return $"(cf_fa{id} ? ({cvd}){{ .has = 1, .val = cf_fa{id} }} : ({cvd}){{ .has = 0 }})";
    }

    /// <summary>A `double` from foreign source, as the `voidable number` the declaration asked for.</summary>
    /// <remarks>
    /// ★ Nothing is converted here. The shared C did the whole base-2-to-base-10 conversion and
    /// handed back the three numbers a decimal is made of, so this assembles them with the same
    /// `cufet_dec_lit` a decimal literal uses — the interpreter assembles the identical three.
    ///
    /// ★ `ok` is 0 for NaN, an infinity, or a magnitude no decimal can hold, and all three become
    /// void. That follows `math`'s partial functions rather than inventing a rule: `square-root of
    /// (-4)` is void today, and so is `log of (0)`.
    /// </remarks>
    private string EmitForeignReal(string call)
    {
        string cvd = RegisterVoidableStruct(new VoidableType(TNumber));
        int id = _freshId++;
        _preEmits.Add($"{ForeignC.RealResultCType} cf_fr{id} = {call};");
        return $"(cf_fr{id}.ok ? ({cvd}){{ .has = 1, .val = cufet_dec_lit(cf_fr{id}.hi, cf_fr{id}.lo, "
             + $"cf_fr{id}.scale, cf_fr{id}.sign) }} : ({cvd}){{ .has = 0 }})";
    }

    /// <summary>A `char*` from foreign source, as a `voidable text` that owns its own bytes.</summary>
    /// <remarks>
    /// ★ COPIED into the arena, never aliased. The bytes belong to C: `strerror` hands back a
    /// static buffer the next call overwrites, and anything malloc'd is freed the moment its
    /// owner says so. A Cufet text that pointed at either would change under the program.
    ///
    /// ★ NULL becomes void, which is the whole reason the result type is `voidable text`. It is C's
    /// universal "nothing to give", and it lands in the mechanism the language already has.
    /// </remarks>
    private string EmitForeignText(string call)
    {
        string cvd = RegisterVoidableStruct(new VoidableType(TText));
        int id = _freshId++;
        _preEmits.Add($"const char* cf_fx{id} = cufet_arena_str_at(cufet_arena_top, {call});");
        return $"(cf_fx{id} ? ({cvd}){{ .has = 1, .val = cf_fx{id} }} : ({cvd}){{ .has = 0 }})";
    }

    /// <summary>One Cufet value, as the C parameter the wrapper declared.</summary>
    /// <remarks>
    /// ⚠ `number` is a decimal and C wants an integer, so it is RANGE-CHECKED rather than
    /// truncated: a fractional or oversized argument raises where it is passed, in the same class
    /// as a divide by zero, instead of arriving in C as something else entirely.
    /// </remarks>
    /// <summary>One value on its way into C, from the C text that produces it.</summary>
    /// <remarks>
    /// ⚠ Text in, not an AST node — for the same reason ForeignResultFrom takes text. A direct call
    /// marshals an expression; an axiom-value thunk marshals its own C parameter, which no
    /// expression names.
    /// </remarks>
    private static string ForeignArgumentFrom(CufetType type, string value, int line) => type switch
    {
        NumberType => $"cufet_foreign_ll({value}, {line})",
        FactType   => $"({value} ? 1 : 0)",
        TextType   => value,
        // Straight back the way it came, with nothing to check: Cufet never made this value, so
        // the only thing it can be is a pointer C handed over.
        AddressType => value,
        _          => throw new TypeException(
                          $"That doesn't work: a {FormatTypeName(type)} cannot be handed to foreign source yet."),
    };

    private CufetType TypeOf(IExpression expr) => NoStashes(TypeOfRaw(expr));

    // The re-derivation itself. The program already type-checked, so this is a straightforward
    // walk (no error handling) used to pick C declaration types, print helpers, comparison
    // strategy, and to discover record shapes. Call TypeOf, never this.
    private CufetType TypeOfRaw(IExpression expr) => expr switch
    {
        NumberLiteral         => TNumber,
        BitsLiteral           => TBits,
        BitsShift             => TBits,
        BitsConvert           => TBits,
        BooleanLiteral        => TFact,
        StringLiteral         => TText,
        // Foreign source, tagged by the checker. It has no C representation — nothing stores an
        // axiom — but the var-type prepass asks for the type of every `Define`d value.
        AxiomLiteral { ReturnType: null } source => TText,   // source as a value is its text
        AxiomLiteral axiom    => new AxiomType(axiom.Language ?? "", axiom.ReturnType,
                                               [.. axiom.Parameters.Select(p => p.Type)]),
        RangeExpression       => new SeriesType(TNumber),
        SeriesLiteral sl      => new SeriesType(SeriesElementType(sl)),
        SeriesLength          => TNumber,
        SeriesAccess sa       => SeriesAccessType(sa),
        // 'not' over a bit pattern gives a bit pattern back, same width; over a fact, a fact.
        UnaryExpression u     => u.Op != TokenType.Not ? TNumber
                               : TypeOf(u.Operand) is BitsType ? TBits : TFact,
        // A matrix binary op's VALUE type is matrix (the raw `matrix or failure` is seen only by
        // FallibleReturnType — same unwrap convention as fallible calls).
        // An overloaded operator's VALUE type is the overload's declared return — which may be ANY
        // type, not the operand type (a `vec2 * vec2` dot product returns a number). A fallible
        // overload unwraps to its success type, the same convention as a fallible call.
        BinaryExpression b    => IsMatrixOp(b) || IsMatrixScale(b) ? MatrixType.Instance
                               : OverloadFor(b) is { } ov ? OverloadValueType(ov, b.Op)
                               // A gate over bit patterns yields a bit pattern; over facts, a
                               // fact. Checked before the arithmetic/comparison split, which
                               // would otherwise call every non-arithmetic result a fact.
                               : b.Op is TokenType.And or TokenType.Or or TokenType.Xor
                                 && TypeOf(b.Left) is BitsType ? TBits
                               // Arithmetic over bit patterns stays bits; the ordering and
                               // equality operators still yield a fact, as for any type.
                               : IsArithmeticOp(b.Op) && TypeOf(b.Left) is BitsType ? TBits
                               : IsArithmeticOp(b.Op) ? TNumber : TFact,
        MatrixLiteral         => MatrixType.Instance,
        ChaseLiteral          => ChaseType.Instance,
        MatrixSized           => MatrixType.Instance,
        MatrixAccess          => TNumber,
        VariableReference vr  => vr.Name == "output" ? new WritableStreamType(TText)  // `the output` = stdout
                               : vr.Name == "input" ? new ReadableStreamType(TText)   // `the input` = stdin
                               : NarrowedRead(vr) is { } nt ? nt.Type
                               : _closureSelf is { } cs && vr.Name == cs.Name ? cs.Type   // recursive self-reference
                               : _varTypes.TryGetValue(vr.Name, out var t) ? t
                               : _funcTypes.TryGetValue(vr.Name, out var ftv) ? ftv   // a bare named function used as a value
                               // ★ A module NAMED but not pulled in this file. A module's methods run
                               // inside the block that pulled the module, so they inherit what THAT
                               // block pulled — the checker allows the debt and settles it at the pull.
                               // Without this the name fell through to `number` and reading a member
                               // off it blamed the member, which is exactly what the fallback's own
                               // note warns a scoping mistake looks like.
                               : DeferredModuleType(vr.Name) is { } deferred ? deferred
                               : TNumber,
        CastExpression c      => CastReturnType(c),
        LambdaLiteral lam     => LambdaFunctionType(lam),
        RecordLiteral rl      => new RecordType(
                                     rl.PositionalFields.Select(TypeOf).ToList(),
                                     rl.NamedFields.Select(f => (f.Name, TypeOf(f.Value))).ToList()),
        // `the width of <bits>` — a property of a type that has no fields, so it can never
        // shadow a real one. See TypeChecker.Records for why this is not a keyword.
        BitsAtWidth           => TBits,
        RecordNamedAccess { FieldName: "width" } bw when TypeOf(bw.Record) is BitsType => TNumber,
        // `the length of <text>` / `the size of <map>` — named access resolved by the target's
        // type, the same way `width` above and `rows` in EmitMemberAccess are.
        RecordNamedAccess { FieldName: "length" } tl when TypeOf(tl.Record) is TextType => TNumber,
        RecordNamedAccess { FieldName: "size" } ms when TypeOf(ms.Record) is MapType => TNumber,
        RecordNamedAccess rna => FieldType(TypeOf(rna.Record), rna.FieldName),
        ObjectLiteral ol      => ObjType(ol.ResolvedTypeName ?? ol.TypeName),
        PossessiveAccess pa   => pa.Target is VariableReference bvr && _bookAliases.TryGetValue(bvr.Name, out var bn)
                                     ? (CufetLayerGetter(bn, pa.Member)?.ReturnType       // layer getter (math's pi)
                                        ?? BookConstantType(bn, pa.Member))               // native constant
                                     : FieldType(TypeOf(pa.Target), pa.Member),
        VoidLiteral           => TVoid,
        ButVoidDefault bvd    => TypeOf(bvd.Voidable) is VoidableType vt ? vt.Inner : TypeOf(bvd.Default),
        ConditionalExpression ce => ConditionalType(ce),
        SetLiteral sl4        => new SetType(sl4.ElementType!),
        SetHasMember          => TFact,
        MapLiteral ml         => MapLiteralType(ml),
        // Lookup flatten: on a voidable-valued map the entry IS already voidable — never nest.
        MapLookup mlk         => MapValueType(mlk.Map) is VoidableType vvt ? vvt : new VoidableType(MapValueType(mlk.Map)),
        MapHasKey             => TFact,
        MapHasEntry           => TFact,
        FailureLiteral        => TFailMarker,
        // The operand's raw `T or failure` type comes from FallibleReturnType (TypeOf already
        // unwraps a fallible expr to its inner T, so `TypeOf(...) is FailureType` would never hit).
        FailureFallback ff    => FallibleReturnType(ff.Fallible) is { } ft ? ft.Inner : TypeOf(ff.Default),
        FailurePropagate fp   => FallibleReturnType(fp.Fallible) is { } ft2 ? ft2.Inner : TypeOf(fp.Fallible),
        TextJoin or TextConvert or TextSubstringRange or TextSubstringEdge
            or TextReplace or TextCase or TextTrim => TText,
        TextSplit             => new SeriesType(TText),
        // From bits this is total — 64 bits always fits a 96-bit mantissa — so it is a plain
        // number. From text it may simply not be one, hence the voidable.
        NumberConvert nvc when TypeOf(nvc.Value) is BitsType => TNumber,
        NumberConvert or TextFind => new VoidableType(TNumber),
        ForeignTextAt         => new VoidableType(TText),
        TextContains          => TFact,
        TextAffixTest         => TFact,
        CharacterTest         => TFact,
        CodePointOf           => TNumber,
        // A file read is fallible; its post-check VALUE type is the inner success type (the
        // raw `T or failure` is only seen by FallibleReturnType, for Try / but-on-failure / propagate).
        FileReadExpression fr => FileReadSuccessType(fr),
        PathCheckExpression   => TFact,
        // Stream reads (infallible): read a line → voidable text (void at EOF); read all → text;
        // read all lines → series of text.
        ReadExpression re     => re.Form switch
        {
            ReadForm.Line     => new VoidableType(TText),
            ReadForm.AllLines => new SeriesType(TText),
            _                 => TText,
        },
        // run / subprocess pipe are fallible; post-check VALUE type is the run-result record.
        RunExpression or PipeExpression => RunResultRecordType,
        ChannelCreation cc    => new ChannelType(cc.ElementType),
        DeliveryExpression de => new VoidableType((TypeOf(de.Channel) as ChannelType)?.ElementType ?? TNumber),
        InterruptRequestedExpression => TFact,                // `an interrupt is requested` → fact
        // A named task's awaited result — inner success type (raw `T or failure` is seen only by
        // FallibleReturnType, for Try / but-on-failure / propagate), exactly like a fallible call.
        AwaitedResultExpression are => AwaitedResultInnerType(are),
        SortExpression sort   => TypeOf(sort.Series),           // sorted is element-type-preserving
        SeriesReverse rev     => TypeOf(rev.Series),
        RandomNumber          => TNumber,
        RandomGuess           => TFact,
        RandomItem ri         => new VoidableType(((SeriesType)TypeOf(ri.Series)).ElementType),   // void on empty
        RandomlyShuffled rs   => TypeOf(rs.Series),             // element-type-preserving, like sorted
        EnvironmentVariableExpression => new VoidableType(TText),   // void when unset
        ProgramArgumentsExpression    => new SeriesType(TText),     // never voidable — none is EMPTY
        CurrentDirectoryExpression    => new VoidableType(TText),   // void when there is none to report
        IsTypeCheck           => TFact,
        // `unbury s` is `cast s on ()`, and a stash lowers to a closure — so its type is simply
        // what that closure gives back, which is already `voidable T`.
        UnburyExpression ub   => TypeOf(ub.Stash) is FunctionType uf
            ? uf.ReturnType!
            : throw new CompilerException(
                  $"'unbury' on line {ub.Line} was given something that is not a stash."),
        // A directory listing is fallible; its post-check VALUE type is series of text (raw
        // `series of text or failure` is seen only by FallibleReturnType — the file-read convention).
        DirectoryContentsExpression => new SeriesType(TText),
        _ => throw new CompilerException(
                 $"'{NodeName(expr)}' expressions are not yet supported by the compiler.")
    };

    // A book member's declared type, for TypeOf on a `<book>'s <member> of (...)` cast. No
    // bundled book has a native member left — both are written in Cufet, and a call to one of
    // their members types as ordinary method dispatch long before this is reached. What remains
    // here is the answer for a member that exists in no layer, which the emitter then refuses.
    // ⚠ `TNumber` is a FALLBACK, not an answer — it is what a member nobody taught this about
    // becomes, and it used to be the only arm. A native member whose return type is not a number
    // and is not listed here does not fail cleanly: it crashes the compiler downstream, where
    // something casts the inferred type and finds a NumberType. `blueprints's checksum` did exactly
    // that before this arm existed.
    private CufetType BookMemberReturnType(string bookName, string member, IReadOnlyList<IExpression> args) =>
        bookName.Equals("blueprints", StringComparison.OrdinalIgnoreCase)
        && member.Equals("checksum", StringComparison.OrdinalIgnoreCase)
            ? new VoidableType(CufetType.Bits)
            : TNumber;

    private static CufetType BookConstantType(string bookName, string member) => TNumber;   // math pi / e

    private CufetType MapLiteralType(MapLiteral ml) =>
        ml.KeyType != null && ml.ValueType != null
            ? new MapType(ml.KeyType, ml.ValueType)
            : new MapType(TypeOf(ml.Pairs[0].Key), TypeOf(ml.Pairs[0].Value));

    private CufetType MapValueType(IExpression mapExpr) =>
        TypeOf(mapExpr) is MapType mt ? mt.ValueType
            : throw new CompilerException("map operation on a non-map value.");

    // A key is converted to the map's key type, as a value is to its value type — a plain `1` into
    // a map keyed by `(number or text)` is that union's number case.
    private CufetType MapKeyType(IExpression mapExpr) =>
        TypeOf(mapExpr) is MapType mt ? mt.KeyType
            : throw new CompilerException("map operation on a non-map value.");

    // Minimal nominal ObjectType (fields looked up from _objectDefs by name when needed).
    private static CufetType ObjType(string name) =>
        new ObjectType(name, Array.Empty<CufetType>(), Array.Empty<(string, CufetType)>(),
                       Array.Empty<(string, FunctionType)>());

    private CufetType SeriesElementType(SeriesLiteral sl) =>
        sl.Annotation ?? (sl.Elements.Count > 0 ? TypeOf(sl.Elements[0]) : TNumber);

    private CufetType SeriesAccessType(SeriesAccess sa)
    {
        var tt = TypeOf(sa.Target);
        if (tt is SeriesType st) return st.ElementType;
        // A character is a one-character text — the language has no separate character type.
        if (tt is ChaseType) return CufetType.Text;
        if (tt is RecordType or ObjectType && sa.Index is not NumberLiteral) return JoinedType(PositionsOf(tt));
        if (tt is RecordType rt) return rt.PositionalTypes[LiteralIndex(sa.Index) - 1];
        if (tt is ObjectType ot) return _objectDefs[ot.Name].PositionalTypes[ObjectPositionalIndex(ot.Name, sa.Index)];
        throw new CompilerException("positional access on this type is not yet supported by the compiler.");
    }

    private CufetType CastReturnType(CastExpression c)
    {
        // A fallible call's VALUE (after the call-site failure check) is the inner success T;
        // the raw `T or failure` type is only seen by but-on-failure / propagate / a Try.
        var rt = RawCastReturnType(c);
        return rt is FailureType ft ? ft.Inner : rt;
    }

    private CufetType RawCastReturnType(CastExpression c)
    {
        // ★ An axiom's result is declared where the axiom is WRITTEN, and the checker has already
        // refused one that never said — see ForeignC for what may cross back.
        if (c.Keeps) return TText;   // filled source is its text
        if (c.RunsAxiom is { } ax) return ax.ReturnType!;
        // Reached through a value: the WRITTEN type is the only thing that says what comes back.
        if (c.RunsAxiomValue && TypeOf(c.Function) is AxiomType held) return held.ReturnType!;

        // The filling decides the return type — `first-two of text` gives back a series of text.
        if (CalledFunction(c.Function, c.ResolvedFunctionName, c.Line, c.Column) is VariableReference vr)
        {
            if (_closureSelf is { } self && vr.Name == self.Name)                          // recursive self-call
                return self.Type.ReturnType ?? TNumber;
            if (_varTypes.TryGetValue(vr.Name, out var vvt) && vvt is FunctionType vft)     // function-valued variable
                return vft.ReturnType ?? TNumber;
            if (_funcReturnTypes.TryGetValue(vr.Name, out var rt)) return rt ?? TNumber;   // free function
            if (c.Args.Count > 0 && TypeOf(c.Args[0]) is ObjectType ot)                    // method dispatch
                return MethodReturnType(ot.Name, vr.Name);
        }
        if (c.Function is PossessiveAccess bpa && bpa.Target is VariableReference bref
            && _bookAliases.TryGetValue(bref.Name, out var bookName))                      // book member call
        {
            // The book's Cufet layer answers first, by the RESOLVED (filled) member name — and
            // directly by owner name, because inside a Bind hoisted out of a pull body the pulled
            // binding has no _varTypes entry for the object branch below to type the target with.
            if (CalledFunction(c.Function, c.ResolvedFunctionName, c.Line, c.Column)
                    is PossessiveAccess lpa && CufetLayerHasMethod(bookName, lpa.Member))
                return MethodReturnType(bookName, lpa.Member);
            return BookMemberReturnType(bookName, bpa.Member, c.Args);
        }
        // ⚠ The RESOLVED member, not the written one — a filled-in method is a member under its
        // filling (`unique of number`), and the template's name is a member of nothing.
        if (CalledFunction(c.Function, c.ResolvedFunctionName, c.Line, c.Column) is PossessiveAccess pa
            && TypeOf(pa.Target) is ObjectType pot)
            return MethodReturnType(pot.Name, pa.Member);
        // Fallback: any other expression that yields a function value (function-valued call). Kept
        // LAST so a possessive method call (racer's age-in) resolves as a method, not a field access.
        if (TypeOf(c.Function) is FunctionType cft) return cft.ReturnType ?? TNumber;
        return TNumber;
    }

    // A call written as a statement, seen as the expression it is — so the one path that knows how
    // a fallible call reaches its Try serves both spellings.
    private static CastExpression AsCastExpression(CastStatement cs) =>
        new(cs.Function, cs.Args, cs.Line, cs.Column) { ResolvedFunctionName = cs.ResolvedFunctionName };

    // If `expr` is a fallible operation (a call to a fallible fn/method, or a fallible I/O op),
    // its `T or failure` return type; else null. Fallible I/O composes with Try / but-on-failure /
    // propagate through exactly the same machinery as a fallible call.
    private FailureType? FallibleReturnType(IExpression expr) => expr switch
    {
        CastExpression c when RawCastReturnType(c) is FailureType ft => ft,
        FileReadExpression fr => new FailureType(FileReadSuccessType(fr)),
        RunExpression or PipeExpression => new FailureType(RunResultRecordType),
        AwaitedResultExpression are when AwaitedRawResultType(are) is FailureType aft => aft,
        BinaryExpression b when IsMatrixOp(b) => new FailureType(MatrixType.Instance),
        // A fallible operator overload — same shape as a matrix op, so Try / `but on failure` /
        // `or pass the failure off` all route through the existing machinery unchanged.
        BinaryExpression b when OverloadFor(b) is { } ov
                             && OverloadReturnType(ov.LeftTypeName, ov.RightTypeName, b.Op) is FailureType oft => oft,
        DirectoryContentsExpression => new FailureType(new SeriesType(TText)),
        _ => null,
    };

    // A named task's declared/inferred result type as tracked at its spawn (raw — keeps FailureType).
    private CufetType AwaitedRawResultType(AwaitedResultExpression are) =>
        are.Task is VariableReference vr && _taskInfos.TryGetValue(vr.Name, out var info)
            ? info.ResultType ?? TNumber
            : TNumber;

    // The awaited result's post-check VALUE type — inner success T when the task is fallible.
    private CufetType AwaitedResultInnerType(AwaitedResultExpression are) =>
        AwaitedRawResultType(are) is FailureType ft ? ft.Inner : AwaitedRawResultType(are);

    private CufetType FileReadSuccessType(FileReadExpression fr) =>
        fr.Form == FileReadForm.AllLines ? new SeriesType(TText) : TText;

    // The `run`/pipe success record — (errors: text, exit-code: number, output: text), named fields
    // alphabetical, matching the interpreter's RunResultType exactly. A launch failure is the `or
    // failure`; a command that runs and exits nonzero is a SUCCESS record with that exit-code.
    // ⚠⚠ Builds its own types rather than reading TText/TNumber, and that is not style. A static
    // field initializer referencing another static field of the same PARTIAL class depends on the
    // order the compiler was handed the files — so after the split this one could have been
    // initialized before the fields it read, capturing nulls into a record every `run` uses. The
    // compiler warned (CS8619) and only a CLEAN build showed it; incremental builds skip the file.
    private static readonly RecordType RunResultRecordType = new RecordType(
        Array.Empty<CufetType>(),
        new (string, CufetType)[]
        {
            ("errors", new TextType()), ("exit-code", new NumberType()), ("output", new TextType()),
        });

    private CufetType MethodReturnType(string objName, string methodName)
    {
        var (owner, _) = ResolveMethodLevel(objName, methodName);
        return _objectDefs[owner].Methods.First(m => m.Name == methodName).ReturnType ?? TNumber;
    }

    // Finds which level of the embed chain owns a method, and the C access suffix (a chain of
    // .cv_<embed>) to reach the receiver object at that level.
    private (string ObjName, string Suffix) ResolveMethodLevel(string objName, string method)
    {
        var def = _objectDefs[objName];
        if (def.Methods.Any(m => m.Name == method)) return (objName, "");
        if (def.EmbeddedTypeName != null)
        {
            var (owner, suffix) = ResolveMethodLevel(def.EmbeddedTypeName, method);
            return (owner, $".{MangleName(def.EmbeddedTypeName)}{suffix}");
        }
        throw new CompilerException($"'{objName}' has no method '{method}'.");
    }

    /// <summary>
    /// The type of a MODULE named where it was not pulled, or null when the name is not one.
    /// </summary>
    /// <remarks>
    /// ⚠ A rule the interpreter implemented and the compiler did not — a documented language
    /// behavior with one back end. Nothing in the corpus met it, because every module that uses
    /// `math` today pulls it in its own file, and ModulePullTests covers the rule thoroughly on the
    /// interpreter alone. Found 2026-08-31 by a two-file example whose module rounds with `math`.
    /// </remarks>
    private CufetType? DeferredModuleType(string name) =>
        _objectDefs.TryGetValue(name, out var def)
        && TypeChecker.IsModuleConformer(def.ConformedInterfaces)
            ? ObjType(def.Name)
            : null;

    private CufetType FieldType(CufetType t, string fieldName)
    {
        // the message of the failure → text; the category of the failure → voidable text.
        if (t is FailureMarkerType) return fieldName == "message" ? TText : new VoidableType(TText);
        // the message of the exception → text (ExceptionValue exposes only Message).
        if (t is ExceptionMarkerType) return TText;
        if (t is MappingType mp) return fieldName == "key" ? mp.KeyType : mp.ValueType;   // the key/value of pair
        if (t is MatrixType) return TNumber;   // the rows/columns of m — counts, via named access
        if (t is RecordType rt) return rt.NamedFields.First(f => f.Name == fieldName).Type;
        if (t is ObjectType ot) return ObjectMemberType(ot.Name, fieldName);
        // ⚠ Honest about WHOSE fault it is. This used to say "field access on 'number' is not yet
        // supported by the compiler", which read as a missing feature and blamed the compiler —
        // and the commonest way to reach it was a scoping mistake, where an unresolved name fell
        // back to `number` and then had a member read off it. Nothing here is unimplemented: a
        // number has no fields, and saying so points at the program.
        throw new CompilerException($"'{fieldName}' can't be read from a {FormatTypeName(t)} — it has no such member.");
    }

    // Static type of an object member, walking the embed chain (getter → own field →
    // embed handle → promoted field).
    private CufetType ObjectMemberType(string objName, string member)
    {
        var def = _objectDefs[objName];
        if (GetterFor(objName, member) is { } g) return g.ReturnType;
        var nf = def.NamedFields.FirstOrDefault(f => f.FieldName == member);
        if (nf.FieldName == member) return nf.FieldType;
        if (def.EmbeddedTypeName == member) return ObjType(member);   // embed handle → embedded object
        if (def.EmbeddedTypeName != null) return ObjectMemberType(def.EmbeddedTypeName, member);
        throw new CompilerException($"'{objName}' has no member '{member}'.");
    }

    // 0-based positional index for an object, guarding the named-field case (which the
    // interpreter rejects too — a named-field object has no positional slots).
    private int ObjectPositionalIndex(string objName, IExpression? index)
    {
        int i = LiteralIndex(index);
        var pos = _objectDefs[objName].PositionalTypes;
        if (i < 1 || i > pos.Count)
            throw new CompilerException($"'{objName}' has no positional field {i} — access named-field objects by name (the <field> of ...).");
        return i - 1;
    }

    private IReadOnlyList<CufetType> PositionsOf(CufetType recordOrObject) => recordOrObject is RecordType rt
        ? rt.PositionalTypes
        : _objectDefs[((ObjectType)recordOrObject).Name].PositionalTypes;

    // ★ A position chosen at run time (ruled 2026-11-29): a switch over it, one arm per position, each
    // the access written with that position as a number — so every arm is the field access that
    // already compiles. An arm READS as the joined type of every position (EmitAsType widens it); a
    // WRITE stores into that position's own type, which the checker proved the value fits.
    // Out of range is the interpreter's fault, word for word.
    private string PositionSwitch(IExpression? index, CufetType recordOrObject, int line,
                                  Func<int, string> arm, string? resultC)
    {
        int count = PositionsOf(recordOrObject).Count;
        int id = _freshId++;
        string at = $"cf_pos{id}", made = $"cf_posv{id}";
        string fault = recordOrObject is ObjectType ot
            ? $"cufet_raise(cufet_msgf(\"Object '{ot.Name}' has no positional field at position %lld (line {line}).\", {at}));"
            : $"cufet_raise(cufet_msgf(\"This record has {count} positional field(s); there is no position %lld (line {line}).\", {at}));";
        var arms = new StringBuilder();
        for (int i = 1; i <= count; i++)
            arms.Append(resultC == null ? $"case {i}: {arm(i)}; break; " : $"case {i}: {made} = {arm(i)}; break; ");
        string head = $"long long {at} = cufet_to_int({EmitExpr(index!)}); ";
        return resultC == null
            ? $"{{ {head}switch ({at}) {{ {arms}default: {fault} }} }}"
            : $"({{ {head}{resultC} {made}; switch ({at}) {{ {arms}default: {fault} memset(&{made}, 0, sizeof {made}); }} {made}; }})";
    }

    // A compile-time positional index from an ordinal literal (the first → 1, ...).
    private static int LiteralIndex(IExpression? index) =>
        index is NumberLiteral n ? (int)n.Value
            : throw new CompilerException("positional record access needs a constant index (the first/second/... of).");

    private static bool IsArithmeticOp(TokenType op) =>
        op is TokenType.Plus or TokenType.Minus or TokenType.Star or TokenType.Slash or TokenType.Percent;

    // Emits the C signature of a top-level function. Reference-type params/returns are
    // now supported: records/objects pass by value (value semantics fall out of C struct
    // copy), text as const char*, series as an arena pointer (its region is the caller's).
    private string EmitFunctionSignature(BindStatement bind)
    {
        if (bind.UntoType != null)
            throw new CompilerException($"Object methods declared with 'unto' are not yet supported by the compiler.");
        // Named constructors are ordinary functions here — bind.ReturnType is the object
        // type (or a FailureType for 'or failure', which EmitCType defers cleanly).
        var paramsStr = string.Join(", ", bind.Parameters.Select(p => $"{EmitCType(p.Type)} {MangleName(p.Name)}"));
        return $"{EmitCType(bind.ReturnType)} {MangleName(bind.Name)}({paramsStr})";
    }

    // Same signature, but with an explicit already-mangled C name (interface specializations, whose
    // name carries the concrete conformer suffix).
    private string EmitSpecFunctionSignature(BindStatement bind, string cName)
    {
        var paramsStr = string.Join(", ", bind.Parameters.Select(p => $"{EmitCType(p.Type)} {MangleName(p.Name)}"));
        return $"{EmitCType(bind.ReturnType)} {cName}({paramsStr})";
    }

    // Folds 'Bind <ret> to <name> unto <type> ...' methods into their target object's
    // method list — an unto method is identical to a nested one, only its declaration
    // site differs, so once merged the normal method emission + dispatch handle it.
    // Every `unto` declaration anywhere, merged into its target object.
    //
    // Generic walk: the hand-written version had no PullStatement arm, so a method declared with
    // `unto` inside `Pull a book on ... Done.` was silently dropped — the object compiled without
    // it and the call site failed to resolve. Same omission as its two sibling collectors.
    private void MergeUntoMethods(IEnumerable<IStatement> stmts) =>
        AstSearch.Visit(stmts, n =>
        {
            switch (n)
            {
                case BindStatement { UntoType: { } t } b:
                    _objectDefs[t] = UntoTargetDef(t, "methods") with { Methods = UntoTargetDef(t, "methods").Methods.Append(b).ToList() };
                    break;
                case GetterDeclaration { UntoType: { } t } g:
                    _objectDefs[t] = UntoTargetDef(t, "getters") with { Getters = UntoTargetDef(t, "getters").Getters.Append(g).ToList() };
                    break;
                case SetterDeclaration { UntoType: { } t } s:
                    _objectDefs[t] = UntoTargetDef(t, "setters") with { Setters = UntoTargetDef(t, "setters").Setters.Append(s).ToList() };
                    break;
            }
        });
    private ObjectDefinition UntoTargetDef(string target, string kind) =>
        _objectDefs.TryGetValue(target, out var def) ? def
            : throw new CompilerException($"'unto {target}': {kind} on '{target}' are not yet supported by the compiler (not a plain object type).");

    /// <summary>A `void or failure` body that reaches its end has succeeded, and says so.</summary>
    /// <remarks>
    /// ⚠ C would otherwise fall off the end of a function returning a struct — undefined, and on gcc
    /// whatever happened to be in the return register. Emitted as an ordinary bare `Return.` so the
    /// regions the body opened are unwound exactly as an early return would unwind them.
    /// </remarks>
    private void EmitFallOffSuccess(StringBuilder sb, string indent)
    {
        if (FailureType.IsVoidOrFailure(_currentReturnType))
            EmitStatement(sb, new ReturnStatement(null, 0, 0), indent);
    }

    private void EmitBind(StringBuilder sb, BindStatement bind, string? cName = null)
    {
        // Save and restore _varTypes so function-local names don't pollute
        // the outer scope's type map (and vice versa).
        var saved = new Dictionary<string, CufetType>(_varTypes);
        var savedRet = _currentReturnType;
        var savedExcOpen = _excOpen; _excOpen = 0;   // exc handlers never span function frames
        // When this function is a pipe stage, its `for each from the input` iterator element type was
        // resolved by AnalyzePipes; make it available for the body walk (restored after).
        var savedPipeIn = _currentPipeInputElem;
        _currentPipeInputElem = _stageInputElem.TryGetValue(bind.Name, out var pin) ? pin : null;
        var savedNeverStage = _neverAStage;
        _neverAStage = !_stageInputElem.ContainsKey(bind.Name) && !_namesReadAsValues.Contains(bind.Name);
        _varTypes.Clear();
        SeedSharedConstantTypes();
        _currentReturnType = bind.ReturnType;
        foreach (var (pType, pName) in bind.Parameters)
            _varTypes[pName] = pType;

        sb.AppendLine($"{(cName == null ? EmitFunctionSignature(bind) : EmitSpecFunctionSignature(bind, cName))} {{");
        var savedFrame = EnterFrame(sb, "    ");

        // ★ A plain free function only. A specialization (cName) routes its own self-calls through
        // EmitSpecializedCall, and an interface-taking function is monomorphized — in both, the name
        // written in the source does not name the C function being emitted, so a "call to myself"
        // test on it would be wrong.
        var savedTail = _tailSelf;
        var savedTailUsed = _tailSelfUsed;
        _tailSelf = cName == null && !_ifaceFuncs.ContainsKey(bind.Name)
            ? (bind.Name, $"cf_tj{_freshId++}", bind.Parameters)
            : null;
        _tailSelfUsed = false;

        // ⚠ The body is emitted ASIDE, because whether the label is needed is only known once every
        // return in it has been emitted — and the label has to come before them.
        var bodyText = new StringBuilder();
        EmitBlock(bodyText, bind.Body, "    ");
        if (_tailSelfUsed) sb.AppendLine($"    {_tailSelf!.Value.Label}: ;");
        sb.Append(bodyText);
        EmitFallOffSuccess(sb, "    ");

        _tailSelf = savedTail;
        _tailSelfUsed = savedTailUsed;
        ExitFrame(savedFrame);
        sb.AppendLine("}");
        sb.AppendLine();

        _varTypes.Clear();
        foreach (var kv in saved) _varTypes[kv.Key] = kv.Value;
        _currentReturnType = savedRet;
        _excOpen = savedExcOpen;
        _currentPipeInputElem = savedPipeIn;
        _neverAStage = savedNeverStage;
    }

    /// <summary>
    /// A `return <self-call>` rewritten as a jump to the top of this function. False when it is not
    /// one, or not safely one — the caller then emits the ordinary return.
    /// </summary>
    /// <remarks>
    /// ⚠⚠ THE WHOLE CONDITION IS "NOTHING RUNS AFTER THE CALL", and it is asked of the generated
    /// STRING rather than guessed at: if <c>UnwindTo(FrameExit, …)</c> is empty, the ordinary path
    /// would emit a bare `return f(x);` and the jump is exactly equivalent. If it is not empty —
    /// unmakers to run, files to close, an exception frame or a rabbit's arena to pop — then work
    /// happens between the call and the return, this was never a tail call, and gcc could not have
    /// flattened it either.
    ///
    /// ⚠ Conservative in one way worth knowing: <c>UnwindTo</c> is non-empty for EVERY return in a
    /// program that uses unmakers anywhere, because the frame's unmaker base is emitted program-wide
    /// rather than per-function. Such a program keeps ordinary recursion. Narrowing that is a
    /// separate question about the unmaker frame, not about tail calls.
    ///
    /// ★ Every argument is computed into a temporary BEFORE any parameter is overwritten. A call
    /// evaluates its arguments against the OLD parameters, so assigning them one at a time would let
    /// `cast f on (b, a)` read a value this same statement had already replaced.
    /// </remarks>
    private bool TryEmitSelfTailCall(StringBuilder sb, CastExpression call, string indent)
    {
        if (_tailSelf is not { } self) return false;
        if (_closureSelf is not null) return false;          // a nested Bind calls itself another way
        if (call.Function is not VariableReference vr || vr.Name != self.Name) return false;
        if (call.Args.Count != self.Params.Count) return false;

        // The same test EmitCall makes before emitting a direct free-function call: a local holding
        // a function shadows the name, and then this is not a call to us at all.
        if (!_funcReturnTypes.ContainsKey(vr.Name) || _varTypes.ContainsKey(vr.Name)) return false;

        var retType = _currentReturnType ?? TypeOf(call);
        if (UnwindTo(FrameExit, ReturnCarriesArenaData(retType)).Length > 0) return false;

        var argExprs = EmitArgsAsParams(vr.Name, call.Args).ToList();
        FlushPreEmits(sb, indent);

        var temps = new List<string>();
        for (int i = 0; i < argExprs.Count; i++)
        {
            string temp = $"cf_tl{_freshId++}";
            temps.Add(temp);
            sb.AppendLine($"{indent}{EmitCType(self.Params[i].Type)} {temp} = {argExprs[i]};");
        }
        for (int i = 0; i < temps.Count; i++)
            sb.AppendLine($"{indent}{MangleName(self.Params[i].Name)} = {temps[i]};");

        sb.AppendLine($"{indent}goto {self.Label};");
        _tailSelfUsed = true;
        return true;
    }

    // C function names: methods cm_, getters cg_, setters cst_ (cst_ avoids the cs_ series-temp prefix).
    private static string MethodCName(string objName, string methodName) =>
        "cm_" + CIdent(objName) + "_" + CIdent(methodName);
    private static string GetterCName(string objName, string name) =>
        "cg_" + CIdent(objName) + "_" + CIdent(name);
    private static string SetterCName(string objName, string name) =>
        "cst_" + CIdent(objName) + "_" + CIdent(name);

    private GetterDeclaration? GetterFor(string objName, string member) =>
        _objectDefs.TryGetValue(objName, out var d) ? d.Getters.FirstOrDefault(g => g.Name == member) : null;
    private SetterDeclaration? SetterFor(string objName, string member) =>
        _objectDefs.TryGetValue(objName, out var d) ? d.Setters.FirstOrDefault(s => s.Name == member) : null;

    private void EmitGetter(StringBuilder sb, ObjectDefinition def, GetterDeclaration g)
    {
        var saved = new Dictionary<string, CufetType>(_varTypes);
        var savedRecv = _methodReceiverType;
        var savedRet = _currentReturnType;
        var savedExcOpen = _excOpen; _excOpen = 0;   // exc handlers never span function frames
        _varTypes.Clear();
        SeedSharedConstantTypes();
        _methodReceiverType = def.Name;
        _currentReturnType = g.ReturnType;
        _varTypes["one"] = ObjType(def.Name);
        sb.AppendLine($"{GetterSignature(def, g)} {{");
        var savedGF = EnterFrame(sb, "    ");
        EmitBlock(sb, g.Body, "    ");
        ExitFrame(savedGF);
        sb.AppendLine("}");
        sb.AppendLine();
        _varTypes.Clear();
        foreach (var kv in saved) _varTypes[kv.Key] = kv.Value;
        _methodReceiverType = savedRecv;
        _currentReturnType = savedRet;
        _excOpen = savedExcOpen;
    }

    private void EmitSetter(StringBuilder sb, ObjectDefinition def, SetterDeclaration s)
    {
        var saved = new Dictionary<string, CufetType>(_varTypes);
        var savedRecv = _methodReceiverType;
        var savedSetter = _inSetterForField;
        _varTypes.Clear();
        SeedSharedConstantTypes();
        _methodReceiverType = def.Name;
        _inSetterForField   = s.Name;                 // one's <name> becomes X → raw write
        _varTypes["one"] = ObjType(def.Name);
        _varTypes[s.ParamName] = s.ParamType;
        sb.AppendLine($"{SetterSignature(def, s)} {{");
        var savedSF = EnterFrame(sb, "    ");
        EmitBlock(sb, s.Body, "    ");
        ExitFrame(savedSF);
        sb.AppendLine("}");
        sb.AppendLine();
        _varTypes.Clear();
        foreach (var kv in saved) _varTypes[kv.Key] = kv.Value;
        _methodReceiverType = savedRecv;
        _inSetterForField   = savedSetter;
    }

    private string GetterSignature(ObjectDefinition def, GetterDeclaration g) =>
        $"{EmitCType(g.ReturnType)} {GetterCName(def.Name, g.Name)}({ObjStructName(def.Name)}* cv_one)";
    private string SetterSignature(ObjectDefinition def, SetterDeclaration s) =>
        $"void {SetterCName(def.Name, s.Name)}({ObjStructName(def.Name)}* cv_one, {EmitCType(s.ParamType)} {MangleName(s.ParamName)})";

    // Object member READ: getter dispatch, own field, embed handle, or a promoted field
    // reached by walking the embed chain — all resolved statically.
    /// <summary>
    /// An object a method or getter is called on, as something C can take the address of.
    /// </summary>
    /// <remarks>
    /// ★ A method and a getter take their object BY ADDRESS, and the sites calling them wrote
    /// <c>&amp;(…)</c> around whatever the receiver expression was. A variable, a stored field of
    /// one, or a series element is addressable; the result of a call is not, and
    /// <c>Cast (cast fresh-box)'s push on (3).</c> — which checks clean and runs interpreted —
    /// emitted <c>cm_box_push(&amp;((cv_fresh_box())), …)</c>, which gcc refuses.
    ///
    /// ★ Anything else is copied into a one-element array literal, <c>((cd_box[]){ … })[0]</c>:
    /// standard C, an lvalue, and alive until the end of the enclosing block — so the call can be
    /// handed its address. What the method changes in that copy is unseen, which is right: nobody
    /// held the value it was called on.
    /// </remarks>
    private string AddressableReceiver(IExpression receiver)
    {
        var emitted = EmitExpr(receiver);
        return IsAddressable(receiver)
            ? emitted
            : $"(({EmitCType(TypeOf(receiver)!)}[]){{ {emitted} }})[0]";
    }

    /// <summary>Whether the C an expression emits names storage, rather than computing a value.</summary>
    private bool IsAddressable(IExpression expr) => expr switch
    {
        // A permanent value read as a copy is a value, held nowhere: it is handed a temporary.
        VariableReference v => !v.CopiedOut,
        PossessiveAccess { CopiedOut: true } => false,
        // A series element is `->data[…]`; a record's positional is a member of its record.
        SeriesAccess sa     => TypeOf(sa.Target) is SeriesType || IsAddressable(sa.Target),
        PossessiveAccess pa => IsStoredMember(pa.Target, pa.Member) && IsAddressable(pa.Target),
        RecordNamedAccess r => IsStoredMember(r.Record, r.FieldName) && IsAddressable(r.Record),
        _                   => false,
    };

    /// <summary>A member read straight out of storage — a field, not a getter that computes it.</summary>
    private bool IsStoredMember(IExpression target, string member) => TypeOf(target) switch
    {
        ObjectType ot => GetterFor(ot.Name, member) is null,
        RecordType    => true,
        MappingType   => true,   // `the value of pair` is the loop's own variable — cv_pair_value
        _             => false,
    };

    private string EmitMemberAccess(IExpression target, string member)
    {
        // `<book>'s <member>` — the book's Cufet layer answers first (a getter on the layer
        // object, called on a fresh compound-literal receiver — the layer is fieldless, so an
        // empty receiver is exact); a native constant is the fallback.
        if (target is VariableReference bvr && _bookAliases.TryGetValue(bvr.Name, out var bookName))
            return CufetLayerGetter(bookName, member) is not null
                ? $"{GetterCName(bookName, member)}(&(({EmitCType(ObjType(bookName))}){{0}}))"
                : EmitBookConstant(bookName, member);
        return TypeOf(target) switch
        {
            // the rows/columns of m — named access, resolved by the target's type rather than
            // by reserving the two words.
            MatrixType        => $"cufet_dec_from_ll(({EmitExpr(target)})->{(member == "rows" ? "rows" : "cols")})",
            // the length of <text> — UTF-8 code points, matching the interpreter's TextPositions.
            TextType          => $"cufet_dec_from_ll((long long)cufet_u8_len({EmitExpr(target)}))",
            // the size of <map>
            MapType           => $"cufet_dec_from_ll(({EmitExpr(target)})->len)",
            // A getter takes its object by address — see AddressableReceiver.
            ObjectType ot     => EmitObjectMemberRead(AddressableReceiver(target), ot.Name, member),
            // the message of the exception → the saved fault message (arena text).
            ExceptionMarkerType => _currentExcVar ?? throw new CompilerException("'the exception' is only available inside an 'In case of exception' handler."),
        MappingType       => $"{EmitExpr(target)}_{member}",   // the key/value of pair → cv_pair_key/_value
            FailureMarkerType => member == "message" ? $"({EmitExpr(target)}).message" : EmitFailureCategory(EmitExpr(target)),
            RecordType        => $"({EmitExpr(target)}).{MangleName(member)}",   // record field
            // ★ NO catch-all, deliberately. This arm used to be `_ =>` and emitted the record shape
            // for whatever arrived, on the assumption that nothing else could. A union reached it
            // once — see the Judge grouped-arm fix — and the result was C naming a struct member
            // that does not exist: invalid code emitted WITHOUT raising, so `cufet check --native`
            // called the program clean and the only symptom was gcc failing at build time with a
            // message about generated identifiers.
            //
            // Refusing is the whole point. `check --native` reports what the compiler refuses, so a
            // throw here becomes a warning in the editor on the line responsible, while emitting
            // becomes a broken build with nothing to act on. A wrong refusal is a visible bug; a
            // wrong emission is an invisible one.
            var other => throw new CompilerException(
                other is UnionType u
                    ? $"'{member}' cannot be read from a {FormatTypeName(u)} — narrow it to a single " +
                      "case first (`If it is a <case>: …`) and read the member there."
                    : $"reading '{member}' from a {FormatTypeName(other)} is not supported by the compiler."),
        };
    }

    // No native book constants remain — pi and e are getters on math's Cufet layer now
    // (Prelude/math.cufe), routed before this in EmitMemberAccess.
    private static string EmitBookConstant(string bookName, string member) =>
        throw new CompilerException($"book '{bookName}' has no constant '{member}' supported by the compiler.");

    // the category of the failure → voidable text (NULL category → void).
    private string EmitFailureCategory(string failExpr)
    {
        string cvd = RegisterVoidableStruct(new VoidableType(TText));
        return $"(({failExpr}).category ? ({cvd}){{ .has = 1, .val = ({failExpr}).category }} : ({cvd}){{ .has = 0 }})";
    }

    private string EmitObjectMemberRead(string baseExpr, string objName, string member)
    {
        var def = _objectDefs[objName];
        if (GetterFor(objName, member) is not null)
            return $"{GetterCName(objName, member)}(&({baseExpr}))";
        if (def.NamedFields.Any(f => f.FieldName == member) || def.EmbeddedTypeName == member)
            return $"({baseExpr}).{MangleName(member)}";   // own field, or the embed handle
        if (def.EmbeddedTypeName != null)
            return EmitObjectMemberRead($"({baseExpr}).{MangleName(def.EmbeddedTypeName)}", def.EmbeddedTypeName, member);
        throw new CompilerException($"'{objName}' has no member '{member}'.");
    }

    // Object member WRITE: setter dispatch (unless inside that setter for the same field on
    // `one` — the bypass), own field, or a promoted field reached by walking the embed chain.
    private void EmitMemberSet(StringBuilder sb, string indent, IExpression target, string member,
                               IExpression value, int? escapeToDepth = null)
    {
        string baseExpr = AddressableReceiver(target);
        bool   isRecv   = target is VariableReference { Name: "one" };
        // Widen first (a plain T into a voidable/union slot — the one implicit coercion),
        // then escape-copy the value that is actually stored.
        string val      = EmitEscapeCopy(EmitAsType(value, MemberSetSlotType(TypeOf(target), member, isRecv)),
                                         TypeOf(value), escapeToDepth, "cufet_arenas[0]");   // ESC.2
        FlushPreEmits(sb, indent);
        string stmt = TypeOf(target) is ObjectType ot
            ? EmitObjectMemberSet(baseExpr, ot.Name, member, val, isRecv)
            : $"({baseExpr}).{MangleName(member)} = {val};";   // record field
        sb.AppendLine($"{indent}{stmt}");
    }

    private string EmitObjectMemberSet(string baseExpr, string objName, string member, string val, bool isReceiver)
    {
        var def = _objectDefs[objName];
        if (SetterFor(objName, member) is not null && !(isReceiver && _inSetterForField == member))
            return $"{SetterCName(objName, member)}(&({baseExpr}), {val});";
        if (def.NamedFields.Any(f => f.FieldName == member) || def.EmbeddedTypeName == member)
            return $"({baseExpr}).{MangleName(member)} = {val};";
        if (def.EmbeddedTypeName != null)
            return EmitObjectMemberSet($"({baseExpr}).{MangleName(def.EmbeddedTypeName)}", def.EmbeddedTypeName, member, val, false);
        throw new CompilerException($"'{objName}' has no member '{member}'.");
    }

    // The DECLARED type of a member write slot — what the value is being stored INTO, so
    // EmitAsType can widen a plain T into it. Mirrors the checker's field resolution: a
    // setter's parameter type when a setter intercepts, else the object's own field, else a
    // promoted field down the embed chain; a record field for a record target. null = nothing
    // to widen into (EmitAsType then falls through to EmitExpr).
    private CufetType? MemberSetSlotType(CufetType? targetType, string member, bool isReceiver) =>
        targetType switch
        {
            ObjectType ot => ObjectMemberSetSlotType(ot.Name, member, isReceiver),
            RecordType rt => rt.NamedFields.FirstOrDefault(f => f.Name == member).Type,
            _             => null,
        };

    private CufetType? ObjectMemberSetSlotType(string objName, string member, bool isReceiver)
    {
        if (!_objectDefs.TryGetValue(objName, out var def)) return null;
        var setter = SetterFor(objName, member);
        if (setter is not null && !(isReceiver && _inSetterForField == member)) return setter.ParamType;
        var own = def.NamedFields.FirstOrDefault(f => f.FieldName == member);
        if (own != default) return own.FieldType;
        if (def.EmbeddedTypeName != null && def.EmbeddedTypeName != member)
            return ObjectMemberSetSlotType(def.EmbeddedTypeName, member, false);
        return null;   // the embed handle itself, or not a field
    }

    // A method's C signature: takes the receiver as a pointer (so mutations to `one`
    // are visible on the caller's object — value-struct-in-place), then its params.
    // `cName` overrides the emitted name (interface specializations); null → the normal method name.
    private string MethodSignature(ObjectDefinition def, BindStatement method, string? cName = null)
    {
        var ps = new List<string> { $"{ObjStructName(def.Name)}* cv_one" };
        ps.AddRange(method.Parameters.Select(p => $"{EmitCType(p.Type)} {MangleName(p.Name)}"));
        return $"{EmitCType(method.ReturnType)} {cName ?? MethodCName(def.Name, method.Name)}({string.Join(", ", ps)})";
    }

    private void EmitMethod(StringBuilder sb, ObjectDefinition def, BindStatement method, string? cName = null)
    {
        var saved = new Dictionary<string, CufetType>(_varTypes);
        var savedRecv = _methodReceiverType;
        var savedRet = _currentReturnType;
        var savedExcOpen = _excOpen; _excOpen = 0;   // exc handlers never span function frames
        _varTypes.Clear();
        SeedSharedConstantTypes();
        _methodReceiverType = def.Name;               // `one` → (*cv_one), resolves fields
        _currentReturnType = method.ReturnType;
        _varTypes["one"] = ObjType(def.Name);
        foreach (var (pType, pName) in method.Parameters)
            _varTypes[pName] = pType;

        sb.AppendLine($"{MethodSignature(def, method, cName)} {{");
        var savedMF = EnterFrame(sb, "    ");
        EmitBlock(sb, method.Body, "    ");
        EmitFallOffSuccess(sb, "    ");
        ExitFrame(savedMF);
        sb.AppendLine("}");
        sb.AppendLine();

        _varTypes.Clear();
        foreach (var kv in saved) _varTypes[kv.Key] = kv.Value;
        _methodReceiverType = savedRecv;
        _currentReturnType = savedRet;
        _excOpen = savedExcOpen;
    }

    // ★ An expression's preliminary steps — a temporary for `but void is`, the check and jump of a
    // fallible call in a Try, a series literal built up item by item — go into `_preEmits`. Here
    // they are taken back out and kept INSIDE the expression, as a statement expression where it is
    // written. Until 2026-10-25 they were flushed before the whole statement instead, so they ran
    // ahead of every operand written to their left, and ran even where the expression never does:
    // the right side of an `and` whose left side was false, an arm of `Otherwise if` — which is why
    // those once had to be refused. The compiler written in Cufet always built them in place.
    private string EmitExpr(IExpression expr)
    {
        int mark = _preEmits.Count;
        string emitted = EmitExprBare(expr);
        if (_preEmits.Count == mark) return emitted;
        var steps = _preEmits.GetRange(mark, _preEmits.Count - mark);
        _preEmits.RemoveRange(mark, steps.Count);
        return $"({{ {string.Join(" ", steps)} {emitted}; }})";
    }

    /// <summary>An expression as C, its preliminary steps left in `_preEmits` — see <see cref="EmitExpr"/>.</summary>
    private string EmitExprBare(IExpression expr) => expr switch
    {
        NumberLiteral n       => EmitNumberLiteral(n.Value),
        BitsLiteral b         => $"(CufetBits){{ {b.Value}ULL, '{b.Base}', {b.Width} }}",
        BitsShift bs          => $"cufet_bits_shift({EmitExpr(bs.Target)}, {EmitExpr(bs.Amount)}, {(bs.Left ? 1 : 0)}, {bs.Line})",
        BitsConvert bc        => $"cufet_bits_from_number({EmitExpr(bc.Target)}, '{bc.ToBase}', {bc.Line})",
        BooleanLiteral bl     => bl.Value ? "1" : "0",
        StringLiteral s       => EscapeStringLiteral(s.Value),   // text-as-stored-data: static C string
        UnaryExpression u     => EmitUnary(u),
        BinaryExpression b    => EmitBinary(b),
        // `the failure` (in a handler) → the caught CufetFailure; `one` (in a method) → the
        // deref'd receiver; a flow-narrowed voidable var reads as its inner value (`.val`).
        VariableReference v   => v.Name == "the failure" && _currentFailVar != null ? _currentFailVar
                                : v.Name == "one" && _methodReceiverType != null ? "(*cv_one)"
                                : v.Name == "input" ? "stdin"   // `the input` = the stdin stream
                                : v.Name == "output" ? "stdout" // `the output` = the stdout stream
                                : v.CopiedOut ? EmitCopyOfPermanent(v)
                                : NarrowedRead(v) is { } nacc ? $"({NameRead(v.Name, v.Line)}){nacc.Access}"
                               // A recursive nested Bind's own name as a VALUE → its closure over the current env.
                                : _closureSelf is { } cse && v.Name == cse.Name ? $"({RegisterFuncStruct(cse.Type)}){{ .fn = {cse.ClosFn}, .env = cf_envp{(_closureOps.Contains(cse.ClosFn) ? $", .ops = &{cse.ClosFn.Replace("cv_clos", "cops_")}" : "")} }}"
                               // A bare named function used as a VALUE → the {fn, NULL} closure value.
                                : _funcTypes.ContainsKey(v.Name) && !_varTypes.ContainsKey(v.Name) ? EmitNamedFunctionValue(v.Name)
                               // ★ A DECLARED axiom used as a VALUE → its {thunk, NULL} struct. The
                               // binding itself still emits nothing; the value is built here, where
                               // it is used. An axiom that arrived through a parameter is not in
                               // this map — it is an ordinary local already holding the struct.
                               //
                               // ⚠⚠ ONLY WHILE THE NAME STILL MEANS THAT AXIOM. `_axiomLiterals` is
                               // keyed on the bare name and nothing ever removes an entry, so a
                               // name declared as an axiom ANYWHERE — including deep inside a book
                               // the program merely pulled — used to capture every later binding of
                               // that name. MEASURED 2026-09-20: `Pull a book on terminals.` then
                               // `Define pressed as 5.` emitted the book's read-key thunk in place
                               // of the local, because `pressed` is the name of an axiom value
                               // inside that book's own method. Interpreted it printed 5; compiled
                               // gcc refused the generated C, blaming the compiler. Six names in
                               // `terminals` alone did this, and it broke `tools/repl.cufe` the
                               // same day a seventh was added.
                               //
                               // ★ The guard is the one its NEIGHBORS already use — the named
                               // function branch above and the deferred module branch below both
                               // ask `_varTypes` whether the name still means what their map
                               // thinks. This arm was the one that did not.
                                : _axiomLiterals.TryGetValue(v.Name, out var axiomSource)
                                  && (!_varTypes.TryGetValue(v.Name, out var axiomBinding)
                                      || axiomBinding is AxiomType)
                                      ? EmitAxiomValue(axiomSource, v.Line)

                               // A deferred module name as a VALUE. A module carries no state — the
                               // pull emits a zero-initialized struct for exactly this reason — so the
                               // receiver can be built here rather than threaded in from the caller.
                                : !_varTypes.ContainsKey(v.Name) && DeferredModuleType(v.Name) is { } dm
                                    ? $"({EmitCType(dm)}){{0}}"
                                : NameRead(v.Name, v.Line),
        CastExpression cast   => EmitCastExpr(cast),
        AxiomLiteral bareSource => EmitAxiomValue(bareSource, bareSource.Line),   // `[…]` filling a code hole
        LambdaLiteral lam     => EmitLambda(lam),
        SeriesLiteral sl      => EmitSeriesLiteral(sl),
        RangeExpression re    => EmitRangeSeries(re),
        SeriesLength sl2      => $"cufet_dec_from_ll(({EmitExpr(sl2.Series)})->len)",
        SeriesAccess sa       => EmitSeriesAccess(sa),
        RecordLiteral rl      => EmitRecordLiteral(rl),
        BitsAtWidth baw       => $"cufet_bits_at_width({EmitExpr(baw.Target)}, {EmitExpr(baw.Width)}, {baw.Line})",
        RecordNamedAccess { FieldName: "width" } bwa when TypeOf(bwa.Record) is BitsType
                                => $"cufet_dec_from_ll(({EmitExpr(bwa.Record)}).width)",
        RecordNamedAccess rna => EmitMemberAccess(rna.Record, rna.FieldName),
        ObjectLiteral ol      => EmitObjectLiteral(ol),
        PossessiveAccess pa   => pa.CopiedOut ? EmitCopyOfPermanent(EmitMemberAccess(pa.Target, pa.Member), TypeOf(pa))
                                                : EmitMemberAccess(pa.Target, pa.Member),
        ButVoidDefault bvd    => EmitButVoidDefault(bvd),
        ConditionalExpression ce => EmitConditional(ce),
        SetLiteral sl3        => EmitSetLiteral(sl3),
        // A set is a map of element→element, so membership is the map's own `_has`.
        SetHasMember shm      => InOrder(new[] { shm.Set, shm.Value }, new[] { EmitExpr(shm.Set), EmitAsType(shm.Value, ((SetType)TypeOf(shm.Set)).ElementType) },
                                         both => $"{SetName(shm.Set)}_has({both[0]}, {both[1]})"),
        MapLiteral ml         => EmitMapLiteral(ml),
        // The map, then the key — the interpreter's order, whichever is written first.
        MapLookup mlk         => InOrder(new[] { mlk.Map, mlk.Key }, new[] { EmitExpr(mlk.Map), EmitAsType(mlk.Key, MapKeyType(mlk.Map)) },
                                         both => $"{MapName(mlk.Map)}_get({both[0]}, {both[1]})"),
        MapHasKey mhk         => InOrder(new[] { mhk.Map, mhk.Key }, new[] { EmitExpr(mhk.Map), EmitAsType(mhk.Key, MapKeyType(mhk.Map)) },
                                         both => $"{MapName(mhk.Map)}_has({both[0]}, {both[1]})"),
        MapHasEntry mhe       => InOrder(new[] { mhe.Map, mhe.Key }, new[] { EmitExpr(mhe.Map), EmitAsType(mhe.Key, MapKeyType(mhe.Map)) },
                                         both => $"{MapName(mhe.Map)}_has_entry({both[0]}, {both[1]})"),
        FailureFallback ff    => EmitFailureFallback(ff),
        FailurePropagate fp   => EmitFailurePropagate(fp),
        TextJoin tj           => InOrder(new[] { tj.Left, tj.Right }, new[] { EmitExpr(tj.Left), EmitExpr(tj.Right) },
                                         both => $"cufet_str_concat({both[0]}, {both[1]})"),
        TextConvert tc        => EmitTextConvert(tc),
        NumberConvert nc      => EmitNumberConvert(nc),
        ForeignTextAt fta     => EmitForeignTextAt(fta),
        TextContains tcn      => InOrder(new[] { tcn.Text, tcn.Substring }, new[] { EmitExpr(tcn.Text), EmitExpr(tcn.Substring) },
                                         both => $"(strstr({both[0]}, {both[1]}) != NULL)"),
        TextAffixTest tat     => InOrder(new[] { tat.Text, tat.Affix }, new[] { EmitExpr(tat.Text), EmitExpr(tat.Affix) },
                                         both => $"{(tat.AtEnd ? "cufet_str_ends" : "cufet_str_starts")}({both[0]}, {both[1]})"),
        TextFind tf           => EmitTextFind(tf),
        // The text first, then the bounds — the interpreter's order, though the text is written last.
        TextSubstringRange r  => r.To is { } upto
            ? InOrder(new[] { r.Text, r.From, upto }, new[] { EmitExpr(r.Text), EmitExpr(r.From), EmitExpr(upto) },
                      all => $"cufet_str_range({all[0]}, cufet_to_int({all[1]}), cufet_to_int({all[2]}), {r.Line})")
            : InOrder(new[] { r.Text, r.From }, new[] { EmitExpr(r.Text), EmitExpr(r.From) },
                      both => $"cufet_str_range({both[0]}, cufet_to_int({both[1]}), CUFET_END, {r.Line})"),
        TextSubstringEdge e   => InOrder(new[] { e.Text, e.Count }, new[] { EmitExpr(e.Text), EmitExpr(e.Count) },
                                         both => $"cufet_str_edge({both[0]}, cufet_to_int({both[1]}), {(e.FromStart ? "1" : "0")})"),
        TextReplace rp        => InOrder(new[] { rp.Text, rp.Old, rp.New }, new[] { EmitExpr(rp.Text), EmitExpr(rp.Old), EmitExpr(rp.New) },
                                         all => $"cufet_str_replace({all[0]}, {all[1]}, {all[2]}, {rp.Line})"),
        TextCase tcs          => EmitTextCase(tcs),
        CharacterTest cht     => EmitCharacterTest(cht),
        CodePointOf cpo       => EmitCodePointOf(cpo),
        TextTrim tt           => $"cufet_str_trim({EmitExpr(tt.Text)})",
        TextSplit ts          => EmitTextSplit(ts),
        FileReadExpression fr => EmitFileRead(fr),
        RunExpression or PipeExpression => EmitFallibleCheckGoto(EmitRunRaw(expr), RegisterFailableStruct(new FailureType(RunResultRecordType))),
        ChannelCreation cc    => EmitChannelCreation(cc),
        DeliveryExpression de => EmitDelivery(de),
        AwaitedResultExpression are => EmitAwaitedResult(are),
        InterruptRequestedExpression => EmitInterruptRequested(),
        SortExpression sort   => EmitSort(sort),
        SeriesReverse rev     => EmitSeriesReverse(rev),
        MatrixLiteral ml      => EmitMatrixLiteral(ml),
        ChaseLiteral          => EmitChaseLiteral(),
        MatrixSized ms        => EmitMatrixSized(ms),
        MatrixAccess ma       => EmitMatrixAccess(ma),
        RandomNumber rn       => EmitRandomNumber(rn),
        RandomGuess           => EmitRandomGuess(),
        RandomItem ri         => EmitRandomItem(ri),
        RandomlyShuffled rs   => EmitRandomlyShuffled(rs),
        EnvironmentVariableExpression env => EmitEnvVar(env),
        ProgramArgumentsExpression        => EmitProgramArguments(),
        CurrentDirectoryExpression        => EmitCurrentDirectory(),
        IsTypeCheck tc        => EmitIsTypeCheck(tc),
        DirectoryContentsExpression dce =>
            EmitFallibleCheckGoto(EmitDirRaw(dce), RegisterFailableStruct(new FailureType(new SeriesType(TText)))),
        ReadExpression re     => EmitReadExpr(re),
        PathCheckExpression pc => pc.Kind switch
        {
            PathCheckKind.Exists      => $"cufet_path_exists({EmitExpr(pc.Path)})",
            PathCheckKind.IsDirectory => $"cufet_path_is_dir({EmitExpr(pc.Path)})",
            PathCheckKind.IsFile      => $"cufet_path_is_file({EmitExpr(pc.Path)})",
            _ => throw new CompilerException($"unknown path check {pc.Kind}"),
        },
        // ★ `unbury s` IS `cast s on ()` — a stash lowers to a closure, so resuming one is calling
        // it. No machinery of its own; the closure call path already exists. (An unbury legitimately
        // survives the transform: only the burying FUNCTION is rewritten, never its call sites.)
        UnburyExpression ub   => EmitExpr(new CastExpression(ub.Stash, [], ub.Line, ub.Column)),
        // A bare `void` only has meaning where a voidable is expected (return/becomes/args,
        // handled by EmitAsType) or as an `is void` operand (handled in EmitBinary).
        // Where no voidable or union is expected, `void` is the value of the void type (see EmitCTypeRaw).
        VoidLiteral           => "((char)0)",
        // A failure literal only has meaning where a T-or-failure is expected (return/coercion).
        FailureLiteral        => throw new CompilerException("'a failure' is only valid where a 'T or failure' is expected (e.g. a return)."),
        _ => throw new CompilerException(
                $"'{NodeName(expr)}' expressions are not yet supported by the compiler.")
    };

    // A closed union's value moved into a union that numbers its cases differently: a wider one, a
    // narrower one the checker has proved it fits (a narrowed read), or the open union. Each case's
    // tag is mapped to the target's tag for the same type, and its payload carried across. A case the
    // target lacks cannot be reached (the checker allowed the store); it is left zeroed.
    private string Retag(IExpression expr, UnionType from, UnionType to) => RetagC(EmitExpr(expr), from, to);

    private string RetagC(string fromC, UnionType from, UnionType to)
    {
        var fromCases = UnionCases(from);
        string src = EmitCType(from), dst = EmitCType(to);
        int id = _freshId++;
        string held = $"cf_rt{id}", made = $"cf_rd{id}";
        var arms = new StringBuilder();
        for (int i = 0; i < fromCases.Count; i++)
        {
            var c = fromCases[i];
            int j = to.Cases == null ? OpenUnionIndex(c, register: _discoveringOpenUnion) : UnionCaseIndex(to, c);
            if (j < 0) continue;
            string value = c is VoidType
                ? $"(({dst}){{ .tag = {j} }})"
                : $"(({dst}){{ .tag = {j}, .val.c{j} = {held}.val.c{i} }})";
            arms.Append($"case {i}: {made} = {value}; break; ");
        }
        return $"({{ {src} {held} = {fromC}; {dst} {made} = {{0}}; switch ({held}.tag) {{ {arms}}} {made}; }})";
    }

    // Coerces `expr` to `target`, performing the language's one implicit coercion: widening
    // a plain T (or a bare `void`) into a voidable tagged struct when the target is voidable.
    private string EmitAsType(IExpression expr, CufetType? target)
    {
        // Widening a member value into a closed union: set the tag + store into that case's payload.
        // The widening site is always statically typed, so the tag is known at compile time.
        if (target is UnionType uo && uo.Cases == null)
        {
            var eo = TypeOf(expr);
            if (eo is UnionType { Cases: null }) return EmitExpr(expr);   // already the open union
            if (eo is UnionType closed) return Retag(expr, closed, uo);
            int ko = OpenUnionIndex(eo, register: _discoveringOpenUnion);
            if (ko < 0) ko = 0;                                      // pre-pass discovers; real pass finds it
            return $"(({OpenUnionStruct}){{ .tag = {ko}, .val.c{ko} = {EmitExpr(expr)} }})";
        }
        if (target is UnionType ut && ut.Cases != null)
        {
            string cun = RegisterUnionStruct(ut);
            var et0 = TypeOf(expr);
            if (et0 is UnionType eu)
            {
                // Same union (after flattening) ⇒ same struct ⇒ pass through. A DIFFERENT union
                // numbers its cases differently, so the value is re-tagged into it.
                if (TypeSig(eu) == TypeSig(ut)) return EmitExpr(expr);
                if (eu.Cases != null) return Retag(expr, eu, ut);
                throw new CompilerException(
                    "storing an open catalog's value into a catalog with declared cases is not " +
                    "supported — narrow it to one case first (`If v is a number: …`) and store that.");
            }
            // ★ A voidable into a union with a void case (2026-11-30): absent is that case's tag,
            // present is its value put in as a plain value or a union would be.
            if (et0 is VoidableType ev && UnionCaseIndex(ut, CufetType.Void) is var kv && kv >= 0)
            {
                string cvd = RegisterVoidableStruct(ev);
                int vid = _freshId++;
                string h = $"cf_vu{vid}", r = $"cf_vur{vid}";
                string present = ev.Inner is UnionType { Cases: not null } iu
                    ? RetagC($"{h}.val", iu, ut)
                    : $"(({cun}){{ .tag = {UnionCaseIndex(ut, ev.Inner)}, .val.c{UnionCaseIndex(ut, ev.Inner)} = {h}.val }})";
                return $"({{ {cvd} {h} = {EmitExpr(expr)}; {cun} {r}; if (!{h}.has) {r} = (({cun}){{ .tag = {kv} }}); else {r} = {present}; {r}; }})";
            }
            int k = UnionCaseIndex(ut, et0);
            if (k < 0)
                throw new CompilerException(
                    $"a value of type '{(et0 == null ? "unknown" : FormatTypeName(et0))}' is not one of this catalog's declared cases.");
            // `void` into a union with a void case: the tag says it all, and `void` has no C value.
            if (et0 is VoidType) return $"(({cun}){{ .tag = {k} }})";
            return $"(({cun}){{ .tag = {k}, .val.c{k} = {EmitExpr(expr)} }})";
        }
        if (target is VoidableType vt)
        {
            string cvd = RegisterVoidableStruct(vt);
            if (expr is VoidLiteral)          return $"(({cvd}){{ .has = 0 }})";
            // A name or a field holding the void type is absent, as the literal is — not present
            // and holding the placeholder byte. Still worked out, for what it might do on the way.
            if (TypeOf(expr) is VoidType)     return $"((void)({EmitExpr(expr)}), ({cvd}){{ .has = 0 }})";
            // ★ LOAD-BEARING: passing an already-voidable value straight through is right only
            // because a voidable cannot nest — there is no outer layer left to wrap it into. That
            // is guaranteed at the type, by VoidableType's constructor, and not by this line; if
            // that normalization were ever removed this would hand back a cvd_<inner> where a
            // cvd_<outer> is wanted, silently. It did exactly that once, and gcc caught it after
            // `check --native` had already passed.
            if (TypeOf(expr) is VoidableType) return EmitExpr(expr);                     // already voidable
            // Recursively, because the inner type may itself need widening: `voidable (A or B)`
            // holding an `A` has to become the UNION struct before it goes in .val, not the bare
            // object. Emitting the bare one type-checked and then failed in gcc with
            // "incompatible types when initializing".
            return $"(({cvd}){{ .has = 1, .val = {EmitAsType(expr, vt.Inner)} }})";      // widen T → voidable
        }
        if (target is FailureType ft)
        {
            string cfl = RegisterFailableStruct(ft);
            if (expr is FailureLiteral fl)   // a failure "msg" [of category "cat"]
            {
                string msg = EmitExpr(fl.Message);
                string cat = fl.Category != null ? EmitExpr(fl.Category) : "NULL";
                return $"(({cfl}){{ .is_failure = 1, .message = {msg}, .category = {cat} }})";
            }
            var et = TypeOf(expr);
            if (et is FailureType) return EmitExpr(expr);                                // already failable
            if (et is FailureMarkerType)                                                // re-propagate `the failure`
            {
                string f = EmitExpr(expr);
                return $"({{ __auto_type cf_rf = {f}; (({cfl}){{ .is_failure = 1, .message = cf_rf.message, .category = cf_rf.category }}); }})";
            }
            // Recursive for the same reason as the voidable arm above: `(A or B) or failure`
            // returning an `A` must tag it into the union first. This is the shape every
            // recursive-descent parser has, and it is what examples/parsing/recursivedescent.cufe hit.
            return $"(({cfl}){{ .is_failure = 0, .val = {EmitAsType(expr, ft.Inner)} }})";  // widen T → success
        }
        return EmitExpr(expr);
    }

    // `<voidable> but void is <default>` → the value if present, else the default. The
    // voidable is bound to a temp (single eval); the default is lazy (only in the else arm).
    // `X when C, otherwise Y` — the result type. Mirrors TypeChecker.InferConditional, which is
    // the source of truth: both arms when they agree, the flattened union of the two when they do
    // not. Deduplicating by signature is what keeps `(number or text) when C, otherwise number`
    // from producing a three-case union with `number` in it twice.
    private CufetType ConditionalType(ConditionalExpression ce) =>
        JoinedType([TypeOf(ce.Value), TypeOf(ce.Alternative)]);

    // The type several values share, as the checker's `Joined` gives it: the one type when they
    // agree, their flattened union when they do not. Also what a position chosen at run time reads.
    private CufetType JoinedType(IReadOnlyList<CufetType> parts)
    {
        var cases = new List<CufetType>();
        var seen  = new HashSet<string>();
        foreach (var part in parts)
            foreach (var one in part switch
                     {
                         UnionType { Cases: not null } u => u.Cases,
                         // A voidable arm is its type and `void`, so the fold below sees both.
                         VoidableType v => [v.Inner, CufetType.Void],
                         _ => [part],
                     })
                if (seen.Add(TypeSig(one))) cases.Add(one);

        // One type and `void` is a voidable of it, as the checker folds it.
        var present = cases.Where(c => c is not VoidType).ToList();
        if (present.Count == 1 && present.Count < cases.Count) return new VoidableType(present[0]);
        return cases.Count == 1 ? cases[0] : new UnionType(cases);
    }

    // ★ A C ternary, so exactly ONE arm runs — the same guarantee the interpreter gives. Both arms
    // are coerced to the RESULT type so they agree: when the arms differ the result is a union, and
    // a bare case value in one arm would otherwise give gcc "type mismatch in conditional
    // expression". Same rule EmitButVoidDefault and EmitFailureFallback follow, for the same reason.
    private string EmitConditional(ConditionalExpression ce) => EmitConditionalAs(ce, TypeOf(ce));

    // ★ The result type is handed DOWN a chain. `true when a, otherwise 1 when b, otherwise "x"` holds
    // a `when` in its second arm whose own type is the narrower `(number or text)`; widening that
    // whole into `(fact or number or text)` would need a runtime re-tag, which EmitAsType refuses. Each
    // arm of the inner one widens straight into the outer type instead, so no union ever re-tags.
    private string EmitConditionalAs(ConditionalExpression ce, CufetType? target)
    {
        string Arm(IExpression arm) => arm is ConditionalExpression inner
            ? EmitConditionalAs(inner, target)
            : EmitAsType(arm, target);
        string cond = EmitExpr(ce.Condition);
        return $"({cond} ? {Arm(ce.Value)} : {Arm(ce.Alternative)})";
    }

    private string EmitButVoidDefault(ButVoidDefault bvd)
    {
        var vt = (VoidableType)TypeOf(bvd.Voidable);
        string cvd = RegisterVoidableStruct(vt);
        string voidableExpr = EmitExpr(bvd.Voidable);
        string tmp = $"cf_bv{_freshId++}";
        _preEmits.Add($"{cvd} {tmp} = {voidableExpr};");
        // The default must be coerced to the voidable's INNER type so both ternary arms agree — e.g.
        // an atlas lookup yields `voidable <union>`, so a plain `0` default widens into the union.
        return $"({tmp}.has ? {tmp}.val : {EmitAsType(bvd.Default, vt.Inner)})";
    }

    // <fallible> but on failure <default> — the success value, else the default (lazy).
    private string EmitFailureFallback(FailureFallback ff)
    {
        var (cflName, rawExpr) = EmitFallibleRaw(ff.Fallible, TypeOf(ff));
        string tmp = $"cf_ff{_freshId++}";
        _preEmits.Add($"{cflName} {tmp} = {rawExpr};");
        // The default is coerced to the SUCCESS type so both ternary arms agree — the same rule
        // EmitButVoidDefault follows, and for the same reason: when the success type is a union,
        // a bare case value as the default gives gcc "type mismatch in conditional expression".
        return $"({tmp}.is_failure ? {EmitAsType(ff.Default, TypeOf(ff))} : {tmp}.val)";
    }

    // Flattens `run A | run B | run C` into its stages (all must be `run` — the interpreter only
    // handles all-subprocess pipes in expression position; task pipes are the concurrency arc).
    private List<RunExpression> FlattenPipeStages(PipeExpression pipe)
    {
        var stages = new List<RunExpression>();
        void Walk(IExpression e)
        {
            if (e is PipeExpression p) { Walk(p.Left); Walk(p.Right); }
            else if (e is RunExpression r) stages.Add(r);
            else throw new CompilerException("only 'run … | run …' subprocess pipes are supported as a value (task pipes are deferred to the concurrency arc).");
        }
        Walk(pipe);
        return stages;
    }

    // Whole-program pipe analysis: for every task pipe, propagate element types left-to-right (each
    // stage's input = the previous stage's output type) so a `for each x from the input` inside a
    // stage has a concrete C element type. A pure producer's input is null; every downstream stage's
    // input is its predecessor's output (defaulting to number when the output type can't be inferred,
    // preserving the number-only behavior). A function reused at two positions with conflicting input
    // element types is a clean CompilerException (the one-input-type-per-stage restricted form).
    private void AnalyzePipes(Program program)
    {
        var binds = new Dictionary<string, BindStatement>();
        void Collect(IReadOnlyList<IStatement> stmts)
        {
            foreach (var s in stmts)
            {
                if (s is BindStatement b && b.UntoType == null) binds[b.Name] = b;
                if (s is PullStatement ps) Collect(ps.Body);
                if (s is BindStatement nb) Collect(nb.Body);   // nested Binds can be pipe stages too
            }
        }
        Collect(program.Statements);
        foreach (var kv in binds) _namedFuncBodies[kv.Key] = kv.Value;   // for lambda-pipe element inference

        var pipes = new List<List<IExpression>>();
        void Scan(IReadOnlyList<IStatement> stmts)
        {
            foreach (var s in stmts)
            {
                if (s is PipeExpression pe && !FlattenPipeAll(pe).TrueForAll(x => x is RunExpression))
                    pipes.Add(FlattenPipeAll(pe));
                switch (s)
                {
                    case IfStatement iff:
                        foreach (var a in iff.Arms) Scan(a.Body);
                        if (iff.ElseBody != null) Scan(iff.ElseBody); break;
                    case WhileStatement w: Scan(w.Body); break;
                    case RepeatUntilStatement ru: Scan(ru.Body); break;
                    case ForEachStatement fe: Scan(fe.Body); break;
                    case PullRabbitStatement pr: Scan(pr.Body); break;
                    case PullStatement pl: Scan(pl.Body); break;
                    case BindStatement bd: Scan(bd.Body); break;
                    case TryStatement t: Scan(t.Body); if (t.FailureHandler != null) Scan(t.FailureHandler); break;
                    case WithOpenStatement wo: Scan(wo.Body); break;
                    case LaunchTaskStatement lt: Scan(lt.Body); break;
                }
            }
        }
        Scan(program.Statements);

        static bool TypeEq(CufetType? a, CufetType? b) => (a, b) switch
        {
            (null, null) => true,
            (null, _) or (_, null) => false,
            _ => a!.Equals(b),
        };
        void SetInput(string name, CufetType? elem)
        {
            if (_stageInputElem.TryGetValue(name, out var prev))
            {
                if (!TypeEq(prev, elem))
                    throw new CompilerException(
                        $"pipe stage '{name}' is used with two different input element types — a function can be a pipe stage for one element type only (this slice).");
            }
            else _stageInputElem[name] = elem;
        }

        foreach (var stages in pipes)
        {
            CufetType? cur = null;   // input to the first stage (a producer) is nothing
            for (int i = 0; i < stages.Count; i++)
            {
                bool last = i == stages.Count - 1;
                switch (stages[i])
                {
                    case VariableReference vr:   // a NAMED stage records its input; propagate its output
                        SetInput(vr.Name, cur);
                        if (!last) cur = binds.TryGetValue(vr.Name, out var b) ? (InferStageOutput(b, cur) ?? TNumber) : null;
                        break;
                    case LambdaLiteral lam:      // a lambda has no name to record, but MUST propagate its
                        if (!last) cur = InferStageOutput(lam.Parameters, lam.Body, cur) ?? TNumber;  // output so a NAMED stage after it gets the right input type
                        break;
                    default: i = stages.Count; break;   // stop at anything else
                }
            }
        }
    }

    private CufetType? InferStageOutput(BindStatement bind, CufetType? inputElem) =>
        InferStageOutput(bind.Parameters, bind.Body, inputElem);

    // Infers a pipe stage's OUTPUT element type = the type of its first `output <expr>` (with the
    // input iterator bound to `inputElem`). Best-effort over the common stage shapes; returns null
    // (→ caller defaults to number) if it can't be determined. Works for named stages and lambda
    // stages (same body shape). Saves/restores _varTypes.
    private CufetType? InferStageOutput(IReadOnlyList<(CufetType Type, string Name)> parameters, IReadOnlyList<IStatement> body, CufetType? inputElem)
    {
        var saved = new Dictionary<string, CufetType>(_varTypes);
        _varTypes.Clear();
        SeedSharedConstantTypes();
        foreach (var (pt, pn) in parameters) _varTypes[pn] = pt;
        CufetType? outType = null;
        void Walk(IReadOnlyList<IStatement> stmts)
        {
            foreach (var s in stmts)
            {
                if (outType != null) return;
                try
                {
                    switch (s)
                    {
                        case DefineStatement d:
                            var dt = TypeOf(d.Value); if (dt != null) _varTypes[d.Name] = dt; break;
                        case OutputStatement os: outType = TypeOf(os.Value); return;
                        case ForEachFromInputStatement fi:
                            if (inputElem != null) _varTypes[fi.IteratorName] = inputElem;
                            Walk(fi.Body); break;
                        case ForEachStatement fe: Walk(fe.Body); break;
                        case IfStatement iff:
                            foreach (var a in iff.Arms) Walk(a.Body);
                            if (iff.ElseBody != null) Walk(iff.ElseBody); break;
                        case WhileStatement w: Walk(w.Body); break;
                        case RepeatUntilStatement ru: Walk(ru.Body); break;
                    }
                }
                catch (CompilerException) { /* best-effort — leave outType null */ }
            }
        }
        Walk(body);
        _varTypes.Clear();
        foreach (var kv in saved) _varTypes[kv.Key] = kv.Value;
        return outType;
    }

    // Flattens a pipe into ALL its stage expressions (left-associative), without the all-`run`
    // restriction — used to tell a task pipe (function stages) from a subprocess pipe.
    private static List<IExpression> FlattenPipeAll(PipeExpression pipe)
    {
        var stages = new List<IExpression>();
        void Walk(IExpression e)
        {
            if (e is PipeExpression p) { Walk(p.Left); Walk(p.Right); }
            else stages.Add(e);
        }
        Walk(pipe);
        return stages;
    }

    // `for each <name> from the input: … Done.` — a pipe-stage consumer loop. Drains the stage's
    // (thread-local) input channel until it is closed-and-empty (recv → void), binding each value
    // to the iterator. Same shape as the delivery loop, over the implicit `cufet_pipe_in`. Numbers
    // only this slice. Stop → break, Skip → continue (the loop is a plain C `for(;;)`).
    //
    // ★ A loop in a function that can never be a stage — in no pipe, and never read as a value — is
    // the run-time stop the interpreter gives when it reaches one. GRAMMAR: "A stage used in no pipe
    // has an unchecked consumer loop", so its element type is unknown, and guessing a number wrote
    // C gcc refused once the body used it as anything else (2026-11-29 sweep). Outside any function
    // (main) it is the same stop.
    private void EmitForEachFromInput(StringBuilder sb, ForEachFromInputStatement fi, string indent)
    {
        if (_currentPipeInputElem == null && _neverAStage)
        {
            sb.AppendLine($"{indent}{{ fprintf(stderr, \"%s\\n\", \"'for each from the input' used outside of a pipe on line {fi.Line} — this loop can only appear inside a function that is used as a pipe stage.\"); exit(1); }}");
            return;
        }
        _usesConcurrency = true;
        var elem = _currentPipeInputElem ?? TNumber;   // resolved by AnalyzePipes for this stage
        RegisterChanElem(elem, isTop: true);
        string ec = EmitCType(elem);
        string raw   = fi.IteratorName;
        string it    = MangleName(raw);
        string inner = indent + "    ";
        int id = _freshId++;
        sb.AppendLine($"{indent}for (;;) {{");
        sb.AppendLine($"{inner}void* cf_pe{id} = NULL; int cf_ph{id} = cufet_chan_recv(cufet_pipe_in, &cf_pe{id});");
        sb.AppendLine($"{inner}if (cf_ph{id} < 0) {{ cufet_checkpoint(); break; }}");   // interrupted while blocked
        sb.AppendLine($"{inner}if (cf_ph{id} == 0) break;");                            // stream closed → done
        sb.AppendLine($"{inner}{ec} {it} = {ChanArenaCopy(elem)}(cf_pe{id}); {ChanFreeEnv(elem)}(cf_pe{id});");
        var saved = _varTypes.TryGetValue(raw, out var st) ? st : null;
        _varTypes[raw] = elem;
        EmitLoopBody(sb, fi.Body, inner);   // loop-body scope: file/exc/unmaker depths for Stop/Skip + per-iteration unmakers
        if (saved != null) _varTypes[raw] = saved; else _varTypes.Remove(raw);
        sb.AppendLine($"{indent}}}");
    }

    // A bare `s0 | s1 | … | sN.` task pipe (function stages). Each stage runs as its own thread,
    // adjacent stages share a channel (stage i's output = stage i+1's input); a stage closes its
    // output on return, so completion cascades down the pipe. Self-contained + structured: the pipe
    // spawns every stage, JOINS them all, then frees the channels — no enclosing rabbit needed (the
    // interpreter's task pipes are top-level too). Values stream FIFO, so a linear pipe's observable
    // output is deterministic and matches the interpreter's buffered-sequential order.
    private void EmitTaskPipe(StringBuilder sb, List<IExpression> stages, string indent)
    {
        _usesConcurrency = true;
        // Each stage is a CLOSURE VALUE {fn: void(*)(void* env), env}: a named function → {thunk, NULL}
        // (the CL.1 value thunk), a lambda → {cv_clos, env} (CL.2). The runner calls fn(env). Every
        // stage's signature is `void given ()` → the same cfn struct.
        foreach (var st in stages)
            if (!(TypeOf(st) is FunctionType))
                throw new CompilerException("a task-pipe stage must be a function (a named function or a lambda).");

        int n = stages.Count;
        int id = _freshId++;
        string inner = indent + "    ";

        // Element chain: each stage's INPUT element type (null for the producer) = its predecessor's
        // output, inferred forward for named AND lambda stages (so a lambda TEXT-pipe stage streams
        // text, not number). Defaults to number when un-inferrable — the number-only behavior.
        var stageIn = new CufetType?[n];
        CufetType? cur = null;
        for (int i = 0; i < n; i++)
        {
            stageIn[i] = cur;
            if (i < n - 1)
                cur = stages[i] switch
                {
                    VariableReference vr when _namedFuncBodies.TryGetValue(vr.Name, out var b) => InferStageOutput(b, cur) ?? TNumber,
                    LambdaLiteral lam => InferStageOutput(lam.Parameters, lam.Body, cur) ?? TNumber,
                    _ => TNumber,
                };
        }

        sb.AppendLine($"{indent}{{");

        // Materialize each stage's closure value first (a lambda's env alloc adds preemits to flush).
        // For a LAMBDA stage, set the pipe input element type so its `for each from the input` gets the
        // right C element type (a named stage picks it up in EmitBind from _stageInputElem).
        var stageVars = new List<string>();
        for (int i = 0; i < n; i++)
        {
            string cfn = RegisterFuncStruct((FunctionType)TypeOf(stages[i]));
            var savedPipeIn = _currentPipeInputElem;
            if (stages[i] is LambdaLiteral) _currentPipeInputElem = stageIn[i];
            string val = EmitExpr(stages[i]);
            _currentPipeInputElem = savedPipeIn;
            FlushPreEmits(sb, inner);
            string sv = $"cf_pstg{id}_{i}";
            sb.AppendLine($"{inner}{cfn} {sv} = {val};");
            stageVars.Add(sv);
        }

        sb.AppendLine($"{inner}cufet_chan* cf_pch{id}[{n - 1}];");
        // Channel j (stage j → stage j+1) carries stage j+1's input element type; give it that type's
        // freeval so pending envelopes free on teardown.
        for (int j = 0; j < n - 1; j++)
        {
            var chElem = stageIn[j + 1] ?? TNumber;
            RegisterChanElem(chElem, isTop: true);
            sb.AppendLine($"{inner}cf_pch{id}[{j}] = cufet_chan_new({ChanFreeEnv(chElem)});");
        }
        sb.AppendLine($"{inner}pthread_t cf_pth{id}[{n}];");
        for (int i = 0; i < n; i++)
        {
            string inCh  = i == 0     ? "NULL" : $"cf_pch{id}[{i - 1}]";
            string outCh = i == n - 1 ? "NULL" : $"cf_pch{id}[{i}]";
            sb.AppendLine($"{inner}{{ cufet_pipe_arg* cf_pa = (cufet_pipe_arg*)malloc(sizeof(cufet_pipe_arg));");
            sb.AppendLine($"{inner}  cf_pa->in = {inCh}; cf_pa->out = {outCh}; cf_pa->fn = {stageVars[i]}.fn; cf_pa->env = {stageVars[i]}.env;");
            sb.AppendLine($"{inner}  pthread_create(&cf_pth{id}[{i}], NULL, cufet_pipe_stage, cf_pa); }}");
        }
        sb.AppendLine($"{inner}for (int cf_pj = 0; cf_pj < {n}; cf_pj++) pthread_join(cf_pth{id}[cf_pj], NULL);");
        sb.AppendLine($"{inner}for (int cf_pf = 0; cf_pf < {n - 1}; cf_pf++) cufet_chan_free(cf_pch{id}[cf_pf]);");
        sb.AppendLine($"{indent}}}");
    }

    /// <summary>A <c>series of series of text</c>: a pipe of programs, built when the program runs.</summary>
    private static bool IsPipeList(CufetType type) =>
        type is SeriesType { ElementType: SeriesType { ElementType: var element } } && element == TText;

    /// <summary>
    /// <c>run &lt;series of series of text&gt;</c>: unpacks the list into the arrays
    /// cufet_run_pipeline takes, each inner series a program's argv, and runs it as a written pipe.
    /// </summary>
    /// <remarks>
    /// ⚠ A list that names nothing to run is a failure, worded as the interpreter's RunPipeList
    /// words it, and found before anything starts: an empty list, or the first empty program.
    /// Unpacked inline rather than in the runtime, because the series structs are named per program.
    /// </remarks>
    private void EmitRunListRaw(RunExpression run, bool live, string raw, string cfl, string cr,
                                string fErr, string fExit, string fOut, int id)
    {
        string outer = RegisterSeriesStruct(new SeriesType(new SeriesType(TText)));
        string inner = RegisterSeriesStruct(new SeriesType(TText));
        _preEmits.Add($"{outer}* cf_pl{id} = {EmitExpr(run.Program)};");
        _preEmits.Add(run.Input == null
            ? $"const char* cf_pin{id} = NULL;"
            : $"const char* cf_pin{id} = {EmitExpr(run.Input)};");
        var b = new StringBuilder();
        b.Append($"{cfl} {raw} = {{0}}; {{ const char* cf_so{id}; const char* cf_se{id}; int cf_ex{id}; CufetFailure cf_e{id}; ");
        b.Append($"int cf_pn{id} = cf_pl{id}->len; const char* cf_pmiss{id} = cf_pn{id} == 0 ? \"a pipe from a list has no programs in it\" : NULL; ");
        b.Append($"const char** cf_pgs{id} = (const char**)cufet_arena_alloc(sizeof(char*) * (size_t)(cf_pn{id} + 1)); ");
        b.Append($"char*** cf_avs{id} = (char***)cufet_arena_alloc(sizeof(char**) * (size_t)(cf_pn{id} + 1)); ");
        b.Append($"for (int cf_pi{id} = 0; cf_pi{id} < cf_pn{id} && !cf_pmiss{id}; cf_pi{id}++) {{ ");
        b.Append($"{inner}* cf_ps{id} = cf_pl{id}->data[cf_pi{id}]; ");
        b.Append($"if (cf_ps{id}->len == 0) {{ char* cf_pm{id} = (char*)cufet_arena_alloc(64); snprintf(cf_pm{id}, 64, \"program %d of the pipe has no name\", cf_pi{id} + 1); cf_pmiss{id} = cf_pm{id}; break; }} ");
        b.Append($"char** cf_pa{id} = (char**)cufet_arena_alloc(sizeof(char*) * (size_t)(cf_ps{id}->len + 1)); ");
        b.Append($"for (int cf_pj{id} = 0; cf_pj{id} < cf_ps{id}->len; cf_pj{id}++) cf_pa{id}[cf_pj{id}] = (char*)cf_ps{id}->data[cf_pj{id}]; ");
        b.Append($"cf_pa{id}[cf_ps{id}->len] = (char*)0; cf_pgs{id}[cf_pi{id}] = cf_pa{id}[0]; cf_avs{id}[cf_pi{id}] = cf_pa{id}; }} ");
        b.Append($"if (cf_pmiss{id}) {{ {raw}.is_failure = 1; {raw}.message = cf_pmiss{id}; {raw}.category = \"not-found\"; }} ");
        b.Append($"else if (cufet_run_pipeline(cf_pn{id}, cf_pgs{id}, (char* const* const*)cf_avs{id}, cf_pin{id}, {(live ? 1 : 0)}, &cf_so{id}, &cf_se{id}, &cf_ex{id}, &cf_e{id})) {{ ");
        b.Append($"{raw}.is_failure = 0; {raw}.val = ({cr}){{ .{fErr} = cf_se{id}, .{fExit} = cufet_dec_from_ll(cf_ex{id}), .{fOut} = cf_so{id} }}; ");
        b.Append($"}} else {{ {raw}.is_failure = 1; {raw}.message = cf_e{id}.message; {raw}.category = cf_e{id}.category; }} ");
        b.Append("}");
        _preEmits.Add(b.ToString());
    }

    // Builds the raw fallible run result (a `cfl` of the run-result record). A single `run` runs the
    // command; a pipe runs every stage at once through cufet_run_pipeline, each one's output handed
    // to the next as it comes (matching the interpreter): stderr in stage order, rightmost-nonzero
    // exit (pipefail) from the stages that ended on their own, final stdout. `live` is the statement
    // form, whose output and errors go straight out and are not kept. A LAUNCH failure of any stage
    // becomes the `or failure`; a ran-but-nonzero command is a success record.
    private string EmitRunRaw(IExpression expr, bool live = false)
    {
        string cr   = RegisterRecordStruct(RunResultRecordType);
        string cfl  = RegisterFailableStruct(new FailureType(RunResultRecordType));
        string fErr = MangleName("errors"), fExit = MangleName("exit-code"), fOut = MangleName("output");
        int id = _freshId++;
        string raw = $"cf_run{id}";
        var stages = expr is PipeExpression pipe ? FlattenPipeStages(pipe) : new List<RunExpression> { (RunExpression)expr };

        // `run <series of series of text>`: the whole pipe is a list, known only when it runs.
        if (stages.Count == 1 && IsPipeList(TypeOf(stages[0].Program)))
        {
            EmitRunListRaw(stages[0], live, raw, cfl, cr, fErr, fExit, fOut, id);
            return raw;
        }

        // Emit each stage's program + argv temps as separate preemit lines first (their operands
        // may add their own preemits), then the one run/chain block referencing those temps.
        var progVars = new List<string>();
        for (int s = 0; s < stages.Count; s++)
        {
            string pg = $"cf_pg{id}_{s}";
            _preEmits.Add($"const char* {pg} = {EmitExpr(stages[s].Program)};");
            EmitRunArgv(pg, stages[s].Args, stages[s].ArgsSeries, $"cf_av{id}_{s}");
            progVars.Add(pg);
            // ⚠ NULL when nothing feeds this stage, which is not the same as feeding it "". NULL
            // leaves the child reading whatever this program reads; "" hands it an immediate
            // end-of-input. `with input ""` must mean the second, so the distinction is carried.
            _preEmits.Add(stages[s].Input == null
                ? $"const char* cf_in{id}_{s} = NULL;"
                : $"const char* cf_in{id}_{s} = {EmitExpr(stages[s].Input!)};");
        }

        var b = new StringBuilder();
        b.Append($"{cfl} {raw} = {{0}}; {{ const char* cf_so{id}; const char* cf_se{id}; int cf_ex{id}; CufetFailure cf_e{id}; ");
        if (stages.Count == 1 && stages[0].WithTerminal)
        {
            // ★★ The launching statement's call, asking for the exit code it discards. The child
            // gets this program's own descriptors, so there is nothing to capture — `output` and
            // `errors` are empty BECAUSE they went to the terminal, which is the same fact the
            // interpreter's record states. Only `exit-code` carries anything.
            b.Append($"(void)cf_so{id}; (void)cf_se{id}; ");
            b.Append($"if (cufet_run_inherit({progVars[0]}, cf_av{id}_0, &cf_e{id}, &cf_ex{id})) {{ ");
            b.Append($"{raw}.is_failure = 0; {raw}.val = ({cr}){{ .{fErr} = \"\", .{fExit} = cufet_dec_from_ll(cf_ex{id}), .{fOut} = \"\" }}; ");
            b.Append($"}} else {{ {raw}.is_failure = 1; {raw}.message = cf_e{id}.message; {raw}.category = cf_e{id}.category; }} ");
        }
        else if (stages.Count == 1)
        {
            b.Append($"if (cufet_run_capture({progVars[0]}, cf_av{id}_0, cf_in{id}_0, &cf_so{id}, &cf_se{id}, &cf_ex{id}, &cf_e{id})) {{ ");
            b.Append($"{raw}.is_failure = 0; {raw}.val = ({cr}){{ .{fErr} = cf_se{id}, .{fExit} = cufet_dec_from_ll(cf_ex{id}), .{fOut} = cf_so{id} }}; ");
            b.Append($"}} else {{ {raw}.is_failure = 1; {raw}.message = cf_e{id}.message; {raw}.category = cf_e{id}.category; }} ");
        }
        else
        {
            string programs = string.Join(", ", progVars);
            string argvs    = string.Join(", ", Enumerable.Range(0, stages.Count).Select(s => $"cf_av{id}_{s}"));
            b.Append($"const char* cf_pgs{id}[] = {{ {programs} }}; char* const* cf_avs{id}[] = {{ {argvs} }}; ");
            b.Append($"if (cufet_run_pipeline({stages.Count}, cf_pgs{id}, cf_avs{id}, cf_in{id}_0, {(live ? 1 : 0)}, &cf_so{id}, &cf_se{id}, &cf_ex{id}, &cf_e{id})) {{ ");
            b.Append($"{raw}.is_failure = 0; {raw}.val = ({cr}){{ .{fErr} = cf_se{id}, .{fExit} = cufet_dec_from_ll(cf_ex{id}), .{fOut} = cf_so{id} }}; ");
            b.Append($"}} else {{ {raw}.is_failure = 1; {raw}.message = cf_e{id}.message; {raw}.category = cf_e{id}.category; }} ");
        }
        b.Append("}");
        _preEmits.Add(b.ToString());
        return raw;
    }
}
