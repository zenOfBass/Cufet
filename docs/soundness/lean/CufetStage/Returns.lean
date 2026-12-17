import CufetStage.Writes
/-
What a `Return` claims of its value on the way out of a function (B12), while each rabbit it leaves
is merged down: made in the function (`fresh`, at its base or above), alive (`m0`), a parameter
itself, or no deeper than one of the parameters in a set. At the call, every rabbit of the function
is merged, the top is its base again, and B9 reads the claim from there.
-/
namespace Cufet

variable [Cert]

def retClaim (s : St) (base : Nat) (args : List Val) : Option RetSum → Val → Prop
  | none, v => refs v = []
  | some .fresh, v => ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ base ≤ l
  | some .m0, v => ∀ j, j ∈ refs v → ∃ l, objLev s j = some l
  | some (.reg (.A i)), v => ∀ j, j ∈ refs v → ∃ w, args[i]? = some w ∧ j ∈ refs w
  | some (.reg (.B ps)), v => ∀ j, j ∈ refs v → ∃ i, i ∈ ps ∧ ∃ w j', args[i]? = some w ∧ j' ∈ refs w ∧
      ∃ l l', objLev s j = some l ∧ objLev s j' = some l' ∧ l ≤ l'
  | some (.reg _), v => ∀ j, j ∈ refs v → ∃ l, objLev s j = some l

/-- B12: a value returned, by the region the checker gave it. -/
def normP : Reg → RetSum
  | .E _ => .fresh
  | .M _ => .m0
  | r => .reg r

/-- The same of any value: for a function value, where it is. -/
def norm (r : Reg) : RetSum := normP r.place

theorem retClaim_of_claim {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val} :
    ∀ (r : Reg), claim s base args (some r) v → retClaim s base args (some (norm r)) v := by
  have flat : ∀ (r : Reg), place s base args r v → retClaim s base args (some (normP r)) v := by
    intro r h
    cases r with
    | E k => intro j hj; exact ⟨base + k, h j hj, by omega⟩
    | M k => intro j hj; obtain ⟨l, hl, _⟩ := h j hj; exact ⟨l, hl⟩
    | A i => exact h
    | B ps => exact h
    | F a sp ps b res => intro j hj; obtain ⟨l, hl, _⟩ := place_le ha (.F a sp ps b res) h j hj; exact ⟨l, hl⟩
  intro r h
  cases r with
  | F a sp ps b res =>
    show retClaim s base args (some (normP (if b = .B [] then .M 0 else b))) v
    by_cases e : b = .B []
    · simp only [e, ↓reduceIte]
      have h1 : refs v = [] := place_nil (base := base) (args := args) (by have := h.1; rw [e] at this; exact this)
      exact flat (.M 0) (place_noObj h1 _)
    · simp only [e, ↓reduceIte]; exact flat b h.1
  | E k => exact flat _ h.1
  | M k => exact flat _ h.1
  | A i => exact flat _ h.1
  | B ps => exact flat _ h.1

omit [Cert] in
theorem retClaim_live {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val} :
    ∀ (r : Option RetSum), retClaim s base args r v → ∀ j, j ∈ refs v → ∃ l, objLev s j = some l
  | none, h, j, hj => by simp only [retClaim] at h; rw [h] at hj; cases hj
  | some .fresh, h, j, hj => by obtain ⟨l, hl, _⟩ := h j hj; exact ⟨l, hl⟩
  | some .m0, h, j, hj => h j hj
  | some (.reg (.A i)), h, j, hj => by
    obtain ⟨w, hw, hjw⟩ := h j hj
    obtain ⟨l, hl, _⟩ := ha i w hw j hjw; exact ⟨l, hl⟩
  | some (.reg (.B ps)), h, j, hj => by obtain ⟨_, _, _, _, _, _, l, _, hl, _⟩ := h j hj; exact ⟨l, hl⟩
  | some (.reg (.E _)), h, j, hj => h j hj
  | some (.reg (.M _)), h, j, hj => h j hj
  | some (.reg (.F _ _ _ _ _)), h, j, hj => h j hj

