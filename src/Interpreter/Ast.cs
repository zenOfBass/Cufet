using System.Linq;
using Cufet.Lexer;

namespace Cufet.Interpreter;

public interface IExpression { }
public interface IStatement  { }

public sealed record NumberLiteral(decimal Value) : IExpression;

// A bit pattern, deliberately not a quantity: 0o755 is three permission triples, not "seven
// hundred fifty-five". Base is the display base ('x', 'b' or 'o') — a bits value shows itself
// in the base it was written in. Width is how many bits the literal's digits spelled out, so
// 0x0F is 8 bits where 0xF is 4; that is what lets `not 0xFF` be 0x00 with no signed reading
// and no negative numbers anywhere.
public sealed record BitsLiteral(ulong Value, char Base, int Width, int Line, int Column) : IExpression;

// <bits> shifted left|right by <number>. The Amount is a NUMBER, not bits: it counts positions,
// which is a quantity, the way the 3 in "item 3 of s" is. Left shifts widen so nothing is lost;
// right shifts discard the low bits, which is what a right shift IS rather than a failure of
// representation.
// `<bits> at <n> bits` — the same value carried at a STATED width.
//
// A width is otherwise only ever raised to fit the value, so leading zeros no operand held could
// not be produced: `0b0 shifted left by 2` is `0b0`, not `0b000`. This is what makes a width a
// thing a program can choose. `0b0 at 3 bits` is also how you spell "three zero bits" — no
// separate literal form is needed.
//
// Widening always works. Narrowing is refused when it would drop a set bit, because a bit-packer
// that silently loses its high bits writes a file that decodes to garbage.
public sealed record BitsAtWidth(IExpression Target, IExpression Width, int Line, int Column) : IExpression;

public sealed record BitsShift(IExpression Target, bool Left, IExpression Amount, int Line, int Column) : IExpression;

// <number> converted to hex|binary|octal. ToBase is 'x', 'b' or 'o'. The crossing from quantity
// to pattern is explicit in both directions — there is no implicit conversion — and this is
// also what gives back the expressiveness a display-only transform would have had: a COMPUTED
// value can be shown in hex, not just a literal.
public sealed record BitsConvert(IExpression Target, char ToBase, int Line, int Column) : IExpression;

public sealed record StringLiteral(string Value) : IExpression;
public sealed record BooleanLiteral(bool Value, int Line, int Column) : IExpression;
// Name is settable so a loaded book’s private declarations can be renamed out of the host’s
// reach in one pass — see BookLoading. Nothing else writes it.
public sealed record VariableReference(string Name, int Line, int Column) : IExpression
{
    public string Name { get; set; } = Name;

    /// <summary>
    /// The type a narrowing gives this read — `x` inside `If x is not void:` reads as the inner type.
    /// Written by the checker; null where no narrowing applies.
    /// </summary>
    /// <remarks>
    /// ★ The checker decides narrowing and the compilers READ it here, rather than each deciding it
    /// again from the same syntax — the ROADMAP's rules-twice entry.
    /// </remarks>
    public CufetType? NarrowedType { get; set; }

    /// <summary>
    /// A read of a permanent value that hands it on: each backend gives a deep copy instead, so
    /// nothing reached through another name can change it. Written by the checker.
    /// </summary>
    /// <remarks>
    /// ★ `permanently` freezes what a name holds (2026-12-01). Compiled, the copy is made in the
    /// program's own region, so it lives as long as the constant the region checks took it for.
    /// </remarks>
    public bool CopiedOut { get; set; }
}
public sealed record UnaryExpression(TokenType Op, IExpression Operand, int Line, int Column) : IExpression;
public sealed record BinaryExpression(IExpression Left, TokenType Op, IExpression Right, int Line, int Column) : IExpression;

// Annotation == null → infer element type from elements; must have elements.
// Annotation != null → element type declared; elements (if any) must agree.
// ⚠ Annotation is SETTABLE: the parser cannot know what a bare type name means, so the checker
// writes the resolved type back here. A type a pulled module carries lives at a lifted name, and
// the compiler re-derives types from this AST rather than from the checker — so an unresolved
// annotation left here is a name the back end cannot find.
public sealed record SeriesLiteral(IReadOnlyList<IExpression> Elements, CufetType? Annotation, int Line, int Column) : IExpression
{
    // ⚠⚠ POSITIONAL and settable, the same shape VariableReference.Name uses. It has to stay a
    // constructor parameter: AstRebuilder decides whether a node changed by walking the
    // CONSTRUCTOR's arguments, so an annotation moved out of it stopped being substituted in any
    // series with nothing else to rebuild — `a series of element` with no elements filled `element`
    // with nothing, and every empty generic series was refused.
    public CufetType? Annotation { get; set; } = Annotation;
}

// Index == null → last element; Target is typically VariableReference but can be any expression
// (e.g., nested ordinal access for chained 'the first of the first of s').
public sealed record SeriesAccess(IExpression Target, IExpression? Index, int Line, int Column) : IExpression;

// the number of <series-expr>
public sealed record SeriesLength(IExpression Series, int Line, int Column) : IExpression;

// Add X to series (append: AfterIndex=null, ToStart=false)
// Add X to the start (prepend: AfterIndex=null, ToStart=true)
// Add X after position (insert: AfterIndex=expr, ToStart=false)
public sealed record SeriesInsertStatement(
    IExpression Value,
    IExpression Series,
    IExpression? AfterIndex,
    bool ToStart,
    int Line,
    int Column
) : IStatement
{
    // ESC.1 — set by the checker when the stored value's region depth is DEEPER than the
    // destination's (the value would be freed by an inner rabbit's Done. while the destination
    // still refers to it). Holds the destination's rabbit depth; the compiler copies the value
    // into that depth's arena before storing. Null ⇒ no escape, no copy.
    public int? EscapeToDepth { get; set; }
}

// Remove by position (Index == null → last)
public sealed record SeriesRemoveAtStatement(IExpression Series, IExpression? Index, int Line, int Column) : IStatement;

// Remove first occurrence by value
public sealed record SeriesRemoveValueStatement(IExpression Series, IExpression Value, int Line, int Column) : IStatement;

// Element assignment (Index == null → last)
public sealed record SeriesSetStatement(
    IExpression Series,
    IExpression? Index,
    IExpression Value,
    int Line,
    int Column
) : IStatement
{
    /// <summary>Where the value has to be copied to, as on every other store. See EscapeDepthFor
    /// and TypeChecker.HomeEscape.</summary>
    public int? EscapeToDepth { get; set; }
}

// Record literal: a record with (positional, ..., the name value, ...)
// PositionalFields come first, NamedFields come after (enforced by parser).
public sealed record RecordLiteral(
    IReadOnlyList<IExpression> PositionalFields,
    IReadOnlyList<(string Name, IExpression Value)> NamedFields,
    int Line,
    int Column
) : IExpression;

// the <name> of <record-expr>  — named field access; chains: the city of the home of person
public sealed record RecordNamedAccess(string FieldName, IExpression Record, int Line, int Column) : IExpression;

// the <name> of <record-expr> becomes <value>  — named field assignment
public sealed record RecordNamedSetStatement(
    string FieldName,
    IExpression Record,
    IExpression Value,
    int Line,
    int Column
) : IStatement
{
    // ESC.1 — set by the checker when the stored value's region depth is DEEPER than the
    // destination's (the value would be freed by an inner rabbit's Done. while the destination
    // still refers to it). Holds the destination's rabbit depth; the compiler copies the value
    // into that depth's arena before storing. Null ⇒ no escape, no copy.
    public int? EscapeToDepth { get; set; }
}

public sealed record StateStatement(IExpression Value) : IStatement;
// Permanent: true when declared with the trailing 'permanently' adverb — the binding can never
// be reassigned with 'becomes', and what it holds never changes (2026-12-01; it was the binding alone).
// Shadow: true when declared with the leading 'a shadow' modifier — explicitly shadows an
// outer binding of the same name. Without this flag, shadowing an outer name is a static error.
// DeclaredType is set by the explicit form `Define the <type> <name> as <value>.` — the same
// `the <type> <name>` shape parameters and object fields use. The value widens into it, so the
// binding can hold a wider type than any one value spells (a union is the case that needs it).
// Null ⇒ the plain form, where the type is whatever the value is.
public sealed record DefineStatement(string Name, IExpression Value, bool Permanent, bool Shadow, int Line, int Column, CufetType? DeclaredType = null) : IStatement
{
    /// <summary>Whether this `Define` was written with a `, given (…)` clause.</summary>
    /// <remarks>
    /// ⚠ Recorded rather than inferred from the value, because the point is to REFUSE it on
    /// anything but an axiom. The parameters themselves ride on the AxiomLiteral; this is the flag
    /// that lets `Define x, given (the number n), as 5.` be told apart from `Define x as 5.` after
    /// the clause has been parsed and discarded.
    /// </remarks>
    public bool HasParameterClause { get; init; }

    /// <summary>Where a shared constant's value lives, set by the checker. Null ⇒ nothing to place: no
    /// region is open, or the value is held in none. See TypeChecker.PlaceOfConstant.</summary>
    public ConstantPlace? Place { get; set; }

    /// <summary>The type of a shared constant, set by the checker where its own line is checked.</summary>
    /// <remarks>The compiler types every constant before it writes any body, and one whose value reads
    /// a name of its block cannot be typed from there.</remarks>
    public CufetType? ConstantType { get; set; }
}

/// <summary>Where the value of a `permanently` constant lives when a region is open around it.</summary>
public enum ConstantPlace
{
    /// <summary>Made by its own line, so it is made in the program's region.</summary>
    Made,
    /// <summary>Built from text the region holds, so it is copied into the program's region.</summary>
    Copied,
    /// <summary>It is something the block holds, or hides the program's own constant, so it is the
    /// block's and no function reads it.</summary>
    OfItsBlock,
}

