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
import { search, snippetHtml } from '../web/reference-search-core.js';

const here = dirname(fileURLToPath(import.meta.url));
const playground = join(here, '..');
const repoRoot = join(playground, '..');
const docsDir = join(repoRoot, 'docs', 'reference');

const inputs = {
    grammarPath: join(repoRoot, 'editors', 'vscode', 'syntaxes', 'cufet.tmLanguage.json'),
    onigWasmPath: join(playground, 'node_modules', 'vscode-oniguruma', 'release', 'onig.wasm'),
    themePath: join(playground, 'vendor', 'arctic-candy-dark', 'Arctic Candy Darker-color-theme.json'),
    webDir: join(playground, 'web'),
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

test('every heading can be linked to, and no id repeats on a page', () => {
    for (const page of readdirSync(outDir).filter(f => f.endsWith('.html'))) {
        const html = readFileSync(join(outDir, page), 'utf8');
        // The contents down the side have h2/h3 too; only the page's own headings must carry an id.
        const main = /<main[^>]*>([\s\S]*)<\/main>/.exec(html)?.[1] ?? '';
        const own = [...main.matchAll(/<h[1-6]( id="([^"]+)")?>/g)];
        assert.ok(own.length > 0, `${page} has no headings`);
        const ids = own.map(m => m[2]);
        assert.ok(ids.every(Boolean), `${page} has a heading without an id`);
        assert.equal(new Set(ids).size, ids.length, `${page} repeats a heading id: ${ids.join(', ')}`);
    }
    assert.match(readFileSync(join(outDir, 'define.html'), 'utf8'), /<h2 id="see-also">See also<\/h2>/);
});

test('the skip link reaches the page, past the header and the contents', () => {
    const html = readFileSync(join(outDir, 'define.html'), 'utf8');
    const skip = html.indexOf('<a class="skip" href="#content">');
    assert.ok(skip >= 0, 'no skip link');
    assert.ok(skip < html.indexOf('<header') && skip < html.indexOf('<nav class="side"'), 'the skip link is not the first stop');
    assert.match(html, /<main class="page" id="content">/);
});

test('a repeated heading on one page gets an id of its own', async () => {
    const inputs = tinyReference({
        'index.md': '# Contents\n\n## Types\n\n[one](one.md)\n',
        'one.md': '# one\n\n## Notes\n\n## Notes\n',
    });
    await buildReference(inputs);
    const html = readFileSync(join(inputs.outDir, 'one.html'), 'utf8');
    assert.match(html, /<h2 id="notes">Notes<\/h2>[\s\S]*<h2 id="notes-2">Notes<\/h2>/);
});

test('the playground links to these pages, not to the Markdown on GitHub', () => {
    const playgroundPage = readFileSync(join(playground, 'web', 'index.html'), 'utf8');
    const link = /<a href="([^"]+)">Reference<\/a>/.exec(playgroundPage)?.[1];
    assert.equal(link, './reference/index.html', 'the playground\'s Reference link');
    // build.mjs writes the pages to site/reference/, beside the playground's own index.html.
    assert.ok(slugs.includes('index'), 'the reference has no index page for the link to reach');
});

// ── Search ──────────────────────────────────────────────────────────────────────────────────────

const searchIndex = () => JSON.parse(readFileSync(join(outDir, 'search.json'), 'utf8'));

test('the search index holds every section of every page, and each one\'s link lands on it', () => {
    const entries = searchIndex();
    for (const slug of slugs.filter(s => s !== 'index')) {
        const html = readFileSync(join(outDir, `${slug}.html`), 'utf8');
        const main = /<main[^>]*>([\s\S]*)<\/main>/.exec(html)[1];
        const headings = [...main.matchAll(/<h[12] id="([^"]+)"/g)].map(m => m[1]);
        const ids = entries.filter(e => e.page === slug).map(e => e.id);
        assert.deepEqual(ids, headings, `${slug}'s sections in the search index`);
    }
    assert.ok(!entries.some(e => e.page === 'index'), 'the contents page should not be searched');
    const examples = entries.find(e => e.page === 'becomes' && e.heading === 'Examples');
    assert.match(examples?.text ?? '', /\bbecomes\b/, 'an Examples section should hold its examples\' code');
});

test('a page found by its title comes before the pages that only mention it', () => {
    const entries = searchIndex();
    const first = search(entries, 'define');
    assert.equal(first[0].page, 'define', 'the Define page first');
    assert.equal(first[0].heading, first[0].title, '…at its top, not one of its sections');
    const titled = first.slice(1, 4).map(e => e.title).sort();
    assert.deepEqual(titled, ['Define interface', 'Define object', 'Define shorthand']);
    assert.deepEqual(search(entries, 'Define')[0], first[0], 'capitals do not matter');
});

test('a section is found by its heading together with its page', () => {
    const [first] = search(searchIndex(), 'series syntax');
    assert.equal(first.page, 'series');
    assert.equal(first.heading, 'Syntax');
});

test('every word of a search must appear, and an empty search finds nothing', () => {
    const entries = searchIndex();
    const found = search(entries, 'channel close');
    assert.ok(found.length > 0, 'nothing found for "channel close"');
    for (const e of found) {
        const all = `${e.title} ${e.heading} ${e.text}`.toLowerCase();
        assert.ok(all.includes('channel') && all.includes('close'), `${e.page} › ${e.heading} lacks a word`);
    }
    assert.deepEqual(search(entries, 'zzzqqq'), []);
    assert.deepEqual(search(entries, '   '), []);
});

test('a snippet marks the words found and escapes the page\'s own text', () => {
    const html = snippetHtml('Write <a> & then Define it.', ['define']);
    assert.equal(html, 'Write &lt;a&gt; &amp; then <mark>Define</mark> it.');
    const long = snippetHtml(`${'word '.repeat(60)}needle ${'word '.repeat(60)}`.trim(), ['needle']);
    assert.ok(long.startsWith('…') && long.endsWith('…') && long.includes('<mark>needle</mark>'), long);
});

test('every page carries the search box, hidden until its script shows it', () => {
    for (const slug of ['index', 'define']) {
        const html = readFileSync(join(outDir, `${slug}.html`), 'utf8');
        assert.match(html, /<div class="search" role="search" hidden>/, `${slug}.html's search box`);
        assert.match(html, /<script type="module" src="\.\/reference-search\.js"><\/script>/);
    }
    for (const file of ['reference-search.js', 'reference-search-core.js', 'search.json'])
        assert.ok(existsSync(join(outDir, file)), `${file} was not written`);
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
