// The language reference as pages: docs/reference/*.md built by build-reference.mjs.
//
// Needs no built playground: the pages are built here, into a folder of their own, from the same
// grammar, theme and Oniguruma engine build.mjs uses.

import { test, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, mkdtempSync, readFileSync, readdirSync, writeFileSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { buildReference } from '../build-reference.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const playground = join(here, '..');
const repoRoot = join(playground, '..');
const docsDir = join(repoRoot, 'docs', 'reference');

const inputs = {
    grammarPath: join(repoRoot, 'editors', 'vscode', 'syntaxes', 'cufet.tmLanguage.json'),
    onigWasmPath: join(playground, 'node_modules', 'vscode-oniguruma', 'release', 'onig.wasm'),
    themePath: join(playground, 'vendor', 'arctic-candy-dark', 'Arctic Candy Darker-color-theme.json'),
    cssPath: join(playground, 'web', 'reference.css'),
};

let outDir;
let slugs;

before(async () => {
    outDir = mkdtempSync(join(tmpdir(), 'cufet-reference-'));
    slugs = await buildReference({ docsDir, outDir, ...inputs });
});

test('every page of docs/reference becomes a page', () => {
    const sources = readdirSync(docsDir).filter(f => f.endsWith('.md'));
    assert.ok(sources.length > 70, `only ${sources.length} pages found — is docs/reference/ where it was?`);
    assert.equal(slugs.length, sources.length);
    for (const file of sources)
        assert.ok(existsSync(join(outDir, file.replace(/\.md$/, '.html'))), `${file} was not built`);
});

test('every link between pages reaches a page, and none still points at Markdown', () => {
    const missing = [];
    for (const page of readdirSync(outDir).filter(f => f.endsWith('.html'))) {
        const html = readFileSync(join(outDir, page), 'utf8');
        for (const [, href] of html.matchAll(/href="\.\/([^"#]+)/g))
            if (!existsSync(join(outDir, href))) missing.push(`${page} → ${href}`);
        assert.doesNotMatch(html, /href="[^"]*\.md[#"]/, `${page} still links to a .md file`);
    }
    assert.deepEqual(missing, []);
});

test('an example is coloured by the grammar, and its output is not', () => {
    const html = readFileSync(join(outDir, 'becomes.html'), 'utf8');
    const program = /<figure class="code program">([\s\S]*?)<\/figure>/.exec(html)?.[1] ?? '';
    assert.match(program, /<span class="c\d+[^"]*">Define<\/span>/, 'the first example\'s `Define` was not coloured');
    const output = /<figure class="code output">([\s\S]*?)<\/figure>/.exec(html)?.[1] ?? '';
    assert.ok(output.includes('10') && !output.includes('<span'), 'the output block should be plain text');
    const css = readFileSync(join(outDir, 'code.css'), 'utf8');
    assert.match(css, /\.code \.c\d+ \{ color: #[0-9A-Fa-f]{6}/);
});

test('every page lists the whole contents down its side, and marks itself', () => {
    const html = readFileSync(join(outDir, 'define.html'), 'utf8');
    for (const slug of slugs.filter(s => s !== 'index'))
        assert.ok(html.includes(`href="./${slug}.html"`), `define.html's contents leave out ${slug}`);
    assert.match(html, /href="\.\/define\.html" class="here" aria-current="page"/);
});

function tinyReference(pages) {
    const dir = mkdtempSync(join(tmpdir(), 'cufet-reference-src-'));
    for (const [name, text] of Object.entries(pages)) writeFileSync(join(dir, name), text);
    const out = join(dir, 'out');
    mkdirSync(out);
    return { docsDir: dir, outDir: out, ...inputs };
}

test('a link to a page that does not exist stops the build', async () => {
    await assert.rejects(
        buildReference(tinyReference({
            'index.md': '# Contents\n\n## Types\n\n[one](one.md)\n',
            'one.md': '# one\n\nSee [two](two.md).\n',
        })),
        /one\.md links to two\.md/);
});

test('a page the index does not list stops the build', async () => {
    await assert.rejects(
        buildReference(tinyReference({
            'index.md': '# Contents\n\n## Types\n\n[one](one.md)\n',
            'one.md': '# one\n',
            'stray.md': '# stray\n',
        })),
        /pages the index does not list: stray/);
});
