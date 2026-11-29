namespace Cufet.Interpreter;

public sealed partial class TypeChecker
{
    // ── A task's name is only waited on ───────────────────────────────────
    // ⚠ PROVISIONAL — not a principle. A task's name is refused anywhere but `the awaited result
    // of <name>` because nothing has needed it to be more: on 2026-11-28 every one of the 155
    // programs in the repository that named a task used the name only there. The interpreter
    // printed a handle as `Cufet.Interpreter.Interpreter+TaskHandle`, compared two, kept one in a
    // series or under a second name; the compiler refused all of it. Refusing in both is the
    // smallest thing that gives one answer. If someone asks for handles as values, this is the
    // rule to lift — nothing else rests on it.
    private bool _awaitingTaskName;

    private TypeException TaskNameAsValue(VariableReference read) => TypeError(
        $"'{read.Name}' names a task, and a task's name is only used to wait for it",
        null, read.Line, read.Column,
        $"use '{read.Name}' as a value",
        $"Write 'the awaited result of {read.Name}' for what it gives back.");

    /// <summary>Whether a value of this type holds a function anywhere inside it.</summary>
    private bool ResultHoldsFunction(CufetType? type, HashSet<string> seen) => type switch
    {
        FunctionType => true,
        SeriesType s    => ResultHoldsFunction(s.ElementType, seen),
        SetType s       => ResultHoldsFunction(s.ElementType, seen),
        MapType m       => ResultHoldsFunction(m.KeyType, seen) || ResultHoldsFunction(m.ValueType, seen),
        VoidableType v  => ResultHoldsFunction(v.Inner, seen),
        FailureType f   => ResultHoldsFunction(f.Inner, seen),
        RecordType r    => r.PositionalTypes.Any(t => ResultHoldsFunction(t, seen))
                        || r.NamedFields.Any(f => ResultHoldsFunction(f.Type, seen)),
        UnionType { Cases: { } cases } => cases.Any(c => ResultHoldsFunction(c, seen)),
        ObjectType o    => seen.Add(o.Name) && _objectDefs.TryGetValue(o.Name, out var def)
                        && (def.PositionalTypes.Any(t => ResultHoldsFunction(t, seen))
                         || def.NamedFields.Any(f => ResultHoldsFunction(f.FieldType, seen))
                         || (def.EmbeddedTypeName is { } inner && ResultHoldsFunction(new ObjectType(inner, [], [], []), seen))),
        _ => false,
    };

    private CufetType? InferAwaitedResultExpression(AwaitedResultExpression are)
    {
        var wasAwaiting = _awaitingTaskName;
        _awaitingTaskName = are.Task is VariableReference;
        CufetType? handleType;
        try { handleType = InferType(are.Task); }
        finally { _awaitingTaskName = wasAwaiting; }

        if (handleType is not TaskHandleType tht)
        {
            if (handleType != null)
                throw TypeError(
                    "'the awaited result of' requires a task handle",
                    null, are.Line, are.Column,
                    $"await the result of a {FormatType(handleType)}",
                    "Use 'the awaited result of <name>' where <name> was declared with 'Have rabbit start a task as <name>:'.");
            return null; // unknown — let runtime catch it
        }

        if (tht.ResultType == null)
            throw TypeError(
                "this task has no return value — there is no result to await",
                null, are.Line, are.Column,
                "await the result of a task that never returns a value",
                "Add 'return <value>.' to the task body, or use 'Have rabbit start a task:' (no name) for fire-and-forget tasks.");

        // Inside a Try block, unwrap FailureType so the success type is usable.
        if (_inTryBlock && tht.ResultType is FailureType frt)
            return frt.Inner;

        // Strict-fallible rule: must handle the failure at the await site.
        if (tht.ResultType is FailureType && !_inFailureHandledContext)
            throw TypeError(
                "this task can fail — you must handle the failure at the await site",
                null, are.Line, are.Column,
                "use a fallible task's result without handling the failure",
                "Wrap with 'but on failure <default>', use a 'Try to:' block, or 'or pass the failure off'.");

        return tht.ResultType;
    }
}
