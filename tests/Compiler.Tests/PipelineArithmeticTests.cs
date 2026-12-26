using System.Globalization;
using System.Text;
using Xunit;
namespace Cufet.Compiler.Tests;

/// <summary>
/// Compiled arithmetic against .NET's, on numbers picked to reach every way the runtime works one out.
/// </summary>
/// <remarks>
/// ★ The runtime has a quick path for numbers of ordinary size, a 128-bit one, and a long division for
/// the rest (2026-12-25), and a slip in any of them is a wrong answer on a few numbers and no others.
/// The seed is fixed, so the numbers are the same every run.
/// </remarks>
public class PipelineArithmeticTests : PipelineTestBase
{
    private static readonly (char Op, string Name)[] Sums =
        [('+', "plus"), ('-', "minus"), ('*', "times"), ('/', "over"), ('%', "left")];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void SumsOnNumbersOfEverySize_AnswerAsDotNetDoes(int seed)
    {
        var random = new Random(seed);
        var source = new StringBuilder();
        // ⚠ One `Try` a function, cast many times: hundreds of `Try` blocks in one function take gcc minutes.
        foreach (var (op, name) in Sums)
            source.Append($"""
                Bind void to {name}, given (the number x, the number y):
                    Try to:
                        State x {op} y.
                        State x is greater than y.
                    Done.
                    In case of exception:
                        State "too large".
                        Suppress the exception.
                    Done.
                Done.

                """);

        var expected = new StringBuilder();
        for (int i = 0; i < 600; i++)
        {
            decimal x = Number(random), y = Number(random);
            if (y == 0) y = 1;
            var (op, name) = Sums[random.Next(Sums.Length)];
            source.Append($"Cast {name} on ({Written(x)}, {Written(y)}).\n");
            try
            {
                decimal answer = op switch { '+' => x + y, '-' => x - y, '*' => x * y, '/' => x / y, _ => x % y };
                expected.Append(Shown(answer)).Append('\n').Append(x > y ? "true\n" : "false\n");
            }
            catch (OverflowException) { expected.Append("too large\n"); }
        }

        Assert.Equal(Norm(expected.ToString()), Compile(source.ToString()));
        Assert.Equal(Norm(expected.ToString()), Interpret(source.ToString()));
    }

    /// <summary>A small number, one at the very top, a power of ten or beside one, or any length of digits.</summary>
    private static decimal Number(Random random)
    {
        UInt128 most = (UInt128.One << 96) - 1, digits;
        switch (random.Next(6))
        {
            case 0: digits = (UInt128)random.Next(20); break;
            case 1: digits = most - (UInt128)random.Next(20); break;
            case 2:
                digits = (UInt128)random.Next(1, 1000);
                for (int zeros = random.Next(26); zeros > 0; zeros--) digits *= 10;
                digits += (UInt128)random.Next(2);
                break;
            default:
                digits = (((UInt128)(ulong)random.NextInt64() << 64) | (ulong)random.NextInt64()) & most;
                digits >>= random.Next(96);
                break;
        }
        int places = random.Next(3) switch { 0 => 0, 1 => random.Next(6), _ => random.Next(29) };
        return new decimal((int)(uint)digits, (int)(uint)(digits >> 32), (int)(uint)(digits >> 64),
            random.Next(3) == 0, (byte)places);
    }

    private static string Written(decimal number) =>
        number < 0 ? $"0 - {Shown(-number)}" : Shown(number);

    private static string Shown(decimal number)
    {
        string text = number.ToString(CultureInfo.InvariantCulture);
        return text.Contains('.') ? text.TrimEnd('0').TrimEnd('.') is "-0" or "" ? "0" : text.TrimEnd('0').TrimEnd('.') : text;
    }
}
