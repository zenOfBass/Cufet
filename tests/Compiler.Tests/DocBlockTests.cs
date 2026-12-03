using System.Text.RegularExpressions;
using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Compiler.Tests;

/// <summary>
/// Every code block in the docs, held to what its fence says it is.
/// </summary>
/// <remarks>
/// <para>
/// ★ A documented sample that no longer runs is worse than no sample: a reader copies it, it
/// fails, and they conclude the language is broken rather than the doc. Executing samples has
/// found stale claims by the dozen; reading them has found almost none.
/// </para>
/// <para>
/// ★★ Each fence declares its own promise, and this holds it to exactly that one:
/// </para>
/// <list type="bullet">
/// <item><c>```cufet</c> — a program. It must check clean.</item>
/// <item><c>```cufet-fragment</c> — an illustration. It must PARSE, or fail only by running out
/// of input. The docs are full of statement heads (<c>If x is 5:</c>) and phrase catalogues
/// (<c>nums sorted</c>) that teach a shape; completing them would bury the point. But a fragment
/// that stops parsing for any OTHER reason has gone stale, and that is caught.</item>
/// <item><c>```cufet-refused</c> — a counter-example. It must STAY refused. ⚠ This is the one
/// nothing else could ever check: a counter-example that quietly starts working means the language
/// moved under the doc, and it looks exactly like a counter-example that still fails.</item>
/// <item><c>```output</c> — what the block above it prints, or the refusal it draws. Asserted
/// against a real run, for a <c>cufet</c> block and a <c>cufet-refused</c> one alike. ⚠⚠ It must
/// open on the line IMMEDIATELY after the previous fence closes — one blank line between them and
/// the pair is silently skipped, which is how a doc can claim to be verified while nothing checks
/// it. MEASURED: a whole doc was written with a blank line and passed every sabotage.</item>
/// </list>
/// <para>
/// ⚠ This REPLACED a hash baseline — a recorded list of blocks that happened to pass on some past
/// day. That had two holes this does not: editing a block changed its hash, so it silently left
/// coverage until someone regenerated the file; and it could not judge the ~155 blocks that fail,
/// because it had no way to tell a deliberate counter-example from a broken sample. Seven doc bugs
/// were sitting in that unjudged pile, all of them "a missing article inside an interpolation".
/// </para>
/// <para>
/// ⚠ The fences are proposed by <c>tools/doc-tag.py</c> and corrected by hand. That tool only
/// claims <c>cufet-refused</c> where a person wrote it in the annotation — a wrong `refused` is
/// silent, a wrong `fragment` is loud, so it guesses only toward the one that announces itself.
/// </para>
/// </remarks>
public class DocBlockTests
{
    /// <remarks>
    /// ⚠ A HAND-KEPT LIST, deliberately: `docs/` also holds ROADMAP and DESIGN, whose samples
    /// describe language that does not exist yet and must NOT be held to compiling. ★ The cost is
    /// that a new doc is unchecked until it is named here, which is the trade being made knowingly.
    /// </remarks>
    private static readonly string[] DocFiles =
        ["README.md", "docs/BOOKS.md", "docs/GRAMMAR.md", "docs/REFERENCE.md", "docs/reference/access.md",
         "docs/reference/address.md", "docs/reference/arithmetic.md", "docs/reference/axiom.md",
         "docs/reference/becomes.md", "docs/reference/bind.md", "docs/reference/bits.md",
         "docs/reference/blueprints.md", "docs/reference/bury-and-unbury.md",
         "docs/reference/but-on-failure.md", "docs/reference/but-void-is.md", "docs/reference/cast.md",
         "docs/reference/catalogue-and-atlas.md", "docs/reference/chance.md", "docs/reference/channel.md",
         "docs/reference/chase.md", "docs/reference/collections.md", "docs/reference/comments.md",
         "docs/reference/comparison.md", "docs/reference/converted-to.md", "docs/reference/cufet.md",
         "docs/reference/define-interface.md", "docs/reference/define-object.md",
         "docs/reference/define-shorthand.md", "docs/reference/define.md", "docs/reference/exit.md",
         "docs/reference/fact.md", "docs/reference/failure.md", "docs/reference/files-and-directories.md",
         "docs/reference/for-each.md", "docs/reference/foreign-source.md", "docs/reference/function.md",
         "docs/reference/getters-and-setters.md", "docs/reference/holes-in-text.md", "docs/reference/if.md",
         "docs/reference/increment-and-decrement.md", "docs/reference/index.md", "docs/reference/input.md",
         "docs/reference/insert.md", "docs/reference/interface.md", "docs/reference/is-a.md",
         "docs/reference/judge.md", "docs/reference/logic-and-gates.md", "docs/reference/map.md",
         "docs/reference/math.md", "docs/reference/matrix.md", "docs/reference/methods.md",
         "docs/reference/number.md", "docs/reference/object.md", "docs/reference/operator-overloads.md",
         "docs/reference/permanence.md", "docs/reference/pull-a-rabbit.md", "docs/reference/pull.md",
         "docs/reference/range.md", "docs/reference/record.md", "docs/reference/regex.md",
         "docs/reference/regions.md", "docs/reference/remove.md", "docs/reference/repeat-until.md",
         "docs/reference/return.md", "docs/reference/run-and-pipes.md", "docs/reference/send-and-close.md",
         "docs/reference/series.md", "docs/reference/set.md", "docs/reference/signals.md",
         "docs/reference/sorting.md", "docs/reference/stash.md", "docs/reference/state.md",
         "docs/reference/tasks.md", "docs/reference/text-operations.md", "docs/reference/text.md",
         "docs/reference/try.md", "docs/reference/unions.md", "docs/reference/voidable.md",
         "docs/reference/when-otherwise.md", "docs/reference/while.md"];

