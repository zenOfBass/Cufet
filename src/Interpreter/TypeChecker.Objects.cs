using Cufet.Lexer;

namespace Cufet.Interpreter;

public sealed partial class TypeChecker
{
    private void CheckPossessiveSet(PossessiveSetStatement stmt)
    {
        var targetType = InferType(stmt.Target);
        if (targetType == null) return;
        if (targetType is RecordType record)
        {
            CheckRecordFieldSet(record, stmt.Member, stmt.Target, stmt.Value, stmt.Line, stmt.Column, depth => stmt.EscapeToDepth = depth);
            return;
        }
        if (targetType is not ObjectType ot)
            throw TypeError(
                $"a {FormatType(targetType)} has no field that can be changed",
                null, stmt.Line, stmt.Column,
                $"set '{stmt.Member}' on a {FormatType(targetType)}",
                "Only an object's fields and a record's can be given a new value.");

        // ★ Checked BEFORE the setter branch, deliberately. A setter is infallible and
        // transform-only, so one guarding a permanent field could not reject the write — only
        // quietly ignore it, which is worse than no protection. Routing through a setter must
        // therefore not become a way around `permanently`.
        //
        // This covers the write wherever it is written from: `alice's id becomes …` outside the
        // type, and `one's id becomes …` inside one of its own methods. Construction is
        // untouched — the field is set by the `a new …` literal, which is not a write.
        if (IsPermanentInOtOrPromoted(ot, stmt.Member))
            throw TypeError(
                $"'{stmt.Member}' is permanent — it is set when the {ot.Name} is made, and never changes after",
                null, stmt.Line, stmt.Column,
                $"change '{stmt.Member}' after the {ot.Name} was made",
                $"Give '{stmt.Member}' its value in the 'a new {ot.Name}' literal. If it has to change later, " +
                $"declare the field without 'permanently'.");

        // Setter intercepts the write if one is defined; setter param type is the expected type.
        var setterSig = FindSetterInOtOrPromoted(ot, stmt.Member);
        if (setterSig != null)
        {
            var valueType = InferType(stmt.Value);
            if (valueType != null && !IsAssignable(setterSig.Value.ParamType, valueType))
                throw TypeError(
                    $"setter for '{stmt.Member}' expects a {FormatType(setterSig.Value.ParamType)}, not a {FormatType(valueType)}",
                    null, stmt.Line, stmt.Column,
                    $"set '{stmt.Member}' to a {FormatType(valueType)}",
                    $"The setter for '{stmt.Member}' accepts a {FormatType(setterSig.Value.ParamType)}.");
            CheckRegionStore(stmt.Value, InferType(stmt.Value), stmt.Target, stmt.Line, stmt.Column,
                $"set '{stmt.Member}' to a value that ends before the object does", stmt.Member);
            stmt.EscapeToDepth = EscapeDepthFor(stmt.Value, InferType(stmt.Value), ContainerDepthOf(stmt.Target));
            NoteHomeCopy(stmt.Target, stmt.Value, InferType(stmt.Value), stmt.EscapeToDepth, depth => stmt.EscapeToDepth = depth);
            return;
        }

        // No setter — normal field write check.
        CheckObjectNamedSet(ot, stmt.Member, stmt.Value, stmt.Line, stmt.Column);
        // Region invariant: the value being stored cannot outlive the object's rabbit region.
        var valType = InferType(stmt.Value);
        CheckRegionStore(stmt.Value, valType, stmt.Target, stmt.Line, stmt.Column,
            $"set '{stmt.Member}' to a value that ends before the object does", stmt.Member);
        stmt.EscapeToDepth = EscapeDepthFor(stmt.Value, valType, ContainerDepthOf(stmt.Target));
        NoteHomeCopy(stmt.Target, stmt.Value, valType, stmt.EscapeToDepth, depth => stmt.EscapeToDepth = depth);
    }

    /// <summary>The defaults declared for a type, following the embed chain as construction does.</summary>
    /// <remarks>
    /// ★ Flat construction sets own AND embedded fields in one literal (see GetAllNamedFields), so
    /// a default declared on an embedded type has to be reachable from the outer literal or the
    /// two halves would disagree about what is required.
    /// </remarks>
    private IReadOnlyList<(string Name, IExpression Value)> DefaultsFor(string typeName)
    {
        var found = new List<(string Name, IExpression Value)>();
        for (var name = typeName; name is not null; )
        {
            if (_fieldDefaults.TryGetValue(name, out var own))
                foreach (var d in own)
                    if (!found.Any(f => f.Name == d.Name)) found.Add(d);
            name = _objectDefs.TryGetValue(name, out var ot) ? ot.EmbeddedTypeName : null;
        }
        return found;
    }

    private void CheckObjectNamedSet(ObjectType ot, string fieldName, IExpression value, int line, int col)
    {
        // Also guarded here, not only in CheckPossessiveSet: this is the shared field-write check
        // and has other callers, and a permanent field must be refused down every route into it.
        if (IsPermanentInOtOrPromoted(ot, fieldName))
            throw TypeError(
                $"'{fieldName}' is permanent — it is set when the {ot.Name} is made, and never changes after",
                null, line, col,
                $"change '{fieldName}' after the {ot.Name} was made",
                $"Give '{fieldName}' its value in the 'a new {ot.Name}' literal. If it has to change later, " +
                $"declare the field without 'permanently'.");

        // Field lookup includes promoted fields from embedded types.
        var fieldType = FindFieldInOtOrPromoted(ot, fieldName);
        if (fieldType == null)
        {
            var allFields = GetAllNamedFields(ot);
            var hint = allFields.Count > 0
                ? $"Available named fields: {string.Join(", ", allFields.Select(f => f.FieldName))}."
                : $"Object '{ot.Name}' has no named fields.";
            throw TypeError(
                $"object '{ot.Name}' has no field named '{fieldName}'",
                null, line, col,
                $"set field '{fieldName}'",
                hint);
        }
        // Embed handles can't be set via becomes: the embedded object IS part of this one.
        // ⚠ The EMBED HANDLE, not every field holding an object. This used to test `fieldType is
        // ObjectType`, which refused `The one's current becomes other.` for an ordinary field
        // declared `the leaf current` — the rule was wider than its reason. Found writing the
        // checker in Cufet, whose checker object keeps a `node` in a field.
        if (IsEmbedHandle(ot, fieldName))
            throw TypeError(
                $"'{fieldName}' is an embedded object handle — you can't replace the whole embedded object",
                null, line, col,
                $"set the embed handle '{fieldName}'",
                $"Mutate individual fields of the embedded object instead.");
        var valueType = InferType(value);
        if (valueType != null && !IsAssignable(fieldType, valueType))
            throw TypeError(
                $"field '{fieldName}' holds a {FormatType(fieldType)}, not a {FormatType(valueType)}",
                null, line, col,
                $"set field '{fieldName}' to a {FormatType(valueType)}",
                $"Field '{fieldName}' has type {FormatType(fieldType)}.");
    }

    // ── Embedding helpers (Slice 4) ───────────────────────────────────────────

    // Finds a named field type in ot, including the embed handle and promoted fields.
    // own fields take priority; then the embed handle (fieldName == EmbeddedTypeName);
    // then promoted fields recursively through the embed chain.
    // Returns null if not found (collision detection happens at definition time).

    // Is `fieldName` permanent on `ot` or anywhere up its embed chain?
    //
    // ★ The chain matters. A field promoted from an embedded type is written through the OUTER
    // object — `the admin's id becomes …` where `id` belongs to the embedded `user` — and the
    // outer type's own PermanentFields says nothing about it. Checking only the outer set would
    // leave embedding as a way to launder a permanent field into a mutable one.
    private bool IsPermanentInOtOrPromoted(ObjectType ot, string fieldName)
    {
        if (ot.PermanentFields.Contains(fieldName)) return true;
        return ot.EmbeddedTypeName != null
            && _objectDefs.TryGetValue(ot.EmbeddedTypeName, out var embed)
            && IsPermanentInOtOrPromoted(embed, fieldName);
    }

    /// <summary>Is `fieldName`, on `ot`, the handle of an embedded object — here or up the chain?</summary>
    /// <remarks>The same walk as <see cref="FindFieldInOtOrPromoted"/>: an own field wins first.</remarks>
    private bool IsEmbedHandle(ObjectType ot, string fieldName)
    {
        if (ot.NamedFields.Any(f => f.FieldName == fieldName)) return false;
        if (ot.EmbeddedTypeName == null || !_objectDefs.TryGetValue(ot.EmbeddedTypeName, out var embed))
            return false;
        return fieldName == ot.EmbeddedTypeName || IsEmbedHandle(embed, fieldName);
    }

    private CufetType? FindFieldInOtOrPromoted(ObjectType ot, string fieldName)
    {
        var own = ot.NamedFields.FirstOrDefault(f => f.FieldName == fieldName);
        if (own != default) return own.FieldType;

        if (ot.EmbeddedTypeName != null && _objectDefs.TryGetValue(ot.EmbeddedTypeName, out var embed))
        {
            // Embed handle: "the person of customer" returns the embedded ObjectType.
            if (fieldName == ot.EmbeddedTypeName) return embed;
            return FindFieldInOtOrPromoted(embed, fieldName);
        }
        return null;
    }

    // Finds a method signature in ot or its embed chain (promotion).
    private FunctionType? FindMethodInOtOrPromoted(ObjectType ot, string methodName)
    {
        // ⚠ Through _objectDefs, not the instance handed in. An ObjectType is nominal and its
        // members can GROW after a binding captured it — filling a generic method adds one — so a
        // value bound by `Pull` or a `Define` holds a snapshot from before the filling existed.
        // The table is the type; the captured instance is only a copy of how it once looked.
        var canonical = _objectDefs.TryGetValue(ot.Name, out var current) ? current : ot;

        var own = canonical.Methods.FirstOrDefault(m => m.MethodName == methodName);
        if (own != default) return own.Signature;

        if (canonical.EmbeddedTypeName != null
            && _objectDefs.TryGetValue(canonical.EmbeddedTypeName, out var embed))
            return FindMethodInOtOrPromoted(embed, methodName);

        return null;
    }

