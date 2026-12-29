using Cufet.Lexer;
using Xunit;

namespace Cufet.Lexer.Tests;

public class LexerTests
{
    private static IReadOnlyList<Token> Lex(string source) => new Lexer(source).Tokenize();

    // Strips the trailing Eof so assertions stay concise.
    private static IReadOnlyList<Token> LexTokens(string source)
    {
        var all = Lex(source);
        return all.Take(all.Count - 1).ToList();
    }

    // ── Identifiers ────────────────────────────────────────────────────────

    [Fact]
    public void SimpleIdentifier()
    {
        var tokens = LexTokens("foo");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal("foo", tokens[0].Lexeme);
    }

    [Fact]
    public void IdentifierWithInternalDash()
    {
        var tokens = LexTokens("foo-bar");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal("foo-bar", tokens[0].Lexeme);
    }

    [Fact]
    public void IdentifierWithMultipleInternalDashes()
    {
        var tokens = LexTokens("foo-bar-baz");
        Assert.Single(tokens);
        Assert.Equal("foo-bar-baz", tokens[0].Lexeme);
    }

    [Fact]
    public void IdentifierWithDigits()
    {
        var tokens = LexTokens("x2");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal("x2", tokens[0].Lexeme);
    }

    [Fact]
    public void TrailingDashIsMinusOperator()
    {
        // "foo-" → Identifier "foo" + Minus; '-' is now a valid arithmetic token
        var tokens = LexTokens("foo-");
        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal(TokenType.Minus,      tokens[1].Type);
    }

    [Theory]
    [InlineData("foo")]
    [InlineData("myVar")]
    [InlineData("total")]
    public void LowercaseInitialIdentifierIsValid(string word)
    {
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal(word, tokens[0].Lexeme); // case is preserved in the body
    }

    [Theory]
    [InlineData("Foo")]
    [InlineData("FOO")]
    [InlineData("Total")]
    public void UppercaseInitialIdentifierThrows(string word)
    {
        Assert.Throws<LexerException>(() => LexTokens(word));
    }

    [Fact]
    public void IdentifierBodyCaseIsPreserved()
    {
        // First char must be lowercase; remaining chars retain their case.
        // myVar and myvar are distinct identifiers.
        var tokens = LexTokens("myVar myvar");
        Assert.Equal(2, tokens.Count);
        Assert.Equal("myVar", tokens[0].Lexeme);
        Assert.Equal("myvar", tokens[1].Lexeme);
    }

    // ── Capitalized contextual statement words ────────────────────────────
    //
    // `output` opens a statement but is not reserved, so a program may still use the name. That
    // left it as the one statement in the language that could not begin with a capital. Allowing
    // the capitalized spelling costs nothing, because an uppercase-initial identifier was already
    // illegal — so `Output` was never available to anyone as a name.

    [Fact]
    public void CapitalizedOutput_Lexes()
    {
        var tokens = LexTokens("Output");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal("Output", tokens[0].Lexeme);   // kept as typed
    }

    [Fact]
    public void LowercaseOutput_IsStillAnOrdinaryIdentifier()
    {
        var tokens = LexTokens("output");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }

    [Fact]
    public void OtherCapitalizedIdentifiers_AreStillRejected()
    {
        // The exemption is one word, not a relaxation of the rule.
        var ex = Assert.Throws<LexerException>(() => Lex("Total"));
        Assert.Contains("'Total' isn't a word Cufet knows to start a line with", ex.Message);
    }

