using System.Collections.Concurrent;

namespace Cufet.Interpreter;

// The cooperative scheduler behind `Have rabbit start a task:` and channels.
//
// Single-threaded: exactly one unit runs at a time, and units interleave only at yield
// points. Built on C# async/await with a custom SynchronizationContext, so every awaited
// continuation is routed back to this queue rather than to the thread pool — which is what
// makes the cooperative invariant hold by construction, with no interpreter-internal races.
//
// ★ This is the interpreter's answer only. The compiler's tasks are pthreads, genuinely
// parallel, and the two agree on results because the language forbids the shapes where
// they would not — a task may not write to anything outside it that something else reads.
//
// The entry points, and who calls them:
//   Run(unit)         — the whole program, as one unit. ExecuteCore is synchronous, so the
//                       pump has nothing to do until a task is spawned.
//   Enqueue(unit)     — a task body, queued to start on the next turn (ExecuteLaunchTask).
//   JoinTasks(tasks)  — the rabbit's `Done.`, which is where spawned tasks are joined.
//   DrainUntil(wait)  — pump until something becomes true (a channel receive waiting on a
//                       delivery, or on the interrupt flag), or until nothing is left that
//                       could make it true (Waiting, below).
//   DrainOne()        — give other units exactly one turn (a yield, and pipe stages).
//   YieldAsync()      — the yield point itself.
//   RunAll(units)     — test support only; the interpreter never calls it.
//
// ★ Interrupts are NOT handled in here, deliberately. The scheduler has no view of
// interpreter state, so Ctrl-C is polled by the interpreter at the two places where a
// program can be waiting: ExecuteYield checks the flag after giving up a turn, and a
// channel receive folds it into its DrainUntil condition. Pumping the queue is this
// class's whole job; deciding what a set flag means is not.
internal sealed class CufetScheduler : SynchronizationContext
{
    /// <summary>One wait that is under way, innermost last in <see cref="_waits"/>.</summary>
    /// <remarks>
    /// ★ A task that waits runs the others INSIDE its wait, so the waits nest and only the innermost
    /// can go on. When it runs out of tasks to run, one of two things is true. Either every wait is
    /// for something nobody is left to do: then each wait on a channel stops with its message, as
    /// each compiled one does (cufet_wait_check), all of them at once, so that closing a channel on
    /// the way out changes nobody's answer. Or one of the outer waits could go on, but is underneath:
    /// that is this scheduler's limit rather than the program's mistake, and the message says so.
    /// </remarks>
    internal sealed class Waiting
    {
        /// <summary>Whether it could go on now.</summary>
        public required Func<bool> Ready;
        /// <summary>What to say when nothing can end it; null for a wait that is not on a channel,
        /// which ends when the task it waits for does.</summary>
        public string? NeverComes;
        /// <summary>What to say when only this scheduler's turns are in the way.</summary>
        public string? OutOfTurns;
        /// <summary>The task that is waiting, and the task it waits for. Null where there is none.</summary>
        public object? By, On;
        internal bool GaveUp;
    }
    private readonly List<Waiting> _waits = [];

    /// <summary>Set once the turns ran out. The whole program ends then: see OutOfTurnsUnwind.</summary>
    private string? _outOfTurns;

    /// <summary>Unwinds the program when its tasks can no longer take turns. Not a
    /// <see cref="RuntimeException"/>, so no `Try` in a task that was let in catches it.</summary>
    internal sealed class OutOfTurnsUnwind(string message) : Exception(message) { }

    // Continuations waiting to run. Nothing posts to this from another thread today — the
    // scheduler is single-threaded and Post is only ever reached from the unit that yielded —
    // so the concurrent queue is insurance rather than a requirement. It stays because the
    // thing that would need it is exactly what a SynchronizationContext is for: a genuinely
    // asynchronous wait completing on a thread-pool thread and posting its continuation back.
    private readonly ConcurrentQueue<Action> _ready = new();

    // Route async continuations back to this scheduler's queue rather than the thread pool.
    public override void Post(SendOrPostCallback d, object? state)
        => _ready.Enqueue(() => d(state));

    // Synchronous send: run on the calling thread immediately.
    public override void Send(SendOrPostCallback d, object? state)
        => d(state);

