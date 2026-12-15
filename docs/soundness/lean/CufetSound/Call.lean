import CufetSound.Block
/-
Lemma 5: a call. The callee's frame starts well formed: each parameter holds the value it was
given, as `param(i)` claims, no deeper than the call, and exactly at it if the callee stores into
it (B8).
-/
namespace Cufet

theorem lookup_isSome_iff {β : Type} (x : String) : ∀ (l : List (String × β)), (l.lookup x).isSome ↔ x ∈ l.map (·.1)
  | [] => by simp [List.lookup]
  | (y, b) :: l => by
    rw [lookup_cons]
    by_cases e : x = y
    · subst e; simp
    · simp [e, lookup_isSome_iff x l]

theorem lookup_map_zero (x : String) : ∀ (l : List (String × Ty)),
    (l.map (fun p => (p.1, 0))).lookup x = (l.lookup x).map (fun _ => 0)
  | [] => by simp [List.lookup]
  | (y, t) :: l => by
    simp only [List.map_cons]
    rw [lookup_cons, lookup_cons]
    by_cases e : x = y
    · simp [e]
    · simp only [e, ↓reduceIte]; exact lookup_map_zero x l

theorem distinctNames_nodup : ∀ (l : List String), distinctNames l = true → l.Nodup
  | [], _ => List.nodup_nil
  | x :: l, h => by
    simp only [distinctNames, Bool.and_eq_true] at h
    refine List.nodup_cons.mpr ⟨?_, distinctNames_nodup l h.2⟩
    intro hm; have := h.1; simp [hm] at this

/-- A parameter: its position, the value passed there, and the region `param(i)`. -/
theorem param_lookup (x : String) (t : Ty) : ∀ (k : Nat) (ps : List (String × Ty)) (vs : List Val),
    ps.length = vs.length → ps.lookup x = some t →
    ∃ i, ps[i]? = some (x, t) ∧ ∃ v, ((ps.map (·.1)).zip vs).lookup x = some v ∧ vs[i]? = some v ∧
      (paramRegions k ps).lookup x = some (.A (k + i))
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
      · simp only [paramRegions]; rw [lookup_cons]; simp
    · simp only [e, ↓reduceIte] at h
      obtain ⟨i, hi, v, hv, hvi, hr⟩ := param_lookup x t (k + 1) ps vs (by simpa using hl) h
      refine ⟨i + 1, by simpa using hi, v, ?_, by simpa using hvi, ?_⟩
      · simp only [List.map_cons, List.zip_cons_cons]; rw [lookup_cons]; simp only [e, ↓reduceIte]; exact hv
      · simp only [paramRegions]; rw [lookup_cons]; simp only [e, ↓reduceIte]; rw [hr]; congr 2; omega

/-- The frame a call pushes, with its ghost: the callee's parameters, given `vs`. -/
def calleeFC (fn : Func) (vs : List Val) (sm : Summary) : FC :=
  { env := paramEnv fn, args := vs, T := sm.stores, R := sm.ret }

def calleeFrame (top : Nat) (fn : Func) (vs : List Val) : Frame :=
  { base := top, scopes := [(fn.params.map (·.1)).zip vs] }

theorem frameOK_callee {s : St} {ty : Nat → Ty} {fn : Func} {vs : List Val} {sm : Summary} {top : Nat}
    (hdist : distinctNames (fn.params.map (·.1)) = true) (hlen : vs.length = fn.params.length)
    (hv : ∀ i v, vs[i]? = some v → (∃ q, fn.params[i]? = some q ∧ valOK s ty q.2 v) ∧
      ∀ j, v = .obj j → ∃ l, objLev s j = some l ∧ l ≤ top ∧ (i ∈ sm.stores → l = top)) :
    FrameOK s ty (calleeFrame top fn vs) (calleeFC fn vs sm) top := by
  have hnd := distinctNames_nodup _ hdist
  have hkeys : ([(fn.params.map (·.1)).zip vs].map keys).flatten = fn.params.map (·.1) := by
    simp only [List.map_cons, List.map_nil, List.flatten_cons, List.flatten_nil, List.append_nil, keys]
    exact List.map_fst_zip (by simp; omega)
  refine ⟨by simp [calleeFrame, calleeFC, paramEnv], ?_, ?_, ?_, ?_, ?_⟩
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
      intro j hj; rw [← hj]; exact hvi
  · intro i v hv' j hj
    obtain ⟨_, hlev⟩ := hv i v hv'
    exact hlev j hj

