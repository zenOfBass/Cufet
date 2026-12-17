import CufetSound.Arenas
/-
The region lattice of section 5: weakening a region and joining two keep the claim true. Section 6
uses this for B2 (an item's region, weakened), B9 (a call's result) and B10 (the join after `If`).
-/
namespace Cufet

variable [Cert]

/-- What section 6's W5 gives every frame: each value it was called with leads only to alive
series, no deeper than its base. -/
abbrev ArgsOK (s : St) (base : Nat) (args : List Val) : Prop :=
  ∀ (i : Nat) (v : Val), args[i]? = some v → ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base

omit [Cert] in
theorem place_noObj {s : St} {base : Nat} {args : List Val} {v : Val} (h : refs v = []) :
    ∀ r, place s base args r v
  | .E k => by intro j hj; rw [h] at hj; cases hj
  | .M k => by intro j hj; rw [h] at hj; cases hj
  | .A i => by intro j hj; rw [h] at hj; cases hj
  | .B ps => by intro j hj; rw [h] at hj; cases hj
  | .F _ _ _ b _ => place_noObj h b

theorem kind_plain {s : St} {base : Nat} {args : List Val} {v : Val} (h : plainV v) : ∀ r, kind s base args r v
  | .E _ => h
  | .M _ => h
  | .A _ => h
  | .B _ => h
  | .F _ _ _ _ _ => Or.inl h

theorem claim_noObj {s : St} {base : Nat} {args : List Val} {v : Val} (h : NoRef v) :
    ∀ r, claim s base args r v
  | none => h
  | some r => ⟨place_noObj h.2 r, kind_plain h.1 r⟩

omit [Cert] in
/-- A region puts the value no deeper than `base` plus its bound. -/
theorem place_le {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val} :
    ∀ (r : Reg), place s base args r v → ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base + r.ub
  | .E k, h, j, hj => ⟨base + k, h j hj, by simp [Reg.ub]⟩
  | .M k, h, j, hj => by obtain ⟨l, hl, hle⟩ := h j hj; exact ⟨l, hl, by simp [Reg.ub]; omega⟩
  | .A i, h, j, hj => by
    obtain ⟨w, hw, hjw⟩ := h j hj
    obtain ⟨l, hl, hle⟩ := ha i w hw j hjw
    exact ⟨l, hl, by simp [Reg.ub]; omega⟩
  | .B ps, h, j, hj => by
    obtain ⟨i, _, w, j', hw, hj', l, l', hl, hl', hle⟩ := h j hj
    obtain ⟨l0, hl0, hle0⟩ := ha i w hw j' hj'
    have e : l0 = l' := Option.some.inj (hl0.symm.trans hl')
    exact ⟨l, hl, by simp [Reg.ub]; omega⟩
  | .F _ _ _ b _, h, j, hj => place_le ha b h j hj

theorem claim_le {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val} (r : Reg)
    (h : claim s base args (some r) v) : ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base + r.ub :=
  place_le ha r h.1

omit [Cert] in
theorem place_weaken {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val} :
    ∀ (r : Reg), place s base args r v → place s base args r.weaken v
  | .E k, h => by intro j hj; exact ⟨base + k, h j hj, Nat.le_refl _⟩
  | .M k, h => h
  | .A i, h => by
    intro j hj
    obtain ⟨w, hw, hjw⟩ := h j hj
    obtain ⟨l, hl, _⟩ := ha i w hw j hjw
    exact ⟨i, by simp, w, j, hw, hjw, l, l, hl, hl, Nat.le_refl _⟩
  | .B ps, h => h
  | .F _ _ _ b _, h => place_weaken ha b h

