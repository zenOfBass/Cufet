// Files: a place in the garden, at dusk. The words are tutorial/garden-11-files-draft.md's; change them
// there first, then here.
//
// ★ Reached from Failure, so it leans on `Try to:` and `In case of failure:`, and on nothing Failure's
// story said. The rest is lessons 3 to 7: variables, `If`, and a series. `the number of` is new here.
//
// ★ The exercise goes over three Runs, one a morning, of the player's own program (`overRuns`). What it
// says has to change though nobody changed it, and only a file can do that. So a program that forgets,
// or that starts the file over, is not told so on the first morning: the second morning shows it.

import { inCaseOfFailure, lineNamed, outputLines, sameWords, withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
/** Cufet refused it over a missing period: that is what to say, whatever else is in the program. */
const wantsAPeriod = (a: Attempt) => a.output.includes('this line needs a period at the end');
/**
 * Refused, with `slip` in the line Cufet's message names. Not just anywhere: the user forgot a period, and
 * was told about something in another line.
 */
const slipThere = (a: Attempt, slip: RegExp, keepTexts = false) => {
    if (a.outcome !== 'refused' || wantsAPeriod(a)) return false;
    const line = a.code.split('\n')[Number(/\bline (\d+)/i.exec(a.output)?.[1]) - 1] ?? '';
    return slip.test(keepTexts ? line : withoutTexts(line));
};
const saidLines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];
/** What it printed, as one line, words only. */
const said = (a: Attempt) => saidLines(a).map(words).join(' / ');

const IN_CASE = 'Done.\nIn case of failure:\n    State the message of the failure.\nDone.';
/** Read, and nothing done with it yet. The player's part is the rest: adding a line above it, and what it says. */
const STARTED = `Try to:\n    Define mornings as read all lines from the file "mornings.txt".\n${IN_CASE}`;
const FORGETS = 'Define days as 0.\nThe days becomes days + 1.\nState "Day {days}.".';
const GOAL = ['Day 3.', "They're ripe!"];

