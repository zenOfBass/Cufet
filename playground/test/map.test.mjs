// The tutorial's map: that it can be walked, and that it never shows a way that isn't one.
//
// ★ Each rule here was something seen on the map and fixed (2026-12-20): a place that stayed a dot
// beside one that was done, because it needed something else too; a line that pointed at a place
// it could never open. The map is generated (tools/curriculum-net/map-export.py), and these hold
// whatever the layout or the net becomes.

import { test, before } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import * as esbuild from 'esbuild';

const here = dirname(fileURLToPath(import.meta.url));
let map;

before(async () => {
    const out = join(mkdtempSync(join(tmpdir(), 'cufet-map-')), 'map.mjs');
    await esbuild.build({
        stdin: { contents: "export * from './map-rules'; export { PLACES, LINES } from './map-places';", resolveDir: join(here, '..', 'web', 'tutorial'), loader: 'ts' },
        bundle: true, format: 'esm', platform: 'node', outfile: out, logLevel: 'silent',
    });
    map = await import(pathToFileURL(out).href);
});

/** Everything a player can finish, from nothing done, playing in any order: and never `without`. */
function reachable(without = new Set()) {
    const near = map.neighbors(map.LINES), done = new Set();
    for (;;) {
        const open = map.PLACES.filter(p => !done.has(p.id) && !without.has(p.id) && map.stateOf(p, done, near) === 'open');
        if (open.length === 0) return done;
        for (const p of open) done.add(p.id);
    }
}

test('every place on the map can be reached', () => {
    const done = reachable();
    assert.deepEqual(map.PLACES.filter(p => !done.has(p.id)).map(p => p.name), []);
});

test('somebody who comes back goes on where they were', () => {
    const lessons = map.PLACES.filter(p => p.lesson).map(p => p.lesson), upTo = n => new Set(lessons.filter(l => l <= n).map(l => `lesson${l}`));
    assert.equal(map.whereToGoOn(new Set(), lessons), 1);
    assert.equal(map.whereToGoOn(upTo(4), lessons), 5);
    assert.equal(map.whereToGoOn(upTo(9), lessons), 'garden');
    assert.equal(map.whereToGoOn(new Set([...upTo(9), 'things']), lessons), 'garden');
});

test('no place needs two others, and each need is a line', () => {
    for (const place of map.PLACES) {
        assert.ok(place.needs.length <= 1, `${place.name} needs ${place.needs.join(' and ')}: whichever is done first would point at it, closed`);
        for (const need of place.needs)
            assert.ok(map.LINES.some(([a, b]) => (a === need && b === place.id) || (b === need && a === place.id)), `${place.name} needs ${need} and has no line to it`);
    }
});

test('no line points at a place it cannot open', () => {
    // A line from A to B misleads when a player can finish A while B still needs something else.
    const byId = new Map(map.PLACES.map(p => [p.id, p]));
    for (const [a, b] of map.LINES)
        for (const [from, to] of [[a, b], [b, a]])
            for (const need of byId.get(to).needs) {
                if (need === from) continue;
                assert.ok(!reachable(new Set([need])).has(from), `finishing ${byId.get(from).name} looks like it opens ${byId.get(to).name}, which still needs ${byId.get(need).name}`);
            }
});

test('the nine lessons are one trail, and the garden starts at Void', () => {
    const lessons = map.PLACES.filter(p => p.lesson).sort((a, b) => a.lesson - b.lesson);
    assert.deepEqual(lessons.map(p => p.lesson), [1, 2, 3, 4, 5, 6, 7, 8, 9]);
    for (let i = 1; i < 9; i++)
        assert.ok(map.LINES.some(([a, b]) => new Set([a, b]).has(`lesson${i}`) && new Set([a, b]).has(`lesson${i + 1}`)), `no line from lesson ${i} to ${i + 1}`);
    const fromVoid = map.LINES.filter(l => l.includes('lesson9')).flat().filter(id => !id.startsWith('lesson'));
    assert.ok(fromVoid.length > 0, 'nothing in the garden opens off Void');
    const near = map.neighbors(map.LINES);
    const first = new Set(map.PLACES.filter(p => map.stateOf(p, new Set(['lesson1', 'lesson2', 'lesson3', 'lesson4', 'lesson5', 'lesson6', 'lesson7', 'lesson8', 'lesson9']), near) === 'open').map(p => p.id));
    assert.deepEqual([...first].sort(), [...fromVoid].sort(), 'what opens after the lessons is what Void leads to');
});

