// Tasks: a place in the garden, at dusk, between two raspberry bushes. The words are
// tutorial/garden-14-tasks-draft.md's; change them there first, then here.
//
// ★ It is reached from Rabbits, and leans on its `Pull a rabbit.` and `Done.`, and on the nine lessons.
// Nothing Rabbits' story said is needed.
//
// ★ The rabbits need it: it is nearly dark, there is time for one bush, and neither of them can be
// trusted to count. So they pull a rabbit that counts both at once, one with each eye, and each count is a task.
// It never leaves the middle: a rabbit that hopped from one bush to the other would be doing one after the other.
//
// ★ What is on the bushes is what is in the program: 2, 0 and 3 on the left one's branches, and 1, 4 and 2
// on the right one's (`BERRIES` in characters.ts). A task adds up what the player can see.
//
// ★ Which task goes first is never asked. Cufet doesn't promise it, though here it comes out the same every
// time; the first prediction is about what can be counted on, and that is only the `Done.`

import { markMissing, outputLines, withoutTexts, words } from './judge';
import type { Attempt } from './judge';
import type { Lesson, Line } from './lesson';

const grace = (text: string, answer?: string): Line => ({ who: 'grace', text, ...(answer ? { answer } : {}) });
const hopper = (text: string, answer?: string): Line => ({ who: 'hopper', text, ...(answer ? { answer } : {}) });

const LEFT = '    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.';
const RIGHT = '    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.';
const GOAL = ['Right!'];

const refusedSaying = (a: Attempt, fragment: string) =>
    a.outcome === 'refused' && a.output.includes(fragment);
const wantsAPeriod = (a: Attempt) => a.output.includes('this line needs a period at the end');
/** The line Cufet's message names, without what its texts say. */
const lineNamed = (a: Attempt) => {
    const at = /\bHere on line (\d+)/.exec(a.output) ?? /\bline (\d+)/i.exec(a.output);
    return withoutTexts(a.code.split('\n')[Number(at?.[1]) - 1] ?? '');
};
/** Refused, with `slip` in the line Cufet's message names. */
const slipThere = (a: Attempt, slip: RegExp) => a.outcome === 'refused' && !wantsAPeriod(a) && slip.test(lineNamed(a));

const STARTS = /\bstart\s+(?:(?:a|an|the)\s+)?task\b(?:\s+as\s+(?:the\s+)?([\w-]+))?/gi;
const AWAITS = /\bawaited\s+(?:result\s+)?of\s+(?:the\s+)?([\w-]+)/gi;
const starts = (code: string) => [...withoutTexts(code).matchAll(STARTS)];
/** The tasks whose results it asks for, in a line of code or in a text's curly brackets. */
const awaited = (code: string) => new Set([...code.matchAll(AWAITS)].map(m => m[1]!.toLowerCase()));
/** A task started inside another one's block, before that one's `Done.` */
const nested = (code: string) => {
    let open = 0, inside = 0;                          // how many blocks are open, and at which one a task began
    for (const line of withoutTexts(code).split('\n')) {
        const task = line.search(STARTS) >= 0;
        if (task && inside > 0) return true;
        if (/^\s*Done\b/i.test(line)) { if (open === inside) inside = 0; open--; }
        else if (/^\s*Pull\b/i.test(line) || /:\s*$/.test(line)) { open++; if (task) inside = open; }
    }
    return false;
};
/** Both were started before anybody was waited for. */
const bothAtOnce = (code: string) => {
    const [, second] = starts(code), wait = withoutTexts(code).search(/\bawaited\b/i);
    return second !== undefined && !nested(code) && (wait < 0 || second.index < wait);
};

