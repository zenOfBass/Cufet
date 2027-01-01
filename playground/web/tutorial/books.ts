// Books: a place in the garden, at dusk. The words are tutorial/garden-8-books-draft.md's; change
// them there first, then here.
//
// ★ Reached from Text, and one day from Bits, so nothing here needs either, or anything their stories
// said. It leans on lesson 2's sums and on lesson 7's series and `For each`. `math's` is explained
// here: `'s` is first met in Objects, and a player may not have been there.

import { lineNamed, outputLines, sameWords, withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const saidLines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];
/** What it printed, as one line. A point stays a point: 2.5 is not 25, and `words` would make it `2 5`. */
const said = (a: Attempt) => saidLines(a).map(line => line.trim()).join(' / ');
/** Only the numbers it printed, whatever words are round them. */
const numbersSaid = (a: Attempt) => saidLines(a).map(line => (line.match(/\d+(?:\.\d+)?/g) ?? []).join(' ')).join(' / ');

const PILES = 'Define piles as a series with (10, 7, 13).';
const GOAL = ['3', '2', '4'];
const RIGHT = '3 / 2 / 4';

/** The farmer's piles, still as Grace wrote them down. */
const pilesAsWritten = (code: string) =>
    /\bDefine\s+(?:the\s+)?(?:series\s+of\s+numbers?\s+)?piles\s+as\s+a\s+series\s+(?:of\s+numbers?\s+)?with\s*\(\s*10\s*,\s*7\s*,\s*13\s*\)\s*\./i.test(code);
