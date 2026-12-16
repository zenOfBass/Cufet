import CufetSound.Regions
/-
The machine's writes: a new series, a store's growth, `Insert` and `Item 1 of x becomes`.
-/
namespace Cufet

variable [Cert]

omit [Cert] in
theorem getElem?_toList_eq {a : Array Nat} {k : Nat} : a.toList[k]? = a[k]? := by
  simp

/-- `newObj`: a new, empty series in the arena on top. -/
def allocd (s : St) : St :=
  let a := s.stack[s.stack.size - 1]!
  { s with heap := s.heap.push { hdr := a, buf := a, elems := #[] } }

omit [Cert] in
theorem newObj_run {s : St} (ho : s.override = none) (hs : 0 < s.stack.size) :
    newObj s = .ok (.obj s.heap.size) (allocd s) := by
  have hget : s.stack[s.stack.size - 1]? = some s.stack[s.stack.size - 1]! := by
    rw [getElem!_pos s.stack (s.stack.size - 1) (by omega)]; simp
  simp [newObj, arenaHere, allocd, ho, hget, bind, EStateM.bind, get, getThe, MonadStateOf.get,
    EStateM.get, set, MonadStateOf.set, EStateM.set, pure, EStateM.pure]

omit [Cert] in
theorem objLev_allocd_old {s : St} {j : Nat} (hj : j < s.heap.size) : objLev (allocd s) j = objLev s j := by
  unfold objLev
  simp [allocd, Array.getElem?_push, hj, Nat.ne_of_lt hj]

omit [Cert] in
theorem top_of_toList {s : St} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t]) :
    s.stack[s.stack.size - 1]! = t := by
  have := back_of_toList hs
  simpa [Array.back!] using this

omit [Cert] in
theorem objLev_allocd_new {s : St} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t]) (htL : t ∉ L) :
    objLev (allocd s) s.heap.size = some L.length := by
  unfold objLev
  simp only [allocd, Array.getElem?_push, ↓reduceIte, top_of_toList hs]
  simp only [hs]
  exact idxIn_append_self L t htL

/-- The typing after a new object of type `t`. -/
def tyNew (s : St) (ty : Nat → Ty) (t : Ty) : Nat → Ty := fun j => if j = s.heap.size then t else ty j

omit [Cert] in
theorem Extends_tyNew (s : St) (ty : Nat → Ty) (t : Ty) : Extends s ty (tyNew s ty t) := by
  intro j hj; simp [tyNew, Nat.ne_of_lt hj]

omit [Cert] in
theorem Keeps_allocd (s : St) (K : Nat) : Keeps s (allocd s) K := by
  refine ⟨by simp [allocd], ?_⟩
  intro j l hl _
  rw [objLev_allocd_old (objLev_lt hl)]; exact hl

