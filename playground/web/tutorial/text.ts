// Text: a place in the garden, by the farmer's shed. The words are tutorial/garden-5-text-draft.md's;
// change them there first, then here.
//
// ★ Text can be reached straight from lesson 9, so nothing here leans on another garden lesson. It
// leans on lesson 7's series, and on nothing else but texts and variables.
//
// ★ No numbers and no void: a first version read an hour out of a note, and the player had to say
// what a missing number was worth, which had nothing to do with cutting and joining. Turning text
// into a number belongs where somebody really can type "soon": Reading input.

import { lineNamed, outputLines, sameWords, typesOut, withoutTexts } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
/** What it printed, as one line. */
const said = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output).join(' ') : '';
/** A word of the code, outside its texts. */
const uses = (a: Attempt, word: RegExp) => word.test(withoutTexts(a.code));
/** Refused, with `slip` in the line Cufet's message names: a variable may be called `cut`, or `join`. */
const slipThere = (a: Attempt, slip: RegExp) => a.outcome === 'refused' && slip.test(withoutTexts(lineNamed(a)).replace(/\b(Define|of|in|as|State)\s+(?:the\s+)?(?:cut|join)\b(?=\s*(?:as\b|[.,)]))/gi, '$1 it'));

const SIGN = 'Define sign as "Do not feed the rabbits.".';
const CUT = `${SIGN}\nDefine pieces as sign split by "not ".`;
const GOAL = ['Do feed the rabbits.'];

/**
 * ⚠ Not judged on its words only: that can't see the two spaces cutting at `"not"` leaves, and takes
 * `(Do , feed the rabbits.)`, the pieces said as a series, for the sign.
 */
const saysIt = (a: Attempt) => a.outcome === 'ran' && outputLines(a.output).length === 1 && /^do feed the rabbits\.?$/i.test(said(a).trim());
/**
 * The words come out of `sign`: it still says what it said, it is used after the line that defines
 * it, and no piece of it is typed in again. (`replace "not feed" with "feed"` names a word on purpose.)
 */
