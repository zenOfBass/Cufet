import CufetSound.CheckInv
/-
Two maps of regions joined name by name (B18 to B21), and what a loop the checker accepted means:
a head that the end of a turn and every `Skip` lead back to, checked once more from itself.
-/
namespace Cufet

variable [Cert]

omit [Cert] in
theorem lookup_map_pair {β : Type} (l : List (String × β)) (g : String → β → β) (y : String) :
    (l.map (fun p => (p.1, g p.1 p.2))).lookup y = (l.lookup y).map (g y) := by
  induction l with
  | nil => simp [List.lookup]
  | cons p l ih =>
    obtain ⟨x, v⟩ := p
    by_cases e : y = x
    · subst e; simp [List.lookup]
    · have : (y == x) = false := by simp [e]
      simp [List.lookup, this, ih]

omit [Cert] in
theorem joined_lookup (a b : RegMap) (x : String) :
    (joined a b).lookup x = (a.lookup x).map (fun v => joinR v ((b.lookup x).getD v)) :=
  lookup_map_pair a (fun x v => joinR v ((b.lookup x).getD v)) x

def SameKeys (a b : RegMap) : Prop := ∀ x, (a.lookup x).isSome ↔ (b.lookup x).isSome

omit [Cert] in
theorem SameKeys.refl (a : RegMap) : SameKeys a a := fun _ => Iff.rfl
omit [Cert] in
theorem SameKeys.trans {a b c : RegMap} (h1 : SameKeys a b) (h2 : SameKeys b c) : SameKeys a c :=
  fun x => (h1 x).trans (h2 x)

omit [Cert] in
theorem SameKeys.symm {a b : RegMap} (h : SameKeys a b) : SameKeys b a := fun x => (h x).symm

/-- What `R` claims of a name `M` still claims, for each name `M` has. -/
def Into (R M : RegMap) : Prop :=
  ∀ x, (M.lookup x).isSome → ∀ s base args v, ArgsOK s base args →
    claim s base args (R.lookup x) v → claim s base args (M.lookup x) v

theorem Into.refl (a : RegMap) : Into a a := fun _ _ _ _ _ _ _ h => h
theorem Into.trans {a b c : RegMap} (h1 : Into a b) (hk : SameKeys b c) (h2 : Into b c) : Into a c :=
  fun x hx s base args v ha h => h2 x hx s base args v ha (h1 x ((hk x).mpr hx) s base args v ha h)

omit [Cert] in
theorem keys_joined (a b : RegMap) : SameKeys a (joined a b) := by
  intro x; rw [joined_lookup]; simp

theorem into_joined_left (a b : RegMap) : Into a (joined a b) := by
  intro x hx s base args v ha h
  rw [joined_lookup] at hx ⊢
  cases hl : a.lookup x with
  | none => rw [hl] at hx; cases hx
  | some r => rw [hl] at h; exact claim_joinR_left ha r _ h

theorem into_joined_right (a b : RegMap) : Into b (joined a b) := by
  intro x hx s base args v ha h
  rw [joined_lookup] at hx ⊢
  cases hl : a.lookup x with
  | none => rw [hl] at hx; cases hx
  | some r =>
    cases hb : b.lookup x with
    | none => rw [hb] at h; exact claim_noObj h _
    | some q => rw [hb] at h; exact claim_joinR_right ha r q h

omit [Cert] in
theorem keys_foldl : ∀ (l : List RegMap) (a : RegMap), SameKeys a (l.foldl joined a)
  | [], a => SameKeys.refl a
  | R :: l, a => (keys_joined a R).trans (keys_foldl l _)

theorem into_foldl : ∀ (l : List RegMap) (a : RegMap), Into a (l.foldl joined a)
  | [], a => Into.refl a
  | R :: l, a => (into_joined_left a R).trans (keys_foldl l _) (into_foldl l _)

theorem into_foldl_mem : ∀ (l : List RegMap) (a R : RegMap), R ∈ l → Into R (l.foldl joined a)
  | R0 :: l, a, R, h => by
    rcases List.mem_cons.mp h with e | e
    · subst e; exact (into_joined_right a R).trans (keys_foldl l _) (into_foldl l _)
    · exact into_foldl_mem l _ R e

omit [Cert] in
theorem tryEnd_lookup (env be he : Env) (x : String) : (tryEnd env be he).region.lookup x =
    (env.region.lookup x).map (fun v => joinR ((be.region.lookup x).getD v) ((he.region.lookup x).getD v)) :=
  lookup_map_pair env.region (fun x v => joinR ((be.region.lookup x).getD v) ((he.region.lookup x).getD v)) x

omit [Cert] in
theorem keys_tryEnd (env be he : Env) : SameKeys env.region (tryEnd env be he).region := by
  intro x; rw [tryEnd_lookup]; simp

