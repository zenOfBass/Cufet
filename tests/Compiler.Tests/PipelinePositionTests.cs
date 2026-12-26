using Xunit;

namespace Cufet.Compiler.Tests;

/// <summary>A position in a series, a record or an object is a number that is there.</summary>
/// <remarks>
/// ⚠ Nothing asked until 2026-12-26: a text or a name nothing has checked clean and died when it ran,
/// and a position a test had proved was there built C that gcc refused.
/// </remarks>
public class PipelinePositionTests : PipelineTestBase
{
    private static readonly (string Source, string Prints)[] Accepted =
    [
        ("Define s as a series with (2, 3, 1).\nDefine the voidable number x as 1.\nIf x is not void, state item x of s.\nIf x is not void:\n    Item x of s becomes 9.\n    Insert 5 after item x of s.\n    State s.\n    Remove item x from s.\n    State s.\nDone.",
         "2\n(9, 5, 3, 1)\n(5, 3, 1)"),
        ("Define s as a series with (2, 3, 1).\nDefine the (number or text) x as 3.\nIf x is a number, state item x of s.\nState item (item 3 of s) of s.\nBind number to two:\n    Return 2.\nDone.\nState item (cast two) of s.\nDefine m as a map with (\"a\" : 2).\nState item ((the entry for \"a\" in m) but void is 1) of s.\nState item (1 + 1) of s.",
         "1\n2\n3\n3\n3"),
        ("Define at as 2 permanently.\nDefine s as a series with (2, 3, 1).\nBind number to pick, given (the series of number t):\n    Return item at of t.\nDone.\nState cast pick on (s).",
         "3"),
    ];

    /// <summary>One of each: read, set, inserted after, removed; and each kind of value that is no position.</summary>
    internal static readonly (string Source, string Says)[] RefusedPositions =
    [
        ("Define s as a series with (2, 3, 1).\nState item \"two\" of s.",
         "item positions must be numbers"),
        ("Define s as a series with (2, 3, 1).\nState item nope of s.",
         "'nope' isn't defined"),
        ("Define s as a series with (2, 3, 1).\nDefine the voidable number x as 1.\nState item x of s.",
         "'x' might be void"),
        ("Define s as a series with (2, 3, 1).\nItem \"a\" of s becomes 1.",
         "item positions must be numbers"),
        ("Define s as a series with (2, 3, 1).\nInsert 1 after item \"a\" of s.",
         "item positions must be numbers"),
        ("Define s as a series with (2, 3, 1).\nRemove item \"a\" from s.",
         "item positions must be numbers"),
        ("Define s as a series with (2, 3, 1).\nDefine the (number or text) x as 4.\nState item x of s.",
         "item positions must be numbers"),
        ("Define s as a series with (2, 3, 1).\nDefine m as a map with (\"a\" : 2).\nState item (the entry for \"a\" in m) of s.",
         "might be void"),
        // What has no positions at all is said first.
        ("State item nope of 5.",
         "is a number, not a series"),
    ];

    internal static IEnumerable<string> Programs => Accepted.Select(a => a.Source);
    internal static IEnumerable<string> Refused => RefusedPositions.Select(r => r.Source);

    public static TheoryData<string, string> AcceptedPrograms() => Rows(Accepted);
    public static TheoryData<string, string> RefusedPrograms() => Rows(RefusedPositions);

    private static TheoryData<string, string> Rows((string, string)[] programs)
    {
        var data = new TheoryData<string, string>();
        foreach (var (source, says) in programs) data.Add(source, says);
        return data;
    }

    [Theory]
    [MemberData(nameof(AcceptedPrograms))]
    public void APositionThatIsANumber_IsRead(string source, string prints)
    {
        Assert.Equal(prints, InterpretRaw(source).ReplaceLineEndings("\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    [Theory]
    [MemberData(nameof(RefusedPrograms))]
    public void APositionThatIsNoNumber_IsRefused(string source, string says) =>
        Assert.Contains(says, Assert.Throws<Cufet.Interpreter.TypeException>(() => InterpretRaw(source)).Message);
}
