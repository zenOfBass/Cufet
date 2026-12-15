import CufetSound.ExprCall
/-
Lemma 4 for one statement: each kind the checker accepts keeps the frame well formed with the
environment the checker computed, reaches nothing freed, and a `Return` leaves as its summary says.
-/
namespace Cufet

/-- What `step` runs once it has paid its fuel: the statement itself. -/
def stBody (g : Nat) : Stmt → M Unit
  | .define _ x _ e => do
    let v ← evalE g e
    defineName x v
  | .set _ x e => do
    let v ← evalE g e
    assign x v
  | .ins sid x e => do
    let v ← evalE g e
    let o ← chk (← lookup x)
    grow sid o
    append o v
  | .seti _ x e => do
    let v ← evalE g e
    let o ← chk (← lookup x)
    let _ ← firstElem o
    match o with
    | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.set! 0 v }
    | _ => throw .halt
  | .insitem sid x e => do
    let v ← evalE g e
    let outer ← chk (← lookup x)
    let o ← chk (← firstElem outer)
    grow sid o
    append o v
  | .rabbit _ body => do
    pushArena
    tryCatch (do pushScope; runBlock g body; popScope) fun
      | .ret v => do popMerged; throw (.ret v)
      | e => throw e
    popFreed
  | .ite _ yes no => do
    let b ← choose
    pushScope
    runBlock g (if b then yes else no)
    popScope
  | .ret _ e => do
    let v ← evalE g e
    throw (.ret v)
  | .use _ x => do
    deep (deepFuel (← get)) (← lookup x)
  | .calls _ f args => do
    let vs ← lookupAll args
    let _ ← callF g f vs
  | .setf _ x e => do
    let v ← evalE g e
    match (← lookup x) with
    | .box _ => assign x (.box v)
    | _ => throw .halt
  | .insf sid x e => do
    let v ← evalE g e
    match (← lookup x) with
    | .box o0 => do
      let o ← chk o0
      grow sid o
      append o v
    | _ => throw .halt
  | .setin _ x e => do
    let v ← evalE g e
    match (← lookup x) with
    | .crate _ => assign x (.crate v)
    | _ => throw .halt
  | .callm _ f args => do
    let vs ← lookupAll args
    let r ← callF g f vs
    match args, r.2 with
    | a :: _, some v => assign a v
    | _, _ => pure ()

theorem step_run (g : Nat) (st : Stmt) (s : St) :
    step (g + 1) st s =
      if s.fuel - 1 < 0 then .error .halt { s with fuel := s.fuel - 1 } else
      EStateM.bind (stBody g st) (fun _ => EStateM.bind EStateM.get
        (fun s' => (if s'.strong then checkEverything else pure () : M Unit))) { s with fuel := s.fuel - 1 } := by
  simp only [step, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, set, MonadStateOf.set,
    EStateM.set]
  split
  · rfl
  · cases st <;> rfl

theorem tail_run {s1 : St} {ty : Nat → Ty} {cs : List FC} (hi : Inv s1 ty cs) :
    EStateM.bind EStateM.get (fun s' => (if s'.strong then checkEverything else pure () : M Unit)) s1 = .ok () s1 := by
  show (if s1.strong then checkEverything else pure () : M Unit) s1 = _
  split
  · exact checkEverything_ok hi
  · rfl

/-- The outcome of a run, read by what it gives and by what it throws. -/
def Res {α : Type} (Q : α → St → Prop) (E : Stop → St → Prop) : EStateM.Result Stop St α → Prop
  | .ok a s => Q a s
  | .error e s => E e s

theorem res_bind {α β : Type} {m : M α} {f : α → M β} {s : St} {Q : β → St → Prop} {E : Stop → St → Prop}
    (hok : ∀ a s1, m s = .ok a s1 → Res Q E (f a s1)) (herr : ∀ e s1, m s = .error e s1 → E e s1) :
    Res Q E ((m >>= f) s) := by
  show Res Q E (EStateM.bind m f s)
  unfold EStateM.bind
  cases h : m s with
  | ok a s1 => exact hok a s1 h
  | error e s1 => exact herr e s1 h

