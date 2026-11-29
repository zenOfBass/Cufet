using Cufet.Interpreter;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// ⚠ PROVISIONAL rules, not principles (2026-11-28): a task's name is only waited on, and a named
/// task gives back no function. Both are refused because nothing in the repository needed more —
/// the interpreter ran these programs and the compiler refused them, so refusing in both gives one
/// answer. If either is asked for, these tests are the ones to rewrite.
/// </summary>
public class TaskNameOnlyWaitedOnTests
{
    private static string Run(string source)
    {
        var program = new Parser(new CufetLexer(source).Tokenize()).Parse();
        program = new TypeChecker().Check(program);
        var output = new StringWriter();
        new Interpreter(output).Execute(program);
        return output.ToString().Replace("\r\n", "\n").TrimEnd('\n');
    }

    private static string Refusal(string source) =>
        Assert.ThrowsAny<TypeException>(() =>
            new TypeChecker().Check(new Parser(new CufetLexer(source).Tokenize()).Parse())).Message;

    private const string Job = """
        Pull a rabbit.
            Have rabbit start a task as job:
                Return 4.
            Done.

        """;

    [Theory]
    [InlineData("    State job.\n")]
    [InlineData("    Define holder as job.\n")]
    [InlineData("    State job + 1.\n")]
    [InlineData("    Define all-jobs as a series with (job).\n")]
    [InlineData("    Have rabbit start a task as other:\n        Return 5.\n    Done.\n    State job is other.\n")]
    public void ATaskName_UsedAsAValue_IsRefused(string use)
    {
        string said = Refusal(Job + use + "Done.\n");
        Assert.Contains("'job' names a task, and a task's name is only used to wait for it", said);
        Assert.Contains("'the awaited result of job'", said);
        Assert.DoesNotContain("TaskHandle", said);
    }

    [Fact]
    public void WaitingOnIt_StillWorks_FromOutsideAndFromAnotherTask()
    {
        Assert.Equal("4\n5", Run(Job + """
                State the awaited result of job.
                Have rabbit start a task as later:
                    Return (the awaited result of job) + 1.
                Done.
                State the awaited result of later.
            Done.
            """));
    }

    [Theory]
    [InlineData("        Define k as 3.\n        Return a function given (the number n): Return n + k. Done.\n")]
    [InlineData("        Return a series of number function given (the number) with (dbl).\n")]
    [InlineData("        Return a new box { the twice dbl }.\n")]
    public void ANamedTask_GivingBackAFunction_IsRefused(string body)
    {
        string said = Refusal(
            "Bind number to dbl, given (the number n), n * 2.\n"
          + "Define object box with (the number function twice given (a number)).\n"
          + "Pull a rabbit.\n    Have rabbit start a task as t:\n" + body + "    Done.\nDone.\n");
        Assert.Contains("'t' gives back", said);
        Assert.Contains("cannot hold a function", said);
    }

    [Fact]
    public void AnUnnamedTask_ReturningOne_IsLeftAlone()
    {
        // An unnamed task's `return` value is dropped, so nothing leaves the task.
        Assert.Equal("done", Run("""
            Bind number to dbl, given (the number n), n * 2.
            Pull a rabbit.
                Have rabbit start a task:
                    Return dbl.
                Done.
            Done.
            State "done".
            """));
    }
}
