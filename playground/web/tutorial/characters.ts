// Grace, Hopper and Maria, drawn out of text characters (tutorial/DESIGN.md, "How they look").
//
// Nobody is a picture. Each is a handful of lit ellipsoids, worked out afresh every frame, so
// they can turn, hop and droop an ear without a drawing for each. Every character cell of the
// strip is measured in six small squares, and gets the letter whose ink fits those six best.
//
// ★ The FACES are set by hand, on top of what the light chose. Left to the light, an eye was a
// gray letter among gray letters, and Maria's two eyes never matched (the light comes from one side).
//
// The first half of the file knows nothing of the page, so the test can run it: where a face's
// letters land is worked out there, and drawing them is all the second half does.

import type { Who } from './lesson';

// ── Places and shapes ───────────────────────────────────────────────────────────────────────

/** Three rows of four: a turn and a stretch, then where it sits. */
type Place = readonly [number, number, number, number, number, number, number, number, number, number, number, number];
type Color = readonly [number, number, number];
type Point = readonly [x: number, y: number];
interface Shape { place: Place; color: Color; }

function join(a: Place, b: Place): Place {
    const row = (r0: number, r1: number, r2: number, r3: number) => [
        r0 * b[0] + r1 * b[4] + r2 * b[8], r0 * b[1] + r1 * b[5] + r2 * b[9],
        r0 * b[2] + r1 * b[6] + r2 * b[10], r0 * b[3] + r1 * b[7] + r2 * b[11] + r3] as const;
    return [...row(a[0], a[1], a[2], a[3]), ...row(a[4], a[5], a[6], a[7]), ...row(a[8], a[9], a[10], a[11])];
}
const chain = (first: Place, ...rest: Place[]) => rest.reduce(join, first);
const at = (x: number, y: number, z: number): Place => [1, 0, 0, x, 0, 1, 0, y, 0, 0, 1, z];
const size = (x: number, y: number, z: number): Place => [x, 0, 0, 0, 0, y, 0, 0, 0, 0, z, 0];
function tipped(a: number): Place { const c = Math.cos(a), s = Math.sin(a); return [c, -s, 0, 0, s, c, 0, 0, 0, 0, 1, 0]; }
function turned(a: number): Place { const c = Math.cos(a), s = Math.sin(a); return [c, 0, s, 0, 0, 1, 0, 0, -s, 0, c, 0]; }
function rolled(a: number): Place { const c = Math.cos(a), s = Math.sin(a); return [1, 0, 0, 0, 0, c, -s, 0, 0, s, c, 0]; }

/** Seen from a little above. */
const CAMERA = rolled(0.16);

/** Collects shapes: x is forward, y is up, z is to the side. */
function gather() {
    const shapes: Shape[] = [];
    const add = (on: Place, x: number, y: number, z: number, a: number, b: number, c: number, color: Color, tip = 0) => {
        shapes.push({ place: chain(on, at(x, y, z), tipped(tip), size(a, b, c)), color });
    };
    return { shapes, add };
}

const FUR = {
    hopper: { fur: [214, 166, 120], pale: [250, 232, 210] },
    grace: { fur: [176, 186, 206], pale: [244, 246, 255] },
    helper: { fur: [150, 108, 80], pale: [205, 175, 150] },
} as const;
const PINK: Color = [240, 140, 140];
const GREEN: Color = [112, 158, 84];
const DARK_GREEN: Color = [84, 126, 70];
const CREAM: Color = [222, 226, 160];
const STONE: Color = [126, 130, 142];
const PAPER: Color = [251, 246, 233];

// ── How they move ───────────────────────────────────────────────────────────────────────────

type Act = 'away' | 'idle' | 'hop' | 'listen' | 'startled' | 'happy' | 'work' | 'trip' | 'throw' | 'nibble' | 'flat' | 'tug' | 'heave';

/**
 * Where a rabbit's eye is on its head, and how many letters its nose is below it. Hopper's eyes are
 * set high, which makes him look wide awake; Grace's are level with her nose, which looks calm.
 *
 * ⚠ At rest each of these falls in the MIDDLE of a letter, which a test checks. On an edge, the
 * smallest movement would send the eye to the next one.
 */
const EYES = {
    hopper: { forward: 0.377, height: 0.317, noseBelow: 1 },
    grace: { forward: 0.43, height: 0.188, noseBelow: 0 },
    helper: { forward: 0.43, height: 0.188, noseBelow: 0 },
} as const;

/** Everything about a rabbit that can differ from one frame to the next. */
interface RabbitPose {
    clock: number; y: number; eye: string; tail: number;
    squash: number; lean: number; yaw: number; kick: number; reach: number;
    headY: number; headPitch: number; headYaw: number; splay: number; flop: number;
    ears: readonly { base: number; tip: number }[];
}

abstract class Character {
    act: Act = 'away';
    talking = false;
    x = 0;
    private readonly springs = new Map<string, { at: number; speed: number }>();

    /** ★ Every part chases where it should be, so an ear lags behind a hop without being told to. */
    protected spring(name: string, to: number, dt: number, quick = 3, damping = 0.5): number {
        let s = this.springs.get(name);
        if (!s) this.springs.set(name, s = { at: to, speed: 0 });
        const w = quick * 2 * Math.PI;
        s.speed += (w * w * (to - s.at) - 2 * damping * w * s.speed) * dt;
        s.at += s.speed * dt;
        return s.at;
    }

    protected speed(name: string): number { return this.springs.get(name)?.speed ?? 0; }

    /** For a page that should not move: every part is where it belongs, at once. */
    settle(): void { this.springs.clear(); }

    abstract start(act: Act, clock: number): void;
    abstract move(clock: number, dt: number): void;
    abstract shapes(): Shape[];
}

const SIZE = { hopper: 1, grace: 0.94, helper: 0.8 } as const;
const HOP_SECONDS = 0.38;
/** How long a rabbit crouches before it throws. */
const THROW_AFTER = 0.3;

export class Rabbit extends Character {
    home = 0;
    landed = -9;
    /** Slips of paper piled on its back. */
    carrying = 0;
    /** The letters its eyes and nose hold, so that they only move when they clearly have to. */
    readonly held = new Map<string, readonly [number, number]>();
    pose!: RabbitPose;
    private began = 0;
    private from = 0;
    private to = 0;
    private hops = 1;
    private facing: 1 | -1;
    private whenThere: (() => void) | null = null;
    private readonly twitched = [-9, -9];
    private nextTwitch = 2;
    private nextBlink = 3;
    private blinked = -9;

    /** `side` is which way it faces at home: 1 looks right, from the left of the strip. */
    constructor(readonly who: 'hopper' | 'grace' | 'helper', private readonly side: 1 | -1) { super(); this.facing = side; }

    start(act: Act, clock: number): void { this.act = act; this.began = clock; }

    /** Hop from here to `to`, facing the way it goes, then face in again. */
    hopTo(to: number, clock: number, stride = 1): Promise<void> {
        this.whenThere?.();
        this.from = this.x;
        this.to = to;
        this.hops = Math.max(1, Math.round(Math.abs(to - this.x) / stride));
        this.facing = to > this.x ? 1 : -1;
        this.start('hop', clock);
        return new Promise(resolve => { this.whenThere = resolve; });
    }

    /** How far in from home it stands, or will once it lands. Nothing while it is still on its way in from the edge. */
    get inFromHome(): number {
        return this.act === 'away' ? 0 : Math.max(0, ((this.act === 'hop' ? this.to : this.x) - this.home) * -Math.sign(this.home));
    }

    faceTowards(way: number): void { this.facing = way > 0 ? 1 : -1; }

    /** Fall over, sliding on to `to`. */
    tripTo(to: number, clock: number): void {
        this.from = this.x;
        this.to = to;
        this.facing = to > this.x ? 1 : -1;
        this.start('trip', clock);
    }

    /** The strip changed size, so home has moved, and so has a hop on its way there. */
    rehome(home: number): void {
        if (this.act === 'hop' && this.to === this.home) this.to = home;
        else if (this.act !== 'hop' && this.act !== 'away') this.x = home;
        this.home = home;
        this.held.clear();
    }

    move(clock: number, dt: number): void {
        const calm = this.who === 'grace';
        const t = clock - this.began;
        let y = 0, squash = 1, lean = 0, kick = 0, reach = 0, tail = 0;
        let ear = calm ? 0.55 : 0.42, bend = 0.18, splay = 0, flop = 1;
        let headY = 0, headPitch = 0, headYaw = 0, eye = 'o';

        if (clock > this.nextTwitch) {
            this.twitched[Math.random() < 0.5 ? 0 : 1] = clock;
            this.nextTwitch = clock + (calm ? 3 : 1.5) + Math.random() * 3;
        }
        if (clock > this.nextBlink) {
            this.blinked = clock;
            this.nextBlink = clock + 2 + Math.random() * 3.5;
        }

        switch (this.act) {
            case 'away':
                break;
            case 'idle':
                headYaw = 0.1 * Math.sin(clock * 0.5 + this.side) * Math.sin(clock * 0.23);
                headPitch = 0.015 * Math.sin(clock * 1.2);
                if (this.talking) {
                    headPitch = 0.07 * Math.sin(clock * (calm ? 5 : 8));
                    headY = 0.025 * Math.sin(clock * (calm ? 6 : 10));
                    ear -= 0.12;
                }
                if (clock - this.blinked < 0.14) eye = '-';
                break;
            case 'work':            // typing into the editor, or pressing Run
                headPitch = 0.1;
                headY = 0.03 * Math.sin(clock * 9);
                ear -= 0.1;
                reach = 0.25 + 0.2 * Math.sin(clock * 15);
                break;
            case 'hop': {
                const n = Math.floor(t / HOP_SECONDS), u = t / HOP_SECONDS - n;
                const stride = (this.to - this.from) / this.hops;
                if (n >= this.hops) {
                    this.x = this.to;
                    this.landed = clock;
                    this.act = 'idle';
                    this.facing = this.side;
                    const there = this.whenThere;
                    this.whenThere = null;
                    there?.();
                } else if (u < 0.2) {
                    squash = 0.8; headPitch = -0.1; ear = 0.7;
                } else if (u < 0.85) {
                    const v = (u - 0.2) / 0.65;
                    y = 1.1 * v * (1 - v); squash = 1.12; lean = 0.3 * (1 - 2 * v); kick = 1 - v; reach = v;
                    ear = v < 0.5 ? 1.1 : 0.1; bend = v < 0.5 ? 0.5 : -0.2;
                    this.x = this.from + stride * (n + v);
                } else {
                    squash = 0.84; ear = 0.9;
                    this.landed = clock;
                    this.x = this.from + stride * (n + 1);
                }
                break;
            }
            case 'listen':
                ear = 0.04; bend = 0; headY = 0.08; headPitch = 0.1; headYaw = 0.15;
                if (t > 1.8) this.act = 'idle';
                break;
            case 'startled':
                if (t < 0.35) { y = 1.1 * (t / 0.35) * (1 - t / 0.35); squash = 1.12; }
                ear = -0.1; bend = -0.05; splay = 0.2; headY = 0.08; eye = 'O'; flop = 0.1;
                if (t > 1.4) this.act = 'idle';
                break;
            case 'trip': {          // flat on its nose, sliding, then up again with a shake
                const down = t < 0.95;
                if (t < 0.3) this.x = this.from + (this.to - this.from) * Math.sin(t / 0.3 * Math.PI / 2);
                y = down ? 0.12 : 0;
                lean = down ? -0.75 : 0;
                squash = down ? 0.85 : 1;
                kick = t < 0.5 ? 1 : 0;
                ear = down ? -0.9 : 0.4 + 0.5 * Math.sin(t * 22);
                bend = down ? -0.6 : 0.1;
                eye = down ? 'x' : 'o';
                if (t > 1.5) this.act = 'idle';
                break;
            }
            case 'throw': {         // down low, then up on its hind legs
                const low = t < THROW_AFTER;
                const up = low ? 0 : Math.sin(Math.min(1, (t - THROW_AFTER) / 0.7) * Math.PI);
                squash = low ? 0.7 : 1 + 0.12 * up;
                y = 0.3 * up;
                lean = low ? -0.12 : 0.55 * up;
                reach = up;
                ear = low ? 0.8 : 0.15;
                eye = low ? 'o' : '^';
                if (t > THROW_AFTER + 0.9) this.start('happy', clock);
                break;
            }
            case 'nibble': {        // head down to a flower, chewing
                headPitch = 0.38; headY = -0.12 + 0.03 * Math.sin(t * 18); reach = 0.5; lean = -0.1;
                if (t > 1.6) this.act = 'idle';
                break;
            }
            case 'tug': {           // teeth on a carrot top, leaning back: three pulls, the last one hard; then sat back, pleased
                const pull = t < 1.2 ? Math.sin((t % 0.4) / 0.4 * Math.PI) : 0, hard = t < 0.8 ? 0.2 : 0.45;
                headPitch = 0.3 - 0.15 * pull; headY = -0.08; reach = 0.3;
                lean = t < 1.2 ? 0.04 + hard * pull : 0.3;
                squash = 0.93 - 0.05 * pull;
                ear = 0.3 - 0.5 * pull;
                if (t > 1.6) this.start('happy', clock);
                break;
            }
            case 'heave': {         // teeth in the leaves, all of its weight back: each one harder than the last
                const n = Math.floor(t / HEAVE), pull = Math.sin((t / HEAVE - n) * Math.PI);
                headPitch = 0.28 - 0.2 * pull; headY = -0.06; reach = 0.3 + 0.3 * pull;
                lean = 0.03 + (0.14 + 0.1 * n) * pull;
                squash = 0.95 - 0.08 * pull;
                ear = 0.3 - 0.6 * pull;
                eye = pull > 0.5 ? '-' : 'o';
                if (n >= HEAVES) this.start('happy', clock);
                break;
            }
            case 'flat': {          // pressed to the ground, ears back, still; then up again, slowly
                const rise = t < 2.6 ? 0 : Math.min(1, (t - 2.6) / 2.2), flatEar = -1.05;
                squash = 0.62 + 0.38 * rise;
                ear = flatEar + (ear - flatEar) * rise;
                bend = -0.5 + 0.68 * rise;
                headY = -0.18 * (1 - rise);
                headPitch = 0.08 * (1 - rise);
                splay = 0.15 * (1 - rise);
                if (rise >= 1) this.act = 'idle';
                break;
            }
            case 'happy': {
                const u = (t / 0.42) % 1;
                y = t < (calm ? 0.84 : 1.68) ? 0.95 * u * (1 - u) : 0;
                ear = 0.2 + 0.3 * Math.sin(t * 15); bend = 0.1; headPitch = 0.1; eye = '^';
                tail = 0.06 * Math.sin(t * 30);
                if (t > 2.1) this.act = 'idle';
                break;
            }
        }

        const ears = [0, 1].map(i => {
            const since = clock - this.twitched[i]!;
            const twitch = since < 0.3 ? -0.45 * Math.sin(since / 0.3 * 9.4) : 0;
            const base = this.spring(`ear${i}`, ear + twitch, dt, 3.4, 0.36);
            return { base, tip: this.spring(`tip${i}`, bend - this.speed(`ear${i}`) * 0.035, dt, 2.6, 0.32) };
        });
        this.pose = {
            clock, eye, y, tail, ears,
            squash: this.spring('squash', squash, dt, 6, 0.55),
            lean: this.spring('lean', lean, dt, 6, 0.8),
            yaw: this.spring('yaw', this.facing > 0 ? 0.6 : Math.PI - 0.6, dt, 2.2, 0.9),
            kick: this.spring('kick', kick, dt, 8, 0.8),
            reach: this.spring('reach', reach, dt, 8, 0.8),
            headY: this.spring('headY', headY, dt, 3, 0.6),
            headPitch: this.spring('headPitch', headPitch, dt, 3, 0.6),
            headYaw: this.spring('headYaw', this.facing * headYaw, dt, 2, 0.8),
            splay: this.spring('splay', splay, dt, 3, 0.5),
            flop: this.spring('flop', flop, dt, 3, 0.4),
        };
    }

