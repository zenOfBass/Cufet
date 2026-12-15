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
  /-- A method that sets its receiver's field: what it puts there lives only as long as the caller. -/
  setone : Bool := false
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
  /-- The body checked is a method's, and whether it has set its receiver's field. -/
  method : Bool := false
  setone : Bool := false
  /-- For each loop being checked, innermost first: the regions at each `Stop` and each `Skip`. -/
  loops : List (List (List (String × Reg)) × List (List (String × Reg))) := []
  /-- For each Try being checked, innermost first: the regions at each point its body may fail. -/
  tries : List (List (List (String × Reg))) := []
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

def regionOf (env : Env) (x : String) : CM (Option Reg) :=
  if (env.types.lookup x).isNone then reject else pure (env.region.lookup x)

/-- B8: each parameter `f` stores into must be given a series exactly here, or, at this function's
top, one of its own parameters, which it then stores into too. -/
def checkMut (env : Env) (args : List String) : List Nat → CM Unit
  | [] => pure ()
  | i :: is => do
    let some a := args[i]? | reject
    match env.region.lookup a with
    | some (.E k) => if k = env.d then checkMut env args is else reject
    | some (.A j) => if env.d = 0 then do addMut j; checkMut env args is else reject
    | _ => reject

/-- B9, for a function whose results are reached from parameters in `ps`: the join of those
arguments' regions, weakened. -/
def joinArgs (env : Env) (args : List String) : List Nat → Option (Option Reg)
  | [] => some none
  | i :: is => do
    let a ← args[i]?
    let rest ← joinArgs env args is
    pure (join ((env.region.lookup a).map Reg.weaken) rest)

/-- B9: the region of a call's result, by the callee's summary; none where the checker refuses. -/
def callRes (env : Env) (args : List String) (fn : Func) (sm : Summary) : Option (Option Reg) :=
  match fn.ret with
  | none => some none
  | some _ =>
    match sm.ret with
    | some .fresh => some (some (.E env.d))
    | none | some .m0 => some (some (.M env.d))
    | some (.reg (.A i)) => args[i]?.map (env.region.lookup ·)
    | some (.reg (.B ps)) => joinArgs env args ps
    | some (.reg _) => some (some (.M env.d))

/-- B16: a method that sets its receiver's field, called on `args`. The receiver must be held
exactly here, or be this method's own `one` at its top, which then sets it too. After the call the
receiver leads to what the method put there: no deeper than here. -/
def checkRecv (env : Env) (recv : String) : CM Unit := do
  let s ← get
  if recv == "one" && s.method && env.d == 0 then
    modify fun s => { s with setone := true }
  else
    match env.slot.lookup recv with
    | some sl => if sl != env.d then reject else pure ()
    | none => reject

def setOne (env : Env) (args : List String) : CM Env :=
  match args with
  | recv :: _ => do
    checkRecv env recv
    pure { env with region := put env.region recv (.M env.d) }
  | [] => reject

/-- `Cast the method f on (x, a, ...)`: B16, then B8. -/
def callMB (env : Env) (f : String) (args : List String) : CM Env := do
  let s ← get
  let some _ := s.funcs.find? (·.name == f) | reject
  let some sm := s.summaries.lookup f | reject
  let env ← (if sm.setone then setOne env args else pure env : CM Env)
  checkMut env args sm.stores
  pure env

/-- B8 and B9: a call of `f` on `args`. -/
def callB (env : Env) (f : String) (args : List String) : CM (Option Reg) := do
  let s ← get
  let some fn := s.funcs.find? (·.name == f) | reject
  let some sm := s.summaries.lookup f | reject
  checkMut env args sm.stores
  match callRes env args fn sm with
  | some r => pure r
  | none => reject

/-- B1, B2, B9: the region of a value. -/
def regionE (env : Env) : Expr → CM (Option Reg)
  | .num => pure none
  | .var x => regionOf env x
  | .new _ => pure (some (.E env.d))
  | .item x =>
    if env.types.lookup x != some .SS && env.types.lookup x != some .SB then pure none
    else pure ((env.region.lookup x).map Reg.weaken)
  | .call f args => callB env f args
  -- B13: an object leads to the very series its field was given, and a field read is what the
  -- object carries
  | .newbox e => regionE env e
  | .field x => pure (env.region.lookup x)
  | .newcrate e => regionE env e
  | .inner x => pure (env.region.lookup x)

