import CufetSound.Regions
/-
The machine's writes: a new series, a store's growth, `Insert` and `Item 1 of x becomes`.
-/
namespace Cufet

theorem getElem?_toList_eq {a : Array Nat} {k : Nat} : a.toList[k]? = a[k]? := by
  simp

/-- `newObj`: a new, empty series in the arena on top. -/
def allocd (s : St) : St :=
  let a := s.stack[s.stack.size - 1]!
  { s with heap := s.heap.push { hdr := a, buf := a, elems := #[] } }

theorem newObj_run {s : St} (ho : s.override = none) (hs : 0 < s.stack.size) :
    newObj s = .ok (.obj s.heap.size) (allocd s) := by
  have hget : s.stack[s.stack.size - 1]? = some s.stack[s.stack.size - 1]! := by
    rw [getElem!_pos s.stack (s.stack.size - 1) (by omega)]; simp
  simp [newObj, arenaHere, allocd, ho, hget, bind, EStateM.bind, get, getThe, MonadStateOf.get,
    EStateM.get, set, MonadStateOf.set, EStateM.set, pure, EStateM.pure]

theorem objLev_allocd_old {s : St} {j : Nat} (hj : j < s.heap.size) : objLev (allocd s) j = objLev s j := by
  unfold objLev
  simp [allocd, Array.getElem?_push, hj, Nat.ne_of_lt hj]

theorem top_of_toList {s : St} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t]) :
    s.stack[s.stack.size - 1]! = t := by
  have := back_of_toList hs
  simpa [Array.back!] using this

theorem objLev_allocd_new {s : St} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t]) (htL : t ∉ L) :
    objLev (allocd s) s.heap.size = some L.length := by
  unfold objLev
  simp only [allocd, Array.getElem?_push, ↓reduceIte, top_of_toList hs]
  simp only [hs]
  exact idxIn_append_self L t htL

/-- The typing after a new object of type `t`. -/
def tyNew (s : St) (ty : Nat → Ty) (t : Ty) : Nat → Ty := fun j => if j = s.heap.size then t else ty j

theorem Extends_tyNew (s : St) (ty : Nat → Ty) (t : Ty) : Extends s ty (tyNew s ty t) := by
  intro j hj; simp [tyNew, Nat.ne_of_lt hj]

theorem Keeps_allocd (s : St) (K : Nat) : Keeps s (allocd s) K := by
  refine ⟨by simp [allocd], ?_⟩
  intro j l hl _
  rw [objLev_allocd_old (objLev_lt hl)]; exact hl