    // Run a single async unit to completion on the calling thread.
    // Sequential programs use this: the unit is a synchronous lambda wrapping
    // ExecuteCore, so the scheduler pump is a no-op (task completes immediately).
    internal void Run(Func<Task> unit)
    {
        var prev = Current;
        SetSynchronizationContext(this);
        try
        {
            Task task;
            try   { task = unit(); }
            catch (Exception ex) { task = Task.FromException(ex); }

            Drain([task]);
            task.GetAwaiter().GetResult();
        }
        finally { SetSynchronizationContext(prev); }
    }

    // Enqueue a task body mid-run — the spawn behind `Have rabbit start a task:`.
    // The unit is not started immediately — it is added to the ready queue and will
    // run on the next drain turn. Returns a Task that completes when the unit finishes.
    // Exceptions from the unit are stored on the returned Task and re-thrown by JoinTasks.
    internal Task Enqueue(Func<Task> unit)
    {
        var tcs = new TaskCompletionSource();
        _ready.Enqueue(() =>
        {
            Task inner;
            try   { inner = unit(); }
            catch (Exception ex) { tcs.SetException(ex); return; }

            if (inner.IsCompletedSuccessfully)
            {
                tcs.SetResult();
            }
            else if (inner.IsFaulted)
            {
                tcs.SetException(inner.Exception!.InnerException ?? inner.Exception!);
            }
            else
            {
                // The unit yielded rather than finishing in one go: chain its completion back
                // through the scheduler queue via GetAwaiter().OnCompleted, which posts through
                // the current SynchronizationContext — this one.
                inner.GetAwaiter().OnCompleted(() =>
                {
                    if (inner.IsFaulted)
                        tcs.SetException(inner.Exception!.InnerException ?? inner.Exception!);
                    else
                        tcs.SetResult();
                });
            }
        });
        return tcs.Task;
    }

    // Drain all tasks in the list to completion, then re-throw any exceptions.
    // Called by ExecutePullRabbit at the rabbit's Done. to join spawned tasks.
    // Re-entrant-safe: this is called from within the main synchronous unit while
    // the outer scheduler.Run is still on the call stack. The drain loop is the same
    // queue, so pending continuations (task bodies) are processed here inline.
    internal void JoinTasks(Task[] tasks, Interpreter.TaskHandle?[] handles)
    {
        if (tasks.Length == 0) return;
        FinishTasks(tasks);

        // ★★ EVERY fault, in SPAWN order — not the first one, and not completion order.
        //
        // Drain above already runs every task to completion, which is what `Done.` is
        // documented to do. Only the reporting short-circuited: the first GetResult() threw
        // and the rest were never looked at, so a rabbit whose second and third tasks also
        // failed said so about one of them.
        //
        // ⚠ The ORDER is the load-bearing part. Reporting them as they finish would make the
        // message depend on the scheduler — cooperative here, genuinely parallel compiled —
        // and the same program would print different text on each backend. Iterating `tasks`
        // is spawn order, which both backends know and neither can shuffle.
        var faults = new List<RuntimeException>();
        for (int i = 0; i < tasks.Length; i++)
        {
            try { tasks[i].GetAwaiter().GetResult(); }
            // ⚠ Only a Cufet FAULT is collected. Control flow that happens to travel as an
            // exception — an interrupt unwind, an `Exit.` — is not a failure to report and must
            // keep propagating on its own terms, so it rethrows here as it always did.
            // ★★ A fault whose result was READ belongs to the awaiter, not to the rabbit.
            // Without this, catching a task's fault at the await and suppressing it still ended
            // the program: the join announced the same fault a second time.
            catch (RuntimeException ex) { if (handles[i] is not { WasRead: true }) faults.Add(ex); }
        }
        if (faults.Count == 0) return;
        // One fault reads exactly as it did before: the common case gains no ceremony.
        if (faults.Count == 1) throw faults[0];
        throw new RuntimeException(
            $"{faults.Count} tasks failed." + string.Concat(
                faults.Select(f => "\n  " + f.Message)));
    }

    /// <summary>Runs every task to its end and reports nothing — a rabbit left by an exception, which
    /// is what the program hears about.</summary>
    internal void FinishTasks(Task[] tasks)
    {
        _waits.Add(new Waiting { Ready = () => AllDone(tasks) });
        try { Drain(tasks); }
        finally { _waits.RemoveAt(_waits.Count - 1); }
    }

