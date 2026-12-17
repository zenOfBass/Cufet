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
is typed and checked, and does nothing but what the summary says (0 is its argument, `k + 1` its `k`-th
capture).
Every invariant below speaks of one certificate, so it is a class: there is one for the program. -/
class Cert where
  ok : List (String × Ty) → List Stmt → Summary → Prop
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
  | .F _ _ _ b _, v => place s base args b v

/-- Where a spot says a captured value is. -/
def spotOK (s : St) (base : Nat) (args : List Val) : Spot → Val → Prop
  | .here k, w => place s base args (.E k) w
  | .par i, w => place s base args (.A i) w
  | .lost, _ => True

mutual
/-- A function value that stores into nothing it captured, itself or through one it casts: the only kind a
series or a caller gets. -/
def Kept [Cert] : Val → Prop
  | .clo caps body _ vals => ∃ sm, Cert.ok caps body sm ∧ KeptV sm 0 vals
  | _ => True

/-- The same of what it captured, from the `k`-th on. -/
def KeptV [Cert] (sm : Summary) : Nat → Val → Prop
  | k, .cap v rest => (k + 1 ∈ sm.stores → False) ∧ (k + 1 ∈ sm.casts → Kept v) ∧ (k + 1 ∈ sm.deep → Kept v) ∧
      KeptV sm (k + 1) rest
  | _, _ => True
end

mutual
/-- W8 and B42: each capture a function value may store into is as `P` says; so is each that a function
it captured and casts may store into, unless that one is of those `Q` knows; and one it casts below its
top, keeps or hands on so stores into nothing it captured. -/
def Sto [Cert] (P Q : Val → Prop) : Val → Prop
  | .clo caps body env vals => Q (.clo caps body env vals) ∨ ∃ sm, Cert.ok caps body sm ∧ StoV P Q sm 0 vals
  | _ => True

def StoV [Cert] (P Q : Val → Prop) (sm : Summary) : Nat → Val → Prop
  | k, .cap v rest => (k + 1 ∈ sm.stores → P v) ∧ (k + 1 ∈ sm.casts → Sto P Q v) ∧ (k + 1 ∈ sm.deep → Kept v) ∧
      StoV P Q sm (k + 1) rest
  | _, _ => True
end

/-- The region a part of a result says, when it is one fixed as the function was made. -/
def Piece.fixed : Piece → Option Reg
  | .at k => some (.E k)
  | .within k => some (.M k)
  | .par i => some (.A i)
  | .pars ps => some (.B ps)
  | _ => none

/-- B43: what a function value that captured `vs` gives back, by its summary, is among the parts `res`. -/
def ResOK (s : St) (base : Nat) (args : List Val) (res : List Piece) (ret : Option RetSum) (vs : List Val) : Prop :=
  .any ∈ res ∨ match ret with
  | none => True
  | some .fresh => .here ∈ res
  | some (.reg (.A 0)) => .arg ∈ res
  | some (.reg (.A (i + 1))) => ∃ p, p ∈ res ∧ ∃ r, p.fixed = some r ∧ ∀ w, vs[i]? = some w → place s base args r w
  | some (.reg (.B ps)) => (0 ∈ ps → .under ∈ res) ∧
      ∀ i, i + 1 ∈ ps → ∃ p, p ∈ res ∧ ∃ r, p.fixed = some r ∧ r.weaken = r ∧ ∀ w, vs[i]? = some w → place s base args r w
  | _ => .below ∈ res

/-- A value that is one of this function's parameters, of those in `ps`. -/
def IsPar (args : List Val) (ps : List Nat) (v : Val) : Prop := ∃ i, i ∈ ps ∧ args[i]? = some v

/-- A value some spot of `sp` is true of. -/
def AtSpot (s : St) (base : Nat) (args : List Val) (sp : List Spot) (w : Val) : Prop :=
  ∃ p, p ∈ sp ∧ spotOK s base args p w

