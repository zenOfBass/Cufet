using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;
namespace Cufet.Compiler.Tests;

/// <summary>
/// Places that are not there, values that are not held, and answers too large for a number: each is an
/// exception a program can catch, in the same words on both backends.
/// </summary>
/// <remarks>
/// ★ Found 2026-12-25 by running small programs through both. The compiler written in Cufet had the same
/// ones, so <see cref="CompilerParityTests"/> and <see cref="CheckerParityTests"/> take these programs too.
/// </remarks>
public class PipelineLimitsTests : PipelineTestBase
{
    /// <summary>Every program here, for the checker and compiler written in Cufet.</summary>
    internal static readonly string[] Programs =
    [
        InsertAndRemove_AtAPlaceThatIsNotThere_Stop_Source,
        RemoveValue_ThatIsNotThere_Stops_Source,
        AnInsertThatStops_InsideARabbit_LeavesAllocationWhereItWas_Source,
        AnItemOfACatalog_CanBeSetAndRemoved_Source,
        AnAnswerTooLargeForANumber_CanBeCaught_Source,
        ARangeUpToTheLargestNumber_Ends_Source,
        APlacePastWhatAnIntHolds_IsAPlaceThatIsNotThere_Source,
        DividingAndRemainders_AtTheEdgeOfWhatANumberHolds_Source,
        RemovingFromAChase_CountsItsPlacesAsASeriesDoes_Source,
    ];

    // Neither was checked compiled: an insert after item 9 of three wrote past the buffer, and removing from
    // an empty series left its length at -1 (2026-12-25).
    private const string InsertAndRemove_AtAPlaceThatIsNotThere_Stop_Source = """
        Define xs as a series with (1, 2, 3).
        Define es as a series of number.
        Try to:
            Insert 5 after item 9 of xs.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            Remove item 9 from xs.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            Remove the first item from es.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            Remove the last item from es.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        State xs.
        Insert 4 into es.
        State es.
        """;

    [Fact]
    public void InsertAndRemove_AtAPlaceThatIsNotThere_Stop() =>
        AssertBothSay(InsertAndRemove_AtAPlaceThatIsNotThere_Stop_Source, """
            There's no item 9 — 'xs' has 3 items (you can reach items 1 through 3). This happened on line 4.
            There's no item 9 — 'xs' has 3 items (you can reach items 1 through 3). This happened on line 11.
            There's no item 1 — 'es' is empty. This happened on line 18.
            Can't access the last item — 'es' is empty on line 25.
            (1, 2, 3)
            (4)
            """);

    // Compiled, it did nothing and carried on. The names are the ones a read uses.
    private const string RemoveValue_ThatIsNotThere_Stops_Source = """
        Define object bag with (the series of number items).
        Define b as a new bag { the items a series of number with (1, 2) }.
        Define xs as a series with (1, 2).
        Try to:
            Remove 9 from xs.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            Remove 9 from b's items.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            Insert 9 after item 7 of b's items.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        State xs.
        State b's items.
        """;

    [Fact]
    public void RemoveValue_ThatIsNotThere_Stops() =>
        AssertBothSay(RemoveValue_ThatIsNotThere_Stops_Source, """
            Value not found in 'xs' on line 5.
            Value not found in 'b''s items on line 12.
            There's no item 7 — 'b's items' has 2 items (you can reach items 1 through 2). This happened on line 19.
            (1, 2)
            (1, 2)
            """);

    // The insert was allocating for the outer rabbit's series when it stopped, and nothing put that back:
    // compiled, `kept` was then made in that rabbit's memory, which had just been let go.
    private const string AnInsertThatStops_InsideARabbit_LeavesAllocationWhereItWas_Source = """
        Define size as 3.
        Try to:
            Pull a rabbit.
                Define names as a series of text.
                Pull a rabbit.
                    Insert "one {size}" after item 9 of names.
                Done.
            Done.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Define kept as "kept {size}".
        Pull a rabbit.
            Define other as "something longer {size}".
            State other.
        Done.
        State kept.
        """;

