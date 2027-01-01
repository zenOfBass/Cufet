// Lesson 7: series. The words are tutorial/lesson-7-draft.md's, and that file is where they are
// agreed; change them there first, then here.

import { outputLines, quoteMarkMissing, sameWords, typesOut, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);

const lines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];

const FRIENDS = 'Define friends as a series with ("Grace", "Hopper", "friend").';
const GREET_ALL = 'For each name in friends, repeat:\n    State "Hello, {name}!".\nDone.';
const FOUR_HELLOS = ['Hello, Grace!', 'Hello, Hopper!', 'Hello, friend!', 'Hello, Lettuce!'];
const HOPS = 'Define hops as a series with (3, 5, 2).';
const TEN = ['I hopped 10 times!'];

/** Lettuce is in the series itself, not greeted by a line of her own. */
const lettuceInTheSeries = (code: string) => /series\s+with\s*\([^)]*"Lettuce"[^)]*\)/.test(code);
const usesForEach = (code: string) => /^\s*For\s+each\b/im.test(code);

/** The loop adds up the days: the variable it makes is used after its line. It once came to ten without them (play-tested). */
const usesEachDay = (code: string) => [...code.matchAll(/^\s*For\s+each\s+(?:(?:number|the)\s+)?([a-z][\w-]*)\s+in\b([\s\S]*)/gim)].some(([, day, rest]) => new RegExp(`\\b${day}\\b`).test(rest!.split('\n').slice(1).join('\n')));

/** Ten is in the program already, or its sum is: the adding was done by the player. */
const tenByHand = (code: string) => /\b10\b|\b3\s*\+\s*5\b/.test(code);

