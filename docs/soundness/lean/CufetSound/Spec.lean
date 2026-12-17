import CufetSound.Expr
import CufetSound.OnePres
/-
What the main induction proves of each part of the machine, at each budget `g`: Lemmas 3, 4 and 5
of section 6, for calls, values, statements and blocks.
-/
namespace Cufet

variable [Cert]

/-- The checker's state in the certificate: the program's functions, the summaries, the fixed
annotations, and the runtime. -/
def GoodB (p : Prog) (S : List (String × Summary)) (A : Ann) (b : BSt) : Prop :=
  b.funcs = p.funcs ∧ b.summaries = S ∧ b.fixed = some A ∧ b.home = Cert.home

theorem GoodB.grow {p : Prog} {S : List (String × Summary)} {A : Ann} {b b' : BSt} (h : GoodB p S A b)
    (hg : Grows b b') : GoodB p S A b' :=
  ⟨hg.1.trans h.1, hg.2.1.trans h.2.1, hg.2.2.1.trans h.2.2.1, hg.2.2.2.2.2.2.2.1.trans h.2.2.2⟩

/-- A function and a summary of it: typed, and its body, checked from its parameters, keeps to the
summary. -/
structure Certd (p : Prog) (S : List (String × Summary)) (A : Ann) (fn : Func) (sm : Summary) : Prop where
  params : distinctNames (fn.params.map (·.1)) = true
  typedF : typedStmts p.funcs fn.ret false false fn.params fn.body = true
  recv : receiverOK fn = true
  body : ∃ cg b0 envE bb, GoodB p S A b0 ∧ b0.method = isMethod fn.name ∧ b0.pass = fallible fn.name ∧ b0.loops = [] ∧ b0.tries = [] ∧ b0.xtries = [] ∧
    checkStmts cg (paramEnv fn) fn.body b0 = .ok (envE, bb) ∧
    (∀ i, i ∈ bb.stores → i ∈ sm.stores) ∧ RetLe bb.ret sm.ret ∧ (bb.setone = true → sm.setone = true) ∧
    (∀ i, i ∈ bb.deep → i ∈ sm.deep) ∧ (∀ i, i ∈ bb.casts → i ∈ sm.casts)

/-- What the theorem assumes of the program: every function keeps to its summary, and what the
certificate says of a function with no name is that it does too. -/
structure World (p : Prog) (S : List (String × Summary)) (A : Ann) : Prop where
  cert : ∀ fn sm, fn ∈ p.funcs → S.lookup fn.name = some sm → Certd p S A fn sm
  noEmpty : NoEmptyB S
  lam : ∀ caps body sm, Cert.ok caps body sm ↔ Certd p S A (lamFn caps body) sm

/-- The parameters the checker has recorded as stored into, and as cast, below the top or at it, are in
the function's summary. -/
def Within (b : BSt) (c : FC) : Prop := (∀ i, i ∈ b.stores → i ∈ c.T) ∧ (∀ i, i ∈ b.deep → i ∈ c.D) ∧
  (∀ i, i ∈ b.casts → i ∈ c.K)

omit [Cert] in
theorem Within.back {b b' : BSt} {c : FC} (h : Within b' c) (hg : Grows b b') : Within b c :=
  ⟨fun i hi => h.1 i (hg.2.2.2.1 i hi), fun i hi => h.2.1 i (hg.2.2.2.2.2.2.1 i hi),
    fun i hi => h.2.2 i (hg.2.2.2.2.2.2.2.2.2 i hi)⟩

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
    (∀ t, Rt = some t → valOK s' ty' t v ∧ Kept v) ∧ s'.funcs = s0.funcs ∧ s'.fix = s0.fix ∧
    Keeps s0 s' (fr.base + 1) ∧ RecvOK c fr'.scopes s' ty' fr.base

/-- What a statement or a block leaves when it ends normally: the frame still well formed, with
the environment the checker computed, and its scopes below the top one as they were. -/
def PostS (s0 : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame)
    (env' : Env) (s' : St) : Prop :=
  ∃ ty' fr', Extends s0 ty ty' ∧ Inv s' ty' ({ c with env := env' } :: cs) ∧ s'.frames = fr' :: frs ∧
    fr'.base = fr.base ∧ (fr'.scopes.drop 1).map keys = (fr.scopes.drop 1).map keys ∧
    fr'.scopes.length = fr.scopes.length ∧ s'.stack = s0.stack ∧ s'.funcs = s0.funcs ∧
    s'.fix = s0.fix ∧ Keeps s0 s' s0.stack.size

