using System.Text;
using Cufet.Interpreter;
using Cufet.Lexer;

namespace Cufet.Compiler;

/// <summary>Every expression, lowered to C</summary>
/// <remarks>
/// <para>Every expression, lowered to C — operators, conversions, text and file and range reads, literals, and the C type each Cufet type becomes.</para>
/// <para>
/// ★ One class across several files, carved along the boundaries the generator already drew
/// for itself — these were its own section banners, not lines chosen by whoever split it. The
/// state they all share (the struct registries, the arena depth, the pre-emit buffer) stays in
/// <c>CodeGenerator.cs</c>, because it is what the halves talk to each other through.
/// </para>
/// </remarks>
public sealed partial class CodeGenerator
{
    // ── TCAP — can anything OUTSIDE the task tell that the write happened? ─────────────────────
    //
    // A write to a capture is dead compiled (the task holds its own copy) and live interpreted (the
    // task shares the enclosing binding). Those two answers differ only if something afterwards
    // LOOKS at the binding. When nothing does, both backends print exactly the same thing and the
    // write is simply discarded — safe to compile, and worth saying out loud rather than refusing.
    //
    // ★ The test is deliberately blunt: ANY mention of the name anywhere in the program outside this
    // task's own body counts as an observation — a read, a write, a mention inside another rabbit,
    // a mention on a branch that never runs. Over-approximating is the whole safety argument. Being
    // wrong can only keep a refusal that was not strictly necessary; it can never let a divergence
    // through, because a name this says nothing about is a name nothing else touches.
    // Emits a call's arguments against the callee's declared parameter types, so a value narrower
    // than its slot is widened on the way in — the same coercion a field set or a series element
    // already gets. Falls back to a plain emit when the signature is unknown (a call through a
    // variable), which is the pre-existing behavior and no worse than it was. A method's
    // arguments go through EmitArgsAsMethodParams, below.
    private IEnumerable<string> EmitArgsAsParams(string funcName, IReadOnlyList<IExpression> args)
    {
        _funcTypes.TryGetValue(funcName, out var signature);
        var paramTypes = signature?.ParameterTypes;

        for (int i = 0; i < args.Count; i++)
            yield return paramTypes is not null && i < paramTypes.Count
                ? EmitAsType(args[i], paramTypes[i])
                : EmitExpr(args[i]);
    }

    // The same for a method, whose parameters are on its declaration in the owner's definition.
    // Emitting them raw handed a plain `5` to a `(number or text)` parameter: the interpreter ran
    // it, and gcc refused the C.
    private List<string> EmitArgsAsMethodParams(string owner, string method, IReadOnlyList<IExpression> args)
    {
        var parameters = _objectDefs[owner].Methods.First(m => m.Name == method).Parameters;
        return args.Select((arg, i) => i < parameters.Count ? EmitAsType(arg, parameters[i].Type) : EmitExpr(arg)).ToList();
    }

    // ★ C leaves the order of a call's arguments open — gcc works them out last first — while the
    // interpreter goes left to right. So where two or more operands could do something, each is
    // bound to a temporary first, in the order written, and `build` is handed the temporaries.
    // `__auto_type` names each without emitting it twice, which matters for an operand that jumps
    // to a Try's handler. A literal or a plain name is left in place: no call can change a local,
    // since a closure captures a snapshot, so where it is read does not matter.
    //
    // ★ `pastedTwice`: `build` writes an operand into its C more than once — a series is read for
    // its length and again for its item — so even ONE operand that does something is bound, or it
    // would do it twice. `Item 1 of cast row on (c) becomes 10` called `row` twice until 2026-10-24.
    //
    // ★ Not every node's operands go in the order written: the interpreter works out the thing
    // operated on first — `replace a with b in t` works out `t` first, `the entry for k in m`
    // works out `m` — so each caller hands its operands over in the interpreter's order.
    private string InOrder(IReadOnlyList<IExpression> operands, IReadOnlyList<string> emitted,
                           Func<IReadOnlyList<string>, string> build, bool pastedTwice = false)
    {
        static bool OrderFree(IExpression e) =>
            e is NumberLiteral or StringLiteral or BooleanLiteral or VoidLiteral or VariableReference;
        if (operands.Count(e => !OrderFree(e)) < (pastedTwice ? 1 : 2)) return build(emitted);
        var bound = new StringBuilder("({ ");
        var names = new List<string>();
        for (int i = 0; i < emitted.Count; i++)
        {
            if (i < operands.Count && OrderFree(operands[i])) { names.Add(emitted[i]); continue; }
            string tmp = $"cf_q{_freshId++}";
            bound.Append($"__auto_type {tmp} = {emitted[i]}; ");
            names.Add(tmp);
        }
        return bound.Append(build(names)).Append("; })").ToString();
    }

    // Is `name` bound by a Bind ANYWHERE in the program? Used only to tell an unresolved call that
    // is a typo from one that is a forward reference, so each gets the message that fits it. The
    // question is deliberately coarse — it decides which sentence to print, never what to emit.
    private bool IsBoundSomewhere(string name)
    {
        bool found = false;

        void Walk(object? node)
        {
            if (found || node is null) return;

            switch (node)
            {
                case BindStatement b when b.Name == name: found = true; return;
                case string: return;

                case System.Runtime.CompilerServices.ITuple tup:
                    for (int i = 0; i < tup.Length && !found; i++) Walk(tup[i]);
                    return;

                case System.Collections.IEnumerable en:
                    foreach (var item in en) { Walk(item); if (found) return; }
                    return;
            }

            // The same reflection descend the walks above use, so a new AST node needs no arm here.
            foreach (var prop in AstShape.PartsOf(node))
            {
                Walk(prop.GetValue(node));
                if (found) return;
            }
        }

        Walk(_program?.Statements);
        return found;
    }


    // Infers a named task's result type from its returns — mirrors the checker's inference so the
    // heap-bridge C type matches. Scans nested control flow (but not nested tasks). A `return void`
    // makes the result voidable; a `return a failure …` makes it fallible; both compose. Task-body
    // LOCALS are tracked as the walk proceeds (a `return b` where `b` is a locally-defined series/
    // object needs `b`'s type to resolve — captured vars are already in _varTypes; restored after).
    private CufetType? InferTaskResultType(IReadOnlyList<IStatement> body)
    {
        bool hasFailure = false, hasVoid = false;
        CufetType? valueType = null;
        var saved = new Dictionary<string, CufetType>(_varTypes);
        void Walk(IReadOnlyList<IStatement> stmts)
        {
            foreach (var s in stmts)
                switch (s)
                {
                    case DefineStatement d:
                        var dt = d.DeclaredType ?? TypeOf(d.Value); if (dt != null) _varTypes[d.Name] = dt; break;
                    case ReturnStatement { Value: null }: break;               // bare void early-exit
                    case ReturnStatement { Value: FailureLiteral }: hasFailure = true; break;
                    case ReturnStatement { Value: VoidLiteral }: hasVoid = true; break;
                    case ReturnStatement r: valueType ??= TypeOf(r.Value!); break;
                    case IfStatement iff:
                        foreach (var a in iff.Arms) Walk(a.Body);
                        if (iff.ElseBody != null) Walk(iff.ElseBody);
                        break;
                    case WhileStatement w: Walk(w.Body); break;
                    case RepeatUntilStatement ru: Walk(ru.Body); break;
                    case ForEachStatement fe: Walk(fe.Body); break;
                    case PullRabbitStatement pr: Walk(pr.Body); break;
                    case PullStatement pl: Walk(pl.Body); break;
                    case JudgeStatement jd:
                        foreach (var a in jd.Arms) Walk(a.Body);
                        if (jd.OtherwiseBody != null) Walk(jd.OtherwiseBody);
                        break;
                    // ⚠⚠ A Try was MISSED here, and it made the compiler refuse a program the
                    // interpreter ran. A task whose only `return a failure` sits in a handler came
                    // out typed `number` rather than `number or failure`, so the failure literal
                    // reached EmitAsType with a non-failable target and died as "'a failure' is only
                    // valid where a 'T or failure' is expected". Judge and Pull were missing for the
                    // same reason; the rule is that every statement which can CONTAIN a return has
                    // to be walked, and three of them were not.
                    case TryStatement ts:
                        Walk(ts.Body);
                        if (ts.FailureHandler   != null) Walk(ts.FailureHandler);
                        if (ts.ExceptionHandler != null) Walk(ts.ExceptionHandler);
                        break;
                    // Nested LaunchTaskStatement bodies own their own returns — do not descend.
                }
        }
        Walk(body);
        _varTypes.Clear();
        foreach (var kv in saved) _varTypes[kv.Key] = kv.Value;
        if (valueType == null && !hasFailure && !hasVoid) return null;   // fire-and-forget (void)
        CufetType t = valueType ?? TNumber;
        if (hasVoid) t = new VoidableType(t);
        if (hasFailure) t = new FailureType(t);
        return t;
    }

    // `the awaited result of <name>` — join the named task once (guarded so a re-await is a cheap
    // read of the cached result), copy the heap-bridged result into the awaiter + free the bridge,
    // and mark the slot joined so the rabbit's Done. teardown won't re-join it. The stored value is
    // then yielded; if the task is fallible it flows through the standard fallible machinery so
    // Try / but-on-failure / propagate compose exactly as for a fallible call.
    private string EmitAwaitedResult(AwaitedResultExpression are)
    {
        string raw = EmitAwaitedRaw(are, out var info);
        if (info.ResultType is FailureType ft)
            return EmitFallibleCheckGoto(raw, RegisterFailableStruct(ft));
        return raw;
    }

    // Emits the guarded join + result-cache preemit and returns the stored-result C var (a cfl/cvd/
    // scalar). Shared by EmitAwaitedResult (bare / in-Try) and EmitFallibleRaw (but-on-failure /
    // propagate), mirroring how file-read fallibility is factored.
    private string EmitAwaitedRaw(AwaitedResultExpression are, out (string Ctx, string ResultCType, CufetType? ResultType) info)
    {
        _usesConcurrency = true;
        if (are.Task is not VariableReference vr || !_taskInfos.TryGetValue(vr.Name, out info))
            throw new CompilerException("'the awaited result of' requires a named task declared with 'Have rabbit start a task as <name>:'.");
        var resultType = info.ResultType ?? TNumber;
        string box = MangleName(vr.Name);
        string rc  = EmitCType(resultType);
        int aid = _freshId++;

        // Wait on the task's result box, then DEEP-COPY the envelope into THIS awaiter's arena.
        // The box keeps owning the envelope — the rabbit's Done. frees it — so several awaiters, in
        // the rabbit body or in other tasks, can each take their own copy. Copying rather than
        // sharing is not a choice: arenas are thread-local, so a value is only usable here once it
        // is in this thread's arena.
        //
        // `box` resolves to the spawn-site variable in the rabbit body and to the captured alias
        // inside a task — the same name in both, which is why this emits one expression.
        //
        // INT.1 — an interrupted task is abandoned at its landing pad and publishes nothing, and an
        // interrupted awaiter stops waiting; both surface as NULL. There is no sensible value to
        // await then, and the interrupt is meant for this thread too, so check in.
        //
        // ⚠⚠ A FAULTED task also publishes nothing, and this branch used to treat it as an
        // interrupt: it zeroed the result and handed the awaiter a fabricated 0 to compute with,
        // while the interpreter propagated the fault at the same point. Ask the box which ending
        // it was. Taking the fault also marks the box READ — the awaiter owns this failure now,
        // so the rabbit's Done. must not announce it a second time.
        _preEmits.Add($"{rc} cf_ares{aid}; {{ void* cf_ar = cufet_rbox_await({box}); " +
                    $"if (cf_ar) cf_ares{aid} = {ChanArenaCopy(resultType)}(cf_ar); " +
                    $"else {{ char* cf_af{aid} = cufet_rbox_take_fault({box}); if (cf_af{aid}) cufet_raise(cf_af{aid}); cufet_checkpoint(); memset(&cf_ares{aid}, 0, sizeof cf_ares{aid}); }} }}");
        return $"cf_ares{aid}";
    }

    // Collects referenced variable names (refs) and locally-defined/iterated/parameter names (defs) in
    // a statement OR expression subtree — used for task-capture and closure free-variable analysis.
    // A generic reflection walk over the AST (records + tuple-wrapped children) so NO node form is
    // missed (closures capture arbitrary values; an undiscovered ref would be an undeclared C var).
    // Binding forms (Define/ForEach/lambda/nested-Bind params) contribute defs so their bodies' refs
    // to them aren't counted as free. Free vars = refs − defs (computed by the caller).

    // <fallible> or pass the failure off — on failure, return it from the enclosing (fallible)
    // function immediately; on success, the plain value.
    private string EmitFailurePropagate(FailurePropagate fp)
    {
        var (cflName, rawExpr) = EmitFallibleRaw(fp.Fallible, TypeOf(fp));
        string tmp = $"cf_fp{_freshId++}";
        _preEmits.Add($"{cflName} {tmp} = {rawExpr};");
        string enclosing = _currentReturnType is FailureType ft
            ? RegisterFailableStruct(ft)
            : throw new CompilerException("'or pass the failure off' requires the enclosing function to return 'T or failure'.");
        // ESC.3: only the message/category cross this return, so move them out to the frame's base
        // arena and then genuinely reclaim every rabbit region this propagation jumps out of.
        _preEmits.Add($"if ({tmp}.is_failure) {{ {ArenaStrCopyTo(0, $"{tmp}.message", $"{tmp}.category")}{UnwindTo(FrameExit)}return (({enclosing}){{ .is_failure = 1, .message = {tmp}.message, .category = {tmp}.category }}); }}");
        return $"{tmp}.val";
    }

