using Cufet.Lexer;
namespace Cufet.Interpreter;

/// <summary>What a body does with what another name may share, by whatever name and through whatever function.</summary>
/// <remarks>
/// ★ A task has its own copy of what it uses from outside, so what it does to it is lost. By its own hand
/// and the variable's own name that is refused as it is met (TypeChecker.Rabbit). Found 2026-12-31: a series
/// and a map are SHARED by every name they are given to, so `Define mine as scores.` or a loop over rows in
/// the task, and a second name or a function's parameter around it, changed the copy too, and nobody was told.
///
/// ★ Asked of what the region rules know already: which container each name may be, and what it may
/// reach (`own` and `floor` in TypeChecker.Stores, kept by binding over the whole program). Here only
/// WHICH names those lead to matters, and not how deep they lie. What a function hands back of what it
/// captured is followed as well, since `Define giver as a function: Return scores. Done.` shares it too.
///
/// ★ Every function is followed: a method, a getter, a setter and an operator too. It is held to what it
/// does, so `cast add-up on (scores)` in a task is accepted when `add-up` only reads (until 2026-12-31
/// handing something over counted as changing it). One with no body to read may change whatever it is given.
///
/// The same answers say which methods change what `one` holds (TypeChecker.ChangesOne), and which functions
/// change what they captured, so that none of those is used where the change would be lost.
/// </remarks>
public sealed partial class TypeChecker
{
    /// <summary>A task whose body is being checked, or was. A name made before it has a number below `From`,
    /// and nothing in it can lead to one made after it.</summary>
    private sealed record OpenTask(LaunchTaskStatement Task, int From);

    /// <summary>Something a body does that changes, or may change, what another name may share.</summary>
    /// <param name="Own">The keys that say where the container itself may be; <paramref name="Floor"/>, whatever it holds.</param>
    /// <param name="Through">The name it is reached through, and its key; null for what a call hands back.</param>
    /// <param name="Callee">What it is handed to, as `Position`: a function's stores, or the keys of a getter, a setter or an operator.</param>
    /// <param name="Behind">What is cast on it where it stands, in a container: `(item 1 of snacks)'s bite`.</param>
    /// <param name="Handed">It is a function that is handed over, and what that one hands back is what may be changed.</param>
    /// <param name="Doer">Who does it, in quotes, and <paramref name="To"/> what it does it to; "" for one done by hand.</param>
    private sealed record SharedChange(
        List<string> Own, List<string> Floor, string? Through, string? Key,
        object? Callee, int Position, List<string>? Behind, StoreSummary? Handed,
        OpenTask? Task, StoreFrame? Frame, int Line, int Column, string Doer, string To, string Attempt);

