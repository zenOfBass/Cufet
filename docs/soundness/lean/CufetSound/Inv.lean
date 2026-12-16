import CufetSound.Machine
import CufetSound.CheckB
import CufetSound.Typed
/-
The state invariant of docs/SOUNDNESS.md, section 6 (W1 to W5), for the Lean machine. A state is
well formed relative to ghost information the machine does not keep: the type of each object
(`ty`), and for each frame the checker's environment at the point it has reached, the values it
was called with, and its function's summary.

With objects a name **leads to** a series: the series it holds, or the one its box's field holds,
or its crate's box's (`refs`). Every claim speaks of the series a value leads to. A function value
leads to its env and to all it captured.
-/
namespace Cufet

/-- Where an arena is on the stack, counted from the bottom. -/
def idxIn : List Nat → Nat → Option Nat
  | [], _ => none
  | x :: xs, a => if x = a then some 0 else (idxIn xs a).map (· + 1)

/-- An object's level: where the arena its header is in sits on the stack, or none if freed. -/
def objLev (s : St) (i : Nat) : Option Nat :=
  match s.heap[i]? with
  | some o => idxIn s.stack.toList o.hdr
  | none => none

/-- The series a value leads to: itself, or what its field holds. -/
def refs : Val → List Nat
  | .obj i => [i]
  | .box v => refs v
  | .crate v => refs v
  | .clo _ _ env vals => refs env ++ refs vals
  | .cap v rest => refs v ++ refs rest
  | _ => []

/-- What the certificate says of a function with no name: that capturing `caps`, with this body, it
is typed and checked, and stores into nothing but `T` (0 its argument, `k + 1` its `k`-th capture).
Every invariant below speaks of one certificate, so it is a class: there is one for the program. -/
class Cert where
  ok : List (String × Ty) → List Stmt → List Nat → Prop
  /-- The runtime: whether a series grows in its own arena. -/
  home : Bool

/-- What of a state never changes in a run, beside the program: the annotations, and the runtime. -/
abbrev St.fix (s : St) : Ann × Bool := (s.ann, s.home)

/-- A value with no function value in it. -/
def plainV : Val → Prop
  | .box v => plainV v
  | .crate v => plainV v
  | .clo _ _ _ _ => False
  | .cap _ _ => False
  | _ => True

/-- Where a region says what `v` leads to is, in a frame with base `base` called on `args`. -/
def place (s : St) (base : Nat) (args : List Val) : Reg → Val → Prop
  | .E k, v => ∀ j, j ∈ refs v → objLev s j = some (base + k)
  | .M k, v => ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base + k
  | .A i, v => ∀ j, j ∈ refs v → ∃ w, args[i]? = some w ∧ j ∈ refs w
  | .B ps, v => ∀ j, j ∈ refs v → ∃ i, i ∈ ps ∧ ∃ w j', args[i]? = some w ∧ j' ∈ refs w ∧
      ∃ l l', objLev s j = some l ∧ objLev s j' = some l' ∧ l ≤ l'
  | .F _ _ _ b, v => place s base args b v

/-- Where a spot says a captured value is. -/
def spotOK (s : St) (base : Nat) (args : List Val) : Spot → Val → Prop
  | .here k, w => place s base args (.E k) w
  | .par i, w => place s base args (.A i) w
  | .lost, _ => True

/-- W8 and W9, for a name that may hold a function value: one of this function's parameters, or one
whose stores are as the region says. -/
def fnOK [Cert] (s : St) (base : Nat) (args : List Val) (a : Bool) (sp : List Spot) (ps : List Nat) (v : Val) : Prop :=
  plainV v ∨ ∃ caps body env vs T, v = .clo caps body env (mkCaps vs) ∧ Cert.ok caps body T ∧
    ((a = true ∧ ∃ i, i ∈ ps ∧ args[i]? = some v) ∨
     (0 ∈ T → a = true) ∧
       ∀ k w, k + 1 ∈ T → vs[k]? = some w → ∃ p, p ∈ sp ∧ spotOK s base args p w)