    // converted to text — number formats to a fresh arena string; fact → static "true"/"false";
    // text is a no-op. (The type checker restricts the operand to these, a chase and a series.)
    private string EmitTextConvert(TextConvert tc) => TypeOf(tc.Value) switch
    {
        NumberType => $"cufet_text_from_dec({EmitExpr(tc.Value)})",
        FactType   => $"({EmitExpr(tc.Value)} ? \"true\" : \"false\")",
        TextType   => EmitExpr(tc.Value),
        BitsType   => EmitBitsToText(tc),
        // ★★ The explicit COPY. UTF-32 in the buffer becomes UTF-8 here, once, at the end — which
        // is what turns the quadratic build into a linear one. The buffer lives on, independent.
        ChaseType  => $"cufet_chase_text({EmitExpr(tc.Value)})",
        SeriesType st => SeriesText(EmitExpr(tc.Value), st, 0),
        var t => throw new CompilerException($"'converted to text' of a '{FormatTypeName(t)}' is not yet supported by the compiler.")
    };

    // A series as the text `State` prints for it, `(pear, fig)`: each element's text, measured, then
    // copied into one arena string. Inline rather than a helper, so a series of series nests by
    // depth — the depth keeps the inner names from shadowing the outer ones they read.
    private string SeriesText(string value, SeriesType st, int depth)
    {
        string d = depth.ToString();
        string at = $"cf_ts{d}->data[cf_ti{d}]";
        string element = st.ElementType switch
        {
            NumberType => $"cufet_text_from_dec({at})",
            FactType   => $"({at} ? \"true\" : \"false\")",
            TextType   => at,
            BitsType   => $"({{ char* cf_tb{d} = (char*)cufet_arena_alloc(80); cufet_format_bits(cf_tb{d}, 80, {at}); cf_tb{d}; }})",
            SeriesType inner => SeriesText(at, inner, depth + 1),
            var t => throw new CompilerException($"'converted to text' of a series of '{FormatTypeName(t)}' is not yet supported by the compiler.")
        };
        return $"({{ {RegisterSeriesStruct(st)}* cf_ts{d} = {value}; int cf_tn{d} = cf_ts{d}->len; "
             + $"char** cf_tp{d} = (char**)cufet_arena_alloc((size_t)(cf_tn{d} > 0 ? cf_tn{d} : 1) * sizeof(char*)); size_t cf_tl{d} = 2; "
             + $"for (int cf_ti{d} = 0; cf_ti{d} < cf_tn{d}; cf_ti{d}++) {{ cf_tp{d}[cf_ti{d}] = {element}; cf_tl{d} += strlen(cf_tp{d}[cf_ti{d}]) + (cf_ti{d} > 0 ? 2 : 0); }} "
             + $"char* cf_to{d} = (char*)cufet_arena_alloc(cf_tl{d} + 1); char* cf_tw{d} = cf_to{d}; *cf_tw{d}++ = '('; "
             + $"for (int cf_ti{d} = 0; cf_ti{d} < cf_tn{d}; cf_ti{d}++) {{ if (cf_ti{d} > 0) {{ *cf_tw{d}++ = ','; *cf_tw{d}++ = ' '; }} "
             + $"size_t cf_tk{d} = strlen(cf_tp{d}[cf_ti{d}]); memcpy(cf_tw{d}, cf_tp{d}[cf_ti{d}], cf_tk{d}); cf_tw{d} += cf_tk{d}; }} "
             + $"*cf_tw{d}++ = ')'; *cf_tw{d} = 0; cf_to{d}; }})";
    }

    // A bits value converts to the text it displays as — "0xFF", prefix and all. Formatted into
    // an arena buffer, since the result is an ordinary Cufet text from here on.
    private string EmitBitsToText(TextConvert tc)
    {
        int id = _freshId++;
        _preEmits.Add($"char* cf_bt{id} = (char*)cufet_arena_alloc(80); " +
                    $"cufet_format_bits(cf_bt{id}, 80, {EmitExpr(tc.Value)});");
        return $"cf_bt{id}";
    }

    // converted to number. From bits this is TOTAL — 64 bits always fits a 96-bit mantissa — so
    // it yields a plain number. From text it may simply not be one, hence the voidable.
    private string EmitNumberConvert(NumberConvert nc)
    {
        if (TypeOf(nc.Value) is BitsType)
            return $"cufet_bits_to_number({EmitExpr(nc.Value)})";

        string cvd = RegisterVoidableStruct(new VoidableType(TNumber));
        string s = EmitExpr(nc.Value);
        int id = _freshId++;
        _preEmits.Add($"CufetDec cf_pn{id}; int cf_pnok{id} = cufet_parse_number({s}, &cf_pn{id});");
        return $"(cf_pnok{id} ? ({cvd}){{ .has = 1, .val = cf_pn{id} }} : ({cvd}){{ .has = 0 }})";
    }

    // the position of <sub> in <text> → voidable number (1-based; void when not found).
    private string EmitTextFind(TextFind tf)
    {
        string cvd = RegisterVoidableStruct(new VoidableType(TNumber));
        int id = _freshId++;
        // ★ In place, not hoisted ahead of the statement: hoisted, it ran before every operand
        // written to its left. The substring first, then the text — the interpreter's order.
        return InOrder(new[] { tf.Substring, tf.Text }, new[] { EmitExpr(tf.Substring), EmitExpr(tf.Text) },
            both => $"({{ int cf_fd{id} = cufet_str_find({both[1]}, {both[0]}); "
                  + $"cf_fd{id} ? ({cvd}){{ .has = 1, .val = cufet_dec_from_ll(cf_fd{id}) }} : ({cvd}){{ .has = 0 }}; }})");
    }

    // `<text> split by <delim>` → a series of text (arena series of arena substrings). Matches
    // the interpreter's C# string.Split(string): N delimiter hits → N+1 parts, empties kept,
    // trailing/leading delimiter → empty parts, delimiter-not-found → single whole-string element.
    // `range A to B [counting by S]` in VALUE position — materialize it as a series of number.
    // Only the for-each form was ever emitted, so `Define halves as range 1 to 2 counting by 0.5.`
    // (a REFERENCE example) did not compile. The loop below mirrors EmitForEachRange exactly —
    // direction taken from start-vs-end, step defaulting to 1 — so the two forms cannot drift
    // apart: iterating a range and materializing it must produce the same numbers.
    private string EmitRangeSeries(RangeExpression range)
    {
        string name      = RegisterSeriesStruct(new SeriesType(TNumber));
        string startExpr = EmitExpr(range.Start);
        string endExpr   = EmitExpr(range.End);
        string stepExpr  = range.Step != null ? EmitExpr(range.Step) : "cufet_dec_from_ll(1)";
        int id = _freshId++;
        string tmp = $"cs_{id}", s = $"cf_rs{id}", e = $"cf_re{id}",
                st = $"cf_rt{id}", d = $"cf_rd{id}", it = $"cf_ri{id}";
        _preEmits.Add($"{name}* {tmp} = {name}_new();");
        _preEmits.Add(
            $"{{ CufetDec {s} = {startExpr}; CufetDec {e} = {endExpr}; CufetDec {st} = {stepExpr}; " +
            $"{RangeStepGuard(st, range.Line)}" +
            // ⚠ Ascending or EMPTY, matching the loop form and the interpreter — see
            // EvaluateRangeExpr for why the inferred direction went.
            $"int {d} = 1; for (CufetDec {it} = {s}; {d} && cufet_cmp({it}, {e}) <= 0; " +
            $"{d} = cufet_range_next(&{it}, {st})) {name}_append({tmp}, {it}); }}");
        return tmp;
    }

    // A non-positive `counting by` step is a runtime error in the interpreter; compiled it would
    // spin forever, so raise the same catchable exception. A LITERAL zero never reaches here — the
    // shared type checker rejects it statically — but a computed step can be anything, and the
    // interpreter distinguishes zero from negative with two different messages, so match both.
    private string RangeStepGuard(string stepVar, int line) =>
        $"if (cufet_cmp({stepVar}, cufet_dec_from_ll(0)) == 0) cufet_raise(cufet_msgf(\"'counting by 0' never makes progress (line {line}).\")); " +
        $"if (cufet_cmp({stepVar}, cufet_dec_from_ll(0)) < 0) cufet_raise(cufet_msgf(\"the step in 'counting by' must be positive (line {line}).\")); ";

    // Casing is the one text operation that needs a table. The table is in the shared runtime —
    // see CaseRuntime — so a program that cases text only calls into it.
    private string EmitTextCase(TextCase tcase)
    {
        var text = EmitExpr(tcase.Text);
        return tcase.Uppercase ? $"cufet_str_upper({text})" : $"cufet_str_lower({text})";
    }

    // The classes are a table in the shared runtime too — see ClassRuntime.
    private string EmitCharacterTest(CharacterTest test)
    {
        string fn = test.Class switch
        {
            TokenType.Alphabetic => "cufet_str_alphabetic",
            TokenType.Numeric    => "cufet_str_numeric",
            _                    => "cufet_str_whitespace",
        };
        return $"({(test.Negated ? "!" : "")}{fn}({EmitExpr(test.Text)}))";
    }

    private string EmitCodePointOf(CodePointOf codePoint)
    {
        int id = _freshId++;
        return $"({{ int cf_cp{id} = cufet_str_code_point({EmitExpr(codePoint.Text)}); " +
               $"if (cf_cp{id} < 0) cufet_raise(cufet_msgf(\"'the code point of' needs exactly one character (line {codePoint.Line}).\")); " +
               $"cufet_dec_from_ll(cf_cp{id}); }})";
    }

    private string EmitTextSplit(TextSplit ts)
    {
        string name = RegisterSeriesStruct(new SeriesType(TText));
        int id = _freshId++;
        string tmp = $"cs_{id}", parts = $"cf_sp{id}", n = $"cf_spn{id}", j = $"cf_spj{id}";
        // In place, as `the position of` is — see EmitTextFind.
        return InOrder(new[] { ts.Text, ts.Delimiter }, new[] { EmitExpr(ts.Text), EmitExpr(ts.Delimiter) },
            both => $"({{ {name}* {tmp} = {name}_new(); const char** {parts}; "
                  + $"int {n} = cufet_str_split({both[0]}, {both[1]}, &{parts}, {ts.Line}); "
                  + $"for (int {j} = 0; {j} < {n}; {j}++) {name}_append({tmp}, {parts}[{j}]); {tmp}; }})");
    }

    // A file read is a fallible expression: build the raw `cfl` (read into arena, or a failure
    // from errno), then route through the shared fallible check-goto (auto-unwrap in a Try, or
    // fed to but-on-failure / propagate). Mirrors EmitCastExpr for a fallible call.
    private string EmitFileRead(FileReadExpression fr) =>
        EmitFallibleCheckGoto(EmitFileReadRaw(fr), RegisterFailableStruct((FailureType)FallibleReturnType(fr)!));

    // Preemits the read into a `cfl` temp (whole-file text, or a series-of-text of lines) and
    // returns the temp name (the raw fallible value, before the failure check).
    private string EmitFileReadRaw(FileReadExpression fr)
    {
        string cfl = RegisterFailableStruct(new FailureType(FileReadSuccessType(fr)));
        string pathExpr = EmitExpr(fr.Path);
        int id = _freshId++;
        string raw = $"cf_fr{id}", e = $"cf_fre{id}";
        if (fr.Form == FileReadForm.All)
        {
            _preEmits.Add(
                $"{cfl} {raw}; {{ const char* v; CufetFailure {e}; " +
                $"if (cufet_file_read_all({pathExpr}, &v, &{e})) {{ {raw}.is_failure = 0; {raw}.val = v; }} " +
                $"else {{ {raw}.is_failure = 1; {raw}.message = {e}.message; {raw}.category = {e}.category; }} }}");
        }
        else // AllLines → series of text (build the cser inline, like split)
        {
            string ser = RegisterSeriesStruct(new SeriesType(TText));
            string parts = $"cf_lp{id}", n = $"cf_ln{id}", j = $"cf_lj{id}", sv = $"cf_ls{id}";
            _preEmits.Add(
                $"{cfl} {raw}; {{ const char** {parts}; int {n}; CufetFailure {e}; " +
                $"if (cufet_file_read_lines({pathExpr}, &{parts}, &{n}, &{e})) {{ " +
                $"{ser}* {sv} = {ser}_new(); for (int {j} = 0; {j} < {n}; {j}++) {ser}_append({sv}, {parts}[{j}]); " +
                $"{raw}.is_failure = 0; {raw}.val = {sv}; }} " +
                $"else {{ {raw}.is_failure = 1; {raw}.message = {e}.message; {raw}.category = {e}.category; }} }}");
        }
        return raw;
    }