const texts = (code: string) => code.match(/"(?:\\.|[^"\\\n])*"/g) ?? [];
/** Which morning this is. */
const morning = (a: Attempt) => a.run ?? 1;
/** The days it said, in order. */
const days = (a: Attempt) => (said(a).match(/\d+/g) ?? []).map(Number);
/** It says they are ripe. "They're not ripe yet." doesn't. */
const saysRipe = (a: Attempt) => saidLines(a).some(line => /\bripe\b/i.test(line) && !/\b(?:not|no|yet|until|when)\b|n['’]t\b/i.test(line));
/** It said which morning this is, and more than the number. */
const rightDay = (a: Attempt) => a.outcome === 'ran' && /[a-z]/.test(said(a)) && days(a)[0] === morning(a);
/** The last day it said is this one, whatever it said before it. */
const rightLast = (a: Attempt) => a.outcome === 'ran' && days(a).at(-1) === morning(a);
/** More is opened with a colon than is closed. */
const doneMissing = (code: string) => (code.match(/:[ \t]*$/gm) ?? []).length > (code.match(/^\s*Done\b/gim) ?? []).length;
const appends = (code: string) => /\bAppend\b/i.test(withoutTexts(code));
const writes = (code: string) => /\bWrite\b/i.test(withoutTexts(code));
const reads = (code: string) => /\bread\s+(?:all|a\s+line)\b/i.test(code);
/** The day comes out of a file: it leaves something there, and reads what is there. */
const usesAFile = (code: string) => (appends(code) || writes(code)) && reads(code);
const asks = (code: string) => /\b(?:If|when|Judge)\b/i.test(withoutTexts(code));
/** A day is typed into a text it always says: `State "Day 2.".`. One that only an `If` says is worked out. */
const typedDay = (code: string) => [...code
    .replace(/^([ \t]*)(?:If|Otherwise|When|Judge|In case)\b[^\n]*:[ \t]*\n[\s\S]*?^\1Done\./gim, '')
    .matchAll(/^[ \t]*state\s+(?:"((?:\\.|[^"\\\n])*)"|(\d+))\s*\./gim)]
    .some(m => m[2] !== undefined || /\d/.test(m[1]!.replace(/\{[^}]*\}/g, '')));
/** The third morning, said as it should be, by a program that worked it out. */
const thirdMorning = (a: Attempt) => morning(a) === 3 && usesAFile(a.code) && asks(a.code) && !typedDay(a.code);

export const files: Lesson = {
    place: 'files',
    title: 'Files',
    steps: [
        // In the garden, at dusk.
        { kind: 'ground', scene: 'garden' },
        { kind: 'strawberries', are: 'green' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                hopper('*Strawberries!* ...They\'re green.'),
                grace("They'll be ripe on the third day. Good little rabbits never eat them green."),
                hopper('Is it the third day?'),
                grace("It's the first."),
                hopper('...Is it *now?*'),
                grace("I'll write a program to count for us. We'll run it once every morning, and it'll say which day it is."),
            ],
        },

        // ── Beat 1: a program forgets ───────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: FORGETS },
        { kind: 'player-run', nudge: [hopper('Good morning! Press Run!')] },
        {
            kind: 'say', lines: [
                grace("Day 1. That's right."),
                grace("Now pretend it's tomorrow, friend. We press Run again. What will it say?"),
            ],
        },
        {
            kind: 'predict',
            options: ['`Day 1.`', '`Day 2.`', '`Day 0.`'],
            correct: 0,
            reactions: [
                [hopper("*Still* day one?! It was day one *yesterday!*")],
                [grace("It would have to remember that it ran before, and it doesn't.")],
                [grace('It starts at 0, but the next line adds 1 before anything is said.')],
            ],
            after: [
                grace('A variable only lasts as long as its program. The next time it runs, `days` starts all over, at 0.'),
                hopper("Then we'll *never* get to the third day!"),
                grace('Not unless we write it down somewhere that lasts.'),
            ],
        },

        // ── Beat 2: a file stays ────────────────────────────────────────────────────────────
        {
            kind: 'write', who: 'grace',
            code: `Try to:\n    Write "one morning" to the file "mornings.txt".\n${IN_CASE}`,
        },
        {
            kind: 'say', lines: [
                grace("A **file** is kept by the computer, not by the program. This one's called `mornings.txt`."),
                grace("Things can go wrong with a file, so it goes in a `Try`."),
            ],
        },
        { kind: 'player-run', nudge: [hopper("Let's see it! Press Run!")] },
        {
            kind: 'say', lines: [
                hopper("It didn't say anything."),
                grace("We didn't ask it to. It wrote in the file. Now that program's over, and here's another one."),
            ],
        },
        {
            kind: 'write', who: 'grace',
            code: `Try to:\n    State read all from the file "mornings.txt".\n${IN_CASE}`,
        },
        { kind: 'say', lines: [grace('What will this one say?')] },
        {
            kind: 'predict',
            options: ['`one morning`', "`the file 'mornings.txt' was not found`", '`mornings.txt`'],
            correct: 0,
            reactions: [
                [hopper('It was still *there!*')],
                [grace("That's what it says when there's no such file. But the first program made one, and it's still there.")],
                [grace("That's only what the file is called. `read all from the file` gives you what's written in it.")],
            ],
            after: [
                grace('The program was over, and the file stayed.'),
            ],
        },

        { kind: 'find', entries: ['file', 'read-a-file'] },

        // ── Beat 3: Write starts it over ────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper("So tomorrow I'll write down another one!")] },
        {
            kind: 'write', who: 'hopper',
            code: `Try to:\n    Write "another morning" to the file "mornings.txt".\n    State read all from the file "mornings.txt".\n${IN_CASE}`,
        },
        { kind: 'say', lines: [hopper("What's in there now?")] },
        {
            kind: 'predict',
            options: ['`another morning`', '`one morning`, then `another morning`', '`one morning`'],
            correct: 0,
            reactions: [
                [hopper('Hey! Where did the first one *go?*')],
                [grace("You'd think so! But `Write` starts the file over, so the first one is gone.")],
                [grace("That's what was in there before. But `Write` starts the file over, so it's gone.")],
            ],
            after: [
                grace("To keep what's there, and add to the end of it, the word is `Append`."),
            ],
        },

        // ── Beat 4: Append, and a line for each ─────────────────────────────────────────────
        {
            kind: 'write', who: 'grace',
            code: `Try to:\n    Write "one morning\\n" to the file "mornings.txt".\n    Append "another morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State the number of mornings.\n${IN_CASE}`,
        },
        {
            kind: 'say', lines: [
                grace('`\\n` ends the line, so the next thing we add gets a line of its own.'),
                grace("`read all lines` gives you a series, with one text for every line. And `the number of` counts what's in a series."),
                hopper('So what will it say?'),
            ],
        },
        {
            kind: 'predict',
            options: ['`2`', '`1`', '`another morning`'],
            correct: 0,
            reactions: [
                [hopper("Two mornings! That's *nearly* three!")],
                [grace('`Write` puts one line in the file, and `Append` adds another after it. So there are two.')],
                [grace("That's the last line in the file. But `the number of` counts the lines, and there are two.")],
            ],
            after: [],
        },

        { kind: 'find', entries: ['write-and-append', 'new-line'] },

        // ── Beat 5: every morning (Make) ────────────────────────────────────────────────────
        // ★ The rabbits need it: what the program says is when they can eat.
        // ★ Grace has written the part that is only typing (the user, 2026-12-27: it was too much to type).
        // Run as it is, it finds no file: the adding has to go above the reading.
        { kind: 'write', who: 'grace', code: STARTED },
        {
            kind: 'say', lines: [
                grace("Now for the real one, friend. I've started it, and you finish it. I've thrown Hopper's file away, so this is the first morning. `Append` makes a new one if there isn't any."),
                grace("Press Run once every morning. It should know which day it is by itself. If it gets one wrong, I'll throw the file away again, and we'll go back to the first day."),
                hopper('And on the third day, we *eat!*'),
            ],
        },
        {
            kind: 'exercise',
            overRuns: ['the first morning', 'the second morning', 'the third morning'],
            task: 'Finish the program. Every Run is another morning, and it should say which day it is, like `Day 1.` on the first. On the third, it should say that the strawberries are ripe, too.',
            goal: GOAL,
            done: a => sameWords(a, GOAL) && thirdMorning(a),
            hints: [
                [grace("It reads the file, but nothing adds to it yet. Every morning, add one line. Then count the lines, and that's which day it is.")],
                [hopper('`Append "morning\\n" to the file "mornings.txt".` adds a line! That goes *above* the reading! And below it, say `the number of mornings`.')],
                [grace('Here it is. Type it yourself, and then run it three times:',
                    `Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They're ripe!".\n${IN_CASE}`)],
            ],
            reactions: [
                // Right so far, or not yet shown to be wrong
                {
                    case: 'the third day, in other words',
                    when: a => !sameWords(a, GOAL) && thirdMorning(a) && saysRipe(a) && rightDay(a),
                    lines: [hopper("It said *ripe!* It said it!")],
                    done: true,
                },
                {
                    case: 'the first morning, with no If',
                    when: a => morning(a) === 1 && rightDay(a) && !saysRipe(a) && !asks(a.code),
                    lines: [
                        hopper('Day 1! And how will I know when they\'re *ripe?*'),
                        grace("Good question. Have it say so on the third day. And when it's tomorrow morning, press Run again."),
                    ],
                    carriesOn: true,
                },
                {
                    case: 'the first morning',
                    when: a => morning(a) === 1 && rightDay(a) && !saysRipe(a),
                    lines: [
                        hopper('Day 1! Is it the third day *yet?*'),
                        grace("Not yet, Hopper. When it's tomorrow morning, press Run again."),
                    ],
                    carriesOn: true,
                },
                {
                    case: 'the second morning',
                    when: a => morning(a) === 2 && rightDay(a) && !saysRipe(a) && !typedDay(a.code),
                    lines: [
                        hopper('Day 2! ...How about *now?*'),
                        grace('One more morning. Press Run again.'),
                    ],
                    carriesOn: true,
                },
                // The same day again: what the first morning could not show
                {
                    case: 'the day typed in',
                    when: a => a.outcome === 'ran' && typedDay(a.code) && (morning(a) > 1 || days(a)[0]! > 1),
                    lines: [grace("You typed the day in yourself, so it can only ever say that one. Let the program count the lines in the file.")],
                },
                {
                    case: 'every day said on the way',
                    when: a => rightLast(a) && days(a).length > 1 && /\b(?:For\s+each|While|Repeat)\b/i.test(withoutTexts(a.code)),
                    lines: [grace("It counted right, but it said every day on the way. Put the `State` after the loop's `Done.`, and it'll only say the last one.")],
                },
                {
                    case: 'still day one, with Write',
                    when: a => morning(a) > 1 && days(a).includes(1) && writes(a.code) && !appends(a.code),
                    lines: [
                        hopper("It's *still* day one?!"),
                        grace("`Write` starts the file over, so yesterday's line is gone. To add a line to the end, the word is `Append`."),
                    ],
                },
                {
                    case: 'still day one, with Write above Append',
                    when: a => morning(a) > 1 && writes(a.code) && appends(a.code) && !rightDay(a),
                    lines: [
                        hopper("It's the same day *again?!*"),
                        grace('The `Write` starts the file over every morning. Only `Append`, and yesterday\'s line will still be there.'),
                    ],
                },
                {
                    case: 'still day one, with a slash the wrong way',
                    when: a => morning(a) > 1 && days(a).includes(1) && appends(a.code) && texts(a.code).some(text => text.includes('/n')),
                    lines: [
                        hopper("It's *still* day one?!"),
                        grace('Your slash leans the wrong way, so both mornings are on one line. The one that ends a line is `\\n`.'),
                    ],
                },
                {
                    case: 'still day one, all on one line',
                    when: a => morning(a) > 1 && days(a).includes(1) && appends(a.code) && !texts(a.code).some(text => text.includes('\\n')),
                    lines: [
                        hopper("It's *still* day one?!"),
                        grace('Both mornings are on the same line, so it counts one. End what you add with `\\n`, and the next one gets a line of its own.'),
                    ],
                },
                {
                    case: 'still day one, with no file',
                    when: a => morning(a) > 1 && days(a).includes(1) && !usesAFile(a.code),
                    lines: [
                        hopper("It's *still* day one?!"),
                        grace("Your program forgets everything when it's over. Have it add a line to a file every morning, and count the lines."),
                    ],
                },
                // Too soon, or never
                {
                    case: 'more than one morning at once',
                    when: a => days(a).length > 0 && days(a)[0]! > morning(a) && (appends(a.code) || writes(a.code)) && !/\blength\s+of\b/i.test(a.code),
                    lines: [
                        hopper("That's too many! I've only slept *once* a night!"),
                        grace('It should add one line each time it runs, and then count the lines.'),
                    ],
                },
                {
                    case: 'ripe on the wrong day',
                    when: a => morning(a) < 3 && saysRipe(a),
                    lines: [
                        hopper('They\'re *RIPE!*'),
                        grace("They're green, Hopper. It should only say that when the number of mornings is 3."),
                    ],
                },
                {
                    case: 'the third day, and the If said no',
                    when: a => morning(a) === 3 && rightDay(a) && !saysRipe(a) && /\bripe\b/i.test(a.code) && asks(a.code),
                    lines: [
                        hopper("It's the third day, and it didn't say they're *ripe!*"),
                        grace("Your `If` said no. Look at what it asks: it should be true when the number of mornings is 3."),
                    ],
                },
                {
                    case: 'the third day, and it never said so',
                    when: a => morning(a) === 3 && rightDay(a) && !saysRipe(a),
                    lines: [
                        hopper("It's the third day, and it didn't say they're *ripe!*"),
                        grace("Add an `If` for that: `If the number of mornings is 3`. Then we'll start again from the first day, and see."),
                    ],
                },
                {
                    // With a line left over from an earlier try, two mornings on one line come to one too few (play-tested).
                    case: 'two mornings on one line',
                    when: a => usesAFile(a.code) && days(a)[0] === morning(a) - 1 && appends(a.code) && !texts(a.code).some(text => text.includes('\\n')),
                    lines: [
                        hopper("That's one too *few!* I'm awake, so today counts!"),
                        grace('Two of the mornings are on the same line, so they count as one. End what you add with `\\n`, and the next one gets a line of its own.'),
                    ],
                },
                {
                    case: 'counted before adding',
                    when: a => usesAFile(a.code) && days(a)[0] === morning(a) - 1,
                    lines: [
                        hopper("That's one too *few!* I'm awake, so today counts!"),
                        grace("It counted the lines before it added today's. Add the line first, and then count."),
                    ],
                },
                {
                    case: 'the letters counted',
                    when: a => a.outcome === 'ran' && /\blength\s+of\b/i.test(a.code),
                    lines: [grace("That counts the letters in the file. We want the lines: `read all lines from the file`, and then `the number of` them.")],
                },
                // The file isn't there, or there are two
                {
                    case: 'read before there is a file',
                    when: a => a.outcome === 'ran' && a.output.includes('was not found') && new Set(a.code.match(/\bthe\s+file\s+"[^"]*"/gi)?.map(words)).size < 2,
                    lines: [grace("On the first morning there's no file yet, so there's nothing to read. `Append` makes one if it isn't there. So add the line first, and then read.")],
                },
                {
                    case: 'two different files',
                    when: a => a.outcome === 'ran' && a.output.includes('was not found'),
                    lines: [grace("You wrote in one file, and read another. Is one of their names spelled differently?")],
                },
                // Not handled, or not where it can be seen
                {
                    case: 'void for a file that is not there',
                    when: a => refusedSaying(a, "can never be void"),
                    lines: [grace("A file that isn't there is a failure, not `void`. But `Append` makes the file if there isn't one. So add a line first, and then there's always something to read.")],
                },
                {
                    case: 'but on failure, where a Try has it',
                    when: a => refusedSaying(a, 'it can never fail'),
                    lines: [grace("Inside a `Try`, a failure goes to `In case of failure:`, so there's nothing left for `but on failure` to do. Take it out, or take that line out of the `Try`.")],
                },
                {
                    case: 'Write with but on failure',
                    when: a => slipThere(a, /^[ \t]*(?:Write|Append)\b[^\n]*\bbut\s+on\s+failure\b/im, true),
                    lines: [grace("`but on failure` gives a value to use instead, and adding to a file doesn't have one. Put that line in a `Try to:`, with an `In case of failure:` after it.")],
                },
                {
                    case: 'the adding outside the Try',
                    when: a => refusedSaying(a, 'you must handle the failure') && /^\s*Try\s+to\s*:/im.test(a.code) && slipThere(a, /^\s*(?:Append|Write)\b/i)
                        || refusedSaying(a, 'to a file can fail here too'),
                    lines: [grace("Things can go wrong with that line, too, so it goes inside the `Try`, above the reading.")],
                },
                {
                    case: 'something between the Try and its In case',
                    when: a => refusedSaying(a, "found the word 'case'") && !doneMissing(a.code) && inCaseOfFailure(lineNamed(a)),
                    lines: [grace("`In case of failure:` comes straight after the `Try`'s `Done.` Put what you've added above that `Done.`")],
                },
                {
                    case: 'the day said in the In case',
                    when: a => refusedSaying(a, 'inside a block that has ended')
                        && a.code.split('\n').slice(0, Number(/\bHere on line (\d+)/.exec(a.output)?.[1]) - 1).some(line => /^\s*In\s+case\s+of\b/i.test(line)),
                    lines: [grace("That part is only for when something goes wrong. What it says on a good morning goes in the `Try`, before its `Done.`")],
                },
                {
                    case: 'a file with no Try',
                    when: a => refusedSaying(a, 'a file can fail — you must handle the failure'),
                    lines: [grace("Things can go wrong with a file, so Cufet wants to know what to do then. Put it in a `Try to:`, with an `In case of failure:` after it.")],
                },
                {
                    case: 'a file, and no In case',
                    when: a => refusedSaying(a, "a 'Try' block must have at least one handler"),
                    lines: [grace("After the `Try`'s `Done.` comes `In case of failure:`, with something to do and a `Done.` of its own.")],
                },
                {
                    case: 'the mornings gone with the Try',
                    when: a => refusedSaying(a, "inside a 'Try' whose failure"),
                    lines: [grace("If the `Try` failed, that was never defined at all. Use it inside the `Try`, before its `Done.`")],
                },
                // The words for a file
                {
                    case: 'a file opened first',
                    when: a => slipThere(a, /\bopen\s*\(|\.(?:write|append|read\w*)\s*\(/i),
                    lines: [hopper('You don\'t have to open it first! `Append "morning\\n" to the file "mornings.txt".` does it all!')],
                },
                {
                    case: 'the file name with no quote marks',
                    when: a => slipThere(a, /\bthe\s+file\s+(?!called\b|named\b)[\w-]+\.\w+/i),
                    lines: [hopper("The file's name goes in quote marks, too! `the file \"mornings.txt\"`.")],
                },
                {
                    case: 'a name with no the file',
                    when: a => refusedSaying(a, `expected 'the file "path"'`)
                        || (slipThere(a, /\b(?:to|from)\s+"[^"\n]*\.\w+"/i, true)),
                    lines: [grace('Say that it\'s a file: `to the file "mornings.txt"`, or `from the file "mornings.txt"`.')],
                },
                {
                    case: 'another word for Append',
                    when: a => slipThere(a, /^\s*(?:Add|Insert|Put|Save|Store)\b/im),
                    lines: [hopper('For the end of a file, the word is `Append`!')],
                },
                {
                    case: 'Append without to the file',
                    when: a => slipThere(a, /\b(?:Append|Write)\b/i, true) && a.output.includes("expected 'to'"),
                    lines: [hopper('Say where it goes! `Append "morning\\n" to the file "mornings.txt".`')],
                },
                {
                    case: 'a number put in a file',
                    when: a => refusedSaying(a, 'you can only write text to a file'),
                    lines: [grace('Only a text can go in a file. It doesn\'t matter what it says, as long as it\'s one line: `"morning\\n"`.')],
                },
                {
                    case: 'the line end outside the quote marks',
                    when: a => slipThere(a, /\\n/),
                    lines: [hopper('The `\\n` goes *inside* the quote marks, at the end!')],
                },
                {
                    case: 'Read as an instruction',
                    when: a => refusedSaying(a, "'Read' isn't a word Cufet knows to start a line with"),
                    lines: [grace('Reading gives you something, so say what to keep it in: `Define mornings as read all lines from the file "mornings.txt".`')],
                },
                {
                    case: 'read without all',
                    when: a => slipThere(a, /\bread\s+(?!all\b)/i),
                    lines: [grace('The words are `read all lines from the file "mornings.txt"`.')],
                },
                {
                    case: 'a Done missing',
                    when: a => a.outcome === 'refused' && !wantsAPeriod(a) && doneMissing(a.code),
                    lines: [grace('Everything that ends in a colon needs a `Done.` of its own: the `Try`, the `In case of failure`, and an `If` that has a colon.')],
                },
                // Counting
                {
                    case: 'counted another way',
                    when: a => slipThere(a, /\b(?:len|count)\s*\(|[a-z]\.(?:count|length|size|len)\b|['’]s\s+(?:count|length|size|number)\b|\bthe\s+(?:count|size|length|total|amount)\s+of\b/i, true),
                    lines: [hopper('To count them, say `the number of mornings`!')],
                },
                {
                    case: 'plus and equals together',
                    when: a => slipThere(a, /\+=|\+\+/),
                    lines: [grace("To add 1 to a variable, use `becomes`: `The days becomes days + 1.` But a variable starts over every morning. It's the lines in the file that you want to count.")],
                },
                {
                    case: 'one added to a text',
                    when: a => refusedSaying(a, 'arithmetic requires numbers') && reads(a.code),
                    lines: [grace("What comes out of a file is text, and you can't add 1 to that. Add a line to the file every morning, and count the lines.")],
                },
                {
                    case: 'the whole file counted',
                    when: a => refusedSaying(a, "'the number of' works on series, not text"),
                    lines: [grace("`read all` gives you the whole file as one text. To count, you want `read all lines`: that's a series, with a text for every line.")],
                },
                {
                    case: 'the three in quote marks',
                    when: a => slipThere(a, /(?:(?<!\bvoid\s)\bis|=|\bthan)\s+"\d+"/i, true),
                    lines: [hopper('With quote marks, that\'s a text! We want the number 3, so leave them off.')],
                },
                {
                    case: 'the mornings compared with 3',
                    when: a => refusedSaying(a, 'comparison requires matching types') || refusedSaying(a, 'compare a series of text'),
                    lines: [grace("`mornings` is all of the lines. How many there are is `the number of mornings`.")],
                },
                {
                    case: 'the mornings themselves',
                    when: a => a.outcome === 'ran' && days(a).length === 0 && /\(.*\)/.test(a.output),
                    lines: [grace("That's everything in the file. We want to know how many: `the number of mornings`.")],
                },
                {
                    case: 'the words of the counting',
                    when: a => saidLines(a).some(line => /\bthe number of\b|\{/.test(line)),
                    lines: [hopper('It only said the words! What it should work out goes in curly brackets: `"Day {the number of mornings}."`.')],
                },
                {
                    case: 'a number, and nothing else',
                    when: a => a.outcome === 'ran' && days(a).length > 0 && !/[a-z]/.test(said(a)),
                    lines: [hopper('One *what?* Say `Day` in front of it: `"Day {the number of mornings}."`!')],
                },
                {
                    case: 'nothing said about the day',
                    when: a => a.outcome === 'ran' && days(a).length === 0,
                    lines: [grace("It has to say which day it is. Count the lines in the file, and put that in a sentence.")],
                },
            ],
            success: [
                hopper("It's the *third day!* It *said* so!"),
                grace('Then what are we waiting for?'),
            ],
        },
        { kind: 'strawberries', are: 'ripe' },
        { kind: 'feast' },
        {
            kind: 'say', lines: [
                hopper('Are there any *more?*'),
                grace("Only green ones. I've started the file over, so this is their first day."),
            ],
        },
        // ★ A file keeps whatever anybody writes in it.
        { kind: 'night' },
        {
            kind: 'say', lines: [
                grace("Good morning, Hopper. It's the second day."),
                hopper("The file says it's the *third.*"),
                grace('...Hopper. Did you write in the file?'),
                hopper('It was a *long* night.'),
            ],
        },
        { kind: 'map' },
    ],
};
