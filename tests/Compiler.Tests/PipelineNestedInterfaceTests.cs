using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>One slice of the pipeline oracle suite — see PipelineTestBase for why it is split.</summary>
///
/// A function that takes an interface, written somewhere other than the top level, compiles. A
/// top-level one was already copied per conformer; one written inside another function, a lambda,
/// a rabbit's block, a task, or a `Pull a book` block was emitted once with the interface as its
/// parameter's type, and the compiler crashed looking the interface up as an object — while the
/// interpreter ran every one of these programs (2026-11-28).
///
/// Each program here calls the function with a cat AND a dog, so each needs two copies; a program
/// that passed only one conformer would not show whether the copies are kept apart.
public class PipelineNestedInterfaceTests : PipelineTestBase
{
    private const string Greeters = """
        Define interface greeter for the text function greet.
        Define object cat with (the text name, the number lives) and greeter.
        Bind text to greet unto cat:
            Return one's name.
        Done.
        Define object dog with (the text name) and greeter.
        Bind text to greet unto dog:
            Return "woof " joined to one's name.
        Done.

        """;

    private const string Tom = """a new cat { the name "tom", the lives 9 }""";
    private const string Rex = """a new dog { the name "rex" }""";

    private static void Same(string program, string expected)
    {
        string src = Greeters + program.Replace("TOM", Tom).Replace("REX", Rex);
        Assert.Equal(expected, Interpret(src));
        Assert.Equal(InterpretRaw(src), CompileRaw(src));
    }

    [Fact]
    public void InsideAFunction_CapturingItsParameter() => Same("""
        Bind void to outer, given (the text tag):
            Bind text to hi, given (the greeter g), tag joined to cast greet on g.
            State cast hi on (TOM).
            State cast hi on (REX).
        Done.
        Cast outer on (">").
        Cast outer on ("#").
        """, ">tom\n>woof rex\n#tom\n#woof rex");

    [Fact]
    public void CallingItself_WithTheOtherConformer() => Same("""
        Bind void to outer, given (the text tag):
            Bind text to swap, given (the greeter g, the number n):
                If n is 0, return tag joined to cast greet on g.
                Return cast greet on g joined to "/" joined to cast swap on (REX, n - 1).
            Done.
            State cast swap on (TOM, 2).
        Done.
        Cast outer on ("!").
        """, "tom/woof rex/!woof rex");

    [Fact]
    public void InAGroup_WithASiblingThatCallsItBack() => Same("""
        Bind void to outer:
            Bind text to first-of, given (the greeter g):
                Return "[" joined to cast second-of on (cast greet on g) joined to "]".
            Done.
            Bind text to second-of, given (the text t):
                If t is "", return cast first-of on (TOM).
                Return t.
            Done.
            State cast first-of on (REX).
            State cast second-of on ("").
        Done.
        Cast outer.
        """, "[woof rex]\n[tom]");

    [Fact]
    public void ReadByALambdaThatCapturesIt() => Same("""
        Bind void to outer, given (the text tag):
            Bind text to hi, given (the greeter g), tag joined to cast greet on g.
            Define both as a function given (the text extra): Return cast hi on (TOM) joined to extra joined to cast hi on (REX). Done.
            State cast both on (" | ").
        Done.
        Cast outer on ("^").
        """, "^tom | ^woof rex");

    [Fact]
    public void InsideALambda() => Same("""
        Define go-on as a function given (the text tag):
            Bind text to hi, given (the greeter g), tag joined to cast greet on g.
            State cast hi on (TOM).
            State cast hi on (REX).
        Done.
        Cast go-on on ("=").
        """, "=tom\n=woof rex");

    [Fact]
    public void ThreeDeep() => Same("""
        Bind void to outer, given (the text tag):
            Bind text to wrap, given (the greeter g):
                Bind text to inner, given (the greeter h), tag joined to cast greet on h.
                Return "(" joined to cast inner on (TOM) joined to "," joined to cast inner on (REX) joined to ")" joined to cast greet on g.
            Done.
            State cast wrap on (TOM).
            State cast wrap on (REX).
        Done.
        Cast outer on ("=").
        """, "(=tom,=woof rex)tom\n(=tom,=woof rex)woof rex");

    [Fact]
    public void SharingACapturedSeries() => Same("""
        Bind void to outer:
            Define seen as a series of text.
            Bind void to note, given (the number n, the greeter g):
                Insert "{n}:" joined to cast greet on g into seen.
            Done.
            Cast note on (1, TOM).
            Cast note on (2, REX).
            Cast note on (3, TOM).
            For each s in seen, state s.
        Done.
        Cast outer.
        """, "1:tom\n2:woof rex\n3:tom");

