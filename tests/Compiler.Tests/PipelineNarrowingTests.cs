using Xunit;

namespace Cufet.Compiler.Tests;

/// <summary>
/// A new value for a name a test has narrowed: its right side reads the name as the test left it
/// (2026-12-25), and the narrowing ends only when the value might not pass the test (2026-12-26).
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
        ("Bind number to grow, given (the voidable number n):\n    If n is void, return 0.\n    The n becomes n + 1.\n    Return n.\nDone.\nState cast grow on (4).\nState cast grow on (void).\nDefine the (number or text) x as 4.\nIf x is a text, state \"a text\".\nOtherwise, the x becomes x - 1.\nState x.",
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
        // The new value is the same kind, so the test still holds: straight on, and in each kind of loop (2026-12-26).
        ("Define the (number or text) x as 4.\nIf x is a number:\n    The x becomes x + 1.\n    State x * 2.\n    Increment x by 1.\n    State x * 2.\nDone.",
         "10\n12"),
        ("Define the voidable number x as 4.\nIf x is not void:\n    While x is less than 10, repeat:\n        The x becomes x + 1.\n    Done.\n    State x + 1.\nDone.",
         "11"),
        ("Define the voidable number x as 4.\nIf x is not void:\n    Repeat:\n        The x becomes x * 2.\n    Until x is greater than 30.\n    State x + 1.\nDone.",
         "33"),
        ("Define the (number or text) x as 0.\nIf x is a number:\n    For each n in a series with (1, 2, 3), repeat:\n        The x becomes x + n.\n    Done.\n    State x + 1.\nDone.",
         "7"),
        ("Define the voidable text x as \"a\".\nIf x is not void:\n    For each n in a series with (1, 2), repeat:\n        The x becomes \"{x}{n}\".\n    Done.\n    State x joined to \"!\".\nDone.",
         "a12!"),
        ("Define the voidable number x as 1.\nIf x is not void:\n    For each p in a series with (1, 2), repeat:\n        For each q in a series with (1, 2), repeat:\n            The x becomes x + p * q.\n        Done.\n    Done.\n    State x + 0.\nDone.",
         "10"),
        ("Define the voidable number x as 0.\nIf x is not void:\n    For each p in a series with (1, 2), repeat:\n        For each q in range 1 to 3, repeat:\n            The x becomes x + p * q.\n        Done.\n    Done.\n    State x + 0.\nDone.",
         "18"),
        // What a turn gives is read before the body is checked: through the body's own names, a test, a guard, a call, an item, an entry.
        ("Define the voidable number x as 1.\nIf x is not void:\n    While x is less than 9, repeat:\n        Define twice as x * 2.\n        The x becomes twice + 1.\n    Done.\n    State x + 0.\nDone.",
         "15"),
        ("Define next as a map with (1 : 2, 2 : 3).\nDefine the voidable number x as 1.\nIf x is not void:\n    While true, repeat:\n        Define onward as the entry for x in next.\n        If onward is void, stop.\n        The x becomes onward.\n    Done.\n    State x + 0.\nDone.",
         "3"),
        ("Define next as a map with (1 : 2, 2 : 3).\nDefine the voidable number x as 1.\nIf x is not void:\n    For each n in a series with (1, 2, 3), repeat:\n        Define onward as the entry for x in next.\n        If onward is not void, the x becomes onward.\n    Done.\n    State x + 0.\nDone.",
         "3"),
        ("Bind number to bigger, given (the number n):\n    Return n + 1.\nDone.\nDefine the voidable number x as 1.\nIf x is not void:\n    While x is less than 5, repeat:\n        The x becomes cast bigger on (x).\n    Done.\n    State x + 0.\nDone.",
         "5"),
        ("Define the voidable number x as 1.\nIf x is not void:\n    For each n in a series with (1, 2, 3), repeat:\n        The x becomes 0 when x is greater than 1, otherwise x + 1.\n    Done.\n    State x + 0.\nDone.",
         "1"),
        ("Define next as a map with (1 : 2, 2 : 3).\nDefine the voidable number x as 1.\nIf x is not void:\n    For each n in a series with (1, 2, 3), repeat:\n        The x becomes (the entry for x in next) but void is 0.\n    Done.\n    State x + 0.\nDone.",
         "0"),
        ("Define the voidable number x as 1.\nIf x is not void:\n    For each n in a series with (1, 2), repeat:\n        Increment x by n.\n    Done.\n    State x + 0.\nDone.",
         "4"),
        // Kinds that are held through a pointer.
        ("Define the voidable series of number x as a series with (1).\nIf x is not void:\n    The x becomes a series with (2, 3).\n    State item 2 of x + 1.\nDone.",
         "4"),
        ("Define object cat with (the text name).\nDefine the voidable cat x as a new cat { the name \"Tom\" }.\nIf x is not void:\n    The x becomes a new cat { the name \"Kit\" }.\n    State x's name.\nDone.",
         "Kit"),
        // Of two tests, only the one the new value would not pass is over.
        ("Define the (number or text or fact) x as 4.\nIf x is not a fact:\n    If x is a number, the x becomes \"was {x}\".\n    If x is a number, state x + 1.\n    Otherwise, state \"other\".\nDone.",
         "other"),
        ("Define the voidable (number or text) x as 4.\nIf x is not void:\n    If x is a number:\n        The x becomes \"a\".\n    Done.\n    If x is a text, state x joined to \"!\".\nDone.",
         "a!"),
        // Past a rabbit, a try and a guard.
        ("Define the voidable number x as 4.\nIf x is not void:\n    Pull a rabbit.\n        The x becomes x + 1.\n    Done.\n    State x + 1.\nDone.",
         "6"),
        ("Define the voidable number x as 4.\nIf x is not void:\n    Try to:\n        The x becomes x + 1.\n    Done.\n    In case of exception:\n        The x becomes 0.\n    Done.\n    State x + 1.\nDone.",
         "6"),
        ("Bind number to total, given (the voidable number x):\n    If x is void, return 0.\n    The x becomes x + 1.\n    For each n in a series with (1, 2), repeat:\n        The x becomes x + n.\n    Done.\n    Return x * 2.\nDone.\nState cast total on (4).",
         "16"),
        // A call never ends one: a function changes its own copy of what it captured.
        ("Bind void to outer, given (the (number or text) x):\n    Bind void to spoil:\n        The x becomes \"a\".\n    Done.\n    If x is a number:\n        Cast spoil.\n        State x * 2.\n    Done.\nDone.\nCast outer on (4).",
         "8"),
        ("Bind void to run-it, given (the void function job):\n    Cast job.\nDone.\nBind void to outer, given (the (number or text) x):\n    Bind void to spoil:\n        The x becomes \"a\".\n    Done.\n    If x is a number:\n        Cast run-it on (spoil).\n        State x * 2.\n    Done.\nDone.\nCast outer on (4).",
         "8"),
        ("Define the (number or text) x as 4.\nDefine change as a function:\n    The x becomes \"a\".\nDone.\nIf x is a number:\n    Cast change.\n    State x * 2.\nDone.",
         "8"),
        ("Bind void to outer, given (the (number or text) x):\n    Bind void to spoil:\n        The x becomes \"a\".\n    Done.\n    If x is a number:\n        For each n in a series with (1, 2), repeat:\n            State x * 2.\n            Cast spoil.\n        Done.\n    Done.\nDone.\nCast outer on (4).",
         "8\n8"),
        ("Bind void to outer, given (the (number or text) x):\n    If x is a number:\n        Bind void to show:\n            State x * 2.\n            The x becomes \"a\".\n        Done.\n        Cast show.\n        Cast show.\n    Done.\nDone.\nCast outer on (4).",
         "8\n8"),
        ("Bind void to outer, given (the (number or text) x):\n    If x is a number:\n        Bind void to show:\n            State x * 2.\n        Done.\n        The x becomes \"a\".\n        Cast show.\n    Done.\nDone.\nCast outer on (4).",
         "8"),
        // A check belongs to a variable: another one of the same name neither has it nor ends it (2026-12-26).
        ("Define the (number or text) x as 4.\nIf x is a number:\n    For each x in a series with (\"a\", \"b\"), repeat:\n        State x joined to \"!\".\n    Done.\n    State x * 2.\n    Define y as x.\n    If true:\n        Define a shadow x as \"in\".\n        State x joined to \"!\".\n        The x becomes \"on\".\n        State x.\n    Done.\n    State x * 3.\nDone.",
         "a!\nb!\n8\nin!\non\n12"),
        ("Define the (number or text) x as 4.\nIf x is a number:\n    If true:\n        Define a shadow x as 0.\n        The x becomes 5.\n        State x + 1.\n    Done.\n    State x + 1.\nDone.\nBind void to outer, given (the voidable number n):\n    If n is void, return.\n    Bind void to say, given (the (number or text) n):\n        If n is a text, state n joined to \"?\".\n        Otherwise, state n + 1.\n    Done.\n    Cast say on (\"w\").\n    Cast say on (1).\n    State n + 1.\nDone.\nCast outer on (4).",
         "6\n5\nw?\n2\n5"),
        ("Define the (number or text) x as 4.\nIf x is a number:\n    For each n in a series with (1, 2), repeat:\n        Define a shadow x as \"t\".\n        The x becomes \"{x}{n}\".\n        State x.\n    Done.\n    State x + 1.\nDone.",
         "t1\nt2\n5"),
        ("Bind void to outer, given (the voidable number n):\n    If n is void, return.\n    If true:\n        Define a shadow n as \"a\".\n        State n joined to \"b\".\n    Done.\n    State n + 1.\nDone.\nCast outer on (4).",
         "ab\n5"),
        // A task of an automatic rabbit runs at its `Done.`: what still holds there holds in it (2026-12-26).
        ("Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    If x is a number:\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                State x * 2.\n            Done.\n            The x becomes x + 1.\n        Done.\n        State x + 0.\n    Done.\nDone.",
         "10\n5"),
        ("Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    If x is a number:\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                State x * 2.\n                The x becomes \"a\".\n            Done.\n        Done.\n    Done.\nDone.",
         "8"),
        ("Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    If x is a number:\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                State x * 2.\n            Done.\n            State x + 1.\n        Done.\n    Done.\nDone.",
         "5\n8"),
        ("Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    If x is a number:\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                If x is a number, state x * 2.\n                Otherwise, state x.\n            Done.\n            The x becomes \"a\".\n        Done.\n    Done.\nDone.",
         "a"),
        ("Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    Pull an automatic rabbit as waiter.\n        If x is a number:\n            Have waiter start a task for an order in orders:\n                State x * 2.\n            Done.\n        Done.\n    Done.\nDone.",
         "8"),
        ("Pull a rabbit.\n    Define the (number or text) x as 4.\n    If x is a number:\n        Pull a rabbit.\n            Have rabbit start a task:\n                State x * 2.\n            Done.\n            The x becomes \"a\".\n        Done.\n    Done.\nDone.",
         "8"),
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
        // A new value of another kind ends it, and so does one a second turn could bring.
        "Define the (number or text) x as 4.\nIf x is a number:\n    The x becomes \"a\".\n    State x * 2.\nDone.",
        "Define next as a map with (1 : 2).\nDefine the voidable number x as 1.\nIf x is not void:\n    For each n in a series with (1, 2), repeat:\n        State x + 1.\n        The x becomes the entry for x in next.\n    Done.\nDone.",
        "Define the (number or text) x as 1.\nDefine the (number or text) y as 1.\nIf x is a number and y is a number:\n    For each n in a series with (1, 2, 3), repeat:\n        State x + 1.\n        The x becomes y.\n        The y becomes \"a\".\n    Done.\nDone.",
        "Define the voidable number x as 1.\nDefine y as 2.\nIf x is not void:\n    For each y in a series with (\"1\" converted to number, \"b\" converted to number), repeat:\n        State x + 1.\n        The x becomes y.\n    Done.\nDone.",
        "Define the voidable number p as 1.\nDefine the voidable number q as 1.\nDefine the voidable number r as 1.\nIf p is not void and q is not void and r is not void:\n    For each n in a series with (1, 2, 3, 4), repeat:\n        State p + 1.\n        The p becomes q.\n        The q becomes r.\n        The r becomes void.\n    Done.\nDone.",
        "Define the voidable number x as 1.\nIf x is not void:\n    For each n in a series with (1, 2, 3), repeat:\n        State x + 1.\n        Define the voidable number spare as 3.\n        If n is 2, the spare becomes void.\n        The x becomes spare.\n    Done.\nDone.",
        "Define the voidable number x as 1.\nIf x is not void:\n    Repeat:\n        State x + 1.\n        The x becomes void.\n    Until true.\n    State x + 1.\nDone.",
        "Define the voidable (number or text) x as 0.\nIf x is a number:\n    For each p in a series with (1, 2), repeat:\n        State x + 1.\n        For each q in a catalog with (1, \"a\"), repeat:\n            The x becomes q.\n        Done.\n    Done.\nDone.",
        // The same in a rabbit, a handler and a guard, and in the function that changes its own copy.
        "Define the voidable number x as 4.\nIf x is not void:\n    Pull a rabbit.\n        The x becomes void.\n    Done.\n    State x + 1.\nDone.",
        "Define the voidable number x as 4.\nIf x is not void:\n    For each n in a series with (1, 2), repeat:\n        State x + 1.\n        Try to:\n            State \"t\".\n        Done.\n        In case of exception:\n            The x becomes void.\n        Done.\n    Done.\nDone.",
        "Bind number to total, given (the voidable number x):\n    If x is void, return 0.\n    The x becomes void.\n    Return x * 2.\nDone.\nState cast total on (4).",
        "Bind void to outer, given (the (number or text) x):\n    If x is a number:\n        Bind void to show:\n            The x becomes \"a\".\n            State x * 2.\n        Done.\n        Cast show.\n    Done.\nDone.\nCast outer on (4).",
        // A name both sides of an `and` prove is left as it was, so this gives any of the three.
        "Define the (number or text or fact) y as 2.\nDefine the (number or text or fact) x as 1.\nIf x is a number:\n    For each n in a series with (1, 2), repeat:\n        State x + 1.\n        If y is not a fact and y is a number, the x becomes y.\n    Done.\nDone.",
        // Still a number, so a default for void is never used, and is refused as it is before the new value.
        "Bind number to grow, given (the voidable number n):\n    If n is void, return 0.\n    The n becomes n + 1.\n    Return n but void is 0.\nDone.\nState cast grow on (4).",
        // Another variable of the same name was never checked (2026-12-26).
        "Define the (number or text) x as 4.\nIf x is a number:\n    For each x in a series with (\"a\", \"b\"), repeat:\n        State x * 2.\n    Done.\nDone.",
        "Define the (number or text) x as 4.\nIf x is a number:\n    Define a shadow x as \"a\".\n    State x * 2.\nDone.",
        "Bind void to outer, given (the voidable number n):\n    If n is void, return.\n    Bind void to inner, given (the voidable number n):\n        State n + 1.\n    Done.\n    Cast inner on (void).\nDone.\nCast outer on (4).",
        "Define the (number or text) x as 4.\nIf x is a number:\n    Define f as a function given (the text x): State x * 2. Done.\n    Cast f on (\"a\").\nDone.",
        "Define the (number or text) x as 4.\nDefine the (number or text) y as \"a\".\nJudge x, where it is:\n    A number:\n        Judge y, where it is:\n            A number, state it.\n            A text, state it * 2.\n        Done.\n    Done.\n    A text, state it.\nDone.",
        "Define the (number or text) x as 4.\nIf x is a number:\n    For each x in a series with (1, 2), repeat:\n        State x.\n    Done.\n    The x becomes \"a\".\n    State x * 2.\nDone.",
        // A line after an automatic rabbit's task, which runs before it, or an earlier line of the task (2026-12-26).
        "Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    If x is a number:\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                State x * 2.\n            Done.\n            The x becomes \"a\".\n        Done.\n    Done.\nDone.",
        "Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    If x is a number:\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                State x * 2.\n            Done.\n            For each n in a series with (1, 2), repeat:\n                If n is 2, the x becomes \"a\".\n            Done.\n        Done.\n    Done.\nDone.",
        "Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    If x is a number:\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                The x becomes \"a\".\n            Done.\n        Done.\n        State x * 2.\n    Done.\nDone.",
        "Bind void to outer, given (the voidable number y):\n    If y is void, return.\n    Pull a rabbit.\n        Define orders as a channel of number.\n        Send 1 through orders.\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                State y + 1.\n            Done.\n            The y becomes void.\n        Done.\n    Done.\nDone.\nCast outer on (4).",
        "Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    If x is a number:\n        Pull an automatic rabbit as waiter.\n            Have waiter start a task for an order in orders:\n                State x * 2.\n            Done.\n            Pull a rabbit as other.\n                The x becomes \"a\".\n            Done.\n        Done.\n    Done.\nDone.",
        "Pull a rabbit.\n    Define orders as a channel of number.\n    Define the (number or text) x as 4.\n    Send 1 through orders.\n    Pull an automatic rabbit as waiter.\n        If x is a number:\n            Have waiter start a task for an order in orders:\n                State x * 2.\n            Done.\n        Done.\n        The x becomes \"a\".\n    Done.\nDone.",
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
