import CufetSound.Syntax
/-
Checker B of docs/SOUNDNESS.md, section 5, rules B1 to B12, for the core: `check_B` and `_B_body`
of `regions.py` on the programs the search writes with no words, giving the same verdict and the
same store annotations.
-/
namespace Cufet

/-- A region, a claim about the level of a series relative to the frame's base `b`. -/
inductive Reg where
  | E (k : Nat)         -- here(k): exactly b + k
  | M (k : Nat)         -- within(k): no deeper than b + k
  | A (i : Nat)         -- param(i): the series passed as parameter i
  | B (ps : List Nat)   -- under(P): no deeper than one of the parameters in P (sorted, no repeats)
  deriving DecidableEq, Repr, Inhabited

def Reg.ub : Reg → Nat
  | .E k => k
  | .M k => k
  | _ => 0

def Reg.weaken : Reg → Reg
  | .E k => .M k
  | .A i => .B [i]
  | r => r

/-- The sorted union of two sorted lists without repeats. -/
def union : List Nat → List Nat → List Nat
  | [], ys => ys
  | xs, [] => xs
  | x :: xs, y :: ys =>
    if x < y then x :: union xs (y :: ys)
    else if y < x then y :: union (x :: xs) ys
    else x :: union xs ys

def params : Reg → Option (List Nat)
  | .A i => some [i]
  | .B ps => some ps
  | _ => none

def joinR (r1 r2 : Reg) : Reg :=
  if r1 = r2 then r1 else
  match params r1, params r2 with
  | some p, some q => .B (union p q)
  | _, _ => .M (max r1.ub r2.ub)

def join : Option Reg → Option Reg → Option Reg
  | none, r => r
  | r, none => r
  | some a, some b => some (joinR a b)

/-- What a function returns, joined over its Returns: made here, no deeper than the caller, or
reached from its parameters. -/
inductive RetSum where
  | fresh
  | m0
  | reg (r : Reg)
  deriving DecidableEq, Repr, Inhabited

def joinRet : Option RetSum → Option RetSum → Option RetSum
  | none, b => b
  | a, none => a
  | some a, some b =>
    if a = b then some a else
    match a, b with
    | .reg x, .reg y => some (.reg (joinR x y))
    | _, _ => some .m0

structure Summary where
  ret : Option RetSum := none
  stores : List Nat := []
  deriving DecidableEq, Repr, Inhabited

structure Env where
  slot : List (String × Nat)
  region : List (String × Reg)
  types : List (String × Ty)
  d : Nat
  deriving Inhabited

structure BSt where
  funcs : List Func
  summaries : List (String × Summary)
  ann : Ann
  ret : Option RetSum
  stores : List Nat
  /-- In the certificate pass, the annotations are given, and each store must have its own. -/
  fixed : Option Ann := none
  deriving Inhabited

abbrev CM := StateT BSt (Except Unit)

def reject {α} : CM α := throw ()

def put {β} [BEq β] (l : List (String × β)) (x : String) (v : β) : List (String × β) :=
  (x, v) :: l.filter (·.1 != x)

def setAnn (sid : Nat) (ov : Option Nat) : CM Unit := do
  match (← get).fixed with
  | some a => if a.lookup sid == some ov then pure () else reject
  | none => modify fun s => { s with ann := (sid, ov) :: s.ann.filter (·.1 != sid) }

def addMut (i : Nat) : CM Unit :=
  modify fun s => { s with stores := union s.stores [i] }

def regionOf (env : Env) (x : String) : CM (Option Reg) := do
  if (env.types.lookup x).isNone then reject
  pure (env.region.lookup x)

/-- B8 and B9: a call of `f` on `args`. -/
def callB (env : Env) (f : String) (args : List String) : CM (Option Reg) := do
  let s ← get
  let some fn := s.funcs.find? (·.name == f) | reject
  let some sm := s.summaries.lookup f | reject
  for i in sm.stores do
    let some a := args[i]? | reject
    let r := env.region.lookup a
    if r = some (.E env.d) then continue
    match r with
    | some (.A j) => if env.d = 0 then addMut j else reject
    | _ => reject
  match fn.ret with
  | none => pure none
  | some _ =>
    match sm.ret with
    | some .fresh => pure (some (.E env.d))
    | none | some .m0 => pure (some (.M env.d))
    | some (.reg (.A i)) => match args[i]? with
      | some a => pure (env.region.lookup a)
      | none => reject
    | some (.reg (.B ps)) => do
      let mut out : Option Reg := none
      for i in ps do
        let some a := args[i]? | reject
        out := join out ((env.region.lookup a).map Reg.weaken)
      pure out
    | some (.reg _) => pure (some (.M env.d))

/-- B1, B2, B9: the region of a value. -/
def regionE (env : Env) : Expr → CM (Option Reg)
  | .num => pure none
  | .var x => regionOf env x
  | .new _ => pure (some (.E env.d))
  | .item x => do
    if env.types.lookup x != some .SS then return none
    pure ((env.region.lookup x).map Reg.weaken)
  | .call f args => callB env f args

/-- B5 to B7: a store of `e` into what has region `target`. -/
def storeInto (env : Env) (sid : Nat) (target : Option Reg) (e : Expr) : CM Unit := do
  let r ← regionE env e
  match target with
  | some (.E k) =>
    if (r.map Reg.ub).getD 0 > k ∧ r.isSome then reject
    setAnn sid (some k)
  | some (.A i) =>
    if (r.map Reg.ub).getD 0 > 0 ∧ r.isSome then reject
    addMut i
    setAnn sid (some 0)
  | _ => reject

