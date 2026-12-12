'use strict';

// Error squiggles for Cufet.
//
// This is deliberately not a language server. Cufet's front end already produces exactly one
// diagnostic per run, with a line number and a long, carefully-written explanation — so there
// is nothing here for LSP's incremental machinery to earn back. Running `cufet check --json`
// and turning its output into a vscode.Diagnostic is the whole job, and it stays honest by
// construction: the squiggles are the compiler's own errors, never a second opinion from a
// re-implementation of the rules that could drift away from it.

const vscode = require('vscode');
const cp     = require('child_process');
const fs     = require('fs');
const os     = require('os');
const path   = require('path');

const LANGUAGE           = 'cufet';
const TYPE_DEBOUNCE_MS   = 400;
const CHECK_TIMEOUT_MS   = 20000;

let diagnostics;
let output;
let debounce;
let warnedNoExecutable = false;

// ── Finding something to run ──────────────────────────────────────────────

function readSubdirectories(dir) {
    try {
        return fs.readdirSync(dir, { withFileTypes: true })
                 .filter(entry => entry.isDirectory())
                 .map(entry => entry.name);
    } catch {
        return [];
    }
}

// A workspace can hold several builds at once — Debug and Release, one directory per target
// framework — so take the most recently built one. That is the one that matches the source
// you are currently looking at.
function discoverExecutable() {
    const exeName = process.platform === 'win32' ? 'Cufet.App.exe' : 'Cufet.App';
    const found   = [];

    for (const folder of vscode.workspace.workspaceFolders || []) {
        const bin = path.join(folder.uri.fsPath, 'src', 'App', 'bin');
        for (const config of readSubdirectories(bin))
            for (const framework of readSubdirectories(path.join(bin, config))) {
                const candidate = path.join(bin, config, framework, exeName);
                try { found.push({ candidate, mtime: fs.statSync(candidate).mtimeMs }); } catch { }
            }
    }

    found.sort((a, b) => b.mtime - a.mtime);
    return found.length > 0 ? found[0].candidate : null;
}

function resolveExecutable() {
    const configured = vscode.workspace.getConfiguration('cufet').get('executable', '').trim();
    return configured || discoverExecutable() || 'cufet';
}

function reportMissingExecutable(attempted) {
    if (warnedNoExecutable) return;
    warnedNoExecutable = true;

    vscode.window.showWarningMessage(
        `Cufet: couldn't run '${attempted}'. Error checking stays off until there is a build to run.`,
        'Build it', 'Open settings'
    ).then(choice => {
        if (choice === 'Build it') {
            const terminal = vscode.window.createTerminal('Cufet build');
            terminal.show(true);
            terminal.sendText('dotnet build');
            warnedNoExecutable = false;   // let it try again once that build lands
        } else if (choice === 'Open settings') {
            vscode.commands.executeCommand('workbench.action.openSettings', 'cufet.executable');
        }
    });
}

// ── Checking ──────────────────────────────────────────────────────────────

// Unsaved edits have to reach the front end somehow, and it only reads files — so they go to a
// scratch copy, and `--as` tells the front end which file that copy STANDS FOR.
//
// ⚠⚠ The `--as` is not a nicety. This used to say a copy "behaves identically to the original"
// because nothing resolved a path relative to the source file. That stopped being true: a
// program's neighbours, its directory namespaces and its `books/` folder are all found from the
// directory the file is IN, so a copy in the temp directory is a DIFFERENT program — one with no
// project at all, reporting names as undefined that are perfectly well defined next door.
//
// ★ The prefix keeps two kinds of request from writing the same scratch file at the same moment.
//
// ⚠ An UNTITLED document has no path to stand for, so it gets no `--as` and is checked where it
// lands. There is no project it belongs to yet; that is not a gap, it is the truth about it.
function materialize(document, prefix) {
    if (!document.isDirty && !document.isUntitled)
        return { target: document.uri.fsPath, flags: [], cleanup: () => { } };

    const onDisk  = !document.isUntitled && document.uri.scheme === 'file';
    const scratch = path.join(os.tmpdir(),
        `cufet-${prefix}-${process.pid}-${fingerprint(document.uri.toString())}.cufe`);
    try {
        fs.writeFileSync(scratch, document.getText(), 'utf8');
        return {
            target: scratch,
            flags: onDisk ? [`--as=${document.uri.fsPath}`] : [],
            cleanup: () => { try { fs.unlinkSync(scratch); } catch { } },
        };
    } catch {
        // Fall back to what is on disk — stale text, but resolved in the right place.
        return { target: document.uri.fsPath, flags: [], cleanup: () => { } };
    }
}

