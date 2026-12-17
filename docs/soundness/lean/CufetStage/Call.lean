import CufetStage.Block
/-
Lemma 5: a call. The callee's frame starts well formed: each parameter holds the value it was
given, as `param(i)` claims, no deeper than the call, and exactly at it if the callee stores into
it (B8).
-/
namespace Cufet

variable [Cert]

omit [Cert] in
theorem lookup_isSome_iff {β : Type} (x : String) : ∀ (l : List (String × β)), (l.lookup x).isSome ↔ x ∈ l.map (·.1)
  | [] => by simp [List.lookup]
  | (y, b) :: l => by
    rw [lookup_cons]
    by_cases e : x = y
    · subst e; simp
    · simp [e, lookup_isSome_iff x l]

omit [Cert] in
theorem lookup_map_zero (x : String) : ∀ (l : List (String × Ty)),
    (l.map (fun p => (p.1, 0))).lookup x = (l.lookup x).map (fun _ => 0)
  | [] => by simp [List.lookup]
  | (y, t) :: l => by
    simp only [List.map_cons]
    rw [lookup_cons, lookup_cons]
    by_cases e : x = y
    · simp [e]
    · simp only [e, ↓reduceIte]; exact lookup_map_zero x l

omit [Cert] in
theorem distinctNames_nodup : ∀ (l : List String), distinctNames l = true → l.Nodup
  | [], _ => List.nodup_nil
  | x :: l, h => by
    simp only [distinctNames, Bool.and_eq_true] at h
    refine List.nodup_cons.mpr ⟨?_, distinctNames_nodup l h.2⟩
    intro hm; have := h.1; simp [hm] at this

/-- The region of the parameter at `i`: `param(i)`, and for a function value, one not known here. -/
def parReg (t : Ty) (i : Nat) : Reg := if t = .F then .F true [] [i] (.A i) [.any] else .A i

omit [Cert] in
/-- A parameter: its position, the value passed there, and its region. -/
theorem param_lookup (x : String) (t : Ty) : ∀ (k : Nat) (ps : List (String × Ty)) (vs : List Val),
    ps.length = vs.length → ps.lookup x = some t →
    ∃ i, ps[i]? = some (x, t) ∧ ∃ v, ((ps.map (·.1)).zip vs).lookup x = some v ∧ vs[i]? = some v ∧
      (paramRegions k ps).lookup x = some (parReg t (k + i))
  | _, [], _, _, h => by simp [List.lookup] at h
  | _, _ :: _, [], hl, _ => by simp at hl
  | k, (y, ty) :: ps, v0 :: vs, hl, h => by
    rw [lookup_cons] at h
    by_cases e : x = y
    · subst e
      simp only [↓reduceIte, Option.some.injEq] at h
      subst h
      refine ⟨0, rfl, v0, ?_, rfl, ?_⟩
      · simp only [List.map_cons, List.zip_cons_cons]; rw [lookup_cons]; simp
      · simp only [paramRegions]; rw [lookup_cons]; simp [parReg]
    · simp only [e, ↓reduceIte] at h
      obtain ⟨i, hi, v, hv, hvi, hr⟩ := param_lookup x t (k + 1) ps vs (by simpa using hl) h
      refine ⟨i + 1, by simpa using hi, v, ?_, by simpa using hvi, ?_⟩
      · simp only [List.map_cons, List.zip_cons_cons]; rw [lookup_cons]; simp only [e, ↓reduceIte]; exact hv
      · simp only [paramRegions]; rw [lookup_cons]; simp only [e, ↓reduceIte]; rw [hr, show k + 1 + i = k + (i + 1) by omega]

/-- The frame a call pushes, with its ghost: the callee's parameters, given `vs`. -/
def calleeFC (fn : Func) (vs : List Val) (sm : Summary) : FC :=
  { env := paramEnv fn, args := vs, T := sm.stores, R := sm.ret, meth := isMethod fn.name, O := sm.setone,
    D := sm.deep, K := sm.casts }

def calleeFrame (top : Nat) (fn : Func) (vs : List Val) : Frame :=
  { base := top, scopes := [(fn.params.map (·.1)).zip vs] }

