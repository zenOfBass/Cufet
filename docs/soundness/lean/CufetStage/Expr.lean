import CufetStage.Ops
/-
Lemma 3 of section 6 for the values that make no call: a number, a name, a new series, and
`item 1 of x`. Each reaches nothing freed, keeps the state well formed, and gives a value of its
type of which the checker's region is true.
-/
namespace Cufet

variable [Cert]

/-- A value of the type a typed expression has. -/
def ValE (s : St) (ty : Nat → Ty) : ETy → Val → Prop
  | .N, v => NoRef v
  | .S, v => valOK s ty .S v
  | .SS, v => valOK s ty .SS v
  | .B, v => valOK s ty .B v
  | .SB, v => valOK s ty .SB v
  | .C, v => valOK s ty .C v
  | .F, v => valOK s ty .F v
  | .SF, v => valOK s ty .SF v
  | .MS, v => valOK s ty .MS v
  | .X, v => valOK s ty .X v
  | .SX, v => valOK s ty .SX v
  | .T, v => valOK s ty .T v
  | .ST, v => valOK s ty .ST v
  | .P, v => valOK s ty .P v
  | .MM, v => valOK s ty .MM v
  | .MB, v => valOK s ty .MB v
  | .MT, v => valOK s ty .MT v

/-- What an expression leaves: the state well formed with the same frames and stack, every level
that was there kept, and a value of its type that its region is true of. -/
def PostE (s0 : St) (ty : Nat → Ty) (c : FC) (cs : List FC) (r : Option Reg) (et : ETy)
    (v : Val) (s' : St) : Prop :=
  ∃ ty', Extends s0 ty ty' ∧ Inv s' ty' (c :: cs) ∧ s'.frames = s0.frames ∧ s'.stack = s0.stack ∧
    s'.funcs = s0.funcs ∧ s'.fix = s0.fix ∧ Keeps s0 s' s0.stack.size ∧
    (∀ fr frs, s0.frames = fr :: frs → claim s' fr.base c.args r v) ∧ ValE s' ty' et v ∧ Live s' v

/-- An expression reaches nothing freed and leaves nothing: if it does not give a value, the run has
stopped itself. -/
def ErrE (e : Stop) (_ : St) : Prop := e = .halt

omit [Cert] in
theorem Keeps_refl (s : St) (K : Nat) : Keeps s s K := ⟨Nat.le_refl _, fun _ _ h _ => h⟩

omit [Cert] in
theorem Extends_refl (s : St) (ty : Nat → Ty) : Extends s ty ty := fun _ _ => rfl

omit [Cert] in
theorem lookupIn_of_key {scs : List (List (String × Val))} {x : String}
    (h : x ∈ (scs.map keys).flatten) (hnd : (scs.map keys).flatten.Nodup) : ∃ v, lookupIn scs x = some v := by
  obtain ⟨k, hk, hx⟩ := List.mem_flatten.mp h
  obtain ⟨sc, hsc, e⟩ := List.mem_map.mp hk
  subst e
  obtain ⟨b, hb, eb⟩ := List.mem_map.mp hx
  exact ⟨b.2, lookupIn_of_mem scs hnd sc hsc (by rw [← eb]; exact hb)⟩

/-- A name in scope: its value, and what the frame says of it. -/
theorem name_facts {s : St} {ty : Nat → Ty} {fr : Frame} {c : FC} {top : Nat} (hf : FrameOK s ty fr c top)
    {x : String} {t : Ty} (ht : c.env.types.lookup x = some t) :
    ∃ v, lookupIn fr.scopes x = some v ∧ valOK s ty t v ∧
      (∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ top) ∧ claim s fr.base c.args (c.env.region.lookup x) v := by
  obtain ⟨h1, h2, h3, _, h5, _⟩ := hf
  obtain ⟨v, hv⟩ := lookupIn_of_key ((h3 x).mp (by rw [ht]; rfl)) h2
  obtain ⟨a, ⟨sl, _, hsd, hw⟩, hc⟩ := h5 x t v ht hv
  refine ⟨v, hv, a, ?_, hc⟩
  intro j hj; obtain ⟨l, hl, hle⟩ := hw j hj; exact ⟨l, hl, by omega⟩

theorem frameOK_of_inv {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} (hi : Inv s ty (c :: cs))
    {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) :
    FrameOK s ty fr c (s.stack.size - 1) ∧ FramesOK s ty frs cs fr.base := by
  have h := hi.2.2.2.2
  rw [hfr] at h
  exact h

theorem valE_of_valOK {s : St} {ty : Nat → Ty} {v : Val} : ∀ t, valOK s ty t v → ValE s ty t.e v
  | .S, h => h
  | .SS, h => h
  | .B, h => h
  | .SB, h => h
  | .C, h => h
  | .F, h => h
  | .SF, h => h
  | .MS, h => h
  | .X, h => h
  | .SX, h => h
  | .T, h => h
  | .ST, h => h
  | .P, h => h
  | .MM, h => h
  | .MB, h => h
  | .MT, h => h

theorem valOK_plain {s : St} {ty : Nat → Ty} {t : Ty} (ht : t ≠ .F) {v : Val} (hp : plainV v)
    (h : ∀ j, j ∈ refs v → j < s.heap.size ∧ ty j = leadTy t) : valOK s ty t v := by
  cases t with
  | F => exact absurd rfl ht
  | S => exact ⟨hp, h⟩
  | SS => exact ⟨hp, h⟩
  | B => exact ⟨hp, h⟩
  | SB => exact ⟨hp, h⟩
  | C => exact ⟨hp, h⟩
  | SF => exact ⟨hp, h⟩
  | MS => exact ⟨hp, h⟩
  | X => exact ⟨hp, h⟩
  | SX => exact ⟨hp, h⟩
  | T => exact ⟨hp, h⟩
  | ST => exact ⟨hp, h⟩
  | P => exact ⟨hp, h⟩
  | MM => exact ⟨hp, h⟩
  | MB => exact ⟨hp, h⟩
  | MT => exact ⟨hp, h⟩

theorem valOK_out {s : St} {ty : Nat → Ty} {t : Ty} (ht : t ≠ .F) {v : Val} (h : valOK s ty t v) :
    plainV v ∧ ∀ j, j ∈ refs v → j < s.heap.size ∧ ty j = leadTy t := by
  cases t with
  | F => exact absurd rfl ht
  | S => exact h
  | SS => exact h
  | B => exact h
  | SB => exact h
  | C => exact h
  | SF => exact h
  | MS => exact h
  | X => exact h
  | SX => exact h
  | T => exact h
  | ST => exact h
  | P => exact h
  | MM => exact h
  | MB => exact h
  | MT => exact h

mutual
theorem cloV_lt {s : St} {ty : Nat → Ty} : ∀ v : Val, cloV s.heap.size ty v → ∀ j, j ∈ refs v → j < s.heap.size
  | .clo caps body env vals, h, j, hj => by
    unfold cloV at h
    rcases List.mem_append.mp hj with hj | hj
    · exact (h.2.1 j hj).1
    · exact capsV_lt vals caps h.2.2 j hj
  | .none, h, _, _ => by unfold cloV at h; exact h.elim
  | .num, h, _, _ => by unfold cloV at h; exact h.elim
  | .obj _, h, _, _ => by unfold cloV at h; exact h.elim
  | .box _, h, _, _ => by unfold cloV at h; exact h.elim
  | .crate _, h, _, _ => by unfold cloV at h; exact h.elim
  | .cap _ _, h, _, _ => by unfold cloV at h; exact h.elim

theorem capsV_lt {s : St} {ty : Nat → Ty} : ∀ (v : Val) (caps : List (String × Ty)), capsV s.heap.size ty caps v →
    ∀ j, j ∈ refs v → j < s.heap.size
  | .cap w rest, c :: cs, h, j, hj => by
    unfold capsV at h
    rcases List.mem_append.mp hj with hj | hj
    · rcases h.1 with ⟨_, h | h⟩ | ⟨_, _, h⟩
      · rw [h.2] at hj; cases hj
      · exact cloV_lt w h j hj
      · exact (h j hj).1
    · exact capsV_lt rest cs h.2 j hj
  | .none, _, _, _, hj => by cases hj
  | .num, _, _, _, hj => by cases hj
  | .obj _, c, h, _, _ => by cases c <;> (unfold capsV at h; exact h.elim)
  | .box _, c, h, _, _ => by cases c <;> (unfold capsV at h; exact h.elim)
  | .crate _, c, h, _, _ => by cases c <;> (unfold capsV at h; exact h.elim)
  | .clo _ _ _ _, c, h, _, _ => by cases c <;> (unfold capsV at h; exact h.elim)
  | .cap _ _, [], h, _, _ => by unfold capsV at h; exact h.elim
end

theorem valOK_lt {s : St} {ty : Nat → Ty} {t : Ty} {v : Val} (h : valOK s ty t v) : ∀ j, j ∈ refs v → j < s.heap.size := by
  intro j hj
  by_cases ht : t = .F
  · subst ht
    rcases h with h | h
    · rw [h.2] at hj; cases hj
    · exact cloV_lt v h j hj
  · exact ((valOK_out ht h).2 j hj).1

omit [Cert] in
omit [Cert] in
theorem live_of_bound {s : St} {v : Val} {top : Nat}
    (h : ∀ j, j ∈ refs v → ∃ l, objLev s j = some l ∧ l ≤ top) : Live s v := by
  intro j hj; obtain ⟨l, hl, _⟩ := h j hj; exact ⟨l, hl⟩

theorem postE_same {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} {r : Option Reg} {et : ETy} {v : Val}
    (hi : Inv s ty (c :: cs)) (hc : ∀ fr frs, s.frames = fr :: frs → claim s fr.base c.args r v)
    (hv : ValE s ty et v) (hl : Live s v) : PostE s ty c cs r et v s :=
  ⟨ty, Extends_refl s ty, hi, rfl, rfl, rfl, rfl, Keeps_refl s _, hc, hv, hl⟩

theorem evalE_num {g : Nat} {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} (hi : Inv s ty (c :: cs)) :
    evalE (g + 1) .num s = .ok .num s ∧ PostE s ty c cs none .N .num s :=
  ⟨rfl, postE_same hi (fun _ _ _ => ⟨trivial, rfl⟩) ⟨trivial, rfl⟩ (fun j hj => by simp [refs] at hj)⟩

theorem evalE_var {g : Nat} {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} (hi : Inv s ty (c :: cs))
    {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) {x : String} {t : Ty}
    (ht : c.env.types.lookup x = some t) :
    ∃ v, evalE (g + 1) (.var x) s = .ok v s ∧ PostE s ty c cs (c.env.region.lookup x) t.e v s := by
  obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
  obtain ⟨v, hv, hval, hb, hc⟩ := name_facts hf ht
  refine ⟨v, lookup_run hfr hv, postE_same hi ?_ (valE_of_valOK t hval) (live_of_bound hb)⟩
  intro fr' frs' e
  rw [hfr] at e; cases e; exact hc

omit [Cert] in
theorem stack_split {s : St} (ha : ArenaOK s) (hs : 0 < s.stack.size) :
    ∃ L t, s.stack.toList = L ++ [t] ∧ t ∉ L ∧ L.length = s.stack.size - 1 := by
  have hlen0 : s.stack.toList.length = s.stack.size := Array.length_toList
  have hne : s.stack.toList ≠ [] := by
    intro e; rw [e] at hlen0; simp at hlen0; omega
  have e : s.stack.toList = s.stack.toList.dropLast ++ [s.stack.toList.getLast hne] :=
    (List.dropLast_concat_getLast hne).symm
  refine ⟨_, _, e, ?_, ?_⟩
  · have hnd := ha.2.1
    rw [e] at hnd
    intro hm; exact (List.nodup_append.mp hnd).2.2 _ hm _ (by simp) rfl
  · simp [List.length_dropLast, hlen0]

theorem evalE_new {g : Nat} {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} (hi : Inv s ty (c :: cs))
    {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) (t : Ty) (hlt : leadTy t = t) (hF : t ≠ .F) :
    evalE (g + 1) (.new t) s = .ok (.obj s.heap.size) (allocd s) ∧
      PostE s ty c cs (some (.E c.env.d)) t.e (.obj s.heap.size) (allocd s) := by
  obtain ⟨ha, hh, ho, hsz, hfs⟩ := hi
  refine ⟨newObj_run ho hsz, ?_⟩
  obtain ⟨L, t0, hs, htL, hlen⟩ := stack_split ha hsz
  have hf := (frameOK_of_inv ⟨ha, hh, ho, hsz, hfs⟩ hfr).1
  refine ⟨tyNew s ty t, Extends_tyNew s ty t, ⟨ha, HeapOK_allocd ha hs hh t, ho, hsz, ?_⟩,
    rfl, rfl, rfl, rfl, Keeps_allocd s _, ?_, ?_, ?_⟩
  · have e1 : (allocd s).stack.size = s.stack.size := rfl
    have e2 : (allocd s).frames = s.frames := rfl
    rw [e1, e2]
    exact FramesOK_keeps (Keeps_allocd s s.stack.size) (Extends_tyNew s ty t) _ _ _ (by omega) hfs
  · intro fr' frs' e
    refine ⟨?_, trivial⟩
    intro j hj
    rw [hfr] at e; cases e; simp [refs] at hj; subst hj
    rw [objLev_allocd_new hs htL, hlen, ← hf.1]
  · apply valE_of_valOK t
    refine valOK_plain hF trivial ?_
    intro j hj; simp [refs] at hj; subst hj
    exact ⟨by simp [allocd], by simp [tyNew, hlt]⟩
  · intro j hj; simp [refs] at hj; subst hj; exact ⟨_, objLev_allocd_new hs htL⟩

/-- B2 as `regionE` gives it: a series of series' or of boxes' region, weakened; nothing for a
series of number. -/
def itemReg (t : Ty) (r : Option Reg) : Option Reg :=
  match t with
  | .SS => r.map Reg.weaken
  | .SB => r.map Reg.weaken
  | .SX => r.map Reg.weaken
  | .ST => r.map Reg.weaken
  | .SF => r.map fun r => unknownF r.weaken
  | _ => none

omit [Cert] in
theorem mem_of_getElem0 {a : Array Val} {w : Val} (h : a[0]? = some w) : w ∈ a.toList := by
  have : a.toList[0]? = some w := by simpa using h
  exact List.mem_of_getElem? this

theorem evalE_item {g : Nat} {s : St} {ty : Nat → Ty} {c : FC} {cs : List FC} (hi : Inv s ty (c :: cs))
    {fr : Frame} {frs : List Frame} (hfr : s.frames = fr :: frs) {x : String} {t : Ty} {et : ETy}
    (ht : c.env.types.lookup x = some t) (het : elemOf t = some et) (hreg : (c.env.region.lookup x).isSome) :
    match evalE (g + 1) (.item x) s with
    | .ok v s' => PostE s ty c cs (itemReg t (c.env.region.lookup x)) et v s'
    | .error e s' => ErrE e s' := by
  obtain ⟨hf, _⟩ := frameOK_of_inv hi hfr
  obtain ⟨v, hv, hval, hb, hc⟩ := name_facts hf ht
  have ha := hi.1
  have hh := hi.2.1
  show (EStateM.bind (lookup x) (fun a => EStateM.bind (chk a) (fun o => firstElem o)) s) |>
    (fun r => match r with
      | .ok v s' => PostE s ty c cs (itemReg t (c.env.region.lookup x)) et v s'
      | .error e s' => ErrE e s')
  unfold EStateM.bind
  rw [lookup_run hfr hv]
  simp only
  have nonobj : ∀ w : Val, (∀ i, w ≠ .obj i) →
      (match (match chk w s with
        | .ok a s' => firstElem a s'
        | .error e s' => .error e s') with
      | .ok v s' => PostE s ty c cs (itemReg t (c.env.region.lookup x)) et v s'
      | .error e s' => ErrE e s') := by
    intro w hw
    rw [chk_nonobj hw]
    simp only
    have : firstElem w s = .error .halt s := by
      cases w with
      | obj i => exact absurd rfl (hw i)
      | none => rfl
      | num => rfl
      | box _ => rfl
      | crate _ => rfl
      | clo _ _ _ _ => rfl
      | cap _ _ => rfl
    rw [this]
    exact rfl
  cases v with
  | none => exact nonobj .none (fun _ h => by cases h)
  | num => exact nonobj .num (fun _ h => by cases h)
  | box u => exact nonobj (.box u) (fun _ h => by cases h)
  | crate u => exact nonobj (.crate u) (fun _ h => by cases h)
  | clo a b u w => exact nonobj (.clo a b u w) (fun _ h => by cases h)
  | cap u w => exact nonobj (.cap u w) (fun _ h => by cases h)
  | obj i =>
    obtain ⟨l, hl, _⟩ := hb i (by simp [refs])
    rw [chk_live ha hh hl]
    simp only
    have hi' : i < s.heap.size := objLev_lt hl
    cases hw : s.heap[i].elems[0]? with
    | none =>
      have : firstElem (.obj i) s = .error .halt s := by
        simp [firstElem, getObj, hi', hw, bind, EStateM.bind, get, getThe, MonadStateOf.get, EStateM.get,
          pure, EStateM.pure, throw, throwThe, MonadExceptOf.throw, EStateM.throw]
      rw [this]
      exact rfl
    | some w =>
      rw [firstElem_run hi' hw]
      simp only
      have hmem := mem_of_getElem0 hw
      obtain ⟨_, _, hS, hW2, hK, _⟩ := hh i hi'
      have hFt : t ≠ .F := by intro e; subst e; simp [elemOf] at het
      obtain ⟨_, hty⟩ := (valOK_out hFt hval).2 i (by simp [refs])
      have hK := hK _ hmem
      have hbelow : ∀ j, j ∈ refs w → ∃ l', objLev s j = some l' ∧ l' ≤ l := by
        intro j hj
        obtain ⟨_, _, hlev⟩ := hW2 _ hmem j hj
        exact hlev l hl
      refine postE_same hi ?_ ?_ ?_
      · intro fr' frs' e
        rw [hfr] at e; cases e
        cases t with
        | S => exact hS hty w hmem
        | SS | SB | SX | ST =>
          obtain ⟨r0, hr0⟩ := Option.isSome_iff_exists.mp hreg
          rw [hr0] at hc ⊢
          exact claim_below (by simp [refs]) hl (hK.1 (by rw [hty]; simp [leadTy])) hbelow r0 hc
        | SF =>
          obtain ⟨r0, hr0⟩ := Option.isSome_iff_exists.mp hreg
          rw [hr0] at hc ⊢
          obtain ⟨hv, hk⟩ := hK.2 hty
          exact claim_belowF (by simp [refs]) hl hv hk hbelow r0 hc
        | F => simp [elemOf] at het
        | MS => simp [elemOf] at het
        | X => simp [elemOf] at het
        | T => simp [elemOf] at het
        | P => simp [elemOf] at het
        | MM => simp [elemOf] at het
        | MB => simp [elemOf] at het
        | MT => simp [elemOf] at het
        | B => simp [elemOf] at het
        | C => simp [elemOf] at het
      · cases t with
        | S => simp [elemOf] at het; subst het; exact hS hty w hmem
        | SS =>
          simp [elemOf] at het; subst het
          refine ⟨hK.1 (by rw [hty]; simp [leadTy]), ?_⟩
          intro j hj; obtain ⟨a, b, _⟩ := hW2 _ hmem j hj; exact ⟨a, (b (by rw [hty]; simp [leadTy])).trans (by rw [hty]; rfl)⟩
        | SB =>
          simp [elemOf] at het; subst het
          refine ⟨hK.1 (by rw [hty]; simp [leadTy]), ?_⟩
          intro j hj; obtain ⟨a, b, _⟩ := hW2 _ hmem j hj; exact ⟨a, (b (by rw [hty]; simp [leadTy])).trans (by rw [hty]; rfl)⟩
        | SX =>
          simp [elemOf] at het; subst het
          refine ⟨hK.1 (by rw [hty]; simp [leadTy]), ?_⟩
          intro j hj; obtain ⟨a, b, _⟩ := hW2 _ hmem j hj; exact ⟨a, (b (by rw [hty]; simp [leadTy])).trans (by rw [hty]; rfl)⟩
        | ST =>
          simp [elemOf] at het; subst het
          refine ⟨hK.1 (by rw [hty]; simp [leadTy]), ?_⟩
          intro j hj; obtain ⟨a, b, _⟩ := hW2 _ hmem j hj; exact ⟨a, (b (by rw [hty]; simp [leadTy])).trans (by rw [hty]; rfl)⟩
        | SF => simp [elemOf] at het; subst het; exact (hK.2 hty).1
        | F => simp [elemOf] at het
        | MS => simp [elemOf] at het
        | X => simp [elemOf] at het
        | T => simp [elemOf] at het
        | P => simp [elemOf] at het
        | MM => simp [elemOf] at het
        | MB => simp [elemOf] at het
        | MT => simp [elemOf] at het
        | B => simp [elemOf] at het
        | C => simp [elemOf] at het
      · intro j hj
        obtain ⟨l', hl', _⟩ := hbelow j hj
        exact ⟨l', hl'⟩

end Cufet
