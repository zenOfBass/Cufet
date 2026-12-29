// Lesson 5: choosing. The words are tutorial/lesson-5-draft.md's, and that file is where they are
// agreed; change them there first, then here.

import { cutoffOf, plainly, sameWords, withoutTexts } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);

/** Both sides of a decision are written: an `If`, and an `Otherwise` after it. */
const decides = (code: string) => /^\s*If\b/im.test(code) && /^\s*Otherwise\b/im.test(code);

/** The question asks whether hops IS five, which is right for 5 and 2 and wrong for 6. */
const asksForFive = (code: string) => /(If|when)\s+hops\s+is\s+5\b/i.test(plainly(code));

/** It asks about another number than three: `greater than 4` says the right thing for 5 and 2 too. */
const wrongNumber = (code: string) => (cutoffOf(code) ?? 4) !== 4;

/** It asks whether hops IS some number, which is never the question the program was written with. */
const asksForOne = (code: string) => /\b(?:If|when)\s+hops\s+is\s+\d+\s*[,:]/i.test(plainly(code));

/** Three hops or fewer to start with, which is the next exercise's: the answer is then the other side's. */
const startsLow = (code: string) => /^\s*Define\s+hops\s+as\s+[0-3]\s*\./im.test(plainly(code));

/** Hopper's question is still there, one way or the other: is it three? */
const asksAboutThree = (code: string) => /\b(?:If|when)\s+(?:hops\s+(?:is|=)\s+(?:not\s+)?(?:equal\s+to\s+)?3\b|3\s+(?:is|=)\s+(?:not\s+)?hops\b)/i.test(plainly(code));

const OTHER_WAY = ['Hop 2!', 'Keep going!'];
const TIRED = ['Rest!'];
const NOT_TIRED = ['Keep going!'];

const BEAT_2 = 'Define hops as 3.\nState "Hop {hops}!".\nIf hops is 3, state "Rest!".';

/** The other way to choose, all in one line, which no lesson has shown. */
const usesWhen = (code: string) => /\bwhen\b[^.]*,\s*otherwise\b/.test(withoutTexts(code));

