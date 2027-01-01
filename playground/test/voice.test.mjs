// The page's sounds (tutorial/voice.ts): what is played, and when. How it sounds is for an ear.
//
// Needs no built playground, and no speakers: the audio here only writes down what it is asked for.

import { test, before, beforeEach, after } from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import * as esbuild from 'esbuild';

const here = dirname(fileURLToPath(import.meta.url));
/** Every thump and every burst of hiss, by when it starts; a press makes one of each. */
let thumps = [], hisses = [], loudest = 0, voice, kept;

/** A dial that only remembers the loudest it was turned to. */
const dial = () => ({ setValueAtTime() { }, exponentialRampToValueAtTime() { }, linearRampToValueAtTime(to) { loudest = Math.max(loudest, to); } });
const part = more => ({ connect: to => to, stop() { }, ...more });
class AudioContext {
    state = 'running'; currentTime = 10; sampleRate = 100;
    createGain() { return part({ gain: dial() }); }
    createBiquadFilter() { return part({ frequency: dial(), Q: {} }); }
    createBuffer(_channels, length) { return { getChannelData: () => new Float32Array(length) }; }
    createBufferSource() { return part({ start: when => hisses.push(when) }); }
    createOscillator() { return part({ frequency: dial(), start: when => thumps.push(when) }); }
}
const button = () => ({ textContent: '', addEventListener(_, pressed) { this.press = pressed; } });

const page = { AudioContext, document: { addEventListener() { } }, localStorage: { getItem: () => kept, setItem: (_, value) => { kept = value; } } };
const was = Object.fromEntries(Object.keys(page).map(name => [name, Object.getOwnPropertyDescriptor(globalThis, name)]));

before(async () => {
    for (const [name, value] of Object.entries(page)) Object.defineProperty(globalThis, name, { value, configurable: true, writable: true });
    const out = join(mkdtempSync(join(tmpdir(), 'cufet-voice-')), 'voice.mjs');
    await esbuild.build({
        entryPoints: [join(here, '..', 'web', 'tutorial', 'voice.ts')],
        bundle: true, format: 'esm', platform: 'node', outfile: out, logLevel: 'silent',
    });
    voice = await import(pathToFileURL(out).href);
});
beforeEach(() => { thumps = []; hisses = []; loudest = 0; kept = null; });
after(() => { for (const [name, old] of Object.entries(was)) { if (old) Object.defineProperty(globalThis, name, old); else delete globalThis[name]; } });

test('Run goes down, and comes back up when the button does', () => {
    new voice.Speaker(button()).run('rabbit', 180);
    assert.equal(thumps.length, 2);
    assert.ok(Math.abs(thumps[1] - thumps[0] - 0.18) < 1e-9, `up ${thumps[1] - thumps[0]} seconds after down`);
    assert.deepEqual(hisses, thumps);
});

test("the player's own Run is quieter than a rabbit's", () => {
    const speaker = new voice.Speaker(button());
    speaker.run('rabbit', 90);
    const theirs = loudest;
    loudest = 0;
    speaker.run('player', 90);
    assert.ok(loudest > 0 && loudest < theirs, `the player's ${loudest}, a rabbit's ${theirs}`);
});

test('with sound off, Run makes none', () => {
    const sound = button(), speaker = new voice.Speaker(sound);
    sound.press();
    speaker.run('player', 90);
    assert.deepEqual([...thumps, ...hisses], []);
    sound.press();
    speaker.run('player', 90);
    assert.equal(thumps.length, 2, 'and back on, it does');
});
