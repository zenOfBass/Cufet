# Lesson 3, variables: a first draft

What's new in this lesson, one idea per beat:

1. `Define` makes a variable, and using it gives its value back.
2. A kept answer can be used in more math.
3. A variable inside quote marks is just text.
4. A hole, `{answer}`, puts a variable's value into text.
5. A blank page: keep an answer, and say it in a sentence.
6. A variable can only be defined once, which leads to the next lesson.

It opens where lesson 2 ended: Grace has asked "What if we want to use the answers for our math?",
and Hopper has said "We can name variables! It's super super useful. We'll show you!"

---

## Beat 1: keeping the answer (Predict)

> **Grace:** Let's keep that answer this time, friend. Watch.

*Grace clears the editor and writes two lines:*

```cufet
Define answer as 12 * 12.
State answer.
```

> **Grace:** The first line works out `12 * 12`, and keeps the answer in a **variable** called `answer`. The second line uses it.
>
> **Hopper:** Notice there are no quote marks on `answer`. So what do you think it says, friend?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `144`
- **B.** `answer`
- **C.** `144`, and then `144` again under it

*The player picks one and presses Run.*

```output
144
```

**If they chose A:**

> **Grace:** Exactly. Cufet worked out the answer, kept it, and said it when we asked.

**If they chose B:**

> **Grace:** It would have, with quote marks. In quote marks, `"answer"` is text. Without them, it's a variable, and Cufet says what's in it.

**If they chose C:**

> **Hopper:** Only one! `Define` doesn't say anything. It just keeps the answer. `State` does the saying.

*Whichever they chose, Grace sums it up:*

> **Grace:** `Define` makes a **variable**: a value with a name. After that, wherever you write the name, Cufet uses the value.

## Beat 2: using it again (Predict, typed)

*Grace changes the second line:*

```cufet
Define answer as 12 * 12.
State answer + 12.
```

> **Grace:** Now let's use the answer for more math. Type what you think it will say.

*The player types a guess, then presses Run.*

```output
156
```

**If they guessed 144:**

> **Hopper:** That's `answer` on its own! The line says `answer + 12`, so it's twelve more.

*Whatever they guessed:*

> **Hopper:** We didn't have to work out a hundred and forty-four all over again!
>
> **Grace:** Cufet kept it for us. A hundred and forty-four, plus twelve.

*A wrong guess is never a fail. Running it shows the answer.*

## Beat 3: saying it in a sentence (Predict)

> **Hopper:** Now, here's a trap almost everybody falls into. Say you want a real sentence, like "The answer is 144."

*Hopper scurries up to the editor and changes the second line:*

```cufet
Define answer as 12 * 12.
State "The answer is answer.".
```

> **Hopper:** What do you think this says, friend?

*The output box asks: **What will appear here?** Three buttons:*

- **A.** `The answer is 144.`
- **B.** `The answer is answer.`
- **C.** Nothing, because Cufet refuses it

*The player picks one and presses Run.*

```output
The answer is answer.
```

**If they chose B:**

> **Hopper:** You didn't fall for it! Inside the quote marks, `answer` is just a word.

**If they chose A:**

> **Hopper:** That's the trap! Inside quote marks, Cufet says exactly what's written.

**If they chose C:**

> **Grace:** It runs. Cufet is happy to say "answer". It just doesn't know you meant the variable.

*Whichever they chose:*

> **Hopper:** "The answer is answer." Not very helpful, is it?
>
> **Grace:** Inside quote marks, everything is text, and Cufet says text exactly as it's written. It doesn't look for variables in there.

## Beat 4: a hole (Run, then Investigate)

> **Grace:** Unless you leave a hole for it.

*Grace changes the second line:*

```cufet
Define answer as 12 * 12.
State "The answer is {answer}.".
```

> **Hopper:** See the curly brackets? They make a **hole** in the text. Cufet fills the hole with whatever the variable holds.
>
> **Grace:** Press Run, friend.

*The player presses Run.*

```output
The answer is 144.
```

> **Hopper:** A real sentence!
>
> **Grace:** Now change the first line to `13 * 13`, and run it again. Just the first line.

