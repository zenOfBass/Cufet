/-
The core language of docs/SOUNDNESS.md, section 3, as `docs/soundness/model/regions.py` writes it:
series of number (`S`) and series of series of number (`SS`), rabbits, `If`, and first-order
functions; and with the word `boxes`, its objects: a box with a series field, a crate holding a
box, a series of boxes, and methods on box, whose `one` is the caller's box; with `loops` and `tries`,
While and For each with Stop and Skip, and a call that may fail into a Try; with `closures`, function
values; with `passing`, failures that leave a function; with
`maps`, maps from number to series of number; with `tasks`, tasks; with `text`, text;
with `shapes`, nodes, pouches and holders; with `mapshapes`, maps of other shapes, loops over a map
and removing a key.

A loop over a map binds a row, its key and its value. Here it binds the value to the row's name, and
for a map keyed by text the key to a name beside it: `the value of r` and `the key of r` are those
names. A number key is only a number, and has none.

A node holds its field, a series of nodes, as a box does, and a pouch a map; the expressions and
statements of a box's field are theirs too, told apart by type. A holder holds a function value, and
is not a type here: it is a struct of that one field, copied wherever the function value would be and
with its region (B37, B39), so `Read.lean` reads a holder as the function value it holds.

A function with no name is one type here, `F`, whether it gives a series back or not: which it does is
told by its body (`lamRet`). A void one cast for its value, which the language refuses, gives nothing.

Each statement carries the model's statement id, which the checker's store annotations are
keyed by.
-/
namespace Cufet

inductive Ty where
  | S    -- series of number
  | SS   -- series of series of number
  | B    -- box: an object whose field `items` is a series of number
  | SB   -- series of box
  | C    -- crate: an object whose field `inner` is a box, held by value
  | F    -- function given (the series of series of number), void or giving a series of number back
  | SF   -- series of those
  | MS   -- map from number to series of number
  | X    -- text
  | SX   -- series of text
  | T    -- node: an object whose field `kids` is a series of nodes
  | ST   -- series of node
  | P    -- pouch: an object whose field `rows` is a map
  | MM   -- map from number to map from number to series of number
  | MB   -- map from number to box
  | MT   -- map from text to series of number
  deriving DecidableEq, Repr, Inhabited