public sealed record BecomesStatement(string Name, IExpression Value, int Line, int Column) : IStatement
{
    /// <summary>The type said again in front of the name, as in `The number total becomes 5.` Null when none is.</summary>
    /// <remarks>It changes nothing. The checker holds it to the variable's own type, and nobody else reads it.</remarks>
    public CufetType? StatedType { get; init; }

    // ESC.1 — set by the checker when the stored value's region depth is DEEPER than the
    // destination's (the value would be freed by an inner rabbit's Done. while the destination
    // still refers to it). Holds the destination's rabbit depth; the compiler copies the value
    // into that depth's arena before storing. Null ⇒ no escape, no copy.
    public int? EscapeToDepth { get; set; }
}

// Line/Column are where the CONDITION begins, so a refusal of it can point there even when the
// condition itself carries no position (`If 5`). A synthesized arm has none and is 0, 0.
public sealed record ConditionArm(IExpression Condition, IReadOnlyList<IStatement> Body, int Line = 0, int Column = 0);
public sealed record IfStatement(
    IReadOnlyList<ConditionArm> Arms,
    IReadOnlyList<IStatement>? ElseBody
) : IStatement;

// One arm of a Judge. An arm matches EITHER types or values, never both: `Cases` non-empty is a
// type arm, `Values` non-empty is a value arm. Mixing the two in one judgment is refused — see
// the checker — because a judgment that dispatches on a tag and on a value at once has to answer
// what happens when both could match, and nothing has needed to ask.
//
// Each holds every alternative the arm matches, because grouping is how the common use of C-style
// fall-through is served: `An add-node or a mul-node` for types, `"fg" or "bg"` for values.
//
// ★ A VALUE ARM NARROWS NOTHING. Matching "cd" says nothing about the subject's type that its own
// declaration did not, so `it` reads at the subject's type throughout the arm. That is why value
// arms cost the back ends none of the narrowing machinery type arms need, and why they work on a
// subject that is not a union at all.
public sealed record JudgeArm(
    IReadOnlyList<CufetType> Cases,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column,
    IReadOnlyList<IExpression>? Values = null
)
{
    public bool IsValueArm => Values is { Count: > 0 };
}

// Judge <subject>, where it is:
//     A num-node, ...
//     An add-node or a mul-node: ... Done.
//     Otherwise, ...
// Done.
//
// The subject is bound to `it` for the whole block and NARROWED inside each arm to that arm's
// case. Binding to a name is what lets the subject be an arbitrary expression: narrowing is
// variable-level, so `Judge the entry for "alice" in ages, where it is:` narrows where a bare
// `If` on the same expression could not.
//
// OtherwiseBody == null means no Otherwise arm was written. That is legal only when the subject
// is a CLOSED UNION and the arms cover every case — coverage is then proved rather than
// defaulted. For any other subject the checker requires an Otherwise, so control can never fall
// off the end of a Judge.
public sealed record JudgeStatement(
    IExpression Subject,
    IReadOnlyList<JudgeArm> Arms,
    IReadOnlyList<IStatement>? OtherwiseBody,
    int Line,
    int Column
) : IStatement;

// Line/Column are where the condition begins, as on a ConditionArm.
public sealed record WhileStatement(
    IExpression Condition,
    IReadOnlyList<IStatement> Body,
    int Line = 0,
    int Column = 0
) : IStatement;

public sealed record RepeatUntilStatement(
    IReadOnlyList<IStatement> Body,
    IExpression Condition,
    int Line = 0,
    int Column = 0
) : IStatement;

public sealed record StopStatement() : IStatement;

/// <summary>`Exit.` / `Exit with <number>.` — end the program with a chosen status.</summary>
/// <remarks>
/// ★ Status is null for the bare form, which means 0 — the same answer falling off the end gives.
/// ★★ It UNWINDS rather than abandons. Every open block's unmakers run and its files close, on
/// both backends: the interpreter gets it free because `ExitScope` sits in a `finally`, and the
/// compiler runs `cufet_run_unmakers_to(0)` before `exit()`, which is what the fault path already
/// does. A destructor that stopped firing because a program chose to leave early would be exactly
/// the divergence the runtime's own comment records having been caught once before.
/// </remarks>
public sealed record ExitStatement(IExpression? Status, int Line, int Column) : IStatement;
public sealed record SkipStatement() : IStatement;

// IteratorName == null → bare-it loop; element is bound to "it"
// Series is any expression that evaluates to a series (variable ref, range, literal, etc.)
public sealed record ForEachStatement(
    string? IteratorName,
    IExpression Series,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column
) : IStatement
{
    /// <summary>The type said in front of the name, as in `For each number score in scores`. Null when none is.</summary>
    /// <remarks>The checker holds it to the type of what is gone through, and nobody else reads it.</remarks>
    public CufetType? StatedType { get; init; }
}

// Bind <ReturnType|void> to <Name>[, given (<Type Name>, ...)]:
//   ...body...
// Done.
// ReturnType == null means void.
// UntoType != null means this Bind is a method of that object type, declared outside its
// body (`Bind ... unto <type>: ...`) — identical to a nested method in every way except
// declaration location.
// ConstructsTypeName != null means this Bind is a named constructor for that type
// (`Bind making a <type> to <name>, given (...)`) — a free function that builds and returns
// an instance of <type>, registered on the type's Constructors list.
public sealed record BindStatement(
    string Name,
    CufetType? ReturnType,
    IReadOnlyList<(CufetType Type, string Name)> Parameters,
    IReadOnlyList<IStatement> Body,
    string? UntoType,
    string? ConstructsTypeName,
    int Line,
    int Column
) : IStatement
{
    /// <summary>The `when` clause telling this version of a name from the others.</summary>
    /// <remarks>
    /// <para>
    /// ★ Null on every ordinary function, which is nearly all of them. Non-null makes this one
    /// VERSION of its name: several may share a name and a signature when their conditions are
    /// provably disjoint, and exactly one of them may leave this null — the fallback.
    /// </para>
    /// <para>
    /// ⚠ Restricted to a decidable fragment — equality against a literal, a type test, either
    /// negated, combined with `and`, `or` and `xor`. Disjointness of two such clauses is a
    /// comparison of atoms rather than a proof, which is what lets overlap be REFUSED instead of
    /// resolved by a priority rule nobody can predict.
    /// </para>
    /// </remarks>
    public IExpression? When { get; init; }

    /// <summary>Whether this function was written as a runnable `cufet` axiom.</summary>
    /// <remarks>
    /// ★ A cufet axiom that says what it gives back IS a function, and the parser lowers it to one
    /// — which is what gives it everything a function has (called with `cast`, held as a value,
    /// passed, stored) without either backend learning that cufet axioms exist.
    ///
    /// ⚠ One thing does not survive that lowering: the requirement that the language's book be
    /// pulled. Every other axiom is checked for it through the literal it is the value of, and
    /// after lowering there is no literal left. So the fact rides here, and the checker asks the
    /// same RequireLanguagePulled everything else does — one rule, not a second one for this shape.
    ///
    /// ★ It names the LANGUAGE rather than saying yes-or-no, and that is the second lowering's
    /// doing: `regex` lowers to a function too, and wants the same gate pointed at its own book. A
    /// second boolean would have been two names for one idea, and a third language would have made
    /// it three.
    /// </remarks>
    public string? FromAxiomLanguage { get; init; }
}

// Bind overloading <Op>, given (the <LeftName> is a <OperandTypeName>, the <RightName> is a <OperandTypeName>): ... Done.
// Declares the behavior of <Op> for two same-type <OperandTypeName> operands.
// No name — invoked by writing the operator. Same-type binary only.
// Fallible when the body contains 'return a failure'; the type checker infers this and
// makes `a <op> b` a fallible expression (FailureType(T)) subject to the strict-fallible rule.
// ★ The operand types are an ORDERED PAIR, and the order is the whole rule: `vec2 * number`
// declares that and only that. `number * vec2` is a separate declaration, written when it is
// wanted.
//
// ⚠ Swapping is not a shorthand anyone could have: `2 - u` is not `u - 2`, and `2 / u` is not
// `u / 2`, so a rule that made one declaration cover both orders would have to special-case `+`
// and `*` — a second rule to remember, in exchange for saving one line. Ordered pairs also keep
// the property REFERENCE already claims for overloads: never more than one candidate, and never
// any ambiguity about which applies.
public sealed record OperatorOverloadDeclaration(
    TokenType Operator,       // Plus, Minus, Star, or Slash
    string LeftName,          // parameter name for the left operand
    string RightName,         // parameter name for the right operand
    string LeftTypeName,      // type name of the LEFT operand  (resolved in TypeChecker)
    string RightTypeName,     // type name of the RIGHT operand (resolved in TypeChecker)
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column
) : IStatement;

// Bind unmaking a <UnmakesTypeName> to <Name>: ... Done.
// Declares the destructor for <UnmakesTypeName>. Exactly one per type. No parameters.
// Body accesses 'one's <fields>' to release owned resources.
// Infallible — no 'return a failure'; enforced at type-check time.
public sealed record UnmakerDeclaration(
    string Name,
    string UnmakesTypeName,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column
) : IStatement;