const said = (a: Attempt) => a.outcome === 'ran' ? words(outputLines(a.output).join(' ')) : '';
const saysLeft = (a: Attempt) => /\bleft\b/.test(said(a));
/** It says the right one, and not the left one, whatever is said around it. */
const right = (a: Attempt) => /\bright\b/.test(said(a)) && !saysLeft(a);
const asks = (code: string) => /\b(?:If|when|Judge)\b/i.test(withoutTexts(code));
/** A number typed into the question, in place of what a task counted. Nothing is wrong with asking about 0. */
const typedIn = (code: string) => withoutTexts(code).split('\n').some(line => /\b(?:If|when|Judge)\b/i.test(line) && /\b[1-9]\d*\b/.test(line));
/** It could have said the left one: that is in one of its texts, too. */
const bothAnswers = (code: string) => /\bleft\b/i.test((code.match(/"[^"\n]*"/g) ?? []).join(' ').replace(/\{[^}]*\}/g, ''));

export const tasks: Lesson = {
    place: 'tasks',
    title: 'Tasks',
    steps: [
        // In the garden, at dusk, between two raspberry bushes.
        { kind: 'ground', scene: 'garden' },
        { kind: 'raspberries' },
        { kind: 'enter', who: 'grace' },
        { kind: 'enter', who: 'hopper' },
        {
            kind: 'say', lines: [
                hopper('*Raspberries!* Two whole bushes!'),
                grace("It's nearly dark. We only have time for one of them. Which one has more?"),
                hopper("You count that one, and I'll count this one!"),
                grace("You'd eat them, Hopper."),
                hopper("I'd count them *first!*"),
                grace("We'll pull a rabbit. It can count both of them at once."),
            ],
        },

        // ── Beat 1: both at once (Predict) ──────────────────────────────────────────────────
        {
            kind: 'write', who: 'grace',
            code: 'Pull a rabbit.\n    Have rabbit start a task:\n        State "Looking at the left one!".\n    Done.\n    Have rabbit start a task:\n        State "Looking at the right one!".\n    Done.\n    State "Here I go!".\nDone.\nState "All counted!".',
        },
        {
            kind: 'say', lines: [
                grace("`Have rabbit start a task:` gets it started on what's in the block. The rabbit doesn't wait for that to be over, so it can have two going at once."),
                hopper('How can it look at *both?*'),
                grace("It has an eye on each side, Hopper."),
            ],
        },
        {
            kind: 'predict',
            question: 'Which of these can you be sure of?',
            options: ['`All counted!` comes last', '`Looking at the left one!` comes first', '`Here I go!` comes first'],
            correct: 0,
            shows: 'All counted!',
            then: [{ kind: 'count', bushes: ['left', 'right'] }],
            reactions: [
                [hopper('*Both* of them? *Already?*')],
                [grace("It's the first one that gets started. But they're both going at once, so it might not be the first one to say anything.")],
                [grace("It did this time! But the rabbit isn't waiting for the tasks, and they aren't waiting for the rabbit, so you can't count on it.")],
            ],
            after: [
                grace("Once they're started, there's no telling which goes first. But the rabbit's `Done.` waits until every task is over. So what comes after it always comes last."),
            ],
        },

        { kind: 'find', entries: ['task'] },

        // ── Beat 2: a task can't change what's outside it (Will it run?) ─────────────────────
        {
            kind: 'say', lines: [
                hopper("But how many *are* there? It didn't say!"),
                grace('Well, the left one has 2 on one branch, 0 on the next, and then 3.'),
                hopper('Then it can write that *down* for us!'),
            ],
        },
        {
            kind: 'write', who: 'hopper',
            code: 'Define berries as 0.\nPull a rabbit.\n    Have rabbit start a task:\n        The berries becomes 2 + 0 + 3.\n    Done.\nDone.\nState berries.',
        },
        {
            kind: 'predict',
            asks: 'runs',
            options: ['Runs', 'Refused'],
            correct: 1,
            reactions: [
                [grace("It looks like it should! But whose `berries` would the task be changing?")],
                [hopper('But I made it just for *that!*')],
            ],
            after: [
                grace("A task gets its own copy of whatever it uses from outside. If it changed its copy, ours would still be 0. So Cufet doesn't let it."),
                hopper('Then how does it *tell* us?'),
            ],
        },

        // ── Beat 3: what it gives back (Predict) ────────────────────────────────────────────
        {
            kind: 'write', who: 'grace',
            code: `Pull a rabbit.\n${LEFT}\n    State the awaited result of left.\nDone.`,
        },
        {
            kind: 'say', lines: [
                grace("With `Return`, the way a function does. `as left` gives the task a name, and `the awaited result of left` is what it gives back."),
            ],
        },
        {
            kind: 'predict',
            options: ['`5`', '`left`', "Nothing: it isn't done yet"],
            correct: 0,
            then: [{ kind: 'count', bushes: ['left'] }],
            reactions: [
                [hopper('*Five!* On the left one!')],
                [grace("That's only what the task is called. What it gave back is the number.")],
                [grace("It might not be! But that's what `awaited` is for.")],
            ],
            after: [
                grace('However long the counting takes, the program waits there until that task is over.'),
            ],
        },

        { kind: 'find', entries: ['awaited-result'] },

        // ── Beat 4: which has more (Make) ───────────────────────────────────────────────────
        // ★ The rabbits need it: it is which bush they go to.
        { kind: 'write', who: 'grace', code: `Pull a rabbit.\n${LEFT}\nDone.` },
        {
            kind: 'say', lines: [
                grace("That's the left one. Now you start a task for the right one, friend: it has 1, 4 and 2. And then have it say which one has more."),
                hopper("And start them *both* before you wait for anything! It's nearly *dark!*"),
            ],
        },
        {
            kind: 'exercise',
            task: 'Start a second task, to count the right bush: 1, 4 and 2. Then compare what the two of them give back, and say which bush has more: `Left!` or `Right!`',
            goal: GOAL,
            done: a => right(a) && bothAtOnce(a.code) && awaited(a.code).size > 1 && asks(a.code) && !typedIn(a.code) && bothAnswers(a.code),
            hints: [
                [grace("The second task is like the first one: `Have rabbit start a task as right:`, and what it gives back, and its own `Done.` It goes after the first one's `Done.`")],
                [hopper("Then wait for one! `Define found as the awaited result of left.`"),
                    grace('And then it needs an `If`: is `found` less than `the awaited result of right`?')],
                [grace('Here it is. Type it yourself:',
                    `Pull a rabbit.\n${LEFT}\n${RIGHT}\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.`)],
            ],
            reactions: [
                // Starting a task
                {
                    case: 'a task inside a task',
                    when: a => a.outcome !== 'empty' && !wantsAPeriod(a) && nested(a.code),
                    lines: [grace("The second task is inside the first one. Put it after the first one's `Done.`, so that the rabbit starts them both.")],
                },
                {
                    case: 'a rabbit that has a word too many',
                    when: a => slipThere(a, /^\s*Have\s+(?:an?|the)\s+rabbit\b/i),
                    lines: [hopper("It's only `rabbit`! `Have rabbit start a task`!")],
                },
                {
                    case: 'a task with no colon',
                    when: a => refusedSaying(a, "expected ':'") && slipThere(a, /\bstart\s+(?:a\s+)?task(?:\s+as\s+[\w-]+)?\s*(?:\.|\breturn\b|$)/i),
                    lines: [grace("That line ends with a colon. What comes after it, down to the task's `Done.`, is what the task does.")],
                },
                {
                    case: 'another way to start a task',
                    when: a => !markMissing(a) && (refusedSaying(a, "expected 'task'") || slipThere(a, /\btask\b/i)) && !refusedSaying(a, 'requires an active rabbit') && !refusedSaying(a, 'this task changes') && !slipThere(a, /^\s*Have\s+rabbit\s+start\s+(?:a\s+)?task\s+as\s+[a-z][\w-]*\s*:\s*$/),
                    lines: [grace('The words are `Have rabbit start a task as right:`.')],
                },
                {
                    case: 'no rabbit to start it',
                    when: a => refusedSaying(a, 'requires an active rabbit') && !/^\s*Pull\s+an?\s+[\w-]+\s*\./im.test(a.code),
                    lines: [hopper("There's no rabbit to start it! First comes `Pull a rabbit.`")],
                },
                {
                    case: 'a task with no rabbit',
                    when: a => refusedSaying(a, 'requires an active rabbit') && /^\s*Pull\s+(?:an?\s+|the\s+)?(?:\w+\s+)?rabbit\b/im.test(a.code),
                    lines: [grace("The rabbit's gone by then, so nobody's there to start it. Put the task above the rabbit's `Done.`")],
                },
                {
                    case: 'a second task to ask for',
                    when: a => /'[\w-]+' isn't defined/.test(a.output) && a.outcome === 'refused' && slipThere(a, /\bawaited\b/i) && starts(a.code).length > 1,
                    lines: [grace("No task has that name. Each one needs a name of its own, so you can ask for what it gives back: `Have rabbit start a task as right:`.")],
                },
                // What a task gives back
                {
                    case: 'a task that says it',
                    when: a => refusedSaying(a, 'this task has no return value'),
                    lines: [grace("That task says something, but it doesn't give anything back. To give the number back, it has to `Return` it.")],
                },
                {
                    case: 'a number and nothing done with it',
                    when: a => refusedSaying(a, "on its own doesn't do anything: to give it back") && slipThere(a, /^\s*\(?\d/),
                    lines: [grace("The task has the number. To give it back, it has to `Return` it.")],
                },
                {
                    case: 'branches not added up',
                    when: a => slipThere(a, /\bReturn\s*\(?\s*\d+\s*(?:,|and\b)/i) || (refusedSaying(a, 'ordering works on numbers') && /\bseries\b/i.test(withoutTexts(a.code))),
                    lines: [grace('Add them up, with a `+` between them: `1 + 4 + 2`.')],
                },
                {
                    case: 'a task that changes something outside',
                    when: a => refusedSaying(a, 'this task changes'),
                    lines: [grace("A task only has a copy of that. Have it `Return` the number, and ask for `the awaited result of` the task.")],
                },
                {
                    case: 'a Return outside a task',
                    when: a => refusedSaying(a, "'Return' is used outside a function"),
                    lines: [grace("Only a task can `Return` something here. Out here, `State` says which bush it is.")],
                },
                // Waiting for it
                {
                    case: "only the task's name",
                    when: a => refusedSaying(a, "a task's name is only used to wait for it"),
                    lines: [grace("That's only what the task is called. For what it gives back, put `the awaited result of` in front.")],
                },
                {
                    case: "a variable with a task's name",
                    when: a => refusedSaying(a, 'is already defined in this scope'),
                    lines: [grace("That's already what the task is called. Call what it gives back something else, like `found`.")],
                },
                {
                    case: 'asked for when the rabbit has gone',
                    when: a => refusedSaying(a, 'inside a block that has ended'),
                    lines: [grace("When the rabbit goes, so do its tasks, and what they gave back. Ask for it above the rabbit's `Done.`")],
                },
                {
                    case: 'a word Cufet keeps',
                    when: a => refusedSaying(a, 'is a word Cufet has taken') && !refusedSaying(a, "'as' is a word"),
                    lines: [grace('Cufet uses that word for something else, so it can\'t be a name. Try another one, like `found`.')],
                },
                {
                    case: 'another way to wait',
                    when: a => slipThere(a, /\b(?:a?wait(?:ed|ing|s)?|results?)\b/i) && awaited(lineNamed(a)).size === 0,
                    lines: [grace('The words are `the awaited result of left`.')],
                },
                {
                    case: 'a task or a rabbit with no Done',
                    when: a => refusedSaying(a, "expected 'Done.', but the file ended"),
                    lines: [grace("One block never ends. The rabbit's needs a `Done.`, and so does each task's.")],
                },
                // Ran
                {
                    case: 'no task',
                    when: a => a.outcome === 'ran' && starts(a.code).length === 0,
                    lines: [hopper("Nobody even *looked!*"), grace('Have the rabbit start a task for each bush.')],
                },
                {
                    case: 'only one task',
                    when: a => a.outcome === 'ran' && starts(a.code).length === 1,
                    lines: [grace("That only counts one of them. Start another task, for the other bush, after the first one's `Done.`")],
                },
                {
                    case: 'both bushes said',
                    when: a => saysLeft(a) && /\bright\b/.test(said(a)),
                    lines: [hopper("It says *both!* We only have time for *one!*"), grace('Ask which is more with an `If`, and put the other one after `Otherwise`.')],
                },
                {
                    case: 'how many, and not which',
                    when: a => /\d/.test(said(a)) && !right(a) && !saysLeft(a),
                    lines: [hopper("That's how *many!* Which bush do we *go* to?")],
                },
                {
                    case: 'nothing said about the bushes',
                    when: a => a.outcome === 'ran' && !right(a) && !saysLeft(a),
                    lines: [hopper('So which one *is* it? It never said!')],
                },
                {
                    case: 'the right bush counted wrong',
                    when: a => saysLeft(a) && !/\b7\b/.test(a.code) && !['1', '4', '2'].every(n => new RegExp(`(?<![\\w-])${n}\\b`).test(withoutTexts(a.code).replace(/2\s*\+\s*0\s*\+\s*3/, ''))),
                    lines: [grace('The right bush has 1, 4 and 2 on its branches. Is that what the second task adds up?')],
                },
                {
                    case: 'the bush with fewer',
                    when: saysLeft,
                    lines: [grace("There are 5 on the left one, and 7 on the right one. So that's the one with *fewer!* It's the wrong way around.")],
                },
                {
                    case: 'the bush typed out',
                    when: a => right(a) && !asks(a.code),
                    lines: [hopper('You just *said* right!'), grace('It would say that even if the left one had more. Compare what they gave back, with an `If`.')],
                },
                {
                    case: 'compared with a number typed in',
                    when: a => right(a) && typedIn(a.code),
                    lines: [grace("You put that number in yourself. Compare what one of them gave back with what the other one did.")],
                },
                {
                    case: 'only one waited for',
                    when: a => right(a) && awaited(a.code).size < 2,
                    lines: [grace("It only asked one of them. To know which bush has more, it needs what they *both* gave back.")],
                },
                {
                    case: 'one after the other',
                    when: a => right(a) && !bothAtOnce(a.code),
                    lines: [hopper("Hey! It didn't *start* the second one until the first one was *done!*"), grace('Start both of the tasks, and then wait.')],
                },
                {
                    case: 'only one thing it can say',
                    when: a => right(a) && !bothAnswers(a.code),
                    lines: [grace("That's right. But if the left one had more, it wouldn't say so. Put that after an `Otherwise`.")],
                },
            ],
            success: [
                hopper('There it *goes!*'),
            ],
        },
        { kind: 'count', bushes: ['left', 'right'] },
        {
            kind: 'say', lines: [
                hopper('It says *right!*'),
                grace("Then right it is."),
            ],
        },
        // ★ While they are at the right one, the brown rabbit comes back to the left one.
        { kind: 'feast' },
        {
            kind: 'say', lines: [
                hopper("There's still time for the *left* one!"),
                hopper('...Where did they all *go?*'),
                grace('It did count them first.'),
            ],
        },
        { kind: 'map' },
    ],
};
