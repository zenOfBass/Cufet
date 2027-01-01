// Maps: a place in the garden, between the vegetable beds at dusk. The words are
// tutorial/garden-6-maps-draft.md's; change them there first, then here.
//
// ★ Reached from Records, whose ending asks for it ("What if we wrote down what's in *every* row?"),
// and one day from Unions too, so nothing here needs a record, or anything Records' story said. It leans on lesson 7's series
// and `For each`, and on lesson 9's void and `but void is`.
//
// ★ The places are text, not row numbers: what to say for something that isn't there is then a word
// anybody would use, "nowhere". A missing row number would have to be some number.

import { lineNamed, outputLines, sameWords, withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const saidLines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];
/** What it printed, as one line, words only. */
const said = (a: Attempt) => saidLines(a).map(words).join(' / ');

/** What Grace writes down. The beans come last, so finding them isn't just reading the first one. */
const GARDEN = 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").';
const LOOK = 'For each snack in supper, repeat:\n    State the entry for snack in garden.\nDone.';
const SUPPER = `${GARDEN}\nDefine supper as a series with ("peas", "cake", "clover").`;
const PLACES = ['by the gate', 'nowhere', 'in row three'];

/** Grace's map, still as she wrote it. */
const mapAsWritten = (code: string) =>
    /"clover"\s*:\s*"in row three"/.test(code) && /"peas"\s*:\s*"behind the shed"/.test(code) && /"beans"\s*:\s*"by the wall"/.test(code);