    // Finds a getter return type in ot or its embed chain (promotion).
    private CufetType? FindGetterInOtOrPromoted(ObjectType ot, string name)
    {
        var own = ot.Getters.FirstOrDefault(g => g.GetterName == name);
        if (own != default) return own.ReturnType;

        if (ot.EmbeddedTypeName != null && _objectDefs.TryGetValue(ot.EmbeddedTypeName, out var embed))
            return FindGetterInOtOrPromoted(embed, name);

        return null;
    }

    // Finds the ObjectType in ot's embed chain that directly owns the getter (not promoted).
    // Returns null if name is not a getter on any type in the chain.
    private ObjectType? FindGetterOwnerOt(ObjectType ot, string name)
    {
        if (ot.Getters.Any(g => g.GetterName == name)) return ot;
        if (ot.EmbeddedTypeName != null && _objectDefs.TryGetValue(ot.EmbeddedTypeName, out var embed))
            return FindGetterOwnerOt(embed, name);
        return null;
    }

    // Computes the concrete rabbit depth for a getter or field access on an object.
    // For stored fields: depth = receiver depth (fields live inside the object).
    // For getters: uses the getter's ReturnDepthSignature — if ReceiverDepthIndex is present,
    //   depth = receiver depth; otherwise depth = 0 (fresh alloc). Falls back to receiver
    //   depth when the sig is not yet available (getter body not yet analyzed).
    private int ComputeMemberAccessDepth(ObjectType ot, string memberName, IExpression targetExpr)
    {
        var receiverDepth = LivesAt(targetExpr);
        var ownerOt = FindGetterOwnerOt(ot, memberName);
        if (ownerOt != null
            && _getterDepthSigs.TryGetValue(ownerOt.Name, out var gDict)
            && gDict.TryGetValue(memberName, out var gSig))
        {
            // A getter that may hand back something it MADE hands it back in the region open here.
            int depth = gSig.Contains(ReceiverDepthIndex) ? receiverDepth : 0;
            return gSig.Contains(FreshDepthIndex) ? Math.Max(depth, _rabbitDepth) : depth;
        }
        // No sig (stored field, or getter not yet analyzed): conservative = receiver depth.
        return receiverDepth;
    }

    // Finds a setter signature in ot or its embed chain (promotion).
    private (string SetterName, CufetType ParamType, string ParamName)? FindSetterInOtOrPromoted(ObjectType ot, string name)
    {
        var own = ot.Setters.FirstOrDefault(s => s.SetterName == name);
        if (own != default) return own;

        if (ot.EmbeddedTypeName != null && _objectDefs.TryGetValue(ot.EmbeddedTypeName, out var embed))
            return FindSetterInOtOrPromoted(embed, name);

        return null;
    }

    // Collects all positional types: own first, then embedded (recursively).
    private List<CufetType> GetAllPositionalTypes(ObjectType ot)
    {
        var result = new List<CufetType>(ot.PositionalTypes);
        if (ot.EmbeddedTypeName != null && _objectDefs.TryGetValue(ot.EmbeddedTypeName, out var embed))
            result.AddRange(GetAllPositionalTypes(embed));
        return result;
    }

    // Collects all named fields: own first, then embedded (recursively).
    private List<(string FieldName, CufetType FieldType)> GetAllNamedFields(ObjectType ot)
    {
        var result = new List<(string, CufetType)>(ot.NamedFields);
        if (ot.EmbeddedTypeName != null && _objectDefs.TryGetValue(ot.EmbeddedTypeName, out var embed))
            result.AddRange(GetAllNamedFields(embed));
        return result;
    }

    // Returns all field names reachable via promotion (for collision detection).
    private HashSet<string> GetAllPromotedFieldNames(ObjectType embedType)
    {
        var names = new HashSet<string>(embedType.NamedFields.Select(f => f.FieldName));
        if (embedType.EmbeddedTypeName != null && _objectDefs.TryGetValue(embedType.EmbeddedTypeName, out var deeper))
            names.UnionWith(GetAllPromotedFieldNames(deeper));
        return names;
    }

    // Returns all method names reachable via promotion (for collision detection).
    private HashSet<string> GetAllPromotedMethodNames(ObjectType embedType)
    {
        var names = new HashSet<string>(embedType.Methods.Select(m => m.MethodName));
        if (embedType.EmbeddedTypeName != null && _objectDefs.TryGetValue(embedType.EmbeddedTypeName, out var deeper))
            names.UnionWith(GetAllPromotedMethodNames(deeper));
        return names;
    }

    // Returns all getter names reachable via promotion (for collision detection).
    private HashSet<string> GetAllPromotedGetterNames(ObjectType embedType)
    {
        var names = new HashSet<string>(embedType.Getters.Select(g => g.GetterName));
        if (embedType.EmbeddedTypeName != null && _objectDefs.TryGetValue(embedType.EmbeddedTypeName, out var deeper))
            names.UnionWith(GetAllPromotedGetterNames(deeper));
        return names;
    }

    // Returns all setter names reachable via promotion (for collision detection).
    private HashSet<string> GetAllPromotedSetterNames(ObjectType embedType)
    {
        var names = new HashSet<string>(embedType.Setters.Select(s => s.SetterName));
        if (embedType.EmbeddedTypeName != null && _objectDefs.TryGetValue(embedType.EmbeddedTypeName, out var deeper))
            names.UnionWith(GetAllPromotedSetterNames(deeper));
        return names;
    }

    // Validates the embedding clause for an object definition: checks existence and collisions.
    private void ValidateObjectEmbedding(ObjectDefinition od, ObjectType objType)
    {
        if (od.EmbeddedTypeName == null) return;

        // `as a module` is the likely slip for `with module`, and "define object module" is no help.
        if (!_objectDefs.TryGetValue(od.EmbeddedTypeName, out var embedType)
            && od.EmbeddedTypeName.ToLowerInvariant() is ModuleInterface or BookInterface or RegionInterface)
            throw TypeError(
                $"'{od.EmbeddedTypeName}' is not an object type, so '{od.Name}' cannot embed it",
                "'as' brings in another object's fields and methods, and 'with' says what this one is",
                od.Line, od.Column,
                $"embed '{od.EmbeddedTypeName}' in '{od.Name}'",
                $"Write 'with {od.EmbeddedTypeName}' instead: 'Define object {od.Name} with {od.EmbeddedTypeName}:'.");
        if (embedType is null)
            throw TypeError(
                $"object '{od.Name}' embeds '{od.EmbeddedTypeName}', but no such object type is defined",
                null, od.Line, od.Column,
                $"embed '{od.EmbeddedTypeName}' in '{od.Name}'",
                $"Define object {od.EmbeddedTypeName} with (...). before defining {od.Name}.");

        var promotedFields  = GetAllPromotedFieldNames(embedType);
        var promotedMethods = GetAllPromotedMethodNames(embedType);
        var promotedGetters = GetAllPromotedGetterNames(embedType);
        var promotedSetters = GetAllPromotedSetterNames(embedType);

        foreach (var f in objType.NamedFields)
        {
            if (promotedFields.Contains(f.FieldName))
                throw TypeError(
                    $"'{od.Name}' has its own field '{f.FieldName}' which collides with a promoted field from '{od.EmbeddedTypeName}'",
                    null, od.Line, od.Column,
                    $"define '{f.FieldName}' in '{od.Name}' while embedding '{od.EmbeddedTypeName}'",
                    $"Rename one of the fields. To access the embedded field explicitly, use 'the {f.FieldName} of the {od.EmbeddedTypeName} of ...'.");
        }
        foreach (var m in objType.Methods)
        {
            if (promotedMethods.Contains(m.MethodName))
                throw TypeError(
                    $"'{od.Name}' has its own method '{m.MethodName}' which collides with a promoted method from '{od.EmbeddedTypeName}'",
                    null, od.Line, od.Column,
                    $"define '{m.MethodName}' in '{od.Name}' while embedding '{od.EmbeddedTypeName}'",
                    $"Rename one of the methods. To call the embedded method explicitly, use 'Cast {m.MethodName} on the {od.EmbeddedTypeName} of ...'.");
        }
        foreach (var g in objType.Getters)
        {
            if (promotedGetters.Contains(g.GetterName))
                throw TypeError(
                    $"'{od.Name}' has its own getter '{g.GetterName}' which collides with a promoted getter from '{od.EmbeddedTypeName}'",
                    null, od.Line, od.Column,
                    $"define getter '{g.GetterName}' in '{od.Name}' while embedding '{od.EmbeddedTypeName}'",
                    $"Rename one of the getters.");
            if (promotedMethods.Contains(g.GetterName))
                throw TypeError(
                    $"'{od.Name}' getter '{g.GetterName}' collides with a promoted method of the same name from '{od.EmbeddedTypeName}'",
                    null, od.Line, od.Column,
                    $"define getter '{g.GetterName}' while embedding a type with a method of the same name",
                    $"Rename the getter or the method.");
        }
        foreach (var s in objType.Setters)
        {
            if (promotedSetters.Contains(s.SetterName))
                throw TypeError(
                    $"'{od.Name}' has its own setter '{s.SetterName}' which collides with a promoted setter from '{od.EmbeddedTypeName}'",
                    null, od.Line, od.Column,
                    $"define setter '{s.SetterName}' in '{od.Name}' while embedding '{od.EmbeddedTypeName}'",
                    $"Rename one of the setters.");
            if (promotedMethods.Contains(s.SetterName))
                throw TypeError(
                    $"'{od.Name}' setter '{s.SetterName}' collides with a promoted method of the same name from '{od.EmbeddedTypeName}'",
                    null, od.Line, od.Column,
                    $"define setter '{s.SetterName}' while embedding a type with a method of the same name",
                    $"Rename the setter or the method.");
        }
    }

