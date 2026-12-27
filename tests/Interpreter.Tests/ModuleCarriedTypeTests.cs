using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// A module may hold TYPE declarations as well as members, and that is the only way a type crosses
/// a file boundary.
/// </summary>
/// <remarks>
/// <para>
/// ★★ **Members are what an object HAS; declarations are what a module CARRIES.** A type is not
/// reached with <c>'s</c> and no interface can require one, so it is not a member — which is why
/// only a module may hold one, and why an object body otherwise takes nothing but methods.
/// </para>
/// <para>
/// ★ **The surface came from the language, not from a design session.** <c>matrix</c> already
/// arrived bare inside <c>Pull a book on collections.</c> and was refused outside it, so a carried
/// type reads the same way and needed no new spelling. <c>RegisterScopedType</c> had exactly one
/// entry until now.
/// </para>
/// <para>
/// ⚠ A carried type is lifted to the top level under a name with a space in it, so the tests below
/// that check OUTPUT are also checking that the lift never shows — a reader must see the name they
/// wrote. Both backends leaked the lifted name identically before this shipped, which is precisely
/// the kind of fault the oracle cannot see.
/// </para>
/// </remarks>
[Collection("SourceMap")]
public class ModuleCarriedTypeTests : IDisposable
{
    private readonly string _dir = Path.Combine(
        Path.GetTempPath(), "cufet-carried-" + Guid.NewGuid().ToString("n"));

    public ModuleCarriedTypeTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        SourceMap.Current = null;
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private void Write(string name, string body) =>
        File.WriteAllText(Path.Combine(_dir, name + ".cufe"), body);

    private string Run(string source)
    {
        var checker = new TypeChecker { SourceDirectory = _dir };
        SourceMap.Current = checker.Sources;
        var program = checker.Check(new Parser(new CufetLexer(source).Tokenize()).Parse());
        var output = new StringWriter();
        new Interpreter(output).Execute(program);
        return output.ToString().Replace("\r\n", "\n").TrimEnd('\n');
    }

    private TypeException Refused(string source) =>
        Assert.Throws<TypeException>(() => Run(source));

    private const string Shapes = """
        Define object shapes with () and module:
            Define object point with (the number across, the number up):
                Bind number to sum:
                    Return one's across + one's up.
                Done.
            Done.

            Bind point to origin:
                Return a new point { the across 0, the up 0 }.
            Done.

            Bind number to total, given (the point which):
                Return cast which's sum.
            Done.
        Done.

        """;

    // ── What carrying a type buys ──────────────────────────────────────────

    [Fact]
    public void APulledModulesTypeIsInScopeByItsShortName()
    {
        Assert.Equal("7", Run(Shapes + """
            Pull a shapes.
                Define here as a new point { the across 3, the up 4 }.
                State cast here's sum.
            Done.
            """));
    }

    [Fact]
    public void AValueOfACarriedTypeGoesBackIntoTheModule()
    {
        // The caller HOLDS one and hands it back — which is the whole point. A module that could
        // only make them and never take one would need no visible type at all.
        Assert.Equal("7", Run(Shapes + """
            Pull a shapes.
                Define here as a new point { the across 3, the up 4 }.
                State cast shapes's total on (here).
            Done.
            """));
    }

    [Fact]
    public void TheCarriedTypeIsGoneAfterDone()
    {
        // A pull is a scope, and the type it introduces leaves with it — the same rule `matrix`
        // has followed since collections shipped.
        var ex = Refused(Shapes + """
            Pull a shapes.
                State cast shapes's origin.
            Done.
            Define there as a new point { the across 1, the up 1 }.
            """);
        Assert.Contains("point", ex.Message);
    }

    [Fact]
    public void ACarriedTypeAnnotatesASeries()
    {
        // ⚠ REGRESSION. The annotation was taken as WRITTEN while the elements resolved to the
        // lifted name, so a series of exactly the right thing was refused: "you said this is a
        // series of points … you're trying to put a point in shapes item in it."
        Assert.Equal("2", Run(Shapes + """
            Pull a shapes.
                Define corners as a series of point with (
                    a new point { the across 1, the up 2 },
                    a new point { the across 3, the up 4 }).
                State the number of corners.
            Done.
            """));
    }

    [Fact]
    public void TheLiftedNameNeverShows()
    {
        // ⚠⚠ A carried type is lifted to `point in shapes`, and printing one used to say so. Both
        // backends leaked the same name and therefore AGREED, so no oracle comparison could fail —
        // the reader was the only thing that could catch it.
        Assert.Equal("point(across: 0, up: 0)", Run(Shapes + """
            Pull a shapes.
                State cast shapes's origin.
            Done.
            """));
    }