/-- What a region claims of what a value is: no function value, or one whose stores it knows. -/
def kind [Cert] (s : St) (base : Nat) (args : List Val) : Reg → Val → Prop
  | .F a sp ps _, v => fnOK s base args a sp ps v
  | _, v => plainV v

/-- A value that leads nowhere and is no function. -/
def NoRef (v : Val) : Prop := plainV v ∧ refs v = []

/-- What a region claims of the value a name holds. -/
def claim [Cert] (s : St) (base : Nat) (args : List Val) : Option Reg → Val → Prop
  | none, v => NoRef v
  | some r, v => place s base args r v ∧ kind s base args r v

/-- The type of the series a value of type `t` leads to. -/
def leadTy : Ty → Ty
  | .B => .S
  | .C => .S
  | .T => .ST
  | .P => .MS
  | t => t

/-- A value a function captured, of type `t`, which is not a function's. -/
def capOK (s : St) (ty : Nat → Ty) (t : Ty) (w : Val) : Prop :=
  t ≠ .F ∧ plainV w ∧ ∀ j, j ∈ refs w → j < s.heap.size ∧ ty j = leadTy t

/-- A function value: certified, its env an object of no contents, and what it captured of the types
it was written to capture. -/
def cloOK [Cert] (s : St) (ty : Nat → Ty) (v : Val) : Prop :=
  ∃ caps body env vs, v = .clo caps body env (mkCaps vs) ∧ (∃ T, Cert.ok caps body T) ∧
    (∀ j, j ∈ refs env → j < s.heap.size ∧ ty j = .F) ∧ vs.length = caps.length ∧
    ∀ (k : Nat) (b : String × Ty) (w : Val), caps[k]? = some b → vs[k]? = some w → capOK s ty b.2 w

/-- A value of type `t`: it leads to series of the type `t` leads to, or to none. -/
def valOK [Cert] (s : St) (ty : Nat → Ty) (t : Ty) (v : Val) : Prop :=
  match t with
  | .F => NoRef v ∨ cloOK s ty v
  | t => plainV v ∧ ∀ j, j ∈ refs v → j < s.heap.size ∧ ty j = leadTy t

/-- A function value that stores into nothing it captured: the only kind a series or a caller gets. -/
def Kept [Cert] (v : Val) : Prop :=
  ∀ caps body env vs, v = .clo caps body env (mkCaps vs) → ∃ T, Cert.ok caps body T ∧
    ∀ (k : Nat) w, k + 1 ∈ T → vs[k]? = some w → False

/-- The type of what an object of type `T` holds leads to: text for a series of text, series of nodes
for a series of nodes, whose items each lead to one, series of number for every other that holds anything but functions. -/
def heldTy : Ty → Ty
  | .SX => .X
  | .ST => .ST
  | .MM => .MS
  | _ => .S

def keys (sc : List (String × Val)) : List String := sc.map (·.1)

/-- The ghost of a frame: the checker's environment at the point the frame has reached, the
values its function was called with, and the stores and returns of the function's summary. -/
structure FC where
  env : Env
  args : List Val
  T : List Nat
  R : Option RetSum
  /-- A method's frame, and whether its summary says it sets its receiver. -/
  meth : Bool := false
  O : Bool := false
  /-- The function parameters its summary says it casts below its top, keeps, or hands on so. -/
  D : List Nat := []

def ArenaOK (s : St) : Prop :=
  (∀ a, a ∈ s.stack.toList → a < s.arenas.size) ∧ s.stack.toList.Nodup ∧
  (∀ a (h : a < s.arenas.size), s.arenas[a].freed = false ↔ a ∈ s.stack.toList)

/-- W2 for the text keys `ks` a map `i` holds: each a text, at the map's level or a shallower one. -/
def KeysAt (s : St) (ty : Nat → Ty) (i : Nat) (ks : List Val) : Prop :=
  ∀ e, e ∈ ks → plainV e ∧ ∀ j, j ∈ refs e →
    j < s.heap.size ∧ ty j = .X ∧ ∀ l, objLev s i = some l → ∃ l', objLev s j = some l' ∧ l' ≤ l