// Re-checks the other Cufet files open in the editor, after one of them is saved.
//
// ⚠ Only ones already on disk. An unsaved buffer would be checked from a scratch copy in the
// temp directory, where the project it belongs to does not exist — so it would be handed a fresh
// set of wrong answers rather than a refreshed set of right ones. Its own squiggles stay as they
// were until it is saved, which is the same promise `checkOn: "save"` already makes about it.
function recheckOtherOpenFiles(saved) {
    for (const document of vscode.workspace.textDocuments) {
        if (document === saved || document.languageId !== LANGUAGE) continue;
        if (document.isDirty || document.isUntitled) continue;
        checkDocument(document);
    }
}

function checkDocument(document) {
    if (document.languageId !== LANGUAGE) return;

    const settings = vscode.workspace.getConfiguration('cufet');
    const command  = resolveExecutable();
    const args     = ['check', '--json'];
    if (settings.get('checkNativeCompatibility', true)) args.push('--native');

    const { target, flags, cleanup } = materialize(document, 'check');
    args.push(...flags, target);

    cp.execFile(command, args, { timeout: CHECK_TIMEOUT_MS, maxBuffer: 4 * 1024 * 1024 },
        (error, stdout, stderr) => {
            cleanup();

            // ⚠ A check can outlive its document. Switching a file's language closes and reopens
            // it, and the close handler deletes its diagnostics — so a check still running then
            // would publish them back onto a file that is no longer Cufet, where nothing ever
            // takes them away again (seen on a Markdown file; only a window reload cleared it).
            if (document.isClosed || document.languageId !== LANGUAGE) return;

            if (error && error.code === 'ENOENT') { reportMissingExecutable(command); return; }

            // `check` exits 1 whenever it finds a problem, so a non-zero exit is the ordinary
            // path, not a failure. Only an exit that produced no diagnostics at all is worth
            // reporting — and to the output channel, never as a popup, because a checker that
            // interrupts you on every keystroke is worse than no checker.
            if (error && !stdout.trim() && error.code !== 1) {
                output.appendLine(`cufet check failed (${error.message.trim()})`);
                if (stderr.trim()) output.appendLine(stderr.trim());
                return;
            }

            publishDiagnostics(document, parseDiagnostics(stdout, document));
        });
}

// Which files the last check OF a given file put diagnostics on, so the next one can take them
// back. Keyed by the checked document; the values are the files its report actually named.
//
// ⚠ Without this a fixed error is immortal: the re-check reports nothing about the neighbour,
// so nothing overwrites the entry, and the squiggle stays on a file that is now correct.
const wroteDiagnosticsFor = new Map();

function publishDiagnostics(document, byFile) {
    const key      = document.uri.toString();
    const previous = wroteDiagnosticsFor.get(key) || [];

    for (const uriString of previous)
        if (!byFile.has(uriString)) diagnostics.delete(vscode.Uri.parse(uriString));

    for (const [uriString, items] of byFile)
        diagnostics.set(vscode.Uri.parse(uriString), items);

    wroteDiagnosticsFor.set(key, [...byFile.keys()]);
}

