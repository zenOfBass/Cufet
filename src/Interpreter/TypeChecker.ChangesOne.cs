namespace Cufet.Interpreter;

/// <summary>Which methods change `one`, so none is cast on something permanent, nor in a task on something
/// made outside it. A getter runs on its object as a method does, and is held to the same.</summary>
/// <remarks>
/// ★ A permanent value's contents are frozen (2026-12-01), and a method cast on one runs on a COPY
/// (see VariableReference.CopiedOut). A method that changes `one` would change only that copy and
/// lose the change without a word, so the cast is refused instead. A task has its own copy of what it
/// uses from outside, so the same is true there (2026-12-31).
///
/// Two halves. HERE: the method writes into something that starts at `one`, or runs one that does on
/// `one` or on something that starts at it. In TypeChecker.Sharing: what `one` HOLDS and other names may
/// share, a series or a map, is changed through another name for it or by a function it is handed to.
/// A method whose body was never checked here counts as changing.
///
/// ★ Until 2026-12-31 handing what `one` holds to any function counted as changing it (ruled 2026-12-02,
/// "1b": following each call would have been a second analysis, and nothing had asked for one). The
/// region rules' own answers are followed now, so one that only hands it to a reader is accepted.
/// </remarks>
public sealed partial class TypeChecker
{
    private sealed class ChangeFacts
    {
        /// <summary>It writes into something that starts at `one`.</summary>
        public bool Writes;
        /// <summary>What it runs on `one`, or on something that starts at it.</summary>
        public readonly HashSet<string> Runs = new(StringComparer.Ordinal);
    }

    private sealed record ChangingCast(
        List<string> Behind, string MethodName, string Message, string Context, string Attempt, string Fix, int Line, int Column);

    /// <summary>A method cast, and the methods it may reach, each as `owner's name`: every type's own when
    /// it is cast through an interface.</summary>
    /// <param name="Reads">A getter, which is read and not cast.</param>
    private sealed record MethodCast(string Method, List<string> Behind, bool Reads, int Line, int Column);

    private readonly Dictionary<string, ChangeFacts> _changeFacts = new(StringComparer.Ordinal);
    private readonly List<ChangingCast> _castsOnFrozen = new();

    // What each method is cast on, and the method. By the expression: `snack` in `Cast snack's bite.` and
    // in `Cast bite on (snack).`
    private readonly Dictionary<IExpression, (string Method, List<string> Behind, bool Reads)> _castOn = new(ReferenceEqualityComparer.Instance);
    // Each method cast in a function on something it captured, and in a task on something from outside it.
    private readonly List<(StoreSummary Function, string Name, MethodCast Cast)> _changedByMethod = [];
    private readonly List<(LaunchTaskStatement Task, string Name, MethodCast Cast)> _castsInTasks = [];
    // Settled once every body has been checked: the methods that change `one`, and those that may.
    private HashSet<string> _surelyChanging = [], _likelyChanging = [];

    /// <summary>The method whose body is being checked, as `owner's name`; null outside one.</summary>
    private string? _changingKey;

    private static string MethodKey(string owner, string method) => $"{owner}'s {method}";
    private static string GetterKey(string owner, string getter) => $"{owner}'s get {getter}";
    private static string SetterKey(string owner, string setter) => $"{owner}'s set {setter}";

    /// <summary>The type a member is written in: this one, or the one it is taken from.</summary>
    private string TypeWriting(ObjectType owner, Func<ObjectType, bool> writes)
    {
        var at = _objectDefs.GetValueOrDefault(owner.Name, owner);
        while (!writes(at) && at.EmbeddedTypeName is { } inner && _objectDefs.TryGetValue(inner, out var embedded)) at = embedded;
        return at.Name;
    }

    /// <summary>The methods a cast of <paramref name="member"/> on a value of this type may reach.</summary>
    private List<string> MethodsBehind(CufetType? type, string member)
    {
        if (type is InterfaceType { Name: var wanted })
            return [.. _objectDefs.Values
                .Where(of => of.ConformedInterfaces.Contains(wanted) && FindMethodInOtOrPromoted(of, member) is not null)
                .SelectMany(of => MethodsBehind(of, member))];
        return MemberOwnerType(type) is ObjectType owner
            ? [MethodKey(TypeWriting(owner, of => of.Methods.Any(method => method.MethodName == member)), member)] : [];
    }