theorem frameOK_callee {s : St} {ty : Nat → Ty} {fn : Func} {vs : List Val} {sm : Summary} {top : Nat}
    (hdist : distinctNames (fn.params.map (·.1)) = true) (hlen : vs.length = fn.params.length)
    (hv : ∀ i v, vs[i]? = some v → (∃ q, fn.params[i]? = some q ∧ valOK s ty q.2 v) ∧
      ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ top ∧ (i ∈ sm.stores → l = top))
    (hfn : FnArgs s top sm.casts sm.deep vs) :
    FrameOK s ty (calleeFrame top fn vs) (calleeFC fn vs sm) top := by
  have hnd := distinctNames_nodup _ hdist
  have hkeys : ([(fn.params.map (·.1)).zip vs].map keys).flatten = fn.params.map (·.1) := by
    simp only [List.map_cons, List.map_nil, List.flatten_cons, List.flatten_nil, List.append_nil, keys]
    exact List.map_fst_zip (by simp; omega)
  refine ⟨by simp [calleeFrame, calleeFC, paramEnv], ?_, ?_, ?_, ?_, ?_, hfn⟩
  · show ([(fn.params.map (·.1)).zip vs].map keys).flatten.Nodup
    rw [hkeys]; exact hnd
  · intro x
    show (fn.params.lookup x).isSome ↔ x ∈ ([(fn.params.map (·.1)).zip vs].map keys).flatten
    rw [hkeys]; exact lookup_isSome_iff x fn.params
  · intro x
    show ((fn.params.map (fun p => (p.1, 0))).lookup x).isSome ↔ (fn.params.lookup x).isSome
    rw [lookup_map_zero]; simp
  · intro x t v ht hl
    obtain ⟨i, hi, v', hv', hvi, hr⟩ := param_lookup x t 0 fn.params vs hlen.symm ht
    have e : v' = v := by
      have : lookupIn [(fn.params.map (·.1)).zip vs] x = some v' := by simp [lookupIn, hv']
      exact Option.some.inj (this.symm.trans hl)
    subst e
    obtain ⟨⟨q, hq, hval⟩, hlev⟩ := hv i v' hvi
    rw [hi] at hq; cases hq
    refine ⟨hval, ⟨0, ?_, by simp [calleeFC, paramEnv], ?_⟩, ?_⟩
    · show (fn.params.map (fun p => (p.1, 0))).lookup x = some 0
      rw [lookup_map_zero, show fn.params.lookup x = some t from ht]; rfl
    · intro j hj; obtain ⟨l, hl', hle, _⟩ := hlev j hj; exact ⟨l, hl', by simp [calleeFrame]; omega⟩
    · show claim s top vs ((paramRegions 0 fn.params).lookup x) v'
      rw [hr]; simp only [Nat.zero_add]
      have hpl : place s top vs (.A i) v' := fun j hj => ⟨v', hvi, hj⟩
      unfold parReg
      by_cases hF : t = .F
      · subst hF
        simp only [↓reduceIte]
        refine ⟨hpl, ?_⟩
        rcases hval with h | h
        · exact Or.inl h.1
        · obtain ⟨caps, body, env, ws, e, ⟨sm', hok⟩, _⟩ := cloV_iff.mp h
          exact Or.inr ⟨caps, body, env, ws, sm', e, hok, Or.inr (Or.inl ⟨rfl, ⟨i, by simp, hvi⟩, by simp⟩)⟩
      · simp only [hF, ↓reduceIte]
        exact ⟨hpl, (valOK_out hF hval).1⟩
  · intro i v hv' j hj
    obtain ⟨_, hlev⟩ := hv i v hv'
    exact hlev j hj

omit [Cert] in
theorem paramRegions_isSome (x : String) : ∀ (k : Nat) (ps : List (String × Ty)),
    ((paramRegions k ps).lookup x).isSome ↔ (ps.lookup x).isSome
  | _, [] => by simp [paramRegions, List.lookup]
  | k, (y, t) :: ps => by
    simp only [paramRegions]
    rw [lookup_cons, lookup_cons]
    by_cases e : x = y
    · simp [e]
    · simp only [e, ↓reduceIte]; exact paramRegions_isSome x (k + 1) ps

omit [Cert] in
theorem envOK_param (fn : Func) : EnvOK (paramEnv fn) fn.params := by
  refine ⟨fun _ => rfl, ?_, ?_, ?_⟩
  · intro x
    show ((fn.params.map (fun p => (p.1, 0))).lookup x).isSome ↔ (fn.params.lookup x).isSome
    rw [lookup_map_zero]; simp
  · intro x h
    show ((paramRegions 0 fn.params).lookup x).isSome
    exact (paramRegions_isSome x 0 fn.params).mpr h
  · intro x sl h
    have h' : (fn.params.map (fun p => (p.1, 0))).lookup x = some sl := h
    rw [lookup_map_zero] at h'
    obtain ⟨_, _, e⟩ := Option.map_eq_some_iff.mp h'
    simp [paramEnv]; omega

/-- What the certificate says of a function. -/
theorem certd_of {p : Prog} {S : List (String × Summary)} {A : Ann} {fn : Func} {sm : Summary}
    (hp : distinctNames (fn.params.map (·.1)) = true)
    (ht : typedStmts p.funcs fn.ret false false fn.params fn.body = true) (hr : receiverOK fn = true)
    (hc : certifyFn Cert.home p S A fn = true) (hs : S.lookup fn.name = some sm) : Certd p S A fn sm := by
  refine ⟨hp, ht, hr, ?_⟩
  unfold certifyFn at hc
  rw [hs] at hc
  simp only at hc
  cases hb : checkBody gasB (paramEnv fn) fn.body { bst0 Cert.home p S A with method := isMethod fn.name, pass := fallible fn.name } with
  | error e => rw [hb] at hc; simp at hc
  | ok r =>
    rw [hb] at hc
    obtain ⟨envE, bb⟩ := r
    simp only [Bool.and_eq_true, beq_iff_eq] at hc
    obtain ⟨⟨⟨⟨h1, h2⟩, h3⟩, h4⟩, h5⟩ := hc
    have hgas : gasB = 99999 + 1 := rfl
    rw [hgas] at hb
    obtain ⟨after, hcs, _⟩ := checkBody_ok hb
    refine ⟨99999, _, after, bb, ?_, ?_, ?_, ?_, ?_, ?_, hcs, ?_, ?_, ?_, ?_, ?_⟩
    · exact ⟨rfl, rfl, rfl, rfl⟩
    · rfl
    · rfl
    · rfl
    · rfl
    · rfl
    · intro i hi; rw [← h2]; exact mem_union_right _ _ _ hi
    · intro s0 base args v ha h
      have := retClaim_joinRet ha sm.ret bb.ret (Or.inr h)
      rw [h1] at this; exact this
    · intro h; rw [h] at h3; simpa using h3
    · intro i hi; rw [← h4]; exact mem_union_right _ _ _ hi
    · intro i hi; rw [← h5]; exact mem_union_right _ _ _ hi