// ★★ THE REPORT SAYS WHICH FILE, AND IT IS NOT ALWAYS THE ONE BEING CHECKED. `check --json`
// has always emitted a `file` field, and this used to parse it and throw it away — pinning every
// diagnostic to the document in front of the reader, at the reported LINE NUMBER. So an error in
// a neighbour landed on whatever happened to be open, on a line with nothing wrong with it.
//
// ⚠⚠ Rare while only a PULLED book could do that; constant the day a directory became a
// namespace and every neighbour was part of the program. MEASURED 2026-09-21: a reserved word
// used as a name in `steering.cufe:18` was shown on line 18 of `snake.cufe`, which is a sentence
// in a comment. The user reported it twice before it was believed, because a MISPLACED squiggle
// reads exactly like a STALE one.
function parseDiagnostics(stdout, document) {
    const byFile = new Map();

    for (const rawLine of stdout.split(/\r?\n/)) {
        const line = rawLine.trim();
        if (!line.startsWith('{')) continue;

        let reported;
        try { reported = JSON.parse(line); } catch { continue; }

        const uri  = reported.file ? vscode.Uri.file(reported.file) : document.uri;
        const here = uri.toString() === document.uri.toString();
        const at   = Math.max((reported.line || 1) - 1, 0);

        const diagnostic = new vscode.Diagnostic(
            // ★ The open document gets the careful range — the code on the line, never its
            // indentation. Another file is one we may not have open and cannot measure, so the
            // whole line is claimed and VS Code clamps it when it renders.
            here ? rangeForLine(document, reported.line)
                 : new vscode.Range(at, 0, at, Number.MAX_SAFE_INTEGER),
            reported.message,
            reported.severity === 'warning'
                ? vscode.DiagnosticSeverity.Warning
                : vscode.DiagnosticSeverity.Error);
        diagnostic.source = 'cufet';

        const key = uri.toString();
        if (!byFile.has(key)) byFile.set(key, []);
        byFile.get(key).push(diagnostic);
    }

    return byFile;
}

// Underline the code on the line rather than its leading indentation, and never produce a
// zero-width range — a zero-width squiggle is an invisible squiggle.
function rangeForLine(document, oneBasedLine) {
    const lastLine = Math.max(document.lineCount - 1, 0);
    const index    = Math.min(Math.max((oneBasedLine || 1) - 1, 0), lastLine);
    const line     = document.lineAt(index);

    if (!line.isEmptyOrWhitespace)
        return new vscode.Range(
            index, line.firstNonWhitespaceCharacterIndex,
            index, line.range.end.character);

    // A blank line has nothing to underline, so take in the line break to leave a visible mark.
    return index < lastLine
        ? new vscode.Range(index, 0, index + 1, 0)
        : new vscode.Range(index, 0, index, line.text.length);
}

function fingerprint(text) {
    let h = 0;
    for (let i = 0; i < text.length; i++) h = (Math.imul(31, h) + text.charCodeAt(i)) | 0;
    return Math.abs(h).toString(36);
}

// ── Semantic tokens ───────────────────────────────────────────────────────
//
// What a TextMate grammar cannot know. A regex over one line has no way to tell whether a bare
// word is a variable, a function, a type, a parameter or a field — and in a language whose surface
// is English, most of a line IS bare words. `cufet tokens --json` answers that from the real front
// end, so the colours agree with the type checker by construction rather than by resemblance.
//
// The names are the LSP standard ones, in the order src/Interpreter/SemanticTokens.cs declares.
// That is what lets any colour theme handle them with no per-theme configuration here.
// Order is the wire format — it must match SemanticTokenLegend.Kinds in the producer exactly.
// 'keyword' is last and covers the contextual statement words (`output`, `seed`) that lex as
// identifiers, so the grammar cannot colour them without also colouring a variable of the same
// name. The producer has the parse and settles it.
const SEMANTIC_LEGEND = new vscode.SemanticTokensLegend(
    ['namespace', 'type', 'parameter', 'variable', 'property', 'function', 'keyword'],
    ['declaration']);

// ── One run of `cufet tokens --json` per version of a document ──────────────
//
// ★ The colours and the hover read the SAME output, so it is run once per version of the document
// and shared. Each hover used to run it afresh: inside a project that checks the whole folder (10
// seconds for the compiler written in Cufet, measured 2026-12-11), so a hover sat on "Loading…",
// moving the mouse started more runs on top of it, and most hit the timeout and showed nothing.
// Now a hover is a lookup, and one that arrives while the run is still going waits for that run.
//
// ⚠ Keyed on the document's VERSION, which every edit and every reload from disk moves. Cleared
// whole when any Cufet file is saved, since inside a project a neighbour's names are this file's
// names too; and an entry goes when its document closes.
const tokenRuns = new Map();   // uri → { version, run: Promise<token[] | null> }

