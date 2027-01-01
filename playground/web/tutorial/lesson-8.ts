// Lesson 8: functions. The words are tutorial/lesson-8-draft.md's, and that file is where they are
// agreed; change them there first, then here.

import { cutoffOf, lineNamed, outputLines, plainly, sameWords, withoutTexts } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);

const lines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];

const ADD_UP = 'Bind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n    Done.\n    Return total.\nDone.';
const SNEAKY = 'Bind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n        Return total.\n    Done.\n    Return total.\nDone.';
const HOPPERS_WEEK = 'State cast add-up on (a series with (3, 5, 2)).';
const GRACES_WEEK = 'State cast add-up on (a series with (4, 1, 6)).';
const BEAT_2 = `${ADD_UP}\n${HOPPERS_WEEK}\n${GRACES_WEEK}`;
const THREE_WEEKS = ['10', '11', '0'];

const CHEER_CALLS = 'State cast cheer on (5).\nState cast cheer on (2).';
const CHEERS = ['Rest!', 'Keep going!'];

/** How many times `add-up` is run: Lettuce's week must be a third. */
const castsOfAddUp = (code: string) => (code.match(/\bcast\s+add-up\b/gi) ?? []).length;
const bindsCheer = (code: string) => /\bBind\s+\w+\s+to\s+(?:the\s+)?(?:function\s+)?cheer\b/i.test(code);
/** It asks whether hops IS five: right for 5 and 2, and wrong for 6. Lesson 5 has the same slip. */
const asksForFive = (code: string) => /(If|when)\s+hops\s+is\s+5\b/i.test(plainly(code));
/** It asks about another number than three, which 5 and 2 can't tell apart either. */
const wrongNumber = (code: string) => (cutoffOf(code) ?? 4) !== 4;
/** Both of Grace's lines are still there, so it is `cheer` that says the words. */
const castsCheerTwice = (code: string) => (code.match(/\bcast\s+cheer\b/gi) ?? []).length >= 2;
const NO_RETURN = 'can reach its end without returning one';