    // `write/append <text> to the file "<path>"` — a fallible statement. On failure it routes to
    // the enclosing Try handler (goto), exactly like a bare fallible call. With no enclosing Try,
    // an I/O failure has nowhere to go: abort with the message (the interpreter's uncaught failure
    // is likewise fatal). The common path — a successful write — emits and continues.
    // `The current directory becomes <path>.` — a fallible statement, emitted exactly like a file
    // write: call, then either jump to the enclosing Try's handler or abort with the message.
    //
    // Allowed inside a task, as `check` and the interpreter allow it. A process has ONE working
    // directory, so a change while tasks run is a race; the Linter warns where it can see one (a
    // change inside a task, or after its rabbit started one). Ruled 2026-11-29: this used to be
    // refused here only, and a function called from the task got past the refusal anyway.
    private void EmitCurrentDirectorySet(StringBuilder sb, CurrentDirectorySetStatement cd, string indent)
    {
        string pathExpr = EmitExpr(cd.Path);
        FlushPreEmits(sb, indent);
        int id = _freshId++;
        string ok = $"cf_cd{id}", err = $"cf_cde{id}";
        sb.AppendLine($"{indent}{{ CufetFailure {err}; int {ok} = cufet_chdir({pathExpr}, &{err});");
        if (_currentTryHandler is { } h)
            sb.AppendLine($"{indent}  if (!{ok}) {{ {FailureGotoBody(h, $"{err}.message", $"{err}.category")} }} }}");
        else
            sb.AppendLine($"{indent}  if (!{ok}) {{ fprintf(stderr, \"%s\\n\", {err}.message); exit(1); }} }}");
    }

    // Make the directory <p>. / Remove the file <p>. / Remove the directory <p>.
    // Same failure plumbing as a file write: a helper answers 0 with a CufetFailure filled in, and
    // an uncaught one ends the program the way every other unhandled failure does.
    private void EmitPathAction(StringBuilder sb, PathActionStatement pa, string indent)
    {
        string pathExpr = EmitExpr(pa.Path);
        FlushPreEmits(sb, indent);
        string call = pa.Kind switch
        {
            PathActionKind.MakeDirectory   => "cufet_make_directory",
            PathActionKind.RemoveFile      => "cufet_remove_file",
            PathActionKind.RemoveDirectory => "cufet_remove_directory",
            _ => throw new CompilerException($"unknown path action {pa.Kind}"),
        };
        int id = _freshId++;
        string ok = $"cf_pa{id}", err = $"cf_pae{id}";
        sb.AppendLine($"{indent}{{ CufetFailure {err}; int {ok} = {call}({pathExpr}, &{err});");
        if (_currentTryHandler is { } h)
            sb.AppendLine($"{indent}  if (!{ok}) {{ {FailureGotoBody(h, $"{err}.message", $"{err}.category")} }} }}");
        else
            sb.AppendLine($"{indent}  if (!{ok}) {{ fprintf(stderr, \"%s\\n\", {err}.message); exit(1); }} }}");
    }

    private void EmitFileWrite(StringBuilder sb, FileWriteStatement fw, string indent)
    {
        string valExpr = EmitExpr(fw.Value);
        FlushPreEmits(sb, indent);
        string pathExpr = EmitExpr(fw.Path);
        FlushPreEmits(sb, indent);
        int id = _freshId++;
        string ok = $"cf_w{id}", err = $"cf_we{id}";
        sb.AppendLine($"{indent}{{ CufetFailure {err}; int {ok} = cufet_file_write({pathExpr}, {valExpr}, {(fw.Append ? 1 : 0)}, &{err});");
        if (_currentTryHandler is { } h)
            sb.AppendLine($"{indent}  if (!{ok}) {{ {FailureGotoBody(h, $"{err}.message", $"{err}.category")} }} }}");
        else
            sb.AppendLine($"{indent}  if (!{ok}) {{ fprintf(stderr, \"%s\\n\", {err}.message); exit(1); }} }}");
    }

    // Stream reads (infallible). `read a line from s` → voidable text (void at EOF); `read all
    // from s` → text; `read all lines from s` → series of text. Results are arena-allocated.
    private string EmitReadExpr(ReadExpression re)
    {
        string src = EmitExpr(re.Source);
        switch (re.Form)
        {
            case ReadForm.All:
                return $"cufet_stream_read_all({src})";
            case ReadForm.Line:
            {
                string cvd = RegisterVoidableStruct(new VoidableType(TText));
                int id = _freshId++;
                _preEmits.Add($"const char* cf_rl{id} = cufet_stream_read_line({src});");
                return $"(cf_rl{id} ? ({cvd}){{ .has = 1, .val = cf_rl{id} }} : ({cvd}){{ .has = 0 }})";
            }
            case ReadForm.AllLines:
            {
                string ser = RegisterSeriesStruct(new SeriesType(TText));
                int id = _freshId++;
                string sv = $"cs_{id}", ln = $"cf_rln{id}";
                _preEmits.Add($"{ser}* {sv} = {ser}_new(); {{ const char* {ln}; while (({ln} = cufet_stream_read_line({src})) != NULL) {ser}_append({sv}, {ln}); }}");
                return sv;
            }
            default: throw new CompilerException($"unknown read form {re.Form}");
        }
    }

    // `With the file "<path>" open for reading/writing as s: … Done.` — opens the file, registers
    // its close in the cleanup stack, runs the body, and closes on EVERY exit path (normal end,
    // return, failure-goto, break/continue). An open failure becomes a Cufet failure (goto the
    // enclosing Try, or abort). Guaranteed-close is what makes a buffered write always flush.
    private void EmitWithOpen(StringBuilder sb, WithOpenStatement wos, string indent)
    {
        var inner = indent + "    ";
        int id = _freshId++;
        string pathExpr = EmitExpr(wos.Path);
        FlushPreEmits(sb, indent);
        string sVar = MangleName(wos.BindingName);
        string pathTmp = $"cf_op{id}", err = $"cf_oe{id}";
        string mode = wos.Mode == OpenMode.Reading ? "rb" : "wb";

        sb.AppendLine($"{indent}{{");
        sb.AppendLine($"{inner}const char* {pathTmp} = {pathExpr};");
        sb.AppendLine($"{inner}FILE* {sVar} = cufet_fopen({pathTmp}, \"{mode}\");");
        if (_currentTryHandler is { } h)
            sb.AppendLine($"{inner}if (!{sVar}) {{ CufetFailure {err} = cufet_file_failure({pathTmp}, errno); {FailureGotoBody(h, $"{err}.message", $"{err}.category")} }}");
        else
            sb.AppendLine($"{inner}if (!{sVar}) {{ CufetFailure {err} = cufet_file_failure({pathTmp}, errno); fprintf(stderr, \"%s\\n\", {err}.message); exit(1); }}");

        var savedType = _varTypes.TryGetValue(wos.BindingName, out var pt) ? pt : null;
        _varTypes[wos.BindingName] = wos.Mode == OpenMode.Reading
            ? new ReadableStreamType(TText) : new WritableStreamType(TText);
        // Runtime-register the FILE* (E-prime): a longjmp (exception/interrupt) jumps past the
        // emit-time closes below, so the runtime registry flushes+closes what the jump skipped.
        // All structured closes go through cufet_close_file (fclose + unregister → no double-close).
        sb.AppendLine($"{inner}cufet_reg_file({sVar});");
        _openFiles.Add($"cufet_close_file({sVar});");
        EmitScopedBlock(sb, wos.Body, inner);
        _openFiles.RemoveAt(_openFiles.Count - 1);   // pop; emit the normal-exit close
        sb.AppendLine($"{inner}cufet_close_file({sVar});");
        sb.AppendLine($"{indent}}}");

        if (savedType != null) _varTypes[wos.BindingName] = savedType; else _varTypes.Remove(wos.BindingName);
    }

    // Emits a loop body, remembering the open-file depth at loop entry so a break/continue inside
    // closes files opened within the loop before jumping out.
    private void EmitLoopBody(StringBuilder sb, IReadOnlyList<IStatement> body, string indent)
    {
        // ESC.3 — Stop/Skip pop rabbits opened inside the loop, alongside everything else it opened.
        _loopExits.Add(HereCleanup());
        if (!UsesUnmakers) { EmitBlock(sb, body, indent); }
        else
        {
            // A loop body is a block scope that re-enters each iteration: snapshot at the top, fire
            // (LIFO) at the bottom — so per-iteration objects unmake each iteration (matching d4/d18).
            // Stop/Skip run to this same snapshot (d9).
            _scopeDepth++;
            string snap = $"cf_um{_freshId++}";
            sb.AppendLine($"{indent}int {snap} = cufet_num;");
            // The snapshot only exists once the block has opened, so the mark is completed in
            // place rather than pushed twice — which is what kept the old four lists from lining up.
            _loopExits[^1] = _loopExits[^1] with { UnmakerSnap = snap };
            EmitBlock(sb, body, indent);
            if (!BlockAlwaysExits(body)) sb.AppendLine($"{indent}cufet_run_unmakers_to({snap});");
            _scopeDepth--;
        }
        _loopExits.RemoveAt(_loopExits.Count - 1);
    }



    private string MapName(IExpression mapExpr) => RegisterMapStruct((MapType)TypeOf(mapExpr));
    private string SetName(IExpression setExpr) => RegisterSetStruct((SetType)TypeOf(setExpr));

    // A map literal builds an arena map into a temp and populates it (like a series literal);
    // the enclosing statement flushes the pre-emits before using the temp.
    // A set literal builds the map it is stored as: each element becomes its own key AND its own
    // value, so membership asks the key and iteration hands back the value.
    private string EmitSetLiteral(SetLiteral sl)
    {
        var st = (SetType)TypeOf(sl);
        var mt = SetStorage(st);
        string name = RegisterMapStruct(mt);
        string tmp  = $"cs_{_freshId++}";
        _preEmits.Add($"{name}* {tmp} = {name}_new();");
        foreach (var element in sl.Elements)
        {
            // Put as its own key, so worked out once and pasted twice.
            string value = EmitAsType(element, mt.ValueType);
            _preEmits.Add($"{{ __auto_type cf_el = {value}; {name}_put({tmp}, cf_el, cf_el); }}");
        }
        return tmp;
    }

    private string EmitMapLiteral(MapLiteral ml)
    {
        var mt = (MapType)MapLiteralType(ml);
        string name = RegisterMapStruct(mt);
        string tmp = $"cs_{_freshId++}";
        _preEmits.Add($"{name}* {tmp} = {name}_new();");
        foreach (var (k, v) in ml.Pairs)
        {
            string keyExpr = EmitAsType(k, mt.KeyType);
            string valExpr = EmitAsType(v, mt.ValueType);
            _preEmits.Add($"{name}_put({tmp}, {keyExpr}, {valExpr});");
        }
        return tmp;
    }

    // An object literal → a C compound literal (value struct). With embedding, the flat
    // field list is routed to the right level (own vs embedded), recursively — mirroring
    // the interpreter's BuildObjectValue.
    // ResolvedTypeName is set when the literal filled a template's blanks — the definition that
    // exists is `stack of number`, and `stack` alone names nothing.
    private string EmitObjectLiteral(ObjectLiteral ol) =>
        BuildObjectValue(ol.ResolvedTypeName ?? ol.TypeName, ol.PositionalValues,
            // ★ The same one line the interpreter has, for the same reason — the checker decided
            // which fields were left out, so the builder never learns that defaults exist.
            ol.FilledDefaults is { Count: > 0 } d ? [.. ol.NamedValues, .. d] : ol.NamedValues);

    private string BuildObjectValue(string objName, IReadOnlyList<IExpression> positionals,
                                    IReadOnlyList<(string Name, IExpression Value)> named)
    {
        var def = _objectDefs[objName];
        var parts = new List<string>();
        int ownPos = def.PositionalTypes.Count;
        // EmitAsType, not EmitExpr: a field slot is an assignment target, so a plain T (or a
        // bare `void`) widens into a voidable/union field — the checker's one implicit coercion.
        for (int i = 0; i < ownPos; i++) parts.Add($".p{i} = {EmitAsType(positionals[i], def.PositionalTypes[i])}");

        var ownFieldNames = def.NamedFields.Select(f => f.FieldName).ToHashSet();
        var remaining = new List<(string, IExpression)>();
        foreach (var (name, val) in named)
        {
            if (ownFieldNames.Contains(name))
                parts.Add($".{MangleName(name)} = {EmitAsType(val, def.NamedFields.First(f => f.FieldName == name).FieldType)}");
            else remaining.Add((name, val));
        }

        if (def.EmbeddedTypeName != null)
        {
            var restPos = positionals.Skip(ownPos).ToList();
            parts.Add($".{MangleName(def.EmbeddedTypeName)} = {BuildObjectValue(def.EmbeddedTypeName, restPos, remaining)}");
        }
        return $"(({ObjStructName(objName)}){{ {string.Join(", ", parts)} }})";
    }

