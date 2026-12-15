import CufetStage.Expr
import CufetStage.OnePres
/-
What the main induction proves of each part of the machine, at each budget `g`: Lemmas 3, 4 and 5
of section 6, for calls, values, statements and blocks.
-/
namespace Cufet

/-- What the theorem assumes of the program: it is typed, and the certificate holds. -/
structure World (p : Prog) (S : List (String × Summary)) (A : Ann) : Prop where
  cert : ∀ fn, fn ∈ p.funcs → certifyFn p S A fn = true
  params : ∀ fn, fn ∈ p.funcs → distinctNames (fn.params.map (·.1)) = true
  typedF : ∀ fn, fn ∈ p.funcs → typedStmts p.funcs fn.ret false false fn.params fn.body = true
  noEmpty : NoEmptyB S
  recv : ∀ fn, fn ∈ p.funcs → receiverOK fn = true

/-- The checker's state in the certificate: the program's functions, the summaries, the fixed
annotations. -/
def GoodB (p : Prog) (S : List (String × Summary)) (A : Ann) (b : BSt) : Prop :=
  b.funcs = p.funcs ∧ b.summaries = S ∧ b.fixed = some A

/-- A method's receiver as the method leaves it: `one` holds a box no deeper than the frame's base,
and, if the summary says the method never sets it, leading only where the caller's box did. -/
abbrev RecvOK (c : FC) (scs : List (List (String × Val))) (s : St) (ty : Nat → Ty) (base : Nat) : Prop :=
  c.meth = true → ∃ w, lookupIn scs "one" = some w ∧ valOK s ty .B w ∧
    (∀ j, j ∈ refs w → ∃ l, objLev s j = some l ∧ l ≤ base) ∧
    (c.O = false → ∀ j, j ∈ refs w → ∃ v0, c.args[0]? = some v0 ∧ j ∈ refs v0)

/-- What a call leaves in its receiver, for a method; nothing for any other function. -/
abbrev RecvRes (fn : Func) (sm : Summary) (vs : List Val) (s : St) (ty : Nat → Ty) (top : Nat) (o : Option Val) : Prop :=
  (isMethod fn.name = false → o = none) ∧
  (isMethod fn.name = true → ∃ w, o = some w ∧ valOK s ty .B w ∧
    (∀ j, j ∈ refs w → ∃ l, objLev s j = some l ∧ l ≤ top) ∧
    (sm.setone = false → ∀ j, j ∈ refs w → ∃ v0, vs[0]? = some v0 ∧ j ∈ refs v0))

/-- A value returned (`Return`) on its way out of the frame `fr`, a statement at depth `c.env.d`:
every frame below well formed, the stack up to the frame's base as it was, and the value as the
function's summary says. -/
def RetPost (s0 : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame)
    (Rt : Option Ty) (v : Val) (s' : St) : Prop :=
  ∃ ty' fr', Extends s0 ty ty' ∧ ArenaOK s' ∧ HeapOK s' ty' ∧ s'.override = none ∧
    s'.frames = fr' :: frs ∧ FramesOK s' ty' frs cs fr.base ∧
    s'.stack.size - 1 = fr.base + c.env.d ∧ 0 < s'.stack.size ∧
    s'.stack.toList.take (fr.base + 1) = s0.stack.toList.take (fr.base + 1) ∧
    ArgsOK s' fr.base c.args ∧ retClaim s' fr.base c.args c.R v ∧
    (∀ t, Rt = some t → valOK s' ty' t v) ∧ s'.funcs = s0.funcs ∧ s'.ann = s0.ann ∧
    Keeps s0 s' (fr.base + 1) ∧ RecvOK c fr'.scopes s' ty' fr.base

/-- What a statement or a block leaves when it ends normally: the frame still well formed, with
the environment the checker computed, and its scopes below the top one as they were. -/
def PostS (s0 : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame)
    (env' : Env) (s' : St) : Prop :=
  ∃ ty' fr', Extends s0 ty ty' ∧ Inv s' ty' ({ c with env := env' } :: cs) ∧ s'.frames = fr' :: frs ∧
    fr'.base = fr.base ∧ (fr'.scopes.drop 1).map keys = (fr.scopes.drop 1).map keys ∧
    fr'.scopes.length = fr.scopes.length ∧ s'.stack = s0.stack ∧ s'.funcs = s0.funcs ∧
    s'.ann = s0.ann ∧ Keeps s0 s' s0.stack.size

/-- What the checker recorded of the innermost loop's `Stop`s (or `Skip`s), and of the points the
innermost Try may fail from. -/
def leaves (b : BSt) (st : Bool) (R : RegMap) : Prop :=
  ∃ p rest, b.loops = p :: rest ∧ R ∈ (if st then p.1 else p.2)

def fails (b : BSt) (R : RegMap) : Prop := ∃ pts rest, b.tries = pts :: rest ∧ R ∈ pts

/-- The state with the running frame cut back to its `n` outermost scopes. -/
def cut (s : St) (fr : Frame) (frs : List Frame) (n : Nat) : St :=
  { s with frames := { fr with scopes := fr.scopes.drop (fr.scopes.length - n) } :: frs }