    // Validates all conformance declarations for an object: the interface must exist and the
    // object must implement every method with a matching signature (return type + param types).
    private void ValidateObjectConformance(ObjectDefinition od, ObjectType objType)
    {
        // ★★ `with book and module` says nothing `with book` does not, and it READS as a claim to be
        // both kinds at once — which is the one thing an object cannot be. `book` is-a `module`, so
        // the pair is refused rather than quietly resolved in `book`'s favor, which is what used
        // to happen: the `module` was ignored and the object pulled as a book.
        //
        // ⚠ Refused at the DECLARATION rather than at the pull. The pull already knows what to do;
        // it is the author's sentence that is wrong, and a refusal at the use site would point at
        // whoever pulled it instead of whoever wrote it.
        if (od.ConformedInterfaces.Contains(BookInterface, StringComparer.OrdinalIgnoreCase)
         && od.ConformedInterfaces.Contains(ModuleInterface, StringComparer.OrdinalIgnoreCase))
            throw TypeError(
                $"'{od.Name}' says both '{BookInterface}' and '{ModuleInterface}', "
              + "and a book is already a module",
                $"'{BookInterface}' is the narrower kind: a module may own a lifetime and a book "
              + "may not, so saying both adds nothing and claims two answers to one question",
                od.Line, od.Column,
                $"declare '{od.Name}' as a book and a module at once",
                $"Say '{BookInterface}' on its own if '{od.Name}' owns no lifetime, "
              + $"or '{ModuleInterface}' on its own if it owns one.");

        // ★★ The same contradiction, and the sharper one: a book owns NO lifetime by definition,
        // and a region is nothing but a lifetime. Refused here rather than at the pull for the
        // same reason as above — the sentence is wrong where it was written.
        if (od.ConformedInterfaces.Contains(BookInterface, StringComparer.OrdinalIgnoreCase)
         && od.ConformedInterfaces.Contains(RegionInterface, StringComparer.OrdinalIgnoreCase))
            throw TypeError(
                $"'{od.Name}' says both '{BookInterface}' and '{RegionInterface}', "
              + "and a book owns no lifetime",
                $"A region IS a lifetime — pulling one opens a scope that its 'Done.' closes — so "
              + $"'{BookInterface}' and '{RegionInterface}' are opposite claims",
                od.Line, od.Column,
                $"declare '{od.Name}' as a book and a region at once",
                $"Say '{RegionInterface}' on its own if pulling '{od.Name}' should open a "
              + $"region, or '{BookInterface}' on its own if it is only exported code.");

        // ⚠ `with module and region` is NOT refused, unlike the two above. It is redundant rather
        // than contradictory — a region IS a module, and saying so twice claims one answer twice
        // instead of two answers once. Left alone deliberately; if it becomes noise, refuse it
        // then, with a reason of its own rather than by analogy to these.

        foreach (var ifaceName in od.ConformedInterfaces)
        {
            if (!_interfaceDefs.TryGetValue(ifaceName, out var iface))
                throw TypeError(
                    $"'{od.Name}' claims to satisfy '{ifaceName}', but no such interface is defined",
                    null, od.Line, od.Column,
                    $"conform to '{ifaceName}'",
                    $"Define the interface first: Define interface {ifaceName} for {{...}}.");

            foreach (var (methodName, returnType, paramTypes) in iface.Methods)
            {
                var sig = FindMethodInOtOrPromoted(objType, methodName);
                if (sig == null)
                    throw TypeError(
                        $"'{od.Name}' claims to satisfy '{ifaceName}' but has no method '{methodName}'",
                        null, od.Line, od.Column,
                        $"conform to interface '{ifaceName}'",
                        $"Add a method '{methodName}' to '{od.Name}' (or embed an object that provides it).");

                if (sig.ReturnType != returnType || !sig.ParameterTypes.SequenceEqual(paramTypes))
                    throw TypeError(
                        $"'{od.Name}'.'{methodName}' has the wrong signature for interface '{ifaceName}'",
                        null, od.Line, od.Column,
                        $"conform to '{ifaceName}' with a mismatched '{methodName}'",
                        $"Interface '{ifaceName}' requires '{methodName}' to have signature: " +
                        $"{FormatFunctionType(new FunctionType(paramTypes, returnType))}.");
            }
        }
    }

    /// <summary>
    /// A field that holds the object's own type by value — directly, or through a voidable, a
    /// failable, a record, a catalog case, another object or an embedding — is refused.
    /// </summary>
    /// <remarks>
    /// ★ An object is a value and its fields are stored inside it, so such a type never ends. The
    /// interpreter ran one, because its values need no fixed layout, and the compiler refused it
    /// (GuardNotSelfReferential): one program, two answers. Ruled 2026-11-28: refused in both, by
    /// the checker. Measured first: nothing in the repository relied on the interpreter's half.
    /// A container is a reference, so a series, a map, a set, a channel or a function stops the walk
    /// — `the series of node children` is how a tree is written.
    /// </remarks>
    private void RefuseHoldingItself(ObjectDefinition od, ObjectType objType)
    {
        var fields = objType.PositionalTypes.Concat(objType.NamedFields.Select(f => f.FieldType)).ToList();
        if (objType.EmbeddedTypeName is { } embedded && _objectDefs.TryGetValue(embedded, out var embeddedType))
            fields.Add(embeddedType);
        foreach (var field in fields)
        {
            if (!HoldsByValue(od.Name, field, new HashSet<string>(StringComparer.Ordinal) { od.Name })) continue;
            throw TypeError(
                $"'{od.Name}' contains itself, and a value of it would have no fixed size",
                null, od.Line, od.Column,
                $"give '{od.Name}' a field that holds a {FormatType(field)}",
                $"An object is a value: its fields are stored inside it, so a field holding a '{od.Name}' — or a "
              + $"'voidable {od.Name}', a record holding one, or a catalog case — would never end. Hold the nested "
              + $"values in a container instead: 'the series of {od.Name} children' works, because a series is a reference.");
        }
    }

    /// <summary>Whether a value of <paramref name="type"/> stores a <paramref name="self"/> inside it.</summary>
    private bool HoldsByValue(string self, CufetType type, HashSet<string> visited)
    {
        switch (type)
        {
            case ObjectType ot:
                string name = ot.TypeArguments.Count > 0
                    ? GenericInstantiation.NameFor(ot.Name, ot.TypeArguments.Select(ResolveParamType).ToList())
                    : ot.Name;
                if (name == self) return true;
                if (!visited.Add(name) || !_objectDefs.TryGetValue(name, out var inner)) return false;
                return inner.PositionalTypes.Any(t => HoldsByValue(self, t, visited))
                    || inner.NamedFields.Any(f => HoldsByValue(self, f.FieldType, visited))
                    || (inner.EmbeddedTypeName is { } embedded && _objectDefs.TryGetValue(embedded, out var held)
                        && HoldsByValue(self, held, visited));
            case RecordType record:
                return record.PositionalTypes.Any(t => HoldsByValue(self, t, visited))
                    || record.NamedFields.Any(f => HoldsByValue(self, f.Type, visited));
            case VoidableType voidable: return HoldsByValue(self, voidable.Inner, visited);
            case FailureType failable:  return HoldsByValue(self, failable.Inner, visited);
            case UnionType { Cases: { } cases }: return cases.Any(c => HoldsByValue(self, c, visited));
            default: return false;   // a container is a reference: the walk stops
        }
    }

    private void CheckObjectDefinition(ObjectDefinition od)
    {
        if (!_objectDefs.TryGetValue(od.Name, out var objType)) return;

        // ⚠⚠ A SUPERSEDED definition is not checked. Redefinition is allowed and the last one wins,
        // so an earlier definition of the same name is dead — nothing dispatches to it, and its
        // methods are never emitted. Checking it anyway meant checking it against the WINNER's
        // fields, which produced an error on a line the writer got right.
        //
        // ★ The linter reports the shadowing, in the same voice it uses for a nested bare `it`:
        // well defined, allowed, and worth saying out loud because the reader cannot see it.
        if (_winningDefinition.TryGetValue(od.Name, out var winner) && !ReferenceEquals(winner, od))
            return;

        // ★★ A DEFAULT is checked against its field HERE, at the definition, and not at each
        // construction site. The sentence that is wrong is the one that declared it, and a refusal
        // at the literal would point at whoever left the field out — the same reasoning the
        // `with book and module` refusal above is placed by.
        //
        // ⚠ MEASURED as a live hole before this existed: `the number age with default "old"`
        // passed `check` outright, because filling the value in only INFERRED its type and never
        // compared it to the field's.
        foreach (var (fieldName, value) in od.FieldDefaults ?? [])
        {
            var declared = FindFieldInOtOrPromoted(objType, fieldName);
            if (declared == null) continue;   // an unknown field is already refused elsewhere
            var given = InferType(value);
            if (given != null && !IsAssignable(declared, given))
                throw TypeError(
                    $"the default for '{fieldName}' is a {FormatType(given)}, but the field holds a {FormatType(declared)}",
                    null, od.Line, od.Column,
                    $"give '{fieldName}' a {FormatType(given)} default",
                    $"Change the default to a {FormatType(declared)}, or change the field's type.");
        }

        // ★ A book's Cufet layer checks with the book's own INTRODUCED TYPES in scope —
        // `transpose`'s body constructs a matrix, and `matrix` is otherwise only in scope inside
        // a pull. This is scoped to the book's own source, not a general loosening: only the
        // prelude can define an object under a book's name (Pass1Hoist refuses a writer's).
        bool isBookLayer = BuiltinBooks.TryGetValue(od.Name, out var layerBook);
        bool prevLayer   = _checkingBookLayer;
        // Names this module's bodies reach for are collected while they are checked — see
        // NoteUnresolvedName. Only for a module, because only a module is later PULLED somewhere
        // that can be told what is missing.
        var prevModule   = _checkingModuleName;
        _checkingModuleName = IsModuleConformer(od.ConformedInterfaces) ? od.Name : null;
        var prevLayerName = _bookLayerName;
        if (isBookLayer)
        {
            EnterScope();
            _checkingBookLayer = true;
            _bookLayerName     = od.Name;
            foreach (var (typeName, typeObj) in layerBook!.IntroducedTypes)
                RegisterScopedType(typeName.ToLowerInvariant(), typeObj);
        }
        try
        {
            ValidateObjectEmbedding(od, objType);
            ValidateObjectConformance(od, objType);
            ValidateGetterSetterNames(od, objType);

            foreach (var method in od.Methods)
            {
                // A method that left a blank cannot have its body checked — its signature names types
                // that do not exist yet. Each FILLING is checked instead, as the ordinary method it
                // becomes, so one nothing calls is never checked at all.
                if (_genericMethods.ContainsKey((od.Name, method.Name))) continue;
                CheckMethodBody(method, objType, od.Line);
            }
            foreach (var getter in od.Getters)
                CheckGetterBody(getter, objType, od.Line);
            foreach (var setter in od.Setters)
                CheckSetterBody(setter, objType, od.Line);
        }
        finally
        {
            _checkingBookLayer  = prevLayer;
            _bookLayerName      = prevLayerName;
            _checkingModuleName = prevModule;
            if (isBookLayer) ExitScope();
        }
    }

