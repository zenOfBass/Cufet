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
import { existsSync, mkdtempSync } from 'node:fs';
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
        stdin: { contents: "export { lesson1 } from './lesson-1'; export { lesson2 } from './lesson-2'; export { lesson3 } from './lesson-3'; export { lesson4 } from './lesson-4'; export { lesson5 } from './lesson-5'; export { lesson6 } from './lesson-6'; export { lesson7 } from './lesson-7'; export { lesson8 } from './lesson-8'; export { lesson9 } from './lesson-9'; export { objects } from './objects'; export { methods } from './methods'; export { records } from './records'; export { text } from './text'; export { maps } from './maps'; export { unions } from './unions'; export { books } from './books'; export { failure } from './failure'; export { inline } from './bubble-text'; export { respond, guessIsRight, cutoffOf, COMMON_SLIPS } from './judge'; export { ENTRIES } from './field-guide-entries'; export { PLACES, LINES } from './map-places';", resolveDir: join(playground, 'web', 'tutorial'), loader: 'ts' },
        bundle: true, format: 'esm', platform: 'node', outfile: out, logLevel: 'silent',
    });
    lessons = await import(pathToFileURL(out).href);
});

/** What the page's RuntimeClient.attempt does, in-process: refused is the CHECKER's say-so. */
function attempt(code) {
    if (code.trim() === '') return { code, outcome: 'empty', output: '' };
    const refused = runtime.Check(code).split('\n').some(line => {
        try { return JSON.parse(line).severity === 'error'; } catch { return false; }
    });
    return { code, outcome: refused ? 'refused' : 'ran', output: runtime.Run(code) };
}

// The programs from the drafts' "Reactions" tables, keyed by each reaction's `case`.
const SAMPLES = {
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
    'round brackets, and with': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot with (the size 9, the taste "crunchy").',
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
    'cheer the wrong way round': 'Bind text to cheer, given (the number hops):\n    If hops is greater than 3, return "Keep going!".\n    Otherwise, return "Rest!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'cheer asks for five': 'Bind text to cheer, given (the number hops):\n    If hops is 5, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'no given': 'Bind text to cheer (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'given without its kind': 'Bind text to cheer, given (hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'what it gives back left out': 'Bind cheer, given (the number hops):\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
    'hops never given': 'Bind text to cheer:\n    If hops is greater than 3, return "Rest!".\n    Otherwise, return "Keep going!".\nDone.\nState cast cheer on (5).\nState cast cheer on (2).',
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
    '\'s to change the row': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe mine\'s row becomes 4.\nState "Grace: row {the row of plan}, {the hops of plan} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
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
    'round brackets to make one': 'Define object carrot with (the number size, the text taste).\nDefine lunch as a new carrot (the size 9, the taste "crunchy").\nDefine dinner as a new carrot { the size 4, the taste "soft" }.\nState "Lunch is {lunch\'s size} long, and {lunch\'s taste}.".\nState "Dinner is {dinner\'s size} long, and {dinner\'s taste}.".',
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
    '\'s on a record': 'Define plan as a record with (the row 3, the hops 10).\nDefine mine as plan.\nThe row of mine becomes 4.\nState "Grace: row {plan\'s row}, {plan\'s hops} hops.".\nState "Hopper: row {the row of mine}, {the hops of mine} hops.".',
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
    'the failure\'s message': 'Bind number or failure to dig, given (the text spot):\n    If spot is "by the wall", return a failure "too many stones".\n    If spot is "by the oak", return a failure "too many roots".\n    If spot is "under the hedge", return a failure "somebody lives there".\n    Return 20.\nDone.\nDefine spots as a series\n    with ("by the wall", "by the gate", "by the oak", "under the hedge").\nFor each spot in spots, repeat:\n    Try to:\n        State "{spot}: {cast dig on (spot)} minutes".\n    Done.\n    In case of failure:\n        State "{spot}: {the failure\'s message}".\n    Done.\nDone.',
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
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState first of pieces joined to second of pieces.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces joined to the last of pieces.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by " not".\nState the first of pieces joined to the second of pieces.',
            'Define the text sign as "Do not feed the rabbits.".\nDefine halves as the sign split by "not ".\nState the first of halves joined to the second of halves.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nThe sign becomes the first of pieces joined to the second of pieces.\nState sign.',
            'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nDefine left as the first of pieces.\nDefine right as the second of pieces.\nState left joined to right.',
            'Define sign as "Do not feed the rabbits.".\nDefine words as sign split by " ".\nDefine line as "".\nFor each word in words, repeat:\n    If word is not "not", the line becomes line joined to word joined to " ".\nDone.\nState line.',
            'Define sign as "Do not feed the rabbits.".\nDefine words as sign split by " ".\nState "{the first of words} {the third of words} {item 4 of words} {item 5 of words}".',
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
    'a variable nobody defined': 'State hops.',
    'no period on the last line': 'State "Hi"',
    'no period at the end of a line': 'Define hops as 2\nState hops.',
    'more on a line than Cufet expected': 'State 2 3.',
    'a misspelled first word': 'Defne x as 1.\nState x.',
    'a name with a capital': 'Define hops as 2.\nHops becomes 3.',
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

for (const name of ['lesson1', 'lesson2', 'lesson3', 'lesson4', 'lesson5', 'lesson6', 'lesson7', 'lesson8', 'lesson9', 'objects', 'methods', 'records', 'text', 'maps', 'unions', 'books', 'failure']) {
    test(`${name}: every reaction is what its sample gets`, () => {
        for (const step of lessons[name].steps) {
            if (step.kind !== 'exercise' && step.kind !== 'parsons') continue;
            for (const reaction of step.reactions) {
                assert.ok(reaction.case in SAMPLES, `no sample for the reaction "${reaction.case}" — add one to SAMPLES`);
                const tried = attempt(SAMPLES[reaction.case]);
                const got = lessons.respond(step, tried);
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
                const printed = attempt(DONE[name][i][0]).output.split('\n').filter(line => line.trim() !== '');
                assert.deepEqual(printed, step.goal, 'the goal shown is not what the right answer prints');
            }
            for (const code of DONE[name][i]) {
                const tried = attempt(code);
                const got = lessons.respond(step, tried);
                assert.equal(got.reaction, undefined, `${JSON.stringify(code)} set off "${got.reaction?.case}"`);
                assert.ok(got.done, `${JSON.stringify(code)} did not count as done: ${tried.output.trim()}`);
            }
        });
    });

    test(`${name}: each prediction's right answer is what the program does`, () => {
        // ★ Every program that can be in the editor at this point. After an exercise that is ANY
        // of its right answers, and a rabbit's `append` goes on the end of each: lesson 3's
        // "Will it run?" is asked of the PLAYER's program with Hopper's lines added, so it must
        // hold for every program the player could have finished with.
        let codes = [''];
        let exercise = 0;
        let checked = 0;
        for (const step of lessons[name].steps) {
            if (step.kind === 'write')
                codes = step.append ? codes.map(code => `${code.trimEnd()}\n${step.code}`) : [step.code];
            if (step.kind === 'exercise' || step.kind === 'parsons') codes = DONE[name][exercise++];
            if (step.kind !== 'predict' && step.kind !== 'predict-lines') continue;
            checked++;
            for (const code of codes) {
                const tried = attempt(code);
                const printed = tried.output.split('\n').filter(line => line.trim() !== '');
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