/** What the player wrote, without Grace's two lines above it. */
const added = (code: string) => code.replace(/\bDefine\s+garden\b[^)]*\)\s*\./i, '').replace(/\bDefine\s+supper\b[^)]*\)\s*\./i, '');
const movesThePeas = (code: string) => /\bIn\s+(?:the\s+)?garden\s*,[^\n]*\bbecomes\b/i.test(code);
const loops = (code: string) => /^\s*(?:For\s+each|While|Repeat)\b/im.test(code);
/** What the player wrote, without a place named first and used only to move the peas (play-tested: `Define gate as "by the gate".`). */
const withoutNamedMove = (code: string) => {
    const mine = added(code), [line, name] = /^\s*Define\s+(?:the\s+)?(?:text\s+)?([\w-]+)\s+as\s+"by the gate"\s*\.[^\S\n]*$/im.exec(mine) ?? [];
    if (line === undefined || !new RegExp(`\\bbecomes\\s+(?:the\\s+)?${name}\\s*\\.`, 'i').test(mine)) return mine;
    const uses = withoutTexts(mine).match(new RegExp(`(?<![\\w-])${name}(?![\\w-])`, 'gi')) ?? [];
    return uses.length === 2 ? mine.replace(line, '') : mine;
};
/** A place is written outside the line that moves the peas, so the player did the looking up. */
const placesByHand = (code: string) => withoutNamedMove(code).split('\n').some(line => !/\bbecomes\b/i.test(line) && /"[^"\n]*\b(?:by the gate|in row three|behind the shed)\b[^"\n]*"/i.test(line));
/** Supper is what Grace wrote, and the player's lines go through it. */
const goesThroughSupper = (code: string) =>
    /\bDefine\s+(?:the\s+)?supper\s+as\s+a\s+series\b[^(]*\(\s*"peas"\s*,\s*"cake"\s*,\s*"clover"\s*\)/i.test(code) && /\bsupper\b/i.test(withoutTexts(added(code)));
/** The three places are all said, in order, whatever else is said around them. */
const placesInOrder = (lines: string[]) => {
    let next = 0;
    for (const line of lines) if (next < PLACES.length && words(line).includes(words(PLACES[next]!))) next++;
    return next === PLACES.length;
};
/** The cake is named, so the program knew it was missing before it asked. */
const knowsAboutCake = (code: string) => /"cake"/i.test(added(code));
const asksTheMap = (a: Attempt) =>
    mapAsWritten(a.code) && goesThroughSupper(a.code) && movesThePeas(a.code) && loops(a.code) && !placesByHand(a.code) && !knowsAboutCake(a.code);

/** A line that tries to change the garden, in words that don't. */
const changesAnotherWay = (code: string) => added(code).split('\n').some(line =>
    // `In gardn, …` has the words right, and only the spelling wrong: that is not this.
    (/\bbecomes\b/i.test(line) && !/^\s*In\s+(?:the\s+)?[\w-]+\s*,/i.test(line) && !/^\s*In\s+(?:the\s+)?garden\b/i.test(line) && /\bpeas\b|\bgarden\b/i.test(line))
    || /^\s*(?:the\s+)?garden\b[^=\n]*=/i.test(line)
    || /^\s*(?:the\s+)?entry\s+for\s+"peas"[^=\n]*(?:=|\bis\b)/i.test(line)
    || /^\s*(?:Define\s+the\s+entry|Change|Insert|Set|Update|Move|Put)\b/i.test(line));
/** A line that tries to look a snack up, in words that don't. */
const looksAnotherWay = (code: string) => withoutTexts(added(code)).split('\n').some(line =>
    !/\bbecomes\b/i.test(line)
    && /\bgarden's\b|\bof\s+(?:the\s+)?garden\b|\bgarden\s+of\b|\bwhere\b|\bgarden\s*[[(]|\bgarden\.\w|\b(?:value|place|key|row)\s+(?:for|of)\b|\bentry\s+(?:of|snack)\b|\bsnack\s+in\s+(?:the\s+)?garden\b(?!\s*,)|\blook\s+up\b|\bentry\s+for\s+(?:the\s+)?snack\s+(?:from|of|on)\b/i.test(line)
    && !/\bentry\s+for\s+(?:the\s+)?snack\s+in\s+(?:the\s+)?garden\b/i.test(line));

export const maps: Lesson = {
    place: 'maps',
    title: 'Maps',
    steps: [
        // Between the vegetable beds, at dusk.
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                hopper("I can't find the beans! I looked in *every* row. I looked behind the shed."),
                grace("They're by the wall."),
                hopper('They were by the wall the *whole time*?'),
                grace("I'll write down where everything is. Then you can just look it up."),
            ],
        },

        // ── Beat 1: looking something up ────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${GARDEN}\nState the entry for "beans" in garden.` },
        { kind: 'say', lines: [grace('What do you think it says, friend?')] },
        {
            kind: 'predict',
            options: ['`by the wall`', '`beans`', '`in row three`'],
            correct: 0,
            reactions: [
                [hopper('By the wall! And it only took a second!')],
                [grace("`\"beans\"` is what we're looking for. The map gives back what's written beside it.")],
                [grace("That's the clover. It doesn't matter who comes first: the map looks for `\"beans\"`.")],
            ],
            after: [
                grace('A **map** keeps things in pairs. The first of each pair is the **key**, and what comes after the colon is its **entry**.'),
                grace('`the entry for "beans" in garden` finds the key, and gives you its entry.'),
            ],
        },

        { kind: 'find', entries: ['map'] },

        // ── Beat 2: something that isn't there ──────────────────────────────────────────────
        { kind: 'say', lines: [hopper('Ooo! Now ask it where the *cake* is!')] },
        { kind: 'write', who: 'hopper', code: `${GARDEN}\nState the entry for "cake" in garden.` },
        { kind: 'say', lines: [hopper('What will it say?')] },
        {
            kind: 'predict',
            options: ['`void`', '`nowhere`', '`cake`'],
            correct: 0,
            reactions: [
                [hopper("Nothing? You didn't write down the *cake*?")],
                [grace("That's how you or I would say it. Cufet's word for nothing is `void`.")],
                [grace("The map gives back what's written beside the key, and nobody wrote down any cake.")],
            ],
            after: [
                grace("A map can't promise you an entry. The key may be there, or it may not, so what you get is voidable."),
                grace('And you already know what to do with that, friend: `but void is` works here too.'),
            ],
        },

        // ── Beat 3: telling it something new ────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('What if I just *tell* it?')] },
        {
            kind: 'write', who: 'hopper',
            code: `${GARDEN}\nIn garden, the entry for "cake" becomes "right here".\nState the entry for "cake" in garden.`,
        },
        { kind: 'say', lines: [hopper("There's no cake in the map yet. Is that allowed?")] },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 0,
            reactions: [
                [hopper('It says there\'s cake! *Right here!*')],
                [hopper('It worked! It says there\'s cake! *Right here!*')],
            ],
            after: [
                grace("`In garden` says which map, and `becomes` gives the key a new entry. If the key isn't there yet, it's added."),
                hopper("...There's no cake here."),
                grace("Saying it doesn't make it grow, Hopper."),
            ],
        },

        { kind: 'find', entries: ['entry'] },

        // ── Beat 4: a whole supper ──────────────────────────────────────────────────────────
        { kind: 'say', lines: [hopper('Fine. Beans, then. And clover!')] },
        { kind: 'write', who: 'grace', code: `${GARDEN}\nDefine supper as a series with ("beans", "clover").\n${LOOK}` },
        { kind: 'say', lines: [grace("I've taken the cake out. What will this say?")] },
        {
            kind: 'predict',
            options: ['`by the wall`, then `in row three`', '`in row three`, then `by the wall`', '`void`, then `void`'],
            correct: 0,
            reactions: [
                [hopper("That's supper! Both of it!")],
                [grace('The clover is first in the map, but we went through `supper`, and that starts with the beans.')],
                [grace("There are no quote marks around `snack`, so it's a variable. First it's `\"beans\"`, and then it's `\"clover\"`.")],
            ],
            after: [grace('The key can be a variable. So one line can look up a whole supper, however long it is.')],
        },

        // ── Beat 5: a new supper ────────────────────────────────────────────────────────────
        // ★ The rabbits need it: the farmer has moved the peas, and what the program prints is where
        // Hopper goes for his supper. Nobody but him expects the cake.
        // Grace writes before she says what has changed (as the blank pages are emptied first).
        { kind: 'write', who: 'grace', code: SUPPER },
        {
            kind: 'say', lines: [
                hopper('Peas first tonight! Then cake. Then clover.'),
                grace("There *is* no cake, Hopper. And the farmer's moved the peas. They're by the gate now."),
                hopper('Ask about the cake anyway!'),
                grace("Leave my lines as they are, friend, and write what's new underneath."),
            ],
        },
        {
            kind: 'exercise',
            task: 'Under Grace\'s lines, move the peas: their entry in `garden` becomes "by the gate". Then go through `supper`, and say where each thing is, or "nowhere" if the map doesn\'t have it.',
            goal: PLACES,
            done: a => sameWords(a, PLACES) && asksTheMap(a),
            hints: [
                [grace('Two parts: a line that moves the peas, and then a loop that goes through `supper`.')],
                [hopper('The peas are just like my cake: `In garden, the entry for "peas" becomes`! And in the loop, `but void is "nowhere"` goes on the end.')],
                [grace("Here it is. Type it yourself, under my lines:",
                    'In garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.')],
            ],
            reactions: [
                {
                    case: 'the snacks said too',
                    when: a => said(a) === 'peas by the gate / cake nowhere / clover in row three' && asksTheMap(a),
                    lines: [grace('You said what each one is, too. Now nobody can mix them up.')],
                    done: true,
                },
                // Moving the peas
                {
                    case: 'the garden changed another way',
                    when: a => a.outcome === 'refused' && changesAnotherWay(a.code),
                    lines: [grace('To change what a map says, name the map first: `In garden, the entry for "peas" becomes`, and then where they are now.')],
                },
                {
                    case: 'no comma after In garden',
                    when: a => refusedSaying(a, "expected ',', but found the name 'entry'") || refusedSaying(a, "expected ',', but found the word 'the'"),
                    lines: [grace('A comma goes after `In garden`.')],
                },
                {
                    case: 'is for becomes, in a map',
                    when: a => refusedSaying(a, "expected 'becomes', but found the mark '.'") && /\bIn\s+garden\b/i.test(a.code),
                    lines: [grace('A new entry uses `becomes`, the same as a variable does.')],
                },
                {
                    case: 'the entry for left out',
                    when: a => refusedSaying(a, "expected 'entry'"),
                    lines: [grace('Say it in full: `the entry for "peas"`.')],
                },
                {
                    case: 'a key without quote marks',
                    when: a => a.outcome === 'refused' && /'(?:peas|cake|clover|beans)' isn't defined/.test(a.output),
                    lines: [hopper('The keys are text! Quote marks: `"peas"`.')],
                },
                {
                    case: 'a place without quote marks',
                    when: a => a.outcome === 'refused' && /\bbecomes\s+(?:the\s+)?by\b/i.test(a.code),
                    lines: [hopper('`"by the gate"` is text. Quote marks!')],
                },
                // Looking them up
                {
                    case: 'looked up another way',
                    when: a => a.outcome === 'refused' && looksAnotherWay(a.code),
                    lines: [hopper("It's `the entry for snack in garden`! The key first, and then the map.")],
                },
                {
                    case: 'the map left out',
                    when: a => refusedSaying(a, "expected 'in', but found") && /\bentry\s+for\b/i.test(lineNamed(a)),
                    lines: [grace('And which map is it in? `the entry for snack in garden`.')],
                },
                {
                    case: 'a lookup with no State',
                    when: a => a.outcome === 'refused' && added(a.code).split('\n').some(line => /^\s*(?:the\s+)?entry\s+for\s+(?:the\s+)?snack\b/i.test(line)),
                    lines: [hopper("You asked, but nobody's saying it! `State` goes in front.")],
                },
                {
                    case: 'but void after the period',
                    when: a => a.outcome === 'refused' && /\.\s*but\s+void\b/i.test(withoutTexts(a.code)),
                    lines: [grace('The period ends the line, so `but void is` was left outside. Move the period to the very end.')],
                },
                {
                    case: 'a function that can\'t see the garden',
                    when: a => refusedSaying(a, "can't see top-level data") && /\bBind\b/i.test(a.code),
                    lines: [grace("A function only knows what you hand it, and nobody handed it the garden. You don't need one here: a loop will do.")],
                },
                {
                    case: 'the garden gone through',
                    when: a => a.outcome !== 'empty' && /\bFor\s+each\s+[\w-]+\s+in\s+(?:the\s+)?garden\b/i.test(a.code),
                    lines: [grace('That goes through the whole garden. Go through `supper`, and look each thing up.')],
                },
                {
                    case: 'the whole supper looked up',
                    when: a => refusedSaying(a, 'this map uses text keys'),
                    lines: [grace('`supper` is the whole list, and a key is only one thing. Go through it with `For each`, and look up one at a time.')],
                },
                {
                    case: 'in a hole, and maybe void',
                    when: a => refusedSaying(a, 'void has no text to convert to'),
                    lines: [grace('It might not be in the map at all, so the hole has to say what to use then. `but void is "nowhere"` goes inside it, on the end.')],
                },
                {
                    case: 'but void with no is',
                    when: a => refusedSaying(a, "'but void' needs 'is' after it"),
                    lines: [grace('It\'s `but void is`, with "is".')],
                },
                {
                    case: 'another word for but void is',
                    when: a => a.outcome === 'refused' && /\bgarden\s*,?\s*(?:or|otherwise|else|but)\b(?!\s+void\s+is\b)/i.test(withoutTexts(a.code)),
                    lines: [grace("For when there's nothing, it's `but void is`, and then what to say instead.")],
                },
                {
                    case: 'nowhere without quote marks',
                    when: a => refusedSaying(a, "'nowhere' isn't defined"),
                    lines: [hopper('`"nowhere"` is a word to say. Quote marks!')],
                },
                // It ran
                {
                    case: 'nothing written yet',
                    when: a => a.outcome === 'ran' && said(a) === '' && added(a.code).trim() === '',
                    lines: [hopper("That's only what Grace wrote! Move the peas first, underneath.")],
                },
                {
                    case: 'moved, and nothing said',
                    when: a => a.outcome === 'ran' && said(a) === '' && movesThePeas(a.code) && !loops(a.code),
                    lines: [grace('The peas have moved. Now go through `supper`, and say where each thing is.')],
                },
                {
                    case: 'looked up, and nothing said',
                    when: a => a.outcome === 'ran' && said(a) === '' && loops(a.code),
                    lines: [hopper('You looked them all up, but nobody said where they are! `State` it.')],
                },
                {
                    case: "Grace's map changed",
                    when: a => a.outcome === 'ran' && !mapAsWritten(a.code),
                    lines: [grace("You changed my lines! Put them back, and move the peas underneath, on a line of their own. That's how you change a map once it's made.")],
                },
                {
                    case: 'the whole garden said',
                    when: a => saidLines(a).some(line => line.startsWith('map {')),
                    lines: [hopper("That's the whole garden! I only want my supper.")],
                },
                {
                    case: 'only the snacks',
                    when: a => a.outcome === 'ran' && words(a.output) === 'peas cake clover',
                    lines: [hopper("That's my supper! But *where* is it? Look each one up in `garden`.")],
                },
                {
                    case: 'the snack in quote marks',
                    when: a => a.outcome === 'ran' && /\bentry\s+for\s+"snack"/i.test(a.code),
                    lines: [grace('With quote marks, it looks for something called "snack", every time. Take them off, so it\'s the variable.')],
                },
                {
                    case: 'void said for the cake',
                    when: a => said(a) === 'by the gate / void / in row three',
                    lines: [grace("The peas and the clover are right. But `void` isn't much of a place. Put `but void is` on the end, and then what to say instead.")],
                },
                {
                    case: 'only the peas looked up',
                    when: a => said(a) === 'by the gate' && !loops(a.code),
                    lines: [hopper("That's the peas! Now the rest. Go through `supper`, and look up whichever snack's turn it is.")],
                },
                {
                    case: 'the lookup in quote marks',
                    // Each text by itself: `"peas", state the entry for snack in garden but void is "nowhere"` isn't one (play-tested).
                    when: a => a.outcome === 'ran' && (a.code.match(/"[^"\n]*"/g) ?? []).some(text => /\bentry\s+for\b/i.test(text) && !text.includes('{')),
                    lines: [hopper("It only said the words! Take off the quote marks around all that. Only `\"nowhere\"` needs them.")],
                },
                // The hint's answer, typed under a loop that was nearly right (play-tested).
                {
                    case: 'supper gone through twice',
                    when: a => saidLines(a).length === 6 && words(saidLines(a).slice(3).join(' ')) === words(PLACES.join(' ')),
                    lines: [grace('That went through supper twice, and the second time was right. Take the first loop out.')],
                },
                {
                    case: 'the same one every time',
                    when: a => loops(a.code) && saidLines(a).length === 3 && new Set(saidLines(a)).size === 1,
                    lines: [hopper("That's the same one three times! Look up `snack`, and it's a new one each time around.")],
                },
                {
                    case: 'a capital in the key',
                    when: a => a.outcome === 'ran' && /\bentry\s+for\s+"(?:Peas|PEAS)"/.test(a.code),
                    lines: [grace('To a map, `"Peas"` and `"peas"` are two different keys. Mine has a small p.')],
                },
                {
                    case: 'a variable called peas',
                    when: a => a.outcome === 'ran' && /\bDefine\s+(?:the\s+)?peas\s+as\b/i.test(a.code),
                    lines: [grace('That made a new variable, and the map never heard about it. Change its entry: `In garden, the entry for "peas" becomes`.')],
                },
                {
                    case: 'a key the map has never heard of',
                    when: a => a.outcome === 'ran' && /\bentry\s+for\s+"(?!(?:peas|cake|clover|beans|snack)")[^"\n]*"[^\n]*\bbecomes\b/i.test(a.code),
                    lines: [grace('That gave the map something new, and its peas are still where they were. My word for them is `"peas"`.')],
                },
                {
                    case: 'moved too late',
                    when: a => words(saidLines(a)[0] ?? '') === 'behind the shed' && movesThePeas(a.code),
                    lines: [grace('The peas moved after you looked. Put that line above the loop.')],
                },
                {
                    case: 'the peas not moved',
                    when: a => words(saidLines(a)[0] ?? '') === 'behind the shed',
                    lines: [hopper("That's where the peas *were*! The farmer moved them. Tell `garden` first.")],
                },
                {
                    case: 'the peas taken out',
                    when: a => a.outcome === 'ran' && /^\s*Remove\s+"peas"/im.test(a.code),
                    lines: [grace("Now the map has no peas at all, and they're only by the gate. Give them a new entry, with `becomes`.")],
                },
                {
                    case: 'another supper',
                    when: a => sameWords(a, PLACES) && loops(a.code) && !goesThroughSupper(a.code),
                    lines: [hopper("That's somebody else's supper! Go through `supper`, just the way Grace wrote it.")],
                },
                {
                    case: 'a second map',
                    when: a => sameWords(a, PLACES) && !movesThePeas(a.code) && /\bmap\s+with\b|\bas\s+(?:the\s+)?garden\b/i.test(added(a.code)),
                    lines: [grace('Right places! But when one thing moves, you don\'t need a whole new map. Change the one entry in `garden`, with `becomes`.')],
                },
                {
                    case: 'looked up by hand',
                    when: a => a.outcome === 'ran' && words(a.output) === words(PLACES.join(' ')) && placesByHand(a.code),
                    lines: [grace('Right places! But you looked them up yourself. Let the map do it: `the entry for snack in garden`.')],
                },
                {
                    case: 'one lookup at a time',
                    when: a => sameWords(a, PLACES) && !loops(a.code),
                    lines: [grace("Right places! But tomorrow's supper will be something else. Go through `supper` with `For each`, and it won't matter what's in it.")],
                },
                {
                    case: 'the cake known already',
                    when: a => sameWords(a, PLACES) && knowsAboutCake(a.code),
                    lines: [grace('You knew there was no cake. Let the map find that out: `but void is "nowhere"`.')],
                },
                {
                    case: 'nowhere, and void too',
                    when: a => said(a) === 'by the gate / nowhere / void / in row three',
                    lines: [grace('The cake is said twice, as `nowhere` and as `void`. Say one thing or the other: `but void is` does both jobs in one line.')],
                },
                {
                    case: 'the right places, and more',
                    when: a => a.outcome === 'ran' && asksTheMap(a) && placesInOrder(saidLines(a)),
                    lines: [hopper("That's them! But there's more there than I asked for. Just the places!")],
                },
            ],
            success: [
                hopper('By the gate, nowhere, row three. ...Which one was nowhere?'),
                grace('The cake.'),
                hopper("I'll look anyway."),
            ],
        },

        // Off he goes, for his supper. Then back.
        { kind: 'leave', who: 'hopper' },
        { kind: 'say', lines: [grace("There's a whole garden in that map, friend, and you asked it for just what we wanted.")] },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                hopper('No cake. The peas were *very* good, though.'),
                grace('*Were?*'),
                hopper('...We might need to change the map again.'),
            ],
        },
        { kind: 'map' },
    ],
};