    // Validates own-type getter/setter name uniqueness and no clashes with methods.
    // (Getter + setter of the same name = valid pair. SETTER vs. field = valid backing-field
    // pattern — `one's <name> becomes X` inside the setter writes the stored field. A GETTER vs. a
    // field is refused: see below.)
    private void ValidateGetterSetterNames(ObjectDefinition od, ObjectType objType)
    {
        var seenGetters = new HashSet<string>();
        foreach (var g in objType.Getters)
        {
            if (!seenGetters.Add(g.GetterName))
                throw TypeError(
                    $"'{od.Name}' has two getters both named '{g.GetterName}'",
                    null, od.Line, od.Column,
                    $"define duplicate getter '{g.GetterName}'",
                    "Each getter name must be unique. Rename one of them.");
            // ⚠ REFERENCE has always said this is a static error, and it was not: the getter won
            // every read, so the stored field could be written and never read back — `a new circle
            // { the radius 2 }` then `circle's radius` gave whatever the getter computed.
            if (objType.NamedFields.Any(f => f.FieldName == g.GetterName))
                throw TypeError(
                    $"'{od.Name}' getter '{g.GetterName}' has the same name as one of its stored fields",
                    "Every read of that name would reach the getter, so the field could be set but never read back",
                    od.Line, od.Column,
                    $"define getter '{g.GetterName}' beside a field of the same name",
                    "Rename the getter or the field.");
            if (objType.Methods.Any(m => m.MethodName == g.GetterName))
                throw TypeError(
                    $"'{od.Name}' getter '{g.GetterName}' clashes with a method of the same name",
                    null, od.Line, od.Column,
                    $"define getter '{g.GetterName}' when a method of the same name exists",
                    $"Rename the getter or the method — getters and methods can't share a name.");
        }
        var seenSetters = new HashSet<string>();
        foreach (var s in objType.Setters)
        {
            if (!seenSetters.Add(s.SetterName))
                throw TypeError(
                    $"'{od.Name}' has two setters both named '{s.SetterName}'",
                    null, od.Line, od.Column,
                    $"define duplicate setter '{s.SetterName}'",
                    "Each setter name must be unique. Rename one of them.");
            if (objType.Methods.Any(m => m.MethodName == s.SetterName))
                throw TypeError(
                    $"'{od.Name}' setter '{s.SetterName}' clashes with a method of the same name",
                    null, od.Line, od.Column,
                    $"define setter '{s.SetterName}' when a method of the same name exists",
                    $"Rename the setter or the method — setters and methods can't share a name.");
        }
    }

    // Checks a method body — 'one' (self) bound to objType, parameters in scope, identical
    // whether the method is nested in the object's definition or declared via 'unto'.
    private void CheckMethodBody(BindStatement method, ObjectType objType, int selfLine)
    {
        // What this body changes is noted under its own name (TypeChecker.ChangesOne).
        var outerChanging = _changingKey;
        _changingKey = MethodKey(objType.Name, method.Name);
        _ = Changing;
        try { CheckMethodBodyChanging(method, objType, selfLine); }
        finally { _changingKey = outerChanging; }
    }

    private void CheckMethodBodyChanging(BindStatement method, ObjectType objType, int selfLine)
    {
        // ★ A FILLED generic method refuses because of the call that filled it, not because its
        // body is wrong — the body is right for every other filling. Re-anchored there, with the
        // body's own explanation kept underneath. Same treatment CheckBind gives a free function.
        if (_instantiationOrigin.TryGetValue(FilledMethodKey(objType.Name, method.Name), out var origin))
        {
            try { CheckMethodBodyCore(method, objType, selfLine); }
            catch (TypeException inner) { throw FilledBodyRefused(origin, inner); }
            return;
        }
        CheckMethodBodyCore(method, objType, selfLine);
    }

    private void CheckMethodBodyCore(BindStatement method, ObjectType objType, int selfLine)
    {
        var saved = SaveScopes();

        // Method scope: functions and top-level constants visible, plus 'one' (self) + parameters.
        //
        // ★ EXCEPT in a bundled book's Cufet layer, which imports nothing from the writer's top
        // level. The prelude is prepended to the program, so without this a book's method body
        // sees the writer's own functions — and a local in the book then COLLIDES with any name
        // they happened to use. A program declaring `Bind number to total` broke `log`, whose
        // running sum is called `total`. That is not a name clash to dodge by renaming: the book
        // was written without sight of the program, so nothing in the program should reach it.
        // ★ A bundled book's layer imports ITS OWN file-scope names rather than nothing at all.
        // Safe only because those names are privatized — see ImportOwnBookNames for the bug the
        // blanket refusal was written for, and why the rename retires it.
        //
        // ⚠⚠ EXCEPT WHEN THE BOOK IS THE PROGRAM. `cufet check src/Interpreter/Prelude/math.cufe`
        // checks a bundled book on its own, and nothing privatizes it there — there is no host to
        // hide from, so `WithPrelude` returns the file untouched. Its top level is then entirely
        // the book's own, which is the one case where importing all of it is exactly right. Asking
        // for the renamed name here instead reported `'log-ten' isn't defined` on the very file
        // that defines it, four lines up.
        if (!_checkingBookLayer || TreatProgramAsPrelude) ImportTopLevelVisible(saved, ofType: true);
        else ImportOwnBookNames(saved, _bookLayerName);
        // ⚠ A child scope for the body, so a local named like a top-level constant SHADOWS
        // it rather than colliding with it. See the long note in TypeChecker.CheckBindBody —
        // one bug, six sites, and this is one of them.
        EnterScope();

        Scope["one"] = new TypeInfo(objType, new VariableReference("one", 0, 0), selfLine, IsParameter: true);
        foreach (var (type, name) in method.Parameters)
            Scope[name] = new TypeInfo(ResolveParamType(type), new VariableReference(name, 0, 0), method.Line, IsParameter: true);

        bool buries = _buryingMethods.Contains((objType.Name, method.Name));

        var prevInFunction       = _inFunction;
        var prevReturnType       = _expectedReturnType;
        var prevFunctionLine     = _functionDeclarationLine;
        var prevMethod           = _checkingMethod;
        var prevRabbitDepth      = _rabbitDepth;
        var prevHidden           = _hiddenTopLevelData;
        // ⚠ A body of its own, so its returns are measured against its own type and are not the
        // first return of a lambda or a task it is written in.
        var prevInferring = _inferringLambdaReturn;
        _inferringLambdaReturn = false;
        var prevSaysItFails = _returnsSayItFails;
        _returnsSayItFails = false;
        var prevRecordingStash   = _recordingStashFn;
        // Only this body's own locals belong to this body's machine — the same rule CheckBind
        // applies, under the qualified key a method needs.
        _recordingStashFn        = buries ? StashMethodKey(objType.Name, method.Name) : null;
        _inFunction              = true;
        _expectedReturnType      = method.ReturnType;
        _functionDeclarationLine = method.Line;
        _checkingMethod          = method;
        _rabbitDepth             = 0; // method bodies start outside any rabbit region
        var storeFrame = OpenStoreFrame(
            FindMethodInOtOrPromoted(objType, method.Name)?.Stores,
            method.Body, method.Parameters.Select(p => (p.Name, (CufetType?)ResolveParamType(p.Type))), true, null);

        try
        {
            CheckBlock(method.Body);
            CloseStoreFrame(storeFrame);

            // Compute and store the method's return-depth signature so call sites can
            // propagate rabbit depth through method calls instead of treating every return as depth-0.
            var effectiveRetType = method.ReturnType is FailureType frt0 ? frt0.Inner : method.ReturnType;
            if (TracksDepth(effectiveRetType))
            {
                var methodFt = FindMethodInOtOrPromoted(objType, method.Name);
                if (methodFt != null)
                    methodFt.ReturnDepthSignature = ComputeReturnDepthSignature(method, includeReceiver: true);
            }

            // ★ A burying method is exempt for the same reason a burying function is: reaching its
            // end is how it finishes, and the caller holds a stash that reports that with void.
            // Without this exemption the refusal blamed a missing `Return` in a method that was
            // never going to return one — the identical wrong message nested functions used to get.
            if (method.ReturnType != null && !FailureType.IsVoidOrFailure(method.ReturnType)
                && !buries && !DefinitelyReturns(method.Body))
                throw TypeError(
                    $"method '{method.Name}' is declared to give back a {FormatType(method.ReturnType)}, but it can reach its end without returning one",
                    null, method.Line, method.Column,
                    "define a method that might not return a value",
                    "Make sure every path through the method ends with a return statement.");
        }
        finally
        {
            _inFunction              = prevInFunction;
            _expectedReturnType      = prevReturnType;
            _functionDeclarationLine = prevFunctionLine;
            _checkingMethod          = prevMethod;
            _rabbitDepth             = prevRabbitDepth;
            _hiddenTopLevelData      = prevHidden;
            _inferringLambdaReturn = prevInferring;
            _returnsSayItFails = prevSaysItFails;
            _recordingStashFn        = prevRecordingStash;
            _storeFrame              = storeFrame.Parent;
            RestoreScopes(saved);
        }
    }