/-- W1 (a buffer is in its header's arena), W2 and W2′ (what a series holds leads to series of
number, or text, no deeper; what a series of functions holds, to its env and captures no deeper), with the
heap's typing. -/
def HeapOK [Cert] (s : St) (ty : Nat → Ty) : Prop :=
  ∀ i (h : i < s.heap.size),
    s.heap[i].buf = s.heap[i].hdr ∧ s.heap[i].hdr < s.arenas.size ∧
    (ty i = .S → ∀ e, e ∈ s.heap[i].elems.toList → NoRef e) ∧
    (∀ e, e ∈ s.heap[i].elems.toList → ∀ j, j ∈ refs e →
      j < s.heap.size ∧ (ty i ≠ .SF → ty j = heldTy (ty i)) ∧ ∀ l, objLev s i = some l → ∃ l', objLev s j = some l' ∧ l' ≤ l) ∧
    (∀ e, e ∈ s.heap[i].elems.toList → (ty i ≠ .SF → plainV e) ∧ (ty i = .SF → valOK s ty .F e ∧ Kept e)) ∧
    KeysAt s ty i s.heap[i].tkeys.toList

/-- W9, for what a function was called with: each thing a function value stores into is at its base
exactly, and one it casts below its top stores into nothing it captured. -/
def FnArgs [Cert] (s : St) (base : Nat) (D : List Nat) (args : List Val) : Prop :=
  ∀ (i : Nat) (v : Val), args[i]? = some v → ∀ caps body env vs, v = .clo caps body env (mkCaps vs) →
    ∃ T, Cert.ok caps body T ∧
      (∀ k w, k + 1 ∈ T → vs[k]? = some w → ∀ j, j ∈ refs w → objLev s j = some base) ∧
      (i ∈ D → ∀ (k : Nat) w, k + 1 ∈ T → vs[k]? = some w → False)

/-- One frame, whose depth ends at `top`: W3, W4, W5, and its names matching the checker's. -/
def FrameOK [Cert] (s : St) (ty : Nat → Ty) (fr : Frame) (c : FC) (top : Nat) : Prop :=
  fr.base + c.env.d = top ∧
  (fr.scopes.map keys).flatten.Nodup ∧
  (∀ x, (c.env.types.lookup x).isSome ↔ x ∈ (fr.scopes.map keys).flatten) ∧
  (∀ x, (c.env.slot.lookup x).isSome ↔ (c.env.types.lookup x).isSome) ∧
  (∀ x t v, c.env.types.lookup x = some t → lookupIn fr.scopes x = some v →
    valOK s ty t v ∧
    (∃ sl, c.env.slot.lookup x = some sl ∧ sl ≤ c.env.d ∧
      ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ fr.base + sl) ∧
    claim s fr.base c.args (c.env.region.lookup x) v) ∧
  (∀ i v, c.args[i]? = some v → ∀ j, j ∈ refs v →
    ∃ l, objLev s j = some l ∧ l ≤ fr.base ∧ (i ∈ c.T → l = fr.base)) ∧
  FnArgs s fr.base c.D c.args

/-- Every frame, the running one first, each ending where the one above it starts. -/
def FramesOK [Cert] (s : St) (ty : Nat → Ty) : List Frame → List FC → Nat → Prop
  | [], [], _ => True
  | fr :: frs, c :: cs, top => FrameOK s ty fr c top ∧ FramesOK s ty frs cs fr.base
  | _, _, _ => False

def Inv [Cert] (s : St) (ty : Nat → Ty) (cs : List FC) : Prop :=
  ArenaOK s ∧ HeapOK s ty ∧ s.override = none ∧ 0 < s.stack.size ∧
  FramesOK s ty s.frames cs (s.stack.size - 1)

end Cufet