*The output box keeps the task under **Your task:**, "Change just the first line to `13 * 13`, and
run it again." The player changes the first line and presses Run. Done when the output says
`The answer is 169.`*

> **Grace:** The sentence followed along. The hole always says whatever the variable is keeping.

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `${answer}` | Runs, prints `The answer is $169.` | **Grace:** The `$` got said, too! A hole is only the curly brackets, with the name inside. |
| Changes the hole to `{169}` instead | Runs, prints `The answer is 169.`, but isn't done | **Grace:** That's the right sentence, but now the hole doesn't follow the variable. Put `{answer}` back and change only the first line. |
| Renames it: `Define result as 13 * 13.`, and `{result}` | Runs, prints the right sentence, but isn't done | **Grace:** That works, and the hole follows the new name. But only the math had to change. Call it `answer` again, so Hopper can find it. |
| `Define answer as 169.` | Runs, prints the right sentence, but isn't done | **Grace:** That's the right number, but you worked it out yourself. Write `13 * 13`, and let Cufet do the work. |
| `answer = 13 * 13.` | `'=' is comparison, not assignment. …` | **Grace:** Cufet doesn't use `=` for that. The whole line is `Define answer as 13 * 13.` |
| `(answer)` in parentheses, or no brackets | Runs, prints `The answer is (answer).` | **Hopper:** It just said the word! Only curly brackets make a hole: `{answer}`. |
| `Define answer as thirteen * thirteen.` | `That doesn't work: 'thirteen' isn't defined.` and three more lines | **Hopper:** Numbers are written with digits! Thirteen is `13`. |
| `13 x 13`, `13 times 13` or `13 × 13` | `Line 1, column 21: expected '.', but found the name 'x'.` | **Hopper:** Remember the star? That's "times"! `13 * 13`. |
| Leaves `12 * 12` as it was | Runs, prints `The answer is 144.` | **Hopper:** Still 144! It's the `Define` line that has to change, to `13 * 13`. |
| `Define answer as "13 * 13".` | Runs, prints `The answer is 13 * 13.` | **Hopper:** The math is in quote marks, so Cufet just says it! Take them off. |

## Beat 5: a blank page (Make)

*Grace clears the editor.*

> **Grace:** Your turn, friend. The page is empty. Have Cufet work out seven times seven, keep it as `answer`, and say it in a sentence.

*The editor is empty. Done when the output is this, judged on the words and numbers only:*

```output
The answer is 49.
```

> **Hopper:** Forty-nine! In a sentence!
>
> **Grace:** Worked out, kept, and said.

### The hint ladder

1. > **Grace:** Two lines. The first keeps the answer, with `Define`. The second says the sentence.
2. > **Hopper:** The sentence needs a hole with the variable in curly brackets, so Cufet fills in the number!
3. > **Grace:** Here it is. Type it yourself:
   >
   > `Define answer as 7 * 7.`
   > `State "The answer is {answer}.".`

### Reactions to what they might type

