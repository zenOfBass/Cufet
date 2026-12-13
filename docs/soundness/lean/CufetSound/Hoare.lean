import CufetSound.Machine
/-
A Hoare logic for the machine's monad, `EStateM Stop St`: a triple says what holds after a
computation, given what held before, both when it finishes and when it throws.
-/
namespace Cufet

/-- From a state where `P` holds, `m` either gives `a` in a state where `Q a` holds, or throws `e`
in a state where `E e` holds. -/
def Triple {α : Type} (P : St → Prop) (m : M α) (Q : α → St → Prop) (E : Stop → St → Prop) : Prop :=
  ∀ s, P s → match m s with
    | .ok a s' => Q a s'
    | .error e s' => E e s'

namespace Triple

variable {α β : Type} {P P' : St → Prop} {Q Q' : α → St → Prop} {E E' : Stop → St → Prop}

theorem pure_ (a : α) (h : ∀ s, P s → Q a s) : Triple P (pure a) Q E := by
  intro s hs
  exact h s hs

theorem bind_ {m : M α} {f : α → M β} {R : β → St → Prop}
    (hm : Triple P m Q E) (hf : ∀ a, Triple (Q a) (f a) R E) : Triple P (m >>= f) R E := by
  intro s hs
  have h1 := hm s hs
  show match (EStateM.bind m f) s with | .ok a s' => R a s' | .error e s' => E e s'
  unfold EStateM.bind
  revert h1
  cases m s with
  | ok a s' => intro h1; exact hf a s' h1
  | error e s' => intro h1; exact h1

theorem throw_ (e : Stop) (h : ∀ s, P s → E e s) : Triple P (throw e : M α) Q E := by
  intro s hs
  exact h s hs

theorem get_ {R : St → St → Prop} (h : ∀ s, P s → R s s) : Triple P (get : M St) R E := by
  intro s hs
  exact h s hs

theorem set_ {R : Unit → St → Prop} (s' : St) (h : ∀ s, P s → R () s') : Triple P (set s' : M Unit) R E := by
  intro s hs
  exact h s hs

theorem modify_ {R : Unit → St → Prop} (f : St → St) (h : ∀ s, P s → R () (f s)) : Triple P (modify f : M Unit) R E := by
  intro s hs
  exact h s hs

theorem conseq {m : M α} (hm : Triple P m Q E) (hp : ∀ s, P' s → P s)
    (hq : ∀ a s, Q a s → Q' a s) (he : ∀ e s, E e s → E' e s) : Triple P' m Q' E' := by
  intro s hs
  have h := hm s (hp s hs)
  revert h
  cases m s with
  | ok a s' => exact hq a s'
  | error e s' => exact he e s'

theorem tryCatch_ {m : M α} {h : Stop → M α} {Em : Stop → St → Prop}
    (hm : Triple P m Q Em) (hh : ∀ e, Triple (Em e) (h e) Q E) : Triple P (tryCatch m h) Q E := by
  intro s hs
  have h1 := hm s hs
  show match (EStateM.tryCatch m h) s with | .ok a s' => Q a s' | .error e s' => E e s'
  unfold EStateM.tryCatch
  revert h1
  cases m s with
  | ok a s' => intro h1; exact h1
  | error e s' =>
    intro h1
    simp only
    exact hh e s' h1

end Triple

end Cufet