/-- What a statement's run must leave. -/
abbrev SRes (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame)
    (Rt : Option Ty) (env' : Env) : EStateM.Result Stop St Unit → Prop :=
  Res (fun _ s' => PostS s ty c cs fr frs env' s') (ErrS s ty c cs fr frs Rt)

theorem errS_of_errE {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {e : Stop} (h : ErrE e s') : ErrS s ty c cs fr frs Rt e s' :=
  ⟨h.1, fun v hv => absurd hv (h.2 v)⟩

theorem valOK_of_valE {s : St} {ty : Nat → Ty} {v : Val} : ∀ t : Ty, ValE s ty t.e v → valOK s ty t v
  | .S, h => h
  | .SS, h => h
  | .B, h => h
  | .SB, h => h
  | .C, h => h

theorem bound_of_live {s : St} {v : Val} (h : Live s v) :
    ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ s.stack.size - 1 := by
  intro j hj
  obtain ⟨l, hl⟩ := h j hj
  have := objLev_le_top (L := s.stack.toList) rfl hl
  simp at this
  exact ⟨l, hl, by omega⟩

theorem Keeps_of_sameLev {s s' : St} (h : SameLev s s') (K : Nat) : Keeps s s' K :=
  ⟨by rw [h.1]; exact Nat.le_refl _, fun j l hl _ => by rw [h.2]; exact hl⟩

theorem SameLev.trans {s1 s2 s3 : St} (h1 : SameLev s1 s2) (h2 : SameLev s2 s3) : SameLev s1 s3 :=
  ⟨h2.1.trans h1.1, fun j => (h2.2 j).trans (h1.2 j)⟩

theorem scopes_cons {fr : Frame} (h : fr.scopes ≠ []) : ∃ sc rest, fr.scopes = sc :: rest := by
  cases e : fr.scopes with
  | nil => exact absurd e h
  | cons sc rest => exact ⟨sc, rest, rfl⟩

theorem defineName_run {s : St} {fr : Frame} {frs : List Frame} {sc : List (String × Val)}
    {rest : List (List (String × Val))} (hfr : s.frames = fr :: frs) (hsc : fr.scopes = sc :: rest)
    (x : String) (v : Val) :
    defineName x v s = .ok () { s with frames := { fr with scopes := ((x, v) :: sc) :: rest } :: frs } := by
  show EStateM.bind frame (fun fr => match fr.scopes with
    | sc :: rest => setFrame { fr with scopes := ((x, v) :: sc) :: rest }
    | [] => setFrame { fr with scopes := [[(x, v)]] }) s = _
  unfold EStateM.bind
  rw [frame_run hfr]
  simp only [hsc]
  show EStateM.Result.ok () { s with frames := match s.frames with
    | _ :: rest => _ :: rest
    | [] => _ } = _
  rw [hfr]

theorem assign_run {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) {x : String} {v : Val}
    {scs' : List (List (String × Val))} (h : assignIn fr.scopes x v = some scs') :
    assign x v s = .ok () { s with frames := { fr with scopes := scs' } :: frs } := by
  show EStateM.bind frame (fun fr => match assignIn fr.scopes x v with
    | some scs => setFrame { fr with scopes := scs }
    | none => throw .halt) s = _
  unfold EStateM.bind
  rw [frame_run hfr]
  simp only [h]
  show EStateM.Result.ok () { s with frames := match s.frames with
    | _ :: rest => _ :: rest
    | [] => _ } = _
  rw [hfr]

theorem typedStmt_set {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt Γ (.set sid x e) = some Γ') :
    ∃ t, Γ.lookup x = some t ∧ typeE fs Γ e = some t.e ∧ x ≠ "one" := by
  simp only [typedStmt] at h
  split at h
  · cases h
  · rename_i hx
    split at h
    · rename_i t ht
      split at h
      · rename_i he; exact ⟨t, ht, by simpa using he, by intro e; apply hx; simp [e]⟩
      · cases h
    · cases h

theorem typedStmt_ret {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {e : Expr}
    (h : typedStmt fs Rt Γ (.ret sid e) = some Γ') : ∃ t, Rt = some t ∧ typeE fs Γ e = some t.e := by
  simp only [typedStmt] at h
  cases hR : Rt with
  | none => rw [hR] at h; cases h
  | some t =>
    rw [hR] at h
    simp only at h
    split at h
    · rename_i he; exact ⟨t, rfl, by simpa using he⟩
    · cases h

theorem typedStmt_use {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {x : String}
    (h : typedStmt fs Rt Γ (.use sid x) = some Γ') : ∃ t, Γ.lookup x = some t := by
  simp only [typedStmt] at h
  split at h
  · rename_i hx; exact Option.isSome_iff_exists.mp hx
  · cases h

theorem typedStmt_calls {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {f : String}
    {args : List String} (h : typedStmt fs Rt Γ (.calls sid f args) = some Γ') :
    ∃ fn, fs.find? (·.name == f) = some fn ∧ argsTyped Γ fn.params args = true := by
  simp only [typedStmt] at h
  split at h
  · rename_i fn hfn
    split at h
    · rename_i ha; exact ⟨fn, hfn, by simp at ha; exact ha.2⟩
    · cases h
  · cases h

variable {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}

theorem body_define (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {t : Ty} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hne : fr.scopes ≠ []) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.define sid x t e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.define sid x t e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    SRes s ty c cs fr frs Rt env' (stBody g (.define sid x t e) s) := by
  obtain ⟨hx, hte, _⟩ := typedStmt_define ht
  obtain ⟨r, hr, henv⟩ := checkStmt_define hc
  subst henv
  have hx' : c.env.types.lookup x = none := by rw [← hE.1 x]; exact hx
  have hspec := hX s ty c cs fr frs e Γ t.e r b b' hrun hE hte hr hgb hT
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, hlive⟩ := hspec
    obtain ⟨sc, rest, hsc⟩ := scopes_cons hne
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    rw [defineName_run hfr1 hsc]
    obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
    have hnew := FrameOK_define hf hsc hx' (valOK_of_valE t hve) (bound_of_live hlive) (hcl fr frs hrun.2.1)
    have hsl : SameLev s1 { s1 with frames := { fr with scopes := ((x, v) :: sc) :: rest } :: frs } :=
      sameLev_of rfl rfl
    exact ⟨ty1, { fr with scopes := ((x, v) :: sc) :: rest }, hx1,
      ⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, FrameOK_congr hsl hnew, FramesOK_congr hsl _ _ _ hfs⟩,
      rfl, rfl, by simp [hsc], by simp [hsc], hs1, hfu1, han1, hk1⟩
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errE hspec

theorem body_set (hW : World p S A) (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.set sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.set sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    SRes s ty c cs fr frs Rt env' (stBody g (.set sid x e) s) := by
  obtain ⟨t, hΓx, hte, _⟩ := typedStmt_set ht
  obtain ⟨r, hr, henv, hub⟩ := checkStmt_set hc
  subst henv
  have htx : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓx
  have hrs := regionE_some hE (by rw [hgb.2.1]; exact hW.noEmpty) hgb.1 hte hr
  obtain ⟨r', hr'⟩ := Option.isSome_iff_exists.mp hrs
  obtain ⟨sl, hsl, hle⟩ := hub r' hr'
  have hspec := hX s ty c cs fr frs e Γ t.e r b b' hrun hE hte hr hgb hT
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, hlive⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
    have hin : x ∈ (fr.scopes.map keys).flatten := (hf.2.2.1 x).mp (by rw [htx]; rfl)
    obtain ⟨scs', has, hk, hl⟩ := assignIn_spec fr.scopes x v hin
    rw [assign_run hfr1 has]
    have hcl1 := hcl fr frs hrun.2.1
    have hw : ∀ j, j ∈ refs v → ∃ l, objLev s1 j = some l ∧ l ≤ fr.base + sl := by
      intro j hj
      have h2 := hcl1
      rw [hr'] at h2
      obtain ⟨l, hl', hle'⟩ := claim_le (argsOK_of_frameOK hf) r' h2 j hj
      exact ⟨l, hl', by omega⟩
    have hnew := FrameOK_assign hf htx hsl (valOK_of_valE t hve) hw hcl1 hk hl
    have hsl2 : SameLev s1 { s1 with frames := { fr with scopes := scs' } :: frs } := sameLev_of rfl rfl
    have hlen : scs'.length = fr.scopes.length := by
      have := congrArg List.length hk; simpa using this
    exact ⟨ty1, { fr with scopes := scs' }, hx1,
      ⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, FrameOK_congr hsl2 hnew, FramesOK_congr hsl2 _ _ _ hfs⟩,
      rfl, rfl, by simp only [List.map_drop, hk], hlen, hs1, hfu1, han1, hk1⟩
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errE hspec

theorem body_use {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {sid : Nat} {x : String} {Γ Γ' : Ctx} {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.use sid x) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.use sid x) b = .ok (env', b')) :
    SRes s ty c cs fr frs Rt env' (stBody g (.use sid x) s) := by
  obtain ⟨t, hΓx⟩ := typedStmt_use ht
  obtain ⟨henv, _⟩ := checkStmt_use hc
  subst henv
  have htx : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓx
  obtain ⟨hf, _⟩ := frameOK_of_inv hrun.1 hrun.2.1
  obtain ⟨w, hw, _, hb, _⟩ := name_facts hf htx
  have e : stBody g (.use sid x) s = .ok () s := by
    show (get >>= fun s' => lookup x >>= fun w => deep (deepFuel s') w) s = _
    rw [bind_ok_run (rfl : (get : M St) s = .ok s s), bind_ok_run (lookup_run hrun.2.1 hw)]
    exact deep_live hrun.1.1 hrun.1.2.1 _ _ (live_of_bound hb)
  rw [e]
  exact ⟨ty, fr, Extends_refl s ty, by rw [FC_env_self c]; exact hrun.1, hrun.2.1, rfl, rfl, rfl, rfl, rfl, rfl,
    Keeps_refl s _⟩

/-- A method's receiver, read from its frame where it stands. -/
theorem recvOK_of_frame {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) (hO : OneOK c.meth c.O c.env) : RecvOK c fr.scopes s ty fr.base := by
  intro hm
  obtain ⟨ht, hs, hr⟩ := hO hm
  obtain ⟨w, hw⟩ := lookupIn_of_key ((hf.2.2.1 "one").mp (by rw [ht]; rfl)) hf.2.1
  obtain ⟨hval, ⟨sl, hsl, _, hw3⟩, hcl⟩ := hf.2.2.2.2.1 "one" .B w ht hw
  rw [hs] at hsl; cases hsl
  refine ⟨w, hw, hval, fun j hj => ?_, fun hO' j hj => ?_⟩
  · obtain ⟨l, hl, hle⟩ := hw3 j hj; exact ⟨l, hl, by omega⟩
  · rw [hr hO'] at hcl; exact hcl j hj

theorem body_ret (hW : World p S A) (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.ret sid e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.ret sid e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) (hR : RetLe b'.ret c.R) (hO : OneOK c.meth c.O c.env) :
    SRes s ty c cs fr frs Rt env' (stBody g (.ret sid e) s) := by
  obtain ⟨t, hRt, hte⟩ := typedStmt_ret ht
  obtain ⟨r, b1, hr, henv, _, hsome⟩ := checkStmt_ret hc
  subst henv
  have hrs := regionE_some hE (by rw [hgb.2.1]; exact hW.noEmpty) hgb.1 hte hr
  obtain ⟨r', hr'⟩ := Option.isSome_iff_exists.mp hrs
  have hb' := hsome r' hr'
  subst hb'
  have hspec := hX s ty c cs fr frs e Γ t.e r b b1 hrun hE hte hr hgb hT
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, hlive⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
    have ha := argsOK_of_frameOK hf
    have hcl1 := hcl fr frs hrun.2.1
    rw [hr'] at hcl1
    have hrc := hR s1 fr.base c.args v ha
      (retClaim_joinRet ha b1.ret (some (norm r')) (Or.inr (retClaim_of_claim ha r' hcl1)))
    show ErrS s ty c cs fr frs Rt (.ret v) s1
    refine ⟨by simp, fun v' hv' => ?_⟩
    cases hv'
    refine ⟨ty1, fr, hx1, hi1.1, hi1.2.1, hi1.2.2.1, hfr1, hfs, by rw [hf.1], hi1.2.2.2.1, by rw [hs1], ha, hrc,
      ?_, hfu1, han1, Keeps_mono hk1 (top_ge hrun.1 hrun.2.1), recvOK_of_frame hf hO⟩
    intro t' ht'
    rw [hRt] at ht'; cases ht'
    exact valOK_of_valE t hve
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errE hspec

theorem body_calls (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {f : String} {args : List String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.calls sid f args) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.calls sid f args) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    SRes s ty c cs fr frs Rt env' (stBody g (.calls sid f args) s) := by
  obtain ⟨fn, hfn, hat⟩ := typedStmt_calls ht
  obtain ⟨r, hcb, henv⟩ := checkStmt_calls hc
  subst henv
  obtain ⟨fn', sm, hfn', hsm, hcm, _⟩ := callB_ok hcb
  rw [hgb.1, hfn] at hfn'
  cases hfn'
  rw [hgb.2.1] at hsm
  obtain ⟨vs, hvs, hlen, _, hargs⟩ := call_args hrun.1 hrun.2.1 hE hat ⟨rfl, fun _ _ h _ => h⟩ hcm hT
  have hcall := hC s ty c cs fr frs f fn sm vs hrun hfn hsm hlen hargs
  show SRes s ty c cs fr frs Rt c.env ((lookupAll args >>= fun vs => callF g f vs >>= fun _ => pure ()) s)
  rw [bind_ok_run hvs]
  apply res_bind
  · intro v s1 hv
    rw [hv] at hcall
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, _, _, _⟩ := hcall
    exact ⟨ty1, fr, hx1, by rw [FC_env_self c]; exact hi1, hf1.trans hrun.2.1, rfl, rfl, rfl, hs1, hfu1, han1, hk1⟩
  · intro e1 s1 hv; rw [hv] at hcall; exact errS_of_errE hcall

theorem typedStmt_ins {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt Γ (.ins sid x e) = some Γ') :
    ∃ t et, Γ.lookup x = some t ∧ elemOf t = some et ∧ typeE fs Γ e = some et := by
  simp only [typedStmt] at h
  split at h
  · rename_i t ht
    split at h
    · rename_i he
      simp only [Bool.and_eq_true, beq_iff_eq] at he
      obtain ⟨h1, h2⟩ := he
      obtain ⟨et, het⟩ := Option.isSome_iff_exists.mp h1
      exact ⟨t, et, ht, het, by rw [h2, het]⟩
    · cases h
  · cases h

theorem typedStmt_seti {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt Γ (.seti sid x e) = some Γ') :
    ∃ t et, Γ.lookup x = some t ∧ elemOf t = some et ∧ typeE fs Γ e = some et := by
  simp only [typedStmt] at h
  split at h
  · rename_i t ht
    split at h
    · rename_i he
      simp only [Bool.and_eq_true, beq_iff_eq] at he
      obtain ⟨h1, h2⟩ := he
      obtain ⟨et, het⟩ := Option.isSome_iff_exists.mp h1
      exact ⟨t, et, ht, het, by rw [h2, het]⟩
    · cases h
  · cases h

theorem setAnn_fixed {sid : Nat} {ov : Option Nat} {b b' : BSt} {A : Ann} (hf : b.fixed = some A)
    (h : setAnn sid ov b = .ok ((), b')) : A.lookup sid = some ov := by
  unfold setAnn at h
  obtain ⟨s, b1, h1, h2⟩ := bind_ok h
  rw [get_run] at h1; cases h1
  rw [hf] at h2
  dsimp only at h2
  cases hb : (A.lookup sid == some ov) with
  | true => exact beq_iff_eq.mp hb
  | false =>
    rw [hb] at h2
    simp only [Bool.false_eq_true, ↓reduceIte] at h2
    exact (reject_ok h2).elim

/-- B5 to B7 as they held: a store into a series exactly here (`E k`) or into a parameter stored
into (`A i`), of a value whose region is no deeper, with its annotation pointing there. -/
theorem storeInto_ok {env : Env} {sid : Nat} {tr : Reg} {e : Expr} {b b' : BSt}
    (h : storeInto env sid (some tr) e b = .ok ((), b')) :
    ∃ r b1, regionE env e b = .ok (r, b1) ∧ (∀ i, i ∈ b1.stores → i ∈ b'.stores) ∧
      ∃ k, (∀ r', r = some r' → r'.ub ≤ k) ∧ (∀ A, b.fixed = some A → A.lookup sid = some (some k)) ∧
        (tr = .E k ∨ ∃ i, tr = .A i ∧ k = 0 ∧ i ∈ b'.stores) := by
  unfold storeInto at h
  obtain ⟨r, b1, h1, h2⟩ := bind_ok h
  have g1 := g_regionE env e b r b1 h1
  refine ⟨r, b1, h1, ?_⟩
  cases tr with
  | E k =>
    dsimp only at h2
    by_cases hc : (r.map Reg.ub).getD 0 > k ∧ r.isSome
    · simp only [hc] at h2; exact (reject_ok h2).elim
    · simp only [hc] at h2
      have g2 := g_setAnn sid (some k) b1 () b' h2
      refine ⟨g2.2.2.2.1, k, ?_, ?_, Or.inl rfl⟩
      · intro r' hr'; subst hr'; simp at hc; omega
      · intro A hA; exact setAnn_fixed (by rw [g1.2.2.1]; exact hA) h2
  | A i =>
    dsimp only at h2
    by_cases hc : (r.map Reg.ub).getD 0 > 0 ∧ r.isSome
    · simp only [hc] at h2; exact (reject_ok h2).elim
    · simp only [hc] at h2
      obtain ⟨u, b2, h3, h4⟩ := bind_ok h2
      have e3 : (addMut i : CM Unit) b1 = .ok ((), { b1 with stores := union b1.stores [i] }) := rfl
      rw [e3] at h3; cases h3
      have g4 := g_setAnn sid (some 0) _ () b' h4
      refine ⟨fun j hj => g4.2.2.2.1 j (mem_union_left _ _ _ hj), 0, ?_, ?_,
        Or.inr ⟨i, rfl, rfl, g4.2.2.2.1 i (mem_union_right _ _ _ (by simp))⟩⟩
      · intro r' hr'; subst hr'; simp at hc; omega
      · intro A hA; exact setAnn_fixed (by show b1.fixed = _; rw [g1.2.2.1]; exact hA) h4
  | M k => dsimp only at h2; exact (reject_ok h2).elim
  | B ps => dsimp only at h2; exact (reject_ok h2).elim

theorem stack_at_lev {s : St} (ha : ArenaOK s) {i l : Nat} (hl : objLev s i = some l) (hi : i < s.heap.size) :
    s.stack[l]? = some s.heap[i].hdr := by
  unfold objLev at hl
  have e : s.heap[i]? = some s.heap[i] := by simp [hi]
  rw [e] at hl
  simp only at hl
  rw [← getElem?_toList_eq]
  exact (idxIn_iff _ _ _ ha.2.1).mp hl

/-- The series a store writes into: the one its target leads to, at the annotation's level exactly
(B5), or a parameter stored into, at the base (B6, W5). -/
theorem store_level {s1 : St} {ty1 : Nat → Ty} {c : FC} {fr : Frame} {top : Nat}
    (hf : FrameOK s1 ty1 fr c top) {x : String} {t : Ty} {w : Val} {i : Nat}
    (htx : c.env.types.lookup x = some t) (hl : lookupIn fr.scopes x = some w) (hiw : i ∈ refs w)
    {tr : Reg} (hreg : c.env.region.lookup x = some tr) {k : Nat}
    (hcase : tr = .E k ∨ ∃ i', tr = .A i' ∧ k = 0 ∧ i' ∈ c.T) :
    i < s1.heap.size ∧ ty1 i = leadTy t ∧ objLev s1 i = some (fr.base + k) := by
  obtain ⟨hval, _, hc0⟩ := hf.2.2.2.2.1 x t w htx hl
  rw [hreg] at hc0
  obtain ⟨hi, hty⟩ := hval i hiw
  refine ⟨hi, hty, ?_⟩
  rcases hcase with e | ⟨i', e, hk, hin⟩
  · subst e; exact hc0 i hiw
  · subst e; subst hk
    obtain ⟨w', hw', hiw'⟩ := hc0 i hiw
    obtain ⟨l, hl', _, hT⟩ := hf.2.2.2.2.2 i' w' hw' i hiw'
    rw [hl', hT hin, Nat.add_zero]

/-- What goes into a series fits it: nothing for a series of number, and else series of number no
deeper (W2, W2′). -/
theorem fits_of {s1 : St} {ty1 : Nat → Ty} {i : Nat} {v : Val} {base k : Nat}
    (hlev : objLev s1 i = some (base + k)) (h1 : ty1 i = .S → refs v = [])
    (h2 : ∀ j, j ∈ refs v → j < s1.heap.size ∧ ty1 j = .S)
    (h3 : ∀ j, j ∈ refs v → ∃ l, objLev s1 j = some l ∧ l ≤ base + k) : Fits s1 ty1 i v := by
  refine ⟨h1, fun j hj => ⟨(h2 j hj).1, (h2 j hj).2, ?_⟩⟩
  intro l hl
  rw [hlev] at hl; cases hl
  exact h3 j hj

theorem elem_fits {s1 : St} {ty1 : Nat → Ty} {i : Nat} {v : Val} {t : Ty} {et : ETy}
    (het : elemOf t = some et) (hv : ValE s1 ty1 et v) (hty : ty1 i = leadTy t) :
    (ty1 i = .S → refs v = []) ∧ (∀ j, j ∈ refs v → j < s1.heap.size ∧ ty1 j = .S) := by
  cases t with
  | S => simp [elemOf] at het; subst het; exact ⟨fun _ => hv, fun j hj => by rw [show refs v = [] from hv] at hj; cases hj⟩
  | SS =>
    simp [elemOf] at het; subst het
    exact ⟨fun h => (by rw [hty] at h; cases h), fun j hj => hv j hj⟩
  | SB =>
    simp [elemOf] at het; subst het
    exact ⟨fun h => (by rw [hty] at h; cases h), fun j hj => hv j hj⟩
  | B => simp [elemOf] at het
  | C => simp [elemOf] at het

theorem levels_of_claim {s : St} {base : Nat} {args : List Val} {r : Option Reg} {v : Val} {k : Nat}
    (ha : ArgsOK s base args) (hc : claim s base args r v) (hub : ∀ r', r = some r' → r'.ub ≤ k) :
    ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base + k := by
  intro j hj
  cases hr : r with
  | none => rw [hr] at hc; simp only [claim] at hc; rw [hc] at hj; cases hj
  | some r' =>
    rw [hr] at hc
    obtain ⟨l, hl, hle⟩ := claim_le ha r' hc j hj
    exact ⟨l, hl, by have := hub r' hr; omega⟩

theorem grow_nonobj {s : St} {sid : Nat} {o : Val} (h : ∀ i, o ≠ .obj i) : grow sid o s = .ok () s := by
  cases o with
  | obj i => exact absurd rfl (h i)
  | none =>
    simp only [grow, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get]
    split <;> rfl
  | num =>
    simp only [grow, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get]
    split <;> rfl
  | box _ =>
    simp only [grow, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get]
    split <;> rfl
  | crate _ =>
    simp only [grow, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get]
    split <;> rfl

theorem append_nonobj {s : St} {o v : Val} (h : ∀ i, o ≠ .obj i) : append o v s = .error .halt s := by
  cases o with
  | obj i => exact absurd rfl (h i)
  | none => rfl
  | num => rfl
  | box _ => rfl
  | crate _ => rfl

theorem firstElem_nonobj {s : St} {o : Val} (h : ∀ i, o ≠ .obj i) : firstElem o s = .error .halt s := by
  cases o with
  | obj i => exact absurd rfl (h i)
  | none => rfl
  | num => rfl
  | box _ => rfl
  | crate _ => rfl

theorem firstElem_empty {s : St} {i : Nat} (hi : i < s.heap.size) (hw : s.heap[i].elems[0]? = none) :
    firstElem (.obj i) s = .error .halt s := by
  simp [firstElem, getObj, hi, hw, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get,
    pure, EStateM.pure, throw, throwThe, MonadExceptOf.throw, EStateM.throw]

/-- A write into a series, `appended` or `seted`: the frame is as it was. -/
theorem postS_write {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hx1 : Extends s ty ty1) (hi1 : Inv s1 ty1 (c :: cs)) (hfr1 : s1.frames = fr :: frs)
    (hs1 : s1.stack = s.stack) (hfu1 : s1.funcs = s.funcs) (han1 : s1.ann = s.ann) (hk1 : Keeps s s1 s.stack.size)
    (hsl : SameLev s1 s2) (hh : HeapOK s2 ty1) (har : s2.arenas = s1.arenas) (hst : s2.stack = s1.stack)
    (hov : s2.override = s1.override) (hfr : s2.frames = s1.frames) (hfa : s2.funcs = s1.funcs ∧ s2.ann = s1.ann) :
    PostS s ty c cs fr frs c.env s2 := by
  obtain ⟨ha, _, ho, hz, hfs⟩ := hi1
  refine ⟨ty1, fr, hx1, ?_, by rw [hfr, hfr1], rfl, rfl, rfl, by rw [hst, hs1], by rw [hfa.1, hfu1],
    by rw [hfa.2, han1], Keeps_trans hk1 (Keeps_of_sameLev hsl _)⟩
  rw [FC_env_self c]
  refine ⟨?_, hh, by rw [hov, ho], by rw [hst]; exact hz, ?_⟩
  · unfold ArenaOK at ha ⊢; rw [har, hst]; exact ha
  · rw [hfr, hst]; exact FramesOK_congr hsl _ _ _ hfs

theorem body_ins (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.ins sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.ins sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    SRes s ty c cs fr frs Rt env' (stBody g (.ins sid x e) s) := by
  obtain ⟨t, et, hΓx, het, hte⟩ := typedStmt_ins ht
  obtain ⟨henv, hst⟩ := checkStmt_ins hc
  subst henv
  have htx : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓx
  obtain ⟨tr, hreg⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  rw [hreg] at hst
  obtain ⟨r, b1, hr, hsub, k, hub, hann, hcase⟩ := storeInto_ok hst
  have hcase' : tr = .E k ∨ ∃ i', tr = .A i' ∧ k = 0 ∧ i' ∈ c.T := by
    rcases hcase with h | ⟨i', h1, h2, h3⟩
    · exact Or.inl h
    · exact Or.inr ⟨i', h1, h2, hT i' h3⟩
  have hspec := hX s ty c cs fr frs e Γ et r b b1 hrun hE hte hr hgb (fun i hi => hT i (hsub i hi))
  show SRes s ty c cs fr frs Rt c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => chk w >>= fun o => grow sid o >>= fun _ => append o v) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, _⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    have nonobj : ∀ w : Val, (∀ i, w ≠ .obj i) →
        SRes s ty c cs fr frs Rt c.env ((chk w >>= fun o => grow sid o >>= fun _ => append o v) s1) := by
      intro w hw
      rw [bind_ok_run (chk_nonobj hw), bind_ok_run (grow_nonobj hw), append_nonobj hw]
      exact errS_halt
    cases w with
    | obj i =>
      obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
      rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
      obtain ⟨hi, htyi, hlev⟩ := store_level (i := i) hf htx hw (by simp [refs]) hreg hcase'
      have hfe := elem_fits het hve htyi
      have hfits := fits_of hlev hfe.1 hfe.2 (levels_of_claim (argsOK_of_frameOK hf) (hcl fr frs hrun.2.1) hub)
      have hann1 : annOf s1 sid = some k := by
        unfold annOf; rw [han1, hrun.2.2.2, hann A hgb.2.2]; rfl
      have hat := stack_at_lev hi1.1 hlev hi
      rw [bind_ok_run (grow_noop hfr1 hi1.2.2.1 hi (hi1.2.1 i hi).1 hann1 hat), append_run]
      exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_appended s1 i v) (HeapOK_appended hi1.2.1 hfits)
        rfl rfl rfl rfl ⟨rfl, rfl⟩
    | none => exact nonobj .none (fun _ h => by cases h)
    | num => exact nonobj .num (fun _ h => by cases h)
    | box u => exact nonobj (.box u) (fun _ h => by cases h)
    | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errE hspec

theorem body_seti (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.seti sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.seti sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    SRes s ty c cs fr frs Rt env' (stBody g (.seti sid x e) s) := by
  obtain ⟨t, et, hΓx, het, hte⟩ := typedStmt_seti ht
  obtain ⟨henv, hst⟩ := checkStmt_seti hc
  subst henv
  have htx : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓx
  obtain ⟨tr, hreg⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  rw [hreg] at hst
  obtain ⟨r, b1, hr, hsub, k, hub, _, hcase⟩ := storeInto_ok hst
  have hcase' : tr = .E k ∨ ∃ i', tr = .A i' ∧ k = 0 ∧ i' ∈ c.T := by
    rcases hcase with h | ⟨i', h1, h2, h3⟩
    · exact Or.inl h
    · exact Or.inr ⟨i', h1, h2, hT i' h3⟩
  have hspec := hX s ty c cs fr frs e Γ et r b b1 hrun hE hte hr hgb (fun i hi => hT i (hsub i hi))
  show SRes s ty c cs fr frs Rt c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => chk w >>= fun o => firstElem o >>= fun _ =>
      match o with
      | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.set! 0 v }
      | _ => throw .halt) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, _⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    have nonobj : ∀ w : Val, (∀ i, w ≠ .obj i) →
        SRes s ty c cs fr frs Rt c.env ((chk w >>= fun o => firstElem o >>= fun _ =>
          match o with
          | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.set! 0 v }
          | _ => throw .halt) s1) := by
      intro w hw
      rw [bind_ok_run (chk_nonobj hw), bind_err_run (firstElem_nonobj hw)]
      exact errS_halt
    cases w with
    | obj i =>
      obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
      rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
      obtain ⟨hi, htyi, hlev⟩ := store_level (i := i) hf htx hw (by simp [refs]) hreg hcase'
      have hfe := elem_fits het hve htyi
      have hfits := fits_of hlev hfe.1 hfe.2 (levels_of_claim (argsOK_of_frameOK hf) (hcl fr frs hrun.2.1) hub)
      cases hw0 : s1.heap[i].elems[0]? with
      | none =>
        rw [bind_err_run (firstElem_empty hi hw0)]
        exact errS_halt
      | some w0 =>
        rw [bind_ok_run (firstElem_run hi hw0)]
        exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_seted s1 i v) (HeapOK_seted hi1.2.1 hfits)
          rfl rfl rfl rfl ⟨rfl, rfl⟩
    | none => exact nonobj .none (fun _ h => by cases h)
    | num => exact nonobj .num (fun _ h => by cases h)
    | box u => exact nonobj (.box u) (fun _ h => by cases h)
    | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errE hspec

/-- `Insert e into item 1 of x.`: the checker refuses every one. The item's region is weakened, and
B5 to B7 store only into a series exactly here or a parameter. -/
theorem body_insitem {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {sid : Nat} {x : String} {e : Expr} {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hc : checkStmt (cg + 1) c.env (.insitem sid x e) b = .ok (env', b')) :
    SRes s ty c cs fr frs Rt env' (stBody g (.insitem sid x e) s) := by
  exfalso
  obtain ⟨t, b1, h1, h2, _⟩ := checkStmt_insitem hc
  rw [regionE_item] at h1; cases h1
  have none_rej : ∀ (t : Option Reg), (∀ k, t ≠ some (.E k)) → (∀ i, t ≠ some (.A i)) →
      ∀ b0 b2, storeInto c.env sid t e b0 ≠ .ok ((), b2) := by
    intro t hE hA b0 b2 h
    unfold storeInto at h
    obtain ⟨r, b3, _, h3⟩ := bind_ok h
    cases t with
    | none => exact reject_ok h3
    | some t =>
      cases t with
      | E k => exact hE k rfl
      | A i => exact hA i rfl
      | M k => exact reject_ok h3
      | B ps => exact reject_ok h3
  by_cases hc : (c.env.types.lookup x != some .SS && c.env.types.lookup x != some .SB) = true
  · simp only [hc, ↓reduceIte] at h2
    exact none_rej none (fun _ h => by cases h) (fun _ h => by cases h) _ _ h2
  · simp only [hc, Bool.false_eq_true, ↓reduceIte] at h2
    cases hr : c.env.region.lookup x with
    | none => rw [hr] at h2; exact none_rej none (fun _ h => by cases h) (fun _ h => by cases h) _ _ h2
    | some r0 =>
      rw [hr] at h2
      refine none_rej _ (fun k h => ?_) (fun i h => ?_) _ _ h2 <;> cases r0 <;> simp [Reg.weaken] at h

theorem typedStmt_rabbit {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {body : List Stmt}
    (h : typedStmt fs Rt Γ (.rabbit sid body) = some Γ') : typedStmts fs Rt Γ body = true := by
  simp only [typedStmt] at h
  split at h
  · assumption
  · cases h

theorem typedStmt_ite {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {yes no : List Stmt}
    (h : typedStmt fs Rt Γ (.ite sid yes no) = some Γ') :
    typedStmts fs Rt Γ yes = true ∧ typedStmts fs Rt Γ no = true := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simpa using hc
  · cases h

theorem pushScope_run {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) :
    pushScope s = .ok () { s with frames := { fr with scopes := [] :: fr.scopes } :: frs } := by
  show EStateM.bind frame (fun fr => setFrame { fr with scopes := [] :: fr.scopes }) s = _
  unfold EStateM.bind
  rw [frame_run hfr]
  show EStateM.Result.ok () { s with frames := match s.frames with
    | _ :: rest => _ :: rest
    | [] => _ } = _
  rw [hfr]

theorem popScope_run {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) :
    popScope s = .ok () { s with frames := { fr with scopes := fr.scopes.drop 1 } :: frs } := by
  show EStateM.bind frame (fun fr => setFrame { fr with scopes := fr.scopes.drop 1 }) s = _
  unfold EStateM.bind
  rw [frame_run hfr]
  show EStateM.Result.ok () { s with frames := match s.frames with
    | _ :: rest => _ :: rest
    | [] => _ } = _
  rw [hfr]

theorem choose_run (s : St) :
    choose s = .ok (s.choices[s.pos]?.getD false) { s with asked := s.asked + 1, pos := s.pos + 1 } := rfl

theorem res_mono {α : Type} {Q Q' : α → St → Prop} {E E' : Stop → St → Prop} {r : EStateM.Result Stop St α}
    (hq : ∀ a s, Q a s → Q' a s) (he : ∀ e s, E e s → E' e s) (h : Res Q E r) : Res Q' E' r := by
  cases r with
  | ok a s => exact hq a s h
  | error e s => exact he e s h

/-- A block run in a scope of its own (the arm of an `If`, the body of a rabbit): the frame is as
it was, less the names the block defined. -/
theorem scoped_block (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC}
    {fr : Frame} {frs : List Frame} {body : List Stmt} {Γ : Ctx} {Rt : Option Ty} {cg : Nat} {b b' : BSt}
    {after : Env} (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmts p.funcs Rt Γ body = true) (hc : checkStmts cg c.env body b = .ok (after, b'))
    (hgb : GoodB p S A b) (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) (hR : RetLe b'.ret c.R)
    (hO : OneOK c.meth c.O c.env) (hm : b.method = c.meth) (hset : b'.setone = true → c.O = true) :
    SRes s ty c cs fr frs Rt (dropNew c.env after)
      ((pushScope >>= fun _ => runBlock g body >>= fun _ => popScope) s) := by
  have hfr := hrun.2.1
  rw [bind_ok_run (pushScope_run hfr)]
  have hsl : SameLev s { s with frames := { fr with scopes := [] :: fr.scopes } :: frs } := sameLev_of rfl rfl
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hrun.1 hfr
  have hrunq : Run p A { s with frames := { fr with scopes := [] :: fr.scopes } :: frs } ty c cs
      { fr with scopes := [] :: fr.scopes } frs :=
    ⟨⟨hrun.1.1, hrun.1.2.1, hrun.1.2.2.1, hrun.1.2.2.2.1, FrameOK_congr hsl (FrameOK_push hf),
      FramesOK_congr hsl _ _ _ hfs⟩, rfl, hrun.2.2.1, hrun.2.2.2⟩
  have hres := hB _ ty c cs _ frs body Γ Rt cg b after b' hrunq (by simp) hE ht hc hgb hT hR hO hm hset
  show SRes s ty c cs fr frs Rt _
    ((runBlock g body >>= fun _ => popScope) { s with frames := { fr with scopes := [] :: fr.scopes } :: frs })
  apply res_bind
  · intro u s3 h3
    rw [h3] at hres
    obtain ⟨ty3, fr3, hx3, hi3, hf3, hb3, hk3, hl3, hst3, hfu3, han3, hke3⟩ := hres
    obtain ⟨top3, rest3, hsc3⟩ := scopes_cons (fr := fr3) (by intro e; rw [e] at hl3; simp at hl3)
    rw [popScope_run hf3]
    have hrest : rest3.map keys = fr.scopes.map keys := by
      have := hk3; rw [hsc3] at this; simpa using this
    have hlen : rest3.length = fr.scopes.length := by
      have := congrArg List.length hrest; simpa using this
    obtain ⟨hfo3, hfs3⟩ := frameOK_of_inv hi3 hf3
    have hbefore : ∀ y, (c.env.slot.lookup y).isSome ↔ y ∈ (rest3.map keys).flatten := by
      intro y; rw [hrest, hf.2.2.2.1 y, hf.2.2.1 y]
    have hex := FrameOK_exit hfo3 hsc3 hbefore
    have hsl4 : SameLev s3 { s3 with frames := { fr3 with scopes := fr3.scopes.drop 1 } :: frs } :=
      sameLev_of rfl rfl
    have e4 : ({ fr3 with scopes := fr3.scopes.drop 1 } : Frame) = { fr3 with scopes := rest3 } := by
      rw [hsc3]; rfl
    refine ⟨ty3, { fr3 with scopes := fr3.scopes.drop 1 }, hx3, ⟨hi3.1, hi3.2.1, hi3.2.2.1, hi3.2.2.2.1, ?_, ?_⟩,
      rfl, hb3, ?_, ?_, hst3, hfu3, han3, hke3⟩
    · rw [e4]; exact FrameOK_congr hsl4 hex
    · exact FramesOK_congr hsl4 _ _ _ hfs3
    · rw [e4]; simp only [List.map_drop, hrest]
    · rw [e4]; exact hlen
  · intro e s3 h3
    rw [h3] at hres
    refine ⟨hres.1, fun v hv => ?_⟩
    have h := hres.2 v hv
    rw [← FC_env_self c] at h
    exact RetPost_trans (Extends_refl s ty) (Keeps_of_sameLev hsl _) rfl ⟨rfl, rfl⟩ rfl rfl
      (top_ge hrun.1 hfr) h

/-- A frame read with another environment of the same names, slots and depth, whose regions claim
no more. -/
theorem FrameOK_regions {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} {l env2 : Env}
    (hf : FrameOK s ty fr { c with env := l } top)
    (hs : ∀ y, env2.slot.lookup y = l.slot.lookup y) (ht : ∀ y, env2.types.lookup y = l.types.lookup y)
    (hd : env2.d = l.d)
    (hc : ∀ x t v, l.types.lookup x = some t → claim s fr.base c.args (l.region.lookup x) v →
      claim s fr.base c.args (env2.region.lookup x) v) :
    FrameOK s ty fr { c with env := env2 } top := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  refine ⟨?_, h2, ?_, ?_, ?_, h6⟩
  · show fr.base + env2.d = top; rw [hd]; exact h1
  · intro y; show (env2.types.lookup y).isSome ↔ _; rw [ht]; exact h3 y
  · intro y; show (env2.slot.lookup y).isSome ↔ (env2.types.lookup y).isSome; rw [hs, ht]; exact h4 y
  · intro x t v hx hl
    have hx' : l.types.lookup x = some t := by rw [← ht]; exact hx
    obtain ⟨a, ⟨sl, hsl, hsd, hw⟩, hcl⟩ := h5 x t v hx' hl
    refine ⟨a, ⟨sl, ?_, ?_, hw⟩, hc x t v hx' hcl⟩
    · show env2.slot.lookup x = some sl; rw [hs]; exact hsl
    · show sl ≤ env2.d; rw [hd]; exact hsd

/-- An arm's environment has the names, slots and depth the `If` began with. -/
theorem same_names {env l : Env} {Γ : Ctx} (hE : EnvOK env Γ) (hl : EnvOK l Γ) (hs : Stable env l)
    (hn : ∀ y, (l.slot.lookup y).isSome ↔ (env.slot.lookup y).isSome) :
    (∀ y, l.slot.lookup y = env.slot.lookup y) ∧ (∀ y, l.types.lookup y = env.types.lookup y) ∧ l.d = env.d := by
  refine ⟨fun y => ?_, fun y => (hl.1 y).symm.trans (hE.1 y), hs.1⟩
  cases h : (env.slot.lookup y).isSome with
  | true => exact (hs.2 y h).1
  | false =>
    have h' : (l.slot.lookup y).isSome = false := by
      cases h2 : (l.slot.lookup y).isSome with
      | true => have := (hn y).mp h2; rw [h] at this; cases this
      | false => rfl
    rw [Option.isSome_eq_false_iff.mp h' |> Option.isNone_iff_eq_none.mp,
      Option.isSome_eq_false_iff.mp h |> Option.isNone_iff_eq_none.mp]

/-- B10 on the frame: after an arm with environment `m`, the join of the two arms' regions is true. -/
theorem FrameOK_join {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} {m : Env} {Γ : Ctx}
    (hE : EnvOK c.env Γ) (hf : FrameOK s ty fr { c with env := m } top)
    (hsame : (∀ y, m.slot.lookup y = c.env.slot.lookup y) ∧ (∀ y, m.types.lookup y = c.env.types.lookup y) ∧
      m.d = c.env.d) (L R : Env)
    (hm : ∀ x v, ArgsOK s fr.base c.args → claim s fr.base c.args (m.region.lookup x) v →
      claim s fr.base c.args (join (L.region.lookup x) (R.region.lookup x)) v) :
    FrameOK s ty fr { c with env := joinEnvs c.env L R } top := by
  have ha := argsOK_of_frameOK hf
  apply FrameOK_regions (env2 := joinEnvs c.env L R) hf (fun y => (hsame.1 y).symm) (fun y => (hsame.2.1 y).symm) hsame.2.2.symm
  intro x t v hx hcl
  have hx' : c.env.types.lookup x = some t := by rw [← hsame.2.1 x]; exact hx
  obtain ⟨v0, hv0⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [hx']; rfl))
  have e : (joinEnvs c.env L R).region.lookup x = some ((join (L.region.lookup x) (R.region.lookup x)).getD v0) := by
    simp only [joinEnvs]
    rw [lookup_map_pair c.env.region (fun x v => (join (L.region.lookup x) (R.region.lookup x)).getD v) x, hv0]
    rfl
  rw [e]
  have hj := hm x v ha hcl
  cases hjj : join (L.region.lookup x) (R.region.lookup x) with
  | none => rw [hjj] at hj; exact claim_noObj hj _
  | some j => rw [hjj] at hj; exact hj

theorem postS_env {s0 s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {e1 e2 : Env}
    (hf : ∀ (s1 : St) (ty1 : Nat → Ty) (fr1 : Frame) (top : Nat),
      FrameOK s1 ty1 fr1 { c with env := e1 } top → FrameOK s1 ty1 fr1 { c with env := e2 } top)
    (h : PostS s0 ty c cs fr frs e1 s') : PostS s0 ty c cs fr frs e2 s' := by
  obtain ⟨ty', fr', hx, ⟨ha, hh, ho, hz, hfs⟩, hfr, rest⟩ := h
  refine ⟨ty', fr', hx, ⟨ha, hh, ho, hz, ?_⟩, hfr, rest⟩
  rw [hfr] at hfs ⊢
  exact ⟨hf _ _ _ _ hfs.1, hfs.2⟩

theorem body_ite (hW : World p S A) (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {yes no : List Stmt} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.ite sid yes no) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.ite sid yes no) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) (hR : RetLe b'.ret c.R)
    (hO : OneOK c.meth c.O c.env) (hm : b.method = c.meth) (hset : b'.setone = true → c.O = true) :
    SRes s ty c cs fr frs Rt env' (stBody g (.ite sid yes no) s) := by
  obtain ⟨hty, htn⟩ := typedStmt_ite ht
  obtain ⟨l, r, b1, hl, hr, henv⟩ := checkStmt_ite hc
  subst henv
  cases cg with
  | zero => exact (checkBody_zero hl).elim
  | succ cg =>
  obtain ⟨al, hsl, el⟩ := checkBody_ok hl
  obtain ⟨ar, hsr, er⟩ := checkBody_ok hr
  have hNE : NoEmptyB b.summaries := by rw [hgb.2.1]; exact hW.noEmpty
  have g1 := (g_checks (cg + 1)).1 c.env yes b l b1 hl
  have g2 := (g_checks (cg + 1)).1 c.env no b1 r b' hr
  have hgb1 : GoodB p S A b1 := ⟨g1.1.trans hgb.1, g1.2.1.trans hgb.2.1, g1.2.2.1.trans hgb.2.2⟩
  obtain ⟨hEl, hsl', hnl⟩ := (env_checks p.funcs Rt (cg + 1)).1 c.env Γ yes b l b1 hE hNE hgb.1 hty hl
  obtain ⟨hEr, hsr', hnr⟩ := (env_checks p.funcs Rt (cg + 1)).1 c.env Γ no b1 r b' hE
    (by rw [g1.2.1]; exact hNE) hgb1.1 htn hr
  have saml := same_names hE hEl hsl' hnl
  have samr := same_names hE hEr hsr' hnr
  have hrunc : Run p A { s with asked := s.asked + 1, pos := s.pos + 1 } ty c cs fr frs :=
    ⟨⟨hrun.1.1, hrun.1.2.1, hrun.1.2.2.1, hrun.1.2.2.2.1, FramesOK_congr (s := s)
      (s' := { s with asked := s.asked + 1, pos := s.pos + 1 }) (sameLev_of rfl rfl) _ _ _ hrun.1.2.2.2.2⟩,
      hrun.2.1, hrun.2.2.1, hrun.2.2.2⟩
  show SRes s ty c cs fr frs Rt _ ((choose >>= fun bit => pushScope >>= fun _ =>
    runBlock g (if bit then yes else no) >>= fun _ => popScope) s)
  rw [bind_ok_run (choose_run s)]
  cases hbit : (s.choices[s.pos]?.getD false) with
  | true =>
    have h := scoped_block hB hrunc hE hty hsl hgb (fun i hi => hT i (g2.2.2.2.1 i hi)) (g2.2.2.2.2.1.trans hR)
      hO hm (fun h => hset (g2.2.2.2.2.2.2 h))
    rw [← el] at h
    show SRes s ty c cs fr frs Rt _
      ((pushScope >>= fun _ => runBlock g yes >>= fun _ => popScope) { s with asked := s.asked + 1, pos := s.pos + 1 })
    exact res_mono (fun _ s' hp => postS_env (fun s1 ty1 fr1 top hf =>
      FrameOK_join hE hf saml l r (fun x v ha h => claim_join ha _ _ (Or.inl h))) hp) (fun e s' he => he) h
  | false =>
    have h := scoped_block hB hrunc hE htn hsr hgb1 hT hR hO (g1.2.2.2.2.2.1.trans hm) hset
    rw [← er] at h
    show SRes s ty c cs fr frs Rt _
      ((pushScope >>= fun _ => runBlock g no >>= fun _ => popScope) { s with asked := s.asked + 1, pos := s.pos + 1 })
    exact res_mono (fun _ s' hp => postS_env (fun s1 ty1 fr1 top hf =>
      FrameOK_join hE hf samr l r (fun x v ha h => claim_join ha _ _ (Or.inr h))) hp) (fun e s' he => he) h

theorem recvOK_keeps {s s' : St} {ty : Nat → Ty} {c : FC} {scs : List (List (String × Val))} {base K : Nat}
    (hk : Keeps s s' K) (hb : base < K) (h : RecvOK c scs s ty base) : RecvOK c scs s' ty base := by
  intro hm
  obtain ⟨w, hw, hval, hlev, hsub⟩ := h hm
  refine ⟨w, hw, fun j hj => ?_, fun j hj => ?_, hsub⟩
  · obtain ⟨a, b⟩ := hval j hj; exact ⟨by have := hk.1; omega, b⟩
  · obtain ⟨l, hl, hle⟩ := hlev j hj; exact ⟨l, hk.2 j l hl (by omega), hle⟩

theorem list_split2 {α : Type} : ∀ (l : List α), 2 ≤ l.length → ∃ L p q, l = L ++ [p, q]
  | [], h => by simp at h
  | [_], h => by simp at h
  | [p, q], _ => ⟨[], p, q, rfl⟩
  | x :: y :: z :: rest, _ => by
    obtain ⟨L, p, q, e⟩ := list_split2 (y :: z :: rest) (by simp)
    exact ⟨x :: L, p, q, by rw [e]; rfl⟩

theorem body_rabbit (hW : World p S A) (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {body : List Stmt} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.rabbit sid body) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.rabbit sid body) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) (hR : RetLe b'.ret c.R)
    (hO : OneOK c.meth c.O c.env) (hm : b.method = c.meth) (hset : b'.setone = true → c.O = true) :
    SRes s ty c cs fr frs Rt env' (stBody g (.rabbit sid body) s) := by
  have htb := typedStmt_rabbit ht
  obtain ⟨inner, hcb, henv⟩ := checkStmt_rabbit hc
  subst henv
  cases cg with
  | zero => exact (checkBody_zero hcb).elim
  | succ cg =>
  obtain ⟨after, hcs, hin⟩ := checkBody_ok hcb
  have hNE : NoEmptyB b.summaries := by rw [hgb.2.1]; exact hW.noEmpty
  have envI := (env_checks p.funcs Rt (cg + 1)).1 _ Γ body b inner b' (envOK_deeper hE) hNE hgb.1 htb hcb
  have hexit := envOK_rabbitExit hE envI.1 envI.2.1 envI.2.2
  subst hin
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hrun.1 hrun.2.1
  have hz := hrun.1.2.2.2.1
  have hslp : SameLev s (pushed s) := SameLev_pushed hrun.1.2.1
  have htop : (pushed s).stack.size - 1 = s.stack.size - 1 + 1 := by simp [pushed]; omega
  have hrunp : Run p A (pushed s) ty { c with env := { c.env with d := c.env.d + 1 } } cs fr frs := by
    refine ⟨⟨ArenaOK_pushed hrun.1.1, HeapOK_pushed hrun.1.2.1, hrun.1.2.2.1, by simp [pushed], ?_⟩,
      hrun.2.1, hrun.2.2.1, hrun.2.2.2⟩
    show FramesOK (pushed s) ty s.frames _ _
    rw [hrun.2.1, htop]
    exact ⟨FrameOK_congr hslp (FrameOK_deeper hf), FramesOK_congr hslp _ _ _ hfs⟩
  have hblk := scoped_block hB hrunp (envOK_deeper hE) htb hcs hgb hT hR hO hm hset
  have hL : s.stack.toList.length = s.stack.size := Array.length_toList
  have htL : s.arenas.size ∉ s.stack.toList := fun hm => Nat.lt_irrefl _ (hrun.1.1.1 _ hm)
  have hd0 : fr.base + c.env.d = s.stack.size - 1 := hf.1
  show SRes s ty c cs fr frs Rt _ ((pushArena >>= fun _ =>
    tryCatch (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope) _ >>= fun _ => popFreed) s)
  rw [bind_ok_run (pushArena_run s)]
  apply res_bind
  · intro u s4 h4
    rw [tryCatch_run] at h4
    cases hX : (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope : M Unit) (pushed s) with
    | error e s3 => rw [hX] at h4; cases e <;> cases h4
    | ok u' s4' =>
      rw [hX] at h4; cases h4
      rw [hX] at hblk
      obtain ⟨ty3, fr4, hx3, hi4, hf4, hb4, hk4, hl4, hst4, hfu4, han4, hke4⟩ := hblk
      have hs4 : s4.stack.toList = s.stack.toList ++ [s.arenas.size] := by rw [hst4]; simp [pushed]
      rw [popFreed_run]
      obtain ⟨hfo4, hfs4⟩ := frameOK_of_inv hi4 hf4
      have hsh := FrameOK_shallower hfo4 (d' := c.env.d) (fun y sl h => hexit.1.2.2.2 y sl h)
      have hK := Keeps_popped hs4 htL
      rw [hL] at hK
      have hsz : (popped s4).stack.size = s.stack.size := by simp [popped, hst4, pushed]
      have hstk : (popped s4).stack = s.stack := by simp [popped, hst4, pushed]
      refine ⟨ty3, fr4, hx3, ⟨ArenaOK_popped hi4.1 hs4, HeapOK_popped hs4 htL hi4.2.1, hi4.2.2.1,
        by rw [hsz]; exact hz, ?_⟩, hf4, hb4, hk4, hl4, hstk, hfu4, han4, ?_⟩
      · show FramesOK (popped s4) ty3 s4.frames _ _
        rw [hf4, hsz]
        have e5 : s.stack.size - 1 = fr4.base + c.env.d := by rw [hb4]; omega
        rw [e5]
        exact ⟨FrameOK_keeps hK (Extends_refl _ _) hsh (by omega),
          FramesOK_keeps hK (Extends_refl _ _) frs cs fr4.base (by omega) hfs4⟩
      · exact Keeps_trans (Keeps_of_sameLev hslp _) (Keeps_trans (Keeps_mono hke4 (by simp [pushed])) hK)
  · intro e s5 h5
    rw [tryCatch_run] at h5
    cases hX : (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope : M Unit) (pushed s) with
    | ok u' s4' => rw [hX] at h5; cases h5
    | error e3 s3 =>
      rw [hX] at h5
      rw [hX] at hblk
      obtain ⟨hne, hret⟩ := hblk
      cases e3 with
      | freed => exact absurd rfl hne
      | halt => cases h5; exact errS_halt
      | ret v =>
        have e5 : (popMerged >>= fun _ => (throw (Stop.ret v) : M Unit)) s3 = .error (.ret v) (merged s3) := by
          rw [bind_ok_run (popMerged_run s3)]; rfl
        change (popMerged >>= fun _ => (throw (Stop.ret v) : M Unit)) s3 = _ at h5
        rw [e5] at h5
        cases h5
        refine ⟨by simp, fun v' hv' => ?_⟩
        cases hv'
        obtain ⟨ty3, fr3, hx3, ha3, hh3, ho3, hf3, hfs3, ht3, hz3, htk3, har3, hrc3, hvt3, hfu3, han3, hke3, hrv3⟩ :=
          hret v rfl
        have hlen3 : s3.stack.toList.length = s3.stack.size := Array.length_toList
        obtain ⟨L, pp, aa, hs3⟩ := list_split2 s3.stack.toList (by simp only at ht3; omega)
        have hLl : L.length = fr.base + c.env.d := by
          have := congrArg List.length hs3; simp at this; simp only at ht3; omega
        have hnd : (L ++ [pp, aa]).Nodup := by rw [← hs3]; exact ha3.2.1
        have hKm := Keeps_merged hs3 hnd
        have hs3' : s3.stack.toList = (L ++ [pp]) ++ [aa] := by rw [hs3]; simp
        have hmt : (merged s3).stack.toList = L ++ [pp] := pop_of_toList hs3'
        have hmsz : (merged s3).stack.size = L.length + 1 := by
          rw [← Array.length_toList, hmt]; simp
        refine ⟨ty3, fr3, hx3, ArenaOK_merged ha3 hs3, HeapOK_merged ha3 hs3 hh3, ho3, hf3,
          FramesOK_keeps hKm (Extends_refl _ _) frs cs fr.base (by omega) hfs3, by rw [hmsz]; omega,
          by rw [hmsz]; omega, ?_, ?_, retClaim_merged hs3 hnd (by omega) har3 c.R hrc3, ?_, hfu3, han3, ?_,
          recvOK_keeps hKm (by omega) hrv3⟩
        · rw [hmt]
          have h1 : (L ++ [pp]).take (fr.base + 1) = s3.stack.toList.take (fr.base + 1) := by
            rw [hs3']; exact (List.take_append_of_le_length (by simp; omega)).symm
          rw [h1, htk3]
          show (s.stack.push s.arenas.size).toList.take (fr.base + 1) = _
          rw [Array.toList_push, List.take_append_of_le_length (by rw [hL]; omega)]
        · intro i w hw j hj
          obtain ⟨l, hl, hle⟩ := har3 i w hw j hj
          exact ⟨l, hKm.2 j l hl (by omega), hle⟩
        · intro t htt j hj
          obtain ⟨h1, h2⟩ := hvt3 t htt j hj
          exact ⟨by simpa [merged] using h1, h2⟩
        · exact Keeps_trans (Keeps_of_sameLev hslp _) (Keeps_trans hke3 (Keeps_mono hKm (by omega)))

theorem typedStmt_setf {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt Γ (.setf sid x e) = some Γ') : Γ.lookup x = some .B ∧ typeE fs Γ e = some .S := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; exact hc
  · cases h

theorem typedStmt_insf {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt Γ (.insf sid x e) = some Γ') : Γ.lookup x = some .B ∧ typeE fs Γ e = some .N := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; exact hc
  · cases h

theorem typedStmt_setin {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt Γ (.setin sid x e) = some Γ') : Γ.lookup x = some .C ∧ typeE fs Γ e = some .B := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; exact hc
  · cases h

theorem typedStmt_callm {fs : List Func} {Rt : Option Ty} {Γ Γ' : Ctx} {sid : Nat} {f : String}
    {args : List String} (h : typedStmt fs Rt Γ (.callm sid f args) = some Γ') :
    ∃ fn, fs.find? (·.name == f) = some fn ∧ isMethod fn.name = true ∧ argsTyped Γ fn.params args = true := by
  simp only [typedStmt] at h
  split at h
  · rename_i fn hfn
    split at h
    · rename_i ha; simp at ha; exact ⟨fn, hfn, ha.1, ha.2⟩
    · cases h
  · cases h

/-- `x`'s field given a value (B14): `x` now holds an object leading where the value does, no deeper
than `x`'s slot. -/
theorem field_assign {s1 : St} {ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {x : String} {t : Ty} {v nv : Val} {r : Option Reg}
    (hi1 : Inv s1 ty1 (c :: cs)) (hfr1 : s1.frames = fr :: frs) (htx : c.env.types.lookup x = some t)
    (hval : valOK s1 ty1 t nv) (hrefs : ∀ j, j ∈ refs nv → j ∈ refs v) (hcl : claim s1 fr.base c.args r v)
    (hub : ∀ r', r = some r' → ∃ sl, c.env.slot.lookup x = some sl ∧ r'.ub ≤ sl) :
    ∃ fr', assign x nv s1 = .ok () { s1 with frames := fr' :: frs } ∧
      Inv { s1 with frames := fr' :: frs } ty1 ({ c with env := setEnv c.env x r } :: cs) ∧ fr'.base = fr.base ∧
      (fr'.scopes.drop 1).map keys = (fr.scopes.drop 1).map keys ∧ fr'.scopes.length = fr.scopes.length := by
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
  obtain ⟨sl, hsl⟩ := Option.isSome_iff_exists.mp ((hf.2.2.2.1 x).mpr (by rw [htx]; rfl))
  have hin : x ∈ (fr.scopes.map keys).flatten := (hf.2.2.1 x).mp (by rw [htx]; rfl)
  obtain ⟨scs', has, hk, hl⟩ := assignIn_spec fr.scopes x nv hin
  have hub' : ∀ r', r = some r' → r'.ub ≤ sl := by
    intro r' hr; obtain ⟨sl', hs', hle⟩ := hub r' hr; rw [hsl] at hs'; cases hs'; exact hle
  have hw := levels_of_claim (argsOK_of_frameOK hf) hcl hub'
  have hnew := FrameOK_assign hf htx hsl hval (fun j hj => hw j (hrefs j hj)) (claim_mono hrefs r hcl) hk hl
  have hsl2 : SameLev s1 { s1 with frames := { fr with scopes := scs' } :: frs } := sameLev_of rfl rfl
  have hlen : scs'.length = fr.scopes.length := by
    have := congrArg List.length hk; simpa using this
  exact ⟨{ fr with scopes := scs' }, assign_run hfr1 has,
    ⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, FrameOK_congr hsl2 hnew, FramesOK_congr hsl2 _ _ _ hfs⟩,
    rfl, by simp only [List.map_drop, hk], hlen⟩

theorem body_setf (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.setf sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.setf sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    SRes s ty c cs fr frs Rt env' (stBody g (.setf sid x e) s) := by
  obtain ⟨hΓx, hte⟩ := typedStmt_setf ht
  obtain ⟨r, b1, hr, henv, hub, hmk⟩ := checkStmt_setf hc
  subst henv
  have htx : c.env.types.lookup x = some .B := by rw [← hE.1 x]; exact hΓx
  have g2 := g_markOne x b1 () b' hmk
  have hspec := hX s ty c cs fr frs e Γ .S r b b1 hrun hE hte hr hgb (fun i hi => hT i (g2.2.2.2.1 i hi))
  show SRes s ty c cs fr frs Rt _ ((evalE g e >>= fun v => lookup x >>= fun w => match w with
    | .box _ => assign x (.box v)
    | _ => throw .halt) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, _⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, _, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    cases w with
    | box u =>
      obtain ⟨fr', ha, hinv, hb, hk, hl⟩ :=
        field_assign (nv := .box v) (v := v) hi1 hfr1 htx hve (fun _ h => h) (hcl fr frs hrun.2.1) hub
      show SRes s ty c cs fr frs Rt _ (assign x (.box v) s1)
      rw [ha]
      exact ⟨ty1, fr', hx1, hinv, rfl, hb, hk, hl, hs1, hfu1, han1, hk1⟩
    | none => exact errS_halt
    | num => exact errS_halt
    | obj _ => exact errS_halt
    | crate _ => exact errS_halt
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errE hspec

theorem body_setin (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.setin sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.setin sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    SRes s ty c cs fr frs Rt env' (stBody g (.setin sid x e) s) := by
  obtain ⟨hΓx, hte⟩ := typedStmt_setin ht
  obtain ⟨r, b1, hr, henv, hub, hmk⟩ := checkStmt_setin hc
  subst henv
  have htx : c.env.types.lookup x = some .C := by rw [← hE.1 x]; exact hΓx
  have g2 := g_markOne x b1 () b' hmk
  have hspec := hX s ty c cs fr frs e Γ .B r b b1 hrun hE hte hr hgb (fun i hi => hT i (g2.2.2.2.1 i hi))
  show SRes s ty c cs fr frs Rt _ ((evalE g e >>= fun v => lookup x >>= fun w => match w with
    | .crate _ => assign x (.crate v)
    | _ => throw .halt) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, _⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, _, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    cases w with
    | crate u =>
      obtain ⟨fr', ha, hinv, hb, hk, hl⟩ :=
        field_assign (nv := .crate v) (v := v) hi1 hfr1 htx hve (fun _ h => h) (hcl fr frs hrun.2.1) hub
      show SRes s ty c cs fr frs Rt _ (assign x (.crate v) s1)
      rw [ha]
      exact ⟨ty1, fr', hx1, hinv, rfl, hb, hk, hl, hs1, hfu1, han1, hk1⟩
    | none => exact errS_halt
    | num => exact errS_halt
    | obj _ => exact errS_halt
    | box _ => exact errS_halt
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errE hspec

theorem body_insf (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.insf sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.insf sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) :
    SRes s ty c cs fr frs Rt env' (stBody g (.insf sid x e) s) := by
  obtain ⟨hΓx, hte⟩ := typedStmt_insf ht
  obtain ⟨henv, hst⟩ := checkStmt_insf hc
  subst henv
  have htx : c.env.types.lookup x = some .B := by rw [← hE.1 x]; exact hΓx
  obtain ⟨tr, hreg⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  rw [hreg] at hst
  obtain ⟨r, b1, hr, hsub, k, hub, hann, hcase⟩ := storeInto_ok hst
  have hcase' : tr = .E k ∨ ∃ i', tr = .A i' ∧ k = 0 ∧ i' ∈ c.T := by
    rcases hcase with h | ⟨i', h1, h2, h3⟩
    · exact Or.inl h
    · exact Or.inr ⟨i', h1, h2, hT i' h3⟩
  have hspec := hX s ty c cs fr frs e Γ .N r b b1 hrun hE hte hr hgb (fun i hi => hT i (hsub i hi))
  show SRes s ty c cs fr frs Rt c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => match w with
      | .box o0 => chk o0 >>= fun o => grow sid o >>= fun _ => append o v
      | _ => throw .halt) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, _, hve, _⟩ := hspec
    have hv0 : refs v = [] := hve
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    have nonobj : ∀ o0 : Val, (∀ i, o0 ≠ .obj i) →
        SRes s ty c cs fr frs Rt c.env ((chk o0 >>= fun o => grow sid o >>= fun _ => append o v) s1) := by
      intro o0 ho
      rw [bind_ok_run (chk_nonobj ho), bind_ok_run (grow_nonobj ho), append_nonobj ho]
      exact errS_halt
    cases w with
    | box o0 =>
      show SRes s ty c cs fr frs Rt c.env ((chk o0 >>= fun o => grow sid o >>= fun _ => append o v) s1)
      cases o0 with
      | obj i =>
        obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
        rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
        obtain ⟨hi, _, hlev⟩ := store_level (i := i) hf htx hw (by simp [refs]) hreg hcase'
        have hfits := fits_of (ty1 := ty1) hlev (fun _ => hv0) (fun j hj => by rw [hv0] at hj; cases hj)
          (fun j hj => by rw [hv0] at hj; cases hj)
        have hann1 : annOf s1 sid = some k := by
          unfold annOf; rw [han1, hrun.2.2.2, hann A hgb.2.2]; rfl
        have hat := stack_at_lev hi1.1 hlev hi
        rw [bind_ok_run (grow_noop hfr1 hi1.2.2.1 hi (hi1.2.1 i hi).1 hann1 hat), append_run]
        exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_appended s1 i v) (HeapOK_appended hi1.2.1 hfits)
          rfl rfl rfl rfl ⟨rfl, rfl⟩
      | none => exact nonobj .none (fun _ h => by cases h)
      | num => exact nonobj .num (fun _ h => by cases h)
      | box u => exact nonobj (.box u) (fun _ h => by cases h)
      | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
    | none => exact errS_halt
    | num => exact errS_halt
    | obj _ => exact errS_halt
    | crate _ => exact errS_halt
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errE hspec

/-- A name given a value leading only where its old one did: the frame is as well formed. -/
theorem FrameOK_assign_sub {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) {x : String} {t : Ty} {v0 w : Val}
    (hx : c.env.types.lookup x = some t) (hv0 : lookupIn fr.scopes x = some v0) (hval : valOK s ty t w)
    (hsub : ∀ j, j ∈ refs w → j ∈ refs v0)
    {scs' : List (List (String × Val))} (hk : scs'.map keys = fr.scopes.map keys)
    (hl : ∀ y, lookupIn scs' y = if y = x then some w else lookupIn fr.scopes y) :
    FrameOK s ty { fr with scopes := scs' } c top := by
  obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hf
  refine ⟨h1, by simp only [hk]; exact h2, by intro y; simp only [hk]; exact h3 y, h4, ?_, h6⟩
  intro y t' v' ht hl'
  rw [hl] at hl'
  by_cases e : y = x
  · subst e
    simp only [↓reduceIte, Option.some.injEq] at hl'
    subst hl'
    rw [hx] at ht; cases ht
    obtain ⟨_, ⟨sl, hs, hsd, hw⟩, hc⟩ := h5 y t v0 hx hv0
    exact ⟨hval, ⟨sl, hs, hsd, fun j hj => hw j (hsub j hj)⟩, claim_mono hsub _ hc⟩
  · simp only [e, ↓reduceIte] at hl'
    exact h5 y t' v' ht hl'

/-- B16 and the copy back: a method called on a receiver it may set. -/
theorem body_callm (hW : World p S A) (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {f : String} {args : List String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt Γ (.callm sid f args) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.callm sid f args) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : ∀ i, i ∈ b'.stores → i ∈ c.T) (hO : OneOK c.meth c.O c.env) (hm : b.method = c.meth) :
    SRes s ty c cs fr frs Rt env' (stBody g (.callm sid f args) s) := by
  obtain ⟨fn, hfn, hmeth, hat⟩ := typedStmt_callm ht
  obtain ⟨fn', sm, hfn', hsm, b1, h1, h2⟩ := callMB_ok (checkStmt_callm hc)
  rw [hgb.1, hfn] at hfn'; cases hfn'
  rw [hgb.2.1] at hsm
  have hmem : fn ∈ p.funcs := List.mem_of_find?_eq_some hfn
  have hrecvP : fn.params[0]? = some ("one", .B) := by
    have hr := hW.recv fn hmem
    unfold receiverOK at hr; rw [hmeth] at hr
    simp only [Bool.not_true, Bool.false_or, beq_iff_eq] at hr
    cases hps : fn.params with
    | nil => rw [hps] at hr; cases hr
    | cons q0 r0 => rw [hps] at hr; simp at hr; simp [hr]
  obtain ⟨recv, rest, hargs_eq⟩ : ∃ recv rest, args = recv :: rest := by
    have hlen := argsTyped_len hat
    cases args with
    | nil =>
      cases hps : fn.params with
      | nil => rw [hps] at hrecvP; cases hrecvP
      | cons _ _ => rw [hps] at hlen; simp at hlen
    | cons a r => exact ⟨a, r, rfl⟩
  subst hargs_eq
  have hrecvT : c.env.types.lookup recv = some .B := by
    obtain ⟨q, hq, hΓ⟩ := argsTyped_mem hat 0 recv rfl
    rw [hrecvP] at hq; cases hq
    rw [← hE.1 recv]; exact hΓ
  have hsetfacts : (sm.setone = false → env' = c.env) ∧
      (sm.setone = true → env' = setEnv c.env recv (some (.M c.env.d)) ∧ c.env.slot.lookup recv = some c.env.d) := by
    constructor
    · intro hs; rw [hs] at h1; simp only [Bool.false_eq_true, ↓reduceIte] at h1; rw [pure_run] at h1; cases h1; rfl
    · intro hs
      rw [hs] at h1; simp only [↓reduceIte] at h1
      obtain ⟨recv', rest', hh, e', hcr⟩ := setOne_ok h1
      cases hh
      refine ⟨e', ?_⟩
      rcases checkRecv_ok hcr with ⟨hr1, hm1, hd, _⟩ | ⟨hsl, _⟩
      · subst hr1
        have := (hO (by rw [← hm]; exact hm1)).2.1
        rw [this, hd]
      · exact hsl
  have henv1 : env'.d = c.env.d ∧ ∀ a r, env'.region.lookup a = some r → (∀ k, r ≠ .M k) →
      c.env.region.lookup a = some r := by
    cases hs : sm.setone
    · have e' := hsetfacts.1 hs; subst e'; exact ⟨rfl, fun _ _ h _ => h⟩
    · obtain ⟨e', _⟩ := hsetfacts.2 hs; subst e'
      refine ⟨rfl, fun a r h hM => ?_⟩
      by_cases ha : a = recv
      · subst ha; simp [setEnv, lookup_put] at h; exact absurd h.symm (hM _)
      · rw [region_setEnv c.env recv a _ ha] at h; exact h
  obtain ⟨vs, hvs, hlen, hvi, hargs⟩ := call_args hrun.1 hrun.2.1 hE hat henv1 h2 hT
  have hcall := hC s ty c cs fr frs f fn sm vs hrun hfn hsm hlen hargs
  show SRes s ty c cs fr frs Rt env' ((lookupAll (recv :: rest) >>= fun vs => callF g f vs >>= fun r =>
    match recv :: rest, r.2 with
    | a :: _, some v => assign a v
    | _, _ => pure ()) s)
  rw [bind_ok_run hvs]
  apply res_bind
  · intro rv s1 hcf
    rw [hcf] at hcall
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, _, _, hrr⟩ := hcall
    obtain ⟨w, hw2, hvalw, hlevw, hsubw⟩ := hrr.2 hmeth
    show SRes s ty c cs fr frs Rt env' ((match recv :: rest, rv.2 with
      | a :: _, some v => assign a v
      | _, _ => pure ()) s1)
    rw [hw2]
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨v0, hv0, _, _, _⟩ := name_facts hf hrecvT
    have hin : recv ∈ (fr.scopes.map keys).flatten := (hf.2.2.1 recv).mp (by rw [hrecvT]; rfl)
    obtain ⟨scs', has, hk, hl⟩ := assignIn_spec fr.scopes recv w hin
    show SRes s ty c cs fr frs Rt env' (assign recv w s1)
    rw [assign_run hfr1 has]
    have hsl2 : SameLev s1 { s1 with frames := { fr with scopes := scs' } :: frs } := sameLev_of rfl rfl
    have hlen2 : scs'.length = fr.scopes.length := by have := congrArg List.length hk; simpa using this
    have hnew : FrameOK s1 ty1 { fr with scopes := scs' } { c with env := env' } (s1.stack.size - 1) := by
      cases hs : sm.setone
      · have e' := hsetfacts.1 hs; subst e'
        rw [FC_env_self c]
        obtain ⟨v0', hv0', hl0⟩ := hvi 0 recv rfl
        rw [hv0] at hl0; cases hl0
        exact FrameOK_assign_sub hf hrecvT hv0 hvalw (fun j hj => by
          obtain ⟨v1, hv1, hj1⟩ := hsubw hs j hj; rw [hv0'] at hv1; cases hv1; exact hj1) hk hl
      · obtain ⟨e', hslot⟩ := hsetfacts.2 hs; subst e'
        have hd := hf.1
        refine FrameOK_assign hf hrecvT hslot hvalw ?_ ?_ hk hl
        · intro j hj; obtain ⟨l, hl', hle⟩ := hlevw j hj; exact ⟨l, hl', by rw [hs1] at hd; omega⟩
        · intro j hj; obtain ⟨l, hl', hle⟩ := hlevw j hj; exact ⟨l, hl', by rw [hs1] at hd; omega⟩
    exact ⟨ty1, { fr with scopes := scs' }, hx1,
      ⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, FrameOK_congr hsl2 hnew, FramesOK_congr hsl2 _ _ _ hfs⟩,
      rfl, rfl, by simp only [List.map_drop, hk], hlen2, hs1, hfu1, han1, hk1⟩
  · intro e1 s1 hcf; rw [hcf] at hcall; exact errS_of_errE hcall

theorem ebind_ok {α β : Type} {m : M α} {f : α → M β} {s s1 : St} {a : α} (h : m s = .ok a s1) :
    EStateM.bind m f s = f a s1 := by
  unfold EStateM.bind; rw [h]

theorem ebind_err {α β : Type} {m : M α} {f : α → M β} {s s1 : St} {e : Stop} (h : m s = .error e s1) :
    EStateM.bind m f s = .error e s1 := by
  unfold EStateM.bind; rw [h]

theorem stmt_zero (p : Prog) (S : List (String × Summary)) (A : Ann) : SpecStmt p S A 0 := by
  intro s ty c cs fr frs st Γ Γ' Rt cg b env' b' _ _ _ _ _ _ _ _ _ _ _
  show ErrS s ty c cs fr frs Rt .halt s
  exact errS_halt

/-- Lemma 4 for one statement, at budget `g + 1`, from Lemmas 3, 4 and 5 at `g`. -/
theorem stmt_step (hW : World p S A) (hX : SpecExpr p S A g) (hC : SpecCall p S A g) (hB : SpecBlock p S A g) :
    SpecStmt p S A (g + 1) := by
  intro s ty c cs fr frs st Γ Γ' Rt cg b env' b' hrun hne hE ht hc hgb hT hR hO hm hset
  cases cg with
  | zero => exact (checkStmt_zero hc).elim
  | succ cg =>
  have hrun0 : Run p A { s with fuel := s.fuel - 1 } ty c cs fr frs :=
    ⟨⟨hrun.1.1, hrun.1.2.1, hrun.1.2.2.1, hrun.1.2.2.2.1, FramesOK_congr (s := s)
      (s' := { s with fuel := s.fuel - 1 }) (sameLev_of rfl rfl) _ _ _ hrun.1.2.2.2.2⟩,
      hrun.2.1, hrun.2.2.1, hrun.2.2.2⟩
  have hbody : SRes { s with fuel := s.fuel - 1 } ty c cs fr frs Rt env'
      (stBody g st { s with fuel := s.fuel - 1 }) := by
    cases st with
    | define sid x t e => exact body_define hX hrun0 hne hE ht hc hgb hT
    | set sid x e => exact body_set hW hX hrun0 hE ht hc hgb hT
    | ins sid x e => exact body_ins hX hrun0 hE ht hc hgb hT
    | seti sid x e => exact body_seti hX hrun0 hE ht hc hgb hT
    | insitem sid x e => exact body_insitem hc
    | rabbit sid body => exact body_rabbit hW hB hrun0 hE ht hc hgb hT hR hO hm hset
    | ite sid yes no => exact body_ite hW hB hrun0 hE ht hc hgb hT hR hO hm hset
    | ret sid e => exact body_ret hW hX hrun0 hE ht hc hgb hT hR hO
    | use sid x => exact body_use hrun0 hE ht hc
    | calls sid f args => exact body_calls hC hrun0 hE ht hc hgb hT
    | setf sid x e => exact body_setf hX hrun0 hE ht hc hgb hT
    | insf sid x e => exact body_insf hX hrun0 hE ht hc hgb hT
    | setin sid x e => exact body_setin hX hrun0 hE ht hc hgb hT
    | callm sid f args => exact body_callm hW hC hrun0 hE ht hc hgb hT hO hm
  rw [step_run]
  by_cases hfu : s.fuel - 1 < 0
  · simp only [hfu, ↓reduceIte]; exact errS_halt
  · simp only [hfu, ↓reduceIte]
    cases h : stBody g st { s with fuel := s.fuel - 1 } with
    | ok u s1 =>
      rw [h] at hbody
      have hp : PostS { s with fuel := s.fuel - 1 } ty c cs fr frs env' s1 := hbody
      obtain ⟨ty1, fr1, x1, i1, rest⟩ := hp
      rw [ebind_ok h, tail_run i1]
      exact ⟨ty1, fr1, x1, i1, rest⟩
    | error e s1 =>
      rw [h] at hbody
      rw [ebind_err h]
      exact hbody

end Cufet