// Cast <expr> on (<args>) — function may be a name, a variable holding a function, etc.
// As expression: value is the return value of the function.
public sealed record CastExpression(
    IExpression Function,
    IReadOnlyList<IExpression> Args,
    int Line,
    int Column
) : IExpression
{
    /// <summary>The arguments, in the order the callee declares its parameters.</summary>
    /// <remarks>
    /// ⚠ Settable because a call written with NAMED arguments arrives out of order, and the
    /// checker puts it in order once it knows what the callee calls its parameters. Both backends
    /// read this and only this, so neither learns that named arguments exist — the same way a
    /// filled-in generic reaches them as an ordinary named function.
    /// </remarks>
    public IReadOnlyList<IExpression> Args { get; set; } = Args;

    /// <summary>Arguments written as `the &lt;name&gt; &lt;value&gt;`, in the order they were written.</summary>
    /// <remarks>
    /// Emptied by the checker once they have been merged into <see cref="Args"/>, so a second
    /// checking pass over the same tree — which happens whenever a generic is filled — meets a
    /// call that is already in order and leaves it alone.
    /// </remarks>
    public IReadOnlyList<(string Name, IExpression Value)> NamedArgs { get; set; } = [];

    // The filled-in function this call actually reaches — `unique of text` for `cast unique on
    // (names)` where names is a series of text. A side channel written by the checker, the same way
    // ObjectLiteral.ResolvedTypeName is, because both backends resolve a named call BY NAME and a
    // function with a blank in its signature has no single body to reach. Null for ordinary calls.
    public string? ResolvedFunctionName { get; set; }

    /// <summary>The axiom this call RUNS, when the name being cast is one.</summary>
    /// <remarks>
    /// ★ The same side channel `ReturnStatement.RunsAxiom` is, and for the same reason: the checker
    /// has already resolved the name to its source, so neither backend looks it up again. What
    /// comes back is decided by the type declared where the call is USED — see RunAxiomOnCast.
    /// </remarks>
    public AxiomLiteral? RunsAxiom { get; set; }

    /// <summary>True when what this calls gives back a failure as its value, rather than failing.</summary>
    /// <remarks>
    /// ★ Only a function with no name can: its type is what it returns, so one that returns nothing but
    /// `a failure "…"` gives a failure, and no `or failure` says it can fail. The interpreter meets the
    /// same value either way, so the checker tells it which this is.
    /// </remarks>
    public bool GivesAFailure { get; set; }

    /// <summary>True when this call runs an axiom that arrived as a VALUE, with no literal behind it.</summary>
    /// <remarks>
    /// ★ Separate from <see cref="RunsAxiom"/> rather than folded into it, because the two carry
    /// opposite information. RunsAxiom names the source to PASTE; this says there is no source to
    /// paste and the callee has to be called through its value — a C function pointer compiled, the
    /// held literal interpreted. A single nullable field could not tell "no axiom here" apart from
    /// "an axiom whose text I do not have".
    /// </remarks>
    public bool RunsAxiomValue { get; set; }

    /// <summary>True for `eq-function on (…)` written WITHOUT `cast` — fill the source and keep it.</summary>
    /// <remarks>
    /// ★ A flag on the call rather than a node of its own, so every walk that already knows a call
    /// reaches its arguments. `cast x on (…)` fills and runs; `x on (…)` fills and hands back an
    /// UNRUN axiom, which can fill another axiom's code hole or be converted to its text. The
    /// checker allows it only on source — an axiom that declares no result.
    /// </remarks>
    public bool Keeps { get; set; }
}

// Cast as a statement (void call, or discarded return value).
public sealed record CastStatement(
    IExpression Function,
    IReadOnlyList<IExpression> Args,
    int Line,
    int Column
) : IStatement
{
    /// <inheritdoc cref="CastExpression.Args"/>
    public IReadOnlyList<IExpression> Args { get; set; } = Args;

    /// <inheritdoc cref="CastExpression.NamedArgs"/>
    public IReadOnlyList<(string Name, IExpression Value)> NamedArgs { get; set; } = [];

    /// <inheritdoc cref="CastExpression.ResolvedFunctionName"/>
    public string? ResolvedFunctionName { get; set; }

    /// <inheritdoc cref="CastExpression.RunsAxiom"/>
    /// <remarks>
    /// ★ An axiom called for its EFFECT rather than its answer — `Cast close-dir on (handle).`
    /// The result is discarded, which is what a statement means; the declaration still has to say
    /// what it gives back, because the C wrapper's return type is built from it.
    /// </remarks>
    public AxiomLiteral? RunsAxiom { get; set; }

    /// <inheritdoc cref="CastExpression.RunsAxiomValue"/>
    public bool RunsAxiomValue { get; set; }

    /// <inheritdoc cref="CastExpression.GivesAFailure"/>
    public bool GivesAFailure { get; set; }

    /// <summary>`Cast close on (writer) or pass the failure off.` — a failure leaves the function.</summary>
    /// <remarks>
    /// ★ A flag on the statement rather than a statement of its own, so that every walk which already
    /// knows a call statement knows this one: it IS a call, made for its effect, whose failure goes to
    /// the enclosing function's caller instead of to a Try.
    /// </remarks>
    public bool PassesFailureOff { get; init; }
}

// return <value>.  or  return.  (bare, for void early exit)
// Value == null means bare return.
public sealed record ReturnStatement(IExpression? Value, int Line, int Column) : IStatement
{
    /// <summary>The axiom this return RUNS, when the declared return type says it should.</summary>
    /// <remarks>
    /// ★ An axiom runs when it is returned, and the declared type decides — a `Bind number to …`
    /// whose value is an axiom runs it and marshals the result, where a `Bind` whose declared type
    /// IS an axiom hands it back unrun. The checker resolves which, and puts the axiom itself here
    /// so neither backend has to look the name up again. Null on every other return.
    /// </remarks>
    public AxiomLiteral? RunsAxiom { get; set; }
}

// ── Foreign source ────────────────────────────────────────────────────────────

// [ ... ] — an AXIOM: source in another language, taken as given.
//
// ★ It names the CONTRACT, not the appearance. An axiom is accepted without proof, which is
// exactly what this is — Cufet cannot check a C listing and cannot prove anything about it.
//
// Language is filled in by the checker from the declaration (`Define c-language get-pid as […]`),
// because the brackets say "this is verbatim foreign text" and cannot say WHICH language; the tag
// names the consumer. An axiom with no tag to take is refused.
public sealed record AxiomLiteral(string Source, int Line, int Column) : IExpression
{
    public string? Language { get; set; }

    /// <summary>What the axiom takes, declared `given (…)` on the line that names it.</summary>
    /// <remarks>
    /// ★ Declared the way every Cufet function declares parameters, and referred to inside the
    /// foreign text BY THE ARTICLE — `the text path` above, `the path` in the body. That marker
    /// works because `the path` is never valid C or SQL: it is English sitting in code that is not
    /// English, so nothing has to be escaped.
    ///
    /// ★ The list is also what marshaling needs. Nothing else says what C types the arguments
    /// have, and the writer never names a C type anywhere.
    ///
    /// ⚠ Only VALUES cross, never text — the precedent is `Run "grep" with arguments (…)`, which
    /// passes a list rather than a concatenated command line, which is why there is no injection
    /// there. An axiom is fixed at its definition and cannot be assembled from strings.
    /// </remarks>
    public IReadOnlyList<(CufetType Type, string Name)> Parameters { get; set; } = [];

    /// <summary>What running it gives back — see AxiomType.ReturnType for why it is declared.</summary>
    public CufetType? ReturnType { get; set; }

    /// <summary>The axiom that frees what this one hands back — `and free it with close-dir`.</summary>
    /// <remarks>
    /// ★ The name as written; the checker resolves it onto <see cref="ReleaseAxiom"/>. It is a
    /// property of the ACQUIRING axiom because nothing else can carry it: `getenv` and `strdup`
    /// hand back the same C type with opposite obligations, and Cufet never reads the foreign text,
    /// so the person who wrote it is the only possible source of this fact.
    ///
    /// ⚠ **Null means free nothing.** A leak is recoverable and visible; a double free is
    /// corruption that surfaces somewhere else entirely. Guardrails fail toward the recoverable side.
    /// </remarks>
    public string? ReleasedBy { get; set; }

    /// <summary>The resolved release axiom, filled in by the checker.</summary>
    public AxiomLiteral? ReleaseAxiom { get; set; }
}

/// <summary>`the text at &lt;address&gt;` — reading through a foreign pointer.</summary>
/// <remarks>
/// <para>
/// ★★ **The only read there is.** Reading a struct or a scalar through an address was considered
/// and is unnecessary: an axiom can project a field (`[readdir(the dir)-&gt;d_name]`) or declare a
/// local and hand it back, so those values return the ordinary way. Text is the one case with no
/// single-expression answer on the C side, because the bytes belong to C and have to be copied out.
/// </para>
/// <para>
/// ★ It ALWAYS COPIES, into the arena on one backend and into a managed string on the other, and
/// never yields a view into foreign memory. That is what keeps an address inert: holding one is
/// harmless, and reading through it is a thing visible in a diff rather than marshaling hidden in
/// a declaration.
/// </para>
/// </remarks>
public sealed record ForeignTextAt(IExpression Address, int Line, int Column) : IExpression;

// ── Cufet source, held as an axiom ─────────────────────────────────────

// Define cufet <name> as [ <cufet source> ].  — declarations, held under a name until cited.
//
// ★★ The SAME SURFACE as a foreign axiom, with a different mechanism behind it — which is the
// design as settled, not an accident of reuse. `[ … ]` says "the text inside is not the program
// around it", and that is true of a cufet block too: it is parsed, but it is not PLACED until a
// `Cite` says where. What differs is everything past parsing — nothing is marshaled, no boundary
// is crossed, and no compiler but this one ever reads it.
//
// ★ A statement of its own rather than a `DefineStatement` holding an `AxiomLiteral`, and that is
// what keeps the foreign machinery away from it by construction: every collector that gathers
// axioms to prepare, to paste, or to wrap asks for that exact shape, so none of them can meet this
// one by accident. There is no `if the language is cufet` anywhere in either backend.
//
// ⚠ Front-end only — CiteExpansion removes it before either backend meets a program, the same
// rule that lets no template and no `stash of T` survive the checker.
public sealed record CufetAxiomDefinition(
    string Name,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column
) : IStatement
{
    /// <summary>Whether this block was written with a `, given (…)` clause.</summary>
    /// <remarks>
    /// ⚠ Carried rather than refused at the parse, so the refusal can come from the pass that owns
    /// blocks and can say it in the language's own voice. A `Cite` of the name would otherwise
    /// report first — "there is no cufet source called 'shape'" — which is true and useless, because
    /// the source is right there and the clause is the problem.
    /// </remarks>
    public bool HasParameterClause { get; init; }

    /// <summary>What this block leaves to be filled, in the order its `given` names them.</summary>
    public IReadOnlyList<SourceHole> Holes { get; init; } = [];
}

