# The tutorial: design notes

Only what has been agreed goes here. Anything still being worked out is under **Open**.

## What it is

A game for learning Cufet, written in TypeScript, for someone who knows nothing about programming, possibly a child.

- **The screen** is a traditional editor: code on the left, the **output box** on the right, as in the playground. On a narrow screen the output box goes below, so code keeps its width. (Not "terminal": `with the terminal` already means something in Cufet.)
- **Grace and Hopper** live in a strip of grass along the bottom, with speech bubbles.
- **The feel** is mostly heads-down exercises. The story moves in small moments between them.
- **No language model.** Help is hints written ahead of time, plus prepared reactions to the checker's refusals and to the program's output.

## How they look

- **Everyone is drawn out of text characters,** lit and moving. Grace, Hopper and Maria are made of the same stuff as the programs.
- **Chunky:** big enough that each character can be read. Fine detail is not the aim.
- **Hopper** is brown, and his near ear is crooked. **Grace** is blue-gray, with straight ears, and moves more calmly. **Maria** is a round green frog with gold eyes, on a stone in a pond.
- **Faces are placed by hand:** an eye is `o`, `O` when startled, `^` when happy and `-` for a blink; a rabbit's nose is a pink `Y`. Hopper's eyes are set high, and Grace's are level with her nose. An eye stays put while its owner talks, and Maria's two always match.
- **They react:** they hop in and out, work at the keyboard, jump for joy at a right answer, and prick up their ears at a wrong one. Nobody is ever sad at the player.
- **Maria hardly moves.** Whatever happens, she blinks.
- **The strip is a place.** A meadow, with a pond in it when Maria is there, then the garden wall, then the garden.
- **They keep still** for anyone whose computer asks for less motion.
- The drawing is in [`characters.ts`](../playground/web/tutorial/characters.ts).

## How they talk

- **Like Animal Crossing:** the words appear a letter at a time, with little noises, so a conversation has its own pace. They pause for a breath at the end of a sentence.
- **The first click or Enter says the rest at once; the next one moves on.**
- **Each has a voice:** Hopper's is high and quick, Grace's is lower and calmer, and Maria's is slow and croaks. A question goes up at the end.
- **The bubbles are like a storybook's:** warm cream and a little uneven, with the speaker's name on a tag in their own color. The rest of the screen is dark and made of letters, so a bubble is plainly somebody talking, and not code.
- **An answer to type isn't spoken.** It appears when the words are done.
- **Typing taps softly,** like a quiet typewriter: a letter, a space, Enter and a deletion each have their own tap. The player's own typing is quieter than the rabbits'.
- **Sound can be turned off,** by a button at the top, and it stays off. A browser allows no sound before the first click or key, so a small start screen comes first. With sound off there's none.
- **With less motion asked for,** the words are all there at once.
- The voices are made in [`voice.ts`](../playground/web/tutorial/voice.ts), from no recordings.

## How it teaches

- **PRIMM:** Predict, Run, Investigate, Modify, Make.
- **Worked examples fade to a blank page.**
- **A Make exercise shows its goal.** The rabbits say what to make, and the output box keeps what the program should print, under "Make it say:", until it's done. What fades is help with the code, never the task: a bubble read too fast is gone, and a blank page with no goal on it left a play-tester with nothing to do. When the output alone isn't the whole task (say it *when* something is true), the box also keeps the task in a sentence, under "Your task:".
- **A Make exercise can take several Runs** (Files). Each Run is one more morning, a night passes over the garden between them, and a file one Run wrote is there for the next. A Run that is right so far carries on, and a program Cufet refuses never ran, so it costs no morning. After any other, the files are cleared and it is the first morning again. The output box always says which morning it is. A mistake that only the second morning can show is not pointed out on the first.
- **A program that reads from the input stops and asks** (Reading input). A line to type in opens in the output box, right under what the program has printed, with **Answer** and **No answer**; no answer is no line, so the program gets `void`. The box opens only when it is the player's turn: a prediction says in its question what is answered, and shows it afterwards. (It once filled the box in by itself, and looked like a turn taken away.) A program can't really be paused in the browser, so it is run again from the start with everything typed so far, and it looks as if it had only stopped. ⚠ A lesson whose program writes a file before it reads would write it once for every answer.
- **What a lesson talks about is on the stage.** In Rabbits, the pile on the ground is the series in the program, thing for thing. It happens in the program's order too: the rabbit comes, then the pile lands, then the rabbit tidies it away. While the pile lay there before the rabbit came, the stage contradicted Grace, who says that a rabbit tidies what was made since it came.
- **A last exercise isn't a typing test.** What an earlier program has already shown is there when the exercise starts, written by a rabbit, and the player types only what is new (three lines in Files, two in Reading input). Run as it is, it gets a reply that fits.
- **An exercise asks only for what has been shown.** The player puts pieces together, and never has to work out a new one alone. Channels once asked for a loop over deliveries that no beat had shown, and that was too big a step.
- **A program may only ask what the player can answer:** what they'd like, or what is in plain sight. (The first Reading input asked how far away a farmer was, who isn't on the page.)
- **An exercise that asks is tried with other answers, too.** One answer can't show that a program is right for the rest, so when the player's own answer has been shown, the page runs the program again by itself with the answers the lesson lists. The rabbits name the answer that went wrong.
- **Parsons problems:** put given lines in order.
- **How an exercise is judged follows its step:** the guess, the output, or whether the checker refuses it.
- **The hint ladder:**
  - Each hint is earned by an attempt since the last one.
  - Hint before any attempt is answered, not dark: Hopper says "Try it first! Press Run, and if it goes wrong, I'll help." (A dark button looked broken in play-testing.)
  - The last rung is the answer.
  - The answer must be typed in by hand; no pasting. A player's own lines, copied or cut from the editor, may be pasted back: the rule is about the answer, not about repeating yourself. For play-testing, `?paste` in the address lets every paste in; nothing on the page links to it.
  - A close variation may follow, with no answer offered, but only where it adds something.
