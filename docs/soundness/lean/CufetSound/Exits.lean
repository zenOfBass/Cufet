import CufetSound.Stmt
/-
Blocks and the ways out of them (section 6, *Loops, recursion and failures*): a block's scope
closes the same whether it ends or is left by a `Stop`, a `Skip` or a failure, and a rabbit left
that way frees its arena as `Done.` does.
-/
namespace Cufet

variable [Cert]

/-- What the checker's run of a statement or a block gives the lemmas, all at once. -/
structure Chk (p : Prog) (S : List (String × Summary)) (A : Ann) (c : FC) (lp tr : Bool) (b b' : BSt) : Prop where
  gb : GoodB p S A b
  T : Within b' c
  R : RetLe b'.ret c.R
  O : OneOK c.meth c.O c.env
  m : b.method = c.meth
  set : b'.setone = true → c.O = true
  lp : lp = true → b.loops ≠ []
  tr : tr = true → b.tries ≠ []
  rc : RecOK c.meth c.O b

omit [Cert] in
theorem trimScopes_run {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) (n : Nat) :
    trimScopes n s = .ok () (cut s fr frs n) := by
  show EStateM.bind frame (fun fr => setFrame { fr with scopes := fr.scopes.drop (fr.scopes.length - n) }) s = _
  unfold EStateM.bind
  rw [frame_run hfr]
  show EStateM.Result.ok () { s with frames := match s.frames with
    | _ :: rest => _ :: rest
    | [] => _ } = _
  rw [hfr]; rfl

omit [Cert] in
theorem cut_self {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) {n : Nat}
    (hn : fr.scopes.length = n) : cut s fr frs n = s := by
  subst hn
  unfold cut
  simp only [Nat.sub_self, List.drop_zero]
  rw [← hfr]

omit [Cert] in
theorem pushRow_run {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) (x : String) (v : Val) :
    pushRow x v s = .ok () { s with frames := { fr with scopes := [(x, v)] :: fr.scopes } :: frs } := by
  show EStateM.bind frame (fun fr => setFrame { fr with scopes := [(x, v)] :: fr.scopes }) s = _
  unfold EStateM.bind
  rw [frame_run hfr]
  show EStateM.Result.ok () { s with frames := match s.frames with
    | _ :: rest => _ :: rest
    | [] => _ } = _
  rw [hfr]

variable {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}

/-- A state that differs only where nothing looks. -/
theorem run_choose {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hrun : Run p A s ty c cs fr frs) :
    Run p A { s with asked := s.asked + 1, pos := s.pos + 1 } ty c cs fr frs :=
  ⟨⟨hrun.1.1, hrun.1.2.1, hrun.1.2.2.1, hrun.1.2.2.2.1, FramesOK_congr (s := s)
    (s' := { s with asked := s.asked + 1, pos := s.pos + 1 }) (sameLev_of rfl rfl) _ _ _ hrun.1.2.2.2.2⟩,
    hrun.2.1, hrun.2.2.1, hrun.2.2.2⟩

theorem postS_self {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hrun : Run p A s ty c cs fr frs) : PostS s ty c cs fr frs c.env s :=
  ⟨ty, fr, Extends_refl s ty, by rw [FC_env_self c]; exact hrun.1, hrun.2.1, rfl, rfl, rfl, rfl, rfl, rfl,
    Keeps_refl s _⟩

/-- A block's scope closed: from what the block left in a frame with one scope more, its names
checked from `W`, to the frame it began in. -/
theorem postS_pop {s sq s3 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr fr3 : Frame} {frs : List Frame}
    {W after : Env} {top0 : List (String × Val)} {top : Nat}
    (hsl : SameLev s sq) (hst : sq.stack = s.stack) (hfa : sq.funcs = s.funcs ∧ sq.fix = s.fix)
    (hf : FrameOK s ty fr c top)
    (h : PostS sq ty { c with env := W } cs { fr with scopes := top0 :: fr.scopes } frs after s3)
    (hf3 : s3.frames = fr3 :: frs) :
    PostS s ty c cs fr frs (dropNew c.env after) { s3 with frames := { fr3 with scopes := fr3.scopes.drop 1 } :: frs } ∧
      fr3.scopes.length = fr.scopes.length + 1 := by
  obtain ⟨ty3, fr3', hx3, hi3, hf3', hb3, hk3, hl3, hst3, hfu3, han3, hke3⟩ := h
  rw [hf3] at hf3'; cases hf3'
  obtain ⟨top3, rest3, hsc3⟩ := scopes_cons (fr := fr3) (by intro e; rw [e] at hl3; simp at hl3)
  have hrest : rest3.map keys = fr.scopes.map keys := by
    have := hk3; rw [hsc3] at this; simpa using this
  have hlen : rest3.length = fr.scopes.length := by
    have := congrArg List.length hrest; simpa using this
  obtain ⟨hfo3, hfs3⟩ := frameOK_of_inv hi3 hf3
  have hbefore : ∀ y, (c.env.slot.lookup y).isSome ↔ y ∈ (rest3.map keys).flatten := by
    intro y; rw [hrest, hf.2.2.2.1 y, hf.2.2.1 y]
  have hex := FrameOK_exit hfo3 hsc3 hbefore
  have hsl4 : SameLev s3 { s3 with frames := { fr3 with scopes := fr3.scopes.drop 1 } :: frs } := sameLev_of rfl rfl
  have e4 : ({ fr3 with scopes := fr3.scopes.drop 1 } : Frame) = { fr3 with scopes := rest3 } := by rw [hsc3]; rfl
  refine ⟨⟨ty3, { fr3 with scopes := fr3.scopes.drop 1 }, fun j hj => hx3 j (by rw [hsl.1]; exact hj),
    ⟨hi3.1, hi3.2.1, hi3.2.2.1, hi3.2.2.2.1, ?_, ?_⟩, rfl, hb3, ?_, ?_, hst3.trans hst, hfu3.trans hfa.1,
    han3.trans hfa.2, ?_⟩, by simpa using hl3⟩
  · rw [e4]
    have h5 : SameLev s3 { s3 with frames := { fr3 with scopes := rest3 } :: frs } := sameLev_of rfl rfl
    exact FrameOK_congr h5 hex
  · exact FramesOK_congr hsl4 _ _ _ hfs3
  · rw [e4]; simp only [List.map_drop, hrest]
  · rw [e4]; exact hlen
  · rw [hst] at hke3; exact Keeps_trans (Keeps_of_sameLev hsl _) hke3

omit [Cert] in
theorem stable_dropNew {env W E : Env} (h1 : Stable env W) (h2 : Stable W E) : Stable env (dropNew env E) := by
  have h := h1.trans h2
  refine ⟨h.1, fun y hy => ?_⟩
  simp only [dropNew, lookup_keep, hy, ↓reduceIte]
  exact h.2 y hy

omit [Cert] in
theorem dropNew_sub (env E : Env) (y : String) (h : ((dropNew env E).slot.lookup y).isSome) :
    (env.slot.lookup y).isSome := by
  simp only [dropNew, lookup_keep] at h
  split at h
  · assumption
  · cases h

/-- A block left by a `Stop`, a `Skip` or a failure: seen from outside, its scope is cut away. -/
theorem left_pop {s sq s3 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {W : Env} {top0 : List (String × Val)} {top : Nat} {R : RegMap} {sm : Bool}
    (hsl : SameLev s sq) (hst : sq.stack = s.stack) (hfa : sq.funcs = s.funcs ∧ sq.fix = s.fix)
    (hf : FrameOK s ty fr c top) (hW : Stable c.env W)
    (h : Left sq ty { c with env := W } cs { fr with scopes := top0 :: fr.scopes } frs sm R s3) :
    Left s ty c cs fr frs true R s3 := by
  obtain ⟨fr', E, hf', hp, hs, hr, _⟩ := h
  obtain ⟨hp', hlen⟩ := postS_pop hsl hst hfa hf hp rfl
  refine ⟨fr', dropNew c.env E, hf', ?_, stable_dropNew hW hs, ?_, fun _ => dropNew_sub _ _⟩
  · have hlen' : fr.scopes.length + 1 ≤ fr'.scopes.length := by
      simp only [List.length_drop, List.length_cons] at hlen; omega
    have e : (fr'.scopes.drop (fr'.scopes.length - (top0 :: fr.scopes).length)).drop 1 =
        fr'.scopes.drop (fr'.scopes.length - fr.scopes.length) := by
      rw [List.drop_drop]; congr 1; simp only [List.length_cons]; omega
    simp only [cut] at hp' ⊢
    rw [e] at hp'
    exact hp'
  · intro y hy
    simp only [dropNew, lookup_keep] at hy ⊢
    split at hy
    · rename_i hk; simp only [hk, ↓reduceIte]; exact hr y hy
    · cases hy

/-- An error out of a block, seen from outside its scope. -/
theorem errS_pop {s sq s3 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {W : Env} {top0 : List (String × Val)} {top : Nat} {sm : Bool} {Rt : Option Ty} {b' : BSt} {e : Stop}
    (hsl : SameLev s sq) (hst : sq.stack = s.stack) (hfa : sq.funcs = s.funcs ∧ sq.fix = s.fix)
    (hf : FrameOK s ty fr c top) (hW : Stable c.env W) (htop : fr.base + 1 ≤ s.stack.size)
    (h : ErrS sq ty { c with env := W } cs { fr with scopes := top0 :: fr.scopes } frs Rt sm b' e s3) :
    ErrS s ty c cs fr frs Rt true b' e s3 :=
  ⟨h.1, fun v hv => RetPost_trans (Extends_refl s ty) (Keeps_of_sameLev hsl _) hst hfa rfl hW.1 htop
      (by
        obtain ⟨ty2, fr2, x2, rest⟩ := h.2.1 v hv
        exact ⟨ty2, fr2, x2, rest⟩),
    fun st he => by
      obtain ⟨R, h1, h2⟩ := h.2.2.1 st he; exact ⟨R, h1, left_pop hsl hst hfa hf hW h2⟩,
    fun he => by
      obtain ⟨R, h1, h2⟩ := h.2.2.2 he; exact ⟨R, h1, left_pop hsl hst hfa hf hW h2⟩⟩

/-- A block run in a scope of its own: the frame is as it was, less the names the block defined,
however the block is left. -/
theorem scoped_block (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC}
    {fr : Frame} {frs : List Frame} {body : List Stmt} {Γ : Ctx} {Rt : Option Ty} {lp tr : Bool} {cg : Nat}
    {b b' : BSt} {inner : Env} (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmts p.funcs Rt lp tr Γ body = true) (hc : checkBody cg c.env body b = .ok (inner, b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt true b' inner
      ((pushScope >>= fun _ => runBlock g body >>= fun _ => popScope) s) := by
  cases cg with
  | zero => exact (checkBody_zero hc).elim
  | succ cg =>
  obtain ⟨after, hcs, e⟩ := checkBody_ok hc
  subst e
  have hfr := hrun.2.1
  rw [bind_ok_run (pushScope_run hfr)]
  have hsl : SameLev s { s with frames := { fr with scopes := [] :: fr.scopes } :: frs } := sameLev_of rfl rfl
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hrun.1 hfr
  have hrunq : Run p A { s with frames := { fr with scopes := [] :: fr.scopes } :: frs } ty c cs
      { fr with scopes := [] :: fr.scopes } frs :=
    ⟨⟨hrun.1.1, hrun.1.2.1, hrun.1.2.2.1, hrun.1.2.2.2.1, FrameOK_congr hsl (FrameOK_push hf),
      FramesOK_congr hsl _ _ _ hfs⟩, rfl, hrun.2.2.1, hrun.2.2.2⟩
  have hres := hB _ ty c cs _ frs body Γ Rt lp tr cg b after b' hrunq (by simp) hE ht hcs hk.gb hk.T hk.R hk.O hk.m
    hk.set hk.lp hk.tr hk.rc
  show SRes s ty c cs fr frs Rt true b' _
    ((runBlock g body >>= fun _ => popScope) { s with frames := { fr with scopes := [] :: fr.scopes } :: frs })
  apply res_bind
  · intro u s3 h3
    rw [h3] at hres
    have hres' : PostS _ ty c cs _ frs after s3 := hres
    obtain ⟨ty3, fr3, h1, h2, hf3, h4⟩ := id hres'
    rw [popScope_run hf3]
    exact (postS_pop (W := c.env) hsl rfl ⟨rfl, rfl⟩ hf (by rw [FC_env_self c]; exact hres') hf3).1
  · intro e s3 h3
    rw [h3] at hres
    exact errS_pop (W := c.env) (sm := false) hsl rfl ⟨rfl, rfl⟩ hf (Stable.refl _) (top_ge hrun.1 hfr)
      (by rw [FC_env_self c]; exact hres)

/-- The frame read at regions that claim no more, of the names there were at the start. -/
theorem postS_into {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {E M : Env} {Γ : Ctx} (hE : EnvOK c.env Γ) (hS : Stable c.env E)
    (hn : ∀ y, (E.slot.lookup y).isSome → (c.env.slot.lookup y).isSome)
    (hMs : M.slot = c.env.slot) (hMt : M.types = c.env.types) (hMd : M.d = c.env.d)
    (hMk : SameKeys c.env.region M.region) (hI : Into E.region M.region)
    (h : PostS s ty c cs fr frs E s') : PostS s ty c cs fr frs M s' := by
  refine postS_env (fun s1 ty1 fr1 top hf => ?_) h
  have h4 : ∀ y, (E.slot.lookup y).isSome ↔ (E.types.lookup y).isSome := hf.2.2.2.1
  have hsl : ∀ y, M.slot.lookup y = E.slot.lookup y := by
    intro y; rw [hMs]
    cases h : c.env.slot.lookup y with
    | some sl => rw [(hS.2 y (by rw [h]; rfl)).1, h]
    | none =>
      cases h2 : E.slot.lookup y with
      | none => rfl
      | some _ => have := hn y (by rw [h2]; rfl); rw [h] at this; cases this
  have hty : ∀ y, M.types.lookup y = E.types.lookup y := by
    intro y; rw [hMt]
    cases h : c.env.types.lookup y with
    | some t => rw [(hS.2 y ((hE.2.1 y).mpr (by rw [h]; rfl))).2, h]
    | none =>
      cases h2 : E.types.lookup y with
      | none => rfl
      | some _ =>
        have := (hE.2.1 y).mp (hn y ((h4 y).mpr (by rw [h2]; rfl)))
        rw [h] at this; cases this
  refine FrameOK_regions hf hsl hty (by rw [hMd]; exact hS.1.symm) ?_
  intro x t v hx hcl
  refine hI x ((hMk x).mp (hE.2.2.1 x ?_)) _ _ _ _ (argsOK_of_frameOK (c := { c with env := E }) hf) hcl
  rw [← hMt, hty, hx]; rfl

/-- What a `Stop`, a `Skip` or a failure leaves, once the scopes it left are cut away, read at
regions its own were joined into. -/
theorem left_into {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {R X : RegMap} {Γ : Ctx} (hE : EnvOK c.env Γ) (hk : SameKeys c.env.region X) (hI : Into R X)
    (h : Left s ty c cs fr frs true R s') :
    ∃ fr', s'.frames = fr' :: frs ∧
      PostS s ty c cs fr frs { c.env with region := X } (cut s' fr' frs fr.scopes.length) := by
  obtain ⟨fr', E, hf, hp, hs, hr, hn⟩ := h
  refine ⟨fr', hf, ?_⟩
  -- the regions of `E` are those recorded, for every name it has
  have hp2 : PostS s ty c cs fr frs { E with region := R } (cut s' fr' frs fr.scopes.length) :=
    postS_env (e1 := E) (e2 := { E with region := R })
      (fun s1 ty1 fr1 top hf => FrameOK_regions (l := E) (env2 := { E with region := R }) hf (fun _ => rfl) (fun _ => rfl) rfl
      (fun x t v hx hcl => by show claim _ _ _ (R.lookup x) v; rw [← hr x (by rw [hx]; rfl)]; exact hcl)) hp
  exact postS_into (E := { E with region := R }) hE hs (hn rfl) rfl rfl rfl hk hI hp2

/-- One step after another, the first ending at the names there were: what the second gives, from
the start. -/
theorem res_then {s s1 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {b' : BSt} {e1 env' : Env} {r : EStateM.Result Stop St Unit}
    (hrun : Run p A s ty c cs fr frs) (hS : Stable c.env e1)
    (hsm : ∀ y, (e1.slot.lookup y).isSome → (c.env.slot.lookup y).isSome)
    (h1 : PostS s ty c cs fr frs e1 s1)
    (h2 : ∀ ty1 fr1, Extends s ty ty1 → Keeps s s1 s.stack.size → s1.stack = s.stack → fr1.base = fr.base →
      Run p A s1 ty1 { c with env := e1 } cs fr1 frs →
      SRes s1 ty1 { c with env := e1 } cs fr1 frs Rt true b' env' r) :
    SRes s ty c cs fr frs Rt true b' env' r := by
  obtain ⟨ty1, fr1, x1, i1, f1, hb, hk, hl, st1, fu1, an1, ke1⟩ := h1
  have h := h2 ty1 fr1 x1 ke1 st1 hb ⟨i1, f1, fu1.trans hrun.2.2.1, an1.trans hrun.2.2.2⟩
  exact res_mono (fun _ _ hp => PostS_trans x1 ke1 st1 ⟨fu1, an1⟩ hb hk hl hp)
    (fun _ _ he => errS_trans x1 ke1 st1 ⟨fu1, an1⟩ hb hk hl hS (fun _ => hsm) (top_ge hrun.1 hrun.2.1) he) h

/-- `Done.`, or a rabbit left another way: its arena freed, one depth less. -/
theorem postS_unrabbit {s s4 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {inner : Env} (hrun : Run p A s ty c cs fr frs) (hsl : ∀ y sl, inner.slot.lookup y = some sl → sl ≤ c.env.d)
    (h : PostS (pushed s) ty { c with env := { c.env with d := c.env.d + 1 } } cs fr frs inner s4) :
    PostS s ty c cs fr frs { inner with d := c.env.d } (popped s4) := by
  obtain ⟨hf, _⟩ := frameOK_of_inv hrun.1 hrun.2.1
  have hz := hrun.1.2.2.2.1
  have hslp : SameLev s (pushed s) := SameLev_pushed hrun.1.2.1
  have hL : s.stack.toList.length = s.stack.size := Array.length_toList
  have htL : s.arenas.size ∉ s.stack.toList := fun hm => Nat.lt_irrefl _ (hrun.1.1.1 _ hm)
  have hd0 : fr.base + c.env.d = s.stack.size - 1 := hf.1
  obtain ⟨ty3, fr4, hx3, hi4, hf4, hb4, hk4, hl4, hst4, hfu4, han4, hke4⟩ := h
  have hs4 : s4.stack.toList = s.stack.toList ++ [s.arenas.size] := by rw [hst4]; simp [pushed]
  obtain ⟨hfo4, hfs4⟩ := frameOK_of_inv hi4 hf4
  have hsh := FrameOK_shallower hfo4 (d' := c.env.d) hsl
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

theorem left_unrabbit {s s3 : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr fr' : Frame} {frs : List Frame}
    {R : RegMap} {Γ : Ctx} (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ) (hf' : s3.frames = fr' :: frs)
    (h : Left (pushed s) ty { c with env := { c.env with d := c.env.d + 1 } } cs fr frs true R s3) :
    Left s ty c cs fr frs true R (popped (cut s3 fr' frs fr.scopes.length)) := by
  obtain ⟨fr2, E, hf2, hp, hs, hr, hn⟩ := h
  rw [hf'] at hf2; cases hf2
  have hsl : ∀ y sl, E.slot.lookup y = some sl → sl ≤ c.env.d := by
    intro y sl hy
    have hy2 := hn rfl y (by rw [hy]; rfl)
    have e := (hs.2 y hy2).1
    rw [hy] at e
    exact hE.2.2.2 y sl e.symm
  have hp2 := postS_unrabbit hrun hsl hp
  have hlen : (fr'.scopes.drop (fr'.scopes.length - fr.scopes.length)).length = fr.scopes.length := by
    obtain ⟨_, fr5, _, _, hf5, _, _, hl5, _⟩ := hp
    cases hf5; exact hl5
  refine ⟨_, { E with d := c.env.d }, rfl, ?_, ⟨rfl, hs.2⟩, hr, hn⟩
  rw [cut_self rfl hlen]
  exact hp2

end Cufet
