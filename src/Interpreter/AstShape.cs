using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Reflection;

namespace Cufet.Interpreter;

/// <summary>What each kind of AST node is made of, looked up once per kind.</summary>
/// <remarks>
/// <para>
/// ★ The whole-tree walks ask a node's TYPE for its properties, so that no list of node kinds can go
/// stale (see <see cref="AstSearch"/>). The answer never changes while a program runs, and asking
/// reflection again for every node was most of the time a check took: every program is checked with
/// the bundled books in front of it, and a dozen passes walk them. MEASURED 2026-12-24 by sampling
/// `State "Hello!".`: 71% of the check was in the two walks, a third of all of it in
/// `Type.GetProperties` alone. In the browser that was seconds.
/// </para>
/// <para>
/// ⚠ Only the SHAPE is kept, never a value: what a node holds is read every time.
/// </para>
/// </remarks>
public static class AstShape
{
    private static readonly ConcurrentDictionary<Type, ImmutableArray<PropertyInfo>> Parts = new();
    private static readonly ConcurrentDictionary<Type, Construction?> Constructions = new();
    private static readonly ConcurrentDictionary<Type, Type?> Lists = new();

    /// <summary>
    /// The properties of a node that can hold something to walk, in the order reflection gives them.
    /// </summary>
    /// <remarks>
    /// ⚠ Left out by the property's own DECLARED type, and only where nothing can be inside: text, a
    /// number, a fact, an enum. Every walk returned from one of those at once, having read it. A
    /// property of any other type is always here, so a new kind of node needs nothing added.
    /// </remarks>
    public static ImmutableArray<PropertyInfo> PartsOf(object node) =>
        Parts.GetOrAdd(node.GetType(), static type => [.. type.GetProperties().Where(p => !IsLeaf(p.PropertyType))]);

    private static bool IsLeaf(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type == typeof(string) || type == typeof(decimal) || type.IsPrimitive || type.IsEnum;
    }

    /// <summary>The list a rebuilt sequence is made as, `List` of what it holds, or null when it says nothing of that.</summary>
    internal static Type? ListFor(Type sequence) =>
        Lists.GetOrAdd(sequence, static type => ElementTypeOf(type) is { } element ? typeof(List<>).MakeGenericType(element) : null);

    private static Type? ElementTypeOf(Type collection)
    {
        if (collection.IsArray) return collection.GetElementType();
        foreach (var contract in collection.GetInterfaces())
            if (contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                return contract.GetGenericArguments()[0];
        return null;
    }

    /// <summary>
    /// How a node is built: its fullest constructor, or null for a kind with no public one.
    /// </summary>
    internal static Construction? ConstructionOf(Type type) =>
        Constructions.GetOrAdd(type, static type =>
            type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).FirstOrDefault() is { } constructor
                ? new Construction(type, constructor)
                : null);

    /// <summary>A node kind's fullest constructor, and the properties that go with it.</summary>
    internal sealed class Construction
    {
        public ConstructorInfo Constructor { get; }

        /// <summary>The constructor's parameters by name, each with the property of the same name, if there is one.</summary>
        public ImmutableArray<(string Name, PropertyInfo? Property)> Parameters { get; }

        /// <summary>
        /// The properties the constructor does NOT set and anybody may: what the checker writes onto
        /// a node after it is made.
        /// </summary>
        public ImmutableArray<PropertyInfo> WrittenAfterwards { get; }

        public Construction(Type type, ConstructorInfo constructor)
        {
            Constructor = constructor;
            Parameters = [.. constructor.GetParameters().Select(p => (p.Name!, type.GetProperty(p.Name!)))];
            var set = Parameters.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
            WrittenAfterwards = [.. type.GetProperties().Where(p =>
                !set.Contains(p.Name) && p.SetMethod is { IsPublic: true } && p.GetIndexParameters().Length == 0)];
        }
    }
}
