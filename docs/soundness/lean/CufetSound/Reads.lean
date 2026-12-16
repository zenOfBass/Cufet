import CufetSound.Inv
/-
Lemma 1 of section 6, for the machine's reads: in a well-formed state, every object a name
reaches is alive, so `chk`, `deep` and the check after every step reach nothing freed, and change
nothing.
-/
namespace Cufet

variable [Cert]

omit [Cert] in
theorem idxIn_mem : ∀ (l : List Nat) (a k : Nat), idxIn l a = some k → a ∈ l
  | [], _, _, h => by simp [idxIn] at h
  | x :: xs, a, k, h => by
    unfold idxIn at h
    by_cases hx : x = a
    · subst hx; exact List.mem_cons_self
    · simp only [hx, ↓reduceIte] at h
      cases h' : idxIn xs a with
      | none => rw [h'] at h; simp at h
      | some k' => exact List.mem_cons_of_mem _ (idxIn_mem xs a k' h')

omit [Cert] in
theorem isFreed_false {s : St} (ha : ArenaOK s) {a : Nat} (hm : a ∈ s.stack.toList) :
    isFreed s a = false := by
  have hlt := ha.1 a hm
  have hf := ((ha.2.2 a hlt).mpr hm)
  simp [isFreed, hlt, hf]

theorem chk_live {s : St} {ty : Nat → Ty} (ha : ArenaOK s) (hh : HeapOK s ty) {i l : Nat}
    (hl : objLev s i = some l) : chk (.obj i) s = .ok (.obj i) s := by
  unfold objLev at hl
  cases hg : s.heap[i]? with
  | none => rw [hg] at hl; simp at hl
  | some o =>
    rw [hg] at hl
    have hi : i < s.heap.size := by
      rcases Array.getElem?_eq_some_iff.mp hg with ⟨h, _⟩; exact h
    have ho : s.heap[i] = o := by
      rcases Array.getElem?_eq_some_iff.mp hg with ⟨_, h⟩; exact h
    have hw1 := (hh i hi).1
    rw [ho] at hw1
    have hm := idxIn_mem _ _ _ hl
    have hal : alive s o = true := by
      simp [alive, isFreed_false ha hm, hw1]
    simp [chk, getObj, hg, hal, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]

omit [Cert] in
theorem forM_ok {α : Type} (f : α → M Unit) (s : St) :
    ∀ (xs : List α), (∀ x, x ∈ xs → f x s = .ok () s) → xs.forM f s = .ok () s
  | [], _ => by simp [List.forM, pure, EStateM.pure]
  | x :: xs, h => by
    show EStateM.bind (f x) (fun _ => xs.forM f) s = .ok () s
    unfold EStateM.bind
    rw [h x List.mem_cons_self]
    exact forM_ok f s xs (fun y hy => h y (List.mem_cons_of_mem _ hy))

/-- A value that leads to no series, or only to alive ones. -/
def Live (s : St) (v : Val) : Prop := ∀ j, j ∈ refs v → ∃ l, objLev s j = some l

omit [Cert] in
theorem objLev_lt {s : St} {j l : Nat} (h : objLev s j = some l) : j < s.heap.size := by
  unfold objLev at h
  cases hg : s.heap[j]? with
  | none => rw [hg] at h; simp at h
  | some o => rcases Array.getElem?_eq_some_iff.mp hg with ⟨h, _⟩; exact h

omit [Cert] in
theorem refs_capsOf : ∀ (v w : Val), w ∈ capsOf v → ∀ j, j ∈ refs w → j ∈ refs v
  | .cap u rest, w, hw, j, hj => by
    rcases List.mem_cons.mp hw with h | h
    · subst h; exact List.mem_append_left _ hj
    · exact List.mem_append_right _ (refs_capsOf rest w h j hj)
  | .none, _, hw, _, _ => by simp [capsOf] at hw
  | .num, _, hw, _, _ => by simp [capsOf] at hw
  | .obj _, _, hw, _, _ => by simp [capsOf] at hw
  | .box _, _, hw, _, _ => by simp [capsOf] at hw
  | .crate _, _, hw, _, _ => by simp [capsOf] at hw
  | .clo _ _ _ _, _, hw, _, _ => by simp [capsOf] at hw

theorem deepW_live {s : St} {ty : Nat → Ty} (ha : ArenaOK s) (hh : HeapOK s ty) :
    ∀ (n : Nat) (work : List Val) (seen : List Nat), (∀ v, v ∈ work → Live s v) → deepW n work seen s = .ok () s
  | 0, _, _, _ => by simp [deepW, pure, EStateM.pure]
  | n + 1, [], _, _ => by simp [deepW, pure, EStateM.pure]
  | n + 1, .none :: work, seen, h => by
    simp only [deepW]; exact deepW_live ha hh n work seen (fun v hv => h v (List.mem_cons_of_mem _ hv))
  | n + 1, .num :: work, seen, h => by
    simp only [deepW]; exact deepW_live ha hh n work seen (fun v hv => h v (List.mem_cons_of_mem _ hv))
  | n + 1, .cap _ _ :: work, seen, h => by
    simp only [deepW]; exact deepW_live ha hh n work seen (fun v hv => h v (List.mem_cons_of_mem _ hv))
  | n + 1, .box u :: work, seen, h => by
    simp only [deepW]
    refine deepW_live ha hh n (u :: work) seen (fun v hv => ?_)
    rcases List.mem_cons.mp hv with e | e
    · subst e; exact h (.box v) List.mem_cons_self
    · exact h v (List.mem_cons_of_mem _ e)
  | n + 1, .crate u :: work, seen, h => by
    simp only [deepW]
    refine deepW_live ha hh n (u :: work) seen (fun v hv => ?_)
    rcases List.mem_cons.mp hv with e | e
    · subst e; exact h (.crate v) List.mem_cons_self
    · exact h v (List.mem_cons_of_mem _ e)
  | n + 1, .clo caps body env vals :: work, seen, h => by
    simp only [deepW]
    refine deepW_live ha hh n (env :: capsOf vals ++ work) seen (fun v hv => ?_)
    have hc := h (.clo caps body env vals) List.mem_cons_self
    rcases List.mem_append.mp hv with e | e
    · rcases List.mem_cons.mp e with e | e
      · subst e; exact fun j hj => hc j (List.mem_append_left _ hj)
      · exact fun j hj => hc j (List.mem_append_right _ (refs_capsOf vals v e j hj))
    · exact h v (List.mem_cons_of_mem _ e)
  | n + 1, .obj i :: work, seen, h => by
    have hrest : ∀ v, v ∈ work → Live s v := fun v hv => h v (List.mem_cons_of_mem _ hv)
    simp only [deepW]
    split
    · exact deepW_live ha hh n work seen hrest
    · obtain ⟨l, hl⟩ := h (.obj i) List.mem_cons_self i (by simp [refs])
      have hi := objLev_lt hl
      have hc := chk_live ha hh hl
      have hg : getObj i s = .ok s.heap[i] s := by
        simp [getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
      show EStateM.bind (chk (.obj i)) (fun _ => EStateM.bind (getObj i) (fun o => deepW n (o.elems.toList ++ (o.tkeys.toList ++ work)) (i :: seen))) s = _
      unfold EStateM.bind
      rw [hc]
      simp only
      rw [hg]
      simp only
      refine deepW_live ha hh n _ _ (fun v hv => ?_)
      rcases List.mem_append.mp hv with e | e
      · intro j hj
        obtain ⟨_, _, hlev⟩ := (hh i hi).2.2.2.1 v e j hj
        obtain ⟨l', hl', _⟩ := hlev l hl
        exact ⟨l', hl'⟩
      · rcases List.mem_append.mp e with e | e
        · intro j hj
          obtain ⟨_, _, hlev⟩ := ((hh i hi).2.2.2.2.2 v e).2 j hj
          obtain ⟨l', hl', _⟩ := hlev l hl
          exact ⟨l', hl'⟩
        · exact hrest v e

theorem deep_live {s : St} {ty : Nat → Ty} (ha : ArenaOK s) (hh : HeapOK s ty) (n : Nat) (v : Val) (hv : Live s v) :
    deep n v s = .ok () s :=
  deepW_live ha hh n [v] [] (fun u hu => by simp at hu; subst hu; exact hv)

omit [Cert] in
theorem lookup_of_mem {x : String} {v : Val} :
    ∀ (sc : List (String × Val)), (keys sc).Nodup → (x, v) ∈ sc → sc.lookup x = some v
  | [], _, h => by simp at h
  | (y, w) :: rest, hn, h => by
    simp only [keys, List.map_cons, List.nodup_cons] at hn
    rcases List.mem_cons.mp h with hh | hh
    · cases hh; simp [List.lookup]
    · have hxy : x ≠ y := by
        intro e; subst e; exact hn.1 (List.mem_map.mpr ⟨(x, v), hh, rfl⟩)
      have : (x == y) = false := by simp [hxy]
      simp only [List.lookup, this]
      exact lookup_of_mem rest hn.2 hh

omit [Cert] in
theorem lookup_none {x : String} : ∀ (sc : List (String × Val)), x ∉ keys sc → sc.lookup x = none
  | [], _ => by simp [List.lookup]
  | (y, w) :: rest, h => by
    simp only [keys, List.map_cons, List.mem_cons, not_or] at h
    have : (x == y) = false := by simp [h.1]
    simp only [List.lookup, this]
    exact lookup_none rest h.2

omit [Cert] in
theorem lookupIn_of_mem {x : String} {v : Val} :
    ∀ (scs : List (List (String × Val))), (scs.map keys).flatten.Nodup →
      ∀ sc, sc ∈ scs → (x, v) ∈ sc → lookupIn scs x = some v
  | [], _, _, h, _ => by simp at h
  | sc0 :: rest, hn, sc, hsc, hb => by
    simp only [List.map_cons, List.flatten_cons, List.nodup_append] at hn
    rcases List.mem_cons.mp hsc with h | h
    · subst h
      simp [lookupIn, lookup_of_mem sc hn.1 hb]
    · have hx : x ∉ keys sc0 := by
        intro hk
        have hmem : x ∈ (rest.map keys).flatten :=
          List.mem_flatten.mpr ⟨keys sc, List.mem_map.mpr ⟨sc, h, rfl⟩, List.mem_map.mpr ⟨(x, v), hb, rfl⟩⟩
        exact hn.2.2 x hk x hmem rfl
      simp only [lookupIn, lookup_none sc0 hx]
      exact lookupIn_of_mem rest hn.2.1 sc h hb

theorem frame_live {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat}
    (hf : FrameOK s ty fr c top) : ∀ sc, sc ∈ fr.scopes → ∀ b, b ∈ sc → Live s b.2 := by
  intro sc hsc b hb
  obtain ⟨_, hnd, hkeys, _, hnames, _⟩ := hf
  have hl := lookupIn_of_mem fr.scopes hnd sc hsc (show (b.1, b.2) ∈ sc from hb)
  have hk : b.1 ∈ (fr.scopes.map keys).flatten :=
    List.mem_flatten.mpr ⟨keys sc, List.mem_map.mpr ⟨sc, hsc, rfl⟩, List.mem_map.mpr ⟨b, hb, rfl⟩⟩
  obtain ⟨t, ht⟩ := Option.isSome_iff_exists.mp ((hkeys b.1).mpr hk)
  obtain ⟨_, ⟨sl, _, _, hw3⟩, _⟩ := hnames b.1 t b.2 ht hl
  intro j hj
  obtain ⟨l, hl, _⟩ := hw3 j hj
  exact ⟨l, hl⟩

theorem frames_live {s : St} {ty : Nat → Ty} :
    ∀ (frs : List Frame) (cs : List FC) (top : Nat), FramesOK s ty frs cs top →
      ∀ fr, fr ∈ frs → ∀ sc, sc ∈ fr.scopes → ∀ b, b ∈ sc → Live s b.2
  | [], _, _, _, fr, h => by simp at h
  | f0 :: frs, [], _, h, _, _ => by simp [FramesOK] at h
  | f0 :: frs, c :: cs, top, h, fr, hfr => by
    rcases List.mem_cons.mp hfr with e | e
    · subst e; exact frame_live h.1
    · exact frames_live frs cs f0.base h.2 fr e

/-- Lemma 1, as the machine checks it after every step: nothing a frame holds is freed. -/
theorem checkEverything_ok {s : St} {ty : Nat → Ty} {cs : List FC} (hi : Inv s ty cs) :
    checkEverything s = .ok () s := by
  obtain ⟨ha, hh, _, _, hfs⟩ := hi
  have hl := frames_live s.frames cs _ hfs
  show EStateM.bind get (fun s' => s'.frames.forM fun fr => fr.scopes.forM fun sc =>
    sc.forM fun b => deep (deepFuel s') b.2) s = _
  unfold EStateM.bind
  simp only [get, getThe, MonadStateOf.get, EStateM.get]
  apply forM_ok
  intro fr hfr
  apply forM_ok
  intro sc hsc
  apply forM_ok
  intro b hb
  exact deep_live ha hh _ _ (hl fr hfr sc hsc b hb)

theorem chk_alive {s : St} {ty : Nat → Ty} (ha : ArenaOK s) (hh : HeapOK s ty) {v : Val} (hv : Live s v) :
    chk v s = .ok v s := by
  cases v with
  | obj i => obtain ⟨l, hl⟩ := hv i (by simp [refs]); exact chk_live ha hh hl
  | none => rfl
  | num => rfl
  | box _ => rfl
  | crate _ => rfl
  | clo _ _ _ _ => rfl
  | cap _ _ => rfl

/-- A text that is alive is read: it says something, or the run stops itself. -/
theorem textOf_ok {s : St} {ty : Nat → Ty} (ha : ArenaOK s) (hh : HeapOK s ty) {v : Val} (hv : Live s v) :
    (∃ n, textOf v s = .ok n s) ∨ textOf v s = .error .halt s := by
  have h := chk_alive ha hh hv
  cases v with
  | obj i =>
    obtain ⟨l, hl⟩ := hv i (by simp [refs])
    have hi := objLev_lt hl
    refine Or.inl ⟨s.heap[i].text, ?_⟩
    show EStateM.bind (chk (.obj i)) _ s = _
    unfold EStateM.bind
    rw [h]
    simp [getObj, hi, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get, pure, EStateM.pure]
  | none => exact Or.inr rfl
  | num => exact Or.inr rfl
  | box _ => exact Or.inr rfl
  | crate _ => exact Or.inr rfl
  | clo _ _ _ _ => exact Or.inr rfl
  | cap _ _ => exact Or.inr rfl

/-- The keys of a map looked through: each is alive, so one is found, or none, and nothing changes. -/
theorem findText_ok {s : St} {ty : Nat → Ty} (ha : ArenaOK s) (hh : HeapOK s ty) (want : Nat) :
    ∀ (ks : List Val) (n : Nat), (∀ k, k ∈ ks → Live s k) →
      (∃ r, findText want ks n s = .ok r s) ∨ findText want ks n s = .error .halt s
  | [], _, _ => Or.inl ⟨none, rfl⟩
  | k :: ks, n, hk => by
    have e : findText want (k :: ks) n s =
        EStateM.bind (textOf k) (fun t => if t = want then pure (some n) else findText want ks (n + 1)) s := rfl
    rw [e]
    unfold EStateM.bind
    rcases textOf_ok ha hh (hk k List.mem_cons_self) with ⟨t, h⟩ | h
    · rw [h]
      by_cases ht : t = want
      · simp only [ht, ↓reduceIte]; exact Or.inl ⟨some n, rfl⟩
      · simp only [ht, ↓reduceIte]
        exact findText_ok ha hh want ks (n + 1) (fun k hk' => hk k (List.mem_cons_of_mem _ hk'))
    · rw [h]; exact Or.inr rfl

/-- The keys a map holds are alive wherever it is. -/
theorem keys_live {s : St} {ty : Nat → Ty} (hh : HeapOK s ty) {i l : Nat} (hl : objLev s i = some l) (hi : i < s.heap.size) :
    ∀ k, k ∈ s.heap[i].tkeys.toList → Live s k := fun k hk j hj => by
  obtain ⟨l', h, _⟩ := ((hh i hi).2.2.2.2.2 k hk).2 j hj |>.2.2 l hl
  exact ⟨l', h⟩

end Cufet
