import CufetStage.Frames
/-
What every step of checker B does to its own state: the functions, their summaries and the fixed
annotations stay; the parameters recorded as stored into only grow; the return recorded only
weakens. A statement's store into a parameter is therefore in the function's final summary.
-/
namespace Cufet

/-- `b` claims no less than `a` of a returned value, in every state. -/
def RetLe (a b : Option RetSum) : Prop :=
  ∀ s base args v, ArgsOK s base args → retClaim s base args a v → retClaim s base args b v

theorem RetLe.refl (a : Option RetSum) : RetLe a a := fun _ _ _ _ _ h => h

theorem RetLe.trans {a b c : Option RetSum} (h1 : RetLe a b) (h2 : RetLe b c) : RetLe a c :=
  fun s base args v ha h => h2 s base args v ha (h1 s base args v ha h)

theorem RetLe.joinRet_left (a x : Option RetSum) : RetLe a (joinRet a x) :=
  fun _ _ _ _ ha h => retClaim_joinRet ha a x (Or.inl h)

/-- What a checker step keeps, and how what it records can only grow. -/
def Grows (b b' : BSt) : Prop :=
  b'.funcs = b.funcs ∧ b'.summaries = b.summaries ∧ b'.fixed = b.fixed ∧
  (∀ i, i ∈ b.stores → i ∈ b'.stores) ∧ RetLe b.ret b'.ret ∧
  (b'.method = b.method ∧ (b.setone = true → b'.setone = true)) ∧
  (∀ i, i ∈ b.deep → i ∈ b'.deep) ∧ b'.home = b.home ∧ b'.inLam = b.inLam ∧ (∀ i, i ∈ b.casts → i ∈ b'.casts)

theorem Grows.refl (b : BSt) : Grows b b :=
  ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem Grows.trans {a b c : BSt} (h1 : Grows a b) (h2 : Grows b c) : Grows a c := by
  obtain ⟨a1, a2, a3, a4, a5, ⟨a6, a7⟩, a8, a9, a10, a11⟩ := h1
  obtain ⟨b1, b2, b3, b4, b5, ⟨b6, b7⟩, b8, b9, b10, b11⟩ := h2
  exact ⟨b1.trans a1, b2.trans a2, b3.trans a3, fun i h => b4 i (a4 i h), a5.trans b5, ⟨b6.trans a6, fun h => b7 (a7 h)⟩,
    fun i h => b8 i (a8 i h), b9.trans a9, b10.trans a10, fun i h => b11 i (a11 i h)⟩

/-- A checker computation all of whose successful runs grow its state. -/
def GrowsM {α : Type} (m : CM α) : Prop := ∀ b a b', m b = .ok (a, b') → Grows b b'

theorem bind_ok {α β : Type} {m : CM α} {f : α → CM β} {b : BSt} {r : β × BSt}
    (h : (m >>= f) b = .ok r) : ∃ a b', m b = .ok (a, b') ∧ f a b' = .ok r := by
  change (StateT.bind m f) b = .ok r at h
  unfold StateT.bind at h
  simp only [bind, Except.bind] at h
  cases hm : m b with
  | error e => rw [hm] at h; cases h
  | ok p => rw [hm] at h; exact ⟨p.1, p.2, rfl, h⟩

