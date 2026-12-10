"""
An executable model of Cufet's region discipline.

  * one core language (series, nested series, rabbits, first-order functions),
  * one machine that mirrors the compiled runtime (a stack of arenas, a call pushes none,
    `Done.` frees the top arena, a `Return` out of a rabbit merges it down, a series is a
    header plus a buffer that is reallocated where the allocator currently points),
  * checker A: the rules as the C# checker implements them today (abstracted),
  * checker B: the repaired rules that the soundness proof is about.

A checker returns (accepted, annotations). The annotations are what the compiler would be told:
for a store, the arena an allocation override points at, and whether the value is deep-copied.

Programs are plain tuples so they can be generated, printed and compared.

  type  : 'N' | 'S' | 'SS' | 'B'           number, series of number, series of series of number, box
          'SB' | 'C'                       series of box; crate, an object holding a box
  expr  : ('num',) | ('var', x) | ('new', T) | ('item', x) | ('call', f, [x, ...])
          ('newbox', e)                    a new box { the items (e) }
          ('field', b)                     b's items
          ('newbox', e, e2), ('field', b, 'spare')    with SPARE: a box with a second field
          ('newcrate', e)                  a new crate { the inner (e) }
          ('inner', c)                     c's inner
  stmt  : ('def', sid, x, T, e)            Define x as e.
          ('set', sid, x, e)               x becomes e.
          ('ins', sid, x, e)               Insert e into x.
          ('insitem', sid, x, e)           Insert e into item 1 of x.      (a computed target)
          ('seti', sid, x, e)              Item 1 of x becomes e.
          ('rabbit', sid, [stmt])          Pull a rabbit. ... Done.
          ('if', sid, [stmt], [stmt])      If <unknown>: ... Otherwise: ... Done.
          ('ret', sid, e)                  Return e.
          ('use', sid, x)                  State x.
          ('calls', sid, f, [x, ...])      Cast f on (...).
          ('setf', sid, b, e)              b's items becomes e.
          ('insf', sid, b, e)              Insert e into b's items.
          ('callm', sid, m, [b, x, ...])   Cast m on (b, ...).    (a method: `one` IS b, not a copy)
          ('setin', sid, c, e)             c's inner becomes e.
          ('loop', sid, [stmt])            While <a counter> is less than 2, repeat: ... Done.
          ('each', sid, row, x, [stmt])    For each row in x, repeat: ... Done.
          ('stop', sid) | ('skip', sid)    Stop. | Skip.     (inside a loop)
          ('try', sid, [stmt], [stmt])     Try to: ... Done. In case of failure: ... Done.
          ('fail', sid)                    Cast failing on ().   (inside a Try: fails, or not)
  func  : (name, [(param, T)], retT | None, [stmt])
          A function named m<n> is a method written `unto box`; its first parameter is `one`.

  A BOX is `Define object box with (the series of number items).` It is a C struct, held in its
  variable and copied whole wherever it is stored — but the series in its field is SHARED with the
  original, as GRAMMAR says a copy treats a series field. So a box carries a pointer into an arena
  exactly as a series does, and storing one stores that pointer. Only a method's receiver is not
  copied: a method that changes `one` changes the caller's box.

  A CRATE is `Define object crate with (the box inner).` Copying it copies the box inside it, and
  that box still shares its series. A SERIES OF BOX holds boxes by value in its buffer, so a box
  inserted into one leaves its series pointer in the series' arena.
  prog  : ([func], [stmt])
"""

SERIES = ('S', 'SS', 'SB')
ELEM = {'S': 'N', 'SS': 'S', 'SB': 'B'}
# What carries a pointer into an arena: a series, and an object whose field leads to one.
REGIONED = SERIES + ('B', 'C')


# ───────────────────────────── the machine ─────────────────────────────

# How a series finds the arena to grow in.
#   None        today's runtime: wherever the allocator points (the top arena, or an override)
#   'forward'   the header remembers its ARENA, and an arena merged down by a Return forwards to
#               the one it was merged into
#   'depth'     the header remembers only its DEPTH, a number, which a merge leaves stale
HOME = None

# A box with a second series field, `spare`: one region then speaks for two series.
SPARE = False


class Unsafe(Exception):
    """A freed object was reached."""


class Halt(Exception):
    """The program stopped itself (an index out of range). Safe."""


class Ret(Exception):
    def __init__(self, value):
        self.value = value


class Failed(Exception):
    """A call that failed, on its way to the `Try` around it. Every rabbit it leaves is freed."""


class LeaveLoop(Exception):
    """`Stop.` (stop=True) or `Skip.` leaving a loop's body. Every rabbit it leaves is freed."""
    def __init__(self, stop):
        self.stop = stop


class Arena:
    __slots__ = ('freed', 'parent')

    def __init__(self):
        self.freed = False
        self.parent = None          # set when merged down into another arena


def find(a):
    while a.parent is not None:
        a = a.parent
    return a


class Obj:
    __slots__ = ('hdr', 'buf', 'elems', 'T', 'depth')

    def __init__(self, T, arena, depth=0):
        self.T = T
        self.depth = depth          # the stack index it was made at; only 'depth' mode reads it
        self.hdr = arena
        self.buf = arena
        self.elems = []