/-- What the checker recorded of the innermost loop's `Stop`s (or `Skip`s), and of the points the
innermost Try may fail from; outside any Try, a function that may fail passes a failure off from
anywhere. -/
def leaves (b : BSt) (st : Bool) (R : RegMap) : Prop :=
  ∃ p rest, b.loops = p :: rest ∧ R ∈ (if st then p.1 else p.2)

def fails (b : BSt) (R : RegMap) : Prop :=
  (∃ pts rest, b.tries = pts :: rest ∧ R ∈ pts) ∨ (b.tries = [] ∧ b.pass = true)

/-- The same for a point that may raise an exception; outside any Try that catches one, a raise may
leave the function from anywhere. -/
def raises (b : BSt) (R : RegMap) : Prop :=
  b.xtries = [] ∨ ∃ pts rest, b.xtries = pts :: rest ∧ R ∈ pts

/-- What every region map recorded says of a method's receiver, which its caller is given back (B16). -/
abbrev OneAt (c : FC) (R : RegMap) : Prop := c.meth = true → c.O = false → R.lookup "one" = some (.A 0)

/-- The regions here are recorded as a point that may raise (B44). -/
def RaiseHere (c : FC) (b : BSt) : Prop := raises b c.env.region ∧ OneAt c c.env.region

/-- The state with the running frame cut back to its `n` outermost scopes. -/
def cut (s : St) (fr : Frame) (frs : List Frame) (n : Nat) : St :=
  { s with frames := { fr with scopes := fr.scopes.drop (fr.scopes.length - n) } :: frs }

/-- A `Stop`, a `Skip`, a failure or an exception on its way out: with the scopes opened since cut away, the frame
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
  (e = .failed → ∃ R, fails b' R ∧ Left s0 ty c cs fr frs sm R s') ∧
  (∀ o, e = .raised o → ∃ R, raises b' R ∧ OneAt c R ∧ Left s0 ty c cs fr frs sm R s')

variable (p : Prog) (S : List (String × Summary)) (A : Ann)

/-- The common precondition of a frame running: well formed, the program's functions, the
annotations. -/
def Run (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fr : Frame) (frs : List Frame) : Prop :=
  Inv s ty (c :: cs) ∧ s.frames = fr :: frs ∧ s.funcs = p.funcs ∧ s.fix = (A, Cert.home)

