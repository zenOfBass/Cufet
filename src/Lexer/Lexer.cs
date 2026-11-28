namespace Cufet.Lexer;

public sealed class Lexer
{
    private readonly string _source;
    private int _pos;
    private int _line;
    // Offset of the first character of the current line. Every '\n' that bumps _line moves this
    // to just past that newline, so a column is a subtraction rather than a rescan.
    private int _lineStart;

    // Where this text sits inside a LARGER file, when it is a fragment of one. Zero for a whole
    // file, which is every caller but one.
    private readonly int _lineOffset;
    private readonly int _columnOffset;

    // Comments read since the last token was produced, waiting for the one they lead.
    //
    // ★ A comment is not a token and never becomes one — see Comment.cs for why that is the whole
    // point. It sits here between being read and being handed to whatever comes next.
    private readonly List<Comment> _pending = [];

    // Quoted text that ran past the end of the line it began on: where it began, and the line its
    // closing quote was on.
    //
    // ⚠⚠ Allowed (GRAMMAR: "Both may run across lines"), and almost never meant: MEASURED
    // 2026-11-22, 2 of about 11,500 quoted texts in the repository's Cufet do it. A closing quote
    // left off pairs the text with the NEXT line's opening quote, and every quote after is out of
    // step — `State "Hello.` then `State "Bye".` was refused at line 2 for 'Bye' needing quote
    // marks, which it has. So a refusal next to run-on text points at the run-on text.
    private readonly List<(int Line, int Column, int EndLine, string Message)> _runOn = [];

    // How many holes are open, and where the OUTERMOST one opened. `"Hi {name".` leaves the hole
    // open, so the closing quote reads as the start of a text inside it, which then never closes or
    // runs on. What is missing is the `}`, so whatever goes wrong with that text is the hole's doing.
    private int _holeDepth;
    private (int Line, int Column) _hole;

    /// <summary>Hands over the comments read since the last token, and empties the buffer.</summary>
    private IReadOnlyList<Comment> TakePending()
    {
        if (_pending.Count == 0) return [];
        var taken = _pending.ToArray();
        _pending.Clear();
        return taken;
    }

    /// <summary>Gives the pending comments to the token at <paramref name="index"/>.</summary>
    /// <remarks>
    /// ⚠ The FIRST token of what was just read, because one read can produce several — an
    /// interpolated string is a whole sequence. The comment led the string, not its third piece.
    /// </remarks>
    private void AttachPending(List<Token> tokens, int index)
    {
        if (_pending.Count == 0 || index >= tokens.Count) return;
        tokens[index] = tokens[index] with { Leading = TakePending() };
    }

    public Lexer(string source) : this(source, 0, 0) { }

    /// <summary>Lexes a fragment held inside another file, reported where it actually sits.</summary>
    /// <remarks>
    /// ⭐⭐ A lexer always starts at line 1, and a fragment does not — so text lexed on its own
    /// reports positions in a file that does not exist. Cufet source held inside another Cufet
    /// file (`Define cufet <name> as [ … ].`) is exactly that case, and error quality is what this
    /// language is for: a message pointing at line 2 of nowhere is worse than none, because it
    /// reads like a real one.
    ///
    /// ★ The offsets are applied ONCE, to the finished tokens, rather than threaded through the
    /// twenty-odd places a token is built. That keeps the scanner unaware there is such a thing as
    /// a fragment, and there is no second place for the arithmetic to be got wrong.
    ///
    /// ⚠ The COLUMN offset applies to the first line only. Every later line begins at column 1 in
    /// the outer file just as it does in the fragment; only the opening line is pushed right by
    /// whatever preceded the fragment on it.
    /// </remarks>
    /// <param name="lineOffset">Lines above the fragment — its first line is 1 + this.</param>
    /// <param name="columnOffset">Characters before it on that line.</param>
    public Lexer(string source, int lineOffset, int columnOffset)
    {
        _source = source;
        _pos = 0;
        _line = 1;
        _lineStart = 0;
        _lineOffset = lineOffset;
        _columnOffset = columnOffset;
    }

    public IReadOnlyList<Token> Tokenize()
    {
        var tokens = new List<Token>();
        try
        {
            try
            {
                while (!AtEnd())
                {
                    SkipWhitespace();
                    if (AtEnd()) break;
                    int before = tokens.Count;
                    ReadOneToken(tokens);
                    AttachPending(tokens, before);
                }
            }
            // ★ A refusal on the line where run-on text ended is that text's doing: the word Cufet
            // stopped at sits just outside a quote that was meant to open, not close. ⚠ Only on
            // THAT line, so a text run across lines on purpose leaves a mistake further down alone.
            catch (LexerException ex) when (!ex.Detail.StartsWith(RunOnLead) && ex.Detail != HoleMessage
                                           && _runOn.FirstOrDefault(r => r.EndLine == ex.Line) is { Line: > 0 } runOn)
            {
                throw new LexerException(runOn.Line, runOn.Column, runOn.Message);
            }
            // ⚠ Comments after the last token still have a token to lead: this one. Nothing a
            // reader wrote is dropped for being at the end of the file.
            tokens.Add(new Token(TokenType.Eof, "", _line, ColumnAt(_pos)) { Leading = TakePending() });
        }
        // ⚠ A refusal carries a position too, and it is thrown rather than returned — so rebasing
        // only the tokens would leave the one message a reader is most likely to see pointing at
        // nowhere.
        catch (LexerException ex) when (IsFragment)
        {
            throw ex.At(ex.Line + _lineOffset, ex.Line == 1 ? ex.Column + _columnOffset : ex.Column);
        }

        if (!IsFragment) return tokens;
        var rebased = new List<Token>(tokens.Count);
        foreach (var token in tokens)
            rebased.Add(token with
            {
                Line   = token.Line + _lineOffset,
                Column = token.Line == 1 ? token.Column + _columnOffset : token.Column,
                // ⚠ A comment carries its own position and so needs the same rebasing. Skipping it
                // would put a fragment's comments in a file that does not exist — the exact bug
                // this rebasing exists to prevent, in the one place it would be easy to forget.
                Leading = [.. token.Leading.Select(c => c with
                {
                    Line   = c.Line + _lineOffset,
                    Column = c.Line == 1 ? c.Column + _columnOffset : c.Column,
                })],
            });
        return rebased;
    }

    private bool IsFragment => _lineOffset != 0 || _columnOffset != 0;

    private const string RunOnLead = "this text ";
    private const string RunOnMessage = "this text runs on past the end of its line. Is its closing quote mark missing?";
    private const string HoleMessage  = "this '{' never closes: a '}' is missing";

