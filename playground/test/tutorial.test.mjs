// The tutorial's lessons, played against the REAL wasm build.
//
// ★★ It judges with the page's own `respond`, so reactions are tried in the page's order.
//
// ★★ WHY. Every reaction in a lesson is written for a program the player might type, and keyed on
// what Cufet does with it: a refusal's wording, an output's words. If the language changes a
// message, the reaction keyed on it simply never fires again, and nothing on the page says so —
// the rabbits fall back to a generic line. So every reaction carries a SAMPLE here, and the test
// requires that the sample reaches that reaction and no earlier one. A reaction added without a
// sample fails too, so none can be unwatched.
//
// It also checks each prediction: the option the lesson treats as right must be what the program
// on screen at that moment really prints.
//
// ⚠ Requires a built playground: `dotnet publish` then `node build.mjs`.

import { test, before } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, mkdtempSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import * as esbuild from 'esbuild';

const here = dirname(fileURLToPath(import.meta.url));
const playground = join(here, '..');
const site = join(playground, 'site');

let runtime;
let lessons;

before(async () => {
    assert.ok(existsSync(join(site, '_framework')),
        'the playground is not built — run `dotnet publish Cufet.Playground.csproj -c Release` then `node build.mjs`');
    const { dotnet } = await import('../site/_framework/dotnet.js');
    const { getAssemblyExports, getConfig } = await dotnet.create();
    runtime = (await getAssemblyExports(getConfig().mainAssemblyName)).Cufet.Playground.Runtime;

    // The lessons are TypeScript and import no browser code, so they bundle for node as they are.
    const out = join(mkdtempSync(join(tmpdir(), 'cufet-tutorial-')), 'lessons.mjs');
    await esbuild.build({
        stdin: { contents: "export { lesson1 } from './lesson-1'; export { lesson2 } from './lesson-2'; export { lesson3 } from './lesson-3'; export { lesson4 } from './lesson-4'; export { lesson5 } from './lesson-5'; export { lesson6 } from './lesson-6'; export { lesson7 } from './lesson-7'; export { lesson8 } from './lesson-8'; export { lesson9 } from './lesson-9'; export { objects } from './objects'; export { methods } from './methods'; export { records } from './records'; export { text } from './text'; export { maps } from './maps'; export { unions } from './unions'; export { books } from './books'; export { failure } from './failure'; export { modules } from './modules'; export { files } from './files'; export { input } from './input'; export { rabbits } from './rabbits'; export { tasks } from './tasks'; export { channels } from './channels'; export { inline } from './bubble-text'; export { respond, guessIsRight, cutoffOf, COMMON_SLIPS, filesNamed, withoutFiles, runAfter } from './judge'; export { ENTRIES } from './field-guide-entries'; export { PLACES, LINES } from './map-places';", resolveDir: join(playground, 'web', 'tutorial'), loader: 'ts' },
        bundle: true, format: 'esm', platform: 'node', outfile: out, logLevel: 'silent',
    });
    lessons = await import(pathToFileURL(out).href);
});

/** What the page's RuntimeClient.attempt does, in-process: refused is the CHECKER's say-so. */
function attempt(code, ...answers) {
    if (code.trim() === '') return { code, outcome: 'empty', output: '' };
    const refused = runtime.Check(code).split('\n').some(line => {
        try { return JSON.parse(line).severity === 'error'; } catch { return false; }
    });
    // As the page runs every program: `answers` are what the player types where it reads from the input
    // (null: no answer), and there are no more after them.
    const { waiting, printed } = JSON.parse(runtime.RunAsking(code, answers.filter(a => a !== null).map(a => `${a}\n`).join(''), true));
    assert.equal(waiting, false);
    const typed = [...answers.filter(a => a !== null), null].slice(0, printed.length - 1);
    return { code, outcome: refused ? 'refused' : 'ran', output: printed.join(''), ...(typed.length > 0 ? { typed, printed } : {}) };
}

/** Run in `step`, where a program that asks is answered, and then tried with the page's own answers. */
function attemptIn(step, code, answer = step.tries?.[0] ?? null) {
    if (!step.tries) return attempt(code);
    const tried = { ...answered(code, answer) };
    if (tried.outcome === 'ran' && tried.typed) tried.tries = step.tries.map(other => answered(code, other));
    return tried;
}

/** One program with one answer, run once however many tests want it: it writes nothing, so it can't differ. */
function answered(code, answer) {
    const key = JSON.stringify([code, answer]);
    if (!already.has(key)) already.set(key, attempt(code, answer));
    return already.get(key);
}
const already = new Map();

/** What it printed; for a program that asked, what it said once it was answered. */
const linesOf = tried => (tried.printed ? tried.printed.slice(1).join('') : tried.output).split('\n').filter(line => line.trim() !== '');

/** Take away the files these programs name: they outlast the program that wrote them, as on the page. */
function clearFiles(...codes) {
    const files = new Set(codes.flatMap(code => lessons.filesNamed(code)));
    if (files.size > 0) assert.equal(attempt(lessons.withoutFiles(files)).output.trim(), '', 'the files were not cleared');
}

/**
 * What the page does with `code` in `step`. In an exercise that goes over several Runs (`overRuns`), it is
 * run again for as long as it is right so far, and what comes back is the last Run, or the first that got
 * the reaction `wanted`.
 */
function play(step, code, wanted) {
    if (!step.overRuns) { const tried = attemptIn(step, code); return { tried, got: lessons.respond(step, tried) }; }
    clearFiles(code);
    for (let run = 1; ; run++) {
        assert.ok(run < 10, `it never finishes:\n${code}`);
        const tried = { ...attempt(code), run };
        const got = lessons.respond(step, tried);
        if (lessons.runAfter(run, tried, got.reaction) !== run + 1 || got.reaction.case === wanted) return { tried, got };
    }
}

