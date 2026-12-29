// The shape of a lesson: a script of steps the page plays in order.
//
// A lesson is DATA. The page (tutorial.ts) knows how to play each kind of step; a lesson file only
// says which steps, in which order, with which words. The words come from tutorial/lesson-N-draft.md
// and should be kept in step with it by hand: the draft is where they are agreed.

import type { EntryId } from './field-guide-entries';
import type { Attempt } from './judge';

/** Who speaks. Maria arrives in lesson 9, and only speaks: she never writes or presses Run. */
export type Who = 'grace' | 'hopper' | 'maria';

/**
 * One speech bubble. `text` takes a little markdown: `code`, **bold** and *italics*.
 *
 * `answer` is code shown in the bubble that the player must TYPE, never copy (DESIGN.md: "The answer
 * must be typed in by hand; no pasting"), so the page draws it as text that cannot be selected.
 */
export interface Line {
    who: Who;
    text: string;
    answer?: string;
    /** Said very quietly, in small letters. */
    whisper?: true;
}

/** A prepared reaction to an attempt. The first whose `when` holds is the one the rabbits say. */
export interface Reaction {
    /** What the reaction is for, in the draft's words. Shown in test failures, never on screen. */
    case: string;
    when: (attempt: Attempt) => boolean;
    lines: Line[];
    /** The attempt counts as done, after the lines are said. */
    done?: boolean;
    /** Right so far, in an exercise that goes over several Runs: the next Run finds its files as this one left them. */
    carriesOn?: boolean;
    /** Offer to put back the last program that had anything in it. */
    offerRestore?: boolean;
}

