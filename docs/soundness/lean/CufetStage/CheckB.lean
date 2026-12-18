import CufetStage.Syntax
/-
Checker B of docs/SOUNDNESS.md, section 5, rules B1 to B45: `check_B` and `_B_body` of
`regions.py` on the programs the search writes with the words `Syntax.lean` names, giving the same
verdict and the same store annotations, on either runtime (`home`).
-/
namespace Cufet

/-- Where a capture that is stored into was when its function was made: as a region says it, when it
says it exactly. -/
inductive Spot where
  | here (k : Nat)
  | par (i : Nat)
  | lost
  deriving DecidableEq, Repr, Inhabited

/-- A part of what a function value may give back (B43): made where it is cast, or no deeper; its
argument, or reached through it; a capture, where that was when the function was made, or reached
through one; or anything, for a function nothing is known of. -/
inductive Piece where
  | here
  | below
  | arg
  | under
  | at (k : Nat)
  | within (k : Nat)
  | par (i : Nat)
  | pars (ps : List Nat)
  | any
  /-- Not a part: it may give back something it captured, or casts one it captured that may (B33). -/
  | shares
  deriving DecidableEq, Repr, Inhabited

/-- A region, a claim about the level of a series relative to the frame's base `b`. -/
inductive Reg where
  | E (k : Nat)         -- here(k): exactly b + k
  | M (k : Nat)         -- within(k): no deeper than b + k
  | A (i : Nat)         -- param(i): the series passed as parameter i
  | B (ps : List Nat)   -- under(P): no deeper than one of the parameters in P (sorted, no repeats)
  /-- A function value: whether it may store into its argument, where each capture it may store into
  was when it was made, which of this function's parameters it may be, and where its env is, joined
  with what it captured (`B []` when it captured nothing); and the parts of what it gives back. Where
  it casts a function it captured, what that one may store into and may be is among its own (B42). The
  model keeps the functions it may be, and reads these things from them. -/
  | F (arg : Bool) (spots : List Spot) (pars : List Nat) (base : Reg) (res : List Piece)
  deriving DecidableEq, Repr, Inhabited

def Reg.ub : Reg → Nat
  | .E k => k
  | .M k => k
  | .F _ _ _ b _ => b.ub
  | _ => 0

def Reg.weaken : Reg → Reg
  | .E k => .M k
  | .A i => .B [i]
  | .F a sp ps b res => .F a sp ps b.weaken res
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

def joinSpots {α : Type} [BEq α] (a b : List α) : List α := a ++ b.filter fun s => !a.contains s

/-- The join of two regions, as they say where a thing is. -/
def joinP (r1 r2 : Reg) : Reg :=
  if r1 = r2 then r1 else
  match params r1, params r2 with
  | some p, some q => .B (union p q)
  | _, _ => .M (max r1.ub r2.ub)

/-- The same for where two function values' envs are, where `B []` says there is none. -/
def joinB (r1 r2 : Reg) : Reg :=
  if r1 = .B [] then r2 else
  if r2 = .B [] then r1 else joinP r1 r2

/-- The join of two regions. One of a function value and one of none, which no typed program joins, is
a function value that may not be cast. -/
def joinR (r1 r2 : Reg) : Reg :=
  if r1 = r2 then r1 else
  match r1, r2 with
  | .F a sp ps b res, .F a' sp' ps' b' res' => .F (a || a') (joinSpots sp sp') (union ps ps') (joinB b b') (joinSpots res res')
  | .F _ _ _ _ _, _ => .F true [.lost] [] (joinP r1 r2) [.any]
  | _, .F _ _ _ _ _ => .F true [.lost] [] (joinP r1 r2) [.any]
  | _, _ => joinP r1 r2

/-- Where what a region speaks of is, forgetting what a function value does. -/
def Reg.place : Reg → Reg
  | .F _ _ _ b _ => if b = .B [] then .M 0 else b
  | r => r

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
    | .reg x, .reg y => some (.reg (joinP x y))
    | _, _ => some .m0

structure Summary where
  ret : Option RetSum := none
  stores : List Nat := []
  /-- A method that sets its receiver's field: what it puts there lives only as long as the caller. -/
  setone : Bool := false
  /-- The function parameters it casts below its top, keeps, or hands on so. -/
  deep : List Nat := []
  /-- The function parameters it casts, or hands to a function. -/
  casts : List Nat := []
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
  /-- The same for each Try with an exception handler: the regions at each point its body may raise. -/
  xtries : List (List (List (String × Reg))) := []
  deep : List Nat := []
  casts : List Nat := []
  /-- The body checked is a function's with no name, which may not cast a series of them. -/
  inLam : Bool := false
  /-- The body checked is a function's that may fail: outside any Try, a failure may be passed off. -/
  pass : Bool := false
  /-- The runtime is the one where a series grows in its own arena. -/
  home : Bool := false
  deriving Inhabited