class Box:
    """An object `box`: a struct whose field `items` (and, with SPARE, `spare`) points at a series."""
    __slots__ = ('items', 'spare')

    def __init__(self, items, spare=None):
        self.items = items
        self.spare = spare


class Crate:
    """An object `crate`: a struct with one field, `inner`, a box held by value."""
    __slots__ = ('inner',)

    def __init__(self, inner):
        self.inner = inner


def copied(v):
    """An object is copied wherever it is stored, field by field; a series it points at is not."""
    if isinstance(v, Box):
        return Box(v.items, v.spare)
    if isinstance(v, Crate):
        return Crate(copied(v.inner))
    return v


class Frame:
    __slots__ = ('base', 'scopes')

    def __init__(self, base, params):
        self.base = base            # index of the arena that was on top when the call began
        self.scopes = [params]


class Machine:
    def __init__(self, prog, ann, choices=(), realloc=True, strong=True, fuel=400):
        self.funcs = {f[0]: f for f in prog[0]}
        self.main = prog[1]
        self.ann = ann
        self.choices = list(choices)
        self.choice_at = 0
        self.asked = 0              # how many choices the run wanted
        self.realloc = realloc
        self.strong = strong
        self.fuel = fuel
        self.stack = [Arena()]
        self.override = None
        self.frames = []

    # -- allocation and liveness
    def arena(self):
        return self.stack[self.override] if self.override is not None else self.stack[-1]

    def alive(self, o):
        return not find(o.hdr).freed and not find(o.buf).freed

    def chk(self, v):
        if isinstance(v, Obj) and not self.alive(v):
            raise Unsafe()
        return v

    def deep(self, v, seen=None):
        if isinstance(v, Box):
            self.deep(v.items, seen)
            self.deep(v.spare, seen)
            return
        if isinstance(v, Crate):
            self.deep(v.inner, seen)
            return
        if not isinstance(v, Obj):
            return
        seen = seen if seen is not None else set()
        if id(v) in seen:
            return
        seen.add(id(v))
        self.chk(v)
        for e in v.elems:
            self.deep(e, seen)

    def copy_into(self, v, arena):
        if isinstance(v, Box):
            return Box(self.copy_into(v.items, arena), self.copy_into(v.spare, arena))
        if isinstance(v, Crate):
            return Crate(self.copy_into(v.inner, arena))
        if not isinstance(v, Obj):
            return v
        self.chk(v)
        c = Obj(v.T, arena, self.stack.index(arena))
        c.elems = [self.copy_into(e, arena) for e in v.elems]
        return c

    def check_everything(self):
        for fr in self.frames:
            for sc in fr.scopes:
                for v in sc.values():
                    self.deep(v)

    # -- variables
    def lookup(self, x):
        for sc in reversed(self.frames[-1].scopes):
            if x in sc:
                return sc[x]
        raise KeyError(x)

    def assign(self, x, v):
        for sc in reversed(self.frames[-1].scopes):
            if x in sc:
                sc[x] = v
                return
        raise KeyError(x)

    # -- expressions
    def eval(self, e):
        k = e[0]
        if k == 'num':
            return 0
        if k == 'var':
            return self.lookup(e[1])
        if k == 'new':
            a = self.arena()
            return Obj(e[1], a, self.stack.index(a))
        if k == 'item':
            o = self.chk(self.lookup(e[1]))
            if not o.elems:
                raise Halt()
            return o.elems[0]
        if k == 'call':
            return self.call(e[1], [self.lookup(a) for a in e[2]])
        if k == 'newbox':
            return Box(self.eval(e[1]), self.eval(e[2]) if len(e) > 2 else None)
        if k == 'field':
            return getattr(self.lookup(e[1]), e[2] if len(e) > 2 else 'items')
        if k == 'newcrate':
            return Crate(copied(self.eval(e[1])))
        if k == 'inner':
            return self.lookup(e[1]).inner
        raise ValueError(k)

    def call(self, name, args):
        if len(self.frames) > 40:            # recursion that goes on: stop the run, as fuel does
            raise Halt()
        f = self.funcs[name]
        # Every argument is copied as it is passed, but a method's receiver: `one` is the caller's box.
        passed = [a if name.startswith('m') and i == 0 else copied(a) for i, a in enumerate(args)]
        fr = Frame(len(self.stack) - 1, {p: a for (p, _), a in zip(f[1], passed)})
        self.frames.append(fr)
        try:
            self.block(f[3], scoped=False)
            return None
        except Ret as r:
            return r.value
        finally:
            self.frames.pop()

    # -- statements
    def block(self, body, scoped=True):
        fr = self.frames[-1]
        if scoped:
            fr.scopes.append({})
        try:
            for s in body:
                self.step(s)
        finally:
            if scoped:
                fr.scopes.pop()

    def store_value(self, sid, v):
        a = self.ann.get(sid)
        if a and a.get('copy') is not None:
            v = self.copy_into(v, self.stack[self.frames[-1].base + a['copy']])
        return v

    def grow(self, sid, o):
        if not self.realloc:
            return
        if HOME == 'forward':
            o.buf = o.hdr                    # find() follows a merge to where the header now is
            return
        if HOME == 'depth':
            o.buf = self.stack[min(o.depth, len(self.stack) - 1)]
            return
        a = self.ann.get(sid)
        saved = self.override
        if a and a.get('ov') is not None:
            self.override = self.frames[-1].base + a['ov']
        o.buf = self.arena()
        self.override = saved

    def step(self, s):
        self.fuel -= 1
        if self.fuel < 0:
            raise Halt()
        k, sid = s[0], s[1]
        fr = self.frames[-1]
        if k == 'def':
            fr.scopes[-1][s[2]] = copied(self.eval(s[4]))
        elif k == 'set':
            self.assign(s[2], self.store_value(sid, copied(self.eval(s[3]))))
        elif k == 'setf':
            v = self.eval(s[3])
            setattr(self.lookup(s[2]), s[4] if len(s) > 4 else 'items', self.store_value(sid, v))
        elif k == 'insf':
            v = self.eval(s[3])
            o = self.chk(getattr(self.lookup(s[2]), s[4] if len(s) > 4 else 'items'))
            v = self.store_value(sid, v)
            self.grow(sid, o)
            o.elems.append(v)
        elif k == 'callm':
            self.call(s[2], [self.lookup(a) for a in s[3]])
        elif k == 'setin':
            v = copied(self.eval(s[3]))
            self.lookup(s[2]).inner = self.store_value(sid, v)
        elif k == 'ins':
            v = copied(self.eval(s[3]))
            o = self.chk(self.lookup(s[2]))
            v = self.store_value(sid, v)
            self.grow(sid, o)
            o.elems.append(v)
        elif k == 'insitem':
            v = self.eval(s[3])
            outer = self.chk(self.lookup(s[2]))
            if not outer.elems:
                raise Halt()
            o = self.chk(outer.elems[0])
            v = self.store_value(sid, v)
            self.grow(sid, o)
            o.elems.append(v)
        elif k == 'seti':
            v = self.eval(s[3])
            o = self.chk(self.lookup(s[2]))
            if not o.elems:
                raise Halt()
            o.elems[0] = self.store_value(sid, copied(v))
        elif k == 'rabbit':
            self.stack.append(Arena())
            depth_scopes = len(fr.scopes)
            try:
                self.block(s[2])
            except Ret:
                # a Return out of a rabbit: the arena is merged down, not freed
                top = self.stack.pop()
                top.parent = self.stack[-1]
                del fr.scopes[depth_scopes:]
                raise
            except (LeaveLoop, Failed):
                # `Stop.`, `Skip.` or a failure out of a rabbit leaves it as `Done.` does: freed
                self.stack.pop().freed = True
                del fr.scopes[depth_scopes:]
                raise
            else:
                self.stack.pop().freed = True
        elif k == 'if':
            self.block(s[2] if self.choose() else s[3])
        elif k == 'loop':
            for _ in range(3):                   # the run decides how many turns, as it decides an If
                if not self.choose():
                    break
                try:
                    self.block(s[2])
                except LeaveLoop as leave:
                    if leave.stop:
                        break
        elif k == 'each':
            o = self.chk(self.lookup(s[3]))
            for i in range(len(o.elems)):
                if i >= len(o.elems):
                    break
                fr.scopes.append({s[2]: copied(self.chk(o.elems[i]) if isinstance(o.elems[i], Obj) else o.elems[i])})
                try:
                    self.block(s[4], scoped=False)
                except LeaveLoop as leave:
                    if leave.stop:
                        break
                finally:
                    fr.scopes.pop()
        elif k in ('stop', 'skip'):
            raise LeaveLoop(k == 'stop')
        elif k == 'fail':
            if self.choose():                    # the run decides whether this call fails
                raise Failed()
        elif k == 'try':
            depth = len(fr.scopes)
            try:
                self.block(s[2])
            except Failed:
                del fr.scopes[depth:]
                self.block(s[3])
        elif k == 'ret':
            raise Ret(copied(self.eval(s[2])))
        elif k == 'use':
            self.deep(self.lookup(s[2]))
        elif k == 'calls':
            self.call(s[2], [self.lookup(a) for a in s[3]])
        else:
            raise ValueError(k)
        if self.strong:
            self.check_everything()

    def choose(self):
        """The next branch the run takes: a bit from `choices`, or 0 once they run out."""
        self.asked += 1
        bit = self.choices[self.choice_at] if self.choice_at < len(self.choices) else 0
        self.choice_at += 1
        return bit

    def run(self):
        self.frames.append(Frame(0, {}))
        try:
            self.block(self.main, scoped=False)
            if self.strong:
                self.check_everything()
            return 'ok'
        except Halt:
            return 'ok'
        except Unsafe:
            return 'unsafe'


