import CufetSound.Syntax
/-
The typing the core language assumes and the model's programs have: every name is declared once
in its scope (no `Define` of a name already in scope), every value has the type its place asks
for, and a function returns only from its body, a value of its declared type.

The theorem needs it. Checker B reads a name's type from its declaration and gives a number no
region; an untyped program could put a series where a number is expected and be stored into
unchecked. And the machine keeps a name defined again in an inner block apart from the outer one,
which the checker, following the model, does not.
-/
namespace Cufet

/-- The type of a value: a number, or one of the two series. -/
inductive ETy where
  | N
  | S
  | SS
  deriving DecidableEq, Repr

def Ty.e : Ty → ETy
  | .S => .S
  | .SS => .SS

abbrev Ctx := List (String × Ty)

def argsTyped (Γ : Ctx) (ps : List (String × Ty)) (args : List String) : Bool :=
  ps.length == args.length &&
  (ps.zip args).all fun ((_, t), a) => Γ.lookup a == some t

def typeE (fs : List Func) (Γ : Ctx) : Expr → Option ETy
  | .num => some .N
  | .var x => (Γ.lookup x).map Ty.e
  | .new t => some t.e
  | .item x => match Γ.lookup x with
    | some .SS => some .S
    | some .S => some .N
    | none => none
  | .call f args => do
    let fn ← fs.find? (·.name == f)
    if argsTyped Γ fn.params args then (fn.ret.map Ty.e) else none

/-- The element type of a series name: what `Insert` puts into it. -/
def elemOf : Ty → ETy
  | .S => .N
  | .SS => .S

mutual
  def typedStmts (fs : List Func) (R : Option Ty) : Ctx → List Stmt → Bool
    | _, [] => true
    | Γ, s :: rest => match typedStmt fs R Γ s with
      | some Γ' => typedStmts fs R Γ' rest
      | none => false

  /-- The context after `s`, if it is typed. -/
  def typedStmt (fs : List Func) (R : Option Ty) (Γ : Ctx) : Stmt → Option Ctx
    | .define _ x t e =>
      if (Γ.lookup x).isNone && typeE fs Γ e == some t.e then some ((x, t) :: Γ) else none
    | .set _ x e => match Γ.lookup x with
      | some t => if typeE fs Γ e == some t.e then some Γ else none
      | none => none
    | .ins _ x e | .seti _ x e => match Γ.lookup x with
      | some t => if typeE fs Γ e == some (elemOf t) then some Γ else none
      | none => none
    | .insitem _ x e =>
      if Γ.lookup x == some .SS && typeE fs Γ e == some .N then some Γ else none
    | .rabbit _ body => if typedStmts fs R Γ body then some Γ else none
    | .ite _ yes no => if typedStmts fs R Γ yes && typedStmts fs R Γ no then some Γ else none
    | .ret _ e => match R with
      | some t => if typeE fs Γ e == some t.e then some Γ else none
      | none => none
    | .use _ x => if (Γ.lookup x).isSome then some Γ else none
    | .calls _ f args => match fs.find? (·.name == f) with
      | some fn => if argsTyped Γ fn.params args then some Γ else none
      | none => none
end

def distinctNames : List String → Bool
  | [] => true
  | x :: rest => !rest.contains x && distinctNames rest

def typed (p : Prog) : Bool :=
  p.funcs.all (fun fn => distinctNames (fn.params.map (·.1)) && typedStmts p.funcs fn.ret fn.params fn.body)
  && typedStmts p.funcs none [] p.main

end Cufet