/-- B14: a field of `x` given `e`, as `becomes`: no deeper than `x`'s slot. -/
def setField (env : Env) (x : String) (e : Expr) : CM Env := do
  let r ← regionE env e
  match r with
  | some r =>
    match env.slot.lookup x with
    | some sl => if r.ub > sl then reject else pure { env with region := put env.region x r }
    | none => reject
  | none => pure env

/-- A method that sets a field of `one` sets its receiver. -/
def markOne (x : String) : CM Unit := do
  let s ← get
  if x == "one" && s.method then modify fun s => { s with setone := true } else pure ()

/-- B5 to B7: a store of `e` into what has region `target`. -/
def storeInto (env : Env) (sid : Nat) (target : Option Reg) (e : Expr) : CM Unit := do
  let r ← regionE env e
  match target with
  | some (.E k) =>
    if (r.map Reg.ub).getD 0 > k ∧ r.isSome then reject else setAnn sid (some k)
  | some (.A i) =>
    if (r.map Reg.ub).getD 0 > 0 ∧ r.isSome then reject else do
      addMut i
      setAnn sid (some 0)
  | _ => reject

def joinEnvs (env l r : Env) : Env :=
  { env with region := env.region.map fun (x, v) =>
      (x, ((join (l.region.lookup x) (r.region.lookup x)).getD v)) }

/-- Two maps of regions joined name by name, over the names of `a`. -/
def joined (a b : List (String × Reg)) : List (String × Reg) :=
  a.map fun (x, v) => (x, joinR v ((b.lookup x).getD v))

/-- A `Stop` or a `Skip`: the regions here, recorded for the innermost loop. -/
def recordLeave (stop : Bool) (r : List (String × Reg)) : CM Unit :=
  modify fun s => { s with loops := match s.loops with
    | (stops, skips) :: rest => (if stop then (stops ++ [r], skips) else (stops, skips ++ [r])) :: rest
    | [] => [] }

/-- A point the innermost Try may fail from: the regions here. -/
def recordFail (r : List (String × Reg)) : CM Unit :=
  modify fun s => { s with tries := match s.tries with
    | pts :: rest => (pts ++ [r]) :: rest
    | [] => [] }

/-- A loop's record opened, and closed: what it holds. -/
def pushLoop : CM Unit := modify fun s => { s with loops := ([], []) :: s.loops }

def popLoop : CM (List (List (String × Reg)) × List (List (String × Reg))) := do
  let s ← get
  set { s with loops := s.loops.tail }
  pure (s.loops.headD ([], []))

/-- A Try's record opened, and closed: what it holds. -/
def pushTry : CM Unit := modify fun s => { s with tries := [] :: s.tries }

def popTry : CM (List (List (String × Reg))) := do
  let s ← get
  set { s with tries := s.tries.tail }
  pure (s.tries.headD [])

/-- What a loop over the series named `x` gives its row: its type, by the series'. -/
def rowTy (env : Env) (x : String) : CM Ty :=
  match env.types.lookup x with
  | some .SS => pure .S
  | some .SB => pure .B
  | _ => reject

/-- B21: after a Try, each name has the join of the body's end and the handler's. -/
def tryEnd (env bodyEnv handlerEnv : Env) : Env :=
  { env with region := env.region.map fun (x, v) =>
      (x, joinR ((bodyEnv.region.lookup x).getD v) ((handlerEnv.region.lookup x).getD v)) }

