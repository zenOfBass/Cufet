import CufetSound.Nested
/-
The theorem of docs/SOUNDNESS.md, section 6, with objects of every shape, recursion, loops, function
values, maps of every shape, tasks, text and failures, passed off to a caller too: a typed program that checker B
accepts, run with the annotations it gives, never reaches a freed object, whatever its choices and
whether growth moves a buffer or not, on the runtime of 0.29.0 and on the one where a series grows in
its own arena alike.
-/
namespace Cufet

section
variable [Cert]

theorem fn_zero (p : Prog) (S : List (String × Summary)) (A : Ann) : SpecFn p S A 0 := by
  intro s ty c cs fr frs fn sm vs _ _ _
  exact Or.inl rfl

theorem call_zero (p : Prog) (S : List (String × Summary)) (A : Ann) : SpecCall p S A 0 := by
  intro s ty c cs fr frs f fn sm vs _ _ _ _
  exact Or.inl rfl

theorem cast_zero (p : Prog) (A : Ann) : SpecCast p A 0 := by
  intro s ty c cs fr frs v a _ _ _ _ _ _
  show ErrE .halt s
  exact rfl

theorem castAll_zero (p : Prog) (A : Ann) : SpecCastAll p A 0 := by
  intro s ty c cs fr frs vs _ _
  show ErrE .halt s
  exact rfl

/-- Lemmas 3, 4 and 5 at one budget. -/
structure Specs (p : Prog) (S : List (String × Summary)) (A : Ann) (g : Nat) : Prop where
  expr : SpecExpr p S A g
  fn : SpecFn p S A g
  call : SpecCall p S A g
  cast : SpecCast p A g
  castAll : SpecCastAll p A g
  stmt : SpecStmt p S A g
  block : SpecBlock p S A g
  loop : SpecLoop p S A g
  each : SpecEach p S A g

/-- Lemmas 3, 4 and 5 at every budget, by induction on it. -/
theorem specs {p : Prog} {S : List (String × Summary)} {A : Ann} (hW : World p S A) : ∀ g, Specs p S A g
  | 0 => ⟨expr_zero p S A, fn_zero p S A, call_zero p S A, cast_zero p A, castAll_zero p A, stmt_zero p S A,
      block_zero p S A, loop_zero, each_zero⟩
  | g + 1 => by
    have h := specs hW g
    exact ⟨expr_step h.expr h.call, fn_step hW h.block, call_step hW h.fn, cast_step hW h.fn,
      castAll_step h.cast h.castAll, stmt_step hW h.expr h.call h.block h.loop h.each h.cast h.castAll,
      block_step hW h.stmt h.block, loop_step hW h.block h.loop, each_step hW h.block h.each⟩

end

theorem checkB_ok {home : Bool} {p : Prog} {ann : Ann} (h : checkB home p = (true, ann)) :
    ∃ S, certify home p S ann = true := by
  unfold checkB at h
  cases hf : fixpoint home p with
  | none => rw [hf] at h; cases h
  | some r =>
    obtain ⟨S, a⟩ := r
    rw [hf] at h
    simp only at h
    cases hc : certify home p S a with
    | false => rw [hc] at h; cases h
    | true => rw [hc] at h; cases h; exact ⟨S, hc⟩

theorem mem_of_lookup {β : Type} : ∀ (l : List (String × β)) (x : String) (v : β), l.lookup x = some v → (x, v) ∈ l
  | [], _, _, h => by simp [List.lookup] at h
  | (y, w) :: l, x, v, h => by
    rw [lookup_cons] at h
    by_cases e : x = y
    · subst e; simp only [↓reduceIte, Option.some.injEq] at h; subst h; simp
    · simp only [e, ↓reduceIte] at h; exact List.mem_cons_of_mem _ (mem_of_lookup l x v h)

/-- What the certificate says of a function with no name, which is what every invariant means by it. -/
def lamOK (home : Bool) (p : Prog) (S : List (String × Summary)) (A : Ann) (caps : List (String × Ty))
    (body : List Stmt) (T : List Nat) : Prop :=
  (∀ c, c ∈ caps → c.2 ≠ .F) ∧ ∃ sm, sm.stores = T ∧
    @Certd ⟨fun _ _ _ => True, home⟩ p S A (lamFn caps body) sm

