// Channels: a place in the garden, by the sluice gate the farmer waters it with. The words are
// tutorial/garden-15-channels-draft.md's; change them there first, then here.
//
// ★ It is reached from Tasks, and leans on its `Have rabbit start a task` and `Done.`, and on the nine lessons
// (`While`, `becomes`, `void`). Nothing Tasks' story said is needed.
//
// ★ The rabbits need it: the apples and pears are up the stream, too far to carry them from. The stream runs down
// to the farmer's sluice gate, and through the garden when that is open. So the rabbit they pull opens it, goes
// up there and puts things in, and they take them out here: one task sends, and the rest of the program receives.
// `Close` is the rabbit shutting the gate.
//
// ★ The loop the exercise asks for is the last thing they are shown before it (Beat 4). It wasn't at first, and
// the user, playing it, called the exercise "a big step".
//
// ★ A right answer has to work for any number of things, so it goes on until a delivery is `void`. Taking three
// out one by one prints the same, and is told so.

import { outputLines, withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const program = (sends: readonly string[], closes: boolean, then: string) =>
    `Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n`
    + sends.map(thing => `        Send "${thing}" through water.\n`).join('')
    + (closes ? '        Close water.\n' : '')
    + `    Done.\n${then}Done.`;
const TAKE = '    State the delivery from water.\n';
const FRUIT = ['a pear', 'an apple'];
const GOAL = ['a boot', 'an apple', 'a pear'];
const FIRST = '    Define arrival as the delivery from water.\n';
const LOOP = '    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\n';

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const wantsAPeriod = (a: Attempt) => a.output.includes('this line needs a period at the end');
/** Refused, with `slip` in the line Cufet's message names. */
const slipThere = (a: Attempt, slip: RegExp) => {
    if (a.outcome !== 'refused' || wantsAPeriod(a)) return false;
    const at = /\bHere on line (\d+)/.exec(a.output) ?? /\bline (\d+)/i.exec(a.output);
    return slip.test(withoutTexts(a.code.split('\n')[Number(at?.[1]) - 1] ?? ''));
};
/** Cufet stopped a delivery that nobody would ever send. */
const neverComes = (a: Attempt) => a.outcome === 'ran' && a.output.includes('will never come');

const DELIVERY = /\bdelivery\s+from\s+(?:the\s+)?water\b/gi;
/** The right words for one, in the line Cufet stopped at: then something else is wrong with it. */
const DELIVERY_THERE = /\bdelivery\s+from\s+(?:the\s+)?water\b/i;
const deliveries = (code: string) => (withoutTexts(code).match(DELIVERY) ?? []).length;
const CLOSES = /^\s*Close\s+(?:the\s+)?water\b/i;
const closes = (code: string) => code.split('\n').some(line => CLOSES.test(line));
/** What the task does: the lines from the one that starts it to its own `Done.` */
const inTheTask = (code: string) => {
    const lines = withoutTexts(code).split('\n'), from = lines.findIndex(line => /\bstart\s+(?:a\s+)?task\b/i.test(line));
    return from < 0 ? [] : lines.slice(from + 1, blockEnd(lines, from));
};
/** Where the block that opens on line `from` has its `Done.`, or the `until` of a Repeat. */
function blockEnd(lines: readonly string[], from: number): number {
    let open = 0;
    for (let i = from; i < lines.length; i++) {
        if (/^\s*(?:Done|until)\b/i.test(lines[i]!)) { if (--open === 0) return i; }
        else if (/:\s*$/.test(lines[i]!)) open++;
    }
    return lines.length;
}
const LOOPS = /^\s*(?:While|Repeat|For\s+each)\b/i;
const loops = (code: string) => withoutTexts(code).split('\n').some(line => LOOPS.test(line));
/** A loop that asks for another delivery each time around. */
const goesOnTaking = (code: string) => {
    const lines = withoutTexts(code).split('\n');
    return lines.some((line, i) => LOOPS.test(line) && lines.slice(i, blockEnd(lines, i) + 1).join('\n').search(DELIVERY) >= 0);
};
/** It asks whether there is nothing left. `but void is` doesn't ask, it only says what to use then. */
const asksForVoid = (code: string) => /\b(?:While|until|If|when)\b[^\n]*\bvoid\b/i.test(withoutTexts(code).replace(/\bbut\s+void\s+is\b/gi, ''));

/** What came out, as it was said: `boot apple pear`, with a `void` where it said that. */
const cameOut = (a: Attempt) => a.outcome === 'ran' && !neverComes(a)
    ? (words(outputLines(a.output).join(' ')).match(/\b(?:boot|apple|pear|void)\b/g) ?? []).join(' ') : '';
const right = (a: Attempt) => cameOut(a) === 'boot apple pear' && !a.output.includes('nothing more can be sent');
/** What the task puts in the water. */
const sent = (code: string) => [...code.matchAll(/^\s*Send\s+"([^"\n]*)"/gim)].map(m => words(m[1]!).split(' ').at(-1)).join(' ');
/** A thing typed in place of what came out of the water: in any text that isn't sent. */
const typedOut = (code: string) => code.split('\n').some(line => !/^\s*Send\b/i.test(line) && /"[^"\n]*\b(?:boot|apple|pear)\b/i.test(line));
const closedInTheTask = (code: string) => inTheTask(code).some(line => CLOSES.test(line));

