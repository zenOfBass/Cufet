using Cufet.Lexer;

namespace Cufet.Interpreter;

public sealed partial class TypeChecker
{
    // ── Books (bundled standard-library modules) ──────────────────────────────

    private static readonly Dictionary<string, BookType> BuiltinBooks = BuildBuiltinBooks();

    /// <summary>Every bundled book and its NATIVE members, for the documentation check.</summary>
    /// <remarks>
    /// ★ `internal`, not public: this is not language surface, it is the one table
    /// `BookDocumentationTests` reads so the check cannot re-derive a second answer to "what does
    /// this book hand out". ⚠ The CUFET-layer members are not here — they live in the prelude's
    /// object definition and are read from a checked program, which is the only place they exist.
    /// </remarks>
    internal static IReadOnlyDictionary<string, BookType> BundledBooks => BuiltinBooks;

    private static Dictionary<string, BookType> BuildBuiltinBooks()
    {
        var books = new Dictionary<string, BookType>(StringComparer.OrdinalIgnoreCase);

        // math book — ★ nothing native left. Every member is written in Cufet
        // (Prelude/math.cufe), including the transcendentals, which are computed on the decimal
        // itself rather than through a double. The book still exists as a NAME so that `Pull
        // math.` resolves and its Cufet layer is found under it.
        books["math"] = new BookType("math", []);

        // collections book — its members all live in the Cufet layer (Prelude/collections.cufe)
        // now; the native side introduces the `matrix` TYPE and nothing else.
        var collectionsTypes = new Dictionary<string, CufetType>(StringComparer.OrdinalIgnoreCase)
        {
            ["matrix"] = MatrixType.Instance,
            ["chase"]  = ChaseType.Instance,
        };
        books["collections"] = new BookType("collections", [], collectionsTypes);

        // blueprints book — pulling it is how a file declares that it IS a build description,
        // which is what lets `cufet build` refuse one that does not.
        //
        // ★★ It introduces `step`, and that is a NAME FOR A SHAPE rather than a new type. A step
        // is still an ordinary structural record — `a record with (the name …, …)` builds one, and
        // the longhand `records like (…)` spelling remains exactly interchangeable with it —
        // so neither backend learns anything and nothing crosses the book boundary. What it saves
        // is a writer spelling the same four fields out twice in every blueprint.
        //
        // ★★ Its ONE member is native, and deliberately so where `math` and `collections` migrated
        // the other way. A checksum runs over every input on every build, so the cost lands on each
        // build rather than only when a program reaches for it — the trade `regex.cufe` and
        // `math.cufe` make does not carry across.
        //
        // ⚠ Native is NOT the same as platform-provided. The rule this entry owes — *the algorithm
        // must be NAMED by the language, not whatever the platform provides* — is a rule against
        // DELEGATING, and comes from .NET casing turning out to be ICU-backed and per-machine.
        // FNV-1a is written out on both sides and pinned to published vectors, so neither backend
        // is graded by the other.
        //
        // ★ It takes the PATH, not the contents, so a byte never crosses into Cufet — which is why
        // the language needs no byte type and no byte-reading surface to hash a binary.
        var textSeries = new SeriesType(CufetType.Text);
        var blueprintTypes = new Dictionary<string, CufetType>(StringComparer.OrdinalIgnoreCase)
        {
            ["step"] = new RecordType([],
            [
                ("name",  CufetType.Text),
                ("needs", textSeries),
                ("makes", textSeries),
                ("runs",  textSeries),
            ]),

            // ★★ A PIN: one book this project depends on, held at one commit. Same treatment
            // as `step` and for the same reason — a name for a SHAPE, so a blueprint does not
            // spell three fields out for every dependency, and nothing crosses the book boundary.
            //
            // ★ Three fields, and a version string is deliberately not a fourth: it would be
            // a second name for the commit, and two names for one thing is the failure this project
            // keeps catching. `source` is what `git` is handed; `commit` is what it is asked for.
            //
            // ⚠ A SHA rather than a content checksum, and the two are not interchangeable.
            // MEASURED: this repo has `core.autocrlf=true` and no `.gitattributes`, so a clone
            // rewrites line endings on checkout and a fetched book's BYTES differ from the
            // publisher's. A sha names the commit rather than the working tree, so git guarantees it
            // whatever the checkout does.
            ["pin"] = new RecordType([],
            [
                ("name",   CufetType.Text),
                ("source", CufetType.Text),
                ("commit", CufetType.Text),
            ]),
        };
        books["blueprints"] = new BookType("blueprints",
        [
            ("checksum", new FunctionType([CufetType.Text], new VoidableType(CufetType.Bits))),
        ], blueprintTypes);

        // chance book — effectful randomness (stateful global RNG).
        // Functions are NOT registered here as book members because they use natural-language
        // surface syntax (RandomNumber/RandomItem/RandomlyShuffled/RandomGuess AST nodes) rather
        // than the cast-book's-member-on dispatch path.
        books["chance"] = new BookType("chance", []);

        // Language books — the tag you pull to write foreign source at all. No members, and never
        // any: a book on a LANGUAGE is not a library of anything, and a collection of ready-made
        // axioms would be an ordinary module. See TypeChecker.Foreign.
        foreach (var language in LanguageBookNames())
            books[language] = new BookType(language, []);

        return books;
    }

