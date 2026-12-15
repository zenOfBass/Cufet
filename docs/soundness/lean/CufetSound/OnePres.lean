import CufetSound.EnvPres
/-
A method's receiver, as the checker sees it: `one` is a box of slot 0 throughout the method's body,
and while the method has not set its receiver (B16), its region stays `param(0)`. So when the
summary says it never sets it, what the method leaves in `one` leads only where its caller's box
did.
-/
namespace Cufet

def OneOK (meth O : Bool) (env : Env) : Prop :=
  meth = true → env.types.lookup "one" = some .B ∧ env.slot.lookup "one" = some 0 ∧
    (O = false → env.region.lookup "one" = some (.A 0))

theorem markOne_one {b b' : BSt} (h : markOne "one" b = .ok ((), b')) (hm : b.method = true) :
    b'.setone = true := by
  rcases markOne_ok h with e | ⟨_, _, e⟩
  · unfold markOne at h
    obtain ⟨s, b1, h1, h2⟩ := bind_ok h
    rw [get_run] at h1; cases h1
    simp only [hm, Bool.and_true, beq_self_eq_true, ↓reduceIte] at h2
    have e2 : (modify fun s : BSt => { s with setone := true } : CM Unit) b = .ok ((), { b with setone := true }) := rfl
    rw [e2] at h2; cases h2; rfl
  · subst e; rfl