inductive Expr where
  | num                                   -- 5
  | var (x : String)                      -- a name
  | new (t : Ty)                          -- a series of T, new and empty; or a text, written here
  | item (x : String)                     -- item 1 of x
  | call (f : String) (args : List String) -- cast f on (a, ...)
  | newbox (e : Expr)                     -- a new box { the items e }; a node, a pouch
  | field (x : String)                    -- x's items; kids, rows
  | newcrate (e : Expr)                   -- a new crate { the inner e }
  | inner (x : String)                    -- x's inner
  | off (f : String) (args : List String)           -- cast f on (a, ...) or pass the failure off
  | orelse (f : String) (args : List String) (e : Expr) -- cast f on (a, ...) but on failure e
  | entry (x : String) (k : Nat) (e : Expr)         -- (the entry for k in x) but void is e
  | newk (n : Nat)                                  -- "k{n}", a text key made where it is written
  | entryt (x : String) (key e : Expr)              -- (the entry for key in x) but void is e, x keyed by text
  | itemf (x : String)                              -- item 1 of x's kids
  | entryf (x : String) (k : Nat) (e : Expr)        -- (the entry for k in x's rows) but void is e
  | castg (g x : String)                            -- cast g on (x), for the series it gives back
  deriving Repr, Inhabited

inductive Stmt where
  | define (sid : Nat) (x : String) (t : Ty) (e : Expr)   -- Define x as e.
  | set (sid : Nat) (x : String) (e : Expr)               -- x becomes e.
  | ins (sid : Nat) (x : String) (e : Expr)               -- Insert e into x.
  | seti (sid : Nat) (x : String) (e : Expr)              -- Item 1 of x becomes e.
  | insitem (sid : Nat) (x : String) (e : Expr)           -- Insert e into item 1 of x.
  | rabbit (sid : Nat) (body : List Stmt)                 -- Pull a rabbit. ... Done.
  | ite (sid : Nat) (yes no : List Stmt)                  -- If ...: ... Otherwise: ... Done.
  | ret (sid : Nat) (e : Expr)                            -- Return e.
  | use (sid : Nat) (x : String)                          -- State x.
  | calls (sid : Nat) (f : String) (args : List String)   -- Cast f on (a, ...).
  | setf (sid : Nat) (x : String) (e : Expr)              -- x's items becomes e.; kids, rows
  | insf (sid : Nat) (x : String) (e : Expr)              -- Insert e into x's items.; kids
  | putf (sid : Nat) (x : String) (k : Nat) (e : Expr)    -- In x's rows, the entry for k becomes e.
  | setin (sid : Nat) (x : String) (e : Expr)             -- x's inner becomes e.
  | callm (sid : Nat) (f : String) (args : List String)   -- Cast the method f on (x, a, ...).
  | loop (sid : Nat) (body : List Stmt)                   -- While (the run decides): ... Done.
  /-- For each row in x: ... Done. With `key`, x is a map keyed by text, and `key` names its row's key;
  `whole` for a map, which the run stops at if it changes under its loop. -/
  | each (sid : Nat) (row : String) (key : Option String) (whole : Bool) (x : String) (body : List Stmt)
  | stop (sid : Nat)                                      -- Stop.
  | skip (sid : Nat)                                      -- Skip.
  | tryf (sid : Nat) (body handler : List Stmt)           -- Try: ... In case of failure: ... Done.
  | fail (sid : Nat)                                      -- a call that may fail (the run decides)
  -- a function with no name, given `q`, capturing `caps`, written as a Define's value or a Return's
  | deflam (sid : Nat) (x : String) (caps : List (String × Ty)) (body : List Stmt)
  | retlam (sid : Nat) (caps : List (String × Ty)) (body : List Stmt)
  | callf (sid : Nat) (g x : String)                      -- Cast g on (x).
  | usef (sid : Nat) (g : String)                         -- Cast g on (a series of series of number).
  | useg (sid : Nat) (g : String)                         -- State cast g on (a series of series of number).
  | usefs (sid : Nat) (x : String)                        -- each function in x, cast on a new series
  | callsoff (sid : Nat) (f : String) (args : List String) -- Cast f on (a, ...) or pass the failure off.
  | put (sid : Nat) (x : String) (k : Nat) (e : Expr)     -- In x, the entry for k becomes e.
  /-- Have rabbit start a task: ... Done. Define x as what it gives back, awaited or through a channel.
  The last of `body` gives the name `_given` what it gives back, before it is copied out. -/
  | task (sid : Nat) (body : List Stmt) (x : String) (t : Ty)
  -- The three stores of a text (B35, B36), which is copied to where it is stored when it may live
  -- deeper: Insert e into x., Item 1 of x becomes e., and x becomes e.
  | insx (sid : Nat) (x : String) (e : Expr)
  | setix (sid : Nat) (x : String) (e : Expr)
  | setx (sid : Nat) (x : String) (e : Expr)
  | putt (sid : Nat) (x : String) (key e : Expr)          -- In x, the entry for key becomes e., x keyed by text
  | remk (sid : Nat) (x : String) (k : Nat)               -- Remove k from x.
  | remt (sid : Nat) (x : String) (key : Expr)            -- Remove key from x., x keyed by text
  | raise (sid : Nat)                                     -- Cast raising on (), which may raise (the run decides)
  /-- Try to: ... Done. In case of exception: ... Done. `m` names the message of the exception in the
  handler, where the language writes `the message of the exception`; `sup`: the handler ends with
  `Suppress the exception.`, and one that does not raises it again at its end. -/
  | tryx (sid : Nat) (m : String) (body handler : List Stmt) (sup : Bool)
  | failoff (sid : Nat)                                   -- a call that may fail, its failure passed off
  deriving Repr, Inhabited

structure Func where
  name : String
  params : List (String × Ty)
  ret : Option Ty
  body : List Stmt
  deriving Repr, Inhabited

structure Prog where
  funcs : List Func
  main : List Stmt
  deriving Repr, Inhabited

/-- What a function with no name gives back: a series of number, when its body ends with a `Return`. -/
def lamRet (body : List Stmt) : Option Ty :=
  match body.getLast? with
  | some (.ret _ _) => some .S
  | _ => none

/-- A function with no name, as the function it runs as: given `q`, then what it captured. -/
def lamFn (caps : List (String × Ty)) (body : List Stmt) : Func :=
  { name := "", params := ("q", .SS) :: caps, ret := lamRet body, body := body }

/-- A method: its first parameter, `one`, is the caller's box. -/
def isMethod (f : String) : Bool := f.startsWith "m"

/-- The name a task's last statement gives what the task gives back. -/
def given : String := "_given"

/-- A function that may fail, `Bind T or failure to h`. -/
def fallible (f : String) : Bool := f.startsWith "h"

/-- Where a text is copied as it is stored: to a depth, relative to the frame's base, or to the arena
the series it goes into is in, found when the program runs. -/
inductive Dest where
  | depth (k : Nat)
  | home
  deriving DecidableEq, Repr, Inhabited

/-- Each store's annotations: the depth, relative to the frame's base, its growth is pointed at; and
for a store of a text, where the text is copied first. -/
structure Ann where
  ov : List (Nat × Option Nat) := []
  cp : List (Nat × Option Dest) := []
  deriving Repr, Inhabited

end Cufet
