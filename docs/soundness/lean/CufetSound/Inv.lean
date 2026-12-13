import CufetSound.Machine
import CufetSound.CheckB
import CufetSound.Typed
/-
The state invariant of docs/SOUNDNESS.md, section 6 (W1 to W5), for the Lean machine. A state is
well formed relative to ghost information the machine does not keep: the type of each object
(`ty`), and for each frame the checker's environment at the point it has reached, the values it
was called with, and its function's summary.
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

def isObj : Val → Bool
  | .obj _ => true
  | _ => false

/-- What a region claims of the value a name holds, in a frame with base `base` called on `args`. -/
def claim (s : St) (base : Nat) (args : List Val) : Option Reg → Val → Prop
  | none, v => isObj v = false
  | some (.E k), v => ∀ j, v = .obj j → objLev s j = some (base + k)
  | some (.M k), v => ∀ j, v = .obj j → ∃ l, objLev s j = some l ∧ l ≤ base + k
  | some (.A i), v => ∀ j, v = .obj j → args[i]? = some (.obj j)
  | some (.B ps), v => ∀ j, v = .obj j → ∃ i, i ∈ ps ∧ ∃ j', args[i]? = some (.obj j') ∧
      ∃ l l', objLev s j = some l ∧ objLev s j' = some l' ∧ l ≤ l'

/-- A value of type `t`: an object of that type, or no object. -/
def valOK (s : St) (ty : Nat → Ty) (t : Ty) (v : Val) : Prop :=
  ∀ j, v = .obj j → j < s.heap.size ∧ ty j = t

def keys (sc : List (String × Val)) : List String := sc.map (·.1)

/-- The ghost of a frame: the checker's environment at the point the frame has reached, the
values its function was called with, and the stores and returns of the function's summary. -/
structure FC where
  env : Env
  args : List Val
  T : List Nat
  R : Option RetSum

def ArenaOK (s : St) : Prop :=
  (∀ a, a ∈ s.stack.toList → a < s.arenas.size) ∧ s.stack.toList.Nodup ∧
  (∀ a (h : a < s.arenas.size), s.arenas[a].freed = false ↔ a ∈ s.stack.toList)

/-- W1 (a buffer is in its header's arena) and W2 (a series of series holds series no deeper),
with the heap's typing. -/
def HeapOK (s : St) (ty : Nat → Ty) : Prop :=
  ∀ i (h : i < s.heap.size),
    s.heap[i].buf = s.heap[i].hdr ∧ s.heap[i].hdr < s.arenas.size ∧
    (ty i = .S → ∀ e, e ∈ s.heap[i].elems.toList → isObj e = false) ∧
    (ty i = .SS → ∀ e, e ∈ s.heap[i].elems.toList → ∀ j, e = .obj j →
      j < s.heap.size ∧ ty j = .S ∧ ∀ l, objLev s i = some l → ∃ l', objLev s j = some l' ∧ l' ≤ l)

/-- One frame, whose depth ends at `top`: W3, W4, W5, and its names matching the checker's. -/
def FrameOK (s : St) (ty : Nat → Ty) (fr : Frame) (c : FC) (top : Nat) : Prop :=
  fr.base + c.env.d = top ∧
  (fr.scopes.map keys).flatten.Nodup ∧
  (∀ x, (c.env.types.lookup x).isSome ↔ x ∈ (fr.scopes.map keys).flatten) ∧
  (∀ x, (c.env.slot.lookup x).isSome ↔ (c.env.types.lookup x).isSome) ∧
  (∀ x t v, c.env.types.lookup x = some t → lookupIn fr.scopes x = some v →
    valOK s ty t v ∧
    (∃ sl, c.env.slot.lookup x = some sl ∧ sl ≤ c.env.d ∧
      ∀ j, v = .obj j → ∃ l, objLev s j = some l ∧ l ≤ fr.base + sl) ∧
    claim s fr.base c.args (c.env.region.lookup x) v) ∧
  (∀ i v, c.args[i]? = some v → ∀ j, v = .obj j →
    ∃ l, objLev s j = some l ∧ l ≤ fr.base ∧ (i ∈ c.T → l = fr.base))

/-- Every frame, the running one first, each ending where the one above it starts. -/
def FramesOK (s : St) (ty : Nat → Ty) : List Frame → List FC → Nat → Prop
  | [], [], _ => True
  | fr :: frs, c :: cs, top => FrameOK s ty fr c top ∧ FramesOK s ty frs cs fr.base
  | _, _, _ => False

def Inv (s : St) (ty : Nat → Ty) (cs : List FC) : Prop :=
  ArenaOK s ∧ HeapOK s ty ∧ s.override = none ∧ 0 < s.stack.size ∧
  FramesOK s ty s.frames cs (s.stack.size - 1)

end Cufet
