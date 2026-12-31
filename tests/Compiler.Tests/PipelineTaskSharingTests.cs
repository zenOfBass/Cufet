using System.Text.RegularExpressions;
using Cufet.Interpreter;
using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>One slice of the pipeline oracle suite — see PipelineTestBase for why it is split.</summary>
///
/// A task changes its own copy of what it uses from outside, and a change that something outside would
/// look for is refused. Until 2026-12-31 that was asked of the variable's own name only, so one made
/// through another name for it was lost without a word, in both backends: `Define mine as scores.` in the
/// task, a loop over rows, a second name or a parameter around it (TypeChecker.Sharing).
///
/// ★ The rule was settled against random programs, each run with its task and with the task's body in the
/// task's place: about 20,000, and no accepted one printed anything different.
public class PipelineTaskSharingTests : PipelineTestBase
{
    private const string Given = """
        Define object carrot with (the number bites, the series of number log):
            Bind void to bite:
                Increment one's bites by 1.
            Done.
            Bind void to jot:
                Insert 7 into one's log.
            Done.
            Bind number to left:
                Return one's bites.
            Done.
            Get grown as number:
                Insert 6 into one's log.
                Return 1.
            Done.
            Get fed as number:
                Cast put-in on (one's log).
                Return 2.
            Done.
            Get total as number:
                Return cast add-up on (one's log).
            Done.
            Set size given (the number n):
                Insert n into one's log.
            Done.
        Done.
        Bind number to add-up, given (the series of number s):
            Define sum as 0.
            For each x in s, the sum becomes sum + x.
            Return sum.
        Done.
        Bind void to put-in, given (the series of number s):
            Insert 9 into s.
        Done.
        Bind void to relay, given (the series of number s, the number n):
            Define t as s.
            If n is greater than 0, cast relay on (t, n - 1).
            Otherwise, cast put-in on (t).
        Done.
        Define scores as a series with (1, 2).
        Define grid as a series with (a series with (1), a series with (2)).
        Define ages as a map with ("ann": a series with (6)).
        Define snack as a new carrot { the bites 0, the log a series with (3) }.
        Define snacks as a series with (snack).

        """;

    private static string InATask(string body) => $$"""
        Pull a rabbit.
            Have rabbit start a task:
                {{body.Replace("\n", "\n        ")}}
            Done.
        Done.
        State scores. State grid. State ages. State snack. State snacks.
        """;

    [Theory]
    [InlineData("changes", "scores", "mine", "Define mine as scores.\nInsert 5 into mine.")]
    [InlineData("changes", "scores", "again", "Define mine as scores.\nDefine again as mine.\nThe item 1 of again becomes 5.")]
    [InlineData("changes", "scores", "mine", "Define mine as a series of number.\nThe mine becomes scores.\nInsert 5 into mine.")]
    [InlineData("changes", "scores", "mine", "Define mine as scores when 1 is 1, otherwise (a series of number).\nInsert 5 into mine.")]
    [InlineData("changes", "scores", "kept", "Define kept as a record with (the inner scores).\nInsert 5 into kept's inner.")]
    [InlineData("changes", "grid", "row", "Define row as item 1 of grid.\nInsert 5 into row.")]
    [InlineData("changes", "grid", "row", "For each row in grid, insert 5 into row.")]
    [InlineData("changes", "ages", "pair", "For each pair in ages, insert 5 into the value of pair.")]
    [InlineData("changes", "snack", "mine", "Define mine as snack.\nInsert 5 into mine's log.")]
    [InlineData("changes", "snacks", "mine", "Define mine as snacks.\nThe bites of item 1 of mine becomes 3.")]
    // Through what it is handed to, or what runs on it.
    [InlineData("may change", "grid", "row", "For each row in grid, cast put-in on (row).")]
    [InlineData("may change", "grid", "row", "For each row in grid, cast relay on (row, 2).")]
    [InlineData("may change", "snack", "mine", "Define mine as snack.\nCast mine's jot.")]
    [InlineData("may change", "snacks", "mine", "Define mine as snacks.\nCast (item 1 of mine)'s bite.")]
    [InlineData("may change", "snack", "mine", "Define mine as snack.\nState mine's grown.")]
    [InlineData("may change", "snack", "mine", "Define mine as snack.\nState mine's fed.")]
    [InlineData("may change", "snack", "mine", "Define mine as snack.\nmine's size becomes 4.")]
    public void AChangeThroughAnotherName_IsRefused(string does, string changed, string byName, string body)
    {
        var said = Assert.Throws<TypeException>(() => Interpret(Given + InATask(body))).Message;
        Assert.Contains($"this task {does} '{changed}', which was made outside the task", said);
        Assert.Contains($"'{byName}' is another name for it, or for something in it", said);
    }

