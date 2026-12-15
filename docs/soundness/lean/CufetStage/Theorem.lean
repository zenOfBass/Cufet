import CufetStage.Nested
/-
The theorem of docs/SOUNDNESS.md, section 6, for the core: a typed program that checker B accepts,
run with the annotations it gives, never reaches a freed object, whatever its choices and whether
growth moves a buffer or not.
-/
namespace Cufet

theorem call_zero (p : Prog) (S : List (String × Summary)) (A : Ann) : SpecCall p S A 0 := by
  intro s ty c cs fr frs f fn sm vs _ _ _ _ _
  show ErrE .halt s
  exact rfl

/-- Lemmas 3, 4 and 5 at every budget, by induction on it. -/
theorem specs {p : Prog} {S : List (String × Summary)} {A : Ann} (hW : World p S A) :
    ∀ g, SpecExpr p S A g ∧ SpecCall p S A g ∧ SpecStmt p S A g ∧ SpecBlock p S A g ∧
      SpecLoop p S A g ∧ SpecEach p S A g
  | 0 => ⟨expr_zero p S A, call_zero p S A, stmt_zero p S A, block_zero p S A, loop_zero, each_zero⟩
  | g + 1 => by
    obtain ⟨hX, hC, hT, hB, hL, hH⟩ := specs hW g
    exact ⟨expr_step hX hC, call_step hW hB, stmt_step hW hX hC hB hL hH, block_step hW hT hB,
      loop_step hW hB hL, each_step hW hB hH⟩

theorem checkB_ok {p : Prog} {ann : Ann} (h : checkB p = (true, ann)) :
    ∃ S, certify p S ann = true := by
  unfold checkB at h
  cases hf : fixpoint p with
  | none => rw [hf] at h; cases h
  | some r =>
    obtain ⟨S, a⟩ := r
    rw [hf] at h
    simp only at h
    cases hc : certify p S a with
    | false => rw [hc] at h; cases h
    | true => rw [hc] at h; cases h; exact ⟨S, hc⟩

theorem mem_of_lookup {β : Type} : ∀ (l : List (String × β)) (x : String) (v : β), l.lookup x = some v → (x, v) ∈ l
  | [], _, _, h => by simp [List.lookup] at h
  | (y, w) :: l, x, v, h => by
    rw [lookup_cons] at h
    by_cases e : x = y
    · subst e; simp only [↓reduceIte, Option.some.injEq] at h; subst h; simp
    · simp only [e, ↓reduceIte] at h; exact List.mem_cons_of_mem _ (mem_of_lookup l x v h)

/-- What the certificate and the typing give: every function certified and typed, and the main
program checked. -/
theorem world_of {p : Prog} {S : List (String × Summary)} {A : Ann} (hc : certify p S A = true)
    (ht : typed p = true) :
    World p S A ∧ typedStmts p.funcs none false false [] p.main = true ∧
      ∃ e b, checkBody gasB emptyEnv p.main (bst0 p S A) = .ok (e, b) := by
  unfold certify at hc
  simp only [Bool.and_eq_true, List.all_eq_true] at hc
  obtain ⟨⟨hS, hF⟩, hM⟩ := hc
  unfold typed at ht
  simp only [Bool.and_eq_true, List.all_eq_true] at ht
  obtain ⟨hT, hTm⟩ := ht
  refine ⟨⟨hF, fun fn h => (hT fn h).1.1, fun fn h => (hT fn h).2, ?_, fun fn h => (hT fn h).1.2⟩, hTm, ?_⟩
  · intro f sm hl e
    have := hS _ (mem_of_lookup S f sm hl)
    simp [e] at this
  · cases hb : checkBody gasB emptyEnv p.main (bst0 p S A) with
    | error u => rw [hb] at hM; cases hM
    | ok r => exact ⟨r.1, r.2, rfl⟩

/-- The state a run starts in. -/
def initSt (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool) : St :=
  { funcs := p.funcs, ann := ann, realloc := realloc, strong := true,
    arenas := #[{}], stack := #[0], heap := #[], frames := [{ base := 0, scopes := [[]] }],
    override := none, fuel := 400, choices := choices, pos := 0, asked := 0 }

theorem run_eq (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool) :
    run p ann choices realloc =
      match EStateM.bind (runBlock gas0 p.main) (fun _ => EStateM.bind EStateM.get
          (fun s' => (if s'.strong then checkEverything else pure () : M Unit))) (initSt p ann choices realloc) with
      | .ok _ s => (.ok, s.asked)
      | .error .freed s => (.bad, s.asked)
      | .error _ s => (.ok, s.asked) := rfl

theorem envOK_empty : EnvOK emptyEnv [] :=
  ⟨fun _ => rfl, fun _ => Iff.rfl, fun _ h => by simp [emptyEnv] at h, fun _ _ h => by simp [emptyEnv] at h⟩

theorem inv_init (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool) (c : FC)
    (henv : c.env = emptyEnv) (hargs : c.args = []) :
    Inv (initSt p ann choices realloc) (fun _ => .S) [c] := by
  refine ⟨⟨?_, ?_, ?_⟩, ?_, rfl, by simp [initSt], ?_, trivial⟩
  · intro a ha; simp [initSt] at ha ⊢; omega
  · simp [initSt]
  · intro a h
    have : a = 0 := by simp [initSt] at h; omega
    subst this
    simp [initSt]
  · intro i hi; simp [initSt] at hi
  · refine ⟨by simp [initSt, henv, emptyEnv], by simp [keys], ?_, ?_, ?_, ?_⟩
    · intro x; simp [keys, henv, emptyEnv]
    · intro x; simp [henv, emptyEnv]
    · intro x t v h; simp [henv, emptyEnv] at h
    · intro i v h; simp [hargs] at h

/-- The theorem: a typed program that checker B accepts, run with the annotations it gives, reaches
no freed object, for every sequence of choices, with growth that moves a buffer or not. -/
theorem sound (p : Prog) (ann : Ann) (choices : Array Bool) (realloc : Bool)
    (hB : checkB p = (true, ann)) (ht : typed p = true) : (run p ann choices realloc).1 = .ok := by
  obtain ⟨S, hc⟩ := checkB_ok hB
  obtain ⟨hW, htm, e0, b0, hmain⟩ := world_of hc ht
  have hgas : gasB = 99999 + 1 := rfl
  rw [hgas] at hmain
  obtain ⟨after, hcs, _⟩ := checkBody_ok hmain
  obtain ⟨_, _, _, hBl, _, _⟩ := specs hW gas0
  have hrun : Run p ann (initSt p ann choices realloc) (fun _ => .S)
      { env := emptyEnv, args := [], T := b0.stores, R := b0.ret, O := b0.setone } [] { base := 0, scopes := [[]] } [] :=
    ⟨inv_init p ann choices realloc _ rfl rfl, rfl, rfl, rfl⟩
  have hres := hBl _ _ _ [] _ [] p.main [] none false false 99999 (bst0 p S ann) after b0 hrun (by simp) envOK_empty htm hcs
    ⟨rfl, rfl, rfl⟩ (fun _ h => h) (RetLe.refl _) (fun h => by cases h) rfl (fun h => h)
    (fun h => by cases h) (fun h => by cases h) (fun h => by cases h)
  rw [run_eq]
  cases h : runBlock gas0 p.main (initSt p ann choices realloc) with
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
