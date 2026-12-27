using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// `Pull &lt;module&gt;` — a writer's own object brought into scope the same way a book is.
/// </summary>
/// <remarks>
/// <para>
/// ★ The point of the feature is that pulling is ONE mechanism: a module is an object that says it
/// is one, and `Pull` is how you bring it into scope. A book is a library the language ships.
///
/// ⚠ They share the mechanism, not the spelling. A bundled book is pulled as a book
/// (`Pull a book on math.`); the plain form is for a module you defined. This note used to say the
/// two were interchangeable at the pull site — see ABundledBook_IsRefusedByThePlainForm for why
/// that was an accident rather than a decision.
/// </para>
/// <para>
/// It is not new syntax. `Pull a rabbit.` was always this shape, and the article is noise — which
/// is why `Pull greeting-kit.` and `Pull a greeting-kit as kit.` are the same form with different
/// words in it.
/// </para>
/// </remarks>
public class ModulePullTests
{
    private static string Run(string source)
    {
        var tokens  = new CufetLexer(source).Tokenize();
        var parsed  = new Parser(tokens).Parse();
        var program = new TypeChecker().Check(parsed);
        var output  = new System.IO.StringWriter();
        new Interpreter(output).Execute(program);
        return output.ToString().Replace("\r\n", "\n").TrimEnd('\n');
    }

    private const string Kit = """
        Define object greeting-kit with () and module:
            Bind text to greet, given (the text who):
                Return "hello, " joined to who.
            Done.
        Done.

        """;

    [Fact]
    public void AModuleIsPulledByName()
    {
        Assert.Equal("hello, world", Run(Kit + """
            Pull greeting-kit.
                State cast greeting-kit's greet on ("world").
            Done.
            """));
    }

    [Fact]
    public void TheArticleIsNoise()
    {
        // `Pull a greeting-kit.` and `Pull greeting-kit.` are the same statement — articles carry no
        // scope anywhere in Cufet, which is what lets this form read naturally for any name.
        Assert.Equal("hello, world", Run(Kit + """
            Pull a greeting-kit.
                State cast greeting-kit's greet on ("world").
            Done.
            """));
    }

    [Fact]
    public void AModuleCanBeAliased()
    {
        // The same `as` clause `Pull a rabbit as hopper.` already had.
        Assert.Equal("hello, aliased", Run(Kit + """
            Pull greeting-kit as kit.
                State cast kit's greet on ("aliased").
            Done.
            """));
    }

    /// <summary>
    /// A pull is a scope: the binding is gone after `Done.`
    /// </summary>
    /// <remarks>
    /// ★ Caught by the CHECKER as of 2026-08-20. This note used to record the opposite — that it
    /// was a runtime failure, because an unresolvable name inferred as null and was deferred — and
    /// called it "a pre-existing gap". The gap is closed where the scope is FINAL: after `Done.`
    /// nothing can bring the binding back, so the checker refuses instead of letting the program
    /// start. A detached body still defers, since a method resolves names where it is CALLED.
    /// </remarks>
    [Fact]
    public void TheBindingLeavesScopeAtDone()
    {
        var ex = Assert.Throws<TypeException>(() => Run(Kit + """
            Pull greeting-kit.
                State cast greeting-kit's greet on ("inside").
            Done.
            State cast greeting-kit's greet on ("outside").
            """));
        Assert.Contains("greeting-kit", ex.Message);
    }

    // ── What `module` is for ───────────────────────────────────────────────

