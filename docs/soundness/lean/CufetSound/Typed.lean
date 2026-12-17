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
  | F
  | SF
  | MS
  | X
  | SX
  | T
  | ST
  | P
  | MM
  | MB
  | MT
  deriving DecidableEq, Repr

def Ty.e : Ty → ETy
  | .S => .S
  | .SS => .SS
  | .B => .B
  | .SB => .SB
  | .C => .C
  | .F => .F
  | .SF => .SF
  | .MS => .MS
  | .X => .X
  | .SX => .SX
  | .T => .T
  | .ST => .ST
  | .P => .P
  | .MM => .MM
  | .MB => .MB
  | .MT => .MT

abbrev Ctx := List (String × Ty)

def argsTyped (Γ : Ctx) (ps : List (String × Ty)) (args : List String) : Bool :=
  ps.length == args.length &&
  (ps.zip args).all fun ((_, t), a) => Γ.lookup a == some t

/-- What a map keyed by number holds. -/
def mapVal : Ty → Option Ty
  | .MS => some .S
  | .MM => some .MS
  | .MB => some .B
  | _ => none

/-- What a loop over a container gives its row. -/
def rowVal : Ty → Option Ty
  | .SS => some .S
  | .SB => some .B
  | .SF => some .F
  | .SX => some .X
  | .ST => some .T
  | .MT => some .S
  | t => mapVal t

/-- The type of an object's one field. -/
def fieldTy : Ty → Option Ty
  | .B => some .S
  | .T => some .ST
  | .P => some .MS
  | _ => none

/-- The type of a new object given a field of this type. -/
def boxTy : ETy → Option ETy
  | .S => some .B
  | .ST => some .T
  | .MS => some .P
  | _ => none

def typeE (fs : List Func) (Γ : Ctx) : Expr → Option ETy
  | .num => some .N
  | .var x => (Γ.lookup x).map Ty.e
  | .new t => if t == .B || t == .C || t == .F || t == .T || t == .P then none else some t.e
  | .item x => match Γ.lookup x with
    | some .SS => some .S
    | some .S => some .N
    | some .SB => some .B
    | some .SF => some .F
    | some .SX => some .X
    | some .ST => some .T
    | _ => none
  | .call f args => do
    let fn ← fs.find? (·.name == f)
    if !isMethod fn.name && argsTyped Γ fn.params args then (fn.ret.map Ty.e) else none
  | .newbox e => (typeE fs Γ e).bind boxTy
  | .field x => ((Γ.lookup x).bind fieldTy).map Ty.e
  | .newcrate e => if typeE fs Γ e == some .B then some .C else none
  | .inner x => if Γ.lookup x == some .C then some .B else none
  | .itemf x => if Γ.lookup x == some .T then some .T else none
  | .entryf x _ e => if Γ.lookup x == some .P && typeE fs Γ e == some .S then some .S else none
  | .entry x _ e => match (Γ.lookup x).bind mapVal with
    | some t => if typeE fs Γ e == some t.e then some t.e else none
    | none => none
  | .newk _ => some .X
  | .castg g x => if Γ.lookup g == some .F && Γ.lookup x == some .SS then some .S else none
  | .entryt x key e => if Γ.lookup x == some .MT && typeE fs Γ key == some .X && typeE fs Γ e == some .S then some .S else none
  | .off f args => do
    let fn ← fs.find? (·.name == f)
    if !isMethod fn.name && argsTyped Γ fn.params args then (fn.ret.map Ty.e) else none
  | .orelse f args e => do
    let fn ← fs.find? (·.name == f)
    if !isMethod fn.name && argsTyped Γ fn.params args && typeE fs Γ e == fn.ret.map Ty.e then (fn.ret.map Ty.e) else none

/-- The element type of a series name: what `Insert` puts into it; none for an object. -/
def elemOf : Ty → Option ETy
  | .S => some .N
  | .SS => some .S
  | .SB => some .B
  | .SF => some .F
  | .SX => some .X
  | .ST => some .T
  | _ => none

def distinctNames : List String → Bool
  | [] => true
  | x :: rest => !rest.contains x && distinctNames rest

/-- What a function with no name captures: names in scope, none twice nor called `q`, of any type but
a series of functions. -/
def capsOK (Γ : Ctx) (caps : List (String × Ty)) : Bool :=
  distinctNames ("q" :: caps.map (·.1)) &&
  caps.all fun (x, t) => Γ.lookup x == some t && t != .SF

