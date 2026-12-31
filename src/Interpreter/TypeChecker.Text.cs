namespace Cufet.Interpreter;

public sealed partial class TypeChecker
{
    // ── Text operations (Slice 1) ─────────────────────────────────────────────

    private CufetType InferTextJoin(TextJoin tj)
    {
        var left  = InferType(tj.Left);
        var right = InferType(tj.Right);

        // A voidable on either side: say void. Its advice used to be `converted to text`, which
        // refused a voidable in turn — the fix led straight to a second refusal.
        foreach (var (side, type) in new[] { (tj.Left, left), (tj.Right, right) })
            if (type is VoidableType { Inner: var inner } && ConvertsToText(inner))
                throw VoidableMisuse(
                    side,
                    "only text that is there can be joined",
                    $"join a {FormatType(type)}",
                    inner == CufetType.Text
                        ? $"'{Defaulted(side, inner)}'"
                        : $"'({Defaulted(side, inner)}) converted to text'",
                    tj.Line, tj.Column);

        if (left != null && left != CufetType.Text)
            throw TypeError(
                "you can only join text to text",
                null,
                tj.Line, tj.Column,
                $"join a {FormatType(left)} to text",
                UnionNarrowingFix(tj.Left, left, CufetType.Text)
                ?? NoTextFix(tj.Left, left)
                ?? $"Convert the {FormatType(left)} first: use 'converted to text'.\nFor example: n converted to text joined to \" items\".");

        if (right != null && right != CufetType.Text)
            throw TypeError(
                "you can only join text to text",
                null,
                tj.Line, tj.Column,
                $"join text to a {FormatType(right)}",
                UnionNarrowingFix(tj.Right, right, CufetType.Text)
                ?? NoTextFix(tj.Right, right)
                ?? $"Convert the {FormatType(right)} first: use 'converted to text'.\nFor example: \"score: \" joined to n converted to text.");

        return CufetType.Text;
    }

    /// <summary>Everything `converted to text` takes, and so a hole.</summary>
    /// <remarks>
    /// ★ Narrower than what `State` prints, on purpose (2026-12-27; a record, an object, a map, a set and a
    /// matrix were let in for a day and taken out). `State` is for looking at a value, and a text is kept
    /// and compared: `"Row {plan}."` nearly always forgot the field, and letting it through would make how
    /// a record prints something programs rely on. The refusal says what to write (NoTextFix).
    /// </remarks>
    private static bool ConvertsToText(CufetType type) =>
        // ★★ A chase converts by an explicit COPY, and this is the whole reason the type pays for
        // itself: you build in the buffer, and cross to `text` once at the end. The buffer lives on
        // afterwards, independent — not consumed, and not a view, because a `text` that changed
        // under you would break the one thing `text` promises.
        type is ChaseType
        // ★ Source converts to its TEXT — the one step that makes text of it (DESIGN *An axiom's
        // text as a value*). Until here it is code, and can fill a code hole.
        || type is AxiomType source && IsSourceValue(source)
        || ConvertsAsShown(type);

    /// <summary>Converts to exactly the text `State` prints for it.</summary>
    /// <remarks>Not a chase, nor a series of them: a chase prints as its letters, `(h, i)`, and converts
    /// to its text, `hi`, so the two would disagree.</remarks>
    private static bool ConvertsAsShown(CufetType type) => type switch
    {
        NumberType or FactType or TextType or BitsType => true,
        SeriesType { ElementType: var element } => ConvertsAsShown(element),
        _ => false,
    };