    [Theory]
    [InlineData("State alice'x.", "Line 1, column 12: Cufet doesn't know the character \"'\" here.")]
    [InlineData("State 1 # 2.", "Line 1, column 9: Cufet doesn't know the character \"#\" here.")]
    public void ACharacterCufetDoesNotKnow_IsNamedAfterItsPlace(string source, string message)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.Equal(message, ex.Message);
    }

    // —— Quoted text whose closing quote is missing ————————————————————————————————————
    //
    // ⚠⚠ Quoted text may run across lines, so a closing quote left off pairs the text with the
    // next line's opening quote and puts every quote after out of step. It was refused at the END
    // OF THE FILE (`unterminated string literal`), or at a later word "needing" quote marks it
    // had. MEASURED: 2 of about 11,500 quoted texts in the repository run across a line on purpose.

    [Theory]
    [InlineData("State \"Hello, Grace!.")]
    [InlineData("State \"a\\")]
    public void TextThatNeverEnds_OnItsOwnLine_IsReportedAtItsOpeningQuote(string source)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.Equal("Line 1, column 7: this text never ends. Is its closing quote mark missing?", ex.Message);
    }

    [Theory]
    [InlineData("State \"Hello.\nState \"Bye\".", 1, 7)]                                   // a capital word after
    [InlineData("State \"a.\nState \"b\".\nState \"c\".\nState \"d\".", 1, 7)]              // the end of the file
    [InlineData("If 2 is 2:\n    State \"a.\nDone.\nState \"b\".", 2, 11)]
    [InlineData("Define name as \"Grace.\nState \"Hi, {name}!\".", 1, 16)]
    public void AMissingClosingQuote_IsReportedAtTheTextThatRanOn(string source, int line, int column)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.Equal($"Line {line}, column {column}: this text runs on past the end of its line. "
                   + "Is its closing quote mark missing?", ex.Message);
    }

    /// <remarks>
    /// ⚠ `"Hi {name".` was told its closing quote was missing, which it is not: the `}` is. The hole
    /// is still open, so that quote reads as the start of a text inside it.
    /// </remarks>
    [Theory]
    [InlineData("State \"Hi {name.")]
    [InlineData("State \"Hi {name\".")]
    [InlineData("State \"Hi {name, hello\".")]
    [InlineData("State \"Hi {name and {name}\".")]
    [InlineData("State \"Hi {\".")]
    [InlineData("State \"Hi {name\".\nState \"Bye\".")]
    [InlineData("State \"Hi {name\".\nState \"bye {name}\".")]
    [InlineData("State \"Hi {name\".\nState 5.")]
    [InlineData("State \"Hi {name!\".")]
    [InlineData("State \"Hi {name' there\".")]
    public void AHoleLeftOpen_IsReportedAtItsBrace(string source)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.Equal("Line 1, column 11: this '{' never closes: a '}' is missing.", ex.Message);
    }

    /// <remarks>★ The guards: a missing quote before a good hole is still the quote's, and a hole
    /// holding a text of its own still lexes.</remarks>
    [Fact]
    public void AClosedHole_IsNotBlamed()
    {
        var ex = Assert.Throws<LexerException>(() => Lex("State \"a {name} b.\nState \"Bye\"."));
        Assert.StartsWith("Line 1, column 7: this text runs on past the end of its line.", ex.Message);
        ex = Assert.Throws<LexerException>(() => Lex("State \"Hi {name!}\"."));
        Assert.Equal("Line 1, column 16: Cufet doesn't know the character \"!\" here.", ex.Message);
        ex = Assert.Throws<LexerException>(() => Lex("State \"Hi {}\"."));
        Assert.Equal("Line 1, column 12: there is nothing between the braces: write a value there.", ex.Message);
        LexTokens("State \"Hi {cast f on (\"x {name}\")}\".");
    }

    /// <remarks>★ The guard: text run across lines ON PURPOSE leaves a mistake on a later line
    /// alone. Only a refusal on the line where the run-on text ended is put down to it.</remarks>
    [Fact]
    public void TextRunAcrossLinesOnPurpose_LeavesALaterMistakeAlone()
    {
        var ex = Assert.Throws<LexerException>(() => Lex("Define note as \"first\nsecond\".\nState note.\nState Hello."));
        Assert.StartsWith("Line 4, column 7: 'Hello' starts with a capital letter", ex.Message);
    }

    [Fact]
    public void TextRunAcrossLinesOnPurpose_StillLexes()
    {
        var tokens = LexTokens("Define note as \"first\nsecond\".");
        Assert.Contains(tokens, t => t.Type == TokenType.String && t.Lexeme == "first\nsecond");
    }

    // —— A word with a capital that is no keyword, told by where it stands ———————————————
    //
    // ⚠⚠ All three used to get `identifier 'X' must start with a lowercase letter`. Play-tested in
    // the tutorial: `Stat "Hello".` and `State Hello.` got it, and neither reader had written an
    // identifier. The token before the word is what tells them apart.

    [Theory]
    [InlineData("Stat \"Hello\".", "Line 1, column 1: 'Stat' isn't a word Cufet knows to start a line with. Did you mean 'State'?")]
    [InlineData("Defin x as 1.", "Line 1, column 1: 'Defin' isn't a word Cufet knows to start a line with. Did you mean 'Define'?")]
    [InlineData("State \"a\".\nStat \"b\".", "Line 2, column 1: 'Stat' isn't a word Cufet knows to start a line with. Did you mean 'State'?")]
    [InlineData("If true:\n    Stat \"a\".\nDone.", "Line 2, column 5: 'Stat' isn't a word Cufet knows to start a line with. Did you mean 'State'?")]
    public void ALinesFirstWord_IsAnUnknownWord_WithTheNearOne(string source, string message)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.Equal(message, ex.Message);
    }

    /// <remarks>★ The guard on the suggestion: two letters off would answer `Say` with 'Set', and
    /// a three-letter word one off does it too (`Let` → 'Set') — a real keyword, and wrong.</remarks>
    [Theory]
    [InlineData("Say \"Hello\".", "Say")]
    [InlineData("Let x be 3.", "Let")]
    [InlineData("Print \"Hello\".", "Print")]
    public void ALinesFirstWord_FarFromAnyStatement_GetsNoSuggestion(string source, string word)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.Equal($"Line 1, column 1: '{word}' isn't a word Cufet knows to start a line with.", ex.Message);
    }

    /// <remarks>⚠ Play-tested: `Else` in the lesson on choosing was told only that Cufet did not
    /// know it. The `else` family names Cufet's own word.</remarks>
    [Theory]
    [InlineData("Else, state \"a\".", "Else", "Otherwise")]
    [InlineData("Else if true, state \"a\".", "Else", "Otherwise")]
    [InlineData("Elif true, state \"a\".", "Elif", "Otherwise if")]
    [InlineData("Elsif true, state \"a\".", "Elsif", "Otherwise if")]
    [InlineData("ElseIf true, state \"a\".", "ElseIf", "Otherwise if")]
    public void AnotherLanguagesElse_IsToldCufetsWord(string source, string word, string own)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.Equal($"Line 1, column 1: '{word}' isn't a word Cufet knows to start a line with. Cufet says '{own}'.", ex.Message);
    }

    [Theory]
    [InlineData("Define Total as 1.", "total")]
    [InlineData("Define hops as 2.\nThe Hops becomes 3.", "hops")]
    [InlineData("Hops becomes 3.", "hops")]
    [InlineData("Define hops as 2.\nHops  becomes 3.", "hops")]
    [InlineData("If true, Hops becomes 3.", "hops")]
    [InlineData("If true:\n    Hops\n        becomes 3.\nDone.", "hops")]
    [InlineData("Else becomes 3.", "else")]
    [InlineData("Stat becomes 3.", "stat")]
    [InlineData("Grace's size becomes 3.", "grace")]
    [InlineData("Bind number to Double, given (the number n):\n    Return n * 2.\nDone.", "double")]
    public void AWordWhereANameBelongs_IsToldNamesStartLowercase(string source, string lowered)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.EndsWith($": names start with a lowercase letter: write '{lowered}'.", ex.Message);
    }

    [Theory]
    [InlineData("State Hello.", "Hello", "hello")]
    [InlineData("State Grace's here.", "Grace", "grace")]
    [InlineData("State Hops becoming.", "Hops", "hops")]
    [InlineData("State \"Hi\", Grace.", "Grace", "grace")]
    [InlineData("Define total as 1.\nState Total.", "Total", "total")]
    public void AWordAnywhereElse_IsOfferedQuoteMarksOrALowercaseName(string source, string word, string lowered)
    {
        var ex = Assert.Throws<LexerException>(() => Lex(source));
        Assert.EndsWith($": '{word}' starts with a capital letter, so it can't be a name. If these are words to say, "
                      + $"put them in quote marks. If it's a name, write '{lowered}'.", ex.Message);
    }

    [Fact]
    public void TheRenamedAdd_SaysWhatToWrite()
    {
        // `Add … to` became `Insert … into`, and `add` became an ordinary name — so the old
        // statement used to be told only that an identifier must start with a lowercase letter.
        var ex = Assert.Throws<LexerException>(() => Lex("Add 4 to scores."));
        // It says what to write, and nothing of what Cufet used to say: a newcomer never saw that (2026-12-29).
        Assert.EndsWith(": 'Add' isn't a word Cufet uses. To put 4 in a series called scores, write 'Insert 4 into scores'.", ex.Message);
    }

    [Fact]
    public void TheRenamedWord_IsStillAnOrdinaryNameInLowercase()
    {
        var tokens = LexTokens("add");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }

    // ── Reserved keyword: it ──────────────────────────────────────────────

    [Fact]
    public void ItIsPronounNotIdentifier()
    {
        var tokens = LexTokens("it");
        Assert.Single(tokens);
        Assert.Equal(TokenType.It, tokens[0].Type);
    }

    [Fact]
    public void ItKeywordIsCaseInsensitive()
    {
        foreach (var s in new[] { "it", "It", "IT" })
        {
            var tokens = LexTokens(s);
            Assert.Single(tokens);
            Assert.Equal(TokenType.It, tokens[0].Type);
        }
    }

    [Fact]
    public void ItPrefixIdentifierIsIdentifier()
    {
        // "itself" starts with "it" but is not the keyword
        var tokens = LexTokens("itself");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal("itself", tokens[0].Lexeme);
    }

    // ── Articles (noise tokens) ───────────────────────────────────────────

    [Theory]
    [InlineData("a")]
    [InlineData("an")]
    [InlineData("the")]
    public void ArticlesAreNoise(string article)
    {
        var tokens = LexTokens(article);
        Assert.Single(tokens);
        Assert.Equal(TokenType.Article, tokens[0].Type);
        Assert.True(tokens[0].IsNoise);
    }

    [Fact]
    public void ArticlesAreCaseInsensitive()
    {
        foreach (var s in new[] { "the", "The", "THE", "a", "A", "an", "AN" })
        {
            var tokens = LexTokens(s);
            Assert.Single(tokens);
            Assert.Equal(TokenType.Article, tokens[0].Type);
        }
    }

    // ── Reference forms ──────────────────────────────────────────────────

    [Fact]
    public void ArticlePrecedingIdentifier()
    {
        var tokens = LexTokens("the counter");
        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.Article, tokens[0].Type);
        Assert.Equal(TokenType.Identifier, tokens[1].Type);
        Assert.Equal("counter", tokens[1].Lexeme);
    }

    [Fact]
    public void ArticlePrecedingIdentifierWithDash()
    {
        var tokens = LexTokens("a retry-count");
        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.Article, tokens[0].Type);
        Assert.Equal("retry-count", tokens[1].Lexeme);
    }

    // ── Multiline / line tracking ─────────────────────────────────────────

    [Fact]
    public void LineNumbersTracked()
    {
        var tokens = LexTokens("foo\nbar");
        Assert.Equal(1, tokens[0].Line);
        Assert.Equal(2, tokens[1].Line);
    }

    // ── Numbers ───────────────────────────────────────────────────────────

    [Fact]
    public void IntegerLiteral()
    {
        var tokens = LexTokens("42");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Number, tokens[0].Type);
        Assert.Equal("42", tokens[0].Lexeme);
    }

    [Fact]
    public void SingleDigit()
    {
        var tokens = LexTokens("0");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Number, tokens[0].Type);
    }

    [Fact]
    public void DecimalLiteral()
    {
        var tokens = LexTokens("3.14");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Number, tokens[0].Type);
        Assert.Equal("3.14", tokens[0].Lexeme);
    }

    [Fact]
    public void DecimalFollowedByTerminator()
    {
        // 3.14. → Number("3.14") + Dot
        var tokens = LexTokens("3.14.");
        Assert.Equal(2, tokens.Count);
        Assert.Equal(TokenType.Number, tokens[0].Type);
        Assert.Equal("3.14", tokens[0].Lexeme);
        Assert.Equal(TokenType.Dot, tokens[1].Type);
    }

    [Fact]
    public void IntegerFollowedByTerminator()
    {
        // 5. → the dot is NOT a decimal point (no digit after it) → Number("5") + Dot
        var tokens = LexTokens("5.");
        Assert.Equal(2, tokens.Count);
        Assert.Equal("5", tokens[0].Lexeme);
        Assert.Equal(TokenType.Dot, tokens[1].Type);
    }

    [Fact]
    public void DotOnIdentifierIsTerminator()
    {
        // x.5 → Identifier + Dot + Number (downstream parse error, correct lex)
        var tokens = LexTokens("x.5");
        Assert.Equal(3, tokens.Count);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal(TokenType.Dot,        tokens[1].Type);
        Assert.Equal(TokenType.Number,     tokens[2].Type);
    }

    // ── Strings ───────────────────────────────────────────────────────────

    [Fact]
    public void SimpleString()
    {
        var tokens = LexTokens("\"hello\"");
        Assert.Single(tokens);
        Assert.Equal(TokenType.String, tokens[0].Type);
        Assert.Equal("hello", tokens[0].Lexeme);
    }

    [Fact]
    public void StringWithSingleQuotes()
    {
        var tokens = LexTokens("\"I can't do that\"");
        Assert.Single(tokens);
        Assert.Equal("I can't do that", tokens[0].Lexeme);
    }

    [Fact]
    public void String_Escape_DoubleQuote()
    {
        // Cufet source: "say \"hi\""  →  decoded: say "hi"
        var tokens = LexTokens("\"say \\\"hi\\\"\"");
        Assert.Single(tokens);
        Assert.Equal("say \"hi\"", tokens[0].Lexeme);
    }

    [Fact]
    public void String_Escape_Newline()
    {
        var tokens = LexTokens("\"a\\nb\"");
        Assert.Single(tokens);
        Assert.Equal("a\nb", tokens[0].Lexeme);
    }

    [Fact]
    public void String_Escape_Tab()
    {
        var tokens = LexTokens("\"a\\tb\"");
        Assert.Single(tokens);
        Assert.Equal("a\tb", tokens[0].Lexeme);
    }

    [Fact]
    public void String_Escape_CarriageReturn()
    {
        var tokens = LexTokens("\"a\\rb\"");
        Assert.Single(tokens);
        Assert.Equal("a\rb", tokens[0].Lexeme);
    }

    [Fact]
    public void String_Escape_Backslash()
    {
        var tokens = LexTokens("\"a\\\\b\"");
        Assert.Single(tokens);
        Assert.Equal("a\\b", tokens[0].Lexeme);
    }

    [Fact]
    public void String_Escape_LBrace()
    {
        var tokens = LexTokens("\"a\\{b\"");
        Assert.Single(tokens);
        Assert.Equal("a{b", tokens[0].Lexeme);
    }

    [Fact]
    public void String_Escape_RBrace()
    {
        var tokens = LexTokens("\"a\\}b\"");
        Assert.Single(tokens);
        Assert.Equal("a}b", tokens[0].Lexeme);
    }

    [Fact]
    public void String_UnrecognizedEscapeThrows()
    {
        Assert.Throws<LexerException>(() => Lex("\"\\z\""));
    }

    [Fact]
    public void UnterminatedStringThrows()
    {
        Assert.Throws<LexerException>(() => Lex("\"oops"));
    }

    // ── String interpolation ──────────────────────────────────────────────

    // Helper: extract token types (without Eof) from an interpolated-string source.
    private static IReadOnlyList<TokenType> LexTypes(string source) =>
        LexTokens(source).Select(t => t.Type).ToList();

    [Fact]
    public void Interp_PlainStringUnchanged()
    {
        // No bare '{' → still emits a single String token, not InterpolOpen.
        var tokens = LexTokens("\"hello\"");
        Assert.Single(tokens);
        Assert.Equal(TokenType.String, tokens[0].Type);
    }

    [Fact]
    public void Interp_EscapedBraceIsNotInterpolation()
    {
        // \{ and \} produce literal braces; the string is still plain.
        var tokens = LexTokens("\"\\{not interp\\}\"");
        Assert.Single(tokens);
        Assert.Equal(TokenType.String, tokens[0].Type);
        Assert.Equal("{not interp}", tokens[0].Lexeme);
    }

    [Fact]
    public void Interp_SimpleTokenStream()
    {
        // "hello {name}!" → InterpolOpen, StringPiece, InterpolHoleOpen,
        //                    Identifier, InterpolHoleClose, StringPiece, InterpolClose
        var types = LexTypes("\"hello {name}!\"");
        Assert.Equal(
            new[] { TokenType.InterpolOpen, TokenType.StringPiece,
                    TokenType.InterpolHoleOpen, TokenType.Identifier, TokenType.InterpolHoleClose,
                    TokenType.StringPiece, TokenType.InterpolClose },
            types);
    }

    [Fact]
    public void Interp_TokenStream_LeadingHole()
    {
        // "{name} says" — no leading StringPiece (empty pieces are omitted)
        var types = LexTypes("\"{name} says\"");
        Assert.Equal(
            new[] { TokenType.InterpolOpen,
                    TokenType.InterpolHoleOpen, TokenType.Identifier, TokenType.InterpolHoleClose,
                    TokenType.StringPiece, TokenType.InterpolClose },
            types);
    }

    [Fact]
    public void Interp_TokenStream_TrailingHole()
    {
        // "hello {name}" — no trailing StringPiece
        var types = LexTypes("\"hello {name}\"");
        Assert.Equal(
            new[] { TokenType.InterpolOpen, TokenType.StringPiece,
                    TokenType.InterpolHoleOpen, TokenType.Identifier, TokenType.InterpolHoleClose,
                    TokenType.InterpolClose },
            types);
    }

    [Fact]
    public void Interp_TokenStream_AdjacentHoles()
    {
        // "{x}{y}" — two holes with no piece between them
        var types = LexTypes("\"{x}{y}\"");
        Assert.Equal(
            new[] { TokenType.InterpolOpen,
                    TokenType.InterpolHoleOpen, TokenType.Identifier, TokenType.InterpolHoleClose,
                    TokenType.InterpolHoleOpen, TokenType.Identifier, TokenType.InterpolHoleClose,
                    TokenType.InterpolClose },
            types);
    }

    [Fact]
    public void Interp_TokenStream_ArithmeticHole()
    {
        // "{1 + 2}" — arithmetic inside hole
        var types = LexTypes("\"{1 + 2}\"");
        Assert.Equal(
            new[] { TokenType.InterpolOpen,
                    TokenType.InterpolHoleOpen,
                    TokenType.Number, TokenType.Plus, TokenType.Number,
                    TokenType.InterpolHoleClose,
                    TokenType.InterpolClose },
            types);
    }

    [Fact]
    public void Interp_TokenStream_NestedBracesInHole()
    {
        // "{x {y: 1}}" — object literal inside hole; outer } is the hole close
        var types = LexTypes("\"{x {y: 1}}\"");
        Assert.Equal(
            new[] { TokenType.InterpolOpen,
                    TokenType.InterpolHoleOpen,
                    TokenType.Identifier, TokenType.LBrace, TokenType.Identifier,
                    TokenType.Colon, TokenType.Number, TokenType.RBrace,
                    TokenType.InterpolHoleClose,
                    TokenType.InterpolClose },
            types);
    }

    [Fact]
    public void Interp_StringPieceLexemesPreserved()
    {
        // The literal parts must survive correctly.
        var tokens = LexTokens("\"hello {name}!\"");
        var pieces = tokens.Where(t => t.Type == TokenType.StringPiece).ToList();
        Assert.Equal(2, pieces.Count);
        Assert.Equal("hello ", pieces[0].Lexeme);
        Assert.Equal("!", pieces[1].Lexeme);
    }

    [Fact]
    public void Interp_EscapesInsidePiece()
    {
        // Escape sequences inside the literal part of an interpolated string still work.
        var tokens = LexTokens("\"line1\\n{x}line2\"");
        var piece = tokens.First(t => t.Type == TokenType.StringPiece);
        Assert.Equal("line1\n", piece.Lexeme);
    }

    [Fact]
    public void Interp_EmptyHoleThrows()
    {
        Assert.Throws<LexerException>(() => Lex("\"{  }\""));
    }

    [Fact]
    public void Interp_UnterminatedHoleThrows()
    {
        Assert.Throws<LexerException>(() => Lex("\"hello {name\""));
    }

    // ── Define / as / becomes keywords ───────────────────────────────────

    [Theory]
    [InlineData("Define", TokenType.Define)]
    [InlineData("as",     TokenType.As)]
    [InlineData("becomes",TokenType.Becomes)]
    public void ControlKeywords(string word, TokenType expected)
    {
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(expected, tokens[0].Type);
    }

    [Fact]
    public void DefineStatementTokenizes()
    {
        var tokens = LexTokens("Define total as 0.");
        Assert.Equal(5, tokens.Count);
        Assert.Equal(TokenType.Define,     tokens[0].Type);
        Assert.Equal(TokenType.Identifier, tokens[1].Type);
        Assert.Equal(TokenType.As,         tokens[2].Type);
        Assert.Equal(TokenType.Number,     tokens[3].Type);
        Assert.Equal(TokenType.Dot,        tokens[4].Type);
    }

    [Fact]
    public void BecomesStatementTokenizes()
    {
        var tokens = LexTokens("total becomes 1.");
        Assert.Equal(4, tokens.Count);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal(TokenType.Becomes,    tokens[1].Type);
        Assert.Equal(TokenType.Number,     tokens[2].Type);
        Assert.Equal(TokenType.Dot,        tokens[3].Type);
    }

    // ── Operator symbols ─────────────────────────────────────────────────

    [Theory]
    [InlineData("+",  TokenType.Plus)]
    [InlineData("-",  TokenType.Minus)]
    [InlineData("*",  TokenType.Star)]
    [InlineData("/",  TokenType.Slash)]
    [InlineData("(",  TokenType.LParen)]
    [InlineData(")",  TokenType.RParen)]
    [InlineData("=",  TokenType.Equal)]
    [InlineData(":",  TokenType.Colon)]
    [InlineData(",",  TokenType.Comma)]
    [InlineData("<",  TokenType.Lt)]
    [InlineData(">",  TokenType.Gt)]
    [InlineData("<=", TokenType.Lte)]
    [InlineData(">=", TokenType.Gte)]
    public void OperatorSymbols(string src, TokenType expected)
    {
        var tokens = LexTokens(src);
        Assert.Single(tokens);
        Assert.Equal(expected, tokens[0].Type);
    }

    [Fact]
    public void BinaryMinusRequiresSurroundingWhitespace()
    {
        // "x - y" → Identifier, Minus, Identifier
        var tokens = LexTokens("x - y");
        Assert.Equal(3, tokens.Count);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal(TokenType.Minus,      tokens[1].Type);
        Assert.Equal(TokenType.Identifier, tokens[2].Type);
    }

    [Fact]
    public void DashWithoutSpaceIsPartOfIdentifier()
    {
        // "a-b" → single identifier — unchanged from before, confirmed here
        var tokens = LexTokens("a-b");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
        Assert.Equal("a-b", tokens[0].Lexeme);
    }

    // ── Control flow keywords ─────────────────────────────────────────────

    [Theory]
    [InlineData("If",        TokenType.If)]
    [InlineData("Otherwise", TokenType.Otherwise)]
    [InlineData("Done",      TokenType.Done)]
    [InlineData("While",     TokenType.While)]
    [InlineData("Repeat",    TokenType.Repeat)]
    [InlineData("Until",     TokenType.Until)]
    [InlineData("Stop",      TokenType.Stop)]
    [InlineData("Skip",      TokenType.Skip)]
    public void ControlFlowKeywords(string word, TokenType expected)
    {
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(expected, tokens[0].Type);
    }

    [Fact]
    public void IfLowercaseIsKeyword()
    {
        // "if" (lowercase, as used in "Otherwise if") maps to TokenType.If via case-insensitive lookup
        var tokens = LexTokens("if");
        Assert.Single(tokens);
        Assert.Equal(TokenType.If, tokens[0].Type);
    }

    // ── Collection keywords ───────────────────────────────────────────────

    [Fact]
    public void SeriesKeyword()
    {
        var tokens = LexTokens("series");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Series, tokens[0].Type);
    }

    [Theory]
    [InlineData("first")]
    [InlineData("second")]
    [InlineData("third")]
    [InlineData("fourth")]
    [InlineData("fifth")]
    [InlineData("sixth")]
    [InlineData("seventh")]
    [InlineData("eighth")]
    [InlineData("ninth")]
    [InlineData("tenth")]
    [InlineData("last")]
    public void OrdinalWords_AreContextualIdentifiers(string word)
    {
        // Ordinals are no longer globally reserved — they lex as plain Identifier tokens.
        // Context (the accessor shape "the <ordinal> of <series>") decides their meaning.
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }

    [Theory]
    [InlineData("item",   TokenType.Item)]
    [InlineData("of",     TokenType.Of)]
    [InlineData("number", TokenType.NumberKw)]
    [InlineData("insert", TokenType.Insert)]
    [InlineData("into",   TokenType.Into)]
    [InlineData("to",     TokenType.To)]
    [InlineData("start",  TokenType.Start)]
    [InlineData("after",  TokenType.After)]
    [InlineData("remove", TokenType.Remove)]
    [InlineData("from",   TokenType.From)]
    public void SeriesOperationKeywords(string word, TokenType expected)
    {
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(expected, tokens[0].Type);
    }

    // ── Word-form comparison keywords ─────────────────────────────────────

    [Theory]
    [InlineData("is",      TokenType.Is)]
    [InlineData("not",     TokenType.Not)]
    [InlineData("greater", TokenType.Greater)]
    [InlineData("less",    TokenType.Less)]
    [InlineData("than",    TokenType.Than)]
    [InlineData("or",      TokenType.Or)]
    [InlineData("more",    TokenType.More)]
    public void WordComparisonKeywords(string word, TokenType expected)
    {
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(expected, tokens[0].Type);
    }

    // ── State keyword ─────────────────────────────────────────────────────

    [Fact]
    public void StateKeyword()
    {
        var tokens = LexTokens("State");
        Assert.Single(tokens);
        Assert.Equal(TokenType.State, tokens[0].Type);
    }

    [Theory]
    [InlineData("state",   TokenType.State)]
    [InlineData("State",   TokenType.State)]
    [InlineData("STATE",   TokenType.State)]
    [InlineData("define",  TokenType.Define)]
    [InlineData("Define",  TokenType.Define)]
    [InlineData("DEFINE",  TokenType.Define)]
    [InlineData("If",      TokenType.If)]
    [InlineData("IF",      TokenType.If)]
    [InlineData("Otherwise",  TokenType.Otherwise)]
    [InlineData("OTHERWISE",  TokenType.Otherwise)]
    [InlineData("done",    TokenType.Done)]
    [InlineData("DONE",    TokenType.Done)]
    public void KeywordsAreCaseInsensitive(string word, TokenType expected)
    {
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(expected, tokens[0].Type);
    }

    // ── Dot (statement terminator) ────────────────────────────────────────

    [Fact]
    public void DotToken()
    {
        var tokens = LexTokens(".");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Dot, tokens[0].Type);
    }

    [Fact]
    public void FullStatementTokenizes()
    {
        var tokens = LexTokens("State 5.");
        Assert.Equal(3, tokens.Count);
        Assert.Equal(TokenType.State,  tokens[0].Type);
        Assert.Equal(TokenType.Number, tokens[1].Type);
        Assert.Equal(TokenType.Dot,    tokens[2].Type);
    }

    // ── EOF ───────────────────────────────────────────────────────────────

    [Fact]
    public void EmptySourceYieldsOnlyEof()
    {
        var tokens = Lex("");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Eof, tokens[0].Type);
    }

    [Fact]
    public void WhitespaceOnlyYieldsOnlyEof()
    {
        var tokens = Lex("   \n\t  ");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Eof, tokens[0].Type);
    }

    // ── I/O keywords ──────────────────────────────────────────────────────────

    // ★ Given back on 2026-09-23 — each has a MANDATORY token after it, so `Parser.EffectiveType`
    // can recognize the shape without the lexer taking the word from every program. Four of these
    // had already cost a rename in this repository's own code.
    //
    // ⚠ This is the LEXER half of the guarantee: the word must arrive as an `Identifier`. What a
    // program can then DO with it is pinned in `FreedWordTests`, and both halves are needed —
    // a word can lex free and still be refused downstream, which is what happened to `output`.
    [Theory]
    [InlineData("read")]
    [InlineData("characters")]
    [InlineData("delivery")]
    [InlineData("entry")]
    [InlineData("key")]
    [InlineData("interrupt")]
    [InlineData("environment")]
    [InlineData("channel")]
    public void FreedWordsAreIdentifiers(string word)
    {
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }

    [Theory]
    [InlineData("line")]
    [InlineData("lines")]
    [InlineData("all")]
    [InlineData("input")]
    public void IOContextualWordsAreIdentifiers(string word)
    {
        // Contextual words parsed by lexeme inside read expressions — not reserved keywords.
        var tokens = LexTokens(word);
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }

    // ── I/O Slice 3: file keywords ────────────────────────────────────────────

    [Fact]
    public void FileIsKeyword()
    {
        var tokens = LexTokens("file");
        Assert.Single(tokens);
        Assert.Equal(TokenType.File, tokens[0].Type);
    }

    [Fact]
    public void WriteIsKeyword()
    {
        var tokens = LexTokens("write");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Write, tokens[0].Type);
    }

    [Fact]
    public void AppendIsKeyword()
    {
        var tokens = LexTokens("append");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Append, tokens[0].Type);
    }

    // ── I/O Slice 4: process execution keyword ────────────────────────────────

    // ── An escaped bracket inside an axiom ───────────────────────────────
    //
    // ★★ A backslash escapes the next character FOR COUNTING ONLY. The scanner counts bracket
    // pairs to find the end of an axiom, which is right for C — `argv[0]` is a subscript — and
    // wrong for `regex`, where `[` opens a character class and \[ is an everyday thing to write.
    //
    // ⚠ MEASURED before the rule changed: `[\[]` failed to lex at all ("unterminated foreign
    // source") and `[[^]]]` died on an unexpected `]`. Neither is exotic; both are ordinary
    // patterns.
    //
    // ⚠⚠ NOTHING IS UNESCAPED. The consumer receives exactly what was written — that is the
    // promise the brackets make, and it is why this is safe to do language-agnostically. Every
    // test below asserts on the TEXT, not just on whether it lexed.

    [Fact]
    public void AnEscapedCloseBracket_DoesNotEndAnAxiom()
    {
        var tokens = LexTokens(@"[a\]b]");
        Assert.Equal(TokenType.Axiom, tokens[0].Type);
        Assert.Equal(@"a\]b", tokens[0].Lexeme);       // both characters kept, verbatim
    }

    [Fact]
    public void AnEscapedOpenBracket_DoesNotDemandAClose()
    {
        var tokens = LexTokens(@"[a\[b]");
        Assert.Equal(TokenType.Axiom, tokens[0].Type);
        Assert.Equal(@"a\[b", tokens[0].Lexeme);
    }

    // ⚠ The case that keeps the rule honest: a backslash escapes a BACKSLASH, so the bracket
    // after it is NOT escaped and does close. C string literals are full of `\\`, and reading
    // `[strlen("a\\")]` as unterminated would break foreign source that works today.
    [Fact]
    public void AnEscapedBackslash_LeavesTheNextBracketCounting()
    {
        var tokens = LexTokens(@"[a\\]");
        Assert.Equal(TokenType.Axiom, tokens[0].Type);
        Assert.Equal(@"a\\", tokens[0].Lexeme);
    }

    // ★ Unchanged behavior, asserted so the change cannot quietly take it away: bracket PAIRS
    // still nest, which is what makes a C subscript survive.
    [Fact]
    public void UnescapedBracketsStillNest()
    {
        var tokens = LexTokens("[getenv(argv[0])]");
        Assert.Equal(TokenType.Axiom, tokens[0].Type);
        Assert.Equal("getenv(argv[0])", tokens[0].Lexeme);
    }

    // ⚠ A trailing backslash must not consume the terminator and walk off the end — the escape
    // branch is guarded on there being a next character, so this still reports unterminated
    // rather than crashing or hanging.
    [Fact]
    public void ATrailingBackslash_StillReportsUnterminated()
    {
        var ex = Assert.Throws<LexerException>(() => LexTokens(@"[abc\"));
        Assert.Contains("this '[' never closes: a ']' is missing", ex.Message);
    }

    [Fact]
    public void RunIsKeyword()
    {
        var tokens = LexTokens("run");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Run, tokens[0].Type);
    }

    // ⚠⚠ This test used to assert the OPPOSITE, and its inversion is the whole cost of
    // `the arguments`. 'arguments' was contextual, matched by lexeme inside a run expression, and
    // usable as a variable or a field. It is reserved now because `the arguments` has no tail to
    // promote it on — `the X` is already how a variable named X may be written, so the accessor
    // and an ordinary name would be one spelling in one position.
    [Fact]
    public void ArgumentsIsKeyword()
    {
        var tokens = LexTokens("arguments");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Arguments, tokens[0].Type);
    }

    [Fact]
    public void StreamIsKeyword()
    {
        var tokens = LexTokens("stream");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Stream, tokens[0].Type);
    }

    [Fact]
    public void InputIsIdentifier()
    {
        // 'input' is a contextual identifier — a pre-defined binding, not a reserved keyword.
        var tokens = LexTokens("input");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }

    [Fact]
    public void OpenIsKeyword()
    {
        var tokens = LexTokens("open");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Open, tokens[0].Type);
    }

    [Fact]
    public void ReadingIsIdentifier()
    {
        // 'reading' and 'writing' are contextual — not reserved keywords.
        var tokens = LexTokens("reading");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }

    [Fact]
    public void WritingIsIdentifier()
    {
        var tokens = LexTokens("writing");
        Assert.Single(tokens);
        Assert.Equal(TokenType.Identifier, tokens[0].Type);
    }
}