    // Run N async units concurrently to completion on the calling thread. Units interleave at
    // yield points; all are started before the drain loop runs.
    //
    // Test support: the interpreter spawns tasks through Enqueue and joins them through
    // JoinTasks, and never calls this. It survives because it drives the interleaving directly,
    // which is what SchedulerTests needs to assert the cooperative invariant without a Cufet
    // program in the way.
    internal void RunAll(params Func<Task>[] units)
    {
        var prev = Current;
        SetSynchronizationContext(this);
        try
        {
            var tasks = new Task[units.Length];
            for (int i = 0; i < units.Length; i++)
            {
                try   { tasks[i] = units[i](); }
                catch (Exception ex) { tasks[i] = Task.FromException(ex); }
            }

            Drain(tasks);
            foreach (var t in tasks)
                t.GetAwaiter().GetResult();
        }
        finally { SetSynchronizationContext(prev); }
    }

    // Pump the ready queue until every tracked task is complete.
    //
    // The throw is reachable only by a unit awaiting something that will never post a
    // continuation, which in a purely cooperative, single-threaded pump means a real deadlock
    // and not a wait worth sleeping through. Were an asynchronous wait ever added, this is the
    // line that would change: a blocking wait (SemaphoreSlim / Monitor.Wait) rather than a
    // throw, so the thread sleeps until the completion posts.
    private void Drain(Task[] tasks)
    {
        while (!AllDone(tasks))
        {
            if (_ready.TryDequeue(out var work))
                RunOne(work);
            else
                throw new InvalidOperationException(
                    "CufetScheduler: all units are suspended with no continuations queued " +
                    "(deadlock). In cooperative mode this means a unit is awaiting something " +
                    "that never posts a continuation.");
        }
    }

    // Dequeue and run one unit of work if any is ready — one turn for somebody else, without
    // blocking the current flow. Called by a yield, and by a pipe stage handing its output on.
    internal void DrainOne()
    {
        if (!_ready.TryDequeue(out var work)) return;
        // Whoever gave up this turn could always go on.
        _waits.Add(new Waiting { Ready = () => true });
        try { RunOne(work); }
        finally { _waits.RemoveAt(_waits.Count - 1); }
    }

    // Pump the ready queue until what this waits for has happened.
    // Re-entrant-safe: single-threaded, so a nested drain is just queue pumping.
    internal void DrainUntil(Waiting wait)
    {
        _waits.Add(wait);
        try
        {
            while (true)
            {
                // ★ Before Ready: a wait that was told nothing is coming says so, even if another
                // task closed the channel on its own way out since.
                if (wait.GaveUp) throw new RuntimeException(wait.NeverComes!);
                if (wait.Ready()) return;
                if (_ready.TryDequeue(out var work)) RunOne(work);
                else DeadEnd(wait);
            }
        }
        finally { _waits.RemoveAt(_waits.Count - 1); }
    }

    private void RunOne(Action work)
    {
        work();
        if (_outOfTurns != null) throw new OutOfTurnsUnwind(_outOfTurns);
    }

    // Nothing is left to run, and the innermost wait still has nothing. See Waiting.
    private void DeadEnd(Waiting innermost)
    {
        foreach (var w in _waits)
            if (w != innermost && (w.GaveUp || w.Ready()))
            {
                _outOfTurns = StuckOn(innermost).OutOfTurns;
                throw new OutOfTurnsUnwind(_outOfTurns!);
            }

        foreach (var w in _waits)
            if (w.NeverComes != null) w.GaveUp = true;

        // One that waits for a task ends with that task's exception. The task is underneath and can't
        // raise it first, so this says it for it.
        if (innermost.NeverComes == null)
            throw new RuntimeException(StuckOn(innermost).NeverComes!);
    }

    // The wait on a channel that this one is held up by: itself, or the one the task it waits for is
    // in. A task can only wait for one started before it, so this always ends.
    private Waiting StuckOn(Waiting wait)
    {
        while (wait.NeverComes == null)
            wait = _waits.FindLast(w => w.By != null && w.By == wait.On)
                ?? throw new InvalidOperationException(
                    "CufetScheduler: a task's result is waited for, and that task is neither running nor waiting.");
        return wait;
    }

    private static bool AllDone(Task[] tasks)
    {
        foreach (var t in tasks)
            if (!t.IsCompleted) return false;
        return true;
    }

    // Yield the current unit: suspends it and re-queues its continuation via the
    // SynchronizationContext, giving other ready units a chance to run.
    internal static async Task YieldAsync() { await Task.Yield(); }
}