// One hole in cufet source: a parameter of a block, filled where the block is cited.
//
// ★ `Unto` is the object whose method a function hole names — `the number function next unto
// reader`. It lives here rather than on FunctionType because a function VALUE cannot be a method:
// only a hole can say so, since a hole is filled with the name itself.
public sealed record SourceHole(CufetType Type, string Name, string? Unto);

// Cite <name>.  — place the declarations a cufet axiom holds, here.
// Cite <name> on (<fills>).  — the same, with the block's holes filled.
//
// ★ A STATEMENT, not an expression. Citing yields no value and happens before the program runs;
// spelling it `cast` would have promised both.
public sealed record CiteStatement(string Name, int Line, int Column) : IStatement
{
    /// <summary>What fills the block's holes. Read by CiteExpansion and by nothing after it.</summary>
    public IReadOnlyList<IExpression> Arguments { get; init; } = [];

    /// <summary>Whether this `Cite` came in from a neighboring file.</summary>
    /// <remarks>
    /// ⚠ What it places is held to the loader's own line: a neighbor's declarations arrive and its
    /// working lines do not, because a plain `Define` carried in would RUN.
    /// </remarks>
    public bool Carried { get; set; }

    /// <summary>Whether what this `Cite` places is already in the program.</summary>
    /// <remarks>
    /// ★ Set by CiteExpansion.PlaceCarried, for a `Cite` and its block in one folder. The statement
    /// stays so the placing pass can still hold its fills to the holes, once every name is here.
    /// </remarks>
    public bool Placed { get; set; }
}

// Bury <value>.  — hand one value out to whoever resumed this function, and pause here.
//
// ★★ THE SUSPENSION PRIMITIVE, and it belongs to no type. Any function may contain one, which is
// what keeps `rabbit` unprivileged: a rabbit's `bury` is a NAME for this, not a power only a rabbit
// has. A module a person writes reaches the same floor by the same spelling.
//
// ★ Its PRESENCE is what makes the enclosing function stash-producing; nothing marks the
// declaration. That is the rule the language already uses for fallibility (a body containing
// `return a failure` makes a function fallible — see BindStatement above), so requiring a marker
// here would have been a second convention for one idea.
//
// Receiver is the agent named by the `Have <rabbit> bury <value>.` spelling, and is null for a bare
// bare `Bury`. ⚠ It is checked and then DISCARDED — measured 2026-09-19: nothing downstream reads it,
// the stash is allocated in whatever region is open at the CALL SITE, and swapping which rabbit is
// named changes one line of emitted C (the argument) that no line ever reads. It survives because
// the spelling is settled, not because the lowering needs it.
public sealed record BuryStatement(IExpression Value, int Line, int Column, string? Receiver = null) : IStatement;

// unbury <stash>  — resume a stash to its next `Bury` and take the value, or void once spent.
// An expression, so the result is handled like any other voidable rather than through hidden state:
// `Define x as unbury s.` The alternative sketched originally had the rabbit HOLD the value in a
// temporary register until used, which is an invisible accumulator in a language that made
// narrowing explicit.
public sealed record UnburyExpression(IExpression Stash, int Line, int Column) : IExpression;

// ── Objects ───────────────────────────────────────────────────────────────────

// Define interface <name> for { <method-sig>, ... } / single method without {}
// Methods hold the full signature (return type + param types); no implementation.
public sealed record InterfaceDefinition(
    string Name,
    IReadOnlyList<(string MethodName, CufetType? ReturnType, IReadOnlyList<CufetType> ParamTypes)> Methods,
    int Line,
    int Column
) : IStatement;

// Define shorthand <name> as <type>.  — another way to write <type>, and nothing more: the front
// end puts the type back wherever the name is written (ShorthandExpansion), so no backend meets one.
public sealed record ShorthandDefinition(string Name, CufetType Type, int Line, int Column) : IStatement;

// Get <name> as <type>: ... Done.  — computed property; body must Return the declared type.
// UntoType != null → declared outside its object's body with 'unto <type>' (same as Bind unto).
public sealed record GetterDeclaration(
    string Name,
    CufetType ReturnType,
    IReadOnlyList<IStatement> Body,
    string? UntoType,
    int Line,
    int Column
) : IStatement;

// Set <name> given (<param>): ... Done.  — intercepting write; body is void / infallible.
// The setter writes the backing field via a self-bypassing raw write in the interpreter.
// UntoType != null → declared outside its object's body with 'unto <type>'.
public sealed record SetterDeclaration(
    string Name,
    CufetType ParamType,
    string ParamName,
    IReadOnlyList<IStatement> Body,
    string? UntoType,
    int Line,
    int Column
) : IStatement;

// Define object <name> [with (<fields>) | with <interface> | as a <type>] {and …} [: <members> Done.]
// EmbeddedTypeName != null → embedding (Slice 4); null = no embed.
// ConformedInterfaces — interface names declared with "with <interface>" or "and <interface>" (Slice 5).
// Methods/Getters/Setters == [] when defined without a body.
public sealed record ObjectDefinition(
    string Name,
    IReadOnlyList<CufetType> PositionalTypes,
    IReadOnlyList<(string FieldName, CufetType FieldType)> NamedFields,
    IReadOnlyList<BindStatement> Methods,
    IReadOnlyList<GetterDeclaration> Getters,
    IReadOnlyList<SetterDeclaration> Setters,
    string? EmbeddedTypeName,
    IReadOnlyList<string> ConformedInterfaces,
    int Line,
    int Column,
    // Field NAMES declared `the permanently <type> <name>` — set at construction, never written
    // after. Carried as a name set beside NamedFields rather than folded into that tuple: the
    // tuple is read in 98 places across 14 files, and a name-keyed set cannot fall out of step
    // with the field list the way a parallel positional list could.
    IReadOnlyList<string>? PermanentFields = null,
    // The BLANKS this definition leaves to be filled — `Define object stack of element` names one
    // `element`. Empty for an ordinary object, which is every object written so far.
    //
    // ★ The name is the writer's to choose, and `of` is what marks it: the slot after the type's
    // own name is a declaration by position, so nothing has to be inferred and a mistyped type
    // name elsewhere stays an error rather than quietly becoming a blank.
    IReadOnlyList<string>? TypeParameters = null,
    // Object types declared INSIDE this one's body. Only a module may carry them, and a module is
    // the only thing a `Pull` can reach — so this is how a type crosses a file boundary, which
    // nothing could do before. Empty for every ordinary object.
    //
    // ★ Carried, not owned. `ModuleTypeLifting` moves each one to the top level under a name with
    // a space in it, and the pull registers the short name as a scoped alias — so both backends
    // see an ordinary top-level object type and neither learns that modules can hold types.
    IReadOnlyList<ObjectDefinition>? Carried = null,
    // The fields this definition gives a DEFAULT — `the number age with default 0` names one.
    // Omitting such a field at construction is not an error; the default's expression is used.
    //
    // ★ A name-keyed list BESIDE NamedFields, for the reason PermanentFields records above: that
    // tuple is read in 98 places across 14 files, and a parallel positional list can fall out of
    // step with it while a name-keyed one cannot.
    IReadOnlyList<(string Name, IExpression Value)>? FieldDefaults = null
) : IStatement;

// a new <TypeName> [of <type> ...] {<fields>}
// TypeArguments fill the blanks of a parameterized definition — `a new stack of number { … }`.
// Empty for an ordinary object. The checker resolves the pair to one concrete definition; the
// parser does not name it, because naming a type is the checker's job and it owns the rendering.
public sealed record ObjectLiteral(
    string TypeName,
    IReadOnlyList<IExpression> PositionalValues,
    IReadOnlyList<(string Name, IExpression Value)> NamedValues,
    int Line,
    int Column,
    IReadOnlyList<CufetType>? TypeArguments = null
) : IExpression
{
    // The filled-in definition this literal actually makes — `stack of number` for
    // `a new stack of number { … }`. A side channel written by the checker, the same way
    // IsTypeCheck.StaticTargetType is, because both backends look the definition up BY NAME and the
    // template's own name names no type. Null for an ordinary object, which is nearly all of them.
    public string? ResolvedTypeName { get; set; }

    /// <summary>Fields this literal left out that the definition gives a default for.</summary>
    /// <remarks>
    /// ★ A side channel written by the checker, exactly as <see cref="ResolvedTypeName"/> is, and
    /// for the same reason: the defaults live on the DEFINITION and both backends build from the
    /// LITERAL. Filling them here means neither backend learns that defaults exist — each appends
    /// this list to NamedValues and constructs as it always did.
    ///
    /// ⚠ Evaluated at the CONSTRUCTION SITE, not once at the definition. A default is an
    /// expression, so `with default a series of number` has to give each object its own series
    /// rather than sharing one — the mutable-default-argument bug every language with this
    /// feature has had to answer for.
    /// </remarks>
    public IReadOnlyList<(string Name, IExpression Value)>? FilledDefaults { get; set; }

    /// <inheritdoc cref="VariableReference.Name"/>
    public string TypeName { get; set; } = TypeName;
}

// alice's greet  /  one's name  — possessive field or method reference
public sealed record PossessiveAccess(IExpression Target, string Member, int Line, int Column) : IExpression
{
    /// <summary>
    /// A read of a permanent field that hands what it holds on: a deep copy instead, as
    /// <see cref="VariableReference.CopiedOut"/> is for a permanent name. Written by the checker.
    /// </summary>
    /// <remarks>
    /// ★ A permanent field freezes what it holds (2026-12-01), and until 2026-12-02 only a write
    /// INTO it was refused: `Define mine as b's items.` then `Insert 2 into mine.` changed it.
    /// </remarks>
    public bool CopiedOut { get; set; }
}

// ── Text operations (Slice 1) ─────────────────────────────────────────────────

