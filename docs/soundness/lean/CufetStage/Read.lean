import CufetStage.Syntax
/-
Reads the cases `export.py` writes: `(case PROG OK ANN SAFE PLAIN)`, one a line.
-/
namespace Cufet

inductive SExp where
  | atom (s : String)
  | list (xs : List SExp)
  deriving Repr, Inhabited

/-- The tokens of a line: `(`, `)`, and atoms. -/
def tokens (s : String) : List String :=
  let spaced := s.replace "(" " ( " |>.replace ")" " ) "
  spaced.splitOn " " |>.filter (· ≠ "")

/-- One s-expression from the front of `ts`, and what is left. -/
def parse : Nat → List String → Option (SExp × List String)
  | 0, _ => none
  | _, [] => none
  | n + 1, "(" :: rest => parseList n rest []
  | _, ")" :: _ => none
  | _, t :: rest => some (.atom t, rest)
where
  parseList : Nat → List String → List SExp → Option (SExp × List String)
    | 0, _, _ => none
    | _, [], _ => none
    | _, ")" :: rest, acc => some (.list acc.reverse, rest)
    | n + 1, ts, acc => do
      let (x, rest) ← parse n ts
      parseList n rest (x :: acc)

def readLine (s : String) : Option SExp := do
  let ts := tokens s
  let (x, _) ← parse (ts.length + 2) ts
  pure x

def ty : SExp → Option Ty
  | .atom "S" => some .S
  | .atom "SS" => some .SS
  | .atom "B" => some .B
  | .atom "SB" => some .SB
  | .atom "C" => some .C
  | _ => none

def name : SExp → Option String
  | .atom s => some s
  | _ => none

def names : SExp → Option (List String)
  | .list xs => xs.mapM name
  | _ => none

def num : SExp → Option Nat
  | .atom s => s.toNat?
  | _ => none

def expr : SExp → Option Expr
  | .list [.atom "num"] => some .num
  | .list [.atom "var", x] => (name x).map .var
  | .list [.atom "new", t] => (ty t).map .new
  | .list [.atom "item", x] => (name x).map .item
  | .list [.atom "call", f, args] => do pure (.call (← name f) (← names args))
  | .list [.atom "newbox", e] => (expr e).map .newbox
  | .list [.atom "field", x] => (name x).map .field
  | .list [.atom "newcrate", e] => (expr e).map .newcrate
  | .list [.atom "inner", x] => (name x).map .inner
  | _ => none

mutual
  def stmt : SExp → Option Stmt
    | .list [.atom "def", sid, x, t, e] => do pure (.define (← num sid) (← name x) (← ty t) (← expr e))
    | .list [.atom "set", sid, x, e] => do pure (.set (← num sid) (← name x) (← expr e))
    | .list [.atom "ins", sid, x, e] => do pure (.ins (← num sid) (← name x) (← expr e))
    | .list [.atom "seti", sid, x, e] => do pure (.seti (← num sid) (← name x) (← expr e))
    | .list [.atom "insitem", sid, x, e] => do pure (.insitem (← num sid) (← name x) (← expr e))
    | .list [.atom "rabbit", sid, b] => do pure (.rabbit (← num sid) (← body b))
    | .list [.atom "if", sid, a, b] => do pure (.ite (← num sid) (← body a) (← body b))
    | .list [.atom "ret", sid, e] => do pure (.ret (← num sid) (← expr e))
    | .list [.atom "use", sid, x] => do pure (.use (← num sid) (← name x))
    | .list [.atom "calls", sid, f, args] => do pure (.calls (← num sid) (← name f) (← names args))
    | .list [.atom "setf", sid, x, e] => do pure (.setf (← num sid) (← name x) (← expr e))
    | .list [.atom "insf", sid, x, e] => do pure (.insf (← num sid) (← name x) (← expr e))
    | .list [.atom "setin", sid, x, e] => do pure (.setin (← num sid) (← name x) (← expr e))
    | .list [.atom "callm", sid, f, args] => do pure (.callm (← num sid) (← name f) (← names args))
    | .list [.atom "loop", sid, b] => do pure (.loop (← num sid) (← body b))
    | .list [.atom "each", sid, row, x, b] => do pure (.each (← num sid) (← name row) (← name x) (← body b))
    | .list [.atom "stop", sid] => do pure (.stop (← num sid))
    | .list [.atom "skip", sid] => do pure (.skip (← num sid))
    | .list [.atom "fail", sid] => do pure (.fail (← num sid))
    | .list [.atom "try", sid, a, b] => do pure (.tryf (← num sid) (← body a) (← body b))
    | _ => none

  def body : SExp → Option (List Stmt)
    | .list xs => stmts xs
    | _ => none

  def stmts : List SExp → Option (List Stmt)
    | [] => some []
    | x :: rest => do pure ((← stmt x) :: (← stmts rest))
end

def param : SExp → Option (String × Ty)
  | .list [x, t] => do pure ((← name x), (← ty t))
  | _ => none

def func : SExp → Option Func
  | .list [.atom "fn", f, .list ps, r, b] => do
    let ret ← match r with
      | .atom "none" => some none
      | t => (ty t).map some
    pure { name := ← name f, params := ← ps.mapM param, ret := ret, body := ← body b }
  | _ => none

def prog : SExp → Option Prog
  | .list [.atom "prog", .list fs, m] => do pure { funcs := ← fs.mapM func, main := ← body m }
  | _ => none

def bool : SExp → Option Bool
  | .atom "true" => some true
  | .atom "false" => some false
  | _ => none

def annEntry : SExp → Option (Nat × Option Nat)
  | .list [sid, .atom "n"] => do pure ((← num sid), none)
  | .list [sid, k] => do pure ((← num sid), some (← num k))
  | _ => none

structure Case where
  prog : Prog
  ok : Bool
  ann : Ann
  safe : Bool
  plain : Bool

def case : SExp → Option Case
  | .list [.atom "case", p, ok, .list ann, safe, plain] => do
    pure { prog := ← prog p, ok := ← bool ok, ann := ← ann.mapM annEntry, safe := ← bool safe, plain := ← bool plain }
  | _ => none

end Cufet
