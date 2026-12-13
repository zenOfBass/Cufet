import CufetSound.EnvPres
/-
The machine's reads as they run in a well-formed state, and B2: an item is no deeper than the
series it is read from, so the series' region, weakened, is true of it.
-/
namespace Cufet

theorem frame_run {s : St} {fr : Frame} {frs : List Frame} (h : s.frames = fr :: frs) :
    frame s = .ok fr s := by
  simp [frame, h, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]

theorem lookup_run {s : St} {fr : Frame} {frs : List Frame} (h : s.frames = fr :: frs) {x : String} {v : Val}
    (hl : lookupIn fr.scopes x = some v) : lookup x s = .ok v s := by
  show EStateM.bind frame (fun fr => match lookupIn fr.scopes x with
    | some v => pure v
    | none => throw .halt) s = _
  unfold EStateM.bind
  rw [frame_run h]
  simp [hl, pure, EStateM.pure]

theorem chk_nonobj {s : St} {v : Val} (h : isObj v = false) : chk v s = .ok v s := by
  cases v with
  | obj i => simp [isObj] at h
  | none => rfl
  | num => rfl

theorem firstElem_run {s : St} {i : Nat} (hi : i < s.heap.size) {v : Val} (hv : s.heap[i].elems[0]? = some v) :
    firstElem (.obj i) s = .ok v s := by
  simp [firstElem, getObj, hi, hv, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get,
    pure, EStateM.pure]

/-- B2: what is read out of a series is no deeper than it, so the series' region, weakened, holds. -/
theorem claim_below {s : St} {base : Nat} {args : List Val} {w : Val} {jw lw : Nat}
    (hw : w = .obj jw) (hlw : objLev s jw = some lw) {j l : Nat} (hl : objLev s j = some l) (hle : l ≤ lw) :
    ∀ r, claim s base args (some r) w → claim s base args (some r.weaken) (.obj j)
  | .E k, h => by
    intro j' hj'; cases hj'
    have := h jw hw; rw [hlw] at this
    exact ⟨l, hl, by have := Option.some.inj this; omega⟩
  | .M k, h => by
    intro j' hj'; cases hj'
    obtain ⟨l0, hl0, hle0⟩ := h jw hw
    have e : l0 = lw := Option.some.inj (hl0.symm.trans hlw)
    exact ⟨l, hl, by omega⟩
  | .A i, h => by
    intro j' hj'; cases hj'
    exact ⟨i, by simp, jw, h jw hw, l, lw, hl, hlw, hle⟩
  | .B ps, h => by
    intro j' hj'; cases hj'
    obtain ⟨i, hi, j0, hj0, l1, l2, hl1, hl2, hle12⟩ := h jw hw
    have e : l1 = lw := Option.some.inj (hl1.symm.trans hlw)
    exact ⟨i, hi, j0, hj0, l, l2, hl, hl2, by omega⟩

end Cufet