    // A record literal becomes a C compound literal (value struct) with designated
    // initializers, so field order in the source is irrelevant. Any series-valued field
    // pre-emits its construction; the enclosing statement flushes those first.
    private string EmitRecordLiteral(RecordLiteral rl)
    {
        string structName = RegisterRecordStruct((RecordType)TypeOf(rl));
        var parts = new List<string>();
        for (int i = 0; i < rl.PositionalFields.Count; i++)
            parts.Add($".p{i} = {EmitExpr(rl.PositionalFields[i])}");
        foreach (var (name, valExpr) in rl.NamedFields)
            parts.Add($".{MangleName(name)} = {EmitExpr(valExpr)}");
        return $"(({structName}){{ {string.Join(", ", parts)} }})";
    }

    // Emits a series literal as a named temporary, registering construction
    // statements in _preEmits — which EmitExpr keeps inside the expression.
    private string EmitSeriesLiteral(SeriesLiteral sl)
    {
        var elemType = SeriesElementType(sl);
        var st   = new SeriesType(elemType);
        string name = RegisterSeriesStruct(st);
        string tmp = $"cs_{_freshId++}";
        _preEmits.Add($"{name}* {tmp} = {name}_new();");
        foreach (var elem in sl.Elements)
        {
            // Coerce to the element type so a catalog's elements WIDEN into the union (tag + payload),
            // and a voidable-element series widens likewise.
            string elemExpr = EmitAsType(elem, elemType);
            _preEmits.Add($"{name}_append({tmp}, {elemExpr});");
        }
        return tmp;
    }

    private string EmitSeriesAccess(SeriesAccess sa)
    {
        // Positional access on a record/object (the first/second/... of x) → a struct field.
        var tt = TypeOf(sa.Target);
        if (tt is RecordType or ObjectType && sa.Index is not NumberLiteral)
        {
            var reads = JoinedType(PositionsOf(tt));
            return PositionSwitch(sa.Index, tt, sa.Line,
                i => EmitAsType(sa with { Index = new NumberLiteral(i) }, reads),
                EmitCType(reads));
        }
        if (tt is RecordType)
            return $"({EmitExpr(sa.Target)}).p{LiteralIndex(sa.Index) - 1}";
        if (tt is ObjectType ot)
            return $"({EmitExpr(sa.Target)}).p{ObjectPositionalIndex(ot.Name, sa.Index)}";

        string nm = SeriesDisplayName(sa.Target);
        // The series, then the place. The series is read twice — for its length, then its item.
        var operands = sa.Index == null ? new[] { sa.Target } : new[] { sa.Target, sa.Index };
        var emitted = operands.Select(EmitExpr).ToList();
        // ★ A chase reads through the SAME bounds checks a series does, so an out-of-range message
        // is word for word the one a series gives. Only the element differs: `->data` here is code
        // points, and what comes back has to be text.
        if (tt is ChaseType)
        {
            _usesChase = true;
            return InOrder(operands, emitted, p => sa.Index == null
                ? $"cufet_chase_at({p[0]}, cufet_last_check(({p[0]})->len, \"{nm}\", {sa.Line}))"
                : $"cufet_chase_at({p[0]}, cufet_idx_check(cufet_to_int({p[1]}), ({p[0]})->len, \"{nm}\", {sa.Line}))",
                pastedTwice: true);
        }
        // ★ A record or an object is read through its address, so the C names the item itself however
        // the series was reached: a `({ … })` holding the item would be a copy with no address, and a
        // method called on an item of a call's result was C that gcc refused.
        bool place = tt is SeriesType { ElementType: RecordType or ObjectType };
        string read = InOrder(operands, emitted, p => (place ? "&" : "") + (sa.Index == null
            ? $"({p[0]})->data[cufet_last_check(({p[0]})->len, \"{nm}\", {sa.Line}) - 1]"
            : $"({p[0]})->data[cufet_idx_check(cufet_to_int({p[1]}), ({p[0]})->len, \"{nm}\", {sa.Line}) - 1]"),
            pastedTwice: true);
        return place ? $"(*{read})" : read;
    }

    // The name used in OOB messages — the interpreter passes the variable's name (quoted inside
    // the message template); non-variable targets fall back like SeriesDisplayName does.
    private static string SeriesDisplayName(IExpression target) => target switch
    {
        VariableReference vr => vr.Name,
        PossessiveAccess  pa => $"{SeriesDisplayName(pa.Target)}'s {pa.Member}",
        _                    => "the series",
    };

    // The same with its quotes, for the messages that put none round it — Interpreter.SeriesDisplayName.
    private static string SeriesQuotedName(IExpression target) => target switch
    {
        VariableReference vr => $"'{vr.Name}'",
        PossessiveAccess  pa => $"{SeriesQuotedName(pa.Target)}'s {pa.Member}",
        _                    => "the series",
    };

    private string EmitCastExpr(CastExpression cast)
    {
        // `eq-function on (…)` — source filled and kept: its text, built here.
        if (cast.Keeps) return EmitFill(cast, cast.RunsAxiom!);

        // Foreign source, not a Cufet function — there is no body to call, only C to paste in.
        if (cast.RunsAxiom is { } axiom) return EmitAxiomCall(axiom, cast.Args, cast.Line);

        // ★ The same call reached through a VALUE: no source to paste, so it goes through the
        // {fn, env} struct exactly as a call to a function value does. EmitIndirectCall works
        // unchanged because the struct IS the one a function value uses — see EmitCTypeRaw.
        if (cast.RunsAxiomValue) return EmitIndirectCall(cast.Function, cast.Args);

        var fn = CalledFunction(cast.Function, cast.ResolvedFunctionName, cast.Line, cast.Column);
        // A BARE fallible call (not wrapped by but-on-failure / propagate) is only valid inside
        // a Try: on failure, record the failure and jump to the handler; otherwise yield the T.
        if (FallibleReturnType(cast) is { } ft)
            return EmitFallibleCheckGoto(EmitCall(fn, cast.Args), RegisterFailableStruct(ft));
        return EmitCall(fn, cast.Args);
    }

    /// <summary>The function a cast actually reaches, once a filled-in name is known.</summary>
    /// <remarks>
    /// ★ A function that left blanks is emitted once PER FILLING, under a name naming that filling
    /// (`first-two of number`). The name at the call site is the template's, and no body answers to
    /// it — the template is dropped before either backend runs. The checker records which filling
    /// this call reached; this honors it, and the interpreter has the identical helper.
    /// </remarks>
    private static IExpression CalledFunction(IExpression written, string? resolved, int line, int column) =>
        resolved is null                   ? written
        : written is PossessiveAccess pa   ? new PossessiveAccess(pa.Target, resolved, line, column)
        :                                    new VariableReference(resolved, line, column);

    // Binds the raw fallible result to a temp; if it failed, records it into the current Try's
    // caught-failure var and gotos the handler; the expression value is the success `.val`.
    private string EmitFallibleCheckGoto(string rawCall, string cflName)
    {
        string tmp = $"cf_fl{_freshId++}";
        _preEmits.Add($"{cflName} {tmp} = {rawCall};");
        if (_currentTryHandler is not { } h)
            throw new CompilerException("a fallible call must be handled (Try, 'but on failure', or 'or pass the failure off').");
        _preEmits.Add($"if ({tmp}.is_failure) {{ {FailureGotoBody(h, $"{tmp}.message", $"{tmp}.category")} }}");
        return $"{tmp}.val";
    }

    // Emits the raw fallible expression (the `cfl` tagged struct) without the call-site check —
    // used by but-on-failure and propagate, which inspect is_failure themselves.
    private (string CflName, string Expr) EmitFallibleRaw(IExpression expr, CufetType resultInner)
    {
        if (expr is FileReadExpression fr)
            return (RegisterFailableStruct(new FailureType(FileReadSuccessType(fr))), EmitFileReadRaw(fr));
        if (expr is RunExpression || expr is PipeExpression)
            return (RegisterFailableStruct(new FailureType(RunResultRecordType)), EmitRunRaw(expr));
        if (expr is AwaitedResultExpression are)
        {
            string raw = EmitAwaitedRaw(are, out var info);
            var aft = info.ResultType as FailureType ?? new FailureType(info.ResultType ?? TNumber);
            return (RegisterFailableStruct(aft), raw);
        }
        if (expr is BinaryExpression mb && IsMatrixOp(mb))   // matrix +/−/× with but-on-failure / propagate
            return (RegisterFailableStruct(new FailureType(MatrixType.Instance)), EmitMatrixOpRaw(mb));
        // A FALLIBLE operator overload with but-on-failure / propagate: the raw cfl is just the
        // direct call (the overload function returns the cfl itself), same shape as a fallible call.
        if (expr is BinaryExpression ob && OverloadFor(ob) is { } oovl
            && OverloadReturnType(oovl.LeftTypeName, oovl.RightTypeName, ob.Op) is FailureType ooft)
            return (RegisterFailableStruct(ooft),
                    $"{OverloadFnName(oovl.LeftTypeName, oovl.RightTypeName, ob.Op)}({EmitExpr(ob.Left)}, {EmitExpr(ob.Right)})");
        if (expr is DirectoryContentsExpression dce)         // directory listing with but-on-failure / propagate
            return (RegisterFailableStruct(new FailureType(new SeriesType(TText))), EmitDirRaw(dce));
        if (FallibleReturnType(expr) is { } ft)
            return (RegisterFailableStruct(ft), EmitCall(((CastExpression)expr).Function, ((CastExpression)expr).Args));
        // A bare failure literal (or other failable) as the operand — coerce into cfl of the result T.
        var ftype = new FailureType(resultInner);
        return (RegisterFailableStruct(ftype), EmitAsType(expr, ftype));
    }

    // Resolves a Cast to a free-function call or a direct method dispatch, and returns the
    // C call expression. Method receiver is passed by address (&(recv)); `one` and lvalue
    // variables work directly, and C99 compound-literal temporaries are lvalues too.
    private string EmitCall(IExpression funcExpr, IReadOnlyList<IExpression> args)
    {
        // A nested function taking an interface: the copy for the objects passed (EmitIfaceClosureCall).
        if (funcExpr is VariableReference ivr && _ifaceClosures.TryGetValue(ivr.Name, out var ic)
            && _varTypes.TryGetValue(ivr.Name, out var ivt) && ivt is FunctionType ift && TakesInterface(ift))
            return EmitIfaceClosureCall(ic, MangleName(ivr.Name), args);
        // Recursion inside a nested Bind: its own name → a direct self-call reusing the current env.
        if (funcExpr is VariableReference svr && _closureSelf is { } self && svr.Name == self.Name)
        {
            return InOrder(args, args.Select((arg, i) => EmitAsType(arg, self.Type.ParameterTypes[i])).ToList(),
                a => $"{self.ClosFn}({string.Join(", ", new[] { "cf_envp" }.Concat(a))})");
        }
        if (funcExpr is VariableReference vr)
        {
            if (_funcReturnTypes.ContainsKey(vr.Name) && !_varTypes.ContainsKey(vr.Name))   // free function (direct)
            {
                // An interface-taking function is monomorphized: route to the specialization for the
                // concrete conformer(s) passed here (registering it if this is the first such call).
                if (_ifaceFuncs.TryGetValue(vr.Name, out var ifb))
                    return EmitSpecializedCall(ifb, null, args, null);

                // ★ Each argument is emitted AS ITS PARAMETER'S TYPE, not as whatever it happens
                // to be. This is the language's one implicit coercion — widening T into a voidable,
                // a union or a failable — and an argument position is as much a slot as a field or
                // a series element. Emitting the raw expression here produced C that assigned a
                // `cd_box` straight into a `cun_0` parameter: the checker was happy, `check
                // --native` was happy, and gcc refused it. Every other slot already went through
                // EmitAsType; this one was missed.
                return InOrder(args, EmitArgsAsParams(vr.Name, args).ToList(),
                    a => $"{MangleName(vr.Name)}({string.Join(", ", a)})");
            }

            // A function-VALUED variable (Define f as …) → an indirect call through the {fn, env} value.
            // NoStashes because a `stash of T` parameter is one of these — see its note.
            if (_varTypes.TryGetValue(vr.Name, out var vt) && NoStashes(vt) is FunctionType)
                return EmitIndirectCall(funcExpr, args);

            // Method dispatch: args[0] is the receiver, the rest are method params.
            if (args.Count > 0 && TypeOf(args[0]) is ObjectType ot)
            {
                var (owner, suffix) = ResolveMethodLevel(ot.Name, vr.Name);
                string recv = $"&(({AddressableReceiver(args[0])}){suffix})";
                if (_ifaceMethods.TryGetValue((owner, vr.Name), out var ifm))
                    return EmitSpecializedCall(ifm, owner, args.Skip(1).ToList(), recv);
                var rest = args.Skip(1).ToList();
                return InOrder(rest, EmitArgsAsMethodParams(owner, vr.Name, rest),
                    a => $"{MethodCName(owner, vr.Name)}({string.Join(", ", new[] { recv }.Concat(a))})");
            }
            // ★ Two very different faults reached this line with one message, and the message
            // named the wrong one. A nested Bind is a CLOSURE, emitted where it stands, so a call
            // to a name declared further down the same block cannot resolve — while the same
            // program interprets fine, because the interpreter resolves the name when the call
            // actually happens. Saying "not a known function" of a function declared six lines
            // below sends the reader hunting for a typo that is not there.
            if (IsBoundSomewhere(vr.Name))
                throw new CompilerException(
                    $"'{vr.Name}' is declared further down this block, and a Bind nested inside a rabbit " +
                    $"or another function is compiled where it stands — so it cannot be called before its " +
                    $"declaration, unless the two are written together, with nothing between them.");

            throw new CompilerException($"'{vr.Name}': unresolved call — not a known function or method.");
        }

        // Book-member call: `<book>'s <member> of (args)` (a Cast of a book possessive-access).
        // A member the book's Cufet layer defines is ordinary method emission instead —
        // funcExpr's member is already the resolved (filled) name. The receiver is a fresh
        // compound literal rather than the pull's binding: the layer object is FIELDLESS by
        // decision (a module with fields is refused at the pull), so an empty receiver is
        // semantically exact — and it keeps a Bind hoisted out of the pull body working, where
        // the pull-scope binding is not in C scope.
        if (funcExpr is PossessiveAccess bpa && bpa.Target is VariableReference bookRef
            && _bookAliases.TryGetValue(bookRef.Name, out var bookName))
        {
            if (CufetLayerHasMethod(bookName, bpa.Member))
            {
                var (lOwner, _) = ResolveMethodLevel(bookName, bpa.Member);
                string lRecv = $"&(({EmitCType(ObjType(bookName))}){{0}})";
                if (_ifaceMethods.TryGetValue((lOwner, bpa.Member), out var lIfm))
                    return EmitSpecializedCall(lIfm, lOwner, args, lRecv);
                return InOrder(args, EmitArgsAsMethodParams(lOwner, bpa.Member, args),
                    a => $"{MethodCName(lOwner, bpa.Member)}({string.Join(", ", new[] { lRecv }.Concat(a))})");
            }
            return EmitBookFunction(bookName, bpa.Member, args);
        }

        if (funcExpr is PossessiveAccess pa && TypeOf(pa.Target) is ObjectType pot)   // alice's greet
        {
            var (owner, suffix) = ResolveMethodLevel(pot.Name, pa.Member);
            string recv = $"&(({AddressableReceiver(pa.Target)}){suffix})";
            if (_ifaceMethods.TryGetValue((owner, pa.Member), out var ifpm))
                return EmitSpecializedCall(ifpm, owner, args, recv);
            return InOrder(args, EmitArgsAsMethodParams(owner, pa.Member, args),
                a => $"{MethodCName(owner, pa.Member)}({string.Join(", ", new[] { recv }.Concat(a))})");
        }

        // Any other expression yielding a function value (e.g. an element of a series of functions) →
        // an indirect call through its {fn, env}.
        if (TypeOf(funcExpr) is FunctionType)
            return EmitIndirectCall(funcExpr, args);

        throw new CompilerException("Function-value calls are not yet supported by the compiler.");
    }