    [Theory]
    [InlineData("For each row in grid, state cast add-up on (row).", "1\n2")]
    [InlineData("Define mine as scores.\nState the number of mine.\nFor each x in mine, state x.", "2\n1\n2")]
    // An object is a copy, and so is what it holds itself: only a series or a map in it is shared.
    [InlineData("Define mine as snack.\nCast mine's bite.\nIncrement mine's bites by 1.\nState cast mine's left.", "2")]
    [InlineData("Define mine as snack.\nState mine's total.\nState snack's total.", "3\n3")]
    [InlineData("For each one-snack in snacks, cast one-snack's bite.\nState 1.", "1")]
    [InlineData("Define mine as a series of number.\nFor each x in scores, insert x into mine.\nCast put-in on (mine).\nState mine.", "(1, 2, 9)")]
    public void OneThatChangesNothingOutside_IsAccepted(string body, string says)
    {
        string source = Given + InATask(body);
        Assert.Equal(says + "\n(1, 2)\n((1), (2))\nmap {ann: (6)}\ncarrot(bites: 0, log: (3))\n(carrot(bites: 0, log: (3)))", Interpret(source));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>The other name is the one around the task: a second one, a loop's, or a parameter.</summary>
    [Theory]
    [InlineData("'given-row' was handed to this function from outside it", """
        Bind void to go, given (the series of number given-row):
            Pull a rabbit.
                Have rabbit start a task:
                    Insert 5 into given-row.
                Done.
            Done.
        Done.
        Cast go on (scores).
        State scores.
        """)]
    [InlineData("'also' is another name for 'scores', or for something in it", """
        Define also as scores.
        Pull a rabbit.
            Have rabbit start a task:
                Insert 5 into also.
            Done.
        Done.
        State scores.
        """)]
    [InlineData("'each-row' is another name for 'grid', or for something in it", """
        For each each-row in grid, repeat:
            Pull a rabbit.
                Have rabbit start a task:
                    Insert 5 into each-row.
                Done.
            Done.
        Done.
        State grid.
        """)]
    public void AChangeToWhatHasAnotherNameOutside_IsRefused(string why, string rest) =>
        Assert.Contains(why, Assert.Throws<TypeException>(() => Interpret(Given + rest)).Message);

    /// <summary>`one` is the object the method was cast on, which whoever cast it still has.</summary>
    [Fact]
    public void AChangeToOne_InATaskOfAMethod_IsRefused() =>
        Assert.Contains("this task may change 'one', which was made outside the task",
            Assert.Throws<TypeException>(() => Interpret("""
                Define object box with (the series of number log):
                    Get fed as number:
                        Insert 1 into one's log.
                        Return 1.
                    Done.
                    Bind void to work:
                        Pull a rabbit.
                            Have rabbit start a task:
                                Define mine as one.
                                State mine's fed.
                            Done.
                        Done.
                    Done.
                Done.
                Define crate as a new box { the log a series of number }.
                Cast crate's work.
                State crate's log.
                """)).Message);

    /// <summary>What something permanent holds is copied as it moves, so a change to it is a change to a copy.</summary>
    [Fact]
    public void AnotherNameForSomethingPermanent_IsACopy()
    {
        const string source = """
            Define limits as a series with (1, 2) permanently.
            Define object bag with (the series of number items permanently).
            Define sack as a new bag { the items a series with (3) }.
            Pull a rabbit.
                Have rabbit start a task:
                    Define mine as limits.
                    Insert 5 into mine.
                    Define ours as sack's items.
                    Insert 5 into ours.
                    State "{mine} {ours}".
                Done.
            Done.
            State limits. State sack's items.
            """;
        Assert.Equal("(1, 2, 5) (3, 5)\n(1, 2)\n(3)", Interpret(source));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>An automatic rabbit's task runs on the rabbit's own flow, and may change what is around it.</summary>
    [Fact]
    public void AnAutomaticRabbitsTask_MayChangeThroughAnotherName()
    {
        const string source = """
            Define scores as a series with (1, 2).
            Pull a rabbit.
                Define orders as a channel of number.
                Send 3 through orders.
                Close orders.
                Pull an automatic rabbit as picker.
                    Have picker start a task for an order in orders:
                        Define mine as scores.
                        Insert (order but void is 0) into mine.
                    Done.
                Done.
            Done.
            State scores.
            """;
        Assert.Equal("(1, 2, 3)", Interpret(source));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>
    /// None of the bundled books' functions changes what it is handed. The checker written in Cufet does
    /// not check their bodies and takes it as said, so this is what says it: here each body is read.
    /// </summary>
    [Fact]
    public void ABooksFunction_ChangesNothingItIsHanded()
    {
        const string source = """
            Pull a book on collections.
                Define grid as a series with (a series with (2, 1), a series with (4, 4)).
                Define board as a matrix with ((1, 2), (3, 4)).
                Define boards as a series with (board).
                Pull a rabbit.
                    Have rabbit start a task:
                        For each row in grid, repeat:
                            State cast collections's minimum on (row) but void is 0.
                            State cast collections's maximum on (row) but void is 0.
                            State cast collections's average on (row) but void is 0.
                            State cast collections's unique on (row).
                        Done.
                        For each held in boards, state cast collections's transpose on (held).
                    Done.
                Done.
                State grid. State boards.
            Done.
            """;
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
        // Every member a book hands out that takes something another name could share is in the program above.
        var books = typeof(TypeChecker).Assembly;
        var sharing = books.GetManifestResourceNames().Where(name => name.EndsWith(".cufe")).SelectMany(name =>
        {
            using var book = new StreamReader(books.GetManifestResourceStream(name)!);
            return Regex.Matches(book.ReadToEnd(), @"^    Bind .* to ([\w-]+), given \(.*the (?:series|matrix|map|set|chase)\b", RegexOptions.Multiline)
                .Select(made => made.Groups[1].Value);
        }).ToList();
        Assert.Contains("minimum", sharing);
        Assert.All(sharing, name => Assert.Contains($"collections's {name} on", source));
    }

    /// <summary>An operator of the program's own is handed its operands as a function is.</summary>
    [Theory]
    [InlineData("+", "red", true)]
    [InlineData("+", "mine", true)]
    [InlineData("-", "red", false)]
    [InlineData("-", "mine", false)]
    public void AnOperatorThatChangesAnOperand(string op, string on, bool refused)
    {
        string source = $$"""
            Define object rope with (the number feet, the series of number marks).
            Bind overloading +, given (the lhs is a rope, the rhs is a rope):
                Insert 7 into lhs's marks.
                Return lhs's feet + rhs's feet.
            Done.
            Bind overloading -, given (the lhs is a rope, the rhs is a rope):
                Return lhs's feet - rhs's feet.
            Done.
            Define red as a new rope { the feet 3, the marks a series of number }.
            Define blue as a new rope { the feet 9, the marks a series of number }.
            Pull a rabbit.
                Have rabbit start a task:
                    Define mine as red.
                    State {{on}} {{op}} blue.
                Done.
            Done.
            State red's marks.
            """;
        if (refused)
            Assert.Contains("'rope + rope' may change what it is given", Assert.Throws<TypeException>(() => Interpret(source)).Message);
        else
            Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    /// <summary>A task may not use a function that reads a getter which changes what the function captured.</summary>
    [Theory]
    [InlineData("food's grown", true)]
    [InlineData("food's fed", true)]
    [InlineData("food's total", false)]
    public void AFunctionThatReadsAGetter_InATask(string read, bool refused)
    {
        string source = Given + $$"""
            Bind void to go:
                Define food as a new carrot { the bites 0, the log a series with (3) }.
                Bind void to nibble:
                    State {{read}}.
                Done.
                Pull a rabbit.
                    Have rabbit start a task:
                        Cast nibble.
                    Done.
                Done.
                State food's log.
            Done.
            Cast go.
            """;
        if (refused)
            Assert.Contains("this task uses 'nibble', a function that changes 'food' from outside the task",
                Assert.Throws<TypeException>(() => Interpret(source)).Message);
        else
            Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }
}
