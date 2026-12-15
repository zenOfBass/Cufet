import CufetSound.Checker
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
        have h2 : some (join ((env.region.lookup a).map Reg.weaken) rest) = some out := h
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

theorem callB_ok {env : Env} {f : String} {args : List String} {b b' : BSt} {r : Option Reg}
    (h : callB env f args b = .ok (r, b')) :
    ∃ fn sm, b.funcs.find? (·.name == f) = some fn ∧ b.summaries.lookup f = some sm ∧
      checkMut env args sm.stores b = .ok ((), b') ∧ callRes env args fn sm = some r := by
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
      obtain ⟨u, b2, h3, h4⟩ := bind_ok h2
      cases hr : callRes env args fn sm with
      | none => rw [hr] at h4; exact (reject_ok h4).elim
      | some r' =>
        rw [hr] at h4; dsimp only at h4
        rw [pure_run] at h4; cases h4
        exact ⟨fn, sm, rfl, rfl, h3, hr⟩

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
    regionE env (.item x) b = .ok (if env.types.lookup x != some .SS && env.types.lookup x != some .SB then none
      else (env.region.lookup x).map Reg.weaken, b) := by
  show (if env.types.lookup x != some .SS && env.types.lookup x != some .SB then pure none
    else pure ((env.region.lookup x).map Reg.weaken) : CM _) b = _
  split <;> rfl

theorem typed_name_region {env : Env} {Γ : Ctx} (hE : EnvOK env Γ) {x : String} {t : Ty}
    (hx : Γ.lookup x = some t) : (env.region.lookup x).isSome :=
  hE.2.2.1 x (by rw [← hE.1 x, hx]; rfl)

/-- A typed value of a type a name may have always has a region. -/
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
    have hx : ∃ u, Γ.lookup x = some u ∧ (u = .SS ∨ u = .SB) := by
      change (match Γ.lookup x with
        | some .SS => some ETy.S
        | some .S => some ETy.N
        | some .SB => some ETy.B
        | _ => none) = some t.e at ht
      cases hg : Γ.lookup x with
      | none => rw [hg] at ht; cases ht
      | some u =>
        rw [hg] at ht
        cases u with
        | SS => exact ⟨_, rfl, Or.inl rfl⟩
        | SB => exact ⟨_, rfl, Or.inr rfl⟩
        | S => exact absurd (Option.some.inj ht).symm (Ty_e_ne_N t)
        | B => cases ht
        | C => cases ht
    obtain ⟨u, hu, hu'⟩ := hx
    have hu2 : env.types.lookup x = some u := by rw [← hE.1 x]; exact hu
    have := typed_name_region hE hu
    rcases hu' with e | e <;> subst e <;> simpa [hu2] using this
  | call f args =>
    obtain ⟨fn, sm, hfn, hsm, _, hres⟩ := callB_ok h
    simp only [typeE] at ht
    rw [← hf] at ht
    rw [hfn] at ht
    simp only [Option.bind_eq_bind, Option.bind_some] at ht
    by_cases hat : (!isMethod fn.name && argsTyped Γ fn.params args) = true
    · simp only [hat, ↓reduceIte] at ht
      have hat' : argsTyped Γ fn.params args = true := by simp at hat; exact hat.2
      obtain ⟨t', hret, _⟩ := Option.map_eq_some_iff.mp ht
      unfold callRes at hres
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
          | B ps =>
            have hps : ps ≠ [] := by intro e; subst e; exact hne hR
            exact joinArgs_some (args_have_regions hE hat') ps r hps hres
    · simp only [hat, Bool.false_eq_true, ↓reduceIte] at ht; cases ht
  | newbox e ih =>
    have ht' : typeE fs Γ e = some Ty.S.e := by
      simp only [typeE] at ht
      split at ht
      · rename_i h1; exact (by simpa using h1 : typeE fs Γ e = some ETy.S)
      · cases ht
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
    simp only [typeE] at ht
    split at ht
    · rename_i h1; exact typed_name_region hE (by simpa using h1)
    · cases ht
  | inner x =>
    have e1 : (regionE env (.inner x) : CM (Option Reg)) b = .ok (env.region.lookup x, b) := rfl
    rw [e1] at h; cases h
    simp only [typeE] at ht
    split at ht
    · rename_i h1; exact typed_name_region hE (by simpa using h1)
    · cases ht

end Cufet