    [Fact]
    public void AnInsertThatStops_InsideARabbit_LeavesAllocationWhereItWas() =>
        AssertBothSay(AnInsertThatStops_InsideARabbit_LeavesAllocationWhereItWas_Source, """
            There's no item 9 — 'names' is empty. This happened on line 6.
            something longer 3
            kept 3
            """);

    // Both asked for the element type exactly, and no value is a `(number or text)` on its own.
    private const string AnItemOfACatalog_CanBeSetAndRemoved_Source = """
        Define things as a catalog of (number or text) with (1, "two", 3).
        Item 1 of things becomes "three".
        Remove "two" from things.
        State things.
        Remove 3 from things.
        State things.
        Define v as a series of voidable number.
        Insert 1 into v.
        Insert 2 into v.
        Item 1 of v becomes void.
        State v.
        Remove void from v.
        State v.
        Define object cat with (the text name).
        Define object dog with (the text name).
        Define pets as a catalog of (cat or dog) with (a new cat { the name "tom" }, a new dog { the name "rex" }).
        Item 1 of pets becomes a new dog { the name "fido" }.
        Remove a new dog { the name "rex" } from pets.
        State pets.
        """;

    [Fact]
    public void AnItemOfACatalog_CanBeSetAndRemoved() =>
        AssertBothSay(AnItemOfACatalog_CanBeSetAndRemoved_Source, """
            (three, 3)
            (three)
            (void, 2)
            (2)
            (dog(name: fido))
            """);

    // It ended the program on both backends: with .NET's own exception interpreted, and compiled by leaving.
    private const string AnAnswerTooLargeForANumber_CanBeCaught_Source = """
        Define top as 79228162514264337593543950335.
        Try to:
            State top + 1.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            State 0 - top - 1.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            State top * 2.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            State top / 0.5.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            Increment top by 1.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        State top + 0.4.
        Pull a book on collections.
            Define m as a matrix with 1 by 1 filled with top.
            Try to:
                State m * 2.
            Done.
            In case of exception:
                State the message of the exception.
                Suppress the exception.
            Done.
        Done.
        """;

    [Fact]
    public void AnAnswerTooLargeForANumber_CanBeCaught() =>
        AssertBothSay(AnAnswerTooLargeForANumber_CanBeCaught_Source, """
            The answer is larger than a number can hold — the largest is 79228162514264337593543950335. This happened on line 3.
            The answer is larger than a number can hold — the largest is 79228162514264337593543950335. This happened on line 10.
            The answer is larger than a number can hold — the largest is 79228162514264337593543950335. This happened on line 17.
            The answer is larger than a number can hold — the largest is 79228162514264337593543950335. This happened on line 24.
            The answer is larger than a number can hold — the largest is 79228162514264337593543950335. This happened on line 31.
            79228162514264337593543950335
            The answer is larger than a number can hold — the largest is 79228162514264337593543950335. This happened on line 41.
            """);

    // The step past the last item overflowed. A range is over there, whatever it runs to.
    private const string ARangeUpToTheLargestNumber_Ends_Source = """
        Define top as 79228162514264337593543950335.
        For each n in range top - 1 to top, state n.
        State range top - 5 to top counting by 3.
        """;

    [Fact]
    public void ARangeUpToTheLargestNumber_Ends() =>
        AssertBothSay(ARangeUpToTheLargestNumber_Ends_Source, """
            79228162514264337593543950334
            79228162514264337593543950335
            (79228162514264337593543950330, 79228162514264337593543950333)
            """);

    // Interpreted, .NET's OverflowException. Compiled it wrapped, so item 4294967297 was item 1.
    private const string APlacePastWhatAnIntHolds_IsAPlaceThatIsNotThere_Source = """
        Define xs as a series with (1, 2).
        Define far as 4294967297.
        Define huge as 1e20.
        Try to:
            State item far of xs.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            Item far of xs becomes 3.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        Try to:
            State item (0 - far) of xs.
        Done.
        In case of exception:
            State the message of the exception.
            Suppress the exception.
        Done.
        State the characters from 1 to huge of "abc".
        State "[{the characters from huge to huge of "abc"}]".
        State "[{the characters from 1 to (0 - 5) of "abc"}]".
        State the last 100000000000 characters of "abc".
        """;

