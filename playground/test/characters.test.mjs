// Grace, Hopper and Maria (tutorial/characters.ts): their faces, which are set by hand, and their outlines.
//
// Each test is for something play-testing saw and reading the code did not. A face is placed a
// whole letter at a time, so a head that moves smoothly can have an eye that jumps about.
//
// Needs no built playground: where a face's letters go is worked out without a page, and the last
// test, which draws the whole strip, has a canvas that only writes down what it is given.

import { test, before } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import * as esbuild from 'esbuild';

const here = dirname(fileURLToPath(import.meta.url));
let characters;

before(async () => {
    const out = join(mkdtempSync(join(tmpdir(), 'cufet-characters-')), 'characters.mjs');
    await esbuild.build({
        entryPoints: [join(here, '..', 'web', 'tutorial', 'characters.ts')],
        bundle: true, format: 'esm', platform: 'node', outfile: out, logLevel: 'silent',
    });
    characters = await import(pathToFileURL(out).href);
});

const FRAME = 1 / 120;

/** Every size of strip worth checking: a wide page, a short window, a phone. */
const strips = () => [[1536, 228, false], [1280, 150, false], [390, 272, true]].map(of => characters.gridFor(...of));

for (const [who, side] of [['hopper', 1], ['grace', -1]]) {
    test(`${who}'s eye holds still while ${who} talks`, () => {
        for (const grid of strips()) {
            const rabbit = new characters.Rabbit(who, side);
            rabbit.start('idle', 0);
            rabbit.talking = true;
            let was = null, moves = 0, frames = 0;
            for (let clock = 0; clock < 15; clock += FRAME) {
                rabbit.move(clock, FRAME);
                const eye = characters.faceOf(rabbit, grid).find(l => 'o-O^'.includes(l.letter));
                assert.ok(eye, `no eye on ${who}, ${clock.toFixed(1)} seconds in`);
                const nose = characters.faceOf(rabbit, grid).find(l => l.letter === 'Y');
                assert.equal(nose.row - eye.row, who === 'hopper' ? 1 : 0, "Hopper's eyes are set high, and Grace's level with her nose");
                const now = `${eye.column},${eye.row}`;
                if (was !== null && now !== was) moves++;
                was = now;
                frames++;
            }
            assert.ok(frames > 1000, 'the clock did not run');
            // Following the head exactly it moved 53 times; settling into place takes one or two.
            assert.ok(moves <= 3, `at ${grid.width} wide, the eye moved ${moves} times in 15 seconds`);
        }
    });
}

test("Maria's eyes match, and stay over her mouth, whoever she turns to", () => {
    for (const grid of strips()) {
        for (const look of [-1, 0, 1]) {
            const maria = new characters.Frog();
            maria.start('idle', 0);
            maria.look = look;
            for (let clock = 0; clock < 8; clock += FRAME) maria.move(clock, FRAME);
            const face = characters.faceOf(maria, grid).filter(l => l.letter !== ' ');
            const mouth = face.filter(l => '\\_/'.includes(l.letter)).map(l => l.column);
            const eyes = face.filter(l => !'\\_/'.includes(l.letter)).sort((a, b) => a.column - b.column);
            assert.match(eyes.map(l => l.letter).join(''), /^\((.)\)\(\1\)$/);
            const middle = (Math.min(...mouth) + Math.max(...mouth)) / 2;
            assert.equal((eyes[1].column + eyes[4].column) / 2, middle);
        }
    }
});

// Play-tested: Grace's eye was in her neck. At rest it fell on the line between two rows, and the
// width of the window decided which, so it looked right in one window and wrong in the next.
for (const [who, side] of [['hopper', 1], ['grace', -1]]) {
    test(`${who}'s eye sits in the middle of a letter, in every window`, () => {
        const windows = [[390, 272, true], [1000, 200, true]];
        for (let width = 1101; width < 2600; width += 37) windows.push([width, 228, false], [width, 150 + width % 78, false]);
        const faces = new Set();
        for (const [width, height, narrow] of windows) {
            const grid = characters.gridFor(width, height, narrow);
            const rabbit = new characters.Rabbit(who, side);
            rabbit.x = characters.homeFor(grid, -side, narrow);
            rabbit.start('idle', 0);
            rabbit.move(0, 0);
            const [x, y] = rabbit.face().eyes.find(spot => spot !== null);
            const inLetter = at => at - Math.floor(at);
            const across = inLetter((grid.middle + x * grid.unit) / grid.cellWidth), down = inLetter((grid.ground - y * grid.unit) / grid.font);
            assert.ok(Math.abs(across - 0.5) < 0.15 && Math.abs(down - 0.5) < 0.15,
                `in a strip ${width} by ${height}, the eye is ${across.toFixed(2)} across its letter and ${down.toFixed(2)} down it`);
            // And the whole face is the same one, wherever it stands.
            const letters = characters.faceOf(rabbit, grid), eye = letters.find(l => 'o-'.includes(l.letter));
            faces.add(letters.map(l => `${l.letter}${l.column - eye.column},${l.row - eye.row}`).join(' '));
        }
        assert.equal(faces.size, 1);
    });
}