    // A named function used as a VALUE → the {fn, NULL} closure value (env NULL — no capture in CL.1).
    private string EmitNamedFunctionValue(string name)
    {
        // A monomorphized function has no single C signature (one per conformer), so it can't be
        // taken as a value. The front-end's parameter-only interface surface means this shouldn't
        // be reachable — refuse loudly rather than pick an arbitrary specialization.
        if (_ifaceFuncs.ContainsKey(name))
            throw new CompilerException(
                $"'{name}' takes an interface parameter, so it exists only as monomorphized copies " +
                "(one per concrete type passed) and can't be used as a function value. Call it directly.");
        _fnThunks.Add(name);
        string cfn = RegisterFuncStruct(_funcTypes[name]);
        return $"({cfn}){{ .fn = {FnThunkName(name)}, .env = NULL }}";
    }

    // Calls through a function VALUE: bind it to a temp (single eval — the expr may add preemits),
    // then `tmp.fn(tmp.env, args…)`. The env is NULL until CL.2, but the call passes it uniformly so
    // a captured closure (CL.2) calls identically.
    private string EmitIndirectCall(IExpression funcExpr, IReadOnlyList<IExpression> args)
    {
        // ★ An axiom value is called through the SAME struct, so this path serves both. The cast it
        // replaces was safe only while a function value was the only callable a name could hold.
        var ft = TypeOf(funcExpr) switch
        {
            FunctionType f => f,
            AxiomType a    => AsFunctionType(a),
            var other      => throw new CompilerException(
                                  $"'{FormatTypeName(other)}' cannot be called through a value."),
        };
        string cfn = RegisterFuncStruct(ft);
        string val = EmitExpr(funcExpr);
        string tmp = $"cf_fn{_freshId++}";
        _preEmits.Add($"{cfn} {tmp} = {val};");
        // Each as the type the function takes: a number for a union or a voidable is wrapped as one (2026-12-26).
        return InOrder(args, args.Select((arg, i) => EmitAsType(arg, ft.ParameterTypes[i])).ToList(),
            a => $"{tmp}.fn({string.Join(", ", new[] { $"{tmp}.env" }.Concat(a))})");
    }

    // The free variables a lambda / nested-Bind body captures: referenced enclosing locals not defined
    // in the body and not its own params. Includes `one` (the method receiver — it IS in _varTypes
    // inside a method, and objects are value types so it snapshots like any value capture). Excludes
    // `input` (it lowers to the `stdin` global — nothing to capture). `the failure` isn't a _varTypes
    // entry (it's the enclosing Try's CufetFailure C var) so it's reported separately via `capturesFailure`.
    private List<string> ClosureFreeVars(IReadOnlyList<(CufetType Type, string Name)> parameters,
                                        IReadOnlyList<IStatement> body, out bool capturesFailure)
    {
        var refs = new HashSet<string>(); var defs = new HashSet<string>();
        foreach (var s in body) TaskCaptures.CollectRefsDefs(s, refs, defs);
        var pnames = parameters.Select(p => p.Name).ToHashSet();
        capturesFailure = refs.Contains("the failure") && !defs.Contains("the failure") && _currentFailVar != null;
        return refs.Where(r => !defs.Contains(r) && !pnames.Contains(r)
                            && r != "input" && r != "output" && r != "the failure"
                            && _varTypes.ContainsKey(r))
                            .OrderBy(x => x).ToList();
    }

    // A lambda / nested-Bind body's inferred return type (first value-returning path; void if none).
    // Params must already be in _varTypes; tracks body-local DefineStatements as it walks so a
    // `Return <local>` resolves (same trap as InferTaskResultType / InferStageOutput).
    private CufetType? InferBodyReturnType(IReadOnlyList<IStatement> body)
    {
        var saved = new Dictionary<string, CufetType>(_varTypes);
        CufetType? result = null;
        bool found = false;
        void Walk(IReadOnlyList<IStatement> stmts)
        {
            foreach (var s in stmts)
            {
                if (found) return;
                switch (s)
                {
                    case DefineStatement d: var dt = TypeOf(d.Value); if (dt != null) _varTypes[d.Name] = dt; break;
                    case ReturnStatement { Value: null }: found = true; result = null; return;
                    case ReturnStatement { Value: VoidLiteral }: found = true; result = null; return;
                    case ReturnStatement r: found = true; result = TypeOf(r.Value!); return;
                    case IfStatement iff:
                        foreach (var a in iff.Arms) { Walk(a.Body); if (found) return; }
                        if (iff.ElseBody != null) Walk(iff.ElseBody);
                        break;
                    case WhileStatement w: Walk(w.Body); break;
                    case RepeatUntilStatement ru: Walk(ru.Body); break;
                    case ForEachStatement fe: Walk(fe.Body); break;
                    case ForEachFromInputStatement fi: Walk(fi.Body); break;
                }
            }
        }
        Walk(body);
        _varTypes.Clear();
        foreach (var kv in saved) _varTypes[kv.Key] = kv.Value;
        return result;
    }

    // The FunctionType of a lambda (params + inferred return) — used both to type the value and to
    // pick the cfn struct. Captures are read from the current _varTypes (the creating scope).
    private FunctionType LambdaFunctionType(LambdaLiteral lam)
    {
        var savedVT = new Dictionary<string, CufetType>(_varTypes);
        foreach (var (pt, pn) in lam.Parameters) _varTypes[pn] = pt;
        var ret = lam.Gives is { } gives ? CheckedReturn(gives) : InferBodyReturnType(lam.Body);
        _varTypes.Clear();
        foreach (var kv in savedVT) _varTypes[kv.Key] = kv.Value;
        return new FunctionType(lam.Parameters.Select(p => p.Type).ToList(), ret);
    }

    // A lambda literal → a closure VALUE `(cfn_N){ .fn = cv_clos<id>, .env = <env or NULL> }`. The body
    // becomes a top-level function `cv_clos<id>(void* env, params…)` (in _closureFns); when it captures,
    // an env struct `cenv_<id>` (in _closureEnvs) holds the free vars, arena-allocated + populated at the
    // site. Capture policy = value-struct field storage: value types copy in (snapshot), region types
    // store the shared pointer (share) — binding-is-binding, no extra machinery. env=NULL if no capture.
    private string EmitLambda(LambdaLiteral lam) =>
        EmitClosure(lam.Parameters, lam.Body, lam.Line, null, lam.Gives);

    /// <summary>What the checker said a body gives back, as this backend writes it: null for nothing.</summary>
    /// <remarks>★ Asked first. Worked out here, from the body's returns, it has to know what every name in
    /// them holds, and a loop's name, a judgment's `it` and a name defined in a `Try` or a rabbit were
    /// typed as a number (2026-11-25, found by docs/soundness/model/fuzz_cufet.py).</remarks>
    private static CufetType? CheckedReturn(CufetType gives) => gives is VoidType ? null : gives;

