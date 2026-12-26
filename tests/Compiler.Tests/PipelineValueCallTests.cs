using Xunit;

namespace Cufet.Compiler.Tests;

/// <summary>
/// A function called through a value (written inside another, with no name, or handed over) takes each
/// argument as the type it says: a number for a union or a voidable is wrapped as one.
/// </summary>
/// <remarks>⚠ Handed over as it was until 2026-12-26, which gcc refused. A function called by its own name always wrapped it.</remarks>
public class PipelineValueCallTests : PipelineTestBase
{
    private static readonly (string Source, string Prints)[] Accepted =
    [
        ("Bind void to outer:\n    Bind void to say, given (the (number or text) m):\n        If m is a text, state m joined to \"?\".\n        Otherwise, state m + 1.\n    Done.\n    Cast say on (\"w\").\n    Cast say on (1).\nDone.\nCast outer.",
         "w?\n2"),
        ("Bind void to outer:\n    Bind void to say, given (the voidable number m):\n        State m but void is 0.\n    Done.\n    Cast say on (3).\n    Cast say on (void).\nDone.\nCast outer.",
         "3\n0"),
        ("Bind void to outer:\n    Bind text to say, given (the (number or text) m):\n        If m is a text, return m.\n        Return \"{m + 1}\".\n    Done.\n    State cast say on (\"w\").\n    State cast say on (1).\nDone.\nCast outer.",
         "w\n2"),
        ("Define f as a function given (the (number or text) x): If x is a text, state x. Otherwise, state x + 1. Done.\nCast f on (\"a\").\nCast f on (2).",
         "a\n3"),
        ("Bind void to use, given (the void function f given (the (number or text)), the number n):\n    Cast f on (n).\n    Cast f on (\"b\").\nDone.\nBind void to show, given (the (number or text) x):\n    If x is a text, state x. Otherwise, state x + 1.\nDone.\nCast use on (show, 4).",
         "5\nb"),
        ("Bind void to outer:\n    Define total as 2.\n    Bind number to add, given (the (number or text) m, the voidable text w):\n        If m is a number, return m + total.\n        Return total.\n    Done.\n    State cast add on (4, \"a\").\n    State cast add on (\"q\", void).\nDone.\nCast outer.",
         "6\n2"),
        ("Bind void to outer:\n    Bind number to down, given (the voidable number m, the (number or text) w):\n        If m is void, return 0.\n        If m is less than 1, return cast down on (void, \"end\").\n        If w is a text, state w.\n        Otherwise, state w + m.\n        Return cast down on (m - 1, m * 10).\n    Done.\n    State cast down on (2, \"go\").\nDone.\nCast outer.",
         "go\n21\n0"),
    ];

    internal static IEnumerable<string> Programs => Accepted.Select(a => a.Source);

    public static TheoryData<string, string> AcceptedPrograms()
    {
        var data = new TheoryData<string, string>();
        foreach (var (source, prints) in Accepted) data.Add(source, prints);
        return data;
    }

    [Theory]
    [MemberData(nameof(AcceptedPrograms))]
    public void AnArgument_IsWrappedAsTheTypeTheFunctionTakes(string source, string prints)
    {
        Assert.Equal(prints, InterpretRaw(source).ReplaceLineEndings("\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }
}
