namespace Cufet.Interpreter;

public sealed partial class Interpreter
{
    // ── Rabbits (block-scoped memory regions) ────────────────────────────────

    /// <summary>One started task: its handle when it has a name, and the tasks it started itself.</summary>
    /// <remarks>
    /// ★ Those belong to the rabbit too, whose `Done.` waits for all of them. They were put on
    /// the rabbit's own list, which its `Done.` had read already, so one that nothing waited for never
    /// ran at all (2026-12-28). The compiler keeps them the same way (cufet_task, `kids`).
    /// </remarks>
    private sealed record StartedTask(Task Task, TaskHandle? Handle, List<StartedTask> Started);

    // Where a task started now is recorded: pushed by ExecutePullRabbit for its rabbit, and by a
    // running task for the ones it starts, in the order they were started.
    private readonly Stack<List<StartedTask>> _startedTasks = new();

    // How each open rabbit composes its tasks, parallel to the stack above. An automatic one
    // collects its tasks here instead of starting them, and starts the chosen one at its `Done.`.
    private sealed class RabbitMode
    {
        public string? Mode;
        public readonly List<(ChannelValue Channel, string Binder, IReadOnlyList<IStatement> Body)> Alternatives = [];
    }
    private readonly Stack<RabbitMode> _rabbitModeStack = new();

    // Runtime handle for a named task (slice 4). Created at task launch and bound to
    // the task's name in scope. The C# Task completes when the task body finishes;
    // the returned value (if any) is stored by RunTaskBody catching ReturnException.
    internal sealed class TaskHandle
    {
        public Task? CSharpTask;
        public object? Result;
        public bool HasResult;
        /// <summary>Whether anything read this task's result.</summary>
        /// <remarks>
        /// ★★ Reading takes ownership of the failure. A task whose result an awaiter read is that
        /// awaiter's business, so the rabbit's `Done.` reports only faults nobody claimed — without
        /// this, catching a fault at the await and suppressing it still ended the program, because
        /// the join announced the same fault a second time. A fire-and-forget task has no handle to
        /// read, so yesterday's behavior falls out of the same rule rather than being a second one.
        /// </remarks>
        public bool WasRead;
    }

    // "Pull a rabbit [as <name>]. ... Done."
    // Enters a scope, optionally binds a RabbitValue as the region sentinel, executes the body,
    // joins all tasks spawned in this rabbit (structured guarantee — tasks can't outlive their
    // rabbit), then exits the scope. In the interpreter (GC-backed) the "freeing at Done" is
    // modeled by the scope exit making the block's values unreachable; the GC reclaims them.
    // The static safety rules (downward-only, hold-only-≥-birth-scope) are enforced by the
    // type checker; task lifetime is enforced here at the join site.
    private void ExecutePullRabbit(PullRabbitStatement prs)
    {
        var myTasks = new List<StartedTask>();
        var myMode = new RabbitMode { Mode = prs.Mode };
        _startedTasks.Push(myTasks);
        _rabbitModeStack.Push(myMode);
        EnterScope();
        if (prs.Name != null)
            Scope[prs.Name] = new RabbitValue(prs.Name);
        try
        {
            try
            {
                foreach (var s in prs.Body)
                    Execute(s);
            }
            // ★ Left early, a rabbit waits for its tasks all the same (DESIGN, *Concurrency is
            // structured*). They were dropped unrun here, and ran on in the compiled program with
            // their rabbit's memory gone, which could crash it (2026-12-28).
            catch (RuntimeException) when (myTasks.Count > 0)
            {
                // The exception is what the program hears about, so their own go unsaid. One nothing
                // catches ends the program where it is, and there is nothing to finish for.
                if (_catching > 0 || _taskBodyDepth > 0) FinishStarted(myTasks);
                throw;
            }
            catch (Exception e) when (myTasks.Count > 0
                                      && e is ReturnException or StopException or SkipException
                                              or FailureUnwind or SuppressSignal)
            {
                JoinStarted(myTasks);
                throw;
            }
            if (myMode.Alternatives.Count > 0)
                StartChosenAlternative(myMode, prs.Line);
            // Join all spawned tasks before releasing the scope. This is the structured
            // guarantee: tasks cannot outlive their rabbit. The scope is still open here,
            // so task bodies can access rabbit-local variables.
            if (myTasks.Count > 0)
                JoinStarted(myTasks);
        }
        finally
        {
            _startedTasks.Pop();
            _rabbitModeStack.Pop();
            ExitScope();
        }
    }

