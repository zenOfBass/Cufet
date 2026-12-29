namespace Cufet.Interpreter;

public sealed partial class Interpreter
{
    // ★ Every send and every close takes the next number from one counter, so an automatic rabbit
    // can tell which of several channels holds the thing that was sent FIRST — the rule it chooses
    // by. A closed, empty channel is ready too (its task runs with void), and it counts as of the
    // moment it was closed.
    private long _channelStamp;

    private sealed class ChannelValue(CufetType? elementType)
    {
        private readonly Queue<(object Value, long Stamp)> _queue = new();
        /// <summary>What it was made to carry; null for one between two stages of a pipe, which no program can name.</summary>
        public CufetType? ElementType => elementType;
        private bool _closed;
        private long _closedStamp;
        public bool IsEmpty  => _queue.Count == 0;
        public bool IsClosed => _closed;
        public bool HasValue => _queue.Count > 0;
        public void Enqueue(object value, long stamp) => _queue.Enqueue((value, stamp));
        public object Dequeue()           => _queue.Dequeue().Value;
        public void Close(long stamp) { if (!_closed) { _closed = true; _closedStamp = stamp; } } // idempotent
        /// <summary>When what a delivery would hand out was sent (or the channel closed); null if it would wait.</summary>
        public long? ReadyStamp => _queue.Count > 0 ? _queue.Peek().Stamp : _closed ? _closedStamp : null;
    }

    private object EvaluateChannelCreation(ChannelCreation cc) => new ChannelValue(cc.ElementType);

    private void ExecuteSendStatement(SendStatement ss)
    {
        var chan = (ChannelValue)Evaluate(ss.Channel);
        var value = DeepCopyForChannel(Evaluate(ss.Value));
        if (chan.IsClosed) throw new RuntimeException(SentAfterClose(NameOf(ss.Channel), ss.Line));
        chan.Enqueue(value, ++_channelStamp);
    }

    // The channel's name for a message, or null when it is not a plain variable.
    // ★ The first three messages are the compiled program's words too: cufet_chan_send,
    // cufet_never_comes and cufet_none_comes in CodeGenerator.Runtime.cs.
    private static string? NameOf(IExpression channel) => (channel as VariableReference)?.Name;

    private static string SentAfterClose(string? name, int line) => name != null
        ? $"'{name}' is closed, so nothing more can be sent through it on line {line}. 'Close {name}.' goes after the last 'Send'."
        : $"This channel is closed, so nothing more can be sent through it on line {line}. 'Close' goes after the last 'Send'.";

    private static string NeverComes(string? name, int line) => name != null
        ? $"The delivery from '{name}' on line {line} will never come: nothing else is still running that could send one. " +
          $"Write 'Close {name}.' after the last 'Send', and a delivery is void once '{name}' is empty."
        : $"The delivery on line {line} will never come: nothing else is still running that could send one. " +
          "Close the channel after the last 'Send', and a delivery is void once it's empty.";

    private static string NoneComes(int line) =>
        $"The automatic rabbit on line {line} is waiting for a delivery that will never come: nothing else is still running " +
        "that could send one. Close a channel after the last 'Send', and its task gets void once it's empty.";

    // The interpreter's alone: what waits is let in by something that could go on, and can't until it does.
    private static string OutOfTurns(string? name, int line) =>
        $"The delivery {(name != null ? $"from '{name}' " : "")}on line {line} hasn't come, and the rest of this program can't go on until it does. " +
        "Run without being built, a program's tasks take turns, and the last one to wait has to go on first. " +
        "Built with 'cufet build', they all run at the same time.";

    private object EvaluateDeliveryExpression(DeliveryExpression de)
    {
        var chan = (ChannelValue)Evaluate(de.Channel);
        if (chan.HasValue) return chan.Dequeue();
        if (chan.IsClosed) return VoidValue.Instance;
        _scheduler!.DrainUntil(new CufetScheduler.Waiting
        {
            Ready      = () => chan.HasValue || chan.IsClosed || _interruptRequested,
            NeverComes = NeverComes(NameOf(de.Channel), de.Line),
            OutOfTurns = OutOfTurns(NameOf(de.Channel), de.Line),
            By         = _runningTask,
        });
        if (_interruptRequested) throw new InterruptUnwind();
        return chan.HasValue ? chan.Dequeue() : (object)VoidValue.Instance;
    }

    private void ExecuteCloseStatement(CloseStatement cs)
        => ((ChannelValue)Evaluate(cs.Channel)).Close(++_channelStamp);

    private static CufetChase CopyOf(CufetChase chase)
    {
        var copy = new CufetChase();
        copy.AddRange(chase);
        return copy;
    }

    private static CufetSet CopyOf(CufetSet set)
    {
        var copy = new CufetSet { DeclaredElement = set.DeclaredElement };
        foreach (var member in set.Values)
        {
            var own = DeepCopyForChannel(member);
            copy[own] = own;
        }
        return copy;
    }