def count_ifs(prog):
    def n(body):
        t = 0
        for s in body:
            if s[0] == 'if':
                t += 1 + n(s[2]) + n(s[3])
            elif s[0] in ('rabbit', 'loop'):
                t += n(s[2])
            elif s[0] == 'try':
                t += 1 + n(s[2]) + n(s[3])
            elif s[0] == 'each':
                t += n(s[4])
        return t
    return n(prog[1]) + sum(n(f[3]) for f in prog[0])


def is_safe(prog, ann, strong=True):
    """Runs every path, with and without reallocation on growth. True when nothing freed is reached."""
    import itertools
    # a function called twice asks its `if` twice, so let the run say how many choices it wanted
    for realloc in (True, False):
        pending = [()]
        seen = set()
        while pending:
            ch = pending.pop()
            if ch in seen:
                continue
            seen.add(ch)
            m = Machine(prog, ann, ch, realloc=realloc, strong=strong)
            if m.run() == 'unsafe':
                return False
            if m.asked > len(ch) and len(ch) < 10:
                for tail in itertools.product((0, 1), repeat=min(m.asked, 10) - len(ch)):
                    pending.append(ch + tail)
    return True


# ───────────────────────────── typing (shared) ─────────────────────────────

class Reject(Exception):
    pass


def expr_type(e, types, funcs):
    k = e[0]
    if k == 'num':
        return 'N'
    if k == 'var':
        return types[e[1]]
    if k == 'new':
        return e[1]
    if k == 'item':
        return ELEM[types[e[1]]]
    if k == 'call':
        return funcs[e[1]][2]
    if k == 'newbox':
        return 'B'
    if k == 'field':
        return 'S'
    if k == 'newcrate':
        return 'C'
    if k == 'inner':
        return 'B'
    raise ValueError(k)


