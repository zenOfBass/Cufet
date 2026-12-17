import CufetStage.Syntax
/-
Reads the cases `export.py` writes: `(case PROG OK ANN SAFE PLAIN)`, one a line, or
with `home` for `case`, for the runtime where a series grows in its own arena.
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
  | .atom "F" => some .F
  | .atom "SF" => some .SF
  | .atom "MS" => some .MS
  | .atom "X" => some .X
  | .atom "SX" => some .SX
  | .atom "T" => some .T
  | .atom "ST" => some .ST
  | .atom "P" => some .P
  | .atom "MM" => some .MM
  | .atom "MB" => some .MB
  | .atom "MT" => some .MT
  | .atom "G" => some .F                              -- one that gives a series back (see Syntax.lean)
  | .atom "H" => some .F                              -- a holder is the function value it holds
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
  | .list [.atom "castg", g, x] => do pure (.castg (← name g) (← name x))
  | .list [.atom "call", f, args] => do pure (.call (← name f) (← names args))
  | .list [.atom "newbox", e] => (expr e).map .newbox
  | .list [.atom "field", x] => (name x).map .field
  | .list [.atom "newcrate", e] => (expr e).map .newcrate
  | .list [.atom "inner", x] => (name x).map .inner
  | .list [.atom "entry", x, k, e] => do pure (.entry (← name x) (← num k) (← expr e))
  | .list [.atom "newk", n] => (num n).map .newk
  | .list [.atom "entryt", x, k, e] => do pure (.entryt (← name x) (← expr k) (← expr e))
  | .list [.atom "newn", e] => (expr e).map .newbox
  | .list [.atom "newp", e] => (expr e).map .newbox
  | .list [.atom "newh", e] => expr e
  | .list [.atom "kids", x] => (name x).map .field
  | .list [.atom "rows", x] => (name x).map .field
  | .list [.atom "act", x] => (name x).map .var
  | .list [.atom "itemk", x] => (name x).map .itemf
  | .list [.atom "entryf", x, k, e] => do pure (.entryf (← name x) (← num k) (← expr e))
  | .list [.atom "off", f, args] => do pure (.off (← name f) (← names args))
  | .list [.atom "orelse", f, args, e] => do pure (.orelse (← name f) (← names args) (← expr e))
  | _ => none

def param : SExp → Option (String × Ty)
  | .list [x, t] => do pure ((← name x), (← ty t))
  | _ => none

def params' : SExp → Option (List (String × Ty))
  | .list xs => xs.mapM param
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
    | .list [.atom "each", sid, row, x, b] => do pure (.each (← num sid) (← name row) none false (← name x) (← body b))
    | .list [.atom "eachm", sid, row, x, b] => do pure (.each (← num sid) (← name row) none true (← name x) (← body b))
    | .list [.atom "eacht", sid, row, key, x, b] => do
      pure (.each (← num sid) (← name row) (some (← name key)) true (← name x) (← body b))
    | .list [.atom "putt", sid, x, k, e] => do pure (.putt (← num sid) (← name x) (← expr k) (← expr e))
    | .list [.atom "remk", sid, x, k] => do pure (.remk (← num sid) (← name x) (← num k))
    | .list [.atom "remt", sid, x, k] => do pure (.remt (← num sid) (← name x) (← expr k))
    | .list [.atom "stop", sid] => do pure (.stop (← num sid))
    | .list [.atom "skip", sid] => do pure (.skip (← num sid))
    | .list [.atom "fail", sid] => do pure (.fail (← num sid))
    | .list [.atom "raise", sid] => do pure (.raise (← num sid))
    | .list [.atom "tryx", sid, m, a, b, sup] => do pure (.tryx (← num sid) (← name m) (← body a) (← body b) (sup matches .atom "true"))
    | .list [.atom "try", sid, a, b] => do pure (.tryf (← num sid) (← body a) (← body b))
    | .list [.atom "deflam", sid, x, caps, b] => do pure (.deflam (← num sid) (← name x) (← params' caps) (← body b))
    | .list [.atom "retlam", sid, caps, b] => do pure (.retlam (← num sid) (← params' caps) (← body b))
    | .list [.atom "useg", sid, f] => do pure (.useg (← num sid) (← name f))
    | .list [.atom "callf", sid, f, x] => do pure (.callf (← num sid) (← name f) (← name x))
    | .list [.atom "usef", sid, f] => do pure (.usef (← num sid) (← name f))
    | .list [.atom "callsoff", sid, f, args] => do pure (.callsoff (← num sid) (← name f) (← names args))
    | .list [.atom "put", sid, x, k, e] => do pure (.put (← num sid) (← name x) (← num k) (← expr e))
    | .list [.atom "task", sid, b, x, t] => do pure (.task (← num sid) (← body b) (← name x) (← ty t))
    | .list [.atom "setkids", sid, x, e] => do pure (.setf (← num sid) (← name x) (← expr e))
    | .list [.atom "setrows", sid, x, e] => do pure (.setf (← num sid) (← name x) (← expr e))
    | .list [.atom "setact", sid, x, e] => do pure (.set (← num sid) (← name x) (← expr e))
    | .list [.atom "insk", sid, x, e] => do pure (.insf (← num sid) (← name x) (← expr e))
    | .list [.atom "putf", sid, x, k, e] => do pure (.putf (← num sid) (← name x) (← num k) (← expr e))
    | .list [.atom "calla", sid, f, x] => do pure (.callf (← num sid) (← name f) (← name x))
    | .list [.atom "useh", sid, f] => do pure (.usef (← num sid) (← name f))
    | .list [.atom "insx", sid, x, e] => do pure (.insx (← num sid) (← name x) (← expr e))
    | .list [.atom "setix", sid, x, e] => do pure (.setix (← num sid) (← name x) (← expr e))
    | .list [.atom "setx", sid, x, e] => do pure (.setx (← num sid) (← name x) (← expr e))
    | .list [.atom "failoff", sid] => do pure (.failoff (← num sid))
    | .list [.atom "usefs", sid, x] => do pure (.usefs (← num sid) (← name x))
    | _ => none

  def body : SExp → Option (List Stmt)
    | .list xs => stmts xs
    | _ => none

  def stmts : List SExp → Option (List Stmt)
    | [] => some []
    | x :: rest => do pure ((← stmt x) :: (← stmts rest))
end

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

/-- A store's annotations, as the model has them: where it grows, and where its text is copied. -/
abbrev Note := Nat × Option Nat × Option Dest

def annEntry : SExp → Option Note
  | .list [sid, ov] => do pure ((← num sid), (← depth ov), none)
  | .list [sid, ov, .atom "home"] => do pure ((← num sid), (← depth ov), some .home)
  | .list [sid, ov, k] => do pure ((← num sid), (← depth ov), some (.depth (← num k)))
  | _ => none
where
  depth : SExp → Option (Option Nat)
    | .atom "n" => some none
    | k => (num k).map some

structure Case where
  home : Bool
  prog : Prog
  ok : Bool
  ann : List Note
  safe : Bool
  plain : Bool

def case : SExp → Option Case
  | .list [.atom kind, p, ok, .list ann, safe, plain] => do
    if kind != "case" && kind != "home" then none else
    pure { home := kind == "home", prog := ← prog p, ok := ← bool ok, ann := ← ann.mapM annEntry, safe := ← bool safe, plain := ← bool plain }
  | _ => none

end Cufet