/-- A `Stop`, a `Skip` or a failure on its way out: with the scopes opened since cut away, the frame
is as a statement leaves it, at the regions `R` recorded where it began. With `sm`, the names are
just those there were. -/
def Left (s0 : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame)
    (sm : Bool) (R : RegMap) (s' : St) : Prop :=
  ∃ fr' E, s'.frames = fr' :: frs ∧ PostS s0 ty c cs fr frs E (cut s' fr' frs fr.scopes.length) ∧
    Stable c.env E ∧ (∀ y, (E.types.lookup y).isSome → E.region.lookup y = R.lookup y) ∧
    (sm = true → ∀ y, (E.slot.lookup y).isSome → (c.env.slot.lookup y).isSome)

def ErrS (s0 : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame)
    (Rt : Option Ty) (sm : Bool) (b' : BSt) (e : Stop) (s' : St) : Prop :=
  e ≠ .freed ∧ (∀ v, e = .ret v → RetPost s0 ty c cs fr frs Rt v s') ∧
  (∀ st, e = .leave st → ∃ R, leaves b' st R ∧ Left s0 ty c cs fr frs sm R s') ∧
  (e = .failed → ∃ R, fails b' R ∧ Left s0 ty c cs fr frs sm R s')

variable (p : Prog) (S : List (String × Summary)) (A : Ann)

/-- The common precondition of a frame running: well formed, the program's functions, the
annotations. -/
def Run (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame) : Prop :=
  Inv s ty (c :: cs) ∧ s.frames = fr :: frs ∧ s.funcs = p.funcs ∧ s.ann = A

/-- Lemma 5: a call of `fn`, summarised by `sm`, on values `vs` that B8 allowed. -/
def SpecCall (g : Nat) : Prop :=
  ∀ s ty c cs fr frs f fn sm vs, Run p A s ty c cs fr frs →
    p.funcs.find? (·.name == f) = some fn → S.lookup f = some sm → vs.length = fn.params.length →
    (∀ i v, vs[i]? = some v → (∃ q, fn.params[i]? = some q ∧ valOK s ty q.2 v) ∧
      ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ s.stack.size - 1 ∧
        (i ∈ sm.stores → l = s.stack.size - 1)) →
    match callF g f vs s with
    | .ok r s' => ∃ ty', Extends s ty ty' ∧ Inv s' ty' (c :: cs) ∧ s'.frames = s.frames ∧
        s'.stack = s.stack ∧ s'.funcs = s.funcs ∧ s'.ann = s.ann ∧ Keeps s s' s.stack.size ∧
        (∀ t, fn.ret = some t → valOK s' ty' t r.1) ∧ retClaim s' (s.stack.size - 1) vs sm.ret r.1 ∧
        RecvRes fn sm vs s' ty' (s.stack.size - 1) r.2
    | .error e s' => ErrE e s'

/-- Lemma 3: a value the checker accepted. -/
def SpecExpr (g : Nat) : Prop :=
  ∀ s ty c cs fr frs e Γ et r b b', Run p A s ty c cs fr frs → EnvOK c.env Γ →
    typeE p.funcs Γ e = some et → regionE c.env e b = .ok (r, b') → GoodB p S A b →
    (∀ i, i ∈ b'.stores → i ∈ c.T) →
    match evalE g e s with
    | .ok v s' => PostE s ty c cs r et v s'
    | .error e s' => ErrE e s'

/-- Lemma 4: a statement the checker accepted. -/
def SpecStmt (g : Nat) : Prop :=
  ∀ s ty c cs fr frs st Γ Γ' Rt lp tr cg b env' b', Run p A s ty c cs fr frs → fr.scopes ≠ [] → EnvOK c.env Γ →
    typedStmt p.funcs Rt lp tr Γ st = some Γ' → checkStmt cg c.env st b = .ok (env', b') → GoodB p S A b →
    (∀ i, i ∈ b'.stores → i ∈ c.T) → RetLe b'.ret c.R →
    OneOK c.meth c.O c.env → b.method = c.meth → (b'.setone = true → c.O = true) →
    (lp = true → b.loops ≠ []) → (tr = true → b.tries ≠ []) → RecOK c.meth c.O b →
    match step g st s with
    | .ok _ s' => PostS s ty c cs fr frs env' s'
    | .error e s' => ErrS s ty c cs fr frs Rt false b' e s'

/-- Lemma 4, for a sequence of statements. -/
def SpecBlock (g : Nat) : Prop :=
  ∀ s ty c cs fr frs body Γ Rt lp tr cg b env' b', Run p A s ty c cs fr frs → fr.scopes ≠ [] → EnvOK c.env Γ →
    typedStmts p.funcs Rt lp tr Γ body = true → checkStmts cg c.env body b = .ok (env', b') → GoodB p S A b →
    (∀ i, i ∈ b'.stores → i ∈ c.T) → RetLe b'.ret c.R →
    OneOK c.meth c.O c.env → b.method = c.meth → (b'.setone = true → c.O = true) →
    (lp = true → b.loops ≠ []) → (tr = true → b.tries ≠ []) → RecOK c.meth c.O b →
    match runBlock g body s with
    | .ok _ s' => PostS s ty c cs fr frs env' s'
    | .error e s' => ErrS s ty c cs fr frs Rt false b' e s'

end Cufet