    // 'Bind ... unto <type>: ...' — a method declared outside its object's definition body.
    // Target type existence/kind and name-collision were already validated in Pass1Hoist;
    // here we just check the body, identically to a nested method.
    private void CheckUntoMethod(BindStatement method)
    {
        var objType = _objectDefs[method.UntoType!];
        CheckMethodBody(method, objType, method.Line);
    }

    // Checks the body of a getter: zero-arg, must return the declared type on all paths.
    private void CheckGetterBody(GetterDeclaration getter, ObjectType objType, int selfLine)
    {
        // A getter is read like a field, and a field read has nowhere to handle a failure. Found
        // 2026-12-03: one declared `number or failure` was accepted, and `State k's half.` printed
        // `<failure>` where the same read of a fallible call is refused.
        if (getter.ReturnType is FailureType)
            throw TypeError(
                $"getter '{getter.Name}' can't fail",
                "A getter is read like a field, and reading a field has nowhere to handle a failure",
                getter.Line, getter.Column,
                "declare a getter that can fail",
                $"Make it a method, 'Bind {FormatType(getter.ReturnType)} to {getter.Name} unto {objType.Name}:', and cast it.");
        var saved = SaveScopes();

        ImportTopLevelVisible(saved, ofType: true);
        // ⚠ A child scope for the body, so a local named like a top-level constant SHADOWS
        // it rather than colliding with it. See the long note in TypeChecker.CheckBindBody —
        // one bug, six sites, and this is one of them.
        EnterScope();

        Scope["one"] = new TypeInfo(objType, new VariableReference("one", 0, 0), selfLine, IsParameter: true);

        var prevInFunction       = _inFunction;
        var prevReturnType       = _expectedReturnType;
        var prevFunctionLine     = _functionDeclarationLine;
        var prevRabbitDepth      = _rabbitDepth;
        var prevHidden           = _hiddenTopLevelData;
        // ⚠ A body of its own, so its returns are measured against its own type and are not the
        // first return of a lambda or a task it is written in.
        var prevInferring = _inferringLambdaReturn;
        _inferringLambdaReturn = false;
        var prevSaysItFails = _returnsSayItFails;
        _returnsSayItFails = false;
        _inFunction              = true;
        _expectedReturnType      = getter.ReturnType;
        _functionDeclarationLine = getter.Line;
        _rabbitDepth             = 0;
        var storeFrame = OpenStoreFrame(null, getter.Body, [], true, null);
        // What it changes is noted as a method's is (TypeChecker.ChangesOne).
        var outerChanging = _changingKey;
        _changingKey = storeFrame.Key = GetterKey(objType.Name, getter.Name);
        _ = Changing;

        try
        {
            CheckBlock(getter.Body);
            CloseStoreFrame(storeFrame);

            // Compute and store the getter's return-depth signature.
            if (TracksDepth(getter.ReturnType))
            {
                if (!_getterDepthSigs.TryGetValue(objType.Name, out var dict))
                    _getterDepthSigs[objType.Name] = dict = new Dictionary<string, IReadOnlyList<int>>();
                dict[getter.Name] = ComputeGetterReturnDepthSignature(getter);
            }

            if (!DefinitelyReturns(getter.Body))
                throw TypeError(
                    $"getter '{getter.Name}' is declared to give back a {FormatType(getter.ReturnType)}, but it can reach its end without returning one",
                    null, getter.Line, getter.Column,
                    "define a getter that might not return a value",
                    "Make sure every path through the getter ends with a return statement.");
        }
        finally
        {
            _changingKey             = outerChanging;
            _storeFrame              = storeFrame.Parent;
            _inFunction              = prevInFunction;
            _expectedReturnType      = prevReturnType;
            _functionDeclarationLine = prevFunctionLine;
            _rabbitDepth             = prevRabbitDepth;
            _hiddenTopLevelData      = prevHidden;
            _inferringLambdaReturn = prevInferring;
            _returnsSayItFails = prevSaysItFails;
            RestoreScopes(saved);
        }
    }

    // Checks the body of a setter: one param (the incoming value), void return (infallible).
    private void CheckSetterBody(SetterDeclaration setter, ObjectType objType, int selfLine)
    {
        var saved = SaveScopes();

        ImportTopLevelVisible(saved, ofType: true);
        // ⚠ A child scope for the body, so a local named like a top-level constant SHADOWS
        // it rather than colliding with it. See the long note in TypeChecker.CheckBindBody —
        // one bug, six sites, and this is one of them.
        EnterScope();

        Scope["one"] = new TypeInfo(objType, new VariableReference("one", 0, 0), selfLine, IsParameter: true);
        Scope[setter.ParamName] = new TypeInfo(setter.ParamType, new VariableReference(setter.ParamName, 0, 0), setter.Line, IsParameter: true);

        var prevInFunction       = _inFunction;
        var prevReturnType       = _expectedReturnType;
        var prevFunctionLine     = _functionDeclarationLine;
        var prevRabbitDepth      = _rabbitDepth;
        var prevHidden           = _hiddenTopLevelData;
        // ⚠ A body of its own, so its returns are measured against its own type and are not the
        // first return of a lambda or a task it is written in.
        var prevInferring = _inferringLambdaReturn;
        _inferringLambdaReturn = false;
        var prevSaysItFails = _returnsSayItFails;
        _returnsSayItFails = false;
        _inFunction              = true;
        _expectedReturnType      = null; // void — setters never return a value
        _functionDeclarationLine = setter.Line;
        _rabbitDepth             = 0;
        // The one store a setter is FOR, its value into its object, is checked where the field is
        // set, as the store it is.
        var storeFrame = OpenStoreFrame(null, setter.Body, [(setter.ParamName, (CufetType?)setter.ParamType)], true, null);
        storeFrame.Key = SetterKey(objType.Name, setter.Name);
        storeFrame.Allowed.Add((0, ReceiverDepthIndex));

        try
        {
            CheckBlock(setter.Body);
            CloseStoreFrame(storeFrame);
        }
        finally
        {
            _storeFrame              = storeFrame.Parent;
            _inFunction              = prevInFunction;
            _expectedReturnType      = prevReturnType;
            _functionDeclarationLine = prevFunctionLine;
            _rabbitDepth             = prevRabbitDepth;
            _hiddenTopLevelData      = prevHidden;
            _inferringLambdaReturn = prevInferring;
            _returnsSayItFails = prevSaysItFails;
            RestoreScopes(saved);
        }
    }

    private void CheckUntoGetter(GetterDeclaration getter)
    {
        var objType = _objectDefs[getter.UntoType!];
        CheckGetterBody(getter, objType, getter.Line);
    }

    private void CheckUntoSetter(SetterDeclaration setter)
    {
        var objType = _objectDefs[setter.UntoType!];
        CheckSetterBody(setter, objType, setter.Line);
    }

    // Checks a destructor body: 'one' (self) bound to objType, no params, void/infallible.
    // Infallibility is enforced naturally: 'return a failure' in void context is already a TypeError;
    // unhandled fallible operations are already rejected outside _inTryBlock/_inFailureHandledContext.
    private void CheckUnmake(UnmakerDeclaration ud)
    {
        if (!_objectDefs.TryGetValue(ud.UnmakesTypeName, out var objType))
            throw TypeError(
                $"'{ud.UnmakesTypeName}' is not a defined object type",
                null, ud.Line, ud.Column,
                $"declare an unmaker for '{ud.UnmakesTypeName}'",
                $"Define 'object {ud.UnmakesTypeName}' before declaring an unmaker for it.");

        var saved = SaveScopes();
        ImportTopLevelVisible(saved, ofType: true);
        // ⚠ A child scope for the body, so a local named like a top-level constant SHADOWS
        // it rather than colliding with it. See the long note in TypeChecker.CheckBindBody —
        // one bug, six sites, and this is one of them.
        EnterScope();

        Scope["one"] = new TypeInfo(objType, new VariableReference("one", 0, 0), ud.Line, IsParameter: true);

        var prevInFunction       = _inFunction;
        var prevReturnType       = _expectedReturnType;
        var prevFunctionLine     = _functionDeclarationLine;
        var prevRabbitDepth      = _rabbitDepth;
        var prevHidden           = _hiddenTopLevelData;
        // ⚠ A body of its own, so its returns are measured against its own type and are not the
        // first return of a lambda or a task it is written in.
        var prevInferring = _inferringLambdaReturn;
        _inferringLambdaReturn = false;
        var prevSaysItFails = _returnsSayItFails;
        _returnsSayItFails = false;
        _inFunction              = true;
        _expectedReturnType      = null; // void — 'return a failure' is caught as "returning a value from void"
        _functionDeclarationLine = ud.Line;
        _rabbitDepth             = 0;
        var storeFrame = OpenStoreFrame(null, ud.Body, [], true, null);

        try { CheckBlock(ud.Body); CloseStoreFrame(storeFrame); }
        finally
        {
            _storeFrame              = storeFrame.Parent;
            _inFunction              = prevInFunction;
            _expectedReturnType      = prevReturnType;
            _functionDeclarationLine = prevFunctionLine;
            _rabbitDepth             = prevRabbitDepth;
            _hiddenTopLevelData      = prevHidden;
            _inferringLambdaReturn = prevInferring;
            _returnsSayItFails = prevSaysItFails;
            RestoreScopes(saved);
        }
        // No DefinitelyReturns check — destructors are void, return is optional.
    }

