// Failure: a place in the garden, at dusk. The words are tutorial/garden-9-failure-draft.md's; change
// them there first, then here.
//
// ★ Reached from Objects, but nothing here needs it, or anything its story said. It leans on lesson
// 7's series and `For each`, on lesson 8's functions, and on lesson 9's `but void is`.
//
// ★ The last place Hopper tries has a burrow in it already, and nothing says so until the rabbits see
// it: the reason a dig failed is what tells them where to go. A stand-in (`but on failure 0`) loses it.

import { inCaseOfFailure, lineNamed, outputLines, sameWords, withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const saidLines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];
/** What it printed, as one line, words only. */
const said = (a: Attempt) => saidLines(a).map(words).join(' / ');

/** Hopper's digging, before he has been round to the last two places. */
const DIG_ONE = 'Bind number or failure to dig, given (the text spot):\n'
    + '    If spot is "by the wall", return a failure "too many stones".\n'
    + '    Return 20.\n'
    + 'Done.\n';
const DIG = 'Bind number or failure to dig, given (the text spot):\n'
    + '    If spot is "by the wall", return a failure "too many stones".\n'
    + '    If spot is "by the oak", return a failure "too many roots".\n'
    + '    If spot is "under the hedge", return a failure "somebody lives there".\n'
    + '    Return 20.\n'
    + 'Done.';
const SPOTS = 'Define spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").';
const GOAL = ['by the wall: too many stones', 'by the gate: 20 minutes', 'by the oak: too many roots', 'under the hedge: somebody lives there'];

