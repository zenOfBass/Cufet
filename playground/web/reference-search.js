// The search box in the reference's header. The matching is in reference-search-core.js; this is
// only the box, its list, and the keys.
//
// The box is in every page's HTML but hidden; this script shows it. Without the script there is no
// box that does nothing, and the pages work as they always did.
//
// search.json is fetched the first time the box is used, not when the page loads: most visits to a
// page never search, and need not download every page's text.

import { search, snippetHtml, escapeHtml, wordsOf } from './reference-search-core.js';

const root = document.querySelector('.search');
if (root) {
    const input = root.querySelector('input');
    const list = root.querySelector('ul');
    root.hidden = false;

    let entries = null;
    let loading = null;
    let shown = [];
    let active = -1;

    const load = () => loading ??= fetch('./search.json')
        .then(response => response.ok ? response.json() : Promise.reject(new Error(response.statusText)))
        .then(data => { entries = data; })
        .catch(() => { entries = []; list.dataset.failed = 'true'; });

    const hrefOf = entry => `./${entry.page}.html${entry.heading === entry.title ? '' : `#${entry.id}`}`;

    function close() {
        list.hidden = true;
        input.setAttribute('aria-expanded', 'false');
        input.removeAttribute('aria-activedescendant');
        shown = [];
        active = -1;
    }

    function render() {
        const query = input.value;
        if (!query.trim()) { close(); return; }
        if (!entries) { load().then(() => { if (input.value === query) render(); }); return; }
        shown = search(entries, query);
        const words = wordsOf(query);
        if (list.dataset.failed) {
            list.innerHTML = '<li class="search-none">The search index did not load.</li>';
        } else if (!shown.length) {
            list.innerHTML = `<li class="search-none">Nothing found for “${escapeHtml(query.trim())}”.</li>`;
        } else {
            list.innerHTML = shown.map((entry, i) => `<li role="option" id="search-${i}" aria-selected="false">`
                + `<a href="${hrefOf(entry)}" tabindex="-1">`
                + `<span class="search-where">${escapeHtml(entry.title)}`
                + (entry.heading === entry.title ? '' : ` <span class="search-section">› ${escapeHtml(entry.heading)}</span>`)
                + `</span><span class="search-snippet">${snippetHtml(entry.text, words)}</span></a></li>`).join('');
        }
        list.hidden = false;
        input.setAttribute('aria-expanded', 'true');
        select(shown.length ? 0 : -1);
    }

    function select(i) {
        const items = list.querySelectorAll('[role="option"]');
        items[active]?.setAttribute('aria-selected', 'false');
        active = i;
        if (active < 0) { input.removeAttribute('aria-activedescendant'); return; }
        items[active].setAttribute('aria-selected', 'true');
        items[active].scrollIntoView({ block: 'nearest' });
        input.setAttribute('aria-activedescendant', items[active].id);
    }

    input.addEventListener('focus', () => { load(); if (input.value.trim()) render(); });
    input.addEventListener('input', render);
    input.addEventListener('keydown', event => {
        if (event.key === 'ArrowDown' && shown.length) {
            select((active + 1) % shown.length);
        } else if (event.key === 'ArrowUp' && shown.length) {
            select((active - 1 + shown.length) % shown.length);
        } else if (event.key === 'Enter' && active >= 0) {
            location.href = hrefOf(shown[active]);
            close();
        } else if (event.key === 'Escape') {
            if (!list.hidden) close();
            else input.blur();
        } else {
            return;
        }
        event.preventDefault();
    });

    // A click anywhere else puts the list away; a click on a result follows its link as usual.
    document.addEventListener('pointerdown', event => { if (!root.contains(event.target)) close(); });

    // `/` reaches the box from anywhere on the page, unless something else is being typed into.
    document.addEventListener('keydown', event => {
        if (event.key !== '/' || event.ctrlKey || event.metaKey || event.altKey) return;
        const target = event.target;
        if (target instanceof HTMLElement && (target.isContentEditable || /^(INPUT|TEXTAREA|SELECT)$/.test(target.tagName))) return;
        event.preventDefault();
        input.focus();
        input.select();
    });
}