/-- What a statement that gives no name anything leaves. -/
def Same (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (s' : St) : Prop :=
  ∃ ty', Extends s ty ty' ∧ Inv s' ty' (c :: cs) ∧ s'.frames = s.frames ∧
    s'.stack = s.stack ∧ s'.funcs = s.funcs ∧ s'.fix = s.fix ∧ Keeps s s' s.stack.size

/-- A call that gives nothing back: the run stopped itself, or a function that may fail passed a
failure off, and the caller is as a call leaves it. -/
def ErrFn (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (f : String) (e : Stop) (s' : St) : Prop :=
  e = .halt ∨ (e = .failed ∧ fallible f = true ∧ Same s ty c cs s') ∨ ((∃ o, e = .raised o) ∧ Same s ty c cs s')

/-- The same where the function is run: an exception out of it carries what a method left in its receiver. -/
def ErrCall (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fn : Func) (sm : Summary) (vs : List Val) (e : Stop)
    (s' : St) : Prop :=
  e = .halt ∨ (e = .failed ∧ fallible fn.name = true ∧ Same s ty c cs s') ∨
    ∃ o, e = .raised o ∧ ∃ ty', Extends s ty ty' ∧ Inv s' ty' (c :: cs) ∧ s'.frames = s.frames ∧
      s'.stack = s.stack ∧ s'.funcs = s.funcs ∧ s'.fix = s.fix ∧ Keeps s s' s.stack.size ∧
      RecvRes fn sm vs s' ty' (s.stack.size - 1) o

/-- A function value cast that gives nothing back: the run stopped itself, or it raised. -/
def ErrC (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (e : Stop) (s' : St) : Prop :=
  e = .halt ∨ ((∃ o, e = .raised o) ∧ Same s ty c cs s')

/-- The same for a value: a failure is one the checker recorded here, or lets leave the function. -/
def ErrX (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (b' : BSt) (e : Stop) (s' : St) : Prop :=
  e = .halt ∨ (e = .failed ∧ fails b' c.env.region ∧ Same s ty c cs s') ∨ ((∃ o, e = .raised o) ∧ Same s ty c cs s')

/-- B8 and B26 for the values a function is called on: each typed as its parameter, alive no deeper
than the top, and at it where the function stores into it; a function value with what it stores into
at the top, and storing into nothing it captured where the function casts it deeper. -/
def ArgsFit (s : St) (ty : Nat → Ty) (fn : Func) (sm : Summary) (vs : List Val) : Prop :=
  vs.length = fn.params.length ∧
  (∀ i v, vs[i]? = some v → (∃ q, fn.params[i]? = some q ∧ valOK s ty q.2 v) ∧
      ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ s.stack.size - 1 ∧
        (i ∈ sm.stores → l = s.stack.size - 1)) ∧
  FnArgs s (s.stack.size - 1) sm.casts sm.deep vs

/-- What a call of `fn` on `vs` leaves. -/
def CallPost (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (fn : Func) (sm : Summary) (vs : List Val)
    (r : Val × Option Val) (s' : St) : Prop :=
  ∃ ty', Extends s ty ty' ∧ Inv s' ty' (c :: cs) ∧ s'.frames = s.frames ∧
    s'.stack = s.stack ∧ s'.funcs = s.funcs ∧ s'.fix = s.fix ∧ Keeps s s' s.stack.size ∧
    (∀ t, fn.ret = some t → valOK s' ty' t r.1 ∧ Kept r.1) ∧ retClaim s' (s.stack.size - 1) vs sm.ret r.1 ∧
    RecvRes fn sm vs s' ty' (s.stack.size - 1) r.2

/-- Lemma 5: a function's body run on values `vs` that the checker allowed. -/
def SpecFn (g : Nat) : Prop :=
  ∀ s ty c cs fr frs fn sm vs, Run p A s ty c cs fr frs → Certd p S A fn sm → ArgsFit s ty fn sm vs →
    match enterF g fn vs s with
    | .ok r s' => CallPost s ty c cs fn sm vs r s'
    | .error e s' => ErrCall s ty c cs fn sm vs e s'

/-- The same for a function of the program, called by its name. -/
def SpecCall (g : Nat) : Prop :=
  ∀ s ty c cs fr frs f fn sm vs, Run p A s ty c cs fr frs →
    p.funcs.find? (·.name == f) = some fn → S.lookup f = some sm → ArgsFit s ty fn sm vs →
    match callF g f vs s with
    | .ok r s' => CallPost s ty c cs fn sm vs r s'
    | .error e s' => ErrCall s ty c cs fn sm vs e s'

/-- Each thing the function value `v`, cast on `a`, stores into is on top, as is each that a function it
captured and casts stores into (B24, B42); and `R` is true of what its summary says it gives back. -/
def CastFit (s : St) (v a : Val) (R : Option RetSum → List Val → Prop) : Prop :=
  ∀ caps body env vs, v = .clo caps body env (mkCaps vs) → ∃ sm, Cert.ok caps body sm ∧
    (0 ∈ sm.stores → AtLev s (s.stack.size - 1) a) ∧
    StoV (AtLev s (s.stack.size - 1)) (fun _ => False) sm 0 (mkCaps vs) ∧ R sm.ret vs

/-- What a cast leaves, and gives back: a series of number, or nothing, as some summary `R` is true of says. -/
def CastPost (s : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (a : Val) (R : Option RetSum → List Val → Prop)
    (r : Val) (s' : St) : Prop :=
  ∃ ty', Extends s ty ty' ∧ Inv s' ty' (c :: cs) ∧ s'.frames = s.frames ∧
    s'.stack = s.stack ∧ s'.funcs = s.funcs ∧ s'.fix = s.fix ∧ Keeps s s' s.stack.size ∧
    valOK s' ty' .S r ∧ (refs r = [] ∨ ∃ ret vs, R ret vs ∧ retClaim s' (s.stack.size - 1) (a :: vs) ret r)

/-- B24: a function value cast. -/
def SpecCast (g : Nat) : Prop :=
  ∀ s ty c cs fr frs v a R, Run p A s ty c cs fr frs → valOK s ty .F v → Live s v → valOK s ty .SS a → Live s a →
    CastFit s v a R →
    match castF g v a s with
    | .ok r s' => CastPost s ty c cs a R r s'
    | .error e s' => ErrC s ty c cs e s'

/-- Functions that store into nothing they captured, each cast on a new series. -/
def SpecCastAll (g : Nat) : Prop :=
  ∀ s ty c cs fr frs vs, Run p A s ty c cs fr frs → (∀ v, v ∈ vs → valOK s ty .F v ∧ Live s v ∧ Kept v) →
    match castAll g vs s with
    | .ok _ s' => Same s ty c cs s'
    | .error e s' => ErrC s ty c cs e s'

/-- Lemma 3: a value the checker accepted. -/
def SpecExpr (g : Nat) : Prop :=
  ∀ s ty c cs fr frs e Γ et r b b', Run p A s ty c cs fr frs → EnvOK c.env Γ →
    typeE p.funcs Γ e = some et → regionE c.env e b = .ok (r, b') → GoodB p S A b →
    Within b' c →
    match evalE g e s with
    | .ok v s' => PostE s ty c cs r et v s'
    | .error e s' => ErrX s ty c cs b' e s'

/-- Lemma 4: a statement the checker accepted. -/
def SpecStmt (g : Nat) : Prop :=
  ∀ s ty c cs fr frs st Γ Γ' Rt lp tr cg b env' b', Run p A s ty c cs fr frs → fr.scopes ≠ [] → EnvOK c.env Γ →
    typedStmt p.funcs Rt lp tr Γ st = some Γ' → checkStmt cg c.env st b = .ok (env', b') → GoodB p S A b →
    Within b' c → RetLe b'.ret c.R →
    OneOK c.meth c.O c.env → b.method = c.meth → (b'.setone = true → c.O = true) →
    (lp = true → b.loops ≠ []) → (tr = true → b.tries ≠ []) → RecOK c.meth c.O b → RaiseHere c b →
    match step g st s with
    | .ok _ s' => PostS s ty c cs fr frs env' s'
    | .error e s' => ErrS s ty c cs fr frs Rt false b' e s'

/-- Lemma 4, for a sequence of statements. -/
def SpecBlock (g : Nat) : Prop :=
  ∀ s ty c cs fr frs body Γ Rt lp tr cg b env' b', Run p A s ty c cs fr frs → fr.scopes ≠ [] → EnvOK c.env Γ →
    typedStmts p.funcs Rt lp tr Γ body = true → checkStmts cg c.env body b = .ok (env', b') → GoodB p S A b →
    Within b' c → RetLe b'.ret c.R →
    OneOK c.meth c.O c.env → b.method = c.meth → (b'.setone = true → c.O = true) →
    (lp = true → b.loops ≠ []) → (tr = true → b.tries ≠ []) → RecOK c.meth c.O b →
    match runBlock g body s with
    | .ok _ s' => PostS s ty c cs fr frs env' s'
    | .error e s' => ErrS s ty c cs fr frs Rt false b' e s'

end Cufet
