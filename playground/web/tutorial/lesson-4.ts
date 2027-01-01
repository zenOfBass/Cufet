// Lesson 4: becomes. The words are tutorial/lesson-4-draft.md's, and that file is where they are
// agreed; change them there first, then here.

import { outputLines, plainly, sameWords, typesOut, withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);

const lines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];

const COUNTDOWN = ['3', '2', '1', 'Go!'];
const HOPS = ['Hop 1!', 'Hop 2!', 'Hop 3!'];

// ★ Right programs that use more than the lessons have taught. They are told so, and they count:
// "you counted them yourself" is wrong of somebody whose program counted (play-tested).
const increments = (code: string) => /^\s*Increment\b/im.test(withoutTexts(code));
/** Nothing counted yet, so that all three hops are counted: Grace says so at the end. */
const startsAtZero = (code: string) => /^\s*Define\s+[a-z][\w-]*\s+as\s+0\s*\./im.test(plainly(code));
/** One bigger before EVERY hop: `{hop + 2}` says the right thing, and the variable never gets there (play-tested). */
const growsEachTime = (code: string) => (withoutTexts(code).match(/\bbecomes\b|^\s*Increment\b/gim) ?? []).length >= 3 || loops(code);
const loops = (code: string) => /^\s*(While|Repeat|For\s+each)\b/im.test(code);