# ───────────────────────────── checker A: as implemented ─────────────────────────────
# One number per variable: the rabbit depth it was DEFINED at; a parameter is 0.
#   ValueDepthOf      : variable -> its depth; a literal -> the current depth; a call -> the max
#                       of the arguments its return-depth signature names; anything else -> 0.
#   ContainerDepthOf  : variable -> its depth; anything else -> the current depth.
#   CheckRegionStore  : refuse when value depth > target depth.
#   EscapeDepthFor    : the same arithmetic, except "anything else" is the current depth; when the
#                       value is deeper than the target, copy it into the target's arena and point
#                       the allocator there for the store.
#   Return-depth signature: a syntactic walk over Define / becomes / Return (not over stores).

def check_A(prog):
    funcs = {}
    ann = {}
    sigs = {}
    try:
        for f in prog[0]:
            _A_body(f[3], {p: 0 for p, _ in f[1]}, {p: t for p, t in f[1]}, 0, funcs, sigs, ann)
            if f[2] in SERIES:
                sigs[f[0]] = _A_signature(f, funcs, sigs)
            funcs[f[0]] = f
        _A_body(prog[1], {}, {}, 0, funcs, sigs, ann)
    except Reject:
        return False, {}
    return True, ann


def _A_signature(f, funcs, sigs):
    params = {p: i for i, (p, t) in enumerate(f[1]) if t in SERIES}
    all_ref = set(params.values())
    local = {}
    result = set()

    def sym(e):
        k = e[0]
        if k == 'var':
            if e[1] in params:
                return {params[e[1]]}
            return set(local.get(e[1], ()))
        if k == 'call':
            r = set()                    # callees are checked first, so the signature is known
            for i in sigs.get(e[1], ()):
                r |= sym(('var', e[2][i]))
            return r
        if k == 'item':
            return sym(('var', e[1]))
        return set()

    def walk(body):
        for s in body:
            if s[0] == 'def':
                local[s[2]] = sym(s[4])
            elif s[0] == 'set':
                local.setdefault(s[2], set()).update(sym(s[3]))
                if s[2] in params:           # a reassigned parameter is still read as the parameter
                    pass
            elif s[0] == 'ret':
                result.update(sym(s[2]))
            elif s[0] == 'if':
                walk(s[2]); walk(s[3])
            elif s[0] == 'rabbit':
                walk(s[2])
    walk(f[3])
    return sorted(result)


def _A_body(body, depth, types, d, funcs, sigs, ann):
    depth = dict(depth)
    types = dict(types)

    def value_depth(e):
        if expr_type(e, types, funcs) not in SERIES:
            return 0
        k = e[0]
        if k == 'var':
            return depth[e[1]]
        if k == 'new':
            return d
        if k == 'call':
            return max([depth[e[2][i]] for i in sigs.get(e[1], [])
                        if types[e[2][i]] in SERIES] + [0])
        return 0

    def escape(e, target):
        if expr_type(e, types, funcs) not in SERIES:
            vd = d
        elif e[0] == 'var':
            vd = depth[e[1]]
        elif e[0] == 'call':
            vd = value_depth(e)
        else:
            vd = d
        return target if vd > target else None

    def store(sid, e, target):
        if value_depth(e) > target:
            raise Reject()
        t = escape(e, target)
        if t is not None:
            is_series = expr_type(e, types, funcs) in SERIES
            ann[sid] = {'ov': t, 'copy': t if is_series else None}

    for s in body:
        k, sid = s[0], s[1]
        if k == 'def':
            depth[s[2]] = d
            types[s[2]] = s[3]
        elif k == 'set':
            store(sid, s[3], depth[s[2]])
        elif k in ('ins', 'seti'):
            store(sid, s[3], depth[s[2]])
        elif k == 'insitem':
            store(sid, s[3], d)
        elif k == 'rabbit':
            _A_body(s[2], depth, types, d + 1, funcs, sigs, ann)
        elif k == 'if':
            _A_body(s[2], depth, types, d, funcs, sigs, ann)
            _A_body(s[3], depth, types, d, funcs, sigs, ann)