theorem GrowsM.bind {α β : Type} {m : CM α} {f : α → CM β} (hm : GrowsM m) (hf : ∀ a, GrowsM (f a)) :
    GrowsM (m >>= f) := by
  intro b c b' h
  obtain ⟨a, b1, h1, h2⟩ := bind_ok h
  exact (hm b a b1 h1).trans (hf a b1 c b' h2)

theorem GrowsM.pure {α : Type} (a : α) : GrowsM (pure a : CM α) := by
  intro b c b' h
  simp only [Pure.pure, StateT.pure, Except.pure] at h
  cases h; exact Grows.refl _

theorem GrowsM.get : GrowsM (get : CM BSt) := by
  intro b c b' h
  simp only [MonadState.get, StateT.get, getThe, MonadStateOf.get, Pure.pure, Except.pure] at h
  cases h; exact Grows.refl _

theorem GrowsM.reject {α : Type} : GrowsM (reject : CM α) := by
  intro b c b' h
  have e : (Cufet.reject : CM α) b = Except.error () := rfl
  rw [e] at h; cases h

theorem g_modify {f : BSt → BSt} (h : ∀ b, Grows b (f b)) : GrowsM (modify f : CM Unit) := by
  intro b c b' hm
  have e : (modify f : CM Unit) b = Except.ok ((), f b) := rfl
  rw [e] at hm; cases hm; exact h b

theorem g_addMut (i : Nat) : GrowsM (addMut i) := by
  apply g_modify
  intro b
  exact ⟨rfl, rfl, rfl, fun j hj => mem_union_left _ _ _ hj, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_setAnn (sid : Nat) (ov : Option Nat) : GrowsM (setAnn sid ov) := by
  unfold setAnn
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · split
    · exact GrowsM.pure _
    · exact GrowsM.reject
  · apply g_modify
    intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_setCopy (sid : Nat) (to : Option Dest) : GrowsM (setCopy sid to) := by
  unfold setCopy
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · split
    · exact GrowsM.pure _
    · exact GrowsM.reject
  · apply g_modify
    intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_addDeep (ps : List Nat) : GrowsM (addDeep ps) := by
  apply g_modify
  intro b
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ hj => mem_union_left _ _ _ hj, rfl, rfl, fun _ h => h⟩

theorem g_addCasts (ps : List Nat) : GrowsM (addCasts ps) := by
  apply g_modify
  intro b
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ hj => mem_union_left _ _ _ hj⟩

theorem g_exactlyHere (env : Env) (r : Option Reg) : GrowsM (exactlyHere env r) := by
  unfold exactlyHere
  split
  · split
    · exact GrowsM.pure _
    · exact GrowsM.reject
  · split
    · exact g_addMut _
    · exact GrowsM.reject
  · exact GrowsM.reject

theorem g_judgeSpots (env : Env) : ∀ sp, GrowsM (judgeSpots env sp)
  | [] => GrowsM.pure _
  | _ :: rest => by unfold judgeSpots; exact GrowsM.bind (g_exactlyHere env _) (fun _ => g_judgeSpots env rest)

theorem g_argHere (env : Env) (a : Bool) (arg : Option Reg) : GrowsM (argHere env a arg) := by
  unfold argHere; split
  · exact g_exactlyHere env _
  · exact GrowsM.pure _

theorem g_deepHere (env : Env) (ps : List Nat) : GrowsM (deepHere env ps) := by
  unfold deepHere; split
  · exact g_addDeep _
  · exact GrowsM.pure _

theorem g_castB (env : Env) (f arg : Option Reg) : GrowsM (castB env f arg) := by
  unfold castB
  split
  · exact GrowsM.bind (g_argHere env _ _) (fun _ => GrowsM.bind (g_judgeSpots env _) (fun _ =>
      GrowsM.bind (g_deepHere env _) (fun _ => g_addCasts _)))
  · exact GrowsM.reject

theorem g_letGo (r : Reg) : GrowsM (letGo r) := by
  unfold letGo
  split
  · split
    · exact g_addDeep _
    · exact GrowsM.reject
  · exact GrowsM.pure _

theorem g_letDeep (r : Reg) : GrowsM (letDeep r) := by
  unfold letDeep
  split
  · split
    · exact g_addDeep _
    · exact GrowsM.reject
  · exact GrowsM.pure _

theorem g_lamDeep (env : Env) (caps : List (String × Ty)) : ∀ is, GrowsM (lamDeep env caps is)
  | [] => by unfold lamDeep; exact GrowsM.pure _
  | i :: is => by
    unfold lamDeep
    refine GrowsM.bind ?_ (fun _ => g_lamDeep env caps is)
    split
    · exact GrowsM.pure _
    · split
      · exact g_letDeep _
      · exact GrowsM.pure _

theorem g_handOne (env : Env) (deep : Bool) (f : Option Reg) : GrowsM (handOne env deep f) := by
  unfold handOne
  split
  · refine GrowsM.bind ?_ (fun _ => GrowsM.bind (g_deepHere env _) (fun _ =>
      GrowsM.bind (g_judgeSpots env _) (fun _ => g_addCasts _)))
    split
    · exact g_letDeep _
    · exact GrowsM.pure _
  · exact GrowsM.reject

theorem g_handOver (env : Env) (deep : List Nat) : ∀ ps j args, GrowsM (handOver env deep j ps args)
  | [], _, _ => by unfold handOver; exact GrowsM.pure _
  | _ :: _, _, [] => by unfold handOver; exact GrowsM.pure _
  | p :: ps, j, a :: args => by
    unfold handOver
    refine GrowsM.bind ?_ (fun _ => g_handOver env deep ps (j + 1) args)
    split
    · exact g_handOne env _ _
    · exact GrowsM.pure _

theorem g_checkMut (env : Env) (args : List String) : ∀ is, GrowsM (checkMut env args is)
  | [] => GrowsM.pure _
  | i :: is => by
    unfold checkMut
    split
    · split
      · split
        · exact g_checkMut env args is
        · exact GrowsM.reject
      · split
        · exact GrowsM.bind (g_addMut _) (fun _ => g_checkMut env args is)
        · exact GrowsM.reject
      · exact GrowsM.reject
    · exact GrowsM.reject

theorem g_callB (env : Env) (f : String) (args : List String) : GrowsM (callB env f args) := by
  unfold callB
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · split
    · refine GrowsM.bind (g_handOver env _ _ _ args) (fun _ => GrowsM.bind (g_checkMut env args _) (fun _ => ?_))
      split
      · exact GrowsM.pure _
      · exact GrowsM.reject
    · exact GrowsM.reject
  · exact GrowsM.reject

theorem g_regionOf (env : Env) (x : String) : GrowsM (regionOf env x) := by
  unfold regionOf
  split
  · exact GrowsM.reject
  · exact GrowsM.pure _

theorem g_recordFail (r : List (String × Reg)) : GrowsM (recordFail r) := by
  apply g_modify; intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_mayFail (env : Env) (f : String) : GrowsM (mayFail env f) := by
  unfold mayFail
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · split
    · exact GrowsM.reject
    · exact g_recordFail _
  · exact GrowsM.pure _

theorem g_mayPass : GrowsM mayPass := by
  unfold mayPass
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · exact GrowsM.pure _
  · exact GrowsM.reject

theorem g_regionE (env : Env) : ∀ e : Expr, GrowsM (regionE env e)
  | .num => GrowsM.pure _
  | .var x => g_regionOf env x
  | .new t => GrowsM.pure _
  | .item x => by
    show GrowsM (if env.types.lookup x = some .SF then pure ((env.region.lookup x).map fun r => unknownF r.weaken)
      else if env.types.lookup x != some .SS && env.types.lookup x != some .SB && env.types.lookup x != some .SX && env.types.lookup x != some .ST then pure none
      else pure ((env.region.lookup x).map Reg.weaken))
    split
    · exact GrowsM.pure _
    · split <;> exact GrowsM.pure _
  | .call f args => GrowsM.bind (g_callB env f args) (fun _ => GrowsM.bind (g_mayFail env f) (fun _ => GrowsM.pure _))
  | .newbox e => g_regionE env e
  | .field x => GrowsM.pure _
  | .newcrate e => g_regionE env e
  | .inner x => GrowsM.pure _
  | .off f args => GrowsM.bind (g_callB env f args) (fun _ => GrowsM.bind g_mayPass (fun _ => GrowsM.pure _))
  | .entry x k e => GrowsM.bind (g_regionE env e) (fun _ => GrowsM.pure _)
  | .itemf x => GrowsM.pure _
  | .newk n => GrowsM.pure _
  | .castg f x => GrowsM.bind (g_castB env _ _) (fun _ => GrowsM.pure _)
  | .entryt x k e => GrowsM.bind (g_regionE env k) (fun _ => GrowsM.bind (g_regionE env e) (fun _ => GrowsM.pure _))
  | .entryf x k e => GrowsM.bind (g_regionE env e) (fun _ => GrowsM.pure _)
  | .orelse f args e => GrowsM.bind (g_callB env f args) (fun _ => GrowsM.bind (g_regionE env e) (fun _ => GrowsM.pure _))

theorem g_setone_mark : GrowsM (modify fun s : BSt => { s with setone := true } : CM Unit) := by
  apply g_modify; intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun _ => rfl⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_checkRecv (env : Env) (recv : String) : GrowsM (checkRecv env recv) := by
  unfold checkRecv
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · exact g_setone_mark
  · split
    · split
      · exact GrowsM.reject
      · exact GrowsM.pure _
    · exact GrowsM.reject

theorem g_setOne (env : Env) (args : List String) : GrowsM (setOne env args) := by
  unfold setOne
  split
  · exact GrowsM.bind (g_checkRecv env _) (fun _ => GrowsM.pure _)
  · exact GrowsM.reject

theorem g_callMB (env : Env) (f : String) (args : List String) : GrowsM (callMB env f args) := by
  unfold callMB
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · split
    · refine GrowsM.bind (g_handOver env _ _ _ args) (fun _ => GrowsM.bind ?_ (fun env' => GrowsM.bind (g_checkMut env' args _) (fun _ => GrowsM.pure _)))
      split
      · exact g_setOne env args
      · exact GrowsM.pure _
    · exact GrowsM.reject
  · exact GrowsM.reject

theorem g_setField (env : Env) (x : String) (e : Expr) : GrowsM (setField env x e) := by
  unfold setField
  apply GrowsM.bind (g_regionE env e)
  intro r
  split
  · split
    · split
      · exact GrowsM.reject
      · exact GrowsM.pure _
    · exact GrowsM.reject
  · exact GrowsM.pure _

theorem g_markOne (x : String) : GrowsM (markOne x) := by
  unfold markOne
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · exact g_setone_mark
  · exact GrowsM.pure _

theorem g_storeInto (env : Env) (sid : Nat) (t : Option Reg) (e : Expr) :
    GrowsM (storeInto env sid t e) := by
  unfold storeInto
  apply GrowsM.bind (g_regionE env e)
  intro r
  refine GrowsM.bind ?_ (fun _ => GrowsM.bind GrowsM.get (fun b => ?_))
  · split
    · exact g_letGo _
    · exact GrowsM.pure _
  split
  · exact GrowsM.pure _
  split
  · split
    · exact GrowsM.reject
    · exact g_setAnn _ _
  · split
    · exact GrowsM.reject
    · exact GrowsM.bind (g_addMut _) (fun _ => g_setAnn _ _)
  · exact GrowsM.reject

theorem g_storeText (env : Env) (sid : Nat) (t : Option Reg) (e : Expr) : GrowsM (storeText env sid t e) := by
  unfold storeText
  apply GrowsM.bind (g_regionE env e)
  intro r
  split
  · exact (GrowsM.bind (g_setAnn _ _) (fun _ => g_setCopy _ _))
  · refine GrowsM.bind (GrowsM.get) (fun _ => ?_)
    split
    · exact (GrowsM.bind (g_setAnn _ _) (fun _ => g_setCopy _ _))
    · exact (GrowsM.reject)
  · exact (GrowsM.reject)

theorem g_setText (env : Env) (sid : Nat) (x : String) (e : Expr) : GrowsM (setText env sid x e) := by
  unfold setText
  apply GrowsM.bind (g_regionE env e)
  intro r
  split
  · split
    · exact (GrowsM.bind (g_setAnn _ _) (fun _ => GrowsM.bind (g_setCopy _ _) (fun _ => GrowsM.pure _)))
    · exact (GrowsM.bind (g_setCopy _ _) (fun _ => GrowsM.pure _))
  · exact (GrowsM.reject)

theorem g_ret (r : RetSum) : GrowsM (modify fun s : BSt => { s with ret := joinRet s.ret (some r) } : CM Unit) := by
  apply g_modify
  intro b
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.joinRet_left _ _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_recordLeave (stop : Bool) (r : List (String × Reg)) : GrowsM (recordLeave stop r) := by
  apply g_modify; intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_pushLoop : GrowsM pushLoop := by
  apply g_modify; intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_pushTry : GrowsM pushTry := by
  apply g_modify; intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem popLoop_run (b : BSt) : popLoop b = .ok (b.loops.headD ([], []), { b with loops := b.loops.tail }) := rfl

