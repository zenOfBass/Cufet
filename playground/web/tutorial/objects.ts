// Objects: the first place in the garden, set at a flower bed at dusk. The words are
// tutorial/garden-2-objects-draft.md's, and that file is where they are agreed; change them there
// first, then here.
//
// ★ A garden lesson has no number: it is known by its place on the map (`things`), opened from the
// map at `?at=things`, and ends by opening the map again.

import { commaMissing, markMissing, outputLines, sameWords, typesOut, withoutTexts } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);

const FLOWER = 'Define object flower with (the text color, the number petals).\nDefine daisy as a new flower { the color "white", the petals 12 }.';
const CARROTS = ['Lunch is 9 long, and crunchy.', 'Dinner is 4 long, and soft.'];

/** A carrot is described, and two are made: not four loose variables that print the right words. */
const describesACarrot = (code: string) => /\bDefine\s+object\s+carrot\b/i.test(code);
const makesTwoCarrots = (code: string) => (code.match(/\bnew\s+carrot\b/gi) ?? []).length >= 2;

export const objects: Lesson = {
    place: 'things',
    title: 'Objects',
    steps: [
        // The garden at dusk, with a bed of tall flowers. The rabbits sit among them. Nothing
        // happens for a moment.
        { kind: 'ground', scene: 'garden' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper('Flowers. Just flowers. I can do flowers.'),
                grace('Cufet knows numbers, and text, and facts. It has never heard of a flower.'),
                hopper("Then let's tell it!"),
            ],
        },

        // ── Beat 1: a kind of thing ─────────────────────────────────────────────────────────
        { kind: 'write', who: 'hopper', code: `${FLOWER}\nState daisy's petals.` },
        { kind: 'say', lines: [hopper('The first line says what a flower *is*. The second one makes one! What does the third one say, friend?')] },
        {
            kind: 'predict',
            options: ['`12`', "`daisy's petals`", '`white`'],
            correct: 0,
            reactions: [
                [hopper('Twelve petals! I counted them myself.')],
                [grace("There are no quote marks, so Cufet doesn't say the words. It looks at the daisy, and finds its petals.")],
                [hopper("That's its color! We asked for its petals.")],
            ],
            after: [
                grace('An **object** is a kind of thing you describe yourself. Every flower has a color, which is text, and petals, which is a number. Those are its **fields**.'),
                grace("`a new flower` makes one, with its fields filled in between the curly brackets. And `'s` means just what it does when we say it: the daisy's petals."),
            ],
        },

        { kind: 'find', entries: ['object'] },

        // ── Beat 2: more than one ───────────────────────────────────────────────────────────
        {
            kind: 'write', who: 'hopper',
            code: `${FLOWER}\nDefine rose as a new flower { the color "red", the petals 30 }.\nState "The daisy is {daisy's color}.".\nState "The rose is {rose's color}.".`,
        },
        { kind: 'say', lines: [hopper('Two flowers now! What will it say?')] },
        {
            kind: 'predict',
            options: [
                '`The daisy is white.`, then `The rose is red.`',
                '`The daisy is red.`, then `The rose is red.`',
                '`The daisy is color.`, then `The rose is color.`',
            ],
            correct: 0,
            reactions: [
                [hopper('Roses are red! Daisies are... not.')],
                [grace("Making the rose doesn't change the daisy. Each flower keeps fields of its own.")],
                [hopper('The holes get filled in, remember? It goes and looks at each flower.')],
            ],
            after: [grace('You only say what a flower is once. After that, you can make as many as you like.')],
        },

        // ── Beat 3: he loves me, he loves me not ────────────────────────────────────────────
        // Hopper leans over and nibbles the daisy. He looks very innocent.
        { kind: 'nibble' },
        {
            kind: 'say', lines: [
                grace('Hopper.'),
                hopper('It was only *one*.'),
            ],
        },
        { kind: 'write', who: 'grace', code: `${FLOWER}\nThe daisy's petals becomes daisy's petals - 1.\nState daisy's petals.` },
        { kind: 'say', lines: [grace('Type what you think it will say now, friend.')] },
        {
            kind: 'predict-lines',
            slots: 1,
            // A wrong guess is never a fail. Running it shows the answer.
            right: [],
            wrong: [[]],
            after: [
                grace("A field can become something new, the same way a variable can. `The daisy's petals becomes`, just like `The hops becomes`."),
                hopper('It tasted like a daisy.'),
            ],
        },

        // ── Beat 4: fill in everything ──────────────────────────────────────────────────────
        { kind: 'write', who: 'hopper', code: `${FLOWER}\nDefine tulip as a new flower { the color "yellow" }.\nState tulip's color.` },
        { kind: 'say', lines: [hopper("I didn't count the tulip's petals. It only has to say the color, so it's fine, right?")] },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [hopper('I thought so too! But we *said* every flower has petals. Cufet took us at our word.')],
                [grace('Well spotted. We said every flower has petals, so every flower has to say how many.')],
            ],
            after: [grace('Good little rabbits always fill in all their fields, Hopper.')],
        },

        { kind: 'find', entries: ['field'] },

        // ── Beat 5: two carrots ─────────────────────────────────────────────────────────────
        // ★ The rabbits need this one: Hopper mixes the carrots up, and an object keeps each one's
        // fields together. What the program prints tells Hopper which carrot to pull.
        { kind: 'write', who: 'grace', code: '' },
        { kind: 'carrots' },
        {
            kind: 'say', lines: [
                hopper('Wait. I smell something. *Carrots!* Two of them!'),
                hopper('One is nine long, and crunchy. The other one is four long, and soft. I just know.'),
                hopper('...Or was the crunchy one four long? They keep swapping in my head!'),
                grace("Then don't keep them in your head. Tell Cufet what a carrot is, friend. Every carrot has a size, which is a number, and a taste, which is text. Each one keeps its own."),
                hopper('The crunchy one is `lunch`! The soft one is `dinner`.'),
            ],
        },
        {
            kind: 'exercise',
            task: 'Describe a `carrot`, with a number `size` and a text `taste`. Make `lunch`, nine long and crunchy, and `dinner`, four long and soft. Say each one\'s size and taste.',
            goal: CARROTS,
            done: a => sameWords(a, CARROTS) && describesACarrot(a.code) && makesTwoCarrots(a.code) && !typesOut(a.code, CARROTS),
            hints: [
                [grace('Five lines: what a carrot is, then making `lunch`, then making `dinner`, then a sentence for each.')],
                [hopper("It starts just like the flower! `Define object carrot with`, and then its two fields in parentheses.")],
                [grace('Here it is. Type it yourself:',
                    'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".')],
            ],
            reactions: [
                {
                    case: 'Define carrot, no object',
                    when: a => refusedSaying(a, "expected 'as', but found the word 'with'"),
                    lines: [grace("To describe a new kind of thing, it's `Define object carrot`.")],
                },
                {
                    case: 'a field without the',
                    when: a => refusedSaying(a, "expected ')', but found the name"),
                    lines: [grace('Each field starts with `the`: `the number size`.')],
                },
                {
                    case: 'fields without kinds',
                    when: a => refusedSaying(a, "expected a name, but found the mark ','"),
                    lines: [grace('Say what kind of thing each field is: `the number size`, `the text taste`.')],
                },
                {
                    case: 'a colon after the object',
                    when: a => refusedSaying(a, "an object's body holds only"),
                    lines: [grace("That line ends with a period. There's nothing more to say about a carrot yet.")],
                },
                {
                    case: 'Carrot with a capital',
                    when: a => refusedSaying(a, "'Carrot' starts with a capital letter"),
                    lines: [hopper('Names start with a small letter! `carrot`, not `Carrot`.')],
                },
                {
                    case: 'a carrot, not a new carrot',
                    when: a => refusedSaying(a, "expected '.', but found the mark '{'"),
                    lines: [hopper('It has to be a *new* carrot! `a new carrot`.')],
                },
                {
                    case: 'parentheses to make one',
                    when: a => refusedSaying(a, 'looks like a call') && /\bnew\s+carrot\s*\(/i.test(a.code),
                    lines: [hopper("Curly brackets for making one! Round ones are for saying what it is.")],
                },
                {
                    case: 'parentheses, and with',
                    when: a => a.outcome === 'refused' && /\bnew\s+carrot\s+with\b/i.test(a.code),
                    lines: [hopper('Curly brackets for making one, and no `with`! Round ones are for saying what it is.')],
                },
                {
                    case: 'a dot for the size',
                    when: a => a.outcome === 'refused' && /\b(?:lunch|dinner)\.(?:size|taste)\b/i.test(a.code),
                    lines: [grace('No dot. Write it the way you\'d say it: `lunch\'s size`.')],
                },
                {
                    case: 'is between the field and its value',
                    when: a => a.outcome === 'refused' && /\bthe\s+(?:size|taste)(?:\s+is\b|\s+as\b|\s*[=:])/i.test(withoutTexts(a.code)),
                    lines: [grace('Nothing goes in between: `the size 9`, and `the taste "crunchy"`.')],
                },
                {
                    case: 'filling in without the',
                    when: a => refusedSaying(a, "expected '}', but found") && !markMissing(a) && !commaMissing(a),
                    lines: [grace('Each one starts with `the` here too: `the size 9`.')],
                },
                {
                    case: 'a taste without quote marks',
                    when: a => a.outcome === 'refused' && /'(crunchy|soft)' isn't defined/.test(a.output),
                    lines: [hopper('A taste is text. Quote marks!')],
                },
                {
                    case: 'the size as text',
                    when: a => refusedSaying(a, "field 'size' of 'carrot' must be a number"),
                    lines: [grace('You said a size is a number, and `"9"` is text. Take off the quote marks.')],
                },
                {
                    case: 'the taste left out',
                    when: a => refusedSaying(a, "field 'taste' of 'carrot' is missing"),
                    lines: [hopper('What does it *taste* like? Every carrot has to say!')],
                },
                {
                    case: 'whose size?',
                    when: a => a.outcome === 'refused' && /'(size|taste)' isn't defined/.test(a.output),
                    lines: [grace("Whose size? Say whose it is: `{lunch's size}`.")],
                },
                {
                    case: "the carrot's size",
                    when: a => refusedSaying(a, "'carrot' isn't defined"),
                    lines: [grace('`carrot` is the kind of thing. Each one has its own name: `lunch`, or `dinner`.')],
                },
                {
                    case: 'the whole carrot',
                    when: a => a.outcome === 'ran' && outputLines(a.output).some(line => line.includes('carrot(')),
                    lines: [hopper("That's the whole carrot! Now say it in a sentence, with two holes.")],
                },
                {
                    case: 'a carrot nobody described',
                    when: a => refusedSaying(a, "'carrot' is not a defined object type"),
                    lines: [hopper('Cufet has never heard of a carrot! Tell it what one is first, on the line above.')],
                },
                {
                    case: 'only lunch',
                    when: a => a.outcome === 'ran' && outputLines(a.output).length === 1 && /^lunch\b/i.test(outputLines(a.output)[0]!),
                    lines: [hopper("That's lunch! But what about dinner?")],
                },
                {
                    case: 'mixed up',
                    when: a => a.outcome === 'ran' && outputLines(a.output).some(line => /^lunch\b.*\b(4|soft)\b|^dinner\b.*\b(9|crunchy)\b/i.test(line)),
                    lines: [hopper('No, no, lunch is the *crunchy* one! See, they swapped in your head too.')],
                },
                {
                    case: 'the carrots typed out',
                    when: a => sameWords(a, CARROTS) && typesOut(a.code, CARROTS),
                    lines: [grace("Right sentences! But you filled them in yourself. Leave holes, and let the carrots do it: `{lunch's size}`.")],
                },
                {
                    case: 'carrots as records',
                    when: a => /\brecord\s+with\b/i.test(a.code) && !describesACarrot(a.code) && sameWords(a, CARROTS),
                    lines: [grace("That keeps each carrot's two things together. But Cufet still doesn't know what a *carrot* is. Start with `Define object carrot`.")],
                },
                {
                    case: 'four loose variables',
                    when: a => sameWords(a, CARROTS) && !describesACarrot(a.code),
                    lines: [grace("Right sentences! But that's four loose things, the way they were in Hopper's head. Put each carrot's together.")],
                },
            ],
            success: [hopper('Lunch is the big one! I *knew* it.')],
        },
        { kind: 'pull' },
        { kind: 'say', lines: [grace("You told Cufet about something it had never heard of, and then you made two. And they didn't get mixed up. Well done, friend.")] },

        // ── Before it ends ──────────────────────────────────────────────────────────────────
        {
            kind: 'say', lines: [
                hopper('...Can a flower *do* things, Grace? Or does it only have things?'),
                grace('Ours only has them. So far.'),
            ],
        },
        { kind: 'map' },
    ],
};