    /// <summary>
    /// Text that never closes, reported where the quote went missing: at the first text that ran
    /// past the end of its line, or, when none did, at this text's own opening quote.
    /// </summary>
    /// <remarks>
    /// ⚠ It used to be reported at the END OF THE FILE, as `unterminated string literal`: with the
    /// quotes out of step, `State "a.` followed by three good lines was refused at line 4.
    /// </remarks>
    private LexerException NeverCloses(int startLine, int startCol)
    {
        if (_runOn.Count > 0) return new LexerException(_runOn[0].Line, _runOn[0].Column, _runOn[0].Message);
        if (_holeDepth > 0) return new LexerException(_hole.Line, _hole.Column, HoleMessage);
        if (_line > startLine) return new LexerException(startLine, startCol, RunOnMessage);
        return new LexerException(startLine, startCol, "this text never ends. Is its closing quote mark missing?");
    }

    // 1-based column of the character at `offset`, which must sit on the current line.
    private int ColumnAt(int offset) => offset - _lineStart + 1;

    // Words that OPEN a statement but are deliberately left unreserved, so a program can still
    // use them as ordinary names. Only these may be written with a capital and still lex — see
    // the note in ReadWord for why that is free rather than a concession.
    private static readonly HashSet<string> CapitalisableStatementWords =
        new(StringComparer.OrdinalIgnoreCase) { "output", "seed", "make" };

    // Statement words that were RENAMED, with what to write instead. A renamed word is usually
    // free again in lowercase — `add` is an ordinary name since `Add … to` became `Insert … into`
    // — so its capitalised spelling reaches the lowercase rule below, which answered with the
    // truth ("must start with a lowercase letter") and nothing a writer of the old form could use.
    // Only the capitalised spelling is caught: that is the one that cannot be a name.
    private static readonly Dictionary<string, string> RenamedStatementWords = new(StringComparer.Ordinal)
    {
        ["Add"] = "'Add' is not a statement any more — it became 'Insert … into'. "
                + "Write 'Insert 4 into scores.' where you would have written 'Add 4 to scores.' before",
    };

    // Reads exactly one logical token from the current position and appends it (or its
    // sequence, in the case of an interpolated string) to `tokens`.
    private void ReadOneToken(List<Token> tokens)
    {
        char c = Peek();
        if (char.IsLetter(c))
            tokens.Add(ReadWord(tokens.Count > 0 ? tokens[^1] : null));
        else if (char.IsDigit(c))
            tokens.Add(ReadNumber());
        else if (c == '"')
            ReadString(tokens);
        // Tested BEFORE the symbol branch, which would otherwise take the first '<' as Lt.
        // Nothing is taken away by that precedence: '<' '<' is two comparisons in a row, which
        // no Cufet expression has.
        else if (c == '<' && Next() == '<')
            tokens.Add(ReadRawText());
        // '[' has no other job in Cufet — it is the last free delimiter, and it goes to the one
        // construct whose contents are not Cufet at all. Nothing here looks INSIDE the brackets.
        else if (c == '[')
            tokens.Add(ReadAxiomText());
        else if (c is '+' or '-' or '*' or '/' or '%' or '(' or ')' or '=' or '<' or '>' or ':' or ',' or '{' or '}' or '|')
            tokens.Add(ReadSymbol());
        else if (c == '\'')
            tokens.Add(ReadPossessive());
        else if (c == '.')
        {
            tokens.Add(new Token(TokenType.Dot, ".", _line, ColumnAt(_pos)));
            Advance();
        }
        else
            throw UnknownCharacter(ColumnAt(_pos), c);
    }

    // The words a statement can open with, for "Did you mean …?" when a line starts with a word
    // Cufet does not know. ⚠ A copy of what `Parser.ParseStatement` dispatches on, plus the words
    // that open a line inside a block; a word missing here only loses its suggestion.
    private static readonly string[] StatementWords =
    [
        "State", "Define", "Output", "Make", "Seed", "Run", "One", "If", "Otherwise", "Done", "Until",
        "Judge", "While", "Repeat", "Exit", "Stop", "Skip", "Item", "Insert", "Increment",
        "Decrement", "Remove", "For", "Bind", "Cast", "Return", "Bury", "Try", "Suppress", "In",
        "Write", "Append", "With", "Pull", "Cite", "Have", "Send", "Close", "Acknowledge", "Yield",
        "Get", "Set",
    ];

    /// <summary>
    /// Cufet's own word for a word other languages open a line with, or null.
    /// </summary>
    /// <remarks>
    /// ⚠ Play-tested: `Else` came up in the tutorial's lesson on choosing, and was told only that
    /// Cufet did not know it. Kept to the `else` family, which is what players met; ★ shared with
    /// the parser, which meets the lowercase spelling as a name.
    /// </remarks>
    public static string? CufetSays(string word) => word.ToLowerInvariant() switch
    {
        "else"                       => "Otherwise",
        "elif" or "elsif" or "elseif" => "Otherwise if",
        _                            => null,
    };

    /// <summary>
    /// What to say about a word with a capital that is no keyword, by where it stands.
    /// </summary>
    /// <remarks>
    /// ⚠⚠ The one message used to be `identifier 'X' must start with a lowercase letter`, for
    /// three different mistakes. Play-tested in the tutorial: `Stat "Hello".` (a misspelled first
    /// word) and `State Hello.` (words without quote marks) both got it, and neither reader had
    /// written an identifier. The token before the word is all the lexer knows, and it is enough
    /// to tell a line's first word, a name's place, and the rest apart.
    /// </remarks>
    private string CapitalWordMessage(string lexeme, Token? before)
    {
        string lowered = char.ToLowerInvariant(lexeme[0]) + lexeme[1..];
        bool leads = before is null || before.Type is TokenType.Dot or TokenType.Colon;

        // ★ `Hops becomes 2.` is a name being changed, wherever it stands; `Grace's size …` is one
        // when it leads the line. ⚠ Not after `State`, where `Grace's here!` is words with no quotes.
        if (BecomesAhead() || leads && !AtEnd() && Peek() == '\'' && Next() == 's')
            return $"names start with a lowercase letter: write '{lowered}'";

        if (leads)
        {
            // `Hops is 2.` / `Hops = 2.` — a name being changed with the word that asks. Only when
            // the line runs straight to its period: `Hops is 2, state "two".` is a forgotten `If`,
            // and `becomes` would be the wrong advice.
            if (AskingWordAhead() is { } asking)
                return $"names start with a lowercase letter, and '{asking}' "
                     + (asking == "is" ? "asks a question" : "compares")
                     + $", it doesn't change anything. To give it a new value, write '{lowered} becomes …'";
            if (CufetSays(lexeme) is { } own)
                return $"'{lexeme}' isn't a word Cufet knows to start a line with. Cufet says '{own}'.";
            // ★ One letter off and at least four letters long, or no suggestion at all. Two letters
            // off would answer `Say` with 'Set', and three-letter words one off do the same
            // (`Let` → 'Set') — a real keyword, and the wrong advice.
            string? near = lexeme.Length < 4 ? null
                : StatementWords.FirstOrDefault(w => OneLetterOff(lexeme.ToLowerInvariant(), w.ToLowerInvariant()));
            // ⚠ No full stop at the end: LexerException adds it (and leaves a `?` alone).
            return $"'{lexeme}' isn't a word Cufet knows to start a line with"
                 + (near is null ? "" : $". Did you mean '{near}'?");
        }

        if (before!.Type is TokenType.Define or TokenType.Article or TokenType.To)
            return $"names start with a lowercase letter: write '{lowered}'";

        return $"'{lexeme}' starts with a capital letter, so it can't be a name. If these are words "
             + $"to say, put them in quote marks. If it's a name, write '{lowered}'";
    }

