// Reading input: a place in the garden, at dusk, among the lettuces. The words are
// tutorial/garden-12-input-draft.md's; change them there first, then here.
//
// ★ It is reached from Files, and leans on nothing of Files': only on the nine lessons, and most on
// lesson 9's `void` and `but void is`. The player may not have been to Text.
//
// ★ Nothing here is asked that the player can't answer. The first version had them watch for a farmer
// who isn't on the page, and count steps nobody could see; a player found it very confusing. Six
// lettuces are in plain sight, and only the player knows how many they'd like.
//
// ★ The program is how the rabbits ask. After the exercise it is run once more, for real, and the
// rabbits eat what the player's answer leaves them.
//
// ★ The page runs the player's program again with answers of its own (`tries`), since a program that
// is right for 2 can be wrong for 7, for `lots`, and for no answer at all.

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
/** What it said once it was answered. */
const reply = (a: Attempt | undefined) => (a?.printed ?? []).slice(1).join(' ');
const numbers = (a: Attempt | undefined) => (reply(a).match(/-?\d+(?:\.\d+)?/g) ?? []).map(Number);
const lastNumber = (a: Attempt | undefined) => numbers(a).at(-1) ?? null;
/** It says there are only six. */
const onlySix = (a: Attempt | undefined) => /\bonly\s+(?:6|six)\b/i.test(reply(a));
/** What it said when the page answered `answer`. */
const to = (a: Attempt, answer: string | null) => a.tries?.find(t => t.typed?.[0] === answer);
/** It says that many are left, to that answer. */
const leaves = (a: Attempt, answer: string | null, left: number) => { const t = to(a, answer); return numbers(t).includes(left) && !onlySix(t); };
const counts = (a: Attempt) => leaves(a, '2', 4) && leaves(a, '5', 1);
/** For more than six it says there are only six, and nothing about how many that leaves. */
const stopsAtSix = (a: Attempt, wanted = 7) => { const t = to(a, String(wanted)); return onlySix(t) && numbers(t).every(n => n === 6 || n === wanted); };
/** It said something before it stopped to read. */
const saysWhatFor = (a: Attempt) => (a.printed?.[0] ?? '').trim() !== '';

/** How many heads the player's answer leaves for the rabbits, of the six there are. */
const share = (a: Attempt) => onlySix(a) ? 0 : Math.max(0, Math.min(6, Math.floor(lastNumber(a) ?? 0)));

