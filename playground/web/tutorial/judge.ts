// How an attempt is judged. No browser and no Monaco in here, on purpose: test/tutorial.test.mjs
// bundles this file with the lessons and runs every scripted reaction against the REAL wasm build,
// so a reaction whose program no longer produces the output it was written for fails a test rather
// than silently never firing.

import type { Reaction } from './lesson';

/** What happened when the player (or a test) pressed Run. */
export type Outcome =
    | 'ran'        // the program ran; `output` is everything it printed, a runtime error included
    | 'refused'    // the checker refused it; `output` is Cufet's message
    | 'empty'      // there was nothing to run, so nothing was run
    | 'timeout'    // it ran past the time limit and was stopped
    | 'died';      // the runtime itself ended

export interface Attempt {
    code: string;
    outcome: Outcome;
    output: string;
    /**
     * For a program that read from the input: what was typed, line by line (null: no answer, and none to
     * come), and what it printed before the first, between them, and after the last.
     */
    typed?: (string | null)[];
    printed?: string[];
    /** In an exercise with `tries` (lesson.ts): the same program again, once with each of those answers. */
    tries?: Attempt[];
    /** In an exercise that goes over several Runs (lesson.ts, `overRuns`): which Run this is, from 1. */
    run?: number;
}

/** The files `code` names, so that an exercise can start again without them. */
export function filesNamed(code: string): string[] {
    return [...code.matchAll(/\bthe\s+file\s+"([^"{}\\\n]+)"|"([\w./ -]+\.\w+)"/gi)].map(m => (m[1] ?? m[2])!);
}

/**
 * Which Run comes after `run`, in an exercise that goes over several: the next one when `attempt` was right
 * so far, the same one when it never ran, and otherwise the first again. Shared by the page and the test.
 */
export function runAfter(run: number, attempt: Attempt, reaction?: Reaction): number {
    if (reaction?.carriesOn) return run + 1;
    return attempt.outcome === 'refused' || attempt.outcome === 'empty' ? run : 1;
}

/** A program that removes `files`, whichever of them are there. Shared by the page and the test. */
export function withoutFiles(files: Iterable<string>): string {
    return [...files].map(file => `If the path "${file}" is a file:\n    Try to:\n        Remove the file "${file}".\n    Done.\n    In case of failure:\n        State the message of the failure.\n    Done.\nDone.`).join('\n');
}

/**
 * The words of `text`, for the words-only judging the first lessons use (tutorial/DESIGN.md: "The
 * first writing exercises judge the words only. Punctuation and capital letters are ignored").
 *
 * ★ An apostrophe joins rather than splits, so "Who's" is one word and stays "whos", not "who s".
 * ★ The minus sign of a number is a word: "I hopped -10 times!" counted as ten (found by breaking right answers).
 */
