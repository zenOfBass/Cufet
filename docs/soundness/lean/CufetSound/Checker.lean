import CufetSound.Frames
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
  (b'.method = b.method ∧ (b.setone = true → b'.setone = true))

theorem Grows.refl (b : BSt) : Grows b b := ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, rfl, fun h => h⟩

theorem Grows.trans {a b c : BSt} (h1 : Grows a b) (h2 : Grows b c) : Grows a c :=
  ⟨h2.1.trans h1.1, h2.2.1.trans h1.2.1, h2.2.2.1.trans h1.2.2.1,
   fun i h => h2.2.2.2.1 i (h1.2.2.2.1 i h), h1.2.2.2.2.1.trans h2.2.2.2.2.1,
   h2.2.2.2.2.2.1.trans h1.2.2.2.2.2.1, fun h => h2.2.2.2.2.2.2 (h1.2.2.2.2.2.2 h)⟩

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
  exact ⟨rfl, rfl, rfl, fun j hj => mem_union_left _ _ _ hj, RetLe.refl _, rfl, fun h => h⟩

theorem g_setAnn (sid : Nat) (ov : Option Nat) : GrowsM (setAnn sid ov) := by
  unfold setAnn
  apply GrowsM.bind GrowsM.get
  intro b
  split
  · split
    · exact GrowsM.pure _
    · exact GrowsM.reject
  · apply g_modify
    intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, rfl, fun h => h⟩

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
    · apply GrowsM.bind (g_checkMut env args _)
      intro _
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

theorem g_regionE (env : Env) : ∀ e : Expr, GrowsM (regionE env e)
  | .num => GrowsM.pure _
  | .var x => g_regionOf env x
  | .new t => GrowsM.pure _
  | .item x => by
    show GrowsM (if env.types.lookup x != some .SS && env.types.lookup x != some .SB then pure none
      else pure ((env.region.lookup x).map Reg.weaken))
    split <;> exact GrowsM.pure _
  | .call f args => g_callB env f args
  | .newbox e => g_regionE env e
  | .field x => GrowsM.pure _
  | .newcrate e => g_regionE env e
  | .inner x => GrowsM.pure _

theorem g_setone_mark : GrowsM (modify fun s : BSt => { s with setone := true } : CM Unit) := by
  apply g_modify; intro b; exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.refl _, rfl, fun _ => rfl⟩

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
    · refine GrowsM.bind ?_ (fun env' => GrowsM.bind (g_checkMut env' args _) (fun _ => GrowsM.pure _))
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
  split
  · split
    · exact GrowsM.reject
    · exact g_setAnn _ _
  · split
    · exact GrowsM.reject
    · exact GrowsM.bind (g_addMut _) (fun _ => g_setAnn _ _)
  · exact GrowsM.reject

theorem g_ret (r : RetSum) : GrowsM (modify fun s : BSt => { s with ret := joinRet s.ret (some r) } : CM Unit) := by
  apply g_modify
  intro b
  exact ⟨rfl, rfl, rfl, fun _ h => h, RetLe.joinRet_left _ _, rfl, fun h => h⟩

theorem g_checks : ∀ g : Nat,
    (∀ env body, GrowsM (checkBody g env body)) ∧
    (∀ env body, GrowsM (checkStmts g env body)) ∧
    (∀ env st, GrowsM (checkStmt g env st))
  | 0 => ⟨fun _ _ => by unfold checkBody; exact GrowsM.reject,
          fun _ _ => by unfold checkStmts; exact GrowsM.reject,
          fun _ _ => by unfold checkStmt; exact GrowsM.reject⟩
  | g + 1 => by
    obtain ⟨hB, hS, hT⟩ := g_checks g
    refine ⟨fun env body => ?_, fun env body => ?_, fun env st => ?_⟩
    · unfold checkBody
      exact GrowsM.bind (hS env body) (fun _ => GrowsM.pure _)
    · cases body with
      | nil => unfold checkStmts; exact GrowsM.pure _
      | cons st rest =>
        unfold checkStmts
        exact GrowsM.bind (hT env st) (fun env' => hS env' rest)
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
        · exact GrowsM.bind (g_ret _) (fun _ => GrowsM.pure _)
        · exact GrowsM.pure _
      | use sid x => exact GrowsM.pure _
      | calls sid f args =>
        exact GrowsM.bind (g_callB env f args) (fun _ => GrowsM.pure _)
      | setf sid x e | setin sid x e =>
        exact GrowsM.bind (g_setField env x e) (fun _ => GrowsM.bind (g_markOne x) (fun _ => GrowsM.pure _))
      | insf sid x e =>
        show GrowsM (match env.region.lookup x with
          | some t => do storeInto env sid (some t) e; pure env
          | none => pure env)
        split
        · exact GrowsM.bind (g_storeInto _ _ _ _) (fun _ => GrowsM.pure _)
        · exact GrowsM.pure _
      | callm sid f args => exact g_callMB env f args

end Cufet