abbrev CM := StateT BSt (Except Unit)

def reject {α} : CM α := throw ()

def put {β} [BEq β] (l : List (String × β)) (x : String) (v : β) : List (String × β) :=
  (x, v) :: l.filter (·.1 != x)

def setAnn (sid : Nat) (ov : Option Nat) : CM Unit := do
  match (← get).fixed with
  | some a => if a.ov.lookup sid == some ov then pure () else reject
  | none => modify fun s => { s with ann := { s.ann with ov := (sid, ov) :: s.ann.ov.filter (·.1 != sid) } }

/-- Where a store's text is copied, or that it is not. -/
def setCopy (sid : Nat) (to : Option Dest) : CM Unit := do
  match (← get).fixed with
  | some a => if a.cp.lookup sid == some to then pure () else reject
  | none => modify fun s => { s with ann := { s.ann with cp := (sid, to) :: s.ann.cp.filter (·.1 != sid) } }

def addMut (i : Nat) : CM Unit :=
  modify fun s => { s with stores := union s.stores [i] }

def addDeep (ps : List Nat) : CM Unit :=
  modify fun s => { s with deep := union s.deep ps }

/-- The function parameters among `ps` are cast, or handed to a function. -/
def addCasts (ps : List Nat) : CM Unit :=
  modify fun s => { s with casts := union s.casts ps }

/-- A store the function being cast may make into what has region `r`: exactly here, or, at this
function's top, one of its own parameters, which it then stores into too. -/
def exactlyHere (env : Env) : Option Reg → CM Unit
  | some (.E k) => if k = env.d then pure () else reject
  | some (.A j) => if env.d = 0 then addMut j else reject
  | _ => reject

def Spot.reg : Spot → Option Reg
  | .here k => some (.E k)
  | .par i => some (.A i)
  | .lost => none

/-- Each capture a function value may store into, judged here. -/
def judgeSpots (env : Env) : List Spot → CM Unit
  | [] => pure ()
  | sp :: rest => do
    exactlyHere env sp.reg
    judgeSpots env rest

/-- A function value that stores into its argument, cast on what has region `arg`. -/
def argHere (env : Env) (a : Bool) (arg : Option Reg) : CM Unit :=
  if a then exactlyHere env arg else pure ()

/-- A function parameter cast or handed on here: below this function's top, it is recorded. -/
def deepHere (env : Env) (ps : List Nat) : CM Unit :=
  if env.d > 0 then addDeep ps else pure ()

/-- B24: the function value with region `f` cast on what has region `arg`. -/
def castB (env : Env) (f arg : Option Reg) : CM Unit :=
  match f with
  | some (.F a sp ps _ _) => do
    argHere env a arg
    judgeSpots env sp
    deepHere env ps
    addCasts ps
  | _ => reject

/-- B25: a function value kept where nothing follows it, in a series or handed back, may not store
into what it captured. Any other value may. -/
def letGo : Reg → CM Unit
  | .F _ sp ps _ _ => if sp = [] then addDeep ps else reject
  | _ => pure ()

/-- B26 and B42: a function value cast below the top of the function it is handed to or captured by, or
kept there, may not store into what it captured. -/
def letDeep : Reg → CM Unit
  | .F _ sp ps _ _ => if sp = [] then addDeep ps else reject
  | _ => pure ()

/-- B26: a function value with region `f` handed to a function, as though cast here; `deep` says the
function casts it below its top. -/
def handOne (env : Env) (deep : Bool) (f : Option Reg) : CM Unit :=
  match f with
  | some (.F a sp pars b res) => do
    (if deep then letDeep (.F a sp pars b res) else pure () : CM Unit)
    deepHere env pars
    judgeSpots env sp
    addCasts pars
  | _ => reject

/-- The same for each argument of a call that is a function value; `deep` are the parameters the
callee casts below its top, and `j` the first parameter's place. -/
def handOver (env : Env) (deep : List Nat) : Nat → List (String × Ty) → List String → CM Unit
  | _, [], _ => pure ()
  | _, _ :: _, [] => pure ()
  | j, p :: ps, a :: args => do
    (if p.2 = .F then handOne env (deep.contains j) (env.region.lookup a) else pure () : CM Unit)
    handOver env deep (j + 1) ps args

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
    pure (join ((env.region.lookup a).map fun r => r.place.weaken) rest)

