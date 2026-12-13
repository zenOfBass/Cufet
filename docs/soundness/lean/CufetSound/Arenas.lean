import CufetSound.Reads
/-
The arena operations — a rabbit's push, `Done.`'s pop, a `Return`'s merge — and what they do to
levels: a push moves nothing; a pop takes away the top level and nothing below it; a merge brings
the top level down by one and nothing below it.
-/
namespace Cufet

theorem idxIn_iff : ∀ (l : List Nat) (x k : Nat), l.Nodup → (idxIn l x = some k ↔ l[k]? = some x)
  | [], x, k, _ => by simp [idxIn]
  | y :: ys, x, k, hn => by
    have hn' := List.nodup_cons.mp hn
    unfold idxIn
    by_cases hy : y = x
    · subst hy
      cases k with
      | zero => simp
      | succ k =>
        simp only [↓reduceIte, Option.some.injEq, List.getElem?_cons_succ]
        constructor
        · intro h; cases h
        · intro h; exact absurd (List.mem_of_getElem? h) hn'.1
    · simp only [hy, ↓reduceIte]
      cases k with
      | zero =>
        simp only [List.getElem?_cons_zero, Option.some.injEq]
        constructor
        · intro h
          cases h' : idxIn ys x with
          | none => rw [h'] at h; simp at h
          | some k' => rw [h'] at h; simp at h
        · intro h; exact absurd h hy
      | succ k =>
        simp only [List.getElem?_cons_succ]
        rw [← idxIn_iff ys x k hn'.2]
        constructor
        · intro h
          cases h' : idxIn ys x with
          | none => rw [h'] at h; simp at h
          | some k' => rw [h'] at h; simp at h; rw [h]
        · intro h; rw [h]; rfl

theorem idxIn_none_iff : ∀ (l : List Nat) (x : Nat), idxIn l x = none ↔ x ∉ l
  | [], x => by simp [idxIn]
  | y :: ys, x => by
    unfold idxIn
    by_cases hy : y = x
    · subst hy; simp
    · simp only [hy, ↓reduceIte, Option.map_eq_none_iff, List.mem_cons, not_or]
      rw [idxIn_none_iff ys x]
      constructor
      · intro h; exact ⟨fun e => hy e.symm, h⟩
      · intro h; exact h.2

theorem idxIn_append_ne : ∀ (l : List Nat) (a x : Nat), a ≠ x → idxIn (l ++ [a]) x = idxIn l x
  | [], a, x, h => by simp [idxIn, h]
  | y :: ys, a, x, h => by
    simp only [List.cons_append, idxIn]
    rw [idxIn_append_ne ys a x h]

theorem idxIn_append_self : ∀ (l : List Nat) (a : Nat), a ∉ l → idxIn (l ++ [a]) a = some l.length
  | [], a, _ => by simp [idxIn]
  | y :: ys, a, h => by
    simp only [List.mem_cons, not_or] at h
    simp only [List.cons_append, idxIn, Ne.symm h.1, ↓reduceIte, List.length_cons]
    rw [idxIn_append_self ys a h.2]
    rfl

theorem idxIn_lt : ∀ (l : List Nat) (x k : Nat), idxIn l x = some k → k < l.length
  | [], _, _, h => by simp [idxIn] at h
  | y :: ys, x, k, h => by
    unfold idxIn at h
    by_cases hy : y = x
    · simp [hy] at h; subst h; simp
    · simp only [hy, ↓reduceIte] at h
      cases h' : idxIn ys x with
      | none => rw [h'] at h; simp at h
      | some k' =>
        rw [h'] at h; simp at h; subst h
        have := idxIn_lt ys x k' h'
        simp; omega

/-- Two states with the same levels and the same number of objects. -/
def SameLev (s s' : St) : Prop := s'.heap.size = s.heap.size ∧ ∀ j, objLev s' j = objLev s j

theorem claim_congr {s s' : St} (h : SameLev s s') (base : Nat) (args : List Val) :
    ∀ r v, claim s base args r v ↔ claim s' base args r v
  | none, v => by simp [claim]
  | some (.E k), v => by simp [claim, h.2]
  | some (.M k), v => by simp [claim, h.2]
  | some (.A i), v => by simp [claim]
  | some (.B ps), v => by simp [claim, h.2]

theorem FrameOK_congr {s s' : St} {ty : Nat → Ty} (h : SameLev s s') {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) : FrameOK s' ty fr c top := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  refine ⟨h1, h2, h3, h4, ?_, ?_⟩
  · intro x t v ht hl
    obtain ⟨hv, ⟨sl, hs, hd, hw⟩, hc⟩ := h5 x t v ht hl
    refine ⟨?_, ⟨sl, hs, hd, ?_⟩, (claim_congr h _ _ _ _).mp hc⟩
    · intro j hj; rw [h.1]; exact hv j hj
    · intro j hj; rw [h.2]; exact hw j hj
  · intro i v hv j hj; rw [h.2]; exact h6 i v hv j hj

theorem FramesOK_congr {s s' : St} {ty : Nat → Ty} (h : SameLev s s') :
    ∀ (frs : List Frame) (cs : List FC) (top : Nat), FramesOK s ty frs cs top → FramesOK s' ty frs cs top
  | [], [], _, _ => trivial
  | [], _ :: _, _, hf => by simp [FramesOK] at hf
  | _ :: _, [], _, hf => by simp [FramesOK] at hf
  | fr :: frs, c :: cs, top, hf => ⟨FrameOK_congr h hf.1, FramesOK_congr h frs cs fr.base hf.2⟩

/-- `pushArena`: a new, empty arena on top. -/
def pushed (s : St) : St := { s with arenas := s.arenas.push {}, stack := s.stack.push s.arenas.size }

theorem pushArena_run (s : St) : pushArena s = .ok () (pushed s) := rfl

theorem ArenaOK_pushed {s : St} (ha : ArenaOK s) : ArenaOK (pushed s) := by
  obtain ⟨hlt, hnd, hfr⟩ := ha
  have hnot : s.arenas.size ∉ s.stack.toList := fun hm => Nat.lt_irrefl _ (hlt _ hm)
  refine ⟨?_, ?_, ?_⟩
  · intro a hm
    simp only [pushed, Array.toList_push, List.mem_append, List.mem_singleton] at hm
    simp only [pushed, Array.size_push]
    rcases hm with hm | hm
    · have := hlt a hm; omega
    · omega
  · simp only [pushed, Array.toList_push]
    exact List.nodup_append.mpr ⟨hnd, (by simp), fun a ha b hb => by
      simp at hb; subst hb; intro e; subst e; exact hnot ha⟩
  · intro a h
    simp only [pushed, Array.toList_push, List.mem_append, List.mem_singleton]
    simp only [pushed, Array.size_push] at h
    by_cases hlt' : a < s.arenas.size
    · rw [Array.getElem_push_lt hlt']
      rw [hfr a hlt']
      constructor
      · intro hm; exact Or.inl hm
      · intro hm; rcases hm with hm | hm
        · exact hm
        · omega
    · have he : a = s.arenas.size := by omega
      subst he
      simp [Array.getElem_push_eq]

theorem SameLev_pushed {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) : SameLev s (pushed s) := by
  refine ⟨rfl, ?_⟩
  intro j
  unfold objLev
  simp only [pushed]
  cases hg : s.heap[j]? with
  | none => rfl
  | some o =>
    simp only [Array.toList_push]
    have hj : j < s.heap.size := (Array.getElem?_eq_some_iff.mp hg).1
    have ho : s.heap[j] = o := (Array.getElem?_eq_some_iff.mp hg).2
    have := (hh j hj).2.1
    rw [ho] at this
    exact idxIn_append_ne _ _ _ (by omega)

theorem HeapOK_pushed {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) : HeapOK (pushed s) ty := by
  have hs := SameLev_pushed hh
  intro i hi
  obtain ⟨h1, h2, h3, h4⟩ := hh i hi
  refine ⟨h1, ?_, h3, ?_⟩
  · show s.heap[i].hdr < (s.arenas.push {}).size
    rw [Array.size_push]; omega
  · intro hty e he j hj
    obtain ⟨a, b, c⟩ := h4 hty e he j hj
    refine ⟨a, b, ?_⟩
    intro l hl
    rw [hs.2] at hl
    obtain ⟨l', hl', hle⟩ := c l hl
    exact ⟨l', by rw [hs.2]; exact hl', hle⟩

/-- A frame is as well formed one rabbit deeper, its top one higher. -/
theorem FrameOK_deeper {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) :
    FrameOK s ty fr { c with env := { c.env with d := c.env.d + 1 } } (top + 1) := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  refine ⟨by simp; omega, h2, h3, h4, ?_, h6⟩
  intro x t v ht hl
  obtain ⟨hv, ⟨sl, hs, hd, hw⟩, hc⟩ := h5 x t v ht hl
  exact ⟨hv, ⟨sl, hs, by simp; omega, hw⟩, hc⟩

/-- Levels below `K` are kept, and no object is lost. -/
def Keeps (s s' : St) (K : Nat) : Prop :=
  s.heap.size ≤ s'.heap.size ∧ ∀ j l, objLev s j = some l → l < K → objLev s' j = some l

/-- A typing that agrees with `ty` on every object of `s`. -/
def Extends (s : St) (ty ty' : Nat → Ty) : Prop := ∀ j, j < s.heap.size → ty' j = ty j

theorem FrameOK_keeps {s s' : St} {ty ty' : Nat → Ty} {K : Nat} (hk : Keeps s s' K) (hty : Extends s ty ty')
    {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top) (htop : top < K) :
    FrameOK s' ty' fr c top := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  refine ⟨h1, h2, h3, h4, ?_, ?_⟩
  · intro x t v ht hl
    obtain ⟨hv, ⟨sl, hs, hd, hw⟩, hc⟩ := h5 x t v ht hl
    have below : ∀ j, v = .obj j → ∀ l, objLev s j = some l → objLev s' j = some l := by
      intro j hj l hl'
      obtain ⟨l0, hl0, hle⟩ := hw j hj
      have e : l0 = l := Option.some.inj (hl0.symm.trans hl')
      exact hk.2 j l hl' (by omega)
    refine ⟨?_, ⟨sl, hs, hd, ?_⟩, ?_⟩
    · intro j hj
      obtain ⟨h1', h2'⟩ := hv j hj
      exact ⟨by have := hk.1; omega, by rw [hty j h1']; exact h2'⟩
    · intro j hj
      obtain ⟨l, hl', hle⟩ := hw j hj
      exact ⟨l, below j hj l hl', hle⟩
    · cases hr : c.env.region.lookup x with
      | none => rw [hr] at hc; exact hc
      | some r =>
        rw [hr] at hc
        cases r with
        | E k => intro j hj; exact below j hj _ (hc j hj)
        | M k =>
          intro j hj
          obtain ⟨l, hl', hle⟩ := hc j hj
          exact ⟨l, below j hj l hl', hle⟩
        | A i => exact hc
        | B ps =>
          intro j hj
          obtain ⟨i, hi, j', ha, l, l', hl1, hl2, hle⟩ := hc j hj
          refine ⟨i, hi, j', ha, l, l', below j hj l hl1, ?_, hle⟩
          obtain ⟨l0, hl0, hb, _⟩ := h6 i _ ha j' rfl
          have e : l0 = l' := Option.some.inj (hl0.symm.trans hl2)
          exact hk.2 j' l' hl2 (by omega)
  · intro i v hv j hj
    obtain ⟨l, hl, hle, hT⟩ := h6 i v hv j hj
    exact ⟨l, hk.2 j l hl (by omega), hle, hT⟩

theorem FramesOK_keeps {s s' : St} {ty ty' : Nat → Ty} {K : Nat} (hk : Keeps s s' K) (hty : Extends s ty ty') :
    ∀ (frs : List Frame) (cs : List FC) (top : Nat), top < K →
      FramesOK s ty frs cs top → FramesOK s' ty' frs cs top
  | [], [], _, _, _ => trivial
  | [], _ :: _, _, _, hf => by simp [FramesOK] at hf
  | _ :: _, [], _, _, hf => by simp [FramesOK] at hf
  | fr :: frs, c :: cs, top, ht, hf =>
    ⟨FrameOK_keeps hk hty hf.1 ht,
     FramesOK_keeps hk hty frs cs fr.base (by have := hf.1.1; omega) hf.2⟩

theorem back_of_toList {a : Array Nat} {L : List Nat} {t : Nat} (h : a.toList = L ++ [t]) : a.back! = t := by
  have hsz : a.size = L.length + 1 := by rw [← Array.length_toList, h]; simp
  simp only [Array.back!, hsz, Nat.add_sub_cancel]
  rw [getElem!_pos a L.length (by omega)]
  rw [← Array.getElem_toList]
  simp [h]

theorem pop_of_toList {a : Array Nat} {L : List Nat} {t : Nat} (h : a.toList = L ++ [t]) : a.pop.toList = L := by
  rw [Array.toList_pop, h]; simp

/-- `popFreed`: the top arena goes. -/
def popped (s : St) : St :=
  { s with stack := s.stack.pop, arenas := s.arenas.modify s.stack.back! fun r => { r with freed := true } }

theorem popFreed_run (s : St) : popFreed s = .ok () (popped s) := rfl

theorem ArenaOK_popped {s : St} {L : List Nat} {t : Nat} (ha : ArenaOK s) (hs : s.stack.toList = L ++ [t]) :
    ArenaOK (popped s) := by
  obtain ⟨hlt, hnd, hfr⟩ := ha
  rw [hs] at hlt hnd
  have hb := back_of_toList hs
  have hp := pop_of_toList hs
  have htL : t ∉ L := by
    have := (List.nodup_append.mp hnd).2.2 t; intro hm; exact this hm t (by simp) rfl
  refine ⟨?_, ?_, ?_⟩
  · intro a hm
    simp only [popped, hp] at hm
    simp only [popped, Array.size_modify]
    exact hlt a (List.mem_append_left _ hm)
  · simp only [popped, hp]; exact (List.nodup_append.mp hnd).1
  · intro a h
    simp only [popped, Array.size_modify] at h
    simp only [popped, hp, hb]
    rw [Array.getElem_modify]
    by_cases he : t = a
    · subst he; simp [htL]
    · simp only [he, ↓reduceIte]
      rw [hfr a h, hs]
      simp only [List.mem_append, List.mem_singleton]
      constructor
      · intro hm; rcases hm with hm | hm
        · exact hm
        · exact absurd hm.symm he
      · intro hm; exact Or.inl hm

theorem objLev_popped_keep {s : St} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t])
    (htL : t ∉ L) {j l : Nat} (hl : objLev s j = some l) (hlt : l < L.length) : objLev (popped s) j = some l := by
  unfold objLev at hl ⊢
  simp only [popped, pop_of_toList hs]
  rw [hs] at hl
  cases hg : s.heap[j]? with
  | none => rw [hg] at hl; simp at hl
  | some o =>
    rw [hg] at hl
    simp only at hl ⊢
    have hne : t ≠ o.hdr := by
      intro e; rw [← e, idxIn_append_self L t htL] at hl
      have := Option.some.inj hl; omega
    rw [← idxIn_append_ne L t o.hdr hne]; exact hl

theorem objLev_popped_sub {s : St} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t])
    (htL : t ∉ L) {j l : Nat} (hl : objLev (popped s) j = some l) : objLev s j = some l := by
  unfold objLev at hl ⊢
  simp only [popped, pop_of_toList hs] at hl
  rw [hs]
  cases hg : s.heap[j]? with
  | none => rw [hg] at hl; simp at hl
  | some o =>
    rw [hg] at hl
    simp only at hl ⊢
    have hne : t ≠ o.hdr := by
      intro e; rw [← e] at hl; exact htL (idxIn_mem _ _ _ hl)
    rw [idxIn_append_ne L t o.hdr hne]; exact hl

theorem objLev_popped_lt {s : St} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t])
    {j l : Nat} (hl : objLev (popped s) j = some l) : l < L.length := by
  unfold objLev at hl
  simp only [popped, pop_of_toList hs] at hl
  cases hg : s.heap[j]? with
  | none => rw [hg] at hl; simp at hl
  | some o => rw [hg] at hl; simp only at hl; exact idxIn_lt _ _ _ hl

theorem Keeps_popped {s : St} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t]) (htL : t ∉ L) :
    Keeps s (popped s) L.length :=
  ⟨Nat.le_refl _, fun _ _ hl hlt => objLev_popped_keep hs htL hl hlt⟩

theorem HeapOK_popped {s : St} {ty : Nat → Ty} {L : List Nat} {t : Nat} (hs : s.stack.toList = L ++ [t])
    (htL : t ∉ L) (hh : HeapOK s ty) : HeapOK (popped s) ty := by
  intro i hi
  obtain ⟨h1, h2, h3, h4⟩ := hh i hi
  refine ⟨h1, ?_, h3, ?_⟩
  · show s.heap[i].hdr < (s.arenas.modify _ _).size
    rw [Array.size_modify]; exact h2
  · intro hty e he j hj
    obtain ⟨a, b, c⟩ := h4 hty e he j hj
    refine ⟨a, b, ?_⟩
    intro l hl
    have hlt := objLev_popped_lt hs hl
    obtain ⟨l', hl', hle⟩ := c l (objLev_popped_sub hs htL hl)
    exact ⟨l', objLev_popped_keep hs htL hl' (by omega), hle⟩

/-- `popMerged`: the top arena's blocks move to the one below. -/
def merged (s : St) : St :=
  let a := s.stack.back!
  let st := s.stack.pop
  let p := st.back!
  { s with stack := st, arenas := s.arenas.modify a fun r => { r with freed := true },
           heap := s.heap.map fun o => { o with hdr := if o.hdr = a then p else o.hdr,
                                                buf := if o.buf = a then p else o.buf } }

theorem popMerged_run (s : St) : popMerged s = .ok () (merged s) := rfl

/-- What a merge does to a level: the top one comes down one, the rest stay. -/
def fold (K : Nat) (l : Nat) : Nat := if l = K + 1 then K else l

theorem objLev_merged {s : St} {L : List Nat} {p a : Nat} (hs : s.stack.toList = L ++ [p, a])
    (hnd : (L ++ [p, a]).Nodup) (j : Nat) :
    objLev (merged s) j = (objLev s j).map (fold L.length) := by
  have hs1 : s.stack.toList = (L ++ [p]) ++ [a] := by rw [hs]; simp
  have hb := back_of_toList hs1
  have hp := pop_of_toList hs1
  have hb2 : s.stack.pop.back! = p := back_of_toList (by rw [hp])
  have hpa : p ≠ a := by
    intro e; subst e; simp [List.nodup_append] at hnd
  have hpL : p ∉ L := by
    intro hm; simp [List.nodup_append] at hnd; exact (hnd.2.2 p hm).1 rfl
  have haL : a ∉ L ++ [p] := by
    intro hm; simp [List.nodup_append] at hnd
    rcases List.mem_append.mp hm with hm | hm
    · exact hnd.2.2 a hm |>.2 rfl
    · simp at hm; exact hpa hm.symm
  unfold objLev
  simp only [merged, hb, hp, hb2, Array.getElem?_map]
  rw [hs1]
  cases s.heap[j]? with
  | none => rfl
  | some o =>
    simp only [Option.map_some]
    by_cases he : o.hdr = a
    · simp only [he, ↓reduceIte]
      rw [idxIn_append_self (L ++ [p]) a haL, idxIn_append_self L p hpL]
      simp [fold]
    · simp only [he, ↓reduceIte]
      rw [idxIn_append_ne (L ++ [p]) a o.hdr (Ne.symm he)]
      cases hi : idxIn (L ++ [p]) o.hdr with
      | none => rfl
      | some l =>
        have := idxIn_lt _ _ _ hi
        simp at this
        simp [fold]; omega

theorem fold_mono {K a b : Nat} (h : a ≤ b) (hb : b ≤ K + 1) : fold K a ≤ fold K b := by
  unfold fold; split <;> split <;> omega

theorem Keeps_merged {s : St} {L : List Nat} {p a : Nat} (hs : s.stack.toList = L ++ [p, a])
    (hnd : (L ++ [p, a]).Nodup) : Keeps s (merged s) (L.length + 1) := by
  refine ⟨by simp [merged], ?_⟩
  intro j l hl hlt
  rw [objLev_merged hs hnd, hl]
  simp [fold]; omega

theorem objLev_le_top {s : St} {L : List Nat} {j l : Nat} (hs : s.stack.toList = L) (hl : objLev s j = some l) :
    l < L.length := by
  unfold objLev at hl
  cases hg : s.heap[j]? with
  | none => rw [hg] at hl; simp at hl
  | some o => rw [hg, hs] at hl; simp only at hl; exact idxIn_lt _ _ _ hl

theorem ArenaOK_merged {s : St} {L : List Nat} {p a : Nat} (ha : ArenaOK s) (hs : s.stack.toList = L ++ [p, a]) :
    ArenaOK (merged s) := by
  have hs1 : s.stack.toList = (L ++ [p]) ++ [a] := by rw [hs]; simp
  have hm := ArenaOK_popped ha hs1
  -- `merged` and `popped` agree on the stack and the arenas
  have e1 : (merged s).stack = (popped s).stack := rfl
  have e2 : (merged s).arenas = (popped s).arenas := rfl
  obtain ⟨h1, h2, h3⟩ := hm
  exact ⟨by rw [e1, e2]; exact h1, by rw [e1]; exact h2, by intro x h; rw [e1]; exact h3 x (by rw [← e2]; exact h)⟩

theorem HeapOK_merged {s : St} {ty : Nat → Ty} {L : List Nat} {p a : Nat} (ha : ArenaOK s)
    (hs : s.stack.toList = L ++ [p, a]) (hh : HeapOK s ty) : HeapOK (merged s) ty := by
  have hnd : (L ++ [p, a]).Nodup := by rw [← hs]; exact ha.2.1
  have hs1 : s.stack.toList = (L ++ [p]) ++ [a] := by rw [hs]; simp
  have hb := back_of_toList hs1
  have hb2 : s.stack.pop.back! = p := back_of_toList (by rw [pop_of_toList hs1])
  have hplt : p < s.arenas.size := ha.1 p (by rw [hs]; simp)
  intro i hi
  have hi' : i < s.heap.size := by simpa [merged] using hi
  obtain ⟨h1, h2, h3, h4⟩ := hh i hi'
  have hh1 : (merged s).heap[i].hdr = (if s.heap[i].hdr = a then p else s.heap[i].hdr) := by
    simp [merged, hb, hb2]
  have hh2 : (merged s).heap[i].buf = (if s.heap[i].buf = a then p else s.heap[i].buf) := by
    simp [merged, hb, hb2]
  have hh3 : (merged s).heap[i].elems = s.heap[i].elems := by simp [merged]
  rw [hh3]
  refine ⟨by rw [hh1, hh2, h1], ?_, h3, ?_⟩
  · rw [hh1]
    show (if s.heap[i].hdr = a then p else s.heap[i].hdr) < (s.arenas.modify _ _).size
    rw [Array.size_modify]; split <;> omega
  · intro hty e he j hj
    obtain ⟨x, y, c⟩ := h4 hty e he j hj
    refine ⟨by simpa [merged] using x, y, ?_⟩
    intro l hl
    rw [objLev_merged hs hnd] at hl ⊢
    cases hl0 : objLev s i with
    | none => rw [hl0] at hl; simp at hl
    | some l0 =>
      rw [hl0] at hl
      simp only [Option.map_some, Option.some.injEq] at hl
      obtain ⟨l', hl', hle⟩ := c l0 hl0
      refine ⟨fold L.length l', by rw [hl']; rfl, ?_⟩
      have := objLev_le_top hs hl0
      simp at this
      rw [← hl]; exact fold_mono hle (by omega)

end Cufet
