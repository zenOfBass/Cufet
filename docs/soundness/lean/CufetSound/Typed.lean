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

/-- The type of a value: a number, or one of the types a name may have. -/
inductive ETy where
  | N
  | S
  | SS
  | B
  | SB
  | C
  deriving DecidableEq, Repr

def Ty.e : Ty → ETy
  | .S => .S
  | .SS => .SS
  | .B => .B
  | .SB => .SB
  | .C => .C

abbrev Ctx := List (String × Ty)

def argsTyped (Γ : Ctx) (ps : List (String × Ty)) (args : List String) : Bool :=
  ps.length == args.length &&
  (ps.zip args).all fun ((_, t), a) => Γ.lookup a == some t

def typeE (fs : List Func) (Γ : Ctx) : Expr → Option ETy
  | .num => some .N
  | .var x => (Γ.lookup x).map Ty.e
  | .new t => if t == .B || t == .C then none else some t.e
  | .item x => match Γ.lookup x with
    | some .SS => some .S
    | some .S => some .N
    | some .SB => some .B
    | _ => none
  | .call f args => do
    let fn ← fs.find? (·.name == f)
    if !isMethod fn.name && argsTyped Γ fn.params args then (fn.ret.map Ty.e) else none
  | .newbox e => if typeE fs Γ e == some .S then some .B else none
  | .field x => if Γ.lookup x == some .B then some .S else none
  | .newcrate e => if typeE fs Γ e == some .B then some .C else none
  | .inner x => if Γ.lookup x == some .C then some .B else none

/-- The element type of a series name: what `Insert` puts into it; none for an object. -/
def elemOf : Ty → Option ETy
  | .S => some .N
  | .SS => some .S
  | .SB => some .B
  | _ => none

mutual
  /-- `lp`: inside a loop of this function, where `Stop` and `Skip` may be; `tr`: inside the body
  of a Try of this function, where a call may fail. -/
  def typedStmts (fs : List Func) (R : Option Ty) (lp tr : Bool) : Ctx → List Stmt → Bool
    | _, [] => true
    | Γ, s :: rest => match typedStmt fs R lp tr Γ s with
      | some Γ' => typedStmts fs R lp tr Γ' rest
      | none => false

  /-- The context after `s`, if it is typed. -/
  def typedStmt (fs : List Func) (R : Option Ty) (lp tr : Bool) (Γ : Ctx) : Stmt → Option Ctx
    | .define _ x t e =>
      if (Γ.lookup x).isNone && typeE fs Γ e == some t.e then some ((x, t) :: Γ) else none
    | .set _ x e => if x == "one" then none else match Γ.lookup x with
      | some t => if typeE fs Γ e == some t.e then some Γ else none
      | none => none
    | .ins _ x e | .seti _ x e => match Γ.lookup x with
      | some t => if (elemOf t).isSome && typeE fs Γ e == elemOf t then some Γ else none
      | none => none
    | .insitem _ x e =>
      if Γ.lookup x == some .SS && typeE fs Γ e == some .N then some Γ else none
    | .rabbit _ body => if typedStmts fs R lp tr Γ body then some Γ else none
    | .ite _ yes no => if typedStmts fs R lp tr Γ yes && typedStmts fs R lp tr Γ no then some Γ else none
    | .ret _ e => match R with
      | some t => if typeE fs Γ e == some t.e then some Γ else none
      | none => none
    | .use _ x => if (Γ.lookup x).isSome then some Γ else none
    | .calls _ f args => match fs.find? (·.name == f) with
      | some fn => if !isMethod fn.name && argsTyped Γ fn.params args then some Γ else none
      | none => none
    | .callm _ f args => match fs.find? (·.name == f) with
      | some fn => if isMethod fn.name && argsTyped Γ fn.params args then some Γ else none
      | none => none
    | .setf _ x e => if Γ.lookup x == some .B && typeE fs Γ e == some .S then some Γ else none
    | .insf _ x e => if Γ.lookup x == some .B && typeE fs Γ e == some .N then some Γ else none
    | .setin _ x e => if Γ.lookup x == some .C && typeE fs Γ e == some .B then some Γ else none
    | .loop _ body => if typedStmts fs R true tr Γ body then some Γ else none
    | .each _ row x body =>
      let t := match Γ.lookup x with
        | some .SS => some Ty.S
        | some .SB => some Ty.B
        | _ => none
      match t with
      | some t => if (Γ.lookup row).isNone && typedStmts fs R true tr ((row, t) :: Γ) body then some Γ else none
      | none => none
    | .stop _ | .skip _ => if lp then some Γ else none
    | .fail _ => if tr then some Γ else none
    | .tryf _ body handler =>
      if typedStmts fs R lp true Γ body && typedStmts fs R lp tr Γ handler then some Γ else none
end

def distinctNames : List String → Bool
  | [] => true
  | x :: rest => !rest.contains x && distinctNames rest

/-- A method's first parameter is its receiver, `one`, a box. -/
def receiverOK (fn : Func) : Bool :=
  !isMethod fn.name || fn.params.head? == some ("one", .B)

def typed (p : Prog) : Bool :=
  p.funcs.all (fun fn => distinctNames (fn.params.map (·.1)) && receiverOK fn &&
    typedStmts p.funcs fn.ret false false fn.params fn.body)
  && typedStmts p.funcs none false false [] p.main

end Cufet