// "hello" joined to " world" — text concatenation; both sides must be text
public sealed record TextJoin(IExpression Left, IExpression Right, int Line, int Column) : IExpression;

// score converted to text — explicit value → text (number, fact, or text no-op)
// "{score}" — a hole in a piece of text is the same conversion, and IsHole says it was written as one,
// so a refusal can show the fix in the shape the writer used rather than one they never wrote.
public sealed record TextConvert(IExpression Value, int Line, int Column, bool IsHole = false) : IExpression;

// "95" converted to number — text → voidable number; void if the text isn't a clean number literal
public sealed record NumberConvert(IExpression Value, int Line, int Column) : IExpression;

// the length of greeting — character count of a text value; result is number

// ── Text operations (Slice 2: split, contains, find, substring) ───────────────

// <text> split by <delimiter> — series of text; empty delimiter is an error,
// delimiter-not-found yields a single-element series, empty pieces are kept.
public sealed record TextSplit(IExpression Text, IExpression Delimiter, int Line, int Column) : IExpression;

// <text> contains <substring> — fact
public sealed record TextContains(IExpression Text, IExpression Substring, int Line, int Column) : IExpression;

// <text> starts with <affix>   — AtEnd false
// <text> ends with <affix>     — AtEnd true
// A fact, and a sibling of `contains`: the same question asked of one end. ★ Neither word is
// reserved — `starts` and `ends` are recognized only right after a text and right before `with`,
// a place nothing else can stand, so no program loses either as a name.
public sealed record TextAffixTest(IExpression Text, IExpression Affix, bool AtEnd, int Line, int Column) : IExpression;

// the position of <substring> in <text> — voidable number; 1-based, first occurrence, void if absent
public sealed record TextFind(IExpression Substring, IExpression Text, int Line, int Column) : IExpression;

// the characters from <From> to <To> of <text> — 1-based inclusive; To == null means "to the end".
// Out-of-range-high clamps; To < From yields "". Always returns plain text (never voidable).
public sealed record TextSubstringRange(IExpression Text, IExpression From, IExpression? To, int Line, int Column) : IExpression;

// the first/last <Count> characters of <text> — 1-based count from either edge; clamps to the
// text's length; Count <= 0 yields "".
public sealed record TextSubstringEdge(IExpression Text, IExpression Count, bool FromStart, int Line, int Column) : IExpression;

// ── Text operations (Slice 3: replace, case, trim) ─────────────────────────────

// replace <Old> with <New> in <Text> — replaces all occurrences; empty Old is an error;
// empty New is deletion; Old not found returns Text unchanged.
public sealed record TextReplace(IExpression Text, IExpression Old, IExpression New, int Line, int Column) : IExpression;

// <text> in uppercase / <text> in lowercase — invariant (culture-independent) case conversion
public sealed record TextCase(IExpression Text, bool Uppercase, int Line, int Column) : IExpression;

// <text> is alphabetic / is numeric / is whitespace, and each with `is not` — Class is the word's
// token. A fact: true when EVERY character is in the class, and false for empty text. The classes
// come from CharacterClassData, the one table both backends read. Line/Column are the `is`'s.
public sealed record CharacterTest(IExpression Text, TokenType Class, bool Negated, int Line, int Column) : IExpression;

// the code point of <text> — a number; the text must be exactly one character, which is known
// only when it runs. ★ Neither `code` nor `point` is reserved: the two together, then `of`, are
// a shape no value can take, as `the text at` is.
public sealed record CodePointOf(IExpression Text, int Line, int Column) : IExpression;

// <text> trimmed — strips standard whitespace from both ends
public sealed record TextTrim(IExpression Text, int Line, int Column) : IExpression;

// ── Sort ──────────────────────────────────────────────────────────────────────

// <series> sorted                       — natural ascending order
// <series> sorted in reverse            — natural descending order
// <series> in reverse — a NEW series, the same elements last to first. A bare `in reverse`; one after
// `sorted` belongs to the sort.
public sealed record SeriesReverse(IExpression Series, int Line, int Column) : IExpression;

// <series> sorted by <field>            — ascending by named field (records/objects)
// <series> sorted by <field> in reverse — descending by named field
// <series> sorted by <function>         — ascending by what a one-argument function gives back
// <series> sorted by a function given (…): … Done — the same, written inline
// Returns a new series (non-mutating). Delegates to host stable sort.
public sealed record SortExpression(
    IExpression  Series,
    string?      ByField,  // the name after `by`: a field or a function — the checker decides which
    bool         Reverse,
    int          Line,
    int          Column,
    LambdaLiteral? ByLambda = null   // `sorted by a function given (…): … Done`
) : IExpression
{
    /// <summary>The key function a NAME after `by` resolved to, once the checker has decided it names one.</summary>
    /// <remarks>
    /// ★ A name after `by` can be a field of the element or a function in scope, and only the
    /// checker knows which — so it writes the answer here, the way CastExpression carries
    /// ResolvedFunctionName, and both backends read this rather than deciding again. Null means
    /// sort by the field, naturally, or by ByLambda — which never needs deciding, so is not copied
    /// here, and no walk meets the same lambda twice. Backends read `ByLambda ?? KeyFunction`. Rewritten on every check, never merely added to, so a
    /// second checking pass over the same tree agrees with the first.
    /// </remarks>
    public IExpression? KeyFunction { get; set; }
}

// ── Range (Slice 1 + Slice 2: stepping) ────────────────────────────────────────

// range <start> to <end> [counting by <step>] — materializes an inclusive series of number;
// descending when start > end; single-element when start == end. Step is a positive magnitude
// (direction always comes from start-vs-end); null Step means step 1.
public sealed record RangeExpression(IExpression Start, IExpression End, IExpression? Step, int Line, int Column) : IExpression;

// ── Void / Voidable ───────────────────────────────────────────────────────────

// The literal value void — the absent case of any voidable T.
// Used in: Define x as void. / x becomes void. / If x is not void: ...
public sealed record VoidLiteral(int Line, int Column) : IExpression;

// <value> when <condition>, otherwise <alternative>
//
// The only way to make a value depend on a condition in expression position. Without it a
// conditional value must be declared and then mutated, which forces a MUTABLE binding — so a
// `permanently` binding could not be conditionally initialized at all. That is the hole this
// closes, and it is why this is not a second spelling of `If`.
//
// ★ Exactly one arm evaluates. The condition is evaluated first and only the chosen side after
// it, so a call or a failure in the untaken arm never happens — same as `If`, and the thing that
// makes the form safe to use with effects on either side.
//
// Field order matches reading order. `Otherwise` is reused rather than a new word, and the comma
// before it is what `If x is 1, state "one".` already does.
public sealed record ConditionalExpression(
    IExpression Value, IExpression Condition, IExpression Alternative, int Line, int Column) : IExpression;

// <voidable-expr> but void is <default-expr>
// Produces plain T: returns the value if present, otherwise the default.
public sealed record ButVoidDefault(IExpression Voidable, IExpression Default, int Line, int Column) : IExpression;

// alice's age becomes X  /  one's age becomes X  — possessive field mutation
public sealed record PossessiveSetStatement(IExpression Target, string Member, IExpression Value, int Line, int Column) : IStatement
{
    // ESC.1 — set by the checker when the stored value's region depth is DEEPER than the
    // destination's (the value would be freed by an inner rabbit's Done. while the destination
    // still refers to it). Holds the destination's rabbit depth; the compiler copies the value
    // into that depth's arena before storing. Null ⇒ no escape, no copy.
    public int? EscapeToDepth { get; set; }
}

// ── Failures (recoverable errors as values) ────────────────────────────────────

// a failure "message" [of category "tag"] — a recoverable-problem value. Category null = no tag.
public sealed record FailureLiteral(IExpression Message, IExpression? Category, int Line, int Column) : IExpression;

// <fallible-expr> but on failure <default-expr>
// Produces plain T: the value on success, the default on failure. Mirrors ButVoidDefault.
public sealed record FailureFallback(IExpression Fallible, IExpression Default, int Line, int Column) : IExpression;

// <fallible-expr> or pass the failure off
// On failure, returns the failure from the enclosing function immediately (requires the
// enclosing function to itself be fallible). On success, yields the plain value.
public sealed record FailurePropagate(IExpression Fallible, int Line, int Column) : IExpression;

// Try to: <Body> Done.
//   [In case of failure: <FailureHandler> Done.]        — optional, null if absent
//   [In case of exception (the exception): <ExceptionHandler> Done.] — optional, null if absent
// At least one handler must be present (enforced by TypeChecker, not Parser).
// Failure and exception paths are independent — failures go to FailureHandler only,
// runtime exceptions go to ExceptionHandler only.
public sealed record TryStatement(
    IReadOnlyList<IStatement> Body,
    IReadOnlyList<IStatement>? FailureHandler,    // null = no failure handler
    IReadOnlyList<IStatement>? ExceptionHandler,  // null = no exception handler
    int Line,
    int Column
) : IStatement
{
    /// <summary>What the caught exception is called inside the handler — `exception` unless the
    /// clause renamed it with `In case of exception (the trouble):`.</summary>
    /// <remarks>
    /// ★ A RENAME, not a synonym, which is what keeps this from being two spellings of one thing.
    /// The pair already exists for loops: `For each x in xs` names the iterand, bare `it` is the
    /// implicit one — and nesting is what earns it in both places, because two handlers deep the
    /// implicit name says nothing about which one you mean.
    ///
    /// ⚠ An init property rather than a positional parameter: this record is rebuilt by name
    /// elsewhere, and every existing construction site should keep meaning what it meant.
    /// </remarks>
    public string ExceptionName { get; init; } = "exception";

    /// <summary>The scope key the handler's binding is stored under.</summary>
    /// <remarks>
    /// ⚠ The article is part of the key for the DEFAULT name and not for a chosen one, because the
    /// two reach the parser differently: `exception` is a keyword, and its arm builds a reference
    /// literally called `the exception`, while `the trouble` is an article — noise — followed by an
    /// ordinary identifier. So the key has to match whichever reference the body will contain.
    /// Computed here, once, rather than worked out again by the checker and the interpreter.
    /// </remarks>
    public string ExceptionBindingKey =>
        ExceptionName == "exception" ? "the exception" : ExceptionName;
}

