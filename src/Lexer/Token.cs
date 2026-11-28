namespace Cufet.Lexer;

// Line is 1-based; Column is the 1-based character offset of the token's FIRST character within
// its line. A token that spans lines (a multi-line string literal) reports where it opened.
public sealed record Token(TokenType Type, string Lexeme, int Line, int Column)
{
    /// <summary>Comments written before this token, in source order; empty for almost every one.</summary>
    /// <remarks>
    /// ★★ An `init` property with a default rather than a fifth positional parameter, so that the
    /// thirty-odd places that build a token — and every test that compares one — go on saying what
    /// they said. `with { Line = … }` carries it along, which is what the fragment rebasing needs.
    /// </remarks>
    public IReadOnlyList<Comment> Leading { get; init; } = [];

    public bool IsNoise => Type == TokenType.Article;

    /// <summary>How many line breaks the token runs across. Only a text or an axiom can, and those
    /// set it. ⚠ A COUNT, not an end line, so `with { Line = … }` moves the end along with the start.</summary>
    public int LinesSpanned { get; init; }

    /// <summary>The column of the token's last character, when it runs across lines.</summary>
    public int EndColumn { get; init; }

    /// <summary>The line the token's last character is on.</summary>
    public int EndLine => Line + LinesSpanned;

    /// <summary>Where a message about what comes AFTER this token should point: its start, unless
    /// it ran across lines, and then its last character — `State "one⏎two"` is missing its period
    /// on line 2, not line 1.</summary>
    public (int Line, int Column) LastPlace => LinesSpanned > 0 ? (EndLine, EndColumn) : (Line, Column);

    public override string ToString() => $"[{Type} \"{Lexeme}\" L{Line}:{Column}]";
}
