using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Cufet.Compiler;
using Cufet.Interpreter;
using Xunit;
using CufetInterpreter = Cufet.Interpreter.Interpreter;
using CufetLexer = Cufet.Lexer.Lexer;
namespace Cufet.Compiler.Tests;

/// <summary>One slice of the pipeline oracle suite — see PipelineTestBase for why it is split.</summary>
public class PipelineEscapeTests : PipelineTestBase
{

    [LinuxFact]
    public void TaskCapture_TextAndMap_MatchInterpreter()
    {
        const string src = """
            Define label as "hello" joined to " world".
            Define lookup as a map from text to number with ("a": 1, "b": 2).
            Pull a rabbit.
                Have rabbit start a task as len:
                    return the length of label + the size of lookup.
                Done.
                State the awaited result of len.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void TaskCapture_ObjectAndCatalog_MatchInterpreter()
    {
        const string src = """
            Define object point with (the number x, the number y).
            Define p as a new point { the x 3, the y 4 }.
            Define items as a catalog of (number or text) with (1, "two", 3).
            Pull a rabbit.
                Have rabbit start a task as s:
                    Define n as 0.
                    For each item in items, repeat:
                        If item is a number, n becomes n + 1.
                    Done.
                    return p's x + p's y + n.
                Done.
                State the awaited result of s.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // The crux for a DEEP copy: an object with a series field, inside a series. A shallow bridge
    // would carry pointers into the parent's arena rather than rebuilding in the task's.
    [LinuxFact]
    public void TaskCapture_NestedSeriesOfObjectsWithSeriesFields_MatchesInterpreter()
    {
        const string src = """
            Define object row with (the text label, the series of number cells).
            Define grid as a series of row with ().
            Insert a new row { the label "a", the cells a series of number with (1, 2, 3) } into grid.
            Insert a new row { the label "b", the cells a series of number with (4, 5) } into grid.
            Pull a rabbit.
                Have rabbit start a task as total:
                    Define t as 0.
                    For each r in grid, repeat:
                        For each c in r's cells, repeat:
                            t becomes t + c.
                        Done.
                    Done.
                    return t.
                Done.
                State the awaited result of total.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void TaskCapture_TwoTasksCaptureTheSameSeries_MatchesInterpreter()
    {
        // Each task gets its own copy, so there is nothing shared to race on (TSan-clean in WSL).
        const string src = """
            Define data as a series of number with (1, 2, 3, 4).
            Pull a rabbit.
                Have rabbit start a task as alpha:
                    Define t as 0.
                    For each v in data, repeat:
                        t becomes t + v.
                    Done.
                    return t.
                Done.
                Have rabbit start a task as beta:
                    Define t as 0.
                    For each v in data, repeat:
                        t becomes t + v * 2.
                    Done.
                    return t.
                Done.
                State (the awaited result of alpha) + (the awaited result of beta).
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ★ The one shape that must NOT compile. The interpreter hands task bodies the LIVE enclosing
    // binding, so it prints (1, 2, 3, 99); a copy would print (1, 2, 3). The rabbit's join is a
    // happens-before edge, so both answers are well-defined and they differ — the class that never
    // ships as a caveat. Refusing is also right on its own terms: two tasks appending to one
    // captured series is a real data race that the cooperative interpreter merely hides.
    [Fact]
    public void TaskCapture_MutatingACapturedSeries_IsRefused()
    {
        const string src = """
            Define data as a series of number with (1, 2, 3).
            Pull a rabbit.
                Have rabbit start a task:
                    Insert 99 into data.
                Done.
            Done.
            State data.
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains("made outside the task", ex.Message);
    }

    // ★ A captured NUMBER is refused on exactly the same terms, and this one was a live divergence
    // before it was: `tally becomes tally + 5` inside a task printed 5 interpreted (the interpreter
    // hands task bodies the live enclosing binding) and 0 compiled (the task writes its snapshot).
    // The parent never touches `tally` after the spawn and the rabbit's join is a happens-before
    // edge, so this is not a race — it is one program with two well-defined, differing answers.
    // Nothing about a value being small or trivially copyable makes the write meaningful.
    /// <summary>The refusal is the CHECKER'S, so all three tools give one answer.</summary>
    /// <remarks>
    /// ★★ MEASURED as a three-way disagreement on 2026-09-19, before the rule moved out of the
    /// code generator: `cufet check` passed this program, the interpreter RAN it and printed 5
    /// (it hands a task body the live enclosing binding), and `cufet build` refused it. One
    /// program, three answers — and the suite noticed none of it, because every test went through
    /// the compiler.
    ///
    /// ⚠ This is the guard that would have caught that, and it is deliberately NOT a
    /// Compile()-only assertion: it drives the CHECKER directly, which is the tool the other two
    /// share. A refusal that only one backend performs is the shape this codebase keeps meeting.
    /// </remarks>
    [Fact]
    public void TaskCapture_TheRefusalIsTheCheckers_NotTheCompilers()
    {
        const string src = """
            Define tally as 0.
            Pull a rabbit as hopper.
                Have hopper start a task as bump:
                    The tally becomes tally + 5.
                    Return 1.
                Done.
                State the awaited result of bump.
            Done.
            State tally.
            """;
        var tokens  = new CufetLexer(src).Tokenize();
        var program = new Parser(tokens).Parse();
        var ex = Assert.Throws<TypeException>(() => new TypeChecker().Check(program));
        Assert.Contains("made outside the task", ex.Message);
    }

    [Fact]
    public void TaskCapture_MutatingACapturedNumber_IsRefused()
    {
        const string src = """
            Define tally as 0.
            Pull a rabbit.
                Have rabbit start a task as bump:
                    tally becomes tally + 5.
                    return 1.
                Done.
                State the awaited result of bump.
            Done.
            State tally.
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains("made outside the task", ex.Message);
    }

    // ★ The same write, one `If` deep — which used to slip past the refusal entirely.
    //
    // `TaskBodyMayMutate` descended by matching IExpression/IStatement, and `ConditionArm`
    // implements neither, so the body of every `If` arm was invisible to it. The refusal never
    // fired and the program compiled: `check --native` reported no problems, the interpreter
    // printed 5 and the binary printed 0. That is the exact divergence the test above exists to
    // prevent, reachable by adding one line of nesting.
    //
    // The walk MUST over-approximate. Missing a write ships a divergence; an extra refusal only
    // costs a clean error, which is why it now descends into everything in the AST namespace.
    // Found by auditing for the same hole after the Linux CI job exposed it in CollectRefsDefs.
    [Fact]
    public void TaskCapture_MutatingInsideAnIfArm_IsRefused()
    {
        const string src = """
            Define tally as 0.
            Pull a rabbit.
                Have rabbit start a task as bump:
                    If 1 is 1:
                        tally becomes tally + 5.
                    Done.
                    return 1.
                Done.
                State the awaited result of bump.
            Done.
            State tally.
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains("made outside the task", ex.Message);
    }

    [Fact]
    public void TaskCapture_MutatingInsideAJudgeArm_IsRefused()
    {
        // `JudgeArm` had the identical hole, and the namespace-keyed descend closes both.
        const string src = """
            Define tally as 0.
            Pull a rabbit.
                Define the (number or text) subject as 7.
                Have rabbit start a task as bump:
                    Judge subject, where it is:
                        A number, tally becomes tally + 5.
                        A text, tally becomes tally + 1.
                    Done.
                    return 1.
                Done.
                State the awaited result of bump.
            Done.
            State tally.
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains("made outside the task", ex.Message);
    }

    // ★ The same write, with the one thing that made it a divergence removed: nobody reads `tally`
    // afterwards. Interpreted, the write lands on the enclosing binding; compiled, on the task's own
    // copy — and with nothing ever looking at either, the two programs print the same thing. So it
    // compiles, and says so rather than refusing. This is the whole point of the severity split: the
    // refusal was never about the write, it was about somebody seeing it.
    [LinuxFact]   // needs pthreads
    public void TaskCapture_DeadWrite_WarnsAndMatchesInterpreter()
    {
        const string src = """
            Define tally as 0.
            Pull a rabbit.
                Have rabbit start a task as bump:
                    tally becomes tally + 5.
                    return 1.
                Done.
                State the awaited result of bump.
            Done.
            State "done".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void TaskCapture_DeadWrite_IsReportedAsAWarning()
    {
        const string src = """
            Define tally as 0.
            Pull a rabbit.
                Have rabbit start a task:
                    tally becomes tally + 5.
                Done.
            Done.
            State "done".
            """;
        var tokens  = new CufetLexer(src).Tokenize();
        var program = new Parser(tokens).Parse();
        program = new TypeChecker().Check(program);

        var generator = new CodeGenerator();
        generator.Generate(program);

        var only = Assert.Single(generator.Diagnostics.Items);
        Assert.Equal(DiagnosticSeverity.Warning, only.Severity);
        Assert.Contains("is discarded", only.Message);
    }

    // The read that brings the refusal back, in each of the two places it can hide. Both are the
    // over-approximation earning its keep: a sibling task and a statement after the rabbit are the
    // shapes where the interpreted and compiled answers actually come apart.
    [Fact]
    public void TaskCapture_WriteReadByASiblingTask_IsStillRefused()
    {
        const string src = """
            Define tally as 0.
            Pull a rabbit.
                Have rabbit start a task:
                    tally becomes tally + 5.
                Done.
                Have rabbit start a task:
                    State tally.
                Done.
            Done.
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains("made outside the task", ex.Message);
    }

    [Fact]
    public void TaskCapture_WriteReadAfterTheRabbit_IsStillRefused()
    {
        const string src = """
            Define tally as 0.
            Pull a rabbit.
                Have rabbit start a task:
                    tally becomes tally + 5.
                Done.
            Done.
            State tally.
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains("made outside the task", ex.Message);
    }

    // The guard is about WRITING to a capture, not about captures being unusable: a task reads a
    // captured number freely, and a counter it defines ITSELF is a local, not a capture.
    [LinuxFact]
    public void TaskCapture_ReadingANumberAndCountingLocally_StillWorks()
    {
        const string src = """
            Define step as 5.
            Pull a rabbit.
                Have rabbit start a task as run-it:
                    Define total as 0.
                    Define i as 0.
                    While i is less than 4, repeat:
                        total becomes total + step.
                        i becomes i + 1.
                    Done.
                    return total.
                Done.
                State the awaited result of run-it.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // Mutation reached through a CALL is refused too — argument binding shares series and maps with
    // the callee, so a callee can mutate through its parameter.
    [Fact]
    public void TaskCapture_MutationThroughACall_IsRefused()
    {
        const string src = """
            Bind void to stuff, given (the series of number s):
                Insert 99 into s.
            Done.

            Define data as a series of number with (1, 2, 3).
            Pull a rabbit.
                Have rabbit start a task:
                    Cast stuff on (data).
                Done.
            Done.
            State data.
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains("made outside the task", ex.Message);
    }

    // ── What a function is handed cannot always be changed (2026-12-30) ─────────────────────────
    // A number, a text, an object of nothing but those: a function gets a copy. Judged by the name
    // alone, `cast double on (hops)` in a task was refused as changing `hops`. A channel is shared on
    // purpose, and was refused with advice to send the value through a channel.

    [Fact]
    public void TaskCapture_HandingOverWhatCannotBeChanged_IsAccepted()
    {
        const string src = """
            Bind number to double, given (the number n):
                Return n * 2.
            Done.
            Bind number to add-up, given (the series of number days):
                Define total as 0.
                For each day in days, the total becomes total + day.
                Return total.
            Done.
            Define object carrot with (the number petals).
            Bind void to nibble, given (the carrot food):
                The food's petals becomes food's petals - 1.
            Done.
            Define hops as 4.
            Define days as a series with (3, 5, 2).
            Define grid as a series with (a series with (1, 2), a series with (3, 4)).
            Define ages as a map with ("ann": 6).
            Define snack as a new carrot { the petals 5 }.
            Define word as "hi".
            Pull a rabbit.
                Have rabbit start a task:
                    State cast double on (hops).
                    State cast double on (item 2 of days).
                    State cast double on (the number of days).
                    State cast double on (item 1 of item 2 of grid).
                    State cast double on (snack's petals).
                    State cast double on ((the entry for "ann" in ages) but void is 0).
                    State cast add-up on (a series with (hops, item 1 of days, item 1 of item 1 of grid)).
                    Cast nibble on (snack).
                    State "{cast double on (hops + the number of days)}".
                Done.
            Done.
            State hops. State days. State grid. State ages. State snack's petals. State word.
            """;
        Assert.Equal("8|10|6|6|10|12|8|14|4|(3, 5, 2)|((1, 2), (3, 4))|map {ann: 6}|5|hi", Interpret(src).Replace("\n", "|"));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void TaskCapture_HandingAChannelToAFunction_IsAccepted()
    {
        const string src = """
            Bind void to fill, given (the channel of number pipe):
                Send 3 through pipe.
                Close pipe.
            Done.
            Pull a rabbit.
                Define water as a channel of number.
                Have rabbit start a task:
                    Cast fill on (water).
                Done.
                State the delivery from water but void is 0.
            Done.
            """;
        Assert.Equal("3", Interpret(src));
        Assert.Equal("3", Compile(src));
    }

    // ── A method cast in a task, judged by the method (2026-12-31) ─────────────────────────────
    // `Cast bite on (snack).` was refused whatever `bite` did, and `Cast snack's bite.`, the same cast,
    // was let through: both backends changed the task's copy, and the change was lost without a word.

    private const string Carrot = """
        Define object carrot with (the number petals, the series of number log):
            Bind void to bite:
                The one's petals becomes one's petals - 1.
            Done.
            Bind void to chomp:
                Cast one's bite.
            Done.
            Bind void to jot:
                Insert 7 into one's log.
            Done.
            Bind number to left:
                Return one's petals.
            Done.
            Bind number to lines:
                Return cast count-of on (one's log).
            Done.
        Done.
        Bind number to count-of, given (the series of number xs):
            Return the number of xs.
        Done.
        Define snack as a new carrot { the petals 5, the log a series of number }.
        Define snacks as a series with (snack).

        """;

    [Theory]
    [InlineData("changes", "snack", "bite", "Cast bite on (snack).")]
    [InlineData("changes", "snack", "bite", "Cast snack's bite.")]
    [InlineData("changes", "snack", "chomp", "Cast snack's chomp.")]
    [InlineData("changes", "snack", "jot", "Cast snack's jot.")]
    [InlineData("changes", "snacks", "bite", "Cast bite on (item 1 of snacks).")]
    [InlineData("changes", "snacks", "bite", "Cast (item 1 of snacks)'s bite.")]
    // One that hands what `one` holds to a function may change it, and the words claim no more.
    [InlineData("may change", "snack", "lines", "State cast snack's lines.")]
    public void TaskCapture_AMethodThatChangesACapture_IsRefused(string does, string changed, string method, string cast)
    {
        var src = Carrot + $$"""
            Pull a rabbit.
                Have rabbit start a task:
                    {{cast}}
                Done.
            Done.
            State snack's petals.
            State snacks.
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains($"this task {does} '{changed}', which was made outside the task", ex.Message);
        Assert.Contains($"'{method}' {does} what it is cast on", ex.Message);
        Assert.Contains($"you're trying to cast '{method}' inside a task", ex.Message);
    }

    /// <summary>One that only reads is accepted, both ways of writing it, and so is one cast on the task's own.</summary>
    [Fact]
    public void TaskCapture_AMethodThatOnlyReads_IsAccepted()
    {
        const string src = Carrot + """
            Pull a rabbit.
                Have rabbit start a task:
                    State cast snack's left.
                    State cast left on (snack).
                    State cast (item 1 of snacks)'s left.
                    Define mine as a new carrot { the petals 9, the log a series of number }.
                    Cast mine's bite.
                    Cast jot on (mine).
                    State "{mine's petals} {mine's log}".
                Done.
            Done.
            State snack's petals.
            State snacks.
            """;
        Assert.StartsWith("5\n5\n5\n8 (7)\n5\n", Interpret(src));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>Nor through a function the task uses: it has a copy of that, and of what it captured.</summary>
    [Theory]
    [InlineData("Cast snack's jot.", true)]
    [InlineData("Cast jot on (snack).", true)]
    [InlineData("State cast snack's left.", false)]
    [InlineData("State cast left on (snack).", false)]
    public void TaskCapture_AFunctionThatCastsAMethodOnACapture(string cast, bool refused)
    {
        var src = Carrot.Replace("Define snacks as a series with (snack).", "") + $$"""
            Bind void to run-it, given (the carrot snack-two):
                Define food as snack-two.
                Bind void to nibble:
                    {{cast.Replace("snack", "food")}}
                Done.
                Pull a rabbit.
                    Have rabbit start a task:
                        Cast nibble.
                    Done.
                Done.
                State food's log.
            Done.
            Cast run-it on (snack).
            """;
        if (refused)
            Assert.Contains("this task uses 'nibble', a function that changes 'food' from outside the task",
                Assert.Throws<TypeException>(() => Compile(src)).Message);
        else
            Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    /// <summary>Seen where it stands only in the body of an `If` arm or of a `Judge` arm.</summary>
    [Theory]
    [InlineData("If 1 is 1, cast snack's bite.")]
    [InlineData("Judge 1, where it is: 1, cast snack's bite. Otherwise, state 2. Done.")]
    public void TaskCapture_AMethodCastOnlyInAnArm_IsRefused(string body)
    {
        var src = Carrot + $$"""
            Pull a rabbit.
                Have rabbit start a task:
                    {{body}}
                Done.
            Done.
            State snack's petals.
            """;
        Assert.Contains("this task changes 'snack', which was made outside the task",
            Assert.Throws<TypeException>(() => Compile(src)).Message);
    }

    /// <summary>A function with no name hands on what it mentions, and so one that gives it back only from
    /// the body of an `If` arm or of a `Judge` arm.</summary>
    [Theory]
    [InlineData("If 1 is 1, return row. Return a series of number.")]
    [InlineData("Judge 1, where it is: 1, return row. Otherwise, return a series of number. Done.")]
    public void TaskCapture_HandedOverOnlyInAnArmOfAFunction_IsRefused(string body)
    {
        var src = $$"""
            Bind void to fill, given (the series of number function giver):
                Define given-row as cast giver.
                Insert 9 into given-row.
            Done.
            Define row as a series with (1, 2).
            Pull a rabbit.
                Have rabbit start a task:
                    Cast fill on (a function: {{body}} Done).
                Done.
            Done.
            State row.
            """;
        Assert.Contains("this task changes 'row', which was made outside the task",
            Assert.Throws<TypeException>(() => Compile(src)).Message);
    }

    /// <summary>Nothing outside looks for the change: the two backends agree, and the compiler says it is lost.</summary>
    [Fact]
    public void TaskCapture_AMethodThatChangesWhatNothingReads_IsAccepted()
    {
        const string src = Carrot + """
            State 1.
            Pull a rabbit.
                Have rabbit start a task:
                    Cast (item 1 of snacks)'s bite.
                Done.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── ESC.3b — two more escape holes, found by ASan-sweeping every example ───────────────────
    // examples/concurrency/parallelsum.cufe was a heap-use-after-free. The escape annotation drives two
    // different things — deep-copying the stored VALUE, and redirecting the destination
    // CONTAINER's own growth — but was gated on the value being region-bearing, which only the
    // first needs. A `series of number` living outside a rabbit and appended to inside one had its
    // data buffer reallocated into the rabbit's arena, so it dangled at `Done.` despite every
    // element being a plain value. The loop counts here must exceed the initial capacity (8) so
    // the append actually reallocates — that is the whole bug.

    [Fact]
    public void Esc3_PodSeriesGrownInsideRabbit_SurvivesDone()
    {
        const string src = """
            Define outer as a series of number with ().
            Pull a rabbit.
                Define i as 0.
                While i is less than 12, repeat:
                    Insert i into outer.
                    i becomes i + 1.
                Done.
            Done.
            State outer.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Esc3_PodSeriesPrependedInsideRabbit_SurvivesDone()
    {
        const string src = """
            Define s as a series of number with (99).
            Pull a rabbit.
                Define i as 0.
                While i is less than 12, repeat:
                    Insert i into the start of s.
                    i becomes i + 1.
                Done.
            Done.
            State s.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Esc3_PodMapGrownInsideRabbit_SurvivesDone()
    {
        const string src = """
            Define counts as a map from number to number with ().
            Pull a rabbit.
                Define i as 0.
                While i is less than 12, repeat:
                    In counts, the entry for i becomes i * 2.
                    i becomes i + 1.
                Done.
            Done.
            State the size of counts.
            State counts.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // A map is the only store in the language with TWO escaping operands, and the key half had no
    // annotation at all — a text key built inside a rabbit and put into a longer-lived map was
    // freed at `Done.` while the map still held it.
    [Fact]
    public void Esc3_ArenaTextMapKeyStoredOutward_SurvivesDone()
    {
        const string src = """
            Define store as a map from text to number with ().
            Pull a rabbit.
                Define i as 0.
                While i is less than 12, repeat:
                    Define k as "key" joined to (i converted to text).
                    In store, the entry for k becomes i.
                    i becomes i + 1.
                Done.
            Done.
            State the size of store.
            State store.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── ESC.3 — nonlocal exits out of a rabbit unwind its arena ────────────────────────────────
    // Jumping out of a `Pull a rabbit` used to skip the rabbit's `Done.` arena pop entirely. That
    // was not merely a leak: cufet_arena_top was left one level too high, so it climbed by one on
    // every such exit and, past the 64 slots the stack had then, the next push wrote off the end of
    // the arena array. Each of the four exits below crashed with a SEGV at ~64 iterations before the
    // fix; all four run to 100 here. The stack grows now, so a drift no longer crashes; instead the
    // program ends with an internal error when any region is still open (`cufet_unbalanced`), and a
    // drift fails these on its first iteration.

    // A pull of a module that says `and region` opens an arena as a rabbit does, and its early exits
    // jumped past its pop: the compiler did not count it among the rabbits a jump unwinds. Nothing
    // printed differently, even at 200 exits; the end-of-program check is what sees it (2026-12-12).
    [Theory]
    [InlineData("""
        Bind series of number to build:
            Pull workspace as bench.
                Define inner as a series of number with (1, 2, 3).
                Return inner.
            Done.
            Return a series of number with ().
        Done.
        Define total as 0.
        For each i in the range 1 to 100, repeat:
            Define r as cast build on ().
            total becomes total + the number of r.
        Done.
        State total.
        """)]
    [InlineData("""
        Define t as 0.
        For each i in the range 1 to 100, repeat:
            Pull workspace as bench.
                Define s as a series of number with (1, 2).
                t becomes t + the number of s.
                If i is greater than 0, skip.
            Done.
        Done.
        State t.
        """)]
    [InlineData("""
        Define t as 0.
        While t is less than 1000, repeat:
            Pull workspace as bench.
                Define s as a series of number with (1, 2).
                t becomes t + the number of s.
                If t is greater than 150, stop.
            Done.
        Done.
        State t.
        """)]
    [InlineData("""
        Bind number or failure to risky, given (the number n):
            If n is greater than 0, return a failure "no".
            Return n.
        Done.
        Bind number or failure to relay, given (the number n):
            Pull workspace as bench.
                Define s as a series of number with (n).
                Define got as cast risky on (n) or pass the failure off.
            Done.
            Return 0.
        Done.
        Define t as 0.
        For each i in the range 1 to 100, repeat:
            t becomes t + (cast relay on (i) but on failure 1).
        Done.
        State t.
        """)]
    public void Esc3_ExitOutOfARegionPull_DoesNotDriftArenaDepth(string body)
    {
        string src = "Define object workspace with () and region.\n" + body;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // The arena stack and the handler stack were 64 fixed slots with no check, so a function that
    // calls itself 300 deep, opening a rabbit or a Try at each level, printed 300 interpreted and
    // corrupted the heap compiled (2026-12-12). Both grow now. The interpreter is not the oracle here:
    // inside the test host it has the stack for about 49 levels, not the 65 this needs (the command
    // line has room for 300). Each level adds one, so the answer is the depth.
    [Theory]
    [InlineData("""
            Pull a rabbit.
                Define s as a series of number with (n).
                got becomes (cast deep on (n - 1)) + the number of s.
            Done.
        """)]
    [InlineData("""
            Try to:
                got becomes (cast deep on (n - 1)) + 1.
            Done.
            In case of exception:
                Suppress the exception.
            Done.
        """)]
    public void ARegionOrATryAtEachLevel_OfDeepRecursion_Compiles(string level)
    {
        string src = "Bind number to deep, given (the number n):\n"
                   + "    If n is 0, return 0.\n"
                   + "    Define got as 0.\n"
                   + level + "\n"
                   + "    Return got.\n"
                   + "Done.\n"
                   + "State cast deep on (300).\n";
        Assert.Equal("300", CompileRaw(src).Trim());
    }

    [Fact]
    public void Esc3_ReturnOutOfRabbit_DoesNotDriftArenaDepth()
    {
        const string src = """
            Bind series of number to build:
                Pull a rabbit.
                    Define inner as a series of number with (1, 2, 3).
                    return inner.
                Done.
                return a series of number with ().
            Done.

            Define i as 1.
            Define total as 0.
            While i is less than 100, repeat:
                Define r as Cast build on ().
                total becomes total + the number of r.
                i becomes i + 1.
            Done.
            State total.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Esc3_SkipOutOfRabbit_DoesNotDriftArenaDepth()
    {
        const string src = """
            Define i as 0.
            Define t as 0.
            While i is less than 100, repeat:
                i becomes i + 1.
                Pull a rabbit.
                    Define s as a series of number with (1, 2).
                    t becomes t + the number of s.
                    If i is greater than 0, Skip.
                Done.
            Done.
            State t.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Esc3_FailureGotoOutOfRabbit_DoesNotDriftArenaDepth()
    {
        const string src = """
            Bind text or failure to f:
                return a failure "x" of category "y".
            Done.

            Define i as 0.
            While i is less than 100, repeat:
                i becomes i + 1.
                Try to:
                    Pull a rabbit.
                        Define v as Cast f on ().
                        State v.
                    Done.
                Done.
                In case of failure:
                    Define ignored as 1.
                Done.
            Done.
            State "done".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Esc3_PropagateOutOfRabbit_DoesNotDriftArenaDepth()
    {
        const string src = """
            Bind text or failure to inner:
                return a failure "x" of category "y".
            Done.

            Bind text or failure to outer:
                Pull a rabbit.
                    Define v as Cast inner on () or pass the failure off.
                    return v.
                Done.
                return "".
            Done.

            Define i as 0.
            While i is less than 100, repeat:
                i becomes i + 1.
                Try to:
                    Define r as Cast outer on ().
                    State r.
                Done.
                In case of failure:
                    Define ig as 1.
                Done.
            Done.
            State "done".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // The failure-goto is emitted from four places, not one — a bare fallible call, a bare pipe
    // statement, a failed file write, and a failed `With … open`. Only the first was wired when
    // arenas joined the cleanup family; these two cover the other reachable ones. (They assert on a
    // count rather than the failure message, so the OS's error text never enters the comparison.)
    [Fact]
    public void Esc3_WithOpenFailureOutOfRabbit_DoesNotDriftArenaDepth()
    {
        const string src = """
            Define i as 0.
            While i is less than 100, repeat:
                i becomes i + 1.
                Try to:
                    Pull a rabbit.
                        Define p as "no-such-dir-esc3/f" joined to ".txt".
                        With the file p open for reading as s:
                            Define line as read a line from s.
                        Done.
                    Done.
                Done.
                In case of failure:
                    Define ig as 1.
                Done.
            Done.
            State "done".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void Esc3_FileWriteFailureOutOfRabbit_DoesNotDriftArenaDepth()
    {
        const string src = """
            Define i as 0.
            While i is less than 100, repeat:
                i becomes i + 1.
                Try to:
                    Pull a rabbit.
                        Define p as "no-such-dir-esc3/f" joined to ".txt".
                        Write "hello" to the file p.
                    Done.
                Done.
                In case of failure:
                    Define ig as 1.
                Done.
            Done.
            State "done".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // `Suppress` jumps to the end of its exception handler, so a rabbit opened inside the handler
    // is jumped out of exactly the way `Stop` jumps out of a loop.
    [Fact]
    public void Esc3_SuppressInsideRabbitInHandler_DoesNotDriftArenaDepth()
    {
        const string src = """
            Define i as 0.
            While i is less than 100, repeat:
                i becomes i + 1.
                Try to:
                    Define z as 0.
                    Define bad as 5 / z.
                    State bad.
                Done.
                In case of exception (the exception):
                    Pull a rabbit.
                        Define note as "caught" joined to " it".
                        Suppress the exception.
                    Done.
                Done.
            Done.
            State "done".
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ★ The reason a return MERGES its rabbit's arena outward instead of copying the value into the
    // caller's: the returned value may be the caller's own, and the interpreter shares it. Copying
    // would make `r` a distinct series and print (1, 2) here — a divergence, not an optimization.
    [Fact]
    public void Esc3_ReturnedValueAliasingTheCaller_IsNotCopied()
    {
        const string src = """
            Bind series of number to passthru, given (the series of number s):
                Pull a rabbit.
                    Define ignored as 1.
                    return s.
                Done.
                return a series of number with ().
            Done.

            Define outer as a series of number with (1, 2).
            Define r as Cast passthru on (outer).
            Insert 9 into r.
            State outer.
            State r.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // An I/O failure's message is arena-templated (cufet_arena_msg), so both the goto-to-handler and
    // the propagate-out-of-frame paths must move it outward before unwinding the rabbit it was
    // built in — otherwise the handler reads freed memory. (The EXCMSG fix, on the failure path.)
    [Fact]
    public void Esc3_ArenaTemplatedFailureMessage_SurvivesRabbitUnwind()
    {
        const string src = """
            Bind text or failure to load:
                Pull a rabbit.
                    Define name as "no-such-file-esc3" joined to ".txt".
                    Define v as read all from the file name or pass the failure off.
                    return v.
                Done.
                return "unreached".
            Done.

            Try to:
                Pull a rabbit.
                    Define direct as "no-such-file-esc3-b" joined to ".txt".
                    Define d as read all from the file direct.
                    State d.
                Done.
            Done.
            In case of failure:
                State the message of the failure.
            Done.

            Try to:
                Define r as Cast load on ().
                State r.
            Done.
            In case of failure:
                State the message of the failure.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // Reclamation, not just non-crashing: 20,000 iterations each building a 200-element series
    // inside a rabbit and jumping out of it. Peak RSS stays ~1.7 MB (measured in WSL), so the
    // regions really are being released. LSan cannot see this class — the arena's pointer list is
    // a live global root, so its blocks are "still reachable" — hence the oracle-match plus the
    // manual RSS check rather than a sanitizer assertion.
    [Fact]
    public void Esc3_RepeatedReturnOutOfRabbit_ReclaimsMemory()
    {
        const string src = """
            Bind number to work:
                Pull a rabbit.
                    Define s as a series of number with ().
                    Define j as 0.
                    While j is less than 200, repeat:
                        Insert j into s.
                        j becomes j + 1.
                    Done.
                    return the number of s.
                Done.
                return 0.
            Done.

            Define i as 0.
            Define t as 0.
            While i is less than 20000, repeat:
                t becomes t + Cast work on ().
                i becomes i + 1.
            Done.
            State t.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [LinuxFact]
    public void Esc3_ReturnOutOfRabbitInsideTask_DoesNotDriftArenaDepth()
    {
        // A task body is its own frame with its own thread-local arena stack, so it has the same
        // exit paths — and its result is heap-bridged before the teardown, so the rabbits it
        // returns out of are genuinely reclaimed rather than merged.
        const string src = """
            Pull a rabbit.
                Have rabbit start a task as worker:
                    Pull a rabbit.
                        Define s as a series of number with (1, 2, 3, 4).
                        return the number of s.
                    Done.
                    return 0.
                Done.
                Define r as the awaited result of worker.
                State r.
            Done.
            """;
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    // ── When the compiler emits C that will not build ────────────────────
    //
    // ★ `cufet check --native` reports what the code generator REFUSES, and that is only as good
    // as the generator refusing. It can also emit invalid C and return normally, in which case the
    // check reports the program clean and gcc fails at build time — which is what the Judge
    // grouped-arm bug did. Two things narrow that gap: the generator refuses instead of guessing
    // (EmitMemberAccess has no catch-all any more), and a gcc failure is reported as what it is.

    /// <summary>
    /// A missing `cufet_` function is a version or platform mismatch, not a compiler bug.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⚠⚠ MEASURED TWICE, on 2026-09-13 and 14, and the second time it was this repo's own front
    /// door: `cufet build` at the root with 0.22.0 installed died on `cufet_run_capture` — the
    /// capturing form had only just been written — and reported it as *"★ This is a bug in the
    /// Cufet compiler."* True of the old compiler, useless as a way of saying "yours is out of
    /// date", and it sent two separate investigations after a defect that did not exist.
    /// </para>
    /// <para>
    /// ★ Both halves gcc reads are written by the same compiler, so their DISAGREEING is the
    /// signal: either the halves came from different compilers, or the platform has no
    /// implementation. Every other way gcc can reject generated C really is a compiler bug, and
    /// the test below still pins that message.
    /// </para>
    /// <para>
    /// ⚠ Driven through real gcc rather than a fabricated string, because the thing most likely to
    /// break is gcc's own wording — it quotes with ASCII apostrophes on mingw and U+2018 on most
    /// Linux builds, and a message this reads has to match what the local toolchain actually says.
    /// </para>
    /// </remarks>
    [Fact]
    public void AMissingRuntimeFunction_SaysTheCompilerIsOutOfDate_NotThatItIsBroken()
    {
        var cPath   = Path.Combine(TestScratch.Root, "cufet-" + Guid.NewGuid().ToString("N")) + ".c";
        var binPath = Path.Combine(TestScratch.Root, "cufet-" + Guid.NewGuid().ToString("N")) + (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : "");
        try
        {
            // Calling a `cufet_` helper the runtime never defined — what a program built by an
            // older compiler looks like from here.
            File.WriteAllText(cPath, "int main(void) { return cufet_not_in_this_runtime(); }\n");
            var e = Assert.Throws<CompilerException>(() => new GccInvoker().Compile(cPath, binPath));

            Assert.Contains("cufet_not_in_this_runtime", e.Message);   // it names the function
            Assert.Contains("older than the source", e.Message);       // and the likely cause
            Assert.Contains("no implementation on this platform", e.Message);  // and the other one
            Assert.DoesNotContain("★ This is a bug in the Cufet compiler", e.Message);
        }
        finally
        {
            try { File.Delete(cPath); } catch { }
            try { File.Delete(binPath); } catch { }
        }
    }

    /// <remarks>
    /// ⚠⚠ THE LINK HALF, and it is the one that decided the ORDER of the checks. A link error names
    /// the OBJECT file, not the .c — so `undefined reference to 'cufet_…'` never mentions the
    /// generated file, and the "nothing points inside the generated file, so it is your toolchain"
    /// arm would have swallowed it whole. That arm now runs after this one.
    /// </remarks>
    [Fact]
    public void ARuntimeFunctionDeclaredButNeverDefined_IsTheSameAnswer()
    {
        var cPath   = Path.Combine(TestScratch.Root, "cufet-" + Guid.NewGuid().ToString("N")) + ".c";
        var binPath = Path.Combine(TestScratch.Root, "cufet-" + Guid.NewGuid().ToString("N")) + (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : "");
        try
        {
            // Declared, so the COMPILE succeeds and the linker is what complains.
            File.WriteAllText(cPath,
                "int cufet_declared_but_absent(void);\n" +
                "int main(void) { return cufet_declared_but_absent(); }\n");
            var e = Assert.Throws<CompilerException>(() => new GccInvoker().Compile(cPath, binPath));

            Assert.Contains("cufet_declared_but_absent", e.Message);
            Assert.Contains("older than the source", e.Message);
            Assert.DoesNotContain("problem with the toolchain", e.Message);
        }
        finally
        {
            try { File.Delete(cPath); } catch { }
            try { File.Delete(binPath); } catch { }
        }
    }

    [Fact]
    public void GccFailureOnGeneratedC_IsReportedAsACompilerBug()
    {
        // Everything gcc reads was written by cufet, so an error inside that file is never the
        // author's to fix. Standing in for a code-generator defect with C that cannot compile.
        var cPath = Path.Combine(TestScratch.Root, "cufet-" + Guid.NewGuid().ToString("N")) + ".c";
        var binPath = Path.Combine(TestScratch.Root, "cufet-" + Guid.NewGuid().ToString("N")) + (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : "");
        try
        {
            File.WriteAllText(cPath, "int main(void) { struct { int a; } s; return s.nope; }\n");
            var e = Assert.Throws<CompilerException>(() => new GccInvoker().Compile(cPath, binPath));

            Assert.Contains("bug in the Cufet compiler", e.Message);
            Assert.Contains("not in your program", e.Message);
            Assert.Contains("emit-c", e.Message);          // how to get the C to report it with
            Assert.Contains("nope", e.Message);            // gcc's own words are still there
        }
        finally
        {
            try { File.Delete(cPath); } catch { }
            try { File.Delete(binPath); } catch { }
        }
    }

    /// <summary>
    /// A stash stored where it outlives the rabbit that buried it is REFUSED, not copied.
    /// </summary>
    /// <remarks>
    /// ⚠ Pinned because `IsRegionBearing` — which decides the escape ANNOTATION — answered `false`
    /// for a stash until it was given an arm, while the closure a stash lowers to answers `true`.
    /// Nothing broke, because this refusal catches the program first; the pin is what keeps that
    /// true. If a future change ever turned this into an escape COPY it would be silently wrong:
    /// copying the closure struct copies two pointers, and the environment it points at is exactly
    /// the thing the dead rabbit took with it.
    /// </remarks>
    [Fact]
    public void AStashOutlivingItsRabbit_IsRefusedRatherThanCopied()
    {
        const string src = """
            Bind number to counting-from, given (the rabbit helper, the number first-value):
                Define next as first-value.
                Repeat:
                    Have helper bury next.
                    The next becomes next + 1.
                Until false.
            Done.

            Define keeper as a series of stash of number.
            Pull a rabbit as inner.
                Insert (cast counting-from on (inner, 1)) into keeper.
            Done.
            State unbury (item 1 of keeper).
            """;
        var ex = Assert.Throws<TypeException>(() => Compile(src));
        Assert.Contains("of the 'Pull' it was made inside", ex.Message);
    }
}