omit [Cert] in
theorem array_eq_of_take {a b : Array Nat} {n : Nat} (ha : a.size = n) (hb : b.size = n)
    (h : a.toList.take n = b.toList.take n) : a = b := by
  apply Array.ext'
  have h1 : a.toList.length = n := by simp [ha]
  have h2 : b.toList.length = n := by simp [hb]
  rw [← List.take_length (l := a.toList), ← List.take_length (l := b.toList), h1, h2]
  exact h

omit [Cert] in
theorem bind_ok_run {α β : Type} {m : M α} {f : α → M β} {s s1 : St} {a : α} (h : m s = .ok a s1) :
    (m >>= f) s = f a s1 := by
  show EStateM.bind m f s = _
  unfold EStateM.bind
  rw [h]

omit [Cert] in
theorem bind_err_run {α β : Type} {m : M α} {f : α → M β} {s s1 : St} {e : Stop} (h : m s = .error e s1) :
    (m >>= f) s = .error e s1 := by
  show EStateM.bind m f s = _
  unfold EStateM.bind
  rw [h]

omit [Cert] in
theorem enterF_run {g : Nat} {vs : List Val} {s : St} {fn : Func} (hfl : ¬ s.frames.length > 40) :
    enterF (g + 1) fn vs s =
      (tryCatch (do runBlock g fn.body; let o ← recvOut fn; popFrame; pure (Val.none, o))
        (fun (e : Stop) => match e with
          | Stop.ret v => (do let o ← recvOut fn; popFrame; pure (v, o) : M (Val × Option Val))
          | Stop.failed => (do popFrame; throw Stop.failed : M (Val × Option Val))
          | Stop.raised _ => (do trimScopes 1; let o ← recvOut fn; popFrame; throw (.raised o) : M (Val × Option Val))
          | e => throw e) : M (Val × Option Val))
        { s with frames := calleeFrame (s.stack.size - 1) fn vs :: s.frames } := by
  simp only [enterF, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, hfl, ↓reduceIte]
  rfl

omit [Cert] in
theorem tryCatch_run {α : Type} (m : M α) (h : Stop → M α) (s : St) :
    (tryCatch m h : M α) s = match m s with
      | .ok a s' => .ok a s'
      | .error e s' => h e s' := by
  show EStateM.tryCatch m h s = _
  unfold EStateM.tryCatch
  cases m s <;> rfl

omit [Cert] in
theorem popFrame_run (s : St) : popFrame s = .ok () { s with frames := s.frames.drop 1 } := rfl

omit [Cert] in
theorem recvOut_none {fn : Func} (h : isMethod fn.name = false) (s : St) : recvOut fn s = .ok none s := by
  simp [recvOut, h, pure, EStateM.pure]

omit [Cert] in
theorem recvOut_some {fn : Func} {s : St} {fr : Frame} {frs : List Frame} {w : Val}
    (hm : isMethod fn.name = true) (hp : receiverOK fn = true) (hfr : s.frames = fr :: frs)
    (hl : lookupIn fr.scopes "one" = some w) : recvOut fn s = .ok (some w) s := by
  unfold receiverOK at hp
  rw [hm] at hp
  simp only [Bool.not_true, Bool.false_or, beq_iff_eq] at hp
  cases hps : fn.params with
  | nil => rw [hps] at hp; cases hp
  | cons q rest =>
    rw [hps] at hp
    simp only [List.head?_cons, Option.some.injEq] at hp
    subst hp
    show (if isMethod fn.name then
      (match fn.params with
        | (x, _) :: _ => do pure (some (← lookup x))
        | [] => pure none) else pure none : M (Option Val)) s = _
    rw [hm, hps]
    simp only [↓reduceIte]
    show EStateM.bind (lookup "one") (fun v => pure (some v)) s = _
    unfold EStateM.bind
    rw [lookup_run hfr hl]
    rfl

omit [Cert] in
/-- A method's receiver, as it starts: `one` is its first parameter, a box of slot 0 and region
`param(0)`. -/
theorem oneOK_param {fn : Func} {O : Bool} (hp : receiverOK fn = true) : OneOK (isMethod fn.name) O (paramEnv fn) := by
  intro hm
  unfold receiverOK at hp
  rw [hm] at hp
  simp only [Bool.not_true, Bool.false_or, beq_iff_eq] at hp
  cases hps : fn.params with
  | nil => rw [hps] at hp; cases hp
  | cons q rest =>
    rw [hps] at hp
    simp only [List.head?_cons, Option.some.injEq] at hp
    subst hp
    refine ⟨?_, ?_, fun _ => ?_⟩
    · show fn.params.lookup "one" = _; rw [hps]; simp [List.lookup]
    · show (fn.params.map (fun p => (p.1, 0))).lookup "one" = _; rw [hps]; simp
    · show (paramRegions 0 fn.params).lookup "one" = _; rw [hps]; simp [paramRegions]