    private readonly List<OpenTask> _openTasks = [];
    private readonly List<SharedChange> _sharedChanges = [];
    /// <summary>What each parameter's key, and `one`'s, is given to: the body, and which it is there.</summary>
    private readonly Dictionary<string, (object Body, int Position)> _givenKeys = new(StringComparer.Ordinal);
    /// <summary>The keys of names that are copied when they move, so that nothing shares what they hold.</summary>
    private readonly HashSet<string> _frozenKeys = new(StringComparer.Ordinal);
    /// <summary>The keys of parameters that hold a function: what one of those hands back may be new.</summary>
    private readonly HashSet<string> _functionKeys = new(StringComparer.Ordinal);
    /// <summary>What each function that captured something hands back: the container itself, and what it holds.</summary>
    private readonly Dictionary<StoreSummary, (List<string> Own, List<string> Floor)> _returnKeys = [];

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
                       ReceiverDepthIndex, null, line, column, $"'{member}'", "the object it is set on", $"set '{member}' inside a task");
        if (ChangedPlace(target) is not { } place) return;
        string? name = RootName(target);
        NoteSharedChange(place.Keys, place.Keys, target, null, 0, null, null, line, column, "", "",
                         name is null ? "change it inside a task" : $"change '{name}' inside a task");
    }

    private void NoteSharedChange(List<string> own, List<string> floor, IExpression? reached, object? callee, int position,
                                  List<string>? behind, StoreSummary? handed, int line, int column, string doer, string to, string attempt)
    {
        string? name = reached is null ? null : RootName(reached);
        _sharedChanges.Add(new SharedChange(own, floor, name, name is null ? null : DepthKey(name), callee, position, behind, handed,
                                            _openTasks.LastOrDefault(), _storeFrame, line, column, doer, to, attempt));
    }

    /// <summary>Something handed to a function, or what a method, a getter or a setter runs on.</summary>
    private void NoteShared(IExpression given, CufetType? type, object callee, int position, List<string>? behind,
                            int line, int column, string doer, string to, string attempt)
    {
        if (type is not (ChannelType or FunctionType) && LeadsToContainer(type))
            NoteSharedChange(OwnTerm(given, type).Keys, FloorTerm(given, type).Keys, given, callee, position, null, null, line, column, doer, to, attempt);
        // An object in a series or a map is changed where it stands there, whatever it holds itself.
        if (behind != null && HeldByValue(type) && ChangedPlace(given) is { } place)
            NoteSharedChange(place.Keys, place.Keys, given, null, 0, behind, null, line, column, doer, to, attempt);
    }

    private static string? CalledBy(IExpression function) => function switch
    {
        VariableReference named => named.Name,
        PossessiveAccess method => method.Member,
        _                       => null,
    };

    private void NoteSharedCall(StoreSummary callee, IReadOnlyList<IExpression> args, IReadOnlyList<CufetType?> types,
                                IExpression? receiver, IExpression function, int line, int column)
    {
        string shown = CalledBy(function) is { } called ? $"'{called}'" : "this function";
        for (int i = 0; i < args.Count; i++)
            if (args[i] is VariableReference relayed && FunctionParameter(relayed.Name) != null && DepthKey(relayed.Name) is { } key)
                // A function parameter handed on: whoever gives it one is asked what that hands back.
                NoteSharedChange([$"floor {key}"], [$"floor {key}"], null, callee, i, null, null, line, column, shown, GivenBack, "");
            else
                NoteShared(args[i], types[i], callee, i, null, line, column, shown, "what it is given",
                           RootName(args[i]) is { } name ? $"hand '{name}' to {shown} inside a task" : $"cast {shown} inside a task");
        if (receiver != null)
            NoteShared(receiver, InferType(receiver), callee, ReceiverDepthIndex,
                       _castOn.TryGetValue(receiver, out var on) ? on.Behind : null, line, column,
                       shown, "what it is cast on", $"cast {shown} inside a task");
    }

    private const string GivenBack = "what the function it is given hands back";

    /// <summary>A function handed over in a cast: what it hands back of what it captured may be changed there.</summary>
    private void NoteSharedPass(StoreSummary callee, int position, StoreSummary handed, IExpression function, int line, int column)
    {
        string shown = CalledBy(function) is { } called ? $"'{called}'" : "this function";
        NoteSharedChange([], [], null, callee, position, null, handed, line, column, shown, GivenBack, $"hand a function to {shown} inside a task");
    }

    /// <summary>What a function that captured something hands back.</summary>
    private void NoteSharedReturn(StoreSummary function, IExpression value, CufetType? type)
    {
        if (!_returnKeys.TryGetValue(function, out var keys)) _returnKeys[function] = keys = ([], []);
        keys.Own.AddRange(OwnTerm(value, type).Keys);
        keys.Floor.AddRange(FloorTerm(value, type).Keys);
    }

    /// <summary>What an operator of the program's own is known by.</summary>
    private static string OperatorKey(string left, TokenType op, string right) => $"{left} {FormatOp(op)} {right}";

    private void NoteSharedOperands(BinaryExpression said, CufetType left, CufetType right, string leftName, string rightName)
    {
        string key = OperatorKey(leftName, said.Op, rightName);
        foreach (var (operand, type, position) in new[] { (said.Left, left, 0), (said.Right, right, 1) })
            NoteShared(operand, type, new List<string> { key }, position, null, said.Line, said.Column,
                       $"'{key}'", "what it is given", $"use '{key}' inside a task");
    }

    /// <summary>Which of the names a body was given it may change: the container itself, or what it holds.</summary>
    [Flags]
    private enum Changed { None = 0, Itself = 1, Within = 2 }

    /// <summary>What each body may change of what it is given, and, `Surely`, what a body that was read does
    /// change. Kept past the store rule: something permanent is judged by it too.</summary>
    private readonly Dictionary<(object Body, int Position, bool Surely), Changed> _changesGiven = new();
    /// <summary>Each method's stores by its key, `owner's name`.</summary>
    private readonly Dictionary<string, StoreSummary> _methodStores = new(StringComparer.Ordinal);

    /// <summary>Whether a method or a getter changes what the object it runs on holds.</summary>
    private bool ChangesWhatItRunsOn(string key, bool surely) =>
        _changesGiven.GetValueOrDefault(((object?)_methodStores.GetValueOrDefault(key) ?? key, ReceiverDepthIndex, surely)) != Changed.None;

    /// <summary>Where each name's container may be, one step on: what a bound says it may share.</summary>
    private readonly Dictionary<string, HashSet<string>> _leadsTo = new(StringComparer.Ordinal);

    private bool Lead(string from, string to)
    {
        if (!_leadsTo.TryGetValue(from, out var keys)) _leadsTo[from] = keys = new HashSet<string>(StringComparer.Ordinal);
        return keys.Add(to);
    }

    /// <summary>Every key these lead to, each step's together: the nearest first.</summary>
    private IEnumerable<List<string>> Steps(IEnumerable<string> keys)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (true)
        {
            var here = keys.Where(key => !_frozenKeys.Contains(BaseKey(key)) && seen.Add(key)).ToList();
            if (here.Count == 0) yield break;
            yield return here;
            keys = here.SelectMany(key => _leadsTo.TryGetValue(key, out var to) ? to : []);
        }
    }

    private Changed ChangedAt(object callee, int position, bool surely)
    {
        IEnumerable<object> bodies = callee is StoreSummary stores ? StoresBehind(stores) : (List<string>)callee;
        var each = bodies.Select(body => body is StoreSummary { Known: false }
            ? surely ? Changed.None : Changed.Itself | Changed.Within
            : _changesGiven.GetValueOrDefault((body, position, surely))).ToList();
        // Through an interface it is certain only when every method behind it does.
        return surely && each.Contains(Changed.None) ? Changed.None : each.Aggregate(Changed.None, (all, one) => all | one);
    }

    /// <summary>The keys that say where a change lands, once what it is handed to is known; null for no change.</summary>
    private List<string>? Landing(SharedChange change, bool surely = false)
    {
        if (change.Behind != null)
            return (surely ? SurelyChangesOne(change.Behind) : change.Behind.Any(MayChangeOne)) ? change.Own : null;
        if (change.Callee == null) return change.Own;
        var how = ChangedAt(change.Callee, change.Position, surely);
        var (own, floor) = change.Handed is not { } handed ? (change.Own, change.Floor)
                         : _returnKeys.TryGetValue(handed, out var back) ? back : ([], []);
        return how.HasFlag(Changed.Within) ? floor : how.HasFlag(Changed.Itself) ? own : null;
    }

    /// <summary>The names a function captured, by their keys.</summary>
    private static Dictionary<string, string> CapturedKeys(StoreSummary function)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var at in function.CapturedAs.Values)
            foreach (var (name, key) in at) names[key] = name;
        return names;
    }

    /// <summary>Once every store has been judged: which of what it is given each body may change, to a fixed
    /// point. Asked for only by a task, by something permanent, and by a function that captured something.</summary>
    private void SettleSharedChanges()
    {
        if (_castsOnFrozen.Count == 0 && _returnKeys.Count == 0 && _sharedChanges.All(change => change.Task == null)
            && !_storeFrames.Any(frame => frame.Summary is { CapturedAs.Count: > 0 })) return;

        foreach (var (bounded, term, shares) in _depthBounds)
            if (shares)
                foreach (var key in term.Keys) Lead(bounded, key);

        // What a function that captured something hands back, as far as the names it captured, and so what
        // each cast of it does. One may cast another, so to a fixed point.
        // ⚠ Not in a task, of a function made outside it: the task has its own copy of that and of what it
        // captured, and may change what it hands back (ruled 2026-12-17; fixture `task-changes-what-a-
        // captured-function-gives-back-legal`).
        var written = new Dictionary<StoreSummary, (List<string> Own, List<string> Floor)>(_returnKeys);
        foreach (var function in _returnKeys.Keys.ToList()) _returnKeys[function] = ([], []);
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (var (function, (own, floor)) in _returnKeys)
            {
                var captured = CapturedKeys(function);
                var from = written[function];
                foreach (var (keys, back) in new[] { (from.Own, own), (from.Floor, floor) })
                    foreach (var key in Steps(keys).SelectMany(step => step).Where(key => captured.ContainsKey(BaseKey(key))).ToList())
                        if (!back.Contains(key)) { back.Add(key); grew = true; }
            }
            foreach (var note in _castFloorNotes)
                if (_returnKeys.TryGetValue(note.Callee, out var back) && (note.InTask is not { } within || note.Callee.MadeAt >= within.From))
                {
                    foreach (var key in back.Own) grew |= Lead("own " + note.Result, key);
                    foreach (var key in back.Floor) grew |= Lead("floor " + note.Result, key);
                }
        }

        foreach (bool surely in new[] { true, false })
            for (bool grew = true; grew;)
            {
                grew = false;
                foreach (var change in _sharedChanges)
                    if (Landing(change, surely) is { } place)
                        foreach (var key in Steps(place).SelectMany(step => step))
                            if (_givenKeys.TryGetValue(BaseKey(key), out var given))
                            {
                                var at = (given.Body, given.Position, surely);
                                var how = key.StartsWith("own ", StringComparison.Ordinal) ? Changed.Itself : Changed.Within;
                                if (_changesGiven.GetValueOrDefault(at).HasFlag(how)) continue;
                                _changesGiven[at] = _changesGiven.GetValueOrDefault(at) | how;
                                grew = true;
                            }
            }

        // What a function changes of what it captured, through another name or a function it casts.
        foreach (var change in _sharedChanges)
            if (change.Frame?.Summary is { CapturedAs.Count: > 0 } function && Landing(change) is { } place)
            {
                var captured = CapturedKeys(function);
                var names = Steps(place).Select(step => step.Where(key => captured.ContainsKey(BaseKey(key))).Select(key => captured[BaseKey(key)]).ToList())
                    .FirstOrDefault(names => names.Count > 0);
                if (names != null) function.Changed.UnionWith(names);
            }
    }

    /// <summary>Refuses the first change in a task, by its line, to something that another name outside the task
    /// may share, or that whoever called this function may.</summary>
    private void RefuseSharedChangesInTasks()
    {
        foreach (var change in _sharedChanges.Where(change => change.Task != null).OrderBy(change => change.Line))
        {
            // What a permanent name holds is copied as it moves, in a task and out of one.
            if (Landing(change) is not { } place || change.Key != null && _frozenKeys.Contains(change.Key)) continue;
            bool Outside(string key) => SerialOf(key) is var number && number > 0 && number < change.Task!.From
                                     && !_functionKeys.Contains(BaseKey(key));
            bool itself = change.Key != null && Outside(change.Key);
            string? otherKey = Steps(place)
                .Select(step => step.Select(BaseKey).Where(key => Outside(key) && !(itself && key == change.Key)).MinBy(SerialOf))
                .FirstOrDefault(key => key != null);
            string? other = otherKey?[..otherKey.LastIndexOf('@')];
            string? blamed = itself ? change.Key : otherKey;
            bool surely = Landing(change, surely: true) is { } certain && Steps(certain).Any(step => step.Any(key => BaseKey(key) == blamed));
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
                if (TaskCaptures.WriteIsObservable(_wholeProgram, change.Task!.Task.Body, named)) { }
                else if (other != null) why = $"'{named}' is another name for '{other}', or for something in it";
                else if (_givenKeys.ContainsKey(change.Key!))
                    why = named == "one" ? "'one' is the object this was cast on" : $"'{named}' was handed to this function from outside it";
                else
                {
                    // Nothing outside looks: the compiler says that the change is lost.
                    if (surely && !change.Task.Task.Changes.Contains(named)) change.Task.Task.Changes = [.. change.Task.Task.Changes, named];
                    continue;
                }
            }
            string changes = surely ? "changes" : "may change";
            string does = change.Doer == "" ? "" : $"{change.Doer} {changes} {change.To}";
            string because = string.Join(", and ", new[] { does, why }.Where(part => part != ""));
            throw TypeError(
                $"this task {changes} '{named}', which was made outside the task",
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
