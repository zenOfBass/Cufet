using Cufet.Lexer;

namespace Cufet.Interpreter;

public sealed partial class TypeChecker
{
    private void CheckForEach(ForEachStatement forEach)
    {
        var inferred = InferType(forEach.Series);
        if (inferred == null)
            return; // unknown type — runtime catches; skip body to avoid cascading false positives

        // Looped over in place when what each turn binds holds nothing changeable.
        bool plainItems = inferred switch
        {
            ChaseType        => true,
            SetType set      => !CopiedWhenItMoves(set.ElementType),
            SeriesType items => !CopiedWhenItMoves(items.ElementType),
            MapType map      => !CopiedWhenItMoves(map.KeyType) && !CopiedWhenItMoves(map.ValueType),
            _                => false,
        };
        if (plainItems) ReadInPlace(forEach.Series);

        if (forEach.StatedType is not null && inferred switch
            {
                ChaseType        => CufetType.Text,
                SetType set      => ResolveParamType(set.ElementType),
                SeriesType items => ResolveParamType(items.ElementType),
                StashType stash  => ResolveParamType(stash.ElementType),
                MapType map      => new MappingType(ResolveParamType(map.KeyType), ResolveParamType(map.ValueType)),
                _                => (CufetType?)null,
            } is { } item)
            CheckStatedType(forEach.StatedType, item, forEach.IteratorName!, $"each thing in {SaidOr(forEach.Series, "this")}",
                forEach.Line, forEach.Column, "go through it");

        // ★ A chase iterates one CHARACTER at a time, each bound as the one-character text a
        // character is spelled as — the same thing `item n of` gives back.
        if (inferred is ChaseType)
        {
            var chaseIter = forEach.IteratorName ?? "it";
            EnterScope();
            // Each character is a text made as the loop reaches it.
            Scope[chaseIter] = new TypeInfo(CufetType.Text, forEach.Series, forEach.Line, RabbitDepth: _rabbitDepth);
            try { CheckLoopBody(forEach.Body); }
            finally { ExitScope(); }
            return;
        }

        // ★ A set iterates over its ELEMENTS, not pairs — a set has no values to pair them with.
        // Insertion order, the same as a map's, and identical on both backends.
        if (inferred is SetType setType)
        {
            var setIter = forEach.IteratorName ?? "it";
            EnterScope();
            Scope[setIter] = new TypeInfo(
                ResolveParamType(setType.ElementType), forEach.Series, forEach.Line,
                RabbitDepth: ContainerDepthOf(forEach.Series));
            try { CheckLoopBody(forEach.Body); }
            finally { ExitScope(); }
            return;
        }

        // Map iteration: bind iterator to MappingType pseudo-record (key/value fields).
        if (inferred is MapType mapType)
        {
            var iterKey = forEach.IteratorName ?? "it";
            var pairGiven = GivenOf(forEach.Series, mapType, element: true, defining: false);
            EnterScope();
            Scope[iterKey] = new TypeInfo(
                new MappingType(ResolveParamType(mapType.KeyType), ResolveParamType(mapType.ValueType)), forEach.Series, forEach.Line,
                RabbitDepth: ContainerDepthOf(forEach.Series));
            NoteGiven(iterKey, pairGiven, replacing: false);
            try { CheckLoopBody(forEach.Body); }
            finally { ExitScope(); }
            return;
        }

        // A stash is not a series — it PRODUCES its values one resumption at a time — so it is not
        // looped over by indexing but by draining, and the loop stands for the drain people used to
        // write by hand. Checking the drain rather than the `For each` is the point: what is checked
        // here is the very statement both backends will run, so there is nothing to keep in step.
        if (inferred is StashType)
        {
            // ⚠ Asked HERE, outside the scopes the drain runs in. A `For each` binds rather than
            // declares — `For each value in <series>` quietly shadows an outer `value` and always
            // has — so the drain's `Define` must be spelled as the shadow it is, or the stash form
            // would refuse what the series form allows. Inside a burying body the shadow is refused,
            // and correctly: linearization flattens the scopes, so the two would land on one slot.
            var drain = StashDrainLoop(forEach, TryLookup(forEach.IteratorName ?? "it", out _));
            _stashDrains[forEach] = drain;
            EnterScope();
            try { CheckStatement(drain); }
            finally { ExitScope(); }
            return;
        }

        if (inferred is not SeriesType seriesType)
            throw TypeError(
                $"{SaidOr(forEach.Series, "this")} is {OneOf(inferred)}, not a series",
                null,
                forEach.Line, forEach.Column,
                "loop over it as if it were a series",
                // ⚠ A chase and a set can be looped over too, and this used to leave both out — so a
                // TEXT, which is what a chase is for, was told to define a series instead.
                "Only series, maps, sets, chases and stashes can be looped over. "
              + (inferred is TextType
                    ? "To go through a text one character at a time, put it in a chase — inside "
                    + "'Pull a book on collections.': 'Define letters as a chase.', "
                    + $"'Insert {FormatExpr(forEach.Series)} into letters.', then loop over letters."
                    : "Define a series if that's what you need."));

        var iterKey2 = forEach.IteratorName ?? "it";
        // What StashTransform needs to rewrite this loop into an indexed one: the source's type (to
        // give its slot an element type) and the iterator's (it becomes a slot of its own).
        _stashFacts.ForEachSources[(forEach.Line, forEach.Column)] = seriesType;
        RecordStashLocal(iterKey2, ResolveParamType(seriesType.ElementType), forEach.Line, forEach.Column);
        // Iterator inherits the series's rabbit depth — elements of a rabbit-scoped
        // series live in the same region and carry the same lifetime constraint.
        int seriesDepth = forEach.Series is VariableReference vrSeries
            && TryLookup(vrSeries.Name, out var seriesTi)
            ? seriesTi.RabbitDepth : _rabbitDepth;
        // An element is no deeper than anything the series reaches (O2).
        var elementGiven = GivenOf(forEach.Series, seriesType, element: true, defining: false);
        EnterScope();
        Scope[iterKey2] = new TypeInfo(ResolveParamType(seriesType.ElementType), forEach.Series, forEach.Line, RabbitDepth: seriesDepth);
        NoteGiven(iterKey2, elementGiven, replacing: false);
        try
        {
            CheckLoopBody(forEach.Body);
        }
        finally { ExitScope(); }
    }

