using System.Diagnostics;
using Cufet.Lexer;

namespace Cufet.Interpreter;

/// <summary>What ends a narrowing: a new value that might not pass the test the narrowing came from.</summary>
/// <remarks>
/// ★ `x becomes x + 1` leaves a number a number, and so ends nothing (ruled 2026-12-26). Every value
/// given to a name is written down with its type, and a narrowing put back at the end of a block is
/// measured against each one given since. A loop is asked what its body gives before the body is
/// checked, since it runs again (see Glance).
///
/// ⚠ A CALL never ends one. A function holds its own copy of what it captured, taken when it was made,
/// so `The x becomes "a".` inside it changes nothing out here (REFERENCE, Closures).
/// </remarks>
public sealed partial class TypeChecker
{
    /// <summary>A value given to a variable: its number, the value's type (null where nothing says),
    /// and what the variable is declared to hold.</summary>
    private readonly record struct Given(int Variable, CufetType? Type, CufetType? Held);

    // Every value given so far, in order.
    private readonly List<Given> _given = [];

    /// <summary>The number of the variable a name stands for here, or 0 for a name nothing has.</summary>
    /// <remarks>
    /// ★ A narrowing belongs to a VARIABLE, not to a name. `For each x in …`, `a shadow x`, a parameter
    /// and a judgment's `it` are each another variable that may share a name with a tested one, and a
    /// test of one says nothing about the other (2026-12-26).
    /// </remarks>
    private int VariableOf(string name) => TryLookup(name, out var info) ? info.Serial : 0;

    private CufetType? NarrowedNow(string name) =>
        _narrowed.Count == 0 ? null : _narrowed.GetValueOrDefault(VariableOf(name));

    private void PutNarrowing(int variable, CufetType? type)
    {
        if (type != null) _narrowed[variable] = type; else _narrowed.Remove(variable);
    }

    private void PutAllNarrowings(Dictionary<int, CufetType> narrowings)
    {
        _narrowed.Clear();
        foreach (var (variable, type) in narrowings) _narrowed[variable] = type;
    }

    private void Give(string name, CufetType? type)
    {
        var given = new Given(VariableOf(name), type, HeldNow(name));
        _given.Add(given);
        EndUnlessPassing(given);
    }

    /// <summary>Ends the variable's narrowing when the value would not pass it; says whether it did.</summary>
    private bool EndUnlessPassing(Given given) =>
        _narrowed.TryGetValue(given.Variable, out var narrowed) && !StillPasses(given, narrowed) && _narrowed.Remove(given.Variable);

    /// <summary>Does this value leave what a test proved of the variable true?</summary>
    /// <remarks>
    /// ⚠ Of a union, only the very cases it was narrowed to: a cat put into a `(cat or animal)` that
    /// was narrowed to `animal` is held as a cat, and reading it as the other case reads the wrong one.
    /// </remarks>
    private static bool StillPasses(Given given, CufetType narrowed)
    {
        if (given.Type is null) return false;
        if (narrowed.Equals(given.Type)) return true;
        var held = given.Held is VoidableType { Inner: var inner } ? inner : given.Held;
        if (held is not UnionType) return held != null && IsAssignable(narrowed, given.Type);
        var kept = CasesOf(narrowed);
        return CasesOf(given.Type).All(one => kept.Any(one.Equals));
    }

    private static IReadOnlyList<CufetType> CasesOf(CufetType type) => type switch
    {
        UnionType { Cases: { } cases } => cases,
        VoidableType { Inner: var inner } => [.. CasesOf(inner), CufetType.Void],
        _ => [type],
    };

    /// <summary>Ends each narrowing a value given since then would not pass.</summary>
    private void EndNarrowingsGivenSince(int mark)
    {
        for (int i = mark; i < _given.Count && _narrowed.Count > 0; i++) EndUnlessPassing(_given[i]);
    }

    // ── Loops ─────────────────────────────────────────────────────────────