    [Fact]
    public void FallibleAndPartlyFailing() => Same("""
        Bind void to outer, given (the text bad):
            Bind text or failure to checked, given (the greeter g):
                If cast greet on g is bad, return a failure "no {bad}".
                Return cast greet on g.
            Done.
            State cast checked on (TOM) but on failure "failed".
            State cast checked on (REX) but on failure "failed".
        Done.
        Cast outer on ("tom").
        """, "failed\nwoof rex");

    [Fact]
    public void InARabbitsBlock_CapturingAParameter() => Same("""
        Bind void to outer, given (the text tag):
            Pull a rabbit.
                Bind text to hi, given (the greeter g), cast greet on g joined to tag.
                State cast hi on (TOM).
                State cast hi on (REX).
            Done.
        Done.
        Cast outer on ("!").
        """, "tom!\nwoof rex!");

    [Fact]
    public void InATask() => Same("""
        Bind void to outer, given (the text tag):
            Pull a rabbit as helper.
                Have helper start a task:
                    Bind text to hi, given (the greeter g), tag joined to cast greet on g.
                    State cast hi on (TOM).
                    State cast hi on (REX).
                Done.
            Done.
        Done.
        Cast outer on ("*").
        """, "*tom\n*woof rex");

    [Fact]
    public void InABookPull_HoistedAndReadingTheBook() => Same("""
        Pull a book on math.
            State cast hi on (REX).
            Bind text to hi, given (the greeter g), cast greet on g joined to " {math's floor of (2.5)}".
            State cast hi on (TOM).
        Done.
        """, "woof rex 2\ntom 2");

    [Fact]
    public void InARabbitInsideABookPull() => Same("""
        Pull a book on math.
            Pull a rabbit.
                Bind text to hi, given (the greeter g), cast greet on g joined to " {math's floor of (2.5)}".
                State cast hi on (TOM).
                State cast hi on (REX).
            Done.
        Done.
        """, "tom 2\nwoof rex 2");

    [Fact]
    public void InABookPullInsideAFunction_CapturingItsParameter() => Same("""
        Bind void to outer, given (the text tag):
            Pull a book on math.
                Bind text to hi, given (the greeter g), tag joined to cast greet on g joined to " {math's floor of (7.5)}".
                State cast hi on (TOM).
                State cast hi on (REX).
            Done.
        Done.
        Cast outer on ("~").
        """, "~tom 7\n~woof rex 7");

    // ── An arm that cannot run in a copy ──────────────────────────────────────
    // `If g is a cat:` in the copy for a dog is never entered, and reads `g` as a cat — which a dog
    // is not, so C could not reach it: "internal: … cannot be reached in C". The body is left out.

    [Fact]
    public void ATopLevelCopy_LeavesOutAnArmForAnotherConformer() => Same("""
        Bind text to lives-of, given (the greeter g):
            If g is a cat:
                Return "{g's lives} lives".
            Done.
            Otherwise:
                Return "no lives: " joined to cast greet on g.
            Done.
        Done.
        State cast lives-of on (TOM).
        State cast lives-of on (REX).
        """, "9 lives\nno lives: woof rex");

    [Fact]
    public void ANestedCopy_LeavesOutArmsBehindAndAndNot() => Same("""
        Bind void to outer, given (the text tag):
            Bind text to lives-of, given (the greeter g):
                If g is a cat and tag is not "", return tag joined to "{g's lives}".
                If g is not a cat, return tag joined to cast greet on g.
                Return "?".
            Done.
            State cast lives-of on (TOM).
            State cast lives-of on (REX).
        Done.
        Cast outer on (">").
        """, ">9\n>woof rex");

    [Fact]
    public void AfterAGuardThatReturns_TheRestReadsTheConformerItHolds() => Same("""
        Bind void to outer, given (the text lead):
            Bind text to named, given (the greeter g):
                If g is a cat, return lead joined to "cat " joined to cast greet on g.
                Return lead joined to cast greet on g.
            Done.
            State cast named on (TOM).
            State cast named on (REX).
        Done.
        Cast outer on ("1").
        """, "1cat tom\n1woof rex");

    [Fact]
    public void AnOtherwiseIfChain() => Same("""
        Bind text to which, given (the greeter g):
            If g is a dog:
                Return "dog".
            Done.
            Otherwise if g is a cat:
                Return "cat with {g's lives}".
            Done.
            Return "none".
        Done.
        State cast which on (TOM).
        State cast which on (REX).
        """, "cat with 9\ndog");

    [Fact]
    public void APlainValue_LeavesOutAnArmItsTypeCannotEnter() => Same("""
        Define n as 1.
        If n is a text:
            State "a text: " joined to n.
        Done.
        Otherwise:
            State n + 1.
        Done.
        """, "2");
}