export const lesson4: Lesson = {
    number: 4,
    title: 'Becomes',
    steps: [
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },

        // ── Beat 1: becoming something else ─────────────────────────────────────────────────
        { kind: 'say', lines: [hopper("Then let's do some becoming! Remember the program Cufet refused?")] },
        {
            kind: 'write', who: 'hopper',
            code: 'Define answer as 7 * 7.\nState "The answer is {answer}.".\nThe answer becomes 8 * 8.\nState "The answer is {answer}.".',
        },
        {
            kind: 'say', lines: [
                hopper('`Define` makes a new variable. `becomes` gives a new value to one you already have.'),
                grace('And we write `The` in front, so the line starts with a capital, like a sentence.'),
                hopper("Now, bet you can't guess what it says, friend!"),
            ],
        },
        {
            kind: 'predict',
            options: [
                '`The answer is 49.`, then `The answer is 64.`',
                '`The answer is 64.` twice',
                '`The answer is 49.` twice',
            ],
            correct: 0,
            reactions: [
                [hopper('Got it in one! The first sentence came before the change, and the second came after.')],
                [grace("Cufet works from the top down. When it said the first sentence, the answer hadn't changed yet.")],
                [hopper('Nope, it changed! The second one says 64.')],
            ],
            after: [grace('`becomes` changes what a variable holds, from that line down. Everything above it saw the old value.')],
        },

        // ── Beat 2: one more than itself ────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: 'Define answer as 7 * 7.\nThe answer becomes answer + 1.\nState "The answer is {answer}.".' },
        {
            kind: 'say', lines: [
                hopper(`Ooo, this one's my favorite. "The answer becomes answer plus one." Looks impossible, right? Nothing can be one more than itself!`),
                grace('Type what you think it will say, friend.'),
            ],
        },
        {
            kind: 'predict-lines',
            slots: 1,
            // The draft has one remark whatever the guess: a wrong guess is never a fail here.
            right: [],
            wrong: [[]],
            after: [
                hopper("Here's the trick. `becomes` doesn't mean \"is the same as\". Cufet works out the right side first, using the answer as it is right now. Forty-nine, plus one."),
                grace('And then the answer becomes that. It was forty-nine, and then it *became* fifty.'),
            ],
        },

        // Not with Beat 1: the entry would give away Beat 2's trick.
        { kind: 'find', entries: ['becomes'] },

        // ── Beat 3: a countdown ─────────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('I know what that\'s good for. A countdown! Three, two, one, go!')] },
        {
            kind: 'parsons',
            brought: { by: 'hopper', how: 'thrown' },
            tiles: [
                'State count.',
                'The count becomes count - 1.',
                'State "Go!".',
                'State count.',
                'Define count as 3.',
                'The count becomes count - 1.',
                'State count.',
            ],
            intro: [hopper('Your turn, friend. Put them in order! Three, two, one, and then go!')],
            done: a => sameWords(a, COUNTDOWN),
            hints: [
                [grace('A variable has to be defined before anything else can use it. Which tile does that?')],
                [hopper('Say the number, then take one away, then say it again!')],
                [grace("Here's the order. Build it yourself:",
                    'Define count as 3. · State count. · The count becomes count - 1. · State count. · The count becomes count - 1. · State count. · State "Go!".')],
            ],
            reactions: [
                {
                    case: 'the Define not first',
                    when: a => refusedSaying(a, "'count' isn't defined"),
                    lines: [grace('The variable has to be defined before anything uses it. Put the `Define` on top.')],
                },
                {
                    case: 'the same number twice',
                    when: a => lines(a).some((line, i, all) => i > 0 && line !== 'Go!' && line === all[i - 1]),
                    lines: [hopper('It said the same number twice! Something has to change it in between.')],
                },
                {
                    case: '"Go!" too early',
                    when: a => lines(a).includes('Go!') && lines(a).at(-1) !== 'Go!',
                    lines: [hopper('Hey, I went too early! "Go!" comes after one.')],
                },
            ],
            success: [hopper('Go! Go go go!')],
        },
        // And off he goes, so Grace's line is true on screen.
        { kind: 'leave', who: 'hopper' },
        { kind: 'say', lines: [grace("He'll be back.")] },
        { kind: 'enter', who: 'hopper' },

        // ── Beat 4: a blank page ────────────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: '' },
        {
            kind: 'say', lines: [
                hopper("I'm back! Now count my hops! Hop one, hop two, hop three!"),
                grace('The page is empty, friend. Start a variable at zero, and make it one bigger before each hop.'),
            ],
        },
        {
            kind: 'exercise',
            start: '',
            task: 'Start a variable at zero, and make it one bigger before each hop.',
            goal: HOPS,
            done: a => sameWords(a, HOPS) && /\bbecomes\b/.test(a.code) && growsEachTime(a.code) && !typesOut(a.code, HOPS) && startsAtZero(a.code),
            hints: [
                [grace('Start with `Define hops as 0.` Then, for each hop, make it one bigger and say it.')],
                [hopper('Making it bigger is `The hops becomes hops + 1.` Saying it needs a hole: `{hops}`!')],
                [grace('Here it is. Type it yourself:',
                    'Define hops as 0.\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".')],
            ],
            reactions: [
                {
                    case: 'Increment for becomes',
                    when: a => sameWords(a, HOPS) && increments(a.code) && growsEachTime(a.code) && !typesOut(a.code, HOPS) && startsAtZero(a.code),
                    lines: [hopper("Ooo, `Increment`! That's a shortcut for `becomes`. You're ahead of us, friend!")],
                    done: true,
                },
                {
                    case: 'a loop before loops',
                    when: a => sameWords(a, HOPS) && loops(a.code),
                    lines: [hopper("You got a loop to do it! We're coming to those. You're ahead of us, friend!")],
                    done: true,
                },
                {
                    case: 'counted by hand',
                    when: a => sameWords(a, HOPS) && !/\bbecomes\b/.test(a.code) && !increments(a.code),
                    lines: [grace('Those are the right hops, but you counted them yourself. Make a variable, and let `becomes` do the counting.')],
                },
                {
                    case: 'a variable nobody says',
                    when: a => sameWords(a, HOPS) && typesOut(a.code, HOPS),
                    lines: [hopper("Right hops! But your variable isn't in them. Leave a hole for it, in curly brackets.")],
                },
                {
                    case: 'one more in the hole',
                    when: a => sameWords(a, HOPS) && !growsEachTime(a.code) && startsAtZero(a.code),
                    lines: [grace("Right hops! But some of the adding is in the holes, and nothing keeps it. Make the variable itself one bigger before *every* hop.")],
                },
                {
                    case: 'one already counted',
                    when: a => sameWords(a, HOPS) && !startsAtZero(a.code),
                    lines: [grace('Right hops! But yours starts with one already counted. Start at zero, and make it one bigger before *every* hop, the first one too.')],
                },
                {
                    case: 'said before made bigger',
                    when: a => words(lines(a)[0] ?? '') === 'hop 0',
                    lines: [hopper("Hop zero? I haven't hopped yet! Make it one bigger *before* you say it.")],
                },
                {
                    case: 'started at one',
                    when: a => words(lines(a)[0] ?? '') === 'hop 2' && !startsAtZero(a.code),
                    lines: [grace("It's made one bigger before the first hop, so start one lower, at zero.")],
                },
                {
                    case: 'hop one never said',
                    when: a => words(lines(a)[0] ?? '') === 'hop 2',
                    lines: [hopper('Nobody said hop *one!* Make it one bigger, and then say it, every time.')],
                },
                {
                    case: 'the name without a hole',
                    when: a => lines(a).some(line => words(line) === 'hop hops'),
                    lines: [hopper('"Hop hops"! The variable needs a hole, in curly brackets.')],
                },
                {
                    case: '"is" instead of becomes',
                    when: a => refusedSaying(a, "write 'becomes' instead of 'is'"),
                    lines: [grace('Changing a variable uses `becomes`, not `is`.')],
                },
                {
                    case: '= instead of becomes',
                    when: a => refusedSaying(a, "'=' is comparison, not assignment"),
                    lines: [grace('Cufet says it well itself: changing a variable uses `becomes`.')],
                },
                {
                    case: 'Define a second time',
                    when: a => refusedSaying(a, 'is already defined in this scope'),
                    lines: [hopper("That's the one Cufet refused before! `Define` is only for the first time. After that, it's `becomes`.")],
                },
                {
                    case: 'a typo in the name',
                    when: a => refusedSaying(a, 'Did you mean'),
                    lines: [hopper('Cufet even guessed what you meant!')],
                },
                {
                    case: 'become without its s',
                    when: a => a.outcome === 'refused' && /\bbecome\b/.test(a.code),
                    lines: [hopper("So close! It's `becomes`, with an s.")],
                },
                {
                    case: 'one more than nothing',
                    when: a => refusedSaying(a, "expected a value, but found the mark '+'"),
                    lines: [grace("One more than what? The variable's name goes in front of the `+`, too.")],
                },
                {
                    case: 'added but not kept',
                    when: a => refusedSaying(a, "expected 'becomes', but found the mark '+'"),
                    lines: [grace('That adds one, but nothing keeps it. Say what it becomes: `The`, the variable, `becomes`, and then the adding.')],
                },
                {
                    case: 'only the last hop',
                    when: a => lines(a).length === 1 && words(lines(a)[0]!) === 'hop 3',
                    lines: [grace('It went all the way to three before it said anything. Say the hop each time you make it one bigger.')],
                },
                {
                    case: 'stopped early',
                    when: a => lines(a).length > 0 && lines(a).length < 3 && lines(a).every((line, i) => words(line) === `hop ${i + 1}`),
                    lines: [hopper('Good start! Keep going: one bigger, then say it, all the way to hop three.')],
                },
                {
                    case: 'the numbers alone',
                    when: a => lines(a).join(' ') === '1 2 3',
                    lines: [hopper('Right numbers! Now put each one in a sentence: `Hop`, and then a hole for your variable.')],
                },
            ],
            success: [
                hopper("Three hops! I counted every one. Well, Cufet did."),
                grace('You started at nothing, and became something new three times over.'),
            ],
        },

        // ── Before the lesson ends ──────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                grace('So far, Cufet does every line, every time, top to bottom.'),
                hopper('But here\'s a secret, friend: it can decide things too. Like saying "Rest!" only when I\'m tired.'),
                grace('And every decision starts with a question.'),
            ],
        },

        { kind: 'end', text: 'End of lesson 4.' },
    ],
};
