namespace Cufet.Interpreter;

/// <summary>Which methods change `one`, so none is cast on something permanent.</summary>
/// <remarks>
/// ★ A permanent value's contents are frozen (2026-12-01), and a method cast on one runs on a COPY
/// (see VariableReference.CopiedOut). A method that changes `one` would change only that copy and
/// lose the change without a word, so the cast is refused instead.
///
/// "Changes `one`" is decided from the method's own body and its own type's other methods, never
/// from anything further away (ruled 2026-12-02, "1b"). A method changes `one` when its body
///   • writes into anything that starts at `one`, or at a name that shares what `one` holds;
///   • hands `one`, or anything of `one`'s holding a container, to a call — a function, or a method
///     cast on something of `one`'s; or
///   • casts another method of its own type on `one` itself, and THAT method changes `one`.
/// A method whose body was never checked here counts as changing.
///
/// ⚠ PROVISIONAL, on purpose: a method that only hands `one`'s contents to a helper which only
/// READS them is refused too. Following each call into its callee would accept it, but would make
/// a call's verdict depend on code anywhere in the program. Measured 2026-12-02 over examples/ and
/// self-hosting/: 563 of 918 methods count as changing, against 559 for following every call, and
/// no program cast any method on a permanent value. Widening it later refuses nothing that passes
/// today; say so if a real program needs it.
/// </remarks>
public sealed partial class TypeChecker
{
    private sealed class ChangeFacts
    {
        public readonly HashSet<string> Written = new(StringComparer.Ordinal);
        public readonly HashSet<string> Passed = new(StringComparer.Ordinal);
        public readonly List<(string Name, string Root)> Aliases = new();
        public readonly HashSet<string> Siblings = new(StringComparer.Ordinal);
    }

    private sealed record ChangingCast(
        string Method, string MethodName, string Message, string Context, string Attempt, string Fix, int Line, int Column);

    private readonly Dictionary<string, ChangeFacts> _changeFacts = new(StringComparer.Ordinal);
    private readonly List<ChangingCast> _castsOnFrozen = new();

    /// <summary>The method whose body is being checked, as `owner's name`; null outside one.</summary>
    private string? _changingKey;

    private static string MethodKey(string owner, string method) => $"{owner}'s {method}";

    private ChangeFacts? Changing =>
        _changingKey is { } key ? (_changeFacts.TryGetValue(key, out var facts) ? facts : _changeFacts[key] = new()) : null;

    /// <summary>A write into <paramref name="target"/>, inside the method being checked.</summary>
    private void NoteWriteInMethod(IExpression target)
    {
        if (Changing is { } facts && AccessRoot(target) is VariableReference root) facts.Written.Add(root.Name);
    }

    /// <summary><paramref name="name"/> now holds <paramref name="value"/>: shared with its root when it holds a container.</summary>
    private void NoteAliasInMethod(string? name, IExpression value, CufetType? type)
    {
        if (name != null && Changing is { } facts && AccessRoot(value) is VariableReference root && CopiedWhenItMoves(type))
            facts.Aliases.Add((name, root.Name));
    }

    /// <summary>A call checked: what it hands over, and, for a method on something frozen, the cast to judge at the end.</summary>
    private void NoteChangesAtCall(IReadOnlyList<IExpression> args, IReadOnlyList<CufetType?> types,
                                   IExpression? receiver, IExpression function, int line, int column)
    {
        string? member = receiver is null ? null
            : function switch { PossessiveAccess pa => pa.Member, VariableReference vr => vr.Name, _ => null };

        if (Changing is { } facts)
        {
            for (int i = 0; i < args.Count; i++)
                if (AccessRoot(args[i]) is VariableReference root && CopiedWhenItMoves(types[i]))
                    facts.Passed.Add(root.Name);
            if (receiver is VariableReference { Name: "one" } && member != null
                && TryLookup("one", out var self) && self!.Type is ObjectType selfType
                && FindMethodInOtOrPromoted(selfType, member) is not null)
                facts.Siblings.Add(MethodKey(selfType.Name, member));
            else if (receiver != null && AccessRoot(receiver) is VariableReference root)
                facts.Passed.Add(root.Name);
        }

        if (member != null && receiver != null && MemberOwnerType(InferType(receiver)) is ObjectType owner
            && FrozenReceiver(receiver, member) is { } frozen)
            _castsOnFrozen.Add(frozen with { Method = MethodKey(owner.Name, member), Line = line, Column = column });
    }