    // Shared by lambdas and nested Binds (a nested Bind is a named local closure). `selfName`, if set,
    // is the closure's own name — inside the body, a call to it resolves to a SELF-CALL of this closure
    // fn reusing the current env (recursion by-name; the recursive closure has the same captures), so
    // the name is NOT captured (no self-referential env). Matches the interpreter's in-scope-name recursion.
    private string EmitClosure(IReadOnlyList<(CufetType Type, string Name)> parameters,
                            IReadOnlyList<IStatement> body, int line, string? selfName, CufetType? gives)
    {
        int id = _closureCounter++;
        string clos = $"cv_clos{id}";
        var savedVT = new Dictionary<string, CufetType>(_varTypes);
        var free = ClosureFreeVars(parameters, body, out bool capturesFailure);
        if (selfName != null) free.Remove(selfName);   // recursion is by-name (self-call), not captured
        string? capturedFailVar = capturesFailure ? _currentFailVar : null;   // the enclosing Try's CufetFailure

        // ESC.4 — capture-escape. If this closure ESCAPES to a shallower depth T (threaded from the
        // escaping store's RHS via `_closureEscapeDepth`), each region-bearing capture DECLARED
        // DEEPER than T would dangle after its rabbit's Done.-pop, so it is deep-copied into T's arena
        // at capture time (the ESC.2 copy family). A capture declared at or above T is left shared —
        // its source outlives the destination, so sharing stays correct. And when a closure escapes,
        // any deeper capture's SOURCE is necessarily in a rabbit that pops before the destination is
        // read, so the copy is observationally identical to sharing (nothing can mutate a dead
        // source) — value snapshots and live-region sharing are both preserved.
        int? escTo = _closureEscapeDepth; _closureEscapeDepth = null;   // consume (this closure's, not a nested one's)
        bool Escapes(string v) =>
            escTo is { } t && TypeChecker.IsRegionBearing(savedVT[v]) && CaptureDepth(v) > t;

        var ret = gives is null ? InferBodyReturnTypeWithParams(parameters, body) : CheckedReturn(gives);
        var ft = new FunctionType(parameters.Select(p => p.Type).ToList(), ret);
        string cfn = RegisterFuncStruct(ft);
        string retC = ret == null ? "void" : EmitCType(ret);
        string? envType = (free.Count > 0 || capturesFailure) ? $"cenv_{id}" : null;
        const string capFailField = "cf_capfail";   // fixed name: "the failure" has no valid mangling

        // Env struct (captured free vars), while _varTypes still has the enclosing scope.
        if (envType != null)
        {
            _closureEnvs.AppendLine($"typedef struct {{");
            foreach (var v in free) _closureEnvs.AppendLine($"    {EmitCType(savedVT[v])} {MangleName(v)};");
            if (capturesFailure) _closureEnvs.AppendLine($"    CufetFailure {capFailField};");
            _closureEnvs.AppendLine($"}} {envType};");
            if (_usesTasks) EmitEnvOps(id, envType, free, savedVT, capturesFailure);
        }

        // Emit the closure function into _closureFns with a fresh preemit/return/exc context and the
        // lambda's own scope (captures + params only — enclosing locals are reached via the env).
        var savedPre = new List<string>(_preEmits); _preEmits.Clear();
        var savedRet = _currentReturnType; var savedExc = _excOpen; _excOpen = 0;
        var savedFail = _currentFailVar;
        _currentFailVar = capturesFailure ? capFailField : null;   // `the failure` → the captured copy
        var savedSelf = _closureSelf;
        _closureSelf = selfName != null ? (selfName, clos, ft) : null;   // self-reference → self-call
        _currentReturnType = ret;
        // ⚠ A closure made inside a task returns from ITSELF. Left set, the task's return context
        // made its `Return` free the task's argument and leave the thread.
        var savedTaskReturn = _currentTaskReturn; _currentTaskReturn = null;
        _varTypes.Clear();
        foreach (var v in free) _varTypes[v] = savedVT[v];
        foreach (var (pt, pn) in parameters) _varTypes[pn] = pt;
        if (capturesFailure) _varTypes["the failure"] = TFailMarker;   // so `the message of the failure` types

        // Emit into a LOCAL buffer so a NESTED lambda (which appends its own complete function to
        // _closureFns during EmitBlock) lands BEFORE this enclosing function — not spliced into it.
        var fnBuf = new StringBuilder();
        var sigParams = new[] { "void* cf_envp" }.Concat(parameters.Select(p => $"{EmitCType(p.Type)} {MangleName(p.Name)}"));
        fnBuf.AppendLine($"{retC} {clos}({string.Join(", ", sigParams)}) {{");
        _closureProtos.AppendLine($"{retC} {clos}({string.Join(", ", sigParams)});");
        if (envType != null)
        {
            fnBuf.AppendLine($"    {envType}* cf_env = ({envType}*)cf_envp;");
            foreach (var v in free)
            {
                // `one` (the method receiver) is held BY VALUE in the env (objects are value types →
                // snapshot); the body emits `(*cv_one)`, so re-create the pointer over a local copy.
                if (v == "one")
                    fnBuf.AppendLine($"    {EmitCType(savedVT[v])} cf_onev{id} = cf_env->cv_one; {EmitCType(savedVT[v])}* cv_one = &cf_onev{id};");
                else
                    fnBuf.AppendLine($"    {EmitCType(savedVT[v])} {MangleName(v)} = cf_env->{MangleName(v)};");
            }
            if (capturesFailure) fnBuf.AppendLine($"    CufetFailure {capFailField} = cf_env->{capFailField};");
        }
        else fnBuf.AppendLine($"    (void)cf_envp;");
        var savedCF = EnterFrame(fnBuf, "    ");
        // Inside the body a sibling is read from this closure's env: the enclosing group is not this one's.
        var savedGroup = _bindGroup; _bindGroup = null;
        // A closure is a value, so it may be a stage: its consumer loop stays a loop.
        var savedNeverStage = _neverAStage; _neverAStage = false;
        EmitBlock(fnBuf, body, "    ");
        _neverAStage = savedNeverStage;
        _bindGroup = savedGroup;
        ExitFrame(savedCF);
        fnBuf.AppendLine($"}}");
        fnBuf.AppendLine();
        _closureFns.Append(fnBuf);

        // Restore the enclosing compiler state.
        _preEmits.Clear(); _preEmits.AddRange(savedPre);
        _currentReturnType = savedRet; _excOpen = savedExc; _currentFailVar = savedFail;
        _closureSelf = savedSelf; _currentTaskReturn = savedTaskReturn;
        _varTypes.Clear();
        foreach (var kv in savedVT) _varTypes[kv.Key] = kv.Value;

        // At the site: allocate + populate the env, yield the closure value. When the closure escapes
        // (escTo set), the env struct itself AND each escaping capture are allocated in the
        // destination's arena; non-escaping captures are stored as-is (shared/snapshotted at the
        // creating scope, exactly as before).
        if (envType != null)
        {
            string envVar = $"cf_cenv{id}";
            // The env record must live at the destination too (else the struct dangles even if its
            // fields don't) — allocate at escTo's arena depth via the ESC.2 allocation override.
            string envAlloc = escTo is { } et
                ? $"({envType}*)cufet_arena_alloc_at({EscapeArenaDepth(et)}, sizeof({envType}))"
                : $"({envType}*)cufet_arena_alloc(sizeof({envType}))";
            _preEmits.Add($"{envType}* {envVar} = {envAlloc};");
            foreach (var v in free)
            {
                // A sibling in this closure's group not made yet: written in once it is.
                if (_bindGroup is { } group && group.Members.Contains(v))
                {
                    group.Patches.Add((envVar, v));
                    continue;
                }
                // Synthetic reference to a captured name — only the name is read, so the
                // column has nothing to point at.
                string capExpr = EmitExpr(new VariableReference(v, line, 0));
                if (Escapes(v)) capExpr = EmitEscapeCopy(capExpr, savedVT[v], escTo, deep: true);   // ESC.4 deep-copy outward
                _preEmits.Add($"{envVar}->{MangleName(v)} = {capExpr};");
            }
            // `the failure` isn't a VariableReference target — copy the enclosing Try's CufetFailure.
            if (capturesFailure) _preEmits.Add($"{envVar}->{capFailField} = {capturedFailVar};");
            string opsInit = _closureOps.Contains(clos) ? $", .ops = &cops_{id}" : "";
            return $"({cfn}){{ .fn = {clos}, .env = {envVar}{opsInit} }}";
        }
        return $"({cfn}){{ .fn = {clos}, .env = NULL }}";
    }

    /// <summary>How a closure's env is copied into a task, and the heap copy freed: `cops_<id>`.</summary>
    /// <remarks>★ What it captured is copied as a task's own capture of it would be (RegisterChanElem,
    /// a function value in it copied the same way); a channel, a task's box, a number, a fact and
    /// `the failure` stay as they are. Met again inside itself (two functions written in one group
    /// capture each other), the env is the copy being made (cufet_walk).</remarks>
    private void EmitEnvOps(int id, string envType, IEnumerable<string> free, Dictionary<string, CufetType> types, bool capturesFailure)
    {
        var copied = free.Where(v => !IsChanPod(types[v]) && types[v] is not (ChannelType or TaskHandleType) && ChanCopyable(types[v], [])).ToList();
        foreach (var v in copied) RegisterChanElem(types[v], isTop: false, sharesFunctions: true);
        _closureOps.Add($"cv_clos{id}");
        _closureProtos.AppendLine($"static void* cenvcp_{id}(void* p, void* (*a)(size_t)); static void cenvfr_{id}(void* p);");
        _closureProtos.AppendLine($"static const CufetEnvOps cops_{id} = {{ cenvcp_{id}, cenvfr_{id} }};");
        var sb = new StringBuilder();
        sb.Append($"static void* cenvcp_{id}(void* p, void* (*a)(size_t)) {{ {envType}* v = ({envType}*)p; ");
        sb.Append("{ int w = cufet_walk_at(v); if (w >= 0) return cufet_walk_made[w]; } ");
        sb.Append($"{envType}* r = ({envType}*)a(sizeof({envType})); *r = *v; cufet_walk_push(v, r); ");
        foreach (var v in copied) sb.Append($"r->{MangleName(v)} = cchan_{ChanIdxOf(types[v])}_copy(v->{MangleName(v)}, a); ");
        sb.AppendLine("cufet_walk_pop(); return r; }");
        sb.Append($"static void cenvfr_{id}(void* p) {{ {envType}* v = ({envType}*)p; if (cufet_walk_at(v) >= 0) return; cufet_walk_push(v, NULL); ");
        foreach (var v in copied) sb.Append($"cchan_{ChanIdxOf(types[v])}_freeheap(v->{MangleName(v)}); ");
        sb.AppendLine("cufet_walk_pop(); free(v); }");
        _closureFns.Append(sb);
    }

    /// <summary>Whether the copy a task's capture gets can be made of a value of this type.</summary>
    private bool ChanCopyable(CufetType t, HashSet<string> seen) => t switch
    {
        NumberType or BitsType or FactType or TextType or VoidType or FunctionType or MatrixType or ChaseType => true,
        SeriesType st  => ChanCopyable(st.ElementType, seen),
        SetType set    => ChanCopyable(set.ElementType, seen),
        MapType mt     => ChanCopyable(mt.KeyType, seen) && ChanCopyable(mt.ValueType, seen),
        VoidableType v => ChanCopyable(v.Inner, seen),
        FailureType f  => ChanCopyable(f.Inner, seen),
        RecordType rt  => RecordFields(rt).All(x => IsChanPod(x.Type) || ChanCopyable(x.Type, seen)),
        ObjectType ot  => !seen.Add(ot.Name) || _objectDefs.TryGetValue(ot.Name, out var od)
                          && ObjectFields(od).All(x => IsChanPod(x.Type) || ChanCopyable(x.Type, seen)),
        UnionType ut   => UnionCases(ut).All(c => IsChanPod(c) || ChanCopyable(c, seen)),
        _ => false,
    };

    // ── A nested function that takes an interface ───────────────────────────
    // Copied per conformer, as a top-level one is (EmitSpecializedCall), but it is a closure, so
    // what it captures is gathered ONCE, where it is written, into one env every copy shares. Its
    // local holds only that env (`void*`, see EmitCTypeRaw): the checker refuses one as a value, so
    // nothing but a call ever reads it. A call picks the copy for the concrete objects it passes and
    // writes it out the first time. Inside a copy the function's own name is the same env, so it
    // calls itself with any conformer. Before this, the closure was emitted once with the interface
    // as its parameter type and the compiler crashed looking the interface up as an object
    // (2026-11-28), while the interpreter ran the program.
    private sealed record IfaceClosure(string Clos, BindStatement Bind, List<string> Free,
        Dictionary<string, CufetType> FreeTypes, bool CapturesFailure, string? EnvType, CufetType? Ret,
        HashSet<string> Made);

    private readonly Dictionary<string, IfaceClosure> _ifaceClosures = new();

    private bool TakesInterface(FunctionType ft) => ft.ParameterTypes.Any(IsIfaceParam);

    /// <summary>Where a nested function taking an interface is written: its env, made and filled.
    /// Gives back what its local holds — the env, or NULL when it captures nothing.</summary>
    private string EmitIfaceClosureSite(BindStatement nb)
    {
        int id = _closureCounter++;
        var free = ClosureFreeVars(nb.Parameters, nb.Body, out bool capturesFailure);
        free.Remove(nb.Name);   // its own name is the env itself, not a capture
        var freeTypes = free.ToDictionary(v => v, v => _varTypes[v]);
        string? envType = (free.Count > 0 || capturesFailure) ? $"cenv_{id}" : null;
        const string capFailField = "cf_capfail";
        if (envType != null)
        {
            _closureEnvs.AppendLine($"typedef struct {{");
            foreach (var v in free) _closureEnvs.AppendLine($"    {EmitCType(freeTypes[v])} {MangleName(v)};");
            if (capturesFailure) _closureEnvs.AppendLine($"    CufetFailure {capFailField};");
            _closureEnvs.AppendLine($"}} {envType};");
        }
        _ifaceClosures[nb.Name] = new IfaceClosure($"cv_clos{id}", nb, free, freeTypes, capturesFailure, envType,
            CheckedReturn(nb.ReturnType ?? CufetType.Void), new HashSet<string>(StringComparer.Ordinal));
        if (envType == null) return "NULL";

        string envVar = $"cf_cenv{id}";
        _preEmits.Add($"{envType}* {envVar} = ({envType}*)cufet_arena_alloc(sizeof({envType}));");
        foreach (var v in free)
        {
            if (_bindGroup is { } group && group.Members.Contains(v))   // a sibling not made yet
            {
                group.Patches.Add((envVar, v));
                continue;
            }
            _preEmits.Add($"{envVar}->{MangleName(v)} = {EmitExpr(new VariableReference(v, nb.Line, 0))};");
        }
        if (capturesFailure) _preEmits.Add($"{envVar}->{capFailField} = {_currentFailVar};");
        return envVar;
    }

    /// <summary>A call of a nested function taking an interface: the copy for what is passed here.</summary>
    private string EmitIfaceClosureCall(IfaceClosure c, string envExpr, IReadOnlyList<IExpression> args)
    {
        var parameters = c.Bind.Parameters;
        var concretes = new List<string>();
        for (int i = 0; i < parameters.Count && i < args.Count; i++)
        {
            if (!IsIfaceParam(parameters[i].Type)) continue;
            if (TypeOf(args[i]) is not ObjectType cot)
                throw new CompilerException(
                    $"'{c.Bind.Name}': the '{IfaceParamName(parameters[i].Type)}' parameter must receive a concrete " +
                    "object at the call site (interfaces are monomorphized — there is no runtime interface value).");
            concretes.Add(cot.Name);
        }
        string copy = c.Clos + SpecSuffix(concretes);
        if (c.Made.Add(copy)) EmitIfaceClosureCopy(c, copy, concretes);
        var emitted = args.Select((arg, i) => i < parameters.Count && !IsIfaceParam(parameters[i].Type)
            ? EmitAsType(arg, parameters[i].Type) : EmitExpr(arg)).ToList();
        return InOrder(args, emitted, a => $"{copy}({string.Join(", ", new[] { envExpr }.Concat(a))})");
    }