- **Common slips:** one shared set of reactions to the slips any exercise can meet, said when the exercise has no reaction of its own for the attempt. Each is matched on Cufet's own message (`playground/web/tutorial/judge.ts`, `COMMON_SLIPS`). The words are first drafts:
  - No period on the last line. **Grace:** "Every line ends with a period, the last one too."
  - No period at the end of another line (Cufet names that line). **Grace:** "Every line ends with a period."
  - No colon at the end of a line that needs one. **Grace:** "That line opens a block, so it ends with a colon."
  - No closing quote mark. **Hopper:** "Quote marks come in pairs! One before the words, and one after."
  - No partner for a parenthesis or a curly bracket. **Grace:** "Parentheses and curly brackets come in pairs: one opens, and one closes. One of them is missing there."
  - A `Done.` with nothing to close. **Grace:** "That `Done.` has nothing to close. Is there one too many, or has the line that opens its block gone missing?"
  - An `Otherwise` with no `If` right above it. **Grace:** "`Otherwise` comes straight after its `If`, with nothing in between."
  - A `Return` outside its function. **Grace:** "`Return` goes inside its function. Is there a `Done.` above it that comes too soon?"
  - More on a line than Cufet expected. **Grace:** "Cufet expected that line to end where it says, with a period. Is a word too many, or a mark missing?"
  - `say`, `print` and the like. **Grace:** "Cufet's word for saying something is `State`."
  - `Make`, `Let`, `Keep` and the like, for a new variable. **Grace:** "To make a new variable, the word is `Define`."
  - `call` for a function. **Grace:** "The word for running a function is `cast`."
  - `For every`, `For all`. **Hopper:** "The words are `For each`!"
  - A block with nothing in it. **Grace:** "There's nothing in that block yet. What it does goes above its `Done.`"
  - A loop's line with no `repeat`. **Grace:** "A loop's first line ends with `, repeat:`."
  - `is more than`. **Grace:** "Cufet's words for that are `is greater than`."
  - A question with no `is`. **Grace:** "The question needs its `is`: `is greater than`, or `is less than`."
  - `is at least`, `is at most`, or `greater than or equal to`. **Grace:** "Cufet asks that in other words: `is greater than`, `is less than`, or something like `is 5 or more`."
  - Another language's first word, like `Else`. **Grace:** "You have the right idea, but Cufet has another word for it. It says which."
  - `=` or `==` in a question. **Grace:** "Cufet asks that with a word: `is`, as in `If hops is 3`."
  - `=` to make a variable. **Grace:** "To make a new variable, say `Define`, as in `Define hops as 3.` To change one, say `becomes`."
  - A misspelled first word. **Grace:** "Cufet doesn't know that first word. Check its spelling, capital letter and all."
  - A name with a capital. **Hopper:** "Names start with a small letter! Cufet shows you how to write it."
  - Words without quote marks. **Hopper:** "Words to say go in quote marks! Without them, Cufet thinks they're a variable."
  - Curly quote marks, which phones type. **Hopper:** "Those quote marks are the curly kind! Cufet needs the straight ones: `"`."
  - Single quote marks. **Hopper:** "Cufet's quote marks are the double kind: `"`, not `'`."
  - Another mark where the period goes. **Grace:** "An instruction ends with a period. Any other mark goes inside the quote marks."
  - Words or a number with no instruction. **Grace:** "Cufet needs to know what to do with that. Put `State` in front of it, to say it."
  - A number in words. **Grace:** "Numbers are written in digits: `3`, not `three`."
  - An `If` side without its own `Done.` **Hopper:** "Each side needs its own `Done.`, before the next one starts!"
  - A name with a space in it. **Grace:** "Cufet sees two names side by side there. A name can't have a space in it."
  - The same variable defined twice. **Grace:** "There's already a variable with that name here. Give this one a different name, or leave its `Define` out."
  - A variable never defined, or misspelled. **Hopper:** "Cufet hasn't met that variable! It needs a `Define` above it, or it's spelled another way."
  - A block without its `Done.` **Hopper:** "Every colon opens a block, and every block needs its `Done.`"