// The programs from the drafts' "Reactions" tables, keyed by each reaction's `case`.
const SAMPLES = {
    // What the play-testers got through with, or got the wrong reply for (2026-12-29).
    'a dollar sign before the hole': 'Define answer as 13 * 13.\nState "The answer is ${answer}.".',
    'a dollar sign before their own hole': 'Define answer as 7 * 7.\nState "The answer is ${answer}.".',
    'one more in the hole': 'Define hop as 0.\nThe hop becomes hop + 1.\nState "Hop {hop}!".\nState "Hop {hop + 1}!".\nState "Hop {hop + 2}!".',
    'the question changed for the Otherwise': 'Define hops as 2.\nState "Hop {hops}!".\nIf hops is 2, state "Keep going!".\nOtherwise, state "Rest!".',
    'two hops, further down': 'Define hops as 5.\nThe hops becomes 2.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".',
    'two marks for Lettuce': 'Define friends as a series with ("Grace", "Hopper", "friend", "Lettuce!").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'ten typed after a loop': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes total + count.\nDone.\nState "I hopped 10 times!".',
    'a loop that never looks at the days': 'Define hops as a series with (3, 5, 2).\nDefine total as 4.\nFor each hop in hops, repeat:\n    The total becomes total + 2.\nDone.\nState "I hopped {total} times!".',
    'the first hops written out': 'Bind void to hop, given (the number hops):\n    State "Hop 1!".\n    State "Hop 2!".\n    If hops is greater than 2, state "Hop 3!".\n    Define count as 3.\n    While count is less than hops, repeat:\n        The count becomes count + 1.\n        State "Hop {count}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'cut at every space': 'Define sign as "Do not feed the rabbits.".\nDefine words as sign split by " ".\nState "{the first of words} {the third of words} {the fourth of words} {the last of words}".',
    'two off, and no bite': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nState "It is {lunch\'s size - 2} long.".',
    // Channels (2026-12-28).
    'another word for Close': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Shut the water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'a Close with a word too many': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close the channel water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'closed before the last Send': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Close water.\n        Send "a pear" through water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'a loop over the water': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    For each thing in water, repeat:\n        State thing.\n    Done.\nDone.',
    'a loop that counts': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    Repeat 3 times:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'a Define in the loop': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        Define arrival as the delivery from water.\n    Done.\nDone.',
    'another word for void': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not nothing, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'a loop with no question about arrival': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'an until at the top': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    Repeat until arrival is void:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'something else sent': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Send "an apple" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'the first thing said twice': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    State arrival.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'a hole that might be void': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State "{arrival}!".\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'the whole channel': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes water.\n    Done.\nDone.',
    'another way to ask for a delivery': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the next delivery.\n    Done.\nDone.',
    'asked for when the water has gone': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\nDone.\nWhile arrival is not void, repeat:\n    State arrival.\n    The arrival becomes the delivery from water.\nDone.',
    'a loop or a rabbit with no Done': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\nDone.',
    'things typed out': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    State "a boot".\n    State "an apple".\n    State "a pear".\nDone.',
    'closed after the loop': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\n    Close water.\nDone.',
    'never closed': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'the question the wrong way around': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'nothing said of what came': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n    Done.\n    Define arrival as the delivery from water.\nDone.',
    'the first thing missed': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        The arrival becomes the delivery from water.\n        State arrival.\n    Done.\nDone.',
    'a delivery asked for and not kept': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    State arrival.\n    While the delivery from water is not void, repeat:\n        State the delivery from water.\n    Done.\nDone.',
    'void said at the end': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    State arrival.\n    State the delivery from water.\n    State the delivery from water.\n    State the delivery from water.\nDone.',
    'only the first thing': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    If arrival is not void, state arrival.\nDone.',
    'some of it left in the water': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    State arrival.\n    State the delivery from water.\nDone.',
    'taken out one by one': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    State arrival.\n    State the delivery from water.\n    State the delivery from water.\nDone.',
    'closed from down here': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n    Done.\n    Define arrival as the delivery from water.\n    Close water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
    'never asks if that is all': 'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    Define turn as 0.\n    While turn is less than 3, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n        The turn becomes turn + 1.\n    Done.\nDone.',
    // End of Channels.
    // Files (2026-12-27). Each is run morning after morning, for as long as it is right so far.
    'every day said on the way': 'Try to:\n    Append "x\\n" to the file "days.txt".\n    Define n as 0.\n    For each line in read all lines from the file "days.txt", repeat:\n        The n becomes n + 1.\n        State "Day {n}.".\n    Done.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the third day, and the If said no': 'Try to:\n    Append "x\\n" to the file "days.txt".\n    Define n as the number of read all lines from the file "days.txt".\n    State "Day {n}.".\n    If n is greater than 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'two mornings on one line': 'Try to:\n    If the path "days.txt" is a file, append "morning" to the file "days.txt".\n    Otherwise, append "morning\n" to the file "days.txt".\n    Define days as read all lines from the file "days.txt".\n    State "Day {the number of days}.".\n    If the number of days is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'counted before adding': 'Define days as 0.\nTry to:\n    The days becomes the number of read all lines from the file "days.txt".\nDone.\nIn case of failure:\n    The days becomes 0.\nDone.\nTry to:\n    Append "x\\n" to the file "days.txt".\nDone.\nIn case of failure:\n    State "no".\nDone.\nState "Day {days}.".\nIf days is 3, state "They\'re ripe!".',
    'void for a file that is not there': 'Try to:\n    Define old as read all from the file "count.txt" but void is "0".\n    Define days as old + 1.\n    Write "{days}" to the file "count.txt".\n    State "Day {days}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'but on failure, where a Try has it': 'Try to:\n    Define old as read all from the file "count.txt" but on failure "0".\n    Define days as old + 1.\n    Write "{days}" to the file "count.txt".\n    State "Day {days}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'Write with but on failure': 'Append "x\\n" to the file "days.txt" but on failure 0.',
    'a file opened first': 'with open("days.txt") as f:\n    f.write("x")',
    'counted another way': 'Try to:\n    Append "x\\n" to the file "days.txt".\n    Define mornings as read all lines from the file "days.txt".\n    State "Day {mornings.count}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'plus and equals together': 'Try to:\n    days += 1.\n    State "Day {n}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'one added to a text': 'Try to:\n    Append "x\\n" to the file "days.txt".\n    Define days as read all from the file "days.txt".\n    The days becomes days + 1.\n    State "Day {days}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the third day, in other words': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    If the number of mornings is 3, state "Day 3, and they\'re RIPE, yum!".\n    Otherwise, state "Day {the number of mornings}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the first morning, with no If': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the first morning': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the second morning': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the day typed in': 'State "Day 1.".',
    'still day one, with Write': 'Try to:\n    Write "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'still day one, with Write above Append': 'Try to:\n    Write "" to the file "mornings.txt".\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'still day one, with a slash the wrong way': 'Try to:\n    Append "morning/n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'still day one, all on one line': 'Try to:\n    Append "morning" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'still day one, with no file': 'Define days as 0.\nThe days becomes days + 1.\nState "Day {days}.".\nIf days is 3, state "They\'re ripe!".',
    'ripe on the wrong day': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    State "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the third day, and it never said so': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'more than one morning at once': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Append "morning\\n" to the file "mornings.txt".\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the letters counted': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all from the file "mornings.txt".\n    State "Day {the length of mornings}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'read before there is a file': 'Try to:\n    Define mornings as read all lines from the file "mornings.txt".\n    Append "morning\\n" to the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'two different files': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "morning.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    // Rabbits
    'looking for the pile when it has gone': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\nDone.\nFor each thing in pile, repeat:\n    If thing is "bean", insert thing into basket.\nDone.\nState basket.',
    'a basket the rabbit tidied': 'Pull a rabbit.\n    Define basket as a series of text.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'something else that has gone': 'Pull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    Define kept as "bean".\nDone.\nState kept.',
    'the basket becomes the pile': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    The basket becomes pile.\nDone.\nState basket.',
    'the pile in the basket': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    Insert pile into basket.\nDone.\nState basket.',
    'a basket that says nothing about what goes in it': 'Define basket as a series.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'a basket for one thing': 'Define basket as "".\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'a second basket': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    Define basket as pile.\nDone.\nState basket.',
    'a basket for something else': 'Define basket as a series of numbers.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'a bean without quote marks': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is bean, insert thing into basket.\n    Done.\nDone.\nState basket.',
    'asking about the whole pile': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If pile is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'a loop that never says repeat': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'one Done too few': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nState basket.',
    'put in, and not where': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing.\n    Done.\nDone.\nState basket.',
    'in, and not into': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing in basket.\n    Done.\nDone.\nState basket.',
    'another word for Insert': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", add thing to basket.\n    Done.\nDone.\nState basket.',
    'another way to pull a rabbit': 'Define basket as a series of text.\nPull rabbits.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'nothing in the basket': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "beans", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'nothing said': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.',
    'said by the rabbit': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\n    State basket.\nDone.',
    'no rabbit': 'Define basket as a series of text.\nDefine pile as a series with ("pod", "bean", "pod", "bean", "stalk").\nFor each thing in pile, repeat:\n    If thing is "bean", insert thing into basket.\nDone.\nState basket.',
    'a pile the rabbit leaves': 'Define basket as a series of text.\nDefine pile as a series with ("pod", "bean", "pod", "bean", "stalk").\nPull a rabbit.\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'a different pile': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pea", "pea").\n    For each thing in pile, repeat:\n        If thing is "pea", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'beans typed out': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState "(bean, bean)".',
    'beans picked by hand': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    Insert the second of pile into basket.\n    Insert the fourth of pile into basket.\nDone.\nState basket.',
    'said once for every bean': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean":\n            Insert thing into basket.\n            State basket.\n        Done.\n    Done.\nDone.\n',
    'the whole pile kept': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, insert thing into basket.\nDone.\nState basket.',
    'the stalk kept': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is not "pod", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'one bean': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    Insert the second of pile into basket.\nDone.\nState basket.',
    'pods and not beans': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is not "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'more than beans': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    Remove "pod" from pile.\n    For each thing in pile, insert thing into basket.\nDone.\nState basket.',
    'looking for the pile before it is made': 'Define basket as a series of text.\nFor each thing in pile, repeat:\n    If thing is "bean", insert thing into basket.\nDone.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\nDone.\nState basket.',
    'the basket becomes another basket': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    Define beans as a series of text.\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into beans.\n    Done.\n    The basket becomes beans.\nDone.\nState basket.',
    'a series with nothing': 'Define basket as a series with nothing.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
    'the basket put in the bean': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert basket into thing.\n    Done.\nDone.\nState basket.',
    'beans said, and never kept': 'Pull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", state thing.\n    Done.\nDone.',
    'the answer, and no pile': 'State "(bean, bean)".',
    'a word put in, and not the thing': 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert "beans" into basket.\n    Done.\nDone.\nState basket.',
    'how many, and not the beans': 'Define beans as 0.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", the beans becomes beans + 1.\n    Done.\nDone.\nState beans.',
    // Tasks
    'a task inside a task': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n        Have rabbit start a task as right:\n            Return 1 + 4 + 2.\n        Done.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a rabbit that has a word too many': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have a rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a task with no colon': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right.\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'another way to start a task': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a task with no rabbit': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\nDone.\nHave rabbit start a task as right:\n    Return 1 + 4 + 2.\nDone.',
    'a second task to ask for': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a task that says it': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        State 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a number and nothing done with it': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'branches not added up': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1, 4, 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a task that changes something outside': 'Define right as 0.\nPull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task:\n        The right becomes 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a Return outside a task': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, return "Right!".\n    Return "Left!".\nDone.',
    'only the task\'s name': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    If left is less than right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a variable with a task\'s name': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define left as the awaited result of left.\n    If left is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'asked for when the rabbit has gone': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\nDone.\nDefine found as the awaited result of left.\nIf found is less than the awaited result of right, state "Right!".\nOtherwise, state "Left!".',
    'another way to wait': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as await left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a word Cufet keeps': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define more as the awaited result of left.\n    If more is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'a task or a rabbit with no Done': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".',
    'no task': 'State "Right!".',
    'only one task': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\nDone.',
    'both bushes said': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    State "Left!".\nDone.',
    'how many, and not which': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    State the awaited result of left.\n    State the awaited result of right.\nDone.',
    'nothing said about the bushes': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\nDone.',
    'the right bush counted wrong': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'the bush with fewer': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is greater than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'the bush typed out': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    State "Right!".\nDone.',
    'compared with a number typed in': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define other as the awaited result of right.\n    If other is greater than 5, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'only one waited for': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    Define other as 1 + 4 + 2.\n    If found is less than other, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'one after the other': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Define found as the awaited result of left.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
    'only one thing it can say': 'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\nDone.',
    // Reading input
    'the answer might be void': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input.\nState "You want {answer}!".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'the number might be void': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'a number in place of the answer': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is 0.\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'a text in place of the number': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is "0".\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'the answer in place of the number': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - answer} left for the rabbits!".',
    'a sum with a text': 'State "How many lettuces would you like?".\nDefine wanted as read a line from the input but void is "0".\nState "{6 - wanted} left for the rabbits!".',
    'a text compared with six': 'State "How many lettuces would you like?".\nDefine wanted as read a line from the input but void is "0".\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'asking after a void that\'s gone': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nIf answer is void, state "6 left for the rabbits!".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'read and converted in one line': 'State "How many lettuces would you like?".\nDefine wanted as read a line from the input but void is "0" converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'one variable for both': 'State "How many lettuces would you like?".\nDefine wanted as read a line from the input but void is "0".\nThe wanted becomes wanted converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'minus in words': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 minus wanted} left for the rabbits!".',
    'another way to ask': 'Define answer as input("How many lettuces would you like?").\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'Read as an instruction of its own': 'State "How many lettuces would you like?".\nRead a line from the input.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'read from somewhere else': 'State "How many lettuces would you like?".\nDefine answer as read a line from the keyboard but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'read with some words missing': 'State "How many lettuces would you like?".\nDefine answer as read the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'another way to convert': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer as number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'a variable called input': 'State "How many lettuces would you like?".\nDefine input as read a line from the input but void is "0".\nDefine wanted as input converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'the input itself': 'State "How many lettuces would you like?".\nDefine answer as the input.\nState answer.',
    'it never asked': 'Define wanted as 2.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'asked more than once': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as (read a line from the input but void is "0") converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'no question': 'Define answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'the answer said back': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nState answer.',
    'answered, and nothing said': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.',
    'the taking away said out loud': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "6 - wanted left for the rabbits!".',
    'taken away the wrong way around': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{wanted - 6} left for the rabbits!".',
    'only six, the wrong way around': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is less than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'only six, whatever the answer': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nState "There are only 6!".',
    'how many you want, not how many are left': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{wanted} left for the rabbits!".',
    'how many are left typed in': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "4 left for the rabbits!".',
    'both said for seven': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nState "{6 - wanted} left for the rabbits!".',
    'fewer than none left': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nState "{6 - wanted} left for the rabbits!".',
    'seven, and nothing said': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is 6 or less, state "{6 - wanted} left for the rabbits!".',
    'seven, and something else said': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "Too many!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'six is not too many': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 5, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'nothing said for six': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nIf wanted is less than 6, state "{6 - wanted} left for the rabbits!".',
    'no answer, and still some wanted': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 1.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'only seven is too many': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is 7, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
    'right for two, and not for five': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nIf answer is "2", state "4 left for the rabbits!".',
    'the wrong number left': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{5 - wanted} left for the rabbits!".',
    'how many, and not of what': 'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state 6 - wanted.',
    'the adding outside the Try': 'Append "morning\\n" to the file "mornings.txt".\nTry to:\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'something between the Try and its In case': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\nDone.\nState "Day {the number of mornings}.".\nIf the number of mornings is 3, state "They\'re ripe!".\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the day said in the In case': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\nDone.\nIn case of failure:\n    State the message of the failure.\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.',
    'a file with no Try': 'Append "morning\\n" to the file "mornings.txt".\nDefine mornings as read all lines from the file "mornings.txt".\nState "Day {the number of mornings}.".\nIf the number of mornings is 3, state "They\'re ripe!".',
    'a file, and no In case': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\nDone.',
    'the mornings gone with the Try': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.\nState "Day {the number of mornings}.".\nIf the number of mornings is 3, state "They\'re ripe!".',
    'the file name with no quote marks': 'Try to:\n    Append "morning\\n" to the file mornings.txt.\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'a name with no the file': 'Try to:\n    Append "morning\\n" to "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'another word for Append': 'Try to:\n    Add "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'Append without to the file': 'Try to:\n    Append "morning\\n" into the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'a Done missing': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3:\n        State "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'a number put in a file': 'Try to:\n    Append 1 to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the line end outside the quote marks': 'Try to:\n    Append "morning"\\n to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'Read as an instruction': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'read without all': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the whole file counted': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the three in quote marks': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is "3", state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the mornings compared with 3': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the mornings themselves': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State mornings.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the words of the counting': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day the number of mornings.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'a number, and nothing else': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State the number of mornings.\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'nothing said about the day': 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    // Maps (2026-12-25).
    'the snacks said too': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State "{snack}: {the entry for snack in garden but void is "nowhere"}".\nDone.',
    'the garden changed another way': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nThe entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'no comma after In garden': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'is for becomes, in a map': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" is "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'the entry for left out': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'a key without quote marks': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for peas becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'a place without quote marks': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes by the gate.\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'looked up another way': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State garden\'s snack.\nDone.',
    'the garden gone through': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in garden, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'the whole supper looked up': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nState the entry for supper in garden but void is "nowhere".',
    'but void with no is': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void "nowhere".\nDone.',
    'another word for but void is': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden or "nowhere".\nDone.',
    'nowhere without quote marks': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is nowhere.\nDone.',
    'nothing written yet': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").',
    'moved, and nothing said': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".',
    'looked up, and nothing said': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    Define place as the entry for snack in garden but void is "nowhere".\nDone.',
    'Grace\'s map changed': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "by the gate",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'the whole garden said': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nState garden.',
    'only the snacks': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State snack.\nDone.',
    'the snack in quote marks': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for "snack" in garden but void is "nowhere".\nDone.',
    'void said for the cake': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden.\nDone.',
    'only the peas looked up': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nState the entry for "peas" in garden.',
    'the same one every time': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for "cake" in garden but void is "nowhere".\nDone.',
    'a capital in the key': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "Peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'a variable called peas': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nDefine peas as "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'moved too late': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.\nIn garden, the entry for "peas" becomes "by the gate".',
    'the peas not moved': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'the peas taken out': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nRemove "peas" from garden.\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'the map left out': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack but void is "nowhere".\nDone.',
    'a lookup with no State': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    The entry for snack in garden but void is "nowhere".\nDone.',
    'but void after the period': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden. but void is "nowhere".\nDone.',
    'the lookup in quote marks': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State "the entry for snack in garden but void is nowhere".\nDone.',
    'supper gone through twice': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden.\nDone.\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'a key the map has never heard of': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "pea" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'the right places, and more': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State "They are {the entry for snack in garden but void is "nowhere"}".\nDone.',
    'a function that can\'t see the garden': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nBind voidable text to look, given (the text thing):\n    Return the entry for thing in garden.\nDone.\nFor each snack in supper, repeat:\n    State cast look on (snack) but void is "nowhere".\nDone.',
    'another supper': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nDefine dinner as a series with ("peas", "pie", "clover").\nFor each snack in dinner, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
    'a second map': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nDefine news as a map with ("clover" : "in row three", "peas" : "by the gate").\nFor each snack in supper, repeat:\n    State the entry for snack in news but void is "nowhere".\nDone.',
    'looked up by hand': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nState "by the gate".\nState "nowhere".\nState "in row three".',
    'one lookup at a time': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nState the entry for "peas" in garden.\nState the entry for "cake" in garden but void is "nowhere".\nState the entry for "clover" in garden.',
    'the cake known already': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    If snack is "cake", state "nowhere".\n    Otherwise, state the entry for snack in garden.\nDone.',
    // The second play-test (2026-12-25).
    'hello to Grace on two lines': 'State "Hello, ".\nState "Grace!".',
    'hello to both of them': 'State "Hello, Grace!".\nState "Hello, Hopper!".',
    'hello to Hopper on two lines': 'State "Hello, ".\nState "Hopper!".',
    'hello, me': 'State "Hello, me!".',
    'only his name': 'State "Hopper!".',
    'the answer first': 'State 12 * 12.\nState "What is 12 * 12?".',
    'the answer alone': 'State 12 * 12.',
    'and between the two': 'State "What is 12 * 12?" and 12 * 12.',
    'plus between the two': 'State "What is " + "12 * 12?".\nState 12 * 12.',
    'the variable renamed': 'Define result as 13 * 13.\nState "The answer is {result}.".',
    'thirteen x thirteen': 'Define answer as 13 x 13.\nState "The answer is {answer}.".',
    'Make for Define': 'Make answer as 7 * 7.\nState "The answer is {answer}.".',
    'one already counted': 'Define hop as 1.\nState "Hop {hop}!".\nThe hop becomes hop + 1.\nState "Hop {hop}!".\nThe hop becomes hop + 1.\nState "Hop {hop}!".',
    'the question changed too': 'Define hops as 2.\nIf hops is 5, state "Rest!".\nOtherwise, state "Keep going!".',
    'the question about three gone': 'Define hops as 2.\nState "Hop {hops}!".\nIf hops is 2, state "Keep going!".',
    'the rest typed out': 'Define hops as 0.\nWhile hops is less than 3, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.\nState "Hop 4!".\nState "Hop 5!".\nState "Hop 6!".\nState "Hop 7!".\nState "Hop 8!".\nState "Hop 9!".\nState "Hop 10!".',
    'two loops': 'Define hops as 0.\nWhile hops is less than 3, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.\nState "Halfway!".\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.',
    'Add to the total': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each hop in hops, repeat:\n    Add hop to total.\nDone.\nState "I hopped {total} times!".',
    'Lettuce\'s week too early': 'State cast add-up on (a series with (0, 0, 0)).\nBind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n    Done.\n    Return total.\nDone.\nState cast add-up on (a series with (3, 5, 2)).\nState cast add-up on (a series with (4, 1, 6)).',
    'a series without its brackets': 'Bind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n    Done.\n    Return total.\nDone.\nState cast add-up on (a series with (3, 5, 2)).\nState cast add-up on (a series with (4, 1, 6)).\nState cast add-up on (a series with 0, 0, 0).',
    'Return before the If': 'Bind text to cheer, given (the number hops):\n    Return "Keep going!".\n    If hops is greater than 3, return "Rest!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'but void is on the first cast': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5) but void is "Keep going!".\nState cast cheer on (2).',
    'the casts swapped': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (2) but void is "Keep going!".\nState cast cheer on (5).',
    'hop without a loop': 'Bind void to hop, given (the number times):\n    State "Hop 1!".\n    State "Hop 2!".\n    If times is 3, state "Hop 3!".\nDone.\nCast hop on (3).\nCast hop on (2).',
    'parentheses, and with': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot with (the size 9, the taste "crunchy").',
    'carrots as records': 'Define lunch as a record with (the size 9, the taste "crunchy").\nDefine dinner as a record with (the size 4, the taste "soft").\nState "Lunch is {the size of lunch} long, and {the taste of lunch}.".\nState "Dinner is {the size of dinner} long, and {the taste of dinner}.".',
    'a bite given back': 'Define object carrot with (the number size, the text taste):\n    Bind number to bite:\n        Return one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'seven without its sentence': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState lunch\'s size.',
    'Copy into': 'Define plan as a record with (the row 3, the hops 10).\nCopy plan into mine.',
    'Define for a part': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nDefine the row of mine as 4.',
    'half the sign typed again': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState "Do " joined to the second of pieces.',
    'cut in the middle of the sentence': 'Define sign as "Do not feed the rabbits.".\nState the first of sign split by "not " joined to the second of sign split by "not ".',
    'joined to in front': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces.\nState joined to the second of pieces.',
    // What beginners type (2026-12-20: a hundred or so tried, and half got only "Not quite!").
    'the first line unchanged': 'Define answer as 12 * 12.\nState "The answer is {answer}.".',
    'the math in quote marks': 'Define answer as "13 * 13".\nState "The answer is {answer}.".',
    'answer without a hole': 'Define answer as 7 * 7.\nState "The answer is (answer).".',
    'kept but never said': 'Define answer as 7 * 7.',
    'text plus a variable': 'Define answer as 7 * 7.\nState "The answer is " + answer.',
    'the sentence without quote marks': 'Define answer as 7 * 7.\nState The answer is {answer}.',
    'become without its s': 'Define hops as 0.\nThe hops become hops + 1.\nState "Hop {hops}!".',
    'one more than nothing': 'Define hops as 0.\nThe hops becomes + 1.\nState "Hop {hops}!".',
    'added but not kept': 'Define hops as 0.\nhops + 1.\nState "Hop {hops}!".',
    'only the last hop': 'Define hops as 0.\nThe hops becomes hops + 1.\nThe hops becomes hops + 1.\nThe hops becomes hops + 1.\nState "Hop {hops}!".',
    'stopped early': 'Define hops as 0.\nThe hops becomes hops + 1.\nState "Hop {hops}!".',
    'the numbers alone': 'Define hops as 0.\nThe hops becomes hops + 1.\nState hops.\nThe hops becomes hops + 1.\nState hops.\nThe hops becomes hops + 1.\nState hops.',
    'no Otherwise at all': 'Define hops as 5.\nIf hops is greater than 3, state "Rest!".',
    'the two sides swapped': 'Define hops as 5.\nIf hops is greater than 3, state "Keep going!".\nOtherwise, state "Rest!".',
    'never started': 'Define hops as 0.\nWhile hops is 10, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.',
    'not ten hops': 'Define hops as 0.\nWhile hops is less than 9, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.',
    'halfway every time': 'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    State "Halfway!".\nDone.',
    'halfway too early': 'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    If hops is 3, state "Halfway!".\n    State "Hop {hops}!".\nDone.',
    'Lettuce at the front': 'Define friends as a series with ("Lettuce", "Grace", "Hopper", "friend").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'two friends in one text': 'Define friends as a series with ("Grace", "Hopper", "friend, Lettuce").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'somebody left out': 'Define friends as a series with ("Grace", "Hopper", "Lettuce").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'only the last day': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes count.\nDone.\nState "I hopped {total} times!".',
    'the days counted': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes total + 1.\nDone.\nState "I hopped {total} times!".',
    'ten without its sentence': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes total + count.\nDone.\nState total.',
    'For each without repeat': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops:\n    The total becomes total + count.\nDone.\nState "I hopped {total} times!".',
    'the total not kept': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    total + count.\nDone.\nState "I hopped {total} times!".',
    'cheer the wrong way around': 'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, return "Keep going!".\n    Otherwise, return "Rest!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'cheer asks for five': 'Bind text to cheer, given (the number hops):\n    If hops is 5, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'no given': 'Bind text to cheer (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'given without its kind': 'Bind text to cheer, given (hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'what it gives back left out': 'Bind cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'hops never given': 'Bind text to cheer:\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'cheer broken': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2) but void is "Keep going!".',
    'but void is in the wrong place': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5).\nState cast cheer on (2).\nBut void is "Keep going!".',
    'one hop each': 'Bind void to hop, given (the number times):\n    State "Hop {times}!".\nDone.\nCast hop on (3).\nCast hop on (2).',
    'hop counts from zero': 'Bind void to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        State "Hop {hops}!".\n        The hops becomes hops + 1.\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'the hops count down': 'Bind void to hop, given (the number times):\n    While times is greater than 0, repeat:\n        State "Hop {times}!".\n        The times becomes times - 1.\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'a Return in a void function': 'Bind void to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\n    Return void.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'times never given': 'Bind void to hop:\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',

    // What the play-testers typed that got a wrong or a general reply (2026-12-24).
    'Grace again': 'State "Hello, Grace!".',
    'the question alone': 'State "What is 12 * 12?".',
    '= for Define': 'answer = 13 * 13.\nState "The answer is {answer}.".',
    'the hole gone': 'Define answer as 13 * 13.\nState "The answer is (answer).".',
    'If hops is not': 'Define hops as 2.\nState "Hop {hops}!".\nIf hops is 3, state "Rest!".\nIf hops is not 3, state "Keep going!".',
    'no question at all': 'Define hops as 2.\nState "Hop {hops}!".\nIf hops is 3, state "Rest!".\nState "Keep going!".',
    'the deciding gone': 'Define hops as 2.\nState "Keep going!".',
    'the question changed instead': 'Define hops as 5.\nIf hops is greater than 6, state "Rest!".\nOtherwise, state "Keep going!".',
    'nothing said for two hops': 'Define hops as 2.\nIf hops is greater than 3, state "Rest!".',
    'still five hops': 'Define hops as 5.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".',
    'Add for Lettuce': 'Define friends as a series with ("Grace", "Hopper", "friend").\nAdd "Lettuce" to friends.\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'and before Lettuce': 'Define friends as a series with ("Grace", "Hopper", "friend" and "Lettuce").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'the total without a hole': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes total + count.\nDone.\nState "I hopped total times!".',
    'a comma after repeat': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat, the total becomes total + count.\nState "I hopped {total} times!".',
    'no cast': 'Bind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n    Done.\n    Return total.\nDone.\nState cast add-up on (a series with (3, 5, 2)).\nState cast add-up on (a series with (4, 1, 6)).\nState add-up on (a series with (0, 0, 0)).',
    'give back for return': 'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, give back "Rest!".\n    Otherwise, give back "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'the count outside hop': 'Define hops as 0.\nBind void to hop, given (the number times):\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'nothing said about what it gives back': 'Bind hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'For each in a number': 'Bind void to hop, given (the number times):\n    For each n in times, repeat:\n        State "Hop {n}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'a dot for the size': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nState "Lunch is {lunch.size} long, and {lunch.taste}.".',
    'is between the field and its value': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size is 9, the taste is "crunchy" }.\nState lunch.',
    'bite outside the carrot': 'Define object carrot with (the number size, the text taste).\nBind void to bite:\n    One\'s size becomes one\'s size - 1.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.',
    'a bite not kept': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\n',
    'the plans, and more': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".\nState the row of mine.',

    // Text: the sign (2026-12-24).
    'replaced by nothing': 'Define sign as "Do not feed the rabbits.".\nState replace "not " with "" in sign.',
    'two holes side by side': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState "{the first of pieces}{the second of pieces}".',
    'split in front of the sign': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as split sign by "not ".\nState the first of pieces joined to the second of pieces.',
    'another word for split by': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign cut by "not ".\nState the first of pieces joined to the second of pieces.',
    'not without quote marks': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by not.\nState the first of pieces joined to the second of pieces.',
    'Remove from the sign': 'Define sign as "Do not feed the rabbits.".\nRemove "not " from sign.\nState sign.',
    'a piece of the uncut sign': 'Define sign as "Do not feed the rabbits.".\nState the first of sign joined to the second of sign.',
    'a piece with \'s': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState pieces\'s first joined to pieces\'s second.',
    'plus for joined to': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces + the second of pieces.',
    'and for joined to': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces and the second of pieces.',
    'join in front': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState join the first of pieces to the second of pieces.',
    'joined with no to': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces joined with the second of pieces.',
    'joining the whole series': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState pieces joined to pieces.',
    'nothing was cut': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "Not ".\nState the first of pieces joined to the second of pieces.',
    'a piece too far': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces joined to the third of pieces.',
    'the pieces, not joined': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState pieces.',
    'a piece on each line': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces.\nState the second of pieces.',
    'two spaces in the sign': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not".\nState the first of pieces joined to the second of pieces.',
    'every space gone': 'Define sign as "Do not feed the rabbits.".\nDefine words as sign split by " ".\nState the first of words joined to the third of words joined to the fourth of words joined to the fifth of words.',
    'no space in the sign': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by " not ".\nState the first of pieces joined to the second of pieces.',
    'back to front': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the second of pieces joined to the first of pieces.',
    'the sign as it was': 'Define sign as "Do not feed the rabbits.".\nState sign.',
    'only one piece': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces.',
    'the sign typed again': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState "Do feed the rabbits.".',

    // The right words, from a program that didn't do the work (audit, 2026-12-23).
    'thirteen thirteens by hand': 'Define answer as 169.\nState "The answer is {answer}.".',
    'seven sevens by hand': 'Define answer as 49.\nState "The answer is {answer}.".',
    'times without the star': 'Define answer as 7 times 7.\nState "The answer is {answer}.".',
    'a variable nobody says': 'Define hops as 0.\nThe hops becomes 1.\nState "Hop 1!".\nState "Hop 2!".\nState "Hop 3!".',
    'too few hops to start': 'Define hops as 2.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".',
    'the wrong number of hops': 'Define hops as 5.\nIf hops is greater than 4, state "Rest!".\nOtherwise, state "Keep going!".',
    'cheer never asked': 'Bind text to cheer, given (the number hops):\n    Return "Rest!".\nDone.\nState "Rest!".\nState "Keep going!".',
    'cheer asks for the wrong number': 'Bind text to cheer, given (the number hops):\n    If hops is greater than 2, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'Carrot with a capital': 'Define object Carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState lunch.',
    'the carrots typed out': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is 9 long, and crunchy.".\nState "Dinner is 4 long, and soft.".',
    'the size typed out': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is 7 long.".',
    'one big bite': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 2.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'a copy of': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as a copy of plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'the plans typed out': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nState "Grace: row 3, 10 hops.".\nState "Hopper: row 4, 10 hops.".',

    'all in small letters': 'State "hello, grace!".',
    'unchanged': 'State "Hello, rabbits!".',
    'hello to Hopper first': 'State "Hello, Hopper!".',
    'no period at the end': 'State "Hello, Grace!"',
    'a quote mark missing': 'State "Hello, Grace!.',
    'both quote marks gone': 'State Hello, Grace!.',
    'the first word is not State': 'Stat "Hello, Grace!".',
    'everything deleted': '',
    'the sum in quote marks': 'State "What is 12 * 12?".\nState "12 * 12".',
    'worked it out by hand': 'State "What is 12 * 12?".\nState 144.',
    '"times" as a word': 'State "What is 12 * 12?".\nState 12 times 12.',
    'an x for times': 'State "What is 12 * 12?".\nState 12 x 12.',
    '= 144 on the end': 'State "What is 12 * 12?".\nState 12 * 12 = 144.',
    'both on one line': 'State "What is 12 times 12?" 12 * 12.',
    'the hole filled in by hand': 'Define answer as 12 * 12.\nState "The answer is {169}.".',
    'thirteen in words': 'Define answer as thirteen * thirteen.\nState "The answer is {answer}.".',
    'no period in the sentence': 'Define answer as 7 * 7.\nState "The answer is {answer}".',
    'no name at all': 'State "The answer is 49.".',
    'another name': 'Define result as 7 * 7.\nState "The answer is {result}.".',
    'the sum in the quote marks': 'State "The answer is 7 * 7.".',
    'only the number': 'Define answer as 7 * 7.\nState answer.',
    'the name outside the sentence': 'Define answer as 7 * 7.\nState "The answer is " answer.',
    'no "as"': 'Define answer 7 * 7.\nState "The answer is {answer}.".',
    '= instead of as': 'Define answer = 7 * 7.\nState "The answer is {answer}.".',
    'a capital letter': 'Define Answer as 7 * 7.\nState "The answer is {answer}.".',
    'a space in the name': 'Define my answer as 7 * 7.\nState "The answer is {answer}.".',
    'the Define line last': 'State "The answer is {answer}.".\nDefine answer as 7 * 7.',
    'a typo in the hole': 'Define answer as 7 * 7.\nState "The answer is {answr}.".',
    'the Define not first': 'State count.\nDefine count as 3.\nThe count becomes count - 1.\nState count.\nThe count becomes count - 1.\nState count.\nState "Go!".',
    'the same number twice': 'Define count as 3.\nState count.\nState count.\nThe count becomes count - 1.\nThe count becomes count - 1.\nState count.\nState "Go!".',
    '"Go!" too early': 'Define count as 3.\nState "Go!".\nState count.\nThe count becomes count - 1.\nState count.\nThe count becomes count - 1.\nState count.',
    // Right programs that know more than the lesson has taught (play-tested: `Increment` was told
    // "you counted them yourself").
    'Increment for becomes': 'Define the number hops as 0.\nIncrement hops by 1.\nState "Hop {the hops}!".\nIncrement hops by 1.\nState "Hop {the hops}!".\nIncrement hops by 1.\nState "Hop {the hops}!".',
    'a loop before loops': 'For each n in the range 1 to 3, repeat:\n    State "Hop {n}!".\nDone.',
    'when for Otherwise': 'Define hops as 2.\nState "Hop {hops}!".\nState "Rest!" when hops is 3, otherwise "Keep going!".',
    'when for If': 'Define hops as 5.\nState "Rest!" when hops is greater than 3, otherwise "Keep going!".',
    'ten with For each': 'For each n in the range 1 to 10, repeat:\n    State "Hop {n}!".\nDone.',
    'six with For each': 'For each n in the range 1 to 6, repeat:\n    State "Hop {n}!".\n    If n is 3, state "Halfway!".\nDone.',
    'Lettuce inserted': 'Define friends as a series with ("Grace", "Hopper", "friend").\nInsert "Lettuce" into friends.\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'ten added up another way': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nDefine day as 1.\nWhile day is less than 4, repeat:\n    The total becomes total + item day of hops.\n    The day becomes day + 1.\nDone.\nState "I hopped {total} times!".',
    'the nothing handled another way': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5).\nDefine second as cast cheer on (2).\nIf second is void, state "Keep going!".',
    'counted by hand': 'State "Hop 1!".\nState "Hop 2!".\nState "Hop 3!".',
    'said before made bigger':'Define hops as 0.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.',
    'started at one': 'Define hops as 1.\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".',
    'the name without a hole': 'Define hops as 0.\nThe hops becomes hops + 1.\nState "Hop hops!".',
    '"is" instead of becomes': 'Define hops as 0.\nThe hops is hops + 1.\nState "Hop {hops}!".',
    '= instead of becomes': 'Define hops as 0.\nThe hops = hops + 1.\nState "Hop {hops}!".',
    'Define a second time': 'Define hops as 0.\nDefine hops as hops + 1.\nState "Hop {hops}!".',
    'a typo in the name': 'Define hops as 0.\nThe hosp becomes hops + 1.\nState "Hop {hops}!".',
    'no comma after Otherwise': 'Define hops as 2.\nState "Hop {hops}!".\nIf hops is 3, state "Rest!".\nOtherwise state "Keep going!".',
    'Else for Otherwise': 'Define hops as 2.\nState "Hop {hops}!".\nIf hops is 3, state "Rest!".\nElse, state "Keep going!".',
    'Otherwise above the If': 'Define hops as 2.\nState "Hop {hops}!".\nOtherwise, state "Keep going!".\nIf hops is 3, state "Rest!".',
    'a second If': 'Define hops as 2.\nState "Hop {hops}!".\nIf hops is 3, state "Rest!".\nIf hops is 2, state "Keep going!".',
    'the > sign': 'Define hops as 5.\nIf hops > 3, state "Rest!".\nOtherwise, state "Keep going!".',
    'Rest! with no If': 'State "Rest!".',
    'the start changed instead': 'Define hops as 5.\nWhile hops is less than 3, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.',
    'ten copies, no While': Array.from({ length: 10 }, (_, i) => `State "Hop ${i + 1}!".`).join('\n'),
    'the < sign': 'Define hops as 0.\nWhile hops < 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nDone.',
    'the If after Done': 'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.\nIf hops is 3, state "Halfway!".',
    'said before counted': 'Define hops as 0.\nWhile hops is less than 6, repeat:\n    State "Hop {hops}!".\n    The hops becomes hops + 1.\n    If hops is 3, state "Halfway!".\nDone.',
    'no repeat': 'Define hops as 0.\nWhile hops is less than 6:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nDone.',
    'no comma before repeat': 'Define hops as 0.\nWhile hops is less than 6 repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nDone.',
    '"is" left out': 'Define hops as 0.\nWhile hops less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nDone.',
    'no Done at the end': 'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".',
    'Lettuce without quote marks': 'Define friends as a series with ("Grace", "Hopper", "friend", Lettuce).\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'no comma before Lettuce': 'Define friends as a series with ("Grace", "Hopper", "friend" "Lettuce").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'a second Define friends': 'Define friends as a series with ("Grace", "Hopper", "friend").\nDefine friends as a series with ("Lettuce").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'lettuce without a capital': 'Define friends as a series with ("Grace", "Hopper", "friend", "lettuce").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'Lettuce greeted by hand': 'Define friends as a series with ("Grace", "Hopper", "friend").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.\nState "Hello, Lettuce!".',
    'the State inside the loop': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes total + count.\n    State "I hopped {total} times!".\nDone.',
    'the total never started': 'Define hops as a series with (3, 5, 2).\nFor each count in hops, repeat:\n    The total becomes total + count.\nDone.\nState "I hopped {total} times!".',
    'the total started inside the loop': 'Define hops as a series with (3, 5, 2).\nFor each count in hops, repeat:\n    Define total as 0.\n    The total becomes total + count.\nDone.\nState "I hopped {total} times!".',
    'the whole series added': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes total + hops.\nDone.\nState "I hopped {total} times!".',
    '"of" instead of "in"': 'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count of hops, repeat:\n    The total becomes total + count.\nDone.\nState "I hopped {total} times!".',
    'ten worked out by hand': 'Define hops as a series with (3, 5, 2).\nState "I hopped 10 times!".',
    'the zeros without a series': 'Bind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n    Done.\n    Return total.\nDone.\nState cast add-up on (a series with (3, 5, 2)).\nState cast add-up on (a series with (4, 1, 6)).\nState cast add-up on (0, 0, 0).',
    'no State in front': 'Bind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n    Done.\n    Return total.\nDone.\nState cast add-up on (a series with (3, 5, 2)).\nState cast add-up on (a series with (4, 1, 6)).\nCast add-up on (a series with (0, 0, 0)).',
    'zero worked out by hand': 'Bind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n    Done.\n    Return total.\nDone.\nState cast add-up on (a series with (3, 5, 2)).\nState cast add-up on (a series with (4, 1, 6)).\nState 0.',
    'state instead of return': 'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, state "Rest!".\n    Otherwise, state "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'no Otherwise line': 'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'Bind number': 'Bind number to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'no return before the words': 'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'no Done for the Bind': 'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nState cast cheer on (5).\nState cast cheer on (2).',
    'no function at all': 'Define hops as 5.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".\nThe hops becomes 2.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".',
    '"is" left out of but void is': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5).\nState cast cheer on (2) but void "Keep going!".',
    'or instead of but void is': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5).\nState cast cheer on (2) or "Keep going!".',
    'a number for the nothing': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5).\nState cast cheer on (2) but void is 0.',
    'but void is inside cheer': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void but void is "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'another question': 'State "What is 12 + 12?".\nState 12 * 12.',
    'hop one never said': 'Define hops as 0.\nThe hops becomes hops + 1.\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".',
    'a loop that says nothing': 'Define hops as 0.\nWhile hops is less than 10, repeat:\n    The hops becomes hops + 1.\nDone.',
    'the State after Done': 'Define hops as 0.\nWhile hops is less than 10, repeat:\n    The hops becomes hops + 1.\nDone.\nState "Hop {hops}!".',
    'nothing about halfway': 'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.',
    'halfway at another hop': 'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 2, state "Halfway!".\nDone.',
    'but void is, and something else wrong': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5).\nState cat cheer on (2) but void is "Keep going!".',
    'the State after the loop': 'Bind void to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n    Done.\n    State "Hop {hops}!".\nDone.\nCast hop on (3).\nCast hop on (2).',
    'said between the bites': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".\nCast lunch\'s bite.',
    'a part spelled another way': 'Define plan as a record with (the rw 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'joined, and nobody says it': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nthe first of pieces joined to the second of pieces.',
    'the sign said twice': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces joined to the second of pieces.\nState the first of pieces joined to the second of pieces.',
    'a tug with no Bind': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.',
    'no rabbit to start it': 'Have rabbit start a task as left:\n    Return 2 + 0 + 3.\nDone.',
    'cheer changed instead': 'Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'Bind number to hop': 'Bind number to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'State in front of the cast': 'Bind void to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nDone.\nState cast hop on (3).\nCast hop on (2).',
    'always three hops': 'Bind void to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than 3, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
    'only one Done': 'Bind void to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nCast hop on (3).\nCast hop on (2).',
    'the hops by hand': 'State "Hop 1!".\nState "Hop 2!".\nState "Hop 3!".\nState "Hop 1!".\nState "Hop 2!".',
    'six hops by hand':'State "Hop 1!".\nState "Hop 2!".\nState "Hop 3!".\nState "Halfway!".\nState "Hop 4!".\nState "Hop 5!".\nState "Hop 6!".',
    '"than" left out':'Define hops as 5.\nIf hops is greater 3, state "Rest!".\nOtherwise, state "Keep going!".',
    'five in quote marks': 'Define hops as 5.\nIf hops is "5", state "Rest!".\nOtherwise, state "Keep going!".',
    'no comma after the question': 'Define hops as 5.\nIf hops is greater than 3 state "Rest!".\nOtherwise, state "Keep going!".',
    'asks whether hops is five': 'Define hops as 5.\nIf hops is 5, state "Rest!".\nOtherwise, state "Keep going!".',
    'no period on the end': 'Define hops as 5.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!"',
    'the joke in the wrong order':'State "Lettuce!".\nState "Knock, knock!".\nState "Who\'s there?".\nState "Lettuce who?".\nState "Lettuce in, it\'s cold out here!".',
    // Objects (the garden)
    'Define carrot, no object': 'Define carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'a field without the': 'Define object carrot with (number size, text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'fields without kinds': 'Define object carrot with (the size, the taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'a colon after the object': 'Define object carrot with (the number size, the text taste):\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'a carrot, not a new carrot': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'parentheses to make one': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot (the size 9, the taste "crunchy").\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'filling in without the': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { size 9, taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'a taste without quote marks': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste soft }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'the size as text': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size "9", the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'the taste left out': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4 }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'whose size?': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {size} long, and {taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'the carrot\'s size': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {carrot\'s size} long, and {carrot\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'the whole carrot': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState lunch.\nState dinner.',
    'a carrot nobody described': 'Define lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'only lunch': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".',
    'mixed up': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 4, the taste "soft" }.\nDefine dinner as a new carrot { the size 9, the taste "crunchy" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
    'four loose variables': 'Define lunch-size as 9.\nDefine lunch-taste as "crunchy".\nDefine dinner-size as 4.\nDefine dinner-taste as "soft".\nState "Lunch is {lunch-size} long, and {lunch-taste}.".\nState "Dinner is {dinner-size} long, and {dinner-taste}.".',
    // Records (the garden)
    'a part without the': 'Define plan as a record with (row 3, hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'a record without with': 'Define plan as a record (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'curly brackets': 'Define plan as a record with { the row 3, the hops 10 }.\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'of without the': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState row of plan.',
    'a hole without the': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {row of plan}, {hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'whose row?': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {row}, {hops} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'a part it does not have': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the clover of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'the row as text': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes "4".\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'a plan joined to a sentence': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: " joined to plan.\nState "Hopper: " joined to mine.',
    'the whole plan': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState plan.\nState mine.',
    'Grace\'s row changed': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of plan becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'Hopper\'s row not changed': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    'typed out again': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as a record with (the row 4, the hops 10).\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
    // Text (the garden)
    // Methods (the garden)
    'the method under a period': 'Define object carrot with (the number size, the text taste).\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'a change with no method around it': 'Define object carrot with (the number size, the text taste):\n    One\'s size becomes one\'s size - 1.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nState "It is {lunch\'s size} long.".',
    'no Done for the carrot': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'a bite with no Cast': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nlunch\'s bite.\nlunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'whose bite?': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast bite.\nCast bite.\nState "It is {lunch\'s size} long.".',
    'size without one': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        The size becomes size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'lunch inside the method': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        The lunch\'s size becomes lunch\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'a bite that gives back a number': 'Define object carrot with (the number size, the text taste):\n    Bind number to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'State in front of the bite': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nState cast lunch\'s bite.\nState cast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'the carrot\'s bite': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast carrot\'s bite.\nCast carrot\'s bite.\nState "It is {lunch\'s size} long.".',
    'one bite': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'a bite that grows it': 'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size + 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
    'bitten by hand': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nThe lunch\'s size becomes lunch\'s size - 2.\nState "It is {lunch\'s size} long.".',
    'in a hole, and maybe void': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State "{the entry for snack in garden}".\nDone.',
    'nowhere, and void too': 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    If the entry for snack in garden is void, state "nowhere".\n    State the entry for snack in garden.\nDone.',
    // ── Books ──
    'each pile said beside its trips': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State "{pile}: {math\'s ceiling of (pile / 4)} trips".\n    Done.\nDone.',
    'Math with a capital': 'Define piles as a series with (10, 7, 13).\nPull a book on Math.\n    For each pile in piles, repeat:\n        State Math\'s ceiling of (pile / 4).\n    Done.\nDone.',
    'a curly apostrophe': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math’s ceiling of (pile / 4).\n    Done.\nDone.',
    'the wrong brackets': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of [pile / 4].\n    Done.\nDone.',
    'words put after the trips': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4) trips.\n    Done.\nDone.',
    'asked, but not said': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        math\'s ceiling of (pile / 4).\n    Done.\nDone.',
    'the pile in quote marks': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of ("pile" / 4).\n    Done.\nDone.',
    'a Done too many': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\n    Done.\nDone.\nDone.',
    'not four to a trip': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 3).\n    Done.\nDone.',
    'four taken away': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile - 4).\n    Done.\nDone.',
    'all the piles in one': 'Define piles as a series with (10, 7, 13).\nDefine total as 0.\nFor each pile in piles, repeat:\n    The total becomes total + pile.\nDone.\nPull a book on math.\n    State math\'s ceiling of (total / 4).\nDone.',
    'the trips on one line': 'Define piles as a series with (10, 7, 13).\nDefine trips as a series of number.\nPull a book on math.\n    For each pile in piles, repeat:\n        Insert math\'s ceiling of (pile / 4) into trips.\n    Done.\nDone.\nState trips.',
    'trips said too': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State "{math\'s ceiling of (pile / 4)} trips".\n    Done.\nDone.',
    'the book pulled another way': 'Define piles as a series with (10, 7, 13).\nPull a book about math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\n    Done.\nDone.',
    'the book pulled in quote marks': 'Define piles as a series with (10, 7, 13).\nPull a book on "math".\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\n    Done.\nDone.',
    'another mark after the book': 'Define piles as a series with (10, 7, 13).\nPull a book on math:\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\n    Done.\nDone.',
    'the book still on the shelf': 'Define piles as a series with (10, 7, 13).\nFor each pile in piles, repeat:\n    State math\'s ceiling of (pile / 4).\nDone.',
    'the book put back too soon': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\nDone.\nFor each pile in piles, repeat:\n    State math\'s ceiling of (pile / 4).\nDone.',
    'one Done for two blocks': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\nDone.',
    'a ceiling that is nobody\'s': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State ceiling of (pile / 4).\n    Done.\nDone.',
    'no of after the ceiling': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling (pile / 4).\n    Done.\nDone.',
    'something the book does not have': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceil of (pile / 4).\n    Done.\nDone.',
    'all three piles asked about': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (piles / 4).\n    Done.\nDone.',
    'no loop through the piles': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    State math\'s ceiling of (pile / 4).\nDone.',
    'another sign for dividing': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile divided by 4).\n    Done.\nDone.',
    'the trips gone with the block': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        Define trips as math\'s ceiling of (pile / 4).\n    Done.\nDone.\nState trips.',
    'nothing under the piles': 'Define piles as a series with (10, 7, 13).',
    'the piles changed': 'Define piles as a series with (10, 7, 12).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\n    Done.\nDone.',
    'a dot for the apostrophe': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math.ceiling of (pile / 4).\n    Done.\nDone.',
    'a hole with no quote marks round it': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State {math\'s ceiling of (pile / 4)}.\n    Done.\nDone.',
    'worked out, and never said': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        Define trips as math\'s ceiling of (pile / 4).\n    Done.\nDone.',
    'one sum with typed numbers': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    State math\'s round of (9.2).\nDone.',
    'part of a trip left over': 'Define piles as a series with (10, 7, 13).\nBind number to trips, given (the number x):\n    Return (x + 3) / 4.\nDone.\nFor each pile in piles, repeat:\n    State cast trips on (pile).\nDone.',
    'one more than the floor': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s floor of (pile / 4) + 1.\n    Done.\nDone.',
    'the trips worked out by hand': 'Define piles as a series with (10, 7, 13).\nState 3.\nState 2.\nState 4.',
    'one pile at a time': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    State math\'s ceiling of (the first of piles / 4).\n    State math\'s ceiling of (the second of piles / 4).\n    State math\'s ceiling of (the third of piles / 4).\nDone.',
    'the trips without the book': 'Define piles as a series with (10, 7, 13).\nFor each pile in piles, repeat:\n    If pile % 4 is 0, state pile / 4.\n    Otherwise, state (pile - pile % 4) / 4 + 1.\nDone.',
    'the words of the asking': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State "math\'s ceiling of (pile / 4)".\n    Done.\nDone.',
    'rounded, and one left behind': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s round of (pile / 4).\n    Done.\nDone.',
    'rounded down': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s floor of (pile / 4).\n    Done.\nDone.',
    'divided outside the brackets': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile) / 4.\n    Done.\nDone.',
    'half trips': 'Define piles as a series with (10, 7, 13).\nFor each pile in piles, repeat:\n    State pile / 4.\nDone.',
    'only how many in each pile': 'Define piles as a series with (10, 7, 13).\nFor each pile in piles, repeat:\n    State pile.\nDone.',
    'multiplied': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile * 4).\n    Done.\nDone.',
    'the sum upside down': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (4 / pile).\n    Done.\nDone.',
    'all the trips together': 'Define piles as a series with (10, 7, 13).\nDefine trips as 0.\nPull a book on math.\n    For each pile in piles, repeat:\n        The trips becomes trips + math\'s ceiling of (pile / 4).\n    Done.\nDone.\nState trips.',
    'the radishes three times': 'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (10 / 4).\n    Done.\nDone.',
    'the trips and more': 'Define piles as a series with (10, 7, 13).\nDefine trips as 0.\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\n        The trips becomes trips + math\'s ceiling of (pile / 4).\n    Done.\nDone.\nState trips.',
    // ── Failure ──
    'the same thing in other words': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: failed, {the message of the failure}".\n    Done.\nDone.',
    'exception for failure': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of exception:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'another word for In case of failure': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    If failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'a Try with no In case': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\nDone.',
    'but void is for a failure': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    State "{spot}: {cast dig on (spot) but void is 0} minutes".\nDone.',
    'the failure not handled': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    Return 20.\nDone.\nState cast dig on ("by the gate").',
    'asked with is a failure': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Define dug as cast dig on (spot).\n    If dug is a failure, state "{spot}: {the message of dug}".\n    Otherwise, state "{spot}: {dug} minutes".\nDone.',
    'passed off to nobody': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    State "{spot}: {cast dig on (spot) or pass the failure off} minutes".\nDone.',
    'words to stand in for a number': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    State "{spot}: {cast dig on (spot) but on failure "no"} minutes".\nDone.',
    'the reason asked for without a Try': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    State "{spot}: {cast dig on (spot) but on failure the message of the failure}".\nDone.',
    'In case before the Try': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    In case of failure:\n        State "x".\n    Done.\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\nDone.',
    'more than one failure': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failures:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'no Done before In case': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'Try without to': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'In case of failure without its colon': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure,\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'more on the line after Try to': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to dig:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'three Dones, and one missing': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.',
    'four Dones': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.\nDone.',
    'the spot gone with the loop': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nTry to:\n    For each spot in spots, repeat:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\nDone.\nIn case of failure:\n    State "{spot}: {the message of the failure}".\nDone.',
    'the failure gone with its block': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: no".\n    Done.\n    State the message of the failure.\nDone.',
    'the minutes gone with the Try': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        Define minutes as cast dig on (spot).\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\n    State "{spot}: {minutes} minutes".\nDone.',
    'the failure itself': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the failure}".\n    Done.\nDone.',
    'message with no the': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {message of the failure}".\n    Done.\nDone.',
    'the message of nothing': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {message}".\n    Done.\nDone.',
    'another word for message': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the reason of the failure}".\n    Done.\nDone.',
    'dig with no cast': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'cast dig without on': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'holes with no quote marks round them': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State {spot}: {the message of the failure}.\n    Done.\nDone.',
    'a hole left open': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure".\n    Done.\nDone.',
    'all the places at once': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nTry to:\n    State "{spots}: {cast dig on (spots)} minutes".\nDone.\nIn case of failure:\n    State "{spot}: {the message of the failure}".\nDone.',
    'no loop through the places': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nTry to:\n    State "{spot}: {cast dig on (spot)} minutes".\nDone.\nIn case of failure:\n    State "{spot}: {the message of the failure}".\nDone.',
    'the place and the minutes, not in holes': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State spot, cast dig on (spot).\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'dig changed, and refused': 'Bind number to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'nothing under the places': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").',
    'the digging changed': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    Return 20.\nDone.\nState cast dig on ("by the wall") but on failure 0.',
    'every place at once': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nState spots.',
    'dug at the word spot': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on ("spot")} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'stopped at the wall': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nTry to:\n    For each spot in spots, repeat:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
    'the reasons typed in': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    If spot is "by the wall", state "by the wall: too many stones".\n    If spot is "by the gate", state "by the gate: 20 minutes".\n    If spot is "by the oak", state "by the oak: too many roots".\n    If spot is "under the hedge", state "under the hedge: somebody lives there".\nDone.',
    'one place after another': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nTry to:\n    State "by the wall: {cast dig on ("by the wall")} minutes".\nDone.\nIn case of failure:\n    State "by the wall: {the message of the failure}".\nDone.\nTry to:\n    State "by the gate: {cast dig on ("by the gate")} minutes".\nDone.\nIn case of failure:\n    State "by the gate: {the message of the failure}".\nDone.\nTry to:\n    State "by the oak: {cast dig on ("by the oak")} minutes".\nDone.\nIn case of failure:\n    State "by the oak: {the message of the failure}".\nDone.\nTry to:\n    State "under the hedge: {cast dig on ("under the hedge")} minutes".\nDone.\nIn case of failure:\n    State "under the hedge: {the message of the failure}".\nDone.',
    'a stand-in for the reason': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    State "{spot}: {cast dig on (spot) but on failure 0} minutes".\nDone.',
    'the words of the digging': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: the message of the failure".\n    Done.\nDone.',
    'the places on lines of their own': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    State spot.\n    Try to:\n        State cast dig on (spot).\n    Done.\n    In case of failure:\n        State the message of the failure.\n    Done.\nDone.',
    'the reason with no place': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State the message of the failure.\n    Done.\nDone.',
    'the minutes with no place': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'the gate left out': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        Define minutes as cast dig on (spot).\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'the failures left out': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "".\n    Done.\nDone.',
    'twenty of what': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)}".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'the places and more': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\n    State spot.\nDone.',
    'where it failed, but not why': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: can\'t dig here".\n    Done.\nDone.',
    'a failure thrown': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    If spot is "by the wall", throw "too many stones".\nDone.',
    'dig cast again in In case of failure': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on spot} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {cast dig on spot} minutes".\n    Done.\nDone.',
    'In case with no Try at all': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    State "{spot}: {cast dig on (spot)} minutes".\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'a name for the failure': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure (the problem):\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'the reason by another name': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the reason}".\n    Done.\nDone.',
    'only the reasons typed in': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Define hops as cast dig on (spot) but on failure 0.\n    If hops is greater than 0, state "{spot}: {hops} minutes".\n    If spot is "by the wall", state "{spot}: too many stones".\n    If spot is "by the oak", state "{spot}: too many roots".\n    If spot is "under the hedge", state "{spot}: somebody lives there".\nDone.',
    'only the minutes typed in': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        Define minutes as cast dig on (spot).\n        State "{spot}: 20 minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'only one minute': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minute".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
    'the turns said too': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State "Turn {turn}: {cast hopper\'s tug on (turn) + cast grace\'s tug on (turn)}".\n        Done.\n    Done.\nDone.',
    'Grace\'s tug in Hopper\'s module': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nPull hopper.\n    For each turn in turns, repeat:\n        State cast hopper\'s tug on (turn) + cast hopper\'s tug on (turn).\n    Done.\nDone.',
    'a module named with a capital': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object Gracie with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'Grace\'s module inside Hopper\'s': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\n    Define object grace with module:\n        Bind number to tug, given (the number turn):\n            Return turn * 2.\n        Done.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a self in the module': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return self\'s turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'the tugs in quote marks': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State "{cast hopper\'s tug on (turn)}" + "{cast grace\'s tug on (turn)}".\n        Done.\n    Done.\nDone.',
    'made new, and refused': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nDefine g as a new grace.\nPull hopper.\n    State g\'s tug.\nDone.',
    'made new, and no module': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with (the number turn):\n    Bind number to tug:\n        Return one\'s turn * 2.\n    Done.\nDone.\nPull hopper.\n    For each turn in turns, repeat:\n        Define g as a new grace { the turn turn }.\n        State cast hopper\'s tug on (turn) + cast g\'s tug.\n    Done.\nDone.',
    'asked, and never used': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Define h as cast hopper\'s tug on (turn).\n            Define g as cast grace\'s tug on (turn).\n            State turn + 10.\n        Done.\n    Done.\nDone.',
    'a module with fields': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with (the number turn) and module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a rabbit with a capital': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object Grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'the module said another way': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine module grace:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a module with no colon': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'an object that is no module': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a book of Grace': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with book:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'two loose tugs again': 'Bind number to tug, given (the number turn):\n    Return 10 - turn.\nDone.\nBind number to tug, given (the number turn):\n    Return turn * 2.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nFor each turn in turns, repeat:\n    State cast tug on (turn) + cast tug on (turn).\nDone.',
    'no function in the module': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Return turn * 2.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'the module missing a Done': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a tug that says no kind': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a tug by another name': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to pull, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a tug with no turn to go by': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug:\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'the tug where the turn goes': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return tug * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a tug that is no number': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind void to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a tug that gives nothing back': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        State turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'two in one pull': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper and grace.\n    For each turn in turns, repeat:\n        State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n    Done.\nDone.',
    'a colon after a pull': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper:\n    Pull grace:\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'pulled like a book': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull a book on hopper.\n    Pull a book on grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'any old rabbit pulled': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull a rabbit as hopper.\n    Pull a rabbit as grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'the word module in a pull': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull the module hopper.\n    Pull the module grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'only the tug pulled': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper\'s tug.\n    Pull grace\'s tug.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a name pulled in quote marks': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull "hopper".\n    Pull "grace".\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'another word for Pull': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nImport hopper.\nImport grace.\nFor each turn in turns, repeat:\n    State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\nDone.',
    'a tug after the Done': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\nDone.\nPull grace.\nDone.\nFor each turn in turns, repeat:\n    State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\nDone.',
    'pulled one after the other': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    For each turn in turns, repeat:\n        Define his as cast hopper\'s tug on (turn).\n    Done.\nDone.\nPull grace.\n    For each turn in turns, repeat:\n        State his + cast grace\'s tug on (turn).\n    Done.\nDone.',
    'nothing by that name to pull': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object gracie with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'somebody not pulled': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nFor each turn in turns, repeat:\n    State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\nDone.',
    'a pull or a loop without its Done': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.',
    'one Done more than the blocks': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.\nDone.',
    'a name and a tug with no \'s': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper.tug on (turn) + cast grace.tug on (turn).\n        Done.\n    Done.\nDone.',
    'nobody\'s tug': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast tug on (turn) + cast tug on (turn).\n        Done.\n    Done.\nDone.',
    'a tug with no cast': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State hopper\'s tug on (turn) + grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'the tug of somebody': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast the tug of hopper on (turn) + cast the tug of grace on (turn).\n        Done.\n    Done.\nDone.',
    'a tug with no on': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug (turn) + cast grace\'s tug (turn).\n        Done.\n    Done.\nDone.',
    'a tug on no turn': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug + cast grace\'s tug.\n        Done.\n    Done.\nDone.',
    'a curly mark in hopper\'s': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper’s tug on (turn) + cast grace’s tug on (turn).\n        Done.\n    Done.\nDone.',
    'and for adding': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) and cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'all the turns at once': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        State cast hopper\'s tug on (turns) + cast grace\'s tug on (turns).\n    Done.\nDone.',
    'no loop through the turns': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n    Done.\nDone.',
    'a hole round the sum': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State {cast hopper\'s tug on (turn) + cast grace\'s tug on (turn)}.\n        Done.\n    Done.\nDone.',
    'nothing under the turns': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\n',
    'Hopper\'s half changed': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 12 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'a module, and nobody pulled': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\n',
    'tugged, and never said': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Cast hopper\'s tug on (turn).\n            Cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'made new, and not pulled': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nDefine his as a new hopper { }.\nDefine hers as a new grace { }.\nFor each turn in turns, repeat:\n    State cast his\'s tug on (turn) + cast hers\'s tug on (turn).\nDone.',
    'a module with another name': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace-tug with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace-tug.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace-tug\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'Grace\'s tug left loose': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nBind number to tug, given (the number turn):\n    Return turn * 2.\nDone.\nPull hopper.\n    For each turn in turns, repeat:\n        State cast hopper\'s tug on (turn) + cast tug on (turn).\n    Done.\nDone.',
    'the tugs worked out by hand': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nPull hopper.\n    For each turn in turns, repeat:\n        State cast hopper\'s tug on (turn) + turn * 2.\n    Done.\nDone.',
    'not how Grace tugs': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'somebody never asked': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State 10 + turn.\n        Done.\n    Done.\nDone.',
    'one turn after another': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        State cast hopper\'s tug on (1) + cast grace\'s tug on (1).\n        State cast hopper\'s tug on (2) + cast grace\'s tug on (2).\n        State cast hopper\'s tug on (3) + cast grace\'s tug on (3).\n        State cast hopper\'s tug on (4) + cast grace\'s tug on (4).\n        State cast hopper\'s tug on (5) + cast grace\'s tug on (5).\n    Done.\nDone.',
    'only the turn it comes out': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            If cast hopper\'s tug on (turn) + cast grace\'s tug on (turn) is 14, state turn.\n        Done.\n    Done.\nDone.',
    'stopped at fourteen': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Define sum as cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n            State sum.\n            If sum is 14, stop.\n        Done.\n    Done.\nDone.',
    'only one of the turns': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        State cast hopper\'s tug on (1) + cast grace\'s tug on (1).\n    Done.\nDone.',
    'the same turn every time': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (1) + cast grace\'s tug on (1).\n        Done.\n    Done.\nDone.',
    'only one rabbit': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    For each turn in turns, repeat:\n        State cast hopper\'s tug on (turn).\n    Done.\nDone.',
    'both tugs, and not added': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn).\n            State cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'Hopper twice': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast hopper\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'Grace twice': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast grace\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'one tug taken from the other': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) - cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    'every turn in one number': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        Define sum as 0.\n        For each turn in turns, repeat:\n            The sum becomes sum + cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n        State sum.\n    Done.\nDone.',
    'each turn on top of the last': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        Define sum as 0.\n        For each turn in turns, repeat:\n            The sum becomes sum + cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n            State sum.\n        Done.\n    Done.\nDone.',
    'the turns all on one line': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        Define said as "".\n        For each turn in turns, repeat:\n            The said becomes "{said}{cast hopper\'s tug on (turn) + cast grace\'s tug on (turn)} ".\n        Done.\n        State said.\n    Done.\nDone.',
    'the words of the tugs': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State "hopper\'s tug + grace\'s tug".\n        Done.\n    Done.\nDone.',
    'the tugs and more': 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State turn.\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
    // ── Unions ──
    'not in front': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If not answer is a number, state answer.\n    Otherwise, state "{answer * 2} hops".\nDone.',
    'no loop yet': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nIf answer is a number, state "{answer * 2} hops".\nOtherwise, state answer.',
    'too much in the hole': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2 hops}".\n    Otherwise, state answer.\nDone.',
    'the union taken out': 'Define answers as a series with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.',
    'one hop': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hop".\n    Otherwise, state answer.\nDone.',
    'there and back said too': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops there and back".\n    Otherwise, state answer.\nDone.',
    'is a number with no a': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is number, state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.',
    'the kind in quote marks': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a "number", state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.',
    'another word for the kind': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a string, state answer.\n    Otherwise, state "{answer * 2} hops".\nDone.',
    'asked about Hopper\'s words': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is "too far", state answer.\n    Otherwise, state "{answer * 2} hops".\nDone.',
    'picked out one by one': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nState "{(the first of answers) * 2} hops".',
    'doubled in the wrong place': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state answer.\n    Otherwise, state "{answer * 2} hops".\nDone.',
    'doubled without asking': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    State "{answer * 2} hops".\nDone.',
    'no comma after the question': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.',
    'a number joined to words': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state answer * 2 joined to " hops".\n    Otherwise, state answer.\nDone.',
    'the kind asked another way': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If the type of answer is number, state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.',
    'nothing under the answers': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\n',
    'Hopper\'s answers changed': 'Define answers as a series of (number or text)\n    with (5, "very far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.',
    'asked about the whole series': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answers is a number, state "yes".\n    Otherwise, state answer.\nDone.',
    'all the answers at once': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nState answers.',
    'worked out by hand': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nState "10 hops".\nState "too far".\nState "24 hops".\nState "after lunch".',
    'one variable for each answer': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nDefine peas as the first of answers.\nIf peas is a number, state "{peas * 2} hops".\nOtherwise, state peas.\nDefine beans as the second of answers.\nIf beans is a number, state "{beans * 2} hops".\nOtherwise, state beans.\nDefine clover as the third of answers.\nIf clover is a number, state "{clover * 2} hops".\nOtherwise, state clover.\nDefine pond as the fourth of answers.\nIf pond is a number, state "{pond * 2} hops".\nOtherwise, state pond.\n',
    'the words of the sum': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "answer * 2 hops".\n    Otherwise, state answer.\nDone.',
    'the word answer': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise, state "answer".\nDone.',
    'in a hole without asking': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    State "{answer} hops".\nDone.',
    'hops after everything': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise, state "{answer} hops".\nDone.',
    'only one way': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer} hops".\n    Otherwise, state answer.\nDone.',
    'the words left out': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\nDone.',
    'the numbers left out': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a text, state answer.\nDone.',
    'no hops': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state answer * 2.\n    Otherwise, state answer.\nDone.',
    'the numbers said twice': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    State answer.\nDone.',
    'only true and false': 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    State answer is a number.\nDone.',
};