    /// <summary>
    /// The loop a `For each &lt;name&gt; in &lt;stash&gt;` stands for: take one, stop when the stash is
    /// spent, otherwise run the body.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★ This is the drain people wrote by hand — three times in the stash example alone — and it is
    /// built out of nothing new. `unbury` already lowers to calling the stash's closure, and a
    /// spent stash already answers void, so the whole loop is statements both backends have run
    /// since long before stashes existed. Neither backend learns anything for this feature.
    /// </para>
    /// <para>
    /// ★ `Stop` and `Skip` need no protecting from each other. The body's `Stop` ends this loop and
    /// its `Skip` takes the next value, which is exactly what they mean in a `For each` — the
    /// desugaring's own `Stop` fires before the body is reached, so the two can never meet.
    /// </para>
    /// <para>
    /// ⚠ Built here rather than after checking, because it is what gets CHECKED: narrowing past the
    /// void test is what gives the body a plain `T`, and a burying function's hoisting learns the
    /// iterator's slot type from this Define like any other local. A drain synthesized after the
    /// checker had gone home would have to be trusted instead.
    /// </para>
    /// </remarks>
    private static IStatement StashDrainLoop(ForEachStatement forEach, bool shadows)
    {
        var name = forEach.IteratorName ?? "it";
        int line = forEach.Line, column = forEach.Column;

        // ⚠⚠ The stash is worked out ONCE, before the loop. Unburying `forEach.Series` itself on every
        // turn was harmless for a name and wrong for anything else: `For each even in cast evens-of
        // on (hopper)` made a fresh stash each turn and printed its first value forever, on both
        // backends alike. A name stays as it is, so every tree built before this is unchanged.
        IExpression source = forEach.Series;
        DefineStatement? held = null;
        if (forEach.Series is not VariableReference)
        {
            var hidden = $"stash_drain_{line}_{column}";
            held = new DefineStatement(hidden, forEach.Series, Permanent: false, Shadow: false, line, column);
            source = new VariableReference(hidden, line, column);
        }

        var take = new DefineStatement(
            name, new UnburyExpression(source, line, column),
            Permanent: false, Shadow: shadows, line, column);

        // ⚠ `is not void` with the body in the ARM, not `is void` with a `Stop` and the body after
        // it. Narrowing here is arm-shaped — `TryGetNotVoidNarrowing` gives the plain `T` back
        // inside the arm it proves — and Cufet does not narrow a name for the REST of a block on
        // the strength of an early exit. Written the other way round, every body would see a
        // `voidable T` and `If value is greater than 7` would be refused.
        var alive = new IfStatement(
            [new ConditionArm(
                new BinaryExpression(
                    new VariableReference(name, line, column), TokenType.NotEqual,
                    new VoidLiteral(line, column), line, column),
                forEach.Body)],
            ElseBody: [new StopStatement()]);

        var drain = new RepeatUntilStatement([take, alive], new BooleanLiteral(false, line, column));
        if (held is null) return drain;
        // ★ `If true` is a BLOCK, nothing more: the drain replaces one statement with one statement,
        // and the tree has no plain block to hold the stash's name beside its loop.
        return new IfStatement(
            [new ConditionArm(new BooleanLiteral(true, line, column), [held, drain])], ElseBody: null);
    }

