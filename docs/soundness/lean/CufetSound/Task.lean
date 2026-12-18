import CufetSound.Loops
import CufetSound.Copy
/-
Lemma 4 for a task (B32 to B34), run where it is started. Its frame holds copies whole in its own
arena, so `here(0)` is true of each, and function values that are where they were, further out, which
it may not cast, keep or hand on if they may store into what they captured. What it gives back is
copied out before its arena goes, so nothing left leads into it.
-/
namespace Cufet

variable [Cert]

omit [Cert] in
theorem lookupIn_flatten : ∀ (scs : List (List (String × Val))) (x : String), lookupIn scs x = scs.flatten.lookup x
  | [], _ => by simp [lookupIn]
  | sc :: rest, x => by
    simp only [lookupIn, List.flatten_cons, List.lookup_append]
    cases sc.lookup x with
    | none => simpa using lookupIn_flatten rest x
    | some v => simp

omit [Cert] in
theorem keys_flatten (scs : List (List (String × Val))) : keys scs.flatten = (scs.map keys).flatten := by
  simp [keys, List.map_flatten]; rfl

omit [Cert] in
theorem givesBack_last {body : List Stmt} {t : Ty} (h : givesBack body t = true) :
    ∃ init sid e, body = init ++ [.define sid given t e] := by
  unfold givesBack at h
  split at h
  · rename_i sid y t' e hl
    simp only [Bool.and_eq_true, beq_iff_eq] at h
    obtain ⟨h1, h2⟩ := h
    subst h1; subst h2
    obtain ⟨init, hi⟩ := List.getLast?_eq_some_iff.mp hl
    exact ⟨init, sid, e, hi⟩
  · cases h

