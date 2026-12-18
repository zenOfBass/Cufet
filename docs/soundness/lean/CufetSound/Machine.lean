import CufetSound.Syntax
/-
The machine of `regions.py` (class `Machine`): arenas that a `Return` merges down and `Done.` frees,
and series with a header and a buffer, each in an arena. It runs on either runtime. On that of 0.29.0
growth allocates in the arena on top, or where a store's annotation points it; on the one since
(`home`, `regions.HOME = 'forward'`) a series grows in the arena its header is in.

Written as total functions. `gas` bounds the depth of the interpreter's own recursion and is never
the reason a run of the model's programs stops: the model's limits are `fuel` (400 steps) and 41
frames, as in `regions.py`.

Objects are values: a box holds the series its field points at, a crate holds a box. `regions.py`
copies an object wherever it is stored, so no two names share one, but for a method's `one`, which
is the caller's box itself. Here a method's `one` is its own name, and when the method ends, by its
end or a `Return`, its value is put back in the caller's name. While it runs, the caller's name may
hold the box as it was; nothing reads it, and the callee's `one` holds what the caller's would.

A function value is a value too: its code, its env, and a copy of what it captured. The env is an
object of the heap with nothing in it, there for the arena it was made in; nothing writes into an env,
so what it holds can be kept beside it.

A task runs where it is started, to its end, in an arena and a frame of its own, as `regions.py` has
it. What it sees is deep-copied into that arena, a function value as itself, and what it gives back is
deep-copied out. `regions.py` copies that twice, to an envelope in no arena and from there to where it
is received; here it is copied once, before the task's arena goes. The envelope is read once and
written nowhere between, so the two leave the same.
-/
namespace Cufet

inductive Val where
  | none
  | num
  | obj (i : Nat)
  | box (items : Val)
  | crate (inner : Val)
  /-- A function value: what it captures and its body, its env (`none` when it captured nothing), and
  the values captured, a chain of `cap`. -/
  | clo (caps : List (String × Ty)) (body : List Stmt) (env : Val) (vals : Val)
  | cap (v rest : Val)
  deriving Repr, Inhabited

def mkCaps : List Val → Val
  | [] => .none
  | v :: vs => .cap v (mkCaps vs)

def capsOf : Val → List Val
  | .cap v rest => v :: capsOf rest
  | _ => []

/-- The series a value leads to: itself, or what its field holds. -/
def refs : Val → List Nat
  | .obj i => [i]
  | .box v => refs v
  | .crate v => refs v
  | .clo _ _ env vals => refs env ++ refs vals
  | .cap v rest => refs v ++ refs rest
  | _ => []

/-- An arena. One merged down is marked freed as well: its blocks have moved to the arena below,
and nothing names it any more. -/
structure Arena where
  freed : Bool := false
  deriving Repr, Inhabited

structure Obj where
  hdr : Nat
  /-- A map has two buffers, its keys' and its values', which are only ever allocated together, in one
  arena: one name speaks for both. -/
  buf : Nat
  elems : Array Val
  /-- A map's keys, each beside its value in `elems`; none for a series. -/
  keys : Array Nat := #[]
  /-- The keys of a map keyed by text, each a text of the heap. -/
  tkeys : Array Val := #[]
  /-- What a text says, so far as a key is told from another by it. -/
  text : Nat := 0
  deriving Repr, Inhabited

structure Frame where
  base : Nat                                  -- stack index on top when the call began
  scopes : List (List (String × Val))         -- innermost first
  deriving Repr, Inhabited

structure St where
  funcs : List Func
  ann : Ann
  realloc : Bool
  strong : Bool
  home : Bool                                 -- a series grows in its header's arena
  arenas : Array Arena
  stack : Array Nat                           -- arena ids, bottom first
  heap : Array Obj
  frames : List Frame                         -- running frame first
  override : Option Nat
  fuel : Int
  choices : Array Bool
  pos : Nat
  asked : Nat
  deriving Inhabited

