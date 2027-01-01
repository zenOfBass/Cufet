// Lesson 9: void, and Maria. The last lesson of the trunk. The words are
// tutorial/lesson-9-draft.md's, and that file is where they are agreed; change them there first,
// then here.

import { lineNamed, markMissing, outputLines, sameWords, typesOut, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });
const maria = (text: string): Line => ({ who: 'maria', text });
const whisper = (line: Line): Line => ({ ...line, whisper: true });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);

const lines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];

const CHEER = 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5).\nState cast cheer on (2).';
const CHEERED = ['Rest!', 'Keep going!'];
const HOP_CALLS = 'Cast hop on (3).\nCast hop on (2).';
const FIVE_HOPS = ['Hop 1!', 'Hop 2!', 'Hop 3!', 'Hop 1!', 'Hop 2!'];

/** `cheer` is as Hopper wrote it: it still gives back nothing when hops is not over three. */
const cheerUntouched = (code: string) => /^\s*Return\s+void\s*\./im.test(code);
/** Every line of `cheer` and the first cast are still there. */
const cheerIsAllThere = (code: string) => {
    const lines = code.split('\n').map(line => line.trim());
    return CHEER.split('\n').slice(0, -1).every(line => lines.includes(line.trim()));
};
const hopIsAVoidFunction = (code: string) => /\bBind\s+void\s+to\s+(?:the\s+)?(?:function\s+)?hop\b/i.test(code);
/** It repeats, with a loop or by casting itself: a third `cast hop`, past the two already there. */
const loops = (code: string) => /^\s*(While|Repeat|For\s+each)\b/im.test(code) || (code.match(/\bcast\s+hop\b/gi) ?? []).length > 2;