    /// <summary>What to say when a method that changes `one` is cast on <paramref name="receiver"/>; null when it is not frozen.</summary>
    /// <remarks>The same two cases RefuseWriteIntoPermanent refuses a write into.</remarks>
    private ChangingCast? FrozenReceiver(IExpression receiver, string member)
    {
        for (var expr = receiver; expr != null; )
        {
            if (expr is PossessiveAccess { Target: var holder, Member: var field }
                && InferType(holder) is ObjectType ot && IsPermanentInOtOrPromoted(ot, field))
                return new ChangingCast("", member,
                    $"'{field}' is permanent, and '{member}'",
                    $"It is set when the {ot.Name} is made, and what it holds never changes after",
                    $"cast '{member}' on '{field}'",
                    $"Cast it on a copy: 'Define mine as {(holder is VariableReference h ? h.Name : "it")}'s {field}.' gives one you can change.",
                    0, 0);
            expr = expr switch
            {
                SeriesAccess access     => access.Target,
                MapLookup lookup        => lookup.Map,
                PossessiveAccess f      => f.Target,
                RecordNamedAccess named => named.Record,
                _                       => null,
            };
        }
        if (AccessRoot(receiver) is VariableReference root && TryLookup(root.Name, out var info)
            && info!.Permanent && !info.IsParameter && info.Type is not AxiomType)
            return new ChangingCast("", member,
                $"'{root.Name}' is permanent, and '{member}'",
                $"It was fixed on line {info.EstablishingLine}, and what it holds can't change either",
                $"cast '{member}' on '{root.Name}'",
                $"Cast it on a copy: 'Define mine as {root.Name}.' gives one you can change. If it needs to change itself, define it without 'permanently'.",
                0, 0);
        return null;
    }

    /// <summary>Once every body is checked: refuses the first cast on something frozen of a method that changes `one`.</summary>
    /// <remarks>
    /// The first by its line, whatever order the bodies were checked in; on one line, the first noted.
    /// The refusal says the method CHANGES `one` only when its body, or a sibling's it casts, writes
    /// into it; one that only hands `one`'s contents to a call, or reaches a method never checked
    /// here, MAY change it — that is the provisional part, and the words do not claim more.
    /// </remarks>
    private void RefuseCastsThatChangeFrozen()
    {
        if (_castsOnFrozen.Count == 0) return;
        var surely = Settle(facts => facts.Written.Overlaps(Sharing(facts)), unknownChanges: false);
        var maybe  = Settle(facts => facts.Written.Overlaps(Sharing(facts)) || facts.Passed.Overlaps(Sharing(facts)), unknownChanges: true);
        var first = _castsOnFrozen
            .Where(c => maybe.Contains(c.Method) || !_changeFacts.ContainsKey(c.Method))
            .OrderBy(c => c.Line).FirstOrDefault();
        if (first != null)
            throw TypeError(first.Message + (surely.Contains(first.Method) ? " changes it" : " may change it"),
                            first.Context, first.Line, first.Column, first.Attempt, first.Fix);
    }

    /// <summary>The methods that change `one` by <paramref name="directly"/>, or by casting a sibling that does.</summary>
    private HashSet<string> Settle(Func<ChangeFacts, bool> directly, bool unknownChanges)
    {
        var changes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (key, facts) in _changeFacts)
            if (directly(facts)) changes.Add(key);
        for (bool grew = true; grew; )
        {
            grew = false;
            foreach (var (key, facts) in _changeFacts)
                if (!changes.Contains(key)
                    && facts.Siblings.Any(s => changes.Contains(s) || (unknownChanges && !_changeFacts.ContainsKey(s))))
                    grew = changes.Add(key) | grew;
        }
        return changes;
    }

    /// <summary>`one`, and every name in the method that shares what it holds.</summary>
    private static HashSet<string> Sharing(ChangeFacts facts)
    {
        var sharing = new HashSet<string>(StringComparer.Ordinal) { "one" };
        for (bool grew = true; grew; )
        {
            grew = false;
            foreach (var (name, root) in facts.Aliases)
                if (sharing.Contains(root)) grew = sharing.Add(name) | grew;
        }
        return sharing;
    }
}