# ───────────────────────────── checker B: the repaired rules ─────────────────────────────
# A series-typed name carries a REGION, a claim about the level of the object it names, relative
# to the frame's base b:
#     ('E', k)   exactly  b + k       made in this frame, at rabbit depth k
#     ('M', k)   at most  b + k
#     ('A', i)   it IS the object passed as parameter i
#     ('B', P)   at most the level of some parameter in P
# and a SLOT depth, the rabbit depth its Define sits at.
#
# An OBJECT carries the region of the series it leads to: a box, its `items`; a crate, its box's.
# Copying one shares that series, so a box made from a series, a box's field, and a crate made
# from a box all carry the one region, exactly. A field set (`b's items becomes e`) is a
# reassignment of what the variable carries, judged against the variable's slot as `becomes` is.
# A method's RECEIVER is the caller's own box: a method that sets `one`'s field reports it
# (SETONE), and the caller must hold that box at its current depth, as a store into a parameter
# asks of the series passed.

MUTANT = None      # set to one of MUTANTS to remove a single rule of checker B

MUTANTS = {
    'store-no-bound':       'a store into a series made here does not compare levels',
    'param-store-unsummarised': 'a store into a parameter is not recorded for the caller to check',
    'param-store-any-depth': 'a parameter that is stored into may be passed from any depth',
    'store-into-anything':  'a store is allowed into a series whose level is not known exactly',
    'becomes-no-bound':     'a reassignment does not compare the value against the slot',
    'item-keeps-exact':     'an element is taken to live exactly where its series does',
    'fresh-result-at-zero': 'a call that returns a fresh series is taken to return it at depth 0',
    'below-as-same':        'a value reached THROUGH a parameter is taken to be that parameter',
    'no-override':          'growth is not redirected to the series being grown',
    'join-takes-left':      'after an If, the first arm is believed',
    'field-no-bound':       "a field set does not compare the value against the object's slot",
    'setone-unsummarised':  "a method setting `one`'s field is not recorded for the caller to check",
    'setone-any-slot':      "the caller does not check where the receiver is held",
    'receiver-keeps-region': "after a method that sets `one`, the receiver is believed unchanged",
    'object-unregioned':    'an object parameter or result carries no region',
    'field-replaces':       "with two series fields, a field set gives the object the value's region alone",
    'loop-one-pass':        'a loop body is checked once, from the regions before the loop',
    'stop-not-joined':      'what a name holds at a `Stop` is not joined into the regions after the loop',
    'row-exact':            "a For each name is taken to live exactly where its series does",
    'recursion-one-pass':   'a function that calls itself is checked once, against an empty summary of itself',
    'fail-not-joined':      'a failure handler is checked from the regions before the Try, not those where it may fail',
}


def ub(r):
    return r[1] if r[0] in ('E', 'M') else 0


def join(r1, r2):
    if r1 is None or r2 is None:
        return r1 if r2 is None else r2
    if r1 == r2:
        return r1
    if r1[0] in 'AB' and r2[0] in 'AB':
        p = lambda r: frozenset([r[1]]) if r[0] == 'A' else r[1]
        return ('B', p(r1) | p(r2))
    return ('M', max(ub(r1), ub(r2)))


def weaken(r):
    if r[0] == 'E':
        return ('M', r[1])
    if r[0] == 'A':
        return ('B', frozenset([r[1]]))
    return r


def join_ret(a, b):
    if a is None:
        return b
    if b is None or a == b:
        return a
    if a != 'F' and b != 'F' and a != 'M0' and b != 'M0':
        return join(a, b)
    return 'M0'


class BEnv:
    def __init__(self, slot, region, types, d):
        self.slot, self.region, self.types, self.d = slot, region, types, d

    def copy(self):
        return BEnv(dict(self.slot), dict(self.region), dict(self.types), self.d)


def check_B(prog):
    summaries = {}       # f -> (ret summary, set of mutated parameter indices)
    funcs = {}
    ann = {}
    try:
        for f in prog[0]:
            carried = SERIES if MUTANT == 'object-unregioned' else REGIONED
            # A function that calls itself is checked against a summary of itself: first an empty
            # one, then each pass's result, until a pass changes nothing. Each part only grows — what
            # it stores into, whether it sets its receiver, the join of what it returns — and each
            # has finitely many values, so this ends.
            funcs[f[0]] = f
            summaries[f[0]] = (None, frozenset(), False)
            for _ in range(30):
                env = BEnv({p: 0 for p, _ in f[1]},
                           {p: ('A', i) for i, (p, t) in enumerate(f[1]) if t in carried},
                           {p: t for p, t in f[1]}, 0)
                st = {'ret': None, 'mut': set(), 'setone': False, 'method': f[0].startswith('m'), 'loops': [], 'tries': []}
                _B_body(f[3], env, funcs, summaries, ann, st)
                found = (st['ret'], frozenset(st['mut']), st['setone'])
                if MUTANT == 'recursion-one-pass':
                    summaries[f[0]] = found
                    break
                was = summaries[f[0]]
                grown = (join_ret(was[0], found[0]), was[1] | found[1], was[2] or found[2])
                if grown == was:
                    break
                summaries[f[0]] = grown
            else:
                raise Reject()
        _B_body(prog[1], BEnv({}, {}, {}, 0), funcs, summaries, ann,
                {'ret': None, 'mut': set(), 'setone': False, 'method': False, 'loops': [], 'tries': []})
    except Reject:
        return False, {}
    return True, ann


