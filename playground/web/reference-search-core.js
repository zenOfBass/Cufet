// Search over the language reference: the matching and ranking, with no page in sight, so that
// test/reference.test.mjs can check them under Node. reference-search.js is the box that uses them.
//
// An entry is one section of one page, as build-reference.mjs writes them into search.json:
//   { page, id, title, heading, text }
// where `heading` equals `title` for a page's own first section (what comes before its first `##`).

/** The words of a query, lower-cased. Every one must appear for an entry to match. */
export function wordsOf(query) {
    return query.toLowerCase().split(/\s+/).filter(Boolean);
}

/**
 * The entries matching every word of `query`, best first:
 *   1. the page whose title IS the query (`define` → Define);
 *   2. pages whose title holds every word (`define` → Define object, Define interface, …);
 *   3. sections found by their heading (`series syntax` → series › Syntax);
 *   4. the rest, the ones saying the words most often first.
 * A section's page title counts as part of it, so `series syntax` finds series › Syntax.
 * Ties keep the index's order.
 */
export function search(entries, query, limit = 20) {
    const words = wordsOf(query);
    if (!words.length) return [];
    const phrase = words.join(' ');
    const hits = [];
    entries.forEach((entry, order) => {
        const title = entry.title.toLowerCase();
        const heading = entry.heading.toLowerCase();
        const text = entry.text.toLowerCase();
        const top = entry.heading === entry.title;
        const named = `${title} ${heading}`;
        if (!words.every(w => named.includes(w) || text.includes(w))) return;
        let tier = 3;
        if (top && title === phrase) tier = 0;
        else if (top && words.every(w => title.includes(w))) tier = 1;
        else if (!top && words.every(w => named.includes(w)) && words.some(w => heading.includes(w))) tier = 2;
        const said = words.reduce((n, w) => n + occurrences(text, w), 0);
        hits.push({ entry, tier, said, order });
    });
    hits.sort((a, b) => a.tier - b.tier || b.said - a.said || a.order - b.order);
    return hits.slice(0, limit).map(h => h.entry);
}

function occurrences(text, word) {
    let n = 0;
    for (let at = text.indexOf(word); at >= 0; at = text.indexOf(word, at + word.length)) n++;
    return n;
}

export function escapeHtml(s) {
    return s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

/**
 * A short piece of `text` around the first of `words` it holds, as HTML, every word in it marked.
 * Escaped here: the text is the page's, and goes into the page as HTML.
 */
export function snippetHtml(text, words, length = 150) {
    const lower = text.toLowerCase();
    const firsts = words.map(w => lower.indexOf(w)).filter(i => i >= 0);
    const first = firsts.length ? Math.min(...firsts) : 0;
    let start = Math.max(0, first - 40);
    if (start > 0) {
        const space = text.indexOf(' ', start);
        if (space >= 0 && space < first) start = space + 1;
    }
    let end = Math.min(text.length, start + length);
    if (end < text.length) {
        const space = text.lastIndexOf(' ', end);
        if (space > first) end = space;
    }
    const piece = text.slice(start, end);
    const pattern = words.length
        ? new RegExp(`(${words.map(w => w.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('|')})`, 'gi')
        : null;
    const marked = pattern
        ? piece.split(pattern).map((part, i) => i % 2 ? `<mark>${escapeHtml(part)}</mark>` : escapeHtml(part)).join('')
        : escapeHtml(piece);
    return `${start > 0 ? '…' : ''}${marked}${end < text.length ? '…' : ''}`;
}