export const lesson5: Lesson = {
    number: 5,
    title: 'Choosing',
    steps: [
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },

        // ── Beat 1: a question with an answer ───────────────────────────────────────────────
        { kind: 'say', lines: [hopper('First, you need to know Cufet can answer questions. Watch this.')] },
        { kind: 'write', who: 'hopper', code: 'Define hops as 3.\nState hops is 3.\nState hops is greater than 5.' },
        { kind: 'say', lines: [hopper('What do you think it says, friend?')] },
        {
            kind: 'predict',
            options: ['`true`, then `false`', '`3`, then `5`', '`hops is 3`, then `hops is greater than 5`'],
            correct: 0,
            reactions: [
                [hopper('Exactly right! Hops *is* three, and it *isn\'t* greater than five.')],
                [grace("Cufet didn't just say the numbers. It answered the questions: is hops three? Yes. Is it greater than five? No.")],
                [grace("There are no quote marks, so Cufet doesn't say the words. It works out the answers.")],
            ],
            after: [grace('A question like `hops is 3` has an answer: `true` or `false`. An answer like that is called a **fact**.')],
        },

        { kind: 'find', entries: ['question', 'fact'] },

        // ── Beat 2: deciding ────────────────────────────────────────────────────────────────
        { kind: 'write', who: 'hopper', code: BEAT_2 },
        { kind: 'say', lines: [hopper("Here's the deciding part. Bet you can work out what this says.")] },
        {
            kind: 'predict',
            options: ['`Hop 3!`, then `Rest!`', 'Only `Hop 3!`', 'Only `Rest!`'],
            correct: 0,
            // The draft has one remark here whichever was chosen.
            reactions: [[], [], []],
            after: [
                grace("`If` asks a question. When the answer is true, Cufet does the rest of the line. When it's false, Cufet skips it."),
                hopper("Now here's the fun part. Same program, but I've only hopped twice."),
            ],
        },
        { kind: 'write', who: 'hopper', code: BEAT_2.replace('as 3.', 'as 2.') },
        { kind: 'say', lines: [hopper('What now, friend?')] },
        {
            kind: 'predict',
            options: ['`Hop 2!`, then `Rest!`', 'Only `Hop 2!`', 'Nothing at all'],
            correct: 1,
            reactions: [
                [grace('The first line always runs. The `If` asked "is hops three?", the answer was false, so Cufet skipped "Rest!"')],
                [hopper("No rest for me! Hops isn't three, so Cufet skipped it.")],
                [grace('The first line always runs. The `If` asked "is hops three?", the answer was false, so Cufet skipped "Rest!"')],
            ],
            after: [grace('The same program said different things, because of what `hops` was. The program decided.')],
        },

        { kind: 'find', entries: ['if'] },

        // ── Beat 3: the other way ───────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('But when I\'m not tired, I want it to say "Keep going!" For that, there\'s `Otherwise`.'),
                grace('Add a line after the `If`: `Otherwise`, a comma, and what to do. Try it, friend.'),
            ],
        },
        {
            kind: 'exercise',
            goal: OTHER_WAY,
            done: a => sameWords(a, OTHER_WAY) && /^\s*Otherwise\b/im.test(a.code) && asksAboutThree(a.code),
            hints: [
                [hopper('Start a new line under the `If`, with the word `Otherwise`.')],
                [grace('After `Otherwise`, a comma, then `state` and the words, just like the `If` line.')],
                [grace('Here it is. Type it yourself:', 'Otherwise, state "Keep going!".')],
            ],
            reactions: [
                {
                    case: 'when for Otherwise',
                    when: a => sameWords(a, OTHER_WAY) && usesWhen(a.code) && asksAboutThree(a.code),
                    lines: [grace("`when` and `otherwise`, all in one line. That's another way to choose, and it works just as well.")],
                    done: true,
                },
                {
                    case: 'no comma after Otherwise',
                    when: a => refusedSaying(a, "Cufet needs a comma or a colon before 'state'") && /^\s*Otherwise\s+state/im.test(a.code),
                    lines: [grace('`Otherwise` needs a comma after it, the same as the `If` line.')],
                },
                {
                    case: 'Else for Otherwise',
                    when: a => refusedSaying(a, "'Else' isn't a word Cufet knows to start a line with"),
                    lines: [hopper('Some languages say "else". Cufet says `Otherwise`.')],
                },
                {
                    case: 'Otherwise above the If',
                    when: a => refusedSaying(a, "'Otherwise' has to come straight after an 'If'"),
                    lines: [grace('`Otherwise` only makes sense after an `If`. Move it below.')],
                },
                {
                    case: 'the question changed for the Otherwise',
                    when: a => sameWords(a, OTHER_WAY) && (/^\s*Otherwise\b/im.test(a.code) || usesWhen(a.code)),
                    lines: [hopper("Right for two hops! But you changed my question. I only rest after *three*: `If hops is 3`.")],
                },
                {
                    case: 'If hops is not',
                    when: a => sameWords(a, OTHER_WAY) && /^\s*If\s+hops\s+is\s+not\s+(?:equal\s+to\s+)?3\b/im.test(plainly(a.code)) && !/^\s*Otherwise\b/im.test(a.code),
                    lines: [grace('That works! But it asks the same question twice. `Otherwise` does it without asking again. Try it.')],
                },
                {
                    case: 'the question about three gone',
                    when: a => sameWords(a, OTHER_WAY) && !/^\s*Otherwise\b/im.test(a.code) && !/^\s*If\s+hops\s+is\s+3\b/im.test(plainly(a.code)),
                    lines: [grace('Right for two hops. But the line that asks about three is gone. Put it back, and start yours with `Otherwise`.')],
                },
                {
                    case: 'no question at all',
                    when: a => sameWords(a, OTHER_WAY) && (a.code.match(/^\s*If\b/gim) ?? []).length === 1 && !/^\s*Otherwise\b/im.test(a.code),
                    lines: [hopper('Right for two hops! But that line runs every time, even when I\'m resting. Start it with `Otherwise`.')],
                },
                {
                    case: 'a second If',
                    when: a => sameWords(a, OTHER_WAY) && !/^\s*Otherwise\b/im.test(a.code),
                    lines: [grace('That works for two. But `Otherwise` catches every other number too, not just two. Try it with `Otherwise`.')],
                },
            ],
            success: [hopper('Keep going! I will!')],
        },

        { kind: 'find', entries: ['otherwise'] },

        // ── Beat 4: more than one line ──────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('One more trick. What if I want to say two things when I\'m tired? Swap the comma for a colon, put the lines underneath, and close it with `Done.`')] },
        {
            kind: 'write', who: 'hopper',
            code: 'Define hops as 2.\nIf hops is 3:\n    State "Rest!".\n    State "Phew.".\nDone.\nOtherwise:\n    State "Keep going!".\nDone.',
        },
        {
            kind: 'say', lines: [
                grace('Each side gets its own `Done.` Good little rabbits always close what they open.'),
                hopper('What do you think it says, friend?'),
            ],
        },
        {
            kind: 'predict',
            options: ['`Keep going!`', '`Rest!`, `Phew.`, then `Keep going!`', '`Rest!`, then `Phew.`'],
            correct: 0,
            reactions: [
                [hopper('Right! Hops is two, so the whole tired part gets skipped.')],
                [grace('Hops is two, not three. So Cufet skips everything between the colon and the first `Done.`, and does the `Otherwise` side.')],
                [grace('Hops is two, not three. So Cufet skips everything between the colon and the first `Done.`, and does the `Otherwise` side.')],
            ],
            after: [hopper('A comma for one thing. A colon and `Done.` for as many as you like.')],
        },

        { kind: 'find', entries: ['block'] },

        // ── Beat 5: a blank page, run both ways ─────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: '' },
        {
            kind: 'say', lines: [
                hopper('Your turn, friend! I\'ve hopped five times. Write me a program that says "Rest!" when I\'ve hopped more than three times, and "Keep going!" when I haven\'t.'),
                grace('The page is empty. Start with `Define hops as 5.`'),
            ],
        },
        {
            kind: 'exercise',
            start: '',
            task: 'Say "Rest!" when hops is greater than 3, and "Keep going!" when it isn\'t. Start with `Define hops as 5.`',
            goal: TIRED,
            done: a => sameWords(a, TIRED) && decides(a.code) && !asksForFive(a.code) && !wrongNumber(a.code) && !startsLow(a.code),
            hints: [
                [grace('Three lines: give `hops` a value, then `If`, then `Otherwise`.')],
                [hopper('The question is `hops is greater than 3`!')],
                [grace('Here it is. Type it yourself:',
                    'Define hops as 5.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".')],
            ],
            reactions: [
                {
                    case: 'when for If',
                    when: a => sameWords(a, TIRED) && usesWhen(a.code) && !asksForFive(a.code) && !wrongNumber(a.code) && !startsLow(a.code),
                    lines: [grace("`when` and `otherwise`, all in one line. That's another way to choose, and it works just as well.")],
                    done: true,
                },
                {
                    case: 'the > sign',
                    when: a => sameWords(a, TIRED) && decides(a.code) && /If\s+hops\s*>\s*3\b/i.test(plainly(a.code)) && !startsLow(a.code),
                    lines: [hopper('`>` means "is greater than". Cufet knows both!')],
                    done: true,
                },
                {
                    case: 'too few hops to start',
                    when: a => a.outcome === 'ran' && startsLow(a.code),
                    lines: [hopper("But I've hopped *five* times, friend! Start with `Define hops as 5.`")],
                },
                {
                    case: 'the wrong number of hops',
                    when: a => a.outcome === 'ran' && (decides(a.code) || usesWhen(a.code)) && wrongNumber(a.code),
                    lines: [hopper('Nearly! But I said more than *three* hops. Check the number in your question.')],
                },
                {
                    case: 'Rest! with no If',
                    when: a => sameWords(a, TIRED) && !/^\s*If\b/im.test(a.code),
                    lines: [hopper('That says "Rest!", but it always will! Ask Cufet whether I\'ve hopped more than three times, with `If`, and let it decide.')],
                },
                {
                    case: '"than" left out',
                    when: a => refusedSaying(a, "needs 'than' after it"),
                    lines: [grace('It\'s `is greater than`, with "than" on the end.')],
                },
                {
                    case: 'five in quote marks',
                    when: a => refusedSaying(a, 'equality comparison requires matching types'),
                    lines: [grace('`"5"` in quote marks is text, and a number can never be text. Take off the quote marks.')],
                },
                {
                    case: 'no comma after the question',
                    when: a => refusedSaying(a, "Cufet needs a comma or a colon before 'state'"),
                    lines: [grace('A comma goes after the question, before `state`.')],
                },
                {
                    case: 'asks whether hops is five',
                    when: a => sameWords(a, TIRED) && asksForFive(a.code),
                    lines: [hopper('It works for five and two. But if I hop six times, it says "Keep going!" when I\'m tired! Ask whether it\'s *greater than* three.')],
                },
                {
                    case: 'no period on the end',
                    when: a => refusedSaying(a, 'The file ended before one came'),
                    lines: [grace('Every instruction ends with a period, even an `If`.')],
                },
                {
                    case: 'no Otherwise at all',
                    when: a => sameWords(a, TIRED) && /^\s*If\b/im.test(a.code) && !decides(a.code) && !usesWhen(a.code),
                    lines: [grace("That's right for five hops. But after only two, it wouldn't say anything. Add the `Otherwise`.")],
                },
                {
                    case: 'the two sides swapped',
                    when: a => sameWords(a, NOT_TIRED) && decides(a.code),
                    lines: [hopper('Five hops, and it wants me to keep going? Check which words go with which side!')],
                },
            ],
            success: [hopper('Rest! Now the real test. Say I\'ve only hopped twice. Change just the first line to 2, and run it again.')],
        },
        {
            kind: 'exercise',
            task: 'Change just the first line, to `Define hops as 2.` Then run it again.',
            goal: NOT_TIRED,
            done: a => sameWords(a, NOT_TIRED) && (decides(a.code) || usesWhen(a.code)) && startsLow(a.code) && !asksForOne(a.code) && !wrongNumber(a.code),
            hints: [],
            reactions: [
                {
                    case: 'the deciding gone',
                    when: a => sameWords(a, NOT_TIRED) && !decides(a.code) && !usesWhen(a.code),
                    lines: [hopper('That always says "Keep going!" Put the `If` and the `Otherwise` back, and change only the first line.')],
                },
                {
                    case: 'two hops, further down',
                    when: a => sameWords(a, NOT_TIRED) && !startsLow(a.code) && decides(a.code) && !asksForOne(a.code) && !wrongNumber(a.code),
                    lines: [grace('That works! But the first line still says five. Change that one, to `Define hops as 2.`, and leave the rest as it was.')],
                },
                {
                    case: 'the question changed instead',
                    when: a => sameWords(a, NOT_TIRED) && !startsLow(a.code),
                    lines: [grace('Right words! But leave the question as it was. Change only the first line, to `Define hops as 2.`')],
                },
                {
                    case: 'the question changed too',
                    when: a => sameWords(a, NOT_TIRED) && startsLow(a.code) && (asksForOne(a.code) || wrongNumber(a.code)),
                    lines: [grace('Right words! But the question changed too. Ask whether hops `is greater than 3` again, and let the first line be the only new one.')],
                },
                {
                    case: 'nothing said for two hops',
                    when: a => a.outcome === 'ran' && a.output.trim() === '',
                    lines: [grace("It didn't say anything! The `Otherwise` line is gone. Put it back under the `If`.")],
                },
                {
                    case: 'still five hops',
                    when: a => sameWords(a, TIRED) && !startsLow(a.code),
                    lines: [hopper("That's still five hops! The first line has to say 2 now.")],
                },
            ],
            success: [
                hopper('It knew when I was tired! Both times!'),
                grace("You didn't touch the `If`, and it still got it right. That's the program deciding."),
                hopper('Do you think *real* rabbits get tired?'),
                grace('We get tired.'),
                hopper('...Huh.'),
            ],
        },

        // ── Before the lesson ends ──────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('You know what still bugs me? To count three hops, we wrote the same two lines three times.'),
                grace('And a hundred hops would be a hundred copies.'),
                hopper('Not if we let Cufet do the repeating. Here\'s how.'),
            ],
        },

        { kind: 'end', text: 'End of lesson 5.' },
    ],
};