/-- What the certificate and the typing give: every function certified and typed, and the main
program checked. -/
theorem world_of {home : Bool} {p : Prog} {S : List (String × Summary)} {A : Ann} (hc : certify home p S A = true)
    (ht : typed p = true) :
    @World ⟨lamOK home p S A, home⟩ p S A ∧ typedStmts p.funcs none false false [] p.main = true ∧
      ∃ e b, checkBody gasB emptyEnv p.main (bst0 home p S A) = .ok (e, b) := by
  letI : Cert := ⟨lamOK home p S A, home⟩
  unfold certify at hc
  simp only [Bool.and_eq_true, List.all_eq_true] at hc
  obtain ⟨⟨hS, hF⟩, hM⟩ := hc
  unfold typed at ht
  simp only [Bool.and_eq_true, List.all_eq_true] at ht
  obtain ⟨hT, hTm⟩ := ht
  refine ⟨⟨fun fn sm h hs => certd_of (hT fn h).1.1 (hT fn h).2 (hT fn h).1.2 (hF fn h) hs, ?_, ?_⟩, hTm, ?_⟩
  · intro f sm hl e
    have := hS _ (mem_of_lookup S f sm hl)
    simp [e] at this
  · intro caps body T
    -- whether a function keeps to its summary does not turn on what its values are claimed to be
    constructor
    · rintro ⟨h1, sm, h2, h3, h4, h5, h6⟩; exact ⟨h1, sm, h2, h3, h4, h5, h6⟩
    · rintro ⟨h1, sm, h2, h3, h4, h5, h6⟩
      exact ⟨h1, sm, h2, @Certd.mk ⟨fun _ _ _ => True, home⟩ p S A _ sm h3 h4 h5 h6⟩
  · cases hb : checkBody gasB emptyEnv p.main (bst0 home p S A) with
    | error u => rw [hb] at hM; cases hM
    | ok r => exact ⟨r.1, r.2, rfl⟩

/-- The state a run starts in. -/
def initSt (home : Bool) (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool) : St :=
  { funcs := p.funcs, ann := ann, realloc := realloc, strong := true, home := home,
    arenas := #[{}], stack := #[0], heap := #[], frames := [{ base := 0, scopes := [[]] }],
    override := none, fuel := 400, choices := choices, pos := 0, asked := 0 }

theorem run_eq (home : Bool) (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool) :
    run home p ann choices realloc =
      match EStateM.bind (runBlock gas0 p.main) (fun _ => EStateM.bind EStateM.get
          (fun s' => (if s'.strong then checkEverything else pure () : M Unit))) (initSt home p ann choices realloc) with
      | .ok _ s => (.ok, s.asked)
      | .error .freed s => (.bad, s.asked)
      | .error _ s => (.ok, s.asked) := rfl

theorem envOK_empty : EnvOK emptyEnv [] :=
  ⟨fun _ => rfl, fun _ => Iff.rfl, fun _ h => by simp [emptyEnv] at h, fun _ _ h => by simp [emptyEnv] at h⟩

theorem inv_init [Cert] (home : Bool) (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool) (c : FC)
    (henv : c.env = emptyEnv) (hargs : c.args = []) :
    Inv (initSt home p ann choices realloc) (fun _ => .S) [c] := by
  refine ⟨⟨?_, ?_, ?_⟩, ?_, rfl, by simp [initSt], ?_, trivial⟩
  · intro a ha; simp [initSt] at ha ⊢; omega
  · simp [initSt]
  · intro a h
    have : a = 0 := by simp [initSt] at h; omega
    subst this
    simp [initSt]
  · intro i hi; simp [initSt] at hi
  · refine ⟨by simp [initSt, henv, emptyEnv], by simp [keys], ?_, ?_, ?_, ?_, ?_⟩
    · intro x; simp [keys, henv, emptyEnv]
    · intro x; simp [henv, emptyEnv]
    · intro x t v h; simp [henv, emptyEnv] at h
    · intro i v h; simp [hargs] at h
    · intro i v h; simp [hargs] at h

/-- The theorem: a typed program that checker B accepts, run with the annotations it gives, reaches
no freed object, for every sequence of choices, with growth that moves a buffer or not, on either
runtime. -/
theorem sound (home : Bool) (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool)
    (hB : checkB home p = (true, ann)) (ht : typed p = true) : (run home p ann choices realloc).1 = .ok := by
  obtain ⟨S, hc⟩ := checkB_ok hB
  letI : Cert := ⟨lamOK home p S ann, home⟩
  obtain ⟨hW, htm, e0, b0, hmain⟩ := world_of hc ht
  have hgas : gasB = 99999 + 1 := rfl
  rw [hgas] at hmain
  obtain ⟨after, hcs, _⟩ := checkBody_ok hmain
  have hBl := (specs hW gas0).block
  have hrun : Run p ann (initSt home p ann choices realloc) (fun _ => .S)
      { env := emptyEnv, args := [], T := b0.stores, R := b0.ret, O := b0.setone, D := b0.deep } [] { base := 0, scopes := [[]] } [] :=
    ⟨inv_init home p ann choices realloc _ rfl rfl, rfl, rfl, rfl⟩
  have hres := hBl _ _ _ [] _ [] p.main [] none false false 99999 (bst0 home p S ann) after b0 hrun (by simp) envOK_empty htm hcs
    ⟨rfl, rfl, rfl, rfl⟩ ⟨fun _ h => h, fun _ h => h⟩ (RetLe.refl _) (fun h => by cases h) rfl (fun h => h)
    (fun h => by cases h) (fun h => by cases h) (fun h => by cases h)
  rw [run_eq]
  cases h : runBlock gas0 p.main (initSt home p ann choices realloc) with
  | ok u s1 =>
    rw [h] at hres
    obtain ⟨_, _, _, hi1, _⟩ := hres
    rw [ebind_ok h, tail_run hi1]
  | error e s1 =>
    rw [h] at hres
    rw [ebind_err h]
    cases e with
    | freed => exact absurd rfl hres.1
    | halt => rfl
    | ret v => rfl
    | leave st => rfl
    | failed => rfl

end Cufet