theorem paramRegions_isSome (x : String) : ∀ (k : Nat) (ps : List (String × Ty)),
    ((paramRegions k ps).lookup x).isSome ↔ (ps.lookup x).isSome
  | _, [] => by simp [paramRegions, List.lookup]
  | k, (y, t) :: ps => by
    simp only [paramRegions]
    rw [lookup_cons, lookup_cons]
    by_cases e : x = y
    · simp [e]
    · simp only [e, ↓reduceIte]; exact paramRegions_isSome x (k + 1) ps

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

/-- What the certificate says of a function's body: checked from its parameters, with no store
and no return outside its summary. -/
theorem cert_body {p : Prog} {S : List (String × Summary)} {A : Ann} {fn : Func} {sm : Summary}
    (hc : certifyFn p S A fn = true) (hs : S.lookup fn.name = some sm) :
    ∃ envE bb, checkBody gasB (paramEnv fn) fn.body (bst0 p S A) = .ok (envE, bb) ∧
      (∀ i, i ∈ bb.stores → i ∈ sm.stores) ∧ RetLe bb.ret sm.ret := by
  unfold certifyFn at hc
  rw [hs] at hc
  simp only at hc
  cases hb : checkBody gasB (paramEnv fn) fn.body (bst0 p S A) with
  | error e => rw [hb] at hc; simp at hc
  | ok r =>
    rw [hb] at hc
    obtain ⟨envE, bb⟩ := r
    simp only [Bool.and_eq_true, beq_iff_eq] at hc
    refine ⟨envE, bb, rfl, ?_, ?_⟩
    · intro i hi; rw [← hc.2]; exact mem_union_right _ _ _ hi
    · intro s0 base args v ha h
      have := retClaim_joinRet ha sm.ret bb.ret (Or.inr h)
      rw [hc.1] at this; exact this

theorem array_eq_of_take {a b : Array Nat} {n : Nat} (ha : a.size = n) (hb : b.size = n)
    (h : a.toList.take n = b.toList.take n) : a = b := by
  apply Array.ext'
  have h1 : a.toList.length = n := by simp [ha]
  have h2 : b.toList.length = n := by simp [hb]
  rw [← List.take_length (l := a.toList), ← List.take_length (l := b.toList), h1, h2]
  exact h

theorem callF_run {g : Nat} {f : String} {vs : List Val} {s : St} {fn : Func}
    (hfl : ¬ s.frames.length > 40) (hfind : s.funcs.find? (·.name == f) = some fn) :
    callF (g + 1) f vs s =
      (tryCatch (do runBlock g fn.body; popFrame; pure Val.none)
        (fun (e : Stop) => match e with
          | Stop.ret v => (do popFrame; pure v : M Val)
          | e => throw e) : M Val)
        { s with frames := calleeFrame (s.stack.size - 1) fn vs :: s.frames } := by
  simp only [callF, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, hfl, ↓reduceIte, hfind]
  rfl

theorem tryCatch_run {α : Type} (m : M α) (h : Stop → M α) (s : St) :
    (tryCatch m h : M α) s = match m s with
      | .ok a s' => .ok a s'
      | .error e s' => h e s' := by
  show EStateM.tryCatch m h s = _
  unfold EStateM.tryCatch
  cases m s <;> rfl

theorem popFrame_run (s : St) : popFrame s = .ok () { s with frames := s.frames.drop 1 } := rfl

theorem callBody_run (g : Nat) (fn : Func) (s : St) :
    (do runBlock g fn.body; popFrame; pure Val.none : M Val) s =
      match runBlock g fn.body s with
      | .ok _ s2 => .ok Val.none { s2 with frames := s2.frames.drop 1 }
      | .error e s2 => .error e s2 := by
  show EStateM.bind (runBlock g fn.body) (fun _ => EStateM.bind popFrame (fun _ => pure Val.none)) s = _
  unfold EStateM.bind
  cases runBlock g fn.body s <;> rfl

