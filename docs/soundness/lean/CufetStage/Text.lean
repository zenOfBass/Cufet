import CufetStage.Copy
/-
Lemma 4 for the stores of a text (B35, B36). A text is an object that holds nothing, and nothing is
ever stored into one. Where a series too deep would be refused, a text is copied first: to a depth the
checker knows, or into the arena the series it goes into is in. Lemma 7: the copy is exactly there.
-/
namespace Cufet

variable [Cert]

variable {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}

/-- What a store's text is once it is where it is to be: the state is as it was but for the copy. -/
def Placed (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame) (v' : Val) (s2 : St)
    (ty2 : Nat → Ty) : Prop :=
  Extends s ty ty2 ∧ Inv s2 ty2 (c :: cs) ∧ s2.frames = fr :: frs ∧ s2.stack = s.stack ∧ s2.funcs = s.funcs ∧
    s2.fix = s.fix ∧ Keeps s s2 s.stack.size ∧ valOK s2 ty2 .X v'

/-- Lemma 7: a text copied into an arena that is on the stack is exactly there. -/
theorem text_copied {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {v : Val}
    {a la gas : Nat} (hi : Inv s ty (c :: cs)) (hfr : s.frames = fr :: frs) (hv : valOK s ty .X v) (hl : Live s v)
    (hla : idxIn s.stack.toList a = some la) :
    match copyV gas a [] v s with
    | .ok v' s2 => ∃ ty2, Grown s s2 ∧ Placed s ty c cs fr frs v' s2 ty2 ∧ ∀ j, j ∈ refs v' → objLev s2 j = some la
    | .error e _ => e = .halt := by
  have h := copyV_ok (a := a) gas [] s ty v .X hi.1 hi.2.1 hla (Or.inr (by simp)) hv.1 hv.2 hl
  cases hc : copyV gas a [] v s with
  | error e s2 => rw [hc] at h; exact h
  | ok v' s2 =>
    rw [hc] at h
    obtain ⟨ty2, hg, hx, hh, hp, hr, _⟩ := h
    have hi2 := inv_grown hi hg hx hh
    refine ⟨ty2, hg, ⟨hx, hi2, ?_, hg.stack, ?_, ?_, hg.keeps _, hp, fun j hj => ⟨(hr j hj).1, (hr j hj).2.1⟩⟩,
      fun j hj => (hr j hj).2.2⟩
    · obtain ⟨_, e, _⟩ := hg; subst e; exact hfr
    · obtain ⟨_, e, _⟩ := hg; subst e; rfl
    · obtain ⟨_, e, _⟩ := hg; subst e; rfl

omit [Cert] in
theorem copyTo_none {sid : Nat} {v o : Val} {s : St} (h : s.ann.cp.lookup sid = some none) :
    copyTo sid v o s = .ok v s := by
  simp [copyTo, h, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]

omit [Cert] in
theorem copyTo_depth {sid k a : Nat} {v o : Val} {s : St} {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs)
    (h : s.ann.cp.lookup sid = some (some (.depth k))) (ha : s.stack[fr.base + k]? = some a) :
    copyTo sid v o s = copyV (deepFuel s) a [] v s := by
  simp [copyTo, h, frame, hfr, ha, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]

omit [Cert] in
theorem copyTo_home {sid i : Nat} {v : Val} {s : St} (h : s.ann.cp.lookup sid = some (some .home)) (hi : i < s.heap.size) :
    copyTo sid v (.obj i) s = copyV (deepFuel s) s.heap[i].hdr [] v s := by
  simp [copyTo, h, getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]

omit [Cert] in
theorem idx_of_stack {s : St} (ha : ArenaOK s) {a k : Nat} (h : s.stack[k]? = some a) : idxIn s.stack.toList a = some k :=
  (idxIn_iff _ _ _ ha.2.1).mpr (by rw [getElem?_toList_eq]; exact h)

theorem fits_text {s : St} {ty : Nat → Ty} {i l : Nat} {v : Val} (hty : ty i = .SX) (hlev : objLev s i = some l)
    (hv : valOK s ty .X v) (h : ∀ j, j ∈ refs v → ∃ l', objLev s j = some l' ∧ l' ≤ l) : Fits s ty i v := by
  refine ⟨fun h => (by rw [hty] at h; cases h), fun j hj => ⟨(hv.2 j hj).1, fun _ => ?_, fun l2 hl2 => ?_⟩, fun _ => hv.1,
    fun h => by rw [hty] at h; cases h⟩
  · rw [hty]; exact (hv.2 j hj).2
  · rw [hlev] at hl2; cases hl2; exact h j hj

theorem placed_trans {s s1 s2 : St} {ty ty1 ty2 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {v : Val}
    (hx : Extends s ty ty1) (hst : s1.stack = s.stack) (hfu : s1.funcs = s.funcs) (hfi : s1.fix = s.fix)
    (hk : Keeps s s1 s.stack.size) (h : Placed s1 ty1 c cs fr frs v s2 ty2) : Placed s ty c cs fr frs v s2 ty2 := by
  obtain ⟨x2, i2, f2, st2, fu2, fi2, k2, hv⟩ := h
  rw [hst] at k2
  exact ⟨Extends_trans hx x2 hk.1, i2, f2, st2.trans hst, fu2.trans hfu, fi2.trans hfi, Keeps_trans hk k2, hv⟩

/-- B35: a text on its way into the series `i`, which the name `x` holds: where it ends it fits, and
growing the series changes nothing. -/
theorem text_ready {s s1 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat}
    {x : String} {v : Val} {i : Nat} {b : BSt} {r : Reg}
    (hgb : GoodB p S A b) (hfix : s.fix = (A, Cert.home)) (hx1 : Extends s ty ty1) (hs1 : s1.stack = s.stack)
    (hfu1 : s1.funcs = s.funcs) (han1 : s1.fix = s.fix) (hk1 : Keeps s s1 s.stack.size)
    (hi1 : Inv s1 ty1 (c :: cs)) (hfr1 : s1.frames = fr :: frs)
    (htx : c.env.types.lookup x = some .SX) (hw : lookupIn fr.scopes x = some (.obj i))
    (hst : (∃ k, c.env.region.lookup x = some (.E k) ∧ ∀ A, b.fixed = some A → A.ov.lookup sid = some (some k) ∧
          A.cp.lookup sid = some (if r.ub > k then some (.depth k) else none)) ∨
       (b.home = true ∧ (c.env.region.lookup x).isSome ∧ ∀ A, b.fixed = some A → A.cp.lookup sid = some (some .home)))
    (hcl : claim s1 fr.base c.args (some r) v) (hv : valOK s1 ty1 .X v) (hlive : Live s1 v) :
    match copyTo sid v (.obj i) s1 with
    | .ok v' s2 => ∃ ty2, Placed s ty c cs fr frs v' s2 ty2 ∧ Fits s2 ty2 i v' ∧ grow sid (.obj i) s2 = .ok () s2
    | .error e _ => e = .halt := by
  have hfx : s1.ann = A ∧ s1.home = Cert.home := by
    have h := han1.trans hfix
    exact ⟨congrArg Prod.fst h, congrArg Prod.snd h⟩
  obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
  obtain ⟨w, hw2, hval, hb, hclx⟩ := name_facts hf htx
  rw [hw] at hw2; cases hw2
  obtain ⟨l, hl, _⟩ := hb i (by simp [refs])
  have hi := objLev_lt hl
  have htyi : ty1 i = .SX := (hval.2 i (by simp [refs])).2
  have hhdr : idxIn s1.stack.toList s1.heap[i].hdr = some l := by
    unfold objLev at hl; simpa [hi] using hl
  -- copied into the arena the series is in, whichever way that was found
  have copied : copyTo sid v (.obj i) s1 = copyV (deepFuel s1) s1.heap[i].hdr [] v s1 →
      (∀ s2 : St, s2.frames = fr :: frs → s2.ann = s1.ann → s2.home = s1.home →
        ∀ hi2 : i < s2.heap.size, s2.heap[i].buf = s2.heap[i].hdr → s2.override = none → objLev s2 i = some l → ArenaOK s2 →
          grow sid (.obj i) s2 = .ok () s2) →
      match copyTo sid v (.obj i) s1 with
      | .ok v' s2 => ∃ ty2, Placed s ty c cs fr frs v' s2 ty2 ∧ Fits s2 ty2 i v' ∧ grow sid (.obj i) s2 = .ok () s2
      | .error e _ => e = .halt := by
    intro e hgrow
    rw [e]
    have h := text_copied (gas := deepFuel s1) hi1 hfr1 hv hlive hhdr
    cases hc : copyV (deepFuel s1) s1.heap[i].hdr [] v s1 with
    | error e s2 => rw [hc] at h; exact h
    | ok v' s2 =>
      rw [hc] at h
      obtain ⟨ty2, hg, hp, hlev⟩ := h
      have hl2 : objLev s2 i = some l := by rw [hg.lev hi]; exact hl
      have hi2 : i < s2.heap.size := Nat.lt_of_lt_of_le hi hg.size
      have hfi2 := hp.2.2.2.2.2.1
      refine ⟨ty2, placed_trans hx1 hs1 hfu1 han1 hk1 hp,
        fits_text (by rw [hp.1 i hi]; exact htyi) hl2 hp.2.2.2.2.2.2.2 (fun j hj => ⟨l, hlev j hj, Nat.le_refl _⟩), ?_⟩
      exact hgrow s2 hp.2.2.1 (congrArg Prod.fst hfi2) (congrArg Prod.snd hfi2) hi2
        (hp.2.1.2.1 i hi2).1 hp.2.1.2.2.1 hl2 hp.2.1.1
  rcases hst with ⟨k, hreg, hann⟩ | ⟨hh, _, hann⟩
  · obtain ⟨hov, hcp⟩ := hann A hgb.2.2.1
    rw [hreg] at hclx
    have hlk : l = fr.base + k := by
      have := hclx.1 i (by simp [refs]); rw [hl] at this; exact Option.some.inj this
    subst hlk
    have hgrow : ∀ s2 : St, s2.frames = fr :: frs → s2.ann = s1.ann → ∀ hi2 : i < s2.heap.size,
        s2.heap[i].buf = s2.heap[i].hdr → s2.override = none → objLev s2 i = some (fr.base + k) → ArenaOK s2 →
        grow sid (.obj i) s2 = .ok () s2 := by
      intro s2 hfr2 han2 hi2 hw1 ho hl2 ha2
      exact grow_noop hfr2 ho hi2 hw1 (by unfold annOf; rw [han2, hfx.1, hov]; rfl) (stack_at_lev ha2 hl2 hi2)
    by_cases hub : r.ub > k
    · simp only [hub, ↓reduceIte] at hcp
      exact copied (copyTo_depth hfr1 (by rw [hfx.1]; exact hcp) (stack_at_lev hi1.1 hl hi))
        (fun s2 hfr2 han2 _ hi2 hw1 ho hl2 ha2 => hgrow s2 hfr2 han2 hi2 hw1 ho hl2 ha2)
    · simp only [hub, ↓reduceIte] at hcp
      rw [copyTo_none (by rw [hfx.1]; exact hcp)]
      refine ⟨ty1, ⟨hx1, hi1, hfr1, hs1, hfu1, han1, hk1, hv⟩, fits_text htyi hl hv (fun j hj => ?_),
        hgrow s1 hfr1 rfl hi (hi1.2.1 i hi).1 hi1.2.2.1 hl hi1.1⟩
      obtain ⟨l', hl', hle⟩ := claim_le (argsOK_of_frameOK hf) r hcl j hj
      exact ⟨l', hl', by omega⟩
  · have hh1 : s1.home = true := by rw [hfx.2, ← hgb.2.2.2]; exact hh
    exact copied (copyTo_home (by rw [hfx.1]; exact hann A hgb.2.2.1) hi)
      (fun s2 _ _ hho hi2 hw1 _ _ _ => grow_home (by rw [hho]; exact hh1) hi2 hw1)

/-- A text's store, wherever it says the text is to go: it is there after, or the run stopped itself. -/
theorem copyTo_any {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat}
    {v o : Val} (hi : Inv s ty (c :: cs)) (hfr : s.frames = fr :: frs) (ho : ∀ i, o = .obj i → ∃ l, objLev s i = some l)
    (hv : valOK s ty .X v) (hl : Live s v) :
    match copyTo sid v o s with
    | .ok v' s2 => ∃ ty2, Grown s s2 ∧ Placed s ty c cs fr frs v' s2 ty2 ∧ Live s2 v' ∧
        (s.ann.cp.lookup sid = some none → v' = v ∧ s2 = s) ∧
        (∀ k, s.ann.cp.lookup sid = some (some (.depth k)) → ∀ j, j ∈ refs v' → objLev s2 j = some (fr.base + k)) ∧
        (s.ann.cp.lookup sid = some (some .home) → ∀ i l, o = .obj i → objLev s i = some l →
          ∀ j, j ∈ refs v' → objLev s2 j = some l)
    | .error e _ => e = .halt := by
  -- a copy into an arena of the stack, whichever store asked for it
  have copied : ∀ a la, idxIn s.stack.toList a = some la → copyTo sid v o s = copyV (deepFuel s) a [] v s →
      (∀ k, s.ann.cp.lookup sid = some (some (.depth k)) → la = fr.base + k) →
      (s.ann.cp.lookup sid = some (some .home) → ∀ i l, o = .obj i → objLev s i = some l → la = l) →
      s.ann.cp.lookup sid ≠ some none →
      match copyTo sid v o s with
      | .ok v' s2 => ∃ ty2, Grown s s2 ∧ Placed s ty c cs fr frs v' s2 ty2 ∧ Live s2 v' ∧
          (s.ann.cp.lookup sid = some none → v' = v ∧ s2 = s) ∧
          (∀ k, s.ann.cp.lookup sid = some (some (.depth k)) → ∀ j, j ∈ refs v' → objLev s2 j = some (fr.base + k)) ∧
          (s.ann.cp.lookup sid = some (some .home) → ∀ i l, o = .obj i → objLev s i = some l →
            ∀ j, j ∈ refs v' → objLev s2 j = some l)
      | .error e _ => e = .halt := by
    intro a la hla e hd hh hn
    have h := text_copied (gas := deepFuel s) hi hfr hv hl hla
    rw [e]
    cases hc : copyV (deepFuel s) a [] v s with
    | error e s2 => rw [hc] at h; exact h
    | ok v' s2 =>
      rw [hc] at h
      obtain ⟨ty2, hg, hp, hlev⟩ := h
      exact ⟨ty2, hg, hp, fun j hj => ⟨la, hlev j hj⟩, fun h => absurd h hn, fun k hk j hj => by rw [← hd k hk]; exact hlev j hj,
        fun hk i l e1 e2 j hj => by rw [← hh hk i l e1 e2]; exact hlev j hj⟩
  have halts : copyTo sid v o s = .error .halt s → ∀ {Q : Val → St → Prop}, (match copyTo sid v o s with
      | .ok v' s2 => Q v' s2
      | .error e _ => e = .halt) := by
    intro e Q; rw [e]
  cases hcp : s.ann.cp.lookup sid with
  | none =>
    have : copyTo sid v o s = .ok v s := by
      simp [copyTo, hcp, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
    rw [this]
    exact ⟨ty, Grown.refl s, ⟨Extends_refl s ty, hi, hfr, rfl, rfl, rfl, Keeps_refl s _, hv⟩, hl, fun h => (by cases h), fun k h => (by cases h),
      fun h => by cases h⟩
  | some to =>
    cases to with
    | none =>
      rw [copyTo_none hcp]
      exact ⟨ty, Grown.refl s, ⟨Extends_refl s ty, hi, hfr, rfl, rfl, rfl, Keeps_refl s _, hv⟩, hl, fun _ => ⟨rfl, rfl⟩,
        fun k h => (by cases h), fun h => by cases h⟩
    | some to =>
      rw [hcp] at copied
      cases to with
      | depth k =>
        cases ha : s.stack[fr.base + k]? with
        | none =>
          exact halts (by
            simp [copyTo, hcp, frame, hfr, ha, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure,
              throw, throwThe, MonadExceptOf.throw, EStateM.throw])
        | some a =>
          exact copied a _ (idx_of_stack hi.1 ha) (copyTo_depth hfr hcp ha) (fun k' e => by cases e; rfl) (fun h => by cases h) (by simp)
      | home =>
        cases o with
        | obj i =>
          obtain ⟨l, hl'⟩ := ho i rfl
          have hi' := objLev_lt hl'
          have hhdr : idxIn s.stack.toList s.heap[i].hdr = some l := by
            unfold objLev at hl'; simpa [hi'] using hl'
          exact copied _ l hhdr (copyTo_home hcp hi') (fun k e => by cases e)
            (fun _ i' l' e1 e2 => by cases e1; rw [hl'] at e2; exact Option.some.inj e2) (by simp)
        | _ =>
          exact halts (by simp [copyTo, hcp, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get,
            throw, throwThe, MonadExceptOf.throw, EStateM.throw])

theorem body_insx (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.insx sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.insx sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.insx sid x e) s) := by
  obtain ⟨hΓx, hte, _⟩ := typedStmt_insx ht
  obtain ⟨hst, henv⟩ := checkStmt_insx hc
  subst henv
  have htx : c.env.types.lookup x = some .SX := by rw [← hE.1 x]; exact hΓx
  obtain ⟨r, b1, hr, hg, htop, hstore⟩ := storeText_ok hst
  have hspec := hX s ty c cs fr frs e Γ .X (some r) b b1 hrun hE hte hr hgb (hT.back hg)
  show SRes s ty c cs fr frs Rt false b' c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => chk w >>= fun o => copyTo sid v o >>= fun v' =>
      grow sid o >>= fun _ => append o v') s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, hlive⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    have nonobj : ∀ w : Val, (∀ i, w ≠ .obj i) → SRes s ty c cs fr frs Rt false b' c.env
        ((chk w >>= fun o => copyTo sid v o >>= fun v' => grow sid o >>= fun _ => append o v') s1) := by
      intro w hw
      rw [bind_ok_run (chk_nonobj hw)]
      -- a text that is not a series' to be put in: it is copied or not, and then there is nowhere to put it
      apply res_bind
      · intro v' s2 _
        rw [bind_ok_run (grow_nonobj hw), append_nonobj hw]; exact errS_halt
      · intro e1 s2 h2
        have hh : e1 = .halt := by
          have h := copyTo_any (sid := sid) hi1 hfr1 (o := w) (fun i h => absurd h (hw i)) hve hlive
          rw [h2] at h; exact h
        subst hh; exact errS_halt
    cases w with
    | obj i =>
      obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
      rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
      have h := text_ready (sid := sid) (p := p) (S := S) hgb hrun.2.2.2 hx1 hs1 hfu1 han1 hk1 hi1 hfr1 htx hw hstore
        (hcl fr frs hrun.2.1) hve hlive
      apply res_bind
      · intro v' s2 h2
        rw [h2] at h
        obtain ⟨ty2, ⟨x2, i2, f2, st2, fu2, fi2, k2, _⟩, hfits, hgrow⟩ := h
        rw [bind_ok_run hgrow, append_run]
        exact postS_write x2 i2 f2 st2 fu2 fi2 k2 (SameLev_appended s2 i v') (HeapOK_appended i2.2.1 hfits)
          rfl rfl rfl rfl ⟨rfl, rfl⟩
      · intro e1 s2 h2
        rw [h2] at h
        have hh : e1 = .halt := h
        subst hh; exact errS_halt
    | none => exact nonobj .none (fun _ h => by cases h)
    | num => exact nonobj .num (fun _ h => by cases h)
    | box u => exact nonobj (.box u) (fun _ h => by cases h)
    | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
    | clo a1 b1 u u' => exact nonobj (.clo a1 b1 u u') (fun _ h => by cases h)
    | cap u u' => exact nonobj (.cap u u') (fun _ h => by cases h)
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz htop hspec

theorem body_setix (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.setix sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.setix sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.setix sid x e) s) := by
  obtain ⟨hΓx, hte, _⟩ := typedStmt_setix ht
  obtain ⟨hst, henv⟩ := checkStmt_setix hc
  subst henv
  have htx : c.env.types.lookup x = some .SX := by rw [← hE.1 x]; exact hΓx
  obtain ⟨r, b1, hr, hg, htop, hstore⟩ := storeText_ok hst
  have hspec := hX s ty c cs fr frs e Γ .X (some r) b b1 hrun hE hte hr hgb (hT.back hg)
  show SRes s ty c cs fr frs Rt false b' c.env
    ((evalE g e >>= fun v => lookup x >>= fun w => chk w >>= fun o => firstElem o >>= fun _ => copyTo sid v o >>= fun v' =>
      match o with
      | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.set! 0 v' }
      | _ => throw .halt) s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, hlive⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    obtain ⟨w, hw, _, hwb, _⟩ := name_facts hf htx
    rw [bind_ok_run (lookup_run hfr1 hw)]
    have nonobj : ∀ w : Val, (∀ i, w ≠ .obj i) → SRes s ty c cs fr frs Rt false b' c.env
        ((chk w >>= fun o => firstElem o >>= fun _ => copyTo sid v o >>= fun v' =>
          match o with
          | .obj i => modifyObj i fun ob => { ob with elems := ob.elems.set! 0 v' }
          | _ => throw .halt) s1) := by
      intro w hw
      rw [bind_ok_run (chk_nonobj hw), bind_err_run (firstElem_nonobj hw)]
      exact errS_halt
    cases w with
    | obj i =>
      obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
      rw [bind_ok_run (chk_live hi1.1 hi1.2.1 hl)]
      have h := text_ready (sid := sid) (p := p) (S := S) hgb hrun.2.2.2 hx1 hs1 hfu1 han1 hk1 hi1 hfr1 htx hw hstore
        (hcl fr frs hrun.2.1) hve hlive
      have hi := objLev_lt hl
      cases hw0 : s1.heap[i].elems[0]? with
      | none => rw [bind_err_run (firstElem_empty (objLev_lt hl) hw0)]; exact errS_halt
      | some w0 =>
      rw [bind_ok_run (firstElem_run (objLev_lt hl) hw0)]
      apply res_bind
      · intro v' s2 h2
        rw [h2] at h
        obtain ⟨ty2, ⟨x2, i2, f2, st2, fu2, fi2, k2, _⟩, hfits, _⟩ := h
        exact postS_write x2 i2 f2 st2 fu2 fi2 k2 (SameLev_seted s2 i v' 0) (HeapOK_seted i2.2.1 hfits)
          rfl rfl rfl rfl ⟨rfl, rfl⟩
      · intro e1 s2 h2
        rw [h2] at h
        have hh : e1 = .halt := h
        subst hh; exact errS_halt
    | none => exact nonobj .none (fun _ h => by cases h)
    | num => exact nonobj .num (fun _ h => by cases h)
    | box u => exact nonobj (.box u) (fun _ h => by cases h)
    | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
    | clo a1 b1 u u' => exact nonobj (.clo a1 b1 u u') (fun _ h => by cases h)
    | cap u u' => exact nonobj (.cap u u') (fun _ h => by cases h)
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz htop hspec

/-- B36: a text given to a name: copied to the name's level when it may be deeper, and then exactly
there. -/
theorem body_setx (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.setx sid x e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.setx sid x e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.setx sid x e) s) := by
  obtain ⟨hΓx, hte, _⟩ := typedStmt_setx ht
  have htx : c.env.types.lookup x = some .X := by rw [← hE.1 x]; exact hΓx
  obtain ⟨r, b1, sl, hr, hg, htop, hsl, hcase⟩ := setText_ok (checkStmt_setx hc)
  have hspec := hX s ty c cs fr frs e Γ .X (some r) b b1 hrun hE hte hr hgb (hT.back hg)
  show SRes s ty c cs fr frs Rt false b' env' ((evalE g e >>= fun v => copyTo sid v .none >>= fun v' => assign x v') s)
  apply res_bind
  · intro v s1 hv
    rw [hv] at hspec
    obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hcl, hve, hlive⟩ := hspec
    have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
    have hann : s1.ann = A := congrArg Prod.fst (han1.trans hrun.2.2.2)
    have hcl1 := hcl fr frs hrun.2.1
    -- whichever state the text is ready in, giving it to the name is `becomes`
    have give : ∀ (s2 : St) (ty2 : Nat → Ty) (v' : Val) (r' : Reg), Placed s ty c cs fr frs v' s2 ty2 →
        (∀ j, j ∈ refs v' → ∃ l, objLev s2 j = some l ∧ l ≤ fr.base + sl) → claim s2 fr.base c.args (some r') v' →
        env' = setEnv c.env x (some r') → SRes s ty c cs fr frs Rt false b' env' (assign x v' s2) := by
      intro s2 ty2 v' r' hp hw hcl2 he
      obtain ⟨x2, i2, f2, st2, fu2, fi2, k2, hval⟩ := hp
      obtain ⟨hf, hfs⟩ := frameOK_of_inv i2 f2
      have hin : x ∈ (fr.scopes.map keys).flatten := (hf.2.2.1 x).mp (by rw [htx]; rfl)
      obtain ⟨scs', has, hk, hl⟩ := assignIn_spec fr.scopes x v' hin
      rw [assign_run f2 has, he]
      have hnew := FrameOK_assign hf htx hsl hval hw hcl2 hk hl
      have hsl2 : SameLev s2 { s2 with frames := { fr with scopes := scs' } :: frs } := sameLev_of rfl rfl
      have hlen : scs'.length = fr.scopes.length := by
        have := congrArg List.length hk; simpa using this
      exact ⟨ty2, { fr with scopes := scs' }, x2,
        ⟨i2.1, i2.2.1, i2.2.2.1, i2.2.2.2.1, FrameOK_congr hsl2 hnew, FramesOK_congr hsl2 _ _ _ hfs⟩,
        rfl, rfl, by simp only [List.map_drop, hk], hlen, st2, fu2, fi2, k2⟩
    obtain ⟨hf, _⟩ := frameOK_of_inv hi1 hfr1
    rcases hcase with ⟨_, he, hcp⟩ | ⟨hub, he, hcp⟩
    · -- copied to the name's level, which is on the stack
      have hle : fr.base + sl < s1.stack.size := by
        have h1 := hE.2.2.2 x sl hsl
        have h2 := hf.1
        have h3 := hi1.2.2.2.1
        omega
      have hst : s1.stack[fr.base + sl]? = some s1.stack[fr.base + sl] := by simp [hle]
      rw [show (copyTo sid v .none >>= fun v' => assign x v') s1 = (copyV (deepFuel s1) s1.stack[fr.base + sl] [] v >>= fun v' => assign x v') s1 from by
        show EStateM.bind _ _ s1 = EStateM.bind _ _ s1
        unfold EStateM.bind
        rw [copyTo_depth hfr1 (by rw [hann]; exact hcp A hgb.2.2.1) hst]]
      have h := text_copied (gas := deepFuel s1) hi1 hfr1 hve hlive (idx_of_stack hi1.1 hst)
      apply res_bind
      · intro v' s2 h2
        rw [h2] at h
        obtain ⟨ty2, _, hp, hlev⟩ := h
        exact give s2 ty2 v' (.E sl) (placed_trans hx1 hs1 hfu1 han1 hk1 hp) (fun j hj => ⟨_, hlev j hj, Nat.le_refl _⟩)
          ⟨hlev, hp.2.2.2.2.2.2.2.1⟩ he
      · intro e1 s2 h2
        rw [h2] at h
        have hh : e1 = .halt := h
        subst hh; exact errS_halt
    · rw [bind_ok_run (copyTo_none (by rw [hann]; exact hcp A hgb.2.2.1))]
      refine give s1 ty1 v r ⟨hx1, hi1, hfr1, hs1, hfu1, han1, hk1, hve⟩ (fun j hj => ?_) hcl1 he
      obtain ⟨l, hl, hle⟩ := claim_le (argsOK_of_frameOK hf) r hcl1 j hj
      exact ⟨l, hl, by omega⟩
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz htop hspec

omit [Cert] in
theorem typedStmt_putt {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {key e : Expr}
    (h : typedStmt fs Rt lp tr Γ (.putt sid x key e) = some Γ') :
    Γ.lookup x = some .MT ∧ typeE fs Γ key = some .X ∧ typeE fs Γ e = some .S := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; exact ⟨hc.1.1, hc.1.2, hc.2⟩
  · cases h

omit [Cert] in
theorem typedStmt_remt {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid : Nat} {x : String} {key : Expr}
    (h : typedStmt fs Rt lp tr Γ (.remt sid x key) = some Γ') : Γ.lookup x = some .MT ∧ typeE fs Γ key = some .X := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; simp only [Bool.and_eq_true, beq_iff_eq] at hc; exact hc
  · cases h

omit [Cert] in
theorem typedStmt_remk {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {Γ Γ' : Ctx} {sid k : Nat} {x : String}
    (h : typedStmt fs Rt lp tr Γ (.remk sid x k) = some Γ') : (Γ.lookup x).isSome := by
  simp only [typedStmt] at h
  split at h
  · rename_i hc; cases hl : Γ.lookup x with
    | none => rw [hl] at hc; cases hc
    | some _ => rfl
  · cases h

/-- B41: a store into a map keyed by text. The key is copied to the map's level first when it may be
deeper, so it is no deeper than the map, and the value is judged as a series' item is. -/
theorem body_putt (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {key e : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.putt sid x key e) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.putt sid x key e) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.putt sid x key e) s) := by
  obtain ⟨hΓx, htk, hte⟩ := typedStmt_putt ht
  obtain ⟨kr, b1, t, b2, hkr, hreg, hst, hcp, henv⟩ := checkStmt_putt hc
  subst henv
  have htx : c.env.types.lookup x = some .MT := by rw [← hE.1 x]; exact hΓx
  obtain ⟨r, be, hr, hsub, hlet, hstore⟩ := storeInto_ok hst
  have g1 := g_regionE _ _ _ _ _ hkr
  have ge := g_regionE _ _ _ _ _ hr
  have g3 := g_setCopy _ _ _ _ _ hcp
  have t3 := (q_setCopy _ _ _ _ _ hcp).top
  have te := (n_regionE _ _ _ _ _ hr).top
  have hT2 := hT.back g3
  have hgb1 := hgb.grow g1
  have hann := setCopy_fixed (((hgb1.grow ge).grow hsub.1).2.2.1) hcp
  have hlet' : ∀ r', r = some r' → ∃ b1 b3, letGo r' b1 = .ok ((), b3) ∧ Grows b3 b2 := fun r' e => ⟨be, hlet r' e⟩
  have hspec := hX s ty c cs fr frs key Γ .X kr b b1 hrun hE htk hkr hgb ((hT2.back hsub.1).back ge)
  show SRes s ty c cs fr frs Rt false b' c.env
    ((evalE g key >>= fun k => evalE g e >>= fun v => lookup x >>= fun w => chk w >>= fun o => copyTo sid k o >>= fun k' =>
      textOf k' >>= fun want => match o with
        | .obj i => getObj i >>= fun ob => findText want ob.tkeys.toList 0 >>= fun at' => match at' with
          | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
          | none => grow sid o >>= fun _ => pushKeyT o k' >>= fun _ => append o v
        | _ => throw .halt) s)
  apply res_bind
  rotate_left
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz ((te.trans hsub.2).trans t3) hspec
  intro k s1 hv
  rw [hv] at hspec
  obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, hclk, hvk, hlk⟩ := hspec
  have hspec := hX s1 ty1 c cs fr frs e Γ .S r b1 be
    ⟨hi1, hf1.trans hrun.2.1, hfu1.trans hrun.2.2.1, han1.trans hrun.2.2.2⟩ hE hte hr hgb1 (hT2.back hsub.1)
  apply res_bind
  rotate_left
  · intro e1 s2 hv; rw [hv] at hspec
    exact errS_of_errX hrun.2.1 hz (hsub.2.trans t3) (errX_trans hx1 hs1 hf1 hfu1 han1 hk1 hspec)
  intro v s2 hv
  rw [hv] at hspec
  obtain ⟨ty2, hx2, hi2, hf2, hs2, hfu2, han2, hk2, hclv, hve, _⟩ := hspec
  have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
  have hfr2 : s2.frames = fr :: frs := hf2.trans hfr1
  obtain ⟨hfa, _⟩ := frameOK_of_inv hi1 hfr1
  obtain ⟨hf, _⟩ := frameOK_of_inv hi2 hfr2
  -- the key as the value left it: what it was, where it was
  rw [hs1] at hk2
  have hlk2 : Live s2 k := fun j hj => by
    obtain ⟨l, h⟩ := hlk j hj
    have := objLev_le_top (L := s1.stack.toList) rfl h
    rw [hs1] at this
    exact ⟨l, hk2.2 j l h (by simpa using this)⟩
  have hst2 : ∀ v, Stays s1 s2 v := fun v j _ l h => by
    have := objLev_le_top (L := s1.stack.toList) rfl h
    rw [hs1] at this
    exact hk2.2 j l h (by simpa using this)
  have hclk2 := claim_move (hst2 k) (fun _ _ _ => hst2 _) kr (hclk fr frs hrun.2.1)
  have hvk2 : valOK s2 ty2 .X k := valOK_move (t := .X) hk2.1 hx2 hvk
  obtain ⟨w, hw, _, hwb, hclx⟩ := name_facts hf htx
  rw [bind_ok_run (lookup_run hfr2 hw), bind_ok_run (chk_alive hi2.1 hi2.2.1 (live_of_bound hwb))]
  have hany := copyTo_any (sid := sid) (o := w) hi2 hfr2 (fun i h => by subst h; exact live_of_bound hwb i (by simp [refs])) hvk2 hlk2
  apply res_bind
  rotate_left
  · intro e1 s3 h3; rw [h3] at hany
    have hh : e1 = .halt := hany
    subst hh; exact errS_halt
  intro k' s3 h3
  rw [h3] at hany
  obtain ⟨ty3, hg, hp, hlk', hno, hdep, hhome⟩ := hany
  have hp' := placed_trans hx1 hs1 hfu1 han1 hk1 (placed_trans hx2 hs2 hfu2 han2 (by rw [hs1]; exact hk2) hp)
  obtain ⟨x3, i3, f3, st3, fu3, fi3, k3, hvk'⟩ := hp'
  rcases textOf_ok i3.1 i3.2.1 hlk' with ⟨want, h⟩ | h
  rotate_left
  · rw [bind_err_run h]; exact errS_halt
  rw [bind_ok_run h]
  cases w with
  | obj i =>
    obtain ⟨l, hl, _⟩ := hwb i (by simp [refs])
    have hi := objLev_lt hl
    have hl3 : objLev s3 i = some l := by rw [hg.lev hi]; exact hl
    have hi3 := objLev_lt hl3
    have hann2 : s2.ann = A := congrArg Prod.fst ((han2.trans han1).trans hrun.2.2.2)
    rw [hann2] at hno hdep hhome
    rw [hreg] at hclx
    -- B41: the key is no deeper than the map
    have hkey : ∀ j, j ∈ refs k' → ∃ l', objLev s3 j = some l' ∧ l' ≤ l := by
      intro j hj
      cases t with
      | E n =>
        have hln : l = fr.base + n := by
          have := hclx.1 i (by simp [refs]); rw [hl] at this; exact Option.some.inj this
        dsimp only at hann
        split at hann
        · exact ⟨_, hdep n hann j hj, by omega⟩
        · rename_i hub
          obtain ⟨e1, e2⟩ := hno hann
          subst e1; subst e2
          cases kr with
          | none => rw [show refs k' = [] from hclk2.2] at hj; cases hj
          | some r1 =>
            obtain ⟨l', h1, h2⟩ := claim_le (argsOK_of_frameOK hf) r1 hclk2 j hj
            simp at hub
            exact ⟨l', h1, by omega⟩
      | _ => exact ⟨l, hhome hann i l rfl hl j hj, Nat.le_refl _⟩
    show SRes s ty c cs fr frs Rt false b' c.env
      ((getObj i >>= fun ob => findText want ob.tkeys.toList 0 >>= fun at' => match at' with
          | some j => modifyObj i fun ob => { ob with elems := ob.elems.set! j v }
          | none => grow sid (.obj i) >>= fun _ => pushKeyT (.obj i) k' >>= fun _ => append (.obj i) v) s3)
    rw [bind_ok_run (getObj_at hi3)]
    rcases lookText i3 hl3 hi3 want with ⟨o, h⟩ | h
    rotate_left
    · rw [bind_err_run h]; exact errS_halt
    rw [bind_ok_run h]
    have hst3 : ∀ v, Stays s2 s3 v := fun v j _ l h => by rw [hg.lev (objLev_lt h)]; exact h
    have hve3 : valOK s3 ty3 .S v := valOK_move (t := .S) hg.size hp.1 hve
    have hel : ElemOK s3 ty3 (leadTy .MT) v :=
      ⟨fun h => (by cases h), fun j hj => ⟨(hve3.2 j hj).1, fun _ => (hve3.2 j hj).2⟩, fun _ => hve3.1, fun h => by cases h⟩
    obtain ⟨hfits, hgrow⟩ := store_fits (sid := sid) hgb1 hrun.2.2.2 fi3 i3 f3 htx (by simp) hw (by simp [refs])
      hreg hT2 hlet' hstore (claim_move (hst3 v) (fun _ _ _ => hst3 _) r (hclv fr frs hfr1)) hel hi3
    cases o with
    | some j =>
      exact postS_write x3 i3 f3 st3 fu3 fi3 k3 (SameLev_seted s3 i v j) (HeapOK_seted i3.2.1 hfits)
        rfl rfl rfl rfl ⟨rfl, rfl⟩
    | none =>
      show SRes s ty c cs fr frs Rt false b' c.env
        ((grow sid (.obj i) >>= fun _ => pushKeyT (.obj i) k' >>= fun _ => append (.obj i) v) s3)
      rw [bind_ok_run hgrow, bind_ok_run (rfl : pushKeyT (.obj i) k' s3 = .ok ()
        (upd s3 i fun ob => { ob with tkeys := ob.tkeys.push k' })), append_run]
      have hl1 := SameLev_upd s3 i (f := fun ob => { ob with tkeys := ob.tkeys.push k' }) (fun _ => rfl)
      have hks : KeysAt s3 ty3 i [k'] := fun e he => by
        simp at he; subst he
        refine ⟨hvk'.1, fun j hj => ⟨(hvk'.2 j hj).1, (hvk'.2 j hj).2, fun l2 hl2 => ?_⟩⟩
        rw [hl3] at hl2; cases hl2; exact hkey j hj
      exact postS_write x3 i3 f3 st3 fu3 fi3 k3 (hl1.trans (SameLev_appended _ i v))
        (HeapOK_appended (HeapOK_keyedT i3.2.1 hks) (Fits_congr hl1 hfits)) rfl rfl rfl rfl ⟨rfl, rfl⟩
  | none => exact errS_halt
  | num => exact errS_halt
  | box _ => exact errS_halt
  | crate _ => exact errS_halt
  | clo _ _ _ _ => exact errS_halt
  | cap _ _ => exact errS_halt

/-- An entry taken away: the map holds less, and nothing is freed or moved. -/
theorem dropped_post {s s1 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hx1 : Extends s ty ty1) (hi1 : Inv s1 ty1 (c :: cs)) (hfr1 : s1.frames = fr :: frs) (hs1 : s1.stack = s.stack)
    (hfu1 : s1.funcs = s.funcs) (han1 : s1.fix = s.fix) (hk1 : Keeps s s1 s.stack.size) (i j : Nat) :
    PostS s ty c cs fr frs c.env (upd s1 i fun ob => ob.without j) :=
  postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 (SameLev_upd s1 i (fun _ => rfl)) (HeapOK_dropped hi1.2.1 i j)
    rfl rfl rfl rfl ⟨rfl, rfl⟩

theorem body_remk {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid k : Nat} {x : String} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.remk sid x k) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.remk sid x k) b = .ok (env', b')) :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.remk sid x k) s) := by
  obtain ⟨t, hΓx⟩ := Option.isSome_iff_exists.mp (typedStmt_remk ht)
  obtain ⟨henv, _⟩ := checkStmt_remk hc
  subst henv
  obtain ⟨hf, _⟩ := frameOK_of_inv hrun.1 hrun.2.1
  obtain ⟨w, hw, _, hb, _⟩ := name_facts hf (by rw [← hE.1 x]; exact hΓx)
  show SRes s ty c cs fr frs Rt false b' c.env ((lookup x >>= fun w => chk w >>= fun o => match o with
    | .obj i => getObj i >>= fun ob => match ob.at k with
      | some j => dropEntry o j
      | none => pure ()
    | _ => throw .halt) s)
  rw [bind_ok_run (lookup_run hrun.2.1 hw), bind_ok_run (chk_alive hrun.1.1 hrun.1.2.1 (live_of_bound hb))]
  cases w with
  | obj i =>
    obtain ⟨l, hl, _⟩ := hb i (by simp [refs])
    have hi := objLev_lt hl
    show SRes s ty c cs fr frs Rt false b' c.env ((getObj i >>= fun ob => match ob.at k with
      | some j => dropEntry (.obj i) j
      | none => pure ()) s)
    rw [bind_ok_run (getObj_at hi)]
    cases hk : s.heap[i].at k with
    | some j => exact dropped_post (Extends_refl s ty) hrun.1 hrun.2.1 rfl rfl rfl (Keeps_refl s _) i j
    | none =>
      exact postS_write (Extends_refl s ty) hrun.1 hrun.2.1 rfl rfl rfl (Keeps_refl s _) ⟨rfl, fun _ => rfl⟩ hrun.1.2.1
        rfl rfl rfl rfl ⟨rfl, rfl⟩
  | none => exact errS_halt
  | num => exact errS_halt
  | box _ => exact errS_halt
  | crate _ => exact errS_halt
  | clo _ _ _ _ => exact errS_halt
  | cap _ _ => exact errS_halt

theorem body_remt (hX : SpecExpr p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {x : String} {key : Expr} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.remt sid x key) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.remt sid x key) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hT : Within b' c)
    (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.remt sid x key) s) := by
  obtain ⟨hΓx, htk⟩ := typedStmt_remt ht
  obtain ⟨kr, hkr, henv⟩ := checkStmt_remt hc
  subst henv
  have htx : c.env.types.lookup x = some .MT := by rw [← hE.1 x]; exact hΓx
  obtain ⟨hf, _⟩ := frameOK_of_inv hrun.1 hrun.2.1
  obtain ⟨w, hw, _, hb, _⟩ := name_facts hf htx
  have hspec := hX s ty c cs fr frs key Γ .X kr b b' hrun hE htk hkr hgb hT
  show SRes s ty c cs fr frs Rt false b' c.env ((lookup x >>= fun w => chk w >>= fun o => evalE g key >>= fun k =>
    textOf k >>= fun want => match o with
      | .obj i => getObj i >>= fun ob => findText want ob.tkeys.toList 0 >>= fun at' => match at' with
        | some j => dropEntry o j
        | none => pure ()
      | _ => throw .halt) s)
  rw [bind_ok_run (lookup_run hrun.2.1 hw), bind_ok_run (chk_alive hrun.1.1 hrun.1.2.1 (live_of_bound hb))]
  apply res_bind
  rotate_left
  · intro e1 s1 hv; rw [hv] at hspec; exact errS_of_errX hrun.2.1 hz (Top.refl _) hspec
  intro k s1 hv
  rw [hv] at hspec
  obtain ⟨ty1, hx1, hi1, hf1, hs1, hfu1, han1, hk1, _, _, hlive⟩ := hspec
  have hfr1 : s1.frames = fr :: frs := hf1.trans hrun.2.1
  rcases textOf_ok hi1.1 hi1.2.1 hlive with ⟨want, h⟩ | h
  rotate_left
  · rw [bind_err_run h]; exact errS_halt
  rw [bind_ok_run h]
  cases w with
  | obj i =>
    obtain ⟨w', hw', _, hb', _⟩ := name_facts (frameOK_of_inv hi1 hfr1).1 htx
    rw [hw] at hw'; cases hw'
    obtain ⟨l, hl, _⟩ := hb' i (by simp [refs])
    have hi := objLev_lt hl
    show SRes s ty c cs fr frs Rt false b' c.env ((getObj i >>= fun ob => findText want ob.tkeys.toList 0 >>= fun at' => match at' with
      | some j => dropEntry (.obj i) j
      | none => pure ()) s1)
    rw [bind_ok_run (getObj_at hi)]
    rcases lookText hi1 hl hi want with ⟨o, h⟩ | h
    rotate_left
    · rw [bind_err_run h]; exact errS_halt
    rw [bind_ok_run h]
    cases o with
    | some j => exact dropped_post hx1 hi1 hfr1 hs1 hfu1 han1 hk1 i j
    | none =>
      exact postS_write hx1 hi1 hfr1 hs1 hfu1 han1 hk1 ⟨rfl, fun _ => rfl⟩ hi1.2.1 rfl rfl rfl rfl ⟨rfl, rfl⟩
  | none => exact errS_halt
  | num => exact errS_halt
  | box _ => exact errS_halt
  | crate _ => exact errS_halt
  | clo _ _ _ _ => exact errS_halt
  | cap _ _ => exact errS_halt

end Cufet