// Suppress the exception.
// Valid only inside an 'In case of exception' handler block (static error elsewhere).
// Causes the exception to be swallowed — execution continues after the Try statement
// rather than re-raising the exception. Without this, exceptions re-raise by default.
public sealed record SuppressStatement(int Line, int Column) : IStatement;

// ── Maps ──────────────────────────────────────────────────────────────────────

// a map [from K to V] with ("k":v, ...)
//   — KeyType/ValueType explicit when 'from K to V' is given; null means infer from pairs
//   — Pairs empty = empty map; Pairs non-empty = populated map
// a set of T [with (a, b, c)] — membership without a value.
//
// ★ Elements rather than pairs, and that is the whole difference from a MapLiteral. What it lowers
// to is a map keyed by those elements: everything about which types may be a key, how they hash,
// and that iteration follows INSERTION order on both backends is the map's answer already.
public sealed record SetLiteral(
    CufetType? ElementType,
    IReadOnlyList<IExpression> Elements,
    int Line,
    int Column
) : IExpression;

public sealed record MapLiteral(
    CufetType? KeyType,
    CufetType? ValueType,
    IReadOnlyList<(IExpression Key, IExpression Value)> Pairs,
    int Line,
    int Column
) : IExpression;

// the entry for <key> in <map>  →  voidable V (void when key absent)
public sealed record MapLookup(IExpression Map, IExpression Key, int Line, int Column) : IExpression;

// map has a key for <key>   →  fact (true when the key is present)
public sealed record MapHasKey(IExpression Map, IExpression Key, int Line, int Column) : IExpression;

// <set> has <value>  →  fact
//
// ★ Its own node rather than a MapHasKey, even though a set is a map underneath. The two spellings
// differ — `has a key for` names a key, `has` names a thing — and the parser cannot know which it
// is looking at, because it does not know types. Keeping them apart is what lets the checker say
// "write `has a key for`" to someone holding a map, instead of a message about sets.
public sealed record SetHasMember(IExpression Set, IExpression Value, int Line, int Column) : IExpression;

// map has an entry for <key>  →  fact (alias for HasKey this slice)
public sealed record MapHasEntry(IExpression Map, IExpression Key, int Line, int Column) : IExpression;

// the size of <map>  →  number (entry count)

// in <map>, the entry for <key> becomes <value>.
public sealed record MapSetStatement(IExpression Map, IExpression Key, IExpression Value, int Line, int Column) : IStatement
{
    // ESC.1 — set by the checker when the stored value's region depth is DEEPER than the
    // destination's (the value would be freed by an inner rabbit's Done. while the destination
    // still refers to it). Holds the destination's rabbit depth; the compiler copies the value
    // into that depth's arena before storing. Null ⇒ no escape, no copy.
    public int? EscapeToDepth { get; set; }
    // A map stores its KEY as well as its value, so the key needs its own escape annotation — a
    // rabbit-scoped text key put into a longer-lived map dangles exactly like a value would. This
    // is the only store in the language with two escaping operands.
    public int? KeyEscapeToDepth { get; set; }
}

// a function given (<params>): <body> — anonymous function literal; return type inferred from body.
// Body is inline (single stmt) or block (Done.-terminated); parsed by ParseLambdaBody.
public sealed record LambdaLiteral(
    IReadOnlyList<(CufetType Type, string Name)> Parameters,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column
) : IExpression
{
    /// <summary>What the checker worked out this gives back, so the compiler does not work it out again.</summary>
    public CufetType? Gives { get; internal set; }
}

// ── I/O ───────────────────────────────────────────────────────────────────────

public enum ReadForm { Line, All, AllLines }

// read a line from <stream>       → voidable text (void at end-of-stream; trailing newline stripped)
// read all from <stream>          → text (drains remaining content; empty → "")
// read all lines from <stream>    → series of text (drains and splits; empty → empty series)
// Source is any expression of type readable stream of text.
// 'the input' is a pre-defined always-open readable stream of text (stdin).
public sealed record ReadExpression(ReadForm Form, IExpression Source, int Line, int Column) : IExpression;

public enum FileReadForm { All, AllLines }

// read all from the file "<path>"        → text or failure
// read all lines from the file "<path>"  → series of text or failure
// Path is a text expression (string literal or variable). Failure on not-found / permission / disk-error.
// Whole-file reads return the full contents or a failure — no void (no EOF-absence to express here).
public sealed record FileReadExpression(FileReadForm Form, IExpression Path, int Line, int Column) : IExpression;

// the environment variable <name>  →  voidable text (void when the variable is unset; name is a text expr)
public sealed record EnvironmentVariableExpression(IExpression Name, int Line, int Column) : IExpression;

// the current directory  →  voidable text. Void only in the pathological case where the process
// has no working directory to report — the directory was deleted out from under it. Voidable
// rather than plain text to match `the environment variable`, which asks the OS the same way.
/// <summary>`the arguments` — this program's own arguments, a `series of text`.</summary>
/// <remarks>
/// ★★ The program's own name is NOT in it, and cannot be. `cufet script.cufe one two` and
/// `./script one two` must hand the same program the same arguments, and they disagree about the
/// head — `cufet` against `./script`, with the script path present in one and absent in the
/// other. There is no definition of argument zero the two backends could share, so it is left
/// out rather than defined differently on each side.
///
/// ★ A series, never a voidable. The environment is a keyed lookup, so a name that is not set is
/// `void`; arguments are a sequence, and none of them is an EMPTY series. The two read alike and
/// are not the same shape.
/// </remarks>
public sealed record ProgramArgumentsExpression(int Line, int Column) : IExpression;

public sealed record CurrentDirectoryExpression(int Line, int Column) : IExpression;

// The current directory becomes <path>.  →  a FALLIBLE statement, like `write ... to ...`:
// the path may not exist, may not be a directory, or may not be reachable.
public sealed record CurrentDirectorySetStatement(IExpression Path, int Line, int Column) : IStatement;

// ── Directory traversal ───────────────────────────────────────────────────────────────────────────

// the contents of the directory <path>  →  series of text or failure
// Returns full absolute paths of every entry (files + subdirs) directly inside the directory.
// Fails on not-found, not-a-directory, or permission-denied.
public sealed record DirectoryContentsExpression(IExpression Path, int Line, int Column) : IExpression;

// the path <path> exists         →  boolean (infallible; uncertainty resolves to false)
// the path <path> is a directory →  boolean (infallible)
// the path <path> is a file      →  boolean (infallible)
// Make the directory <path>. / Remove the file <path>. / Remove the directory <path>.
//
// ★★ ONE NODE WITH A KIND, mirroring PathCheckExpression — these are the same operation asked
// three ways, and splitting them would make three of every case below for no gain.
//
// ⚠ MakeDirectory does NOT create missing parents, and RemoveDirectory refuses a directory with
// anything in it. Both are the language's own rule applied to the filesystem: a step that could
// mean two things refuses rather than guessing, and a recursive delete is the one operation here
// that can destroy somebody's work.
public enum PathActionKind { MakeDirectory, RemoveFile, RemoveDirectory }
public sealed record PathActionStatement(PathActionKind Kind, IExpression Path, int Line, int Column) : IStatement;

public enum PathCheckKind { Exists, IsDirectory, IsFile }
public sealed record PathCheckExpression(IExpression Path, PathCheckKind Kind, int Line, int Column) : IExpression;

// ── Signals ───────────────────────────────────────────────────────────────────────────────────────

// an interrupt is requested  →  fact (boolean, infallible)
// True when _interruptRequested is set; false otherwise.  Cooperative polling — no async.
public sealed record InterruptRequestedExpression(int Line, int Column) : IExpression;

// Acknowledge the interrupt.  →  statement; clears _interruptRequested
// Resets the interrupt flag after the program has noticed and handled it.
public sealed record AcknowledgeInterruptStatement(int Line, int Column) : IStatement;

// Yield.  →  statement; cooperative scheduler yield + interrupt checkpoint (slice 5)
// Gives up the scheduler turn (lets one other ready task run), then throws InterruptUnwind
// if the interrupt flag is set, or resumes execution here otherwise.
public sealed record YieldStatement(int Line, int Column) : IStatement;

// write <value> to the file "<path>"   — overwrite (creates if absent); Append = false
// append <value> to the file "<path>"  — append   (creates if absent); Append = true
// Statements: complete on success; throw FailureUnwind on IO failure (catchable by Try/In case of failure).
public sealed record FileWriteStatement(bool Append, IExpression Value, IExpression Path, int Line, int Column) : IStatement;

public enum OpenMode { Reading, Writing }

// With the file "<path>" open for reading as <name>: ... Done.
// With the file "<path>" open for writing as <name>: ... Done.
// Opens the file, binds the stream to <name> (scoped to the block), then closes
// it automatically at block-exit — guaranteed on every exit path (normal, failure, exception).
// An open failure propagates as a Cufet failure to the enclosing handler.
public sealed record WithOpenStatement(
    OpenMode Mode,
    IExpression Path,
    string BindingName,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column
) : IStatement;

// write <value> to <stream> — writes text to a writable stream incrementally (no newline added).
// Failures (disk full, etc.) propagate as Cufet failures.
public sealed record WriteToStreamStatement(IExpression Value, IExpression Stream, int Line, int Column) : IStatement;