// What finishes each exercise and Parsons problem, in the order they come in the lesson.
const DONE = {
    channels: [
        [
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    Repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    until arrival is void.\nDone.',
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While true, repeat:\n        If arrival is void, stop.\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State "Here comes {arrival but void is ""}!".\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        If arrival is not void, state "It\'s {arrival}!".\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes a delivery from water.\n    Done.\nDone.\nState "That\'s all!".',
            'Pull a rabbit.\n    Define the channel of text water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define the voidable text arrival as the delivery from water.\n    While arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Repeat:\n        Define arrival as the delivery from water.\n        If arrival is void, stop.\n        State arrival.\n    until false.\nDone.',
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close the water.\n    Done.\n    Define arrival as the delivery from water.\n    While the arrival is not void, repeat:\n        State arrival.\n        The arrival becomes the delivery from water.\n    Done.\nDone.',
            'Pull a rabbit.\n    Define water as a channel of text.\n    Have rabbit start a task:\n        Send "a boot" through water.\n        Send "an apple" through water.\n        Send "a pear" through water.\n        Close water.\n    Done.\n    Define arrival as the delivery from water.\n    Define basket as a series of text.\n    While arrival is not void, repeat:\n        Insert arrival but void is "" into basket.\n        The arrival becomes the delivery from water.\n    Done.\n    For each thing in basket, state thing.\nDone.',
        ],
    ],
    lesson1: [
        ['State "Hello, Grace!".', 'State "Hello, Grace.".'],
        ['State "Hello, Hopper!".'],
        ['State "Knock, knock!".\nState "Who\'s there?".\nState "Lettuce!".\nState "Lettuce who?".\nState "Lettuce in, it\'s cold out here!".'],
    ],
    lesson2: [
        ['State "What is 12 * 12?".\nState 12 * 12.', 'State "What is 12 * 12?".\nState 12*12.'],
    ],
    lesson3: [
        ['Define answer as 13 * 13.\nState "The answer is {answer}.".', 'Define the number answer as 13 * 13.\nState "The answer is {the answer}.".'],
        [
            'Define answer as 7 * 7.\nState "The answer is {answer}.".',
            'Define answer as 7 * 7.\nState "The answer is { answer }.".',
            'Define the number answer as 7 * 7.\nState "The answer is {the answer}.".',
            'Define answer as 7*7.\nState "the answer is {answer}".',
        ],
    ],
    lesson4: [
        ['Define count as 3.\nState count.\nThe count becomes count - 1.\nState count.\nThe count becomes count - 1.\nState count.\nState "Go!".'],
        [
            'Define hops as 0.\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".',
            'Define the number hop as 0.\nThe hop becomes hop + 1.\nState "Hop {hop}!".\nThe hop becomes 1 + hop.\nState "Hop {hop}!".\nThe hop becomes hop + 1.\nState "Hop {hop}!".',
        ],
    ],
    lesson5: [
        ['Define hops as 2.\nState "Hop {hops}!".\nIf hops is 3, state "Rest!".\nOtherwise, state "Keep going!".'],
        [
            'Define hops as 5.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".',
            'Define hops as 5.\nIf hops is greater than 3:\n    State "Rest!".\nDone.\nOtherwise:\n    State "Keep going!".\nDone.',
            'Define hops as 5.\nIf hops is 4 or more, state "Rest!".\nOtherwise, state "Keep going!".',
            'Define hops as 5.\nIf hops is less than 4, state "Keep going!".\nOtherwise, state "Rest!".',
            'Define hops as 5.\nIf hops is 3 or less, state "Keep going!".\nOtherwise, state "Rest!".',
        ],
        ['Define hops as 2.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".', 'Define the number hops as 2.\nIf the hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".', 'Define hops as 2.\nState "Rest!" when hops is greater than 3, otherwise "Keep going!".', 'define hops as 2.\nif hops is greater than 3, state "Rest!".\notherwise, state "Keep going!".',
            'Define hops as 2.\nIf hops > 3, state "Rest!".\nOtherwise, state "Keep going!".', 'Define hops as 2.\nIf hops is 4 or more, state "Rest!".\nOtherwise, state "Keep going!".', 'Define hops as 2.\nIf hops is less than 4, state "Keep going!".\nOtherwise, state "Rest!".', 'Define hops as 2.\nIf hops is 3 or less, state "Keep going!".\nOtherwise, state "Rest!".'],
    ],
    lesson6: [
        ['Define hops as 0.\nWhile hops is less than 10, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.'],
        [
            'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nDone.',
            'Define hops as 0.\nRepeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nuntil hops is 6.',
            'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3:\n        State "Halfway!".\n    Done.\nDone.',
        ],
    ],
    lesson7: [
        ['Define friends as a series with ("Grace", "Hopper", "friend", "Lettuce").\nFor each name in friends, repeat:\n    State "Hello, {name}!".\nDone.'],
        [
            'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each count in hops, repeat:\n    The total becomes total + count.\nDone.\nState "I hopped {total} times!".',
            'Define hops as a series with (3, 5, 2).\nDefine total as 0.\nFor each day in hops, repeat:\n    The total becomes total + day.\nDone.\nState "I hopped {total} times!".',
        ],
    ],
    lesson8: [
        ['Bind number to add-up, given (the series of numbers days):\n    Define total as 0.\n    For each count in days, repeat:\n        The total becomes total + count.\n    Done.\n    Return total.\nDone.\nState cast add-up on (a series with (3, 5, 2)).\nState cast add-up on (a series with (4, 1, 6)).\nState cast add-up on (a series with (0, 0, 0)).'],
        [
            'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
            'Bind text to cheer, given (the number hops):\n    If hops > 3:\n        Return "Rest!".\n    Done.\n    Return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
            'Bind text to the function cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
            'Bind text to function cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
        ],
    ],
    lesson9: [
        ['Bind voidable text to cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Return void.\nDone.\nState cast cheer on (5).\nState cast cheer on (2) but void is "Keep going!".'],
        [
            'Bind void to hop, given (the number times):\n    Define hops as 0.\n    While hops is less than times, repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).',
            'Bind void to hop, given (the number times):\n    Define hops as 0.\n    Repeat:\n        The hops becomes hops + 1.\n        State "Hop {hops}!".\n    until hops is times.\nDone.\nCast hop on (3).\nCast hop on (2).',
            'Bind void to hop, given (the number times):\n    If times is greater than 1, cast hop on (times - 1).\n    State "Hop {times}!".\nDone.\nCast hop on (3).\nCast hop on (2).',
            // As the user wrote it.
            'Bind void to hop, given (the number totalhops):\n    For each numberofhops in range 1 to totalhops, repeat:\n        State "Hop {numberofhops}!".\n    Done.\nDone.\n\nCast hop on (3).\nCast hop on (2).',
            'Bind void to the function hop, given (the number times):\n    If times is greater than 1, cast hop on (times - 1).\n    State "Hop {times}!".\nDone.\nCast hop on (3).\nCast hop on (2).',
            'Bind void to function hop, given (the number times):\n    If times is greater than 1, cast hop on (times - 1).\n    State "Hop {times}!".\nDone.\nCast hop on (3).\nCast hop on (2).',
        ],
    ],
    objects: [
        [
            'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
            'Define object carrot with (the number size, the text taste).\nDefine the carrot lunch as a new carrot { the taste "crunchy", the size 9 }.\nDefine the carrot dinner as a new carrot { the taste "soft", the size 4 }.\nState "Lunch is {the lunch\'s size} long, and {the lunch\'s taste}.".\nState "Dinner is {the dinner\'s size} long, and {the dinner\'s taste}.".',
            'define object carrot with (the number size, the text taste).\ndefine lunch as a new carrot { the size 9, the taste "crunchy" }.\ndefine dinner as a new carrot { the size 4, the taste "soft" }.\nstate "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nstate "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
        ],
    ],
    records: [
        [
            'Define plan as a record with (the row 3, the hops 10).\nDefine mine as the plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
            'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
            'Define plan as a record with (the hops 10, the row 3).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
            'Define plan as record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
        ],
    ],
    text: [
        [
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces joined to the second of pieces.',
            'Define sign as "Do not feed the rabbits.".\nDefine words as sign split by " ".\nDefine line as "".\nFor each word in words, repeat:\n    If word is not "not", the line becomes line joined to word joined to " ".\nDone.\nState line.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState first of pieces joined to second of pieces.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces joined to the last of pieces.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by " not".\nState the first of pieces joined to the second of pieces.',
            'Define the text sign as "Do not feed the rabbits.".\nDefine halves as the sign split by "not ".\nState the first of halves joined to the second of halves.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nThe sign becomes the first of pieces joined to the second of pieces.\nState sign.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nDefine left as the first of pieces.\nDefine right as the second of pieces.\nState left joined to right.',
        ],
    ],
    maps: [
        [
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nDefine gate as "by the gate".\nIn garden, the entry for "peas" becomes gate.\nFor each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nDefine left as supper.\nFor each snack in left, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State the entry for the snack in the garden but void is "nowhere".\nDone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    State (the entry for snack in garden) but void is "nowhere".\nDone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    Define place as the entry for snack in garden.\n    If place is void, state "nowhere".\n    Otherwise, state place.\nDone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    Define place as the entry for snack in garden but void is "nowhere".\n    State place.\nDone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, the entry for "peas" becomes "by the gate".\nFor each snack in supper, repeat:\n    If garden has a key for snack, state the entry for snack in garden.\n    Otherwise, state "nowhere".\nDone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nin garden, the entry for "peas" becomes "by the gate".\nfor each snack in supper, repeat:\n    state the entry for snack in garden but void is "nowhere".\ndone.',
            'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\nIn garden, entry for "peas" becomes "by the gate".\nFor each thing in supper, repeat:\n    State the entry for thing in garden but void is "nowhere".\nDone.',
        ],
    ],
    methods: [
        [
            'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
            'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        The one\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
            'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast bite on (lunch).\nCast bite on (lunch).\nState "It is {lunch\'s size} long.".',
            'Define object carrot with (the number size, the text taste):\n    Bind void to bite:\n        Decrement one\'s size by 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
            'Define object carrot with (the number size, the text taste).\nBind void to the function bite unto carrot:\n    One\'s size becomes one\'s size - 1.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
            'Define object carrot with (the number size, the text taste).\nBind void to function bite unto carrot:\n    One\'s size becomes one\'s size - 1.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
            'Define object carrot with (the number size, the text taste):\n    Bind void to function bite:\n        One\'s size becomes one\'s size - 1.\n    Done.\nDone.\nDefine lunch as a new carrot { the size 9, the taste "crunchy" }.\nCast lunch\'s bite.\nCast lunch\'s bite.\nState "It is {lunch\'s size} long.".',
        ],
    ],
    failure: [
        [
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        Define minutes as cast dig on (spot).\n        State "{spot}: {minutes} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of a failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of a failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nBind text to try-spot, given (the text spot):\n    Try to:\n        Return "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        Return "{spot}: {the message of the failure}".\n    Done.\nDone.\nFor each spot in spots, repeat:\n    State cast try-spot on (spot).\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        Define minutes as cast dig on (spot).\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n        Skip.\n    Done.\n    State "{spot}: {minutes} minutes".\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each place in spots, repeat:\n    Try to:\n        State "{place}: {cast dig on (place)} minutes".\n    Done.\n    In case of failure:\n        State "{place}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each n in range 1 to 4, repeat:\n    Define spot as item n of spots.\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{the spot}: {cast dig on (the spot)} minutes".\n    Done.\n    In case of failure:\n        State "{the spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State spot joined to ": " joined to cast dig on (spot) converted to text joined to " minutes".\n    Done.\n    In case of failure:\n        State spot joined to ": " joined to the message of the failure.\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        Define reason as the message of the failure.\n        State "{spot}: {reason}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot} - {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot} - {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nDefine n as 1.\nWhile n is less than 5, repeat:\n    Define spot as item n of spots.\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\n    The n becomes n + 1.\nDone.',
            'Bind number or failure to dig, given (the text spot):\nIf spot is "by the wall", return a failure "too many stones".\nIf spot is "by the oak", return a failure "too many roots".\nIf spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series with\n    ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series of text with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of the failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In the case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on spot} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.',
            'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\n    In case of exception:\n        State "x".\n    Done.\nDone.',
        ],
    ],
    books: [
        [
            'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\n    Done.\nDone.',
            'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State cast math\'s ceiling on (pile / 4).\n    Done.\nDone.',
            'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        Define trips as math\'s ceiling of (pile / 4).\n        State trips.\n    Done.\nDone.',
            'Pull a book on math.\n    Define piles as a series with (10, 7, 13).\n    For each pile in piles, repeat:\n        State math\'s ceiling of (pile / 4).\n    Done.\nDone.',
            'Define piles as a series with (10, 7, 13).\nFor each pile in piles, repeat:\n    Pull a book on math.\n        State math\'s ceiling of (pile / 4).\n    Done.\nDone.',
            'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each in piles, repeat:\n        State math\'s ceiling of (it / 4).\n    Done.\nDone.',
            'Define piles as a series with (10, 7, 13).\nDefine load as 4.\nPull a book on math.\n    For each pile in piles, repeat:\n        Define trips as pile / load.\n        State math\'s ceiling of trips.\n    Done.\nDone.',
            'Define piles as a series with (10, 7, 13).\nBind number to trips, given (the number pile):\n    Pull a book on math.\n        Return math\'s ceiling of (pile / 4).\n    Done.\nDone.\nFor each pile in piles, repeat:\n    State cast trips on (pile).\nDone.',
            'Define piles as a series with (10, 7, 13).\nPull a book on math.\n    For each n in range 1 to 3, repeat:\n        State math\'s ceiling of (item n of piles / 4).\n    Done.\nDone.',
            'Define piles as a series with (10, 7, 13).\nPull a book on math as sums.\n    For each pile in piles, repeat:\n        State sums\'s ceiling of (pile / 4).\n    Done.\nDone.',
            'Define piles as a series with (10, 7, 13).\nPull a book on math.\nFor each pile in piles, repeat:\n    State math\'s ceiling of (pile / 4).\nDone.\nDone.',
            'Define the series of number piles as a series of numbers with (10, 7, 13).\nPull a book on math.\n    For each pile in piles, repeat:\n        State "{math\'s ceiling of (pile / 4)}".\n    Done.\nDone.',
        ],
    ],
    modules: [
        [
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Define h as cast hopper\'s tug on (turn).\n            Define sum as h.\n            The sum becomes sum + cast grace\'s tug on (turn).\n            Define told as "{sum}".\n            State told.\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        Define sums as a series of numbers.\n        For each turn in turns, repeat:\n            Insert cast hopper\'s tug on (turn) + cast grace\'s tug on (turn) into sums.\n        Done.\n        For each sum in sums, repeat:\n            State sum.\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Define the number ours as cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n            State ours.\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nBind number to add-up, given (the number a-one, the number b-one), a-one + b-one.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast add-up on (cast hopper\'s tug on (turn), cast grace\'s tug on (turn)).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nBind number to together, given (the number t):\n    Pull hopper.\n        Pull grace.\n            Return cast hopper\'s tug on (t) + cast grace\'s tug on (t).\n        Done.\n    Done.\nDone.\nFor each turn in turns, repeat:\n    State cast together on (turn).\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        Define sums as a map from number to number.\n        For each turn in turns, repeat:\n            In sums, the entry for turn becomes cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n            State (the entry for turn in sums) but void is 0.\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State (cast hopper\'s tug on (turn)) + (cast grace\'s tug on (turn)).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with () and module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Define his as cast hopper\'s tug on (turn).\n            Define hers as cast grace\'s tug on (turn).\n            State his + hers.\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull grace.\n    Pull hopper.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn), turn * 2.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each in turns, repeat:\n            State cast hopper\'s tug on (it) + cast grace\'s tug on (it).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nFor each turn in turns, repeat:\n    Pull hopper.\n        Pull grace.\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    For each turn in turns, repeat:\n        Pull grace.\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn + turn.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper as his.\n    Pull grace as hers.\n        For each turn in turns, repeat:\n            State cast his\'s tug on (turn) + cast hers\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State "{cast hopper\'s tug on (turn) + cast grace\'s tug on (turn)}".\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each n in range 1 to 5, repeat:\n            State cast hopper\'s tug on (item n of turns) + cast grace\'s tug on (item n of turns).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in range 1 to 5, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        Define turn as 1.\n        While turn is less than 6, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n            Increment turn by 1.\n        Done.\n    Done.\nDone.',
            'Define object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nDefine object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\nBind number to tug, given (the number turn):\nReturn 10 - turn.\nDone.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\nBind number to tug, given (the number turn):\nReturn turn * 2.\nDone.\nDone.\nPull hopper.\nPull grace.\nFor each turn in turns, repeat:\nState cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\nDone.\nDone.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull a hopper.\n    Pull a grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast tug on (hopper, turn) + cast tug on (grace, turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        Bind number to together, given (the number turn), cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        For each turn in turns, repeat:\n            State cast together on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        Define sum as 0.\n        For each turn in turns, repeat:\n            The sum becomes cast hopper\'s tug on (turn).\n            The sum becomes sum + cast grace\'s tug on (turn).\n            State sum.\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to the function tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number n):\n        Return n * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with a module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.',
            'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug of (turn) + cast grace\'s tug of (turn).\n        Done.\n    Done.\nDone.',
        ],
    ],
    unions: [
        [
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.',
            'Define answers as a series of (number or text) with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a text, state answer.\n    Otherwise, state "{answer * 2} hops".\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is not a number, state answer.\n    Otherwise, state "{answer * 2} hops".\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number:\n        State "{answer * 2} hops".\n    Done.\n    Otherwise:\n        State answer.\n    Done.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    If answer is a text, state answer.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise if answer is a text, state answer.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number:\n        Define hops as answer * 2.\n        State "{hops} hops".\n    Done.\n    Otherwise, state answer.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state "{answer + answer} hops".\n    Otherwise, state answer.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, state (answer * 2) converted to text joined to " hops".\n    Otherwise, state answer.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    Judge answer, where it is:\n        A number, state "{it * 2} hops".\n        A text, state it.\n    Done.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each x in the answers, repeat:\n    if x is a Number, state "{2 * x} hops!".\n    otherwise, state x.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nBind text to there-and-back, given (the (number or text) answer):\n    If answer is a number, return "{answer * 2} hops".\n    Return answer.\nDone.\nFor each answer in answers, state cast there-and-back on (answer).',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number, the answer becomes "{answer * 2} hops".\n    State answer.\nDone.',
            'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\nFor each answer in answers, repeat:\n    If answer is a number:\n        The answer becomes answer * 2.\n        State "{answer} hops".\n    Done.\n    Otherwise, state answer.\nDone.',
        ],
    ],
    files: [
        [
            'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
            'Try to:\n    Append "morning\\n" to the file "mornings.txt".\nDone.\nIn case of failure:\n    State "Oh no!".\nDone.\nDefine mornings as read all lines from the file "mornings.txt" but on failure a series of text.\nState "Day {the number of mornings}.".\nIf the number of mornings is 3, state "They\'re ripe!".',
            'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define days as the number of read all lines from the file "mornings.txt".\n    State "Day {days}.".\n    If days is 3:\n        State "They\'re ripe!".\n    Done.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
            'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    Define days as the number of mornings.\n    State "Day {days}.".\n    State "They\'re ripe!" when days is 3, otherwise "They\'re not ripe yet.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
            'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    If the number of mornings is 1, state "Day 1.".\n    If the number of mornings is 2, state "Day 2.".\n    If the number of mornings is 3:\n        State "Day 3.".\n        State "They\'re ripe!".\n    Done.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
            'Try to:\n    Define mornings as read all lines from the file "mornings.txt".\n    Define days as the number of mornings + 1.\n    State "Day {days}.".\n    If days is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State "Day 1.".\nDone.\nTry to:\n    Append "morning\\n" to the file "mornings.txt".\nDone.\nIn case of failure:\n    State "Oh no!".\nDone.',
            'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\n    Otherwise, state "{3 - the number of mornings} more to go.".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
            'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is greater than 2, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
            'Define days as 0.\nTry to:\n    Define saved as read all from the file "days.txt".\n    The days becomes saved converted to number but void is 0.\nDone.\nIn case of failure:\n    The days becomes 0.\nDone.\nThe days becomes days + 1.\nTry to:\n    Write (days converted to text) to the file "days.txt".\nDone.\nIn case of failure:\n    State "Oh no!".\nDone.\nState "Day {days}.".\nIf days is 3, state "They\'re ripe!".',
            'Try to:\n    If the path "m.txt" exists, append "x\\n" to the file "m.txt".\n    Otherwise, write "x\\n" to the file "m.txt".\n    Define mornings as read all lines from the file "m.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
            'Try to:\n    Append "\\nmorning" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    Define days as the number of mornings - 1.\n    State "Day {days}.".\n    If days is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
            'Try to:\n    Append "x" to the file "m.txt".\n    Define marks as read all from the file "m.txt".\n    State "Day {the length of marks}.".\n    If the length of marks is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.',
        ],
    ],
    rabbits: [
        ['Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState basket.',
         'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean":\n            Insert "bean" into basket.\n        Done.\n    Done.\nDone.\nState "{basket}".',
         'Define beans as a series of text.\nPull a rabbit as anna.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into beans.\n    Done.\nDone.\nState beans.',
         'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is not "pod" and thing is not "stalk", insert thing into basket.\n    Done.\nDone.\nState basket.',
         'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    Define place as 1.\n    While place is less than 6, repeat:\n        If (item place of pile) is "bean", insert "bean" into basket.\n        The place becomes place + 1.\n    Done.\nDone.\nState basket.',
         'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nFor each thing in basket, state thing.',
         'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n    For each thing in pile, repeat:\n        If thing is "bean", insert thing into basket.\n    Done.\nDone.\nState "We have {basket}!".'],
    ],
    tasks: [
        ['Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
         'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    If the awaited result of left is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
         'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    If (the awaited result of left) is greater than (the awaited result of right), state "Left!".\n    Otherwise, state "Right!".\nDone.',
         'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    Define other as the awaited result of right.\n    If other is greater than found:\n        State "The right one!".\n    Done.\n    Otherwise:\n        State "The left one!".\n    Done.\nDone.',
         'Pull a rabbit.\n    Have rabbit start a task as left, return 5.\n    Have rabbit start a task as right, return 7.\n    Define found as the awaited result of left.\n    Define other as the awaited result of right.\n    State "Right!" when found is less than other, otherwise "Left!".\nDone.',
         'Pull a rabbit.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.',
         'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    Define other as the awaited result of right.\n    If other - found is greater than 0, state "Go right!".\n    If found - other is greater than 0, state "Go left!".\nDone.',
         'Define best as "Left!".\nPull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, the best becomes "Right!".\nDone.\nState best.',
         'Pull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return 1 + 4 + 2.\n    Done.\n    Have rabbit start a task as best:\n        Define found as the awaited result of left.\n        If found is less than the awaited result of right, return "Right!".\n        Return "Left!".\n    Done.\n    State the awaited result of best.\nDone.',
         'Bind number to count, given (the series of number bush):\n    Define berries as 0.\n    For each branch in bush, repeat:\n        The berries becomes berries + branch.\n    Done.\n    Return berries.\nDone.\nPull a rabbit.\n    Have rabbit start a task as left:\n        Return 2 + 0 + 3.\n    Done.\n    Have rabbit start a task as right:\n        Return cast count on (a series with (1, 4, 2)).\n    Done.\n    Define found as the awaited result of left.\n    If found is less than the awaited result of right, state "Right!".\n    Otherwise, state "Left!".\nDone.'],
    ],
    input: [
        ['State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
         'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is 6 or less, state "{6 - wanted} left for the rabbits!".\nOtherwise, state "There are only 6!".',
         'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "0".\nDefine wanted as answer converted to number but void is 0.\nDefine left as 6 - wanted.\nIf left is less than 0:\n    State "There are only six!".\nDone.\nOtherwise:\n    State "{left} left.".\nDone.',
         'State "How many lettuces would you like?".\nDefine wanted as read a line from the input converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
         'State "How many lettuces would you like?".\nDefine answer as read a line from the input.\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
         'State "How many lettuces would you like?".\nDefine wanted as (read a line from the input but void is "") converted to number but void is 0.\nIf wanted is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left for the rabbits!".',
         'State "How many lettuces would you like?".\nDefine answer as read a line from the input but void is "none".\nDefine wanted as answer converted to number but void is 0.\nIf wanted is greater than 6, state "You want {wanted}, and there are only 6!".\nOtherwise, state "You want {wanted}, so {6 - wanted} left for the rabbits!".'],
    ],
};