    private ObjectType InferObjectLiteral(ObjectLiteral lit)
    {
        // ★ Pull is the ONLY constructor for a bundled book. Its Cufet layer is a registered
        // object type (that is what the merge rides on), so without this guard `a new
        // collections { }` would quietly build a layer instance with no pull — no scope, no
        // `Done.`, none of what pulling means. Same family as the rabbit's rule: a book is a
        // scope-thing, and its construction is the bracket.
        if (IsBundledModuleName(lit.TypeName))
            throw TypeError(
                $"'{lit.TypeName}' comes with the language — 'Pull' is how you get one",
                lit.TypeName.Equals(RabbitModuleName, StringComparison.OrdinalIgnoreCase)
                    ? "Pulling a rabbit is what opens its region, so one built this way would stand on no ground"
                    : null,
                lit.Line, lit.Column,
                $"construct '{lit.TypeName}' with 'a new'",
                // ⚠ The advice was 'Pull math.' for every name here — and `Pull math.` is itself
                // refused, since a book is pulled as one. Only the rabbit is pulled by its name.
                lit.TypeName.Equals(RabbitModuleName, StringComparison.OrdinalIgnoreCase)
                    ? $"Write 'Pull a {lit.TypeName}.' (or 'Pull a {lit.TypeName} as <name>.') and use it inside that block."
                    : $"Write 'Pull a book on {lit.TypeName}.' and use it inside that block.");

        // `a new stack of number { … }` — fill the blanks first, so everything below reads a
        // concrete definition and knows nothing about templates. The resolved name is recorded on
        // the node because both backends look their definition up BY NAME, and the template's own
        // name names no type.
        ObjectType objType;
        if (lit.TypeArguments is { Count: > 0 } filling)
        {
            // ★ The one place that knows WHERE a filling was asked for. Instantiate runs under this
            // call, several frames down inside type resolution, and reads it back — so an error in
            // a filled method's body can be reported here instead of inside the template.
            var previousSite = _fillingSite;
            _fillingSite = (lit.Line, lit.Column);
            try
            {
                objType = (ObjectType)ResolveParamType(
                    new ObjectType(lit.TypeName, [], [], [], typeArguments: filling));
            }
            finally { _fillingSite = previousSite; }
            lit.ResolvedTypeName = objType.Name;
        }
        // ★ A type a pulled module CARRIES is in scope by its short name for the length of the
        // block, and is not in `_objectDefs` under that name — it was lifted to one with a space in
        // it. Annotations already reached scoped types through ResolveParamType; this is the
        // literal, which went straight to the definitions and so could not see one.
        else if (!_objectDefs.TryGetValue(lit.TypeName, out objType!)
                 && TryLookupScopedType(lit.TypeName, out var scoped) && scoped is ObjectType scopedObject)
        {
            objType = scopedObject;
            lit.ResolvedTypeName = objType.Name;
        }
        else if (objType is null && NotAProjectYet(lit.TypeName, lit.Line, lit.Column,
                     $"create a new {lit.TypeName} object") is { } besideIt)
            throw besideIt;
        else if (objType is null)
            throw _genericObjectDefs.TryGetValue(lit.TypeName, out var template)
                // ⚠ It IS defined — it just names nothing on its own. Saying "not a defined object
                // type" here sends the reader off to define something they already have.
                ? TypeError(
                    $"'{lit.TypeName}' needs its blank filled in",
                    $"'{lit.TypeName}' is written 'object {lit.TypeName} " +
                    string.Join(" ", template.TypeParameters!.Select(b => "of " + b)) + "'",
                    lit.Line, lit.Column,
                    $"create a new {lit.TypeName} without saying what it holds",
                    $"Say what fills it: 'a new {lit.TypeName} " +
                    string.Join(" ", template.TypeParameters!.Select(_ => "of <type>")) + " { ... }'.")
                : TypeError(
                    $"'{lit.TypeName}' is not a defined object type",
                    null, lit.Line, lit.Column,
                    $"create a new {lit.TypeName} object",
                    $"Define the object type first: Define object {lit.TypeName} with (...).");

        // ★ A book of YOUR OWN is consulted too, never made — the bundled ones were refused above,
        // and a writer's `with book` object was quietly constructed instead: `a new planting` gave a
        // value with nothing behind it. Found writing the tutorial's lesson on books.
        if (IsBookConformer(objType.ConformedInterfaces))
            throw TypeError(
                $"'{lit.TypeName}' is a book, and a book is pulled, not made",
                $"'{lit.TypeName}' says it is a book, so it owns no lifetime of its own — it is consulted rather than held",
                lit.Line, lit.Column,
                $"construct '{lit.TypeName}' with 'a new'",
                $"Write 'Pull a book on {lit.TypeName}.' and use its members inside that block.");

        // Flat construction: positionals = own + embedded (all levels), in order.
        var allPositionals = GetAllPositionalTypes(objType);
        if (lit.PositionalValues.Count != allPositionals.Count)
            throw TypeError(
                $"'{lit.TypeName}' takes {Counted(allPositionals.Count, "field")} by position (including promoted), but was given {lit.PositionalValues.Count}",
                null, lit.Line, lit.Column,
                $"give it {Counted(lit.PositionalValues.Count, "field")} by position",
                $"'{lit.TypeName}' takes exactly {Counted(allPositionals.Count, "field")} by position.");

        for (int i = 0; i < lit.PositionalValues.Count; i++)
        {
            var valType = InferType(lit.PositionalValues[i]);
            if (valType != null && !IsAssignable(allPositionals[i], valType))
                throw TypeError(
                    $"positional field {i + 1} of '{lit.TypeName}' must be a {FormatType(allPositionals[i])}",
                    null, lit.Line, lit.Column,
                    $"provide a {FormatType(valType)} for positional field {i + 1}",
                    $"Change the value to a {FormatType(allPositionals[i])}.");
        }

        // Flat construction: named fields = own + embedded (all levels).
        var allNamedFields = GetAllNamedFields(objType);

        // Check all required named fields are present — a field with a DEFAULT is not required.
        //
        // ★★ The default is filled in HERE, onto the literal, so neither backend learns that
        // defaults exist: each appends FilledDefaults to NamedValues and constructs exactly as it
        // did before. The invariant the ROADMAP entry wanted kept survives intact — an object
        // still has no unset state; what changed is only who wrote the value down.
        //
        // ⚠ The default EXPRESSION is filled, not a value computed once at the definition. So
        // `with default a series of number` gives every object its own series rather than sharing
        // one — the mutable-default-argument trap, answered by construction rather than by a rule.
        var defaultsForType = DefaultsFor(objType.Name);
        List<(string Name, IExpression Value)>? filled = null;
        foreach (var (requiredName, _) in allNamedFields)
        {
            if (lit.NamedValues.Any(nv => nv.Name == requiredName)) continue;

            var supplied = defaultsForType.FirstOrDefault(d => d.Name == requiredName);
            if (supplied.Name is not null)
            {
                (filled ??= []).Add(supplied);
                continue;
            }

            throw TypeError(
                $"field '{requiredName}' of '{lit.TypeName}' is missing",
                null, lit.Line, lit.Column,
                $"create a {lit.TypeName} without field '{requiredName}'",
                $"Add 'the {requiredName} <value>' where the {lit.TypeName} is made, or give the field a "
              + $"default where '{lit.TypeName}' is defined: 'the ... {requiredName} with default <value>'.");
        }
        if (filled is { Count: > 0 })
        {
            foreach (var (name, value) in filled) _ = InferType(value);
            lit.FilledDefaults = filled;
        }

        // Check provided fields are valid (exist somewhere in the chain) and correctly typed.
        foreach (var (name, expr) in lit.NamedValues)
        {
            var fieldType = FindFieldInOtOrPromoted(objType, name);
            if (fieldType == null)
                throw TypeError(
                    $"'{lit.TypeName}' has no field named '{name}'",
                    null, lit.Line, lit.Column,
                    $"set unknown field '{name}'",
                    allNamedFields.Count > 0
                        ? $"Available named fields: {string.Join(", ", allNamedFields.Select(f => $"'{f.FieldName}'"))}."
                        : $"'{lit.TypeName}' has no named fields.");
            var valType = InferType(expr);
            if (valType != null && !IsAssignable(fieldType, valType))
                throw TypeError(
                    $"field '{name}' of '{lit.TypeName}' must be a {FormatType(fieldType)}",
                    null, lit.Line, lit.Column,
                    $"provide a {FormatType(valType)} for field '{name}'",
                    $"Change the value to a {FormatType(fieldType)}.");
        }

        return objType;
    }

    /// <summary>Whether this possessive reads a member from INSIDE the thing that owns it.</summary>
    private static bool IsOwnReceiver(IExpression target) =>
        target is VariableReference { Name: "one" };