export const lesson7: Lesson = {
    number: 7,
    title: 'Series',
    steps: [
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },

        // ── Beat 1: a series ────────────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper("It's called a **series**. Here's a list of friends.")] },
        { kind: 'write', who: 'hopper', code: `${FRIENDS}\nState friends.` },
        { kind: 'say', lines: [grace('That last one is you, friend. What do you think it says?')] },
        {
            kind: 'predict',
            options: ['`(Grace, Hopper, friend)`', 'Only `Grace`', '`friends`'],
            correct: 0,
            reactions: [
                [hopper('All three, in the order I wrote them!')],
                [grace('`friends` is the whole series, so Cufet says all of it.')],
                [hopper('No quote marks on `friends`, remember? Cufet says what the variable holds.')],
            ],
            after: [grace('A series keeps a list of things, in order, in one variable. The parentheses, `(` and `)`, hold the things, with a comma between each.')],
        },

        { kind: 'find', entries: ['series'] },

        // ── Beat 2: one from the series ─────────────────────────────────────────────────────
        { kind: 'write', who: 'hopper', code: `${FRIENDS}\nState "Hello, {the second of friends}!".` },
        { kind: 'say', lines: [hopper('Now I only want one of them. Which one?')] },
        {
            kind: 'predict',
            options: ['`Hello, Grace!`', '`Hello, Hopper!`', '`Hello, friend!`'],
            correct: 1,
            // The draft has one remark here whichever was chosen.
            reactions: [[], [], []],
            after: [
                grace("Cufet counts from one, like you would: Grace is the first, Hopper is the second, you're the third. You can say `the last of friends` too."),
                hopper('Now a trick question. What about the fourth?'),
            ],
        },
        { kind: 'write', who: 'hopper', code: `${FRIENDS}\nState the fourth of friends.` },
        {
            kind: 'predict',
            options: ['`friend`', 'Nothing at all', 'Cufet stops and explains'],
            correct: 2,
            shows: "There's no item 4",
            reactions: [
                [hopper("Ha! There are only three. Cufet won't make up a fourth. It stops and tells you.")],
                [hopper("Ha! There are only three. Cufet won't make up a fourth. It stops and tells you.")],
                [hopper("Too smart for me! Only three friends, so there's no fourth.")],
            ],
            after: [],
        },

        { kind: 'find', entries: ['place'] },

        // ── Beat 3: for each ────────────────────────────────────────────────────────────────
        { kind: 'say', lines: [grace('Now, greeting them all. You could write three `State` lines. Or this.')] },
        { kind: 'write', who: 'grace', code: `${FRIENDS}\n${GREET_ALL}` },
        { kind: 'say', lines: [hopper('What will it say, friend?')] },
        {
            kind: 'predict',
            options: [
                '`Hello, Grace!`, `Hello, Hopper!`, `Hello, friend!`',
                'Only `Hello, Grace!`',
                '`Hello, name!` three times',
            ],
            correct: 0,
            reactions: [
                [hopper('Hello to you too!')],
                [grace("`For each` doesn't stop after the first. It goes around once for every friend in the series.")],
                [grace("`name` is in a hole, the curly brackets, so Cufet fills it in. Each time around, it's the next friend.")],
            ],
            after: [
                grace('`For each` gives every thing in the series a turn. Each time around, `name` stands for the one whose turn it is.'),
                hopper('No counting, no `becomes`. It knows when it runs out!'),
            ],
        },

        { kind: 'find', entries: ['for-each'] },

        // ── Beat 4: one more friend ─────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('Wait, we forgot someone. Lettuce!'),
                grace('Lettuce is lunch, Hopper.'),
                hopper("Lettuce is a friend *and* lunch. Put her at the end of the series, friend. Don't touch the loop."),
            ],
        },
        {
            kind: 'exercise',
            task: 'Put `"Lettuce"` at the end of the series. Don\'t touch the loop.',
            goal: FOUR_HELLOS,
            done: a => sameWords(a, FOUR_HELLOS) && lettuceInTheSeries(a.code) && usesForEach(a.code),
            hints: [
                [grace('The friends are all in the first line. Add one more inside the parentheses.')],
                [hopper('A comma after `"friend"`, then `"Lettuce"` in quote marks!')],
                [grace('Here it is. Type it yourself:', 'Define friends as a series with ("Grace", "Hopper", "friend", "Lettuce").')],
            ],
            reactions: [
                {
                    case: 'Lettuce inserted',
                    when: a => sameWords(a, FOUR_HELLOS) && /^\s*Insert\s+"Lettuce"\s+into\b/im.test(a.code) && usesForEach(a.code),
                    lines: [grace("`Insert` adds to a series that's already made. That works too, and you never touched the loop.")],
                    done: true,
                },
                {
                    case: 'Lettuce without quote marks',
                    when: a => refusedSaying(a, "'Lettuce' starts with a capital letter, so it can't be a name") && !quoteMarkMissing(a),
                    lines: [grace('Without quote marks, Cufet thinks `Lettuce` is a variable. Each friend in the series is text, in quote marks.')],
                },
                {
                    case: 'Add for Lettuce',
                    when: a => refusedSaying(a, "'Add' isn't a word Cufet uses"),
                    lines: [grace('You can do it without a new line. Put `"Lettuce"` in the first one, inside the parentheses, after `"friend"`.')],
                },
                {
                    case: 'and before Lettuce',
                    when: a => refusedSaying(a, "'and' needs both sides to be the same kind of thing"),
                    lines: [hopper('No `and` in a series! Just a comma between each friend.')],
                },
                {
                    case: 'no comma before Lettuce',
                    when: a => refusedSaying(a, "expected ')', but found the text"),
                    lines: [hopper('Every friend needs a comma between them and the next!')],
                },
                {
                    case: 'a second Define friends',
                    when: a => refusedSaying(a, "'friends' is already defined"),
                    lines: [grace("One `Define` per variable. Add Lettuce to the line that's already there.")],
                },
                {
                    // Judging is on words, so "Hello, lettuce!" matches; the series check is not.
                    case: 'lettuce without a capital',
                    when: a => sameWords(a, FOUR_HELLOS) && /series\s+with\s*\([^)]*"lettuce"/.test(a.code),
                    lines: [hopper("Lettuce has a big L! Cufet says exactly what's in the quote marks.")],
                },
                {
                    case: 'two marks for Lettuce',
                    when: a => sameWords(a, FOUR_HELLOS) && /series\s+with\s*\([^)]*"Lettuce[!.,?]+"/.test(a.code),
                    lines: [hopper("*Two* marks after Lettuce! The loop says one already, so in the series she's only `\"Lettuce\"`.")],
                },
                {
                    case: 'Lettuce greeted by hand',
                    when: a => sameWords(a, FOUR_HELLOS) && !lettuceInTheSeries(a.code),
                    lines: [hopper('That works, but the loop should do it! Put Lettuce in the series.')],
                },
                {
                    case: 'Lettuce at the front',
                    when: a => lines(a).length === 4 && words(lines(a)[0]!) === 'hello lettuce',
                    lines: [hopper("She's in! But she's at the front. New friends go on the end!")],
                },
                {
                    case: 'two friends in one text',
                    when: a => /"[^"]+,\s*Lettuce"/.test(a.code),
                    lines: [grace("`\"friend, Lettuce\"` is one text, so it's one friend. Each of them needs quote marks of their own.")],
                },
                {
                    case: 'somebody left out',
                    when: a => a.outcome === 'ran' && lines(a).length < 4 && lettuceInTheSeries(a.code),
                    lines: [hopper('We lost somebody! Keep all three friends, and put Lettuce after them.')],
                },
            ],
            success: [
                hopper('Hello, Lettuce!'),
                grace('The series grew, and the loop went around once more by itself.'),
            ],
        },

        // ── Beat 5: adding up ───────────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper("Lunch count! I've got a puzzle for you, friend.")] },
        {
            kind: 'write', who: 'hopper',
            code: 'Define carrots as a series with (2, 4, 1).\nDefine total as 0.\nFor each count in carrots, repeat:\n    The total becomes total + count.\nDone.\nState "We ate {total} carrots!".',
        },
        {
            kind: 'predict',
            options: ['`We ate 7 carrots!`', '`We ate 1 carrots!`', '`We ate 2 carrots!`, `We ate 6 carrots!`, then `We ate 7 carrots!`'],
            correct: 0,
            reactions: [
                [hopper('Seven! Two, then four more, then one more.')],
                [grace("`becomes` doesn't throw the old total away. It's `total + count`, so each count is *added* to what's there.")],
                [grace('The `State` is after `Done.`, outside the loop. So it only speaks once, at the end.')],
            ],
            after: [grace("Start a total at zero, then add each one to it. That's how you add up a whole series.")],
        },

        // ── Beat 6: a blank page, with the series started ───────────────────────────────────
        // Grace writes the first line before she says she has (as the blank pages are emptied first).
        { kind: 'write', who: 'grace', code: HOPS },
        {
            kind: 'say', lines: [
                hopper('Your turn, friend! I hopped three times on Monday, five on Tuesday and two on Wednesday. How many is that altogether?'),
                grace("No working it out in your head. I've started the series for you."),
            ],
        },
        {
            kind: 'exercise',
            task: 'Add up the hops with `For each`, and say the total in a sentence.',
            goal: TEN,
            done: a => sameWords(a, TEN) && usesForEach(a.code) && usesEachDay(a.code) && !typesOut(a.code, TEN),
            hints: [
                [grace('Start a total at zero, before the loop.')],
                [hopper('Then go through `hops` with `For each`, and each time around, the total becomes the total plus that day\'s hops. Say it after `Done.`')],
                [grace('Here it is. Type it yourself:',
                    `${HOPS}\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes total + count.\nDone.\nState "I hopped {total} times!".`)],
            ],
            reactions: [
                {
                    case: 'the State inside the loop',
                    when: a => new Set(lines(a)).size > 1 && words(lines(a).at(-1) ?? '') === 'i hopped 10 times',
                    lines: [hopper("Ha, a running score! The last one's right. Move the `State` after `Done.` so it only says the end.")],
                },
                {
                    case: 'the total never started',
                    when: a => refusedSaying(a, "'total' isn't defined"),
                    lines: [grace('The total has to start somewhere. Begin it at zero, before the loop.')],
                },
                {
                    case: 'the total started inside the loop',
                    when: a => refusedSaying(a, 'inside a block that has ended'),
                    lines: [grace('Cufet explains it: a variable made inside the loop is gone after `Done.` Define it before the loop starts.')],
                },
                {
                    case: 'Add to the total',
                    when: a => refusedSaying(a, "'Add' isn't a word Cufet uses"),
                    lines: [grace("To add to a variable, use `becomes`: `The total becomes`, and then the total plus that day's hops.")],
                },
                {
                    case: 'the whole series added',
                    when: a => refusedSaying(a, 'arithmetic requires numbers on both sides'),
                    lines: [hopper('`hops` is the whole series! Add the one whose turn it is, the variable after `For each`.')],
                },
                {
                    case: '"of" instead of "in"',
                    when: a => refusedSaying(a, "expected 'in', but found the word 'of'"),
                    lines: [grace('It\'s `For each count in hops`, with "in".')],
                },
                {
                    case: 'ten typed after a loop',
                    when: a => sameWords(a, TEN) && usesForEach(a.code) && typesOut(a.code, TEN),
                    lines: [grace('Right number, but you typed it. Leave a hole for the total, and let Cufet say what it came to.')],
                },
                {
                    case: 'a loop that never looks at the days',
                    when: a => sameWords(a, TEN) && usesForEach(a.code) && !usesEachDay(a.code),
                    lines: [grace("It comes to ten, but the loop never looks at the hops. Each time around, add that day's.")],
                },
                {
                    case: 'ten added up another way',
                    when: a => sameWords(a, TEN) && !usesForEach(a.code) && !tenByHand(a.code),
                    lines: [grace("That's ten, and Cufet did the adding. This one's for trying `For each`, though. Can you do it that way too?")],
                },
                {
                    case: 'ten worked out by hand',
                    when: a => sameWords(a, TEN) && !usesForEach(a.code),
                    lines: [grace('Right number, but you worked it out yourself. Let `For each` do the adding.')],
                },
                {
                    case: 'only the last day',
                    when: a => words(lines(a).at(-1) ?? '') === 'i hopped 2 times' && usesForEach(a.code),
                    lines: [grace('Each day took the place of the one before, so only Wednesday is left. The total has to become the *total plus* that day.')],
                },
                {
                    case: 'the days counted',
                    when: a => words(lines(a).at(-1) ?? '') === 'i hopped 3 times' && usesForEach(a.code),
                    lines: [hopper("That counted the days! Add on that day's hops, not just one.")],
                },
                {
                    case: 'ten without its sentence',
                    when: a => lines(a).join(' ') === '10' && usesForEach(a.code),
                    lines: [hopper("Ten! That's it! Now say it in a sentence, with a hole for the total.")],
                },
                {
                    case: 'For each without repeat',
                    when: a => refusedSaying(a, "expected ',', but found the mark ':'"),
                    lines: [grace('A `For each` line ends with `, repeat:`.')],
                },
                {
                    case: 'the total without a hole',
                    when: a => words(lines(a).at(-1) ?? '') === 'i hopped total times',
                    lines: [hopper('It said the *word* total! The variable needs a hole, in curly brackets: `{total}`.')],
                },
                {
                    case: 'a comma after repeat',
                    when: a => refusedSaying(a, "expected ':', but found the mark ','"),
                    lines: [grace('After `repeat` comes a colon. The adding goes on a line of its own under it, and `Done.` closes the loop.')],
                },
                {
                    case: 'the total not kept',
                    when: a => refusedSaying(a, "expected 'becomes', but found the mark '+'"),
                    lines: [grace('That adds them, but nothing keeps it. Write `The total becomes`, and then the adding.')],
                },
            ],
            success: [
                hopper('Ten! My legs knew it was a lot.'),
                grace('A variable to keep the total, and `For each` to add every day to it. Well done, friend.'),
            ],
        },

        // ── Before the lesson ends ──────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper("Ten hops for me! Now do Grace's week."),
                grace("That's the whole adding-up again, with my numbers. And again for every rabbit we know."),
                hopper('Unless the adding-up gets a name of its own. Then Cufet can do it for anyone\'s week.'),
            ],
        },

        { kind: 'end', text: 'End of lesson 7.' },
    ],
};