const backticked = text => [...text.matchAll(/`([^`]+)`/g)].map(m => m[1]);

test('a garden lesson is a place on the map, and none is a lesson of the way here', () => {
    const garden = Object.values(lessons).filter(lesson => lesson?.steps && lesson.number === undefined);
    assert.ok(garden.length > 0, 'no garden lessons were found');
    for (const lesson of garden) {
        const place = lessons.PLACES.find(p => p.id === lesson.place);
        assert.ok(place, `${lesson.title}: no place on the map is called "${lesson.place}"`);
        assert.equal(place.lesson, undefined, `${lesson.title} is at a place of the way here`);
        assert.equal(lesson.steps.at(-1).kind, 'map', `${lesson.title} does not end at the map`);
    }
});

test('the choices: "Will it run?" is not always Refused', () => {
    const asked = Object.values(lessons).flatMap(lesson => lesson?.steps ?? []).filter(step => step.asks === 'runs');
    for (const answer of ['Runs', 'Refused'])
        assert.ok(asked.some(step => step.options[step.correct] === answer), `no "Will it run?" has the answer ${answer}`);
});

test('the number a question turns on, or none where it cannot be read', () => {
    const { cutoffOf } = lessons;
    for (const question of ['is greater than 3', '> 3', 'is 4 or more', '>= 4', 'is less than 4', 'is not greater than 3', 'is 3 or less'])
        assert.equal(cutoffOf(`If the hops ${question}, state "Rest!".`), 4, question);
    assert.equal(cutoffOf('State "Rest!" when hops is greater than 4, otherwise "Keep going!".'), 5);
    for (const question of ['hops is 5', '3 is less than hops', 'cast tired on (hops)'])
        assert.equal(cutoffOf(`If ${question}, state "Rest!".`), undefined, question);
});

test('a typed guess: the whole line, or its one number alone', () => {
    const { guessIsRight } = lessons;
    for (const guess of ['50', 'The answer is 50.', 'the answer is 50'])
        assert.ok(guessIsRight(guess, 'The answer is 50.'), `${guess} should be right`);
    for (const guess of ['49', 'The answer is 49.', '', '5'])
        assert.ok(!guessIsRight(guess, 'The answer is 50.'), `${guess} should be wrong`);
    assert.ok(guessIsRight('156', '156'));
    // Two numbers in the line: neither alone is the answer.
    assert.ok(!guessIsRight('12', 'What is 12 * 12?'));
});

// The slips any exercise can meet, said where the exercise has no reaction of its own. Their
// samples are the programs the messages were measured with (judge.ts, "The common slips").
const COMMON_SAMPLES = {
    'no comma before repeat, anywhere': 'Define hops as 0.\nWhile hops is less than 3 repeat:\n    The hops becomes hops + 1.\nDone.',
    'no colon after repeat': 'Define hops as 0.\nWhile hops is less than 3, repeat.\n    The hops becomes hops + 1.\nDone.',
    'equals for is': 'Define hops as 3.\nIf hops equals 3, state "Halfway!".',
    'no comma after a question': 'Define hops as 3.\nIf hops is 3 state "Rest!".',
    'two slashes to divide': 'State 10 // 4.\nState 2.',
    'a comma missing between two things': 'State a series with (0 0 0).',
    'the period inside the brackets': 'Define friends as a series with ("Grace", "Lettuce".)',
    'For each with no in': 'Define friends as a series with ("Grace", "Hopper").\nFor each name friends, repeat:\n    State name.\nDone.',
    'In case of failure spelled another way': 'Bind number or failure to dig:\n    Return a failure "stones".\nDone.\nTry to:\n    State cast dig.\nDone.\nIn case of failue:\n    State "No.".\nDone.',
    'a rabbit by another name': 'Pull a rabbt.\n    State "Hi!".\nDone.',
    'greater or less spelled another way': 'Define hops as 5.\nIf hops is greatr than 3, state "Rest!".',
    'a question about words without quote marks': 'Define spot as "by the wall".\nIf spot is under the hedge, state "Dig!".',
    'no parentheses at all': 'Define hops as a series with 3, 5, 2.',
    'something wrong inside the brackets': 'State a series with (a seris with (3, 5)).',
    'the word that says what to do missing': 'Define basket as a series of text.\n"bean" into basket.',
    'a question with no If': 'Define hops as 3.\nhops is 3, state "Rest!".',
    'no object after Define': 'Define objet carrot with (the number size).',
    'a variable with no name': 'Define as 7 * 7.',
    'a loop with no name': 'Define friends as a series with ("Grace", "Hopper").\nFor each in friends, repeat:\n    State "Hello, {name}!".\nDone.',
    'a text with no value': 'Define the text fixed.\nState fixed.',
    'a variable with no value': 'Define total.\nState total.',
    'a kind where only the name goes': 'Define total as 3.\nState the number total.',
    'another kind than it has': 'Define total as 3.\nThe text total becomes 4.',
    'a range written another way': 'For each hop in range(1, 7), repeat:\n    State hop.\nDone.',
    'given left out': 'Bind void to hop, (the number total):\n    State total.\nDone.\nCast hop on (3).',
    'names joined with a dot': 'Define friends as a series with ("Grace", "Hopper").\nfriends.append("Lettuce").',
    'a period straight after State': 'State. "Hello, Hopper!"',
    'not equal to, in signs': 'Define hops as 5.\nIf hops != 3, state "Rest!".',
    'question marks for but void is': 'Define friends as a map with ("a" : "b").\nState the entry for "c" in friends ?? "nobody".',
    'another mark for a note': '# my program\nState 1.',
    'a power': 'State 12 ** 2.',
    'another word for Stop or Skip': 'For each hop in a series with (1, 2), repeat:\n    break.\nDone.',
    'another word for Bind': 'def cheer(hops):\n    return "Rest!"',
    'another word for void, anywhere': 'Define hops as 2.\nIf hops is null, state "Rest!".',
    'a function nobody bound': 'Bind number to add-up, given (the number a1):\n    Return a1.\nDone.\nState cast addup on (3).',
    'is for becomes, anywhere': 'Define hops as 2.\nThe hops is 4.',
    'is for as': 'Define hops is 3.',
    'changed, and not kept': 'Define hops as 0.\nThe hops += 1.',
    'a function run without cast': 'Bind number to double, given (the number a1):\n    Return a1 * 2.\nDone.\nState double(3).',
    'a word Cufet has taken': 'Define item as 3.',
    'a series in square brackets': 'Define basket as [].\nState basket.',
    'Append to a series': 'Define friends as a series with ("Grace", "Hopper").\nAppend "Lettuce" to friends.',
    'another word for State': 'Define hops as 3.\nIf hops is 3, say "Halfway!".',
    'another word for Define': 'Set hops to 5.\nState hops.',
    'another word for cast': 'Bind void to hop, given (the number times):\n    State times.\nDone.\nCall hop on (3).',
    'a block with nothing in it': 'Define hops as a series with (3, 5, 2).\nFor each day in hops, repeat:\nDone.\nState "Rest!".',
    'a loop with no repeat': 'Define hops as a series with (3, 5, 2).\nFor each day in hops:\n    State day.\nDone.',
    'another word for each': 'Define hops as a series with (3, 5, 2).\nFor every day in hops, repeat:\n    State day.\nDone.',
    'curly quote marks': 'State “Hello!”.',
    'single quote marks': 'State \'Hello!\'.',
    'another mark for the period': 'State "Hello!"!',
    'words with nothing to do': '"Hello!".',
    'a number in words': 'Define hops as zero.\nState hops.',
    'a side without its Done': 'Define hops as 5.\nIf hops is 5:\n    State "Rest!".\nOtherwise:\n    State "Go!".\nDone.',
    'a space in a name': 'Define my hops as 2.\nState 2.',
    'the same variable twice': 'Define hops as 2.\nDefine hops as 3.',
    'more than': 'Define hops as 5.\nIf hops is more than 3, state "Rest!".',
    'a question with no is': 'Define hops as 5.\nIf hops greater than 3, state "Rest!".',
    'another way to compare': 'Define hops as 0.\nWhile hops is at most 9, repeat:\n    The hops becomes hops + 1.\nDone.',
    'an equals sign for is': 'Define hops as 3.\nIf hops == 3, state "Halfway!".',
    'a variable made with an equals sign': 'hops = 3\nState hops.',
    'a variable nobody defined': 'State hops.',
    'no period on the last line': 'State "Hi"',
    'no period at the end of a line': 'Define hops as 2\nThe hops becomes 3.',
    'no colon at the end of a line': 'Define hops as 0.\nWhile hops is less than 3, repeat\n    The hops becomes hops + 1.\nDone.',
    'a closing quote mark missing': 'State "Hi.\nState "Ho".',
    'a bracket missing': 'Define hops as a series with (3, 5, 2.',
    'a Done with nothing to close': 'State "Hi".\nDone.',
    'an Otherwise with no If above it': 'Define hops as 2.\nIf hops is 3, state "Rest!".\nState hops.\nOtherwise, state "Go!".',
    'a Return outside its function': 'Bind number to twice, given (the number hops):\n    Define total as hops * 2.\nDone.\nReturn total.',
    'more on a line than Cufet expected': 'State 2 3.',
    "another language's first word": 'Define hops as 2.\nIf hops is 2, state "a".\nElse, state "b".',
    'a misspelled first word': 'Defne x as 1.\nState x.',
    'a name with a capital': 'Define hops as 2.\nHops becomes 3.',
    'a capital in a hole': 'Define answer as 7 * 7.\nState "The answer is {Answer}.".',
    'words without quote marks': 'State Keep going!.',
    'a block without its Done': 'If 2 is 2:\n    State "a".',
};

test('the common slips: each is what its sample gets, where an exercise has nothing of its own', () => {
    const bare = { done: () => false, reactions: [] };
    assert.equal(lessons.COMMON_SLIPS.length, Object.keys(COMMON_SAMPLES).length, 'a common slip without a sample');
    for (const slip of lessons.COMMON_SLIPS) {
        assert.ok(slip.case in COMMON_SAMPLES, `no sample for the common slip "${slip.case}"`);
        const tried = attempt(COMMON_SAMPLES[slip.case]);
        const got = lessons.respond(bare, tried);
        assert.equal(got.reaction?.case, slip.case,
            `"${slip.case}": its sample got ${got.reaction ? `"${got.reaction.case}"` : 'no reaction'}
  it ${tried.outcome} with: ${tried.output.trim()}`);
    }
});

// Lesson 9 used to answer nearly every refusal here with where `but void is` goes.
test('the common slips: a mark left out is what the rabbits talk about, whatever the exercise is for', () => {
    const cheer = lessons.lesson9.steps.find(s => s.kind === 'exercise'), start = lessons.lesson9.steps.filter(s => s.kind === 'write').find(s => /Return void/.test(s.code)).code;
    const right = start.replace(/on \(2\)\.$/, 'on (2) but void is "Keep going!".');
    assert.ok(lessons.respond(cheer, attempt(right)).done, right);
    for (const [code, wanted] of [
        [right.replace('going!"', 'going!'), 'a closing quote mark missing'],
        [right.replace('on (2)', 'on (2'), 'a bracket missing'],
        [right.replace('hops):', 'hops)'), 'no colon at the end of a line'],
    ]) assert.equal(lessons.respond(cheer, attempt(code)).reaction?.case, wanted, code);
    // Lesson 2: the whole output in one text, over two lines, isn't Cufet doing the sum.
    const quiz = lessons.lesson2.steps.find(s => s.kind === 'exercise');
    assert.equal(lessons.respond(quiz, attempt('State "What is 12 * 12?\n144".')).reaction?.case, 'worked it out by hand');
    // Nor is a bracket missing just because Cufet wanted one there.
    const bare = { done: () => false, reactions: [] };
    for (const code of ['State a series with (0 0 0).', 'Define answer as 2.\nState "{answer.}".', 'State a series with ("a", "b".)', 'For each hop in range(1, 7), repeat:\n    State hop.\nDone.'])
        assert.notEqual(lessons.respond(bare, attempt(code)).reaction?.case, 'a bracket missing', code);
    assert.equal(lessons.respond(bare, attempt('State a series with (1, 2.')).reaction?.case, 'a bracket missing');
    const tasks = lessons.tasks.steps.find(s => s.kind === 'exercise');
    assert.equal(lessons.respond(tasks, attempt(tasks.hints.at(-1)[0].answer.replace('as right:', 'as right'))).reaction?.case, 'no colon at the end of a line');
});

// Played by the user: `given` was missing, and Hopper said there was no `range` in Cufet. There is one, and it was fine.
test('a program with a range in it gets the reply to its mistake', () => {
    const [cheer, hop] = ['lesson8', 'lesson9'].map(name => lessons[name].steps.filter(s => s.kind === 'exercise')[1]);
    const right = 'Bind void to hop, given (the number total):\n    For each n in range 1 to total, repeat:\n        State "Hop {n}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).';
    assert.ok(lessons.respond(hop, attempt(right)).done);
    for (const [wanted, was, now] of [
        ['given left out', ', given (', ', ('], ['given left out', ', given (', ' ('], ['given left out', ', given', ' given'],
        ['given left out', 'given', 'givn'], ['given left out', 'given', 'with'], ['given left out', ', given', ' on'],
        ['a bracket missing', 'given (', 'given '], ['nothing said about what it gives back', 'void to ', ''],
        ['a range written another way', 'range 1 to total', 'range(1, total)'], ['a range written another way', 'range 1 to total', 'range 1, total'],
        ['a range written another way', 'range 1 to total', 'range total'], ['a range written another way', 'range 1 to total', 'range from 1 to total'],
        ['a loop with no repeat', ', repeat:', ':'], ['no comma before repeat, anywhere', ', repeat', ' repeat'],
        ['no period at the end of a line', '!".', '!"'], ['a misspelled first word', 'State', 'Stat'],
    ]) assert.equal(lessons.respond(hop, attempt(right.replace(was, now))).reaction?.case, wanted, right.replace(was, now));
    const head = 'Bind text to cheer, given (the number hops):', rest = '\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).';
    for (const [now, wanted] of [[', (', 'no given'], [' (', 'no given'], [', givn (', 'no given'], [', with (', 'no given'], [' given (', 'given left out']])
        assert.equal(lessons.respond(cheer, attempt(head.replace(', given (', now) + rest)).reaction?.case, wanted, now);
});

// Played by the user: `The text fixed becomes …` was refused, and a type can be said there now. The lessons have to take it.
test('a type said in front of a name is right wherever Cufet takes it', () => {
    const exercise = (name, i) => lessons[name].steps.filter(s => s.kind === 'exercise')[i];
    for (const [name, i, code] of [
        ['lesson4', 0, 'Define the number hops as 0.\nThe number hops becomes hops + 1.\nState "Hop {hops}!".\nThe number hops becomes hops + 1.\nState "Hop {hops}!".\nThe number hops becomes hops + 1.\nState "Hop {hops}!".'],
        ['lesson6', 1, 'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The number hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nDone.'],
        ['lesson7', 0, 'Define friends as a series with ("Grace", "Hopper", "friend", "Lettuce").\nFor each text name in friends, repeat:\n    State "Hello, {name}!".\nDone.'],
        ['lesson7', 1, 'Define hops as a series with (3, 5, 2).\nDefine the number total as 0.\nFor each number count in hops, repeat:\n    The number total becomes total + count.\nDone.\nState "I hopped {total} times!".'],
        ['lesson9', 1, 'Bind void to hop, given (the number total):\n    For each number n in range 1 to total, repeat:\n        State "Hop {n}!".\n    Done.\nDone.\nCast hop on (3).\nCast hop on (2).'],
        ['text', 0, 'Define sign as "Do not feed the rabbits.".\nDefine the text fixed as "".\nFor each text half in sign split by "not ", repeat:\n    The text fixed becomes fixed joined to half.\nDone.\nState fixed.'],
        ['maps', 0, `${startOf(lessons.maps)}\nIn garden, the entry for "peas" becomes "by the gate".\nFor each text snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.`],
        ['books', 0, `${startOf(lessons.books)}\nPull a book on math.\n    For each number pile in piles, repeat:\n        State math's ceiling of (pile / 4).\n    Done.\nDone.`],
    ]) {
        const step = exercise(name, i), tried = attemptIn(step, code), got = lessons.respond(step, tried);
        assert.ok(got.done, `${name}: "${got.reaction?.case}", and Cufet said ${tried.output.trim()}\n${code}`);
    }
});