/-- W8 and W9, for a name that may hold a function value: one of this function's parameters, or one
whose stores, and what it gives back, are as the region says. One said to be lost may not be cast, and
nothing is said of it. -/
def fnOK [Cert] (s : St) (base : Nat) (args : List Val) (a : Bool) (sp : List Spot) (ps : List Nat) (res : List Piece)
    (v : Val) : Prop :=
  plainV v ∨ ∃ caps body env vs sm, v = .clo caps body env (mkCaps vs) ∧ Cert.ok caps body sm ∧
    (.lost ∈ sp ∨ (a = true ∧ IsPar args ps v ∧ .any ∈ res) ∨
     (0 ∈ sm.stores → a = true) ∧ StoV (AtSpot s base args sp) (IsPar args ps) sm 0 (mkCaps vs) ∧
       ResOK s base args res sm.ret vs)

/-- What a region claims of what a value is: no function value, or one whose stores it knows. -/
def kind [Cert] (s : St) (base : Nat) (args : List Val) : Reg → Val → Prop
  | .F a sp ps _ res, v => fnOK s base args a sp ps res v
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

mutual
/-- A function value: certified, its env an object of no contents, and what it captured of the types
it was written to capture, a function value among them too. -/
def cloV [Cert] (n : Nat) (ty : Nat → Ty) : Val → Prop
  | .clo caps body env vals => (∃ sm, Cert.ok caps body sm) ∧ (∀ j, j ∈ refs env → j < n ∧ ty j = .F) ∧
      capsV n ty caps vals
  | _ => False

def capsV [Cert] (n : Nat) (ty : Nat → Ty) : List (String × Ty) → Val → Prop
  | [], .none => True
  | c :: cs, .cap w rest =>
    ((c.2 = .F ∧ (NoRef w ∨ cloV n ty w)) ∨ (c.2 ≠ .F ∧ plainV w ∧ ∀ j, j ∈ refs w → j < n ∧ ty j = leadTy c.2)) ∧
      capsV n ty cs rest
  | _, _ => False
end

/-- A value of type `t`: it leads to series of the type `t` leads to, or to none. -/
def valOK [Cert] (s : St) (ty : Nat → Ty) (t : Ty) (v : Val) : Prop :=
  match t with
  | .F => NoRef v ∨ cloV s.heap.size ty v
  | t => plainV v ∧ ∀ j, j ∈ refs v → j < s.heap.size ∧ ty j = leadTy t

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
  /-- And those it casts, or hands to a function. -/
  K : List Nat := []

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

/-- Each thing a value leads to is at level `l` exactly. -/
def AtLev (s : St) (l : Nat) (w : Val) : Prop := ∀ j, j ∈ refs w → objLev s j = some l

/-- W9, for what a function was called with: each thing a function value it casts stores into is at its
base exactly, and one it casts below its top stores into nothing it captured. -/
def FnArgs [Cert] (s : St) (base : Nat) (K D : List Nat) (args : List Val) : Prop :=
  ∀ (i : Nat) (v : Val), args[i]? = some v →
    (i ∈ K → Sto (AtLev s base) (fun _ => False) v) ∧ (i ∈ D → Kept v)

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
  FnArgs s fr.base c.K c.D c.args

/-- Every frame, the running one first, each ending where the one above it starts. -/
def FramesOK [Cert] (s : St) (ty : Nat → Ty) : List Frame → List FC → Nat → Prop
  | [], [], _ => True
  | fr :: frs, c :: cs, top => FrameOK s ty fr c top ∧ FramesOK s ty frs cs fr.base
  | _, _, _ => False

def Inv [Cert] (s : St) (ty : Nat → Ty) (cs : List FC) : Prop :=
  ArenaOK s ∧ HeapOK s ty ∧ s.override = none ∧ 0 < s.stack.size ∧
  FramesOK s ty s.frames cs (s.stack.size - 1)

end Cufet