    /// <summary>The next word is `becomes`, so what was just read is being changed.</summary>
    private bool BecomesAhead()
    {
        int at = _pos;
        while (at < _source.Length && char.IsWhiteSpace(_source[at])) at++;
        const string word = "becomes";
        return at > _pos
            && string.Compare(_source, at, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) == 0
            && (at + word.Length == _source.Length
                || !char.IsLetterOrDigit(_source[at + word.Length]) && _source[at + word.Length] != '-');
    }

    /// <summary>`is` or `=` next on this line, and nothing after it but a value and the line's
    /// period — no comma or colon, which would make it a question an `If` was meant to ask.</summary>
    private string? AskingWordAhead()
    {
        int at = _pos;
        while (at < _source.Length && _source[at] is ' ' or '\t') at++;
        if (at == _pos || at >= _source.Length) return null;
        string asking;
        if (_source[at] == '=') { asking = "="; at++; }
        else if (string.Compare(_source, at, "is", 0, 2, StringComparison.OrdinalIgnoreCase) == 0
                 && (at + 2 == _source.Length || !char.IsLetterOrDigit(_source[at + 2]) && _source[at + 2] != '-'))
        { asking = "is"; at += 2; }
        else return null;
        // To the line's period: a '.' at the end of the line or before a space, not one in `2.5`.
        for (; at < _source.Length && _source[at] != '\n'; at++)
        {
            char c = _source[at];
            if (c is ',' or ':') return null;
            if (c == '.' && (at + 1 == _source.Length || char.IsWhiteSpace(_source[at + 1]))) return asking;
        }
        return null;
    }

    /// <summary>
    /// Whether one insertion, deletion or change of a character turns `typed` into `word`. Both
    /// sides take the same character out at some place and compare what is left.
    /// </summary>
    private static bool OneLetterOff(string typed, string word)
    {
        if (typed == word) return false;
        static string Without(string text, int place) =>
            text[..Math.Min(place, text.Length)] + (place + 1 < text.Length ? text[(place + 1)..] : "");
        int longest = Math.Max(typed.Length, word.Length);
        for (int place = 0; place < longest; place++)
        {
            if (typed.Length == word.Length && Without(typed, place) == Without(word, place)) return true;
            if (typed.Length + 1 == word.Length && Without(word, place) == typed) return true;
            if (typed.Length == word.Length + 1 && Without(typed, place) == word) return true;
        }
        return false;
    }

