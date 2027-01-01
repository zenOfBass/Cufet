using Xunit;
using Xunit.Abstractions;
using static Cufet.Compiler.Tests.LexerParityTests;

namespace Cufet.Compiler.Tests;

/// <summary>One program of `self-hosting/Cufet/`, built once for every test that runs it compiled.</summary>
public abstract class CompiledFrontEnd : IDisposable
{
    private readonly string _dir;
    public string Exe { get; }

    protected CompiledFrontEnd(string entry)
    {
        _dir = Directory.CreateTempSubdirectory($"cufet-{entry}-build-").FullName;
        Exe = BuildCopy(entry, _dir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }
}

public sealed class CompiledCufetParser() : CompiledFrontEnd("parser");

/// <summary>
/// The parser written in Cufet (`self-hosting/Cufet/parser/parser.cufe`) builds the same tree as the one in
/// C#, and refuses what it refuses in the same words at the same place.
/// </summary>
/// <remarks>
/// <para>
/// ★★ THE ANSWER KEY IS <c>src/Interpreter/Parser.cs</c> ITSELF. Its tree is printed as an
/// S-expression — <c>(TypeName field field …)</c>, one line per top-level statement — by reflection
/// over each node's constructor (<see cref="ParserTreePrinter"/>), and a refusal as <c>error</c> and
/// its message. The Cufet parser prints the same text, and each file is compared line by line.
/// </para>
/// <para>
/// ★★ REFUSALS ARE COMPARED ON BROKEN PROGRAMS MADE FROM WORKING ONES — every corpus file cut off
/// at a token and with a token deleted (<see cref="SourceMutations"/>) — and on a hand-written list
/// for what no mutation of the corpus reaches. Refusals are the language's distinguishing feature,
/// so a parser that builds the right trees and refuses differently would not be a replacement.
/// </para>
/// <para>
/// ⚠ What is printed is what the PARSER built. Properties the checker fills in afterwards are not
/// constructor fields and never appear.
/// </para>
/// </remarks>
public class ParserParityTests(ITestOutputHelper output, CompiledCufetParser compiled)
    : IClassFixture<CompiledCufetParser>
{
    /// <summary>How many corpus files the Cufet parser must parse. Raised as it grows; never lowered.</summary>
    private const int ParsedFloor = 100;

    /// <summary>The same, for the interpreted run's sample.</summary>
    private const int SampleFloor = 5;

    // ── The comparison ──────────────────────────────────────────────────────

    internal static (int Parsed, List<string> Problems, List<string> Unsupported) Compare(
        Dictionary<string, List<string>> got, IEnumerable<(string Name, string Source)> files)
    {
        int parsed = 0;
        var problems = new List<string>();
        var unsupported = new List<string>();
        foreach (var (name, source) in files)
        {
            if (!got.TryGetValue(name, out var have))
            {
                problems.Add($"{name}: the Cufet parser printed nothing for it");
                continue;
            }
            if (have.Count > 0 && have[0].StartsWith("unsupported\t", StringComparison.Ordinal))
            {
                unsupported.Add($"{name}\t{have[0]["unsupported\t".Length..]}");
                continue;
            }
            var want = ParserTreePrinter.Expected(source);
            int before = problems.Count;
            for (int i = 0; i < Math.Max(want.Count, have.Count); i++)
            {
                string w = i < want.Count ? want[i] : "<no more statements>";
                string h = i < have.Count ? have[i] : "<no more statements>";
                if (w == h) continue;
                problems.Add($"{name}, line {i + 1}:\n    C#:    {Clip(w, h)}\n    Cufet: {Clip(h, w)}");
                break;
            }
            if (problems.Count == before) parsed++;
        }
        return (parsed, problems, unsupported);
    }

    /// <summary>A long line, cut to show where it first differs from the other.</summary>
    private static string Clip(string line, string other)
    {
        int at = 0;
        while (at < line.Length && at < other.Length && line[at] == other[at]) at++;
        int from = Math.Max(0, at - 60);
        return (from > 0 ? "…" : "") + line[from..Math.Min(line.Length, at + 120)];
    }

    /// <summary>Compares, reports what is not yet parsed, and holds the floor.</summary>
    private void Check(Dictionary<string, List<string>> got, IReadOnlyList<(string, string)> files, int floor, string how)
    {
        var (parsed, problems, unsupported) = Compare(got, files);

        output.WriteLine($"{how}: {parsed} of {files.Count} agree; {unsupported.Count} not yet:");
        foreach (var line in unsupported) output.WriteLine("    " + line);

        Assert.True(problems.Count == 0,
            $"{problems.Count} of {files.Count} differ {how}:\n{string.Join("\n", problems.Take(20))}");
        Assert.True(parsed >= floor,
            $"only {parsed} agree {how}, and the floor is {floor}. Not yet:\n{string.Join("\n", unsupported)}");
    }

    private static List<(string, string)> WithSources(IEnumerable<string> names) =>
        names.Select(n => (n, File.ReadAllText(Path.Combine(RepoRoot, n)))).ToList();

    /// <summary>Writes each source to a temporary directory and runs the compiled parser over them.</summary>
    private Dictionary<string, List<string>> RunOnSources(IReadOnlyList<(string Name, string Source)> sources, string label)
    {
        var dir = Directory.CreateTempSubdirectory($"cufet-parser-{label}-").FullName;
        try
        {
            foreach (var (name, source) in sources) File.WriteAllText(Path.Combine(dir, name), source);
            var got = new Dictionary<string, List<string>>();
            // In batches: a Windows command line has a length limit.
            foreach (var batch in sources.Select(s => s.Name).Chunk(200))
                foreach (var (k, v) in ByFile(Run(compiled.Exe, batch, dir))) got[k] = v;
            return got;
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    // ── Trees ───────────────────────────────────────────────────────────────

    [Fact]
    public void TheCompiledParser_BuildsTheSameTreeAsCSharp_ForEveryFile()
    {
        var files = Corpus();
        Assert.True(files.Count >= 80, $"only {files.Count} Cufet files found under {RepoRoot}");
        Check(ByFile(Run(compiled.Exe, files, RepoRoot)), WithSources(files), ParsedFloor, "compiled");
    }

    /// <remarks>
    /// ⚠ A SAMPLE, every fifth file, and deliberately so. Interpreted, the whole corpus takes about
    /// two minutes — a third of the suite again — while the compiled run covers every file in
    /// seconds. What this one adds is the other backend running the same parser.
    /// ★ Every 25th file since 2026-10-06 — six; at every fifth it was still 259 s, the second
    /// slowest test in the suite, for a claim a handful of files makes as well.
    /// </remarks>
    [Fact]
    public void TheInterpretedParser_BuildsTheSameTree_OnASampleOfTheCorpus()
    {
        var files = Corpus().Where((_, i) => i % 25 == 0).ToList();
        Assert.True(files.Count >= 5, $"only {files.Count} Cufet files in the sample");

        var got = ByFile(Run(CufetExe, [EntryPath("parser"), .. files], RepoRoot));
        Check(got, WithSources(files), SampleFloor, "interpreted");
    }

    // ── Refusals ────────────────────────────────────────────────────────────

    /// <remarks>
    /// ⚠ TWO mutations per file, about four hundred programs, and not more: the compiled parser
    /// takes around sixty milliseconds a file, so the forty-per-file sweep this was checked against
    /// (every one agreeing) takes minutes and stays a scratch tool. Positions are spread evenly
    /// across each file, so these two land in different places in every one of them.
    /// </remarks>
    [Fact]
    public void BrokenPrograms_AreRefusedTheSameWay_CutShortOrMissingAToken()
    {
        var mutants = new List<(string, string)>();
        foreach (var name in Corpus())
        {
            string flat = name.Replace('/', '_').Replace(".cufe", "");
            foreach (var (suffix, source) in SourceMutations.Of(File.ReadAllText(Path.Combine(RepoRoot, name)), 2))
                mutants.Add(($"{flat}__{suffix}.cufe", source));
        }
        Assert.True(mutants.Count >= 300, $"only {mutants.Count} mutants");
        // ★ Most of them must be refusals, or this is comparing trees again under another name.
        int refused = mutants.Count(m => ParserTreePrinter.Expected(m.Item2)[0].StartsWith("error\t"));
        Assert.True(refused >= mutants.Count / 2, $"only {refused} of {mutants.Count} mutants are refused");

        // ★ The error-message audit, made continuous (ROADMAP, "Ongoing"). MEASURED 2026-11-23:
        // 699 of 1,040 refusals of broken examples named the parser's token kinds — `got Eof ""`,
        // `got NumberKw "number"`, `expected RBrace` — before the template was reworded. A refusal
        // a reader sees must not name one again; the parity check below holds the Cufet parser to
        // the same words, so this one guard covers both.
        var leaking = mutants
            .Select(m => (m.Item1, Said: ParserTreePrinter.Expected(m.Item2)[0]))
            // ⚠ Quoted text is the PROGRAM's, not the message's: the self-hosted parser's own
            // source quotes back `"FunctionKw"` and `'Identifier'`, and those are its words.
            .Where(m => m.Said.StartsWith("error\t")
                     && TokenKindNamed.IsMatch(System.Text.RegularExpressions.Regex.Replace(m.Said, @"'[^']*'|""[^""]*""", "_")))
            .Select(m => $"{m.Item1}: {m.Said}")
            .ToList();
        Assert.True(leaking.Count == 0,
            "these refusals name the parser's token kinds:\n  " + string.Join("\n  ", leaking.Take(20)));

        Check(RunOnSources(mutants, "mutants"), mutants, mutants.Count, "on broken programs");
    }

    /// <summary>A token kind's name where a reader would see it: `got Eof`, `NumberKw`, `RBrace`.</summary>
    private static readonly System.Text.RegularExpressions.Regex TokenKindNamed = new(
        @"\bgot [A-Z]\w*\b|\b\w+Kw\b|\b(Eof|Identifier|InterpolOpen|StringPiece|LParen|RParen|LBrace|RBrace|Possessive)\b"
      + @"|expected (expression|statement keyword)\b");

    /// <summary>Refusals no cut or deletion of the corpus reaches.</summary>
    private static readonly string[] Refused =
    [
        "Define answer as read a line from the input but void is \"\" converted to number but void is 0.",
        "Define x as 1.\nState x but on failure 2 but void is 3.",
        // Comparisons in words Cufet doesn't use, the two stand-ins, and a second thing on a pull (2026-12-27).
        "Define hops as 3.\nIf hops is more than 2, state \"yes\".",
        "Define hops as 3.\nIf hops is at least 2, state \"yes\".",
        "Define hops as 3.\nIf hops is at most 2, state \"yes\".",
        "Define hops as 3.\nIf hops is 2 or greater, state \"yes\".",
        "Define hops as 3.\nIf hops is greater than or equal to 2, state \"yes\".",
        "Define hops as 3.\nIf hops is less than or equal to hops, state \"yes\".",
        "Define hops as 3.\nIf hops is fewer than 2, state \"yes\".",
        "Define hops as 3.\nIf hops is no more than 2, state \"yes\".",
        "Define hops as 3.\nIf hops is no less than hops + 1, state \"yes\".",
        "Define hops as 3.\nIf hops is not at least 2, state \"yes\".",
        "Define hops as 3.\nIf hops is not more than 2, state \"yes\".",
        "Define hops as 3.\nIf hops is bigger than 2, state \"yes\".",
        "Define hops as 3.\nIf hops is equal to 2, state \"yes\".",
        "Define hops as 3.\nIf hops is not greater than or equal to 2, state \"yes\".",
        "Define hops as 3.\nIf hops is more, state \"yes\".",
        "Define hops as 3.\nState hops is at least 2.\nWhile hops is more than 0, repeat:\n    State 1.\nDone.",
        "Define n as 1.\nDefine garden as a map with (\"wall\": 3).\nState the entry for \"gate\" in garden but void 0.",
        "Define n as 1.\nDefine garden as a map with (\"wall\": 3).\nState the entry for \"gate\" in garden but void n + 1.",
        "Bind number or failure to dig, given (the text spot):\n    If spot is \"wall\", return a failure \"stones\".\n    Return 20.\nDone.\nState cast dig on (\"wall\") but on failure is 0.",
        "Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nDefine object grace with module:\n    Bind number to nap, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper, and grace.\n    State 1.\nDone.",
        "Pull a rabbit as anna, and a rabbit as ben.\n    State 1.\nDone.",
        "Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nDefine object grace with module:\n    Bind number to nap, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper as h and grace as g.\n    State 1.\nDone.",
        "Pull a book on math, and chance.\n    State 1.\nDone.",
        "Pull a book on math, and a book on chance.\n    State 1.\nDone.",
        "Pull a rabbit, and a book on math.\n    State 1.\nDone.",
        "Pull a book on math, and a rabbit.\n    State 1.\nDone.",
        "Bind number or failure to dig, given (the text spot):\n    If spot is \"wall\", return a failure \"stones\".\n    Return 20.\nDone.\nTry to:\n    State cast dig on (\"wall\").\nDone.\nIn case of failure:\n    the failure's message becomes \"x\".\nDone.\n",
        // `with` or `as` starts what an object says about itself, and `and` carries it on (2026-12-27).
        "Define object kit and module.",
        "Define object kit and a module:\n    Bind number to n, 1.\nDone.",
        "Define object kit and as a person.",
        "Define object kit and (the text name).",
        "Define object kit and",
        "Define object kit with",
        "Define object kit with (the text name) with module.",
        "Define object kit with greeter with a module.",
        "Define object kit with (the text name) as a person.",
        "Define object kit as a person with (the text name).",
        "Define object kit with module with (the text name).",
        "Define object kit as a person as a dog.",
        "Define object kit with text name.",
        "Define object kit with the text name, the number age.",
        "Define object kit with name, age.",
        "Define object kit with age as number.",
        "Define object kit with as a person.",
        "Define object kit with 5.",
        "Define object kit as (the text name).",
        "Define object kit with greeter:\n    Define object inner with (the number x).\nDone.",
        // A hole's spellings stay out of an ordinary `given` (2026-11-05).
        "Bind number to f, given (the number function next unto walker):\n    Return 1.\nDone.\n",
        "Bind number to f, given (the number or failure function next):\n    Return 1.\nDone.\n",
        // The lexer, in its own two shapes.
        "State \"never closed.",
        "State 1 # 2.",
        "Define Total as 1.",
        "Add 4 to scores.",
        "Define x as 0b12.",
        "State alice'x.",
        // A reserved word where a name belongs, and a name used like a call or a field.
        "Define path as 1.",
        "For each path in a series with (1), state 1.",
        "Define total as 1.\nState total(4).",
        "Define total as 1.\nState total of (4, 5).",
        "Define total as 1.\nState total of alice.",
        "Pull a book on collections.\n    Define chase as 5.\nDone.",
        // `=` where `as` or `becomes` belongs.
        "Define x = 3.",
        "Define x as 1.\nx = 3.",
        // Inline bodies.
        "Bind number to f, return 5.",
        "Bind number to f, state 5.",
        "Bind void to g, 5 + 1.",
        // Blocks left open, by the file ending or by the next arm.
        "If true:\n    State 1.\n",
        "If true:\n    State 1.\nOtherwise:\n    State 2.\nDone.",
        "Try to:\n    State 1.\n",
        "Try to:\n    State 1.\nDone.\nIn case of failure:\n    State 2.\n",
        "Bind void to g:\n    State 1.\n",
        "For each n in a series with (1), repeat:\n    State n.\n",
        "Bind number to f, given (the number n):\n    Return n.\n",
        // Loops and functions.
        "Stop.",
        "Return 5.",
        "State 1 is more than 2.",
        "Define x as 1.\nJudge x, where it is:\nDone.",
        // Patterns, reported at the `[`.
        "Pull a book on regex.\n    Define regex r as [a{3,1}].\nDone.",
        "Pull a book on regex.\n    Define regex r as [(?=a)b].\nDone.",
        "Pull a book on regex.\n    Define regex r as [[z-a]].\nDone.",
        "Pull a book on regex.\n    Define regex r as [a|].\nDone.",
        "Pull a book on regex.\n    Define regex r, given (the text t), as [a].\nDone.",
        // Cufet held inside Cufet, reported where the block sits.
        "Pull a book on cufet.\n    Define cufet held as [\n        State.\n    ].\nDone.",
        // Two interfaces supplying one default.
        "Define interface shouter for the text function shout.\n"
      + "Define interface talker for the text function shout.\n"
      + "Bind text to shout unto shouter, \"a\".\n"
      + "Bind text to shout unto talker, \"b\".\n"
      + "Define object hare with (the text name) and shouter and talker.",
        // A value arm in the spelling that used to say `It is` again — and a name where only a
        // value can go, after `or`.
        "Define command as \"cd\".\nJudge command, where it is:\n    It is \"cd\", state \"change directory\".\n    Otherwise, state \"else\".\nDone.",
        "Define command as \"cd\".\nJudge command, where it is:\n    \"cd\" or other, state \"same\".\n    Otherwise, state \"else\".\nDone.",
        // An interface in the order it was declared in before 2026-10-31.
        "Define greeter as an interface for the text function greet, given (the text name).",
        // A line without its period, reported at that line: past blank lines, at a `Done`, at the
        // end of the file, and the same-line extra word that keeps the plain wording (2026-11-22).
        "State \"Hi\"\n\n\nState \"There\".",
        "If 2 is 2:\n    State \"a\".\nDone\nState \"b\".",
        "State \"Hi\"",
        "State 2 3.",
        // Names joined with a dot, and `then` for `than` (2026-12-29).
        "Define plan as 3.\nState plan.row.",
        "Define plan as 3.\nplan.row becomes 4.",
        "Define plan as 3.\nThe plan.row becomes 4.",
        "Define plan as 3.\nState \"x {plan.row}\".",
        "Define friends as 3.\nfriends.append(4).",
        "Define x as 5.\nIf x is greater then 3, state 1.",
        "State plan.row.\nState 2.",
        "Define x as 5.\nIf x is less Then 3, state 1.",
        "x. y.",
        // The same, and a missing colon, above a line that starts with an article, which is read past (2026-12-28).
        "Define hops as 0\nThe hops becomes hops + 1.",
        "Define hops as 0.\nState hops\n\nThe hops becomes 2.",
        "Define egg as 0\nAn egg becomes 2.",
        "Define hops as 0.\nWhile hops is less than 3, repeat\n    The hops becomes hops + 1.\nDone.",
        "Define hops as 0.\nState hops\nThe",
        "Define hops as 0.\nState 2 the hops.",
        // A lexer refusal ending in a question takes no full stop after it (2026-11-22).
        "Stat \"Hello\".",
        // A name with a space in it, where `.`, `becomes` or `as` belonged — and `is` for
        // `becomes`, which is not taken for one (2026-11-22).
        "Define big answer as 7.\nState big answer.",
        "Define answer as 7.\nThe my answer become 8.",
        "Define my number as 7.",
        "Define hops as 1.\nThe hops is hops + 1.",
        "Define hops as 1.\nThe hops as 5.",
        "Define xs as a series of number with (1, 2).\nItem 1 of xs is 5.",
        "Define hops as 1.\nBind void to g, hops is 5.",
        // An arm's question with neither a comma nor a colon: on the line, past it, at the end of
        // the file, after a skipped `the`, and `then` (2026-11-22).
        "Define hops as 5.\nIf hops is greater than 3 state \"Rest!\".",
        "Define hops as 5.\nIf hops is greater than 3, state \"Rest!\".\nOtherwise state \"Go\".",
        "Define hops as 5.\nIf hops is greater than 3\n    State \"Rest!\".\nDone.",
        "Define hops as 5.\nIf hops is greater than 3",
        "Define hops as 5.\nIf hops is greater than 3 the hops becomes 1.",
        "Define hops as 5.\nIf hops is greater than 3 then state \"Rest!\".",
        // A lowercase `else`, a name to the lexer, told Cufet's word only once refused (2026-11-22).
        "If true, state \"a\".\nelse, state \"b\".",
        "If true, state \"a\".\nelsif true, state \"b\".",
        // An `Otherwise` no `If` took (2026-11-22).
        "Otherwise, state \"Go\".",
        "Define hops as 5.\nIf hops is 5, state \"a\".\nState \"between\".\nOtherwise, state \"b\".",
        // The messages the old template garbled (2026-11-23).
        "Define p as a record with (the name \"a\", 3).",
        "Define p as a record with (the name \"a\",",
        "Define object box with (the number size, text).",
        "Define object box with (the number size,",
        "If true:\nDone.",
        "Repeat:\nUntil true.",
        "Define object box with (the number size):\n    State 1.\nDone.",
        "Define object box with (the number size):\n    Define object lid with (the number size).\nDone.",
        "Define object box with (the number size with 3).",
        "Define r as run \"x\" with 3.",
        "Define x as a series of.",
        // The rest of the tutorial's list (2026-11-22).
        "Define hops as 5.\nIf hops is greater 3, state \"a\".",
        "Define hops as 5.\nIf hops greater than 3, state \"a\".",
        "Define hops as 0.\nWhile hops is less than 3, repeat:\n    The hops becomes hops + 1.",
        "Define hops as 0.\nRepeat:\n    The hops becomes hops + 1.\nDone.",
        "Bind void to greet:\n    State \"hi\".\nDone.\ngreet.",
        "Bind text to cheer, given (the number x):\n    If x is greater than 3, \"Rest!\".\n    Return \"Go\".\nDone.",
        "If true, 3.",
        "Bind number to triple, given (the number n):\n    Return n * 3.",
        "Define hops as 5.\nIf hops is 5, then state \"a\".",
        "Try to\n    State \"hi\".\nDone.",
        "Define xs as a series of number with (1).\nFor each n in xs, repeat\n    State n.\nDone.",
        "Define hops as 0.\nWhile hops is less than 3 repeat:\n    The hops becomes hops + 1.\nDone.",
        // A missing name, not a taken one; and a Judge arm with a hole; and a value in an object body (2026-11-27).
        "Define a as 1.",
        "Define the range as 1.",
        "Bind number to hof, given (the number function given (the number)):\n    Return 1.\nDone.",
        "Define x as \"hi\".\nJudge x, where it is:\n    \"{x}\", state 1.\n    Otherwise, state 2.\nDone.",
        "Define object box with (the number size):\n    Define y as 2.\nDone.",
        // A name alone; and a period or colon missing after text that runs across lines (2026-11-27).
        "Define hops as 2.\nhops.",
        "State \"one\ntwo\"\nState 3.",
        "State \"one\ntwo\"",
        "State \"one\ntwo\" State 3.",
        "State <<one\ntwo>>\nState 3.",
        "If \"a\nb\" is \"c\"\n    State 1.\nDone.",
        "If true:\n    State \"a\nb\"\nDone.",
        // A loop around where a function with no name is written is not around where it runs (2026-12-10).
        "Define c as 0.\nWhile c is less than 2, repeat:\n    c becomes c + 1.\n    Define g as a function given (the series of number q):\n        Stop.\n    Done.\nDone.\n",
        "Define c as 0.\nWhile c is less than 2, repeat:\n    c becomes c + 1.\n    Define g as a function given (the series of number q):\n        Skip.\n    Done.\nDone.\n",
        // In a hole: a field read missing its `the`, a call with brackets, and the closing brace
        // named rather than 'interpolholeclose' (2026-12-23).
        "Define plan as a record with (the row 3, the hops 12).\nState \"Row {row of plan}.\".",
        "Define x as 1.\nState \"It is {area(4, 5)}.\".",
        "State \"{1 2}\".",
        // A name's type said where only the name goes, and the slips next to that (2027-01-01).
        "State the number total.",
        "State 1 + the number total.",
        "State \"{the number total}\".",
        "State the text t.",
        "State the series scores.",
        "State the series of numbers scores.",
        "If the number total is 1, state \"y\".",
        "Insert the number total into scores.",
        "Insert 3 into the series scores.",
        "For each n in the series of numbers scores, state n.",
        "State cast twice on (the number total).",
        "State the first of the series scores.",
        "State the fact ready.",
        "Define object cat with (the number age).\nDefine tom as a new cat { the age 3 }.\nState the cat tom.",
        "State the big total.",
        "State a seris with (1, 2).",
        "State a series wih (1, 2).",
        "For each number n xs, state n.",
        "For each number n of xs, state n.",
        "For each (number or text) n of xs, state n.",
        "For each text t of xs, state t.",
        "For each number in xs, state number.",
        "For each big n of xs, state n.",
        "Increment the number total 5.",
        "Increment the number tom's age by 1.",
        "The number total is 5.",
        "The number total = 5.",
        "The number total become 5.",
        "The number becomes 5.",
        "The number big total becomes 5.",
        "The number tom's age becomes 5.",
        "The number row of r becomes 5.",
        "The text name of r becomes \"x\".",
        "For each text a b in xs, state a.",
        "Increment the number row of r by 5.",
        "Number tom's age becomes 5.",
        "The number item 1 of xs becomes 5.",
        "The text note is \"x\".",
        "The text note as \"x\".",
        "The text tom's name becomes \"x\".",
        "The series of numbers scores is 5.",
        "(5).",
        "The text fixed.",
        "Define object cat with (the number age).\nDefine tom as a new cat { the age 3 }.\nThe cat tom's age becomes 4.",
        "State cast the function twice on (2).",
        "Return the number n.",
        "Define the text fixed.",
        // A parameter list with no `given` in front of it, or another word there (2027-01-01).
        "Bind void to hop, (the number total):\n    State total.\nDone.",
        "Bind void to hop (the number total):\n    State total.\nDone.",
        "Bind text to hop, (the number total):\n    Return \"a\".\nDone.",
        "Bind number to hop, (the series of numbers days):\n    Return 1.\nDone.",
        "Bind number to hop, (the number total), total * 2.",
        "Bind void to hop, (the number total, the void function next given (the number)):\n    State total.\nDone.",
        "Bind void to hop, with (the number total):\n    State total.\nDone.",
        "Bind void to hop, givn (the number total):\n    State total.\nDone.",
        "Bind void to hop on (the number total):\n    State total.\nDone.",
        "Bind void to hop, for (the number total), state total.",
        "Define object carrot with (the number size):\n    Bind void to hop, (the number by):\n        One's size becomes one's size + by.\n    Done.\nDone.",
        "Define object carrot with (the number size).\nBind making a carrot to hop, (the number size):\n    Return a new carrot { the size size }.\nDone.",
        // And what is not one: a list that never closes, one that goes nowhere, and a comma alone missing.
        "Bind void to hop, (the number total:\n    State total.\nDone.",
        "Bind void to hop, (the number total)",
        "Bind void to hop given (the number total):\n    State total.\nDone.",
        "Bind number to half, (10 / 2) 3.",
    ];

    [Fact]
    public void EveryHandWrittenRefusal_IsGivenAtTheSamePlaceInTheSameWords()
    {
        var sources = Refused.Select((s, i) => ($"refused-{i + 1}.cufe", s)).ToList();
        // ⚠ Each has to be a refusal on the C# side too, or the case tests nothing.
        foreach (var (name, source) in sources)
            Assert.True(ParserTreePrinter.Expected(source)[0].StartsWith("error\t"), $"{name} is not refused by C#: {source}");
        Check(RunOnSources(sources, "refused"), sources, sources.Count, "on hand-written refusals");
    }
}
