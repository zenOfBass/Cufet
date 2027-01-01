// Rabbits: a place in the garden, at dusk, over a pile of pods and beans. The words are
// tutorial/garden-13-rabbits-draft.md's; change them there first, then here.
//
// ★ It is reached from Modules, and leans on its `Pull` and on the nine lessons. `a series of text`
// with nothing in it and `Insert` are shown here for the first time.
//
// ★ What is on the ground is what is in the program, in the program's order: the rabbit that is pulled
// comes, the pile lands (the series, thing for thing), and at the `Done.` the rabbit tidies it away. At
// first the pile lay there before the rabbit came, while Grace said that it tidies what was made SINCE
// (play-tested, 2026-12-27).
//
// ★ The rabbits need it: the farmer mustn't find a mess, and they want the beans. So the beans have to
// get into something that was there before the rabbit came.

import { withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const PICKED = ['pod', 'bean', 'pod', 'bean', 'stalk'] as const;
const PILE = 'Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").';
const GIVEN = `Pull a rabbit.\n    ${PILE}\nDone.`;

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
/** Cufet, of something made in the rabbit's block and kept outside it. */
const TOO_SOON = "is gone at the 'Done.' of the 'Pull' it was made inside";
const wantsAPeriod = (a: Attempt) => a.output.includes('this line needs a period at the end');
/** Refused, with `slip` in the line Cufet's message names. */
const slipThere = (a: Attempt, slip: RegExp) => {
    if (a.outcome !== 'refused' || wantsAPeriod(a)) return false;
    return slip.test(withoutTexts(a.code.split('\n')[Number(/\bline (\d+)/i.exec(a.output)?.[1]) - 1] ?? ''));
};

const PULLS = /^\s*Pull\s+(?:an?\s+|the\s+)?(?:\w+\s+)?rabbit\b/i;
/** The program in three: before the rabbit is pulled, up to its `Done.`, and after it. Null if there is no rabbit. */
function around(code: string): { before: string; inside: string; after: string } | null {
    const lines = code.split('\n'), pull = lines.findIndex(line => PULLS.test(line));
    if (pull < 0) return null;
    let open = 0;
    for (let i = pull; i < lines.length; i++) {
        const line = withoutTexts(lines[i]!).trim();
        if (/^Pull\b/i.test(line) || line.endsWith(':')) open++;
        if (/^Done\b/i.test(line) && --open === 0)
            return { before: lines.slice(0, pull).join('\n'), inside: lines.slice(pull + 1, i).join('\n'), after: lines.slice(i + 1).join('\n') };
    }
    return null;
}

const says = (a: Attempt) => a.outcome === 'ran' ? words(a.output) : null;
const beans = (a: Attempt) => (says(a)?.match(/\bbean\b/g) ?? []).length;
const notBeans = (a: Attempt) => /\b(?:pod|stalk)\b/.test(says(a) ?? '');
/** Two beans and nothing else out of the pile, whatever is said around them. */
const right = (a: Attempt) => beans(a) === 2 && !notBeans(a);
/** What the pile is called, if it is made by the rabbit with everything still in it. */
const pileIn = (code: string) => /\bDefine\s+(?:the\s+)?([\w-]+)\s+as\s+a\s+series\s+(?:of\s+text\s+)?with\s*\((?=[^)]*"pod")(?=[^)]*"stalk")(?=[^)]*"bean")/i.exec(code)?.[1] ?? null;
const madeByTheRabbit = (a: Attempt) => pileIn(around(a.code)?.inside ?? '') !== null;
/** It goes through the pile the rabbit made, with everything still in it: a loop over it, or one that names it. */
const goesThrough = (a: Attempt) => {
    const inside = withoutTexts(around(a.code)?.inside ?? ''), pile = pileIn(around(a.code)?.inside ?? '');
    return pile !== null && (new RegExp(`\\bFor\\s+each\\b[^\\n]*\\bin\\s+(?:the\\s+)?${pile}\\b`, 'i').test(inside)
        || (/^\s*(?:While|Repeat)\b|\bFor\s+each\b/im.test(inside) && new RegExp(`\\bof\\s+${pile}\\b`, 'i').test(inside)));
};
/** What is said after the rabbit has gone comes from the program, and isn't typed there. */
const saidAfter = (a: Attempt) => /\bstate\b/i.test(withoutTexts(around(a.code)?.after ?? ''));
/** A word typed in place of the thing that was found: `If thing is "pod", insert "bean" into basket.` */
const typedIn = (a: Attempt) => {
    const inside = around(a.code)?.inside ?? '';
    return /\binsert\s+"(?!bean")/i.test(inside) || /\binsert\s+"/i.test(inside) && !/\bis\s+"bean"/i.test(inside);
};
const typedOut = (a: Attempt) => { const at = around(a.code); return at !== null && /\bbean/i.test(texts(at.before + at.after)); };
/** Only what is in quote marks, without what is in curly brackets. */
const texts = (code: string) => (code.match(/"[^"\n]*"/g) ?? []).join(' ').replace(/\{[^}]*\}/g, '');
/** A series the rabbit made: it goes when the rabbit does. */
const endedName = (a: Attempt) => a.outcome === 'refused' ? /'([\w-]+)' was defined on line \d+, inside a block that has ended/.exec(a.output)?.[1] ?? null : null;

export const rabbits: Lesson = {
    place: 'rabbits',
    title: 'Rabbits',
    steps: [
        // In the garden, at dusk, with nothing picked yet.
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                hopper("The *beans* are ripe! Let's pick some!"),
                grace("You'll leave pods all over the ground, Hopper. The farmer will know we've been here."),
                hopper("So who's going to tidy *up?*"),
                grace("We'll pull a rabbit."),
                hopper("*I'm* a rabbit!"),
                grace('A different one, Hopper.'),
            ],
        },

        // ── Beat 1: a rabbit tidies up ──────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `Pull a rabbit.\n    ${PILE}\n    State pile.\nDone.` },
        {
            kind: 'say', lines: [
                grace("First comes the rabbit: `Pull a rabbit.` Then comes our pile, with everything we pick. And at the `Done.`, the rabbit tidies up."),
            ],
        },
        { kind: 'player-run', nudge: [hopper('Press Run! I want to see who *comes!*')] },
        { kind: 'tidy', pile: [...PICKED] },
        {
            kind: 'say', lines: [
                hopper('It tidied up the *beans!*'),
                grace('It tidies up everything. When it gets to its `Done.`, whatever was made since it came is gone.'),
                hopper('Maybe it left *one.* I\'ll look.'),
            ],
        },

        // ── Beat 2: gone at its Done (Will it run?) ─────────────────────────────────────────
        { kind: 'write', who: 'hopper', code: `${GIVEN}\nState pile.` },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [grace("It would, if there were still a pile. But Hopper's line comes after the `Done.`")],
                [hopper("There *isn't* any pile!")],
            ],
            after: [
                grace("The pile was made after the rabbit came, so it went when the rabbit did. After the `Done.`, there's nothing called `pile`."),
            ],
        },

        { kind: 'find', entries: ['rabbit'] },

        // ── Beat 3: what was there before it came (Predict) ─────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('But I *wanted* the beans!'),
                grace("Then let's pick some more. And this time, we'll bring a basket."),
            ],
        },
        { kind: 'basket', here: true },
        {
            kind: 'write', who: 'grace',
            code: `Define basket as a series of text.\nPull a rabbit.\n    ${PILE}\n    Insert the second of pile into basket.\nDone.\nState basket.`,
        },
        {
            kind: 'say', lines: [
                grace("The first line is our basket: a series, with nothing in it yet. `Insert` puts something in it."),
                hopper('And *then* the rabbit tidies up?'),
            ],
        },
        {
            kind: 'predict',
            options: ['`(bean)`', '`()`', '`(pod, bean, pod, bean, stalk)`'],
            correct: 0,
            then: [{ kind: 'tidy', pile: [...PICKED], kept: 1 }],
            reactions: [
                [hopper("It's still *there!*")],
                [grace('It would be empty, if the rabbit had tidied the basket. But the basket was there before the rabbit came.')],
                [grace("That's the whole pile. Only one thing went in the basket: the second one.")],
            ],
            after: [
                grace("The basket was made before the rabbit came, so it isn't the rabbit's to tidy. What we put in it is ours."),
            ],
        },

        { kind: 'find', entries: ['insert'] },

        // ── Beat 4: not the whole pile (Will it run?) ───────────────────────────────────────
        { kind: 'basket', here: true },
        { kind: 'say', lines: [hopper("I ate it. Now I want the *whole pile!*")] },
        {
            kind: 'write', who: 'hopper',
            code: `Define basket as a series of text.\nPull a rabbit.\n    ${PILE}\n    The basket becomes pile.\nDone.\nState basket.`,
        },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [grace("It looks like it should. But whose pile is it?")],
                [hopper('Why *not?*')],
            ],
            after: [
                grace("That doesn't put anything in the basket. It says the pile *is* the basket now. And the pile's about to be tidied away."),
                hopper('So I have to put things in one at a *time?*'),
                grace('One at a time. And just the beans, please.'),
            ],
        },

        // ── Beat 5: just the beans (Make) ────────────────────────────────────────────────────
        // ★ The rabbits need it: what is in the basket is what they get to eat.
        { kind: 'write', who: 'hopper', code: GIVEN },
        {
            kind: 'say', lines: [
                grace('Go through the pile for us, friend. Put the beans in a basket, and leave the rest for the rabbit.'),
                hopper("And then say what's *in* there!"),
            ],
        },
        {
            kind: 'exercise',
            task: "Make a basket the rabbit won't tidy away. Go through the pile, and put every `\"bean\"` in the basket. When the rabbit has gone, say what's in the basket.",
            goal: ['(bean, bean)'],
            done: a => right(a) && goesThrough(a) && saidAfter(a) && !typedOut(a) && !typedIn(a),
            hints: [
                [grace('The basket has to be there before the rabbit comes: `Define basket as a series of text.`, above `Pull a rabbit.`')],
                [hopper('Go through it with `For each thing in pile, repeat:`! And `If thing is "bean", insert thing into basket.`'),
                    grace("That goes before the rabbit's `Done.`, and saying what's in the basket goes after it.")],
                [grace('Here it is. Type it yourself:',
                    `Define basket as a series of text.\nPull a rabbit.\n    ${PILE}\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.`)],
            ],
            reactions: [
                // Refused
                {
                    case: 'looking for the pile when it has gone',
                    when: a => endedName(a) !== null && endedName(a) === pileIn(a.code),
                    lines: [grace("The pile's gone by then: that line comes after the rabbit's `Done.` Go through the pile before it.")],
                },
                {
                    case: 'looking for the pile before it is made',
                    when: a => a.outcome === 'refused' && pileIn(a.code) !== null && a.output.includes(`'${pileIn(a.code)}' isn't defined`),
                    lines: [grace("There's no pile yet, at that line. Go through it after the program has made it, and before the rabbit's `Done.`")],
                },
                {
                    case: 'a basket the rabbit tidied',
                    when: a => endedName(a) !== null && new RegExp(`\\bDefine\\s+(?:the\\s+)?${endedName(a)}\\s+as\\s+a\\s+series\\b`, 'i').test(a.code),
                    lines: [grace("The basket was made after the rabbit came, so it went with the pile. Make it before `Pull a rabbit.`")],
                },
                {
                    case: 'something else that has gone',
                    when: a => endedName(a) !== null,
                    lines: [grace("That was made inside a block, and it's gone at the block's `Done.` What you want to keep has to be made before it.")],
                },
                {
                    case: 'the basket becomes another basket',
                    when: a => refusedSaying(a, TOO_SOON) && !new RegExp(`\\bbecomes\\s+(?:the\\s+)?${pileIn(a.code)}\\b`, 'i').test(withoutTexts(a.code)),
                    lines: [grace("The rabbit was here when that was made, so it's about to be tidied away too. `Insert` each bean straight into the basket you had before it came.")],
                },
                {
                    case: 'the basket becomes the pile',
                    when: a => refusedSaying(a, TOO_SOON),
                    lines: [grace("That says the pile is the basket now, and the pile's about to be tidied away. Go through it, and `Insert` the beans one at a time.")],
                },
                {
                    case: 'the pile in the basket',
                    when: a => refusedSaying(a, 'add a series of text value to it'),
                    lines: [hopper("The whole pile won't *fit!* Go through it, and put the beans in one at a time.")],
                },
                {
                    case: 'a basket that says nothing about what goes in it',
                    when: a => refusedSaying(a, 'an empty series has no items'),
                    lines: [grace("There's nothing in it yet, so say what will be: `a series of text`.")],
                },
                {
                    case: 'a series with nothing',
                    when: a => slipThere(a, /\ba\s+series\s+with\s*(?:nothing\b|\.|\(\s*\))/i),
                    lines: [grace("A series with nothing in it says what it will hold: `a series of text`.")],
                },
                {
                    case: 'the basket put in the bean',
                    when: a => { const into = /([\w-]+) is a text, not a series/.exec(a.output)?.[1]; return refusedSaying(a, "can be the target of 'Insert") && into !== undefined && new RegExp(`\\bFor\\s+each\\s+${into}\\s+in\\b`, 'i').test(a.code); },
                    lines: [hopper("You're putting the basket in the *bean!*"), grace('The other way around: `insert thing into basket`.')],
                },
                {
                    case: 'a basket for one thing',
                    when: a => refusedSaying(a, "can be the target of 'Insert"),
                    lines: [grace('A basket has to hold more than one thing, so make it a series: `Define basket as a series of text.`')],
                },
                {
                    case: 'a second basket',
                    when: a => refusedSaying(a, 'already exists in an enclosing scope') || refusedSaying(a, 'is already defined'),
                    lines: [grace("You already have one of those. `Define` makes a new one. To put something in the one you have, use `Insert`.")],
                },
                {
                    case: 'a basket for something else',
                    when: a => refusedSaying(a, 'it can only accept numbers') || (refusedSaying(a, 'is not a defined type') && /\ba\s+series\s+of\s+(?!text\b)/i.test(withoutTexts(a.code))),
                    lines: [grace('Everything in the pile is a text, so the basket has to hold text: `a series of text`.')],
                },
                {
                    case: 'a bean without quote marks',
                    when: a => refusedSaying(a, "'bean' is not a defined type") || refusedSaying(a, "'bean' isn't defined"),
                    lines: [grace('A bean in the pile is a text, so it needs its quote marks: `"bean"`.')],
                },
                {
                    case: 'asking about the whole pile',
                    when: a => refusedSaying(a, 'compare a series of text to a text'),
                    lines: [grace("That asks if the whole pile is a bean. Ask about one thing at a time, with the name your `For each` gives it.")],
                },
                {
                    case: 'a loop that never says repeat',
                    when: a => slipThere(a, /^/) && refusedSaying(a, "expected ',', but found the word 'If'"),
                    lines: [hopper("The `For each` line ends with `, repeat:`!")],
                },
                {
                    case: 'one Done too few',
                    when: a => refusedSaying(a, "expected 'Done.', but the file ended"),
                    lines: [grace("One block never ends. The rabbit's needs a `Done.`, and so does each line that ends with `:`.")],
                },
                {
                    case: 'put in, and not where',
                    when: a => refusedSaying(a, "expected 'after', but found the mark '.'"),
                    lines: [grace('Insert it where? Say so: `insert thing into basket`.')],
                },
                {
                    case: 'in, and not into',
                    when: a => refusedSaying(a, "expected 'after', but found the word 'in'"),
                    lines: [hopper("It's `into`! `insert thing into basket`.")],
                },
                {
                    case: 'another word for Insert',
                    when: a => slipThere(a, /\b(?:add|put|append|push|drop|place|keep|move)\b|\bbasket\s*\+|\bjoined\s+to\b/i),
                    lines: [grace('The word for putting something in a series is `Insert`: `insert thing into basket`.')],
                },
                {
                    case: 'another way to pull a rabbit',
                    when: a => slipThere(a, /^\s*(?:Pull|Get|Call|Fetch|With)\b.*\brabbits?\b/i),
                    lines: [hopper("It's `Pull a rabbit.`, with a period! That's how you *get* one.")],
                },
                // Ran
                {
                    case: 'nothing in the basket',
                    when: a => a.outcome === 'ran' && a.output.trim() === '()',
                    lines: [grace("There's nothing in the basket. The beans in the pile are called `\"bean\"`, spelled just like that. Does anything put them in?")],
                },
                {
                    case: 'nothing said',
                    when: a => a.outcome === 'ran' && a.output.trim() === '',
                    lines: [hopper("What's in the *basket?* It never said!")],
                },
                {
                    case: 'beans said, and never kept',
                    when: a => right(a) && around(a.code) !== null && !typedOut(a) && !/\binsert\b/i.test(withoutTexts(a.code)),
                    lines: [grace("Those are the beans, but the rabbit still gets them. Make a basket before it comes, and `Insert` each bean into the basket.")],
                },
                {
                    case: 'said by the rabbit',
                    when: a => right(a) && around(a.code) !== null && !saidAfter(a),
                    lines: [grace("That's right, but the rabbit's still here when it says so. Will the basket be there when it's gone? Say it after the last `Done.`")],
                },
                {
                    case: 'the answer, and no pile',
                    when: a => right(a) && around(a.code) === null && pileIn(a.code) === null && !/\bFor\s+each\b/i.test(a.code),
                    lines: [hopper("You just *said* beans! We didn't *pick* any!"), grace("Start with `Pull a rabbit.` and the pile, the way they were, and go through the pile.")],
                },
                {
                    case: 'no rabbit',
                    when: a => a.outcome === 'ran' && around(a.code) === null,
                    lines: [grace("Now there's nobody to tidy up! Make the pile after `Pull a rabbit.`, and it'll be gone at the `Done.`")],
                },
                {
                    case: 'a pile the rabbit leaves',
                    when: a => a.outcome === 'ran' && !madeByTheRabbit(a) && pileIn(around(a.code)?.before ?? '') !== null,
                    lines: [grace("The pile was there before the rabbit came, so the rabbit won't tidy it! Make it after `Pull a rabbit.`")],
                },
                {
                    case: 'a different pile',
                    when: a => a.outcome === 'ran' && !madeByTheRabbit(a),
                    lines: [grace("That isn't what we picked. Leave the pile the way it was, pods and all, and let the program find the beans.")],
                },
                {
                    case: 'beans typed out',
                    when: a => right(a) && typedOut(a),
                    lines: [hopper("You just *said* beans! I want the ones from the *pile!*")],
                },
                {
                    case: 'beans picked by hand',
                    when: a => right(a) && !goesThrough(a),
                    lines: [grace("That's both of them, but you had to look for them yourself. Go through the pile with `For each`, and let the program look.")],
                },
                {
                    case: 'a word put in, and not the thing',
                    when: a => a.outcome === 'ran' && typedIn(a),
                    lines: [hopper("That's not one of the beans we *picked!*"), grace("It's a word you typed. When the thing is a bean, put in the thing itself: `insert thing into basket`.")],
                },
                {
                    case: 'said once for every bean',
                    when: a => beans(a) > 2 && !notBeans(a) && /\bstate\b/i.test(withoutTexts(around(a.code)?.inside ?? '')),
                    lines: [grace("It says what's in the basket each time something goes in. Say it once, after the last `Done.`")],
                },
                {
                    case: 'the whole pile kept',
                    when: a => says(a) === 'pod bean pod bean stalk',
                    lines: [grace("That's everything, stalk and all. Ask about each one before it goes in: is it a `\"bean\"`?")],
                },
                {
                    case: 'the stalk kept',
                    when: a => says(a) === 'bean bean stalk',
                    lines: [hopper("There's a *stalk* in my beans!"), grace("It isn't a pod, so it got in. Ask if it *is* a bean.")],
                },
                {
                    case: 'one bean',
                    when: a => beans(a) === 1 && !notBeans(a),
                    lines: [hopper("That's *one* bean! There's two of us!")],
                },
                {
                    case: 'pods and not beans',
                    when: a => says(a) === 'pod pod' || says(a) === 'pod pod stalk',
                    lines: [hopper("Those are all the things that *aren't* beans!")],
                },
                {
                    case: 'more than beans',
                    when: notBeans,
                    lines: [grace("There's more than beans in there. Ask about each one before it goes in: is it a `\"bean\"`?")],
                },
                {
                    case: 'how many, and not the beans',
                    when: a => a.outcome === 'ran' && /^\D*2\D*$/.test(a.output) && beans(a) === 0,
                    lines: [hopper("That's how *many!* I can't eat a *two!*"), grace('Keep the beans themselves: `insert thing into basket`.')],
                },
            ],
            success: [
                hopper("Two beans! That's one *each!*"),
            ],
        },
        { kind: 'tidy', pile: [...PICKED], kept: 2 },
        { kind: 'feast' },
        // They take the basket with them.
        { kind: 'basket', here: false },
        {
            kind: 'say', lines: [
                grace("I've got the basket. Nobody would know we'd been here."),
                hopper('That rabbit never said a *word.* Where does it *go?*'),
                grace('Back to wherever you pull them from.'),
                hopper('...Do you think they have *beans* there?'),
            ],
        },
        { kind: 'leave', who: 'hopper' },
        { kind: 'leave', who: 'grace' },
        { kind: 'map' },
    ],
};
