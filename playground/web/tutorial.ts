// The tutorial page: plays a lesson (web/tutorial/lesson-N.ts) step by step.
//
// Shares the runtime (worker.js) and the language (cufet-language.ts) with the playground, so the
// tutorial cannot run a different Cufet, or color it differently, from the page beside it.
//
// The design it follows is tutorial/DESIGN.md. Where that file says nothing, this page does the
// least it can, and says so where it does it: see FALLBACK below.

import * as monaco from 'monaco-editor/editor/editor.api';
import { LANGUAGE_ID, closeBlocksAsTyped, semanticsChanged, startHighlighting, tokenizeEverythingNow } from './cufet-language';
import { RuntimeClient, TIME_LIMIT_MS } from './tutorial/runtime-client';
import { lesson1 } from './tutorial/lesson-1';
import { lesson2 } from './tutorial/lesson-2';
import { lesson3 } from './tutorial/lesson-3';
import { lesson4 } from './tutorial/lesson-4';
import { lesson5 } from './tutorial/lesson-5';
import { lesson6 } from './tutorial/lesson-6';
import { lesson7 } from './tutorial/lesson-7';
import { lesson8 } from './tutorial/lesson-8';
import { lesson9 } from './tutorial/lesson-9';
import { objects } from './tutorial/objects';
import { methods } from './tutorial/methods';
import { maps } from './tutorial/maps';
import { unions } from './tutorial/unions';
import { books } from './tutorial/books';
import { failure } from './tutorial/failure';
import { modules } from './tutorial/modules';
import { files } from './tutorial/files';
import { input } from './tutorial/input';
import { rabbits as rabbitsLesson } from './tutorial/rabbits';
import { tasks } from './tutorial/tasks';
import { channels } from './tutorial/channels';
import { escapeHtml, inline } from './tutorial/bubble-text';
import { records } from './tutorial/records';
import { text } from './tutorial/text';
import { FieldGuide } from './tutorial/field-guide';
import { Characters } from './tutorial/characters';
import { GardenMap } from './tutorial/map';
import { doneSoFar, markDone, whereToGoOn } from './tutorial/map-rules';
import { Speaker, speak } from './tutorial/voice';
import type { Key } from './tutorial/voice';
import { guessIsRight, outputLines, respond, filesNamed, withoutFiles, runAfter } from './tutorial/judge';
import type { Attempt } from './tutorial/judge';
import { headingOf, placeOf } from './tutorial/lesson';
import type { Lesson, Line, Reaction, Step, Who } from './tutorial/lesson';

function element<T extends HTMLElement>(id: string): T {
    const found = document.getElementById(id);
    if (!found) throw new Error(`the page is missing an element with id "${id}"`);
    return found as T;
}

// ★ FALLBACK. What the rabbits say when an attempt matches none of the step's prepared reactions.
// The drafts do not script these: they are the page's placeholders, kept short and plain until the
// drafts say otherwise. `timeout` is the exception, agreed for lesson 6 ("A loop that never ends"):
// only a loop runs long enough to be stopped, so it is said wherever one is.
const FALLBACK: Record<Attempt['outcome'], Line[]> = {
    ran: [{ who: 'hopper', text: 'Not quite! Look at what it said, and try again.' }],
    refused: [{ who: 'grace', text: "Cufet didn't run that one. Its message is in the output box." }],
    empty: [{ who: 'hopper', text: 'There is nothing to run yet!' }],
    timeout: [{ who: 'hopper', text: "I've been hopping forever! Is the question ever going to be false? Something inside the loop has to change it." }],
    died: [{ who: 'grace', text: 'Something went wrong inside the computer itself. Press Run again.' }],
};

// ── The editor ───────────────────────────────────────────────────────────────────────────────

const runtime = new RuntimeClient(ready => { if (ready) semanticsChanged.fire(); });

const editor = monaco.editor.create(element('editor'), {
    value: '',
    language: LANGUAGE_ID,
    theme: 'vs-dark',              // replaced by the real theme once it loads; see app.ts
    automaticLayout: true,
    minimap: { enabled: false },
    scrollBeyondLastLine: false,
    fontSize: 16,
    fontFamily: getComputedStyle(document.documentElement).getPropertyValue('--mono').trim()
        || "'JetBrains Mono', Consolas, monospace",
    tabSize: 4,
    renderLineHighlight: 'none',
    padding: { top: 16, bottom: 16 },
    lineNumbersMinChars: 2,
    glyphMargin: false,
    folding: false,
    readOnly: true,
    // Typing before it is the player's turn used to vanish without a word (play-tested).
    readOnlyMessage: { value: "Not yet: click the speech bubble to go on. You'll be told when it's your turn to type." },
    // A beginner's editor: no pop-ups offering words they have not met.
    quickSuggestions: false,
    suggestOnTriggerCharacters: false,
    wordBasedSuggestions: 'off',
    parameterHints: { enabled: false },
    hover: { enabled: 'off' },
});
closeBlocksAsTyped(editor);
// ⚠⚠ ONE LINE ENDING. A model takes the OS's by default, which on Windows is \r\n: a rabbit's typed
// "\n" then became two characters, every offset after it was one place out, and Grace's second line
// landed in the middle of her first. Measured in Chrome on Windows, on lesson 1's Beat 5.
editor.getModel()?.setEOL(monaco.editor.EndOfLineSequence.LF);

/**
 * Replace the editor's text. ⚠⚠ Always through here, never `editor.setValue`: replacing the text
 * picks the line ending AGAIN, from the new text, and text with no line break in it (the blank
 * page, `''`) gets the OS's, \r\n. Every Enter the player then typed was two characters, and
 * Hopper's lines added in lesson 3's Beat 6 landed on the end of the line above. Play-tested.
 */
function setCode(text: string): void {
    editor.setValue(text);
    editor.getModel()?.setEOL(monaco.editor.EndOfLineSequence.LF);
}

/** The player's program, with \n line endings whatever the model holds. */
function codeNow(): string {
    return editor.getModel()?.getValue(monaco.editor.EndOfLinePreference.LF) ?? '';
}
document.fonts.ready.then(() => monaco.editor.remeasureFonts());
startHighlighting(editor, (kind, source) => runtime.ask(kind, source))
    .catch(e => console.error('syntax highlighting failed to start:', e));

/**
 * True while the player is meant to be typing. Pasting is refused then (DESIGN.md: "The answer
 * must be typed in by hand; no pasting"), EXCEPT text copied or cut from this editor.
 *
 * ★ The rule is about the hint's answer, and refusing every paste went wider than that: a
 * play-tester copied their own `The hops becomes hops + 1.` to write it three times, and could
 * not. Their own lines are theirs to repeat. What comes from anywhere else is still undone.
 */
let typing = false;
let copiedHere = '';
/**
 * `?paste` in the address lets every paste in, for play-testing: nothing on the page links to it.
 * Moving between lessons keeps it, since that only changes `lesson` and `at`.
 */