    private body(): Place {
        const p = this.pose, k = SIZE[this.who], wide = k / Math.sqrt(p.squash);
        return chain(at(this.x, p.y, 0), turned(-p.yaw), tipped(p.lean), size(wide, k * p.squash, wide));
    }

    private head(): Place {
        const p = this.pose;
        return chain(this.body(), at(0.34, 1.08 + p.headY, 0), turned(-p.headYaw), tipped(p.headPitch));
    }

    shapes(): Shape[] {
        const p = this.pose, { fur, pale } = FUR[this.who], { shapes, add } = gather();
        const body = this.body(), head = this.head(), breath = 1 + 0.018 * Math.sin(p.clock * 2.4);
        add(body, -0.42, 0.62, 0, 0.62, 0.56 * breath, 0.5, fur, 0.12);
        add(body, 0.08, 0.66, 0, 0.42, 0.5 * breath, 0.38, fur, -0.3);
        add(body, 0.3, 0.62, 0, 0.24, 0.36 * breath, 0.26, pale, -0.25);
        add(body, -1.05, 0.6 + p.tail, 0, 0.22, 0.22, 0.22, pale);
        // The higher in the pile, the more it wobbles.
        const thick = Math.min(0.2, 1 / Math.max(1, this.carrying));
        for (let i = 0; i < this.carrying; i++)
            add(body, -0.42 + 0.035 * i * Math.sin(p.clock * 7 + i * 0.7), 1.24 + i * thick, 0, 0.44, 0.06, 0.34, PAPER);
        add(head, 0.2, 0.2, 0, 0.42, 0.36, 0.36, fur);
        add(head, 0.45, 0.06, 0, 0.22, 0.17, 0.22, pale);
        for (const s of [-1, 1]) {
            add(body, -0.42, 0.44, s * 0.32, 0.42, 0.42, 0.24, fur);
            add(body, -0.2 - p.kick * 0.45, 0.11 - p.kick * 0.02, s * 0.36, 0.42, 0.11, 0.14, pale, p.kick * 0.7);
            add(body, 0.36 + p.reach * 0.25, 0.12 + p.reach * 0.16, s * 0.18, 0.2, 0.11, 0.11, pale, p.reach * 0.4);
            add(body, 0.3 + p.reach * 0.1, 0.3, s * 0.18, 0.12, 0.26, 0.11, fur, p.reach * 0.6);
            add(head, 0.16, 0.06, s * 0.2, 0.22, 0.2, 0.16, fur);
            // ★ Hopper's near ear is crooked and Grace's are straight, so the two are told apart by
            // shape and not only by color. It flops BACK: forward, it hid behind the other ear.
            const crooked = this.who === 'hopper' && s === 1, flop = crooked ? p.flop : 0;
            const { base, tip } = p.ears[s < 0 ? 0 : 1]!;
            const ear = chain(head, at(0.08, 0.46, s * 0.17), rolled(s * (0.16 + p.splay)), tipped(base + 0.22 * flop));
            const end = chain(ear, at(0, 0.48, 0), tipped(tip + 1.75 * flop));
            add(ear, 0, 0.24, 0, 0.1, 0.32, 0.13, fur);
            add(ear, 0.05, 0.26, 0, 0.065, 0.25, 0.085, PINK);
            add(end, 0, 0.2, 0, 0.085, 0.3, 0.115, fur);
            if (!crooked) add(end, 0.045, 0.16, 0, 0.055, 0.22, 0.07, PINK);
        }
        return shapes;
    }

    /** Where its nose is, and whichever of its eyes can be seen. */
    face(): { eyes: (Point | null)[]; nose: Point } {
        const head = join(CAMERA, this.head());
        const spot = (x: number, y: number, z: number): Point => {
            const p = join(head, at(x, y, z));
            return [p[3], p[7]];
        };
        return {
            eyes: [-1, 1].map(s => head[10] * s + head[8] * 0.55 > 0.2 ? spot(EYES[this.who].forward, EYES[this.who].height, s * 0.34) : null),
            nose: spot(0.68, 0.12, 0),
        };
    }
}

/** An old frog on a stone. She breathes, and blinks, and turns slowly to whoever is speaking. */
export class Frog extends Character {
    /** Who she is listening to: -1 is Hopper's side, 1 is Grace's. */
    look = 0;
    /** Her eyes are closed, and stay so. */
    resting = false;
    /** How much of her is there, 0 to 1: she and her pond come and go letter by letter. */
    shown = 0;
    eye = 'o';
    private clock = 0;
    private yaw = Math.PI / 2;
    private throat = 0;
    private blinked = -9;
    private nextBlink = 3;

    /** ★ Whatever happens, she blinks. */
    start(act: Act, clock: number): void {
        if (act === 'away' || act === 'idle') this.act = act;
        else if (act !== 'work') this.blinked = clock;
    }

    move(clock: number, dt: number): void {
        if (clock > this.nextBlink) { this.blinked = clock; this.nextBlink = clock + 5 + Math.random() * 5; }
        this.clock = clock;
        this.eye = this.resting || clock - this.blinked < 0.5 ? '-' : 'o';
        this.yaw = this.spring('yaw', Math.PI / 2 - this.look * 0.2, dt, 0.35, 1);
        this.throat = this.spring('throat', this.talking ? 0.16 + 0.14 * Math.sin(clock * 7) : 0, dt, 4, 0.7);
    }

    shapes(): Shape[] {
        const { shapes, add } = gather(), ground = at(this.x, 0, 0);
        add(ground, 0, 0.16, 0, 1.12, 0.34, 0.8, STONE);
        add(ground, -0.5, 0.08, 0.2, 0.7, 0.24, 0.6, STONE);
        const body = chain(ground, at(0, 0.42, 0), turned(-this.yaw), size(0.9, 0.9, 0.9));
        const breath = 1 + 0.03 * Math.sin(this.clock * 1.3), throat = 1 + 0.07 * Math.sin(this.clock * 3.1) + this.throat;
        add(body, -0.12, 0.46, 0, 0.62, 0.46 * breath, 0.64, GREEN);
        add(body, 0.16, 0.82, 0, 0.5, 0.3, 0.62, GREEN);
        add(body, 0.3, 0.4, 0, 0.36, 0.36 * breath, 0.42, CREAM);
        add(body, 0.36, 0.62, 0, 0.32 * throat, 0.22 * throat, 0.46 * Math.sqrt(throat), CREAM);
        for (const s of [-1, 1]) {
            add(body, 0.2, 1.1, s * 0.4, 0.2, 0.23, 0.2, GREEN);
            add(body, -0.05, 0.26, s * 0.7, 0.5, 0.3, 0.24, DARK_GREEN, 0.15);
            add(body, 0.36, 0.05, s * 0.82, 0.32, 0.08, 0.2, GREEN);
            add(body, 0.46, 0.26, s * 0.4, 0.12, 0.32, 0.12, DARK_GREEN);
            add(body, 0.62, 0.04, s * 0.42, 0.2, 0.06, 0.17, GREEN);
        }
        return shapes;
    }
}

// ── Where a face's letters go ───────────────────────────────────────────────────────────────

/** The strip as a grid of letters. `unit` is the pixels to one unit of a character's size. */
export interface Grid {
    width: number; height: number;
    unit: number; font: number; cellWidth: number;
    /** The middle of the strip, and the ground the characters stand on, in pixels. */
    middle: number; ground: number;
}

/** How many letters make one unit of a character's size, up and down. */
const FINENESS = 5.125;

/**
 * Everyone shrinks with the strip. On a narrow page the bubbles go above them, so they are smaller.
 *
 * ★ Everything is a whole number of letters: the size, the ground, and where each one stands. So a
 * character is the same drawing in every window. When it was not, Grace's eye fell on the line
 * between two rows, and the width of the window decided which (play-tested: it was in her neck).
 */
export function gridFor(width: number, height: number, narrow: boolean): Grid {
    const font = Math.max(6, Math.round((narrow ? Math.min(height * 0.206, width / 8.4) : height * 0.3147) / FINENESS));
    const unit = font * FINENESS;
    return {
        width, height, unit, font, cellWidth: font * 0.6, middle: width / 2,
        ground: Math.round((height - unit * 0.4) / font) * font,
    };
}

/** Where a rabbit stands: `side` is -1 for the left of the strip, 1 for the right. */
export function homeFor(grid: Grid, side: number, narrow: boolean): number {
    const { middle, unit, cellWidth } = grid;
    const pixels = middle + side * (narrow ? middle / 2 : middle - unit * 1.45);
    return (Math.round(pixels / cellWidth) * cellWidth - middle) / unit;
}

/** One letter set by hand. A space clears its cell. */
export interface SetLetter { column: number; row: number; letter: string; color: string; }