    private Token ReadWord(Token? before)
    {
        int start = _pos;

        // Consume letters/digits and internal dashes.
        // A dash is only consumed when the next character is a letter or digit,
        // enforcing "internal" semantics from the grammar.
        while (!AtEnd())
        {
            char c = Peek();
            if (char.IsLetterOrDigit(c))
            {
                Advance();
            }
            else if (c == '-' && _pos + 1 < _source.Length && char.IsLetterOrDigit(_source[_pos + 1]))
            {
                Advance();
            }
            else
            {
                break;
            }
        }

        string lexeme     = _source[start.._pos];
        string normalized = lexeme.ToLowerInvariant();

        // Keywords are case-insensitive: match on the normalized form.
        TokenType type = normalized switch
        {
            "it"        => TokenType.It,
            "a"         => TokenType.Article,
            "an"        => TokenType.Article,
            "the"       => TokenType.Article,
            "state"     => TokenType.State,
            "define"    => TokenType.Define,
            "as"        => TokenType.As,
            "becomes"   => TokenType.Becomes,
            "if"        => TokenType.If,
            "otherwise" => TokenType.Otherwise,
            "when"      => TokenType.When,
            "judge"     => TokenType.Judge,
            "where"     => TokenType.Where,
            "done"      => TokenType.Done,
            "is"        => TokenType.Is,
            "not"       => TokenType.Not,
            "greater"   => TokenType.Greater,
            "less"      => TokenType.Less,
            "than"      => TokenType.Than,
            "or"        => TokenType.Or,
            "and"       => TokenType.And,
            "xor"       => TokenType.Xor,
            "more"      => TokenType.More,
            "while"     => TokenType.While,
            "repeat"    => TokenType.Repeat,
            "until"     => TokenType.Until,
            "stop"      => TokenType.Stop,
            "skip"      => TokenType.Skip,
            "series"    => TokenType.Series,
            "record"    => TokenType.Record,
            "with"      => TokenType.With,
            "like"      => TokenType.Like,
            "object"    => TokenType.Object,
            "interface" => TokenType.Interface,
            "shorthand" => TokenType.Shorthand,
            "new"       => TokenType.New,
            "one"       => TokenType.One,
            "for"       => TokenType.For,
            "each"      => TokenType.Each,
            "in"        => TokenType.In,
            // first/second/.../tenth/last are contextual identifiers, NOT globally reserved.
            // They are recognized as ordinal accessors only in the "the <ordinal> of <series>" shape.
            "item"      => TokenType.Item,
            "of"        => TokenType.Of,
            "number"    => TokenType.NumberKw,
            "increment" => TokenType.Increment,
            "decrement" => TokenType.Decrement,
            "insert"    => TokenType.Insert,
            "into"      => TokenType.Into,
            "to"        => TokenType.To,
            "start"     => TokenType.Start,
            "after"     => TokenType.After,
            "remove"    => TokenType.Remove,
            "from"      => TokenType.From,
            "bind"      => TokenType.Bind,
            "cast"      => TokenType.Cast,
            "given"     => TokenType.Given,
            "return"    => TokenType.Return,
            "void"      => TokenType.Void,
            "bury"      => TokenType.Bury,
            "unbury"    => TokenType.Unbury,
            "stash"     => TokenType.Stash,
            "on"        => TokenType.On,
            "function"  => TokenType.FunctionKw,
            "joined"    => TokenType.Joined,
            "converted" => TokenType.Converted,
            "range"     => TokenType.Range,
            "counting"  => TokenType.Counting,
            "by"        => TokenType.By,
            "permanently" => TokenType.Permanently,
            "shadow"      => TokenType.Shadow,
            "voidable"  => TokenType.Voidable,
            "but"       => TokenType.But,
            "map"       => TokenType.Map,
            "has"       => TokenType.Has,
            "position"   => TokenType.Position,
            "split"      => TokenType.Split,
            "contains"   => TokenType.Contains,
            "end"        => TokenType.End,
            "replace"    => TokenType.Replace,
            "uppercase"  => TokenType.Uppercase,
            "lowercase"  => TokenType.Lowercase,
            "trimmed"    => TokenType.Trimmed,
            "alphabetic" => TokenType.Alphabetic,
            "numeric"    => TokenType.Numeric,
            "whitespace" => TokenType.Whitespace,
            "shifted"    => TokenType.Shifted,
            "sorted"     => TokenType.Sorted,
            "reverse"    => TokenType.Reverse,
            // 'random' and 'randomly' are contextual — see Parser.EffectiveType. Their shapes
            // ('a random number/item/guess', 'randomly shuffled X') each have a mandatory next
            // word, which is what lets a variable of the same name still parse as a variable.
            // 'shuffled' and 'guess' are CONTEXTUAL — see Parser.IsWord. The standard library
            // does not get to take a name from every program that never pulls its book.
            // 'seed' is CONTEXTUAL too — see Parser.IsSeedStatement. It was the one piece of book
            // vocabulary held back, on the reasoning that 'Seed the chance with <n>.' is written
            // capitalised and an identifier must start lowercase. Capitalised contextual statement
            // words settled that (see CapitalisableStatementWords), so the word goes back to the
            // programs that never pull the book — `Define seed as 42.` is a natural thing to write
            // in exactly the code that would.
            "unto"       => TokenType.Unto,
            "get"        => TokenType.GetKw,
            "set"        => TokenType.SetKw,
            "making"     => TokenType.MakingKw,
            "unmaking"    => TokenType.UnmakingKw,
            "overloading" => TokenType.OverloadingKw,
            "failure"    => TokenType.Failure,
            "category"   => TokenType.Category,
            "try"        => TokenType.Try,
            "case"       => TokenType.Case,
            "pass"       => TokenType.Pass,
            "off"        => TokenType.Off,
            "exception"  => TokenType.Exception,
            "suppress"   => TokenType.Suppress,
            "file"       => TokenType.File,
            "write"      => TokenType.Write,
            "append"     => TokenType.Append,
            "run"        => TokenType.Run,
            "stream"     => TokenType.Stream,
            "open"       => TokenType.Open,
            // ★ `rabbit` is NOT reserved. It is a module's name, exactly like `math`,
            // `collections` and `chance` — none of which is a keyword either — and reserving it
            // was the last thing making the rabbit a privileged builtin rather than a module
            // that ships in the box. The parser recognises the NAME where it needs to.
            "have"       => TokenType.HaveKw,
            "task"       => TokenType.TaskKw,
            "send"       => TokenType.Send,
            "through"    => TokenType.Through,
            "close"      => TokenType.Close,
            "awaited"    => TokenType.Awaited,
            "pull"       => TokenType.Pull,
            // ★ `cite` opens the one statement that places a cufet axiom's declarations. It is
            // reserved rather than contextual because `Cite <name>.` is two words: there is no
            // mandatory token after the name to tell it apart from a variable of that name being
            // used as a statement, which is the line `book` and `books` stay on the other side of.
            "cite"       => TokenType.Cite,
            // ★ `book` and `books` are NOT reserved. They appear in exactly one spelling —
            // `Pull a book on <name>.` — and a word spent on a single construct is a name a
            // writer loses forever: `For each book in books` is a line this language should be
            // able to write. The parser recognises them positionally, where `on` follows.
            // 'matrix' is contextual — 'a matrix with …' in expression position (the 'with' is
            // mandatory, so it disambiguates) and by lexeme in type position.
            // 'at' is contextual — only in 'the item at (row, col) of <matrix>'.
            "catalogue"  => TokenType.CatalogueKw,
            "atlas"      => TokenType.AtlasKw,
            // 'rows' and 'columns' are contextual. They reach the ordinary named-access path
            // ('the rows of m'), and the TYPE of the target decides whether that means a
            // matrix's row count or a record's field — the same way 'the key of mapping'
            // already resolves. Reserving them would cost every program two of the names most
            // likely to be wanted for tabular data.
            // 'filled' is contextual — only in 'a matrix with R by C filled with V'.
            "directory"   => TokenType.DirectoryKw,
            "path"        => TokenType.PathKw,
            "exit"        => TokenType.Exit,
            "arguments"   => TokenType.Arguments,
            "acknowledge" => TokenType.AcknowledgeKw,
            "yield"       => TokenType.YieldKw,
            "true"        => TokenType.TrueKw,
            "false"       => TokenType.FalseKw,
            // ★ Twelve words were given back on 2026-09-23, by the rule `EffectiveType` already
            // stated: each has a MANDATORY token immediately after it, so a variable of the same
            // name is never ambiguous with the shape that wanted the word.
            //
            //   characters, delivery — 'from'    entry, key — 'for'   channel — 'of'
            //   interrupt                        — 'is'         environment          — 'variable'
            //   read                             — 'line'/'all'
            //
            // They are recognised in `Parser.EffectiveType` and by lexeme where a frame needs
            // them. `channel`, `entry`, `key` and `interrupt` had each already cost a rename in
            // this repository's own code — see the audit that found them.
            _           => TokenType.Identifier,
        };

        // A contextual statement word may also be written with a capital. Such a word is NOT
        // reserved — a program can still call a variable `output` — and this costs nothing to
        // allow, because the CAPITALISED spelling could never have been an identifier in the
        // first place: the rule immediately below already forbids it. Reserving the lowercase
        // form would take a name away from every program; permitting the capitalised one takes
        // none, and it lets a statement begin with a capital like every other statement.
        //
        // The lexeme is kept as it was typed. These are matched case-insensitively by the parser
        // where the statement's shape allows, so the capital is meaningful only in that position:
        // `Output` is not another way to spell a variable named `output`.
        if (type == TokenType.Identifier && !char.IsLower(lexeme[0])
            && CapitalisableStatementWords.Contains(normalized))
            return new Token(type, lexeme, _line, ColumnAt(start));

        // Identifiers must start with a lowercase letter — uppercase-initial is reserved
        // for keywords and produces a visible distinction between keywords and variables.
        if (type == TokenType.Identifier && RenamedStatementWords.TryGetValue(lexeme, out var renamed))
            throw new LexerException(_line, ColumnAt(start), renamed);
        if (type == TokenType.Identifier && !char.IsLower(lexeme[0]))
            throw new LexerException(_line, ColumnAt(start), CapitalWordMessage(lexeme, before));

        return new Token(type, lexeme, _line, ColumnAt(start));
    }