    // Returns true when any variable in scope has type BookType("chance") — i.e. chance is pulled
    // under any local alias. Used to validate all chance-book expressions.
    private bool IsChancePulled()
    {
        // ⚠ By NAME, over either shape. A pulled book binds at its Cufet layer (an ObjectType)
        // now, so looking only for a BookType found nothing and every `a random number` refused
        // itself. The BookType arm stays for a book with no layer, which is a state the prelude
        // no longer produces but the checker should not depend on.
        for (int i = _scopes.Count - 1; i >= 0; i--)
            foreach (var info in _scopes[i].Values)
                if (info.Type is BookType { Name: var bookName } && IsChanceName(bookName)) return true;
                else if (info.Type is ObjectType { Name: var objName } && IsChanceName(objName)) return true;
        return false;
    }

    private void RequireChancePulled(int line, int col, string construct)
    {
        if (!IsChancePulled())
            throw TypeError(
                $"the chance book is not in scope",
                null, line, col,
                $"use '{construct}' without pulling the chance book",
                "Add 'Pull a book on chance.' before this line.");
    }

    // ── Chance book — type inference ─────────────────────────────────────────────

    private CufetType InferRandomNumber(RandomNumber rn)
    {
        RequireChancePulled(rn.Line, rn.Column, "a random number from ... to ...");
        var lowType = InferType(rn.Low);
        if (lowType != null && lowType != CufetType.Number)
            throw TypeError(
                $"the lower bound of a random number range must be a number, but found a {FormatType(lowType)}",
                null, rn.Line, rn.Column,
                $"use a {FormatType(lowType)} as a range bound",
                "Use numbers for both bounds (e.g. 'a random number from 1 to 6').");
        var highType = InferType(rn.High);
        if (highType != null && highType != CufetType.Number)
            throw TypeError(
                $"the upper bound of a random number range must be a number, but found a {FormatType(highType)}",
                null, rn.Line, rn.Column,
                $"use a {FormatType(highType)} as a range bound",
                "Use numbers for both bounds (e.g. 'a random number from 1 to 6').");
        return CufetType.Number;
    }

    private CufetType InferRandomItem(RandomItem ri)
    {
        RequireChancePulled(ri.Line, ri.Column, "a random item from ...");
        var seriesType = InferType(ri.Series);
        if (seriesType == null) return new VoidableType(CufetType.Number); // can't infer — fall back
        if (seriesType is SeriesType st) return new VoidableType(st.ElementType);
        throw TypeError(
            $"'a random item from' requires a series, but found a {FormatType(seriesType)}",
            null, ri.Line, ri.Column,
            $"pick a random item from a {FormatType(seriesType)}",
            "'a random item from' works on any series or catalog.");
    }

    private CufetType InferRandomlyShuffled(RandomlyShuffled rs)
    {
        RequireChancePulled(rs.Line, rs.Column, "randomly shuffled ...");
        var seriesType = InferType(rs.Series);
        if (seriesType == null) return new SeriesType(CufetType.Number); // fallback
        if (seriesType is SeriesType) return seriesType; // same series type (element-type-preserving)
        throw TypeError(
            $"'randomly shuffled' requires a series, but found a {FormatType(seriesType)}",
            null, rs.Line, rs.Column,
            $"shuffle a {FormatType(seriesType)}",
            "'randomly shuffled' works on any series or catalog.");
    }

    private CufetType InferRandomGuess(RandomGuess rg)
    {
        RequireChancePulled(rg.Line, rg.Column, "a random guess");
        return CufetType.Fact;
    }

    private void CheckSeedChanceStatement(SeedChanceStatement ss)
    {
        RequireChancePulled(ss.Line, ss.Column, "Seed the chance with ...");
        var seedType = InferType(ss.Seed);
        if (seedType != null && seedType != CufetType.Number)
            throw TypeError(
                $"the seed must be a number, but found a {FormatType(seedType)}",
                null, ss.Line, ss.Column,
                $"seed chance with a {FormatType(seedType)}",
                "Use a whole number as the seed (e.g. 'Seed the chance with 42.').");
    }

