// How Grace, Hopper and Maria talk: their words appear a letter at a time, with little noises,
// the way the animals do in Animal Crossing (tutorial/DESIGN.md, "How they talk").
//
// ★ There are no recordings. A noise is a buzz at the speaker's pitch, through two filters set where
// a mouth would set them for that vowel, so the babble follows the words without saying them.

import type { Who } from './lesson';

interface Voice {
    /** The buzz's pitch, in cycles a second. */
    pitch: number;
    /** How far the pitch wanders from one noise to the next, in semitones. */
    lilt: number;
    /** How long one noise lasts, and how long one letter takes to appear, in seconds. */
    length: number;
    letter: number;
    loud: number;
    /** A frog's voice flutters, this many times a second. */
    croak?: number;
}

const VOICES: Record<Who, Voice> = {
    hopper: { pitch: 330, lilt: 5, length: 0.07, letter: 0.030, loud: 0.9 },
    grace: { pitch: 235, lilt: 3, length: 0.08, letter: 0.036, loud: 0.9 },
    maria: { pitch: 105, lilt: 1.5, length: 0.13, letter: 0.060, loud: 1, croak: 32 },
};

/** Where the mouth's two strongest echoes are for each vowel, in cycles a second. */
const VOWELS: readonly (readonly [number, number])[] = [[800, 1200], [500, 1900], [320, 2300], [500, 900], [350, 700]];

/** How long to wait after `letter` before the next one, in milliseconds. */
export function pauseAfter(letter: string, next: string, who: Who): number {
    const letters = VOICES[who].letter * 1000;
    // Only where a sentence stops for breath: not inside `2.5`, or between the dots of `...`.
    if (next !== ' ' && next !== '') return letters;
    if (/[.!?]/.test(letter)) return letters + 260;
    if (/[,:;]/.test(letter)) return letters + 130;
    return letters;
}

/**
 * Put one noise on `context`, starting at `when`. `letter` picks the vowel and nudges the pitch, so
 * the same word always sounds the same. `lift` raises it, for the end of a question.
 */
export function noise(context: BaseAudioContext, to: AudioNode, who: Who, letter: string, when: number, lift = 0): void {
    const voice = VOICES[who], code = letter.toLowerCase().charCodeAt(0);
    const vowel = 'aeiou'.indexOf(letter.toLowerCase());
    const [low, high] = VOWELS[vowel >= 0 ? vowel : code % VOWELS.length]!;
    const semitones = ((code * 7) % 11 / 10 - 0.5) * voice.lilt + lift;
    const pitch = voice.pitch * 2 ** (semitones / 12), end = when + voice.length;

    const buzz = context.createOscillator();
    buzz.type = 'sawtooth';
    buzz.frequency.setValueAtTime(pitch * 1.06, when);
    buzz.frequency.exponentialRampToValueAtTime(pitch, end);

    const shape = context.createGain();
    shape.gain.setValueAtTime(0, when);
    shape.gain.linearRampToValueAtTime(voice.loud, when + 0.008);
    shape.gain.setValueAtTime(voice.loud, end - 0.03);
    shape.gain.linearRampToValueAtTime(0, end);

    for (const [echo, strength] of [[low, 1], [high, 0.5]] as const) {
        const mouth = context.createBiquadFilter();
        mouth.type = 'bandpass';
        mouth.frequency.value = echo;
        mouth.Q.value = 4;
        const amount = context.createGain();
        amount.gain.value = strength;
        buzz.connect(mouth).connect(amount).connect(shape);
    }

    if (voice.croak) {
        const flutter = context.createGain(), wobble = context.createOscillator(), depth = context.createGain();
        flutter.gain.value = 0.55;
        depth.gain.value = 0.45;
        wobble.frequency.value = voice.croak;
        wobble.connect(depth).connect(flutter.gain);
        shape.connect(flutter).connect(to);
        wobble.start(when);
        wobble.stop(end);
    } else shape.connect(to);
    buzz.start(when);
    buzz.stop(end);
}