    /// <summary>One copy of a nested function taking an interface, its interface parameters made
    /// concrete. The same steps as EmitClosure's function, over the env made at the site.</summary>
    private void EmitIfaceClosureCopy(IfaceClosure c, string copy, List<string> concretes)
    {
        int k = 0;
        var parameters = c.Bind.Parameters
            .Select(p => IsIfaceParam(p.Type) ? (Type: (CufetType)ObjType(concretes[k++]), p.Name) : p).ToList();
        const string capFailField = "cf_capfail";
        string retC = c.Ret == null ? "void" : EmitCType(c.Ret);
        string self = MangleName(c.Bind.Name);

        var savedVT = new Dictionary<string, CufetType>(_varTypes);
        var savedPre = new List<string>(_preEmits); _preEmits.Clear();
        var savedRet = _currentReturnType; var savedExc = _excOpen; _excOpen = 0;
        var savedFail = _currentFailVar;
        _currentFailVar = c.CapturesFailure ? capFailField : null;
        var savedSelf = _closureSelf; _closureSelf = null;   // its own name is found in _ifaceClosures
        _currentReturnType = c.Ret;
        var savedTaskReturn = _currentTaskReturn; _currentTaskReturn = null;
        _varTypes.Clear();
        foreach (var v in c.Free) _varTypes[v] = c.FreeTypes[v];
        _varTypes[c.Bind.Name] = NestedFunctionType(c.Bind);
        foreach (var (pt, pn) in parameters) _varTypes[pn] = pt;
        if (c.CapturesFailure) _varTypes["the failure"] = TFailMarker;

        var fnBuf = new StringBuilder();
        var sigParams = new[] { "void* cf_envp" }.Concat(parameters.Select(p => $"{EmitCType(p.Type)} {MangleName(p.Name)}"));
        fnBuf.AppendLine($"{retC} {copy}({string.Join(", ", sigParams)}) {{");
        _closureProtos.AppendLine($"{retC} {copy}({string.Join(", ", sigParams)});");
        fnBuf.AppendLine($"    void* {self} = cf_envp; (void){self};");
        if (c.EnvType != null)
        {
            fnBuf.AppendLine($"    {c.EnvType}* cf_env = ({c.EnvType}*)cf_envp;");
            foreach (var v in c.Free)
            {
                if (v == "one")
                    fnBuf.AppendLine($"    {EmitCType(c.FreeTypes[v])} cf_onev_{copy} = cf_env->cv_one; {EmitCType(c.FreeTypes[v])}* cv_one = &cf_onev_{copy};");
                else
                    fnBuf.AppendLine($"    {EmitCType(c.FreeTypes[v])} {MangleName(v)} = cf_env->{MangleName(v)};");
            }
            if (c.CapturesFailure) fnBuf.AppendLine($"    CufetFailure {capFailField} = cf_env->{capFailField};");
        }
        var savedCF = EnterFrame(fnBuf, "    ");
        var savedGroup = _bindGroup; _bindGroup = null;
        EmitBlock(fnBuf, c.Bind.Body, "    ");
        _bindGroup = savedGroup;
        ExitFrame(savedCF);
        fnBuf.AppendLine($"}}");
        fnBuf.AppendLine();
        _closureFns.Append(fnBuf);

        _preEmits.Clear(); _preEmits.AddRange(savedPre);
        _currentReturnType = savedRet; _excOpen = savedExc; _currentFailVar = savedFail;
        _closureSelf = savedSelf; _currentTaskReturn = savedTaskReturn;
        _varTypes.Clear();
        foreach (var kv in savedVT) _varTypes[kv.Key] = kv.Value;
    }

    // A captured variable's declaring rabbit depth. Tracked at the in-rabbit birth sites (Define,
    // foreach iterators); anything untracked is a frame-base binding (param / `one` / with-binding),
    // which lives at depth 0 (outer) and is safe to share.
    private int CaptureDepth(string name) => _varRabbitDepth.TryGetValue(name, out var d) ? d : 0;

    private CufetType? InferBodyReturnTypeWithParams(IReadOnlyList<(CufetType Type, string Name)> parameters, IReadOnlyList<IStatement> body)
    {
        var savedVT = new Dictionary<string, CufetType>(_varTypes);
        foreach (var (pt, pn) in parameters) _varTypes[pn] = pt;
        var ret = InferBodyReturnType(body);
        _varTypes.Clear();
        foreach (var kv in savedVT) _varTypes[kv.Key] = kv.Value;
        return ret;
    }

    // ★ Almost nothing reaches here. `math` and `collections` are written in Cufet, in their own
    // layers (`src/Interpreter/Prelude/*.cufe`), so their member calls emit as ordinary method
    // dispatch — CufetLayerHasMethod routes them before this is consulted. The refusal below is
    // kept as the honest answer for a member no layer defines, because a book name with no member
    // behind it should say so rather than emit something.
    //
    // ⚠ `blueprints's checksum` is the one member that is NATIVE on purpose: it runs over every input
    // on every build, so the cost lands on each build rather than only when a program reaches for
    // it — the trade `math.cufe` and `regex.cufe` make does not carry across. See TypeChecker.Book.
    private string EmitBookFunction(string bookName, string member, IReadOnlyList<IExpression> args)
    {
        if (bookName.Equals("blueprints", StringComparison.OrdinalIgnoreCase)
            && member.Equals("checksum", StringComparison.OrdinalIgnoreCase)
            && args.Count == 1)
        {
            int id      = _freshId++;
            var wrapper = RegisterVoidableStruct(new VoidableType(CufetType.Bits));
            var path    = EmitExpr(args[0]);
            // ⚠⚠ The C half of an algorithm written TWICE. `Interpreter.Book.Checksum` is the other,
            // and nothing checks that they agree except BlueprintChecksumTests, which pins BOTH to the
            // published FNV-1a vectors. Change one and you must change the other.
            //
            // ★ `{0}` leaves `has` at 0, so an unreadable file is void without a second branch —
            // which is the answer a build wants, not an error.
            // ⚠ `bits` is a STRUCT (CufetBits carries its base and width, so `0xFF` prints as it was
            // written), not a bare integer — assigning the raw unsigned long long does not compile.
            // Base 'x' and width 64: a hash reads as hex, and FNV-1a 64 is exactly 64 bits wide.
            _preEmits.Add(
                $"{wrapper} cf_sum{id} = {{0}}; {{ unsigned long long cf_sv{id}; "
                + $"if (cufet_checksum_file({path}, &cf_sv{id})) {{ cf_sum{id}.has = 1; "
                + $"cf_sum{id}.val = (CufetBits){{ .value = cf_sv{id}, .base = 'x', .width = 64 }}; }} }}");
            return $"cf_sum{id}";
        }
        throw new CompilerException($"book '{bookName}' has no member '{member}'.");
    }

    // Handles is void / is not void, voidable-vs-voidable, and voidable-vs-plain-T equality.
    // Returns null when neither operand is void/voidable (the caller falls through).
    private string? EmitVoidableComparison(BinaryExpression b)
    {
        bool eq = b.Op == TokenType.Equal;

        // is void / is not void — one operand is the bare `void` literal.
        if (b.Left is VoidLiteral || b.Right is VoidLiteral)
        {
            var side = b.Left is VoidLiteral ? b.Right : b.Left;
            // Narrowed to the `void` case of a union (`A void` in a judgment): always void. The
            // value is the placeholder byte, so it is evaluated for its effects and then ignored.
            if (TypeOf(side) is VoidType)
                return $"((void)({EmitExpr(side)}), {(eq ? 1 : 0)})";
            // A UNION is void when its tag is the void case's — or never, when it has no such case.
            if (TypeOf(side) is UnionType { Cases: not null } sideUnion)
            {
                int voidCase = UnionMatchCase(sideUnion, CufetType.Void);
                string held = EmitExpr(side);
                string isVoid = voidCase < 0 ? $"((void)({held}), 0)" : $"(({held}).tag == {voidCase})";
                return eq ? $"({isVoid})" : $"(!{isVoid})";
            }
            string v = EmitExpr(side);            // evaluated once; only .has is read
            return eq ? $"(!({v}).has)" : $"(({v}).has)";
        }

        var lt = TypeOf(b.Left);
        var rt = TypeOf(b.Right);

        if (lt is VoidableType && rt is VoidableType)            // voidable vs voidable
        {
            string e = EqCall(EmitExpr(b.Left), EmitExpr(b.Right), lt);
            return eq ? $"({e})" : $"(!({e}))";
        }
        if (lt is VoidableType lv && rt.Equals(lv.Inner))         // voidable vs plain T
            return VoidableVsInner(EmitExpr(b.Left), EmitExpr(b.Right), lv, eq, voidableFirst: true);
        if (rt is VoidableType rv && lt.Equals(rv.Inner))         // plain T vs voidable
            return VoidableVsInner(EmitExpr(b.Right), EmitExpr(b.Left), rv, eq, voidableFirst: false);

        return null;
    }

    // A union beside anything but the SAME union — see RegisterUnionCrossEq. Null when neither side
    // is a union, or both are the same one and its own `_eq` applies.
    private string? UnionCrossEq(BinaryExpression b, string L, string R)
    {
        var lt = TypeOf(b.Left);
        var rt = TypeOf(b.Right);
        if (lt is null || rt is null) return null;
        if (lt is UnionType && rt is UnionType && TypeSig(lt) == TypeSig(rt)) return null;
        if (lt is UnionType left) return $"{RegisterUnionCrossEq(left, rt)}({L}, {R})";
        if (rt is UnionType right) return $"{RegisterUnionCrossEq(right, lt)}({R}, {L})";
        return null;
    }

    // A voidable equals a plain T iff it's present and the value matches.
    // ★★ Each side is worked out ONCE, both always, in the order written — as the interpreter does.
    // The voidable's C used to be pasted in twice, once for `.has` and once for `.val`, so a side
    // with an effect ran twice: `(the delivery from ch) is "x"` took TWO messages off the channel.
    // And the plain side ran only when the voidable was present, after it even when written first.
    private string VoidableVsInner(string voidableExpr, string tExpr, VoidableType voidable, bool eq, bool voidableFirst)
    {
        int id = _freshId++;
        string vv = $"cf_vv{id}", vt = $"cf_vt{id}";
        string vDecl = $"{RegisterVoidableStruct(voidable)} {vv} = {voidableExpr};";
        string tDecl = $"{EmitCType(voidable.Inner)} {vt} = {tExpr};";
        string present = $"({vv}.has && {EqCall($"{vv}.val", vt, voidable.Inner)})";
        string body = voidableFirst ? $"{vDecl} {tDecl}" : $"{tDecl} {vDecl}";
        return $"({{ {body} {(eq ? present : $"!{present}")}; }})";
    }

    private string EmitUnary(UnaryExpression u) => u.Op switch
    {
        TokenType.Minus => $"cufet_neg({EmitExpr(u.Operand)})",
        TokenType.Not when TypeOf(u.Operand) is BitsType
                        => $"cufet_bits_not({EmitExpr(u.Operand)})",
        TokenType.Not   => $"(!{EmitExpr(u.Operand)})",
        _ => throw new CompilerException($"Unary operator '{u.Op}' is not yet supported by the compiler.")
    };

    private string EmitBinary(BinaryExpression b)
    {
        // Void / voidable comparisons first — a bare `void` operand has no standalone C form,
        // so it must be handled before EmitExpr touches the operands.
        if (b.Op is TokenType.Equal or TokenType.NotEqual && EmitVoidableComparison(b) is { } vc)
            return vc;

        // Operator overload: same-type object operands with a registered overload take priority over
        // the numeric path (matching the interpreter's dispatch order). Resolution is exact-nominal
        // with one candidate, so this is a compile-time lookup → a DIRECT CALL. A FALLIBLE overload
        // (its body returns a failure) routes through the standard fallible machinery, exactly like
        // matrix arithmetic below — Try / `but on failure` / propagate all compose for free.
        if (OverloadFor(b) is { } ovl)
        {
            var ort = OverloadReturnType(ovl.LeftTypeName, ovl.RightTypeName, b.Op);
            string call = InOrder(new[] { b.Left, b.Right }, new[] { EmitExpr(b.Left), EmitExpr(b.Right) },
                both => $"{OverloadFnName(ovl.LeftTypeName, ovl.RightTypeName, b.Op)}({both[0]}, {both[1]})");
            return ort is FailureType oft
                ? EmitFallibleCheckGoto(call, RegisterFailableStruct(oft))
                : call;
        }

        // Matrix arithmetic is FALLIBLE (dimension mismatch → failure): a bare matrix op routes
        // through the standard fallible machinery — check-goto in a Try, exactly like a fallible call.
        // Scaling cannot fail, so it is a plain expression — no failable, no check-goto. It is
        // tested BEFORE IsMatrixOp because `matrix * matrix` and `matrix * number` share an
        // operator and only the operand types tell them apart.
        if (IsMatrixScale(b)) return EmitMatrixScale(b);

        if (IsMatrixOp(b))
            return EmitFallibleCheckGoto(EmitMatrixOpRaw(b), RegisterFailableStruct(new FailureType(MatrixType.Instance)));

        string L = EmitExpr(b.Left);
        string R = EmitExpr(b.Right);
        // `and` and `or` on facts already go left to right, and must not work out their right side
        // when the left decides.
        if (b.Op is TokenType.And or TokenType.Or && TypeOf(b.Left) is not BitsType)
            return EmitBinaryOf(b, L, R);
        return InOrder(new[] { b.Left, b.Right }, new[] { L, R }, both => EmitBinaryOf(b, both[0], both[1]));
    }