const pasteForTesting = new URLSearchParams(location.search).has('paste');

/** What a copy or cut takes from the editor: the selections, or with none, the whole lines. */
function selectedText(): string {
    const model = editor.getModel();
    const selections = editor.getSelections() ?? [];
    if (!model || selections.length === 0) return '';
    if (selections.every(s => s.isEmpty()))     // Monaco copies the whole line then
        return selections.map(s => `${model.getLineContent(s.startLineNumber)}\n`).join('');
    return selections.filter(s => !s.isEmpty())
        .map(s => model.getValueInRange(s, monaco.editor.EndOfLinePreference.LF)).join('\n');
}

for (const event of ['copy', 'cut'] as const)
    element('editor').addEventListener(event, () => { copiedHere = selectedText(); }, true);

editor.onDidPaste(({ range }) => {
    if (!typing || pasteForTesting) return;
    const pasted = editor.getModel()?.getValueInRange(range, monaco.editor.EndOfLinePreference.LF) ?? '';
    if (copiedHere !== '' && pasted.trimEnd() === copiedHere.trimEnd()) return;
    editor.trigger('tutorial', 'undo', null);
});

function setTyping(on: boolean): void {
    typing = on;
    editor.updateOptions({ readOnly: !on });
    if (on) editor.focus();
}

const runButton = element<HTMLButtonElement>('run');
const hintButton = element<HTMLButtonElement>('hint');
const outputBox = element('output');
const tilesList = element<HTMLOListElement>('tiles');
const editorHost = element('editor');

// ── Grace and Hopper ─────────────────────────────────────────────────────────────────────────

/** Everyone on the stage: the two rabbits, and from lesson 9, Maria. */
const rabbits: Record<Who, HTMLElement> = { hopper: element('hopper'), grace: element('grace'), maria: element('maria') };
const SPEAKERS = Object.keys(rabbits) as Who[];
const NAMES: Record<Who, string> = { hopper: 'Hopper', grace: 'Grace', maria: 'Maria' };
const bubbleOf = (who: Who) => rabbits[who].querySelector<HTMLElement>('.bubble')!;

/** Their bodies. Below this width a bubble has no room beside its speaker, and goes above. */
const characters = new Characters(element<HTMLCanvasElement>('characters'), matchMedia('(max-width: 1100px)'));
const speaker = new Speaker(element<HTMLButtonElement>('sound-button'));
const stillness = matchMedia('(prefers-reduced-motion: reduce)');

/** The key that types `text`, for its sound. */
const keyFor = (text: string): Key => text === '' ? 'delete' : text.includes('\n') ? 'enter' : text === ' ' ? 'space' : 'letter';

// The player's own typing. Only while it is their turn, and not when the whole program is replaced.
editor.onDidChangeModelContent(({ changes, isFlush }) => {
    const change = changes[0];
    if (typing && !isFlush && change) speaker.key(change.text === '' && change.rangeLength > 1 ? 'sweep' : keyFor(change.text), 'player');
});

// Run, however the player presses it: with the mouse, a key, or Enter in the last blank. All of them are a click.
runButton.addEventListener('click', () => speaker.run('player', 90));

/**
 * While a bubble waits, a click anywhere on the stage strip reads on, not only a click on the
 * bubble itself (play-tested: the bubble moves with its speaker, and clicking where the last one
 * was did nothing, so the lesson looked stuck).
 */
const stage = element('stage');
// ⚠ Not a click on a bubble: the bubble's own handler has already read on, and by the time the
// click reaches the stage the NEXT bubble is up and waiting, so it would be skipped unread
// (play-tested: every click on a bubble lost the line after it).
stage.addEventListener('click', event => {
    if (event.target instanceof Element && event.target.closest('.bubble')) return;
    if (advance) advance();
});

function hideBubbles(): void {
    for (const who of SPEAKERS) bubbleOf(who).hidden = true;
    characters.speaking(null);
}

/**
 * A speaker's bubble, and the place to click it, go where its body has gone. Played by the user: Hopper
 * stood at the gate, and his words came from the edge of the strip, where he had been.
 */
function follow(who: Who): void {
    const inFromHome = characters.inFromHome(who);
    rabbits[who].style.setProperty('--in', `${inFromHome}px`);
    // Once there is room behind it, its bubble goes there: in front is what it went to look at.
    rabbits[who].classList.toggle('went-in', inFromHome > 200);
}
addEventListener('resize', () => requestAnimationFrame(() => SPEAKERS.forEach(follow)));

/** With Maria on stage, three bubbles share the strip: each narrows so none covers another speaker. */
function stageFits(): void {
    element('stage').classList.toggle('with-maria', !rabbits.maria.hidden);
}

/**
 * The chain of bubbles now on screen. A new chain cancels the old one, so pressing Run again in the
 * middle of a reaction moves straight on to the reaction to the NEW attempt.
 */
let chain = 0;

/** Moves the bubble on: one still being said is said at once, and one all said is done with. */
let advance: (() => void) | null = null;

document.addEventListener('keydown', event => {
    if (!advance) return;
    if (event.key !== 'Enter' && event.key !== ' ') return;
    if (event.repeat) return;          // held down, it would race through the lesson
    // Enter in the editor is a new line, not "next": but only while the player may type there. After
    // an exercise the cursor is still in it, and Enter did nothing.
    if (editor.hasTextFocus() && typing) return;
    if (document.activeElement instanceof HTMLButtonElement) return;
    // Nor in a guess's slot, where it moves to the next slot.
    if (document.activeElement instanceof HTMLInputElement) return;
    event.preventDefault();
    advance();
});

/**
 * What each rabbit said the last time it spoke: all its lines from that one go. Clicking a rabbit
 * says them again, for a player who read too fast (play-tested: the answer Grace gave at the end of
 * lesson 2 was gone once its bubble was clicked away, and clicking Grace was the first thing tried).
 */
const lastSaid: Record<Who, Line[]> = { hopper: [], grace: [], maria: [] };

for (const who of SPEAKERS) {
    rabbits[who].querySelector('.body')!.addEventListener('click', () => {
        // Not while a bubble waits to be read: that bubble is the one to read.
        if (advance) return;
        characters.react('startled', who);
        if (lastSaid[who].length > 0) void say([...lastSaid[who]]);
    });
}

interface SayOptions {
    /** Shown in the last bubble: a button that does something. */
    offer?: { label: string; act: () => void };
}

/**
 * Say `lines`, one bubble at a time, each waiting to be read. Resolves when the last is read, or
 * at once when a newer chain has taken over.
 */