    private void CheckSeriesAdd(SeriesInsertStatement add)
    {
        if (add.AfterIndex != null) CheckIndex(add.AfterIndex, add.Line, add.Column);
        var containerType = InferType(add.Series);
        if (containerType == null) return;

        // ★ A SET takes the same verb, and it means what it says: after this, the value is in
        // there. Inserting one that is already present is not an error and not a second copy — a
        // set holds each thing once, which is what makes it a set rather than a series.
        //
        // ⚠ No `after` position. A set has no order to insert AFTER; asking for one is a
        // misunderstanding worth naming rather than ignoring.
        if (containerType is SetType setType)
        {
            if (add.AfterIndex != null)
                throw TypeError(
                    $"{FormatExpr(add.Series)} is a set, and a set has no positions",
                    "Nothing is inserted `after` anything in a set — it either holds a value or it"
                  + " does not",
                    add.Line, add.Column,
                    "insert at a position in a set",
                    $"Write 'Insert <value> into {FormatExpr(add.Series)}.' with no position.");
            // ⚠ Nor a start. Found 2026-12-03: `Insert 1 into the start of s.` was accepted and the
            // value went on the end, as if `the start of` had not been written.
            if (add.ToStart)
                throw TypeError(
                    $"{FormatExpr(add.Series)} is a set, and a set has no positions",
                    "Nothing is inserted at the start of a set — it either holds a value or it does not",
                    add.Line, add.Column,
                    "insert at the start of a set",
                    $"Write 'Insert <value> into {FormatExpr(add.Series)}.' with no position.");

            var inserted = InferType(add.Value);
            if (inserted != null && !IsAssignable(setType.ElementType, inserted))
                throw TypeError(
                    $"{FormatExpr(add.Series)} holds {FormatTypePlural(setType.ElementType)}",
                    null, add.Line, add.Column,
                    $"insert a {FormatType(inserted)} into it",
                    $"Everything in this set must be {FormatTypePlural(setType.ElementType)}.");
            // What a set holds is a value, never a container, so it is copied to where the set is
            // rather than refused: the rule a map's key is stored by.
            add.EscapeToDepth = EscapeDepthFor(add.Value, inserted, ContainerDepthOf(add.Series));
            NoteHomeCopy(add.Series, add.Value, inserted, add.EscapeToDepth, depth => add.EscapeToDepth = depth);
            return;
        }

        // ★★ A chase takes a TEXT and appends its characters. Not parity with `text` — this is the
        // collection's own Insert, and a character is spelled as a one-character text because the
        // language has no separate character type. Requiring exactly one would make the common
        // case (append what you just built) a runtime length check on a program that reads fine.
        if (containerType is ChaseType)
        {
            var appended = InferType(add.Value);

            // ★★ A NUMBER is that character's CODE POINT, and this is the only type in the
            // language where that reading is available — a chase holds characters, stored as code
            // points, so naming one by its number is naming the element rather than converting
            // anything. It is not an overload of Insert with a second meaning: it is the second
            // literal form a character has, the way a text of length one is the first.
            //
            // ⚠ The digits reading stays sayable and stays EXPLICIT: `Insert 27 converted to text
            // into out` appends '2' and '7'. Nothing here converts silently, and `Insert` never
            // has — `Insert 27 into <series of text>` is refused, so no reader arrives expecting it
            // to stringify.
            if (appended == CufetType.Number)
            {
                CheckLiteralCodePoint(add.Value, add.Line, add.Column);
                return;
            }

            if (appended != null && appended != CufetType.Text)
                throw TypeError(
                    $"{FormatExpr(add.Series)} holds characters",
                    "A chase is a buffer of characters, so what goes in is a text or a code point",
                    add.Line, add.Column,
                    $"insert a {FormatType(appended)} into a chase",
                    "Convert it first: '<value> converted to text'.");
            return;
        }

        if (containerType is not SeriesType seriesType)
            throw TypeError(
                $"{SaidOr(add.Series, "this")} is {OneOf(containerType)}, not a series",
                null,
                add.Line, add.Column,
                "insert into it",
                "Only a series, a chase or a set can be the target of 'Insert ... into'.");

        var valueType = InferType(add.Value);
        if (valueType != null && !IsAssignable(seriesType.ElementType, valueType))
            throw TypeError(
                $"{FormatExpr(add.Series)} holds {FormatTypePlural(seriesType.ElementType)}",
                $"It is a series of {FormatTypePlural(seriesType.ElementType)}, so it can only accept {FormatTypePlural(seriesType.ElementType)}",
                add.Line, add.Column,
                $"add a {FormatType(valueType)} value to it",
                $"Change the value to a {FormatType(seriesType.ElementType)}, or define a separate series that holds {FormatTypePlural(valueType)}.");

        CheckRegionStore(add.Value, valueType, add.Series, add.Line, add.Column,
            $"put a value in a series that lasts longer than the value does");
        add.EscapeToDepth = EscapeDepthFor(add.Value, valueType, ContainerDepthOf(add.Series));
        NoteHomeCopy(add.Series, add.Value, valueType, add.EscapeToDepth, depth => add.EscapeToDepth = depth);
    }

    /// <summary>
    /// Refuses a WRITTEN-OUT code point that is not one — the same treatment a literal descending
    /// range gets, and for the same reason.
    /// </summary>
    /// <remarks>
    /// ★ Only when the value is written out. A computed one has nothing to refuse here and raises
    /// where it is evaluated; catching the literal is what turns a typo into a message instead of
    /// a surprise. ⚠ A lone surrogate is not a character — it is half of one — so it belongs in
    /// this list beside the out-of-range values rather than being quietly encoded.
    /// </remarks>
    private void CheckLiteralCodePoint(IExpression value, int line, int column)
    {
        if (TryGetLiteralNumber(value) is not { } point) return;

        if (point != decimal.Truncate(point))
            throw TypeError(
                $"'{point}' is not a code point, because it is not a whole number",
                "A code point counts characters, so it has no fractional part",
                line, column,
                "insert a fractional number as a character",
                "Write a whole number, or '<value> converted to text' for the digits.");

        // ⚠ The bound is written in HEX deliberately. `SourceMap.Rewrite` turns any run of six or
        // more digits in a finished message back into a local line number, on the assumption that
        // such a number came from a loaded book — so a bare `1114111` in this prose is a candidate
        // for being silently rewritten into something meaningless. The offending value still has
        // to be echoed, but there is no reason to put a second one beside it.
        if (point < 0 || point > 0x10FFFF)
            throw TypeError(
                $"'{point}' is outside the range of a code point",
                "Code points run from 0 to U+10FFFF",
                line, column,
                "insert a number outside that range as a character",
                "Write a code point in range, or '<value> converted to text' for the digits.");

        if (point >= 0xD800 && point <= 0xDFFF)
            throw TypeError(
                $"'{point}' is half of a character, not one",
                "The values from 55296 to 57343 are surrogates — they only mean anything in pairs",
                line, column,
                "insert a surrogate as a character",
                "Write the code point of the character itself; a character beyond U+FFFF has one.");
    }