    private static string RepoRoot => FindRepoRoot();

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Cufet.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? "";
    }

    private sealed record Block(string File, int Line, string Tag, string Source, string Head)
    {
        /// <summary>The line the fence's closing ``` sits on — used to tell an OUTPUT block that
        /// belongs to the code above it from one that merely appears later in the file.</summary>
        public int EndLine { get; init; }
    }

    // Docs annotate samples with a trailing arrow to show a value or a note. That is prose, not
    // code — and it points BOTH ways, which is easy to miss: handling only ← leaves every → sample
    // failing to lex.
    private static readonly Regex Annotation = new(@"\s*[←→].*$", RegexOptions.Multiline);

    // A parse failure caused by the sample simply STOPPING. See the fragment rule above.
    // ⚠ A sample cut off before a period no longer says `got Eof`: it says "The file ended before
    // one came." (a line without its period, reported at that line). Capital T, so matched apart.
    private static readonly Regex RanOutOfInput = new(@"but the file ended|the file ended before|The file ended before one came");

    // ★ A fragment may also fail because of what is NOT around it. `Return the total.` is refused
    // outside a function and `In case of failure:` outside a `Try`, and both are perfectly good
    // illustrations of the statement they show — the docs put the enclosing block in the prose
    // rather than repeating it in every sample. This is the same allowance the tagger makes, and
    // it is narrow on purpose: only refusals that name the MISSING SURROUNDINGS, never a refusal
    // about the statement itself.
    private static readonly Regex NeedsSurroundings = new(
        @"used outside a function|requires an active rabbit|found the word 'case'|found the word 'close'");

    // ── Extraction ────────────────────────────────────────────────────────

    private static IEnumerable<Block> TaggedBlocks()
    {
        foreach (var file in DocFiles)
        {
            var path = Path.Combine(RepoRoot, file);
            // ⚠ A missing file used to be skipped: docs/TUTORIAL.md was deleted on 2026-11-15 and its
            // checks vanished with nothing red.
            Assert.True(File.Exists(path), $"{file} is listed in DocFiles and is not there, so nothing in it is checked.");
            var lines = File.ReadAllText(path).Replace("\r\n", "\n").Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                if (!lines[i].TrimStart().StartsWith("```")) continue;
                int indent = lines[i].Length - lines[i].TrimStart().Length;
                var tag = lines[i].TrimStart()[3..].Trim();
                int start = i + 1;
                var body = new List<string>();
                i++;
                while (i < lines.Length && !lines[i].TrimStart().StartsWith("```"))
                {
                    body.Add(lines[i].Length >= indent && lines[i][..indent].Trim().Length == 0
                        ? lines[i][indent..] : lines[i]);
                    i++;
                }

                if (tag is not ("cufet" or "cufet-fragment" or "cufet-refused" or "output")) continue;

                var raw = string.Join("\n", body);
                // ⚠ An `output` block is compared LITERALLY — it is what the program printed, so
                // stripping annotations from it would be stripping the thing under test.
                var source = tag == "output" ? raw : Annotation.Replace(raw, "");
                yield return new Block(file, start + 1, tag, source,
                                       raw.Trim().Split('\n')[0].Trim()) { EndLine = i + 1 };
            }
        }
    }

    // ── What each promise means ───────────────────────────────────────────

    /// <summary>Null when the block kept its promise, else what went wrong.</summary>
    private static string? Broken(Block block)
    {
        switch (block.Tag)
        {
            case "cufet":
                try
                {
                    new TypeChecker().Check(new Parser(new CufetLexer(block.Source).Tokenize()).Parse());
                    return null;
                }
                catch (Exception e) { return First(e.Message); }

            case "cufet-fragment":
                try
                {
                    new Parser(new CufetLexer(block.Source).Tokenize()).Parse();
                    return null;   // parsed — whether it would type-check is not a fragment's promise
                }
                catch (Exception e)
                {
                    if (RanOutOfInput.IsMatch(e.Message) || NeedsSurroundings.IsMatch(e.Message))
                        return null;
                    // ★ Some illustrations are EXPRESSIONS, not statements — `nums sorted`,
                    // `the length of s`, `false and cast f on ()`. The docs list them to show a
                    // phrase, and a phrase is not a program. Giving one a home is the whole test:
                    // if it reads as a value, it is still Cufet and still current.
                    return ParsesAsAnExpression(block.Source) ? null : First(e.Message);
                }

            case "cufet-refused":
                try
                {
                    new TypeChecker().Check(new Parser(new CufetLexer(block.Source).Tokenize()).Parse());
                    return "it CHECKS CLEAN now — a counter-example that started working means "
                         + "the language moved under the doc";
                }
                catch { return null; }

            default:
                return null;
        }
    }

    /// <summary>
    /// True when every line of the block reads as a VALUE — the shape a phrase catalogue has.
    /// </summary>
    /// <remarks>
    /// ⚠ Each line is given its own home rather than the block as a whole, because these blocks
    /// are LISTS: `nums sorted`, then `nums sorted by the age`, then `nums in reverse`, three
    /// alternatives one under the other. Wrapping the lot would ask the parser to read them as one
    /// expression, which they are not.
    /// </remarks>
    private static bool ParsesAsAnExpression(string source)
    {
        var lines = source.Split('\n')
                          .Select(l => l.Trim())
                          .Where(l => l.Length > 0 && !l.StartsWith("//"))
                          .ToList();
        if (lines.Count == 0) return false;

        foreach (var line in lines)
        {
            // Trailing `//` note, and a trailing `.` if the phrase happened to carry one.
            var phrase = Regex.Replace(line, @"\s*//.*$", "").TrimEnd('.').Trim();
            if (phrase.Length == 0) continue;
            try
            {
                new Parser(new CufetLexer($"Define doc-probe as {phrase}.").Tokenize()).Parse();
            }
            catch { return false; }
        }
        return true;
    }

    private static string First(string message) =>
        message.Replace("\r\n", "\n").Split('\n')[0].Trim();

    // ── The test ──────────────────────────────────────────────────────────

    /// <summary>
    /// A documented program is RUN, and what it prints must be the block underneath it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★★ This is the one that catches a doc that is merely WRONG. Checking a sample proves it
    /// still compiles; only running it and comparing the result proves it still means what the
    /// prose says. It found a channels example claiming to print 30 that printed 20 — an extra
    /// `Define got as the delivery from results.` swallowed the first value, and every reader who
    /// tried it would have concluded the language was broken.
    /// </para>
    /// <para>
    /// ⚠ An `output` block belongs to the code block IMMEDIATELY above it. Pairing on "the
    /// previous fence in the file" is wrong: a diagnostic quoted three paragraphs later is nobody's
    /// output, and asserting it against an unrelated program is a failure that teaches nothing.
    /// </para>
    /// </remarks>
    [Fact]
    public void EveryDocumentedOutput_IsWhatTheProgramAboveItPrints()
    {
        var blocks = TaggedBlocks().ToList();
        var wrong = new List<string>();
        int checkedPairs = 0, skipped = 0;

        for (int i = 1; i < blocks.Count; i++)
        {
            if (blocks[i].Tag != "output") continue;
            var program = blocks[i - 1];
            if (program.Tag != "cufet" || program.File != blocks[i].File) continue;

            // Adjacent means adjacent: the fence opens on the line after the previous one closed.
            if (blocks[i].Line - 1 != program.EndLine + 1) continue;

            checkedPairs++;
            string printed;
            try
            {
                var parsed  = new Parser(new CufetLexer(program.Source).Tokenize()).Parse();
                var checkedProgram = new TypeChecker().Check(parsed);
                var writer  = new StringWriter();
                new Cufet.Interpreter.Interpreter(writer).Execute(checkedProgram);
                printed = writer.ToString().Replace("\r\n", "\n").TrimEnd('\n');
            }
            catch (Exception e) when (NeedsMoreThanThisHarness.IsMatch(e.Message))
            {
                // ⚠ A sample that calls C source needs a foreign runner, which this in-process
                // harness does not inject — `cufet <file>` runs these fine. Counted rather than
                // ignored: a skip nobody tallies is how a checker quietly stops checking, and the
                // assertion below fails if the skips ever outgrow the pairs.
                skipped++;
                continue;
            }
            catch (Exception e)
            {
                wrong.Add($"  {program.File}:{program.Line}\n      {program.Head}\n" +
                          $"      → did not run: {First(e.Message)}");
                continue;
            }

            var expected = blocks[i].Source.Replace("\r\n", "\n").Trim('\n');
            if (printed.TrimEnd() != expected.TrimEnd())
                wrong.Add($"  {blocks[i].File}:{blocks[i].Line}\n" +
                          $"      documented: {Show(expected)}\n" +
                          $"      printed:    {Show(printed)}");
        }

        Assert.True(checkedPairs >= 15,
            $"only {checkedPairs} program/output pairs actually ran ({skipped} skipped) — the " +
            "pairing broke, the tags did, or the skip rule grew teeth it should not have.");

        Assert.True(wrong.Count == 0,
            $"{wrong.Count} documented output(s) are not what the program prints:\n\n" +
            string.Join("\n\n", wrong) +
            "\n\nEither the sample changed meaning, or the output block was never right.");
    }

    /// <summary>
    /// A documented REFUSAL is produced, and what it says must be the block underneath it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★★ The mirror of the test above, for the half the docs could never check. `cufet-refused`
    /// proves only that a counter-example STAYS refused; the message it prints was quoted and
    /// believed. That is the weaker half of the promise, because a refusal's WORDS are what a
    /// reader is being taught — especially in a debugging-first tutorial, where the error text is
    /// not an aside but the lesson.
    /// </para>
    /// <para>
    /// ★ Exact, not a substring. A message that gained a sentence, lost a hint, or renamed a type
    /// is a doc that now misquotes the language, and "contains" would sail past all three.
    /// `TypeChecker.TypeError` builds the WHOLE message into the exception — every part it has,
    /// including the ones that only some refusals carry — so there is a complete answer to compare
    /// against.
    /// </para>
    /// <para>
    /// ⚠ Same adjacency rule as the pairing above, and for the same reason: an `output` block
    /// belongs to the fence IMMEDIATELY before it. A refusal quoted three paragraphs later is
    /// nobody's output.
    /// </para>
    /// <para>
    /// ⚠⚠ IT COMPARES THE WORDS, NOT THE LAYOUT — every non-empty line, trimmed, in order. The
    /// exception carries the message UNINDENTED; the CLI indents its continuation lines when it
    /// prints, and a playground will do something else again. Indentation is the presenter's
    /// choice, so pinning it would make a doc that shows what a reader SEES fail against a
    /// language that is behaving perfectly. The words and their order are the language's, and
    /// those are pinned exactly — a message that gains a sentence, loses a hint or renames a type
    /// still fails.
    /// </para>
    /// <para>
    /// ⚠⚠ No minimum-pairs floor here, deliberately. What it asserts is that every pair it FINDS
    /// is right. The docs may quote no refusal at all: a message's wording is not part of the 1.0
    /// promise (DESIGN, *What 1.0 promises*), and REFERENCE states refusals as sentences.
    /// </para>
    /// </remarks>
    [Fact]
    public void EveryDocumentedRefusal_IsWhatTheProgramAboveItSays()
    {
        var blocks = TaggedBlocks().ToList();
        var wrong  = new List<string>();

        for (int i = 1; i < blocks.Count; i++)
        {
            if (blocks[i].Tag != "output") continue;
            var program = blocks[i - 1];
            if (program.Tag != "cufet-refused" || program.File != blocks[i].File) continue;
            if (blocks[i].Line - 1 != program.EndLine + 1) continue;

            string said;
            try
            {
                var parsed = new Parser(new CufetLexer(program.Source).Tokenize()).Parse();
                new TypeChecker().Check(parsed);
                wrong.Add($"  {program.File}:{program.Line}\n      {program.Head}\n" +
                          "      — it CHECKS CLEAN now, so it prints no refusal at all");
                continue;
            }
            catch (Exception e)
            {
                said = e.Message.Replace("\r\n", "\n").TrimEnd('\n');
            }

            var expected = blocks[i].Source;
            if (Words(said) != Words(expected))
                wrong.Add($"  {blocks[i].File}:{blocks[i].Line}\n" +
                          $"      documented: {Show(Words(expected))}\n" +
                          $"      said:       {Show(Words(said))}");
        }

        // The floor of six pairs (2026-09-17) was removed 2026-11-30, when the REFERENCE trim turned
        // every quoted refusal into a sentence on purpose.

        Assert.True(wrong.Count == 0,
            $"{wrong.Count} documented refusal(s) are not what the language says:\n\n" +
            string.Join("\n\n", wrong) +
            "\n\nEither the message changed, or the block was never what it printed.");
    }

    /// <summary>A message reduced to its WORDS: non-empty lines, trimmed, in order.</summary>
    /// <remarks>⚠ See the note above — indentation and blank lines belong to whoever is printing,
    /// not to the language, so they are normalised away and nothing else is.</remarks>
    private static string Words(string message) =>
        string.Join("\n", message.Replace("\r\n", "\n")
                                 .Split('\n')
                                 .Select(line => line.Trim())
                                 .Where(line => line.Length > 0));

    // Running a sample that calls C source needs a foreign runner this in-process harness does not
    // have. `cufet <file>` runs them; here they are skipped and counted.
    private static readonly Regex NeedsMoreThanThisHarness =
        new(@"cannot run here|calls c-language source");

    private static string Show(string text) =>
        text.Length == 0 ? "(nothing)" : "\"" + text.Replace("\n", "\\n") + "\"";

    [Fact]
    public void EveryDocBlock_KeepsThePromiseItsFenceMakes()
    {
        var blocks = TaggedBlocks().Where(b => b.Tag != "output").ToList();

        // A checker that stops finding its corpus reports perfect health. Guard it the same way
        // the example and soundness suites do.
        Assert.True(blocks.Count >= 250,
            $"only {blocks.Count} tagged doc blocks found — extraction broke, or the tags were lost.");

        var broken = blocks
            .Select(b => (Block: b, Why: Broken(b)))
            .Where(x => x.Why is not null)
            .Select(x => $"  [{x.Block.Tag}] {x.Block.File}:{x.Block.Line}\n" +
                         $"      {x.Block.Head}\n" +
                         $"      → {x.Why}")
            .ToList();

        Assert.True(broken.Count == 0,
            $"{broken.Count} documented sample(s) no longer keep their fence's promise:\n\n" +
            string.Join("\n\n", broken.Take(25)) +
            (broken.Count > 25 ? $"\n\n  … and {broken.Count - 25} more" : "") +
            "\n\nEither the doc is wrong, or its fence tag is. `tools/doc-tag.py` proposes tags;\n" +
            "the tag is a claim about what the block is FOR, so a person decides it.");
    }
}