## The story

From *The Velveteen Rabbit*, with a Zen turn: Grace and Hopper were always Real, and they only have to learn it.

- A master, like the Skin Horse, sends them off: "you'll find your way out through the garden." At the garden wall they look for a hole to get in by. There isn't one: the gate was open all along.
- There are no gates, stages or "now you're Real" reward.
- It ends with the two of them looking out at a sunset together.
- **Frame models:** the Tibetan *Prince and the Zombie*, where the learning happens on the way and the frame takes its time before the quest begins; and Marpa and Milarepa's towers.
- **The story starts small.** The master's send-off is not at the start; it comes once there's something to be sent toward.
- **The master is Maria, a frog,** named after Maria Mitchell, who computed the planets for the Nautical Almanac in her head. "Velveteen Rabbit" and "Skin Horse" are both a material and an animal, so the horse is named on the rabbits' terms; ours have names, so she has one too. A frog hops like the rabbits but is almost alien beside them, and still common.
- **She lives at a pond outside the garden.** She tells them "You'll find your way out through the garden", and they work out how to get in by themselves.
- **They already know the garden, and they're afraid of it,** because of the people there, as in the Peter Rabbit stories.
- **Two refrains.** Grace quotes "Good little rabbits always…", rules they were raised on, with affection, never as a scold. Most are real habits worth having; "Good little rabbits never go in the garden" is the one the story breaks. Hopper wonders what "*real* rabbits…" do (in italics, no capital: two play-testers took the capital for a typo); the line keeps moving, as "when is Cufet a real language?" did. A few of each, a bubble or two at a time.
- **Maria only speaks.** The editor stays the rabbits'; she did it all in her head.
- **She first appears in the Void lesson,** and is in all of it.

## What is taught, and in what order

Everyone does the same material. Testing out might come later, not now.

The order is a net, not a line. The **trunk** comes first, then **main topics** and **side quests** open as their neighbors are done. A main topic never requires a side quest. The net itself, with the evidence for every edge, is in [`tools/curriculum-net/`](../tools/curriculum-net/).

**The trunk**, in order:

1. **Step zero:** what a program is, the editor, the Run button, the output box.
2. **Saying something:** `State`, text and numbers, arithmetic.
3. **Variables:** `Define`, and giving one a new value.
4. **Choosing:** `If`, `Otherwise`.
5. **Repeating:** `While`, `Repeat … until`, `For each` over a series.
6. **Functions.**
7. **Void.**

## The first lesson