theorem checkRecv_one {env : Env} {b b' : BSt} (h : checkRecv env "one" b = .ok ((), b'))
    (hm : b.method = true) (hs : env.slot.lookup "one" = some 0) : b'.setone = true := by
  rcases checkRecv_ok h with ⟨_, _, _, e⟩ | ⟨hs', _⟩
  · subst e; rfl
  · rw [hs] at hs'
    have hd : env.d = 0 := (Option.some.inj hs').symm
    unfold checkRecv at h
    obtain ⟨s, b1, h1, h2⟩ := bind_ok h
    rw [get_run] at h1; cases h1
    simp only [hm, hd, beq_self_eq_true, Bool.and_self, ↓reduceIte] at h2
    have e2 : (modify fun s : BSt => { s with setone := true } : CM Unit) b = .ok ((), { b with setone := true }) := rfl
    rw [e2] at h2; cases h2; rfl

theorem oneOK_same {meth O : Bool} {env env' : Env}
    (ht : env'.types.lookup "one" = env.types.lookup "one") (hs : env'.slot.lookup "one" = env.slot.lookup "one")
    (hr : env'.region.lookup "one" = env.region.lookup "one") (h : OneOK meth O env) : OneOK meth O env' := by
  intro hm
  obtain ⟨a, b, c⟩ := h hm
  exact ⟨by rw [ht]; exact a, by rw [hs]; exact b, fun hO => by rw [hr]; exact c hO⟩

/-- A name other than `one` given a region: `one` is as it was. -/
theorem oneOK_setEnv {meth O : Bool} {env : Env} {x : String} {r : Option Reg} (hx : x ≠ "one")
    (h : OneOK meth O env) : OneOK meth O (setEnv env x r) := by
  have hne : "one" ≠ x := fun e => hx e.symm
  apply oneOK_same _ _ _ h
  · cases r <;> rfl
  · cases r <;> rfl
  · exact region_setEnv env x "one" r hne

/-- `one` set, once the method has set its receiver: only its type and slot matter any more. -/
theorem oneOK_setone {meth O : Bool} {env : Env} {x : String} {r : Option Reg} (hO : O = true)
    (h : OneOK meth O env) : OneOK meth O (setEnv env x r) := by
  intro hm
  obtain ⟨a, b, _⟩ := h hm
  refine ⟨by cases r <;> exact a, by cases r <;> exact b, fun h' => by rw [hO] at h'; cases h'⟩

theorem one_checks (fs : List Func) (Rt : Option Ty) (O : Bool) : ∀ cg : Nat,
    (∀ env Γ body b env' b', OneOK b.method O env → EnvOK env Γ → NoEmptyB b.summaries → b.funcs = fs →
      typedStmts fs Rt Γ body = true → (b'.setone = true → O = true) →
      checkBody cg env body b = .ok (env', b') → OneOK b.method O env') ∧
    (∀ env Γ body b env' b', OneOK b.method O env → EnvOK env Γ → NoEmptyB b.summaries → b.funcs = fs →
      typedStmts fs Rt Γ body = true → (b'.setone = true → O = true) →
      checkStmts cg env body b = .ok (env', b') → OneOK b.method O env') ∧
    (∀ env Γ st Γ' b env' b', OneOK b.method O env → EnvOK env Γ → NoEmptyB b.summaries → b.funcs = fs →
      typedStmt fs Rt Γ st = some Γ' → (b'.setone = true → O = true) →
      checkStmt cg env st b = .ok (env', b') → OneOK b.method O env')
  | 0 => ⟨fun _ _ _ _ _ _ _ _ _ _ _ _ h => (checkBody_zero h).elim,
          fun _ _ _ _ _ _ _ _ _ _ _ _ h => (checkStmts_zero h).elim,
          fun _ _ _ _ _ _ _ _ _ _ _ _ _ h => (checkStmt_zero h).elim⟩
  | cg + 1 => by
    obtain ⟨IB, IS, IT⟩ := one_checks fs Rt O cg
    refine ⟨?_, ?_, ?_⟩
    · intro env Γ body b env' b' hO hE hS hf ht hset h
      obtain ⟨after, h1, e⟩ := checkBody_ok h
      subst e
      have ha := IS env Γ body b after b' hO hE hS hf ht hset h1
      intro hm
      obtain ⟨a, b2, c⟩ := hO hm
      obtain ⟨a', b2', c'⟩ := ha hm
      have hk : (env.slot.lookup "one").isSome := by rw [b2]; rfl
      refine ⟨?_, ?_, fun hO' => ?_⟩
      · simp only [dropNew, lookup_keep, hk, ↓reduceIte]; exact a'
      · simp only [dropNew, lookup_keep, hk, ↓reduceIte]; exact b2'
      · simp only [dropNew, lookup_keep, hk, ↓reduceIte]; exact c' hO'
    · intro env Γ body b env' b' hO hE hS hf ht hset h
      cases body with
      | nil => obtain ⟨e, _⟩ := checkStmts_nil h; subst e; exact hO
      | cons st rest =>
        obtain ⟨e1, b1, h1, h2⟩ := checkStmts_cons h
        simp only [typedStmts] at ht
        cases hst : typedStmt fs Rt Γ st with
        | none => rw [hst] at ht; cases ht
        | some Γ1 =>
          rw [hst] at ht
          have hg := (g_checks cg).2.2 env st b e1 b1 h1
          have hg2 := (g_checks cg).2.1 e1 rest b1 env' b' h2
          have hO1 := IT env Γ st Γ1 b e1 b1 hO hE hS hf hst (fun h => hset (hg2.2.2.2.2.2.2 h)) h1
          have hE1 := ((env_checks fs Rt cg).2.2 env Γ st Γ1 b e1 b1 hE hS hf hst h1).1
          rw [← hg.2.2.2.2.2.1] at hO1
          have := IS e1 Γ1 rest b1 env' b' hO1 hE1 (by rw [hg.2.1]; exact hS) (by rw [hg.1]; exact hf) ht hset h2
          rw [hg.2.2.2.2.2.1] at this
          exact this
    · intro env Γ st Γ' b env' b' hO hE hS hf ht hset h
      cases st with
      | define sid x t e =>
        obtain ⟨hx, _, _⟩ := typedStmt_define ht
        obtain ⟨r, _, e'⟩ := checkStmt_define h
        subst e'
        have hxt : env.types.lookup x = none := by rw [← hE.1 x]; exact hx
        intro hm
        obtain ⟨a, b2, c⟩ := hO hm
        have hne : "one" ≠ x := by intro e; rw [← e, a] at hxt; cases hxt
        refine ⟨?_, ?_, fun hO' => ?_⟩
        · have : (defEnv env x t r).types = put env.types x t := by cases r <;> rfl
          rw [this, lookup_put]; simp only [hne, ↓reduceIte]; exact a
        · have : (defEnv env x t r).slot = put env.slot x env.d := by cases r <;> rfl
          rw [this, lookup_put]; simp only [hne, ↓reduceIte]; exact b2
        · rw [region_defEnv env x "one" t r hne]; exact c hO'
      | set sid x e =>
        simp only [typedStmt] at ht
        split at ht
        · cases ht
        · rename_i hx
          obtain ⟨r, _, e', _⟩ := checkStmt_set h
          subst e'
          exact oneOK_setEnv (by intro e; apply hx; simp [e]) hO
      | setf sid x e =>
        obtain ⟨r, b1, hr, e', _, hmk⟩ := checkStmt_setf h
        subst e'
        by_cases hx : x = "one"
        · subst hx
          by_cases hm : b.method = true
          · have g1 := g_regionE env e b r b1 hr
            have := markOne_one hmk (by rw [g1.2.2.2.2.2.1]; exact hm)
            exact oneOK_setone (hset this) hO
          · intro hm'; exact absurd hm' hm
        · exact oneOK_setEnv hx hO
      | setin sid x e =>
        obtain ⟨r, b1, hr, e', _, hmk⟩ := checkStmt_setin h
        subst e'
        by_cases hx : x = "one"
        · subst hx
          by_cases hm : b.method = true
          · have g1 := g_regionE env e b r b1 hr
            have := markOne_one hmk (by rw [g1.2.2.2.2.2.1]; exact hm)
            exact oneOK_setone (hset this) hO
          · intro hm'; exact absurd hm' hm
        · exact oneOK_setEnv hx hO
      | callm sid f args =>
        obtain ⟨fn, sm, _, _, b1, h1, h2⟩ := callMB_ok (checkStmt_callm h)
        have g2 := g_checkMut env' args _ b1 () b' h2
        cases hs : sm.setone with
        | false =>
          rw [hs] at h1; simp only [Bool.false_eq_true, ↓reduceIte] at h1
          rw [pure_run] at h1; cases h1; exact hO
        | true =>
          rw [hs] at h1; simp only [↓reduceIte] at h1
          obtain ⟨recv, _, _, e', hcr⟩ := setOne_ok h1
          subst e'
          by_cases hx : recv = "one"
          · subst hx
            by_cases hm : b.method = true
            · have := checkRecv_one hcr hm (hO hm).2.1
              exact oneOK_setone (r := some (.M env.d)) (hset (g2.2.2.2.2.2.2 this)) hO
            · intro hm'; exact absurd hm' hm
          · exact oneOK_setEnv (r := some (.M env.d)) hx hO
      | rabbit sid body =>
        have htb : typedStmts fs Rt Γ body = true := by
          simp only [typedStmt] at ht; split at ht
          · assumption
          · cases ht
        obtain ⟨inner, h1, e'⟩ := checkStmt_rabbit h
        subst e'
        have := IB { env with d := env.d + 1 } Γ body b inner b' hO (envOK_deeper hE) hS hf htb hset h1
        exact this
      | ite sid yes no =>
        have hty : typedStmts fs Rt Γ yes = true ∧ typedStmts fs Rt Γ no = true := by
          simp only [typedStmt] at ht; split at ht
          · rename_i hc; simpa using hc
          · cases ht
        obtain ⟨l, r, b1, h1, h2, e'⟩ := checkStmt_ite h
        subst e'
        have g1 := (g_checks cg).1 env yes b l b1 h1
        have g2 := (g_checks cg).1 env no b1 r b' h2
        have hl := IB env Γ yes b l b1 hO hE hS hf hty.1 (fun h => hset (g2.2.2.2.2.2.2 h)) h1
        have hO1 : OneOK b1.method O env := by rw [g1.2.2.2.2.2.1]; exact hO
        have hr := IB env Γ no b1 r b' hO1 hE (by rw [g1.2.1]; exact hS) (by rw [g1.1]; exact hf) hty.2 hset h2
        rw [g1.2.2.2.2.2.1] at hr
        intro hm
        obtain ⟨a, b2, c⟩ := hO hm
        refine ⟨a, b2, fun hO' => ?_⟩
        simp only [joinEnvs]
        rw [lookup_map_pair env.region (fun x v => (join (l.region.lookup x) (r.region.lookup x)).getD v) "one",
          c hO', (hl hm).2.2 hO', (hr hm).2.2 hO']
        simp [join, joinR]
      | ins sid x e => obtain ⟨e', _⟩ := checkStmt_ins h; subst e'; exact hO
      | seti sid x e => obtain ⟨e', _⟩ := checkStmt_seti h; subst e'; exact hO
      | insf sid x e => obtain ⟨e', _⟩ := checkStmt_insf h; subst e'; exact hO
      | insitem sid x e => obtain ⟨_, _, _, _, e'⟩ := checkStmt_insitem h; subst e'; exact hO
      | ret sid e => obtain ⟨_, _, _, e', _⟩ := checkStmt_ret h; subst e'; exact hO
      | use sid x => obtain ⟨e', _⟩ := checkStmt_use h; subst e'; exact hO
      | calls sid f args => obtain ⟨_, _, e'⟩ := checkStmt_calls h; subst e'; exact hO

end Cufet
