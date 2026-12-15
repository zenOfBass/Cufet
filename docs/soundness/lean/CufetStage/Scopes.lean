import CufetStage.Returns
/-
A frame's names: `Define`, `becomes`, a block's scope opened and closed, against the checker's
environment. The names a block's scope holds when it closes are exactly those the checker drops.
-/
namespace Cufet

variable [Cert]

omit [Cert] in
theorem lookup_put {β : Type} [BEq β] (l : List (String × β)) (x y : String) (v : β) :
    (put l x v).lookup y = if y = x then some v else l.lookup y := by
  unfold put
  by_cases e : y = x
  · subst e; simp [List.lookup]
  · simp only [List.lookup, e, ↓reduceIte]
    have : (y == x) = false := by simp [e]
    simp only [this]
    induction l with
    | nil => rfl
    | cons b l ih =>
      by_cases hb : b.1 = x
      · simp only [List.filter_cons, hb, bne_self_eq_false, Bool.false_eq_true, ↓reduceIte]
        have : (y == b.1) = false := by simp [hb, e]
        simp only [List.lookup, this]; exact ih
      · have hb' : (b.1 != x) = true := by simp [hb]
        simp only [List.filter_cons, hb', ↓reduceIte, List.lookup]
        split <;> simp_all

omit [Cert] in
theorem lookup_filter {β : Type} (l : List (String × β)) (keep : String → Bool) (y : String) :
    (l.filter (fun b => keep b.1)).lookup y = if keep y then l.lookup y else none := by
  induction l with
  | nil => simp [List.lookup]
  | cons b l ih =>
    by_cases hk : keep b.1
    · simp only [List.filter_cons, hk, ↓reduceIte, List.lookup]
      by_cases e : y = b.1
      · subst e; simp [hk]
      · have : (y == b.1) = false := by simp [e]
        simp only [this]; exact ih
    · simp only [List.filter_cons, hk, Bool.false_eq_true, ↓reduceIte, List.lookup]
      rw [ih]
      by_cases e : y = b.1
      · subst e; simp [hk]
      · have : (y == b.1) = false := by simp [e]
        simp only [this]

omit [Cert] in
theorem lookupIn_cons_define (x : String) (v : Val) (sc : List (String × Val))
    (rest : List (List (String × Val))) (y : String) :
    lookupIn (((x, v) :: sc) :: rest) y = if y = x then some v else lookupIn (sc :: rest) y := by
  by_cases e : y = x
  · subst e; simp [lookupIn, List.lookup]
  · have : (y == x) = false := by simp [e]
    simp [lookupIn, List.lookup, this, e]

omit [Cert] in
theorem lookupIn_push (scs : List (List (String × Val))) (y : String) :
    lookupIn ([] :: scs) y = lookupIn scs y := by
  simp [lookupIn, List.lookup]

omit [Cert] in
theorem lookupIn_not_top {top : List (String × Val)} {rest : List (List (String × Val))} {y : String}
    (h : y ∉ keys top) : lookupIn (top :: rest) y = lookupIn rest y := by
  simp [lookupIn, lookup_none top h]

omit [Cert] in
theorem lookup_isSome_of_mem : ∀ (sc : List (String × Val)) (x : String), x ∈ keys sc → (sc.lookup x).isSome
  | [], _, h => by simp [keys] at h
  | (y, w) :: rest, x, h => by
    by_cases e : x = y
    · subst e; simp [List.lookup]
    · have : (x == y) = false := by simp [e]
      simp only [List.lookup, this]
      simp only [keys, List.map_cons, List.mem_cons, e, false_or] at h
      exact lookup_isSome_of_mem rest x h

omit [Cert] in
theorem lk_ne {b : String × Val} {l : List (String × Val)} {y : String} (h : y ≠ b.1) :
    (b :: l).lookup y = l.lookup y := by
  have : (y == b.1) = false := by simp [h]
  simp [List.lookup, this]

omit [Cert] in
theorem lk_eq {b : String × Val} {l : List (String × Val)} {y : String} (h : y = b.1) :
    (b :: l).lookup y = some b.2 := by
  subst h; simp [List.lookup]

omit [Cert] in
/-- One scope with `x` given `v`: what each name looks up to. -/
theorem lookup_mapSet (x y : String) (v : Val) : ∀ (l : List (String × Val)),
    (l.map (fun b => if b.1 == x then (b.1, v) else b)).lookup y =
      if y = x then (if (l.lookup x).isSome then some v else none) else l.lookup y
  | [] => by by_cases e : y = x <;> simp [List.lookup, e]
  | b :: l => by
    have ih := lookup_mapSet x y v l
    have hfst : (if b.1 == x then (b.1, v) else b).1 = b.1 := by split <;> rfl
    rw [List.map_cons]
    by_cases hyb : y = b.1
    · rw [lk_eq (by rw [hfst]; exact hyb)]
      by_cases hbx : b.1 = x
      · have hyx : y = x := hyb.trans hbx
        have : (b.1 == x) = true := by simp [hbx]
        simp only [this, ↓reduceIte, hyx]
        rw [lk_eq hbx.symm]; simp
      · have hyx : ¬ y = x := fun e => hbx (hyb ▸ e)
        have : (b.1 == x) = false := by simp [hbx]
        simp only [this, Bool.false_eq_true, ↓reduceIte, hyx]
        rw [lk_eq hyb]
    · rw [lk_ne (by rw [hfst]; exact hyb), ih]
      by_cases e : y = x
      · subst e
        simp only [↓reduceIte]
        rw [lk_ne hyb]
      · simp only [e, ↓reduceIte]
        rw [lk_ne hyb]

omit [Cert] in
theorem keys_mapSet (x : String) (v : Val) (l : List (String × Val)) :
    keys (l.map (fun b => if b.1 == x then (b.1, v) else b)) = keys l := by
  simp only [keys, List.map_map]
  apply List.map_congr_left
  intro b _
  simp only [Function.comp]
  split <;> rfl

omit [Cert] in
/-- `assignIn` changes the value of one name in the scope that has it, and nothing else. -/
theorem assignIn_spec : ∀ (scs : List (List (String × Val))) (x : String) (v : Val),
    x ∈ (scs.map keys).flatten →
    ∃ scs', assignIn scs x v = some scs' ∧ scs'.map keys = scs.map keys ∧
      ∀ y, lookupIn scs' y = if y = x then some v else lookupIn scs y
  | [], _, _, h => by simp at h
  | sc :: rest, x, v, h => by
    by_cases hx : (sc.lookup x).isSome
    · refine ⟨sc.map (fun b => if b.1 == x then (b.1, v) else b) :: rest, by simp [assignIn, hx], ?_, ?_⟩
      · simp only [List.map_cons]; rw [keys_mapSet]
      · intro y
        simp only [lookupIn]
        rw [lookup_mapSet]
        by_cases e : y = x
        · subst e; simp [hx]
        · simp [e]
    · have hx' : sc.lookup x = none := Option.not_isSome_iff_eq_none.mp hx
      have hin : x ∈ (rest.map keys).flatten := by
        simp only [List.map_cons, List.flatten_cons, List.mem_append] at h
        rcases h with h | h
        · exact absurd (lookup_isSome_of_mem sc x h) hx
        · exact h
      obtain ⟨scs', h1, h2, h3⟩ := assignIn_spec rest x v hin
      refine ⟨sc :: scs', by simp [assignIn, hx, h1], by simp [h2], ?_⟩
      intro y
      simp only [lookupIn]
      rw [h3 y]
      by_cases e : y = x
      · subst e; simp [hx']
      · simp [e]

end Cufet