export function faceOf(character: Rabbit | Frog, grid: Grid): SetLetter[] {
    const { unit, cellWidth, font, middle, ground } = grid;
    const across = (x: number) => (middle + x * unit) / cellWidth, down = (y: number) => (ground - y * unit) / font;
    const letters: SetLetter[] = [];
    const set = (column: number, row: number, letter: string, color = '#ffffff') => { letters.push({ column, row, letter, color }); };

    if (character instanceof Frog) {
        // ★ Counted out from her middle column, so the two sides always match, and her mouth never
        // slides about under her eyes when she turns.
        const column = Math.floor(across(character.x)), reach = Math.round(0.36 * unit / cellWidth);
        const eyes = Math.floor(down(1.5)), mouth = Math.floor(down(1.03));
        for (let q = -reach; q <= reach; q++)
            set(column + q, mouth, q === -reach ? '\\' : q === reach ? '/' : '_', '#3f5f38');
        for (const s of [-1, 1]) {
            const q = column + s * reach;
            set(q - 2, eyes, ' ');
            set(q - 1, eyes, '(', '#86bb66');
            set(q, eyes, character.eye, '#ffd84d');
            set(q + 1, eyes, ')', '#86bb66');
            set(q + 2, eyes, ' ');
        }
        return letters;
    }

    // ★ An eye can only move a whole letter at a time, so one that followed the head exactly
    // jumped about: 53 times in 15 seconds of Hopper talking (measured). It holds its letter until
    // it has clearly left it, and the nose keeps its place beside the eye.
    const { eyes, nose } = character.face(), { held } = character;
    const seen: { cell: readonly [number, number]; x: number; y: number }[] = [];
    eyes.forEach((spot, i) => {
        if (!spot) return;
        const x = across(spot[0]), y = down(spot[1]);
        let cell = held.get(`eye${i}`);
        if (!cell || Math.abs(x - cell[0] - 0.5) > 0.95 || Math.abs(y - cell[1] - 0.5) > 0.85)
            held.set(`eye${i}`, cell = [Math.floor(x), Math.floor(y)]);
        seen.push({ cell, x, y });
        set(cell[0] - 1, cell[1], ' ');
        set(cell[0] + 1, cell[1], ' ');
        set(cell[0], cell[1], character.pose.eye);
    });
    const x = across(nose[0]), y = down(nose[1]), eye = seen[0];
    if (!eye) {
        set(Math.floor(x), Math.floor(y), 'Y', '#ff8f9c');
        return letters;
    }
    let off = held.get('nose');
    if (!off || Math.abs(x - eye.x - off[0]) > 0.8)
        held.set('nose', off = [Math.round(x - eye.x), EYES[character.who].noseBelow]);
    set(eye.cell[0] + off[0], eye.cell[1] + off[1], 'Y', '#ff8f9c');
    return letters;
}

// ── Light ───────────────────────────────────────────────────────────────────────────────────

function unitLength(x: number, y: number, z: number): Color {
    const l = Math.hypot(x, y, z);
    return [x / l, y / l, z / l];
}
const KEY = unitLength(0.05, 0.62, 0.8), RIM = unitLength(-0.8, 0.45, -0.35);

/** A shape made ready to be looked at: where it is, how far it reaches, and the way back into it. */
interface Solid { into: readonly number[]; x: number; y: number; z: number; rx: number; ry: number; depth: number; color: Color; }
interface Figure { solids: Solid[]; left: number; right: number; bottom: number; top: number; frog: boolean; }

function figureOf(character: Rabbit | Frog): Figure {
    const solids = character.shapes().map(({ place, color }): Solid => {
        const [a, b, c, x, d, e, f, y, g, h, i, z] = join(CAMERA, place);
        const det = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
        const into = [(e * i - f * h) / det, (c * h - b * i) / det, (b * f - c * e) / det,
            (f * g - d * i) / det, (a * i - c * g) / det, (c * d - a * f) / det,
            (d * h - e * g) / det, (b * g - a * h) / det, (a * e - b * d) / det];
        return {
            into, x, y, z, color, rx: Math.hypot(a, b, c), ry: Math.hypot(d, e, f),
            depth: into[2]! ** 2 + into[5]! ** 2 + into[8]! ** 2,
        };
    });
    return {
        solids, frog: character instanceof Frog,
        left: Math.min(...solids.map(s => s.x - s.rx)), right: Math.max(...solids.map(s => s.x + s.rx)),
        bottom: Math.min(...solids.map(s => s.y - s.ry)), top: Math.max(...solids.map(s => s.y + s.ry)),
    };
}

/** What is seen at one point: the nearest shape's color, and how brightly it is lit. Null is air. */
function look(figure: Figure, px: number, py: number): { light: number; color: Color } | null {
    if (px < figure.left || px > figure.right || py < figure.bottom || py > figure.top) return null;
    let nearest = -Infinity, hit: Solid | null = null, hx = 0, hy = 0, hz = 0;
    for (const s of figure.solids) {
        const dx = px - s.x, dy = py - s.y;
        if (dx > s.rx || dx < -s.rx || dy > s.ry || dy < -s.ry) continue;
        const m = s.into;
        const ox = m[0]! * dx + m[1]! * dy, oy = m[3]! * dx + m[4]! * dy, oz = m[6]! * dx + m[7]! * dy;
        const b = ox * m[2]! + oy * m[5]! + oz * m[8]!;
        const under = b * b - s.depth * (ox * ox + oy * oy + oz * oz - 1);
        if (under < 0) continue;
        const along = (-b + Math.sqrt(under)) / s.depth;
        if (s.z + along <= nearest) continue;
        nearest = s.z + along;
        hit = s;
        hx = ox + m[2]! * along; hy = oy + m[5]! * along; hz = oz + m[8]! * along;
    }
    if (!hit) return null;
    const m = hit.into;
    const [nx, ny, nz] = unitLength(m[0]! * hx + m[3]! * hy + m[6]! * hz,
        m[1]! * hx + m[4]! * hy + m[7]! * hz, m[2]! * hx + m[5]! * hy + m[8]! * hz);
    const key = Math.max(0, nx * KEY[0] + ny * KEY[1] + nz * KEY[2]);
    const rim = Math.max(0, nx * RIM[0] + ny * RIM[1] + nz * RIM[2]);
    return { light: Math.min(1, 0.2 + 0.8 * key + 0.45 * rim * rim), color: hit.color };
}

// ── The page's half: letters on a canvas ────────────────────────────────────────────────────

const FAMILY = "'JetBrains Mono', 'Cascadia Code', Consolas, monospace";
const LETTERS = " .'`,:;-~=+*/\\|()<>^vcoxsznuaeTYLJ7O0%#&@8B";

/** Every letter's ink in six squares, two across and three down; `nearest` finds the best fit. */
class Inks {
    private readonly inks: { letter: string; ink: number[] }[];
    private readonly known = new Map<number, string>();

    constructor(font: number) {
        const scale = 8, w = Math.round(font * 0.6 * scale), h = font * scale;
        const canvas = document.createElement('canvas');
        canvas.width = w;
        canvas.height = h;
        const g = canvas.getContext('2d', { willReadFrequently: true })!;
        g.font = `700 ${h * 1.05}px ${FAMILY}`;
        g.textBaseline = 'middle';
        g.textAlign = 'center';
        g.fillStyle = '#fff';
        this.inks = [...LETTERS].map(letter => {
            g.clearRect(0, 0, w, h);
            g.fillText(letter, w / 2, h / 2);
            const { data } = g.getImageData(0, 0, w, h), ink = [0, 0, 0, 0, 0, 0];
            for (let y = 0; y < h; y++)
                for (let x = 0; x < w; x++)
                    ink[Math.floor(y * 3 / h) * 2 + Math.floor(x * 2 / w)]! += data[(y * w + x) * 4 + 3]!;
            return { letter, ink };
        });
        const most = 0.8 * Math.max(...this.inks.flatMap(l => l.ink));
        for (const l of this.inks) l.ink = l.ink.map(a => Math.min(1, a / most));
    }

    nearest(want: readonly number[]): string {
        const key = want.reduce((k, v) => k * 9 + Math.round(v * 8), 0);
        const known = this.known.get(key);
        if (known !== undefined) return known;
        let best = ' ', least = Infinity;
        for (const { letter, ink } of this.inks) {
            const off = ink.reduce((sum, v, i) => sum + (v - want[i]!) ** 2, 0);
            if (off < least) { least = off; best = letter; }
        }
        this.known.set(key, best);
        return best;
    }
}

/** The same number every time for the same cell, so the grass stays where it grew. */
function scatter(n: number): number {
    const s = Math.sin(n * 127.1) * 43758.5;
    return s - Math.floor(s);
}

const wait = (ms: number) => new Promise<void>(resolve => setTimeout(resolve, ms));

/** Where the strip is: the meadow of lessons 1 to 8, the garden wall, or the garden. */
export type Scene = 'meadow' | 'wall' | 'garden';

/** The farmer's sign, row by row from the top: as it was put up, with a word bitten out of it, and pushed together. */
const SIGN = {
    whole: ['.--------------.', '| Do not feed  |', '| the rabbits. |', "'------++------'", '       ||       ', '       ||       '],
    bitten: ['.---.   .------.', '| Do ) ( feed  |', '| the rabbits. |', "'------++------'", '       ||       ', '       ||       '],
    mended: ['.-----..-------.', '|   Do feed    |', '| the rabbits. |', "'------++------'", '       ||       ', '       ||       '],
};

/**
 * The turnip, row by row from the top: leaves, purple shoulders, white below, and the root. Every
 * row is as wide as the others, an odd number of letters, so that it has a middle column. In the
 * ground, only the leaves and the first of its shoulders show.
 */
const TURNIP = [
    ' \\\\    |||    // ',
    '  \\\\\\  |||  ///  ',
    '    \\\\\\|||///    ',
    '   .@@@@@@@@@.   ',
    ' .@@@@@@@@@@@@@. ',
    '@@@@@@@@@@@@@@@@@',
    'OOOOOOOOOOOOOOOOO',
    " 'OOOOOOOOOOOOO' ",
    "    'OOOOOOO'    ",
    '       VVV       ',
    '        V        ',
];
const TURNIP_SHOWS = 5;
/**
 * The strawberry patch, row by row from the top. `r` and `v` are the two halves of a berry on the big
 * plants, which ripens; `o` is one on the small plant in the middle, which doesn't.
 */
const PATCH = [
    String.raw`   \\|//           \\|//   `,
    String.raw` .--\|/--.  \|/  .--\|/--. `,
    String.raw` |   |   |  .|.  |   |   | `,
    String.raw` r   r   r  o o  r   r   r `,
    String.raw` v   v   v       v   v   v `,
];
/** Six heads of lettuce in a row, each row by row from the top: `&` for the outer leaves, `@` for the pale ones inside. */
const LETTUCE = [' ,&&&, ', '(&@@@&)', '&@@@@@&', '`&@@@&\''].map(row => Array(6).fill(row).join(' '));
/**
 * What was picked, each thing seven letters wide, row by row from the top, lying on the ground in a row. The
 * basket's first row is the beans in it.
 */
const PICKED = {
    pod: ['       ', '       ', ' ,---. ', '(_____)'],
    bean: ['       ', '  ,@,  ', '  @@@  ', "  '@'  "],
    stalk: ['       ', ' \\ | / ', '  \\|/  ', '---+---'],
    basket: [' @@ @@ ', '(=====)', '\\#####/', ' \\###/ '],
};
type Picked = keyof typeof PICKED;
const PICKED_INK: Record<Picked, readonly [number, number, number]> = { pod: [120, 175, 80], bean: [150, 230, 90], stalk: [150, 140, 80], basket: [190, 140, 85] };
/**
 * A raspberry bush, row by row from the top. Under each of its three branches hang as many berries as the
 * lesson's program counts there, so what the tasks add up is what can be seen.
 */
const BUSH = ["   ,&&&&&,   ", " ,&&&&&&&&&, ", "(&&&&\\|/&&&&)", "`&'  \\|/  '&'", "   \\  |  /   ", "   \\  |  /   ", "    \\ | /    ", "     \\|/     "];
const BRANCHES = [0, 6, 12];
const BERRIES = { left: [2, 0, 3], right: [1, 4, 2] } as const;
const berriesOn = (side: 'left' | 'right') => BERRIES[side].reduce<number>((sum, n) => sum + n, 0);
/** What comes down the water, seven letters wide, row by row from the top; and the boot once somebody has bitten it. */
const AFLOAT = {
    pear: ['   \\   ', '  ,@,  ', '  @@@  ', ' (@@@) '],
    apple: ['   \\,  ', ' ,@@@, ', ' @@@@@ ', " '@@@' "],
    boot: [' |##|  ', ' |##|  ', " |##'-.", ' (====)'],
    bitten: [' |##|  ', ' |##|  ', " |##'  ", ' (=/   '],
};
type Afloat = keyof typeof AFLOAT;
const AFLOAT_INK: Record<Afloat, readonly [number, number, number]> = { pear: [205, 215, 85], apple: [225, 65, 60], boot: [165, 115, 75], bitten: [165, 115, 75] };
/** How many things there is room for on the bank, and how many letters each of them has. */
const BANK = 3, APART = 9;
/**
 * The sluice gate, nine letters wide: a frame with a board in it, on a rod. `SLUICE` is how many rows of the
 * frame are above the ground. The board is three rows; shut, it goes down to the bed, and open, it is up
 * `LIFT` rows, which is clear of the tallest thing that floats.
 */
