import CufetSound.Arenas
/-
The region lattice of section 5: weakening a region and joining two keep the claim true. Section 6
uses this for B2 (an item's region, weakened), B9 (a call's result) and B10 (the join after `If`).
-/
namespace Cufet

/-- What section 6's W5 gives every frame: each value it was called with leads only to alive
series, no deeper than its base. -/
abbrev ArgsOK (s : St) (base : Nat) (args : List Val) : Prop :=
  ∀ (i : Nat) (v : Val), args[i]? = some v → ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base

theorem claim_noObj {s : St} {base : Nat} {args : List Val} {v : Val} (h : refs v = []) :
    ∀ r, claim s base args r v
  | none => h
  | some (.E k) => by intro j hj; rw [h] at hj; cases hj
  | some (.M k) => by intro j hj; rw [h] at hj; cases hj
  | some (.A i) => by intro j hj; rw [h] at hj; cases hj
  | some (.B ps) => by intro j hj; rw [h] at hj; cases hj

/-- A claim puts the value no deeper than `base` plus the region's bound. -/
theorem claim_le {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val} :
    ∀ (r : Reg), claim s base args (some r) v → ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base + r.ub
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

theorem claim_weaken {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val} :
    ∀ (r : Reg), claim s base args (some r) v → claim s base args (some r.weaken) v
  | .E k, h => by intro j hj; exact ⟨base + k, h j hj, Nat.le_refl _⟩
  | .M k, h => h
  | .A i, h => by
    intro j hj
    obtain ⟨w, hw, hjw⟩ := h j hj
    obtain ⟨l, hl, _⟩ := ha i w hw j hjw
    exact ⟨i, by simp, w, j, hw, hjw, l, l, hl, hl, Nat.le_refl _⟩
  | .B ps, h => h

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

/-- A parameter region's claim, as `under` the set of parameters it names. -/
theorem claim_params {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    {r : Reg} {ps : List Nat} (hp : params r = some ps) (h : claim s base args (some r) v) :
    ∀ j, j ∈ refs v → ∃ i, i ∈ ps ∧ ∃ w j', args[i]? = some w ∧ j' ∈ refs w ∧
      ∃ l l', objLev s j = some l ∧ objLev s j' = some l' ∧ l ≤ l' := by
  cases r with
  | A i =>
    simp [params] at hp; subst hp
    have := claim_weaken ha (.A i) h
    exact this
  | B qs => simp [params] at hp; subst hp; exact h
  | E k => simp [params] at hp
  | M k => simp [params] at hp

theorem claim_joinR_left {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Reg) (h : claim s base args (some a) v) : claim s base args (some (joinR a b)) v := by
  unfold joinR
  by_cases e : a = b
  · simp only [e, ↓reduceIte]; rw [← e]; exact h
  · simp only [e, ↓reduceIte]
    cases hp : params a with
    | none =>
      intro j hj
      obtain ⟨l, hl, hle⟩ := claim_le ha a h j hj
      exact ⟨l, hl, by have := Nat.le_max_left a.ub b.ub; omega⟩
    | some p =>
      cases hq : params b with
      | none =>
        intro j hj
        obtain ⟨l, hl, hle⟩ := claim_le ha a h j hj
        exact ⟨l, hl, by have := Nat.le_max_left a.ub b.ub; omega⟩
      | some q =>
        intro j hj
        obtain ⟨i, hi, rest⟩ := claim_params ha hp h j hj
        exact ⟨i, mem_union_left p q i hi, rest⟩

theorem claim_joinR_right {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Reg) (h : claim s base args (some b) v) : claim s base args (some (joinR a b)) v := by
  unfold joinR
  by_cases e : a = b
  · simp only [e, ↓reduceIte]; exact h
  · simp only [e, ↓reduceIte]
    cases hp : params a with
    | none =>
      intro j hj
      obtain ⟨l, hl, hle⟩ := claim_le ha b h j hj
      exact ⟨l, hl, by have := Nat.le_max_right a.ub b.ub; omega⟩
    | some p =>
      cases hq : params b with
      | none =>
        intro j hj
        obtain ⟨l, hl, hle⟩ := claim_le ha b h j hj
        exact ⟨l, hl, by have := Nat.le_max_right a.ub b.ub; omega⟩
      | some q =>
        intro j hj
        obtain ⟨i, hi, rest⟩ := claim_params ha hq h j hj
        exact ⟨i, mem_union_right p q i hi, rest⟩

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
