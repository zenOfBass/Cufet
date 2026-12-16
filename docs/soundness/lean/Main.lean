import CufetSound.Syntax
import CufetSound.Machine
import CufetSound.CheckB
import CufetSound.Read
import CufetSound.Typed
/-
The differential test: for each case `export.py` wrote, the Lean checker's verdict and annotations
and the Lean machine's verdicts must be the model's.

    lake exe difftest cases.txt
-/
open Cufet

def sorted (a : List Note) : List Note :=
  (a.toArray.qsort (fun x y => x.1 < y.1)).toList

/-- The Lean checker's annotations as the model writes them, which has none for a store it copies
nowhere and points nowhere. -/
def notes (a : Ann) : List Note :=
  (a.ov.map fun (sid, ov) => (sid, ov, (a.cp.lookup sid).bind id)).filter fun n => n.2.1.isSome || n.2.2.isSome

def main (args : List String) : IO UInt32 := do
  let some path := args.head? | do IO.eprintln "usage: difftest cases.txt"; return 2
  let lines ← IO.FS.lines path
  let mut n := 0
  let mut bad := 0
  let mut accepted := 0
  let mut unsafeAccepted := 0
  let mut untyped := 0
  for line in lines do
    if line.all Char.isWhitespace then continue
    let some sx := readLine line | do IO.eprintln s!"unreadable: {line.take 120}"; return 2
    let some c := Cufet.case sx | do IO.eprintln s!"not a case: {line.take 120}"; return 2
    n := n + 1
    if !typed c.prog then
      untyped := untyped + 1
      if untyped ≤ 3 then IO.println s!"case {n} is not typed: {line.take 400}"
    let (ok, ann) := checkB c.home c.prog
    let safe := isSafe c.home c.prog (if ok then ann else {})
    let plain := isSafe c.home c.prog {}
    if ok then accepted := accepted + 1
    if ok && !safe then unsafeAccepted := unsafeAccepted + 1
    let why :=
      (if ok != c.ok then [s!"checker: lean {ok}, model {c.ok}"] else []) ++
      (if ok && c.ok && sorted (notes ann) != sorted (c.ann.filter fun n => n.2.1.isSome || n.2.2.isSome) then [s!"annotations: lean {repr (sorted (notes ann))}, model {repr (sorted c.ann)}"] else []) ++
      (if safe != c.safe then [s!"safe: lean {safe}, model {c.safe}"] else []) ++
      (if plain != c.plain then [s!"plain: lean {plain}, model {c.plain}"] else [])
    if !why.isEmpty then
      bad := bad + 1
      if bad ≤ 5 then
        IO.println s!"case {n} differs: {why}"
        IO.println s!"  {line.take 600}"
  IO.println s!"{n} cases, {bad} differ, {untyped} not typed; the Lean checker accepted {accepted}, of which {unsafeAccepted} unsafe"
  return (if bad = 0 && untyped = 0 then 0 else 1)
