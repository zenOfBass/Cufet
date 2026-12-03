# Files and directories

## Purpose

Reading and writing files, opening one as a stream, making and removing files and directories, listing a directory, testing a path, and the current directory.

## Syntax

```
read all from the file <path>
read all lines from the file <path>
Write <text> to the file <path>.
Append <text> to the file <path>.
With the file <path> open for reading as <name>:
    <statements>
Done.
With the file <path> open for writing as <name>:
    <statements>
Done.
Make the directory <path>.
Remove the file <path>.
Remove the directory <path>.
the contents of the directory <path>
the path <path> exists
the path <path> is a file
the path <path> is a directory
the current directory
The current directory becomes <path>.
```

## Semantics

**`<path>`** is any text, relative to the current directory unless it is absolute.

**Reading a whole file** gives `text or failure` (`read all from the file`) or `series of text or failure` (`read all lines from the file`, each line without its end), so it is handled. Failure categories: `"not-found"`, `"permission-denied"`, `"disk-error"`.

**Writing, appending, making and removing** are statements that can fail, so each goes inside a `Try`, or ends `… or pass the failure off.` in a fallible function; otherwise it is refused. `Write` creates or empties the file; `Append` adds to its end. A write creates the file, never the directory it is in. `Make the directory` makes no missing parents, and fails if the directory is there. `Remove the directory` fails on one that is not empty. Failure categories: `"not-found"`, `"already-there"`, `"not-empty"`, `"permission-denied"`, `"disk-error"`.

**A file opened as a stream**, `With the file … open for reading as <name>:`, is read a line at a time with `read a line from <name>` (a `voidable text`, `void` at the end), or with `read all from` and `read all lines from`. One opened `for writing` takes `Write <text> to <name>.`. The stream remembers where it got to, and is closed on every way out of the block, a failure, an exception or `Stop` included. Reading from a writable stream, writing to a readable one, and reading a line from a path rather than a stream are refused. A readable stream can be passed to a function as `the readable stream of text <name>`.

**`the contents of the directory <path>`** is `series of text or failure`: each entry, file or directory, as the path given joined to the entry's name, sorted the same way on both backends, without `.` and `..`. Failure categories: `"not-found"`, `"permission-denied"`.

**The path tests** give a `fact` and never fail. Something that is neither a file nor a directory, such as a device or a broken link, exists and is neither.

**`the current directory`** is a `voidable text`, void only if the directory was removed while the program ran. **`The current directory becomes <path>.`** changes it for every relative path afterwards, and can fail: `"not-found"`, `"not-a-directory"`, `"permission-denied"`, `"disk-error"`. A program has one current directory, so changing it inside a task, or after a rabbit has started one, races every running task; `cufet check` warns about both.

**Windows paths** in a quoted text need their backslashes doubled: write `<<C:\Windows>>`, `"C:\\Windows"` or `"C:/Windows"`.

## Examples

```cufet
Try to:
    Write "first\n" to the file "zz-notes.txt".
    Append "second\n" to the file "zz-notes.txt".
    Define lines as read all lines from the file "zz-notes.txt".
    State the number of lines.
    With the file "zz-notes.txt" open for reading as notes:
        State read a line from notes but void is "".
    Done.
    Remove the file "zz-notes.txt".
    State the path "zz-notes.txt" exists.
Done.
In case of failure:
    State "failed: {the message of the failure}".
Done.
```
```output
2
first
false
```

A failure, by category:

```cufet
Try to:
    State read all from the file "zz-not-there.txt".
Done.
In case of failure:
    State the category of the failure but void is "-".
Done.
```
```output
not-found
```

Refused: a write outside a `Try`.

```cufet-refused
Append "x" to the file "log.txt".
```

## See also

[`Try`](try.md) · [Failure](failure.md) · [Input](input.md) · [`Run` and pipes](run-and-pipes.md) · [`Remove`](remove.md)