    /// <summary>Ends, before a loop is checked, each narrowing one of its turns may end: the body is
    /// checked once and runs many times, so what holds at its top must hold on the second turn too. Says what is left.</summary>
    private int[] EndNarrowingsATurnMayEnd(IReadOnlyList<IStatement> body, HashSet<object>? leftOut = null)
    {
        // Again after each one ended: a value read from a name that is no longer narrowed is wider.
        for (bool ended = true; ended && _narrowed.Count > 0;)
        {
            ended = false;
            foreach (var (name, type) in new Glance(this).Turn(body, leftOut))
                ended |= EndUnlessPassing(new Given(VariableOf(name), type, HeldNow(name)));
        }
        return [.. _narrowed.Keys];
    }

    /// <summary>Nothing the glance let stand was ended by the body itself: the two agree on what it gives.</summary>
    [Conditional("DEBUG")]
    private void CheckTheGlance(int[] left) =>
        Debug.Assert(left.All(_narrowed.ContainsKey), "a loop's body ended a narrowing the glance let stand");

    private void CheckLoopBody(IReadOnlyList<IStatement> body)
    {
        var left = EndNarrowingsATurnMayEnd(body);
        CheckBlock(body);
        CheckTheGlance(left);
    }

    // ── An automatic rabbit's task ────────────────────────────────────────

    /// <summary>What a task of an automatic rabbit may count on: the narrowings that stand from the
    /// rabbit's `Pull` to its `Done.`, and the names its body gives another value on the way.</summary>
    private readonly record struct ToDone(Dictionary<int, CufetType> Held, HashSet<string> Given);

    // One for each open rabbit, innermost last; null for one that is not automatic.
    private readonly List<ToDone?> _heldToDone = [];

    /// <remarks>
    /// ★ The chosen task runs at the rabbit's `Done.`, not where it is written, so a line after it may
    /// have given a narrowed variable another kind of value by then. What the tasks themselves give is
    /// left out: one of them runs, once, and nothing it changes comes before it.
    /// </remarks>
    private ToDone HeldToDone(IReadOnlyList<IStatement> body)
    {
        var inner = new HashSet<object>(ReferenceEqualityComparer.Instance);
        AstSearch.Visit(body, node => { if (node is PullRabbitStatement rabbit) AstSearch.Visit(rabbit.Body, part => { if (part is LaunchTaskStatement) inner.Add(part); }); });
        var byTasks = new HashSet<object>(ReferenceEqualityComparer.Instance);
        AstSearch.Visit(body, node =>
        {
            if (node is LaunchTaskStatement task && !inner.Contains(task))
                AstSearch.Visit(task.Body, part => { if (part is BecomesStatement) byTasks.Add(part); });
        });
        var given = new HashSet<string>(StringComparer.Ordinal);
        AstSearch.Visit(body, node => { if (node is BecomesStatement becomes && !byTasks.Contains(node)) given.Add(becomes.Name); });

        var now = new Dictionary<int, CufetType>(_narrowed);
        EndNarrowingsATurnMayEnd(body, byTasks);
        var held = new Dictionary<int, CufetType>(_narrowed);
        PutAllNarrowings(now);
        return new ToDone(held, given);
    }

    /// <summary>Leaves only the narrowings that will stand at `Done.`, and hands back those there were.</summary>
    private Dictionary<int, CufetType> NarrowForDone(ToDone toDone)
    {
        var now = new Dictionary<int, CufetType>(_narrowed);
        foreach (var name in toDone.Given)
            if (VariableOf(name) is var variable && _narrowed.ContainsKey(variable))
                PutNarrowing(variable, toDone.Held.GetValueOrDefault(variable));
        return now;
    }

    /// <summary>What a loop's body gives each name, read off the tree without checking it.</summary>
    /// <remarks>
    /// ★ It has to be known before the body is checked, and only checking a value says its type for
    /// certain. So this types the plain values (sums, texts, names, calls of a named function, items
    /// and entries) and says null for the rest, which ends the narrowing: the refusal then says to
    /// test inside the loop. ⚠ What it does say must be what the checker will say.
    /// </remarks>
    private sealed class Glance(TypeChecker checker)
    {
        private readonly List<(string Name, CufetType? Type)> _found = [];
        private readonly HashSet<object> _reached = new(ReferenceEqualityComparer.Instance);