export function words(text: string): string {
    return text
        .toLowerCase()
        .replace(/['’]/g, '')
        .replace(/(?<![\p{L}\p{N}])-(?=\d)/gu, ' minus ')
        .replace(/[^\p{L}\p{N}]+/gu, ' ')
        .trim();
}

/** The output's non-blank lines. */
export function outputLines(output: string): string[] {
    return output.split('\n').map(line => line.trimEnd()).filter(line => line.trim() !== '');
}

/**
 * Whether a typed guess at one line of output is right. Words only, like everything else here, and
 * one allowance: when the line holds exactly one number, that number alone is a right guess.
 *
 * ★ Play-tested: lesson 4 asks what `State "The answer is {answer}."` will say, a player typed
 * `50`, and it was marked wrong against `The answer is 50.`. The number IS the answer to "what
 * will it say?"; the words around it are what the player wrote nothing about.
 */
export function guessIsRight(guess: string, line: string): boolean {
    const typed = words(guess), said = words(line);
    if (typed === said) return true;
    const numbers = said.split(' ').filter(word => /^\d+$/.test(word));
    return numbers.length === 1 && typed === numbers[0];
}

/** True when the program ran and printed `goal`, line for line, judged on words only. */
export function sameWords(attempt: Attempt, goal: readonly string[]): boolean {
    if (attempt.outcome !== 'ran') return false;
    const got = outputLines(attempt.output);
    return got.length === goal.length && got.every((line, i) => words(line) === words(goal[i] ?? ''));
}

/** True when the program ran and printed `goal` exactly, line for line. */
export function sameText(attempt: Attempt, goal: readonly string[]): boolean {
    if (attempt.outcome !== 'ran') return false;
    const got = outputLines(attempt.output);
    return got.length === goal.length && got.every((line, i) => line === goal[i]);
}

/**
 * `code` in its plainest spelling, for a lesson's checks to look at: `the` and a type are always
 * allowed and never needed, so `{the answer}` and `Define the number answer as` are the same as
 * without. Play-tested: both were right, and both were told off.
 */
export function plainly(code: string): string {
    return code
        .replace(/\bDefine\s+(?:the\s+)?(?:(?:number|text|fact|series\s+of\s+\w+)\s+)?([a-z][\w-]*)\s+as\b/gi, 'Define $1 as')
        .replace(/\b(The|For\s+each|Increment|Decrement)\s+(?:the\s+)?(?:number|text|fact|series\s+of\s+\w+)\s+(?=[a-z][\w-]*\s+(?:becomes|in|by)\b)/gi, '$1 ')
        .replace(/\bthe\s+(?=[a-z])/g, '');
}

/** The code with what its texts say taken out, so that a word in a sentence is not taken for code. */
export const withoutTexts = (code: string) => code.replace(/"[^"\n]*"/g, '""');

/**
 * True when a line of `goal` is typed out whole in the code, with no hole in it. The output is then
 * right and the program did none of the work, so an exercise whose point is that work asks this too.
 */
export function typesOut(code: string, goal: readonly string[]): boolean {
    // A text may run over several lines, or have them in it as `\n`: each is a line typed out (play-tested).
    const texts = (code.match(/"[^"]*"/g) ?? []).flatMap(text => text.split(/\n|\\n/)).map(words);
    return goal.some(line => texts.includes(words(line)));
}

/**
 * The first whole number on the high side of the code's question: 4 for `is greater than 3`, for
 * `is 4 or more`, and for `is less than 4` with the sides the other way around. Undefined for a
 * question it can't read, which nobody should be told off for.
 *
 * Lessons 5 and 8 ask for "more than three" and run it with 5 and 2, so `greater than 4` and
 * `greater than 2` print the right words too.
 */
export function cutoffOf(code: string): number | undefined {
    const asked = /\b(?:If|when)\s+[a-z][\w-]*\s+(is\s+greater\s+than|is\s+not\s+greater\s+than|is\s+less\s+than|is\s+not\s+less\s+than|is|>=|<=|>|<)\s*(\d+)(?:\s+or\s+(more|less))?\s*[,:]/i.exec(plainly(code));
    if (!asked) return undefined;
    const [, how, number, or] = asked, n = Number(number);
    switch (how!.toLowerCase().replace(/\s+/g, ' ')) {
        case 'is': return or === undefined ? undefined : or.toLowerCase() === 'more' ? n : n + 1;
        case 'is greater than': case '>': case 'is not greater than': case '<=': return n + 1;
        default: return n;
    }
}

/**
 * What an attempt means for a step: the reaction to say, if any, and whether the step is done.
 *
 * ★★ THE ORDER IS THE RULE, and it was wrong once. A reaction that FINISHES the step (a remark on a
 * right answer, like "though I do spell it with a big G") is looked for first. Then the step's own
 * test. Only then the reactions to a miss. Checking every reaction before the step's test let a
 * miss-reaction written loosely ("it ran") swallow the right answer too, and the joke in lesson 1
 * could never be finished. Shared by the page and the test, so the two cannot judge differently.
 */
export function respond(
    step: { done: (attempt: Attempt) => boolean; reactions: Reaction[] },
    attempt: Attempt,
): { reaction: Reaction | undefined; done: boolean } {
    const finishing = step.reactions.find(r => r.done && r.when(attempt));
    if (finishing) return { reaction: finishing, done: true };
    if (step.done(attempt)) return { reaction: undefined, done: true };
    const reaction = step.reactions.find(r => !r.done && r.when(attempt))
        ?? COMMON_SLIPS.find(r => r.when(attempt));
    return { reaction, done: false };
}

// ── The common slips ─────────────────────────────────────────────────────────────────────────
//
// Reactions for the slips any exercise can meet, said when the exercise has none of its own for
// the attempt (tutorial/DESIGN.md, "Common slips"). Play-tested: a missing period came up five
// times in two runs, and each time the page could only say "look at what it said".
//
// Matched on Cufet's own messages, measured 2026-11-22 (the first two since Cufet reports a line
// without its period AT that line, not on the next one):
//   Define hops as 2 / State hops.   Line 1, column 16: this line needs a period at the end. Cufet read on into line 2 looking for it.
//   State "Hi"                       Line 1, column 7: this line needs a period at the end. The file ended before one came.
//   State 2 3.                       Line 1, column 9: expected '.', but found the number 3.
//   State Keep going!.               Line 1, column 7: 'Keep' starts with a capital letter, so it can't be a name. …
//   Define hops as 2. / Hops becomes 3.   Line 2, column 1: names start with a lowercase letter: write 'hops'.
//   Defne x as 1.                    Line 1, column 1: 'Defne' isn't a word Cufet knows to start a line with. Did you mean 'Define'?
//   If 2 is 2: / State "a".          … this 'If' opens a block, and the file ended before its 'Done.'. …

// ★ Each of these is told apart by Cufet's own words now. The page used to work out from the
// column whether Cufet had stopped at a line's first word; Cufet says so itself since 2026-11-22.
const refused = (a: Attempt, fragment: string) => a.outcome === 'refused' && a.output.includes(fragment);
const lineWithoutPeriod = (a: Attempt) => refused(a, 'this line needs a period at the end');
const lineWithoutColon = (a: Attempt) => refused(a, 'this line needs a colon at the end');
/** Said by Cufet, or seen: a word it took for a name, on a line with one quote mark and not its other. */
export const quoteMarkMissing = (a: Attempt) => refused(a, 'Is its closing quote mark missing?')
    || (capitalWord(a) && lineNamed(a).split('"').length % 2 === 0);
/** The code without what its texts say, but with what is in their holes. */
const withoutWords = (code: string) => code.replace(/"[^"\n]*"/g, text => `"${(text.match(/\{[^}]*\}/g) ?? []).join(' ')}"`);
/** Some bracket has no other half, in the whole program: a list may run over several lines. */
const unpaired = (a: Attempt) => {
    const code = withoutWords(a.code), count = (mark: string) => code.split(mark).length;
    return count('(') !== count(')') || count('{') !== count('}');
};
/**
 * ★ Only where a bracket really is what's missing. Cufet wants one whenever a list or a hole doesn't go on as
 * it should, so `(0 0 0)`, `{answer.}`, `"Lettuce".)`, `range(1, 7)` and `a seris with (1, 2)` were all told
 * that one was missing (play-tested 2026-12-29, and found by breaking right answers): they all come in pairs.
 */
const bracketMissing = (a: Attempt) => refused(a, "this '{' never closes")
    || (a.outcome === 'refused' && /expected '[(){}]', but found/.test(a.output) && unpaired(a) && !commaMissing(a) && !periodInside(a));
/** Cufet wants a `(`, and there are none there at all. */
const parenthesesMissing = (a: Attempt) => refused(a, "expected '(', but found") && !refused(a, 'but found the mark') && !unpaired(a);
/** The line of the program that Cufet's message names. */
export const lineNamed = (a: Attempt) => a.code.split('\n')[Number((/\bHere on line (\d+)/.exec(a.output) ?? /\bline (\d+)/i.exec(a.output))?.[1]) - 1] ?? '';
/** That line, as far as Cufet had read it when it stopped. */
const lineSoFar = (a: Attempt) => lineNamed(a).slice(0, Number(/^Line \d+, column (\d+)/.exec(a.output.trim())?.[1] ?? 0) - 1);
/** The program up to there: a list may run over several lines. */
const codeSoFar = (a: Attempt) => [...a.code.split('\n').slice(0, Number(/^Line (\d+), column/.exec(a.output.trim())?.[1] ?? 1) - 1), lineSoFar(a)].join('\n');
/** What a function needs, with no `given` in front of it, or with no comma in front of the `given`. */
const givenMissing = (a: Attempt) => refused(a, "'given' is missing before") || refused(a, "expected ':', but found the word 'given'");
/**
 * The mistake is in the range itself: Cufet stopped inside it. ★ Played by the user: a `given` was missing two lines
 * up, and because the program had a `range` in it, Hopper blamed that, and said there was no such thing.
 */
const rangeWrong = (a: Attempt) => a.outcome === 'refused' && /\bin\s+(?:the\s+|a\s+)?range\b[^,:]*$/i.test(lineSoFar(a))
    && !/\brange\s+(?!from\b|of\b|between\b)[^\s,:(]+\s+to\s+[^\s,:]+\s*$/i.test(lineSoFar(a));
/** Cufet had just read a whole thing, a number or a text, and the next one starts. */
export const commaMissing = (a: Attempt) => a.outcome === 'refused' && /expected '[)}]', but found (?:the number|the name|a text|the text|the word 'the')/.test(a.output)
    && /["\d)}]\s*(?:(?:the|an?)\s+)?$/i.test(codeSoFar(a));
const periodInside = (a: Attempt) => a.outcome === 'refused' && /expected '[)}]', but found the mark '\.'/.test(a.output) && /\.\s*[)}]/.test(lineNamed(a));
/** One mark left out, which Cufet names: whatever else the exercise is about, that is what to say. */
export const markMissing = (a: Attempt) => lineWithoutPeriod(a) || lineWithoutColon(a) || quoteMarkMissing(a) || bracketMissing(a) || parenthesesMissing(a);
const unknownFirstWord = (a: Attempt) => refused(a, "isn't a word Cufet knows to start a line with");
const capitalWord = (a: Attempt) => refused(a, "starts with a capital letter, so it can't be a name");

/** Cufet took a question to be over, at a word that isn't what to do: there is a comma further on. */
const questionCutShort = (a: Attempt) => refused(a, 'Cufet needs a comma or a colon before') && /[,:]/.test(withoutTexts(lineNamed(a).slice(lineSoFar(a).length)));
/** `In case of failure:`, in any of the ways Cufet reads it. */
export const inCaseOfFailure = (line: string) => /^\s*In\s+(?:the\s+)?case\s+of\s+(?:an?\s+|the\s+)?(?:failure|exception)\b/i.test(line);

/** Cufet stopped at a word it took for a name, or for nothing it knows, where an instruction goes. */
const strangeWord = (a: Attempt) => unknownFirstWord(a) || refused(a, 'is two names side by side')
    || refused(a, "expected 'becomes', but found")
    || refused(a, "expected 'given', but found the word");

/** `say "Hi".`, at the start of a line or after an `If`'s comma. */
export const anotherWordForState = (a: Attempt) => strangeWord(a)
    && /(?:^|[,:])\s*(?:say|print|show|write|display|echo)\b(?!\s*(?:becomes|is)\b)/im.test(withoutTexts(a.code));

/** `Make answer as 7 * 7.` or `Keep 7 * 7 as answer.`: a new variable, so not one that already has its `Define`. */
export const anotherWordForDefine = (a: Attempt) => {
    if (!strangeWord(a)) return false;
    const [, second] = /^\s*(?:make|let|set|create|keep|store|save|declare|var|const)\s+(?:the\s+)?([\w-]+)\b[^\n]*\s(?:as|be|is|to|=)\s/im.exec(withoutTexts(a.code)) ?? [];
    return second !== undefined && !new RegExp(`^\\s*Define\\s+${second}\\s+as\\b`, 'im').test(plainly(a.code));
};

export const COMMON_SLIPS: Reaction[] = [
    {
        // ★ Before the misspelled first word: `Say` is spelled perfectly well (play-tested).
        case: 'another word for State',
        when: anotherWordForState,
        lines: [{ who: 'grace', text: "Cufet's word for saying something is `State`." }],
    },
    {
        case: 'another word for Define',
        when: anotherWordForDefine,
        lines: [{ who: 'grace', text: 'To make a new variable, the word is `Define`.' }],
    },
    {
        case: 'another word for cast',
        when: a => strangeWord(a) && /\b(?:call|use|do|invoke)\s+[a-z][\w-]*\s+on\b/i.test(withoutTexts(a.code)),
        lines: [{ who: 'grace', text: 'The word for running a function is `cast`.' }],
    },
    {
        case: 'another word for each',
        when: a => refused(a, "expected 'each', but found"),
        lines: [{ who: 'hopper', text: 'The words are `For each`!' }],
    },
    {
        case: 'a loop with no repeat',
        when: a => refused(a, "expected ',', but found the mark ':'"),
        lines: [{ who: 'grace', text: "A loop's first line ends with `, repeat:`." }],
    },
    {
        case: 'no comma before repeat, anywhere',
        when: a => refused(a, "Cufet needs a comma before 'repeat'"),
        lines: [{ who: 'grace', text: 'A comma goes before `repeat`.' }],
    },
    {
        case: 'no colon after repeat',
        when: a => refused(a, "expected ':', but found the mark '.'") && /\brepeat\s*\./i.test(lineNamed(a)),
        lines: [{ who: 'grace', text: 'After `repeat` comes a colon, not a period: the lines under it belong to the loop.' }],
    },
    {
        case: 'For each with no in',
        when: a => refused(a, "expected 'in', but found") && /^\s*For\s+each\b/i.test(lineNamed(a)),
        lines: [{ who: 'grace', text: 'That line goes `For each`, a name, `in`, and then what to go through.' }],
    },
    {
        case: 'In case of failure spelled another way',
        when: a => refused(a, "found the word 'case'") && !inCaseOfFailure(lineNamed(a)),
        lines: [{ who: 'hopper', text: 'The words are `In case of failure:`!' }],
    },
    {
        case: 'a rabbit by another name',
        when: a => a.outcome === 'refused' && /there is nothing named '[^']+' to pull|requires an active rabbit/.test(a.output)
            && /^\s*Pull\s+an?\s+(?!rabbit\b|book\b)[\w-]+\s*\./im.test(a.code),
        lines: [{ who: 'hopper', text: "There's nobody by *that* name! It's `Pull a rabbit.`" }],
    },
    {
        case: 'equals for is',
        when: a => a.outcome === 'refused' && /needs a comma or a colon before 'equals?'/.test(a.output),
        lines: [{ who: 'grace', text: 'Cufet asks that with `is`, as in `If hops is 3`.' }],
    },
    {
        case: 'no comma after a question',
        when: a => a.outcome === 'refused' && /needs a comma or a colon before '(?:state|return|insert|cast|the|define)'/i.test(a.output) && !questionCutShort(a),
        lines: [{ who: 'grace', text: 'A comma goes after the question, before what to do.' }],
    },
    {
        case: 'given left out',
        when: givenMissing,
        lines: [{ who: 'grace', text: 'What a function needs goes after the word `given`: a comma, `given`, and then the parentheses.' }],
    },
    {
        case: 'a range written another way',
        when: rangeWrong,
        lines: [{ who: 'hopper', text: 'Nearly! A range says where it starts, then `to`, and then where it stops, like `range 1 to 5`.' }],
    },
    {
        case: 'greater or less spelled another way',
        when: a => questionCutShort(a) && refused(a, "before 'than'"),
        lines: [{ who: 'grace', text: "It's `is greater than`, or `is less than`. Look at how yours is spelled." }],
    },
    {
        case: 'a question about words without quote marks',
        when: a => questionCutShort(a) && /\bis\b/i.test(lineSoFar(a)) && !/^(?:"|more\b|less\b)/i.test(lineNamed(a).slice(lineSoFar(a).length)),
        lines: [{ who: 'hopper', text: 'Cufet thinks your question ends there! If those are words, they need quote marks.' }],
    },
    {
        // Cufet reads past everything after `//`, so what it misses is the period (play-tested: "it HAS a period").
        case: 'two slashes to divide',
        when: a => lineWithoutPeriod(a) && /\/\//.test(withoutTexts(lineNamed(a))),
        lines: [{ who: 'grace', text: 'After `//`, Cufet skips the rest of the line, so it never saw the period. To divide, use one `/`.' }],
    },
    {
        case: 'no period on the last line',
        when: a => lineWithoutPeriod(a) && a.output.includes('The file ended before one came'),
        lines: [{ who: 'grace', text: 'Every line ends with a period, the last one too.' }],
    },
    {
        // ★ Cufet names the line missing it (it used to name the line after: play-tested twice,
        // "the error points at the wrong line"), so no more needs saying about where.
        case: 'no period at the end of a line',
        when: lineWithoutPeriod,
        lines: [{ who: 'grace', text: 'Every line ends with a period.' }],
    },
    {
        case: 'no colon at the end of a line',
        when: lineWithoutColon,
        lines: [{ who: 'grace', text: 'That line opens a block, so it ends with a colon.' }],
    },
    {
        case: 'a closing quote mark missing',
        when: quoteMarkMissing,
        lines: [{ who: 'hopper', text: 'Quote marks come in pairs! One before the words, and one after.' }],
    },
    {
        case: 'a comma missing between two things',
        when: commaMissing,
        lines: [{ who: 'hopper', text: 'There has to be a comma between one thing and the next!' }],
    },
    {
        case: 'the period inside the brackets',
        when: periodInside,
        lines: [{ who: 'grace', text: "That period is inside the brackets. It goes after them, at the end." }],
    },
    {
        case: 'names joined with a dot',
        when: a => refused(a, "a period ends an instruction, so it can't join"),
        lines: [{ who: 'grace', text: "Cufet doesn't put a dot between two names. A period always ends the instruction." }],
    },
    {
        case: 'a bracket missing',
        when: bracketMissing,
        lines: [{ who: 'grace', text: 'Parentheses and curly brackets come in pairs: one opens, and one closes. One of them is missing there.' }],
    },
    {
        case: 'no parentheses at all',
        when: parenthesesMissing,
        lines: [{ who: 'grace', text: 'That goes in parentheses: one before it, and one after.' }],
    },
    {
        case: 'something wrong inside the brackets',
        when: a => a.outcome === 'refused' && /expected '[)}]', but found/.test(a.output),
        lines: [{ who: 'grace', text: 'Cufet stopped there, inside the brackets. Is a comma missing, or are the quote marks, or is a word spelled wrong?' }],
    },
    {
        case: 'a Done with nothing to close',
        when: a => refused(a, "expected an instruction") && refused(a, "but found the word 'Done'"),
        lines: [{ who: 'grace', text: 'That `Done.` has nothing to close. Is there one too many, or has the line that opens its block gone missing?' }],
    },
    {
        case: 'an Otherwise with no If above it',
        when: a => refused(a, "'Otherwise' has to come straight after an 'If'"),
        lines: [{ who: 'grace', text: '`Otherwise` comes straight after its `If`, with nothing in between.' }],
    },
    {
        case: 'a Return outside its function',
        when: a => refused(a, "'Return' is used outside a function"),
        lines: [{ who: 'grace', text: '`Return` goes inside its function. Is there a `Done.` above it that comes too soon?' }],
    },
    {
        case: 'a period straight after State',
        when: a => refused(a, "expected a value, but found the mark '.'") && /^\s*State\s*\./i.test(lineNamed(a)),
        lines: [{ who: 'grace', text: 'The period goes at the very end, after what to say.' }],
    },
    {
        case: 'more on a line than Cufet expected',
        when: a => refused(a, "expected '.'"),
        lines: [{ who: 'grace', text: 'Cufet expected that line to end where it says. Is something missing just there, or spelled wrong, or is there a word too many?' }],
    },
    {
        // ★ Before the misspelled first word: `Else` is spelled perfectly well (play-tested).
        case: "another language's first word",
        when: a => unknownFirstWord(a) && refused(a, ". Cufet says '"),
        lines: [{ who: 'grace', text: 'You have the right idea, but Cufet has another word for it. It says which.' }],
    },
    {
        case: 'a misspelled first word',
        when: unknownFirstWord,
        lines: [{ who: 'grace', text: "Cufet doesn't know that first word. Check its spelling, capital letter and all." }],
    },
    {
        case: 'a name with a capital',
        when: a => refused(a, 'names start with a lowercase letter'),
        lines: [{ who: 'hopper', text: 'Names start with a small letter! Cufet shows you how to write it.' }],
    },
    {
        // Already in quote marks, so it isn't those (play-tested).
        case: 'a capital in a hole',
        when: a => capitalWord(a) && new RegExp(`\\{[^{}"]*\\b${/'([^']+)' starts with a capital letter/.exec(a.output)?.[1]}\\b`).test(lineNamed(a)),
        lines: [{ who: 'hopper', text: 'Names start with a small letter, in a hole too!' }],
    },
    {
        case: 'words without quote marks',
        when: capitalWord,
        lines: [{ who: 'hopper', text: "Words to say go in quote marks! Without them, Cufet thinks they're a variable." }],
    },
    {
        case: 'a block without its Done',
        when: a => refused(a, "and the file ended before its 'Done.'"),
        lines: [{ who: 'hopper', text: "That colon opened a block, and nothing closes it! It needs a `Done.`" }],
    },
    {
        case: 'a block with nothing in it',
        when: a => refused(a, "expected at least one instruction inside this block, but found the word 'Done'"),
        lines: [{ who: 'grace', text: "There's nothing in that block yet. What it does goes above its `Done.`" }],
    },
    {
        case: 'curly quote marks',
        when: a => a.outcome === 'refused' && /the character "[“”‘’]"/.test(a.output),
        lines: [{ who: 'hopper', text: 'Those quote marks are the curly kind! Cufet needs the straight ones: `"`.' }],
    },
    {
        case: 'single quote marks',
        when: a => a.outcome === 'refused' && refused(a, `the character "'"`),
        lines: [{ who: 'hopper', text: "Cufet's quote marks are the double kind: `\"`, not `'`." }],
    },
    {
        case: 'not equal to, in signs',
        when: a => refused(a, 'the character "!"') && /!=/.test(withoutTexts(a.code)),
        lines: [{ who: 'grace', text: 'Cufet asks that in words: `is not`.' }],
    },
    {
        case: 'question marks for but void is',
        when: a => refused(a, 'the character "?"') && /\?\?/.test(withoutTexts(a.code)),
        lines: [{ who: 'grace', text: 'Cufet says that in words: `but void is`.' }],
    },
    {
        case: 'another mark for a note',
        when: a => refused(a, 'the character "#"'),
        lines: [{ who: 'grace', text: 'A note that Cufet should skip starts with `//`.' }],
    },
    {
        case: 'a power',
        when: a => refused(a, 'the character "^"') || refused(a, "expected a value, but found the mark '*'") && /\*\s*\*/.test(withoutTexts(a.code)),
        lines: [{ who: 'grace', text: 'Cufet has no sign for that. Write the multiplying out, with one `*` each time.' }],
    },
    {
        case: 'another mark for the period',
        when: a => a.outcome === 'refused' && /the character "[;!?]"/.test(a.output),
        lines: [{ who: 'grace', text: 'An instruction ends with a period. Any other mark goes inside the quote marks.' }],
    },
    {
        case: 'another word for Stop or Skip',
        when: a => a.outcome === 'refused' && /'(?:break|continue)' on its own doesn't do anything/.test(a.output),
        lines: [{ who: 'grace', text: "Cufet's words for that are `Stop`, to leave the loop, and `Skip`, to go on to the next time around." }],
    },
    {
        // `"bean" into basket.`: it isn't `State` that is missing.
        case: 'the word that says what to do missing',
        when: a => refused(a, "on its own doesn't do anything") && /\b(?:into|through|to|from)\b/i.test(withoutTexts(lineNamed(a))),
        lines: [{ who: 'grace', text: 'Cufet needs to know what to do with that. The word that says so goes first on the line.' }],
    },
    {
        case: 'words with nothing to do',
        when: a => a.outcome === 'refused' && refused(a, "on its own doesn't do anything"),
        lines: [{ who: 'grace', text: 'Cufet needs to know what to do with that. To say it, put `State` in front of it.' }],
    },
    {
        case: 'a number in words',
        when: a => a.outcome === 'refused' && /'(zero|one|two|three|four|five|six|seven|eight|nine|ten)' isn't defined/.test(a.output)
            // `one's` is a method's own object, not the number (play-tested: a method outside its object).
            && !(/'one' isn't defined/.test(a.output) && /\bone's\b/i.test(a.code)),
        lines: [{ who: 'grace', text: 'Numbers are written in digits: `3`, not `three`.' }],
    },
    {
        case: 'a side without its Done',
        when: a => a.outcome === 'refused' && /arrived on line \d+ before its 'Done\.'/.test(a.output),
        lines: [{ who: 'hopper', text: 'Each side needs its own `Done.`, before the next one starts!' }],
    },
    {
        case: 'another word for Bind',
        when: a => refused(a, 'is two names side by side') && /^\s*(?:def|function|func|fn|fun|sub)\b/im.test(withoutTexts(a.code)),
        lines: [{ who: 'grace', text: 'In Cufet, a function starts with `Bind`: first what it gives back, and then its name.' }],
    },
    {
        case: 'a space in a name',
        when: a => a.outcome === 'refused' && refused(a, "A name can't have a space in it"),
        lines: [{ who: 'grace', text: "Cufet sees two names side by side there, and a name can't have a space in it. Is a word between them missing, or spelled wrong?" }],
    },
    {
        case: 'the same variable twice',
        when: a => a.outcome === 'refused' && refused(a, 'is already defined in this scope'),
        lines: [{ who: 'grace', text: "There's already a variable with that name here. Give this one a different name, or leave its `Define` out." }],
    },
    {
        case: 'more than',
        when: a => /Write 'is greater than /.test(a.output) && a.outcome === 'refused' || refused(a, "before 'more'"),
        lines: [{ who: 'grace', text: "Cufet's words for that are `is greater than`." }],
    },
    {
        case: 'a question with no is',
        when: a => refused(a, "'is' is missing before") || (questionCutShort(a) && !/\bis\b/i.test(withoutTexts(lineNamed(a)))),
        lines: [{ who: 'grace', text: 'The question needs its `is`, as in `is greater than`, `is less than`, or only `is`.' }],
    },
    {
        case: 'another way to compare',
        when: a => a.outcome === 'refused' && /Cufet doesn't say '(?:is|or) |(?:before|found the name) '(?:least|most)'|expected a value, but found the word 'or'/.test(a.output),
        lines: [{ who: 'grace', text: "Cufet asks that in other words: `is greater than`, `is less than`, or something like `is 5 or more`." }],
    },
    {
        case: 'an equals sign for is',
        when: a => refused(a, "expected a value, but found the mark '='"),
        lines: [{ who: 'grace', text: "Cufet asks that with a word: `is`, as in `If hops is 3`." }],
    },
    {
        case: 'a variable made with an equals sign',
        when: a => refused(a, "'=' is comparison, not assignment"),
        lines: [{ who: 'grace', text: "To make a new variable, say `Define`, as in `Define hops as 3.` To change one, say `becomes`." }],
    },
    {
        case: 'another word for void, anywhere',
        when: a => a.outcome === 'refused' && /'(?:null|nil|undefined|none)' isn't defined|'(?:None|Null|Nil)' starts with a capital letter/.test(a.output),
        lines: [{ who: 'grace', text: "Cufet's word for nothing is `void`." }],
    },
    {
        case: 'a function nobody bound',
        when: a => refused(a, "isn't defined, so there is nothing to cast"),
        lines: [{ who: 'hopper', text: "Cufet doesn't know that function! Is its name spelled the same way as in its `Bind`?" }],
    },
    {
        // `hops is 3, state "Rest!".`: it was never meant to change anything.
        case: 'a question with no If',
        when: a => refused(a, "write 'becomes' instead of 'is'") && /\bis\b[^,:]*[,:]/i.test(withoutTexts(lineNamed(a))),
        lines: [{ who: 'grace', text: "That's a question, so it starts with `If`." }],
    },
    {
        case: 'is for becomes, anywhere',
        when: a => refused(a, "write 'becomes' instead of 'is'"),
        lines: [{ who: 'grace', text: 'To change something, the word is `becomes`, not `is`.' }],
    },
    {
        // Played by the user: `Define the text fixed.` It isn't only the `as` that is missing.
        case: 'a text with no value',
        when: a => refused(a, "expected 'as', but found the mark '.'") && /^\s*Define\s+(?:the\s+)?text\s/i.test(lineNamed(a)),
        lines: [{ who: 'grace', text: "A variable needs a value from the start. For a text with nothing in it yet, that's `\"\"`." }],
    },
    {
        case: 'a variable with no value',
        when: a => refused(a, "expected 'as', but found the mark '.'"),
        lines: [{ who: 'grace', text: 'A variable needs a value from the start. Say it after an `as`.' }],
    },
    {
        case: 'a kind where only the name goes',
        when: a => refused(a, 'goes only where the name itself is made'),
        lines: [{ who: 'grace', text: 'Only the name goes there. You can say what kind it is where you make it, or where you change it.' }],
    },
    {
        case: 'another kind than it has',
        when: a => refused(a, 'Say the type it has'),
        lines: [{ who: 'grace', text: "That isn't the kind of thing it holds. Say the right kind in front of its name, or leave it out." }],
    },
    {
        case: 'no object after Define',
        when: a => refused(a, "expected 'as', but found the word 'with'"),
        lines: [{ who: 'grace', text: 'To describe a new kind of thing, the line starts with `Define object`.' }],
    },
    {
        case: 'is for as',
        when: a => refused(a, "expected 'as', but found"),
        lines: [{ who: 'grace', text: 'A variable and its value are joined by `as`.' }],
    },
    {
        case: 'changed, and not kept',
        when: a => a.outcome === 'refused' && /expected 'becomes', but found the mark '[-+*/]'/.test(a.output),
        lines: [{ who: 'grace', text: 'That works something out, but nothing keeps it. Say what the variable `becomes`.' }],
    },
    {
        case: 'a function run without cast',
        when: a => refused(a, 'looks like a call'),
        lines: [{ who: 'grace', text: 'To run a function, say `cast`, its name, and `on`. Then what to give it, in parentheses.' }],
    },
    {
        case: 'a variable with no name',
        when: a => refused(a, "'as' is a word Cufet has taken") && /^\s*Define\s+(?:the\s+)?as\b/i.test(lineNamed(a)),
        lines: [{ who: 'grace', text: 'The variable needs a name, between `Define` and `as`.' }],
    },
    {
        case: 'a word Cufet has taken',
        when: a => refused(a, 'is a word Cufet has taken'),
        lines: [{ who: 'grace', text: 'Cufet already uses that word for something of its own. Pick another name.' }],
    },
    {
        case: 'a series in square brackets',
        when: a => refused(a, 'foreign source') || refused(a, 'a block in square brackets'),
        lines: [{ who: 'grace', text: "Cufet doesn't use square brackets here. A series is `a series with`, and then the things in parentheses." }],
    },
    {
        case: 'Append to a series',
        when: a => refused(a, "after 'append <value> to'"),
        lines: [{ who: 'grace', text: '`Append` is for files. To put something in a series, the word is `Insert`, and it goes `into` the series.' }],
    },
    {
        // Cufet lets a loop go without one, and calls it `it`: no lesson says so.
        case: 'a loop with no name',
        when: a => a.outcome === 'refused' && /'[^']+' isn't defined\./.test(a.output) && /^\s*For\s+each\s+in\b/im.test(a.code),
        lines: [{ who: 'grace', text: 'Your loop has no name for the one whose turn it is. That goes between `For each` and `in`.' }],
    },
    {
        case: 'a variable nobody defined',
        when: a => a.outcome === 'refused' && /'[^']+' isn't defined\./.test(a.output),
        lines: [{ who: 'hopper', text: "Cufet hasn't met that variable! It needs a `Define` above it, or it's spelled another way." }],
    },
];
