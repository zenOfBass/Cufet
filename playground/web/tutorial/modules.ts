// Modules: a place in the garden, at dusk. The words are tutorial/garden-10-modules-draft.md's; change
// them there first, then here.
//
// ★ Reached from Objects, and it leans on what an object is, on lesson 7's series and `For each`, and
// on lesson 8's functions. A function inside an object, and `'s` before a function's name, are shown
// here: a player may not have been to Methods.
//
// ★ `Done.` puts back whatever was pulled. Beat 4 says so, and the last line is the joke it sets up.

import { outputLines, sameWords, withoutTexts } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const saidLines = (a: Attempt) => a.outcome === 'ran' ? outputLines(a.output) : [];
/** Every number it printed, in order, whatever is round them. */
const numbersSaid = (a: Attempt) => saidLines(a).join(' ').match(/-?\d+/g)?.join(' ') ?? '';

const HOPPER = 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.';
const GRACE = HOPPER.replace('hopper', 'grace').replace('10 - turn', 'turn * 2');
const LOOSE = 'Bind number to tug, given (the number turn):\n    Return 10 - turn.\nDone.';
const TURNS = 'Define turns as a series with (1, 2, 3, 4, 5).';
const GOAL = ['11', '12', '13', '14', '15'];

/** `code`, however it is spaced and indented. */
const spacedAnyhow = (code: string) =>
    new RegExp(code.split(/\s+/).map(word => word.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('\\s+'));
const HOPPER_AS_WRITTEN = spacedAnyhow(HOPPER);
const TURNS_AS_WRITTEN = /\bDefine\s+(?:the\s+)?turns\s+as\s+a\s+series\s+(?:of\s+numbers?\s+)?with\s*\(\s*1\s*,\s*2\s*,\s*3\s*,\s*4\s*,\s*5\s*\)\s*\./i;
/** Hopper's module and the turns, still as they were written down. */
const asWritten = (code: string) => HOPPER_AS_WRITTEN.test(code) && TURNS_AS_WRITTEN.test(code);
/** What the player wrote, without the lines that were there. */
const added = (code: string) => code.replace(HOPPER_AS_WRITTEN, '').replace(TURNS_AS_WRITTEN, '');
/** `code` with its texts taken out, and what is in their holes left in. */
const withoutWords = (code: string) => code.replace(/"[^"\n]*"/g, text => ` ${(text.match(/\{[^}]*\}/g) ?? []).join(' ')} `);

/** In an object's body, Cufet found the kind a function gives back, with no `Bind` in front of it. */
const NO_BIND = /found the word '(?:number|text|void|fact|voidable)'/;
const HEADER = /\bDefine\s+object\s+grace\s+with\s+(?:\([^)]*\)\s*and\s+)?(?:an?\s+)?module\b/i;
const HER_TUG = /\bDefine\s+object\s+grace\s+with\s+(?:\(\s*\)\s*and\s+)?(?:an?\s+)?module\s*:[\s\S]*?\bBind\s+number\s+to\s+(?:the\s+)?(?:function\s+)?tug\b\s*,?\s*given\s*\(\s*the\s+number\s+([\w-]+)\s*\)([\s\S]*?)\bDone\b/i;
const hasHerModule = (code: string) => HER_TUG.test(withoutTexts(code));
/** Her tug is the turn twice over, however it is written. */
const tugsLikeGrace = (code: string) => {
    const [, turn, body] = HER_TUG.exec(withoutTexts(code)) ?? [];
    return turn !== undefined && new RegExp(`\\b${turn}\\s*\\*\\s*2\\b|\\b2\\s*\\*\\s*(?:the\\s+)?${turn}\\b|\\b${turn}\\s*\\+\\s*(?:the\\s+)?${turn}\\b`, 'i').test(body!);
};
/** The player's own lines, without Grace's module. */
const using = (code: string) => withoutWords(added(code)).replace(/\bDefine\s+object\s+grace\b[\s\S]*?\bDone\.(?:\s*Done\.)?/i, '');
const loops = (code: string) => /(?:^|[.:])\s*(?:For\s+each|While|Repeat)\b/im.test(code);
/** How a rabbit's `tug` is cast, if it was pulled: by its own name, or the one it was given with `as`. */
const castOf = (code: string, who: 'hopper' | 'grace') => {
    const [pulled, as] = new RegExp(`\\bPull\\s+(?:an?\\s+|the\\s+)?${who}(?:\\s+as\\s+([\\w-]+))?\\s*\\.`, 'i').exec(using(code)) ?? [];
    const name = as ?? who;
    return pulled === undefined ? null : new RegExp(`\\bcast\\s+(?:${name}'s\\s+tug\\b|tug\\s+on\\s*\\(\\s*${name}\\b)`, 'i');
};
const asks = (code: string, who: 'hopper' | 'grace') => castOf(code, who)?.test(using(code)) ?? false;
/**
 * What the `tug` gave back goes somewhere. A variable it is put in, or worked into, has to be used
 * in its turn. Any other place it stands counts, so an unusual right answer is not refused.
 */