    private ChangeFacts? Changing =>
        _changingKey is { } key ? (_changeFacts.TryGetValue(key, out var facts) ? facts : _changeFacts[key] = new()) : null;

    /// <summary>A write into <paramref name="target"/>, inside the method being checked.</summary>
    private void NoteWriteInMethod(IExpression target)
    {
        if (Changing is { } facts && AccessRoot(target) is VariableReference { Name: "one" }) facts.Writes = true;
    }

    /// <summary>A method or a getter run on something, inside the method being checked. What a getter gives
    /// back is no part of the object it is read from.</summary>
    private void NoteRunInMethod(IExpression on, List<string> behind)
    {
        if (Changing is { } facts && AccessRoot(on) is VariableReference { Name: "one" } && !ReadsThroughGetter(on))
            facts.Runs.UnionWith(behind);
    }

    /// <summary>A method cast: what it runs on, and, when that is frozen, the cast to judge at the end.</summary>
    private void NoteMethodCast(IExpression? receiver, IExpression function, string? filled, int line, int column)
    {
        string? member = function switch { PossessiveAccess pa => pa.Member, VariableReference vr => vr.Name, _ => null };
        if (member == null || receiver == null) return;
        var on = InferType(receiver);
        var behind = MethodsBehind(on, filled ?? member);
        NoteRunInMethod(receiver, behind);
        if (on is InterfaceType || MemberOwnerType(on) is ObjectType) _castOn[receiver] = (member, behind, false);
        if (MemberOwnerType(on) is ObjectType && FrozenReceiver(receiver, member) is { } frozen)
            _castsOnFrozen.Add(frozen with { Behind = behind, Line = line, Column = column });
    }

    /// <summary>A getter read: it runs on the object it is read from, and may change it as a method may.</summary>
    /// <remarks>
    /// Found 2026-12-31: nothing asked what a getter changes. `Get grown as number:` with `Insert 7 into
    /// one's log.` in it changed a permanent object for real, and in a task the change was lost.
    /// </remarks>
    private void NoteGetterRead(IExpression on, ObjectType owner, string getter, int line, int column)
    {
        List<string> behind = [GetterKey(TypeWriting(owner, of => of.Getters.Any(g => g.GetterName == getter)), getter)];
        NoteRunInMethod(on, behind);
        _castOn[on] = (getter, behind, true);
        if (FrozenReceiver(on, getter, reads: true) is { } frozen)
            _castsOnFrozen.Add(frozen with { Behind = behind, Line = line, Column = column });
        NoteShared(on, owner, behind, ReceiverDepthIndex, behind, line, column, $"'{getter}'", "what it is read from", $"read '{getter}' inside a task");
    }

    /// <summary>The methods a body that has been checked casts on this name's value, or on part of it.</summary>
    private List<MethodCast> MethodsCastOn(IReadOnlyList<IStatement> body, string name) =>
        [.. TaskCaptures.CastOn(body, name, _castOn.ContainsKey)
            .Select(cast => new MethodCast(_castOn[cast.On].Method, _castOn[cast.On].Behind, _castOn[cast.On].Reads, cast.Line, cast.Column))];