test('no reply blames something a right answer has in it', () => {
    // Cufet's message is the only thing that is wrong here, and it is one that no reply knows.
    const unknown = code => ({ code, outcome: 'refused', output: "That doesn't work: nobody knows why." });
    // Right as far as they go, with names that are other languages' words for what a lesson asks for.
    const others = ['Define cut as sign split by "not ".\nState the first of cut.', 'Define join as left joined to right.\nState join.', 'Define ceiling as 3.\nState ceiling.', 'Remove "not" from words.'];
    let checked = 0;
    for (const name of Object.keys(DONE)) lessons[name].steps.filter(s => s.kind === 'exercise' || s.kind === 'parsons').forEach((step, i) => {
        for (const code of [...DONE[name][i], ...(name === 'lesson9' ? [] : others)]) {
            const got = [...step.reactions, ...lessons.COMMON_SLIPS].find(r => r.when({ ...unknown(code), ...(step.overRuns ? { run: 1 } : {}) }));
            assert.equal(got?.case, undefined, `${name}: ${code}`);
            checked++;
        }
    });
    assert.ok(checked > 200, `only ${checked} right answers were checked`);
});

// Found by breaking right answers in one place at a time: each of these got the reply to another mistake.
test('a mistake gets the reply to that mistake', () => {
    const exercise = (name, i = 0) => lessons[name].steps.filter(s => s.kind === 'exercise')[i], bare = { done: () => false, reactions: [] };
    const broken = (name, i, was, now) => { const right = DONE[name][lessons[name].steps.filter(s => s.kind === 'exercise' || s.kind === 'parsons').indexOf(exercise(name, i))][0]; assert.ok(right.includes(was), `${name}: ${was}`); return [exercise(name, i), right.replace(was, now)]; };
    for (const [wanted, [step, code]] of [
        ['a quote mark missing', broken('lesson1', 0, '"Hello', 'Hello')],
        ['a typo in the hole', broken('lesson3', 1, 'Define answer', 'Define answr')],
        ['a number in words', broken('lesson3', 1, '7 * 7', 'seven * 7')],
        ['a variable with no name', broken('lesson3', 1, 'Define answer', 'Define')],
        ['a space in a name', broken('lesson4', 0, 'becomes', 'becoms')],
        ['hop one never said', broken('lesson4', 0, 'State "Hop {hops}!".\n', '')],
        ['a question with no If', broken('lesson5', 1, 'If hops', 'hops')],
        ['the wrong number of hops', broken('lesson5', 1, 'greater', 'less')],
        ['Lettuce without quote marks', broken('lesson7', 0, '"Lettuce"', 'Lettuce')],
        ['a closing quote mark missing', broken('lesson7', 0, '"Hopper"', '"Hopper')],
        ['a loop with no name', broken('lesson7', 0, 'For each name', 'For each')],
        ['cheer broken', broken('lesson9', 0, 'State cast', 'Stat cast')],
        ['filling in without the', broken('objects', 0, 'the size 9', 'te size 9')],
        ['a comma missing between two things', broken('objects', 0, 'the size 9,', 'the size 9')],
        ['a bracket missing', broken('objects', 0, '"crunchy" }', '"crunchy"')],
        ['a variable nobody defined', broken('methods', 0, 'Define lunch', 'Define lunh')],
        ['a comma missing between two things', broken('records', 0, 'the row 3,', 'the row 3')],
        ['a comma missing between two things', broken('maps', 0, '"in row three",', '"in row three"')],
        ['For each with no in', broken('maps', 0, 'For each snack in', 'For each snack')],
        ['is for as', broken('text', 0, 'pieces as sign', 'pieces sign')],
        ['In case of failure spelled another way', broken('failure', 0, 'In case of failure', 'In case of failue')],
        ['In case of failure spelled another way', broken('failure', 0, 'In case of failure', 'case of failure')],
        ['In case of failure spelled another way', broken('files', 0, 'In case of failure', 'In case of failue')],
        ['a rabbit by another name', broken('rabbits', 0, 'Pull a rabbit', 'Pull a rabbt')],
        ['a rabbit by another name', broken('tasks', 0, 'Pull a rabbit', 'Pull a rabbt')],
        ['a question with no is', [bare, 'Define hops as 3.\nIf hops 3, state "Rest!".']],
        ['more than', [bare, 'Define hops as 3.\nIf hops is 4 more, state "Rest!".']],
        ['no parentheses at all', [bare, 'State a series with 1, 2.']],
        ['something wrong inside the brackets', [bare, 'Define hops as 3.\nState a series with (1, hops 2).']],
    ]) assert.equal(lessons.respond(step, attemptIn(step, code)).reaction?.case, wanted, code);
    // A minus sign is no punctuation: ten hops back are not ten hops.
    for (const [name, i] of [['lesson7', 1], ['lesson8', 0]]) {
        const [step, code] = broken(name, i, 'total + count', 'total - count');
        assert.equal(lessons.respond(step, attempt(code)).done, false, code);
    }
});