theorem g_recordRaise (r : List (String × Reg)) : GrowsM (recordRaise r) := by
  apply g_modify; intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_pushXTry : GrowsM pushXTry := by
  apply g_modify; intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_popXTry : GrowsM popXTry := by
  intro b a b' h
  have e : popXTry b = .ok (b.xtries.headD [], { b with xtries := b.xtries.tail }) := rfl
  rw [e] at h; cases h
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem popTry_run (b : BSt) : popTry b = .ok (b.tries.headD [], { b with tries := b.tries.tail }) := rfl

theorem g_popLoop : GrowsM popLoop := by
  intro b a b' h; rw [popLoop_run] at h; cases h
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_popTry : GrowsM popTry := by
  intro b a b' h; rw [popTry_run] at h; cases h
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_rowTy (env : Env) (x : String) : GrowsM (rowTy env x) := by
  unfold rowTy; split
  · exact GrowsM.pure _
  · exact GrowsM.pure _
  · exact GrowsM.pure _
  · exact GrowsM.pure _
  · exact GrowsM.pure _
  · exact GrowsM.pure _
  · exact GrowsM.pure _
  · exact GrowsM.pure _
  · exact GrowsM.pure _
  · exact GrowsM.reject

/-- What checking a function with no name is: its body, checked as a function's from a state of its
own, gives what it stores into; nothing it records is left but its annotations. -/
theorem checkLam_ok {g : Nat} {caps : List (String × Ty)} {body : List Stmt} {b b' : BSt} {T : Summary}
    (h : checkLam g caps body b = .ok (T, b')) :
    ∃ cg env1 b1, checkBody cg (paramEnv (lamFn caps body)) body (lamBSt b) = .ok (env1, b1) ∧
      T = { ret := b1.ret, stores := b1.stores, setone := b1.setone, deep := b1.deep, casts := b1.casts } ∧
      b' = { b with ann := b1.ann } := by
  cases g with
  | zero => unfold checkLam at h; cases h
  | succ g =>
    unfold checkLam at h
    obtain ⟨s, b0, h0, h⟩ := bind_ok h
    cases h0
    obtain ⟨_, b1, h1, h⟩ := bind_ok h
    cases h1
    obtain ⟨env1, b2, h2, h⟩ := bind_ok h
    obtain ⟨_, b3, h3, h⟩ := bind_ok h
    cases h3
    obtain ⟨_, b4, h4, h⟩ := bind_ok h
    cases h4
    cases h
    exact ⟨g, env1, b2, h2, rfl, rfl⟩

/-- What checking a task is: its body, from a state of its own, nothing it records left but its
annotations. -/
theorem checkTask_ok {g : Nat} {env : Env} {body : List Stmt} {b b' : BSt} {u : Unit}
    (h : checkTask g env body b = .ok (u, b')) :
    ∃ cg env1 b1, checkStmts cg (taskEnv env) body (taskBSt b) = .ok (env1, b1) ∧ b' = { b with ann := b1.ann } := by
  cases g with
  | zero => unfold checkTask at h; cases h
  | succ g =>
    unfold checkTask at h
    obtain ⟨s, b0, h0, h⟩ := bind_ok h
    cases h0
    obtain ⟨_, b1, h1, h⟩ := bind_ok h
    cases h1
    obtain ⟨env1, b2, h2, h⟩ := bind_ok h
    obtain ⟨_, b3, h3, h⟩ := bind_ok h
    cases h3
    cases h
    exact ⟨g, env1, b2, h2, rfl⟩

theorem g_checkTask (g : Nat) (env : Env) (body : List Stmt) : GrowsM (checkTask g env body) := by
  intro b T b' h
  obtain ⟨_, _, _, _, e⟩ := checkTask_ok h
  subst e
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_checkLam (g : Nat) (caps : List (String × Ty)) (body : List Stmt) : GrowsM (checkLam g caps body) := by
  intro b T b' h
  obtain ⟨_, _, _, _, _, e⟩ := checkLam_ok h
  subst e
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, ⟨rfl, fun h => h⟩, fun _ h => h, rfl, rfl, fun _ h => h⟩

theorem g_checks : ∀ g : Nat,
    (∀ env body, GrowsM (checkBody g env body)) ∧
    (∀ env body, GrowsM (checkStmts g env body)) ∧
    (∀ env st, GrowsM (checkStmt g env st)) ∧
    (∀ n env head body row, GrowsM (loopIter g n env head body row))
  | 0 => ⟨fun _ _ => by unfold checkBody; exact GrowsM.reject,
          fun _ _ => by unfold checkStmts; exact GrowsM.reject,
          fun _ _ => by unfold checkStmt; exact GrowsM.reject,
          fun _ _ _ _ _ => by unfold loopIter; exact GrowsM.reject⟩
  | g + 1 => by
    obtain ⟨hB, hS, hT, hL⟩ := g_checks g
    refine ⟨fun env body => ?_, fun env body => ?_, fun env st => ?_, fun n env head body row => ?_⟩
    · unfold checkBody
      exact GrowsM.bind (hS env body) (fun _ => GrowsM.pure _)
    · cases body with
      | nil => unfold checkStmts; exact GrowsM.bind (g_recordRaise _) (fun _ => GrowsM.pure _)
      | cons st rest =>
        unfold checkStmts
        exact GrowsM.bind (g_recordRaise _) (fun _ => GrowsM.bind (hT env st) (fun env' => hS env' rest))
    · unfold checkStmt
      cases st with
      | define sid x t e =>
        exact GrowsM.bind (g_regionE env e) (fun _ => GrowsM.pure _)
      | set sid x e =>
        apply GrowsM.bind (g_regionE env e)
        intro r
        split
        · split
          · split
            · exact GrowsM.reject
            · exact GrowsM.pure _
          · exact GrowsM.reject
        · exact GrowsM.pure _
      | ins sid x e =>
        show GrowsM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact GrowsM.bind (g_storeInto _ _ _ _) (fun _ => GrowsM.pure _)
        · exact GrowsM.pure _
      | seti sid x e =>
        show GrowsM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact GrowsM.bind (g_storeInto _ _ _ _) (fun _ => GrowsM.pure _)
        · exact GrowsM.pure _
      | put sid x k e =>
        show GrowsM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact GrowsM.bind (g_storeInto _ _ _ _) (fun _ => GrowsM.pure _)
        · exact GrowsM.pure _
      | insitem sid x e =>
        apply GrowsM.bind (g_regionE env (.item x))
        intro t
        exact GrowsM.bind (g_storeInto _ _ _ _) (fun _ => GrowsM.pure _)
      | rabbit sid body =>
        exact GrowsM.bind (hB _ body) (fun _ => GrowsM.pure _)
      | ite sid yes no =>
        exact GrowsM.bind (hB env yes) (fun _ => GrowsM.bind (hB env no) (fun _ => GrowsM.pure _))
      | ret sid e =>
        apply GrowsM.bind (g_regionE env e)
        intro r
        split
        · exact GrowsM.bind (g_letGo _) (fun _ => GrowsM.bind (g_ret _) (fun _ => GrowsM.pure _))
        · exact GrowsM.pure _
      | use sid x => exact GrowsM.pure _
      | calls sid f args =>
        exact GrowsM.bind (g_callB env f args) (fun _ => GrowsM.bind (g_mayFail env f) (fun _ => GrowsM.pure _))
      | callsoff sid f args =>
        exact GrowsM.bind (g_callB env f args) (fun _ => GrowsM.bind g_mayPass (fun _ => GrowsM.pure _))
      | task sid body x t => exact GrowsM.bind (g_checkTask g env body) (fun _ => GrowsM.pure _)
      | putt sid x key e =>
        refine GrowsM.bind (g_regionE env key) (fun kr => ?_)
        show GrowsM (match env.region.lookup x with
          | some t => do
            storeInto env sid (some t) e
            setCopy sid (match t with
              | .E k => if (kr.map Reg.ub).getD 0 > k then some (.depth k) else none
              | _ => some .home)
            pure env
          | none => reject)
        split
        · exact GrowsM.bind (g_storeInto _ _ _ _) (fun _ => GrowsM.bind (g_setCopy _ _) (fun _ => GrowsM.pure _))
        · exact GrowsM.reject
      | remk sid x k => exact GrowsM.pure _
      | remt sid x key => exact GrowsM.bind (g_regionE env key) (fun _ => GrowsM.pure _)
      | insx sid x e | setix sid x e => exact GrowsM.bind (g_storeText env _ _ e) (fun _ => GrowsM.pure _)
      | setx sid x e => exact g_setText env _ x e
      | failoff sid => exact GrowsM.bind g_mayPass (fun _ => GrowsM.pure _)
      | setf sid x e | setin sid x e =>
        exact GrowsM.bind (g_setField env x e) (fun _ => GrowsM.bind (g_markOne x) (fun _ => GrowsM.pure _))
      | insf sid x e =>
        show GrowsM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact GrowsM.bind (g_storeInto _ _ _ _) (fun _ => GrowsM.pure _)
        · exact GrowsM.pure _
      | putf sid x k e =>
        show GrowsM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact GrowsM.bind (g_storeInto _ _ _ _) (fun _ => GrowsM.pure _)
        · exact GrowsM.pure _
      | callm sid f args => exact GrowsM.bind (g_callMB env f args) (fun _ => GrowsM.bind (g_recordRaise _) (fun _ => GrowsM.pure _))
      | stop sid => exact GrowsM.bind (g_recordLeave _ _) (fun _ => GrowsM.pure _)
      | skip sid => exact GrowsM.bind (g_recordLeave _ _) (fun _ => GrowsM.pure _)
      | fail sid => exact GrowsM.bind (g_recordFail _) (fun _ => GrowsM.pure _)
      | loop sid body => exact hL _ _ _ _ _
      | each sid row key whole x body => exact GrowsM.bind (g_rowTy _ _) (fun _ => hL _ _ _ _ _)
      | raise sid => exact GrowsM.pure _
      | tryx sid m body handler sup =>
        exact GrowsM.bind g_pushXTry (fun _ => GrowsM.bind (hB _ _) (fun _ => GrowsM.bind g_popXTry (fun _ =>
          GrowsM.bind (hB _ _) (fun _ => GrowsM.pure _))))
      | tryf sid body handler =>
        exact GrowsM.bind g_pushTry (fun _ => GrowsM.bind (hB _ _) (fun _ => GrowsM.bind g_popTry (fun _ =>
          GrowsM.bind (hB _ _) (fun _ => GrowsM.pure _))))
      | deflam sid x caps body => exact GrowsM.bind (g_checkLam g caps body) (fun _ => GrowsM.bind (g_lamDeep env caps _) (fun _ => GrowsM.pure _))
      | retlam sid caps body =>
        exact GrowsM.bind (g_checkLam g caps body) (fun _ => GrowsM.bind (g_lamDeep env caps _) (fun _ => GrowsM.bind (g_letGo _) (fun _ =>
          GrowsM.bind (g_ret _) (fun _ => GrowsM.pure _))))
      | callf sid f x => exact GrowsM.bind (g_castB env _ _) (fun _ => GrowsM.pure _)
      | usef sid f => exact GrowsM.bind (g_castB env _ _) (fun _ => GrowsM.pure _)
      | useg sid f => exact GrowsM.bind (g_castB env _ _) (fun _ => GrowsM.pure _)
      | usefs sid x =>
        refine GrowsM.bind GrowsM.get (fun _ => ?_)
        split
        · exact GrowsM.reject
        · exact GrowsM.pure _
    · cases n with
      | zero => unfold loopIter; exact GrowsM.reject
      | succ n =>
        unfold loopIter
        refine GrowsM.bind g_pushLoop (fun _ => GrowsM.bind (hB _ _) (fun _ => GrowsM.bind g_popLoop (fun _ => ?_)))
        dsimp only
        split
        · exact GrowsM.pure _
        · exact hL _ _ _ _ _

abbrev RegMap := List (String × Reg)

/-- A step that leaves the records of the loops and the Tries being checked alone. -/
def Quiet (b b' : BSt) : Prop :=
  b'.loops = b.loops ∧ b'.tries = b.tries ∧ b'.pass = b.pass ∧ b'.xtries = b.xtries

theorem Quiet.refl (b : BSt) : Quiet b b := ⟨rfl, rfl, rfl, rfl⟩

theorem Quiet.trans {a b c : BSt} (h1 : Quiet a b) (h2 : Quiet b c) : Quiet a c :=
  ⟨h2.1.trans h1.1, h2.2.1.trans h1.2.1, h2.2.2.1.trans h1.2.2.1, h2.2.2.2.trans h1.2.2.2⟩

def QuietM {α : Type} (m : CM α) : Prop := ∀ b a b', m b = .ok (a, b') → Quiet b b'

theorem QuietM.bind {α β : Type} {m : CM α} {f : α → CM β} (hm : QuietM m) (hf : ∀ a, QuietM (f a)) :
    QuietM (m >>= f) := by
  intro b c b' h
  obtain ⟨a, b1, h1, h2⟩ := bind_ok h
  exact (hm b a b1 h1).trans (hf a b1 c b' h2)

theorem QuietM.pure {α : Type} (a : α) : QuietM (pure a : CM α) := by
  intro b c b' h
  simp only [Pure.pure, StateT.pure, Except.pure] at h
  cases h; exact Quiet.refl _

theorem QuietM.get : QuietM (get : CM BSt) := by
  intro b c b' h
  simp only [MonadState.get, StateT.get, getThe, MonadStateOf.get, Pure.pure, Except.pure] at h
  cases h; exact Quiet.refl _

theorem QuietM.reject {α : Type} : QuietM (reject : CM α) := by
  intro b c b' h
  have e : (Cufet.reject : CM α) b = Except.error () := rfl
  rw [e] at h; cases h

theorem q_modify {f : BSt → BSt} (h : ∀ b, Quiet b (f b)) : QuietM (modify f : CM Unit) := by
  intro b c b' hm
  have e : (modify f : CM Unit) b = Except.ok ((), f b) := rfl
  rw [e] at hm; cases hm; exact h b

theorem q_addMut (i : Nat) : QuietM (addMut i) := by
  apply q_modify
  intro b
  exact ⟨rfl, rfl, rfl, rfl⟩

theorem q_setAnn (sid : Nat) (ov : Option Nat) : QuietM (setAnn sid ov) := by
  unfold setAnn
  apply QuietM.bind QuietM.get
  intro b
  split
  · split
    · exact QuietM.pure _
    · exact QuietM.reject
  · apply q_modify
    intro b; exact ⟨rfl, rfl, rfl, rfl⟩

theorem q_setCopy (sid : Nat) (to : Option Dest) : QuietM (setCopy sid to) := by
  unfold setCopy
  apply QuietM.bind QuietM.get
  intro b
  split
  · split
    · exact QuietM.pure _
    · exact QuietM.reject
  · apply q_modify
    intro b; exact ⟨rfl, rfl, rfl, rfl⟩

theorem q_addDeep (ps : List Nat) : QuietM (addDeep ps) := by
  apply q_modify
  intro b
  exact ⟨rfl, rfl, rfl, rfl⟩

theorem q_addCasts (ps : List Nat) : QuietM (addCasts ps) := by
  apply q_modify
  intro b
  exact ⟨rfl, rfl, rfl, rfl⟩

theorem q_exactlyHere (env : Env) (r : Option Reg) : QuietM (exactlyHere env r) := by
  unfold exactlyHere
  split
  · split
    · exact QuietM.pure _
    · exact QuietM.reject
  · split
    · exact q_addMut _
    · exact QuietM.reject
  · exact QuietM.reject

theorem q_judgeSpots (env : Env) : ∀ sp, QuietM (judgeSpots env sp)
  | [] => QuietM.pure _
  | _ :: rest => by unfold judgeSpots; exact QuietM.bind (q_exactlyHere env _) (fun _ => q_judgeSpots env rest)

theorem q_argHere (env : Env) (a : Bool) (arg : Option Reg) : QuietM (argHere env a arg) := by
  unfold argHere; split
  · exact q_exactlyHere env _
  · exact QuietM.pure _

theorem q_deepHere (env : Env) (ps : List Nat) : QuietM (deepHere env ps) := by
  unfold deepHere; split
  · exact q_addDeep _
  · exact QuietM.pure _

theorem q_castB (env : Env) (f arg : Option Reg) : QuietM (castB env f arg) := by
  unfold castB
  split
  · exact QuietM.bind (q_argHere env _ _) (fun _ => QuietM.bind (q_judgeSpots env _) (fun _ =>
      QuietM.bind (q_deepHere env _) (fun _ => q_addCasts _)))
  · exact QuietM.reject

theorem q_letGo (r : Reg) : QuietM (letGo r) := by
  unfold letGo
  split
  · split
    · exact q_addDeep _
    · exact QuietM.reject
  · exact QuietM.pure _

theorem q_letDeep (r : Reg) : QuietM (letDeep r) := by
  unfold letDeep
  split
  · split
    · exact q_addDeep _
    · exact QuietM.reject
  · exact QuietM.pure _

theorem q_lamDeep (env : Env) (caps : List (String × Ty)) : ∀ is, QuietM (lamDeep env caps is)
  | [] => by unfold lamDeep; exact QuietM.pure _
  | i :: is => by
    unfold lamDeep
    refine QuietM.bind ?_ (fun _ => q_lamDeep env caps is)
    split
    · exact QuietM.pure _
    · split
      · exact q_letDeep _
      · exact QuietM.pure _

theorem q_handOne (env : Env) (deep : Bool) (f : Option Reg) : QuietM (handOne env deep f) := by
  unfold handOne
  split
  · refine QuietM.bind ?_ (fun _ => QuietM.bind (q_deepHere env _) (fun _ =>
      QuietM.bind (q_judgeSpots env _) (fun _ => q_addCasts _)))
    split
    · exact q_letDeep _
    · exact QuietM.pure _
  · exact QuietM.reject

theorem q_handOver (env : Env) (deep : List Nat) : ∀ ps j args, QuietM (handOver env deep j ps args)
  | [], _, _ => by unfold handOver; exact QuietM.pure _
  | _ :: _, _, [] => by unfold handOver; exact QuietM.pure _
  | p :: ps, j, a :: args => by
    unfold handOver
    refine QuietM.bind ?_ (fun _ => q_handOver env deep ps (j + 1) args)
    split
    · exact q_handOne env _ _
    · exact QuietM.pure _

theorem q_checkMut (env : Env) (args : List String) : ∀ is, QuietM (checkMut env args is)
  | [] => QuietM.pure _
  | i :: is => by
    unfold checkMut
    split
    · split
      · split
        · exact q_checkMut env args is
        · exact QuietM.reject
      · split
        · exact QuietM.bind (q_addMut _) (fun _ => q_checkMut env args is)
        · exact QuietM.reject
      · exact QuietM.reject
    · exact QuietM.reject

theorem q_callB (env : Env) (f : String) (args : List String) : QuietM (callB env f args) := by
  unfold callB
  apply QuietM.bind QuietM.get
  intro b
  split
  · split
    · refine QuietM.bind (q_handOver env _ _ _ args) (fun _ => QuietM.bind (q_checkMut env args _) (fun _ => ?_))
      split
      · exact QuietM.pure _
      · exact QuietM.reject
    · exact QuietM.reject
  · exact QuietM.reject

theorem q_regionOf (env : Env) (x : String) : QuietM (regionOf env x) := by
  unfold regionOf
  split
  · exact QuietM.reject
  · exact QuietM.pure _

theorem q_setone_mark : QuietM (modify fun s : BSt => { s with setone := true } : CM Unit) := by
  apply q_modify; intro b; exact ⟨rfl, rfl, rfl, rfl⟩

theorem q_checkRecv (env : Env) (recv : String) : QuietM (checkRecv env recv) := by
  unfold checkRecv
  apply QuietM.bind QuietM.get
  intro b
  split
  · exact q_setone_mark
  · split
    · split
      · exact QuietM.reject
      · exact QuietM.pure _
    · exact QuietM.reject

theorem q_setOne (env : Env) (args : List String) : QuietM (setOne env args) := by
  unfold setOne
  split
  · exact QuietM.bind (q_checkRecv env _) (fun _ => QuietM.pure _)
  · exact QuietM.reject

theorem q_callMB (env : Env) (f : String) (args : List String) : QuietM (callMB env f args) := by
  unfold callMB
  apply QuietM.bind QuietM.get
  intro b
  split
  · split
    · refine QuietM.bind (q_handOver env _ _ _ args) (fun _ => QuietM.bind ?_ (fun env' => QuietM.bind (q_checkMut env' args _) (fun _ => QuietM.pure _)))
      split
      · exact q_setOne env args
      · exact QuietM.pure _
    · exact QuietM.reject
  · exact QuietM.reject

theorem q_markOne (x : String) : QuietM (markOne x) := by
  unfold markOne
  apply QuietM.bind QuietM.get
  intro b
  split
  · exact q_setone_mark
  · exact QuietM.pure _

theorem q_ret (r : RetSum) : QuietM (modify fun s : BSt => { s with ret := joinRet s.ret (some r) } : CM Unit) := by
  apply q_modify
  intro b
  exact ⟨rfl, rfl, rfl, rfl⟩

theorem q_rowTy (env : Env) (x : String) : QuietM (rowTy env x) := by
  unfold rowTy; split
  · exact QuietM.pure _
  · exact QuietM.pure _
  · exact QuietM.pure _
  · exact QuietM.pure _
  · exact QuietM.pure _
  · exact QuietM.pure _
  · exact QuietM.pure _
  · exact QuietM.pure _
  · exact QuietM.pure _
  · exact QuietM.reject

theorem q_checkTask (g : Nat) (env : Env) (body : List Stmt) : QuietM (checkTask g env body) := by
  intro b T b' h
  obtain ⟨_, _, _, _, e⟩ := checkTask_ok h
  subst e
  exact ⟨rfl, rfl, rfl, rfl⟩

theorem q_checkLam (g : Nat) (caps : List (String × Ty)) (body : List Stmt) : QuietM (checkLam g caps body) := by
  intro b T b' h
  obtain ⟨_, _, _, _, _, e⟩ := checkLam_ok h
  subst e
  exact ⟨rfl, rfl, rfl, rfl⟩

/-- What checking a value does to the records: for a call that may fail into the innermost Try, the
regions here are recorded for it, and nothing else. -/
def Adds (R : RegMap) : List (List RegMap) → List (List RegMap) → Prop
  | [], [] => True
  | pts :: r, pts' :: r' => r' = r ∧ (∀ X, X ∈ pts → X ∈ pts') ∧ ∀ X, X ∈ pts' → X ∈ pts ∨ X = R
  | _, _ => False

theorem Adds.refl (R : RegMap) : ∀ l, Adds R l l
  | [] => trivial
  | _ :: _ => ⟨rfl, fun _ h => h, fun _ h => Or.inl h⟩

theorem Adds.trans {R : RegMap} : ∀ {a b c : List (List RegMap)}, Adds R a b → Adds R b c → Adds R a c
  | [], [], [], _, _ => trivial
  | _ :: _, _ :: _, _ :: _, h1, h2 => ⟨h2.1.trans h1.1, fun X h => h2.2.1 X (h1.2.1 X h), fun X h => by
      rcases h2.2.2 X h with h | h
      · exact h1.2.2 X h
      · exact Or.inr h⟩
  | [], [], _ :: _, _, h2 => h2.elim
  | [], _ :: _, _, h1, _ => h1.elim
  | _ :: _, [], _, h1, _ => h1.elim
  | _ :: _, _ :: _, [], _, h2 => h2.elim

def Near (R : RegMap) (b b' : BSt) : Prop :=
  b'.loops = b.loops ∧ Adds R b.tries b'.tries ∧ b'.pass = b.pass ∧ b'.xtries = b.xtries

def NearM {α : Type} (R : RegMap) (m : CM α) : Prop := ∀ b a b', m b = .ok (a, b') → Near R b b'

theorem QuietM.near {α : Type} {R : RegMap} {m : CM α} (h : QuietM m) : NearM R m := by
  intro b a b' e
  obtain ⟨h1, h2, h3⟩ := h b a b' e
  exact ⟨h1, by rw [h2]; exact Adds.refl _ _, h3⟩

theorem NearM.bind {α β : Type} {R : RegMap} {m : CM α} {f : α → CM β} (hm : NearM R m) (hf : ∀ a, NearM R (f a)) :
    NearM R (m >>= f) := by
  intro b c b' h
  obtain ⟨a, b1, h1, h2⟩ := bind_ok h
  obtain ⟨x1, x2, x3, x4⟩ := hm b a b1 h1
  obtain ⟨y1, y2, y3, y4⟩ := hf a b1 c b' h2
  exact ⟨y1.trans x1, x2.trans y2, y3.trans x3, y4.trans x4⟩

theorem q_mayPass : QuietM mayPass := by
  unfold mayPass
  apply QuietM.bind QuietM.get
  intro b
  split
  · exact QuietM.pure _
  · exact QuietM.reject

theorem n_mayFail (env : Env) (f : String) : NearM env.region (mayFail env f) := by
  unfold mayFail
  apply NearM.bind (QuietM.near QuietM.get)
  intro b
  split
  · split
    · exact QuietM.near QuietM.reject
    · intro b a b' h
      have e : recordFail env.region b = .ok ((), { b with tries := match b.tries with
        | pts :: rest => (pts ++ [env.region]) :: rest
        | [] => [] }) := rfl
      rw [e] at h; cases h
      refine ⟨rfl, ?_, rfl, rfl⟩
      cases hl : b.tries with
      | nil => trivial
      | cons p rest => exact ⟨rfl, fun _ h => List.mem_append_left _ h, fun X h => by simpa using h⟩
  · exact QuietM.near (QuietM.pure _)

theorem n_regionE (env : Env) : ∀ e : Expr, NearM env.region (regionE env e)
  | .num => QuietM.near (QuietM.pure _)
  | .var x => QuietM.near (q_regionOf env x)
  | .new t => QuietM.near (QuietM.pure _)
  | .item x => by
    show NearM env.region (if env.types.lookup x = some .SF then pure ((env.region.lookup x).map fun r => unknownF r.weaken)
      else if env.types.lookup x != some .SS && env.types.lookup x != some .SB && env.types.lookup x != some .SX && env.types.lookup x != some .ST then pure none
      else pure ((env.region.lookup x).map Reg.weaken))
    split
    · exact QuietM.near (QuietM.pure _)
    · split <;> exact QuietM.near (QuietM.pure _)
  | .call f args =>
    NearM.bind (QuietM.near (q_callB env f args)) (fun _ => NearM.bind (n_mayFail env f) (fun _ => QuietM.near (QuietM.pure _)))
  | .newbox e => n_regionE env e
  | .field x => QuietM.near (QuietM.pure _)
  | .newcrate e => n_regionE env e
  | .inner x => QuietM.near (QuietM.pure _)
  | .off f args =>
    NearM.bind (QuietM.near (q_callB env f args)) (fun _ => NearM.bind (QuietM.near q_mayPass) (fun _ => QuietM.near (QuietM.pure _)))
  | .entry x k e => NearM.bind (n_regionE env e) (fun _ => QuietM.near (QuietM.pure _))
  | .itemf x => QuietM.near (QuietM.pure _)
  | .newk n => QuietM.near (QuietM.pure _)
  | .castg f x => NearM.bind (QuietM.near (q_castB env _ _)) (fun _ => QuietM.near (QuietM.pure _))
  | .entryt x k e => NearM.bind (n_regionE env k) (fun _ => NearM.bind (n_regionE env e) (fun _ => QuietM.near (QuietM.pure _)))
  | .entryf x k e => NearM.bind (n_regionE env e) (fun _ => QuietM.near (QuietM.pure _))
  | .orelse f args e =>
    NearM.bind (QuietM.near (q_callB env f args)) (fun _ => NearM.bind (n_regionE env e) (fun _ => QuietM.near (QuietM.pure _)))

theorem n_setField (env : Env) (x : String) (e : Expr) : NearM env.region (setField env x e) := by
  unfold setField
  apply NearM.bind (n_regionE env e)
  intro r
  split
  · split
    · split
      · exact QuietM.near (QuietM.reject)
      · exact QuietM.near (QuietM.pure _)
    · exact QuietM.near (QuietM.reject)
  · exact QuietM.near (QuietM.pure _)

theorem n_storeInto (env : Env) (sid : Nat) (t : Option Reg) (e : Expr) :
    NearM env.region (storeInto env sid t e) := by
  unfold storeInto
  apply NearM.bind (n_regionE env e)
  intro r
  refine NearM.bind ?_ (fun _ => NearM.bind (QuietM.near QuietM.get) (fun b => ?_))
  · split
    · exact QuietM.near (q_letGo _)
    · exact QuietM.near (QuietM.pure _)
  split
  · exact QuietM.near (QuietM.pure _)
  split
  · split
    · exact QuietM.near (QuietM.reject)
    · exact QuietM.near (q_setAnn _ _)
  · split
    · exact QuietM.near (QuietM.reject)
    · exact QuietM.near (QuietM.bind (q_addMut _) (fun _ => q_setAnn _ _))
  · exact QuietM.near (QuietM.reject)

theorem n_storeText (env : Env) (sid : Nat) (t : Option Reg) (e : Expr) : NearM env.region (storeText env sid t e) := by
  unfold storeText
  apply NearM.bind (n_regionE env e)
  intro r
  split
  · exact (QuietM.near <| QuietM.bind (q_setAnn _ _) (fun _ => q_setCopy _ _))
  · refine NearM.bind (QuietM.near <| QuietM.get) (fun _ => ?_)
    split
    · exact (QuietM.near <| QuietM.bind (q_setAnn _ _) (fun _ => q_setCopy _ _))
    · exact (QuietM.near <| QuietM.reject)
  · exact (QuietM.near <| QuietM.reject)

theorem n_setText (env : Env) (sid : Nat) (x : String) (e : Expr) : NearM env.region (setText env sid x e) := by
  unfold setText
  apply NearM.bind (n_regionE env e)
  intro r
  split
  · split
    · exact (QuietM.near <| QuietM.bind (q_setAnn _ _) (fun _ => QuietM.bind (q_setCopy _ _) (fun _ => QuietM.pure _)))
    · exact (QuietM.near <| QuietM.bind (q_setCopy _ _) (fun _ => QuietM.pure _))
  · exact (QuietM.near <| QuietM.reject)

/-- A stack that only its innermost record changed, and that only by growing. -/
def TopLe {α : Type} (sub : α → α → Prop) : List α → List α → Prop
  | [], [] => True
  | p :: r, p' :: r' => r' = r ∧ sub p p'
  | _, _ => False

def SubL (a b : List RegMap) : Prop := ∀ R, R ∈ a → R ∈ b
def SubP (a b : List RegMap × List RegMap) : Prop := SubL a.1 b.1 ∧ SubL a.2 b.2

theorem TopLe.refl {α : Type} {sub : α → α → Prop} (h : ∀ a, sub a a) : ∀ l, TopLe sub l l
  | [] => trivial
  | _ :: _ => ⟨rfl, h _⟩

theorem TopLe.trans {α : Type} {sub : α → α → Prop} (h : ∀ a b c, sub a b → sub b c → sub a c) :
    ∀ {l1 l2 l3 : List α}, TopLe sub l1 l2 → TopLe sub l2 l3 → TopLe sub l1 l3
  | [], [], [], _, _ => trivial
  | _ :: _, _ :: _, _ :: _, h1, h2 => ⟨h2.1.trans h1.1, h _ _ _ h1.2 h2.2⟩
  | [], [], _ :: _, _, h2 => h2.elim
  | [], _ :: _, _, h1, _ => h1.elim
  | _ :: _, [], _, h1, _ => h1.elim
  | _ :: _, _ :: _, [], _, h2 => h2.elim

/-- What every checker step does to the records. -/
def Top (b b' : BSt) : Prop :=
  TopLe SubP b.loops b'.loops ∧ TopLe SubL b.tries b'.tries ∧ b'.pass = b.pass ∧ TopLe SubL b.xtries b'.xtries

theorem Top.refl (b : BSt) : Top b b :=
  ⟨TopLe.refl (fun _ => ⟨fun _ h => h, fun _ h => h⟩) _, TopLe.refl (fun _ _ h => h) _, rfl, TopLe.refl (fun _ _ h => h) _⟩

theorem Top.trans {a b c : BSt} (h1 : Top a b) (h2 : Top b c) : Top a c :=
  ⟨TopLe.trans (fun _ _ _ x y => ⟨fun R h => y.1 R (x.1 R h), fun R h => y.2 R (x.2 R h)⟩) h1.1 h2.1,
   TopLe.trans (fun _ _ _ x y R h => y R (x R h)) h1.2.1 h2.2.1, h2.2.2.1.trans h1.2.2.1,
   TopLe.trans (fun _ _ _ x y R h => y R (x R h)) h1.2.2.2 h2.2.2.2⟩

theorem Quiet.top {b b' : BSt} (h : Quiet b b') : Top b b' := by
  obtain ⟨h1, h2, h3, h4⟩ := h
  refine ⟨?_, ?_, h3, ?_⟩
  · rw [h1]; exact (Top.refl b).1
  · rw [h2]; exact (Top.refl b).2.1
  · rw [h4]; exact (Top.refl b).2.2.2

theorem Near.top {R : RegMap} {b b' : BSt} (h : Near R b b') : Top b b' := by
  obtain ⟨h1, h2, h3, h4⟩ := h
  refine ⟨by rw [h1]; exact (Top.refl b).1, ?_, h3, by rw [h4]; exact (Top.refl b).2.2.2⟩
  revert h2
  cases b.tries <;> cases b'.tries <;> intro h2
  · trivial
  · exact h2.elim
  · exact h2.elim
  · exact ⟨h2.1, h2.2.1⟩

def TopM {α : Type} (m : CM α) : Prop := ∀ b a b', m b = .ok (a, b') → Top b b'

theorem QuietM.top {α : Type} {m : CM α} (h : QuietM m) : TopM m := fun b a b' e => (h b a b' e).top

theorem NearM.top {α : Type} {R : RegMap} {m : CM α} (h : NearM R m) : TopM m := fun b a b' e => (h b a b' e).top

theorem TopM.bind {α β : Type} {m : CM α} {f : α → CM β} (hm : TopM m) (hf : ∀ a, TopM (f a)) :
    TopM (m >>= f) := by
  intro b c b' h
  obtain ⟨a, b1, h1, h2⟩ := bind_ok h
  exact (hm b a b1 h1).trans (hf a b1 c b' h2)

theorem TopM.pure {α : Type} (a : α) : TopM (pure a : CM α) := (QuietM.pure a).top
theorem TopM.reject {α : Type} : TopM (reject : CM α) := QuietM.reject.top

theorem t_recordLeave (stop : Bool) (r : RegMap) : TopM (recordLeave stop r) := by
  intro b a b' h
  have e : recordLeave stop r b = .ok ((), { b with loops := match b.loops with
    | (stops, skips) :: rest => (if stop then (stops ++ [r], skips) else (stops, skips ++ [r])) :: rest
    | [] => [] }) := rfl
  rw [e] at h; cases h
  refine ⟨?_, (Top.refl b).2⟩
  cases hl : b.loops with
  | nil => trivial
  | cons p rest =>
    obtain ⟨a, c⟩ := p
    cases stop
    · exact ⟨rfl, fun _ h => h, fun _ h => List.mem_append_left _ h⟩
    · exact ⟨rfl, fun _ h => List.mem_append_left _ h, fun _ h => h⟩

theorem t_recordFail (r : RegMap) : TopM (recordFail r) := by
  intro b a b' h
  have e : recordFail r b = .ok ((), { b with tries := match b.tries with
    | pts :: rest => (pts ++ [r]) :: rest
    | [] => [] }) := rfl
  rw [e] at h; cases h
  refine ⟨(Top.refl b).1, ?_, rfl, (Top.refl b).2.2.2⟩
  cases hl : b.tries with
  | nil => trivial
  | cons p rest => exact ⟨rfl, fun _ h => List.mem_append_left _ h⟩

theorem t_recordRaise (r : RegMap) : TopM (recordRaise r) := by
  intro b a b' h
  have e : recordRaise r b = .ok ((), { b with xtries := match b.xtries with
    | pts :: rest => (pts ++ [r]) :: rest
    | [] => [] }) := rfl
  rw [e] at h; cases h
  refine ⟨(Top.refl b).1, (Top.refl b).2.1, rfl, ?_⟩
  cases hl : b.xtries with
  | nil => trivial
  | cons p rest => exact ⟨rfl, fun _ h => List.mem_append_left _ h⟩

/-- A record opened, filled by `m`, and closed: those around it are as they were. -/
theorem loop_bracket {α : Type} {m : CM α} (hm : TopM m) {b b1 b2 b3 : BSt} {a : α} {u : Unit}
    {ctx : List RegMap × List RegMap} (h1 : pushLoop b = .ok (u, b1)) (h2 : m b1 = .ok (a, b2))
    (h3 : popLoop b2 = .ok (ctx, b3)) :
    b1 = { b with loops := ([], []) :: b.loops } ∧ b2.loops = ctx :: b.loops ∧ b3 = { b2 with loops := b.loops } ∧
      Top b b3 := by
  have e : pushLoop b = .ok ((), { b with loops := ([], []) :: b.loops }) := rfl
  rw [e] at h1; cases h1
  rw [popLoop_run] at h3; cases h3
  have ht := hm _ _ _ h2
  cases hl : b2.loops with
  | nil => have := ht.1; rw [hl] at this; exact this.elim
  | cons p r =>
    have h := ht.1; rw [hl] at h
    have hr : r = b.loops := h.1
    subst hr
    exact ⟨rfl, rfl, rfl, (Top.refl b).1, ht.2⟩

theorem try_bracket {α : Type} {m : CM α} (hm : TopM m) {b b1 b2 b3 : BSt} {a : α} {u : Unit}
    {pts : List RegMap} (h1 : pushTry b = .ok (u, b1)) (h2 : m b1 = .ok (a, b2))
    (h3 : popTry b2 = .ok (pts, b3)) :
    b1 = { b with tries := [] :: b.tries } ∧ b2.tries = pts :: b.tries ∧ b3 = { b2 with tries := b.tries } ∧
      Top b b3 := by
  have e : pushTry b = .ok ((), { b with tries := [] :: b.tries }) := rfl
  rw [e] at h1; cases h1
  rw [popTry_run] at h3; cases h3
  have ht := hm _ _ _ h2
  cases hl : b2.tries with
  | nil => have := ht.2.1; rw [hl] at this; exact this.elim
  | cons p r =>
    have h := ht.2.1; rw [hl] at h
    have hr : r = b.tries := h.1
    subst hr
    exact ⟨rfl, rfl, rfl, ht.1, (Top.refl b).2.1, ht.2.2⟩

theorem popXTry_run (b : BSt) : popXTry b = .ok (b.xtries.headD [], { b with xtries := b.xtries.tail }) := rfl

theorem xtry_bracket {α : Type} {m : CM α} (hm : TopM m) {b b1 b2 b3 : BSt} {a : α} {u : Unit}
    {pts : List RegMap} (h1 : pushXTry b = .ok (u, b1)) (h2 : m b1 = .ok (a, b2))
    (h3 : popXTry b2 = .ok (pts, b3)) :
    b1 = { b with xtries := [] :: b.xtries } ∧ b2.xtries = pts :: b.xtries ∧ b3 = { b2 with xtries := b.xtries } ∧
      Top b b3 := by
  have e : pushXTry b = .ok ((), { b with xtries := [] :: b.xtries }) := rfl
  rw [e] at h1; cases h1
  rw [popXTry_run] at h3; cases h3
  have ht := hm _ _ _ h2
  cases hl : b2.xtries with
  | nil => have := ht.2.2.2; rw [hl] at this; exact this.elim
  | cons p r =>
    have h := ht.2.2.2; rw [hl] at h
    have hr : r = b.xtries := h.1
    subst hr
    exact ⟨rfl, rfl, rfl, ht.1, ht.2.1, ht.2.2.1, (Top.refl b).2.2.2⟩

theorem t_checks : ∀ g : Nat,
    (∀ env body, TopM (checkBody g env body)) ∧
    (∀ env body, TopM (checkStmts g env body)) ∧
    (∀ env st, TopM (checkStmt g env st)) ∧
    (∀ n env head body row, TopM (loopIter g n env head body row))
  | 0 => ⟨fun _ _ => by unfold checkBody; exact TopM.reject,
          fun _ _ => by unfold checkStmts; exact TopM.reject,
          fun _ _ => by unfold checkStmt; exact TopM.reject,
          fun _ _ _ _ _ => by unfold loopIter; exact TopM.reject⟩
  | g + 1 => by
    obtain ⟨hB, hS, hT, hL⟩ := t_checks g
    refine ⟨fun env body => ?_, fun env body => ?_, fun env st => ?_, fun n env head body row => ?_⟩
    · unfold checkBody
      exact TopM.bind (hS env body) (fun _ => TopM.pure _)
    · cases body with
      | nil => unfold checkStmts; exact TopM.bind (t_recordRaise _) (fun _ => TopM.pure _)
      | cons st rest =>
        unfold checkStmts
        exact TopM.bind (t_recordRaise _) (fun _ => TopM.bind (hT env st) (fun env' => hS env' rest))
    · unfold checkStmt
      cases st with
      | define sid x t e =>
        exact TopM.bind (NearM.top (n_regionE env e)) (fun _ => TopM.pure _)
      | set sid x e =>
        apply TopM.bind (NearM.top (n_regionE env e))
        intro r
        split
        · split
          · split
            · exact TopM.reject
            · exact TopM.pure _
          · exact TopM.reject
        · exact TopM.pure _
      | ins sid x e =>
        show TopM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact TopM.bind (NearM.top (n_storeInto _ _ _ _)) (fun _ => TopM.pure _)
        · exact TopM.pure _
      | seti sid x e =>
        show TopM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact TopM.bind (NearM.top (n_storeInto _ _ _ _)) (fun _ => TopM.pure _)
        · exact TopM.pure _
      | put sid x k e =>
        show TopM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact TopM.bind (NearM.top (n_storeInto _ _ _ _)) (fun _ => TopM.pure _)
        · exact TopM.pure _
      | insitem sid x e =>
        apply TopM.bind (NearM.top (n_regionE env (.item x)))
        intro t
        exact TopM.bind (NearM.top (n_storeInto _ _ _ _)) (fun _ => TopM.pure _)
      | rabbit sid body =>
        exact TopM.bind (hB _ body) (fun _ => TopM.pure _)
      | ite sid yes no =>
        exact TopM.bind (hB env yes) (fun _ => TopM.bind (hB env no) (fun _ => TopM.pure _))
      | ret sid e =>
        apply TopM.bind (NearM.top (n_regionE env e))
        intro r
        split
        · exact TopM.bind (QuietM.top (q_letGo _)) (fun _ => TopM.bind (QuietM.top (q_ret _)) (fun _ => TopM.pure _))
        · exact TopM.pure _
      | use sid x => exact TopM.pure _
      | calls sid f args =>
        exact TopM.bind (QuietM.top (q_callB env f args)) (fun _ => TopM.bind (NearM.top (n_mayFail env f)) (fun _ => TopM.pure _))
      | callsoff sid f args =>
        exact TopM.bind (QuietM.top (q_callB env f args)) (fun _ => TopM.bind (QuietM.top q_mayPass) (fun _ => TopM.pure _))
      | task sid body x t => exact TopM.bind (QuietM.top (q_checkTask g env body)) (fun _ => TopM.pure _)
      | putt sid x key e =>
        refine TopM.bind (NearM.top (n_regionE env key)) (fun kr => ?_)
        show TopM (match env.region.lookup x with
          | some t => do
            storeInto env sid (some t) e
            setCopy sid (match t with
              | .E k => if (kr.map Reg.ub).getD 0 > k then some (.depth k) else none
              | _ => some .home)
            pure env
          | none => reject)
        split
        · exact TopM.bind (NearM.top (n_storeInto _ _ _ _)) (fun _ => TopM.bind (QuietM.top (q_setCopy _ _)) (fun _ => TopM.pure _))
        · exact TopM.reject
      | remk sid x k => exact TopM.pure _
      | remt sid x key => exact TopM.bind (NearM.top (n_regionE env key)) (fun _ => TopM.pure _)
      | insx sid x e | setix sid x e => exact TopM.bind (NearM.top (n_storeText env _ _ e)) (fun _ => TopM.pure _)
      | setx sid x e => exact NearM.top (n_setText env _ x e)
      | raise sid => exact TopM.pure _
      | tryx sid m body handler sup =>
        intro b a b' h
        obtain ⟨u, b1, h1, h⟩ := bind_ok h
        obtain ⟨be, b2, h2, h⟩ := bind_ok h
        obtain ⟨pts, b3, h3, h⟩ := bind_ok h
        obtain ⟨he, b4, h4, h⟩ := bind_ok h
        exact (xtry_bracket (hB _ _) h1 h2 h3).2.2.2.trans ((hB _ _ _ _ _ h4).trans (TopM.pure _ _ _ _ h))
      | failoff sid => exact TopM.bind (QuietM.top q_mayPass) (fun _ => TopM.pure _)
      | setf sid x e | setin sid x e =>
        exact TopM.bind (NearM.top (n_setField env x e)) (fun _ => TopM.bind (QuietM.top (q_markOne x)) (fun _ => TopM.pure _))
      | insf sid x e =>
        show TopM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact TopM.bind (NearM.top (n_storeInto _ _ _ _)) (fun _ => TopM.pure _)
        · exact TopM.pure _
      | putf sid x k e =>
        show TopM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact TopM.bind (NearM.top (n_storeInto _ _ _ _)) (fun _ => TopM.pure _)
        · exact TopM.pure _
      | callm sid f args => exact TopM.bind (QuietM.top (q_callMB env f args)) (fun _ => TopM.bind (t_recordRaise _) (fun _ => TopM.pure _))
      | stop sid => exact TopM.bind (t_recordLeave _ _) (fun _ => TopM.pure _)
      | skip sid => exact TopM.bind (t_recordLeave _ _) (fun _ => TopM.pure _)
      | fail sid => exact TopM.bind (t_recordFail _) (fun _ => TopM.pure _)
      | loop sid body => exact hL _ _ _ _ _
      | each sid row key whole x body => exact TopM.bind (QuietM.top (q_rowTy _ _)) (fun _ => hL _ _ _ _ _)
      | tryf sid body handler =>
        intro b a b' h
        obtain ⟨u, b1, h1, h⟩ := bind_ok h
        obtain ⟨be, b2, h2, h⟩ := bind_ok h
        obtain ⟨pts, b3, h3, h⟩ := bind_ok h
        obtain ⟨he, b4, h4, h⟩ := bind_ok h
        exact (try_bracket (hB _ _) h1 h2 h3).2.2.2.trans ((hB _ _ _ _ _ h4).trans (TopM.pure _ _ _ _ h))
      | deflam sid x caps body => exact TopM.bind (QuietM.top (q_checkLam g caps body)) (fun _ => TopM.bind (QuietM.top (q_lamDeep env caps _)) (fun _ => TopM.pure _))
      | retlam sid caps body =>
        exact TopM.bind (QuietM.top (q_checkLam g caps body)) (fun _ => TopM.bind (QuietM.top (q_lamDeep env caps _)) (fun _ =>
          TopM.bind (QuietM.top (q_letGo _)) (fun _ => TopM.bind (QuietM.top (q_ret _)) (fun _ => TopM.pure _))))
      | callf sid f x => exact TopM.bind (QuietM.top (q_castB env _ _)) (fun _ => TopM.pure _)
      | usef sid f => exact TopM.bind (QuietM.top (q_castB env _ _)) (fun _ => TopM.pure _)
      | useg sid f => exact TopM.bind (QuietM.top (q_castB env _ _)) (fun _ => TopM.pure _)
      | usefs sid x =>
        refine TopM.bind (QuietM.top QuietM.get) (fun _ => ?_)
        split
        · exact TopM.reject
        · exact TopM.pure _
    · cases n with
      | zero => unfold loopIter; exact TopM.reject
      | succ n =>
        unfold loopIter
        intro b a b' h
        obtain ⟨u, b1, h1, h⟩ := bind_ok h
        obtain ⟨be, b2, h2, h⟩ := bind_ok h
        obtain ⟨ctx, b3, h3, h⟩ := bind_ok h
        refine (loop_bracket (hB _ _) h1 h2 h3).2.2.2.trans ?_
        dsimp only at h
        split at h
        · exact TopM.pure _ _ _ _ h
        · exact hL _ _ _ _ _ _ _ _ h

end Cufet
