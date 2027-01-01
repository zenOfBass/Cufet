using Cufet.Lexer;
using System.Globalization;

namespace Cufet.Interpreter;

// CufetType is a value-equality class hierarchy.
// CufetType.Number / .Text / .Fact are canonical singletons for the three scalars.
// All == comparisons use structural / deep equality.
public abstract class CufetType
{
    public static readonly CufetType Number = new NumberType();
    public static readonly CufetType Bits   = new BitsType();
    public static readonly CufetType Text   = new TextType();
    public static readonly CufetType Fact   = new FactType();
    public static readonly CufetType Void   = new VoidType();
    public static readonly CufetType FailureMarker   = new FailureMarkerType();
    public static readonly CufetType ExceptionMarker = new ExceptionMarkerType();

    public abstract override bool Equals(object? obj);
    public abstract override int GetHashCode();

    public static bool operator ==(CufetType? left, CufetType? right)
        => left is null ? right is null : left.Equals(right);
    public static bool operator !=(CufetType? left, CufetType? right)
        => !(left == right);
}

public sealed class NumberType : CufetType
{
    public override bool Equals(object? obj) => obj is NumberType;
    public override int GetHashCode() => typeof(NumberType).GetHashCode();
}

// A bit pattern: unsigned, at most 64 bits wide, and NOT a quantity. Bitwise operations live
// here and are deliberately absent from `number` — doing them on a decimal was the category
// error that made `not 5` come out as -6. There is no implicit conversion either way, so
// `0xFF = 255` is a type error; cross over explicitly with `converted to number` / `converted
// to hex`. Width and display base ride on the VALUE, not the type, so every bits value is
// assignable to every other and this stays a single type.
public sealed class BitsType : CufetType
{
    public override bool Equals(object? obj) => obj is BitsType;
    public override int GetHashCode() => typeof(BitsType).GetHashCode();
}

public sealed class TextType : CufetType
{
    public override bool Equals(object? obj) => obj is TextType;
    public override int GetHashCode() => typeof(TextType).GetHashCode();
}

public sealed class FactType : CufetType
{
    public override bool Equals(object? obj) => obj is FactType;
    public override int GetHashCode() => typeof(FactType).GetHashCode();
}

/// <summary>A foreign pointer: opaque, rabbit-scoped, and never dereferenced implicitly.</summary>
/// <remarks>
/// <para>
/// ★ `address`, not `pointer` — plain English for what it is, where `pointer` is C's word. There is
/// ONE kind, so `char*` and `FILE*` are the same type here: what differs is not the value but what
/// the writer does with it. An earlier draft split "data" from "handles", and that was a mechanism
/// invented where an operation would do.
/// </para>
/// <para>
/// ⚠ There is no address-OF operator, and Cufet never creates one. An address only ever comes back
/// from C and goes back into C, which is why nothing here can be forged and why no layout question
/// exists — a struct is C's idea and struct work happens in C.
/// </para>
/// </remarks>
public sealed class AddressType : CufetType
{
    public static readonly AddressType Instance = new();
    public override bool Equals(object? obj) => obj is AddressType;
    public override int GetHashCode() => typeof(AddressType).GetHashCode();
}

/// <summary>`the term type-c` — a source axiom's hole that takes TEXT and enters it as a NAME.</summary>
/// <remarks>
/// ★ A MARK, not a type a writer can hold: it exists only in an axiom's `given`, and what fills it is
/// plain text. The difference is how the text goes in — as itself, once it has passed the
/// language's identifier check, instead of as a quoted literal. A type of its own would move that
/// refusal from where the name is filled to where it is made, which in the compiler written in Cufet
/// is a few lines apart, at the price of a whole new type (DESIGN *An axiom's text as a value*).
/// </remarks>
public sealed class TermType : CufetType
{
    public static readonly TermType Instance = new();
    public override bool Equals(object? obj) => obj is TermType;
    public override int GetHashCode() => typeof(TermType).GetHashCode();
}

public sealed class SeriesType : CufetType
{
    public CufetType ElementType { get; }
    public SeriesType(CufetType elementType) => ElementType = elementType;
    public override bool Equals(object? obj) => obj is SeriesType s && ElementType == s.ElementType;
    public override int GetHashCode() => HashCode.Combine(typeof(SeriesType), ElementType);
}

/// <summary>
/// `a stash of T` — a suspended execution that hands out T values one at a time.
/// </summary>
/// <remarks>
/// ★ Not a collection. A series HAS its elements; a stash PRODUCES them, one resumption at a time,
/// and cannot be re-read, counted, or indexed. It exists because a value that is expensive or
/// infinite to materialize can still be walked — which is the whole reason `For each` over a
/// user-defined type was not worth building as external iteration.
///
/// ⚠ **One live resumption, resumed in order.** That restriction is what makes the whole feature a
/// per-function transform rather than a whole-program CPS or a copied machine stack — see
/// StashTransform. It is also what lets both backends run the same rewritten AST, so neither needs
/// suspension machinery of its own.
/// </remarks>
public sealed class StashType : CufetType
{
    public CufetType ElementType { get; }
    public StashType(CufetType elementType) => ElementType = elementType;
    public override bool Equals(object? obj) => obj is StashType s && ElementType == s.ElementType;
    public override int GetHashCode() => HashCode.Combine(typeof(StashType), ElementType);
}

/// <summary>`a c-language axiom` — foreign source held as a value, tagged by the language it is in.</summary>
/// <remarks>
/// ★ The tag is part of the TYPE because it names the consumer: a block is consumed by whoever
/// speaks its language, and nothing else may touch it. Two axioms in different languages are
/// different types for the same reason a number and a text are.
///
/// ⚠ The tag can be shortened at a declaration (`Define c-language x as […]`) but never dropped.
/// Inferring it from what happens to be pulled would make a line's meaning depend on scope above
/// it, and break the moment two language books are pulled together.
/// </remarks>
public sealed class AxiomType : CufetType
{
    public string Language { get; }

    /// <summary>What running this axiom gives back, declared where the axiom is written.</summary>
    /// <remarks>
    /// ★★ On the DECLARATION, by the only party who knows. C's type says how many bits arrive and
    /// not what they mean: `isatty` gives an `int` that is really a fact, `fopen` gives a pointer
    /// that is really a handle, `getchar` gives an `int` that is a character or an end. Inferring
    /// from the C would also make the answer depend on the local toolchain — `size_t` is not the
    /// same width everywhere — and would put a C compiler behind `cufet check`, which today needs
    /// no toolchain at all and runs where none can exist (the playground is wasm).
    ///
    /// ★ Null while an axiom says nothing, which is legal to WRITE and refused to RUN. That is
    /// what leaves room for an axiom passed around unrun — a SQL fragment assembled before use —
    /// without inventing a second rule for it now.
    /// </remarks>
    public CufetType? ReturnType { get; }

    /// <summary>What running it takes, when the type is written down rather than inferred.</summary>
    /// <remarks>
    /// ★ Needed the moment an axiom can be PASSED, because two axioms differing only in what they
    /// are handed are different things to call — and a parameter declared `c-language number axiom`
    /// has to say which shape it accepts, or the call site cannot be checked at all.
    ///
    /// ⚠ Empty is a real answer (an axiom taking nothing), not "unknown". A declaration's inferred
    /// type carries the literal's own parameters, so the two agree by construction.
    /// </remarks>
    public IReadOnlyList<CufetType> ParameterTypes { get; }

    public AxiomType(string language, CufetType? returnType = null,
                     IReadOnlyList<CufetType>? parameterTypes = null)
    {
        Language = language;
        ReturnType = returnType;
        ParameterTypes = parameterTypes ?? [];
    }

    public override bool Equals(object? obj) =>
        obj is AxiomType a
        && string.Equals(Language, a.Language, StringComparison.OrdinalIgnoreCase)
        && ReturnType == a.ReturnType
        && ParameterTypes.SequenceEqual(a.ParameterTypes);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(typeof(AxiomType));
        hash.Add(Language.ToLowerInvariant());
        hash.Add(ReturnType);
        foreach (var p in ParameterTypes) hash.Add(p);
        return hash.ToHashCode();
    }
}

public sealed class RecordType : CufetType
{
    // Positional fields: order-sensitive (position is identity).
    public IReadOnlyList<CufetType> PositionalTypes { get; }
    // Named fields: stored sorted by name for order-insensitive structural equality.
    public IReadOnlyList<(string Name, CufetType Type)> NamedFields { get; }

    public RecordType(
        IReadOnlyList<CufetType> positionalTypes,
        IReadOnlyList<(string Name, CufetType Type)> namedFields)
    {
        PositionalTypes = positionalTypes;
        NamedFields     = namedFields.OrderBy(f => f.Name, StringComparer.Ordinal).ToList();
    }

    public override bool Equals(object? obj)
    {
        if (obj is not RecordType other) return false;
        if (PositionalTypes.Count != other.PositionalTypes.Count) return false;
        if (NamedFields.Count     != other.NamedFields.Count)     return false;
        for (int i = 0; i < PositionalTypes.Count; i++)
            if (PositionalTypes[i] != other.PositionalTypes[i]) return false;
        for (int i = 0; i < NamedFields.Count; i++)
            if (NamedFields[i].Name != other.NamedFields[i].Name ||
                NamedFields[i].Type != other.NamedFields[i].Type) return false;
        return true;
    }

    public override int GetHashCode()
    {
        var h = typeof(RecordType).GetHashCode();
        foreach (var t in PositionalTypes)
            h = HashCode.Combine(h, t);
        foreach (var (name, type) in NamedFields)
            h = HashCode.Combine(h, name, type);
        return h;
    }
}

public sealed class FunctionType : CufetType
{
    public IReadOnlyList<CufetType> ParameterTypes { get; }
    public CufetType? ReturnType { get; }   // null = void

    // Which parameter indices (by position) contribute to the return value's rabbit depth.
    // null  = not yet computed (method, or function still being analyzed → depth 0 at call sites).
    // []    = computed; return is always depth-0 (fresh allocation, scalar, global).
    // [i,…] = computed; return depth = max(depth of args at those indices).
    // Not part of type equality — same signature with different depth signatures are still the same type.
    public IReadOnlyList<int>? ReturnDepthSignature { get; set; } = null;

    /// <summary>What the function's body stores into what it was given. See TypeChecker.Stores.cs.</summary>
    /// <remarks>
    /// One object shared by every COPY of this type (ResolveParamType and the rebuilders copy a
    /// function type freely), because it is filled in after the calls that will ask it have been
    /// checked. Not part of equality, as the depth signature is not.
    /// </remarks>
    // ⚠ The setter is internal so that the tree printer the parity tests compare with, which shows
    // every publicly settable property that holds something, leaves it out: it is this checker's
    // working, not part of the tree.
    public StoreSummary Stores { get; internal set; } = new();

    /// <summary>What the parameters are CALLED, when this type came from a declaration.</summary>
    /// <remarks>
    /// <para>
    /// Null wherever a function type was WRITTEN rather than declared — `the number function given
    /// (the number)` names no parameters, and neither does a function arriving through a field or
    /// another call's result. A named argument needs a declaration to name, so a call through one
    /// of those stays positional.
    /// </para>
    /// <para>
    /// ⚠ Not part of equality, for the same reason the depth signature is not: two functions with
    /// the same signature are the same type however they spell their parameters. Folding names into
    /// equality would make `given (the number width)` and `given (the number w)` different types.
    /// </para>
    /// </remarks>
    public IReadOnlyList<string>? ParameterNames { get; set; } = null;

    public FunctionType(IReadOnlyList<CufetType> parameterTypes, CufetType? returnType)
    {
        ParameterTypes = parameterTypes;
        ReturnType = returnType;
    }

    public override bool Equals(object? obj) =>
        obj is FunctionType ft &&
        ReturnType == ft.ReturnType &&
        ParameterTypes.SequenceEqual(ft.ParameterTypes);

    public override int GetHashCode()
    {
        var h = HashCode.Combine(typeof(FunctionType), ReturnType);
        foreach (var pt in ParameterTypes)
            h = HashCode.Combine(h, pt);
        return h;
    }
}

// Nominal type — equality by name only. Fields/methods/getters/setters carried for lookup; not part of equality.
public sealed class ObjectType : CufetType
{
    public string Name { get; }
    public IReadOnlyList<CufetType> PositionalTypes { get; }
    public IReadOnlyList<(string FieldName, CufetType FieldType)> NamedFields { get; }
    public IReadOnlyList<(string MethodName, FunctionType Signature)> Methods { get; }
    // Slice 6 — getters: computed properties accessed with field syntax.
    public IReadOnlyList<(string GetterName, CufetType ReturnType)> Getters { get; }
    // Slice 6 — setters: intercepting writes; body is void/infallible.
    public IReadOnlyList<(string SetterName, CufetType ParamType, string ParamName)> Setters { get; }
    // Slice 7 — named constructors: free functions registered with the type via 'making a <type>'.
    public IReadOnlyList<string> Constructors { get; }
    // Slice 8 — destructor: the name of the 'Bind unmaking a <type>' declaration, if any.
    public string? Unmaker { get; }
    // Slice 4 — embedding: null means no embed; non-null is the embedded type name (handle).
    public string? EmbeddedTypeName { get; }
    // Slice 5 — conformance: interface names declared with "with <interface>" or "and <interface>".
    public IReadOnlyList<string> ConformedInterfaces { get; }
    // Fields declared `the permanently <type> <name>` — settable at construction, never after.
    // A NAME set rather than a flag folded into NamedFields, which is read in ~98 places; a
    // name-keyed set cannot fall out of step with the field list the way a parallel list could.
    // Not part of equality — ObjectType is nominal, and permanence is a property of the one
    // declaration that named the type.
    public IReadOnlySet<string> PermanentFields { get; }

    /// <summary>The blanks FILLED at a use site — `a stack of number` carries one.</summary>
    /// <remarks>
    /// ★ Transient. The checker resolves a parameterized shell into a concrete definition named for
    /// its filling (`stack of number`), so by the time either backend sees a type there are no
    /// arguments left to carry — monomorphization in the front end, the way stashes lower before
    /// the backends and interface parameters specialize per conformer. They ARE part of equality
    /// even so: two unresolved shells that differ only in their filling are different types, and
    /// nominal-by-name alone would call them the same.
    /// </remarks>
    public IReadOnlyList<CufetType> TypeArguments { get; }

    public ObjectType(
        string name,
        IReadOnlyList<CufetType> positionalTypes,
        IReadOnlyList<(string FieldName, CufetType FieldType)> namedFields,
        IReadOnlyList<(string MethodName, FunctionType Signature)> methods,
        IReadOnlyList<(string GetterName, CufetType ReturnType)>? getters = null,
        IReadOnlyList<(string SetterName, CufetType ParamType, string ParamName)>? setters = null,
        string? embeddedTypeName = null,
        IReadOnlyList<string>? conformedInterfaces = null,
        IReadOnlyList<string>? constructors = null,
        string? unmaker = null,
        IReadOnlyList<string>? permanentFields = null,
        IReadOnlyList<CufetType>? typeArguments = null)
    {
        TypeArguments      = typeArguments ?? [];
        Name               = name;
        PermanentFields    = permanentFields is null ? [] : new HashSet<string>(permanentFields, StringComparer.Ordinal);
        PositionalTypes    = positionalTypes;
        NamedFields        = namedFields.OrderBy(f => f.FieldName, StringComparer.Ordinal).ToList();
        Methods            = methods;
        Getters            = getters ?? [];
        Setters            = setters ?? [];
        Constructors       = constructors ?? [];
        Unmaker            = unmaker;
        EmbeddedTypeName   = embeddedTypeName;
        ConformedInterfaces = conformedInterfaces ?? [];
    }

    public override bool Equals(object? obj) => obj is ObjectType o && o.Name == Name;
    public override int GetHashCode() => HashCode.Combine(typeof(ObjectType), Name);
}

// Nominal interface type — equality by name only. Used as parameter/return type in annotations.
public sealed class InterfaceType : CufetType
{
    public string Name { get; }
    public InterfaceType(string name) => Name = name;
    public override bool Equals(object? obj) => obj is InterfaceType i && i.Name == Name;
    public override int GetHashCode() => HashCode.Combine(typeof(InterfaceType), Name);
}

// The type of the literal void value. void widens to voidable T for any T.
public sealed class VoidType : CufetType
{
    public override bool Equals(object? obj) => obj is VoidType;
    public override int GetHashCode() => typeof(VoidType).GetHashCode();
}

// a voidable T — holds T, or void. T widens to voidable T; void widens to voidable T.
// voidable T does NOT collapse to T without a checked narrowing branch.
//
// ★ A VOIDABLE NEVER NESTS, and that is enforced here rather than remembered everywhere else.
// `voidable voidable T` IS `voidable T`: there is one absent value, so a second layer of "or
// nothing" adds no state a program could observe — which is why a lookup on a voidable-valued map
// already returns a flat answer and asks you to use `has key` when the distinction matters.
//
// Normalizing in the constructor collapses any depth by induction (each layer sees an already-flat
// inner). It is done here because the invariant is load-bearing downstream: the compiler's
// EmitAsType passes an already-voidable value straight through, which is correct only if no outer
// layer exists to wrap it into. Before this, `Define the voidable voidable number x as <voidable>.`
// type-checked, ran interpreted, passed `check --native`, and then failed at gcc with a cvd_inner
// handed to a cvd_outer — the check-passes-then-gcc-dies class the no-divergence rule forbids.
public sealed class VoidableType : CufetType
{
    public CufetType Inner { get; }
    public VoidableType(CufetType inner) => Inner = inner is VoidableType v ? v.Inner : inner;
    public override bool Equals(object? obj) => obj is VoidableType v && Inner == v.Inner;
    public override int GetHashCode() => HashCode.Combine(typeof(VoidableType), Inner);
}

// map from K to V — homogeneous, reference-typed. Keys must be value types (text, number, fact).
public sealed class MapType : CufetType
{
    public CufetType KeyType   { get; }
    public CufetType ValueType { get; }
    public MapType(CufetType keyType, CufetType valueType) { KeyType = keyType; ValueType = valueType; }
    public override bool Equals(object? obj) => obj is MapType m && KeyType == m.KeyType && ValueType == m.ValueType;
    public override int GetHashCode() => HashCode.Combine(typeof(MapType), KeyType, ValueType);
}

// set of T — membership without a value.
//
// ★★ A SET IS A MAP WITH THE VALUE REMOVED, and that is how it is stored: everything about keys —
// which types may be one, how they hash, that iteration is in INSERTION order and both backends
// agree on it — is the map's answer, already settled and already tested. What a set adds is a TYPE,
// so a program says what it means and error messages say it back.
//
// ⚠ Distinct from MapType on purpose rather than sugar over it. There is no unit type to put in the
// value slot, so sugar would have to store a placeholder number — which is exactly the workaround
// `dijkstra.cufe` hand-rolled — and every message would name a value nobody wrote.
public sealed class SetType : CufetType
{
    public CufetType ElementType { get; }
    public SetType(CufetType elementType) => ElementType = elementType;
    public override bool Equals(object? obj) => obj is SetType s && ElementType == s.ElementType;
    public override int GetHashCode() => HashCode.Combine(typeof(SetType), ElementType);
}

// readable stream of T — stateful, reference-typed I/O channel for incremental reading.
// Currently only readable stream of text is supported (stdin, file-for-reading).
public sealed class ReadableStreamType : CufetType
{
    public CufetType ElementType { get; }
    public ReadableStreamType(CufetType elementType) => ElementType = elementType;
    public override bool Equals(object? obj) => obj is ReadableStreamType s && ElementType == s.ElementType;
    public override int GetHashCode() => HashCode.Combine(typeof(ReadableStreamType), ElementType);
}

// writable stream of T — stateful, reference-typed I/O channel for incremental writing.
// Currently only writable stream of text is supported (file-for-writing).
public sealed class WritableStreamType : CufetType
{
    public CufetType ElementType { get; }
    public WritableStreamType(CufetType elementType) => ElementType = elementType;
    public override bool Equals(object? obj) => obj is WritableStreamType s && ElementType == s.ElementType;
    public override int GetHashCode() => HashCode.Combine(typeof(WritableStreamType), ElementType);
}

// rabbit — an explicit block-scoped memory region. Flows downward only (may be passed as a
// parameter, never returned). Reference-typed values created in the rabbit's With block live in
// its region and are freed at Done. In the interpreter (GC-backed) this is a semantic boundary;
// the native backend implements the physical arena.
public sealed class RabbitType : CufetType
{
    public static readonly RabbitType Instance = new();
    public override bool Equals(object? obj) => obj is RabbitType;
    public override int GetHashCode() => typeof(RabbitType).GetHashCode();
}

// Type of the iterator variable in "for each X in map" — pseudo-record with 'key' and 'value' fields.
public sealed class MappingType : CufetType
{
    public CufetType KeyType   { get; }
    public CufetType ValueType { get; }
    public MappingType(CufetType keyType, CufetType valueType) { KeyType = keyType; ValueType = valueType; }
    public override bool Equals(object? obj) => obj is MappingType m && KeyType == m.KeyType && ValueType == m.ValueType;
    public override int GetHashCode() => HashCode.Combine(typeof(MappingType), KeyType, ValueType);
}

// The type of a bare 'a failure "..."' literal, and of 'the failure' inside a handler (a fixed
// pseudo-record exposing 'message' (text) and 'category' (voidable text); see InferRecordNamedAccess).
public sealed class FailureMarkerType : CufetType
{
    public override bool Equals(object? obj) => obj is FailureMarkerType;
    public override int GetHashCode() => typeof(FailureMarkerType).GetHashCode();
}

// a T or failure — holds T, or a failure. The richer sibling of voidable T (which carries no
// "why"). T widens to "T or failure"; a bare failure widens to "T or failure" for any T.
// "T or failure" does NOT collapse to T except inside a Try block's success path, via
// 'but on failure <default>', or via 'or pass the failure off'.
public sealed class FailureType : CufetType
{
    public CufetType Inner { get; }
    public FailureType(CufetType inner) => Inner = inner;

    /// <summary>`void or failure` — nothing when it works, a failure when it does not.</summary>
    /// <remarks>
    /// ★ The one fallible type with no value on its success path, so a call to it is made for its
    /// EFFECT: a statement, never an operand. Everywhere else a null return type is what says "void",
    /// and this is the one void that needed a type to hang "or failure" on.
    /// </remarks>
    public bool IsVoid => Inner is VoidType;

    public static bool IsVoidOrFailure(CufetType? t) => t is FailureType { IsVoid: true };

    public override bool Equals(object? obj) => obj is FailureType f && Inner == f.Inner;
    public override int GetHashCode() => HashCode.Combine(typeof(FailureType), Inner);
}

// The type of 'the exception' binding inside an 'In case of exception' handler block.
// Exposes only 'message' (text) via record-style access.
public sealed class ExceptionMarkerType : CufetType
{
    public override bool Equals(object? obj) => obj is ExceptionMarkerType;

    public override int GetHashCode() => typeof(ExceptionMarkerType).GetHashCode();
}

// book '<name>' — a bundled standard-library capability bag. Singleton; no state.
// Members are either FunctionType (callable via 'of') or scalar types (constants read via 's).
// Equality is by name only.
// IntroducedTypes: type names this book registers into the pulling scope (e.g. "matrix" → MatrixType).
public sealed class BookType : CufetType
{
    public string Name { get; }
    public IReadOnlyList<(string MemberName, CufetType MemberType)> Members { get; }
    public IReadOnlyDictionary<string, CufetType> IntroducedTypes { get; }

    public BookType(string name,
        IReadOnlyList<(string MemberName, CufetType MemberType)> members,
        IReadOnlyDictionary<string, CufetType>? introducedTypes = null)
    {
        Name           = name;
        Members        = members;
        IntroducedTypes = introducedTypes
            ?? new Dictionary<string, CufetType>(StringComparer.OrdinalIgnoreCase);
    }

    public CufetType? FindMember(string memberName) =>
        Members.FirstOrDefault(m => string.Equals(m.MemberName, memberName, StringComparison.OrdinalIgnoreCase)).MemberType;

    public override bool Equals(object? obj) => obj is BookType b && b.Name == Name;
    public override int GetHashCode() => HashCode.Combine(typeof(BookType), Name);
}

// matrix — a 2D numeric grid introduced by the 'collections' book.
// Reference-typed (always). Scope-local nameable/constructable (requires pulling 'collections').
// Values travel freely once created. Singleton type identity (all matrices share one type).
public sealed class MatrixType : CufetType
{
    public static readonly MatrixType Instance = new();
    public override bool Equals(object? obj) => obj is MatrixType;
    public override int GetHashCode() => typeof(MatrixType).GetHashCode();
}

/// <summary>A mutable buffer of characters — `text`’s companion, from the `collections` book.</summary>
/// <remarks>
/// <para>
/// ★★ MUTABILITY is the whole distinction, not byte access. `text` is an immutable value, so
/// building one a piece at a time is quadratic — each join rebuilds the whole string. This is the
/// thing you build in, converted to `text` once at the end, which is what turns O(n²) into O(n).
/// </para>
/// <para>
/// ★ It follows COLLECTION conventions rather than text ones: Insert, Remove, item n of, the
/// number of, For each. Treat it like an array. It deliberately grows no parallel copy of text’s
/// API — the moment it does, the split stops meaning anything and a reader is back to asking
/// which of the two they are holding.
/// </para>
/// <para>
/// ⚠ Reference-typed and region-allocated, like a series or a map: freed with its rabbit.
/// </para>
/// </remarks>
public sealed class ChaseType : CufetType
{
    public static readonly ChaseType Instance = new();
    public override bool Equals(object? obj) => obj is ChaseType;
    public override int GetHashCode() => typeof(ChaseType).GetHashCode();
}

// channel of T — unbounded, buffered, cooperative channel. Reference-typed.
// Deep-copies values at send; delivery yields if empty-and-open; void if empty-and-closed.
public sealed class ChannelType : CufetType
{
    public CufetType ElementType { get; }
    public ChannelType(CufetType elementType) => ElementType = elementType;
    public override bool Equals(object? obj) => obj is ChannelType c && ElementType == c.ElementType;
    public override int GetHashCode() => HashCode.Combine(typeof(ChannelType), ElementType);
}

// Handle for a named task (slice 4). Holds the task's inferred result type.
// Bound in scope when 'Have rabbit start a task as <name>:' is processed.
// 'the awaited result of <name>' resolves this to ResultType.
public sealed class TaskHandleType : CufetType
{
    public CufetType? ResultType { get; }
    public TaskHandleType(CufetType? resultType) => ResultType = resultType;
    public override bool Equals(object? obj) => obj is TaskHandleType t && ResultType == t.ResultType;
    public override int GetHashCode() => HashCode.Combine(typeof(TaskHandleType), ResultType);
}

// (A or B or C) — a union type; null Cases = open (the all-types union).
// voidable T is the preferred surface form of (T or void) — (T or void) normalizes to VoidableType(T).
// Operations on an un-narrowed union value that require a known type → static error.
public sealed class UnionType : CufetType
{
    // null = open union (all types). Non-null = closed union with the listed cases.
    public IReadOnlyList<CufetType>? Cases { get; }
    public static readonly UnionType Open = new(null);
    public UnionType(IReadOnlyList<CufetType>? cases) => Cases = cases;
    public override bool Equals(object? obj)
    {
        if (obj is not UnionType u) return false;
        if (Cases == null && u.Cases == null) return true;
        if (Cases == null || u.Cases == null) return false;
        return Cases.SequenceEqual(u.Cases);
    }
    public override int GetHashCode()
    {
        if (Cases == null) return typeof(UnionType).GetHashCode();
        var h = typeof(UnionType).GetHashCode();
        foreach (var c in Cases) h = HashCode.Combine(h, c);
        return h;
    }
}

// ★ IsPulledModule marks a binding made by `Pull`. A pulled module is a lexical CAPABILITY, not
// a local — it is in scope for everything written in that block, functions included — so it
// survives into a detached body where ordinary data does not. This used to be answered by
// "is its type a BookType", which meant BOOKS survived and a writer's own module did not; the
// two are the same thing now, and the flag says what was actually meant.
// Judged: a judgment's `it`, whose reads carry the type their arm gives it (VariableReference.NarrowedType).
public record TypeInfo(CufetType Type, IExpression EstablishingExpr, int EstablishingLine, bool Permanent = false, int RabbitDepth = 0, bool IsParameter = false, bool IsPulledModule = false, bool Judged = false, bool OfItsBlock = false)
{
    /// <summary>A `permanently` constant every body may read: the program's, not a block's own.</summary>
    public bool Shared => Permanent && !OfItsBlock;

    /// <summary>Its own number, kept by every copy of it: what the region rules know a name by.</summary>
    internal int Serial { get; } = System.Threading.Interlocked.Increment(ref _serials);
    private static int _serials;
    /// <summary>The number the last one made was given.</summary>
    internal static int LastSerial => System.Threading.Volatile.Read(ref _serials);
    /// <summary>A number of its own for something that is no name, so that what was made before it and what is
    /// made after it can be told apart.</summary>
    internal static int TakeSerial() => System.Threading.Interlocked.Increment(ref _serials);
}

// Line/Column point at the violation — the position the message's "Here on line N" sentence
// names. They are 0 only for the rare error with no AST node to blame; a diagnostic consumer
// treats 0 as "no position" and falls back to the top of the file.
// Not sealed: StashUnsupportedException is one of these. A shape the state machine cannot lower is
// a fact about the program, reported where and how every other such fact is, and every caller that
// already handles a type error handles it with no change.
public class TypeException : Exception
{
    public int Line { get; }
    public int Column { get; }

    public TypeException(string message) : base(message) { }

    public TypeException(string message, int line, int column) : base(message)
    {
        Line = line;
        Column = column;
    }
}

public sealed partial class TypeChecker
{
    // What the check found that is worth saying but is not a reason to stop. An error is still
    // thrown; this is only ever added to. Read it after Check returns.
    public DiagnosticBag Diagnostics { get; } = new();

    // Scope chain: [0] = global scope, [^1] = innermost current scope.
    // Every Done.-bounded block (if/while/for/try) pushes a scope on entry and pops on exit.
    // Function bodies replace the whole chain (see CheckBind/CheckMethodBody).
    private readonly List<Dictionary<string, TypeInfo>>      _scopes        = [new()];
    // Parallel type-name scope chain — book-introduced types (e.g. "matrix") registered here
    // when a type-introducing book is pulled. Same push/pop pattern as _scopes.
    private readonly List<Dictionary<string, CufetType>>     _typeScopes    = [new()];
    private readonly Dictionary<string, ObjectType>          _objectDefs    = new();

    /// <summary>The program being checked, for the one rule that is not local to a statement.</summary>
    private Program? _wholeProgram;

    /// <summary>Per type, the fields it gives a default for — `the number age with default 0`.</summary>
    /// <remarks>
    /// ★ A side table rather than a property on ObjectType, which is rebuilt in several places
    /// (WithMethods, the generic fillings) — each of those would have to remember to carry it, and
    /// the one that forgot would silently lose every default on that type. Keyed by type NAME,
    /// which is what survives a rebuild.
    /// </remarks>
    private readonly Dictionary<string, IReadOnlyList<(string Name, IExpression Value)>> _fieldDefaults
        = new(StringComparer.Ordinal);

    /// <summary>
    /// What each module carries, as <c>module → (short name → lifted name)</c>. Filled by
    /// <see cref="ModuleTypeLifting"/> before the hoist; read at a pull, to put the short names back
    /// in scope for the length of the block.
    /// </summary>
    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _moduleCarriedTypes =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();

    /// <summary>
    /// The interface that says "this can be pulled" — and says nothing else.
    /// </summary>
    /// <remarks>
    /// ★★ A MARKER, deliberately, and it is expected to stay one until something real asks
    /// otherwise. Inventing a method for it now would mean guessing at a contract no conformer has
    /// asked for, and a contract is the hardest thing in a language to loosen once things depend on
    /// it. `module` is what makes a book, a rabbit and a writer's own object the same kind of thing;
    /// requiring anything of them beyond "you may be pulled" is a separate decision that has to earn
    /// itself.
    ///
    /// Built in rather than written, because every program would otherwise have to declare it — and
    /// because an interface with an empty body does not currently parse.
    /// </remarks>
    public const string ModuleInterface = "module";

    /// <summary>
    /// A module that owns NO LIFETIME — what another language would have made a header file.
    /// A subtype of <see cref="ModuleInterface"/>: every book is a module.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★★ **Lifetime is the whole of the difference, settled 2026-09-17.** A module may own a
    /// region; a book may not. A `rabbit` is the only thing that owns one today, and it is the only
    /// bundled thing still marked `with module`; letting a writer declare one is a design mountain.
    /// </para>
    /// <para>
    /// ⚠ This used to read *"a module you CONSULT rather than one you hold"*, and that is how the
    /// two SPELLINGS read — it is not the rule that decides which one a thing is. It cannot be:
    /// `collections` and `blueprints` are books that hand out types you make values of and hold.
    /// Every other candidate was measured and collapsed by being already true of both.
    /// </para>
    /// <para>
    /// ★ Not a second mechanism. Headers and modules are one thing here, and `book` is the narrower
    /// job rather than a separate kind — which is why `IsModuleConformer` accepts either marker and
    /// nothing downstream of a pull has to know which it got.
    /// </para>
    /// </remarks>
    public const string BookInterface = "book";

    /// <summary>
    /// A module that OWNS A REGION — `Pull` one and its block is an arena scope.
    /// A subtype of <see cref="ModuleInterface"/>: every region is a module.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★★ **This is the other side of the 2026-09-17 line.** A module MAY own a lifetime and a
    /// book may not — but "may" is permission, not fact, and until this marker existed nothing
    /// said which modules DO. `rabbit` was the only region in the language and got there by being
    /// a special AST node, so the power existed and the door to it did not.
    /// </para>
    /// <para>
    /// ★ The word is the one the project already uses. DESIGN and REFERENCE say "region" 26 times
    /// between them for exactly this concept, and it is free — not a keyword, and not an
    /// identifier anywhere in the corpus. Contextual like `module` and `book`: it is a name in a
    /// conformance list, so it costs no reserved word.
    /// </para>
    /// </remarks>
    public const string RegionInterface = "region";

    private readonly Dictionary<string, InterfaceDefinition> _interfaceDefs = new()
    {
        [ModuleInterface] = new InterfaceDefinition(ModuleInterface, [], 0, 0),
        [BookInterface]   = new InterfaceDefinition(BookInterface, [], 0, 0),
        [RegionInterface] = new InterfaceDefinition(RegionInterface, [], 0, 0),
    };

