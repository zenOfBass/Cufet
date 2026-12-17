import CufetStage.Stmt
/-
Lemma 6 of section 6: a deep copy of a value into an arena leads into that arena alone, but for the
function values it holds, which are copied as themselves. Nothing that was there changes.
-/
namespace Cufet

variable [Cert]

/-- `s'` is `s` with objects added, and nothing that was there moved. -/
def Grown (s s' : St) : Prop :=
  ∃ h, s' = { s with heap := h } ∧ s.heap.size ≤ h.size ∧ ∀ j, j < s.heap.size → objLev s' j = objLev s j

omit [Cert] in
theorem Grown.refl (s : St) : Grown s s := ⟨s.heap, rfl, Nat.le_refl _, fun _ _ => rfl⟩

omit [Cert] in
theorem Grown.size {s s' : St} (h : Grown s s') : s.heap.size ≤ s'.heap.size := by
  obtain ⟨h1, e, h2, _⟩ := h; subst e; exact h2

omit [Cert] in
theorem Grown.lev {s s' : St} (h : Grown s s') {j : Nat} (hj : j < s.heap.size) : objLev s' j = objLev s j := by
  obtain ⟨_, _, _, h3⟩ := h; exact h3 j hj

omit [Cert] in
theorem Grown.trans {s s1 s2 : St} (h1 : Grown s s1) (h2 : Grown s1 s2) : Grown s s2 := by
  have hz := h1.size
  have hl := fun j (hj : j < s.heap.size) => h1.lev hj
  obtain ⟨a, ea, _, _⟩ := h1
  obtain ⟨b, eb, hb, hlb⟩ := h2
  refine ⟨b, ?_, Nat.le_trans hz hb, fun j hj => (hlb j (by omega)).trans (hl j hj)⟩
  rw [eb, ea]

omit [Cert] in
theorem Grown.keeps {s s' : St} (h : Grown s s') (K : Nat) : Keeps s s' K :=
  ⟨h.size, fun j l hl _ => by rw [h.lev (objLev_lt hl)]; exact hl⟩

omit [Cert] in
theorem Grown.arena {s s' : St} (h : Grown s s') (ha : ArenaOK s) : ArenaOK s' := by
  obtain ⟨_, e, _⟩ := h; subst e; exact ha

omit [Cert] in
theorem Grown.stack {s s' : St} (h : Grown s s') : s'.stack = s.stack := by
  obtain ⟨_, e, _⟩ := h; subst e; rfl

/-- A well-formed state is one with objects added, if the heap is. -/
theorem inv_grown {s s' : St} {ty ty' : Nat → Ty} {cs : List FC} (hi : Inv s ty cs) (hg : Grown s s')
    (hx : Extends s ty ty') (hh : HeapOK s' ty') : Inv s' ty' cs := by
  have hk := hg.keeps s.stack.size
  have ha := hg.arena hi.1
  obtain ⟨_, _, ho, hz, hf⟩ := hi
  obtain ⟨_, e, _⟩ := hg
  subst e
  exact ⟨ha, hh, ho, hz, FramesOK_keeps hk hx _ _ _ (by show s.stack.size - 1 < _; omega) hf⟩

/-- A new object in the arena `a`, with what it holds. -/
def made (s : St) (a : Nat) (es : List Val) (ks : Array Nat) (ts : List Val) (n : Nat) : St :=
  { s with heap := s.heap.push { hdr := a, buf := a, elems := es.toArray, keys := ks, tkeys := ts.toArray, text := n } }

omit [Cert] in
theorem grown_made (s : St) (a : Nat) (es : List Val) (ks : Array Nat) (ts : List Val) (n : Nat) : Grown s (made s a es ks ts n) := by
  refine ⟨_, rfl, by simp, fun j hj => ?_⟩
  unfold objLev
  simp [made, Array.getElem?_push, Nat.ne_of_lt hj]

omit [Cert] in
theorem objLev_made {s : St} {a la : Nat} (hl : idxIn s.stack.toList a = some la) (es : List Val) (ks : Array Nat) (ts : List Val) (n : Nat) :
    objLev (made s a es ks ts n) s.heap.size = some la := by
  unfold objLev; simp [made, hl]

omit [Cert] in
theorem heldTy_ne (T : Ty) : heldTy T ≠ .SF := by cases T <;> simp [heldTy]

/-- What an item of an object of type `T` must be, where the object is at level `la`. -/
def ItemOK (s : St) (ty : Nat → Ty) (la : Nat) (T : Ty) (e : Val) : Prop :=
  (T = .S → NoRef e) ∧ (∀ j, j ∈ refs e → j < s.heap.size ∧ (T ≠ .SF → ty j = heldTy T) ∧ ∃ l, objLev s j = some l ∧ l ≤ la) ∧
  (T ≠ .SF → plainV e) ∧ (T = .SF → valOK s ty .F e ∧ Kept e)

theorem itemOK_grown {s s' : St} {ty ty' : Nat → Ty} {la : Nat} {T : Ty} {e : Val} (hg : Grown s s')
    (hx : Extends s ty ty') (h : ItemOK s ty la T e) : ItemOK s' ty' la T e := by
  refine ⟨h.1, fun j hj => ?_, h.2.2.1, fun ht => ⟨valOK_move hg.size hx (h.2.2.2 ht).1, (h.2.2.2 ht).2⟩⟩
  obtain ⟨a, b, l, hl, hle⟩ := h.2.1 j hj
  exact ⟨Nat.lt_of_lt_of_le a hg.size, fun hT => by rw [hx j a]; exact b hT, l, by rw [hg.lev a]; exact hl, hle⟩

theorem HeapOK_made {s : St} {ty : Nat → Ty} {a la : Nat} {T : Ty} {es : List Val} {ks : Array Nat} {ts : List Val} {n : Nat} (ha : ArenaOK s)
    (hh : HeapOK s ty) (hl : idxIn s.stack.toList a = some la) (hes : ∀ e, e ∈ es → ItemOK s ty la T e)
    (hts : ∀ e, e ∈ ts → ItemOK s ty la .SX e) :
    HeapOK (made s a es ks ts n) (tyNew s ty T) := by
  have hg := grown_made s a es ks ts n
  have hx := Extends_tyNew s ty T
  have hsz : (made s a es ks ts n).heap.size = s.heap.size + 1 := by simp [made]
  intro i hi
  by_cases hlt : i < s.heap.size
  · obtain ⟨h1, h2, h3, h4, h5, h6⟩ := hh i hlt
    have hget : (made s a es ks ts n).heap[i] = s.heap[i] := by simp [made, Array.getElem_push_lt hlt]
    rw [hget, hx i hlt]
    refine ⟨h1, h2, h3, ?_, fun e he => ⟨(h5 e he).1, fun ht =>
      ⟨valOK_move hg.size hx ((h5 e he).2 ht).1, ((h5 e he).2 ht).2⟩⟩, keysAt_same (s := s) hg.size hx (fun j hj => hg.lev hj) hlt h6⟩
    intro e he j hj
    obtain ⟨a', b, c⟩ := h4 e he j hj
    refine ⟨by omega, fun h => by rw [hx j a']; exact b h, ?_⟩
    intro l hl'
    rw [hg.lev hlt] at hl'
    obtain ⟨l', hl2, hle⟩ := c l hl'
    exact ⟨l', by rw [hg.lev a']; exact hl2, hle⟩
  · have he : i = s.heap.size := by omega
    subst he
    have hget : (made s a es ks ts n).heap[s.heap.size] = { hdr := a, buf := a, elems := es.toArray, keys := ks, tkeys := ts.toArray, text := n } := by
      simp [made]
    have hT : tyNew s ty T s.heap.size = T := by simp [tyNew]
    rw [hget, hT]
    have hes' : ∀ e, e ∈ es.toArray.toList → ItemOK (made s a es ks ts n) (tyNew s ty T) la T e := fun e he =>
      itemOK_grown hg hx (hes e (by simpa using he))
    refine ⟨rfl, ha.1 a (idxIn_mem _ _ _ hl), fun hS e he => (hes' e he).1 hS, ?_, fun e he => (hes' e he).2.2, fun e he => ?_⟩
    rotate_left
    · have h := itemOK_grown hg hx (hts e (by simpa using he))
      refine ⟨h.2.2.1 (by simp), fun j hj => ?_⟩
      obtain ⟨h1, h2, l', hl', hle⟩ := h.2.1 j hj
      refine ⟨h1, h2 (by simp), fun l hl2 => ?_⟩
      rw [objLev_made hl] at hl2; cases hl2
      exact ⟨l', hl', hle⟩
    intro e he j hj
    obtain ⟨h1, h2, l', hl', hle⟩ := (hes' e he).2.1 j hj
    refine ⟨h1, h2, fun l hl2 => ?_⟩
    rw [objLev_made hl] at hl2; cases hl2
    exact ⟨l', hl', hle⟩

/-- What a copy of `v`, leading to objects of type `T`, is: whole, in the arena at level `la`. -/
def CopyOK (s : St) (ty : Nat → Ty) (la : Nat) (T : Ty) (v v' : Val) (s' : St) : Prop :=
  ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ plainV v' ∧
    (∀ j, j ∈ refs v' → j < s'.heap.size ∧ ty' j = T ∧ objLev s' j = some la) ∧ (refs v = [] → refs v' = [])

/-- Items copied one by one, by a copy that does for each what `CopyOK` says for a value. -/
theorem copyL_ok {f : Val → M Val} {a la : Nat} {T : Ty}
    (hf : ∀ s ty e, ArenaOK s → HeapOK s ty → idxIn s.stack.toList a = some la → ItemOK s ty la T e ∨ ItemOK s ty s.stack.size T e →
      (T ≠ .SF ∨ ItemOK s ty la T e) →
      match f e s with
      | .ok e' s' => ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ ItemOK s' ty' la T e'
      | .error x _ => x = .halt) :
    ∀ (es : List Val) (s : St) (ty : Nat → Ty), ArenaOK s → HeapOK s ty → idxIn s.stack.toList a = some la →
      (∀ e, e ∈ es → (ItemOK s ty la T e ∨ ItemOK s ty s.stack.size T e) ∧ (T ≠ .SF ∨ ItemOK s ty la T e)) →
      match copyL f es s with
      | .ok es' s' => ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ ∀ e, e ∈ es' → ItemOK s' ty' la T e
      | .error x _ => x = .halt
  | [], s, ty, _, hh, _, _ => ⟨ty, Grown.refl s, Extends_refl s ty, hh, fun _ h => by cases h⟩
  | e :: es, s, ty, ha, hh, hl, hes => by
    have h1 := hf s ty e ha hh hl (hes e List.mem_cons_self).1 (hes e List.mem_cons_self).2
    show (match (f e >>= fun v' => copyL f es >>= fun vs' => pure (v' :: vs') : M (List Val)) s with
      | .ok es' s' => ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ ∀ e, e ∈ es' → ItemOK s' ty' la T e
      | .error x _ => x = .halt)
    cases hc : f e s with
    | error x s1 => rw [bind_err_run hc]; rw [hc] at h1; exact h1
    | ok e' s1 =>
      rw [bind_ok_run hc]; rw [hc] at h1
      obtain ⟨ty1, g1, x1, hh1, hi1⟩ := h1
      have hst := g1.stack
      have h2 := copyL_ok hf es s1 ty1 (g1.arena ha) hh1 (by rw [hst]; exact hl) (fun e he => by
        obtain ⟨p1, p2⟩ := hes e (List.mem_cons_of_mem _ he)
        rw [hst]
        exact ⟨p1.imp (itemOK_grown g1 x1) (itemOK_grown g1 x1), p2.imp id (itemOK_grown g1 x1)⟩)
      cases hc2 : copyL f es s1 with
      | error x s2 => rw [bind_err_run hc2]; rw [hc2] at h2; exact h2
      | ok es' s2 =>
        rw [bind_ok_run hc2]; rw [hc2] at h2
        obtain ⟨ty2, g2, x2, hh2, hi2⟩ := h2
        refine ⟨ty2, g1.trans g2, Extends_trans x1 x2 g1.size, hh2, fun e he => ?_⟩
        rcases List.mem_cons.mp he with e1 | e1
        · subst e1; exact itemOK_grown g2 x2 hi1
        · exact hi2 e e1

/-- Lemma 6: a value with no function value of its own, deep-copied into the arena at level `la`. Where
it holds function values further in, the arena is the top one, as a task's is when it starts. -/
theorem copyV_ok {a la : Nat} : ∀ (g : Nat) (path : List Nat) (s : St) (ty : Nat → Ty) (v : Val) (T : Ty), ArenaOK s → HeapOK s ty →
    idxIn s.stack.toList a = some la → (la + 1 = s.stack.size ∨ T ≠ .SF) → plainV v →
    (∀ j, j ∈ refs v → j < s.heap.size ∧ ty j = T) → Live s v →
    match copyV g a path v s with
    | .ok v' s' => CopyOK s ty la T v v' s'
    | .error x _ => x = .halt
  | 0, _, _, _, _, _, _, _, _, _, _, _, _ => rfl
  | g + 1, path, s, ty, .none, T, _, hh, _, _, _, _, _ =>
    ⟨ty, Grown.refl s, Extends_refl s ty, hh, trivial, fun j hj => (by cases hj), fun _ => rfl⟩
  | g + 1, path, s, ty, .num, T, _, hh, _, _, _, _, _ =>
    ⟨ty, Grown.refl s, Extends_refl s ty, hh, trivial, fun j hj => (by cases hj), fun _ => rfl⟩
  | g + 1, _, _, _, .clo _ _ _ _, _, _, _, _, _, hp, _, _ => hp.elim
  | g + 1, _, _, _, .cap _ _, _, _, _, _, _, hp, _, _ => hp.elim
  | g + 1, path, s, ty, .box v, T, ha, hh, hl, hc, hp, hr, hv => by
    have h := copyV_ok g path s ty v T ha hh hl hc hp hr hv
    show (match (copyV g a path v >>= fun v' => pure (.box v') : M Val) s with
      | .ok v' s' => CopyOK s ty la T (.box v) v' s' | .error x _ => x = .halt)
    cases hcv : copyV g a path v s with
    | error x s1 => rw [bind_err_run hcv]; rw [hcv] at h; exact h
    | ok v' s1 => rw [bind_ok_run hcv]; rw [hcv] at h; exact h
  | g + 1, path, s, ty, .crate v, T, ha, hh, hl, hc, hp, hr, hv => by
    have h := copyV_ok g path s ty v T ha hh hl hc hp hr hv
    show (match (copyV g a path v >>= fun v' => pure (.crate v') : M Val) s with
      | .ok v' s' => CopyOK s ty la T (.crate v) v' s' | .error x _ => x = .halt)
    cases hcv : copyV g a path v s with
    | error x s1 => rw [bind_err_run hcv]; rw [hcv] at h; exact h
    | ok v' s1 => rw [bind_ok_run hcv]; rw [hcv] at h; exact h
  | g + 1, path, s, ty, .obj i, T, ha, hh, hl, hc, _, hr, hv => by
    obtain ⟨hi, hT⟩ := hr i (by simp [refs])
    obtain ⟨li, hli⟩ := hv i (by simp [refs])
    have hg : getObj i s = .ok s.heap[i] s := by
      simp [getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
    show (match (chk (.obj i) >>= fun _ => if path.contains i then throw .halt else getObj i >>= fun o =>
        copyL (copyV g a (i :: path)) o.elems.toList >>= fun es => copyL (copyV g a (i :: path)) o.tkeys.toList >>= fun ts => get >>= fun s =>
        set { s with heap := s.heap.push { hdr := a, buf := a, elems := es.toArray, keys := o.keys, tkeys := ts.toArray, text := o.text } } >>=
          fun _ => pure (.obj s.heap.size) : M Val) s with
      | .ok v' s' => CopyOK s ty la T (.obj i) v' s' | .error x _ => x = .halt)
    rw [bind_ok_run (chk_live ha hh hli)]
    by_cases hpath : path.contains i = true
    · simp only [hpath, ↓reduceIte]; exact rfl
    simp only [hpath, Bool.false_eq_true, ↓reduceIte]
    rw [bind_ok_run hg]
    obtain ⟨_, _, h3, h4, h5, h6⟩ := hh i hi
    rw [hT] at h3 h4 h5
    -- each item is one the copy may hold once copied
    have items : ∀ e, e ∈ s.heap[i].elems.toList → ItemOK s ty s.stack.size T e ∧ (T ≠ .SF ∨ ItemOK s ty la T e) := by
      intro e he
      have hb : ∀ j, j ∈ refs e → ∃ l, objLev s j = some l ∧ l < s.stack.size := by
        intro j hj
        obtain ⟨l, h, _⟩ := (h4 e he j hj).2.2 li hli
        exact ⟨l, h, by have := objLev_le_top (L := s.stack.toList) rfl h; simpa using this⟩
      have mk : ∀ K, (∀ j, j ∈ refs e → ∃ l, objLev s j = some l ∧ l ≤ K) → ItemOK s ty K T e := fun K hK =>
        ⟨fun hS => h3 hS e he, fun j hj => ⟨(h4 e he j hj).1, (h4 e he j hj).2.1, hK j hj⟩, h5 e he⟩
      refine ⟨mk _ (fun j hj => by obtain ⟨l, h, hlt⟩ := hb j hj; exact ⟨l, h, by omega⟩), ?_⟩
      rcases hc with hc | hc
      · exact Or.inr (mk _ (fun j hj => by obtain ⟨l, h, hlt⟩ := hb j hj; exact ⟨l, h, by omega⟩))
      · exact Or.inl hc
    have hitem : ∀ T s ty e, ArenaOK s → HeapOK s ty → idxIn s.stack.toList a = some la →
        ItemOK s ty la T e ∨ ItemOK s ty s.stack.size T e → (T ≠ .SF ∨ ItemOK s ty la T e) →
        match copyV g a (i :: path) e s with
        | .ok e' s' => ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ ItemOK s' ty' la T e'
        | .error x _ => x = .halt := by
      clear items h3 h4 h5 h6 hT hr hc
      intro T s ty e ha hh hl h1 h2
      obtain ⟨K, hit⟩ : ∃ K, ItemOK s ty K T e := by rcases h1 with h | h <;> exact ⟨_, h⟩
      have plain : plainV e → (∀ j, j ∈ refs e → j < s.heap.size ∧ ty j = heldTy T) →
          match copyV g a (i :: path) e s with
          | .ok e' s' => ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ ItemOK s' ty' la T e'
          | .error x _ => x = .halt := by
        intro hp hr
        have h := copyV_ok g (i :: path) s ty e (heldTy T) ha hh hl (Or.inr (heldTy_ne T)) hp hr
          (fun j hj => by obtain ⟨l, h, _⟩ := (hit.2.1 j hj).2.2; exact ⟨l, h⟩)
        cases hcv : copyV g a (i :: path) e s with
        | error x s1 => rw [hcv] at h; exact h
        | ok e' s1 =>
          rw [hcv] at h
          obtain ⟨ty1, g1, x1, hh1, hp1, hr1, hn1⟩ := h
          refine ⟨ty1, g1, x1, hh1, fun hS => ⟨hp1, hn1 (hit.1 hS).2⟩,
            fun j hj => ⟨(hr1 j hj).1, fun _ => (hr1 j hj).2.1, la, (hr1 j hj).2.2, Nat.le_refl _⟩, fun _ => hp1, fun hF => ?_⟩
          have hn : refs e = [] := by
            rcases (hit.2.2.2 hF).1 with h | h
            · exact h.2
            · obtain ⟨_, _, _, _, e1, _⟩ := cloV_iff.mp h
              subst e1; exact hp.elim
          exact ⟨Or.inl ⟨hp1, hn1 hn⟩, kept_plain hp1⟩
      by_cases hF : T = .SF
      · have hit' : ItemOK s ty la T e := by rcases h2 with h | h; exact absurd hF h; exact h
        rcases (hit.2.2.2 hF).1 with h | h
        · exact plain h.1 (fun j hj => by rw [h.2] at hj; cases hj)
        · obtain ⟨caps, body, env, vs, e1, _⟩ := cloV_iff.mp h
          subst e1
          cases g with
          | zero => rfl
          | succ g => exact ⟨ty, Grown.refl s, Extends_refl s ty, hh, hit'⟩
      · exact plain (hit.2.2.1 hF) (fun j hj => ⟨(hit.2.1 j hj).1, (hit.2.1 j hj).2.1 hF⟩)
    have h := copyL_ok (hitem T) s.heap[i].elems.toList s ty ha hh hl (fun e he => ⟨Or.inr (items e he).1, (items e he).2⟩)
    cases hcl : copyL (copyV g a (i :: path)) s.heap[i].elems.toList s with
    | error x s1 => rw [bind_err_run hcl]; rw [hcl] at h; exact h
    | ok es s1 =>
      rw [bind_ok_run hcl]; rw [hcl] at h
      obtain ⟨ty1, g1, x1, hh1, hi1⟩ := h
      have hl1 : idxIn s1.stack.toList a = some la := by rw [g1.stack]; exact hl
      -- the keys of a map keyed by text, each a text
      have h2 := copyL_ok (hitem .SX) s.heap[i].tkeys.toList s1 ty1 (g1.arena ha) hh1 hl1 (fun e he => by
        obtain ⟨hp, hr⟩ := h6 e he
        refine ⟨Or.inr (itemOK_grown g1 x1 ⟨fun h => (by cases h), fun j hj => ?_, fun _ => hp, fun h => by cases h⟩), Or.inl (by simp)⟩
        obtain ⟨a1, a2, a3⟩ := hr j hj
        obtain ⟨l, hl', _⟩ := a3 li hli
        exact ⟨a1, fun _ => a2, l, hl', by
          have := objLev_le_top (L := s.stack.toList) rfl hl'
          rw [g1.stack]; simp at this; omega⟩)
      cases hcl2 : copyL (copyV g a (i :: path)) s.heap[i].tkeys.toList s1 with
      | error x s2 => rw [bind_err_run hcl2]; rw [hcl2] at h2; exact h2
      | ok ts s2 =>
      rw [bind_ok_run hcl2]; rw [hcl2] at h2
      obtain ⟨ty2, g2, x2, hh2, hi2⟩ := h2
      have hl2 : idxIn s2.stack.toList a = some la := by rw [g2.stack]; exact hl1
      show CopyOK s ty la T (.obj i) (.obj s2.heap.size) (made s2 a es s.heap[i].keys ts s.heap[i].text)
      refine ⟨tyNew s2 ty2 T, (g1.trans g2).trans (grown_made _ _ _ _ _ _), Extends_trans (Extends_trans x1 x2 g1.size) (Extends_tyNew _ _ _) (g1.trans g2).size,
        HeapOK_made ((g1.trans g2).arena ha) hh2 hl2 (fun e he => itemOK_grown g2 x2 (hi1 e he)) hi2, trivial, fun j hj => ?_, fun h => by simp [refs] at h⟩
      simp [refs] at hj; subst hj
      exact ⟨by simp [made], by simp [tyNew], objLev_made hl2 _ _ _ _⟩

/-- A name's value, as a task sees it: a copy whole in its arena, or the function value itself. -/
def NameCp (s' : St) (ty' : Nat → Ty) (la : Nat) (t : Ty) (v v' : Val) : Prop :=
  (plainV v ∧ plainV v' ∧ valOK s' ty' t v' ∧ (∀ j, j ∈ refs v' → objLev s' j = some la) ∧
    (refs v = [] → refs v' = [])) ∨ (¬ plainV v ∧ v' = v)

theorem nameCp_grown {s s' : St} {ty ty' : Nat → Ty} {la : Nat} {t : Ty} {v v' : Val} (hg : Grown s s')
    (hx : Extends s ty ty') (h : NameCp s ty la t v v') : NameCp s' ty' la t v v' := by
  rcases h with ⟨h1, h2, h3, h4, h5⟩ | h
  · refine Or.inl ⟨h1, h2, valOK_move hg.size hx h3, fun j hj => ?_, h5⟩
    rw [hg.lev (objLev_lt (h4 j hj))]; exact h4 j hj
  · exact Or.inr h

/-- Every name of a frame copied into the top arena. -/
theorem copyNames_ok {a la g : Nat} {types : String → Option Ty} : ∀ (l : List (String × Val)) (s : St) (ty : Nat → Ty),
    ArenaOK s → HeapOK s ty → idxIn s.stack.toList a = some la → la + 1 = s.stack.size →
    (∀ b, b ∈ l → ∃ t, types b.1 = some t ∧ valOK s ty t b.2 ∧ Live s b.2) →
    match copyNames g a l s with
    | .ok l' s' => ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ keys l' = keys l ∧
        ∀ x v', l'.lookup x = some v' → ∃ t v, types x = some t ∧ l.lookup x = some v ∧ NameCp s' ty' la t v v'
    | .error x _ => x = .halt
  | [], s, ty, _, hh, _, _, _ => ⟨ty, Grown.refl s, Extends_refl s ty, hh, rfl, fun _ _ h => by simp at h⟩
  | (x, v) :: rest, s, ty, ha, hh, hl, hla, hnames => by
    obtain ⟨t, ht, hval, hlive⟩ := hnames (x, v) List.mem_cons_self
    show (match (copyV g a [] v >>= fun v' => copyNames g a rest >>= fun rest' => pure ((x, v') :: rest') :
        M (List (String × Val))) s with
      | .ok l' s' => ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ keys l' = keys ((x, v) :: rest) ∧
          ∀ y v', l'.lookup y = some v' → ∃ t w, types y = some t ∧ ((x, v) :: rest).lookup y = some w ∧ NameCp s' ty' la t w v'
      | .error x _ => x = .halt)
    have h1 : match copyV g a [] v s with
        | .ok v' s' => ∃ ty', Grown s s' ∧ Extends s ty ty' ∧ HeapOK s' ty' ∧ NameCp s' ty' la t v v'
        | .error x _ => x = .halt := by
      by_cases hp : plainV v
      · -- what it leads to, a function value's type aside, where there is nothing
        have hT : ∃ T, (∀ j, j ∈ refs v → j < s.heap.size ∧ ty j = T) ∧ (t ≠ .F → T = leadTy t) ∧ (t = .F → refs v = []) := by
          by_cases hF : t = .F
          · subst hF
            have hn : refs v = [] := by
              rcases hval with h | h
              · exact h.2
              · obtain ⟨_, _, _, _, e, _⟩ := cloV_iff.mp h
                subst e; exact hp.elim
            exact ⟨.S, fun j hj => (by rw [hn] at hj; cases hj), fun h => absurd rfl h, fun _ => hn⟩
          · exact ⟨leadTy t, (valOK_out hF hval).2, fun _ => rfl, fun h => absurd h hF⟩
        obtain ⟨T, hr, hT1, hT2⟩ := hT
        have h := copyV_ok g [] s ty v T ha hh hl (Or.inl hla) hp hr hlive
        cases hcv : copyV g a [] v s with
        | error x s1 => rw [hcv] at h; exact h
        | ok v' s1 =>
          rw [hcv] at h
          obtain ⟨ty1, g1, x1, hh1, hp1, hr1, hn1⟩ := h
          refine ⟨ty1, g1, x1, hh1, Or.inl ⟨hp, hp1, ?_, fun j hj => (hr1 j hj).2.2, hn1⟩⟩
          by_cases hF : t = .F
          · subst hF; exact Or.inl ⟨hp1, hn1 (hT2 rfl)⟩
          · exact valOK_plain hF hp1 (fun j hj => ⟨(hr1 j hj).1, by rw [← hT1 hF]; exact (hr1 j hj).2.1⟩)
      · have hF : t = .F := by
          cases t with
          | F => rfl
          | _ => exact absurd hval.1 hp
        subst hF
        rcases hval with h | h
        · exact absurd h.1 hp
        · obtain ⟨caps, body, env, vs, e, _⟩ := cloV_iff.mp h
          subst e
          cases g with
          | zero => rfl
          | succ g => exact ⟨ty, Grown.refl s, Extends_refl s ty, hh, Or.inr ⟨hp, rfl⟩⟩
    cases hcv : copyV g a [] v s with
    | error x s1 => rw [bind_err_run hcv]; rw [hcv] at h1; exact h1
    | ok v' s1 =>
      rw [bind_ok_run hcv]; rw [hcv] at h1
      obtain ⟨ty1, g1, x1, hh1, hn⟩ := h1
      have h2 := copyNames_ok (g := g) rest s1 ty1 (g1.arena ha) hh1 (by rw [g1.stack]; exact hl) (by rw [g1.stack]; exact hla)
        (fun b hb => by
          obtain ⟨t', h3, h4, h5⟩ := hnames b (List.mem_cons_of_mem _ hb)
          refine ⟨t', h3, valOK_move g1.size x1 h4, fun j hj => ?_⟩
          obtain ⟨l, hl'⟩ := h5 j hj
          exact ⟨l, by rw [g1.lev (objLev_lt hl')]; exact hl'⟩)
      cases hcn : copyNames g a rest s1 with
      | error x s2 => rw [bind_err_run hcn]; rw [hcn] at h2; exact h2
      | ok rest' s2 =>
        rw [bind_ok_run hcn]; rw [hcn] at h2
        obtain ⟨ty2, g2, x2, hh2, hk2, hl2⟩ := h2
        refine ⟨ty2, g1.trans g2, Extends_trans x1 x2 g1.size, hh2, by simp [keys] at hk2 ⊢; exact hk2, fun y w hy => ?_⟩
        rw [lookup_cons] at hy
        by_cases e : y = x
        · subst e
          simp only [↓reduceIte, Option.some.injEq] at hy; subst hy
          exact ⟨t, v, ht, by rw [lookup_cons]; simp, nameCp_grown g2 x2 hn⟩
        · simp only [e, ↓reduceIte] at hy
          obtain ⟨t', w', h3, h4, h5⟩ := hl2 y w hy
          exact ⟨t', w', h3, by rw [lookup_cons]; simp only [e, ↓reduceIte]; exact h4, h5⟩

end Cufet
