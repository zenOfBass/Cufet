// The playground's editor colours Cufet as VS Code does.
//
// VS Code (and the reference pages, build-reference.mjs) match the theme against each token's whole
// TextMate scope stack. The playground has vscode-textmate do that matching too, then hands Monaco
// a token name per colour and a rule per name (web/textmate-colours.js). This colours every example
// in docs/reference/ both ways and compares colour and style, token by token.
//
// The VS Code side is built here from the raw theme file, on purpose NOT through build-theme.mjs,
// so a mistake there shows up as a difference instead of being shared by both sides.
//
// ★ Found on its first run (2026-12-07), while the playground still matched with Monaco's own rules:
// every number, bit literal, boolean and escape was BOLD in the playground and not in VS Code (the
// converter dropped the theme's `"fontStyle": ""`), and code inside a string's `{…}` was plain text
// where VS Code shows the string's colour (Monaco was handed only the innermost scope).

import { test, before } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import textmate from 'vscode-textmate';
import oniguruma from 'vscode-oniguruma';
import { convertTheme, embeddedRule } from '../build-theme.mjs';
import { monacoRulesFor, monacoTokens } from '../web/textmate-colours.js';
import { TokenTheme } from '../node_modules/monaco-editor/esm/vs/editor/common/languages/supports/tokenization.js';
import { vs_dark } from '../node_modules/monaco-editor/esm/vs/editor/standalone/common/themes.js';

const here = dirname(fileURLToPath(import.meta.url));
const playground = join(here, '..');
const repoRoot = join(playground, '..');
const themePath = join(playground, 'vendor', 'arctic-candy-dark', 'Arctic Candy Darker-color-theme.json');
const grammarPath = join(repoRoot, 'editors', 'vscode', 'syntaxes', 'cufet.tmLanguage.json');
const grammarText = readFileSync(grammarPath, 'utf8');

const FONT_STYLE = m => (m & 0x00007800) >>> 11;
const FOREGROUND = m => (m & 0x00ff8000) >>> 15;
const STYLE = ['', ' italic', ' bold', ' bold italic'];

/** Every line of every Cufet example in the reference, block by block. */
function examples() {
    const dir = join(repoRoot, 'docs', 'reference');
    const blocks = [];
    for (const file of readdirSync(dir).filter(f => f.endsWith('.md'))) {
        const source = readFileSync(join(dir, file), 'utf8').replace(/\r\n/g, '\n');
        for (const [, code] of source.matchAll(/```cufet(?:-fragment|-refused)?\n([\s\S]*?)```/g))
            blocks.push({ file, lines: code.replace(/\n$/, '').split('\n') });
    }
    return blocks;
}

async function grammarWith(theme) {
    const registry = new textmate.Registry({
        onigLib: Promise.resolve({
            createOnigScanner: p => new oniguruma.OnigScanner(p),
            createOnigString: s => new oniguruma.OnigString(s),
        }),
        loadGrammar: async scope => scope === 'source.cufet' ? textmate.parseRawGrammar(grammarText, grammarPath) : null,
        theme,
    });
    return { grammar: await registry.loadGrammar('source.cufet'), colorMap: registry.getColorMap() };
}

let vsCode;       // VS Code's colouring: the raw theme, matched by vscode-textmate
let playgroundTm; // the playground's registry, given the theme as build.mjs ships it
let monacoTheme;  // and the Monaco theme the page defines from it

before(async () => {
    const wasm = readFileSync(join(playground, 'node_modules', 'vscode-oniguruma', 'release', 'onig.wasm'));
    await oniguruma.loadWASM(wasm.buffer.slice(wasm.byteOffset, wasm.byteOffset + wasm.byteLength));

    const vs = JSON.parse(readFileSync(themePath, 'utf8'));
    vsCode = await grammarWith({
        settings: [
            { settings: { foreground: vs.colors['editor.foreground'], background: vs.colors['editor.background'] } },
            ...embeddedRule(vs),       // the one rule the page adds to it
            ...vs.tokenColors,
        ],
    });

    const converted = await convertTheme(themePath);
    playgroundTm = await grammarWith(converted.textmate);
    const { monaco } = converted;
    assert.equal(monaco.inherit, true, 'the test builds Monaco\'s inherited rules; if the theme stops inheriting, follow it');
    // As cufet-language.ts defines it, and as StandaloneTheme.tokenTheme then assembles it: the
    // base theme's rules, the editor colours as the default rule, then the theme's own rules.
    const rules = [...monaco.rules, ...monacoRulesFor(playgroundTm.colorMap)];
    monacoTheme = TokenTheme.createFromRawTokenTheme([
        ...vs_dark.rules,
        { token: '', foreground: monaco.colors['editor.foreground'], background: monaco.colors['editor.background'] },
        ...rules,
    ], []);
});