omit [Cert] in
/-- Two states with the same heap and the same stack have the same levels. -/
theorem sameLev_of {s s' : St} (hh : s'.heap = s.heap) (hs : s'.stack = s.stack) : SameLev s s' :=
  ⟨by rw [hh], fun j => by unfold objLev; rw [hh, hs]⟩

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

theorem fn_step {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat} (hW : World p S A)
    (hB : SpecBlock p S A g) : SpecFn p S A (g + 1) := by
  intro s ty c cs fr frs fn sm vs hrun hcd hfit
  obtain ⟨hi, hfr, hfu, han⟩ := hrun
  obtain ⟨hlen, hargs, hfn⟩ := hfit
  by_cases hfl : s.frames.length > 40
  · have : enterF (g + 1) fn vs s = .error .halt s := by
      simp [enterF, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, hfl, throw, throwThe,
        MonadExceptOf.throw, EStateM.throw]
    rw [this]; exact Or.inl rfl
  · rw [enterF_run hfl, tryCatch_run]
    have hfc : FrameOK s ty (calleeFrame (s.stack.size - 1) fn vs) (calleeFC fn vs sm) (s.stack.size - 1) :=
      frameOK_callee hcd.params hlen hargs hfn
    have hsl1 : SameLev s ({ s with frames := calleeFrame (s.stack.size - 1) fn vs :: s.frames } : St) :=
      sameLev_of rfl rfl
    have hrun1 : Run p A ({ s with frames := calleeFrame (s.stack.size - 1) fn vs :: s.frames } : St) ty
        (calleeFC fn vs sm) (c :: cs) (calleeFrame (s.stack.size - 1) fn vs) s.frames := by
      refine ⟨⟨hi.1, hi.2.1, hi.2.2.1, hi.2.2.2.1, ⟨FrameOK_congr hsl1 hfc, ?_⟩⟩, rfl, hfu, han⟩
      have h := hi.2.2.2.2
      exact FramesOK_congr hsl1 _ _ _ h
    obtain ⟨cg, b0, after, bb, hgb0, hmb, hps0, hlp0, htr0, hxt0, hcs, hst, hret, hso, hdp⟩ := hcd.body
    have hO0 : OneOK (isMethod fn.name) sm.setone (paramEnv fn) := oneOK_param hcd.recv
    have hrc0 : RecOK (isMethod fn.name) sm.setone b0 := fun _ _ =>
      ⟨fun _ h => (by rw [hlp0] at h; cases h), fun _ h => (by rw [htr0] at h; cases h), fun _ h => by rw [hxt0] at h; cases h⟩
    have hres := hB _ ty (calleeFC fn vs sm) (c :: cs) (calleeFrame (s.stack.size - 1) fn vs) s.frames fn.body
      fn.params fn.ret false false cg b0 after bb hrun1 (by simp [calleeFrame])
      (envOK_param fn) hcd.typedF hcs hgb0 ⟨hst, hdp⟩ hret hO0 hmb hso (fun h => by cases h) (fun h => by cases h)
      hrc0
    have hsz0 := hi.2.2.2.1
    cases hrb : runBlock g fn.body ({ s with frames := calleeFrame (s.stack.size - 1) fn vs :: s.frames } : St) with
    | ok u s2 =>
      rw [hrb] at hres
      obtain ⟨ty', fr', hx, hi2, hf2, hb2, _, _, hst2, hfu2, han2, hk2⟩ := hres
      have hst2' : s2.stack = s.stack := hst2
      have hOend : OneOK (isMethod fn.name) sm.setone after :=
        ((one_checks p.funcs fn.ret sm.setone (isMethod fn.name) cg).2.1 false false (paramEnv fn) fn.params fn.body
          b0 after bb hmb hO0 hrc0 (envOK_param fn) (by rw [hgb0.2.1]; exact hW.noEmpty) hgb0.1
          hcd.typedF hso hcs).1
      obtain ⟨hfo2, _⟩ := frameOK_of_inv hi2 hf2
      have hrecv : ∃ o, recvOut fn s2 = .ok o s2 ∧ RecvRes fn sm vs s2 ty' (s.stack.size - 1) o := by
        cases hmeth : isMethod fn.name with
        | false => exact ⟨none, recvOut_none hmeth s2, And.intro (fun _ => rfl) (fun h => by rw [hmeth] at h; cases h)⟩
        | true =>
          rw [hmeth] at hOend
          obtain ⟨ht1, _, hr1⟩ := hOend rfl
          obtain ⟨w, hw, hval, hw3, hcl⟩ := name_facts hfo2 ht1
          refine ⟨some w, recvOut_some hmeth hcd.recv hf2 hw, And.intro (fun h => by rw [hmeth] at h; cases h)
            (fun _ => ⟨w, rfl, hval, ?_, ?_⟩)⟩
          · intro j hj; obtain ⟨l, hl, hle⟩ := hw3 j hj; exact ⟨l, hl, by rw [hst2'] at hle; exact hle⟩
          · intro hO j hj
            have hcl' := hcl
            rw [hr1 hO] at hcl'
            exact hcl'.1 j hj
      obtain ⟨o, hro, hrr⟩ := hrecv
      rw [bind_ok_run hrb, bind_ok_run hro, bind_ok_run (popFrame_run _)]
      have hsl3 : SameLev s2 ({ s2 with frames := s2.frames.drop 1 } : St) := sameLev_of rfl rfl
      obtain ⟨a2, h2, o2, z2, fs2⟩ := hi2
      rw [hf2] at fs2
      refine ⟨ty', hx, ⟨a2, h2, o2, z2, ?_⟩, by simp [hf2], hst2', hfu2, han2, hk2, fun _ _ => ⟨?_, ?_⟩, ?_, hrr⟩
      · have e3 : ({ s2 with frames := s2.frames.drop 1 } : St).frames = s.frames := by simp [hf2]
        rw [e3]
        have := FramesOK_congr hsl3 _ _ _ fs2.2
        rw [hb2] at this
        simpa [calleeFrame, hst2'] using this
      · cases (‹Ty›) with
        | F => exact Or.inl ⟨trivial, rfl⟩
        | _ => exact ⟨trivial, fun j hj => by simp [refs] at hj⟩
      · show Kept Val.none; unfold Kept; trivial
      · exact retClaim_noObj rfl _
    | error e s2 =>
      rw [hrb] at hres
      obtain ⟨hne, hretp, hlv, hfl, hrz⟩ := hres
      have htop := (t_checks cg).2.1 _ _ _ _ _ hcs
      cases e with
      | freed => exact absurd rfl hne
      | halt => rw [bind_err_run hrb]; exact Or.inl rfl
      | leave st =>
        -- nothing was being looped when the body began, so nothing is recorded, and none left it
        obtain ⟨_, ⟨p1, r1, hp, _⟩, _⟩ := hlv st rfl
        have := htop.1; rw [hp, hlp0] at this; exact this.elim
      | failed =>
        -- passed off (B29): there is no Try here to have recorded it, so the function may fail, and
        -- every rabbit of its it left is gone
        obtain ⟨_, hfails, fr', E, hf', ⟨ty', fr2, hx, hi2, hf2, hb2, _, _, hst2, hfu2, han2, hk2⟩, _, _⟩ := hfl rfl
        have hmay : fallible fn.name = true := by
          rcases hfails with ⟨p1, r1, hp, _⟩ | ⟨_, hp⟩
          · have := htop.2.1; rw [hp, htr0] at this; exact this.elim
          · rw [← hps0, ← htop.2.2.1]; exact hp
        rw [bind_err_run hrb]
        show ErrCall s ty c cs fn sm vs .failed { s2 with frames := s2.frames.drop 1 }
        refine Or.inr (Or.inl ⟨rfl, hmay, ty', hx, ?_, by simp [hf'], hst2, hfu2, han2, hk2⟩)
        obtain ⟨a2, h2, o2, z2, fs2⟩ := hi2
        rw [hf2] at fs2
        have hst2' : s2.stack = s.stack := hst2
        have hsl3 : SameLev s2 ({ s2 with frames := s2.frames.drop 1 } : St) := sameLev_of rfl rfl
        have e3 : ({ s2 with frames := s2.frames.drop 1 } : St).frames = s.frames := by simp [hf']
        refine ⟨a2, h2, o2, z2, ?_⟩
        rw [e3]
        have := FramesOK_congr (s := cut s2 fr' s.frames 1) (s' := { s2 with frames := s2.frames.drop 1 }) (sameLev_of rfl rfl) _ _ _ fs2.2
        rw [hb2] at this
        simpa [calleeFrame, hst2'] using this
      | raised o0 =>
        -- raised (B44): every rabbit of its it left is gone, and a method's receiver is as it had it
        obtain ⟨R, _, hone, fr', E, hf', ⟨ty', fr2, hx, hi2, hf2, hb2, _, _, hst2, hfu2, han2, hk2⟩, hS, hER, _⟩ := hrz o0 rfl
        rw [bind_err_run hrb]
        have hst2' : s2.stack = s.stack := hst2
        have hrecv : ∃ o, recvOut fn (cut s2 fr' s.frames 1) = .ok o (cut s2 fr' s.frames 1) ∧
            RecvRes fn sm vs (cut s2 fr' s.frames 1) ty' (s.stack.size - 1) o := by
          cases hmeth : isMethod fn.name with
          | false => exact ⟨none, recvOut_none hmeth _, And.intro (fun _ => rfl) (fun h => by rw [hmeth] at h; cases h)⟩
          | true =>
            obtain ⟨hfo2, _⟩ := frameOK_of_inv hi2 hf2
            obtain ⟨ht1, hsl1', _⟩ := hO0 hmeth
            have ht2 : E.types.lookup "one" = some .B := by rw [(hS.2 "one" (by show ((paramEnv fn).slot.lookup "one").isSome; rw [hsl1']; rfl)).2]; exact ht1
            obtain ⟨w, hw, hval, hw3, hcl⟩ := name_facts hfo2 ht2
            refine ⟨some w, recvOut_some hmeth hcd.recv hf2 hw, And.intro (fun h => by rw [hmeth] at h; cases h)
              (fun _ => ⟨w, rfl, hval, ?_, ?_⟩)⟩
            · intro j hj; obtain ⟨l, hl, hle⟩ := hw3 j hj; exact ⟨l, hl, by
                have e : (cut s2 fr' s.frames (calleeFrame (s.stack.size - 1) fn vs).scopes.length).stack = s.stack := hst2
                rw [e] at hle; exact hle⟩
            · intro hO j hj
              have hr := hER "one" (by rw [ht2]; rfl)
              have hcl' : claim _ fr2.base vs (E.region.lookup "one") w := hcl
              rw [hr, hone hmeth hO] at hcl'
              exact hcl'.1 j hj
        obtain ⟨o, hro, hrr⟩ := hrecv
        show (match (trimScopes 1 >>= fun _ => recvOut fn >>= fun o => popFrame >>= fun _ => throw (.raised o) : M (Val × Option Val)) s2 with
          | .ok r s' => _
          | .error e s' => ErrCall s ty c cs fn sm vs e s')
        rw [bind_ok_run (trimScopes_run hf' 1), bind_ok_run hro, bind_ok_run (popFrame_run _)]
        refine Or.inr (Or.inr ⟨o, rfl, ty', hx, ?_, by simp [cut], hst2, hfu2, han2, hk2, hrr⟩)
        obtain ⟨a2, h2, o2, z2, fs2⟩ := hi2
        rw [hf2] at fs2
        have e3 : ({ cut s2 fr' s.frames 1 with frames := (cut s2 fr' s.frames 1).frames.drop 1 } : St).frames = s.frames := by simp [cut]
        refine ⟨a2, h2, o2, z2, ?_⟩
        rw [e3]
        have := FramesOK_congr (s := cut s2 fr' s.frames 1) (s' := { cut s2 fr' s.frames 1 with frames := (cut s2 fr' s.frames 1).frames.drop 1 }) (sameLev_of rfl rfl) _ _ _ fs2.2
        rw [hb2] at this
        have e4 : (cut s2 fr' s.frames 1).stack = s.stack := hst2
        rw [show (calleeFrame (s.stack.size - 1) fn vs).base = (cut s2 fr' s.frames 1).stack.size - 1 from by rw [e4]; rfl] at this
        exact this
      | ret v =>
        rw [bind_err_run hrb]
        obtain ⟨ty', fr'', hx, a2, h2, o2, f2, fs2, t2, p2, tk2, ar2, rc2, vt2, fu2, an2, ke2, rv2⟩ := hretp v rfl
        simp only [calleeFrame, calleeFC, paramEnv, Nat.add_zero] at t2 tk2 ar2 rc2 ke2 fs2 rv2
        have hsz : s2.stack.size = s.stack.size := by omega
        have hst2 : s2.stack = s.stack := by
          apply array_eq_of_take hsz rfl
          have := tk2
          rw [show s.stack.size - 1 + 1 = s.stack.size by omega] at this
          exact this
        have hrecv : ∃ o, recvOut fn s2 = .ok o s2 ∧ RecvRes fn sm vs s2 ty' (s.stack.size - 1) o := by
          cases hmeth : isMethod fn.name with
          | false => exact ⟨none, recvOut_none hmeth s2, And.intro (fun _ => rfl) (fun h => by rw [hmeth] at h; cases h)⟩
          | true =>
            obtain ⟨w, hw, hval, hw3, hcl⟩ := rv2 hmeth
            exact ⟨some w, recvOut_some hmeth hcd.recv f2 hw, And.intro (fun h => by rw [hmeth] at h; cases h)
              (fun _ => ⟨w, rfl, hval, hw3, hcl⟩)⟩
        obtain ⟨o, hro, hrr⟩ := hrecv
        show (match (recvOut fn >>= fun o => popFrame >>= fun _ => pure (v, o) : M (Val × Option Val)) s2 with
          | .ok r s' => _
          | .error e s' => _)
        rw [bind_ok_run hro, bind_ok_run (popFrame_run _)]
        have hsl3 : SameLev s2 ({ s2 with frames := s2.frames.drop 1 } : St) := sameLev_of rfl rfl
        refine ⟨ty', hx, ⟨a2, h2, o2, by simp; omega, ?_⟩, by simp [f2], hst2, fu2, an2, ?_, vt2, rc2, hrr⟩
        · have e3 : ({ s2 with frames := s2.frames.drop 1 } : St).frames = s.frames := by simp [f2]
          rw [e3]
          have := FramesOK_congr hsl3 _ _ _ fs2
          simpa [hst2] using this
        · rw [show s.stack.size = s.stack.size - 1 + 1 by omega]; exact ke2

theorem ErrCall.toFn {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fn : Func} {sm : Summary} {vs : List Val} {e : Stop}
    (h : ErrCall s ty c cs fn sm vs e s') : ErrFn s ty c cs fn.name e s' := by
  rcases h with h | h | ⟨o, e1, ty', h1, h2, h3, h4, h5, h6, h7, _⟩
  · exact Or.inl h
  · exact Or.inr (Or.inl h)
  · exact Or.inr (Or.inr ⟨⟨o, e1⟩, ty', h1, h2, h3, h4, h5, h6, h7⟩)

theorem call_step {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat} (hW : World p S A)
    (hF : SpecFn p S A g) : SpecCall p S A (g + 1) := by
  intro s ty c cs fr frs f fn sm vs hrun hfind hsm hfit
  have hfind' : s.funcs.find? (·.name == f) = some fn := by rw [hrun.2.2.1]; exact hfind
  have hname : fn.name = f := by
    have := List.find?_some hfind; simpa using this
  have e : callF (g + 1) f vs s = enterF g fn vs s := by
    simp [callF, lookupFunc, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, hfind', pure, EStateM.pure]
  rw [e]
  exact hF s ty c cs fr frs fn sm vs hrun
    (hW.cert fn sm (List.mem_of_find?_eq_some hfind) (by rw [hname]; exact hsm)) hfit

omit [Cert] in
theorem capsOf_mkCaps : ∀ vs : List Val, capsOf (mkCaps vs) = vs
  | [] => rfl
  | v :: vs => by simp [mkCaps, capsOf, capsOf_mkCaps vs]

theorem Same.refl {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} (hi : Inv s ty (c :: cs)) : Same s ty c cs s :=
  ⟨ty, Extends_refl s ty, hi, rfl, rfl, rfl, rfl, Keeps_refl s _⟩

/-- What casting `v` on `a` runs, once `v` has been read. -/
def castBody (g : Nat) (v a : Val) : M Val :=
  match v with
  | .clo caps body _ vals => do
    let r ← enterF g (lamFn caps body) (a :: capsOf vals)
    pure (if (lamRet body).isSome then r.1 else .none)
  | _ => throw .halt

omit [Cert] in
theorem castF_run {g : Nat} {v a : Val} {s : St} (h : deep (deepFuel s) v s = .ok () s) :
    castF (g + 1) v a s = castBody g v a s := by
  show EStateM.bind get (fun s' => EStateM.bind (deep (deepFuel s') v) (fun _ => castBody g v a)) s = _
  unfold EStateM.bind
  simp only [get, getThe, MonadStateOf.get, EStateM.get]
  rw [h]

theorem sto_plain {P Q : Val → Prop} {v : Val} (h : plainV v) : Sto P Q v := by
  cases v <;> first | (unfold Sto; trivial) | exact h.elim

theorem kept_plain {v : Val} (h : plainV v) : Kept v := by
  cases v <;> first | (unfold Kept; trivial) | exact h.elim

omit [Cert] in
theorem lamRet_S {body : List Stmt} (h : (lamRet body).isSome = true) : lamRet body = some .S := by
  unfold lamRet at h ⊢
  split at h
  · rfl
  · cases h

/-- B24: a function value's body runs as a call's does, on its argument and what it captured. -/
theorem cast_step {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat} (hW : World p S A)
    (hF : SpecFn p S A g) : SpecCast p A (g + 1) := by
  intro s ty c cs fr frs v a R hrun hval hlive haval halive hfit
  have hdeep : deep (deepFuel s) v s = .ok () s := deep_live hrun.1.1 hrun.1.2.1 _ _ hlive
  rw [castF_run hdeep]
  rcases hval with h | h
  · cases v with
    | clo _ _ _ _ => exact h.1.elim
    | none => exact Or.inl rfl
    | num => exact Or.inl rfl
    | obj _ => exact Or.inl rfl
    | box _ => exact Or.inl rfl
    | crate _ => exact Or.inl rfl
    | cap _ _ => exact Or.inl rfl
  · obtain ⟨caps, body, env, vs, hv, _, _, hlen, hcaps⟩ := cloV_iff.mp h
    obtain ⟨sm, hok, hat, hsto, hR⟩ := hfit caps body env vs hv
    have hcd := (hW.lam caps body sm).mp hok
    subst hv
    simp only [castBody]
    rw [capsOf_mkCaps]
    have hst := (stoV_mk sm vs 0).mp hsto
    have top : ∀ {j l : Nat}, objLev s j = some l → l ≤ s.stack.size - 1 := by
      intro j l hl
      have := objLev_le_top (L := s.stack.toList) rfl hl
      simp at this; omega
    have hfitA : ArgsFit s ty (lamFn caps body) sm (a :: vs) := by
      refine ⟨by simp [lamFn, hlen], ?_, ?_⟩
      · intro i w hw
        have hty : ∃ q, (lamFn caps body).params[i]? = some q ∧ valOK s ty q.2 w := by
          cases i with
          | zero => simp at hw; subst hw; exact ⟨("q", .SS), rfl, haval⟩
          | succ i =>
            simp at hw
            have hi : i < caps.length := by
              have := (List.getElem?_eq_some_iff.mp hw).1; omega
            have hc : caps[i]? = some caps[i] := by simp [hi]
            exact ⟨caps[i], by simp [lamFn], hcaps i _ w hc hw⟩
        refine ⟨hty, fun j hj => ?_⟩
        have hl : ∃ l, objLev s j = some l := by
          cases i with
          | zero => simp at hw; subst hw; exact halive j hj
          | succ i => simp at hw; exact hlive j (refs_clo hw hj)
        obtain ⟨l, hl⟩ := hl
        refine ⟨l, hl, top hl, fun his => ?_⟩
        have : objLev s j = some (s.stack.size - 1) := by
          cases i with
          | zero => simp at hw; subst hw; exact hat his j hj
          | succ i => simp at hw; exact (hst i w hw).1 (by rw [Nat.zero_add]; exact his) j hj
        rw [hl] at this; exact Option.some.inj this
      · intro i w hw
        cases i with
        | zero =>
          simp at hw; subst hw
          have hp := (valOK_out (by simp) haval).1
          exact ⟨fun _ => sto_plain hp, fun _ => kept_plain hp⟩
        | succ i =>
          simp at hw
          obtain ⟨_, h2, h3⟩ := hst i w hw
          rw [Nat.zero_add] at h2 h3
          exact ⟨h2, h3⟩
    have h := hF s ty c cs fr frs (lamFn caps body) sm (a :: vs) hrun hcd hfitA
    cases he : enterF g (lamFn caps body) (a :: vs) s with
    | error e1 s1 =>
      rw [he] at h
      show (match (enterF g (lamFn caps body) (a :: vs) >>= fun r => pure (if (lamRet body).isSome then r.1 else .none) : M Val) s with
        | .ok _ s' => _ | .error e s' => _)
      rw [bind_err_run he]
      rcases h.toFn with h | ⟨_, h, _⟩ | h
      · exact Or.inl h
      · simp [lamFn, fallible] at h
      · exact Or.inr h
    | ok r s1 =>
      rw [he] at h
      show (match (enterF g (lamFn caps body) (a :: vs) >>= fun r => pure (if (lamRet body).isSome then r.1 else .none) : M Val) s with
        | .ok _ s' => _ | .error e s' => _)
      rw [bind_ok_run he]
      obtain ⟨ty', h1, h2, h3, h4, h5, h6, h7, h8, h9, _⟩ := h
      show CastPost s ty c cs a R (if (lamRet body).isSome then r.1 else .none) s1
      refine ⟨ty', h1, h2, h3, h4, h5, h6, h7, ?_, ?_⟩
      · by_cases hr : (lamRet body).isSome = true
        · simp only [hr, ↓reduceIte]; exact (h8 .S (lamRet_S hr)).1
        · simp only [hr, Bool.false_eq_true, ↓reduceIte]; exact ⟨trivial, fun j hj => by cases hj⟩
      · by_cases hr : (lamRet body).isSome = true
        · simp only [hr, ↓reduceIte]; exact Or.inr ⟨sm.ret, vs, hR, h9⟩
        · simp only [hr, Bool.false_eq_true, ↓reduceIte]; exact Or.inl rfl

theorem CastPost.same {s s' : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {a r : Val} {R : Option RetSum → List Val → Prop}
    (h : CastPost s ty c cs a R r s') : Same s ty c cs s' := by
  obtain ⟨ty', h1, h2, h3, h4, h5, h6, h7, _⟩ := h
  exact ⟨ty', h1, h2, h3, h4, h5, h6, h7⟩

/-- A new series of series, made on top. -/
theorem fresh_run {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} (hi : Inv s ty (c :: cs))
    {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) :
    newObj s = .ok (.obj s.heap.size) (allocd s) ∧ Same s ty c cs (allocd s) ∧
      (∃ ty', Extends s ty ty' ∧ Inv (allocd s) ty' (c :: cs) ∧ valOK (allocd s) ty' .SS (.obj s.heap.size)) ∧
      Live (allocd s) (.obj s.heap.size) ∧ objLev (allocd s) s.heap.size = some (s.stack.size - 1) := by
  obtain ⟨h1, ty', hx, hi', hf, hs, hfu, hfi, hk, hcl, hv, hl⟩ := evalE_new (g := 0) hi hfr .SS rfl (by simp)
  refine ⟨h1, ⟨ty', hx, hi', hf, hs, hfu, hfi, hk⟩, ⟨ty', hx, hi', hv⟩, hl, ?_⟩
  have := (hcl fr frs hfr).1 s.heap.size (by simp [refs])
  rw [this, (frameOK_of_inv hi hfr).1.1]

omit [Cert] in
theorem live_keeps {s s' : St} (hk : Keeps s s' s.stack.size) {v : Val} (h : Live s v) : Live s' v := by
  intro j hj
  obtain ⟨l, hl⟩ := h j hj
  have := objLev_le_top (L := s.stack.toList) rfl hl
  exact ⟨l, hk.2 j l hl (by simpa using this)⟩

theorem Same.trans {s s1 s2 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} (hx : Extends s ty ty1)
    (hst : s1.stack = s.stack) (hfr : s1.frames = s.frames) (hfu : s1.funcs = s.funcs) (hfi : s1.fix = s.fix)
    (hk : Keeps s s1 s.stack.size) (h : Same s1 ty1 c cs s2) : Same s ty c cs s2 := by
  obtain ⟨ty2, x2, i2, f2, st2, fu2, fi2, k2⟩ := h
  rw [hst] at k2
  exact ⟨ty2, Extends_trans hx x2 hk.1, i2, f2.trans hfr, st2.trans hst, fu2.trans hfu, fi2.trans hfi, Keeps_trans hk k2⟩

theorem castAll_step {p : Prog} {A : Ann} {g : Nat}
    (hC : SpecCast p A g) (hL : SpecCastAll p A g) : SpecCastAll p A (g + 1) := by
  intro s ty c cs fr frs vs hrun hvs
  cases vs with
  | nil => exact Same.refl hrun.1
  | cons v rest =>
    obtain ⟨h1, _, ⟨ty1, x1, i1, hva⟩, hla, hlev⟩ := fresh_run hrun.1 hrun.2.1
    have hk1 := Keeps_allocd s s.stack.size
    have hrun1 : Run p A (allocd s) ty1 c cs fr frs := ⟨i1, hrun.2.1, hrun.2.2.1, hrun.2.2.2⟩
    obtain ⟨hv, hl, hkept⟩ := hvs v List.mem_cons_self
    have hspec := hC (allocd s) ty1 c cs fr frs v (.obj s.heap.size) (fun _ _ => True) hrun1 (valOK_move hk1.1 x1 hv)
      (live_keeps hk1 hl) hva hla (by
        intro caps body env ws e
        rw [e] at hkept
        unfold Kept at hkept
        obtain ⟨sm, hok, h0⟩ := hkept
        exact ⟨sm, hok, fun _ j hj => by simp [refs] at hj; subst hj; exact hlev, stoV_kept sm _ 0 h0, trivial⟩)
    show (match (newObj >>= fun a => castF g v a >>= fun _ => castAll g rest : M Unit) s with
      | .ok _ s' => Same s ty c cs s'
      | .error e s' => ErrC s ty c cs e s')
    rw [bind_ok_run h1]
    cases hc : castF g v (.obj s.heap.size) (allocd s) with
    | error e s2 => rw [bind_err_run hc]; rw [hc] at hspec; exact hspec.imp id (fun h => ⟨h.1, Same.trans (s1 := allocd s) x1 rfl rfl rfl rfl hk1 h.2⟩)
    | ok u s2 =>
      rw [bind_ok_run hc]; rw [hc] at hspec
      obtain ⟨ty2, x2, i2, f2, st2, fu2, fi2, k2⟩ := Same.trans (s1 := allocd s) x1 rfl rfl rfl rfl hk1 hspec.same
      have h := hL s2 ty2 c cs fr frs rest ⟨i2, f2.trans hrun.2.1, fu2.trans hrun.2.2.1, fi2.trans hrun.2.2.2⟩
        (fun w hw => by
          obtain ⟨a1, a2, a3⟩ := hvs w (List.mem_cons_of_mem _ hw)
          exact ⟨valOK_move k2.1 x2 a1, live_keeps k2 a2, a3⟩)
      cases hr : castAll g rest s2 with
      | error e s3 => rw [hr] at h; exact h.imp id (fun h => ⟨h.1, Same.trans x2 st2 f2 fu2 fi2 k2 h.2⟩)
      | ok u3 s3 => rw [hr] at h; exact Same.trans x2 st2 f2 fu2 fi2 k2 h

end Cufet