/-- Two states with the same heap and the same stack have the same levels. -/
theorem sameLev_of {s s' : St} (hh : s'.heap = s.heap) (hs : s'.stack = s.stack) : SameLev s s' :=
  ⟨by rw [hh], fun j => by unfold objLev; rw [hh, hs]⟩

theorem call_step {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat} (hW : World p S A)
    (hB : SpecBlock p S A g) : SpecCall p S A (g + 1) := by
  intro s ty c cs fr frs f fn sm vs hrun hfind hsm hlen hargs
  obtain ⟨hi, hfr, hfu, han⟩ := hrun
  by_cases hfl : s.frames.length > 40
  · have : callF (g + 1) f vs s = .error .halt s := by
      simp [callF, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, hfl, throw, throwThe,
        MonadExceptOf.throw, EStateM.throw]
    rw [this]; exact ⟨by simp, by simp⟩
  · have hfind' : s.funcs.find? (·.name == f) = some fn := by rw [hfu]; exact hfind
    have hmem : fn ∈ p.funcs := List.mem_of_find?_eq_some hfind
    have hname : fn.name = f := by
      have := List.find?_some hfind; simpa using this
    rw [callF_run hfl hfind', tryCatch_run, callBody_run]
    have hfc : FrameOK s ty (calleeFrame (s.stack.size - 1) fn vs) (calleeFC fn vs sm) (s.stack.size - 1) :=
      frameOK_callee (hW.params fn hmem) hlen hargs
    have hsl1 : SameLev s ({ s with frames := calleeFrame (s.stack.size - 1) fn vs :: s.frames } : St) :=
      sameLev_of rfl rfl
    have hrun1 : Run p A ({ s with frames := calleeFrame (s.stack.size - 1) fn vs :: s.frames } : St) ty
        (calleeFC fn vs sm) (c :: cs) (calleeFrame (s.stack.size - 1) fn vs) s.frames := by
      refine ⟨⟨hi.1, hi.2.1, hi.2.2.1, hi.2.2.2.1, ⟨FrameOK_congr hsl1 hfc, ?_⟩⟩, rfl, hfu, han⟩
      have h := hi.2.2.2.2
      exact FramesOK_congr hsl1 _ _ _ h
    obtain ⟨envE, bb, hcb, hst, hret⟩ := cert_body (hW.cert fn hmem) (by rw [hname]; exact hsm)
    have hgas : gasB = 99999 + 1 := rfl
    rw [hgas] at hcb
    obtain ⟨after, hcs, _⟩ := checkBody_ok hcb
    have hres := hB _ ty (calleeFC fn vs sm) (c :: cs) (calleeFrame (s.stack.size - 1) fn vs) s.frames fn.body
      fn.params fn.ret 99999 (bst0 p S A) after bb hrun1 (by simp [calleeFrame]) (envOK_param fn) (hW.typedF fn hmem) hcs ⟨rfl, rfl, rfl⟩
      hst hret
    cases hrb : runBlock g fn.body ({ s with frames := calleeFrame (s.stack.size - 1) fn vs :: s.frames } : St) with
    | ok u s2 =>
      rw [hrb] at hres
      simp only
      obtain ⟨ty', fr', hx, hi2, hf2, hb2, _, _, hst2, hfu2, han2, hk2⟩ := hres
      have hst2' : s2.stack = s.stack := hst2
      obtain ⟨a2, h2, o2, z2, fs2⟩ := hi2
      rw [hf2] at fs2
      have hsl3 : SameLev s2 ({ s2 with frames := s2.frames.drop 1 } : St) := sameLev_of rfl rfl
      refine ⟨ty', hx, ⟨a2, h2, o2, z2, ?_⟩, by simp [hf2], hst2', hfu2, han2, hk2, fun _ _ => ?_, ?_⟩
      · have e3 : ({ s2 with frames := s2.frames.drop 1 } : St).frames = s.frames := by simp [hf2]
        rw [e3]
        have := FramesOK_congr hsl3 _ _ _ fs2.2
        rw [hb2] at this
        simpa [calleeFrame, hst2'] using this
      · intro j hj; cases hj
      · exact retClaim_noObj rfl _
    | error e s2 =>
      rw [hrb] at hres
      simp only
      obtain ⟨hne, hretp⟩ := hres
      cases e with
      | freed => exact absurd rfl hne
      | halt => exact ⟨by simp, by simp⟩
      | ret v =>
        obtain ⟨ty', fr'', hx, a2, h2, o2, f2, fs2, t2, p2, tk2, ar2, rc2, vt2, fu2, an2, ke2⟩ := hretp v rfl
        simp only [calleeFrame, calleeFC, paramEnv, Nat.add_zero] at t2 tk2 ar2 rc2 ke2 fs2
        have hsz0 := hi.2.2.2.1
        have hsz : s2.stack.size = s.stack.size := by omega
        have hst2 : s2.stack = s.stack := by
          apply array_eq_of_take hsz rfl
          have := tk2
          rw [show s.stack.size - 1 + 1 = s.stack.size by omega] at this
          exact this
        have hsl3 : SameLev s2 ({ s2 with frames := s2.frames.drop 1 } : St) := sameLev_of rfl rfl
        refine ⟨ty', hx, ⟨a2, h2, o2, by simp; omega, ?_⟩, by simp [f2], hst2, fu2, an2, ?_, vt2, ?_⟩
        · have e3 : ({ s2 with frames := s2.frames.drop 1 } : St).frames = s.frames := by simp [f2]
          rw [e3]
          have := FramesOK_congr hsl3 _ _ _ fs2
          simpa [hst2] using this
        · rw [show s.stack.size = s.stack.size - 1 + 1 by omega]; exact ke2
        · exact rc2

end Cufet