/-- A loop's row: its name, its type, and its region, if it has one. -/
def withRow (env : Env) : Option (String × Ty × Option Reg) → Env
  | none => env
  | some (x, t, r) =>
    let env := { env with slot := put env.slot x env.d, types := put env.types x t }
    match r with
    | some r => { env with region := put env.region x r }
    | none => env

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
          if r.ub > sl then reject else pure { env with region := put env.region x r }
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
      -- B14: a field set, as `becomes`, bounded by the name's slot; on a method's `one`, recorded
      | .setf _ x e | .setin _ x e => do
        let env ← setField env x e
        markOne x
        pure env
      -- B15: a store into the series a box leads to, judged by the box's region
      | .insf sid x e => do
        match env.region.lookup x with
        | some t => do storeInto env sid (some t) e; pure env
        | none => pure env
      | .callm _ f args => callMB env f args
      | .stop _ => do recordLeave true env.region; pure env
      | .skip _ => do recordLeave false env.region; pure env
      | .fail _ => do recordFail env.region; pure env
      | .loop _ body => loopIter g 30 env env.region body none
      | .each _ row x body => do
        let t ← rowTy env x
        loopIter g 30 env env.region body (some (row, t, (env.region.lookup x).map Reg.weaken))
      -- B21: the handler starts from the join of the regions before the Try and at every point its
      -- body may fail; after it, a name has the join of the body's end and the handler's
      | .tryf _ body handler => do
        pushTry
        let bodyEnv ← checkBody g env body
        let points ← popTry
        let handlerEnv ← checkBody g { env with region := points.foldl joined env.region } handler
        pure (tryEnd env bodyEnv handlerEnv)

  /-- B18 to B20: a loop's body to a fixed point. The regions at its head are those before it, joined
  with those at the end of a turn and at every `Skip`, until a turn changes nothing; after it, those
  joined with every `Stop`. -/
  def loopIter : Nat → Nat → Env → List (String × Reg) → List Stmt → Option (String × Ty × Option Reg) → CM Env
    | 0, _, _, _, _, _ => reject
    | _ + 1, 0, _, _, _, _ => reject
    | g + 1, n + 1, env, head, body, row => do
      pushLoop
      let inner ← checkBody g (withRow { env with region := head } row) body
      let ctx ← popLoop
      let after := ctx.2.foldl joined (joined head inner.region)
      if after = head then
        pure { env with region := ctx.1.foldl joined head }
      else loopIter g n env after body row
end

def gasB : Nat := 100000

/-- Each parameter's region: it is the series passed as parameter `k`, `k + 1`, … -/
def paramRegions : Nat → List (String × Ty) → List (String × Reg)
  | _, [] => []
  | k, (x, _) :: ps => (x, .A k) :: paramRegions (k + 1) ps

def paramEnv (fn : Func) : Env :=
  { slot := fn.params.map (·.1, 0), region := paramRegions 0 fn.params, types := fn.params, d := 0 }

/-- The checker's state for the certificate: summaries and annotations given, nothing found yet. -/
def bst0 (p : Prog) (S : List (String × Summary)) (ann : Ann) : BSt :=
  { funcs := p.funcs, summaries := S, ann := [], ret := none, stores := [], fixed := some ann }

def emptyEnv : Env := { slot := [], region := [], types := [], d := 0 }

/-- One function's body, checked once against its summary. -/
def certifyFn (p : Prog) (S : List (String × Summary)) (ann : Ann) (fn : Func) : Bool :=
  match S.lookup fn.name with
  | none => false
  | some sm =>
    match checkBody gasB (paramEnv fn) fn.body { bst0 p S ann with method := isMethod fn.name } with
    | .ok (_, b) => joinRet sm.ret b.ret == sm.ret && union sm.stores b.stores == sm.stores &&
        (!b.setone || sm.setone)
    | .error _ => false

/-- The certificate: with every function's summary `S` and every store's annotation `ann` given,
one pass over each body agrees with them. The theorem is about this. -/
def certify (p : Prog) (S : List (String × Summary)) (ann : Ann) : Bool :=
  -- a result no deeper than one of no parameters: the fixpoint never makes one (a parameter set
  -- starts as one parameter and only grows), and B9 would give such a call no region
  S.all (fun b => b.2.ret != some (.reg (.B []))) &&
  p.funcs.all (certifyFn p S ann) &&
  (match checkBody gasB emptyEnv p.main (bst0 p S ann) with
   | .ok _ => true
   | .error _ => false)

/-- The fixed point of `check_B`: every function's summary and every store's annotation. -/
def fixpoint (p : Prog) : Option (List (String × Summary) × Ann) :=
  let go : CM Unit := do
    for fn in p.funcs do
      modify fun s => { s with funcs := s.funcs ++ [fn], summaries := put s.summaries fn.name {} }
      let mut done := false
      for _ in [0:30] do
        let env : Env := paramEnv fn
        modify fun s => { s with ret := none, stores := [], setone := false, method := isMethod fn.name }
        let _ ← checkBody gasB env fn.body
        let s ← get
        let some was := s.summaries.lookup fn.name | reject
        let grown : Summary := { ret := joinRet was.ret s.ret, stores := union was.stores s.stores,
                                 setone := was.setone || s.setone }
        if grown = was then
          done := true
          break
        modify fun s => { s with summaries := put s.summaries fn.name grown }
      if !done then reject
    modify fun s => { s with ret := none, stores := [], setone := false, method := false }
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