    private Token ReadSymbol()
    {
        int  start = _pos;
        int  col   = ColumnAt(start);
        char c     = Peek();
        Advance();
        switch (c)
        {
            case '+': return new Token(TokenType.Plus,   "+", _line, col);
            case '-': return new Token(TokenType.Minus,  "-", _line, col);
            case '*': return new Token(TokenType.Star,    "*", _line, col);
            case '/': return new Token(TokenType.Slash,  "/", _line, col);
            case '%': return new Token(TokenType.Percent, "%", _line, col);
            case '(': return new Token(TokenType.LParen, "(", _line, col);
            case ')': return new Token(TokenType.RParen, ")", _line, col);
            case '=': return new Token(TokenType.Equal, "=", _line, col);
            case ':': return new Token(TokenType.Colon,  ":", _line, col);
            case ',': return new Token(TokenType.Comma,  ",", _line, col);
            case '{': return new Token(TokenType.LBrace, "{", _line, col);
            case '}': return new Token(TokenType.RBrace, "}", _line, col);
            case '|': return new Token(TokenType.Pipe,   "|", _line, col);
            case '<':
                if (!AtEnd() && Peek() == '=') { Advance(); return new Token(TokenType.Lte, "<=", _line, col); }
                return new Token(TokenType.Lt, "<", _line, col);
            case '>':
                if (!AtEnd() && Peek() == '=') { Advance(); return new Token(TokenType.Gte, ">=", _line, col); }
                return new Token(TokenType.Gt, ">", _line, col);
            default:
                throw new InvalidOperationException($"ReadSymbol called on non-symbol '{c}'");
        }
    }

    /// <summary>
    /// A character no token starts with. Inside a hole whose text ends before any `}`, the hole was
    /// left open — `"Hi {name!".` — and the character was meant to be text.
    /// </summary>
    private LexerException UnknownCharacter(int column, char c)
    {
        if (_holeDepth > 0)
        {
            int end = _source.IndexOfAny(['}', '"', '\n'], _pos);
            if (end < 0 || _source[end] != '}') return new LexerException(_hole.Line, _hole.Column, HoleMessage);
        }
        return new LexerException(_line, column, c);
    }

    private Token ReadPossessive()
    {
        int col = ColumnAt(_pos);
        Advance(); // consume '\''
        if (!AtEnd() && Peek() == 's')
        {
            Advance(); // consume 's'
            return new Token(TokenType.Possessive, "'s", _line, col);
        }
        throw UnknownCharacter(col, '\'');
    }

    // Bit-pattern literals: 0x hex, 0b binary, 0o octal. There is deliberately no bare-0 octal
    // (C's footgun, where 0755 silently means 493). Prefixes and hex digits are case-insensitive,
    // matching keywords.
    //
    // '_' groups digits and is dropped. It is allowed ONLY here, never in decimal: grouping in
    // these bases is structural — nibbles, bytes, permission triples — while in decimal it is
    // cosmetic and in a fraction it marks nothing at all.
    //
    // The WIDTH is the digit count times the bits each digit carries, so 0x0F is 8 bits and 0xF
    // is 4. Leading zeros are therefore significant, which is genuinely unlike C, Java, Rust, Go
    // and Python, where 0x0F and 0xF are the same value and width comes from the declared type.
    // It is what lets `not` be obvious: `not 0xFF` is 0x00, with no negative numbers in sight.
    private static int BitsPerDigit(char prefix) => char.ToLowerInvariant(prefix) switch
    {
        'x' => 4,
        'o' => 3,
        'b' => 1,
        _   => throw new InvalidOperationException($"BitsPerDigit called on non-prefix '{prefix}'"),
    };

    private static bool IsDigitOfBase(char c, char prefix) => char.ToLowerInvariant(prefix) switch
    {
        'x' => Uri.IsHexDigit(c),
        'o' => c is >= '0' and <= '7',
        'b' => c is '0' or '1',
        _   => false,
    };

    private static string BaseName(char prefix) => char.ToLowerInvariant(prefix) switch
    {
        'x' => "hex", 'o' => "octal", 'b' => "binary", _ => "unknown",
    };

    private Token ReadBits()
    {
        int startLine = _line;
        int startCol  = ColumnAt(_pos);
        Advance();                      // consume '0'
        char prefix = Peek();
        Advance();                      // consume the base prefix

        var digits = new System.Text.StringBuilder();
        while (!AtEnd())
        {
            char c = Peek();
            if (c == '_')
            {
                // A separator has to sit between digits; a leading, trailing or doubled one is
                // a typo, and silently accepting it would let 0xFF__ and 0xFF look different
                // while meaning the same thing.
                if (digits.Length == 0 || _pos + 1 >= _source.Length || !IsDigitOfBase(_source[_pos + 1], prefix))
                    throw new LexerException(startLine, startCol,
                        $"'_' must sit between digits in a 0{prefix} literal");
                Advance();
                continue;
            }
            if (!IsDigitOfBase(c, prefix)) break;
            digits.Append(c);
            Advance();
        }

        if (digits.Length == 0)
            throw new LexerException(startLine, startCol,
                $"'0{prefix}' needs at least one {BaseName(prefix)} digit after it");

        // A letter or digit still sitting here is a digit of the wrong base — 0b12, 0xG1 — and
        // saying which base it was written in is far more use than "unexpected character".
        if (!AtEnd() && char.IsLetterOrDigit(Peek()))
            throw new LexerException(startLine, startCol,
                $"'{Peek()}' is not a {BaseName(prefix)} digit");

        int width = digits.Length * BitsPerDigit(prefix);
        if (width > 64)
            throw new LexerException(startLine, startCol,
                $"this literal is {width} bits wide, and bits values hold at most 64 — " +
                $"64 bits covers every C flag set and address, so anything wider belongs in a " +
                $"library reached through the foreign function interface");

        return new Token(TokenType.Bits, $"0{char.ToLowerInvariant(prefix)}{digits}", startLine, startCol);
    }