// run <program> [with arguments (<arg1>, <arg2>, ...)]   — a literal list, fixed at compile time
// run <program> with arguments <series of text>          — a list decided at RUN time
// Blocks until the process exits (synchronous). Returns a record or failure.
// Launch failure (executable not found, permission denied) → Cufet failure.
// Process ran but exited nonzero → normal result (check exit-code field).
//
// ★★ The two forms are told apart by ONE token: a `(` after `arguments` opens the literal list,
// anything else is an expression yielding the whole list. Exactly one of `Args` and `ArgsSeries`
// is ever populated — a program that could not know its own command line until it read one is why
// the second exists, and a shell is the program that cannot.
//
// ⚠ `with arguments (args)` is therefore a ONE-element literal list holding a series, not the
// series form. The checker refuses that by name rather than letting the types quietly decide.
// ★★ WithTerminal is a flag on this node rather than a node of its own, because the two forms
// differ in exactly one thing: who is connected to the terminal. Everything else — the program
// name, the two argument spellings, the result record, the failure categories, the unhandled-failure
// check — is identical, so a second node would be a copy that has to be kept in step with this one
// across every walk that visits it.
//
// ⚠ `run <prog> with the terminal` hands the child THIS program's own stdin/stdout/stderr, so the
// result's `output` and `errors` are empty: they went to the terminal instead of into a pipe. Only
// `exit-code` carries anything, which is the whole point — the statement form below cannot return it.
// ⚠ `Input` is `run <prog> with input <text>` — the child's stdin, fed from a text value. It is a
// field rather than a flag because it carries one, and it exists because there was NO way for a
// program to supply a child's stdin: the only path was to be a later stage of a `|` pipeline, which
// a program cannot build from a list it read at run time. With it, a shell writes its own pipeline
// as a loop and `<` is a file read, neither of which needs anything else from the language.
public sealed record RunExpression(IExpression Program, IReadOnlyList<IExpression> Args, IExpression? ArgsSeries, int Line, int Column, bool WithTerminal = false, IExpression? Input = null) : IExpression;

// `run <program> [with arguments (…)].` as a STATEMENT — launch it and let it have the terminal.
//
// ★ The same distinction Cufet draws everywhere else: a statement runs something for its EFFECT and
// keeps no answer, an expression runs it for its VALUE. `Cast f on (x).` beside
// `Define y as cast f on (x).` is the pair this copies, so nothing new had to be invented — the
// position was simply a parse error before.
//
// ★★ The difference is not what happens to the text, it is who gets the TERMINAL. The expression
// form hands the child a pipe, which is why nothing appears until it exits and why anything that
// draws — vim, less, top — cannot start. This form redirects nothing, so output streams live and an
// interactive program works. Discarding the captured text would not have bought either.
//
// ⚠ Still fallible, and still must be handled: launching can fail whether or not anyone wanted the
// result. It gives back nothing, so there is no exit status here — a future `$?` is its own
// decision rather than something guessed at now.
public sealed record RunStatement(IExpression Program, IReadOnlyList<IExpression> Args, IExpression? ArgsSeries, int Line, int Column) : IStatement;

// a chase  →  a new, empty mutable character buffer (the `collections` book).
//
// ★ No elements in the literal, and no seeding form. A buffer is a thing you FILL, so the one
// way in is `Insert`; giving it a second, shorter way to start full would be two spellings for
// one idea before anyone has asked for either.
public sealed record ChaseLiteral(int Line, int Column) : IExpression;

// Pull a rabbit [as <name>]. ... Done.
// Opens a Done.-delimited arena scope. Reference-typed values created in the scope live in
// the rabbit's region; freed at Done. (ExitScope fires destructors.) Name is optional —
// supply it only when the rabbit needs to be passed as a parameter to a callee.
// The rabbit may be passed DOWN to callees but may never be returned (downward-only rule).
// In the interpreter (GC-backed) the region is semantic — values become unreachable at Done.
//
// Mode — how the rabbit's TASKS compose, written between the article and `rabbit`:
//   null / "parallel"  every task runs at once (the default, and what a rabbit always did);
//   "sequential"       one task at a time, in the order they were started;
//   "automatic"        every task waits on a channel, and only the ONE whose delivery was sent
//                      first runs (Occam's ALT). See LaunchTaskStatement.Binder.
// The rabbit's own statements are ordinary sequential code in every mode.
public sealed record PullRabbitStatement(
    string? Name,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column,
    string? Mode = null
) : IStatement;

// Have rabbit start a task [as <name>]: ... Done.
// Spawns a cooperative structured task inside the enclosing rabbit's scope.
// Semantics (slice 2):
//   • Runs on the CufetScheduler (cooperative, single-threaded, yield-point interleaving).
//   • Structured: the task body is enqueued and joins at the enclosing rabbit's Done.
//     Tasks cannot outlive their rabbit — sound by construction (shorter-lived scope,
//     existing region depth/CheckRegionStore covers outward escapes).
//   • Name (optional): binds an identity for slice-4 result-await; inert in slice 2.
// Requires an active rabbit in scope (enforced by parser + type checker).
// Have <rabbit|name> start a task [as <name>]: ... Done.
// RabbitName == null → the bare `rabbit` keyword, meaning the enclosing one.
// RabbitName != null → a rabbit addressed BY NAME. A rabbit is an agent you summon and give a job
// to, so naming one at the point you give it work is the whole reason names exist; requiring the
// keyword made every name decorative.
//
// Binder + Source — `Have dispatcher start a task for an order in orders:`. Only in an AUTOMATIC
// rabbit, where every task has them: the task waits on Source, and if its delivery is the one
// chosen, runs with Binder holding it (`voidable T` — void once the channel is closed and empty,
// exactly as `the delivery from` gives).
public sealed record LaunchTaskStatement(
    string? Name,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column,
    string? RabbitName = null,
    string? Binder = null,
    IExpression? Source = null
) : IStatement
{
    /// <summary>What the checker worked out a named task hands back, so the compiler does not work it out again.</summary>
    public CufetType? Gives { get; internal set; }

    /// <summary>What the task uses from outside and may change, as the checker worked it out.</summary>
    public IReadOnlyList<string> Changes { get; internal set; } = [];
}

// a matrix with ((r1e1, r1e2, ...), (r2e1, r2e2, ...), ...)
// 2D numeric grid; dimensions inferred from literal; rectangularity enforced.
// Constructable only where the 'collections' book has been pulled.
public sealed record MatrixLiteral(
    IReadOnlyList<IReadOnlyList<IExpression>> Rows,
    int Line,
    int Column
) : IExpression;

// the item at (row, column) of <matrix> — 1-based; number result.
// Out-of-bounds mirrors series indexing (RuntimeException).
// The indexed column is 'Col' — 'Column' is the source position every node carries, and it
// pairs with MatrixSized's 'Cols' anyway.
public sealed record MatrixAccess(
    IExpression Matrix,
    IExpression Row,
    IExpression Col,
    int Line,
    int Column
) : IExpression;

// The item at (row, column) of <matrix> becomes <number>.
// The write half of MatrixAccess, and the only thing that mutates a matrix in place. A matrix is a
// reference type, so the write is visible through every name for that matrix — which is what the
// reference-types table in docs/GRAMMAR.md has always said it was.
public sealed record MatrixSetStatement(
    IExpression Matrix,
    IExpression Row,
    IExpression Col,
    IExpression Value,
    int Line,
    int Column
) : IStatement;

// a matrix with <Rows> by <Cols> [filled with <Fill>]
// Sized constructor: Fill == null → all cells zero; requires 'collections' pulled.
// Dimension expressions must evaluate to positive whole numbers.
public sealed record MatrixSized(IExpression Rows, IExpression Cols, IExpression? Fill, int Line, int Column) : IExpression;

// Pull a book on <name> [as <local>]. ... Done.              — single book, Done.-delimited scope
// Pull books on <n1> [as <l1>], <n2> [as <l2>], and <n3>. ... Done. — multiple books, shared scope
// Books is never empty; single-book pull = one-element list; plural = two-or-more.
// ViaBookForm — written as `Pull a book on <name>.` / `Pull books on <a>, and <b>.` rather than the
// general `Pull <name>.`. Recorded because a BUNDLED book must be pulled by the book form: `Pull
// math.` was never a decision, only something the general form swallowed on its way past.
public sealed record PullStatement(
    IReadOnlyList<(string BookName, string LocalName)> Books,  // one entry per pulled book
    IReadOnlyList<IStatement> Body,                            // statements between Pull and Done.
    int Line,
    int Column,
    bool ViaBookForm = false
) : IStatement;

// if x is a number — type test; yields fact (true when the runtime value matches the type).
// Negated: true = "is not a <type>".
// StaticTargetType — ISA.2: the type checker records the TARGET's static type here so the
// interpreter can answer type-directed (like the compiler) instead of value-directed. A runtime
// value cannot answer precisely for an EMPTY container (a bare List carries no element type), but
// the declared type always can. Null when the checker couldn't determine it → value-directed
// fallback. Set during checking; both passes share this AST object, so no pipeline change.
public sealed record IsTypeCheck(IExpression Target, CufetType Type, bool Negated, int Line, int Column) : IExpression
{
    public CufetType? StaticTargetType { get; set; }
}

// ── Chance book (randomness) ─────────────────────────────────────────────────────────────────

// a random number from <Low> to <High> — inclusive whole-number range; requires chance pulled.
// Low > High → RuntimeException (bug, not a recoverable failure).
public sealed record RandomNumber(IExpression Low, IExpression High, int Line, int Column) : IExpression;

// a random item from <Series> — uniformly random element; voidable on empty series/catalog.
// Generic in element type (series of T → voidable T); works on catalogs.
public sealed record RandomItem(IExpression Series, int Line, int Column) : IExpression;

// randomly shuffled <Series> — returns a new series in random order; source unchanged.
// Generic in element type (series of T → series of T); works on catalogs.
public sealed record RandomlyShuffled(IExpression Series, int Line, int Column) : IExpression;

// a random guess — fact (true or false, 50/50); requires chance pulled.
public sealed record RandomGuess(int Line, int Column) : IExpression;

// Seed the chance with <Seed>. — reseeds the per-interpreter RNG for reproducibility.
// Default (no seed) = entropy-seeded (real randomness). Requires chance pulled.
public sealed record SeedChanceStatement(IExpression Seed, int Line, int Column) : IStatement;