inductive Stop where
  | halt          -- the run stopped itself: an item of an empty series, fuel, too many frames
  | freed         -- a freed object was reached
  | ret (v : Val) -- a Return on its way out
  | leave (stop : Bool) -- `Stop.` or `Skip.` on its way to its loop
  | failed        -- a failure on its way to its Try, or out of its function
  /-- An exception on its way to its Try. Out of a method, what the method had left in `one` by then,
  which is the caller's own box in the language. -/
  | raised (one : Option Val)
  deriving Repr, Inhabited

abbrev M := EStateM Stop St

def isFreed (s : St) (a : Nat) : Bool :=
  (s.arenas[a]?.map (·.freed)).getD true

def alive (s : St) (o : Obj) : Bool :=
  !isFreed s o.hdr && !isFreed s o.buf

def getObj (i : Nat) : M Obj := do
  match (← get).heap[i]? with
  | some o => pure o
  | none => throw .halt

def chk (v : Val) : M Val := do
  match v with
  | .obj i =>
    let o ← getObj i
    if alive (← get) o then pure v else throw .freed
  | _ => pure v

/-- Everything reachable from the values `work` is alive, the objects `seen` aside, which have been
looked at: a node may be in its own kids, and to follow it round would never end. -/
def deepW : Nat → List Val → List Nat → M Unit
  | 0, _, _ => pure ()
  | _ + 1, [], _ => pure ()
  | n + 1, .obj i :: work, seen =>
    if seen.contains i then deepW n work seen else do
    let _ ← chk (.obj i)
    let o ← getObj i
    deepW n (o.elems.toList ++ (o.tkeys.toList ++ work)) (i :: seen)
  | n + 1, .box v :: work, seen => deepW n (v :: work) seen
  | n + 1, .crate v :: work, seen => deepW n (v :: work) seen
  | n + 1, .clo _ _ env vals :: work, seen => deepW n (env :: capsOf vals ++ work) seen
  | n + 1, _ :: work, seen => deepW n work seen

def deep (n : Nat) (v : Val) : M Unit := deepW n [v] []

/-- Far more than `deepW` can use: it takes one for each value it meets, of which the 400 steps of a run
make and store a few hundred. -/
def deepFuel (_ : St) : Nat := 1000000

def checkEverything : M Unit := do
  let s ← get
  s.frames.forM fun fr => fr.scopes.forM fun sc => sc.forM fun b => deep (deepFuel s) b.2

def frame : M Frame := do
  match (← get).frames with
  | fr :: _ => pure fr
  | [] => throw .halt

def setFrame (fr : Frame) : M Unit :=
  modify fun s => { s with frames := match s.frames with
    | _ :: rest => fr :: rest
    | [] => [fr] }

def lookupIn : List (List (String × Val)) → String → Option Val
  | [], _ => none
  | sc :: rest, x => match sc.lookup x with
    | some v => some v
    | none => lookupIn rest x

def lookup (x : String) : M Val := do
  match lookupIn (← frame).scopes x with
  | some v => pure v
  | none => throw .halt

def assignIn : List (List (String × Val)) → String → Val → Option (List (List (String × Val)))
  | [], _, _ => none
  | sc :: rest, x, v =>
    if (sc.lookup x).isSome then some (sc.map (fun b => if b.1 == x then (b.1, v) else b) :: rest)
    else (assignIn rest x v).map (sc :: ·)

def assign (x : String) (v : Val) : M Unit := do
  let fr ← frame
  match assignIn fr.scopes x v with
  | some scs => setFrame { fr with scopes := scs }
  | none => throw .halt

def defineName (x : String) (v : Val) : M Unit := do
  let fr ← frame
  match fr.scopes with
  | sc :: rest => setFrame { fr with scopes := ((x, v) :: sc) :: rest }
  | [] => setFrame { fr with scopes := [[(x, v)]] }

/-- The arena an allocation made now lands in. -/
def arenaHere : M Nat := do
  let s ← get
  let idx := s.override.getD (s.stack.size - 1)
  match s.stack[idx]? with
  | some a => pure a
  | none => throw .halt