theorem HeapOK_allocd {s : St} {ty : Nat → Ty} {L : List Nat} {t : Nat} (ha : ArenaOK s)
    (hs : s.stack.toList = L ++ [t]) (hh : HeapOK s ty) (T : Ty) : HeapOK (allocd s) (tyNew s ty T) := by
  intro i hi
  have hsz : (allocd s).heap.size = s.heap.size + 1 := by simp [allocd]
  by_cases hlt : i < s.heap.size
  · obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hh i hlt
    have hget : (allocd s).heap[i] = s.heap[i] := by simp [allocd, Array.getElem_push_lt hlt]
    have hty : tyNew s ty T i = ty i := by simp [tyNew, Nat.ne_of_lt hlt]
    rw [hget, hty]
    refine ⟨h1, h2, h3, ?_, fun e he => ⟨(h5 e he).1, fun ht =>
      ⟨valOK_move (by omega) (Extends_tyNew s ty T) ((h5 e he).2 ht).1, ((h5 e he).2 ht).2⟩⟩,
      keysAt_same (s := s) (by omega) (Extends_tyNew s ty T) (fun j hj => objLev_allocd_old hj) hlt h6⟩
    intro e he j hj
    obtain ⟨a, b, c⟩ := h4 e he j hj
    refine ⟨by omega, fun h => by simp [tyNew, Nat.ne_of_lt a, b h], ?_⟩
    intro l hl
    rw [objLev_allocd_old hlt] at hl
    obtain ⟨l', hl', hle⟩ := c l hl
    exact ⟨l', by rw [objLev_allocd_old a]; exact hl', hle⟩
  · have he : i = s.heap.size := by omega
    subst he
    have hget : (allocd s).heap[s.heap.size] = { hdr := t, buf := t, elems := #[] } := by
      simp [allocd, top_of_toList hs]
    rw [hget]
    refine ⟨rfl, ha.1 t (by rw [hs]; simp), ?_, ?_, ?_, ?_⟩
    · intro _ e he; simp at he
    · intro e he; simp at he
    · intro e he; simp at he
    · intro e he; simp at he

/-- `append`: `Insert v into` the series `i`. -/
def appended (s : St) (i : Nat) (v : Val) : St :=
  { s with heap := s.heap.modify i fun ob => { ob with elems := ob.elems.push v } }

omit [Cert] in
theorem append_run (s : St) (i : Nat) (v : Val) : append (.obj i) v s = .ok () (appended s i v) := rfl

omit [Cert] in
theorem objLev_appended (s : St) (i : Nat) (v : Val) (j : Nat) : objLev (appended s i v) j = objLev s j := by
  unfold objLev
  simp only [appended, Array.getElem?_modify]
  cases s.heap[j]? with
  | none => simp
  | some o => by_cases h : i = j <;> simp [h]

omit [Cert] in
theorem SameLev_appended (s : St) (i : Nat) (v : Val) : SameLev s (appended s i v) :=
  ⟨by simp [appended], objLev_appended s i v⟩

/-- What a value put into the series `i` must be: no object if `i` holds numbers; else a series of
number no deeper than `i`; or, if it holds functions, a function that stores into nothing it captured,
its env and captures no deeper. -/
def Fits (s : St) (ty : Nat → Ty) (i : Nat) (v : Val) : Prop :=
  (ty i = .S → NoRef v) ∧
  (∀ j, j ∈ refs v → j < s.heap.size ∧ (ty i ≠ .SF → ty j = heldTy (ty i)) ∧
    ∀ l, objLev s i = some l → ∃ l', objLev s j = some l' ∧ l' ≤ l) ∧
  (ty i ≠ .SF → plainV v) ∧ (ty i = .SF → valOK s ty .F v ∧ Kept v)

theorem HeapOK_appended {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) {i : Nat} {v : Val}
    (hv : Fits s ty i v) : HeapOK (appended s i v) ty := by
  intro k hk
  have hk' : k < s.heap.size := by simpa [appended] using hk
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hh k hk'
  have hsz : (appended s i v).heap.size = s.heap.size := by simp [appended]
  have hlev := objLev_appended s i v
  by_cases e : k = i
  · subst e
    have hget : (appended s k v).heap[k] = { s.heap[k] with elems := s.heap[k].elems.push v } := by
      simp [appended, Array.getElem_modify]
    rw [hget]
    refine ⟨h1, by simpa [appended] using h2, ?_, ?_, ?_,
      keysAt_same (s := s) (by omega) (fun _ _ => rfl) (fun j _ => hlev j) hk' h6⟩
    · intro hS x hx
      simp at hx
      rcases hx with hx | hx
      · exact h3 hS x (by simpa using hx)
      · subst hx; exact hv.1 hS
    · intro x hx j hj
      simp at hx
      rw [hsz]
      simp only [hlev]
      rcases hx with hx | hx
      · exact h4 x (by simpa using hx) j hj
      · subst hx; exact hv.2.1 j hj
    · intro x hx
      simp at hx
      rcases hx with hx | hx
      · have h := h5 x (by simpa using hx)
        exact ⟨h.1, fun ht => ⟨valOK_move (by omega) (fun _ _ => rfl) (h.2 ht).1, (h.2 ht).2⟩⟩
      · subst hx
        exact ⟨hv.2.2.1, fun ht => ⟨valOK_move (by omega) (fun _ _ => rfl) (hv.2.2.2 ht).1, (hv.2.2.2 ht).2⟩⟩
  · have hget : (appended s i v).heap[k] = s.heap[k] := by
      simp [appended, Array.getElem_modify, Ne.symm e]
    rw [hget]
    refine ⟨h1, by simpa [appended] using h2, h3, ?_, fun e he => ⟨(h5 e he).1, fun ht =>
      ⟨valOK_move (by omega) (fun _ _ => rfl) ((h5 e he).2 ht).1, ((h5 e he).2 ht).2⟩⟩,
      keysAt_same (s := s) (by omega) (fun _ _ => rfl) (fun j _ => hlev j) hk' h6⟩
    intro x hx j hj
    rw [hsz]; simp only [hlev]
    exact h4 x hx j hj

omit [Cert] in
theorem modify_self {α : Type} [Inhabited α] (a : Array α) (i : Nat) (f : α → α) (h : ∀ hi : i < a.size, f a[i] = a[i]) :
    a.modify i f = a := by
  apply Array.ext
  · simp
  · intro j h1 h2
    rw [Array.getElem_modify]
    by_cases e : i = j
    · subst e; simp only [↓reduceIte]; exact h h2
    · simp [e]

omit [Cert] in
/-- Where a series grows in its own arena, its growth changes nothing: the buffer is there already
(W1). With growth off it changes nothing either. -/
theorem grow_home {s : St} {sid i : Nat} (hh : s.home = true) (hi : i < s.heap.size)
    (hw1 : s.heap[i].buf = s.heap[i].hdr) : grow sid (.obj i) s = .ok () s := by
  cases hr : s.realloc with
  | false =>
    simp [grow, hr, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
  | true =>
    have hob : ∀ ob : Obj, ob.buf = ob.hdr → { ob with buf := ob.hdr } = ob := by
      intro ob h; cases ob; simp_all
    have hm : s.heap.modify i (fun ob => { ob with buf := ob.hdr }) = s.heap :=
      modify_self _ _ _ (fun _ => hob _ hw1)
    simp [grow, hr, hh, modifyObj, hm, bind, EStateM.bind, get, getThe,
      MonadStateOf.get, EStateM.get, modify, modifyGet,
      MonadStateOf.modifyGet, EStateM.modifyGet]
    cases s; simp_all

omit [Cert] in
/-- The same on either runtime, where the store's annotation points at that arena. -/
theorem grow_noop {s : St} {sid i k : Nat} {fr : Frame} {frs : List Frame}
    (hfr : s.frames = fr :: frs) (ho : s.override = none) (hi : i < s.heap.size)
    (hw1 : s.heap[i].buf = s.heap[i].hdr) (hann : annOf s sid = some k)
    (hat : s.stack[fr.base + k]? = some s.heap[i].hdr) : grow sid (.obj i) s = .ok () s := by
  by_cases hh : s.home = true
  · exact grow_home hh hi hw1
  have hh : s.home = false := by simpa using hh
  cases hr : s.realloc with
  | false =>
    simp [grow, hr, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
  | true =>
    have hob : ∀ ob : Obj, ob.buf = ob.hdr → { ob with buf := ob.hdr } = ob := by
      intro ob h; cases ob; simp_all
    have hm : s.heap.modify i (fun ob => { ob with buf := s.heap[i].hdr }) = s.heap :=
      modify_self _ _ _ (fun _ => hob _ hw1)
    simp [grow, hr, hh, hann, frame, hfr, arenaHere, hat, modifyObj, hm, ho, bind, EStateM.bind, get, getThe,
      MonadStateOf.get, EStateM.get, set, MonadStateOf.set, EStateM.set, modify, modifyGet,
      MonadStateOf.modifyGet, EStateM.modifyGet, pure, EStateM.pure]
    cases s; simp_all

/-- `Item 1 of x becomes v`, on the series `i`, or a key of a map given a new value: the `n`-th item
replaced. -/
def seted (s : St) (i : Nat) (v : Val) (n : Nat := 0) : St :=
  { s with heap := s.heap.modify i fun ob => { ob with elems := ob.elems.set! n v } }

omit [Cert] in
theorem objLev_seted (s : St) (i : Nat) (v : Val) (n j : Nat) : objLev (seted s i v n) j = objLev s j := by
  unfold objLev
  simp only [seted, Array.getElem?_modify]
  cases s.heap[j]? with
  | none => simp
  | some o => by_cases h : i = j <;> simp [h]

omit [Cert] in
theorem SameLev_seted (s : St) (i : Nat) (v : Val) (n : Nat) : SameLev s (seted s i v n) :=
  ⟨by simp [seted], objLev_seted s i v n⟩

omit [Cert] in
theorem mem_set0 {arr : Array Val} {n : Nat} {v x : Val} (h : x ∈ (arr.set! n v).toList) : x ∈ arr.toList ∨ x = v := by
  simp only [Array.set!, Array.toList_setIfInBounds] at h
  rcases List.mem_or_eq_of_mem_set h with h | h
  · exact Or.inl h
  · exact Or.inr h

theorem HeapOK_seted {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) {i n : Nat} {v : Val}
    (hv : Fits s ty i v) : HeapOK (seted s i v n) ty := by
  intro k hk
  have hk' : k < s.heap.size := by simpa [seted] using hk
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hh k hk'
  have hsz : (seted s i v n).heap.size = s.heap.size := by simp [seted]
  have hlev := objLev_seted s i v n
  by_cases e : k = i
  · subst e
    have hget : (seted s k v n).heap[k] = { s.heap[k] with elems := s.heap[k].elems.set! n v } := by
      simp [seted, Array.getElem_modify]
    rw [hget]
    refine ⟨h1, by simpa [seted] using h2, ?_, ?_, ?_,
      keysAt_same (s := s) (by omega) (fun _ _ => rfl) (fun j _ => hlev j) hk' h6⟩
    · intro hS x hx
      rcases mem_set0 hx with hx | hx
      · exact h3 hS x hx
      · subst hx; exact hv.1 hS
    · intro x hx j hj
      rw [hsz]; simp only [hlev]
      rcases mem_set0 hx with hx | hx
      · exact h4 x hx j hj
      · subst hx; exact hv.2.1 j hj
    · intro x hx
      rcases mem_set0 hx with hx | hx
      · have h := h5 x hx
        exact ⟨h.1, fun ht => ⟨valOK_move (by omega) (fun _ _ => rfl) (h.2 ht).1, (h.2 ht).2⟩⟩
      · subst hx
        exact ⟨hv.2.2.1, fun ht => ⟨valOK_move (by omega) (fun _ _ => rfl) (hv.2.2.2 ht).1, (hv.2.2.2 ht).2⟩⟩
  · have hget : (seted s i v n).heap[k] = s.heap[k] := by
      simp [seted, Array.getElem_modify, Ne.symm e]
    rw [hget]
    refine ⟨h1, by simpa [seted] using h2, h3, ?_, fun e he => ⟨(h5 e he).1, fun ht =>
      ⟨valOK_move (by omega) (fun _ _ => rfl) ((h5 e he).2 ht).1, ((h5 e he).2 ht).2⟩⟩,
      keysAt_same (s := s) (by omega) (fun _ _ => rfl) (fun j _ => hlev j) hk' h6⟩
    intro x hx j hj
    rw [hsz]; simp only [hlev]
    exact h4 x hx j hj

/-- The object `i` changed by `f`. -/
def upd (s : St) (i : Nat) (f : Obj → Obj) : St := { s with heap := s.heap.modify i f }

omit [Cert] in
theorem SameLev_upd (s : St) (i : Nat) {f : Obj → Obj} (hf : ∀ o, (f o).hdr = o.hdr) : SameLev s (upd s i f) := by
  refine ⟨by simp [upd], fun j => ?_⟩
  unfold objLev
  simp only [upd, Array.getElem?_modify]
  cases s.heap[j]? with
  | none => simp
  | some o => by_cases h : i = j <;> simp [h, hf]

/-- An object's contents changed, its arena not: well formed, if each thing it holds now was held by it
or fits it. -/
theorem HeapOK_upd {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) {i : Nat} {f : Obj → Obj}
    (hf : ∀ o, (f o).hdr = o.hdr ∧ (f o).buf = o.buf)
    (he : ∀ (hi : i < s.heap.size) e, e ∈ (f s.heap[i]).elems.toList → e ∈ s.heap[i].elems.toList ∨ Fits s ty i e)
    (hk : ∀ (hi : i < s.heap.size), KeysAt s ty i (f s.heap[i]).tkeys.toList) : HeapOK (upd s i f) ty := by
  have hl := SameLev_upd s i (fun o => (hf o).1)
  intro n hn
  have hn' : n < s.heap.size := by rw [← hl.1]; exact hn
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hh n hn'
  have move : ∀ e, valOK s ty .F e → valOK (upd s i f) ty .F e := fun e h =>
    valOK_move (by rw [hl.1]; exact Nat.le_refl _) (fun _ _ => rfl) h
  have lev : ∀ j l, (∀ l, objLev s n = some l → ∃ l', objLev s j = some l' ∧ l' ≤ l) → objLev (upd s i f) n = some l →
      ∃ l', objLev (upd s i f) j = some l' ∧ l' ≤ l := by
    intro j l c hlv
    rw [hl.2] at hlv
    obtain ⟨l', h7, h8⟩ := c l hlv
    exact ⟨l', by rw [hl.2]; exact h7, h8⟩
  by_cases e : i = n
  · subst e
    have hget : (upd s i f).heap[i] = f s.heap[i] := by simp [upd, Array.getElem_modify]
    rw [hget]
    refine ⟨by rw [(hf _).1, (hf _).2]; exact h1, by rw [(hf _).1]; exact h2, fun hS e hx => ?_, fun e hx j hj => ?_,
      fun e hx => ?_, keysAt_same (s := s) (by rw [hl.1]; exact Nat.le_refl _) (fun _ _ => rfl) (fun j _ => hl.2 j) hn' (hk hn')⟩
    · rcases he hn' e hx with h | h
      · exact h3 hS e h
      · exact h.1 hS
    · rcases he hn' e hx with h | h
      · obtain ⟨a, b, c⟩ := h4 e h j hj; exact ⟨by rw [hl.1]; exact a, b, fun l hlv => lev j l c hlv⟩
      · obtain ⟨a, b, c⟩ := h.2.1 j hj; exact ⟨by rw [hl.1]; exact a, b, fun l hlv => lev j l c hlv⟩
    · rcases he hn' e hx with h | h
      · exact ⟨(h5 e h).1, fun ht => ⟨move e ((h5 e h).2 ht).1, ((h5 e h).2 ht).2⟩⟩
      · exact ⟨h.2.2.1, fun ht => ⟨move e (h.2.2.2 ht).1, (h.2.2.2 ht).2⟩⟩
  · have hget : (upd s i f).heap[n] = s.heap[n] := by simp [upd, Array.getElem_modify, e]
    rw [hget]
    refine ⟨h1, h2, h3, fun x hx j hj => ?_, fun x hx => ⟨(h5 x hx).1, fun ht => ⟨move x ((h5 x hx).2 ht).1, ((h5 x hx).2 ht).2⟩⟩,
      keysAt_same (s := s) (by rw [hl.1]; exact Nat.le_refl _) (fun _ _ => rfl) (fun j _ => hl.2 j) hn' h6⟩
    obtain ⟨a, b, c⟩ := h4 x hx j hj
    exact ⟨by rw [hl.1]; exact a, b, fun l hlv => lev j l c hlv⟩

/-- `pushKey`: a new number key of the map `i`. Nothing that a level or a claim speaks of changes. -/
def keyed (s : St) (i k : Nat) : St := upd s i fun ob => { ob with keys := ob.keys.push k }

omit [Cert] in
theorem SameLev_keyed (s : St) (i k : Nat) : SameLev s (keyed s i k) := SameLev_upd s i (fun _ => rfl)

theorem HeapOK_keyed {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) (i k : Nat) : HeapOK (keyed s i k) ty :=
  HeapOK_upd hh (fun _ => ⟨rfl, rfl⟩) (fun _ _ h => Or.inl h) (fun hi => (hh i hi).2.2.2.2.2)

/-- `pushKeyT`: a new text key of the map `i`. -/
theorem HeapOK_keyedT {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) {i : Nat} {k : Val} (hk : KeysAt s ty i [k]) :
    HeapOK (upd s i fun ob => { ob with tkeys := ob.tkeys.push k }) ty :=
  HeapOK_upd hh (fun _ => ⟨rfl, rfl⟩) (fun _ _ h => Or.inl h) (fun hi e he => by
    simp at he
    rcases he with he | he
    · exact (hh i hi).2.2.2.2.2 e (by simpa using he)
    · subst he; exact hk e (by simp))

/-- `dropEntry`: what is left was there. -/
theorem HeapOK_dropped {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) (i j : Nat) :
    HeapOK (upd s i fun ob => ob.without j) ty := by
  have sub : ∀ (a : Array Val) (e : Val), e ∈ (a.eraseIdxIfInBounds j).toList → e ∈ a.toList := by
    intro a e he
    simp only [Array.eraseIdxIfInBounds] at he
    split at he
    · simp only [Array.toList_eraseIdx] at he; exact List.mem_of_mem_eraseIdx he
    · exact he
  exact HeapOK_upd hh (fun _ => ⟨rfl, rfl⟩) (fun _ e h => Or.inl (sub _ e h)) (fun hi e he => (hh i hi).2.2.2.2.2 e (sub _ e he))

theorem Fits_congr {s s' : St} {ty : Nat → Ty} {i : Nat} {v : Val} (hl : SameLev s s') (h : Fits s ty i v) :
    Fits s' ty i v := by
  refine ⟨h.1, fun j hj => ?_, h.2.2.1, fun ht => ⟨valOK_move (by rw [hl.1]; exact Nat.le_refl _) (fun _ _ => rfl) (h.2.2.2 ht).1,
    (h.2.2.2 ht).2⟩⟩
  obtain ⟨a, b, c⟩ := h.2.1 j hj
  refine ⟨by rw [hl.1]; exact a, b, fun l hlv => ?_⟩
  rw [hl.2] at hlv
  obtain ⟨l', h6, h7⟩ := c l hlv
  exact ⟨l', by rw [hl.2]; exact h6, h7⟩

end Cufet
