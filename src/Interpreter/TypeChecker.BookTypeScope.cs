using System.Collections;
using System.Runtime.CompilerServices;

namespace Cufet.Interpreter;

/// <summary>A book's type, written anywhere, means the type only inside that book's pull.</summary>
/// <remarks>
/// ★ Found 2026-12-03, writing the reference pages. A type a book introduces (`matrix`, `chase` and
/// `set` from `collections`; `step` and `pin` from `blueprints`) was refused only where a value was
/// BUILT outside the pull. Written as a type, nothing asked: `the matrix m` as a parameter, a `matrix`
/// field, `a series of step`, `a map from text to chase` all checked clean with no pull anywhere.
///
/// ★★ Lexical, and so asked of the program AS WRITTEN, after checking. Signatures and fields are
/// resolved by flat passes with no blocks in them, which is why the type resolver cannot answer this:
/// it cannot tell the bundled `collections` book's own `transpose given (the matrix m)` from a
/// writer's. The walk here sees only what the writer wrote, the prelude being spliced in later, and
/// knows which `Pull` it is inside. The first written type outside its book's pull is refused, at the
/// line of the statement it was met in.
/// </remarks>
public sealed partial class TypeChecker
{
    /// <summary>The book a written type belongs to, or null for a type every program has.</summary>
    /// <remarks>A name the program declares itself, an object, an interface or a shorthand, is its own.</remarks>
    private static string? BookOfWrittenType(CufetType type, HashSet<string> declared) => type switch
    {
        MatrixType or ChaseType or SetType => "collections",
        ObjectType { PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0,
                     EmbeddedTypeName: null, ConformedInterfaces.Count: 0 } shell
            when !declared.Contains(shell.Name)
            => BookIntroducing(shell.Name.ToLowerInvariant()),
        _ => null,
    };

    private static string WrittenTypeName(CufetType type) => type switch
    {
        MatrixType => "matrix",
        ChaseType  => "chase",
        SetType    => "set",
        ObjectType shell => shell.Name.ToLowerInvariant(),
        _ => FormatType(type),
    };

    /// <summary>Refuses the first book type written outside its book's pull.</summary>
    private void RefuseBookTypesOutsideTheirPull(IReadOnlyList<IStatement> written)
    {
        if (TreatProgramAsPrelude || _instantiationDepth > 0) return;
        var declared = new HashSet<string>(StringComparer.Ordinal);
        foreach (var statement in AstSearch.EveryStatement(written))
            if (statement switch
                {
                    ObjectDefinition o => o.Name, InterfaceDefinition i => i.Name, ShorthandDefinition d => d.Name,
                    _ => null,
                } is { } name)
                declared.Add(name);
        (int Line, int Column) current = (0, 0);
        WalkForBookTypes(written, ImmutableBooks.Empty, declared, ref current);
    }

    private sealed class ImmutableBooks
    {
        public static readonly ImmutableBooks Empty = new([]);
        private readonly HashSet<string> _names;
        private ImmutableBooks(HashSet<string> names) => _names = names;
        public bool Has(string book) => _names.Contains(book);
        public ImmutableBooks With(IEnumerable<string> books)
        {
            var more = new HashSet<string>(_names, StringComparer.OrdinalIgnoreCase);
            foreach (var b in books) more.Add(b);
            return new ImmutableBooks(more);
        }
    }

    /// <remarks>
    /// The same walk AstRebuilder makes, read-only: a node's constructor parameters in order, every
    /// list and tuple, and every written type and the types inside it (an object type only for its
    /// filling). `current` is where the node most recently entered that has a line is, in that order,
    /// and is not restored on the way out; the checker written in Cufet keeps the same, by the kinds
    /// its `line-places` lists, which are exactly the nodes here with a `Line`.
    /// </remarks>
    private void WalkForBookTypes(object? node, ImmutableBooks pulled, HashSet<string> declared, ref (int Line, int Column) current)
    {
        switch (node)
        {
            case null or string or Enum:
                return;

            case CufetType type:
                if (BookOfWrittenType(type, declared) is { } book && !pulled.Has(book))
                    throw TypeError(
                        $"'{WrittenTypeName(type)}' is a type, and this program has not pulled it",
                        $"The '{book}' book introduces it, and the name means the type only inside that pull",
                        current.Line, current.Column,
                        $"use '{WrittenTypeName(type)}' outside a '{book}' pull",
                        $"Wrap it in 'Pull a book on {book}. … Done.'");
                // An object type is nominal, and may hold itself: only its filling is written here.
                if (type is ObjectType named)
                {
                    WalkForBookTypes(named.TypeArguments, pulled, declared, ref current);
                    return;
                }
                break;

            case PullStatement pull:
                current = (pull.Line, pull.Column);
                foreach (var inner in pull.Body)
                    WalkForBookTypes(inner, pulled.With(pull.Books.Select(b => b.BookName)), declared, ref current);
                return;

            case ITuple tuple:
                for (int i = 0; i < tuple.Length; i++) WalkForBookTypes(tuple[i], pulled, declared, ref current);
                return;

            case IEnumerable sequence:
                foreach (var item in sequence) WalkForBookTypes(item, pulled, declared, ref current);
                return;
        }

        var nodeType = node.GetType();
        if (nodeType.Namespace != typeof(Program).Namespace) return;
        if (nodeType.GetProperty("Line")?.GetValue(node) is int line && node is not CufetType)
            current = (line, nodeType.GetProperty("Column")?.GetValue(node) is int column ? column : 0);
        // A type with nothing inside it (`number`, `matrix`) is a singleton, with no public constructor.
        if (nodeType.GetConstructors() is not { Length: > 0 } constructors) return;
        var constructor = constructors.OrderByDescending(c => c.GetParameters().Length).First();
        // ★ A TYPE TEST only asks what a value is — `is a matrix`, a judgement's `A matrix` arm — and
        // that needs no book to ask. Only a type a value HAS needs the book.
        string? tested = node switch { IsTypeCheck => "Type", JudgeArm => "Cases", _ => null };
        foreach (var parameter in constructor.GetParameters())
        {
            if (string.Equals(parameter.Name, tested, StringComparison.OrdinalIgnoreCase)) continue;
            // ⚠ Ignoring case: a type is a class whose constructor takes `elementType` for `ElementType`.
            if (nodeType.GetProperty(parameter.Name!, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase) is { } property)
                WalkForBookTypes(property.GetValue(node), pulled, declared, ref current);
        }
    }
}
