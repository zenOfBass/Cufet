// Text: a place in the garden, by the farmer's shed. The words are tutorial/garden-5-text-draft.md's;
// change them there first, then here.
//
// ★ Text can be reached straight from lesson 9, so nothing here leans on another garden lesson. It
// keeps lesson 2's promise ("joined to" is "another trick, we'll get to it later"), and leans on
// lesson 7's series and lesson 9's void.

import { outputLines, sameWords, withoutTexts } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const said = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output).join(' ') : '';

const NOTE = 'Define note as "Back at 8".';
const LEFT = ['We have 2 hours.'];

/** ⚠ The words-only judging drops a minus sign, and `6 - hour` says "We have -2 hours.". */
const saysTwoHours = (a: Attempt) => sameWords(a, LEFT) && !/-\s*\d/.test(a.output);
/** The hour comes out of the note: `note` is used after the line that defines it, and something is converted. */
const converts = (code: string) => /\bconverted\s+to\s+(?:(?:a|the)\s+)?number\b/i.test(code);
const readsTheNote = (code: string) =>
    converts(code) && /\bnote\b/i.test(code.replace(/\bDefine\s+(?:the\s+)?(?:text\s+)?note\s+as\b/i, ''));

/**
 * Another number than six after `but void is`. This note has an hour in it, so any number prints the
 * right line, and eight would mean two whole hours for a note they can't read. (With an `If` in its
 * place, such a note promises nothing, and that counts.)
 */
const anotherDefault = (code: string) =>
    [...code.matchAll(/\bbut\s+void\s+is\s+(\d+(?:\.\d+)?)\b(?!\s*[-+*\/])/gi)].some(([, number]) => Number(number) !== 6);