export type Step =
    /** A rabbit arrives at the edge of the screen. */
    | { kind: 'enter'; who: Who }
    /** A rabbit dashes off the edge of the screen. An `enter` brings it back. */
    | { kind: 'leave'; who: Who }
    /** Speech bubbles, one after another; each waits to be read. */
    | { kind: 'say'; lines: Line[] }
    /**
     * A rabbit types into the editor. Only what differs from what is there gets retyped. With
     * `append`, `code` goes on the end of whatever is there, the player's own program included.
     */
    | { kind: 'write'; who: Who; code: string; append?: boolean }
    /** A rabbit presses Run itself. DESIGN.md: they do this exactly once, in lesson 1. */
    | { kind: 'rabbit-run'; who: Who }
    /** The player presses Run on what is in the editor. Nothing is judged; the output is shown. */
    | {
        kind: 'player-run';
        /** Said while Run waits to be pressed. */
        nudge?: Line[];
    }
    /** The output box asks a question; the player picks, then presses Run. */
    | {
        kind: 'predict';
        /**
         * What is asked. `output` (the default): "What will appear here?", and the options are
         * output. `runs`: "Will it run?", and the options are exactly `Runs` and `Refused`.
         */
        asks?: 'output' | 'runs';
        options: string[];
        /**
         * For a right option that is not output in backticks ("Cufet stops and explains"): words the
         * real output must contain, which the test checks in place of the backticked lines.
         */
        shows?: string;
        /** Which option is what the program really prints. The page does not need it; the test
         *  checks it against the real build, so a draft and its program cannot drift apart. */
        correct: number;
        /** The question over the choices, in place of the usual one. */
        question?: string;
        /**
         * What is typed, line by line, where the program reads from the input (null: no answer, and none to
         * come). The question has to say so: the player never sees a box for it, only what was typed.
         */
        typed?: (string | null)[];
        /** Said once a choice is made, before the player presses Run. */
        nudge?: Line[];
        /** What happens in the garden once it has run, before the rabbits say anything. */
        then?: Step[];
        /** What is said for each option, by index. */
        reactions: Line[][];
        /** Said whichever option was chosen. */
        after: Line[];
    }
    /**
     * The output box shows one empty slot per line the program will print; the player types a
     * guess in each, then presses Run, and the real lines appear beside the guesses. Judged on
     * words only, line by line.
     */
    | {
        kind: 'predict-lines';
        slots: number;
        /** Said when every guess was right. */
        right: Line[];
        /**
         * Said for a wrong guess, by slot. Two slots may share one array: it is then said once,
         * however many of them were wrong.
         */
        wrong: Line[][];
        /**
         * A wrong guess worth its own remark (lesson 3: 144 for `answer + 12`, the old answer
         * without the add). Said instead of that slot's `wrong` lines.
         */
        slips?: { slot: number; guess: string; lines: Line[] }[];
        /** Said whatever the guesses were. */
        after?: Line[];
    }
    /** The player writes; Run judges it. */
    | {
        kind: 'exercise';
        /** Replaces the editor's text first, when given. Otherwise the player works on what is there. */
        start?: string;
        /**
         * What the program should print, shown in the output box for as long as the exercise
         * lasts (DESIGN.md, "A Make exercise shows its goal"). The test checks a right answer
         * prints exactly this.
         */
        goal?: string[];
        /**
         * The task in a sentence, kept in the output box above the goal, for an exercise whose goal
         * alone is not the whole task. Lesson 5's "Make it say: Rest!" was true and misleading: the
         * task was to say it WHEN hops is more than three, and that was only in a bubble. Play-tested.
         */
        task?: string;
        /**
         * It takes several Runs of the player's program, one a morning, and a night passes between them.
         * What a program wrote in a file is there on the next Run for as long as each attempt is right so
         * far (`carriesOn`). A program Cufet refuses never ran, so it is still the same morning. After any
         * other, the files are cleared and it is the first morning again. These are the names of the
         * mornings, in order: the output box says which one it is (play-tested: nothing did, and a tester
         * sent back to the first didn't know).
         */
        overRuns?: string[];
        /**
         * For a program that asks the player something. Once it has run with their answer, the page runs it
         * again by itself with each of these (null: no answer), and the attempt carries what it said
         * (`Attempt.tries`): one answer can't show that a program is right for the others.
         */
        tries?: (string | null)[];
        /** The words over the goal, in place of "Make it say:". */
        goalSays?: string;
        /** Done when the program ran and this holds, and no reaction said otherwise. */
        done: (attempt: Attempt) => boolean;
        /** The hint ladder. Empty for a variation with no answer offered. */
        hints: Line[][];
        reactions: Reaction[];
        /** Said when it is done. */
        success: Line[];
    }
    /** Lines as tiles in the editor, to put in order. */
    | {
        kind: 'parsons';
        /** In the order they are first shown. */
        tiles: string[];
        /** Who carries them over on its back, and whether it trips (lesson 1) or throws them in (lesson 4). */
        brought?: { by: 'hopper' | 'grace'; how: 'tripped' | 'thrown' };
        /** Said once the tiles are on screen. */
        intro: Line[];
        done: (attempt: Attempt) => boolean;
        hints: Line[][];
        reactions: Reaction[];
        success: Line[];
    }
    /**
     * Entries of the Field Guide the player has now met. Nothing is said and nothing waits.
     *
     * ★ After the lesson has taught it, and after any question it would answer. Never between a
     * `say` and the exercise it sets: the page looks one step ahead to open the editor early.
     */
    | { kind: 'find'; entries: EntryId[] }
    /** Maria closes her eyes, and that is all. They stay closed until somebody speaks. */
    | { kind: 'rest' }
    /** The strip becomes somewhere else: the meadow, the garden wall, or the garden. */
    | { kind: 'ground'; scene: 'meadow' | 'wall' | 'garden' }
    /** A rabbit hops to the garden gate. */
    | { kind: 'to-gate'; who: 'hopper' | 'grace' }
    /** The gate swings open. */
    | { kind: 'open-gate' }
    /** Both rabbits go through the gate, out of sight. */
    | { kind: 'through' }
    /** Hopper hops to a flower in the garden, takes a bite, and hops home as if nothing happened. */
    | { kind: 'nibble' }
    /** Something rustles far off in the garden, and both rabbits go flat; they come up slowly. */
    | { kind: 'rustle' }
    /** Two carrot tops come up through the garden ground, a big one and a small one; or with `pulled`, the big one already up. */
    | { kind: 'carrots'; pulled?: boolean }
    /** Hopper bites the big carrot, `times` times, and it gets shorter. */
    | { kind: 'bite'; times: number }
    /** Hopper pulls up the big carrot. */
    | { kind: 'pull' }
    /**
     * The farmer's sign, between the rabbits. `whole`, it is just there; for the other two Hopper hops
     * over and does it: bites the word `not` out, or pushes the two halves together.
     */
    | { kind: 'sign'; is: 'whole' | 'bitten' | 'mended' }
    /** It starts to rain, and goes on raining until the ground changes. */
    | { kind: 'rain' }
    /** An enormous turnip stands in the garden, between the rabbits, with only its top showing. */
    | { kind: 'turnip' }
    /** Both rabbits hop to the turnip and tug, four times, together. It comes out on the fourth. */
    | { kind: 'heave' }
    /** A strawberry patch between the rabbits, its berries `green` or `ripe`. A small plant in the middle is always green. */
    | { kind: 'strawberries'; are: 'green' | 'ripe' }
    /** Heads of lettuce in the ground between the rabbits. */
    | { kind: 'lettuces' }
    /** An empty basket on the ground between the rabbits, or no basket any more. */
    | { kind: 'basket'; here: boolean }
    /**
     * A third rabbit hops in; the pile lands on the ground in front of it, thing by thing; and it tidies the
     * pile away and goes. With a basket there, the first `kept` beans go in it, and it stays.
     */
    | { kind: 'tidy'; pile: ('pod' | 'bean' | 'stalk')[]; kept?: number }
    /** Two raspberry bushes, one on each side of the middle, with their berries on (`BERRIES` in characters.ts). */
    | { kind: 'raspberries' }
    /** A third rabbit hops in between the bushes, counts the berries on each of these, all at once, and goes. */
    | { kind: 'count'; bushes: ('left' | 'right')[] }
    /** The farmer's sluice gate, shut, with the stream behind it on the left and a dry bed along the front of the garden. */
    | { kind: 'sluice' }
    /**
     * A third rabbit opens the sluice gate if it is shut, and goes up the stream, out of sight, and these things
     * come down the water, in this order. The first `caught` of them are taken out in the middle, and the others
     * go by. With `closed`, the rabbit shuts the gate behind the last of them.
     */
    | { kind: 'float'; things: ('pear' | 'apple' | 'boot')[]; caught: number; closed?: true }
    /** Hopper hops to the first thing that was taken out of the water, and has a bite of it. */
    | { kind: 'taste' }
    /** One way or the other, by what the last program the player ran printed. */
    | { kind: 'either'; when: (last: Attempt) => boolean; then: Step[]; otherwise: Step[] }
    /** Both rabbits hop to the strawberries, the lettuces, the basket, the bush on the right or what came out of the water, and eat every ripe one. */
    | { kind: 'feast'; heads?: (last: Attempt) => number }
    /** The rest of the day and the night go by, over the garden, and it is the next morning. */
    | { kind: 'night' }
    /** The map opens (tutorial/DESIGN.md, "The map"): the end of the way here. */
    | { kind: 'map' }
    /** The lesson's last step. The page offers the next lesson, when there is one. */
    | { kind: 'end'; text: string };

/**
 * A lesson of the way here has a `number`. A garden lesson has none: it is known by its `place` on
 * the map (tutorial/map-places.ts), since the garden can be walked in any order.
 */
export type Lesson =
    | { number: number; place?: undefined; title: string; steps: Step[] }
    | { number?: undefined; place: string; title: string; steps: Step[] };

/** What the map records when a lesson is done: its place, which for the way here is `lesson<N>`. */
export function placeOf(lesson: Lesson): string {
    return lesson.place ?? `lesson${lesson.number}`;
}

/** What the page calls it: "Lesson 3: Variables", or a garden place by its name alone. */
export function headingOf(lesson: Lesson): string {
    return lesson.number === undefined ? lesson.title : `Lesson ${lesson.number}: ${lesson.title}`;
}
