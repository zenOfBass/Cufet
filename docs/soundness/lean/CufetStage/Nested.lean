import CufetStage.Task
import CufetStage.Text
/-
Lemma 4 for the statements that hold statements, and for the ways out of them: `If`, a rabbit, a
loop, a Try, a `Stop`, a `Skip` and a call that may fail. Then one statement of any kind.
-/
namespace Cufet

variable [Cert]

variable {p : Prog} {S : List (String × Summary)} {A : Ann} {g : Nat}

omit [Cert] in
theorem unbind {α β : Type} {m : M α} {f : α → M β} {s s2 : St} {r : β} (h : (m >>= f) s = .ok r s2) :
    ∃ a s1, f a s1 = .ok r s2 := by
  cases hm : m s with
  | ok a s1 => rw [bind_ok_run hm] at h; exact ⟨a, s1, h⟩
  | error e s1 => rw [bind_err_run hm] at h; cases h

theorem body_ite (hW : World p S A) (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {yes no : List Stmt} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.ite sid yes no) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.ite sid yes no) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.ite sid yes no) s) := by
  obtain ⟨hty, htn⟩ := typedStmt_ite ht
  obtain ⟨l, r, b1, hl, hr, henv⟩ := checkStmt_ite hc
  subst henv
  have hNE : NoEmptyB b.summaries := by rw [hk.gb.2.1]; exact hW.noEmpty
  have g1 := (g_checks cg).1 c.env yes b l b1 hl
  have g2 := (g_checks cg).1 c.env no b1 r b' hr
  have hgb1 : GoodB p S A b1 := hk.gb.grow g1
  obtain ⟨hEl, hsl', hnl⟩ := (env_checks p.funcs Rt lp tr cg).1 c.env Γ yes b l b1 hE hNE hk.gb.1 hty hl
  obtain ⟨hEr, hsr', hnr⟩ := (env_checks p.funcs Rt lp tr cg).1 c.env Γ no b1 r b' hE
    (by rw [g1.2.1]; exact hNE) hgb1.1 htn hr
  have saml := same_names hE hEl hsl' hnl
  have samr := same_names hE hEr hsr' hnr
  have hrunc := run_choose hrun
  have t2 := (t_checks cg).1 c.env no b1 r b' hr
  show SRes s ty c cs fr frs Rt false b' _ ((choose >>= fun bit => pushScope >>= fun _ =>
    runBlock g (if bit then yes else no) >>= fun _ => popScope) s)
  rw [bind_ok_run (choose_run s)]
  cases hbit : (s.choices[s.pos]?.getD false) with
  | true =>
    have h := scoped_block hB hrunc hE hty hl ⟨hk.gb, (hk.T.back g2), g2.2.2.2.2.1.trans hk.R,
      hk.O, hk.m, fun h => hk.set (g2.2.2.2.2.2.1.2 h), hk.lp, hk.tr, hk.rc⟩
    show SRes s ty c cs fr frs Rt false b' _
      ((pushScope >>= fun _ => runBlock g yes >>= fun _ => popScope) { s with asked := s.asked + 1, pos := s.pos + 1 })
    exact res_mono (fun _ s' hp => postS_env (fun s1 ty1 fr1 top hf =>
      FrameOK_join hE hf saml l r (fun x v ha h => claim_join ha _ _ (Or.inl h))) hp) (fun e s' he => errS_weak (errS_mono t2 he)) h
  | false =>
    have t1 := (t_checks cg).1 c.env yes b l b1 hl
    have hrc1 := ((one_checks p.funcs Rt c.O c.meth cg).1 lp tr c.env Γ yes b l b1 hk.m hk.O hk.rc hE hNE hk.gb.1 hty
      (fun h => hk.set (g2.2.2.2.2.2.1.2 h)) hl).2
    have h := scoped_block hB hrunc hE htn hr ⟨hgb1, hk.T, hk.R, hk.O, g1.2.2.2.2.2.1.1.trans hk.m, hk.set,
      fun h => top_ne t1.1 (hk.lp h), fun h => top_ne t1.2.1 (hk.tr h), hrc1⟩
    show SRes s ty c cs fr frs Rt false b' _
      ((pushScope >>= fun _ => runBlock g no >>= fun _ => popScope) { s with asked := s.asked + 1, pos := s.pos + 1 })
    exact res_mono (fun _ s' hp => postS_env (fun s1 ty1 fr1 top hf =>
      FrameOK_join hE hf samr l r (fun x v ha h => claim_join ha _ _ (Or.inr h))) hp) (fun e s' he => errS_weak he) h

theorem body_rabbit (hW : World p S A) (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {body : List Stmt} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.rabbit sid body) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.rabbit sid body) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.rabbit sid body) s) := by
  have htb := typedStmt_rabbit ht
  obtain ⟨inner, hcb, henv⟩ := checkStmt_rabbit hc
  subst henv
  have hNE : NoEmptyB b.summaries := by rw [hk.gb.2.1]; exact hW.noEmpty
  have envI := (env_checks p.funcs Rt lp tr cg).1 _ Γ body b inner b' (envOK_deeper hE) hNE hk.gb.1 htb hcb
  have hexit := envOK_rabbitExit hE envI.1 envI.2.1 envI.2.2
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
  have hblk := scoped_block (cg := cg) hB hrunp (envOK_deeper hE) htb hcb
    ⟨hk.gb, hk.T, hk.R, hk.O, hk.m, hk.set, hk.lp, hk.tr, hk.rc⟩
  have hL : s.stack.toList.length = s.stack.size := Array.length_toList
  have hd0 : fr.base + c.env.d = s.stack.size - 1 := hf.1
  show SRes s ty c cs fr frs Rt false b' _ ((pushArena >>= fun _ => frame >>= fun f =>
    tryCatch (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope) (fun
      | .ret v => popMerged >>= fun _ => throw (.ret v)
      | e => trimScopes f.scopes.length >>= fun _ => popFreed >>= fun _ => throw e) >>= fun _ => popFreed) s)
  rw [bind_ok_run (pushArena_run s), bind_ok_run (frame_run hrunp.2.1)]
  apply res_bind
  · intro u s4 h4
    rw [tryCatch_run] at h4
    cases hX : (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope : M Unit) (pushed s) with
    | error e s3 =>
      rw [hX] at h4
      cases e with
      | ret v => cases h4
      | _ =>
        -- whatever `trimScopes` finds, it ends by throwing
        all_goals
          exfalso
          change (trimScopes fr.scopes.length >>= fun _ => popFreed >>= fun _ => throw _ : M Unit) s3 = _ at h4
          obtain ⟨_, _, h5⟩ := unbind h4
          obtain ⟨_, _, h6⟩ := unbind h5
          cases h6
    | ok u' s4' =>
      rw [hX] at h4; cases h4
      rw [hX] at hblk
      rw [popFreed_run]
      exact postS_unrabbit hrun (fun y sl h => hexit.1.2.2.2 y sl h) hblk
  · intro e s5 h5
    rw [tryCatch_run] at h5
    cases hX : (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope : M Unit) (pushed s) with
    | ok u' s4' => rw [hX] at h5; cases h5
    | error e3 s3 =>
      rw [hX] at h5
      rw [hX] at hblk
      obtain ⟨hne, hret, hlv, hfl, hra⟩ := hblk
      cases e3 with
      | freed => exact absurd rfl hne
      | halt =>
        change (trimScopes fr.scopes.length >>= fun _ => popFreed >>= fun _ => throw Stop.halt : M Unit) s3 = _ at h5
        have he : e = .halt := by
          cases hf3 : s3.frames with
          | nil =>
            have : trimScopes fr.scopes.length s3 = .error .halt s3 := by
              show EStateM.bind frame _ s3 = _
              unfold EStateM.bind
              have : frame s3 = .error .halt s3 := by
                simp [frame, hf3, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, throw, throwThe,
                  MonadExceptOf.throw, EStateM.throw]
              rw [this]
            rw [bind_err_run this] at h5; cases h5; rfl
          | cons f3 r3 =>
            rw [bind_ok_run (trimScopes_run hf3 _), bind_ok_run (popFreed_run _)] at h5; cases h5; rfl
        subst he; exact errS_halt
      | leave st =>
        obtain ⟨R, hR, hleft⟩ := hlv st rfl
        obtain ⟨fr', hf'⟩ : ∃ fr', s3.frames = fr' :: frs := by obtain ⟨fr', _, h, _⟩ := id hleft; exact ⟨fr', h⟩
        change (trimScopes fr.scopes.length >>= fun _ => popFreed >>= fun _ => throw (Stop.leave st) : M Unit) s3 = _ at h5
        rw [bind_ok_run (trimScopes_run hf' _), bind_ok_run (popFreed_run _)] at h5
        cases h5
        have hl2 := left_unrabbit hrun hE hf' hleft
        refine errS_weak ⟨by simp, (fun _ h => by cases h), (fun st' h => ?_), (fun h => by cases h), (fun _ h => by cases h)⟩
        cases h; exact ⟨R, hR, hl2⟩
      | failed =>
        obtain ⟨R, hR, hleft⟩ := hfl rfl
        obtain ⟨fr', hf'⟩ : ∃ fr', s3.frames = fr' :: frs := by obtain ⟨fr', _, h, _⟩ := id hleft; exact ⟨fr', h⟩
        change (trimScopes fr.scopes.length >>= fun _ => popFreed >>= fun _ => throw Stop.failed : M Unit) s3 = _ at h5
        rw [bind_ok_run (trimScopes_run hf' _), bind_ok_run (popFreed_run _)] at h5
        cases h5
        have hl2 := left_unrabbit hrun hE hf' hleft
        exact errS_weak ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun _ => ⟨R, hR, hl2⟩), (fun _ h => by cases h)⟩
      | raised o =>
        obtain ⟨R, hR, hone, hleft⟩ := hra o rfl
        obtain ⟨fr', hf'⟩ : ∃ fr', s3.frames = fr' :: frs := by obtain ⟨fr', _, h, _⟩ := id hleft; exact ⟨fr', h⟩
        change (trimScopes fr.scopes.length >>= fun _ => popFreed >>= fun _ => throw (Stop.raised o) : M Unit) s3 = _ at h5
        rw [bind_ok_run (trimScopes_run hf' _), bind_ok_run (popFreed_run _)] at h5
        cases h5
        have hl2 := left_unrabbit hrun hE hf' hleft
        exact errS_weak ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun h => by cases h), fun _ _ => ⟨R, hR, hone, hl2⟩⟩
      | ret v =>
        have e5 : (popMerged >>= fun _ => (throw (Stop.ret v) : M Unit)) s3 = .error (.ret v) (merged s3) := by
          rw [bind_ok_run (popMerged_run s3)]; rfl
        change (popMerged >>= fun _ => (throw (Stop.ret v) : M Unit)) s3 = _ at h5
        rw [e5] at h5
        cases h5
        refine ⟨by simp, fun v' hv' => ?_, (fun _ h => by cases h), (fun h => by cases h), (fun _ h => by cases h)⟩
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
        · intro t htt
          obtain ⟨h1, h2⟩ := hvt3 t htt
          exact ⟨valOK_move hKm.1 (fun _ _ => rfl) h1, h2⟩
        · exact Keeps_trans (Keeps_of_sameLev hslp _) (Keeps_trans hke3 (Keeps_mono hKm (by omega)))

/-- The state where a `Stop`, a `Skip` or a failure begins: nothing to cut away yet, and the
regions recorded are the checker's here. -/
theorem left_here {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame}
    (hrun : Run p A s ty c cs fr frs) : Left s ty c cs fr frs false c.env.region s :=
  ⟨fr, c.env, hrun.2.1, by rw [cut_self hrun.2.1 rfl]; exact postS_self hrun, Stable.refl _, fun _ _ => rfl,
    fun h => by cases h⟩

omit [Cert] in
theorem recordLeave_ok {st : Bool} {r : RegMap} {b b' : BSt} {u : Unit} (hl : b.loops ≠ [])
    (h : recordLeave st r b = .ok (u, b')) : leaves b' st r := by
  have e : recordLeave st r b = .ok ((), { b with loops := match b.loops with
    | (stops, skips) :: rest => (if st then (stops ++ [r], skips) else (stops, skips ++ [r])) :: rest
    | [] => [] }) := rfl
  rw [e] at h; cases h
  cases hb : b.loops with
  | nil => exact absurd hb hl
  | cons p rest =>
    obtain ⟨a, c⟩ := p
    refine ⟨if st then (a ++ [r], c) else (a, c ++ [r]), rest, rfl, ?_⟩
    cases st <;> simp

omit [Cert] in
theorem recordFail_ok {r : RegMap} {b b' : BSt} {u : Unit} (hl : b.tries ≠ [])
    (h : recordFail r b = .ok (u, b')) : fails b' r := by
  have e : recordFail r b = .ok ((), { b with tries := match b.tries with
    | pts :: rest => (pts ++ [r]) :: rest
    | [] => [] }) := rfl
  rw [e] at h; cases h
  cases hb : b.tries with
  | nil => exact absurd hb hl
  | cons p rest => exact Or.inl ⟨p ++ [r], rest, rfl, by simp⟩

theorem body_stop {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs)
    (ht : typedStmt p.funcs Rt lp tr Γ (.stop sid) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.stop sid) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.stop sid) s) := by
  have hl : lp = true := by
    simp only [typedStmt] at ht; split at ht
    · assumption
    · cases ht
  obtain ⟨u, b1, h1, h2⟩ := bind_ok hc
  rw [pure_run] at h2; cases h2
  exact ⟨by simp, (fun _ h => by cases h), (fun st h => by
    cases h; exact ⟨_, recordLeave_ok (hk.lp hl) h1, left_here hrun⟩), (fun h => by cases h), (fun _ h => by cases h)⟩

theorem body_skip {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs)
    (ht : typedStmt p.funcs Rt lp tr Γ (.skip sid) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.skip sid) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.skip sid) s) := by
  have hl : lp = true := by
    simp only [typedStmt] at ht; split at ht
    · assumption
    · cases ht
  obtain ⟨u, b1, h1, h2⟩ := bind_ok hc
  rw [pure_run] at h2; cases h2
  exact ⟨by simp, (fun _ h => by cases h), (fun st h => by
    cases h; exact ⟨_, recordLeave_ok (hk.lp hl) h1, left_here hrun⟩), (fun h => by cases h), (fun _ h => by cases h)⟩

theorem body_fail {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs)
    (ht : typedStmt p.funcs Rt lp tr Γ (.fail sid) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.fail sid) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.fail sid) s) := by
  have hl : tr = true := by
    simp only [typedStmt] at ht; split at ht
    · assumption
    · cases ht
  obtain ⟨u, b1, h1, h2⟩ := bind_ok hc
  rw [pure_run] at h2; cases h2
  show SRes s ty c cs fr frs Rt false b' c.env ((choose >>= fun x => if x then throw .failed else pure ()) s)
  rw [bind_ok_run (choose_run s)]
  have hrunc := run_choose hrun
  cases s.choices[s.pos]?.getD false with
  | true =>
    exact ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun _ =>
      ⟨_, recordFail_ok (hk.tr hl) h1, left_here hrunc⟩), (fun _ h => by cases h)⟩
  | false => exact postS_self hrunc

theorem body_failoff {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env} (hrun : Run p A s ty c cs fr frs)
    (hc : checkStmt (cg + 1) c.env (.failoff sid) b = .ok (env', b')) :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.failoff sid) s) := by
  obtain ⟨hb, h1, h2, henv⟩ := checkStmt_failoff hc
  subst henv; subst hb
  show SRes s ty c cs fr frs Rt false b' c.env ((choose >>= fun x => if x then throw .failed else pure ()) s)
  rw [bind_ok_run (choose_run s)]
  have hrunc := run_choose hrun
  cases s.choices[s.pos]?.getD false with
  | true => exact errS_failed (c := c) hrunc.2.1 (Or.inr ⟨h1, h2⟩) (Same.refl hrunc.1)
  | false => exact postS_self hrunc

theorem body_raise {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat}
    {Rt : Option Ty} {cg : Nat} {b b' : BSt} {env' : Env} (hrun : Run p A s ty c cs fr frs)
    (hc : checkStmt (cg + 1) c.env (.raise sid) b = .ok (env', b')) (hz : RaiseHere c b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.raise sid) s) := by
  obtain ⟨henv, _⟩ := checkStmt_raise hc
  subst henv
  show SRes s ty c cs fr frs Rt false b' c.env ((choose >>= fun x => if x then throw (.raised none) else pure ()) s)
  rw [bind_ok_run (choose_run s)]
  have hrunc := run_choose hrun
  cases s.choices[s.pos]?.getD false with
  | true => exact errS_raised (c := c) hrunc.2.1 hz (Same.refl hrunc.1)
  | false => exact postS_self hrunc

theorem chk_final {c : FC} {lp tr : Bool} {b b' bk b2 : BSt} {H X : RegMap} {ctx : List RegMap × List RegMap}
    (hk : Chk p S A c lp tr b b') (hT2 : Top bk b2) (hg : Grows b bk) (hlo : bk.loops = ([], []) :: b.loops)
    (htr : TopLe SubL b.tries bk.tries) (hb' : b' = { b2 with loops := b.loops })
    (hX : X = ctx.1.foldl joined H)
    (hone : OneOK c.meth c.O { c.env with region := X } ∧ RecOK c.meth c.O b') :
    Chk p S A { c with env := { c.env with region := H } } true tr bk b2 := by
  subst hb'; subst hX
  refine ⟨hk.gb.grow hg, hk.T, hk.R, ?_, hg.2.2.2.2.2.1.1.trans hk.m,
    hk.set, (fun _ => by rw [hlo]; simp), (fun h => top_ne htr (hk.tr h)), ?_⟩
  · intro hm
    obtain ⟨a, b1, c1⟩ := hone.1 hm
    exact ⟨a, b1, fun hO => foldl_one_inv _ _ (c1 hO)⟩
  · intro hm hO
    obtain ⟨h1, h2, h3⟩ := hone.2 hm hO
    -- what was recorded before the last pass is still recorded after it
    have still : ∀ {l l' : List (List RegMap)}, TopLe SubL l l' →
        (∀ pts, pts ∈ l' → ∀ R, R ∈ pts → R.lookup "one" = some (.A 0)) →
        ∀ pts, pts ∈ l → ∀ R, R ∈ pts → R.lookup "one" = some (.A 0) := by
      intro l l' ht h pts hp R hR
      cases l with
      | nil => cases hp
      | cons q r =>
        cases l' with
        | nil => exact ht.elim
        | cons q' r' =>
          rcases List.mem_cons.mp hp with e | e
          · subst e; exact h q' List.mem_cons_self R (ht.2 R hR)
          · exact h pts (by rw [ht.1]; exact List.mem_cons_of_mem _ e) R hR
    refine ⟨fun q hq R hR => ?_, still hT2.2.1 h2, still hT2.2.2.2 h3⟩
    rw [hlo] at hq
    rcases List.mem_cons.mp hq with e | e
    · subst e; rcases hR with hR | hR <;> cases hR
    · exact h1 q e R hR

omit [Cert] in
theorem leaves_of {b : BSt} {ctx : List RegMap × List RegMap} {rest : List (List RegMap × List RegMap)}
    (h : b.loops = ctx :: rest) {st : Bool} {R : RegMap} (hl : leaves b st R) : R ∈ (if st then ctx.1 else ctx.2) := by
  obtain ⟨p, r, hp, hR⟩ := hl
  rw [h] at hp; cases hp; exact hR

/-- The loop's frame, read at its head. -/
theorem run_head {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {fr : Frame} {frs : List Frame} {Γ : Ctx}
    {H : RegMap} (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ) (hk : SameKeys c.env.region H)
    (hI : Into c.env.region H) : Run p A s ty { c with env := { c.env with region := H } } cs fr frs := by
  obtain ⟨ty1, fr1, _, hi, hf, _⟩ := loop_end hrun hE hk hI
  refine ⟨⟨hrun.1.1, hrun.1.2.1, hrun.1.2.2.1, hrun.1.2.2.2.1, ?_⟩, hrun.2⟩
  have h := hrun.1.2.2.2.2
  rw [hrun.2.1] at h ⊢
  refine ⟨FrameOK_regions (l := c.env) (env2 := { c.env with region := H }) h.1 (fun _ => rfl) (fun _ => rfl) rfl ?_, h.2⟩
  intro x t v hx hcl
  exact hI x ((hk x).mp (hE.2.2.1 x (by rw [hx]; rfl))) _ _ _ _ (argsOK_of_frameOK h.1) hcl

theorem body_loop (hW : World p S A) (hL : SpecLoop p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {body : List Stmt} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.loop sid body) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.loop sid body) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.loop sid body) s) := by
  have htb : typedStmts p.funcs Rt true tr Γ body = true ∧ Γ' = Γ := by
    simp only [typedStmt] at ht; split at ht
    · cases ht; exact ⟨by assumption, rfl⟩
    · cases ht
  have hone := (one_checks p.funcs Rt c.O c.meth (cg + 1)).2.2.1 lp tr c.env Γ _ Γ' b env' b' hk.m hk.O hk.rc hE
    (by rw [hk.gb.2.1]; exact hW.noEmpty) hk.gb.1 ht hk.set hc
  obtain ⟨cg', hd, inner, bk, ctx, b2, a1, a2, a3, a4, a5, a5x, a6, a7, a8, a9, a10⟩ :=
    loopIter_ok _ _ _ _ _ _ _ _ _ (checkStmt_loop hc)
  subst a10
  have hchk : Chk p S A { c with env := { c.env with region := hd } } true tr bk b2 :=
    chk_final hk ((t_checks cg').1 _ _ _ _ _ a6) a3 a4 a5 a8 rfl hone
  have h := hL 3 s ty { c with env := { c.env with region := hd } } cs fr frs body Γ Rt tr cg' bk inner b2
    (ctx.1.foldl joined hd) b' (run_head hrun hE a1 a2) (envOK_region hE a1).1 htb.1 a6 hchk
    (by
      have h1 := (into_joined_right hd inner.region).trans (keys_foldl ctx.2 _) (into_foldl ctx.2 _)
      rw [← a9] at h1; exact h1)
    (fun R hR => by
      have h1 := into_foldl_mem ctx.2 (joined hd inner.region) R (leaves_of a7 hR)
      rw [← a9] at h1; exact h1)
    (keys_foldl _ _) (into_foldl _ _) (fun R hR => into_foldl_mem ctx.1 hd R (leaves_of a7 hR))
    ⟨(fun R hR => by rw [a8]; exact hR), (fun R hR => by rw [a8]; exact hR)⟩
  exact res_mono (fun _ _ hp => hp) (fun _ _ he => errS_weak he) h

omit [Cert] in
/-- What a loop gives its row is what the container holds. -/
theorem rowVal_held {tx t : Ty} (h : rowVal tx = some t) :
    ((leadTy t = heldTy (leadTy tx) ∧ t ≠ .F) ∧ leadTy tx ≠ .SF) ∨ (t = .F ∧ leadTy tx = .SF) := by
  cases tx <;> simp [rowVal, mapVal] at h <;> subst h <;> simp [leadTy, heldTy]

theorem body_each (hW : World p S A) (hL : SpecEach p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {row x : String} {key : Option String} {whole : Bool} {body : List Stmt} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.each sid row key whole x body) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.each sid row key whole x body) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.each sid row key whole x body) s) := by
  have hone := (one_checks p.funcs Rt c.O c.meth (cg + 1)).2.2.1 lp tr c.env Γ _ Γ' b env' b' hk.m hk.O hk.rc hE
    (by rw [hk.gb.2.1]; exact hW.noEmpty) hk.gb.1 ht hk.set hc
  obtain ⟨t, tx, htx, hrv, hl⟩ := checkStmt_each hc
  obtain ⟨_, hn1, htb, hn2, _⟩ := typedStmt_each (by rw [hE.1 x]; exact htx) hrv ht
  obtain ⟨rx, hrx⟩ := Option.isSome_iff_exists.mp (hE.2.2.1 x (by rw [htx]; rfl))
  obtain ⟨cg', hd, inner, bk, ctx, b2, a1, a2, a3, a4, a5, a5x, a6, a7, a8, a9, a10⟩ := loopIter_ok _ _ _ _ _ _ _ _ _ hl
  subst a10
  rw [hrx] at a6
  have hchk : Chk p S A { c with env := { c.env with region := hd } } true tr bk b2 :=
    chk_final hk ((t_checks cg').1 _ _ _ _ _ a6) a3 a4 a5 a8 rfl hone
  show SRes s ty c cs fr frs Rt false b' _ ((lookup x >>= fun w => chk w >>= fun o => match o with
    | .obj i => getObj i >>= fun ob => eachTurns g i 0 ob.elems.size row key whole body
    | _ => throw .halt) s)
  obtain ⟨hf, _⟩ := frameOK_of_inv hrun.1 hrun.2.1
  obtain ⟨w, hw, hval, hb, hcl⟩ := name_facts hf htx
  rw [bind_ok_run (lookup_run hrun.2.1 hw),
    bind_ok_run (chk_alive hrun.1.1 hrun.1.2.1 (live_of_bound hb))]
  rw [hrx] at hcl
  cases w with
  | obj i =>
    obtain ⟨l, hl1, hle⟩ := hb i (by simp [refs])
    show SRes s ty c cs fr frs Rt false b' _ ((getObj i >>= fun ob => eachTurns g i 0 ob.elems.size row key whole body) s)
    rw [bind_ok_run (getObj_run (objLev_lt hl1))]
    have hrowt : ((leadTy t = heldTy (ty i) ∧ t ≠ .F) ∧ ty i ≠ .SF) ∨ (t = .F ∧ ty i = .SF) := by
      have htF : tx ≠ .F := by intro e; subst e; cases hrv
      have hi := ((valOK_out htF hval).2 i (by simp [refs])).2
      rw [hi]; exact rowVal_held hrv
    have h := hL i 0 s.heap[i]!.elems.size s ty { c with env := { c.env with region := hd } } cs fr frs row key whole t rx body Γ _ Rt tr
      cg' bk inner b2 (ctx.1.foldl joined hd) b' (run_head hrun hE a1 a2) (envOK_region hE a1).1
      (rowOK_of rfl hn1 (fun k e => ⟨(hn2 k e).1, (hn2 k e).2.1⟩)) hrowt hcl ⟨l, hl1, hle⟩ htb a6 hchk
      (by
        have h1 := (into_joined_right hd inner.region).trans (keys_foldl ctx.2 _) (into_foldl ctx.2 _)
        rw [← a9] at h1; exact h1)
      (fun R hR => by
        have h1 := into_foldl_mem ctx.2 (joined hd inner.region) R (leaves_of a7 hR)
        rw [← a9] at h1; exact h1)
      (keys_foldl _ _) (into_foldl _ _) (fun R hR => into_foldl_mem ctx.1 hd R (leaves_of a7 hR))
      ⟨(fun R hR => by rw [a8]; exact hR), (fun R hR => by rw [a8]; exact hR)⟩
    rw [getElem!_pos s.heap i (objLev_lt hl1)] at h
    exact res_mono (fun _ _ hp => hp) (fun _ _ he => errS_weak he) h
  | none => exact errS_halt
  | num => exact errS_halt
  | box _ => exact errS_halt
  | crate _ => exact errS_halt
  | clo _ _ _ _ => exact errS_halt
  | cap _ _ => exact errS_halt

/-- B21: a Try. Its handler starts from regions every point the body may fail was joined into. -/
theorem body_tryf (hW : World p S A) (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {body handler : List Stmt} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.tryf sid body handler) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.tryf sid body handler) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.tryf sid body handler) s) := by
  have hty : typedStmts p.funcs Rt lp true Γ body = true ∧ typedStmts p.funcs Rt lp tr Γ handler = true := by
    simp only [typedStmt] at ht; split at ht
    · rename_i h; simpa using h
    · cases ht
  obtain ⟨be, he, b1, pts, b2, b3, e1, h1, e2, e3, h2, e'⟩ := checkStmt_tryf hc
  subst e'; subst e1
  have hNE : NoEmptyB b.summaries := by rw [hk.gb.2.1]; exact hW.noEmpty
  have g1 := (g_checks cg).1 _ _ _ _ _ h1
  have g2 := (g_checks cg).1 _ _ _ _ _ h2
  have t1 := (t_checks cg).1 _ _ _ _ _ h1
  have t2 := (t_checks cg).1 _ _ _ _ _ h2
  have g3 : Grows b b3 := by rw [e3]; exact g1
  have hEs := envOK_region hE (keys_foldl pts c.env.region)
  have hset2 : b2.setone = true → c.O = true := fun h => hk.set (g2.2.2.2.2.2.1.2 (by rw [e3]; exact h))
  have hrc1 : RecOK c.meth c.O { b with tries := [] :: b.tries } := fun hm hO =>
    ⟨(hk.rc hm hO).1, fun q hq R hR => by
      rcases List.mem_cons.mp hq with e | e
      · subst e; cases hR
      · exact (hk.rc hm hO).2.1 q e R hR, (hk.rc hm hO).2.2⟩
  have hrc2 := ((one_checks p.funcs Rt c.O c.meth cg).1 lp true c.env Γ body { b with tries := [] :: b.tries } be b2 hk.m hk.O hrc1 hE hNE hk.gb.1 hty.1
    hset2 h1).2
  have envB := (env_checks p.funcs Rt lp true cg).1 c.env Γ body { b with tries := [] :: b.tries } be b2 hE hNE hk.gb.1 hty.1 h1
  have envH := (env_checks p.funcs Rt lp tr cg).1 _ Γ handler b3 he b' hEs.1 (by rw [g3.2.1]; exact hNE)
    (g3.1.trans hk.gb.1) hty.2 h2
  have hchk1 : Chk p S A c lp true { b with tries := [] :: b.tries } b2 :=
    ⟨hk.gb, (hk.T.back g2 : Within b3 c) |> fun h => by rw [e3] at h; exact h,
      (by have := g2.2.2.2.2.1; rw [e3] at this; exact this.trans hk.R), hk.O, hk.m, hset2, hk.lp,
      (fun _ => by simp), hrc1⟩
  have hstart : c.meth = true → c.O = false → (pts.foldl joined c.env.region).lookup "one" = some (.A 0) := fun hm hO =>
    foldl_one _ _ ((hk.O hm).2.2 hO) (fun R hR => (hrc2 hm hO).2.1 pts (by rw [e2]; exact List.mem_cons_self) R hR)
  have hchk2 : Chk p S A { c with env := { c.env with region := pts.foldl joined c.env.region } } lp tr b3 b' :=
    ⟨hk.gb.grow g3, hk.T, hk.R, oneOK_region hk.O hstart,
      g3.2.2.2.2.2.1.1.trans hk.m, hk.set, (fun h => by rw [e3]; exact top_ne t1.1 (hk.lp h)),
      (fun h => by rw [e3]; exact hk.tr h), (fun hm hO => by
        rw [e3]
        exact ⟨(hrc2 hm hO).1, fun q hq R hR => (hrc2 hm hO).2.1 q (by rw [e2]; exact List.mem_cons_of_mem _ hq) R hR, (hrc2 hm hO).2.2⟩)⟩
  have hblk := scoped_block hB hrun hE hty.1 h1 hchk1
  show SRes s ty c cs fr frs Rt false b' _ ((frame >>= fun f =>
    tryCatch (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope) (fun
      | .failed => trimScopes f.scopes.length >>= fun _ => pushScope >>= fun _ => runBlock g handler >>= fun _ => popScope
      | e => throw e) : M Unit) s)
  rw [bind_ok_run (frame_run hrun.2.1), tryCatch_run]
  cases hX : (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope : M Unit) s with
  | ok u s1 =>
    rw [hX] at hblk
    exact postS_into hE envB.2.1 (fun y h => (envB.2.2 y).mp h) rfl rfl rfl (keys_tryEnd _ _ _)
      (into_tryEnd_body _ _ _) hblk
  | error e s1 =>
    rw [hX] at hblk
    cases e with
    | freed => exact absurd rfl hblk.1
    | halt => exact errS_halt
    | ret v => exact ⟨by simp, hblk.2.1, (fun _ h => by cases h), (fun h => by cases h), (fun _ h => by cases h)⟩
    | raised o =>
      refine errS_weak ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun h => by cases h), fun o' h => ?_⟩
      obtain ⟨R, hR, hone, hl⟩ := hblk.2.2.2.2 o' h
      have hR3 : raises b3 R := by rw [e3]; exact hR
      exact ⟨R, raises_mono t2 hR3, hone, hl⟩
    | leave st =>
      refine errS_weak ⟨by simp, (fun _ h => by cases h), (fun st' h => ?_), (fun h => by cases h), (fun _ h => by cases h)⟩
      obtain ⟨R, hR, hl⟩ := hblk.2.2.1 st' h
      have hR3 : leaves b3 st' R := by rw [e3]; exact hR
      exact ⟨R, leaves_mono t2 hR3, hl⟩
    | failed =>
      obtain ⟨R, hfR, hl⟩ := hblk.2.2.2.1 rfl
      obtain ⟨q, r, hq, hR⟩ : ∃ q r, b2.tries = q :: r ∧ R ∈ q := by
        rcases hfR with h | ⟨h, _⟩
        · exact h
        · rw [e2] at h; cases h
      rw [e2] at hq; cases hq
      obtain ⟨fr', hf', hp⟩ := left_into hE (keys_foldl pts c.env.region) (into_foldl_mem _ _ _ hR) hl
      show SRes s ty c cs fr frs Rt false b' _ ((trimScopes fr.scopes.length >>= fun _ => pushScope >>= fun _ =>
        runBlock g handler >>= fun _ => popScope : M Unit) s1)
      rw [bind_ok_run (trimScopes_run hf' _)]
      have h := res_then (b' := b') (Rt := Rt) (env' := tryEnd c.env be he)
        (r := (pushScope >>= fun _ => runBlock g handler >>= fun _ => popScope : M Unit) (cut s1 fr' frs fr.scopes.length))
        hrun hEs.2 (fun _ h => h) hp (fun ty1 fr1 _ _ _ _ hr =>
          res_mono (fun _ _ hp2 => postS_into (E := he) (M := tryEnd c.env be he) hEs.1 envH.2.1
            (fun y h => (envH.2.2 y).mp h) rfl rfl rfl
            ((keys_foldl pts c.env.region).symm.trans (keys_tryEnd _ _ _)) (into_tryEnd_handler _ _ _) hp2)
            (fun _ _ h => h) (scoped_block hB hr hEs.1 hty.2 h2 hchk2))
      exact res_mono (fun _ _ hp => hp) (fun _ _ he => errS_weak he) h

omit [Cert] in
/-- A block's end is a point that may raise (B44). -/
theorem checkStmts_end : ∀ (g : Nat) (env env' : Env) (body : List Stmt) (b b' : BSt),
    checkStmts g env body b = .ok (env', b') → raises b' env'.region
  | 0, _, _, _, _, _, h => (checkStmts_zero h).elim
  | g + 1, env, env', [], b, b', h => by
    obtain ⟨e, e'⟩ := checkStmts_nil h
    subst e; subst e'; exact raises_recd _ _
  | g + 1, env, env', _ :: rest, b, b', h => by
    obtain ⟨e1, b1, _, h2⟩ := checkStmts_cons h
    exact checkStmts_end g e1 env' rest b1 b' h2

/-- B44 and B45: a Try with an exception handler. The handler starts from regions every point the body may
raise from was joined into, with the message made where the Try is; and one that does not suppress the
exception raises it again at its end. -/
theorem body_tryx (hW : World p S A) (hB : SpecBlock p S A g) {s : St} {ty : Nat → Ty} {c : FC}
    {cs : List FC} {fr : Frame} {frs : List Frame} {sid : Nat} {mm : String} {body handler : List Stmt} {sup : Bool} {Γ Γ' : Ctx}
    {Rt : Option Ty} {lp tr : Bool} {cg : Nat} {b b' : BSt} {env' : Env}
    (hrun : Run p A s ty c cs fr frs) (hE : EnvOK c.env Γ)
    (ht : typedStmt p.funcs Rt lp tr Γ (.tryx sid mm body handler sup) = some Γ')
    (hc : checkStmt (cg + 1) c.env (.tryx sid mm body handler sup) b = .ok (env', b'))
    (hk : Chk p S A c lp tr b b') :
    SRes s ty c cs fr frs Rt false b' env' (stBody g (.tryx sid mm body handler sup) s) := by
  have hty : Γ.lookup mm = none ∧ typedStmts p.funcs Rt lp tr Γ body = true ∧
      typedStmts p.funcs Rt lp tr ((mm, .X) :: Γ) handler = true := by
    simp only [typedStmt] at ht; split at ht
    · rename_i h; simp only [Bool.and_eq_true, Option.isNone_iff_eq_none] at h; exact ⟨h.1.1, h.1.2, h.2⟩
    · cases ht
  obtain ⟨be, he, b1, pts, b2, b3, e1, h1, e2, e3, h2, e'⟩ := checkStmt_tryx hc
  subst e1
  have hNE : NoEmptyB b.summaries := by rw [hk.gb.2.1]; exact hW.noEmpty
  have g1 := (g_checks cg).1 _ _ _ _ _ h1
  have g2 := (g_checks cg).1 _ _ _ _ _ h2
  have t1 := (t_checks cg).1 _ _ _ _ _ h1
  have t2 := (t_checks cg).1 _ _ _ _ _ h2
  have g3 : Grows b b3 := by rw [e3]; exact g1
  have hset2 : b2.setone = true → c.O = true := fun h => hk.set (g2.2.2.2.2.2.1.2 (by rw [e3]; exact h))
  have hrc1 : RecOK c.meth c.O { b with xtries := [] :: b.xtries } := fun hm hO =>
    ⟨(hk.rc hm hO).1, (hk.rc hm hO).2.1, fun q hq R hR => by
      rcases List.mem_cons.mp hq with e | e
      · subst e; cases hR
      · exact (hk.rc hm hO).2.2 q e R hR⟩
  have hrc2 := ((one_checks p.funcs Rt c.O c.meth cg).1 lp tr c.env Γ body { b with xtries := [] :: b.xtries } be b2 hk.m hk.O hrc1 hE hNE
    hk.gb.1 hty.2.1 hset2 h1).2
  have envB := (env_checks p.funcs Rt lp tr cg).1 c.env Γ body { b with xtries := [] :: b.xtries } be b2 hE hNE hk.gb.1 hty.2.1 h1
  have hchk1 : Chk p S A c lp tr { b with xtries := [] :: b.xtries } b2 :=
    ⟨hk.gb, (hk.T.back g2 : Within b3 c) |> fun h => by rw [e3] at h; exact h,
      (by have := g2.2.2.2.2.1; rw [e3] at this; exact this.trans hk.R), hk.O, hk.m, hset2, hk.lp, hk.tr, hrc1⟩
  -- the regions the handler starts from
  have hEs := envOK_region hE (keys_foldl pts c.env.region)
  have hstart : c.meth = true → c.O = false → (pts.foldl joined c.env.region).lookup "one" = some (.A 0) := fun hm hO =>
    foldl_one _ _ ((hk.O hm).2.2 hO) (fun R hR => (hrc2 hm hO).2.2 pts (by rw [e2]; exact List.mem_cons_self) R hR)
  have hOs : OneOK c.meth c.O { c.env with region := pts.foldl joined c.env.region } := oneOK_region hk.O hstart
  obtain ⟨hEw, hOw, hSw⟩ := withRow_ok (Γb := (mm, .X) :: Γ) hEs.1 hOs (rows := [(mm, .X, some (.E c.env.d))]) ⟨hty.1, rfl, rfl⟩
  have hrc3 : RecOK c.meth c.O b3 := fun hm hO => by
    rw [e3]
    exact ⟨(hrc2 hm hO).1, (hrc2 hm hO).2.1, fun q hq R hR => (hrc2 hm hO).2.2 q (by rw [e2]; exact List.mem_cons_of_mem _ hq) R hR⟩
  have hblk := scoped_block hB hrun hE hty.2.1 h1 hchk1
  show SRes s ty c cs fr frs Rt false b' _ ((frame >>= fun f =>
    tryCatch (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope) (fun
      | .raised _ => trimScopes f.scopes.length >>= fun _ => newText message >>= fun v => pushRow [(mm, v)] >>= fun _ =>
        runBlock g handler >>= fun _ => popScope >>= fun _ => if sup then pure () else throw (.raised none)
      | e => throw e) : M Unit) s)
  rw [bind_ok_run (frame_run hrun.2.1), tryCatch_run]
  cases hX : (pushScope >>= fun _ => runBlock g body >>= fun _ => popScope : M Unit) s with
  | ok u s1 =>
    rw [hX] at hblk
    subst e'
    cases sup
    · exact postS_into hE envB.2.1 (fun y h => (envB.2.2 y).mp h) rfl rfl rfl (keys_tryBody _ _)
        (into_tryBody _ _) hblk
    · exact postS_into hE envB.2.1 (fun y h => (envB.2.2 y).mp h) rfl rfl rfl (keys_tryEnd _ _ _)
        (into_tryEnd_body _ _ _) hblk
  | error e s1 =>
    rw [hX] at hblk
    cases e with
    | freed => exact absurd rfl hblk.1
    | halt => exact errS_halt
    | ret v => exact ⟨by simp, hblk.2.1, (fun _ h => by cases h), (fun h => by cases h), (fun _ h => by cases h)⟩
    | leave st =>
      refine errS_weak ⟨by simp, (fun _ h => by cases h), (fun st' h => ?_), (fun h => by cases h), (fun _ h => by cases h)⟩
      obtain ⟨R, hR, hl⟩ := hblk.2.2.1 st' h
      have hR3 : leaves b3 st' R := by rw [e3]; exact hR
      exact ⟨R, leaves_mono t2 hR3, hl⟩
    | failed =>
      refine errS_weak ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun h => ?_), (fun _ h => by cases h)⟩
      obtain ⟨R, hR, hl⟩ := hblk.2.2.2.1 h
      have hR3 : fails b3 R := by rw [e3]; exact hR
      exact ⟨R, fails_mono t2 hR3, hl⟩
    | raised o =>
      obtain ⟨R, hrR, _, hl⟩ := hblk.2.2.2.2 o rfl
      obtain ⟨q, r, hq, hR⟩ : ∃ q r, b2.xtries = q :: r ∧ R ∈ q := by
        rcases hrR with h | h
        · rw [e2] at h; cases h
        · exact h
      rw [e2] at hq; cases hq
      obtain ⟨fr', hf', hp⟩ := left_into hE (keys_foldl pts c.env.region) (into_foldl_mem _ _ _ hR) hl
      show SRes s ty c cs fr frs Rt false b' _ ((trimScopes fr.scopes.length >>= fun _ => newText message >>= fun v =>
        pushRow [(mm, v)] >>= fun _ => runBlock g handler >>= fun _ => popScope >>= fun _ =>
          if sup then pure () else throw (.raised none) : M Unit) s1)
      rw [bind_ok_run (trimScopes_run hf' _)]
      refine res_mono (fun _ _ hp => hp) (fun _ _ he => errS_weak he) (res_then (b' := b') (Rt := Rt) (env' := env')
        hrun hEs.2 (fun _ h => h) hp (fun ty1 fr1 _ _ _ _ hr => ?_))
      -- the message, made on top, and named
      obtain ⟨hn, hpost⟩ := newText_post (n := message) hr.1 hr.2.1
      rw [bind_ok_run hn]
      generalize Val.obj (cut s1 fr' frs fr.scopes.length).heap.size = v at hpost ⊢
      generalize upd (allocd (cut s1 fr' frs fr.scopes.length)) _ _ = s2 at hpost ⊢
      obtain ⟨ty2, hx2, hi2, hf2, hs2, hfu2, hfi2, hk2, hcl2, hv2, hl2⟩ := hpost
      have hfr2 : s2.frames = fr1 :: frs := hf2.trans hr.2.1
      have hrun2 : Run p A s2 ty2 { c with env := { c.env with region := pts.foldl joined c.env.region } } cs fr1 frs :=
        ⟨hi2, hfr2, hfu2.trans hr.2.2.1, hfi2.trans hr.2.2.2⟩
      have hmain : SRes s2 ty2 { c with env := { c.env with region := pts.foldl joined c.env.region } } cs fr1 frs Rt true b' env'
          ((pushRow [(mm, v)] >>= fun _ => runBlock g handler >>= fun _ => popScope >>= fun _ =>
            if sup then pure () else throw (.raised none) : M Unit) s2) := by
        rw [bind_ok_run (pushRow_run hfr2 _)]
        obtain ⟨hf, hfs⟩ := frameOK_of_inv hi2 hfr2
        have hxt : c.env.types.lookup mm = none := by rw [← hE.1 mm]; exact hty.1
        have hfW := FrameOK_define (FrameOK_push hf) (sc := []) (rest := fr1.scopes) rfl hxt (t := .X) hv2 (bound_of_live hl2)
          (hcl2 fr1 frs hr.2.1)
        have hsl : SameLev s2 { s2 with frames := { fr1 with scopes := [(mm, v)] :: fr1.scopes } :: frs } := sameLev_of rfl rfl
        generalize hW0 : withRow { c.env with region := pts.foldl joined c.env.region } [(mm, .X, some (.E c.env.d))] = W at *
        have hfW' : FrameOK s2 ty2 { fr1 with scopes := [(mm, v)] :: fr1.scopes }
            { { c with env := { c.env with region := pts.foldl joined c.env.region } } with env := W } (s2.stack.size - 1) := by
          rw [← hW0]; exact hfW
        have hrunq : Run p A { s2 with frames := { fr1 with scopes := [(mm, v)] :: fr1.scopes } :: frs } ty2
            { { c with env := { c.env with region := pts.foldl joined c.env.region } } with env := W } cs
            { fr1 with scopes := [(mm, v)] :: fr1.scopes } frs :=
          ⟨⟨hi2.1, hi2.2.1, hi2.2.2.1, hi2.2.2.2.1, FrameOK_congr hsl hfW', FramesOK_congr hsl _ _ _ hfs⟩, rfl,
            hrun2.2.2.1, hrun2.2.2.2⟩
        cases cg with
        | zero => exact (checkBody_zero h2).elim
        | succ cg =>
        obtain ⟨after, hcs, ehe⟩ := checkBody_ok h2
        have hgb3 : GoodB p S A b3 := hk.gb.grow g3
        have hres := hB _ ty2 { c with env := W } cs _ frs handler _ Rt lp tr cg b3 after b' hrunq (by simp) hEw hty.2.2 hcs
          hgb3 hk.T hk.R hOw (g3.2.2.2.2.2.1.1.trans hk.m) hk.set
          (fun h => by rw [e3]; exact top_ne t1.1 (hk.lp h)) (fun h => by rw [e3]; exact top_ne t1.2.1 (hk.tr h)) hrc3
        obtain ⟨_, _, hSa⟩ := (env_checks p.funcs Rt lp tr cg).2.1 _ _ handler b3 after b' hEw
          (by rw [hgb3.2.1]; exact hW.noEmpty) hgb3.1 hty.2.2 hcs
        have hOa := ((one_checks p.funcs Rt c.O c.meth cg).2.1 lp tr W _ handler b3 after b' (g3.2.2.2.2.2.1.1.trans hk.m) hOw hrc3 hEw
          (by rw [hgb3.2.1]; exact hW.noEmpty) hgb3.1 hty.2.2 hk.set hcs).1
        cases hX2 : runBlock g handler { s2 with frames := { fr1 with scopes := [(mm, v)] :: fr1.scopes } :: frs } with
        | error e s3 =>
          rw [bind_err_run hX2]
          rw [hX2] at hres
          exact errS_pop (W := W) hsl rfl ⟨rfl, rfl⟩ hf hSw (top_ge hi2 hfr2) hres
        | ok u s3 =>
          rw [hX2] at hres
          have hres' : PostS _ ty2 _ cs _ frs after s3 := hres
          obtain ⟨_, fr3, _, _, hf3, _⟩ := id hres'
          obtain ⟨hp3, _⟩ := postS_pop (W := W) hsl rfl ⟨rfl, rfl⟩ hf hres' hf3
          rw [bind_ok_run hX2, bind_ok_run (popScope_run hf3)]
          have hSd := stable_dropNew (env := { c.env with region := pts.foldl joined c.env.region }) (Stable.refl _) (hSw.trans hSa)
          cases sup with
          | true =>
            simp only [↓reduceIte] at e'
            subst e'
            refine postS_into (E := dropNew { c.env with region := pts.foldl joined c.env.region } after) (M := tryEnd c.env be he)
              hEs.1 hSd (dropNew_sub _ _) rfl rfl rfl ((keys_foldl pts c.env.region).symm.trans (keys_tryEnd _ _ _)) ?_ hp3
            -- the message gone, the names are those before the Try
            intro x hx s0 base args w ha0 h
            refine into_tryEnd_handler c.env be he x hx s0 base args w ha0 ?_
            rw [ehe]
            simp only [dropNew, lookup_keep] at h ⊢
            by_cases hks : (c.env.slot.lookup x).isSome
            · have h1 : (W.slot.lookup x).isSome := by rw [(hSw.2 x hks).1]; exact hks
              simp only [hks, h1, ↓reduceIte] at h ⊢; exact h
            · simp only [hks, Bool.false_eq_true, ↓reduceIte] at h
              exact claim_noObj h _
          | false =>
            -- raised again, from the handler's end
            refine ⟨by simp, (fun _ h => by cases h), (fun _ h => by cases h), (fun h => by cases h), fun _ _ =>
              ⟨after.region, checkStmts_end _ _ _ _ _ _ hcs, fun h => (hOa h).2.2, ?_⟩⟩
            obtain ⟨_, fr4, _, _, hf4, _, _, hl4, _⟩ := id hp3
            refine ⟨fr4, dropNew { c.env with region := pts.foldl joined c.env.region } after, hf4, ?_, hSd, ?_, fun _ => dropNew_sub _ _⟩
            · rw [cut_self hf4 hl4]; exact hp3
            · intro y hy
              simp only [dropNew, lookup_keep] at hy ⊢
              split at hy
              · rename_i hk'; simp only [hk', ↓reduceIte]
              · cases hy
      exact res_mono
        (fun _ _ hp => PostS_trans (fr1 := fr1) (e1 := { c.env with region := pts.foldl joined c.env.region }) hx2 hk2 hs2 ⟨hfu2, hfi2⟩ rfl rfl rfl hp)
        (fun _ _ he => errS_trans (fr1 := fr1) (e1 := { c.env with region := pts.foldl joined c.env.region }) hx2 hk2 hs2 ⟨hfu2, hfi2⟩ rfl rfl rfl
          (Stable.refl _) (fun _ _ h => h) (top_ge hr.1 hr.2.1) he) hmain

theorem stmt_zero (p : Prog) (S : List (String × Summary)) (A : Ann) : SpecStmt p S A 0 := by
  intro s ty c cs fr frs st Γ Γ' Rt lp tr cg b env' b' _ _ _ _ _ _ _ _ _ _ _ _ _ _ _
  show ErrS s ty c cs fr frs Rt false b' .halt s
  exact errS_halt

/-- Lemma 4 for one statement, at budget `g + 1`, from Lemmas 3, 4 and 5 at `g`. -/
theorem stmt_step (hW : World p S A) (hX : SpecExpr p S A g) (hC : SpecCall p S A g) (hB : SpecBlock p S A g)
    (hL : SpecLoop p S A g) (hH : SpecEach p S A g) (hF : SpecCast p A g) (hFs : SpecCastAll p A g) :
    SpecStmt p S A (g + 1) := by
  intro s ty c cs fr frs st Γ Γ' Rt lp tr cg b env' b' hrun hne hE ht hc hgb hT hR hO hm hset hlp htr hrc hz0
  cases cg with
  | zero => exact (checkStmt_zero hc).elim
  | succ cg =>
  have hk : Chk p S A c lp tr b b' := ⟨hgb, hT, hR, hO, hm, hset, hlp, htr, hrc⟩
  have hz : RaiseHere c b' := hz0.mono ((t_checks (cg + 1)).2.2.1 _ _ _ _ _ hc)
  have hrun0 : Run p A { s with fuel := s.fuel - 1 } ty c cs fr frs :=
    ⟨⟨hrun.1.1, hrun.1.2.1, hrun.1.2.2.1, hrun.1.2.2.2.1, FramesOK_congr (s := s)
      (s' := { s with fuel := s.fuel - 1 }) (sameLev_of rfl rfl) _ _ _ hrun.1.2.2.2.2⟩,
      hrun.2.1, hrun.2.2.1, hrun.2.2.2⟩
  have hbody : SRes { s with fuel := s.fuel - 1 } ty c cs fr frs Rt false b' env'
      (stBody g st { s with fuel := s.fuel - 1 }) := by
    cases st with
    | define sid x t e => exact body_define hX hrun0 hne hE ht hc hgb hT hz
    | set sid x e => exact body_set hW hX hrun0 hE ht hc hgb hT hz
    | ins sid x e => exact body_ins hX hrun0 hE ht hc hgb hT hz
    | seti sid x e => exact body_seti hX hrun0 hE ht hc hgb hT hz
    | insitem sid x e => exact body_insitem hX hrun0 hE ht hc hgb hT hz
    | rabbit sid body => exact body_rabbit hW hB hrun0 hE ht hc hk
    | ite sid yes no => exact body_ite hW hB hrun0 hE ht hc hk
    | ret sid e => exact body_ret hW hX hrun0 hE ht hc hgb hT hR hO hz
    | use sid x => exact body_use hrun0 hE ht hc
    | calls sid f args => exact body_calls hC hrun0 hE ht hc hgb hT hz
    | setf sid x e => exact body_setf hX hrun0 hE ht hc hgb hT hz
    | insf sid x e => exact body_insf hX hrun0 hE ht hc hgb hT hz
    | setin sid x e => exact body_setin hX hrun0 hE ht hc hgb hT hz
    | callm sid f args => 
      have hone := (one_checks p.funcs Rt c.O c.meth (cg + 1)).2.2.1 lp tr c.env Γ _ Γ' b env' b' hm hO hrc hE
        (by rw [hgb.2.1]; exact hW.noEmpty) hgb.1 ht hset hc
      have henv := (env_checks p.funcs Rt lp tr (cg + 1)).2.2 c.env Γ _ Γ' b env' b' hE
        (by rw [hgb.2.1]; exact hW.noEmpty) hgb.1 ht hc
      exact body_callm hW hC hrun0 hE ht hc hgb hT hO hm hone.1 henv.2
    | loop sid body => exact body_loop hW hL hrun0 hE ht hc hk
    | each sid row key whole x body => exact body_each hW hH hrun0 hE ht hc hk
    | stop sid => exact body_stop hrun0 ht hc hk
    | skip sid => exact body_skip hrun0 ht hc hk
    | raise sid => exact body_raise hrun0 hc hz
    | tryx sid m body handler sup => exact body_tryx hW hB hrun0 hE ht hc hk
    | fail sid => exact body_fail hrun0 ht hc hk
    | tryf sid body handler => exact body_tryf hW hB hrun0 hE ht hc hk
    | deflam sid x caps body => exact body_deflam hW hrun0 hne hE ht hc hgb hT
    | retlam sid caps body => exact body_retlam hW hrun0 hE ht hc hgb hT hR hO
    | callf sid f x => exact body_callf hF hrun0 hE ht hc hT hz
    | usef sid f => exact body_usef hF hrun0 hE ht hc hT hz
    | useg sid f => exact body_useg hF hrun0 hE ht hc hT hz
    | callsoff sid f args => exact body_callsoff hC hrun0 hE ht hc hgb hT hz
    | put sid x k e => exact body_put hX hrun0 hE ht hc hgb hT hz
    | task sid body x t => exact body_task hB hrun0 hne hE ht hc hgb hz
    | putf sid x k e => exact body_putf hX hrun0 hE ht hc hgb hT hz
    | putt sid x key e => exact body_putt hX hrun0 hE ht hc hgb hT hz
    | remk sid x k => exact body_remk hrun0 hE ht hc
    | remt sid x key => exact body_remt hX hrun0 hE ht hc hgb hT hz
    | insx sid x e => exact body_insx hX hrun0 hE ht hc hgb hT hz
    | setix sid x e => exact body_setix hX hrun0 hE ht hc hgb hT hz
    | setx sid x e => exact body_setx hX hrun0 hE ht hc hgb hT hz
    | failoff sid => exact body_failoff hrun0 hc
    | usefs sid x => exact body_usefs hFs hrun0 hE ht hc hz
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