    [Fact]
    public void APlacePastWhatAnIntHolds_IsAPlaceThatIsNotThere() =>
        AssertBothSay(APlacePastWhatAnIntHolds_IsAPlaceThatIsNotThere_Source, """
            There's no item 4294967297 — 'xs' has 2 items (you can reach items 1 through 2). This happened on line 5.
            There's no item 4294967297 — 'xs' has 2 items (you can reach items 1 through 2). This happened on line 12.
            There's no item -4294967297 — 'xs' has 2 items (you can reach items 1 through 2). This happened on line 19.
            abc
            []
            []
            abc
            """);

    // Compiled, the first stopped the program and the remainders were wrong: the quotient was rounded first.
    private const string DividingAndRemainders_AtTheEdgeOfWhatANumberHolds_Source = """
        State 10000000000000000000000000 / 1.0000000000000000000000000001.
        State 1e28 / 3.0000000000000000000000000001.
        State 79228162514264337593543950335 % 0.7.
        State 1e28 % 0.0000000000000000000000000003.
        State (0 - 1e28) % 0.7.
        """;

    [Fact]
    public void DividingAndRemainders_AtTheEdgeOfWhatANumberHolds() =>
        AssertBothSay(DividingAndRemainders_AtTheEdgeOfWhatANumberHolds_Source, """
            9999999999999999999999999.999
            3333333333333333333333333333.2
            0
            0.0000000000000000000000000001
            -0.5
            """);

    // A computed place of -1 was taken for the last character.
    private const string RemovingFromAChase_CountsItsPlacesAsASeriesDoes_Source = """
        Pull a book on collections.
            Define c as a chase.
            Insert "abc" into c.
            Define zero as 0.
            Try to:
                Remove item zero - 1 from c.
            Done.
            In case of exception:
                State the message of the exception.
                Suppress the exception.
            Done.
            Try to:
                Remove "z" from c.
            Done.
            In case of exception:
                State the message of the exception.
                Suppress the exception.
            Done.
            Try to:
                Remove "ab" from c.
            Done.
            In case of exception:
                State the message of the exception.
                Suppress the exception.
            Done.
            Remove the last item from c.
            State c.
        Done.
        """;

    [Fact]
    public void RemovingFromAChase_CountsItsPlacesAsASeriesDoes() =>
        AssertBothSay(RemovingFromAChase_CountsItsPlacesAsASeriesDoes_Source, """
            There's no item -1 — 'c' has 3 items (you can reach items 1 through 3). This happened on line 6.
            Character not found in 'c' on line 13.
            'Remove' from a chase takes exactly one character, and "ab" is 2. This happened on line 20.
            (a, b)
            """);

    // What a series cannot hold is still refused: setting and removing follow the rule `Insert` does.
    [Theory]
    [InlineData("Define xs as a series with (1, 2).\nItem 1 of xs becomes \"a\".")]
    [InlineData("Define xs as a series with (1, 2).\nRemove \"a\" from xs.")]
    [InlineData("Define xs as a series with (1, 2).\nItem 1 of xs becomes void.")]
    [InlineData("Define cs as a catalog of (number or text) with (1).\nItem 1 of cs becomes true.")]
    [InlineData("Define cs as a catalog of (number or text) with (1).\nRemove true from cs.")]
    public void SettingAndRemoving_AValueTheSeriesCannotHold_AreRefused(string source) =>
        Assert.Throws<TypeException>(() => new TypeChecker().Check(new Parser(new CufetLexer(source).Tokenize()).Parse()));

    // The same programs watched by the sanitizers: a write past a series can print the right answer.
    [LinuxFact]
    public void NoneOfThem_TouchesMemoryItShouldNot()
    {
        foreach (var source in Programs)
            Assert.Equal(Interpret(source), CompileSanitized(source));
    }

    /// <remarks>★ Against the words themselves, not only each other: two backends can agree on a wrong answer.</remarks>
    private static void AssertBothSay(string source, string expected)
    {
        Assert.Equal(Norm(expected), Interpret(source));
        Assert.Equal(Norm(expected), Compile(source));
    }
}