    /// <summary>
    /// The member names a module hands out, or null when it hands out everything.
    /// </summary>
    /// <remarks>
    /// ⚠ `module` and `book` are MARKERS, not surfaces. They declare no methods and say what a
    /// thing IS rather than what it offers, so conforming to them alone restricts nothing — which
    /// is what keeps every module written before this unchanged.
    /// </remarks>
    private HashSet<string>? HandsOutOnly(ObjectType ot)
    {
        var declared = DeclaredSurfaces(ot);
        if (declared.Count == 0) return null;

        var surface = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in declared)
            if (_interfaceDefs.TryGetValue(name, out var def))
                foreach (var method in def.Methods)
                    surface.Add(method.MethodName);
        return surface;
    }

    /// <remarks>
    /// ⚠ A MODULE's rule, and only a module's (2026-11-25). It applied to every object that declared
    /// an interface, so a plain object's own methods could not be reached with `x's m` while
    /// `cast m on (x)` reached them all the same — a rule wider than its reason, which is that a
    /// module's author says what is API. `region` is a marker as `module` and `book` are, and offers
    /// nothing, so it is no surface either.
    /// </remarks>
    private List<string> DeclaredSurfaces(ObjectType ot)
    {
        var canonical = _objectDefs.TryGetValue(ot.Name, out var current) ? current : null;
        var conformed = canonical?.ConformedInterfaces ?? [];
        if (!IsModuleConformer(conformed)) return [];
        return [.. conformed.Where(i =>
            !string.Equals(i, ModuleInterface, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(i, BookInterface,   StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(i, RegionInterface, StringComparison.OrdinalIgnoreCase))];
    }

    // ⚠⚠ THROUGH DisplayName, or the loader's file-privacy rename leaks: an interface a module
    // CARRIES is lifted to `prompter in terminal`, and that is a synthesized name no one wrote.
    // Measured on the first run of this message, which said "'terminal' declares 'prompter in
    // terminal'" — the exact leak that helper's own remarks warn shipped once already.
    private string DescribeSurface(ObjectType ot)
    {
        var names = DeclaredSurfaces(ot).Select(ModuleTypeLifting.DisplayName).ToList();
        return names.Count == 1
            ? $"'{names[0]}'"
            : string.Join(" and ", names.Select(n => $"'{n}'"));
    }

    /// <summary>Set by a cast just before it types its target — the one place a method may be named.</summary>
    /// <remarks>
    /// ⚠⚠ A possessive naming a METHOD typed as a function value anywhere, so `State front's area.`
    /// checked clean — and then the interpreter died looking for a field and the compiler refused
    /// with "'bed' has no member 'area'". A method is reached only by calling it. Read and cleared on
    /// entry, so a possessive nested inside the target is not mistaken for the target.
    /// </remarks>
    private bool _castTargetNext;

    private CufetType? InferPossessiveAccess(PossessiveAccess poss)
    {
        bool calledHere = _castTargetNext;
        _castTargetNext = false;
        var targetType = InferType(poss.Target);
        if (targetType == null) return null;

        // Interface-typed variable: 's can only reach interface methods.
        if (targetType is InterfaceType ifaceT)
        {
            if (!_interfaceDefs.TryGetValue(ifaceT.Name, out var ifaceDef))
                return null;
            var ifaceSig = ifaceDef.Methods.FirstOrDefault(m => m.MethodName == poss.Member);
            if (ifaceSig == default)
                throw TypeError(
                    $"interface '{ifaceT.Name}' has no method named '{poss.Member}'",
                    null, poss.Line, poss.Column,
                    $"use 's to access '{poss.Member}' through interface '{ifaceT.Name}'",
                    ifaceDef.Methods.Count > 0
                        ? $"Available methods: {string.Join(", ", ifaceDef.Methods.Select(m => $"'{m.MethodName}'"))}."
                        : $"Interface '{ifaceT.Name}' declares no methods.");
            var reached = new FunctionType(ifaceSig.ParamTypes, ifaceSig.ReturnType)
                { Stores = new StoreSummary { Interface = ifaceT.Name, Method = poss.Member } };
            if (!calledHere) _functionValues.Add((reached.Stores, poss.Member, poss.Line, poss.Column));
            return reached;
        }

        if (targetType is BookType bt)
        {
            // ★ The book's Cufet layer wins member by member: a member the prelude-defined module
            // object offers is ordinary object access through the same pulled name, and only the
            // rest falls to the native book. (Slice 1 of the 0.16.0 arc — see ROADMAP.)
            if (MemberOwnerType(bt) is ObjectType cufetLayer
                && (FindMethodInOtOrPromoted(cufetLayer, poss.Member) != null
                    || FindGetterInOtOrPromoted(cufetLayer, poss.Member) != null
                    || FindFieldInOtOrPromoted(cufetLayer, poss.Member) != null))
                targetType = cufetLayer;
            else
                return InferBookPossessiveAccess(poss, bt);
        }

        // ★ One rule (2026-12-27): `'s` reads a field of anything that has named ones — `plan's row` is
        // `the row of plan`, and `the failure's message` is `the message of the failure`. It was for
        // objects and books alone, and a record's field named `first` could not be read at all.
        if (targetType is RecordType or MappingType or FailureMarkerType or ExceptionMarkerType)
        {
            var held = InferNamedField(targetType, poss.Member, poss.Line, poss.Column);
            if (calledHere)
                throw TypeError(
                    held is FunctionType
                        ? $"'{poss.Member}' is a field that holds a function, not a method"
                        : $"'{poss.Member}' is a {FormatType(held)}, not a method",
                    null, poss.Line, poss.Column,
                    $"call '{FormatExpr(poss)}' as a method",
                    held is FunctionType
                        ? $"Read the field and call what it holds: 'cast the {poss.Member} of {FormatExpr(poss.Target)} on (…)'."
                        : "Only a function can be cast.");
            if (targetType is RecordType) _possessiveDepthCache[poss] = LivesAt(poss.Target);
            return held;
        }

        // What `the … of` measures is no field, so it stays one form.
        if (targetType is not ObjectType ot)
            throw TypeError(
                $"a {FormatType(targetType)} has no fields for 's to read",
                null, poss.Line, poss.Column,
                $"use 's on a {FormatType(targetType)}",
                (targetType, poss.Member) switch
                {
                    (TextType, "length") or (MapType, "size") or (BitsType, "width") or (MatrixType, "rows" or "columns")
                        => $"Write 'the {poss.Member} of {FormatExpr(poss.Target)}'.",
                    (SeriesType, "length" or "size") => $"Write 'the number of {FormatExpr(poss.Target)}'.",
                    (SeriesType, "first" or "last")  => $"Write 'the {poss.Member} of {FormatExpr(poss.Target)}'.",
                    _ => "Only objects, records and books have fields and members to name.",
                });

        // ★★ A MODULE HANDS OUT WHAT ITS INTERFACE DECLARES, and nothing else.
        //
        // Declaring no interface hands out everything — a module IS an object and an object exposes
        // its methods, so that is the consistent behavior rather than an accidental default. The
        // interface is a POSITIVE declaration of what you offer, not a marker on what you keep.
        //
        // ⚠ `one` is the exemption, and it is the whole of it: inside a module's own body a member
        // is reached through `one`, and a helper has to stay reachable from the thing it helps.
        // Everywhere else is outside — including a module pulled under an ALIAS, which a check on
        // the module's own name would have let straight through.
        if (!IsOwnReceiver(poss.Target) && HandsOutOnly(ot) is { } surface
            && !surface.Contains(poss.Member))
            throw TypeError(
                $"'{poss.Member}' is not part of what '{ot.Name}' hands out",
                $"'{ot.Name}' declares {DescribeSurface(ot)}, and only what that declares is "
              + "reachable from outside",
                poss.Line, poss.Column,
                $"reach '{poss.Member}' on a {ot.Name} from outside it",
                surface.Count > 0
                    ? $"Available: {string.Join(", ", surface.OrderBy(m => m).Select(m => $"'{m}'"))}."
                    : $"'{ot.Name}' hands out nothing at all.");

        // Methods first, then getters (field-syntax), then fields.
        var methodSig = FindMethodInOtOrPromoted(ot, poss.Member);
        if (methodSig != null && !calledHere)
            throw TypeError(
                $"'{poss.Member}' is a method of '{ot.Name}', and a method is used by calling it",
                null, poss.Line, poss.Column,
                $"use '{FormatExpr(poss)}' without calling it",
                $"Call it with 'cast': 'cast {FormatExpr(poss)}'"
              + (methodSig.ParameterTypes.Count > 0 ? " on (…)." : "."));
        if (methodSig != null) return methodSig;  // method ref: depth tracked at call site via _castDepthCache

        var getterType = FindGetterInOtOrPromoted(ot, poss.Member);
        if (getterType != null)
        {
            _getterReads.Add(poss);
            NoteGetterRead(poss.Target, ot, poss.Member, poss.Line, poss.Column);
            if (TracksDepth(getterType))
                _possessiveDepthCache[poss] = ComputeMemberAccessDepth(ot, poss.Member, poss.Target);
            return getterType;
        }

        var fieldType = FindFieldInOtOrPromoted(ot, poss.Member);
        // ⚠ `'s` in a cast names a METHOD. A field holding a function checked clean as one, and then
        // the interpreter died looking for the method and `cufet build` refused it — so it is
        // refused here, pointing at the form that reads the field.
        if (fieldType is FunctionType && calledHere)
            throw TypeError(
                $"'{poss.Member}' is a field of '{ot.Name}' that holds a function, not a method",
                null, poss.Line, poss.Column,
                $"call '{FormatExpr(poss)}' as a method",
                $"Read the field and call what it holds: 'cast the {poss.Member} of {FormatExpr(poss.Target)} on (…)'.");
        if (fieldType != null)
        {
            if (TracksDepth(fieldType))
                _possessiveDepthCache[poss] = ComputeMemberAccessDepth(ot, poss.Member, poss.Target);
            return fieldType;
        }

        var allFields  = GetAllNamedFields(ot);
        var available  = string.Join(", ",
            allFields.Select(f => $"'{f.FieldName}'")
            .Concat(ot.Getters.Select(g => $"'{g.GetterName}' (getter)"))
            .Concat(ot.Methods.Select(m => $"'{m.MethodName}' (method)")));
        throw TypeError(
            $"'{ot.Name}' has no field, getter, or method named '{poss.Member}'",
            null, poss.Line, poss.Column,
            $"access '{poss.Member}' on a {ot.Name}",
            available.Length > 0 ? $"Available: {available}." : $"'{ot.Name}' has no fields, getters, or methods.");
    }

    // ── Operator overloads (Pass2) ─────────────────────────────────────────────

    // Type-checks all OperatorOverloadDeclarations; populates _overloadReturnTypes.
    // Called after Pass1Hoist so all ObjectTypes are registered before body-checking.
    private void Pass2CheckOverloads(Program program)
    {
        var seen = new HashSet<(string, string, TokenType)>();
        foreach (var stmt in FlattenHoistable(program.Statements))
        {
            if (stmt is not OperatorOverloadDeclaration oad) continue;

            var left  = ResolveOperandType(oad, oad.LeftTypeName);
            var right = ResolveOperandType(oad, oad.RightTypeName);

            // ⚠ The one thing an overload may not take is a pair that ALREADY MEANS something.
            // `number * number` and `bits * bits` are built-in arithmetic, and the overload lookup
            // runs before the numeric path — so declaring one would capture `1 * 2` and
            // multiplication would stop meaning multiplication. REFERENCE has always said built-ins
            // cannot be shadowed; this is that sentence, and nothing more.
            //
            // ★ Deliberately no wider than its reason. `text * number` and `text + text` shadow
            // NOTHING — arithmetic on them is an error today — so a program that wants them may
            // have them. Whether concatenating with `+` when `joined to` exists is good style is
            // the writer's business, not the checker's.
            if (AlreadyMeansSomething(left, right))
                throw TypeError(
                    $"'{oad.LeftTypeName} {FormatOp(oad.Operator)} {oad.RightTypeName}' already means "
                  + "something, so it cannot be overloaded",
                    "That is built-in arithmetic, and a built-in cannot be shadowed — otherwise "
                  + $"'{FormatOp(oad.Operator)}' would mean one thing here and another everywhere else",
                    oad.Line, oad.Column,
                    $"overload '{FormatOp(oad.Operator)}' for '{oad.LeftTypeName}' and '{oad.RightTypeName}'",
                    "Overload a pair that has no meaning yet — one with an object type in it, or "
                  + "something like 'text * number'.");

            var key = (oad.LeftTypeName, oad.RightTypeName, oad.Operator);
            if (!seen.Add(key))
                throw TypeError(
                    $"'{oad.LeftTypeName} {FormatOp(oad.Operator)} {oad.RightTypeName}' already has an overload",
                    null, oad.Line, oad.Column,
                    $"declare a second '{FormatOp(oad.Operator)}' overload for that pair",
                    "Each operator can only be overloaded once per ORDERED pair of types. "
                  + $"'{oad.RightTypeName} {FormatOp(oad.Operator)} {oad.LeftTypeName}' is a "
                  + "different pair and may be declared separately.");

            CheckOperatorOverload(oad, left, right);
        }
    }

    /// <summary>True when this operand pair is already built-in arithmetic.</summary>
    /// <remarks>
    /// ⚠ Exactly two pairs, and they are the whole of what an overload may not take. Everything
    /// else — `text * number`, `text + text`, `fact + fact` — is an error today, so nothing is
    /// shadowed by giving it a meaning.
    /// </remarks>
    private static bool AlreadyMeansSomething(CufetType left, CufetType right) =>
        (left == CufetType.Number && right == CufetType.Number)
     || (left == CufetType.Bits   && right == CufetType.Bits);

    /// <summary>One operand's written type name, resolved.</summary>
    /// <remarks>
    /// ⚠ Only the shapes an operand can actually BE: an object the program defined, or a built-in
    /// scalar. A series or a map cannot be an operand type — nothing would be gained and the
    /// dispatch key is a name, which those do not have a single one of.
    /// </remarks>
    private CufetType ResolveOperandType(OperatorOverloadDeclaration oad, string typeName)
    {
        if (_objectDefs.TryGetValue(typeName, out var objType)) return objType;
        return typeName.ToLowerInvariant() switch
        {
            "number" => CufetType.Number,
            "text"   => CufetType.Text,
            "fact"   => CufetType.Fact,
            "bits"   => CufetType.Bits,
            _ => throw TypeError(
                    $"'{typeName}' is not a defined object type — an operator overload has no type to register on",
                    null, oad.Line, oad.Column,
                    $"declare an overload for '{typeName}'",
                    $"Define 'object {typeName}' before declaring operator overloads for it, or check the spelling."),
        };
    }

    private void CheckOperatorOverload(OperatorOverloadDeclaration oad, CufetType leftType, CufetType rightType)
    {
        bool isFallible = HasDirectFailureReturn(oad.Body);

        var saved = SaveScopes();
        ImportTopLevelVisible(saved, ofType: true);
        // ⚠ A child scope for the body, so a local named like a top-level constant SHADOWS
        // it rather than colliding with it. See the long note in TypeChecker.CheckBindBody —
        // one bug, six sites, and this is one of them.
        EnterScope();

        // Each operand carries ITS OWN type — the two may differ, which is the whole point.
        Scope[oad.LeftName]  = new TypeInfo(leftType,  new VariableReference(oad.LeftName, 0, 0), oad.Line);
        Scope[oad.RightName] = new TypeInfo(rightType, new VariableReference(oad.RightName, 0, 0), oad.Line);

        var prevInFunction       = _inFunction;
        var prevReturnType       = _expectedReturnType;
        var prevFunctionLine     = _functionDeclarationLine;
        var prevRabbitDepth      = _rabbitDepth;
        var prevInferring        = _inferringLambdaReturn;
        var prevOvFallible       = _overloadBodyIsFallible;
        var prevSaysItFails      = _returnsSayItFails;
        var prevFailureReturned  = _failureReturned;
        var prevHidden           = _hiddenTopLevelData;

        _inFunction              = true;
        _expectedReturnType      = null;
        _functionDeclarationLine = oad.Line;
        _rabbitDepth             = 0;
        _inferringLambdaReturn   = true;
        _overloadBodyIsFallible  = isFallible;
        _returnsSayItFails       = true;
        _failureReturned         = false;
        var storeFrame = OpenStoreFrame(
            null, oad.Body, [(oad.LeftName, (CufetType?)leftType), (oad.RightName, (CufetType?)rightType)], false, null);
        storeFrame.Key = OperatorKey(oad.LeftTypeName, oad.Operator, oad.RightTypeName);

        try
        {
            CheckBlock(oad.Body);
            CloseStoreFrame(storeFrame);

            if (!DefinitelyReturns(oad.Body))
                throw TypeError(
                    $"the '{oad.LeftTypeName} {FormatOp(oad.Operator)} {oad.RightTypeName}' overload can reach its "
                  + "end without returning a value",
                    null, oad.Line, oad.Column,
                    "define an operator overload that might not return a value",
                    "Make sure every path through the overload ends with a return statement.");
        }
        finally
        {
            _storeFrame              = storeFrame.Parent;
            var inferredReturn       = _expectedReturnType ?? (_failureReturned ? CufetType.FailureMarker : null);
            _inFunction              = prevInFunction;
            _expectedReturnType      = prevReturnType;
            _functionDeclarationLine = prevFunctionLine;
            _rabbitDepth             = prevRabbitDepth;
            _inferringLambdaReturn   = prevInferring;
            _overloadBodyIsFallible  = prevOvFallible;
            _returnsSayItFails       = prevSaysItFails;
            _failureReturned         = prevFailureReturned;
            _hiddenTopLevelData      = prevHidden;
            RestoreScopes(saved);

            if (inferredReturn != null)
                _overloadReturnTypes[(oad.LeftTypeName, oad.RightTypeName, oad.Operator)] = inferredReturn;
        }
    }

    // Walks a statement list looking for any direct 'return a failure' or 'or pass the
    // failure off' statement. Does NOT recurse into nested Bind/lambda bodies (those are
    // separate function scopes). Used to pre-detect overload fallibility before body-check.
    private static bool HasDirectFailureReturn(IReadOnlyList<IStatement> stmts)
    {
        foreach (var s in stmts)
        {
            if (s is ReturnStatement rs2 && IsFailureExpr(rs2.Value)) return true;

            List<IReadOnlyList<IStatement>>? children = s switch
            {
                WhileStatement ws       => [ws.Body],
                RepeatUntilStatement ru => [ru.Body],
                ForEachStatement fe     => [fe.Body],
                WithOpenStatement wo    => [wo.Body],
                PullRabbitStatement pr  => [pr.Body],
                PullStatement pl        => [pl.Body],
                _                       => null
            };

            if (children == null)
            {
                if (s is IfStatement ifs)
                {
                    children = [..ifs.Arms.Select(a => a.Body)];
                    if (ifs.ElseBody != null) children.Add(ifs.ElseBody);
                }
                else if (s is TryStatement ts)
                {
                    children = [ts.Body];
                    if (ts.FailureHandler   != null) children.Add(ts.FailureHandler);
                    if (ts.ExceptionHandler != null) children.Add(ts.ExceptionHandler);
                }
            }

            if (children != null)
                foreach (var child in children)
                    if (HasDirectFailureReturn(child)) return true;
        }
        return false;
    }

    // True for any expression that represents a failure return:
    //   'return a failure "msg"'  → FailureLiteral
    //   'return a failure.'       → VariableReference("the failure") (no message string)
    //   'or pass the failure off' → FailurePropagate
    private static bool IsFailureExpr(IExpression? expr) => expr switch
    {
        FailureLiteral or FailurePropagate                          => true,
        VariableReference { Name: "the failure" }                   => true,
        _                                                           => false
    };
}
