import CufetStage.Call
/-
Lemma 3 for a call written as a value: B8 lets it be made, B9 says what its result is.
-/
namespace Cufet

variable [Cert]

omit [Cert] in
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

/-- Where a value is, by a region it may not have. -/
def placeO (s : St) (base : Nat) (args : List Val) : Option Reg → Val → Prop
  | none, v => refs v = []
  | some r, v => place s base args r v

theorem placeO_of_claim {s : St} {base : Nat} {args : List Val} {v : Val} :
    ∀ r, claim s base args r v → placeO s base args r v
  | none, h => h.2
  | some _, h => h.1

omit [Cert] in
theorem place_noObjO {s : St} {base : Nat} {args : List Val} {v : Val} (h : refs v = []) : ∀ r, placeO s base args r v
  | none => h
  | some r => place_noObj h r

omit [Cert] in
theorem place_mono {s : St} {base : Nat} {args : List Val} {v w : Val} (h : ∀ j, j ∈ refs v → j ∈ refs w) :
    ∀ r, place s base args r w → place s base args r v
  | .E _, hc => fun j hj => hc j (h j hj)
  | .M _, hc => fun j hj => hc j (h j hj)
  | .A _, hc => fun j hj => hc j (h j hj)
  | .B _, hc => fun j hj => hc j (h j hj)
  | .F _ _ _ b _, hc => place_mono h b hc

omit [Cert] in
theorem refs_nil_mono {v w : Val} (h : ∀ j, j ∈ refs v → j ∈ refs w) (hw : refs w = []) : refs v = [] := by
  cases hv : refs v with
  | nil => rfl
  | cons j _ => have := h j (by rw [hv]; simp); rw [hw] at this; cases this

omit [Cert] in
theorem placeO_mono {s : St} {base : Nat} {args : List Val} {v w : Val} (h : ∀ j, j ∈ refs v → j ∈ refs w) :
    ∀ r, placeO s base args r w → placeO s base args r v
  | none, hc => refs_nil_mono h hc
  | some r, hc => place_mono h r hc

omit [Cert] in
theorem place_joinR {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Reg) (h : place s base args a v ∨ place s base args b v) : place s base args (joinR a b) v := by
  unfold joinR
  by_cases e : a = b
  · subst e; simp only [↓reduceIte]; rcases h with h | h <;> exact h
  · simp only [e, ↓reduceIte]
    split
    · exact place_joinB ha _ _ h
    · exact place_joinP ha _ _ h
    · exact place_joinP ha _ _ h
    · exact place_joinP ha _ _ h

