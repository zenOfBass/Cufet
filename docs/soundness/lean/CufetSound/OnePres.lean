import CufetSound.EnvPres
/-
A method's receiver, as the checker sees it: `one` is a box of slot 0 throughout the method's body,
and while the method has not set its receiver (B16), its region stays `param(0)`. So when the
summary says it never sets it, what the method leaves in `one` leads only where its caller's box
did.
-/
namespace Cufet

variable [Cert]

def OneOK (meth O : Bool) (env : Env) : Prop :=
  meth = true → env.types.lookup "one" = some .B ∧ env.slot.lookup "one" = some 0 ∧
    (O = false → env.region.lookup "one" = some (.A 0))

omit [Cert] in
theorem markOne_one {b b' : BSt} (h : markOne "one" b = .ok ((), b')) (hm : b.method = true) :
    b'.setone = true := by
  rcases markOne_ok h with e | ⟨_, _, e⟩
  · unfold markOne at h
    obtain ⟨s, b1, h1, h2⟩ := bind_ok h
    rw [get_run] at h1; cases h1
    simp only [hm, Bool.and_true, beq_self_eq_true, ↓reduceIte] at h2
    have e2 : (modify fun s : BSt => { s with setone := true } : CM Unit) b = .ok ((), { b with setone := true }) := rfl
    rw [e2] at h2; cases h2; rfl
  · subst e; rfl