def _B_body(body, env, funcs, summaries, ann, st):
    """Checks a block in place: `env` is updated to the state after it. Names it defines are dropped."""
    before = set(env.slot)

    def call(f, args):
        ret, mut, setone = summaries[f]
        if setone and MUTANT != 'setone-any-slot':
            # The method sets the field of the caller's box: what it puts there lives at most as
            # long as here, so the box must be held here — or be this method's own receiver, and
            # the duty passes up.
            recv = args[0]
            if recv == 'one' and st['method'] and env.d == 0:
                st['setone'] = True
            elif env.slot[recv] != env.d:
                raise Reject()
        if setone and MUTANT != 'receiver-keeps-region':
            env.region[args[0]] = ('M', env.d)
        for i in mut:
            r = env.region[args[i]]
            if r == ('E', env.d) or MUTANT == 'param-store-any-depth':
                continue
            if r[0] == 'A' and env.d == 0:
                st['mut'].add(r[1])
                continue
            raise Reject()
        if funcs[f][2] not in (SERIES if MUTANT == 'object-unregioned' else REGIONED):
            return None
        if ret == 'F':
            return ('E', 0 if MUTANT == 'fresh-result-at-zero' else env.d)
        if ret == 'M0' or ret is None:
            return ('M', env.d)
        if ret[0] == 'A':
            return env.region[args[ret[1]]]
        out = None
        for i in ret[1]:
            out = join(out, weaken(env.region[args[i]]))
        return out

    def region(e):
        k = e[0]
        if k == 'num':
            return None
        if k == 'var':
            env.types[e[1]]                      # an unknown name is not a program
            return env.region.get(e[1])
        if k == 'new':
            return ('E', env.d)
        if k == 'item':
            if env.types[e[1]] not in ('SS', 'SB'):
                return None
            r = env.region[e[1]]
            if MUTANT == 'item-keeps-exact' and r[0] == 'E':
                return r
            if MUTANT == 'below-as-same' and r[0] == 'A':
                return r
            return weaken(r)
        if k == 'call':
            return call(e[1], e[2])
        if k in ('newbox', 'newcrate'):
            r = region(e[1])                 # it leads to the very series its field was given
            if len(e) > 2:                   # and to its second: one region speaks for both
                r = join(r, region(e[2]))
            return r
        if k in ('field', 'inner'):
            return env.region.get(e[1])      # exactly what the object carries
        raise ValueError(k)

    def set_carried(x, e, others=False):
        """`x becomes e`, or a field of x set to e: x now carries what e does — and, when `others`,
        what its other fields still lead to, so the region is the join of the old and the new."""
        r = region(e)
        if r is not None:
            if ub(r) > env.slot[x] and MUTANT not in ('becomes-no-bound', 'field-no-bound'):
                raise Reject()
            if others and MUTANT != 'field-replaces' and env.region.get(x) is not None:
                r = join(env.region[x], r)
            env.region[x] = r

    def store_into(sid, target, e):
        r = region(e)
        if HOME and r is None:
            return                           # no pointer is stored, and growth finds its own way
        if target[0] == 'E':
            if r is not None and ub(r) > target[1] and MUTANT != 'store-no-bound':
                raise Reject()
            ann[sid] = {'ov': target[1], 'copy': None}
        elif target[0] == 'A':
            if r is not None and ub(r) > 0:
                raise Reject()
            if MUTANT != 'param-store-unsummarised':
                st['mut'].add(target[1])
            ann[sid] = {'ov': 0, 'copy': None}
        elif MUTANT == 'store-into-anything':
            if r is not None and ub(r) > ub(target):
                raise Reject()
            ann[sid] = {'ov': ub(target), 'copy': None}
        else:
            raise Reject()
        if MUTANT == 'no-override':
            ann[sid] = {'ov': None, 'copy': None}

    def joined(a, b):
        """Two maps of regions, joined name by name over the names of `a`."""
        return {x: join(a[x], b.get(x, a[x])) for x in a}

    def loop(body, row=None):
        """A loop's body to a fixed point. The regions at its head are those before it, joined with
        those at the end of a turn and at every `Skip`, until a turn changes nothing; after it, those
        joined with every `Stop`. A turn may be the first or any later, so it is checked from them all."""
        head = dict(env.region)
        for _ in range(30):
            ctx = {'stops': [], 'skips': []}
            st['loops'].append(ctx)
            inner = BEnv(dict(env.slot), dict(head), dict(env.types), env.d)
            if row is not None:
                name, T, r = row
                inner.slot[name] = env.d
                inner.types[name] = T
                if r is not None:
                    inner.region[name] = r
            _B_body(body, inner, funcs, summaries, ann, st)
            st['loops'].pop()
            if MUTANT == 'loop-one-pass':
                head = joined(head, inner.region)
                break
            after = joined(head, inner.region)
            for skipped in ctx['skips']:
                after = joined(after, skipped)
            if after == head:
                break
            head = after
        else:
            raise Reject()
        out = head
        if MUTANT != 'stop-not-joined':
            for stopped in ctx['stops']:
                out = joined(out, stopped)
        for x in env.region:
            env.region[x] = out.get(x, env.region[x])

    for s in body:
        k, sid = s[0], s[1]
        if k == 'loop':
            loop(s[2])
            continue
        if k == 'each':
            T = ELEM[env.types[s[3]]]
            r = env.region.get(s[3])
            if T in REGIONED and r is not None:
                r = r if MUTANT == 'row-exact' else weaken(r)
            else:
                r = None
            loop(s[4], (s[2], T, r))
            continue
        if k in ('stop', 'skip'):
            if st['loops']:
                st['loops'][-1]['stops' if k == 'stop' else 'skips'].append(dict(env.region))
            continue
        if k == 'fail':
            if st['tries']:
                st['tries'][-1].append(dict(env.region))
            continue
        if k == 'try':
            # The handler starts from wherever the body may fail, joined; after the Try a name has
            # the join of the body's end and the handler's.
            pre_try = dict(env.region)
            points = []
            st['tries'].append(points)
            body_env = env.copy()
            _B_body(s[2], body_env, funcs, summaries, ann, st)
            st['tries'].pop()
            start = pre_try
            if MUTANT != 'fail-not-joined':
                for p in points:
                    start = joined(start, p)
            handler_env = BEnv(dict(env.slot), dict(start), dict(env.types), env.d)
            _B_body(s[3], handler_env, funcs, summaries, ann, st)
            for x in env.region:
                env.region[x] = join(body_env.region.get(x, env.region[x]), handler_env.region.get(x, env.region[x]))
            continue
        if k == 'def':
            r = region(s[4])
            env.slot[s[2]] = env.d
            env.types[s[2]] = s[3]
            if r is not None:
                env.region[s[2]] = r
        elif k == 'set':
            r = region(s[3])
            if r is not None:
                if ub(r) > env.slot[s[2]] and MUTANT != 'becomes-no-bound':
                    raise Reject()
                env.region[s[2]] = r
        elif k in ('setf', 'setin'):
            # The variable's own struct is changed; for a method's receiver, the caller's. A box
            # with a second series field still leads to that one too.
            set_carried(s[2], s[3], others=(k == 'setf' and SPARE))
            if s[2] == 'one' and st['method'] and MUTANT != 'setone-unsummarised':
                st['setone'] = True
        elif k == 'insf':
            target = env.region.get(s[2])
            if target is not None:           # none only under `object-unregioned`: it is not checked
                store_into(sid, target, s[3])
        elif k == 'callm':
            call(s[2], s[3])
        elif k in ('ins', 'seti'):
            target = env.region.get(s[2])
            if target is not None:           # none only under `object-unregioned`: it is not checked
                store_into(sid, target, s[3])
        elif k == 'insitem':
            # the target is an element, whose region is weakened, so its level is never known
            # exactly and the store is always refused
            store_into(sid, region(('item', s[2])), s[3])
        elif k == 'rabbit':
            env.d += 1
            _B_body(s[2], env, funcs, summaries, ann, st)
            env.d -= 1
        elif k == 'if':
            left, right = env.copy(), env.copy()
            _B_body(s[2], left, funcs, summaries, ann, st)
            _B_body(s[3], right, funcs, summaries, ann, st)
            for x in list(env.region):
                if MUTANT == 'join-takes-left':
                    env.region[x] = left.region[x]
                else:
                    env.region[x] = join(left.region[x], right.region[x])
        elif k == 'ret':
            r = region(s[2])
            if r is not None:
                norm = 'F' if r[0] == 'E' else 'M0' if r[0] == 'M' else r
                st['ret'] = join_ret(st['ret'], norm)
        elif k == 'calls':
            call(s[2], s[3])

    for x in set(env.slot) - before:
        del env.slot[x]
        env.types.pop(x, None)
        env.region.pop(x, None)