const QUESTION = 'State "How many lettuces would you like?".';
const CONVERTED = `${QUESTION}\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.`;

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
                hopper("*Lettuce!* There's six! That's *three* each!"),
                grace('What about our friend?'),
                hopper('...*Two* each.'),
                grace("They might not want two. Let's ask."),
                hopper("How? They're all the way out *there!*"),
                grace('With a program. It can ask, and then wait for the answer.'),
            ],
        },

        // ── Beat 1: it stops, and waits for you ─────────────────────────────────────────────
        {
            kind: 'write', who: 'grace',
            code: 'State "Do you like lettuce, friend?".\nDefine answer as read a line from the input but void is "nothing".\nState "You said {answer}!".',
        },
        {
            kind: 'say', lines: [
                grace('**The input** is what you type while a program is running. When the program gets to `read a line from the input`, it stops, and a box opens for you to type in.'),
            ],
        },
        { kind: 'player-run', nudge: [hopper('Press Run, and tell us!')] },
        {
            kind: 'say', lines: [
                hopper('It *asked* you!'),
                grace("And it didn't go on until you were ready."),
            ],
        },

        // ── Beat 2: no answer ───────────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                grace("You don't have to answer. That's what the `No answer` button is for."),
                hopper('What does it say *then?*'),
            ],
        },
        {
            kind: 'predict',
            question: 'What will it say, if you press No answer?',
            typed: [null],
            options: ['`You said nothing!`', '`You said void!`', '`You said !`'],
            correct: 0,
            reactions: [
                [hopper('But it still said *something!*')],
                [grace("You're close! No answer is `void`. But `but void is` says what to use in its place.")],
                [grace("That's what it says if you press Answer with nothing in the box: an empty line. No answer is no line at all.")],
            ],
            after: [
                grace("With no answer, there's no line to read, so you get `void`. That's why there's a `but void is` after it."),
            ],
        },

        { kind: 'find', entries: ['the-input'] },

        // ── Beat 3: what you type is a text (Will it run?) ──────────────────────────────────
        { kind: 'say', lines: [hopper("Now ask how *many!* There's six, so what our friend doesn't want is for *us!*")] },
        {
            kind: 'write', who: 'hopper',
            code: `${QUESTION}\nDefine wanted as read a line from the input but void is "0".\nState 6 - wanted.`,
        },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [grace("It looks like it should! But Cufet won't take a text away from six.")],
                [hopper("It won't take a *text* away from six!")],
            ],
            after: [
                grace('What you type is always a text, even when it looks like a number. `converted to number` makes a number out of it.'),
            ],
        },

        // ── Beat 4: converted to number ─────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${CONVERTED}\nState "You'd like {wanted}.".` },
        {
            kind: 'say', lines: [
                grace('If you answer `2`, then `answer` is a text, and `wanted` is the number 2.'),
                hopper('What if our friend says `lots`?'),
            ],
        },
        {
            kind: 'predict',
            question: 'What will it say, if you answer `lots`?',
            typed: ['lots'],
            options: ["`You'd like 0.`", "`You'd like lots.`", "`You'd like 4.`"],
            correct: 0,
            reactions: [
                [hopper("*None?!* Then I hope they say `lots`!")],
                [grace("That's `answer`. But `lots` isn't a number, so `wanted` can't be `lots`.")],
                [grace('It does have four letters! But nothing here counts them.')],
            ],
            after: [
                grace("A text that isn't a number converts to `void`, and `but void is 0` makes that 0."),
            ],
        },

        { kind: 'find', entries: ['converted-to-number'] },

        // ── Beat 5: how many are left (Make) ────────────────────────────────────────────────
        // ★ The rabbits need it: it is how they know how many they can eat.
        // ★ The asking and converting are already there (the user, 2026-12-27: it was too much to type). What
        // is left is the part that is the player's to work out.
        { kind: 'write', who: 'grace', code: CONVERTED },
        {
            kind: 'say', lines: [
                grace("Your turn, friend. This asks how many you'd like. Now have it tell us how many that leaves."),
                hopper('What if they want *seven?*'),
                grace('Then it should say there are only six.'),
            ],
        },
        {
            kind: 'exercise',
            task: "Finish the program, so that it says how many of the 6 lettuces the answer leaves for the rabbits. If the answer is more than 6, it should say `There are only 6!` instead.",
            goalSays: 'Make it say, when you answer 2:',
            goal: ['4 left for the rabbits!'],
            tries: ['2', '5', '6', '7', '10', 'lots', null],
            done: a => asked(a) && saysWhatFor(a) && a.typed!.length === 1 && counts(a) && /[a-z]/i.test(reply(to(a, '2'))) && leaves(a, '6', 0) && stopsAtSix(a) && stopsAtSix(a, 10) && leaves(a, 'lots', 6) && leaves(a, null, 6),
            hints: [
                [grace("`wanted` is how many you'd like. Take that away from 6, and it's how many are left. But when you'd like more than 6, it says something else, so it needs an `If`.")],
                [hopper('`If wanted is greater than 6, state "There are only 6!".` And then an `Otherwise`, with `6 - wanted` in curly brackets!')],
                [grace('Here it is. Type it yourself, and then try it with different answers:',
                    `${CONVERTED}\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".`)],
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
                    case: 'the answer in place of the number',
                    when: a => /^\s*Define\s+wanted\s+as\b.*\bconverted\s+to\s+number\b/im.test(a.code) && slipThere(a, /\banswer\b/i, true)
                        && ['arithmetic requires numbers', 'ordering works on numbers', 'compare a text to a number'].some(words => a.output.includes(words)),
                    lines: [grace("`answer` is the text you typed. The number is `wanted`, so use that one.")],
                },
                {
                    case: 'a sum with a text',
                    when: a => refusedSaying(a, 'arithmetic requires numbers') || refusedSaying(a, 'is declared as number, but the value is a text'),
                    lines: [grace("What you type is a text, even when it's `2`. Make a number out of it first, with `converted to number`.")],
                },
                {
                    case: 'a text compared with six',
                    when: a => refusedSaying(a, 'ordering works on numbers'),
                    lines: [grace("That's asking if a text is more than 6. Make a number out of it first, with `converted to number`.")],
                },
                {
                    case: "asking after a void that's gone",
                    when: a => refusedSaying(a, 'compare a text to a void') || refusedSaying(a, 'compare a number to a void'),
                    lines: [grace("It can't be `void` anymore: your `but void is` has already put something in its place. So there's nothing to ask.")],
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
                    case: 'minus in words',
                    when: a => slipThere(a, /\b(?:minus|less|take\s+away|subtract)\s+wanted\b/i, true),
                    lines: [grace('To take one number from another, use `-`: `6 - wanted`.')],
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
                    lines: [grace('`converted to number` makes a number out of a text, like `answer converted to number`.')],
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
                    when: a => asked(a) && !saysWhatFor(a) && counts(a),
                    lines: [hopper("It's waiting, and it didn't say what *for!*"), grace('Put a `State` before it, with the question.')],
                },
                // What it said
                {
                    case: 'the answer said back',
                    when: a => asked(a) && a.typed![0] !== null && words(reply(a)) === words(a.typed![0]!) && !/\bconverted\b/i.test(withoutTexts(a.code)),
                    lines: [grace('It read your answer. Now make a number out of it, and work out how many are left.')],
                },
                {
                    case: 'answered, and nothing said',
                    when: a => asked(a) && reply(to(a, '2')).trim() === '',
                    lines: [hopper('So how many are *left?* It never said!')],
                },
                {
                    case: 'the taking away said out loud',
                    when: a => asked(a) && /\w - \w/.test(reply(to(a, '2'))),
                    lines: [grace("It says the taking away out loud, and doesn't do it. Put all of it in the curly brackets: `{6 - wanted}`.")],
                },
                {
                    case: 'taken away the wrong way around',
                    when: a => lastNumber(to(a, '2')) === -4,
                    lines: [grace("If you answer 2, it says minus four! There are 6, and it's what you want that comes off: `6 - wanted`.")],
                },
                {
                    case: 'only six, the wrong way around',
                    when: a => onlySix(to(a, '2')) && !onlySix(to(a, '7')),
                    lines: [hopper("It's the wrong way around! It should only say that if you want *more* than six!")],
                },
                {
                    case: 'only six, whatever the answer',
                    when: a => onlySix(to(a, '2')) && lastNumber(to(a, '2')) === 6,
                    lines: [hopper("If you answer 2, it says there are only six! There's *plenty!*"), grace("It should only say that when the answer's more than 6.")],
                },
                {
                    case: 'how many you want, not how many are left',
                    when: a => lastNumber(to(a, '2')) === 2,
                    lines: [grace("That's how many you want. We need to know how many are left: `6 - wanted`.")],
                },
                {
                    case: 'how many are left typed in',
                    when: a => leaves(a, '2', 4) && lastNumber(to(a, '5')) === 4,
                    lines: [grace("That's right for 2, but it says the same for 5. Work it out from the answer, in curly brackets: `{6 - wanted}`.")],
                },
                {
                    case: 'both said for seven',
                    when: a => counts(a) && onlySix(to(a, '7')) && !stopsAtSix(a),
                    lines: [grace("If you answer 7, it says there are only 6, and then it takes the 7 away all the same. Put `Otherwise` in front of the second.")],
                },
                {
                    case: 'fewer than none left',
                    when: a => counts(a) && lastNumber(to(a, '7')) === -1,
                    lines: [hopper("If you answer 7, it says there's *minus one* left!"), grace("When the answer's more than 6, it should say `There are only 6!`.")],
                },
                {
                    case: 'seven, and nothing said',
                    when: a => counts(a) && reply(to(a, '7')).trim() === '',
                    lines: [grace("If you answer 7, it doesn't say a thing. That's when it should say `There are only 6!`.")],
                },
                {
                    case: 'seven, and something else said',
                    when: a => counts(a) && !stopsAtSix(a),
                    lines: [grace("If you answer 7, it doesn't say there are only 6. That's what we need to know!")],
                },
                {
                    case: 'only seven is too many',
                    when: a => counts(a) && !stopsAtSix(a, 10),
                    lines: [grace("That's right for 7, but if you answer 10, it doesn't say there are only 6. Ask if it's *greater than* 6.")],
                },
                {
                    case: 'six is not too many',
                    when: a => counts(a) && onlySix(to(a, '6')),
                    lines: [grace("You could have all 6, and it would leave 0. It should only say there are only 6 when the answer's *more* than 6.")],
                },
                {
                    case: 'nothing said for six',
                    when: a => counts(a) && !leaves(a, '6', 0),
                    lines: [grace("If you answer 6, that leaves 0 for us, and it doesn't say so.")],
                },
                {
                    case: 'no answer, and still some wanted',
                    when: a => counts(a) && (!leaves(a, 'lots', 6) || !leaves(a, null, 6)),
                    lines: [grace("If you answer `lots`, or don't answer, that counts as 0, so it leaves all 6. What do you use in place of `void`?")],
                },
                {
                    case: 'right for two, and not for five',
                    when: a => asked(a) && leaves(a, '2', 4) && !leaves(a, '5', 1),
                    lines: [grace("That's right for 2, but if you answer 5, it doesn't say that leaves 1. Work it out from the answer: `{6 - wanted}`.")],
                },
                {
                    case: 'the wrong number left',
                    when: a => asked(a) && !leaves(a, '2', 4),
                    lines: [grace("If you answer 2, that leaves 4 for us, and it doesn't say so. There are 6, and what you want comes off.")],
                },
                {
                    case: 'how many, and not of what',
                    when: a => counts(a) && !/[a-z]/i.test(reply(to(a, '2'))),
                    lines: [hopper("Four *what?* Say they're *left!*")],
                },
            ],
            success: [
                hopper('It *works!*'),
                grace("That was only to try it out. This time, it's really us asking, friend."),
            ],
        },

        // For real: they eat what the player's answer leaves them.
        { kind: 'player-run', nudge: [hopper('Press Run! How many do you *want?*')] },
        {
            kind: 'either',
            when: last => share(last) === 0,
            then: [
                {
                    kind: 'say', lines: [
                        hopper('They want *all* of them?!'),
                        grace("That's what happens when you ask, Hopper."),
                        hopper("...Next time, let's not *ask.*"),
                    ],
                },
            ],
            otherwise: [
                {
                    kind: 'either',
                    when: last => share(last) === 6,
                    then: [
                        { kind: 'feast', heads: () => 5 },
                        {
                            kind: 'say', lines: [
                                grace("There's still one left, Hopper."),
                                hopper("It's for our friend. In case they change their *mind.*"),
                            ],
                        },
                    ],
                    otherwise: [
                        { kind: 'feast', heads: share },
                        {
                            kind: 'say', lines: [
                                hopper("There's still some *there!*"),
                                grace("That's our friend's."),
                                hopper('...Can we ask them *again?*'),
                            ],
                        },
                    ],
                },
            ],
        },
        { kind: 'leave', who: 'grace' },
        { kind: 'leave', who: 'hopper' },
        { kind: 'map' },
    ],
};