    [Fact]
    public void TheLiftedNameNeverShowsInAnErrorEither()
    {
        // ⚠ The leak had TWO halves and the first fix caught one. Printed values went through
        // `DisplayName`; type names in DIAGNOSTICS did not, so a refusal said
        // `(red in kinds or green in kinds)` — the internal name, in the place a reader is most
        // likely to meet it. `'s` on a union is refused (it needs `Judge` to narrow), which is what
        // makes this a cheap way to ask a message what it calls a carried type.
        var ex = Refused("""
            Define object kinds with () and module:
                Define object red with ():
                    Bind text to name: Return "red". Done.
                Done.
                Define object green with ():
                    Bind text to name: Return "green". Done.
                Done.
                Bind text to describe, given ((red or green) which):
                    Return cast which's name.
                Done.
            Done.

            Pull a kinds.
                State cast kinds's describe on (a new red { }).
            Done.
            """);
        Assert.Contains("(red or green)", ex.Message);
        Assert.DoesNotContain(" in kinds", ex.Message);
    }

    // ⚠ And a THIRD half: a refusal that names its type itself rather than through FormatType —
    // about 170 of them put a name into prose. Each of these said 'point in shapes' until every
    // refusal's message was passed through one funnel. Found by the checker written in Cufet.
    [Theory]
    [InlineData("Define here as a new point { the across 1, the up \"x\" }.", "field 'up' of 'point' must be a number")]
    [InlineData("Define here as a new point { the across 1 }.", "field 'up' of 'point' is missing")]
    [InlineData("Define here as a new point { the across 1, the up 2 }.\n    State here's middle.", "'point' has no field, getter, or method named 'middle'")]
    [InlineData("Define here as a new point { the across 1, the up 2 }.\n    State here's sum.", "'sum' is a method of 'point'")]
    public void TheLiftedNameNeverShowsInARefusalThatNamesItsType(string line, string expected)
    {
        var ex = Refused(Shapes + "Pull a shapes.\n    " + line + "\nDone.\n");
        Assert.Contains(expected, ex.Message);
        Assert.DoesNotContain(" in shapes", ex.Message);
    }

    [Fact]
    public void AUnionOfCarriedTypesNarrowsWithJudge()
    {
        // ★ Unions come FREE. A union is built from object types, and those are carried — so the
        // rule reaches further than it was built for. Interfaces and axioms do NOT: a module body
        // takes `Define object` and nothing else, so "which declarations can a module carry" is
        // answered "object types, and whatever composes from them."
        Assert.Equal("it is red", Run("""
            Define object kinds with () and module:
                Define object red with ():
                    Bind text to name: Return "red". Done.
                Done.
                Define object green with ():
                    Bind text to name: Return "green". Done.
                Done.
                Bind text to describe, given ((red or green) which):
                    Judge which, where it is:
                        A red, return "it is red".
                        A green, return "it is green".
                    Done.
                Done.
            Done.

            Pull a kinds.
                State cast kinds's describe on (a new red { }).
            Done.
            """));
    }

    [Fact]
    public void TwoModulesMayEachCarryTheSameName()
    {
        // Falls out of the lift rather than being arranged: the module's own name is in the lifted
        // one, so there is nothing to collide.
        Assert.Equal("flat\nround", Run("""
            Define object plane with () and module:
                Define object shape with ():
                    Bind text to name: Return "flat". Done.
                Done.
                Bind text to describe: Return cast (a new shape { })'s name. Done.
            Done.

            Define object globe with () and module:
                Define object shape with ():
                    Bind text to name: Return "round". Done.
                Done.
                Bind text to describe: Return cast (a new shape { })'s name. Done.
            Done.

            Pull a plane.
                State cast plane's describe.
            Done.
            Pull a globe.
                State cast globe's describe.
            Done.
            """));
    }

    // ── Only a module may carry one ────────────────────────────────────────

    [Fact]
    public void AnOrdinaryObjectCannotCarryAType()
    {
        // The claim is what earns it. An object body takes members; carrying declarations is the
        // thing `module` now means, rather than being a marker that asks for nothing.
        var ex = Assert.Throws<ParseException>(() => Run("""
            Define object plain-thing with ():
                Define object inner with ():
                    Bind text to name: Return "no". Done.
                Done.
            Done.
            """));
        Assert.Contains("only a module may declare a type inside its body", ex.Message);
        Assert.Contains("'Define object plain-thing with module:'", ex.Message);   // the message names the fix
    }

    // ── Across a file boundary, which is the reason it exists ──────────────

    [Fact]
    public void ATypeCrossesAFileBoundary()
    {
        // ★ The case nothing could do before: a file's top level is private, and an object body
        // took only methods, so a type declared in one file was unreachable from any other.
        Write("shapes", Shapes);
        Assert.Equal("7", Run("""
            Pull a shapes.
                Define here as a new point { the across 3, the up 4 }.
                State cast here's sum.
            Done.
            """));
    }

    [Fact]
    public void AFilesOwnInterfaceDoesNotCrossEither()
    {
        // ⚠ It used to. `MakePrivate` had cases for object types, functions and constants and none
        // for an interface, so one written beside a module was visible to whoever loaded the file —
        // silently, and against the rule the rest of that pass exists to enforce.
        Write("kit", """
            Define interface speaker for the text function say.

            Define object kit with () and module:
                Bind text to name: Return "kit". Done.
            Done.
            """);
        var ex = Refused("""
            Pull a kit.
                State cast kit's name.
            Done.

            Define object mimic with () and speaker:
                Bind text to say: Return "copy". Done.
            Done.
            """);
        Assert.Contains("speaker", ex.Message);
    }