const uses = (code: string, who: 'hopper' | 'grace') => {
    const cast = castOf(code, who);
    const lines = using(code).split(/[.:](?=\s|$)/).map(line => {
        const [, defined, value, changed, next] = /\bDefine\s+(?:[\w-]+\s+)*?([\w-]+)\s+as\b([\s\S]*)|([\w-]+)\s+becomes\b([\s\S]*)/i.exec(line) ?? [];
        return { into: defined ?? changed, value: value ?? next ?? line };
    });
    const goesSomewhere = (what: RegExp, seen: string[]): boolean => lines.some(({ into, value }) =>
        what.test(value) && (into === undefined || (!seen.includes(into)
            && goesSomewhere(new RegExp(`(?<![\\w-])${into}(?![\\w-])`, 'i'), [...seen, into]))));
    return cast !== null && goesSomewhere(cast, []);
};
/** Everything that was asked for, whatever it printed. */
const didItAll = (a: Attempt) => asWritten(a.code) && tugsLikeGrace(a.code) && uses(a.code, 'hopper') && uses(a.code, 'grace') && loops(using(a.code));

export const modules: Lesson = {
    place: 'modules',
    title: 'Modules',
    steps: [
        // In the garden, at dusk, with something enormous in the ground between them.
        { kind: 'ground', scene: 'garden' },
        { kind: 'turnip' },
        { kind: 'enter', who: 'hopper' },
        { kind: 'enter', who: 'grace' },
        {
            kind: 'say', lines: [
                hopper("That's the biggest turnip I've *ever* seen! And it won't come *out!*"),
                grace('How hard did you tug?'),
                hopper('*Really* hard! And then a bit less. And then a bit less than that.'),
                grace("I go the other way. I start off gently, and tug harder every turn. Let's write them both down."),
            ],
        },

        // ── Beat 1: the same name twice ─────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${LOOSE}\n${LOOSE.replace('10 - turn', 'turn * 2')}\nState cast tug on (1).` },
        {
            kind: 'say', lines: [
                hopper("The top one's mine! It's nine on the first turn, and one less every time."),
                grace("And mine's under it. It's two on the first turn, then four, then six."),
                hopper('Will it run?'),
            ],
        },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [grace("There's nothing wrong with either of them. But look what they're called.")],
                [hopper('You saw it! They\'ve got the same *name!*')],
            ],
            after: [
                grace('They\'re both called `tug`. When we cast it, Cufet can\'t tell whose we mean.'),
                hopper('Then call yours something else!'),
                grace("But it's *my* tug, Hopper. Call yours something else."),
                hopper("But it's *my* tug!"),
                grace("...Then we'll each keep our own."),
            ],
        },

        // ── Beat 2: a module ────────────────────────────────────────────────────────────────
        { kind: 'write', who: 'grace', code: `${HOPPER}\nPull hopper.\n    State cast hopper's tug on (1).\nDone.` },
        {
            kind: 'say', lines: [
                grace("This is a **module**: a part of a program, with a name of its own. It's called `hopper`, and the `tug` inside it is his."),
                hopper("It's *me!* What'll it say?"),
            ],
        },
        {
            kind: 'predict',
            options: ['`9`', '`1`', '`10`'],
            correct: 0,
            reactions: [
                [hopper("*Nine!* That's how hard I tug when I'm not tired yet.")],
                [grace("That's which turn it is. His tug is ten, take away the turn.")],
                [grace("It starts from ten, and takes the turn away. So the first one is nine.")],
            ],
            after: [
                grace("It's described like an object, but it says `with module`. It has no fields, and you don't make a new one. You *pull* it."),
                grace("After `Pull hopper.`, you can use what's in there. `hopper's tug` is the `tug` that belongs to `hopper`."),
                hopper("*Pull hopper?* You're meant to pull the *turnip!*"),
            ],
        },

        // ── Beat 3: two modules, and one name in both ───────────────────────────────────────
        {
            kind: 'write', who: 'grace',
            code: `${HOPPER}\n${GRACE}\nPull hopper.\n    Pull grace.\n        State cast hopper's tug on (3).\n        State cast grace's tug on (3).\n    Done.\nDone.`,
        },
        {
            kind: 'say', lines: [
                grace("Now there's a module for me, too. One pull can go inside another, and then you can use us both."),
                hopper("It's the third turn! Type what they'll say!"),
            ],
        },
        {
            kind: 'predict-lines',
            slots: 2,
            right: [hopper('Both of them! You didn\'t mix us up *once!*')],
            wrong: [
                [hopper("Mine's ten, take away the turn. So that's *seven!*")],
                [grace("Mine's the turn, times two. So on the third one, it's six.")],
            ],
            after: [
                grace('Both of them are called `tug`, and it doesn\'t matter anymore. `hopper\'s` and `grace\'s` say whose it is.'),
            ],
        },

        // ── Beat 4: putting them back ───────────────────────────────────────────────────────
        {
            kind: 'write', who: 'hopper',
            code: `${HOPPER}\n${GRACE}\nPull hopper.\n    Pull grace.\n        State cast grace's tug on (1).\n    Done.\n    State cast hopper's tug on (1).\nDone.`,
        },
        { kind: 'say', lines: [hopper("I moved mine down a bit! Now it's after a `Done.` Will it run?")] },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 0,
            reactions: [
                [hopper('It does! That `Done.` was *hers!*')],
                [grace("It would be, for me! But that `Done.` goes with `Pull grace.`, so Hopper's still out.")],
            ],
            after: [
                grace('A `Done.` puts back whatever you pulled. The one that goes with `Pull grace.` puts me back, and the last one puts Hopper back.'),
                hopper('*Every* time?'),
                grace('Every time.'),
            ],
        },

        { kind: 'find', entries: ['module', 'pull-a-module'] },

        // ── Beat 5: both together (Make) ────────────────────────────────────────────────────
        // ★ The rabbits need it: it says on which turn the turnip comes out, and they tug that often.
        { kind: 'write', who: 'hopper', code: `${HOPPER}\n${TURNS}` },
        {
            kind: 'say', lines: [
                grace('A turnip that size takes a tug of *fourteen*.'),
                hopper('The most I can do is nine!'),
                grace("And I'd have to tug for *seven* turns. So let's both do it at once."),
                grace("Give me a module too, friend, and add us up. How hard do we tug together, on each turn?"),
            ],
        },
        {
            kind: 'exercise',
            task: 'Write a module called `grace`, with a `tug` that gives back `turn * 2`. Then pull both modules, go through `turns`, and say how hard the two of them tug together on each one.',
            goal: GOAL,
            done: a => sameWords(a, GOAL) && didItAll(a),
            hints: [
                [grace("Start with my module. It's just like Hopper's, with my name on it, and `turn * 2` where he has `10 - turn`.")],
                [hopper("Then pull us *both*, one inside the other, and put the `For each` in the middle! Each time around, it's my tug `+` Grace's tug.")],
                [grace("Here it is. Type it yourself, under Hopper's lines:",
                    `${GRACE}\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper's tug on (turn) + cast grace's tug on (turn).\n        Done.\n    Done.\nDone.`)],
            ],
            reactions: [
                {
                    // `Turn 1: 11`, or `9 + 2 = 11`.
                    case: 'the turns said too',
                    when: a => !sameWords(a, GOAL) && saidLines(a).length === GOAL.length && didItAll(a)
                        && GOAL.every((sum, i) => saidLines(a)[i]!.match(/\d+/g)?.includes(sum) ?? false),
                    lines: [grace("And you said more than I asked for! Now we can't lose count.")],
                    done: true,
                },
                // Her module
                {
                    case: "Grace's tug in Hopper's module",
                    when: a => refusedSaying(a, "'hopper' already has a method 'tug'"),
                    lines: [hopper("That's *my* module! It's already got a `tug` in it. Grace needs one of her own.")],
                },
                {
                    case: 'a module with fields',
                    when: a => refusedSaying(a, "has fields, so it can't be pulled")
                        || (a.outcome === 'refused' && /\bobject\s+grace\s+with\s*\(\s*[^\s)][^)]*\)\s*(?:and|with)\s+(?:an?\s+)?module\b/i.test(added(a.code))),
                    lines: [grace("A module has no fields, so it doesn't need the parentheses. It's just `Define object grace with module:`.")],
                },
                {
                    case: 'a rabbit with a capital',
                    when: a => refusedSaying(a, 'starts with a capital letter') && /'(?:Hopper|Grace)' starts/.test(a.output),
                    lines: [hopper("In a program, our names start *small!* It's `hopper`, and `grace`.")],
                },
                {
                    case: 'a module named with a capital',
                    when: a => refusedSaying(a, 'starts with a capital letter') && /\bobject\s+[A-Z]/.test(added(a.code)),
                    lines: [grace("Names start small, a module's too. And this one's mine, so it's `grace`.")],
                },
                {
                    case: "Grace's module inside Hopper's",
                    when: a => refusedSaying(a, "there is nothing named 'grace' to pull") && /\b10\s*-\s*turn\s*\.\s*Done\s*\.\s*Define\s+object\s+grace\b/i.test(a.code),
                    lines: [hopper("Hey, you've put Grace inside *my* module! Mine needs its last `Done.` before hers starts.")],
                },
                {
                    case: 'a self in the module',
                    when: a => a.outcome === 'refused' && /\b(?:self|this)\b/i.test(withoutTexts(added(a.code))),
                    lines: [grace("There's no `self` in Cufet, and we don't need one. The turn is handed to my `tug`, so it's just `turn`: `Return turn * 2.`")],
                },
                {
                    case: 'the module said another way',
                    when: a => a.outcome === 'refused' && /\bDefine\b[^\n]*\bmodule\b/i.test(withoutTexts(added(a.code))) && !HEADER.test(added(a.code)) && !/\bobject\s+[A-Z]/.test(added(a.code)) && !refusedSaying(a, 'there is nothing named'),
                    lines: [grace('That line goes like this: `Define object grace with module:`.')],
                },
                {
                    case: 'a module with no colon',
                    when: a => a.outcome === 'refused' && HEADER.test(added(a.code)) && !/\b(?:with|and)\s+(?:an?\s+)?module\s*:/i.test(added(a.code)),
                    lines: [grace('That line ends with a colon, and what belongs to the module goes on the lines under it.')],
                },
                {
                    case: 'an object that is no module',
                    when: a => refusedSaying(a, "is not a module, so it can't be pulled"),
                    lines: [hopper("That's an object, but it isn't a module yet! Put `with module` after its name: `Define object grace with module:`.")],
                },
                {
                    case: 'a book of Grace',
                    when: a => refusedSaying(a, 'is a book, so it is pulled as one'),
                    lines: [grace("I'm not a book! Mine says `with module`, just like Hopper's.")],
                },
                {
                    case: 'two loose tugs again',
                    when: a => refusedSaying(a, "'tug' is declared twice"),
                    lines: [grace("That's two of them side by side again, with one name. Put mine in a module called `grace`.")],
                },
                {
                    case: 'no function in the module',
                    when: a => a.outcome === 'refused' && /\bobject\s+grace\b[^:]*\bmodule\s*:\s*(?:Return|State|Define)\b/i.test(added(a.code)),
                    lines: [grace('That needs to go in a function, and the function goes in the module: `Bind number to tug, given (the number turn):`.')],
                },
                {
                    case: 'a tug with no Bind',
                    when: a => refusedSaying(a, "an object's body holds only") && NO_BIND.test(a.output),
                    lines: [grace('A function starts with `Bind`: `Bind number to tug, given (the number turn):`.')],
                },
                {
                    case: 'the module missing a Done',
                    when: a => (refusedSaying(a, "an object's body holds only") && !NO_BIND.test(a.output)) || refusedSaying(a, "expected 'object', but found"),
                    lines: [hopper("There's a `Done.` missing up there! The `tug` needs one, and so does the module it's in.")],
                },
                {
                    case: 'a tug that says no kind',
                    when: a => refusedSaying(a, "expected 'to', but found") && /\bBind\s+(?:the\s+)?(?:function\s+)?tug\b/i.test(added(a.code)),
                    lines: [grace('Say what it gives back first, and then its name: `Bind number to tug`.')],
                },
                {
                    case: 'a tug by another name',
                    when: a => HEADER.test(added(a.code)) && /\bmodule\s*:\s*Bind\s+number\s+to\s+(?:the\s+)?(?:function\s+)?(?!tug\b|the\b|function\b)[\w-]+/i.test(added(a.code)),
                    lines: [hopper("Call it `tug`, the same as mine! It's in Grace's own module, so nobody will mix them up.")],
                },
                {
                    case: 'a tug with no turn to go by',
                    when: a => refusedSaying(a, "'turn' isn't defined") && /\bBind\s+number\s+to\s+(?:the\s+)?(?:function\s+)?tug\s*:/i.test(added(a.code)),
                    lines: [grace('My `tug` has to be told which turn it is: `Bind number to tug, given (the number turn):`.')],
                },
                {
                    case: 'the tug where the turn goes',
                    when: a => refusedSaying(a, "'tug' is the function this line is in")
                        || (a.outcome === 'refused' && /\bReturn\s+(?:the\s+)?(?:2\s*\*\s*)?(?:the\s+)?tug\b/i.test(added(a.code))),
                    lines: [grace("Look inside my `tug`. It gives back the *turn*, times two: `Return turn * 2.`")],
                },
                {
                    case: 'a tug that is no number',
                    when: a => refusedSaying(a, 'this function is declared') && hasHerObject(a.code),
                    lines: [grace("How hard I tug is a number, so it's `Bind number to tug`.")],
                },
                {
                    case: 'a tug that gives nothing back',
                    when: a => refusedSaying(a, "method 'tug' is declared to give back a number"),
                    lines: [hopper("It worked out the number, and then it kept it! A function hands it over with `Return`.")],
                },
                // Pulling them
                {
                    case: 'two in one pull',
                    when: a => a.outcome === 'refused' && /\bPull\s+(?:hopper|grace)\s*(?:,|and\b|\+|&)/i.test(using(a.code)),
                    lines: [grace('One at a time! `Pull hopper.` first, and then `Pull grace.` inside it.')],
                },
                {
                    case: 'a colon after a pull',
                    when: a => a.outcome === 'refused' && /\bPull\s+(?:hopper|grace)\s*:/i.test(using(a.code)),
                    lines: [grace('A pull ends with a period, though it has a `Done.` too: `Pull hopper.`')],
                },
                {
                    case: 'pulled like a book',
                    when: a => refusedSaying(a, 'is not a book'),
                    lines: [hopper("Do I *look* like a book? It's just `Pull hopper.`!")],
                },
                {
                    case: 'any old rabbit pulled',
                    when: a => /\bPull\s+(?:an?|the)\s+rabbit\b/i.test(using(a.code)) && !sameWords(a, GOAL),
                    lines: [hopper("That's any old rabbit. We want *me!* `Pull hopper.`")],
                },
                {
                    case: 'the word module in a pull',
                    when: a => a.outcome === 'refused' && /\bPull\s+(?:(?:an?|the)\s+)?(?:module|object)\b/i.test(using(a.code)),
                    lines: [grace('Its name is all it needs: `Pull hopper.`')],
                },
                {
                    case: 'only the tug pulled',
                    when: a => a.outcome === 'refused' && /\bPull\s+(?:(?:hopper|grace)'s\b|tug\b)/i.test(using(a.code)),
                    lines: [grace('You pull the whole module, and ask it for the `tug` afterward: `Pull hopper.`')],
                },
                {
                    case: 'a name pulled in quote marks',
                    when: a => a.outcome === 'refused' && /\bPull\s+"/i.test(added(a.code)),
                    lines: [hopper("My name isn't something to say here, so it has no quote marks! `Pull hopper.`")],
                },
                {
                    case: 'another word for Pull',
                    when: a => a.outcome === 'refused' && /^\s*(?:Import|Use|Using|Include|Open|Bring|Load|Require|Get|Take|Call)\s+(?:the\s+)?(?:module\s+)?(?:hopper|grace)\b/im.test(using(a.code)),
                    lines: [hopper("The word is `Pull`! `Pull hopper.`")],
                },
                {
                    case: 'a tug after the Done',
                    when: a => a.outcome === 'refused' && /'(?:hopper|grace)' was defined on line \d+, inside a block that has ended/.test(a.output),
                    lines: [grace("One of us has gone back by then. Whatever asks for a `tug` goes before that module's `Done.`")],
                },
                {
                    case: 'pulled one after the other',
                    when: a => refusedSaying(a, 'inside a block that has ended'),
                    lines: [grace("What you define after a pull is gone at its `Done.` Put one pull inside the other, and you can use us both at once.")],
                },
                {
                    case: 'nothing by that name to pull',
                    when: a => refusedSaying(a, 'there is nothing named'),
                    lines: [grace("There's no module by that name. Check that it's spelled the same way in both places.")],
                },
                {
                    case: 'somebody not pulled',
                    when: a => refusedSaying(a, "'hopper' isn't defined") || refusedSaying(a, "'grace' isn't defined"),
                    lines: [grace("You can't use what's in a module until you pull it, and there are two of us. `Pull hopper.`, and then `Pull grace.` inside it.")],
                },
                {
                    case: 'a pull or a loop without its Done',
                    when: a => refusedSaying(a, "expected 'Done.', but the file ended") || refusedSaying(a, "and the file ended before its 'Done.'"),
                    lines: [hopper('Count the `Done.`s at the end! The loop needs one, and so does each pull.')],
                },
                {
                    case: 'one Done more than the blocks',
                    when: a => refusedSaying(a, 'expected an instruction') && refusedSaying(a, "but found the word 'Done'"),
                    lines: [grace("There's one `Done.` too many. At the end you need three: for the loop, and for each pull.")],
                },
                // Asking for a tug
                {
                    case: "a name and a tug with no 's",
                    when: a => a.outcome === 'refused' && /\b(?:hopper|grace)[-. ]tug\b/i.test(using(a.code)),
                    lines: [hopper("It's *my* tug, so it needs an `'s`: `hopper's tug`!")],
                },
                {
                    case: "nobody's tug",
                    when: a => refusedSaying(a, "'tug' isn't defined"),
                    lines: [grace("*Whose* tug? There are two of them: `hopper's tug`, and `grace's tug`.")],
                },
                {
                    case: 'a tug with no cast',
                    when: a => a.outcome === 'refused' && /(?<!\bcast\s+)\b(?:hopper|grace)'s\s+tug\b/i.test(using(a.code)),
                    lines: [hopper("A `tug` is a function, so it needs a `cast`: `cast hopper's tug on (turn)`!")],
                },
                {
                    case: 'the tug of somebody',
                    when: a => a.outcome === 'refused' && /\btug\s+of\s+(?:hopper|grace)\b/i.test(using(a.code)),
                    lines: [grace("With a function, it's said the other way around: `cast hopper's tug on (turn)`.")],
                },
                {
                    case: 'a tug with no on',
                    when: a => a.outcome === 'refused' && /'s\s+tug\s*(?:\b(?:with|for|at|to|given|from|in)\s*)?\(/i.test(using(a.code)),
                    lines: [grace("The turn goes after an `on`: `cast hopper's tug on (turn)`.")],
                },
                {
                    case: 'a tug on no turn',
                    when: a => refusedSaying(a, 'but was given 0'),
                    lines: [hopper("On *which* turn? It matters! `cast hopper's tug on (turn)`.")],
                },
                {
                    case: "a curly mark in hopper's",
                    when: a => a.outcome === 'refused' && /\b(?:hopper|grace)[\u2018\u2019]s\b/i.test(a.code),
                    lines: [hopper("That mark's the curly kind! Cufet needs the straight one: `hopper's`.")],
                },
                {
                    case: 'and for adding',
                    when: a => refusedSaying(a, "'and' is a gate") || (a.outcome === 'refused' && /\)\s*(?:plus|added\s+to)\b/i.test(using(a.code))),
                    lines: [grace('To add two numbers up, put a `+` between them.')],
                },
                {
                    case: 'the tugs in quote marks',
                    when: a => refusedSaying(a, 'arithmetic requires numbers on both sides') && /"[^"\n]*\{[^"\n]*'s\s+tug\b[^"\n]*"\s*\+|\+\s*"[^"\n]*\{[^"\n]*'s\s+tug\b/i.test(added(a.code)),
                    lines: [grace("In quote marks they're words, and words can't be added up. Take the quote marks off, and the curly brackets too.")],
                },
                {
                    case: 'made new, and refused',
                    when: a => a.outcome === 'refused' && HEADER.test(added(a.code)) && /\bnew\s+(?:hopper|grace)\b/i.test(using(a.code)),
                    lines: [grace("You don't make a new one of a module. You pull it: `Pull grace.`")],
                },
                {
                    case: 'all the turns at once',
                    when: a => refusedSaying(a, 'you passed a series of numbers'),
                    lines: [hopper("That's all five turns at once! Go through `turns` with `For each`, and ask about one `turn`.")],
                },
                {
                    case: 'no loop through the turns',
                    when: a => refusedSaying(a, "'turn' isn't defined") && !loops(using(a.code)),
                    lines: [grace("There's no `turn` yet. The loop makes one each time around: `For each turn in turns, repeat:`.")],
                },
                {
                    case: 'a hole round the sum',
                    when: a => refusedSaying(a, "found the mark '{'") && withoutTexts(added(a.code)).includes('{'),
                    lines: [grace("A hole only goes inside quote marks. A number doesn't need one, so leave the curly brackets off.")],
                },
                // It ran
                {
                    case: 'nothing under the turns',
                    when: a => a.outcome === 'ran' && asWritten(a.code) && added(a.code).trim() === '',
                    lines: [hopper("That's only my half! Grace needs a module of her own, underneath.")],
                },
                {
                    case: "Hopper's half changed",
                    when: a => a.outcome === 'ran' && !asWritten(a.code),
                    lines: [hopper("Something's different up there! Put my module and the `turns` back the way they were, and write yours underneath.")],
                },
                {
                    case: 'a module, and nobody pulled',
                    when: a => a.outcome === 'ran' && saidLines(a).length === 0 && hasHerModule(a.code) && !/\bPull\b/i.test(using(a.code)),
                    lines: [grace("That's my module! Now pull us both, and go through `turns`.")],
                },
                {
                    case: 'tugged, and never said',
                    when: a => a.outcome === 'ran' && saidLines(a).length === 0,
                    lines: [hopper("We tugged and *tugged*, and nobody said how hard! It needs a `State`.")],
                },
                {
                    case: 'made new, and no module',
                    when: a => a.outcome === 'ran' && /\bnew\s+grace\b/i.test(using(a.code)) && !HEADER.test(added(a.code)),
                    lines: [grace("That's an object, and I asked for a module: `Define object grace with module:`. Then you don't have to make a new one. You just pull it.")],
                },
                {
                    case: 'made new, and not pulled',
                    when: a => a.outcome === 'ran' && /\bnew\s+(?:hopper|grace)\b/i.test(using(a.code)),
                    lines: [grace("That works, but there's only one of me! You don't have to make a module. Pull it: `Pull grace.`")],
                },
                {
                    case: 'a module with another name',
                    when: a => a.outcome === 'ran' && !hasHerModule(a.code) && /\bDefine\s+object\s+(?!(?:grace|hopper)\s)[\w-]+\s[^:.]*\bmodule\b/i.test(added(a.code)),
                    lines: [grace("That's a good module! But it's mine, so call it `grace`.")],
                },
                {
                    case: "Grace's tug left loose",
                    when: a => a.outcome === 'ran' && !hasHerModule(a.code) && /\bBind\s+number\s+to\b/i.test(added(a.code)),
                    lines: [grace("That's how I tug! But it isn't in anything, so nobody can tell it's mine. Put it in a module called `grace`.")],
                },
                {
                    case: 'the tugs worked out by hand',
                    when: a => a.outcome === 'ran' && !hasHerModule(a.code) && sameWords(a, GOAL),
                    lines: [grace("Right numbers! But my half isn't anywhere. Write me a module called `grace`, with a `tug` in it, and ask for that.")],
                },
                {
                    case: 'not how Grace tugs',
                    when: a => a.outcome === 'ran' && hasHerModule(a.code) && !tugsLikeGrace(a.code),
                    lines: [grace("That isn't how I tug. It's two on the first turn, then four, then six. So my `tug` gives back `turn * 2`.")],
                },
                {
                    case: 'somebody never asked',
                    when: a => sameWords(a, GOAL) && !(asks(a.code, 'hopper') && asks(a.code, 'grace')),
                    lines: [grace("Right numbers! But you did some of the tugging yourself. Ask for `hopper's tug` and `grace's tug`, and add those.")],
                },
                {
                    case: 'asked, and never used',
                    when: a => sameWords(a, GOAL) && !(uses(a.code, 'hopper') && uses(a.code, 'grace')),
                    lines: [hopper("You asked us how hard we tug, and then you didn't *use* it! Add up what we gave you.")],
                },
                {
                    case: 'one turn after another',
                    when: a => sameWords(a, GOAL) && !loops(using(a.code)),
                    lines: [grace("Right numbers! But the next turnip might take *twenty* turns. Go through `turns` with `For each`, and it won't matter.")],
                },
                {
                    case: 'only the turn it comes out',
                    when: a => numbersSaid(a) === '4' || (numbersSaid(a) === '14' && loops(using(a.code))),
                    lines: [hopper("You found it already! But show us all the turns, so we can see it coming.")],
                },
                {
                    case: 'stopped at fourteen',
                    when: a => numbersSaid(a) === '11 12 13 14',
                    lines: [hopper("You stopped when it's out! That's clever. But say the last turn too, in case it hangs on.")],
                },
                {
                    case: 'only one of the turns',
                    when: a => /^1[1-5]$/.test(numbersSaid(a)),
                    lines: [grace("That's one turn. Go through `turns` with `For each`, and say how hard we tug on every one.")],
                },
                {
                    case: 'the same turn every time',
                    when: a => /^(1[1-5])(?: \1){4}$/.test(numbersSaid(a)),
                    lines: [hopper("That's the same turn, five times over! Give each `tug` the `turn` it's on.")],
                },
                {
                    case: 'only one rabbit',
                    when: a => /^(?:9 8 7 6 5|2 4 6 8 10)$/.test(numbersSaid(a)),
                    lines: [grace("That's only one of us. Add the two tugs together, on each turn.")],
                },
                {
                    case: 'both tugs, and not added',
                    when: a => /^(?:9 2 8 4 7 6 6 8 5 10|2 9 4 8 6 7 8 6 10 5|9 8 7 6 5 2 4 6 8 10|2 4 6 8 10 9 8 7 6 5)$/.test(numbersSaid(a)),
                    lines: [hopper("That's how hard we *each* tug! But we're doing it together, so add them up with a `+`.")],
                },
                {
                    case: 'Hopper twice',
                    when: a => numbersSaid(a) === '18 16 14 12 10',
                    lines: [hopper("That's *two* of me! One of those is meant to be `grace's tug`.")],
                },
                {
                    case: 'Grace twice',
                    when: a => numbersSaid(a) === '4 8 12 16 20',
                    lines: [grace("That's two of me. One of those should be `hopper's tug`.")],
                },
                {
                    case: 'one tug taken from the other',
                    when: a => /^(?:7 4 1 -2 -5|-7 -4 -1 2 5)$/.test(numbersSaid(a)),
                    lines: [grace("That takes one tug away from the other. We're both pulling the same way, so add them.")],
                },
                {
                    case: 'every turn in one number',
                    when: a => numbersSaid(a) === '65',
                    lines: [hopper("*Sixty-five?* That's all the turns added up! Say how hard we tug on each one.")],
                },
                {
                    case: 'each turn on top of the last',
                    when: a => numbersSaid(a) === '11 23 36 50 65',
                    lines: [grace("That keeps the turns before, and adds to them. Each turn is a new tug, so start again each time around.")],
                },
                {
                    case: 'the turns all on one line',
                    when: a => saidLines(a).length === 1 && numbersSaid(a) === '11 12 13 14 15',
                    lines: [grace('Those are the right numbers, all in one go. Say each one on a line of its own.')],
                },
                {
                    case: 'the words of the tugs',
                    when: a => saidLines(a).some(line => /\btug\b/i.test(line)),
                    lines: [hopper('It only said the words! Take off the quote marks, and it\'ll work them out.')],
                },
                {
                    case: 'the tugs and more',
                    when: a => saidLines(a).length > GOAL.length && GOAL.every(sum => saidLines(a).some(line => line.trim() === sum)),
                    lines: [grace('Everything we need is there, and then some. Say one line for each turn.')],
                },
            ],
            success: [
                grace("Eleven, twelve, thirteen, *fourteen*. That's the fourth turn."),
                hopper('Only *four?* Come on, come on!'),
            ],
        },

        // Four tugs, both together. It comes out on the fourth.
        { kind: 'heave' },
        {
            kind: 'say', lines: [
                grace("It's *out!* There. All d—"),
                hopper("*Don't say it!*"),
            ],
        },
        { kind: 'map' },
    ],
};

/** An object called grace, module or not. */
function hasHerObject(code: string): boolean { return /\bDefine\s+object\s+grace\b/i.test(added(code)); }