    // A binary operator over operands already emitted — `L` and `R` are each read once or more.
    private string EmitBinaryOf(BinaryExpression b, string L, string R)
    {
        switch (b.Op)
        {
            // Bit-pattern arithmetic, before the decimal path — the operands are CufetBits,
            // not CufetDec. Division is INTEGER division here.
            case TokenType.Plus    when TypeOf(b.Left) is BitsType: return $"cufet_bits_add({L}, {R}, {b.Line})";
            case TokenType.Minus   when TypeOf(b.Left) is BitsType: return $"cufet_bits_sub({L}, {R}, {b.Line})";
            case TokenType.Star    when TypeOf(b.Left) is BitsType: return $"cufet_bits_mul({L}, {R}, {b.Line})";
            case TokenType.Slash   when TypeOf(b.Left) is BitsType: return $"cufet_bits_div({L}, {R}, {b.Line})";
            case TokenType.Percent when TypeOf(b.Left) is BitsType: return $"cufet_bits_mod({L}, {R}, {b.Line})";
            case TokenType.Plus:    return $"cufet_add({L}, {R}, {b.Line})";
            case TokenType.Minus:   return $"cufet_sub({L}, {R}, {b.Line})";
            case TokenType.Star:    return $"cufet_mul({L}, {R}, {b.Line})";
            case TokenType.Slash:   return $"cufet_div({L}, {R}, {b.Line})";
            case TokenType.Percent: return $"cufet_mod({L}, {R}, {b.Line})";
            // Gates on bit patterns. Note these are function calls, not && / ||: combining two
            // patterns needs both operands, so there is nothing to short-circuit. That
            // asymmetry with the fact case below is deliberate and type-directed.
            case TokenType.And when TypeOf(b.Left) is BitsType: return $"cufet_bits_and({L}, {R})";
            case TokenType.Or  when TypeOf(b.Left) is BitsType: return $"cufet_bits_or({L}, {R})";
            case TokenType.Xor when TypeOf(b.Left) is BitsType: return $"cufet_bits_xor({L}, {R})";
            case TokenType.And:     return $"({L} && {R})";
            case TokenType.Or:      return $"({L} || {R})";
            // On facts, xor cannot short-circuit either — both sides always decide the answer.
            // '!=' on two normalized ints is exclusive-or.
            case TokenType.Xor:     return $"(!!({L}) != !!({R}))";
        }

        // Comparison / equality. Numbers via cufet_cmp; text via strcmp; facts are ints.
        // A union on either side goes first: `4 is x` has a NUMBER on the left, and the number arm
        // below would hand the union to cufet_cmp.
        if (b.Op is TokenType.Equal or TokenType.NotEqual && UnionCrossEq(b, L, R) is { } crossEq)
            return b.Op == TokenType.Equal ? $"({crossEq})" : $"(!({crossEq}))";
        var lt = TypeOf(b.Left);

        // Bit patterns compare on VALUE ALONE, ignoring base and width: 0xFF, 0x00FF and
        // 0b11111111 are the same pattern written three ways. Comparing the structs field by
        // field would call them different, and width must not be load-bearing here.
        if (lt is BitsType)
            return b.Op switch
            {
                TokenType.Equal    => $"(({L}).value == ({R}).value)",
                TokenType.NotEqual => $"(({L}).value != ({R}).value)",
                TokenType.Lt       => $"(({L}).value <  ({R}).value)",
                TokenType.Gt       => $"(({L}).value >  ({R}).value)",
                TokenType.Lte      => $"(({L}).value <= ({R}).value)",
                TokenType.Gte      => $"(({L}).value >= ({R}).value)",
                _ => throw new CompilerException($"Binary operator '{b.Op}' is not yet supported on bits.")
            };

        if (lt is NumberType)
        {
            string cmp = $"cufet_cmp({L}, {R})";
            return b.Op switch
            {
                TokenType.Equal    => $"({cmp} == 0)",
                TokenType.NotEqual => $"({cmp} != 0)",
                TokenType.Lt       => $"({cmp} < 0)",
                TokenType.Gt       => $"({cmp} > 0)",
                TokenType.Lte      => $"({cmp} <= 0)",
                TokenType.Gte      => $"({cmp} >= 0)",
                _ => throw new CompilerException($"Binary operator '{b.Op}' is not yet supported by the compiler.")
            };
        }

        if (lt is TextType)
            return b.Op switch
            {
                TokenType.Equal    => $"(strcmp({L}, {R}) == 0)",
                TokenType.NotEqual => $"(strcmp({L}, {R}) != 0)",
                _ => throw new CompilerException($"Text comparison '{b.Op}' is not yet supported by the compiler.")
            };

        // ★ Everything else compares through EqCall — the ONE place that knows how each type
        // does it: records structurally, objects nominally, series element-wise and in order,
        // maps and matrices by reference (which is what the interpreter does for them), facts as
        // ints. Its default arm refuses by name, so a type nobody taught it fails loudly.
        //
        // ⚠ This used to be two branches: records/objects/series through EqCall, and then a
        // CATCH-ALL emitting `==` "for facts and maps". Anything else the checker allowed landed
        // in that catch-all and became `==` on a C STRUCT, which gcc rejects — so `hopper is
        // grace` type-checked, interpreted to false, and would not build. A function value
        // compared the same way and broke identically. The catch-all was the bug: it assumed
        // what was left rather than saying it, so each new type joined it silently.
        if (b.Op is TokenType.Equal or TokenType.NotEqual)
        {
            string eq = EqCall(L, R, lt);
            return b.Op == TokenType.Equal ? $"({eq})" : $"(!({eq}))";
        }
        throw new CompilerException(
            $"Binary operator '{b.Op}' on a '{FormatTypeName(lt)}' is not supported (only is / is not).");
    }

    // cv_ prefix avoids C keyword collisions (e.g. Cufet "double" → cv_double).
    // Hyphens (and the spaces in a filled-in name) become underscores; Cufet identifiers never
    // contain underscores, so no collision. See CIdent — one flattening rule, used everywhere.
    private static string MangleName(string name) => "cv_" + CIdent(name);

    // Maps a Cufet type to its C type. Records are value structs (synthesized per shape);
    // text is an immutable const char*; series/maps are arena pointers. Objects/maps are
    // not yet lowered (later slices) — the default arm defers cleanly.
    private string EmitCType(CufetType? type) => EmitCTypeRaw(type == null ? null : NoStashes(type));

    private string EmitCTypeRaw(CufetType? type) => type switch
    {
        null       => "void",
        NumberType => "CufetDec",
        BitsType   => "CufetBits",
        FactType   => "int",
        TextType   => "const char*",
        // ★ A foreign pointer, held and handed back and never read through. `void*` deliberately —
        // whatever C called it, Cufet knows only that it is an address, so there is no type here to
        // get wrong and no layout to compute.
        AddressType => "void*",
        SeriesType st => RegisterSeriesStruct(st) + "*",   // series are arena pointers (reference type)
        ChaseType => ChaseCType(),                        // one fixed struct, arena pointer
        RecordType rt => RegisterRecordStruct(rt),
        ObjectType ot => ObjStructName(ot.Name),
        VoidableType vt => RegisterVoidableStruct(vt),
        MapType mt => RegisterMapStruct(mt) + "*",   // maps are arena pointers (reference type)
        SetType st => RegisterSetStruct(st) + "*",   // a set is the map it is stored as
        FailureType ft => RegisterFailableStruct(ft),
        FailureMarkerType => "CufetFailure",         // a caught / bare failure (message + category)
        ReadableStreamType or WritableStreamType => "FILE*",   // a stream is an open FILE* (or stdin)
        RabbitType => "cufet_rabbit",                          // a rabbit is its name, as in the interpreter
        ChannelType => "cufet_chan*",                          // a channel is a shared mutex/condvar queue
        // ★ A task handle is its result box, shared by pointer exactly as a channel is. This arm
        // used to be missing, and ONE call site special-cased around it (`CapCType` asked
        // `is TaskHandleType ? "cufet_rbox*" : EmitCType(…)`) — so the C type of a task handle was
        // decided outside the switch that decides every other type's, and anything else asking
        // this got a compiler exception instead of an answer. Found by the per-type audit.
        TaskHandleType => "cufet_rbox*",
        MatrixType => MatrixCType(),                           // a matrix is an arena pointer (reference type)
        // ★ `void` as a VALUE (ruled 2026-11-29): one that says only that it is there — a channel's
        // signal, a map used as a set of keys, a generic filled with void. The placeholder byte a
        // union's void case already holds, always 0. A function that gives nothing back never gets
        // here: its return type reaches the backend as null, which is C's `void` above.
        VoidType => "char",
        // A nested function taking an interface is no value (the checker refuses it as one): its
        // local holds only its captures, and each call picks the copy for what it passes.
        FunctionType ft when TakesInterface(ft) => "void*",
        FunctionType ft => RegisterFuncStruct(ft),             // a function value is a {fn, env} value struct
        // ★★ An axiom VALUE is the same {fn, env} struct a function value is, pointing at a thunk
        // that marshals, calls the wrapper and converts back. Not a bare C function pointer to the
        // wrapper: the wrapper speaks C's types (CufetForeignWhole, const char*), and a value that
        // could be passed to anything expecting a callable has to speak Cufet's. Sharing the struct
        // is what makes passing, storing and calling one work with no new machinery at all.
        AxiomType ax => RegisterFuncStruct(AsFunctionType(ax)),
        UnionType uop when uop.Cases == null => MarkOpenUnion(),   // ALL open unions share one struct
        UnionType u1c when u1c.Cases is { Count: 1 } => EmitCType(u1c.Cases[0]),   // 1-case union IS that type
        UnionType ut => RegisterUnionStruct(ut),               // a closed union is a {tag, payload} value struct

        _ => throw new CompilerException(
                $"the compiler cannot represent a {FormatTypeName(type!)} yet.")
    };

    // Emits a number literal as a CufetDec constructor, decomposing the C# decimal
    // into its 96-bit coefficient (hi/lo halves), scale, and sign via decimal.GetBits.
    // This is bit-identical to the interpreter because both start from the same decimal.
    private static string EmitNumberLiteral(decimal d)
    {
        int[] bits = decimal.GetBits(d);
        ulong lo   = (uint)bits[0];
        ulong mid  = (uint)bits[1];
        ulong hi   = (uint)bits[2];
        int flags  = bits[3];
        int scale  = (flags >> 16) & 0xFF;
        int sign   = flags < 0 ? 1 : 0;
        ulong lo64 = (mid << 32) | lo;   // low 64 bits of the coefficient
        ulong hi64 = hi;                 // high 32 bits of the coefficient
        return $"cufet_dec_lit({hi64}ULL, {lo64}ULL, {scale}, {sign})";
    }

    // The lexer resolves escape sequences, so StringLiteral.Value is the cooked string.
    // Re-escape it for C: backslash and double-quote must be escaped; control chars normalized.
    // Fills made so far — each one's argument temporaries are named after it.
    private int _fillCount;

    /// <summary>`eq-function on (…)` — the source's text with every hole filled, as a `const char*`.</summary>
    /// <remarks>
    /// ★ Cut at its holes by <see cref="ForeignC.Holes"/> — the cut the interpreter fills — and
    /// built as a chain of appends, so nothing pasted in is ever searched for a hole. The arguments
    /// are worked out first, left to right, as every call's are; the renderers are the runtime's
    /// twins of ForeignC.FillTerm, FillText and FillNumber.
    /// </remarks>
    private string EmitFill(CastExpression fill, AxiomLiteral axiom)
    {
        int id = _fillCount++;
        var steps = new StringBuilder("({ ");
        var render = new string[axiom.Parameters.Count];
        for (int i = 0; i < axiom.Parameters.Count; i++)
        {
            var (type, name) = axiom.Parameters[i];
            string temp = $"cf_fill{id}_{i}";
            string ctype = type switch { NumberType => "CufetDec", FactType => "int", _ => "const char*" };
            steps.Append($"{ctype} {temp} = {EmitExpr(fill.Args[i])}; ");
            render[i] = type switch
            {
                TermType   => $"cufet_fill_term({temp}, {EscapeStringLiteral(name)}, {fill.Line})",
                TextType   => $"cufet_fill_text({temp})",
                NumberType => $"cufet_fill_number({temp})",
                FactType   => $"({temp} ? \"1\" : \"0\")",
                _          => temp,   // code: complete source already
            };
        }
        string text = "\"\"";
        foreach (var (piece, hole) in ForeignC.Holes(axiom.Source, axiom.Parameters))
        {
            if (hole >= 0) text = $"cufet_str_concat({text}, {render[hole]})";
            else if (piece.Length > 0) text = $"cufet_str_concat({text}, {EscapeStringLiteral(piece)})";
        }
        return steps.Append(text).Append("; })").ToString();
    }

    private static string EscapeStringLiteral(string value)
    {
        var sb = new StringBuilder("\"");
        foreach (char c in value)
            sb.Append(c switch
            {
                '\\' => "\\\\",
                '"'  => "\\\"",
                '\n' => "\\n",
                '\t' => "\\t",
                '\r' => "\\r",
                _    => c.ToString()
            });
        sb.Append('"');
        return sb.ToString();
    }
}