export const text: Lesson = {
    place: 'text',
    title: 'Text',
    steps: [
        // By the farmer's shed, at dusk.
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper('Grace! The farmer left a note on the shed!'),
                grace('Then why is it in your mouth?'),
                hopper('...I thought it was lettuce.'),
                grace("Give me that. Oh, Hopper. It's in two pieces."),
            ],
        },

        // ── Beat 1: putting it together ─────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: 'Define left as "Back a".\nDefine right as "t 8".\nState left joined to right.' },
        { kind: 'say', lines: [grace("There's one half, and there's the other. What does it say, friend?")] },
        {
            kind: 'predict',
            options: ['`Back at 8`', '`Back a t 8`', '`left joined to right`'],
            correct: 0,
            reactions: [
                [hopper('Good as new! Mostly.')],
                [grace("`joined to` doesn't add a space. The halves go right up against each other.")],
                [hopper("Those are the names of the pieces! It says what's written on them.")],
            ],
            after: [
                grace('`joined to` puts two texts together, end to end, and adds nothing of its own.'),
                hopper("That's the trick I said we'd get to!"),
            ],
        },

        { kind: 'find', entries: ['joined-to'] },

        // ── Beat 2: taking it apart ─────────────────────────────────────────────────────────
        { kind: 'write', who: 'hopper', code: `${NOTE}\nFor each word in note split by " ", repeat:\n    State word.\nDone.` },
        { kind: 'say', lines: [hopper("Now watch me take it apart again. No teeth this time! What will each line say?")] },
        {
            kind: 'predict-lines',
            slots: 3,
            // A wrong guess is never a fail. Running it shows the answer.
            right: [],
            wrong: [[], [], []],
            after: [
                grace('`split by " "` cuts a text everywhere there is a space, and gives you the pieces as a series. The spaces themselves are gone.'),
                grace('You can cut at anything: a comma, a dash, a whole word.'),
            ],
        },

        { kind: 'find', entries: ['split-by'] },

        // ── Beat 3: it only looks like a number ─────────────────────────────────────────────
        {
            kind: 'say', lines: [
                grace('Back at eight. And the bell just rang six.'),
                hopper('So how long have we got? Eight take away six!'),
            ],
        },
        { kind: 'write', who: 'hopper', code: `${NOTE}\nDefine words as note split by " ".\nDefine hour as the third of words.\nState hour - 6.` },
        { kind: 'say', lines: [grace('Will Cufet run it, friend?')] },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [hopper('I thought so too! It *looks* like an eight.')],
                [grace('Well spotted. It looks like an eight, but it came out of a text.')],
            ],
            after: [grace("Whatever you cut out of a text is still text. And you can't take a number away from text.")],
        },

        // ── Beat 4: a number, or nothing ────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: 'State "8" converted to number.\nState "soon" converted to number.' },
        { kind: 'say', lines: [grace('So we ask for the number inside it. But what if the note had said "Back soon"? What will these two say?')] },
        {
            kind: 'predict',
            options: ['`8`, then `void`', '`8`, then `soon`', '`8`, then `0`'],
            correct: 0,
            reactions: [
                [hopper('Nothing there! Void.')],
                [grace("It can't give back `soon`. That isn't a number, so there's nothing to give.")],
                [grace("Zero would be a number, and `soon` hasn't got one, not even zero.")],
            ],
            after: [
                grace("`converted to number` reads the number written in a text. If there isn't one, it gives back void."),
                hopper('So we tell it what to use instead, with `but void is`!'),
            ],
        },

        { kind: 'find', entries: ['converted-to-number'] },

        // ── Beat 5: how long have we got? ───────────────────────────────────────────────────
        // ★ The rabbits need it: they have to know how long until the farmer is back. A note they
        // can't read has to count as "now", which is what the default is for.
        { kind: 'write', who: 'grace', code: NOTE },
        {
            kind: 'say', lines: [
                grace('Now for the real thing. How many hours do we have?'),
                hopper("And if there's no number in the note?"),
                grace('Then use six. If we don\'t know, we act as if the farmer is back *now*.'),
            ],
        },
        {
            kind: 'exercise',
            task: "It's six o'clock. Get the hour out of `note`, turn it into a number, and say how many hours are left. If there's no number in it, use six.",
            goal: LEFT,
            done: a => saysTwoHours(a) && readsTheNote(a.code) && !anotherDefault(a.code),
            hints: [
                [grace('Three more lines: split the note into words, get the hour from the third one, then say how many hours are left.')],
                [hopper('The hour is `the third of words converted to number`, and then `but void is 6`, just in case!')],
                [grace('Here it is. Type it yourself:',
                    'Define note as "Back at 8".\nDefine words as note split by " ".\nDefine hour as the third of words converted to number but void is 6.\nState "We have {hour - 6} hours.".')],
            ],
            reactions: [
                {
                    case: 'still text',
                    when: a => refusedSaying(a, 'arithmetic requires numbers on both sides'),
                    lines: [grace("That hour is still text. Turn it into a number first, with `converted to number`.")],
                },
                {
                    case: 'no but void is',
                    when: a => refusedSaying(a, 'might be void'),
                    lines: [grace("There might not be a number in there. Say what to use then: `but void is 6`.")],
                },
                {
                    case: 'a word from the whole note',
                    when: a => refusedSaying(a, 'is a text, not a series'),
                    lines: [grace('The note is one long text. Cut it into words first: `note split by " "`.')],
                },
                {
                    case: 'split in front',
                    when: a => refusedSaying(a, "but found the word 'split'"),
                    lines: [hopper('The note goes first! `note split by " "`.')],
                },
                {
                    case: 'a space by name',
                    when: a => refusedSaying(a, "'space' isn't defined"),
                    lines: [hopper('A space is text too! Put a real one between quote marks: `" "`.')],
                },
                {
                    case: 'into number',
                    when: a => a.outcome === 'refused' && /\binto\s+(?:a\s+)?number\b/i.test(withoutTexts(a.code)),
                    lines: [grace("The words for it are `converted to number`.")],
                },
                {
                    case: 'convert in front',
                    when: a => a.outcome === 'refused' && /\bconvert\b/i.test(withoutTexts(a.code)),
                    lines: [grace('The text goes first, and then `converted to number`.')],
                },
                {
                    case: 'joining a number',
                    when: a => refusedSaying(a, 'you can only join text to text'),
                    lines: [grace("`joined to` wants text on both sides, and that's a number. A hole can hold it: `{hour - 6}`.")],
                },
                {
                    case: 'the wrong piece',
                    when: a => /\b-?[06] hours\b/i.test(said(a)) && converts(a.code),
                    lines: [grace("There's no number in that piece, so it came out void. Which word of the note is the hour?")],
                },
                {
                    case: 'backwards',
                    when: a => /-2\b/.test(said(a)),
                    lines: [hopper("*Minus* two? We'd have to hop backwards! Start with the note's hour, and take six away from it.")],
                },
                {
                    case: 'six swallowed by but void is',
                    when: a => /\b8 hours\b/i.test(said(a)) && /\bbut\s+void\s+is\s+\d+\s*-/i.test(a.code),
                    lines: [grace('Everything after `but void is` is what to use instead, and that took the `- 6` with it. Put round brackets around the rest: `(hour but void is 6) - 6`.')],
                },
                {
                    case: "when, not how long",
                    when: a => /\b8 hours\b/i.test(said(a)),
                    lines: [grace("Eight is when the farmer comes back. It's six already, so take that away.")],
                },
                {
                    case: 'another number than six',
                    when: a => saysTwoHours(a) && readsTheNote(a.code) && anotherDefault(a.code),
                    lines: [grace("That works for this note. But if we couldn't read it, we'd have to act as if the farmer is back *now*. Use six.")],
                },
                {
                    case: 'the hours by hand',
                    when: a => saysTwoHours(a) && !readsTheNote(a.code),
                    lines: [grace('Right answer! But that came from us, not from the note. Get the hour out of `note`.')],
                },
            ],
            success: [hopper("Two whole hours! That's *so* many flowers.")],
        },

        // Off he goes to one of them.
        { kind: 'nibble' },
        {
            kind: 'say', lines: [
                grace('One hour. Good little rabbits always leave early.'),
                grace('You put a note back together, took it apart, and found the number inside.'),
            ],
        },

        // ── Before it ends ──────────────────────────────────────────────────────────────────
        // ★ The farmer has only been somebody to be afraid of. Nobody says any more than this.
        {
            kind: 'say', lines: [
                hopper('Who do you think the note was for?'),
                grace('Somebody who would worry, I suppose.'),
                hopper('...The farmer has a *Grace*?'),
            ],
        },
        { kind: 'map' },
    ],
};
