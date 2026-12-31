using Cufet.Lexer;
namespace Cufet.Interpreter;

/// <summary>A change made in a task to something from outside it, through another name for it.</summary>
/// <remarks>
/// ★ A task has its own copy of what it uses from outside, and one that changes it by its name is
/// refused (TypeChecker.Rabbit). Found 2026-12-31: a series and a map are SHARED by every name they are
/// given, so `Define mine as scores.` or a loop over rows in the task, and `Define mine as scores.` or a
/// function's parameter around it, changed the copy too, and nobody was told.
///
/// ★ Asked of what the region rules know already: which container each name may be, and what it may
/// reach (`own` and `floor` in TypeChecker.Stores, kept by binding over the whole program). Here only
/// WHICH names those lead to matters, and not how deep they lie.
///
/// A function handed one is followed: it is refused when it may change it, or what it holds, and not
/// when it only reads. So is a method, a getter, a setter and an operator. One with no body to read may
/// change whatever it is given. ⚠ Unlike a captured name handed over as itself, which counts as changed
/// whatever the function does with it: that rule is older, and `For each row in grid, state cast
/// add-up on (row).` in a task was accepted, and right.
/// </remarks>
public sealed partial class TypeChecker
{
    /// <summary>A task whose body is being checked, or was. A name made before it has a number up to `From`,
    /// and nothing in it can lead to one made after it.</summary>
    private sealed record OpenTask(IReadOnlyList<IStatement> Body, int From);

    /// <summary>Something a body does that changes, or may change, what another name may share.</summary>
    /// <param name="Own">The container itself; <paramref name="Floor"/>, and whatever it holds.</param>
    /// <param name="Through">The name it is reached through, and its key; null for what a call hands back.</param>
    /// <param name="Callee">What it is handed to, as `Position`: a function's stores, or the keys of a getter, a setter or an operator.</param>
    /// <param name="Behind">What is cast on it where it stands, in a container: `(item 1 of snacks)'s bite`.</param>
    private sealed record SharedChange(
        DepthTerm Own, DepthTerm Floor, string? Through, string? Key,
        object? Callee, int Position, List<string>? Behind,
        OpenTask? Task, int Line, int Column, string Does, string Attempt);

    private readonly List<OpenTask> _openTasks = [];
    private readonly List<SharedChange> _sharedChanges = [];
    /// <summary>What each parameter's key, and `one`'s, is given to: the body, and which it is there.</summary>
    private readonly Dictionary<string, (object Body, int Position)> _givenKeys = new(StringComparer.Ordinal);
    /// <summary>The keys of names that are copied when they move, so that nothing shares what they hold.</summary>
    private readonly HashSet<string> _frozenKeys = new(StringComparer.Ordinal);

    private static bool HeldByValue(CufetType? type) =>
        type is ObjectType or RecordType or InterfaceType or VoidableType { Inner: ObjectType or RecordType or InterfaceType };

    /// <summary>Where the container that a change to this lands in may be, or null when that is a copy the
    /// name itself holds: an object's or a record's own field.</summary>
    private DepthTerm? ChangedPlace(IExpression target)
    {
        var at = target;
        var type = InferType(at);
        while (HeldByValue(type))
        {
            if (!IsAccess(at)) return null;
            at = Accessed(at);
            type = InferType(at);
        }
        return OwnTerm(at, type);
    }

    private static IExpression Accessed(IExpression access) => access switch
    {
        SeriesAccess item       => item.Target,
        MapLookup lookup        => lookup.Map,
        PossessiveAccess field  => field.Target,
        RecordNamedAccess named => named.Record,
        _                       => access,
    };

    /// <summary>What a statement writes into, or null.</summary>
    private static IExpression? WrittenInto(IStatement statement) => statement switch
    {
        SeriesInsertStatement s      => s.Series,
        SeriesRemoveAtStatement s    => s.Series,
        SeriesRemoveValueStatement s => s.Series,
        SeriesSetStatement s         => s.Series,
        MatrixSetStatement s         => s.Matrix,
        RecordNamedSetStatement s    => s.Record,
        PossessiveSetStatement s     => s.Target,
        MapSetStatement s            => s.Map,
        _                            => null,
    };

    /// <summary>A write that has been checked.</summary>
    private void NoteSharedWrite(IStatement statement, IExpression target, int line, int column)
    {
        string? member = statement switch
        {
            PossessiveSetStatement s  => s.Member,
            RecordNamedSetStatement s => s.FieldName,
            _                         => null,
        };
        // A setter may change what the object holds, and not only the object.
        if (member != null && InferType(target) is ObjectType owner && FindSetterInOtOrPromoted(owner, member) != null)
            NoteShared(target, owner, new List<string> { SetterKey(TypeWriting(owner, of => of.Setters.Any(s => s.SetterName == member)), member) },
                       ReceiverDepthIndex, null, line, column, $"'{member}' may change the object it is set on", $"set '{member}' inside a task");
        if (ChangedPlace(target) is not { } place) return;
        string? name = RootName(target);
        NoteSharedChange(place, place, target, null, 0, null, line, column, "",
                         name is null ? "change it inside a task" : $"change '{name}' inside a task");
    }