    private void CheckSeriesRemoveValue(SeriesRemoveValueStatement removeVal)
    {
        var containerType = InferType(removeVal.Series);
        if (containerType == null) return;

        // Map remove: "remove key from map" — key must match map's key type.
        if (containerType is MapType mapType)
        {
            var keyType = InferType(removeVal.Value);
            if (keyType != null && !IsAssignable(mapType.KeyType, keyType))
                throw TypeError(
                    $"{FormatExpr(removeVal.Series)} uses {FormatType(mapType.KeyType)} keys",
                    $"It is a map from {FormatType(mapType.KeyType)} to {FormatType(mapType.ValueType)}",
                    removeVal.Line, removeVal.Column,
                    $"remove using a {FormatType(keyType)} key",
                    $"Keys in this map are {FormatTypePlural(mapType.KeyType)}.");
            return;
        }

        // ⚠ A chase holds characters, so removing one by value takes a TEXT — and that it must be
        // exactly one character is a run-time refusal, for the same reason setting a position is:
        // a text's length is not known until it exists. This mirrors CheckSeriesSet deliberately.
        if (containerType is ChaseType)
        {
            var removing = InferType(removeVal.Value);
            if (removing != null && removing != CufetType.Text)
                throw TypeError(
                    $"{FormatExpr(removeVal.Series)} holds characters",
                    "A chase holds characters, so only a one-character text can be removed from it",
                    removeVal.Line, removeVal.Column,
                    $"remove a {FormatType(removing)} from it",
                    "Remove a one-character text, as in 'Remove \",\" from <chase>'.");
            return;
        }

        if (containerType is not SeriesType seriesType)
            throw TypeError(
                $"{SaidOr(removeVal.Series, "this")} is {OneOf(containerType)}, not a series, chase or map",
                null,
                removeVal.Line, removeVal.Column,
                "remove from it",
                "Only a series, a chase or a map can be the target of 'Remove ... from'.");

        var valueType = InferType(removeVal.Value);
        // The rule `Insert` follows: whatever could have gone in can be named to take it out. It asked
        // for the element type exactly, which no value in a catalog or a series of voidables is.
        if (valueType != null && !IsAssignable(seriesType.ElementType, valueType))
            throw TypeError(
                $"{FormatExpr(removeVal.Series)} holds {FormatTypePlural(seriesType.ElementType)}",
                $"It is a series of {FormatTypePlural(seriesType.ElementType)}, so only {FormatTypePlural(seriesType.ElementType)} can be removed from it",
                removeVal.Line, removeVal.Column,
                $"remove a {FormatType(valueType)} value from it",
                $"Make sure the value you're removing is a {FormatType(seriesType.ElementType)}.");
    }