# ───────────────────────────── printing ─────────────────────────────

TYPE_WORDS = {'N': 'number', 'S': 'series of number', 'SS': 'series of series of number', 'B': 'box',
              'SB': 'series of box', 'C': 'crate'}
BOX = 'Define object box with (the series of number items).'
CRATE = 'Define object crate with (the box inner).'
FAILING = 'Bind void or failure to failing:\n    If chance, return a failure "no".\nDone.'


def show_expr(e):
    k = e[0]
    if k == 'num':
        return '5'
    if k == 'var':
        return e[1]
    if k == 'new':
        return 'a ' + TYPE_WORDS[e[1]]
    if k == 'item':
        return 'item 1 of ' + e[1]
    if k == 'newbox':
        if len(e) > 2:
            return 'a new box { the items (%s), the spare (%s) }' % (show_expr(e[1]), show_expr(e[2]))
        return 'a new box { the items (%s) }' % show_expr(e[1])
    if k == 'field':
        return "(%s's %s)" % (e[1], e[2] if len(e) > 2 else 'items')
    if k == 'newcrate':
        return 'a new crate { the inner (%s) }' % show_expr(e[1])
    if k == 'inner':
        return "(%s's inner)" % e[1]
    return 'cast %s on (%s)' % (e[1], ', '.join(e[2]))


