import CufetStage.Checker
/-
The checker's environment on a typed program: its names are the typing context's, every one has a
slot within the depth, and every one, being a series, has a region. The `If` rule's join (B10)
reads regions only for the names it had before, so that every one of them has one is what makes
it sound.
-/
namespace Cufet

def EnvOK (env : Env) (Γ : Ctx) : Prop :=
  (∀ y, Γ.lookup y = env.types.lookup y) ∧
  (∀ y, (env.slot.lookup y).isSome ↔ (env.types.lookup y).isSome) ∧
  (∀ y, (env.types.lookup y).isSome → (env.region.lookup y).isSome) ∧
  (∀ y sl, env.slot.lookup y = some sl → sl ≤ env.d)

/-- No summary claims a result no deeper than one of no parameters. -/
def NoEmptyB (S : List (String × Summary)) : Prop :=
  ∀ f sm, S.lookup f = some sm → sm.ret ≠ some (.reg (.B []))

theorem regionOf_ok {env : Env} {x : String} {b b' : BSt} {r : Option Reg}
    (h : regionOf env x b = .ok (r, b')) : r = env.region.lookup x ∧ b' = b := by
  unfold regionOf at h
  split at h
  · cases h
  · simp only [Pure.pure, StateT.pure, Except.pure] at h; cases h; exact ⟨rfl, rfl⟩

theorem joinArgs_some {env : Env} {args : List String}
    (hreg : ∀ a, a ∈ args → (env.region.lookup a).isSome) :
    ∀ ps out, ps ≠ [] → joinArgs env args ps = some out → out.isSome
  | [], _, hne, _ => absurd rfl hne
  | i :: is, out, _, h => by
    simp only [joinArgs] at h
    cases ha : args[i]? with
    | none => rw [ha] at h; cases h
    | some a =>
      rw [ha] at h
      cases hr : joinArgs env args is with
      | none => rw [hr] at h; cases h
      | some rest =>
        rw [hr] at h
        have h2 : some (join ((env.region.lookup a).map fun r => r.place.weaken) rest) = some out := h
        cases h2
        have hm : a ∈ args := List.mem_of_getElem? ha
        obtain ⟨r, hr'⟩ := Option.isSome_iff_exists.mp (hreg a hm)
        simp [hr']
        cases rest <;> simp [join]

theorem get_run (b : BSt) : (get : CM BSt) b = .ok (b, b) := rfl

theorem pure_run {α : Type} (a : α) (b : BSt) : (pure a : CM α) b = .ok (a, b) := rfl

theorem reject_ok {α : Type} {b : BSt} {r : α × BSt} (h : (reject : CM α) b = .ok r) : False := by
  have e : (reject : CM α) b = Except.error () := rfl
  rw [e] at h; cases h

/-- A store the checker let a call or a cast make into what has region `r`: exactly here, or, at
this function's top, one of its own parameters, now recorded as stored into. -/
def Here (env : Env) (r : Option Reg) (b' : BSt) : Prop :=
  r = some (.E env.d) ∨ ∃ j, r = some (.A j) ∧ env.d = 0 ∧ j ∈ b'.stores

theorem Here.grow {env : Env} {r : Option Reg} {b b' : BSt} (h : Here env r b) (hg : Grows b b') : Here env r b' := by
  rcases h with h | ⟨j, h1, h2, h3⟩
  · exact Or.inl h
  · exact Or.inr ⟨j, h1, h2, hg.2.2.2.1 j h3⟩

theorem addMut_run (j : Nat) (b : BSt) : (addMut j : CM Unit) b = .ok ((), { b with stores := union b.stores [j] }) := rfl
theorem addDeep_run (ps : List Nat) (b : BSt) : (addDeep ps : CM Unit) b = .ok ((), { b with deep := union b.deep ps }) := rfl

theorem exactlyHere_ok {env : Env} {r : Option Reg} {b b' : BSt} {u : Unit} (h : exactlyHere env r b = .ok (u, b')) :
    Here env r b' := by
  unfold exactlyHere at h
  split at h
  · split at h
    · rename_i k hk; subst hk; exact Or.inl rfl
    · cases h
  · split at h
    · rename_i j hd
      rw [addMut_run] at h; cases h
      exact Or.inr ⟨j, rfl, hd, mem_union_right _ _ _ (by simp)⟩
    · cases h
  · cases h

theorem judgeSpots_ok {env : Env} : ∀ (sp : List Spot) {b b' : BSt} {u : Unit}, judgeSpots env sp b = .ok (u, b') →
    ∀ p, p ∈ sp → Here env p.reg b'
  | [], _, _, _, _, _, hp => by cases hp
  | q :: sp, b, b', u, h, p, hp => by
    unfold judgeSpots at h
    obtain ⟨_, b1, h1, h2⟩ := bind_ok h
    rcases List.mem_cons.mp hp with e | e
    · subst e; exact (exactlyHere_ok h1).grow (g_judgeSpots env sp _ _ _ h2)
    · exact judgeSpots_ok sp h2 p e

theorem deepHere_ok {env : Env} {ps : List Nat} {b b' : BSt} {u : Unit} (h : deepHere env ps b = .ok (u, b')) :
    0 < env.d → ∀ i, i ∈ ps → i ∈ b'.deep := by
  intro hd i hi
  unfold deepHere at h
  rw [ite_eq_left hd, addDeep_run] at h; cases h
  exact mem_union_right _ _ _ hi

theorem addCasts_run (ps : List Nat) (b : BSt) : (addCasts ps : CM Unit) b = .ok ((), { b with casts := union b.casts ps }) := rfl

/-- B24, as it held. -/
theorem castB_ok {env : Env} {f arg : Option Reg} {b b' : BSt} {u : Unit} (h : castB env f arg b = .ok (u, b')) :
    ∃ a sp ps base res, f = some (.F a sp ps base res) ∧ (a = true → Here env arg b') ∧ (∀ p, p ∈ sp → Here env p.reg b') ∧
      (0 < env.d → ∀ i, i ∈ ps → i ∈ b'.deep) ∧ ∀ i, i ∈ ps → i ∈ b'.casts := by
  unfold castB at h
  split at h
  · rename_i a sp ps base res
    obtain ⟨_, b1, h1, h⟩ := bind_ok h
    obtain ⟨_, b2, h2, h⟩ := bind_ok h
    obtain ⟨_, b3, h3, h4⟩ := bind_ok h
    have g4 := g_addCasts _ _ _ _ h4
    have g3 := (g_deepHere env _ _ _ _ h3).trans g4
    refine ⟨a, sp, ps, base, res, rfl, ?_, ?_, ?_, ?_⟩
    · intro ha; subst ha
      have h1 : exactlyHere env arg b = .ok (_, b1) := h1
      exact ((exactlyHere_ok h1).grow (g_judgeSpots env _ _ _ _ h2)).grow g3
    · intro p hp; exact (judgeSpots_ok sp h2 p hp).grow g3
    · intro hd i hi; exact g4.2.2.2.2.2.2.1 i (deepHere_ok h3 hd i hi)
    · intro i hi; rw [addCasts_run] at h4; cases h4; exact mem_union_right _ _ _ hi
  · cases h

theorem letGo_ok {a : Bool} {sp : List Spot} {ps : List Nat} {base : Reg} {res : List Piece} {b b' : BSt} {u : Unit}
    (h : letGo (.F a sp ps base res) b = .ok (u, b')) : sp = [] ∧ ∀ i, i ∈ ps → i ∈ b'.deep := by
  unfold letGo at h
  dsimp only at h
  split at h
  · rename_i e; rw [addDeep_run] at h; cases h
    exact ⟨e.1, fun i hi => mem_union_right _ _ _ hi⟩
  · cases h

theorem letDeep_ok {a : Bool} {sp : List Spot} {ps : List Nat} {base : Reg} {res : List Piece} {b b' : BSt} {u : Unit}
    (h : letDeep (.F a sp ps base res) b = .ok (u, b')) : sp = [] ∧ ∀ i, i ∈ ps → i ∈ b'.deep := by
  unfold letDeep at h
  dsimp only at h
  split at h
  · rename_i e; rw [addDeep_run] at h; cases h
    exact ⟨e, fun i hi => mem_union_right _ _ _ hi⟩
  · cases h

/-- B42, as it held of each captured function cast deeper. -/
theorem lamDeep_ok {env : Env} {caps : List (String × Ty)} : ∀ (is : List Nat) {b b' : BSt} {u : Unit},
    lamDeep env caps is b = .ok (u, b') → ∀ k, k + 1 ∈ is → ∀ r, ((caps[k]?).bind fun x => env.region.lookup x.1) = some r →
      ∃ b1 b2, letDeep r b1 = .ok ((), b2) ∧ Grows b2 b'
  | [], _, _, _, _, _, hk, _, _ => by cases hk
  | i :: is, b, b', u, h, k, hk, r, hr => by
    unfold lamDeep at h
    obtain ⟨_, b1, h1, h2⟩ := bind_ok h
    have g2 := g_lamDeep env caps is _ _ _ h2
    rcases List.mem_cons.mp hk with e | e
    · subst e
      rw [ite_eq_right (by omega)] at h1
      simp only [Nat.add_sub_cancel] at h1
      rw [hr] at h1
      exact ⟨b, b1, h1, g2⟩
    · exact lamDeep_ok is h2 k e r hr

/-- B26, as it held of one argument. -/
theorem handOne_ok {env : Env} {deep : Bool} {f : Option Reg} {b b' : BSt} {u : Unit}
    (h : handOne env deep f b = .ok (u, b')) :
    ∃ a sp ps base res, f = some (.F a sp ps base res) ∧ (deep = true → sp = [] ∧ ∀ i, i ∈ ps → i ∈ b'.deep) ∧
      (∀ p, p ∈ sp → Here env p.reg b') ∧ (0 < env.d → ∀ i, i ∈ ps → i ∈ b'.deep) ∧ ∀ i, i ∈ ps → i ∈ b'.casts := by
  unfold handOne at h
  split at h
  · rename_i a sp ps base res
    obtain ⟨_, b1, h1, h⟩ := bind_ok h
    obtain ⟨_, b2, h2, h⟩ := bind_ok h
    obtain ⟨_, b3, h3, h4⟩ := bind_ok h
    have g2 := g_deepHere env _ _ _ _ h2
    have g4 := g_addCasts _ _ _ _ h4
    have g3 := (g_judgeSpots env _ _ _ _ h3).trans g4
    refine ⟨a, sp, ps, base, res, rfl, ?_, fun p hp => (judgeSpots_ok sp h3 p hp).grow g4, ?_, ?_⟩
    · intro hd; subst hd
      have h1 : letDeep (.F a sp ps base res) b = .ok (_, b1) := h1
      obtain ⟨e, hp⟩ := letDeep_ok h1
      exact ⟨e, fun i hi => (g2.trans g3).2.2.2.2.2.2.1 i (hp i hi)⟩
    · intro hd i hi; exact g3.2.2.2.2.2.2.1 i (deepHere_ok h2 hd i hi)
    · intro i hi; rw [addCasts_run] at h4; cases h4; exact mem_union_right _ _ _ hi
  · cases h

/-- B26, as it held of each argument that is a function value. -/
theorem handOver_ok {env : Env} {deep : List Nat} : ∀ (ps : List (String × Ty)) (j : Nat) (args : List String)
    {b b' : BSt} {u : Unit}, handOver env deep j ps args b = .ok (u, b') →
    ∀ (i : Nat) (p : String × Ty) (a : String), ps[i]? = some p → p.2 = .F → args[i]? = some a →
      ∃ ar sp pars base res, env.region.lookup a = some (.F ar sp pars base res) ∧
        (j + i ∈ deep → sp = [] ∧ ∀ k, k ∈ pars → k ∈ b'.deep) ∧
        (∀ p, p ∈ sp → Here env p.reg b') ∧ (0 < env.d → ∀ k, k ∈ pars → k ∈ b'.deep) ∧ ∀ k, k ∈ pars → k ∈ b'.casts
  | [], _, _, _, _, _, _, i, p, a, hp, _, _ => by simp at hp
  | _ :: _, _, [], _, _, _, _, i, p, a, _, _, ha => by simp at ha
  | q :: ps, j, c :: args, b, b', u, h, i, p, a, hp, ht, ha => by
    unfold handOver at h
    obtain ⟨_, b1, h1, h2⟩ := bind_ok h
    have g2 := g_handOver env deep ps (j + 1) args _ _ _ h2
    cases i with
    | zero =>
      simp at hp ha; subst hp; subst ha
      rw [ite_eq_left ht] at h1
      obtain ⟨ar, sp, pars, base, res, e, h3, h4, h5, h7⟩ := handOne_ok h1
      refine ⟨ar, sp, pars, base, res, e, ?_, fun p hp => (h4 p hp).grow g2, fun hd k hk => g2.2.2.2.2.2.2.1 k (h5 hd k hk),
        fun k hk => g2.2.2.2.2.2.2.2.2.2 k (h7 k hk)⟩
      intro hd
      obtain ⟨e1, h6⟩ := h3 (by simpa using hd)
      exact ⟨e1, fun k hk => g2.2.2.2.2.2.2.1 k (h6 k hk)⟩
    | succ i =>
      simp at hp ha
      obtain ⟨ar, sp, pars, base, res, e, h3, h4⟩ := handOver_ok ps (j + 1) args h2 i p a hp ht ha
      exact ⟨ar, sp, pars, base, res, e, fun hd => h3 (by rw [show j + 1 + i = j + (i + 1) by omega]; exact hd), h4⟩

theorem callB_ok {env : Env} {f : String} {args : List String} {b b' : BSt} {r : Option Reg}
    (h : callB env f args b = .ok (r, b')) :
    ∃ fn sm, b.funcs.find? (·.name == f) = some fn ∧ b.summaries.lookup f = some sm ∧
      ∃ bh, handOver env sm.deep 0 fn.params args b = .ok ((), bh) ∧
        checkMut env args sm.stores bh = .ok ((), b') ∧ callRes env args fn sm = some r := by
  unfold callB at h
  obtain ⟨s, b1, h1, h2⟩ := bind_ok h
  rw [get_run] at h1; cases h1
  cases hfn : b.funcs.find? (·.name == f) with
  | none => rw [hfn] at h2; exact (reject_ok h2).elim
  | some fn =>
    rw [hfn] at h2; dsimp only at h2
    cases hsm : b.summaries.lookup f with
    | none => rw [hsm] at h2; exact (reject_ok h2).elim
    | some sm =>
      rw [hsm] at h2; dsimp only at h2
      obtain ⟨_, bh, h0, h2⟩ := bind_ok h2
      obtain ⟨u, b2, h3, h4⟩ := bind_ok h2
      cases hr : callRes env args fn sm with
      | none => rw [hr] at h4; exact (reject_ok h4).elim
      | some r' =>
        rw [hr] at h4; dsimp only at h4
        rw [pure_run] at h4; cases h4
        exact ⟨fn, sm, rfl, rfl, bh, h0, h3, hr⟩

/-- B8, as it held: each parameter the callee stores into was given a series exactly here, or, at
this function's top, one of its own parameters, now recorded as stored into. -/
theorem checkMut_ok {env : Env} {args : List String} :
    ∀ (is : List Nat) (b b' : BSt), checkMut env args is b = .ok ((), b') →
      ∀ i, i ∈ is → ∃ a, args[i]? = some a ∧
        (env.region.lookup a = some (.E env.d) ∨
         ∃ j, env.region.lookup a = some (.A j) ∧ env.d = 0 ∧ j ∈ b'.stores)
  | [], _, _, _, i, hi => by simp at hi
  | k :: is, b, b', h, i, hi => by
    unfold checkMut at h
    cases ha : args[k]? with
    | none => rw [ha] at h; exact (reject_ok h).elim
    | some a =>
      rw [ha] at h; try dsimp only at h
      cases hr : env.region.lookup a with
      | none => rw [hr] at h; exact (reject_ok h).elim
      | some reg =>
        rw [hr] at h; try dsimp only at h
        cases reg with
        | E e =>
          try dsimp only at h
          by_cases hk : e = env.d
          · simp only [hk, ↓reduceIte] at h
            rcases List.mem_cons.mp hi with hi | hi
            · subst hi; subst hk; exact ⟨a, ha, Or.inl hr⟩
            · exact checkMut_ok is b b' h i hi
          · simp only [hk, ↓reduceIte] at h; exact (reject_ok h).elim
        | A j =>
          try dsimp only at h
          by_cases hd : env.d = 0
          · simp only [hd, ↓reduceIte] at h
            obtain ⟨u, b2, h3, h4⟩ := bind_ok h
            rcases List.mem_cons.mp hi with hi | hi
            · subst hi
              refine ⟨a, ha, Or.inr ⟨j, hr, hd, ?_⟩⟩
              have hb2 : j ∈ b2.stores := by
                have e : (addMut j : CM Unit) b = .ok ((), { b with stores := union b.stores [j] }) := rfl
                rw [e] at h3; cases h3
                exact mem_union_right _ _ _ (by simp)
              exact (g_checkMut env args is b2 () b' h4).2.2.2.1 j hb2
            · exact checkMut_ok is b2 b' h4 i hi
          · simp only [hd, ↓reduceIte] at h; exact (reject_ok h).elim
        | M _ => (try dsimp only at h); exact (reject_ok h).elim
        | B _ => (try dsimp only at h); exact (reject_ok h).elim
        | F _ _ _ _ => (try dsimp only at h); exact (reject_ok h).elim

theorem argsTyped_mem {Γ : Ctx} {ps : List (String × Ty)} {args : List String}
    (h : argsTyped Γ ps args = true) : ∀ (i : Nat) (a : String), args[i]? = some a →
      ∃ t : String × Ty, ps[i]? = some t ∧ Γ.lookup a = some t.2 := by
  intro i a ha
  unfold argsTyped at h
  simp only [Bool.and_eq_true, beq_iff_eq, List.all_eq_true] at h
  obtain ⟨hlen, hall⟩ := h
  have hi : i < args.length := (List.getElem?_eq_some_iff.mp ha).1
  have hi' : i < ps.length := by omega
  refine ⟨ps[i], by simp [hi'], ?_⟩
  have hmem : (ps[i], args[i]) ∈ ps.zip args := by
    rw [List.mem_iff_getElem]; exact ⟨i, by simp; omega, by simp⟩
  have := hall _ hmem
  have ha' : args[i] = a := (List.getElem?_eq_some_iff.mp ha).2
  rw [ha'] at this
  simpa using this

theorem Ty_e_ne_N (t : Ty) : t.e ≠ .N := by cases t <;> simp [Ty.e]

theorem args_have_regions {env : Env} {Γ : Ctx} (hE : EnvOK env Γ) {ps : List (String × Ty)}
    {args : List String} (h : argsTyped Γ ps args = true) : ∀ a, a ∈ args → (env.region.lookup a).isSome := by
  intro a ha
  obtain ⟨i, hi, e⟩ := List.mem_iff_getElem.mp ha
  obtain ⟨t, _, ht⟩ := argsTyped_mem h i a (by rw [← e]; simp [hi])
  apply hE.2.2.1
  rw [← hE.1 a, ht]; rfl

theorem regionE_item {env : Env} {x : String} {b : BSt} :
    regionE env (.item x) b = .ok (if env.types.lookup x = some .SF then (env.region.lookup x).map fun r => unknownF r.weaken
      else if env.types.lookup x != some .SS && env.types.lookup x != some .SB && env.types.lookup x != some .SX && env.types.lookup x != some .ST then none
      else (env.region.lookup x).map Reg.weaken, b) := by
  show (if env.types.lookup x = some .SF then pure ((env.region.lookup x).map fun r => unknownF r.weaken)
    else if env.types.lookup x != some .SS && env.types.lookup x != some .SB && env.types.lookup x != some .SX && env.types.lookup x != some .ST then pure none
    else pure ((env.region.lookup x).map Reg.weaken) : CM _) b = _
  split
  · rfl
  · split <;> rfl

theorem typed_name_region {env : Env} {Γ : Ctx} (hE : EnvOK env Γ) {x : String} {t : Ty}
    (hx : Γ.lookup x = some t) : (env.region.lookup x).isSome :=
  hE.2.2.1 x (by rw [← hE.1 x, hx]; rfl)

theorem mayPass_ok {b b' : BSt} {u : Unit} (h : mayPass b = .ok (u, b')) : b' = b ∧ b.tries = [] ∧ b.pass = true := by
  unfold mayPass at h
  obtain ⟨s, b1, h1, h2⟩ := bind_ok h
  cases h1
  split at h2
  · rename_i hc; cases h2; exact ⟨rfl, hc⟩
  · cases h2

/-- B21, as it held: a call that may fail is in a Try, and the regions here were recorded for it. -/
theorem mayFail_ok {env : Env} {f : String} {b b' : BSt} {u : Unit} (h : mayFail env f b = .ok (u, b')) :
    (fallible f = false ∧ b' = b) ∨
      ∃ pts rest, b.tries = pts :: rest ∧ b' = { b with tries := (pts ++ [env.region]) :: rest } := by
  unfold mayFail at h
  obtain ⟨s, b1, h1, h2⟩ := bind_ok h
  cases h1
  split at h2
  · split at h2
    · cases h2
    · have e : recordFail env.region b = .ok ((), { b with tries := match b.tries with
        | pts :: rest => (pts ++ [env.region]) :: rest
        | [] => [] }) := rfl
      rw [e] at h2; cases h2
      rename_i hne
      cases ht : b.tries with
      | nil => exact absurd ht hne
      | cons pts rest => exact Or.inr ⟨pts, rest, rfl, rfl⟩
  · rename_i hf; cases h2; exact Or.inl ⟨by simpa using hf, rfl⟩

theorem regionE_call {env : Env} {f : String} {args : List String} {b b' : BSt} {r : Option Reg}
    (h : regionE env (.call f args) b = .ok (r, b')) :
    ∃ b1, callB env f args b = .ok (r, b1) ∧ mayFail env f b1 = .ok ((), b') := by
  simp only [regionE] at h
  obtain ⟨r1, b1, h1, h⟩ := bind_ok h
  obtain ⟨_, b2, h2, h⟩ := bind_ok h
  cases h; exact ⟨b1, h1, h2⟩

theorem regionE_off {env : Env} {f : String} {args : List String} {b b' : BSt} {r : Option Reg}
    (h : regionE env (.off f args) b = .ok (r, b')) :
    callB env f args b = .ok (r, b') ∧ b'.tries = [] ∧ b'.pass = true := by
  simp only [regionE] at h
  obtain ⟨r1, b1, h1, h⟩ := bind_ok h
  obtain ⟨_, b2, h2, h⟩ := bind_ok h
  cases h
  obtain ⟨e, h3⟩ := mayPass_ok h2
  subst e; exact ⟨h1, h3⟩

theorem regionE_orelse {env : Env} {f : String} {args : List String} {e : Expr} {b b' : BSt} {r : Option Reg}
    (h : regionE env (.orelse f args e) b = .ok (r, b')) :
    ∃ r1 r2 b1, callB env f args b = .ok (r1, b1) ∧ regionE env e b1 = .ok (r2, b') ∧ r = join r1 r2 := by
  simp only [regionE] at h
  obtain ⟨r1, b1, h1, h⟩ := bind_ok h
  obtain ⟨r2, b2, h2, h⟩ := bind_ok h
  cases h; exact ⟨r1, r2, b1, h1, h2, rfl⟩

theorem typeE_call {fs : List Func} {Γ : Ctx} {f : String} {args : List String} {et : ETy}
    (h : typeE fs Γ (.call f args) = some et) : ∃ fn t, fs.find? (·.name == f) = some fn ∧ isMethod fn.name = false ∧
      argsTyped Γ fn.params args = true ∧ fn.ret = some t ∧ et = t.e := by
  simp only [typeE] at h
  cases hfn : fs.find? (·.name == f) with
  | none => rw [hfn] at h; cases h
  | some fn =>
    rw [hfn] at h
    simp only [Option.bind_eq_bind, Option.bind_some] at h
    split at h
    · rename_i hc
      obtain ⟨t, h1, h2⟩ := Option.map_eq_some_iff.mp h
      simp at hc; exact ⟨fn, t, rfl, hc.1, hc.2, h1, h2.symm⟩
    · cases h

theorem typeE_off {fs : List Func} {Γ : Ctx} {f : String} {args : List String} {et : ETy}
    (h : typeE fs Γ (.off f args) = some et) : typeE fs Γ (.call f args) = some et := h

theorem typeE_orelse {fs : List Func} {Γ : Ctx} {f : String} {args : List String} {e : Expr} {et : ETy}
    (h : typeE fs Γ (.orelse f args e) = some et) :
    typeE fs Γ (.call f args) = some et ∧ typeE fs Γ e = some et := by
  simp only [typeE] at h ⊢
  cases hfn : fs.find? (·.name == f) with
  | none => rw [hfn] at h; cases h
  | some fn =>
    rw [hfn] at h
    simp only [Option.bind_eq_bind, Option.bind_some] at h ⊢
    split at h
    · rename_i hc
      simp only [Bool.and_eq_true, beq_iff_eq] at hc
      refine ⟨?_, hc.2.trans h⟩
      simp only [Bool.and_eq_true, hc.1, and_self, ↓reduceIte]; exact h
    · cases h

/-- The result of a typed call has a region. -/
theorem callB_some {env : Env} {Γ : Ctx} {b b' : BSt} {r : Option Reg} {fs : List Func} {f : String} {args : List String}
    {et : ETy} (hE : EnvOK env Γ) (hS : NoEmptyB b.summaries) (hf : b.funcs = fs)
    (ht : typeE fs Γ (.call f args) = some et) (h : callB env f args b = .ok (r, b')) : r.isSome := by
  obtain ⟨fn, sm, hfn, hsm, _, _, _, hres⟩ := callB_ok h
  obtain ⟨fn', t', hfn', _, hat', hret, _⟩ := typeE_call ht
  rw [← hf, hfn] at hfn'; cases hfn'
  unfold callRes at hres
  by_cases hF : fn.ret = some .F
  · rw [ite_eq_left hF] at hres
    obtain ⟨p, _, e⟩ := Option.map_eq_some_iff.mp hres
    subst e
    unfold asFn; split <;> rfl
  rw [ite_eq_right hF] at hres
  unfold placeRes at hres
  rw [hret] at hres
  dsimp only at hres
  have hne := hS f sm hsm
  cases hR : sm.ret with
  | none => rw [hR] at hres; cases hres; rfl
  | some R =>
    rw [hR] at hres
    cases R with
    | fresh => cases hres; rfl
    | m0 => cases hres; rfl
    | reg x =>
      cases x with
      | E k => cases hres; rfl
      | M k => cases hres; rfl
      | A i =>
        obtain ⟨a, ha, e⟩ := Option.map_eq_some_iff.mp hres
        subst e
        exact args_have_regions hE hat' a (List.mem_of_getElem? ha)
      | F _ _ _ _ => cases hres; rfl
      | B ps =>
        have hps : ps ≠ [] := by intro e; subst e; exact hne hR
        exact joinArgs_some (args_have_regions hE hat') ps r hps hres

theorem regionE_entry {env : Env} {x : String} {k : Nat} {e : Expr} {b b' : BSt} {r : Option Reg}
    (h : regionE env (.entry x k e) b = .ok (r, b')) :
    ∃ r1, regionE env e b = .ok (r1, b') ∧ r = join ((env.region.lookup x).map Reg.weaken) r1 := by
  simp only [regionE] at h
  obtain ⟨r1, b1, h1, h⟩ := bind_ok h
  cases h; exact ⟨r1, h1, rfl⟩

theorem typeE_entry {fs : List Func} {Γ : Ctx} {x : String} {k : Nat} {e : Expr} {et : ETy}
    (h : typeE fs Γ (.entry x k e) = some et) :
    ∃ m t, Γ.lookup x = some m ∧ mapVal m = some t ∧ typeE fs Γ e = some t.e ∧ et = t.e := by
  simp only [typeE] at h
  split at h
  · rename_i t ht
    obtain ⟨m, h1, h2⟩ := Option.bind_eq_some_iff.mp ht
    split at h
    · rename_i hc; cases h; exact ⟨m, t, h1, h2, by simpa using hc, rfl⟩
    · cases h
  · cases h

theorem regionE_entryt {env : Env} {x : String} {k e : Expr} {b b' : BSt} {r : Option Reg}
    (h : regionE env (.entryt x k e) b = .ok (r, b')) :
    ∃ r0 b1 r1, regionE env k b = .ok (r0, b1) ∧ regionE env e b1 = .ok (r1, b') ∧
      r = join ((env.region.lookup x).map Reg.weaken) r1 := by
  simp only [regionE] at h
  obtain ⟨r0, b0, h0, h⟩ := bind_ok h
  obtain ⟨r1, b1, h1, h⟩ := bind_ok h
  cases h; exact ⟨r0, b0, r1, h0, h1, rfl⟩

theorem typeE_entryt {fs : List Func} {Γ : Ctx} {x : String} {k e : Expr} {et : ETy}
    (h : typeE fs Γ (.entryt x k e) = some et) :
    Γ.lookup x = some .MT ∧ typeE fs Γ k = some .X ∧ typeE fs Γ e = some .S ∧ et = .S := by
  simp only [typeE] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; cases h; exact ⟨hc.1.1, hc.1.2, hc.2, rfl⟩
  · cases h

theorem regionE_entryf {env : Env} {x : String} {k : Nat} {e : Expr} {b b' : BSt} {r : Option Reg}
    (h : regionE env (.entryf x k e) b = .ok (r, b')) :
    ∃ r1, regionE env e b = .ok (r1, b') ∧ r = join ((env.region.lookup x).map Reg.weaken) r1 := by
  simp only [regionE] at h
  obtain ⟨r1, b1, h1, h⟩ := bind_ok h
  cases h; exact ⟨r1, h1, rfl⟩

theorem typeE_entryf {fs : List Func} {Γ : Ctx} {x : String} {k : Nat} {e : Expr} {et : ETy}
    (h : typeE fs Γ (.entryf x k e) = some et) : Γ.lookup x = some .P ∧ typeE fs Γ e = some .S ∧ et = .S := by
  simp only [typeE] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; cases h; exact ⟨hc.1, hc.2, rfl⟩
  · cases h

theorem typeE_itemf {fs : List Func} {Γ : Ctx} {x : String} {et : ETy} (h : typeE fs Γ (.itemf x) = some et) :
    Γ.lookup x = some .T ∧ et = .T := by
  simp only [typeE] at h
  split at h
  · rename_i hc; cases h; exact ⟨by simpa using hc, rfl⟩
  · cases h

/-- A new object's field: its own type, and the object's. -/
theorem typeE_newbox {fs : List Func} {Γ : Ctx} {e : Expr} {et : ETy} (h : typeE fs Γ (.newbox e) = some et) :
    ∃ t u, fieldTy t = some u ∧ typeE fs Γ e = some u.e ∧ et = t.e := by
  simp only [typeE] at h
  obtain ⟨u, h1, h2⟩ := Option.bind_eq_some_iff.mp h
  cases u <;> simp [boxTy] at h2 <;> subst h2
  · exact ⟨.B, .S, rfl, h1, rfl⟩
  · exact ⟨.P, .MS, rfl, h1, rfl⟩
  · exact ⟨.T, .ST, rfl, h1, rfl⟩

theorem typeE_field {fs : List Func} {Γ : Ctx} {x : String} {et : ETy} (h : typeE fs Γ (.field x) = some et) :
    ∃ t u, Γ.lookup x = some t ∧ fieldTy t = some u ∧ et = u.e := by
  simp only [typeE] at h
  obtain ⟨u, h1, h2⟩ := Option.map_eq_some_iff.mp h
  obtain ⟨t, h3, h4⟩ := Option.bind_eq_some_iff.mp h1
  exact ⟨t, u, h3, h4, h2.symm⟩

theorem join_some {a b : Option Reg} (h : a.isSome) : (join a b).isSome := by
  cases a with
  | none => cases h
  | some a => cases b <;> rfl

/-- A typed value of a type a name may have always has a region. -/
theorem regionE_castg {env : Env} {f x : String} {b b' : BSt} {r : Option Reg}
    (h : regionE env (.castg f x) b = .ok (r, b')) :
    castB env (env.region.lookup f) (env.region.lookup x) b = .ok ((), b') ∧
      r = castRes env (env.region.lookup f) (env.region.lookup x) := by
  simp only [regionE] at h
  obtain ⟨_, b1, h1, h⟩ := bind_ok h
  cases h; exact ⟨h1, rfl⟩

theorem typeE_castg {fs : List Func} {Γ : Ctx} {f x : String} {et : ETy} (h : typeE fs Γ (.castg f x) = some et) :
    Γ.lookup f = some .F ∧ Γ.lookup x = some .SS ∧ et = .S := by
  simp only [typeE] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; cases h; exact ⟨hc.1, hc.2, rfl⟩
  · cases h

theorem castRes_some (env : Env) (f arg : Option Reg) : (castRes env f arg).isSome := by
  unfold castRes; split <;> rfl

theorem regionE_some {env : Env} {Γ : Ctx} {b b' : BSt} {r : Option Reg} {fs : List Func}
    (hE : EnvOK env Γ) (hS : NoEmptyB b.summaries) (hf : b.funcs = fs) {e : Expr} {t : Ty}
    (ht : typeE fs Γ e = some t.e) (h : regionE env e b = .ok (r, b')) : r.isSome := by
  induction e generalizing b b' r t with
  | num => simp [typeE] at ht; exact absurd ht.symm (Ty_e_ne_N t)
  | var x =>
    obtain ⟨hr, _⟩ := regionOf_ok h
    subst hr
    simp only [typeE, Option.map_eq_some_iff] at ht
    obtain ⟨t', ht', _⟩ := ht
    exact typed_name_region hE ht'
  | new t' =>
    have : (regionE env (.new t') : CM (Option Reg)) b = .ok (some (.E env.d), b) := rfl
    rw [this] at h; cases h; rfl
  | item x =>
    rw [regionE_item] at h
    cases h
    have hx : ∃ u, Γ.lookup x = some u ∧ (u = .SS ∨ u = .SB ∨ u = .SF ∨ u = .SX ∨ u = .ST) := by
      change (match Γ.lookup x with
        | some .SS => some ETy.S
        | some .S => some ETy.N
        | some .SB => some ETy.B
        | some .SF => some ETy.F
        | some .SX => some ETy.X
        | some .ST => some ETy.T
        | _ => none) = some t.e at ht
      cases hg : Γ.lookup x with
      | none => rw [hg] at ht; cases ht
      | some u =>
        rw [hg] at ht
        cases u with
        | SS => exact ⟨_, rfl, Or.inl rfl⟩
        | SB => exact ⟨_, rfl, Or.inr (Or.inl rfl)⟩
        | SF => exact ⟨_, rfl, Or.inr (Or.inr (Or.inl rfl))⟩
        | SX => exact ⟨_, rfl, Or.inr (Or.inr (Or.inr (Or.inl rfl)))⟩
        | ST => exact ⟨_, rfl, Or.inr (Or.inr (Or.inr (Or.inr rfl)))⟩
        | MS => cases ht
        | X => cases ht
        | T => cases ht
        | P => cases ht
        | MM => cases ht
        | MB => cases ht
        | MT => cases ht
        | S => exact absurd (Option.some.inj ht).symm (Ty_e_ne_N t)
        | B => cases ht
        | C => cases ht
        | F => cases ht
    obtain ⟨u, hu, hu'⟩ := hx
    have hu2 : env.types.lookup x = some u := by rw [← hE.1 x]; exact hu
    have := typed_name_region hE hu
    rcases hu' with e | e | e | e | e <;> subst e <;> simpa [hu2] using this
  | call f args => obtain ⟨_, h1, _⟩ := regionE_call h; exact callB_some hE hS hf ht h1
  | off f args => exact callB_some hE hS hf (typeE_off ht) (regionE_off h).1
  | itemf x =>
    have e1 : (regionE env (.itemf x) : CM (Option Reg)) b = .ok ((env.region.lookup x).map Reg.weaken, b) := rfl
    rw [e1] at h; cases h
    simpa using typed_name_region hE (typeE_itemf ht).1
  | newk n =>
    have : (regionE env (.newk n) : CM (Option Reg)) b = .ok (some (.E env.d), b) := rfl
    rw [this] at h; cases h; rfl
  | castg f x => obtain ⟨_, e⟩ := regionE_castg h; subst e; exact castRes_some _ _ _
  | entryt x k e _ _ =>
    obtain ⟨_, _, r1, _, _, e⟩ := regionE_entryt h
    subst e
    exact join_some (by simpa using typed_name_region hE (typeE_entryt ht).1)
  | entryf x k e _ =>
    obtain ⟨r1, _, e⟩ := regionE_entryf h
    subst e
    exact join_some (by simpa using typed_name_region hE (typeE_entryf ht).1)
  | entry x k e _ =>
    obtain ⟨r1, _, e⟩ := regionE_entry h
    subst e
    exact join_some (by simpa using typed_name_region hE (typeE_entry ht).choose_spec.choose_spec.1)
  | orelse f args e _ =>
    obtain ⟨r1, r2, b1, h1, _, e⟩ := regionE_orelse h
    subst e; exact join_some (callB_some hE hS hf (typeE_orelse ht).1 h1)
  | newbox e ih =>
    obtain ⟨_, _, _, ht', _⟩ := typeE_newbox ht
    exact ih hS hf ht' h
  | newcrate e ih =>
    have ht' : typeE fs Γ e = some Ty.B.e := by
      simp only [typeE] at ht
      split at ht
      · rename_i h1; exact (by simpa using h1 : typeE fs Γ e = some ETy.B)
      · cases ht
    exact ih hS hf ht' h
  | field x =>
    have e1 : (regionE env (.field x) : CM (Option Reg)) b = .ok (env.region.lookup x, b) := rfl
    rw [e1] at h; cases h
    obtain ⟨_, _, h1, _⟩ := typeE_field ht
    exact typed_name_region hE h1
  | inner x =>
    have e1 : (regionE env (.inner x) : CM (Option Reg)) b = .ok (env.region.lookup x, b) := rfl
    rw [e1] at h; cases h
    simp only [typeE] at ht
    split at ht
    · rename_i h1; exact typed_name_region hE (by simpa using h1)
    · cases ht

end Cufet