omit [Cert] in
theorem checkStmts_last : ∀ (init : List Stmt) (g : Nat) (env env' : Env) (st : Stmt) (b b' : BSt),
    checkStmts g env (init ++ [st]) b = .ok (env', b') →
      ∃ g1 e1 b0 b1, checkStmt g1 e1 st b0 = .ok (env', b1)
  | _, 0, _, _, _, _, _, h => (checkStmts_zero h).elim
  | [], g + 1, env, env', st, b, b', h => by
    obtain ⟨e1, b1, h1, h2⟩ := checkStmts_cons h
    cases g with
    | zero => exact (checkStmts_zero h2).elim
    | succ g => obtain ⟨e, e'⟩ := checkStmts_nil h2; subst e; exact ⟨_, _, _, _, h1⟩
  | _ :: init, g + 1, env, env', st, b, b', h => by
    obtain ⟨e1, b1, _, h2⟩ := checkStmts_cons h
    exact checkStmts_last init g e1 env' st b1 b' h2

omit [Cert] in
theorem envOK_task {env : Env} {Γ : Ctx} (hE : EnvOK env Γ) : EnvOK (taskEnv env) Γ := by
  obtain ⟨h1, h2, h3, _⟩ := hE
  refine ⟨h1, fun y => ?_, fun y hy => ?_, fun y sl h => ?_⟩
  · show ((env.slot.map fun p => (p.1, 0)).lookup y).isSome ↔ (env.types.lookup y).isSome
    rw [lookup_map_pair env.slot (fun _ _ => 0) y]; rw [← h2 y]; cases env.slot.lookup y <;> simp
  · show ((env.region.map fun p => (p.1, taskReg p.2)).lookup y).isSome
    rw [lookup_map_pair env.region (fun _ => taskReg) y]; simpa using h3 y hy
  · have h' : (env.slot.map fun p => (p.1, 0)).lookup y = some sl := h
    rw [lookup_map_pair env.slot (fun _ _ => 0) y] at h'
    obtain ⟨_, _, e⟩ := Option.map_eq_some_iff.mp h'
    subst e; exact Nat.zero_le _

omit [Cert] in
/-- What a captured function gives back, cast in a task: what it captured is the task's own copy, at its top. -/
theorem resOK_task {s s' : St} {base la : Nat} {args : List Val} {res : List Piece} {ret : Option RetSum} {vs vs' : List Val}
    (h : ResOK s base args res ret vs) (hv : ∀ (i : Nat) (w : Val), vs'[i]? = some w → ∀ j, j ∈ refs w → objLev s' j = some la) :
    ResOK s' la [] (res.map Piece.inTask) ret vs' := by
  have into : ∀ p, p ∈ res → p.inTask ∈ res.map Piece.inTask := fun p hp => List.mem_map.mpr ⟨p, hp, rfl⟩
  -- a part fixed as the function was made: the task's own copy of it, at the task's top
  have fixedE : ∀ p, p ∈ res → ∀ r, p.fixed = some r → ∃ q, q ∈ res.map Piece.inTask ∧ ∃ r', q.fixed = some r' ∧
      (r.weaken = r → r'.weaken = r') ∧ ∀ (i : Nat) (w : Val), vs'[i]? = some w → place s' la [] r' w := by
    intro p hp r hr
    cases p with
    | «at» k =>
      simp only [Piece.fixed, Option.some.injEq] at hr; subst hr
      exact ⟨.at 0, into _ hp, .E 0, rfl, fun h => by simp [Reg.weaken] at h, fun i w hw j hj => hv i w hw j hj⟩
    | par k =>
      simp only [Piece.fixed, Option.some.injEq] at hr; subst hr
      exact ⟨.at 0, into _ hp, .E 0, rfl, fun h => by simp [Reg.weaken] at h, fun i w hw j hj => hv i w hw j hj⟩
    | within k =>
      exact ⟨.within 0, into _ hp, .M 0, rfl, fun _ => rfl, fun i w hw j hj => ⟨la, hv i w hw j hj, by omega⟩⟩
    | pars ps =>
      exact ⟨.within 0, into _ hp, .M 0, rfl, fun _ => rfl, fun i w hw j hj => ⟨la, hv i w hw j hj, by omega⟩⟩
    | here | below | arg | under | any | shares => simp [Piece.fixed] at hr
  rcases h with h | h
  · exact Or.inl (into _ h)
  match ret, h with
  | none, _ => exact Or.inr trivial
  | some .fresh, h => exact Or.inr (into _ h)
  | some .m0, h => exact Or.inr (into _ h)
  | some (.reg (.E _)), h => exact Or.inr (into _ h)
  | some (.reg (.M _)), h => exact Or.inr (into _ h)
  | some (.reg (.F _ _ _ _ _)), h => exact Or.inr (into _ h)
  | some (.reg (.A 0)), h => exact Or.inr (into _ h)
  | some (.reg (.A (i + 1))), h =>
    obtain ⟨p, hp, r, hr, _⟩ := h
    obtain ⟨q, hq, r', hr', _, hpl⟩ := fixedE p hp r hr
    exact Or.inr ⟨q, hq, r', hr', fun w hw => hpl i w hw⟩
  | some (.reg (.B ps)), h =>
    refine Or.inr ⟨fun h0 => into _ (h.1 h0), fun i hi => ?_⟩
    obtain ⟨p, hp, r, hr, hwk, _⟩ := h.2 i hi
    obtain ⟨q, hq, r', hr', hwk', hpl⟩ := fixedE p hp r hr
    exact ⟨q, hq, r', hr', hwk' hwk, fun w hw => hpl i w hw⟩

/-- The region a task has for a name is true of its copy of it, at the task's top, level `la`. -/
theorem taskReg_claim {s s' : St} {ty' : Nat → Ty} {base la : Nat} {args : List Val} {t : Ty} {v v' : Val} {r : Reg}
    (hc : claim s base args (some r) v) (hn : NameCp s' ty' la t v v')
    (hb : ∀ j, j ∈ refs v → ∃ l, objLev s' j = some l ∧ l ≤ la) : claim s' la [] (some (taskReg r)) v' := by
  have flat : (∀ a sp ps b res, r ≠ .F a sp ps b res) → claim s' la [] (some (.E 0)) v' := by
    intro hne
    have hp : plainV v := by
      cases r with
      | F a sp ps b res => exact absurd rfl (hne a sp ps b res)
      | E _ => exact hc.2
      | M _ => exact hc.2
      | A _ => exact hc.2
      | B _ => exact hc.2
    rcases hn with ⟨_, h2, _, h4, _⟩ | ⟨h, _⟩
    · exact ⟨fun j hj => h4 j hj, h2⟩
    · exact absurd hp h
  cases r with
  | E _ => exact flat (fun _ _ _ _ _ h => by cases h)
  | M _ => exact flat (fun _ _ _ _ _ h => by cases h)
  | A _ => exact flat (fun _ _ _ _ _ h => by cases h)
  | B _ => exact flat (fun _ _ _ _ _ h => by cases h)
  | F a sp ps b res =>
    have hlev : ∀ j, j ∈ refs v' → ∃ l, objLev s' j = some l ∧ l ≤ la := by
      rcases hn with ⟨_, _, _, h4, _⟩ | ⟨_, _, h3, _⟩
      · exact fun j hj => ⟨la, h4 j hj, Nat.le_refl _⟩
      · exact fun j hj => ⟨la, h3 j hj, Nat.le_refl _⟩
    refine ⟨?_, ?_⟩
    · show place s' la [] (if b = .B [] then .B [] else .M b.ub) v'
      by_cases e : b = .B []
      · simp only [e, ↓reduceIte]
        have h0 : refs v = [] := place_nil (base := base) (args := args) (by have h : place s base args b v := hc.1; rw [e] at h; exact h)
        refine place_noObj ?_ _
        rcases hn with ⟨_, _, _, _, h5⟩ | ⟨_, _, _, h4, _⟩
        · exact h5 h0
        · exact h4 h0
      · simp only [e, ↓reduceIte]
        intro j hj; obtain ⟨l, hl, hle⟩ := hlev j hj; exact ⟨l, hl, by omega⟩
    · rcases hn with ⟨_, h2, _⟩ | ⟨hnp, hcl, hat, _, hsame⟩
      · exact Or.inl h2
      · -- the task's own copy: the same function, capturing copies
        rcases hc.2 with h | ⟨caps, body, env, vs, sm, e, hT, halt⟩
        · exact absurd h hnp
        · subst e
          obtain ⟨caps', body', env', vs', e', _⟩ := cloV_iff.mp hcl
          subst e'
          obtain ⟨hc1, hb1, hsv⟩ := hsame
          subst hc1; subst hb1
          refine Or.inr ⟨caps, body, env', vs', sm, rfl, hT, ?_⟩
          by_cases hs : sp = [] ∧ ps = []
          · -- one that shares nothing: what it gives back, it makes or is given
            rcases halt with h | ⟨_, ⟨i, hi, _⟩, _⟩ | ⟨h0, h1, h2⟩
            · rw [hs.1] at h; cases h
            · rw [hs.2] at hi; cases hi
            · refine Or.inr (Or.inr ⟨h0, ?_, resOK_task h2 (fun i w hw j hj => hat j (List.mem_append_right _ (refs_mkCaps vs' i w hw j hj)))⟩)
              exact (same_sto (fun w ⟨q, hq, _⟩ => by rw [hs.1] at hq; cases hq) (fun w ⟨i, hi, _⟩ => by rw [hs.2] at hi; cases hi)
                _ _ hsv).2 sm 0 h1
          · exact Or.inl (by simp only [hs, ↓reduceIte]; simp)

/-- The frame a task runs in: each name it sees a copy of its own, made at its top. -/
theorem frameOK_task {s s' : St} {ty ty' : Nat → Ty} {fr : Frame} {c : FC} {top la : Nat} {Γ : Ctx}
    {sc : List (String × Val)} (hf : FrameOK s ty fr c top) (hE : EnvOK c.env Γ) (hla : top ≤ la) (hg : Grown s s')
    (hk : keys sc = keys fr.scopes.flatten)
    (hsc : ∀ x v', sc.lookup x = some v' → ∃ t v, c.env.types.lookup x = some t ∧ fr.scopes.flatten.lookup x = some v ∧
      NameCp s' ty' la t v v') (T D K : List Nat) (R : Option RetSum) (O : Bool) :
    FrameOK s' ty' { base := la, scopes := [sc] } { env := taskEnv c.env, args := [], T := T, R := R, O := O, D := D, K := K } la := by
  have hkeys : ([sc].map keys).flatten = (fr.scopes.map keys).flatten := by
    simp only [List.map_cons, List.map_nil, List.flatten_cons, List.flatten_nil, List.append_nil]
    rw [hk, keys_flatten]
  have hET := envOK_task hE
  refine ⟨rfl, by rw [hkeys]; exact hf.2.1, fun x => by rw [hkeys]; exact hf.2.2.1 x, fun x => hET.2.1 x, ?_, ?_, ?_⟩
  · intro x t v' ht hl
    have hl' : sc.lookup x = some v' := by
      have h : lookupIn [sc] x = some v' := hl
      rw [lookupIn_flatten] at h; simpa using h
    obtain ⟨t', v, ht', hv, hn⟩ := hsc x v' hl'
    have ht2 : c.env.types.lookup x = some t := ht
    rw [ht2] at ht'; cases ht'
    obtain ⟨v2, hv2, hval, hb, hcl⟩ := name_facts hf ht2
    rw [lookupIn_flatten, hv] at hv2; cases hv2
    have hb' : ∀ j, j ∈ refs v → ∃ l, objLev s' j = some l ∧ l ≤ la := by
      intro j hj; obtain ⟨l, hl2, hle⟩ := hb j hj
      exact ⟨l, by rw [hg.lev (objLev_lt hl2)]; exact hl2, by omega⟩
    refine ⟨?_, ⟨0, ?_, Nat.le_refl _, ?_⟩, ?_⟩
    · rcases hn with ⟨_, _, h3, _⟩ | ⟨hnp, hcl, _⟩
      · exact h3
      · cases t with
        | F => exact Or.inr hcl
        | _ => exact absurd hval.1 hnp
    · obtain ⟨sl, hsl⟩ := Option.isSome_iff_exists.mp ((hE.2.1 x).mpr (by rw [ht2]; rfl))
      show (c.env.slot.map fun p => (p.1, 0)).lookup x = some 0
      rw [lookup_map_pair c.env.slot (fun _ _ => 0) x, hsl]; rfl
    · rcases hn with ⟨_, _, _, h4, _⟩ | ⟨_, _, h3, _⟩
      · exact fun j hj => ⟨la, h4 j hj, Nat.le_refl _⟩
      · exact fun j hj => ⟨la, h3 j hj, Nat.le_refl _⟩
    · obtain ⟨r, hr⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [ht2]; rfl))
      show claim s' la [] ((c.env.region.map fun p => (p.1, taskReg p.2)).lookup x) v'
      rw [lookup_map_pair c.env.region (fun _ => taskReg) x, hr]
      rw [hr] at hcl
      exact taskReg_claim hcl hn hb'
  · intro i v hv; simp at hv
  · intro i v hv; simp at hv

variable {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}

/-- A new name given a value, at the end of a statement that left every name there was as it was. -/
theorem define_post {s s1 : St} {ty ty1 : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    {x : String} {t : Ty} {v : Val} {r : Option Reg} {Rt : Option Ty} {b' : BSt} (hne : fr.scopes ≠ [])
    (hx1 : Extends s ty ty1) (hi1 : Inv s1 ty1 (c :: cs)) (hfr1 : s1.frames = fr :: frs) (hs1 : s1.stack = s.stack)
    (hfu1 : s1.funcs = s.funcs) (hfx1 : s1.fix = s.fix) (hk1 : Keeps s s1 s.stack.size)
    (hx' : c.env.types.lookup x = none) (hval : valOK s1 ty1 t v)
    (hb : ∀ j, j ∈ refs v → ∃ l, objLev s1 j = some l ∧ l ≤ s1.stack.size - 1) (hcl : claim s1 fr.base c.args r v) :
    SRes s ty c cs fr frs Rt false b' (defEnv c.env x t r) (defineName x v s1) := by
  obtain ⟨sc, rest, hsc⟩ := scopes_cons hne
  rw [defineName_run hfr1 hsc]
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hi1 hfr1
  have hnew := FrameOK_define hf hsc hx' hval hb hcl
  have hsl : SameLev s1 { s1 with frames := { fr with scopes := ((x, v) :: sc) :: rest } :: frs } := sameLev_of rfl rfl
  exact ⟨ty1, { fr with scopes := ((x, v) :: sc) :: rest }, hx1,
    ⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, FrameOK_congr hsl hnew, FramesOK_congr hsl _ _ _ hfs⟩,
    rfl, rfl, by simp [hsc], by simp [hsc], hs1, hfu1, hfx1, hk1⟩

set_option maxHeartbeats 400000 in
/-- B32 to B34: a task, run where it is started, to its end. -/
theorem body_task (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {body : List Stmt} {x : String} {t : Ty} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hne : fr.scopes ≠ []) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.task sid body x t) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.task sid body x t) b = .ok (env', b')) (hgb : GoodB p S A b)
    (hrz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.task sid body x t) s) := by
  obtain ⟨hx, htF, htSF, hgives, htb, _⟩ := typedStmt_task ht
  obtain ⟨hct, henv⟩ := checkStmt_task hc
  subst henv
  obtain ⟨cg1, env1, b1, hcs, _⟩ := checkTask_ok hct
  have hx' : c.env.types.lookup x = none := by rw [← hE.1 x]; exact hx
  -- the task's arena, on top
  obtain ⟨hf, hfs⟩ := frameOK_of_inv hrun.1 hrun.2.1
  have hz := hrun.1.2.2.2.1
  have hslp : SameLev s (pushed s) := SameLev_pushed hrun.1.2.1
  have hsz : (pushed s).stack.size = s.stack.size + 1 := by simp [pushed]
  have htop : (pushed s).stack.size - 1 = s.stack.size - 1 + 1 := by rw [hsz]; omega
  have hrunp : Run p A (pushed s) ty { c with env := { c.env with d := c.env.d + 1 } } cs fr frs := by
    refine ⟨⟨ArenaOK_pushed hrun.1.1, HeapOK_pushed hrun.1.2.1, hrun.1.2.2.1, by simp [pushed], ?_⟩,
      hrun.2.1, hrun.2.2.1, hrun.2.2.2⟩
    show FramesOK (pushed s) ty s.frames _ _
    rw [hrun.2.1, htop]
    exact ⟨FrameOK_congr hslp (FrameOK_deeper hf), FramesOK_congr hslp _ _ _ hfs⟩
  have hnin : s.arenas.size ∉ s.stack.toList := fun hm => Nat.lt_irrefl _ (hrun.1.1.1 _ hm)
  have hstl : (pushed s).stack.toList = s.stack.toList ++ [s.arenas.size] := by simp [pushed]
  have hla : idxIn (pushed s).stack.toList s.arenas.size = some s.stack.size := by
    rw [hstl, idxIn_append_self _ _ hnin]; simp
  have hhere : arenaHere (pushed s) = .ok s.arenas.size (pushed s) := by
    have e : (pushed s).stack[(pushed s).stack.size - 1]? = some s.arenas.size := by
      simp [pushed]
    have ho : (pushed s).override = none := hrun.1.2.2.1
    simp [arenaHere, ho, e, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
  show SRes s ty c cs fr frs Rt false b' _ ((frame >>= fun f => pushArena >>= fun _ => arenaHere >>= fun a =>
    get >>= fun s0 => copyNames (deepFuel s0) a f.scopes.flatten >>= fun sc => pushFrame sc >>= fun _ =>
    tryCatch (runBlock g body) (fun
      | .freed => throw .freed
      | .raised _ => popFrame >>= fun _ => popFreed >>= fun _ => throw (.raised none)
      | _ => throw .halt) >>= fun _ => lookup given >>= fun v => popFrame >>= fun _ => arenaBelow >>= fun below =>
    get >>= fun s1 => copyV (deepFuel s1) below [] v >>= fun v' => popFreed >>= fun _ => defineName x v') s)
  rw [bind_ok_run (frame_run hrun.2.1), bind_ok_run (pushArena_run s), bind_ok_run hhere,
    bind_ok_run (rfl : (get : M St) (pushed s) = .ok (pushed s) (pushed s))]
  -- what it sees, copied
  obtain ⟨hfp, hfsp⟩ := frameOK_of_inv hrunp.1 hrunp.2.1
  have hcp := copyNames_ok (g := deepFuel (pushed s)) (types := fun y => c.env.types.lookup y) fr.scopes.flatten (pushed s) ty
    hrunp.1.1 hrunp.1.2.1 hla hsz.symm (fun q hq => by
      obtain ⟨sc0, hsc0, hqs⟩ := List.mem_flatten.mp hq
      have hl := lookupIn_of_mem fr.scopes hf.2.1 sc0 hsc0 (show (q.1, q.2) ∈ sc0 from hqs)
      have hmem : q.1 ∈ (fr.scopes.map keys).flatten :=
        List.mem_flatten.mpr ⟨keys sc0, List.mem_map.mpr ⟨sc0, hsc0, rfl⟩, List.mem_map.mpr ⟨q, hqs, rfl⟩⟩
      obtain ⟨t', ht'⟩ := Option.isSome_iff_exists.mp ((hf.2.2.1 q.1).mpr hmem)
      obtain ⟨v2, hv2, hval, hb, _⟩ := name_facts hfp (show _ = some t' from ht')
      rw [hl] at hv2; cases hv2
      exact ⟨t', ht', hval, live_of_bound hb⟩)
  apply res_bind
  rotate_left
  · intro e1 s1 h1; rw [h1] at hcp
    have : e1 = .halt := hcp
    subst this; exact errS_halt
  intro sc s1 h1
  rw [h1] at hcp
  obtain ⟨ty1, g1, x1, hh1, hk1, hsc⟩ := hcp
  have hi1 := inv_grown hrunp.1 g1 x1 hh1
  have hst1 := g1.stack
  have hfr1 : s1.frames = fr :: frs := by obtain ⟨_, e, _⟩ := g1; subst e; exact hrunp.2.1
  have hfu1 : s1.funcs = p.funcs := by obtain ⟨_, e, _⟩ := g1; subst e; exact hrunp.2.2.1
  have hfx1 : s1.fix = (A, Cert.home) := by obtain ⟨_, e, _⟩ := g1; subst e; exact hrunp.2.2.2
  -- the frame it runs in
  have hbase : s1.stack.size - 1 = s.stack.size := by rw [hst1, hsz]; omega
  have hpush : pushFrame sc s1 = .ok () { s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } := by
    show EStateM.Result.ok () { s1 with frames := { base := s1.stack.size - 1, scopes := [sc] } :: s1.frames } = _
    rw [hbase, hfr1]
  rw [bind_ok_run hpush]
  have hft : FrameOK s1 ty1 { base := s.stack.size, scopes := [sc] }
      { env := taskEnv c.env, args := [], T := b1.stores, R := b1.ret, O := b1.setone, D := b1.deep, K := b1.casts } s.stack.size :=
    frameOK_task (FrameOK_congr hslp hf) hE (by omega) g1 hk1 hsc b1.stores b1.deep b1.casts b1.ret b1.setone
  have hsl2 : SameLev s1 { s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } := sameLev_of rfl rfl
  have hwait := (frameOK_of_inv hi1 hfr1)
  have hrunt : Run p A { s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } ty1
      { env := taskEnv c.env, args := [], T := b1.stores, R := b1.ret, O := b1.setone, D := b1.deep, K := b1.casts }
      ({ c with env := { c.env with d := c.env.d + 1 } } :: cs) { base := s.stack.size, scopes := [sc] } (fr :: frs) := by
    refine ⟨⟨hi1.1, hi1.2.1, hi1.2.2.1, hi1.2.2.2.1, ?_⟩, rfl, hfu1, hfx1⟩
    show FramesOK _ ty1 _ _ (s1.stack.size - 1)
    rw [hbase]
    refine ⟨FrameOK_congr hsl2 hft, ?_⟩
    have h := hi1.2.2.2.2
    rw [hfr1, hbase] at h
    exact FramesOK_congr hsl2 _ _ _ h
  have hres := hB _ ty1 _ _ _ _ body Γ none false false cg1 (taskBSt b) env1 b1 hrunt (by simp) (envOK_task hE) htb hcs
    ⟨hgb.1, hgb.2.1, hgb.2.2.1, hgb.2.2.2⟩ ⟨fun _ h => h, fun _ h => h, fun _ h => h⟩ (RetLe.refl _) (fun h => by cases h) rfl
    (fun h => h) (fun h => by cases h) (fun h => by cases h) (fun h => by cases h)
  -- its body, to its end: nothing else leaves one
  cases hrb : runBlock g body { s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } with
  | error e1 s3 =>
    rw [hrb] at hres
    cases e1 with
    | raised o =>
      -- it raises: its frame and its arena go, and the names where it was started are as they were
      obtain ⟨R, _, _, fr', E, hf', ⟨ty3, fr2, x3, hi3, hf3, hb3, _, _, hst3, hfu3, hfx3, hk3⟩, _, _⟩ := hres.2.2.2.2 o rfl
      have h2 : (tryCatch (runBlock g body) (fun
          | .freed => throw .freed
          | .raised _ => popFrame >>= fun _ => popFreed >>= fun _ => throw (.raised none)
          | _ => throw .halt) : M Unit) { s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } =
          .error (.raised none) (popped { s3 with frames := fr :: frs }) := by
        rw [tryCatch_run, hrb]
        show (popFrame >>= fun _ => popFreed >>= fun _ => throw (.raised none) : M Unit) s3 = _
        rw [bind_ok_run (popFrame_run s3), bind_ok_run (popFreed_run _), hf']; rfl
      rw [bind_err_run h2]
      have hst3' : s3.stack = (pushed s).stack := (show s3.stack = s1.stack from hst3).trans hst1
      have hsz3 : s3.stack.size = s.stack.size + 1 := by rw [hst3', hsz]
      have hi4 : Inv { s3 with frames := fr :: frs } ty3 ({ c with env := { c.env with d := c.env.d + 1 } } :: cs) := by
        obtain ⟨a3, h3, o3, z3, fs3⟩ := hi3
        rw [hf3] at fs3
        have h := FramesOK_congr (s := cut s3 fr' (fr :: frs) 1) (s' := { s3 with frames := fr :: frs }) (sameLev_of rfl rfl) _ _ _ fs3.2
        rw [hb3] at h
        refine ⟨a3, h3, o3, z3, ?_⟩
        show FramesOK _ ty3 (fr :: frs) _ (s3.stack.size - 1)
        rw [hsz3]; exact h
      have hpost : PostS (pushed s) ty { c with env := { c.env with d := c.env.d + 1 } } cs fr frs
          { c.env with d := c.env.d + 1 } { s3 with frames := fr :: frs } := by
        refine ⟨ty3, fr, Extends_trans x1 x3 g1.size, hi4, rfl, rfl, rfl, rfl, hst3',
          (show s3.funcs = s1.funcs from hfu3).trans (hfu1.trans hrun.2.2.1.symm),
          (show s3.fix = s1.fix from hfx3).trans (hfx1.trans hrun.2.2.2.symm), ?_⟩
        have k1 := g1.keeps (pushed s).stack.size
        have k2 : Keeps { s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } s3 (pushed s).stack.size := by
          have e : ({ s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } : St).stack.size = (pushed s).stack.size := by
            show s1.stack.size = _; rw [hst1]
          rw [← e]; exact hk3
        exact Keeps_trans (Keeps_trans (Keeps_trans k1 (Keeps_of_sameLev hsl2 _)) k2) (Keeps_of_sameLev (sameLev_of rfl rfl) _)
      obtain ⟨ty6, fr6, x6, i6, f6, _, _, _, st6, fu6, fx6, k6⟩ :=
        postS_unrabbit hrun (inner := { c.env with d := c.env.d + 1 }) (fun y sl h => hE.2.2.2 y sl h) hpost
      have i6' : Inv (popped { s3 with frames := fr :: frs }) ty6 (c :: cs) := i6
      exact errS_raised hrun.2.1 hrz ⟨ty6, x6, i6', hrun.2.1.symm, st6, fu6, fx6, k6⟩
    | freed => exact absurd rfl hres.1
    | _ =>
      rw [bind_err_run (e := .halt) (s1 := s3) (by rw [tryCatch_run, hrb]; rfl)]
      exact errS_halt
  | ok u s3 =>
  rw [hrb] at hres
  rw [bind_ok_run (s1 := s3) (a := ()) (by rw [tryCatch_run, hrb])]
  obtain ⟨ty3, fr3, x3, hi3, hf3, hb3, _, _, hst3, hfu3, hfx3, hk3⟩ := hres
  -- what it gives back
  obtain ⟨init, sid', e0, hbody⟩ := givesBack_last hgives
  rw [hbody] at hcs
  obtain ⟨g2, e2, b2, _, hdef⟩ := checkStmts_last init cg1 _ _ _ _ _ hcs
  have hgt : env1.types.lookup given = some t := by
    cases g2 with
    | zero => exact (checkStmt_zero hdef).elim
    | succ g2 =>
      obtain ⟨r0, _, henv⟩ := checkStmt_define hdef
      subst henv
      cases r0 <;> simp [defEnv, lookup_put]
  obtain ⟨hf3o, _⟩ := frameOK_of_inv hi3 hf3
  obtain ⟨v, hv, hval, hvb, _⟩ := name_facts hf3o hgt
  rw [bind_ok_run (lookup_run hf3 hv), bind_ok_run (popFrame_run s3)]
  have hst3' : s3.stack = (pushed s).stack := by rw [hst3]; exact hst1
  have hsz3 : s3.stack.size = s.stack.size + 1 := by rw [hst3', hsz]
  -- its frame gone
  have hi4 : Inv { s3 with frames := s3.frames.drop 1 } ty3 ({ c with env := { c.env with d := c.env.d + 1 } } :: cs) := by
    obtain ⟨a3, h3, o3, z3, fs3⟩ := hi3
    rw [hf3] at fs3
    have hsl3 : SameLev s3 { s3 with frames := s3.frames.drop 1 } := sameLev_of rfl rfl
    refine ⟨a3, h3, o3, z3, ?_⟩
    have e3 : ({ s3 with frames := s3.frames.drop 1 } : St).frames = fr :: frs := by simp [hf3]
    rw [e3]
    have h := FramesOK_congr hsl3 _ _ _ fs3.2
    rw [hb3] at h
    show FramesOK _ ty3 (fr :: frs) _ (s3.stack.size - 1)
    rw [hsz3]
    exact h
  -- the arena below is the one on top where the task was started
  obtain ⟨L, t0, hsL, htL, hLl⟩ := stack_split hrun.1.1 hz
  have hst4l : s3.stack.toList = L ++ [t0] ++ [s.arenas.size] := by rw [hst3', hstl, hsL]
  have hbelow : arenaBelow { s3 with frames := s3.frames.drop 1 } = .ok t0 { s3 with frames := s3.frames.drop 1 } := by
    have e : s3.stack[s3.stack.size - 2]? = some t0 := by
      rw [← getElem?_toList_eq, hst4l, hsz3]
      rw [List.append_assoc, List.getElem?_append_right (by omega)]
      have : s.stack.size + 1 - 2 - L.length = 0 := by omega
      rw [this]; rfl
    simp [arenaBelow, e, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
  rw [bind_ok_run hbelow,
    bind_ok_run (rfl : (get : M St) { s3 with frames := s3.frames.drop 1 } = .ok { s3 with frames := s3.frames.drop 1 } { s3 with frames := s3.frames.drop 1 })]
  have hlb : idxIn s3.stack.toList t0 = some (s.stack.size - 1) := by
    have hnd := hi4.1.2.1
    have hnd' : s3.stack.toList.Nodup := hnd
    rw [idxIn_iff _ _ _ hnd', hst4l, List.append_assoc, List.getElem?_append_right (by omega), hLl, Nat.sub_self]
    rfl
  obtain ⟨hvp, hvr⟩ := valOK_out htF hval
  have hlt : leadTy t ≠ .SF := by cases t <;> simp [leadTy] at htSF ⊢
  have hsl4 : SameLev s3 { s3 with frames := s3.frames.drop 1 } := sameLev_of rfl rfl
  have hcv := copyV_ok (a := t0) (la := s.stack.size - 1) (deepFuel { s3 with frames := s3.frames.drop 1 }) []
    { s3 with frames := s3.frames.drop 1 } ty3 v (leadTy t) hi4.1 hi4.2.1 hlb hvp hvr
    (fun j hj => by obtain ⟨l, hl, _⟩ := hvb j hj; exact ⟨l, by rw [hsl4.2]; exact hl⟩)
  apply res_bind
  rotate_left
  · intro e1 s5 h5; rw [h5] at hcv
    have : e1 = .halt := hcv
    subst this; exact errS_halt
  intro v' s5 h5
  rw [h5] at hcv
  obtain ⟨ty5, g5, x5, hh5, hp5, hr5, _⟩ := hcv
  have hi5 := inv_grown hi4 g5 x5 hh5
  have hst5 : s5.stack = (pushed s).stack := g5.stack.trans hst3'
  have hfr5 : s5.frames = fr :: frs := by obtain ⟨_, e, _⟩ := g5; subst e; simp [hf3]
  have hfu5 : s5.funcs = (pushed s).funcs := by
    obtain ⟨_, e, _⟩ := g5; subst e
    show s3.funcs = _
    rw [hfu3]; exact hfu1.trans hrun.2.2.1.symm
  have hfx5 : s5.fix = (pushed s).fix := by
    obtain ⟨_, e, _⟩ := g5; subst e
    show s3.fix = _
    rw [hfx3]; exact hfx1.trans hrun.2.2.2.symm
  -- from where the task's arena was opened to where it goes
  have hpostx : Extends (pushed s) ty ty5 := Extends_trans (Extends_trans x1 x3 g1.size) x5 (Nat.le_trans g1.size hk3.1)
  have hpost : PostS (pushed s) ty { c with env := { c.env with d := c.env.d + 1 } } cs fr frs
      { c.env with d := c.env.d + 1 } s5 := by
    refine ⟨ty5, fr, hpostx, hi5, hfr5, rfl, rfl, rfl, hst5, hfu5, hfx5, ?_⟩
    · have k1 := g1.keeps (pushed s).stack.size
      have k2 : Keeps { s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } s3 (pushed s).stack.size := by
        have : ({ s1 with frames := { base := s.stack.size, scopes := [sc] } :: fr :: frs } : St).stack.size = (pushed s).stack.size := by
          show s1.stack.size = _; rw [hst1]
        rw [← this]; exact hk3
      exact Keeps_trans (Keeps_trans (Keeps_trans k1 (Keeps_of_sameLev hsl2 _)) k2)
        (Keeps_trans (Keeps_of_sameLev hsl4 _) (g5.keeps _))
  obtain ⟨_, _, _, _, _, _, _, _, hst6, hfu6, hfx6, hk6⟩ :=
    postS_unrabbit hrun (inner := { c.env with d := c.env.d + 1 }) (fun y sl h => hE.2.2.2 y sl h) hpost
  rw [bind_ok_run (popFreed_run s5)]
  -- the copy is where it was made, the task's arena above it gone
  have hs5 : s5.stack.toList = s.stack.toList ++ [s.arenas.size] := by rw [hst5, hstl]
  have hL : s.stack.toList.length = s.stack.size := Array.length_toList
  have hK5 := Keeps_popped hs5 hnin
  rw [hL] at hK5
  have hi6 : Inv (popped s5) ty5 (c :: cs) := by
    obtain ⟨hfo5, hfs5⟩ := frameOK_of_inv hi5 hfr5
    have hd0 := hf.1
    refine ⟨ArenaOK_popped hi5.1 hs5, HeapOK_popped hs5 hnin hh5, hi5.2.2.1, by rw [hst6]; exact hz, ?_⟩
    show FramesOK (popped s5) ty5 s5.frames _ _
    rw [hfr5, hst6, ← hd0]
    have hsh := FrameOK_shallower hfo5 (d' := c.env.d) (fun y sl h => hE.2.2.2 y sl h)
    have he : ({ { c with env := { c.env with d := c.env.d + 1 } } with
        env := { ({ c with env := { c.env with d := c.env.d + 1 } } : FC).env with d := c.env.d } } : FC) = c := by
      cases c; rfl
    rw [he] at hsh
    exact ⟨FrameOK_keeps hK5 (Extends_refl _ _) hsh (by omega),
      FramesOK_keeps hK5 (Extends_refl _ _) _ _ _ (by omega) hfs5⟩
  have hlev : ∀ j, j ∈ refs v' → objLev (popped s5) j = some (s.stack.size - 1) := fun j hj =>
    hK5.2 j _ (hr5 j hj).2.2 (by omega)
  have hfr6 : (popped s5).frames = fr :: frs := hfr5
  have hsz6 : (pushed s).heap.size = s.heap.size := rfl
  have hx7 : Extends (pushed s) ty ty5 := hpostx
  have hx6 : Extends s ty ty5 := fun j hj => hx7 j (hsz6 ▸ hj)
  have hfits : valOK (popped s5) ty5 t v' := by
    refine valOK_plain htF hp5 (fun j hj => ⟨?_, (hr5 j hj).2.1⟩)
    obtain ⟨l, h⟩ : ∃ l, objLev (popped s5) j = some l := ⟨_, hlev j hj⟩
    exact objLev_lt h
  refine define_post (s1 := popped s5) hne hx6 hi6 hfr6 hst6 hfu6 hfx6 hk6 hx'
    hfits ?_ ⟨?_, hp5⟩
  · intro j hj; exact ⟨_, hlev j hj, by rw [hst6]; exact Nat.le_refl _⟩
  · intro j hj; rw [hlev j hj, ← hf.1]

end Cufet