const SLUICE = 7, LIFT = 4, BOARD = ['=====', '#####', '#####'];
/** What a patch is drawn from. */
const rowsOf = (patch: { of: 'strawberries' | 'lettuce' }) => patch.of === 'lettuce' ? LETTUCE : PATCH;
/** How long one heave takes, and how many bring the turnip up. */
const HEAVE = 0.75, HEAVES = 4;
/** From one morning to the next: how long the sun takes to go over, and when the moon follows it, and how long that takes. */
const SUN = 1.5, MOON_AFTER = 1.25, MOON = 1.75;

/** Whether a garden flower grows in this column of letters. */
const isFlower = (column: number) => column % 2 === 0 && scatter(column * 1.7 + 0.3) >= 0.72;

const BLOSSOM = ['rgb(236, 140, 170)', 'rgb(245, 214, 110)', 'rgb(240, 240, 235)', 'rgb(190, 150, 235)', 'rgb(240, 170, 110)'];

/** The strip along the bottom of the page: the ground, and whoever is on it. */
export class Characters {
    private readonly hopper = new Rabbit('hopper', 1);
    private readonly grace = new Rabbit('grace', -1);
    private readonly maria = new Frog();
    private readonly rabbits = [this.hopper, this.grace];
    /** The rabbit that is pulled to help: it comes, tidies up, and goes. */
    private readonly helper = new Rabbit('helper', 1);
    private readonly all = [this.maria, this.hopper, this.grace, this.helper];
    private readonly still = matchMedia('(prefers-reduced-motion: reduce)');
    private readonly inks = new Map<number, Inks>();
    private grid = gridFor(1, 1, false);
    private clock = 0;
    private last = 0;
    private stale = true;
    /** The ground, and the one it is turning into: it changes letter by letter, as `blend` goes to 1. */
    private scene: Scene = 'meadow';
    private before: Scene = 'meadow';
    private blend = 1;
    /** The garden gate, from shut (0) to wide open (1). */
    private gate = 0;
    private gateOpening = false;
    /** Garden flowers with a bite out of them, by column. */
    private readonly nibbled = new Set<number>();
    /** When the grass far off shook, and where. */
    private rustled = -9;
    private rustleX = 0;
    /** Carrots: where, how many rows of carrot, when one was pulled up (Infinity: not yet), and how many bites it has lost. */
    private readonly carrots: { x: number; rows: number; pulled: number; bites: number }[] = [];
    /** The farmer's sign, in the middle of the strip, when there is one. */
    private post: keyof typeof SIGN | null = null;
    /** The turnip in the middle of the strip: when they began to heave (Infinity: not yet), or null for no turnip. */
    private stuck: number | null = null;
    /** The strawberries, or the lettuces, in the middle of the strip, and how many have been eaten from each side; or null for none. */
    private patch: { of: 'strawberries' | 'lettuce'; ripe: boolean; eaten: { left: number; right: number } } | null = null;
    /** Two raspberry bushes, and how many berries are gone from each; or null for none. */
    private bushes: { left: number; right: number } | null = null;
    /** While somebody counts them, how many berries on each bush are counted, from the left and from the top. */
    private counted: { left: number; right: number } | null = null;
    /** What was picked, in a row in the middle of the strip: null where something has been taken away. */
    private picked: { row: (Picked | null)[]; inBasket: number } | null = null;
    /** The water along the front, beyond the sluice gate: when the gate was opened, and when it was shut again (Infinity: not yet); or null for none. */
    private water: { since: number; shut: number } | null = null;
    /** What is in the water: when it came by the left edge, and where it is taken out (null: it goes by). */
    private readonly afloat: { thing: Afloat; since: number; until: number | null }[] = [];
    /** What was taken out of the water, on the bank in the middle of the strip, from the left. */
    private readonly bank: (Afloat | null)[] = [];
    /** When the sun last set off over the garden, with the moon after it, on the way to the next morning. */
    private skySince = -Infinity;
    /** When it started to rain, or Infinity while it is dry. */
    private rainSince = Infinity;

    constructor(private readonly canvas: HTMLCanvasElement, private readonly narrow: MediaQueryList) {
        new ResizeObserver(() => this.measure()).observe(canvas);
        narrow.addEventListener('change', () => this.measure());
        this.still.addEventListener('change', () => { this.stale = true; });
        this.measure();
        // ⚠ Letters are chosen by their ink, so the page's own font has to be there first.
        document.fonts.load(`700 14px ${FAMILY}`).catch(() => { /* a fallback font draws them too */ })
            .then(() => { requestAnimationFrame(now => this.tick(now)); });
    }

    private of(who: Who): Rabbit | Frog {
        return who === 'hopper' ? this.hopper : who === 'grace' ? this.grace : this.maria;
    }

    /** Just past the edge of the strip, on the side a rabbit comes from. */
    private offstage(rabbit: Rabbit): number {
        return Math.sign(rabbit.home) * (this.grid.middle / this.grid.unit + 1.3);
    }

    /** Arrive. Resolves while a rabbit is still hopping in, so that two of them come together. */
    async enter(who: Who): Promise<void> {
        const character = this.of(who);
        if (this.still.matches) { this.put(who); return; }
        if (character instanceof Rabbit) {
            character.x = this.offstage(character);
            void character.hopTo(character.home, this.clock);
            await wait(600);
        } else {
            character.start('idle', this.clock);
            await wait(1000);
        }
    }

    /** How many pixels towards the middle of the strip somebody is from where they belong. */
    inFromHome(who: Who): number {
        const character = this.of(who);
        return character instanceof Rabbit ? Math.round(character.inFromHome * this.grid.unit) : 0;
    }

    /** Be there, with no arriving. Nothing happens to somebody who already is. */
    put(who: Who): void {
        const character = this.of(who);
        if (character.act !== 'away') return;
        if (character instanceof Rabbit) character.x = character.home;
        character.start('idle', this.clock);
        this.stale = true;
    }

    /** Go. Resolves when they have gone. */
    async leave(who: Who): Promise<void> {
        const character = this.of(who);
        character.talking = false;
        if (!this.still.matches && character instanceof Rabbit)
            // ⚠ The wait is a way out: a hidden tab stops drawing, and a hop only ends by being drawn.
            await Promise.race([character.hopTo(this.offstage(character), this.clock), wait(2500)]);
        character.start('away', this.clock);
        this.stale = true;
        if (!this.still.matches && character instanceof Frog) await wait(1000);
    }

    /** Whose bubble is up, or null for nobody's. Maria turns towards a rabbit who is speaking. */
    speaking(who: Who | null): void {
        for (const [name, character] of [['hopper', this.hopper], ['grace', this.grace], ['maria', this.maria]] as const)
            character.talking = name === who;
        if (who) this.maria.resting = false;
        if (who) this.maria.look = who === 'hopper' ? -1 : who === 'grace' ? 1 : 0;
    }

    /** All said, though the bubble is still up. */
    hush(): void { for (const character of this.all) character.talking = false; }

    /** Maria closes her eyes, until somebody speaks. */
    rest(): void { this.maria.resting = true; this.stale = true; }

    /** At the keyboard, or pressing Run. */
    working(who: Who, on: boolean): void {
        const character = this.of(who);
        if (character.act !== 'hop' && character.act !== 'away') character.start(on ? 'work' : 'idle', this.clock);
    }

    /** How everyone there takes something, or only `who`. */
    react(how: 'happy' | 'listen' | 'startled', who?: Who): void {
        if (this.still.matches) return;
        for (const character of who ? [this.of(who)] : this.all)
            if (character.act !== 'away' && character.act !== 'hop') character.start(how, this.clock);
    }

    /** Change the ground: the meadow, the garden wall, or the garden itself. */
    async ground(scene: Scene): Promise<void> {
        if (scene === this.scene) return;
        this.before = this.scene;
        this.scene = scene;
        this.blend = this.still.matches ? 1 : 0;
        if (scene !== 'wall') { this.gate = 0; this.gateOpening = false; }
        this.nibbled.clear();
        this.carrots.length = 0;
        this.post = null;
        this.stuck = null;
        this.patch = null;
        this.bushes = null;
        this.counted = null;
        this.picked = null;
        this.water = null;
        this.afloat.length = this.bank.length = 0;
        this.rainSince = Infinity;
        this.stale = true;
        if (!this.still.matches) await wait(1200);
    }

    /** The gate swings open. */
    async openGate(): Promise<void> {
        this.gateOpening = true;
        if (this.still.matches) this.gate = 1;
        this.stale = true;
        if (!this.still.matches) await wait(1100);
    }

    /** A rabbit hops to the gate, in the middle of the strip, beside it on its own side. */
    toGate(who: 'hopper' | 'grace'): Promise<void> {
        const rabbit = this.rabbit(who);
        if (this.still.matches) { rabbit.x = Math.sign(rabbit.home) * 1.9; this.stale = true; return Promise.resolve(); }
        // Beside it, not in front of it: the gate is what everybody is looking at.
        return Promise.race([rabbit.hopTo(Math.sign(rabbit.home) * 1.9, this.clock), wait(4000)]);
    }

    /** Through the gate and out of sight, both of them: first Grace, then Hopper. */
    async through(): Promise<void> {
        for (const rabbit of [this.grace, this.hopper]) {
            if (!this.still.matches) await Promise.race([rabbit.hopTo(0, this.clock), wait(2500)]);
            rabbit.start('away', this.clock);
            this.stale = true;
        }
    }

    /**
     * Hopper hops to a flower in the garden (a white one, a daisy, if there is one near), bites it,
     * and hops home again looking as if nothing happened. The flower keeps the bite.
     */
    async nibble(): Promise<void> {
        const rabbit = this.hopper, inwards = -Math.sign(rabbit.home);
        const { cellWidth, middle, unit } = this.grid, columns = Math.floor(2 * middle / cellWidth);
        const wxOf = (column: number) => (column * cellWidth + cellWidth / 2 - middle) / unit;
        const near = [...Array(columns).keys()]
            .filter(column => isFlower(column) && (wxOf(column) - rabbit.home) * inwards > 1.2 && (wxOf(column) - rabbit.home) * inwards < 6.5)
            .sort((a, b) => Number(b % BLOSSOM.length === 2) - Number(a % BLOSSOM.length === 2) || Math.abs(wxOf(a) - rabbit.home) - Math.abs(wxOf(b) - rabbit.home));
        const daisy = near[0];
        if (this.still.matches || daisy === undefined) { if (daisy !== undefined) this.nibbled.add(daisy); this.stale = true; return; }
        await Promise.race([rabbit.hopTo(wxOf(daisy) - inwards * 0.85, this.clock), wait(3000)]);
        rabbit.faceTowards(inwards);
        rabbit.start('nibble', this.clock);
        await wait(700);
        this.nibbled.add(daisy);
        await wait(1000);
        await Promise.race([rabbit.hopTo(rabbit.home, this.clock), wait(3000)]);
    }

    /**
     * Two carrot tops in the ground between the rabbits: a big one on Hopper's side, with a tall top,
     * and a small one on Grace's. With `pulled`, the big one is already up, standing on the ground.
     */
    plant(pulled = false): void {
        // ★ On a column with no flower near it: a carrot top in a flower's stem was hard to read.
        const { cellWidth, middle, unit } = this.grid;
        const clear = (want: number) => {
            const start = Math.round((middle + want * unit) / cellWidth - 0.5);
            for (let step = 0; step < 40; step++)
                for (const column of [start + step, start - step])
                    if (![-3, -2, -1, 0, 1, 2, 3].some(d => isFlower(column + d))) return (column * cellWidth + cellWidth / 2 - middle) / unit;
            return want;
        };
        this.carrots.length = 0;
        this.carrots.push(
            { x: clear(this.hopper.home / 2), rows: 4, pulled: pulled ? -Infinity : Infinity, bites: 0 },
            { x: clear(this.grace.home / 2), rows: 2, pulled: Infinity, bites: 0 });
        this.stale = true;
    }

    /**
     * Hopper hops to the big carrot and tugs: the first pull brings it up a little, the second does
     * nothing, and the third, hard, brings it out. He hops home; it stays up.
     */
    async pull(): Promise<void> {
        const rabbit = this.hopper, inwards = -Math.sign(rabbit.home), big = this.carrots[0];
        if (big === undefined) return;
        if (this.still.matches) { big.pulled = this.clock - 9; this.stale = true; return; }
        await Promise.race([rabbit.hopTo(big.x - inwards * 0.8, this.clock), wait(3000)]);
        rabbit.faceTowards(inwards);
        rabbit.start('tug', this.clock);
        big.pulled = this.clock;
        await wait(3200);
        await Promise.race([rabbit.hopTo(rabbit.home, this.clock), wait(3000)]);
    }