export const lesson9: Lesson = {
    number: 9,
    title: 'Void',
    steps: [
        // ── The pond ────────────────────────────────────────────────────────────────────────
        // Grace and Hopper hop to a pond outside the garden wall: off one edge, and back. Coming
        // on from lesson 8 they are on screen, so they hop off and on; a player starting here
        // sees them arrive once (`leave` passes over a rabbit not on screen). Play-tested: an
        // `enter` before these made them arrive, leave and arrive again.
        { kind: 'leave', who: 'hopper' },
        { kind: 'leave', who: 'grace' },
        // An old frog sits on a stone, very still. ★ Before the rabbits come back: the pond is where
        // they arrive, and she was there all along (play-tested: she appeared after them).
        { kind: 'enter', who: 'maria' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper('Maria! We came to ask about nothing.'),
                maria('All this way, for nothing?'),
                hopper('Exactly!'),
                maria('Then show me your hello.'),
            ],
        },

        // ── Beat 1: giving nothing back ─────────────────────────────────────────────────────
        {
            kind: 'write', who: 'hopper',
            code: 'Bind void to greet, given (the text name):\n    State "Hello, {name}!".\nDone.\nCast greet on ("Maria").',
        },
        { kind: 'say', lines: [hopper('`void` instead of `number` or `text`. It says hello, and gives nothing back. What do you think appears, friend?')] },
        {
            kind: 'predict',
            options: ['`Hello, Maria!`', '`Hello, Maria!`, then `void`', 'Nothing at all'],
            correct: 0,
            reactions: [
                [maria('Hello yourself.')],
                [grace('`greet` says hello inside. It gives nothing back, and nothing gets said about the nothing.')],
                [grace('The `State` is inside `greet`, and the last line casts it. So it runs.')],
            ],
            after: [grace('A `void` function does its job and hands nothing back. No `Return` needed, and you cast it on its own line, like `State`.')],
        },

        { kind: 'find', entries: ['void'] },

        // ── Beat 2: doing nothing ───────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                maria('When a rabbit is tired, what does she do?'),
                hopper('Rests!'),
                maria('Write me resting.'),
            ],
        },
        { kind: 'write', who: 'hopper', code: 'Bind void to rest:\nDone.\nState "Ready?".\nCast rest.\nState "Done resting.".' },
        { kind: 'say', lines: [maria('Will it run?')] },
        {
            // ★ The only "Will it run?" that runs. Every other one is refused, so a player could
            // answer them all without reading (audit, 2026-12-23).
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 0,
            reactions: [
                [maria('Yes.')],
                [hopper("There's nothing inside `rest`, so it does nothing. And Cufet's fine with that!")],
            ],
            after: [
                maria("Resting doesn't need to announce itself."),
                grace('`rest` has no `given`, because it needs nothing. And nothing inside, because there\'s nothing to do.'),
            ],
        },

        // ── Beat 3: sometimes nothing ───────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('Try this one. Remember `cheer`? This one only says "Rest!" when I\'m tired. Otherwise, it gives back nothing at all.')] },
        { kind: 'write', who: 'hopper', code: CHEER },
        {
            kind: 'predict',
            options: ['`Rest!`, then `void`', 'Only `Rest!`', '`Rest!`, then `Keep going!`'],
            correct: 0,
            reactions: [
                [hopper("Right again! Two hops isn't tired, so `cheer` gave back nothing, and Cufet said so.")],
                [hopper("Not quite! `cheer` did give something back: `void`. And `State` says whatever it's given.")],
                [hopper('Not quite! "Keep going!" isn\'t in this `cheer` anywhere.')],
            ],
            after: [
                grace('`voidable text` means: text, or nothing. `void` is how Cufet writes the nothing.'),
                maria('Even nothing has a name.'),
            ],
        },

        { kind: 'find', entries: ['voidable'] },

        // ── Beat 4: when there's nothing ────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                grace('"void" isn\'t much of a cheer. You can tell Cufet what to say when there\'s nothing: put `but void is` after the cast, and then what to use instead.'),
                hopper('Make the second line say "Keep going!", friend. Don\'t touch `cheer`.'),
            ],
        },
        {
            kind: 'exercise',
            task: 'Make the second line say "Keep going!" with `but void is`. Don\'t touch `cheer`.',
            goal: CHEERED,
            done: a => sameWords(a, CHEERED) && cheerUntouched(a.code) && /\bbut\s+void\s+is\b/.test(a.code),
            hints: [
                [grace('Only the last line changes. Add to the end of it, before the period.')],
                [hopper('After the `(2)`, write `but void is`, then the words in quote marks!')],
                [grace('Here it is. Type it yourself:', 'State cast cheer on (2) but void is "Keep going!".')],
            ],
            reactions: [
                {
                    case: '"is" left out of but void is',
                    when: a => refusedSaying(a, "'but void' needs 'is' after it"),
                    lines: [grace('It\'s `but void is`, with "is".')],
                },
                {
                    case: 'or instead of but void is',
                    when: a => refusedSaying(a, "'or' needs both sides to be the same kind of thing"),
                    lines: [grace('`or` is for questions. For nothing, it\'s `but void is`.')],
                },
                {
                    case: 'a number for the nothing',
                    when: a => refusedSaying(a, 'the default value is a number, but the voidable holds text'),
                    lines: [hopper('`cheer` gives back text, so what you use instead has to be text too!')],
                },
                {
                    case: 'but void is on the first cast',
                    when: a => lines(a).join(' ') === 'Rest! void' && /\bbut\s+void\s+is\b/i.test(a.code),
                    lines: [grace("Right words, on the wrong line. The first cast has something to give back. It's the second one that gives back nothing.")],
                },
                {
                    case: 'the casts swapped',
                    when: a => lines(a).join(' ') === 'Keep going! Rest!',
                    lines: [hopper('They swapped places! Five hops first, and then two.')],
                },
                {
                    case: 'the nothing handled another way',
                    when: a => sameWords(a, CHEERED) && cheerUntouched(a.code) && !/\bbut\s+void\s+is\b/.test(a.code),
                    lines: [grace("That says the right thing. But this one's for trying `but void is`: put it after the second cast, with what to say instead.")],
                },
                {
                    // Played: the right words, used well, but `cheer` never gives back `void` anymore.
                    case: 'but void is inside cheer',
                    when: a => sameWords(a, CHEERED) && !cheerUntouched(a.code) && /\breturn\b.*\bbut\s+void\s+is\b/i.test(a.code),
                    lines: [grace('Those are the right words, but now `cheer` can never give back nothing. Put it back the way it was, and use them after the last cast instead.')],
                },
                {
                    case: 'cheer changed instead',
                    when: a => sameWords(a, CHEERED) && !cheerUntouched(a.code),
                    lines: [grace('That works, but `cheer` was meant to stay as it is. Say what to use at the last line instead.')],
                },
                {
                    case: 'cheer broken',
                    when: a => a.outcome === 'refused' && !markMissing(a) && !cheerIsAllThere(a.code),
                    lines: [grace('Something is different above the last line. Put it back the way it was, and change only the last one.')],
                },
                {
                    case: 'but void is in the wrong place',
                    when: a => a.outcome === 'refused' && !markMissing(a) && /^\s*But\b|,\s*but\b|\botherwise\b/im.test(a.code),
                    lines: [grace("It's all one instruction: `State cast cheer on (2) but void is`, then the words, then the period.")],
                },
                {
                    case: 'but void is, and something else wrong',
                    when: a => a.outcome === 'refused' && !markMissing(a) && /\bbut\b/i.test(lineNamed(a)),
                    lines: [grace('Nearly! The whole line is `State cast cheer on (2) but void is`, then the words, then the period.')],
                },
            ],
            success: [hopper('Keep going! I will!')],
        },

        { kind: 'find', entries: ['but-void-is'] },

        // ── Beat 5: a blank page, with the two casts written ────────────────────────────────
        // Grace writes the two casts before she says they are there (as the blank pages are emptied first).
        { kind: 'write', who: 'grace', code: HOP_CALLS },
        {
            kind: 'say', lines: [
                hopper('Last one, friend! Write me a function called `hop`. Give it a number, and it says that many hops, from "Hop 1!". It doesn\'t give anything back.'),
                grace('The two casts at the bottom are already there. Write `hop` above them.'),
            ],
        },
        {
            kind: 'exercise',
            task: 'Write a function called `hop` above the two casts. Given a number, it says that many hops, from "Hop 1!", and gives nothing back.',
            goal: FIVE_HOPS,
            done: a => sameWords(a, FIVE_HOPS) && hopIsAVoidFunction(a.code) && loops(a.code) && !typesOut(a.code, FIVE_HOPS),
            hints: [
                [grace('It starts `Bind void to hop, given (the number times):`')],
                [hopper("Inside, it's the hop counter from lesson 6. But stop at `times`, not at 3!")],
                [grace('Here it is. Type it yourself:',
                    'Bind void to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nDone.')],
            ],
            reactions: [
                {
                    case: 'Bind number to hop',
                    when: a => refusedSaying(a, "'hop' is declared to give back a"),
                    lines: [grace("`hop` doesn't give anything back. That's `void`.")],
                },
                {
                    case: 'State in front of the cast',
                    when: a => refusedSaying(a, "'hop' gives nothing back"),
                    lines: [hopper('`hop` says its own hops! Cast it on its own line, no `State`.')],
                },
                {
                    case: 'always three hops',
                    when: a => lines(a).join(' ') === 'Hop 1! Hop 2! Hop 3! Hop 1! Hop 2! Hop 3!',
                    lines: [hopper("That's always three! `hop` is *given* a number, so hop that many.")],
                },
                {
                    case: 'only one Done',
                    when: a => refusedSaying(a, "this 'Bind' opens a block, and the file ended"),
                    lines: [hopper('Two colons, two `Done.`s: one for the loop, one for the function.')],
                },
                {
                    case: 'the hops by hand',
                    when: a => sameWords(a, FIVE_HOPS) && !hopIsAVoidFunction(a.code),
                    lines: [grace('Right lines, but the task was `hop`. Put it in a `Bind`.')],
                },
                {
                    case: 'hop without a loop',
                    when: a => sameWords(a, FIVE_HOPS) && hopIsAVoidFunction(a.code) && !loops(a.code),
                    lines: [grace("Right hops, for three and for two. But ask `hop` for ten, and it can't get there. Count up to the number it's given, with a loop.")],
                },
                {
                    // A loop only for the fourth and on: right for three and two, and wrong for one (play-tested).
                    case: 'the first hops written out',
                    when: a => sameWords(a, FIVE_HOPS) && hopIsAVoidFunction(a.code) && typesOut(a.code, FIVE_HOPS),
                    lines: [grace("Right hops, for three and for two. But ask `hop` for one, and it says the ones you wrote out, too. Let the loop say all of them, with a hole for the number.")],
                },
                {
                    case: 'one hop each',
                    when: a => lines(a).join(' ') === 'Hop 3! Hop 2!' && !loops(a.code),
                    lines: [hopper("That's only one hop each time! Count up from one, with a loop, like my hop counter.")],
                },
                {
                    case: 'the State after the loop',
                    when: a => lines(a).join(' ') === 'Hop 3! Hop 2!',
                    lines: [hopper('That only says the *last* hop! The `State` goes inside the loop, above its `Done.`')],
                },
                {
                    case: 'hop counts from zero',
                    when: a => words(lines(a)[0] ?? '') === 'hop 0',
                    lines: [hopper('Hop zero? Count the hop before you say it.')],
                },
                {
                    case: 'the hops count down',
                    when: a => lines(a).join(' ') === 'Hop 3! Hop 2! Hop 1! Hop 2! Hop 1!',
                    lines: [hopper("You're counting down! That's for rockets. Hops go up, from one.")],
                },
                {
                    case: 'a Return in a void function',
                    when: a => refusedSaying(a, 'this function is declared void'),
                    lines: [grace("`hop` gives nothing back, so it doesn't need a `Return`. Take that line out.")],
                },
                {
                    case: 'the count outside hop',
                    when: a => refusedSaying(a, 'is a top-level value'),
                    lines: [grace('`hop` can\'t see what\'s outside it. Move that `Define` inside, under the `Bind` line.')],
                },
                {
                    case: 'nothing said about what it gives back',
                    when: a => refusedSaying(a, "expected 'to', but found the mark") && /^\s*Bind\b/i.test(lineNamed(a)),
                    lines: [grace('First what it gives back, then its name: `Bind void to hop`.')],
                },
                {
                    case: 'For each in a number',
                    when: a => refusedSaying(a, 'is a number, not a series'),
                    lines: [grace('What `hop` is given is one number, so there\'s nothing in it to go through. Count up to it with `While`.')],
                },
                {
                    case: 'times never given',
                    when: a => refusedSaying(a, "'times' isn't defined"),
                    lines: [grace('`hop` has to say what it needs: `given (the number times)`.')],
                },
            ],
            success: [
                hopper('Three hops, then two! Every bit of it yours.'),
                grace("A function, a variable, a loop, and nothing given back. Everything you've learned, in one. Well done, friend."),
            ],
        },

        // ── Before the lesson ends ──────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('Maria, can I ask you something?'),
                maria('You just did.'),
                hopper('Another thing, then. Grace and I want to be *real*. How do we get there?'),
                maria("You'll find your way out through the garden."),
                hopper("The garden? That's where the farmer is!"),
                grace('Good little rabbits never go in the garden, Maria.'),
                hopper('Not if they wanna keep their ears...'),
            ],
        },
        // And says nothing.
        { kind: 'rest' },

        // ── The way in: a cutscene, and then the map (tutorial/garden-1-way-in-draft.md) ──────
        // Nothing to type and nothing to answer. Nobody says what the open gate means.
        // ★ They look for a way IN, and find it here. While Hopper looked for a way out, he set off a search that
        // no garden lesson ever went on with.
        { kind: 'leave', who: 'hopper' },
        { kind: 'leave', who: 'grace' },
        { kind: 'leave', who: 'maria' },
        { kind: 'ground', scene: 'wall' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper('There it is. The garden wall.'),
                grace("Ten hops away, and we've never once gone to look."),
                hopper("If there's a way *in,* it'll be a hole. It's *always* a hole."),
            ],
        },
        // Hopper hops along the wall, nose to the stones.
        { kind: 'to-gate', who: 'hopper' },
        {
            kind: 'say', lines: [
                hopper('Stone. Stone. Gate. Stone.'),
                hopper('No hole. Not one!'),
                grace('Hopper. What was the third one?'),
                hopper("The third one? That's just the gate."),
                grace('...'),
                hopper('...Oh.'),
            ],
        },
        // One paw on it.
        { kind: 'open-gate' },
        {
            kind: 'say', lines: [
                hopper("It's open."),
                grace('Was it open yesterday?'),
                hopper('I never looked.'),
                grace('Stay close, friend.'),
            ],
        },
        { kind: 'through' },
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                whisper(hopper('Is it safe?')),
                grace("It's big."),
                hopper('Where do we *go* first?'),
                grace("Let's ask our friend."),
            ],
        },
        { kind: 'map' },
    ],
};