    private void NoteSharedChange(DepthTerm own, DepthTerm floor, IExpression reached, object? callee, int position,
                                  List<string>? behind, int line, int column, string does, string attempt)
    {
        string? name = RootName(reached);
        _sharedChanges.Add(new SharedChange(own, floor, name, name is null ? null : DepthKey(name), callee, position, behind,
                                            _openTasks.LastOrDefault(), line, column, does, attempt));
    }

    /// <summary>Something handed to a function, or what a method, a getter or a setter runs on.</summary>
    private void NoteShared(IExpression given, CufetType? type, object callee, int position, List<string>? behind,
                            int line, int column, string does, string attempt)
    {
        if (type is not ChannelType && LeadsToContainer(type))
            NoteSharedChange(OwnTerm(given, type), FloorTerm(given, type), given, callee, position, null, line, column, does, attempt);
        // An object in a series or a map is changed where it stands there, whatever it holds itself.
        if (behind != null && HeldByValue(type) && ChangedPlace(given) is { } place)
            NoteSharedChange(place, place, given, null, 0, behind, line, column, does, attempt);
    }

    private void NoteSharedCall(StoreSummary callee, IReadOnlyList<IExpression> args, IReadOnlyList<CufetType?> types,
                                IExpression? receiver, IExpression function, int line, int column)
    {
        string? called = function switch
        {
            VariableReference named => named.Name,
            PossessiveAccess method => method.Member,
            _                       => null,
        };
        string shown = called is null ? "this function" : $"'{called}'";
        for (int i = 0; i < args.Count; i++)
            NoteShared(args[i], types[i], callee, i, null, line, column, $"{shown} may change what it is given",
                       RootName(args[i]) is { } name ? $"hand '{name}' to {shown} inside a task" : $"cast {shown} inside a task");
        if (receiver != null)
            NoteShared(receiver, InferType(receiver), callee, ReceiverDepthIndex,
                       _castOn.TryGetValue(receiver, out var on) ? on.Behind : null, line, column,
                       $"{shown} may change what it is cast on", $"cast {shown} inside a task");
    }

    /// <summary>What an operator of the program's own is known by.</summary>
    private static string OperatorKey(string left, TokenType op, string right) => $"{left} {FormatOp(op)} {right}";

    private void NoteSharedOperands(BinaryExpression said, CufetType left, CufetType right, string leftName, string rightName)
    {
        string key = OperatorKey(leftName, said.Op, rightName);
        foreach (var (operand, type, position) in new[] { (said.Left, left, 0), (said.Right, right, 1) })
            NoteShared(operand, type, new List<string> { key }, position, null, said.Line, said.Column,
                       $"'{key}' may change what it is given", $"use '{key}' inside a task");
    }

    /// <summary>Which of the names a body was given it may change: the container itself, or what it holds.</summary>
    [Flags]
    private enum Changed { None = 0, Itself = 1, Within = 2 }

    /// <summary>What each body may change of what it is given, once settled. Kept past the store rule: a
    /// getter read from something permanent is judged by it too.</summary>
    private readonly Dictionary<(object Body, int Position), Changed> _changesGiven = new();
    /// <summary>Each method's stores by its key, `owner's name`.</summary>
    private readonly Dictionary<string, StoreSummary> _methodStores = new(StringComparer.Ordinal);

    /// <summary>Whether a method or a getter may change what the object it runs on holds.</summary>
    private bool ChangesWhatItRunsOn(string key) =>
        _changesGiven.GetValueOrDefault(((object?)_methodStores.GetValueOrDefault(key) ?? key, ReceiverDepthIndex)) != Changed.None;

    /// <summary>Where each name's container may be, one step on: what a bound says it may share.</summary>
    private readonly Dictionary<string, HashSet<string>> _leadsTo = new(StringComparer.Ordinal);

