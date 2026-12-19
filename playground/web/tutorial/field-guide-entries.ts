// The Field Guide's entries: what a player has met so far, as a dictionary that reveals itself
// (tutorial/DESIGN.md, "The Field Guide"). DATA, like a lesson: no browser code, so the test can
// run every example and check that each entry is found exactly once.
//
// ★ The guide has its own voice: what a thing IS, short and plain. Nobody speaks in it, and it
// never gives away a question a lesson has yet to ask.

export interface Entry {
    id: string;
    name: string;
    /** The mark itself, for an entry about one: `.` or `{ }`. */
    mark?: string;
    /** What sort of thing it is, in a word. */
    kind: 'instruction' | 'mark' | 'rule' | 'value';
    /** What it is, in a sentence or three. Takes the bubbles' little markdown. */
    means: string;
    example: {
        code: string;
        /** What it prints, line for line. The test runs it. */
        says: string[];
    };
    /** Its page of the reference (docs/reference/<page>.md), where one covers it. */
    page?: string;
}

/** In the order they are found, which is the order they are numbered. */
export const ENTRIES = [
    // ── Lesson 1 ────────────────────────────────────────────────────────────────────────
    {
        id: 'state', name: 'State', kind: 'instruction',
        means: 'Says a value in the output box. Each one gets a line of its own.',
        example: { code: 'State "Good morning!".', says: ['Good morning!'] },
        page: 'state',
    },
    {
        id: 'quote-marks', name: 'Quote marks', mark: '" "', kind: 'mark',
        means: 'Enclose words to say. What is between them is said exactly as written. The marks themselves are never said.',
        example: { code: 'State "Crunchy carrots!".', says: ['Crunchy carrots!'] },
        page: 'text',
    },
    {
        id: 'period', name: 'Period', mark: '.', kind: 'mark',
        means: 'Ends an instruction. No instruction is complete without one.',
        example: { code: 'State "Time for a nap!".', says: ['Time for a nap!'] },
    },
    {
        id: 'order', name: 'Order', kind: 'rule',
        means: 'Instructions run from top to bottom, one at a time.',
        example: { code: 'State "First!".\nState "Second!".', says: ['First!', 'Second!'] },
    },
    // ── Lesson 2 ────────────────────────────────────────────────────────────────────────
    {
        id: 'number', name: 'Number', kind: 'value',
        means: 'Written in digits, without quote marks. Can be added, taken away, multiplied and divided.',
        example: { code: 'State 20.', says: ['20'] },
        page: 'number',
    },
    {
        id: 'math-signs', name: 'Math signs', mark: '+ - * /', kind: 'mark',
        means: 'Add, take away, multiply, divide. The answer is worked out before it is said.',
        example: { code: 'State 10 / 4.', says: ['2.5'] },
        page: 'arithmetic',
    },
    {
        id: 'text', name: 'Text', kind: 'value',
        means: "Anything in quote marks. Digits in quote marks are text too, and text can't be used in math.",
        example: { code: 'State "5 * 4".', says: ['5 * 4'] },
        page: 'text',
    },
    // ── Lesson 3 ────────────────────────────────────────────────────────────────────────
    {
        // ★ Not here: that a name can be defined only once. Lesson 3 ends by asking exactly that.
        id: 'define', name: 'Define', kind: 'instruction',
        means: 'Keeps a value under a name, called a **variable**. A name starts with a small letter and has no spaces.',
        example: { code: 'Define carrots as 6 * 3.\nState carrots + 2.', says: ['20'] },
        page: 'define',
    },
    {
        id: 'hole', name: 'Hole', mark: '{ }', kind: 'mark',
        means: 'A place in text for a value. Curly brackets mark it, and what is inside is worked out when the text is said.',
        example: { code: 'Define carrots as 18.\nState "We have {carrots} carrots.".', says: ['We have 18 carrots.'] },
        page: 'holes-in-text',
    },
] as const satisfies readonly Entry[];

/** An entry's name in a lesson's `find` step: a misspelled one does not compile. */
export type EntryId = (typeof ENTRIES)[number]['id'];