async function say(lines: Line[], options: SayOptions = {}): Promise<void> {
    const mine = ++chain;
    const spoke = new Set<Who>();
    for (let i = 0; i < lines.length; i++) {
        const line = lines[i]!;
        if (mine !== chain) return;
        if (!spoke.has(line.who)) { spoke.add(line.who); lastSaid[line.who] = []; }
        lastSaid[line.who].push(line);
        hideBubbles();
        const bubble = bubbleOf(line.who);
        rabbits[line.who].hidden = false;
        characters.put(line.who);
        characters.speaking(line.who);
        follow(line.who);
        stageFits();
        bubble.classList.toggle('whisper', line.whisper === true);
        bubble.innerHTML = `<b class="speaker">${NAMES[line.who]}</b><div class="inside"><span class="words">` + inline(line.text)
            + (line.answer ? `<span class="answer">${escapeHtml(line.answer)}</span>` : '')
            + '</span></div><span class="next" aria-hidden="true"></span>';
        const offer = i === lines.length - 1 ? options.offer : undefined;
        if (offer) {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'offer';
            button.textContent = offer.label;
            button.addEventListener('click', event => { event.stopPropagation(); offer.act(); hideBubbles(); });
            bubble.querySelector('.inside')!.append(button);
        }
        bubble.classList.remove('talking');
        bubble.hidden = false;

        await new Promise<void>(resolve => {
            let finished = false, talking = !stillness.matches;
            if (talking) {
                bubble.classList.add('talking');
                void speak(bubble.querySelector<HTMLElement>('.words')!, line.who, speaker, () => !talking || mine !== chain)
                    .then(() => {
                        talking = false;
                        if (mine !== chain) return;
                        bubble.classList.remove('talking');
                        characters.hush();
                    });
            } else characters.hush();
            const finish = () => {
                // As in Animal Crossing: the first press says the rest at once, the next moves on.
                if (talking && mine === chain) { talking = false; return; }
                if (finished) return;
                finished = true;
                clearInterval(watch);
                bubble.removeEventListener('click', finish);
                // ⚠ Only our own: a newer chain may already have put its bubble's waker here.
                if (advance === finish) { advance = null; stage.classList.remove('waiting'); }
                resolve();
            };
            // A newer chain wakes this one so it can see it has been replaced.
            const watch = setInterval(() => { if (mine !== chain) finish(); }, 100);
            advance = finish;
            stage.classList.add('waiting');
            bubble.addEventListener('click', finish);
        });
    }
    if (mine === chain) hideBubbles();
}

function busy(who: Who, on: boolean): void {
    characters.working(who, on);
}

const sleep = (ms: number) => new Promise(resolve => setTimeout(resolve, ms));