/** `code`, however it is spaced and indented. */
const spacedAnyhow = (code: string) =>
    new RegExp(code.split(/\s+/).map(word => word.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('\\s+'));
const DIG_AS_WRITTEN = spacedAnyhow(DIG);
const SPOTS_AS_WRITTEN = new RegExp(spacedAnyhow(SPOTS).source.replace('series\\s+', 'series\\s+(?:of\\s+texts?\\s+)?'));
/** `dig` and the places, still as Hopper wrote them down. */
const asWritten = (code: string) => DIG_AS_WRITTEN.test(code) && SPOTS_AS_WRITTEN.test(code);
/** What the player wrote, without Hopper's lines above it. */
const added = (code: string) => asWritten(code)
    ? code.replace(DIG_AS_WRITTEN, '').replace(SPOTS_AS_WRITTEN, '')
    : code.replace(/[\s\S]*\bDefine\s+(?:the\s+)?spots\b[^.]*\./i, '');
/** `code` with its texts taken out, and what is in their holes left in. */
const withoutWords = (code: string) => code.replace(/"[^"\n]*"/g, text => ` ${(text.match(/\{[^}]*\}/g) ?? []).join(' ')} `);
const loops = (code: string) => /(?:^|[.:])\s*(?:For\s+each|While|Repeat)\b/im.test(code);
const tries = (code: string) => /^\s*Try\s+to\b/im.test(code);
const asksWhy = (code: string) => /\bmessage\s+of\b|\bfailure's\s+message\b/i.test(withoutWords(code));
/** A place, its minutes or its reason is typed into what the player wrote: they did the work. */
const workedOutByHand = (code: string) =>
    /\b20\b|\b(?:stones|roots|somebody|wall|gate|oak|hedge)\b/i.test(added(code));
/** Which half of the work was typed in: the minutes, or the reasons. */
const typedMinutes = (code: string) => /\b20\b/.test(added(code));
const typedReasons = (code: string) => /\b(?:stones|roots|somebody)\b/i.test(added(code));
const castsDig = (code: string) => /\bcast\s+dig\s+on\b/i.test(withoutWords(added(code)));
/** With Hopper's lines as they were and nothing typed in, a reason can only have come out of a failure. */
const asksDig = (a: Attempt) => asWritten(a.code) && loops(added(a.code)) && !workedOutByHand(a.code);

export const failure: Lesson = {
    place: 'failure',
    title: 'Failure',
    steps: [
        // In the garden, at dusk.
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                grace("I felt a drop on my ear. It's going to rain, Hopper."),
                hopper("Then let's dig a burrow to sit in! I tried by the gate. That's twenty minutes."),
                grace('And by the wall?'),
                hopper("Can't be done. Too many *stones!*"),
                grace("So when you dig, I get a number of minutes, or I get the reason you couldn't. I'll write that down."),
            ],
        },

        // ── Beat 1: a stand-in ──────────────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${DIG_ONE}State cast dig on ("by the wall") but on failure 0.` },
        {
            kind: 'say', lines: [
                grace('`number or failure` means `dig` gives back a number, or a **failure**, with a reason in it.'),
                grace('What will it say for the wall, friend?'),
            ],
        },
        {
            kind: 'predict',
            options: ['`0`', '`too many stones`', '`20`'],
            correct: 0,
            reactions: [
                [hopper("*Zero* minutes! I'm the fastest digger there is!")],
                [grace("That's the reason it failed. But the last line says what to use if it fails, and that's `0`.")],
                [grace("That's for a place where he *can* dig. By the wall, it gives back a failure before it gets that far.")],
            ],
            after: [
                grace('`but on failure` works like `but void is`: it says what to use instead.'),
                hopper("But it isn't zero minutes. It can't be done at all, and now nobody can tell!"),
            ],
        },

        { kind: 'find', entries: ['failure', 'but-on-failure'] },

        // ── Beat 2: one thing or the other ──────────────────────────────────────────────────
        { kind: 'say', lines: [grace("Cufet won't let you ignore a failure, either. A program that casts `dig` has to say what happens if it fails. Here's another way to do that.")] },
        {
            kind: 'write', who: 'grace',
            code: `${DIG_ONE}Try to:\n    State cast dig on ("by the wall").\n    State "Start digging!".\nDone.\nIn case of failure:\n    State "Can't dig there.".\nDone.`,
        },
        { kind: 'say', lines: [hopper('What will this one say?')] },
        {
            kind: 'predict',
            options: ["`Can't dig there.`", "`Start digging!`, then `Can't dig there.`", '`Start digging!`'],
            correct: 0,
            reactions: [
                [hopper('It never got as far as "Start digging!" That\'s good. My paws are *sore*.')],
                [grace("As soon as something in a `Try` fails, the rest of it is skipped. So it never gets to \"Start digging!\"")],
                [grace("That's what it would say by the gate. By the wall `dig` fails, so the rest of the `Try` is skipped.")],
            ],
            after: [
                grace('It goes straight to `In case of failure`. And when nothing fails, that part is skipped instead.'),
            ],
        },

        // ── Beat 3: the reason ──────────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('I told you *why* I can\'t dig there, too! The reason\'s still in there. Watch!')] },
        {
            kind: 'write', who: 'hopper',
            code: `${DIG_ONE}Try to:\n    State cast dig on ("by the wall").\n    State "Start digging!".\nDone.\nIn case of failure:\n    State "Can't dig there: {the message of the failure}.".\nDone.`,
        },
        { kind: 'say', lines: [hopper('What will it say now?')] },
        {
            kind: 'predict-lines',
            slots: 1,
            // A wrong guess is never a fail. Running it shows the answer.
            right: [],
            wrong: [[]],
            after: [
                grace('The words after `return a failure` are its **message**. Inside `In case of failure`, you can ask for it.'),
            ],
        },

        { kind: 'find', entries: ['try'] },

        // ── Beat 4: a Try round the whole loop ──────────────────────────────────────────────
        { kind: 'say', lines: [hopper("Let's do both places at once!")] },
        {
            kind: 'write', who: 'hopper',
            code: `${DIG_ONE}Define spots as a series with ("by the wall", "by the gate").\nTry to:\n    For each spot in spots, repeat:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.`,
        },
        { kind: 'say', lines: [hopper("First the wall, then the gate. Bet you can't guess what it says!")] },
        {
            kind: 'predict',
            options: ['`too many stones`', '`too many stones`, then `by the gate: 20 minutes`', '`by the gate: 20 minutes`'],
            correct: 0,
            reactions: [
                [hopper('You guessed! It never even *tried* the gate!')],
                [grace("It looks that way! But the wall comes first, and it fails. That skips the rest of the `Try`, and the gate is in there.")],
                [grace('The wall comes first, and it fails. That skips the rest of the `Try`, and the gate is in there.')],
            ],
            after: [
                grace('The whole loop is inside one `Try`. So one failure ends all of it.'),
                hopper('Then give every place a `Try` of its *own!*'),
            ],
        },

        // ── Beat 5: every place (Make) ──────────────────────────────────────────────────────
        // ★ The rabbits need it: what the program prints is where they can get out of the rain.
        { kind: 'say', lines: [hopper("I'll go and try some more places!")] },
        { kind: 'leave', who: 'hopper' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'write', who: 'hopper', code: `${DIG}\n${SPOTS}` },
        {
            kind: 'say', lines: [
                hopper("*Phew!* Four places. I wrote down how every one of them went."),
                grace('Where can we dig, friend? And where we can\'t, say *why*. Quick, I felt another drop!'),
            ],
        },
        {
            kind: 'exercise',
            task: 'Go through `spots`, and try to dig at each one. Say how many minutes it takes. If it fails, say the reason.',
            goal: GOAL,
            done: a => sameWords(a, GOAL) && asksDig(a),
            hints: [
                [grace('Every place needs a `Try` of its own. So the `Try to:` and its `In case of failure:` both go inside the `For each`.')],
                [hopper('Use holes! `"{spot}: {cast dig on (spot)} minutes"` for when it works, and `"{spot}: {the message of the failure}"` for when it doesn\'t.')],
                [grace("Here it is. Type it yourself, under Hopper's lines:",
                    'For each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.')],
            ],
            reactions: [
                {
                    // `Can't dig by the wall: too many stones`.
                    case: 'the same thing in other words',
                    when: a => !sameWords(a, GOAL) && saidLines(a).length === GOAL.length && asksDig(a)
                        && GOAL.every((line, i) => line.split(': ').every(part => ` ${words(saidLines(a)[i]!)} `.includes(` ${words(part)} `))),
                    lines: [grace('In your own words, too! And I can still tell what went wrong, and where.')],
                    done: true,
                },
                // Handling it at all
                {
                    case: 'exception for failure',
                    when: a => a.outcome === 'refused' && /\bIn\s+case\s+of\s+(?:an?\s+)?(?:exception|error)/i.test(a.code) && !/\bIn\s+(?:the\s+)?case\s+of\s+(?:an?\s+|the\s+)?failure\b/i.test(a.code),
                    lines: [grace("That's for another kind of trouble. What `dig` gives back is a failure, so it's `In case of failure:`.")],
                },
                {
                    // `throw "too many stones".`: another language's way of saying what `dig` says with `return a failure`.
                    case: 'a failure thrown',
                    when: a => a.outcome === 'refused' && /\b(?:throw|raise)\b/i.test(withoutTexts(added(a.code))),
                    lines: [hopper("`dig` says when it fails, all by itself! Ask it in a `Try to:`, and say why in `In case of failure:`.")],
                },
                {
                    case: 'another word for In case of failure',
                    // `Try:` with an `Except failure:` under it: Cufet stops at the `Except`, before it minds the `to`.
                    when: a => a.outcome === 'refused' && (tries(a.code) || (/^\s*Try\b/im.test(a.code) && refusedSaying(a, "isn't a word Cufet knows to start a line with"))) && !/\bIn\s+(?:the\s+)?case\s+of\b/i.test(withoutTexts(a.code))
                        && /^\s*(?:On|If|When|Catch|Except|Otherwise|Else|But|In)\b[^\n]*$/im.test(withoutTexts(added(a.code)).replace(/^\s*If\s+(?:spot|the\s+spot)\b.*$/gim, '')),
                    lines: [hopper("The words are `In case of failure:`! They go right after the `Try`'s own `Done.`")],
                },
                {
                    case: 'a Try with no In case',
                    when: a => refusedSaying(a, "a 'Try' block must have at least one handler"),
                    lines: [grace('That tries, but it doesn\'t say what to do if it fails. After the `Try`\'s `Done.` comes `In case of failure:`, with a `Done.` of its own.')],
                },
                {
                    case: 'but void is for a failure',
                    when: a => refusedSaying(a, 'can fail — you must handle the failure') && /\bbut\s+void\s+is\b/i.test(a.code),
                    lines: [grace("`but void is` is for when nothing comes back. Something does come back here: a failure, with a reason in it. Use `Try to:` and `In case of failure:`.")],
                },
                {
                    // The user's: the `Try`'s own line copied into `In case of failure:`.
                    case: 'dig cast again in In case of failure',
                    when: a => refusedSaying(a, 'can fail here too'),
                    lines: [grace("Your `Try` is right! But inside `In case of failure:`, `dig` has failed already, and casting it again could fail again. Say why it failed instead: `the message of the failure`.")],
                },
                {
                    case: 'the failure not handled',
                    when: a => refusedSaying(a, 'can fail — you must handle the failure'),
                    lines: [grace('`dig` can fail, so you have to say what happens then. Put the line that casts it in a `Try to:`, with an `In case of failure:` after it.')],
                },
                {
                    case: 'asked with is a failure',
                    when: a => refusedSaying(a, "but found the word 'failure'") && /\bis\s+(?:not\s+)?(?:an?\s+)?failure\b/i.test(withoutTexts(a.code)),
                    lines: [grace("You can't ask it with an `If`. A `Try to:` does the asking: when something in it fails, `In case of failure:` is what happens.")],
                },
                {
                    case: 'passed off to nobody',
                    when: a => refusedSaying(a, "'or pass the failure off' hands the failure to whoever called"),
                    lines: [grace("There's nobody out here to pass it to. Deal with it yourself, with `Try to:` and `In case of failure:`.")],
                },
                {
                    case: 'words to stand in for a number',
                    when: a => refusedSaying(a, "the value after 'but on failure' is a text"),
                    lines: [grace("`dig` gives back a number, so only a number can stand in for it. And we'd still lose the reason! Use `Try to:` and `In case of failure:`.")],
                },
                {
                    case: 'the reason asked for without a Try',
                    when: a => refusedSaying(a, 'there is no failure here to speak of') || (refusedSaying(a, "'failure' isn't defined") && !tries(a.code)),
                    lines: [grace("There's only a failure to ask about inside `In case of failure:`, and that comes after a `Try to:`.")],
                },
                // The shape of the Try
                {
                    case: 'In case before the Try',
                    when: a => refusedSaying(a, "but found the word 'case'") && inCaseOfFailure(lineNamed(a)) && a.code.search(/^\s*In\s+case\b/im) < a.code.search(/^\s*Try\b/im),
                    lines: [hopper('The `Try to:` goes first! Then `In case of failure:`, for if it goes wrong.')],
                },
                {
                    case: 'more than one failure',
                    when: a => refusedSaying(a, "but found the word 'case'") && /\bcase\s+of\s+(?:the\s+)?(?:failures|failing|fail|the)\b/i.test(a.code),
                    lines: [hopper("It's `In case of failure:`, just the one!")],
                },
                {
                    case: 'In case with no Try at all',
                    when: a => refusedSaying(a, "but found the word 'case'") && !/^\s*Try\b/im.test(a.code) && inCaseOfFailure(lineNamed(a)),
                    lines: [grace("There's no `Try to:` for that to go with. The line that casts `dig` goes inside a `Try to:`, and `In case of failure:` comes after its `Done.`")],
                },
                {
                    case: 'no Done before In case',
                    when: a => refusedSaying(a, "but found the word 'case'") && inCaseOfFailure(lineNamed(a)),
                    lines: [grace("The `Try to:` needs its own `Done.`, just before `In case of failure:`.")],
                },
                {
                    case: 'Try without to',
                    when: a => refusedSaying(a, "expected 'to', but found") && /^\s*Try\b(?!\s+to\b)/im.test(a.code),
                    lines: [hopper("It's `Try to:`, with a `to`!")],
                },
                {
                    case: 'a name for the failure',
                    when: a => refusedSaying(a, "expected ':', but found") && /\bIn\s+case\s+of\s+(?:a\s+)?failure\s*(?:\(|as\b)/i.test(withoutTexts(a.code)),
                    lines: [grace("You don't have to name it. It's just `In case of failure:`, and in there it's always called `the failure`.")],
                },
                {
                    case: 'In case of failure without its colon',
                    when: a => (refusedSaying(a, "expected ':', but found") || refusedSaying(a, 'needs a colon at the end')) && /\bIn\s+case\s+of\s+(?:a\s+)?failure\b(?!\s*:)/i.test(withoutTexts(a.code)) && !/^\s*Try\s+to\b(?!\s*:)/im.test(a.code),
                    lines: [grace("`In case of failure:` ends with a colon, and what to do goes on the lines under it.")],
                },
                {
                    case: 'more on the line after Try to',
                    when: a => (refusedSaying(a, "expected ':', but found") || refusedSaying(a, 'needs a colon at the end')) && /^\s*Try\s+to\b(?!\s*:)/im.test(a.code),
                    lines: [grace('`Try to:` is a line of its own, and it ends with a colon. What to try goes on the lines under it.')],
                },
                {
                    case: 'three Dones, and one missing',
                    when: a => tries(a.code) && (refusedSaying(a, "and the file ended before its 'Done.'") || refusedSaying(a, "expected 'Done.', but the file ended")),
                    lines: [hopper('You need three of them! A `Done.` for the `Try`, one for `In case of failure`, and one for the loop.')],
                },
                {
                    case: 'four Dones',
                    when: a => tries(a.code) && refusedSaying(a, 'expected an instruction') && refusedSaying(a, "but found the word 'Done'"),
                    lines: [grace("There's one `Done.` too many. You need three: for the `Try`, for `In case of failure`, and for the loop.")],
                },
                // What is gone by then
                {
                    case: 'the spot gone with the loop',
                    when: a => refusedSaying(a, "'spot' was defined") && refusedSaying(a, 'inside a block that has ended'),
                    lines: [grace("There's no `spot` once the loop has ended, and your `In case of failure:` comes after it. Put the whole `Try` inside the `For each`.")],
                },
                {
                    case: 'the failure gone with its block',
                    when: a => refusedSaying(a, "'the failure' was defined"),
                    lines: [grace("The failure's gone after that `Done.` Ask for its message while you're still inside `In case of failure:`.")],
                },
                {
                    case: 'the minutes gone with the Try',
                    when: a => refusedSaying(a, "inside a 'Try' whose failure"),
                    lines: [grace("If the `Try` failed, that was never defined at all. Say it inside the `Try`, as soon as you have it.")],
                },
                // Getting the reason out
                {
                    case: 'the failure itself',
                    when: a => refusedSaying(a, "a failure can't go in a hole") || refusedSaying(a, "doesn't work on failures") || saidLines(a).some(line => line.includes('<failure>')),
                    lines: [hopper("That's the whole failure! You only want its words: `the message of the failure`.")],
                },
                {
                    case: 'message with no the',
                    when: a => a.outcome === 'refused' && /(?<!\bthe\s)\bmessage\s+of\b/i.test(withoutWords(a.code)) && refusedSaying(a, "but found the word 'of'"),
                    lines: [grace('It needs a `the` in front: `the message of the failure`.')],
                },
                {
                    case: 'the message of nothing',
                    when: a => refusedSaying(a, "'message' isn't defined"),
                    lines: [hopper('The message of *what?* Say all of it: `the message of the failure`!')],
                },
                {
                    case: 'another word for message',
                    when: a => refusedSaying(a, "a failure only has 'message'"),
                    lines: [grace("The words in a failure are called its `message`: `the message of the failure`.")],
                },
                // Asking dig
                {
                    case: 'the reason by another name',
                    when: a => a.outcome === 'refused' && /'(?:the )?(?:reason|problem|cause|why|error|trouble|explanation)' isn't defined/.test(a.output),
                    lines: [grace("In a failure, the reason is called its `message`. Ask for `the message of the failure`.")],
                },
                {
                    case: 'dig with no cast',
                    when: a => refusedSaying(a, "and a function runs with 'cast'"),
                    lines: [hopper('`dig` is a function, so it needs a `cast`: `cast dig on (spot)`!')],
                },
                {
                    case: 'cast dig without on',
                    when: a => a.outcome === 'refused' && /\bcast\s+dig\b(?!\s+on\b)/i.test(withoutWords(added(a.code))),
                    lines: [grace('The place goes after an `on`: `cast dig on (spot)`.')],
                },
                {
                    case: 'holes with no quote marks round them',
                    when: a => refusedSaying(a, "found the mark '{'") && withoutTexts(added(a.code)).includes('{'),
                    lines: [hopper('Holes only work inside quote marks! Put one at the start, and one at the end.')],
                },
                {
                    case: 'a hole left open',
                    when: a => refusedSaying(a, "this '{' never closes"),
                    lines: [grace('One of your holes has no `}` to end it.')],
                },
                {
                    case: 'all the places at once',
                    when: a => refusedSaying(a, 'you passed a series of text'),
                    lines: [hopper("I can't dig in four places at once! Go through `spots` with `For each`, and ask about one `spot`.")],
                },
                {
                    case: 'no loop through the places',
                    when: a => refusedSaying(a, "'spot' isn't defined") && !loops(added(a.code)),
                    lines: [grace("There's no `spot` yet. The loop makes one each time around: `For each spot in spots, repeat:`.")],
                },
                {
                    case: 'the place and the minutes, not in holes',
                    when: a => refusedSaying(a, 'you can only join text to text') || refusedSaying(a, 'arithmetic requires numbers on both sides')
                        || (refusedSaying(a, "expected '.', but found") && /^\s*State\s+(?:the\s+)?spot\b\s*[^.\s]/im.test(a.code)),
                    lines: [hopper('Put them both in holes, in one text! `"{spot}: {cast dig on (spot)} minutes"`.')],
                },
                {
                    case: 'dig changed, and refused',
                    when: a => refusedSaying(a, 'this function is declared to give back') && !asWritten(a.code),
                    lines: [grace("That's about `dig`, and Hopper's lines were right the way they were. Put them back, and write yours underneath.")],
                },
                // It ran
                {
                    case: 'nothing under the places',
                    when: a => a.outcome === 'ran' && said(a) === '' && asWritten(a.code) && added(a.code).trim() === '',
                    lines: [hopper("That's only what I wrote! Go through `spots`, underneath.")],
                },
                {
                    case: 'the digging changed',
                    when: a => a.outcome === 'ran' && !asWritten(a.code),
                    lines: [hopper("I dug all those holes *myself!* Put my lines back the way they were, and write yours underneath.")],
                },
                {
                    case: 'every place at once',
                    when: a => saidLines(a).some(line => line.startsWith('(by the wall')),
                    lines: [hopper("That's all of them at once! Go through them one at a time, and try to dig.")],
                },
                {
                    case: 'dug at the word spot',
                    when: a => a.outcome === 'ran' && /\bdig\s+on\s*\(?\s*"/i.test(added(a.code)) && loops(added(a.code)) && !sameWords(a, GOAL),
                    lines: [hopper('That digs at the same words every time! Give it the variable, with no quote marks: `cast dig on (spot)`.')],
                },
                {
                    case: 'stopped at the wall',
                    when: a => saidLines(a).length === 1 && /\btoo many stones$/.test(said(a)) && loops(added(a.code)),
                    lines: [hopper("It stopped at the wall, and never tried the rest! Put the `Try` *inside* the loop, so every place gets its own.")],
                },
                {
                    case: 'only the reasons typed in',
                    when: a => sameWords(a, GOAL) && loops(added(a.code)) && typedReasons(a.code) && !typedMinutes(a.code) && castsDig(a.code),
                    lines: [grace('Right words, and `dig` gave you the minutes! But you typed the reasons in yourself. Let the failure give you those.')],
                },
                {
                    case: 'only the minutes typed in',
                    when: a => sameWords(a, GOAL) && loops(added(a.code)) && typedMinutes(a.code) && !typedReasons(a.code) && asksWhy(added(a.code)),
                    lines: [grace('Right words, and the failure gave you the reasons! But you typed the minutes in yourself. Let `dig` give you those.')],
                },
                {
                    case: 'the reasons typed in',
                    when: a => sameWords(a, GOAL) && workedOutByHand(a.code) && loops(added(a.code)),
                    lines: [grace('Right words! But you typed them in yourself. Let `dig` give you the minutes, and let the failure give you the reason.')],
                },
                {
                    case: 'one place after another',
                    when: a => sameWords(a, GOAL) && !loops(added(a.code)),
                    lines: [grace("Right words! But he might try more places yet. Go through `spots` with `For each`, and it won't matter how many there are.")],
                },
                {
                    case: 'a stand-in for the reason',
                    when: a => a.outcome === 'ran' && /\bbut\s+on\s+failure\b/i.test(withoutWords(a.code)),
                    lines: [grace("That only puts something in its place, and we need to know *why* it failed. Use `Try to:` and `In case of failure:`.")],
                },
                {
                    case: 'the words of the digging',
                    when: a => saidLines(a).some(line => /\bthe message of\b|\bcast dig\b|\bspot\b/i.test(line)),
                    lines: [hopper('It only said the words! What it should work out goes in curly brackets, like `{spot}`.')],
                },
                {
                    case: 'the places on lines of their own',
                    when: a => /^by the wall \/ too many stones \/ by the gate \/ 20\b/.test(said(a)),
                    lines: [grace('Everything we need is there. Put each place on the same line as its answer, with holes: `"{spot}: {the message of the failure}"`.')],
                },
                {
                    case: 'the reason with no place',
                    when: a => saidLines(a).some(line => /^(?:too many stones|somebody lives there)$/.test(words(line))),
                    lines: [grace('Too many stones *where?* Say the `spot` first, on the same line: `"{spot}: {the message of the failure}"`.')],
                },
                {
                    case: 'the minutes with no place',
                    when: a => saidLines(a).some(line => /^20(?: minutes)?$/.test(words(line))),
                    lines: [grace('Twenty minutes *where?* Say the `spot` first, on the same line.')],
                },
                {
                    case: 'the gate left out',
                    when: a => said(a) === 'by the wall too many stones / by the oak too many roots / under the hedge somebody lives there',
                    lines: [hopper("Where's the gate? That one *worked!* Say how many minutes it takes, inside the `Try`.")],
                },
                {
                    case: 'the failures left out',
                    when: a => /^by the gate 20(?: minutes)?$/.test(said(a)),
                    lines: [grace("That's the one that worked. For the others, say the reason, inside `In case of failure:`.")],
                },
                {
                    case: 'twenty of what',
                    when: a => /\b20(?: \/|$)/.test(said(a)) && /\btoo many roots\b/.test(said(a)),
                    lines: [hopper('Twenty *what?* Put `minutes` after it!')],
                },
                {
                    case: 'only one minute',
                    when: a => /\b20 minute(?: \/|$)/.test(said(a)),
                    lines: [hopper("Twenty *minute?* It's `minutes`, with an `s`!")],
                },
                {
                    case: 'the places and more',
                    when: a => saidLines(a).length > GOAL.length && GOAL.every(line => saidLines(a).some(one => words(one) === words(line))),
                    lines: [grace('Everything we need is there, and then some. Say one line for each place.')],
                },
                {
                    case: 'where it failed, but not why',
                    when: a => a.outcome === 'ran' && tries(a.code) && !asksWhy(added(a.code)) && /\bby the gate 20\b/.test(said(a)),
                    lines: [grace("That's where we can't dig. But *why* can't we? Ask for `the message of the failure`.")],
                },
            ],
            success: [
                grace('Every place tried, friend, and a reason for each one that failed.'),
                grace("By the gate, then. That's twenty minutes."),
            ],
        },

        // It rains. One of the reasons turns out to be the way in.
        { kind: 'rain' },
        {
            kind: 'say', lines: [
                hopper("We don't *have* twenty minutes!"),
                grace('Hopper... *who* lives under the hedge?'),
                hopper('We do *now*.'),
            ],
        },
        { kind: 'leave', who: 'hopper' },
        { kind: 'leave', who: 'grace' },
        { kind: 'map' },
    ],
};
