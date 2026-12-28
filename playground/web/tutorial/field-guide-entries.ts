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
        means: 'Makes a **variable**: a value with a name. The name starts with a small letter and has no spaces.',
        example: { code: 'Define carrots as 6 * 3.\nState carrots + 2.', says: ['20'] },
        page: 'define',
    },
    {
        id: 'hole', name: 'Hole', mark: '{ }', kind: 'mark',
        means: 'A place in text for a value. Curly brackets mark it, and what is inside is worked out when the text is said.',
        example: { code: 'Define carrots as 18.\nState "We have {carrots} carrots.".', says: ['We have 18 carrots.'] },
        page: 'holes-in-text',
    },
    // ── Lesson 4 ────────────────────────────────────────────────────────────────────────
    {
        id: 'becomes', name: 'Becomes', kind: 'instruction',
        means: 'Gives a variable a new value, from that line down. The right side is worked out first, so it can use the old value. `Define` is only for the first time.',
        example: { code: 'Define carrots as 5.\nThe carrots becomes carrots - 1.\nState carrots.', says: ['4'] },
        page: 'becomes',
    },
    // ── Lesson 5 ────────────────────────────────────────────────────────────────────────
    {
        id: 'question', name: 'Question', kind: 'value',
        means: 'Compares two values, with `is`, `is greater than` or `is less than`. The signs `>` and `<` work too.',
        example: { code: 'State 7 is greater than 4.', says: ['true'] },
        page: 'comparison',
    },
    {
        id: 'fact', name: 'Fact', kind: 'value',
        means: 'The answer to a question: `true` or `false`. There are no others.',
        example: { code: 'Define sunny as 2 is 3.\nState sunny.', says: ['false'] },
        page: 'fact',
    },
    {
        id: 'if', name: 'If', kind: 'instruction',
        means: 'Asks a question. When the answer is true, the rest is done. When it is false, the rest is skipped.',
        example: { code: 'Define carrots as 2.\nIf carrots is 2, state "Two left!".\nIf carrots is 9, state "So many!".', says: ['Two left!'] },
        page: 'if',
    },
    {
        id: 'otherwise', name: 'Otherwise', kind: 'instruction',
        means: 'Comes straight after an `If`. Done only when the `If` was skipped.',
        example: { code: 'Define carrots as 2.\nIf carrots is 9, state "So many!".\nOtherwise, state "Not so many.".', says: ['Not so many.'] },
        page: 'if',
    },
    {
        id: 'block', name: 'Block', mark: ': Done.', kind: 'mark',
        means: 'Holds any number of instructions together. A colon opens it, and `Done.` closes it.',
        example: { code: 'Define carrots as 2.\nIf carrots is 2:\n    State "One for now.".\n    State "One for later.".\nDone.', says: ['One for now.', 'One for later.'] },
    },
    // ── Lesson 6 ────────────────────────────────────────────────────────────────────────
    {
        id: 'while', name: 'While', kind: 'instruction',
        means: 'Repeats a block for as long as its question is true. It asks before each time round, so the block may never run at all.',
        example: { code: 'Define carrots as 3.\nWhile carrots is greater than 0, repeat:\n    State "Munch!".\n    The carrots becomes carrots - 1.\nDone.', says: ['Munch!', 'Munch!', 'Munch!'] },
        page: 'while',
    },
    {
        id: 'repeat-until', name: 'Repeat until', kind: 'instruction',
        means: 'Repeats a block until its question is true. It asks after each time round, so the block always runs at least once. `until` closes it, in place of `Done.`',
        example: { code: 'Define naps as 0.\nRepeat:\n    The naps becomes naps + 1.\n    State "Nap {naps}.".\nuntil naps is 2.', says: ['Nap 1.', 'Nap 2.'] },
        page: 'repeat-until',
    },
    // ── Lesson 7 ────────────────────────────────────────────────────────────────────────
    {
        id: 'series', name: 'Series', kind: 'value',
        means: 'A list of things, kept together in order. Round brackets hold them, with a comma between each.',
        example: { code: 'Define snacks as a series with ("clover", "carrot", "dandelion").\nState snacks.', says: ['(clover, carrot, dandelion)'] },
        page: 'series',
    },
    {
        id: 'place', name: 'Place', kind: 'value',
        means: "One thing from a series, picked by where it stands: `the first of`, `the second of`, `the last of`. Counting starts at one. Asking for a place that isn't there stops the program.",
        example: { code: 'Define snacks as a series with ("clover", "carrot", "dandelion").\nState the last of snacks.', says: ['dandelion'] },
        page: 'series',
    },
    {
        id: 'for-each', name: 'For each', kind: 'instruction',
        means: 'Repeats a block once for every thing in a series, in order. Each time round, the variable holds the next one.',
        example: { code: 'Define snacks as a series with ("clover", "carrot", "dandelion").\nFor each snack in snacks, repeat:\n    State "One {snack}, please.".\nDone.', says: ['One clover, please.', 'One carrot, please.', 'One dandelion, please.'] },
        page: 'for-each',
    },
    // ── Lesson 8 ────────────────────────────────────────────────────────────────────────
    {
        id: 'bind', name: 'Bind', kind: 'instruction',
        means: 'Makes a **function**: a block with a name of its own. The word after `Bind` is the kind of value it gives back. Nothing inside runs until the function is cast.',
        example: { code: 'Bind number to double, given (the number carrots):\n    Return carrots * 2.\nDone.\nState cast double on (4).', says: ['8'] },
        page: 'bind',
    },
    {
        id: 'given', name: 'Given', kind: 'mark',
        means: 'Lists what a function needs, in round brackets. Each thing has a kind and a name, and the name is used inside.',
        example: { code: 'Bind number to share, given (the number carrots, the number rabbits):\n    Return carrots / rabbits.\nDone.\nState cast share on (12, 3).', says: ['4'] },
        page: 'bind',
    },
    {
        id: 'cast', name: 'Cast', kind: 'instruction',
        means: 'Runs a function. What it needs goes after `on`, in round brackets. It can be cast again and again, with different values.',
        example: { code: 'Bind number to double, given (the number carrots):\n    Return carrots * 2.\nDone.\nState cast double on (4).\nState cast double on (10).', says: ['8', '20'] },
        page: 'cast',
    },
    {
        id: 'return', name: 'Return', kind: 'instruction',
        means: 'Gives a value back and leaves the function at once. Nothing after it is done.',
        example: { code: 'Bind text to weather, given (the number clouds):\n    If clouds is 0, return "Sunny!".\n    Return "Cloudy.".\nDone.\nState cast weather on (0).', says: ['Sunny!'] },
        page: 'return',
    },
    // ── Lesson 9 ────────────────────────────────────────────────────────────────────────
    {
        id: 'void', name: 'Void', kind: 'value',
        means: 'Nothing. A function that gives nothing back is a `void` function, and is cast on a line of its own.',
        example: { code: 'Bind void to wave, given (the text name):\n    State "Bye, {name}!".\nDone.\nCast wave on ("Clover").', says: ['Bye, Clover!'] },
        page: 'bind',
    },
    {
        id: 'voidable', name: 'Voidable', kind: 'value',
        means: 'A value that may be there or may be nothing. `voidable text` is text, or `void`.',
        example: { code: 'Bind voidable text to find-snack, given (the number carrots):\n    If carrots is greater than 0, return "A carrot!".\n    Return void.\nDone.\nState cast find-snack on (0).', says: ['void'] },
        page: 'voidable',
    },
    {
        id: 'but-void-is', name: 'But void is', kind: 'instruction',
        means: 'Says what to use in place of nothing. When there is a value, the value is used.',
        example: { code: 'Bind voidable text to find-snack, given (the number carrots):\n    If carrots is greater than 0, return "A carrot!".\n    Return void.\nDone.\nState cast find-snack on (0) but void is "Grass, then.".', says: ['Grass, then.'] },
        page: 'but-void-is',
    },
    // ── Objects (the garden) ────────────────────────────────────────────────────────────
    {
        id: 'object', name: 'Object', kind: 'value',
        means: 'A kind of thing described in a program, and everything each one has. `Define object` describes it, and `a new` makes one.',
        example: { code: 'Define object leaf with (the text color).\nDefine oak as a new leaf { the color "green" }.\nState oak.', says: ['leaf(color: green)'] },
        page: 'object',
    },
    {
        id: 'field', name: 'Field', kind: 'value',
        means: "One of the things an object has. You read it with `'s`, and it can become something new. Every field is filled in when an object is made.",
        example: { code: 'Define object leaf with (the text color).\nDefine oak as a new leaf { the color "green" }.\nThe oak\'s color becomes "brown".\nState oak\'s color.', says: ['brown'] },
        page: 'define-object',
    },
    // ── Records (the garden) ────────────────────────────────────────────────────────────
    // ★ Numbered after Objects and before Methods: Records is as near Void on the map as Objects is,
    // and Methods is a step further. The test puts them in that order.
    {
        id: 'record', name: 'Record', kind: 'value',
        means: 'A few things kept together, each with its own label. `a record with (…)` makes one, and `the … of` reads a part of it.',
        example: { code: 'Define spot as a record with (the row 2, the hops 7).\nState the hops of spot.', says: ['7'] },
        page: 'record',
    },
    {
        id: 'copy', name: 'Copy', kind: 'rule',
        means: 'Storing a record makes a copy. Each copy is its own: changing one leaves the other alone.',
        example: { code: 'Define spot as a record with (the row 2, the hops 7).\nDefine other as spot.\nThe hops of other becomes 1.\nState the hops of spot.', says: ['7'] },
        page: 'record',
    },
    // ── Text (the garden) ───────────────────────────────────────────────────────────────
    {
        id: 'split-by', name: 'Split by', kind: 'instruction',
        means: 'Cuts a text everywhere another text appears in it, and gives the pieces as a series.',
        example: { code: 'For each crop in "beans,peas" split by ",", repeat:\n    State crop.\nDone.', says: ['beans', 'peas'] },
        page: 'text-operations',
    },
    {
        id: 'joined-to', name: 'Joined to', kind: 'instruction',
        means: 'Puts two texts together, end to end. It adds nothing between them, not even a space.',
        example: { code: 'State "clover" joined to "leaf".', says: ['cloverleaf'] },
        page: 'text-operations',
    },
    // ── Books (the garden) ──────────────────────────────────────────────────────────────
    {
        id: 'math-book', name: 'Math', kind: 'value',
        means: 'A book of number work. `ceiling` goes up to the next whole number, `floor` goes down, and `round` goes to the nearest. It has square roots and powers too.',
        example: { code: "Pull a book on math.\n    State math's floor of (7 / 2).\n    State math's ceiling of (7 / 2).\nDone.", says: ['3', '4'] },
        page: 'math',
    },
    {
        id: 'pull-a-book', name: 'Pull a book', kind: 'instruction',
        means: 'Opens a book: a set of tools already written. What it has can be used until its `Done.`, by the name of the book and `\'s`. Other books are about chance, collections, and more.',
        example: { code: "Pull a book on math.\n    State math's round of (9.2).\nDone.", says: ['9'] },
        page: 'pull',
    },
    // ── Failure (the garden) ────────────────────────────────────────────────────────────
    {
        id: 'failure', name: 'Failure', kind: 'value',
        means: 'What a function gives back when it could not do its job, with the reason in words. `number or failure` says a function may give one back, and `return a failure` does it.',
        example: { code: 'Bind number or failure to share, given (the number carrots):\n    If carrots is 0, return a failure "none left".\n    Return carrots / 2.\nDone.\nState cast share on (6) but on failure 0.', says: ['3'] },
        page: 'failure',
    },
    {
        id: 'but-on-failure', name: 'But on failure', kind: 'instruction',
        means: 'Gives a value to use in place of a failure. The reason is lost.',
        example: { code: 'Bind number or failure to share, given (the number carrots):\n    If carrots is 0, return a failure "none left".\n    Return carrots / 2.\nDone.\nState cast share on (0) but on failure 0.', says: ['0'] },
        page: 'but-on-failure',
    },
    {
        id: 'try', name: 'Try', kind: 'instruction',
        means: 'Does what is in its block. If something there fails, the rest of the block is skipped, and `In case of failure:` is done instead. In there, `the message of the failure` is the reason.',
        example: { code: 'Bind number or failure to share, given (the number carrots):\n    If carrots is 0, return a failure "none left".\n    Return carrots / 2.\nDone.\nTry to:\n    State cast share on (0).\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.', says: ['none left'] },
        page: 'try',
    },
    // ── Maps (the garden) ───────────────────────────────────────────────────────────────
    {
        id: 'map', name: 'Map', kind: 'value',
        means: 'Things kept in pairs: a **key**, and what is kept under it. `a map with (…)` makes one, and `the entry for … in` looks a key up.',
        example: { code: 'Define homes as a map with ("frog" : "the pond", "mole" : "a tunnel").\nState the entry for "mole" in homes.', says: ['a tunnel'] },
        page: 'map',
    },
    {
        id: 'entry', name: 'Entry', kind: 'value',
        means: 'What a map keeps under a key. It is voidable, because the key may not be there. `becomes` gives a key a new entry, or adds the key.',
        example: { code: 'Define homes as a map with ("frog" : "the pond", "mole" : "a tunnel").\nIn homes, the entry for "owl" becomes "the old tree".\nState the entry for "owl" in homes.\nState the entry for "fish" in homes but void is "who knows?".', says: ['the old tree', 'who knows?'] },
        page: 'map',
    },
    // ── Methods (the garden) ────────────────────────────────────────────────────────────
    {
        id: 'method', name: 'Method', kind: 'instruction',
        means: "A function written inside an object, and cast on one of them. `cast maria's croak` casts the `croak` of `maria`.",
        example: { code: 'Define object frog with (the text name):\n    Bind text to croak:\n        Return "{one\'s name} says ribbit.".\n    Done.\nDone.\nDefine maria as a new frog { the name "Maria" }.\nState cast maria\'s croak.', says: ['Maria says ribbit.'] },
        page: 'methods',
    },
    {
        id: 'one', name: 'One', kind: 'value',
        means: "Inside a method, the object it was cast on. A change to `one's` field changes that object.",
        example: { code: 'Define object pond with (the number lilies):\n    Bind void to grow:\n        One\'s lilies becomes one\'s lilies + 1.\n    Done.\nDone.\nDefine home as a new pond { the lilies 3 }.\nCast home\'s grow.\nState home\'s lilies.', says: ['4'] },
        page: 'methods',
    },
    // ── Modules (the garden) ────────────────────────────────────────────────────────────
    {
        id: 'module', name: 'Module', kind: 'value',
        means: 'A part of a program, with a name of its own. It is an object with no fields, and `with module` after its name. What is inside belongs to it, so two modules can each have a function with the same name.',
        example: { code: 'Define object owl with module:\n    Bind text to song, "Hoo!".\nDone.\nDefine object duck with module:\n    Bind text to song, "Quack!".\nDone.\nPull owl.\n    State cast owl\'s song.\nDone.', says: ['Hoo!'] },
        page: 'pull',
    },
    {
        id: 'pull-a-module', name: 'Pull a module', kind: 'instruction',
        means: 'Brings a module out, so that what is in it can be used by the module\'s name and `\'s`. Its `Done.` puts the module back. One pull can go inside another.',
        example: { code: 'Define object owl with module:\n    Bind text to song, "Hoo!".\nDone.\nDefine object duck with module:\n    Bind text to song, "Quack!".\nDone.\nPull owl.\n    Pull duck.\n        State cast owl\'s song.\n        State cast duck\'s song.\n    Done.\nDone.', says: ['Hoo!', 'Quack!'] },
        page: 'pull',
    },
    // ── Unions (the garden) ─────────────────────────────────────────────────────────────
    {
        id: 'union', name: 'Union', mark: '( or )', kind: 'value',
        means: 'A choice of kinds, for a value that can be any one of them. A program has to ask which kind it is before using it as just one.',
        example: { code: 'Define the (number or text) weather as "Sunny!".\nState weather.\nThe weather becomes 3.\nState weather.', says: ['Sunny!', '3'] },
        page: 'unions',
    },
    {
        id: 'is-a', name: 'Is a', kind: 'instruction',
        means: 'Asks what kind of value something is. After an `If` that asks it, the value can be used as that kind. After its `Otherwise`, what is left is the other kinds.',
        example: { code: 'Define the (number or text) carrots as 4.\nIf carrots is a number, state carrots + 1.\nOtherwise, state "No number at all.".', says: ['5'] },
        page: 'is-a',
    },
    // ── Files (the garden) ──────────────────────────────────────────────────────────────
    {
        id: 'file', name: 'File', kind: 'value',
        means: 'Writing that the computer keeps, under a name of its own. It is still there when the program that wrote it is over, and any other program can read it. Anything done with a file can fail, so it goes in a `Try`.',
        example: { code: 'Try to:\n    Write "Buy seeds." to the file "list.txt".\n    State read all from the file "list.txt".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.', says: ['Buy seeds.'] },
        page: 'files-and-directories',
    },
    {
        id: 'read-a-file', name: 'Read a file', kind: 'instruction',
        means: '`read all` gives everything in a file as one text. `read all lines` gives a series, with a text for each line. If the file is not there, reading it fails.',
        example: { code: 'Try to:\n    Write "beans\\npeas" to the file "seeds.txt".\n    For each seed in read all lines from the file "seeds.txt", repeat:\n        State "Plant the {seed}.".\n    Done.\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.', says: ['Plant the beans.', 'Plant the peas.'] },
        page: 'files-and-directories',
    },
    {
        id: 'write-and-append', name: 'Write and Append', kind: 'instruction',
        means: '`Write` puts a text in a file and starts the file over, so what was in it is gone. `Append` adds a text to the end and keeps the rest. Both make the file if it is not there.',
        example: { code: 'Try to:\n    Write "Buy seeds" to the file "list.txt".\n    Append " and string." to the file "list.txt".\n    State read all from the file "list.txt".\nDone.\nIn case of failure:\n    State the message of the failure.\nDone.', says: ['Buy seeds and string.'] },
        page: 'files-and-directories',
    },
    {
        id: 'new-line', name: 'New line', mark: '\\n', kind: 'mark',
        means: 'Ends the line, inside a text. What comes after it starts on a new one.',
        example: { code: 'State "One bean.\\nTwo beans.".', says: ['One bean.', 'Two beans.'] },
        page: 'text',
    },
    // ── Rabbits (the garden) ────────────────────────────────────────────────────────────
    {
        id: 'rabbit', name: 'Rabbit', kind: 'instruction',
        means: '`Pull a rabbit.` starts a block that tidies up after itself. What is made in the block is gone at its `Done.` What was made before it stays, and so does anything put in it.',
        example: { code: 'Define basket as a series of text.\nPull a rabbit.\n    Define pile as a series with ("leaf", "bean", "twig").\n    Insert the second of pile into basket.\nDone.\nState basket.', says: ['(bean)'] },
        page: 'pull-a-rabbit',
    },
    {
        id: 'insert', name: 'Insert', kind: 'instruction',
        means: 'Puts something at the end of a series. A series with nothing in it yet has to say what it will hold, as in `a series of text`.',
        example: { code: 'Define basket as a series of text.\nInsert "radish" into basket.\nInsert "bean" into basket.\nState basket.', says: ['(radish, bean)'] },
        page: 'insert',
    },
    // ── Reading input (the garden) ──────────────────────────────────────────────────────
    {
        id: 'the-input', name: 'The input', kind: 'value',
        means: 'What is typed while a program is running. `read a line from the input` stops, waits for a line, and gives it as a text. If no more is coming, it gives `void`.',
        example: { code: 'State "Who goes there?".\nDefine name as read a line from the input but void is "Nobody".\nState "{name}!".', says: ['Who goes there?', 'Nobody!'] },
        page: 'input',
    },
    {
        id: 'converted-to-number', name: 'Converted to number', kind: 'instruction',
        means: 'Makes a number out of a text. A text that is not a number gives `void`, so it needs a `but void is`.',
        example: { code: 'State "25" converted to number but void is 0.\nState "lots" converted to number but void is 0.', says: ['25', '0'] },
        page: 'converted-to',
    },
    // ── Tasks (the garden) ──────────────────────────────────────────────────────────────
    {
        id: 'task', name: 'Task', kind: 'instruction',
        means: 'A block that runs beside the rest of the program. A rabbit starts it, and does not wait for it, so which of them goes first cannot be counted on. The rabbit\'s `Done.` waits until every task it started is over. A task cannot change a variable from outside it.',
        example: { code: 'Pull a rabbit.\n    Have rabbit start a task:\n        State "Digging.".\n    Done.\nDone.\nState "All done.".', says: ['Digging.', 'All done.'] },
        page: 'tasks',
    },
    {
        id: 'awaited-result', name: 'Awaited result', kind: 'value',
        means: 'What a task gives back with `Return`. The task needs a name to ask for it by, as in `start a task as digger`. If the task is not over yet, the program waits there until it is.',
        example: { code: 'Pull a rabbit.\n    Have rabbit start a task as digger:\n        Return 3 + 3.\n    Done.\n    State the awaited result of digger.\nDone.', says: ['6'] },
        page: 'tasks',
    },
    // ── Channels (the garden) ───────────────────────────────────────────────────────────
    {
        id: 'channel', name: 'Channel', kind: 'value',
        means: 'A way for one task to pass things to another, or to the rest of the program. `Send` puts something in, and things come out in the order they went in. A channel carries one kind of value, as in `a channel of text`.',
        example: { code: 'Define post as a channel of text.\nPull a rabbit.\n    Have rabbit start a task:\n        Send "a letter" through post.\n    Done.\n    State the delivery from post.\nDone.', says: ['a letter'] },
        page: 'channel',
    },
    {
        id: 'delivery', name: 'Delivery', kind: 'value',
        means: 'The next thing to come out of a channel. If nothing is there yet, the program waits until something is. If nothing can ever come, it stops and says so.',
        example: { code: 'Define post as a channel of number.\nSend 3 through post.\nSend 8 through post.\nState the delivery from post.\nState the delivery from post.', says: ['3', '8'] },
        page: 'send-and-close',
    },
    {
        id: 'close', name: 'Close', kind: 'instruction',
        means: 'Says that nothing more is going into a channel. What is already in it still comes out. After that, every delivery is `void`.',
        example: { code: 'Define post as a channel of text.\nSend "a letter" through post.\nClose post.\nState the delivery from post.\nState the delivery from post.', says: ['a letter', 'void'] },
        page: 'send-and-close',
    },
] as const satisfies readonly Entry[];

/** An entry's name in a lesson's `find` step: a misspelled one does not compile. */
export type EntryId = (typeof ENTRIES)[number]['id'];