    /// <summary>Whether an object claims to be pullable at all — as a module, a book, or a region.</summary>
    public static bool IsModuleConformer(IReadOnlyList<string> conformed) =>
        conformed.Contains(ModuleInterface, StringComparer.OrdinalIgnoreCase)
        || conformed.Contains(BookInterface, StringComparer.OrdinalIgnoreCase)
        || conformed.Contains(RegionInterface, StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether an object claims to be the kind that owns no lifetime.</summary>
    public static bool IsBookConformer(IReadOnlyList<string> conformed) =>
        conformed.Contains(BookInterface, StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether pulling this object opens a region — an arena scope closed by its `Done.`</summary>
    public static bool IsRegionConformer(IReadOnlyList<string> conformed) =>
        conformed.Contains(RegionInterface, StringComparer.OrdinalIgnoreCase);

    /// <summary>Free functions whose bodies contain a `bury`, so calling one yields a stash.</summary>
    private readonly HashSet<string> _buryingFunctions = new(StringComparer.Ordinal);

    /// <summary>
    /// Methods whose bodies contain a `bury`, by owning type and method name.
    /// </summary>
    /// <remarks>
    /// ⚠ Kept apart from <see cref="_buryingFunctions"/> rather than folded in, because that set is
    /// keyed on a BARE name and a method name is only unique within its type. Two types may each
    /// have a `ticks`, one burying and one not, and a single name-keyed set would answer for both.
    /// </remarks>
    private readonly HashSet<(string Type, string Method)> _buryingMethods = new();

    /// <summary>
    /// What a burying method's locals are recorded under, and what its machine is built for.
    /// </summary>
    /// <remarks>
    /// The apostrophe-s is deliberate: it is how Cufet already spells possession, and no identifier
    /// can contain one, so a method's key can never collide with a free function's name.
    /// </remarks>
    internal static string StashMethodKey(string owner, string method) => $"{owner}'s {method}";

    /// <summary>
    /// A method's signature, with a burying one's return type wrapped in the stash it hands back.
    /// </summary>
    /// <remarks>
    /// ★ The same rule free functions get, in the same place — the SIGNATURE. `cast ticks on (clock)`
    /// then infers `stash of number` through ordinary call inference, with nothing special at the
    /// call site, because the difference really does live in the declaration.
    /// </remarks>
    private FunctionType MethodSignature(BindStatement method, string owner)
    {
        var paramTypes = method.Parameters.Select(p => p.Type).ToList();
        var paramNames = method.Parameters.Select(p => p.Name).ToList();
        if (!BuriesValues(method))
            return new FunctionType(paramTypes, method.ReturnType) { ParameterNames = paramNames };

        if (method.ReturnType == null)
            throw TypeError(
                $"'{method.Name}' buries values, so it has to say what kind",
                null, method.Line, method.Column,
                $"declare '{method.Name}' as void when it buries",
                "A burying method's declared type is the type of what it buries: "
                + $"'Bind number to {method.Name}' hands back a stash of number.");

        _buryingMethods.Add((owner, method.Name));
        return new FunctionType(paramTypes, new StashType(method.ReturnType)) { ParameterNames = paramNames };
    }

    /// <summary>
    /// The types StashTransform cannot work out for itself — every local's type, and every
    /// for-each source's. Filled while checking a burying body; read once, after checking.
    /// </summary>
    private readonly StashFacts _stashFacts = new();

    /// <summary>
    /// Every `For each &lt;name&gt; in &lt;stash&gt;` met while checking, and the drain loop it stands
    /// for — keyed on the loop NODE, because two loops can share a line and column no more than two
    /// statements can, but a rewrite needs the node itself to swap.
    /// </summary>
    private readonly Dictionary<ForEachStatement, IStatement> _stashDrains =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>Parameterized definitions, by name — templates awaiting a filling.</summary>
    /// <remarks>
    /// ★ Held apart from <c>_objectDefs</c> deliberately: a template is not a type. `stack` alone
    /// names nothing a value can have, and only `stack of number` does — so the template never
    /// reaches type resolution, and asking for `a stack` without a filling is an ordinary
    /// unknown-type error rather than a half-formed type leaking into inference.
    /// </remarks>
    private readonly Dictionary<string, ObjectDefinition> _genericObjectDefs = new(StringComparer.Ordinal);

    /// <summary>What each filling was filled FROM — `stack of number` is `stack` with `number`.</summary>
    /// <remarks>
    /// ★ A resolved filling is just a type with a long name, so this is the only way back to its
    /// parts — which a call needs when a function takes `the stack of element s` and has to read
    /// `element` off a `stack of number`.
    /// </remarks>
    private readonly Dictionary<string, (string Template, IReadOnlyList<CufetType> Arguments)> _fillingArguments =
        new(StringComparer.Ordinal);

    /// <summary>Instantiations already built, keyed by their filled-in name (`stack of number`).</summary>
    private readonly Dictionary<string, ObjectDefinition> _instantiated = new(StringComparer.Ordinal);

    // The definition that WON for each type name. Only it is checked; a superseded one is dead
    // code, and checking dead code against a shape it never had is how a correct line gets blamed.
    private readonly Dictionary<string, ObjectDefinition> _winningDefinition = new(StringComparer.Ordinal);

    /// <summary>Functions leaving a blank, by name, with the blanks their signature named.</summary>
    private readonly Dictionary<string, (BindStatement Bind, List<string> Blanks)> _genericFunctions =
        new(StringComparer.Ordinal);

    /// <summary>Filled-in functions already built, keyed by their filled-in name (`unique of text`).</summary>
    private readonly Dictionary<string, BindStatement> _instantiatedFunctions = new(StringComparer.Ordinal);

    // Which call filled each generic, so a refusal in the filled body can be reported where the
    // fix goes. Carried into the child checker, which is the one that actually checks the body.
    private Dictionary<string, (int Line, int Column, string Name, string Filling, string Verb)>
        _instantiationOrigin = new(StringComparer.Ordinal);

    // Where a generic OBJECT is being filled, while it is being filled. An object's blanks are
    // filled during type RESOLUTION, which has no call site to carry — so the one place that does
    // know (the `a new holder of text { … }` literal) leaves it here for Instantiate to read.
    //
    // ⚠ Null is a real answer: a filling reached through a written type annotation or a parameter
    // has no literal, and then nothing is re-anchored — which is what happened everywhere before.
    private (int Line, int Column)? _fillingSite;

    /// <summary>The same object type with a different method list — ObjectType is immutable.</summary>
    private static ObjectType WithMethods(
        ObjectType ot, IReadOnlyList<(string MethodName, FunctionType Signature)> methods) =>
        new(ot.Name, ot.PositionalTypes, ot.NamedFields, methods,
            ot.Getters.ToList(), ot.Setters.ToList(),
            ot.EmbeddedTypeName, ot.ConformedInterfaces, ot.Constructors, ot.Unmaker,
            ot.PermanentFields.ToList());

    /// <summary>Methods leaving a blank, keyed by (owning type, method name).</summary>
    private readonly Dictionary<(string Owner, string Method), (BindStatement Bind, List<string> Blanks)>
        _genericMethods = new();

    /// <summary>Filled-in methods, by owning type — spliced back onto its definition.</summary>
    private readonly Dictionary<string, Dictionary<string, BindStatement>> _instantiatedMethods =
        new(StringComparer.Ordinal);

    // How many times the check has been re-run to splice in filled-in definitions. One re-run is
    // the normal case; the cap turns an endlessly self-filling template into a clean refusal.
    // ★ `unto stack of number` — a member attached to ONE filling, and not to its siblings. It
    // cannot be merged at the hoist the way a template's or a plain object's is, because the type
    // it names does not exist yet: a filling comes into being when something asks for it. So it is
    // held here and applied by Instantiate, at the moment that type is made.
    //
    // ⚠ A filling nobody asks for is never instantiated, so members held for it are never applied
    // — the same silence a template used nowhere gets, and for the same reason.
    private readonly Dictionary<string, List<BindStatement>>     _untoFillingMethods = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<GetterDeclaration>> _untoFillingGetters = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<SetterDeclaration>> _untoFillingSetters = new(StringComparer.Ordinal);

    private int _instantiationDepth;
    private const int MaxInstantiationDepth = 16;

    /// <summary>
    /// The burying function whose body is being checked right now, or null. Set only for the
    /// function's OWN body: a nested `Bind` or lambda clears it, because its locals belong to that
    /// function and never reach the enclosing one's state machine.
    /// </summary>
    private string? _recordingStashFn;

    /// <summary>
    /// Does this function's OWN body bury? Nested functions are excluded deliberately — a lambda or
    /// inner `Bind` that buries is its own stash-producer, and letting its `bury` leak outward would
    /// make the enclosing function a generator by accident.
    /// </summary>
    /// <remarks>
    /// The walk itself lives in StashTransform, which needs the identical boundary when it decides
    /// whether a statement has to be linearized. One rule, stated once.
    /// </remarks>
    private static bool BuriesValues(BindStatement bind) => StashTransform.ContainsBury(bind.Body);

    /// <summary>
    /// Notes a local's type for the state machine, and refuses a name that means two things.
    /// </summary>
    /// <remarks>
    /// ★ Linearizing a body FLATTENS its scopes — a local declared inside a loop or an arm ends up a
    /// function-wide slot — so two sibling blocks that each declare `x` at different types would
    /// collide in one slot. Cufet already requires `a shadow` to reuse a name from an ENCLOSING
    /// scope (refused outright below); this catches the sibling case, which is legal everywhere else.
    /// </remarks>
    private void RecordStashLocal(string name, CufetType type, int line, int column)
    {
        if (_recordingStashFn == null) return;
        var key = (_recordingStashFn, name);
        if (_stashFacts.Locals.TryGetValue(key, out var already) && already != type)
            throw TypeError(
                $"'{name}' means a {FormatType(already)} in one part of '{_recordingStashFn}' and a {FormatType(type)} in another",
                "A burying function keeps its locals in one place, so a name can only mean one type there",
                line, column,
                $"use '{name}' for two different types inside a burying function",
                "Rename one of them.");
        _stashFacts.Locals[key] = type;
    }
    // Active narrowings: variable name → narrowed type (set inside checked branches).
    // What a test proved of each variable, by the variable's own number — see TypeChecker.Narrowing.
    private readonly Dictionary<int, CufetType>              _narrowed      = new();

    // Read-only views of the two nominal-name tables, for consumers that run AFTER Check and need
    // to know which words in the program name a type — the semantic-token producer is the one that
    // does. Both are filled by Pass1Hoist and never cleared, so they describe the whole program.
    public IReadOnlyDictionary<string, ObjectType>          ObjectDefinitions    => _objectDefs;
    public IReadOnlyDictionary<string, InterfaceDefinition> InterfaceDefinitions => _interfaceDefs;

    /// <summary>The shorthands the program declared — gone from the program the backends are handed.</summary>
    public IReadOnlySet<string> ShorthandNames => _shorthandNames;
    private IReadOnlySet<string> _shorthandNames = new HashSet<string>();

    // Registered operator overload return types: (typeName, op) → return type (T or FailureType(T)).
    // Populated by Pass2CheckOverloads before any expression type-checking begins.
    // Keyed on the ORDERED pair: `vec2 * number` and `number * vec2` are different entries.
    private readonly Dictionary<(string Left, string Right, TokenType Op), CufetType> _overloadReturnTypes = new();

    /// <summary>The name an operand type is keyed under in the overload table, or null when it
    /// is a shape that cannot appear in one.</summary>
    private static string? OperandTypeName(CufetType? t) => t switch
    {
        ObjectType ot => ModuleTypeLifting.DisplayName(ot.Name),
        NumberType    => "number",
        TextType      => "text",
        FactType      => "fact",
        BitsType      => "bits",
        _             => null,
    };

    // ── Scope chain helpers ────────────────────────────────────────────────
    // The current (innermost) scope.
    private Dictionary<string, TypeInfo> Scope => _scopes[^1];

    // Walk from innermost to outermost; return the first matching TypeInfo.
    private bool TryLookup(string name, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TypeInfo ti)
    {
        for (int i = _scopes.Count - 1; i >= 0; i--)
            if (_scopes[i].TryGetValue(name, out ti)) return true;
        ti = default!;
        return false;
    }

    /// <summary>
    /// The name in scope nearest `name`, within two edits, or null. Innermost scope first, and the
    /// first found wins a tie, so the Cufet-written checker (`nearest-name-in-scope`) can match it
    /// word for word.
    /// </summary>
    private string? NearestNameInScope(string name)
    {
        string? best = null;
        var bestDistance = 3;
        for (int i = _scopes.Count - 1; i >= 0; i--)
            foreach (var key in _scopes[i].Keys)
            {
                var distance = Levenshtein(key, name);
                if (distance < bestDistance) { bestDistance = distance; best = key; }
            }
        return best;
    }

    /// <summary>
    /// The type nearest `name`, within two edits, or null: the language's own words, then the program's
    /// objects, interfaces and shorthands in the order they are written. The first found wins a tie, so
    /// the Cufet-written checker (`nearest-type-name`) can match it word for word.
    /// </summary>
    /// <remarks>⚠ Only names a program can write as they stand: a filling is `stack of number` and a
    /// carried type `point in shapes`, and a bundled book's layer is an object nobody wrote.</remarks>
    private string? NearestTypeName(string name)
    {
        string? best = null;
        var bestDistance = 3;
        foreach (var known in new[] { "number", "text", "fact", "bits" }
                     .Concat(_winningDefinition.Keys)
                     .Concat(_interfaceDefs.Where(i => i.Value.Line > 0).Select(i => i.Key))
                     .Concat(_shorthandNames))
        {
            if (known.Contains(' ') || BuiltinBooks.ContainsKey(known)) continue;
            var distance = Levenshtein(known, name);
            if (distance < bestDistance) { bestDistance = distance; best = known; }
        }
        return best;
    }

    /// <summary>A type a value is tested against names something: one nobody defined is never true.</summary>
    private void CheckTestedType(CufetType tested, int line, int column)
    {
        try { ResolveParamType(tested); }
        catch (TypeException ex) when (IsUnplaced(ex)) { throw Placed(ex, line, column); }
    }

    // Walk from second-innermost to outermost only (skips the current scope).
    private bool TryLookupOuter(string name, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TypeInfo ti)
    {
        for (int i = _scopes.Count - 2; i >= 0; i--)
            if (_scopes[i].TryGetValue(name, out ti)) return true;
        ti = default!;
        return false;
    }

    private void EnterScope()
    {
        _scopes.Add(new Dictionary<string, TypeInfo>());
        _typeScopes.Add(new Dictionary<string, CufetType>());
    }

    private void ExitScope()
    {
        // ⚠ Not while the PRELUDE is being checked. Its lines are its own file's, and it is
        // checked first, so a local ended inside a bundled book used to answer for the writer's
        // program: `State remaining.` on line 301 was told "'remaining' was defined on line 217,
        // inside a block that has ended" — a local of `math`'s power method. Found writing the
        // checker in Cufet, which never checks the prelude's bodies and so never saw the name.
        if (!_inPrelude && !_checkingBookLayer)
            foreach (var (name, info) in _scopes[^1])
                if (info.EstablishingLine > 0)
                {
                    _endedNames[name] = info.EstablishingLine;
                    _endedInATry.Remove(name);
                }
        _scopes.RemoveAt(_scopes.Count - 1);
        _typeScopes.RemoveAt(_typeScopes.Count - 1);
    }

    /// <summary>
    /// The refusal for a name some OTHER file beside this one declares, in a folder that is not a
    /// project — or null when that is not what happened.
    /// </summary>
    /// <remarks>
    /// ★ "'bed' is not a defined object type … Define the object type first" was said to someone
    /// who had, in `beds.cufe` next door. The missing fact is that a folder's files see each other
    /// only inside a PROJECT, which a `blueprint.cufe` makes. Found by writing the tutorial's
    /// lesson on projects, whose first step is exactly this.
    /// ⚠ Asked only after a name has FAILED, and it reads the neighbors' TEXT rather than loading
    /// them: it needs to know which file to name, not what the file means, and a failed lookup is
    /// no place to start compiling other files. Nothing here changes what a program is.
    /// </remarks>
    private TypeException? NotAProjectYet(string name, int line, int column, string action)
    {
        if (SourceDirectory is null || BookLoading.ProjectRoot(SourceDirectory) is not null) return null;
        // ⚠ TOP-LEVEL declarations only — at the start of a line, unindented. An indented one is a
        // method inside an object or a helper inside a pull, and neither is something a neighbor
        // would see in a project either, so pointing at a blueprint would be false advice. The
        // first version matched those and told a module's own caller to write a blueprint.
        var escaped = System.Text.RegularExpressions.Regex.Escape(name);
        var declares = new System.Text.RegularExpressions.Regex(
            $@"^(Define\s+object\s+{escaped}\b|Bind\b[^\n]*?\bto\s+{escaped}\s*[,:])",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
          | System.Text.RegularExpressions.RegexOptions.Multiline);
        // A file that declares a book, a module or a region is a LIBRARY: what it holds is reached
        // through its name, never seen flatly, so its declarations are not this mistake either.
        IEnumerable<string> neighbors;
        try { neighbors = Directory.EnumerateFiles(SourceDirectory, "*.cufe").Order(StringComparer.Ordinal).ToList(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
        foreach (var file in neighbors)
        {
            if (SourceFile is not null && string.Equals(Path.GetFullPath(file), SourceFile, StringComparison.OrdinalIgnoreCase))
                continue;
            string text;
            try { text = File.ReadAllText(file); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; }
            if (DeclaresPullable(text) || !declares.IsMatch(text)) continue;
            return TypeError(
                $"'{name}' is declared in {Path.GetFileName(file)} beside this file, but this folder is not a project, so its files do not see each other",
                null, line, column, action,
                "Make the folder a project by giving it a 'blueprint.cufe' — inside a project, every file "
              + "in a folder sees the others. See docs/BOOKS.md, 'Blueprints'.");
        }
        return null;
    }

    /// <summary>Names whose block has closed, with the line each was defined on.</summary>
    /// <remarks>
    /// ★ Asked only once a name has FAILED, to tell "you never defined it" from "you defined it, and
    /// its block has ended". The second was answered with the first — "Define it first" — to someone
    /// who had, two lines up, inside an `If` or a rabbit. Found by writing the tutorial's lesson on
    /// lifetimes, which is about exactly what a `Done.` lets go of.
    /// </remarks>
    private readonly Dictionary<string, int> _endedNames = new(StringComparer.Ordinal);

    /// <summary>Of those, the names a `Try` body made and did not keep (see KeepsBodyNames).</summary>
    private readonly HashSet<string> _endedInATry = new(StringComparer.Ordinal);

    // Save both scope chains and replace the VALUE chain with a fresh single scope (for function
    // isolation). V = value scopes, T = type scopes. Call sites iterate V to re-import outer
    // bindings.
    //
    // ★ The TYPE chain deliberately survives. Isolating values is what stops a function closing
    // over a local it was never handed; a book-introduced type name is not a value and there is no
    // equivalent hazard — `matrix` inside `Pull a book on collections.` is lexically in scope for
    // everything written in that block, functions included. Clearing it produced a language that
    // accepted `given (the matrix m)` in a signature and then refused `a matrix with 3 by 3` in the
    // body of the same function, because annotations resolve `matrix` in the parser and never
    // consult scope at all.
    //
    // ★ And the BOOK BINDINGS survive with them, for the same reason and a second one. A pulled
    // book is a lexical capability, not a local — `Pull a book on math.` is in scope for everything
    // written in that block. Clearing it made every book unusable inside any function declared in
    // the pull: `math's square-root` reported "'math' isn't defined", and `a random number` reported
    // "the chance book is not in scope" while sitting inside the pull that opened it. That left
    // books good for little but top-level code, which is not what a standard library is for.
    private (List<Dictionary<string, TypeInfo>> V, List<Dictionary<string, CufetType>> T) SaveScopes()
    {
        var savedV = _scopes.ToList();
        var savedT = _typeScopes.ToList();

        var fresh = new Dictionary<string, TypeInfo>
        {
            ["input"]  = BuiltinInput,
            ["output"] = BuiltinOutput,
        };
        // Innermost-last so a nearer pull wins, matching ordinary lookup.
        foreach (var scope in savedV)
            foreach (var (name, info) in scope)
                if (info.IsPulledModule || info.Type is BookType) fresh[name] = info;

        _scopes.Clear();
        _scopes.Add(fresh);
        return (savedV, savedT);
    }

    private void RestoreScopes(
        (List<Dictionary<string, TypeInfo>> V, List<Dictionary<string, CufetType>> T) saved)
    {
        _scopes.Clear();
        _typeScopes.Clear();
        foreach (var s in saved.V) _scopes.Add(s);
        foreach (var t in saved.T) _typeScopes.Add(t);
    }

    // Walk type scope chain innermost-first; returns true when typeName is registered.
    private bool TryLookupScopedType(string typeName, out CufetType type)
    {
        for (int i = _typeScopes.Count - 1; i >= 0; i--)
            if (_typeScopes[i].TryGetValue(typeName, out type!)) return true;
        type = null!;
        return false;
    }

    // Register a book-introduced type into the current (innermost) type scope.
    private void RegisterScopedType(string typeName, CufetType type) =>
        _typeScopes[^1][typeName] = type;

    // Return context — set when entering a Bind or method body.
    private bool       _inFunction              = false;
    private CufetType? _expectedReturnType      = null; // null = void function
    private int        _functionDeclarationLine  = 0;
    // When true, the first Return statement encountered sets _expectedReturnType
    // instead of validating against it. Used during lambda return-type inference.
    private bool       _inferringLambdaReturn   = false;
    // When true (inside an overload body check), failure returns are skipped during
    // _inferringLambdaReturn so the success type drives _expectedReturnType, and the
    // success type is immediately wrapped in FailureType(T) once found.
    private bool       _overloadBodyIsFallible  = false;
    // ★ True in the body of a task or an overload, whose type is read off its returns: a failure
    // returned from a variable says it can fail as much as `return a failure` does. That is not known
    // until the variable's type is, so it is noted as the returns are met (`_failureReturned`).
    private bool       _returnsSayItFails       = false;
    private bool       _failureReturned         = false;
    // When true, CastExpression results of type FailureType(T) are auto-unwrapped to T
    // because control only reaches the next line inside a Try block if the call succeeded.
    private bool       _inTryBlock              = false;
    // When true, a CastExpression that returns FailureType(T) is permitted without an explicit
    // handler — set by InferFailureFallback and InferFailurePropagate while checking their
    // inner fallible expression, so the FailureType passes through to their own logic.
    private bool       _inFailureHandledContext = false;
    // When true, 'Suppress the exception.' is valid — only inside an exception handler block.
    private bool       _inExceptionHandler      = false;
    // The handler these lines are in, as it is written, or null outside one: a failure in there is
    // not the one the `Try` above it handled, and NotHandled says so.
    private string?    _handlerAround           = null;
    // Current rabbit nesting depth: 0 = global/function body, 1 = inside one With-rabbit, etc.
    // Reset to 0 on function/lambda/method entry; restored on exit.
    private int        _rabbitDepth             = 0;

    // Populated by InferCastExpr; read by ValueDepthOf for CastExpression nodes.
    // Stores the concrete rabbit depth of each CastExpression's return value, derived from
    // the callee's ReturnDepthSignature evaluated with the actual argument depths at the call site.
    private readonly Dictionary<CastExpression, int> _castDepthCache = new();

    // Index -1 in ReturnDepthSignature: the receiver ('one') contributes to return depth.
    // Used for method and getter signatures; never present in free-function signatures.
    private const int ReceiverDepthIndex = -1;
    // Index -2: the return may be something the callee MADE, which lives in whatever region the
    // call was made in. See ComputeReturnDepthSignature.
    private const int FreshDepthIndex = -2;
    // Index -3 and below, in the sets the store rule works with and nowhere else: a name the body
    // CAPTURED from where it was written, at rabbit depth (-3 - index) there. See OuterCode.
    private const int OuterDepthIndex = -3;

    // Assigned to captured reference-type parameters in nested function scopes.
    // Parameters are always registered at RabbitDepth=0 (the function's own perspective),
    // but callers may pass rabbit-allocated (depth-N) values. Upgrading to this sentinel
    // makes CheckRegionStore reject any store of a captured parameter into outer state,
    // preventing the depth-0 sentinel from hiding a potential depth-N escape.
    private const int CapturedParameterDepth = int.MaxValue;

    /// <summary>The rabbit depth `it` has inside a `Judge`: the subject's.</summary>
    /// <remarks>
    /// `it` IS the subject under another name, so it lives where the subject does. It was given
    /// no depth, which reads as 0, and a rabbit's series could be stored outside through it
    /// (docs/SOUNDNESS.md, `binder-1`). A subject that is not a plain name is taken to live in the
    /// region open here, which is the deepest it could be.
    /// </remarks>
    private int JudgedDepth(IExpression subject) =>
        subject is VariableReference named && TryLookup(named.Name, out var info) ? info!.RabbitDepth : _rabbitDepth;

    // Populated by InferPossessiveAccess; read by ValueDepthOf for 'obj's member' accesses.
    private readonly Dictionary<PossessiveAccess, int> _possessiveDepthCache = new();

    // Populated by InferRecordNamedAccess (object type path); read by ValueDepthOf for
    // 'the member of obj' accesses.
    private readonly Dictionary<RecordNamedAccess, int> _rnaDepthCache = new();

    // Getter return-depth signatures: [objTypeName][getterName] → ReturnDepthSignature.
    // Stored separately from ObjectType.Getters (getters have no FunctionType wrapper).
    private readonly Dictionary<string, Dictionary<string, IReadOnlyList<int>>> _getterDepthSigs = new();

    /// <summary>
    /// Type-checks the program and returns the one to RUN, which is not always the one handed in.
    /// </summary>
    /// <remarks>
    /// ★ Returning a program rather than nothing is what lets stashes exist. A burying function is
    /// rewritten into a factory that hands back a closure (see StashTransform), and that rewrite
    /// needs types, so it cannot be a parser pass the way interface defaults are. The signature
    /// change is source-compatible — a caller that only wants validation still writes
    /// `new TypeChecker().Check(program);` and ignores the result — and any caller that DOES need
    /// to run or compile must use the returned program. Both backends refuse a stray `bury` loudly
    /// rather than misbehaving, so forgetting fails at once instead of silently.
    /// </remarks>
    /// <summary>Where to look for a book that lives in another file. Null loads nothing.</summary>
    /// <remarks>
    /// ⚠ Set by the callers that know where a program's siblings are: the CLI, from the directory
    /// of the file it was handed, and the playground, as "." — a PASTED program has no directory,
    /// so the runtime's working directory plays that part and its books sit beside it there.
    /// A test checking a program built from a string has no directory and loads nothing, which is
    /// right — and is why the oracle harness sets it deliberately rather than by default.
    /// </remarks>
    public string? SourceDirectory { get; init; }

    /// <summary>The file being checked, when it came from disk — WHICH one, not just where.</summary>
    /// <remarks>
    /// ⚠ <see cref="SourceDirectory"/> cannot answer this and the directory-namespace rule needs
    /// it: a file's neighbors are its directory MINUS itself, and without the name the file would
    /// bring itself in a second time and collide with every declaration it has.
    /// <para>
    /// ★ Null means no neighbors, ever — a pasted program, a program built from a string, or any
    /// caller that has only told us a directory. Nothing else is gated on it, so an old caller
    /// keeps exactly its old behavior.
    /// </para>
    /// </remarks>
    public string? SourceFile { get; init; }

    /// <summary>Which file each loaded line came from, for the reporter.</summary>
    public SourceMap Sources { get; } = new();

    /// <summary>Whether a pulled name is already resolvable without going to disk.</summary>
    private bool IsKnownPullName(string name) =>
        BuiltinBooks.ContainsKey(name)
        || _objectDefs.ContainsKey(name)
        // ⚠ The rabbit resolves in its own branch of CheckPullStatement and is in neither table, so
        // without naming it here the loader would go looking for a `rabbit.cufe` that will never
        // exist. Harmless — a missing file is not an error — but it is a disk hit per pull and a
        // baffling thing to find in a trace.
        || string.Equals(name, RabbitModuleName, StringComparison.OrdinalIgnoreCase);

    /// <summary>The checker whose program is being checked on this flow, for <see cref="TypeError"/>.</summary>
    /// <remarks>
    /// ★ Saved and restored rather than set and cleared: a generic's filling is checked by a fresh
    /// checker INSIDE this one's `Check`, and the outer refusals after it must still see the outer.
    /// AsyncLocal because `dotnet test` checks many programs at once, one per flow.
    /// </remarks>
    private static readonly AsyncLocal<TypeChecker?> CheckingNow = new();

    public Program Check(Program program)
    {
        var outer = CheckingNow.Value;
        CheckingNow.Value = this;
        try
        {
            var checkedProgram = CheckProgram(program);
            // A pass that filled a template leaves its casts to the pass that checked the filled bodies.
            if (_instantiated.Count == 0 && _instantiatedFunctions.Count == 0 && _instantiatedMethods.Count == 0)
                RefuseCastsThatChangeFrozen();
            RefuseBookTypesOutsideTheirPull(program.Statements);
            MarkCopiedOut();
            foreach (var ((line, column), message) in _armsThatCannotRun) Diagnostics.Warn(message, line, column);
            return checkedProgram;
        }
        finally { CheckingNow.Value = outer; }
    }

    // ── An `If` arm that cannot run ───────────────────────────────────────
    // ★ Advice, not a refusal (ruled 2026-11-28): the program is well defined — the arm is simply
    // never entered, and the compiler leaves its body out. Said here rather than in the Linter
    // because it needs what the name holds, and only checking knows that.
    // Keyed by where the test is, so a body checked twice says it once, and given in that order,
    // whatever order the bodies were checked in.
    private readonly SortedDictionary<(int Line, int Column), string> _armsThatCannotRun = new();

    private void NoteArmThatCannotRun(IExpression condition)
    {
        switch (condition)
        {
            case IsTypeCheck { Target: VariableReference named } test
                when HeldNow(named.Name) is { } held && !_armsThatCannotRun.ContainsKey((test.Line, test.Column)):
                var tested = ResolveParamType(test.Type);
                held = ResolveParamType(held);   // a parameter's interface may still be the name of one
                if (Decided(held, tested) is { } holds && holds == test.Negated)
                    _armsThatCannotRun[(test.Line, test.Column)] =
                        $"this arm can never run — '{named.Name}' holds a {FormatType(held)}, which is "
                      + $"{(test.Negated ? "always" : "never")} a {FormatType(tested)}. The body is dead and "
                      + $"nothing in the text says so. Remove the arm, or test for something '{named.Name}' "
                      + $"{(test.Negated ? "might not be" : "can be")}.";
                break;
            // Every side of an `and` has to hold for the arm to run.
            case BinaryExpression { Op: TokenType.And } both:
                NoteArmThatCannotRun(both.Left);
                NoteArmThatCannotRun(both.Right);
                break;
        }
    }

    /// <summary>
    /// What `is a <paramref name="tested"/>` says of every value a name held as <paramref name="held"/>
    /// can have: false when none passes, true when all do, null when it depends on the value.
    /// </summary>
    /// <remarks>
    /// The cases are asked as <see cref="Meet"/> asks them. An interface, an open union and a test
    /// naming an interface depend on what is passed or put in, so they are never decided here.
    /// </remarks>
    private static bool? Decided(CufetType held, CufetType tested)
    {
        if (held is InterfaceType or UnionType { Cases: null } || tested is VoidType) return null;
        IReadOnlyList<CufetType> listed = tested is UnionType { Cases: { } tc } ? tc : [tested];
        if (listed.Any(t => t is InterfaceType or UnionType { Cases: null })) return null;
        // ⚠ Opened all the way down: a voidable union holds each of its cases or void —
        // `voidable (text or number)` is a text as often as not, and taking its inner union as one
        // case said "never a text" of examples/parsing/config.cufe.
        var cases = new List<CufetType>();
        bool Open(CufetType t)
        {
            switch (t)
            {
                case UnionType { Cases: null }: return false;
                case UnionType { Cases: { } each }: return each.All(Open);
                case VoidableType v: cases.Add(CufetType.Void); return Open(v.Inner);
                default: cases.Add(t); return true;
            }
        }
        if (!Open(held)) return null;
        bool voidPasses = listed.Any(t => t is VoidType or VoidableType);
        int passing = cases.Count(c => c is VoidType ? voidPasses : listed.Any(t => Interpreter.StaticMatch(c, t)));
        return passing == 0 ? false : passing == cases.Count ? true : null;
    }

    /// <summary>
    /// Every name this checker made that nobody wrote — a carried type lifted out of its module, a
    /// book file's or a folder's hidden type, function or constant — longest first, so a name that
    /// ends another is replaced after it.
    /// </summary>
    /// <remarks>
    /// ⚠ Types alone, until 2026-10-10: a folder's file calling its own hidden function wrongly was
    /// told about `'helper in lib'`, a name it never wrote. Functions and constants live in the
    /// global scope, generic ones as templates.
    /// </remarks>
    private List<string> SynthesizedNames() =>
        [.. _objectDefs.Keys.Concat(_interfaceDefs.Keys).Concat(_scopes[0].Keys).Concat(_genericFunctions.Keys)
            .Where(n => n.Contains(" in ", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .OrderByDescending(n => n.Length)];

    private Program CheckProgram(Program program)
    {
        _scopes[0]["input"]  = BuiltinInput;
        _scopes[0]["output"] = BuiltinOutput;
        program = WithPrelude(program);
        // Held for the whole-program question TaskCaptures.WriteIsObservable asks: does anything
        // OUTSIDE a task read a name the task writes? Set after the prelude so the program it
        // walks is the one that runs.
        _wholeProgram = program;

        // ⭐⭐ BEFORE the hoist, and that ordering is the feature. A cited object has to be an
        // ordinary statement of the program by the time types are gathered, or it is a type nobody
        // declared — and the whole point of `Cite` is that it is the placement that counts, not the
        // block. Nothing later in this method knows cufet blocks exist.
        // ⭐⭐ FIRST of the front-end passes. A book in another file has to be part of the
        // program before anything looks for it — the hoist, `Cite`, dispatch and the checker all
        // assume every declaration is already here.
        if (SourceDirectory is not null)
        {
            // ⭐⭐ NEIGHBORS BEFORE PULLS, and that ordering is the whole of how the two meet. A
            // file's directory-mates are part of the program before `Expand` looks at a single
            // pull, so `declaredHere` below counts what they declare — and a pull naming a
            // neighbor resolves to the declaration that is now here rather than loading the file
            // a second time, privately renamed, under a name the program already holds.
            var withNeighbors = BookLoading.Neighbors(program.Statements, SourceFile, Sources, _preludeStatements);
            if (!ReferenceEquals(withNeighbors, program.Statements))
                program = new Program(withNeighbors);

            // ★★ A MODULE DECLARED HERE WINS OVER A FILE OF THE SAME NAME. REFERENCE states that
            // order — "a bundled book, then a module defined here, then `‹name›.cufe` beside the
            // file that pulls it" — but `IsKnownPullName` reads `_objectDefs`, which this early
            // holds only the PRELUDE: the program's own declarations are gathered by the hoist,
            // further down. So the loader has to be told separately, or "defined here" is a step
            // that never happens.
            //
            // ⚠⚠ MEASURED 2026-09-20: without this a file that declares a module and pulls it
            // LOADS ITSELF. `selfpull.cufe` declaring `with module` object `selfpull` resolved the
            // pull to its own path and was refused with "'selfpull' does something at its top
            // level, so it cannot be pulled" — pointing at the file when the writer meant the
            // declaration three lines up. A file can never usefully pull itself, and the ring
            // check does not catch it because the entry file is not yet in the chain.
            //
            // ⚠ Only a MODULE-conforming declaration counts. An ordinary object that happens to
            // share a name with a neighboring book must not hide it — the pull would then fail
            // on a type that was never pullable, instead of loading the file that was.
            var declaredHere = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in AstSearch.EveryStatement(program.Statements))
                if (s is ObjectDefinition od && IsModuleConformer(od.ConformedInterfaces))
                    declaredHere.Add(od.Name);

            var withBooks = BookLoading.Expand(
                program.Statements, SourceDirectory, Sources,
                name => IsKnownPullName(name) || declaredHere.Contains(name));
            if (!ReferenceEquals(withBooks, program.Statements)) program = new Program(withBooks);
        }

        // ⭐ After loading, before everything else. A carried type has to be an ordinary top-level
        // declaration before the hoist meets it — and a loaded book's module is the whole reason
        // this exists, so it must run on what the loader brought in as well as on what was written
        // here. Nothing after this point knows a module can hold a type.
        program = ModuleTypeLifting.Expand(program, out var moduleCarried);
        _moduleCarriedTypes = moduleCarried;

        // ⭐ After loading, so a neighbor's shorthand is here and a book's is already private; before
        // citing, dispatch and the hoist, every one of which reads written types.
        program = ShorthandExpansion.Expand(program, out _shorthandNames);

        var placed = CiteExpansion.Expand(program.Statements, out var unfilled);
        if (!ReferenceEquals(placed, program.Statements)) program = new Program(placed);
        if (unfilled is not null)
            new TypeChecker { _instantiationDepth = _instantiationDepth + 1 }.Check(new Program(unfilled));

        // ⭐ After citing, before the hoist. A cited block may itself declare a version of a name,
        // so the versions have to be all present before they can be gathered; and the hoist is
        // what would otherwise meet two declarations under one name and refuse them.
        var dispatched = DispatchExpansion.Expand(program.Statements);
        if (!ReferenceEquals(dispatched, program.Statements)) program = new Program(dispatched);

        _globalScope = _scopes[0];
        // ⭐⭐ IN SCOPE FOR THE RESOLVE, AND TAKEN AWAY AGAIN. See RegisterPulledBookTypes.
        // ⚠ Before the hoist, not after: the hoist resolves a function's declared return type, and
        // `Bind series of step to blueprint:` inside the pull met no `step` there. That only went
        // unnoticed while an unpulled book type was waved through rather than refused (2026-12-03).
        var bookTypeNames = RegisterPulledBookTypes(program);
        Pass1Hoist(program);
        Pass2ResolveTypes();          // resolve all placeholder ObjectType refs in _objectDefs + global scope
        foreach (var name in bookTypeNames) _typeScopes[^1].Remove(name);
        // Before any value is looked at: finding a field or a method follows `as a <type>` from type
        // to type, and never came back from two that embed each other.
        foreach (var (name, written) in _winningDefinition) RefuseHoldingItself(written, _objectDefs[name]);
        Pass2HoistSharedConstants(program); // top-level `permanently` — visible to bodies checked below
        Pass2CheckOverloads(program); // body-check all overloads; populates _overloadReturnTypes
        CheckBlock(program.Statements);
        // Every body has been checked, so what each function stores is known whatever order they
        // were written in. See TypeChecker.Stores.cs.
        // ⚠ Not on a pass that filled a template: the filled bodies are checked on the pass that
        // follows (the splice below), and until then a call that reaches one has no body to ask.
        // That pass meets them as ordinary functions and judges every call, these included.
        CheckStoresAtCalls(
            judge: _instantiated.Count == 0 && _instantiatedFunctions.Count == 0 && _instantiatedMethods.Count == 0);

        // ⚠ HERE, not at each pull. Every module body has now been checked, so every module's needs
        // are known — including a module defined after the block that pulls it, which is the order
        // the at-the-pull check silently let through.
        CheckPendingPulls();

        // ★★ No filled SHELL may survive the front end, the same way no `stash of T` does. A shell
        // reaches a backend wherever a type was merely WRITTEN rather than resolved — an annotation
        // like `a series of box of number` never passes through ResolveParamType — and the backend
        // then meets one type under two spellings: the resolved `box of number` in one place and an
        // unresolved `box` in another, which register as two different series element types with
        // only one of them emitted. Substituting once here makes every written position correct at
        // a stroke, which is the same reasoning StashTypeSubstitution records.
        //
        // ⚠ BEFORE the splice check below, not after: resolving a shell may fill a template nothing
        // else did, and that filling still has to reach the program.
        // No template declared ⇒ no shell can exist, so the walk stays off the path of every
        // ordinary program — the same gate StashTransform.Expand uses for the same reason.
        // ⚠⚠ AND A BOOK'S TYPE NAME IS A SHELL TOO, which this used to miss because it only
        // looked at FILLED ones. MEASURED 2026-09-17: `Bind series of step to plan:` checked clean,
        // ran interpreted, and CRASHED the compiler with an unhandled KeyNotFoundException — the
        // checker had resolved the signature into its own scope while the AST still spelled `step`
        // as an ObjectType shell, and the compiler re-derives its types from the AST. One type
        // under two spellings, which is exactly what the note above describes.
        //
        // ★★ `Bind series of step to blueprint:` is the shape EVERY blueprint uses, so every
        // blueprint ever written would have crashed the compiler. Unseen because a blueprint is
        // never compiled: `cufet build` INTERPRETS it to get the plan.
        //
        // ★ The names are put back in scope for the substitution and taken away again, the
        // same trick RegisterPulledBookTypes plays for signature resolution, and safe for the same
        // reason PLUS a stronger one: CheckBlock has already run, so a program that named a book
        // type outside its pull was refused before this line. Nothing here can widen what is legal.
        // ⚠⚠ The templates come out FIRST. The walk below resolves every filled shell it meets, and
        // a template's own body is full of them — `the voidable holder of element next`, a function
        // taking `the stack of element s` — whose `element` names nothing outside the template. It
        // was resolved anyway and refused: "'element' is not a defined type". MEASURED 2026-10-03.
        // Dropping them here changes nothing below: both branches drop them again, idempotently.
        if (_genericMethods.Count > 0 || _genericFunctions.Count > 0 || _genericObjectDefs.Count > 0)
            program = new Program(WithFilledMethods(
                WithoutTemplates(program.Statements, _genericFunctions.Keys.ToHashSet(StringComparer.Ordinal),
                                 UntoAbsorbedTargets())));
        var shellNames = RegisterPulledBookTypes(program);
        if (_genericObjectDefs.Count > 0 || shellNames.Count > 0)
            program = new Program(AstRebuilder.Apply(program.Statements,
                t => AstRebuilder.SubstituteDeep(t,
                    inner => inner is ObjectType { TypeArguments.Count: > 0 } ? ResolveParamType(inner)
                           : inner is ObjectType { TypeArguments.Count: 0, PositionalTypes.Count: 0,
                                                   NamedFields.Count: 0, Methods.Count: 0,
                                                   EmbeddedTypeName: null,
                                                   ConformedInterfaces.Count: 0 } shell
                             && TryLookupScopedType(shell.Name.ToLowerInvariant(), out var bookType)
                             ? bookType
                           : inner)));
        foreach (var name in shellNames) _typeScopes[^1].Remove(name);

        // ★ A filled-in template became an ordinary definition, but only in this checker's tables —
        // and the COMPILER emits from the program's statements. Splice them in and check once more
        // on a clean checker, which then meets them as the ordinary objects they now are.
        //
        // It terminates: the second pass finds each filling already registered under its own name,
        // so it instantiates nothing new and the recursion stops one level down. A template that
        // fills itself endlessly is caught by the depth guard rather than by running out of stack.
        if (_instantiated.Count > 0 || _instantiatedFunctions.Count > 0 || _instantiatedMethods.Count > 0)
        {
            if (_instantiationDepth >= MaxInstantiationDepth)
                throw new TypeException(
                    "That doesn't work: filling in these types never finishes.\n\n" +
                    "A type that fills itself in — directly or through another — has no end. " +
                    "Break the cycle, or hold the inner one behind a 'voidable'.");

            // ★ The templates themselves are DROPPED here, not just added to. A template is not a
            // type, so a backend meeting one would try to emit a struct for `stack` whose field is
            // an undefined `element` — the same rule that lets no `StashType` survive the front end.
            var spliced = new List<IStatement>(_instantiated.Values);
            spliced.AddRange(_instantiatedFunctions.Values);
            spliced.AddRange(WithFilledMethods(
                WithoutTemplates(program.Statements, _genericFunctions.Keys.ToHashSet(StringComparer.Ordinal),
                                 UntoAbsorbedTargets())));
            var child = new TypeChecker
            {
                _instantiationDepth = _instantiationDepth + 1,
                // ⚠ Without this the child reports a filled body's refusal at the body's own
                // line, having never seen the call that filled it.
                _instantiationOrigin = _instantiationOrigin,
            };
            child.InheritTemplates(this);
            return child.Check(new Program(spliced));
        }

        // ★ Templates are dropped even when NOTHING filled them. The splice branch above strips
        // them on its way to the re-check, but a program that never casts a generic member skips
        // that branch entirely — and a template's blank has no C type, so leaving it on the
        // definition hands the compiler `cd_element`. Latent since blanks shipped (an unused
        // template method compiled to broken C); the prelude made it the COMMON case, because
        // every program now carries `collections` and its generic `unique`, cast or not.
        if (_genericMethods.Count > 0 || _genericFunctions.Count > 0 || _genericObjectDefs.Count > 0)
            program = new Program(WithFilledMethods(
                WithoutTemplates(program.Statements, _genericFunctions.Keys.ToHashSet(StringComparer.Ordinal),
                                 UntoAbsorbedTargets())));

        // ⚠ BEFORE Expand, and that ordering is the feature. Inside a burying body a stash loop is
        // DELEGATION — `For each value in inner, repeat: Have helper bury value.` — and the machine
        // builder has to split that across its buries. Handing it the drain loop means it meets
        // `Repeat`, `Define` and `If`, all of which it has always known how to step; handing it a
        // `For each` over something that is not a series would send it down the indexing rewrite.
        var statements = _stashDrains.Count == 0
            ? program.Statements
            : AstRebuilder.Apply(program.Statements, t => t,
                stmt => stmt is ForEachStatement fe && _stashDrains.TryGetValue(fe, out var drain) ? drain : null);

        // Expand hands back the very same list when there was nothing to do, which is the usual case.
        // ⚠ The cufet blocks come out HERE, at the last moment of the front end — their contents
        // were placed before the hoist, and the only thing they were still needed for (the pull
        // their language wants around them) has now been checked.
        var lowered = CiteExpansion.WithoutBlocks(StashTransform.Expand(
            DropUnpulledLayers(statements), _buryingFunctions, _stashFacts, _buryingMethods));
        return ReferenceEquals(lowered, program.Statements) ? program : new Program(lowered);
    }

    /// <summary>
    /// The blanks a function's signature leaves — unknown type names used more than once.
    /// </summary>
    /// <remarks>
    /// ⚠ The twice rule is the whole safety argument, so it is applied to the SIGNATURE only. A
    /// body mentioning the same misspelling twice must not conjure a blank, and a body cannot be
    /// read for this anyway: it is checked per filling, not once.
    /// </remarks>
    private List<string> SignatureBlanks(BindStatement bind)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);

        void Count(CufetType? type)
        {
            if (type == null) return;
            AstRebuilder.SubstituteDeep(type, leaf =>
            {
                if (leaf is ObjectType { TypeArguments.Count: 0 } shell && !IsKnownTypeName(shell.Name))
                    counts[shell.Name] = counts.GetValueOrDefault(shell.Name) + 1;
                return leaf;   // counting only; nothing is replaced
            });
        }

        foreach (var (type, _) in bind.Parameters) Count(type);
        Count(bind.ReturnType);

        return counts.Where(c => c.Value >= 2).Select(c => c.Key).OrderBy(n => n, StringComparer.Ordinal).ToList();
    }

    /// <summary>Does this name already mean a type — object, template, interface or book-introduced?</summary>
    private bool IsKnownTypeName(string name) =>
        _objectDefs.ContainsKey(name)
        || _genericObjectDefs.ContainsKey(name)
        || _genericObjectDefs.ContainsKey(name)
        || _interfaceDefs.ContainsKey(name)
        || BuiltinBooks.Values.Any(b => b.IntroducedTypes.ContainsKey(name));

    /// <summary>
    /// Cufet source that every program is checked as though it began with.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★★ This is how a book gets WRITTEN IN CUFET rather than built into the compiler: its source
    /// is bundled, parsed, and prepended. It stays inside the locked decision that books are
    /// compile-time-resolved and not dynamically linked — nothing is fetched, nothing is a runtime
    /// value, and there is no import machinery. The whole program still compiles at once, which is
    /// what the bounded open-union representation depends on.
    /// </para>
    /// <para>
    /// ⚠ It is prepended HERE, in Check, and not at each of the places that parse a program. There
    /// are four in the CLI alone plus the test harness and the playground, and a rule copied into
    /// six callers is a rule five of them will eventually not have — the shape this codebase has
    /// been bitten by repeatedly. Check is the one gate they all pass through, and it is already
    /// where instantiated definitions are spliced in.
    /// </para>
    /// </remarks>
    // ⚠ PER BOOK, not one blob. Each bundled book is parsed on its own so it can be given the same
    // file privacy an external one gets — `MakePrivate` renames a file's top-level helpers after the
    // book they belong to, and it needs to know which book that is. Concatenating first threw the
    // boundary away.
    private static readonly IReadOnlyList<(string Book, string Source)> PreludeBooks = LoadPrelude();

    /// <summary>The bundled books' own source, for a pass that needs to read what they say.</summary>
    /// <remarks>
    /// ⚠ The prelude is parsed SEPARATELY and its statements carry ITS line numbers, not the
    /// program's — so a reader has to lex this text itself rather than look positions up in the
    /// program's token list. That is exactly what made a documented bundled book answer nothing:
    /// the doc was there and the position pointed into another file.
    /// </remarks>
    internal static IReadOnlyList<(string Book, string Source)> PreludeSources => PreludeBooks;

    /// <summary>Reads the bundled `Prelude/*.cufe` files embedded in this assembly, in name order.</summary>
    /// <remarks>
    /// The book's name is the resource's file name without its extension, which is also the name
    /// its module declares — `chance.cufe` holds `chance`. Kept apart rather than concatenated so
    /// each can be made private under its own name.
    /// </remarks>
    private static IReadOnlyList<(string Book, string Source)> LoadPrelude()
    {
        var assembly = typeof(TypeChecker).Assembly;
        var books    = new List<(string, string)>();
        foreach (var resource in assembly.GetManifestResourceNames()
                     .Where(n => n.EndsWith(".cufe", StringComparison.OrdinalIgnoreCase))
                     .OrderBy(n => n, StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var reader = new StreamReader(stream);
            var parts = resource.Split('.');
            books.Add((parts.Length >= 2 ? parts[^2] : resource, reader.ReadToEnd()));
        }
        return books;
    }

    // The prelude's own top-level statements, by reference — how Pass1Hoist tells the prelude's
    // `Define object collections` from a writer's attempt to redefine a bundled book's name.
    // Filled by WithPrelude at depth 0; deliberately left empty on the re-entrant pass, where the
    // guard is off (everything there was already admitted once).
    private readonly HashSet<IStatement> _preludeStatements = new(ReferenceEqualityComparer.Instance);

    /// <summary>The statements this check spliced in from the bundled books, by reference.</summary>
    /// <remarks>
    /// ⚠ A caller asking a question about what the AUTHOR wrote has to subtract these. `Check`
    /// hands back the program with the prelude in it, and "does this file do anything" is not a
    /// question about the prelude — see Runnable.NothingToRun.
    /// </remarks>
    public IReadOnlyCollection<IStatement> PreludeStatements => _preludeStatements;

    // Bundled books this program actually pulls, filled by ResolveModule as it resolves each
    // pull site. What it is for is DropUnpulledLayers, below.
    private readonly HashSet<string> _pulledBooks = new(StringComparer.OrdinalIgnoreCase);

    // ★★ Set while a statement the PRELUDE contributed is being checked, so a pull written inside a
    // bundled book does not count as the PROGRAM pulling that book. A book's own helper reaches its
    // native members the only way a free function can — by pulling the book around its body — and
    // without this that self-pull marks the book pulled in every program on earth, which is exactly
    // what DropUnpulledLayers exists to prevent. MEASURED: 17 leaked helper references in a program
    // that pulls nothing, and since the `blueprints` walker runs a subprocess, every compiled
    // program then failed to link at once.
    //
    // ⚠⚠ Decided by the NAME MakePrivate gave the declaration, never by object identity — `Check`
    // re-enters itself on a FRESH TypeChecker whose `_preludeStatements` is empty, so a
    // reference-based answer is silently wrong for every program that uses a generic. See CheckBlock.
    //
    // ⚠ Pass2CheckOverloads body-checks operator overloads BEFORE that walk, so a pull inside one
    // would escape this flag. No bundled book declares an overload today; if one ever does, its
    // bodies need the same treatment there.
    private bool _inPrelude;

    // Set while a bundled book's Cufet layer is being checked, so its bodies do not import the
    // writer's top-level names. See the note in CheckMethodBody.
    private bool _checkingBookLayer;

    // Which bundled book that layer belongs to, so its bodies can import ITS OWN top-level names
    // and no others. Null except while a book layer is being checked.
    private string? _bookLayerName;

    // The module whose body is being checked, and what each module's bodies REACH FOR without
    // defining. A module's dependencies come from the block it is USED in, not the one it is
    // written in, so an unresolved name here is not an error — it is a requirement on the caller.
    private string? _checkingModuleName;

    /// <summary>The method whose body is being checked, or null.</summary>
    private BindStatement? _checkingMethod;
    private readonly Dictionary<string, HashSet<string>> _moduleNeeds =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Each pull met while checking, with the names visible at it — verified once checking is done.
    /// </summary>
    /// <remarks>
    /// ⚠⚠ Deferred because a module's needs are not known until its BODY has been checked, and a
    /// module may be defined AFTER the block that pulls it. Checking at the pull worked only when
    /// the definition came first: flip the two and the identical program checked clean and died at
    /// run time, advising `Define math as &lt;value&gt;` for something you pull. That is the
    /// three-answers failure this check exists to stop, still live for one of the two orders.
    ///
    /// ★ The names are SNAPSHOT because by the time this is verified the scope is GONE — every
    /// block has been left and `_scopes` is back to the global one, so asking the live scope would
    /// report almost everything as missing. The snapshot is the key set <see cref="TryLookup"/>
    /// searches, so what is recorded and what would have been found agree exactly.
    /// </remarks>
    private readonly List<(string Module, PullStatement Pull, HashSet<string> Visible)>
        _pendingPullChecks = new();

    /// <summary>
    /// Registers every top-level `permanently` constant before any body is checked.
    /// </summary>
    /// <remarks>
    /// ★ A shared constant is a program-level DECLARATION, not a statement whose turn comes round —
    /// which is how the compiler has always emitted one (`_sharedConstants` puts it at C file scope,
    /// "because a top-level function may read it and a local in main is invisible to one"). Hoisting
    /// it here makes the checker agree: a body may read a constant declared further down the file,
    /// exactly as it may call a function declared further down.
    ///
    /// ⚠ Needed once an unresolved name in a body became an ERROR rather than a deferral. Two
    /// bodies are checked before `CheckBlock` ever reaches the constant's line — an operator
    /// overload (checked in the pass below) and any function declared above it — and both used to
    /// get away with it by leaving the name to run time.
    ///
    /// ⚠ A constant whose VALUE cannot be inferred yet is skipped, not reported. Order still
    /// applies to the value itself — `Define a as b permanently.` before `b` exists is a real
    /// error — and `CheckBlock` reaches that Define in order and says so properly. Reporting from
    /// here would blame the wrong line and pre-empt a better message.
    /// </remarks>
    private void Pass2HoistSharedConstants(Program program)
    {
        _sharedDefines.Clear();
        HoistConstantsIn(program.Statements);
    }

    /// <summary>The walk behind <see cref="Pass2HoistSharedConstants"/>, in the order FlattenHoistable takes.</summary>
    /// <remarks>
    /// ★★ Into `Pull` scopes, so a constant written inside one is a shared constant like any other.
    /// That is not an accident of reuse — it is what the refusal a reader gets for the non-constant
    /// case tells them to do: "Declare it `Define x as <value> permanently.` if it never changes". A
    /// rabbit block is where most programs put their constants, and the advice has to work there or
    /// it is not advice.
    ///
    /// ⚠⚠ A BOOK'S TYPES ARE IN SCOPE INSIDE ITS PULL, here as when the block itself is checked. They
    /// are taken out again before this pass (a book type means the type only inside its pull), so
    /// a constant made of one — `a chase`, `a set of text`, an object holding either — could not be
    /// inferred here, was skipped as "not inferable yet", and a function above it was told the
    /// constant "isn't defined". Found 2026-12-09 by the whole-language fuzzer
    /// (docs/soundness/model/fuzz_cufet.py), 18 programs of 300.
    /// </remarks>
    private void HoistConstantsIn(IEnumerable<IStatement> statements)
    {
        foreach (var stmt in statements)
        {
            if (stmt is PullStatement pull)
            {
                _typeScopes.Add(new Dictionary<string, CufetType>());
                foreach (var (bookName, _) in pull.Books)
                    if (BuiltinBooks.TryGetValue(bookName, out var book))
                        foreach (var (typeName, typeObj) in book.IntroducedTypes)
                            _typeScopes[^1][typeName.ToLowerInvariant()] = typeObj;
                try { HoistConstantsIn(pull.Body); }
                finally { _typeScopes.RemoveAt(_typeScopes.Count - 1); }
                continue;
            }
            if (stmt is PullRabbitStatement rabbit)
            {
                HoistConstantsIn(rabbit.Body);
                continue;
            }
            if (stmt is not DefineStatement { Permanent: true } constant) continue;
            _sharedDefines.Add(constant);
            // One that hides another is its block's own, and nothing outside the block means it.
            if (constant.Shadow || Scope.ContainsKey(constant.Name)) continue;

            // ★ An axiom has no type until its declaration tags it, so it is tagged here: a body may
            // fill or run a `permanently` axiom declared further on, in this file or a neighbor's.
            // ⚠ Which file is read first depends on which one was opened — asked of only one entry
            // point, this looked fine and failed in the editor. The pull is checked when the
            // declaration itself is reached, where the scopes around it exist.
            CufetType? type;
            _hoistingAxiom = constant.Value is AxiomLiteral;
            try
            {
                type = _hoistingAxiom ? TagAxiomDeclaration(constant)
                                      : constant.DeclaredType ?? InferType(constant.Value);
            }
            catch (TypeException) { continue; }
            finally { _hoistingAxiom = false; }
            if (type == null) continue;

            // ★ An axiom keeps its LITERAL as what established it. A name standing for itself sent
            // AxiomBehind round its own reference until the hop guard gave up, so a sibling file's
            // `x on (…)` and `cast x on (…)` could not find the source of a `permanently` axiom.
            IExpression established = constant.Value is AxiomLiteral literal
                ? literal
                : new VariableReference(constant.Name, constant.Line, constant.Column);
            Scope[constant.Name] = new TypeInfo(type, established, constant.Line, Permanent: true);
            _hoistedConstants.Add(constant.Name);
        }
    }

    /// <summary>True while a `permanently` axiom is tagged ahead of its declaration.</summary>
    private bool _hoistingAxiom;

    /// <summary>Every `permanently` the hoist reaches: a constant, but for what PlaceOfConstant finds.</summary>
    private readonly HashSet<DefineStatement> _sharedDefines = new(ReferenceEqualityComparer.Instance);

    /// <summary>Shared constants registered ahead of their declaration, awaiting it.</summary>
    private readonly HashSet<string> _hoistedConstants = new(StringComparer.Ordinal);

    /// <summary>The names a lookup would find right here.</summary>
    private HashSet<string> VisibleNames()
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var scope in _scopes)
            foreach (var name in scope.Keys) names.Add(name);
        return names;
    }

    /// <summary>A RESOLVED name that is another pulled module — satisfied where it was found.</summary>
    /// <remarks>
    /// <para>
    /// ★★ A pull is LEXICAL for a function and DYNAMIC for a module, and this is where the second
    /// rule STOPS. A module's needs are its caller's because its methods run inside the caller's
    /// block — but that is an argument about a name the module could NOT resolve for itself. One it
    /// resolved has a provider already: `SaveScopes` carries a pulled module into a detached body,
    /// so a name found here was in scope where the module was WRITTEN.
    /// </para>
    /// <para>
    /// ⚠ It used to be recorded anyway, and the reason was real at the time: the interpreter
    /// delivered only what the CALLER pulled, so a module written inside `Pull units.` checked
    /// clean and died at run time. That gap is closed — `Interpreter._moduleLexicalPulls` rebinds a
    /// module's own pulls on dispatch, exactly as `FunctionValue.LexicalPulls` does for a function
    /// — so charging the caller now buys nothing and costs the thing it was measured to cost:
    /// `canvas` pulling `palette` in its own file forced every program wanting `canvas` to write
    /// `Pull books on palette, and canvas.`, making a private dependency part of a public spelling.
    /// </para>
    /// <para>
    /// ⚠⚠ DEFERRAL IS UNTOUCHED, and that is what makes this additive. A module that pulls nothing
    /// never reaches here at all — its names are unresolved, so `NoteUnresolvedName` records them
    /// and `CheckPendingPulls` asks the pull site, which is the `circles` pattern
    /// `DropUnpulledLayers` relies on.
    /// </para>
    /// </remarks>
    private static CufetType? NoteModuleUse(string name, TypeInfo info) => info.Type;

    private void NoteModuleNeed(string name)
    {
        if (_checkingModuleName is not { } owner
            || string.Equals(owner, name, StringComparison.OrdinalIgnoreCase)) return;
        if (!_moduleNeeds.TryGetValue(owner, out var needs))
            _moduleNeeds[owner] = needs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        needs.Add(name);
    }

    /// <summary>An unresolved name: recorded as a module's requirement, or deferred as before.</summary>
    /// <remarks>
    /// ★ Deferring is deliberate and stays — an unresolvable name infers as null rather than
    /// cascading false positives. What is new is that a name a MODULE reaches for is remembered,
    /// so `CheckPullStatement` can say which one is missing at the place that can fix it. Without
    /// this the program checked clean, died at runtime pointing INSIDE the module, and compiled to
    /// a message that blamed the compiler.
    /// </remarks>
    /// <summary>The book whose types include this name, or null. Asked only when a name failed.</summary>
    /// <remarks>
    /// ★ Read off the book table rather than a list of special cases, so a type a future book
    /// introduces gets the same sentence without anyone remembering to add it.
    /// </remarks>
    private static string? BookIntroducing(string name)
    {
        foreach (var (bookName, book) in BuiltinBooks)
            if (book.IntroducedTypes.ContainsKey(name))
                return bookName;
        return null;
    }

    private CufetType? NoteUnresolvedName(VariableReference vr)
    {
        NoteModuleNeed(vr.Name);

        // ★ In code whose scope is FINAL — top-level statements, not a detached body — nothing can
        // arrive later to define this name, so it is a mistake and is refused here rather than at
        // run time. `State mystery.` used to check clean.
        if (!_inFunction)
        {
            // ★★ A name that is a TYPE somewhere else is a different mistake, and deserves a
            // different sentence. `Define out as a chase.` without the pull reads as an undefined
            // variable — which is literally true and completely unhelpful, because the writer was
            // never reaching for a variable. Naming the book turns "I have no idea what you meant"
            // into one line they can act on.
            if (BookIntroducing(vr.Name) is { } fromBook)
            {
                // ★★ WHICH mistake this is depends on whether the book is PULLED HERE, and the
                // sentence below never asked — it told every reader to wrap the line in a pull.
                // ⚠⚠ MEASURED: inside `Pull a book on collections.`, `Define out as a matrix.`
                // said "this program has not pulled it" and "you're trying to use 'matrix' outside
                // a 'collections' pull" — on line 2 of a program whose line 1 is that pull. The
                // advice was to add what was already there. `step` inside a `blueprints` pull said
                // the same, so it reached two of the three book types; `chase` escaped only
                // because a bare `a chase` is a complete construction and never fails lookup.
                //
                // ★★ The type being IN SCOPE is exactly the question, and it is already
                // answerable — a pull registers its book's types, lowercased, for the block.
                if (TryLookupScopedType(vr.Name.ToLowerInvariant(), out _))
                    throw TypeError(
                        $"'{vr.Name}' is a type, and a type on its own isn't a value",
                        $"The '{fromBook}' book IS pulled here, so the name is in scope — what is "
                      + "missing is the rest of the construction",
                        vr.Line, vr.Column,
                        $"use '{vr.Name}' by itself where a value goes",
                        $"Give it the rest of what it is built from — see the '{fromBook}' book "
                      + "in docs/BOOKS.md.");

                throw TypeError(
                    $"'{vr.Name}' is a type, and this program has not pulled it",
                    $"The '{fromBook}' book introduces it, and the name means the type only inside that pull",
                    vr.Line, vr.Column,
                    $"use '{vr.Name}' outside a '{fromBook}' pull",
                    $"Wrap it in 'Pull a book on {fromBook}. … Done.'");
            }

            // ★★ And a name that is a BOOK is a third mistake. `math's square-root of (16)` with no
            // pull was told "'math' isn't defined … Define it first: 'Define math as <value>.'" —
            // advice to make a VARIABLE called math. Found by writing the tutorial's lesson on
            // borrowing, whose first refusal this is. The same words fit the line after the
            // pull's `Done.`, which is the other way to meet it.
            // ⚠ After the book check below, not before: a pull's `Done.` ends the book's name too,
            // and "'math' is a book … the pull lasts until its Done." is the more useful sentence.
            // A `Try` body's names outlive it only when every handler leaves; this one's did not.
            if (!IsABook(vr.Name)
                && _endedNames.TryGetValue(vr.Name, out var triedOn) && triedOn < vr.Line
                && _endedInATry.Contains(vr.Name))
                throw TypeError(
                    $"'{vr.Name}' was defined on line {triedOn}, inside a 'Try' whose failure or exception can be handled without leaving",
                    "A name made in a 'Try' outlasts it only when every 'In case of' handler leaves, so the next line is reached only through a body that ran to its end",
                    vr.Line, vr.Column,
                    $"use '{vr.Name}' after that 'Try'",
                    "End each handler with a 'Return', 'Stop', 'Skip' or 'Exit', or define the name before the 'Try' so it outlasts it.");
            if (!IsABook(vr.Name)
                && _endedNames.TryGetValue(vr.Name, out var definedOn) && definedOn < vr.Line)
                throw TypeError(
                    $"'{vr.Name}' was defined on line {definedOn}, inside a block that has ended",
                    "A name lasts until the 'Done.' of the block it was defined in, and no further",
                    vr.Line, vr.Column,
                    $"use '{vr.Name}' after that block's 'Done.'",
                    // A failure and an exception are Cufet's to define, not the writer's.
                    vr.Name is "the failure" or "the exception"
                        ? $"Use it before that 'Done.': {vr.Name} is known only inside the handler that caught it."
                        : "Use it before the 'Done.', or define it before the block begins so it outlasts it.");

            if (NotAProjectYet(vr.Name, vr.Line, vr.Column, $"use '{vr.Name}' here") is { } besideIt)
                throw besideIt;

            if (IsABook(vr.Name))
                throw TypeError(
                    $"'{vr.Name}' is a book, and it is not pulled here",
                    $"A book's members can be used only inside 'Pull a book on {vr.Name}. … Done.', "
                  + "and the pull lasts until its 'Done.'",
                    vr.Line, vr.Column,
                    $"use '{vr.Name}' outside a pull on it",
                    $"Put this line inside 'Pull a book on {vr.Name}.', before its 'Done.'.");

            if (WordWithoutItsPhrase(vr) is { } missingType) throw missingType;
            throw TypeError(
                $"'{vr.Name}' isn't defined",
                "Nothing later in this block can give it a value — a name has to exist before it is used",
                vr.Line, vr.Column,
                $"use '{vr.Name}' here",
                $"Define it first: 'Define {vr.Name} as <value>.' — or check the spelling.");
        }

        // ★★ A detached body defers for exactly ONE kind of name, and only that kind. A pulled
        // module is a capability of the block that uses the body, so `math's pi` inside a method is
        // legitimate whenever the caller pulled `math` — that is the whole reason deferring exists.
        // It used to apply to EVERY name, which made a plain typo indistinguishable from a
        // capability and put off finding it until the line ran.
        //
        // ⚠ What deferred without this was dynamic scoping, and nothing wanted it: a body reaching
        // for `borrowed` — a LOCAL of whoever called it — checked clean and died at run time. The
        // lexical rule was already half in force, since a body using a top-level constant declared
        // further down was refused with a message recommending closures.
        //
        // ⚠ A body written INSIDE a pull is unaffected and never reaches here: SaveScopes carries
        // every pulled module and book into a detached body's scope, aliases included, so those
        // resolve lexically like any other name.
        // ★ Inside a method, a bare FIELD name is the commonest mistake there is — it is what several
        // other languages accept — and the message below advised declaring it as a module. Found by
        // writing the tutorial's lesson on objects, whose first method reads `width * depth`.
        if (TryLookup("one", out var receiver) && receiver.Type is ObjectType owner
            && FindFieldInOtOrPromoted(owner, vr.Name) is not null)
            throw TypeError(
                $"'{vr.Name}' is a field of '{owner.Name}', and inside its methods a field is reached through 'one'",
                null,
                vr.Line, vr.Column,
                $"use '{vr.Name}' on its own",
                $"Write 'one's {vr.Name}' — 'one' is the {owner.Name} the method was called on.");

        // ★ `Return tug * 2.` inside `tug`, where the parameter was meant. A method's own name is not
        // in scope in its body, so it read as undefined, and the advice was to make `tug` a module.
        // Found by the user, playing the tutorial's lesson on modules (2026-12-27).
        if (_checkingMethod is { } method && method.Name == vr.Name)
        {
            var given = string.Join(" and ", method.Parameters.Select(p => $"'{p.Name}'"));
            throw TypeError(
                $"'{vr.Name}' is the function this line is in, not a value",
                null,
                vr.Line, vr.Column,
                $"use '{vr.Name}' as a value",
                (method.Parameters.Count == 0 ? "" : $"It was given {given}, so check whether that is what you meant. ")
              + $"To run '{vr.Name}' again, cast it: 'cast one's {vr.Name}{(method.Parameters.Count == 0 ? "" : " on (…)")}'.");
        }

        if (MethodWithoutOne(vr.Name, vr.Line, vr.Column, "use") is { } needsOne) throw needsOne;

        if (!IsModuleName(vr.Name) && WordWithoutItsPhrase(vr) is { } noType)
            throw noType;
        if (!IsModuleName(vr.Name))
            throw TypeError(
                $"'{vr.Name}' isn't defined",
                "A function or method uses the names it can see where it is WRITTEN — plus any "
              + "module its caller pulled, and no module is named this",
                vr.Line, vr.Column,
                $"use '{vr.Name}' here",
                $"Define it first, take it as a parameter, or — if it is meant to be a module — "
              + $"declare it: 'Define object {vr.Name} with {ModuleInterface}:'.");

        // ★★ And only a MODULE's body may defer, which is narrower than it reads and is the whole
        // of the fix. The permission above exists because a pulled module is a capability of the
        // block that uses it — its methods run inside that block, so they inherit what it pulled,
        // and `CheckPendingPulls` verifies that at the pull site. A free function is never pulled
        // into anything: there is no block whose capabilities it inherits, and therefore no site at
        // which the debt could ever be checked.
        //
        // ⚠ Granting it the permission anyway is what produced BOTH holes this closes. A free
        // function reaching `math` recorded nothing, so a module calling that function had no need
        // to propagate; and `Define f as helper.` then `cast f on (…)` had no statically-known
        // callee to look one up for. Neither was a hard problem — both were a rule applied wider
        // than its own justification.
        if (_checkingModuleName is null)
            throw TypeError(
                $"'{vr.Name}' isn't pulled here",
                $"'{vr.Name}' is a module, and a function reaches one only where it is WRITTEN — "
              + "a module's methods inherit what their caller pulled, but a plain function has no "
              + "caller to inherit from",
                vr.Line, vr.Column,
                $"use '{vr.Name}' inside this function without pulling it",
                $"Pull it around the body: 'Pull a book on {vr.Name}. … Done.'");

        return null;
    }

    /// <summary>Another method of the same object, written without `one's` — or null.</summary>
    /// <remarks>
    /// The field's mistake above, made with a method. As a value it was told to declare a module, and
    /// cast it was told to declare a function, though the method was right there in the object.
    /// </remarks>
    private TypeException? MethodWithoutOne(string name, int line, int column, string doing)
    {
        if (!TryLookup("one", out var receiver) || receiver.Type is not ObjectType owner
            || FindMethodInOtOrPromoted(owner, name) is not { } method) return null;
        return TypeError(
            $"'{name}' is a method of '{owner.Name}', and inside its methods a method is reached through 'one'",
            null, line, column,
            $"{doing} '{name}' on its own",
            $"Write 'cast one's {name}{(method.ParameterTypes.Count == 0 ? "" : " on (…)")}' — 'one' is the {owner.Name} the method was called on.");
    }

    /// <summary>
    /// Drops the Cufet layer of every bundled book the program never pulls.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★ The prelude is prepended to EVERY program, so without this a one-line `State "hi".`
    /// carries all of `math` and `collections` into the emitted C — measured at 20 KB of program
    /// against 54 KB of runtime, which is exactly the ratio the runtime split was built to fix.
    /// A layer's members can only be reached through a pull, so a book nobody pulls is
    /// unreachable in its entirety and the whole definition goes.
    /// </para>
    /// <para>
    /// ⚠ It assumes no layer reaches into ANOTHER book's layer. That is true today (each calls
    /// only its own members, through `one`) and it is what keeps this a one-step drop rather
    /// than a reachability closure. A layer that pulls another book would need this to iterate.
    /// </para>
    /// <para>
    /// ★ A layer pulling ITSELF is the one case that exists, and it is the degenerate one: the
    /// `blueprints` helpers pull their own book to reach its native `checksum`, which adds no edge
    /// to close over. That pull is not recorded as the program's — see `_inPrelude` — so it neither
    /// keeps the layer alive nor drags another one in.
    /// </para>
    /// </remarks>
    /// <summary>
    /// The bundled book a privacy-renamed declaration belongs to, or null if it is not one.
    /// </summary>
    /// <remarks>
    /// ⚠ The kinds here are exactly the kinds <see cref="BookLoading.MakePrivate"/> renames. If a
    /// declaration is added there and not here, its body quietly returns to being emitted into
    /// every program — which is the bug this exists to close.
    /// </remarks>
    // The name a top-level declaration claims — the kinds MakePrivate renames.
    private static string? DeclaredName(IStatement statement) => statement switch
    {
        BindStatement b       => b.Name,
        DefineStatement d     => d.Name,
        ObjectDefinition o    => o.Name,
        InterfaceDefinition i => i.Name,
        _ => null,
    };

    private static string? OwningBook(IStatement statement)
    {
        if (DeclaredName(statement) is not { } name) return null;
        int at = name.LastIndexOf(" in ", StringComparison.Ordinal);
        if (at < 0) return null;
        var book = name[(at + 4)..];
        return BuiltinBooks.ContainsKey(book) ? book : null;
    }

    /// <summary>Whether a top-level statement of a checked program came from the bundled books.</summary>
    /// <remarks>
    /// ⚠ By name — a bundled book's own module, or a declaration renamed into one — and never by
    /// <see cref="PreludeStatements"/>, which holds what went IN: dropping templates, the re-check
    /// that fills them and the stash rewrite all hand back NEW book objects. MEASURED: 9 of the 72
    /// corpus files C# accepts kept a rebuilt book after a reference test. The names are sound for
    /// the same reason <see cref="DropUnpulledLayers"/> trusts them: a writer may not define a
    /// bundled book's name, and cannot write one with a space in it.
    /// ⚠ The books are <see cref="PreludeBooks"/>, not <see cref="BuiltinBooks"/> — `rabbit` has no
    /// native side, so it is in the one and not the other.
    /// </remarks>
    public static bool IsFromPrelude(IStatement statement)
    {
        if (DeclaredName(statement) is not { } name) return false;
        int at = name.LastIndexOf(" in ", StringComparison.Ordinal);
        var book = at < 0 ? name : name[(at + 4)..];
        return (at >= 0 || statement is ObjectDefinition)
            && PreludeBooks.Any(p => string.Equals(p.Book, book, StringComparison.OrdinalIgnoreCase));
    }

    private IReadOnlyList<IStatement> DropUnpulledLayers(IReadOnlyList<IStatement> statements)
    {
        if (_pulledBooks.Count == BuiltinBooks.Count) return statements;

        var kept = new List<IStatement>(statements.Count);
        foreach (var statement in statements)
        {
            // ⚠ NEEDED is wider than PULLED, and the difference is a whole file. A module's method
            // may name a book its own file never pulls — it inherits what the pulling block pulled
            // — so a library file defers `math` and pulls nothing. Dropping the layer there threw
            // away the only definition its code refers to, and the name then fell through to
            // `number`: `cufet check --native` reported `'round' can't be read from a number` on a
            // file that compiles perfectly as part of the program that pulls it.
            //
            // Keeping a layer nothing ends up using costs a definition nobody calls. Dropping one
            // something needs costs a false refusal on a valid file.
            if (statement is ObjectDefinition od
                && BuiltinBooks.ContainsKey(od.Name)
                && !_pulledBooks.Contains(od.Name)
                && !_moduleNeeds.Values.Any(needs => needs.Contains(od.Name)))
                continue;

            // ⚠⚠ AND THE LAYER'S PRIVATE HELPERS, which used to stay behind. `MakePrivate` renames
            // everything a book's file declares beside its module to "<name> in <book>", and only
            // the module was dropped above — so the bodies were emitted into EVERY compiled program
            // whether or not the book was pulled. MEASURED: `State "hello".` carried the whole
            // pattern engine, `cv_match_in_regex` and all.
            //
            // It was invisible while it was only dead weight. It stopped being invisible the first
            // time a helper used something the runtime SPLIT trims away: `blueprints` runs a
            // subprocess, `cufet_run_inherit` is only emitted for a program that runs one, and
            // every compiled program failed to link at once.
            //
            // ★ Trimmed at the LAST " in ", the same rule module type lifting uses, so a name that
            // contains the word survives having a book name after it.
            if (OwningBook(statement) is { } owner
                && !_pulledBooks.Contains(owner)
                && !_moduleNeeds.Values.Any(needs => needs.Contains(owner)))
                continue;

            kept.Add(statement);
        }
        return kept.Count == statements.Count ? statements : kept;
    }

    /// <summary>
    /// Check the program AS the prelude: its own top-level statements get the prelude's standing
    /// (a bundled book's name may be defined), and the embedded prelude is not prepended on top
    /// of it — which would otherwise make the same definition a duplicate. Set by the CLI for a
    /// file inside a `Prelude` directory, so the language's own source can be linted without
    /// tripping the guards that source exists to justify.
    /// </summary>
    public bool TreatProgramAsPrelude { get; init; }

    /// <summary>Prepends the prelude's statements, once.</summary>
    /// <remarks>
    /// ⚠ Only at depth 0. Check re-enters itself to splice in filled-in templates, and that inner
    /// program ALREADY carries the prelude — prepending again would redefine every name in it.
    /// </remarks>
    private Program WithPrelude(Program program)
    {
        if (_instantiationDepth > 0) return program;

        if (TreatProgramAsPrelude)
        {
            foreach (var statement in program.Statements) _preludeStatements.Add(statement);
            return program;
        }

        if (PreludeBooks.Count == 0) return program;

        var statements = new List<IStatement>();
        foreach (var (book, source) in PreludeBooks)
        {
            var parsed = new Parser(new Lexer.Lexer(source).Tokenize()).Parse().Statements;
            // ★★ THE SAME FILE PRIVACY AN EXTERNAL BOOK GETS. A bundled book is spliced in before
            // the loader ever runs, so it used to miss the loader's rename entirely — and a helper
            // declared beside the module in `math.cufe` would have been global to every Cufet
            // program on earth. The two kinds of book now agree.
            //
            // ⚠ A NO-OP TODAY, measured: every bundled book's only top-level statement is its own
            // module, so nothing is hidden and the statements come back unchanged. It matters the
            // first time one of them wants a constant at file scope — which is what made `log 2`
            // appear three times in `math.cufe` rather than once.
            statements.AddRange(BookLoading.MakePrivate(parsed, book));
        }
        foreach (var statement in statements) _preludeStatements.Add(statement);
        statements.AddRange(program.Statements);
        return new Program(statements);
    }

    /// <summary>The templates, handed to the checker that re-checks the spliced program.</summary>
    /// <remarks>
    /// ⚠⚠ The splice DROPS the templates — no backend may meet one — so a child that was not told
    /// about them could not fill anything. A call written at the top level is safe either way: it
    /// carries the filling this checker worked out. A call INSIDE a filled body is a fresh copy of
    /// the template's call and carries nothing, so `cast echo on (x)` in a generic that calls
    /// another generic was refused with "'echo' isn't defined". MEASURED 2026-10-02.
    /// ★ It still terminates: a filling that already exists is found, not rebuilt, so the child
    /// splices again only for one that is genuinely new — and the depth guard catches a template
    /// whose fillings never stop making new ones.
    /// </remarks>
    private void InheritTemplates(TypeChecker parent)
    {
        foreach (var (name, held) in parent._genericFunctions) _genericFunctions[name] = held;
        foreach (var (key, held) in parent._genericMethods) _genericMethods[key] = held;
        foreach (var (name, held) in parent._genericObjectDefs) _genericObjectDefs[name] = held;
        foreach (var (name, held) in parent._fillingArguments) _fillingArguments[name] = held;
        foreach (var (name, held) in parent._untoFillingMethods) _untoFillingMethods[name] = held;
        foreach (var (name, held) in parent._untoFillingGetters) _untoFillingGetters[name] = held;
        foreach (var (name, held) in parent._untoFillingSetters) _untoFillingSetters[name] = held;
    }

    /// <summary>
    /// Puts each filled-in method onto its owning definition, and drops the template it came from.
    /// </summary>
    /// <remarks>
    /// ⚠ Both backends emit an object's methods from its ObjectDefinition, not from the checker's
    /// tables — so a filling that exists only in `_objectDefs` is a member the type checker can see
    /// and neither backend can call.
    /// </remarks>
    private IReadOnlyList<IStatement> WithFilledMethods(IReadOnlyList<IStatement> statements)
    {
        if (_instantiatedMethods.Count == 0 && _genericMethods.Count == 0) return statements;

        var rebuilt = new List<IStatement>(statements.Count);
        foreach (var stmt in statements)
        {
            switch (stmt)
            {
                case PullStatement pull:
                    rebuilt.Add(pull with { Body = WithFilledMethods(pull.Body) });
                    continue;

                // ⚠ Or a definition that holds NO template any more but has new fillings: in a
                // re-check the templates were dropped already, and a filled body may still fill
                // the method again with another type.
                case ObjectDefinition od
                    when od.Methods.Any(m => _genericMethods.ContainsKey((od.Name, m.Name)))
                         || _instantiatedMethods.ContainsKey(od.Name):
                {
                    var kept = od.Methods
                        .Where(m => !_genericMethods.ContainsKey((od.Name, m.Name)))
                        .ToList();
                    if (_instantiatedMethods.TryGetValue(od.Name, out var filled))
                        kept.AddRange(filled.Values.Where(f => !kept.Any(k => k.Name == f.Name)));
                    rebuilt.Add(od with { Methods = kept });
                    continue;
                }

                default:
                    rebuilt.Add(stmt);
                    continue;
            }
        }
        return rebuilt;
    }

    /// <summary>Drops templates — object and function alike — reaching through `Pull` bodies.</summary>
    // Every `unto` target whose members have already been folded into the type they name: a
    // TEMPLATE (merged at the hoist, so each filling carries a copy) or a FILLING (merged by
    // Instantiate). The statements that declared them must not survive into the re-check — the
    // template is being deleted out from under them, and the filling already holds them, so left
    // behind they are either attached to nothing or attached twice.
    private HashSet<string> UntoAbsorbedTargets()
    {
        var absorbed = _genericObjectDefs.Keys.ToHashSet(StringComparer.Ordinal);
        absorbed.UnionWith(_untoFillingMethods.Keys);
        absorbed.UnionWith(_untoFillingGetters.Keys);
        absorbed.UnionWith(_untoFillingSetters.Keys);
        return absorbed;
    }

    // `stack of number` is a filling of `stack` — the name the front end gives one, which no writer
    // could type as an identifier because it has spaces in it.
    private bool IsFillingOfKnownTemplate(string name)
    {
        int at = name.IndexOf(" of ", StringComparison.Ordinal);
        return at > 0 && _genericObjectDefs.ContainsKey(name[..at]);
    }

    private static IReadOnlyList<IStatement> WithoutTemplates(
        IReadOnlyList<IStatement> statements, HashSet<string> genericFunctions,
        HashSet<string>? templateNames = null)
    {
        var kept = new List<IStatement>(statements.Count);
        foreach (var stmt in statements)
        {
            switch (stmt)
            {
                case ObjectDefinition { TypeParameters.Count: > 0 }:
                    continue;
                case BindStatement bind when genericFunctions.Contains(bind.Name):
                    continue;
                // ⚠ An `unto` member aimed at a TEMPLATE goes wherever the template goes. It was
                // merged into the template at the hoist, so every filling already carries its own
                // copy; the original statement names a type that this splice is in the middle of
                // deleting. Left behind, it reaches the re-check as a member attached to nothing
                // and is refused with "'stack' is not a defined object type" — a leftover of the
                // same kind, and for the same reason, as the template struct this function exists
                // to stop the backend from meeting.
                case BindStatement { UntoType: { } bindUnto } when templateNames?.Contains(bindUnto) == true:
                    continue;
                case GetterDeclaration { UntoType: { } getUnto } when templateNames?.Contains(getUnto) == true:
                    continue;
                case SetterDeclaration { UntoType: { } setUnto } when templateNames?.Contains(setUnto) == true:
                    continue;
                case PullStatement pull:
                    kept.Add(pull with { Body = WithoutTemplates(pull.Body, genericFunctions, templateNames) });
                    continue;
                // ⚠ A template written INSIDE a block — a rabbit, a function — comes out too. Its
                // fillings are spliced in at the top level like any other's, but the template
                // itself was left where it stood, and the compiler emitted a struct for it whose
                // field was the blank: gcc refused `cd_element`. Found by the 2026-11-29 sweep.
                default:
                    kept.Add(AstRebuilder.Apply([stmt], t => t,
                        splice: s => s is ObjectDefinition { TypeParameters.Count: > 0 } ? [] : null)[0]);
                    continue;
            }
        }
        return kept;
    }

    // Resolves every placeholder ObjectType reference stored inside _objectDefs (field types,
    // method signatures, getter/setter types) and in global-scope function signatures, so that
    // by the time inference begins no placeholder can survive into a type-check result.
    // Runs after Pass1Hoist (all types registered) and before any body-checking.
    private void Pass2ResolveTypes()
    {
        var names = _objectDefs.Keys.ToList();
        foreach (var name in names)
        {
            var ot = _objectDefs[name];
            try
            {
                var positionals = ot.PositionalTypes.Select(ResolveParamType).ToList();
                var named       = ot.NamedFields.Select(f => (f.FieldName, ResolveParamType(f.FieldType))).ToList();
                var methods     = ot.Methods.Select(m => (m.MethodName, (FunctionType)ResolveParamType(m.Signature))).ToList();
                var getters     = ot.Getters.Select(g => (g.GetterName, ResolveParamType(g.ReturnType))).ToList();
                var setters     = ot.Setters.Select(s => (s.SetterName, ResolveParamType(s.ParamType), s.ParamName)).ToList();
                _objectDefs[name] = new ObjectType(
                    ot.Name, positionals, named, methods, getters, setters,
                    ot.EmbeddedTypeName, ot.ConformedInterfaces, ot.Constructors, ot.Unmaker,
                    ot.PermanentFields.ToList());   // ★ rebuilt here — dropping it loses the whole feature
            }
            catch (TypeException ex) when (IsUnplaced(ex) && _winningDefinition.TryGetValue(name, out var written))
            {
                throw Placed(ex, written.Line, written.Column);
            }
        }
        // Also resolve function signatures registered in global scope by Pass1Hoist so
        // InferType on function references returns fully-resolved FunctionTypes directly.
        foreach (var (key, ti) in Scope.ToList())
            if (ti.Type is FunctionType)
            {
                try { Scope[key] = ti with { Type = ResolveParamType(ti.Type) }; }
                catch (TypeException ex) when (IsUnplaced(ex)) { throw Placed(ex, ti.EstablishingLine, 1); }
            }
    }

    // Built-in stream binding — seeded into every scope (global and each fresh function scope)
    // so 'the input' is visible everywhere, including inside function bodies.
    private static readonly TypeInfo BuiltinInput =
        new TypeInfo(new ReadableStreamType(CufetType.Text), new VariableReference("input", 0, 0), 0);

    /// <summary>`the output` — standard output, as the stream you can write a PART of a line to.</summary>
    /// <remarks>
    /// <para>
    /// ⭐⭐ **The symmetry that was missing.** `the input` has been a `readable stream of text`
    /// since streams existed, and REFERENCE already said "a readable stream of text works anywhere
    /// `the input` works" — but there was nothing on the other side, so a program could READ
    /// standard input and could not WRITE standard output. `State` ends a line, always, which is
    /// right for a program saying something and wrong for a prompt.
    /// </para>
    /// <para>
    /// ★ It cost no keyword, no grammar and no type. `Write &lt;text&gt; to &lt;stream&gt;.` already
    /// existed for file streams, `writable stream of text` already existed as a type, and the
    /// direction is already statically enforced — so READING from `the output` is refused by the
    /// machinery that was already there rather than by anything written for it.
    /// </para>
    /// <para>
    /// ⚠ The word now means two things, exactly as `input` already did: `output &lt;v&gt;` inside a
    /// pipe stage sends a value downstream, and `the output` is where a program prints.
    /// `examples/concurrency/parallelsum.cufe` uses `from input` and `output s` in adjacent lines
    /// and has since pipes shipped, so this is symmetric with a decision already made rather than
    /// a new compromise.
    /// </para>
    /// <para>
    /// ⚠ Seeded like `input`, into the global scope AND every fresh function scope, so a body
    /// written anywhere can print. That also means `Define output as …` is refused with "already
    /// defined in this scope" — the same price `input` charges.
    /// </para>
    /// </remarks>
    private static readonly TypeInfo BuiltinOutput =
        new TypeInfo(new WritableStreamType(CufetType.Text), new VariableReference("output", 0, 0), 0);

    // Flattens statements through Pull...Done scope bodies so that Bind/Object/etc. declarations
    // inside Pull scopes are visible to the hoisting passes (hoisting is transparent to Pull scopes).
    // ⭐ public, not private: BOTH backends need the same answer to "which scopes is hoisting
    // transparent to", and the interpreter's byte-identical twin of this method is exactly where
    // the two halves of the rule drifted — the checker treated a rabbit-block `permanently` as a
    // shared constant and the interpreter did not. One answer, asked in one place. (Public rather
    // than internal because the compiler is its own assembly.)
    public static IEnumerable<IStatement> FlattenHoistable(IEnumerable<IStatement> stmts)
    {
        foreach (var s in stmts)
        {
            yield return s;
            if (s is PullStatement ps)
                foreach (var inner in FlattenHoistable(ps.Body)) yield return inner;
            if (s is PullRabbitStatement prs)
                foreach (var inner in FlattenHoistable(prs.Body)) yield return inner;
        }
    }

    // Pass 1: register interfaces (1a), then object types — merged with their 'unto' methods
    // (1b) — then function signatures, excluding 'unto' methods, which are not free
    // functions (1c). Interfaces registered first so object conformance declarations can be
    // validated against them.
    /// <summary>
    /// Puts the types a pulled book introduces into scope before any SIGNATURE is resolved.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⭐⭐ A book-introduced type has to be resolvable where a type is WRITTEN, not only where a
    /// value is built. A function declared inside `Pull a book on blueprints:` may say
    /// `Bind series of step to blueprint:` — and its signature is resolved by
    /// <c>Pass2ResolveTypes</c>, which runs before any pull site is walked. The name was still
    /// unknown there, so <c>ResolveParamType</c> left it an ObjectType shell and the signature kept
    /// a placeholder for good.
    /// </para>
    /// <para>
    /// ⚠ MEASURED, and the symptom is why this is worth the pass: the blueprint checked CLEAN and
    /// then failed where its result met the walker — <i>"must be a series of record (…), but you
    /// passed a series of step objects"</i>. The body was fine throughout, because by then the pull
    /// had registered the name. Only the signature was wrong, and only against another file's type.
    /// </para>
    /// <para>
    /// ⚠ ONLY for books the program actually pulls. `matrix` written without pulling `collections`
    /// must still reach the "pull it first" refusal that ResolveParamType's next arm exists to
    /// produce — so this widens what a type NAME reaches, and never what an unpulled book offers.
    /// </para>
    /// <para>
    /// ⚠⚠ FOR THE RESOLVE ONLY, and the caller takes the names away again. A book's type is
    /// LEXICALLY SCOPED to its pull — close the block and `matrix` stops being a type, which
    /// <c>BookType_IsStillUnavailableOutsideTheBooksScope</c> pins. Registering these program-wide
    /// broke exactly that test, which is the guarantee doing its job: signature resolution is flat
    /// and has no blocks to be scoped by, so it gets the names; <c>CheckBlock</c>, which is where
    /// lexical scope means anything, does not.
    /// </para>
    /// <para>Returns the names it added, so only those are removed afterwards.</para>
    /// </remarks>
    private List<string> RegisterPulledBookTypes(Program program)
    {
        var added = new List<string>();
        foreach (var top in program.Statements)
        {
            // ⚠⚠ A BOOK'S OWN DECLARATIONS PULL FOR THEIR OWN REASONS, and that is not the program
            // asking. `bp-stamp in blueprints` pulls `blueprints` to reach the native `checksum` —
            // the only way a free function can reach a book — so counting it put `step` in scope
            // for every program on earth. MEASURED: a program that pulled nothing could name the
            // type. Same trap and same test as `_inPrelude` in CheckBlock, by the name MakePrivate
            // gave the declaration; twice in one day, which is what says it is a shape rather than
            // an accident.
            if (OwningBook(top) is not null) continue;

            foreach (var stmt in AstSearch.EveryStatement([top]))
            {
                if (stmt is not PullStatement pull) continue;
                foreach (var (bookName, _) in pull.Books)
                {
                    if (!BuiltinBooks.TryGetValue(bookName, out var book)) continue;
                    foreach (var (typeName, typeObj) in book.IntroducedTypes)
                    {
                        var key = typeName.ToLowerInvariant();
                        // ⚠ Never claim a name something else already owns — only what this put
                        // in may be taken out, or the removal would delete a writer's own type.
                        if (_typeScopes[^1].ContainsKey(key)) continue;
                        RegisterScopedType(key, typeObj);
                        added.Add(key);
                    }
                }
            }
        }
        return added;
    }

    private void Pass1Hoist(Program program)
    {
        foreach (var stmt in AstSearch.EveryStatement(program.Statements))
        {
            if (stmt is not InterfaceDefinition ifd) continue;
            _interfaceDefs[ifd.Name] = ifd;
        }

        // Gather 'unto'-attached methods/getters/setters by target type name before building ObjectTypes,
        // so their signatures merge into the type's member set regardless of declaration order.
        var untoMethodsByType  = new Dictionary<string, List<BindStatement>>();
        var untoGettersByType  = new Dictionary<string, List<GetterDeclaration>>();
        var untoSettersByType  = new Dictionary<string, List<SetterDeclaration>>();
        foreach (var stmt in AstSearch.EveryStatement(program.Statements))
        {
            // ★ `unto` may not target a bundled book. The book's Cufet layer is an ordinary
            // registered object, so without this an `unto collections` method would splice a
            // writer's member straight onto the layer — the shadowing hole the definition guard
            // below closes, reopened through a side door.
            var (untoName, untoLine, untoCol) = stmt switch
            {
                BindStatement     { UntoType: { } t } b2 => (t, b2.Line, b2.Column),
                GetterDeclaration { UntoType: { } t } g2 => (t, g2.Line, g2.Column),
                SetterDeclaration { UntoType: { } t } s2 => (t, s2.Line, s2.Column),
                _ => (null as string, 0, 0),
            };
            if (untoName != null && IsBundledModuleName(untoName))
                throw TypeError(
                    $"'{untoName}' comes with the language, so 'unto' can't add members to it",
                    null, untoLine, untoCol,
                    $"attach a member unto '{untoName}'",
                    "Define your own module object and pull it alongside the book instead.");

            if (stmt is BindStatement { UntoType: { } mUnt } bind)
            {
                if (!untoMethodsByType.TryGetValue(mUnt, out var mList))
                    untoMethodsByType[mUnt] = mList = [];
                mList.Add(bind);
            }
            else if (stmt is GetterDeclaration { UntoType: { } gUnt } getter)
            {
                if (!untoGettersByType.TryGetValue(gUnt, out var gList))
                    untoGettersByType[gUnt] = gList = [];
                gList.Add(getter);
            }
            else if (stmt is SetterDeclaration { UntoType: { } sUnt } setter)
            {
                if (!untoSettersByType.TryGetValue(sUnt, out var sList))
                    untoSettersByType[sUnt] = sList = [];
                sList.Add(setter);
            }
        }

        foreach (var stmt in AstSearch.EveryStatement(program.Statements))
        {
            if (stmt is not ObjectDefinition od) continue;

            // ★ A bundled book's name belongs to the bundled book. The prelude's own definition of
            // it is the one exception — that IS the book's Cufet layer — and it is recognized by
            // reference, so a writer's definition of the same name is refused rather than silently
            // shadowing (or being shadowed by) the book at the pull site.
            if (_instantiationDepth == 0
                && IsBundledModuleName(od.Name)
                && !_preludeStatements.Contains(stmt))
                throw TypeError(
                    $"'{od.Name}' comes with the language, so its name can't be used for a new object",
                    null, od.Line, od.Column,
                    $"define an object named '{od.Name}'",
                    // A book is pulled as one, so 'Pull math.' is itself refused; only the rabbit is pulled by its name.
                    od.Name.Equals(RabbitModuleName, StringComparison.OrdinalIgnoreCase)
                        ? $"Pick another name — 'Pull a {od.Name}.' always finds the one the language ships."
                        : $"Pick another name — 'Pull a book on {od.Name}.' always finds the one the language ships.");

            // ★ Two methods of one name written in the body are refused as an `unto` one is. Until
            // 2026-11-25 only the `unto` pair was compared, and two nested ones were accepted with
            // nothing said: the interpreter ran the first, and nothing told the reader which.
            var nestedSeen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var nested in od.Methods)
                if (!nestedSeen.Add(nested.Name))
                    throw TypeError(
                        $"'{od.Name}' already has a method '{nested.Name}'",
                        null, nested.Line, nested.Column,
                        $"declare another method named '{nested.Name}' for '{od.Name}'",
                        "Method names must be unique per type, whether declared nested or with 'unto'. Rename one of them.");

            var methodSigs = od.Methods
                .Select(m => (m.Name, MethodSignature(m, od.Name)))
                .ToList();
            var getterSigs = od.Getters.Select(g => (g.Name, g.ReturnType)).ToList();
            var setterSigs = od.Setters.Select(s => (s.Name, s.ParamType, s.ParamName)).ToList();

            untoMethodsByType.Remove(od.Name, out var untoMethods);
            if (untoMethods is not null)
            {
                foreach (var um in untoMethods)
                {
                    if (methodSigs.Any(s => s.Name == um.Name))
                        throw TypeError(
                            $"'{od.Name}' already has a method '{um.Name}'",
                            null, um.Line, um.Column,
                            $"declare another method named '{um.Name}' for '{od.Name}'",
                            "Method names must be unique per type, whether declared nested or with 'unto'. Rename one of them.");
                    methodSigs.Add((um.Name, MethodSignature(um, od.Name)));
                }
            }

            untoGettersByType.Remove(od.Name, out var untoGetters);
            if (untoGetters is not null)
            {
                foreach (var ug in untoGetters)
                {
                    if (getterSigs.Any(g => g.Item1 == ug.Name))
                        throw TypeError(
                            $"'{od.Name}' already has a getter '{ug.Name}'",
                            null, ug.Line, ug.Column,
                            $"declare another getter named '{ug.Name}' for '{od.Name}'",
                            "Getter names must be unique per type. Rename one of them.");
                    getterSigs.Add((ug.Name, ug.ReturnType));
                }
            }

            untoSettersByType.Remove(od.Name, out var untoSetters);
            if (untoSetters is not null)
            {
                foreach (var us in untoSetters)
                {
                    if (setterSigs.Any(s => s.Item1 == us.Name))
                        throw TypeError(
                            $"'{od.Name}' already has a setter '{us.Name}'",
                            null, us.Line, us.Column,
                            $"declare another setter named '{us.Name}' for '{od.Name}'",
                            "Setter names must be unique per type. Rename one of them.");
                    setterSigs.Add((us.Name, us.ParamType, us.ParamName));
                }
            }

            // ★ A parameterized definition is a TEMPLATE, not a type. Registering it as one would
            // send Pass2ResolveTypes hunting for a type named `element`, which is the writer's
            // blank rather than anything defined — so it is held aside and instantiated on demand,
            // once per filling, the way an interface-taking function is specialized per conformer.
            if (od.TypeParameters is { Count: > 0 })
            {
                // ★★ An `unto` member aimed at a TEMPLATE joins the template itself, so every
                // filling gets it. That is not a new capability: a body written against a blank is
                // exactly what a method INSIDE the template already is, and `unto` has always meant
                // "the same member, written elsewhere". Refusing it here was the one place the
                // language broke that equivalence — and it broke it by crashing.
                //
                // ⚠ Merged BEFORE the template is stored, because `GenericInstantiation.Fill`
                // substitutes the blank across whatever the template holds. A member added after
                // would never have `element` replaced by the filling.
                //
                // ⚠ `UntoType` is cleared on the way in. Once merged the member IS a nested one,
                // and leaving the marker set would send each filled copy back through
                // CheckUntoMethod looking for a type named after the template.
                _genericObjectDefs[od.Name] = od with
                {
                    Methods = [.. od.Methods, .. (untoMethods  ?? []).Select(m => m with { UntoType = null })],
                    Getters = [.. od.Getters, .. (untoGetters  ?? []).Select(g => g with { UntoType = null })],
                    Setters = [.. od.Setters, .. (untoSetters  ?? []).Select(t => t with { UntoType = null })],
                };
                continue;
            }

            // ★★ Which DEFINITION won, not just which type. A name may be declared more than once
            // and the last one wins — the same rule shadowing follows everywhere else here — but the
            // superseded definition is still a statement in the program, and something has to know
            // it lost. Without this its BODY was checked against the WINNER's shape, so
            //
            //     Define object point with (the number x): … Done.
            //     Define object point with (the number y): … Done.
            //
            // reported "'point' has no field named 'x'" on the line that declares `x`. Correct code,
            // blamed for a definition further down the file.
            _winningDefinition[od.Name] = od;

            _objectDefs[od.Name] = new ObjectType(
                od.Name, od.PositionalTypes, od.NamedFields, methodSigs,
                getterSigs, setterSigs,
                od.EmbeddedTypeName, od.ConformedInterfaces,
                permanentFields: od.PermanentFields);
        }

        // ★ Blanks on METHODS, which is what a book written in Cufet needs — its members are
        // methods on a module object, and `unique` is `series of element` → `series of element`
        // there just as it is at the top level.
        //
        // ⚠ A SEPARATE pass, after every type NAME is registered, and the ordering is the
        // correctness. Asking IsKnownTypeName inside the loop above consults a half-built table, so
        // a method taking a type defined further down the file reads as a blank — and under the
        // twice rule a method with two such parameters would quietly turn generic instead of
        // erroring, which is precisely what that rule exists to prevent.
        foreach (var stmt in AstSearch.EveryStatement(program.Statements))
        {
            if (stmt is not ObjectDefinition od || od.TypeParameters is { Count: > 0 }) continue;
            if (!_objectDefs.TryGetValue(od.Name, out var ot)) continue;

            // ⚠ Only the WINNER's defaults. A superseded definition is never checked, so its
            // defaults leaked into the winner unchecked: a text default filled a number field.
            bool superseded = _winningDefinition.TryGetValue(od.Name, out var winner) && !ReferenceEquals(winner, od);
            if (!superseded && od.FieldDefaults is { Count: > 0 } defaults) _fieldDefaults[od.Name] = defaults;

            foreach (var method in od.Methods)
            {
                var blanks = SignatureBlanks(method);
                if (blanks.Count > 0) _genericMethods[(od.Name, method.Name)] = (method, blanks);
            }

            // A held-aside method is not a member yet: its signature names no types. Each FILLING
            // is registered instead, when a call says what fills it.
            if (od.Methods.Any(m => _genericMethods.ContainsKey((od.Name, m.Name))))
                _objectDefs[od.Name] = WithMethods(ot,
                    ot.Methods.Where(m => !_genericMethods.ContainsKey((od.Name, m.MethodName))).ToList());
        }

        // ★ Before anything is called undefined: a name like `stack of number` is a FILLING of a
        // template that does exist. It is not in _objectDefs yet and may never be, so it cannot be
        // validated here — it is handed to Instantiate, which is where that type is made.
        foreach (var fillingName in untoMethodsByType.Keys.Concat(untoGettersByType.Keys)
                                                     .Concat(untoSettersByType.Keys)
                                                     .Distinct(StringComparer.Ordinal).ToList())
        {
            if (!IsFillingOfKnownTemplate(fillingName)) continue;
            if (untoMethodsByType.Remove(fillingName, out var fm)) _untoFillingMethods[fillingName] = fm;
            if (untoGettersByType.Remove(fillingName, out var fg)) _untoFillingGetters[fillingName] = fg;
            if (untoSettersByType.Remove(fillingName, out var fs)) _untoFillingSetters[fillingName] = fs;
        }

        // Anything left in unto* dictionaries targets a name that isn't a defined object type.
        foreach (var (targetName, methods) in untoMethodsByType)
        {
            var reason = _interfaceDefs.ContainsKey(targetName)
                ? $"'{targetName}' is an interface, not an object type — methods can't be attached to it with 'unto'"
                : $"'{targetName}' is not a defined object type";
            throw TypeError(
                reason, null, methods[0].Line, methods[0].Column,
                $"declare a method unto '{targetName}'",
                $"'unto' only attaches methods to object types defined in this program. Define 'object {targetName}' first, or check the spelling.");
        }
        foreach (var (targetName, getters) in untoGettersByType)
            throw TypeError(
                $"'{targetName}' is not a defined object type",
                null, getters[0].Line, getters[0].Column,
                $"declare a getter unto '{targetName}'",
                $"'unto' only attaches getters to object types defined in this program. Define 'object {targetName}' first, or check the spelling.");
        foreach (var (targetName, setters) in untoSettersByType)
            throw TypeError(
                $"'{targetName}' is not a defined object type",
                null, setters[0].Line, setters[0].Column,
                $"declare a setter unto '{targetName}'",
                $"'unto' only attaches setters to object types defined in this program. Define 'object {targetName}' first, or check the spelling.");

        // ⚠⚠ Two free functions with one name used to be ACCEPTED, silently, and the later one
        // won — this loop writes `Scope[bind.Name]` with no occupancy check, and `check` reported
        // "No problems found" for a file declaring the same signature twice. That is the one place
        // in the language where two readings quietly collapsed into one, everywhere else being a
        // refusal: two overloads on an ordered pair, a name that is both method and free function,
        // a `Judge` that misses a case.
        //
        // ★ ALL duplicates, not just identical signatures. Different parameter types is the shape
        // dispatch will eventually give a meaning to, and until it does, letting it through leaves
        // exactly the silent trap this closes — the later one winning while the writer believes
        // both are reachable.
        var declaredHere = new Dictionary<string, BindStatement>(StringComparer.Ordinal);

        foreach (var stmt in FlattenHoistable(program.Statements))
        {
            if (stmt is not BindStatement bind) continue;
            if (bind.UntoType != null) continue; // 'unto' methods are not free functions

            if (declaredHere.TryGetValue(bind.Name, out var alreadyDeclared))
                throw TypeError(
                    $"'{bind.Name}' is declared twice",
                    $"It was already declared on line {alreadyDeclared.Line}",
                    bind.Line, bind.Column,
                    $"declare '{bind.Name}' again",
                    "Two functions cannot share a name — the second would silently replace the "
                    + "first. Rename one of them.");
            declaredHere[bind.Name] = bind;

            var paramTypes = bind.Parameters.Select(p => p.Type).ToList();

            // ★ A burying function's CALL type is `stash of T`, not T. Recording it here rather than
            // special-casing the cast site means `cast f on (…)` infers a stash with no change to
            // call inference at all — the difference lives entirely in the signature, which is where
            // the difference actually is.
            if (BuriesValues(bind))
            {
                _buryingFunctions.Add(bind.Name);
                if (bind.ReturnType == null)
                    throw TypeError(
                        $"'{bind.Name}' buries values, so it has to say what kind",
                        null, bind.Line, bind.Column,
                        $"declare '{bind.Name}' as void when it buries",
                        $"A burying function's declared type is the type of what it buries: "
                        + $"'Bind number to {bind.Name}' hands back a stash of number.");
            }

            // ★ A function may leave a BLANK too — `Bind series of element to unique, given (the
            // series of element xs)`. It has no slot to declare one in the way an object does, so
            // the signature introduces it: a type name that names nothing, appearing at least
            // TWICE. Twice is what keeps a typo a typo — `given (the nubmer n)` mentions its
            // mistake once, so it stays an unknown type rather than quietly turning the function
            // generic. Every real case uses its blank twice by nature, because the whole point is
            // that two positions agree.
            var blanks = SignatureBlanks(bind);
            if (blanks.Count > 0)
            {
                _genericFunctions[bind.Name] = (bind, blanks);
                continue;   // not an ordinary function: its signature names no types yet
            }

            // ★ The DECLARED return type is resolved here, the same way a parameter's is at the
            // body (CheckBind) and a constructor's is just below. Without it `Bind stack of number
            // to make:` registered the parser's shell, so the call site got a blank-less `stack`
            // and a correct `Return a new stack of number` was refused with "declared to give back
            // a stack". Object definitions are registered above this loop, so the resolution has
            // everything it needs. Blanks never reach here — a generic signature `continue`s.
            CufetType? hoistedReturn;
            try { hoistedReturn = ResolvedDeclaredType(bind.ReturnType); }
            catch (TypeException ex) when (IsUnplaced(ex)) { throw Placed(ex, bind.Line, bind.Column); }
            Scope[bind.Name] = new TypeInfo(
                new FunctionType(paramTypes,
                    _buryingFunctions.Contains(bind.Name) && hoistedReturn != null
                        ? new StashType(hoistedReturn)
                        : hoistedReturn)
                { ParameterNames = bind.Parameters.Select(p => p.Name).ToList() },
                new VariableReference(bind.Name, 0, 0),
                bind.Line);
            _freeBinds[bind.Name] = bind;   // so a pipe can re-check this body with a known input type
        }

        // Gather named constructors ('Bind making a <type> to <name>'), validate their target types,
        // register them on ObjectType.Constructors, and fix up their scope entries so the return type
        // is the canonical ObjectType instance (not the shell produced by the parser).
        var ctorsByType = new Dictionary<string, List<BindStatement>>();
        foreach (var stmt in AstSearch.EveryStatement(program.Statements))
        {
            if (stmt is not BindStatement bind || bind.ConstructsTypeName == null) continue;
            // ★ HERE, before it is registered as a free function below — CheckStatement sends every
            // `unto` Bind to CheckUntoMethod, so a refusal at the body was never reached, and the
            // maker checked clean as a free function that the interpreter never defines.
            if (bind.UntoType != null)
                throw TypeError(
                    $"a maker can't also be an 'unto' method",
                    null, bind.Line, bind.Column,
                    $"declare 'Bind making a {bind.ConstructsTypeName} to {bind.Name} unto ...'",
                    "Makers are free functions — they can't be attached to a type with 'unto'.");
            if (!ctorsByType.TryGetValue(bind.ConstructsTypeName, out var cList))
                ctorsByType[bind.ConstructsTypeName] = cList = [];
            cList.Add(bind);
        }
        foreach (var (typeName, ctors) in ctorsByType)
        {
            if (!_objectDefs.TryGetValue(typeName, out var ot))
                throw TypeError(
                    $"'{typeName}' is not a defined object type — 'making a {typeName}' has no type to register on",
                    null, ctors[0].Line, ctors[0].Column,
                    $"declare a maker for '{typeName}'",
                    $"Define 'object {typeName}' before declaring makers for it, or check the spelling.");

            var newCtorNames = ot.Constructors.ToList();
            foreach (var ctor in ctors)
            {
                if (newCtorNames.Contains(ctor.Name))
                    throw TypeError(
                        $"'{typeName}' already has a maker named '{ctor.Name}'",
                        null, ctor.Line, ctor.Column,
                        $"declare another maker named '{ctor.Name}' for '{typeName}'",
                        "Maker names must be unique per type. Rename one of them.");
                newCtorNames.Add(ctor.Name);

                // Fix up scope entry: resolve the shell ObjectType to the canonical instance.
                var resolvedReturn = ctor.ReturnType is FailureType ft
                    ? (CufetType)new FailureType(ot)
                    : ot;
                var paramTypes = ctor.Parameters.Select(p => p.Type).ToList();
                Scope[ctor.Name] = new TypeInfo(
                    new FunctionType(paramTypes, resolvedReturn)
                    { ParameterNames = ctor.Parameters.Select(p => p.Name).ToList() },
                    new VariableReference(ctor.Name, 0, 0),
                    ctor.Line);
            }

            _objectDefs[typeName] = new ObjectType(
                ot.Name, ot.PositionalTypes, ot.NamedFields, ot.Methods,
                ot.Getters, ot.Setters, ot.EmbeddedTypeName, ot.ConformedInterfaces,
                newCtorNames, ot.Unmaker, ot.PermanentFields.ToList());
        }

        // Gather destructors ('Bind unmaking a <type> to <name>'), validate, register on ObjectType.Unmaker.
        // Exactly one destructor per type; a second 'unmaking a <type>' is a declaration-time error.
        var unmakeByType = new Dictionary<string, UnmakerDeclaration>();
        foreach (var stmt in AstSearch.EveryStatement(program.Statements))
        {
            if (stmt is not UnmakerDeclaration ud) continue;
            if (unmakeByType.ContainsKey(ud.UnmakesTypeName))
                throw TypeError(
                    $"'{ud.UnmakesTypeName}' already has an unmaker — 'Bind unmaking a {ud.UnmakesTypeName}' appeared twice",
                    null, ud.Line, ud.Column,
                    $"declare a second unmaker for '{ud.UnmakesTypeName}'",
                    "Remove the duplicate. Each type has exactly one unmaker — one way to die.");
            unmakeByType[ud.UnmakesTypeName] = ud;
        }
        foreach (var (typeName, ud) in unmakeByType)
        {
            if (!_objectDefs.TryGetValue(typeName, out var ot))
                throw TypeError(
                    $"'{typeName}' is not a defined object type — 'unmaking a {typeName}' has no type to register on",
                    null, ud.Line, ud.Column,
                    $"declare an unmaker for '{typeName}'",
                    $"Define 'object {typeName}' before declaring an unmaker for it, or check the spelling.");
            _objectDefs[typeName] = new ObjectType(
                ot.Name, ot.PositionalTypes, ot.NamedFields, ot.Methods,
                ot.Getters, ot.Setters, ot.EmbeddedTypeName, ot.ConformedInterfaces,
                ot.Constructors, ud.Name, ot.PermanentFields.ToList());
        }
    }

    private void CheckStatement(IStatement stmt)
    {
        try
        {
            CheckStatementItself(stmt);
            if (WrittenInto(stmt) is { } target && PlaceOf(stmt) is var at) NoteSharedWrite(stmt, target, at.Line, at.Column);
        }
        catch (TypeException e) when (IsUnplaced(e) && PlaceOf(stmt) is { Line: > 0 } place)
        {
            throw Placed(e, place.Line, place.Column);
        }
    }

    /// <summary>
    /// A refusal that says nothing of where: thrown resolving a written TYPE, which carries no place.
    /// </summary>
    /// <remarks>
    /// ⚠ Judged by its words, so the Cufet checker (`placed-refusal`), which has only the words, judges
    /// alike. ★ The place given is where the statement or definition STARTS, and it says so: the type
    /// may be lines further down, and a wrong line is worse than a broad one.
    /// </remarks>
    private static bool IsUnplaced(TypeException e) =>
        e.Message.StartsWith("That doesn't work", StringComparison.Ordinal)
        && !e.Message.Contains("\nHere on line ") && !e.Message.Contains("\nThis is in what starts on line ");

    private static TypeException Placed(TypeException e, int line, int column)
    {
        if (line <= 0 || !IsUnplaced(e)) return e;
        var where = $"\nThis is in what starts on line {SourceMap.Display(line)}.";
        int cut = e.Message.IndexOf("\n\n", StringComparison.Ordinal);
        return new TypeException(cut < 0 ? e.Message + where : e.Message.Insert(cut, where), line, column);
    }

    private static (int Line, int Column) PlaceOf(IStatement stmt) =>
        stmt.GetType().GetProperty("Line")?.GetValue(stmt) is int line
            ? (line, stmt.GetType().GetProperty("Column")?.GetValue(stmt) as int? ?? 1)
            : (0, 0);

    private void CheckStatementItself(IStatement stmt)
    {
        switch (stmt)
        {
            case DefineStatement define:
                CheckDefine(define);
                break;
            case BecomesStatement becomes:
                CheckBecomes(becomes);
                break;
            case StateStatement state:
                _ = InferType(state.Value);
                ReadInPlace(state.Value);   // printed, and handed nowhere
                break;
            case JudgeStatement judge:
            {
                var subjectType = InferType(judge.Subject);

                // ★ What StashTransform needs to split this judgment into steps: `it` becomes an
                // ordinary hoisted local there, and its slot has to hold the subject at its WIDEST
                // — every arm narrows it, so an arm's type would be too small to store.
                if (subjectType != null)
                    RecordStashLocal("it", subjectType, judge.Line, judge.Column);

                // What is still unaccounted for. Each arm removes its cases; RemoveFromUnion
                // returns null once nothing is left. For a subject that is NOT a union it
                // returns the type unchanged, which is exactly what makes `Otherwise` mandatory
                // there — coverage can never be proved for a type with no enumerable cases.
                // ⚠ ONE KIND OF ARM PER JUDGMENT. Refused here rather than in the parser because
                // the offending arm is the one whose kind differs from the first, and only a pass
                // that has seen them all knows which that is — a parser refusing at the second arm
                // blames whichever was written second, which is as often the innocent one.
                //
                // The rule is conservative on purpose: a judgment that dispatches on a tag AND on
                // a value has to answer what happens when both could match, and no program has
                // needed to ask. Relaxing this later takes nothing back.
                bool valueJudgment = judge.Arms.Count > 0 && judge.Arms[0].IsValueArm;
                foreach (var arm in judge.Arms)
                {
                    if (arm.IsValueArm == valueJudgment) continue;
                    throw TypeError(
                        "this judgment mixes arms that match a type with arms that match a value",
                        valueJudgment
                            ? "The first arm matches a value, so every arm in this judgment has to"
                            : "The first arm matches a type, so every arm in this judgment has to",
                        arm.Line, arm.Column,
                        "match a type and a value in one judgment",
                        "Split it into two judgments, or test the odd case with an 'If' inside the "
                      + "arm it belongs to.");
                }

                // ★ A value arm removes NOTHING from what is left to cover. Values are not cases of
                // a type, so no set of them can ever be proved to exhaust one — which is what makes
                // `Otherwise` mandatory for a value judgment, by the same machinery that makes it
                // mandatory for any subject that is not a closed union.
                // ★ A voidable IS a two-case union — the value, or void — so `A number` and `A void`
                // cover it and need no `Otherwise`. Without this the voidable was one opaque case
                // that no arm could remove, and a judgment naming both was told it covered neither.
                CufetType? remaining = subjectType is VoidableType judgedVoidable && !valueJudgment
                    ? new UnionType([judgedVoidable.Inner, CufetType.Void])
                    : subjectType;

                foreach (var arm in judge.Arms)
                {
                    if (arm.IsValueArm)
                    {
                        foreach (var value in arm.Values!)
                        {
                            var valueType = InferType(value);
                            if (valueType == null || subjectType == null) continue;
                            if (IsAssignable(subjectType, valueType)) continue;
                            throw TypeError(
                                $"this arm names {FormatType(valueType)} where the subject is "
                              + $"{FormatType(subjectType)}",
                                $"An arm names a value the subject could be, and "
                              + $"{FormatType(valueType)} is never {FormatType(subjectType)}",
                                arm.Line, arm.Column,
                                "match a value of a different type",
                                "Name a value the subject could actually be.");
                        }

                        // No narrowing: `it` reads at the subject's own type. Matching a value tells
                        // an arm nothing a type arm's tag would have told it.
                        var valueArmGiven = GivenOf(judge.Subject, null, element: true, defining: false);
                        EnterScope();
                        if (subjectType != null)
                            Scope["it"] = new TypeInfo(subjectType, judge.Subject, arm.Line, Judged: true, RabbitDepth: JudgedDepth(judge.Subject));
                        if (subjectType != null) NoteGiven("it", valueArmGiven, replacing: false);
                        try { CheckBlock(arm.Body); } finally { ExitScope(); }
                        continue;
                    }

                    foreach (var oneCase in arm.Cases)
                    {
                        CheckTestedType(oneCase, arm.Line, arm.Column);
                        // ★ A voidable left over is split back into its two cases first.
                        // RemoveFromUnion folds `(T or void)` into `voidable T`, so a three-case
                        // union with void in it became ONE opaque case after its first arm, and
                        // neither `A text` nor `A void` could take anything out of it — a judgment
                        // naming every case was refused as leaving "voidable text" uncovered.
                        if (remaining is VoidableType leftVoidable)
                            remaining = new UnionType([leftVoidable.Inner, CufetType.Void]);
                        // RemoveFromUnion collapses a two-case union to the bare survivor, and
                        // then declines to remove anything from it because it is no longer a
                        // UnionType. The last case therefore has to be retired here, or a
                        // fully-covered judgment reports its final case as unhandled.
                        if (remaining is not null && remaining.Equals(oneCase)) remaining = null;
                        else remaining = RemoveFromUnion(remaining, oneCase);
                    }

                    // `it` IS the narrowing. Binding the subject to a name is what lets the
                    // subject be an arbitrary expression — narrowing is variable-level, so a
                    // bare `If` on the same expression could not do this.
                    var armType = Meet(subjectType, arm.Cases.Count == 1
                        ? arm.Cases[0]
                        : new UnionType(arm.Cases.ToList()));

                    var armGiven = GivenOf(judge.Subject, null, element: true, defining: false);
                    EnterScope();
                    Scope["it"] = new TypeInfo(armType, judge.Subject, arm.Line, Judged: true, RabbitDepth: JudgedDepth(judge.Subject));
                    NoteGiven("it", armGiven, replacing: false);
                    try { CheckBlock(arm.Body); } finally { ExitScope(); }
                }

                if (judge.OtherwiseBody != null)
                {
                    // Narrowed by elimination to whatever the arms did not take. When the arms
                    // covered everything, `remaining` is null and there is nothing left to narrow
                    // to — the subject's own type is the honest answer, and it is non-null here
                    // because a subject whose type could not be inferred never reaches this far.
                    var otherwiseGiven = GivenOf(judge.Subject, null, element: true, defining: false);
                    EnterScope();
                    Scope["it"] = new TypeInfo(remaining ?? subjectType!, judge.Subject, judge.Line, Judged: true, RabbitDepth: JudgedDepth(judge.Subject));
                    NoteGiven("it", otherwiseGiven, replacing: false);
                    try { CheckBlock(judge.OtherwiseBody); } finally { ExitScope(); }
                }
                else if (remaining != null && valueJudgment)
                {
                    // ⚠ Not "does not cover X" — the arms of a value judgment never covered
                    // anything, and telling the author a type is left over sends them looking for a
                    // missing case that could not exist. What is missing is the Otherwise.
                    throw TypeError(
                        "this judgment has no 'Otherwise'",
                        $"No set of values can be proved to exhaust {FormatType(remaining)}, so a "
                      + "judgment that matches values has to say what happens to the rest",
                        judge.Line, judge.Column,
                        "leave the remaining values unhandled",
                        "End it with 'Otherwise, ...'.");
                }
                else if (remaining is UnionType { Cases: null })
                {
                    // ⚠ Not "does not cover open union": nothing is left over that an arm could name.
                    // A catalog made without its cases can hold a value of any type at all.
                    throw TypeError(
                        "this judgment has no 'Otherwise'",
                        "The catalog this came from was made without listing its types, so it can hold a value of any type, and no list of arms covers them all",
                        judge.Line, judge.Column,
                        "leave the other types unhandled",
                        "End it with 'Otherwise, ...'.");
                }
                else if (remaining != null)
                {
                    throw TypeError(
                        $"this judgment does not cover {FormatType(remaining)}",
                        $"Every case has to be handled, and {FormatType(remaining)} is left over",
                        judge.Line, judge.Column,
                        "leave a case unhandled",
                        "Add an arm for it, or end with 'Otherwise, ...' to say what happens to " +
                        "everything else.");
                }
                break;
            }
            case IfStatement ifStmt:
            {
                // Track union exhaustion across arms: if every arm type-checks the same variable
                // against a closed union, the Otherwise body narrows to what's left.
                string? unionVar = null;
                CufetType? remainingUnionType = null;
                bool canExhaustNarrow = true;

                // ★ The else of a NEGATED test narrows the other way round. `If x is not a text`
                // reaches its Otherwise exactly when x IS a text, so the else names its type
                // outright instead of eliminating down to a residue. Tracked separately because the
                // exhaustion machinery above is about what arms REMOVE, and this removes nothing.
                string? negatedElseVar = null;
                CufetType? negatedElseType = null;
                int givenBefore = _given.Count;

                foreach (var arm in ifStmt.Arms)
                {
                    CheckCondition(arm.Condition, arm.Line, arm.Column);
                    string? narrowedVar = null;
                    CufetType? narrowedTo = null;
                    CufetType? savedNarrowed = null;
                    List<(string Name, CufetType Type)> conjunct = [];

                    if (TryGetNotVoidNarrowing(arm.Condition, out var nvTarget, out var nvNarrowed))
                    {
                        narrowedVar = nvTarget;
                        narrowedTo  = nvNarrowed;
                        canExhaustNarrow = false;
                    }
                    // ★ `If x is void … Otherwise …` — the Otherwise is reached only when x is NOT
                    // void, the mirror of `If x is not void` narrowing its own arm. Only that one
                    // was counted, so `If spacing is void, state "…". Otherwise, state "{spacing}".`
                    // was refused on the second line. Found by writing the tutorial's lesson on
                    // books. A lone arm, as the negated type test below is.
                    else if (ifStmt.Arms.Count == 1
                             && arm.Condition is BinaryExpression { Op: TokenType.Equal, Right: VoidLiteral, Left: VariableReference isVoid }
                             && TryLookup(isVoid.Name, out var isVoidInfo)
                             && (NarrowedNow(isVoid.Name) ?? isVoidInfo.Type) is VoidableType isVoidType)
                    {
                        negatedElseVar  = isVoid.Name;
                        negatedElseType = isVoidType.Inner;
                        canExhaustNarrow = false;
                    }
                    else if (TryGetTypeCheckNarrowing(arm.Condition,
                             out var tcTarget, out var tcType, out bool tcNegated))
                    {
                        narrowedVar = tcTarget;
                        if (!tcNegated)
                        {
                            narrowedTo = tcType;
                            // track exhaustion across arms
                            if (canExhaustNarrow)
                            {
                                if (unionVar == null)
                                {
                                    unionVar = tcTarget;
                                    TryLookup(tcTarget!, out var tinfo);
                                    remainingUnionType = tinfo?.Type;
                                }
                                else if (unionVar != tcTarget)
                                    canExhaustNarrow = false;
                                if (canExhaustNarrow)
                                    remainingUnionType = RemoveFromUnion(remainingUnionType, tcType!);
                            }
                        }
                        else
                        {
                            // negated: true-branch narrows to complement
                            TryLookup(tcTarget!, out var tinfo);
                            narrowedTo = RemoveFromUnion(tinfo?.Type, tcType!);
                            canExhaustNarrow = false;

                            // ⚠ A LONE arm only. With several arms an earlier one may have taken
                            // the value already, so reaching the else no longer implies this test
                            // was the one that failed.
                            if (ifStmt.Arms.Count == 1
                                && tinfo?.Type is UnionType { Cases: { } negCases }
                                && negCases.Any(c => c.Equals(tcType)))
                            {
                                negatedElseVar  = tcTarget;
                                negatedElseType = tcType;
                            }
                        }
                    }
                    else if (TryGetDisjunctionNarrowing(arm.Condition, out var djTarget, out var djTypes))
                    {
                        // ★ A group narrows to the sub-union it names, and for exhaustion it is
                        // simply an arm that removes SEVERAL cases at once — so the `Otherwise`
                        // keeps eliminating through it exactly as it does through a single test.
                        narrowedVar = djTarget;
                        narrowedTo  = new UnionType(djTypes!);
                        if (canExhaustNarrow)
                        {
                            if (unionVar == null)
                            {
                                unionVar = djTarget;
                                TryLookup(djTarget!, out var djInfo);
                                remainingUnionType = djInfo?.Type;
                            }
                            else if (unionVar != djTarget) canExhaustNarrow = false;

                            if (canExhaustNarrow)
                                foreach (var one in djTypes!)
                                {
                                    if (remainingUnionType is not null && remainingUnionType.Equals(one))
                                        remainingUnionType = null;
                                    else remainingUnionType = RemoveFromUnion(remainingUnionType, one);
                                }
                        }
                    }
                    // `If known is false and held is not void:` — every side of an `and` holds in
                    // the arm, so the arm has what each side proves.
                    else if (arm.Condition is BinaryExpression { Op: TokenType.And })
                    {
                        conjunct = ConjunctNarrowings(arm.Condition);
                        canExhaustNarrow = false;
                    }
                    else
                    {
                        canExhaustNarrow = false;
                    }

                    if (narrowedVar != null && narrowedTo != null)
                    {
                        savedNarrowed = NarrowedNow(narrowedVar);
                        PutNarrowing(VariableOf(narrowedVar), Meet(HeldNow(narrowedVar), narrowedTo));
                    }
                    var conjunctSaved = Narrow(conjunct);
                    NoteArmThatCannotRun(arm.Condition);
                    EnterScope();
                    CheckBlock(arm.Body);
                    ExitScope();
                    Unnarrow(conjunctSaved);
                    if (narrowedVar != null && narrowedTo != null)
                        PutNarrowing(VariableOf(narrowedVar), savedNarrowed);
                }
                if (ifStmt.ElseBody != null)
                {
                    // Apply exhaustive narrowing for closed unions
                    string? elseNarrowedVar = null;
                    CufetType? elseNarrowedSaved = null;
                    if (canExhaustNarrow && unionVar != null && remainingUnionType != null)
                    {
                        elseNarrowedVar = unionVar;
                        elseNarrowedSaved = NarrowedNow(unionVar);
                        PutNarrowing(VariableOf(unionVar), remainingUnionType);
                    }
                    else if (negatedElseVar != null && negatedElseType != null)
                    {
                        elseNarrowedVar = negatedElseVar;
                        elseNarrowedSaved = NarrowedNow(negatedElseVar);
                        PutNarrowing(VariableOf(negatedElseVar), negatedElseType);
                    }
                    EnterScope();
                    CheckBlock(ifStmt.ElseBody);
                    ExitScope();
                    if (elseNarrowedVar != null) PutNarrowing(VariableOf(elseNarrowedVar), elseNarrowedSaved);
                }
                // Each arm put back what an outer test had proved, for the arm after it. Past the
                // whole `If`, what any of them gave counts.
                EndNarrowingsGivenSince(givenBefore);
                break;
            }
            case WhileStatement whileStmt:
                // Before the condition, which is asked again after every turn.
                var left = EndNarrowingsATurnMayEnd(whileStmt.Body);
                CheckCondition(whileStmt.Condition, whileStmt.Line, whileStmt.Column);
                EnterScope();
                CheckBlock(whileStmt.Body);
                CheckTheGlance(left);
                ExitScope();
                break;
            case RepeatUntilStatement repeatUntil:
                EnterScope();
                CheckLoopBody(repeatUntil.Body);
                ExitScope();
                CheckCondition(repeatUntil.Condition, repeatUntil.Line, repeatUntil.Column);
                break;
            case ForEachStatement forEach:
                CheckForEach(forEach);
                break;
            case SeriesInsertStatement add:
                RefuseWriteIntoPermanent(add.Series, add.Line, add.Column);
                CheckSeriesAdd(add);
                CheckPosition(add.AfterIndex, add.Line, add.Column);
                break;
            case SeriesRemoveValueStatement removeVal:
                RefuseWriteIntoPermanent(removeVal.Series, removeVal.Line, removeVal.Column);
                CheckSeriesRemoveValue(removeVal);
                break;
            case SeriesSetStatement seriesSet:
                RefuseWriteIntoPermanent(seriesSet.Series, seriesSet.Line, seriesSet.Column);
                CheckSeriesSet(seriesSet);
                CheckPosition(seriesSet.Index, seriesSet.Line, seriesSet.Column);
                break;
            case MatrixSetStatement matrixSet:
                RefuseWriteIntoPermanent(matrixSet.Matrix, matrixSet.Line, matrixSet.Column);
                CheckMatrixSet(matrixSet);
                break;
            case RecordNamedSetStatement recordSet:
                RefuseWriteIntoPermanent(recordSet.Record, recordSet.Line, recordSet.Column);
                CheckRecordNamedSet(recordSet);
                break;
            case PossessiveSetStatement pss:
                RefuseWriteIntoPermanent(pss.Target, pss.Line, pss.Column);
                CheckPossessiveSet(pss);
                break;
            case MapSetStatement mapSet:
                RefuseWriteIntoPermanent(mapSet.Map, mapSet.Line, mapSet.Column);
                CheckMapSet(mapSet);
                break;
            case SeriesRemoveAtStatement removeAt:
                RefuseWriteIntoPermanent(removeAt.Series, removeAt.Line, removeAt.Column);
                CheckSeriesRemoveAt(removeAt);
                CheckPosition(removeAt.Index, removeAt.Line, removeAt.Column);
                break;
            case BindStatement { UntoType: { } } unto:
                // ⚠ Aimed at a TEMPLATE or at a FILLING, this statement is not checked here at all.
                // Either way its body was folded into a definition that gets checked in its own
                // right — once per filling for a template, once for the filling itself — and there
                // is nothing here to check it against: a template's `element` is a blank, and a
                // filling may not have been made yet at this point in the program.
                if (!UntoAbsorbedTargets().Contains(unto.UntoType!))
                    CheckUntoMethod(unto);
                break;
            case BindStatement { ConstructsTypeName: { } } ctor:
                CheckConstructor(ctor);
                break;
            // A function that left blanks cannot have its body checked: its signature names types
            // that do not exist yet. Each FILLING is checked instead, as the ordinary function it
            // becomes — so one nothing calls is never checked, exactly like an unused template.
            case BindStatement templateBind
                when _genericFunctions.TryGetValue(templateBind.Name, out var held)
                     && ReferenceEquals(held.Bind, templateBind):
                break;
            case BindStatement bind:
                // Top-level Bind: already in Scope (= global scope) from Pass1Hoist — skip.
                // Non-top-level Bind (inside a function or block): register in current scope
                // so the function can be returned/passed and can recurse on itself — CheckBlock has
                // already registered it with the rest of its group.
                RegisterNestedFunction(bind);
                CheckBind(bind);
                break;
            case CastStatement cs:
            {
                // ⚠ First, for the same reason it is first in InferCastExpr: everything below reads
                // the arguments by position.
                if (cs.NamedArgs.Count > 0)
                {
                    cs.Args = MergeNamedArgs(cs.Function, cs.ResolvedFunctionName,
                                             cs.Args, cs.NamedArgs, cs.Line, cs.Column);
                    cs.NamedArgs = [];
                }

                // ★ An axiom called for its EFFECT — `Cast close-dir on (handle).` The expression
                // form has always had this hook (InferCastExpr); the statement form did not, so a
                // discarded axiom call fell through to ResolveForCast and was refused as "not a
                // function — you can only cast functions", which is not true of axioms and told
                // the writer to bind a result they had deliberately thrown away.
                if (AxiomCalledBy(cs.Function) is { } statementAxiom)
                {
                    // Foreign source has no failure path at all.
                    if (cs.PassesFailureOff)
                        CheckPassOffStatement(cs, null, $"'{FormatExpr(cs.Function)}'");
                    RunAxiomOnCastStatement(cs, statementAxiom);
                    break;
                }
                // ★ The same call with no literal behind it — an axiom that arrived as a value.
                // AxiomCalledBy answers null there by design, so without this the call falls
                // through to ResolveForCast and is refused as "not a function", which is the
                // wrong sentence for the one case that IS legal.
                if (cs.Function is VariableReference axiomValueCall
                    && TryLookup(axiomValueCall.Name, out var axiomValueInfo)
                    && axiomValueInfo!.Type is AxiomType heldAxiom)
                {
                    if (heldAxiom.ReturnType is null)
                        throw AxiomSourceNotReachable(heldAxiom, cs.Line, cs.Column);
                    if (cs.PassesFailureOff)
                        CheckPassOffStatement(cs, null, $"'{axiomValueCall.Name}'");
                    RunAxiomValueOnCastStatement(cs, heldAxiom);
                    break;
                }
                if (cs.Function is VariableReference gcv && _genericFunctions.ContainsKey(gcv.Name))
                    cs.ResolvedFunctionName = InstantiateFunction(gcv.Name, cs.Args, cs.Line, cs.Column);
                // ⚠ Never overwritten once set — see the matching note in InferCastExpr.
                else if (cs.ResolvedFunctionName is null
                         && cs.Function is PossessiveAccess gcp
                         && MemberOwnerType(InferType(gcp.Target)) is ObjectType gcOwner)
                    cs.ResolvedFunctionName = InstantiateMethod(gcOwner, gcp.Member, cs.Args, cs.Line, cs.Column);

                // ★★ The same method reached by the FREE-CAST spelling — `cast twice-of on (the crate, 21)`,
                // where the receiver is the first argument. Only the possessive form filled a blank, so a
                // generic method called the way README teaches you to call a method found nothing at all
                // and failed with "'box' has no methods" — for a method the type plainly has.
                //
                // ⚠ InstantiateMethod answers null when the member left no blank, so an ordinary method
                // falls straight through to normal dispatch. Nothing here changes what a non-generic call
                // does.
                else if (cs.ResolvedFunctionName is null
                         && cs.Function is VariableReference csFreeVr && cs.Args.Count > 0
                         && MemberOwnerType(InferType(cs.Args[0])) is ObjectType csFreeOwner)
                    cs.ResolvedFunctionName = InstantiateMethod(
                        csFreeOwner, csFreeVr.Name, [.. cs.Args.Skip(1)], cs.Line, cs.Column);

                var (funcType, displayName, declLine, argsToValidate) =
                    ResolveForCast(cs.Function, cs.Args, cs.Line, cs.Column,
                                   out var statementAxiomCallee, cs.ResolvedFunctionName);
                if (statementAxiomCallee is { } statementHeld)
                {
                    if (statementHeld.ReturnType is null)
                        throw AxiomSourceNotReachable(statementHeld, cs.Line, cs.Column);
                    if (cs.PassesFailureOff)
                        CheckPassOffStatement(cs, null, displayName);
                    RunAxiomValueOnCastStatement(cs, statementHeld);
                    break;
                }
                if (funcType != null)
                {
                    ValidateCastArgs(funcType, displayName, declLine, argsToValidate, cs.Line, cs.Column);
                    NoteCall(funcType, displayName, argsToValidate,
                             argsToValidate.Count < cs.Args.Count ? cs.Args[0]
                             : cs.Function is PossessiveAccess calledOn ? calledOn.Target : null,
                             cs.Line, cs.Column, cs.Function, cs.ResolvedFunctionName);
                    cs.GivesAFailure = funcType.ReturnType is FailureMarkerType;
                    if (cs.PassesFailureOff)
                        CheckPassOffStatement(cs, funcType, displayName);
                    else if (!_inTryBlock && funcType.ReturnType is FailureType)
                        throw NotHandled(
                            displayName, cs.Line, cs.Column,
                            "run it without saying what happens if it fails",
                            _expectedReturnType is FailureType
                                ? "Hand the failure to this function's caller — end the line '… or pass the failure off.' — "
                                  + "or wrap the call in a 'Try to: / In case of failure:' block."
                                : "Wrap this call in a 'Try to: / In case of failure:' block.");
                }
                break;
            }
            // ★ `Have <rabbit> bury <value>.` — the rabbit must be NAMED, and the bare `rabbit`
            // keyword cannot serve. A function body starts outside any region (CheckBind resets the
            // rabbit depth), so there is no enclosing rabbit for the keyword to mean — which is
            // exactly right: the agent doing the burying is handed IN, normally as a parameter, and
            // that is what puts the ownership at the call site rather than leaving it ambient.
            case BuryStatement bring:
            {
                _ = InferType(bring.Value);

                if (bring.Receiver is not { } agent)
                    throw TypeError(
                        "a bury has to name the rabbit doing it",
                        "'rabbit' means the enclosing one, and a function body is not inside one",
                        bring.Line, bring.Column,
                        "bury with the bare 'rabbit' keyword inside a function",
                        "Take a rabbit as a parameter and name it: "
                        + "'given (the rabbit helper, ...)' then 'Have helper bury <value>.'");

                // ★★ OWNS A REGION, not IS A RABBIT. That was one sentence while the rabbit was the
                // only region in the language; it is two now, and this is the one the rule was
                // always about. A region a person wrote and published is commanded exactly as a
                // rabbit is — which is what stops `rabbit` being privileged, without `bury` having
                // to become a member anything declares.
                if (!TryLookup(agent, out var agentInfo) || !OwnsRegion(agentInfo!.Type))
                    throw TypeError(
                        $"'{agent}' does not own a region, so it cannot be told to bury",
                        "Burying suspends the work in a region, so the thing told to do it has to own one",
                        bring.Line, bring.Column,
                        $"have '{agent}' bury a value",
                        $"Take a rabbit as a parameter — 'given (the rabbit {agent}, ...)' — pull one "
                        + $"with 'Pull a rabbit as {agent}.', or say 'with region' on the type "
                        + $"'{agent}' has.");
                break;
            }

            case ReturnStatement ret:
                CheckReturn(ret);
                break;
            case TryStatement trySt:
                CheckTryStatement(trySt);
                break;
            case SuppressStatement ss:
                if (!_inExceptionHandler)
                    throw TypeError(
                        "'Suppress the exception.' is only valid inside an exception handler",
                        null, ss.Line, ss.Column,
                        "suppress an exception outside an exception handler",
                        "Move 'Suppress the exception.' inside an 'In case of exception' block.");
                break;
            case ExitStatement ex:
                CheckExit(ex);
                break;
            case CurrentDirectorySetStatement cd:
                CheckCurrentDirectorySet(cd);
                break;
            case FileWriteStatement fw:
                CheckFileWrite(fw);
                break;
            case PathActionStatement pa:
                CheckPathAction(pa);
                break;
            case WithOpenStatement wos:
                CheckWithOpen(wos);
                break;
            case PullRabbitStatement prs:
                CheckPullRabbit(prs);
                break;
            case LaunchTaskStatement lts:
                CheckLaunchTask(lts);
                break;
            case SendStatement ss:
                CheckSend(ss);
                break;
            case CloseStatement cs:
                CheckClose(cs);
                break;
            case PullStatement ps:
                CheckPullStatement(ps);
                break;
            case CufetAxiomDefinition cufetBlock:
                // ⚠ The one thing left to ask of a block: that its language is pulled around it.
                // Its contents were placed by CiteExpansion at the sites that cited them and are
                // checked THERE, as the ordinary declarations they now are — checking them here as
                // well would have every cited object collide with itself.
                RequireLanguagePulled(CufetLanguage, cufetBlock.Line, cufetBlock.Column);
                break;
            case WriteToStreamStatement wts:
                CheckWriteToStream(wts);
                break;
            case ObjectDefinition { TypeParameters.Count: > 0 }:
                // A template's own body cannot be checked: `element` is a blank, not a type. Each
                // FILLING is checked instead, as the ordinary definition it becomes — so a template
                // used nowhere is never checked at all, exactly like an unused generic elsewhere.
                break;
            case ObjectDefinition od:
                CheckObjectDefinition(od);
                break;
            case InterfaceDefinition:
                break; // already hoisted in Pass1
            case AcknowledgeInterruptStatement:
                break; // always valid; no type constraints
            case YieldStatement:
                break; // cooperative yield — valid in any context
            case SeedChanceStatement ss2:
                CheckSeedChanceStatement(ss2);
                break;
            case GetterDeclaration { UntoType: { } } untoGetter:
                CheckUntoGetter(untoGetter);
                break;
            case GetterDeclaration:
                break; // inline getter already checked inside CheckObjectDefinition
            case SetterDeclaration { UntoType: { } } untoSetter:
                CheckUntoSetter(untoSetter);
                break;
            case SetterDeclaration:
                break; // inline setter already checked inside CheckObjectDefinition
            case UnmakerDeclaration ud:
                CheckUnmake(ud);
                break;
            case OperatorOverloadDeclaration:
                break; // already body-checked in Pass2CheckOverloads
            case RunStatement runStmt: CheckRunStatement(runStmt); break;

            case PipeExpression pipe:
                CheckPipe(pipe);
                break;
            case OutputStatement os:
                CheckOutputStatement(os);
                break;
            case ForEachFromInputStatement fe:
                CheckForEachFromInput(fe);
                break;
        }
    }

    /// <summary>A type written in front of a name that nobody defined, said where it is written. Null for any other refusal.</summary>
    /// <remarks>
    /// ★ `Define my answer as 7.` is the typed form `Define number answer as 7.` with a type nobody
    /// defined, and a name with a space in it is the likelier mistake. ⚠ The resolver has no position,
    /// so the refusal it throws named no line at all; this one does.
    /// </remarks>
    private static TypeException? NoSuchType(TypeException refusal, CufetType? written, string name, int line, int column, string doing) =>
        written is ObjectType
        {
            PositionalTypes.Count: 0, NamedFields.Count: 0, Methods.Count: 0,
            EmbeddedTypeName: null, ConformedInterfaces.Count: 0, TypeArguments.Count: 0,
        } unknown && refusal.Message.Contains($"'{unknown.Name}' is not a defined type")
            ? TypeError(
                $"there's no type called '{unknown.Name}'",
                null, line, column,
                $"{doing} as a '{unknown.Name}'",
                $"A name can't have a space in it, so Cufet read '{unknown.Name}' as a type. If "
              + $"'{unknown.Name} {name}' is one name, write it with a dash: "
              + $"'{unknown.Name}-{name}'. If '{unknown.Name}' is meant to be a type, check "
              + $"its spelling, or define 'object {unknown.Name}' first.")
            : null;

    /// <summary>
    /// A type said in front of a name that has one already: `The number total becomes 5.`, `For each
    /// number score in scores`. It changes nothing, so it has to be the very one.
    /// </summary>
    /// <param name="what">What has the type, as the message names it: `'total'`, `each thing in scores`.</param>
    private void CheckStatedType(CufetType? stated, CufetType real, string name, string what, int line, int column, string doing)
    {
        if (stated is null) return;
        CufetType said;
        try { said = ResolveParamType(stated); }
        catch (TypeException ex) when (NoSuchType(ex, stated, name, line, column, doing) is not null)
        {
            throw NoSuchType(ex, stated, name, line, column, doing)!;
        }
        if (IsAssignable(real, said) && IsAssignable(said, real)) return;
        throw TypeError(
            $"{what} is {OneOf(real)}, not {OneOf(said)}",
            null, line, column,
            $"{doing} as 'the {FormatType(said)} {name}'",
            real is MappingType
                ? $"A mapping has no type you can say. Write only '{name}'."
                : $"Say the type it has, 'the {FormatType(real)} {name}', or only '{name}'.");
    }

    private void CheckDefine(DefineStatement define)
    {
        // ★ First, because an axiom has no type until the declaration gives it one. This also
        // resolves the shortened tag spelling, so `declared` below is an AxiomType either way.
        CufetType? declaredType;
        try { declaredType = ResolvedDeclaredType(TagAxiomDeclaration(define)); }
        catch (TypeException ex) when (NoSuchType(ex, define.DeclaredType, define.Name, define.Line, define.Column,
                                                  $"define '{define.Name}'") is not null)
        {
            throw NoSuchType(ex, define.DeclaredType, define.Name, define.Line, define.Column, $"define '{define.Name}'")!;
        }
        // `Define the number fd as cast open-file on (path, flags).` — running an axiom, where the
        // type declared HERE is what comes back. Asked before the value's type is inferred, for the
        // same reason CheckReturn asks: a cast of an axiom has no type of its own to infer.
        // ★ `Define alias as answer.` — binding one axiom name to another, which is the one place
        // an axiom name is a VALUE rather than something being run. Taken before InferType for the
        // same reason CheckReturn takes its case first: the guard there refuses an axiom reached as
        // a value, and this is the reading that is legal. Both names then resolve to the same
        // source, so neither backend needs an axiom to exist at run time.
        if (define.Value is VariableReference && AxiomBehind(define.Value) is not null
            && TryLookup(((VariableReference)define.Value).Name, out var aliasInfo)
            && aliasInfo!.Type is AxiomType aliasedAxiom)
        {
            Scope[define.Name] = new TypeInfo(aliasedAxiom, define.Value, define.Line, true, _rabbitDepth);
            RecordStashLocal(define.Name, aliasedAxiom, define.Line, define.Column);
            return;
        }
        var type = InferType(define.Value);
        // A function written straight into a name is cast BY that name, so each cast of it can be
        // checked against what it stores. See InferLambdaLiteral.
        // A second name for one is the same: the type it carries is the same function's.
        // ⚠ By where it was READ, not by which function it is: the same function put into a series
        // on another line is still kept where nothing follows it.
        if (type is FunctionType)
        {
            if (define.Value is LambdaLiteral written)
                _functionValues.RemoveAll(v => v.Name == "this function" && v.Line == written.Line && v.Column == written.Column);
            else if (define.Value is VariableReference named)
                _functionValues.RemoveAll(v => v.Name == named.Name && v.Line == named.Line && v.Column == named.Column);
        }
        if (type == null)
            throw TypeError(
                $"the type of the value for '{define.Name}' can't be determined",
                null,
                define.Line, define.Column,
                "define a variable without a clear starting type",
                "Start with a literal value or a defined variable so the type is clear from the beginning.");

        // ⚠ A hoisted shared constant reaching its OWN declaration is not a redefinition — the entry
        // in scope is the one Pass2HoistSharedConstants put there so bodies above could read it.
        // Removed as it is claimed, so a genuine second `Define` of the name still collides.
        bool reclaimingHoist = define.Permanent && _hoistedConstants.Remove(define.Name);

        if (Scope.ContainsKey(define.Name) && !reclaimingHoist)
            throw TypeError(
                $"'{define.Name}' is already defined in this scope",
                null, define.Line, define.Column,
                $"define '{define.Name}' again in the same block",
                "Each name can only be defined once per block. Use 'becomes' to reassign it, or choose a different name.");

        // ★ Shadowing cannot survive linearization. The state machine flattens every scope in the
        // body into one, so an inner `x` and the outer `x` it deliberately hides would become the
        // same slot — the shadow would silently clobber what it was written to protect.
        if (define.Shadow && _recordingStashFn != null)
            throw TypeError(
                $"'{_recordingStashFn}' buries, so it can't shadow '{define.Name}'",
                "A burying function is rewritten into one flat block of state, and a shadowed name would land on top of the name it hides",
                define.Line, define.Column,
                $"shadow '{define.Name}' inside a burying function",
                "Give the inner one a different name.");

        // ⭐⭐ The reclaiming guard covers the ENCLOSING-scope check too, and leaving it off this one
        // made `permanently` unusable inside ANY block. Hoisting is transparent to a pull scope, so
        // a constant written inside one is registered globally — and then its own declaration, now
        // one scope deeper, met that global entry as an OUTER binding and was refused for shadowing
        // itself:
        //
        //     Pull a rabbit.
        //         Define the limit as 10 permanently.     ← "'limit' already exists in an
        //     Done.                                          enclosing scope. It was defined
        //                                                    on line 2" — its own line
        //
        // ⚠ It hid at the top level because there the two checks look at the SAME scope, so the
        // first guard happened to cover both. Both backends refused it identically, so no
        // divergence pointed at it either; the construct was simply unreachable, in the place most
        // programs put their constants.
        if (!reclaimingHoist)
        {
            if (TryLookupOuter(define.Name, out var outer))
            {
                if (!define.Shadow)
                    throw TypeError(
                        $"'{define.Name}' already exists in an enclosing scope",
                        // ⚠ `input` and `output` are given to every program and written nowhere, so
                        // their line is 0 — and "It was defined on line 0" sent a reader to look for
                        // a line that does not exist.
                        outer.EstablishingLine > 0
                            ? $"It was defined on line {outer.EstablishingLine}"
                            : $"'{define.Name}' is built into every program — it is not written anywhere, so no line defines it",
                        define.Line, define.Column,
                        $"declare '{define.Name}' in this block without shadowing the outer one",
                        $"To deliberately shadow it, write 'Define a shadow {define.Name} as ...'.");
            }
            else if (define.Shadow)
            {
                throw TypeError(
                    $"'a shadow {define.Name}' — there's nothing named '{define.Name}' in an enclosing scope to shadow",
                    null, define.Line, define.Column,
                    $"shadow a name that doesn't exist in any enclosing scope",
                    $"Remove 'a shadow' if you're just defining a new variable, or check the spelling.");
            }
        }

        // An explicit annotation is the binding's type; the value only has to fit into it. That is
        // what lets `Define the (number or text) x as 42.` hold a text later.
        var declared = declaredType;
        if (declared != null && !IsAssignable(declared, type))
            throw TypeError(
                $"'{define.Name}' is declared as {FormatType(declared)}, but the value is a {FormatType(type)}",
                null, define.Line, define.Column,
                $"start '{define.Name}' with a value that isn't a {FormatType(declared)}",
                $"Give it a {FormatType(declared)}, or change the declared type to match the value.");

        // ★ An axiom binding is permanent whether or not it says so. The text is fixed at the
        // declaration and there is no other value it could take, so this is not a new rule — it is
        // the `permanently` carve-out (ImportTopLevelVisible) applying to something that cannot be
        // mutated, which is what makes `Bind number to process-id, get-pid.` see the axiom above it.
        bool permanent = define.Permanent || declared is AxiomType;
        // ⚠ PROVISIONAL (2026-12-01): nobody has asked for a permanent stash yet. `unbury` moves a
        // stash on, so a frozen one could never be read, and a copy of one would start over.
        if (define.Permanent && (declared ?? type) is StashType)
            throw TypeError(
                $"'{define.Name}' is a stash, and a stash can't be permanent",
                "Each 'unbury' moves a stash on, so a permanent one could never be read",
                define.Line, define.Column,
                "make a stash permanent",
                "Define it without 'permanently'. For now this is refused because nothing has needed it; say so if you do.");
        if (define.Permanent && CopiedWhenItMoves(declared ?? type)) KeepOwnCopy(define.Value);
        RequireRabbitForAddress(declared ?? type, define.Name, define.Line, define.Column);
        // Read before the name is bound: a shadow's value names the one it hides (O2).
        bool givesContainer = LeadsToContainer(declared ?? type);
        var given = givesContainer ? GivenOf(define.Value, declared ?? type, element: false, defining: true) : null;
        define.Place = PlaceOfConstant(define, declared ?? type, reclaimingHoist);
        bool ofItsBlock = define.Place == ConstantPlace.OfItsBlock;
        bool shared     = define.Permanent && !ofItsBlock && _sharedDefines.Contains(define);
        var info = new TypeInfo(declared ?? type, define.Value, define.Line, permanent,
                                shared ? 0 : _rabbitDepth, OfItsBlock: ofItsBlock);
        Scope[define.Name] = info;
        // ★ The program's, wherever it is written: read after its block as well as in it, and a
        // second of its name is refused as two at the top of the file are.
        if (shared) _globalScope[define.Name] = info;
        define.ConstantType = shared && !reclaimingHoist ? info.Type : null;
        if (given != null) NoteGiven(define.Name, given, replacing: false);
        RecordStashLocal(define.Name, declared ?? type, define.Line, define.Column);
    }

    /// <summary>A write into what a permanent name holds, or into a permanent field: refused.</summary>
    /// <remarks>
    /// ★ `permanently` freezes the CONTENTS, not only the name (decided 2026-12-01). It used to fix
    /// the name alone, so a function could insert into a permanent series it was allowed to read —
    /// and two tasks doing that, compiled, lost inserts (measured: 1752–1970 of 2000). A body may
    /// read a permanent value BECAUSE it cannot change, so it has to be true that it cannot.
    /// What moves out of a permanent name is a copy, so a write anywhere else touches no constant.
    /// </remarks>
    private void RefuseWriteIntoPermanent(IExpression target, int line, int column)
    {
        NoteWriteInMethod(target);
        for (var expr = target; ; )
        {
            // A field of an object, permanent itself, freezes what it holds the same way.
            if (expr is PossessiveAccess { Target: var holder, Member: var member }
                && InferType(holder) is ObjectType ot && IsPermanentInOtOrPromoted(ot, member))
                throw TypeError(
                    $"'{member}' is permanent, and so is everything it holds",
                    $"It is set when the {ot.Name} is made, and what it holds never changes after",
                    line, column,
                    $"change what '{member}' holds",
                    $"Build what you need into a copy: 'Define mine as {(holder is VariableReference h ? h.Name : "it")}'s {member}.' gives one you can change.");

            expr = expr switch
            {
                SeriesAccess access     => access.Target,
                MapLookup lookup        => lookup.Map,
                PossessiveAccess field  => field.Target,
                RecordNamedAccess named => named.Record,
                _                       => null!,
            };
            if (expr is null) break;
        }
        if (AccessRoot(target) is VariableReference root && TryLookup(root.Name, out var info)
            && info.Permanent && !info.IsParameter && info.Type is not AxiomType)
            throw TypeError(
                $"'{root.Name}' is permanent, and so is everything it holds",
                $"It was fixed on line {info.EstablishingLine}, and what it holds can't change either",
                line, column,
                $"change what '{root.Name}' holds",
                $"To work on a changing version, copy it first: 'Define mine as {root.Name}.' gives a copy you can change. " +
                $"If it needs to change itself, define it without 'permanently'.");
    }

    /// <summary>A new value for a name, which ends what a test proved of it when it might not pass.</summary>
    /// <remarks>
    /// ★ Given AFTER the value is checked: `If x is a number, the x becomes "{x * 2} hops".` reads the
    /// old `x`, which is still a number there. See TypeChecker.Narrowing.
    /// </remarks>
    private void CheckBecomes(BecomesStatement becomes)
    {
        Give(becomes.Name, CheckNewValue(becomes));
    }

    /// <summary>Checks the value, and says its type.</summary>
    private CufetType? CheckNewValue(BecomesStatement becomes)
    {
        // ★ Refused, as a READ of an unknown name already is (`NoteUnresolvedName`). This used to
        // `return` — the checker's original leniency, which reads lost and `becomes` kept by
        // oversight: the program started, ran every line above, and stopped at this one. Nothing
        // depended on it (measured 2026-11-21: refusing it, both suites objected only where they
        // pinned the old behavior). Found by the tutorial's lesson on `becomes`, whose lesson
        // two promises "if one line doesn't make sense, it won't start at all".
        if (!TryLookup(becomes.Name, out var existing))
        {
            var nearest = NearestNameInScope(becomes.Name);
            throw TypeError(
                $"'{becomes.Name}' isn't defined",
                "'becomes' changes a name that already exists, and nothing has given this one yet",
                becomes.Line, becomes.Column,
                $"change '{becomes.Name}' here",
                nearest is not null
                    ? $"Did you mean '{nearest}'?"
                    : $"Give it first: 'Define {becomes.Name} as <value>.' — or check the spelling.");
        }

        CheckStatedType(becomes.StatedType, existing.Type, becomes.Name, $"'{becomes.Name}'",
            becomes.Line, becomes.Column, $"change '{becomes.Name}'");

        if (existing.Permanent)
            throw TypeError(
                $"'{becomes.Name}' is permanent",
                $"It was fixed with a value on line {existing.EstablishingLine} and can't be reassigned",
                becomes.Line, becomes.Column,
                "reassign it",
                "If it needs to change, define it without 'permanently'.");

        var rhsType = InferType(becomes.Value);
        if (rhsType == null) return null;

        // A voidable value into a name that holds only present ones: say void, not "a new name".
        if (!IsAssignable(existing.Type, rhsType)
            && rhsType is VoidableType { Inner: var present } && IsAssignable(existing.Type, present))
            throw VoidableMisuse(
                becomes.Value,
                $"'{becomes.Name}' holds {FormatTypePlural(existing.Type)} that are there",
                $"give it a {FormatType(rhsType)} value",
                $"'The {becomes.Name} becomes {Defaulted(becomes.Value, present)}'",
                becomes.Line, becomes.Column);

        if (!IsAssignable(existing.Type, rhsType))
            throw TypeError(
                $"'{becomes.Name}' holds {FormatTypePlural(existing.Type)}",
                $"You set it to {FormatExpr(existing.EstablishingExpr)} on line {existing.EstablishingLine}, so it can only ever hold {FormatTypePlural(existing.Type)}",
                becomes.Line, becomes.Column,
                $"give it a {FormatType(rhsType)} value",
                $"Variables keep their type for life. If you need a {FormatType(rhsType)} value here, define a new name for it instead.");

        // Region invariant: don't let a shorter-lived reference escape into longer-lived storage.
        CheckRegionStore(becomes.Value, rhsType, existing.RabbitDepth, becomes.Line, becomes.Column,
            $"give '{becomes.Name}' a value that ends too soon");
        // A function made where it is given is made for where it goes; any other stays where it is.
        if (rhsType is FunctionType && becomes.Value is not LambdaLiteral && LivesAt(becomes.Value) > existing.RabbitDepth)
            throw ShorterLived(becomes.Line, becomes.Column, $"give '{becomes.Name}' a value that ends too soon");
        if (LeadsToContainer(rhsType))
            NoteGiven(becomes.Name, GivenOf(becomes.Value, rhsType, element: false, defining: false), replacing: true);
        // A name of the function's own is only pointed somewhere else. A CAPTURED one is a place
        // outside the function, and giving it a value is a store into that place.
        if (_storeFrame is { } frame && frame.Captured.ContainsKey(becomes.Name))
            NoteStore(becomes.Value, rhsType, new VariableReference(becomes.Name, becomes.Line, becomes.Column),
                      becomes.Line, becomes.Column);
        // ESC.1 — annotate (never reject) so the compiler can copy an escaping value outward.
        becomes.EscapeToDepth = EscapeDepthFor(becomes.Value, rhsType, existing.RabbitDepth);
        return rhsType;
    }

    private void CheckReturn(ReturnStatement ret)
    {
        if (_inferringLambdaReturn)
        {
            var retType = ret.Value != null ? InferType(ret.Value) : null;
            NoteReturned(ret.Value, retType);
            // Inside a fallible overload body, failure returns skip the type-set so the
            // success type drives _expectedReturnType; _overloadBodyIsFallible wraps it.
            // 'Return a failure.' (no message) parses as VariableReference("the failure"),
            // so check the AST node directly in addition to the inferred type.
            if (_overloadBodyIsFallible &&
                (retType is FailureMarkerType || IsFailureExpr(ret.Value)))
                return;
            if (_returnsSayItFails && retType is FailureMarkerType)
            {
                _failureReturned = true;
                return;
            }
            bool fails = _overloadBodyIsFallible || _failureReturned;
            // For fallible overload bodies, wrap the inferred success type immediately so
            // subsequent failure returns validate against FailureType(T) rather than T.
            // One that only ever gave back a failure has that for its type, and a bare return is measured against it.
            _expectedReturnType    = retType == null ? (_failureReturned ? CufetType.FailureMarker : null)
                                   : fails ? new FailureType(retType) : retType;
            _inferringLambdaReturn = false;
            if (retType != null || !_failureReturned) return;
        }

        if (_expectedReturnType == null) // void function (or _inFunction guard is parser-level)
        {
            // ★ A void function that tries to fail almost always means "this can fail", and the
            // general refusal below would tell its writer to stop failing.
            if (ret.Value is FailureLiteral)
                throw TypeError(
                    "this function is declared void, so it cannot give back a failure",
                    null, ret.Line, ret.Column,
                    "return a failure from it",
                    "If it is meant to be able to fail, say so where it is declared: 'Bind void or failure to …'.");
            if (ret.Value != null)
                throw TypeError(
                    "this function is declared void — it gives nothing back",
                    null,
                    ret.Line, ret.Column,
                    "return a value from a void function",
                    "Remove the value, or change the function's return type if you need to produce a result.");
            // bare return in void → ok
        }
        else if (FailureType.IsVoidOrFailure(_expectedReturnType))
        {
            // `void or failure`: a bare `Return.` is success, and a failure is the only value.
            if (ret.Value != null)
            {
                var given = InferType(ret.Value);
                if (!IsFailureExpr(ret.Value) && given is not (FailureMarkerType or FailureType { IsVoid: true }))
                    throw TypeError(
                        "this function is declared 'void or failure' — when it works it gives nothing back",
                        $"You declared the return type on line {_functionDeclarationLine}",
                        ret.Line, ret.Column,
                        "return a value from it",
                        "Write 'Return.' for success, or 'Return a failure \"…\".' when it does not work.");
            }
        }
        else // non-void function
        {
            if (ret.Value == null)
                throw TypeError(
                    $"this function is declared to give back a {FormatType(_expectedReturnType)}",
                    $"You declared the return type as {FormatType(_expectedReturnType)} on line {_functionDeclarationLine}",
                    ret.Line, ret.Column,
                    "return without a value",
                    $"Provide a {FormatType(_expectedReturnType)} value to return.");

            // ★ Asked BEFORE the type is inferred, because returning an axiom is the one place a
            // name bound to one may be reached for at all — see the guard in InferTypeCore. What
            // happens next is RunAxiomOnReturn's: an axiom runs when it is returned, and the
            // declared type decides what it becomes.
            // ⚠ Returning an axiom INTO an axiom type hands the axiom itself back, unrun. Only a
            // return into some other type runs it — which is the whole of "an axiom runs when it is
            // returned", now that there is a type a function can give one back as.
            // A bare `[…]` returned as source takes its language from the declared return type.
            // ★ Through `or failure` and `voidable`: both hand the source back unrun as well.
            var handsBack = HandedBackType(_expectedReturnType);
            TagBareAxiom(ret.Value, handsBack);
            var returnType = AxiomBehind(ret.Value) is not null && handsBack is not AxiomType
                ? RunAxiomOnReturn(ret, _expectedReturnType)
                : InferType(ret.Value);
            // Returning an axiom into something that is NOT an axiom type means running it, and
            // running needs its source — which a parameter or another call's result does not carry.
            if (returnType is AxiomType unreachable && _expectedReturnType is not null
                && handsBack is not AxiomType)
                throw AxiomSourceNotReachable(unreachable, ret.Line, ret.Column);
            NoteReturned(ret.Value, returnType);
            if (IsRabbitType(returnType))
                throw TypeError(
                    "rabbits cannot be returned — they flow downward only",
                    null, ret.Line, ret.Column,
                    "return a rabbit from a function",
                    "Pass the rabbit as an argument instead, or return a value that lives in it (a handle into the rabbit).");
            if (_returnsSayItFails && returnType is FailureMarkerType && !IsAssignable(_expectedReturnType!, returnType))
                _expectedReturnType = new FailureType(_expectedReturnType!);
            // ★ Returning a FAILURE from a function that did not say it can fail is almost always
            // "I want this to be able to fail", and the general advice below — change the returned
            // value to a number — told that writer to stop failing. Found by writing the tutorial's
            // lesson on failure, whose natural first step is adding `return a failure` to a word
            // bound in the lesson before.
            if (ret.Value is FailureLiteral && _expectedReturnType is not null
                && returnType != null && !IsAssignable(_expectedReturnType, returnType))
                throw TypeError(
                    $"this function is declared to give back a {FormatType(_expectedReturnType)}, and a failure is not one",
                    $"You declared the return type as {FormatType(_expectedReturnType)} on line {_functionDeclarationLine}",
                    ret.Line, ret.Column,
                    "return a failure from it",
                    $"If it is meant to be able to fail, say so where it is declared: "
                  + $"'Bind {FormatType(_expectedReturnType)} or failure to …'.");

            if (returnType != null && !IsAssignable(_expectedReturnType!, returnType))
                throw TypeError(
                    $"this function is declared to give back a {FormatType(_expectedReturnType!)}",
                    $"You declared the return type as {FormatType(_expectedReturnType!)} on line {_functionDeclarationLine}",
                    ret.Line, ret.Column,
                    $"return a {FormatType(returnType)} value",
                    $"Change the returned value to a {FormatType(_expectedReturnType!)}.");
        }
    }

    // A condition must be a fact. ⚠ Unchecked until 2026-10-30: `If 5` and `If "a"` checked clean,
    // and a voidable fact did too — then the interpreter stopped only when it held void, and the
    // compiled program would not build. `when`, `and` and `not` always checked theirs.
    private void CheckCondition(IExpression condition, int line, int col)
    {
        var type = InferType(condition);
        if (type is null or FactType) return;
        if (type is VoidableType { Inner: FactType })
            throw VoidableMisuse(
                condition, "a condition has to be true or false", "use a voidable fact as a condition",
                $"'({Defaulted(condition, CufetType.Fact)})'", line, col);
        throw TypeError(
            "a condition has to be true or false",
            null,
            line, col,
            $"use a {FormatType(type)} as a condition",
            "Compare it to something so it says true or false, as in 'If count is 0'.");
    }

    /// <summary>A position that is written out is a whole number.</summary>
    private static void CheckIndex(IExpression index, int line, int col)
    {
        if (index is NumberLiteral { Value: var v } && v % 1 != 0)
            throw TypeError(
                "item positions must be whole numbers",
                null,
                line, col,
                $"use {v} as a position",
                "Positions are counted 1, 2, 3 and so on. Use a whole number.");
    }

    /// <summary>A position in a series, a record or an object is a number.</summary>
    /// <remarks>
    /// Asked after what is being read, because something with no positions at all is the first thing
    /// to say. ⚠ Until 2026-12-26 nothing asked: a text or an undefined name checked clean and died
    /// when it ran, and a position proven not void built C that gcc refused.
    /// </remarks>
    private void CheckPosition(IExpression? index, int line, int col)
    {
        if (index == null) return;
        var type = InferType(index);
        if (type is VoidableType { Inner: NumberType })
            throw VoidableMisuse(index, "an item position has to be a number that is there",
                "use a voidable number as a position", $"'({Defaulted(index, CufetType.Number)})'", line, col);
        if (type is not (null or NumberType))
            throw TypeError(
                "item positions must be numbers",
                null,
                line, col,
                $"use a {FormatType(type)} as a position",
                "Positions are counted 1, 2, 3 and so on. Use a whole number.");
    }

    // Public entry point: infers a type and resolves any ObjectType placeholder that survived
    // into the result (belt-and-suspenders after Pass2ResolveTypes handles _objectDefs).
    private CufetType? InferType(IExpression expr)
    {
        var t = InferTypeCore(expr);
        // ⚠ An axiom type is INFERRED here and refused by ResolveParamType, which is what makes
        // "written down anywhere" and "the type of the declaration that names it" different things.
        var resolved = t is null or AxiomType ? t : ResolveParamType(t);
        // Set on every read, null included: a node checked again elsewhere must not keep an old answer.
        // A judgment's `it` is narrowed too: its arm says what it is.
        // A task's name is only waited on — see TaskNameAsValue (provisional).
        if (expr is VariableReference handleRead && resolved is TaskHandleType && !_awaitingTaskName)
            throw TaskNameAsValue(handleRead);
        if (expr is VariableReference read)
        {
            read.NarrowedType = NarrowedNow(read.Name) != null
                             || (read.Name == "it" && TryLookup(read.Name, out var bound) && bound.Judged) ? resolved : null;
            if (TryLookup(read.Name, out var held) && held.Permanent && !held.IsParameter
                && held.Type is not AxiomType && CopiedWhenItMoves(held.Type))
                _permanentReads.Add(read);
        }
        // A permanent field is frozen the same way: what it holds moves on as a copy.
        if (expr is PossessiveAccess field && CopiedWhenItMoves(resolved) && !_castCallees.Contains(field)
            && InferType(field.Target) is ObjectType holder && IsPermanentInOtOrPromoted(holder, field.Member))
            _permanentReads.Add(field);
        NoteReadsInPlace(expr, resolved);
        return resolved;
    }

    /// <summary>The operands this expression only looks at, given what it gives back.</summary>
    private void NoteReadsInPlace(IExpression expr, CufetType? result)
    {
        switch (expr)
        {
            // What is read out is handed on, so the place is only looked at when that holds nothing
            // changeable: `item 3 of and-table`, but not `item 1 of grid`.
            case SeriesAccess access:      ReadInPlace(access.Target, result); break;
            case MapLookup lookup:         ReadInPlace(lookup.Map, result); break;
            case RecordNamedAccess named:  ReadInPlace(named.Record, result); break;
            // ⚠ Not the method a cast calls: that runs on the whole object, and what it gives back
            // may be the object's own series (measured 2026-12-02: `Define xs as cast t's items-of on ().`
            // then inserting into xs changed a permanent t, read in place by this case).
            case PossessiveAccess field when !_castCallees.Contains(field): ReadInPlace(field.Target, result); break;
            case SortExpression sorted:    ReadInPlace(sorted.Series, result); break;
            case SeriesReverse reversed:   ReadInPlace(reversed.Series, result); break;
            case RandomItem picked:        ReadInPlace(picked.Series, result); break;
            // Only counted, tested or printed.
            case MatrixAccess cell:        ReadInPlace(cell.Matrix); break;
            case SeriesLength length:      ReadInPlace(length.Series); break;
            case SetHasMember member:      ReadInPlace(member.Set); break;
            case MapHasKey hasKey:         ReadInPlace(hasKey.Map); break;
            case MapHasEntry hasEntry:     ReadInPlace(hasEntry.Map); break;
            case IsTypeCheck test:         ReadInPlace(test.Target); break;
            case TextConvert converted:    ReadInPlace(converted.Value); break;
            // A comparison, `contains` and the like. ⚠ Not an object's or a record's operand: an
            // overload is handed its operands, and could change what one of them holds.
            case BinaryExpression { Left: var left, Right: var right } when result is FactType:
                foreach (var side in new[] { left, right })
                    if (side is VariableReference read && TryLookup(read.Name, out var info)
                        && info.Type is not (ObjectType or RecordType))
                        ReadInPlace(side);
                break;
        }
    }

    // ── Copied when it moves ─────────────────────────────────────────────
    // ★ `permanently` freezes what a name holds (decided 2026-12-01), and a series or a map is
    // SHARED by whatever else is given it — so a permanent one handed on would be changed through
    // the other name. Every read of one is therefore a COPY (VariableReference.CopiedOut), except a
    // read that only looks: an item that holds nothing changeable, a count, a test, a print.
    // ★ Decided ONCE, after every body is checked, from two sets that do not care in what order or
    // how often a node was inferred — so the checker written in Cufet can give the same answer.
    // A read left out of the second set by mistake only costs a copy; it can never share.

    /// <summary>Every read of a permanent name holding something that could be changed.</summary>
    private readonly HashSet<IExpression> _permanentReads = new(ReferenceEqualityComparer.Instance);

    /// <summary>The reads among them that only look, and hand nothing changeable on.</summary>
    private readonly HashSet<IExpression> _readsInPlace = new(ReferenceEqualityComparer.Instance);

    /// <summary>A value of this type holds something two names could share and one change.</summary>
    /// <remarks>A channel is shared on purpose, safely, and is never frozen; a function or a stash
    /// is not data.</remarks>
    private bool CopiedWhenItMoves(CufetType? type) =>
        type is not (null or ChannelType or FunctionType or StashType or AxiomType or AddressType or BookType)
        && FieldHoldsContainer(type, new HashSet<string>(StringComparer.Ordinal));

    /// <summary>The operand is only looked at here: a read of it hands nothing changeable on.</summary>
    private void ReadInPlace(IExpression operand)
    {
        // Through one read after another, `item 1 of item 2 of grid`, to what they start from.
        while (operand is SeriesAccess or MapLookup or RecordNamedAccess)
            operand = operand switch
            {
                SeriesAccess access => access.Target,
                MapLookup lookup    => lookup.Map,
                _                   => ((RecordNamedAccess)operand).Record,
            };
        if (operand is VariableReference or PossessiveAccess) _readsInPlace.Add(operand);
    }

    /// <summary>The operand is looked into, and what comes out holds nothing changeable.</summary>
    private void ReadInPlace(IExpression operand, CufetType? result)
    {
        if (result is not null && !CopiedWhenItMoves(result)) ReadInPlace(operand);
    }

    /// <summary>Names a permanent `Define` is given, which it takes a copy of rather than shares.</summary>
    private readonly HashSet<VariableReference> _ownCopies = new(ReferenceEqualityComparer.Instance);
    /// <summary>The method each cast calls, as `t's total`: not a read of a field.</summary>
    private readonly HashSet<PossessiveAccess> _castCallees = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// A permanent name keeps a copy of its own of what it is given: `Define k as xs permanently.`
    /// shared xs's series, and a later `Insert 5 into xs.` changed the constant.
    /// </summary>
    private void KeepOwnCopy(IExpression value)
    {
        switch (value)
        {
            case ConditionalExpression chosen: KeepOwnCopy(chosen.Value); KeepOwnCopy(chosen.Alternative); return;
            case ButVoidDefault defaulted:     KeepOwnCopy(defaulted.Voidable); KeepOwnCopy(defaulted.Default); return;
            case FailureFallback fallback:     KeepOwnCopy(fallback.Fallible); KeepOwnCopy(fallback.Default); return;
        }
        if (AccessRoot(value) is VariableReference root) _ownCopies.Add(root);
    }

    private void MarkCopiedOut()
    {
        foreach (var read in _permanentReads)
        {
            bool copied = !_readsInPlace.Contains(read);
            if (read is VariableReference name) name.CopiedOut = copied;
            else if (read is PossessiveAccess field) field.CopiedOut = copied;
        }
        foreach (var read in _ownCopies) read.CopiedOut = true;
    }

    // `<bits> at <n> bits`. The impossible case is caught at CHECK time when it is knowable: a
    // literal value with a literal width that cannot hold it. Everything else is a runtime error,
    // in the same class as dividing by zero -- not a `failure`, which would force a `Try` around an
    // operation that is almost always fine.
    private CufetType InferBitsAtWidth(BitsAtWidth baw)
    {
        var target = InferType(baw.Target);
        if (target is not null and not BitsType)
            throw TypeError(
                $"'at ... bits' states the width of a bits value, but this is a {FormatType(target)}",
                null, baw.Line, baw.Column,
                "state a width on something that is not a bits value",
                "Only a bits value carries a width, as in '0b0 at 3 bits'.");

        var width = InferType(baw.Width);
        if (width is not null and not NumberType)
            throw TypeError(
                $"a stated width must be a number, but this is a {FormatType(width)}",
                null, baw.Line, baw.Column,
                "state a width that is not a number",
                "Write the count of bits, as in '0b0 at 3 bits'.");

        if (baw.Target is BitsLiteral bl && baw.Width is NumberLiteral nl)
        {
            if (nl.Value < 0 || nl.Value != decimal.Truncate(nl.Value))
                throw TypeError(
                    $"a stated width must be a whole number of bits, not {nl.Value}",
                    null, baw.Line, baw.Column, "state a fractional or negative width",
                    "Write a whole count, as in '0b0 at 3 bits'.");
            int needed = 64;
            while (needed > 0 && (bl.Value >> (needed - 1)) == 0) needed--;
            if (nl.Value < needed)
                throw TypeError(
                    $"{(int)nl.Value} bits cannot hold this value - it needs {needed}",
                    null, baw.Line, baw.Column,
                    $"narrow a value to {(int)nl.Value} bits",
                    "Widening is always fine; narrowing is refused when it would drop a set bit, " +
                    "because a packer that loses its high bits writes data that decodes to garbage. " +
                    "Mask with 'and' if dropping them is what you meant.");
        }
        return CufetType.Bits;
    }

    // Top-level data names hidden from the detached body currently being checked. Empty everywhere
    // else. Set by ImportTopLevelVisible; see the note there for why an unresolved name was not
    // enough on its own.
    private HashSet<string> _hiddenTopLevelData = new(StringComparer.Ordinal);

    // ★ The ONE place the top-level visibility rule lives. Every body that runs detached from the
    // top-level scope — a top-level function, a method, a getter, a setter, a destructor, an
    // operator overload, a top-level lambda — imports exactly this: function signatures (so mutual
    // recursion resolves) and `permanently` constants.
    //
    // The old rule hid all top-level data, justified as "keeps data flow explicit and prevents
    // hidden mutation". A `permanently` binding cannot be mutated, so none of that applies to it —
    // the rule was broader than the reason for it. Letting exactly the immutable half through gives
    // back shared constants without letting global mutable state in. This is what `static` would
    // have been, minus the part worth refusing.
    //
    // ★ It also records what it filtered OUT. Isolating the scope hides those names, but an
    // unresolved name infers to null and the check passes SILENTLY — so a program reading top-level
    // data from a detached body type-checked clean, refused at RUNTIME interpreted, and emitted
    // undeclared C compiled. Three answers to one program. Recording the hidden names lets
    // InferTypeCore refuse at check time, identically for both backends.
    //
    // ⚠ Callers must save _hiddenTopLevelData before calling and restore it in their finally — a
    // nested body must not inherit an outer body's hidden set after the outer scope is restored.
    /// <summary>
    /// A bundled book's own file-scope names, and nothing else the top level holds.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ⚠⚠ THE WHOLE TOP LEVEL USED TO BE REFUSED HERE, and the reason was real: the prelude is
    /// prepended to the writer's program, so a book's method body could see the WRITER's functions
    /// — and a program declaring <c>Bind number to total</c> broke <c>log</c>, whose running sum is
    /// called <c>total</c>. The book was written without sight of the program, so nothing in the
    /// program should reach it.
    /// </para>
    /// <para>
    /// ★ What changed is that a bundled book's own top-level names are now PRIVATIZED, the same as
    /// an external book's — <c>log-two</c> in <c>math.cufe</c> becomes <c>log-two in math</c>. That
    /// name has a space in it and cannot be written, so importing it can collide with nothing a
    /// program could ever declare. The guard could stop refusing everything and start refusing
    /// everything that is not the book's own.
    /// </para>
    /// <para>
    /// ⚠ Suffix-matched, because the rename is what carries the ownership. There is no separate
    /// table to fall out of step with the names themselves.
    /// </para>
    /// </remarks>
    private void ImportOwnBookNames(
        (List<Dictionary<string, TypeInfo>> V, List<Dictionary<string, CufetType>> T) saved,
        string? book)
    {
        if (book is null) return;
        string owned = " in " + book;

        foreach (var scope in saved.V)
            foreach (var (k, v) in scope)
                if (k.EndsWith(owned, StringComparison.Ordinal)
                    && (v.Type is FunctionType || v.Shared))
                    Scope[k] = v;

        // Its own top-level DATA is still hidden, exactly as a writer's own is — the rule about
        // bodies not reading mutable top-level state is not a book privilege to opt out of.
        _hiddenTopLevelData = saved.V
            .SelectMany(scope => scope)
            .Where(kv => kv.Key.EndsWith(owned, StringComparison.Ordinal)
                      && kv.Value.Type is not FunctionType && !kv.Value.Shared)
            .Select(kv => kv.Key)
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>The program's own scope, which every body's scopes stand apart from.</summary>
    private Dictionary<string, TypeInfo> _globalScope = new(StringComparer.Ordinal);

    /// <summary>The name is a function of the whole program, and not of a block in it.</summary>
    private bool IsProgramFunction(string name, TypeInfo info) =>
        info.Type is FunctionType && _globalScope.TryGetValue(name, out var global)
        && global.Type is FunctionType && global.EstablishingLine == info.EstablishingLine;

    /// <param name="ofType">The body belongs to a type rather than to the block it is written in: a
    /// method, a getter, a setter, an unmaker. It takes nothing of that block along, so a function bound
    /// in the function around it is no more its own than that function's other names are.</param>
    private void ImportTopLevelVisible(
        (List<Dictionary<string, TypeInfo>> V, List<Dictionary<string, CufetType>> T) saved, bool ofType = false)
    {
        bool Local(string name, TypeInfo info) =>
            ofType && info.Type is FunctionType && !IsProgramFunction(name, info);

        var hidden    = new List<string>();
        var constants = new List<string>();
        var functions = new List<string>();
        foreach (var scope in saved.V)
            foreach (var (k, v) in scope)
                if (Local(k, v)) { Scope.Remove(k); hidden.Add(k); functions.Add(k); }
                else if (v.Type is FunctionType || v.Shared) Scope[k] = v;
                else
                {
                    hidden.Add(k);
                    // A block's own constant hides a shared one of its name, and is not seen itself.
                    if (v.OfItsBlock) { Scope.Remove(k); constants.Add(k); }
                }

        // One bound further down the block is no more a method's than one bound above it.
        if (ofType)
            foreach (var name in _boundBelow.SelectMany(below => below))
                if (!_globalScope.ContainsKey(name)) { hidden.Add(name); functions.Add(name); }

        _hiddenTopLevelData = new HiddenNames(
            hidden, saved.V.Skip(1).SelectMany(s => s).Select(kv => kv.Key), constants, functions);
    }

    /// <summary>The names a body cannot see: which of them a block around it holds, which are constants
    /// of the block's own, and which are functions of it that a method does not take along.</summary>
    private sealed class HiddenNames(IEnumerable<string> all, IEnumerable<string> ofBlock,
                                     IEnumerable<string> constants, IEnumerable<string> functions)
        : HashSet<string>(all, StringComparer.Ordinal)
    {
        public HashSet<string> OfBlock { get; } = new(ofBlock, StringComparer.Ordinal);
        public HashSet<string> Constants { get; } = new(constants, StringComparer.Ordinal);
        public HashSet<string> Functions { get; } = new(functions, StringComparer.Ordinal);
    }

    // The same rule the interpreter enforced at runtime, moved to check time so both backends
    // refuse identically — and so `check` stops passing a program that cannot run. The wording
    // follows the interpreter's original message, which was already the clearest thing about this.
    private TypeException HiddenTopLevelDataError(VariableReference vr) =>
        _hiddenTopLevelData is HiddenNames { Functions: var functions } && functions.Contains(vr.Name)
        ? TypeError(
            $"'{vr.Name}' belongs to the block this method is written in, and a method can't see it",
            null, vr.Line, vr.Column,
            $"use '{vr.Name}' inside a method",
            $"A method belongs to its type, and can be cast where that block is gone. Pass '{vr.Name}' in as a "
          + $"parameter, or keep it in a field.")
        :
        // A method written inside a function reads its type's fields and not that function's names,
        // which are no top-level value: it belongs to the type, and the type to the program.
        _hiddenTopLevelData is HiddenNames hidden && hidden.OfBlock.Contains(vr.Name) && TryLookup("one", out _)
        ? TypeError(
            $"'{vr.Name}' belongs to the block this method is written in, and a method can't see it",
            null, vr.Line, vr.Column,
            $"read '{vr.Name}' inside a method",
            $"A method belongs to its type, so it sees its own names, other functions, and top-level "
          + $"`permanently` constants. Pass '{vr.Name}' in as a parameter.")
        // Told its own reason: the advice below is to make it `permanently`, and it is.
        : _hiddenTopLevelData is HiddenNames { Constants: var constants } && constants.Contains(vr.Name)
        ? TypeError(
            $"'{vr.Name}' belongs to the block it's defined in, and a function can't see it",
            $"A function can be called after that block's 'Done.', and what '{vr.Name}' stands for is gone by then",
            vr.Line, vr.Column,
            $"read '{vr.Name}' inside a function",
            $"Pass '{vr.Name}' in as a parameter.")
        : TypeError(
            $"'{vr.Name}' is a top-level value, but function and method bodies can't see top-level data",
            null, vr.Line, vr.Column,
            $"read '{vr.Name}' inside a top-level function or a method",
            $"They see other functions (for mutual recursion) and top-level `permanently` constants, " +
            $"but not top-level data that can change. This keeps data flow explicit and prevents " +
            $"hidden mutation.\n" +
            $"Declare it `Define {vr.Name} as <value> permanently.` if it never changes, or pass " +
            $"'{vr.Name}' in as a parameter, or define the function inside a scope where " +
            $"'{vr.Name}' is already bound, so it captures '{vr.Name}' as a closure.");

    // Returns null for genuine inference gaps (undeclared variable, unhandled expression form).
    // Returns a concrete CufetType for anything we can type statically.
    // Throws TypeException for operand type mismatches.
    // `unbury s` gives `voidable T` — the next value, or void once the stash is spent. A voidable
    // rather than a separate "is it done" question, so the spent case is narrowed exactly like any
    // other absent value and cannot be forgotten.
    private CufetType? InferUnbury(UnburyExpression unbury)
    {
        var inner = InferType(unbury.Stash);
        if (inner is StashType stash) return new VoidableType(stash.ElementType);

        throw TypeError(
            inner == null
                ? "'unbury' needs a stash, and the type of what it was given can't be determined"
                : $"'unbury' needs a stash, but this is {FormatType(inner)}",
            null, unbury.Line, unbury.Column,
            "unbury something that is not a stash",
            "A stash comes from calling a function that buries: 'Define s as cast walk on (tree).'");
    }

    private CufetType? InferTypeCore(IExpression expr) => expr switch
    {
        NumberLiteral                                                                                    => CufetType.Number,
        BitsLiteral                                                                                     => CufetType.Bits,
        BitsAtWidth baw                                                                                 => InferBitsAtWidth(baw),
        BitsShift bs                                                                                    => InferBitsShift(bs),
        StringLiteral                                                                                    => CufetType.Text,
        AxiomLiteral axiom                                                                               => InferAxiomLiteral(axiom),
        BooleanLiteral                                                                                   => CufetType.Fact,
        VoidLiteral                                                                                      => CufetType.Void,
        UnburyExpression unbury                                                                          => InferUnbury(unbury),
        UnaryExpression unary                                                                            => InferUnary(unary),
        BinaryExpression bin                                                                             => InferBinary(bin),
        VariableReference { Name: var n } when NarrowedNow(n) is { } narrowed                           => NoteConstantUse(n, narrowed),
        // An axiom reached for by name, anywhere but a return. `State get-pid.` used to check
        // clean, print a C# object interpreted, and emit C that would not build — three answers to
        // one program, which is the shape a use guard exists to close. CheckReturn takes the legal
        // case before it ever asks for a type, so nothing that reaches here is one.
        // An axiom reached for by name, anywhere but a return, a cast, or a `Define` binding it to
        // another name. `State get-pid.` used to check clean, print a C# object interpreted, and
        // emit C that would not build — three answers to one program, which is the shape a use
        // guard exists to close. CheckReturn and CheckDefine take the legal cases before they ever
        // ask for a type, so nothing that reaches here is one.
        // ⚠ Only an axiom that never said what it gives BACK. One that did is a VALUE now — it can
        // be passed, stored and handed back — so it falls through to the ordinary name lookup below
        // and carries its AxiomType with it. What it still cannot do is be PRINTED, and that is the
        // compiler's own clean refusal rather than a rule repeated here: `State <a function>` is
        // refused the same way, and an axiom is a callable.
        // ★ C SOURCE that takes nothing IS a value now — its text, ready to fill a code hole or be
        // converted to text (DESIGN *An axiom's text as a value*). One that takes parameters has to
        // be filled first, and cufet source is still placed only by `Cite`.
        VariableReference { Name: var an } when TryLookup(an, out var ati)
                                            && ati.Type is AxiomType { ReturnType: null } axiomInfo
                                            && !IsSourceValue(axiomInfo)
                                                                                                 => throw AxiomUsedAsValue(an, axiomInfo, expr),
        VariableReference { Name: var n } when TryLookup(n, out var ti)                                  => NoteConstantUse(n, NoteModuleUse(n, NoteFunctionValue(ti, n, expr))),
        VariableReference hv when _hiddenTopLevelData.Contains(hv.Name)                                  => throw HiddenTopLevelDataError(hv),
        VariableReference vr                                                                              => NoteUnresolvedName(vr),
        SeriesLiteral lit                                                                                => NoteCarrier(lit, InferSeriesLiteral(lit)),
        SeriesAccess acc                                                                                 => InferSeriesAccess(acc),
        SetLiteral setLit                                                                                => InferSetLiteral(setLit),
        SetHasMember setHas                                                                              => InferSetHasMember(setHas),
        SeriesLength sl                                                                                  => InferSeriesLength(sl),
        CastExpression cast                                                                              => InferCastExpr(cast),
        RecordLiteral lit                                                                                => NoteCarrier(lit, InferRecordLiteral(lit)),
        RecordNamedAccess rna                                                                            => InferRecordNamedAccess(rna),
        ObjectLiteral lit                                                                                => NoteCarrier(lit, InferObjectLiteral(lit)),
        PossessiveAccess poss                                                                            => InferPossessiveAccess(poss),
        TextJoin tj                                                                                      => InferTextJoin(tj),
        TextConvert tc                                                                                   => InferTextConvert(tc),
        NumberConvert nc                                                                                 => InferNumberConvert(nc),
        BitsConvert bc                                                                                  => InferBitsConvert(bc),
        ForeignTextAt fta                                                                                => InferForeignTextAt(fta),
        TextSplit split                                                                                  => InferTextSplit(split),
        TextContains contains                                                                            => InferTextContains(contains),
        TextAffixTest affixTest                                                                          => InferTextAffixTest(affixTest),
        TextFind find                                                                                    => InferTextFind(find),
        TextSubstringRange range                                                                         => InferTextSubstringRange(range),
        TextSubstringEdge edge                                                                           => InferTextSubstringEdge(edge),
        TextReplace replace                                                                              => InferTextReplace(replace),
        TextCase tcase                                                                                   => InferTextCase(tcase),
        CharacterTest classTest                                                                          => InferCharacterTest(classTest),
        CodePointOf codePoint                                                                            => InferCodePointOf(codePoint),
        TextTrim trim                                                                                    => InferTextTrim(trim),
        SortExpression sort                                                                              => InferSort(sort),
        SeriesReverse reversed                                                                           => InferSeriesReverse(reversed),
        RangeExpression re                                                                               => InferRangeExpr(re),
        ButVoidDefault bvd                                                                               => InferButVoidDefault(bvd),
        ConditionalExpression ce                                                                         => InferConditional(ce),
        FailureLiteral fl                                                                                => InferFailureLiteral(fl),
        FailureFallback ff                                                                               => InferFailureFallback(ff),
        FailurePropagate fp                                                                              => InferFailurePropagate(fp),
        MapLiteral ml                                                                                    => NoteCarrier(ml, InferMapLiteral(ml)),
        MapLookup  mlu                                                                                   => InferMapLookup(mlu),
        MapHasKey  mhk                                                                                   => InferMapHasKey(mhk),
        MapHasEntry mhe                                                                                  => InferMapHasEntry(mhe),
        LambdaLiteral lambda                                                                             => InferLambdaLiteral(lambda),
        ReadExpression re                                                                                 => InferReadExpr(re),
        FileReadExpression fre                                                                           => InferFileReadExpr(fre),
        RunExpression run                                                                                => InferRunExpr(run),
        MatrixLiteral ml                                                                                 => InferMatrixLiteral(ml),
        ChaseLiteral cl                                                                                  => InferChaseLiteral(cl),
        MatrixSized   mz                                                                                 => InferMatrixSized(mz),
        MatrixAccess  ma                                                                                 => InferMatrixAccess(ma),
        IsTypeCheck   tc                                                                                 => InferIsTypeCheck(tc),
        EnvironmentVariableExpression env                                                                => InferEnvVar(env),
        // Voidable for the same reason the environment variable is: the answer comes from the OS
        // and the OS is allowed to have none. Void only when the directory was removed underneath
        // the process, which is rare enough that nobody writes for it and real enough to not lie.
        ProgramArgumentsExpression                                                                       => new SeriesType(CufetType.Text),
        CurrentDirectoryExpression                                                                       => new VoidableType(CufetType.Text),
        DirectoryContentsExpression   dce                                                                => InferDirectoryContents(dce),
        PathCheckExpression           pce                                                                => InferPathCheck(pce),
        InterruptRequestedExpression                                                                     => CufetType.Fact,
        RandomNumber  rn                                                                                 => InferRandomNumber(rn),
        RandomItem    ri                                                                                 => InferRandomItem(ri),
        RandomlyShuffled rs                                                                              => InferRandomlyShuffled(rs),
        RandomGuess   rg                                                                                 => InferRandomGuess(rg),
        ChannelCreation cc                                                                               => InferChannelCreation(cc),
        DeliveryExpression de                                                                            => InferDeliveryExpression(de),
        AwaitedResultExpression are                                                                      => InferAwaitedResultExpression(are),
        PipeExpression pipe                                                                              => InferSubprocessPipeExpr(pipe),
        _                                                                                                => null,
    };

    private CufetType InferEnvVar(EnvironmentVariableExpression env)
    {
        var nameType = InferType(env.Name);
        if (nameType != null && nameType != CufetType.Text)
            throw TypeError(
                "the environment variable name must be text",
                null, env.Line, env.Column,
                $"use a {FormatType(nameType)} as an environment variable name",
                "The variable name must be text (text in quote marks, or a name that holds text).");
        return new VoidableType(CufetType.Text);
    }

    private CufetType InferReadExpr(ReadExpression re)
    {
        var sourceType = InferType(re.Source);
        // ★ Reading from TEXT is nearly always a file name missing its two words — `read all from
        // "notes.txt"` — and the advice below was about opening streams. Found by writing the
        // tutorial's lesson on files. `read a line` has no file form, so it keeps the stream advice.
        if (sourceType == CufetType.Text && re.Form is ReadForm.All or ReadForm.AllLines)
            throw TypeError(
                "you can read from a file or a stream, and this is a piece of text",
                null, re.Line, re.Column,
                $"read from {FormatExpr(re.Source)}",
                $"If it names a file, say so: 'read {(re.Form == ReadForm.All ? "all" : "all lines")} "
              + $"from the file {FormatExpr(re.Source)}'.");
        if (sourceType != null && sourceType is not ReadableStreamType { ElementType: TextType })
            throw TypeError(
                "read expects a readable stream of text",
                null, re.Line, re.Column,
                $"read from a {FormatType(sourceType)}",
                "Use a readable stream of text as the source — 'the input' is always available, or use 'With the file ... open for reading as s:' for a file stream.");

        return re.Form switch
        {
            ReadForm.Line     => new VoidableType(CufetType.Text),
            ReadForm.All      => CufetType.Text,
            ReadForm.AllLines => new SeriesType(CufetType.Text),
            _                 => throw new InvalidOperationException($"Unknown ReadForm {re.Form}"),
        };
    }

    // <bits> shifted left|right by <number>. Shifting is wiring, not a gate — it moves bits
    // rather than combining them — so it is a transform of its own rather than an operator, and
    // the amount is a COUNT OF POSITIONS: a quantity, like the 3 in 'item 3 of s', not a pattern.
    private CufetType? InferBitsShift(BitsShift shift)
    {
        var target = InferType(shift.Target);
        var amount = InferType(shift.Amount);

        if (target != null && target != CufetType.Bits)
            throw TypeError(
                "shifting works on bits",
                null, shift.Line, shift.Column,
                $"shift a {FormatType(target)}",
                target == CufetType.Number
                    ? "A number is a quantity, and has no bit positions to move. Write the " +
                      "value as a bit pattern (0xFF, 0b1010, 0o755) if that is what you meant."
                    : "Only a bits value can be shifted.");

        if (amount != null && amount != CufetType.Number)
            throw TypeError(
                "the shift amount counts positions, so it is a number",
                null, shift.Line, shift.Column,
                $"shift by a {FormatType(amount)}",
                "Write how many places to move as an ordinary number — 'flags shifted left by 3' " +
                "— not as a bit pattern. It is a count, like the 3 in 'item 3 of s'.");

        return CufetType.Bits;
    }

    private CufetType? InferUnary(UnaryExpression unary)
    {
        var operand = InferType(unary.Operand);
        if (operand == null) return null;
        if (unary.Op == TokenType.Not)
        {
            if (operand == CufetType.Fact) return CufetType.Fact;
            // On bits, 'not' flips every bit inside the value's own width — 'not 0xFF' is 0x00.
            // The type is unsigned and has a width, which is exactly why that is the answer
            // rather than the -6 a signed reading would give.
            if (operand == CufetType.Bits) return CufetType.Bits;
            throw TypeError(
                "'not' flips a fact or a bit pattern",
                null,
                unary.Line, unary.Column,
                $"negate a {FormatType(operand)} value",
                operand == CufetType.Number
                    ? "A number is a quantity, and has no bits to flip. Write the value as a " +
                    "bit pattern (0xFF, 0b1010, 0o755) if that is what you meant, or use " +
                    "unary minus if you wanted to negate the quantity."
                    : "Make sure the value you're negating is a fact (a true or false value) " +
                    "or a bits value. Write a comparison like 'x is 5' if you need one.");
        }
        // unary minus
        if (operand == CufetType.Number) return CufetType.Number;
        throw TypeError(
            "unary minus works on numbers only",
            null,
            unary.Line, unary.Column,
            $"negate a {FormatType(operand)} value",
            operand == CufetType.Bits
                ? "Bits are unsigned — a bit pattern has no negative. Did you mean 'not', " +
                "which flips every bit within the value's width?"
                : UnionNarrowingFix(unary.Operand, operand, CufetType.Number)
                  ?? "Make sure the value you're negating is a number.");
    }

    /// <summary>`hops is 2 or fewer`: read as `hops is 2`, or a fact named `fewer`. Refused with the line to
    /// write when no such name is in scope; the parser refuses the rest (AnotherWayToCompare).</summary>
    private void OrASizeWord(BinaryExpression bin)
    {
        if (bin is not { Op: TokenType.Or, Right: VariableReference { Name: var word } wrote }
            || Parser.SizeWord(word) is not { } size || TryLookup(word, out _)) return;
        var compared = bin.Left;
        while (compared is BinaryExpression { Op: TokenType.And, Right: var last }) compared = last;
        if (compared is not BinaryExpression { Op: TokenType.Equal, Right: var value }) return;
        var shown = FormatExpr(value);
        if (shown.Contains("<expression>")) shown = "…";
        throw TypeError(
            $"Cufet doesn't say 'or {word}' in a comparison",
            null, wrote.Line, wrote.Column,
            $"compare with 'or {word}'",
            $"Write '{Parser.CompareWith(size == TokenType.Gt ? TokenType.Gte : TokenType.Lte, shown)}'.");
    }

    private CufetType? InferBinary(BinaryExpression bin)
    {
        OrASizeWord(bin);
        var left  = InferType(bin.Left);
        // ★ The right side of an `and` runs only once the left is true, so it is checked knowing
        // what the left proved: `held is not void and held is greater than 3`.
        var proved = Narrow(bin.Op == TokenType.And ? ConjunctNarrowings(bin.Left) : []);
        CufetType? right;
        try { right = InferType(bin.Right); }
        finally { Unnarrow(proved); }

        if (left == null || right == null) return null;

        var l = left;
        var r = right;

        // Operator overload: an operand PAIR with a registered overload takes priority over the
        // numeric path. Dispatch before the switch.
        //
        // ★ The lookup is on the ordered pair, so `vec2 * number` and `number * vec2` are found
        // separately and neither implies the other. One of the two names always belongs to an
        // object (the checker refuses a pair of built-ins), so a built-in operator can never be
        // reached this way.
        if (bin.Op is TokenType.Plus or TokenType.Minus or TokenType.Star or TokenType.Slash)
        {
            if (OperandTypeName(l) is { } ln && OperandTypeName(r) is { } rn &&
                _overloadReturnTypes.TryGetValue((ln, rn, bin.Op), out var overloadReturn))
            {
                NoteSharedOperands(bin, l, r, ln, rn);
                if (overloadReturn is FailureType ft)
                {
                    if (!_inTryBlock && !_inFailureHandledContext)
                        throw NotHandled(
                            $"'{ln} {FormatOp(bin.Op)} {rn}'", bin.Line, bin.Column,
                            $"use '{FormatOp(bin.Op)}' on '{ln}' and '{rn}' without handling the potential failure",
                            "Wrap this in a 'Try to: / In case of failure:' block, or use 'but on failure <default>'.");
                    return _inTryBlock ? ft.Inner : (CufetType)ft;
                }
                return overloadReturn;
            }

            // ★ SCALING — `m * 2` and `2 * m`. Multiplying every element by a number, and the one
            // matrix operation that CANNOT FAIL: there are no dimensions to disagree. So it gives a
            // plain `matrix` rather than `matrix or failure`, and needs no `Try` around it.
            //
            // ⚠ That asymmetry is deliberate and is the whole design question this settled: making
            // scaling fallible for consistency with its neighbors would force a failure handler
            // around an operation with no failure in it, which teaches a reader the opposite of the
            // truth. `*` is fallible on two matrices because the dimensions can disagree; nothing
            // about the operator promises that.
            //
            // ⚠ Both orders, because `2M` and `M2` are the same thing wherever matrices are
            // written. That is not the overload rule — an OVERLOAD names an ordered pair, because a
            // writer's `-` and `/` are not commutative and the language cannot know which of theirs
            // is. This is built-in multiplication by a scalar, and it is commutative by definition.
            if (bin.Op is TokenType.Star &&
                ((l is MatrixType && r == CufetType.Number) || (l == CufetType.Number && r is MatrixType)))
                return MatrixType.Instance;

            // Matrix arithmetic: +, -, * are defined for (matrix, matrix) and always fallible
            // (dimension mismatch → failure). The matrix type is only in scope inside a
            // Pull a book on collections block, so scope-locality is enforced by the type itself.
            if (l is MatrixType && r is MatrixType &&
                bin.Op is TokenType.Plus or TokenType.Minus or TokenType.Star)
            {
                var matReturn = new FailureType(MatrixType.Instance);
                if (!_inTryBlock && !_inFailureHandledContext)
                    throw NotHandled(
                        $"matrix '{FormatOp(bin.Op)}'", bin.Line, bin.Column,
                        $"use '{FormatOp(bin.Op)}' on matrices without handling the potential failure",
                        "Wrap this in a 'Try to: / In case of failure:' block, or use 'but on failure <default>'.");
                return _inTryBlock ? MatrixType.Instance : (CufetType)matReturn;
            }
        }

        // A voidable number where a number goes — the refusal names void and says how to supply
        // one. Only when the other side is a number too, so a real mismatch keeps its own words.
        bool arithmetic = bin.Op is TokenType.Plus or TokenType.Minus or TokenType.Star
                                 or TokenType.Slash or TokenType.Percent;
        bool ordering   = bin.Op is TokenType.Lt or TokenType.Gt or TokenType.Lte or TokenType.Gte;
        if ((arithmetic || ordering)
            && (l is VoidableType { Inner: NumberType } || r is VoidableType { Inner: NumberType })
            && (l is NumberType or VoidableType { Inner: NumberType })
            && (r is NumberType or VoidableType { Inner: NumberType }))
        {
            var voidable = l is VoidableType ? bin.Left : bin.Right;
            // ⚠ IN BRACKETS, and the message says why. `carrots but void is 0 + 1` reads the
            // default as `0 + 1` — MEASURED: it printed 12 for a carrots of 12, not 13, silently.
            // And in a condition the unbracketed form does not parse at all.
            throw VoidableMisuse(
                voidable,
                arithmetic ? $"{FormatOp(bin.Op)} needs a number that is there" : "ordering needs a number that is there",
                arithmetic ? $"use {FormatOp(bin.Op)} with a voidable number" : "order a voidable number",
                $"'({Defaulted(voidable, CufetType.Number)})' in its place",
                bin.Line, bin.Column,
                note: "Keep the brackets: without them, the default runs on to the end of the line.");
        }

        return bin.Op switch
        {
            TokenType.Plus or TokenType.Minus or TokenType.Star or TokenType.Slash or TokenType.Percent
                when l == CufetType.Number && r == CufetType.Number
                => CufetType.Number,
            // Arithmetic on bit patterns. '/' is INTEGER division here, unlike on numbers —
            // the same surface with a different meaning per operand type, as matrix already
            // does. Building a mask needs subtraction ((1 shifted left by n) - 1) and address
            // work needs addition, so leaving arithmetic out would hobble the type.
            TokenType.Plus or TokenType.Minus or TokenType.Star or TokenType.Slash or TokenType.Percent
                when l == CufetType.Bits && r == CufetType.Bits
                => CufetType.Bits,
            TokenType.Plus or TokenType.Minus or TokenType.Star or TokenType.Slash or TokenType.Percent
                => throw TypeError(
                    "arithmetic requires numbers on both sides",
                    null,
                    bin.Line, bin.Column,
                    $"use {FormatOp(bin.Op)} with {FormatType(l)} and {FormatType(r)}",
                    UnionNarrowingFix(bin.Left, l, bin.Right, r, CufetType.Number)
                    ?? "If you meant arithmetic, both sides need to be numbers.\nIf you meant to join text, use 'joined to': \"hello\" joined to \" world\"."),
            // is void / is not void: voidable T compared to void
            TokenType.Equal or TokenType.NotEqual
                when (l is VoidableType && r is VoidType) || (l is VoidType && r is VoidableType)
                => CufetType.Fact,
            // voidable T compared directly to a plain T (or vice versa) — void is simply
            // unequal to any T, so this is total and needs no narrowing first. Lets a
            // voidable value (e.g. a failure's category) be tested against a concrete
            // value directly: 'the category of the failure is "bad-input"'.
            TokenType.Equal or TokenType.NotEqual
                when (l is VoidableType lv && r == lv.Inner) || (r is VoidableType rv && l == rv.Inner)
                => CufetType.Fact,
            // ★ A rabbit is never compared, to another rabbit or to anything else. It denotes a
            // REGION with its own lifetime rather than a value, and there is no sense in which
            // two of them are the same one — so the question is refused rather than answered.
            // Refusing is the reversible choice: it makes no claim, and it can become an answer
            // the day something needs to tell rabbits apart. Answering cannot be taken back.
            // Refused HERE, in the shared front end, so both backends refuse identically.
            TokenType.Equal or TokenType.NotEqual
                when IsRabbitType(l) || IsRabbitType(r)
                => throw TypeError(
                    "a rabbit can't be compared, not even to another rabbit",
                    "A rabbit is a region with a lifetime of its own, not a value that can match another",
                    bin.Line, bin.Column,
                    "compare a rabbit",
                    "Nothing tells one rabbit from another today. If you need that, it is worth asking for rather than working around."),
            TokenType.Equal or TokenType.NotEqual
                when l == r
                => CufetType.Fact,
            // Union type compared for equality with any value — legal on un-narrowed unions.
            TokenType.Equal or TokenType.NotEqual
                when l is UnionType || r is UnionType
                => CufetType.Fact,
            TokenType.Equal or TokenType.NotEqual
                => throw TypeError(
                    "equality comparison requires matching types",
                    null,
                    bin.Line, bin.Column,
                    $"compare a {FormatType(l)} to a {FormatType(r)}",
                    $"A {FormatType(l)} and a {FormatType(r)} can never be equal — this is likely a mistake. Check which side has the wrong type."),
            TokenType.Lt or TokenType.Gt or TokenType.Lte or TokenType.Gte
                when (l == CufetType.Number && r == CufetType.Number)
                  || (l == CufetType.Bits   && r == CufetType.Bits)   // unsigned, so well-ordered
                => CufetType.Fact,
            TokenType.Lt or TokenType.Gt or TokenType.Lte or TokenType.Gte
                => throw TypeError(
                    "ordering works on numbers and on bits",
                    null,
                    bin.Line, bin.Column,
                    $"order a {FormatType(l)} and a {FormatType(r)}",
                    UnionNarrowingFix(bin.Left, l, bin.Right, r, CufetType.Number)
                    ?? "Ordering comparisons (>, <, >=, <=) need both sides to be numbers, or " +
                    "both to be bits."),
            // The gates. A 32-bit AND *is* 32 AND gates side by side, so the same words work at
            // both widths: a fact is one bit, a bits value is N. They stay off `number`
            // deliberately — a quantity has no bits to combine, and that separation is what
            // keeps `not 5` from meaning -6.
            TokenType.And or TokenType.Or or TokenType.Xor
                when l == CufetType.Fact && r == CufetType.Fact
                => CufetType.Fact,
            TokenType.And or TokenType.Or or TokenType.Xor
                when l == CufetType.Bits && r == CufetType.Bits
                => CufetType.Bits,
            TokenType.And or TokenType.Or or TokenType.Xor
                when l == CufetType.Number || r == CufetType.Number
                => throw TypeError(
                    $"'{FormatOp(bin.Op)}' is a gate, and a number has no bits to combine",
                    null,
                    bin.Line, bin.Column,
                    $"use '{FormatOp(bin.Op)}' with {FormatType(l)} and {FormatType(r)}",
                    "Gates work on facts (one bit) and on bits (a pattern of them), not on " +
                    "numbers. A number is a quantity — 255 counts something, where 0xFF is a " +
                    "pattern of eight bits. Write the value as a bit pattern (0xFF, 0b1010, " +
                    "0o755), or convert with 'converted to hex'."),
            TokenType.And or TokenType.Or or TokenType.Xor
                => throw TypeError(
                    $"'{FormatOp(bin.Op)}' needs both sides to be the same kind of thing",
                    null,
                    bin.Line, bin.Column,
                    $"use '{FormatOp(bin.Op)}' with {FormatType(l)} and {FormatType(r)}",
                    $"Both sides of '{FormatOp(bin.Op)}' must be facts, or both must be bits. " +
                    "Did you mean to write a comparison like 'x is 0' rather than just 'x'?"),
            _ => null
        };
    }

    // T is assignable to target when:
    //   target == source (same type)
    //   target is voidable T and source is assignable to T (widening)
    //   target is voidable T and source is void (void is the absent case of any voidable T)
    //   target is T or failure and source is assignable to T, or is a failure
    //
    // ★ The wrappers RECURSE. They used to compare `source == v.Inner` outright, which meant
    // widening stopped dead at a wrapper: `(A or B)` accepted an `A`, but `(A or B) or failure`
    // and `voidable (A or B)` both refused one — the single most natural return type for a
    // recursive-descent parser, where every branch yields one node kind and any branch can fail.
    private static bool IsAssignable(CufetType target, CufetType source)
    {
        if (target == source) return true;
        // A term is filled with plain text — the mark says how it goes in, not what it is.
        if (target is TermType) return source is TextType;
        if (target is VoidableType v)
            return IsAssignable(v.Inner, source) || source is VoidType;
        if (target is FailureType f)
            return IsAssignable(f.Inner, source) || source is FailureMarkerType;
        if (target is UnionType ut)
        {
            if (ut.Cases == null) return true; // open union accepts anything
            // source is one of the union cases (or assignable to a case)
            if (ut.Cases.Any(c => IsAssignable(c, source))) return true;
            // source is a union whose cases are all in the target union
            if (source is UnionType us)
                return us.Cases != null && us.Cases.All(c => ut.Cases.Any(tc => IsAssignable(tc, c)));
            // ⚠ A voidable is its type or `void`, so it fits a union with a void case that its type
            // fits. A `voidable (number or text)` was refused by `(number or text or void)`, every
            // value of it being one the union holds (found 2026-11-28, fixed 2026-11-30).
            if (source is VoidableType sv)
                return ut.Cases.Any(c => c is VoidType) && IsAssignable(ut, sv.Inner);
            return false;
        }
        return false;
    }

    // "X when C, otherwise Y" → X's type when both arms agree, the UNION of the two when they
    // do not.
    //
    // ★ A union rather than an error, because the language already infers one from mixed
    // elements — `a catalog with (1, "two")` is a union nobody declared. Refusing here would
    // make the conditional narrower than the collection literal sitting next to it, and would
    // reopen the hole this feature exists to close: a `permanently` binding could only be
    // conditionally initialized when the two arms happened to have the same type.
    //
    // Strictness is still available where it is wanted, through the annotation the language
    // already has: `Define the number fee as 0 when member is true, otherwise 25.` makes a
    // mismatched arm an error at the definition rather than at the first use.
    private CufetType? InferConditional(ConditionalExpression ce)
    {
        CheckCondition(ce.Condition, ce.Line, ce.Column);

        var valueType = InferType(ce.Value);
        var altType   = InferType(ce.Alternative);

        // An arm whose type is unknown tells us nothing; take the one that does.
        if (valueType is null) return altType;
        if (altType   is null) return valueType;
        return Joined(valueType, altType);
    }

    /// <summary>The narrowest type both may be stored as: the wider one, or a union of the two.</summary>
    private CufetType Joined(CufetType valueType, CufetType altType)
    {
        // Already compatible in one direction — no union needed, and the wider one wins so a
        // narrow arm widening into a declared union stays that union.
        if (IsAssignable(valueType, altType)) return valueType;
        if (IsAssignable(altType, valueType)) return altType;

        // Genuinely different: flatten both sides so `(a or b) when c, otherwise d` is a
        // three-case union rather than a union holding a union.
        var cases = new List<CufetType>();
        foreach (var t in new[] { valueType, altType })
            if (t is UnionType { Cases: not null } u) cases.AddRange(u.Cases);
            else cases.Add(t);
        // ★ One type and `void` is a voidable of it — what `(number or void)` means written as a type,
        // where the parser makes the same fold. As a union with a void case, `but void is` on it was
        // refused as "can never be void", and the voidable it spells was refused as a different type.
        var present = cases.Where(c => c is not VoidType).ToList();
        if (present.Count == 1 && present.Count < cases.Count) return new VoidableType(present[0]);
        return new UnionType(cases);
    }

    // "X but void is Y" → plain T.
    // Checks that X is voidable T and Y is assignable to T; returns T.
    private CufetType? InferButVoidDefault(ButVoidDefault bvd)
    {
        var leftType    = InferType(bvd.Voidable);
        var defaultType = InferType(bvd.Default);

        if (leftType is VoidableType v)
        {
            var inner = v.Inner;
            if (defaultType != null && !IsAssignable(inner, defaultType))
                throw TypeError(
                    $"the default value is a {FormatType(defaultType)}, but the voidable holds {FormatTypePlural(inner)}",
                    null, bvd.Line, bvd.Column,
                    $"use a {FormatType(defaultType)} as the default for a voidable {FormatType(inner)}",
                    $"The default after 'but void is' must be a {FormatType(inner)}.");
            return inner;
        }
        if (leftType is VoidType)
            return defaultType; // always-void: result is always the default
        if (leftType != null)
            throw TypeError(
                $"'{FormatType(leftType)}' can never be void",
                null, bvd.Line, bvd.Column,
                $"use 'but void is' on a {FormatType(leftType)} value",
                "Only voidable values can be void. 'but void is' is only needed for voidable values.");
        return null;
    }

    // Infer type of a union type-test — always yields fact.
    private CufetType InferIsTypeCheck(IsTypeCheck tc)
    {
        // ISA.2: record the target's static type (as known HERE, so flow-narrowing is reflected —
        // the same view the compiler's TypeOf has) so the interpreter can answer type-directed.
        tc.StaticTargetType = InferType(tc.Target);
        CheckTestedType(tc.Type, tc.Line, tc.Column);
        return CufetType.Fact;
    }

    // Try to extract narrowing info from an IsTypeCheck condition.
    private static bool TryGetTypeCheckNarrowing(
        IExpression condition, out string? varName, out CufetType? type, out bool negated)
    {
        varName = null; type = null; negated = false;
        if (condition is not IsTypeCheck tc) return false;
        if (tc.Target is not VariableReference vr) return false;
        varName = vr.Name;
        type    = tc.Type;
        negated = tc.Negated;
        return true;
    }

    /// <summary>
    /// `x is a A or x is a B or …` — every operand a POSITIVE type test on the SAME variable.
    /// </summary>
    /// <remarks>
    /// ★ This is what a grouped judgment arm means, said as a condition. It is the only way to
    /// state "one of these, but not the others", which is why a residue could not be carried across
    /// a resumption until it existed: a single test names one case and elimination names all but
    /// one, and a group is neither.
    ///
    /// ⚠ A mixed disjunction (`x is a A or y is a B`, or one negated operand) narrows NOTHING and
    /// must return false rather than a partial answer — reaching the arm would not imply any of it.
    /// </remarks>
    private static bool TryGetDisjunctionNarrowing(
        IExpression condition, out string? varName, out List<CufetType>? types)
    {
        varName = null; types = null;
        if (condition is not BinaryExpression { Op: TokenType.Or }) return false;

        string? name = null;
        var collected = new List<CufetType>();

        bool Walk(IExpression e)
        {
            if (e is BinaryExpression { Op: TokenType.Or } both)
                return Walk(both.Left) && Walk(both.Right);
            if (e is not IsTypeCheck { Negated: false, Target: VariableReference vr } tc) return false;
            if (name == null) name = vr.Name;
            else if (name != vr.Name) return false;
            collected.Add(tc.Type);
            return true;
        }

        if (!Walk(condition) || name == null || collected.Count < 2) return false;
        varName = name; types = collected;
        return true;
    }

    /// <summary>
    /// What a value held as <paramref name="held"/> is known to be once it has passed `is a <paramref name="tested"/>`:
    /// the part of what it was that the test lets through. A narrowing never makes a type wider.
    /// </summary>
    /// <remarks>
    /// `If n is a (number or text):` on a plain number used to narrow `n` to the whole list, so
    /// `n + 1` inside was refused. A test nothing held can pass narrows to the tested type, as it
    /// always did: that branch never runs.
    /// </remarks>
    private static CufetType Meet(CufetType? held, CufetType tested)
    {
        if (held is null or InterfaceType || tested is VoidType) return tested;
        if (held is UnionType { Cases: null }) return tested;   // an open union could be anything
        IReadOnlyList<CufetType> listed = tested is UnionType { Cases: { } tc } ? tc : [tested];
        bool Passes(CufetType one) => listed.Any(t => Interpreter.StaticMatch(one, t));

        var cases = held switch
        {
            UnionType { Cases: { } hc } => hc.ToList(),
            VoidableType hv             => [hv.Inner, CufetType.Void],
            _                           => [held],
        };
        bool voidPasses = listed.Any(t => t is VoidType or VoidableType);
        var kept = cases.Where(c => c is VoidType ? voidPasses : Passes(c)).ToList();
        if (kept.Count == 0) return tested;
        if (kept.Count == cases.Count) return held;
        if (kept.Count == 1) return kept[0];
        if (kept.Count == 2 && kept.Any(c => c is VoidType))
            return new VoidableType(kept.First(c => c is not VoidType));
        return new UnionType(kept);
    }

    // Remove `removedType` from `unionType`, returning the narrowed remaining type.
    // Open union or non-union input → returned unchanged. Single remaining case → unwrapped.
    private static CufetType? RemoveFromUnion(CufetType? unionType, CufetType removedType)
    {
        if (unionType is not UnionType { Cases: { } cases }) return unionType;
        // ⚠ A tested UNION removes each of its cases: `is not a (number or text)` leaves the rest.
        // It removed nothing — no case equals the whole list — so the `Otherwise` of `is a (A or B)`
        // and the arm of `is not a (A or B)` were never narrowed (found 2026-11-28, fixed 2026-11-30).
        IReadOnlyList<CufetType> removed = removedType is UnionType { Cases: { } listed } ? listed : [removedType];
        // Equals, not `!=`. CufetType subclasses override Equals but not the operator, so `!=`
        // is reference equality — which happened to work for the cached primitive instances and
        // silently failed for any type constructed fresh by the parser.
        var remaining = cases.Where(c => !removed.Any(r => c.Equals(r))).ToList();
        if (remaining.Count == 0) return null;
        if (remaining.Count == 1) return remaining[0];
        // (T or void) normalizes to VoidableType(T)
        if (remaining.Count == 2 && remaining.Any(c => c is VoidType))
            return new VoidableType(remaining.First(c => c is not VoidType));
        return new UnionType(remaining);
    }

    // Returns the variable name and its narrowed inner type when the condition is "X is not void"
    // and X is currently typed as voidable T in _env. Returns false otherwise.
    private bool TryGetNotVoidNarrowing(
        IExpression condition, out string? varName, out CufetType? narrowedTo)
    {
        varName    = null;
        narrowedTo = null;
        if (condition is not BinaryExpression { Op: TokenType.NotEqual, Right: VoidLiteral } bin)
            return false;
        if (bin.Left is not VariableReference vr) return false;
        if (!TryLookup(vr.Name, out var info)) return false;
        if (info.Type is not VoidableType vt) return false;
        varName    = vr.Name;
        narrowedTo = vt.Inner;
        return true;
    }

    // Scans a statement list for definite return paths.
    // Returns true only when every execution path through stmts ends at a return.
    private static bool DefinitelyReturns(IReadOnlyList<IStatement> stmts)
    {
        foreach (var stmt in stmts)
        {
            if (stmt is ReturnStatement) return true;
            if (stmt is IfStatement ifStmt && ifStmt.ElseBody != null)
            {
                bool allArmsReturn = ifStmt.Arms.All(a => DefinitelyReturns(a.Body));
                if (allArmsReturn && DefinitelyReturns(ifStmt.ElseBody)) return true;
            }
            // Pull...Done scopes are transparent: if the Pull body definitely returns, so does the Pull.
            // A Judge that reaches the checker has already been proved total — either it covers a
            // closed union exhaustively or it carries an Otherwise. So if every arm returns, the
            // whole judgment returns, and there is no fall-off-the-end path to worry about.
            if (stmt is JudgeStatement judge
                && judge.Arms.All(a => DefinitelyReturns(a.Body))
                && (judge.OtherwiseBody == null || DefinitelyReturns(judge.OtherwiseBody)))
                return true;
            // ★★ A Try returns when its BODY returns and every handler it HAS returns — the same
            // shape as the If arm above, arms plus else. Without this the checker refused a
            // function whose every path plainly returns, and said it "can reach its end without
            // returning one", which was not true of the program in front of it.
            //
            // ★ The null checks are for a Try with only ONE of the two handlers, which is ordinary
            // — a Try with NEITHER is already refused elsewhere ("a 'Try' block must have at least
            // one handler"), so that case cannot reach here. An absent handler catches nothing, so
            // the fault travels outward and never falls through to the statement after the Try.
            //
            // ⚠ A handler that SUPPRESSES without returning correctly fails this test, because
            // suppressing is exactly the case where control does continue past the Try.
            if (stmt is TryStatement tryStmt
                && DefinitelyReturns(tryStmt.Body)
                && (tryStmt.FailureHandler   == null || DefinitelyReturns(tryStmt.FailureHandler))
                && (tryStmt.ExceptionHandler == null || DefinitelyReturns(tryStmt.ExceptionHandler)))
                return true;
            if (stmt is PullStatement ps && DefinitelyReturns(ps.Body)) return true;
            if (stmt is PullRabbitStatement prs && DefinitelyReturns(prs.Body)) return true;
            // Loops are not counted: while/for-each may execute zero times,
            // repeat-until exits after one iteration without requiring a return.
        }
        return false;
    }

    // Checks a linear block of statements, applying "guard narrowing" between them:
    // after an exiting guard — a single-arm `If <cond>, return …` with no else whose body
    // definitely returns — the statements that follow run only when <cond> was false, so the
    // fall-through path can narrow by the negation of <cond>. This makes the natural idiom
    //   `If x is void, return a failure …`  … then use x as non-void
    // type-check without an explicit `is not void` nesting. Narrowings established here are
    // undone at the end of the block so they never leak to sibling blocks (which would be
    // unsound: a guard inside one If-arm says nothing about the path where that arm was skipped).
    private void CheckBlock(IReadOnlyList<IStatement> body)
    {
        // The nested functions of this block not reached yet — so a cast of one says where it is.
        var below = body.Where(IsNestedFunction).Select(b => ((BindStatement)b).Name).ToHashSet();
        _boundBelow.Add(below);
        try { CheckBlockStatements(body, below); }
        finally { _boundBelow.RemoveAt(_boundBelow.Count - 1); }
    }

    /// <summary>The nested functions each enclosing block binds further down — see CheckBlock.</summary>
    private readonly List<HashSet<string>> _boundBelow = [];

    private void CheckBlockStatements(IReadOnlyList<IStatement> body, HashSet<string> below)
    {
        var guardNarrowed = new List<(int Variable, CufetType? Before)>();
        int givenBefore = _given.Count;
        for (int at = 0; at < body.Count; at++)
        {
            var s = body[at];
            // ★ Nested functions written together, with no statement between them, see one another,
            // as top-level functions do: the first of a group registers the whole group. Nothing can
            // run between them, so nothing any of them captures is missing when one is called. A
            // statement between two ends the group — the later one may capture what it defines.
            if (IsNestedFunction(s) && (at == 0 || !IsNestedFunction(body[at - 1])))
                for (int next = at; next < body.Count && IsNestedFunction(body[next]); next++)
                {
                    RegisterNestedFunction((BindStatement)body[next]);
                    below.Remove(((BindStatement)body[next]).Name);
                }
            // ⚠⚠ BY NAME, NOT BY REFERENCE, and that is the whole of what makes it survive. The
            // obvious test is `_preludeStatements.Contains(s)` — and it is right exactly once:
            // `Check` RE-ENTERS itself on a fresh TypeChecker to splice in filled-in templates, and
            // that child's `WithPrelude` returns early, so its `_preludeStatements` is EMPTY. The
            // flag then never fired on any program using a generic, and the leak came straight back
            // in every template test while the targeted ones stayed green. `OwningBook` reads the
            // rename MakePrivate put into the AST, which no pass can lose.
            //
            // ⚠ SET TRUE, NEVER FALSE. The self-pull is nested inside a Bind BODY, so the recursive
            // CheckBlock for that body meets statements that own no book — recomputing the flag
            // would clear it at exactly the depth it is needed. Save and restore is what nests.
            bool wasInPrelude = _inPrelude;
            if (OwningBook(s) is not null) _inPrelude = true;
            CheckStatement(s);
            _inPrelude = wasInPrelude;
            if (s is IfStatement { Arms.Count: 1, ElseBody: null } guard
                && (DefinitelyReturns(guard.Arms[0].Body) || LeavesTheBlock(guard.Arms[0].Body)))
            {
                var narrowings = new List<(string Name, CufetType Type)>();
                CollectGuardNarrowings(guard.Arms[0].Condition, narrowings);
                foreach (var (name, ty) in narrowings)
                {
                    guardNarrowed.Add((VariableOf(name), NarrowedNow(name)));
                    PutNarrowing(VariableOf(name), ty);
                }
            }
        }
        Unnarrow(guardNarrowed);
        // What was put back was proved before this block, which may have given the name a new value.
        if (guardNarrowed.Count > 0) EndNarrowingsGivenSince(givenBefore);
    }

    /// <summary>A function bound inside a body — not a method, a constructor or a template.</summary>
    private bool IsNestedFunction(IStatement statement) =>
        statement is BindStatement { UntoType: null, ConstructsTypeName: null } bind
        && !(_genericFunctions.TryGetValue(bind.Name, out var held) && ReferenceEquals(held.Bind, bind));

    /// <summary>Puts a nested function's name in the current scope, unless it is there already.</summary>
    private void RegisterNestedFunction(BindStatement bind)
    {
        if (Scope.ContainsKey(bind.Name)) return;
        var paramTypes = bind.Parameters.Select(p => p.Type).ToList();
        // A NESTED function buries on exactly the same terms as a top-level one — see
        // Pass1Hoist, which does this for free functions. Registering it only there left
        // an inner generator unrecognized, so its missing terminal `Return` was reported
        // as an error in a function that was never going to return.
        if (BuriesValues(bind)) _buryingFunctions.Add(bind.Name);
        var registered = new FunctionType(paramTypes,
                _buryingFunctions.Contains(bind.Name) && bind.ReturnType != null
                    ? new StashType(bind.ReturnType)
                    : bind.ReturnType)
            { ParameterNames = bind.Parameters.Select(p => p.Name).ToList() };
        // ⚠ A function written inside a pull's block is hoisted for the whole program AND
        // registered here, in the block's own scope, so it has two types: one seen from inside the
        // block, one from every other file. What its body stores has to be one record for both, or
        // a cast from outside the block reads an empty one and nothing is judged. MEASURED on the
        // checker written in Cufet, whose every file is such a block: `checked` stored into its
        // parameter, and its caller in another file was told it stored nothing.
        if (TryLookup(bind.Name, out var hoisted) && hoisted!.Type is FunctionType sameFunction
            && hoisted.EstablishingLine == bind.Line)
            registered.Stores = sameFunction.Stores;
        // Bound inside another body, it may hand back what it captured (O2).
        if (_inFunction) _innerFunctions.Add($"{bind.Name}@{bind.Line}");
        Scope[bind.Name] = new TypeInfo(registered, new VariableReference(bind.Name, 0, 0), bind.Line);
    }

    /// <summary>Does this guard body leave the rest of the block behind, without returning?</summary>
    /// <remarks>
    /// ★★ The narrowing's reason is "the statements after the guard run only when its condition
    /// was false" — and `Stop.`, `Skip.` and `Exit` make that as true as `return` does. Only
    /// `return` was counted, so REFERENCE's own input loop — `If line is void, stop.` — left `line`
    /// voidable on the next line, and a hole there was refused with advice to check first, which the
    /// writer just had. Found by writing the tutorial's lesson on input. A top-level statement of
    /// the arm only: a `Stop.` nested in an inner loop leaves THAT loop, not this block.
    /// </remarks>
    private static bool LeavesTheBlock(IReadOnlyList<IStatement> body) =>
        body.Any(s => s is StopStatement or SkipStatement or ExitStatement);

    /// <summary>What an `and` proves where it holds: each side's own narrowing, every side true.</summary>
    /// <remarks>
    /// ★ A side narrows as it would standing alone in an arm — `x is not void`, `x is a T`, `x is not
    /// a T`, a group of tests on one name. ⚠ A name two sides narrow is left as it is: each side's
    /// narrowing is worked out from the name's declared type, so neither alone is what both prove.
    /// </remarks>
    private List<(string Name, CufetType Type)> ConjunctNarrowings(IExpression condition)
    {
        var found = new List<(string Name, CufetType Type)>();
        void Collect(IExpression side)
        {
            if (side is BinaryExpression { Op: TokenType.And } both)
            {
                Collect(both.Left);
                Collect(both.Right);
                return;
            }
            if (TryGetNotVoidNarrowing(side, out var present, out var inner))
                found.Add((present!, inner!));
            else if (TryGetTypeCheckNarrowing(side, out var tested, out var testedType, out bool negated))
            {
                if (!negated) found.Add((tested!, testedType!));
                else if (TryLookup(tested!, out var info) && RemoveFromUnion(info.Type, testedType!) is { } rest)
                    found.Add((tested!, rest));
            }
            else if (TryGetDisjunctionNarrowing(side, out var grouped, out var groupTypes))
                found.Add((grouped!, new UnionType(groupTypes!)));
        }
        Collect(condition);
        return found.Where(one => found.Count(other => other.Name == one.Name) == 1).ToList();
    }

    /// <summary>Holds each narrowing, handing back what each name held before.</summary>
    private List<(int Variable, CufetType? Before)> Narrow(List<(string Name, CufetType Type)> narrowings)
    {
        var saved = new List<(int Variable, CufetType? Before)>();
        foreach (var (name, type) in narrowings)
        {
            saved.Add((VariableOf(name), NarrowedNow(name)));
            PutNarrowing(VariableOf(name), Meet(HeldNow(name), type));
        }
        return saved;
    }

    /// <summary>What a narrowing starts from: the name's DECLARED type, as every narrowing here does —
    /// not what an enclosing test already narrowed it to. The Cufet checker reads it the same way.</summary>
    private CufetType? HeldNow(string name) => TryLookup(name, out var info) ? info.Type : null;

    /// <summary>Puts back what <see cref="Narrow"/> took, last first.</summary>
    private void Unnarrow(List<(int Variable, CufetType? Before)> saved)
    {
        for (int i = saved.Count - 1; i >= 0; i--) PutNarrowing(saved[i].Variable, saved[i].Before);
    }

    // Collects the narrowings implied by the NEGATION of a guard condition — what holds on the
    // fall-through path once an exiting guard on `condition` has been passed.
    //   `x is void`            → x is non-void        → narrow x to its inner type
    //   `x is a T`             → x is not a T          → remove T from x's union
    //   `A or B`  (¬ = ¬A ∧ ¬B) → both sides' negations hold → collect from each
    // `and` is deliberately not recursed: ¬(A ∧ B) = ¬A ∨ ¬B narrows neither side.
    private void CollectGuardNarrowings(IExpression condition, List<(string, CufetType)> into)
    {
        if (condition is BinaryExpression { Op: TokenType.Or } orExpr)
        {
            CollectGuardNarrowings(orExpr.Left, into);
            CollectGuardNarrowings(orExpr.Right, into);
            return;
        }
        if (condition is BinaryExpression { Op: TokenType.Equal, Right: VoidLiteral, Left: VariableReference vr }
            && TryLookup(vr.Name, out var info) && info!.Type is VoidableType vt)
        {
            into.Add((vr.Name, vt.Inner));
            return;
        }
        if (TryGetTypeCheckNarrowing(condition, out var tcVar, out var tcType, out bool tcNeg) && !tcNeg
            && TryLookup(tcVar!, out var tinfo))
        {
            var remaining = RemoveFromUnion(tinfo!.Type, tcType!);
            if (remaining != null) into.Add((tcVar!, remaining));
        }
    }

    // The one shape every type error takes: what the code says, what was already established,
    // what this line tried to do, and what to write instead. The position travels on the
    // exception rather than only in the prose, so an editor gets it without reading English.
    // internal, not private: CiteExpansion refuses in the same voice, and one voice is the point.
    // The alternative was a second error shape for the one pass that runs before the checker does.
    /// ★ `channel`, `delivery` and `entry` are contextual words: each means something only in its
    /// phrase — `a channel of <type>`, `the delivery from <channel>`, `the entry for <key> in <map>`.
    /// Without the rest of it, the word reads as a name, and "'channel' isn't defined … Define it
    /// first" sent the writer off to make a variable. Found 2026-12-04 for `channel`, writing
    /// docs/reference/channel.md; the other two 2026-12-08. Asked only once the word is known to be
    /// undefined, so a program's own variable of that name is untouched.
    private static TypeException? WordWithoutItsPhrase(VariableReference vr) => vr.Name switch
    {
        "channel" => TypeError("a channel needs the type it carries",
            "A channel is written 'a channel of <type>', and the type says what may be sent through it",
            vr.Line, vr.Column,
            "make a channel without its type",
            "Write 'a channel of number', or of whatever it will carry."),
        "delivery" => TypeError("a delivery needs the channel it comes from",
            "A delivery is written 'the delivery from <channel>', and is the next value sent through that channel",
            vr.Line, vr.Column,
            "take a delivery without its channel",
            "Write 'the delivery from orders', naming the channel."),
        "the failure" => TypeError("there is no failure here to speak of",
            "'the failure' means the one that was just caught, so it is known only inside 'In case of failure:'",
            vr.Line, vr.Column,
            "use 'the failure' where none has been caught",
            "Put this line inside 'In case of failure:', under the 'Try to:' that catches it. "
          + "To make a failure, say what went wrong: 'Return a failure \"…\".'"),
        "the exception" => TypeError("there is no exception here to speak of",
            "'the exception' means the one that was just caught, so it is known only inside 'In case of exception:'",
            vr.Line, vr.Column,
            "use 'the exception' where none has been caught",
            "Put this line inside 'In case of exception:', under the 'Try to:' that catches it."),
        "entry" => TypeError("an entry needs a key and a map",
            "An entry is written 'the entry for <key> in <map>', and is what the map holds for that key",
            vr.Line, vr.Column,
            "read an entry without its key and map",
            "Write 'the entry for name in ages', naming the key and the map."),
        _ => null,
    };

    internal static TypeException TypeError(
        string context,
        string? established,
        int violationLine,
        int violationColumn,
        string action,
        string fix)
    {
        var est = established != null ? $"\n{established}." : "";
        return new TypeException(
            ShowWrittenNames(SourceMap.Rewrite($"That doesn't work: {context}.{est}\nHere on line {SourceMap.Display(violationLine)}, you're trying to {action}.\n\n{fix}")),
            violationLine,
            violationColumn);
    }

    /// <summary>A message with every synthesized name put back to the name its author wrote.</summary>
    /// <remarks>
    /// ★★ One funnel, for the reason <see cref="SourceMap.Rewrite"/> gives: some 170 refusals put a
    /// type's name into prose, and FormatType alone went through DisplayName — so `field 'high' of
    /// 'span in spans' must be a number` named a type nobody can write. MEASURED 2026-10-02, four
    /// refusals in twelve probes of one carried type.
    /// ⚠ Only names this checker MADE are touched. Each has a space in it, so a written name cannot
    /// be one, and ordinary prose — "in the literal" — is never matched by a pattern.
    /// </remarks>
    private static string ShowWrittenNames(string message)
    {
        if (CheckingNow.Value is not { } checker) return message;
        foreach (var name in checker.SynthesizedNames())
            message = message.Replace(name, ModuleTypeLifting.DisplayName(name), StringComparison.Ordinal);
        return message;
    }

    /// <summary>
    /// A voidable value used where only one that is THERE will do — one refusal for every site.
    /// </summary>
    /// <remarks>
    /// ⚠⚠ Five places refused this, each in its own words, and none said "void". Arithmetic told a
    /// writer who believed `carrots` WAS a number that "arithmetic requires numbers on both sides";
    /// joining advised `converted to text`, which then refused as well — the fix led to a second
    /// refusal. Found by trying to write lesson 2 of the tutorial, which is about exactly this.
    /// ★ Called only where stripping the void would make the line valid, so a real type mismatch
    /// keeps its own message. `example` is the line or phrase written the way that works; the
    /// `If` check is offered only for a plain name, because narrowing reaches variables alone.
    /// </remarks>
    private static TypeException VoidableMisuse(
        IExpression expr, string needs, string action, string example, int line, int col,
        string? note = null)
    {
        string said = FormatExpr(expr);
        string check = expr is VariableReference
            ? $"\nOr check first, with 'If {said} is not void:'."
            : "";
        return TypeError(
            $"'{said}' might be void, and {needs}",
            null, line, col, action,
            $"Say what to use when it is void: {example}."
          + (note is null ? "" : $"\n{note}")
          + check);
    }

    /// <summary>
    /// When a UNION is what stopped an operation one of its cases would allow, the fix line that
    /// says how to find out which case it holds. Null otherwise, and the refusal keeps its own.
    /// </summary>
    /// <remarks>
    /// ★ REFERENCE promised this — "a static type error that names the expected narrowing form" —
    /// and the refusal never did: `x + 1` on a `(number or text)` said only that arithmetic needs
    /// numbers, which the writer knew. The `If` is offered for a plain name alone, because
    /// narrowing reaches variables alone; anything else is pointed at `Judge`, which names it.
    /// An OPEN union is left alone: it could be anything, so there is no case to name.
    /// </remarks>
    private static string? UnionNarrowingFix(IExpression expr, CufetType? type, CufetType wanted)
    {
        if (type is not UnionType { Cases: { } cases } || !cases.Any(c => c.Equals(wanted))) return null;
        string union = FormatType(type);
        string needed = FormatType(wanted);
        return expr is VariableReference { Name: var name }
            ? $"'{name}' could be any of {union}. Check which it is first: 'If {name} is a {needed}:'."
            : $"This value could be any of {union}. Check which it is first: 'Judge …, where it is:' with an arm for 'A {needed}'.";
    }

    /// <summary>The union-narrowing fix for whichever side of a pair needs it, the left first.</summary>
    /// <remarks>
    /// Only when BOTH sides could be the wanted type — a union that has it, or the type itself — so
    /// narrowing would really make the line valid. `(number or text) + "a"` stays a plain mismatch.
    /// </remarks>
    private static string? UnionNarrowingFix(IExpression left, CufetType l, IExpression right, CufetType r, CufetType wanted)
    {
        bool Could(CufetType t) => t.Equals(wanted) || t is UnionType { Cases: { } cs } && cs.Any(c => c.Equals(wanted));
        if (!Could(l) || !Could(r)) return null;
        return UnionNarrowingFix(left, l, wanted) ?? UnionNarrowingFix(right, r, wanted);
    }

    /// <summary>`<expr> but void is <a default>` — the defaulted form an example is built from.</summary>
    private static string Defaulted(IExpression expr, CufetType inner) =>
        $"{FormatExpr(expr)} but void is " + (inner switch
        {
            NumberType => "0",
            TextType   => "\"\"",
            FactType   => "false",
            _          => $"<a {FormatType(inner)}>",
        });

    // internal, not private: GenericInstantiation names a filling with it, and one renderer is the
    // point — an instantiated type's name is what an error message shows.
    internal static string FormatType(CufetType type) => type switch
    {
        NumberType                           => "number",
        BitsType                             => "bits",
        TextType                             => "text",
        FactType                             => "fact",
        VoidType                             => "void",
        VoidableType { Inner: var inner }    => $"voidable {FormatType(inner)}",
        SeriesType { ElementType: var elem } => $"series of {FormatTypePlural(elem)}",
        StashType { ElementType: var held }  => $"stash of {FormatTypePlural(held)}",
        AxiomType at                         => FormatAxiomType(at),
        TermType                             => "term",
        FunctionType ft                      => FormatFunctionType(ft),
        RecordType rt                        => FormatRecordType(rt),
        ObjectType ot                        => ModuleTypeLifting.DisplayName(ot.Name),
        InterfaceType it                     => it.Name,
        ReadableStreamType { ElementType: var elem } => $"readable stream of {FormatTypePlural(elem)}",
        WritableStreamType { ElementType: var elem } => $"writable stream of {FormatTypePlural(elem)}",
        RabbitType                           => "rabbit",
        AddressType                          => "address",
        MapType mt                           => $"map from {FormatType(mt.KeyType)} to {FormatType(mt.ValueType)}",
        SetType st                           => $"set of {FormatType(st.ElementType)}",
        MappingType                          => "mapping",
        FailureMarkerType                    => "failure",
        FailureType { Inner: var inner }     => $"{FormatType(inner)} or failure",
        ExceptionMarkerType                  => "exception",
        BookType bt                          => $"book '{bt.Name}'",
        MatrixType                           => "matrix",
        ChaseType                            => "chase",
        ChannelType ct                       => $"channel of {FormatType(ct.ElementType)}",
        TaskHandleType tht                   => tht.ResultType != null ? $"task (result: {FormatType(tht.ResultType)})" : "void task",
        UnionType { Cases: null }            => "open union",
        UnionType { Cases: var cs }          => $"({string.Join(" or ", cs!.Select(FormatType))})",
        _                                    => "<unknown>",
    };

    private static string FormatRecordType(RecordType rt)
    {
        var parts = new List<string>();
        foreach (var t in rt.PositionalTypes)         parts.Add(FormatType(t));
        foreach (var (name, t) in rt.NamedFields)     parts.Add($"{name}: {FormatType(t)}");
        return parts.Count == 0 ? "record ()" : $"record ({string.Join(", ", parts)})";
    }

    /// <summary>An axiom type in the spelling it is written in — result and parameters both.</summary>
    /// <remarks>
    /// ⚠ Both halves, always. Printing the result but not the parameters is how a message comes out
    /// as "declared as c-language number axiom, but the value is a c-language number axiom" — two
    /// genuinely different types rendered identically, which says nothing and reads as a compiler
    /// bug rather than as the mismatch it is.
    /// </remarks>
    private static string FormatAxiomType(AxiomType a)
    {
        string head = a.ReturnType is { } gives
            ? $"{a.Language} {FormatType(gives)} axiom"
            : $"{a.Language} axiom";
        return a.ParameterTypes.Count == 0
            ? head
            : $"{head} given ({string.Join(", ", a.ParameterTypes.Select(FormatType))})";
    }

    private static string FormatFunctionType(FunctionType ft)
    {
        var ret = ft.ReturnType == null ? "void" : FormatType(ft.ReturnType);
        if (ft.ParameterTypes.Count == 0)
            return $"{ret} function";
        var paramTypes = string.Join(", ", ft.ParameterTypes.Select(FormatType));
        return $"{ret} function given ({paramTypes})";
    }

    private static string FormatTypePlural(CufetType type) => type switch
    {
        NumberType                           => "numbers",
        BitsType                             => "bits",   // already plural
        TextType                             => "text",
        FactType                             => "facts",
        VoidType                             => "void values",
        VoidableType { Inner: var inner }    => $"voidable {FormatTypePlural(inner)}",
        SeriesType { ElementType: var elem } => $"series of {FormatTypePlural(elem)}",
        StashType { ElementType: var held }  => $"stashes of {FormatTypePlural(held)}",
        FunctionType                         => "functions",
        RecordType rt                        => FormatRecordType(rt),
        ObjectType ot                        => $"{ModuleTypeLifting.DisplayName(ot.Name)} objects",
        InterfaceType it                     => $"{it.Name} values",
        ReadableStreamType { ElementType: var elem } => $"readable streams of {FormatTypePlural(elem)}",
        WritableStreamType { ElementType: var elem } => $"writable streams of {FormatTypePlural(elem)}",
        RabbitType                           => "rabbits",
        MapType mt                           => $"maps from {FormatType(mt.KeyType)} to {FormatType(mt.ValueType)}",
        SetType st                           => $"sets of {FormatType(st.ElementType)}",
        MappingType                          => "mappings",
        FailureMarkerType                    => "failures",
        FailureType { Inner: var inner }     => $"{FormatTypePlural(inner)} or failures",
        ExceptionMarkerType                  => "exceptions",
        BookType bt                          => $"book '{bt.Name}' values",
        MatrixType                           => "matrices",
        ChaseType                            => "chases",
        AddressType                          => "addresses",
        ChannelType ct                       => $"channels of {FormatTypePlural(ct.ElementType)}",
        TaskHandleType tht                   => tht.ResultType != null ? $"task handles (result: {FormatTypePlural(tht.ResultType)})" : "void task handles",
        UnionType { Cases: null }            => "open union values",
        UnionType { Cases: var cs }          => $"({string.Join(" or ", cs!.Select(FormatType))}) values",
        _                                    => "<unknown>",
    };

    private static string FormatExpr(IExpression expr) => expr switch
    {
        // Invariant here too: this quotes the literal back to the writer inside a refusal, and a
        // message that echoes `1,5` at someone who typed `1.5` is a message about the wrong thing.
        NumberLiteral    { Value: var v } => v.ToString(CultureInfo.InvariantCulture),
        StringLiteral    { Value: var v } => $"\"{v}\"",
        // Rebuilt from the parts rather than kept as source text, so it echoes back in the same
        // base and width the author wrote — quoting "0xFF" at them is only useful if it looks
        // like what they typed.
        BitsLiteral      b                => FormatBitsLiteral(b),
        VariableReference { Name: var n } => n,
        PossessiveAccess pa               => $"{FormatExpr(pa.Target)}'s {pa.Member}",
        // ★ The places a VOIDABLE comes from, so a refusal about one can quote what was written.
        // Without them the void refusal said "'<expression>' might be void" of the commonest case
        // there is — a map asked for a key it does not have.
        VoidLiteral                       => "void",
        MapLookup ml                      => $"the entry for {FormatExpr(ml.Key)} in {FormatExpr(ml.Map)}",
        NumberConvert nc                  => $"{FormatExpr(nc.Value)} converted to number",
        TextFind tf                       => $"the position of {FormatExpr(tf.Substring)} in {FormatExpr(tf.Text)}",
        // A call. A bundled book's member is written `math's square-root of (x)`, and quoting it
        // back as `cast … on` would be a spelling the reader never used — so it is asked which.
        CastExpression { Function: PossessiveAccess { Target: VariableReference book } pa } call
            when BuiltinBooks.ContainsKey(book.Name)
                                          => $"{FormatExpr(pa)} of ({string.Join(", ", call.Args.Select(FormatExpr))})",
        CastExpression call               => $"cast {FormatExpr(call.Function)} on ({string.Join(", ", call.Args.Select(FormatExpr))})",
        _                                 => "<expression>",
    };

    internal static string FormatBitsLiteral(BitsLiteral b)
    {
        int perDigit = b.Base switch { 'x' => 4, 'o' => 3, _ => 1 };
        int declared = (b.Width + perDigit - 1) / perDigit;
        string digits = b.Base switch
        {
            'x' => b.Value.ToString("X"),
            'o' => Convert.ToString((long)b.Value, 8),
            _   => Convert.ToString((long)b.Value, 2),
        };
        return $"0{b.Base}{digits.PadLeft(declared, '0')}";
    }

    private static string FormatOp(TokenType op) => op switch
    {
        TokenType.Plus    => "+",
        TokenType.Minus   => "-",
        TokenType.Star    => "*",
        TokenType.Slash   => "/",
        TokenType.Percent => "%",
        TokenType.And     => "and",
        TokenType.Or      => "or",
        TokenType.Xor     => "xor",
        _                 => op.ToString().ToLower(),
    };
}
