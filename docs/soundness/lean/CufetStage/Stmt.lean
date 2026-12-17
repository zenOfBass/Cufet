import CufetStage.ExprCall
/-
Lemma 4 for one statement: each kind the checker accepts keeps the frame well formed with the
environment the checker computed, reaches nothing freed, and a `Return` leaves as its summary says.
-/
namespace Cufet

variable [Cert]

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
    let n := (← frame).scopes.length
    tryCatch (do pushScope; runBlock g body; popScope) fun
      | .ret v => do popMerged; throw (.ret v)
      | e => do trimScopes n; popFreed; throw e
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
    let r ← tryCatch (callF g f vs) fun
      | .raised o => do putBack args o; throw (.raised none)
      | e => throw e
    putBack args r.2
  | .loop _ body => loopTurns g 3 body
  | .each _ row key whole x body => do
    match (← chk (← lookup x)) with
    | .obj i => do
      let n := (← getObj i).elems.size
      eachTurns g i 0 n row key whole body
    | _ => throw .halt
  | .stop _ => throw (.leave true)
  | .skip _ => throw (.leave false)
  | .fail _ => do
    if (← choose) then throw .failed else pure ()
  | .tryf _ body handler => do
    let n := (← frame).scopes.length
    tryCatch (do pushScope; runBlock g body; popScope) fun
      | .failed => do trimScopes n; pushScope; runBlock g handler; popScope
      | e => throw e
  | .deflam _ x caps body => do
    let v ← makeLam caps body
    defineName x v
  | .retlam _ caps body => do
    let v ← makeLam caps body
    throw (.ret v)
  | .callf _ f x => do
    let v ← lookup f
    let a ← lookup x
    let _ ← castF g v a
  | .usef _ f => do
    let v ← lookup f
    let a ← newObj
    let _ ← castF g v a
  | .useg _ f => do
    let v ← lookup f
    let a ← newObj
    let r ← castF g v a
    deep (deepFuel (← get)) r
  | .usefs _ x => do
    match (← chk (← lookup x)) with
    | .obj i => castAll g (← getObj i).elems.toList
    | _ => throw .halt
  | .callsoff _ f args => do
    let vs ← lookupAll args
    let _ ← callF g f vs
  | .put sid x k e => do
    let v ← evalE g e
    match (← chk (← lookup x)) with
    | .obj i => do
      let ob ← getObj i
      match ob.at k with
      | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
      | none => do
        grow sid (.obj i)
        pushKey (.obj i) k
        append (.obj i) v
    | _ => throw .halt
  | .task _ body x _ => do
    let fr ← frame
    pushArena
    let a ← arenaHere
    let sc ← copyNames (deepFuel (← get)) a fr.scopes.flatten
    pushFrame sc
    tryCatch (runBlock g body) fun
      | .freed => throw .freed
      | .raised _ => do popFrame; popFreed; throw (.raised none)
      | _ => throw .halt
    let v ← lookup given
    popFrame
    let below ← arenaBelow
    let v' ← copyV (deepFuel (← get)) below [] v
    popFreed
    defineName x v'
  | .putf sid x k e => do
    let v ← evalE g e
    match (← lookup x) with
    | .box o0 => do
      match (← chk o0) with
      | .obj i => do
        let ob ← getObj i
        match ob.at k with
        | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
        | none => do
          grow sid (.obj i)
          pushKey (.obj i) k
          append (.obj i) v
      | _ => throw .halt
    | _ => throw .halt
  | .putt sid x key e => do
    let k ← evalE g key
    let v ← evalE g e
    let o ← chk (← lookup x)
    let k' ← copyTo sid k o
    let want ← textOf k'
    match o with
    | .obj i => do
      let ob ← getObj i
      match (← findText want ob.tkeys.toList 0) with
      | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
      | none => do
        grow sid o
        pushKeyT o k'
        append o v
    | _ => throw .halt
  | .remk _ x k => do
    let o ← chk (← lookup x)
    match o with
    | .obj i => do
      match (← getObj i).at k with
      | some j => dropEntry o j
      | none => pure ()
    | _ => throw .halt
  | .remt _ x key => do
    let o ← chk (← lookup x)
    let want ← textOf (← evalE g key)
    match o with
    | .obj i => do
      match (← findText want (← getObj i).tkeys.toList 0) with
      | some j => dropEntry o j
      | none => pure ()
    | _ => throw .halt
  | .insx sid x e => do
    let v ← evalE g e
    let o ← chk (← lookup x)
    let v' ← copyTo sid v o
    grow sid o
    append o v'
  | .setix sid x e => do
    let v ← evalE g e
    let o ← chk (← lookup x)
    let _ ← firstElem o
    let v' ← copyTo sid v o
    match o with
    | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.set! 0 v' }
    | _ => throw .halt
  | .setx sid x e => do
    let v ← evalE g e
    let v' ← copyTo sid v .none
    assign x v'
  | .raise _ => do
    if (← choose) then throw (.raised none) else pure ()
  | .tryx _ m body handler sup => do
    let n := (← frame).scopes.length
    tryCatch (do pushScope; runBlock g body; popScope) fun
      | .raised _ => do
        trimScopes n
        let v ← newText message
        pushRow [(m, v)]
        runBlock g handler
        popScope
        if sup then pure () else throw (.raised none)
      | e => throw e
  | .failoff _ => do
    if (← choose) then throw .failed else pure ()

omit [Cert] in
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

omit [Cert] in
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
    (Rt : Option Ty) (sm : Bool) (b' : BSt) (env' : Env) : EStateM.Result Stop St Unit → Prop :=
  Res (fun _ s' => PostS s ty c cs fr frs env' s') (ErrS s ty c cs fr frs Rt sm b')