    private void CheckSeriesSet(SeriesSetStatement seriesSet)
    {
        if (seriesSet.Index != null) CheckIndex(seriesSet.Index, seriesSet.Line, seriesSet.Column);
        var containerType = InferType(seriesSet.Series);
        if (containerType == null) return;

        // ⚠ A chase holds characters, so setting one takes a text — and that it must be exactly
        // ONE character is a run-time refusal, because a text's length is not known until it
        // exists. Taking the first character and dropping the rest would be the silent resolution
        // this language refuses everywhere else.
        if (containerType is ChaseType)
        {
            var setTo = InferType(seriesSet.Value);
            if (setTo != null && setTo != CufetType.Text)
                throw TypeError(
                    $"{FormatExpr(seriesSet.Series)} holds characters",
                    "A chase is a buffer of characters, so a position can only be set to text",
                    seriesSet.Line, seriesSet.Column,
                    $"set a position to a {FormatType(setTo)} value",
                    "Convert it first: '<value> converted to text'.");
            return;
        }

        if (containerType is SeriesType seriesType)
        {
            var valueType = InferType(seriesSet.Value);
            if (valueType != null && !IsAssignable(seriesType.ElementType, valueType))   // the rule `Insert` follows
                throw TypeError(
                    $"{FormatExpr(seriesSet.Series)} holds {FormatTypePlural(seriesType.ElementType)}",
                    $"It is a series of {FormatTypePlural(seriesType.ElementType)}, so its items can only be set to {FormatTypePlural(seriesType.ElementType)}",
                    seriesSet.Line, seriesSet.Column,
                    $"set an item to a {FormatType(valueType)} value",
                    $"Change the new value to a {FormatType(seriesType.ElementType)}.");
            CheckRegionStore(seriesSet.Value, valueType, seriesSet.Series, seriesSet.Line, seriesSet.Column,
                $"set an item in a series to a value that ends too soon");
            // ⚠ Setting an item copies an escaping value as inserting one does. It did not: a text
            // made in a rabbit and set into an outer series was read after `Done.` had freed it
            // (docs/SOUNDNESS.md, `text-1`).
            seriesSet.EscapeToDepth = EscapeDepthFor(seriesSet.Value, valueType, ContainerDepthOf(seriesSet.Series));
            NoteHomeCopy(seriesSet.Series, seriesSet.Value, valueType, seriesSet.EscapeToDepth, depth => seriesSet.EscapeToDepth = depth);
            return;
        }

        if (containerType is ObjectType ot)
        {
            if (seriesSet.Index == null)
                throw TypeError(
                    "'last' doesn't work on objects",
                    null, seriesSet.Line, seriesSet.Column,
                    "use 'last' on an object",
                    "Use a position like 'the first of ...' or a field name like 'alice's name'.");

            if (seriesSet.Index is NumberLiteral { Value: var ov })
            {
                var idx     = WholeNumbers.Of(ov);
                var display = FormatExpr(seriesSet.Series);
                var allPos  = GetAllPositionalTypes(ot);
                if (idx < 1 || idx > allPos.Count)
                    throw TypeError(
                        allPos.Count == 0
                            ? $"{display} has no positional fields"
                            : $"{display} has {Counted(allPos.Count, "field")} by position — there is no position {idx}",
                        null, seriesSet.Line, seriesSet.Column,
                        $"set position {idx}",
                        allPos.Count == 0
                            ? "Set its fields by name instead."
                            : $"Positions run 1 through {allPos.Count}.");

                var fieldType = allPos[(int)idx - 1];
                var valueType = InferType(seriesSet.Value);
                if (valueType != null && valueType != fieldType)
                    throw TypeError(
                        $"position {idx} of {display} holds a {FormatType(fieldType)}, not a {FormatType(valueType)}",
                        null, seriesSet.Line, seriesSet.Column,
                        $"set position {idx} to a {FormatType(valueType)}",
                        $"Position {idx} has type {FormatType(fieldType)}.");
            }
            else if (GetAllPositionalTypes(ot) is { Count: > 0 } objectPositions)
                RequireFitsEveryPosition(objectPositions, seriesSet);
            return;
        }

        if (containerType is RecordType rt)
        {
            if (seriesSet.Index == null)
                throw TypeError(
                    "'last' doesn't work on records",
                    null, seriesSet.Line, seriesSet.Column,
                    "use 'last' on a record",
                    "Use a position like 'the first of ...' or a field name like 'the city of ...'.");

            if (seriesSet.Index is NumberLiteral { Value: var v })
            {
                var idx = WholeNumbers.Of(v);
                var display = FormatExpr(seriesSet.Series);
                if (idx < 1 || idx > rt.PositionalTypes.Count)
                    throw TypeError(
                        rt.PositionalTypes.Count == 0
                            ? $"{display} has no positional fields"
                            : $"{display} has {Counted(rt.PositionalTypes.Count, "field")} by position — there is no position {idx}",
                        null, seriesSet.Line, seriesSet.Column,
                        $"set position {idx}",
                        rt.PositionalTypes.Count == 0
                            ? "Set its fields by name instead."
                            : $"Positions run 1 through {rt.PositionalTypes.Count}.");

                var fieldType = rt.PositionalTypes[(int)idx - 1];
                var valueType = InferType(seriesSet.Value);
                if (valueType != null && valueType != fieldType)
                    throw TypeError(
                        $"position {idx} of {display} holds a {FormatType(fieldType)}, not a {FormatType(valueType)}",
                        null, seriesSet.Line, seriesSet.Column,
                        $"set position {idx} to a {FormatType(valueType)}",
                        $"Position {idx} has type {FormatType(fieldType)}.");
            }
            else if (rt.PositionalTypes.Count > 0)
                RequireFitsEveryPosition(rt.PositionalTypes, seriesSet);
            return;
        }

        throw TypeError(
            $"{SaidOr(seriesSet.Series, "this")} is {OneOf(containerType)}, not a series, object, or record",
            null,
            seriesSet.Line, seriesSet.Column,
            "set an item in it",
            "Only a series, chase, object, or record can be the target of 'item N of ... becomes'.");
    }

    private void CheckSeriesRemoveAt(SeriesRemoveAtStatement removeAt)
    {
        if (removeAt.Index != null) CheckIndex(removeAt.Index, removeAt.Line, removeAt.Column);
        var containerType = InferType(removeAt.Series);
        if (containerType == null) return;
        // A chase removes by position exactly as a series does — it is the collection convention,
        // and a buffer you cannot take a character out of is not mutable in any useful sense.
        if (containerType is ChaseType) return;
        if (containerType is not SeriesType)
            throw TypeError(
                $"{SaidOr(removeAt.Series, "this")} is {OneOf(containerType)}, not a series",
                null,
                removeAt.Line, removeAt.Column,
                "remove an item from it",
                "Only a series or a chase can be the target of 'Remove first/last/item N from'.");
    }

