// Records: a place in the garden, between the rows of the vegetable beds. The words are
// tutorial/garden-4-records-draft.md's; change them there first, then here.
//
// ★ Records can be reached straight from lesson 9, before Objects, so nothing here leans on objects
// or on `'s`. A player who did Objects first may reach for `'s` all the same: there is a reaction.

import { outputLines, plainly, sameWords, typesOut, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const saidLines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];

const PATCH = 'Define patch as a record with (the row 3, the hops 12).';
/** The patch once Hopper has counted: ten hops from Beat 3 on, for the rest of the lesson. */
const COUNTED = 'Define patch as a record with (the row 3, the hops 10).';
const PLANS = ['Grace: row 3, 10 hops.', 'Hopper: row 4, 10 hops.'];

/** The plan is a record, and Hopper's is a copy of it: not a second record typed out again. */
const makesARecord = (code: string) => /\brecord\s+with\b/i.test(code);
const copiesThePlan = (code: string) => /\bDefine\s+mine\s+as\s+plan\s*\./i.test(plainly(code));
/** Grace's own plan is changed. Swapping the names over then prints the right words (play-tested). */
const changesGraces = (code: string) => /\b(?:row|hops)\s+of\s+plan\s+becomes\b/i.test(plainly(code));

export const records: Lesson = {
    place: 'records',
    title: 'Records',
    steps: [
        // Between the rows of the vegetable beds, at dusk.
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper('Rows and rows and rows. Which one has the clover?'),
                grace('Row three, twelve hops in. I can smell it.'),
                hopper('Row three, twelve hops. Row three... twelve... row twelve?'),
                grace('Two numbers that go together. Cufet can keep them together, as one thing.'),
            ],
        },

        // ── Beat 1: two things, kept together ───────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${PATCH}\nState the hops of patch.` },
        { kind: 'say', lines: [grace('What do you think it says, friend?')] },
        {
            kind: 'predict',
            options: ['`12`', '`the hops of patch`', '`3`'],
            correct: 0,
            reactions: [
                [hopper('Twelve hops! Just like you said.')],
                [grace("There are no quote marks, so Cufet doesn't say the words. It looks in the patch, and finds the hops.")],
                [hopper("That's the row! We asked for the hops.")],
            ],
            after: [
                grace('A **record** holds a few things together, each with its own label. This one has a `row` and `hops`.'),
                grace('`the hops of patch` reads one of them, just the way you would say it.'),
            ],
        },

        { kind: 'find', entries: ['record'] },

        // ── Beat 2: only ten hops ───────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('Wait. I counted. It was only ten hops!')] },
        { kind: 'write', who: 'hopper', code: `${PATCH}\nThe hops of patch becomes 10.\nState the hops of patch.` },
        { kind: 'say', lines: [hopper('Type what you think it will say now, friend!')] },
        {
            kind: 'predict-lines',
            slots: 1,
            // A wrong guess is never a fail. Running it shows the answer.
            right: [],
            wrong: [[]],
            after: [grace('A part of a record can become something new, the same way a variable can.')],
        },

        // ── Beat 3: a copy ──────────────────────────────────────────────────────────────────
        {
            kind: 'write', who: 'hopper',
            code: `${COUNTED}\nDefine shortcut as patch.\nThe hops of shortcut becomes 5.\nState the hops of patch.\nState the hops of shortcut.`,
        },
        { kind: 'say', lines: [hopper("I made my own: a shortcut! The same patch, but fewer hops. What will it say?")] },
        {
            kind: 'predict',
            options: ['`10`, then `5`', '`5`, then `5`', '`10`, then `10`'],
            correct: 0,
            reactions: [
                [grace("Right. The shortcut changed, and the patch didn't.")],
                [hopper('I thought so too! But only my shortcut changed.')],
                [grace('The shortcut did change, to five. Only the patch stayed the same.')],
            ],
            after: [grace('`Define shortcut as patch` made a copy. Storing a record always does, and changing one leaves the other alone.')],
        },

        { kind: 'find', entries: ['copy'] },

        // ── Beat 4: only what it was told ───────────────────────────────────────────────────
        { kind: 'write', who: 'hopper', code: `${COUNTED}\nState the clover of patch.` },
        { kind: 'say', lines: [hopper("And how much clover is there? It's the clover patch, so it must know.")] },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [hopper("I hoped so too! But nobody told it about clover. It only has the parts it was made with.")],
                [grace('Right. We gave it a row and hops, and that is all it has.')],
            ],
            after: [grace('A record has the parts it was made with, no more and no fewer.')],
        },

        // ── Beat 5: splitting up ────────────────────────────────────────────────────────────
        // ★ The rabbits need it: they split up to search two rows, and Hopper's plan is Grace's
        // with one thing changed. What the program prints is where each of them goes.
        { kind: 'write', who: 'grace', code: '' },
        {
            kind: 'say', lines: [
                grace("Row three is long. Let's split up. You take row four, right beside it, the same ten hops in."),
                hopper("So my plan is your plan, but one row over. I'm not typing it all again!"),
                grace("You don't have to. Copy mine, and change your row."),
            ],
        },
        {
            kind: 'exercise',
            task: "Make `plan`, a record with a `row` of 3 and `hops` of 10. Copy it into `mine`, and change the row of `mine` to 4. Then say both plans.",
            goal: PLANS,
            done: a => sameWords(a, PLANS) && makesARecord(a.code) && copiesThePlan(a.code) && !changesGraces(a.code) && !typesOut(a.code, PLANS),
            hints: [
                [grace('Five lines: my plan, then your copy, then your row, then a sentence for each of us.')],
                [hopper('Copying is just `Define mine as plan.` Then `The row of mine becomes 4.`')],
                [grace('Here it is. Type it yourself:',
                    'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".')],
            ],
            reactions: [
                {
                    case: 'a part without the',
                    when: a => a.outcome === 'refused' && /expected '\)', but found the (number|name)/.test(a.output) && /\brecord\s+with\b/i.test(a.code),
                    lines: [grace('Each part starts with `the`: `the row 3`.')],
                },
                {
                    case: 'a record without with',
                    when: a => refusedSaying(a, "expected 'with', but found the mark '('"),
                    lines: [grace("It's `a record with`, and then its parts in round brackets.")],
                },
                {
                    case: 'curly brackets',
                    when: a => refusedSaying(a, "expected '(', but found the mark '{'"),
                    lines: [grace('A record takes round brackets: `a record with (the row 3, the hops 10)`.')],
                },
                {
                    case: "'s on a record",
                    when: a => refusedSaying(a, "possessive access ('s) requires an object, but got a record"),
                    lines: [grace("A record's parts are read with `the … of`: `the row of mine`.")],
                },
                {
                    case: 'Copy into',
                    when: a => a.outcome === 'refused' && /^\s*Copy\b/im.test(a.code),
                    lines: [grace('To copy my plan, give the copy a name: `Define mine as plan.`')],
                },
                {
                    case: 'a copy of',
                    when: a => refusedSaying(a, "'the copy of …'"),
                    lines: [grace('Storing it already makes the copy. It\'s just `Define mine as plan.`')],
                },
                {
                    // ★ Before the next one: Cufet gives both the same words (since 2026-12-23), and the
                    // hole is told apart by the code.
                    case: 'a hole without the',
                    when: a => refusedSaying(a, "reading a field needs 'the' in front") && /\{\s*(row|hops)\s+of\b/i.test(a.code),
                    lines: [hopper("It needs its `the`, in the holes too! `{the row of plan}`.")],
                },
                {
                    case: 'of without the',
                    when: a => refusedSaying(a, "reading a field needs 'the' in front"),
                    lines: [hopper("It needs its `the`! `the row of plan`.")],
                },
                {
                    case: '\'s to change the row',
                    when: a => refusedSaying(a, 'possessive assignment requires an object'),
                    lines: [grace('A record\'s parts are changed with `of`: `The row of mine becomes 4.`')],
                },
                {
                    case: 'Define for a part',
                    when: a => refusedSaying(a, "expected 'as', but found the word 'of'"),
                    lines: [grace("`mine` has a row already, so there's nothing to define. To change it, use `becomes`: `The row of mine becomes 4.`")],
                },
                {
                    case: 'whose row?',
                    when: a => a.outcome === 'refused' && /'(row|hops)' isn't defined/.test(a.output),
                    lines: [grace('Whose row? Say whose it is: `the row of plan`, or `the row of mine`.')],
                },
                {
                    case: 'a part it does not have',
                    when: a => refusedSaying(a, 'this record has no field named'),
                    lines: [hopper("A plan doesn't have that! It only has a `row` and `hops`.")],
                },
                {
                    case: 'the row as text',
                    when: a => refusedSaying(a, "holds a number, not a text"),
                    lines: [grace('A row is a number, and `"4"` is text. Take off the quote marks.')],
                },
                {
                    case: 'the plans, and more',
                    when: a => a.outcome === 'ran' && saidLines(a).length > 2 && PLANS.every(plan => saidLines(a).some(line => words(line) === words(plan))),
                    lines: [grace('Both plans are there! Now take out whatever says the rest.')],
                },
                {
                    case: 'a plan joined to a sentence',
                    when: a => refusedSaying(a, 'A record has no text of its own'),
                    lines: [hopper("A whole plan won't fit in a sentence! Put in just the parts you want: `{the row of plan}`.")],
                },
                {
                    case: 'the whole plan',
                    when: a => saidLines(a).some(line => line.startsWith('record(')),
                    lines: [hopper("That's the whole plan! Say it in a sentence, with holes.")],
                },
                {
                    case: "Grace's row changed",
                    when: a => saidLines(a).some(line => /^grace\b.*\brow 4\b/i.test(line)) || (sameWords(a, PLANS) && changesGraces(a.code)),
                    lines: [grace("Hey, that's *my* row you changed! Change `mine`.")],
                },
                {
                    case: "Hopper's row not changed",
                    when: a => saidLines(a).some(line => /^hopper\b.*\brow 3\b/i.test(line)),
                    lines: [hopper("That's Grace's row! Mine is one over: row 4.")],
                },
                {
                    case: 'the plans typed out',
                    when: a => sameWords(a, PLANS) && typesOut(a.code, PLANS),
                    lines: [grace('Right sentences! But you filled them in yourself. Leave holes, and let the plans do it: `{the row of plan}`.')],
                },
                {
                    case: 'typed out again',
                    when: a => sameWords(a, PLANS) && !copiesThePlan(a.code),
                    lines: [grace("Right sentences! But you typed my plan all over again. Copy it: `Define mine as plan.`")],
                },
            ],
            success: [hopper('Row four, ten hops. Got it!')],
        },

        // Off they go, each down a row. Then back.
        { kind: 'leave', who: 'grace' },
        { kind: 'leave', who: 'hopper' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper('Nothing in row four. Well, a snail.'),
                grace('Row three is *all* clover.'),
                hopper("...I'll be in row three."),
                grace('You kept two numbers together, and made a copy for each of us.'),
            ],
        },

        // ── Before it ends ──────────────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper("Grace? What if we wrote down what's in *every* row?"),
                grace("Then we'd need a way to look it up."),
            ],
        },
        { kind: 'map' },
    ],
};