export const lesson8: Lesson = {
    number: 8,
    title: 'Functions',
    steps: [
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },

        // ── Beat 1: a name for the adding-up ────────────────────────────────────────────────
        { kind: 'say', lines: [hopper("Here's the adding-up from last time, with a name of its own: `add-up`.")] },
        { kind: 'write', who: 'hopper', code: `${ADD_UP}\n${HOPPERS_WEEK}` },
        { kind: 'say', lines: [hopper('The inside should look familiar. What do you think it says?')] },
        {
            kind: 'predict',
            options: ['`10`', '`(3, 5, 2)`', 'Nothing at all'],
            correct: 0,
            reactions: [
                [hopper('Ten hops, same as last time!')],
                [grace('The series went *into* `add-up`, and the total came back out.')],
                [grace('The last line runs `add-up`, so the lines inside it run too.')],
            ],
            after: [
                grace('`Bind` makes a **function**: lines with a name of their own. `number` says it gives back a number. `given` says what it needs: a series of numbers, called `days`.'),
                hopper('`Return` hands the answer back. And `cast` is how you run it. `cast add-up on`, and then what to add up, in parentheses.'),
                grace('And good little rabbits always give back what they promise. This one promised a `number`.'),
            ],
        },

        { kind: 'find', entries: ['bind', 'given'] },

        // ── Beat 2: anyone's week ───────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper("Now Grace's week. One more line, and that's it.")] },
        { kind: 'write', who: 'hopper', code: BEAT_2 },
        { kind: 'say', lines: [grace('What will it say this time, friend?')] },
        {
            kind: 'predict',
            options: ['`10`, then `11`', 'Only `11`', '`10`, then `10` again'],
            correct: 0,
            reactions: [
                [
                    hopper('Grace out-hopped me!'),
                    grace("I've been practicing."),
                    hopper('*Real* rabbits can hop all day, you know.'),
                    grace('One day, Hopper.'),
                ],
                [grace("The first line is still there, so `add-up` runs twice: my week and Hopper's.")],
                [grace("Each time it runs, `days` is whatever series you give it. The second time, it's my week.")],
            ],
            after: [grace('The adding-up is written once. Every `cast` uses it again, with different days.')],
        },

        // Not with Beat 1: the entry would answer Beat 2's question.
        { kind: 'find', entries: ['cast'] },

        // ── Beat 3: a sneaky return ─────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper("Bet you can't spot this one. I've put one more `Return` inside the loop.")] },
        { kind: 'write', who: 'hopper', code: `${SNEAKY}\n${HOPPERS_WEEK}` },
        {
            kind: 'predict',
            options: ['`10`', '`3`', '`3`, `8`, then `10`'],
            correct: 1,
            reactions: [
                [hopper('Caught you! The first time around, the total is 3, and `Return` hands it straight back. The rest of the week never gets added.')],
                [hopper('Spotted it!')],
                [hopper('Caught you! The first time around, the total is 3, and `Return` hands it straight back. The rest of the week never gets added.')],
            ],
            after: [grace('`Return` gives the answer back and leaves the function, right there. So it goes where the answer is ready.')],
        },
        // Hopper tidies up: the extra `Return` out, and Grace's week back, as Beat 4 begins from Beat 2.
        { kind: 'write', who: 'hopper', code: BEAT_2 },

        // Not with Beat 1: the entry would answer Beat 3's question.
        { kind: 'find', entries: ['return'] },

        // ── Beat 4: Lettuce's week ──────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper("We forgot someone again. Lettuce's week!"),
                grace("Lettuce doesn't hop, Hopper."),
                hopper("Then it's zero, zero and zero. Add a line that adds up Lettuce's week, friend."),
            ],
        },
        {
            kind: 'exercise',
            task: "Add a line that adds up Lettuce's week: zero, zero and zero.",
            goal: THREE_WEEKS,
            done: a => sameWords(a, THREE_WEEKS) && castsOfAddUp(a.code) >= 3,
            hints: [
                [grace('Copy the shape of the last line, with Lettuce\'s days.')],
                [hopper('`State cast add-up on`, then a series of three zeros!')],
                [grace('Here it is. Type it yourself:', 'State cast add-up on (a series with (0, 0, 0)).')],
            ],
            reactions: [
                {
                    case: 'the zeros without a series',
                    when: a => refusedSaying(a, "'add-up' takes 1 value, but was given 3"),
                    lines: [grace('`add-up` needs one thing: a series. Put `a series with` in front of the zeros.')],
                },
                {
                    case: 'a series without its brackets',
                    when: a => refusedSaying(a, "expected '(', but found the number") && /\bseries\s+with\b/i.test(a.code),
                    lines: [grace('The numbers need parentheses of their own: `a series with (0, 0, 0)`.')],
                },
                {
                    case: 'no cast',
                    when: a => refusedSaying(a, 'looks like a call') || refusedSaying(a, "a function runs with 'cast'"),
                    lines: [grace('To run it, write `cast`, its name, and `on`. Then what to give it, in parentheses.')],
                },
                {
                    case: 'no State in front',
                    when: a => lines(a).join(' ') === '10 11' && castsOfAddUp(a.code) >= 3,
                    lines: [hopper("It added them up, but nobody said the answer! Put `State` in front.")],
                },
                {
                    case: "Lettuce's week too early",
                    when: a => lines(a).length === 3 && lines(a).at(-1) !== '0' && [...lines(a)].sort().join(' ') === [...THREE_WEEKS].sort().join(' '),
                    lines: [grace("That's the right line, in the wrong place. Lettuce's week goes last, under mine.")],
                },
                {
                    case: 'zero worked out by hand',
                    when: a => sameWords(a, THREE_WEEKS) && castsOfAddUp(a.code) < 3,
                    lines: [grace('Right, but you worked it out yourself. Let `add-up` do it.')],
                },
            ],
            success: [hopper('Zero! She rested *all week*.')],
        },

        // ── Beat 5: a blank page, with the last two lines written ───────────────────────────
        // Grace writes the two lines before she says she has (as the blank pages are emptied first).
        { kind: 'write', who: 'grace', code: CHEER_CALLS },
        {
            kind: 'say', lines: [
                hopper('Your turn, friend! Remember "Rest!" and "Keep going!"? Make it a function called `cheer`. Give it a number of hops, and it gives back the right one.'),
                grace("It gives back text this time, so it's `Bind text`, not `Bind number`. And it's given one number, not a series: `given (the number hops)`."),
                grace("I've written the last two lines for you. Write `cheer` above them."),
            ],
        },
        {
            kind: 'exercise',
            task: 'Write a function called `cheer` above the two lines. Given a number of hops, it gives back "Rest!" when it\'s greater than 3, and "Keep going!" when it isn\'t.',
            goal: CHEERS,
            done: a => sameWords(a, CHEERS) && bindsCheer(a.code) && castsCheerTwice(a.code) && !asksForFive(a.code) && !wrongNumber(a.code),
            hints: [
                [grace('It gives back text, and it\'s given a number. So it starts `Bind text to cheer, given (the number hops):`')],
                [hopper('Inside, it\'s the `If` and `Otherwise` from before, but with `return` instead of `state`!')],
                [grace('Here it is. Type it yourself:',
                    'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.')],
            ],
            reactions: [
                {
                    case: 'state instead of return',
                    when: a => refusedSaying(a, NO_RETURN) && /,\s*state\b/.test(a.code),
                    lines: [hopper('That says it, but `cheer` has to *give it back*. Use `return`, and the `State` lines at the bottom do the saying.')],
                },
                {
                    case: 'no Otherwise line',
                    when: a => refusedSaying(a, NO_RETURN) && !/^\s*Otherwise\b/im.test(a.code),
                    lines: [grace("When hops isn't more than three, `cheer` has nothing to give back. Add the `Otherwise`.")],
                },
                {
                    case: 'Bind number',
                    when: a => refusedSaying(a, 'this function is declared to give back a number'),
                    lines: [grace('"Rest!" is text, so it\'s `Bind text to cheer`.')],
                },
                {
                    case: 'give back for return',
                    when: a => a.outcome === 'refused' && /\bgive\s+back\b/i.test(withoutTexts(a.code)),
                    lines: [hopper('The word for giving back is `return`!')],
                },
                {
                    case: 'no return before the words',
                    when: a => refusedSaying(a, "on its own doesn't do anything"),
                    lines: [grace('Cufet needs to know what to do with "Rest!". Put `return` in front of it.')],
                },
                {
                    case: 'no Done for the Bind',
                    when: a => refusedSaying(a, "this 'Bind' opens a block, and the file ended"),
                    lines: [hopper('That colon opened a block, and nothing closes it! It needs a `Done.`')],
                },
                {
                    case: 'no function at all',
                    when: a => sameWords(a, CHEERS) && !bindsCheer(a.code),
                    lines: [grace('Right lines, but the task was a function called `cheer`. Put them inside a `Bind`.')],
                },
                {
                    case: 'cheer never asked',
                    when: a => sameWords(a, CHEERS) && !castsCheerTwice(a.code),
                    lines: [grace("Right lines, but they didn't come from `cheer`. Leave my two `State cast cheer` lines at the bottom, and let `cheer` give back the words.")],
                },
                {
                    case: 'cheer asks for the wrong number',
                    when: a => a.outcome === 'ran' && bindsCheer(a.code) && wrongNumber(a.code),
                    lines: [hopper('Nearly! But I said *more* than *three* hops. Check your question.')],
                },
                {
                    case: 'cheer the wrong way around',
                    when: a => lines(a).join(' ') === 'Keep going! Rest!',
                    lines: [hopper("That's the wrong way around! More than three hops, and I need a rest.")],
                },
                {
                    case: 'cheer asks for five',
                    when: a => sameWords(a, CHEERS) && asksForFive(a.code),
                    lines: [hopper("It works for five and two. But six hops, and I'd get no rest! Ask whether it's *greater than* three.")],
                },
                {
                    case: 'Return before the If',
                    when: a => lines(a).join(' ') === 'Keep going! Keep going!' && /\bReturn\s+"Keep going!?"[\s\S]*\bIf\b/i.test(a.code),
                    lines: [hopper('`Return` leaves right there, so the `If` never gets a turn! The `If` goes first.')],
                },
                {
                    case: 'no given',
                    when: a => refusedSaying(a, "expected ':', but found the mark '('"),
                    lines: [grace('What it needs comes after a comma and the word `given`: `cheer, given (the number hops):`')],
                },
                {
                    case: 'given without its kind',
                    when: a => refusedSaying(a, "expected a name, but found the mark ')'"),
                    lines: [grace('Say what kind of thing it is, too: `given (the number hops)`.')],
                },
                {
                    case: 'what it gives back left out',
                    when: a => refusedSaying(a, "expected 'to', but found the mark") && /^\s*Bind\b/i.test(lineNamed(a)),
                    lines: [grace('First what it gives back, then its name: `Bind text to cheer`.')],
                },
                {
                    case: 'hops never given',
                    when: a => refusedSaying(a, "'hops' isn't defined"),
                    lines: [grace('`cheer` has to say what it needs: `given (the number hops)`.')],
                },
            ],
            success: [
                hopper("It knows when I'm tired, every time I ask!"),
                grace('A function that decides.'),
            ],
        },

        // ── Before the lesson ends ──────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper("Now I want a function that just says hello to a friend. It doesn't need to give anything back."),
                grace('Then it gives back nothing. And Cufet has a word for nothing.'),
                hopper('My favorite kind of word.'),
                grace("If we're going to learn nothing properly, we should ask Maria. Nobody knows more about nothing."),
                hopper('To the pond!'),
            ],
        },

        { kind: 'end', text: 'End of lesson 8.' },
    ],
};