test('the playground colours every reference example as VS Code does', () => {
    const monacoColours = monacoTheme.getColorMap().map(c => c?.toString().toUpperCase());
    const differences = new Map();
    let compared = 0;
    for (const { file, lines } of examples()) {
        let vsState = textmate.INITIAL;
        let pgState = textmate.INITIAL;
        for (const line of lines) {
            const scoped = vsCode.grammar.tokenizeLine(line, vsState);
            const expected = vsCode.grammar.tokenizeLine2(line, vsState);
            const actual = playgroundTm.grammar.tokenizeLine2(line, pgState);
            vsState = scoped.ruleStack;
            pgState = actual.ruleStack;
            const shown = monacoTokens(actual.tokens);
            for (const token of scoped.tokens) {
                const text = line.slice(token.startIndex, token.endIndex);
                if (!text.trim()) continue;
                let meta = 0;
                for (let i = 0; i < expected.tokens.length && expected.tokens[i] <= token.startIndex; i += 2)
                    meta = expected.tokens[i + 1];
                const name = shown.findLast(t => t.startIndex <= token.startIndex)?.scopes ?? '';
                const m = monacoTheme.match(0, name);
                const want = `${vsCode.colorMap[FOREGROUND(meta)]?.toUpperCase()}${STYLE[FONT_STYLE(meta) & 3]}`;
                const got = `${monacoColours[FOREGROUND(m)]}${STYLE[FONT_STYLE(m) & 3]}`;
                compared++;
                if (want === got) continue;
                const key = `${token.scopes.at(-1)}: VS Code ${want}, playground ${got}`;
                if (!differences.has(key)) differences.set(key, `${file}: \`${text}\` in "${line.trim()}"`);
            }
        }
    }
    assert.ok(compared > 5000, `only ${compared} tokens compared — did the examples move?`);
    assert.deepEqual([...differences].map(([k, v]) => `${k} — e.g. ${v}`), []);
});

test('a hole is coloured as code, not as the text around it', () => {
    const line = 'State "Hop {the hops} of {"a {the} b"}!". The';
    const { tokens } = playgroundTm.grammar.tokenizeLine2(line, textmate.INITIAL);
    const colourAt = at => {
        let meta = 0;
        for (let i = 0; i < tokens.length && tokens[i] <= at; i += 2) meta = tokens[i + 1];
        return playgroundTm.colorMap[FOREGROUND(meta)];
    };
    const plain = colourAt(line.lastIndexOf('The')), text = colourAt(line.indexOf('Hop'));
    assert.notEqual(plain, text);
    assert.equal(colourAt(line.indexOf('the')), plain, '`the` in a hole is not the colour of `The` outside one');
    assert.equal(colourAt(line.lastIndexOf('the')), plain, 'nor in a hole inside a hole');
    assert.equal(colourAt(line.indexOf(' of ') + 1), text, 'the text after a hole is text again');
    assert.equal(colourAt(line.indexOf(' b"') + 1), text, 'and so is text inside a hole');
});

test('Monaco still knows a string from a comment from code, for quotes and brackets', () => {
    // Monaco decides where to auto-close a quote from the token's name (`notIn: ['string',
    // 'comment']` in cufet-language.ts), and a colour-named token carries no scope. The type rides
    // along as the name's last segment; this checks it arrives.
    const line = 'State "a {x} b". // done';
    const { tokens } = playgroundTm.grammar.tokenizeLine2(line, textmate.INITIAL);
    const named = monacoTokens(tokens).map((t, i, all) =>
        [line.slice(t.startIndex, all[i + 1]?.startIndex ?? line.length), t.scopes]);
    const nameOf = text => named.find(([t]) => t.includes(text))?.[1] ?? '';
    assert.match(nameOf('State'), /^tm\d+-\d+$/, 'a keyword is plain code');
    assert.match(nameOf(' b'), /\.string$/, 'text in a string is a string');
    assert.match(nameOf('done'), /\.comment$/, 'a comment is a comment');
});