    private Token ReadNumber()
    {
        // 0x / 0b / 0o open a bit pattern rather than a quantity. Any other digit after a
        // leading 0 stays decimal — 0755 is seven hundred and fifty-five.
        if (Peek() == '0' && _pos + 1 < _source.Length
            && char.ToLowerInvariant(_source[_pos + 1]) is 'x' or 'b' or 'o')
            return ReadBits();

        int start = _pos;
        while (!AtEnd() && char.IsDigit(Peek()))
            Advance();
        // A '.' is a decimal point only when the very next character is a digit.
        // Otherwise the number ends here and the dot becomes a statement terminator.
        if (!AtEnd() && Peek() == '.' && _pos + 1 < _source.Length && char.IsDigit(_source[_pos + 1]))
        {
            Advance(); // consume '.'
            while (!AtEnd() && char.IsDigit(Peek()))
                Advance();
        }
        // An exponent, `6.022e23` or `1E-9`, likewise only when a digit follows the `e` or its
        // sign — otherwise the number ends here and the `e` is left to be a word.
        if (!AtEnd() && Peek() is 'e' or 'E')
        {
            int digit = _pos + 1 < _source.Length && _source[_pos + 1] is '+' or '-' ? _pos + 2 : _pos + 1;
            if (digit < _source.Length && char.IsDigit(_source[digit]))
            {
                _pos = digit;
                while (!AtEnd() && char.IsDigit(Peek()))
                    Advance();
            }
        }
        var text = _source[start.._pos];
        // Too many places ROUNDS, as a number does; too large is refused here, where the literal
        // can be pointed at, rather than wherever the parser happens to turn it into a value.
        if (!decimal.TryParse(text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out _))
            throw new LexerException(_line, ColumnAt(start),
                $"{text} is larger than a number can hold — the largest is " +
                $"79228162514264337593543950335, about 7.9e28");
        return new Token(TokenType.Number, text, _line, ColumnAt(start));
    }

    // Scans a string literal starting at the current '"'. For plain strings (no bare
    // '{') appends a single String token. For interpolated strings, appends the
    // sequence: InterpolOpen, (StringPiece | InterpolHoleOpen … InterpolHoleClose)*,
    // InterpolClose — allowing the parser to build the join-chain.
    private void ReadString(List<Token> tokens)
    {
        // A string literal may run across newlines, so its own position is captured at the
        // opening quote. The tokens emitted mid-scan (pieces, hole braces) each report where the
        // scan stands at the moment they are emitted, which is the position _line already names.
        int startLine = _line;
        int startCol  = ColumnAt(_pos);
        Advance(); // consume opening '"'
        var sb      = new System.Text.StringBuilder();
        bool isInterp = false;
        var  pieces   = new List<Token>(); // buffer used only when interpolation is found

        while (true)
        {
            if (AtEnd())
                throw NeverCloses(startLine, startCol);
            char c = Peek();

            // ── Closing quote ───────────────────────────────────────────────
            if (c == '"')
            {
                if (_line > startLine)
                    _runOn.Add(_holeDepth > 0 ? (_hole.Line, _hole.Column, _line, HoleMessage)
                                              : (startLine, startCol, _line, RunOnMessage));
                Advance();
                break;
            }

            // ── Escape sequence ─────────────────────────────────────────────
            if (c == '\\')
            {
                Advance();
                if (AtEnd())
                    throw NeverCloses(startLine, startCol);
                char esc = Peek();
                Advance();
                // \{ and \} produce a literal brace — they are NOT interpolation markers.
                sb.Append(esc switch
                {
                    'n'  => '\n',
                    't'  => '\t',
                    'r'  => '\r',
                    '\\' => '\\',
                    '"'  => '"',
                    '{'  => '{',
                    '}'  => '}',
                    _    => throw new LexerException(_line, ColumnAt(_pos - 1), $"unrecognized escape sequence '\\{esc}'")
                });
                continue;
            }

            // ── Interpolation hole ──────────────────────────────────────────
            if (c == '{')
            {
                isInterp = true;
                if (sb.Length > 0)
                {
                    pieces.Add(new Token(TokenType.StringPiece, sb.ToString(), _line, ColumnAt(_pos)));
                    sb.Clear();
                }
                if (_holeDepth == 0) _hole = (_line, ColumnAt(_pos));
                _holeDepth++;
                Advance(); // consume '{'
                pieces.Add(new Token(TokenType.InterpolHoleOpen, "{", _line, ColumnAt(_pos - 1)));

                SkipWhitespace();
                if (AtEnd() || Peek() == '}')
                    throw new LexerException(_line, ColumnAt(_pos), "there is nothing between the braces: write a value there");

                // Lex expression tokens with brace-depth tracking.
                // Nested '{' (object literals etc.) increase depth; matching '}' decreases.
                int depth = 1;
                while (depth > 0)
                {
                    if (AtEnd())
                        throw NeverCloses(startLine, startCol);
                    SkipWhitespace();
                    if (AtEnd())
                        throw NeverCloses(startLine, startCol);
                    char ec = Peek();

                    if (ec == '{')
                    {
                        depth++;
                        Advance();
                        pieces.Add(new Token(TokenType.LBrace, "{", _line, ColumnAt(_pos - 1)));
                    }
                    else if (ec == '}')
                    {
                        depth--;
                        if (depth == 0)
                        {
                            Advance();
                            pieces.Add(new Token(TokenType.InterpolHoleClose, "}", _line, ColumnAt(_pos - 1)));
                        }
                        else
                        {
                            Advance();
                            pieces.Add(new Token(TokenType.RBrace, "}", _line, ColumnAt(_pos - 1)));
                        }
                    }
                    else
                    {
                        // All other tokens (words, numbers, symbols, nested strings) —
                        // nested ReadString calls handle their own interpolation recursively.
                        ReadOneToken(pieces);
                    }
                }
                _holeDepth--;
                continue;
            }

            // ── Ordinary character ───────────────────────────────────────────
            // A line break inside a literal is ONE '\n', whatever the file is stored as — see
            // the note on NewlineInLiteral.
            if (NewlineInLiteral()) { sb.Append('\n'); continue; }
            Advance();
            sb.Append(c);
        }

        if (!isInterp)
        {
            tokens.Add(new Token(TokenType.String, sb.ToString(), startLine, startCol)
                { LinesSpanned = _line - startLine, EndColumn = _line > startLine ? ColumnAt(_pos - 1) : 0 });
        }
        else
        {
            if (sb.Length > 0)
                pieces.Add(new Token(TokenType.StringPiece, sb.ToString(), _line, ColumnAt(_pos)));
            tokens.Add(new Token(TokenType.InterpolOpen, "", startLine, startCol));
            tokens.AddRange(pieces);
            tokens.Add(new Token(TokenType.InterpolClose, "", _line, ColumnAt(_pos)));
        }
    }

