// Builds the language reference — docs/reference/*.md — into static pages under site/reference/.
//
// The pages are the source; this only presents them. Each Markdown file becomes one HTML page,
// with the index's sections down the side, and the code coloured at BUILD time by the same TextMate
// grammar and VS Code theme the playground's editor uses. A reader's browser runs no script to see
// a highlighted example, and an example looks on the page exactly as it does in the editor.
//
// ★ Colouring goes through vscode-textmate's own theme support, not the Monaco rules build-theme.mjs
// makes: the registry matches a theme against the full scope stack, as VS Code does, and hands back
// a colour per token. That is the editor's colouring, not an imitation of it.
//
// ⚠ A broken link stops the build. A page linking to one that does not exist is a reference that
// lies, and it is cheaper to refuse it here than to find it on the site.

import MarkdownIt from 'markdown-it';
import textmate from 'vscode-textmate';
import oniguruma from 'vscode-oniguruma';
import { mkdir, readFile, readdir, writeFile } from 'node:fs/promises';
import { join } from 'node:path';

const { Registry, INITIAL, parseRawGrammar } = textmate;

// ── Colouring ───────────────────────────────────────────────────────────────────────────────────

let onigLoaded = false;

/** A function colouring Cufet source as HTML, and the stylesheet for its classes. */
async function makeHighlighter({ grammarPath, onigWasmPath, themePath }) {
    if (!onigLoaded) {
        const wasm = await readFile(onigWasmPath);
        await oniguruma.loadWASM(wasm.buffer.slice(wasm.byteOffset, wasm.byteOffset + wasm.byteLength));
        onigLoaded = true;
    }
    const vs = JSON.parse(await readFile(themePath, 'utf8'));
    // A VS Code theme's top-level colours become the default rule: what is not otherwise matched.
    const theme = {
        name: vs.name,
        settings: [
            { settings: { foreground: vs.colors?.['editor.foreground'], background: vs.colors?.['editor.background'] } },
            ...(vs.tokenColors ?? []),
        ],
    };
    const grammarText = await readFile(grammarPath, 'utf8');
    const scopeName = JSON.parse(grammarText).scopeName;
    const registry = new Registry({
        onigLib: Promise.resolve({
            createOnigScanner: patterns => new oniguruma.OnigScanner(patterns),
            createOnigString: s => new oniguruma.OnigString(s),
        }),
        loadGrammar: async scope => scope === scopeName ? parseRawGrammar(grammarText, grammarPath) : null,
        theme,
    });
    const grammar = await registry.loadGrammar(scopeName);
    const colorMap = registry.getColorMap();

    // The token metadata vscode-textmate packs into one number (EncodedTokenAttributes).
    const FONT_STYLE = m => (m & 0x00007800) >>> 11;
    const FOREGROUND = m => (m & 0x00ff8000) >>> 15;

    function highlight(source) {
        let state = INITIAL;
        const lines = [];
        for (const line of source.split('\n')) {
            const result = grammar.tokenizeLine2(line, state);
            const tokens = result.tokens;
            let html = '';
            for (let i = 0; i < tokens.length; i += 2) {
                const start = tokens[i];
                const end = i + 2 < tokens.length ? tokens[i + 2] : line.length;
                const text = line.slice(start, end);
                if (!text) continue;
                const meta = tokens[i + 1];
                const classes = [`c${FOREGROUND(meta)}`];
                const style = FONT_STYLE(meta);
                if (style & 1) classes.push('i');
                if (style & 2) classes.push('b');
                if (style & 4) classes.push('u');
                html += `<span class="${classes.join(' ')}">${escapeHtml(text)}</span>`;
            }
            lines.push(html);
            state = result.ruleStack;
        }
        return lines.join('\n');
    }

    const css = colorMap
        .map((color, i) => color ? `.code .c${i} { color: ${color}; }` : '')
        .filter(Boolean)
        .concat(['.code .i { font-style: italic; }', '.code .b { font-weight: 700; }', '.code .u { text-decoration: underline; }'])
        .join('\n');

    return { highlight, css };
}

function escapeHtml(s) {
    return s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

// ── The index, as the side of every page ────────────────────────────────────────────────────────

const LINK = /\[([^\]]+)\]\(([a-z0-9-]+)\.md\)/g;

/** The index's sections, each a list of groups, each a list of links — in the index's order. */
function sectionsOf(indexSource) {
    const sections = [];
    for (const line of indexSource.split(/\r?\n/)) {
        const heading = /^## (.+)$/.exec(line);
        if (heading) { sections.push({ title: heading[1], groups: [] }); continue; }
        const section = sections.at(-1);
        if (!section) continue;
        const links = [...line.matchAll(LINK)].map(m => ({ label: m[1], slug: m[2] }));
        if (!links.length) continue;
        const label = /^\s*-?\s*\*\*([^*]+?):?\*\*/.exec(line)?.[1] ?? null;
        section.groups.push({ label, links });
    }
    return sections;
}