function tokensFor(document) {
    const key = document.uri.toString();
    const held = tokenRuns.get(key);
    if (held && held.version === document.version) return held.run;

    const command = resolveExecutable();
    const { target, flags, cleanup } = materialize(document, 'tokens');
    const run = new Promise(resolve => {
        cp.execFile(command, ['tokens', '--json', ...flags, target],
            { timeout: CHECK_TIMEOUT_MS, maxBuffer: 4 * 1024 * 1024 },
            (error, stdout) => {
                cleanup();

                // A file that does not type-check has no reliable names to report — `tokens`
                // exits non-zero and says nothing. The grammar keeps colouring it, the squiggles
                // from `check` explain the problem, and a hover built from a stale parse would be
                // worse than none.
                if (error && !stdout.trim()) { resolve(null); return; }

                const tokens = [];
                for (const rawLine of stdout.split(/\r?\n/)) {
                    const text = rawLine.trim();
                    if (!text.startsWith('{')) continue;
                    try { tokens.push(JSON.parse(text)); } catch { }
                }
                resolve(tokens);
            });
    });
    tokenRuns.set(key, { version: document.version, run });
    // A run that failed outright is not worth keeping: the next request tries again.
    run.then(tokens => {
        const now = tokenRuns.get(key);
        if (tokens === null && now && now.run === run) tokenRuns.delete(key);
    });
    return run;
}

const semanticTokensProvider = {
    async provideDocumentSemanticTokens(document) {
        const tokens = await tokensFor(document);
        if (tokens === null) return null;

        const builder = new vscode.SemanticTokensBuilder(SEMANTIC_LEGEND);
        for (const token of tokens) {
            if (!SEMANTIC_LEGEND.tokenTypes.includes(token.kind)) continue;
            // The producer counts lines and columns from 1; VS Code counts from 0.
            builder.push(token.line - 1, token.column - 1, token.length,
                         SEMANTIC_LEGEND.tokenTypes.indexOf(token.kind),
                         encodeModifiers(token.modifiers));
        }
        return builder.build();
    },
};

function encodeModifiers(names) {
    let bits = 0;
    for (const name of names || []) {
        const index = SEMANTIC_LEGEND.tokenModifiers.indexOf(name);
        if (index >= 0) bits |= 1 << index;
    }
    return bits;
}

// ── Hover ─────────────────────────────────────────────────────────────────
//
// The documentation comment of whatever the word under the cursor refers to.
//
// ★ There is no name resolution here, and that is the point. `cufet tokens --json` already answers
// positionally and already carries each name's doc — on USAGES as well as declarations — so hover
// is a lookup in a stream this extension reads anyway. An editor-side resolver would be a second
// implementation of scoping that could disagree with the colours; this cannot.
//
// A lookup in the run the colours share (`tokensFor`), never a run of its own.
const hoverProvider = {
    async provideHover(document, position) {
        const tokens = await tokensFor(document);
        if (tokens === null) return null;

        const line = position.line + 1;
        const column = position.character + 1;
        for (const token of tokens) {
            if (!token.doc || token.line !== line) continue;
            // Half-open: the column one past the end belongs to whatever follows.
            if (column < token.column || column >= token.column + token.length) continue;

            // ⚠ NOT a trusted MarkdownString. Trusted markdown may embed command links, and this
            // content comes out of somebody's source file — including a file pulled from a book you
            // did not write.
            const range = new vscode.Range(
                token.line - 1, token.column - 1,
                token.line - 1, token.column - 1 + token.length);
            return new vscode.Hover(new vscode.MarkdownString(token.doc), range);
        }
        return null;
    },
};

// ── Commands ──────────────────────────────────────────────────────────────

const quoteIfNeeded = value => /\s/.test(value) ? `"${value}"` : value;

function runInTerminal(name, leadingArgs) {
    const editor = vscode.window.activeTextEditor;
    if (!editor || editor.document.languageId !== LANGUAGE) {
        vscode.window.showInformationMessage('Cufet: open a .cufe file first.');
        return;
    }

    editor.document.save().then(() => {
        const parts    = [resolveExecutable(), ...leadingArgs, editor.document.uri.fsPath];
        const terminal = vscode.window.createTerminal(name);
        terminal.show(true);
        terminal.sendText(parts.map(quoteIfNeeded).join(' '));
    });
}