def show_body(body, ind):
    out = []
    pad = '    ' * ind
    for s in body:
        k = s[0]
        if k == 'def':
            out.append('%sDefine %s as %s.' % (pad, s[2], show_expr(s[4])))
        elif k == 'set':
            out.append('%s%s becomes %s.' % (pad, s[2], show_expr(s[3])))
        elif k == 'ins':
            out.append('%sInsert %s into %s.' % (pad, show_expr(s[3]), s[2]))
        elif k == 'insitem':
            out.append('%sInsert %s into item 1 of %s.' % (pad, show_expr(s[3]), s[2]))
        elif k == 'seti':
            out.append('%sItem 1 of %s becomes %s.' % (pad, s[2], show_expr(s[3])))
        elif k == 'rabbit':
            out.append(pad + 'Pull a rabbit.')
            out += show_body(s[2], ind + 1)
            out.append(pad + 'Done.')
        elif k == 'if':
            out.append(pad + 'If chance:')
            out += show_body(s[2], ind + 1)
            out.append(pad + 'Done.')
            out.append(pad + 'Otherwise:')
            out += show_body(s[3], ind + 1)
            out.append(pad + 'Done.')
        elif k == 'ret':
            out.append('%sReturn %s.' % (pad, show_expr(s[2])))
        elif k == 'use':
            out.append('%sState %s.' % (pad, s[2]))
        elif k in ('calls', 'callm'):
            out.append('%sCast %s on (%s).' % (pad, s[2], ', '.join(s[3])))
        elif k == 'setf':
            out.append("%s%s's %s becomes %s." % (pad, s[2], s[4] if len(s) > 4 else 'items', show_expr(s[3])))
        elif k == 'insf':
            out.append("%sInsert %s into %s's %s." % (pad, show_expr(s[3]), s[2], s[4] if len(s) > 4 else 'items'))
        elif k == 'setin':
            out.append("%s%s's inner becomes %s." % (pad, s[2], show_expr(s[3])))
        elif k == 'loop':
            c = 'c%d' % s[1]                     # a counter of its own, so the real program ends
            out.append('%sDefine %s as 0.' % (pad, c))
            out.append('%sWhile %s is less than 2, repeat:' % (pad, c))
            out.append('%s    %s becomes %s + 1.' % (pad, c, c))
            out += show_body(s[2], ind + 1)
            out.append(pad + 'Done.')
        elif k == 'each':
            out.append('%sFor each %s in %s, repeat:' % (pad, s[2], s[3]))
            out += show_body(s[4], ind + 1) or [pad + '    State "".']
            out.append(pad + 'Done.')
        elif k == 'try':
            out.append(pad + 'Try to:')
            out += show_body(s[2], ind + 1) or [pad + '    State "".']
            out.append(pad + 'Done.')
            out.append(pad + 'In case of failure:')
            out += show_body(s[3], ind + 1) or [pad + '    State "".']
            out.append(pad + 'Done.')
        elif k == 'fail':
            out.append(pad + 'Cast failing on ().')
        elif k == 'stop':
            out.append(pad + 'Stop.')
        elif k == 'skip':
            out.append(pad + 'Skip.')
    return out


def show(prog):
    out = []
    for name, params, ret, body in prog[0]:
        head = 'Bind %s to %s' % (TYPE_WORDS[ret] if ret else 'void', name)
        if name.startswith('m'):                 # a method: `one` is not written among its parameters
            head += ' unto box'
            params = params[1:]
        if params:
            head += ', given (%s)' % ', '.join('the %s %s' % (TYPE_WORDS[t], p) for p, t in params)
        out.append(head + ':')
        out += show_body(body, 1)
        out.append('Done.')
    out += show_body(prog[1], 0)
    text = '\n'.join(out)
    if 'Cast failing on ()' in text:
        text = FAILING + '\n' + text
    box = BOX.replace('items)', 'items, the series of number spare)') if SPARE else BOX
    heads = ([box] if 'box' in text or 'crate' in text else []) + ([CRATE] if 'crate' in text else [])
    return '\n'.join(heads + [text])


def uses_boxes(prog):
    """True when the program says `box` anywhere, so it needs the object defined."""
    def body_uses(body):
        for s in body:
            if s[0] in ('setf', 'insf', 'callm'):
                return True
            if any(isinstance(part, tuple) and part and part[0] in ('newbox', 'field') for part in s):
                return True
            if s[0] == 'def' and s[3] == 'B':
                return True
            if s[0] == 'rabbit' and body_uses(s[2]):
                return True
            if s[0] == 'if' and (body_uses(s[2]) or body_uses(s[3])):
                return True
        return False
    return any(f[2] == 'B' or any(t == 'B' for _, t in f[1]) or body_uses(f[3]) for f in prog[0]) \
        or body_uses(prog[1])


def size(prog):
    def n(body):
        return sum(1 + (n(s[2]) if s[0] in ('rabbit', 'if') else 0) + (n(s[3]) if s[0] == 'if' else 0)
                   for s in body)
    return n(prog[1]) + sum(n(f[3]) + 1 for f in prog[0])