function sideHtml(sections, md, current) {
    const inline = text => md.renderInline(text);
    let html = '<nav class="side" aria-label="Reference contents">\n';
    html += `<a class="side-home${current === 'index' ? ' here' : ''}" href="./index.html">Contents</a>\n`;
    for (const section of sections) {
        html += `<h2>${inline(section.title)}</h2>\n`;
        for (const group of section.groups) {
            if (group.label) html += `<h3>${inline(group.label)}</h3>\n`;
            html += '<ul>\n';
            for (const link of group.links) {
                const here = link.slug === current;
                html += `<li><a href="./${link.slug}.html"${here ? ' class="here" aria-current="page"' : ''}>${inline(link.label)}</a></li>\n`;
            }
            html += '</ul>\n';
        }
    }
    return html + '</nav>';
}

// ── Markdown ────────────────────────────────────────────────────────────────────────────────────

/** What each fence tag shows as. An untagged fence is a Syntax block, written with <placeholders>. */
const FENCES = {
    'cufet': { label: null, highlight: true, kind: 'program' },
    'cufet-fragment': { label: null, highlight: true, kind: 'program' },
    'cufet-refused': { label: 'Refused', highlight: true, kind: 'refused' },
    'output': { label: 'Output', highlight: false, kind: 'output' },
    '': { label: null, highlight: false, kind: 'syntax' },
};

function makeMarkdown(highlight) {
    const md = new MarkdownIt({ html: false, linkify: false, typographer: false });

    md.renderer.rules.fence = (tokens, idx) => {
        const token = tokens[idx];
        const tag = token.info.trim();
        const fence = FENCES[tag];
        if (!fence) throw new Error(`a code block is tagged '${tag}', which the reference does not show`);
        const source = token.content.replace(/\n$/, '');
        const body = fence.highlight ? highlight(source) : escapeHtml(source);
        const label = fence.label ? `<div class="code-label">${fence.label}</div>` : '';
        return `<figure class="code ${fence.kind}">${label}<pre><code>${body}</code></pre></figure>\n`;
    };

    // Every heading gets an id, so a section can be linked to: `## See also` becomes `#see-also`.
    // A repeated heading on one page gets `-2`, `-3`, … rather than an id that is not unique.
    // Given while parsing, not rendering, so the search index reads the same ids the page has.
    md.core.ruler.push('heading_ids', state => {
        const ids = new Map();
        for (let i = 0; i < state.tokens.length; i++) {
            const token = state.tokens[i];
            if (token.type !== 'heading_open') continue;
            const base = plainText(state.tokens[i + 1]).toLowerCase()
                .replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '') || 'section';
            const seen = ids.get(base) ?? 0;
            ids.set(base, seen + 1);
            token.attrSet('id', seen ? `${base}-${seen + 1}` : base);
        }
    });

    // A link to another page is to its HTML; the anchor, if any, comes along.
    const defaultLink = md.renderer.rules.link_open ?? ((t, i, o, e, self) => self.renderToken(t, i, o));
    md.renderer.rules.link_open = (tokens, idx, options, env, self) => {
        const href = tokens[idx].attrGet('href') ?? '';
        const page = /^([a-z0-9-]+)\.md(#.*)?$/.exec(href);
        if (page) {
            env.links.push(page[1]);
            tokens[idx].attrSet('href', `./${page[1]}.html${page[2] ?? ''}`);
        }
        return defaultLink(tokens, idx, options, env, self);
    };
    return md;
}

/** An inline token's words, without their markup: `Define` for "`Define`", a link's text for a link. */
function plainText(inline) {
    return (inline?.children ?? [])
        .map(t => t.type === 'text' || t.type === 'code_inline' ? t.content
            : t.type === 'softbreak' || t.type === 'hardbreak' ? ' ' : '')
        .join('');
}

// ── Search ──────────────────────────────────────────────────────────────────────────────────────

/**
 * A page's sections, as the search reads them: one entry per `#` or `##` heading, holding the
 * words of everything up to the next — prose, examples and output alike. A `###` stays inside its
 * section. See web/reference-search-core.js for what is done with them.
 */
function searchEntries(tokens, page, title) {
    const entries = [];
    let current = null;
    for (let i = 0; i < tokens.length; i++) {
        const token = tokens[i];
        if (token.type === 'heading_open' && (token.tag === 'h1' || token.tag === 'h2')) {
            const heading = token.tag === 'h1' ? title : plainText(tokens[i + 1]);
            current = { page, id: token.attrGet('id'), title, heading, text: [] };
            entries.push(current);
            i++;
            continue;
        }
        if (!current) continue;
        if (token.type === 'inline') current.text.push(plainText(token));
        else if (token.type === 'fence' || token.type === 'code_block') current.text.push(token.content);
    }
    return entries.map(e => ({ ...e, text: e.text.join(' ').replace(/\s+/g, ' ').trim() }));
}