/** What the player wrote, without Grace's line above it. */
const added = (code: string) => code.replace(/\bDefine\s+(?:the\s+)?(?:series\s+of\s+numbers?\s+)?piles\b[^.]*\./i, '');
const loops = (code: string) => /(?:^|[.:])\s*(?:For\s+each|While|Repeat)\b/im.test(code);
const pullsTheBook = (code: string) => /^\s*Pull\s+(?:a\s+|the\s+)?books?\s+on\b[^\n]*\bmath\b/im.test(code);
/** `math's ceiling`, outside any quote marks but not outside a hole: `"{math's ceiling of (pile / 4)}"`. */
const usesCeiling = (code: string) => /'s\s+ceiling\b/i.test(code.replace(/"[^"\n]*"/g, text => (text.match(/\{[^}]*\}/g) ?? []).join(' ')));
/** Each time the book is asked about typed numbers and nothing else: `ceiling of (2.5)`, `round of (9 / 4)`. */
const askedAboutNumbers = (code: string) =>
    added(code).match(/'s\s+(?:ceiling|round|floor)\s+(?:of|on)\s*\([\d\s.+*\/()-]*\)/gi) ?? [];
/** A pile, a sum's answer or a number of trips is typed into what the player wrote: they did the work. */
const workedOutByHand = (code: string) =>
    /\((?:\s*\()?\s*(?:10|7|13)\b/.test(added(code)) || askedAboutNumbers(code).length > 0 || /\b(?:state|return|becomes)\s+"?(?:2|3)\b/i.test(added(code));
const asksTheBook = (a: Attempt) =>
    pilesAsWritten(a.code) && loops(added(a.code)) && usesCeiling(added(a.code)) && !workedOutByHand(a.code);

export const books: Lesson = {
    place: 'books',
    title: 'Books',
    steps: [
        // In the garden, at dusk.
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                grace("The farmer's left ten radishes on the path, Hopper."),
                hopper("Quick! Let's hide them under the hedge before the farmer comes back!"),
                grace('How many can you carry at once?'),
                hopper('*Mmf mmf mmf mmf!*'),
                grace('...He says four.'),
                grace('So how many trips is that?'),
            ],
        },

        // ── Beat 1: a sum that isn't an answer ──────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: 'State 10 / 4.' },
        { kind: 'say', lines: [grace('Ten radishes, four to a trip. What will it say, friend?')] },
        {
            kind: 'predict',
            options: ['`2.5`', '`2`', '`3`'],
            correct: 0,
            reactions: [
                [hopper('Two and a *half* trips?')],
                [grace('Two trips is only eight radishes. Cufet works it out exactly: two, and a half.')],
                [grace("Three trips is what it'll take! But `/` only divides, and that comes to two and a half.")],
            ],
            after: [
                hopper("I can't do *half* a trip! I'd be stuck in the middle with my mouth full!"),
                grace("Then you'd go a third time, for the last two. We need the next whole number *up*."),
                grace("We aren't the first to need that. Somebody worked it out already, and put it in a **book**."),
            ],
        },

        // ── Beat 2: pulling a book ──────────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: "Pull a book on math.\n    State math's ceiling of (10 / 4).\nDone." },
        { kind: 'say', lines: [grace('This pulls the book on math, and asks it for the `ceiling`. What will it say?')] },
        {
            kind: 'predict',
            options: ['`3`', '`2.5`', '`2`'],
            correct: 0,
            reactions: [
                [hopper('Three trips! *Those* I can do!')],
                [grace("That's the sum on its own. `ceiling` takes it up to the next whole number.")],
                [grace("That's the whole number *below* it. A ceiling is over your head, so `ceiling` goes up.")],
            ],
            after: [
                hopper("The ceiling's the part of a burrow you bump your ears on. Always *up!*"),
                grace("`math's` says which book you're asking. What you're asking about goes in the parentheses."),
            ],
        },

        // ── Beat 3: picking the right thing in it ───────────────────────────────────────────
        { kind: 'say', lines: [hopper("There's *lots* in a book. This one has a `round` in it, too!")] },
        { kind: 'write', who: 'hopper', code: "Pull a book on math.\n    State math's round of (9 / 4).\n    State math's ceiling of (9 / 4).\nDone." },
        { kind: 'say', lines: [hopper("Say I ate one! Then nine radishes is two and a quarter trips. Bet you can't guess what they each say!")] },
        {
            kind: 'predict',
            options: ['`2`, then `3`', '`3`, then `3`', '`2`, then `2`'],
            correct: 0,
            reactions: [
                [hopper("You *did* guess! They don't agree at all!")],
                [grace('`ceiling` does say three. But two and a quarter is nearer to two, and `round` goes to the nearest.')],
                [grace('`round` does say two. But `ceiling` always goes up, even for a quarter.')],
            ],
            after: [
                grace('`round` goes to the nearest whole number. Two trips would be eight radishes.'),
                hopper('And one left *behind!*'),
                grace("So for trips, it's `ceiling`. The book does the work, and you pick what to ask it."),
            ],
        },

        { kind: 'find', entries: ['math-book'] },

        // ── Beat 4: putting it back ─────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper("There's a pile of turnips, too! Seven of them! I'll ask it about those.")] },
        { kind: 'write', who: 'hopper', code: "Pull a book on math.\n    State math's ceiling of (10 / 4).\nDone.\nState math's ceiling of (7 / 4)." },
        { kind: 'say', lines: [hopper('Will it do it?')] },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [hopper('Oh! But the book was right *there!*')],
                [hopper('You knew! But the book was right *there!*')],
            ],
            after: [
                grace('It was. Then `Done.` put it back on the shelf.'),
                grace('Good little rabbits always put their books back.'),
                hopper("So whatever I ask it goes *before* the `Done.`"),
            ],
        },

        { kind: 'find', entries: ['pull-a-book'] },

        // ── Beat 5: every pile (Make) ───────────────────────────────────────────────────────
        // ★ The rabbits need it: what the program prints is how many trips they make.
        { kind: 'write', who: 'grace', code: PILES },
        {
            kind: 'say', lines: [
                hopper('Ten radishes, seven turnips, *and* thirteen onions!'),
                grace('Three piles, and the farmer could be back any minute.'),
                grace('How many trips is each one, friend? Hopper still carries four at a time.'),
                hopper('*Mmf!*'),
            ],
        },
        {
            kind: 'exercise',
            task: 'Go through `piles`, and say how many trips each pile takes, four to a trip. Ask the book on math, so that nothing gets left behind.',
            goal: GOAL,
            done: a => sameWords(a, GOAL) && asksTheBook(a),
            hints: [
                [grace('You need the book for every pile. So pull it first, and put the whole `For each` inside, before its `Done.`')],
                [hopper("Each time around, it's `math's ceiling of (pile / 4)`! Four to a trip!")],
                [grace('Here it is. Type it yourself, under my line:',
                    "Pull a book on math.\n    For each pile in piles, repeat:\n        State math's ceiling of (pile / 4).\n    Done.\nDone.")],
            ],
            reactions: [
                {
                    case: 'trips said too',
                    when: a => said(a) !== RIGHT && numbersSaid(a) === RIGHT && saidLines(a).every(line => /\btrips?\b/i.test(line)) && asksTheBook(a),
                    lines: [grace("With the word `trips` in it, too! Now nobody can think it's how many radishes.")],
                    done: true,
                },
                {
                    case: 'each pile said beside its trips',
                    when: a => numbersSaid(a) === '10 3 / 7 2 / 13 4' && asksTheBook(a),
                    lines: [grace('Each pile, with its trips beside it. Nobody could mix those up!')],
                    done: true,
                },
                // Pulling the book
                {
                    case: 'Math with a capital',
                    when: a => a.outcome === 'refused' && a.output.includes("'Math'"),
                    lines: [hopper("It's `math`, with a small `m`!")],
                },
                {
                    case: 'the book pulled another way',
                    when: a => a.outcome === 'refused' && !pullsTheBook(a.code)
                        && /^\s*(?:Pull|Open|Get|Take|Read|Use|Import|Grab)\b[^\n]*(?:math|book)/im.test(withoutTexts(added(a.code)).replace(/'s/g, '')),
                    lines: [hopper('The words are `Pull a book on math.`!')],
                },
                {
                    case: 'the book pulled in quote marks',
                    when: a => a.outcome === 'refused' && /^\s*Pull\b[^\n]*"/im.test(a.code),
                    lines: [hopper("It isn't something to say, so it has no quote marks! `Pull a book on math.`")],
                },
                {
                    case: 'another mark after the book',
                    when: a => (refusedSaying(a, "expected '.', but found the mark ':'") || refusedSaying(a, "expected '.', but found the mark ','")) && /^\s*Pull\b[^\n]*[:,]/im.test(a.code),
                    lines: [grace("A loop's first line ends with a colon, but a pull ends with a period: `Pull a book on math.`")],
                },
                {
                    case: 'the book still on the shelf',
                    when: a => refusedSaying(a, 'is a book, and it is not pulled here') && !pullsTheBook(a.code),
                    lines: [grace("The book's still on the shelf. Pull it first, with `Pull a book on math.`, and put it back with a `Done.`")],
                },
                {
                    case: 'the book put back too soon',
                    when: a => refusedSaying(a, 'is a book, and it is not pulled here'),
                    lines: [grace("The book isn't out when that line asks it. Everything that asks it something goes between `Pull a book on math.` and its `Done.`")],
                },
                {
                    case: 'one Done for two blocks',
                    when: a => refusedSaying(a, "expected 'Done.', but the file ended") && pullsTheBook(a.code),
                    lines: [hopper('That one needs another `Done.`! The loop has its own, and so does the book.')],
                },
                // Asking it
                {
                    case: 'a curly apostrophe',
                    when: a => a.outcome === 'refused' && a.output.includes('the character "’"'),
                    lines: [hopper("That mark's the curly kind! Cufet needs the straight one: `math's`.")],
                },
                {
                    case: 'the wrong brackets',
                    when: a => a.outcome === 'refused' && /\bceiling\s+of\s*[[{]/i.test(a.code),
                    lines: [grace("The sum goes in *round* brackets: `math's ceiling of (pile / 4)`.")],
                },
                {
                    case: 'words put after the trips',
                    when: a => a.outcome === 'refused' && /\bceiling\b[^\n]*\btrips?\b/i.test(a.code)
                        && (a.output.includes('you can only join text to text') || a.output.includes("expected '.', but found")),
                    lines: [hopper("The number's plenty on its own! Or put it in a hole: `\"{math's ceiling of (pile / 4)} trips\"`.")],
                },
                {
                    case: 'asked, but not said',
                    when: a => refusedSaying(a, "expected 'becomes', but found") && /^\s*math's\s+ceiling\b/im.test(a.code),
                    lines: [grace('The book has your answer, but nobody says it. Put `State` in front.')],
                },
                {
                    case: 'the pile in quote marks',
                    when: a => a.outcome === 'refused' && /"piles?"/i.test(a.code),
                    lines: [hopper('Take the quote marks off `pile`! With them on, it\'s only a word.')],
                },
                {
                    case: 'a Done too many',
                    when: a => refusedSaying(a, "but found the word 'Done'") && refusedSaying(a, 'expected an instruction'),
                    lines: [grace("There's one `Done.` too many. You need one for the loop, and one for the book.")],
                },
                {
                    case: 'a dot for the apostrophe',
                    when: a => a.outcome === 'refused' && /\bmath\.[a-z]/i.test(withoutTexts(a.code)),
                    lines: [hopper("It's `'s`, not a dot! `math's ceiling of (pile / 4)`.")],
                },
                {
                    case: 'a hole with no quote marks round it',
                    when: a => refusedSaying(a, "found the mark '{'") && withoutTexts(added(a.code)).includes('{'),
                    lines: [grace("A hole only goes inside quote marks. A number doesn't need one: `State math's ceiling of (pile / 4).`")],
                },
                {
                    case: 'a ceiling that is nobody\'s',
                    when: a => a.outcome === 'refused' && /\bceiling\b(?!\s+as\b|\s*[.,)])/i.test(withoutTexts(lineNamed(a))) && !/\bmath's\s+ceiling\b/i.test(withoutTexts(lineNamed(a)))
                        && !/^\s*Pull\b[^\n]*\bas\b/im.test(a.code),
                    lines: [grace("Say which book you're asking: `math's ceiling of (pile / 4)`.")],
                },
                {
                    case: 'no of after the ceiling',
                    when: a => a.outcome === 'refused' && /\bceiling\b(?!\s+(?:of|as)\b|\s*[.,)])/i.test(withoutTexts(lineNamed(a))) && !/\bcast\b/i.test(withoutTexts(lineNamed(a))),
                    lines: [grace("There's an `of` after it, and then the sum in parentheses: `math's ceiling of (pile / 4)`.")],
                },
                {
                    case: 'something the book does not have',
                    when: a => refusedSaying(a, "'math' has no field, getter, or method named"),
                    lines: [grace("There's nothing called that in this book. The one that goes up is `ceiling`. Check how it's spelled.")],
                },
                {
                    case: 'all three piles asked about',
                    when: a => refusedSaying(a, 'with series of numbers') || refusedSaying(a, 'you passed a series of numbers'),
                    lines: [grace("`piles` is all three of them at once. Go through it with `For each`, and ask about one `pile` each time.")],
                },
                {
                    case: 'no loop through the piles',
                    when: a => refusedSaying(a, "'pile' isn't defined") && !loops(added(a.code)),
                    lines: [grace("There's no `pile` yet. The loop makes one each time around: `For each pile in piles, repeat:`.")],
                },
                {
                    case: 'another sign for dividing',
                    when: a => a.outcome === 'refused' && /÷|\bdivided\s+by\b|\bpile\s+(?:over|by)\b/i.test(withoutTexts(a.code)),
                    lines: [grace('To divide, use a `/`, as in `pile / 4`.')],
                },
                {
                    case: 'the trips gone with the block',
                    when: a => refusedSaying(a, 'inside a block that has ended'),
                    lines: [grace("What's defined inside a block is gone after its `Done.` Say it before that, while you still have it.")],
                },
                // It ran
                {
                    case: 'nothing under the piles',
                    when: a => a.outcome === 'ran' && said(a) === '' && added(a.code).trim() === '',
                    lines: [hopper("That's only the piles! Go through them, underneath.")],
                },
                {
                    case: 'worked out, and never said',
                    when: a => a.outcome === 'ran' && said(a) === '' && loops(added(a.code)) && (usesCeiling(a.code) || a.code.includes('/')),
                    lines: [hopper("You worked it out, but nobody *said* it! Put a `State` in the loop, before its `Done.`")],
                },
                {
                    case: 'the piles changed',
                    when: a => a.outcome === 'ran' && !pilesAsWritten(a.code),
                    lines: [hopper("That isn't how many there are! Put the piles back the way they were, and work it out underneath.")],
                },
                {
                    // `floor of (pile / 4) + 1`: three, two and four here, and one trip too many for a pile of eight.
                    // ⚠ `floor of ((pile + 3) / 4)` lands here too, and is always right: so it asks, and accuses nobody.
                    case: 'one more than the floor',
                    when: a => numbersSaid(a) === RIGHT && !usesCeiling(a.code) && /'s\s+(?:floor|round)\b/i.test(a.code),
                    lines: [grace("Right for these three! Would it say two, for a pile of eight? With `ceiling`, you don't have to wonder.")],
                },
                {
                    case: 'the trips worked out by hand',
                    when: a => numbersSaid(a) === RIGHT && workedOutByHand(a.code) && !(usesCeiling(a.code) && !loops(added(a.code))),
                    lines: [grace('Right numbers! But you worked those out yourself. Let the book do it, whatever is in the pile: `math\'s ceiling of (pile / 4)`.')],
                },
                {
                    case: 'one pile at a time',
                    when: a => numbersSaid(a) === RIGHT && !loops(added(a.code)),
                    lines: [grace("Right numbers! But he might leave out more piles tomorrow. Go through `piles` with `For each`, and it won't matter how many there are.")],
                },
                {
                    case: 'the trips without the book',
                    when: a => numbersSaid(a) === RIGHT && !usesCeiling(a.code),
                    lines: [grace("Right numbers, and all on your own! But that's in the book already, in one word. Pull it, and use `ceiling`.")],
                },
                {
                    case: 'the words of the asking',
                    when: a => saidLines(a).some(line => /\bceiling\b|\bpile\b|\/ 4/i.test(line)),
                    lines: [hopper('It only said the words! Take off the quote marks, and it\'ll ask the book.')],
                },
                {
                    case: 'rounded, and one left behind',
                    when: a => numbersSaid(a) === '3 / 2 / 3',
                    lines: [hopper('Three trips for the onions is only *twelve!* There\'d be one left behind! Which one always goes up?')],
                },
                {
                    case: 'rounded down',
                    when: a => numbersSaid(a) === '2 / 1 / 3',
                    lines: [hopper("That leaves some behind in *every* pile! Which one always goes up?")],
                },
                {
                    case: 'divided outside the brackets',
                    when: a => numbersSaid(a) === '2.5 / 1.75 / 3.25' && usesCeiling(a.code),
                    lines: [grace('Half trips again! The book only got the pile, and you divided after. Put the whole sum in the parentheses: `(pile / 4)`.')],
                },
                {
                    case: 'half trips',
                    when: a => numbersSaid(a) === '2.5 / 1.75 / 3.25',
                    lines: [hopper("I can't do *half* a trip! Ask the book for the `ceiling`!")],
                },
                {
                    case: 'only how many in each pile',
                    when: a => numbersSaid(a) === '10 / 7 / 13' || said(a) === '(10, 7, 13)',
                    lines: [grace("That's how many are in each pile. For the trips, divide the pile by four.")],
                },
                {
                    case: 'multiplied',
                    when: a => numbersSaid(a) === '40 / 28 / 52',
                    lines: [hopper('*Forty* trips?! Four to a trip means you divide: `pile / 4`!')],
                },
                {
                    case: 'the sum upside down',
                    when: a => numbersSaid(a) === '1 / 1 / 1' || /^0\.4 \/ 0\.57\d* \/ 0\.30\d*$/.test(numbersSaid(a)),
                    lines: [grace("That's four divided by the pile. Turn it around: `pile / 4`.")],
                },
                {
                    case: 'not four to a trip',
                    when: a => a.outcome === 'ran' && /\/\s*(?!4\b)\d/.test(withoutTexts(added(a.code))),
                    lines: [hopper("I can carry *four!* So it's `pile / 4`!")],
                },
                {
                    case: 'four taken away',
                    when: a => numbersSaid(a) === '6 / 3 / 9',
                    lines: [grace("That's what is left after one trip. Divide instead, and you count them all: `pile / 4`.")],
                },
                {
                    case: 'one sum with typed numbers',
                    when: a => a.outcome === 'ran' && saidLines(a).length === 1 && askedAboutNumbers(a.code).length === 1,
                    lines: [grace("That asks about a number you typed. Go through `piles` with `For each`, and ask about each `pile`.")],
                },
                {
                    case: 'all the piles in one',
                    when: a => numbersSaid(a) === '8',
                    lines: [grace("That's with everything in one big pile. They're three piles, so ask about each one on its own.")],
                },
                {
                    case: 'the trips on one line',
                    when: a => numbersSaid(a) === '3 2 4',
                    lines: [grace('Those are the right trips, all in one go. Say each one on a line of its own.')],
                },
                {
                    case: 'all the trips together',
                    when: a => numbersSaid(a) === '9',
                    lines: [hopper("*Nine?* That's all of them together! How many is each pile, on its own?")],
                },
                {
                    case: 'the radishes three times',
                    when: a => numbersSaid(a) === '3 / 3 / 3',
                    lines: [grace("That's the radishes, three times over. Ask about `pile`, and it'll be a different one each time around.")],
                },
                {
                    case: 'part of a trip left over',
                    when: a => /\d\.\d/.test(numbersSaid(a)),
                    lines: [hopper("There's still a bit of a trip in there! `ceiling` goes up to a whole one.")],
                },
                {
                    case: 'the trips and more',
                    when: a => a.outcome === 'ran' && saidLines(a).length > GOAL.length && GOAL.every(line => saidLines(a).some(one => words(one) === line)),
                    lines: [grace('The trips are all there, and then some. Say one number for each pile, and nothing else.')],
                },
            ],
            success: [
                grace("Three, two and four. That's nine trips."),
                hopper("*Nine!* I'd better get *going!*"),
            ],
        },

        // The trips the program worked out. Hopper makes two of them, and that's enough to see.
        { kind: 'leave', who: 'hopper' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'say', lines: [grace('One.')] },
        { kind: 'leave', who: 'hopper' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'say', lines: [grace('Two.'), hopper('*Mmf.*')] },
        { kind: 'leave', who: 'hopper' },
        { kind: 'say', lines: [grace('You knew just what to ask it, friend.')] },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                grace('...And *nine.* Did you put the book back, Hopper?'),
                hopper('*Mm-hm!*'),
                grace('Then what are you chewing?'),
                hopper('...*Chapter one.*'),
            ],
        },
        { kind: 'map' },
    ],
};