export const channels: Lesson = {
    place: 'channels',
    title: 'Channels',
    steps: [
        // In the garden, by the farmer's sluice gate. It is shut, and the bed along the front is dry.
        { kind: 'ground', scene: 'garden' },
        { kind: 'sluice' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                hopper('Grace! There are *apples* up there! And *pears!* All the way up the stream!'),
                grace("That's a long way to carry them."),
                hopper("We could just *eat* them up there."),
                grace("Or the water could carry them. See the sluice gate? The farmer opens it to water the garden, and the stream runs right down here."),
                hopper('And so do the *pears!*'),
                grace('If somebody puts them in.'),
                hopper("Who's *somebody?*"),
                grace("We'll pull a rabbit."),
            ],
        },

        // ── Beat 1: in the order they were sent (Predict) ───────────────────────────────────
        { kind: 'write', who: 'grace', code: program(FRUIT, false, TAKE) },
        {
            kind: 'say', lines: [
                grace('The `water` is a channel. The rabbit\'s task puts things in with `Send`, and `the delivery from water` is the next thing that gets here.'),
            ],
        },
        {
            kind: 'predict',
            options: ['`a pear`', '`an apple`', '`a pear`, then `an apple`'],
            correct: 0,
            then: [{ kind: 'float', things: ['pear', 'apple'], caught: 1 }],
            reactions: [
                [hopper('The pear went in first, so it got here first!')],
                [grace("The apple is behind the pear. Things come out of the water in the order they went in.")],
                [grace("They're both in the water. But one delivery is only one thing.")],
            ],
            after: [
                hopper('My *apple!* It went right *by!*'),
                grace('We only asked for one delivery. Each time you ask, you get the next thing.'),
            ],
        },

        { kind: 'find', entries: ['channel', 'delivery'] },

        // ── Beat 2: nobody said that was all (Predict) ──────────────────────────────────────
        { kind: 'say', lines: [hopper('Then ask *lots!*')] },
        { kind: 'write', who: 'hopper', code: program(FRUIT, false, TAKE.repeat(3)) },
        {
            kind: 'predict',
            question: 'Two things go in, and it asks for three. What happens the third time?',
            options: ['It says `an apple` again', 'It says `void`', 'Cufet stops and explains'],
            correct: 2,
            shows: 'will never come',
            then: [{ kind: 'float', things: ['pear', 'apple'], caught: 2 }],
            reactions: [
                [grace("The apple is out of the water by then. A delivery is always the next thing, and there isn't one.")],
                [grace("It would, if it knew that was all. But nobody has said so.")],
                [hopper('It says nothing else is *coming!*')],
            ],
            after: [
                grace("A delivery waits until something comes. But the rabbit had nothing more to send, so it would have waited forever. Cufet saw that, and stopped it."),
            ],
        },
        { kind: 'feast' },

        // ── Beat 3: shutting the gate (Predict) ─────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('So how do we know when that\'s *all?*'),
                grace("The rabbit has to say so. When that's all, it can shut the gate."),
            ],
        },
        { kind: 'write', who: 'grace', code: program(FRUIT, true, TAKE.repeat(3)) },
        { kind: 'say', lines: [grace('`Close water.` shuts the gate.')] },
        {
            kind: 'predict',
            options: ['`a pear`, `an apple`, then `void`', '`void`, `void`, then `void`', 'Cufet stops and explains'],
            correct: 0,
            then: [{ kind: 'float', things: ['pear', 'apple'], caught: 2, closed: true }],
            reactions: [
                [hopper('They still got *here!*')],
                [grace("What's already in the water still gets here. `Close` only says that nothing more is going in.")],
                [grace('It did last time. This time, the rabbit said that was all.')],
            ],
            after: [
                grace("So when a delivery is `void`, that's the end of it. The gate is shut, and there's nothing left in the water."),
            ],
        },

        { kind: 'find', entries: ['close'] },
        { kind: 'feast' },

        // ── Beat 4: until there's nothing left (Predict) ────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('What if there are *lots?* Do I have to ask, and ask, and *ask?*'),
                grace('A loop can do the asking.'),
            ],
        },
        { kind: 'write', who: 'grace', code: program(FRUIT, true, FIRST + LOOP) },
        {
            kind: 'say', lines: [
                grace('`arrival` is one delivery. The loop says what it is, and then makes it the next one.'),
            ],
        },
        {
            kind: 'predict',
            options: ['`a pear`, then `an apple`', '`a pear`, `an apple`, then `void`', '`a pear`, over and over'],
            correct: 0,
            then: [{ kind: 'float', things: ['pear', 'apple'], caught: 2, closed: true }],
            reactions: [
                [hopper('And then it *stopped!* All by itself!')],
                [grace("The last delivery is `void`, but nobody says it. The loop asks first, and that's where it stops.")],
                [grace("It would, if `arrival` were always the pear. But the last line in the loop makes it the next delivery.")],
            ],
            after: [
                grace("It goes on for as long as `arrival` is not `void`. So it doesn't matter how many things there are."),
            ],
        },
        { kind: 'feast' },

        // ── Beat 5: everything there is (Make) ──────────────────────────────────────────────
        // ★ The rabbits need it: nobody down here knows how much is coming.
        {
            kind: 'say', lines: [
                hopper('*More!* And this time, *I* get the first one!'),
                grace("There's something stuck in the gate, Hopper. It has to come out before the rest."),
                hopper("Then *that's* mine!"),
            ],
        },
        { kind: 'write', who: 'grace', code: program(GOAL, false, FIRST) },
        {
            kind: 'say', lines: [
                grace("`arrival` is the first thing that gets here. Now take out the rest, friend, and say what each one is."),
                hopper("*All* of it! However much there *is!*"),
            ],
        },
        {
            kind: 'exercise',
            task: "Say each thing that comes down the water, until there's nothing left in it. It should work however many things the rabbit sends.",
            goal: GOAL,
            done: a => right(a) && closedInTheTask(a.code) && goesOnTaking(a.code) && asksForVoid(a.code) && !typedOut(a.code),
            hints: [
                [grace("First, the rabbit has to say when that's all. `Close water.` goes in its task, after the last `Send`.")],
                [hopper('Then a loop! `While arrival is not void, repeat:`'),
                    grace('In the loop, say what `arrival` is, and then make it the next delivery: `The arrival becomes`...')],
                [grace('Here it is. Type it yourself:', program(GOAL, true, FIRST + LOOP))],
            ],
            reactions: [
                // Shutting the gate
                {
                    case: 'another word for Close',
                    when: a => slipThere(a, /^\s*(?:shut|stop|end|finish|turn|switch|block)\b.*\bwater\b/i),
                    lines: [grace('The word for that is `Close`: `Close water.`')],
                },
                {
                    case: 'a Close with a word too many',
                    when: a => slipThere(a, /^\s*Close\b/i) && !refusedSaying(a, 'inside a block that has ended'),
                    lines: [grace("It's only `Close water.`")],
                },
                {
                    case: 'closed before the last Send',
                    when: a => a.outcome === 'ran' && a.output.includes('nothing more can be sent'),
                    lines: [hopper("It shut the gate *too soon!*"), grace('`Close water.` goes after the last `Send`.')],
                },
                // The loop
                {
                    case: 'a loop over the water',
                    when: a => refusedSaying(a, 'a channel of text, not a series') || slipThere(a, /^\s*For\s+each\b.*\bwater\b/i),
                    lines: [grace("The water isn't a series: nobody down here knows how much is in it. Ask for one delivery after another, with a `While`.")],
                },
                {
                    case: 'a loop that counts',
                    when: a => slipThere(a, /^\s*(?:For\s+each|Repeat)\b.*(?:\d|\btimes\b)/i),
                    lines: [grace("We don't know how many things there'll be. It should go on while `arrival` is not `void`.")],
                },
                {
                    case: 'a Define in the loop',
                    when: a => refusedSaying(a, "'arrival' already exists") || refusedSaying(a, "'arrival' is already defined"),
                    lines: [grace("There's already an `arrival`. It only has to change: `The arrival becomes`, and then the next delivery.")],
                },
                {
                    case: 'another word for void',
                    when: a => slipThere(a, /^\s*(?:While|If|until)\b.*\b(?:nothing|something|anything|empty|over|closed|null|none|gone)\b/i),
                    lines: [grace("When there's nothing left, `arrival` is `void`. So the question is `arrival is not void`.")],
                },
                {
                    case: 'a loop with no question about arrival',
                    when: a => slipThere(a, /^\s*(?:While|If|until)\b/i) && !slipThere(a, /\barrival\s+is\s+(?:not\s+)?void\b(?!\s+not)/i),
                    lines: [grace('It needs a question to ask each time: `While arrival is not void, repeat:`')],
                },
                {
                    case: 'an until at the top',
                    when: a => slipThere(a, /^\s*Repeat,?\s+until\b/i),
                    lines: [grace('An `until` goes at the end of a `Repeat`, after its lines. To ask first, use `While arrival is not void, repeat:`')],
                },
                {
                    case: 'a hole that might be void',
                    when: a => refusedSaying(a, "'arrival' might be void"),
                    lines: [grace("In there, Cufet wants to know what to say if it's `void`. You can say it by itself: `State arrival.`")],
                },
                // Asking for the next one
                {
                    case: 'the whole channel',
                    when: a => slipThere(a, /\bbecomes\s+(?:the\s+)?water\b/i) || a.outcome === 'ran' && /^\s*State\s+(?:the\s+)?water\s*\./im.test(a.code),
                    lines: [grace("That's the whole channel. The next thing in it is `the delivery from water`.")],
                },
                {
                    case: 'another way to ask for a delivery',
                    when: a => slipThere(a, /\b(?:deliver\w*|arrives|next|receive\w*|takes?|gets?|catch\w*)\b/i) && (!slipThere(a, DELIVERY_THERE) || slipThere(a, /\bnext\s+delivery\b/i)),
                    lines: [grace('The words are `the delivery from water`.')],
                },
                {
                    case: 'asked for when the water has gone',
                    when: a => refusedSaying(a, 'inside a block that has ended'),
                    lines: [grace("When the rabbit goes, so does the water, and everything in it. Put this above the rabbit's `Done.`")],
                },
                {
                    case: 'a loop or a rabbit with no Done',
                    when: a => refusedSaying(a, "expected 'Done.', but the file ended"),
                    lines: [grace("One block never ends. The task needs a `Done.`, and so do the loop and the rabbit.")],
                },
                // Ran
                {
                    case: 'something else sent',
                    when: a => a.outcome === 'ran' && sent(a.code) !== 'boot apple pear',
                    lines: [grace('That\'s not what the rabbit had up there. It was a boot, an apple and a pear, in that order.')],
                },
                {
                    case: 'things typed out',
                    when: a => a.outcome === 'ran' && typedOut(a.code),
                    lines: [hopper("You *typed* that! What if it sends a *carrot?*"), grace('Say `arrival`, whatever it is.')],
                },
                {
                    case: 'closed after the loop',
                    when: a => neverComes(a) && closes(a.code),
                    lines: [grace("The loop waits for the `Close`, and the `Close` waits for the loop. It goes in the rabbit's task, after the last `Send`.")],
                },
                {
                    case: 'never closed',
                    when: neverComes,
                    lines: [hopper("It's still *waiting!*"), grace("Nobody said that was all. In the task, after the last `Send`, `Close water.`")],
                },
                {
                    case: 'the question the wrong way around',
                    when: a => a.outcome === 'ran' && cameOut(a) === '' && /\bWhile\s+(?:the\s+)?arrival\s+is\s+void\b|\bIf\s+(?:the\s+)?arrival\s+is\s+void\b/i.test(withoutTexts(a.code)),
                    lines: [grace("`arrival` is a boot, so it isn't `void`, and the loop never starts. It should go on while `arrival` is *not* `void`.")],
                },
                {
                    case: 'nothing said of what came',
                    when: a => a.outcome === 'ran' && cameOut(a) === '',
                    lines: [hopper("So what *came?* It never said!")],
                },
                {
                    case: 'the first thing missed',
                    when: a => cameOut(a) !== '' && !/^boot/.test(cameOut(a)) && deliveries(a.code) < 3,
                    lines: [hopper('It never said the *first* one! And that one\'s *mine!*'), grace('Say what `arrival` is first, and then ask for the next delivery.')],
                },
                {
                    case: 'the first thing said twice',
                    when: a => /^boot boot apple/.test(cameOut(a)),
                    lines: [hopper('*Two* boots?'), grace("The loop says the first thing too, so it doesn't need saying before.")],
                },
                {
                    case: 'a delivery asked for and not kept',
                    when: a => a.outcome === 'ran' && goesOnTaking(a.code) && !right(a) && !/void$/.test(cameOut(a)),
                    lines: [grace('Every time it says `the delivery from water`, another thing comes out. Ask once each time around, and keep it in `arrival`.')],
                },
                {
                    case: 'void said at the end',
                    when: a => /void$/.test(cameOut(a)),
                    lines: [hopper("*Void?* I'm not eating *that!*"), grace('Ask whether `arrival` is `void` before you say it.')],
                },
                {
                    case: 'only the first thing',
                    when: a => cameOut(a) === 'boot',
                    lines: [hopper("That's only *one!*"), grace('It has to go around again, for as long as `arrival` is not `void`. That\'s a `While`.')],
                },
                {
                    case: 'some of it left in the water',
                    when: a => cameOut(a) !== '' && !right(a),
                    lines: [hopper("That's not *all* of it!")],
                },
                {
                    case: 'taken out one by one',
                    when: a => right(a) && !loops(a.code),
                    lines: [grace("That's right for three things. But if the rabbit sent four, one would go right by. Use a loop that goes on until there's nothing left.")],
                },
                {
                    case: 'closed from down here',
                    when: a => right(a) && closes(a.code) && !closedInTheTask(a.code),
                    lines: [grace("You shut the gate from down here, and the rabbit might not be done yet. It knows when that's all, so `Close water.` goes in its task.")],
                },
                {
                    case: 'never asks if that is all',
                    when: a => right(a) && !asksForVoid(a.code),
                    lines: [grace("That stops after three things. If the rabbit sent four, one would go right by. Go on while `arrival` is not `void`.")],
                },
            ],
            success: [
                hopper('Here it *comes!* Mine, mine, *mine!*'),
            ],
        },
        { kind: 'float', things: ['boot', 'apple', 'pear'], caught: 3, closed: true },
        // ★ What was stuck up there, in front of the rest, is the first one, and Hopper said it was his.
        { kind: 'taste' },
        {
            kind: 'say', lines: [
                hopper("...It's a bit *chewy.*"),
                grace('Have a pear, Hopper.'),
            ],
        },
        { kind: 'map' },
    ],
};
