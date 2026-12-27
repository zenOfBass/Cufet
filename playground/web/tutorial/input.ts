// Reading input: a place in the garden, at dusk, among the lettuces. The words are
// tutorial/garden-12-input-draft.md's; change them there first, then here.
//
// ★ It is reached from Files, and leans on nothing of Files': only on the nine lessons, and most on
// lesson 9's `void` and `but void is`. The player may not have been to Text.
//
// ★ The player is somebody in this one: a rabbit that is eating can only see lettuce, so friend
// watches for the farmer, and the program is how the rabbits ask. After the exercise it is run once
// more, for real, and what the rabbits do goes by the player's own answer. Any answer is a true one.
//
// ★ The page runs the player's program again with answers of its own (`tries`), since a program that
// is right for 25 can be wrong for 4, for `lots`, and for no answer at all.

import { withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
/** Cufet refused it over a missing period: that is what to say, whatever else is in the program. */
const wantsAPeriod = (a: Attempt) => a.output.includes('this line needs a period at the end');
/** Refused, with `slip` in the line Cufet's message names. */
const slipThere = (a: Attempt, slip: RegExp, keepTexts = false) => {
    if (a.outcome !== 'refused' || wantsAPeriod(a)) return false;
    const line = a.code.split('\n')[Number(/\bline (\d+)/i.exec(a.output)?.[1]) - 1] ?? '';
    return slip.test(keepTexts ? line : withoutTexts(line));
};

/** It stopped to read a line. */
const asked = (a: Attempt) => a.outcome === 'ran' && a.typed !== undefined;
/** What it said once it was answered, words only. */
const reply = (a: Attempt | undefined) => words((a?.printed ?? []).slice(1).join(' '));
const bites = (a: Attempt | undefined) => { const n = /-?\d+/.exec((a?.printed ?? []).slice(1).join(' ')); return n ? Number(n[0]) : null; };
const saysRun = (a: Attempt | undefined) => /\brun\b/.test(reply(a));
/** What it said when the page answered `answer`. */
const to = (a: Attempt, answer: string | null) => a.tries?.find(t => t.typed?.[0] === answer);
/** Right about somebody that many steps away. */
const counts = (a: Attempt, steps: number) => { const t = to(a, String(steps)); return bites(t) === steps - 10 && !saysRun(t); };
const runs = (a: Attempt, answer: string | null) => { const t = to(a, answer); return saysRun(t) && bites(t) === null; };
const countsBoth = (a: Attempt) => counts(a, 25) && counts(a, 12);
/** It said something before it stopped to read. */
const saysWhatFor = (a: Attempt) => (a.printed?.[0] ?? '').trim() !== '';

const QUESTION = 'State "How many steps away is the farmer?".';
const WATCH = 'State "What can you see, friend?".\nDefine seen as read a line from the input but void is "nothing".\nState "{seen}? Oh no!".';
const CONVERTED = `${QUESTION}\nDefine answer as read a line from the input but void is "".\nDefine steps as answer converted to number but void is 0.`;

export const input: Lesson = {
    place: 'input',
    title: 'Reading input',
    steps: [
        // In the garden, at dusk.
        { kind: 'ground', scene: 'garden' },
        { kind: 'lettuces' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                hopper('*Lettuce!*'),
                grace('Wait, Hopper. Somebody has to watch for the farmer.'),
                hopper('*You* watch!'),
                grace("I can't watch and eat. When I'm eating, all I can see is lettuce."),
                hopper('Our friend could watch!'),
                grace('Our friend *could* watch. Then we need a program that asks.'),
            ],
        },

        // ── Beat 1: it stops, and waits for you ─────────────────────────────────────────────
        { kind: 'write', who: 'hopper', code: WATCH },
        {
            kind: 'say', lines: [
                grace('**The input** is what you type while a program is running. When it gets to `read a line from the input`, it stops, and waits for you.'),
            ],
        },
        { kind: 'player-run', nudge: [hopper('Press Run! What can you *see?*')] },
        {
            kind: 'say', lines: [
                hopper('That sounds *terrible!*'),
                grace("You'd say that about anything, Hopper."),
            ],
        },

        // ── Beat 2: no answer ───────────────────────────────────────────────────────────────
        { kind: 'say', lines: [grace("Now say you're too busy to answer, friend. What will it say then?")] },
        {
            kind: 'predict',
            typed: [null],
            options: ['`nothing? Oh no!`', '`void? Oh no!`', '`? Oh no!`'],
            correct: 0,
            reactions: [
                [hopper("*Nothing?!* That's the *worst* kind!")],
                [grace("You're close! No answer is `void`. But `but void is` says what to use in its place.")],
                [grace("That's what it says if you answer with an empty line. No answer at all is something else.")],
            ],
            after: [
                grace("When there's no line to read, you get `void`. That's why there's a `but void is` after it."),
            ],
        },

        { kind: 'find', entries: ['the-input'] },

        // ── Beat 3: what you type is a text (Will it run?) ──────────────────────────────────
        {
            kind: 'say', lines: [
                grace('What we *really* need to know is how far away the farmer is.'),
                hopper('And how many bites I can *have!*'),
                grace("We need ten steps to get back to the hedge. After that, there's time for one bite for every step."),
                hopper('So it\'s the steps, minus ten!'),
            ],
        },
        {
            kind: 'write', who: 'hopper',
            code: `${QUESTION}\nDefine steps as read a line from the input but void is "0".\nState steps - 10.`,
        },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [grace("It looks like it should! But Cufet won't take ten away from a text.")],
                [hopper("It won't take ten away from a *text!*")],
            ],
            after: [
                grace('What you type is always a text, even when it looks like a number. `converted to number` makes a number out of it.'),
            ],
        },

        // ── Beat 4: converted to number ─────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${CONVERTED}\nState steps.` },
        {
            kind: 'say', lines: [
                grace('If you type `25`, then `answer` is a text, and `steps` is the number 25.'),
                hopper('What if our friend types `lots`?'),
            ],
        },
        {
            kind: 'predict',
            typed: ['lots'],
            options: ['`0`', '`lots`', '`4`'],
            correct: 0,
            reactions: [
                [hopper("`lots` isn't a number!")],
                [grace("That's `answer`. But `lots` isn't a number, so `steps` can't be `lots`.")],
                [grace('It does have four letters! But nothing here counts them.')],
            ],
            after: [
                grace("A text that isn't a number converts to `void`, and then we use 0."),
                hopper("*Zero* steps? That's right *behind* us!"),
                grace("If we don't know where the farmer is, that's the safest thing to think."),
            ],
        },

        { kind: 'find', entries: ['converted-to-number'] },

        // ── Beat 5: how many bites (Make) ───────────────────────────────────────────────────
        // ★ The rabbits need it: it is how they know whether to eat or run.
        {
            kind: 'say', lines: [
                grace("Your turn, friend. Ask how far away the farmer is, and tell us how many bites we've got."),
                hopper('And if we haven\'t got any, tell us to *run!*'),
            ],
        },
        {
            kind: 'exercise',
            start: '',
            task: "Ask how many steps away the farmer is. If it's more than 10, say how many bites there's time for: one for every step after the tenth. If it isn't, say `Run!`. If the answer isn't a number, or there's no answer, say `Run!` then, too.",
            goalSays: 'Make it say, when you answer 25:',
            goal: ['15 bites!'],
            tries: ['25', '12', '10', '4', 'lots', null],
            done: a => asked(a) && saysWhatFor(a) && a.typed!.length === 1 && countsBoth(a) && /[a-z]/.test(reply(to(a, '25'))) && runs(a, '10') && runs(a, '4') && runs(a, 'lots') && runs(a, null),
            hints: [
                [grace('Ask the question, read the answer, and convert it to a number, the way I did. Then all it needs is an `If`.')],
                [hopper('`If steps is greater than 10, state "{steps - 10} bites!".` And then an `Otherwise`, for running!')],
                [grace('Here it is. Type it yourself, and then try it with different answers:',
                    `${CONVERTED}\nIf steps is greater than 10, state "{steps - 10} bites!".\nOtherwise, state "Run!".`)],
            ],
            reactions: [
                // Reading the answer
                {
                    case: 'the answer might be void',
                    when: a => refusedSaying(a, 'convert a voidable text to number')
                        || (refusedSaying(a, 'might be void') && !/\bconverted\s+to\s+(?:a\s+)?number\s*\./i.test(withoutTexts(a.code))),
                    lines: [grace("There might be no answer, and then it's `void`. Say what to use in its place: `read a line from the input but void is \"\"`.")],
                },
                {
                    case: 'the number might be void',
                    when: a => refusedSaying(a, 'might be void'),
                    lines: [grace("Not every answer is a number, so what you convert might be `void`. Say what to use then: `converted to number but void is 0`.")],
                },
                {
                    case: 'a number in place of the answer',
                    when: a => refusedSaying(a, 'the default value is a number, but the voidable holds text'),
                    lines: [grace('What you read is a text, so what you use in its place has to be a text, too: `but void is "0"`, in quote marks.')],
                },
                {
                    case: 'a text in place of the number',
                    when: a => refusedSaying(a, 'the default value is a text, but the voidable holds number'),
                    lines: [grace("Once it's converted, it's a number, so what you use in its place has to be a number, too: `but void is 0`, with no quote marks.")],
                },
                {
                    case: 'ten taken from a text',
                    when: a => refusedSaying(a, 'arithmetic requires numbers') || refusedSaying(a, 'is declared as number, but the value is a text'),
                    lines: [grace("What you type is a text, even when it's `25`. Make a number out of it first, with `converted to number`.")],
                },
                {
                    case: 'a text compared with ten',
                    when: a => refusedSaying(a, 'ordering works on numbers'),
                    lines: [grace("That's asking if a text is more than 10. Make a number out of it first, with `converted to number`.")],
                },
                {
                    case: "asking after a void that's gone",
                    when: a => refusedSaying(a, 'compare a text to a void') || refusedSaying(a, 'compare a number to a void'),
                    lines: [grace("It can't be `void` any more: your `but void is` has already put something in its place. So there's nothing to ask.")],
                },
                {
                    case: 'the input converted',
                    when: a => refusedSaying(a, 'convert a readable stream of text to number'),
                    lines: [grace("That converts the input itself, before anything's been read from it. Read the line and give it a name, and then convert that.")],
                },
                {
                    case: 'read and converted in one line',
                    when: a => refusedSaying(a, "but found the word 'but'") && slipThere(a, /\bread\b.*\bconverted\b/i),
                    lines: [grace("That's a lot for one line. Read the answer on one, and convert it on the next.")],
                },
                {
                    case: 'one variable for both',
                    when: a => refusedSaying(a, 'it can only ever hold text'),
                    lines: [grace('A variable that holds a text always will. Give the number a name of its own.')],
                },
                {
                    case: 'another way to ask',
                    when: a => slipThere(a, /\b(?:input|prompt|gets|scanf|readline|cin)\s*\(|^\s*(?:Ask|Prompt|Input|Get|Wait)\b|\bask\b/i),
                    lines: [hopper("Asking takes two lines! `State` says the question, and then `read a line from the input` waits for the answer.")],
                },
                {
                    case: 'Read as an instruction of its own',
                    when: a => refusedSaying(a, "'Read' isn't a word Cufet knows to start a line with"),
                    lines: [grace('Reading gives you a line, so say what to keep it in: `Define answer as read a line from the input but void is "".`')],
                },
                {
                    case: 'read from somewhere else',
                    when: a => slipThere(a, /\bread\b.*\bfrom\s+(?!the\s+input\b|input\b)/i),
                    lines: [hopper("It's called `the input`! `read a line from the input`.")],
                },
                {
                    case: 'read with some words missing',
                    when: a => slipThere(a, /\bread\b(?!\s+(?:a\s+line|all|all\s+lines)\s+from\s+(?:the\s+)?input\b)/i),
                    lines: [grace('The words are `read a line from the input`.')],
                },
                {
                    case: 'another way to convert',
                    when: a => slipThere(a, /\b(?:int|float|number|parseint|str)\s*\(|\bas\s+(?:a\s+)?number\b|\bto\s+a\s+number\b|\bconvert\b|\bconverted\s+(?:in)?to\s+(?!number\b)/i),
                    lines: [grace('To make a number out of `answer`, say `answer converted to number`.')],
                },
                {
                    case: 'a variable called input',
                    when: a => slipThere(a, /^\s*Define\s+(?:the\s+)?(?:text\s+|number\s+)?input\s+as\b/i),
                    lines: [grace("`input` already means what you type. Call it something else, like `answer`.")],
                },
                // Not asked, or not read
                {
                    case: 'the input itself',
                    when: a => a.outcome === 'ran' && a.output.includes('<readable stream'),
                    lines: [grace("That's the input itself, before anything's been read from it. `read a line from the input` gives you what was typed.")],
                },
                {
                    case: 'it never asked',
                    when: a => a.outcome === 'ran' && !asked(a),
                    lines: [hopper("It never waited for an *answer!*"), grace('After the question, it needs a `read a line from the input`.')],
                },
                {
                    case: 'asked more than once',
                    when: a => asked(a) && a.typed!.length > 1,
                    lines: [grace('It wants another answer after the first. Read one line, once, give it a name, and use the name.')],
                },
                {
                    case: 'no question',
                    when: a => asked(a) && !saysWhatFor(a) && countsBoth(a),
                    lines: [hopper("It's waiting, and it didn't say what *for!*"), grace('Put a `State` before it, with the question.')],
                },
                // What it said
                {
                    case: 'the answer said back',
                    when: a => asked(a) && a.typed![0] !== null && reply(a) === words(a.typed![0]!) && !/\bconverted\b/i.test(withoutTexts(a.code)),
                    lines: [grace("It read your answer. Now make a number out of it, and work out the bites.")],
                },
                {
                    case: 'the taking away said out loud',
                    when: a => asked(a) && /\w - ?10\b/.test(to(a, '25')?.output ?? ''),
                    lines: [grace("It says the taking away out loud, and doesn't do it. Put all of it in the curly brackets: `{steps - 10}`.")],
                },
                {
                    case: 'all the steps for bites',
                    when: a => bites(to(a, '25')) === 25,
                    lines: [grace("Twenty-five bites, and the farmer's here before we're at the hedge! Take the ten steps off first: `steps - 10`.")],
                },
                {
                    case: 'the bites typed in',
                    when: a => counts(a, 25) && bites(to(a, '12')) === 15,
                    lines: [grace("That's right for 25, but it says the same for 12. Work it out from the answer, in curly brackets: `{steps - 10}`.")],
                },
                {
                    case: 'eat or run the wrong way round',
                    when: a => saysRun(to(a, '25')) && bites(to(a, '25')) === null && bites(to(a, '4')) !== null,
                    lines: [hopper("It's the wrong way round! We run when the farmer's *close!*")],
                },
                {
                    case: 'bites and running',
                    when: a => saysRun(to(a, '25')) && bites(to(a, '25')) === 15,
                    lines: [hopper("Fifteen bites, and *run?* Which one?!"), grace('It should only say one of them. Put `Otherwise` in front of the second.')],
                },
                {
                    case: 'run, whatever the answer',
                    when: a => saysRun(to(a, '25')),
                    lines: [hopper("But the farmer's twenty-five steps away! I can have *fifteen bites!*")],
                },
                {
                    case: 'run too soon',
                    when: a => counts(a, 25) && saysRun(to(a, '12')),
                    lines: [hopper("If you say 12, it tells us to run! That's *two bites!*"), grace('We run when it isn\'t more than 10.')],
                },
                {
                    case: 'bites below nothing',
                    when: a => countsBoth(a) && (bites(to(a, '4')) ?? 0) < 0,
                    lines: [grace("If you answer 4, it says there's time for minus six bites. When it isn't more than 10, it should say `Run!`.")],
                },
                {
                    case: 'close, and nothing said',
                    when: a => countsBoth(a) && reply(to(a, '4')) === '',
                    lines: [grace("If you answer 4, it doesn't say a thing. Add an `Otherwise`, and tell us to run.")],
                },
                {
                    case: 'close, and still eating',
                    when: a => countsBoth(a) && !runs(a, '4'),
                    lines: [grace("If you answer 4, it doesn't tell us to run. The farmer's nearly here!")],
                },
                {
                    case: 'no telling, and still eating',
                    when: a => countsBoth(a) && runs(a, '4') && (!runs(a, 'lots') || !runs(a, null)),
                    lines: [grace("If you answer `lots`, or don't answer, we don't know where the farmer is, and it doesn't tell us to run. What do you use in place of `void`? 0 would do it.")],
                },
                {
                    case: 'ten steps, and still eating',
                    when: a => countsBoth(a) && !runs(a, '10'),
                    lines: [grace("If you answer 10, we need every one of those steps to get back to the hedge. It should tell us to run then, too.")],
                },
                {
                    case: 'a bite count, and nothing else',
                    when: a => countsBoth(a) && !/[a-z]/.test(reply(to(a, '25'))),
                    lines: [hopper('Fifteen *what?* Say it\'s *bites!*')],
                },
                {
                    case: 'answered, and nothing said',
                    when: a => asked(a) && reply(to(a, '25')) === '',
                    lines: [hopper("I'm *waiting!* How many bites have I got?")],
                },
            ],
            success: [
                hopper('It even knows about `lots`!'),
                grace("Then this time it's real. Have a good look around, friend."),
            ],
        },

        // For real: what they do goes by what the player says.
        { kind: 'player-run', nudge: [hopper('How far away is the *farmer?*')] },
        {
            kind: 'either',
            when: last => bites(last) !== null && !saysRun(last),
            then: [
                { kind: 'feast' },
                {
                    kind: 'say', lines: [
                        hopper('How far away is the farmer *now?*'),
                        grace("I don't know. It only asked once."),
                        hopper('...'),
                        grace('*Run!*'),
                    ],
                },
            ],
            otherwise: [
                {
                    kind: 'say', lines: [
                        hopper("But I haven't had a single *bite!*"),
                        grace('*Hopper!*'),
                    ],
                },
            ],
        },
        { kind: 'leave', who: 'grace' },
        { kind: 'leave', who: 'hopper' },
        { kind: 'map' },
    ],
};
