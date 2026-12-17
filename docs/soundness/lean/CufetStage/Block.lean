import CufetStage.Spec
/-
Lemma 4 for a sequence: a block runs its statements one after another, each from the state the
one before left, with the environment the checker computed for that point.
-/
namespace Cufet

variable [Cert]

omit [Cert] in
theorem Extends_trans {s s1 : St} {ty ty1 ty2 : Nat → Ty} (h1 : Extends s ty ty1) (h2 : Extends s1 ty1 ty2)
    (hsz : s.heap.size ≤ s1.heap.size) : Extends s ty ty2 :=
  fun j hj => (h2 j (by omega)).trans (h1 j hj)

omit [Cert] in
theorem Keeps_trans {s s1 s2 : St} {K : Nat} (h1 : Keeps s s1 K) (h2 : Keeps s1 s2 K) : Keeps s s2 K :=
  ⟨Nat.le_trans h1.1 h2.1, fun j l hl hlt => h2.2 j l (h1.2 j l hl hlt) hlt⟩

omit [Cert] in
theorem Keeps_mono {s s1 : St} {K K' : Nat} (h : Keeps s s1 K) (hle : K' ≤ K) : Keeps s s1 K' :=
  ⟨h.1, fun j l hl hlt => h.2 j l hl (by omega)⟩

omit [Cert] in
theorem FC_env_env (c : FC) (e1 e2 : Env) : ({ { c with env := e1 } with env := e2 } : FC) = { c with env := e2 } := rfl

omit [Cert] in
theorem FC_env_self (c : FC) : ({ c with env := c.env } : FC) = c := by cases c; rfl

