// The Field Guide's panel: a list of every entry, numbered, with the ones not found yet left blank,
// and one entry at a time in full. It sits beside the program, so an entry can be read while typing.

import { ENTRIES } from './field-guide-entries';
import type { Entry, EntryId } from './field-guide-entries';

interface Parts {
    /** Opens and closes the panel; carries the count of entries found since it was last open. */
    button: HTMLButtonElement;
    panel: HTMLElement;
    /** The page's own little markdown, and its colouring of code. */
    inline: (text: string) => string;
    colourAsCode: (element: HTMLElement) => void;
}

export class FieldGuide {
    private readonly found = new Set<string>();
    /** Found, and not looked at yet. */
    private readonly fresh = new Set<string>();
    private showing: Entry | null = null;

    constructor(private readonly parts: Parts) {
        parts.button.addEventListener('click', () => this.open(this.closed));
        parts.panel.addEventListener('keydown', event => {
            // ⚠ The page reads Enter and Space anywhere as "next bubble", so a press in here must not
            // reach it: Enter on the link to the full rules turned the page's bubble instead.
            event.stopPropagation();
            if (event.key === 'Escape') { this.open(false); parts.button.focus(); }
        });
        this.paint();
    }

    private get closed(): boolean { return this.parts.panel.hasAttribute('hidden'); }

    /** New entries. `quietly`: from a lesson the player has skipped past, so nothing lights up. */
    find(ids: readonly EntryId[], quietly = false): void {
        for (const id of ids) {
            if (this.found.has(id)) continue;
            this.found.add(id);
            if (!quietly) this.fresh.add(id);
        }
        this.paint();
    }

    private open(on: boolean): void {
        this.parts.panel.hidden = !on;
        document.body.classList.toggle('guide-open', on);
        this.parts.button.setAttribute('aria-expanded', String(on));
        this.showing = null;
        this.paint();
        if (on) this.parts.panel.querySelector<HTMLElement>('.guide-close')?.focus();
    }

    private paint(): void {
        const { button, panel } = this.parts;
        const unseen = this.fresh.size;
        const count = button.querySelector<HTMLElement>('.count')!;
        count.textContent = String(unseen);
        count.hidden = unseen === 0;
        button.classList.toggle('lit', unseen > 0 && this.closed);
        button.setAttribute('aria-label', unseen > 0 ? `Field Guide, ${unseen} new` : 'Field Guide');
        if (this.closed) return;
        // ★ Repainted whole when something is found while it is open. Keep the reader's place, and
        // the focus, which a replaced button would drop on the floor.
        const at = panel.querySelector('.guide-body')?.scrollTop ?? 0;
        const focused = panel.contains(document.activeElement)
            ? (document.activeElement as HTMLElement).dataset['key'] : undefined;
        panel.replaceChildren(this.head(), this.showing ? this.entry(this.showing) : this.list());
        panel.querySelector('.guide-body')!.scrollTop = at;
        if (focused) panel.querySelector<HTMLElement>(`[data-key="${focused}"]`)?.focus();
    }

    private head(): HTMLElement {
        const head = document.createElement('div');
        head.className = 'pane-head';
        const title = document.createElement('h2');
        title.textContent = 'Field Guide';
        const tally = document.createElement('span');
        tally.className = 'guide-tally';
        tally.textContent = `${this.found.size} of ${ENTRIES.length}`;
        const close = document.createElement('button');
        close.type = 'button';
        close.className = 'guide-close';
        close.dataset['key'] = 'close';
        close.textContent = '✕';
        close.setAttribute('aria-label', 'Close the Field Guide');
        close.addEventListener('click', () => { this.open(false); this.parts.button.focus(); });
        head.append(title, tally, close);
        return head;
    }

    private list(): HTMLElement {
        const list = document.createElement('ol');
        list.className = 'guide-body guide-list';
        for (const entry of ENTRIES as readonly Entry[]) {
            const row = document.createElement('li');
            if (this.found.has(entry.id)) {
                const button = document.createElement('button');
                button.type = 'button';
                button.dataset['key'] = entry.id;
                button.append(numberOf(entry), entry.name);
                if (this.fresh.has(entry.id)) {
                    const mark = document.createElement('span');
                    mark.className = 'guide-new';
                    mark.textContent = 'new';
                    button.append(mark);
                }
                button.addEventListener('click', () => this.show(entry));
                row.append(button);
            } else {
                row.className = 'unfound';
                const blank = document.createElement('span');
                blank.className = 'guide-blank';
                blank.setAttribute('role', 'img');
                blank.setAttribute('aria-label', 'not found yet');
                row.append(numberOf(entry), blank);
            }
            list.append(row);
        }
        return list;
    }

    private show(entry: Entry): void {
        this.fresh.delete(entry.id);
        this.showing = entry;
        this.paint();
        this.parts.panel.querySelector('.guide-body')!.scrollTop = 0;
        this.parts.panel.querySelector<HTMLElement>('.guide-back')?.focus();
    }

    private entry(entry: Entry): HTMLElement {
        const body = document.createElement('div');
        body.className = 'guide-body guide-entry';
        const back = document.createElement('button');
        back.type = 'button';
        back.className = 'guide-back';
        back.dataset['key'] = 'back';
        back.textContent = '‹ All entries';
        back.addEventListener('click', () => {
            this.showing = null;
            this.paint();
            this.parts.panel.querySelector<HTMLElement>(`[data-key="${entry.id}"]`)?.focus();
        });

        const name = document.createElement('h3');
        name.append(numberOf(entry), entry.name);
        if (entry.mark) {
            const mark = document.createElement('code');
            mark.textContent = entry.mark;
            name.append(mark);
        }
        const kind = document.createElement('p');
        kind.className = 'guide-kind';
        kind.textContent = entry.kind;
        const means = document.createElement('p');
        means.innerHTML = this.parts.inline(entry.means);

        const code = document.createElement('pre');
        code.className = 'guide-code';
        code.textContent = entry.example.code;
        this.parts.colourAsCode(code);
        const label = document.createElement('p');
        label.className = 'faint';
        label.textContent = 'Says:';
        const says = document.createElement('pre');
        says.textContent = entry.example.says.join('\n');
        body.append(back, name, kind, means, code, label, says);

        if (entry.page) {
            const link = document.createElement('a');
            link.href = `./reference/${entry.page}.html`;
            // A tab of its own: the lesson would start over on the way back.
            link.target = '_blank';
            link.rel = 'noopener';
            link.dataset['key'] = 'page';
            link.textContent = 'The full rules';
            body.append(link);
        }
        return body;
    }
}

function numberOf(entry: Entry): HTMLElement {
    const number = document.createElement('span');
    number.className = 'guide-number';
    number.textContent = String((ENTRIES as readonly Entry[]).indexOf(entry) + 1).padStart(3, '0');
    return number;
}