def joinEnvs (env l r : Env) : Env :=
  { env with region := env.region.map fun (x, v) =>
      (x, ((join (l.region.lookup x) (r.region.lookup x)).getD v)) }

def dropNew (before after : Env) : Env :=
  let keep (x : String) := (before.slot.lookup x).isSome
  { after with slot := after.slot.filter (keep ·.1), region := after.region.filter (keep ·.1),
               types := after.types.filter (keep ·.1) }

mutual
  def checkBody : Nat → Env → List Stmt → CM Env
    | 0, _, _ => reject
    | g + 1, env, body => do
      let after ← checkStmts g env body
      pure (dropNew env after)

  def checkStmts : Nat → Env → List Stmt → CM Env
    | 0, _, _ => reject
    | _ + 1, env, [] => pure env
    | g + 1, env, s :: rest => do
      let env ← checkStmt g env s
      checkStmts g env rest

  def checkStmt : Nat → Env → Stmt → CM Env
    | 0, _, _ => reject
    | g + 1, env, st =>
      match st with
      | .define _ x t e => do
        let r ← regionE env e
        let env := { env with slot := put env.slot x env.d, types := put env.types x t }
        pure (match r with
          | some r => { env with region := put env.region x r }
          | none => env)
      | .set _ x e => do
        let r ← regionE env e
        match r with
        | some r =>
          let some sl := env.slot.lookup x | reject
          if r.ub > sl then reject
          pure { env with region := put env.region x r }
        | none => pure env
      | .ins sid x e | .seti sid x e => do
        match env.region.lookup x with
        | some t => do storeInto env sid (some t) e; pure env
        | none => pure env
      | .insitem sid x e => do
        let t ← regionE env (.item x)
        storeInto env sid t e
        pure env
      | .rabbit _ body => do
        let inner ← checkBody g { env with d := env.d + 1 } body
        pure { inner with d := env.d }
      | .ite _ yes no => do
        let l ← checkBody g env yes
        let r ← checkBody g env no
        pure (joinEnvs env l r)
      | .ret _ e => do
        let r ← regionE env e
        match r with
        | some r =>
          let norm := match r with
            | .E _ => RetSum.fresh
            | .M _ => RetSum.m0
            | r => RetSum.reg r
          modify fun s => { s with ret := joinRet s.ret (some norm) }
          pure env
        | none => pure env
      | .use _ _ => pure env
      | .calls _ f args => do
        let _ ← callB env f args
        pure env
end

def gasB : Nat := 100000

def paramEnv (fn : Func) : Env :=
  { slot := fn.params.map (·.1, 0),
    region := (fn.params.zip (List.range fn.params.length)).map fun ((x, _), i) => (x, .A i),
    types := fn.params, d := 0 }

/-- The certificate: with every function's summary `S` and every store's annotation `ann` given,
one pass over each body agrees with them. The theorem is about this. -/
def certify (p : Prog) (S : List (String × Summary)) (ann : Ann) : Bool :=
  let go : CM Unit := do
    for fn in p.funcs do
      let some sm := S.lookup fn.name | reject
      modify fun s => { s with ret := none, stores := [] }
      let _ ← checkBody gasB (paramEnv fn) fn.body
      let s ← get
      if joinRet sm.ret s.ret != sm.ret || union sm.stores s.stores != sm.stores then reject
    modify fun s => { s with ret := none, stores := [] }
    let _ ← checkBody gasB { slot := [], region := [], types := [], d := 0 } p.main
  match go.run { funcs := p.funcs, summaries := S, ann := [], ret := none, stores := [], fixed := some ann } with
  | .ok _ => true
  | .error () => false

/-- The fixed point of `check_B`: every function's summary and every store's annotation. -/
def fixpoint (p : Prog) : Option (List (String × Summary) × Ann) :=
  let go : CM Unit := do
    for fn in p.funcs do
      modify fun s => { s with funcs := s.funcs ++ [fn], summaries := put s.summaries fn.name {} }
      let mut done := false
      for _ in [0:30] do
        let env : Env := { slot := fn.params.map (·.1, 0),
                           region := (fn.params.zip (List.range fn.params.length)).map fun ((x, _), i) => (x, .A i),
                           types := fn.params, d := 0 }
        modify fun s => { s with ret := none, stores := [] }
        let _ ← checkBody gasB env fn.body
        let s ← get
        let some was := s.summaries.lookup fn.name | reject
        let grown : Summary := { ret := joinRet was.ret s.ret, stores := union was.stores s.stores }
        if grown = was then
          done := true
          break
        modify fun s => { s with summaries := put s.summaries fn.name grown }
      if !done then reject
    modify fun s => { s with ret := none, stores := [] }
    let _ ← checkBody gasB { slot := [], region := [], types := [], d := 0 } p.main
  match go.run { funcs := [], summaries := [], ann := [], ret := none, stores := [] } with
  | .ok ((), s) => some (s.summaries, s.ann)
  | .error () => none

/-- `check_B`: the verdict, and the annotations of the stores. It accepts only what its
certificate confirms. -/
def checkB (p : Prog) : Bool × Ann :=
  match fixpoint p with
  | some (S, ann) => if certify p S ann then (true, ann) else (false, [])
  | none => (false, [])

end Cufet