    /// <summary>A permanent value handed on (VariableReference.CopiedOut): all of it copied, so
    /// nothing reached through the copy is the constant's.</summary>
    /// <remarks>The channel copy, and a matrix's items too, wherever one is held: a matrix is
    /// changed in place, so a constant's must not be shared either.</remarks>
    private static object CopyOfPermanent(object value) => value switch
    {
        MatrixValue matrix => matrix.Copy(),
        // Before the map a set is stored as, or the copy would be one.
        CufetChase or CufetSet => DeepCopyForChannel(value),
        List<object> list  => list.Select(CopyOfPermanent).ToList(),
        Dictionary<object, object> dict => dict.ToDictionary(
            kvp => kvp.Key, kvp => CopyOfPermanent(kvp.Value), CufetKeyComparer.Instance),
        ObjectValue ov => new ObjectValue(
            ov.TypeName,
            ov.PositionalFields.Select(CopyOfPermanent),
            ov.NamedFields.Select(f => (f.Name, CopyOfPermanent(f.Value))),
            ov.EmbeddedObject is null ? null : (ObjectValue)CopyOfPermanent(ov.EmbeddedObject)),
        RecordValue rv => new RecordValue(
            rv.PositionalFields.Select(CopyOfPermanent),
            rv.NamedFields.Select(f => (f.Name, CopyOfPermanent(f.Value)))),
        _ => DeepCopyForChannel(value),
    };

    /// <summary>The series and maps a copy is inside, each with the copy being made of it.</summary>
    /// <remarks>★ A node put into its own kids leads back to the series it is in, and a copy that
    /// followed it never ended (2026-12-11). Met again inside itself, a series is the copy already
    /// being made, so the copy has the same cycle. Only one the copy is INSIDE: a series reached twice
    /// by two routes is copied twice, as it always was.</remarks>
    [ThreadStatic] private static Dictionary<object, object>? _copying;

    private static List<object> CopyList(List<object> list)
    {
        var inside = _copying ??= new Dictionary<object, object>(ReferenceEqualityComparer.Instance);
        if (inside.TryGetValue(list, out var made)) return (List<object>)made;
        var copy = new List<object>(list.Count);
        inside[list] = copy;
        try { foreach (var item in list) copy.Add(DeepCopyForChannel(item)); }
        finally { inside.Remove(list); }
        return copy;
    }

    // ⚠ The COMPARER travels with the copy. A map made without it uses the default one, where a
    // record key compares by reference — so a map that worked before the send would silently find
    // nothing after it, on the far side of a thread boundary.
    private static Dictionary<object, object> CopyMap(Dictionary<object, object> dict)
    {
        var inside = _copying ??= new Dictionary<object, object>(ReferenceEqualityComparer.Instance);
        if (inside.TryGetValue(dict, out var made)) return (Dictionary<object, object>)made;
        var copy = new Dictionary<object, object>(dict.Count, CufetKeyComparer.Instance);
        inside[dict] = copy;
        try { foreach (var (key, value) in dict) copy[key] = DeepCopyForChannel(value); }
        finally { inside.Remove(dict); }
        return copy;
    }

    private static object DeepCopyForChannel(object value) => value switch
    {
        // A buffer is copied as a series is: each side has its own from here.
        CufetChase chase => CopyOf(chase),
        // Before the map it is stored as, or what arrived would be one.
        CufetSet set => CopyOf(set),
        List<object> list => CopyList(list),
        Dictionary<object, object> dict => CopyMap(dict),
        ObjectValue ov => new ObjectValue(
            ov.TypeName,
            ov.PositionalFields.Select(DeepCopyForChannel),
            ov.NamedFields.Select(f => (f.Name, DeepCopyForChannel(f.Value))),
            ov.EmbeddedObject is null ? null : (ObjectValue)DeepCopyForChannel((object)ov.EmbeddedObject)),
        RecordValue rv => new RecordValue(
            rv.PositionalFields.Select(DeepCopyForChannel),
            rv.NamedFields.Select(f => (f.Name, DeepCopyForChannel(f.Value)))),
        FunctionValue { CapturedEnv: not null } fv when _copyingCaptures => CopyFunction(fv),
        _ => value,  // decimal, string, bool, VoidValue, MatrixValue — immutable/pass-through
    };

    /// <summary>Set while a task's captures are copied: a function value it captured is copied
    /// too, with what IT captured, as the compiled task does (cufet_copy_fnenv).</summary>
    /// <remarks>★ A function value crossed into a task as itself, sharing what it captured with the
    /// rabbit that started the task. One that only READ a series the rabbit went on changing saw
    /// the change compiled when the thread ran late, and not when it ran early: two answers from
    /// one program (2026-12-17). Copied, it reads what was there when the task started, as every
    /// other capture does. A function that CHANGES what it captured is refused in a task, so the
    /// copy loses nothing. Only here: a channel never carries a function.</remarks>
    [ThreadStatic] private static bool _copyingCaptures;

    private static object CopyCapture(object value)
    {
        bool was = _copyingCaptures;
        _copyingCaptures = true;
        try { return DeepCopyForChannel(value); }
        finally { _copyingCaptures = was; }
    }

    /// <summary>A function value with its own copy of what it captured. Met again inside itself, it is
    /// the copy being made (two functions written in one group capture each other).</summary>
    private static FunctionValue CopyFunction(FunctionValue fv)
    {
        var inside = _copying ??= new Dictionary<object, object>(ReferenceEqualityComparer.Instance);
        if (inside.TryGetValue(fv, out var made)) return (FunctionValue)made;
        var env = new Dictionary<string, object>(fv.CapturedEnv!.Count);
        var copy = new FunctionValue
        {
            ParameterNames = fv.ParameterNames,
            Body           = fv.Body,
            CapturedEnv    = env,
            LexicalPulls   = fv.LexicalPulls,
        };
        inside[fv] = copy;
        try { foreach (var (name, value) in fv.CapturedEnv!) env[name] = DeepCopyForChannel(value); }
        finally { inside.Remove(fv); }
        return copy;
    }
}