/** What was pressed: each kind of key has its own sound. `sweep` is a whole stretch cleared at once. */
export type Key = 'letter' | 'space' | 'enter' | 'delete' | 'sweep' | 'thud' | 'down' | 'up';

/** The tap's brightness and the thump under it, in cycles a second, and how long it all lasts. */
const KEYS: Record<Key, { tap: number; thump: number; length: number; loud: number }> = {
    letter: { tap: 2400, thump: 190, length: 0.035, loud: 1 },
    space: { tap: 1500, thump: 140, length: 0.045, loud: 1 },
    enter: { tap: 1200, thump: 95, length: 0.07, loud: 1.2 },
    delete: { tap: 3400, thump: 260, length: 0.022, loud: 0.7 },
    sweep: { tap: 2600, thump: 120, length: 0.16, loud: 0.8 },
    thud: { tap: 500, thump: 75, length: 0.2, loud: 1.8 },        // not a key: a rabbit, falling over
    // Run, the biggest key on the typewriter: a low clunk going down, and a lighter one coming back up.
    down: { tap: 750, thump: 130, length: 0.1, loud: 1.5 },
    up: { tap: 1500, thump: 200, length: 0.05, loud: 0.7 },
};

/** Put one key press on `context`: a breath of hiss for the tap, and a low thump for the key's weight. */
export function tap(context: BaseAudioContext, to: AudioNode, key: Key, when: number, loud = 1): void {
    const sound = KEYS[key], end = when + sound.length;
    const uneven = 0.92 + Math.random() * 0.16;          // no two presses are quite alike

    const hiss = context.createBufferSource();
    const samples = context.createBuffer(1, Math.ceil(sound.length * context.sampleRate), context.sampleRate);
    const data = samples.getChannelData(0);
    for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
    hiss.buffer = samples;
    const bright = context.createBiquadFilter();
    bright.type = 'bandpass';
    bright.Q.value = 1.2;
    bright.frequency.setValueAtTime(sound.tap * uneven, when);
    if (key === 'sweep') bright.frequency.exponentialRampToValueAtTime(500, end);

    const thump = context.createOscillator();
    thump.frequency.setValueAtTime(sound.thump * uneven, when);

    for (const [source, strength] of [[hiss.connect(bright), 0.5], [thump, 0.6]] as const) {
        const fade = context.createGain();
        fade.gain.setValueAtTime(0, when);
        fade.gain.linearRampToValueAtTime(strength * sound.loud * loud, when + 0.002);
        fade.gain.exponentialRampToValueAtTime(0.001, end);
        source.connect(fade).connect(to);
    }
    hiss.start(when);
    thump.start(when);
    thump.stop(end);
}

const KEPT = 'cufet-tutorial-sound';

/** The page's speaker: makes the noises and the key presses, unless the player has turned them off. */
export class Speaker {
    private context: AudioContext | null = null;
    private out: GainNode | null = null;
    private sound = true;

    constructor(private readonly button: HTMLButtonElement) {
        // Remembered, unlike where the player is up to: nobody wants to turn it off twice.
        try { this.sound = localStorage.getItem(KEPT) !== 'off'; } catch { /* no storage, so on */ }
        button.addEventListener('click', () => {
            this.sound = !this.sound;
            try { localStorage.setItem(KEPT, this.sound ? 'on' : 'off'); } catch { /* not remembered */ }
            this.paint();
        });
        this.paint();
        try {
            this.context = new AudioContext();
            this.out = this.context.createGain();
            this.out.gain.value = 0.22;
            this.out.connect(this.context.destination);
        } catch { this.context = null; /* a page with no sound still says its words */ }
        // ⚠ A browser allows no sound until the player has clicked or pressed something. Which part
        // of a press counts differs (a finger's only counts once it lifts), so each one tries.
        for (const event of ['pointerdown', 'pointerup', 'click', 'keydown'])
            document.addEventListener(event, () => { if (this.context?.state === 'suspended') void this.context.resume(); }, true);
    }