    // Verbatim text: <<...>>. NOTHING inside is interpreted — no escape sequences, no
    // interpolation holes — so the delimiters are the only structure a reader has to see.
    //
    // That totality is the whole point, and it is why the form gets its own delimiters rather
    // than a modifier word on the quoted form. `"` and `{` are the two characters a quoted
    // literal cannot hold plainly, and they are precisely the two that JSON, regular
    // expressions, Windows paths and Cufet samples inside documentation are made of. A form
    // that suppressed only one of them would still need an escape for the other, and an
    // escape is the thing being escaped from.
    //
    // The cost, stated plainly: no interpolation here. `<<C:\Users\>> joined to name` builds
    // what a hole would have built, and joining already chains.
    //
    // NESTING is depth-counted over '<<' and '>>', exactly as block comments count '/*' and
    // '*/', and for the same reason — so that wrapping text that already contains the
    // delimiters works. Inner pairs are kept in the text; only the matching outer '>>' closes.
    //
    // The one thing this cannot spell is text ENDING in '>', since '>>>' closes at the first
    // two. Write that one with the quoted form. Every verbatim syntax has such a corner; this
    // one is cheap to state and cheap to sidestep.
    //
    // The token is an ordinary String. A verbatim literal is a spelling, not a type: once
    // lexed, nothing downstream can tell — or needs to tell — which form produced the text.
    private Token ReadRawText()
    {
        // Like a quoted literal, this may run across newlines, so its position is the opener's.
        int startLine = _line;
        int startCol  = ColumnAt(_pos);
        Advance(); // consume first '<'
        Advance(); // consume second '<'
        var sb = new System.Text.StringBuilder();
        int depth = 1;

        while (true)
        {
            if (AtEnd())
                throw new LexerException(startLine, startCol,
                    "this '<<' never closes: a '>>' is missing");
            char c = Peek();

            if (c == '<' && Next() == '<')
            {
                depth++;
                Advance();
                Advance();
                sb.Append("<<");
            }
            else if (c == '>' && Next() == '>')
            {
                Advance();
                Advance();
                if (--depth == 0) break;
                sb.Append(">>");
            }
            else
            {
                if (NewlineInLiteral()) { sb.Append('\n'); continue; }
                Advance();
                sb.Append(c);
            }
        }

        return new Token(TokenType.String, sb.ToString(), startLine, startCol)
            { LinesSpanned = _line - startLine, EndColumn = _line > startLine ? ColumnAt(_pos - 1) : 0 };
    }

    // `[ ... ]` — foreign source, kept exactly as written.
    //
    // ★ Bracket PAIRS nest and survive, which is what makes `[getenv(argv[0])]` lex at all: C's
    // commonest use of a bracket is a subscript, so a scanner that stopped at the first ']' would
    // be unusable for the language this delimiter exists to carry. Same depth counting as
    // ReadRawText, and for the same reason.
    //
    // ⚠ A BACKSLASH escapes the next character FOR COUNTING ONLY — `\[` and `\]` do not open or
    // close — and the text is still handed on byte for byte, because nothing is unescaped here.
    // That distinction is the whole reason this is safe: a consumer receives exactly what was
    // written, and only the search for the closing bracket changed.
    //
    // ★ It is language-AGNOSTIC, which is what makes it allowed. An earlier version of this
    // comment said understanding escapes "would mean knowing which foreign language this is" —
    // true of quotes and comments, false of a backslash, which every language this delimiter is
    // likely to carry escapes with. So the scanner stays context-free and the tag stays the only
    // thing that names the consumer.
    //
    // ⚠ It was added for `regex`, where `[` is a character class rather than a subscript and
    // `\[` is an everyday thing to write. MEASURED before changing it: NO axiom in examples/,
    // tools/ or the prelude contains an escaped bracket, and `"\\["` in C is still
    // backslash-escapes-backslash followed by a bare `[`, which counts exactly as it did before.
    //
    // ⚠ An unbalanced bracket inside a foreign STRING literal (`[printf("]")]`) still closes the
    // axiom early — that one does need to know the language, and still is not done.
    private Token ReadAxiomText()
    {
        // Foreign source is normally multi-line, so the position reported is the opener's.
        int startLine = _line;
        int startCol  = ColumnAt(_pos);
        Advance(); // consume '['
        var sb = new System.Text.StringBuilder();
        int depth = 1;

        while (true)
        {
            if (AtEnd())
                throw new LexerException(startLine, startCol,
                    "this '[' never closes: a ']' is missing");
            char c = Peek();

            // Counting only: both characters are appended exactly as written.
            if (c == '\\' && Next() != '\0')
            {
                Advance();
                sb.Append('\\');
                if (NewlineInLiteral()) { sb.Append('\n'); continue; }
                sb.Append(Peek());
                Advance();
            }
            else if (c == '[')
            {
                depth++;
                Advance();
                sb.Append('[');
            }
            else if (c == ']')
            {
                Advance();
                if (--depth == 0) break;
                sb.Append(']');
            }
            else
            {
                if (NewlineInLiteral()) { sb.Append('\n'); continue; }
                Advance();
                sb.Append(c);
            }
        }

        return new Token(TokenType.Axiom, sb.ToString(), startLine, startCol)
            { LinesSpanned = _line - startLine, EndColumn = _line > startLine ? ColumnAt(_pos - 1) : 0 };
    }