// ── Channels (concurrency slice 3) ────────────────────────────────────────────
// a channel of T — creates a new channel; reference-typed.
public sealed record ChannelCreation(CufetType ElementType, int Line, int Column) : IExpression;
// Send <value> through <channel>. — queues value (non-blocking); deep-copies reference-types.
public sealed record SendStatement(IExpression Value, IExpression Channel, int Line, int Column) : IStatement;
// the delivery from <channel>  →  voidable T
// Non-void if value present; yields if empty-and-open; void if empty-and-closed.
public sealed record DeliveryExpression(IExpression Channel, int Line, int Column) : IExpression;
// Close <channel>. — signals done; future deliveries drain remaining values then return void.
public sealed record CloseStatement(IExpression Channel, int Line, int Column) : IStatement;

// ── Task results (concurrency slice 4) ────────────────────────────────────────
// "the awaited result of <task>" — yields until the named task completes, then
// returns its result (T / voidable T / T or failure depending on the task body).
public sealed record AwaitedResultExpression(IExpression Task, int Line, int Column) : IExpression;

// ── Pipes ──────────────────────────────────────────────────────────────────────
// A | B — streaming pipe statement (and IExpression so it nests for multi-stage).
// Two branches dispatched at runtime on operand type:
//   RunExpression operands → subprocess stdio wiring (C# Process)
//   FunctionValue operands → channel+task wiring (Cufet stages)
// Multi-stage: left-associative, (A|B)|C = PipeExpression(PipeExpression(A,B),C).
public sealed record PipeExpression(IExpression Left, IExpression Right, int Line, int Column) : IExpression, IStatement;

// output <value>. — producer statement: emit a value to the implicit output stream.
// Only meaningful inside a pipe-producer context (enforced at runtime).
// 'output' is NOT a reserved keyword — contextually recognized by shape.
public sealed record OutputStatement(IExpression Value, int Line, int Column) : IStatement;

// for each <name> from the input: <body> Done.
// Consumer loop: iterates the implicit input stream until it closes.
// 'input' is NOT reserved — contextually recognized in this shape.
public sealed record ForEachFromInputStatement(
    string IteratorName,
    IReadOnlyList<IStatement> Body,
    int Line,
    int Column
) : IStatement
{
    /// <summary>The type said in front of the name, as in `For each text line from the input`. Null when none is.</summary>
    public CufetType? StatedType { get; init; }
}

public sealed record Program(IReadOnlyList<IStatement> Statements);

/// <summary>
/// Whether a parsed program has anything to DO — asked by the two verbs that run one.
/// </summary>
/// <remarks>
/// <para>
/// ★★ Cufet has no `main`: the top-level statements ARE the program. So a file whose top level is
/// nothing but declarations would start and finish having done nothing, and asking for it to be a
/// program is a mistake worth saying out loud rather than a do-nothing binary.
/// </para>
/// <para>
/// ⚠ Asked by `build` and by running a file, and deliberately NOT by `check`. Checking a library
/// is exactly what a library author wants, and a book is compiled as part of whatever pulls it —
/// so the mistake is only ever in asking THIS file to be a program, never in the file.
/// </para>
/// <para>
/// ★ The list below is the executor’s own: every arm it treats as "already hoisted / no runtime
/// action", plus a top-level `Bind`, which declares a function and runs nothing. A declaration
/// kind added later and forgotten here costs a missing refusal, never a wrong one.
/// </para>
/// </remarks>
public static class Runnable
{
    /// <summary>
    /// Whether the program declares things and does nothing.
    /// </summary>
    /// <remarks>
    /// ⚠⚠ <paramref name="spliced"/> is what the BUNDLED BOOKS contributed, and subtracting it is
    /// not optional. `Check` hands back the program with the prelude in it, and this question is
    /// about what the author wrote. It only ever looked right because the prelude happened to hold
    /// nothing but declarations — the first `Define … permanently.` at a book's file scope made
    /// every program on earth look like it had something to run.
    /// </remarks>
    public static bool NothingToRun(Program program, IReadOnlyCollection<IStatement>? spliced = null) =>
        program.Statements
            .Where(s => spliced is null || !spliced.Contains(s))
            .All(IsDeclaration);

    // ★ A `Pull` whose body only declares is a declaration too. A file written inside
    // `Pull a book on collections. … Done.` — so its functions can use the book — runs nothing,
    // and used to be taken for a program: `cufet` ran it, printed nothing and exited 0, where the
    // same declarations written without the pull were refused as a library. `Pull a rabbit` is
    // not here on purpose: it opens a region, which is something the program does.
    private static bool IsDeclaration(IStatement statement) => statement
        is ObjectDefinition
        or InterfaceDefinition
        or GetterDeclaration
        or SetterDeclaration
        or UnmakerDeclaration
        or OperatorOverloadDeclaration
        or CufetAxiomDefinition
        or BindStatement
        || statement is PullStatement pull && pull.Body.All(IsDeclaration);
}

/// <summary>Statement identity by REFERENCE, for a set that must not merge two lookalikes.</summary>
/// <remarks>
/// ★★ A statement is a RECORD, so two of them that read alike are equal by value — and a set
/// built with the default comparer silently merges them. Every caller here is asking "is this the
/// very statement I picked out", which value equality answers wrongly for a file containing the
/// same line twice.
///
/// ⚠ Shared because it is now asked from two places: `Cite` placement, and the book loader's
/// privacy rename, which has to rename EXACTLY the declarations it decided to hide. A second copy
/// would be a second thing to keep in step.
/// </remarks>
internal sealed class ByReference : IEqualityComparer<IStatement>
{
    public static readonly ByReference Instance = new();
    public bool Equals(IStatement? left, IStatement? right) => ReferenceEquals(left, right);
    public int GetHashCode(IStatement statement) =>
        System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(statement);
}

// Whole-tree search, shared by both backends.
//
// ★ WHY REFLECTION rather than a switch with an arm per node: a hand-written walk over ~95 node
// types is a list that goes stale silently, and the failure is invisible — the search returns
// false, the caller concludes the program does not do the thing, and everything still compiles.
// `Judge` proved it: the compiler's hand-written interrupt search was written before Judge existed
// and never grew an arm for it, so a poll inside a judgment was simply not seen.
//
// Both backends ask the same question of the same code here, which is what keeps their answers
// from drifting apart — a divergence the no-divergence rule would otherwise have to catch after
// the fact, at runtime, on a user's program.
public static class AstSearch
{
    // Runs `action` on every node in the tree. The collecting form of Contains — same walk, same
    // reason for it: a hand-written collector that forgets a node type does not fail, it silently
    // collects less, and whatever needed the missing entry crashes somewhere else entirely.
    public static void Visit(object? node, Action<object> action) =>
        Contains(node, n => { action(n); return false; });

    /// <summary>Every statement anywhere in the tree, for declarations that belong to the PROGRAM.</summary>
    /// <remarks>
    /// ★★ A TYPE declaration is program-scope wherever it is written — measured: an object defined
    /// inside a rabbit block is usable after that block closes. A VALUE binding is not, so this is
    /// for the first kind only. Hoisting a nested `Bind` would turn a closure into a free function,
    /// and hoisting a `permanently` local would make it a program-level constant; those sites keep
    /// their narrow walks on purpose.
    ///
    /// ⚠⚠ It lives HERE because the same walk was written by hand THREE times — once in the
    /// checker, once in the interpreter, once in the compiler — and they drifted. Each entered
    /// `PullStatement` and `PullRabbitStatement` and nothing else, so `Define object` inside a
    /// FUNCTION body was registered by none of them: the definition was silently ignored and the
    /// USE failed later with "'square' is not a defined object type — define the object type
    /// first", telling the writer to declare what they had just declared.
    ///
    /// ★ The compiler had already been fixed, and its note says why: its two collectors "were
    /// near-identical hand-written switches that had DRIFTED — this one grew a PullStatement arm
    /// and the other never did". Two more copies of that switch existed; this is the one that
    /// replaces them.
    /// </remarks>
    public static IEnumerable<IStatement> EveryStatement(IEnumerable<IStatement> stmts)
    {
        var found = new List<IStatement>();
        Visit(stmts, node => { if (node is IStatement statement) found.Add(statement); });
        return found;
    }

    public static bool Contains(object? node, Func<object, bool> predicate)
    {
        switch (node)
        {
            // CufetType is a type graph, not program text — nothing is spelled inside one, and it
            // is the one shape in this namespace that can be deep and heavily shared.
            case null or string or CufetType: return false;

            // ★★ A cufet axiom's body is NOT searched — the node itself is offered, its contents are
            // not. What a block holds is not in the program until a `Cite` places it, and every
            // search here answers a question about the program: which types to hoist, which axioms
            // to prepare, whether a `bury` is reachable. Descending would make declaring a block
            // and citing it the same thing, which would leave `Cite` with nothing to do.
            //
            // ⚠ This is why the hoist cannot be trusted to keep an uncited object out of scope on
            // its own: EveryStatement reaches EVERY statement anywhere, and that is exactly its
            // value elsewhere. The exception belongs here, once, rather than at each caller.
            case CufetAxiomDefinition cufetAxiom: return predicate(cufetAxiom);

            case System.Runtime.CompilerServices.ITuple tup:
                for (int i = 0; i < tup.Length; i++)
                    if (Contains(tup[i], predicate)) return true;
                return false;

            case System.Collections.IEnumerable en:
                foreach (var item in en)
                    if (Contains(item, predicate)) return true;
                return false;

            default:
                if (predicate(node)) return true;
                // Keyed on the namespace, not on IExpression/IStatement: not every AST record
                // implements either. ConditionArm and JudgeArm are plain records that HOLD
                // statements, so matching the interfaces walks straight past the body of every
                // `If` and every judgment.
                if (node.GetType().Namespace != typeof(Program).Namespace) return false;
                foreach (var prop in AstShape.PartsOf(node))
                    if (Contains(prop.GetValue(node), predicate)) return true;
                return false;
        }
    }
}
