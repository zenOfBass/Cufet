using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Xunit;

namespace Cufet.Compiler.Tests;

/// <summary>
/// The lexer written in Cufet (`self-hosting/Cufet/lexer/`) gives the same tokens as the one in C#.
/// </summary>
/// <remarks>
/// <para>
/// ★★ THE ANSWER KEY IS <c>src/Lexer/Lexer.cs</c> ITSELF, called in-process. The Cufet lexer prints
/// one line per token — type, line, column, lexeme — and each file's lines are compared with the
/// same lines built from <c>new Lexer(source).Tokenize()</c>. A mismatch names the file and the first
/// token that differs, not the whole stream.
/// </para>
/// <para>
/// ⚠ COLUMNS: the C# lexer counts UTF-16 units and Cufet counts characters, so a character outside
/// the Basic Multilingual Plane pushes every later C# column on its line one further. The C# side is
/// converted here rather than the Cufet side taught to count wrongly. It is a difference in how the
/// two languages NUMBER a line, not in where a token is.
/// </para>
/// <para>
/// ⚠ A test that can vanish is not a test: every comparison asserts a floor on how many files it
/// compared, and the refusals assert that the C# lexer really did refuse each broken source.
/// </para>
/// </remarks>
public class LexerParityTests
{
    internal static readonly string RepoRoot = FindRepoRoot();

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Cufet.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? "";
    }

    internal static string CufetExe => Path.Combine(
        RepoRoot, "src", "App", "bin", "Debug", "net10.0",
        "Cufet.App" + (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : ""));

    /// <summary>The project the front end written in Cufet lives in — its blueprint draws the tree.</summary>
    internal static string SelfHostingDir => Path.Combine(RepoRoot, "self-hosting");

    /// <summary>One entry of the front end, relative to the repository root.</summary>
    internal static string EntryPath(string entry) => $"self-hosting/Cufet/{entry}/{entry}.cufe";

    /// <summary>
    /// Copies the self-hosting project — its blueprint AND its folders — into <paramref name="dir"/>,
    /// builds one entry there, and gives back the executable.
    /// </summary>
    /// <remarks>
    /// ⚠ The blueprint is copied, not faked: it draws the tree that folds `lexer/`, `parser/` and
    /// `checker/` into one namespace, and without it the copy would be three walls.
    /// </remarks>
    internal static string BuildCopy(string entry, string dir)
    {
        foreach (var f in Directory.GetFiles(SelfHostingDir, "*.cufe", SearchOption.AllDirectories))
        {
            var to = Path.Combine(dir, Path.GetRelativePath(SelfHostingDir, f));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(f, to);
        }
        Run(CufetExe, ["build", Path.Combine("Cufet", entry, entry + ".cufe")], dir);
        return Path.Combine(dir, "Cufet", entry,
            entry + (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".exe" : ""));
    }

    /// <summary>Every Cufet file in the repository, relative to its root, with forward slashes.</summary>
    internal static List<string> Corpus() =>
        new[] { "examples", "tools", "self-hosting", Path.Combine("src", "Interpreter", "Prelude") }
            .Select(d => Path.Combine(RepoRoot, d))
            .Where(Directory.Exists)
            .SelectMany(d => Directory.GetFiles(d, "*.cufe", SearchOption.AllDirectories))
            .Select(f => Path.GetRelativePath(RepoRoot, f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .ToList();

    // ── The C# side ─────────────────────────────────────────────────────────

    /// <summary>What the Cufet lexer should print for <paramref name="source"/>.</summary>
    private static List<string> Expected(string source)
    {
        var lines = source.Split('\n');
        try
        {
            return new Cufet.Lexer.Lexer(source).Tokenize()
                .Select(t => $"{t.Type}\t{t.Line}\t{CodePointColumn(lines, t.Line, t.Column)}\t{Escaped(t.Lexeme)}")
                .ToList();
        }
        catch (Cufet.Lexer.LexerException e)
        {
            return [$"error\t{e.Line}\t{CodePointColumn(lines, e.Line, e.Column)}\t{e.Detail}"];
        }
    }

    /// <summary>A UTF-16 column, counted in characters instead.</summary>
    private static int CodePointColumn(string[] lines, int line, int column)
    {
        if (line - 1 >= lines.Length) return column;
        string text = lines[line - 1];
        int pairs = 0;
        for (int i = 0; i + 1 < text.Length && i < column - 1; i++)
            if (char.IsHighSurrogate(text[i]) && char.IsLowSurrogate(text[i + 1])) pairs++;
        return column - pairs;
    }

    private static string Escaped(string lexeme) =>
        lexeme.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t").Replace("\r", "\\r");

    // ── The Cufet side ──────────────────────────────────────────────────────

    /// <summary>How long one run of a self-built tool over a whole batch of files may take.</summary>
    private const int BatchTimeoutMs = 30 * 60_000;

    internal static string Run(string exe, IEnumerable<string> arguments, string workingDirectory) =>
        Run(exe, arguments, workingDirectory, out _);

    /// <summary>
    /// <see cref="Run(string, IEnumerable{string}, string)"/>, also handing back the most private memory
    /// the program held at any point it was looked at — sampled four times a second while it runs.
    /// </summary>
    internal static string Run(string exe, IEnumerable<string> arguments, string workingDirectory, out long peakBytes)
    {
        var psi = new ProcessStartInfo(exe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding  = Encoding.UTF8,
            WorkingDirectory       = workingDirectory,
        };
        foreach (var a in arguments) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi)!;
        var stderr = p.StandardError.ReadToEndAsync();
        var stdout = p.StandardOutput.ReadToEndAsync();
        long peak = 0;
        var sampler = Task.Run(() =>
        {
            while (!p.HasExited)
            {
                try { p.Refresh(); peak = Math.Max(peak, p.PrivateMemorySize64); }
                catch (InvalidOperationException) { break; }   // it ended between the two calls
                Thread.Sleep(250);
            }
        });
        // ⚠ The wait has to come BEFORE reading to the end — a read to the end of a program that never
        // stops never ends, so the limit used to be unreachable. ⚠ And it is a BATCH limit: one run of
        // the self-built compiler builds every hand-written program with gcc, which took over 300 s —
        // the old limit, which could not fire, had never been long enough.
        if (!p.WaitForExit(BatchTimeoutMs))
        {
            try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            p.WaitForExit();
            Assert.Fail($"{Path.GetFileName(exe)} did not finish within {BatchTimeoutMs / 60_000} minutes, and was stopped.");
        }
        sampler.Wait();
        peakBytes = peak;
        Assert.True(p.ExitCode == 0, $"{Path.GetFileName(exe)} exited {p.ExitCode}:\n{stderr.Result}");
        return stdout.Result;
    }

    /// <summary>The lexer's output, split at its `file` headers.</summary>
    internal static Dictionary<string, List<string>> ByFile(string output)
    {
        var files = new Dictionary<string, List<string>>();
        List<string>? current = null;
        foreach (var raw in output.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.StartsWith("file\t", StringComparison.Ordinal))
                files[line["file\t".Length..]] = current = [];
            else if (current is not null && line.Length > 0)
                current.Add(line);
        }
        return files;
    }

    /// <summary>The first difference in each file, or nothing when all of them agree.</summary>
    internal static List<string> Differences(
        IEnumerable<(string Name, string Source)> files, Dictionary<string, List<string>> got)
    {
        var problems = new List<string>();
        foreach (var (name, source) in files)
        {
            var want = Expected(source);
            if (!got.TryGetValue(name, out var have))
            {
                problems.Add($"{name}: the Cufet lexer printed nothing for it");
                continue;
            }
            for (int i = 0; i < Math.Max(want.Count, have.Count); i++)
            {
                string w = i < want.Count ? want[i] : "<no more tokens>";
                string h = i < have.Count ? have[i] : "<no more tokens>";
                if (w == h) continue;
                problems.Add($"{name}, token {i + 1}:\n    C#:    {w}\n    Cufet: {h}");
                break;
            }
        }
        return problems;
    }

    internal static IEnumerable<(string, string)> WithSources(IEnumerable<string> names) =>
        names.Select(n => (n, File.ReadAllText(Path.Combine(RepoRoot, n))));

    // ── The tests ───────────────────────────────────────────────────────────

    /// <remarks>
    /// ⚠ A SAMPLE, every fifth file, the same trade `TheInterpretedParser_BuildsTheSameTree_
    /// OnASampleOfTheCorpus` makes. Interpreted over every file this was the single slowest test in
    /// the suite — 8.2 minutes MEASURED on 2026-10-01, and growing with every file the corpus
    /// gains — while `TheCompiledLexer_AgreesWithCSharpToo` covers every file in about a minute.
    /// What this one adds is the other backend running the same lexer, and a fifth of the corpus
    /// says that as well as all of it.
    /// ★ Every 25th file since 2026-10-06 — six, spread across examples, the front end and the REPL.
    /// At every fifth it was still 118 s, and a handful of files says "the interpreter runs the
    /// Cufet lexer as the compiled build does" as well as twenty-seven did.
    /// </remarks>
    [Fact]
    public void TheInterpretedLexer_LexesTheSameAsCSharp_OnASampleOfTheCorpus()
    {
        var files = Corpus().Where((_, i) => i % 25 == 0).ToList();
        // ★ A floor, not an exact count — the corpus grows. It is here so that an empty listing
        // (a wrong root, a moved folder) fails rather than comparing nothing and passing.
        Assert.True(files.Count >= 5, $"only {files.Count} Cufet files in the sample");

        var got = ByFile(Run(CufetExe, [EntryPath("lexer"), .. files], RepoRoot));
        var problems = Differences(WithSources(files), got);
        Assert.True(problems.Count == 0,
            $"{problems.Count} of {files.Count} files lex differently:\n{string.Join("\n", problems)}");
    }

    /// <summary>
    /// Sources the C# lexer refuses, one per refusal it can give. The Cufet lexer must refuse each
    /// at the same line and column, with the same words.
    /// </summary>
    private static readonly string[] Refused =
    [
        "State \"never closed.",
        "State \"a\\qb\".",
        "State \"trailing\\",
        "Add 4 to scores.",
        "Define Total as 1.",
        "Define x as 0b12.",
        "Define x as 0x.",
        "Define x as 0b1__0.",
        "Define x as 0b_1.",
        "Define x as 0xFFFFFFFFFFFFFFFFF.",
        "State alice'x.",
        "State 1.\n/* never\n   /* closed */\nState 2.",
        "State \"{}\".",
        "State \"{  }\".",
        "State \"{x.",
        "Define x as <<never closed.",
        "Define x as [never closed.",
        "State 1 # 2.",
        "State \"ok\".\r\nState \"line two {\r\n  ",
        "Define x as 79228162514264337593543950336.",
        "Define x as 1e29.",
        // A word with a capital, told by where it stands (2026-11-22): a line's first word, with
        // and without a suggestion, a name's place, and anywhere else.
        "Stat \"Hello\".",
        "State \"a\".\nDefin x as 1.",
        "If true:\n    Stat \"a\".\nDone.",
        "Say \"Hello\".",
        "Let x be 3.",
        "Define hops as 2.\nThe Hops becomes 3.",
        "Bind number to Double, given (the number n):\n    Return n * 2.\nDone.",
        "State Hello.",
        "State \"Hi\", Grace.",
        // A name with a capital being changed, wherever it stands (2026-11-24).
        "Hops becomes 3.",
        "Hops\tBECOMES 3.",
        "If true, Hops becomes 3.",
        "Hops\n    becomes 3.",
        "Hops becomes",
        "Hops becomesx 3.",
        "Hops becomes-x 3.",
        "Hops",
        "Grace's size becomes 3.",
        "Grace'x",
        "State Grace's here.",
        "State Hops becoming.",
        // A missing closing quote, reported at the text that ran on (2026-11-22) — and a later
        // mistake left alone when the text ran across lines on purpose.
        "State \"Hello.\nState \"Bye\".",
        "State \"a.\nState \"b\".\nState \"c\".\nState \"d\".",
        "If 2 is 2:\n    State \"a.\nDone.\nState \"b\".",
        "Define note as \"first\nsecond\".\nState note.\nState Hello.",
        // A hole left open, reported at its brace — and one that closed, not blamed (2026-11-23).
        "State \"Hi {name.",
        "State \"Hi {name\".",
        "State \"Hi {name and {name}\".",
        "State \"Hi {name\".\nState \"Bye\".",
        "State \"Hi {name\".\nState \"bye {name}\".",
        "State \"a {name} b.\nState \"Bye\".",
        "State \"Hi {name!\".",
        "State \"Hi {name!}\".",
        "State \"Hi {name' there\".",
        // Another language's `else`, told Cufet's word (2026-11-22).
        "If true, state \"a\".\nElse, state \"b\".",
        "If true, state \"a\".\nElif true, state \"b\".",
        // A capital name changed with `is` or `=`, and the forgotten `If` that is left alone (2026-11-27).
        "Define hops as 1.\nHops is 2.",
        "Define hops as 1.\nHops = 2.",
        "Define hops as 1.\nHops is 2.5.",
        "Define hops as 1.\nHops is 2, state \"two\".",
        "Define hops as 1.\nHops is",
        "Define hops as 1.\nHops is 2.\n",
        "Define hops as 1.\nHops island.",
    ];

    [Fact]
    public void EveryRefusal_IsGivenAtTheSamePlaceInTheSameWords()
    {
        var dir = Directory.CreateTempSubdirectory("cufet-lexer-refusals-").FullName;
        try
        {
            var files = new List<(string Name, string Source)>();
            for (int i = 0; i < Refused.Length; i++)
            {
                string name = $"refused-{i + 1}.cufe";
                File.WriteAllText(Path.Combine(dir, name), Refused[i]);
                // ⚠ Each case has to be a refusal on the C# side too, or the case tests nothing.
                Assert.StartsWith("error\t", Expected(Refused[i])[0]);
                files.Add((name, Refused[i]));
            }

            var lexer = Path.Combine(RepoRoot, EntryPath("lexer"));
            var got = ByFile(Run(CufetExe, [lexer, .. files.Select(f => f.Name)], dir));
            var problems = Differences(files, got);
            Assert.True(problems.Count == 0, string.Join("\n", problems));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    /// <summary>
    /// Sources with whitespace outside ASCII between their tokens, which the C# lexer skips as
    /// `char.IsWhiteSpace` does. No corpus file has any outside a quoted text, so without these a
    /// Cufet scanner that skipped only ASCII spaces passed every other test here.
    /// </summary>
    private static readonly string[] UnicodeSpaced =
    [
        "State 1.",
        "Define x as　5.\nState x.",
        "  State \"a b\".",
        "If true, state 1.",
    ];

    [Fact]
    public void WhitespaceOutsideAscii_IsSkippedAsCSharpSkipsIt() => LexesAsCSharpLexes(UnicodeSpaced, "spaced");

    /// <summary>
    /// Exponents, and the near misses that leave the `e` to be a word. The corpus has no exponent
    /// at all, so without these a scanner that never read one passed every other test here.
    /// </summary>
    private static readonly string[] Exponents =
    [
        "Define x as 6.022e23.\nState 1E3 + 1e-3 - 2e+2.",
        "State 1e.\nState 2e-.\nState 3e+x.\nState 4e.",
        "Define e as 1.\nState 2 e.\nState 0.5e0.",
        "State 7.9228162514264337593543950335e28.\nState 1e-40.\nState 0.123456789012345678901234567891.",
    ];

    [Fact]
    public void Exponents_AreReadAsCSharpReadsThem() => LexesAsCSharpLexes(Exponents, "exponent");

    private static void LexesAsCSharpLexes(string[] sources, string prefix)
    {
        var dir = Directory.CreateTempSubdirectory($"cufet-lexer-{prefix}-").FullName;
        try
        {
            var files = new List<(string Name, string Source)>();
            for (int i = 0; i < sources.Length; i++)
            {
                string name = $"{prefix}-{i + 1}.cufe";
                File.WriteAllText(Path.Combine(dir, name), sources[i]);
                // ⚠ Each case has to lex on the C# side, or the case tests a refusal instead.
                Assert.DoesNotContain(Expected(sources[i]), t => t.StartsWith("error\t"));
                files.Add((name, sources[i]));
            }

            var lexer = Path.Combine(RepoRoot, EntryPath("lexer"));
            var got = ByFile(Run(CufetExe, [lexer, .. files.Select(f => f.Name)], dir));
            var problems = Differences(files, got);
            Assert.True(problems.Count == 0, string.Join("\n", problems));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void TheCompiledLexer_AgreesWithCSharpToo()
    {
        // ★ The oracle runs every corpus program on both backends — but runs this one with no
        // arguments, which lexes nothing. This is the compiled backend actually lexing.
        var dir = Directory.CreateTempSubdirectory("cufet-lexer-build-").FullName;
        try
        {
            string exe = BuildCopy("lexer", dir);

            var files = Corpus();
            Assert.True(files.Count >= 80, $"only {files.Count} Cufet files found under {RepoRoot}");
            var got = ByFile(Run(exe, files, RepoRoot));
            var problems = Differences(WithSources(files), got);
            Assert.True(problems.Count == 0,
                $"{problems.Count} of {files.Count} files lex differently compiled:\n{string.Join("\n", problems)}");
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