omit [Cert] in
theorem checkRecv_one {env : Env} {b b' : BSt} (h : checkRecv env "one" b = .ok ((), b'))
    (hm : b.method = true) (hs : env.slot.lookup "one" = some 0) : b'.setone = true := by
  rcases checkRecv_ok h with ⟨_, _, _, e⟩ | ⟨hs', _⟩
  · subst e; rfl
  · rw [hs] at hs'
    have hd : env.d = 0 := (Option.some.inj hs').symm
    unfold checkRecv at h
    obtain ⟨s, b1, h1, h2⟩ := bind_ok h
    rw [get_run] at h1; cases h1
    simp only [hm, hd, beq_self_eq_true, Bool.and_self, ↓reduceIte] at h2
    have e2 : (modify fun s : BSt => { s with setone := true } : CM Unit) b = .ok ((), { b with setone := true }) := rfl
    rw [e2] at h2; cases h2; rfl

omit [Cert] in
theorem oneOK_same {meth O : Bool} {env env' : Env}
    (ht : env'.types.lookup "one" = env.types.lookup "one") (hs : env'.slot.lookup "one" = env.slot.lookup "one")
    (hr : env'.region.lookup "one" = env.region.lookup "one") (h : OneOK meth O env) : OneOK meth O env' := by
  intro hm
  obtain ⟨a, b, c⟩ := h hm
  exact ⟨by rw [ht]; exact a, by rw [hs]; exact b, fun hO => by rw [hr]; exact c hO⟩

omit [Cert] in
/-- A name other than `one` given a region: `one` is as it was. -/
theorem oneOK_setEnv {meth O : Bool} {env : Env} {x : String} {r : Option Reg} (hx : x ≠ "one")
    (h : OneOK meth O env) : OneOK meth O (setEnv env x r) := by
  have hne : "one" ≠ x := fun e => hx e.symm
  apply oneOK_same _ _ _ h
  · cases r <;> rfl
  · cases r <;> rfl
  · exact region_setEnv env x "one" r hne

omit [Cert] in
/-- `one` set, once the method has set its receiver: only its type and slot matter any more. -/
theorem oneOK_setone {meth O : Bool} {env : Env} {x : String} {r : Option Reg} (hO : O = true)
    (h : OneOK meth O env) : OneOK meth O (setEnv env x r) := by
  intro hm
  obtain ⟨a, b, _⟩ := h hm
  refine ⟨by cases r <;> exact a, by cases r <;> exact b, fun h' => by rw [hO] at h'; cases h'⟩

omit [Cert] in
theorem oneOK_define {m O : Bool} {env : Env} {Γ : Ctx} {x : String} {t : Ty} {r : Option Reg}
    (hE : EnvOK env Γ) (hx : Γ.lookup x = none) (hO : OneOK m O env) : OneOK m O (defEnv env x t r) := by
  have hxt : env.types.lookup x = none := by rw [← hE.1 x]; exact hx
  intro hm
  obtain ⟨a, b2, c⟩ := hO hm
  have hne : "one" ≠ x := by intro e; rw [← e, a] at hxt; cases hxt
  refine ⟨?_, ?_, fun hO' => ?_⟩
  · have : (defEnv env x t r).types = put env.types x t := by cases r <;> rfl
    rw [this, lookup_put]; simp only [hne, ↓reduceIte]; exact a
  · have : (defEnv env x t r).slot = put env.slot x env.d := by cases r <;> rfl
    rw [this, lookup_put]; simp only [hne, ↓reduceIte]; exact b2
  · rw [region_defEnv env x "one" t r hne]; exact c hO'

/-- The statements with no statements in them that record nothing. -/
def plain : Stmt → Bool
  | .rabbit .. | .ite .. | .loop .. | .each .. | .tryf .. | .stop _ | .skip _ | .fail _ | .tryx .. => false
  | _ => true

omit [Cert] in
theorem n_plain (g : Nat) (env : Env) : ∀ st, plain st = true → (∀ sid f args, st ≠ .callm sid f args) →
    NearM env.region (checkStmt (g + 1) env st) := by
  intro st hp hcm
  unfold checkStmt
  cases st with
  | define sid x t e =>
    exact NearM.bind (n_regionE env e) (fun _ => QuietM.near (QuietM.pure _))
  | set sid x e =>
    apply NearM.bind (n_regionE env e)
    intro r
    split
    · split
      · split
        · exact QuietM.near (QuietM.reject)
        · exact QuietM.near (QuietM.pure _)
      · exact QuietM.near (QuietM.reject)
    · exact QuietM.near (QuietM.pure _)
  | ins sid x e =>
    show NearM env.region (match env.region.lookup x with
      | some t => do storeInto env sid (some t) e; pure env
      | none => pure env)
    split
    · exact NearM.bind (n_storeInto _ _ _ _) (fun _ => QuietM.near (QuietM.pure _))
    · exact QuietM.near (QuietM.pure _)
  | seti sid x e =>
    show NearM env.region (match env.region.lookup x with
      | some t => do storeInto env sid (some t) e; pure env
      | none => pure env)
    split
    · exact NearM.bind (n_storeInto _ _ _ _) (fun _ => QuietM.near (QuietM.pure _))
    · exact QuietM.near (QuietM.pure _)
  | put sid x k e =>
    show NearM env.region (match env.region.lookup x with
      | some t => do storeInto env sid (some t) e; pure env
      | none => pure env)
    split
    · exact NearM.bind (n_storeInto _ _ _ _) (fun _ => QuietM.near (QuietM.pure _))
    · exact QuietM.near (QuietM.pure _)
  | insitem sid x e =>
    apply NearM.bind (n_regionE env (.item x))
    intro t
    exact NearM.bind (n_storeInto _ _ _ _) (fun _ => QuietM.near (QuietM.pure _))
  | ret sid e =>
    apply NearM.bind (n_regionE env e)
    intro r
    split
    · exact NearM.bind (QuietM.near (q_letGo _)) (fun _ => NearM.bind (QuietM.near (q_ret _)) (fun _ => QuietM.near (QuietM.pure _)))
    · exact QuietM.near (QuietM.pure _)
  | use sid x => exact QuietM.near (QuietM.pure _)
  | calls sid f args =>
    exact NearM.bind (QuietM.near (q_callB env f args)) (fun _ => NearM.bind (n_mayFail env f) (fun _ => QuietM.near (QuietM.pure _)))
  | callsoff sid f args =>
    exact NearM.bind (QuietM.near (q_callB env f args)) (fun _ => NearM.bind (QuietM.near q_mayPass) (fun _ => QuietM.near (QuietM.pure _)))
  | task sid body x t => exact NearM.bind (QuietM.near (q_checkTask g env body)) (fun _ => QuietM.near (QuietM.pure _))
  | putt sid x key e =>
    refine NearM.bind (n_regionE env key) (fun kr => ?_)
    show NearM env.region (match env.region.lookup x with
      | some t => do
        storeInto env sid (some t) e
        setCopy sid (match t with
          | .E k => if (kr.map Reg.ub).getD 0 > k then some (.depth k) else none
          | _ => some .home)
        pure env
      | none => reject)
    split
    · exact NearM.bind (n_storeInto _ _ _ _) (fun _ => NearM.bind (QuietM.near (q_setCopy _ _)) (fun _ => QuietM.near (QuietM.pure _)))
    · exact QuietM.near QuietM.reject
  | remk sid x k => exact QuietM.near (QuietM.pure _)
  | remt sid x key => exact NearM.bind (n_regionE env key) (fun _ => QuietM.near (QuietM.pure _))
  | insx sid x e | setix sid x e => exact NearM.bind (n_storeText env _ _ e) (fun _ => QuietM.near (QuietM.pure _))
  | setx sid x e => exact n_setText env _ x e
  | failoff sid => exact NearM.bind (QuietM.near q_mayPass) (fun _ => QuietM.near (QuietM.pure _))
  | setf sid x e | setin sid x e =>
    exact NearM.bind (n_setField env x e) (fun _ => NearM.bind (QuietM.near (q_markOne x)) (fun _ => QuietM.near (QuietM.pure _)))
  | insf sid x e =>
    show NearM env.region (match env.region.lookup x with
      | some t => do storeInto env sid (some t) e; pure env
      | none => pure env)
    split
    · exact NearM.bind (n_storeInto _ _ _ _) (fun _ => QuietM.near (QuietM.pure _))
    · exact QuietM.near (QuietM.pure _)
  | putf sid x k e =>
    show NearM env.region (match env.region.lookup x with
      | some t => do storeInto env sid (some t) e; pure env
      | none => pure env)
    split
    · exact NearM.bind (n_storeInto _ _ _ _) (fun _ => QuietM.near (QuietM.pure _))
    · exact QuietM.near (QuietM.pure _)
  | callm sid f args => exact absurd rfl (hcm sid f args)
  | raise sid => exact QuietM.near (QuietM.pure _)
  | tryx sid m body handler sup => cases hp
  | deflam sid x caps body => exact NearM.bind (QuietM.near (q_checkLam g caps body)) (fun _ => NearM.bind (QuietM.near (q_lamDeep env caps _)) (fun _ => QuietM.near (QuietM.pure _)))
  | retlam sid caps body =>
    exact NearM.bind (QuietM.near (q_checkLam g caps body)) (fun _ => NearM.bind (QuietM.near (q_lamDeep env caps _)) (fun _ =>
      NearM.bind (QuietM.near (q_letGo _)) (fun _ => NearM.bind (QuietM.near (q_ret _)) (fun _ => QuietM.near (QuietM.pure _)))))
  | callf sid f x => exact NearM.bind (QuietM.near (q_castB env _ _)) (fun _ => QuietM.near (QuietM.pure _))
  | usef sid f => exact NearM.bind (QuietM.near (q_castB env _ _)) (fun _ => QuietM.near (QuietM.pure _))
  | useg sid f => exact NearM.bind (QuietM.near (q_castB env _ _)) (fun _ => QuietM.near (QuietM.pure _))
  | usefs sid x =>
    refine NearM.bind (QuietM.near QuietM.get) (fun _ => ?_)
    split
    · exact QuietM.near (QuietM.reject)
    · exact QuietM.near (QuietM.pure _)
  | rabbit sid body => cases hp
  | ite sid yes no => cases hp
  | loop sid body => cases hp
  | each sid row key whole x body => cases hp
  | tryf sid body handler => cases hp
  | stop sid => cases hp
  | skip sid => cases hp
  | fail sid => cases hp

omit [Cert] in
theorem one_plain {fs : List Func} {Rt : Option Ty} {lp tr : Bool} {O : Bool} {cg : Nat} {env env' : Env}
    {Γ Γ' : Ctx} {st : Stmt} {b b' : BSt} (hp : plain st = true) (hO : OneOK b.method O env) (hE : EnvOK env Γ)
    (ht : typedStmt fs Rt lp tr Γ st = some Γ') (hset : b'.setone = true → O = true)
    (h : checkStmt (cg + 1) env st b = .ok (env', b')) : OneOK b.method O env' := by
  cases st with
  | define sid x t e =>
    obtain ⟨hx, _, _⟩ := typedStmt_define ht
    obtain ⟨r, _, e'⟩ := checkStmt_define h
    subst e'
    have hxt : env.types.lookup x = none := by rw [← hE.1 x]; exact hx
    intro hm
    obtain ⟨a, b2, c⟩ := hO hm
    have hne : "one" ≠ x := by intro e; rw [← e, a] at hxt; cases hxt
    refine ⟨?_, ?_, fun hO' => ?_⟩
    · have : (defEnv env x t r).types = put env.types x t := by cases r <;> rfl
      rw [this, lookup_put]; simp only [hne, ↓reduceIte]; exact a
    · have : (defEnv env x t r).slot = put env.slot x env.d := by cases r <;> rfl
      rw [this, lookup_put]; simp only [hne, ↓reduceIte]; exact b2
    · rw [region_defEnv env x "one" t r hne]; exact c hO'
  | set sid x e =>
    simp only [typedStmt] at ht
    split at ht
    · cases ht
    · rename_i hx
      obtain ⟨r, _, e', _⟩ := checkStmt_set h
      subst e'
      exact oneOK_setEnv (by intro e; apply hx; simp [e]) hO
  | setf sid x e =>
    obtain ⟨r, b1, hr, e', _, hmk⟩ := checkStmt_setf h
    subst e'
    by_cases hx : x = "one"
    · subst hx
      by_cases hm : b.method = true
      · have g1 := g_regionE env e b r b1 hr
        have := markOne_one hmk (by rw [g1.2.2.2.2.2.1.1]; exact hm)
        exact oneOK_setone (hset this) hO
      · intro hm'; exact absurd hm' hm
    · exact oneOK_setEnv hx hO
  | setin sid x e =>
    obtain ⟨r, b1, hr, e', _, hmk⟩ := checkStmt_setin h
    subst e'
    by_cases hx : x = "one"
    · subst hx
      by_cases hm : b.method = true
      · have g1 := g_regionE env e b r b1 hr
        have := markOne_one hmk (by rw [g1.2.2.2.2.2.1.1]; exact hm)
        exact oneOK_setone (hset this) hO
      · intro hm'; exact absurd hm' hm
    · exact oneOK_setEnv hx hO
  | callm sid f args =>
    obtain ⟨bc, hc, eb⟩ := checkStmt_callm h
    obtain ⟨fn, sm, _, _, bh, b1, h0, h1, h2⟩ := callMB_ok hc
    have g2 : Grows b1 b' := (g_checkMut env' args _ b1 () bc h2).trans
      (by rw [eb]; exact g_recordRaise _ _ _ _ (recordRaise_run _ _))
    cases hs : sm.setone with
    | false =>
      rw [hs] at h1; simp only [Bool.false_eq_true, ↓reduceIte] at h1
      rw [pure_run] at h1; cases h1; exact hO
    | true =>
      rw [hs] at h1; simp only [↓reduceIte] at h1
      obtain ⟨recv, _, _, e', hcr⟩ := setOne_ok h1
      subst e'
      by_cases hx : recv = "one"
      · subst hx
        by_cases hm : b.method = true
        · have := checkRecv_one hcr ((g_handOver _ _ _ _ _ _ _ _ h0).2.2.2.2.2.1.1.trans hm) (hO hm).2.1
          exact oneOK_setone (r := some (.M env.d)) (hset (g2.2.2.2.2.2.1.2 this)) hO
        · intro hm'; exact absurd hm' hm
      · exact oneOK_setEnv (r := some (.M env.d)) hx hO
  | ins sid x e => obtain ⟨e', _⟩ := checkStmt_ins h; subst e'; exact hO
  | seti sid x e => obtain ⟨e', _⟩ := checkStmt_seti h; subst e'; exact hO
  | insf sid x e => obtain ⟨e', _⟩ := checkStmt_insf h; subst e'; exact hO
  | insitem sid x e => obtain ⟨_, _, _, _, e'⟩ := checkStmt_insitem h; subst e'; exact hO
  | ret sid e => obtain ⟨_, _, _, e', _⟩ := checkStmt_ret h; subst e'; exact hO
  | use sid x => obtain ⟨e', _⟩ := checkStmt_use h; subst e'; exact hO
  | calls sid f args => obtain ⟨_, _, _, _, e'⟩ := checkStmt_calls h; subst e'; exact hO
  | callsoff sid f args => obtain ⟨_, _, _, _, e'⟩ := checkStmt_callsoff h; subst e'; exact hO
  | putf sid x k e => obtain ⟨e', _⟩ := checkStmt_putf h; subst e'; exact hO
  | put sid x k e => obtain ⟨e', _⟩ := checkStmt_put h; subst e'; exact hO
  | task sid body x t =>
    obtain ⟨hx, _⟩ := typedStmt_task ht
    obtain ⟨_, e'⟩ := checkStmt_task h
    subst e'
    exact oneOK_define hE hx hO
  | putt sid x key e => obtain ⟨_, _, _, _, _, _, _, _, e'⟩ := checkStmt_putt h; subst e'; exact hO
  | remk sid x k => obtain ⟨e', _⟩ := checkStmt_remk h; subst e'; exact hO
  | remt sid x key => obtain ⟨_, _, e'⟩ := checkStmt_remt h; subst e'; exact hO
  | insx sid x e => obtain ⟨_, e'⟩ := checkStmt_insx h; subst e'; exact hO
  | setix sid x e => obtain ⟨_, e'⟩ := checkStmt_setix h; subst e'; exact hO
  | setx sid x e =>
    -- `one` is a box, so it is not the text this sets
    obtain ⟨hΓx, _, _⟩ := typedStmt_setx ht
    obtain ⟨_, _, _, _, _, _, _, hc⟩ := setText_ok (checkStmt_setx h)
    by_cases hm : b.method = true
    · have hx : x ≠ "one" := by
        intro e; subst e
        have := (hO hm).1; rw [← hE.1 "one", hΓx] at this; cases this
      rcases hc with ⟨_, e', _⟩ | ⟨_, e', _⟩ <;> subst e' <;> exact oneOK_setEnv hx hO
    · intro hm'; exact absurd hm' hm
  | failoff sid => obtain ⟨_, _, _, e'⟩ := checkStmt_failoff h; subst e'; exact hO
  | deflam sid x caps body =>
    obtain ⟨hx, _, _, _⟩ := typedStmt_deflam ht
    obtain ⟨T, _, _, _, e'⟩ := checkStmt_deflam h
    subst e'
    exact oneOK_define hE hx hO
  | retlam sid caps body => obtain ⟨_, _, _, _, _, _, e', _⟩ := checkStmt_retlam h; subst e'; exact hO
  | callf sid f x => obtain ⟨_, e'⟩ := checkStmt_callf h; subst e'; exact hO
  | usef sid f => obtain ⟨_, e'⟩ := checkStmt_usef h; subst e'; exact hO
  | useg sid f => obtain ⟨_, e'⟩ := checkStmt_useg h; subst e'; exact hO
  | usefs sid x => obtain ⟨e', _⟩ := checkStmt_usefs h; subst e'; exact hO
  | raise sid => obtain ⟨e', _⟩ := checkStmt_raise h; subst e'; exact hO
  | tryx sid m body handler sup => cases hp
  | rabbit sid body => cases hp
  | ite sid yes no => cases hp
  | loop sid body => cases hp
  | each sid row key whole x body => cases hp
  | tryf sid body handler => cases hp
  | stop sid => cases hp
  | skip sid => cases hp
  | fail sid => cases hp

/-- The regions recorded at a `Stop`, a `Skip` or a point that may fail say the same of `one`. -/
def RecOK (m O : Bool) (b : BSt) : Prop :=
  m = true → O = false →
    (∀ p, p ∈ b.loops → ∀ R, R ∈ p.1 ∨ R ∈ p.2 → R.lookup "one" = some (.A 0)) ∧
    (∀ pts, pts ∈ b.tries → ∀ R, R ∈ pts → R.lookup "one" = some (.A 0)) ∧
    (∀ pts, pts ∈ b.xtries → ∀ R, R ∈ pts → R.lookup "one" = some (.A 0))

omit [Cert] in
theorem RecOK.near {m O : Bool} {R : RegMap} {b b' : BSt} (hn : Near R b b')
    (hR : m = true → O = false → R.lookup "one" = some (.A 0)) (h : RecOK m O b) : RecOK m O b' := by
  intro hm hO
  obtain ⟨h1, h2, _, hx⟩ := hn
  obtain ⟨h3, h4, h5⟩ := h hm hO
  refine ⟨by rw [h1]; exact h3, ?_, by rw [hx]; exact h5⟩
  revert h2 h4
  cases b.tries <;> cases b'.tries <;> intro h2 h4 pts hp X hX
  · cases hp
  · exact h2.elim
  · exact h2.elim
  · rcases List.mem_cons.mp hp with e | e
    · subst e
      rcases h2.2.2 X hX with h | h
      · exact h4 _ List.mem_cons_self X h
      · rw [h]; exact hR hm hO
    · exact h4 pts (by rw [← h2.1]; exact List.mem_cons_of_mem _ e) X hX

omit [Cert] in
theorem RecOK.recd {m O : Bool} {R : RegMap} {b : BSt} (h : RecOK m O b)
    (hR : m = true → O = false → R.lookup "one" = some (.A 0)) : RecOK m O (recd R b) := by
  intro hm hO
  obtain ⟨h3, h4, h5⟩ := h hm hO
  refine ⟨h3, h4, ?_⟩
  intro p hp X hX
  simp only [Cufet.recd] at hp
  cases hl : b.xtries with
  | nil => rw [hl] at hp; cases hp
  | cons q rest =>
    rw [hl] at hp h5
    rcases List.mem_cons.mp hp with e | e
    · subst e
      rcases List.mem_append.mp hX with hX | hX
      · exact h5 q List.mem_cons_self X hX
      · simp at hX; subst hX; exact hR hm hO
    · exact h5 p (List.mem_cons_of_mem _ e) X hX

omit [Cert] in
theorem joined_one {a b : RegMap} (ha : a.lookup "one" = some (.A 0)) (hb : b.lookup "one" = some (.A 0)) :
    (joined a b).lookup "one" = some (.A 0) := by
  rw [joined_lookup, ha, hb]; simp [joinR]

omit [Cert] in
theorem foldl_one : ∀ (l : List RegMap) (a : RegMap), a.lookup "one" = some (.A 0) →
    (∀ R, R ∈ l → R.lookup "one" = some (.A 0)) → (l.foldl joined a).lookup "one" = some (.A 0)
  | [], _, ha, _ => ha
  | R :: l, _, ha, hl => foldl_one l _ (joined_one ha (hl R List.mem_cons_self))
      (fun R' h => hl R' (List.mem_cons_of_mem _ h))

omit [Cert] in
theorem joinR_A {a b : Reg} {i : Nat} (h : joinR a b = .A i) : a = .A i := by
  unfold joinR at h
  split at h
  · exact h
  · rename_i e
    have flat : joinP a b ≠ .A i := by
      unfold joinP; rw [ite_eq_right e]
      split <;> intro h' <;> cases h'
    split at h
    · cases h
    · cases h
    · cases h
    · exact absurd h flat

omit [Cert] in
/-- A join is `param(0)` only where both sides were. -/
theorem joined_one_inv {a b : RegMap} (h : (joined a b).lookup "one" = some (.A 0)) :
    a.lookup "one" = some (.A 0) := by
  rw [joined_lookup] at h
  cases ha : a.lookup "one" with
  | none => rw [ha] at h; cases h
  | some r =>
    rw [ha] at h
    simp only [Option.map_some, Option.some.injEq] at h
    rw [joinR_A h]

omit [Cert] in
theorem foldl_one_inv : ∀ (l : List RegMap) (a : RegMap), (l.foldl joined a).lookup "one" = some (.A 0) →
    a.lookup "one" = some (.A 0)
  | [], _, h => h
  | _ :: l, _, h => joined_one_inv (foldl_one_inv l _ h)

omit [Cert] in
theorem oneOK_region {m O : Bool} {env : Env} {X : RegMap} (h : OneOK m O env)
    (hX : m = true → O = false → X.lookup "one" = some (.A 0)) : OneOK m O { env with region := X } := by
  intro hm; obtain ⟨a, b, _⟩ := h hm; exact ⟨a, b, hX hm⟩

/-- What a loop's row adds to the typing context: each of its names, not there yet, with a region. -/
def RowOK (Γ Γb : Ctx) : List (String × Ty × Option Reg) → Prop
  | [] => Γb = Γ
  | (x, t, r) :: rest => Γ.lookup x = none ∧ r.isSome ∧ RowOK ((x, t) :: Γ) Γb rest

omit [Cert] in
theorem withRow_cons (env : Env) (x : String) (t : Ty) (r : Option Reg) (rest : List (String × Ty × Option Reg)) :
    withRow env ((x, t, r) :: rest) = withRow (defEnv env x t r) rest := by cases r <;> rfl

omit [Cert] in
theorem withRow_ok {m O : Bool} {Γb : Ctx} : ∀ {rows : List (String × Ty × Option Reg)} {env : Env} {Γ : Ctx},
    EnvOK env Γ → OneOK m O env → RowOK Γ Γb rows →
    EnvOK (withRow env rows) Γb ∧ OneOK m O (withRow env rows) ∧ Stable env (withRow env rows)
  | [], _, _, hE, hO, hr => by have e : Γb = _ := hr; subst e; exact ⟨hE, hO, Stable.refl _⟩
  | (x, t, r) :: rest, env, Γ, hE, hO, hr => by
    obtain ⟨hx, hs, hr⟩ := hr
    rw [withRow_cons]
    obtain ⟨h1, h2⟩ := envOK_define (t := t) hE hx hs
    obtain ⟨a, b, c⟩ := withRow_ok h1 (oneOK_define (t := t) (r := r) hE hx hO) hr
    exact ⟨a, b, h2.trans c⟩

omit [Cert] in
theorem rowOK_of {Γ : Ctx} {row : String} {t : Ty} {key : Option String} {r : Option Reg} (hr : r.isSome)
    (h1 : Γ.lookup row = none) (h2 : ∀ k, key = some k → Γ.lookup k = none ∧ k ≠ row) :
    RowOK Γ (rowCtx row t key Γ) (rowsOf row t key r) := by
  cases key with
  | none => exact ⟨h1, by simpa using hr, rfl⟩
  | some k =>
    obtain ⟨h3, h4⟩ := h2 k rfl
    refine ⟨h1, by simpa using hr, ?_, by simpa using hr, rfl⟩
    rw [lookup_cons]; simp only [h4, ↓reduceIte]; exact h3

theorem one_checks (fs : List Func) (Rt : Option Ty) (O m : Bool) : ∀ cg : Nat,
    (∀ lp tr env Γ body b env' b', b.method = m → OneOK m O env → RecOK m O b → EnvOK env Γ →
      NoEmptyB b.summaries → b.funcs = fs → typedStmts fs Rt lp tr Γ body = true →
      (b'.setone = true → O = true) → checkBody cg env body b = .ok (env', b') → OneOK m O env' ∧ RecOK m O b') ∧
    (∀ lp tr env Γ body b env' b', b.method = m → OneOK m O env → RecOK m O b → EnvOK env Γ →
      NoEmptyB b.summaries → b.funcs = fs → typedStmts fs Rt lp tr Γ body = true →
      (b'.setone = true → O = true) → checkStmts cg env body b = .ok (env', b') → OneOK m O env' ∧ RecOK m O b') ∧
    (∀ lp tr env Γ st Γ' b env' b', b.method = m → OneOK m O env → RecOK m O b → EnvOK env Γ →
      NoEmptyB b.summaries → b.funcs = fs → typedStmt fs Rt lp tr Γ st = some Γ' →
      (b'.setone = true → O = true) → checkStmt cg env st b = .ok (env', b') → OneOK m O env' ∧ RecOK m O b') ∧
    (∀ n lp tr env head body row Γ Γb b env' b', b.method = m → OneOK m O { env with region := head } →
      RecOK m O b → EnvOK { env with region := head } Γ → RowOK Γ Γb row →
      NoEmptyB b.summaries → b.funcs = fs → typedStmts fs Rt lp tr Γb body = true →
      (b'.setone = true → O = true) → loopIter cg n env head body row b = .ok (env', b') →
      OneOK m O env' ∧ RecOK m O b')
  | 0 => ⟨fun _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ h => (checkBody_zero h).elim,
          fun _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ h => (checkStmts_zero h).elim,
          fun _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ h => (checkStmt_zero h).elim,
          fun _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ _ h => by unfold loopIter at h; exact (reject_ok h).elim⟩
  | cg + 1 => by
    obtain ⟨IB, IS, IT, IL⟩ := one_checks fs Rt O m cg
    refine ⟨?_, ?_, ?_, ?_⟩
    · intro lp tr env Γ body b env' b' hme hO hRc hE hS hf ht hset h
      obtain ⟨after, h1, e⟩ := checkBody_ok h
      subst e
      obtain ⟨ha, hr⟩ := IS lp tr env Γ body b after b' hme hO hRc hE hS hf ht hset h1
      refine ⟨?_, hr⟩
      intro hm
      obtain ⟨a, b2, c⟩ := hO hm
      obtain ⟨a', b2', c'⟩ := ha hm
      have hk : (env.slot.lookup "one").isSome := by rw [b2]; rfl
      refine ⟨?_, ?_, fun hO' => ?_⟩
      · simp only [dropNew, lookup_keep, hk, ↓reduceIte]; exact a'
      · simp only [dropNew, lookup_keep, hk, ↓reduceIte]; exact b2'
      · simp only [dropNew, lookup_keep, hk, ↓reduceIte]; exact c' hO'
    · intro lp tr env Γ body b env' b' hme hO hRc hE hS hf ht hset h
      cases body with
      | nil => obtain ⟨e, e2⟩ := checkStmts_nil h; subst e; subst e2; exact ⟨hO, hRc.recd (fun hm => (hO hm).2.2)⟩
      | cons st rest =>
        obtain ⟨e1, b1, h1, h2⟩ := checkStmts_cons h
        have hRc0 : RecOK m O (recd env.region b) := hRc.recd (fun hm => (hO hm).2.2)
        simp only [typedStmts] at ht
        cases hst : typedStmt fs Rt lp tr Γ st with
        | none => rw [hst] at ht; cases ht
        | some Γ1 =>
          rw [hst] at ht
          have hg := (g_checks cg).2.2.1 env st _ e1 b1 h1
          have hg2 := (g_checks cg).2.1 e1 rest b1 env' b' h2
          obtain ⟨hO1, hR1⟩ := IT lp tr env Γ st Γ1 (recd env.region b) e1 b1 hme hO hRc0 hE hS hf hst (fun h => hset (hg2.2.2.2.2.2.1.2 h)) h1
          have hE1 := ((env_checks fs Rt lp tr cg).2.2 env Γ st Γ1 (recd env.region b) e1 b1 hE hS hf hst h1).1
          exact IS lp tr e1 Γ1 rest b1 env' b' (hg.2.2.2.2.2.1.1.trans hme) hO1 hR1 hE1 (by rw [hg.2.1]; exact hS)
            (by rw [hg.1]; exact hf) ht hset h2
    · intro lp tr env Γ st Γ' b env' b' hme hO hRc hE hS hf ht hset h
      by_cases hp : plain st = true
      · subst hme
        have hO' := one_plain hp hO hE ht hset h
        refine ⟨hO', ?_⟩
        by_cases hcm : ∃ sid f args, st = .callm sid f args
        · obtain ⟨sid, f, args, e⟩ := hcm
          subst e
          obtain ⟨b1, h1, e⟩ := checkStmt_callm h
          subst e
          exact (RecOK.near (QuietM.near (q_callMB env f args) _ _ _ h1) (fun hm => (hO hm).2.2) hRc).recd (fun hm => (hO' hm).2.2)
        · exact RecOK.near (n_plain cg env st hp (fun a b c e => hcm ⟨a, b, c, e⟩) _ _ _ h) (fun hm => (hO hm).2.2) hRc
      cases st with
      | rabbit sid body =>
        have htb : typedStmts fs Rt lp tr Γ body = true := by
          simp only [typedStmt] at ht; split at ht
          · assumption
          · cases ht
        obtain ⟨inner, h1, e'⟩ := checkStmt_rabbit h
        subst e'
        exact IB lp tr { env with d := env.d + 1 } Γ body b inner b' hme hO hRc (envOK_deeper hE) hS hf htb hset h1
      | ite sid yes no =>
        have hty : typedStmts fs Rt lp tr Γ yes = true ∧ typedStmts fs Rt lp tr Γ no = true := by
          simp only [typedStmt] at ht; split at ht
          · rename_i hc; simpa using hc
          · cases ht
        obtain ⟨l, r, b1, h1, h2, e'⟩ := checkStmt_ite h
        subst e'
        have g1 := (g_checks cg).1 env yes b l b1 h1
        have g2 := (g_checks cg).1 env no b1 r b' h2
        obtain ⟨hl, hR1⟩ := IB lp tr env Γ yes b l b1 hme hO hRc hE hS hf hty.1 (fun h => hset (g2.2.2.2.2.2.1.2 h)) h1
        obtain ⟨hr, hR2⟩ := IB lp tr env Γ no b1 r b' (g1.2.2.2.2.2.1.1.trans hme) hO hR1 hE (by rw [g1.2.1]; exact hS)
          (by rw [g1.1]; exact hf) hty.2 hset h2
        refine ⟨?_, hR2⟩
        intro hm
        obtain ⟨a, b2, c⟩ := hO hm
        refine ⟨a, b2, fun hO' => ?_⟩
        simp only [joinEnvs]
        rw [lookup_map_pair env.region (fun x v => (join (l.region.lookup x) (r.region.lookup x)).getD v) "one",
          c hO', (hl hm).2.2 hO', (hr hm).2.2 hO']
        simp [join, joinR]
      | stop sid | skip sid =>
        obtain ⟨u, b1, h1, h2⟩ := bind_ok h
        rw [pure_run] at h2; cases h2
        have e : ∀ st, recordLeave st env.region b = .ok ((), { b with loops := match b.loops with
          | (stops, skips) :: rest => (if st then (stops ++ [env.region], skips) else (stops, skips ++ [env.region])) :: rest
          | [] => [] }) := fun _ => rfl
        rw [e] at h1; cases h1
        refine ⟨hO, fun hm hO' => ⟨?_, (hRc hm hO').2⟩⟩
        have hold := (hRc hm hO').1
        have h1 := (hO hm).2.2 hO'
        intro p hp R hR
        cases hl : b.loops with
        | nil => rw [hl] at hp; cases hp
        | cons q rest =>
          rw [hl] at hp hold
          rcases List.mem_cons.mp hp with e | e
          · subst e
            have h2 : (R ∈ q.1 ∨ R ∈ q.2) ∨ R = env.region := by simp at hR; grind
            rcases h2 with h2 | h2
            · exact hold q List.mem_cons_self R h2
            · subst h2; exact h1
          · exact hold p (List.mem_cons_of_mem _ e) R hR
      | fail sid =>
        obtain ⟨u, b1, h1, h2⟩ := bind_ok h
        rw [pure_run] at h2; cases h2
        have e : recordFail env.region b = .ok ((), { b with tries := match b.tries with
          | pts :: rest => (pts ++ [env.region]) :: rest
          | [] => [] }) := rfl
        rw [e] at h1; cases h1
        refine ⟨hO, fun hm hO' => ⟨(hRc hm hO').1, ?_, (hRc hm hO').2.2⟩⟩
        have hold := (hRc hm hO').2.1
        have h1 := (hO hm).2.2 hO'
        intro p hp R hR
        cases hl : b.tries with
        | nil => rw [hl] at hp; cases hp
        | cons q rest =>
          rw [hl] at hp hold
          rcases List.mem_cons.mp hp with e | e
          · subst e
            rcases List.mem_append.mp hR with hR | hR
            · exact hold q List.mem_cons_self R hR
            · simp at hR; subst hR; exact h1
          · exact hold p (List.mem_cons_of_mem _ e) R hR
      | loop sid body =>
        have htb : typedStmts fs Rt true tr Γ body = true := by
          simp only [typedStmt] at ht; split at ht
          · assumption
          · cases ht
        exact IL 30 true tr env env.region body [] Γ Γ b env' b' hme hO hRc hE rfl hS hf htb hset h
      | each sid row key whole x body =>
        obtain ⟨t, tx, hx, hv, hl⟩ := checkStmt_each h
        obtain ⟨hΓ, h1, h2, h3, _⟩ := typedStmt_each (by rw [hE.1 x]; exact hx) hv ht
        have hr := hE.2.2.1 x (by rw [hx]; rfl)
        exact IL 30 true tr env env.region body _ Γ _ b env' b' hme hO hRc hE
          (rowOK_of hr h1 (fun k e => ⟨(h3 k e).1, (h3 k e).2.1⟩)) hS hf h2 hset hl
      | tryf sid body handler =>
        have hty : typedStmts fs Rt lp true Γ body = true ∧ typedStmts fs Rt lp tr Γ handler = true := by
          simp only [typedStmt] at ht; split at ht
          · rename_i hc; simpa using hc
          · cases ht
        obtain ⟨be, he, b1, pts, b2, b3, e1, h1, e2, e3, h2, e'⟩ := checkStmt_tryf h
        subst e'; subst e1
        have g1 := (g_checks cg).1 _ _ _ _ _ h1
        have g2 := (g_checks cg).1 _ _ _ _ _ h2
        have hR1 : RecOK m O { b with tries := [] :: b.tries } := fun hm hO' =>
          ⟨(hRc hm hO').1, fun p hp R hR => by
            rcases List.mem_cons.mp hp with e | e
            · subst e; cases hR
            · exact (hRc hm hO').2.1 p e R hR, (hRc hm hO').2.2⟩
        obtain ⟨hb, hR2⟩ := IB lp true env Γ body { b with tries := [] :: b.tries } be b2 hme hO hR1 hE hS hf hty.1
          (fun h => hset (g2.2.2.2.2.2.1.2 (by rw [e3]; exact h))) h1
        have hR3 : RecOK m O b3 := fun hm hO' => by
          rw [e3]
          exact ⟨(hR2 hm hO').1, fun p hp R hR => (hR2 hm hO').2.1 p (by rw [e2]; exact List.mem_cons_of_mem _ hp) R hR,
            (hR2 hm hO').2.2⟩
        have hpts : m = true → O = false → (pts.foldl joined env.region).lookup "one" = some (.A 0) := fun hm hO' =>
          foldl_one _ _ ((hO hm).2.2 hO') (fun R hR => (hR2 hm hO').2.1 pts (by rw [e2]; exact List.mem_cons_self) R hR)
        obtain ⟨hh, hR4⟩ := IB lp tr { env with region := pts.foldl joined env.region } Γ handler b3 he b'
          (by rw [e3]; exact g1.2.2.2.2.2.1.1.trans hme) (oneOK_region hO hpts) hR3 (envOK_region hE (keys_foldl _ _)).1
          (by rw [e3]; show NoEmptyB b2.summaries; rw [g1.2.1]; exact hS)
          (by rw [e3]; exact g1.1.trans hf) hty.2 hset h2
        refine ⟨?_, hR4⟩
        intro hm
        obtain ⟨a, b2, c⟩ := hO hm
        refine ⟨a, b2, fun hO' => ?_⟩
        rw [tryEnd_lookup, c hO', (hb hm).2.2 hO', (hh hm).2.2 hO']
        simp [joinR]
      | tryx sid mm body handler sup =>
        have hty : Γ.lookup mm = none ∧ typedStmts fs Rt lp tr Γ body = true ∧ typedStmts fs Rt lp tr ((mm, .X) :: Γ) handler = true := by
          simp only [typedStmt] at ht; split at ht
          · rename_i hc; simp only [Bool.and_eq_true, Option.isNone_iff_eq_none] at hc; exact ⟨hc.1.1, hc.1.2, hc.2⟩
          · cases ht
        obtain ⟨be, he, b1, pts, b2, b3, e1, h1, e2, e3, h2, e'⟩ := checkStmt_tryx h
        subst e'; subst e1
        have g1 := (g_checks cg).1 _ _ _ _ _ h1
        have g2 := (g_checks cg).1 _ _ _ _ _ h2
        have hR1 : RecOK m O { b with xtries := [] :: b.xtries } := fun hm hO' =>
          ⟨(hRc hm hO').1, (hRc hm hO').2.1, fun p hp R hR => by
            rcases List.mem_cons.mp hp with e | e
            · subst e; cases hR
            · exact (hRc hm hO').2.2 p e R hR⟩
        obtain ⟨hb, hR2⟩ := IB lp tr env Γ body { b with xtries := [] :: b.xtries } be b2 hme hO hR1 hE hS hf hty.2.1
          (fun h => hset (g2.2.2.2.2.2.1.2 (by rw [e3]; exact h))) h1
        have hR3 : RecOK m O b3 := fun hm hO' => by
          rw [e3]
          exact ⟨(hR2 hm hO').1, (hR2 hm hO').2.1,
            fun p hp R hR => (hR2 hm hO').2.2 p (by rw [e2]; exact List.mem_cons_of_mem _ hp) R hR⟩
        have hpts : m = true → O = false → (pts.foldl joined env.region).lookup "one" = some (.A 0) := fun hm hO' =>
          foldl_one _ _ ((hO hm).2.2 hO') (fun R hR => (hR2 hm hO').2.2 pts (by rw [e2]; exact List.mem_cons_self) R hR)
        obtain ⟨hEr, hOr, _⟩ := withRow_ok (Γb := (mm, .X) :: Γ) (envOK_region hE (keys_foldl pts env.region)).1 (oneOK_region hO hpts)
          (rows := [(mm, .X, some (.E env.d))]) ⟨hty.1, rfl, rfl⟩
        obtain ⟨hh, hR4⟩ := IB lp tr _ _ handler b3 he b'
          (by rw [e3]; exact g1.2.2.2.2.2.1.1.trans hme) hOr hR3 hEr
          (by rw [e3]; show NoEmptyB b2.summaries; rw [g1.2.1]; exact hS)
          (by rw [e3]; exact g1.1.trans hf) hty.2.2 hset h2
        refine ⟨?_, hR4⟩
        intro hm
        obtain ⟨a, b2, c⟩ := hO hm
        cases sup
        · refine ⟨a, b2, fun hO' => ?_⟩
          show (tryBody env be).region.lookup "one" = _
          rw [tryBody_lookup, c hO', (hb hm).2.2 hO']; rfl
        · refine ⟨a, b2, fun hO' => ?_⟩
          show (tryEnd env be he).region.lookup "one" = _
          rw [tryEnd_lookup, c hO', (hb hm).2.2 hO', (hh hm).2.2 hO']
          simp [joinR]
      | _ => exact absurd rfl hp
    · intro n lp tr env head body row Γ Γb b env' b' hme hO hRc hE hrow hS hf ht hset h
      cases n with
      | zero => unfold loopIter at h; exact (reject_ok h).elim
      | succ n =>
        unfold loopIter at h
        obtain ⟨u, b1, h1, h⟩ := bind_ok h
        obtain ⟨inner, b2, h2, h⟩ := bind_ok h
        obtain ⟨ctx, b3, h3, h⟩ := bind_ok h
        obtain ⟨e1, e2, e3, _⟩ := loop_bracket ((t_checks cg).1 _ _) h1 h2 h3
        obtain ⟨hEr, hOr, _⟩ := withRow_ok hE hO hrow
        have g1 := g_pushLoop _ _ _ h1
        have g2 := (g_checks cg).1 _ _ _ _ _ h2
        have g3 := g_popLoop _ _ _ h3
        have hR1 : RecOK m O b1 := fun hm hO' => by
          rw [e1]
          exact ⟨fun p hp R hR => by
            rcases List.mem_cons.mp hp with e | e
            · subst e; rcases hR with hR | hR <;> cases hR
            · exact (hRc hm hO').1 p e R hR, (hRc hm hO').2⟩
        have hset3 : b3.setone = true → O = true := by
          intro h'
          dsimp only at h
          split at h
          · rw [pure_run] at h; cases h; exact hset h'
          · exact hset (((g_checks cg).2.2.2 _ _ _ _ _ _ _ _ h).2.2.2.2.2.1.2 h')
        obtain ⟨hi, hR2⟩ := IB lp tr _ Γb body b1 inner b2 (g1.2.2.2.2.2.1.1.trans hme) hOr hR1 hEr
          (by rw [g1.2.1]; exact hS) (g1.1.trans hf) ht (fun h => hset3 (g3.2.2.2.2.2.1.2 h)) h2
        have hR3 : RecOK m O b3 := fun hm hO' => by
          rw [e3]
          exact ⟨fun p hp R hR => (hR2 hm hO').1 p (by rw [e2]; exact List.mem_cons_of_mem _ hp) R hR, (hR2 hm hO').2⟩
        have hctx : m = true → O = false → ∀ R, R ∈ ctx.1 ∨ R ∈ ctx.2 → R.lookup "one" = some (.A 0) :=
          fun hm hO' R hR => (hR2 hm hO').1 ctx (by rw [e2]; exact List.mem_cons_self) R hR
        dsimp only at h
        split at h
        · rw [pure_run] at h; cases h
          exact ⟨oneOK_region (env := { env with region := head }) hO (fun hm hO' => foldl_one _ _ ((hO hm).2.2 hO') (fun R hR => hctx hm hO' R (Or.inl hR))), hR3⟩
        · have g13 := g1.trans (g2.trans g3)
          exact IL n lp tr env _ body row Γ Γb b3 env' b' (g13.2.2.2.2.2.1.1.trans hme)
            (oneOK_region (env := { env with region := head }) hO (fun hm hO' => foldl_one _ _ (joined_one ((hO hm).2.2 hO') ((hi hm).2.2 hO'))
              (fun R hR => hctx hm hO' R (Or.inr hR)))) hR3
            (envOK_region hE ((keys_joined _ _).trans (keys_foldl _ _))).1 hrow (by rw [g13.2.1]; exact hS)
            (g13.1.trans hf) ht hset h

end Cufet
