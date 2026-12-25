using System.Reflection;
using Cufet.Interpreter;
using Xunit;
using AstProgram = Cufet.Interpreter.Program;

namespace Cufet.Interpreter.Tests;

/// <summary>What the whole-tree walks are told a node is made of.</summary>
public class AstShapeTests
{
    // Every kind of node the front end has: the records of the AST's own namespace.
    private static IEnumerable<Type> NodeKinds() =>
        typeof(AstProgram).Assembly.GetTypes().Where(t =>
            t.Namespace == typeof(AstProgram).Namespace && t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            && (typeof(IStatement).IsAssignableFrom(t) || typeof(IExpression).IsAssignableFrom(t)
                || t.Name is "ConditionArm" or "JudgeArm"));

    /// <summary>
    /// ★ A walk that is not told of a property never sees what is in it, and nothing fails: it only
    /// finds less. So each one left out has to be of a type nothing can be inside.
    /// </summary>
    [Fact]
    public void APropertyIsLeftOut_OnlyWhenNothingCanBeInsideIt()
    {
        var kinds = NodeKinds().ToList();
        Assert.True(kinds.Count > 90, $"only {kinds.Count} kinds of node were found");
        foreach (var kind in kinds)
        {
            var node  = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(kind);
            var parts = AstShape.PartsOf(node);
            foreach (var property in kind.GetProperties().Except(parts))
            {
                var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                Assert.True(type == typeof(string) || type == typeof(decimal) || type.IsPrimitive || type.IsEnum,
                    $"{kind.Name}.{property.Name} is a {type.Name}, and no walk would look inside it");
            }
            // In the order reflection gives them, which is the order the walks have always gone in.
            Assert.Equal(kind.GetProperties().Where(parts.Contains), parts);
        }
    }

    /// <summary>The checker's notes are carried by a rebuild; what the constructor sets is not copied back.</summary>
    [Fact]
    public void WhatIsWrittenAfterwards_IsNeverSomethingTheConstructorSets()
    {
        foreach (var kind in NodeKinds())
        {
            if (AstShape.ConstructionOf(kind) is not { } construction) continue;
            var given = construction.Constructor.GetParameters().Select(p => p.Name).ToHashSet();
            Assert.DoesNotContain(construction.WrittenAfterwards, p => given.Contains(p.Name));
            Assert.All(construction.WrittenAfterwards, p => Assert.True(p.SetMethod!.IsPublic));
        }
        var place = AstShape.ConstructionOf(typeof(IsTypeCheck))!.WrittenAfterwards;
        Assert.Contains(place, p => p.Name == nameof(IsTypeCheck.StaticTargetType));
    }
}
