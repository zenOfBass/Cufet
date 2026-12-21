// The map of the garden (tutorial/DESIGN.md, "The map"): every place, and the lines between them.
// Places done and open have their names; the rest are small dots, so there is more to find.

import { PLACES, LINES } from './map-places';
import { neighbours, stateOf } from './map-rules';
import type { Place, State } from './map-rules';

const SVG = 'http://www.w3.org/2000/svg';
const near = neighbours(LINES);
const byId = new Map(PLACES.map(p => [p.id, p]));

function make<K extends keyof SVGElementTagNameMap>(tag: K, attributes: Record<string, string | number> = {}): SVGElementTagNameMap[K] {
    const element = document.createElementNS(SVG, tag);
    for (const [name, value] of Object.entries(attributes)) element.setAttribute(name, String(value));
    return element;
}

export interface MapParts {
    /** The Map button at the top of the page. */
    button: HTMLButtonElement;
    /** Where the map is drawn: shown over the page while it is open. */
    panel: HTMLElement;
}

export class GardenMap {
    private readonly svg: SVGSVGElement;
    private card: HTMLElement | null = null;
    private named = new Set<string>();
    private whenClosed: (() => void) | null = null;

    /**
     * `done` says what the player has done, and `written` whether a place has its lesson yet. `go`
     * takes them to a place that has one; a place without one says so instead.
     */
    constructor(private readonly parts: MapParts, private readonly done: () => ReadonlySet<string>,
                private readonly written: (place: Place) => boolean,
                private readonly go: (place: Place) => void) {
        const { panel, button } = parts;
        panel.innerHTML = `
            <div class="map-head">
                <div><h2>The garden</h2><p>Pick where to go next. Finishing a place opens up the ones beside it.</p></div>
                <button type="button" class="map-close" aria-label="Close the map">×</button>
            </div>
            <div class="map-key" aria-hidden="true">
                <span><i class="key-open"></i>Open</span><span><i class="key-done"></i>Done</span>
                <span><i class="key-hidden"></i>Not found yet</span><span><em>Slanted</em> names are side trips</span>
            </div>
            <div class="map-scroll"></div>`;
        this.svg = make('svg', { role: 'img', 'aria-label': 'The map of the garden' });
        panel.querySelector('.map-scroll')!.append(this.svg);
        panel.querySelector('.map-close')!.addEventListener('click', () => this.close());
        button.addEventListener('click', () => this.parts.panel.hidden ? void this.open() : this.close());
        panel.addEventListener('keydown', event => event.stopPropagation());   // the lesson underneath must not hear it
        // ★ On the document: closing a card takes the focus with it, and a second Escape went nowhere.
        document.addEventListener('keydown', event => {
            if (event.key !== 'Escape' || !this.isOpen) return;
            event.preventDefault();
            if (this.card) this.closeCard(); else this.close();
        }, true);   // ★ capture: the panel's own listener stops the key on its way up
    }

    get isOpen(): boolean { return !this.parts.panel.hidden; }

    /** Show the map. Resolves when it is closed again. */
    open(): Promise<void> {
        this.parts.panel.hidden = false;
        this.parts.button.setAttribute('aria-expanded', 'true');
        this.draw();
        // A phone sees part of the map at a time: start where the player is.
        const here = [...this.svg.querySelectorAll<SVGGElement>('.place.open')].at(-1) ?? this.svg.querySelector<SVGGElement>('.place');
        here?.scrollIntoView({ block: 'center', inline: 'center' });
        here?.focus({ preventScroll: true });
        return new Promise(resolve => { this.whenClosed = resolve; });
    }

    close(): void {
        this.closeCard();
        this.parts.panel.hidden = true;
        this.parts.button.setAttribute('aria-expanded', 'false');
        this.parts.button.focus();
        const closed = this.whenClosed;
        this.whenClosed = null;
        closed?.();
    }

