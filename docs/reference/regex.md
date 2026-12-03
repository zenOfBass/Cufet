# regex

## Purpose

`Pull a book on regex.` admits patterns, written in square brackets and checked before the program runs. A pattern takes a text and gives a fact: whether the text holds a match.

## Syntax

```
Pull a book on regex.
    Define regex <name> as [<pattern>].
    cast <name> on (<text>)
Done.
```

## Semantics

**A pattern is a function** from a `text` to a `fact`: `fact function given (the text)`. It is cast like one, and may be held, passed and kept in a series as one.

**It asks whether the text holds a match**, not whether the whole text is one: `[na]` finds the `na` in `banana`. Anchors, `^` and `$`, say "the whole thing".

**Checked where it is written.** A bad pattern is refused at its declaration. A pattern takes no parameters, so it cannot be assembled when the program runs.

| Written | Means |
|---|---|
| `abc` | those characters, in that order |
| `.` | any one character, but not a line break |
| `a*`, `a+`, `a?` | none or more, one or more, none or one |
| `a{3}`, `a{2,4}`, `a{2,}` | exactly three, two to four, two or more |
| `cat\|dog` | either side |
| `(ab)+` | a group, repeated whole; no group captures |
| `[abc]`, `[a-z0-9_]` | one of those characters |
| `[^,]` | one character except those |
| `\d`, `\w`, `\s` | a digit, a word character, a space; `\D`, `\W`, `\S` for anything else |
| `^`, `$` | the start, the end of the text |
| `(?i)`, `(?i:…)` | ignore case, to the end of the group or inside one |
| `(?s)` | let `.` cross a line break |
| `(?m)` | `^` and `$` mean each line |

**Matching is exact**, case included, unless `(?i)` says otherwise. Case folding uses the same tables as the rest of the language, so a pattern means the same on every machine.

**Whitespace is written literally**: a space, a tab or a line break typed in the pattern is that character. `\t` and `\n` are refused, as every unknown escape is. A backslash makes a metacharacter ordinary: `\[`, `\*`.

**Refused**: backreferences and lookaround, which need a backtracking machine; `[]` and `[^]`; an empty pattern, and an empty side of `|`. A `-` just before `]` is an ordinary dash.

**It cannot hang.** Patterns run on an automaton, never by backtracking, so the cost is linear in the text however the pattern is shaped.

**Both backends** run the same lowered function, so they agree.

## Examples

```cufet
Pull a book on regex.
    Define regex sound as [ba(na)+].
    Define regex is-a-number as [^[0-9]+$].
    Define regex warn as [(?i)WARN].
    State cast sound on ("banana").
    State cast is-a-number on ("abc 42").
    State cast is-a-number on ("42").
    State cast warn on ("a WaRn line").
Done.
```
```output
true
false
true
true
```

Refused: a backreference.

```cufet-refused
Pull a book on regex.
    Define regex p as [(a)\1].
Done.
```

## See also

[text](text.md) · [Text operations](text-operations.md) · [function](function.md) · [Foreign source (axiom)](foreign-source.md) · [cufet](cufet.md)
