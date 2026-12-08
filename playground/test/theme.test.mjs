// The playground's editor colours Cufet as VS Code does.
//
// Two routes from one theme: VS Code (and the reference pages, build-reference.mjs) match the theme
// against a token's whole TextMate scope stack; the playground converts the theme to Monaco rules
// (build-theme.mjs) and hands Monaco each token's innermost scope (web/cufet-language.ts). This
// colours every example in docs/reference/ both ways and compares colour and style, token by token.
//
// ★ Found on its first run (2026-12-07): every number, bit literal, boolean and escape was BOLD in
// the playground and not in VS Code — the converter dropped the theme's `"fontStyle": ""`.

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import textmate from 'vscode-textmate';
import oniguruma from 'vscode-oniguruma';
import { convertTheme } from '../build-theme.mjs';
import { TokenTheme } from '../node_modules/monaco-editor/esm/vs/editor/common/languages/supports/tokenization.js';
import { vs_dark } from '../node_modules/monaco-editor/esm/vs/editor/standalone/common/themes.js';

const here = dirname(fileURLToPath(import.meta.url));
const playground = join(here, '..');
const repoRoot = join(playground, '..');
const themePath = join(playground, 'vendor', 'arctic-candy-dark', 'Arctic Candy Darker-color-theme.json');
const grammarPath = join(repoRoot, 'editors', 'vscode', 'syntaxes', 'cufet.tmLanguage.json');

// vscode-textmate packs a token's colour and style into one number; Monaco packs them the same way.
const FONT_STYLE = m => (m & 0x00007800) >>> 11;
const FOREGROUND = m => (m & 0x00ff8000) >>> 15;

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

async function vsCodeColouring() {
    const wasm = readFileSync(join(playground, 'node_modules', 'vscode-oniguruma', 'release', 'onig.wasm'));
    await oniguruma.loadWASM(wasm.buffer.slice(wasm.byteOffset, wasm.byteOffset + wasm.byteLength));
    const vs = JSON.parse(readFileSync(themePath, 'utf8'));
    const grammarText = readFileSync(grammarPath, 'utf8');
    const registry = new textmate.Registry({
        onigLib: Promise.resolve({
            createOnigScanner: p => new oniguruma.OnigScanner(p),
            createOnigString: s => new oniguruma.OnigString(s),
        }),
        loadGrammar: async scope => scope === 'source.cufet' ? textmate.parseRawGrammar(grammarText, grammarPath) : null,
        theme: {
            settings: [
                { settings: { foreground: vs.colors['editor.foreground'], background: vs.colors['editor.background'] } },
                ...vs.tokenColors,
            ],
        },
    });
    return { grammar: await registry.loadGrammar('source.cufet'), colors: registry.getColorMap() };
}

/** The playground's colouring, built as Monaco builds it for a theme with `inherit: true`. */
async function playgroundColouring() {
    const { monaco } = await convertTheme(themePath);
    assert.equal(monaco.base, 'vs-dark');
    assert.equal(monaco.inherit, true, 'the test builds Monaco\'s inherited rules; if the theme stops inheriting, follow it');
    // As StandaloneTheme.tokenTheme: the base theme's rules, then the editor colours as the default
    // rule, then the theme's own.
    const rules = [
        ...vs_dark.rules,
        { token: '', foreground: monaco.colors['editor.foreground'], background: monaco.colors['editor.background'] },
        ...monaco.rules,
    ];
    const theme = TokenTheme.createFromRawTokenTheme(rules, []);
    return { theme, colors: theme.getColorMap().map(c => c?.toString()) };
}

test('the playground colours every reference example as VS Code does', async () => {
    const vsCode = await vsCodeColouring();
    const playgroundTheme = await playgroundColouring();

    const differences = new Map();
    const inInterpolation = new Map();
    let compared = 0;
    for (const { file, lines } of examples()) {
        let stack = textmate.INITIAL;
        for (const line of lines) {
            const scoped = vsCode.grammar.tokenizeLine(line, stack);
            const encoded = vsCode.grammar.tokenizeLine2(line, stack);
            stack = scoped.ruleStack;
            for (const token of scoped.tokens) {
                const text = line.slice(token.startIndex, token.endIndex);
                if (!text.trim()) continue;
                let meta = 0;
                for (let i = 0; i < encoded.tokens.length && encoded.tokens[i] <= token.startIndex; i += 2)
                    meta = encoded.tokens[i + 1];
                // What the playground passes Monaco: the innermost scope alone (cufet-language.ts).
                const innermost = token.scopes.at(-1);
                const m = playgroundTheme.theme.match(0, innermost);
                const want = `${vsCode.colors[FOREGROUND(meta)]?.toUpperCase()}${['', ' italic', ' bold', ' bold italic'][FONT_STYLE(meta) & 3]}`;
                const got = `${playgroundTheme.colors[FOREGROUND(m)]?.toUpperCase()}${['', ' italic', ' bold', ' bold italic'][FONT_STYLE(m) & 3]}`;
                compared++;
                if (want === got) continue;
                const where = token.scopes.some(s => s.startsWith('meta.interpolation')) ? inInterpolation : differences;
                const key = `${innermost}: VS Code ${want}, playground ${got}`;
                if (!where.has(key)) where.set(key, `${file}: \`${text}\` in "${line.trim()}"`);
            }
        }
    }

    assert.ok(compared > 5000, `only ${compared} tokens compared — did the examples move?`);
    assert.deepEqual([...differences].map(([k, v]) => `${k} — e.g. ${v}`), []);

    // ⚠ PROVISIONAL, waiting on a decision (2026-12-07): inside a string's `{…}`, VS Code and the
    // reference fall back to the string's colour, because the theme has no rule for the
    // interpolation scopes; the playground passes Monaco only the innermost scope, so it has nothing
    // to fall back to and shows plain text. Whether code in `{…}` should look like the string or
    // like code is not decided. When it is, this half of the test goes — it fails on purpose once
    // the two agree, so that it cannot linger.
    assert.ok(inInterpolation.size > 0,
        'the playground now colours string interpolation as VS Code does: remove this provisional check');
});