test('the Field Guide: every example says what its entry claims, and every page exists', () => {
    assert.ok(lessons.ENTRIES.length > 0, 'the guide is empty');
    for (const entry of lessons.ENTRIES) {
        const tried = attempt(entry.example.code);
        assert.equal(tried.outcome, 'ran', `"${entry.name}": its example does not run: ${tried.output}`);
        assert.deepEqual(tried.output.split('\n').filter(line => line.trim() !== ''), entry.example.says, `"${entry.name}"`);
        if (entry.page)
            assert.ok(existsSync(join(playground, '..', 'docs', 'reference', `${entry.page}.md`)), `"${entry.name}": no reference page "${entry.page}"`);
    }
});

test('the Field Guide: each entry is found once, in the order it is numbered', () => {
    // The way here in order, then the garden: a garden lesson has no number, so it goes by how many
    // places it is from Void on the map, which is the soonest a player can reach it.
    const far = new Map([['lesson9', 0]]);
    for (let changed = true; changed;) {
        changed = false;
        for (const [a, b] of lessons.LINES)
            for (const [from, to] of [[a, b], [b, a]])
                if (far.has(from) && !far.has(to) && !to.startsWith('lesson')) { far.set(to, far.get(from) + 1); changed = true; }
    }
    const order = lesson => lesson.number ?? 100 + (far.get(lesson.place) ?? 99);
    const steps = Object.values(lessons).filter(lesson => lesson?.steps).sort((a, b) => order(a) - order(b) || a.title.localeCompare(b.title)).map(lesson => lesson.steps);
    assert.deepEqual(steps.flat().filter(step => step.kind === 'find').flatMap(step => step.entries), lessons.ENTRIES.map(entry => entry.id));
    // The page opens the editor early when an exercise comes straight after the bubbles that set it.
    for (const of of steps)
        of.forEach((step, i) => {
            if (step.kind === 'find')
                assert.ok(!(of[i - 1]?.kind === 'say' && ['exercise', 'parsons'].includes(of[i + 1]?.kind)), `${step.entries} comes between the bubbles that set an exercise and the exercise`);
        });
});