    [Fact]
    public void AFileStillUsesItsOwnInterface()
    {
        // ★ The other half, and the one the first fix broke. Hiding the DECLARATION is not enough:
        // conformance is a list of STRINGS on the object and an interface is also a TYPE, so a
        // rename that misses either leaves the file claiming to satisfy something it can no longer
        // name — private to the point of being unusable by its owner.
        Write("kit", """
            Define interface speaker for the text function say.

            Define object parrot with () and speaker:
                Bind text to say: Return "squawk". Done.
            Done.

            Define object kit with () and module:
                Bind text to relay, given (the speaker who):
                    Return cast who's say.
                Done.
                Bind text to own: Return cast one's relay on (a new parrot { }). Done.
            Done.
            """);
        Assert.Equal("squawk", Run("""
            Pull a kit.
                State cast kit's own.
            Done.
            """));
    }

    [Fact]
    public void AFilesOwnTypesStillDoNotCross()
    {
        // The privacy rule is unchanged: what a loaded file declares BESIDE its module is its own.
        // Carrying is an opt-in, not a hole.
        Write("kit", """
            Define object tally with (the number count):
                Bind number to doubled: Return one's count * 2. Done.
            Done.

            Define object kit with () and module:
                Bind number to five: Return 5. Done.
            Done.
            """);
        var ex = Refused("""
            Pull a kit.
                Define counted as a new tally { the count 2 }.
                State cast counted's doubled.
            Done.
            """);
        Assert.Contains("tally", ex.Message);
    }

    // ── A DECLARATION inside the pull may name the carried type ──────────────

    /// <remarks>
    /// <para>
    /// ⚠⚠ REFUSED until 2026-09-20, and the shape of the failure is what named the cause: a
    /// carried type resolved perfectly well inside a method BODY and only a SIGNATURE was
    /// refused, with *"'point' is not a defined type"*. `Pass1Hoist` walks the whole program with
    /// `AstSearch.EveryStatement`, descending into pull bodies, and gathers every signature
    /// before any pull scope exists — so the short name the pull introduces was not there yet.
    /// </para>
    /// <para>
    /// ★ It matters because it is what layering IS. A view or a controller takes the model's type
    /// as a parameter, and without this a program could split into files but not into layers:
    /// `tools/snake` had to keep its drawing in the main program and say so in a comment.
    /// </para>
    /// <para>
    /// ⚠ The fix is a rewrite before the hoist, NOT a looser resolver. Leaving the name alone for
    /// a later pass — the way a builtin book's type is left alone — was tried first and made the
    /// checker accept it while the CODE GENERATOR crashed on the unlifted name, turning a clear
    /// refusal into an internal error. See ModuleTypeLifting.RewriteInsidePulls.
    /// </para>
    /// </remarks>
    [Fact]
    public void ADeclarationInsideThePull_MayNameTheCarriedTypeInItsSignature()
    {
        Assert.Equal("7", Run(Shapes + """
            Pull a shapes.
                Bind number to add-up, given (the point which):
                    Return cast which's sum.
                Done.

                State cast add-up on (a new point { the across 3, the up 4 }).
            Done.
            """));
    }

    /// <remarks>
    /// ★★ The case the snake project actually needed, and the one worth having as a FILE: a book
    /// in its own file, written inside a pull of the model, whose published member takes the
    /// model's carried type. That is a view taking model values — the difference between
    /// splitting a program into files and splitting it into layers.
    /// </remarks>
    /// <remarks>
    /// ★ It keeps its own dependency: the program below pulls `viewer` and never mentions
    /// `shapes`, yet hands `viewer` a `point` it made from its own pull of the model.
    /// </remarks>
    [Fact]
    public void ABookInItsOwnFile_MayTakeAPulledModulesCarriedTypeAsAParameter()
    {
        Write("shapes", Shapes);
        Write("viewer", """
            Pull a shapes.
                Define object viewer with () and book:
                    Bind number to describe, given (the point which):
                        Return cast which's sum.
                    Done.
                Done.
            Done.
            """);

        Assert.Equal("7", Run("""
            Pull a shapes.
                Pull a book on viewer.
                    State cast viewer's describe on (a new point { the across 3, the up 4 }).
                Done.
            Done.
            """));
    }

    /// <remarks>
    /// ⚠ The capture the rewrite must NOT make. A block that declares its own `point` means its
    /// own, and substituting the pulled module's lifted name there would silently retype it.
    /// </remarks>
    [Fact]
    public void ATypeTheBlockDeclaresItself_IsNotCapturedByThePulledOne()
    {
        Assert.Equal("100", Run(Shapes + """
            Pull a shapes.
                Define object point with (the number score):
                    Bind number to worth:
                        Return one's score.
                    Done.
                Done.

                Bind number to value-of, given (the point which):
                    Return cast which's worth.
                Done.

                State cast value-of on (a new point { the score 100 }).
            Done.
            """));
    }
}