    /**
     * Hopper hops to the big carrot, pulled up, and bites it `times` times: each bite takes a row off
     * it, and `crunch` is called as it does. He hops home.
     */
    async bite(times: number, crunch: () => void): Promise<void> {
        const rabbit = this.hopper, inwards = -Math.sign(rabbit.home), big = this.carrots[0];
        if (big === undefined) return;
        if (this.still.matches) { big.bites += times; this.stale = true; return; }
        await Promise.race([rabbit.hopTo(big.x - inwards * 0.8, this.clock), wait(3000)]);
        rabbit.faceTowards(inwards);
        for (let i = 0; i < times; i++) {
            rabbit.start('nibble', this.clock);
            await wait(450);
            crunch();
            big.bites++;
            await wait(750);
        }
        await Promise.race([rabbit.hopTo(rabbit.home, this.clock), wait(3000)]);
    }

    /**
     * The farmer's sign. `whole` puts it up. For the others Hopper hops over to it, bites the word out
     * or pushes the halves together (`sound` is called as it changes), and hops home.
     */
    async sign(is: keyof typeof SIGN, sound: () => void): Promise<void> {
        if (is === 'whole' || this.still.matches) { this.post = is; this.stale = true; return; }
        const rabbit = this.hopper, inwards = -Math.sign(rabbit.home);
        const half = SIGN.whole[0]!.length / 2 * this.grid.cellWidth / this.grid.unit;
        // It is a long way over on a wide window: more than three seconds.
        await Promise.race([rabbit.hopTo(-inwards * (half + 0.45), this.clock), wait(6000)]);
        rabbit.faceTowards(inwards);
        rabbit.start(is === 'bitten' ? 'nibble' : 'work', this.clock);
        await wait(is === 'bitten' ? 550 : 900);
        sound();
        this.post = is;
        await wait(900);
        await Promise.race([rabbit.hopTo(rabbit.home, this.clock), wait(6000)]);
    }

    /** An enormous turnip, in the ground between the rabbits. */
    turnip(): void { this.stuck = Infinity; this.stale = true; }

    /**
     * Both rabbits hop to the turnip, one on each side, and heave together: `sound` is called at each
     * one. It rises a little on the second and the third, and comes out on the fourth. Then they hop home.
     */
    async heave(sound: () => void): Promise<void> {
        if (this.stuck === null) return;
        if (this.still.matches) { this.stuck = -Infinity; this.stale = true; return; }
        const half = TURNIP[0]!.length / 2 * this.grid.cellWidth / this.grid.unit;
        await Promise.race([Promise.all(this.rabbits.map(rabbit => rabbit.hopTo(Math.sign(rabbit.home) * (half + 0.35), this.clock))), wait(6000)]);
        for (const rabbit of this.rabbits) rabbit.start('heave', this.clock);
        this.stuck = this.clock;
        for (let i = 0; i < HEAVES; i++) { sound(); await wait(HEAVE * 1000); }
        await wait(2000);
        await Promise.race([Promise.all(this.rabbits.map(rabbit => rabbit.hopTo(rabbit.home, this.clock))), wait(6000)]);
    }

    /** A strawberry patch, in the ground between the rabbits. */
    strawberries(are: 'green' | 'ripe'): void { this.patch = { of: 'strawberries', ripe: are === 'ripe', eaten: { left: 0, right: 0 } }; this.stale = true; }

    /** Heads of lettuce, in the ground between the rabbits. */
    lettuces(): void { this.patch = { of: 'lettuce', ripe: true, eaten: { left: 0, right: 0 } }; this.stale = true; }

    /** Two raspberry bushes, with room between them for a rabbit. */
    raspberries(): void { this.bushes = { left: 0, right: 0 }; this.stale = true; }

    /** How many letters each bush's middle is from the middle of the strip. */
    private bushAt(): number { return this.narrow.matches ? 16 : 24; }

    /**
     * A third rabbit hops in between the bushes, sits down, and counts the berries on each of `sides`, all at
     * once: they light up one by one. When every bush is counted it goes. ★ It does not go to the bushes. Little
     * ones that came out of it and went were tried first, and it looked like one rabbit that split into three.
     */
    async countBerries(sides: readonly ('left' | 'right')[]): Promise<void> {
        const edge = this.grid.middle / this.grid.unit + 1.3, helper = this.helper;
        const counted = this.counted = { left: 0, right: 0 };
        const done = () => { helper.start('away', this.clock); this.counted = null; this.stale = true; };
        if (this.still.matches) {
            for (const side of sides) counted[side] = berriesOn(side);
            helper.x = 0;
            helper.start('idle', this.clock);
            this.stale = true;
            await wait(1400);
            return done();
        }
        helper.x = -edge;
        await Promise.race([helper.hopTo(0, this.clock, 1.5), wait(5000)]);
        helper.start('listen', this.clock);
        await wait(500);
        await Promise.all(sides.map(async side => {
            while (counted[side] < berriesOn(side)) { counted[side]++; await wait(380); }
        }));
        await wait(700);
        await Promise.race([helper.hopTo(edge, this.clock, 1.5), wait(5000)]);
        done();
    }

    /**
     * Hopper and Grace hop to the bush on the right and eat every berry. ★ At the same time, behind their backs,
     * the brown rabbit comes back to the one on the left, and does the same.
     */
    private async eatRaspberries(munch: () => void): Promise<void> {
        const bushes = this.bushes!, helper = this.helper;
        if (this.still.matches) { bushes.left = berriesOn('left'); bushes.right = berriesOn('right'); this.stale = true; return; }
        const cell = this.grid.cellWidth / this.grid.unit, middle = this.bushAt() * cell, edge = this.grid.middle / this.grid.unit + 1.3;
        const beside = 7 * cell + 0.35, away = Promise.race([Promise.all(this.rabbits.map(rabbit => rabbit.hopTo(middle + Math.sign(rabbit.home) * beside, this.clock, 1.3))), wait(6000)]);
        helper.x = -edge - 1;
        const sneak = wait(700).then(() => Promise.race([helper.hopTo(-middle - beside, this.clock, 1.2), wait(6000)]));
        await away;
        const eat = async (side: 'left' | 'right', who: readonly Rabbit[], from: number) => {
            for (const rabbit of who) rabbit.faceTowards(from - rabbit.x);
            for (let left = berriesOn(side); left > 0; left--) {
                if ((berriesOn(side) - left) % 3 === 0) for (const rabbit of who) { rabbit.start('nibble', this.clock); rabbit.faceTowards(from - rabbit.x); }
                await wait(420);
                bushes[side]++;
                munch();
            }
        };
        await Promise.all([eat('right', this.rabbits, middle), sneak.then(() => eat('left', [helper], -middle))]);
        // It is gone before anybody turns round.
        await wait(200);
        await Promise.race([helper.hopTo(-edge, this.clock, 1.2), wait(4000)]);
        helper.start('away', this.clock);
        await Promise.race([Promise.all(this.rabbits.map(rabbit => rabbit.hopTo(rabbit.home, this.clock, 1.3))), wait(6000)]);
    }

    /** An empty basket between the rabbits, with room for a pile around it, or none. */
    basket(here: boolean): void {
        this.picked = here ? { row: [null, null, null, 'basket', null, null], inBasket: 0 } : null;
        this.stale = true;
    }

    /**
     * A third rabbit hops in, behind the other two. ★ The pile lands only then, thing by thing, since what
     * the rabbit tidies is what was made after it came. If there is a basket, the first `kept` beans go in
     * it, and it stays; the rabbit goes over the rest, and off. `tick` is called at each thing.
     */
    async tidy(pile: readonly Picked[], kept: number, tick: () => void): Promise<void> {
        const basket = this.picked !== null, row: (Picked | null)[] = basket ? [...pile.slice(0, 3), 'basket', ...pile.slice(3)] : [...pile];
        const made = [...row.keys()].filter(i => row[i] !== 'basket');
        const picked: { row: (Picked | null)[]; inBasket: number } = { row: row.map(thing => thing === 'basket' ? thing : null), inBasket: 0 };
        this.picked = picked;
        this.stale = true;
        if (this.still.matches) {
            for (const i of made) picked.row[i] = row[i]!;
            await wait(1200);
            for (const i of made) picked.row[i] = null;
            picked.inBasket = kept;
            if (!basket) this.picked = null;
            this.stale = true;
            return;
        }
        const helper = this.helper, edge = this.grid.middle / this.grid.unit + 1.3;
        helper.x = -edge;
        // It waits beside the pile. On a narrow page there is no room there, so it stands clear of Hopper.
        const beside = Math.max(this.pickedAt(0) - 4 * this.grid.cellWidth / this.grid.unit - 0.8, this.hopper.x + 1.7);
        await Promise.race([helper.hopTo(beside, this.clock, 1.5), wait(5000)]);
        for (const i of made) { picked.row[i] = row[i]!; tick(); await wait(170); }
        await wait(400);
        for (const i of made.filter(i => row[i] === 'bean').slice(0, kept)) {
            picked.row[i] = null;
            picked.inBasket++;
            tick();
            await wait(450);
        }
        // Over them all and away, by way of the first thing if it is standing past it.
        for (const to of this.pickedAt(0) < beside ? [this.pickedAt(0), edge] : [edge]) {
            const from = helper.x;
            let there = false;
            void Promise.race([helper.hopTo(to, this.clock, 1.5), wait(6000)]).then(() => { there = true; });
            while (!there) {
                await wait(40);
                for (const i of made) {
                    const at = this.pickedAt(i);
                    if (picked.row[i] !== null && at >= Math.min(from, helper.x) && at <= Math.max(from, helper.x)) { picked.row[i] = null; tick(); }
                }
            }
        }
        for (const i of made) picked.row[i] = null;
        helper.start('away', this.clock);
        if (!basket) this.picked = null;
    }

    /** Where the middle of the `i`th thing of the pile is. */
    private pickedAt(i: number): number {
        return (i - (this.picked!.row.length - 1) / 2) * 8 * this.grid.cellWidth / this.grid.unit;
    }

    /** Both rabbits hop to the basket and have a bean each. */
    private async eatFromBasket(munch: () => void): Promise<void> {
        const picked = this.picked!;
        if (this.still.matches) { picked.inBasket = 0; this.stale = true; return; }
        const at = this.pickedAt(picked.row.indexOf('basket')), beside = 3.5 * this.grid.cellWidth / this.grid.unit + 0.45;
        await Promise.race([Promise.all(this.rabbits.map(rabbit => rabbit.hopTo(at + Math.sign(rabbit.home) * beside, this.clock))), wait(6000)]);
        for (const rabbit of this.rabbits) { rabbit.faceTowards(-Math.sign(rabbit.home)); rabbit.start('nibble', this.clock); }
        await wait(450);
        munch();
        picked.inBasket = 0;
        await wait(1100);
        await Promise.race([Promise.all(this.rabbits.map(rabbit => rabbit.hopTo(rabbit.home, this.clock))), wait(6000)]);
    }

    /**
     * Both rabbits hop to what grows there, one on each side, and eat their way in: `munch` is called at each
     * bite. `heads` is how many of the six they eat between them; Hopper has the odd one.
     */
    async feast(munch: () => void, heads = 6): Promise<void> {
        if (this.picked !== null) return this.eatFromBasket(munch);
        if (this.bushes !== null) return this.eatRaspberries(munch);
        if (this.bank.length > 0) return this.eatFromBank(munch);
        const patch = this.patch;
        if (patch === null) return;
        const sideOf = (rabbit: Rabbit) => rabbit.home < 0 ? 'left' as const : 'right' as const;
        const share = new Map([[this.hopper, Math.ceil(heads / 2)], [this.grace, Math.floor(heads / 2)]]);
        if (this.still.matches) { for (const [rabbit, eats] of share) patch.eaten[sideOf(rabbit)] = eats; this.stale = true; return; }
        const cell = this.grid.cellWidth / this.grid.unit, half = rowsOf(patch)[0]!.length / 2 * cell;
        for (let i = 0; i < 3; i++) {
            const eating = this.rabbits.filter(rabbit => share.get(rabbit)! > i);
            if (eating.length === 0) break;
            // The next lettuce is a hop further in; a strawberry plant is within reach.
            if (i === 0 || patch.of === 'lettuce') {
                const at = half - 8 * i * cell + 0.45;
                await Promise.race([Promise.all(eating.map(rabbit => rabbit.hopTo(Math.sign(rabbit.home) * at, this.clock))), wait(6000)]);
            }
            for (const rabbit of eating) rabbit.faceTowards(-Math.sign(rabbit.home));
            for (const rabbit of eating) rabbit.start('nibble', this.clock);
            await wait(450);
            munch();
            for (const rabbit of eating) patch.eaten[sideOf(rabbit)]++;
            await wait(650);
        }
        await Promise.race([Promise.all(this.rabbits.map(rabbit => rabbit.hopTo(rabbit.home, this.clock))), wait(6000)]);
    }