theorem HeapOK_allocd {s : St} {ty : Nat → Ty} {L : List Nat} {t : Nat} (ha : ArenaOK s)
    (hs : s.stack.toList = L ++ [t]) (hh : HeapOK s ty) (T : Ty) : HeapOK (allocd s) (tyNew s ty T) := by
  intro i hi
  have hsz : (allocd s).heap.size = s.heap.size + 1 := by simp [allocd]
  by_cases hlt : i < s.heap.size
  · obtain ⟨h1, h2, h3, h4⟩ := hh i hlt
    have hget : (allocd s).heap[i] = s.heap[i] := by simp [allocd, Array.getElem_push_lt hlt]
    have hty : tyNew s ty T i = ty i := by simp [tyNew, Nat.ne_of_lt hlt]
    rw [hget, hty]
    refine ⟨h1, h2, h3, ?_⟩
    intro hS e he j hj
    obtain ⟨a, b, c⟩ := h4 hS e he j hj
    refine ⟨by omega, by simp [tyNew, Nat.ne_of_lt a, b], ?_⟩
    intro l hl
    rw [objLev_allocd_old hlt] at hl
    obtain ⟨l', hl', hle⟩ := c l hl
    exact ⟨l', by rw [objLev_allocd_old a]; exact hl', hle⟩
  · have he : i = s.heap.size := by omega
    subst he
    have hget : (allocd s).heap[s.heap.size] = { hdr := t, buf := t, elems := #[] } := by
      simp [allocd, top_of_toList hs]
    rw [hget]
    refine ⟨rfl, ha.1 t (by rw [hs]; simp), ?_, ?_⟩
    · intro _ e he; simp at he
    · intro _ e he; simp at he

/-- `append`: `Insert v into` the series `i`. -/
def appended (s : St) (i : Nat) (v : Val) : St :=
  { s with heap := s.heap.modify i fun ob => { ob with elems := ob.elems.push v } }

theorem append_run (s : St) (i : Nat) (v : Val) : append (.obj i) v s = .ok () (appended s i v) := rfl

theorem objLev_appended (s : St) (i : Nat) (v : Val) (j : Nat) : objLev (appended s i v) j = objLev s j := by
  unfold objLev
  simp only [appended, Array.getElem?_modify]
  cases s.heap[j]? with
  | none => simp
  | some o => by_cases h : i = j <;> simp [h]

theorem SameLev_appended (s : St) (i : Nat) (v : Val) : SameLev s (appended s i v) :=
  ⟨by simp [appended], objLev_appended s i v⟩

/-- What a value put into the series `i` must be: no object if `i` holds numbers; else a series of
number no deeper than `i`. -/
def Fits (s : St) (ty : Nat → Ty) (i : Nat) (v : Val) : Prop :=
  (ty i = .S → isObj v = false) ∧
  (ty i = .SS → ∀ j, v = .obj j → j < s.heap.size ∧ ty j = .S ∧
    ∀ l, objLev s i = some l → ∃ l', objLev s j = some l' ∧ l' ≤ l)

theorem HeapOK_appended {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) {i : Nat} {v : Val}
    (hv : Fits s ty i v) : HeapOK (appended s i v) ty := by
  intro k hk
  have hk' : k < s.heap.size := by simpa [appended] using hk
  obtain ⟨h1, h2, h3, h4⟩ := hh k hk'
  have hsz : (appended s i v).heap.size = s.heap.size := by simp [appended]
  have hlev := objLev_appended s i v
  by_cases e : k = i
  · subst e
    have hget : (appended s k v).heap[k] = { s.heap[k] with elems := s.heap[k].elems.push v } := by
      simp [appended, Array.getElem_modify]
    rw [hget]
    refine ⟨h1, by simpa [appended] using h2, ?_, ?_⟩
    · intro hS x hx
      simp at hx
      rcases hx with hx | hx
      · exact h3 hS x (by simpa using hx)
      · subst hx; exact hv.1 hS
    · intro hS x hx j hj
      simp at hx
      rw [hsz]
      simp only [hlev]
      rcases hx with hx | hx
      · exact h4 hS x (by simpa using hx) j hj
      · subst hx; exact hv.2 hS j hj
  · have hget : (appended s i v).heap[k] = s.heap[k] := by
      simp [appended, Array.getElem_modify, Ne.symm e]
    rw [hget]
    refine ⟨h1, by simpa [appended] using h2, h3, ?_⟩
    intro hS x hx j hj
    rw [hsz]; simp only [hlev]
    exact h4 hS x hx j hj

theorem modify_self {α : Type} [Inhabited α] (a : Array α) (i : Nat) (f : α → α) (h : ∀ hi : i < a.size, f a[i] = a[i]) :
    a.modify i f = a := by
  apply Array.ext
  · simp
  · intro j h1 h2
    rw [Array.getElem_modify]
    by_cases e : i = j
    · subst e; simp only [↓reduceIte]; exact h h2
    · simp [e]

/-- A store's growth, where its annotation points at the arena its series is in, changes nothing:
the buffer is there already (W1). With growth off it changes nothing either. -/
theorem grow_noop {s : St} {sid i k : Nat} {fr : Frame} {frs : List Frame}
    (hfr : s.frames = fr :: frs) (ho : s.override = none) (hi : i < s.heap.size)
    (hw1 : s.heap[i].buf = s.heap[i].hdr) (hann : annOf s sid = some k)
    (hat : s.stack[fr.base + k]? = some s.heap[i].hdr) : grow sid (.obj i) s = .ok () s := by
  cases hr : s.realloc with
  | false =>
    simp [grow, hr, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
  | true =>
    have hob : ∀ ob : Obj, ob.buf = ob.hdr → { ob with buf := ob.hdr } = ob := by
      intro ob h; cases ob; simp_all
    have hm : s.heap.modify i (fun ob => { ob with buf := s.heap[i].hdr }) = s.heap :=
      modify_self _ _ _ (fun _ => hob _ hw1)
    simp [grow, hr, hann, frame, hfr, arenaHere, hat, modifyObj, hm, ho, bind, EStateM.bind, get, getThe,
      MonadStateOf.get, EStateM.get, set, MonadStateOf.set, EStateM.set, modify, modifyGet,
      MonadStateOf.modifyGet, EStateM.modifyGet, pure, EStateM.pure]
    cases s; simp_all

/-- `Item 1 of x becomes v`, on the series `i`. -/
def seted (s : St) (i : Nat) (v : Val) : St :=
  { s with heap := s.heap.modify i fun ob => { ob with elems := ob.elems.set! 0 v } }

theorem objLev_seted (s : St) (i : Nat) (v : Val) (j : Nat) : objLev (seted s i v) j = objLev s j := by
  unfold objLev
  simp only [seted, Array.getElem?_modify]
  cases s.heap[j]? with
  | none => simp
  | some o => by_cases h : i = j <;> simp [h]

theorem SameLev_seted (s : St) (i : Nat) (v : Val) : SameLev s (seted s i v) :=
  ⟨by simp [seted], objLev_seted s i v⟩

theorem mem_set0 {arr : Array Val} {v x : Val} (h : x ∈ (arr.set! 0 v).toList) : x ∈ arr.toList ∨ x = v := by
  simp only [Array.set!, Array.toList_setIfInBounds] at h
  rcases List.mem_or_eq_of_mem_set h with h | h
  · exact Or.inl h
  · exact Or.inr h

theorem HeapOK_seted {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) {i : Nat} {v : Val}
    (hv : Fits s ty i v) : HeapOK (seted s i v) ty := by
  intro k hk
  have hk' : k < s.heap.size := by simpa [seted] using hk
  obtain ⟨h1, h2, h3, h4⟩ := hh k hk'
  have hsz : (seted s i v).heap.size = s.heap.size := by simp [seted]
  have hlev := objLev_seted s i v
  by_cases e : k = i
  · subst e
    have hget : (seted s k v).heap[k] = { s.heap[k] with elems := s.heap[k].elems.set! 0 v } := by
      simp [seted, Array.getElem_modify]
    rw [hget]
    refine ⟨h1, by simpa [seted] using h2, ?_, ?_⟩
    · intro hS x hx
      rcases mem_set0 hx with hx | hx
      · exact h3 hS x hx
      · subst hx; exact hv.1 hS
    · intro hS x hx j hj
      rw [hsz]; simp only [hlev]
      rcases mem_set0 hx with hx | hx
      · exact h4 hS x hx j hj
      · subst hx; exact hv.2 hS j hj
  · have hget : (seted s i v).heap[k] = s.heap[k] := by
      simp [seted, Array.getElem_modify, Ne.symm e]
    rw [hget]
    refine ⟨h1, by simpa [seted] using h2, h3, ?_⟩
    intro hS x hx j hj
    rw [hsz]; simp only [hlev]
    exact h4 hS x hx j hj

end Cufet