/-- B27: a function value this function knows nothing of, but where it is. -/
def unknownF (b : Reg) : Reg := .F true [] [] b [.any]

/-- A call's result that is a function value: one not known here, even where it is an argument's
region that says where it is. -/
def asFn (env : Env) : Option Reg → Option Reg
  | some (.F _ _ _ b _) => some (unknownF b)
  | some b => some (unknownF b)
  | none => some (unknownF (.M env.d))

/-- B9: the region of a call's result, by the callee's summary; none where the checker refuses. -/
def placeRes (env : Env) (args : List String) (fn : Func) (sm : Summary) : Option (Option Reg) :=
  match fn.ret with
  | none => some none
  | some _ =>
    match sm.ret with
    | some .fresh => some (some (.E env.d))
    | none | some .m0 => some (some (.M env.d))
    | some (.reg (.A i)) => args[i]?.map (env.region.lookup ·)
    | some (.reg (.B ps)) => joinArgs env args ps
    | some (.reg _) => some (some (.M env.d))

def callRes (env : Env) (args : List String) (fn : Func) (sm : Summary) : Option (Option Reg) :=
  if fn.ret = some .F then (placeRes env args fn sm).map (asFn env) else placeRes env args fn sm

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
  let some fn := s.funcs.find? (·.name == f) | reject
  let some sm := s.summaries.lookup f | reject
  handOver env sm.deep 0 fn.params args
  let env ← (if sm.setone then setOne env args else pure env : CM Env)
  checkMut env args sm.stores
  pure env

/-- B8 and B9: a call of `f` on `args`. -/
def callB (env : Env) (f : String) (args : List String) : CM (Option Reg) := do
  let s ← get
  let some fn := s.funcs.find? (·.name == f) | reject
  let some sm := s.summaries.lookup f | reject
  handOver env sm.deep 0 fn.params args
  checkMut env args sm.stores
  match callRes env args fn sm with
  | some r => pure r
  | none => reject

/-- A point the innermost Try may fail from: the regions here. -/
def recordFail (r : List (String × Reg)) : CM Unit :=
  modify fun s => { s with tries := match s.tries with
    | pts :: rest => (pts ++ [r]) :: rest
    | [] => [] }

/-- B21: a call of `f` written bare. One that may fail is in a Try, which it may fail into from here,
after the call's own effects. (The language allows it nowhere else.) -/
def mayFail (env : Env) (f : String) : CM Unit := do
  let s ← get
  if fallible f then (if s.tries = [] then reject else recordFail env.region) else pure ()

/-- B29: a failure passed off leaves this function, so nothing is recorded. (The language allows it
only in a function that may fail, outside any Try.) -/
def mayPass : CM Unit := do
  let s ← get
  if s.tries = [] ∧ s.pass = true then pure () else reject

/-- Where a part of what a function value gives back is: the function cast here on what has region
`arg`, its env in `base`. -/
def Piece.reg (d : Nat) (arg base : Reg) : Piece → Reg
  | .here => .E d
  | .below => .M d
  | .arg => arg
  | .under => arg.weaken
  | .at k => .E k
  | .within k => .M k
  | .par i => .A i
  | .pars ps => .B ps
  | .any | .shares => .M (max d (max arg.ub base.ub))

/-- B43: what a function value gives back, cast on what has region `arg`. -/
def castRes (env : Env) (f arg : Option Reg) : Option Reg :=
  let arg := arg.getD (.M 0)
  match f with
  | some (.F _ _ _ b res) => some (match res.filter (· ≠ .shares) with
    | p :: ps => ps.foldl (fun r q => joinR r (q.reg env.d arg b)) (p.reg env.d arg b)
    | [] => .M (max env.d (max arg.ub b.ub)))
  | some r => some (.M (max env.d (max arg.ub r.ub)))
  | none => some (.M (max env.d arg.ub))