// ── Lifecycle ─────────────────────────────────────────────────────────────

function activate(context) {
    diagnostics = vscode.languages.createDiagnosticCollection('cufet');
    output      = vscode.window.createOutputChannel('Cufet');
    context.subscriptions.push(diagnostics, output);

    const checkOn = () => vscode.workspace.getConfiguration('cufet').get('checkOn', 'save');

    context.subscriptions.push(
        vscode.workspace.onDidOpenTextDocument(document => {
            if (checkOn() !== 'never') checkDocument(document);
        }),
        vscode.workspace.onDidSaveTextDocument(document => {
            // Inside a project a neighbour's names are this file's names too, so every held run may
            // be out of date — whatever `checkOn` says, since the colours and the hover still read them.
            if (document.languageId === LANGUAGE) tokenRuns.clear();
            if (checkOn() === 'never') return;
            checkDocument(document);
            // ★★ AND EVERY OTHER OPEN CUFET FILE, because a file's diagnostics no longer depend
            // only on itself. Inside a project a directory is one namespace, so saving
            // `board.cufe` can fix — or break — `snake.cufe` without `snake.cufe` changing at all.
            // Before directory namespaces this was true only of a file you PULLED, which was rare
            // enough to live with; now it is true of every neighbour, and a squiggle that survives
            // the edit that fixed it is worse than no squiggle.
            //
            // ⚠ Every open one, not a computed set: working out which files a project reaches
            // means re-implementing the loader's walk in JavaScript, where it could disagree with
            // the real one. There are only ever a handful of open editors, and a check is fast.
            recheckOtherOpenFiles(document);
        }),
        vscode.workspace.onDidChangeTextDocument(event => {
            // ★ A change that leaves the buffer CLEAN did not come from typing — typing makes a
            // document dirty. It is VS Code reloading the file because something outside the
            // editor wrote it: a git checkout, a formatter, another tool. The diagnostics on
            // screen now describe text that is gone, so they are re-run whatever `checkOn` says.
            // Without this the stale squiggle survives until the next save, and it is worse than
            // no squiggle: it points at a line that has already been fixed.
            if (!event.document.isDirty) {
                clearTimeout(debounce);
                checkDocument(event.document);
                return;
            }
            if (checkOn() !== 'type') return;
            clearTimeout(debounce);
            debounce = setTimeout(() => checkDocument(event.document), TYPE_DEBOUNCE_MS);
        }),
        vscode.workspace.onDidCloseTextDocument(document => {
            // ⚠ And whatever ITS report put on other files. A diagnostic this document's
            // check placed on a neighbour has nobody left to take it back once this one is
            // closed, so it would outlive the only thing that knew about it.
            const key = document.uri.toString();
            for (const uriString of wroteDiagnosticsFor.get(key) || [])
                if (uriString !== key) diagnostics.delete(vscode.Uri.parse(uriString));
            wroteDiagnosticsFor.delete(key);
            diagnostics.delete(document.uri);
            tokenRuns.delete(key);
        }),

        vscode.commands.registerCommand('cufet.check', () => {
            const editor = vscode.window.activeTextEditor;
            if (editor) checkDocument(editor.document);
        }),
        vscode.commands.registerCommand('cufet.run',   () => runInTerminal('Cufet run', [])),
        vscode.commands.registerCommand('cufet.build', () => runInTerminal('Cufet build', ['build'])),

        vscode.languages.registerDocumentSemanticTokensProvider(
            { language: LANGUAGE }, semanticTokensProvider, SEMANTIC_LEGEND),

        vscode.languages.registerHoverProvider({ language: LANGUAGE }, hoverProvider)
    );

    // Documents already open when the extension activates never fire onDidOpenTextDocument,
    // and the .cufe file you launched the window on is always one of them.
    if (checkOn() !== 'never')
        for (const document of vscode.workspace.textDocuments)
            if (document.languageId === LANGUAGE) checkDocument(document);
}

function deactivate() {
    clearTimeout(debounce);
}

module.exports = { activate, deactivate };