    /// <summary>
    /// The fix line for a value `converted to text` would refuse; null for one it takes.
    /// </summary>
    /// <remarks>
    /// ★ A join used to offer `converted to text` for ANY value that wasn't text, so a record was
    /// sent to a second refusal (found by the user, playing the Records lesson). A record or an object in
    /// a variable is shown one of its fields, written the way that works. A union one of whose cases
    /// does convert is told how to find out which case it holds, as a sum is.
    /// </remarks>
    private string? NoTextFix(IExpression expr, CufetType type, bool inHole = false)
    {
        if (ConvertsToText(type)) return null;
        // Its message is a text already, so it goes anywhere text does.
        if (type is FailureMarkerType or ExceptionMarkerType)
        {
            string read = $"the message of the {FormatType(type)}";
            return $"Use its message, which is text: '{(inHole ? $"{{{read}}}" : read)}'.";
        }
        if (type is MappingType)
            return "Use its key or its value: 'the key of …' or 'the value of …'.";
        if (type is UnionType { Cases: { } cases } && cases.FirstOrDefault(ConvertsToText) is { } shownCase)
            return UnionNarrowingFix(expr, type, shownCase);
        // ⚠ Not a module that keeps to an interface: its fields can't be read from outside.
        var fields = type switch
        {
            RecordType record => record.NamedFields,
            ObjectType ot when HandsOutOnly(ot) is null => GetAllNamedFields(ot),
            _ => [],
        };
        if (expr is VariableReference { Name: var name })
            foreach (var (field, fieldType) in fields)
                if (ConvertsToText(fieldType))
                {
                    string read = $"{name}'s {field}";
                    string shown = inHole ? $"{{{read}}}"
                        : fieldType == CufetType.Text ? read
                        : $"{read} converted to text";
                    return $"{(type is RecordType ? "A record" : "An object")} has no text of its own. Use one of its fields: '{shown}'.";
                }
        if (type is RecordType or ObjectType or InterfaceType or MapType or SetType or MatrixType or SeriesType
            or UnionType or VoidableType)
        {
            string said = FormatExpr(expr);
            return $"It has no text of its own, but 'State' prints it: 'State {(said.Contains("<expression>") ? "…" : said)}.'";
        }
        return $"There is no text to show for a {FormatType(type)}.";
    }

    private CufetType InferTextConvert(TextConvert tc)
    {
        var operand = InferType(tc.Value);
        if (operand == null) return CufetType.Text;
        if (ConvertsToText(operand)) return CufetType.Text;
        if (operand is VoidableType { Inner: var inner } && ConvertsToText(inner))
            throw VoidableMisuse(
                tc.Value,
                "void has no text to convert to",
                tc.IsHole ? $"put a {FormatType(operand)} in a hole"
                          : $"convert a {FormatType(operand)} to text",
                tc.IsHole ? $"'{{{Defaulted(tc.Value, inner)}}}'"
                          : $"'({Defaulted(tc.Value, inner)}) converted to text'",
                tc.Line, tc.Column);
        // ⚠ In a hole nobody wrote `converted to text`, so the refusal doesn't speak of it.
        throw TypeError(
            tc.IsHole ? $"a {FormatType(operand)} can't go in a hole"
                      : $"'converted to text' doesn't work on {FormatTypePlural(operand)}",
            null,
            tc.Line, tc.Column,
            tc.IsHole ? $"put a {FormatType(operand)} in a hole"
                      : $"convert a {FormatType(operand)} to text",
            NoTextFix(tc.Value, operand, tc.IsHole)!);
    }

    private CufetType InferNumberConvert(NumberConvert nc)
    {
        var operand = InferType(nc.Value);

        // Bits to number is TOTAL and cannot fail: bits hold at most 64 bits, and a number's
        // mantissa is 96, so every pattern has a quantity. So this yields a plain number, not a
        // voidable one — unlike text, which may simply not be a number at all.
        if (operand == CufetType.Bits) return CufetType.Number;

        // ★ A text that may not be there converts as well: void is no number either, and one
        // `but void is` answers for both. `read a line from the input converted to number` is one.
        if (operand != null && operand != CufetType.Text && operand is not VoidableType { Inner: TextType })
            throw TypeError(
                "'converted to number' expects text or bits",
                null,
                nc.Line, nc.Column,
                $"convert a {FormatType(operand)} to number",
                "Text converts to a voidable number — void if it isn't a valid number. Bits " +
                "convert to a plain number, since every bit pattern is some quantity.");
        return new VoidableType(CufetType.Number);
    }