| They type | What Cufet does | The rabbits say |
| --- | --- | --- |
| `${answer}` | Runs, prints `The answer is $49.` | **Grace:** The `$` got said, too! A hole is only the curly brackets, with the name inside. |
| No period in the sentence: `State "The answer is {answer}".` | Runs, prints `The answer is 49`, and is done | **Grace:** You've got it! One small thing: my sentence has a period of its own, inside the quote marks. The period at the very end is for Cufet, and it never gets said. |
| No variable: `State "The answer is 49.".` | Runs, prints the right sentence, but isn't done | **Grace:** Right sentence! But this one needs a variable, so we can use the answer again. Keep `7 * 7` as `answer` first. |
| `Define answer as 49.` | Runs, prints the right sentence, but isn't done | **Grace:** That's the right number, but you worked it out yourself. Write `7 * 7`, and let Cufet do the work. |
| `7 times 7`, `7 x 7` or `7 × 7` | `Line 1, column 20: expected '.', but found the name 'times'.` | **Hopper:** Remember the star? That's "times"! `7 * 7`. |
| Another name: `Define result as 7 * 7.` | Runs, prints the right sentence, but isn't done (Beat 6 needs the name `answer`) | **Grace:** That works! But I asked you to keep it as `answer`. Use that name, so Hopper can find it. |
| `State "The answer is 7 * 7.".` | Runs, prints `The answer is 7 * 7.` | **Hopper:** The math is inside the quote marks, so Cufet just says it! Keep the answer with `Define`, and put a hole in the sentence. |
| Only `State answer.` for the second line | Runs, prints `49` | **Grace:** The right number, but Hopper wanted a sentence. Try `"The answer is {answer}."` |
| `State "The answer is " answer.` | `Line 2, column 24: expected '.', but found the name 'answer'.` | **Grace:** The variable has to go inside the sentence, in a hole: `{answer}`. |
| `Define answer 7 * 7.` | `Line 1, column 15: expected 'as', but found the number 7.` | **Grace:** A variable and its value are joined by `as`: `Define answer as 7 * 7.` |
| `Make answer as 7 * 7.`, or `Keep 7 * 7 as answer.` | `'Make answer' is two names side by side. A name can't have a space in it; …` | **Grace:** To make a new variable, the word is `Define`. |
| `Define answer = 7 * 7.` | `'=' is comparison, not assignment. A 'Define' introduces a name with 'as': 'Define answer as ...'.` (and more) | **Grace:** Cufet says it well itself: a `Define` uses `as`, not `=`. |
| `Define Answer as 7 * 7.` | `Line 1, column 8: names start with a lowercase letter: write 'answer'.` | **Hopper:** Names start with a small letter! `answer`, not `Answer`. |
| `Define my answer as 7 * 7.` | `That doesn't work: there's no type called 'my'. … A name can't have a space in it, so Cufet read 'my' as a type. …` | **Grace:** A name can't have a space in it. Use one word, like `answer`. |
| The `Define` line last | `That doesn't work: 'answer' isn't defined.` and three more lines | **Grace:** The computer reads from the top down, remember? Keep the answer before you use it. |
| A typo in the hole, or in the `Define`: `{answr}` | `That doesn't work: 'answr' isn't defined.` and three more lines | **Hopper:** Cufet doesn't know that variable! It has to be spelled the same way in both places. |
| Spaces in the hole: `{ answer }` | Runs, prints the right sentence | **Done.** Spaces inside the curly brackets don't matter. |
| `State "The answer is answer.".` | Runs, prints `The answer is answer.` | **Hopper:** It said the *word* answer! The variable needs a hole, in curly brackets: `{answer}`. |
| Only the `Define` line | Runs, prints nothing | **Hopper:** You kept the answer, but nobody said it! Add a `State` line. |
| `State "The answer is " + answer.` | `That doesn't work: arithmetic requires numbers on both sides.` and more | **Grace:** `+` is only for numbers. To put a variable in a sentence, leave a hole for it: `{answer}`. |
| `State The answer is {answer}.` | `expected a value, but found the mark '{'.` | **Grace:** The whole sentence goes in quote marks, hole and all. |

## Beat 6: one more, and a surprise (Predict)

> **Hopper:** One more thing to try, friend. What if we want eight times eight as well? Say we add it to the bottom, like this.

*Hopper adds two lines to the player's program:*

```cufet
Define answer as 7 * 7.
State "The answer is {answer}.".
Define answer as 8 * 8.
State "The answer is {answer}.".
```

> **Grace:** Hmm. Friend, will this one run?

*The output box asks: **Will it run?** Two buttons: **Runs** and **Refused**. The player picks one
and presses Run. The output box shows:*

```output
That doesn't work: 'answer' is already defined in this scope.
Here on line 3, you're trying to define 'answer' again in the same block.

Each name can only be defined once per block. Use 'becomes' to reassign it, or choose a different name.
```

**If they chose Refused:**

> **Grace:** Well spotted. A variable can only be defined once.

**If they chose Runs:**

> **Grace:** It does look like it should. But `Define` makes a *new* variable, and there's already one called `answer`.

*Whichever they chose:*

> **Hopper:** Oh, but look what the message says at the end: "Use 'becomes'"!
>
> **Grace:** Right, a variable *can* change partway through a program.
>
> **Hopper:** I love becoming! It means we have a chance to grow and be something new!

*End of lesson 3.*