        /// <summary>What is known at one line: the body's own names, and what a test there proved.</summary>
        private sealed class Known
        {
            public readonly Dictionary<string, CufetType?> Own = new(StringComparer.Ordinal);
            public readonly Dictionary<string, CufetType> Proved = new(StringComparer.Ordinal);
            public Known Copy()
            {
                var copy = new Known();
                foreach (var (name, type) in Own) copy.Own[name] = type;
                foreach (var (name, type) in Proved) copy.Proved[name] = type;
                return copy;
            }
            public void Bind(string name, CufetType? type) { Own[name] = type; Proved.Remove(name); }
            public void Forget(IEnumerable<string> names) { foreach (var name in names) Proved.Remove(name); }
        }

        public List<(string Name, CufetType? Type)> Turn(IReadOnlyList<IStatement> body, HashSet<object>? leftOut = null)
        {
            var all = new List<BecomesStatement>();
            AstSearch.Visit(body, node => { if (node is BecomesStatement becomes) all.Add(becomes); });
            Block(body, new Known());
            foreach (var becomes in all)
                if (!_reached.Contains(becomes) && leftOut?.Contains(becomes) != true) _found.Add((becomes.Name, null));
            return _found;
        }

        private void Block(IReadOnlyList<IStatement> statements, Known known)
        {
            foreach (var statement in statements)
                switch (statement)
                {
                    case DefineStatement define:
                        known.Bind(define.Name, define.DeclaredType ?? TypeOf(define.Value, known));
                        break;
                    case BecomesStatement becomes:
                        _reached.Add(becomes);
                        if (!known.Own.ContainsKey(becomes.Name)) _found.Add((becomes.Name, TypeOf(becomes.Value, known)));
                        known.Proved.Remove(becomes.Name);
                        break;
                    case IfStatement test:
                        foreach (var arm in test.Arms)
                        {
                            var inArm = known.Copy();
                            Prove(arm.Condition, inArm, holds: true);
                            Block(arm.Body, inArm);
                        }
                        if (test.ElseBody != null)
                        {
                            var otherwise = known.Copy();
                            if (test.Arms.Count == 1) Prove(test.Arms[0].Condition, otherwise, holds: false);
                            Block(test.ElseBody, otherwise);
                        }
                        foreach (var arm in test.Arms) known.Forget(ReboundNames(arm.Body));
                        if (test.ElseBody != null) known.Forget(ReboundNames(test.ElseBody));
                        else if (test.Arms.Count == 1 && (DefinitelyReturns(test.Arms[0].Body) || LeavesTheBlock(test.Arms[0].Body)))
                            Prove(test.Arms[0].Condition, known, holds: false);
                        break;
                    case WhileStatement loop:       Inner(loop.Body, known); break;
                    case RepeatUntilStatement loop: Inner(loop.Body, known); break;
                    case ForEachStatement each:
                        Inner(each.Body, known, each.IteratorName ?? "it", TypeOf(each.Series, known) switch
                        {
                            SeriesType series => series.ElementType,
                            SetType set       => set.ElementType,
                            ChaseType         => CufetType.Text,
                            _                 => null,
                        });
                        break;
                    case PullRabbitStatement rabbit: Inner(rabbit.Body, known); break;
                    case TryStatement attempt:
                        Inner(attempt.Body, known);
                        if (attempt.FailureHandler != null) Inner(attempt.FailureHandler, known);
                        if (attempt.ExceptionHandler != null) Inner(attempt.ExceptionHandler, known);
                        break;
                }
        }

        /// <summary>A block that may run more than once, or stop part way.</summary>
        private void Inner(IReadOnlyList<IStatement> body, Known known, string? iterator = null, CufetType? each = null)
        {
            known.Forget(ReboundNames(body));
            var inside = known.Copy();
            if (iterator != null) inside.Bind(iterator, each);
            Block(body, inside);
        }

        private void Prove(IExpression test, Known known, bool holds)
        {
            var proved = new Dictionary<string, CufetType?>(StringComparer.Ordinal);
            Collect(test, known, holds, proved);
            foreach (var (name, type) in proved)
                if (type != null) known.Proved[name] = type;
        }