    /** The stream, as far as the farmer's sluice gate, and beyond it the bed that waters the garden. The gate is shut, and the bed is dry. */
    sluice(): void {
        this.water = { since: Infinity, shut: Infinity };
        this.stale = true;
    }

    /**
     * Where the sluice gate is: between Hopper and the bank, or behind Hopper's back on a page too narrow for
     * that. And where whoever works it stands: on this side of it, or at it.
     */
    private sluiceAt(): { gate: number; stand: number } {
        const cell = this.grid.cellWidth / this.grid.unit, home = this.hopper.home, between = home + 16 * cell;
        return between + 6 * cell < this.bankAt(0) - APART / 2 * cell
            ? { gate: between, stand: between + 14 * cell }
            : (at => ({ gate: at, stand: at }))(Math.max(home - 16 * cell, 5 * cell - this.grid.middle / this.grid.unit));
    }

    /** How far up the board is, from shut (0) to open (1). */
    private boardUp(): number {
        const water = this.water!, open = Math.min(1, (this.clock - water.since) / 0.5), shut = (this.clock - water.shut) / 0.25;
        return Math.max(0, water.since === -Infinity && water.shut === -Infinity ? 0 : shut > 0 ? 1 - shut : open);
    }

    /** How fast the water runs: from one edge to the middle in the same time on any page. */
    private flow(): number { return (this.grid.middle / this.grid.unit + 1) / 2.4; }

    /** Where something in the water is by now, and where the `i`th thing on the bank is. */
    private driftedTo(since: number): number { return -this.grid.middle / this.grid.unit - 1 + (this.clock - since) * this.flow(); }
    private bankAt(i: number): number { return (i - (BANK - 1) / 2) * APART * this.grid.cellWidth / this.grid.unit; }

    /**
     * A third rabbit hops along the water, opens the sluice gate if it is shut, and goes on out of sight, up the
     * stream. ★ Then `things` come down it, in that order. The first `caught` are taken out on to the bank, and
     * the others go by. With `closed`, the rabbit follows the last of them down and shuts the gate behind it: it
     * is what was in the water already that still gets here. `tick` is called as each is taken out.
     */
    async float(things: readonly Afloat[], caught: number, closed: boolean, tick: () => void): Promise<void> {
        const first = this.bank.length + caught > BANK ? this.bank.length = 0 : this.bank.length;
        const water = this.water!, isShut = water.since === Infinity || water.shut < Infinity;
        if (this.still.matches) {
            this.bank.push(...things.slice(0, caught));
            this.water = { since: -Infinity, shut: closed ? -Infinity : Infinity };
            this.stale = true;
            return;
        }
        const helper = this.helper, edge = this.grid.middle / this.grid.unit + 1.3, sluice = this.sluiceAt();
        /** It turns to the gate and works it. */
        const work = async (how: () => void) => {
            helper.faceTowards(sluice.gate - helper.x || -1);
            helper.start('work', this.clock);
            await wait(300);
            how();
            await wait(600);
        };
        helper.x = edge;
        if (isShut) {
            await Promise.race([helper.hopTo(sluice.stand, this.clock, 2.2), wait(7000)]);
            await work(() => { this.water = { since: this.clock, shut: Infinity }; });
        }
        await Promise.race([helper.hopTo(-edge, this.clock, 2.2), wait(7000)]);
        helper.start('away', this.clock);
        await wait(500);
        const shutBehind = async (since: number) => {
            await wait(300);
            await Promise.race([helper.hopTo(sluice.stand, this.clock, 2.2), wait(4000)]);
            for (let i = 0; i < 100 && this.driftedTo(since) < sluice.gate + 0.7; i++) await wait(40);
            await work(() => { this.water!.shut = this.clock; });
            await Promise.race([helper.hopTo(-edge, this.clock, 2.2), wait(7000)]);
            helper.start('away', this.clock);
        };
        await Promise.all(things.map(async (thing, i) => {
            await wait(i * 1100);
            const there = { thing, since: this.clock, until: i < caught ? this.bankAt(first + i) : null }, out = there.until ?? edge;
            this.afloat.push(there);
            const shutting = closed && i === things.length - 1 ? shutBehind(there.since) : null;
            // ⚠ The other way out is for a hidden tab, which stops the clock.
            for (let i = 0; i < 200 && this.driftedTo(there.since) < out; i++) await wait(40);
            this.afloat.splice(this.afloat.indexOf(there), 1);
            if (there.until !== null) { this.bank[first + i] = thing; tick(); }
            await shutting;
        }));
        // Long enough to see that nothing else comes, and for the last of the water to go.
        await wait(closed ? 1400 : 900);
    }

    /** Hopper hops to the first thing on the bank and has a bite of it. The rest of it stays there. */
    async taste(munch: () => void): Promise<void> {
        const bitten = () => { if (this.bank[0] === 'boot') this.bank[0] = 'bitten'; this.stale = true; };
        if (this.still.matches) return bitten();
        const rabbit = this.hopper, inwards = -Math.sign(rabbit.home), beside = 3.5 * this.grid.cellWidth / this.grid.unit + 0.45;
        await Promise.race([rabbit.hopTo(this.bankAt(0) - inwards * beside, this.clock), wait(6000)]);
        rabbit.faceTowards(inwards);
        rabbit.start('nibble', this.clock);
        await wait(550);
        munch();
        bitten();
        await wait(1100);
        await Promise.race([rabbit.hopTo(rabbit.home, this.clock), wait(6000)]);
    }

    /** Both rabbits hop to what is on the bank and eat it, from the outside in. */
    private async eatFromBank(munch: () => void): Promise<void> {
        const bank = this.bank;
        if (this.still.matches) { bank.length = 0; this.stale = true; return; }
        const beside = 3.5 * this.grid.cellWidth / this.grid.unit + 0.45, last = bank.length - 1;
        await Promise.race([Promise.all([this.hopper.hopTo(this.bankAt(0) - beside, this.clock), this.grace.hopTo(this.bankAt(last) + beside, this.clock)]), wait(6000)]);
        for (let left = 0, right = last; left <= right; left++, right--) {
            for (const rabbit of this.rabbits) { rabbit.faceTowards(-Math.sign(rabbit.home)); rabbit.start('nibble', this.clock); }
            await wait(450);
            munch();
            bank[left] = bank[right] = null;
            await wait(650);
        }
        bank.length = 0;
        await Promise.race([Promise.all(this.rabbits.map(rabbit => rabbit.hopTo(rabbit.home, this.clock))), wait(6000)]);
    }

    /** The rest of the day and the night go by: the sun over the garden and down, then the moon, then it is light again. */
    async night(): Promise<void> {
        if (this.still.matches) return;
        this.skySince = this.clock;
        await wait((MOON_AFTER + MOON) * 1000);
    }

    /** It starts to rain: a few drops, then all of it. Resolves once it is raining properly. */
    async rain(): Promise<void> {
        this.rainSince = this.clock;
        this.stale = true;
        if (!this.still.matches) await wait(1800);
    }

    /** Something rustles, a long way off: the grass at the far edge shakes, and both rabbits go flat. */
    async rustle(): Promise<void> {
        if (this.still.matches) return;
        this.rustleX = this.grid.middle / this.grid.unit - 0.8;
        this.rustled = this.clock;
        await wait(350);
        for (const rabbit of this.rabbits) if (rabbit.act !== 'away') rabbit.start('flat', this.clock);
        await wait(1500);
    }

    /** Pile `slips` of paper on a rabbit's back. */
    pile(who: 'hopper' | 'grace', slips: number): void { this.rabbit(who).carrying = slips; this.stale = true; }

    /**
     * Hop out towards the middle, and fall over or throw. Resolves as the pile leaves its back, which
     * it does all at once in a fall.
     */
    async unload(who: 'hopper' | 'grace', how: 'tripped' | 'thrown'): Promise<void> {
        const rabbit = this.rabbit(who), inwards = -Math.sign(rabbit.home), far = this.narrow.matches ? 0.9 : 2.6;
        await rabbit.hopTo(rabbit.home + inwards * far, this.clock);
        if (how === 'thrown') {
            rabbit.faceTowards(inwards);
            rabbit.start('throw', this.clock);
            await wait(THROW_AFTER * 1000 + 60);
            return;
        }
        rabbit.tripTo(rabbit.x + inwards * 0.55, this.clock);
        await wait(140);
        rabbit.carrying = 0;
    }

    goHome(who: 'hopper' | 'grace'): Promise<void> { const rabbit = this.rabbit(who); return rabbit.hopTo(rabbit.home, this.clock); }

    /** At home and doing nothing, whatever was going on. */
    recover(who: 'hopper' | 'grace'): void {
        const rabbit = this.rabbit(who);
        rabbit.carrying = 0;
        rabbit.x = rabbit.home;
        rabbit.start('idle', this.clock);
        this.stale = true;
    }

    /** Where a rabbit is in the window, in pixels: the middle of its back. */
    whereabouts(who: 'hopper' | 'grace'): { x: number; y: number } {
        const { left, top } = this.canvas.getBoundingClientRect(), { middle, ground, unit } = this.grid;
        return { x: left + middle + this.rabbit(who).x * unit, y: top + ground - unit };
    }

    private rabbit(who: 'hopper' | 'grace'): Rabbit { return who === 'hopper' ? this.hopper : this.grace; }

    private measure(): void {
        const { clientWidth: width, clientHeight: height } = this.canvas;
        if (width === 0 || height === 0) return;
        const ratio = Math.min(2, devicePixelRatio || 1);
        this.canvas.width = Math.round(width * ratio);
        this.canvas.height = Math.round(height * ratio);
        this.grid = gridFor(width, height, this.narrow.matches);
        const { unit, cellWidth, middle } = this.grid;
        this.hopper.rehome(homeFor(this.grid, -1, this.narrow.matches));
        this.grace.rehome(homeFor(this.grid, 1, this.narrow.matches));
        this.maria.x = ((Math.floor(middle / cellWidth) + 0.5) * cellWidth - middle) / unit;     // on a whole letter
        this.stale = true;
    }

    private tick(now: number): void {
        requestAnimationFrame(next => this.tick(next));
        if (this.still.matches) {
            // Motion turned off: nobody moves, and the strip is drawn only when somebody comes or goes.
            if (!this.stale) return;
            this.maria.shown = this.maria.act === 'away' ? 0 : 1;
            this.blend = 1;
            for (const character of this.all) { character.settle(); character.move(0, 0); }
        } else {
            if (now - this.last < 30) return;         // thirty a second is plenty for letters
            const dt = Math.min(0.05, (now - this.last) / 1000);
            this.last = now;
            this.clock += dt;
            this.maria.shown = Math.max(0, Math.min(1, this.maria.shown + (this.maria.act === 'away' ? -dt : dt)));
            this.blend = Math.min(1, this.blend + dt);
            if (this.gateOpening) this.gate = Math.min(1, this.gate + dt * 1.2);
            for (const character of this.all)
                for (let i = 0; i < 4; i++) character.move(this.clock, dt / 4);
        }
        this.stale = false;
        this.draw();
    }

