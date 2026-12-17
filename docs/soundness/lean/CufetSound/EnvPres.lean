import CufetSound.Maps
/-
Through every checked statement of a typed program the checker's environment stays as `EnvOK`
describes it, and a name it had before keeps its slot and its type.
-/
namespace Cufet

variable [Cert]

/-- `env'` keeps every name of `env` as it was, at the same depth. -/
def Stable (env env' : Env) : Prop :=
  env'.d = env.d ∧ ∀ y, (env.slot.lookup y).isSome →
    env'.slot.lookup y = env.slot.lookup y ∧ env'.types.lookup y = env.types.lookup y

omit [Cert] in
theorem Stable.refl (env : Env) : Stable env env := ⟨rfl, fun _ _ => ⟨rfl, rfl⟩⟩

omit [Cert] in
theorem Stable.trans {a b c : Env} (h1 : Stable a b) (h2 : Stable b c) : Stable a c := by
  refine ⟨h2.1.trans h1.1, fun y hy => ?_⟩
  obtain ⟨e1, e2⟩ := h1.2 y hy
  have hy' : (b.slot.lookup y).isSome := by rw [e1]; exact hy
  obtain ⟨e3, e4⟩ := h2.2 y hy'
  exact ⟨e3.trans e1, e4.trans e2⟩

omit [Cert] in
theorem lookup_cons {β : Type} (x y : String) (t : β) (l : List (String × β)) :
    ((x, t) :: l).lookup y = if y = x then some t else l.lookup y := by
  by_cases e : y = x
  · subst e; simp [List.lookup]
  · have : (y == x) = false := by simp [e]
    simp [List.lookup, this, e]

omit [Cert] in
theorem typedStmt_define {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String}
    {t : Ty} {e : Expr} (h : typedStmt fs Rt lp tr Γ (.define sid x t e) = some Γ') :
    Γ.lookup x = none ∧ typeE fs Γ e = some t.e ∧ Γ' = (x, t) :: Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc
    simp only [Bool.and_eq_true, Option.isNone_iff_eq_none, beq_iff_eq] at hc
    cases h; exact ⟨hc.1, hc.2, rfl⟩
  · cases h

omit [Cert] in
theorem envOK_define {env : Env} {Γ : Ctx} {x : String} {t : Ty} {r : Option Reg}
    (hE : EnvOK env Γ) (hx : Γ.lookup x = none) (hr : r.isSome) :
    EnvOK (defEnv env x t r) ((x, t) :: Γ) ∧ Stable env (defEnv env x t r) := by
  obtain ⟨r0, hr0⟩ := Option.isSome_iff_exists.mp hr
  subst hr0
  obtain ⟨h1, h2, h3, h4⟩ := hE
  have hxt : env.types.lookup x = none := by rw [← h1 x]; exact hx
  have hxs : env.slot.lookup x = none := by
    cases hs : env.slot.lookup x with
    | none => rfl
    | some _ => have := (h2 x).mp (by rw [hs]; rfl); rw [hxt] at this; cases this
  refine ⟨⟨?_, ?_, ?_, ?_⟩, rfl, ?_⟩
  · intro y; simp only [defEnv, lookup_cons, lookup_put, h1 y]
  · intro y; simp only [defEnv, lookup_put]; by_cases e : y = x <;> simp [e, h2 y]
  · intro y hy; simp only [defEnv, lookup_put] at hy ⊢
    by_cases e : y = x
    · simp [e]
    · simp only [e, ↓reduceIte] at hy ⊢; exact h3 y hy
  · intro y sl hy; simp only [defEnv, lookup_put] at hy ⊢
    by_cases e : y = x
    · simp only [e, ↓reduceIte, Option.some.injEq] at hy; omega
    · simp only [e, ↓reduceIte] at hy; exact h4 y sl hy
  · intro y hy
    have e : y ≠ x := by intro e; subst e; rw [hxs] at hy; cases hy
    simp [defEnv, lookup_put, e]

omit [Cert] in
theorem envOK_set {env : Env} {Γ : Ctx} {x : String} {r : Option Reg} (hE : EnvOK env Γ) :
    EnvOK (setEnv env x r) Γ ∧ Stable env (setEnv env x r) := by
  obtain ⟨h1, h2, h3, h4⟩ := hE
  cases r with
  | none => exact ⟨⟨h1, h2, h3, h4⟩, Stable.refl _⟩
  | some r =>
    refine ⟨⟨h1, h2, ?_, h4⟩, Stable.refl env |> fun h => ⟨rfl, fun y hy => ⟨rfl, rfl⟩⟩⟩
    intro y hy; simp only [setEnv, lookup_put]
    by_cases e : y = x
    · simp [e]
    · simp only [e, ↓reduceIte]; exact h3 y hy

omit [Cert] in
theorem envOK_join {env : Env} {Γ : Ctx} (l r : Env) (hE : EnvOK env Γ) :
    EnvOK (joinEnvs env l r) Γ ∧ Stable env (joinEnvs env l r) := by
  obtain ⟨h1, h2, h3, h4⟩ := hE
  refine ⟨⟨h1, h2, ?_, h4⟩, ⟨rfl, fun y _ => ⟨rfl, rfl⟩⟩⟩
  intro y hy
  have := h3 y hy
  simp only [joinEnvs]
  rw [lookup_map_pair env.region (fun x v => (join (l.region.lookup x) (r.region.lookup x)).getD v) y]
  simpa using this

omit [Cert] in
theorem envOK_dropNew {env after : Env} {Γ Γ'' : Ctx} (hE : EnvOK env Γ) (hA : EnvOK after Γ'')
    (hs : Stable env after) :
    EnvOK (dropNew env after) Γ ∧ Stable env (dropNew env after) ∧
      ∀ y, ((dropNew env after).slot.lookup y).isSome ↔ (env.slot.lookup y).isSome := by
  obtain ⟨h1, h2, h3, h4⟩ := hE
  obtain ⟨a1, a2, a3, a4⟩ := hA
  refine ⟨⟨?_, ?_, ?_, ?_⟩, ⟨hs.1, ?_⟩, ?_⟩
  · intro y
    simp only [dropNew, lookup_keep]
    by_cases hk : (env.slot.lookup y).isSome
    · simp only [hk, ↓reduceIte]; rw [(hs.2 y hk).2, h1 y]
    · simp only [hk, Bool.false_eq_true, ↓reduceIte]
      rw [h1 y]
      cases ht : env.types.lookup y with
      | none => rfl
      | some _ => exact absurd ((h2 y).mpr (by rw [ht]; rfl)) hk
  · intro y
    simp only [dropNew, lookup_keep]
    by_cases hk : (env.slot.lookup y).isSome
    · simp only [hk, ↓reduceIte]; exact a2 y
    · simp only [hk, Bool.false_eq_true, ↓reduceIte]; exact Iff.rfl
  · intro y hy
    simp only [dropNew, lookup_keep] at hy ⊢
    by_cases hk : (env.slot.lookup y).isSome
    · simp only [hk, ↓reduceIte] at hy ⊢; exact a3 y hy
    · simp only [hk, Bool.false_eq_true, ↓reduceIte] at hy; cases hy
  · intro y sl hy
    simp only [dropNew, lookup_keep] at hy
    by_cases hk : (env.slot.lookup y).isSome
    · simp only [hk, ↓reduceIte] at hy
      rw [(hs.2 y hk).1] at hy
      show sl ≤ after.d
      rw [hs.1]; exact h4 y sl hy
    · simp only [hk, Bool.false_eq_true, ↓reduceIte] at hy; cases hy
  · intro y hk
    simp only [dropNew, lookup_keep, hk, ↓reduceIte]
    exact ⟨(hs.2 y hk).1, (hs.2 y hk).2⟩
  · intro y
    simp only [dropNew, lookup_keep]
    by_cases hk : (env.slot.lookup y).isSome
    · simp only [hk, ↓reduceIte]; rw [(hs.2 y hk).1]; simp [hk]
    · simp only [hk, Bool.false_eq_true, ↓reduceIte]; simp

omit [Cert] in
theorem envOK_deeper {env : Env} {Γ : Ctx} (hE : EnvOK env Γ) : EnvOK { env with d := env.d + 1 } Γ :=
  ⟨hE.1, hE.2.1, hE.2.2.1, fun y sl h => by have := hE.2.2.2 y sl h; show sl ≤ env.d + 1; omega⟩

omit [Cert] in
theorem envOK_rabbitExit {env inner : Env} {Γ : Ctx} (hE : EnvOK env Γ) (hI : EnvOK inner Γ)
    (hs : Stable { env with d := env.d + 1 } inner)
    (hn : ∀ y, (inner.slot.lookup y).isSome ↔ (env.slot.lookup y).isSome) :
    EnvOK { inner with d := env.d } Γ ∧ Stable env { inner with d := env.d } := by
  refine ⟨⟨hI.1, hI.2.1, hI.2.2.1, ?_⟩, ⟨rfl, fun y hy => hs.2 y hy⟩⟩
  intro y sl h
  have hy : (env.slot.lookup y).isSome := (hn y).mp (by rw [h]; rfl)
  have e := (hs.2 y hy).1
  rw [e] at h
  exact hE.2.2.2 y sl h

omit [Cert] in
/-- The regions replaced by others of the same names. -/
theorem envOK_region {env : Env} {Γ : Ctx} {X : RegMap} (hE : EnvOK env Γ) (hk : SameKeys env.region X) :
    EnvOK { env with region := X } Γ ∧ Stable env { env with region := X } :=
  ⟨⟨hE.1, hE.2.1, fun y hy => (hk y).mp (hE.2.2.1 y hy), hE.2.2.2⟩, ⟨rfl, fun _ _ => ⟨rfl, rfl⟩⟩⟩

omit [Cert] in
theorem typedStmt_deflam {fs : List Func} {R : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String}
    {caps : List (String × Ty)} {body : List Stmt} (h : typedStmt fs R lp tr Γ (.deflam sid x caps body) = some Γ') :
    Γ.lookup x = none ∧ capsOK Γ caps = true ∧ typedStmts fs (lamRet body) false false (("q", .SS) :: caps) body = true ∧
      Γ' = (x, .F) :: Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc
    simp only [Bool.and_eq_true] at hc
    cases h
    exact ⟨by simpa using hc.1.1, hc.1.2, hc.2, rfl⟩
  · cases h

omit [Cert] in
theorem typedStmt_retlam {fs : List Func} {R : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat}
    {caps : List (String × Ty)} {body : List Stmt} (h : typedStmt fs R lp tr Γ (.retlam sid caps body) = some Γ') :
    R = some .F ∧ capsOK Γ caps = true ∧ typedStmts fs (lamRet body) false false (("q", .SS) :: caps) body = true ∧ Γ' = Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc
    simp only [Bool.and_eq_true] at hc
    cases h
    exact ⟨by simpa using hc.1.1, hc.1.2, hc.2, rfl⟩
  · cases h

omit [Cert] in
theorem typedStmt_task {fs : List Func} {R : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {body : List Stmt}
    {x : String} {t : Ty} (h : typedStmt fs R lp tr Γ (.task sid body x t) = some Γ') :
    Γ.lookup x = none ∧ t ≠ .F ∧ t ≠ .SF ∧ givesBack body t = true ∧ typedStmts fs none false false Γ body = true ∧
      Γ' = (x, t) :: Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc
    simp only [Bool.and_eq_true, bne_iff_ne] at hc
    cases h
    exact ⟨by simpa using hc.1.1.1.1, hc.1.1.1.2, hc.1.1.2, hc.1.2, hc.2, rfl⟩
  · cases h

omit [Cert] in
theorem typedStmt_insx {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.insx sid x e) = some Γ') : Γ.lookup x = some .SX ∧ typeE fs Γ e = some .X ∧ Γ' = Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; cases h; exact ⟨hc.1, hc.2, rfl⟩
  · cases h

omit [Cert] in
theorem typedStmt_setix {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.setix sid x e) = some Γ') : Γ.lookup x = some .SX ∧ typeE fs Γ e = some .X ∧ Γ' = Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; cases h; exact ⟨hc.1, hc.2, rfl⟩
  · cases h

omit [Cert] in
theorem typedStmt_setx {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.setx sid x e) = some Γ') : Γ.lookup x = some .X ∧ typeE fs Γ e = some .X ∧ Γ' = Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; cases h; exact ⟨hc.1, hc.2, rfl⟩
  · cases h

omit [Cert] in
/-- What a loop's row adds to the typing context. -/
def rowCtx (row : String) (t : Ty) (key : Option String) (Γ : Ctx) : Ctx :=
  match key with
  | some k => (k, .X) :: (row, t) :: Γ
  | none => (row, t) :: Γ

omit [Cert] in
theorem typedStmt_each {fs : List Func} {R : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {row x : String}
    {key : Option String} {whole : Bool} {body : List Stmt} {t tx : Ty} (hx : Γ.lookup x = some tx) (hv : rowVal tx = some t)
    (h : typedStmt fs R lp tr Γ (.each sid row key whole x body) = some Γ') :
    Γ' = Γ ∧ Γ.lookup row = none ∧ typedStmts fs R true tr (rowCtx row t key Γ) body = true ∧
      (∀ k, key = some k → Γ.lookup k = none ∧ k ≠ row ∧ tx = .MT) ∧ (key = none → tx ≠ .MT) := by
  simp only [typedStmt, hx, Option.bind_some, hv] at h
  cases key with
  | none =>
    simp only [] at h
    split at h
    · rename_i hc
      cases h
      simp only [Bool.and_eq_true, Option.isNone_iff_eq_none, bne_iff_ne, ne_eq, Option.some.injEq] at hc
      exact ⟨rfl, hc.1.1, hc.2, fun _ h => (by cases h), fun _ => hc.1.2⟩
    · cases h
  | some k =>
    simp only [] at h
    split at h
    · rename_i hc
      cases h
      simp only [Bool.and_eq_true, Option.isNone_iff_eq_none, bne_iff_ne, ne_eq, beq_iff_eq, Option.some.injEq] at hc
      exact ⟨rfl, hc.1.1, hc.2, fun _ h => (by cases h; exact ⟨hc.1.2.1.1, hc.1.2.1.2, hc.1.2.2⟩), fun h => by cases h⟩
    · cases h

omit [Cert] in
theorem typedStmt_callf {fs : List Func} {R : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {f x : String}
    (h : typedStmt fs R lp tr Γ (.callf sid f x) = some Γ') :
    Γ.lookup f = some .F ∧ Γ.lookup x = some .SS ∧ Γ' = Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true] at hc; cases h
    exact ⟨by simpa using hc.1, by simpa using hc.2, rfl⟩
  · cases h

omit [Cert] in
theorem typedStmt_usef {fs : List Func} {R : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {f : String}
    (h : typedStmt fs R lp tr Γ (.usef sid f) = some Γ') : Γ.lookup f = some .F ∧ Γ' = Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; cases h; exact ⟨by simpa using hc, rfl⟩
  · cases h

omit [Cert] in
theorem typedStmt_useg {fs : List Func} {R : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {f : String}
    (h : typedStmt fs R lp tr Γ (.useg sid f) = some Γ') : Γ.lookup f = some .F ∧ Γ' = Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; cases h; exact ⟨by simpa using hc, rfl⟩
  · cases h

omit [Cert] in
theorem typedStmt_usefs {fs : List Func} {R : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String}
    (h : typedStmt fs R lp tr Γ (.usefs sid x) = some Γ') : Γ.lookup x = some .SF ∧ Γ' = Γ := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; cases h; exact ⟨by simpa using hc, rfl⟩
  · cases h

/-- Every checked statement of a typed body keeps the environment as `EnvOK` says. -/
theorem env_checks (fs : List Func) (Rt : Option Ty) (lp tr : Bool) : ∀ cg : Nat,
    (∀ env Γ body b env' b', EnvOK env Γ → NoEmptyB b.summaries → b.funcs = fs →
      typedStmts fs Rt lp tr Γ body = true → checkBody cg env body b = .ok (env', b') →
      EnvOK env' Γ ∧ Stable env env' ∧ ∀ y, (env'.slot.lookup y).isSome ↔ (env.slot.lookup y).isSome) ∧
    (∀ env Γ body b env' b', EnvOK env Γ → NoEmptyB b.summaries → b.funcs = fs →
      typedStmts fs Rt lp tr Γ body = true → checkStmts cg env body b = .ok (env', b') →
      ∃ Γ', EnvOK env' Γ' ∧ Stable env env') ∧
    (∀ env Γ st Γ' b env' b', EnvOK env Γ → NoEmptyB b.summaries → b.funcs = fs →
      typedStmt fs Rt lp tr Γ st = some Γ' → checkStmt cg env st b = .ok (env', b') →
      EnvOK env' Γ' ∧ Stable env env')
  | 0 => ⟨fun _ _ _ _ _ _ _ _ _ _ h => (checkBody_zero h).elim,
          fun _ _ _ _ _ _ _ _ _ _ h => (checkStmts_zero h).elim,
          fun _ _ _ _ _ _ _ _ _ _ _ h => (checkStmt_zero h).elim⟩
  | cg + 1 => by
    obtain ⟨IB, IS, IT⟩ := env_checks fs Rt lp tr cg
    refine ⟨?_, ?_, ?_⟩
    · intro env Γ body b env' b' hE hS hf ht h
      obtain ⟨after, h1, e⟩ := checkBody_ok h
      subst e
      obtain ⟨Γ'', hA, hs⟩ := IS env Γ body b after b' hE hS hf ht h1
      exact envOK_dropNew hE hA hs
    · intro env Γ body b env' b' hE hS hf ht h
      cases body with
      | nil => obtain ⟨e, _⟩ := checkStmts_nil h; subst e; exact ⟨Γ, hE, Stable.refl _⟩
      | cons st rest =>
        obtain ⟨e1, b1, h1, h2⟩ := checkStmts_cons h
        simp only [typedStmts] at ht
        cases hst : typedStmt fs Rt lp tr Γ st with
        | none => rw [hst] at ht; cases ht
        | some Γ1 =>
          rw [hst] at ht
          obtain ⟨hE1, hs1⟩ := IT env Γ st Γ1 (recd env.region b) e1 b1 hE hS hf hst h1
          have hg := (g_checks cg).2.2.1 env st _ e1 b1 h1
          obtain ⟨Γ', hE', hs'⟩ := IS e1 Γ1 rest b1 env' b' hE1 (by rw [hg.2.1]; exact hS)
            (by rw [hg.1]; exact hf) ht h2
          exact ⟨Γ', hE', hs1.trans hs'⟩
    · intro env Γ st Γ' b env' b' hE hS hf ht h
      cases st with
      | define sid x t e =>
        obtain ⟨hx, hte, hΓ⟩ := typedStmt_define ht
        subst hΓ
        obtain ⟨r, hr, e'⟩ := checkStmt_define h
        subst e'
        exact envOK_define hE hx (regionE_some hE hS hf hte hr)
      | set sid x e =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht
        · split at ht
          · split at ht
            · cases ht
              obtain ⟨r, _, e', _⟩ := checkStmt_set h
              subst e'; exact envOK_set hE
            · cases ht
          · cases ht
      | ins sid x e =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht; obtain ⟨e', _⟩ := checkStmt_ins h; subst e'; exact ⟨hE, Stable.refl _⟩
          · cases ht
        · cases ht
      | seti sid x e =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht; obtain ⟨e', _⟩ := checkStmt_seti h; subst e'; exact ⟨hE, Stable.refl _⟩
          · cases ht
        · cases ht
      | insitem sid x e =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht; obtain ⟨_, _, _, _, e'⟩ := checkStmt_insitem h; subst e'; exact ⟨hE, Stable.refl _⟩
        · cases ht
      | rabbit sid body =>
        simp only [typedStmt] at ht
        split at ht
        · rename_i htb
          cases ht
          obtain ⟨inner, h1, e'⟩ := checkStmt_rabbit h
          subst e'
          obtain ⟨hI, hs, hn⟩ := IB _ Γ body b inner b' (envOK_deeper hE) hS hf htb h1
          exact envOK_rabbitExit hE hI hs hn
        · cases ht
      | ite sid yes no =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht
          obtain ⟨l, r, b1, h1, h2, e'⟩ := checkStmt_ite h
          subst e'
          exact envOK_join l r hE
        · cases ht
      | ret sid e =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht; obtain ⟨_, _, _, e', _⟩ := checkStmt_ret h; subst e'; exact ⟨hE, Stable.refl _⟩
          · cases ht
        · cases ht
      | use sid x =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht; obtain ⟨e', _⟩ := checkStmt_use h; subst e'; exact ⟨hE, Stable.refl _⟩
        · cases ht
      | calls sid f args =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht; obtain ⟨_, _, _, _, e'⟩ := checkStmt_calls h; subst e'; exact ⟨hE, Stable.refl _⟩
          · cases ht
        · cases ht
      | callsoff sid f args =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht; obtain ⟨_, _, _, _, e'⟩ := checkStmt_callsoff h; subst e'; exact ⟨hE, Stable.refl _⟩
          · cases ht
        · cases ht
      | put sid x k e =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht; obtain ⟨e', _⟩ := checkStmt_put h; subst e'; exact ⟨hE, Stable.refl _⟩
          · cases ht
        · cases ht
      | putt sid x key e =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht; obtain ⟨_, _, _, _, _, _, _, _, e'⟩ := checkStmt_putt h; subst e'; exact ⟨hE, Stable.refl _⟩
        · cases ht
      | remk sid x k =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht; obtain ⟨e', _⟩ := checkStmt_remk h; subst e'; exact ⟨hE, Stable.refl _⟩
        · cases ht
      | remt sid x key =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht; obtain ⟨_, _, e'⟩ := checkStmt_remt h; subst e'; exact ⟨hE, Stable.refl _⟩
        · cases ht
      | task sid body x t =>
        obtain ⟨hx, _, _, _, _, hΓ⟩ := typedStmt_task ht
        subst hΓ
        obtain ⟨_, e'⟩ := checkStmt_task h
        subst e'
        exact envOK_define hE hx rfl
      | insx sid x e =>
        obtain ⟨_, _, hΓ⟩ := typedStmt_insx ht
        subst hΓ; obtain ⟨_, e'⟩ := checkStmt_insx h; subst e'; exact ⟨hE, Stable.refl _⟩
      | setix sid x e =>
        obtain ⟨_, _, hΓ⟩ := typedStmt_setix ht
        subst hΓ; obtain ⟨_, e'⟩ := checkStmt_setix h; subst e'; exact ⟨hE, Stable.refl _⟩
      | setx sid x e =>
        obtain ⟨_, _, hΓ⟩ := typedStmt_setx ht
        subst hΓ
        obtain ⟨_, _, _, _, _, _, _, hc⟩ := setText_ok (checkStmt_setx h)
        rcases hc with ⟨_, e', _⟩ | ⟨_, e', _⟩ <;> subst e' <;> exact envOK_set hE
      | failoff sid =>
        simp only [typedStmt] at ht
        cases ht; obtain ⟨_, _, _, e'⟩ := checkStmt_failoff h; subst e'; exact ⟨hE, Stable.refl _⟩
      | setf sid x e =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht
            obtain ⟨r, _, _, e', _⟩ := checkStmt_setf h
            subst e'; exact envOK_set hE
          · cases ht
        · cases ht
      | setin sid x e =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht
          obtain ⟨r, _, _, e', _⟩ := checkStmt_setin h
          subst e'; exact envOK_set hE
        · cases ht
      | insf sid x e =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht; obtain ⟨e', _⟩ := checkStmt_insf h; subst e'; exact ⟨hE, Stable.refl _⟩
          · cases ht
        · cases ht
      | putf sid x k e =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht; obtain ⟨e', _⟩ := checkStmt_putf h; subst e'; exact ⟨hE, Stable.refl _⟩
        · cases ht
      | callm sid f args =>
        simp only [typedStmt] at ht
        split at ht
        · split at ht
          · cases ht
            obtain ⟨b0, h0, _⟩ := checkStmt_callm h
            obtain ⟨fn, sm, _, _, bh, b1, _, h1, _⟩ := callMB_ok h0
            cases hs : sm.setone with
            | false =>
              rw [hs] at h1; simp only [Bool.false_eq_true, ↓reduceIte] at h1
              rw [pure_run] at h1; cases h1; exact ⟨hE, Stable.refl _⟩
            | true =>
              rw [hs] at h1; simp only [↓reduceIte] at h1
              obtain ⟨recv, _, _, e', _⟩ := setOne_ok h1
              subst e'
              exact envOK_set (r := some (.M env.d)) hE
          · cases ht
        · cases ht
      | stop sid | skip sid | fail sid =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht
          obtain ⟨_, b1, _, h2⟩ := bind_ok h
          rw [pure_run] at h2; cases h2; exact ⟨hE, Stable.refl _⟩
        · cases ht
      | loop sid body =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht
          obtain ⟨_, hd, _, _, ctx, _, hk, _, _, _, _, _, _, _, _, _, e'⟩ := loopIter_ok _ _ _ _ _ _ _ _ _ (checkStmt_loop h)
          subst e'; exact envOK_region hE (hk.trans (keys_foldl _ _))
        · cases ht
      | each sid row key whole x body =>
        obtain ⟨t, tx, hx, hv, hl⟩ := checkStmt_each h
        obtain ⟨hΓ, _⟩ := typedStmt_each (by rw [hE.1 x]; exact hx) hv ht
        subst hΓ
        obtain ⟨_, hd, _, _, ctx, _, hk, _, _, _, _, _, _, _, _, _, e'⟩ := loopIter_ok _ _ _ _ _ _ _ _ _ hl
        subst e'; exact envOK_region hE (hk.trans (keys_foldl _ _))
      | raise sid =>
        simp only [typedStmt] at ht
        cases ht; obtain ⟨e', _⟩ := checkStmt_raise h; subst e'; exact ⟨hE, Stable.refl _⟩
      | tryx sid m body handler sup =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht
          obtain ⟨be, he, _, _, _, _, _, _, _, _, _, e'⟩ := checkStmt_tryx h
          subst e'
          cases sup
          · exact envOK_region hE (keys_tryBody _ _)
          · exact envOK_region hE (keys_tryEnd _ _ _)
        · cases ht
      | tryf sid body handler =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht
          obtain ⟨be, he, _, _, _, _, _, _, _, _, _, e'⟩ := checkStmt_tryf h
          subst e'; exact envOK_region hE (keys_tryEnd _ _ _)
        · cases ht
      | deflam sid x caps body =>
        obtain ⟨hx, _, _, hΓ⟩ := typedStmt_deflam ht
        subst hΓ
        obtain ⟨T, _, _, _, e'⟩ := checkStmt_deflam h
        subst e'
        exact envOK_define hE hx rfl
      | retlam sid caps body =>
        obtain ⟨_, _, _, hΓ⟩ := typedStmt_retlam ht
        subst hΓ
        obtain ⟨_, _, _, _, _, _, e', _⟩ := checkStmt_retlam h
        subst e'; exact ⟨hE, Stable.refl _⟩
      | callf sid f x =>
        obtain ⟨_, _, hΓ⟩ := typedStmt_callf ht
        subst hΓ; obtain ⟨_, e'⟩ := checkStmt_callf h; subst e'; exact ⟨hE, Stable.refl _⟩
      | usef sid f =>
        obtain ⟨_, hΓ⟩ := typedStmt_usef ht
        subst hΓ; obtain ⟨_, e'⟩ := checkStmt_usef h; subst e'; exact ⟨hE, Stable.refl _⟩
      | useg sid f =>
        obtain ⟨_, hΓ⟩ := typedStmt_useg ht
        subst hΓ; obtain ⟨_, e'⟩ := checkStmt_useg h; subst e'; exact ⟨hE, Stable.refl _⟩
      | usefs sid x =>
        obtain ⟨_, hΓ⟩ := typedStmt_usefs ht
        subst hΓ; obtain ⟨e', _⟩ := checkStmt_usefs h; subst e'; exact ⟨hE, Stable.refl _⟩

end Cufet