    [Fact]
    public void AnObjectThatDoesNotSayItIsAModule_CannotBePulled()
    {
        // ★ The marker requires no METHODS, but it does require the claim. Being pullable is
        // something an author declares, not something every object turns out to have — otherwise
        // the interface would be decorative and `Pull` would accept anything with a name.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define object plain-thing with ():
                Bind text to greet, given (the text who): Return "nope". Done.
            Done.

            Pull plain-thing.
                State cast plain-thing's greet on ("x").
            Done.
            """));
        Assert.Contains("is not a module", ex.Message);
        Assert.Contains("'Define object plain-thing with module:'", ex.Message);   // the message names the fix
    }

    // Only the interpreter refused this, on reaching the pull: the check passed, and a compiled
    // program read every field as zero.
    [Theory]
    [InlineData("module", "Pull counter.", "with (the number tally)")]
    [InlineData("book", "Pull a book on counter.", "with (the number tally)")]
    [InlineData("region", "Pull a counter.", "with (the number tally)")]
    [InlineData("module", "Pull counter as c.", "with (the number tally with default 3)")]
    [InlineData("module", "Pull counter.", "with (number)")]
    public void AModuleWithFields_IsRefusedBeforeAnythingRuns(string kind, string pull, string fields)
    {
        var ex = Assert.Throws<TypeException>(() => Run($"""
            Define object counter {fields} and {kind}:
                Bind number to one-more, given (the number n), n + 1.
            Done.
            State "before".
            {pull}
                State 1.
            Done.
            """));
        Assert.Contains("'counter' has fields, so it can't be pulled", ex.Message);
        Assert.Contains("a new counter { ... }", ex.Message);   // the message names the way that works
        Assert.Contains("line 5", ex.Message);                  // at the pull
    }

    [Fact]
    public void AModuleWhoseFieldsComeFromAnEmbeddedObject_IsRefusedToo()
    {
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define object base with (the number age).
            Define object counter with () and as a base and module:
                Bind number to older, given (the number n), one's age + n.
            Done.
            Pull counter.
                State cast counter's older on (1).
            Done.
            """));
        Assert.Contains("'counter' has fields, so it can't be pulled", ex.Message);
        Assert.Contains("nowhere to put a value for 'age'", ex.Message);
    }

    // Following `as a <type>` from one to the other never came back, and the check died of it:
    // the circle was refused only when the definitions were reached, below the line that used it.
    [Theory]
    [InlineData("Define c as a new counter { the age 1 }.")]
    [InlineData("Pull counter.\n    State 1.\nDone.")]
    [InlineData("Bind number to age-of, given (the counter c), c's age.")]
    [InlineData("State 1.")]
    public void ObjectsThatEmbedEachOther_AreRefusedWhereverTheyAreUsed(string use)
    {
        var ex = Assert.Throws<TypeException>(() => Run(use + """

            Define object base with (the number age) and as a counter.
            Define object counter with () and as a base and module.
            """));
        Assert.Contains("'base' contains itself", ex.Message);
    }

    [Fact]
    public void AModuleWithAnEmbeddedObjectThatHasNoFields_IsPulled()
    {
        Assert.Equal("2", Run("""
            Define object base:
                Bind number to next, given (the number n), n + 1.
            Done.
            Define object counter with () and as a base and module.
            Pull counter.
                State cast counter's next on (1).
            Done.
            """));
    }

    [Fact]
    public void AModuleWithFields_CanStillBeMade()
    {
        Assert.Equal("4", Run("""
            Define object counter with (the number tally) and module:
                Bind number to next, one's tally + 1.
            Done.
            Define c as a new counter { the tally 3 }.
            State cast c's next.
            """));
    }

    [Fact]
    public void ConformingToModuleRequiresNoMethods()
    {
        // The marker is empty on purpose. An object with nothing in it at all still conforms, which
        // is the proof that `module` is not quietly demanding a shape.
        Assert.Equal("pulled", Run("""
            Define object empty-module with () and module:
                Bind text to name: Return "pulled". Done.
            Done.

            Pull empty-module.
                State cast empty-module's name on ().
            Done.
            """));
    }

    [Fact]
    public void PullingSomethingThatDoesNotExist_SaysWhatCanBePulled()
    {
        var ex = Assert.Throws<TypeException>(() => Run("""
            Pull nowhere-thing.
                State "unreachable".
            Done.
            """));
        Assert.Contains("nothing named 'nowhere-thing' to pull", ex.Message);
    }

    // ── `book` is a subtype of `module`, and the spelling must match ───────

    /// <summary>
    /// A book is a module that owns no lifetime; a module may own one. Both are pulled, and the
    /// words say which.
    /// </summary>
    /// <remarks>
    /// ★★ The rule is not new — the bundled books enforced it from the start, and
    /// ABundledBook_IsRefusedByThePlainForm above is the same assertion about `math`. What was
    /// missing was any way for a WRITER to say which kind theirs was, so it could not generalize.
    /// `book` is that claim, and the bundled books stop being a privileged category.
    /// </remarks>
    [Fact]
    public void ABook_IsRefusedByThePlainForm()
    {
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define object trigonometry with () and book:
                Bind number to answer: Return 1. Done.
            Done.

            Pull a trigonometry.
                State cast trigonometry's answer.
            Done.
            """));
        Assert.Contains("is a book, so it is pulled as one", ex.Message);
        Assert.Contains("Pull a book on trigonometry.", ex.Message);   // the message names the fix
    }

    [Theory]
    [InlineData("Bind number to tug, given (the number turn), tug * 2.", "It was given 'turn', so check", "'cast one's tug on (…)'")]
    [InlineData("Bind number to tug, given (the number turn, the number wind), tug * 2.", "It was given 'turn' and 'wind', so check", "'cast one's tug on (…)'")]
    [InlineData("Bind number to tug, tug * 2.", "To run 'tug' again", "'cast one's tug'")]
    public void AMethodsOwnNameAsAValue_IsToldWhatItWasGiven(string method, string says, string andSays)
    {
        // It said 'tug' isn't defined, and to declare it as a module.
        var ex = Assert.Throws<TypeException>(() => Run($"Define object grace with module:\n    {method}\nDone."));
        Assert.Contains("'tug' is the function this line is in, not a value", ex.Message);
        Assert.Contains(says, ex.Message);
        Assert.Contains(andSays, ex.Message);
    }

    [Theory]
    [InlineData("Bind number to heave, 2.", "heave * 2", "'cast one's heave'")]
    [InlineData("Bind number to heave, 2.", "cast heave", "'cast one's heave'")]
    [InlineData("Bind number to heave, given (the number n), n.", "heave * 2", "'cast one's heave on (…)'")]
    [InlineData("Bind number to heave, given (the number n), n.", "cast heave on (turn)", "'cast one's heave on (…)'")]
    public void AnotherMethodWithoutOne_IsToldToUseOne(string other, string value, string says)
    {
        // As a value it said to declare 'heave' as a module; cast, to declare it as a function.
        var ex = Assert.Throws<TypeException>(() => Run(
            $"Define object grace with module:\n    {other}\n    Bind number to tug, given (the number turn), {value}.\nDone."));
        Assert.Contains("'heave' is a method of 'grace', and inside its methods a method is reached through 'one'", ex.Message);
        Assert.Contains(says, ex.Message);
    }

    [Fact]
    public void AModule_IsRefusedByTheBookForm()
    {
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define object terminal with () and module:
                Bind number to answer: Return 1. Done.
            Done.

            Pull a book on terminal.
                State cast terminal's answer.
            Done.
            """));
        Assert.Contains("is not a book", ex.Message);
        Assert.Contains("Pull a terminal.", ex.Message);
        Assert.Contains("'Define object terminal with book:'", ex.Message);   // …or say it is one
    }

    [Fact]
    public void ABookConformsToModuleToo()
    {
        // The subtype half: `and book` alone is enough to be pullable, with no `and module`
        // beside it. If it were not, every book would have to say both.
        Assert.Equal("1", Run("""
            Define object trigonometry with () and book:
                Bind number to answer: Return 1. Done.
            Done.

            Pull a book on trigonometry.
                State cast trigonometry's answer.
            Done.
            """));
    }

    [Fact]
    public void ThePluralFormAppliesOneSpellingToEveryName()
    {
        // ⚠ So a book and a module you hold one of cannot share a statement — they nest instead.
        // This is the wrinkle the rule brings, and it turned up in this file's own fixtures within
        // minutes of the rule landing.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define object held with () and module:
                Bind number to answer: Return 1. Done.
            Done.

            Pull books on math, and held.
                State cast held's answer.
            Done.
            """));
        Assert.Contains("is not a book", ex.Message);
    }

    [Fact]
    public void AModulesUnmetNeed_IsAdvisedInAWritableSpelling()
    {
        // ⚠ REGRESSION. The advice used to be `Pull books on math, and <module>.` — which the rule
        // above refuses the moment a reader follows it. One wrong answer replacing another.
        var ex = Assert.Throws<TypeException>(() => Run(ModuleNeedingMath + """
            Pull a needs-math.
                State cast needs-math's pi-times-square on (2).
            Done.
            """));
        Assert.Contains("Each is pulled by its own kind, so they nest", ex.Message);
        Assert.DoesNotContain("Pull books on math, and needs-math.", ex.Message);
    }

    // ── The bundled books are unchanged ────────────────────────────────────

    [Fact]
    public void TheBuiltinBookFormStillWorks()
    {
        // The `book on <name>` spelling stays — it reads better than `Pull a math.` — and nothing
        // about it changed.
        Assert.Equal("3.1415926535897932384626433833", Run("""
            Pull a book on math.
                State math's pi.
            Done.
            """));
    }

    /// <summary>
    /// ⚠ A BUNDLED BOOK IS PULLED AS A BOOK — the plain form is refused.
    /// </summary>
    /// <remarks>
    /// ★★ REVERSED 2026-08-21, and this test used to assert the opposite. It was called
    /// `ABookIsPulledByTheSameFormAsAModule` and its note called the plain form "the point of the
    /// whole exercise". It was not a decision anyone made — the general `Pull &lt;module&gt;` branch
    /// swallowed the name on its way past, and this test then pinned the accident.
    ///
    /// A book is a LIBRARY; a module is the writer's own object. The surface says which, and the
    /// long form is the one that reads: "a book on math" is natural English and "a math" is not.
    /// </remarks>
    [Fact]
    public void ABundledBook_IsRefusedByThePlainForm()
    {
        var ex = Assert.Throws<TypeException>(() => Run("""
            Pull math.
                State math's pi.
            Done.
            """));
        Assert.Contains("'math' is a book, so it is pulled as one", ex.Message);
        Assert.Contains("Pull a book on math.", ex.Message);
    }

    [Fact]
    public void ABundledBook_IsRefusedByThePlainFormEvenWithAnAlias()
    {
        var ex = Assert.Throws<TypeException>(() => Run("""
            Pull math as m.
                State m's pi.
            Done.
            """));
        Assert.Contains("is a book", ex.Message);
    }

    [Fact]
    public void ABookPulledByTheBookFormCanBeAliased()
    {
        Assert.Equal("3.1415926535897932384626433833", Run("""
            Pull a book on math as m.
                State m's pi.
            Done.
            """));
    }

    [Fact]
    public void ABookStillIntroducesItsTypes()
    {
        // `collections` brings the `matrix` type name into the block — book-specific behavior,
        // unaffected by which spelling is required to pull it.
        Assert.Equal("matrix((1, 3), (2, 4))", Run("""
            Pull a book on collections.
                State cast collections's transpose on (a matrix with ((1, 2), (3, 4))).
            Done.
            """));
    }

    [Fact]
    public void AModuleAndABookCanBeUsedTogether()
    {
        Assert.Equal("hello, world\n3.1415926535897932384626433833", Run(Kit + """
            Pull greeting-kit.
                State cast greeting-kit's greet on ("world").
                Pull a book on math.
                    State math's pi.
                Done.
            Done.
            """));
    }

    // ── A book's Cufet layer (0.16.0 arc, slice 1) ─────────────────────────
    //
    // ★★ `unique` is written in Cufet (Prelude/collections.cufe) and the native copy is DELETED,
    // so these tests reach the Cufet path or nothing — which is what makes them proof. A shadowed
    // native member would answer identically and prove only that shadowing works.

    [Fact]
    public void TheCufetLayerAnswersThroughThePulledName()
    {
        // Two fillings of one Cufet method through a book alias — generic-method instantiation
        // reached through a BookType-typed binding.
        Assert.Equal("(1, 2, 3)\n(a, b)", Run("""
            Pull a book on collections as c.
                State cast c's unique on (a series of number with (1, 2, 2, 3, 1)).
                State cast c's unique on (a series of text with ("a", "b", "a")).
            Done.
            """));
    }

    [Fact]
    public void TheNativeLayerStillAnswersThroughTheSameName()
    {
        // A member the Cufet layer does NOT define falls to the native book — the merge is member
        // by member, not book by book.
        Assert.Equal("1\nmatrix((1, 3), (2, 4))", Run("""
            Pull a book on collections as c.
                State cast c's minimum on (a series of number with (3, 1, 2)) but void is -1.
                State cast c's transpose on (a matrix with ((1, 2), (3, 4))).
            Done.
            """));
    }

    [Fact]
    public void TheLayerIsUsableInsideAFunctionDeclaredInThePull()
    {
        // A pulled book is a lexical capability — that carried the layer with it must not regress
        // when a book's binding starts carrying an instance.
        Assert.Equal("(x, y)", Run("""
            Pull a book on collections as c.
                Bind series of text to dedupe, given (the series of text names):
                    Return cast c's unique on (names).
                Done.
                State cast dedupe on (a series of text with ("x", "y", "x")).
            Done.
            """));
    }

    [Fact]
    public void ABundledBookNameCannotBeRedefined()
    {
        // `math` has no Cufet layer yet, so before this guard the definition was legal and simply
        // unpullable — the book shadowed it at the pull site, silently. Refusing at the definition
        // is the honest version.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define object math with () and module:
            Done.
            State "unreachable".
            """));
        Assert.Contains("comes with the language", ex.Message);
    }

    /// <summary>
    /// Stating a module prints it as the object it is, whoever wrote it.
    /// </summary>
    /// <remarks>
    /// ⚠ A book used to print `Cufet.Interpreter.Interpreter+BookValue` — `Format` had no arm for
    /// one, so it fell through to `val.ToString()`. The compiler already printed `math()`, so this
    /// was a divergence AND a host type name shown to a reader. The same fallthrough had leaked
    /// `MatrixValue` once before, which is recorded in a comment right beside it.
    /// </remarks>
    [Fact]
    public void StatingAModulePrintsItAsAnObject()
    {
        Assert.Equal("greeting-kit()\nmath()", Run(Kit + """
            Pull greeting-kit as kit.
                State kit.
                Pull a book on math.
                    State math.
                Done.
            Done.
            """));
    }

    /// <summary>
    /// ★★ The arc's finish line: a writer's object, a rabbit and a book are all `module` VALUES.
    /// </summary>
    /// <remarks>
    /// They pass by INHERITANCE rather than by any decision made about them: a module is an
    /// object, an object is first class, so a module is first class. Nothing in the checker asks
    /// which KIND of module arrived — which is the whole of what the 0.16.0 arc was for.
    /// ⚠ A book reaching here at all took binding the pulled name at its Cufet LAYER instead of
    /// at `BookType`; a BookType is not an object, so conformance had nothing to inherit from.
    /// </remarks>
    [Fact]
    public void EveryKindOfModulePassesAsAModuleValue()
    {
        Assert.Equal("kit\nrabbit\nbook", Run(Kit + """
            Bind text to which, given (the module m, the text label): Return label. Done.
            Pull greeting-kit as kit.
                State cast which on (kit, "kit").
            Done.
            Pull a rabbit as hopper.
                State cast which on (hopper, "rabbit").
            Done.
            Pull a book on math.
                State cast which on (math, "book").
            Done.
            """));
    }

    /// <summary>`and book and module` is refused — a book is already a module.</summary>
    /// <remarks>
    /// <para>
    /// ★★ It says nothing `and book` does not, and it READS as a claim to be both kinds at once,
    /// which is the one thing an object cannot be: `book` is-a `module`, and the difference is that
    /// a module may own a lifetime and a book may not. ⚠ MEASURED before the fix: both orders were
    /// accepted and the `module` was simply ignored — the object pulled as a book.
    /// </para>
    /// <para>
    /// ⚠ Refused at the DECLARATION, not the pull. The pull knows perfectly well what to do; it is
    /// the author's sentence that is wrong, and refusing at the use site would blame whoever pulled
    /// it rather than whoever wrote it.
    /// </para>
    /// </remarks>
    [Theory]
    [InlineData("and book and module")]
    [InlineData("and module and book")]
    public void DeclaringBothBookAndModule_IsRefused(string conformance)
    {
        var ex = Assert.Throws<TypeException>(() => Run($$"""
            Define object almanac with () {{conformance}}:
                Bind text to motto: Return "steady". Done.
            Done.

            Pull a book on almanac.
                State cast almanac's motto.
            Done.
            """));

        Assert.Contains("a book is already a module", ex.Message);
        // ★ The advice has to name a way OUT, and which one depends on something only the author
        // knows — so it offers both and says what decides between them.
        Assert.Contains("owns no lifetime", ex.Message);
        Assert.Contains("owns one", ex.Message);
    }

    /// <summary>A book a WRITER declared satisfies a `module` parameter, because `book` is-a `module`.</summary>
    /// <remarks>
    /// <para>
    /// ⚠⚠ THIS WAS BROKEN, and silently. The conformance check asked whether the object's declared
    /// interfaces literally contained `module`, which an object saying `and book` does not — so the
    /// one interface relationship the language has was honored at a PULL and not at a PARAMETER.
    /// The hint made it worse by advising *"Add 'and module' to its definition"* about something
    /// that already is one.
    /// </para>
    /// <para>
    /// ★ It hid because `examples/language/pennies.cufe` was the only `and book` in the repo and
    /// nothing passed it anywhere — the test above uses `math`, which reached the check through its
    /// Cufet layer's `and module`. Making the bundled books declare what they are is what walked
    /// into it, 2026-09-17.
    /// </para>
    /// </remarks>
    [Fact]
    public void ABookAWriterDeclared_SatisfiesAModuleParameter()
    {
        Assert.Equal("a writer's book", Run("""
            Define object almanac with () and book:
                Bind text to motto: Return "steady". Done.
            Done.

            Bind text to which, given (the module m, the text label): Return label. Done.

            Pull a book on almanac.
                State cast which on (almanac, "a writer's book").
            Done.
            """));
    }

    /// <summary>
    /// `rabbit` is a module's NAME, not a reserved word — so a writer may use it for their own.
    /// </summary>
    /// <remarks>
    /// ★ No bundled module's name is reserved: `math`, `collections` and `chance` are ordinary
    /// identifiers and always were. `rabbit` was the one exception, which is precisely what made
    /// the rabbit a privileged builtin rather than a module that ships in the box. What the books
    /// reserve is grammar — `book`, `books`, `on` — never identity.
    /// </remarks>
    [Fact]
    public void RabbitIsAName_NotAReservedWord()
    {
        Assert.Equal("42", Run("""
            Define rabbit as 42.
            State rabbit.
            """));
    }

    /// <summary>
    /// `book` and `books` are ordinary words too — the line below could not be written before.
    /// </summary>
    /// <remarks>
    /// ★ They appear in exactly ONE spelling, `Pull a book on <name>.`, and a word spent on a
    /// single construct is a name every writer loses forever. The `on` is what makes the word
    /// decidable without reserving it: `Pull a book on math.` and `Pull book.` differ in their
    /// second token. Same move as `rabbit` — recognize a word where it does a job rather than
    /// take it away everywhere.
    /// </remarks>
    [Fact]
    public void BookAndBooksAreNames_NotReservedWords()
    {
        Assert.Equal("Dune\nEmma", Run("""
            Define books as a series of text with ("Dune", "Emma").
            For each book in books, repeat:
                State book.
            Done.
            """));
    }

    [Fact]
    public void AModuleMayBeNamedBook()
    {
        // The reading that has to survive: `Pull book.` reaches a module actually called `book`,
        // while `Pull a book on math.` still opens the bundled one. One token apart.
        Assert.Equal("mine\nmine", Run("""
            Define object book with () and module:
                Bind text to title: Return "mine". Done.
            Done.
            Pull book.
                State cast book's title on ().
            Done.
            Pull book as tome.
                State cast tome's title on ().
            Done.
            """));
    }

    [Fact]
    public void BothBookSpellingsStillRead()
    {
        Assert.Equal("3\n3.1415926535897932384626433833", Run("""
            Pull a book on math.
                State math's floor of (3.7).
            Done.
            Pull books on math as m, and collections as c.
                State m's pi.
            Done.
            """));
    }

    [Fact]
    public void EveryRabbitFormStillReads_AfterUnreserving()
    {
        // The general form `Pull <name> [as <alias>]` now reaches a rabbit the same way it
        // reaches a book — `Pull rabbit.` is new, and it is the point of un-reserving the word.
        // The bare `Have rabbit …` still addresses the enclosing one.
        Assert.Equal("inner\nouter", Run("""
            Pull rabbit.
                State "inner".
            Done.
            Pull rabbit as hopper.
                Have rabbit start a task as job, return "outer".
                State the awaited result of job.
            Done.
            """));
    }

    /// <summary>
    /// A rabbit is never compared — the question is refused rather than answered.
    /// </summary>
    /// <remarks>
    /// Decided 2026-08-19. A rabbit denotes a region with a lifetime, not a value, so there is no
    /// sense in which two of them are the same one. Refusing makes no claim and can become an
    /// answer the day something needs to tell rabbits apart; answering could not be taken back.
    /// ⚠ Refused in the shared front end, so BOTH backends refuse — it used to type-check,
    /// interpret to `false`, and emit C that gcc rejected.
    /// </remarks>
    [Fact]
    public void ARabbitIsNeverCompared()
    {
        var ex = Assert.Throws<TypeException>(() => Run("""
            Pull a rabbit as hopper.
                Pull a rabbit as grace.
                    State hopper is grace.
                Done.
            Done.
            """));
        Assert.Contains("can't be compared", ex.Message);
    }

    [Fact]
    public void ARabbitIsNotComparedToItselfEither()
    {
        // Reflexivity is not a loophole: the refusal is about the KIND of thing a rabbit is, so
        // `hopper is hopper` is refused too rather than quietly answering true.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Pull a rabbit as hopper.
                State hopper is hopper.
            Done.
            """));
        Assert.Contains("can't be compared", ex.Message);
    }

    [Fact]
    public void PullIsTheOnlyConstructorForABundledBook()
    {
        // The Cufet layer is a registered object type (the merge rides on that), so without the
        // guard `a new collections { }` would build a layer instance with no pull — no scope, no
        // `Done.`, none of what pulling means. A book is a scope-thing; construction is the
        // bracket.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define orphan as a new collections { }.
            State "unreachable".
            """));
        Assert.Contains("'Pull' is how you get one", ex.Message);
    }

    [Fact]
    public void UntoCannotAddMembersToABundledBook()
    {
        // `unto collections` would splice a writer's member straight onto the book's Cufet layer
        // — the shadowing hole the redefinition guard closes, reopened through a side door.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Bind number to sneak unto collections:
                Return 0.
            Done.
            State "unreachable".
            """));
        Assert.Contains("'unto' can't add members to it", ex.Message);
    }

    [Fact]
    public void ABundledBookNameCannotBeRedefined_EvenWhenThePreludeDefinesIt()
    {
        // `collections` IS defined by the prelude — that definition is the book's Cufet layer, and
        // it is recognized by reference, so a writer's definition of the same name is still refused.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define object collections with () and module:
            Done.
            State "unreachable".
            """));
        Assert.Contains("comes with the language", ex.Message);
    }

    // ── A module's dependencies, checked at the pull ───────────────────────
    //
    // A module resolves names in the block it is USED in, so what it reaches for without defining
    // is a requirement on whoever pulls it. Forgetting one used to give three answers to one
    // program: `check` said nothing, the interpreter died pointing INSIDE the module, and the
    // compiler blamed itself. These pin the one answer.

    private const string ModuleNeedingMath = """
        Define object needs-math with () and module:
            Bind number to pi-times-square, given (the number radius):
                Return math's pi * radius * radius.
            Done.
        Done.

        """;

    [Fact]
    public void AMissingDependency_IsRefusedAtThePull()
    {
        var ex = Assert.Throws<TypeException>(() => Run(ModuleNeedingMath + """
            Pull a needs-math.
                State cast needs-math's pi-times-square on (2).
            Done.
            """));
        Assert.Contains("'needs-math' uses 'math', which isn't pulled here", ex.Message);
        // ★ The advice has to be writable. `math` is a book and `needs-math` is a module you hold
        // one of, so there is no one statement that pulls both — the old hint said `Pull books on
        // math, and needs-math.`, which is now refused the moment a reader follows it.
        Assert.Contains("Each is pulled by its own kind, so they nest", ex.Message);
        Assert.Contains("'Pull a book on math.' around 'Pull a needs-math.'", ex.Message);
    }

    [Fact]
    public void ADependencyPulledAlongside_Satisfies()
    {
        Assert.Equal("12.566370614359172953850573533", Run(ModuleNeedingMath + """
            Pull a book on math.
                Pull a needs-math.
                    State cast needs-math's pi-times-square on (2).
                Done.
            Done.
            """));
    }

    [Fact]
    public void AModuleDefinedAfterThePull_StillHasItsNeedsChecked()
    {
        // ⚠ REGRESSION. The check ran AT the pull, so it could only see modules already checked —
        // and a module written after the block that pulls it had not been. The identical program
        // passed or failed on definition ORDER: this order checked clean and died at run time,
        // advising `Define math as <value>` for something you pull. Verification is deferred to
        // the end of checking now, when every module's needs are known.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Pull a needs-math.
                State cast needs-math's pi-times-square on (2).
            Done.

            Define object needs-math with () and module:
                Bind number to pi-times-square, given (the number radius):
                    Return math's pi * radius * radius.
                Done.
            Done.
            """));
        Assert.Contains("'needs-math' uses 'math', which isn't pulled here", ex.Message);
    }

    // -- A free function's needs: refused where it is written -----------------
    //
    // ** A MODULE's body may defer a module name because a pulled module is a capability of the
    // block that uses it: its methods run inside that block, so they inherit what it pulled, and
    // CheckPendingPulls verifies that at the pull. A free function is never pulled into anything.
    // There is no block whose capabilities it inherits, and so no site at which the debt could
    // ever be checked -- which is why it is refused where it is written instead.
    //
    // ! Granting a free function the deferral anyway produced BOTH of the holes these close, and
    // both looked like separate problems: a module calling such a function had nothing to
    // propagate, and a function VALUE had no statically-known callee to look needs up for.

    [Fact]
    public void AFreeFunctionReachingAModule_IsRefusedWhereItIsWritten()
    {
        // ! Three answers to one program before this. `check` said "No problems found"; the
        // interpreter died with "'math' isn't defined -- Declare it first: Define math as <value>",
        // which is not how you get math; and the compiler said "'square-root' can't be read from a
        // number", blaming a number that appears nowhere. All three measured.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Bind number to rooted, given (the number x):
                Return math's square-root of (x).
            Done.

            Pull a book on math.
                State cast rooted on (16).
            Done.
            """));
        Assert.Contains("'math' isn't pulled here", ex.Message);
        Assert.Contains("Pull a book on math.", ex.Message);
    }

    [Fact]
    public void AFreeFunctionCalledThroughAValue_IsRefusedTheSameWay()
    {
        // ** The hole that was called unclosable. `Define f as rooted.` then `cast f on (...)`
        // names a variable, so there is no callee to look needs up for -- but with the debt
        // refused where the function is WRITTEN, there is no debt left to look up.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Bind number to rooted, given (the number x):
                Return math's square-root of (x).
            Done.

            Define f as rooted.
            State cast f on (16).
            """));
        Assert.Contains("'math' isn't pulled here", ex.Message);
    }

    [Fact]
    public void AModuleReachingAModuleThroughAFreeFunction_IsRefused()
    {
        // ** The transitive hole, closed at the other end. The module's own body never mentions
        // `math`, so nothing could be recorded against it and its pull site checked clean; the
        // need belonged to the free function it calls, and nothing recorded a free function's
        // needs at all. Refusing the function removes the thing that had to be propagated.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Bind number to rooted, given (the number x):
                Return math's square-root of (x).
            Done.

            Define object sizes with () and module:
                Bind number to side-of, given (the number area):
                    Return cast rooted on (area).
                Done.
            Done.

            Pull books on math, and sizes.
                State cast sizes's side-of on (16).
            Done.
            """));
        Assert.Contains("'math' isn't pulled here", ex.Message);
    }

    [Fact]
    public void AFreeFunctionThatPullsWhatItNeeds_IsAccepted()
    {
        // The remedy the message names, run. A pull is a scope like any other, so a body may open
        // one around its own work.
        Assert.Equal("4", Run("""
            Bind number to rooted, given (the number x):
                Pull a book on math.
                    Return (math's square-root of (x)) but void is 0.
                Done.
            Done.

            State cast rooted on (16).
            """));
    }

    [Fact]
    public void AFreeFunctionWrittenInsideAPull_IsUnaffected()
    {
        // !! The over-refusal this had to avoid, and the reason it does: SaveScopes carries every
        // pulled module into a detached body's scope, so a body written INSIDE a pull resolves the
        // name lexically and never reaches the deferral at all. Refusing here would have made the
        // rule useless -- putting the function next to its pull is the obvious way to write this.
        Assert.Equal("5", Run("""
            Pull a book on math.
                Bind number to rooted, given (the number x):
                    Return (math's square-root of (x)) but void is 0.
                Done.

                State cast rooted on (25).
            Done.
            """));
    }

    [Fact]
    public void ANonModuleNameInAModuleBody_IsRefusedWhereItIsWritten()
    {
        // ⚠ This used to be recorded as a DEPENDENCY of `helper-kit` and reported at the pull —
        // "'helper-kit' uses 'factor', which isn't pulled here", suggesting 'Pull books on factor'
        // for a number. A module's body is a body like any other: a name that is not a module is
        // refused where it is written, so the nonsense suggestion is unreachable now.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Define object helper-kit with () and module:
                Bind number to doubled, given (the number x):
                    Return x * factor.
                Done.
            Done.

            Pull helper-kit.
                State cast helper-kit's doubled on (5).
            Done.
            Define factor as 2.
            """));
        Assert.Contains("'factor' isn't defined", ex.Message);
        Assert.DoesNotContain("Pull books on", ex.Message);
    }

    [Fact]
    public void ASharedConstantIsVisibleToABodyDeclaredAboveIt()
    {
        // ⚠ REGRESSION. A `permanently` constant is a program-level DECLARATION — the compiler has
        // always emitted one at C file scope "because a top-level function may read it" — but the
        // checker only met it when CheckBlock reached its line. Bodies checked before that line
        // (a function declared above it, or any operator overload) got away with it only while an
        // unresolved name deferred to run time. They are hoisted before any body is checked now.
        Assert.Equal("50", Run("""
            Bind number to scaled, given (the number x):
                Return x * limit.
            Done.

            Define limit as 10 permanently.
            State cast scaled on (5).
            """));
    }

    // ── A body sees what it can see where it is WRITTEN, plus its caller's modules ──
    //
    // ★★ Deferring an unresolved name in a detached body exists for ONE reason: a pulled module is
    // a capability of the block that uses the body, so `math's pi` in a method is legitimate
    // whenever the caller pulled `math`. That reason only ever covered module names, and applying
    // it to every name meant a plain typo was indistinguishable from a capability — and waited
    // until the line ran to say so.

    [Fact]
    public void AModuleNameStillReachesABodyWrittenOutsideAnyPull()
    {
        // The case the deferral is FOR, and it keeps working: `needs-math` names `math` without
        // pulling it, and the block that uses `needs-math` supplies it.
        Assert.Equal("12.566370614359172953850573533", Run("""
            Define object needs-math with () and module:
                Bind number to pi-times-square, given (the number radius):
                    Return math's pi * radius * radius.
                Done.
            Done.

            Pull a book on math.
                Pull a needs-math.
                    State cast needs-math's pi-times-square on (2).
                Done.
            Done.
            """));
    }

    [Fact]
    public void ANameThatIsNoModule_IsRefusedWhereItIsWritten()
    {
        // ⚠ This is DYNAMIC SCOPING, and it used to check clean and die at run time: `borrowed` is
        // a local of whoever calls `sneaky`. Nothing ever wanted this — it came along with the
        // module rule because the rule was applied to every name rather than to module names.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Bind number to sneaky:
                Return borrowed + 1.
            Done.

            Bind number to caller:
                Define borrowed as 41.
                Return cast sneaky on ().
            Done.

            State cast caller on ().
            """));
        Assert.Contains("'borrowed' isn't defined", ex.Message);
        Assert.Contains("where it is WRITTEN", ex.Message);
    }

    [Fact]
    public void AnAliasReachesABodyInsideItsPull()
    {
        // An alias is an ordinary name in the block that makes it, and a body written there sees it
        // like any other — this has always worked and still does.
        Assert.Equal("4", Run("""
            Pull a book on math as m.
                Bind number to root-of, given (the number n):
                    Return m's square-root of (n) but void is 0.
                Done.
                State cast root-of on (16).
            Done.
            """));
    }

    [Fact]
    public void AnAliasDoesNotReachABodyOutsideItsPull()
    {
        // ★ The one shape this rule takes away, and it deserves taking away: `root-of` works only
        // while every caller happens to alias `math` to `m`. Rename the alias at one call site and
        // the function breaks with nothing to point at. An alias is for the block that makes it —
        // it is not something to publish.
        var ex = Assert.Throws<TypeException>(() => Run("""
            Bind number to root-of, given (the number n):
                Return m's square-root of (n) but void is 0.
            Done.

            Pull a book on math as m.
                State cast root-of on (16).
            Done.
            """));
        Assert.Contains("'m' isn't defined", ex.Message);
    }

    [Fact]
    public void ALambdaSeesTheLocalItClosesOver()
    {
        // ⚠ REGRESSION, and the thing this rule flushed out. A lambda inside a function took its
        // whole enclosing scope; a lambda at the TOP level took only functions and constants and
        // left ordinary locals "to the capture machinery" — meaning to the deferral. So the checker
        // could not see the very name the closure captured. A closure captures what is lexically in
        // scope; that is what makes it a closure rather than a lookup.
        Assert.Equal("3", Run("""
            Pull a rabbit.
                Define nums as a series of number with (1, 2, 3).
                Define f as a function: Return the number of nums. Done.
                State cast f on ().
            Done.
            """));
    }

    // ── What a module hands out ──────────────────────────────────────────
    //
    // ★ A module that DECLARES an interface hands out what that interface declares, and nothing
    // else. Declaring none hands out everything — a module IS an object and an object exposes its
    // methods, so exposing everything is the consistent behavior rather than an accidental
    // default. The interface is a positive declaration of what you offer, not a marker on what you
    // keep, which is why no module written before this changed meaning.

    private const string WithSurface = """
        Define interface greeter for { The text function greet }.

        Define object greeting-kit with () and greeter and module:
            Bind text to greet:
                Return cast one's helper on ().
            Done.
            Bind text to helper:
                Return "hello".
            Done.
        Done.
        """;

    [Fact]
    public void AMemberInTheDeclaredInterface_IsReachable()
    {
        Assert.Equal("hello", Run(WithSurface + """

            Pull greeting-kit.
                State cast greeting-kit's greet on ().
            Done.
            """));
    }

    [Fact]
    public void AMemberOutsideTheDeclaredInterface_IsRefused()
    {
        var ex = Assert.Throws<TypeException>(() => Run(WithSurface + """

            Pull greeting-kit.
                State cast greeting-kit's helper on ().
            Done.
            """));

        Assert.Contains("'helper' is not part of what 'greeting-kit' hands out", ex.Message);
        // The message says what IS available, because "no" without "instead" is half an answer.
        Assert.Contains("'greet'", ex.Message);
    }

    [Fact]
    public void AHelperIsStillReachableFromInsideTheModule()
    {
        // ★ `greet` calls `helper` through `one`, so the test above proves this too — but stated on
        // its own because it is the rule, not a side effect: a helper has to stay reachable from
        // the thing it helps, or the feature would forbid the very use it exists to allow.
        Assert.Equal("hello", Run(WithSurface + """

            Pull greeting-kit.
                State cast greeting-kit's greet on ().
            Done.
            """));
    }

    [Fact]
    public void AnAliasDoesNotEscapeTheDeclaredSurface()
    {
        // ⚠⚠ THE HOLE A NAME-BASED CHECK WOULD HAVE LEFT. Testing "is the target spelled like the
        // module?" passes `kit's helper` straight through. The rule is instead that `one` is inside
        // and everything else is outside, which an alias cannot get around.
        var ex = Assert.Throws<TypeException>(() => Run(WithSurface + """

            Pull greeting-kit as kit.
                State cast kit's helper on ().
            Done.
            """));

        Assert.Contains("is not part of what 'greeting-kit' hands out", ex.Message);
    }

    [Fact]
    public void AModuleDeclaringNoInterface_HandsOutEverything()
    {
        // Every module written before this feature declares no interface, so this is the case that
        // has to keep working — and it is a decision rather than a compromise.
        Assert.Equal("everything", Run("""
            Define object plain-kit with () and module:
                Bind text to anything:
                    Return "everything".
                Done.
            Done.

            Pull plain-kit.
                State cast plain-kit's anything on ().
            Done.
            """));
    }

    [Fact]
    public void TheRefusalDoesNotLeakTheLoadersLiftedName()
    {
        // ⚠⚠ An interface a module CARRIES is renamed by the loader for file privacy — `prompter`
        // becomes `prompter in terminal`. That synthesized name is not one anybody wrote, and the
        // first version of this message printed it. ModuleTypeLifting.DisplayName exists for
        // exactly this, and its own remarks record that the leak shipped once already unnoticed.
        var ex = Assert.Throws<TypeException>(() => Run(WithSurface + """

            Pull greeting-kit.
                State cast greeting-kit's helper on ().
            Done.
            """));

        Assert.DoesNotContain(" in ", ex.Message);
    }
}