    /** Whether sound is wanted and the browser is holding it back until the player does something. */
    async heldBack(): Promise<boolean> {
        if (!this.sound || !this.context) return false;
        // A browser that allows it straight away says so in a moment; one that doesn't never answers.
        await Promise.race([this.context.resume(), new Promise(resolve => setTimeout(resolve, 200))]);
        return this.context.state !== 'running';
    }

    private paint(): void { this.button.textContent = this.sound ? 'Sound: on' : 'Sound: off'; }

    letter(who: Who, letter: string, lift: number): void {
        if (!this.sound || !this.context || !this.out || this.context.state !== 'running') return;
        noise(this.context, this.out, who, letter, this.context.currentTime + 0.005, lift);
    }

    /** A key pressed. The player's are quieter than a rabbit's: they have a keyboard of their own to hear. */
    key(key: Key, by: 'rabbit' | 'player', after = 0): void {
        if (!this.sound || !this.context || !this.out || this.context.state !== 'running') return;
        tap(this.context, this.out, key, this.context.currentTime + 0.005 + after, by === 'player' ? 0.45 : 0.8);
    }

    /** Run pressed, and up again `held` milliseconds later. */
    run(by: 'rabbit' | 'player', held: number): void {
        this.key('down', by);
        this.key('up', by, held / 1000);
    }
}

/**
 * Show what is in `words` a letter at a time, in `who`'s voice. Resolves when it is all there, which
 * `isCut` can bring forward. ★ All of it is on the page from the start, only not seen yet: the bubble
 * is its full size at once, so no line jumps, and a screen reader is given the whole sentence.
 */
export async function speak(words: HTMLElement, who: Who, speaker: Speaker, isCut: () => boolean): Promise<void> {
    const whole = words.innerHTML;
    const letters: { span: HTMLElement; letter: string; chip: HTMLElement | null }[] = [];
    // An answer to type is shown, not spoken: it waits for the words to finish.
    const answer = words.querySelector<HTMLElement>('.answer');
    answer?.classList.add('unsaid');
    const walker = document.createTreeWalker(words, NodeFilter.SHOW_TEXT), texts: Text[] = [];
    while (walker.nextNode()) if (!answer?.contains(walker.currentNode)) texts.push(walker.currentNode as Text);
    for (const text of texts) {
        const chip = text.parentElement?.closest<HTMLElement>('code') ?? null;
        chip?.classList.add('unsaid');
        text.replaceWith(...[...text.data].map(letter => {
            const span = document.createElement('span');
            span.className = 'unsaid';
            span.textContent = letter;
            letters.push({ span, letter, chip });
            return span;
        }));
    }

    const said = letters.map(l => l.letter).join(''), question = said.trimEnd().endsWith('?');
    const lastWord = said.trimEnd().lastIndexOf(' ');
    let sinceNoise = 1;
    for (let i = 0; i < letters.length && !isCut(); i++) {
        const { span, letter, chip } = letters[i]!;
        chip?.classList.remove('unsaid');
        span.classList.remove('unsaid');
        // Every other letter: one each ran together into a rattle.
        if (/[\p{L}\p{N}]/u.test(letter) && ++sinceNoise >= 2) {
            speaker.letter(who, letter, question && i > lastWord ? 4 : 0);
            sinceNoise = 0;
        }
        if (letter === ' ') sinceNoise = 1;       // a word always starts with one
        // In short sleeps, so that a cut is never kept waiting through a pause.
        for (let left = pauseAfter(letter, letters[i + 1]?.letter ?? '', who); left > 0 && !isCut(); left -= 40)
            await new Promise(resolve => setTimeout(resolve, Math.min(40, left)));
    }
    words.innerHTML = whole;
}