    // <number> converted to hex|binary|octal — the crossing from quantity to pattern.
    //
    // This is what recovers the expressiveness a display-only transform would have had: a
    // COMPUTED value can be shown in hex, not just a literal written that way.
    //
    // It RAISES rather than yielding a voidable, for the same reason arithmetic overflow does —
    // a voidable would ride in the type and force an unwrap at every crossing. The failures are
    // programming errors (a fraction, a negative, something past 64 bits), not data conditions
    // the way "this text isn't a number" is.
    private CufetType InferBitsConvert(BitsConvert bc)
    {
        var operand = InferType(bc.Target);
        if (operand != null && operand != CufetType.Number)
            throw TypeError(
                $"'converted to {BitsBaseName(bc.ToBase)}' expects a number",
                null,
                bc.Line, bc.Column,
                $"convert a {FormatType(operand)} to {BitsBaseName(bc.ToBase)}",
                operand == CufetType.Bits
                    ? "This is already a bit pattern. To show it in another base, convert it to " +
                      "a number first: 'x converted to number converted to binary'."
                    : "Only a number can be converted to a bit pattern.");
        return CufetType.Bits;
    }

    internal static string BitsBaseName(char b) => b switch
    {
        'x' => "hex", 'o' => "octal", 'b' => "binary", _ => "bits",
    };


    // ── Text operations (Slice 2: split, contains, find, substring) ───────────

    private CufetType InferTextSplit(TextSplit split)
    {
        var textType = InferType(split.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'split by' works on text only",
                null, split.Line, split.Column,
                $"split a {FormatType(textType)}",
                "Only text can be split. Convert the value to text first if needed.");

        var delimType = InferType(split.Delimiter);
        if (delimType != null && delimType != CufetType.Text)
            throw TypeError(
                "the delimiter in 'split by' must be text",
                null, split.Line, split.Column,
                $"split by a {FormatType(delimType)}",
                "Use a text value as the delimiter, e.g. \",\".");

        if (split.Delimiter is StringLiteral { Value: "" })
            throw TypeError(
                "'split by' needs a non-empty delimiter",
                null, split.Line, split.Column,
                "split by an empty piece of text",
                "Use a delimiter with at least one character.");

        return new SeriesType(CufetType.Text);
    }

    private CufetType InferTextContains(TextContains contains)
    {
        var textType = InferType(contains.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'contains' works on text only",
                null, contains.Line, contains.Column,
                $"check whether a {FormatType(textType)} contains something",
                "Only text values support 'contains'. Convert the value to text first if needed.");

        var subType = InferType(contains.Substring);
        if (subType != null && subType != CufetType.Text)
            throw TypeError(
                "'contains' checks for text only",
                null, contains.Line, contains.Column,
                $"check whether text contains a {FormatType(subType)}",
                "Convert the value to text first if needed.");

        return CufetType.Fact;
    }

    private CufetType InferTextAffixTest(TextAffixTest test)
    {
        var phrase = test.AtEnd ? "ends with" : "starts with";
        var textType = InferType(test.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                $"'{phrase}' works on text only",
                null, test.Line, test.Column,
                $"check whether a {FormatType(textType)} {phrase} something",
                $"Only text values support '{phrase}'. Convert the value to text first if needed.");

        var affixType = InferType(test.Affix);
        if (affixType != null && affixType != CufetType.Text)
            throw TypeError(
                $"'{phrase}' checks for text only",
                null, test.Line, test.Column,
                $"check whether text {phrase} a {FormatType(affixType)}",
                "Convert the value to text first if needed.");

        return CufetType.Fact;
    }

    private CufetType InferTextFind(TextFind find)
    {
        var subType = InferType(find.Substring);
        if (subType != null && subType != CufetType.Text)
            throw TypeError(
                "'the position of ... in ...' looks for text only",
                null, find.Line, find.Column,
                $"look for a {FormatType(subType)}",
                "Convert the value to text first if needed.");

        var textType = InferType(find.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'the position of ... in ...' searches text only",
                null, find.Line, find.Column,
                $"search in a {FormatType(textType)}",
                "Convert the value to text first if needed.");

        return new VoidableType(CufetType.Number);
    }

