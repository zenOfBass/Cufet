import CufetStage.CheckerEnv
/-
Reading a successful check back: what `checkBody`, `checkStmts` and `checkStmt` must have done.
-/
namespace Cufet

theorem checkBody_zero {env : Env} {body : List Stmt} {b : BSt} {r : Env × BSt}
    (h : checkBody 0 env body b = .ok r) : False := by
  unfold checkBody at h; exact reject_ok h

theorem checkStmts_zero {env : Env} {body : List Stmt} {b : BSt} {r : Env × BSt}
    (h : checkStmts 0 env body b = .ok r) : False := by
  unfold checkStmts at h; exact reject_ok h

theorem checkStmt_zero {env : Env} {st : Stmt} {b : BSt} {r : Env × BSt}
    (h : checkStmt 0 env st b = .ok r) : False := by
  unfold checkStmt at h; exact reject_ok h

theorem checkBody_ok {g : Nat} {env env' : Env} {body : List Stmt} {b b' : BSt}
    (h : checkBody (g + 1) env body b = .ok (env', b')) :
    ∃ after, checkStmts g env body b = .ok (after, b') ∧ env' = dropNew env after := by
  unfold checkBody at h
  obtain ⟨after, b1, h1, h2⟩ := bind_ok h
  rw [pure_run] at h2; cases h2
  exact ⟨after, h1, rfl⟩

/-- The checker's state once the regions `r` are recorded as a point that may raise. -/
def recd (r : List (String × Reg)) (b : BSt) : BSt :=
  { b with xtries := match b.xtries with
    | pts :: rest => (pts ++ [r]) :: rest
    | [] => [] }

theorem recordRaise_run (r : List (String × Reg)) (b : BSt) : recordRaise r b = .ok ((), recd r b) := rfl

theorem checkStmts_nil {g : Nat} {env env' : Env} {b b' : BSt}
    (h : checkStmts (g + 1) env [] b = .ok (env', b')) : env' = env ∧ b' = recd env.region b := by
  unfold checkStmts at h
  obtain ⟨_, b1, h1, h⟩ := bind_ok h
  rw [recordRaise_run] at h1; cases h1
  rw [pure_run] at h; cases h; exact ⟨rfl, rfl⟩

theorem checkStmts_cons {g : Nat} {env env' : Env} {st : Stmt} {rest : List Stmt} {b b' : BSt}
    (h : checkStmts (g + 1) env (st :: rest) b = .ok (env', b')) :
    ∃ e1 b1, checkStmt g env st (recd env.region b) = .ok (e1, b1) ∧ checkStmts g e1 rest b1 = .ok (env', b') := by
  unfold checkStmts at h
  obtain ⟨_, b0, h0, h⟩ := bind_ok h
  rw [recordRaise_run] at h0; cases h0
  obtain ⟨e1, b1, h1, h2⟩ := bind_ok h
  exact ⟨e1, b1, h1, h2⟩

theorem checkStmt_define {g : Nat} {env env' : Env} {sid : Nat} {x : String} {t : Ty} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.define sid x t e) b = .ok (env', b')) :
    ∃ r, regionE env e b = .ok (r, b') ∧ env' = defEnv env x t r := by
  simp only [checkStmt] at h
  obtain ⟨r, b1, h1, h2⟩ := bind_ok h
  rw [pure_run] at h2; cases h2
  refine ⟨r, h1, ?_⟩
  cases r <;> rfl

theorem checkStmt_set {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.set sid x e) b = .ok (env', b')) :
    ∃ r, regionE env e b = .ok (r, b') ∧ env' = setEnv env x r ∧
      ∀ r', r = some r' → ∃ sl, env.slot.lookup x = some sl ∧ r'.ub ≤ sl := by
  simp only [checkStmt] at h
  obtain ⟨r, b1, h1, h2⟩ := bind_ok h
  cases r with
  | none =>
    dsimp only at h2; rw [pure_run] at h2; cases h2
    exact ⟨none, h1, rfl, fun _ h => by cases h⟩
  | some r =>
    dsimp only at h2
    cases hs : env.slot.lookup x with
    | none => rw [hs] at h2; exact (reject_ok h2).elim
    | some sl =>
      rw [hs] at h2; dsimp only at h2
      by_cases hub : r.ub > sl
      · simp only [hub, ↓reduceIte] at h2; exact (reject_ok h2).elim
      · simp only [hub, ↓reduceIte] at h2
        rw [pure_run] at h2; cases h2
        exact ⟨some r, h1, rfl, fun r' e => by cases e; exact ⟨sl, rfl, by omega⟩⟩

theorem checkStmt_store {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : (match env.region.lookup x with
      | some t => do storeInto env sid (some t) e; pure env
      | none => pure env : CM Env) b = .ok (env', b')) :
    env' = env ∧ (match env.region.lookup x with
      | some t => storeInto env sid (some t) e b = .ok ((), b')
      | none => b' = b) := by
  cases hr : env.region.lookup x with
  | none => rw [hr] at h; dsimp only at h; rw [pure_run] at h; cases h; exact ⟨rfl, rfl⟩
  | some t =>
    rw [hr] at h; dsimp only at h
    obtain ⟨u, b1, h1, h2⟩ := bind_ok h
    rw [pure_run] at h2; cases h2
    exact ⟨rfl, h1⟩

theorem checkStmt_ins {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.ins sid x e) b = .ok (env', b')) :
    env' = env ∧ (match env.region.lookup x with
      | some t => storeInto env sid (some t) e b = .ok ((), b')
      | none => b' = b) :=
  checkStmt_store h

theorem checkStmt_seti {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.seti sid x e) b = .ok (env', b')) :
    env' = env ∧ (match env.region.lookup x with
      | some t => storeInto env sid (some t) e b = .ok ((), b')
      | none => b' = b) :=
  checkStmt_store h

theorem checkStmt_put {g : Nat} {env env' : Env} {sid : Nat} {x : String} {k : Nat} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.put sid x k e) b = .ok (env', b')) :
    env' = env ∧ (match env.region.lookup x with
      | some t => storeInto env sid (some t) e b = .ok ((), b')
      | none => b' = b) :=
  checkStmt_store h

theorem checkStmt_task {g : Nat} {env env' : Env} {sid : Nat} {body : List Stmt} {x : String} {t : Ty} {b b' : BSt}
    (h : checkStmt (g + 1) env (.task sid body x t) b = .ok (env', b')) :
    checkTask g env body b = .ok ((), b') ∧ env' = defEnv env x t (some (.E env.d)) := by
  obtain ⟨_, b1, h1, h2⟩ := bind_ok h
  cases h2; exact ⟨h1, rfl⟩

theorem setAnn_fixed {sid : Nat} {ov : Option Nat} {b b' : BSt} {A : Ann} (hf : b.fixed = some A)
    (h : setAnn sid ov b = .ok ((), b')) : A.ov.lookup sid = some ov := by
  unfold setAnn at h
  obtain ⟨s, b1, h1, h2⟩ := bind_ok h
  rw [get_run] at h1; cases h1
  rw [hf] at h2
  dsimp only at h2
  cases hb : (A.ov.lookup sid == some ov) with
  | true => exact beq_iff_eq.mp hb
  | false =>
    rw [hb] at h2
    simp only [Bool.false_eq_true, ↓reduceIte] at h2
    exact (reject_ok h2).elim

theorem setCopy_fixed {sid : Nat} {to : Option Dest} {b b' : BSt} {A : Ann} (hf : b.fixed = some A)
    (h : setCopy sid to b = .ok ((), b')) : A.cp.lookup sid = some to := by
  unfold setCopy at h
  obtain ⟨s, b1, h1, h2⟩ := bind_ok h
  rw [get_run] at h1; cases h1
  rw [hf] at h2
  dsimp only at h2
  split at h2
  · rename_i hb; exact beq_iff_eq.mp hb
  · cases h2

/-- B35, as it held. -/
theorem storeText_ok {env : Env} {sid : Nat} {t : Option Reg} {e : Expr} {b b' : BSt} {u : Unit}
    (h : storeText env sid t e b = .ok (u, b')) :
    ∃ r b1, regionE env e b = .ok (some r, b1) ∧ Grows b1 b' ∧ Top b1 b' ∧
      ((∃ k, t = some (.E k) ∧ ∀ A, b.fixed = some A → A.ov.lookup sid = some (some k) ∧
          A.cp.lookup sid = some (if r.ub > k then some (.depth k) else none)) ∨
       (b.home = true ∧ t.isSome ∧ ∀ A, b.fixed = some A → A.cp.lookup sid = some (some .home))) := by
  unfold storeText at h
  obtain ⟨r, b1, h1, h⟩ := bind_ok h
  have g1 := g_regionE env e b r b1 h1
  have far : ∀ r, regionE env e b = .ok (some r, b1) → t.isSome → (do
      if (← get).home then (do setAnn sid (some 0); setCopy sid (some .home)) else reject : CM Unit) b1 = .ok (u, b') →
      ∃ r b1, regionE env e b = .ok (some r, b1) ∧ Grows b1 b' ∧ Top b1 b' ∧
      ((∃ k, t = some (.E k) ∧ ∀ A, b.fixed = some A → A.ov.lookup sid = some (some k) ∧
          A.cp.lookup sid = some (if r.ub > k then some (.depth k) else none)) ∨
       (b.home = true ∧ t.isSome ∧ ∀ A, b.fixed = some A → A.cp.lookup sid = some (some .home))) := by
    intro r h1 ht h
    obtain ⟨s, b0, h0, h⟩ := bind_ok h
    rw [get_run] at h0; cases h0
    split at h
    · rename_i hh
      obtain ⟨_, b2, h2, h3⟩ := bind_ok h
      have g2 := g_setAnn _ _ _ _ _ h2
      refine ⟨r, b1, h1, g2.trans (g_setCopy _ _ _ _ _ h3), (q_setAnn _ _ _ _ _ h2).top.trans (q_setCopy _ _ _ _ _ h3).top,
        Or.inr ⟨by rw [← g1.2.2.2.2.2.2.2.1]; exact hh, ht, fun A hA => setCopy_fixed (by rw [(g1.trans g2).2.2.1]; exact hA) h3⟩⟩
    · cases h
  cases r with
  | none => cases h
  | some r =>
    cases t with
    | none => cases h
    | some tr =>
      cases tr with
      | E k =>
        obtain ⟨_, b2, h2, h3⟩ := bind_ok h
        have g2 := g_setAnn _ _ _ _ _ h2
        exact ⟨r, b1, h1, g2.trans (g_setCopy _ _ _ _ _ h3), (q_setAnn _ _ _ _ _ h2).top.trans (q_setCopy _ _ _ _ _ h3).top,
          Or.inl ⟨k, rfl, fun A hA => ⟨setAnn_fixed (by rw [g1.2.2.1]; exact hA) h2,
            setCopy_fixed (by rw [(g1.trans g2).2.2.1]; exact hA) h3⟩⟩⟩
      | M _ => exact far r h1 rfl h
      | A _ => exact far r h1 rfl h
      | B _ => exact far r h1 rfl h
      | F _ _ _ _ => exact far r h1 rfl h

/-- B36, as it held. -/
theorem setText_ok {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : setText env sid x e b = .ok (env', b')) :
    ∃ r b1 sl, regionE env e b = .ok (some r, b1) ∧ Grows b1 b' ∧ Top b1 b' ∧ env.slot.lookup x = some sl ∧
      ((sl < r.ub ∧ env' = setEnv env x (some (.E sl)) ∧ ∀ A, b.fixed = some A → A.cp.lookup sid = some (some (.depth sl))) ∨
       (r.ub ≤ sl ∧ env' = setEnv env x (some r) ∧ ∀ A, b.fixed = some A → A.cp.lookup sid = some none)) := by
  unfold setText at h
  obtain ⟨r, b1, h1, h⟩ := bind_ok h
  have g1 := g_regionE env e b r b1 h1
  cases r with
  | none => cases h
  | some r =>
    cases hs : env.slot.lookup x with
    | none => rw [hs] at h; cases h
    | some sl =>
      rw [hs] at h
      by_cases hub : r.ub > sl
      · simp only [hub, ↓reduceIte] at h
        obtain ⟨_, b2, h2, h⟩ := bind_ok h
        obtain ⟨_, b3, h3, h⟩ := bind_ok h
        cases h
        have g2 := g_setAnn _ _ _ _ _ h2
        exact ⟨r, b1, sl, h1, g2.trans (g_setCopy _ _ _ _ _ h3), (q_setAnn _ _ _ _ _ h2).top.trans (q_setCopy _ _ _ _ _ h3).top, rfl,
          Or.inl ⟨hub, rfl, fun A hA => setCopy_fixed (by rw [(g1.trans g2).2.2.1]; exact hA) h3⟩⟩
      · simp only [hub, ↓reduceIte] at h
        obtain ⟨_, b3, h3, h⟩ := bind_ok h
        cases h
        exact ⟨r, b1, sl, h1, g_setCopy _ _ _ _ _ h3, (q_setCopy _ _ _ _ _ h3).top, rfl,
          Or.inr ⟨by omega, rfl, fun A hA => setCopy_fixed (by rw [g1.2.2.1]; exact hA) h3⟩⟩

/-- B41, as it held. -/
theorem checkStmt_putt {g : Nat} {env env' : Env} {sid : Nat} {x : String} {key e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.putt sid x key e) b = .ok (env', b')) :
    ∃ kr b1 t b2, regionE env key b = .ok (kr, b1) ∧ env.region.lookup x = some t ∧
      storeInto env sid (some t) e b1 = .ok ((), b2) ∧
      setCopy sid (match t with
        | .E k => if (kr.map Reg.ub).getD 0 > k then some (.depth k) else none
        | _ => some .home) b2 = .ok ((), b') ∧ env' = env := by
  obtain ⟨kr, b1, h1, h⟩ := bind_ok h
  cases ht : env.region.lookup x with
  | none => rw [ht] at h; cases h
  | some t =>
    rw [ht] at h
    obtain ⟨_, b2, h2, h⟩ := bind_ok h
    obtain ⟨_, b3, h3, h⟩ := bind_ok h
    cases h
    exact ⟨kr, b1, t, b2, h1, rfl, h2, h3, rfl⟩

theorem checkStmt_remk {g : Nat} {env env' : Env} {sid : Nat} {x : String} {k : Nat} {b b' : BSt}
    (h : checkStmt (g + 1) env (.remk sid x k) b = .ok (env', b')) : env' = env ∧ b' = b := by
  simp only [checkStmt] at h
  rw [pure_run] at h; cases h; exact ⟨rfl, rfl⟩

theorem checkStmt_remt {g : Nat} {env env' : Env} {sid : Nat} {x : String} {key : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.remt sid x key) b = .ok (env', b')) :
    ∃ kr, regionE env key b = .ok (kr, b') ∧ env' = env := by
  obtain ⟨kr, b1, h1, h⟩ := bind_ok h
  cases h; exact ⟨kr, h1, rfl⟩

theorem checkStmt_insx {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.insx sid x e) b = .ok (env', b')) :
    storeText env sid (env.region.lookup x) e b = .ok ((), b') ∧ env' = env := by
  obtain ⟨_, b1, h1, h2⟩ := bind_ok h
  cases h2; exact ⟨h1, rfl⟩

theorem checkStmt_setix {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.setix sid x e) b = .ok (env', b')) :
    storeText env sid (env.region.lookup x) e b = .ok ((), b') ∧ env' = env := by
  obtain ⟨_, b1, h1, h2⟩ := bind_ok h
  cases h2; exact ⟨h1, rfl⟩

theorem checkStmt_setx {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.setx sid x e) b = .ok (env', b')) : setText env sid x e b = .ok (env', b') := h

theorem checkStmt_insitem {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.insitem sid x e) b = .ok (env', b')) :
    ∃ t b1, regionE env (.item x) b = .ok (t, b1) ∧ storeInto env sid t e b1 = .ok ((), b') ∧ env' = env := by
  simp only [checkStmt] at h
  obtain ⟨t, b1, h1, h2⟩ := bind_ok h
  obtain ⟨u, b2, h3, h4⟩ := bind_ok h2
  rw [pure_run] at h4; cases h4
  exact ⟨t, b1, h1, h3, rfl⟩

theorem checkStmt_rabbit {g : Nat} {env env' : Env} {sid : Nat} {body : List Stmt} {b b' : BSt}
    (h : checkStmt (g + 1) env (.rabbit sid body) b = .ok (env', b')) :
    ∃ inner, checkBody g { env with d := env.d + 1 } body b = .ok (inner, b') ∧ env' = { inner with d := env.d } := by
  simp only [checkStmt] at h
  obtain ⟨inner, b1, h1, h2⟩ := bind_ok h
  rw [pure_run] at h2; cases h2
  exact ⟨inner, h1, rfl⟩

theorem checkStmt_ite {g : Nat} {env env' : Env} {sid : Nat} {yes no : List Stmt} {b b' : BSt}
    (h : checkStmt (g + 1) env (.ite sid yes no) b = .ok (env', b')) :
    ∃ l r b1, checkBody g env yes b = .ok (l, b1) ∧ checkBody g env no b1 = .ok (r, b') ∧
      env' = joinEnvs env l r := by
  simp only [checkStmt] at h
  obtain ⟨l, b1, h1, h2⟩ := bind_ok h
  obtain ⟨r, b2, h3, h4⟩ := bind_ok h2
  rw [pure_run] at h4; cases h4
  exact ⟨l, r, b1, h1, h3, rfl⟩

theorem checkStmt_ret {g : Nat} {env env' : Env} {sid : Nat} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.ret sid e) b = .ok (env', b')) :
    ∃ r b1, regionE env e b = .ok (r, b1) ∧ env' = env ∧
      (r = none → b' = b1) ∧ (∀ r', r = some r' → ∃ b2, letGo r' b1 = .ok ((), b2) ∧
        b' = { b2 with ret := joinRet b2.ret (some (norm r')) }) := by
  simp only [checkStmt] at h
  obtain ⟨r, b1, h1, h2⟩ := bind_ok h
  cases r with
  | none =>
    dsimp only at h2; rw [pure_run] at h2; cases h2
    exact ⟨none, _, h1, rfl, fun _ => rfl, fun _ e => by cases e⟩
  | some r =>
    dsimp only at h2
    obtain ⟨_, b3, h0, h2⟩ := bind_ok h2
    obtain ⟨u, b2, h3, h4⟩ := bind_ok h2
    rw [pure_run] at h4; cases h4
    have e : ∀ (f : BSt → BSt), (modify f : CM Unit) b3 = .ok ((), f b3) := fun _ => rfl
    rw [e] at h3; cases h3
    refine ⟨some r, b1, h1, rfl, ?_, ?_⟩
    · intro e; cases e
    · intro r' e; cases e; exact ⟨b3, h0, rfl⟩

theorem checkStmt_use {g : Nat} {env env' : Env} {sid : Nat} {x : String} {b b' : BSt}
    (h : checkStmt (g + 1) env (.use sid x) b = .ok (env', b')) : env' = env ∧ b' = b := by
  simp only [checkStmt] at h
  rw [pure_run] at h; cases h; exact ⟨rfl, rfl⟩

theorem checkStmt_calls {g : Nat} {env env' : Env} {sid : Nat} {f : String} {args : List String} {b b' : BSt}
    (h : checkStmt (g + 1) env (.calls sid f args) b = .ok (env', b')) :
    ∃ r b1, callB env f args b = .ok (r, b1) ∧ mayFail env f b1 = .ok ((), b') ∧ env' = env := by
  obtain ⟨r, b1, h1, h⟩ := bind_ok h
  obtain ⟨_, b2, h2, h⟩ := bind_ok h
  cases h
  exact ⟨r, b1, h1, h2, rfl⟩

theorem checkStmt_callsoff {g : Nat} {env env' : Env} {sid : Nat} {f : String} {args : List String} {b b' : BSt}
    (h : checkStmt (g + 1) env (.callsoff sid f args) b = .ok (env', b')) :
    ∃ r, callB env f args b = .ok (r, b') ∧ b'.tries = [] ∧ b'.pass = true ∧ env' = env := by
  obtain ⟨r, b1, h1, h⟩ := bind_ok h
  obtain ⟨_, b2, h2, h⟩ := bind_ok h
  cases h
  obtain ⟨e, h3, h4⟩ := mayPass_ok h2
  subst e; exact ⟨r, h1, h3, h4, rfl⟩

theorem checkStmt_failoff {g : Nat} {env env' : Env} {sid : Nat} {b b' : BSt}
    (h : checkStmt (g + 1) env (.failoff sid) b = .ok (env', b')) :
    b' = b ∧ b.tries = [] ∧ b.pass = true ∧ env' = env := by
  obtain ⟨_, b1, h1, h⟩ := bind_ok h
  cases h
  obtain ⟨e, h3, h4⟩ := mayPass_ok h1
  exact ⟨e, h3, h4, rfl⟩

theorem setField_ok {env env' : Env} {x : String} {e : Expr} {b b' : BSt}
    (h : setField env x e b = .ok (env', b')) :
    ∃ r, regionE env e b = .ok (r, b') ∧ env' = setEnv env x r ∧
      ∀ r', r = some r' → ∃ sl, env.slot.lookup x = some sl ∧ r'.ub ≤ sl := by
  unfold setField at h
  obtain ⟨r, b1, h1, h2⟩ := bind_ok h
  cases r with
  | none =>
    dsimp only at h2; rw [pure_run] at h2; cases h2
    exact ⟨none, h1, rfl, fun _ h => by cases h⟩
  | some r =>
    dsimp only at h2
    cases hs : env.slot.lookup x with
    | none => rw [hs] at h2; exact (reject_ok h2).elim
    | some sl =>
      rw [hs] at h2; dsimp only at h2
      by_cases hub : r.ub > sl
      · simp only [hub, ↓reduceIte] at h2; exact (reject_ok h2).elim
      · simp only [hub, ↓reduceIte] at h2
        rw [pure_run] at h2; cases h2
        exact ⟨some r, h1, rfl, fun r' e => by cases e; exact ⟨sl, rfl, by omega⟩⟩

theorem markOne_ok {x : String} {b b' : BSt} (h : markOne x b = .ok ((), b')) :
    b' = b ∨ (x = "one" ∧ b.method = true ∧ b' = { b with setone := true }) := by
  unfold markOne at h
  obtain ⟨s, b1, h1, h2⟩ := bind_ok h
  rw [get_run] at h1; cases h1
  by_cases hc : (x == "one" && b.method) = true
  · simp only [hc, ↓reduceIte] at h2
    have e : (modify fun s : BSt => { s with setone := true } : CM Unit) b = .ok ((), { b with setone := true }) := rfl
    rw [e] at h2; cases h2
    simp at hc
    exact Or.inr ⟨hc.1, hc.2, rfl⟩
  · simp only [hc, Bool.false_eq_true, ↓reduceIte] at h2
    rw [pure_run] at h2; cases h2; exact Or.inl rfl

theorem checkStmt_field {env env' : Env} {x : String} {e : Expr} {b b' : BSt}
    (h : (do let env ← setField env x e; markOne x; pure env : CM Env) b = .ok (env', b')) :
    ∃ r b1, regionE env e b = .ok (r, b1) ∧ env' = setEnv env x r ∧
      (∀ r', r = some r' → ∃ sl, env.slot.lookup x = some sl ∧ r'.ub ≤ sl) ∧ markOne x b1 = .ok ((), b') := by
  obtain ⟨e1, b1, h1, h2⟩ := bind_ok h
  obtain ⟨u, b2, h3, h4⟩ := bind_ok h2
  rw [pure_run] at h4; cases h4
  obtain ⟨r, hr, he, hb⟩ := setField_ok h1
  exact ⟨r, b1, hr, he, hb, h3⟩

theorem checkStmt_setf {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.setf sid x e) b = .ok (env', b')) :
    ∃ r b1, regionE env e b = .ok (r, b1) ∧ env' = setEnv env x r ∧
      (∀ r', r = some r' → ∃ sl, env.slot.lookup x = some sl ∧ r'.ub ≤ sl) ∧ markOne x b1 = .ok ((), b') :=
  checkStmt_field h

theorem checkStmt_setin {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.setin sid x e) b = .ok (env', b')) :
    ∃ r b1, regionE env e b = .ok (r, b1) ∧ env' = setEnv env x r ∧
      (∀ r', r = some r' → ∃ sl, env.slot.lookup x = some sl ∧ r'.ub ≤ sl) ∧ markOne x b1 = .ok ((), b') :=
  checkStmt_field h

theorem checkStmt_insf {g : Nat} {env env' : Env} {sid : Nat} {x : String} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.insf sid x e) b = .ok (env', b')) :
    env' = env ∧ (match env.region.lookup x with
      | some t => storeInto env sid (some t) e b = .ok ((), b')
      | none => b' = b) :=
  checkStmt_store h

theorem checkStmt_putf {g : Nat} {env env' : Env} {sid : Nat} {x : String} {k : Nat} {e : Expr} {b b' : BSt}
    (h : checkStmt (g + 1) env (.putf sid x k e) b = .ok (env', b')) :
    env' = env ∧ (match env.region.lookup x with
      | some t => storeInto env sid (some t) e b = .ok ((), b')
      | none => b' = b) :=
  checkStmt_store h

theorem checkRecv_ok {env : Env} {recv : String} {b b' : BSt} (h : checkRecv env recv b = .ok ((), b')) :
    (recv = "one" ∧ b.method = true ∧ env.d = 0 ∧ b' = { b with setone := true }) ∨
      (env.slot.lookup recv = some env.d ∧ b' = b) := by
  unfold checkRecv at h
  obtain ⟨s, b1, h1, h2⟩ := bind_ok h
  rw [get_run] at h1; cases h1
  by_cases hc : (recv == "one" && b.method && env.d == 0) = true
  · simp only [hc, ↓reduceIte] at h2
    have e : (modify fun s : BSt => { s with setone := true } : CM Unit) b = .ok ((), { b with setone := true }) := rfl
    rw [e] at h2; cases h2
    simp at hc
    exact Or.inl ⟨hc.1.1, hc.1.2, hc.2, rfl⟩
  · simp only [hc, Bool.false_eq_true, ↓reduceIte] at h2
    cases hs : env.slot.lookup recv with
    | none => rw [hs] at h2; exact (reject_ok h2).elim
    | some sl =>
      rw [hs] at h2; dsimp only at h2
      by_cases hd : (sl != env.d) = true
      · simp only [hd, ↓reduceIte] at h2; exact (reject_ok h2).elim
      · simp only [hd, Bool.false_eq_true, ↓reduceIte] at h2
        rw [pure_run] at h2; cases h2
        simp at hd
        exact Or.inr ⟨by rw [hd], rfl⟩

theorem setOne_ok {env env1 : Env} {args : List String} {b b1 : BSt} (h : setOne env args b = .ok (env1, b1)) :
    ∃ recv rest, args = recv :: rest ∧ env1 = { env with region := put env.region recv (.M env.d) } ∧
      checkRecv env recv b = .ok ((), b1) := by
  unfold setOne at h
  cases args with
  | nil => exact (reject_ok h).elim
  | cons recv rest =>
    dsimp only at h
    obtain ⟨u, b2, h1, h2⟩ := bind_ok h
    rw [pure_run] at h2; cases h2
    exact ⟨recv, rest, rfl, rfl, h1⟩

theorem callMB_ok {env env' : Env} {f : String} {args : List String} {b b' : BSt}
    (h : callMB env f args b = .ok (env', b')) :
    ∃ fn sm, b.funcs.find? (·.name == f) = some fn ∧ b.summaries.lookup f = some sm ∧
      ∃ bh b1, handOver env sm.deep 0 fn.params args b = .ok ((), bh) ∧
        (if sm.setone then setOne env args else pure env : CM Env) bh = .ok (env', b1) ∧
        checkMut env' args sm.stores b1 = .ok ((), b') := by
  unfold callMB at h
  obtain ⟨s, b0, h0, h1⟩ := bind_ok h
  rw [get_run] at h0; cases h0
  cases hfn : b.funcs.find? (·.name == f) with
  | none => rw [hfn] at h1; exact (reject_ok h1).elim
  | some fn =>
    rw [hfn] at h1; dsimp only at h1
    cases hsm : b.summaries.lookup f with
    | none => rw [hsm] at h1; exact (reject_ok h1).elim
    | some sm =>
      rw [hsm] at h1; dsimp only at h1
      obtain ⟨_, bh, h0, h1⟩ := bind_ok h1
      obtain ⟨env1, b1, h2, h3⟩ := bind_ok h1
      obtain ⟨u, b2, h4, h5⟩ := bind_ok h3
      rw [pure_run] at h5; cases h5
      exact ⟨fn, sm, rfl, rfl, bh, b1, h0, h2, h4⟩

theorem checkStmt_callm {g : Nat} {env env' : Env} {sid : Nat} {f : String} {args : List String} {b b' : BSt}
    (h : checkStmt (g + 1) env (.callm sid f args) b = .ok (env', b')) :
    ∃ b1, callMB env f args b = .ok (env', b1) ∧ b' = recd env'.region b1 := by
  obtain ⟨e1, b1, h1, h⟩ := bind_ok h
  obtain ⟨_, b2, h2, h⟩ := bind_ok h
  rw [recordRaise_run] at h2; cases h2
  cases h; exact ⟨b1, h1, rfl⟩

theorem checkStmt_deflam {g : Nat} {env env' : Env} {sid : Nat} {x : String} {caps : List (String × Ty)}
    {body : List Stmt} {b b' : BSt} (h : checkStmt (g + 1) env (.deflam sid x caps body) b = .ok (env', b')) :
    ∃ T b1, checkLam g caps body b = .ok (T, b1) ∧ lamDeep env caps T.deep b1 = .ok ((), b') ∧ env' = defEnv env x .F (some (lamReg env caps T)) := by
  obtain ⟨T, b1, h1, h2⟩ := bind_ok h
  obtain ⟨_, b2, h3, h2⟩ := bind_ok h2
  cases h2; exact ⟨T, b1, h1, h3, rfl⟩

theorem checkStmt_retlam {g : Nat} {env env' : Env} {sid : Nat} {caps : List (String × Ty)}
    {body : List Stmt} {b b' : BSt} (h : checkStmt (g + 1) env (.retlam sid caps body) b = .ok (env', b')) :
    ∃ T b0 b1 b2, checkLam g caps body b = .ok (T, b0) ∧ lamDeep env caps T.deep b0 = .ok ((), b1) ∧ env' = env ∧ letGo (lamReg env caps T) b1 = .ok ((), b2) ∧
      b' = { b2 with ret := joinRet b2.ret (some (norm (lamReg env caps T))) } := by
  obtain ⟨T, b0, h1, h2⟩ := bind_ok h
  obtain ⟨_, b1, h0, h2⟩ := bind_ok h2
  obtain ⟨_, b2, h3, h2⟩ := bind_ok h2
  obtain ⟨_, b3, h4, h5⟩ := bind_ok h2
  cases h4; cases h5
  exact ⟨T, b0, b1, b2, h1, h0, rfl, h3, rfl⟩

theorem checkStmt_callf {g : Nat} {env env' : Env} {sid : Nat} {f x : String} {b b' : BSt}
    (h : checkStmt (g + 1) env (.callf sid f x) b = .ok (env', b')) :
    castB env (env.region.lookup f) (env.region.lookup x) b = .ok ((), b') ∧ env' = env := by
  obtain ⟨_, b1, h1, h2⟩ := bind_ok h
  cases h2; exact ⟨h1, rfl⟩

theorem checkStmt_usef {g : Nat} {env env' : Env} {sid : Nat} {f : String} {b b' : BSt}
    (h : checkStmt (g + 1) env (.usef sid f) b = .ok (env', b')) :
    castB env (env.region.lookup f) (some (.E env.d)) b = .ok ((), b') ∧ env' = env := by
  obtain ⟨_, b1, h1, h2⟩ := bind_ok h
  cases h2; exact ⟨h1, rfl⟩

theorem checkStmt_useg {g : Nat} {env env' : Env} {sid : Nat} {f : String} {b b' : BSt}
    (h : checkStmt (g + 1) env (.useg sid f) b = .ok (env', b')) :
    castB env (env.region.lookup f) (some (.E env.d)) b = .ok ((), b') ∧ env' = env := by
  obtain ⟨_, b1, h1, h2⟩ := bind_ok h
  cases h2; exact ⟨h1, rfl⟩

theorem checkStmt_raise {g : Nat} {env env' : Env} {sid : Nat} {b b' : BSt}
    (h : checkStmt (g + 1) env (.raise sid) b = .ok (env', b')) : env' = env ∧ b' = b := by
  simp only [checkStmt] at h
  rw [pure_run] at h; cases h; exact ⟨rfl, rfl⟩

theorem checkStmt_usefs {g : Nat} {env env' : Env} {sid : Nat} {x : String} {b b' : BSt}
    (h : checkStmt (g + 1) env (.usefs sid x) b = .ok (env', b')) : env' = env ∧ b' = b := by
  obtain ⟨_, b1, h1, h2⟩ := bind_ok h
  cases h1
  split at h2
  · cases h2
  · cases h2; exact ⟨rfl, rfl⟩

end Cufet