// ★ The lessons once had a dotted line of their own, done or not, and hidden places a solid one, so
// solid meant both "finished" and "never seen" (2026-12-27).
test('a line is solid when both its ends are done, in the lessons and the garden alike', () => {
    const near = map.neighbors(map.LINES), byId = new Map(map.PLACES.map(p => [p.id, p]));
    const done = new Set(['lesson1', 'lesson2', 'lesson3', 'lesson4', 'lesson5', 'lesson6', 'lesson7', 'lesson8', 'lesson9', 'text']);
    const kinds = { walked: 0, near: 0, far: 0 };
    for (const [a, b] of map.LINES) {
        const [sa, sb] = [a, b].map(id => map.stateOf(byId.get(id), done, near)), kind = map.lineKind(sa, sb);
        assert.equal(kind === 'walked', done.has(a) && done.has(b), `${a}–${b} is ${kind}`);
        assert.equal(kind === 'far', sa === 'hidden' && sb === 'hidden', `${a}–${b} is ${kind}`);
        kinds[kind]++;
    }
    assert.equal(kinds.walked, 9);   // eight between the lessons, and Void to Text
    assert.ok(kinds.near > 0 && kinds.far > 0);
    const css = readFileSync(join(here, '..', 'web', 'tutorial.css'), 'utf8');
    const rule = name => css.match(new RegExp(`\\.map \\.line${name} \\{([^}]*)\\}`))?.[1] ?? '';
    assert.match(rule(''), /stroke-dasharray: 3 4/);
    assert.match(rule('\\.walked'), /stroke-dasharray: none/);
    for (const name of ['near', 'far']) {
        assert.match(rule(`\\.${name}`), /stroke:/);
        assert.doesNotMatch(rule(`\\.${name}`), /stroke-dasharray/);
    }
});

test('every place is named and says what it is', () => {
    for (const place of map.PLACES) {
        assert.ok(place.name && place.says, `${place.id} has no name or no line about it`);
        assert.ok(place.at.every(Number.isFinite), `${place.name} has nowhere to be`);
    }
    assert.equal(new Set(map.PLACES.map(p => p.id)).size, map.PLACES.length, 'two places share an id');
});

// ★ Seen twice on the map (2026-12-20): lines crossing read as a way that isn't one. The net is planar,
// so a layout never needs a crossing; map-layout.py prices them, and this refuses any it leaves.
test('no two lines cross', () => {
    const at = new Map(map.PLACES.map(p => [p.id, p.at]));
    const turn = (a, b, c) => Math.sign((b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]));
    const crossings = [];
    map.LINES.forEach(([a, b], i) => map.LINES.slice(i + 1).forEach(([c, d]) => {
        if (new Set([a, b, c, d]).size < 4) return;          // lines meeting at a place don't cross
        const [p, q, r, s] = [a, b, c, d].map(x => at.get(x));
        if (turn(r, s, p) * turn(r, s, q) < 0 && turn(p, q, r) * turn(p, q, s) < 0) crossings.push(`${a}–${b} × ${c}–${d}`);
    }));
    assert.deepEqual(crossings, []);
    const once = new Set(map.LINES.map(l => [...l].sort().join('–')));
    assert.equal(once.size, map.LINES.length, 'a line is on the map twice');
});

test('what is done is kept, and a broken record of it is not fatal', () => {
    const kept = new Map();
    const storage = { getItem: k => kept.get(k) ?? null, setItem: (k, v) => kept.set(k, v) };
    assert.deepEqual([...map.doneSoFar(storage)], []);
    map.markDone(storage, 'lesson1');
    map.markDone(storage, 'lesson2');
    assert.deepEqual([...map.doneSoFar(storage)].sort(), ['lesson1', 'lesson2']);
    kept.set('cufet-tutorial-done', 'not json');
    assert.deepEqual([...map.doneSoFar(storage)], []);
    assert.deepEqual([...map.doneSoFar(null)], []);
});
