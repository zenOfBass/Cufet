using Xunit;

namespace Cufet.Compiler.Tests;

/// <summary>
/// A new value for a name a test has narrowed: its right side reads the name as the test left it, and
/// a loop that gives the name another value starts every turn without the narrowing (2026-12-25).
/// </summary>
/// <remarks>
/// ★ Built by both compilers, not only checked: the checker writes each narrowing onto the read, and
/// a read that lost it reads a union's tag as its value.
/// </remarks>
public class PipelineNarrowingTests : PipelineTestBase
{
    private static readonly (string Source, string Prints)[] Accepted =
    [
        // A union, both cases, inline and as a block, with the result of the same kind and of the other.
        ("Define the (number or text) x as 4.\nIf x is a number, the x becomes x * 2.\nState x.\nIf x is a number:\n    The x becomes \"{x * 2} hops\".\nDone.\nState x.\nIf x is a text, the x becomes \"{x}, {x}!\".\nState x.\nIf x is a text:\n    The x becomes x joined to x.\nDone.\nState x.",
         "8\n16 hops\n16 hops, 16 hops!\n16 hops, 16 hops!16 hops, 16 hops!"),
        // A voidable: a number, a text, and an object read through its field.
        ("Define object cat with (the text name).\nDefine the voidable number v as 5.\nIf v is not void, the v becomes v + 1.\nState v but void is 0.\nDefine the voidable text w as \"a\".\nIf w is not void, the w becomes w joined to \"b\".\nState w but void is \"none\".\nDefine the voidable cat c as a new cat { the name \"Tom\" }.\nIf c is not void, the c becomes a new cat { the name \"{c's name}my\" }.\nIf c is not void, state c's name.",
         "6\nab\nTommy"),
        // A container, whose region is asked after the value is checked and infers it again.
        ("Define the voidable series of number s as a series with (1, 2).\nIf s is not void:\n    The s becomes s.\nDone.\nIf s is not void, state s.\nDefine the (number or series of number) m as a series with (3, 4).\nIf m is not a number, the m becomes item 2 of m.\nState m.",
         "(1, 2)\n4"),
        // A method of the narrowed value, whose receiver the region checks look at again.
        ("Define object box with (the series of number items):\n    Bind series of number to items-of:\n        Return one's items.\n    Done.\nDone.\nDefine the (box or series of number) x as a new box { the items a series of number with (1, 2) }.\nIf x is a box, the x becomes cast x's items-of.\nState x.",
         "(1, 2)"),
        // The Otherwise, and a guard that leaves.
        ("Bind number to grow, given (the voidable number n):\n    If n is void, return 0.\n    The n becomes n + 1.\n    Return n but void is 0.\nDone.\nState cast grow on (4).\nState cast grow on (void).\nDefine the (number or text) x as 4.\nIf x is a text, state \"a text\".\nOtherwise, the x becomes x - 1.\nState x.",
         "5\n0\n3"),
        // Tested again on every turn, so the loop is no matter.
        ("Define the (number or text) x as 1.\nDefine turns as 0.\nWhile turns is less than 3, repeat:\n    If x is a number, the x becomes x * 2.\n    The turns becomes turns + 1.\nDone.\nState x.",
         "8"),
        // The same test inside itself: the outer one still holds past it, and in the arm after one that ends it.
        ("Define the (number or text) x as 4.\nIf x is a number:\n    If x is a number, state x + 1.\n    State x * 2.\n    If x is a text:\n        The x becomes \"a\".\n    Done.\n    Otherwise, state x * 3.\nDone.",
         "5\n8\n12"),
        // A loop that only reads the name keeps the narrowing.
        ("Define the (number or text) x as 4.\nIf x is a number:\n    For each n in a series with (1, 2), repeat:\n        State x * n.\n    Done.\nDone.",
         "4\n8"),
    ];

    /// <summary>Read on a second turn, when the first may have given the name another kind of value.</summary>
    internal static readonly string[] Refused =
    [
        "Define the (number or text) x as 4.\nDefine turns as 0.\nIf x is a number:\n    While turns is less than 2, repeat:\n        State x * 2.\n        The x becomes \"a\".\n        The turns becomes turns + 1.\n    Done.\nDone.",
        "Define the (number or text) x as 4.\nIf x is a number:\n    For each n in a series with (1, 2), repeat:\n        The x becomes \"{x * 2}\".\n    Done.\nDone.",
        "Define the (number or text) x as 4.\nIf x is a number:\n    Repeat:\n        The x becomes \"{x * 2}\".\n    Until x is a text.\nDone.",
        "Define the voidable number x as 4.\nIf x is not void:\n    While x is less than 10, repeat:\n        The x becomes void.\n    Done.\nDone.",
        "Define pages as a map from text to number with (\"a\" : 1, \"b\" : 2).\nDefine the voidable number x as 4.\nIf x is not void:\n    For each page in pages, repeat:\n        State x + 1.\n        If true, the x becomes void.\n    Done.\nDone.",
        "Pull a book on collections.\n    Define marks as a set of number with (1, 2).\n    Define the (number or text) x as 4.\n    If x is a number:\n        For each mark in marks, repeat:\n            State x * 2.\n            The x becomes \"a\".\n        Done.\n    Done.\nDone.",
        // Tested again inside, where the inner arm gives it a new value: the outer test is over too.
        "Define the (number or text) x as 4.\nIf x is a number:\n    If x is a number:\n        The x becomes \"a\".\n    Done.\n    State x * 2.\nDone.",
        "Define the voidable number x as 4.\nIf x is not void:\n    If x is not void, the x becomes void.\n    State x * 2.\nDone.",
        "Define the (number or text) x as 4.\nDefine go as true.\nIf x is a number:\n    If go and x is a number:\n        The x becomes \"a\".\n    Done.\n    State x * 2.\nDone.",
        "Define the (number or text) x as 4.\nIf x is a number:\n    If x is a text, state \"no\".\n    Otherwise, the x becomes \"a\".\n    State x * 2.\nDone.",
        // The same where a guard inside a block proved it again: the block's end puts nothing back.
        "Bind number to outer, given (the (number or text) x):\n    If x is a number:\n        Pull a rabbit.\n            If x is a text, return 0.\n            The x becomes \"a\".\n        Done.\n        State x * 2.\n    Done.\n    Return 1.\nDone.\nState cast outer on (4).",
        // After the new value, the narrowing is over.
        "Define the (number or text) x as 4.\nIf x is a number:\n    The x becomes x * 2.\n    State x * 2.\nDone.",
    ];

    internal static IEnumerable<string> Programs => Accepted.Select(a => a.Source);

    public static TheoryData<string, string> AcceptedPrograms()
    {
        var data = new TheoryData<string, string>();
        foreach (var (source, prints) in Accepted) data.Add(source, prints);
        return data;
    }

    public static TheoryData<string> RefusedPrograms()
    {
        var data = new TheoryData<string>();
        foreach (var source in Refused) data.Add(source);
        return data;
    }

    [Theory]
    [MemberData(nameof(AcceptedPrograms))]
    public void ANewValue_ReadsTheNameAsTheTestLeftIt(string source, string prints)
    {
        Assert.Equal(prints, InterpretRaw(source).ReplaceLineEndings("\n").TrimEnd('\n'));
        Assert.Equal(InterpretRaw(source), CompileRaw(source));
    }

    [Theory]
    [MemberData(nameof(RefusedPrograms))]
    public void ANarrowingAnotherTurnMayHaveEnded_IsRefused(string source) =>
        Assert.Throws<Cufet.Interpreter.TypeException>(() => InterpretRaw(source));
}