    private draw(): void {
        const g = this.canvas.getContext('2d');
        if (!g) return;
        const { width, height, unit, font, cellWidth, middle, ground } = this.grid, { clock, gate } = this;
        let inks = this.inks.get(font);
        if (!inks) this.inks.set(font, inks = new Inks(font));
        const ratio = this.canvas.width / width;
        g.setTransform(ratio, 0, 0, ratio, 0, 0);
        g.clearRect(0, 0, width, height);
        g.font = `700 ${font * 1.05}px ${FAMILY}`;
        g.textBaseline = 'middle';
        g.textAlign = 'center';

        const pond = this.maria.shown, nibbled = this.nibbled, carrots = this.carrots, stuck = this.stuck, patch = this.patch, picked = this.picked, bushes = this.bushes, counted = this.counted, bushAt = this.bushAt(), post = this.post === null ? null : SIGN[this.post], rustle = { at: this.rustleX, since: clock - this.rustled };
        // With motion turned off the clock stands still, so the rain is all there at once.
        const wet = this.still.matches ? Number(this.rainSince < Infinity) : Math.max(0, Math.min(1, (clock - this.rainSince) / 1.8));
        const water = this.water, bank = this.bank, rowUp = font / unit, afloat = this.afloat.map(({ thing, since }) => ({ thing, at: Math.round((this.driftedTo(since) * unit + middle) / cellWidth) }));
        const banked = bank.map((thing, i) => ({ thing, at: Math.round((this.bankAt(i) * unit + middle) / cellWidth) }));
        // How far down from the left it runs by now, and how far down it has run dry.
        const wetTo = water ? (clock - water.since) * this.flow() * 1.6 : 0, dryTo = water ? (clock - water.shut) * this.flow() * 0.9 : 0;
        const gateAt = water ? Math.round((this.sluiceAt().gate * unit + middle) / cellWidth) : 0, boardUp = water ? Math.round(this.boardUp() * LIFT) : 0;
        // Where there is no room beside Hopper, the gate stands behind him.
        const crowded = Math.abs(this.sluiceAt().gate - this.hopper.home) * unit / cellWidth < 14;
        // The helper last, so that it passes behind the other two.
        const rabbits = [...this.rabbits, this.helper].filter(rabbit => rabbit.act !== 'away');
        const there = pond > 0 ? [this.maria, ...rabbits] : rabbits;
        const figures = there.map(figureOf), helper = figures[there.indexOf(this.helper)] ?? null;
        const byHand = new Map<string, SetLetter & { frog: boolean }>();
        for (const character of there) {
            // A face is set over everything, so behind somebody the helper has none.
            if (character === this.helper && this.rabbits.some(rabbit => rabbit.act !== 'away' && Math.abs(rabbit.x - character.x) < 1.6)) continue;
            for (const letter of faceOf(character, this.grid))
                byHand.set(`${letter.column},${letter.row}`, { ...letter, frog: character instanceof Frog });
        }
        const worldX = (x: number) => (x - middle) / unit, worldY = (y: number) => (ground - y) / unit;
        const want = [0, 0, 0, 0, 0, 0];
        // The sun and the moon, each from the ground on one side, over, and down on the other. What they are
        // drawn with is kept for last, so that the dark falls on the garden and not on them.
        const gone = clock - this.skySince, rowHeight = font / unit, half = width / 2 / unit, disc = rowHeight * 2.4;
        const over = (t: number) => t > 0 && t < 1
            ? { x: (2 * t - 1) * half * 0.92, y: (ground / unit - disc * 0.4) * Math.sin(Math.PI * t) ** 0.8 - disc * 1.6 } : null;
        const sun = over(gone / SUN), moon = over((gone - MOON_AFTER) / MOON);
        const ease = (t: number) => { const k = Math.max(0, Math.min(1, t)); return k * k * (3 - 2 * k); };
        const day = ease(gone / 0.35) * ease((SUN - 0.1 - gone) / 0.5);
        const dark = ease((gone - SUN + 0.35) / 0.5) * ease((MOON_AFTER + MOON - gone) / 0.45);
        const inTheSky: { letter: string; color: string; x: number; y: number }[] = [];

        for (let row = 0; row * font < height; row++) for (let column = 0; column * cellWidth < width; column++) {
            const x = column * cellWidth, y = row * font;
            const wx = worldX(x + cellWidth / 2), wy = worldY(y + font / 2);
            let bare = true;
            const put = (letter: string, color: string) => {
                bare = false;
                g.fillStyle = color;
                g.fillText(letter, x + cellWidth / 2, y + font / 2);
            };
            // Whether this cell is one of those where Maria and her pond have arrived.
            const arrived = scatter(column * 3.7 + row * 11.3) < pond;
            // The water runs along the front of everything, and what is in it is in front of everybody's feet. The
            // gate stands over it, so what floats goes through.
            if (water !== null && ((!crowded || wy < 0) && sluice() || drifting() || flowing())) continue;
            const set = byHand.get(`${column},${row}`);
            if (set && (arrived || !set.frog)) {
                if (set.letter !== ' ') put(set.letter, set.color);
                continue;
            }

            let filled = 0, theirs = 0, light = 0, red = 0, green = 0, blue = 0;
            for (let i = 0; i < 6; i++) {
                const at = lit(i % 2 ? 0.75 : 0.25, i >> 1), seen = at?.seen, whose = at?.whose;
                want[i] = seen ? seen.light ** 1.25 : 0;
                if (!seen) continue;
                filled++;
                if (whose !== helper) theirs++;
                light += seen.light;
                red += seen.color[0]; green += seen.color[1]; blue += seen.color[2];
            }
            // The helper is behind what was picked, and the other two are in front of it.
            if (filled && theirs === 0 && (pickings() || onTheBank())) continue;
            if (filled) {
                const letter = bowed(inks.nearest(want)), k = (0.42 + 0.75 * light / filled) / filled;
                if (letter !== ' ') put(letter, rgb(red * k, green * k, blue * k));
            } else if (arrived && wy < 0.12 && Math.abs(wx) < 2.5 - 0.5 * wy - 0.25 * scatter(row * 5)) {
                const wave = Math.sin(wx * 2.2 + row * 1.9 + clock * 0.7) + Math.sin(wx * 5.1 - clock * 1.1 + row);
                const k = 0.5 + 0.22 * wave;
                if (wave > -0.35) put(wave > 1.1 ? '~' : wave > 0.3 ? '-' : '.', rgb(70 * k, 130 * k, 190 * k));
            } else {
                if (carrot() || sign() || (water !== null && sluice()) || turnip() || strawberry() || lettuce() || raspberry() || pickings() || onTheBank() || drop()) continue;
                // The ground: this letter is the new one's, or still the old one's.
                const scene = scatter(column * 5.3 + row * 2.9 + 0.5) < this.blend ? this.scene : this.before;
                const tall = scene === 'garden' ? 0.32 : 0.2;
                if (wy < 0.02 + tall * scatter(column * 3 + 1) * scatter(column + 7) && scatter(column * 7.3 + row * 3.1) > 0.3)
                    grass(scene === 'garden' ? 0.75 : 1);
                else if (scene === 'wall') wall();
                else if (scene === 'garden') flower();
                if (bare && wy > 0) sky();
            }
            continue;
            // Whoever is seen `across` this letter, in the top, middle or bottom third of it. Null is air.
            function lit(across: number, third: number): { seen: NonNullable<ReturnType<typeof look>>; whose: Figure } | null {
                for (const whose of figures) {
                    if (whose.frog && !arrived) continue;
                    const seen = look(whose, worldX(x + cellWidth * across), worldY(y + font * (third + 0.5) / 3));
                    if (seen) return { seen, whose };
                }
                return null;
            }
            // ★ A curve bows out towards the air, as the edge it is on does. By its ink alone, a `)` was the best
            // fit for the LEFT of somebody, and it bowed into Hopper's back (play-tested).
            function bowed(letter: string): string {
                if (letter !== '(' && letter !== ')') return letter;
                const air = (across: number) => [0, 1, 2].filter(third => !lit(across, third)).length;
                const way = air(0.25) - air(0.75) || air(-0.25) - air(1.25);
                return way > 0 ? '(' : way < 0 ? ')' : letter;
            }
            // Behind everything: the sun with its rays, or the moon and a few stars.
            function sky(): void {
                const show = (letter: string, color: string) => { inTheSky.push({ letter, color, x: x + cellWidth / 2, y: y + font / 2 }); };
                if (sun) {
                    const far = Math.hypot(wx - sun.x, wy - sun.y) / disc;
                    if (far < 1) return show(far < 0.55 ? '@' : far < 0.8 ? 'O' : 'o', rgb(255, 215 - 45 * far, 90 - 30 * far));
                    const turn = (Math.atan2(wy - sun.y, wx - sun.x) / Math.PI + 1 + clock * 0.06) * 4;     // in eighths of the way round
                    if (far > 1.25 && far < 1.95 && Math.abs(turn - Math.round(turn)) < 0.2)
                        return show('-/|\\'[Math.round((turn - clock * 0.24) % 4 + 4) % 4]!, rgb(240, 175, 70));
                }
                if (moon) {
                    const far = Math.hypot(wx - moon.x, wy - moon.y) / disc;
                    // A crescent: the disc, less another one a little to its right.
                    const bite = Math.hypot(wx - moon.x - disc * 0.75, wy - moon.y - disc * 0.25) / disc;
                    if (far < 1 && bite > 0.95) return show(far < 0.8 ? '@' : 'o', rgb(228, 230, 210));
                    if (far < 1) return;
                }
                const star = scatter(column * 12.9 + row * 78.2);
                if (dark > 0 && star > 0.975 && wy > 0.6) {
                    const k = dark * (0.65 + 0.35 * Math.sin(clock * 5 + star * 900));
                    show(star > 0.993 ? '*' : star > 0.985 ? '+' : '.', `rgba(200, 210, 240, ${k.toFixed(2)})`);
                }
            }
            // A carrot: its green top, three letters wide, and under it the orange of the carrot, of
            // which only the shoulder shows until it is pulled. Pulled, it stands on the ground, tip down.
            function carrot(): boolean {
                const rowHeight = font / unit, columnWidth = cellWidth / unit, row = Math.floor(wy / rowHeight);
                for (const { x: at, rows: whole, pulled, bites } of carrots) {
                    const rows = Math.max(1, whole - bites);
                    const across = Math.round((wx - at) / columnWidth);
                    if (Math.abs(across) > 1 || row < 0) continue;
                    // In step with the tug: up a row at the first pull, stuck at the second, out at the third.
                    const since = clock - pulled, top = 1 + (since < 0.3 ? 0 : since < 1.05 ? 1 : rows - 1);
                    const leaves = rows > 2 ? 2 : 1;
                    if (row >= top && row < top + leaves) {
                        put(across < 0 ? '\\' : across > 0 ? '/' : '|', rgb(90, 175, 80));
                        return true;
                    }
                    if (across === 0 && row < top && row >= top - rows) {
                        put(row === top - rows ? 'V' : '#', rgb(235, 130, 45));
                        return true;
                    }
                }
                return false;
            }
            // Rain, in front of the garden and behind the rabbits: each column has its own drops, at
            // their own pace, and fewer columns have any while it is only starting.
            function drop(): boolean {
                if (wet === 0 || scatter(column * 6.1 + 2.3) > 0.55 * wet) return false;
                const apart = 9 + Math.floor(6 * scatter(column * 3.3)), pace = 14 + 8 * scatter(column * 4.7);
                const fallen = Math.floor(clock * pace + apart * scatter(column * 8.9));
                if ((((row - fallen) % apart) + apart) % apart !== 0) return false;
                put(wy < 0.12 ? '.' : "'", rgb(120, 160, 205));
                return true;
            }
            // The farmer's sign, a letter to a cell, with nothing growing through it.
            function sign(): boolean {
                if (post === null) return false;
                const line = post[post.length - 1 - Math.floor(wy / (font / unit))];
                const letter = line?.[column - Math.floor(middle / cellWidth) + line.length / 2];
                if (letter === undefined) return false;
                const board = Math.floor(wy / (font / unit)) >= 2;
                if (!board && letter === ' ') return false;
                if (letter !== ' ') put(letter, /[\w.]/.test(letter) && line!.startsWith('|') ? rgb(238, 226, 200) : rgb(150, 108, 68));
                return true;
            }
            // The turnip, a letter to a cell. It comes up by rows: one on the second heave, one more on
            // the third, and all of it on the fourth, when it stands on the ground.
            function turnip(): boolean {
                if (stuck === null) return false;
                const heaves = (clock - stuck) / HEAVE;
                const showing = heaves < 1.4 ? TURNIP_SHOWS : heaves < 2.4 ? TURNIP_SHOWS + 1 : heaves < 3.4 ? TURNIP_SHOWS + 2 : TURNIP.length;
                const up = Math.floor(wy / (font / unit));
                const line = up < 0 ? undefined : TURNIP[showing - 1 - up], half = (TURNIP[0]!.length - 1) / 2;
                const letter = line?.[column - Math.floor(middle / cellWidth) + half];
                if (letter === undefined || letter === ' ') return false;
                const k = 0.8 + 0.2 * scatter(column * 2.3 + (showing - up) * 5.1);
                put(letter, /[\\/|]/.test(letter) ? rgb(95 * k, 180 * k, 85 * k)
                    : TURNIP.indexOf(line!) < 6 ? rgb(190 * k, 105 * k, 175 * k) : rgb(238 * k, 232 * k, 220 * k));
                return true;
            }
            // The strawberries, a letter to a cell. An unripe berry on the big plants is an `o`; a ripe one is red
            // and two letters high, and an eaten one is gone.
            function strawberry(): boolean {
                if (patch?.of !== 'strawberries') return false;
                const line = PATCH[PATCH.length - 1 - Math.floor(wy / (font / unit))];
                const at = column - Math.floor(middle / cellWidth) + (PATCH[0]!.length - 1) / 2, letter = line?.[at];
                if (letter === undefined || letter === ' ') return false;
                if (letter !== 'r' && letter !== 'v') {
                    const k = 0.8 + 0.2 * scatter(column * 2.3 + row * 5.1);
                    put(letter, letter === 'o' ? rgb(190, 215, 130) : rgb(85 * k, 170 * k, 80 * k));
                    return true;
                }
                // Which of the three this is, counted from the outside of its plant.
                const berry = Math.min(at - 1, PATCH[0]!.length - 2 - at) / 4;
                if (berry < (at < PATCH[0]!.length / 2 ? patch.eaten.left : patch.eaten.right) || (letter === 'v' && !patch.ripe)) return false;
                put(!patch.ripe ? 'o' : letter === 'r' ? '%' : 'V', patch.ripe ? rgb(228, 58, 62) : rgb(190, 215, 130));
                return true;
            }
            // The lettuces, eaten from the outside in, a head at a time.
            function lettuce(): boolean {
                if (patch?.of !== 'lettuce') return false;
                const line = LETTUCE[LETTUCE.length - 1 - Math.floor(wy / (font / unit))];
                const at = column - Math.floor(middle / cellWidth) + (LETTUCE[0]!.length - 1) / 2, letter = line?.[at];
                if (letter === undefined || letter === ' ') return false;
                const head = Math.floor(at / 8);
                if (head < patch.eaten.left || 5 - head < patch.eaten.right) return false;
                const k = 0.8 + 0.2 * scatter(column * 2.3 + row * 5.1);
                put(letter, letter === '@' ? rgb(175 * k, 225 * k, 120 * k) : rgb(110 * k, 190 * k, 85 * k));
                return true;
            }
            // The raspberry bushes, each with its berries under its branches: the lowest are eaten first.
            function raspberry(): boolean {
                if (bushes === null) return false;
                const from = column - Math.floor(middle / cellWidth), side = from < 0 ? 'left' as const : 'right' as const;
                const at = from - (side === 'left' ? -bushAt : bushAt) + 6, line = BUSH.length - 1 - Math.floor(wy / (font / unit));
                if (line < 0 || line >= BUSH.length || at < -1 || at > 13) return false;
                const branch = BRANCHES.findIndex(x => Math.abs(at - x) <= 1), hangs = line - 3;
                if (branch >= 0 && at === BRANCHES[branch] && hangs >= 0 && hangs < BERRIES[side][branch]!) {
                    // Which berry this is, counting the branches from the left and each from its lowest up.
                    const before = BERRIES[side].slice(0, branch).reduce<number>((sum, n) => sum + n, 0) + BERRIES[side][branch]! - 1 - hangs;
                    const nth = BERRIES[side].slice(0, branch).reduce<number>((sum, n) => sum + n, 0) + hangs;
                    if (before >= bushes[side]) { put('@', counted !== null && nth < counted[side] ? rgb(255, 226, 120) : rgb(232, 62, 104)); return true; }
                }
                const letter = BUSH[line]![at];
                if (letter === undefined || letter === ' ') return false;
                const k = 0.8 + 0.2 * scatter(column * 2.3 + row * 5.1);
                put(letter, /[&(),`']/.test(letter) ? rgb(80 * k, 155 * k, 80 * k) : rgb(130 * k, 105 * k, 65 * k));
                return true;
            }
            // What was picked, lying on the ground, and the basket.
            function pickings(): boolean {
                if (picked === null) return false;
                const line = 3 - Math.floor(wy / (font / unit)), across = picked.row.length * 8 - 1;
                const at = column - Math.floor(middle / cellWidth) + (across - 1) / 2;
                if (line < 0 || line > 3 || at < 0 || at >= across) return false;
                const thing = picked.row[Math.floor(at / 8)];
                const letter = thing ? PICKED[thing][line]![at % 8] : undefined;
                if (!thing || letter === undefined || letter === ' ') return false;
                const bean = thing === 'basket' && line === 0;
                if (bean && (at % 8 < 3 ? 1 : 2) > picked.inBasket) return false;
                const k = 0.82 + 0.18 * scatter(column * 2.3 + row * 5.1), [r, g, b] = PICKED_INK[bean ? 'bean' : thing];
                put(letter, rgb(r * k, g * k, b * k));
                return true;
            }
            // The sluice gate, a letter to a cell. Around its board there is room to see through it.
            function sluice(): boolean {
                const up = Math.floor(wy / rowUp), across = column - gateAt, k = 0.85 + 0.15 * scatter(column * 2.3 + row * 5.1);
                if (Math.abs(across) > 4 || up >= SLUICE) return false;
                const wood = (letter: string, bright: number) => { put(letter, rgb(150 * k * bright, 108 * k * bright, 68 * k * bright)); return true; };
                if (up === SLUICE - 1) return wood(Math.abs(across) === 4 ? '.' : '=', 1);
                if (Math.abs(across) > 2) return wood('|', 1);
                const board = up + 2 - boardUp;
                if (board >= 0 && board < BOARD.length) return wood(BOARD[BOARD.length - 1 - board]![across + 2]!, 1.25);
                return board >= BOARD.length && across === 0 && wood('|', 0.8);
            }
            // The water, two rows of it below the ground, or its stony bed where it hasn't come yet or has run dry.
            // Behind the gate there is always water: that is the stream.
            function flowing(): boolean {
                if (wy >= 0) return false;
                const from = (column - gateAt) * cellWidth / unit;
                if (from > 0 && (from > wetTo || from < dryTo)) {
                    if (scatter(column * 4.1 + row * 7.7) > 0.45) put(scatter(column * 8.3 + row) > 0.8 ? 'o' : '.', rgb(92, 80, 66));
                    return true;
                }
                const wave = Math.sin(wx * 2.4 - clock * 4.2 + row * 2.1) + 0.8 * Math.sin(wx * 5.3 - clock * 6.1 + row * 4.3);
                const k = 0.75 + 0.2 * wave;
                put(wave > 0.9 ? '~' : wave > -0.3 ? '-' : '.', rgb(75 * k, 140 * k, 205 * k));
                return true;
            }
            /** A letter of something seven wide with its middle at column `at`, `up` rows from its foot. */
            function pieceOf(thing: Afloat, at: number, up: number): boolean {
                const letter = AFLOAT[thing][3 - up]?.[column - at + 3];
                if (letter === undefined || letter === ' ') return false;
                const k = 0.85 + 0.15 * scatter((column - at) * 2.3 + up * 5.1), [r, g, b] = /[\\]/.test(letter) || (letter === ',' && up === 3) ? [125, 150, 75] : AFLOAT_INK[thing];
                put(letter, rgb(r * k, g * k, b * k));
                return true;
            }
            // What is in the water floats with its foot under it.
            function drifting(): boolean {
                const up = Math.floor(wy / rowUp) + 2;
                return up > 0 && afloat.some(({ thing, at }) => pieceOf(thing, at, up));
            }
            function onTheBank(): boolean {
                return wy >= 0 && banked.some(({ thing, at }) => thing !== null && pieceOf(thing, at, Math.floor(wy / rowUp)));
            }
            function grass(dusk: number): void {
                // Grass in a light wind. It parts where a rabbit has just landed.
                let parted = 0;
                for (const rabbit of rabbits)
                    parted += 4 * Math.sign(wx - rabbit.x) * Math.max(0, 1 - Math.abs(wx - rabbit.x) / 1.5)
                        * Math.max(0, 1 - (clock - rabbit.landed) * 1.6);
                // ...and shakes, far off, when something goes through it.
                if (rustle.since < 1.3) parted += 3 * Math.sin(rustle.since * 40) * (1 - rustle.since / 1.3) * Math.max(0, 1 - Math.abs(wx - rustle.at));
                const sway = Math.sin(clock * 1.5 + wx * 1.6) + 0.5 * Math.sin(clock * 2.3 + column) + parted;
                const k = 0.45 + 0.5 * scatter(column * 5 + row);
                put(sway > 0.55 ? '/' : sway < -0.55 ? '\\' : scatter(column + row * 9) > 0.85 ? ',' : '|', rgb(70 * k * dusk, 165 * k * dusk, 90 * k * dusk));
            }
            // An old stone wall, taller than a rabbit, with a wooden gate in the middle.
            function wall(): void {
                if (wy < 0 || wy > 2.3) return;
                const across = Math.abs(wx), door = 0.62;
                if (across < door + 0.08) {
                    // The gate hangs on the left. Opening, it narrows toward its hinge, and the garden shows.
                    const edge = -door - 0.08 + (2 * door + 0.16) * (1 - gate);
                    if (wx < edge && wy < 2.05) {
                        const k = 0.6 + 0.15 * scatter(column * 3 + row);
                        put(Math.abs(wy - 0.55) < 0.12 || Math.abs(wy - 1.45) < 0.12 ? '=' : column % 2 ? '|' : '#', rgb(120 * k, 82 * k, 50 * k));
                    } else if (wy < 2.05 && gate > 0) {
                        if (wy < 0.5 && scatter(column * 9.1 + row) > 0.55) put(scatter(column + row) > 0.8 ? '*' : '|', rgb(110, 150 + 60 * scatter(row), 95));
                    } else if (wy >= 2.05) put('_', rgb(100, 98, 92));
                    return;
                }
                const course = Math.floor(wy / (font / unit)), offset = course % 2 ? 2 : 0, k = 0.32 + 0.12 * scatter(column * 1.3 + course * 7);     // dim, so whoever is in front stands out
                const at = (column + offset) % 5;
                put(wy > 2.15 ? '-' : at === 0 ? '|' : '_', rgb(150 * k, 140 * k, 125 * k));
            }
            // The garden at dusk: flowers on tall stems, swaying a little, among the grass.
            function flower(): void {
                const at = scatter(column * 1.7 + 0.3);
                if (!isFlower(column)) return;
                if (stuck !== null && Math.abs(column - Math.floor(middle / cellWidth)) <= TURNIP[0]!.length / 2) return;     // none in the turnip
                if (patch !== null && Math.abs(column - Math.floor(middle / cellWidth)) <= rowsOf(patch)[0]!.length / 2 + 1) return;     // or among the strawberries, or the lettuces
                if (picked !== null && Math.abs(column - Math.floor(middle / cellWidth)) <= picked.row.length * 4 + 1) return;     // or in the pile
                if (bushes !== null && Math.abs(Math.abs(column - Math.floor(middle / cellWidth)) - bushAt) <= 8) return;     // or in a bush
                if (water !== null && Math.abs(column - Math.floor(middle / cellWidth)) <= BANK * APART / 2 + 1) return;     // or where things come out of the water
                if (water !== null && Math.abs(column - gateAt) <= 5) return;     // or in the sluice gate
                const height = 0.45 + 0.9 * scatter(column * 2.9), sway = Math.sin(clock * 1.2 + column * 0.7) * 0.06;
                // ★ The head is the row the stem ends in, half a row either side. A band thinner than a
                // row missed some rows altogether, and those flowers were stems with no head.
                const half = font / unit / 2;
                if (wy > height + half || Math.abs(wx - (worldX(column * cellWidth + cellWidth / 2) + sway * wy)) > 0.3) return;
                // A bitten one is a `c`: an `o` with a bite out of it.
                if (wy > height - half) put(nibbled.has(column) ? 'c' : at > 0.9 ? '@' : at > 0.8 ? '*' : 'o', BLOSSOM[column % BLOSSOM.length]!);
                else put(sway * wy > 0.02 ? '/' : sway * wy < -0.02 ? '\\' : '|', rgb(60, 120, 70));
            }
        }
        if (day + dark > 0) {
            const wash = (how: GlobalCompositeOperation, color: string) => { g.globalCompositeOperation = how; g.fillStyle = color; g.fillRect(0, 0, width, height); };
            // On what is drawn, and then behind it.
            wash('source-atop', `rgba(255, 220, 150, ${(0.16 * day).toFixed(3)})`);
            wash('source-atop', `rgba(8, 12, 34, ${(0.72 * dark).toFixed(3)})`);
            wash('destination-over', `rgba(60, 105, 150, ${(0.3 * day).toFixed(3)})`);
            wash('destination-over', `rgba(10, 14, 40, ${(0.85 * dark).toFixed(3)})`);
            g.globalCompositeOperation = 'source-over';
        }
        for (const { letter, color, x, y } of inTheSky) { g.fillStyle = color; g.fillText(letter, x, y); }
    }
}

function rgb(red: number, green: number, blue: number): string {
    return `rgb(${Math.min(255, red) | 0}, ${Math.min(255, green) | 0}, ${Math.min(255, blue) | 0})`;
}
