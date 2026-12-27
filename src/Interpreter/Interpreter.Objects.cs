using System.Runtime.CompilerServices;

namespace Cufet.Interpreter;

public sealed partial class Interpreter
{
    private void ExecutePossessiveSet(PossessiveSetStatement pss)
    {
        var target = EvaluateReceiver(pss.Target);
        if (target is not ObjectValue pssOv)
        {
            SetRecordField(target, pss.Member, pss.Value, pss.Line);   // `plan's row becomes 5`
            return;
        }

        // Route through setter if one exists and we're not already inside it (bypass).
        var setterDef = FindSetterInObjDefs(pssOv, pss.Member);
        if (setterDef != null && _inSetterFor != (pssOv.TypeName, pss.Member))
        {
            ExecuteSetterMethod(pssOv, setterDef, pss.Value, pss.Line);
            return;
        }

        var owner = FindOwnerForNamedField(pssOv, pss.Member);
        if (owner == null)
            throw new RuntimeException($"Object of type '{pssOv.TypeName}' has no field named '{pss.Member}' (line {pss.Line}).");
        var fi = owner.NamedFields.FindIndex(f => f.Name == pss.Member);
        // ⚠ Copied, as every other store is — `Define`, `becomes`, an item, a map entry. Without it
        // `The h's current becomes x.` left the field and `x` one object here, while compiled it
        // was a copy. Unseen while the checker refused every object-typed field write.
        owner.NamedFields[fi] = (pss.Member, BindCopy(Evaluate(pss.Value)));
    }

    /// <remarks>⚠ Never inlined: `Execute` calls it, and a fatter `Execute` frame runs the browser's stack
    /// out sooner.</remarks>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private void SetRecordField(object holder, string name, IExpression value, int line)
    {
        if (holder is not RecordValue record)
            throw new RuntimeException($"Expected a record for field assignment on line {line}.");
        var at = record.NamedFields.FindIndex(f => f.Name == name);
        if (at < 0)
            throw new RuntimeException($"This record has no field named '{name}' (line {line}).");
        record.NamedFields[at] = (name, BindCopy(Evaluate(value)));
    }

    // ── Getter / setter dispatch ──────────────────────────────────────────────

    // Walks the object's type hierarchy (embed chain) looking for a getter with the given name.
    private GetterDeclaration? FindGetterInObjDefs(ObjectValue ov, string name)
    {
        var current = ov;
        while (current != null)
        {
            if (_objectDefs.TryGetValue(current.TypeName, out var def))
            {
                var g = def.Getters.FirstOrDefault(g => g.Name == name);
                if (g != null) return g;
            }
            current = current.EmbeddedObject;
        }
        return null;
    }

    // Walks the object's type hierarchy (embed chain) looking for a setter with the given name.
    private SetterDeclaration? FindSetterInObjDefs(ObjectValue ov, string name)
    {
        var current = ov;
        while (current != null)
        {
            if (_objectDefs.TryGetValue(current.TypeName, out var def))
            {
                var s = def.Setters.FirstOrDefault(s => s.Name == name);
                if (s != null) return s;
            }
            current = current.EmbeddedObject;
        }
        return null;
    }

    // Runs a getter body with 'one' bound to the receiver; returns the computed value.
    private object ExecuteGetterMethod(ObjectValue receiver, GetterDeclaration getter, int line)
    {
        _callDepth++;
        // ★ The real limit, asked before descending. See OutOfStack.
        if (OutOfStack($"Getter '{getter.Name}'", line) is { } tooDeep)
        {
            _callDepth--;
            throw tooDeep;
        }
        if (_callDepth > _maxCallDepth)
        {
            _callDepth--;
            throw TooDeep($"Getter '{getter.Name}'", line);
        }

        var saved      = SaveScopes();
        var prevHidden = _hiddenTopLevelData;
        ImportTopLevelVisible(saved.Scopes, ofType: true);
        BindMemberPulls(getter, line);
        PushBodyScope();
        Scope["one"] = receiver;

        object? returnValue = null;
        try
        {
            foreach (var stmt in getter.Body)
                Execute(stmt);
        }
        catch (ReturnException re)
        {
            returnValue = re.Value;
        }
        finally
        {
            RestoreScopes(saved);
            _callDepth--;
            _hiddenTopLevelData = prevHidden;
        }

        if (returnValue == null)
            throw new RuntimeException($"Getter '{getter.Name}' did not return a value (line {line}).");
        return returnValue;
    }