    private draw(): void {
        const done = this.done();
        const state = (id: string): State => stateOf(byId.get(id)!, done, near);
        const xs = PLACES.map(p => p.at[0]), ys = PLACES.map(p => p.at[1]);
        const left = Math.min(...xs) - 90, top = Math.min(...ys) - 60;
        this.svg.setAttribute('viewBox', `${left} ${top} ${Math.max(...xs) - left + 200} ${Math.max(...ys) - top + 50}`);
        this.svg.replaceChildren();

        for (const [a, b] of LINES) {
            const [sa, sb] = [state(a), state(b)], pa = byId.get(a)!, pb = byId.get(b)!;
            const kind = pa.lesson && pb.lesson ? 'trail' : sa === 'done' && sb === 'done' ? 'walked'
                : sa !== 'hidden' || sb !== 'hidden' ? 'near' : '';
            this.svg.append(make('line', { x1: pa.at[0], y1: pa.at[1], x2: pb.at[0], y2: pb.at[1], class: `line ${kind}` }));
        }
        for (const place of PLACES.filter(p => state(p.id) === 'hidden'))
            this.svg.append(make('circle', { cx: place.at[0], cy: place.at[1], r: 3, class: 'dot' }));

        // Every named dot keeps its own room, and each name goes on whichever side of it is clear.
        const shown = PLACES.filter(p => state(p.id) !== 'hidden');
        const taken = shown.map(p => ({ x: p.at[0] - 9, y: p.at[1] - 9, w: 18, h: 18 }));
        const firstTime = this.named.size === 0;
        for (const place of shown) {
            const s = state(place.id), [x, y] = place.at, w = place.name.length * 7.4 + 26, h = 22;
            const tries = place.lesson ? [[14, -h / 2], [-w - 14, -h / 2]]
                : [[-w / 2, -34], [-w / 2, 12], [12, -h / 2], [-w - 12, -h / 2], [-w / 2, -58], [-w / 2, 36]];
            const fits = (b: { x: number; y: number; w: number; h: number }) =>
                !taken.some(o => b.x < o.x + o.w + 4 && o.x < b.x + b.w + 4 && b.y < o.y + o.h + 3 && o.y < b.y + b.h + 3);
            const box = tries.map(([dx, dy]) => ({ x: x + dx!, y: y + dy!, w, h })).find(fits) ?? { x: x - w / 2, y: y - 34, w, h };
            taken.push(box);

            const g = make('g', {
                class: `place ${s} ${place.main ? 'main' : 'side'}${firstTime || this.named.has(place.id) ? '' : ' new'}`,
                tabindex: 0, role: 'button', 'aria-label': `${place.name}, ${s === 'done' ? 'done' : 'open'}`,
            });
            g.dataset['place'] = place.id;
            if (s === 'open') g.append(make('circle', { cx: x, cy: y, r: place.main ? 8 : 6, class: 'ring' }));
            g.append(make('circle', { cx: x, cy: y, r: place.main ? 7 : 5, class: 'mark' }));
            const tag = make('g', { class: 'tag' }), text = make('text', { x: box.x + w / 2, y: box.y + h / 2 + 1 });
            text.textContent = place.name;
            tag.append(make('rect', { x: box.x, y: box.y, width: w, height: h }), text);
            g.append(tag);
            g.addEventListener('click', () => this.showCard(place, s));
            g.addEventListener('keydown', event => {
                if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); this.showCard(place, s); }
            });
            this.svg.append(g);
        }
        this.named = new Set(shown.map(p => p.id));
    }

    private showCard(place: Place, state: State): void {
        this.closeCard();
        const card = document.createElement('div');
        card.className = `map-card${state === 'done' ? ' is-done' : ''}`;
        card.dataset['place'] = place.id;
        const name = document.createElement('span');
        name.className = 'name';
        name.textContent = place.name;
        const says = document.createElement('p');
        says.textContent = place.says;
        const row = document.createElement('div');
        row.className = 'row';
        if (this.written(place)) {
            const go = document.createElement('button');
            go.type = 'button';
            go.className = 'go';
            go.textContent = state === 'done' ? 'Play it again' : 'Go there';
            go.addEventListener('click', () => this.go(place));
            row.append(go);
        } else {
            // ★ Every garden place is on the map before its lesson is written: say so plainly.
            const note = document.createElement('small');
            note.textContent = "Grace and Hopper haven't been here yet. This place isn't written.";
            row.append(note);
        }
        const close = document.createElement('button');
        close.type = 'button';
        close.className = 'x';
        close.setAttribute('aria-label', 'Close');
        close.textContent = '×';
        close.addEventListener('click', () => this.closeCard());
        card.append(name, close, says, row);
        this.parts.panel.append(card);
        card.querySelector<HTMLButtonElement>('.go, .x')?.focus();
        this.card = card;
    }

    /** And back to the place it was about, so the keyboard carries on from there. */
    private closeCard(): void {
        if (!this.card) return;
        const about = this.card.dataset['place'];
        this.card.remove();
        this.card = null;
        [...this.svg.querySelectorAll<SVGGElement>('.place')].find(g => g.dataset['place'] === about)?.focus();
    }
}