theorem into_tryEnd_body (env be he : Env) : Into be.region (tryEnd env be he).region := by
  intro x hx s base args v ha h
  rw [tryEnd_lookup] at hx ⊢
  cases hl : env.region.lookup x with
  | none => rw [hl] at hx; cases hx
  | some r =>
    cases hb : be.region.lookup x with
    | none => rw [hb] at h; exact claim_noObj h _
    | some q => rw [hb] at h; exact claim_joinR_left ha q _ h

theorem into_tryEnd_handler (env be he : Env) : Into he.region (tryEnd env be he).region := by
  intro x hx s base args v ha h
  rw [tryEnd_lookup] at hx ⊢
  cases hl : env.region.lookup x with
  | none => rw [hl] at hx; cases hx
  | some r =>
    cases hb : he.region.lookup x with
    | none => rw [hb] at h; exact claim_noObj h _
    | some q => rw [hb] at h; exact claim_joinR_right ha _ q h

/-- B18 to B20: the last pass over a loop's body, from a head `hd` that the regions before the loop
claim no less than, and that the end of a turn and every `Skip` join back into unchanged. -/
theorem loopIter_ok : ∀ g n env head body row b env' b',
    loopIter g n env head body row b = .ok (env', b') →
    ∃ cg hd inner bk ctx b2, SameKeys head hd ∧ Into head hd ∧ Grows b bk ∧ bk.loops = ([], []) :: b.loops ∧
      TopLe SubL b.tries bk.tries ∧ TopLe SubL b.xtries bk.xtries ∧
      checkBody cg (withRow { env with region := hd } row) body bk = .ok (inner, b2) ∧
      b2.loops = ctx :: b.loops ∧ b' = { b2 with loops := b.loops } ∧
      hd = ctx.2.foldl joined (joined hd inner.region) ∧ env' = { env with region := ctx.1.foldl joined hd }
  | 0, _, _, _, _, _, _, _, _, h => by unfold loopIter at h; exact (reject_ok h).elim
  | _ + 1, 0, _, _, _, _, _, _, _, h => by unfold loopIter at h; exact (reject_ok h).elim
  | g + 1, n + 1, env, head, body, row, b, env', b', h => by
    unfold loopIter at h
    obtain ⟨u, b1, h1, h⟩ := bind_ok h
    obtain ⟨inner, b2, h2, h⟩ := bind_ok h
    obtain ⟨ctx, b3, h3, h⟩ := bind_ok h
    have hbr := loop_bracket ((t_checks g).1 _ _) h1 h2 h3
    dsimp only at h
    split at h
    · rename_i he
      rw [pure_run] at h; cases h
      exact ⟨g, head, inner, b1, ctx, b2, SameKeys.refl _, Into.refl _, g_pushLoop _ _ _ h1, by rw [hbr.1],
        by rw [hbr.1]; exact (Top.refl b).2.1, by rw [hbr.1]; exact (Top.refl b).2.2.2, h2, hbr.2.1, hbr.2.2.1, he.symm, rfl⟩
    · obtain ⟨cg, hd, inner', bk, ctx', b2', a1, a2, a3, a4, a5, a5x, a6, a7, a8, a9, a10⟩ :=
        loopIter_ok g n _ _ _ _ _ _ _ h
      have hg : Grows b b3 := (g_pushLoop _ _ _ h1).trans (((g_checks g).1 _ _ _ _ _ h2).trans (g_popLoop _ _ _ h3))
      have hl : b3.loops = b.loops := by rw [hbr.2.2.1]
      have hks : SameKeys head (ctx.2.foldl joined (joined head inner.region)) :=
        (keys_joined _ _).trans (keys_foldl _ _)
      exact ⟨cg, hd, inner', bk, ctx', b2', hks.trans a1,
        ((into_joined_left _ _).trans (keys_foldl _ _) (into_foldl _ _)).trans a1 a2, hg.trans a3, by rw [a4, hl],
        TopLe.trans (fun _ _ _ x y R h => y R (x R h)) hbr.2.2.2.2.1 a5,
        TopLe.trans (fun _ _ _ x y R h => y R (x R h)) hbr.2.2.2.2.2.2 a5x, a6, by rw [a7, hl], by rw [a8, hl], a9, a10⟩

omit [Cert] in
theorem checkStmt_loop {g : Nat} {env env' : Env} {sid : Nat} {body : List Stmt} {b b' : BSt}
    (h : checkStmt (g + 1) env (.loop sid body) b = .ok (env', b')) :
    loopIter g 30 env env.region body [] b = .ok (env', b') := h