    /// <summary>What to say when a method that changes `one` is cast on <paramref name="receiver"/>; null when it is not frozen.</summary>
    /// <remarks>The same two cases RefuseWriteIntoPermanent refuses a write into.</remarks>
    private ChangingCast? FrozenReceiver(IExpression receiver, string member, bool reads = false)
    {
        string copy = reads ? "Read it from a copy" : "Cast it on a copy";
        for (var expr = receiver; expr != null; )
        {
            if (expr is PossessiveAccess { Target: var holder, Member: var field }
                && InferType(holder) is ObjectType ot && IsPermanentInOtOrPromoted(ot, field))
                return new ChangingCast([], member,
                    $"'{field}' is permanent, and '{member}'",
                    $"It is set when the {ot.Name} is made, and what it holds never changes after",
                    reads ? $"read '{member}' from '{field}'" : $"cast '{member}' on '{field}'",
                    $"{copy}: 'Define mine as {(holder is VariableReference h ? h.Name : "it")}'s {field}.' gives one you can change.",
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
            return new ChangingCast([], member,
                $"'{root.Name}' is permanent, and '{member}'",
                $"It was fixed on line {info.EstablishingLine}, and what it holds can't change either",
                reads ? $"read '{member}' from '{root.Name}'" : $"cast '{member}' on '{root.Name}'",
                $"{copy}: 'Define mine as {root.Name}.' gives one you can change. If it needs to change itself, define it without 'permanently'.",
                0, 0);
        return null;
    }

    /// <summary>Whether a method writes into `one`: one whose body was never checked here counts as changing it.</summary>
    private bool WritesIntoOne(string method) => _likelyChanging.Contains(method) || !_changeFacts.ContainsKey(method);

    /// <summary>Whether a method may change `one`, or what it holds, by any way: known once it is settled what
    /// every function does with what it is given.</summary>
    private bool MayChangeOne(string method) => WritesIntoOne(method) || ChangesWhatItRunsOn(method, surely: false);

    /// <summary>Whether a cast changes `one` for certain: whichever of the methods it may reach is run.</summary>
    private bool SurelyChangesOne(List<string> behind) =>
        behind.All(method => _surelyChanging.Contains(method) || ChangesWhatItRunsOn(method, surely: true));

    /// <summary>Every body has been checked, so which methods write into `one` is known.</summary>
    private void SettleChanges()
    {
        if (_castOn.Count == 0) return;
        _surelyChanging = Settle(unknownChanges: false);
        _likelyChanging = Settle(unknownChanges: true);
    }

    /// <summary>Once every body is checked: refuses the first cast on something frozen of a method that changes `one`.</summary>
    /// <remarks>
    /// The first by its line, whatever order the bodies were checked in; on one line, the first noted.
    /// The refusal says the method CHANGES it when a body that was read does; one that reaches a function
    /// or a method with no body to read MAY change it, and the words do not claim more.
    /// </remarks>
    private void RefuseCastsThatChangeFrozen()
    {
        if (_castsOnFrozen.Count == 0) return;
        SettleChanges();
        var first = _castsOnFrozen.Where(cast => cast.Behind.Any(MayChangeOne))
            .OrderBy(cast => cast.Line).FirstOrDefault();
        if (first != null)
            throw TypeError(first.Message + (SurelyChangesOne(first.Behind) ? " changes it" : " may change it"),
                            first.Context, first.Line, first.Column, first.Attempt, first.Fix);
    }

    /// <summary>The same for a task: refuses the first cast in one of a method that changes what it is cast
    /// on, when that was made outside the task and something outside would look for the change.</summary>
    private void RefuseMethodsCastInTasks()
    {
        foreach (var (task, name, cast) in _castsInTasks.OrderBy(noted => noted.Cast.Line))
        {
            // One that changes only what `one` holds is judged with what is shared (RefuseSharedChangesInTasks).
            if (!cast.Behind.Any(WritesIntoOne)) continue;
            bool surely = SurelyChangesOne(cast.Behind);
            if (TaskCaptures.WriteIsObservable(_wholeProgram, task.Body, name))
                throw TypeError(
                    $"this task {(surely ? "changes" : "may change")} '{name}', which was made outside the task",
                    $"'{cast.Method}' {(surely ? "changes" : "may change")} what it is {(cast.Reads ? "read from" : "cast on")}, and a task gets its own copy of whatever it uses "
                  + "from outside, so the change would be made to the copy, and nothing outside would see it",
                    cast.Line, cast.Column,
                    $"{(cast.Reads ? "read" : "cast")} '{cast.Method}' inside a task",
                    SendItBack);
            // Nothing outside looks: the compiler says that the change is lost.
            if (surely && !task.Changes.Contains(name)) task.Changes = [.. task.Changes, name];
        }
    }

    /// <summary>The methods that write into `one`, or run one that does on it or on something that starts at it.</summary>
    private HashSet<string> Settle(bool unknownChanges)
    {
        var changes = new HashSet<string>(StringComparer.Ordinal);
        for (bool grew = true; grew; )
        {
            grew = false;
            foreach (var (key, facts) in _changeFacts)
                if (!changes.Contains(key)
                    && (facts.Writes || facts.Runs.Any(run => changes.Contains(run) || (unknownChanges && !_changeFacts.ContainsKey(run)))))
                    grew = changes.Add(key) | grew;
        }
        return changes;
    }
}