    private CufetType InferTextSubstringRange(TextSubstringRange range)
    {
        var textType = InferType(range.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'the characters ... of' works on text only",
                null, range.Line, range.Column,
                $"take characters from a {FormatType(textType)}",
                "Only text has characters to take. Convert the value to text first if needed.");

        var fromType = InferType(range.From);
        if (fromType != null && fromType != CufetType.Number)
            throw TypeError(
                "a character position must be a number",
                null, range.Line, range.Column,
                $"use a {FormatType(fromType)} as a character position",
                "Positions are counted starting at 1, like series ordinals.");

        if (range.To != null)
        {
            var toType = InferType(range.To);
            if (toType != null && toType != CufetType.Number)
                throw TypeError(
                    "a character position must be a number",
                    null, range.Line, range.Column,
                    $"use a {FormatType(toType)} as a character position",
                    "Positions are counted starting at 1, like series ordinals.");
        }

        var literalFrom = TryGetLiteralNumber(range.From);
        if (literalFrom <= 0)
            throw TypeError(
                "a character position must be 1 or greater",
                null, range.Line, range.Column,
                $"start at position {literalFrom}",
                "Positions are counted starting at 1, like series ordinals — not 0.");

        return CufetType.Text;
    }

    private CufetType InferTextSubstringEdge(TextSubstringEdge edge)
    {
        var textType = InferType(edge.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'the first/last ... characters of' works on text only",
                null, edge.Line, edge.Column,
                $"take characters from a {FormatType(textType)}",
                "Only text has characters to take. Convert the value to text first if needed.");

        var countType = InferType(edge.Count);
        if (countType != null && countType != CufetType.Number)
            throw TypeError(
                "a character count must be a number",
                null, edge.Line, edge.Column,
                $"use a {FormatType(countType)} as a character count",
                "Use a number of characters, e.g. 'the first 3 characters of greeting'.");

        return CufetType.Text;
    }

    // ── Text operations (Slice 3: replace, case, trim) ────────────────────────

    private CufetType InferTextReplace(TextReplace tr)
    {
        var textType = InferType(tr.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'replace ... with ... in ...' works on text only",
                null, tr.Line, tr.Column,
                $"replace inside a {FormatType(textType)}",
                "Only text can be searched and replaced. Convert the value to text first if needed.");

        var oldType = InferType(tr.Old);
        if (oldType != null && oldType != CufetType.Text)
            throw TypeError(
                "the text being replaced must be text",
                null, tr.Line, tr.Column,
                $"replace a {FormatType(oldType)}",
                "Use a text value as the target, e.g. \"a\".");

        var newType = InferType(tr.New);
        if (newType != null && newType != CufetType.Text)
            throw TypeError(
                "the replacement must be text",
                null, tr.Line, tr.Column,
                $"replace with a {FormatType(newType)}",
                "Use a text value as the replacement, e.g. \"X\" (or \"\" to delete).");

        if (tr.Old is StringLiteral { Value: "" })
            throw TypeError(
                "'replace' needs a non-empty target",
                null, tr.Line, tr.Column,
                "replace an empty piece of text",
                "Use a target with at least one character.");

        return CufetType.Text;
    }

    private CufetType InferTextCase(TextCase tc)
    {
        var textType = InferType(tc.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'in uppercase'/'in lowercase' work on text only",
                null, tc.Line, tc.Column,
                $"change the case of a {FormatType(textType)}",
                "Only text has a case to change. Convert the value to text first if needed.");
        return CufetType.Text;
    }

    private CufetType InferCharacterTest(CharacterTest test)
    {
        var word = test.Class.ToString().ToLowerInvariant();
        var textType = InferType(test.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                $"'is {word}' works on text only",
                null, test.Line, test.Column,
                $"ask whether a {FormatType(textType)} is {word}",
                "Only text is made of characters. Convert the value to text first if needed.");
        return CufetType.Fact;
    }

    private CufetType InferCodePointOf(CodePointOf codePoint)
    {
        var textType = InferType(codePoint.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'the code point of' works on text only",
                null, codePoint.Line, codePoint.Column,
                $"take the code point of a {FormatType(textType)}",
                "Only a character has a code point. Convert the value to text first if needed.");
        return CufetType.Number;
    }

    private CufetType InferTextTrim(TextTrim trim)
    {
        var textType = InferType(trim.Text);
        if (textType != null && textType != CufetType.Text)
            throw TypeError(
                "'trimmed' works on text only",
                null, trim.Line, trim.Column,
                $"trim a {FormatType(textType)}",
                "Only text has surrounding whitespace to trim. Convert the value to text first if needed.");
        return CufetType.Text;
    }
}