    /// <summary>Runs a rabbit's tasks to their end, then the ones those started, and so on down;
    /// gives them back in that order, which is the order their faults are reported in.</summary>
    private List<StartedTask> FinishStarted(List<StartedTask> tasks)
    {
        var all = new List<StartedTask>();
        for (var level = tasks; level.Count > 0; level = [.. level.SelectMany(t => t.Started)])
        {
            _scheduler!.FinishTasks([.. level.Select(t => t.Task)]);
            all.AddRange(level);
        }
        return all;
    }

    private void JoinStarted(List<StartedTask> tasks)
    {
        var all = FinishStarted(tasks);
        _scheduler!.JoinTasks([.. all.Select(t => t.Task)], [.. all.Select(t => t.Handle)]);
    }

    // "Have rabbit start a task [as <name>]: ... Done."
    // Enqueues the task body onto the cooperative scheduler; registers the returned Task
    // with the enclosing rabbit's task list so the rabbit's Done. will join it.
    // If named, creates a TaskHandle, stores the return value at completion, and binds
    // the handle to the task's name in the current scope for slice-4 result-await.
    private void ExecuteLaunchTask(LaunchTaskStatement lts)
    {
        var body   = lts.Body; // capture for closure — do not close over lts
        var mode   = _rabbitModeStack.Peek();

        // An automatic rabbit's task does not start here: it joins the alternatives, and the
        // channel it waits on is the one this line names NOW.
        if (lts.Binder is { } binder)
        {
            mode.Alternatives.Add(((ChannelValue)Evaluate(lts.Source!), binder, body));
            return;
        }

        RequireGiven(lts, [], body, lts.Line);
        TaskHandle? handle = lts.Name != null ? new TaskHandle() : null;

        // A sequential rabbit's task waits for the one started before it — whether that one ended
        // normally or failed, since every task still runs and its faults are reported together.
        // One started by a task waits only for those that same task started.
        var beside   = _startedTasks.Peek();
        var previous = mode.Mode == "sequential" && beside.Count > 0 ? beside[^1].Task : null;

        // ★★ A task gets its OWN copy of what it uses, taken NOW, when it is started — as a
        // compiled task's captures are copied in at spawn. The body only runs later, at a yield
        // or the rabbit's `Done.`, and it used to read the live names then: a loop variable was
        // gone by that time ("'n' isn't defined" for a task started inside a `For each`), and a
        // name changed after the start was seen changed here and unchanged compiled. Writes to
        // what a task captured are refused where anyone could see them, so a copy loses nothing.
        // Set into the task's scope directly, not Defined, so a copied object is never unmade.
        var captured = new Dictionary<string, object>();
        foreach (var name in TaskCaptures.Of(body, n => TryLookupValue(n, out _)))
            if (TryLookupValue(name, out var value)) captured[name] = CopyCapture(value);

        var started = new List<StartedTask>();
        var task = _scheduler!.Enqueue(async () =>
        {
            if (previous != null)
                try { await previous; } catch { /* reported at the join */ }
            // It may run while another rabbit waits, so what it starts is its own to record.
            _startedTasks.Push(started);
            _rabbitModeStack.Push(mode);
            try { RunTaskBody(body, handle, captured: captured); }
            finally { _startedTasks.Pop(); _rabbitModeStack.Pop(); }
        });

        if (handle != null)
            handle.CSharpTask = task;

        beside.Add(new StartedTask(task, handle, started));

        if (lts.Name != null)
            Scope[lts.Name] = handle!;
    }