omit [Cert] in
theorem rowTy_ok {env : Env} {x : String} {t : Ty} {b b' : BSt} (h : rowTy env x b = .ok (t, b')) :
    b' = b ∧ ∃ tx, env.types.lookup x = some tx ∧ rowVal tx = some t := by
  unfold rowTy at h
  cases ht : env.types.lookup x with
  | none => rw [ht] at h; cases h
  | some u => rw [ht] at h; cases u <;> cases h <;> exact ⟨rfl, _, rfl, rfl⟩

omit [Cert] in
theorem checkStmt_each {g : Nat} {env env' : Env} {sid : Nat} {row x : String} {key : Option String} {whole : Bool}
    {body : List Stmt} {b b' : BSt}
    (h : checkStmt (g + 1) env (.each sid row key whole x body) b = .ok (env', b')) :
    ∃ t tx, env.types.lookup x = some tx ∧ rowVal tx = some t ∧
      loopIter g 30 env env.region body (rowsOf row t key (env.region.lookup x)) b = .ok (env', b') := by
  obtain ⟨t, b1, h1, h2⟩ := bind_ok h
  obtain ⟨e, tx, h3, h4⟩ := rowTy_ok h1
  subst e; exact ⟨t, tx, h3, h4, h2⟩

omit [Cert] in
theorem checkStmt_tryx {g : Nat} {env env' : Env} {sid : Nat} {m : String} {body handler : List Stmt} {sup : Bool} {b b' : BSt}
    (h : checkStmt (g + 1) env (.tryx sid m body handler sup) b = .ok (env', b')) :
    ∃ be he b1 pts b2 b3, b1 = { b with xtries := [] :: b.xtries } ∧ checkBody g env body b1 = .ok (be, b2) ∧
      b2.xtries = pts :: b.xtries ∧ b3 = { b2 with xtries := b.xtries } ∧
      checkBody g (withRow { env with region := pts.foldl joined env.region } [(m, .X, some (.E env.d))]) handler b3 = .ok (he, b') ∧
      env' = if sup then tryEnd env be he else tryBody env be := by
  obtain ⟨u, b1, h1, h⟩ := bind_ok h
  obtain ⟨be, b2, h2, h⟩ := bind_ok h
  obtain ⟨pts, b3, h3, h⟩ := bind_ok h
  obtain ⟨he, b4, h4, h⟩ := bind_ok h
  rw [pure_run] at h; cases h
  have hbr := xtry_bracket ((t_checks g).1 _ _) h1 h2 h3
  exact ⟨be, he, b1, pts, b2, b3, hbr.1, h2, hbr.2.1, hbr.2.2.1, h4, rfl⟩

omit [Cert] in
theorem tryBody_lookup (env be : Env) (x : String) :
    (tryBody env be).region.lookup x = (env.region.lookup x).map fun v => (be.region.lookup x).getD v := by
  unfold tryBody
  exact lookup_map_pair env.region (fun x v => (be.region.lookup x).getD v) x

omit [Cert] in
theorem keys_tryBody (env be : Env) : SameKeys env.region (tryBody env be).region := by
  intro x; rw [tryBody_lookup]; simp

theorem into_tryBody (env be : Env) : Into be.region (tryBody env be).region := by
  intro x hx s base args v ha h
  rw [tryBody_lookup] at hx ⊢
  cases hl : env.region.lookup x with
  | none => rw [hl] at hx; cases hx
  | some r =>
    cases hb : be.region.lookup x with
    | none => rw [hb] at h; exact claim_noObj h _
    | some q => rw [hb] at h; exact h

omit [Cert] in
theorem checkStmt_tryf {g : Nat} {env env' : Env} {sid : Nat} {body handler : List Stmt} {b b' : BSt}
    (h : checkStmt (g + 1) env (.tryf sid body handler) b = .ok (env', b')) :
    ∃ be he b1 pts b2 b3, b1 = { b with tries := [] :: b.tries } ∧ checkBody g env body b1 = .ok (be, b2) ∧
      b2.tries = pts :: b.tries ∧ b3 = { b2 with tries := b.tries } ∧
      checkBody g { env with region := pts.foldl joined env.region } handler b3 = .ok (he, b') ∧
      env' = tryEnd env be he := by
  obtain ⟨u, b1, h1, h⟩ := bind_ok h
  obtain ⟨be, b2, h2, h⟩ := bind_ok h
  obtain ⟨pts, b3, h3, h⟩ := bind_ok h
  obtain ⟨he, b4, h4, h⟩ := bind_ok h
  rw [pure_run] at h; cases h
  have hbr := try_bracket ((t_checks g).1 _ _) h1 h2 h3
  exact ⟨be, he, b1, pts, b2, b3, hbr.1, h2, hbr.2.1, hbr.2.2.1, h4, rfl⟩

end Cufet