// Programs that print the goal of Maps and break ONE of its rules each, so no rule can go missing
// behind another. The samples above mostly break two at once.
test('maps: the right words are not enough', () => {
    const given = 'Define garden as a map with (\n    "clover" : "in row three",\n    "peas" : "behind the shed",\n    "beans" : "by the wall").\nDefine supper as a series with ("peas", "cake", "clover").\n';
    const moved = 'In garden, the entry for "peas" becomes "by the gate".\n';
    const loop = 'For each snack in supper, repeat:\n    State the entry for snack in garden but void is "nowhere".\nDone.';
    const step = lessons.maps.steps.find(s => s.kind === 'exercise');
    for (const [rule, code] of [
        ["Grace's map", given.replace(',\n    "beans" : "by the wall"', '') + moved + loop],
        ["Grace's supper", given.replace('"cake"', '"pie"') + moved + loop],
        ['moving the peas', given + 'garden becomes a map with ("clover" : "in row three", "peas" : "by the gate").\n' + loop],
        ['going through supper', given + moved + ['first', 'second', 'third'].map(which => `State the entry for the ${which} of supper in garden but void is "nowhere".`).join('\n')],
        ['letting the map say where', given + moved + 'For each snack in supper, repeat:\n    If snack is "peas", state "by the gate".\n    Otherwise, state the entry for snack in garden but void is "nowhere".\nDone.'],
        ['not knowing about the cake', given + moved + 'For each snack in supper, repeat:\n    If snack is "cake", state "nowhere".\n    Otherwise, state the entry for snack in garden.\nDone.'],
    ]) {
        const tried = attempt(code);
        assert.deepEqual(tried.output.split('\n').filter(line => line.trim() !== ''), step.goal, `${rule}: this must print the goal, or it proves nothing`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

// The same for Unions. The words are compared, not the text: a changed answer has to differ somewhere.
test('unions: the right words are not enough', () => {
    const given = 'Define answers as a series of (number or text)\n    with (5, "too far", 12, "after lunch").\n';
    const loop = 'For each answer in answers, repeat:\n    If answer is a number, state "{answer * 2} hops".\n    Otherwise, state answer.\nDone.';
    const step = lessons.unions.steps.find(s => s.kind === 'exercise');
    for (const [rule, code] of [
        ["Hopper's answers", given.replace('too far', 'Too far') + loop],
        ['a loop', given + ['first', 'second', 'third', 'fourth'].map(which => `Define ${which}-one as the ${which} of answers.\nIf ${which}-one is a number, state "{${which}-one * 2} hops".\nOtherwise, state ${which}-one.`).join('\n')],
        ['asking what kind', given + 'For each answer in answers, repeat:\n    If answer is 3 + 2, state "{(3 + 2) * 2} hops".\n    Otherwise if answer is 3 * 4, state "{3 * 4 * 2} hops".\n    Otherwise, state answer.\nDone.'],
        ['letting the program double', given + 'For each answer in answers, repeat:\n    If answer is a number:\n        If answer is 5, state "10 hops".\n        Otherwise, state "24 hops".\n    Done.\n    Otherwise, state answer.\nDone.'],
    ]) {
        const tried = attempt(code);
        assert.deepEqual(tried.output.toLowerCase().split('\n').filter(line => line.trim() !== ''), step.goal, `${rule}: this must print the goal, or it proves nothing`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

// The same for Books: each of these prints 3, 2, 4 and leaves one part of the task out.
test('books: the right numbers are not enough', () => {
    const given = 'Define piles as a series with (10, 7, 13).\n';
    const pulled = body => `Pull a book on math.\n${body}\nDone.`;
    const loop = body => `For each pile in piles, repeat:\n    ${body}\nDone.`;
    const step = lessons.books.steps.find(s => s.kind === 'exercise');
    for (const [rule, code] of [
        ['the piles as they are', 'Define piles as a series with (11, 7, 13).\n' + pulled(loop("State math's ceiling of (pile / 4)."))],
        ['a loop', given + pulled(['first', 'second', 'third'].map(which => `State math's ceiling of (the ${which} of piles / 4).`).join('\n'))],
        ['the ceiling', given + pulled(loop("State math's floor of (pile / 4 + 3 / 4)."))],
        ['a pile that came from the series', given + pulled("Define n as 0.\nDefine load as 4.\nRepeat:\n    Increment n by 1.\nUntil n is 1.\nState math's ceiling of (10 / load).\nState math's ceiling of (7 / load).\nState math's ceiling of (13 / load).")],
        ['a sum the player left to Cufet', given + pulled(loop("If pile is 10, state math's ceiling of (2.5).\n    If pile is 7, state math's ceiling of (1.75).\n    If pile is 13, state math's ceiling of (3.25)."))],
        ['letting the book answer', given + pulled(loop("Define asked as math's ceiling of (pile / 4).\n    If asked is 1 + 2, state 3.\n    Otherwise, state asked."))],
    ]) {
        const tried = attempt(code);
        assert.deepEqual(tried.output.split('\n').filter(line => line.trim() !== ''), step.goal, `${rule}: this must print the goal, or it proves nothing`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

// The same for Failure: each of these prints all four lines and leaves one part of the task out.
test('failure: the right words are not enough', () => {
    const step = lessons.failure.steps.find(s => s.kind === 'exercise');
    for (const [rule, code] of [
        ["Hopper's digging as it is", 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 10 + 10.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the message of the failure}".\n    Done.\nDone.'],
        ['a loop', 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nTry to:\n    State "{the first of spots}: {cast dig on (the first of spots)} minutes".\nDone.\nIn case of failure:\n    State "{the first of spots}: {the message of the failure}".\nDone.\nTry to:\n    State "{the second of spots}: {cast dig on (the second of spots)} minutes".\nDone.\nIn case of failure:\n    State "{the second of spots}: {the message of the failure}".\nDone.\nTry to:\n    State "{the third of spots}: {cast dig on (the third of spots)} minutes".\nDone.\nIn case of failure:\n    State "{the third of spots}: {the message of the failure}".\nDone.\nTry to:\n    State "{the fourth of spots}: {cast dig on (the fourth of spots)} minutes".\nDone.\nIn case of failure:\n    State "{the fourth of spots}: {the message of the failure}".\nDone.'],
        ['the reasons coming from the failure', 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        If the message of the failure is "too many stones", state "{spot}: too many stones".\n        Otherwise, state "{spot}: {the message of the failure}".\n    Done.\nDone.'],
    ]) {
        const tried = attempt(code);
        assert.deepEqual(tried.output.split('\n').filter(line => line.trim() !== ''), step.goal, `${rule}: this must print the goal, or it proves nothing`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

// The same for Modules: each of these prints 11 to 15 and leaves one part of the task out.
test('modules: the right numbers are not enough', () => {
    const step = lessons.modules.steps.find(s => s.kind === 'exercise');
    for (const [rule, code] of [
        ["Hopper's module as it is", 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 9 - turn + 1.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.'],
        ["Grace's own way of tugging", 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 3.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + cast grace\'s tug on (turn) - turn.\n        Done.\n    Done.\nDone.'],
        ["asking for Hopper's tug", 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State 10 - turn + cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.'],
        ["asking for Grace's tug", 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            State cast hopper\'s tug on (turn) + turn * 2.\n        Done.\n    Done.\nDone.'],
        ['a loop', 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        State cast hopper\'s tug on (1) + cast grace\'s tug on (1).\n        State cast hopper\'s tug on (2) + cast grace\'s tug on (2).\n        State cast hopper\'s tug on (3) + cast grace\'s tug on (3).\n        State cast hopper\'s tug on (4) + cast grace\'s tug on (4).\n        State cast hopper\'s tug on (5) + cast grace\'s tug on (5).\n    Done.\nDone.'],
        ['using what the tugs gave back', 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Define unused as cast hopper\'s tug on (turn) + cast grace\'s tug on (turn).\n            State turn + 10.\n        Done.\n    Done.\nDone.'],
        ["using Hopper's tug", 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Define h as cast hopper\'s tug on (turn).\n            State turn * 2 + 10 - turn + 0 * cast grace\'s tug on (turn).\n        Done.\n    Done.\nDone.'],
        ["using Grace's tug", 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nPull hopper.\n    Pull grace.\n        For each turn in turns, repeat:\n            Define g as cast grace\'s tug on (turn).\n            State turn * 2 + cast hopper\'s tug on (turn).\n        Done.\n    Done.\nDone.'],
        ['pulling them', 'Define object hopper with module:\n    Bind number to tug, given (the number turn):\n        Return 10 - turn.\n    Done.\nDone.\nDefine turns as a series with (1, 2, 3, 4, 5).\nDefine object grace with module:\n    Bind number to tug, given (the number turn):\n        Return turn * 2.\n    Done.\nDone.\nDefine his as a new hopper { }.\nDefine hers as a new grace { }.\nFor each turn in turns, repeat:\n    State cast his\'s tug on (turn) + cast hers\'s tug on (turn).\nDone.'],
    ]) {
        const tried = attempt(code);
        assert.deepEqual(tried.output.split('\n').filter(line => line.trim() !== ''), step.goal, `${rule}: this must print the goal, or it proves nothing`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

test('files: a program that never ran costs no morning, and a wrong one goes back to the first', () => {
    const { runAfter } = lessons;
    assert.equal(runAfter(2, { outcome: 'ran' }, { carriesOn: true }), 3);
    assert.equal(runAfter(2, { outcome: 'refused' }, undefined), 2);
    assert.equal(runAfter(2, { outcome: 'empty' }, undefined), 2);
    assert.equal(runAfter(2, { outcome: 'ran' }, { lines: [] }), 1);
    assert.equal(runAfter(3, { outcome: 'timeout' }, undefined), 1);
    const step = lessons.files.steps.find(s => s.overRuns);
    assert.equal(step.overRuns.length, 3, 'the page names each morning');
});

// The same for Files: each of these prints the goal, on the morning given, and leaves one part out.
test('files: the right words are not enough', () => {
    const step = lessons.files.steps.find(s => s.kind === 'exercise');
    const answer = DONE.files[0][0];
    for (const [rule, run, code] of [
        ['a file', 3, 'State "Day 3.".\nIf 3 is 3, state "They\'re ripe!".'],
        ['waiting for the third morning', 1, 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Append "morning\\n" to the file "mornings.txt".\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.'],
        ['working out the day', 3, 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day 3.".\n    If the number of mornings is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.'],
        ['asking whether it is the third day', 3, 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\n    Define mornings as read all lines from the file "mornings.txt".\n    State "Day {the number of mornings}.".\n    State "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.'],
        ['reading the file', 3, 'Try to:\n    Append "morning\\n" to the file "mornings.txt".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.\nDefine days as 1 + 2.\nState "Day {days}.".\nIf days is 3, state "They\'re ripe!".'],
        ['adding to the file', 3, 'Try to:\n    Define mornings as read all lines from the file "mornings.txt".\n    Define days as the number of mornings + 1.\n    State "Day {days}.".\n    If days is 3, state "They\'re ripe!".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.'],
    ]) {
        clearFiles(answer);
        for (let before = 1; before < run; before++) attempt(answer);
        const tried = { ...attempt(code), run };
        assert.deepEqual(tried.output.split('\n').filter(line => line.trim() !== ''), step.goal, `${rule}: this must print the goal, or it proves nothing`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

// The same for Rabbits: each of these says there are two beans in the basket.
test('rabbits: the right words are not enough', () => {
    const step = lessons.rabbits.steps.find(s => s.kind === 'exercise');
    const basket = 'Define basket as a series of text.\n', pile = 'Define pile as a series with ("pod", "bean", "pod", "bean", "stalk").\n';
    const go = 'For each thing in pile, repeat:\nIf thing is "bean", insert thing into basket.\nDone.\n';
    for (const [rule, code] of [
        ['a rabbit', `${basket}${pile}${go}State basket.`],
        ['a pile the rabbit tidies', `${basket}${pile}Pull a rabbit.\n${go}Done.\nState basket.`],
        ['the whole pile in it', `${basket}Pull a rabbit.\n${pile.replaceAll('"pod", ', '')}${go}Done.\nState basket.`],
        ['going through it', `${basket}Pull a rabbit.\n${pile}Insert the second of pile into basket.\nInsert the fourth of pile into basket.\nDone.\nState basket.`],
        ['saying it when the rabbit has gone', `${basket}Pull a rabbit.\n${pile}${go}State basket.\nDone.`],
        ['the beans coming out of the pile', `${basket}Pull a rabbit.\n${pile}${go}Done.\nState "(bean, bean)".`],
        ['putting in what was found', `${basket}Pull a rabbit.\n${pile}${go.replace('is "bean", insert thing', 'is "pod", insert "bean"')}Done.\nState basket.`],
    ]) {
        const tried = attempt(code);
        assert.deepEqual(linesOf(tried), step.goal, `${rule}: this must say the goal, or it proves nothing\n${tried.output}`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

// Different slips that get one reply, each written by a play-tester (2026-12-27).
test('rabbits: what the play-testers wrote gets the reply that fits', () => {
    const step = lessons.rabbits.steps.find(s => s.kind === 'exercise');
    const start = 'Define basket as a series of text.\nPull a rabbit.\nDefine pile as a series with ("pod", "bean", "pod", "bean", "stalk").\nFor each thing in pile, repeat:\n';
    for (const [wanted, code] of [
        ['said once for every bean', `${start}If thing is "bean", insert thing into basket.\nState basket.\nDone.\nDone.`],
        ['a word put in, and not the thing', `${start}If thing is "pod", insert "bean" into basket.\nDone.\nDone.\nState basket.`],
        ['a word put in, and not the thing', `${start}If thing is "stalk", insert "bean" into basket.\nDone.\nDone.\nState basket.\nState "(bean, bean)".`],
    ]) assert.equal(lessons.respond(step, attempt(code)).reaction?.case, wanted, code);
});

// What lands on the ground is the series in the program, thing for thing, and only once a program
// with a rabbit in it has run: what the rabbit tidies is what was made since it came.
test('rabbits: the pile on the ground is the pile in the program', () => {
    let ran = null, basket = false, landed = 0;
    const walk = steps => {
        for (const step of steps) {
            if (step.kind === 'write') ran = step.code;
            if (step.kind === 'basket') basket = step.here;
            if (step.kind === 'predict' && step.then) walk(step.then);
            if (step.kind !== 'tidy') continue;
            landed++;
            assert.ok(ran.includes(`Define pile as a series with (${step.pile.map(thing => `"${thing}"`).join(', ')}).`), ran);
            assert.ok(!step.kept || basket, 'beans are kept with no basket to put them in');
        }
    };
    walk(lessons.rabbits.steps);
    assert.equal(landed, 3);
});

// Files and Reading input are started for the player, by the last program a rabbit writes before the
// exercise (the user, 2026-12-27: it was too much to type).
const startOf = lesson => {
    const steps = lesson.steps, at = steps.findIndex(s => s.kind === 'exercise');
    assert.equal(steps[at].start, undefined, 'the exercise clears what was started');
    return steps.slice(0, at).findLast(s => s.kind === 'write').code;
};

test('input: what is started is most of the answer, and run as it is, it gets the reply that fits', () => {
    const step = lessons.input.steps.find(s => s.kind === 'exercise'), start = startOf(lessons.input);
    const answer = step.hints.at(-1)[0].answer;
    assert.ok(answer.startsWith(start + '\n'), 'the answer goes on from what is started');
    assert.equal(answer.split('\n').length - start.split('\n').length, 2);
    for (const [wanted, added] of [
        ['answered, and nothing said', ''],
        ['fewer than none left', 'State "{6 - wanted} left!".'],
        ['the answer in place of the number', 'If answer is greater than 6, state "There are only 6!".\nOtherwise, state "{6 - wanted} left!".'],
        ['the answer in place of the number', 'If answer is 7, state "There are only 6!".\nOtherwise, state "{6 - wanted} left!".'],
        ['minus in words', 'State "{6 less wanted} left!".'],
    ]) assert.equal(lessons.respond(step, attemptIn(step, `${start}\n${added}`)).reaction?.case, wanted, added);
});

test('files: what is started is most of the answer, and run as it is, it gets the reply that fits', () => {
    const step = lessons.files.steps.find(s => s.kind === 'exercise'), start = startOf(lessons.files).split('\n');
    const answer = step.hints.at(-1)[0].answer.split('\n');
    const typed = answer.filter(line => !start.includes(line));
    assert.deepEqual(answer.filter(line => start.includes(line)), start, 'the answer keeps what is started, in its order');
    assert.equal(typed.length, 3);
    const [add, say, ask] = typed, reading = 1;
    const put = (at, ...lines) => start.toSpliced(at, 0, ...lines).join('\n');
    for (const [wanted, code] of [
        ['read before there is a file', put(0)],
        ['read before there is a file', put(reading + 1, say, ask)],
        ['read before there is a file', put(reading + 1, add, say, ask)],
        ['the adding outside the Try', put(start.length, add)],
        ['the adding outside the Try', put(start.length - 1, add)],
        ['counted another way', put(reading, add).replace(start[1], `${start[1]}\nState "Day {the length of mornings}.".`)],
    ]) {
        clearFiles(code);
        assert.equal(lessons.respond(step, { ...attempt(code), run: 1 }).reaction?.case, wanted, code);
    }
});

// The same for Tasks: each of these says `Right!` and leaves one part of the task out.
test('tasks: the right words are not enough', () => {
    const step = lessons.tasks.steps.find(s => s.kind === 'exercise');
    const left = 'Have rabbit start a task as left:\nReturn 2 + 0 + 3.\nDone.\n', right = 'Have rabbit start a task as right:\nReturn 1 + 4 + 2.\nDone.\n';
    const found = 'Define found as the awaited result of left.\n', other = 'Define other as the awaited result of right.\n';
    const says = 'If found is less than other, state "Right!".\nOtherwise, state "Left!".\n';
    for (const [rule, body] of [
        ['both sent before anybody is waited for', left + found + right + other + says],
        ['the second one outside the first', 'Have rabbit start a task as left:\n' + right + 'Define mine as 2 + 0 + 3.\nIf mine is less than the awaited result of right, return "Right!".\nReturn "Left!".\nDone.\nState the awaited result of left.\n'],
        ['waiting for both', left + right + found + 'Define other as 1 + 4 + 2.\n' + says],
        ['asking which is more', left + right + found + other + 'Define spare as "Left!".\nState "Right!".\n'],
        ['comparing what they brought back', left + right + found + other + says.replace('found is less than other', 'other is greater than 5')],
        ['being able to say the left one', left + right + found + other + says.split('\n')[0] + '\n'],
    ]) {
        const tried = attempt(`Pull a rabbit.\n${body}Done.`);
        assert.deepEqual(linesOf(tried), step.goal, `${rule}: this must say the goal, or it proves nothing\n${tried.output}`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

test('tasks: what is started is part of the answer, and run as it is, it gets the reply that fits', () => {
    const step = lessons.tasks.steps.find(s => s.kind === 'exercise'), start = startOf(lessons.tasks).split('\n');
    const answer = step.hints.at(-1)[0].answer.split('\n');
    assert.deepEqual(answer.slice(0, start.length - 1), start.slice(0, -1), 'the answer goes on from what is started');
    assert.equal(answer.length - start.length, 6);
    assert.equal(lessons.respond(step, attempt(start.join('\n'))).reaction?.case, 'only one task');
});

// The bushes on the stage have the berries the programs count, and somebody goes to each bush a program sends a task to.
test('tasks: the berries on the bushes are the berries in the program', () => {
    const drawn = /const BERRIES = \{ left: \[([\d, ]+)\], right: \[([\d, ]+)\] \}/.exec(readFileSync(join(playground, 'web', 'tutorial', 'characters.ts'), 'utf8'));
    const [left, right] = [drawn[1], drawn[2]].map(berries => berries.split(', ').join(' + '));
    const steps = lessons.tasks.steps, step = steps.find(s => s.kind === 'exercise');
    assert.ok(step.hints.at(-1)[0].answer.includes(`Return ${left}.`));
    assert.ok(step.hints.at(-1)[0].answer.includes(`Return ${right}.`));
    assert.ok(step.task.includes('1, 4 and 2') && right === '1 + 4 + 2');
    let code = '', counts = 0;
    for (const at of steps) {
        if (at.kind === 'write') code = at.code;
        for (const count of at.then ?? []) {
            counts++;
            assert.equal((code.match(/start a task/g) ?? []).length, count.bushes.length, code);
        }
    }
    assert.equal(counts, 2);
});

// The same for Channels: each of these says all three things and leaves one part of the task out.
test('channels: the right words are not enough', () => {
    const step = lessons.channels.steps.find(s => s.kind === 'exercise');
    const sends = step.goal.map(thing => `Send "${thing}" through water.\n`).join(''), close = 'Close water.\n';
    const head = 'Pull a rabbit.\nDefine water as a channel of text.\nHave rabbit start a task:\n', first = 'Define arrival as the delivery from water.\n';
    const next = 'State arrival.\nThe arrival becomes the delivery from water.\n', loop = `While arrival is not void, repeat:\n${next}Done.\n`;
    for (const [rule, body] of [
        ['closing it in the task', `${sends}Done.\n${first}${close}${loop}`],
        ['a loop', `${sends}${close}Done.\n${first}If arrival is not void, state arrival.\nState the delivery from water.\nState the delivery from water.\n`],
        ['asking whether there is nothing left', `${sends}${close}Done.\n${first}Define turn as 0.\nWhile turn is less than 3, repeat:\n${next}The turn becomes turn + 1.\nDone.\n`],
        ['saying what came', `${sends}${close}Done.\n${first}Define things as a series of text with ("a boot", "an apple", "a pear").\nFor each thing in things, state thing.\nWhile arrival is not void, repeat:\nThe arrival becomes the delivery from water.\nDone.\n`],
    ]) {
        const tried = attempt(`${head}${body}Done.`);
        assert.deepEqual(linesOf(tried), step.goal, `${rule}: this must say the goal, or it proves nothing\n${tried.output}`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
});

test('channels: what is started is part of the answer, and run as it is, it gets the reply that fits', () => {
    const step = lessons.channels.steps.find(s => s.kind === 'exercise'), start = startOf(lessons.channels).split('\n');
    const answer = step.hints.at(-1)[0].answer.split('\n');
    const typed = answer.filter(line => !start.includes(line) || /^    Done\.$/.test(line));
    assert.deepEqual(answer.filter(line => start.includes(line)).filter((line, i, all) => line !== '    Done.' || all.indexOf(line) === i), start, 'the answer goes on from what is started');
    assert.equal(typed.length - 1, 5, 'how much there is to type');          // less the task's own Done
    // Nothing is asked for that they haven't been shown: the user had to work the loop out, and called it a big step.
    const shown = lessons.channels.steps.filter(s => s.kind === 'write').slice(0, -1).flatMap(s => s.code.split('\n'));
    for (const line of typed) assert.ok(shown.includes(line), `never shown: ${line}`);
    assert.equal(lessons.respond(step, attempt(start.join('\n'))).reaction?.case, 'nothing said of what came');
});

// What comes down the water on the stage is what the program on screen sends, in that order; what is taken
// out is what it says; and the gate is shut when the program closes it.
test('channels: the things in the water are the things in the program', () => {
    const { steps } = lessons.channels;
    let code = '', floats = 0;
    for (const at of steps) {
        if (at.kind === 'write') code = at.code;
        if (at.kind === 'exercise') code = at.hints.at(-1)[0].answer;
        for (const float of [at, ...(at.then ?? [])].filter(step => step.kind === 'float')) {
            floats++;
            const sent = [...code.matchAll(/Send "an? (\w+)"/g)].map(m => m[1]);
            assert.deepEqual(float.things, sent, code);
            assert.equal(float.closed === true, /Close water/.test(code), code);
            assert.deepEqual(linesOf(attempt(code)).slice(0, float.caught).map(line => line.replace(/^an? /, '')), sent.slice(0, float.caught));
            assert.equal(linesOf(attempt(code)).filter(line => /^an? \w+$/.test(line)).length, float.caught, code);
        }
    }
    assert.equal(floats, 5);
});

// The same for Reading input: each of these says the right thing when the answer is 2.
test('input: the right words are not enough', () => {
    const step = lessons.input.steps.find(s => s.kind === 'exercise');
    const ask = 'State "How many lettuces would you like?".\n', read = 'Define answer as read a line from the input but void is "0".\n';
    const convert = 'Define wanted as answer converted to number but void is 0.\n', only = 'If wanted is greater than 6, state "There are only 6!".\n';
    const left = 'Otherwise, state "{6 - wanted} left for the rabbits!".';
    for (const [rule, code] of [
        ['the question', `${read}${convert}${only}${left}`],
        ['reading once', `${ask}${read}${convert}Define again as read a line from the input but void is "".\n${only}${left}`],
        ['working out what is left', `${ask}${read}${convert}${only}If wanted is 6, state "0 left for the rabbits!".\nIf wanted is 0, state "6 left for the rabbits!".\nIf wanted is 2 or wanted is 5, state "4 left for the rabbits!".`],
        ['six is not too many', `${ask}${read}${convert}${only.replace('greater than 6', '6 or more')}${left}`],
        ['stopping at seven', `${ask}${read}${convert}${only.replace('greater than 6', 'greater than 7')}${left}`],
        ['stopping at ten', `${ask}${read}${convert}${only.replace('greater than 6', '7')}${left}`],
        ['counting an answer that is not a number as 0', `${ask}${read}${convert.replace('void is 0', 'void is 1')}${only}${left}`],
        ['counting no answer as 0', `${ask}${read.replace('"0"', '"1"')}${convert}${only}${left}`],
    ]) {
        const tried = attemptIn(step, code);
        assert.deepEqual(linesOf(tried), step.goal, `${rule}: this must say the goal, or it proves nothing\n${tried.output}`);
        assert.equal(lessons.respond(step, tried).done, false, `accepted without ${rule}`);
    }
    // It never reads, so it says the goal whatever is typed.
    assert.equal(lessons.respond(step, attemptIn(step, `${ask}State "4 left for the rabbits!".`)).done, false, 'accepted without reading');
});

test('input: right whatever the player answers, and the rabbits eat what it leaves', () => {
    const step = lessons.input.steps.find(s => s.kind === 'exercise');
    // The way the lesson goes from what was said, down to how many heads the rabbits eat.
    const eaten = (steps, last) => {
        for (const step of steps) {
            if (step.kind === 'either') return eaten(step.when(last) ? step.then : step.otherwise, last);
            if (step.kind === 'feast') return step.heads(last);
        }
        return 0;
    };
    for (const code of DONE.input[0])
        for (const [answer, heads] of [['2', 4], ['1', 5], ['5', 1], ['6', 0], ['7', 0], ['100', 0], [' 2 ', 4], ['2.5', 3],
            // None wanted: they leave one, in case.
            ['0', 5], ['-3', 5], ['lots', 5], ['', 5], [null, 5]]) {
            const tried = attemptIn(step, code, answer);
            assert.ok(lessons.respond(step, tried).done, `not done when the player answers ${JSON.stringify(answer)}:\n${code}`);
            assert.equal(eaten(lessons.input.steps, tried), heads, `${JSON.stringify(answer)}: ${tried.output}`);
        }
});

// A program that asks: run again from the start with each line typed, as if it had only stopped.
test('the program stops where it asks, and goes on with the answer', () => {
    const asking = (code, typed, ended) => JSON.parse(runtime.RunAsking(code, typed, ended));
    const code = 'State "Who?".\nDefine who as read a line from the input but void is "nobody".\nState "And?".\nDefine other as read a line from the input but void is "nobody".\nState "{who}, {other}.".';
    assert.deepEqual(asking(code, '', false), { waiting: true, printed: ['Who?\n'] });
    assert.deepEqual(asking(code, 'Grace\n', false), { waiting: true, printed: ['Who?\n', 'And?\n'] });
    assert.deepEqual(asking(code, 'Grace\nHopper\n', false), { waiting: false, printed: ['Who?\n', 'And?\n', 'Grace, Hopper.\n'] });
    assert.deepEqual(asking(code, 'Grace\n', true), { waiting: false, printed: ['Who?\n', 'And?\n', 'Grace, nobody.\n'] });
    assert.deepEqual(asking(code, '', true), { waiting: false, printed: ['Who?\n', 'And?\nnobody, nobody.\n'] });
    // Nothing in the program can catch the asking, and one that never reads says all it has to.
    const tries = 'Try to:\n    State "Who?".\n    Define who as read a line from the input but void is "nobody".\n    State who.\nDone.\nIn case of exception:\n    State "caught".\nDone.';
    assert.deepEqual(asking(tries, '', false), { waiting: true, printed: ['Who?\n'] });
    assert.deepEqual(asking('State "Hop!".', '', false), { waiting: false, printed: ['Hop!\n'] });
});

// The names swapped over: the words are right, and Grace's plan is the one that was changed.
test('records: the plan that changes has to be the copy', () => {
    const step = lessons.records.steps.find(s => s.kind === 'exercise');
    const tried = attempt('Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of plan becomes 4.\nState "Grace: row {the row of mine}, {the hops of mine} hops.".\nState "Hopper: row {the row of plan}, {the hops of plan} hops.".');
    assert.deepEqual(tried.output.split('\n').filter(line => line.trim() !== ''), step.goal, 'this must print the goal, or it proves nothing');
    const got = lessons.respond(step, tried);
    assert.equal(got.done, false);
    assert.equal(got.reaction?.case, "Grace's row changed");
});

test('the bubbles: code is shown exactly as it is written', () => {
    let checked = 0;
    const walk = thing => {
        if (!thing || typeof thing !== 'object') return;
        if (thing.who && typeof thing.text === 'string') {
            const shown = [...lessons.inline(thing.text).matchAll(/<code>(.*?)<\/code>/g)].map(m => m[1]
                .replace(/&#42;/g, '*').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&amp;/g, '&'));
            assert.deepEqual(shown, [...thing.text.matchAll(/`([^`]+)`/g)].map(m => m[1]), thing.text);
            assert.ok(!/<\/?(?:em|strong)>/.test(shown.join('')), thing.text);
            checked++;
        }
        for (const value of Object.values(thing)) walk(value);
    };
    for (const lesson of Object.values(lessons)) if (lesson?.steps) walk(lesson.steps);
    assert.ok(checked > 500, `only ${checked} lines were checked`);
});

for (const name of ['lesson1', 'lesson2', 'lesson3', 'lesson4', 'lesson5', 'lesson6', 'lesson7', 'lesson8', 'lesson9', 'objects', 'methods', 'records', 'text', 'maps', 'unions', 'books', 'failure', 'modules', 'files', 'input', 'rabbits', 'tasks', 'channels']) {
    test(`${name}: every reaction is what its sample gets`, () => {
        for (const step of lessons[name].steps) {
            if (step.kind !== 'exercise' && step.kind !== 'parsons') continue;
            for (const reaction of step.reactions) {
                assert.ok(reaction.case in SAMPLES, `no sample for the reaction "${reaction.case}" — add one to SAMPLES`);
                const { tried, got } = play(step, SAMPLES[reaction.case], reaction.case);
                assert.equal(got.reaction?.case, reaction.case,
                    `"${reaction.case}": its sample got ${got.reaction ? `"${got.reaction.case}"` : got.done ? 'done' : 'no reaction'}`
                    + `\n  it ${tried.outcome} with: ${tried.output.trim()}`);
                assert.equal(got.done, reaction.done === true, `"${reaction.case}": done should be ${reaction.done === true}`);
            }
        }
    });

    test(`${name}: the right answers finish, and set off no reaction`, () => {
        const steps = lessons[name].steps.filter(s => s.kind === 'exercise' || s.kind === 'parsons');
        assert.equal(steps.length, DONE[name].length, 'DONE lists a different number of exercises than the lesson has');
        steps.forEach((step, i) => {
            // The goal on screen is what the first right answer prints, exactly.
            if (step.goal) {
                const printed = linesOf(play(step, DONE[name][i][0]).tried);
                assert.deepEqual(printed, step.goal, 'the goal shown is not what the right answer prints');
            }
            for (const code of DONE[name][i]) {
                const { tried, got } = play(step, code);
                assert.equal(got.reaction, undefined, `${JSON.stringify(code)} set off "${got.reaction?.case}"`);
                assert.ok(got.done, `${JSON.stringify(code)} did not count as done: ${tried.output.trim()}`);
            }
        });
    });

    // Played by the user: Cufet said line 5 needed a period, and Grace talked about a missing `Done.`.
    test(`${name}: when Cufet asks for a period, so do the rabbits`, () => {
        const steps = lessons[name].steps.filter(s => s.kind === 'exercise' || s.kind === 'parsons');
        let asked = 0;
        steps.forEach((step, i) => {
            if (step.kind === 'parsons') return;                    // its lines are given, periods and all
            const lines = DONE[name][i][0].split('\n');
            // Each line without its period, and each two lines together.
            for (const [at, both] of lines.flatMap((_, at) => [[at, false], [at, true]])) {
                const code = lines.map((line, k) => k === at || (both && k === at + 1) ? line.replace(/\.$/, '') : line).join('\n');
                const tried = { ...attemptIn(step, code), run: 1 };
                if (!tried.output.includes('this line needs a period at the end')) continue;
                asked++;
                const got = lessons.respond(step, tried).reaction?.case;
                assert.match(got ?? 'nothing', /period/, `Cufet: ${tried.output.trim()}\n  the rabbits: "${got}", for:\n${code}`);
            }
        });
        assert.ok(asked > 0 || steps.every(step => step.kind === 'parsons'), 'no program was refused over a period');
    });

    test(`${name}: each prediction's right answer is what the program does`, () => {
        // ★ Every program that can be in the editor at this point. After an exercise that is ANY
        // of its right answers, and a rabbit's `append` goes on the end of each: lesson 3's
        // "Will it run?" is asked of the PLAYER's program with Hopper's lines added, so it must
        // hold for every program the player could have finished with.
        let codes = [''];
        let exercise = 0;
        let checked = 0;
        clearFiles(...lessons[name].steps.filter(step => step.kind === 'write').map(step => step.code));
        for (const step of lessons[name].steps) {
            if (step.kind === 'write')
                codes = step.append ? codes.map(code => `${code.trimEnd()}\n${step.code}`) : [step.code];
            if (step.kind === 'exercise' || step.kind === 'parsons') codes = DONE[name][exercise++];
            // What a program wrote in a file is there for the next one.
            if (step.kind === 'player-run')
                for (const code of codes) assert.equal(attempt(code).outcome, 'ran', `the program to run does not run:\n${code}`);
            if (step.kind !== 'predict' && step.kind !== 'predict-lines') continue;
            checked++;
            for (const code of codes) {
                const tried = attempt(code, ...(step.typed ?? []));
                assert.deepEqual(tried.typed, step.typed, `what is typed in this prediction is not what the program reads:\n${code}`);
                const printed = linesOf(tried);
                if (step.kind === 'predict' && step.asks === 'runs') {
                    assert.deepEqual(step.options, ['Runs', 'Refused']);
                    assert.equal(step.options[step.correct], tried.outcome === 'refused' ? 'Refused' : 'Runs',
                        `"Will it run?" has the wrong answer for:\n${code}\n  it ${tried.outcome}`);
                } else if (step.kind === 'predict' && step.shows !== undefined) {
                    assert.ok(tried.output.includes(step.shows),
                        `the program before this prediction does not show "${step.shows}":\n${code}\n  it said: ${tried.output.trim()}`);
                } else if (step.kind === 'predict') {
                    assert.deepEqual(printed, backticked(step.options[step.correct]),
                        `the program before this prediction prints something else:\n${code}`);
                } else {
                    assert.equal(tried.outcome, 'ran', `the program to guess at does not run:\n${code}`);
                    assert.equal(printed.length, step.slots,
                        `${step.slots} slots, but the program prints ${printed.length} lines:\n${code}`);
                    assert.equal(step.wrong.length, step.slots, 'a reaction to a wrong guess is needed for every slot');
                    // A known slip must be a WRONG guess, or its remark would scold a right one.
                    for (const slip of step.slips ?? []) {
                        assert.ok(slip.slot < step.slots, `a slip for slot ${slip.slot}, of ${step.slots}`);
                        assert.ok(!lessons.guessIsRight(slip.guess, printed[slip.slot]),
                            `the slip "${slip.guess}" is the right answer: the program prints "${printed[slip.slot]}"`);
                    }
                }
            }
        }
        // A test that can vanish is not a test: every lesson so far has questions to check.
        assert.ok(checked > 0, 'no predictions were found to check');
    });
}