/-- A task's last statement gives `_given` what the task gives back, of type `t`. -/
def givesBack (body : List Stmt) (t : Ty) : Bool :=
  match body.getLast? with
  | some (.define _ y t' _) => y == given && t' == t
  | _ => false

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
      | some fn => if isMethod fn.name && !fallible fn.name && argsTyped Γ fn.params args then some Γ else none
      | none => none
    | .setf _ x e => match (Γ.lookup x).bind fieldTy with
      | some t => if typeE fs Γ e == some t.e then some Γ else none
      | none => none
    | .insf _ x e => match ((Γ.lookup x).bind fieldTy).bind elemOf with
      | some et => if typeE fs Γ e == some et then some Γ else none
      | none => none
    | .putf _ x _ e => if Γ.lookup x == some .P && typeE fs Γ e == some .S then some Γ else none
    | .setin _ x e => if Γ.lookup x == some .C && typeE fs Γ e == some .B then some Γ else none
    | .loop _ body => if typedStmts fs R true tr Γ body then some Γ else none
    | .each _ row key _ x body =>
      match (Γ.lookup x).bind rowVal with
      | some t =>
        -- a map keyed by text gives a row its key too, and nothing else does
        let Γb := match key with
          | some k => (k, .X) :: (row, t) :: Γ
          | none => (row, t) :: Γ
        let names := (Γ.lookup row).isNone && (match key with
          | some k => (Γ.lookup k).isNone && k != row && Γ.lookup x == some .MT
          | none => Γ.lookup x != some .MT)
        if names && typedStmts fs R true tr Γb body then some Γ else none
      | none => none
    | .stop _ | .skip _ => if lp then some Γ else none
    | .fail _ => if tr then some Γ else none
    | .tryf _ body handler =>
      if typedStmts fs R lp true Γ body && typedStmts fs R lp tr Γ handler then some Γ else none
    | .deflam _ x caps body =>
      if (Γ.lookup x).isNone && capsOK Γ caps && typedStmts fs (lamRet body) false false (("q", .SS) :: caps) body
      then some ((x, .F) :: Γ) else none
    | .retlam _ caps body =>
      if R == some .F && capsOK Γ caps && typedStmts fs (lamRet body) false false (("q", .SS) :: caps) body
      then some Γ else none
    | .callf _ f x => if Γ.lookup f == some .F && Γ.lookup x == some .SS then some Γ else none
    | .usef _ f | .useg _ f => if Γ.lookup f == some .F then some Γ else none
    | .callsoff _ f args => match fs.find? (·.name == f) with
      | some fn => if !isMethod fn.name && argsTyped Γ fn.params args then some Γ else none
      | none => none
    | .failoff _ => some Γ
    | .raise _ => some Γ
    | .tryx _ m body handler _ =>
      if (Γ.lookup m).isNone && typedStmts fs R lp tr Γ body && typedStmts fs R lp tr ((m, .X) :: Γ) handler then some Γ
      else none
    | .insx _ x e | .setix _ x e => if Γ.lookup x == some .SX && typeE fs Γ e == some .X then some Γ else none
    | .setx _ x e => if Γ.lookup x == some .X && typeE fs Γ e == some .X then some Γ else none
    | .task _ body x t =>
      if (Γ.lookup x).isNone && t != .F && t != .SF && givesBack body t && typedStmts fs none false false Γ body
      then some ((x, t) :: Γ) else none
    | .put _ x _ e => match (Γ.lookup x).bind mapVal with
      | some t => if typeE fs Γ e == some t.e then some Γ else none
      | none => none
    | .putt _ x key e => if Γ.lookup x == some .MT && typeE fs Γ key == some .X && typeE fs Γ e == some .S then some Γ else none
    | .remk _ x _ => if ((Γ.lookup x).bind mapVal).isSome then some Γ else none
    | .remt _ x key => if Γ.lookup x == some .MT && typeE fs Γ key == some .X then some Γ else none
    | .usefs _ x => if Γ.lookup x == some .SF then some Γ else none
end

/-- A method's first parameter is its receiver, `one`, a box. -/
def receiverOK (fn : Func) : Bool :=
  !isMethod fn.name || fn.params.head? == some ("one", .B)

def typed (p : Prog) : Bool :=
  p.funcs.all (fun fn => distinctNames (fn.params.map (·.1)) && receiverOK fn &&
    typedStmts p.funcs fn.ret false false fn.params fn.body)
  && typedStmts p.funcs none false false [] p.main

end Cufet