/-- B1, B2, B9: the region of a value. -/
def regionE (env : Env) : Expr → CM (Option Reg)
  | .num => pure none
  | .var x => regionOf env x
  | .new _ => pure (some (.E env.d))
  | .item x =>
    if env.types.lookup x = some .SF then pure ((env.region.lookup x).map fun r => unknownF r.weaken)
    else if env.types.lookup x != some .SS && env.types.lookup x != some .SB && env.types.lookup x != some .SX && env.types.lookup x != some .ST then pure none
    else pure ((env.region.lookup x).map Reg.weaken)
  | .call f args => do
    let r ← callB env f args
    mayFail env f
    pure r
  -- B13: an object leads to the very series its field was given, and a field read is what the
  -- object carries
  | .newbox e => regionE env e
  | .field x => pure (env.region.lookup x)
  | .newcrate e => regionE env e
  | .inner x => pure (env.region.lookup x)
  | .off f args => do
    let r ← callB env f args
    mayPass
    pure r
  -- B28: what the call gives, or the default, worked out after it
  -- B38, and B31 through a pouch: an element of what the object leads to
  | .itemf x => pure ((env.region.lookup x).map Reg.weaken)
  | .entryf x _ e => do
    let r ← regionE env e
    pure (join ((env.region.lookup x).map Reg.weaken) r)
  | .newk _ => pure (some (.E env.d))
  | .entryt x key e => do
    let _ ← regionE env key
    let r ← regionE env e
    pure (join ((env.region.lookup x).map Reg.weaken) r)
  | .orelse f args e => do
    let r ← callB env f args
    let r' ← regionE env e
    pure (join r r')
  | .castg f x => do
    castB env (env.region.lookup f) (env.region.lookup x)
    pure (castRes env (env.region.lookup f) (env.region.lookup x))
  -- B31: an element of the map, or the default
  | .entry x _ e => do
    let r ← regionE env e
    pure (join ((env.region.lookup x).map Reg.weaken) r)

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

/-- B5 to B7: a store of `e` into what has region `target`. On the runtime where a series grows in its
own arena, a number may be stored anywhere. -/
def storeInto (env : Env) (sid : Nat) (target : Option Reg) (e : Expr) : CM Unit := do
  let r ← regionE env e
  (match r with
    | some r => letGo r
    | none => pure ())
  if (← get).home && r.isNone then pure () else
  match target with
  | some (.E k) =>
    if (r.map Reg.ub).getD 0 > k ∧ r.isSome then reject else setAnn sid (some k)
  | some (.A i) =>
    if (r.map Reg.ub).getD 0 > 0 ∧ r.isSome then reject else do
      addMut i
      setAnn sid (some 0)
  | _ => reject

/-- B35: a text stored into what has region `target`. Into a series exactly here, it is copied there
first when it may be deeper; into any other, into the arena that one is in. Never refused, and nothing
is recorded as stored into. It is a rule for the runtime where a series grows in its own arena: on that
of 0.29.0 nothing says where a series not exactly here would grow, so there the store is refused. -/
def storeText (env : Env) (sid : Nat) (target : Option Reg) (e : Expr) : CM Unit := do
  let r ← regionE env e
  match r, target with
  | some r, some (.E k) => do
    setAnn sid (some k)
    setCopy sid (if r.ub > k then some (.depth k) else none)
  | some _, some _ => do
    if (← get).home then (do setAnn sid (some 0); setCopy sid (some .home)) else reject
  | _, _ => reject

/-- B36: `x becomes e.`, a text: copied to the slot of `x` when it may be deeper, and then exactly
there. -/
def setText (env : Env) (sid : Nat) (x : String) (e : Expr) : CM Env := do
  let r ← regionE env e
  match r, env.slot.lookup x with
  | some r, some sl =>
    if r.ub > sl then do
      setAnn sid none
      setCopy sid (some (.depth sl))
      pure { env with region := put env.region x (.E sl) }
    else do
      setCopy sid none
      pure { env with region := put env.region x r }
  | _, _ => reject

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

/-- B44: a point the innermost Try with an exception handler may be raised to from: the regions here. -/
def recordRaise (r : List (String × Reg)) : CM Unit :=
  modify fun s => { s with xtries := match s.xtries with
    | pts :: rest => (pts ++ [r]) :: rest
    | [] => [] }

def pushXTry : CM Unit := modify fun s => { s with xtries := [] :: s.xtries }

def popXTry : CM (List (List (String × Reg))) := do
  let s ← get
  set { s with xtries := s.xtries.tail }
  pure (s.xtries.headD [])

/-- What a loop over the series named `x` gives its row: its type, by the series'. -/
def rowTy (env : Env) (x : String) : CM Ty :=
  match env.types.lookup x with
  | some .SS => pure .S
  | some .SB => pure .B
  | some .SF => pure .F
  | some .SX => pure .X
  | some .ST => pure .T
  | some .MS => pure .S
  | some .MM => pure .MS
  | some .MB => pure .B
  | some .MT => pure .S
  | _ => reject

/-- The region of a loop's row over a series with region `r`: an element of it (B2, B27). -/
def rowReg (t : Ty) (r : Reg) : Reg := if t = .F then unknownF r.weaken else r.weaken

/-- Where a capture with region `r` is, for a function that stores into it. -/
def spotOf : Option Reg → Spot
  | some (.E k) => .here k
  | some (.A i) => .par i
  | _ => .lost

/-- Where a captured value is, its env if it is a function. -/
def capBase : Option Reg → Reg
  | some (.F _ _ _ b _) => b
  | some r => r
  | none => .B []

/-- What a captured function value may store into that it captured, and which parameters it may be. -/
def capSpots : Option Reg → List Spot
  | some (.F _ sp _ _ _) => sp
  | _ => []

def capPars : Option Reg → List Nat
  | some (.F _ _ ps _ _) => ps
  | _ => []

/-- What gives a capture back, or something reached through it: where the capture is now. -/
def pieceOf : Option Reg → Piece
  | some (.E k) => .at k
  | some (.M k) => .within k
  | some (.A i) => .par i
  | some (.B ps) => .pars ps
  | _ => .any

/-- The parts of what a function with no name gives back, by what its Returns do (B9). -/
def piecesOf (at_ : Nat → Option Reg) : Option RetSum → List Piece
  | some .fresh => [.here]
  | none | some .m0 => [.below]
  | some (.reg (.A 0)) => [.arg]
  | some (.reg (.A (i + 1))) => [pieceOf (at_ i)]
  | some (.reg (.B ps)) => ps.map fun
    | 0 => .under
    | i + 1 => pieceOf ((at_ i).map Reg.weaken)
  | some (.reg _) => [.below]

/-- B33: whether what it gives back may be something it captured. -/
def givesCapture (caps : List (String × Ty)) : Option RetSum → Bool
  | some .m0 => !caps.isEmpty
  | some (.reg (.A (_ + 1))) => true
  | some (.reg (.B ps)) => ps.any (· ≠ 0)
  | _ => false

/-- B33: whether a captured function value may give back what that one captured. -/
def capShares : Option Reg → Bool
  | some (.F _ _ _ _ res) => res.contains .shares
  | _ => false

/-- B23: the region of a function with no name made here, capturing `caps`, with what its body was
found to do (0 is its argument, `i + 1` its `i`-th capture). B42: what a function it captured and casts
stores into, and may be, is among its own. -/
def lamRegAt (env : Env) (caps : List (String × Ty)) (T : Summary) (at_ : Nat → Option Reg) : Reg :=
  let fns := (T.casts ++ T.deep).filter (· ≠ 0)
  .F (T.stores.contains 0)
    (fns.foldl (fun acc i => joinSpots acc (capSpots (at_ (i - 1))))
      ((T.stores.filter (· ≠ 0)).foldl (fun acc i => joinSpots acc [spotOf (at_ (i - 1))]) []))
    (fns.foldl (fun acc i => union acc (capPars (at_ (i - 1)))) [])
    (if caps.isEmpty then .B [] else caps.foldl (fun r x => joinB r (capBase (env.region.lookup x.1))) (.E env.d))
    (piecesOf at_ T.ret ++ if givesCapture caps T.ret || fns.any (fun i => capShares (at_ (i - 1))) then [.shares] else [])

/-- The same, each capture's region the one its name has here. -/
def lamReg (env : Env) (caps : List (String × Ty)) (T : Summary) : Reg :=
  lamRegAt env caps T fun i => (caps[i]?).bind fun x => env.region.lookup x.1

/-- B42: a captured function that the one made here casts below its top, keeps, or hands on so, may
store into nothing it captured. -/
def lamDeep (env : Env) (caps : List (String × Ty)) : List Nat → CM Unit
  | [] => pure ()
  | i :: is => do
    (if i = 0 then pure () else
      match (caps[i - 1]?).bind fun x => env.region.lookup x.1 with
      | some r => letDeep r
      | none => pure () : CM Unit)
    lamDeep env caps is

/-- B21: after a Try, each name has the join of the body's end and the handler's. -/
def tryEnd (env bodyEnv handlerEnv : Env) : Env :=
  { env with region := env.region.map fun (x, v) =>
      (x, joinR ((bodyEnv.region.lookup x).getD v) ((handlerEnv.region.lookup x).getD v)) }

/-- B44: after a Try whose exception handler raises again, each name has its region at the body's end. -/
def tryBody (env bodyEnv : Env) : Env :=
  { env with region := env.region.map fun (x, v) => (x, (bodyEnv.region.lookup x).getD v) }

/-- The names a loop gives its row of a container with region `r`, their types and their regions: an
element of it (B19), and for a map keyed by text its key, one too (B40). -/
def rowsOf (row : String) (t : Ty) (key : Option String) (r : Option Reg) : List (String × Ty × Option Reg) :=
  (row, t, r.map (rowReg t)) :: (match key with
    | some k => [(k, .X, r.map Reg.weaken)]
    | none => [])

/-- A loop's row: each of its names defined. -/
def withRow (env : Env) : List (String × Ty × Option Reg) → Env
  | [] => env
  | (x, t, r) :: rest =>
    let env := { env with slot := put env.slot x env.d, types := put env.types x t }
    withRow (match r with
      | some r => { env with region := put env.region x r }
      | none => env) rest

def dropNew (before after : Env) : Env :=
  let keep (x : String) := (before.slot.lookup x).isSome
  { after with slot := after.slot.filter (keep ·.1), region := after.region.filter (keep ·.1),
               types := after.types.filter (keep ·.1) }

/-- Each parameter's region: it is the series passed as parameter `k`, `k + 1`, … A function passed
is one not known here, which may be that parameter. -/
def paramRegions : Nat → List (String × Ty) → List (String × Reg)
  | _, [] => []
  | k, (x, t) :: ps => (x, if t = .F then .F true [] [k] (.A k) [.any] else .A k) :: paramRegions (k + 1) ps

def paramEnv (fn : Func) : Env :=
  { slot := fn.params.map (·.1, 0), region := paramRegions 0 fn.params, types := fn.params, d := 0 }

/-- The checker's state for the body of a function with no name. -/
def lamBSt (s : BSt) : BSt :=
  { funcs := s.funcs, summaries := s.summaries, ann := s.ann, ret := none, stores := [], fixed := s.fixed,
    inLam := true, home := s.home }

/-- A part of what a captured function gives back, cast in a task: what it captured is the task's own copy,
at the task's top, exactly there where it was known exactly, and no deeper where it was known no deeper. -/
def Piece.inTask : Piece → Piece
  | .here => .here
  | .below => .below
  | .arg => .arg
  | .under => .under
  | .at _ => .at 0
  | .par _ => .at 0
  | .within _ => .within 0
  | .pars _ => .within 0
  | .shares => .shares
  | .any => .any

/-- The region of a name in a task (B32): its own copy, made at the task's top; a function value's env
too, with its own copy of what it captured, no deeper than it was. One that may store into what it
captured, or may be a parameter handed in, is not to be cast, kept or handed on (B33): in the task it is
one that may not be. -/
def taskReg : Reg → Reg
  | .F a sp ps b res => .F a (if sp = [] ∧ ps = [] then [] else [.lost]) [] (if b = .B [] then .B [] else .M b.ub)
    (res.map Piece.inTask)
  | _ => .E 0

/-- B32: the body of a task is checked as a function's, each name it sees a copy of its own. -/
def taskEnv (env : Env) : Env :=
  { slot := env.slot.map fun p => (p.1, 0), region := env.region.map fun p => (p.1, taskReg p.2),
    types := env.types, d := 0 }

/-- The checker's state for the body of a task. -/
def taskBSt (s : BSt) : BSt :=
  { funcs := s.funcs, summaries := s.summaries, ann := s.ann, ret := none, stores := [], fixed := s.fixed,
    inLam := s.inLam, home := s.home }

mutual
  def checkBody : Nat → Env → List Stmt → CM Env
    | 0, _, _ => reject
    | g + 1, env, body => do
      let after ← checkStmts g env body
      pure (dropNew env after)

  /-- B44: any statement may raise, before its effects, and a block may be left by one after its last. -/
  def checkStmts : Nat → Env → List Stmt → CM Env
    | 0, _, _ => reject
    | _ + 1, env, [] => do
      recordRaise env.region
      pure env
    | g + 1, env, s :: rest => do
      recordRaise env.region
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
      -- B5 to B7, and B30: a store into a map is a store into a series
      | .ins sid x e | .seti sid x e | .put sid x _ e => do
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
          letGo r
          let norm := match r.place with
            | .E _ => RetSum.fresh
            | .M _ => RetSum.m0
            | r => RetSum.reg r
          modify fun s => { s with ret := joinRet s.ret (some norm) }
          pure env
        | none => pure env
      | .use _ _ => pure env
      | .calls _ f args => do
        let _ ← callB env f args
        mayFail env f
        pure env
      -- B14: a field set, as `becomes`, bounded by the name's slot; on a method's `one`, recorded
      | .setf _ x e | .setin _ x e => do
        let env ← setField env x e
        markOne x
        pure env
      -- B15 and B39: a store into what an object leads to, judged by the object's region
      | .insf sid x e | .putf sid x _ e => do
        match env.region.lookup x with
        | some t => do storeInto env sid (some t) e; pure env
        | none => pure env
      | .callm _ f args => do
        let env ← callMB env f args
        -- B44: it may raise after it has changed its receiver
        recordRaise env.region
        pure env
      | .stop _ => do recordLeave true env.region; pure env
      | .skip _ => do recordLeave false env.region; pure env
      | .fail _ => do recordFail env.region; pure env
      | .loop _ body => loopIter g 30 env env.region body []
      | .each _ row key _ x body => do
        let t ← rowTy env x
        loopIter g 30 env env.region body (rowsOf row t key (env.region.lookup x))
      -- B21: the handler starts from the join of the regions before the Try and at every point its
      -- body may fail; after it, a name has the join of the body's end and the handler's
      | .tryf _ body handler => do
        pushTry
        let bodyEnv ← checkBody g env body
        let points ← popTry
        let handlerEnv ← checkBody g { env with region := points.foldl joined env.region } handler
        pure (tryEnd env bodyEnv handlerEnv)
      | .deflam _ x caps body => do
        let T ← checkLam g caps body
        lamDeep env caps T.deep
        pure { env with slot := put env.slot x env.d, types := put env.types x .F,
                        region := put env.region x (lamReg env caps T) }
      | .retlam _ caps body => do
        let T ← checkLam g caps body
        lamDeep env caps T.deep
        let r := lamReg env caps T
        letGo r
        let norm := match r.place with
          | .E _ => RetSum.fresh
          | .M _ => RetSum.m0
          | r => RetSum.reg r
        modify fun s => { s with ret := joinRet s.ret (some norm) }
        pure env
      | .callf _ f x => do
        castB env (env.region.lookup f) (env.region.lookup x)
        pure env
      | .usef _ f => do
        castB env (env.region.lookup f) (some (.E env.d))
        pure env
      | .useg _ f => do
        castB env (env.region.lookup f) (some (.E env.d))
        pure env
      | .usefs _ _ => do
        if (← get).inLam then reject else pure env
      | .callsoff _ f args => do
        let _ ← callB env f args
        mayPass
        pure env
      -- B34: what it gives back is a copy made here
      | .task _ body x t => do
        checkTask g env body
        pure { env with slot := put env.slot x env.d, types := put env.types x t,
                        region := put env.region x (.E env.d) }
      -- B41: the value as B30 has it, and the key as a text is stored: copied to the map where that is
      -- known and it may be deeper, else into the arena the map is in
      | .putt sid x key e => do
        let kr ← regionE env key
        match env.region.lookup x with
        | some t => do
          storeInto env sid (some t) e
          setCopy sid (match t with
            | .E k => if (kr.map Reg.ub).getD 0 > k then some (.depth k) else none
            | _ => some .home)
          pure env
        | none => reject
      | .remk _ _ _ => pure env
      | .remt _ _ key => do
        let _ ← regionE env key
        pure env
      | .insx sid x e | .setix sid x e => do
        storeText env sid (env.region.lookup x) e
        pure env
      | .setx sid x e => setText env sid x e
      | .failoff _ => do
        mayPass
        pure env
      | .raise _ => pure env
      -- B44: the handler starts from the join of the regions before the Try and at every point its body
      -- may raise. B45: the message is a text made here
      | .tryx _ m body handler sup => do
        pushXTry
        let bodyEnv ← checkBody g env body
        let points ← popXTry
        let handlerEnv ← checkBody g (withRow { env with region := points.foldl joined env.region } [(m, .X, some (.E env.d))]) handler
        pure (if sup then tryEnd env bodyEnv handlerEnv else tryBody env bodyEnv)

  /-- B23: the body of a function with no name, checked as a function given its argument and what it
  captures: which of them it stores into, which it casts, and what it gives back. -/
  def checkLam : Nat → List (String × Ty) → List Stmt → CM Summary
    | 0, _, _ => reject
    | g + 1, caps, body => do
      let s ← get
      set (lamBSt s)
      let _ ← checkBody g (paramEnv (lamFn caps body)) body
      let b ← get
      set { s with ann := b.ann }
      pure { ret := b.ret, stores := b.stores, setone := b.setone, deep := b.deep, casts := b.casts }

  def checkTask : Nat → Env → List Stmt → CM Unit
    | 0, _, _ => reject
    | g + 1, env, body => do
      let s ← get
      set (taskBSt s)
      let _ ← checkStmts g (taskEnv env) body
      let b ← get
      set { s with ann := b.ann }

  /-- B18 to B20: a loop's body to a fixed point. The regions at its head are those before it, joined
  with those at the end of a turn and at every `Skip`, until a turn changes nothing; after it, those
  joined with every `Stop`. -/
  def loopIter : Nat → Nat → Env → List (String × Reg) → List Stmt → List (String × Ty × Option Reg) → CM Env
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

/-- The checker's state for the certificate: summaries and annotations given, nothing found yet. -/
def bst0 (home : Bool) (p : Prog) (S : List (String × Summary)) (ann : Ann) : BSt :=
  { funcs := p.funcs, summaries := S, ann := {}, ret := none, stores := [], fixed := some ann, home := home }

def emptyEnv : Env := { slot := [], region := [], types := [], d := 0 }

/-- One function's body, checked once against its summary. -/
def certifyFn (home : Bool) (p : Prog) (S : List (String × Summary)) (ann : Ann) (fn : Func) : Bool :=
  match S.lookup fn.name with
  | none => false
  | some sm =>
    match checkBody gasB (paramEnv fn) fn.body { bst0 home p S ann with method := isMethod fn.name, pass := fallible fn.name } with
    | .ok (_, b) => joinRet sm.ret b.ret == sm.ret && union sm.stores b.stores == sm.stores &&
        (!b.setone || sm.setone) && union sm.deep b.deep == sm.deep && union sm.casts b.casts == sm.casts
    | .error _ => false

/-- The certificate: with every function's summary `S` and every store's annotation `ann` given,
one pass over each body agrees with them. The theorem is about this. -/
def certify (home : Bool) (p : Prog) (S : List (String × Summary)) (ann : Ann) : Bool :=
  -- a result no deeper than one of no parameters: the fixpoint never makes one (a parameter set
  -- starts as one parameter and only grows), and B9 would give such a call no region
  S.all (fun b => b.2.ret != some (.reg (.B []))) &&
  p.funcs.all (certifyFn home p S ann) &&
  (match checkBody gasB emptyEnv p.main (bst0 home p S ann) with
   | .ok _ => true
   | .error _ => false)

/-- The fixed point of `check_B`: every function's summary and every store's annotation. -/
def fixpoint (home : Bool) (p : Prog) : Option (List (String × Summary) × Ann) :=
  let go : CM Unit := do
    for fn in p.funcs do
      modify fun s => { s with funcs := s.funcs ++ [fn], summaries := put s.summaries fn.name {} }
      let mut done := false
      for _ in [0:30] do
        let env : Env := paramEnv fn
        modify fun s => { s with ret := none, stores := [], setone := false, deep := [], casts := [], method := isMethod fn.name, pass := fallible fn.name }
        let _ ← checkBody gasB env fn.body
        let s ← get
        let some was := s.summaries.lookup fn.name | reject
        let grown : Summary := { ret := joinRet was.ret s.ret, stores := union was.stores s.stores,
                                 setone := was.setone || s.setone, deep := union was.deep s.deep,
                                 casts := union was.casts s.casts }
        if grown = was then
          done := true
          break
        modify fun s => { s with summaries := put s.summaries fn.name grown }
      if !done then reject
    modify fun s => { s with ret := none, stores := [], setone := false, deep := [], casts := [], method := false, pass := false }
    let _ ← checkBody gasB { slot := [], region := [], types := [], d := 0 } p.main
  match go.run { funcs := [], summaries := [], ann := {}, ret := none, stores := [], home := home } with
  | .ok ((), s) => some (s.summaries, s.ann)
  | .error () => none

/-- `check_B`: the verdict, and the annotations of the stores. It accepts only what its
certificate confirms. -/
def checkB (home : Bool) (p : Prog) : Bool × Ann :=
  match fixpoint home p with
  | some (S, ann) => if certify home p S ann then (true, ann) else (false, {})
  | none => (false, {})

end Cufet
