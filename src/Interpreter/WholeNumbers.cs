namespace Cufet.Interpreter;

/// <summary>A number read as a whole one: a position, a count, a row.</summary>
public static class WholeNumbers
{
    /// <summary>
    /// <paramref name="number"/> truncated toward zero. Past what 64 bits hold it stays at the edge,
    /// so that `item n of xs` with a huge n is a position the series doesn't have, like any other.
    /// </summary>
    /// <remarks>
    /// ★ The twin of <c>cufet_to_int</c> in the C runtime, and the two must stop at the same edge: the
    /// position is named in the message. A plain <c>(int)</c> cast threw .NET's OverflowException here,
    /// which no handler catches, and wrapped there, where item 4294967297 read item 1.
    /// </remarks>
    public static long Of(decimal number)
    {
        var whole = decimal.Truncate(number);
        return whole > long.MaxValue ? long.MaxValue
             : whole < -long.MaxValue ? -long.MaxValue
             : (long)whole;
    }
}