    private CufetType InferSeriesLiteral(SeriesLiteral lit)
    {
        // When the annotation is a union type, elements don't need to be homogeneous —
        // check each element is assignable to the union instead.
        if (lit.Annotation is UnionType unionAnnotation)
        {
            foreach (var elem in lit.Elements)
            {
                var elemType = InferType(elem);
                if (elemType != null && !IsAssignable(unionAnnotation, elemType))
                    throw TypeError(
                        $"this item doesn't fit in a {FormatType(unionAnnotation)} collection",
                        $"{Capital(OneOf(elemType))} is not one of the allowed types",
                        lit.Line, lit.Column,
                        $"add a {FormatType(elemType)} item",
                        $"Only {FormatType(unionAnnotation)} values are allowed in this collection.");
            }
            return new SeriesType(unionAnnotation);
        }

        CufetType? inferred = null;
        for (int i = 0; i < lit.Elements.Count; i++)
        {
            var elemType = InferType(lit.Elements[i]);
            if (elemType == null) continue;
            if (inferred == null)
            {
                inferred = elemType;
            }
            else if (inferred != elemType)
            {
                throw TypeError(
                    "every item in a series must be the same type",
                    $"The first item is a {FormatType(inferred)}, so all items must be {FormatTypePlural(inferred)}",
                    lit.Line, lit.Column,
                    $"make item {i + 1} a {FormatType(elemType)}",
                    $"Remove the mismatched item, or define two separate series — one for {FormatTypePlural(inferred)} and one for {FormatTypePlural(elemType)}.");
            }
        }

        if (lit.Annotation != null)
        {
            // ⚠ A name a pulled module CARRIES lives at a lifted name, so an annotation taken as
            // written compares a short name against elements that resolved to the long one, and
            // refuses a series of exactly the right thing.
            //
            // `matrix` hid this: the parser produces MatrixType.Instance directly, so the one
            // book-introduced type there has ever been needed no resolution here.
            //
            // ⚠⚠ ONLY names that are scoped RIGHT NOW, and through the substitution walk rather
            // than ResolveParamType — which THROWS on a generic blank. A template body is checked
            // with `element` still unfilled, so resolving every annotation refused every generic
            // that annotates a series, and `Collections_Unique_NoDuplicates` went with it.
            var annotation = AstRebuilder.SubstituteDeep(lit.Annotation, leaf =>
                leaf is ObjectType o && !_objectDefs.ContainsKey(o.Name)
                && TryLookupScopedType(o.Name, out var scoped) ? scoped : leaf);

            // ⚠ Written BACK, not just used here. The compiler re-derives types from the AST rather
            // than from this pass, so a resolution kept locally leaves the back end looking up a
            // name that was never declared — it crashed on the short name of a carried type.
            if (!ReferenceEquals(annotation, lit.Annotation)) lit.Annotation = annotation;

            if (inferred != null && inferred != annotation)
                throw TypeError(
                    $"you said this is a series of {FormatTypePlural(annotation)}",
                    $"That annotation fixes the element type as {FormatType(annotation)}",
                    lit.Line, lit.Column,
                    $"put a {FormatType(inferred)} item in it",
                    "Fix the annotation to match the elements, or change the elements to match the annotation.");
            return new SeriesType(annotation);
        }

        if (inferred == null)
            throw TypeError(
                "an empty series has no items to infer its type from",
                null,
                lit.Line, lit.Column,
                "define an empty series without saying what type of items it will hold",
                "Declare the element type: 'a series of numbers', 'a series of text', or 'a series of facts'.");

        return new SeriesType(inferred);
    }

    // ★ Ruled 2026-11-29. A position that is not written as a number could be any of them, so what
    // it reads is any of their types: the one type when they share it, a union of them otherwise,
    // narrowed like any other union. It was "type unknown", which `State` printed and nothing else
    // could use — and the compiler refused.
    private CufetType AnyPosition(IReadOnlyList<CufetType> positions) =>
        positions.Skip(1).Aggregate(positions[0], Joined);

    // ★ Ruled with it: a value stored at such a position must fit EVERY position, since the checker
    // cannot say which one it lands in. Nothing checked it, and `The item n of car becomes "b".`
    // put a text into a number field (2026-11-29 sweep).
    private void RequireFitsEveryPosition(IReadOnlyList<CufetType> positions, SeriesSetStatement set)
    {
        var valueType = InferType(set.Value);
        if (valueType == null) return;
        var misfit = positions.FirstOrDefault(p => !IsAssignable(p, valueType));
        if (misfit == null) return;
        throw TypeError(
            $"a position of {FormatExpr(set.Series)} holds a {FormatType(misfit)}, and a {FormatType(valueType)} cannot go there",
            "The position is worked out when the program runs, so what is stored must fit every position",
            set.Line, set.Column,
            $"set a position chosen at run time to a {FormatType(valueType)}",
            "Write the position as a number ('the first of …', 'item 2 of …') so the checker knows which field it is.");
    }

    private CufetType? InferSeriesAccess(SeriesAccess acc)
    {
        var item = InferItem(acc);
        CheckPosition(acc.Index, acc.Line, acc.Column);
        return item;
    }