- **The first exercise is a demonstration.** Grace and Hopper write `State "Hello, world!".`, press Run, and show what appears in the output box.
- **Then the first question.** They change it to `State "Hello, rabbits!".` and ask what the player thinks the output will be, before running it.
- **The rabbits press Run only once, in that demonstration.** From then on the player presses it: once they've answered, the Run button lights up and a rabbit nudges them toward it.
- **The first texts end in `!`, not a period,** so the only period on the line is the one that ends the instruction.
- **The first writing exercises judge the words only.** Punctuation and capital letters are ignored, so nobody fails over a comma. A rabbit may remark on a small difference without failing the player. The wrong words, or a refused program, still don't count as done.
- **Exercises check that the player did what was asked, not just the output.** When the task is to let Cufet do the sum, use a variable, or use `Otherwise`, the game checks the code for it, since typing the answer in by hand can produce the same output. A shortcut gets a rabbit's nudge toward what was asked, not "done".
- **A right program may know more than the lesson.** If it does the task with something not taught yet (`Increment` in lesson 4, `For each` in lesson 6), the rabbits say so and it counts. Only when the step is for practicing one particular thing do they ask for that one, and they never say the player did by hand what Cufet did.
- **No hard breaks between lessons, for now.** The format isn't decided, so the dialogue never says "next time" or "another day"; one lesson leads straight into the next.
- The working scripts are [lesson-1-draft.md](lesson-1-draft.md) (saying words: the opening, several lines, the joke), [lesson-2-draft.md](lesson-2-draft.md) (numbers), [lesson-3-draft.md](lesson-3-draft.md) (variables), [lesson-4-draft.md](lesson-4-draft.md) (becomes), [lesson-5-draft.md](lesson-5-draft.md) (choosing), [lesson-6-draft.md](lesson-6-draft.md) (repeating), [lesson-7-draft.md](lesson-7-draft.md) (series), [lesson-8-draft.md](lesson-8-draft.md) (functions), and [lesson-9-draft.md](lesson-9-draft.md) (void).

## How questions are asked

- **The question appears where the answer will land.** Before Run, the output box asks what will appear, and the choices are buttons inside it. After Run, the real output appears under the player's guess, in the same box.
- **A typed prediction** is typed into the output box.
- **The choices are shown in a new order each time.** A lesson lists them however it likes.
- **"Will it run?"** is two buttons in the output box: *Runs* and *Refused*, always in that order. The answer isn't always *Refused*.
- **A Parsons problem** puts the lines in the editor as tiles to drag into order.
- The editor is for code, the output box is for what you expect and what you get, and the rabbits' bubbles carry the talk around them.

## The Field Guide

A dictionary of what the player has met, which reveals itself along the way, like a Pokédex. Asked for by a play-tester, who wanted somewhere to look up what earlier lessons covered.

- **It has its own voice:** what a thing is, short and plain. Grace and Hopper don't speak in it.
- **It's a panel on the right,** opened by a button at the top. It sits beside the program, so an entry can be read while typing. On a phone it fills the screen.
- **Entries are numbered in the order they are found.** One not found yet shows its number and a blank line.
- **It never opens by itself.** When something is found, the button glows and counts what's new.
- **An entry never answers a question a lesson has yet to ask.** So it's found after the lesson teaches the idea, and leaves out what comes later: `Define`'s doesn't say a name can only be defined once, because lesson 3 ends by asking.
- **Each entry has** a name, what sort of thing it is, what it is, an example with what it says, and a link to its page of the reference, where one covers it.
- **Starting at a later lesson** finds everything from the lessons before it, and everything from the places already done on the map.
- The entries are in [`field-guide-entries.ts`](../playground/web/tutorial/field-guide-entries.ts). Every lesson has its own, the garden's included.

## The map

- **After lesson 9, the map:** a short cutscene ends lesson 9 (the garden wall, the gate that was open all along, the garden at dusk), and the map opens. The script is [garden-1-way-in-draft.md](garden-1-way-in-draft.md).
- **Places are called what they are:** Objects, Text, Records. The nine lessons are a trail of dots of their own, coming in from outside the garden and ending at Void, which the first places branch off.
- **Only what is done or open has a name.** The rest are small dots on their lines, so there is more to find.
- **A line means "finishing this can open that".** So no place needs two others (one of the two would always point at it, closed), and no line joins places that only go well together. Where a place really needs two, one comes before the other.
- **A solid line is a way the player has been; a dashed one is a way they haven't.** The nine lessons' lines follow it too.
- **Coming back goes on from there.** Opened without naming a lesson, the page goes to the first of the nine that isn't done, and once they all are, to the garden with the map open. An address that names a lesson opens that lesson.
- **What is done is kept in the player's own browser,** and nowhere else. A **Map** button opens the map any time, and anything done can be played again.
- **A place with no lesson yet says so** when it is clicked.
- **A garden lesson has no number.** It is known by its place on the map (Objects is `things`), opens at `?at=<place>`, and ends by opening the map again, so the player picks where next. The first is [garden-2-objects-draft.md](garden-2-objects-draft.md).
- The places, their lines and their layout come from [`tools/curriculum-net/`](../tools/curriculum-net/) (`map-layout.py`, then `map-export.py`). A test checks every place can be reached, none needs two, and no line misleads.

## Open

- **The ending.** The sunset isn't written, and nothing yet marks the last main place being done. It is what answers being real, and Maria's "You'll find your way out through the garden": the garden's lessons don't go looking for either.