theorem claim_weaken {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (r : Reg) (h : claim s base args (some r) v) : claim s base args (some r.weaken) v :=
  ⟨place_weaken ha r h.1, by cases r <;> exact h.2⟩

omit [Cert] in
theorem mem_union_left : ∀ (p q : List Nat) (x : Nat), x ∈ p → x ∈ union p q
  | [], _, _, h => by simp at h
  | a :: p, [], x, h => by simpa [union] using h
  | a :: p, b :: q, x, h => by
    unfold union
    by_cases hab : a < b
    · simp only [hab, ↓reduceIte]
      rcases List.mem_cons.mp h with h | h
      · subst h; exact List.mem_cons_self
      · exact List.mem_cons_of_mem _ (mem_union_left p (b :: q) x h)
    · by_cases hba : b < a
      · simp only [hab, hba, ↓reduceIte]
        exact List.mem_cons_of_mem _ (mem_union_left (a :: p) q x h)
      · simp only [hab, hba, ↓reduceIte]
        rcases List.mem_cons.mp h with h | h
        · subst h; exact List.mem_cons_self
        · exact List.mem_cons_of_mem _ (mem_union_left p q x h)

omit [Cert] in
theorem mem_union_right : ∀ (p q : List Nat) (x : Nat), x ∈ q → x ∈ union p q
  | _, [], _, h => by simp at h
  | [], b :: q, x, h => by simpa [union] using h
  | a :: p, b :: q, x, h => by
    unfold union
    by_cases hab : a < b
    · simp only [hab, ↓reduceIte]
      exact List.mem_cons_of_mem _ (mem_union_right p (b :: q) x h)
    · by_cases hba : b < a
      · simp only [hab, hba, ↓reduceIte]
        rcases List.mem_cons.mp h with h | h
        · subst h; exact List.mem_cons_self
        · exact List.mem_cons_of_mem _ (mem_union_right (a :: p) q x h)
      · simp only [hab, hba, ↓reduceIte]
        have hab' : a = b := by omega
        subst hab'
        rcases List.mem_cons.mp h with h | h
        · subst h; exact List.mem_cons_self
        · exact List.mem_cons_of_mem _ (mem_union_right p q x h)

omit [Cert] in
/-- A parameter region's claim, as `under` the set of parameters it names. -/
theorem place_params {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    {r : Reg} {ps : List Nat} (hp : params r = some ps) (h : place s base args r v) :
    place s base args (.B ps) v := by
  cases r with
  | A i => simp [params] at hp; subst hp; exact place_weaken ha (.A i) h
  | B qs => simp [params] at hp; subst hp; exact h
  | E k => simp [params] at hp
  | M k => simp [params] at hp
  | F _ _ _ _ _ => simp [params] at hp

omit [Cert] in
theorem place_joinP {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Reg) (h : place s base args a v ∨ place s base args b v) : place s base args (joinP a b) v := by
  have hM : place s base args (.M (max a.ub b.ub)) v := by
    intro j hj
    rcases h with h | h
    · obtain ⟨l, hl, hle⟩ := place_le ha a h j hj
      exact ⟨l, hl, by have := Nat.le_max_left a.ub b.ub; omega⟩
    · obtain ⟨l, hl, hle⟩ := place_le ha b h j hj
      exact ⟨l, hl, by have := Nat.le_max_right a.ub b.ub; omega⟩
  unfold joinP
  by_cases e : a = b
  · subst e; simp only [↓reduceIte]; rcases h with h | h <;> exact h
  · simp only [e, ↓reduceIte]
    cases hp : params a with
    | none => exact hM
    | some p =>
      cases hq : params b with
      | none => exact hM
      | some q =>
        intro j hj
        rcases h with h | h
        · obtain ⟨i, hi, rest⟩ := place_params ha hp h j hj
          exact ⟨i, mem_union_left p q i hi, rest⟩
        · obtain ⟨i, hi, rest⟩ := place_params ha hq h j hj
          exact ⟨i, mem_union_right p q i hi, rest⟩

omit [Cert] in
/-- `B []` claims that there is nothing. -/
theorem place_nil {s : St} {base : Nat} {args : List Val} {v : Val} (h : place s base args (.B []) v) : refs v = [] := by
  cases e : refs v with
  | nil => rfl
  | cons j js => obtain ⟨i, hi, _⟩ := h j (by rw [e]; exact List.mem_cons_self); cases hi

omit [Cert] in
theorem place_joinB {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Reg) (h : place s base args a v ∨ place s base args b v) : place s base args (joinB a b) v := by
  unfold joinB
  by_cases e : a = .B []
  · simp only [e, ↓reduceIte]
    rcases h with h | h
    · rw [e] at h; exact place_noObj (place_nil h) _
    · exact h
  · simp only [e, ↓reduceIte]
    by_cases e' : b = .B []
    · simp only [e', ↓reduceIte]
      rcases h with h | h
      · exact h
      · rw [e'] at h; exact place_noObj (place_nil h) _
    · simp only [e', ↓reduceIte]; exact place_joinP ha a b h

omit [Cert] in
theorem mem_joinSpots {α : Type} [BEq α] [LawfulBEq α] {a b : List α} {p : α} (h : p ∈ a ∨ p ∈ b) : p ∈ joinSpots a b := by
  unfold joinSpots
  by_cases hp : p ∈ a
  · exact List.mem_append_left _ hp
  · rcases h with h | h
    · exact absurd h hp
    · exact List.mem_append_right _ (List.mem_filter.mpr ⟨h, by simp [hp]⟩)

omit [Cert] in
theorem resOK_wider {s : St} {base : Nat} {args : List Val} {res res' : List Piece} {ret : Option RetSum} {vs : List Val}
    (hr : ∀ p, p ∈ res → p ∈ res') (h : ResOK s base args res ret vs) : ResOK s base args res' ret vs := by
  rcases h with h | h
  · exact Or.inl (hr _ h)
  · right
    match ret, h with
    | none, _ => trivial
    | some .fresh, h => exact hr _ h
    | some .m0, h => exact hr _ h
    | some (.reg (.E _)), h => exact hr _ h
    | some (.reg (.M _)), h => exact hr _ h
    | some (.reg (.F _ _ _ _ _)), h => exact hr _ h
    | some (.reg (.A 0)), h => exact hr _ h
    | some (.reg (.A (i + 1))), h => obtain ⟨p, hp, h⟩ := h; exact ⟨p, hr _ hp, h⟩
    | some (.reg (.B ps)), h =>
      exact ⟨fun h0 => hr _ (h.1 h0), fun i hi => by obtain ⟨p, hp, h⟩ := h.2 i hi; exact ⟨p, hr _ hp, h⟩⟩

/-- A function value is one a region that says more allows too. -/
theorem fnOK_wider {s : St} {base : Nat} {args : List Val} {a a' : Bool} {sp sp' : List Spot} {ps ps' : List Nat}
    {res res' : List Piece} {v : Val}
    (h : fnOK s base args a sp ps res v) (ha : a = true → a' = true) (hs : ∀ p, p ∈ sp → p ∈ sp')
    (hp : ∀ i, i ∈ ps → i ∈ ps') (hr : ∀ p, p ∈ res → p ∈ res') : fnOK s base args a' sp' ps' res' v := by
  rcases h with h | ⟨caps, body, env, vs, sm, e, hT, h | ⟨h1, ⟨i, hi, hv⟩, h2⟩ | ⟨h0, h1, h2⟩⟩
  · exact Or.inl h
  · exact Or.inr ⟨caps, body, env, vs, sm, e, hT, Or.inl (hs _ h)⟩
  · exact Or.inr ⟨caps, body, env, vs, sm, e, hT, Or.inr (Or.inl ⟨ha h1, ⟨i, hp i hi, hv⟩, hr _ h2⟩)⟩
  · refine Or.inr ⟨caps, body, env, vs, sm, e, hT, Or.inr (Or.inr ⟨fun h => ha (h0 h), ?_, resOK_wider hr h2⟩)⟩
    exact stoV_mono sm _ 0 (fun w _ ⟨p, hp', hq⟩ => ⟨p, hs p hp', hq⟩)
      (fun w _ ⟨i, hi, hw⟩ => sto_par ⟨i, hp i hi, hw⟩) h1

/-- Any function value a region allows, as one that may not be cast. -/
theorem kind_lost {s : St} {base : Nat} {args : List Val} {r : Reg} {v : Val} (h : kind s base args r v) (b : Reg) :
    kind s base args (.F true [.lost] [] b [.any]) v := by
  have plain : plainV v → kind s base args (.F true [.lost] [] b [.any]) v := Or.inl
  cases r with
  | E _ => exact plain h
  | M _ => exact plain h
  | A _ => exact plain h
  | B _ => exact plain h
  | F a sp ps _ res =>
    rcases h with h | ⟨caps, body, env, vs, sm, e, hT, _⟩
    · exact plain h
    · exact Or.inr ⟨caps, body, env, vs, sm, e, hT, Or.inl (by simp)⟩

theorem kind_joinP {s : St} {base : Nat} {args : List Val} {v : Val} (h : plainV v) (a b : Reg) :
    kind s base args (joinP a b) v := kind_plain h _

theorem claim_joinR {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Reg) (h : claim s base args (some a) v ∨ claim s base args (some b) v) :
    claim s base args (some (joinR a b)) v := by
  unfold joinR
  by_cases e : a = b
  · subst e; simp only [↓reduceIte]; rcases h with h | h <;> exact h
  · simp only [e, ↓reduceIte]
    have hp : place s base args (joinP a b) v := place_joinP ha a b (h.imp (·.1) (·.1))
    have lost : claim s base args (some (.F true [.lost] [] (joinP a b) [.any])) v :=
      ⟨hp, by rcases h with h | h <;> exact kind_lost h.2 _⟩
    have flat : (plainV v) → claim s base args (some (joinP a b)) v := fun h' => ⟨hp, kind_plain h' _⟩
    cases a with
    | F a1 sp ps b1 res =>
      cases b with
      | F a2 sp' ps' b2 res' =>
        refine ⟨place_joinB ha b1 b2 (h.imp (·.1) (·.1)), ?_⟩
        rcases h with h | h
        · exact fnOK_wider h.2 (fun h => by simp [h]) (fun _ hp => mem_joinSpots (Or.inl hp))
            (fun _ hi => mem_union_left _ _ _ hi) (fun _ hp => mem_joinSpots (Or.inl hp))
        · exact fnOK_wider h.2 (fun h => by simp [h]) (fun _ hp => mem_joinSpots (Or.inr hp))
            (fun _ hi => mem_union_right _ _ _ hi) (fun _ hp => mem_joinSpots (Or.inr hp))
      | E _ => exact lost
      | M _ => exact lost
      | A _ => exact lost
      | B _ => exact lost
    | E _ => cases b with
      | F _ _ _ _ _ => exact lost
      | _ => exact flat (by rcases h with h | h <;> exact h.2)
    | M _ => cases b with
      | F _ _ _ _ _ => exact lost
      | _ => exact flat (by rcases h with h | h <;> exact h.2)
    | A _ => cases b with
      | F _ _ _ _ _ => exact lost
      | _ => exact flat (by rcases h with h | h <;> exact h.2)
    | B _ => cases b with
      | F _ _ _ _ _ => exact lost
      | _ => exact flat (by rcases h with h | h <;> exact h.2)

theorem claim_joinR_left {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Reg) (h : claim s base args (some a) v) : claim s base args (some (joinR a b)) v :=
  claim_joinR ha a b (Or.inl h)

theorem claim_joinR_right {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Reg) (h : claim s base args (some b) v) : claim s base args (some (joinR a b)) v :=
  claim_joinR ha a b (Or.inr h)

/-- B10: the join of two regions is true of a value either is true of. -/
theorem claim_join {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (r1 r2 : Option Reg) (h : claim s base args r1 v ∨ claim s base args r2 v) :
    claim s base args (join r1 r2) v := by
  cases r1 with
  | none =>
    cases r2 with
    | none => rcases h with h | h <;> exact h
    | some b =>
      rcases h with h | h
      · exact claim_noObj h _
      · exact h
  | some a =>
    cases r2 with
    | none =>
      rcases h with h | h
      · exact h
      · exact claim_noObj h _
    | some b =>
      rcases h with h | h
      · exact claim_joinR_left ha a b h
      · exact claim_joinR_right ha a b h

end Cufet