theorem PostS_trans {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr fr1 : Frame}
    {frs : List Frame} {e1 env' : Env} (hx : Extends s ty ty1) (hk : Keeps s s1 s.stack.size)
    (hst : s1.stack = s.stack) (hfa : s1.funcs = s.funcs ∧ s1.fix = s.fix) (hb : fr1.base = fr.base)
    (hkeys : (fr1.scopes.drop 1).map keys = (fr.scopes.drop 1).map keys) (hlen : fr1.scopes.length = fr.scopes.length)
    (h : PostS s1 ty1 { c with env := e1 } cs fr1 frs env' s2) : PostS s ty c cs fr frs env' s2 := by
  obtain ⟨ty2, fr2, x2, i2, f2, b2, k2, l2, st2, fu2, an2, ke2⟩ := h
  refine ⟨ty2, fr2, Extends_trans hx x2 hk.1, by rw [FC_env_env] at i2; exact i2, f2, b2.trans hb,
    k2.trans hkeys, l2.trans hlen, st2.trans hst, fu2.trans hfa.1, an2.trans hfa.2, ?_⟩
  rw [hst] at ke2
  exact Keeps_trans hk ke2

theorem RetPost_trans {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr fr1 : Frame}
    {frs : List Frame} {Rt : Option Ty} {v : Val} {e1 : Env} (hx : Extends s ty ty1)
    (hk : Keeps s s1 s.stack.size) (hst : s1.stack = s.stack) (hfa : s1.funcs = s.funcs ∧ s1.fix = s.fix)
    (hb : fr1.base = fr.base) (hd : e1.d = c.env.d) (htop : fr.base + 1 ≤ s.stack.size)
    (h : RetPost s1 ty1 { c with env := e1 } cs fr1 frs Rt v s2) : RetPost s ty c cs fr frs Rt v s2 := by
  obtain ⟨ty2, fr2, x2, a2, h2, o2, f2, fs2, t2, p2, tk2, ar2, rc2, vt2, fu2, an2, ke2, rv2⟩ := h
  rw [hb] at fs2 t2 tk2 ar2 rc2 ke2 rv2
  refine ⟨ty2, fr2, Extends_trans hx x2 hk.1, a2, h2, o2, f2, fs2, by rw [t2]; simp [hd], p2,
    by rw [tk2, hst], ar2, rc2, vt2, fu2.trans hfa.1, an2.trans hfa.2, ?_, rv2⟩
  exact Keeps_trans (Keeps_mono hk htop) ke2

theorem errS_halt {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {sm : Bool} {b' : BSt} : ErrS s ty c cs fr frs Rt sm b' .halt s' :=
  ⟨by simp, fun v h => (by cases h), fun _ h => (by cases h), fun h => (by cases h), fun _ h => by cases h⟩

omit [Cert] in
theorem top_ne {α : Type} {sub : α → α → Prop} {l l' : List α} (h : TopLe sub l l') (hl : l ≠ []) : l' ≠ [] := by
  intro e; subst e
  cases l with
  | nil => exact hl rfl
  | cons _ _ => exact h.elim

omit [Cert] in
/-- What is recorded stays recorded. -/
theorem leaves_mono {b b' : BSt} (h : Top b b') {st : Bool} {R : RegMap} (hl : leaves b st R) : leaves b' st R := by
  obtain ⟨p, rest, hp, hR⟩ := hl
  have h1 := h.1
  rw [hp] at h1
  cases hb : b'.loops with
  | nil => rw [hb] at h1; exact h1.elim
  | cons p' r' =>
    rw [hb] at h1
    refine ⟨p', r', hb, ?_⟩
    cases st
    · exact h1.2.2 R hR
    · exact h1.2.1 R hR

omit [Cert] in
theorem fails_mono {b b' : BSt} (h : Top b b') {R : RegMap} (hl : fails b R) : fails b' R := by
  rcases hl with ⟨p, rest, hp, hR⟩ | ⟨h0, hp⟩
  rotate_left
  · have h1 := h.2.1
    rw [h0] at h1
    refine Or.inr ⟨?_, by rw [h.2.2.1]; exact hp⟩
    cases hb : b'.tries with
    | nil => rfl
    | cons _ _ => rw [hb] at h1; exact h1.elim
  have h1 := h.2.1
  rw [hp] at h1
  cases hb : b'.tries with
  | nil => rw [hb] at h1; exact h1.elim
  | cons p' r' => rw [hb] at h1; exact Or.inl ⟨p', r', hb, h1.2 R hR⟩

omit [Cert] in
theorem raises_mono {b b' : BSt} (h : Top b b') {R : RegMap} (hl : raises b R) : raises b' R := by
  have h1 := h.2.2.2
  rcases hl with h0 | ⟨p, rest, hp, hR⟩
  · rw [h0] at h1
    cases hb : b'.xtries with
    | nil => exact Or.inl hb
    | cons _ _ => rw [hb] at h1; exact h1.elim
  · rw [hp] at h1
    cases hb : b'.xtries with
    | nil => exact Or.inl hb
    | cons p' r' => rw [hb] at h1; exact Or.inr ⟨p', r', hb, h1.2 R hR⟩

omit [Cert] in
theorem RaiseHere.mono {c : FC} {b b' : BSt} (h : RaiseHere c b) (ht : Top b b') : RaiseHere c b' :=
  ⟨raises_mono ht h.1, h.2⟩

omit [Cert] in
theorem raises_recd (R : RegMap) (b : BSt) : raises (recd R b) R := by
  unfold recd
  cases h : b.xtries with
  | nil => exact Or.inl rfl
  | cons p rest => exact Or.inr ⟨p ++ [R], rest, rfl, by simp⟩

theorem errS_mono {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {sm : Bool} {b1 b' : BSt} {e : Stop} (h : Top b1 b') (hx : ErrS s ty c cs fr frs Rt sm b1 e s') :
    ErrS s ty c cs fr frs Rt sm b' e s' :=
  ⟨hx.1, hx.2.1, fun st he => by obtain ⟨R, h1, h2⟩ := hx.2.2.1 st he; exact ⟨R, leaves_mono h h1, h2⟩,
    fun he => by obtain ⟨R, h1, h2⟩ := hx.2.2.2.1 he; exact ⟨R, fails_mono h h1, h2⟩,
    fun o he => by obtain ⟨R, h1, h2⟩ := hx.2.2.2.2 o he; exact ⟨R, raises_mono h h1, h2⟩⟩

theorem errS_weak {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {b' : BSt} {e : Stop} (hx : ErrS s ty c cs fr frs Rt true b' e s') :
    ErrS s ty c cs fr frs Rt false b' e s' :=
  ⟨hx.1, hx.2.1,
    fun st he => by
      obtain ⟨R, h1, fr', E, a, b, c, d, _⟩ := hx.2.2.1 st he
      exact ⟨R, h1, fr', E, a, b, c, d, fun h => by cases h⟩,
    fun he => by
      obtain ⟨R, h1, fr', E, a, b, c, d, _⟩ := hx.2.2.2.1 he
      exact ⟨R, h1, fr', E, a, b, c, d, fun h => by cases h⟩,
    fun o he => by
      obtain ⟨R, h1, h2, fr', E, a, b, c, d, _⟩ := hx.2.2.2.2 o he
      exact ⟨R, h1, h2, fr', E, a, b, c, d, fun h => by cases h⟩⟩

theorem top_ge {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hi : Inv s ty (c :: cs)) (hfr : s.frames = fr :: frs) : fr.base + 1 ≤ s.stack.size := by
  have h := (frameOK_of_inv hi hfr).1.1
  have := hi.2.2.2.1
  omega

theorem left_trans {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr fr1 : Frame}
    {frs : List Frame} {e1 : Env} {sm : Bool} {R : RegMap} (hx : Extends s ty ty1) (hk : Keeps s s1 s.stack.size)
    (hst : s1.stack = s.stack) (hfa : s1.funcs = s.funcs ∧ s1.fix = s.fix) (hb : fr1.base = fr.base)
    (hkeys : (fr1.scopes.drop 1).map keys = (fr.scopes.drop 1).map keys) (hlen : fr1.scopes.length = fr.scopes.length)
    (hS : Stable c.env e1) (hsm : sm = true → ∀ y, (e1.slot.lookup y).isSome → (c.env.slot.lookup y).isSome)
    (h : Left s1 ty1 { c with env := e1 } cs fr1 frs sm R s2) : Left s ty c cs fr frs sm R s2 := by
  obtain ⟨fr', E, hf, hp, hs, hr, hn⟩ := h
  rw [hlen] at hp
  exact ⟨fr', E, hf, PostS_trans hx hk hst hfa hb hkeys hlen hp, hS.trans hs, hr, fun h y hy => hsm h y (hn h y hy)⟩

theorem errS_trans {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr fr1 : Frame}
    {frs : List Frame} {e1 : Env} {Rt : Option Ty} {sm : Bool} {b' : BSt} {e : Stop} (hx : Extends s ty ty1)
    (hk : Keeps s s1 s.stack.size)
    (hst : s1.stack = s.stack) (hfa : s1.funcs = s.funcs ∧ s1.fix = s.fix) (hb : fr1.base = fr.base)
    (hkeys : (fr1.scopes.drop 1).map keys = (fr.scopes.drop 1).map keys) (hlen : fr1.scopes.length = fr.scopes.length)
    (hS : Stable c.env e1) (hsm : sm = true → ∀ y, (e1.slot.lookup y).isSome → (c.env.slot.lookup y).isSome)
    (htop : fr.base + 1 ≤ s.stack.size)
    (h : ErrS s1 ty1 { c with env := e1 } cs fr1 frs Rt sm b' e s2) : ErrS s ty c cs fr frs Rt sm b' e s2 :=
  ⟨h.1, fun v hv => RetPost_trans hx hk hst hfa hb hS.1 htop (h.2.1 v hv),
    fun st he => by
      obtain ⟨R, h1, h2⟩ := h.2.2.1 st he
      exact ⟨R, h1, left_trans hx hk hst hfa hb hkeys hlen hS hsm h2⟩,
    fun he => by
      obtain ⟨R, h1, h2⟩ := h.2.2.2.1 he
      exact ⟨R, h1, left_trans hx hk hst hfa hb hkeys hlen hS hsm h2⟩,
    fun o he => by
      obtain ⟨R, h1, h3, h2⟩ := h.2.2.2.2 o he
      exact ⟨R, h1, h3, left_trans hx hk hst hfa hb hkeys hlen hS hsm h2⟩⟩

theorem block_zero (p : Prog) (S : List (String × Summary)) (A : Ann) : SpecBlock p S A 0 := by
  intro s ty c cs fr frs body Γ Rt lp tr cg b env' b' _ _ _ _ _ _ _ _ _ _ _ _ _ _
  show ErrS s ty c cs fr frs Rt false b' .halt s
  exact errS_halt

theorem block_step {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat} (hW : World p S A)
    (hT : SpecStmt p S A g) (hB : SpecBlock p S A g) : SpecBlock p S A (g + 1) := by
  intro s ty c cs fr frs body Γ Rt lp tr cg b env' b' hrun hne hE ht hc hgb hT' hR hO hm hset hlp htr hrc
  cases cg with
  | zero => exact (checkStmts_zero hc).elim
  | succ cg =>
  cases body with
  | nil =>
    obtain ⟨e, _⟩ := checkStmts_nil hc
    subst e
    show PostS s ty c cs fr frs c.env s
    exact ⟨ty, fr, Extends_refl s ty, by rw [FC_env_self c]; exact hrun.1, hrun.2.1, rfl, rfl, rfl, rfl,
      rfl, rfl, Keeps_refl s _⟩
  | cons st rest =>
    obtain ⟨e1, b1, h1, h2⟩ := checkStmts_cons hc
    -- the regions here recorded, as a point that may raise (B44)
    have hz : RaiseHere c (recd c.env.region b) := ⟨raises_recd _ _, fun h => (hO h).2.2⟩
    have hrc : RecOK c.meth c.O (recd c.env.region b) := hrc.recd (fun h => (hO h).2.2)
    have hgb : GoodB p S A (recd c.env.region b) := hgb
    have hm : (recd c.env.region b).method = c.meth := hm
    have hlp : lp = true → (recd c.env.region b).loops ≠ [] := hlp
    have htr : tr = true → (recd c.env.region b).tries ≠ [] := htr
    generalize recd c.env.region b = b at *
    simp only [typedStmts] at ht
    cases hst : typedStmt p.funcs Rt lp tr Γ st with
    | none => rw [hst] at ht; cases ht
    | some Γ1 =>
      rw [hst] at ht
      have hg1 := (g_checks cg).2.2.1 c.env st b e1 b1 h1
      have hg2 := (g_checks cg).2.1 e1 rest b1 env' b' h2
      have hgb1 : GoodB p S A b1 := hgb.grow hg1
      have hT1 : Within b1 c := hT'.back hg2
      have hR1 : RetLe b1.ret c.R := hg2.2.2.2.2.1.trans hR
      have hEnv := (env_checks p.funcs Rt lp tr cg).2.2 c.env Γ st Γ1 b e1 b1 hE
        (by rw [hgb.2.1]; exact hW.noEmpty) hgb.1 hst h1
      have hset1 : b1.setone = true → c.O = true := fun h => hset (hg2.2.2.2.2.2.1.2 h)
      have hs1 := hT s ty c cs fr frs st Γ Γ1 Rt lp tr cg b e1 b1 hrun hne hE hst h1 hgb hT1 hR1 hO hm hset1 hlp htr hrc hz
      obtain ⟨hO1, hrc1⟩ := (one_checks p.funcs Rt c.O c.meth cg).2.2.1 lp tr c.env Γ st Γ1 b e1 b1 hm hO hrc hE
        (by rw [hgb.2.1]; exact hW.noEmpty) hgb.1 hst hset1 h1
      have ht1 := (t_checks cg).2.2.1 c.env st b e1 b1 h1
      have ht2 := (t_checks cg).2.1 e1 rest b1 env' b' h2
      have hm1 : b1.method = c.meth := hg1.2.2.2.2.2.1.1.trans hm
      show (match EStateM.bind (step g st) (fun _ => runBlock g rest) s with
        | .ok _ s' => PostS s ty c cs fr frs env' s'
        | .error e s' => ErrS s ty c cs fr frs Rt false b' e s')
      unfold EStateM.bind
      cases hstep : step g st s with
      | error e s1 => rw [hstep] at hs1; exact errS_mono ht2 hs1
      | ok u s1 =>
        rw [hstep] at hs1
        simp only
        obtain ⟨ty1, fr1, x1, i1, f1, b1', k1, l1, st1, fu1, an1, ke1⟩ := hs1
        have hrun1 : Run p A s1 ty1 { c with env := e1 } cs fr1 frs :=
          ⟨i1, f1, fu1.trans hrun.2.2.1, an1.trans hrun.2.2.2⟩
        have hr := hB s1 ty1 { c with env := e1 } cs fr1 frs rest Γ1 Rt lp tr cg b1 env' b' hrun1
          (by intro e; rw [e] at l1; exact hne (List.eq_nil_of_length_eq_zero l1.symm)) hEnv.1 ht h2 hgb1
          hT' hR hO1 hm1 hset (fun h => top_ne ht1.1 (hlp h)) (fun h => top_ne ht1.2.1 (htr h)) hrc1
        cases hrb : runBlock g rest s1 with
        | ok u2 s2 =>
          rw [hrb] at hr
          exact PostS_trans x1 ke1 st1 ⟨fu1, an1⟩ b1' k1 l1 hr
        | error e s2 =>
          rw [hrb] at hr
          exact errS_trans x1 ke1 st1 ⟨fu1, an1⟩ b1' k1 l1 hEnv.2 (fun h => by cases h) (top_ge hrun.1 hrun.2.1) hr

end Cufet