// Played by the user: Hopper stood at the garden gate, and his bubble came from the edge, where he had been.
test('how far in a rabbit is, for its bubble to follow it', async () => {
    for (const [side, home] of [[1, -9], [-1, 9]]) {
        const rabbit = new characters.Rabbit(side > 0 ? 'hopper' : 'grace', side);
        rabbit.rehome(home);
        assert.equal(rabbit.inFromHome, 0, 'not there at all');
        // On its way in from the edge, it is as good as home.
        rabbit.x = home * 1.2;
        void rabbit.hopTo(home, 0);
        rabbit.move(0.1, 0.1);
        assert.equal(rabbit.inFromHome, 0);
        // It went to the gate: where it will land, while it hops, and where it stands after.
        rabbit.x = home;
        void rabbit.hopTo(Math.sign(home) * 2, 1);
        assert.equal(rabbit.inFromHome, 7);
        for (let clock = 1; clock < 6; clock += FRAME) rabbit.move(clock, FRAME);
        assert.equal(rabbit.act, 'idle');
        assert.equal(rabbit.inFromHome, 7);
    }
});

test('Maria, resting, keeps her eyes closed', () => {
    const maria = new characters.Frog();
    maria.resting = true;
    const seen = new Set();
    for (let clock = 0; clock < 20; clock += FRAME) { maria.move(clock, FRAME); seen.add(maria.eye); }
    assert.deepEqual([...seen], ['-']);
});

// Play-tested: Hopper had a `)` on his tail and another on his back, and both bowed into him. A letter
// was chosen by its ink alone, and a `)` has the ink that the left of a round thing needs.
test('a curve at the edge of somebody bows out, and never into them', async () => {
    // The ink of a few letters, in the six squares it is measured in. With nothing else to choose
    // from, every edge that could have a curve has one.
    const INK = { '(': [0.62, 0.35, 0.83, 0.03, 0.18, 0.55], ')': [0.34, 0.64, 0.03, 0.83, 0.54, 0.19], '@': [1, 1, 1, 1, 1, 1], '.': [0.12, 0.12, 0.12, 0.12, 0.12, 0.12] };
    const draw = [];                // what is waiting for the next frame
    let drawn = [];
    const pen = letters => ({
        setTransform() { }, clearRect() { },
        fillText(letter, x, y) { this.last = letter; letters?.push({ letter, x, y, color: this.fillStyle }); },
        getImageData(_x, _y, w, h) {
            const data = new Uint8Array(w * h * 4), ink = INK[this.last];
            if (ink) for (let y = 0; y < h; y++) for (let x = 0; x < w; x++)
                data[(y * w + x) * 4 + 3] = 255 * ink[Math.floor(y * 3 / h) * 2 + Math.floor(x * 2 / w)];
            return { data };
        },
    });
    const page = {
        ResizeObserver: class { observe() { } }, devicePixelRatio: 1,
        matchMedia: () => ({ matches: false, addEventListener() { } }),
        requestAnimationFrame: frame => draw.push(frame),
        document: { fonts: { load: () => Promise.resolve() }, createElement: () => { const g = pen(null); return { getContext: () => g }; } },
    };
    const before = Object.fromEntries(Object.keys(page).map(name => [name, Object.getOwnPropertyDescriptor(globalThis, name)]));
    for (const [name, value] of Object.entries(page)) Object.defineProperty(globalThis, name, { value, configurable: true, writable: true });
    try {
        const g = pen({ push: one => drawn.push(one) });
        const strip = new characters.Characters({ clientWidth: 1400, clientHeight: 285, getContext: () => g }, { matches: false, addEventListener() { } });
        const { font, cellWidth } = characters.gridFor(1400, 285, false);
        for (const who of ['hopper', 'grace', 'maria']) strip.put(who);
        await new Promise(resolve => setTimeout(resolve));
        const edges = { left: 0, right: 0 };
        for (let frame = 0, now = 1000; frame < 240; frame++, now += 34) {
            drawn = [];
            strip.speaking(['hopper', 'grace', 'maria'][Math.floor(frame / 80)]);
            for (const next of draw.splice(0)) next(now);
            if (frame < 40) continue;           // Maria is still arriving, letter by letter
            const at = new Map(drawn.map(one => [`${Math.floor(one.x / cellWidth)},${Math.floor(one.y / font)}`, one.letter]));
            // A letter of somebody's: the grass and the water have none of these.
            const body = (column, row) => '()@'.includes(at.get(`${column},${row}`) ?? ' ');
            for (const [cell, letter] of at) {
                if (letter !== '(' && letter !== ')') continue;
                const [column, row] = cell.split(',').map(Number);
                // Two letters of body on one side, and two with nobody on the other.
                const left = !at.has(`${column - 1},${row}`) && !at.has(`${column - 2},${row}`) && body(column + 1, row) && body(column + 2, row);
                const right = !at.has(`${column + 1},${row}`) && !at.has(`${column + 2},${row}`) && body(column - 1, row) && body(column - 2, row);
                if (left) { edges.left++; assert.equal(letter, '(', `a left edge at ${cell}, in frame ${frame}`); }
                if (right) { edges.right++; assert.equal(letter, ')', `a right edge at ${cell}, in frame ${frame}`); }
            }
        }
        // All of this is for nothing if there was no edge to look at.
        assert.ok(edges.left > 100 && edges.right > 100, `only ${edges.left} left edges and ${edges.right} right ones had a curve`);
    } finally {
        for (const [name, was] of Object.entries(before)) { if (was) Object.defineProperty(globalThis, name, was); else delete globalThis[name]; }
    }
});
