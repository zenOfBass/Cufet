// Unions: a place in the garden, at dusk. The words are tutorial/garden-7-unions-draft.md's; change
// them there first, then here.
//
// ★ Reached from Objects and from Maps, so nothing here needs either, or anything their stories
// said. It leans on lesson 5's `If` and `Otherwise`, and on lesson 7's series and `For each`.
//
// ★ `Judge` is not taught: `is a` is all the puzzle needs, and it is an `If` the player knows.

import { outputLines, sameWords, withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const saidLines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];
/** What it printed, as one line, words only. */
const said = (a: Attempt) => saidLines(a).map(words).join(' / ');

const TWELVE = 'Define the (number or text) answer as 12.';
const ANSWERS = 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").';
const GOAL = ['10 hops', 'too far', '24 hops', 'after lunch'];

/** Hopper's answers, still as Grace wrote them down. */
const answersAsWritten = (code: string) =>
    /\bDefine\s+(?:the\s+)?answers\s+as\s+a\s+series\b[^(]*(?:\(\s*number\s+or\s+text\s*\)\s*)?with\s*\(\s*5\s*,\s*"too far"\s*,\s*12\s*,\s*"after lunch"\s*\)\s*\./i.test(code)
    && /"too far"[^\n]*"after lunch"/.test(code);
/** What the player wrote, without Grace's line above it. */
const added = (code: string) => code.replace(/\bDefine\s+(?:the\s+)?answers\b[^.]*\./i, '');
const loops = (code: string) => /^\s*(?:For\s+each|While|Repeat)\b/im.test(code);
/** The program asks what kind a value is, in any of the ways there are. */
const asksTheKind = (code: string) =>
    /\bis\s+(?:not\s+)?an?\s+(?:number|text)s?\b/i.test(withoutTexts(code)) || (/\bJudge\b/i.test(code) && /^\s*An?\s+(?:number|text)\b/im.test(code));
/** Hopper's numbers, the doubled ones, or his words are in what the player wrote: they did the work. */
const workedOutByHand = (code: string) => /\b(?:5|10|12|24)\b|\btoo\s+far\b|\bafter\s+lunch\b/i.test(added(code));
const worksThemOut = (a: Attempt) =>
    answersAsWritten(a.code) && loops(added(a.code)) && asksTheKind(added(a.code)) && !workedOutByHand(a.code);

export const unions: Lesson = {
    place: 'kinds',
    title: 'Unions',
    steps: [
        // In the garden, at dusk.
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                grace('How far is it to the strawberries, Hopper?'),
                hopper('Twelve hops!'),
                grace('And the beans?'),
                hopper('*Too far.*'),
                grace("That isn't a number."),
                hopper("It's my answer, though!"),
                grace('Then I need a variable that can hold a number *or* words.'),
            ],
        },

        // ── Beat 1: one variable, two kinds ─────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${TWELVE}\nState answer.\nThe answer becomes "too far".\nState answer.` },
        { kind: 'say', lines: [grace('What do you think it says, friend?')] },
        {
            kind: 'predict',
            options: ['`12`, then `too far`', '`12`, then `12`', '`number`, then `text`'],
            correct: 0,
            reactions: [
                [hopper('Both of my answers, in one variable!')],
                [grace('The third line gives it a new value, so the last line says the new one.')],
                [grace("`number` and `text` are the kinds of thing it can hold. What it says is whatever it's holding.")],
            ],
            after: [
                grace('Most variables keep to one kind. Make one with a number, and it only ever holds numbers.'),
                grace('This one can hold either: a `(number or text)`. A choice of kinds like that is a **union**.'),
            ],
        },

        { kind: 'find', entries: ['union'] },

        // ── Beat 2: not without asking ──────────────────────────────────────────────────────
        { kind: 'say', lines: [grace("Now, there *and back* is twice as far. So I'll double it.")] },
        { kind: 'write', who: 'grace', code: `${TWELVE}\nState answer * 2.` },
        { kind: 'say', lines: [hopper('Will it do it?')] },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [hopper("But it's *twelve!* Anybody can double twelve!")],
                [hopper("You knew! But it's *twelve!* Anybody can double twelve!")],
            ],
            after: [
                grace("It's 12 this time. It could just as well be \"too far\", and nobody can double that."),
                grace('So with a union, you ask which kind it is first.'),
            ],
        },

        // ── Beat 3: asking which kind ───────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${TWELVE}\nIf answer is a number, state answer * 2.\nOtherwise, state answer.` },
        { kind: 'say', lines: [grace('What will it say now?')] },
        {
            kind: 'predict',
            options: ['`24`', '`12`', '`24`, then `12`'],
            correct: 0,
            reactions: [
                [hopper('Twelve there, and twelve back!')],
                [grace("The last line is for when it *isn't* a number. This one is, so it's doubled.")],
                [grace("Only one of them is ever done, the `If` or the `Otherwise`. It's a number, so it's the `If`.")],
            ],
            after: [
                grace('`is a` asks what kind of thing it is. If the answer is yes, Cufet knows it has a number, and lets you double it.'),
                grace("After `Otherwise`, it can only be text. So that's said just as it is."),
            ],
        },

        { kind: 'find', entries: ['is-a'] },

        // ── Beat 4: a whole series of them ──────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('Ask me some more! I have *lots* of answers.')] },
        {
            kind: 'write', who: 'grace',
            code: 'Define answers as a series of (number or text)\n    with (12, "too far", 5).\nFor each answer in answers, repeat:\n    State answer is a number.\nDone.',
        },
        { kind: 'say', lines: [grace('This one only asks. What will it say?')] },
        {
            kind: 'predict',
            options: ['`true`, then `false`, then `true`', '`12`, then `too far`, then `5`', '`true`, then `true`, then `true`'],
            correct: 0,
            reactions: [
                [hopper('A number, not a number, a number. That\'s just how I said them!')],
                [grace("That's what `State answer` would say. This line asks a question, so it says `true` or `false`.")],
                [grace("The one in the middle is text, so that one's `false`.")],
            ],
            after: [
                grace('A series keeps to one kind too, unless you say so: `a series of (number or text)`.'),
            ],
        },

        // ── Beat 5: there and back (Make) ───────────────────────────────────────────────────
        // ★ The rabbits need it: they are going for something to eat, and what the program prints is
        // which one is near enough to walk to, there and back.
        { kind: 'write', who: 'grace', code: ANSWERS },
        {
            kind: 'say', lines: [
                hopper("I'm *hungry.*"),
                grace("Then we'll go to whatever's nearest. I asked you about the peas, the beans, the strawberries and the pond, in that order."),
                hopper('And I told you!'),
                grace("How far is each one there and back, friend? Wherever he gave us a number, that is."),
                hopper('And say my other answers just the way I said them!'),
            ],
        },
        {
            kind: 'exercise',
            task: 'Go through `answers`. When one is a number, double it for there and back, and say it with "hops" after it. When it\'s text, say it just as it is.',
            goal: GOAL,
            done: a => sameWords(a, GOAL) && worksThemOut(a),
            hints: [
                [grace('A `For each` goes through `answers`. Inside it, ask what kind each one is, and say one thing or the other.')],
                [hopper('It\'s `If answer is a number` again! And you can double it right in the hole: `"{answer * 2} hops"`.')],
                [grace('Here it is. Type it yourself, under my line:',
                    'For each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.')],
            ],
            reactions: [
                {
                    case: 'there and back said too',
                    when: a => said(a) === '10 hops there and back / too far / 24 hops there and back / after lunch' && worksThemOut(a),
                    lines: [grace('There and back! Now nobody can think it\'s only one way.')],
                    done: true,
                },
                // Asking the kind
                {
                    // `the type of answer is a number`, `answer's kind`, `If answer = number`.
                    case: 'the kind asked another way',
                    when: a => a.outcome === 'refused'
                        && (/\b(?:type|kind)\s+of\b|'s\s+(?:type|kind)\b|\btypeof\b/i.test(withoutTexts(added(a.code)))
                            || (!asksTheKind(added(a.code)) && /^\s*If\b(?![^\n]*\bis\b)[^\n]*\b(?:number|text)\b/im.test(withoutTexts(added(a.code))))),
                    lines: [grace('To ask what kind it is, say `If answer is a number`.')],
                },
                {
                    case: 'is a number with no a',
                    when: a => a.outcome === 'refused' && /\bis\s+(?:not\s+)?(?:number|text)\b/i.test(withoutTexts(a.code)),
                    lines: [hopper("There's an `a` in it! `is a number`, or `is a text`.")],
                },
                {
                    case: 'the kind in quote marks',
                    when: a => a.outcome === 'refused' && /\bis\s+(?:not\s+)?an?\s+"/i.test(a.code),
                    lines: [hopper("A kind isn't something to say! No quote marks: `is a number`.")],
                },
                {
                    case: 'another word for the kind',
                    when: a => refusedSaying(a, 'is not a defined type') && /\bis\s+(?:not\s+)?an?\s+(?!number\b|text\b)[a-z]/i.test(withoutTexts(a.code)),
                    lines: [grace("Cufet's words for the two kinds are `number` and `text`.")],
                },
                {
                    case: 'not in front',
                    when: a => a.outcome === 'refused' && /\b(?:If|when)\s+not\b/i.test(withoutTexts(added(a.code))),
                    lines: [grace('The `not` goes inside the question: `If answer is not a number`.')],
                },
                {
                    case: 'no loop yet',
                    when: a => refusedSaying(a, "'answer' isn't defined") && !loops(added(a.code)),
                    lines: [grace("There's no `answer` yet. The loop makes one each time round: `For each answer in answers, repeat:`.")],
                },
                {
                    case: 'the union taken out',
                    when: a => refusedSaying(a, 'every item in a series must be the same type'),
                    lines: [grace('Without `of (number or text)`, a series keeps to one kind. Put my line back the way it was.')],
                },
                {
                    case: "asked about Hopper's words",
                    when: a => a.outcome === 'refused' && !asksTheKind(added(a.code)) && /\bis\s+(?:not\s+)?"/i.test(added(a.code)),
                    lines: [grace("He might say anything at all, so don't ask about the words. Ask about the kind: `If answer is a number`.")],
                },
                {
                    case: 'picked out one by one',
                    when: a => refusedSaying(a, 'This value could be any of'),
                    lines: [grace('Cufet can only keep track of a variable. Go through `answers` with `For each`, and ask about the variable it gives you.')],
                },
                {
                    case: 'answer given a new value',
                    when: a => refusedSaying(a, 'Check which it is first') && asksTheKind(added(a.code)) && /\bbecomes\b[^\n]*[*+]/i.test(added(a.code)),
                    lines: [grace("Leave `answer` the way it is. Double it in the line that says it: `\"{answer * 2} hops\"`.")],
                },
                {
                    case: 'a number joined to words',
                    when: a => refusedSaying(a, 'you can only join text to text') || refusedSaying(a, 'use * with number and text')
                        || refusedSaying(a, "expected '.', but found the text"),
                    lines: [hopper('Put it in a hole! `"{answer * 2} hops"`.')],
                },
                {
                    case: 'asked about the whole series',
                    when: a => (a.outcome === 'ran' && /\b(?:If|Judge)\s+(?:the\s+)?answers\b/i.test(a.code)) || refusedSaying(a, 'with series of (number or text)'),
                    lines: [grace('`answers` is all of them at once. Ask about just the one your loop is on.')],
                },
                {
                    case: 'doubled in the wrong place',
                    when: a => refusedSaying(a, 'arithmetic requires numbers on both sides') && asksTheKind(added(a.code)),
                    lines: [grace("Cufet lets you double it only where it's sure to be a number: on the side of the `If` where the answer to `is a number` is yes.")],
                },
                {
                    // Before 'doubled without asking': the two end with the same line of Cufet's.
                    case: 'in a hole without asking',
                    when: a => refusedSaying(a, "'converted to text' doesn't work on (number or text)"),
                    lines: [grace('A hole needs to know what kind it has, too. Ask before you use it: `If answer is a number`.')],
                },
                {
                    case: 'doubled without asking',
                    when: a => refusedSaying(a, 'Check which it is first'),
                    lines: [grace("They aren't all numbers, so ask before you double: `If answer is a number`.")],
                },
                {
                    case: 'too much in the hole',
                    when: a => refusedSaying(a, "expected '}', but found the name"),
                    lines: [grace('Only the sum goes in the hole, with a `*`: `"{answer * 2} hops"`.')],
                },
                {
                    case: 'no comma after the question',
                    when: a => refusedSaying(a, 'needs a comma or a colon before') && asksTheKind(added(a.code)),
                    lines: [grace('A comma goes after the question, and one after `Otherwise`: `If answer is a number,` and then what to do.')],
                },
                // It ran
                {
                    case: 'nothing under the answers',
                    when: a => a.outcome === 'ran' && said(a) === '' && added(a.code).trim() === '',
                    lines: [hopper("That's only what Grace wrote! Go through it, underneath.")],
                },
                {
                    case: "Hopper's answers changed",
                    when: a => a.outcome === 'ran' && !answersAsWritten(a.code),
                    lines: [hopper("Those aren't my answers! Put back what I said, and work it out underneath.")],
                },
                {
                    case: 'all the answers at once',
                    when: a => saidLines(a).some(line => line.startsWith('(5, too far')),
                    lines: [hopper("That's everything I said, all at once! Go through it one at a time.")],
                },
                {
                    case: 'worked out by hand',
                    when: a => sameWords(a, GOAL) && workedOutByHand(a.code),
                    lines: [grace('Right words! But you worked them out yourself. Let the program do it: `answer * 2`, whatever the answer is.')],
                },
                {
                    case: 'one variable for each answer',
                    when: a => sameWords(a, GOAL) && !loops(added(a.code)),
                    lines: [grace("Right words! But he'll have more to say tomorrow. Go through `answers` with `For each`, and it won't matter how many there are.")],
                },
                {
                    case: 'the words of the sum',
                    when: a => saidLines(a).some(line => /(?:\banswer|\d)\s*[*+]/i.test(line)),
                    lines: [hopper("It only said the words! What it should work out goes in curly brackets: `{answer * 2}`.")],
                },
                {
                    case: 'the word answer',
                    when: a => saidLines(a).some(line => /^answer\.?$/i.test(line)),
                    lines: [hopper("It said the *word* \"answer\"! Take off the quote marks, and it'll say mine.")],
                },
                {
                    case: 'hops after everything',
                    when: a => /\btoo far hops\b/.test(said(a)),
                    lines: [grace("\"Too far hops\"? Only the numbers get `hops` after them. After `Otherwise`, say his words on their own.")],
                },
                {
                    case: "only one way",
                    when: a => /^5(?: hops)?\b/.test(said(a)) && /\b12(?: hops)?\b/.test(said(a)) && !/\b(?:10|24)\b/.test(said(a)),
                    lines: [grace("That's how far it is to get there. We have to come back, too! Double it.")],
                },
                {
                    case: 'the words left out',
                    when: a => said(a) === '10 hops / 24 hops' || said(a) === '10 / 24',
                    lines: [hopper('Where did my *other* answers go? They need an `Otherwise`!')],
                },
                {
                    case: 'the numbers left out',
                    when: a => said(a) === 'too far / after lunch',
                    lines: [grace("Those are the ones that aren't numbers. Now the ones that are: double them, and put `hops` after.")],
                },
                {
                    case: 'one hop',
                    when: a => said(a) === '10 hop / too far / 24 hop / after lunch',
                    lines: [hopper('More than one of them is `hops`, with an `s`!')],
                },
                {
                    case: 'no hops',
                    when: a => said(a) === '10 / too far / 24 / after lunch',
                    lines: [grace('Right numbers! Ten of what, though? Put `hops` after them.')],
                },
                {
                    case: 'the numbers said twice',
                    when: a => a.outcome === 'ran' && saidLines(a).length > GOAL.length && GOAL.every(line => saidLines(a).some(one => words(one) === words(line))),
                    lines: [grace("Everything we need is there, and then some. For each answer, say one thing or the other: that's what `Otherwise` is for.")],
                },
                {
                    case: 'only true and false',
                    when: a => said(a) === 'true / false / true / false',
                    lines: [grace("That's which ones are numbers. Now do something about it: put the question after an `If`.")],
                },
            ],
            success: [
                grace("The peas are nearest. That's ten hops, there and back."),
                hopper('Is that lunch?'),
                grace("That's lunch."),
            ],
        },

        // Off they go to the peas. Then back, and it is after lunch.
        { kind: 'say', lines: [grace('You had two kinds of answer in one series, friend, and you knew what to do with each.')] },
        { kind: 'leave', who: 'grace' },
        { kind: 'leave', who: 'hopper' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                grace("You said \"after lunch\" for the pond, Hopper. Well, it's after lunch. How far is it?"),
                hopper('*Too far.*'),
            ],
        },
        { kind: 'map' },
    ],
};