omit [Cert] in
theorem retClaim_m0 {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (r : Option RetSum) (h : retClaim s base args r v) : retClaim s base args (some .m0) v :=
  retClaim_live ha r h

omit [Cert] in
theorem retClaim_noObj {s : St} {base : Nat} {args : List Val} {v : Val} (h : refs v = []) :
    ∀ r, retClaim s base args r v
  | none => h
  | some .fresh => by intro j hj; rw [h] at hj; cases hj
  | some .m0 => by intro j hj; rw [h] at hj; cases hj
  | some (.reg (.A _)) => by intro j hj; rw [h] at hj; cases hj
  | some (.reg (.B _)) => by intro j hj; rw [h] at hj; cases hj
  | some (.reg (.E _)) => by intro j hj; rw [h] at hj; cases hj
  | some (.reg (.M _)) => by intro j hj; rw [h] at hj; cases hj
  | some (.reg (.F _ _ _ _ _)) => by intro j hj; rw [h] at hj; cases hj

omit [Cert] in
/-- A parameter claim, read as `reg`, is a region's claim. -/
theorem retClaim_reg {s : St} {base : Nat} {args : List Val} {v : Val} {x : Reg}
    (hx : params x ≠ none) (h : retClaim s base args (some (.reg x)) v) : place s base args x v := by
  cases x with
  | A i => exact h
  | B ps => exact h
  | E k => simp [params] at hx
  | M k => simp [params] at hx
  | F _ _ _ _ _ => simp [params] at hx

omit [Cert] in
theorem retClaim_joinRet {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Option RetSum) (h : retClaim s base args a v ∨ retClaim s base args b v) :
    retClaim s base args (joinRet a b) v := by
  cases a with
  | none =>
    cases b with
    | none => rcases h with h | h <;> exact h
    | some b => rcases h with h | h
                · exact retClaim_noObj h _
                · exact h
  | some a =>
    cases b with
    | none => rcases h with h | h
              · exact h
              · exact retClaim_noObj h _
    | some b =>
      unfold joinRet
      by_cases e : a = b
      · subst e; simp only [↓reduceIte]; rcases h with h | h <;> exact h
      · simp only [e, ↓reduceIte]
        have toM : retClaim s base args (some .m0) v := by
          rcases h with h | h
          · exact retClaim_m0 ha _ h
          · exact retClaim_m0 ha _ h
        cases a with
        | reg x =>
          cases b with
          | reg y =>
            have exy : x ≠ y := fun h' => e (by rw [h'])
            cases hp : params x with
            | none =>
              show retClaim s base args (some (.reg (joinP x y))) v
              unfold joinP; simp only [exy, ↓reduceIte, hp]; exact toM
            | some p =>
              cases hq : params y with
              | none =>
                show retClaim s base args (some (.reg (joinP x y))) v
                unfold joinP; simp only [exy, ↓reduceIte, hp, hq]; exact toM
              | some q =>
                have hc : place s base args (joinP x y) v := place_joinP ha x y (by
                  rcases h with h | h
                  · exact Or.inl (retClaim_reg (by rw [hp]; simp) h)
                  · exact Or.inr (retClaim_reg (by rw [hq]; simp) h))
                show retClaim s base args (some (.reg (joinP x y))) v
                unfold joinP at hc ⊢
                simp only [exy, ↓reduceIte, hp, hq] at hc ⊢
                exact hc
          | fresh => exact toM
          | m0 => exact toM
        | fresh => cases b <;> exact toM
        | m0 => cases b <;> exact toM

omit [Cert] in
theorem retClaim_merged {s : St} {base : Nat} {args : List Val} {L : List Nat} {p a : Nat}
    (hs : s.stack.toList = L ++ [p, a]) (hnd : (L ++ [p, a]).Nodup) (hb : base ≤ L.length)
    (ha : ArgsOK s base args) {v : Val} :
    ∀ (r : Option RetSum), retClaim s base args r v → retClaim (merged s) base args r v
  | none, h => h
  | some .fresh, h => by
    intro j hj
    obtain ⟨l, hl, hle⟩ := h j hj
    refine ⟨fold L.length l, by rw [objLev_merged hs hnd, hl]; rfl, ?_⟩
    unfold fold; split <;> omega
  | some .m0, h => by
    intro j hj
    obtain ⟨l, hl⟩ := h j hj
    exact ⟨fold L.length l, by rw [objLev_merged hs hnd, hl]; rfl⟩
  | some (.reg (.A i)), h => h
  | some (.reg (.B ps)), h => by
    intro j hj
    obtain ⟨i, hi, w, j', hw, hj', l, l', hl, hl', hle⟩ := h j hj
    obtain ⟨l0, hl0, hle0⟩ := ha i w hw j' hj'
    have e : l0 = l' := Option.some.inj (hl0.symm.trans hl')
    have hlt : objLev s j' = some l' := hl'
    have := objLev_le_top hs hlt
    refine ⟨i, hi, w, j', hw, hj', fold L.length l, fold L.length l', by rw [objLev_merged hs hnd, hl]; rfl,
      by rw [objLev_merged hs hnd, hl']; rfl, ?_⟩
    have := objLev_le_top hs hl
    simp at this
    exact fold_mono hle (by omega)
  | some (.reg (.E _)), h => by
    intro j hj
    obtain ⟨l, hl⟩ := h j hj
    exact ⟨fold L.length l, by rw [objLev_merged hs hnd, hl]; rfl⟩
  | some (.reg (.M _)), h => by
    intro j hj
    obtain ⟨l, hl⟩ := h j hj
    exact ⟨fold L.length l, by rw [objLev_merged hs hnd, hl]; rfl⟩
  | some (.reg (.F _ _ _ _ _)), h => by
    intro j hj
    obtain ⟨l, hl⟩ := h j hj
    exact ⟨fold L.length l, by rw [objLev_merged hs hnd, hl]; rfl⟩

omit [Cert] in
/-- At the call, every rabbit merged: a value made in the function is at its base exactly, and any
other value no deeper (B9). -/
theorem retClaim_arrived_fresh {s : St} {base : Nat} {args : List Val} {v : Val}
    (htop : s.stack.size - 1 = base) (h : retClaim s base args (some .fresh) v) :
    ∀ j, j ∈ refs v → objLev s j = some base := by
  intro j hj
  obtain ⟨l, hl, hle⟩ := h j hj
  have := objLev_le_top (L := s.stack.toList) rfl hl
  simp at this
  have : l = base := by omega
  subst this; exact hl

omit [Cert] in
theorem retClaim_arrived_le {s : St} {base : Nat} {v : Val}
    (htop : s.stack.size - 1 = base) (hlive : ∀ j, j ∈ refs v → ∃ l, objLev s j = some l) :
    ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base := by
  intro j hj
  obtain ⟨l, hl⟩ := hlive j hj
  have := objLev_le_top (L := s.stack.toList) rfl hl
  simp at this
  exact ⟨l, hl, by omega⟩

end Cufet