    /// <summary>
    /// What `Pull &lt;name&gt;` found, or a refusal saying why it found nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// ★★ ONE question, asked of everything: <em>is this a module?</em> That is the whole content of
    /// the `module` interface, and asking it in one place is what stops the bundled books being a
    /// privileged category. They are not special because the checker has a branch for them; they are
    /// three modules that happen to ship in the box.
    /// </para>
    /// <para>
    /// A book conforms BY CONSTRUCTION rather than by declaration — there is no `Define object math`
    /// to hang a `with module` clause on, because a book's members are implemented natively rather
    /// than in Cufet. That is a difference in how a conformer is BUILT, not in what the contract
    /// asks, which is exactly the line the module design draws: the contract says "may be pulled",
    /// and everything past that is the conformer's own business.
    /// </para>
    /// </remarks>
    private CufetType ResolveModule(string name, PullStatement ps)
    {
        // ⚠ A rabbit reaches this only through `Pull a book on rabbit.` or `Pull rabbit as …`
        // routed as an ordinary module — and neither opens a REGION, which is the one thing
        // pulling a rabbit has to do. `Pull a rabbit.` is parsed into its own statement long
        // before here. So this path would hand back a rabbit standing on no ground; refuse it
        // rather than produce one.
        if (string.Equals(name, RabbitModuleName, StringComparison.OrdinalIgnoreCase))
            throw TypeError(
                "a rabbit isn't a book",
                "Pulling a rabbit opens its region, which the 'book on' spelling does not do",
                ps.Line, ps.Column,
                "pull a rabbit as though it were a book",
                "Write 'Pull a rabbit.' — or 'Pull a rabbit as <name>.' to give it a name.");

        if (BuiltinBooks.TryGetValue(name, out var bookType))
        {
            // ⚠ A BUNDLED BOOK IS PULLED AS A BOOK. `Pull math.` used to work, and was never a
            // decision — the general `Pull <module>` branch simply swallowed the name on its way
            // past, and a test then pinned the accident. A book is a library, not the writer's own
            // object, and the surface says which it is.
            if (!ps.ViaBookForm)
                throw TypeError(
                    $"'{name}' is a book, so it is pulled as one",
                    "The plain form is for a module you have one of; a book owns no lifetime, "
                    + "so it is consulted rather than held",
                    ps.Line, ps.Column,
                    $"pull '{name}' with the plain form",
                    $"Write 'Pull a book on {name}.' — or 'Pull books on {name}, and <other>.' "
                    + "for several at once.");

            // ★ Recorded so the book's Cufet layer can be DROPPED from the program when nothing
            // pulls it — see DropUnpulledLayers. A layer's members are reachable only through a
            // pull, so the pull sites are the whole reachability question, and the checker
            // already visits every one of them. No AST walk of our own, which is the point.
            //
            // ⚠⚠ Except the book's OWN pull of itself. A bundled book's helper is a free function,
            // and a free function reaches a module only where it is written — so `blueprints`'
            // staleness helpers pull `blueprints` around their own bodies to reach the native
            // `checksum`. That pull says what the BOOK needs, not what the PROGRAM asked for, and
            // recording it marked the book pulled everywhere and defeated the drop entirely.
            // ⚠ `_checkingBookLayer` is the same rule for the other shape a book's source takes: a
            // free helper is caught by the rename `_inPrelude` reads, a book's MODULE body by this.
            // No bundled book's module pulls anything today; both halves are here because the
            // reason covers both and only one of them was reachable when it was written.
            if (!_inPrelude && !_checkingBookLayer) _pulledBooks.Add(name);
            return bookType;
        }

        if (_objectDefs.TryGetValue(name, out var moduleType))
        {
            // ★ The marker requires no methods, but it does require the CLAIM. Being pullable is
            // something an author says, not something every object accidentally is — otherwise the
            // interface would be decorative and `Pull` would take anything with a name.
            if (!IsModuleConformer(moduleType.ConformedInterfaces))
                throw TypeError(
                    $"'{name}' is not a module, so it can't be pulled",
                    $"Pulling brings a module into scope, and '{name}' doesn't say it is one",
                    ps.Line, ps.Column,
                    $"pull '{name}'",
                    $"Say so where it is defined: 'Define object {name} with {ModuleInterface}:'.");

            // ★ The spelling has to match what the thing IS, so a pull that reads the wrong way is
            // refused rather than quietly accepted — which is what "the surface says which KIND of
            // thing you are pulling" was always claiming and could not enforce while the two forms
            // took anything.
            //
            // ★★ WHAT the thing is, is decided by LIFETIME (settled 2026-09-17): a module may own a
            // region and a book may not. ⚠ This comment used to give the rule as "a book is something
            // you consult and a module is something you hold". That is how the two SPELLINGS read and
            // it is worth saying in the message, but it cannot be the rule — `collections` and
            // `blueprints` are books that hand out types you make values of and hold.
            bool isBook = IsBookConformer(moduleType.ConformedInterfaces);
            if (isBook && !ps.ViaBookForm)
                throw TypeError(
                    $"'{name}' is a book, so it is pulled as one",
                    $"'{name}' says it is a book, so it owns no lifetime of its own — "
                    + "which is why it is consulted rather than held",
                    ps.Line, ps.Column,
                    $"pull '{name}' as though you had one of it",
                    $"Write 'Pull a book on {name}.' instead.");
            if (!isBook && ps.ViaBookForm)
                throw TypeError(
                    $"'{name}' is not a book",
                    $"'{name}' is a module: it may own a lifetime of its own, so you have one "
                    + "of it rather than consulting it",
                    ps.Line, ps.Column,
                    $"pull '{name}' as a book",
                    $"Write 'Pull a {name}.' instead — or, if it owns no lifetime, say it is a "
                    + $"book where it is defined: 'Define object {name} with {BookInterface}:'.");

            // A pull makes one of the module, and has nowhere to give a field its value. Only the
            // interpreter used to say so, on reaching the pull: the check passed, and a compiled
            // program read every field as zero. A field that comes with `as a <type>` counts too.
            if (WithFields(moduleType) is { } holder)
                throw TypeError(
                    $"'{name}' has fields, so it can't be pulled",
                    "Pulling makes one of it, and a pull has nowhere to put a value for "
                    + (holder.NamedFields.Count > 0 ? $"'{holder.NamedFields[0].FieldName}'" : "its fields"),
                    ps.Line, ps.Column,
                    $"pull '{name}'",
                    $"Take its fields out, or make one with 'a new {name} {{ ... }}' instead of pulling it.");
            return moduleType;
        }

        // ★ The file IS where a pull looks, and it declares the object — just not as something that
        // can be pulled. The message below would describe that very file as the place to put one.
        // Found by writing the tutorial's lesson on books, where leaving off `with book` is the first
        // slip there is.
        if (BookFileOnDisk(name) is { } file && DeclaresObject(file.Text, name) && !DeclaresPullable(file.Text))
            throw TypeError(
                $"{Path.GetFileName(file.Path)} declares 'object {name}', but not as a book, so it cannot be pulled",
                null, ps.Line, ps.Column,
                $"pull '{name}'",
                $"Say what it is where it is defined: 'Define object {name} with {BookInterface}:'.");

        var available = string.Join(", ", BuiltinBooks.Keys.OrderBy(k => k).Select(k => $"'{k}'"));

        // ⚠⚠ THE PLACES IT LOOKED, by name. This message used to offer the bundled books and an
        // object definition and stop — so a writer whose file was simply in the wrong folder was
        // told, in effect, that books in files do not exist. A reader cannot fix a search that
        // will not say what it searched.
        var shared = BookLoading.SharedBooks(SourceDirectory);
        string where = SourceDirectory is null
            ? ""
            : $" A book may also be a file named '{name}.cufe', beside the file that pulls it"
              + (shared is null
                    ? $" — there is no '{BookLoading.SharedFolder}' folder in a project above this "
                      + $"file, so that is the only place looked."
                    : $", or in '{shared}'.");

        throw TypeError(
            $"there is nothing named '{name}' to pull",
            null, ps.Line, ps.Column,
            $"pull '{name}'",
            $"Pull one of the bundled books ({available}), or define an object named "
            + $"'{name}' as a module: 'Define object {name} with {ModuleInterface}:'."
            + where);
    }

