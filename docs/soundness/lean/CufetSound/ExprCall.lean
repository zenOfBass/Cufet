import CufetSound.Call
/-
Lemma 3 for a call written as a value: B8 lets it be made, B9 says what its result is.
-/
namespace Cufet

theorem mapM_lookup {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) :
    ∀ (args : List String), (∀ a, a ∈ args → ∃ v, lookupIn fr.scopes a = some v) →
      ∃ vs, lookupAll args s = .ok vs s ∧ vs.length = args.length ∧
        ∀ (i : Nat) (a : String), args[i]? = some a → ∃ v, vs[i]? = some v ∧ lookupIn fr.scopes a = some v
  | [], _ => ⟨[], rfl, rfl, fun i a h => by simp at h⟩
  | a :: rest, h => by
    obtain ⟨v, hv⟩ := h a List.mem_cons_self
    obtain ⟨vs, hm, hl, hi⟩ := mapM_lookup hfr rest (fun b hb => h b (List.mem_cons_of_mem _ hb))
    refine ⟨v :: vs, ?_, by simp [hl], ?_⟩
    · show EStateM.bind (lookup a) (fun v => EStateM.bind (lookupAll rest) (fun vs => pure (v :: vs))) s = _
      unfold EStateM.bind
      rw [lookup_run hfr hv]
      simp only
      rw [hm]
      rfl
    · intro i b hb
      cases i with
      | zero => simp at hb; subst hb; exact ⟨v, rfl, hv⟩
      | succ i => simpa using hi i b (by simpa using hb)

