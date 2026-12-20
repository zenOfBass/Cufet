// Grace, Hopper and Maria's faces: the part of tutorial/characters.ts set by hand.
//
// Both tests are for something play-testing saw and reading the code did not. A face is placed a
// whole letter at a time, so a head that moves smoothly can have an eye that jumps about.
//
// Needs no built playground: where a face's letters go is worked out without a page.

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