omit [Cert] in
theorem placeO_join {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (a b : Option Reg) (h : placeO s base args a v ∨ placeO s base args b v) : placeO s base args (join a b) v := by
  cases a with
  | none =>
    cases b with
    | none => rcases h with h | h <;> exact h
    | some b => rcases h with h | h
                · exact place_noObj h b
                · exact h
  | some a =>
    cases b with
    | none => rcases h with h | h
              · exact h
              · exact place_noObj h a
    | some b => exact place_joinR ha a b h

omit [Cert] in
theorem place_place {s : St} {base : Nat} {args : List Val} {v : Val} (r : Reg) (h : place s base args r v) :
    place s base args r.place v := by
  cases r with
  | F a sp ps b =>
    show place s base args (if b = .B [] then .M 0 else b) v
    by_cases e : b = .B []
    · simp only [e, ↓reduceIte]
      exact place_noObj (place_nil (base := base) (args := args) (by have h' : place s base args b v := h; rw [e] at h'; exact h')) _
    · simp only [e, ↓reduceIte]; exact h
  | E _ => exact h
  | M _ => exact h
  | A _ => exact h
  | B _ => exact h

omit [Cert] in
/-- B9 for a result no deeper than one of the parameters in `ps`: the join of their regions,
weakened, is true of where it is. -/
theorem joinArgs_claim {s : St} {base : Nat} {args0 : List Val} (ha : ArgsOK s base args0) {env : Env}
    {args : List String} {v : Val} :
    ∀ (ps : List Nat) (out : Option Reg), joinArgs env args ps = some out →
      (∃ i, i ∈ ps ∧ ∃ a, args[i]? = some a ∧ placeO s base args0 ((env.region.lookup a).map fun r => r.place.weaken) v) →
      placeO s base args0 out v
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
        have h2 : some (join ((env.region.lookup a0).map fun r => r.place.weaken) rest) = some out := h
        cases h2
        rcases List.mem_cons.mp hi with e | e
        · subst e
          rw [ha0] at ha'; cases ha'
          exact placeO_join ha _ _ (Or.inl hc)
        · exact placeO_join ha _ _ (Or.inr (joinArgs_claim ha is rest hr ⟨i, e, a, ha', hc⟩))

omit [Cert] in
theorem argsTyped_len {Γ : Ctx} {ps : List (String × Ty)} {args : List String}
    (h : argsTyped Γ ps args = true) : ps.length = args.length := by
  unfold argsTyped at h; simp only [Bool.and_eq_true, beq_iff_eq] at h; exact h.1

theorem argsOK_of_frameOK {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) : ArgsOK s fr.base c.args := by
  intro i w hw j hj; obtain ⟨l, hl, hle, _⟩ := hf.2.2.2.2.2.1 i w hw j hj; exact ⟨l, hl, hle⟩

theorem claim_mono {s : St} {base : Nat} {args : List Val} {v w : Val} (hp : plainV v)
    (h : ∀ j, j ∈ refs v → j ∈ refs w) : ∀ r, claim s base args r w → claim s base args r v
  | none, hc => ⟨hp, refs_nil_mono h hc.2⟩
  | some r, hc => ⟨place_mono h r hc.1, kind_plain hp r⟩

omit [Cert] in
theorem placeO_pointwise {s : St} {base : Nat} {args : List Val} {v : Val} {r : Reg}
    (h : ∀ j, j ∈ refs v → place s base args r (.obj j)) : place s base args r v := by
  induction r with
  | E k => intro j hj; exact h j hj j (by simp [refs])
  | M k => intro j hj; exact h j hj j (by simp [refs])
  | A i => intro j hj; exact h j hj j (by simp [refs])
  | B ps => intro j hj; exact h j hj j (by simp [refs])
  | F _ _ _ b _ ih => exact ih h

/-- What the checker let a call or a cast store into is on top. -/
theorem here_top {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {r : Reg} {b : BSt} (hh : Here c.env (some r) b) (hT : Within b c) {v : Val} (hc : place s fr.base c.args r v) :
    ∀ j, j ∈ refs v → objLev s j = some top := by
  intro j hj
  have hd := hf.1
  rcases hh with e | ⟨i, e, hd0, hi⟩
  · cases e; rw [← hd]; exact hc j hj
  · cases e
    obtain ⟨w, hw, hjw⟩ := hc j hj
    obtain ⟨l, hl, _, hT2⟩ := hf.2.2.2.2.2.1 i w hw j hjw
    rw [hl, hT2 (hT.1 i hi)]; congr 1; omega

/-- A parameter cast or handed on here keeps to its duty: what it stores into is on top (W9). -/
theorem par_sto {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {ps : List Nat} {b : BSt} (hps : 0 < c.env.d → ∀ i, i ∈ ps → i ∈ b.deep) (hcs : ∀ i, i ∈ ps → i ∈ b.casts)
    (hW : Within b c) {v : Val} (h : IsPar c.args ps v) : Sto (AtLev s top) (fun _ => False) v := by
  obtain ⟨i, hi, hv⟩ := h
  obtain ⟨h1, h2⟩ := hf.2.2.2.2.2.2 i v hv
  have hd := hf.1
  by_cases hd0 : 0 < c.env.d
  · exact sto_kept v (h2 (hW.2.1 i (hps hd0 i hi)))
  · have e : top = fr.base := by omega
    rw [e]; exact h1 (hW.2.2 i (hcs i hi))

/-- What the checker judged of a region's spots, of a value one of them is true of. -/
theorem spot_top {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {sp : List Spot} {b : BSt} (hsp : ∀ p, p ∈ sp → Here c.env p.reg b) (hW : Within b c) {w : Val}
    (h : AtSpot s fr.base c.args sp w) : AtLev s top w := by
  obtain ⟨p, hp, hq⟩ := h
  have hh := hsp p hp
  cases p with
  | here n => exact here_top hf hh hW hq
  | par n => exact here_top hf hh hW hq
  | lost => rcases hh with h | ⟨_, h, _⟩ <;> cases h

omit [Cert] in
theorem not_lost {env : Env} {sp : List Spot} {b : BSt} (hsp : ∀ p, p ∈ sp → Here env p.reg b) : .lost ∉ sp := by
  intro h
  rcases hsp _ h with h | ⟨_, h, _⟩ <;> cases h

/-- W8 and W9 where a function value is cast, its stores judged there (B24, B42): by what its summary says,
each is on top, and what it gives back is as its region says. -/
theorem fn_judged {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {ar : Bool} {sp : List Spot} {ps : List Nat} {base : Reg} {res : List Piece} {caps : List (String × Ty)} {body : List Stmt}
    {env : Val} {vs : List Val}
    (hc : claim s fr.base c.args (some (.F ar sp ps base res)) (.clo caps body env (mkCaps vs)))
    {b : BSt} (hsp : ∀ p, p ∈ sp → Here c.env p.reg b) (hps : 0 < c.env.d → ∀ i, i ∈ ps → i ∈ b.deep)
    (hcs : ∀ i, i ∈ ps → i ∈ b.casts) (hW : Within b c) :
    ∃ sm, Cert.ok caps body sm ∧ (0 ∈ sm.stores → ar = true) ∧
      StoV (AtLev s top) (fun _ => False) sm 0 (mkCaps vs) ∧ ResOK s fr.base c.args res sm.ret vs := by
  rcases hc.2 with h | ⟨caps', body', env', vs', sm, e, hT, hk⟩
  · exact h.elim
  · injection e with e1 e2 e3 e4
    subst e1; subst e2; subst e3
    have e5 : vs' = vs := by rw [← capsOf_mkCaps vs', ← e4, capsOf_mkCaps]
    subst e5
    rcases hk with h | ⟨har, hp, hany⟩ | ⟨h0, hs, hr⟩
    · exact absurd h (not_lost hsp)
    · have h := par_sto hf hps hcs hW hp
      unfold Sto at h
      rcases h with h | ⟨sm', hok, h⟩
      · exact h.elim
      · exact ⟨sm', hok, fun _ => har, h, Or.inl hany⟩
    · exact ⟨sm, hT, h0, stoV_mono sm _ 0 (fun w _ h => spot_top hf hsp hW h)
        (fun w _ h => par_sto hf hps hcs hW h) hs, hr⟩

/-- The same where one is handed on (B26). -/
theorem fn_handed {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {ar : Bool} {sp : List Spot} {ps : List Nat} {base : Reg} {res : List Piece} {v : Val} (hv : valOK s ty .F v)
    (hc : claim s fr.base c.args (some (.F ar sp ps base res)) v)
    {b : BSt} (hsp : ∀ p, p ∈ sp → Here c.env p.reg b) (hps : 0 < c.env.d → ∀ i, i ∈ ps → i ∈ b.deep)
    (hcs : ∀ i, i ∈ ps → i ∈ b.casts) (hW : Within b c) : Sto (AtLev s top) (fun _ => False) v := by
  rcases hv with h | h
  · exact sto_plain h.1
  · obtain ⟨caps, body, env, vs, e, _⟩ := cloV_iff.mp h
    subst e
    obtain ⟨sm, hok, _, h, _⟩ := fn_judged hf hc hsp hps hcs hW
    unfold Sto
    exact Or.inr ⟨sm, hok, h⟩

/-- B25: a function value let go of stores into nothing it captured. -/
theorem fn_let_go {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {ar : Bool} {ps : List Nat} {base : Reg} {res : List Piece} {v : Val}
    (hc : claim s fr.base c.args (some (.F ar [] ps base res)) v) {b : BSt} (hps : ∀ i, i ∈ ps → i ∈ b.deep)
    (hW : Within b c) : Kept v := by
  have par : ∀ w, IsPar c.args ps w → Kept w := fun w ⟨i, hi, hw⟩ => (hf.2.2.2.2.2.2 i w hw).2 (hW.2.1 i (hps i hi))
  rcases hc.2 with h | ⟨caps, body, env, vs, sm, e, hT, hk⟩
  · exact kept_plain h
  · rcases hk with h | ⟨_, hp, _⟩ | ⟨_, hs, _⟩
    · cases h
    · exact par v hp
    · subst e
      apply kept_sto
      unfold Sto
      exact Or.inr ⟨sm, hT, stoV_mono sm _ 0 (fun w _ ⟨_, h, _⟩ => by cases h) (fun w _ h => sto_kept w (par w h)) hs⟩

/-- B8 for a call's arguments: each name's value, typed by its parameter, alive no deeper than the
top, and on top where the callee stores into it. -/
theorem call_args {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hi : Inv s ty (c :: cs)) (hfr : s.frames = fr :: frs) {Γ : Ctx} (hE : EnvOK c.env Γ)
    {fn : Func} {sm : Summary} {args : List String} (hat : argsTyped Γ fn.params args = true)
    {env1 : Env} (henv1 : env1.d = c.env.d ∧ ∀ a r, env1.region.lookup a = some r → (∀ k, r ≠ .M k) →
      c.env.region.lookup a = some r)
    {bs bh b b' : BSt} (hho : handOver c.env sm.deep 0 fn.params args bs = .ok ((), bh)) (hgh : Grows bh b')
    (hcm : checkMut env1 args sm.stores b = .ok ((), b')) (hT : Within b' c) :
    ∃ vs, lookupAll args s = .ok vs s ∧
      (∀ (i : Nat) (a : String), args[i]? = some a → ∃ v, vs[i]? = some v ∧ lookupIn fr.scopes a = some v) ∧
      ArgsFit s ty fn sm vs := by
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
  refine ⟨vs, hvs, hvi, by rw [hlen, argsTyped_len hat], ?_, ?_⟩
  rotate_left
  · intro i v hv
    have hia : i < args.length := by
      have := (List.getElem?_eq_some_iff.mp hv).1; omega
    obtain ⟨a, ha⟩ : ∃ a, args[i]? = some a := ⟨args[i], by simp [hia]⟩
    obtain ⟨v', hv', hl'⟩ := hvi i a ha
    rw [hv] at hv'; cases hv'
    obtain ⟨q, hq, hΓ⟩ := argsTyped_mem hat i a ha
    have hty : c.env.types.lookup a = some q.2 := by rw [← hE.1 a]; exact hΓ
    obtain ⟨v2, hv2, hval, hb, hcl⟩ := name_facts hf hty
    rw [hl'] at hv2; cases hv2
    by_cases hF : q.2 = .F
    · obtain ⟨ar, sp, pars, base, res, hr, h1, h2, h3, h4⟩ := handOver_ok fn.params 0 args hho i q a hq hF ha
      rw [hr] at hcl
      rw [hF] at hval
      refine ⟨fun _ => fn_handed hf hval hcl h2 h3 h4 (hT.back hgh), fun hi => ?_⟩
      obtain ⟨e, h5⟩ := h1 (by rw [Nat.zero_add]; exact hi)
      subst e
      exact fn_let_go hf hcl h5 (hT.back hgh)
    · have hp := (valOK_out hF hval).1
      exact ⟨fun _ => sto_plain hp, fun _ => kept_plain hp⟩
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
    have := hcl.1 j hj; rw [hl] at this
    have := Option.some.inj this; omega
  · rw [henv1.2 a _ hA (fun k h => by cases h)] at hcl
    rw [henv1.1] at hd0
    obtain ⟨w, hw, hjw⟩ := hcl.1 j hj
    obtain ⟨l2, hl2, _, hT2⟩ := hf.2.2.2.2.2.1 jj w hw j hjw
    have e2 : l2 = l := Option.some.inj (hl2.symm.trans hl)
    have := hT2 (hT.1 jj hjj)
    omega

/-- Lemma 5 for a call written as a value, however its failure is written: it is made, and gives a
value of the region B9 says, or nothing. -/
theorem call_value {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}
    (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame}
    {frs : List Frame} {f : String} {args : List String} {Γ : Ctx} {et : ETy} {b b' : BSt} {r : Option Reg}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ) (ht : typeE p.funcs Γ (.call f args) = some et)
    (hr : callB c.env f args b = .ok (r, b')) (hgb : GoodB p S A b) (hT : Within b' c) :
    ∃ vs, lookupAll args s = .ok vs s ∧ match callF g f vs s with
    | .ok rv s' => PostE s ty c cs r et rv.1 s'
    | .error e s' => ErrFn s ty c cs f e s' := by
  obtain ⟨hi, hfr, hfu, han⟩ := hrun
  obtain ⟨fn, sm, hfn, hsm, bh, hho, hcm, hres⟩ := callB_ok hr
  rw [hgb.1] at hfn
  rw [hgb.2.1] at hsm
  have hname : fn.name = f := by have := List.find?_some hfn; simpa using this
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
  obtain ⟨vs, hvs, hvi, hfit⟩ := call_args hi hfr hE hat ⟨rfl, fun _ _ h _ => h⟩ hho (g_checkMut _ _ _ _ _ _ hcm) hcm hT
  have hlen' := hfit.1
  refine ⟨vs, hvs, ?_⟩
  have hcall := hC s ty c cs fr frs f fn sm vs ⟨hi, hfr, hfu, han⟩ hfn hsm hfit
  cases hcf : callF g f vs s with
  | error e s' =>
    rw [hcf] at hcall
    have h := hcall.toFn
    rw [hname] at h; exact h
  | ok rv s' =>
    rw [hcf] at hcall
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
    refine ⟨ty', hx, hi', hf', hst', hfu', han', hk', ?_, valE_of_valOK t (hval' t hret).1, hlive⟩
    intro fr0 frs0 e0
    rw [hfr] at e0; cases e0
    -- where the result is, and then what it is
    have hplace : ∀ r0, placeRes c.env args fn sm = some r0 → placeO s' fr.base c.args r0 rv.1 := by
      intro r0 hres
      unfold placeRes at hres
      rw [hret] at hres
      dsimp only at hres
      have flat : placeO s' fr.base c.args (some (.M c.env.d)) rv.1 := by
        intro j hj
        obtain ⟨l, hl, hle⟩ := retClaim_arrived_le htop hlive j hj
        exact ⟨l, hl, by omega⟩
      cases hR : sm.ret with
      | none => rw [hR] at hres; cases hres; exact flat
      | some R =>
        rw [hR] at hres hrc
        cases R with
        | fresh =>
          cases hres
          intro j hj
          rw [retClaim_arrived_fresh htop hrc j hj, ← hd]
        | m0 => cases hres; exact flat
        | reg x =>
          cases x with
          | E k => cases hres; exact flat
          | M k => cases hres; exact flat
          | F _ _ _ _ _ => cases hres; exact flat
          | A i =>
            obtain ⟨a, ha, e⟩ := Option.map_eq_some_iff.mp hres
            subst e
            cases hvsi : vs[i]? with
            | none =>
              apply place_noObjO
              cases hv : refs rv.1 with
              | nil => rfl
              | cons j _ =>
                obtain ⟨w, hw, _⟩ := hrc j (by rw [hv]; simp)
                rw [hvsi] at hw; cases hw
            | some w =>
              obtain ⟨_, _, _, hc2, _⟩ := hnow i a w ha hvsi
              apply placeO_mono _ _ (placeO_of_claim _ hc2)
              intro j hj
              obtain ⟨w', hw', hjw⟩ := hrc j hj
              rw [hvsi] at hw'; cases hw'; exact hjw
          | B ps =>
            -- each series the result leads to is no deeper than one an argument in `ps` leads to
            have hpt : ∀ j, j ∈ refs rv.1 → placeO s' fr.base c.args r0 (.obj j) := by
              intro j hj
              obtain ⟨i, hi2, w, j', hw, hj', l, l', hl, hl', hle⟩ := hrc j hj
              obtain ⟨a, ha⟩ := hargOf i w hw
              obtain ⟨_, _, _, hc2, _⟩ := hnow i a w ha hw
              apply joinArgs_claim hargs' ps r0 hres
              refine ⟨i, hi2, a, ha, ?_⟩
              cases hra : c.env.region.lookup a with
              | none => rw [hra] at hc2; rw [hc2.2] at hj'; cases hj'
              | some ra =>
                rw [hra] at hc2
                exact place_below hj' hl' (fun jj hjj => by simp [refs] at hjj; subst hjj; exact ⟨l, hl, hle⟩) _
                  (place_place ra hc2.1)
            cases hrr : r0 with
            | none =>
              apply place_noObjO
              cases hv : refs rv.1 with
              | nil => rfl
              | cons j _ =>
                have := hpt j (by rw [hv]; simp)
                rw [hrr] at this; simp [placeO, refs] at this
            | some r1 =>
              apply placeO_pointwise
              intro j hj; have := hpt j hj; rw [hrr] at this; exact this
    unfold callRes at hres
    by_cases hF : t = .F
    · subst hF
      simp only [hret, ↓reduceIte] at hres
      obtain ⟨r0, hr0, e⟩ := Option.map_eq_some_iff.mp hres
      subst e
      have hp := hplace r0 hr0
      have hk := fnOK_kept (s := s') (base := fr.base) (args := c.args) (hval' .F hret).1 (hval' .F hret).2
      cases r0 with
      | none => exact ⟨place_noObj (base := fr.base) (args := c.args) hp (.M c.env.d), hk⟩
      | some r1 =>
        cases r1 with
        | F a sp ps b res => exact ⟨hp, hk⟩
        | E _ => exact ⟨hp, hk⟩
        | M _ => exact ⟨hp, hk⟩
        | A _ => exact ⟨hp, hk⟩
        | B _ => exact ⟨hp, hk⟩
    · have hne : ¬ fn.ret = some .F := by rw [hret]; simpa using hF
      simp only [hne, ↓reduceIte] at hres
      have hp := hplace r hres
      have hpl := (valOK_out hF (hval' t hret).1).1
      cases r with
      | none => exact ⟨hpl, hp⟩
      | some r1 => exact ⟨hp, kind_plain hpl r1⟩

omit [Cert] in
theorem pure_ok_inv {α : Type} {a a' : α} {b b' : BSt} (h : (pure a : CM α) b = .ok (a', b')) : a' = a ∧ b' = b := by
  rw [pure_run] at h; cases h; exact ⟨rfl, rfl⟩

theorem postE_trans {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {r : Option Reg} {et : ETy} {v : Val}
    (hx : Extends s ty ty1) (hst : s1.stack = s.stack) (hf : s1.frames = s.frames) (hfu : s1.funcs = s.funcs)
    (hfi : s1.fix = s.fix) (hk : Keeps s s1 s.stack.size) (h : PostE s1 ty1 c cs r et v s2) :
    PostE s ty c cs r et v s2 := by
  obtain ⟨ty2, x2, i2, f2, st2, fu2, fi2, k2, hcl, hv, hl⟩ := h
  rw [hst] at k2
  exact ⟨ty2, Extends_trans hx x2 hk.1, i2, f2.trans hf, st2.trans hst, fu2.trans hfu, fi2.trans hfi, Keeps_trans hk k2,
    fun fr frs e => hcl fr frs (hf.trans e), hv, hl⟩

/-- A value is of any region its own was joined with (B28). -/
theorem postE_join {s s1 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hfr : s.frames = fr :: frs) {r r1 r2 : Option Reg} {et : ETy} {v : Val} (hr : r = r1 ∨ r = r2)
    (h : PostE s ty c cs r et v s1) : PostE s ty c cs (join r1 r2) et v s1 := by
  obtain ⟨ty1, hx, hi, hf, hs, hfu, han, hk, hcl, hve, hl⟩ := h
  refine ⟨ty1, hx, hi, hf, hs, hfu, han, hk, fun fr' frs' e => ?_, hve, hl⟩
  rw [hfr] at e; cases e
  have ha := argsOK_of_frameOK (frameOK_of_inv hi (hf.trans hfr)).1
  have h1 := hcl fr frs hfr
  exact claim_join ha r1 r2 (by rcases hr with e | e <;> subst e; exact Or.inl h1; exact Or.inr h1)

theorem evalE_call {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}
    (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame}
    {frs : List Frame} {f : String} {args : List String} {Γ : Ctx} {et : ETy} {b b' : BSt} {r : Option Reg}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ) (ht : typeE p.funcs Γ (.call f args) = some et)
    (hr : callB c.env f args b = .ok (r, b')) (hgb : GoodB p S A b) (hT : Within b' c) {b2 : BSt}
    (hfail : fallible f = true → fails b2 c.env.region) :
    match (lookupAll args >>= fun vs => callF g f vs >>= fun r => pure r.1 : M Val) s with
    | .ok v s' => PostE s ty c cs r et v s'
    | .error e s' => ErrX s ty c cs b2 e s' := by
  obtain ⟨vs, hvs, h⟩ := call_value hC hrun hE ht hr hgb hT
  rw [bind_ok_run hvs]
  cases hcf : callF g f vs s with
  | error e s' =>
    rw [bind_err_run hcf]; rw [hcf] at h
    rcases h with h | ⟨h1, h2, h3⟩ | h
    · exact Or.inl h
    · exact Or.inr (Or.inl ⟨h1, hfail h2, h3⟩)
    · exact Or.inr (Or.inr h)
  | ok rv s' => rw [bind_ok_run hcf]; rw [hcf] at h; exact h

omit [Cert] in
theorem fails_of_mayFail {env : Env} {f : String} {b b' : BSt} {u : Unit} (h : mayFail env f b = .ok (u, b'))
    (hf : fallible f = true) : fails b' env.region := by
  rcases mayFail_ok h with ⟨h, _⟩ | ⟨pts, rest, _, e⟩
  · rw [hf] at h; cases h
  · subst e; exact Or.inl ⟨_, rest, rfl, by simp⟩

theorem expr_zero (p : Prog) (S : List (String × Summary)) (A : Ann) : SpecExpr p S A 0 := by
  intro s ty c cs fr frs e Γ et r b b' _ _ _ _ _ _
  exact Or.inl rfl

/-- An object made around a value: it leads where the value does. -/
theorem postE_wrap {s s1 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {r : Option Reg} {v : Val}
    {et et' : ETy} (hp : ∀ ty' (s' : St), ValE s' ty' et v → plainV v)
    (hty : ∀ ty' (s' : St), ValE s' ty' et v → ValE s' ty' et' (.box v))
    (h : PostE s ty c cs r et v s1) : PostE s ty c cs r et' (.box v) s1 := by
  obtain ⟨ty1, hx, hi, hf, hs, hfu, han, hk, hcl, hve, hl⟩ := h
  exact ⟨ty1, hx, hi, hf, hs, hfu, han, hk,
    fun fr frs e => claim_mono (v := .box v) (w := v) (hp _ _ hve) (fun _ h => h) r (hcl fr frs e), hty _ _ hve, hl⟩

theorem postE_wrapC {s s1 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {r : Option Reg} {v : Val}
    {et et' : ETy} (hp : ∀ ty' (s' : St), ValE s' ty' et v → plainV v)
    (hty : ∀ ty' (s' : St), ValE s' ty' et v → ValE s' ty' et' (.crate v))
    (h : PostE s ty c cs r et v s1) : PostE s ty c cs r et' (.crate v) s1 := by
  obtain ⟨ty1, hx, hi, hf, hs, hfu, han, hk, hcl, hve, hl⟩ := h
  exact ⟨ty1, hx, hi, hf, hs, hfu, han, hk,
    fun fr frs e => claim_mono (v := .crate v) (w := v) (hp _ _ hve) (fun _ h => h) r (hcl fr frs e), hty _ _ hve, hl⟩

theorem valOK_of_valE {s : St} {ty : Nat → Ty} {v : Val} : ∀ t : Ty, ValE s ty t.e v → valOK s ty t v
  | .S, h => h
  | .SS, h => h
  | .B, h => h
  | .SB, h => h
  | .C, h => h
  | .F, h => h
  | .SF, h => h
  | .MS, h => h
  | .X, h => h
  | .SX, h => h
  | .T, h => h
  | .ST, h => h
  | .P, h => h
  | .MM, h => h
  | .MB, h => h
  | .MT, h => h

omit [Cert] in
/-- An object's field: no function's type, and what it leads to is what the object does (B37). -/
theorem fieldTy_lead {t u : Ty} (h : fieldTy t = some u) : t ≠ .F ∧ u ≠ .F ∧ u ≠ .SF ∧ leadTy t = u ∧ leadTy u = u := by
  cases t <;> simp [fieldTy] at h <;> subst h <;> simp [leadTy]

theorem valOK_field {s : St} {ty : Nat → Ty} {t u : Ty} {v : Val} (h : fieldTy t = some u) (hv : valOK s ty u v) :
    plainV v ∧ ∀ j, j ∈ refs v → j < s.heap.size ∧ ty j = u := by
  obtain ⟨_, h2, _, _, h5⟩ := fieldTy_lead h
  have := valOK_out h2 hv
  rw [h5] at this; exact this

theorem valOK_box {s : St} {ty : Nat → Ty} {t u : Ty} {v : Val} (h : fieldTy t = some u) (hv : valOK s ty u v) :
    valOK s ty t (.box v) := by
  obtain ⟨h1, _, _, h4, _⟩ := fieldTy_lead h
  obtain ⟨hp, hr⟩ := valOK_field h hv
  exact valOK_plain h1 hp (fun j hj => by rw [h4]; exact hr j hj)

theorem valOK_unbox {s : St} {ty : Nat → Ty} {t u : Ty} {v : Val} (h : fieldTy t = some u) (hv : valOK s ty t (.box v)) :
    valOK s ty u v := by
  obtain ⟨h1, h2, _, h4, h5⟩ := fieldTy_lead h
  obtain ⟨hp, hr⟩ := valOK_out h1 hv
  exact valOK_plain h2 hp (fun j hj => by rw [h5, ← h4]; exact hr j hj)

/-- An item of an object held in a name, or in its field: no deeper than it (B2, B38). -/
theorem elem_post {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {i l j : Nat} {v : Val}
    {r0 : Reg} {t : Ty} (hi : Inv s ty (c :: cs)) (hfr : s.frames = fr :: frs) (hl : objLev s i = some l)
    (hi' : i < s.heap.size) (hv : s.heap[i].elems[j]? = some v) (hne : ty i ≠ .SF) (htF : t ≠ .F)
    (ht : heldTy (ty i) = leadTy t) {w : Val} (hiw : i ∈ refs w) (hcl : claim s fr.base c.args (some r0) w) :
    PostE s ty c cs (some r0.weaken) t.e v s := by
  have hmem : v ∈ s.heap[i].elems.toList := by
    have : s.heap[i].elems.toList[j]? = some v := by simpa using hv
    exact List.mem_of_getElem? this
  obtain ⟨_, _, _, hW2, hK, _⟩ := hi.2.1 i hi'
  have hbelow : ∀ j, j ∈ refs v → ∃ l', objLev s j = some l' ∧ l' ≤ l := fun j hj => (hW2 v hmem j hj).2.2 l hl
  refine postE_same hi (fun fr' frs' e => ?_)
    (valE_of_valOK t (valOK_plain htF ((hK v hmem).1 hne) fun j hj =>
      ⟨(hW2 v hmem j hj).1, ((hW2 v hmem j hj).2.1 hne).trans ht⟩))
    (fun j hj => by obtain ⟨l', h, _⟩ := hbelow j hj; exact ⟨l', h⟩)
  rw [hfr] at e; cases e
  exact claim_below hiw hl ((hK v hmem).1 hne) hbelow r0 hcl

omit [Cert] in
/-- A map's value is what a map of its type holds. -/
theorem mapVal_held {m t : Ty} (h : mapVal m = some t) :
    m ≠ .F ∧ t ≠ .F ∧ leadTy m ≠ .SF ∧ heldTy (leadTy m) = leadTy t := by
  cases m <;> simp [mapVal] at h <;> subst h <;> simp [leadTy, heldTy]

/-- A map read by a text: the key found, or none, and nothing is changed. -/
theorem lookText {s : St} {ty : Nat → Ty} {cs : List FC} (hi : Inv s ty cs) {i l : Nat} (hl : objLev s i = some l)
    (hi' : i < s.heap.size) (want : Nat) :
    (∃ r, findText want s.heap[i].tkeys.toList 0 s = .ok r s) ∨ findText want s.heap[i].tkeys.toList 0 s = .error .halt s :=
  findText_ok hi.1 hi.2.1 want _ 0 (keys_live hi.2.1 hl hi')

omit [Cert] in
theorem Keeps_of_sameLev {s s' : St} (h : SameLev s s') (K : Nat) : Keeps s s' K :=
  ⟨by rw [h.1]; exact Nat.le_refl _, fun j l hl _ => by rw [h.2]; exact hl⟩

omit [Cert] in
theorem getObj_at {s : St} {i : Nat} (hi : i < s.heap.size) : getObj i s = .ok s.heap[i] s := by
  simp [getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]

theorem errX_trans {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {b' : BSt} {e : Stop}
    (hx : Extends s ty ty1) (hst : s1.stack = s.stack) (hf : s1.frames = s.frames) (hfu : s1.funcs = s.funcs)
    (hfi : s1.fix = s.fix) (hk : Keeps s s1 s.stack.size) (h : ErrX s1 ty1 c cs b' e s2) : ErrX s ty c cs b' e s2 := by
  rcases h with h | ⟨h3, h4, h5⟩ | ⟨h3, h5⟩
  · exact Or.inl h
  · exact Or.inr (Or.inl ⟨h3, h4, Same.trans hx hst hf hfu hfi hk h5⟩)
  · exact Or.inr (Or.inr ⟨h3, Same.trans hx hst hf hfu hfi hk h5⟩)

theorem errX_mono {s s1 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {b1 b' : BSt} {e : Stop} (ht : Top b1 b')
    (h : ErrX s ty c cs b1 e s1) : ErrX s ty c cs b' e s1 :=
  h.imp id (Or.imp (fun ⟨h1, h2, h3⟩ => ⟨h1, fails_mono ht h2, h3⟩) id)

omit [Cert] in
/-- B43: a part of what a function value gives back is true of each thing the result leads to. -/
theorem piece_claim {s : St} {base top : Nat} {args : List Val} {d : Nat} (hd : base + d = top)
    (htop : s.stack.size - 1 = top) {a r : Val} {vs : List Val} {ra rb : Reg}
    (hra : place s base args ra a) {res : List Piece} {ret : Option RetSum} (hres : ResOK s base args res ret vs)
    (hlive : Live s r) (hret : retClaim s top (a :: vs) ret r) :
    ∀ j, j ∈ refs r → ∃ p, p ∈ res ∧ p ≠ .shares ∧ place s base args (p.reg d ra rb) (.obj j) := by
  intro j hj
  have le := retClaim_arrived_le htop hlive
  have one : ∀ (P : Nat → Prop), P j → ∀ i, i ∈ refs (.obj j) → P i := fun P h i hi => by simp [refs] at hi; subst hi; exact h
  have below : ∀ k, d ≤ k → place s base args (.M k) (.obj j) := fun k hk =>
    one (fun j => ∃ l, objLev s j = some l ∧ l ≤ base + k) (by obtain ⟨l, h1, h2⟩ := le j hj; exact ⟨l, h1, by omega⟩)
  rcases hres with h | h
  · exact ⟨.any, h, by simp, below _ (Nat.le_max_left _ _)⟩
  match ret, h, hret with
  | none, _, hret => rw [show refs r = [] from hret] at hj; cases hj
  | some .fresh, h, hret =>
    refine ⟨.here, h, by simp, one (fun j => objLev s j = some (base + d)) ?_⟩
    rw [hd]; exact retClaim_arrived_fresh htop hret j hj
  | some .m0, h, _ => exact ⟨.below, h, by simp, below d (Nat.le_refl _)⟩
  | some (.reg (.E _)), h, _ => exact ⟨.below, h, by simp, below d (Nat.le_refl _)⟩
  | some (.reg (.M _)), h, _ => exact ⟨.below, h, by simp, below d (Nat.le_refl _)⟩
  | some (.reg (.F _ _ _ _ _)), h, _ => exact ⟨.below, h, by simp, below d (Nat.le_refl _)⟩
  | some (.reg (.A 0)), h, hret =>
    obtain ⟨w, hw, hjw⟩ := hret j hj
    simp at hw; subst hw
    exact ⟨.arg, h, by simp, place_mono (w := a) (one (fun j => j ∈ refs a) hjw) ra hra⟩
  | some (.reg (.A (i + 1))), h, hret =>
    obtain ⟨w, hw, hjw⟩ := hret j hj
    obtain ⟨p, hp, r0, hr0, hpl⟩ := h
    refine ⟨p, hp, (by intro e; subst e; cases hr0), ?_⟩
    have hpr : p.reg d ra rb = r0 := by cases p <;> simp [Piece.fixed] at hr0 <;> subst hr0 <;> rfl
    rw [hpr]
    exact place_mono (w := w) (one (fun j => j ∈ refs w) hjw) r0 (hpl w (by simpa using hw))
  | some (.reg (.B ps)), h, hret =>
    obtain ⟨i, hi, w, j', hw, hj', l, l', hl, hl', hle⟩ := hret j hj
    have bel : ∀ r0, place s base args r0 w → place s base args r0.weaken (.obj j) := fun r0 h0 =>
      place_below hj' hl' (one (fun j => ∃ l, objLev s j = some l ∧ l ≤ l') ⟨l, hl, hle⟩) r0 h0
    cases i with
    | zero => simp at hw; subst hw; exact ⟨.under, h.1 hi, by simp, bel ra hra⟩
    | succ i =>
      obtain ⟨p, hp, r0, hr0, hwk, hpl⟩ := h.2 i hi
      refine ⟨p, hp, (by intro e; subst e; cases hr0), ?_⟩
      have hpr : p.reg d ra rb = r0 := by cases p <;> simp [Piece.fixed] at hr0 <;> subst hr0 <;> rfl
      rw [hpr, ← hwk]
      exact bel r0 (hpl w (by simpa using hw))

/-- A join of parts holds of a thing that one of them holds of. -/
theorem claim_foldl {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val} {f : Piece → Reg} :
    ∀ (ps : List Piece) (r0 : Reg), (claim s base args (some r0) v ∨ ∃ p, p ∈ ps ∧ claim s base args (some (f p)) v) →
      claim s base args (some (ps.foldl (fun r q => joinR r (f q)) r0)) v
  | [], r0, h => by rcases h with h | ⟨_, h, _⟩; exact h; cases h
  | q :: ps, r0, h => by
    apply claim_foldl ha ps
    rcases h with h | ⟨p, hp, h⟩
    · exact Or.inl (claim_joinR_left ha _ _ h)
    · rcases List.mem_cons.mp hp with e | hp
      · subst e; exact Or.inl (claim_joinR_right ha _ _ h)
      · exact Or.inr ⟨p, hp, h⟩

/-- What a cast gives back is alive. -/
theorem cast_live {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {v a r : Val} {Q : Option RetSum → List Val → Prop}
    (hlv : Live s v) (hla : Live s a)
    (h : CastPost s ty c cs a (fun ret vs => (∀ (i : Nat) w, vs[i]? = some w → ∀ j, j ∈ refs w → j ∈ refs v) ∧ Q ret vs) r s') :
    Live s' r := by
  obtain ⟨ty', _, _, _, _, _, _, h7, _, h9⟩ := h
  rcases h9 with h | ⟨ret, vs, ⟨hvs, _⟩, hret⟩
  · intro j hj; rw [h] at hj; cases hj
  · refine retClaim_live ?_ ret hret
    intro i w hw j hj
    have : ∃ l, objLev s j = some l := by
      cases i with
      | zero => simp at hw; subst hw; exact hla j hj
      | succ i => exact hlv j (hvs i w (by simpa using hw) j hj)
    obtain ⟨l, hl⟩ := this
    have := objLev_le_top (L := s.stack.toList) rfl hl
    exact ⟨l, h7.2 j l hl (by simpa using this), by simp at this; omega⟩

/-- B43: what a cast gives back is where its region says. -/
theorem cast_claim {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {v a r : Val}
    {ar : Bool} {sp : List Spot} {ps : List Nat} {rb : Reg} {res : List Piece} {ra : Reg}
    (hi : Inv s ty (c :: cs)) (hfr : s.frames = fr :: frs) (hlv : Live s v) (hla : Live s a)
    (hra : claim s fr.base c.args (some ra) a)
    (h : CastPost s ty c cs a (fun ret vs => (∀ (i : Nat) w, vs[i]? = some w → ∀ j, j ∈ refs w → j ∈ refs v) ∧
      ResOK s fr.base c.args res ret vs) r s') :
    PostE s ty c cs (castRes c.env (some (.F ar sp ps rb res)) (some ra)) .S r s' := by
  have hlive : Live s' r := cast_live hlv hla h
  obtain ⟨ty', h1, h2, h3, h4, h5, h6, h7, h8, h9⟩ := h
  have hfr' := h3.trans hfr
  obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
  obtain ⟨hf', _⟩ := frameOK_of_inv h2 hfr'
  have ha := argsOK_of_frameOK hf'
  have stay : ∀ w, Stays s s' w := fun w j _ l hl => h7.2 j l hl (by
    have := objLev_le_top (L := s.stack.toList) rfl hl; simpa using this)
  refine ⟨ty', h1, h2, h3, h4, h5, h6, h7, ?_, h8, hlive⟩
  intro fr0 frs0 e0
  rw [hfr] at e0; cases e0
  have hra' := claim_move (stay a) (fun _ _ _ => stay _) (some ra) hra
  refine ⟨?_, kind_plain h8.1 _⟩
  rcases h9 with h | ⟨ret, vs, ⟨hvs, hres⟩, hret⟩
  · exact place_noObj h _
  have hres' := resOK_move (fun _ _ _ => stay _) (fun _ _ _ => stay _) hres
  have htop : s'.stack.size - 1 = s.stack.size - 1 := by rw [h4]
  have hp := piece_claim (rb := rb) hf.1 htop hra'.1 hres' hlive hret
  apply placeO_pointwise
  intro j hj
  obtain ⟨p, hp1, hp2, hp3⟩ := hp j hj
  show place s' fr.base c.args (match res.filter (· ≠ .shares) with
    | p :: ps => ps.foldl (fun r q => joinR r (q.reg c.env.d ra rb)) (p.reg c.env.d ra rb)
    | [] => .M (max c.env.d (max ra.ub rb.ub))) (.obj j)
  have hm : p ∈ res.filter (· ≠ .shares) := List.mem_filter.mpr ⟨hp1, by simpa using hp2⟩
  have hc : claim s' fr.base c.args (some (p.reg c.env.d ra rb)) (.obj j) := ⟨hp3, kind_plain (show plainV (.obj j) from trivial) _⟩
  cases hl : res.filter (· ≠ .shares) with
  | nil => rw [hl] at hm; cases hm
  | cons q qs =>
    rw [hl] at hm
    refine (claim_foldl ha (f := fun q => q.reg c.env.d ra rb) qs _ ?_).1
    rcases List.mem_cons.mp hm with e | hm
    · subst e; exact Or.inl hc
    · exact Or.inr ⟨p, hm, hc⟩

/-- B24: a name's function value is fit to be cast here on `a`. -/
theorem castFit_of {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    (htop : top = s.stack.size - 1) {rf arg : Option Reg} {v a : Val} {b b' : BSt} {u : Unit}
    (hc : claim s fr.base c.args rf v) (hb : castB c.env rf arg b = .ok (u, b')) (hT : Within b' c)
    (ha : Here c.env arg b' → ∀ j, j ∈ refs a → objLev s j = some top) :
    ∃ ar sp ps rb res, rf = some (.F ar sp ps rb res) ∧
      CastFit s v a (fun ret vs => (∀ (i : Nat) w, vs[i]? = some w → ∀ j, j ∈ refs w → j ∈ refs v) ∧
        ResOK s fr.base c.args res ret vs) := by
  obtain ⟨ar, sp, ps, rb, res, e, h1, h2, h3, h4⟩ := castB_ok hb
  refine ⟨ar, sp, ps, rb, res, e, ?_⟩
  subst e
  intro caps body env vs ev
  subst ev
  obtain ⟨sm, hok, h0, hs, hr⟩ := fn_judged hf hc h2 h3 h4 hT
  subst htop
  exact ⟨sm, hok, fun h => ha (h1 (h0 h)), hs, fun i w hw j hj => refs_clo hw hj, hr⟩

/-- A new text: made on top, and exactly there. -/
theorem newText_post {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {n : Nat}
    (hi : Inv s ty (c :: cs)) (hfr : s.frames = fr :: frs) :
    newText n s = .ok (.obj s.heap.size) (upd (allocd s) s.heap.size fun ob => { ob with text := n }) ∧
      PostE s ty c cs (some (.E c.env.d)) .X (.obj s.heap.size) (upd (allocd s) s.heap.size fun ob => { ob with text := n }) := by
  obtain ⟨h1, ty1, hx, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hv, hl⟩ := evalE_new (g := 0) hi hfr .X rfl (by simp)
  constructor
  · have h1 : newObj s = .ok (.obj s.heap.size) (allocd s) := h1
    show EStateM.bind newObj _ s = _
    unfold EStateM.bind
    rw [h1]; rfl
  have hsl := SameLev_upd (allocd s) s.heap.size (f := fun ob => { ob with text := n }) (fun _ => rfl)
  refine ⟨ty1, hx, ⟨hi1.1, HeapOK_upd hi1.2.1 (fun _ => ⟨rfl, rfl⟩) (fun _ _ h => Or.inl h) (fun hi => (hi1.2.1 _ hi).2.2.2.2.2),
    hi1.2.2.1, hi1.2.2.2.1, FramesOK_congr hsl _ _ _ hi1.2.2.2.2⟩, hf1, hs1, hfu1, han1,
    Keeps_trans hk1 (Keeps_of_sameLev hsl _), fun fr' frs' e => ⟨fun j hj => ?_, trivial⟩,
    ⟨hv.1, fun j hj => by rw [hsl.1]; exact hv.2 j hj⟩, fun j hj => by obtain ⟨l, h⟩ := hl j hj; exact ⟨l, by rw [hsl.2]; exact h⟩⟩
  rw [hsl.2]; exact (hcl fr' frs' e).1 j hj

theorem expr_step {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}
    (hX : SpecExpr p S A g) (hC : SpecCall p S A g) (hV : SpecCast p A g) : SpecExpr p S A (g + 1) := by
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
    have hlt : leadTy t = t ∧ t ≠ .F ∧ et = t.e := by
      simp only [typeE] at ht
      cases t <;> simp at ht <;> (try subst ht) <;> exact ⟨rfl, by simp, rfl⟩
    obtain ⟨hlt, hF, het⟩ := hlt
    subst het
    rw [(evalE_new (g := g) hi hfr t hlt hF).1]
    exact (evalE_new (g := g) hi hfr t hlt hF).2
  | item x =>
    have hΓ : ∃ t, Γ.lookup x = some t ∧ elemOf t = some et := by
      change (match Γ.lookup x with
        | some .SS => some ETy.S
        | some .S => some ETy.N
        | some .SB => some ETy.B
        | some .SF => some ETy.F
        | some .SX => some ETy.X
        | some .ST => some ETy.T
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
    have h := evalE_item (g := g) hi hfr hty het hreg
    cases hv : evalE (g + 1) (.item x) s with
    | ok v s' => rw [hv] at h; exact h
    | error e s' => rw [hv] at h; exact Or.inl h
  | call f args =>
    obtain ⟨b1, h1, h2⟩ := regionE_call hr
    exact evalE_call hC hrun hE ht h1 hgb (hT.back (g_mayFail _ _ _ _ _ h2)) (fails_of_mayFail h2)
  | off f args =>
    obtain ⟨h1, h2, h3⟩ := regionE_off hr
    exact evalE_call hC hrun hE (typeE_off ht) h1 hgb hT (fun _ => Or.inr ⟨h2, h3⟩)
  | castg f x =>
    obtain ⟨hΓf, hΓx, het⟩ := typeE_castg ht
    subst het
    obtain ⟨hcb, er⟩ := regionE_castg hr
    subst er
    obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
    have hd := hf.1
    obtain ⟨v, hv, hval, hb, hcl⟩ := name_facts hf (by rw [← hE.1 f]; exact hΓf)
    obtain ⟨a, ha, haval, hab, hacl⟩ := name_facts hf (by rw [← hE.1 x]; exact hΓx)
    obtain ⟨ra, hra⟩ := Option.isSome_iff_exists.mp (typed_name_region hE hΓx)
    rw [hra] at hacl hcb ⊢
    obtain ⟨ar, sp, ps, rb, res, erf, hfit⟩ := castFit_of (a := a) hf rfl hcl hcb hT (fun hh => here_top hf hh hT hacl.1)
    show (match (lookup f >>= fun v => lookup x >>= fun a => castF g v a : M Val) s with
      | .ok v s' => PostE s ty c cs (castRes c.env (c.env.region.lookup f) (some ra)) .S v s'
      | .error e s' => ErrX s ty c cs b' e s')
    rw [bind_ok_run (lookup_run hfr hv), bind_ok_run (lookup_run hfr ha), erf]
    have hspec := hV s ty c cs fr frs v a _ hrun hval (live_of_bound hb) haval (live_of_bound hab) hfit
    cases hc : castF g v a s with
    | error e1 s1 => rw [hc] at hspec; exact hspec.imp id Or.inr
    | ok w s1 =>
      rw [hc] at hspec
      exact cast_claim hi hfr (live_of_bound hb) (live_of_bound hab) hacl hspec
  | newk n =>
    obtain ⟨e1, _⟩ := pure_ok_inv (a := (some (Reg.E c.env.d) : Option Reg)) hr
    subst e1
    simp only [typeE, Option.some.injEq] at ht; subst ht
    obtain ⟨h1, h2⟩ := newText_post (n := n) hi hfr
    rw [show evalE (g + 1) (.newk n) s = newText n s from rfl, h1]
    exact h2
  | entryt x key e =>
    obtain ⟨hΓx, htk, hte, het⟩ := typeE_entryt ht
    subst het
    obtain ⟨r0, b1, r1, hr0, hr1, er⟩ := regionE_entryt hr
    subst er
    have g1 := g_regionE _ _ _ _ _ hr0
    have g2 := g_regionE _ _ _ _ _ hr1
    have hty : c.env.types.lookup x = some .MT := by rw [← hE.1 x]; exact hΓx
    obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
    obtain ⟨w, hw, _, hb, _⟩ := name_facts hf hty
    show (match (lookup x >>= fun w => chk w >>= fun o => evalE g key >>= fun kv => textOf kv >>= fun want => match o with
        | .obj i => getObj i >>= fun ob => findText want ob.tkeys.toList 0 >>= fun at' => match at' with
          | some j => match ob.elems[j]? with
            | some v => pure v
            | none => throw .halt
          | none => evalE g e
        | _ => throw .halt : M Val) s with
      | .ok v s' => PostE s ty c cs (join ((c.env.region.lookup x).map Reg.weaken) r1) .S v s'
      | .error e s' => ErrX s ty c cs b' e s')
    rw [bind_ok_run (lookup_run hfr hw), bind_ok_run (chk_alive hi.1 hi.2.1 (live_of_bound hb))]
    have hspec := hX s ty c cs fr frs key Γ .X r0 b b1 hrun hE htk hr0 hgb (hT.back g2)
    cases hev : evalE g key s with
    | error e1 s1 => rw [bind_err_run hev]; rw [hev] at hspec; exact errX_mono (n_regionE _ _ _ _ _ hr1).top hspec
    | ok kv s1 =>
    rw [bind_ok_run hev]; rw [hev] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, _, _, hlive⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hfr
    rcases textOf_ok hi1.1 hi1.2.1 hlive with ⟨want, h⟩ | h
    rotate_left
    · rw [bind_err_run h]; exact Or.inl rfl
    rw [bind_ok_run h]
    cases w with
    | obj i =>
      obtain ⟨hf', _⟩ := frameOK_of_inv hi1 hfr1
      obtain ⟨w', hw', hval, hb', hcl⟩ := name_facts hf' hty
      rw [hw] at hw'; cases hw'
      obtain ⟨l, hl, _⟩ := hb' i (by simp [refs])
      have hi' := objLev_lt hl
      show (match (getObj i >>= fun ob => findText want ob.tkeys.toList 0 >>= fun at' => match at' with
          | some j => match ob.elems[j]? with
            | some v => pure v
            | none => throw .halt
          | none => evalE g e : M Val) s1 with
        | .ok v s' => PostE s ty c cs (join ((c.env.region.lookup x).map Reg.weaken) r1) .S v s'
        | .error e s' => ErrX s ty c cs b' e s')
      rw [bind_ok_run (getObj_at hi')]
      rcases lookText hi1 hl hi' want with ⟨o, h⟩ | h
      rotate_left
      · rw [bind_err_run h]; exact Or.inl rfl
      rw [bind_ok_run h]
      cases o with
      | some j =>
        simp only
        cases hv : s1.heap[i].elems[j]? with
        | none => exact Or.inl rfl
        | some v =>
          simp only
          have htyi : ty1 i = .MT := (hval.2 i (by simp [refs])).2
          obtain ⟨r0, hr0⟩ := Option.isSome_iff_exists.mp (typed_name_region hE hΓx)
          rw [hr0] at hcl ⊢
          exact postE_trans hx1 hs1 hf1 hfu1 han1 hk1 (postE_join hfr1 (Or.inl rfl) (elem_post (t := .S) hi1 hfr1 hl hi' hv
            (by rw [htyi]; simp) (by simp) (by rw [htyi]; rfl) (w := .obj i) (by simp [refs]) hcl))
      | none =>
        simp only
        have hspec := hX s1 ty1 c cs fr frs e Γ .S r1 b1 b'
          ⟨hi1, hfr1, hfu1.trans hrun.2.2.1, han1.trans hrun.2.2.2⟩ hE hte hr1 (hgb.grow g1) hT
        cases hev : evalE g e s1 with
        | ok v s2 => rw [hev] at hspec; exact postE_trans hx1 hs1 hf1 hfu1 han1 hk1 (postE_join hfr1 (Or.inr rfl) hspec)
        | error e1 s2 => rw [hev] at hspec; exact errX_trans hx1 hs1 hf1 hfu1 han1 hk1 hspec
    | none => exact Or.inl rfl
    | num => exact Or.inl rfl
    | box _ => exact Or.inl rfl
    | crate _ => exact Or.inl rfl
    | clo _ _ _ _ => exact Or.inl rfl
    | cap _ _ => exact Or.inl rfl
  | entry x k e =>
    obtain ⟨tm, tv, hΓx, hmv, hte, het⟩ := typeE_entry ht
    subst het
    obtain ⟨r1, hr1, er⟩ := regionE_entry hr
    subst er
    have hty : c.env.types.lookup x = some tm := by rw [← hE.1 x]; exact hΓx
    obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
    obtain ⟨w, hw, hval, hb, hcl⟩ := name_facts hf hty
    show (match (lookup x >>= fun w => chk w >>= fun o => match o with
        | .obj i => getObj i >>= fun ob => match ob.at k with
          | some j => match ob.elems[j]? with
            | some v => pure v
            | none => throw .halt
          | none => evalE g e
        | _ => throw .halt : M Val) s with
      | .ok v s' => PostE s ty c cs (join ((c.env.region.lookup x).map Reg.weaken) r1) tv.e v s'
      | .error e s' => ErrX s ty c cs b' e s')
    rw [bind_ok_run (lookup_run hfr hw)]
    cases w with
    | obj i =>
      obtain ⟨l, hl, _⟩ := hb i (by simp [refs])
      have hi' := objLev_lt hl
      have hg : getObj i s = .ok s.heap[i] s := by
        simp [getObj, hi', bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
      rw [bind_ok_run (chk_live hi.1 hi.2.1 hl)]
      show (match (getObj i >>= fun ob => match ob.at k with
          | some j => match ob.elems[j]? with
            | some v => pure v
            | none => throw .halt
          | none => evalE g e : M Val) s with
        | .ok v s' => PostE s ty c cs (join ((c.env.region.lookup x).map Reg.weaken) r1) tv.e v s'
        | .error e s' => ErrX s ty c cs b' e s')
      rw [bind_ok_run hg]
      cases hk : s.heap[i].at k with
      | some j =>
        simp only
        cases hv : s.heap[i].elems[j]? with
        | none => exact Or.inl rfl
        | some v =>
          -- the map has the key: its value is an element of it, no deeper (B2)
          simp only
          obtain ⟨hmF, hvF, hm1, hm2⟩ := mapVal_held hmv
          have htyi : ty i = leadTy tm := ((valOK_out hmF hval).2 i (by simp [refs])).2
          obtain ⟨r0, hr0⟩ := Option.isSome_iff_exists.mp (typed_name_region hE hΓx)
          rw [hr0] at hcl ⊢
          exact postE_join hfr (Or.inl rfl) (elem_post (t := tv) hi hfr hl hi' hv (by rw [htyi]; exact hm1) hvF
            (by rw [htyi]; exact hm2) (w := .obj i) (by simp [refs]) hcl)
      | none =>
        -- it does not: the default
        simp only
        have hspec := hX s ty c cs fr frs e Γ tv.e r1 b b' hrun hE hte hr1 hgb hT
        cases hev : evalE g e s with
        | ok v s1 => rw [hev] at hspec; exact postE_join hfr (Or.inr rfl) hspec
        | error e1 s1 => rw [hev] at hspec; exact hspec
    | none => exact Or.inl rfl
    | num => exact Or.inl rfl
    | box _ => exact Or.inl rfl
    | crate _ => exact Or.inl rfl
    | clo _ _ _ _ => exact Or.inl rfl
    | cap _ _ => exact Or.inl rfl
  | itemf x =>
    obtain ⟨hΓx, het⟩ := typeE_itemf ht
    subst het
    have e1 : (regionE c.env (.itemf x) : CM (Option Reg)) b = .ok ((c.env.region.lookup x).map Reg.weaken, b) := rfl
    rw [e1] at hr; cases hr
    have hty : c.env.types.lookup x = some .T := by rw [← hE.1 x]; exact hΓx
    obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
    obtain ⟨w, hw, hval, hb, hcl⟩ := name_facts hf hty
    show (match (lookup x >>= fun w => match w with
        | .box v => chk v >>= fun o => firstElem o
        | _ => throw .halt : M Val) s with
      | .ok v s' => PostE s ty c cs ((c.env.region.lookup x).map Reg.weaken) .T v s'
      | .error e s' => ErrX s ty c cs b e s')
    rw [bind_ok_run (lookup_run hfr hw)]
    cases w with
    | box o =>
      have nonobj : (∀ i, o ≠ .obj i) → (match (chk o >>= fun o => firstElem o : M Val) s with
          | .ok v s' => PostE s ty c cs ((c.env.region.lookup x).map Reg.weaken) .T v s'
          | .error e s' => ErrX s ty c cs b e s') := by
        intro ho
        rw [bind_ok_run (chk_nonobj ho)]
        have : firstElem o s = .error .halt s := by
          cases o with
          | obj i => exact absurd rfl (ho i)
          | _ => rfl
        rw [this]; exact Or.inl rfl
      cases o with
      | obj i =>
        obtain ⟨l, hl, _⟩ := hb i (by simp [refs])
        have hi' := objLev_lt hl
        have htyi : ty i = .ST := (hval.2 i (by simp [refs])).2
        show (match (chk (.obj i) >>= fun o => firstElem o : M Val) s with
          | .ok v s' => PostE s ty c cs ((c.env.region.lookup x).map Reg.weaken) .T v s'
          | .error e s' => ErrX s ty c cs b e s')
        rw [bind_ok_run (chk_live hi.1 hi.2.1 hl)]
        cases hv : s.heap[i].elems[0]? with
        | none =>
          have : firstElem (.obj i) s = .error .halt s := by
            simp [firstElem, getObj, hi', hv, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get,
              pure, EStateM.pure, throw, throwThe, MonadExceptOf.throw, EStateM.throw]
          rw [this]; exact Or.inl rfl
        | some v =>
          rw [firstElem_run hi' hv]
          obtain ⟨r0, hr0⟩ := Option.isSome_iff_exists.mp (typed_name_region hE hΓx)
          rw [hr0] at hcl ⊢
          exact elem_post (t := .T) hi hfr hl hi' hv (by rw [htyi]; simp) (by simp) (by rw [htyi]; rfl)
            (w := .box (.obj i)) (by simp [refs]) hcl
      | none => exact nonobj (fun _ h => by cases h)
      | num => exact nonobj (fun _ h => by cases h)
      | box _ => exact nonobj (fun _ h => by cases h)
      | crate _ => exact nonobj (fun _ h => by cases h)
      | clo _ _ _ _ => exact nonobj (fun _ h => by cases h)
      | cap _ _ => exact nonobj (fun _ h => by cases h)
    | none => exact Or.inl rfl
    | num => exact Or.inl rfl
    | obj _ => exact Or.inl rfl
    | crate _ => exact Or.inl rfl
    | clo _ _ _ _ => exact Or.inl rfl
    | cap _ _ => exact Or.inl rfl
  | entryf x k e =>
    obtain ⟨hΓx, hte, het⟩ := typeE_entryf ht
    subst het
    obtain ⟨r1, hr1, er⟩ := regionE_entryf hr
    subst er
    have hty : c.env.types.lookup x = some .P := by rw [← hE.1 x]; exact hΓx
    obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
    obtain ⟨w, hw, hval, hb, hcl⟩ := name_facts hf hty
    show (match (lookup x >>= fun w => match w with
        | .box v => chk v >>= fun o => match o with
          | .obj i => getObj i >>= fun ob => match ob.at k with
            | some j => match ob.elems[j]? with
              | some v => pure v
              | none => throw .halt
            | none => evalE g e
          | _ => throw .halt
        | _ => throw .halt : M Val) s with
      | .ok v s' => PostE s ty c cs (join ((c.env.region.lookup x).map Reg.weaken) r1) .S v s'
      | .error e s' => ErrX s ty c cs b' e s')
    rw [bind_ok_run (lookup_run hfr hw)]
    cases w with
    | box o =>
      cases o with
      | obj i =>
        obtain ⟨l, hl, _⟩ := hb i (by simp [refs])
        have hi' := objLev_lt hl
        have hg : getObj i s = .ok s.heap[i] s := by
          simp [getObj, hi', bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
        show (match (chk (.obj i) >>= fun o => match o with
            | .obj i => getObj i >>= fun ob => match ob.at k with
              | some j => match ob.elems[j]? with
                | some v => pure v
                | none => throw .halt
              | none => evalE g e
            | _ => throw .halt : M Val) s with
          | .ok v s' => PostE s ty c cs (join ((c.env.region.lookup x).map Reg.weaken) r1) .S v s'
          | .error e s' => ErrX s ty c cs b' e s')
        rw [bind_ok_run (chk_live hi.1 hi.2.1 hl)]
        show (match (getObj i >>= fun ob => match ob.at k with
            | some j => match ob.elems[j]? with
              | some v => pure v
              | none => throw .halt
            | none => evalE g e : M Val) s with
          | .ok v s' => PostE s ty c cs (join ((c.env.region.lookup x).map Reg.weaken) r1) .S v s'
          | .error e s' => ErrX s ty c cs b' e s')
        rw [bind_ok_run hg]
        have htyi : ty i = .MS := (hval.2 i (by simp [refs])).2
        cases hk : s.heap[i].at k with
        | some j =>
          simp only
          cases hv : s.heap[i].elems[j]? with
          | none => exact Or.inl rfl
          | some v =>
            simp only
            obtain ⟨r0, hr0⟩ := Option.isSome_iff_exists.mp (typed_name_region hE hΓx)
            rw [hr0] at hcl ⊢
            exact postE_join hfr (Or.inl rfl) (elem_post (t := .S) hi hfr hl hi' hv (by rw [htyi]; simp) (by simp)
              (by rw [htyi]; rfl) (w := .box (.obj i)) (by simp [refs]) hcl)
        | none =>
          simp only
          have hspec := hX s ty c cs fr frs e Γ .S r1 b b' hrun hE hte hr1 hgb hT
          cases hev : evalE g e s with
          | ok v s1 => rw [hev] at hspec; exact postE_join hfr (Or.inr rfl) hspec
          | error e1 s1 => rw [hev] at hspec; exact hspec
      | none => exact Or.inl rfl
      | num => exact Or.inl rfl
      | box _ => exact Or.inl rfl
      | crate _ => exact Or.inl rfl
      | clo _ _ _ _ => exact Or.inl rfl
      | cap _ _ => exact Or.inl rfl
    | none => exact Or.inl rfl
    | num => exact Or.inl rfl
    | obj _ => exact Or.inl rfl
    | crate _ => exact Or.inl rfl
    | clo _ _ _ _ => exact Or.inl rfl
    | cap _ _ => exact Or.inl rfl
  | orelse f args e =>
    obtain ⟨r1, r2, b1, h1, h2, er⟩ := regionE_orelse hr
    subst er
    obtain ⟨htc, hte⟩ := typeE_orelse ht
    have g1 := g_callB _ _ _ _ _ _ h1
    obtain ⟨vs, hvs, h⟩ := call_value hC hrun hE htc h1 hgb (hT.back (g_regionE _ _ _ _ _ h2))
    show (match (lookupAll args >>= fun vs => tryCatch (callF g f vs >>= fun r => pure r.1) (fun
        | .failed => evalE g e
        | e => throw e) : M Val) s with
      | .ok v s' => PostE s ty c cs (join r1 r2) et v s'
      | .error e s' => ErrX s ty c cs b' e s')
    rw [bind_ok_run hvs, tryCatch_run]
    cases hcf : callF g f vs s with
    | ok rv s1 =>
      rw [bind_ok_run hcf]; rw [hcf] at h
      exact postE_join hfr (Or.inl rfl) h
    | error e1 s1 =>
      rw [bind_err_run hcf]; rw [hcf] at h
      rcases h with h | ⟨h, _, ty1, hx, hi1, hf1, hs1, hfu1, han1, hk1⟩ | ⟨⟨o, h⟩, h2⟩
      rotate_right
      · subst h; exact Or.inr (Or.inr ⟨⟨o, rfl⟩, h2⟩)
      · have e2 : e1 = .halt := h
        subst e2; exact Or.inl rfl
      · subst h
        have hspec := hX s1 ty1 c cs fr frs e Γ et r2 b1 b'
          ⟨hi1, hf1.trans hfr, hfu1.trans hrun.2.2.1, han1.trans hrun.2.2.2⟩ hE hte h2 (hgb.grow g1) hT
        show (match evalE g e s1 with
          | .ok v s' => PostE s ty c cs (join r1 r2) et v s'
          | .error e s' => ErrX s ty c cs b' e s')
        cases hev : evalE g e s1 with
        | ok v s2 =>
          rw [hev] at hspec
          exact postE_join hfr (Or.inr rfl) (postE_trans hx hs1 hf1 hfu1 han1 hk1 hspec)
        | error e2 s2 =>
          rw [hev] at hspec
          exact errX_trans hx hs1 hf1 hfu1 han1 hk1 hspec
  | newbox e =>
    obtain ⟨t, u, hfu, ht', het⟩ := typeE_newbox ht
    subst het
    have hspec := hX s ty c cs fr frs e Γ u.e r b b' hrun hE ht' hr hgb hT
    show (match (evalE g e >>= fun v => pure (Val.box v)) s with
      | .ok v s' => PostE s ty c cs r t.e v s'
      | .error e s' => ErrX s ty c cs b' e s')
    cases hv : evalE g e s with
    | ok v s1 =>
      rw [bind_ok_run hv]; rw [hv] at hspec
      exact postE_wrap (et := u.e) (fun _ _ h => (valOK_field hfu (valOK_of_valE u h)).1)
        (fun _ _ h => valE_of_valOK t (valOK_box hfu (valOK_of_valE u h))) hspec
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
      | .error e s' => ErrX s ty c cs b' e s')
    cases hv : evalE g e s with
    | ok v s1 =>
      rw [bind_ok_run hv]; rw [hv] at hspec
      exact postE_wrapC (et := .B) (fun _ _ h => h.1) (fun _ _ h => h) hspec
    | error e1 s1 => rw [bind_err_run hv]; rw [hv] at hspec; exact hspec
  | field x =>
    obtain ⟨t, u, hΓx, hfu, het⟩ := typeE_field ht
    subst het
    have e1 : (regionE c.env (.field x) : CM (Option Reg)) b = .ok (c.env.region.lookup x, b) := rfl
    rw [e1] at hr; cases hr
    have hty : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓx
    obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
    obtain ⟨w, hw, hval, hb, hcl⟩ := name_facts hf hty
    show (match (lookup x >>= fun w => match w with
        | .box v => pure v
        | _ => throw .halt) s with
      | .ok v s' => PostE s ty c cs _ u.e v s'
      | .error e s' => ErrX s ty c cs b e s')
    rw [bind_ok_run (lookup_run hfr hw)]
    cases w with
    | box v =>
      have hvu := valOK_unbox hfu hval
      exact postE_same hi (fun fr' frs' e => by
        rw [hfr] at e; cases e
        exact claim_mono (v := v) (w := .box v) (valOK_field hfu hvu).1 (fun _ h => h) _ hcl) (valE_of_valOK u hvu) (live_of_bound hb)
    | none => exact Or.inl rfl
    | num => exact Or.inl rfl
    | obj _ => exact Or.inl rfl
    | crate _ => exact Or.inl rfl
    | clo _ _ _ _ => exact Or.inl rfl
    | cap _ _ => exact Or.inl rfl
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
      | .error e s' => ErrX s ty c cs b e s')
    rw [bind_ok_run (lookup_run hfr hw)]
    cases w with
    | crate v =>
      exact postE_same hi (fun fr' frs' e => by
        rw [hfr] at e; cases e; exact claim_mono (v := v) (w := .crate v) hval.1 (fun _ h => h) _ hcl) hval (live_of_bound hb)
    | none => exact Or.inl rfl
    | num => exact Or.inl rfl
    | obj _ => exact Or.inl rfl
    | box _ => exact Or.inl rfl
    | clo _ _ _ _ => exact Or.inl rfl
    | cap _ _ => exact Or.inl rfl

end Cufet
