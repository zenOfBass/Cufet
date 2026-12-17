import CufetStage.Exits
/-
Loops (B18 to B20), Lemma 4's case: every turn starts from a state the head's regions are true of,
because the head is a fixed point. Before the first turn they are no less than those before the
loop; the end of a turn and every `Skip` were joined into them; and what a `Stop` leaves was joined
into those after the loop.
-/
namespace Cufet

variable [Cert]

variable {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}

/-- Up to `n` turns of a While from a state its head is true of. -/
def SpecLoop (p : Prog) (S : List (String × Summary)) (A : Ann) (g : Nat) : Prop :=
  ∀ n s ty c cs fr frs body Γ Rt tr cg bk inner bk' X b', Run p A s ty c cs fr frs → EnvOK c.env Γ →
    typedStmts p.funcs Rt true tr Γ body = true → checkBody cg c.env body bk = .ok (inner, bk') →
    Chk p S A c true tr bk bk' → Into inner.region c.env.region →
    (∀ R, leaves bk' false R → Into R c.env.region) →
    SameKeys c.env.region X → Into c.env.region X → (∀ R, leaves bk' true R → Into R X) →
    ((∀ R, fails bk' R → fails b' R) ∧ ∀ R, raises bk' R → raises b' R) →
    SRes s ty c cs fr frs Rt true b' { c.env with region := X } (loopTurns g n body s)

/-- The turns of a For each, from the `k`-th of the series `i`: its row is checked with the region
of that series, weakened, as it was before the loop, and the series has not moved since. -/
def SpecEach (p : Prog) (S : List (String × Summary)) (A : Ann) (g : Nat) : Prop :=
  ∀ i k n s ty c cs fr frs row key whole t rx body Γ Γb Rt tr cg bk inner bk' X b', Run p A s ty c cs fr frs →
    EnvOK c.env Γ → RowOK Γ Γb (rowsOf row t key (some rx)) →
    (((leadTy t = heldTy (ty i) ∧ t ≠ .F) ∧ ty i ≠ .SF) ∨ (t = .F ∧ ty i = .SF)) →
    claim s fr.base c.args (some rx) (.obj i) → (∃ l, objLev s i = some l ∧ l ≤ s.stack.size - 1) →
    typedStmts p.funcs Rt true tr Γb body = true →
    checkBody cg (withRow c.env (rowsOf row t key (some rx))) body bk = .ok (inner, bk') →
    Chk p S A c true tr bk bk' → Into inner.region c.env.region →
    (∀ R, leaves bk' false R → Into R c.env.region) →
    SameKeys c.env.region X → Into c.env.region X → (∀ R, leaves bk' true R → Into R X) →
    ((∀ R, fails bk' R → fails b' R) ∧ ∀ R, raises bk' R → raises b' R) →
    SRes s ty c cs fr frs Rt true b' { c.env with region := X } (eachTurns g i k n row key whole body s)

theorem loop_zero : SpecLoop p S A 0 := by
  intro n s ty c cs fr frs body Γ Rt tr cg bk inner bk' X b' _ _ _ _ _ _ _ _ _ _ _
  exact errS_halt

theorem each_zero : SpecEach p S A 0 := by
  intro i k n s ty c cs fr frs row key whole t rx body Γ Γb Rt tr cg bk inner bk' X b' _ _ _ _ _ _ _ _ _ _ _ _ _ _ _
  exact errS_halt

/-- The loop ends here: what is after it claims no more than its head. -/
theorem loop_end {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Γ : Ctx} {X : RegMap} (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ) (hk : SameKeys c.env.region X)
    (hI : Into c.env.region X) : PostS s ty c cs fr frs { c.env with region := X } s :=
  postS_into (E := c.env) hE (Stable.refl _) (fun _ h => h) rfl rfl rfl hk hI (postS_self hrun)

/-- An exit that the loop does not catch, recorded or not where the loop's own are. -/
theorem errS_through {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {Rt : Option Ty} {bk b' : BSt} {e : Stop} (hl : ∀ st, e ≠ .leave st) 
    (hf : (∀ R, fails bk R → fails b' R) ∧ ∀ R, raises bk R → raises b' R)
    (h : ErrS s ty c cs fr frs Rt true bk e s') : ErrS s ty c cs fr frs Rt true b' e s' :=
  ⟨h.1, h.2.1, fun st he => absurd he (hl st),
    fun he => (by obtain ⟨R, h1, h2⟩ := h.2.2.2.1 he; exact ⟨R, hf.1 R h1, h2⟩),
    fun o he => by obtain ⟨R, h1, h2⟩ := h.2.2.2.2 o he; exact ⟨R, hf.2 R h1, h2⟩⟩

omit [Cert] in
theorem scoped_true {g : Nat} {body : List Stmt} (s : St) :
    (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope >>= fun _ => pure true : M Bool) s =
      match (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope : M Unit) s with
      | .ok _ s' => .ok true s'
      | .error e s' => .error e s' := by
  cases h1 : pushScope s with
  | error e s1 => rw [bind_err_run h1, bind_err_run h1]
  | ok u s1 =>
    rw [bind_ok_run h1, bind_ok_run h1]
    cases h2 : runBlock g body s1 with
    | error e s2 => rw [bind_err_run h2, bind_err_run h2]
    | ok u s2 =>
      rw [bind_ok_run h2, bind_ok_run h2]
      cases h3 : popScope s2 with
      | error e s3 => rw [bind_err_run h3]
      | ok u s3 => rw [bind_ok_run h3]; rfl

theorem loop_step (hW : World p S A) (hB : SpecBlock p S A g) (hL : SpecLoop p S A g) : SpecLoop p S A (g + 1) := by
  intro n s ty c cs fr frs body Γ Rt tr cg bk inner bk' X b' hrun hE ht hc hk hin hskip hkeys hout hstop hfail
  cases n with
  | zero => exact loop_end hrun hE hkeys hout
  | succ n =>
  show SRes s ty c cs fr frs Rt true b' { c.env with region := X } ((choose >>= fun b =>
    if !b then pure () else frame >>= fun f =>
      tryCatch (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope >>= fun _ => pure true) (fun
        | .leave stop => trimScopes f.scopes.length >>= fun _ => pure !stop
        | e => throw e) >>= fun more => if more then loopTurns g n body else pure ()) s)
  rw [bind_ok_run (choose_run s)]
  have hrunc := run_choose hrun
  cases hbit : (s.choices[s.pos]?.getD false) with
  | false => exact loop_end hrunc hE hkeys hout
  | true =>
  show SRes { s with asked := s.asked + 1, pos := s.pos + 1 } ty c cs fr frs Rt true b' { c.env with region := X }
    ((frame >>= fun f =>
      tryCatch (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope >>= fun _ => pure true) (fun
        | .leave stop => trimScopes f.scopes.length >>= fun _ => pure !stop
        | e => throw e) >>= fun more => if more then loopTurns g n body else pure ())
      { s with asked := s.asked + 1, pos := s.pos + 1 })
  generalize { s with asked := s.asked + 1, pos := s.pos + 1 } = sc at hrunc ⊢
  rw [bind_ok_run (frame_run hrunc.2.1)]
  have hblk := scoped_block hB hrunc hE ht hc hk
  have envI := (env_checks p.funcs Rt true tr cg).1 c.env Γ body bk inner bk' hE
    (by rw [hk.gb.2.1]; exact hW.noEmpty) hk.gb.1 ht hc
  -- once more from a state the head is true of
  have again : ∀ s1, PostS sc ty c cs fr frs c.env s1 →
      SRes sc ty c cs fr frs Rt true b' { c.env with region := X } (loopTurns g n body s1) := fun s1 hp =>
    res_then hrunc (Stable.refl _) (fun _ h => h) hp (fun ty1 fr1 _ _ _ _ hr =>
      hL n s1 ty1 { c with env := c.env } cs fr1 frs body Γ Rt tr cg bk inner bk' X b' hr hE ht hc
        ⟨hk.gb, hk.T, hk.R, hk.O, hk.m, hk.set, hk.lp, hk.tr, hk.rc⟩ hin hskip hkeys hout hstop hfail)
  cases hX : (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope : M Unit) sc with
  | ok u s1 =>
    rw [hX] at hblk
    rw [bind_ok_run (a := true) (s1 := s1) (by rw [tryCatch_run, scoped_true, hX])]
    exact again s1 (postS_into hE envI.2.1 (fun y h => (envI.2.2 y).mp h) rfl rfl rfl (SameKeys.refl _) hin hblk)
  | error e s1 =>
    rw [hX] at hblk
    cases e with
    | leave st =>
      obtain ⟨R, hR, hleft⟩ := hblk.2.2.1 st rfl
      cases st with
      | false =>
        obtain ⟨fr', hf', hp⟩ := left_into hE (SameKeys.refl _) (hskip R hR) hleft
        rw [bind_ok_run (a := true) (s1 := cut s1 fr' frs fr.scopes.length) (by
          rw [tryCatch_run, scoped_true, hX]
          show (trimScopes fr.scopes.length >>= fun _ => pure !false : M Bool) s1 = _
          rw [bind_ok_run (trimScopes_run hf' _)]; rfl)]
        exact again _ hp
      | true =>
        obtain ⟨fr', hf', hp⟩ := left_into hE hkeys (hstop R hR) hleft
        rw [bind_ok_run (a := false) (s1 := cut s1 fr' frs fr.scopes.length) (by
          rw [tryCatch_run, scoped_true, hX]
          show (trimScopes fr.scopes.length >>= fun _ => pure !true : M Bool) s1 = _
          rw [bind_ok_run (trimScopes_run hf' _)]; rfl)]
        exact hp
    | freed => exact absurd rfl hblk.1
    | halt => rw [bind_err_run (e := .halt) (s1 := s1) (by rw [tryCatch_run, scoped_true, hX]; rfl)]; exact errS_halt
    | ret v =>
      rw [bind_err_run (e := .ret v) (s1 := s1) (by rw [tryCatch_run, scoped_true, hX]; rfl)]
      exact errS_through (fun _ h => by cases h) hfail hblk
    | failed =>
      rw [bind_err_run (e := .failed) (s1 := s1) (by rw [tryCatch_run, scoped_true, hX]; rfl)]
      exact errS_through (fun _ h => by cases h) hfail hblk
    | raised o =>
      rw [bind_err_run (e := .raised o) (s1 := s1) (by rw [tryCatch_run, scoped_true, hX]; rfl)]
      exact errS_through (fun _ h => by cases h) hfail hblk

/-- A claim about a value no deeper than the top outlives whatever keeps the levels there were. -/
theorem claim_keeps {s s' : St} {K base : Nat} {args : List Val} {v : Val} (hk : Keeps s s' K)
    (hv : ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l < K) (ha : ArgsOK s base args) (hb : base < K) :
    ∀ r, claim s base args (some r) v → claim s' base args (some r) v := fun r h =>
  claim_move (fun j hj l hl => by
      obtain ⟨l0, hl0, hlt⟩ := hv j hj
      rw [hl] at hl0; cases hl0; exact hk.2 j _ hl hlt)
    (fun i w hw j hj l hl => by
      obtain ⟨l0, hl0, hle⟩ := ha i w hw j hj
      rw [hl] at hl0; cases hl0; exact hk.2 j _ hl (by omega)) (some r) h

omit [Cert] in
theorem getObj_run {s : St} {i : Nat} (hi : i < s.heap.size) : getObj i s = .ok s.heap[i] s := by
  simp [getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]

/-- A loop's row, bound: an element of the container, no deeper than it (B19), and for a map keyed by
text its key, no deeper either (B40). -/
theorem row_frame {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} {Γ Γb : Ctx} {row : String}
    {key : Option String} {t : Ty} {rx : Reg} {i l k : Nat} {sc : List (String × Val)} (hh : HeapOK s ty)
    (hf : FrameOK s ty fr c top) (hE : EnvOK c.env Γ) (hl : objLev s i = some l) (hle : l ≤ top) (hi : i < s.heap.size)
    (htt : ((leadTy t = heldTy (ty i) ∧ t ≠ .F) ∧ ty i ≠ .SF) ∨ (t = .F ∧ ty i = .SF))
    (hcl : claim s fr.base c.args (some rx) (.obj i)) (hrow : RowOK Γ Γb (rowsOf row t key (some rx)))
    (hsc : rowScope row key s.heap[i] k = some sc) :
    FrameOK s ty { fr with scopes := sc :: fr.scopes } { c with env := withRow c.env (rowsOf row t key (some rx)) } top ∧
      ∀ b, b ∈ sc → Live s b.2 := by
  obtain ⟨_, _, _, hW2, hW3, hW6⟩ := hh i hi
  -- its value
  have value : ∀ v, s.heap[i].elems[k]? = some v →
      FrameOK s ty { fr with scopes := [(row, v)] :: fr.scopes } { c with env := defEnv c.env row t (some (rowReg t rx)) } top ∧
        Live s v := by
    intro v he
    have hmem : v ∈ s.heap[i].elems.toList := by
      have : s.heap[i].elems.toList[k]? = some v := by simpa using he
      exact List.mem_of_getElem? this
    have hvl : ∀ j, j ∈ refs v → ∃ l', objLev s j = some l' ∧ l' ≤ l := fun j hj => (hW2 v hmem j hj).2.2 l hl
    have hrowv : valOK s ty t v ∧ claim s fr.base c.args (some (rowReg t rx)) v := by
      rcases htt with ⟨ht, hne⟩ | ⟨ht, hne⟩
      · refine ⟨valOK_plain ht.2 ((hW3 v hmem).1 hne) (fun j hj => ⟨(hW2 v hmem j hj).1, by
          rw [ht.1]; exact (hW2 v hmem j hj).2.1 hne⟩), ?_⟩
        unfold rowReg; rw [ite_eq_right ht.2]
        exact claim_below (by simp [refs]) hl ((hW3 v hmem).1 hne) hvl rx hcl
      · subst ht
        obtain ⟨h1, h2⟩ := (hW3 v hmem).2 hne
        exact ⟨h1, claim_belowF (by simp [refs]) hl h1 h2 hvl rx hcl⟩
    have hxt : c.env.types.lookup row = none := by rw [← hE.1 row]; exact hrow.1
    exact ⟨FrameOK_define (FrameOK_push hf) (sc := []) (rest := fr.scopes) rfl hxt hrowv.1
      (fun j hj => by obtain ⟨l', h1, h2⟩ := hvl j hj; exact ⟨l', h1, by omega⟩) hrowv.2,
      fun j hj => by obtain ⟨l', h1, _⟩ := hvl j hj; exact ⟨l', h1⟩⟩
  cases key with
  | none =>
    obtain ⟨v, he, e⟩ := Option.map_eq_some_iff.mp hsc
    subst e
    obtain ⟨h1, h2⟩ := value v he
    exact ⟨h1, fun b hb => by simp at hb; subst hb; exact h2⟩
  | some kn =>
    obtain ⟨v, he, hsc⟩ := Option.bind_eq_some_iff.mp hsc
    obtain ⟨tk, hk, e⟩ := Option.map_eq_some_iff.mp hsc
    subst e
    obtain ⟨h1, h2⟩ := value v he
    have hmem : tk ∈ s.heap[i].tkeys.toList := by
      have : s.heap[i].tkeys.toList[k]? = some tk := by simpa using hk
      exact List.mem_of_getElem? this
    obtain ⟨hp, hr⟩ := hW6 tk hmem
    have hvl : ∀ j, j ∈ refs tk → ∃ l', objLev s j = some l' ∧ l' ≤ l := fun j hj => (hr j hj).2.2 l hl
    obtain ⟨hx1, hs1, hx2, _, _⟩ := hrow
    have hE1 := (envOK_define (t := t) hE hx1 hs1).1
    have h3 := FrameOK_define (x := kn) (t := .X) (r := some rx.weaken) h1 (sc := [(row, v)]) (rest := fr.scopes) rfl
      ((hE1.1 kn).symm.trans hx2)
      (valOK_plain (by simp) hp (fun j hj => ⟨(hr j hj).1, (hr j hj).2.1⟩))
      (fun j hj => by obtain ⟨l', h1, h2⟩ := hvl j hj; exact ⟨l', h1, by omega⟩)
      (claim_below (by simp [refs]) hl hp hvl rx hcl)
    refine ⟨h3, fun b hb => ?_⟩
    simp at hb
    rcases hb with hb | hb <;> subst hb
    · exact fun j hj => by obtain ⟨l', h1, _⟩ := hvl j hj; exact ⟨l', h1⟩
    · exact h2

theorem each_step (hW : World p S A) (hB : SpecBlock p S A g) (hL : SpecEach p S A g) : SpecEach p S A (g + 1) := by
  intro i k n s ty c cs fr frs row key whole t rx body Γ Γb Rt tr cg bk inner bk' X b' hrun hE hrow htt hcl hlev ht hc hk
    hin hskip hkeys hout hstop hfail
  obtain ⟨l, hl, hle⟩ := hlev
  have hi := objLev_lt hl
  show SRes s ty c cs fr frs Rt true b' { c.env with region := X } ((getObj i >>= fun ob =>
    if whole && ob.elems.size != n then throw .halt else if k ≥ n then pure () else
    match rowScope row key ob k with
      | none => pure ()
      | some sc => sc.forM (fun b => chk b.2 >>= fun _ => pure ()) >>= fun _ => frame >>= fun f => pushRow sc >>= fun _ =>
        tryCatch (runBlock g body >>= fun _ => trimScopes f.scopes.length >>= fun _ => pure true) (fun
          | .leave stop => trimScopes f.scopes.length >>= fun _ => pure !stop
          | e => throw e) >>= fun more => if more then eachTurns g i (k + 1) n row key whole body else pure () : M Unit) s)
  rw [bind_ok_run (getObj_run hi)]
  by_cases hwh : (whole && s.heap[i].elems.size != n) = true
  · simp only [hwh, ↓reduceIte]; exact errS_halt
  simp only [hwh, Bool.false_eq_true, ↓reduceIte]
  by_cases hkn : k ≥ n
  · simp only [hkn, ↓reduceIte]; exact loop_end hrun hE hkeys hout
  simp only [hkn, ↓reduceIte]
  cases he : rowScope row key s.heap[i] k with
  | none => exact loop_end hrun hE hkeys hout
  | some sc =>
  have hfr := hrun.2.1
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hrun.1 hfr
  have ha := argsOK_of_frameOK hf
  obtain ⟨hfW, hlive⟩ := row_frame hrun.1.2.1 hf hE hl hle hi htt hcl hrow he
  have hchks : sc.forM (fun b => chk b.2 >>= fun _ => pure ()) s = .ok () s := forM_ok _ s sc (fun b hb => by
    rw [bind_ok_run (chk_alive hrun.1.1 hrun.1.2.1 (hlive b hb))]; rfl)
  show SRes s ty c cs fr frs Rt true b' { c.env with region := X } ((sc.forM (fun b => chk b.2 >>= fun _ => pure ()) >>= fun _ =>
    frame >>= fun f => pushRow sc >>= fun _ =>
    tryCatch (runBlock g body >>= fun _ => trimScopes f.scopes.length >>= fun _ => pure true) (fun
      | .leave stop => trimScopes f.scopes.length >>= fun _ => pure !stop
      | e => throw e) >>= fun more => if more then eachTurns g i (k + 1) n row key whole body else pure () : M Unit) s)
  rw [bind_ok_run hchks, bind_ok_run (frame_run hfr), bind_ok_run (pushRow_run hfr sc)]
  have hsl : SameLev s { s with frames := { fr with scopes := sc :: fr.scopes } :: frs } := sameLev_of rfl rfl
  obtain ⟨hdef1, hdefO, hdef2⟩ := withRow_ok hE hk.O hrow
  have hrunq : Run p A { s with frames := { fr with scopes := sc :: fr.scopes } :: frs } ty
      { c with env := withRow c.env (rowsOf row t key (some rx)) } cs { fr with scopes := sc :: fr.scopes } frs :=
    ⟨⟨hrun.1.1, hrun.1.2.1, hrun.1.2.2.1, hrun.1.2.2.2.1, FrameOK_congr hsl hfW, FramesOK_congr hsl _ _ _ hfs⟩, rfl,
      hrun.2.2.1, hrun.2.2.2⟩
  cases cg with
  | zero => exact (checkBody_zero hc).elim
  | succ cg =>
  obtain ⟨after, hcs, einner⟩ := checkBody_ok hc
  have hres := hB _ ty { c with env := withRow c.env (rowsOf row t key (some rx)) } cs _ frs body _ Rt true tr cg bk after bk'
    hrunq (by simp) hdef1 ht hcs hk.gb hk.T hk.R hdefO hk.m hk.set hk.lp hk.tr hk.rc
  obtain ⟨_, _, hSa⟩ := (env_checks p.funcs Rt true tr cg).2.1 _ _ body bk after bk' hdef1
    (by rw [hk.gb.2.1]; exact hW.noEmpty) hk.gb.1 ht hcs
  have hS1 : Stable c.env after := hdef2.trans hSa
  -- the row gone, the names are those before the loop, and their regions the turn's end
  have hin' : Into (dropNew c.env after).region c.env.region := by
    intro x hx s0 base args w ha0 h
    refine hin x hx s0 base args w ha0 ?_
    rw [einner]
    simp only [dropNew, lookup_keep] at h ⊢
    by_cases hks : (c.env.slot.lookup x).isSome
    · have h1 : ((withRow c.env (rowsOf row t key (some rx))).slot.lookup x).isSome := by
        rw [(hdef2.2 x hks).1]; exact hks
      simp only [hks, h1, ↓reduceIte] at h ⊢; exact h
    · simp only [hks, Bool.false_eq_true, ↓reduceIte] at h
      exact claim_noObj h _
  have again : ∀ s1, PostS s ty c cs fr frs c.env s1 →
      SRes s ty c cs fr frs Rt true b' { c.env with region := X } (eachTurns g i (k + 1) n row key whole body s1) := fun s1 hp =>
    res_then hrun (Stable.refl _) (fun _ h => h) hp (fun ty1 fr1 hx1 hke hst hb hr =>
      hL i (k + 1) n s1 ty1 { c with env := c.env } cs fr1 frs row key whole t rx body Γ Γb Rt tr (cg + 1) bk inner bk' X b' hr hE
        hrow (by rw [hx1 i hi]; exact htt)
        (by
          rw [hb]
          have hd := hf.1
          have hz := hrun.1.2.2.2.1
          exact claim_keeps hke (fun j hj => by simp [refs] at hj; subst hj; exact ⟨l, hl, by omega⟩) ha (by omega) rx hcl)
        ⟨l, hke.2 i l hl (by have := hrun.1.2.2.2.1; omega), by rw [hst]; exact hle⟩ ht hc
        ⟨hk.gb, hk.T, hk.R, hk.O, hk.m, hk.set, hk.lp, hk.tr, hk.rc⟩ hin hskip hkeys hout hstop hfail)
  show SRes s ty c cs fr frs Rt true b' { c.env with region := X }
    ((tryCatch (runBlock g body >>= fun _ => trimScopes fr.scopes.length >>= fun _ => pure true) (fun
      | .leave stop => trimScopes fr.scopes.length >>= fun _ => pure !stop
      | e => throw e) >>= fun more => if more then eachTurns g i (k + 1) n row key whole body else pure () : M Unit)
      { s with frames := { fr with scopes := sc :: fr.scopes } :: frs })
  cases hX : runBlock g body { s with frames := { fr with scopes := sc :: fr.scopes } :: frs } with
  | ok u s3 =>
    rw [hX] at hres
    have hres' : PostS _ ty _ cs _ frs after s3 := hres
    obtain ⟨_, fr3, _, _, hf3, _⟩ := id hres'
    obtain ⟨hp, hlen⟩ := postS_pop hsl rfl ⟨rfl, rfl⟩ hf hres' hf3
    have ecut : cut s3 fr3 frs fr.scopes.length = { s3 with frames := { fr3 with scopes := fr3.scopes.drop 1 } :: frs } := by
      unfold cut; rw [hlen, Nat.add_sub_cancel_left]
    rw [bind_ok_run (a := true) (s1 := cut s3 fr3 frs fr.scopes.length) (by
      rw [tryCatch_run, bind_ok_run hX, bind_ok_run (trimScopes_run hf3 _)]; rfl)]
    rw [← ecut] at hp
    exact again _ (postS_into hE (stable_dropNew (Stable.refl _) hS1) (dropNew_sub _ _) rfl rfl rfl (SameKeys.refl _)
      hin' hp)
  | error e s3 =>
    rw [hX] at hres
    have hblk : ErrS s ty c cs fr frs Rt true bk' e s3 :=
      errS_pop hsl rfl ⟨rfl, rfl⟩ hf hdef2 (top_ge hrun.1 hfr) hres
    cases e with
    | leave st =>
      obtain ⟨R, hR, hleft⟩ := hblk.2.2.1 st rfl
      cases st with
      | false =>
        obtain ⟨fr', hf', hp⟩ := left_into hE (SameKeys.refl _) (hskip R hR) hleft
        rw [bind_ok_run (a := true) (s1 := cut s3 fr' frs fr.scopes.length) (by
          rw [tryCatch_run, bind_err_run hX]
          show (trimScopes fr.scopes.length >>= fun _ => pure !false : M Bool) s3 = _
          rw [bind_ok_run (trimScopes_run hf' _)]; rfl)]
        exact again _ hp
      | true =>
        obtain ⟨fr', hf', hp⟩ := left_into hE hkeys (hstop R hR) hleft
        rw [bind_ok_run (a := false) (s1 := cut s3 fr' frs fr.scopes.length) (by
          rw [tryCatch_run, bind_err_run hX]
          show (trimScopes fr.scopes.length >>= fun _ => pure !true : M Bool) s3 = _
          rw [bind_ok_run (trimScopes_run hf' _)]; rfl)]
        exact hp
    | freed => exact absurd rfl hblk.1
    | halt => rw [bind_err_run (e := .halt) (s1 := s3) (by rw [tryCatch_run, bind_err_run hX]; rfl)]; exact errS_halt
    | ret v =>
      rw [bind_err_run (e := .ret v) (s1 := s3) (by rw [tryCatch_run, bind_err_run hX]; rfl)]
      exact errS_through (fun _ h => by cases h) hfail hblk
    | failed =>
      rw [bind_err_run (e := .failed) (s1 := s3) (by rw [tryCatch_run, bind_err_run hX]; rfl)]
      exact errS_through (fun _ h => by cases h) hfail hblk
    | raised o =>
      rw [bind_err_run (e := .raised o) (s1 := s3) (by rw [tryCatch_run, bind_err_run hX]; rfl)]
      exact errS_through (fun _ h => by cases h) hfail hblk

end Cufet