def newObj : M Val := do
  let a ← arenaHere
  let s ← get
  set { s with heap := s.heap.push { hdr := a, buf := a, elems := #[] } }
  pure (.obj s.heap.size)

def modifyObj (i : Nat) (f : Obj → Obj) : M Unit :=
  modify fun s => { s with heap := s.heap.modify i f }

/-- A new text in the arena on top, that says `n`. -/
def newText (n : Nat) : M Val := do
  let o ← newObj
  match o with
  | .obj i => modifyObj i fun ob => { ob with text := n }
  | _ => pure ()
  pure o

/-- What the message of an exception says: not what any key does. -/
def message : Nat := 1000

def annOf (s : St) (sid : Nat) : Option Nat :=
  ((s.ann.ov.lookup sid).bind id)

/-- A store into `o` grows it: its buffer moves to its header's arena, on the runtime that has it so;
else to where the annotation points, or to the top. -/
def grow (sid : Nat) (o : Val) : M Unit := do
  let s ← get
  if !s.realloc then return
  match o with
  | .obj i =>
    if s.home then modifyObj i fun ob => { ob with buf := ob.hdr } else do
    let saved := s.override
    match annOf s sid with
    | some k => set { s with override := some ((← frame).base + k) }
    | none => pure ()
    let a ← arenaHere
    modifyObj i fun ob => { ob with buf := a }
    modify fun s => { s with override := saved }
  | _ => pure ()

def append (o : Val) (v : Val) : M Unit := do
  match o with
  | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.push v }
  | _ => throw .halt

/-- A new key of a map, its value to be put after the last. -/
def pushKey (o : Val) (k : Nat) : M Unit := do
  match o with
  | .obj i => modifyObj i fun ob => { ob with keys := ob.keys.push k }
  | _ => throw .halt

/-- Where a map has the key `k`. -/
def Obj.at (ob : Obj) (k : Nat) : Option Nat := ob.keys.findIdx? (· == k)

def pushKeyT (o : Val) (k : Val) : M Unit := do
  match o with
  | .obj i => modifyObj i fun ob => { ob with tkeys := ob.tkeys.push k }
  | _ => throw .halt

/-- What a text says. -/
def textOf (k : Val) : M Nat := do
  match (← chk k) with
  | .obj i => do pure (← getObj i).text
  | _ => throw .halt

/-- Where, from the `n`-th on, the texts `ks` have one that says `want`. -/
def findText (want : Nat) : List Val → Nat → M (Option Nat)
  | [], _ => pure none
  | k :: ks, n => do
    if (← textOf k) = want then pure (some n) else findText want ks (n + 1)

/-- An entry of a map taken away: both buffers close up, and nothing is allocated. -/
def Obj.without (ob : Obj) (j : Nat) : Obj :=
  { ob with
    elems := ob.elems.eraseIdxIfInBounds j
    keys := ob.keys.eraseIdxIfInBounds j
    tkeys := ob.tkeys.eraseIdxIfInBounds j }

def dropEntry (o : Val) (j : Nat) : M Unit := do
  match o with
  | .obj i => modifyObj i fun ob => ob.without j
  | _ => throw .halt

def firstElem (o : Val) : M Val := do
  match o with
  | .obj i =>
    match (← getObj i).elems[0]? with
    | some v => pure v
    | none => throw .halt
  | _ => throw .halt

def choose : M Bool := do
  let s ← get
  let bit := s.choices[s.pos]?.getD false
  set { s with asked := s.asked + 1, pos := s.pos + 1 }
  pure bit

def pushArena : M Unit :=
  modify fun s => { s with arenas := s.arenas.push {}, stack := s.stack.push s.arenas.size }

def popFreed : M Unit :=
  modify fun s =>
    let a := s.stack.back!
    { s with stack := s.stack.pop, arenas := s.arenas.modify a fun r => { r with freed := true } }

/-- A merge (F3): every block of the top arena moves to the one below. `regions.py` leaves the merged
arena behind, pointing at the one below (`find`); here each object that named it names the one below
instead, which every later read of it comes to the same. -/
def popMerged : M Unit :=
  modify fun s =>
    let a := s.stack.back!
    let st := s.stack.pop
    let p := st.back!
    let mv (x : Nat) := if x = a then p else x
    { s with stack := st, arenas := s.arenas.modify a fun r => { r with freed := true },
             heap := s.heap.map fun o => { o with hdr := mv o.hdr, buf := mv o.buf } }

def pushScope : M Unit := do
  let fr ← frame
  setFrame { fr with scopes := [] :: fr.scopes }

def popScope : M Unit := do
  let fr ← frame
  setFrame { fr with scopes := fr.scopes.drop 1 }

/-- Back to the `n` outermost scopes: where a loop, a Try or a rabbit caught or let through what
left the blocks inside it, each of which closes its scope as it is left. -/
def trimScopes (n : Nat) : M Unit := do
  let fr ← frame
  setFrame { fr with scopes := fr.scopes.drop (fr.scopes.length - n) }

/-- The names `For each` gives its `k`-th row of `ob`, and their values. -/
def rowScope (row : String) (key : Option String) (ob : Obj) (k : Nat) : Option (List (String × Val)) :=
  match key with
  | none => ob.elems[k]?.map fun v => [(row, v)]
  | some kn => ob.elems[k]?.bind fun v => ob.tkeys[k]?.map fun t => [(kn, t), (row, v)]

/-- A scope holding a row's names, as `For each` opens. -/
def pushRow (sc : List (String × Val)) : M Unit := do
  let fr ← frame
  setFrame { fr with scopes := sc :: fr.scopes }

/-- The values of a call's arguments, each name looked up. -/
def lookupAll : List String → M (List Val)
  | [] => pure []
  | a :: rest => do
    let v ← lookup a
    let vs ← lookupAll rest
    pure (v :: vs)

/-- Each of a list copied by `f`. -/
def copyL (f : Val → M Val) : List Val → M (List Val)
  | [] => pure []
  | v :: vs => do
    let v' ← f v
    let vs' ← copyL f vs
    pure (v' :: vs')

/-- `v` deep-copied into the arena `a`, a function value with its env and what it captured (since
2026-12-17: before, a function value crossed into a task as itself). `path` is the objects it is inside:
a node in its own kids has no end to its copy, and the run stops itself there, as the program does. -/
def copyV : Nat → Nat → List Nat → Val → M Val
  | 0, _, _, _ => throw .halt
  | g + 1, a, path, .obj i => do
    let _ ← chk (.obj i)
    if path.contains i then throw .halt else do
    let o ← getObj i
    let es ← copyL (copyV g a (i :: path)) o.elems.toList
    let ts ← copyL (copyV g a (i :: path)) o.tkeys.toList
    let s ← get
    set { s with heap := s.heap.push { hdr := a, buf := a, elems := es.toArray, keys := o.keys, tkeys := ts.toArray, text := o.text } }
    pure (.obj s.heap.size)
  | g + 1, a, path, .box v => do pure (.box (← copyV g a path v))
  | g + 1, a, path, .crate v => do pure (.crate (← copyV g a path v))
  | g + 1, a, path, .clo caps body env vals => do
    -- a new env, in `a`, for the copies of what it captured; none when it captured nothing
    let env' ← (if (refs env).isEmpty then pure env else do
      let s ← get
      set { s with heap := s.heap.push { hdr := a, buf := a, elems := #[] } }
      pure (.obj s.heap.size) : M Val)
    let vals' ← copyV g a path vals
    pure (.clo caps body env' vals')
  | g + 1, a, path, .cap v rest => do
    let v' ← copyV g a path v
    let rest' ← copyV g a path rest
    pure (.cap v' rest')
  | _ + 1, _, _, v => pure v

/-- A text on its way into `o`, or into a name, copied first where its store says. -/
def copyTo (sid : Nat) (v o : Val) : M Val := do
  let s ← get
  match (s.ann.cp.lookup sid).bind id with
  | some (.depth k) => do
    match s.stack[(← frame).base + k]? with
    | some a => copyV (deepFuel s) a [] v
    | none => throw .halt
  | some .home => match o with
    | .obj i => do
      let ob ← getObj i
      copyV (deepFuel s) ob.hdr [] v
    | _ => throw .halt
  | none => pure v

/-- Every name of a scope, its value copied into `a`. -/
def copyNames (g a : Nat) : List (String × Val) → M (List (String × Val))
  | [] => pure []
  | (x, v) :: rest => do
    let v' ← copyV g a [] v
    let rest' ← copyNames g a rest
    pure ((x, v') :: rest')

def pushFrame (sc : List (String × Val)) : M Unit :=
  modify fun s => { s with frames := { base := s.stack.size - 1, scopes := [sc] } :: s.frames }

/-- The arena below the top one: what is on top where a task's result is received. -/
def arenaBelow : M Nat := do
  let s ← get
  match s.stack[s.stack.size - 2]? with
  | some a => pure a
  | none => throw .halt

def popFrame : M Unit := modify fun s => { s with frames := s.frames.drop 1 }

def lookupFunc (f : String) : M Func := do
  match (← get).funcs.find? (·.name == f) with
  | some fn => pure fn
  | none => throw .halt

/-- A function with no name, made here: its env is allocated here, when it captures anything. -/
def makeLam (caps : List (String × Ty)) (body : List Stmt) : M Val := do
  let vs ← lookupAll (caps.map (fun q : String × Ty => q.1))
  let env ← (if caps.isEmpty then pure .none else newObj : M Val)
  pure (.clo caps body env (mkCaps vs))

/-- What a method leaves in `one`, read as it ends; nothing for any other function. -/
def recvOut (fn : Func) : M (Option Val) :=
  if isMethod fn.name then
    match fn.params with
    | (x, _) :: _ => do pure (some (← lookup x))
    | [] => pure none
  else pure none

/-- What a method left in its receiver, put in the caller's name for it. -/
def putBack (args : List String) (o : Option Val) : M Unit :=
  match args, o with
  | a :: _, some v => assign a v
  | _, _ => pure ()

mutual
  def evalE : Nat → Expr → M Val
    | 0, _ => throw .halt
    | _ + 1, .num => pure .num
    | _ + 1, .var x => lookup x
    | _ + 1, .new _ => newObj
    | _ + 1, .item x => do
      let o ← chk (← lookup x)
      firstElem o
    | g + 1, .call f args => do
      let vs ← lookupAll args
      let r ← callF g f vs
      pure r.1
    | g + 1, .newbox e => do
      let v ← evalE g e
      pure (.box v)
    | _ + 1, .field x => do
      match (← lookup x) with
      | .box v => pure v
      | _ => throw .halt
    | g + 1, .newcrate e => do
      let v ← evalE g e
      pure (.crate v)
    | _ + 1, .inner x => do
      match (← lookup x) with
      | .crate v => pure v
      | _ => throw .halt
    | g + 1, .off f args => do
      let vs ← lookupAll args
      let r ← callF g f vs
      pure r.1
    | g + 1, .orelse f args e => do
      let vs ← lookupAll args
      tryCatch (do let r ← callF g f vs; pure r.1) fun
        | .failed => evalE g e
        | e => throw e
    | g + 1, .entry x k e => do
      match (← chk (← lookup x)) with
      | .obj i => do
        let ob ← getObj i
        match ob.at k with
        | some j => match ob.elems[j]? with
          | some v => pure v
          | none => throw .halt
        | none => evalE g e
      | _ => throw .halt
    | g + 1, .castg f x => do
      let v ← lookup f
      let a ← lookup x
      castF g v a
    | _ + 1, .newk n => newText n
    | g + 1, .entryt x key e => do
      let o ← chk (← lookup x)
      let want ← textOf (← evalE g key)
      match o with
      | .obj i => do
        let ob ← getObj i
        match (← findText want ob.tkeys.toList 0) with
        | some j => match ob.elems[j]? with
          | some v => pure v
          | none => throw .halt
        | none => evalE g e
      | _ => throw .halt
    | _ + 1, .itemf x => do
      match (← lookup x) with
      | .box v => do firstElem (← chk v)
      | _ => throw .halt
    | g + 1, .entryf x k e => do
      match (← lookup x) with
      | .box v => do
        match (← chk v) with
        | .obj i => do
          let ob ← getObj i
          match ob.at k with
          | some j => match ob.elems[j]? with
            | some v => pure v
            | none => throw .halt
          | none => evalE g e
        | _ => throw .halt
      | _ => throw .halt

  /-- A call: its result, and for a method what it left in `one`. -/
  def callF : Nat → String → List Val → M (Val × Option Val)
    | 0, _, _ => throw .halt
    | g + 1, f, vs => do
      let fn ← lookupFunc f
      enterF g fn vs

  /-- A function's body run on the values `vs`, in a frame of its own. -/
  def enterF : Nat → Func → List Val → M (Val × Option Val)
    | 0, _, _ => throw .halt
    | g + 1, fn, vs => do
      let s ← get
      if s.frames.length > 40 then throw .halt else do
        set { s with frames := { base := s.stack.size - 1, scopes := [(fn.params.map (fun q : String × Ty => q.1)).zip vs] } :: s.frames }
        tryCatch (do runBlock g fn.body; let o ← recvOut fn; popFrame; pure (Val.none, o)) fun
          | .ret v => do let o ← recvOut fn; popFrame; pure (v, o)
          | .failed => do popFrame; throw .failed        -- passed off: it leaves the function
          | .raised _ => do trimScopes 1; let o ← recvOut fn; popFrame; throw (.raised o)
          | e => throw e

  /-- A function value cast on `a`: its env is read, and its body run on `a` and what it captured. What
  it gives back, if it is one that does. -/
  def castF : Nat → Val → Val → M Val
    | 0, _, _ => throw .halt
    | g + 1, f, a => do
      deep (deepFuel (← get)) f
      match f with
      | .clo caps body _ vals => do
        let r ← enterF g (lamFn caps body) (a :: capsOf vals)
        pure (if (lamRet body).isSome then r.1 else .none)
      | _ => throw .halt

  /-- Each of `fs` cast on a new series. -/
  def castAll : Nat → List Val → M Unit
    | 0, _ => throw .halt
    | _ + 1, [] => pure ()
    | g + 1, f :: rest => do
      let a ← newObj
      let _ ← castF g f a
      castAll g rest

  def runBlock : Nat → List Stmt → M Unit
    | 0, _ => throw .halt
    | _ + 1, [] => pure ()
    | g + 1, s :: rest => do
      step g s
      runBlock g rest

  def step : Nat → Stmt → M Unit
    | 0, _ => throw .halt
    | g + 1, st => do
      let s ← get
      set { s with fuel := s.fuel - 1 }
      if s.fuel - 1 < 0 then throw .halt else do
      (match st with
      | .define _ x _ e => do
        let v ← evalE g e
        defineName x v
      | .set _ x e => do
        let v ← evalE g e
        assign x v
      | .ins sid x e => do
        let v ← evalE g e
        let o ← chk (← lookup x)
        grow sid o
        append o v
      | .seti _ x e => do
        let v ← evalE g e
        let o ← chk (← lookup x)
        let _ ← firstElem o
        match o with
        | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.set! 0 v }
        | _ => throw .halt
      | .insitem sid x e => do
        let v ← evalE g e
        let outer ← chk (← lookup x)
        let o ← chk (← firstElem outer)
        grow sid o
        append o v
      | .rabbit _ body => do
        pushArena
        let n := (← frame).scopes.length
        tryCatch (do pushScope; runBlock g body; popScope) fun
          | .ret v => do popMerged; throw (.ret v)
          | e => do trimScopes n; popFreed; throw e
        popFreed
      | .ite _ yes no => do
        let b ← choose
        pushScope
        runBlock g (if b then yes else no)
        popScope
      | .ret _ e => do
        let v ← evalE g e
        throw (.ret v)
      | .use _ x => do
        deep (deepFuel (← get)) (← lookup x)
      | .calls _ f args => do
        let vs ← lookupAll args
        let _ ← callF g f vs
      | .setf _ x e => do
        let v ← evalE g e
        match (← lookup x) with
        | .box _ => assign x (.box v)
        | _ => throw .halt
      | .insf sid x e => do
        let v ← evalE g e
        match (← lookup x) with
        | .box o0 => do
          let o ← chk o0
          grow sid o
          append o v
        | _ => throw .halt
      | .setin _ x e => do
        let v ← evalE g e
        match (← lookup x) with
        | .crate _ => assign x (.crate v)
        | _ => throw .halt
      | .callm _ f args => do
        let vs ← lookupAll args
        let r ← tryCatch (callF g f vs) fun
          | .raised o => do putBack args o; throw (.raised none)
          | e => throw e
        putBack args r.2
      | .loop _ body => loopTurns g 3 body
      | .each _ row key whole x body => do
        match (← chk (← lookup x)) with
        | .obj i => do
          let n := (← getObj i).elems.size
          eachTurns g i 0 n row key whole body
        | _ => throw .halt
      | .stop _ => throw (.leave true)
      | .skip _ => throw (.leave false)
      | .fail _ => do
        if (← choose) then throw .failed else pure ()
      | .tryf _ body handler => do
        let n := (← frame).scopes.length
        tryCatch (do pushScope; runBlock g body; popScope) fun
          | .failed => do trimScopes n; pushScope; runBlock g handler; popScope
          | e => throw e
      | .deflam _ x caps body => do
        let v ← makeLam caps body
        defineName x v
      | .retlam _ caps body => do
        let v ← makeLam caps body
        throw (.ret v)
      | .callf _ f x => do
        let v ← lookup f
        let a ← lookup x
        let _ ← castF g v a
      | .usef _ f => do
        let v ← lookup f
        let a ← newObj
        let _ ← castF g v a
      | .useg _ f => do
        let v ← lookup f
        let a ← newObj
        let r ← castF g v a
        deep (deepFuel (← get)) r
      | .usefs _ x => do
        match (← chk (← lookup x)) with
        | .obj i => castAll g (← getObj i).elems.toList
        | _ => throw .halt
      | .callsoff _ f args => do
        let vs ← lookupAll args
        let _ ← callF g f vs
      | .put sid x k e => do
        let v ← evalE g e
        match (← chk (← lookup x)) with
        | .obj i => do
          let ob ← getObj i
          match ob.at k with
          | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
          | none => do
            grow sid (.obj i)
            pushKey (.obj i) k
            append (.obj i) v
        | _ => throw .halt
      | .task _ body x _ => do
        let fr ← frame
        pushArena
        let a ← arenaHere
        let sc ← copyNames (deepFuel (← get)) a fr.scopes.flatten
        pushFrame sc
        -- a task is left by its end alone: a `Return`, a `Stop` or a failure in one is not a program
        tryCatch (runBlock g body) fun
          | .freed => throw .freed
          | .raised _ => do popFrame; popFreed; throw (.raised none)  -- the task ends, and raises where it is
          | _ => throw .halt
        let v ← lookup given
        popFrame
        let below ← arenaBelow
        let v' ← copyV (deepFuel (← get)) below [] v
        popFreed
        defineName x v'
      | .putf sid x k e => do
        let v ← evalE g e
        match (← lookup x) with
        | .box o0 => do
          match (← chk o0) with
          | .obj i => do
            let ob ← getObj i
            match ob.at k with
            | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
            | none => do
              grow sid (.obj i)
              pushKey (.obj i) k
              append (.obj i) v
          | _ => throw .halt
        | _ => throw .halt
      | .putt sid x key e => do
        let k ← evalE g key
        let v ← evalE g e
        let o ← chk (← lookup x)
        let k' ← copyTo sid k o
        let want ← textOf k'
        match o with
        | .obj i => do
          let ob ← getObj i
          match (← findText want ob.tkeys.toList 0) with
          | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
          | none => do
            grow sid o
            pushKeyT o k'
            append o v
        | _ => throw .halt
      | .remk _ x k => do
        let o ← chk (← lookup x)
        match o with
        | .obj i => do
          match (← getObj i).at k with
          | some j => dropEntry o j
          | none => pure ()
        | _ => throw .halt
      | .remt _ x key => do
        let o ← chk (← lookup x)
        let want ← textOf (← evalE g key)
        match o with
        | .obj i => do
          match (← findText want (← getObj i).tkeys.toList 0) with
          | some j => dropEntry o j
          | none => pure ()
        | _ => throw .halt
      | .insx sid x e => do
        let v ← evalE g e
        let o ← chk (← lookup x)
        let v' ← copyTo sid v o
        grow sid o
        append o v'
      | .setix sid x e => do
        let v ← evalE g e
        let o ← chk (← lookup x)
        let _ ← firstElem o
        let v' ← copyTo sid v o
        match o with
        | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.set! 0 v' }
        | _ => throw .halt
      | .setx sid x e => do
        let v ← evalE g e
        let v' ← copyTo sid v .none
        assign x v'
      | .raise _ => do
        if (← choose) then throw (.raised none) else pure ()
      | .tryx _ m body handler sup => do
        let n := (← frame).scopes.length
        tryCatch (do pushScope; runBlock g body; popScope) fun
          | .raised _ => do
            trimScopes n
            let v ← newText message
            pushRow [(m, v)]
            runBlock g handler
            popScope
            if sup then pure () else throw (.raised none)
          | e => throw e
      | .failoff _ => do
        if (← choose) then throw .failed else pure ())
      let s' ← get
      if s'.strong then checkEverything else pure ()

  /-- Up to `n` more turns of a While: the run decides whether each is taken. -/
  def loopTurns : Nat → Nat → List Stmt → M Unit
    | 0, _, _ => throw .halt
    | _ + 1, 0, _ => pure ()
    | g + 1, n + 1, body => do
      if !(← choose) then pure () else do
      let d := (← frame).scopes.length
      let more ← tryCatch (do pushScope; runBlock g body; popScope; pure true) fun
        | .leave stop => do trimScopes d; pure !stop
        | e => throw e
      if more then loopTurns g n body else pure ()

  /-- The turns of a For each from the `k`-th item of `i`, of the `n` it had at the start. -/
  def eachTurns : Nat → Nat → Nat → Nat → String → Option String → Bool → List Stmt → M Unit
    | 0, _, _, _, _, _, _, _ => throw .halt
    | g + 1, i, k, n, row, key, whole, body => do
      let ob ← getObj i
      if whole && ob.elems.size != n then throw .halt else
      if k ≥ n then pure () else
      match rowScope row key ob k with
      | none => pure ()
      | some sc => do
        sc.forM fun b => do let _ ← chk b.2
        let d := (← frame).scopes.length
        pushRow sc
        let more ← tryCatch (do runBlock g body; trimScopes d; pure true) fun
          | .leave stop => do trimScopes d; pure !stop
          | e => throw e
        if more then eachTurns g i (k + 1) n row key whole body else pure ()
end

inductive Outcome where
  | ok
  | bad       -- reached a freed object
  deriving DecidableEq, Repr

def gas0 : Nat := 1000000

def run (home : Bool) (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool) : Outcome × Nat :=
  let s0 : St := { funcs := p.funcs, ann := ann, realloc := realloc, strong := true, home := home,
                   arenas := #[{}], stack := #[0], heap := #[], frames := [{ base := 0, scopes := [[]] }],
                   override := none, fuel := 400, choices := choices, pos := 0, asked := 0 }
  let prog : M Unit := do
    runBlock gas0 p.main
    if (← get).strong then checkEverything
  match prog.run s0 with
  | .ok _ s => (.ok, s.asked)
  | .error .freed s => (.bad, s.asked)
  | .error _ s => (.ok, s.asked)

/-- Every bit string of length `n`. -/
def tails : Nat → List (List Bool)
  | 0 => [[]]
  | n + 1 => (tails n).flatMap fun t => [false :: t, true :: t]

/-- `regions.is_safe`: every run the choices can make, with and without reallocation on growth. -/
def isSafe (home : Bool) (p : Prog) (ann : Ann) : Bool := Id.run do
  for realloc in [true, false] do
    let mut pending : List (List Bool) := [[]]
    let mut seen : List (List Bool) := []
    for _ in [0:100000] do
      match pending with
      | [] => break
      | ch :: rest =>
        pending := rest
        if seen.contains ch then continue
        seen := ch :: seen
        let (out, asked) := run home p ann ch.toArray realloc
        if out == .bad then return false
        if asked > ch.length && ch.length < 10 then
          for t in tails (min asked 10 - ch.length) do
            pending := (ch ++ t) :: pending
  return true

end Cufet
