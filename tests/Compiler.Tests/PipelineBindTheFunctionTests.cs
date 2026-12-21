using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>
/// `Bind void to the function cheer`: `the function` may stand before a function's name, as
/// `the number` may in `Define the number hops as 3.` A function is a value with a type, and this
/// names its kind (the user, 2026-12-20). It changes nothing: each program here is written both
/// ways, and both ways must print the same on both backends.
/// </summary>
/// ★ Every `Bind` that has `to <name>` takes it, so a learner never meets one where it is refused:
/// a function, its inline form, a version with `when`, a method `unto` an object, a maker and an
/// unmaker. Overloading has no name, and is not here.
public class PipelineBindTheFunctionTests : PipelineTestBase
{
    private void SaysTheSameBothWays(string longForm, string expected)
    {
        var shortForm = longForm.Replace("to the function ", "to ");
        Assert.NotEqual(shortForm, longForm);
        Assert.Equal(expected, Interpret(longForm));
        Assert.Equal(Interpret(shortForm), Interpret(longForm));
        Assert.Equal(InterpretRaw(longForm), CompileRaw(longForm));
    }

    [Fact]
    public void AFunction_MayBeBoundToTheFunctionName() => SaysTheSameBothWays("""
        Bind void to the function cheer, given (the number hops):
            State "Go {hops}!".
        Done.
        Bind text to the function shout, given (the text word), "{word}!".
        Cast cheer on (3).
        State cast shout on ("hop").
        """, "Go 3!\nhop!");

    [Fact]
    public void AVersionWithWhen_MayBeBoundToTheFunctionName() => SaysTheSameBothWays("""
        Bind text to the function tally, given (the number n) when n is 0, "none".
        Bind text to the function tally, given (the number n), "{n}".
        State cast tally on (0).
        State cast tally on (4).
        """, "none\n4");

    [Fact]
    public void AMethodMakerAndUnmaker_MayBeBoundToTheFunctionName() => SaysTheSameBothWays("""
        Define object flower with (the number petals).
        Bind text to the function describe unto flower, "{one's petals} petals".
        Bind making a flower to the function daisy, a new flower { the petals 12 }.
        Bind unmaking a flower to the function wilt, State "wilted".
        If 1 is 1:
            Define bloom as cast daisy.
            State cast bloom's describe.
        Done.
        """, "12 petals\nwilted");
}