    // Runs a setter body: sets _inSetterFor so recursive writes to the same field bypass re-dispatch.
    private void ExecuteSetterMethod(ObjectValue receiver, SetterDeclaration setter, IExpression valueExpr, int line)
    {
        var newValue = Evaluate(valueExpr);
        var prevInSetterFor = _inSetterFor;
        _inSetterFor = (receiver.TypeName, setter.Name);

        _callDepth++;
        // ★ The real limit, asked before descending. See OutOfStack.
        if (OutOfStack($"Setter '{setter.Name}'", line) is { } tooDeep)
        {
            _callDepth--;
            // ⚠ The same restore the depth check below performs. A setter marks itself so a
            // recursive write to its own field bypasses re-dispatch; leaving that mark set on the
            // way out would make the NEXT write to that field skip the setter entirely.
            _inSetterFor = prevInSetterFor;
            throw tooDeep;
        }
        if (_callDepth > _maxCallDepth)
        {
            _callDepth--;
            _inSetterFor = prevInSetterFor;
            throw TooDeep($"Setter '{setter.Name}'", line);
        }

        var saved      = SaveScopes();
        var prevHidden = _hiddenTopLevelData;
        ImportTopLevelVisible(saved.Scopes, ofType: true);
        BindMemberPulls(setter, line);
        PushBodyScope();
        Scope["one"]             = receiver;
        Scope[setter.ParamName]  = BindCopy(newValue);

        try
        {
            foreach (var stmt in setter.Body)
                Execute(stmt);
        }
        catch (ReturnException) { } // setter is void — discard any bare Return
        finally
        {
            RestoreScopes(saved);
            _callDepth--;
            _hiddenTopLevelData = prevHidden;
            _inSetterFor = prevInSetterFor;
        }
    }

    // ── Embedding helpers (Slice 4) ───────────────────────────────────────────

    // Finds the field value in ov or any embedded object, including the embed handle.
    private bool TryFindNamedFieldValue(ObjectValue ov, string fieldName, out object value)
    {
        // Embed handle: "the person of customer" returns the embedded ObjectValue itself.
        if (ov.EmbeddedObject != null && fieldName == ov.EmbeddedObject.TypeName)
        {
            value = ov.EmbeddedObject;
            return true;
        }
        var fi = ov.NamedFields.FindIndex(f => f.Name == fieldName);
        if (fi >= 0) { value = ov.NamedFields[fi].Value; return true; }
        if (ov.EmbeddedObject != null) return TryFindNamedFieldValue(ov.EmbeddedObject, fieldName, out value);
        value = null!;
        return false;
    }

    // Returns the ObjectValue that directly owns the named field (for in-place mutation).
    private ObjectValue? FindOwnerForNamedField(ObjectValue ov, string fieldName)
    {
        if (ov.NamedFields.FindIndex(f => f.Name == fieldName) >= 0) return ov;
        if (ov.EmbeddedObject != null) return FindOwnerForNamedField(ov.EmbeddedObject, fieldName);
        return null;
    }

    // Returns (owner, zeroBasedIndex) for a positional field, traversing the embed chain.
    private (ObjectValue owner, int idx)? FindOwnerForPositional(ObjectValue ov, long oneBasedIdx)
    {
        if (oneBasedIdx >= 1 && oneBasedIdx <= ov.PositionalFields.Count)
            return (ov, (int)oneBasedIdx - 1);
        if (ov.EmbeddedObject != null)
            return FindOwnerForPositional(ov.EmbeddedObject, oneBasedIdx - ov.PositionalFields.Count);
        return null;
    }

    // Builds an ObjectValue from a flat field list, routing fields to the right level.
    private ObjectValue BuildObjectValue(
        ObjectDefinition def,
        IReadOnlyList<IExpression> allPositionals,
        IReadOnlyList<(string Name, IExpression Value)> allNamed,
        int line)
    {
        int ownPosCount = def.PositionalTypes.Count;

        var ownPosValues = new List<object>(ownPosCount);
        for (int i = 0; i < ownPosCount; i++)
            ownPosValues.Add(Evaluate(allPositionals[i]));

        var ownFieldNames  = new HashSet<string>(def.NamedFields.Select(f => f.FieldName));
        var ownNamedValues = new List<(string Name, object Value)>();
        var remaining      = new List<(string Name, IExpression Value)>();
        foreach (var (name, expr) in allNamed)
        {
            if (ownFieldNames.Contains(name)) ownNamedValues.Add((name, Evaluate(expr)));
            else remaining.Add((name, expr));
        }

        ObjectValue? embeddedObject = null;
        if (def.EmbeddedTypeName != null)
        {
            if (!_objectDefs.TryGetValue(def.EmbeddedTypeName, out var embedDef))
                throw new RuntimeException(
                    $"Object '{def.Name}' embeds '{def.EmbeddedTypeName}', which is not defined (line {line}).");

            var remainingPos = new List<IExpression>();
            for (int i = ownPosCount; i < allPositionals.Count; i++)
                remainingPos.Add(allPositionals[i]);

            embeddedObject = BuildObjectValue(embedDef, remainingPos, remaining, line);
        }

        return new ObjectValue(def.Name, ownPosValues, ownNamedValues, embeddedObject);
    }