    // A line break inside a text literal, consumed and counted. Returns false if the position is
    // not one, having consumed nothing.
    //
    // ★ A break is ONE '\n' in the value regardless of how the file stores it, so a CRLF source
    // does not silently put a '\r' into the text. This is a LANGUAGE RULE, not a convenience:
    // without it the same program means different things depending on how git checked it out —
    // `the length of` differs, a comparison against "a\nb" fails — and a language that already
    // makes "a character is a Unicode code point" a rule on both backends cannot leave this to
    // the working tree. It matters most for verbatim text, where a multi-line literal is the
    // normal way to write one and there is no escape to reach for instead.
    //
    // Lone CR is left alone: it is not a line break on any platform Cufet targets, so a program
    // that has one meant a carriage return and gets one.
    private bool NewlineInLiteral()
    {
        if (Peek() == '\r' && Next() == '\n') Advance();   // fall through to the '\n'
        else if (Peek() != '\n') return false;

        _line++;
        Advance();
        _lineStart = _pos;
        return true;
    }

    private void SkipWhitespace()
    {
        while (!AtEnd())
        {
            char c = Peek();
            if (c == '\n') { _line++; _lineStart = _pos + 1; Advance(); }
            else if (char.IsWhiteSpace(c)) Advance();
            else if (c == '/' && Next() == '/') ReadLineComment();
            else if (c == '/' && Next() == '*') ReadBlockComment();
            else break;
        }
    }

    // Consumes a // comment: everything to the end of the line.
    //
    // The newline itself is deliberately LEFT for SkipWhitespace to consume, so that _line is
    // incremented in exactly one place. A comment on the last line of a file simply ends at EOF.
    //
    // There is no ambiguity with division. '/' is a single-character token with no lookahead of
    // its own, so a source '//' could only ever have parsed as division by a unary slash, which
    // is not an expression Cufet has. Nothing valid is being taken away.
    private void ReadLineComment()
    {
        int line = _line, column = ColumnAt(_pos);
        Advance(); // consume the first '/'
        Advance(); // consume the second

        // A THIRD slash documents; a FOURTH takes it back. `////////` is a divider somebody drew,
        // and a divider quietly becoming public documentation is the one way this marker misfires —
        // so four or more is an ordinary comment, as it is in C# and Rust.
        bool doc = Peek() == '/' && Next() != '/';
        if (doc) Advance();

        int from = _pos;
        while (!AtEnd() && Peek() != '\n') Advance();
        _pending.Add(new Comment(doc ? CommentKind.DocLine : CommentKind.Line,
                                 _source[from.._pos], line, column));
    }

    // Consumes a /* ... */ comment.
    //
    // NESTING: an inner '/*' opens a nested comment, and the outer one ends only at the '*/'
    // that closes it. This is what makes "comment out this whole block while I test something"
    // work when the block already contains comments — the most common editing operation there
    // is, and the one C's non-nesting comments famously break. Rust, Swift and D spell their
    // block comments exactly this way AND nest them, so this is the familiar surface with the
    // better semantics, not a departure from it.
    //
    // It costs a depth counter, not a grammar rule: comments are scanned here in the lexer, so
    // counting is just an integer in a loop that already carries state.
    //
    // Unterminated (depth never returns to zero before EOF) is a lexer error naming the line
    // the OUTERMOST comment opened on — that is the one the author has to go find.
    private void ReadBlockComment()
    {
        int startLine = _line;
        int startCol  = ColumnAt(_pos);
        int depth = 1;
        Advance(); // consume '/'
        Advance(); // consume '*'

        // ⚠ `/**/` IS AN EMPTY ORDINARY COMMENT, not a doc comment nobody closed. One character of
        // lookahead past the second star is the whole difference, and getting it wrong turns a
        // harmless empty comment into an unterminated-comment error at the end of the file.
        bool doc = Peek() == '*' && Next() != '/';
        if (doc) Advance();

        int from = _pos;
        while (true)
        {
            if (AtEnd())
                throw new LexerException(startLine, startCol, "this '/*' never closes: a '*/' is missing");
            char c = Peek();
            if (c == '\n') { _line++; _lineStart = _pos + 1; Advance(); }
            else if (c == '/' && Next() == '*')
            {
                depth++;
                Advance(); // consume '/'
                Advance(); // consume '*'
            }
            else if (c == '*' && Next() == '/')
            {
                Advance(); // consume '*'
                Advance(); // consume '/'
                // ⚠ Two back from here, so the closing marker is not part of the inside. A nested
                // comment's markers ARE kept: the text is what was written between the outermost
                // pair, and an inner opener is something its author typed on purpose.
                if (--depth == 0)
                {
                    string inside = _source[from..(_pos - 2)];
                    _pending.Add(new Comment(doc ? CommentKind.DocBlock : CommentKind.Block,
                                             doc ? StripContinuationStars(inside) : inside,
                                             startLine, startCol));
                    return;
                }
            }
            else Advance();
        }
    }

    // The leading '*' the Javadoc habit puts down the left edge of a `/** … */`, removed.
    //
    // ⚠⚠ THIS IS NOT PRETTIFYING, and it is the one place the lexer touches a comment's inside. A
    // doc comment's content is MARKDOWN, where `  * more text` is a BULLET LIST ITEM — so keeping
    // the star would not preserve what the author wrote, it would silently render their paragraph
    // as a list. People arriving from Java or C# type that column from muscle memory and the
    // failure is invisible in the source.
    //
    // ★ Whitespace, ONE star, and at most one space after it. Everything past that survives, so
    // indentation the author meant — a nested list, an indented code block — is still theirs. The
    // indentation BEFORE the star goes with it: keeping it would push a deeply indented comment's
    // text past four columns and turn the whole doc into a code block.
    //
    // ⚠ The first line is never touched: it sits after the opener, where no star is written.
    // Ordinary block comments never reach here at all.
    private static string StripContinuationStars(string inside)
    {
        var lines = inside.Split('\n');
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i];
            int at = 0;
            while (at < line.Length && (line[at] == ' ' || line[at] == '\t')) at++;
            if (at >= line.Length || line[at] != '*') continue;

            int rest = at + 1;
            if (rest < line.Length && line[rest] == ' ') rest++;
            lines[i] = line[rest..];
        }
        return string.Join('\n', lines);
    }

    private char Peek() => _source[_pos];

    // One character of lookahead, '\0' past the end. Both comment forms are two characters, so
    // every one of their checks needs this; returning a sentinel rather than making each caller
    // bounds-check keeps those conditions readable.
    private char Next() => _pos + 1 < _source.Length ? _source[_pos + 1] : '\0';

    private void Advance() => _pos++;
    private bool AtEnd() => _pos >= _source.Length;
}