    private CufetType? InferItem(SeriesAccess acc)
    {
        if (acc.Index != null) CheckIndex(acc.Index, acc.Line, acc.Column);
        var targetType = InferType(acc.Target);
        if (targetType == null) return null;

        if (targetType is SeriesType st) return st.ElementType;

        // ★★ A character out of a buffer is a one-character TEXT, because the language has no
        // separate character type — `the characters from n to n of` already answers text, and a
        // second spelling for the same idea would be the parity this type exists to avoid.
        if (targetType is ChaseType) return CufetType.Text;

        if (targetType is RecordType rt)
        {
            if (acc.Index == null) // "last" — not meaningful for records
                throw TypeError(
                    $"'last' doesn't work on records",
                    null, acc.Line, acc.Column,
                    "use 'last' on a record",
                    "Use a position like 'the first of ...' or a field name like 'the city of ...'.");
            if (acc.Index is NumberLiteral { Value: var v })
            {
                var idx = WholeNumbers.Of(v);
                var displayName = acc.Target is VariableReference vr ? $"'{vr.Name}'" : "this record";
                if (idx < 1 || idx > rt.PositionalTypes.Count)
                    throw TypeError(
                        rt.PositionalTypes.Count == 0
                            ? $"{displayName} has no positional fields"
                            : $"{displayName} has {Counted(rt.PositionalTypes.Count, "field")} by position — there is no position {idx}",
                        null, acc.Line, acc.Column,
                        $"access position {idx}",
                        rt.PositionalTypes.Count == 0
                            ? "Access its fields by name instead."
                            : $"Positions run 1 through {rt.PositionalTypes.Count}.");
                return rt.PositionalTypes[(int)idx - 1];
            }
            if (rt.PositionalTypes.Count == 0)
                throw TypeError(
                    $"{(acc.Target is VariableReference held ? $"'{held.Name}'" : "this record")} has no positional fields",
                    null, acc.Line, acc.Column,
                    "access an item by position",
                    "Access its fields by name instead.");
            return AnyPosition(rt.PositionalTypes);
        }

        if (targetType is ObjectType ot)
        {
            if (acc.Index == null)
                throw TypeError(
                    $"'last' doesn't work on objects",
                    null, acc.Line, acc.Column,
                    "use 'last' on an object",
                    "Use a position like 'the first of ...' or a field name like 'the city of ...'.");
            if (acc.Index is NumberLiteral { Value: var v })
            {
                var idx = WholeNumbers.Of(v);
                var allPos = GetAllPositionalTypes(ot);
                if (idx < 1 || idx > allPos.Count)
                    throw TypeError(
                        allPos.Count == 0
                            ? $"'{ot.Name}' has no positional fields"
                            : $"'{ot.Name}' has {Counted(allPos.Count, "field")} by position — there is no position {idx}",
                        null, acc.Line, acc.Column,
                        $"access position {idx}",
                        allPos.Count == 0
                            ? "Access its fields by name instead."
                            : $"Positions run 1 through {allPos.Count}.");
                return allPos[(int)idx - 1];
            }
            if (GetAllPositionalTypes(ot).Count == 0)
                throw TypeError(
                    $"'{ot.Name}' has no positional fields",
                    null, acc.Line, acc.Column,
                    "access an item by position",
                    "Access its fields by name instead.");
            return AnyPosition(GetAllPositionalTypes(ot));
        }

        // ★ A position is a field without a name, and a named field is refused through an interface,
        // whatever object is behind it. One line could hold a number for one caller and a text for
        // the next, so it has no type to give; narrowing to the object says which.
        if (targetType is InterfaceType)
            throw TypeError(
                $"{SaidOr(acc.Target, "this")} is {OneOf(targetType)}, and an interface has no positions",
                null, acc.Line, acc.Column, "take an item from it by position",
                acc.Target is VariableReference { Name: var held }
                    ? $"Check what it is first: 'If {held} is a <type>:'."
                    : "Check what it is first: 'Judge …, where it is:' with an arm for 'A <type>'.");

        // ⚠⚠ Everything else fell through to `null` — "type unknown" — so `item 1 of 5` CHECKED CLEAN
        // and died when it ran, with "Expected a series on line N" (found 2026-11-23, auditing the
        // checker's messages; REFERENCE had promised this refusal all along).
        throw NotASeries(acc.Target, targetType, "take an item from it by position",
            targetType switch
            {
                TextType   => $"For the characters of a text, use 'the characters from 1 to 1 of {SaidOr(acc.Target, "the text")}'.",
                MapType    => $"For a map, use 'the entry for <key> in {SaidOr(acc.Target, "the map")}'.",
                SetType    => "A set has no first or last. Go through it with 'For each'.",
                MatrixType => $"For a matrix, use 'the item at (<row>, <column>) of {SaidOr(acc.Target, "the matrix")}'.",
                _          => "Only a series, a chase, a record or an object has items by position.",
            },
            t => t is SeriesType or ChaseType or RecordType or ObjectType, acc.Line, acc.Column);
    }

    /// <summary>
    /// Something that is not a series where one is needed: its own refusal when it might be void or
    /// is a union that could be one, else what it is.
    /// </summary>
    /// <param name="fits">The types this place takes, for telling which void or union would do.</param>
    private static TypeException NotASeries(
        IExpression expr, CufetType type, string action, string fix, Func<CufetType, bool> fits, int line, int col)
    {
        if (type is VoidableType { Inner: var inner } && fits(inner))
            return VoidableMisuse(expr, "void has no items", action, $"'({Defaulted(expr, inner)})'", line, col);
        if (type is UnionType { Cases: { } cases } && cases.FirstOrDefault(fits) is { } wanted)
            return TypeError($"{SaidOr(expr, "this")} is {OneOf(type)}, and which of those it holds is not known yet",
                null, line, col, action, UnionNarrowingFix(expr, type, wanted) ?? fix);
        return TypeError($"{SaidOr(expr, "this")} is {OneOf(type)}, not a series", null, line, col, action, fix);
    }

    /// <summary>An expression quoted back, or `instead` for one not worth quoting.</summary>
    private static string SaidOr(IExpression expr, string instead) =>
        FormatExpr(expr) is var said && said.Contains("<expression>") ? instead : said;

    private static string Capital(string words) => char.ToUpperInvariant(words[0]) + words[1..];

    /// <summary>`a number`, `an address`; `bits` and `void` take no article.</summary>
    private static string OneOf(CufetType type)
    {
        var name = FormatType(type);
        return type is BitsType or VoidType ? name : ("aeiou".Contains(name[0]) ? "an " : "a ") + name;
    }