    private object EvaluateObjectLiteral(ObjectLiteral ol)
    {
        // ResolvedTypeName is set when the literal filled a template's blanks — `a new stack of
        // number` makes a `stack of number`, which is the definition that exists.
        string wanted = ol.ResolvedTypeName ?? ol.TypeName;
        if (!_objectDefs.TryGetValue(wanted, out var def))
            throw new RuntimeException(
                $"'{wanted}' is not a defined object type (line {ol.Line}).");
        // ★ FilledDefaults is what the checker worked out was left out. Appending it is the
        // whole of this feature on this side — the builder below cannot tell a defaulted field
        // from a written one, which is the point.
        var named = ol.FilledDefaults is { Count: > 0 } d
            ? [.. ol.NamedValues, .. d]
            : ol.NamedValues;
        return BuildObjectValue(def, ol.PositionalValues, named, ol.Line);
    }

    private object ReadMember(PossessiveAccess pa, object target)
    {
        if (target is BookValue bv)
        {
            // The book's Cufet layer wins member by member — a getter or field its module object
            // defines answers before any native constant of the same name.
            if (bv.CufetInstance is { } inst)
            {
                var layerGetter = FindGetterInObjDefs(inst, pa.Member);
                if (layerGetter != null) return ExecuteGetterMethod(inst, layerGetter, pa.Line);
                if (TryFindNamedFieldValue(inst, pa.Member, out var layerVal)) return layerVal;
            }
            if (bv.Constants.TryGetValue(pa.Member, out var constVal)) return constVal;
            if (bv.Functions.ContainsKey(pa.Member))
                throw new RuntimeException(
                    $"Book function '{bv.Name}'.'{pa.Member}' must be called with 'of' (line {pa.Line}).");
            throw new RuntimeException($"Book '{bv.Name}' has no member '{pa.Member}' (line {pa.Line}).");
        }
        // A record, a failure, an exception, a map's pair: `plan's row` is `the row of plan`.
        if (target is not ObjectValue ov) return ReadNamed(pa.Member, pa.Line, target);

        // Dispatch getter before stored field — uniform access.
        var getter = FindGetterInObjDefs(ov, pa.Member);
        if (getter != null) return ExecuteGetterMethod(ov, getter, pa.Line);

        if (TryFindNamedFieldValue(ov, pa.Member, out var found)) return found;
        throw new RuntimeException(
            $"Object of type '{ov.TypeName}' has no field or getter named '{pa.Member}' (line {pa.Line}).");
    }

    // Fires unmakers for all objects defined in this scope, in reverse definition order (LIFO).
    private void RunScopeUnmakers(List<string> defOrder, Dictionary<string, object> scope)
    {
        for (int i = defOrder.Count - 1; i >= 0; i--)
        {
            var name = defOrder[i];
            if (scope.TryGetValue(name, out var val) && val is ObjectValue ov
                && _unmakeDefs.TryGetValue(ov.TypeName, out var ud))
                ExecuteUnmake(ud, ov);
        }
    }

    // Runs the unmake body with 'one' bound to the receiver. Void and infallible.
    private void ExecuteUnmake(UnmakerDeclaration ud, ObjectValue receiver)
    {
        _callDepth++;
        // ⚠ Swallowed, not thrown, because an unmaker is infallible — the same answer the depth
        // check below gives. Refusing here would surface a failure from cleanup, at a point the
        // program has no way to handle.
        if (_callDepth > _maxCallDepth
            || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            _callDepth--;
            return;
        }

        var saved      = SaveScopes();
        var prevHidden = _hiddenTopLevelData;
        ImportTopLevelVisible(saved.Scopes, ofType: true);
        BindMemberPulls(ud, ud.Line);
        PushBodyScope();
        Scope["one"] = receiver;

        try
        {
            foreach (var stmt in ud.Body)
                Execute(stmt);
        }
        catch (ReturnException) { } // void — discard any bare return
        finally
        {
            RestoreScopes(saved);
            _callDepth--;
            _hiddenTopLevelData = prevHidden;
        }
    }
}