/** Color `element`'s text as Cufet, the way the editor colors it. Plain if that fails. */
function colorAsCode(element: HTMLElement): void {
    monaco.editor.colorize(element.textContent ?? '', LANGUAGE_ID, {})
        // Monaco's spaces are non-breaking, so a long line would break in the middle of a word.
        .then(html => { element.innerHTML = html.replace(/&#160;|&nbsp;|\u00a0/g, ' '); })
        .catch(() => { /* plain is fine */ });
}

// ── The Field Guide ──────────────────────────────────────────────────────────────────────────

const guide = new FieldGuide({
    button: element<HTMLButtonElement>('guide-button'), panel: element('guide'), inline, colorAsCode,
});

// ── The map ──────────────────────────────────────────────────────────────────────────────────

/** Where the player is kept: their own browser, and nowhere else. Null where it isn't allowed. */
const storage = (() => { try { return localStorage; } catch { return null; } })();

const gardenMap = new GardenMap(
    { button: element<HTMLButtonElement>('map-button'), panel: element('map') },
    () => doneSoFar(storage),
    place => place.lesson !== undefined || GARDEN.some(lesson => lesson.place === place.id),
    place => {
        // A lesson starts over on its own page: one of the way here at `?lesson=`, as it always has,
        // and a garden place at `?at=`.
        const address = new URL(location.href);
        address.searchParams.delete('lesson');
        address.searchParams.delete('at');
        if (place.lesson !== undefined) address.searchParams.set('lesson', String(place.lesson));
        else address.searchParams.set('at', place.id);
        location.href = address.href;
    },
);

// ── The output box ───────────────────────────────────────────────────────────────────────────

/**
 * The exercise's goal, while one is up: what the program should print. Kept at the top of the
 * output box through every attempt, so the task is never lost with the bubble that set it
 * (play-tested: at lesson 2's blank page, nothing on screen said what to make).
 */
let goal: string[] | null = null;

/** What is said over the goal, when it isn't "Make it say:". */
let goalSays: string | null = null;

/** The exercise's task in a sentence, while one is up: shown above the goal, kept just as long. */
let task: string | null = null;

/** In an exercise that goes over several Runs, which one it is: a label, its name, and the last one's. */
let whichRun: { label: string; name: string; last: string } | null = null;

function faint(text: string): HTMLElement {
    const label = document.createElement('p');
    label.className = 'faint';
    label.textContent = text;
    return label;
}

/**
 * The task and the goal, and with `result`, what the program said BESIDE the goal.
 *
 * ★ Side by side, not stacked: ten hops of goal above ten hops of output did not fit the box and
 * had to scroll (play-tested, lesson 6). Beside each other they take half the height, and each line
 * sits next to the one it should match. A narrow screen stacks them again (tutorial.css).
 */
function showGoal(result?: HTMLElement): void {
    if (task) {
        const sentence = document.createElement('p');
        sentence.className = 'task';
        sentence.innerHTML = inline(task);
        outputBox.append(faint('Your task:'), sentence);
    }
    if (whichRun) {
        const name = document.createElement('p');
        name.className = 'task';
        name.textContent = whichRun.name.charAt(0).toUpperCase() + whichRun.name.slice(1);
        outputBox.append(faint(whichRun.label), name);
    }
    if (!goal) {
        if (result) outputBox.append(faint('It said:'), result);
        return;
    }
    const lines = document.createElement('pre');
    lines.className = 'goal';
    lines.textContent = goal.join('\n');
    const wanted = document.createElement('div');
    wanted.append(faint(whichRun ? `Make it say, on ${whichRun.last}:` : goalSays ?? 'Make it say:'), lines);
    const side = document.createElement('div');
    side.className = 'side-by-side';
    side.append(wanted);
    if (result) {
        const got = document.createElement('div');
        got.append(faint('It said:'), result);
        side.append(got);
    }
    outputBox.append(side);
}

/** What a program printed, with what was typed where it asked for it, as a terminal shows them. */
function transcript(printed: readonly string[], typed: readonly (string | null)[]): Node[] {
    return printed.flatMap((words, i) => {
        const shown: Node[] = [document.createTextNode(words)];
        if (i < typed.length) {
            const answer = document.createElement('span');
            answer.className = 'typed';
            answer.textContent = `${typed[i] ?? '(no answer)'}\n`;
            shown.push(answer);
        }
        return shown;
    });
}

/**
 * The program has stopped to read from the input: a line to type in, right under what it has printed.
 * Null when the player would rather not answer.
 */
async function askPlayer(printed: string[], typed: string[]): Promise<string | null> {
    const so = document.createElement('div');
    const pre = document.createElement('pre');
    pre.append(...transcript(printed, typed));
    const form = document.createElement('form');
    form.className = 'asking';
    const line = document.createElement('input');
    line.type = 'text';
    line.autocomplete = 'off';
    line.spellcheck = false;
    line.setAttribute('aria-label', 'Your answer');
    const answer = document.createElement('button'), none = document.createElement('button');
    answer.textContent = 'Answer';
    none.type = 'button';
    none.textContent = 'No answer';
    form.append(line, answer, none);
    so.append(pre, form);
    outputBox.replaceChildren();
    if (goal || task) showGoal(so); else outputBox.append(so);
    outputBox.scrollTop = outputBox.scrollHeight;

    const shut = () => { for (const control of [line, answer, none]) control.disabled = true; };
    line.focus();
    const said = await new Promise<string | null>(resolve => {
        form.addEventListener('submit', event => { event.preventDefault(); resolve(line.value); });
        none.addEventListener('click', () => resolve(null));
    });
    shut();
    return said;
}

function showAttempt(attempt: Attempt, guess?: string): void {
    outputBox.replaceChildren();
    if (guess !== undefined) {
        const label = document.createElement('p');
        label.className = 'faint';
        label.textContent = 'You guessed:';
        const chosen = document.createElement('div');
        chosen.className = 'guess';
        chosen.innerHTML = inline(guess);
        const said = document.createElement('p');
        said.className = 'faint';
        said.textContent = 'It said:';
        outputBox.append(label, chosen, said);
    }
    const pre = document.createElement('pre');
    switch (attempt.outcome) {
        case 'ran':
            if (attempt.typed && attempt.printed) pre.append(...transcript(attempt.printed, attempt.typed));
            else pre.textContent = attempt.output || '(nothing)';
            break;
        case 'refused': pre.textContent = attempt.output; pre.className = 'refused'; break;
        case 'empty': pre.textContent = '(there is no program to run)'; break;
        case 'timeout': pre.textContent = `Stopped: still running after ${TIME_LIMIT_MS / 1000} seconds.`; pre.className = 'refused'; break;
        case 'died': pre.textContent = attempt.output; pre.className = 'refused'; break;
    }
    if (goal || task) showGoal(pre);
    else outputBox.append(pre);
}

/**
 * Run `code`, showing that work is going on if it takes a moment. Play-tested: a run took about two
 * seconds with nothing on screen to say so. A quick run shows nothing, so the box does not flicker.
 */
async function attemptShowingWork(code: string, keepBox = false, given?: (string | null)[]): Promise<Attempt> {
    const running = document.createElement('p');
    running.className = 'running';
    running.innerHTML = '<span class="spinner" aria-hidden="true"></span>Running…';
    let timer = setTimeout(() => {
        // `keepBox`: the box holds something still needed (the guess slots), so add below it.
        if (!keepBox) {
            outputBox.replaceChildren();
            showGoal();
        }
        outputBox.append(running);
    }, 200);
    for (const file of filesNamed(code)) filesTouched.add(file);
    try {
        return await runtime.attempt(code, async (printed, typed) => {
            // ★ In a prediction the page answers, and no box opens: one that came and went in a second
            // looked like the player's turn, taken away again (played by the user).
            if (given) return given[typed.length] ?? null;
            clearTimeout(timer);
            running.remove();
            const line = await askPlayer(printed, typed);
            timer = setTimeout(() => outputBox.append(running), 600);
            return line;
        });
    } finally {
        clearTimeout(timer);
        running.remove();
    }
}

/** Every file a program has named so far: they outlast the program that wrote them, and a lesson. */
const filesTouched = new Set<string>();

/** Start again with none of the files any program so far has written. */
async function clearFiles(): Promise<void> {
    if (filesTouched.size > 0) await runtime.attempt(withoutFiles(filesTouched));
    filesTouched.clear();
}

/** Resolves on the next press of Run. */
function runPressed(): Promise<void> {
    return new Promise(resolve => runButton.addEventListener('click', () => resolve(), { once: true }));
}

function lightRun(on: boolean): void {
    runButton.disabled = !on;
    runButton.classList.toggle('lit', on);
}

// ── The steps ────────────────────────────────────────────────────────────────────────────────

/**
 * Where a rabbit's edit goes: the stretch of `old` to replace, by character offset.
 *
 * ★ Lines first, then characters. Lines kept whole at the top and bottom are left alone, so a line
 * added ABOVE another is typed as a new line above it, the way the drafts describe it ("She adds a
 * line above it"), rather than spliced into the middle of the line below. Only when a single line
 * changed into a single line is the change narrowed to the characters that differ, so changing one
 * word retypes one word.
 */
function changedStretch(old: string, code: string): { from: number; to: number; text: string } {
    const was = old.split('\n'), now = code.split('\n');
    let top = 0;
    while (top < was.length && top < now.length && was[top] === now[top]) top++;
    let bottom = 0;
    while (bottom < Math.min(was.length, now.length) - top
        && was[was.length - 1 - bottom] === now[now.length - 1 - bottom]) bottom++;

    const head = was.slice(0, top).reduce((n, line) => n + line.length + 1, 0);
    const tail = bottom === 0 ? 0 : was.slice(was.length - bottom).join('\n').length;
    let from = Math.min(head, old.length), to = old.length - tail;
    let text = code.slice(from, code.length - tail);
    if (to < from) to = from;

    const gone = old.slice(from, to);
    if (!gone.includes('\n') && !text.includes('\n')) {
        let same = 0;
        while (same < gone.length && same < text.length && gone[same] === text[same]) same++;
        let end = 0;
        while (end < gone.length - same && end < text.length - same
            && gone[gone.length - 1 - end] === text[text.length - 1 - end]) end++;
        from += same;
        to -= end;
        text = text.slice(same, text.length - end);
    }
    return { from, to, text };
}

/** How long a rabbit takes over one key: unhurried, a little uneven, slower after a word. */
function keystroke(typed: string): number {
    // ★ Made quicker twice by the user: a fifth ("just a smidge faster"), then 15% ("just a hair again").
    const pause = typed === '\n' ? 240 : /[ ,.!?]/.test(typed) ? 80 : 0;
    return 48 + Math.random() * 48 + pause;
}

/** A rabbit types `code` into the editor, retyping only the part that differs. */
async function write(who: Who, code: string): Promise<void> {
    const model = editor.getModel();
    if (!model) return;
    outputBox.replaceChildren();       // what the box said was about the program being replaced
    busy(who, true);
    const old = model.getValue(monaco.editor.EndOfLinePreference.LF);
    const { from, to } = changedStretch(old, code);
    let { text } = changedStretch(old, code);

    if (old.slice(from, to).includes('\n')) {
        // More than a line goes: selected, then deleted at once, the way a person clears a page.
        // Backspacing a whole joke a key at a time took ten seconds of watching.
        const range = monaco.Range.fromPositions(model.getPositionAt(from), model.getPositionAt(to));
        editor.setSelection(range);
        await sleep(500);
        speaker.key('sweep', 'rabbit');
        model.applyEdits([{ range, text: '' }]);
        editor.setPosition(model.getPositionAt(from));
        await sleep(250);
    } else {
        for (let at = to; at > from; at--) {        // delete the old stretch, from its end
            const start = model.getPositionAt(at - 1), end = model.getPositionAt(at);
            speaker.key('delete', 'rabbit');
            model.applyEdits([{ range: monaco.Range.fromPositions(start, end), text: '' }]);
            await sleep(55);
        }
    }
    if (from === to && text.endsWith('\n') && (from === 0 || old[from - 1] === '\n')) {
        // A whole new line above an old one: open the line first, then type into it. Typed
        // straight in, the new words ran into the old line until the last key (play-tested).
        const at = model.getPositionAt(from);
        speaker.key('enter', 'rabbit');
        model.applyEdits([{ range: monaco.Range.fromPositions(at, at), text: '\n' }]);
        text = text.slice(0, -1);
        await sleep(keystroke('\n'));
    }
    for (let i = 0; i < text.length; i++) {         // and type the new one
        const at = model.getPositionAt(from + i);
        speaker.key(keyFor(text[i]!), 'rabbit');
        model.applyEdits([{ range: monaco.Range.fromPositions(at, at), text: text[i]! }]);
        await sleep(keystroke(text[i]!));
    }
    busy(who, false);
}

/** How long the button stays down when a rabbit presses it, in milliseconds. */
const DIP = 180;

async function rabbitRun(who: Who): Promise<void> {
    busy(who, true);
    // Lit while the rabbit uses it, though still not the player's to press (play-tested: Hopper
    // pressed a button that looked switched off).
    runButton.classList.add('by-rabbit');
    await sleep(400);
    runButton.classList.add('pressed');
    speaker.run('rabbit', DIP);
    await sleep(DIP);
    runButton.classList.remove('pressed');
    busy(who, false);
    showAttempt(await attemptShowingWork(codeNow()));
    runButton.classList.remove('by-rabbit');
}

/** What the player's last `player-run` did. */
let lastRun: Attempt | null = null;

async function playerRun(step: Extract<Step, { kind: 'player-run' }>): Promise<void> {
    lightRun(true);
    const pressed = runPressed();
    if (step.nudge) void say(step.nudge);
    await pressed;
    lightRun(false);
    chain++;
    hideBubbles();
    lastRun = await attemptShowingWork(codeNow());
    showAttempt(lastRun);
}

function questionLine(text: string): HTMLElement {
    const question = document.createElement('p');
    question.className = 'question';
    question.innerHTML = inline(text);
    return question;
}

async function predict(step: Extract<Step, { kind: 'predict' }>, lesson: Lesson): Promise<void> {
    outputBox.replaceChildren();
    const question = questionLine(step.question ?? (step.asks === 'runs' ? 'Will it run?' : 'What will appear here?'));
    const choices = document.createElement('div');
    choices.className = 'choices';
    const buttons = step.options.map(option => {
        const button = document.createElement('button');
        button.type = 'button';
        // ★ Plain, every one, even an option that is code. The question is what will appear in
        // the OUTPUT BOX, which shows plain text, so every choice is shown the way it would land
        // there. Coloring only the code one would mark it as code, which is the very thing Beat 3's
        // third option asks the player to notice ("Close. That's the code.").
        button.innerHTML = inline(option);
        return button;
    });
    // ★ Shown in a new order each time. The lessons are written with the right answer first, and it
    // was first in 25 of 32 (audit, 2026-12-23), so the first button was nearly always right.
    // "Runs" and "Refused" keep their places.
    const shown = [...buttons];
    if (step.asks !== 'runs') {
        for (let i = shown.length - 1; i > 0; i--) {
            const j = Math.floor(Math.random() * (i + 1));
            [shown[i], shown[j]] = [shown[j]!, shown[i]!];
        }
    }
    choices.append(...shown);
    outputBox.append(question, choices);

    // ★ A choice can be changed until Run is pressed. Locked on the first click, a slip of the
    // mouse was a wrong answer (play-tested: "that doesn't feel fair").
    let chosen = 0;
    await new Promise<void>(resolve => buttons.forEach((button, i) => button.addEventListener('click', () => {
        chosen = i;
        buttons.forEach((other, j) => other.classList.toggle('chosen', j === i));
        resolve();
    })));

    // DESIGN.md: once they have answered, the Run button lights up and a rabbit nudges them to it.
    lightRun(true);
    const pressed = runPressed();
    if (step.nudge) void say(step.nudge);
    await pressed;
    buttons.forEach(button => { button.disabled = true; });
    lightRun(false);
    chain++;
    hideBubbles();

    showAttempt(await attemptShowingWork(codeNow(), false, step.typed), step.options[chosen]);
    if (step.then) await playSteps(step.then, lesson);
    characters.react(chosen === step.correct ? 'happy' : 'listen');
    await say([...(step.reactions[chosen] ?? []), ...step.after]);
}

/** One slot per line of output: the player types a guess in each, then Run shows the real ones. */
async function predictLines(step: Extract<Step, { kind: 'predict-lines' }>): Promise<void> {
    outputBox.replaceChildren();
    const grid = document.createElement('div');
    grid.className = 'slots';
    const slots = Array.from({ length: step.slots }, (_, i) => {
        const input = document.createElement('input');
        input.type = 'text';
        input.autocomplete = 'off';
        input.spellcheck = false;
        input.setAttribute('aria-label', `Line ${i + 1}`);
        const real = document.createElement('span');
        real.className = 'real';
        grid.append(input, real);
        return { input, real };
    });
    // Run stays dark until every slot has a guess; say so (play-tested: nothing said why).
    const question = questionLine(step.slots > 1
        ? 'What will appear here? Fill in every line, then press Run.'
        : 'What will appear here? Fill it in, then press Run.');
    outputBox.append(question, grid);

    const filled = () => slots.every(slot => slot.input.value.trim() !== '');
    slots.forEach(({ input }, i) => {
        input.addEventListener('input', () => lightRun(filled()));
        // Enter moves to the next slot, and on the last one presses Run.
        input.addEventListener('keydown', event => {
            if (event.key !== 'Enter') return;
            event.preventDefault();
            const next = slots[i + 1];
            if (next) next.input.focus();
            else if (filled()) runButton.click();
        });
    });
    lightRun(false);
    slots[0]?.input.focus();
    await runPressed();
    lightRun(false);
    chain++;
    hideBubbles();
    for (const { input } of slots) input.disabled = true;

    const attempt = await attemptShowingWork(codeNow(), true);
    if (attempt.outcome !== 'ran') {         // the lesson's own program; only a broken runtime gets here
        showAttempt(attempt);
        return;
    }
    const printed = outputLines(attempt.output);
    const said: Line[][] = [];
    slots.forEach(({ input, real }, i) => {
        const right = guessIsRight(input.value, printed[i] ?? '');
        real.textContent = right ? '✓' : '✗';
        real.classList.add(right ? 'right' : 'wrong');
        // A known slip has its own remark, in place of the slot's general one.
        const slip = step.slips?.find(s => s.slot === i && guessIsRight(input.value, s.guess));
        const reaction = slip?.lines ?? step.wrong[i];
        if (!right && reaction && !said.includes(reaction)) said.push(reaction);
    });
    // ★ Then the run itself, as the box shows any run: the question was what would appear HERE,
    // so what appeared is shown here, whole, under the guesses. Laid out as the multiple-choice
    // questions are ("You guessed:" / "It said:"). Play-tested: with each real line tucked beside
    // its guess, the box never showed the program's own output.
    question.className = 'faint';
    question.textContent = 'You guessed:';
    const ran = document.createElement('pre');
    ran.textContent = attempt.output || '(nothing)';
    outputBox.append(faint('It said:'), ran);
    characters.react(said.length === 0 ? 'happy' : 'listen');
    await say([...(said.length === 0 ? step.right : said.flat()), ...(step.after ?? [])]);
}

/**
 * The hint ladder (DESIGN.md): each rung is earned by an attempt since the last one, and the last
 * rung is the answer, to be typed by hand.
 */
class HintLadder {
    private used = 0;
    private attemptsSinceHint = 0;

    constructor(private readonly hints: Line[][]) {
        hintButton.hidden = hints.length === 0;
        hintButton.onclick = () => this.take();
        this.paint();
    }

    attempted(): void { this.attemptsSinceHint++; this.paint(); }

    /** A new rung is ready: one is left, and the player has tried since the last. */
    private get ready(): boolean { return this.used < this.hints.length && this.attemptsSinceHint > 0; }

    private take(): void {
        if (this.used === 0 && !this.ready) {
            // Nothing tried yet. Said, not a dark button (play-tested: a tester pressed Hint before
            // Run in five lessons, saw nothing happen, and reported the hints as broken).
            // Hopper, unless he has hopped off (lesson 4 sends him away for a while).
            void say([{ who: rabbits.hopper.hidden ? 'grace' : 'hopper', text: "Try it first! Press Run, and if it goes wrong, I'll help." }]);
            return;
        }
        if (!this.ready) {
            // ★ No new rung yet: the last one again, so a hint read too fast is not lost.
            const last = this.hints[this.used - 1];
            if (last) void say(last);
            return;
        }
        const rung = this.hints[this.used]!;
        this.used++;
        this.attemptsSinceHint = 0;
        this.paint();
        void say(rung);
    }

    private paint(): void {
        hintButton.disabled = false;
        hintButton.title = this.ready || this.used === 0 ? '' : 'Hear the last hint again';
    }

    close(): void { hintButton.hidden = true; hintButton.onclick = null; }
}

/**
 * Run attempts until one counts as done. `codeNow` reads the player's program; `step` holds
 * everything the step prepared. Shared by exercises and Parsons problems.
 */
async function untilDone(
    codeNow: () => string,
    step: { done: (attempt: Attempt) => boolean; reactions: Reaction[]; hints: Line[][]; overRuns?: string[]; tries?: (string | null)[] },
    restore: (code: string) => void,
): Promise<void> {
    const ladder = new HintLadder(step.hints);
    let lastWithCode = codeNow();
    // Only in an exercise that goes over several Runs: which one this is, and the last a night came before.
    const { overRuns } = step;
    let run = 1, slept = 1;
    const nameRun = (label: string): void => {
        if (overRuns) whichRun = { label, name: overRuns[run - 1] ?? '', last: overRuns.at(-1) ?? '' };
    };
    if (overRuns) {
        await clearFiles();
        nameRun('Next Run:');
        outputBox.replaceChildren();
        showGoal();
    }
    lightRun(true);
    try {
        for (;;) {
            await runPressed();
            chain++;
            hideBubbles();
            runButton.disabled = true;
            nameRun('This Run:');
            if (run > slept) {
                // Yesterday's answer goes first: today's can be the same words, and would look like nothing had happened.
                outputBox.replaceChildren();
                showGoal();
                await characters.night();
                slept = run;
            }
            // The program in the pane stays the one that is running, however long it waits for an answer.
            if (typing) editor.updateOptions({ readOnly: true });
            const attempt: Attempt = { ...await attemptShowingWork(codeNow()), ...(overRuns ? { run } : {}) };
            showAttempt(attempt);
            // It asked, and was answered: how does it do with other answers?
            if (step.tries && attempt.outcome === 'ran' && attempt.typed) {
                attempt.tries = [];
                for (const answer of step.tries) attempt.tries.push(await runtime.runWith(attempt.code, answer));
            }
            runButton.disabled = false;
            if (typing) editor.updateOptions({ readOnly: false });
            ladder.attempted();
            if (attempt.code.trim() !== '') lastWithCode = attempt.code;

            const { reaction, done } = respond(step, attempt);
            characters.react(done ? 'happy' : 'listen');
            if (done) {
                if (reaction) await say(reaction.lines);
                return;
            }
            if (overRuns) {
                run = runAfter(run, attempt, reaction);
                if (run === 1) { slept = 1; await clearFiles(); }
                nameRun('Next Run:');
                showAttempt(attempt);
            }
            const back = lastWithCode;
            void say(reaction?.lines ?? FALLBACK[attempt.outcome], reaction?.offerRestore
                ? { offer: { label: 'Yes, put it back', act: () => restore(back) } }
                : {});
        }
    } finally {
        whichRun = null;
        lightRun(false);
        ladder.close();
    }
}

async function exercise(step: Extract<Step, { kind: 'exercise' }>): Promise<void> {
    if (step.start !== undefined) setCode(step.start);
    goal = step.goal ?? null;
    task = step.task ?? null;
    goalSays = step.goalSays ?? null;
    if (goal || task) { outputBox.replaceChildren(); showGoal(); }
    setTyping(true);
    try {
        await untilDone(codeNow, step,
            code => { setCode(code); editor.focus(); });
    } finally {
        goal = null;
        task = null;
        goalSays = null;
    }
    setTyping(false);
    await say(step.success);
}

/** Tiles in the editor's place, to drag (or move with the arrows) into order. */
/** How long one line takes to fly into the editor, lie there crooked, and straighten up. */
const FLIGHT_MS = 1550;

/**
 * A rabbit carries lines over on slips of paper, and trips and drops them into the editor as tiles,
 * or throws them there. One that trips has just written them itself. `show` puts the tiles on the
 * page. A click or Enter skips to the end of it.
 */
async function bring(who: 'hopper' | 'grace', how: 'tripped' | 'thrown', slips: number, show: () => void): Promise<void> {
    let skipped = false, skip = () => { };
    const skipping = new Promise<void>(resolve => { skip = () => { skipped = true; resolve(); }; });
    const unless = (what: Promise<unknown>) => skipped ? Promise.resolve() : Promise.race([what, skipping]);
    advance = skip;
    stage.classList.add('waiting');

    speaker.key('sweep', 'rabbit');
    setCode('');
    await unless(sleep(350));
    busy(who, true);
    for (let i = 1; i <= slips && !skipped; i++) {
        for (let k = 0; how === 'tripped' && k < 4 && !skipped; k++) { speaker.key(k === 2 ? 'space' : 'letter', 'rabbit'); await unless(sleep(65)); }
        speaker.key('enter', 'rabbit');
        characters.pile(who, i);
        await unless(sleep(90));
    }
    busy(who, false);
    await unless(sleep(250));
    await unless(characters.unload(who, how));
    if (!skipped && how === 'thrown') speaker.key('sweep', 'rabbit');
    else if (!skipped) {
        speaker.key('thud', 'rabbit');
        speaker.letter(who, 'o', 8);
        characters.react('startled', who === 'hopper' ? 'grace' : 'hopper');
    }
    show();
    if (!skipped) {
        const from = characters.whereabouts(who);
        tilesList.classList.add('spilling');
        const flights = [...tilesList.children].map((tile, i) => {
            const { left, top, width, height } = tile.getBoundingClientRect();
            const x = from.x - left - width / 2, y = from.y - top - height / 2, tilt = (i % 2 ? 1 : -1) * (2 + i % 3);
            const flight = tile.animate([
                { transform: `translate(${x}px, ${y}px) rotate(${tilt * 20}deg) scale(0.15)`, opacity: 0 },
                { transform: `translate(${x * 0.5}px, ${y * 0.35 - 90}px) rotate(${tilt * 9}deg) scale(0.7)`, opacity: 1, offset: 0.36, easing: 'ease-in' },
                { transform: `translate(${tilt * 5}px, 0) rotate(${tilt}deg)`, offset: 0.54 },
                { transform: `translate(${tilt * 5}px, 0) rotate(${tilt}deg)`, offset: 0.88, easing: 'ease-in-out' },
                { transform: 'none' },
            ], { duration: FLIGHT_MS, delay: i * 110, easing: 'ease-out', fill: 'backwards' });
            setTimeout(() => { if (!skipped) speaker.key('enter', 'rabbit'); }, i * 110 + FLIGHT_MS * 0.54);
            if (how === 'thrown') setTimeout(() => { if (!skipped) characters.pile(who, slips - 1 - i); }, i * 90);
            return flight;
        });
        await unless(Promise.all(flights.map(flight => flight.finished)));
        for (const flight of flights) flight.cancel();
        tilesList.classList.remove('spilling');
        await unless(characters.goHome(who));
    }
    if (skipped) characters.recover(who);
    if (advance === skip) { advance = null; stage.classList.remove('waiting'); }
}

async function parsons(step: Extract<Step, { kind: 'parsons' }>): Promise<void> {
    const order = [...step.tiles];
    let dragging: number | null = null;

    const paint = () => {
        tilesList.replaceChildren(...order.map((text, i) => {
            const tile = document.createElement('li');
            tile.className = 'tile';
            tile.draggable = true;
            const code = document.createElement('code');
            code.textContent = text;
            colorAsCode(code);
            const up = document.createElement('button');
            up.type = 'button'; up.textContent = '▲'; up.disabled = i === 0;
            up.setAttribute('aria-label', 'Move up');
            up.addEventListener('click', () => move(i, i - 1));
            const down = document.createElement('button');
            down.type = 'button'; down.textContent = '▼'; down.disabled = i === order.length - 1;
            down.setAttribute('aria-label', 'Move down');
            down.addEventListener('click', () => move(i, i + 1));
            tile.append(code, up, down);
            tile.addEventListener('dragstart', () => { dragging = i; tile.classList.add('dragging'); });
            tile.addEventListener('dragend', () => { dragging = null; tile.classList.remove('dragging'); });
            tile.addEventListener('dragover', event => event.preventDefault());
            tile.addEventListener('drop', event => {
                event.preventDefault();
                if (dragging !== null) move(dragging, i);
            });
            return tile;
        }));
    };
    const move = (from: number, to: number) => {
        if (to < 0 || to >= order.length) return;
        const [tile] = order.splice(from, 1);
        order.splice(to, 0, tile!);
        paint();
    };

    outputBox.replaceChildren();
    const show = () => {
        editorHost.hidden = true;
        tilesList.hidden = false;
        document.body.classList.add('sorting');
        paint();
    };
    if (step.brought && !stillness.matches) await bring(step.brought.by, step.brought.how, step.tiles.length, show);
    else show();
    await say(step.intro);
    await untilDone(() => order.join('\n'), step, () => { });
    tilesList.hidden = true;
    editorHost.hidden = false;
    document.body.classList.remove('sorting');
    // ⚠ Shown FIRST, then filled, then colored all at once. Filled while hidden, Monaco colored
    // only the lines it had been shown and left the rest to an idle pass that never came: the
    // joke came back with two lines colored and three plain. The playground's own trap, met again.
    setCode(order.join('\n'));
    const model = editor.getModel();
    if (model) tokenizeEverythingNow(model);
    await say(step.success);
}

/** A rabbit arrives. One already here stays put: a lesson that follows on finds them waiting. */
async function enter(who: Who): Promise<void> {
    const rabbit = rabbits[who];
    if (!rabbit.hidden) return;
    rabbit.hidden = false;
    stageFits();
    await characters.enter(who);
}

/** A rabbit dashes off the edge of the screen; `enter` brings it back. */
async function leave(who: Who): Promise<void> {
    const rabbit = rabbits[who];
    if (rabbit.hidden) return;
    bubbleOf(who).hidden = true;
    await characters.leave(who);
    rabbit.hidden = true;
    stageFits();
}

async function play(lesson: Lesson): Promise<void> {
    element('lesson-title').textContent = headingOf(lesson);
    // A new lesson starts on a clean page, not on the last lesson's program (play-tested).
    setCode('');
    outputBox.replaceChildren();
    await playSteps(lesson.steps, lesson);
}

async function playSteps(steps: Step[], lesson: Lesson): Promise<void> {
    for (const [i, step] of steps.entries()) {
        switch (step.kind) {
            case 'enter': await enter(step.who); break;
            case 'leave': await leave(step.who); break;
            case 'say': {
                const next = steps[i + 1];
                // ★ The bubbles that set a task do not hold it up: the editor opens while they are
                // still showing, clicking through them is optional, and Run clears what is left.
                // The task panel keeps the instruction (play-tested by every player, three times:
                // "Your turn!" said to type, and the editor stayed shut for two more bubbles).
                // Not before tiles that are carried in: that is a scene of its own, and starts once the talk is over.
                if (next?.kind === 'exercise' || (next?.kind === 'parsons' && !next.brought)) void say(step.lines);
                else await say(step.lines);
                break;
            }
            case 'write': await write(step.who, step.append
                ? `${codeNow().trimEnd()}\n${step.code}`
                : step.code); break;
            case 'rabbit-run': await rabbitRun(step.who); break;
            case 'player-run': await playerRun(step); break;
            case 'predict': await predict(step, lesson); break;
            case 'predict-lines': await predictLines(step); break;
            case 'exercise': await exercise(step); break;
            case 'parsons': await parsons(step); break;
            case 'find': guide.find(step.entries); break;
            case 'rest': characters.rest(); await sleep(stillness.matches ? 600 : 2600); break;
            case 'ground': await characters.ground(step.scene); break;
            case 'to-gate': await characters.toGate(step.who); break;
            case 'open-gate': await characters.openGate(); break;
            case 'through': await characters.through(); break;
            case 'nibble': await characters.nibble(); break;
            case 'carrots': characters.plant(step.pulled); break;
            case 'bite': await characters.bite(step.times, () => speaker.key('delete', 'rabbit')); break;
            case 'sign': await characters.sign(step.is, () => speaker.key(step.is === 'bitten' ? 'delete' : 'sweep', 'rabbit')); break;
            case 'pull': speaker.key('sweep', 'rabbit'); await characters.pull(); break;
            case 'rustle':
                speaker.key('sweep', 'rabbit');
                setTimeout(() => speaker.key('sweep', 'rabbit'), 260);
                await characters.rustle();
                break;
            case 'rain': await characters.rain(); break;
            case 'turnip': characters.turnip(); break;
            case 'heave': await characters.heave(() => speaker.key('sweep', 'rabbit')); break;
            case 'night': await characters.night(); break;
            case 'strawberries': characters.strawberries(step.are); break;
            case 'lettuces': characters.lettuces(); break;
            case 'basket': characters.basket(step.here); break;
            case 'raspberries': characters.raspberries(); break;
            case 'count': await characters.countBerries(step.bushes); break;
            case 'tidy': await characters.tidy(step.pile, step.kept ?? 0, () => speaker.key('delete', 'rabbit')); break;
            case 'sluice': characters.sluice(); break;
            case 'float': await characters.float(step.things, step.caught, step.closed ?? false, () => speaker.key('delete', 'rabbit')); break;
            case 'taste': await characters.taste(() => speaker.key('delete', 'rabbit')); break;
            case 'either': await playSteps(lastRun && step.when(lastRun) ? step.then : step.otherwise, lesson); break;
            case 'feast': await characters.feast(() => speaker.key('delete', 'rabbit'), lastRun ? step.heads?.(lastRun) : undefined); break;
            case 'map':
                markDone(storage, placeOf(lesson));
                await gardenMap.open();
                break;
            case 'end':
                markDone(storage, placeOf(lesson));
                await ending(step.text, LESSONS[LESSONS.indexOf(lesson) + 1]);
                break;
        }
    }
}

const LESSONS: Lesson[] = [lesson1, lesson2, lesson3, lesson4, lesson5, lesson6, lesson7, lesson8, lesson9];
/** The garden's lessons, in no order: each is reached from the map. A place with none says it isn't written. */
const GARDEN: Lesson[] = [objects, methods, records, text, maps, unions, books, failure, modules, files, input, rabbitsLesson, tasks, channels];

/**
 * The end of a lesson. With a lesson after it, a button goes on to it, and this resolves when it is
 * pressed; after the last lesson it never does.
 */
function ending(text: string, next: Lesson | undefined): Promise<void> {
    const box = element('ending');
    const line = document.createElement('p');
    line.textContent = text;
    box.replaceChildren(line);
    box.hidden = false;
    if (!next) return new Promise(() => { });
    const button = document.createElement('button');
    button.type = 'button';
    button.textContent = `On to ${next.number === undefined ? next.title : `lesson ${next.number}`}`;
    box.append(button);
    button.focus();
    return new Promise(resolve => button.addEventListener('click', () => { box.hidden = true; resolve(); }, { once: true }));
}

/**
 * A start screen, so that the first words are heard: a browser allows no sound before the player has
 * pressed something, and Hopper's first line was always silent (play-tested). Passed over when there
 * is nothing to wait for: sound turned off, or a browser that already allows it.
 */
async function begin(lesson: Lesson): Promise<void> {
    if (!await speaker.heldBack()) return;
    const box = element('ending');
    const line = document.createElement('p');
    line.textContent = headingOf(lesson);
    const button = document.createElement('button');
    button.type = 'button';
    button.textContent = 'Start';
    box.replaceChildren(line, button);
    box.hidden = false;
    button.focus();
    await new Promise(resolve => box.addEventListener('click', resolve, { once: true }));
    box.hidden = true;
}

/**
 * The Field Guide's entries from every lesson already done, the garden's included: the map's record
 * says which. A page load starts the guide empty, and the garden's entries used to stay lost.
 */
function rememberFound(): void {
    const done = doneSoFar(storage);
    for (const lesson of [...LESSONS, ...GARDEN]) {
        if (!done.has(placeOf(lesson))) continue;
        for (const step of lesson.steps) if (step.kind === 'find') guide.find(step.entries, true);
    }
}

/** Plays from lesson `number` to the end: the one the address names (`?lesson=2`), or the first not done yet. */
async function playFrom(number: number): Promise<void> {
    rememberFound();
    const first = Math.max(0, LESSONS.findIndex(lesson => lesson.number === number));
    // Whoever starts further on has met what the lessons before it teach, and been where they go.
    for (const lesson of LESSONS.slice(0, first)) {
        for (const step of lesson.steps) if (step.kind === 'find') guide.find(step.entries, true);
        markDone(storage, placeOf(lesson));
    }
    await begin(LESSONS[first]!);
    for (const lesson of LESSONS.slice(first)) {
        // So a reload comes back to the lesson the player is on.
        const address = new URL(location.href);
        address.searchParams.set('lesson', String(lesson.number));
        history.replaceState(null, '', address);
        await play(lesson);
    }
}

/**
 * Plays a garden place (`?at=things`) on its own: the map comes up at its end, and the player picks
 * where next. To be in the garden is to have come the whole way here.
 */
async function playAt(lesson: Lesson): Promise<void> {
    rememberFound();
    for (const before of LESSONS) {
        for (const step of before.steps) if (step.kind === 'find') guide.find(step.entries, true);
        markDone(storage, placeOf(before));
    }
    await begin(lesson);
    await play(lesson);
}

/** Back in the garden, with the map open: nobody who has come the whole way starts over at lesson 1. */
async function comeBack(): Promise<void> {
    rememberFound();
    element('lesson-title').textContent = 'The garden';
    await characters.ground('garden');
    await Promise.all([enter('hopper'), enter('grace')]);
    await gardenMap.open();
}

const asked = new URLSearchParams(location.search);
const garden = GARDEN.find(lesson => lesson.place === asked.get('at'));
const goOn = asked.has('lesson') ? Number(asked.get('lesson')) : whereToGoOn(doneSoFar(storage), LESSONS.map(lesson => lesson.number!));
(garden ? playAt(garden) : goOn === 'garden' ? comeBack() : playFrom(goOn))
    .catch(e => console.error('the lesson stopped:', e));