theorem errS_of_errE {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {sm : Bool} {b' : BSt} {e : Stop} (h : ErrE e s') : ErrS s ty c cs fr frs Rt sm b' e s' := by
  have h' : e = .halt := h
  subst h'; exact errS_halt

/-- A failure begins here: nothing to cut away, and the regions recorded are the checker's here. -/
theorem errS_failed {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {sm : Bool} {b' : BSt} (hfr : s.frames = fr :: frs) (hf : fails b' c.env.region)
    (h : Same s ty c cs s') : ErrS s ty c cs fr frs Rt sm b' .failed s' := by
  refine ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun _ => ⟨c.env.region, hf, fr, c.env, ?_, ?_,
    Stable.refl _, fun _ _ => rfl, fun _ _ h => h⟩), (fun _ h => by cases h)⟩
  all_goals obtain ⟨ty1, hx, hi, hf1, hs, hfu, hfi, hk⟩ := h
  · exact hf1.trans hfr
  · have e : cut s' fr frs fr.scopes.length = s' := by
      unfold cut; simp only [Nat.sub_self, List.drop_zero]; rw [← hfr, ← hf1]
    rw [e]
    exact ⟨ty1, fr, hx, by rw [FC_env_self c]; exact hi, hf1.trans hfr, rfl, rfl, rfl, hs, hfu, hfi, hk⟩

/-- An exception begins here, or came out of a call made here: the regions recorded are those here (B44). -/
theorem errS_raised {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {sm : Bool} {b' : BSt} {o : Option Val} (hfr : s.frames = fr :: frs) (hz : RaiseHere c b')
    (h : Same s ty c cs s') : ErrS s ty c cs fr frs Rt sm b' (.raised o) s' := by
  refine ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun h => by cases h), fun _ _ =>
    ⟨c.env.region, hz.1, hz.2, fr, c.env, ?_, ?_, Stable.refl _, fun _ _ => rfl, fun _ _ h => h⟩⟩
  all_goals obtain ⟨ty1, hx, hi, hf1, hs, hfu, hfi, hk⟩ := h
  · exact hf1.trans hfr
  · have e : cut s' fr frs fr.scopes.length = s' := by
      unfold cut; simp only [Nat.sub_self, List.drop_zero]; rw [← hfr, ← hf1]
    rw [e]
    exact ⟨ty1, fr, hx, by rw [FC_env_self c]; exact hi, hf1.trans hfr, rfl, rfl, rfl, hs, hfu, hfi, hk⟩

/-- A function value cast that gave nothing back ends its statement. -/
theorem errS_of_errC {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {sm : Bool} {b' : BSt} {e : Stop} (hfr : s.frames = fr :: frs) (hz : RaiseHere c b')
    (h : ErrC s ty c cs e s') : ErrS s ty c cs fr frs Rt sm b' e s' := by
  rcases h with h | ⟨⟨o, h⟩, h1⟩
  · exact errS_of_errE h
  · subst h; exact errS_raised hfr hz h1

/-- A value that gave nothing ends its statement: the run stopped, or a failure or an exception is on
its way. -/
theorem errS_of_errX {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {sm : Bool} {b1 b' : BSt} {e : Stop} (hfr : s.frames = fr :: frs) (hz : RaiseHere c b') (ht : Top b1 b')
    (h : ErrX s ty c cs b1 e s') : ErrS s ty c cs fr frs Rt sm b' e s' := by
  rcases h with h | ⟨h1, h2, h3⟩ | ⟨⟨o, h⟩, h1⟩
  · exact errS_of_errE h
  · subst h1; exact errS_mono ht (errS_failed hfr h2 h3)
  · subst h; exact errS_raised hfr hz h1

/-- A call written as a statement, however its failure is written. -/
theorem errS_of_errFn {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {sm : Bool} {b' : BSt} {f : String} {e : Stop} (hfr : s.frames = fr :: frs)
    (hz : RaiseHere c b') (hf : fallible f = true → fails b' c.env.region) (h : ErrFn s ty c cs f e s') :
    ErrS s ty c cs fr frs Rt sm b' e s' := by
  rcases h with h | ⟨h1, h2, h3⟩ | ⟨⟨o, h⟩, h1⟩
  · exact errS_of_errE h
  · subst h1; exact errS_failed hfr (hf h2) h3
  · subst h; exact errS_raised hfr hz h1

omit [Cert] in
theorem bound_of_live {s : St} {v : Val} (h : Live s v) :
    ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ s.stack.size - 1 := by
  intro j hj
  obtain ⟨l, hl⟩ := h j hj
  have := objLev_le_top (L := s.stack.toList) rfl hl
  simp at this
  exact ⟨l, hl, by omega⟩

omit [Cert] in
theorem SameLev.trans {s1 s2 s3 : St} (h1 : SameLev s1 s2) (h2 : SameLev s2 s3) : SameLev s1 s3 :=
  ⟨h2.1.trans h1.1, fun j => (h2.2 j).trans (h1.2 j)⟩

omit [Cert] in
theorem scopes_cons {fr : Frame} (h : fr.scopes ≠ []) : ∃ sc rest, fr.scopes = sc :: rest := by
  cases e : fr.scopes with
  | nil => exact absurd e h
  | cons sc rest => exact ⟨sc, rest, rfl⟩

omit [Cert] in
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

omit [Cert] in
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

omit [Cert] in
theorem typedStmt_set {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.set sid x e) = some Γ') :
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

omit [Cert] in
theorem typedStmt_ret {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.ret sid e) = some Γ') : ∃ t, Rt = some t ∧ typeE fs Γ e = some t.e := by
  simp only [typedStmt] at h
  cases hR : Rt with
  | none => rw [hR] at h; cases h
  | some t =>
    rw [hR] at h
    simp only at h
    split at h
    · rename_i he; exact ⟨t, rfl, by simpa using he⟩
    · cases h

omit [Cert] in
theorem typedStmt_use {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String}
    (h : typedStmt fs Rt lp tr Γ (.use sid x) = some Γ') : ∃ t, Γ.lookup x = some t := by
  simp only [typedStmt] at h
  split at h
  · rename_i hx; exact Option.isSome_iff_exists.mp hx
  · cases h

omit [Cert] in
theorem typedStmt_calls {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {f : String}
    {args : List String} (h : typedStmt fs Rt lp tr Γ (.calls sid f args) = some Γ') :
    ∃ fn, fs.find? (·.name == f) = some fn ∧ argsTyped Γ fn.params args = true := by
  simp only [typedStmt] at h
  split at h
  · rename_i fn hfn
    split at h
    · rename_i ha; exact ⟨fn, hfn, by simp at ha; exact ha.2⟩
    · cases h
  · cases h

omit [Cert] in
theorem typedStmt_callsoff {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {f : String}
    {args : List String} (h : typedStmt fs Rt lp tr Γ (.callsoff sid f args) = some Γ') :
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
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hne : fr.scopes ≠ []) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.define sid x t e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.define sid x t e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.define sid x t e) s) := by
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
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (Top.refl _) hspec

theorem body_set (hW : World p S A) (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.set sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.set sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.set sid x e) s) := by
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
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (Top.refl _) hspec

theorem body_use {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {sid : Nat} {x : String} {Γ Γ' : Ctx} {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.use sid x) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.use sid x) b = .ok (env', b')) :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.use sid x) s) := by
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
  · rw [hr hO'] at hcl; exact hcl.1 j hj

/-- B25: a function value let go of stores into nothing it captured. -/
theorem kept_of_letGo {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {r : Reg} {v : Val} (hc : claim s fr.base c.args (some r) v) {b1 b2 : BSt} {u : Unit}
    (hl : letGo r b1 = .ok (u, b2)) (hT : Within b2 c) : Kept v := by
  cases r with
  | F ar sp ps base res =>
    obtain ⟨e1, h1⟩ := letGo_ok hl
    subst e1
    exact fn_let_go hf hc h1 hT
  | E _ => exact kept_plain hc.2
  | M _ => exact kept_plain hc.2
  | A _ => exact kept_plain hc.2
  | B _ => exact kept_plain hc.2

/-- B42: nor does one cast deeper. -/
theorem kept_of_letDeep {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {r : Reg} {v : Val} (hc : claim s fr.base c.args (some r) v) {b1 b2 : BSt} {u : Unit}
    (hl : letDeep r b1 = .ok (u, b2)) (hT : Within b2 c) : Kept v := by
  cases r with
  | F ar sp ps base res =>
    obtain ⟨e1, h1⟩ := letDeep_ok hl
    subst e1
    exact fn_let_go hf hc h1 hT
  | E _ => exact kept_plain hc.2
  | M _ => exact kept_plain hc.2
  | A _ => exact kept_plain hc.2
  | B _ => exact kept_plain hc.2

theorem body_ret (hW : World p S A) (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.ret sid e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.ret sid e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c) (hR : RetLe b'.ret c.R) (hO : OneOK c.meth c.O c.env)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.ret sid e) s) := by
  obtain ⟨t, hRt, hte⟩ := typedStmt_ret ht
  obtain ⟨r, b1, hr, henv, _, hsome⟩ := checkStmt_ret hc
  subst henv
  have hrs := regionE_some hE (by rw [hgb.2.1]; exact hW.noEmpty) hgb.1 hte hr
  obtain ⟨r', hr'⟩ := Option.isSome_iff_exists.mp hrs
  obtain ⟨b2, hlg, hb'⟩ := hsome r' hr'
  subst hb'
  have hT2 : Within b2 c := hT
  have g2 := g_letGo r' b1 () b2 hlg
  have hspec := hX s ty c cs fr frs e Γ t.e r b b1 hrun hE hte hr hgb (hT2.back g2)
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
      (retClaim_joinRet ha b2.ret (some (norm r')) (Or.inr (retClaim_of_claim ha r' hcl1)))
    show ErrS s ty c cs fr frs Rt false _ (.ret v) s1
    refine ⟨by simp, fun v' hv' => ?_, (fun _ h => by cases h), (fun h => by cases h), (fun _ h => by cases h)⟩
    cases hv'
    refine ⟨ty1, fr, hx1, hi1.1, hi1.2.1, hi1.2.2.1, hfr1, hfs, by rw [hf.1], hi1.2.2.2.1, by rw [hs1], ha, hrc,
      ?_, hfu1, han1, Keeps_mono hk1 (top_ge hrun.1 hrun.2.1), recvOK_of_frame hf hO⟩
    intro t' ht'
    rw [hRt] at ht'; cases ht'
    exact ⟨valOK_of_valE t hve, kept_of_letGo hf hcl1 hlg hT2⟩
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz ((q_letGo r' _ _ _ hlg).top) hspec

/-- A call written as a statement, its failure recorded in a Try here or passed off. -/
theorem calls_run (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {f : String} {args : List String} {Γ : Ctx} {fn : Func}
    {Rt : Option Ty} {b b1 b' : BSt} {r : Option Reg}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (hfn : p.funcs.find? (·.name == f) = some fn) (hat : argsTyped Γ fn.params args = true)
    (hcb : callB c.env f args b = .ok (r, b1)) (hgb : GoodB p S A b) (hT : Within b1 c)
    (hfail : fallible f = true → fails b' c.env.region)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' c.env ((lookupAll args >>= fun vs => callF g f vs >>= fun _ => pure ()) s) := by
  have hname : fn.name = f := by have := List.find?_some hfn; simpa using this
  obtain ⟨fn', sm, hfn', hsm, bh, hho, hcm, _⟩ := callB_ok hcb
  rw [hgb.1, hfn] at hfn'
  cases hfn'
  rw [hgb.2.1] at hsm
  obtain ⟨vs, hvs, _, hfit⟩ := call_args hrun.1 hrun.2.1 hE hat ⟨rfl, fun _ _ h _ => h⟩ hho
    (g_checkMut _ _ _ _ _ _ hcm) hcm hT
  have hcall := hC s ty c cs fr frs f fn sm vs hrun hfn hsm hfit
  rw [bind_ok_run hvs]
  apply res_bind
  · intro v s1 hv
    rw [hv] at hcall
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, _, _, _⟩ := hcall
    exact ⟨ty1, fr, hx1, by rw [FC_env_self c]; exact hi1, hf1.trans hrun.2.1, rfl, rfl, rfl, hs1, hfu1, han1, hk1⟩
  · intro e1 s1 hv; rw [hv] at hcall; exact errS_of_errFn hrun.2.1 hz (by rw [hname]; exact hfail) hcall.toFn

theorem body_calls (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {f : String} {args : List String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.calls sid f args) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.calls sid f args) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.calls sid f args) s) := by
  obtain ⟨fn, hfn, hat⟩ := typedStmt_calls ht
  obtain ⟨r, b1, hcb, hmf, henv⟩ := checkStmt_calls hc
  subst henv
  exact calls_run hC hrun hE hfn hat hcb hgb (hT.back (g_mayFail _ _ _ _ _ hmf)) (fails_of_mayFail hmf) hz

theorem body_callsoff (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {f : String} {args : List String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.callsoff sid f args) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.callsoff sid f args) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.callsoff sid f args) s) := by
  obtain ⟨fn, hfn, hat⟩ := typedStmt_callsoff ht
  obtain ⟨r, hcb, h1, h2, henv⟩ := checkStmt_callsoff hc
  subst henv
  exact calls_run hC hrun hE hfn hat hcb hgb hT (fun _ => Or.inr ⟨h1, h2⟩) hz

omit [Cert] in
theorem typedStmt_ins {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.ins sid x e) = some Γ') :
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

omit [Cert] in
theorem typedStmt_seti {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.seti sid x e) = some Γ') :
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

omit [Cert] in
/-- B5 to B7 as they held: a store into a series exactly here (`E k`) or into a parameter stored
into (`A i`), of a value whose region is no deeper, with its annotation pointing there; or, where a
series grows in its own arena, of a number. -/
theorem storeInto_ok {env : Env} {sid : Nat} {t : Option Reg} {e : Expr} {b b' : BSt}
    (h : storeInto env sid t e b = .ok ((), b')) :
    ∃ r b1, regionE env e b = .ok (r, b1) ∧ (Grows b1 b' ∧ Top b1 b') ∧
      (∀ r', r = some r' → ∃ b2, letGo r' b1 = .ok ((), b2) ∧ Grows b2 b') ∧
      ((b.home = true ∧ r = none) ∨
        ∃ k tr, t = some tr ∧ (∀ r', r = some r' → r'.ub ≤ k) ∧ (∀ A, b.fixed = some A → A.ov.lookup sid = some (some k)) ∧
        (tr = .E k ∨ ∃ i, tr = .A i ∧ k = 0 ∧ i ∈ b'.stores)) := by
  unfold storeInto at h
  obtain ⟨r, b1, h1, h⟩ := bind_ok h
  obtain ⟨_, b2, h2, h⟩ := bind_ok h
  obtain ⟨_, b3, h3, h⟩ := bind_ok h
  rw [get_run] at h3; cases h3
  have g1 := g_regionE env e b r b1 h1
  have g2 : Grows b1 b2 := by
    cases r with
    | none => dsimp only at h2; rw [pure_run] at h2; cases h2; exact Grows.refl _
    | some r => exact g_letGo r _ _ _ h2
  have t2 : Top b1 b2 := by
    cases r with
    | none => dsimp only at h2; rw [pure_run] at h2; cases h2; exact Top.refl _
    | some r => exact (q_letGo r _ _ _ h2).top
  have hlet : ∀ r', r = some r' → letGo r' b1 = .ok ((), b2) := by intro r' e; subst e; exact h2
  have g12 := g1.trans g2
  by_cases hh : (b2.home && r.isNone) = true
  · simp only [hh, ↓reduceIte] at h
    rw [pure_run] at h; cases h
    simp only [Bool.and_eq_true, Option.isNone_iff_eq_none] at hh
    exact ⟨r, b1, h1, ⟨g2, t2⟩, fun r' e => ⟨_, hlet r' e, Grows.refl _⟩, Or.inl ⟨by rw [← g12.2.2.2.2.2.2.2.1]; exact hh.1, hh.2⟩⟩
  · simp only [hh, Bool.false_eq_true, ↓reduceIte] at h
    cases t with
    | none => exact (reject_ok h).elim
    | some tr =>
    cases tr with
    | E k =>
      dsimp only at h
      by_cases hc : (r.map Reg.ub).getD 0 > k ∧ r.isSome
      · simp only [hc] at h; exact (reject_ok h).elim
      · simp only [hc] at h
        have g3 := g_setAnn sid (some k) b2 () b' h
        refine ⟨r, b1, h1, ⟨g2.trans g3, t2.trans (q_setAnn sid (some k) b2 () b' h).top⟩, fun r' e => ⟨b2, hlet r' e, g3⟩, Or.inr ⟨k, _, rfl, ?_, ?_, Or.inl rfl⟩⟩
        · intro r' hr'; subst hr'; simp at hc; omega
        · intro A hA; exact setAnn_fixed (by rw [g12.2.2.1]; exact hA) h
    | A i =>
      dsimp only at h
      by_cases hc : (r.map Reg.ub).getD 0 > 0 ∧ r.isSome
      · simp only [hc] at h; exact (reject_ok h).elim
      · simp only [hc] at h
        obtain ⟨u, b4, h3, h4⟩ := bind_ok h
        have g3 := g_addMut i _ _ _ h3
        rw [addMut_run] at h3; cases h3
        have g4 := g_setAnn sid (some 0) _ () b' h4
        refine ⟨r, b1, h1, ⟨g2.trans (g3.trans g4), t2.trans ((q_setAnn sid (some 0) _ () b' h4).top)⟩, fun r' e => ⟨b2, hlet r' e, g3.trans g4⟩, Or.inr ⟨0, _, rfl, ?_, ?_,
          Or.inr ⟨i, rfl, rfl, g4.2.2.2.1 i (mem_union_right _ _ _ (by simp))⟩⟩⟩
        · intro r' hr'; subst hr'; simp at hc; omega
        · intro A hA; exact setAnn_fixed (by show b2.fixed = _; rw [g12.2.2.1]; exact hA) h4
    | M k => exact (reject_ok h).elim
    | B ps => exact (reject_ok h).elim
    | F _ _ _ _ => exact (reject_ok h).elim

omit [Cert] in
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
    (hcase : tr = .E k ∨ ∃ i', tr = .A i' ∧ k = 0 ∧ i' ∈ c.T) (htF : t ≠ .F) :
    i < s1.heap.size ∧ ty1 i = leadTy t ∧ objLev s1 i = some (fr.base + k) := by
  obtain ⟨hval, _, hc0⟩ := hf.2.2.2.2.1 x t w htx hl
  rw [hreg] at hc0
  obtain ⟨hi, hty⟩ := (valOK_out htF hval).2 i hiw
  refine ⟨hi, hty, ?_⟩
  rcases hcase with e | ⟨i', e, hk, hin⟩
  · subst e; exact hc0.1 i hiw
  · subst e; subst hk
    obtain ⟨w', hw', hiw'⟩ := hc0.1 i hiw
    obtain ⟨l, hl', _, hT⟩ := hf.2.2.2.2.2.1 i' w' hw' i hiw'
    rw [hl', hT hin, Nat.add_zero]

/-- What goes into a series, but for its level, which the claim of its region gives. -/
def ElemOK (s1 : St) (ty1 : Nat → Ty) (T : Ty) (v : Val) : Prop :=
  (T = .S → NoRef v) ∧ (∀ j, j ∈ refs v → j < s1.heap.size ∧ (T ≠ .SF → ty1 j = heldTy T)) ∧
  (T ≠ .SF → plainV v) ∧ (T = .SF → valOK s1 ty1 .F v)

/-- What goes into a series fits it: nothing for a series of number, and else series of number no
deeper, or a function value that stores into nothing it captured (W2, W2′). -/
theorem fits_of {s1 : St} {ty1 : Nat → Ty} {i : Nat} {v : Val} {base k : Nat}
    (hlev : objLev s1 i = some (base + k)) (he : ElemOK s1 ty1 (ty1 i) v)
    (h3 : ∀ j, j ∈ refs v → ∃ l, objLev s1 j = some l ∧ l ≤ base + k) (hk : Kept v) : Fits s1 ty1 i v := by
  refine ⟨he.1, fun j hj => ⟨(he.2.1 j hj).1, (he.2.1 j hj).2, ?_⟩, he.2.2.1, fun h => ⟨he.2.2.2 h, hk⟩⟩
  intro l hl
  rw [hlev] at hl; cases hl
  exact h3 j hj

theorem fits_noRef {s1 : St} {ty1 : Nat → Ty} {i : Nat} {v : Val} (h : NoRef v) : Fits s1 ty1 i v :=
  ⟨fun _ => h, fun j hj => (by rw [h.2] at hj; cases hj), fun _ => h.1, fun _ => ⟨Or.inl h, kept_plain h.1⟩⟩

theorem elem_fits {s1 : St} {ty1 : Nat → Ty} {v : Val} {t : Ty} {et : ETy}
    (het : elemOf t = some et) (hv : ValE s1 ty1 et v) : t ≠ .F ∧ ElemOK s1 ty1 (leadTy t) v := by
  cases t with
  | S =>
    simp [elemOf] at het; subst het
    exact ⟨by simp, fun _ => hv, fun j hj => (by rw [show refs v = [] from hv.2] at hj; cases hj), fun _ => hv.1, fun h => by cases h⟩
  | SS =>
    simp [elemOf] at het; subst het
    exact ⟨by simp, fun h => (by cases h), fun j hj => ⟨(hv.2 j hj).1, fun _ => (hv.2 j hj).2⟩, fun _ => hv.1, fun h => by cases h⟩
  | SB =>
    simp [elemOf] at het; subst het
    exact ⟨by simp, fun h => (by cases h), fun j hj => ⟨(hv.2 j hj).1, fun _ => (hv.2 j hj).2⟩, fun _ => hv.1, fun h => by cases h⟩
  | SX =>
    simp [elemOf] at het; subst het
    exact ⟨by simp, fun h => (by cases h), fun j hj => ⟨(hv.2 j hj).1, fun _ => (hv.2 j hj).2⟩, fun _ => hv.1, fun h => by cases h⟩
  | ST =>
    simp [elemOf] at het; subst het
    exact ⟨by simp, fun h => (by cases h), fun j hj => ⟨(hv.2 j hj).1, fun _ => (hv.2 j hj).2⟩, fun _ => hv.1, fun h => by cases h⟩
  | SF =>
    simp [elemOf] at het; subst het
    refine ⟨by simp, fun h => (by cases h), fun j hj => ⟨?_, fun h => absurd rfl h⟩, fun h => absurd rfl h, fun _ => hv⟩
    exact valOK_lt (t := .F) hv j hj
  | B => simp [elemOf] at het
  | C => simp [elemOf] at het
  | F => simp [elemOf] at het
  | MS => simp [elemOf] at het
  | X => simp [elemOf] at het
  | T => simp [elemOf] at het
  | P => simp [elemOf] at het
  | MM => simp [elemOf] at het
  | MB => simp [elemOf] at het
  | MT => simp [elemOf] at het

theorem levels_of_claim {s : St} {base : Nat} {args : List Val} {r : Option Reg} {v : Val} {k : Nat}
    (ha : ArgsOK s base args) (hc : claim s base args r v) (hub : ∀ r', r = some r' → r'.ub ≤ k) :
    ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ base + k := by
  intro j hj
  cases hr : r with
  | none => rw [hr] at hc; rw [hc.2] at hj; cases hj
  | some r' =>
    rw [hr] at hc
    obtain ⟨l, hl, hle⟩ := claim_le ha r' hc j hj
    exact ⟨l, hl, by have := hub r' hr; omega⟩

omit [Cert] in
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
  | clo _ _ _ _ =>
    simp only [grow, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get]
    split <;> rfl
  | cap _ _ =>
    simp only [grow, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get]
    split <;> rfl

omit [Cert] in
theorem append_nonobj {s : St} {o v : Val} (h : ∀ i, o ≠ .obj i) : append o v s = .error .halt s := by
  cases o with
  | obj i => exact absurd rfl (h i)
  | none => rfl
  | num => rfl
  | box _ => rfl
  | crate _ => rfl
  | clo _ _ _ _ => rfl
  | cap _ _ => rfl

omit [Cert] in
theorem firstElem_nonobj {s : St} {o : Val} (h : ∀ i, o ≠ .obj i) : firstElem o s = .error .halt s := by
  cases o with
  | obj i => exact absurd rfl (h i)
  | none => rfl
  | num => rfl
  | box _ => rfl
  | crate _ => rfl
  | clo _ _ _ _ => rfl
  | cap _ _ => rfl

omit [Cert] in
theorem firstElem_empty {s : St} {i : Nat} (hi : i < s.heap.size) (hw : s.heap[i].elems[0]? = none) :
    firstElem (.obj i) s = .error .halt s := by
  simp [firstElem, getObj, hi, hw, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get,
    pure, EStateM.pure, throw, throwThe, MonadExceptOf.throw, EStateM.throw]

/-- A write into a series, `appended` or `seted`: the frame is as it was. -/
theorem postS_write {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hx1 : Extends s ty ty1) (hi1 : Inv s1 ty1 (c :: cs)) (hfr1 : s1.frames = fr :: frs)
    (hs1 : s1.stack = s.stack) (hfu1 : s1.funcs = s.funcs) (han1 : s1.fix = s.fix) (hk1 : Keeps s s1 s.stack.size)
    (hsl : SameLev s1 s2) (hh : HeapOK s2 ty1) (har : s2.arenas = s1.arenas) (hst : s2.stack = s1.stack)
    (hov : s2.override = s1.override) (hfr : s2.frames = s1.frames) (hfa : s2.funcs = s1.funcs ∧ s2.fix = s1.fix) :
    PostS s ty c cs fr frs c.env s2 := by
  obtain ⟨ha, _, ho, hz, hfs⟩ := hi1
  refine ⟨ty1, fr, hx1, ?_, by rw [hfr, hfr1], rfl, rfl, rfl, by rw [hst, hs1], by rw [hfa.1, hfu1],
    by rw [hfa.2, han1], Keeps_trans hk1 (Keeps_of_sameLev hsl _)⟩
  rw [FC_env_self c]
  refine ⟨?_, hh, by rw [hov, ho], by rw [hst]; exact hz, ?_⟩
  · unfold ArenaOK at ha ⊢; rw [har, hst]; exact ha
  · rw [hfr, hst]; exact FramesOK_congr hsl _ _ _ hfs

/-- A store the checker accepted into the series `i` that the name `x` leads to: the value fits it,
and growing it changes nothing. -/
theorem store_fits {s s1 : St} {ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat}
    {x : String} {t : Ty} {w v : Val} {i : Nat} {b b' : BSt} {tr : Reg} {r : Option Reg}
    (hgb : GoodB p S A b) (hfix : s.fix = (A, Cert.home)) (han1 : s1.fix = s.fix)
    (hi1 : Inv s1 ty1 (c :: cs)) (hfr1 : s1.frames = fr :: frs)
    (htx : c.env.types.lookup x = some t) (htF : t ≠ .F) (hw : lookupIn fr.scopes x = some w) (hiw : i ∈ refs w)
    (hreg : c.env.region.lookup x = some tr) (hT : Within b' c)
    (hlet : ∀ r', r = some r' → ∃ b1 b2, letGo r' b1 = .ok ((), b2) ∧ Grows b2 b')
    (hst : (b.home = true ∧ r = none) ∨
      ∃ k tr', some tr = some tr' ∧ (∀ r', r = some r' → r'.ub ≤ k) ∧ (∀ A, b.fixed = some A → A.ov.lookup sid = some (some k)) ∧
        (tr' = .E k ∨ ∃ i, tr' = .A i ∧ k = 0 ∧ i ∈ b'.stores))
    (hcl : claim s1 fr.base c.args r v) (he : ElemOK s1 ty1 (leadTy t) v) (hi : i < s1.heap.size) :
    Fits s1 ty1 i v ∧ grow sid (.obj i) s1 = .ok () s1 := by
  have hfx : s1.ann = A ∧ s1.home = Cert.home := by
    have h := han1.trans hfix
    exact ⟨congrArg Prod.fst h, congrArg Prod.snd h⟩
  obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
  rcases hst with ⟨hh, hr⟩ | ⟨k, tr', e1, hub, hann, hcase⟩
  · subst hr
    exact ⟨fits_noRef hcl, grow_home (by rw [hfx.2, ← hgb.2.2.2]; exact hh) hi (hi1.2.1 i hi).1⟩
  · cases e1
    have hcase' : tr = .E k ∨ ∃ i', tr = .A i' ∧ k = 0 ∧ i' ∈ c.T := by
      rcases hcase with h | ⟨i', h1, h2, h3⟩
      · exact Or.inl h
      · exact Or.inr ⟨i', h1, h2, hT.1 i' h3⟩
    obtain ⟨_, htyi, hlev⟩ := store_level (i := i) hf htx hw hiw hreg hcase' htF
    have hkept : Kept v := by
      cases r with
      | none => exact kept_plain hcl.1
      | some r' =>
        obtain ⟨b1, b2, hl, hg⟩ := hlet r' rfl
        exact kept_of_letGo hf hcl hl (hT.back hg)
    refine ⟨fits_of hlev (by rw [htyi]; exact he) (levels_of_claim (argsOK_of_frameOK hf) hcl hub) hkept, ?_⟩
    have hann1 : annOf s1 sid = some k := by
      unfold annOf; rw [hfx.1, hann A hgb.2.2.1]; rfl
    exact grow_noop hfr1 hi1.2.2.1 hi (hi1.2.1 i hi).1 hann1 (stack_at_lev hi1.1 hlev hi)

theorem body_ins (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.ins sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.ins sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.ins sid x e) s) := by
  obtain ⟨t, et, hΓx, het, hte⟩ := typedStmt_ins ht
  obtain ⟨henv, hst⟩ := checkStmt_ins hc
  subst henv
  have htx : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓx
  obtain ⟨tr, hreg⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  rw [hreg] at hst
  obtain ⟨r, b1, hr, hsub, hlet, hstore⟩ := storeInto_ok hst
  have hlet' : ∀ r', r = some r' → ∃ b1 b2, letGo r' b1 = .ok ((), b2) ∧ Grows b2 b' := fun r' e => ⟨b1, hlet r' e⟩
  have hspec := hX s ty c cs fr frs e Γ et r b b1 hrun hE hte hr hgb (hT.back hsub.1)
  show SRes s ty c cs fr frs Rt false b' c.env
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
        SRes s ty c cs fr frs Rt false b' c.env ((chk w >>= fun o => grow sid o >>= fun _ => append o v) s1) := by
      intro w hw
      rw [bind_ok_run (chk_nonobj hw), bind_ok_run (grow_nonobj hw), append_nonobj hw]
      exact errS_halt
    cases w with
    | obj i =>
      obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
      rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
      have hi := objLev_lt hl
      obtain ⟨htF, hel⟩ := elem_fits het hve
      obtain ⟨hfits, hgrow⟩ := store_fits (sid := sid) hgb hrun.2.2.2 han1 hi1 hfr1 htx htF hw (by simp [refs])
        hreg hT hlet' hstore (hcl fr frs hrun.2.1) hel hi
      rw [bind_ok_run hgrow, append_run]
      exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_appended s1 i v) (HeapOK_appended hi1.2.1 hfits)
        rfl rfl rfl rfl ⟨rfl, rfl⟩
    | none => exact nonobj .none (fun _ h => by cases h)
    | num => exact nonobj .num (fun _ h => by cases h)
    | box u => exact nonobj (.box u) (fun _ h => by cases h)
    | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
    | clo a1 b1 u u' => exact nonobj (.clo a1 b1 u u') (fun _ h => by cases h)
    | cap u u' => exact nonobj (.cap u u') (fun _ h => by cases h)
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (hsub.2) hspec

theorem body_seti (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.seti sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.seti sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.seti sid x e) s) := by
  obtain ⟨t, et, hΓx, het, hte⟩ := typedStmt_seti ht
  obtain ⟨henv, hst⟩ := checkStmt_seti hc
  subst henv
  have htx : c.env.types.lookup x = some t := by rw [← hE.1 x]; exact hΓx
  obtain ⟨tr, hreg⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  rw [hreg] at hst
  obtain ⟨r, b1, hr, hsub, hlet, hstore⟩ := storeInto_ok hst
  have hlet' : ∀ r', r = some r' → ∃ b1 b2, letGo r' b1 = .ok ((), b2) ∧ Grows b2 b' := fun r' e => ⟨b1, hlet r' e⟩
  have hspec := hX s ty c cs fr frs e Γ et r b b1 hrun hE hte hr hgb (hT.back hsub.1)
  show SRes s ty c cs fr frs Rt false b' c.env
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
        SRes s ty c cs fr frs Rt false b' c.env ((chk w >>= fun o => firstElem o >>= fun _ =>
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
      have hi := objLev_lt hl
      obtain ⟨htF, hel⟩ := elem_fits het hve
      obtain ⟨hfits, hgrow⟩ := store_fits (sid := sid) hgb hrun.2.2.2 han1 hi1 hfr1 htx htF hw (by simp [refs])
        hreg hT hlet' hstore (hcl fr frs hrun.2.1) hel hi
      cases hw0 : s1.heap[i].elems[0]? with
      | none =>
        rw [bind_err_run (firstElem_empty hi hw0)]
        exact errS_halt
      | some w0 =>
        rw [bind_ok_run (firstElem_run hi hw0)]
        exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_seted s1 i v 0) (HeapOK_seted hi1.2.1 hfits)
          rfl rfl rfl rfl ⟨rfl, rfl⟩
    | none => exact nonobj .none (fun _ h => by cases h)
    | num => exact nonobj .num (fun _ h => by cases h)
    | box u => exact nonobj (.box u) (fun _ h => by cases h)
    | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
    | clo a1 b1 u u' => exact nonobj (.clo a1 b1 u u') (fun _ h => by cases h)
    | cap u u' => exact nonobj (.cap u u') (fun _ h => by cases h)
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (hsub.2) hspec

omit [Cert] in
theorem typedStmt_insitem {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.insitem sid x e) = some Γ') : Γ.lookup x = some .SS ∧ typeE fs Γ e = some .N := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; exact hc
  · cases h

omit [Cert] in
theorem typedStmt_putf {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid k : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.putf sid x k e) = some Γ') : Γ.lookup x = some .P ∧ typeE fs Γ e = some .S := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; exact hc
  · cases h

omit [Cert] in
theorem typedStmt_put {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid k : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.put sid x k e) = some Γ') :
    ∃ m t, Γ.lookup x = some m ∧ mapVal m = some t ∧ typeE fs Γ e = some t.e := by
  simp only [typedStmt] at h
  split at h
  · rename_i t ht
    obtain ⟨m, h1, h2⟩ := Option.bind_eq_some_iff.mp ht
    split at h
    · rename_i hc; exact ⟨m, t, h1, h2, by simpa using hc⟩
    · cases h
  · cases h

/-- A map's value fits where the map's values go. -/
theorem mapElem_fits {s : St} {ty : Nat → Ty} {m t : Ty} {v : Val} (h : mapVal m = some t) (hv : ValE s ty t.e v) :
    ElemOK s ty (leadTy m) v := by
  obtain ⟨_, hF, hSF, hl⟩ := mapVal_held h
  obtain ⟨hp, hr⟩ := valOK_out hF (valOK_of_valE t hv)
  exact ⟨fun h' => (by cases m <;> simp [mapVal] at h <;> cases h'), fun j hj => ⟨(hr j hj).1, fun _ => (hr j hj).2.trans hl.symm⟩,
    fun _ => hp, fun h' => absurd h' hSF⟩

/-- B30: a store into a map, judged as one into a series. A key it has is given the new value, where
it is; a new key grows both buffers, at home, and the value is put after the last. -/
theorem body_put (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid k : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.put sid x k e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.put sid x k e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.put sid x k e) s) := by
  obtain ⟨tm, tv, hΓx, hmv, hte⟩ := typedStmt_put ht
  obtain ⟨henv, hst⟩ := checkStmt_put hc
  subst henv
  have htx : c.env.types.lookup x = some tm := by rw [← hE.1 x]; exact hΓx
  obtain ⟨tr, hreg⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  rw [hreg] at hst
  obtain ⟨r, b1, hr, hsub, hlet, hstore⟩ := storeInto_ok hst
  have hlet' : ∀ r', r = some r' → ∃ b1 b2, letGo r' b1 = .ok ((), b2) ∧ Grows b2 b' := fun r' e => ⟨b1, hlet r' e⟩
  have hspec := hX s ty c cs fr frs e Γ tv.e r b b1 hrun hE hte hr hgb (hT.back hsub.1)
  show SRes s ty c cs fr frs Rt false b' c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => chk w >>= fun o => match o with
      | .obj i => getObj i >>= fun ob => match ob.at k with
        | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
        | none => grow sid (.obj i) >>= fun _ => pushKey (.obj i) k >>= fun _ => append (.obj i) v
      | _ => throw .halt) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, _⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    cases w with
    | obj i =>
      obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
      have hi := objLev_lt hl
      have hg : getObj i s1 = .ok s1.heap[i] s1 := by
        simp [getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
      rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
      show SRes s ty c cs fr frs Rt false b' c.env ((getObj i >>= fun ob => match ob.at k with
        | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
        | none => grow sid (.obj i) >>= fun _ => pushKey (.obj i) k >>= fun _ => append (.obj i) v) s1)
      rw [bind_ok_run hg]
      have hel := mapElem_fits hmv hve
      obtain ⟨hfits, hgrow⟩ := store_fits (sid := sid) hgb hrun.2.2.2 han1 hi1 hfr1 htx (mapVal_held hmv).1 hw (by simp [refs])
        hreg hT hlet' hstore (hcl fr frs hrun.2.1) hel hi
      cases hk : s1.heap[i].at k with
      | some j =>
        exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_seted s1 i v j) (HeapOK_seted hi1.2.1 hfits)
          rfl rfl rfl rfl ⟨rfl, rfl⟩
      | none =>
        show SRes s ty c cs fr frs Rt false b' c.env
          ((grow sid (.obj i) >>= fun _ => pushKey (.obj i) k >>= fun _ => append (.obj i) v) s1)
        rw [bind_ok_run hgrow, bind_ok_run (rfl : pushKey (.obj i) k s1 = .ok () (keyed s1 i k)), append_run]
        have hl1 := SameLev_keyed s1 i k
        exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (hl1.trans (SameLev_appended (keyed s1 i k) i v))
          (HeapOK_appended (HeapOK_keyed hi1.2.1 i k) (Fits_congr hl1 hfits)) rfl rfl rfl rfl ⟨rfl, rfl⟩
    | none => exact errS_halt
    | num => exact errS_halt
    | box _ => exact errS_halt
    | crate _ => exact errS_halt
    | clo _ _ _ _ => exact errS_halt
    | cap _ _ => exact errS_halt
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (hsub.2) hspec

/-- B39: the same through a pouch's one field. -/
theorem body_putf (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid k : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.putf sid x k e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.putf sid x k e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.putf sid x k e) s) := by
  obtain ⟨hΓx, hte⟩ := typedStmt_putf ht
  obtain ⟨henv, hst⟩ := checkStmt_putf hc
  subst henv
  have htx : c.env.types.lookup x = some .P := by rw [← hE.1 x]; exact hΓx
  obtain ⟨tr, hreg⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  rw [hreg] at hst
  obtain ⟨r, b1, hr, hsub, hlet, hstore⟩ := storeInto_ok hst
  have hlet' : ∀ r', r = some r' → ∃ b1 b2, letGo r' b1 = .ok ((), b2) ∧ Grows b2 b' := fun r' e => ⟨b1, hlet r' e⟩
  have hspec := hX s ty c cs fr frs e Γ .S r b b1 hrun hE hte hr hgb (hT.back hsub.1)
  show SRes s ty c cs fr frs Rt false b' c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => match w with
      | .box o0 => chk o0 >>= fun o => match o with
        | .obj i => getObj i >>= fun ob => match ob.at k with
          | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
          | none => grow sid (.obj i) >>= fun _ => pushKey (.obj i) k >>= fun _ => append (.obj i) v
        | _ => throw .halt
      | _ => throw .halt) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, _⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    cases w with
    | box o0 =>
      cases o0 with
      | obj i =>
        obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
        have hi := objLev_lt hl
        have hg : getObj i s1 = .ok s1.heap[i] s1 := by
          simp [getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
        show SRes s ty c cs fr frs Rt false b' c.env ((chk (.obj i) >>= fun o => match o with
          | .obj i => getObj i >>= fun ob => match ob.at k with
            | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
            | none => grow sid (.obj i) >>= fun _ => pushKey (.obj i) k >>= fun _ => append (.obj i) v
          | _ => throw .halt) s1)
        rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
        show SRes s ty c cs fr frs Rt false b' c.env ((getObj i >>= fun ob => match ob.at k with
          | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
          | none => grow sid (.obj i) >>= fun _ => pushKey (.obj i) k >>= fun _ => append (.obj i) v) s1)
        rw [bind_ok_run hg]
        have hel : ElemOK s1 ty1 (leadTy .P) v :=
          ⟨fun h => (by cases h), fun j hj => ⟨(hve.2 j hj).1, fun _ => (hve.2 j hj).2⟩, fun _ => hve.1, fun h => by cases h⟩
        obtain ⟨hfits, hgrow⟩ := store_fits (sid := sid) hgb hrun.2.2.2 han1 hi1 hfr1 htx (by simp) hw (by simp [refs])
          hreg hT hlet' hstore (hcl fr frs hrun.2.1) hel hi
        cases hk : s1.heap[i].at k with
        | some j =>
          exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_seted s1 i v j) (HeapOK_seted hi1.2.1 hfits)
            rfl rfl rfl rfl ⟨rfl, rfl⟩
        | none =>
          show SRes s ty c cs fr frs Rt false b' c.env
            ((grow sid (.obj i) >>= fun _ => pushKey (.obj i) k >>= fun _ => append (.obj i) v) s1)
          rw [bind_ok_run hgrow, bind_ok_run (rfl : pushKey (.obj i) k s1 = .ok () (keyed s1 i k)), append_run]
          have hl1 := SameLev_keyed s1 i k
          exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (hl1.trans (SameLev_appended (keyed s1 i k) i v))
            (HeapOK_appended (HeapOK_keyed hi1.2.1 i k) (Fits_congr hl1 hfits)) rfl rfl rfl rfl ⟨rfl, rfl⟩
      | none => exact errS_halt
      | num => exact errS_halt
      | box _ => exact errS_halt
      | crate _ => exact errS_halt
      | clo _ _ _ _ => exact errS_halt
      | cap _ _ => exact errS_halt
    | none => exact errS_halt
    | num => exact errS_halt
    | obj _ => exact errS_halt
    | crate _ => exact errS_halt
    | clo _ _ _ _ => exact errS_halt
    | cap _ _ => exact errS_halt
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (hsub.2) hspec

/-- `Insert e into item 1 of x.` The item's region is weakened, and B5 to B7 store only into a series
exactly here or a parameter, so the checker refuses every one, but where a series grows in its own
arena: there, a number goes anywhere. -/
theorem body_insitem (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame}
    {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx} {Rt : Option Ty} {lp tr : Bool} {cg : Nat}
    {b b' : BSt} {env' : Env} (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.insitem sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.insitem sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.insitem sid x e) s) := by
  obtain ⟨hΓx, hte⟩ := typedStmt_insitem ht
  have htx : c.env.types.lookup x = some .SS := by rw [← hE.1 x]; exact hΓx
  obtain ⟨t, b0, h1, h2, henv⟩ := checkStmt_insitem hc
  subst henv
  rw [regionE_item] at h1; cases h1
  obtain ⟨r, b1, hr, hg, _, hst⟩ := storeInto_ok h2
  have hhome : b.home = true ∧ r = none := by
    rcases hst with h | ⟨k, tr, e1, _, _, hcase⟩
    · exact h
    · exfalso
      simp only [htx] at e1
      cases hrx : c.env.region.lookup x with
      | none => rw [hrx] at e1; cases e1
      | some r0 =>
        rw [hrx] at e1
        have e2 : r0.weaken = tr := by simpa using e1
        subst e2
        rcases hcase with h | ⟨i, h, _⟩ <;> cases r0 <;> simp [Reg.weaken] at h
  obtain ⟨hh, hrn⟩ := hhome
  subst hrn
  have hspec := hX s ty c cs fr frs e Γ .N none b b1 hrun hE hte hr hgb (hT.back hg.1)
  show SRes s ty c cs fr frs Rt false b' c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => chk w >>= fun outer => firstElem outer >>= fun u => chk u >>= fun o =>
      grow sid o >>= fun _ => append o v) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, _, hve, _⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    have hhome1 : s1.home = true := by
      have h := han1.trans hrun.2.2.2
      have h' : s1.home = Cert.home := congrArg Prod.snd h
      rw [h', ← hgb.2.2.2]; exact hh
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    have nonobj : ∀ w : Val, (∀ i, w ≠ .obj i) →
        SRes s ty c cs fr frs Rt false b' c.env ((chk w >>= fun outer => firstElem outer >>= fun u => chk u >>= fun o =>
          grow sid o >>= fun _ => append o v) s1) := by
      intro w hw
      rw [bind_ok_run (chk_nonobj hw), bind_err_run (firstElem_nonobj hw)]
      exact errS_halt
    cases w with
    | obj i =>
      obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
      have hi := objLev_lt hl
      rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
      cases hw0 : s1.heap[i].elems[0]? with
      | none => rw [bind_err_run (firstElem_empty hi hw0)]; exact errS_halt
      | some u =>
        rw [bind_ok_run (firstElem_run hi hw0)]
        have nonobj' : ∀ u : Val, (∀ i, u ≠ .obj i) →
            SRes s ty c cs fr frs Rt false b' c.env ((chk u >>= fun o => grow sid o >>= fun _ => append o v) s1) := by
          intro u hu
          rw [bind_ok_run (chk_nonobj hu), bind_ok_run (grow_nonobj hu), append_nonobj hu]
          exact errS_halt
        have hmem := mem_of_getElem0 hw0
        cases u with
        | obj i2 =>
          obtain ⟨_, _, hlev⟩ := (hi1.2.1 i hi).2.2.2.1 _ hmem i2 (by simp [refs])
          obtain ⟨l2, hl2, _⟩ := hlev l hl
          have hi2 := objLev_lt hl2
          rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl2), bind_ok_run (grow_home hhome1 hi2 (hi1.2.1 i2 hi2).1), append_run]
          exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_appended s1 i2 v)
            (HeapOK_appended hi1.2.1 (fits_noRef hve)) rfl rfl rfl rfl ⟨rfl, rfl⟩
        | none => exact nonobj' .none (fun _ h => by cases h)
        | num => exact nonobj' .num (fun _ h => by cases h)
        | box u => exact nonobj' (.box u) (fun _ h => by cases h)
        | crate u => exact nonobj' (.crate u) (fun _ h => by cases h)
        | clo a1 b1 u u' => exact nonobj' (.clo a1 b1 u u') (fun _ h => by cases h)
        | cap u u' => exact nonobj' (.cap u u') (fun _ h => by cases h)
    | none => exact nonobj .none (fun _ h => by cases h)
    | num => exact nonobj .num (fun _ h => by cases h)
    | box u => exact nonobj (.box u) (fun _ h => by cases h)
    | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
    | clo a1 b1 u u' => exact nonobj (.clo a1 b1 u u') (fun _ h => by cases h)
    | cap u u' => exact nonobj (.cap u u') (fun _ h => by cases h)
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (hg.2) hspec

omit [Cert] in
theorem typedStmt_rabbit {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {body : List Stmt}
    (h : typedStmt fs Rt lp tr Γ (.rabbit sid body) = some Γ') : typedStmts fs Rt lp tr Γ body = true := by
  simp only [typedStmt] at h
  split at h
  · assumption
  · cases h

omit [Cert] in
theorem typedStmt_ite {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {yes no : List Stmt}
    (h : typedStmt fs Rt lp tr Γ (.ite sid yes no) = some Γ') :
    typedStmts fs Rt lp tr Γ yes = true ∧ typedStmts fs Rt lp tr Γ no = true := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simpa using hc
  · cases h

omit [Cert] in
theorem pushScope_run {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) :
    pushScope s = .ok () { s with frames := { fr with scopes := [] :: fr.scopes } :: frs } := by
  show EStateM.bind frame (fun fr => setFrame { fr with scopes := [] :: fr.scopes }) s = _
  unfold EStateM.bind
  rw [frame_run hfr]
  show EStateM.Result.ok () { s with frames := match s.frames with
    | _ :: rest => _ :: rest
    | [] => _ } = _
  rw [hfr]

omit [Cert] in
theorem popScope_run {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) :
    popScope s = .ok () { s with frames := { fr with scopes := fr.scopes.drop 1 } :: frs } := by
  show EStateM.bind frame (fun fr => setFrame { fr with scopes := fr.scopes.drop 1 }) s = _
  unfold EStateM.bind
  rw [frame_run hfr]
  show EStateM.Result.ok () { s with frames := match s.frames with
    | _ :: rest => _ :: rest
    | [] => _ } = _
  rw [hfr]

omit [Cert] in
theorem choose_run (s : St) :
    choose s = .ok (s.choices[s.pos]?.getD false) { s with asked := s.asked + 1, pos := s.pos + 1 } := rfl

omit [Cert] in
theorem res_mono {α : Type} {Q Q' : α → St → Prop} {E E' : Stop → St → Prop} {r : EStateM.Result Stop St α}
    (hq : ∀ a s, Q a s → Q' a s) (he : ∀ e s, E e s → E' e s) (h : Res Q E r) : Res Q' E' r := by
  cases r with
  | ok a s => exact hq a s h
  | error e s => exact he e s h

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

omit [Cert] in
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

theorem recvOK_keeps {s s' : St} {ty : Nat → Ty} {c : FC} {scs : List (List (String × Val))} {base K : Nat}
    (hk : Keeps s s' K) (hb : base < K) (h : RecvOK c scs s ty base) : RecvOK c scs s' ty base := by
  intro hm
  obtain ⟨w, hw, hval, hlev, hsub⟩ := h hm
  refine ⟨w, hw, valOK_move hk.1 (fun _ _ => rfl) hval, fun j hj => ?_, hsub⟩
  · obtain ⟨l, hl, hle⟩ := hlev j hj; exact ⟨l, hk.2 j l hl (by omega), hle⟩

omit [Cert] in
theorem list_split2 {α : Type} : ∀ (l : List α), 2 ≤ l.length → ∃ L p q, l = L ++ [p, q]
  | [], h => by simp at h
  | [_], h => by simp at h
  | [p, q], _ => ⟨[], p, q, rfl⟩
  | x :: y :: z :: rest, _ => by
    obtain ⟨L, p, q, e⟩ := list_split2 (y :: z :: rest) (by simp)
    exact ⟨x :: L, p, q, by rw [e]; rfl⟩

omit [Cert] in
theorem typedStmt_setf {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.setf sid x e) = some Γ') :
    ∃ t u, Γ.lookup x = some t ∧ fieldTy t = some u ∧ typeE fs Γ e = some u.e := by
  simp only [typedStmt] at h
  split at h
  · rename_i u hu
    split at h
    · rename_i hc
      obtain ⟨t, h1, h2⟩ := Option.bind_eq_some_iff.mp hu
      exact ⟨t, u, h1, h2, by simpa using hc⟩
    · cases h
  · cases h

omit [Cert] in
theorem typedStmt_insf {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.insf sid x e) = some Γ') :
    ∃ t u et, Γ.lookup x = some t ∧ fieldTy t = some u ∧ elemOf u = some et ∧ typeE fs Γ e = some et := by
  simp only [typedStmt] at h
  split at h
  · rename_i et hu
    split at h
    · rename_i hc
      obtain ⟨u, h1, h3⟩ := Option.bind_eq_some_iff.mp hu
      obtain ⟨t, h1, h2⟩ := Option.bind_eq_some_iff.mp h1
      exact ⟨t, u, et, h1, h2, h3, by simpa using hc⟩
    · cases h
  · cases h

omit [Cert] in
theorem typedStmt_setin {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.setin sid x e) = some Γ') : Γ.lookup x = some .C ∧ typeE fs Γ e = some .B := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; exact hc
  · cases h

omit [Cert] in
theorem typedStmt_callm {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {f : String}
    {args : List String} (h : typedStmt fs Rt lp tr Γ (.callm sid f args) = some Γ') :
    ∃ fn, fs.find? (·.name == f) = some fn ∧ isMethod fn.name = true ∧ fallible fn.name = false ∧ argsTyped Γ fn.params args = true := by
  simp only [typedStmt] at h
  split at h
  · rename_i fn hfn
    split at h
    · rename_i ha; simp at ha; exact ⟨fn, hfn, ha.1.1, ha.1.2, ha.2⟩
    · cases h
  · cases h

/-- `x`'s field given a value (B14): `x` now holds an object leading where the value does, no deeper
than `x`'s slot. -/
theorem field_assign {s1 : St} {ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {x : String} {t : Ty} {v nv : Val} {r : Option Reg}
    (hi1 : Inv s1 ty1 (c :: cs)) (hfr1 : s1.frames = fr :: frs) (htx : c.env.types.lookup x = some t)
    (hval : valOK s1 ty1 t nv) (hpl : plainV nv) (hrefs : ∀ j, j ∈ refs nv → j ∈ refs v) (hcl : claim s1 fr.base c.args r v)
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
  have hnew := FrameOK_assign hf htx hsl hval (fun j hj => hw j (hrefs j hj)) (claim_mono hpl hrefs r hcl) hk hl
  have hsl2 : SameLev s1 { s1 with frames := { fr with scopes := scs' } :: frs } := sameLev_of rfl rfl
  have hlen : scs'.length = fr.scopes.length := by
    have := congrArg List.length hk; simpa using this
  exact ⟨{ fr with scopes := scs' }, assign_run hfr1 has,
    ⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, FrameOK_congr hsl2 hnew, FramesOK_congr hsl2 _ _ _ hfs⟩,
    rfl, by simp only [List.map_drop, hk], hlen⟩

theorem body_setf (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.setf sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.setf sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.setf sid x e) s) := by
  obtain ⟨tx, u, hΓx, hfu, hte⟩ := typedStmt_setf ht
  obtain ⟨r, b1, hr, henv, hub, hmk⟩ := checkStmt_setf hc
  subst henv
  have htx : c.env.types.lookup x = some tx := by rw [← hE.1 x]; exact hΓx
  have g2 := g_markOne x b1 () b' hmk
  have hspec := hX s ty c cs fr frs e Γ u.e r b b1 hrun hE hte hr hgb (hT.back g2)
  show SRes s ty c cs fr frs Rt false b' _ ((evalE g e >>= fun v => lookup x >>= fun w => match w with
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
    | box w0 =>
      obtain ⟨fr', ha, hinv, hb, hk, hl⟩ :=
        field_assign (nv := .box v) (v := v) hi1 hfr1 htx (valOK_box hfu (valOK_of_valE u hve))
          (valOK_field hfu (valOK_of_valE u hve)).1 (fun _ h => h) (hcl fr frs hrun.2.1) hub
      show SRes s ty c cs fr frs Rt false b' _ (assign x (.box v) s1)
      rw [ha]
      exact ⟨ty1, fr', hx1, hinv, rfl, hb, hk, hl, hs1, hfu1, han1, hk1⟩
    | none => exact errS_halt
    | num => exact errS_halt
    | obj _ => exact errS_halt
    | crate _ => exact errS_halt
    | clo _ _ _ _ => exact errS_halt
    | cap _ _ => exact errS_halt
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz ((q_markOne x _ _ _ hmk).top) hspec

theorem body_setin (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.setin sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.setin sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.setin sid x e) s) := by
  obtain ⟨hΓx, hte⟩ := typedStmt_setin ht
  obtain ⟨r, b1, hr, henv, hub, hmk⟩ := checkStmt_setin hc
  subst henv
  have htx : c.env.types.lookup x = some .C := by rw [← hE.1 x]; exact hΓx
  have g2 := g_markOne x b1 () b' hmk
  have hspec := hX s ty c cs fr frs e Γ .B r b b1 hrun hE hte hr hgb (hT.back g2)
  show SRes s ty c cs fr frs Rt false b' _ ((evalE g e >>= fun v => lookup x >>= fun w => match w with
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
        field_assign (nv := .crate v) (v := v) hi1 hfr1 htx hve hve.1 (fun _ h => h) (hcl fr frs hrun.2.1) hub
      show SRes s ty c cs fr frs Rt false b' _ (assign x (.crate v) s1)
      rw [ha]
      exact ⟨ty1, fr', hx1, hinv, rfl, hb, hk, hl, hs1, hfu1, han1, hk1⟩
    | none => exact errS_halt
    | num => exact errS_halt
    | obj _ => exact errS_halt
    | box _ => exact errS_halt
    | clo _ _ _ _ => exact errS_halt
    | cap _ _ => exact errS_halt
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz ((q_markOne x _ _ _ hmk).top) hspec

theorem body_insf (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.insf sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.insf sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.insf sid x e) s) := by
  obtain ⟨tx, u, et, hΓx, hfu, het, hte⟩ := typedStmt_insf ht
  obtain ⟨htF, _, _, hl1, hl2⟩ := fieldTy_lead hfu
  obtain ⟨henv, hst⟩ := checkStmt_insf hc
  subst henv
  have htx : c.env.types.lookup x = some tx := by rw [← hE.1 x]; exact hΓx
  obtain ⟨tr, hreg⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  rw [hreg] at hst
  obtain ⟨r, b1, hr, hsub, hlet, hstore⟩ := storeInto_ok hst
  have hlet' : ∀ r', r = some r' → ∃ b1 b2, letGo r' b1 = .ok ((), b2) ∧ Grows b2 b' := fun r' e => ⟨b1, hlet r' e⟩
  have hspec := hX s ty c cs fr frs e Γ et r b b1 hrun hE hte hr hgb (hT.back hsub.1)
  show SRes s ty c cs fr frs Rt false b' c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => match w with
      | .box o0 => chk o0 >>= fun o => grow sid o >>= fun _ => append o v
      | _ => throw .halt) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, _⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    have nonobj : ∀ o0 : Val, (∀ i, o0 ≠ .obj i) →
        SRes s ty c cs fr frs Rt false b' c.env ((chk o0 >>= fun o => grow sid o >>= fun _ => append o v) s1) := by
      intro o0 ho
      rw [bind_ok_run (chk_nonobj ho), bind_ok_run (grow_nonobj ho), append_nonobj ho]
      exact errS_halt
    cases w with
    | box o0 =>
      show SRes s ty c cs fr frs Rt false b' c.env ((chk o0 >>= fun o => grow sid o >>= fun _ => append o v) s1)
      cases o0 with
      | obj i =>
        obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
        rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
        obtain ⟨hfits, hgrow⟩ := store_fits (sid := sid) hgb hrun.2.2.2 han1 hi1 hfr1 htx htF hw
          (by simp [refs]) hreg hT hlet' hstore (hcl fr frs hrun.2.1)
          (by have h := (elem_fits het hve).2; rw [hl2, ← hl1] at h; exact h) (objLev_lt hl)
        rw [bind_ok_run hgrow, append_run]
        exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_appended s1 i v) (HeapOK_appended hi1.2.1 hfits)
          rfl rfl rfl rfl ⟨rfl, rfl⟩
      | none => exact nonobj .none (fun _ h => by cases h)
      | num => exact nonobj .num (fun _ h => by cases h)
      | box u => exact nonobj (.box u) (fun _ h => by cases h)
      | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
      | clo a1 b1 u u' => exact nonobj (.clo a1 b1 u u') (fun _ h => by cases h)
      | cap u u' => exact nonobj (.cap u u') (fun _ h => by cases h)
    | none => exact errS_halt
    | num => exact errS_halt
    | obj _ => exact errS_halt
    | crate _ => exact errS_halt
    | clo _ _ _ _ => exact errS_halt
    | cap _ _ => exact errS_halt
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (hsub.2) hspec

/-- A name given a value leading only where its old one did: the frame is as well formed. -/
theorem FrameOK_assign_sub {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) {x : String} {t : Ty} {v0 w : Val}
    (hx : c.env.types.lookup x = some t) (hv0 : lookupIn fr.scopes x = some v0) (hval : valOK s ty t w) (hpl : plainV w)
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
    exact ⟨hval, ⟨sl, hs, hsd, fun j hj => hw j (hsub j hj)⟩, claim_mono hpl hsub _ hc⟩
  · simp only [e, ↓reduceIte] at hl'
    exact h5 y t' v' ht hl'

/-- B16 and the copy back: a method called on a receiver it may set. -/
theorem body_callm (hW : World p S A) (hC : SpecCall p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {f : String} {args : List String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.callm sid f args) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.callm sid f args) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c) (hO : OneOK c.meth c.O c.env) (hm : b.method = c.meth)
    (hO' : OneOK c.meth c.O env') (hS' : Stable c.env env') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.callm sid f args) s) := by
  obtain ⟨fn, hfn, hmeth, hnf, hat⟩ := typedStmt_callm ht
  obtain ⟨bc, hcm, eb⟩ := checkStmt_callm hc
  obtain ⟨fn', sm, hfn', hsm, bh, b1, hho, h1, h2⟩ := callMB_ok hcm
  have hTc : Within bc c := by rw [eb] at hT; exact hT
  rw [hgb.1, hfn] at hfn'; cases hfn'
  rw [hgb.2.1] at hsm
  have hmem : fn ∈ p.funcs := List.mem_of_find?_eq_some hfn
  have hrecvP : fn.params[0]? = some ("one", .B) := by
    have hname : fn.name = f := by have := List.find?_some hfn; simpa using this
    have hr := (hW.cert fn sm hmem (by rw [hname]; exact hsm)).recv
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
        have := (hO (by rw [← hm, ← (g_handOver _ _ _ _ _ _ _ _ hho).2.2.2.2.2.1.1]; exact hm1)).2.1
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
  have hgh : Grows bh bc := by
    refine Grows.trans ?_ (g_checkMut _ _ _ _ _ _ h2)
    cases hs : sm.setone
    · rw [hs] at h1; simp only [Bool.false_eq_true, ↓reduceIte] at h1; exact GrowsM.pure _ _ _ _ h1
    · rw [hs] at h1; simp only [↓reduceIte] at h1; exact g_setOne _ _ _ _ _ h1
  obtain ⟨vs, hvs, hvi, hfit⟩ := call_args hrun.1 hrun.2.1 hE hat henv1 hho hgh h2 hTc
  have hcall := hC s ty c cs fr frs f fn sm vs hrun hfn hsm hfit
  -- what the method left in its receiver, put back, however it was left
  have back : ∀ (o : Option Val) (s1 : St) (ty1 : Nat → Ty), Extends s ty ty1 → Inv s1 ty1 (c :: cs) → s1.frames = s.frames →
      s1.stack = s.stack → s1.funcs = s.funcs → s1.fix = s.fix → Keeps s s1 s.stack.size →
      RecvRes fn sm vs s1 ty1 (s.stack.size - 1) o →
      ∃ s2, putBack (recv :: rest) o s1 = .ok () s2 ∧ PostS s ty c cs fr frs env' s2 := by
    intro o s1 ty1 hx1 hi1 hf1 hs1 hfu1 han1 hk1 hrr
    obtain ⟨w, hw2, hvalw, hlevw, hsubw⟩ := hrr.2 hmeth
    subst hw2
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨v0, hv0, _, _, _⟩ := name_facts hf hrecvT
    have hin : recv ∈ (fr.scopes.map keys).flatten := (hf.2.2.1 recv).mp (by rw [hrecvT]; rfl)
    obtain ⟨scs', has, hk, hl⟩ := assignIn_spec fr.scopes recv w hin
    refine ⟨_, show putBack (recv :: rest) (some w) s1 = _ from assign_run hfr1 has, ?_⟩
    have hsl2 : SameLev s1 { s1 with frames := { fr with scopes := scs' } :: frs } := sameLev_of rfl rfl
    have hlen2 : scs'.length = fr.scopes.length := by have := congrArg List.length hk; simpa using this
    have hnew : FrameOK s1 ty1 { fr with scopes := scs' } { c with env := env' } (s1.stack.size - 1) := by
      cases hs : sm.setone
      · have e' := hsetfacts.1 hs; subst e'
        rw [FC_env_self c]
        obtain ⟨v0', hv0', hl0⟩ := hvi 0 recv rfl
        rw [hv0] at hl0; cases hl0
        exact FrameOK_assign_sub hf hrecvT hv0 hvalw hvalw.1 (fun j hj => by
          obtain ⟨v1, hv1, hj1⟩ := hsubw hs j hj; rw [hv0'] at hv1; cases hv1; exact hj1) hk hl
      · obtain ⟨e', hslot⟩ := hsetfacts.2 hs; subst e'
        have hd := hf.1
        refine FrameOK_assign (r := some (.M c.env.d)) hf hrecvT hslot hvalw ?_ ⟨?_, hvalw.1⟩ hk hl
        · intro j hj; obtain ⟨l, hl', hle⟩ := hlevw j hj; exact ⟨l, hl', by rw [hs1] at hd; omega⟩
        · intro j hj; obtain ⟨l, hl', hle⟩ := hlevw j hj; exact ⟨l, hl', by rw [hs1] at hd; omega⟩
    exact ⟨ty1, { fr with scopes := scs' }, hx1,
      ⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, FrameOK_congr hsl2 hnew, FramesOK_congr hsl2 _ _ _ hfs⟩,
      rfl, rfl, by simp only [List.map_drop, hk], hlen2, hs1, hfu1, han1, hk1⟩
  show SRes s ty c cs fr frs Rt false b' env' ((lookupAll (recv :: rest) >>= fun vs => tryCatch (callF g f vs) (fun
      | .raised o => putBack (recv :: rest) o >>= fun _ => throw (.raised none)
      | e => throw e) >>= fun r => putBack (recv :: rest) r.2) s)
  rw [bind_ok_run hvs]
  cases hcf : callF g f vs s with
  | ok rv s1 =>
    rw [hcf] at hcall
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, _, _, hrr⟩ := hcall
    obtain ⟨s2, h2', hp⟩ := back rv.2 s1 ty1 hx1 hi1 hf1 hs1 hfu1 han1 hk1 hrr
    rw [bind_ok_run (a := rv) (s1 := s1) (by rw [tryCatch_run, hcf]), h2']
    exact hp
  | error e1 s1 =>
    rw [hcf] at hcall
    rcases hcall with h | ⟨_, h, _⟩ | ⟨o, h, ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hrr⟩
    · subst h
      rw [bind_err_run (e := .halt) (s1 := s1) (by rw [tryCatch_run, hcf]; rfl)]
      exact errS_halt
    · rw [hnf] at h; cases h
    · subst h
      obtain ⟨s2, h2', hp⟩ := back o s1 ty1 hx1 hi1 hf1 hs1 hfu1 han1 hk1 hrr
      rw [bind_err_run (e := .raised none) (s1 := s2) (by
        rw [tryCatch_run, hcf]
        show (putBack (recv :: rest) o >>= fun _ => throw (.raised none) : M (Val × Option Val)) s1 = _
        rw [bind_ok_run h2']; rfl)]
      refine ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun h => by cases h), fun _ _ =>
        ⟨env'.region, by rw [eb]; exact raises_recd _ _, fun h => (hO' h).2.2, ?_⟩⟩
      obtain ⟨_, fr2, _, _, hf2, _, _, hl2, _⟩ := id hp
      exact ⟨fr2, env', hf2, by rw [cut_self hf2 hl2]; exact hp, hS', fun _ _ => rfl, fun h => by cases h⟩

omit [Cert] in
/-! ### Function values -/

omit [Cert] in
theorem foldB_left {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (f : String × Ty → Reg) : ∀ (l : List (String × Ty)) (r : Reg), place s base args r v →
      place s base args (l.foldl (fun r x => joinB r (f x)) r) v
  | [], _, h => h
  | x :: l, r, h => foldB_left ha f l _ (place_joinB ha r (f x) (Or.inl h))

omit [Cert] in
theorem foldB_mem {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {v : Val}
    (f : String × Ty → Reg) : ∀ (l : List (String × Ty)) (r : Reg) (x : String × Ty), x ∈ l →
      place s base args (f x) v → place s base args (l.foldl (fun r x => joinB r (f x)) r) v
  | y :: l, r, x, hx, h => by
    rcases List.mem_cons.mp hx with e | e
    · subst e; exact foldB_left ha f l _ (place_joinB ha r (f x) (Or.inr h))
    · exact foldB_mem ha f l _ x e h

omit [Cert] in
theorem mem_spots (f : Nat → Spot) : ∀ (l : List Nat) (acc : List Spot),
    (∀ p, p ∈ acc → p ∈ l.foldl (fun acc i => joinSpots acc [f i]) acc) ∧
    ∀ i, i ∈ l → f i ∈ l.foldl (fun acc i => joinSpots acc [f i]) acc
  | [], _ => ⟨fun _ h => h, fun _ h => by cases h⟩
  | x :: l, acc => by
    obtain ⟨h1, h2⟩ := mem_spots f l (joinSpots acc [f x])
    refine ⟨fun p hp => h1 p (mem_joinSpots (Or.inl hp)), fun i hi => ?_⟩
    rcases List.mem_cons.mp hi with e | e
    · subst e; exact h1 _ (mem_joinSpots (Or.inr (by simp)))
    · exact h2 i e

omit [Cert] in
/-- A list gathered from several holds what it began with, and each of them. -/
theorem mem_joined {α : Type} [BEq α] [LawfulBEq α] (f : Nat → List α) : ∀ (l : List Nat) (acc : List α),
    (∀ p, p ∈ acc → p ∈ l.foldl (fun acc i => joinSpots acc (f i)) acc) ∧
    ∀ i, i ∈ l → ∀ p, p ∈ f i → p ∈ l.foldl (fun acc i => joinSpots acc (f i)) acc
  | [], _ => ⟨fun _ h => h, fun _ h => by cases h⟩
  | x :: l, acc => by
    obtain ⟨h1, h2⟩ := mem_joined f l (joinSpots acc (f x))
    refine ⟨fun p hp => h1 p (mem_joinSpots (Or.inl hp)), fun i hi p hp => ?_⟩
    rcases List.mem_cons.mp hi with e | e
    · subst e; exact h1 _ (mem_joinSpots (Or.inr hp))
    · exact h2 i e p hp

omit [Cert] in
theorem mem_unions (f : Nat → List Nat) : ∀ (l acc : List Nat),
    (∀ p, p ∈ acc → p ∈ l.foldl (fun acc i => union acc (f i)) acc) ∧
    ∀ i, i ∈ l → ∀ p, p ∈ f i → p ∈ l.foldl (fun acc i => union acc (f i)) acc
  | [], _ => ⟨fun _ h => h, fun _ h => by cases h⟩
  | x :: l, acc => by
    obtain ⟨h1, h2⟩ := mem_unions f l (union acc (f x))
    refine ⟨fun p hp => h1 p (mem_union_left _ _ _ hp), fun i hi p hp => ?_⟩
    rcases List.mem_cons.mp hi with e | e
    · subst e; exact h1 _ (mem_union_right _ _ _ hp)
    · exact h2 i e p hp

omit [Cert] in
theorem pieceOf_ok {s : St} {base : Nat} {args : List Val} {r : Option Reg} {w : Val} (h : placeO s base args r w) :
    pieceOf r = .any ∨ ∃ r0, r = some r0 ∧ (pieceOf r).fixed = some r0 ∧ place s base args r0 w := by
  cases r with
  | none => exact Or.inl rfl
  | some r =>
    cases r with
    | F _ _ _ _ _ => exact Or.inl rfl
    | _ => exact Or.inr ⟨_, rfl, rfl, h⟩

omit [Cert] in
theorem weaken_idem : ∀ r : Reg, r.weaken.weaken = r.weaken
  | .E _ => rfl
  | .M _ => rfl
  | .A _ => rfl
  | .B _ => rfl
  | .F a sp ps b res => by simp [Reg.weaken, weaken_idem b]

omit [Cert] in
/-- B43: the parts the checker gives a function are what its summary says it gives back. -/
theorem piecesOf_ok {s : St} {base : Nat} {args : List Val} (ha : ArgsOK s base args) {at_ : Nat → Option Reg} {vs : List Val}
    (hv : ∀ (i : Nat) w, vs[i]? = some w → placeO s base args (at_ i) w) (ret : Option RetSum) (more : List Piece) :
    ResOK s base args (piecesOf at_ ret ++ more) ret vs := by
  have wk : ∀ (i : Nat) w, vs[i]? = some w → placeO s base args ((at_ i).map Reg.weaken) w := by
    intro i w hw
    have := hv i w hw
    cases h : at_ i with
    | none => rw [h] at this; exact this
    | some r => rw [h] at this; exact place_weaken ha r this
  have pick : ∀ (r : Option Reg) (i : Nat), (∀ w, vs[i]? = some w → placeO s base args r w) → pieceOf r = .any ∨
      ∃ r0, r = some r0 ∧ (pieceOf r).fixed = some r0 ∧ ∀ w, vs[i]? = some w → place s base args r0 w := by
    intro r i h
    cases r with
    | none => exact Or.inl rfl
    | some r =>
      cases r with
      | F _ _ _ _ _ => exact Or.inl rfl
      | _ => exact Or.inr ⟨_, rfl, rfl, h⟩
  match ret with
  | none => exact Or.inr trivial
  | some .fresh => exact Or.inr (show Piece.here ∈ _ by simp [piecesOf])
  | some .m0 => exact Or.inr (show Piece.below ∈ _ by simp [piecesOf])
  | some (.reg (.E _)) => exact Or.inr (show Piece.below ∈ _ by simp [piecesOf])
  | some (.reg (.M _)) => exact Or.inr (show Piece.below ∈ _ by simp [piecesOf])
  | some (.reg (.F _ _ _ _ _)) => exact Or.inr (show Piece.below ∈ _ by simp [piecesOf])
  | some (.reg (.A 0)) => exact Or.inr (show Piece.arg ∈ _ by simp [piecesOf])
  | some (.reg (.A (i + 1))) =>
    rcases pick (at_ i) i (hv i) with h | ⟨r0, _, h1, h2⟩
    · exact Or.inl (by simp [piecesOf, h])
    · exact Or.inr ⟨pieceOf (at_ i), by simp [piecesOf], r0, h1, h2⟩
  | some (.reg (.B ps)) =>
    by_cases hany : Piece.any ∈ piecesOf at_ (some (.reg (.B ps)))
    · exact Or.inl (List.mem_append_left _ hany)
    · refine Or.inr ⟨fun h0 => List.mem_append_left _ (List.mem_map.mpr ⟨0, h0, rfl⟩), fun i hi => ?_⟩
      have hm : pieceOf ((at_ i).map Reg.weaken) ∈ piecesOf at_ (some (.reg (.B ps))) := List.mem_map.mpr ⟨i + 1, hi, rfl⟩
      rcases pick _ i (wk i) with h | ⟨r0, h0, h1, h2⟩
      · rw [h] at hm; exact absurd hm hany
      · refine ⟨_, List.mem_append_left _ hm, r0, h1, ?_, h2⟩
        obtain ⟨r1, _, e⟩ := Option.map_eq_some_iff.mp h0
        rw [← e, weaken_idem]

/-- B23: the certificate of a function with no name, from its check where it is written. -/
theorem lam_cert (hW : World p S A) {Γ : Ctx} {caps : List (String × Ty)} {body : List Stmt}
    (hcap : capsOK Γ caps = true) (hty : typedStmts p.funcs (lamRet body) false false (("q", .SS) :: caps) body = true)
    {cg : Nat} {b b' : BSt} {T : Summary} (hgb : GoodB p S A b) (hc : checkLam cg caps body b = .ok (T, b')) :
    Cert.ok caps body T := by
  obtain ⟨cg1, env1, b1, h1, hT, _⟩ := checkLam_ok hc
  unfold capsOK at hcap
  simp only [Bool.and_eq_true, List.all_eq_true] at hcap
  cases cg1 with
  | zero => exact (checkBody_zero h1).elim
  | succ cg1 =>
    obtain ⟨after, h2, _⟩ := checkBody_ok h1
    refine (hW.lam caps body T).mpr ?_
    refine ⟨hcap.1, hty, by simp [receiverOK, isMethod, lamFn], cg1, lamBSt b, after, b1, ?_, ?_, by simp [lamBSt, fallible, lamFn], rfl, rfl, rfl, h2, ?_⟩
    · exact ⟨hgb.1, hgb.2.1, hgb.2.2.1, hgb.2.2.2⟩
    · simp [lamBSt, isMethod, lamFn]
    · rw [hT]; exact ⟨fun _ h => h, RetLe.refl _, fun h => h, fun _ h => h, fun _ h => h⟩

/-- B23: a function with no name, made: its env is on top, with what it captured as the names held
it, and its region is true of it. -/
theorem lam_made (hW : World p S A) {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Γ : Ctx} {caps : List (String × Ty)} {body : List Stmt} {cg : Nat} {b b' bd : BSt} {T : Summary}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ) (hgb : GoodB p S A b)
    (hcap : capsOK Γ caps = true) (hty : typedStmts p.funcs (lamRet body) false false (("q", .SS) :: caps) body = true)
    (hc : checkLam cg caps body b = .ok (T, b')) (hdp : lamDeep c.env caps T.deep b' = .ok ((), bd)) (hTd : Within bd c) :
    ∃ v s1 ty1, makeLam caps body s = .ok v s1 ∧ Extends s ty ty1 ∧ Inv s1 ty1 (c :: cs) ∧ s1.frames = fr :: frs ∧
      s1.stack = s.stack ∧ s1.funcs = s.funcs ∧ s1.fix = s.fix ∧ Keeps s s1 s.stack.size ∧
      valOK s1 ty1 .F v ∧ Live s1 v ∧ claim s1 fr.base c.args (some (lamReg c.env caps T)) v := by
  have hok := lam_cert hW hcap hty hgb hc
  have hcapT : ∀ (k : Nat) (x : String × Ty), caps[k]? = some x → c.env.types.lookup x.1 = some x.2 := by
    intro k x hx
    unfold capsOK at hcap
    simp only [Bool.and_eq_true, List.all_eq_true] at hcap
    have := hcap.2 x (List.mem_of_getElem? hx)
    simp at this
    rw [← hE.1]; exact this.1
  obtain ⟨hf0, _⟩ := frameOK_of_inv hrun.1 hrun.2.1
  obtain ⟨vs, hvs, hlen, hvi⟩ := mapM_lookup hrun.2.1 (caps.map (·.1)) (fun a ha => by
    obtain ⟨x, hx, e⟩ := List.mem_map.mp ha
    obtain ⟨k, hk, e'⟩ := List.mem_iff_getElem.mp hx
    obtain ⟨v, hv, _⟩ := name_facts hf0 (hcapT k x (by rw [← e']; simp [hk]))
    exact ⟨v, by rw [← e]; exact hv⟩)
  have hlen' : vs.length = caps.length := by simpa using hlen
  -- whatever the env is, what follows from its place
  have finish : ∀ (env : Val) (s1 : St) (ty1 : Nat → Ty), Extends s ty ty1 → Inv s1 ty1 (c :: cs) →
      s1.frames = fr :: frs → s1.stack = s.stack → Keeps s s1 s.stack.size →
      (∀ j, j ∈ refs env → j < s1.heap.size ∧ ty1 j = .F) →
      (caps = [] → refs env = []) → (∀ j, j ∈ refs env → objLev s1 j = some (fr.base + c.env.d)) →
      valOK s1 ty1 .F (.clo caps body env (mkCaps vs)) ∧ Live s1 (.clo caps body env (mkCaps vs)) ∧
        claim s1 fr.base c.args (some (lamReg c.env caps T)) (.clo caps body env (mkCaps vs)) := by
    intro env s1 ty1 hx hi1 hfr1 hst hk henv hnil hlev
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    have ha := argsOK_of_frameOK hf
    have facts : ∀ (k : Nat) (x : String × Ty) (w : Val), caps[k]? = some x → vs[k]? = some w →
        valOK s1 ty1 x.2 w ∧ (∀ j, j ∈ refs w → ∃ l, objLev s1 j = some l) ∧
          claim s1 fr.base c.args (c.env.region.lookup x.1) w := by
      intro k x w hx hw
      have htx := hcapT k x hx
      obtain ⟨v', hv', hl'⟩ := hvi k x.1 (by simp [hx])
      rw [hw] at hv'; cases hv'
      obtain ⟨v2, hv2, hval, hb, hcl⟩ := name_facts hf htx
      rw [hl'] at hv2; cases hv2
      exact ⟨hval, fun j hj => by obtain ⟨l, hl, _⟩ := hb j hj; exact ⟨l, hl⟩, hcl⟩
    have capAt : ∀ (k : Nat) (w : Val), vs[k]? = some w → ∃ x, caps[k]? = some x := by
      intro k w hw
      have hi : k < caps.length := by have := (List.getElem?_eq_some_iff.mp hw).1; omega
      exact ⟨caps[k], by simp [hi]⟩
    refine ⟨Or.inr (cloV_iff.mpr ⟨caps, body, env, vs, rfl, ⟨T, hok⟩, henv, hlen', fun k x w h1 h2 => (facts k x w h1 h2).1⟩), ?_, ?_, ?_⟩
    · intro j hj
      rcases List.mem_append.mp hj with h | h
      · exact ⟨_, hlev j h⟩
      · obtain ⟨k, w, hk', hw⟩ := mem_mkCaps vs j h
        obtain ⟨x, hx'⟩ := capAt k w hk'
        exact (facts k x w hx' hk').2.1 j hw
    · show place s1 fr.base c.args (if caps.isEmpty then .B [] else _) _
      by_cases he : caps = []
      · have h0 : vs = [] := by rw [he] at hlen'; simpa using hlen'
        have : refs (.clo caps body env (mkCaps vs)) = [] := by
          rw [h0]; show refs env ++ [] = []; rw [hnil he]; rfl
        exact place_noObj this _
      · have he' : caps.isEmpty = false := by simpa using he
        simp only [he', Bool.false_eq_true, ↓reduceIte]
        apply placeO_pointwise
        intro j hj
        rcases List.mem_append.mp hj with h | h
        · exact foldB_left ha _ _ _ (fun j' hj' => by simp [refs] at hj'; subst hj'; exact hlev j' h)
        · obtain ⟨k, w, hk', hw⟩ := mem_mkCaps vs j h
          obtain ⟨x, hx'⟩ := capAt k w hk'
          refine foldB_mem ha (fun x => capBase (c.env.region.lookup x.1)) _ _ x (List.mem_of_getElem? hx') ?_
          have hcl := (facts k x w hx' hk').2.2
          cases hr : c.env.region.lookup x.1 with
          | none => rw [hr] at hcl; rw [hcl.2] at hw; cases hw
          | some r =>
            rw [hr] at hcl
            have h1 := place_mono (v := .obj j) (fun j' hj' => by simp [refs] at hj'; subst hj'; exact hw) r hcl.1
            cases r <;> exact h1
    · -- what it does, by what its body was found to do (W8, B42)
      have hreg : ∀ (k : Nat) (w : Val), vs[k]? = some w →
          claim s1 fr.base c.args ((caps[k]?).bind fun x => c.env.region.lookup x.1) w := by
        intro k w hw
        obtain ⟨x, hx'⟩ := capAt k w hw
        rw [hx']; exact (facts k x w hx' hw).2.2
      show kind s1 fr.base c.args (lamRegAt c.env caps T fun i => (caps[i]?).bind fun x => c.env.region.lookup x.1) _
      generalize hat : (fun (i : Nat) => (caps[i]?).bind fun x => c.env.region.lookup x.1) = at_
      have hreg' : ∀ (k : Nat) (w : Val), vs[k]? = some w → claim s1 fr.base c.args (at_ k) w := by
        intro k w hw; rw [← hat]; exact hreg k w hw
      show kind s1 fr.base c.args (lamRegAt c.env caps T at_) _
      show fnOK s1 fr.base c.args _ _ _ _ _
      generalize hfns : (T.casts ++ T.deep).filter (· ≠ 0) = fns
      have own := mem_joined (fun i => [spotOf (at_ (i - 1))]) (T.stores.filter (· ≠ 0)) []
      generalize (T.stores.filter (· ≠ 0)).foldl (fun acc i => joinSpots acc [spotOf (at_ (i - 1))]) [] = sp0 at own ⊢
      have his := mem_joined (fun i => capSpots (at_ (i - 1))) fns sp0
      generalize fns.foldl (fun acc i => joinSpots acc (capSpots (at_ (i - 1)))) sp0 = sp at his ⊢
      have hpr := mem_unions (fun i => capPars (at_ (i - 1))) fns []
      generalize fns.foldl (fun acc i => union acc (capPars (at_ (i - 1)))) [] = ps at hpr ⊢
      by_cases hlost : Spot.lost ∈ sp
      · exact Or.inr ⟨caps, body, env, vs, T, rfl, hok, Or.inl hlost⟩
      refine Or.inr ⟨caps, body, env, vs, T, rfl, hok, Or.inr (Or.inr ⟨fun h => by simpa using h, ?_,
        piecesOf_ok ha (fun i w hw => placeO_of_claim _ (hreg' i w hw)) T.ret _⟩)⟩
      refine (stoV_mk T vs 0).mpr fun k w hw => ?_
      rw [Nat.zero_add]
      have hcl := hreg' k w hw
      refine ⟨fun hk' => ?_, fun hk' => ?_, fun hk' => ?_⟩
      · refine ⟨spotOf (at_ k), ?_, ?_⟩
        · exact his.1 _ (own.2 (k + 1) (List.mem_filter.mpr ⟨hk', by simp⟩) (spotOf (at_ k)) (by simp))
        · cases hr : at_ k with
          | none => exact trivial
          | some r =>
            rw [hr] at hcl
            cases r with
            | E _ => exact hcl.1
            | A _ => exact hcl.1
            | M _ => exact trivial
            | B _ => exact trivial
            | F _ _ _ _ _ => exact trivial
      · have hkf : k + 1 ∈ fns := by rw [← hfns]; exact List.mem_filter.mpr ⟨List.mem_append_left _ hk', by simp⟩
        cases hr : at_ k with
        | none => rw [hr] at hcl; exact sto_plain hcl.1
        | some r =>
          rw [hr] at hcl
          cases r with
          | E _ => exact sto_plain hcl.2
          | A _ => exact sto_plain hcl.2
          | M _ => exact sto_plain hcl.2
          | B _ => exact sto_plain hcl.2
          | F a1 sp1 ps1 b1 res1 =>
            have hs1 : ∀ q, q ∈ sp1 → q ∈ sp := fun q hq => his.2 (k + 1) hkf q (by simp [hr, capSpots, hq])
            have hp1 : ∀ i, i ∈ ps1 → i ∈ ps := fun i hi => hpr.2 (k + 1) hkf i (by simp [hr, capPars, hi])
            rcases hcl.2 with h | ⟨caps1, body1, env1, vs1, sm1, e, hok1, h | ⟨_, ⟨i, hi, h⟩, _⟩ | ⟨_, h, _⟩⟩
            · exact sto_plain h
            · exact absurd (hs1 _ h) hlost
            · exact sto_par ⟨i, hp1 i hi, h⟩
            · subst e
              unfold Sto
              exact Or.inr ⟨sm1, hok1, stoV_mono sm1 _ 0 (fun u _ ⟨q, hq, h⟩ => ⟨q, hs1 q hq, h⟩)
                (fun u _ ⟨i, hi, h⟩ => sto_par ⟨i, hp1 i hi, h⟩) h⟩
      · cases hr : at_ k with
        | none => rw [hr] at hcl; exact kept_plain hcl.1
        | some r =>
          rw [hr] at hcl
          obtain ⟨b1, b2, hl, hg⟩ := lamDeep_ok T.deep hdp k hk' r (by rw [← hr, ← hat])
          exact kept_of_letDeep hf hcl hl (hTd.back hg)
  have hm : makeLam caps body s = ((if caps.isEmpty then pure .none else newObj : M Val) >>= fun env =>
      pure (Val.clo caps body env (mkCaps vs))) s := by
    show (lookupAll (caps.map (·.1)) >>= fun vs => (if caps.isEmpty then pure .none else newObj : M Val) >>= fun env =>
      pure (Val.clo caps body env (mkCaps vs))) s = _
    rw [bind_ok_run hvs]
  rw [hm]
  by_cases he : caps.isEmpty = true
  · simp only [he, ↓reduceIte]
    rw [bind_ok_run (rfl : (pure Val.none : M Val) s = .ok .none s)]
    have hk := Keeps_refl s s.stack.size
    obtain ⟨h1, h2, h3⟩ := finish .none s ty (Extends_refl s ty) hrun.1 hrun.2.1 rfl hk
      (fun j hj => by simp [refs] at hj) (fun _ => rfl) (fun j hj => by simp [refs] at hj)
    exact ⟨_, s, ty, rfl, Extends_refl s ty, hrun.1, hrun.2.1, rfl, rfl, rfl, hk, h1, h2, h3⟩
  · simp only [he, Bool.false_eq_true, ↓reduceIte]
    obtain ⟨ha, hh, ho, hsz, hfs⟩ := hrun.1
    obtain ⟨L, t0, hs, htL, hL⟩ := stack_split ha hsz
    rw [bind_ok_run (newObj_run ho hsz)]
    have hk := Keeps_allocd s s.stack.size
    have hx := Extends_tyNew s ty .F
    have hi1 : Inv (allocd s) (tyNew s ty .F) (c :: cs) :=
      ⟨ha, HeapOK_allocd ha hs hh .F, ho, hsz, FramesOK_keeps hk hx _ _ _ (by show s.stack.size - 1 < _; omega) hfs⟩
    obtain ⟨h1, h2, h3⟩ := finish (.obj s.heap.size) (allocd s) _ hx hi1 hrun.2.1 rfl hk
      (fun j hj => by simp [refs] at hj; subst hj; exact ⟨by simp [allocd], by simp [tyNew]⟩)
      (fun h => absurd (by rw [h]; rfl) he)
      (fun j hj => by simp [refs] at hj; subst hj; rw [objLev_allocd_new hs htL, hL, ← hf0.1])
    exact ⟨_, allocd s, _, rfl, hx, hi1, hrun.2.1, rfl, rfl, rfl, hk, h1, h2, h3⟩

theorem body_deflam (hW : World p S A) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {caps : List (String × Ty)}
    {body : List Stmt} {Γ Γ' : Ctx} {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hne : fr.scopes ≠ []) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.deflam sid x caps body) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.deflam sid x caps body) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c) :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.deflam sid x caps body) s) := by
  obtain ⟨hx, hcap, hty, _⟩ := typedStmt_deflam ht
  obtain ⟨T, b1, hcl, hdp, henv⟩ := checkStmt_deflam hc
  subst henv
  have hx' : c.env.types.lookup x = none := by rw [← hE.1 x]; exact hx
  obtain ⟨v, s1, ty1, hm, hx1, hi1, hfr1, hs1, hfu1, han1, hk1, hval, hlive, hcl1⟩ := lam_made hW hrun hE hgb hcap hty hcl hdp hT
  obtain ⟨sc, rest, hsc⟩ := scopes_cons hne
  show SRes s ty c cs fr frs Rt false b' _ ((makeLam caps body >>= fun v => defineName x v) s)
  rw [bind_ok_run hm, defineName_run hfr1 hsc]
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
  have hnew := FrameOK_define hf hsc hx' hval (bound_of_live hlive) hcl1
  have hsl : SameLev s1 { s1 with frames := { fr with scopes := ((x, v) :: sc) :: rest } :: frs } := sameLev_of rfl rfl
  exact ⟨ty1, { fr with scopes := ((x, v) :: sc) :: rest }, hx1,
    ⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, FrameOK_congr hsl hnew, FramesOK_congr hsl _ _ _ hfs⟩,
    rfl, rfl, by simp [hsc], by simp [hsc], hs1, hfu1, han1, hk1⟩

theorem body_retlam (hW : World p S A) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {caps : List (String × Ty)}
    {body : List Stmt} {Γ Γ' : Ctx} {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.retlam sid caps body) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.retlam sid caps body) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c) (hR : RetLe b'.ret c.R) (hO : OneOK c.meth c.O c.env) :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.retlam sid caps body) s) := by
  obtain ⟨hRt, hcap, hty, _⟩ := typedStmt_retlam ht
  obtain ⟨T, b0, b1, b2, hcl, hdp, henv, hlg, hb'⟩ := checkStmt_retlam hc
  subst henv; subst hb'
  have hT2 : Within b2 c := hT
  obtain ⟨v, s1, ty1, hm, hx1, hi1, hfr1, hs1, hfu1, han1, hk1, hval, hlive, hcl1⟩ := lam_made hW hrun hE hgb hcap hty hcl hdp
    (hT2.back (g_letGo _ _ _ _ hlg))
  show SRes s ty c cs fr frs Rt false _ _ ((makeLam caps body >>= fun v => throw (.ret v)) s)
  rw [bind_ok_run hm]
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
  have ha := argsOK_of_frameOK hf
  have hrc := hR s1 fr.base c.args v ha
    (retClaim_joinRet ha b2.ret (some (norm (lamReg c.env caps T))) (Or.inr (retClaim_of_claim ha _ hcl1)))
  show ErrS s ty c cs fr frs Rt false _ (.ret v) s1
  refine ⟨by simp, fun v' hv' => ?_, (fun _ h => by cases h), (fun h => by cases h), (fun _ h => by cases h)⟩
  cases hv'
  refine ⟨ty1, fr, hx1, hi1.1, hi1.2.1, hi1.2.2.1, hfr1, hfs, by rw [hf.1], hi1.2.2.2.1, by rw [hs1], ha, hrc,
    ?_, hfu1, han1, Keeps_mono hk1 (top_ge hrun.1 hrun.2.1), recvOK_of_frame hf hO⟩
  intro t' ht'
  rw [hRt] at ht'; cases ht'
  exact ⟨hval, kept_of_letGo hf hcl1 hlg hT⟩

theorem postS_same {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hfr : s.frames = fr :: frs) (hx : Extends s ty ty1)
    (hst : s1.stack = s.stack) (hf : s1.frames = s.frames) (hfu : s1.funcs = s.funcs) (hfi : s1.fix = s.fix)
    (hk : Keeps s s1 s.stack.size) (h : Same s1 ty1 c cs s2) : PostS s ty c cs fr frs c.env s2 := by
  obtain ⟨ty2, x2, i2, f2, st2, fu2, fi2, k2⟩ := Same.trans hx hst hf hfu hfi hk h
  exact ⟨ty2, fr, x2, by rw [FC_env_self c]; exact i2, f2.trans hfr, rfl, rfl, rfl, st2, fu2, fi2, k2⟩

theorem body_callf (hC : SpecCast p A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {f x : String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.callf sid f x) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.callf sid f x) b = .ok (env', b')) (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.callf sid f x) s) := by
  obtain ⟨hΓf, hΓx, _⟩ := typedStmt_callf ht
  obtain ⟨hb, henv⟩ := checkStmt_callf hc
  subst henv
  obtain ⟨hf, _⟩ := frameOK_of_inv hrun.1 hrun.2.1
  obtain ⟨v, hv, hval, hvb, hvc⟩ := name_facts hf (by rw [← hE.1 f]; exact hΓf)
  obtain ⟨a, ha, haval, hab, hac⟩ := name_facts hf (by rw [← hE.1 x]; exact hΓx)
  obtain ⟨_, _, _, _, _, _, hfit⟩ := castFit_of (a := a) hf rfl hvc hb hT (fun hh => by
      cases hr : c.env.region.lookup x with
      | none => rw [hr] at hh; rcases hh with h | ⟨_, h, _⟩ <;> cases h
      | some r => rw [hr] at hh hac; exact here_top hf hh hT hac.1)
  have hspec := hC s ty c cs fr frs v a _ hrun hval (live_of_bound hvb) haval (live_of_bound hab) hfit
  show SRes s ty c cs fr frs Rt false b' c.env ((lookup f >>= fun v => lookup x >>= fun a => castF g v a >>= fun _ => pure ()) s)
  rw [bind_ok_run (lookup_run hrun.2.1 hv), bind_ok_run (lookup_run hrun.2.1 ha)]
  cases hr : castF g v a s with
  | ok u s1 =>
    rw [bind_ok_run hr]; rw [hr] at hspec
    exact postS_same hrun.2.1 (Extends_refl s ty) rfl rfl rfl rfl (Keeps_refl s _) hspec.same
  | error e s1 => rw [bind_err_run hr]; rw [hr] at hspec; exact errS_of_errC hrun.2.1 hz hspec

theorem body_usef (hC : SpecCast p A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {f : String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.usef sid f) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.usef sid f) b = .ok (env', b')) (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.usef sid f) s) := by
  obtain ⟨hΓf, _⟩ := typedStmt_usef ht
  obtain ⟨hb, henv⟩ := checkStmt_usef hc
  subst henv
  obtain ⟨h1, _, ⟨ty1, x1, i1, hva⟩, hla, hlev⟩ := fresh_run hrun.1 hrun.2.1
  have hfr1 : (allocd s).frames = fr :: frs := hrun.2.1
  have hrun1 : Run p A (allocd s) ty1 c cs fr frs := ⟨i1, hfr1, hrun.2.2.1, hrun.2.2.2⟩
  obtain ⟨hf, _⟩ := frameOK_of_inv i1 hfr1
  obtain ⟨v, hv, hval, hvb, hvc⟩ := name_facts hf (by rw [← hE.1 f]; exact hΓf)
  obtain ⟨_, _, _, _, _, _, hfit⟩ := castFit_of (a := .obj s.heap.size) hf rfl hvc hb hT
    (fun _ j hj => by simp [refs] at hj; subst hj; exact hlev)
  have hspec := hC (allocd s) ty1 c cs fr frs v (.obj s.heap.size) _ hrun1 hval (live_of_bound hvb) hva hla hfit
  show SRes s ty c cs fr frs Rt false b' c.env ((lookup f >>= fun v => newObj >>= fun a => castF g v a >>= fun _ => pure ()) s)
  rw [bind_ok_run (lookup_run hrun.2.1 hv), bind_ok_run h1]
  cases hr : castF g v (.obj s.heap.size) (allocd s) with
  | ok u s1 =>
    rw [bind_ok_run hr]; rw [hr] at hspec
    exact postS_same (s1 := allocd s) hrun.2.1 x1 rfl rfl rfl rfl (Keeps_allocd s _) hspec.same
  | error e s1 => rw [bind_err_run hr]; rw [hr] at hspec; exact errS_of_errC hrun.2.1 hz (hspec.imp id fun h => ⟨h.1, Same.trans (s1 := allocd s) x1 rfl rfl rfl rfl (Keeps_allocd s _) h.2⟩)

theorem body_useg (hC : SpecCast p A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {f : String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.useg sid f) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.useg sid f) b = .ok (env', b')) (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.useg sid f) s) := by
  obtain ⟨hΓf, _⟩ := typedStmt_useg ht
  obtain ⟨hb, henv⟩ := checkStmt_useg hc
  subst henv
  obtain ⟨h1, _, ⟨ty1, x1, i1, hva⟩, hla, hlev⟩ := fresh_run hrun.1 hrun.2.1
  have hfr1 : (allocd s).frames = fr :: frs := hrun.2.1
  have hrun1 : Run p A (allocd s) ty1 c cs fr frs := ⟨i1, hfr1, hrun.2.2.1, hrun.2.2.2⟩
  obtain ⟨hf, _⟩ := frameOK_of_inv i1 hfr1
  obtain ⟨v, hv, hval, hvb, hvc⟩ := name_facts hf (by rw [← hE.1 f]; exact hΓf)
  obtain ⟨_, _, _, _, _, _, hfit⟩ := castFit_of (a := .obj s.heap.size) hf rfl hvc hb hT
    (fun _ j hj => by simp [refs] at hj; subst hj; exact hlev)
  have hspec := hC (allocd s) ty1 c cs fr frs v (.obj s.heap.size) _ hrun1 hval (live_of_bound hvb) hva hla hfit
  show SRes s ty c cs fr frs Rt false b' c.env ((lookup f >>= fun v => newObj >>= fun a => castF g v a >>= fun r => get >>= fun s' => deep (deepFuel s') r) s)
  rw [bind_ok_run (lookup_run hrun.2.1 hv), bind_ok_run h1]
  cases hr : castF g v (.obj s.heap.size) (allocd s) with
  | ok u s1 =>
    rw [bind_ok_run hr]; rw [hr] at hspec
    have hlv := cast_live (live_of_bound hvb) hla hspec
    have hsame := hspec.same
    have hi1 : ∃ ty2, Inv s1 ty2 (c :: cs) := ⟨_, hsame.choose_spec.2.1⟩
    obtain ⟨ty2, hi1⟩ := hi1
    rw [bind_ok_run (rfl : (get : M St) s1 = .ok s1 s1), deep_live hi1.1 hi1.2.1 _ _ hlv]
    exact postS_same (s1 := allocd s) hrun.2.1 x1 rfl rfl rfl rfl (Keeps_allocd s _) hsame
  | error e s1 => rw [bind_err_run hr]; rw [hr] at hspec; exact errS_of_errC hrun.2.1 hz (hspec.imp id fun h => ⟨h.1, Same.trans (s1 := allocd s) x1 rfl rfl rfl rfl (Keeps_allocd s _) h.2⟩)

theorem body_usefs (hL : SpecCastAll p A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.usefs sid x) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.usefs sid x) b = .ok (env', b'))
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.usefs sid x) s) := by
  obtain ⟨hΓx, _⟩ := typedStmt_usefs ht
  obtain ⟨henv, _⟩ := checkStmt_usefs hc
  subst henv
  obtain ⟨hf, _⟩ := frameOK_of_inv hrun.1 hrun.2.1
  obtain ⟨w, hw, hval, hb, _⟩ := name_facts hf (by rw [← hE.1 x]; exact hΓx)
  show SRes s ty c cs fr frs Rt false b' c.env ((lookup x >>= fun w => chk w >>= fun o => match o with
    | .obj i => getObj i >>= fun ob => castAll g ob.elems.toList
    | _ => throw .halt) s)
  rw [bind_ok_run (lookup_run hrun.2.1 hw)]
  cases w with
  | obj i =>
    obtain ⟨l, hl, _⟩ := hb i (by simp [refs])
    have hi := objLev_lt hl
    have hg : getObj i s = .ok s.heap[i] s := by
      simp [getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
    rw [bind_ok_run (chk_live hrun.1.1 hrun.1.2.1 hl)]
    show SRes s ty c cs fr frs Rt false b' c.env ((getObj i >>= fun ob => castAll g ob.elems.toList) s)
    rw [bind_ok_run hg]
    have htyi : ty i = .SF := (hval.2 i (by simp [refs])).2
    obtain ⟨_, _, _, h4, h5, _⟩ := hrun.1.2.1 i hi
    have hspec := hL s ty c cs fr frs s.heap[i].elems.toList hrun (fun v hv => by
      obtain ⟨h6, h7⟩ := (h5 v hv).2 htyi
      exact ⟨h6, fun j hj => by obtain ⟨l', hl', _⟩ := (h4 v hv j hj).2.2 l hl; exact ⟨l', hl'⟩, h7⟩)
    cases hr : castAll g s.heap[i].elems.toList s with
    | ok u s1 =>
      rw [hr] at hspec
      exact postS_same hrun.2.1 (Extends_refl s ty) rfl rfl rfl rfl (Keeps_refl s _) hspec
    | error e s1 => rw [hr] at hspec; exact errS_of_errC hrun.2.1 hz hspec
  | none => exact errS_halt
  | num => exact errS_halt
  | box _ => exact errS_halt
  | crate _ => exact errS_halt
  | clo _ _ _ _ => exact errS_halt
  | cap _ _ => exact errS_halt

omit [Cert] in
theorem ebind_ok {α β : Type} {m : M α} {f : α → M β} {s s1 : St} {a : α} (h : m s = .ok a s1) :
    EStateM.bind m f s = f a s1 := by
  unfold EStateM.bind; rw [h]

omit [Cert] in
theorem ebind_err {α β : Type} {m : M α} {f : α → M β} {s s1 : St} {e : Stop} (h : m s = .error e s1) :
    EStateM.bind m f s = .error e s1 := by
  unfold EStateM.bind; rw [h]

end Cufet
