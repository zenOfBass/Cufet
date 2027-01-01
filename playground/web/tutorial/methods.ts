// Methods: the second place in the garden, at the same flower bed, straight after Objects. The words
// are tutorial/garden-3-methods-draft.md's; change them there first, then here.

import { outputLines, sameWords, typesOut } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const said = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output).join(' ') : '';

const FLOWER = 'Define object flower with (the text color, the number petals):';
const DAISY = 'Define daisy as a new flower { the color "white", the petals 12 }.';
const DESCRIBE = '    Bind text to describe:\n        Return "A {one\'s color} flower, with {one\'s petals} petals.".\n    Done.';
const LUNCH = 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.';
const SEVEN = ['It is 7 long.'];

/** `bite` is a method that gives nothing back. */
const bindsBite = (code: string) => /\bBind\s+void\s+to\s+(?:the\s+)?(?:function\s+)?bite\b/i.test(code);
const casts = (code: string) => (code.match(/\bcast\s+(?:lunch's\s+bite\b|bite\s+on\b)/gi) ?? []).length;
/** Twice, or once inside a loop: Hopper wants two bites, not one of two. */
const bitesTwice = (code: string) => casts(code) >= 2 || (casts(code) === 1 && /^\s*(While|Repeat|For\s+each)\b/im.test(code));

export const methods: Lesson = {
    place: 'methods',
    title: 'Methods',
    steps: [
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper('So *can* a flower do things, Grace?'),
                grace('It can, if you tell it how. Watch.'),
            ],
        },

        // ── Beat 1: a flower that can describe itself ───────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${FLOWER}\n${DESCRIBE}\nDone.\n${DAISY}\nState cast daisy's describe.` },
        { kind: 'say', lines: [grace('The first line ends with a colon now, so the flower has more to say. Inside it, a function. What do you think the last line says, friend?')] },
        {
            kind: 'predict',
            options: ['`A white flower, with 12 petals.`', "`A {one's color} flower, with {one's petals} petals.`", "Cufet refuses it: what's `one`?"],
            correct: 0,
            reactions: [
                [hopper('It knows its own petals!')],
                [grace('Those are holes, like always. Cufet fills them in before it says anything.')],
                [grace("`one` is the flower it's cast on. Here, that's the daisy.")],
            ],
            after: [
                grace("A function inside an object is a **method**. `one` is whichever flower it's cast on, so `one's petals` are that flower's own."),
                grace("It's the same `'s` as always: `cast daisy's describe` casts the daisy's own `describe`."),
            ],
        },

        { kind: 'find', entries: ['method'] },

        // ── Beat 2: growing back ────────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('Can it grow back a petal? Asking for a friend.'),
                grace('Did this friend happen to eat one?'),
            ],
        },
        {
            kind: 'write', who: 'hopper',
            code: `${FLOWER}\n    Bind void to bloom:\n        One's petals becomes one's petals + 1.\n    Done.\nDone.\n${DAISY}\nCast daisy's bloom.\nCast daisy's bloom.\nState daisy's petals.`,
        },
        { kind: 'say', lines: [hopper('Type what you think it will say, friend!')] },
        {
            kind: 'predict-lines',
            slots: 1,
            right: [],
            wrong: [[]],
            slips: [{ slot: 0, guess: '13', lines: [hopper('It blooms *twice*! Two casts, two petals.')] }],
            after: [
                grace("A method can change the flower it's cast on. `One's petals becomes`, just like `The hops becomes`."),
                hopper('I ate one, it grew two. Everybody wins.'),
            ],
        },

        // ── Beat 3: given something ─────────────────────────────────────────────────────────
        { kind: 'say', lines: [grace('A method can be given things too, just like a function.')] },
        {
            kind: 'write', who: 'grace',
            code: `${FLOWER}\n${DESCRIBE}\n    Bind void to grow, given (the number extra):\n        One's petals becomes one's petals + extra.\n    Done.\nDone.\n${DAISY}\nCast daisy's grow on (3).\nState cast daisy's describe.`,
        },
        { kind: 'say', lines: [hopper('What does it say now?')] },
        {
            kind: 'predict',
            options: ['`A white flower, with 15 petals.`', '`A white flower, with 12 petals.`', '`A white flower, with 3 petals.`'],
            correct: 0,
            reactions: [
                [hopper('Fifteen! A daisy with extra.')],
                [grace('`grow` ran first, and changed the daisy. `describe` says what it is *now*.')],
                [grace('It grows *by* three. It still had its twelve.')],
            ],
            after: [grace('`given` works the same here as for any function. `on (3)` hands it the three.')],
        },

        // ── Beat 4: whose petals? ───────────────────────────────────────────────────────────
        {
            kind: 'write', who: 'hopper',
            code: `${FLOWER}\n    Bind void to bloom:\n        The petals becomes petals + 1.\n    Done.\nDone.\n${DAISY}\nCast daisy's bloom.\nState daisy's petals.`,
        },
        { kind: 'say', lines: [hopper("It's the flower's own petals. It knows which ones I mean, right?")] },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [hopper("I thought it would know too! But inside a method, a field is always `one's`.")],
                [grace("Right. `petals` on its own could be anybody's. `one's petals` are the flower's own.")],
            ],
            after: [grace("`one` is whichever flower it's cast on. `Cast daisy's bloom`, and `one` is the daisy.")],
        },

        { kind: 'find', entries: ['one'] },

        // ── Beat 5: lunch ───────────────────────────────────────────────────────────────────
        // Grace clears the editor, and writes lunch from before. Lunch is up, beside Hopper; dinner is
        // still in the ground. ★ The rabbits need it: Hopper loses count while he chews, so the carrot
        // keeps count, and he takes the bites once the program has said how much is left.
        { kind: 'carrots', pulled: true },
        { kind: 'write', who: 'grace', code: LUNCH },
        {
            kind: 'say', lines: [
                grace("Here's lunch, from before."),
                hopper("And now I'm hungry. I'll just have a bite. Or two. ...How many was that? I lose count when I'm chewing!"),
                grace('Then let the carrot keep count. Teach it to be bitten, friend: `bite` makes it one shorter.'),
                hopper('Two bites! Then tell me how long it is, so I know how much is left for later.'),
            ],
        },
        {
            kind: 'exercise',
            task: 'Give `carrot` a method called `bite` that makes it one shorter. Bite `lunch` twice, then make it say how long it is.',
            goal: SEVEN,
            done: a => sameWords(a, SEVEN) && bindsBite(a.code) && bitesTwice(a.code) && !typesOut(a.code, SEVEN),
            hints: [
                [grace("Make the carrot's line end with a colon. The method goes underneath, and a `Done.` closes the carrot.")],
                [hopper("Inside, it's `Bind void to bite:`, and the carrot's own size is `one's size`!")],
                [grace('Here it is. Type it yourself:',
                    'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".')],
            ],
            reactions: [
                {
                    case: 'the method under a period',
                    when: a => refusedSaying(a, "but found the word 'Done'") && /\bwith\s*\([^)]*\)\s*\.\s*\n\s+Bind\b/i.test(a.code),
                    lines: [grace("To put a method inside the carrot, its line ends with a colon, not a period.")],
                },
                {
                    // The change, straight in the carrot: there is no method to be missing its Done.
                    case: 'a change with no method around it',
                    when: a => refusedSaying(a, "an object's body holds only") && !/^\s*Bind\b/im.test(a.code),
                    lines: [grace('That change goes in a method, and the method goes in the carrot: `Bind void to bite:`, with a `Done.` of its own.')],
                },
                {
                    case: "no Done for the carrot",
                    when: a => refusedSaying(a, "an object's body holds only"),
                    lines: [grace("The carrot needs its own `Done.`, after the method's. Two colons, two `Done.`s.")],
                },
                {
                    case: 'a bite with no Cast',
                    when: a => refusedSaying(a, "expected 'becomes', but found the mark '.'") && /^\s*lunch's\s+bite\s*\./im.test(a.code),
                    lines: [hopper("To make it do something, `Cast` it! `Cast lunch's bite.`")],
                },
                {
                    case: 'whose bite?',
                    when: a => refusedSaying(a, "'bite' isn't defined, so there is nothing to cast"),
                    lines: [grace("Whose bite? `Cast lunch's bite.`")],
                },
                {
                    case: 'bite outside the carrot',
                    when: a => refusedSaying(a, "'one' isn't defined"),
                    lines: [grace('`one` only means something inside the carrot. End the carrot\'s line with a colon, put `bite` under it, and close the carrot with its own `Done.`')],
                },
                {
                    case: 'a bite not kept',
                    when: a => refusedSaying(a, "expected 'becomes', but found the mark '-'"),
                    lines: [grace('That takes one off, but nothing keeps it. The whole line is `One\'s size becomes one\'s size - 1.`')],
                },
                {
                    case: 'size without one',
                    when: a => refusedSaying(a, "'size' isn't defined"),
                    lines: [grace("Inside a method, the carrot's own size is `one's size`.")],
                },
                {
                    case: 'lunch inside the method',
                    when: a => refusedSaying(a, "'lunch' isn't defined") && /\bbite\b[^:]*:[^:]*\blunch\b[^:]*?\bDone\b/i.test(a.code),
                    lines: [grace("The method doesn't know `lunch`. Whichever carrot it's cast on is `one`.")],
                },
                {
                    case: 'a bite that gives back a number',
                    when: a => refusedSaying(a, "method 'bite' is declared to give back"),
                    lines: [grace("`bite` doesn't give anything back. That's `void`.")],
                },
                {
                    case: 'State in front of the bite',
                    when: a => refusedSaying(a, "this function gives nothing back"),
                    lines: [hopper("`bite` doesn't say anything, it just bites! Cast it on its own line.")],
                },
                {
                    case: "the carrot's bite",
                    when: a => refusedSaying(a, "'carrot' isn't defined"),
                    lines: [grace('`carrot` is the kind of thing. This one is called `lunch`.')],
                },
                {
                    case: 'a bite given back',
                    when: a => said(a) === 'It is 9 long.' && /\bReturn\b/i.test(a.code),
                    lines: [grace("`bite` worked out one less, and gave it back. The carrot didn't change. Inside `bite`, use `becomes`: `One's size becomes one's size - 1.`")],
                },
                {
                    case: 'one bite',
                    when: a => said(a) === 'It is 8 long.' && !bitesTwice(a.code),
                    lines: [hopper('Only one bite? I want two!')],
                },
                {
                    case: 'said between the bites',
                    when: a => said(a) === 'It is 8 long.' && /\bthe\s+size\s+9\b/i.test(a.code),
                    lines: [grace('It said that before the last bite. Say how long it is at the very end.')],
                },
                {
                    case: 'a bite that grows it',
                    when: a => said(a) === 'It is 11 long.',
                    lines: [hopper('It *grew*! A bite makes it shorter.')],
                },
                {
                    case: 'seven without its sentence',
                    when: a => said(a) === '7' && bindsBite(a.code) && bitesTwice(a.code),
                    lines: [hopper('Seven! That\'s it! Now say it in a sentence: `"It is {lunch\'s size} long."`')],
                },
                {
                    case: 'bitten by hand',
                    when: a => sameWords(a, SEVEN) && !bindsBite(a.code),
                    lines: [grace('Right answer! But teach the carrot to be bitten: give it a `bite` method.')],
                },
                {
                    case: 'the size typed out',
                    when: a => sameWords(a, SEVEN) && typesOut(a.code, SEVEN),
                    lines: [grace("You counted that yourself! Leave a hole, and let the carrot say it: `{lunch's size}`.")],
                },
                {
                    case: 'two off, and no bite',
                    when: a => sameWords(a, SEVEN) && bindsBite(a.code) && casts(a.code) === 0,
                    lines: [hopper("Seven! But I never got my *bites!* `Cast lunch's bite.`, twice.")],
                },
                {
                    case: 'one big bite',
                    when: a => sameWords(a, SEVEN) && casts(a.code) === 1 && !bitesTwice(a.code),
                    lines: [hopper("Seven! But that was one *big* bite, and I want two. One off each time!")],
                },
            ],
            success: [hopper('Seven long! Two bites, and the rest is for later.')],
        },
        { kind: 'bite', times: 2 },
        { kind: 'say', lines: [grace('You taught a carrot to be bitten, and to keep count.')] },

        // ── Before it ends ──────────────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('Do you think *real* rabbits save some for later?'),
                grace('You just did.'),
                hopper('...I want the rest now.'),
            ],
        },
        { kind: 'map' },
    ],
};
