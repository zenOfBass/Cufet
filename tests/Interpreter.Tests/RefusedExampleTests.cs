using Cufet.Interpreter;
using Cufet.Lexer;
using Xunit;
using CufetLexer = Cufet.Lexer.Lexer;

namespace Cufet.Interpreter.Tests;

/// <summary>
/// Programs the reference pages (docs/reference/) used to show as refused examples, moved here on
/// 2026-12-04 when the pages kept only the refusals a reader is likely to try. Each must still be
/// refused, by the lexer, the parser or the checker, and for its own reason: the words given are
/// part of what it says, so a refusal that changed into an unrelated one fails here.
/// </summary>
public class RefusedExampleTests
{
    public static TheoryData<string, string, string, string> Examples => new()
    {
        { "address.md", "an address held outside a rabbit", "Pull a book on the c-language.\n    Define c-language voidable address copy-of, given (the text word), as [strdup(the word)].\n    Define held as cast copy-of on (\"hello\").\nDone.",
          "'held' holds a foreign address, and one can only be held inside a rabbit" },
        { "arithmetic.md", "arithmetic on text", "State \"1\" + 1.",
          "arithmetic requires numbers on both sides" },
        { "axiom.md", "an axiom type that says nothing about its result, but takes something", "Bind void to run-it, given (the c-language axiom given (the text) job), State 1.",
          "c-language source written as a type takes nothing" },
        { "becomes.md", "a value of another type", "Define x as 1.\nx becomes \"one\".",
          "'x' holds numbers" },
        { "becomes.md", "a permanent variable", "Define limit as 10 permanently.\nlimit becomes 20.",
          "'limit' is permanent" },
        { "bits.md", "comparing bits with a number", "State 0xFF = 255.",
          "equality comparison requires matching types" },
        { "blueprints.md", "`step` outside the pull", "Define steps as a series of step.",
          "'step' is a type, and this program has not pulled it" },
        { "blueprints.md", "the checksum outside the pull", "Define mark as blueprints's checksum of (\"blueprint.cufe\").",
          "'blueprints' is a book, and it is not pulled here" },
        { "but-void-is.md", "a default of another type", "Define ages as a map with (\"ada\" : 36).\nState the entry for \"bo\" in ages but void is \"none\".",
          "the default value is a text, but the voidable holds numbers" },
        { "cast.md", "a function that gives back nothing, used as a value", "Bind void to shout, given (the text word), State word.\nDefine result as cast shout on (\"hi\").",
          "'shout' gives nothing back — it can't be used as a value" },
        { "catalog-and-atlas.md", "a value outside a closed catalog's types", "Define items as a catalog of (number or text) with (42, \"hello\").\nInsert true into items.",
          "items holds (number or text) values" },
        { "chance.md", "chance without its pull", "State a random number from 1 to 6.",
          "the chance book is not in scope" },
        { "channel.md", "a channel with no type", "Define c as a channel.",
          "a channel needs the type it carries" },
        { "chase.md", "a chase without the book", "Define out as a chase.",
          "'chase' is a type, and this program has not pulled it" },
        { "comments.md", "a block comment that never closes", "/* opened\nState 1.",
          "this '/*' never closes: a '*/' is missing" },
        { "converted-to.md", "a record converted to text", "State a record with (the make \"Honda\") converted to text.",
          "'converted to text' doesn't work on record (make: text)" },
        { "converted-to.md", "a function converted to text", "Bind number to twice, given (the number n), n * 2.\nState twice converted to text.",
          "'converted to text' doesn't work on functions" },
        { "cufet.md", "a block holding a function, cited inside a function", "Pull a book on cufet.\n    Define cufet helper-block as [\n        Bind number to helper, 1.\n    ].\n    Bind void to place-it:\n        Cite helper-block.\n    Done.\nDone.",
          "'helper-block' holds a function, so it cannot be cited inside another body" },
        { "define-interface.md", "an object that says it conforms and lacks a method", "Define interface greeter for the void function greet, given (the text name).\nDefine object robot with (the number id) and greeter.",
          "'robot' claims to satisfy 'greeter' but has no method 'greet'" },
        { "define-object.md", "a field left out", "Define object point with (the number x, the number y).\nDefine p as a new point { the x 1 }.",
          "field 'y' of 'point' is missing" },
        { "define-shorthand.md", "making one", "Define object circle with (the number radius).\nDefine object square with (the number side).\nDefine shorthand shape as (circle or square).\nDefine s as a new shape { the radius 1 }.",
          "'shape' is a shorthand for a type, not an object" },
        { "exit.md", "a status out of range", "Exit with 300.",
          "300 is not an exit status — they run from 0 to 255" },
        { "fact.md", "a number where a fact is asked for", "While 1, State \"forever\".",
          "a condition has to be true or false" },
        { "files-and-directories.md", "a write outside a `Try`", "Append \"x\" to the file \"log.txt\".",
          "appending to a file can fail — you must handle the failure" },
        { "foreign-source.md", "an axiom without its tag", "Pull a book on the c-language.\n    Define get-pid as [getpid()].\nDone.",
          "'get-pid' is foreign source, but nothing says what language it is in" },
        { "function.md", "a call with the wrong arguments, through a variable", "Bind number to double, given (the number x), x * 2.\nDefine op as double.\nState cast op on (\"two\").",
          "argument 1 of 'op' must be a number, but you passed a text" },
        { "getters-and-setters.md", "a getter sharing a field's name", "Define object point with (the number x):\n    Get x as number, 5.\nDone.",
          "'point' getter 'x' has the same name as one of its stored fields" },
        { "holes-in-text.md", "an empty hole", "State \"nothing {} here\".",
          "there is nothing between the braces: write a value there" },
        { "holes-in-text.md", "a record in a hole", "Define car as a record with (the make \"Honda\").\nState \"car: {car}\".",
          "a record (make: text) can't go in a hole" },
        { "holes-in-text.md", "a failure in a hole", "Bind number or failure to dig, given (the number spot):\n    Return a failure \"stones\".\nDone.\nTry to:\n    State cast dig on (1).\nDone.\nIn case of failure:\n    State \"{the failure}\".\nDone.",
          "a failure can't go in a hole" },
        { "increment-and-decrement.md", "a text", "Define word as \"a\".\nIncrement word by 1.",
          "arithmetic requires numbers on both sides" },
        { "increment-and-decrement.md", "a permanent variable", "Define limit as 3 permanently.\nIncrement limit by 1.",
          "'limit' is permanent" },
        { "insert.md", "a value of the wrong type", "Define scores as a series of number.\nInsert \"ten\" into scores.",
          "scores holds numbers" },
        { "interface.md", "an interface as a return type, accepting no conforming value", "Define interface greeter for the text function greet, given (the text name).\nDefine object robot with (the number id) and greeter:\n    Bind text to greet, given (the text name), \"BEEP\".\nDone.\nBind greeter to make-one, a new robot { the id 1 }.",
          "this function is declared to give back a greeter" },
        { "is-a.md", "a union used as one type without a test", "Define the (number or text) x as 42.\nState the length of x.",
          "'the length of' works on text only" },
        { "judge.md", "value arms without `Otherwise`", "Define command as \"cd\".\nJudge command, where it is:\n    \"cd\", state \"change directory\".\nDone.",
          "this judgment has no 'Otherwise'" },
        { "logic-and-gates.md", "a gate on numbers", "State 5 and 3.",
          "'and' is a gate, and a number has no bits to combine" },
        { "map.md", "a series as a key", "Define m as a map from series of number to text.",
          "'series of numbers' can't be a map key" },
        { "number.md", "a number too large to hold", "State 100000000000000000000000000000.",
          "100000000000000000000000000000 is larger than a number can hold — the largest is 79228162514264337593543950335, about 7.9e28" },
        { "object.md", "two object types with the same fields", "Define object point with (the number x).\nDefine object spot with (the number x).\nDefine the point p as a new spot { the x 1 }.",
          "'p' is declared as point, but the value is a spot" },
        { "operator-overloads.md", "overloading numbers", "Bind overloading +, given (the lhs is a number, the rhs is a number), 0.",
          "'number + number' already means something, so it cannot be overloaded" },
        { "pull.md", "a book pulled without `a book on`", "Pull math.\n    State math's pi.\nDone.",
          "'math' is a book, so it is pulled as one" },
        { "pull.md", "a module's type used after its block", "Define object shapes with () and module:\n    Define object point with (the number across, the number up).\nDone.\n\nPull shapes.\n    Define here as a new point { the across 3, the up 4 }.\nDone.\nDefine there as a new point { the across 1, the up 1 }.",
          "'point' is not a defined object type" },
        { "range.md", "a range written out backwards", "State range 10 to 1.",
          "'range 10 to 1' is empty, because it ends below where it starts" },
        { "record.md", "a field set to another type", "Define car as a record with (the make \"Honda\").\nThe make of car becomes 7.",
          "field 'make' holds a text, not a number" },
        { "regions.md", "storing a value made inside into a series that outlives it, through a function", "Bind series of number to smuggle, given (the series of number s), s.\n\nDefine outer as a series of number.\nPull a rabbit.\n    Define inner as a series of number with (1, 2, 3).\n    outer becomes cast smuggle on (inner).\nDone.",
          "this value is gone at the 'Done.' of the 'Pull' it was made inside, and this would keep it somewhere that lasts longer" },
        { "remove.md", "a permanent series", "Define suits as a series of text with (\"clubs\", \"hearts\") permanently.\nRemove \"clubs\" from suits.",
          "'suits' is permanent, and so is everything it holds" },
        { "return.md", "a `Return` outside any body", "Return 5.",
          "'Return' is used outside a function — it gives a function's answer back, and there is no function here" },
        { "send-and-close.md", "a value of the wrong type", "Define results as a channel of number.\nSend \"ten\" through results.",
          "this channel carries numbers, but you're sending a text" },
        { "series.md", "an empty series with no type", "Define empty as a series.",
          "an empty series has no items to infer its type from" },
        { "sorting.md", "a key that is neither a number nor a text", "Define flags as a series of fact with (true, false).\nState flags sorted by a function given (the fact f): Return f. Done.",
          "a key function must give back a number or text" },
        { "stash.md", "a stash made permanent", "Bind number to tally, given (the rabbit helper):\n    Have helper bury 1.\nDone.\nPull a rabbit as hopper.\n    Define s as cast tally on (hopper) permanently.\nDone.",
          "'s' is a stash, and a stash can't be permanent" },
        { "when-otherwise.md", "a side of the wrong type, once the type is declared", "Define big as true.\nDefine the number size as 10 when big, otherwise \"small\".",
          "'size' is declared as number, but the value is a (number or text)" },
        { "while.md", "`Stop` outside a loop", "Stop.",
          "'Stop' is used outside a loop — it leaves the loop it is in, and there is none here" },
    };

    [Theory]
    [MemberData(nameof(Examples))]
    public void IsStillRefused_ForItsOwnReason(string page, string what, string source, string words)
    {
        Exception? refusal = null;
        try
        {
            new TypeChecker().Check(new Parser(new CufetLexer(source).Tokenize()).Parse());
        }
        catch (Exception e) when (e is LexerException or ParseException or TypeException) { refusal = e; }
        Assert.True(refusal is not null, $"{page}, {what}: it checks clean now.");
        Assert.Contains(words, refusal!.Message);
    }
}
