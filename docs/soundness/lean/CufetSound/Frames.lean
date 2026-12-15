import CufetSound.Scopes
/-
A frame stays well formed through `Define` (B3), `becomes` (B4), a block's scope opening, a block's
scope closing (the names the checker drops, `dropNew`), and the end of a rabbit (B11).
-/
namespace Cufet

variable [Cert]

/-- The environment after `Define x as v.`, as `checkStmt` builds it. -/
def defEnv (env : Env) (x : String) (t : Ty) (r : Option Reg) : Env :=
  let env' := { env with slot := put env.slot x env.d, types := put env.types x t }
  match r with
  | some r => { env' with region := put env.region x r }
  | none => env'

/-- The environment after `x becomes v.`, as `checkStmt` builds it. -/
def setEnv (env : Env) (x : String) (r : Option Reg) : Env :=
  match r with
  | some r => { env with region := put env.region x r }
  | none => env

omit [Cert] in
theorem region_defEnv (env : Env) (x y : String) (t : Ty) (r : Option Reg) (h : y ≠ x) :
    (defEnv env x t r).region.lookup y = env.region.lookup y := by
  cases r <;> simp [defEnv, lookup_put, h]

omit [Cert] in
theorem region_setEnv (env : Env) (x y : String) (r : Option Reg) (h : y ≠ x) :
    (setEnv env x r).region.lookup y = env.region.lookup y := by
  cases r <;> simp [setEnv, lookup_put, h]

theorem claim_region_new {s : St} {base : Nat} {args : List Val} {v : Val} (env : Env) (x : String)
    (r : Option Reg) (hc : claim s base args r v) (hreg : ∀ r', r = some r' → env.region.lookup x = some r') :
    claim s base args (env.region.lookup x) v := by
  cases r with
  | none => exact claim_noObj hc _
  | some r' => rw [hreg r' rfl]; exact hc

theorem FrameOK_define {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) {sc : List (String × Val)} {rest : List (List (String × Val))}
    (hsc : fr.scopes = sc :: rest) {x : String} {t : Ty} {v : Val} {r : Option Reg}
    (hx : c.env.types.lookup x = none) (hv : valOK s ty t v)
    (hw : ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ top) (hc : claim s fr.base c.args r v) :
    FrameOK s ty { fr with scopes := ((x, v) :: sc) :: rest } { c with env := defEnv c.env x t r } top := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  rw [hsc] at h2 h3 h5
  have hxk : x ∉ (List.map keys (sc :: rest)).flatten := by
    intro hm; have := (h3 x).mpr hm; rw [hx] at this; simp at this
  have hslot : (defEnv c.env x t r).slot = put c.env.slot x c.env.d := by cases r <;> rfl
  have htypes : (defEnv c.env x t r).types = put c.env.types x t := by cases r <;> rfl
  have hd : (defEnv c.env x t r).d = c.env.d := by cases r <;> rfl
  refine ⟨by simp only [hd]; exact h1, ?_, ?_, ?_, ?_, h6⟩
  · simp only [keys, List.flatten_cons, List.map] at h2 hxk ⊢
    simp only [List.cons_append, List.nodup_cons]
    exact ⟨by simpa using hxk, h2⟩
  · intro y
    simp only [htypes, lookup_put]
    by_cases e : y = x
    · subst e; simp [keys]
    · simp only [e, ↓reduceIte, h3 y]
      simp [keys, e]
  · intro y
    simp only [hslot, htypes, lookup_put]
    by_cases e : y = x
    · simp [e]
    · simp only [e, ↓reduceIte]; exact h4 y
  · intro y t' v' ht hl
    simp only [htypes, lookup_put] at ht
    rw [lookupIn_cons_define] at hl
    by_cases e : y = x
    · subst e
      simp only [↓reduceIte, Option.some.injEq] at ht hl
      subst ht; subst hl
      refine ⟨hv, ⟨c.env.d, by simp [hslot, lookup_put], by simp [hd], ?_⟩, ?_⟩
      · intro j hj; obtain ⟨l, hl', hle⟩ := hw j hj; exact ⟨l, hl', by simp; omega⟩
      · apply claim_region_new _ _ r hc
        intro r' hr; subst hr; simp [defEnv, lookup_put]
    · simp only [e, ↓reduceIte] at ht hl
      obtain ⟨a, ⟨sl, hs, hsd, hw'⟩, hc'⟩ := h5 y t' v' ht hl
      refine ⟨a, ⟨sl, by simp [hslot, lookup_put, e, hs], by simp [hd]; exact hsd, hw'⟩, ?_⟩
      rw [region_defEnv _ _ _ _ _ e]; exact hc'

theorem FrameOK_assign {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) {x : String} {t : Ty} {sl : Nat} {v : Val} {r : Option Reg}
    (hx : c.env.types.lookup x = some t) (hsl : c.env.slot.lookup x = some sl) (hv : valOK s ty t v)
    (hw : ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ fr.base + sl) (hc : claim s fr.base c.args r v)
    {scs' : List (List (String × Val))} (hk : scs'.map keys = fr.scopes.map keys)
    (hl : ∀ y, lookupIn scs' y = if y = x then some v else lookupIn fr.scopes y) :
    FrameOK s ty { fr with scopes := scs' } { c with env := setEnv c.env x r } top := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  have hslot : (setEnv c.env x r).slot = c.env.slot := by cases r <;> rfl
  have htypes : (setEnv c.env x r).types = c.env.types := by cases r <;> rfl
  have hd : (setEnv c.env x r).d = c.env.d := by cases r <;> rfl
  refine ⟨by simp only [hd]; exact h1, by simp only [hk]; exact h2, ?_, ?_, ?_, h6⟩
  · intro y; simp only [htypes, hk]; exact h3 y
  · intro y; simp only [hslot, htypes]; exact h4 y
  · intro y t' v' ht hl'
    simp only [htypes] at ht
    rw [hl] at hl'
    by_cases e : y = x
    · subst e
      simp only [↓reduceIte, Option.some.injEq] at hl'
      subst hl'
      rw [hx] at ht; cases ht
      obtain ⟨sld, hsd⟩ : ∃ w, lookupIn fr.scopes y = some w := by
        have hm := (h3 y).mp (by rw [hx]; rfl)
        obtain ⟨sc, hsc, hk'⟩ := List.mem_flatten.mp hm
        obtain ⟨sc', hsc', e'⟩ := List.mem_map.mp hsc
        subst e'
        obtain ⟨b, hb, eb⟩ := List.mem_map.mp hk'
        exact ⟨b.2, lookupIn_of_mem fr.scopes h2 sc' hsc' (by rw [← eb]; exact hb)⟩
      obtain ⟨_, ⟨sl', hs', hsd', _⟩, _⟩ := h5 y t sld hx hsd
      rw [hsl] at hs'; cases hs'
      refine ⟨hv, ⟨sl, by simp [hslot, hsl], by simp [hd]; exact hsd', hw⟩, ?_⟩
      apply claim_region_new _ _ r hc
      intro r' hr; subst hr; simp [setEnv, lookup_put]
    · simp only [e, ↓reduceIte] at hl'
      obtain ⟨a, ⟨sl', hs, hsd, hw'⟩, hc'⟩ := h5 y t' v' ht hl'
      refine ⟨a, ⟨sl', by simp [hslot, hs], by simp [hd]; exact hsd, hw'⟩, ?_⟩
      rw [region_setEnv _ _ _ _ e]; exact hc'

theorem FrameOK_push {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) : FrameOK s ty { fr with scopes := [] :: fr.scopes } c top := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  refine ⟨h1, by simpa [keys] using h2, by simpa [keys] using h3, h4, ?_, h6⟩
  intro y t v ht hl
  rw [lookupIn_push] at hl
  exact h5 y t v ht hl

omit [Cert] in
theorem lookup_keep {β : Type} (before : Env) (l : List (String × β)) (y : String) :
    (l.filter (fun x => (List.lookup x.fst before.slot).isSome)).lookup y =
      if (before.slot.lookup y).isSome then l.lookup y else none :=
  lookup_filter l (fun y => (before.slot.lookup y).isSome) y

/-- The names the checker keeps after a block: those that were there before it. -/
theorem FrameOK_exit {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) {top' : List (String × Val)} {rest' : List (List (String × Val))}
    (hsc : fr.scopes = top' :: rest') {before : Env}
    (hb : ∀ y, (before.slot.lookup y).isSome ↔ y ∈ (rest'.map keys).flatten) :
    FrameOK s ty { fr with scopes := rest' } { c with env := dropNew before c.env } top := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  rw [hsc] at h2 h3 h5
  simp only [List.map_cons, List.flatten_cons, List.nodup_append] at h2
  have keep : ∀ y, y ∈ (rest'.map keys).flatten → y ∉ keys top' := by
    intro y hy hk; exact h2.2.2 y hk y hy rfl
  refine ⟨h1, h2.2.1, ?_, ?_, ?_, h6⟩
  · intro y
    simp only [dropNew, lookup_keep]
    by_cases hy : (before.slot.lookup y).isSome
    · simp only [hy, ↓reduceIte]
      rw [h3 y]
      have hin := (hb y).mp hy
      simp only [List.map_cons, List.flatten_cons, List.mem_append]
      exact ⟨fun _ => hin, fun _ => Or.inr hin⟩
    · simp only [hy, Bool.false_eq_true, ↓reduceIte, Option.isSome_none]
      exact ⟨fun h => absurd h (by simp), fun h => absurd ((hb y).mpr h) hy⟩
  · intro y
    simp only [dropNew, lookup_keep]
    by_cases hy : (before.slot.lookup y).isSome
    · simp only [hy, ↓reduceIte]; exact h4 y
    · simp only [hy, Bool.false_eq_true, ↓reduceIte]; exact Iff.rfl
  · intro y t v ht hl
    simp only [dropNew, lookup_keep] at ht
    by_cases hy : (before.slot.lookup y).isSome
    · simp only [hy, ↓reduceIte] at ht
      have hin := (hb y).mp hy
      have hl' : lookupIn (top' :: rest') y = some v := by rw [lookupIn_not_top (keep y hin)]; exact hl
      obtain ⟨a, ⟨sl, hs, hsd, hw⟩, hc⟩ := h5 y t v ht hl'
      refine ⟨a, ⟨sl, by simp only [dropNew, lookup_keep, hy, ↓reduceIte]; exact hs, hsd, hw⟩, ?_⟩
      simp only [dropNew, lookup_keep, hy, ↓reduceIte]; exact hc
    · simp only [hy, Bool.false_eq_true, ↓reduceIte] at ht; cases ht

/-- A frame at a shallower depth `d'`, every name's slot within it: the end of a rabbit. -/
theorem FrameOK_shallower {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) {d' : Nat} (hd : ∀ y sl, c.env.slot.lookup y = some sl → sl ≤ d') :
    FrameOK s ty fr { c with env := { c.env with d := d' } } (fr.base + d') := by
  obtain ⟨_, h2, h3, h4, h5, h6⟩ := hf
  refine ⟨rfl, h2, h3, h4, ?_, h6⟩
  intro y t v ht hl
  obtain ⟨a, ⟨sl, hs, _, hw⟩, hc⟩ := h5 y t v ht hl
  exact ⟨a, ⟨sl, hs, hd y sl hs, hw⟩, hc⟩

end Cufet