const comesFromTheSign = (code: string) => {
    const rest = code.replace(/\bDefine\s+(?:the\s+)?(?:text\s+)?sign\s+as\s+"Do not feed the rabbits\.?"/i, '');
    return rest !== code && /\bsign\b/i.test(rest) && !typesOut(code, GOAL)
        && (/\breplace\b/i.test(rest) || !typedTexts(rest).some(typed => /\b(?:do|feed|rabbits)\b/i.test(typed)));
};
/** What the player typed in quote marks, without the holes. */
const typedTexts = (code: string) => (code.match(/"[^"\n]*"/g) ?? []).map(typed => typed.replace(/\{[^{}]*\}/g, ' '));
/** Cut at the word, or swapped for nothing: the task is about `not`, and splitting at every space never mentions it (play-tested). */
const cutsTheWord = (code: string) => typedTexts(code.replace(/\bsign\s+as\s+"[^"\n]*"/i, '')).some(typed => /\bnot\b/i.test(typed));
const right = (a: Attempt) => saysIt(a) && comesFromTheSign(a.code) && cutsTheWord(a.code);

export const text: Lesson = {
    place: 'text',
    title: 'Text',
    steps: [
        // By the farmer's shed, at dusk. A wooden sign stands between the rabbits.
        { kind: 'ground', scene: 'garden' },
        { kind: 'sign', is: 'whole' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper("Grace! There's a sign, and it's about *us*!"),
                grace('What does it say?'),
                hopper('I only read the end. It says `rabbits`!'),
                grace('It says "Do not feed the rabbits."'),
                hopper('...I liked it better before.'),
            ],
        },

        // ── Beat 1: taking it apart ─────────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${SIGN}\nDefine words as sign split by " ".\nState the second of words.` },
        { kind: 'say', lines: [grace("Let's take it one word at a time. What will this say, friend?")] },
        {
            kind: 'predict',
            options: ['`not`', '`Do not`', '`o`'],
            correct: 0,
            reactions: [
                [hopper("That's the one! That's the word that's in the way!")],
                [grace("Those are the first two. `the second of words` is only one of them.")],
                [grace("That's the second *letter*. We cut the sign at its spaces, so the pieces are whole words.")],
            ],
            after: [
                grace('`split by " "` cuts a text everywhere there is a space, and gives you the pieces as a series.'),
            ],
        },

        // ── Beat 2: what you cut at is gone ─────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('What if we cut it at that word, instead of at the spaces?')] },
        { kind: 'write', who: 'hopper', code: `${CUT}\nFor each piece in pieces, repeat:\n    State piece.\nDone.` },
        { kind: 'say', lines: [hopper('Two pieces! What will each one say?')] },
        {
            kind: 'predict-lines',
            slots: 2,
            // A wrong guess is never a fail. Running it shows the answer.
            right: [],
            wrong: [[], []],
            after: [
                grace("You can cut at any text you like. Whatever you cut at is gone, so `not` isn't in either piece."),
            ],
        },

        { kind: 'find', entries: ['split-by'] },

        // Hopper does it to the real sign.
        { kind: 'sign', is: 'bitten' },
        {
            kind: 'say', lines: [
                grace('Hopper! Not the *real* one!'),
                hopper('Mmf. It was only one word.'),
                grace("Well, now there's a hole in it. The two pieces have to go back together."),
            ],
        },

        // ── Beat 3: putting two together ────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: 'Define left as "sun".\nDefine right as "flower".\nState left joined to right.' },
        { kind: 'say', lines: [grace("Let's try it on something small first. What will this one say?")] },
        {
            kind: 'predict',
            options: ['`sunflower`', '`sun flower`', '`left joined to right`'],
            correct: 0,
            reactions: [
                [hopper('A whole sunflower!')],
                [grace("`joined to` doesn't add a space. The two go right up against each other.")],
                [hopper("Those are the names of the pieces! It says what's *in* them.")],
            ],
            after: [
                grace('A hole puts something inside a sentence. `joined to` puts two texts together, end to end, and adds nothing of its own.'),
            ],
        },

        { kind: 'find', entries: ['joined-to'] },

        // ── Beat 4: the sign ────────────────────────────────────────────────────────────────
        // ★ The rabbits need it: the sign has a hole in it, and what the program prints is what
        // Hopper makes it say.
        { kind: 'write', who: 'grace', code: SIGN },
        {
            kind: 'say', lines: [
                grace('Now the sign. Cut out `not`, friend, and join what is left.'),
                hopper("You work out what it says, and I'll do the carpentry!"),
            ],
        },
        {
            kind: 'exercise',
            task: 'Cut `sign` at the word `not`, and join the two pieces that are left.',
            goal: GOAL,
            done: right,
            hints: [
                [grace('Two more lines: split the sign into two pieces, then say the first one joined to the second.')],
                [hopper('Cut it just like I did: `sign split by "not "`! And the pieces are `the first of pieces` and `the second of pieces`.')],
                [grace('Here it is. Type it yourself:',
                    `${CUT}\nState the first of pieces joined to the second of pieces.`)],
            ],
            reactions: [
                {
                    case: 'replaced by nothing',
                    when: a => right(a) && uses(a, /\breplace\b/i),
                    lines: [grace("You swapped the word for nothing at all. That's another way to do it!")],
                    done: true,
                },
                {
                    case: 'two holes side by side',
                    when: a => right(a) && /"\s*\{[^{}"]+\}\s*\{[^{}"]+\}\s*"/.test(a.code),
                    lines: [grace('Two holes, side by side. That works too!')],
                    done: true,
                },
                {
                    case: 'cut in the middle of the sentence',
                    when: a => refusedSaying(a, "expected '.', but found the word 'split'"),
                    lines: [grace('Cut the sign on a line of its own first, and give the pieces a name: `Define pieces as sign split by "not ".`')],
                },
                {
                    case: 'split in front of the sign',
                    when: a => refusedSaying(a, "but found the word 'split'") && !refusedSaying(a, "expected 'as'"),
                    lines: [hopper('The sign goes first! `sign split by "not "`.')],
                },
                {
                    case: 'another word for split by',
                    when: a => slipThere(a, /\bcut\b|\bsplit\s+(?!by\b)/i),
                    lines: [grace('The words for cutting are `split by`.')],
                },
                {
                    case: 'not without quote marks',
                    when: a => refusedSaying(a, "but found the word 'not'"),
                    lines: [hopper('What you cut at is text, so it needs quote marks: `"not "`!')],
                },
                {
                    case: 'Remove from the sign',
                    when: a => slipThere(a, /\bremove\b.*\bsign\b/i),
                    lines: [grace("The sign is one long text, and `Remove` can't take a word out of that. Cut it at `\"not \"`, and join the pieces.")],
                },
                {
                    case: 'a piece of the uncut sign',
                    when: a => refusedSaying(a, 'is a text, not a series'),
                    lines: [grace('The sign is still one long text. Cut it into pieces first: `sign split by "not "`.')],
                },
                {
                    case: "a piece with 's",
                    when: a => refusedSaying(a, "has no fields for 's to read"),
                    lines: [grace('Ask for a piece by its place: `the first of pieces`.')],
                },
                {
                    case: 'plus for joined to',
                    when: a => refusedSaying(a, 'arithmetic requires numbers on both sides'),
                    lines: [grace('`+` is for numbers. To put two texts together, use `joined to`.')],
                },
                {
                    case: 'and for joined to',
                    when: a => refusedSaying(a, "'and' needs both sides"),
                    lines: [grace("`and` doesn't put texts together. `joined to` does.")],
                },
                {
                    case: 'join in front',
                    when: a => slipThere(a, /\bjoin\b/i),
                    lines: [hopper("It's `joined to`, and it goes in the middle! One piece, `joined to`, the other piece.")],
                },
                {
                    case: 'joined to in front',
                    when: a => refusedSaying(a, "found the word 'joined'") && !refusedSaying(a, "expected 'becomes'"),
                    lines: [hopper('`joined to` goes in the middle! One piece before it and the other piece after, all on one line.')],
                },
                {
                    case: 'joined, and nobody says it',
                    when: a => refusedSaying(a, "expected 'becomes', but found the word 'joined'"),
                    lines: [hopper('They go together, but nobody *says* it! Put `State` in front.')],
                },
                {
                    case: 'joined with no to',
                    when: a => refusedSaying(a, "expected 'to'") && uses(a, /\bjoined\b/i),
                    lines: [hopper("It's `joined to`! One piece goes before it, and the other piece goes after.")],
                },
                {
                    case: 'joining the whole series',
                    when: a => refusedSaying(a, 'you can only join text to text'),
                    lines: [grace("`joined to` wants one text on each side, and a sign you've cut is a series. Take the pieces out of it: `the first of pieces`, and `the second of pieces`.")],
                },
                {
                    case: 'nothing was cut',
                    when: a => a.outcome === 'ran' && /There's no item \d+ — '[^']+' has 1 item\b/.test(a.output),
                    lines: [grace("There's only one piece, so nothing was cut. What you cut at has to match the sign exactly, small letters and all: `\"not \"`.")],
                },
                {
                    case: 'a piece too far',
                    when: a => a.outcome === 'ran' && /There's no item \d+ — /.test(a.output),
                    lines: [hopper("There aren't that many pieces! Just a first one and a second one.")],
                },
                {
                    case: 'the pieces, not joined',
                    when: a => /^\(Do\b/.test(said(a)),
                    lines: [hopper("Those are the pieces! Now join them: the first one `joined to` the second one.")],
                },
                {
                    case: 'a piece on each line',
                    when: a => a.outcome === 'ran' && outputLines(a.output).length === 2 && sameWords({ ...a, output: said(a) }, GOAL),
                    lines: [grace("Both pieces are there, on two lines. A sign wants them in one: use `joined to`.")],
                },
                {
                    case: 'two spaces in the sign',
                    when: a => /\bDo {2,}feed\b/.test(said(a)),
                    lines: [grace('Look closely: there are two spaces where `not` was. Cut at `"not "`, with a space after it, and one of them goes too.')],
                },
                {
                    case: 'no space in the sign',
                    when: a => /\bDofeed\b/i.test(said(a)),
                    lines: [hopper('`Dofeed`? Both spaces got cut out! Cut at `"not "`, and the space after `Do` stays.')],
                },
                {
                    case: 'every space gone',
                    when: a => /\bDofeedtherabbits\b/i.test(said(a)),
                    lines: [grace('Cutting at `" "` takes every space out, and `joined to` puts none back. Cut at `"not "` instead, and there are only two pieces to join.')],
                },
                {
                    case: 'the sign said twice',
                    when: a => a.outcome === 'ran' && outputLines(a.output).length > 1 && outputLines(a.output).every(line => line === GOAL[0]),
                    lines: [grace("That's what it should say! Once is enough, though.")],
                },
                {
                    case: 'back to front',
                    when: a => a.outcome === 'ran' && outputLines(a.output).length === 1 && /\brabbits\.? *Do\b/.test(said(a)),
                    lines: [hopper("That's back to front! The first piece goes first.")],
                },
                {
                    case: 'the sign as it was',
                    when: a => /\bnot\b/.test(said(a)),
                    lines: [hopper("It still says `not`! That's the word I *ate*.")],
                },
                {
                    case: 'only one piece',
                    when: a => sameWords(a, ['Do']) || sameWords(a, ['feed the rabbits']),
                    lines: [hopper("That's one piece! Now put the other one with it, using `joined to`.")],
                },
                {
                    case: 'cut at every space',
                    when: a => saysIt(a) && comesFromTheSign(a.code) && !cutsTheWord(a.code),
                    lines: [grace("Right words, and they all came out of the sign! But that's a lot of pieces. Cut it at the one word that's in the way, `not`, and there are only two to join.")],
                },
                {
                    case: 'half the sign typed again',
                    when: a => saysIt(a) && !comesFromTheSign(a.code) && !typesOut(a.code, GOAL) && /\b(?:first|second|last)\s+of\b/i.test(a.code),
                    lines: [grace('Half of that came out of the sign, and you typed the other half. Let both halves come from `pieces`.')],
                },
                {
                    case: 'the sign typed again',
                    when: a => saysIt(a) && !comesFromTheSign(a.code),
                    lines: [grace("Right words! But you typed them yourself. Cut them out of `sign`, and let Cufet join them.")],
                },
            ],
            success: [hopper('`Do feed the rabbits.` Coming right up!')],
        },

        // He pushes the two halves together.
        { kind: 'sign', is: 'mended' },
        {
            kind: 'say', lines: [
                hopper('*Much* better.'),
                grace('You took a sign apart, left out one word, and put it back together.'),
            ],
        },

        // ── Before it ends ──────────────────────────────────────────────────────────────────
        // ★ Nobody puts up a sign like that unless somebody has been feeding them. Hopper gets as far
        // as being jealous, and nobody says the rest.
        {
            kind: 'say', lines: [
                hopper('Now we just wait for somebody to feed us!'),
                grace('Nobody has ever fed us, Hopper.'),
                hopper("Then who's the sign for?"),
                hopper('...Are they feeding *other rabbits*?'),
            ],
        },
        { kind: 'map' },
    ],
};