    // An automatic rabbit's `Done.`: wait until one of its channels holds something (or is closed
    // and empty), take what was SENT FIRST across all of them, and run that one task with it.
    // ★ Two tasks waiting on the same channel see the same item; the one written first takes it.
    // ★★ The chosen task runs HERE, on the rabbit's own flow, as an Occam ALT's branch does: nothing
    // runs beside it, so it is ordinary code and may change the names around it.
    private void StartChosenAlternative(RabbitMode mode, int line)
    {
        var alternatives = mode.Alternatives;
        int Chosen()
        {
            int best = -1; long bestStamp = long.MaxValue;
            for (int i = 0; i < alternatives.Count; i++)
                if (alternatives[i].Channel.ReadyStamp is long s && s < bestStamp) { best = i; bestStamp = s; }
            return best;
        }
        if (Chosen() < 0)
        {
            _scheduler!.DrainUntil(new CufetScheduler.Waiting
            {
                Ready      = () => Chosen() >= 0 || _interruptRequested,
                NeverComes = NoneComes(line),
                OutOfTurns = OutOfTurns(null, line),
                By         = _runningTask,
            });
            if (_interruptRequested) throw new InterruptUnwind();
        }
        var (channel, binder, body) = alternatives[Chosen()];
        object delivered = channel.HasValue ? channel.Dequeue() : VoidValue.Instance;
        RunTaskBody(body, null, (binder, delivered));
    }

    // Executes a task body in its own nested scope. The enclosing rabbit's scope is still
    // open (this runs during JoinTasks before ExitScope), so task bodies have full read
    // access to rabbit-local variables. If a handle is provided, ReturnException is caught
    // and the returned value is stored on the handle (rather than propagating as a fault).
    private void RunTaskBody(IReadOnlyList<IStatement> body, TaskHandle? handle = null,
                             (string Name, object Value)? delivery = null,
                             Dictionary<string, object>? captured = null)
    {
        EnterScope();
        _taskBodyDepth++;
        // An automatic rabbit's chosen task runs as part of whatever pulled the rabbit.
        var before = _runningTask;
        if (delivery == null) _runningTask = handle;
        if (captured != null)
            foreach (var (name, value) in captured) Scope[name] = value;
        if (delivery is { } d) Scope[d.Name] = d.Value;
        try
        {
            foreach (var s in body)
                Execute(s);
        }
        catch (ReturnException re)
        {
            if (handle != null)
            {
                handle.Result    = re.Value;
                handle.HasResult = true;
            }
            // Anonymous task with return: result silently dropped.
        }
        catch
        {
            // ★ A task that fails closes every channel it captured, as if it had written `Close`.
            // Whoever waits on one then gets void, as from any closed channel, and reaches the
            // rabbit's `Done.`, where this fault is reported. Left open, the wait could never end,
            // and the task's own message was lost behind it (2026-11-19, found by fuzz_cufet.py; DESIGN,
            // *What 1.0 promises*).
            if (captured != null)
                foreach (var value in captured.Values)
                    if (value is ChannelValue channel) channel.Close(++_channelStamp);
            throw;
        }
        finally
        {
            _taskBodyDepth--;
            _runningTask = before;
            ExitScope();
        }
    }

    // How many task bodies are running, innermost-first. Task bodies nest like calls — another
    // task only ever runs inside a drain this one started — so a counter is enough.
    private int _taskBodyDepth;

    // The named task whose body is running, so that a wait for its result can be matched with what
    // it is itself waiting for (CufetScheduler.Waiting). Null outside one, and in an unnamed task.
    private TaskHandle? _runningTask;

    // How many `Try`s with `In case of exception` are open: whether an exception will be caught.
    private int _catching;
}