    /// <summary>Whether nothing follows this object's name yet, so what is added starts with 'with'.</summary>
    private bool SaysNothingYet(ObjectType type)
    {
        var defined = _objectDefs.GetValueOrDefault(type.Name) ?? type;
        return defined.NamedFields.Count == 0 && defined.PositionalTypes.Count == 0
            && defined.EmbeddedTypeName is null && defined.ConformedInterfaces.Count == 0;
    }

    /// <summary>The first type with fields, of this one and the ones it embeds — or null.</summary>
    private ObjectType? WithFields(ObjectType type)
    {
        for (ObjectType? at = type; at is not null;
             at = at.EmbeddedTypeName is { } embedded ? _objectDefs.GetValueOrDefault(embedded) : null)
            if (at.NamedFields.Count > 0 || at.PositionalTypes.Count > 0) return at;
        return null;
    }

    /// <summary>The file a pull on this name would load, and its text — or null.</summary>
    /// <remarks>
    /// Asked only once something has already failed, and through the loader's own rule
    /// (`BookLoading.Resolve`: beside the file, then the project's shared folder), so a refusal
    /// never names a file a pull would not have looked at.
    /// </remarks>
    private (string Path, string Text)? BookFileOnDisk(string name)
    {
        if (SourceDirectory is null) return null;
        try
        {
            if (BookLoading.Resolve(name, SourceDirectory, BookLoading.SharedBooks(SourceDirectory)) is not { } path)
                return null;
            return (path, File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static bool DeclaresObject(string text, string name) =>
        System.Text.RegularExpressions.Regex.IsMatch(text,
            $@"^\s*Define\s+object\s+{System.Text.RegularExpressions.Regex.Escape(name)}\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Multiline);

    private static bool DeclaresPullable(string text) => SaysItIs(text, "book|module|region");

    /// <summary>`with book`, or `and book` further along the list — read from a file not parsed.</summary>
    private static bool SaysItIs(string text, string marker) =>
        System.Text.RegularExpressions.Regex.IsMatch(text, $@"\b(with|and)\s+({marker})\b",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>Is this name a book — bundled, or a book file a pull would find?</summary>
    private bool IsABook(string name) =>
        BuiltinBooks.ContainsKey(name)
        || (BookFileOnDisk(name) is { } file && DeclaresObject(file.Text, name)
            && SaysItIs(file.Text, "book"));

    /// <summary>Names the language itself owns: the bundled books, and the rabbit.</summary>
    /// <remarks>
    /// ★ Each is defined in the prelude and reached by `Pull`, so a writer may not redefine one,
    /// build one with `a new`, or hang members on one with `unto`. For a rabbit that is
    /// load-bearing rather than tidy: **pulling is what opens its region**, so `a new rabbit { }`
    /// would hand back a rabbit standing on no ground at all.
    /// </remarks>
    private static bool IsBundledModuleName(string name) =>
        BuiltinBooks.ContainsKey(name)
        || string.Equals(name, RabbitModuleName, StringComparison.OrdinalIgnoreCase);

    public const string RabbitModuleName = "rabbit";

    private static bool IsChanceName(string name) =>
        string.Equals(name, "chance", StringComparison.OrdinalIgnoreCase);

    /// <summary>Is this the rabbit's type — the prelude-defined object, not a legacy marker?</summary>
    /// <remarks>
    /// ★ A rabbit is an ordinary ObjectType now (`Prelude/rabbit.cufe`), so it is first class and
    /// conforms to `module` by inheritance rather than by a branch anywhere. What is left are the
    /// few places that must still ASK whether something is a rabbit — being given work, being
    /// returned, being compared — and they ask by name here rather than by a type of its own.
    /// </remarks>
    public static bool IsRabbitType(CufetType? type) =>
        type is ObjectType ot
        && string.Equals(ot.Name, RabbitModuleName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Does this type OWN A REGION — a rabbit, or a region a person wrote?</summary>
    /// <remarks>
    /// ★★ This is what stops `rabbit` being privileged. A bury is commanded to an agent that owns
    /// a region, and until now "owns a region" and "is the rabbit" were the same sentence because
    /// the rabbit was the only one. `rabbit.cufe` now says `with region` like any other region, so
    /// this asks the question the rule was always about.
    ///
    /// ⚠ Instance-based, so it reads `_objectDefs` rather than the captured ObjectType — the
    /// registered definition is REPLACED as the checker fills things in, which is the same trap
    /// RabbitObjectType() documents.
    /// </remarks>
    private bool OwnsRegion(CufetType? type) =>
        type is ObjectType ot
        && _objectDefs.TryGetValue(ot.Name, out var def)
        && IsRegionConformer(def.ConformedInterfaces);

    /// <summary>
    /// The type whose members a possessive target actually offers: an object directly, or — for a
    /// bundled book — its Cufet layer, the prelude-defined module object sharing the book's name.
    /// </summary>
    /// <remarks>
    /// ★ Slice 1 of the 0.16.0 arc: a book and its Cufet layer resolve as ONE module, the Cufet
    /// member winning wherever both define a name. The layer is looked up in `_objectDefs` LIVE
    /// rather than stored on the BookType, because generic-method instantiation replaces the
    /// registered ObjectType as fillings land — a stored reference would go stale mid-check.
    /// </remarks>
    private CufetType? MemberOwnerType(CufetType? targetType) =>
        targetType is BookType bt && _objectDefs.TryGetValue(bt.Name, out var cufetLayer)
            ? cufetLayer
            : targetType;

    private void CheckPullStatement(PullStatement ps)
    {
        EnterScope();
        try
        {
            foreach (var (moduleName, localName) in ps.Books)
            {
                var pulled = ResolveModule(moduleName, ps);

                // ★★ A book BINDS AT ITS CUFET LAYER — an ordinary ObjectType — rather than at
                // BookType. Every book member is written in Cufet now, so the layer IS the book;
                // binding it is what makes a book pass as a `module` VALUE, and it passes by
                // INHERITANCE rather than by a decision made about books. A module is an object,
                // an object is first class, so a module is first class. Nothing here asks what
                // kind of module it is, which is the whole point of the arc.
                var bound = MemberOwnerType(pulled) ?? pulled;
                Scope[localName] = new TypeInfo(
                    bound, new VariableReference(localName, ps.Line, ps.Column), ps.Line,
                    IsPulledModule: true);

                // A book may introduce a type name for the length of the block. Looked up BY NAME
                // rather than off the bound type, which is no longer a BookType once the layer is
                // what gets bound.
                if (BuiltinBooks.TryGetValue(moduleName, out var bookType))
                    foreach (var (typeName, typeObj) in bookType.IntroducedTypes)
                        RegisterScopedType(typeName.ToLowerInvariant(), typeObj);

                // ★ And so may a module anyone wrote — which is the whole of what carrying a type
                // buys. `matrix` was the only introduced type in the language until now, and the
                // machinery under it was already general; a user's module reaches the same
                // registration by the same name-keyed route, so a carried `point` is in scope
                // exactly as long, and refused outside for the same reason and in the same words.
                if (_moduleCarriedTypes.TryGetValue(moduleName, out var mine))
                    foreach (var (shortName, liftedName) in mine)
                        if (_objectDefs.TryGetValue(liftedName, out var lifted))
                            RegisterScopedType(shortName.ToLowerInvariant(), lifted);
            }

            // ★ Every pulled module's requirements must be satisfiable HERE, because here is
            // where they resolve and here is where they can be fixed. Reported at the pull rather
            // than at the call: the caller wrote this line, and the missing name belongs in it.
            //
            // ⚠ Recorded now, verified when checking is DONE — a module defined after this block
            // has not been checked yet, so its needs are not known yet. See _pendingPullChecks.
            var visibleHere = VisibleNames();
            foreach (var (moduleName, _) in ps.Books)
                _pendingPullChecks.Add((moduleName, ps, visibleHere));

            // ★★ A REGION pull raises the depth, exactly as `Pull a rabbit` does — and it has to,
            // or the escape machinery cannot see the region at all. Every rule that keeps a rabbit
            // sound is depth arithmetic (outward-only stores, the capture-escape annotation, the
            // downward-only guard), so a region that did not raise the depth would look like
            // ordinary straight-line code and let its values be stored anywhere.
            //
            // ★ Nothing else changes. The soundness story a user's region needs is the one rabbits
            // already run on — the adversarially-tested outward-only invariant — and it is bought
            // entirely by this increment.
            bool opensRegion = ps.Books.Any(b =>
                _objectDefs.TryGetValue(b.BookName, out var d)
                && IsRegionConformer(d.ConformedInterfaces));

            if (opensRegion) _rabbitDepth++;
            try { CheckBlock(ps.Body); }
            finally { if (opensRegion) _rabbitDepth--; }
        }
        finally { ExitScope(); }
    }

    /// <summary>Refuses a pull whose module reaches for something this block does not have.</summary>
    /// <remarks>
    /// ⚠ The cost this pays for is real and was measured: forgetting a module's dependency used to
    /// give THREE answers to one program — `check` said "No problems found", the interpreter died
    /// pointing at a line INSIDE the module, and the compiler said "field access on 'number' is
    /// not yet supported by the compiler", blaming itself for a scoping mistake.
    ///
    /// Only names the module could not resolve for itself are listed, and only when the pulling
    /// block cannot resolve them either — so a module that needs nothing is never mentioned, and
    /// a dependency pulled further out still satisfies it.
    /// </remarks>
    /// <summary>
    /// Is this the name of something PULLABLE — a bundled book, or an object declared a module?
    /// </summary>
    /// <remarks>
    /// ★★ The one name a detached body may reach for without having it in scope. A body resolves
    /// names where it is WRITTEN, with one exception: a pulled module is a capability of the block
    /// that uses the body, so `math's pi` inside a method is legitimate whenever the caller pulled
    /// `math`. That exception is what the deferral in `NoteUnresolvedName` is FOR, and it used to
    /// apply to every name — which made a plain typo indistinguishable from a capability and put
    /// off finding it until run time.
    ///
    /// ⚠ Declarations only — an ALIAS is deliberately not a module name. `Pull math as m.` makes
    /// `m` a name in that block, and a body written inside it sees `m` lexically like anything
    /// else. What is refused is a body OUTSIDE the pull written against `m`, because such a body
    /// works only while every caller happens to pick the same alias; rename it at one call site and
    /// the function breaks with nothing to point at. An alias is for the block that makes it, not
    /// something to publish.
    ///
    /// ★ Answerable whenever a body is checked: every object definition is registered in Pass1Hoist
    /// before any body, so a module defined further down the file counts here too.
    /// </remarks>
    private bool IsModuleName(string name) =>
        BuiltinBooks.ContainsKey(name)
     || (_objectDefs.TryGetValue(name, out var ot) && IsModuleConformer(ot.ConformedInterfaces));

    /// <summary>Verifies every recorded pull, now that every module's needs are known.</summary>
    internal void CheckPendingPulls()
    {
        foreach (var (moduleName, ps, visible) in _pendingPullChecks)
            CheckModuleNeedsAreInScope(moduleName, ps, visible);
        _pendingPullChecks.Clear();
    }

    /// <summary>Whether a name is the kind of module you CONSULT — bundled, or declared `with book`.</summary>
    private bool IsBookName(string name) =>
        BuiltinBooks.ContainsKey(name)
        || (_objectDefs.TryGetValue(name, out var ot) && IsBookConformer(ot.ConformedInterfaces));

    /// <summary>How a name is written at a pull, given what it is.</summary>
    private string PullSpelling(string name) =>
        IsBookName(name) ? $"Pull a book on {name}." : $"Pull a {name}.";

    private void CheckModuleNeedsAreInScope(string moduleName, PullStatement ps, HashSet<string> visible)
    {
        if (!_moduleNeeds.TryGetValue(moduleName, out var needs)) return;

        var missing = needs.Where(name => !visible.Contains(name)).OrderBy(n => n, StringComparer.Ordinal).ToList();
        if (missing.Count == 0) return;

        var names = string.Join(", ", missing.Select(m => $"'{m}'"));

        // ⚠ The advice has to match what each name IS. `Pull books on …` is the book spelling, and
        // suggesting it for a module you hold one of hands the reader a line that is refused the
        // moment they write it — one wrong answer replacing another.
        var everyName = missing.Concat([moduleName]).ToList();
        string hint = everyName.All(IsBookName)
            ? $"Pull them together: 'Pull books on {string.Join(", and ", everyName)}.'"
            : "Each is pulled by its own kind, so they nest: "
              + string.Join(" around ", everyName.Select(n => $"'{PullSpelling(n)}'"));

        throw TypeError(
            $"'{moduleName}' uses {names}, which {(missing.Count == 1 ? "isn't" : "aren't")} pulled here",
            "A module's dependencies come from the block it is used in, not the one it is written in",
            ps.Line, ps.Column,
            $"pull '{moduleName}' without {names}",
            hint);
    }

    private CufetType InferBookPossessiveAccess(PossessiveAccess poss, BookType bt)
    {
        var memberType = bt.FindMember(poss.Member);
        if (memberType != null) return memberType;

        var available = string.Join(", ", bt.Members.Select(m => $"'{m.MemberName}'"));
        throw TypeError(
            $"book '{bt.Name}' has no member '{poss.Member}'",
            null, poss.Line, poss.Column,
            $"access '{poss.Member}' from book '{bt.Name}'",
            available.Length > 0 ? $"Available: {available}." : $"Book '{bt.Name}' has no members.");
    }

    // ── Matrix type inference ─────────────────────────────────────────────────

    /// <summary>`a chase` — an empty character buffer, from the `collections` book.</summary>
    /// <remarks>
    /// ⚠ Scoped exactly as `matrix` is: the type exists only where the book introducing it was
    /// pulled. The parser already refuses to read the word as a type outside that pull, so what
    /// this catches is the other route in — a type ANNOTATION, which is read by lexeme and ungated.
    /// </remarks>
    private CufetType InferChaseLiteral(ChaseLiteral lit)
    {
        if (!TryLookupScopedType("chase", out _))
            throw TypeError(
                "'chase' is not available in this scope",
                "It is introduced by the 'collections' book",
                lit.Line, lit.Column,
                "build a chase without pulling the 'collections' book first",
                "Wrap it in 'Pull a book on collections. … Done.'");
        return ChaseType.Instance;
    }

    private CufetType InferMatrixLiteral(MatrixLiteral lit)
    {
        if (!TryLookupScopedType("matrix", out _))
            throw TypeError(
                "'matrix' is not available in this scope",
                null, lit.Line, lit.Column,
                "construct a matrix without pulling the 'collections' book first",
                "Add 'Pull a book on collections.' before this line.");

        if (lit.Rows.Count == 0)
            throw TypeError(
                "a matrix must have at least one row",
                null, lit.Line, lit.Column,
                "create a matrix with no rows",
                "Provide at least one row: 'a matrix with ((1, 2), (3, 4))'.");

        int cols = lit.Rows[0].Count;
        if (cols == 0)
            throw TypeError(
                "each matrix row must have at least one element",
                null, lit.Line, lit.Column,
                "create a matrix row with no elements",
                "Provide at least one number in each row.");

        for (int i = 1; i < lit.Rows.Count; i++)
        {
            if (lit.Rows[i].Count != cols)
                throw TypeError(
                    $"matrix rows must be equal length; row {i + 1} has {Counted(lit.Rows[i].Count, "element")}, expected {cols}",
                    $"Row 1 has {Counted(cols, "element")}",
                    lit.Line, lit.Column,
                    "create a matrix with unequal row lengths",
                    "Make all rows the same length to form a rectangle.");
        }

        foreach (var row in lit.Rows)
        {
            foreach (var elem in row)
            {
                var t = InferType(elem);
                if (t != null && t != CufetType.Number)
                    throw TypeError(
                        $"matrix elements must be numbers, but found a {FormatType(t)}",
                        null, lit.Line, lit.Column,
                        $"put a {FormatType(t)} inside a matrix",
                        "All matrix elements must be numbers.");
            }
        }

        return MatrixType.Instance;
    }

    // Returns the constant value if expr is a numeric literal or unary-minus-of-literal; null otherwise.
    private static decimal? TryGetLiteralDecimal(IExpression expr) => expr switch
    {
        NumberLiteral nl => nl.Value,
        UnaryExpression { Op: TokenType.Minus, Operand: NumberLiteral nl } => -nl.Value,
        _ => null,
    };

    private CufetType InferMatrixSized(MatrixSized ms)
    {
        if (!TryLookupScopedType("matrix", out _))
            throw TypeError(
                "'matrix' is not available in this scope",
                null, ms.Line, ms.Column,
                "construct a matrix without pulling the 'collections' book first",
                "Add 'Pull a book on collections.' before this line.");

        var rowsType = InferType(ms.Rows);
        if (rowsType != null && rowsType != CufetType.Number)
            throw TypeError(
                $"matrix row count must be a number, but found a {FormatType(rowsType)}",
                null, ms.Line, ms.Column,
                $"use a {FormatType(rowsType)} as a matrix row count",
                "Row and column counts must be numbers (e.g. 3, 4).");

        var rowLitVal = TryGetLiteralDecimal(ms.Rows);
        if (rowLitVal.HasValue && (rowLitVal.Value != Math.Truncate(rowLitVal.Value) || rowLitVal.Value < 1))
            throw TypeError(
                $"matrix dimensions must be positive whole numbers; got {rowLitVal.Value} for rows",
                null, ms.Line, ms.Column,
                $"use {rowLitVal.Value} as a matrix row count",
                "Use a positive whole number like 1, 2, 3.");

        var colsType = InferType(ms.Cols);
        if (colsType != null && colsType != CufetType.Number)
            throw TypeError(
                $"matrix column count must be a number, but found a {FormatType(colsType)}",
                null, ms.Line, ms.Column,
                $"use a {FormatType(colsType)} as a matrix column count",
                "Row and column counts must be numbers (e.g. 3, 4).");

        var colLitVal = TryGetLiteralDecimal(ms.Cols);
        if (colLitVal.HasValue && (colLitVal.Value != Math.Truncate(colLitVal.Value) || colLitVal.Value < 1))
            throw TypeError(
                $"matrix dimensions must be positive whole numbers; got {colLitVal.Value} for columns",
                null, ms.Line, ms.Column,
                $"use {colLitVal.Value} as a matrix column count",
                "Use a positive whole number like 1, 2, 3.");

        if (ms.Fill != null)
        {
            var fillType = InferType(ms.Fill);
            if (fillType != null && fillType != CufetType.Number)
                throw TypeError(
                    $"matrix fill value must be a number, but found a {FormatType(fillType)}",
                    null, ms.Line, ms.Column,
                    $"use a {FormatType(fillType)} as a matrix fill value",
                    "The fill value must be a number (e.g. 0, 1, -1.5).");
        }

        return MatrixType.Instance;
    }

    private CufetType InferMatrixAccess(MatrixAccess ma)
    {
        var matType = InferType(ma.Matrix);
        if (matType != null && matType is not MatrixType)
            throw TypeError(
                $"'the item at (row, column) of' requires a matrix, but found a {FormatType(matType)}",
                null, ma.Line, ma.Column,
                $"index a {FormatType(matType)} with matrix indexing syntax",
                "Use 'the item at (row, column) of' with a matrix value.");

        var rowType = InferType(ma.Row);
        if (rowType != null && rowType != CufetType.Number)
            throw TypeError(
                $"matrix row index must be a number, but found a {FormatType(rowType)}",
                null, ma.Line, ma.Column,
                $"use a {FormatType(rowType)} as a matrix row index",
                "Row and column indices must be numbers (e.g. 1, 2, 3).");

        var colType = InferType(ma.Col);
        if (colType != null && colType != CufetType.Number)
            throw TypeError(
                $"matrix column index must be a number, but found a {FormatType(colType)}",
                null, ma.Line, ma.Column,
                $"use a {FormatType(colType)} as a matrix column index",
                "Row and column indices must be numbers (e.g. 1, 2, 3).");

        return CufetType.Number;
    }

    // The item at (row, column) of <matrix> becomes <value>.
    //
    // The target and index rules are the read form's, reached through it so the two can never
    // disagree about what a matrix index is. Only the stored value is new — a matrix holds numbers
    // and nothing else, so there is no element type to consult.
    private void CheckMatrixSet(MatrixSetStatement ms)
    {
        InferMatrixAccess(new MatrixAccess(ms.Matrix, ms.Row, ms.Col, ms.Line, ms.Column));

        var valueType = InferType(ms.Value);
        if (valueType != null && valueType != CufetType.Number)
            throw TypeError(
                $"a matrix holds numbers, but found a {FormatType(valueType)}",
                "Every cell of a matrix is a number — that is what makes its arithmetic exact",
                ms.Line, ms.Column,
                $"store a {FormatType(valueType)} in a matrix cell",
                "Change the new value to a number.");
    }
}
