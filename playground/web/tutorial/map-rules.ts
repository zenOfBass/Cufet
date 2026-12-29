// What the map shows, and what is open on it (tutorial/DESIGN.md, "The map"). No page in here, so the
// test can check the whole map: every place reachable, and every line able to open what it leads to.

export interface Place {
    id: string;
    name: string;
    /** A lesson of the way here, by number. The garden's places have none. */
    lesson?: number;
    /** On the main way, or a side trip. */
    main: boolean;
    /** What has to be done first. ★ Never more than one: see map-export.py. */
    needs: string[];
    /** One line about it, for somebody who doesn't know its name yet. */
    says: string;
    at: [number, number];
}

export type State = 'done' | 'open' | 'hidden';

/** The places beside each place. */
export function neighbors(lines: [string, string][]): Map<string, string[]> {
    const near = new Map<string, string[]>();
    for (const [a, b] of lines) {
        near.set(a, [...near.get(a) ?? [], b]);
        near.set(b, [...near.get(b) ?? [], a]);
    }
    return near;
}

/**
 * A place opens when what it needs is done and a place beside it is: so finishing a place names the
 * ones beside it. The first lesson is always open; nothing comes before it.
 */
export function stateOf(place: Place, done: ReadonlySet<string>, near: Map<string, string[]>): State {
    if (done.has(place.id)) return 'done';
    if (place.lesson === 1) return 'open';
    const ready = place.needs.every(n => done.has(n)) && (near.get(place.id) ?? []).some(n => done.has(n));
    return ready ? 'open' : 'hidden';
}

/**
 * How a line is drawn. ★ One rule, for the lessons and the garden alike: solid is a way the player
 * has been, dashed is one they haven't. `near` and `far` are both dashed; `far` joins two hidden places.
 */
export function lineKind(a: State, b: State): 'walked' | 'near' | 'far' {
    if (a === 'done' && b === 'done') return 'walked';
    return a === 'hidden' && b === 'hidden' ? 'far' : 'near';
}

const KEPT = 'cufet-tutorial-done';

/** What the player has done, kept in their own browser: the page saves nothing anywhere else. */
export function doneSoFar(storage: Pick<Storage, 'getItem'> | null): Set<string> {
    try { return new Set(JSON.parse(storage?.getItem(KEPT) ?? '[]') as string[]); } catch { return new Set(); }
}

/**
 * Where a player who comes back without naming a lesson goes on: the first lesson of the way here that isn't
 * done, or the garden, once they all are.
 */
export function whereToGoOn(done: ReadonlySet<string>, lessons: readonly number[]): number | 'garden' {
    return lessons.find(n => !done.has(`lesson${n}`)) ?? 'garden';
}

export function markDone(storage: Pick<Storage, 'getItem' | 'setItem'> | null, id: string): Set<string> {
    const done = doneSoFar(storage);
    done.add(id);
    try { storage?.setItem(KEPT, JSON.stringify([...done])); } catch { /* not kept: a private window */ }
    return done;
}
