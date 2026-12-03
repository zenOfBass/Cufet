# text

## Purpose

`text` is a run of Unicode characters. It cannot be changed in place; every operation on it gives a new text.

## Syntax

```
"<characters>"
<<<characters>>>
the text <name>
```

## Semantics

**A quoted text**, `"…"`, takes escapes (`\n`, `\t`, `\r`, `\\`, `\"`, `\{`, `\}`) and holes (`{<expression>}`, see Holes in text). Any other escape is refused.

**A verbatim text**, `<<…>>`, takes no escapes and no holes: the characters are exactly what is written, for text full of `"`, `{` and `\`. `<<` and `>>` nest, so `<<a <<b>> c>>` is `a <<b>> c`. Text ending in `>` needs the quoted form, since `<<a>>>` closes at the first `>>`.

**Both** are the same type, and may run across lines. A line break inside either is one `\n`, whatever line endings the file has.

**A character is a Unicode code point**, on both backends: `the length of "héllo"` is 5, and `the length of "👍"` is 1. An `e` followed by a combining accent counts as 2.

**Nothing becomes text without being asked.** `+` does not join text, and a number is not text: joining is `joined to`, and converting is `converted to text` or a hole.

**Copied** when stored. To build a long text a piece at a time, use a chase.

**Equality** compares the characters exactly. Texts cannot be ordered with `<` or `>`; `sorted` sorts them by code point.

## Examples

```cufet
State "tab:\tend".
State <<C:\Users\me>>.
State "line one
line two".
State the length of "héllo".
```
```output
tab:	end
C:\Users\me
line one
line two
5
```

Refused: `+` on text.

```cufet-refused
State "a" + "b".
```

## See also

[Text operations](text-operations.md) · [Holes in text](holes-in-text.md) · [`converted to`](converted-to.md) · [chase](chase.md) · [regex](regex.md)