    /// <summary>Every key a term leads to, each step's together: the nearest first.</summary>
    private IEnumerable<List<string>> Steps(DepthTerm term)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var step = term.Keys;
        while (true)
        {
            var here = step.Where(key => !_frozenKeys.Contains(BaseKey(key)) && seen.Add(key)).ToList();
            if (here.Count == 0) yield break;
            yield return here;
            step = here.SelectMany(key => _leadsTo.TryGetValue(key, out var to) ? to : []).ToList();
        }
    }

    private Changed ChangedAt(object callee, int position)
    {
        IEnumerable<object> bodies = callee is StoreSummary stores ? StoresBehind(stores) : (List<string>)callee;
        var all = Changed.None;
        foreach (var body in bodies)
            all |= body is StoreSummary { Known: false } ? Changed.Itself | Changed.Within : _changesGiven.GetValueOrDefault((body, position));
        return all;
    }

    /// <summary>Where a change lands, once what it is handed to is known; null for no change.</summary>
    private DepthTerm? PlaceOf(SharedChange change)
    {
        if (change.Behind != null) return change.Behind.Any(MayChangeWhatItRunsOn) ? change.Own : null;
        if (change.Callee == null) return change.Own;
        var how = ChangedAt(change.Callee, change.Position);
        return how.HasFlag(Changed.Within) ? change.Floor : how.HasFlag(Changed.Itself) ? change.Own : null;
    }

    /// <summary>Once every store has been judged: which of what it is given each body may change, to a fixed
    /// point. Asked for only by a task, by something permanent, and by a function that captured something.</summary>
    private void SettleSharedChanges()
    {
        if (_castsOnFrozen.Count == 0 && _changedByMethod.Count == 0 && _sharedChanges.All(change => change.Task == null)) return;

        foreach (var (bounded, term, shares) in _depthBounds)
            if (shares)
                foreach (var key in term.Keys)
                {
                    if (!_leadsTo.TryGetValue(bounded, out var to)) _leadsTo[bounded] = to = new HashSet<string>(StringComparer.Ordinal);
                    to.Add(key);
                }

        var givens = new Dictionary<DepthTerm, List<((object, int) Given, Changed How)>>(ReferenceEqualityComparer.Instance);
        List<((object, int) Given, Changed How)> GivensOf(DepthTerm term) =>
            givens.TryGetValue(term, out var known) ? known : givens[term] =
                [.. Steps(term).SelectMany(step => step).Where(key => _givenKeys.ContainsKey(BaseKey(key)))
                    .Select(key => (_givenKeys[BaseKey(key)], key.StartsWith("own ", StringComparison.Ordinal) ? Changed.Itself : Changed.Within)).Distinct()];
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (var change in _sharedChanges)
                if (PlaceOf(change) is { } place)
                    foreach (var (given, how) in GivensOf(place))
                        if (!_changesGiven.GetValueOrDefault(given).HasFlag(how))
                        {
                            _changesGiven[given] = _changesGiven.GetValueOrDefault(given) | how;
                            grew = true;
                        }
        }
    }

    /// <summary>Refuses the first change in a task, by its line, to something that another name outside the task
    /// may share, or that whoever called this function may.</summary>
    private void RefuseSharedChangesInTasks()
    {
        foreach (var change in _sharedChanges.Where(change => change.Task != null).OrderBy(change => change.Line))
        {
            // What a permanent name holds is copied as it moves, in a task and out of one.
            if (PlaceOf(change) is not { } place || change.Key != null && _frozenKeys.Contains(change.Key)) continue;
            bool Outside(string key) => SerialOf(key) is var number && number > 0 && number <= change.Task!.From;
            bool itself = change.Key != null && Outside(change.Key);
            string? other = Steps(place)
                .Select(step => step.Where(key => Outside(key) && !(itself && BaseKey(key) == change.Key)).MinBy(SerialOf))
                .FirstOrDefault(key => key != null);
            other = other is null ? null : BaseKey(other)[..BaseKey(other).LastIndexOf('@')];
            string named, why = "";
            if (!itself)
            {
                if (other == null) continue;
                named = other;
                if (change.Through != null) why = $"'{change.Through}' is another name for it, or for something in it";
            }
            else
            {
                named = change.Through!;
                if (other != null) why = $"'{named}' is another name for '{other}', or for something in it";
                else if (_givenKeys.ContainsKey(change.Key!))
                    why = named == "one" ? "'one' is the object this was cast on" : $"'{named}' was handed to this function from outside it";
                else if (!TaskCaptures.WriteIsObservable(_wholeProgram, change.Task!.Body, named)) continue;
            }
            string because = string.Join(", and ", new[] { change.Does, why }.Where(part => part != ""));
            throw TypeError(
                $"this task {(change.Does == "" ? "changes" : "may change")} '{named}', which was made outside the task",
                (because == "" ? "" : because + ". ") + OwnCopyInATask,
                change.Line, change.Column,
                change.Attempt,
                SendItBack);
        }
    }

    /// <summary>`mine@12.log` is a field of `mine@12` written out in its `Define`: the name's own key.</summary>
    private static string BaseKey(string key)
    {
        string name = key[(key.IndexOf(' ') + 1)..];
        int at = name.LastIndexOf('@');
        int field = at < 0 ? -1 : name.IndexOf('.', at);
        return field < 0 ? name : name[..field];
    }

    /// <summary>A name's own number, or 0 for what is no name: what a call hands back, a getter's.</summary>
    private static int SerialOf(string key)
    {
        string name = BaseKey(key);
        int at = name.LastIndexOf('@');
        return at < 0 ? 0 : int.Parse(name[(at + 1)..], System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A function's stores, or each conforming object's own when it is an interface's.</summary>
    private IEnumerable<StoreSummary> StoresBehind(StoreSummary stores) =>
        stores.Interface is not { } wanted ? [stores]
        : _objectDefs.Values.Where(of => of.ConformedInterfaces.Contains(wanted))
            .Select(of => FindMethodInOtOrPromoted(of, stores.Method!)?.Stores).OfType<StoreSummary>();
}