    private CufetType InferSeriesLength(SeriesLength sl)
    {
        var containerType = InferType(sl.Series);
        if (containerType is RecordType)
            throw TypeError(
                $"'the number of' works on series, not records",
                null, sl.Line, sl.Column,
                $"get the number of items in {FormatExpr(sl.Series)} (a record)",
                "Records don't have a length. Access individual fields by name or position.");

        // ⚠ A map and a text each have their OWN word for this, and both used to fall through here
        // to a RUNTIME exception — "Expected a series for 'the number of'", thrown from the
        // evaluator with no line of the writer's program in it. The reverse direction has said the
        // helpful thing all along: `the size of <series>` is a check-time error that names
        // `the number of`. This is that sentence, pointed back the other way.
        // ★ A SET COUNTS with `the number of`, the series spelling rather than the map's `the size
        // of`. A set reads as a collection of things, which is what `the number of` is for — the
        // map underneath it is storage, not what the writer is talking about.
        if (containerType is SetType) return new NumberType();

        if (containerType is MapType)
            throw TypeError(
                "'the number of' works on series, not maps",
                null, sl.Line, sl.Column,
                $"get the number of entries in {FormatExpr(sl.Series)} (a map)",
                "For maps, use 'the size of'. For text, use 'the length of'.");

        if (containerType is TextType)
            throw TypeError(
                "'the number of' works on series, not text",
                null, sl.Line, sl.Column,
                $"get the number of characters in {FormatExpr(sl.Series)} (a text)",
                "For text, use 'the length of'. For maps, use 'the size of'.");

        // ⚠ The same fall-through as an item's (above): `the number of 5` checked clean, died when it
        // ran, and made the compiler write C that gcc rejects.
        if (containerType is not (null or SeriesType or ChaseType))
            throw NotASeries(sl.Series, containerType, "count its items",
                "Only a series, a chase or a set can be counted with 'the number of'.",
                t => t is SeriesType or ChaseType or SetType, sl.Line, sl.Column);

        return CufetType.Number;
    }

    private CufetType InferRangeExpr(RangeExpression re)
    {
        var startType = InferType(re.Start);
        var endType   = InferType(re.End);

        if (startType != null && startType != CufetType.Number)
            throw TypeError(
                "range start must be a number",
                null,
                re.Line, re.Column,
                $"use a {FormatType(startType)} as the start of a range",
                "Both ends of a range must be numbers. For example: range 1 to 100.");

        if (endType != null && endType != CufetType.Number)
            throw TypeError(
                "range end must be a number",
                null,
                re.Line, re.Column,
                $"use a {FormatType(endType)} as the end of a range",
                "Both ends of a range must be numbers. For example: range 1 to 100.");

        // ⚠⚠ A range whose ends are both WRITTEN OUT and which ends below where it starts is
        // refused, and the refusal exists because the change that made it empty is a BREAKING one.
        // Direction used to be inferred from operand order; now `range 100 to 1` is empty. A
        // program relying on the old reading would silently stop looping, which is the worst way
        // for a change to arrive — so where the fault is visible on the line, it is said out loud.
        //
        // ★ Only when both ends are literals. With a computed end there is nothing to refuse and
        // empty is the right answer: `range 1 to the number of xs` over an empty series should do
        // nothing, which is exactly the trap this whole change removes.
        if (TryGetLiteralNumber(re.Start) is { } litStart && TryGetLiteralNumber(re.End) is { } litEnd
            && litEnd < litStart)
            throw TypeError(
                $"'range {litStart:0.############} to {litEnd:0.############}' is empty, because it ends below where it starts",
                "A range counts up; it does not turn around when the end is lower",
                re.Line, re.Column,
                "count down by writing the ends the other way round",
                $"Write 'range {litEnd:0.############} to {litStart:0.############} sorted in reverse' "
              + "for the numbers in descending order.");

        if (re.Step != null)
        {
            var stepType = InferType(re.Step);
            if (stepType != null && stepType != CufetType.Number)
                throw TypeError(
                    "range step must be a number",
                    null,
                    re.Line, re.Column,
                    $"count by a {FormatType(stepType)}",
                    "The step in 'counting by <step>' must be a number. For example: range 1 to 10 counting by 2.");

            var literalStep = TryGetLiteralNumber(re.Step);
            if (literalStep == 0)
                throw TypeError(
                    "'counting by 0' never makes progress",
                    null,
                    re.Line, re.Column,
                    "count by 0",
                    "Use a step greater than 0. A range counts up; the step only says by how much.");
            if (literalStep < 0)
                throw TypeError(
                    "the step in 'counting by' must be positive",
                    null,
                    re.Line, re.Column,
                    $"count by {literalStep}",
                    // ⚠⚠ This advice USED TO READ "Use a positive step, e.g. 'range 10 to 1
                    // counting by 2' already descends." It recommended a line that is now REFUSED
                    // — the literal check above rejects it — so the checker was telling the
                    // programmer to write something the checker rejects. A message is a summary of
                    // the rules, and it outlived them.
                    "A range counts up, so there is no direction for a sign to set. Use a positive step, and reverse the range if you want the numbers in descending order.");
        }

        return new SeriesType(CufetType.Number);
    }

    // Returns the literal numeric value of a number literal or a negated number literal
    // (e.g. NumberLiteral(2) or UnaryExpression(Minus, NumberLiteral(2))), else null.
    private static decimal? TryGetLiteralNumber(IExpression expr) => expr switch
    {
        NumberLiteral nl => nl.Value,
        UnaryExpression { Op: TokenType.Minus, Operand: NumberLiteral nl } => -nl.Value,
        _ => null,
    };
}