function pageHtml({ title, side, body, isIndex }) {
    return `<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>${escapeHtml(title)}${isIndex ? '' : ' — Cufet Reference'}</title>
  <link rel="icon" href="../rabbit.svg" type="image/svg+xml">
  <link rel="stylesheet" href="../theme-chrome.css">
  <link rel="stylesheet" href="./reference.css">
  <link rel="stylesheet" href="./code.css">
</head>
<body>
  <a class="skip" href="#content">Skip to content</a>
  <header class="bar">
    <a class="brand" href="./index.html">
      <img class="mark" src="../rabbit.svg" alt="" width="20" height="20">
      <span class="name">Cufet</span>
      <span class="tagline">Language Reference</span>
    </a>
    <div class="search" role="search" hidden>
      <input type="search" placeholder="Search  ( / )" aria-label="Search the reference" autocomplete="off" spellcheck="false"
             role="combobox" aria-autocomplete="list" aria-expanded="false" aria-controls="search-results">
      <ul id="search-results" class="search-results" role="listbox" aria-label="Search results" hidden></ul>
    </div>
    <nav>
      <a class="contents-link" href="./index.html">Contents</a>
      <a href="../index.html">Playground</a>
      <a href="https://github.com/zenOfBass/Cufet">GitHub</a>
    </nav>
  </header>
  <div class="layout">
${side}
    <main class="page" id="content">
${body}
    </main>
  </div>
  <script>
    // The contents list is long: scroll it so this page's own entry is in view. Without the script
    // the list still works, it just starts at the top.
    const side = document.querySelector('.side'), here = side?.querySelector('.here');
    if (here) side.scrollTop = here.offsetTop - side.clientHeight / 2;
  </script>
  <script type="module" src="./reference-search.js"></script>
</body>
</html>
`;
}

// ── The build ───────────────────────────────────────────────────────────────────────────────────

/**
 * Writes every page of docs/reference/ as HTML into `outDir`, with its stylesheets, the search
 * index, and the search box's scripts (from `webDir`, with reference.css). Returns the slugs
 * written. Throws on a link to a page that does not exist, or a page the index does not list.
 */
export async function buildReference({ docsDir, outDir, grammarPath, onigWasmPath, themePath, webDir }) {
    const { highlight, css } = await makeHighlighter({ grammarPath, onigWasmPath, themePath });
    const md = makeMarkdown(highlight);

    const files = (await readdir(docsDir)).filter(f => f.endsWith('.md')).sort();
    const slugs = new Set(files.map(f => f.slice(0, -3)));
    if (!slugs.has('index')) throw new Error(`${docsDir} has no index.md`);

    const sections = sectionsOf(await readFile(join(docsDir, 'index.md'), 'utf8'));
    const listed = new Set(sections.flatMap(s => s.groups.flatMap(g => g.links.map(l => l.slug))));
    const unlisted = [...slugs].filter(s => s !== 'index' && !listed.has(s));
    if (unlisted.length) throw new Error(`pages the index does not list: ${unlisted.join(', ')}`);

    await mkdir(outDir, { recursive: true });
    const broken = [];
    const searchIndex = [];
    for (const file of files) {
        const slug = file.slice(0, -3);
        const source = (await readFile(join(docsDir, file), 'utf8')).replace(/\r\n/g, '\n');
        const env = { links: [] };
        // Parsed once: the page and its search entries read the same tokens, so the same ids.
        const tokens = md.parse(source, env);
        const h1 = tokens.findIndex(t => t.type === 'heading_open' && t.tag === 'h1');
        const title = h1 >= 0 ? plainText(tokens[h1 + 1]) : slug;
        const body = md.renderer.render(tokens, md.options, env);
        for (const target of env.links)
            if (!slugs.has(target)) broken.push(`${file} links to ${target}.md`);
        // The contents page is a list of links to the others; searching it finds only their names.
        if (slug !== 'index') searchIndex.push(...searchEntries(tokens, slug, title));
        await writeFile(join(outDir, `${slug}.html`), pageHtml({
            title,
            side: sideHtml(sections, md, slug),
            body,
            isIndex: slug === 'index',
        }));
    }
    if (broken.length) throw new Error(`links to pages that do not exist:\n  ${broken.join('\n  ')}`);

    await writeFile(join(outDir, 'code.css'),
        `/* Generated from the vendored VS Code theme by build-reference.mjs. Do not edit. */\n${css}\n`);
    await writeFile(join(outDir, 'search.json'), JSON.stringify(searchIndex));
    for (const name of ['reference.css', 'reference-search.js', 'reference-search-core.js'])
        await writeFile(join(outDir, name), await readFile(join(webDir, name), 'utf8'));
    return [...slugs];
}
