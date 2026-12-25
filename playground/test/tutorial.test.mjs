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
        stdin: { contents: "export { lesson1 } from './lesson-1'; export { lesson2 } from './lesson-2'; export { lesson3 } from './lesson-3'; export { lesson4 } from './lesson-4'; export { lesson5 } from './lesson-5'; export { lesson6 } from './lesson-6'; export { lesson7 } from './lesson-7'; export { lesson8 } from './lesson-8'; export { lesson9 } from './lesson-9'; export { objects } from './objects'; export { methods } from './methods'; export { records } from './records'; export { text } from './text'; export { respond, guessIsRight, cutoffOf, COMMON_SLIPS } from './judge'; export { ENTRIES } from './field-guide-entries'; export { PLACES, LINES } from './map-places';", resolveDir: join(playground, 'web', 'tutorial'), loader: 'ts' },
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
    'no space in the sign': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by " not ".\nState the first of pieces joined to the second of pieces.',
    'back to front': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the second of pieces joined to the first of pieces.',
    'the sign as it was': 'Define sign as "Do not feed the rabbits.".\nState sign.',
    'only one piece': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces.',
    'the sign typed again': 'Define sign as "Do not feed the rabbits.".\nDefine pieces as sign split by "not ".\nState the first of pieces joined to "feed the rabbits.".',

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
        ['Define hops as 0.\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".\nThe hops becomes hops + 1.\nState "Hop {hops}!".'],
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
        ['Define hops as 2.\nIf hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".', 'Define the number hops as 2.\nIf the hops is greater than 3, state "Rest!".\nOtherwise, state "Keep going!".', 'Define hops as 2.\nState "Rest!" when hops is greater than 3, otherwise "Keep going!".', 'define hops as 2.\nif hops is greater than 3, state "Rest!".\notherwise, state "Keep going!".'],
    ],
    lesson6: [
        ['Define hops as 0.\nWhile hops is less than 10, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\nDone.'],
        [
            'Define hops as 0.\nWhile hops is less than 6, repeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nDone.',
            'Define hops as 0.\nRepeat:\n    The hops becomes hops + 1.\n    State "Hop {hops}!".\n    If hops is 3, state "Halfway!".\nuntil hops is 6.',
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

for (const name of ['lesson1', 'lesson2', 'lesson3', 'lesson4', 'lesson5', 'lesson6', 'lesson7', 'lesson8', 'lesson9', 'objects', 'methods', 'records', 'text']) {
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