/-- B9 for a result no deeper than one of the parameters in `ps`: the join of their regions,
weakened, is true of it. -/
theorem joinArgs_claim {s : St} {base : Nat} {args0 : List Val} (ha : ArgsOK s base args0) {env : Env}
    {args : List String} {v : Val} :
    ∀ (ps : List Nat) (out : Option Reg), joinArgs env args ps = some out →
      (∃ i, i ∈ ps ∧ ∃ a, args[i]? = some a ∧ claim s base args0 ((env.region.lookup a).map Reg.weaken) v) →
      claim s base args0 out v
  | [], _, _, ⟨i, hi, _⟩ => by simp at hi
  | i0 :: is, out, h, ⟨i, hi, a, ha', hc⟩ => by
    simp only [joinArgs] at h
    cases ha0 : args[i0]? with
    | none => rw [ha0] at h; cases h
    | some a0 =>
      rw [ha0] at h
      cases hr : joinArgs env args is with
      | none => rw [hr] at h; cases h
      | some rest =>
        rw [hr] at h
        have h2 : some (join ((env.region.lookup a0).map Reg.weaken) rest) = some out := h
        cases h2
        rcases List.mem_cons.mp hi with e | e
        · subst e
          rw [ha0] at ha'; cases ha'
          exact claim_join ha _ _ (Or.inl hc)
        · exact claim_join ha _ _ (Or.inr (joinArgs_claim ha is rest hr ⟨i, e, a, ha', hc⟩))

theorem argsTyped_len {Γ : Ctx} {ps : List (String × Ty)} {args : List String}
    (h : argsTyped Γ ps args = true) : ps.length = args.length := by
  unfold argsTyped at h; simp only [Bool.and_eq_true, beq_iff_eq] at h; exact h.1

theorem argsOK_of_frameOK {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) : ArgsOK s fr.base c.args := by
  intro i w hw j hj; obtain ⟨l, hl, hle, _⟩ := hf.2.2.2.2.2 i w hw j hj; exact ⟨l, hl, hle⟩

theorem claim_mono {s : St} {base : Nat} {args : List Val} {v w : Val} (h : ∀ j, j ∈ refs v → j ∈ refs w) :
    ∀ r, claim s base args r w → claim s base args r v
  | none, hc => by
    simp only [claim] at hc ⊢
    cases hv : refs v with
    | nil => rfl
    | cons j _ => have := h j (by rw [hv]; simp); rw [hc] at this; cases this
  | some (.E k), hc => fun j hj => hc j (h j hj)
  | some (.M k), hc => fun j hj => hc j (h j hj)
  | some (.A i), hc => fun j hj => hc j (h j hj)
  | some (.B ps), hc => fun j hj => hc j (h j hj)

theorem claim_pointwise {s : St} {base : Nat} {args : List Val} {v : Val} {r : Reg}
    (h : ∀ j, j ∈ refs v → claim s base args (some r) (.obj j)) : claim s base args (some r) v := by
  cases r with
  | E k => intro j hj; exact h j hj j (by simp [refs])
  | M k => intro j hj; exact h j hj j (by simp [refs])
  | A i => intro j hj; exact h j hj j (by simp [refs])
  | B ps => intro j hj; exact h j hj j (by simp [refs])

/-- B8 for a call's arguments: each name's value, typed by its parameter, alive no deeper than the
top, and on top where the callee stores into it. -/
theorem call_args {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hi : Inv s ty (c :: cs)) (hfr : s.frames = fr :: frs) {Γ : Ctx} (hE : EnvOK c.env Γ)
    {fn : Func} {sm : Summary} {args : List String} (hat : argsTyped Γ fn.params args = true)
    {env1 : Env} (henv1 : env1.d = c.env.d ∧ ∀ a r, env1.region.lookup a = some r → (∀ k, r ≠ .M k) →
      c.env.region.lookup a = some r)
    {b b' : BSt} (hcm : checkMut env1 args sm.stores b = .ok ((), b')) (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    ∃ vs, lookupAll args s = .ok vs s ∧ vs.length = fn.params.length ∧
      (∀ (i : Nat) (a : String), args[i]? = some a → ∃ v, vs[i]? = some v ∧ lookupIn fr.scopes a = some v) ∧
      ∀ i v, vs[i]? = some v → (∃ q, fn.params[i]? = some q ∧ valOK s ty q.2 v) ∧
        ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ s.stack.size - 1 ∧
          (i ∈ sm.stores → l = s.stack.size - 1) := by
  have hf := (frameOK_of_inv hi hfr).1
  have hd := hf.1
  have hnames : ∀ a, a ∈ args → ∃ q : Ty, c.env.types.lookup a = some q := by
    intro a ha
    obtain ⟨i, hi', e⟩ := List.mem_iff_getElem.mp ha
    obtain ⟨q, _, hq⟩ := argsTyped_mem hat i a (by rw [← e]; simp [hi'])
    exact ⟨q.2, by rw [← hE.1 a]; exact hq⟩
  obtain ⟨vs, hvs, hlen, hvi⟩ := mapM_lookup hfr args (fun a ha => by
    obtain ⟨q, hq⟩ := hnames a ha
    obtain ⟨v, hv, _⟩ := name_facts hf hq
    exact ⟨v, hv⟩)
  refine ⟨vs, hvs, by rw [hlen, argsTyped_len hat], hvi, ?_⟩
  intro i v hv
  have hia : i < args.length := by
    have := (List.getElem?_eq_some_iff.mp hv).1; omega
  obtain ⟨a, ha⟩ : ∃ a, args[i]? = some a := ⟨args[i], by simp [hia]⟩
  obtain ⟨v', hv', hl'⟩ := hvi i a ha
  rw [hv] at hv'; cases hv'
  obtain ⟨q, hq, hΓ⟩ := argsTyped_mem hat i a ha
  have hty : c.env.types.lookup a = some q.2 := by rw [← hE.1 a]; exact hΓ
  obtain ⟨v2, hv2, hval, hb, hcl⟩ := name_facts hf hty
  rw [hl'] at hv2; cases hv2
  refine ⟨⟨q, hq, hval⟩, fun j hj => ?_⟩
  obtain ⟨l, hl, hle⟩ := hb j hj
  refine ⟨l, hl, hle, fun his => ?_⟩
  obtain ⟨a', ha', hcase⟩ := checkMut_ok sm.stores b b' hcm i his
  rw [ha] at ha'; cases ha'
  rcases hcase with he | ⟨jj, hA, hd0, hjj⟩
  · rw [henv1.2 a _ he (fun k h => by cases h), henv1.1] at hcl
    have := hcl j hj; rw [hl] at this
    have := Option.some.inj this; omega
  · rw [henv1.2 a _ hA (fun k h => by cases h)] at hcl
    rw [henv1.1] at hd0
    obtain ⟨w, hw, hjw⟩ := hcl j hj
    obtain ⟨l2, hl2, _, hT2⟩ := hf.2.2.2.2.2 jj w hw j hjw
    have e2 : l2 = l := Option.some.inj (hl2.symm.trans hl)
    have := hT2 (hT jj hjj)
    omega

theorem evalE_call {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}
    (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame}
    {frs : List Frame} {f : String} {args : List String} {Γ : Ctx} {et : ETy} {b b' : BSt} {r : Option Reg}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ) (ht : typeE p.funcs Γ (.call f args) = some et)
    (hr : regionE c.env (.call f args) b = .ok (r, b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    match evalE (g + 1) (.call f args) s with
    | .ok v s' => PostE s ty c cs r et v s'
    | .error e s' => ErrE e s' := by
  obtain ⟨hi, hfr, hfu, han⟩ := hrun
  obtain ⟨fn, sm, hfn, hsm, hcm, hres⟩ := callB_ok hr
  rw [hgb.1] at hfn
  rw [hgb.2.1] at hsm
  -- the typing of the call
  simp only [typeE] at ht
  rw [hfn] at ht
  simp only [Option.bind_eq_bind, Option.bind_some] at ht
  have hat2 : (!isMethod fn.name && argsTyped Γ fn.params args) = true := by
    revert ht; cases (!isMethod fn.name && argsTyped Γ fn.params args) <;> simp
  simp only [hat2, ↓reduceIte] at ht
  have hat : argsTyped Γ fn.params args = true := by simp at hat2; exact hat2.2
  obtain ⟨t, hret, het⟩ := Option.map_eq_some_iff.mp ht
  subst het
  have hf := (frameOK_of_inv hi hfr).1
  have hd := hf.1
  obtain ⟨vs, hvs, hlen', hvi, hargs⟩ := call_args hi hfr hE hat ⟨rfl, fun _ _ h _ => h⟩ hcm hT
  have hrun' : evalE (g + 1) (.call f args) s = (callF g f vs >>= fun r => pure r.1) s := by
    show (lookupAll args >>= fun vs => callF g f vs >>= fun r => pure r.1) s = _
    rw [bind_ok_run hvs]
  rw [hrun']
  have hcall := hC s ty c cs fr frs f fn sm vs ⟨hi, hfr, hfu, han⟩ hfn hsm hlen' hargs
  cases hcf : callF g f vs s with
  | error e s' => rw [bind_err_run hcf]; rw [hcf] at hcall; exact hcall
  | ok rv s' =>
    rw [bind_ok_run hcf]; rw [hcf] at hcall
    show PostE s ty c cs r t.e rv.1 s'
    obtain ⟨ty', hx, hi', hf', hst', hfu', han', hk', hval', hrc, _⟩ := hcall
    have hfr' : s'.frames = fr :: frs := by rw [hf', hfr]
    have hfo := (frameOK_of_inv hi' hfr').1
    have htop : s'.stack.size - 1 = s.stack.size - 1 := by rw [hst']
    have hargs' : ArgsOK s' fr.base c.args := argsOK_of_frameOK hfo
    -- the value each argument name holds now is what was passed
    have hnow : ∀ (i : Nat) (a : String) (w : Val), args[i]? = some a → vs[i]? = some w →
        ∃ q, c.env.types.lookup a = some q ∧ lookupIn fr.scopes a = some w ∧
          claim s' fr.base c.args (c.env.region.lookup a) w ∧
          ∀ j, j ∈ refs w → ∃ l, objLev s' j = some l ∧ l ≤ s'.stack.size - 1 := by
      intro i a w ha hw
      obtain ⟨v', hv', hl'⟩ := hvi i a ha
      rw [hw] at hv'; cases hv'
      obtain ⟨q, _, hΓ⟩ := argsTyped_mem hat i a ha
      have hty : c.env.types.lookup a = some q.2 := by rw [← hE.1 a]; exact hΓ
      obtain ⟨v2, hv2, _, hb2, hc2⟩ := name_facts hfo hty
      rw [hl'] at hv2; cases hv2
      exact ⟨q.2, hty, hl', hc2, hb2⟩
    have hargOf : ∀ (i : Nat) (w : Val), vs[i]? = some w → ∃ a : String, args[i]? = some a := by
      intro i w hw
      have hia : i < args.length := by
        have := (List.getElem?_eq_some_iff.mp hw).1
        rw [hlen', argsTyped_len hat] at this; exact this
      exact ⟨args[i], by simp [hia]⟩
    have hvsArgs : ArgsOK s' (s.stack.size - 1) vs := by
      intro i w hw j hj
      obtain ⟨a, ha⟩ := hargOf i w hw
      obtain ⟨_, _, _, _, hb⟩ := hnow i a w ha hw
      obtain ⟨l, hl, hle⟩ := hb j hj
      exact ⟨l, hl, by omega⟩
    have hlive : Live s' rv.1 := by
      intro j hj; exact retClaim_live hvsArgs sm.ret hrc j hj
    refine ⟨ty', hx, hi', hf', hst', hfu', han', hk', ?_, valE_of_valOK t (hval' t hret), hlive⟩
    intro fr0 frs0 e0
    rw [hfr] at e0; cases e0
    unfold callRes at hres
    rw [hret] at hres
    dsimp only at hres
    cases hR : sm.ret with
    | none =>
      rw [hR] at hres hrc; cases hres
      exact claim_noObj hrc _
    | some R =>
      rw [hR] at hres hrc
      cases R with
      | fresh =>
        cases hres
        intro j hj
        rw [retClaim_arrived_fresh htop hrc j hj, ← hd]
      | m0 =>
        cases hres
        intro j hj
        obtain ⟨l, hl, hle⟩ := retClaim_arrived_le htop hrc j hj
        exact ⟨l, hl, by omega⟩
      | reg x =>
        cases x with
        | E k =>
          cases hres
          intro j hj
          obtain ⟨l, hl, hle⟩ := retClaim_arrived_le htop hrc j hj
          exact ⟨l, hl, by omega⟩
        | M k =>
          cases hres
          intro j hj
          obtain ⟨l, hl, hle⟩ := retClaim_arrived_le htop hrc j hj
          exact ⟨l, hl, by omega⟩
        | A i =>
          obtain ⟨a, ha, e⟩ := Option.map_eq_some_iff.mp hres
          subst e
          cases hvsi : vs[i]? with
          | none =>
            apply claim_noObj
            cases hv : refs rv.1 with
            | nil => rfl
            | cons j _ =>
              obtain ⟨w, hw, _⟩ := hrc j (by rw [hv]; simp)
              rw [hvsi] at hw; cases hw
          | some w =>
            obtain ⟨_, _, _, hc2, _⟩ := hnow i a w ha hvsi
            apply claim_mono _ _ hc2
            intro j hj
            obtain ⟨w', hw', hjw⟩ := hrc j hj
            rw [hvsi] at hw'; cases hw'; exact hjw
        | B ps =>
          -- each series the result leads to is no deeper than one an argument in `ps` leads to
          have hpt : ∀ j, j ∈ refs rv.1 → claim s' fr.base c.args r (.obj j) := by
            intro j hj
            obtain ⟨i, hi2, w, j', hw, hj', l, l', hl, hl', hle⟩ := hrc j hj
            obtain ⟨a, ha⟩ := hargOf i w hw
            obtain ⟨_, _, _, hc2, _⟩ := hnow i a w ha hw
            apply joinArgs_claim hargs' ps r hres
            refine ⟨i, hi2, a, ha, ?_⟩
            cases hra : c.env.region.lookup a with
            | none => rw [hra] at hc2; simp only [claim] at hc2; rw [hc2] at hj'; cases hj'
            | some ra =>
              rw [hra] at hc2
              exact claim_below hj' hl' (fun jj hjj => by simp [refs] at hjj; subst hjj; exact ⟨l, hl, hle⟩) ra hc2
          cases hrr : r with
          | none =>
            apply claim_noObj
            cases hv : refs rv.1 with
            | nil => rfl
            | cons j _ =>
              have := hpt j (by rw [hv]; simp)
              rw [hrr] at this; simp [claim, refs] at this
          | some r0 =>
            apply claim_pointwise
            intro j hj; have := hpt j hj; rw [hrr] at this; exact this

theorem pure_ok_inv {α : Type} {a a' : α} {b b' : BSt} (h : (pure a : CM α) b = .ok (a', b')) : a' = a ∧ b' = b := by
  rw [pure_run] at h; cases h; exact ⟨rfl, rfl⟩

theorem expr_zero (p : Prog) (S : List (String × Summary)) (A : Ann) : SpecExpr p S A 0 := by
  intro s ty c cs fr frs e Γ et r b b' _ _ _ _ _ _
  show ErrE .halt s
  exact ⟨by simp, by simp⟩

/-- An object made around a value: it leads where the value does. -/
theorem postE_wrap {s s1 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {r : Option Reg} {v : Val}
    {et et' : ETy} (hty : ∀ ty' (s' : St), ValE s' ty' et v → ValE s' ty' et' (.box v))
    (h : PostE s ty c cs r et v s1) : PostE s ty c cs r et' (.box v) s1 := by
  obtain ⟨ty1, hx, hi, hf, hs, hfu, han, hk, hcl, hve, hl⟩ := h
  exact ⟨ty1, hx, hi, hf, hs, hfu, han, hk,
    fun fr frs e => claim_mono (v := .box v) (w := v) (fun _ h => h) r (hcl fr frs e), hty _ _ hve, hl⟩

theorem postE_wrapC {s s1 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {r : Option Reg} {v : Val}
    {et et' : ETy} (hty : ∀ ty' (s' : St), ValE s' ty' et v → ValE s' ty' et' (.crate v))
    (h : PostE s ty c cs r et v s1) : PostE s ty c cs r et' (.crate v) s1 := by
  obtain ⟨ty1, hx, hi, hf, hs, hfu, han, hk, hcl, hve, hl⟩ := h
  exact ⟨ty1, hx, hi, hf, hs, hfu, han, hk,
    fun fr frs e => claim_mono (v := .crate v) (w := v) (fun _ h => h) r (hcl fr frs e), hty _ _ hve, hl⟩

theorem expr_step {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}
    (hX : SpecExpr p S A g) (hC : SpecCall p S A g) : SpecExpr p S A (g + 1) := by
  intro s ty c cs fr frs e Γ et r b b' hrun hE ht hr hgb hT
  have hi := hrun.1
  have hfr := hrun.2.1
  cases e with
  | num =>
    obtain ⟨e1, _⟩ := pure_ok_inv (a := (none : Option Reg)) hr
    subst e1
    simp only [typeE, Option.some.injEq] at ht; subst ht
    rw [(evalE_num (g := g) hi).1]
    exact (evalE_num (g := g) hi).2
  | var x =>
    obtain ⟨e1, _⟩ := regionOf_ok hr
    subst e1
    simp only [typeE, Option.map_eq_some_iff] at ht
    obtain ⟨t, hΓ, het⟩ := ht
    subst het
    have hty : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓ
    obtain ⟨v, hv, hpost⟩ := evalE_var (g := g) hi hfr hty
    rw [hv]; exact hpost
  | new t =>
    obtain ⟨e1, _⟩ := pure_ok_inv (a := (some (Reg.E c.env.d) : Option Reg)) hr
    subst e1
    have hlt : leadTy t = t ∧ et = t.e := by
      simp only [typeE] at ht
      cases t <;> simp at ht <;> (try subst ht) <;> exact ⟨rfl, rfl⟩
    obtain ⟨hlt, het⟩ := hlt
    subst het
    rw [(evalE_new (g := g) hi hfr t hlt).1]
    exact (evalE_new (g := g) hi hfr t hlt).2
  | item x =>
    have hΓ : ∃ t, Γ.lookup x = some t ∧ elemOf t = some et := by
      change (match Γ.lookup x with
        | some .SS => some ETy.S
        | some .S => some ETy.N
        | some .SB => some ETy.B
        | _ => none) = some et at ht
      cases hg : Γ.lookup x with
      | none => rw [hg] at ht; cases ht
      | some t => rw [hg] at ht; cases t <;> simp at ht <;> exact ⟨_, rfl, by simp [elemOf, ht]⟩
    obtain ⟨t, hΓx, het⟩ := hΓ
    have hty : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓx
    have hreg := hE.2.2.1 x (by rw [hty]; rfl)
    have hrr : r = itemReg t (c.env.region.lookup x) := by
      rw [regionE_item] at hr; cases hr
      cases t <;> simp [hty, itemReg, elemOf] at het ⊢
    subst hrr
    exact evalE_item (g := g) hi hfr hty het hreg
  | call f args => exact evalE_call hC hrun hE ht hr hgb hT
  | newbox e =>
    have ht' : typeE p.funcs Γ e = some .S ∧ et = .B := by
      simp only [typeE] at ht
      split at ht
      · rename_i h1; cases ht; exact ⟨by simpa using h1, rfl⟩
      · cases ht
    obtain ⟨ht', het⟩ := ht'
    subst het
    have hspec := hX s ty c cs fr frs e Γ .S r b b' hrun hE ht' hr hgb hT
    show (match (evalE g e >>= fun v => pure (Val.box v)) s with
      | .ok v s' => PostE s ty c cs r .B v s'
      | .error e s' => ErrE e s')
    cases hv : evalE g e s with
    | ok v s1 =>
      rw [bind_ok_run hv]; rw [hv] at hspec
      exact postE_wrap (fun _ _ h => h) hspec
    | error e1 s1 => rw [bind_err_run hv]; rw [hv] at hspec; exact hspec
  | newcrate e =>
    have ht' : typeE p.funcs Γ e = some .B ∧ et = .C := by
      simp only [typeE] at ht
      split at ht
      · rename_i h1; cases ht; exact ⟨by simpa using h1, rfl⟩
      · cases ht
    obtain ⟨ht', het⟩ := ht'
    subst het
    have hspec := hX s ty c cs fr frs e Γ .B r b b' hrun hE ht' hr hgb hT
    show (match (evalE g e >>= fun v => pure (Val.crate v)) s with
      | .ok v s' => PostE s ty c cs r .C v s'
      | .error e s' => ErrE e s')
    cases hv : evalE g e s with
    | ok v s1 =>
      rw [bind_ok_run hv]; rw [hv] at hspec
      exact postE_wrapC (fun _ _ h => h) hspec
    | error e1 s1 => rw [bind_err_run hv]; rw [hv] at hspec; exact hspec
  | field x =>
    have ht' : Γ.lookup x = some .B ∧ et = .S := by
      simp only [typeE] at ht
      split at ht
      · rename_i h1; cases ht; exact ⟨by simpa using h1, rfl⟩
      · cases ht
    obtain ⟨hΓx, het⟩ := ht'
    subst het
    have e1 : (regionE c.env (.field x) : CM (Option Reg)) b = .ok (c.env.region.lookup x, b) := rfl
    rw [e1] at hr; cases hr
    have hty : c.env.types.lookup x = some .B := by rw [← hE.1 x]; exact hΓx
    obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
    obtain ⟨w, hw, hval, hb, hcl⟩ := name_facts hf hty
    show (match (lookup x >>= fun w => match w with
        | .box v => pure v
        | _ => throw .halt) s with
      | .ok v s' => PostE s ty c cs _ .S v s'
      | .error e s' => ErrE e s')
    rw [bind_ok_run (lookup_run hfr hw)]
    cases w with
    | box v =>
      exact postE_same hi (fun fr' frs' e => by
        rw [hfr] at e; cases e; exact claim_mono (v := v) (w := .box v) (fun _ h => h) _ hcl) hval (live_of_bound hb)
    | none => exact ⟨by simp, by simp⟩
    | num => exact ⟨by simp, by simp⟩
    | obj _ => exact ⟨by simp, by simp⟩
    | crate _ => exact ⟨by simp, by simp⟩
  | inner x =>
    have ht' : Γ.lookup x = some .C ∧ et = .B := by
      simp only [typeE] at ht
      split at ht
      · rename_i h1; cases ht; exact ⟨by simpa using h1, rfl⟩
      · cases ht
    obtain ⟨hΓx, het⟩ := ht'
    subst het
    have e1 : (regionE c.env (.inner x) : CM (Option Reg)) b = .ok (c.env.region.lookup x, b) := rfl
    rw [e1] at hr; cases hr
    have hty : c.env.types.lookup x = some .C := by rw [← hE.1 x]; exact hΓx
    obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
    obtain ⟨w, hw, hval, hb, hcl⟩ := name_facts hf hty
    show (match (lookup x >>= fun w => match w with
        | .crate v => pure v
        | _ => throw .halt) s with
      | .ok v s' => PostE s ty c cs _ .B v s'
      | .error e s' => ErrE e s')
    rw [bind_ok_run (lookup_run hfr hw)]
    cases w with
    | crate v =>
      exact postE_same hi (fun fr' frs' e => by
        rw [hfr] at e; cases e; exact claim_mono (v := v) (w := .crate v) (fun _ h => h) _ hcl) hval (live_of_bound hb)
    | none => exact ⟨by simp, by simp⟩
    | num => exact ⟨by simp, by simp⟩
    | obj _ => exact ⟨by simp, by simp⟩
    | box _ => exact ⟨by simp, by simp⟩

end Cufet