        private void Collect(IExpression test, Known known, bool holds, Dictionary<string, CufetType?> proved)
        {
            // A name both sides of an `and` prove is left as it was: see ConjunctNarrowings.
            void Add(string name, CufetType? type)
            {
                if (type != null) proved[name] = holds && proved.ContainsKey(name) ? null : type;
            }
            switch (test)
            {
                case BinaryExpression { Op: TokenType.And or TokenType.Or } pair:
                    if (pair.Op == TokenType.And != holds) break;
                    Collect(pair.Left, known, holds, proved);
                    Collect(pair.Right, known, holds, proved);
                    break;
                case BinaryExpression { Op: TokenType.Equal or TokenType.NotEqual, Right: VoidLiteral, Left: VariableReference read } compared:
                    if (compared.Op == TokenType.NotEqual == holds && Named(read.Name, known, declared: true) is VoidableType { Inner: var inner })
                        Add(read.Name, inner);
                    break;
                case IsTypeCheck { Target: VariableReference read } check:
                    if (Named(read.Name, known, declared: true) is { } held)
                        Add(read.Name, check.Negated != holds ? Meet(held, check.Type) : held is UnionType ? RemoveFromUnion(held, check.Type) : null);
                    break;
            }
        }

        private CufetType? Named(string name, Known known, bool declared = false)
        {
            if (!declared && known.Proved.TryGetValue(name, out var proved)) return proved;
            if (known.Own.TryGetValue(name, out var own)) return own;
            if (!declared && checker.NarrowedNow(name) is { } narrowed) return narrowed;
            // `it` is a judgment's or a loop's, whichever is nearest, and which is not worked out here.
            return name != "it" && checker.TryLookup(name, out var info) ? info.Type : null;
        }

        private CufetType? TypeOf(IExpression value, Known known)
        {
            CufetType? Of(IExpression part) => TypeOf(part, known);
            bool Number(IExpression part) => Of(part) is NumberType;
            switch (value)
            {
                case NumberLiteral:      return CufetType.Number;
                case StringLiteral:      return CufetType.Text;
                case BooleanLiteral:     return CufetType.Fact;
                case VoidLiteral:        return CufetType.Void;
                case TextJoin or TextConvert or TextReplace or TextCase or TextTrim: return CufetType.Text;
                case SeriesLength:       return CufetType.Number;
                case VariableReference read: return Named(read.Name, known);
                case UnaryExpression { Op: TokenType.Minus } less when Number(less.Operand): return CufetType.Number;
                case BinaryExpression { Op: TokenType.Plus or TokenType.Minus or TokenType.Star or TokenType.Slash or TokenType.Percent } sum
                    when Number(sum.Left) && Number(sum.Right): return CufetType.Number;
                case NumberConvert { Value: var from } when Of(from) is TextType or VoidableType { Inner: TextType }: return new VoidableType(CufetType.Number);
                case ButVoidDefault either when Of(either.Voidable) is VoidableType { Inner: var there }: return there;
                case ConditionalExpression either when Of(either.Value) is { } one && Of(either.Alternative) is { } other && one.Equals(other):
                    return one;
                case RangeExpression:    return new SeriesType(CufetType.Number);
                case SeriesLiteral { Annotation: null, Elements: [var first, ..] } all
                    when Of(first) is { } alike && all.Elements.All(one => alike.Equals(Of(one))):
                    return new SeriesType(alike);
                case SeriesAccess item when Of(item.Target) is SeriesType { ElementType: var element }: return element;
                case MapLookup entry when Of(entry.Map) is MapType { ValueType: var kept }: return kept is VoidableType ? kept : new VoidableType(kept);
                case CastExpression { Function: VariableReference called } when !known.Own.ContainsKey(called.Name)
                    && checker.TryLookup(called.Name, out var info) && info.Type is FunctionType { ReturnType: { } gives }
                    && gives is not FailureType:
                    return gives;
                default: return null;
            }
        }
    }
}
