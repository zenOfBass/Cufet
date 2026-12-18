"""
An executable model of Cufet's region discipline.

  * one core language (series, nested series, rabbits, functions; objects, loops, failures and
    function values when asked for),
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
          ('callf', sid, g, x)             Cast g on (x).        (g a function value)
          ('usef', sid, g)                 Cast g on (a series of series of number).  (reads g, and runs it)
          ('usefs', sid, fs)               each function in fs, cast on a new series
  func  : (name, [(param, T)], retT | None, [stmt])
          A function named m<n> is a method written `unto box`; its first parameter is `one`.

  With CLOSURES, two more types and one more expression:
  type  : 'F'                              void function given (the series of series of number)
          'SF'                             a series of them
  expr  : ('lam', lid, caps, [stmt])       a function with no name, given (the series of series of number q),
                                           capturing the names `caps`; its body names only q and them

  A FUNCTION VALUE is a closure as the compiler builds it: a code pointer and an ENV, a struct
  allocated in the arena that is current where the function is written, holding a snapshot of each
  name it captured. A snapshot of a series is the pointer, so the series is shared; of a box, a copy
  sharing its series. A function that captures nothing has no env and lives nowhere. Casting one
  reads its env, copies each capture into a local of the body, and runs the body as a call does: it
  pushes no arena. A name given a new value in the body changes only that local.

  With PASSING (search.py's `passing`), failures that leave a function:
  func  : a function named h<n> is FALLIBLE: `Bind T or failure to h<n>`, or `void or failure`
  expr  : ('off', ('call', h, [x, ...]))    cast h on (...) or pass the failure off
          ('orelse', ('call', h, [x, ...]), e)    cast h on (...) but on failure e
  stmt  : ('calls', sid, h, [x, ...], 'off')    Cast h on (...) or pass the failure off.
          ('failoff', sid)                 Cast failing on () or pass the failure off.   (in an h<n>)
  A call of h<n> written bare is inside a Try, and fails into it. A failure passed off leaves the
  function, and every rabbit it leaves on the way is FREED, as `Done.` frees it: the compiler copies
  the failure's message out first and then pops (CodeGenerator.cs, ESC.3), where a `Return` of a
  value merges down. Passing a failure off is not allowed inside a Try, nor at the program's top.

  With MAPS (search.py's `maps`), a map:
  type  : 'MS'                             map from number to series of number
  expr  : ('entry', m, k, e)               (the entry for k in m) but void is e     (k is 1 or 2)
  stmt  : ('put', sid, m, k, e)            In m, the entry for k becomes e.
  A map is a header and two buffers, its keys and its values, which grow together in the arena the
  header names (`cmap_N_ensure`, `cufet_arena_alloc_in(m->home, …)`). Putting a key it has replaces
  that key's value, as `Item 1 of x becomes` does; putting a new one grows both buffers, as
  `Insert` does. A lookup gives a voidable value, so the core reads one only with `but void is`.

  With TASKS (search.py's `tasks`), a task, written straight inside a rabbit's body:
  stmt  : ('task', sid, t, [stmt], e, T, x, shape)
          shape 'await':   Have rabbit start a task as t: ... Return e. Done.
                           Define x as the awaited result of t.
          shape 'channel': Define c<sid> as a channel of T.
                           Have rabbit start a task: ... Send e through c<sid>. Close c<sid>. Done.
                           Define x as (the delivery from c<sid>) but void is a T.
  A task runs on a thread of its own, in an arena of its own. What it can see of the names around
  it is DEEP-COPIED into that arena when it starts (`EmitLaunchTask`), a function value too, with
  its own copy of what it captured (since 2026-12-17). What it gives back is deep-copied to the heap,
  then into the arena of the one that receives it; the task's arena goes when the task ends, and
  the task is joined at its rabbit's `Done.`. Since nothing passes between the two threads but by
  a copy, the machine runs a task where it is started, to its end: the same reads and writes, in
  an order the other thread cannot tell from its own. The language refuses a task that changes
  what it captured; the generator never writes one.

  With TEXT (search.py's `text`), text, which needs `forward`:
  type  : 'X'                              text
          'SX'                             series of text
  expr  : ('new', 'X')                     "t{1}", a text made where it is written
          ('item', x)                      item 1 of x, x a series of text
  A text is a string the program makes, in the arena that is current, and is never changed after.
  Nothing is ever stored INTO one, so no store of a text is refused: one that may live deeper than
  where it is stored is copied there instead (`cchan_N_escapecopy`, to an arena whose depth the
  checker knows; `cchan_N_homecopy`, to the arena the target series names, when it does not). A
  plain literal is static and lives forever; the model has only made ones.

  With RECORDS (search.py's `records`), a box is printed as `a record with (the items (…))`, its
  field as `the items of b`, and a crate as a record holding one: a record is copied wherever it is
  stored, and a series in it shared, by the same rule as an object (GRAMMAR, *Value vs. reference
  semantics*), so the values and the rules are the box's. Only the real checker's code differs.

  With SHAPES (search.py's `shapes`), objects of three more shapes, each a struct with one field:
  type  : 'T'                              node: `Define object node with (the series of node kids).`
          'ST'                             series of node
          'P'                              pouch: `Define object pouch with (the map from number to
                                           series of number rows).`  (with MAPS)
          'H'                              holder: `Define object holder with (the void function act
                                           given (the series of series of number)).`  (with CLOSURES)
  expr  : ('newn', e) ('newp', e) ('newh', ('var', g))    a new node / pouch / holder, given its field
          ('kids', n) ('rows', p) ('act', h)               the field
          ('itemk', n)                     item 1 of n's kids
          ('entryf', p, k, e)              (the entry for k in p's rows) but void is e
  stmt  : ('setkids', sid, n, e) ('setrows', sid, p, e) ('setact', sid, h, e)    the field becomes e
          ('insk', sid, n, e)              Insert e into n's kids.
          ('putf', sid, p, k, e)           In p's rows, the entry for k becomes e.
          ('calla', sid, h, x)             Cast the act of h on (x).
          ('useh', sid, h)                 Cast the act of h on (a series of series of number).
  Each is held as a box is, its field in `items`: copied wherever it is stored, and sharing what
  its field points at. A node inside a node's kids is held by value in that series' buffer, so a
  tree is series inside series, each with its own arena. A holder is only ever given a function
  held in a variable, since a function with no name is written only as a block; one is never a
  parameter nor handed back.

  With MAPSHAPES (search.py's `mapshapes`, with `maps`), maps of other shapes:
  type  : 'MT'                             map from text to series of number   (with TEXT)
          'MM'                             map from number to map from number to series of number
          'MB'                             map from number to box               (with BOXES)
  expr  : ('newk', n)                      "k{n}", a text key made where it is written (n is 1 or 2)
          ('entryt', m, key, e)            (the entry for key in m) but void is e, m an MT
          ('val', r) ('keyof', r)          the value of r, the key of r   (r a loop's row)
  stmt  : ('putt', sid, m, key, e)         In m, the entry for key becomes e.   (m an MT)
          ('remk', sid, m, key)            Remove key from m.
          ('eachm', sid, r, m, [stmt])     For each r in m, repeat: ... Done.
  A text key is a text the map holds beside its value, so it is stored as a text is: copied to where
  the map lives when it may be deeper (the compiler's KeyEscapeToDepth), never refused. Removing a key
  closes up both buffers and allocates nothing. A loop's row is a pair read out of the map, its value
  shared, and the program stops if the loop's map is changed under it.

  With FNSHAPES (search.py's `fnshapes`, with `closures`), function values of other shapes:
  type  : 'G'                              series of number function given (the series of series of number)
  expr  : ('lam', lid, caps, [stmt], 'S')  a function with no name that gives a series of number back:
                                           its body ends with `Return e.`
          ('castg', g, x)                  cast g on (x)          (g a G)
  stmt  : ('useg', sid, g)                 State cast g on (a series of series of number).
  A function with no name may capture a function value (an F or a G) and cast it, and may have
  another written inside it, which it casts or drops. Its env is in the arena on top where it is
  written, which inside another is the arena on top where that one is cast. A value given back is
  copied out, as a Return from a call is: a Return out of a rabbit of the body merges it down.

  With EXCEPTIONS (search.py's `exceptions`), exceptions:
  stmt  : ('raise', sid)                   Cast raising on ().   (divides by zero when `chance` is true)
          ('tryx', sid, [stmt], [stmt], sup)   Try to: ... Done. In case of exception: ... Done.
                                           sup: the handler ends with `Suppress the exception.`
  expr  : ('msg',)                         the message of the exception   (a text, in a handler)
  A raise may be anywhere, in a function too, and goes out through calls and rabbits to the
  innermost `Try` with an exception handler; every rabbit it leaves is FREED, as `Done.` frees it
  (the runtime's `longjmp` pops every arena deeper than the `Try`). The message is copied into the
  arena that was on top at that `Try` (`cufet_raise`, `cufet_exc_arena`), so it is a text made
  there. A handler that does not suppress raises the exception again at its end. A raise inside
  a task is raised where the task is: the model raises it at the task's statement, which is its
  await; with a channel the runtime raises it at the rabbit's `Done.` instead, after the rest of
  the rabbit has run, which is another of the runs the model already makes. An exception that
  reaches the top ends the program, which is safe.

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

SERIES = ('S', 'SS', 'SB', 'SF', 'SX', 'ST')
FUNCS = ('F', 'G')
ELEM = {'S': 'N', 'SS': 'S', 'SB': 'B', 'SF': 'F', 'MS': 'S', 'SX': 'X', 'ST': 'T', 'MT': 'S', 'MM': 'MS', 'MB': 'B'}
MAPS_ = ('MS', 'MT', 'MM', 'MB')
# What carries a pointer into an arena: a series, an object whose field leads to one, and a
# function value, whose env is in one.
REGIONED = SERIES + ('B', 'C', 'F', 'MS', 'X', 'T', 'P', 'H', 'MT', 'MM', 'MB', 'G')


def fallible(f):
    """A function that may fail: named h<n>."""
    return f.startswith('h')


# ───────────────────────────── the machine ─────────────────────────────

# How a series finds the arena to grow in.
#   None        today's runtime: wherever the allocator points (the top arena, or an override)
#   'forward'   the header remembers its ARENA, and an arena merged down by a Return forwards to
#               the one it was merged into
#   'depth'     the header remembers only its DEPTH, a number, which a merge leaves stale
HOME = None

# A box with a second series field, `spare`: one region then speaks for two series.
SPARE = False
SHAPES = False    # a node, a pouch and a holder: objects holding themselves, a map and a function
MAPSHAPES = False # maps with text keys, maps of maps, maps of boxes, a loop over a map, removing a key
FNSHAPES = False  # a function value that gives a series back; one inside another; casting a captured one
EXCEPTIONS = False  # a raise anywhere, a Try with an exception handler, the message of the exception
RECORDS = False   # print a box as a record, a crate as a record holding one: the same values, by
                  # GRAMMAR's copy rule; a record has no methods, so none are written


class Unsafe(Exception):
    """A freed object was reached."""


class Halt(Exception):
    """The program stopped itself (an index out of range). Safe."""


class Ret(Exception):
    def __init__(self, value):
        self.value = value


class Failed(Exception):
    """A call that failed, on its way to the `Try` around it. Every rabbit it leaves is freed."""


class Raised(Exception):
    """An exception, on its way to the innermost `Try` with an exception handler. Every rabbit it
    leaves is freed."""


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
    __slots__ = ('hdr', 'buf', 'elems', 'T', 'depth', 'keys', 'text')

    def __init__(self, T, arena, depth=0):
        self.T = T
        self.depth = depth          # the stack index it was made at; only 'depth' mode reads it
        self.hdr = arena
        self.buf = arena            # a map's two buffers always grow together: one stands for both
        self.elems = []
        self.keys = []              # a map's keys, beside its values in `elems`
        self.text = None            # a text's content, which a text key is compared by


class Pair:
    """A loop's row over a map: the key and the value, read out of it."""
    __slots__ = ('key', 'value')

    def __init__(self, key, value):
        self.key = key
        self.value = value


def key_of(k):
    """What a key is compared by: a number as itself, a text by its content."""
    return ('t', k.text) if isinstance(k, Obj) else k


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


class Clo:
    """A function value: its code, and an env in `arena` (None when it captured nothing)."""
    __slots__ = ('lam', 'env', 'arena')

    def __init__(self, lam, env, arena):
        self.lam = lam
        self.env = env
        self.arena = arena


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
        self.msgs = []              # the message of each exception handler running, innermost last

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
        if isinstance(v, Clo):
            if v.arena is not None and find(v.arena).freed:
                raise Unsafe()
            for c in v.env.values():
                self.deep(c, seen)
            return
        if isinstance(v, Pair):
            self.deep(v.key, seen)
            self.deep(v.value, seen)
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
        for k in v.keys:
            if isinstance(k, Obj):
                self.chk(k)

    def copy_into(self, v, arena, path=None):
        # A node put into its own kids makes a cycle, and a deep copy of one never ends: the real
        # program overflows its stack and stops (2026-12-11), which is not reaching freed memory.
        if isinstance(v, Box):
            return Box(self.copy_into(v.items, arena, path), self.copy_into(v.spare, arena, path))
        if isinstance(v, Crate):
            return Crate(self.copy_into(v.inner, arena, path))
        if isinstance(v, Pair):              # a loop's row, read out of a map: its key and value
            return Pair(self.copy_into(v.key, arena, path), self.copy_into(v.value, arena, path))
        if isinstance(v, Clo):               # a function value, with its own copy of what it captured
            if v.env and v.arena is not None and find(v.arena).freed:
                raise Unsafe()
            return Clo(v.lam, {c: self.copy_into(w, arena, path) for c, w in v.env.items()}, arena if v.env else None)
        if not isinstance(v, Obj):
            return v
        self.chk(v)
        path = path if path is not None else set()
        if id(v) in path:
            raise Halt()
        path = path | {id(v)}
        c = Obj(v.T, arena, self.stack.index(arena) if arena in self.stack else 0)
        c.elems = [self.copy_into(e, arena, path) for e in v.elems]
        c.keys = [self.copy_into(k, arena, path) for k in v.keys]
        c.text = v.text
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
            o = Obj(e[1], a, self.stack.index(a))
            if e[1] == 'X':
                o.text = 't1'
            return o
        if k == 'msg':
            return self.msgs[-1]
        if k == 'newk':
            a = self.arena()
            o = Obj('X', a, self.stack.index(a))
            o.text = 'k%d' % e[1]
            return o
        if k == 'entryt':
            o = self.chk(self.lookup(e[1]))
            want = key_of(self.chk(self.eval(e[2])))
            for i, kk in enumerate(o.keys):
                if key_of(self.chk(kk)) == want:
                    return o.elems[i]
            return self.eval(e[3])
        if k == 'val':
            return self.lookup(e[1]).value
        if k == 'keyof':
            return self.lookup(e[1]).key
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
        if k == 'entry':
            o = self.chk(self.lookup(e[1]))
            if e[2] in o.keys:
                return o.elems[o.keys.index(e[2])]
            return self.eval(e[3])
        if k in ('newn', 'newp', 'newh'):
            return Box(self.eval(e[1]))
        if k in ('kids', 'rows', 'act'):
            return self.lookup(e[1]).items
        if k == 'itemk':
            o = self.chk(self.lookup(e[1]).items)
            if not o.elems:
                raise Halt()
            return o.elems[0]
        if k == 'entryf':
            o = self.chk(self.lookup(e[1]).items)
            if e[2] in o.keys:
                return o.elems[o.keys.index(e[2])]
            return self.eval(e[3])
        if k == 'off':
            return self.eval(e[1])               # a failure goes on up, out of this function
        if k == 'orelse':
            try:
                return self.eval(e[1])
            except Failed:
                return self.eval(e[2])
        if k == 'lam':
            env = {c: copied(self.lookup(c)) for c in e[2]}
            return Clo(e, env, self.arena() if e[2] else None)
        if k == 'castg':
            return self.cast(self.lookup(e[1]), self.lookup(e[2]))
        raise ValueError(k)

    def cast(self, clo, arg):
        """Casts a function value: its env is read, each capture copied into a local, and the
        body run as a call is, pushing no arena."""
        if len(self.frames) > 40:
            raise Halt()
        self.deep(clo)
        params = {c: copied(v) for c, v in clo.env.items()}
        params['q'] = copied(arg)
        self.frames.append(Frame(len(self.stack) - 1, params))
        try:
            self.block(clo.lam[3], scoped=False)
            return None
        except Ret as r:
            return r.value                   # given back: merged down, as a call's Return is
        finally:
            self.frames.pop()

    def fresh(self):
        a = self.arena()
        return Obj('SS', a, self.stack.index(a))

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

    def store_value(self, sid, v, target=None):
        a = self.ann.get(sid)
        if a and a.get('copy') == 'home':
            # Into the arena the target series names, wherever it is now (`cchan_N_homecopy`).
            v = self.copy_into(v, find(self.chk(target).hdr))
        elif a and a.get('copy') is not None:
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
            v = self.store_value(sid, v, o)
            self.grow(sid, o)
            o.elems.append(v)
        elif k == 'put':
            v = copied(self.eval(s[4]))
            o = self.chk(self.lookup(s[2]))
            v = self.store_value(sid, v)
            if s[3] in o.keys:                   # a key it has: replaced where it is
                o.elems[o.keys.index(s[3])] = v
            else:                                # a new key: both buffers grow
                self.grow(sid, o)
                o.keys.append(s[3])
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
            o.elems[0] = self.store_value(sid, copied(v), o)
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
            except (LeaveLoop, Failed, Raised):
                # `Stop.`, `Skip.`, a failure or an exception out of a rabbit leaves it as `Done.` does: freed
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
        elif k in ('fail', 'failoff'):
            if self.choose():                    # the run decides whether this call fails
                raise Failed()
        elif k == 'try':
            depth = len(fr.scopes)
            try:
                self.block(s[2])
            except Failed:
                del fr.scopes[depth:]
                self.block(s[3])
        elif k == 'raise':
            if self.choose():                    # the run decides whether this one divides by zero
                raise Raised()
        elif k == 'tryx':
            depth = len(fr.scopes)
            at = len(self.stack) - 1             # the arena on top at the Try
            try:
                self.block(s[2])
            except Raised:
                del fr.scopes[depth:]
                msg = Obj('X', self.stack[at], at)   # copied into the Try's arena (cufet_raise)
                msg.text = 'e1'
                self.msgs.append(msg)
                try:
                    self.block(s[3])
                finally:
                    self.msgs.pop()
                if not s[4]:
                    raise Raised()               # not suppressed: raised again
        elif k == 'ret':
            raise Ret(copied(self.eval(s[2])))
        elif k == 'use':
            self.deep(self.lookup(s[2]))
        elif k == 'calls':
            self.call(s[2], [self.lookup(a) for a in s[3]])
        elif k == 'callf':
            self.cast(self.lookup(s[2]), self.lookup(s[3]))
        elif k in ('setkids', 'setrows', 'setact'):
            v = self.eval(s[3])
            self.lookup(s[2]).items = self.store_value(sid, v)
        elif k == 'insk':
            v = copied(self.eval(s[3]))
            o = self.chk(self.lookup(s[2]).items)
            v = self.store_value(sid, v, o)
            self.grow(sid, o)
            o.elems.append(v)
        elif k == 'putf':
            v = copied(self.eval(s[4]))
            o = self.chk(self.lookup(s[2]).items)
            v = self.store_value(sid, v)
            if s[3] in o.keys:
                o.elems[o.keys.index(s[3])] = v
            else:
                self.grow(sid, o)
                o.keys.append(s[3])
                o.elems.append(v)
        elif k == 'calla':
            self.cast(self.lookup(s[2]).items, self.lookup(s[3]))
        elif k == 'putt':
            key = self.chk(self.eval(s[3]))
            v = copied(self.eval(s[4]))
            o = self.chk(self.lookup(s[2]))
            v = self.store_value(sid, v)
            a = self.ann.get(sid) or {}
            if a.get('kcopy') == 'home':
                key = self.copy_into(key, find(o.hdr))
            elif a.get('kcopy') is not None:
                key = self.copy_into(key, self.stack[self.frames[-1].base + a['kcopy']])
            want = key_of(key)
            for i, kk in enumerate(o.keys):
                if key_of(self.chk(kk)) == want:
                    o.elems[i] = v
                    break
            else:
                self.grow(sid, o)
                o.keys.append(key)
                o.elems.append(v)
        elif k == 'remk':
            o = self.chk(self.lookup(s[2]))
            want = key_of(self.chk(self.eval(s[3])) if isinstance(s[3], tuple) else s[3])
            for i, kk in enumerate(o.keys):
                if key_of(self.chk(kk)) == want:
                    del o.keys[i]
                    del o.elems[i]
                    break
        elif k == 'eachm':
            o = self.chk(self.lookup(s[3]))
            n = len(o.keys)
            for i in range(n):
                if len(o.keys) != n:
                    raise Halt()             # the map changed under its loop: the program stops
                fr.scopes.append({s[2]: Pair(o.keys[i], copied(o.elems[i]))})
                try:
                    self.block(s[4], scoped=False)
                except LeaveLoop as leave:
                    if leave.stop:
                        break
                finally:
                    fr.scopes.pop()
                if len(o.keys) != n:
                    raise Halt()
        elif k == 'useh':
            self.cast(self.lookup(s[2]).items, self.fresh())
        elif k == 'task':
            # Everything it can see, deep-copied into an arena of its own (a function value shared).
            mine = Arena()
            seen = {}
            for sc in fr.scopes:
                seen.update(sc)
            self.stack.append(mine)
            given = {x: self.copy_into(v, mine) for x, v in seen.items()}
            self.frames.append(Frame(len(self.stack) - 1, given))
            try:
                self.block(s[3], scoped=False)
                out = self.eval(s[4])
                heap = Arena()                   # the envelope: out of every arena
                sent = self.copy_into(out, heap)
            finally:
                self.frames.pop()
                self.stack.pop().freed = True    # the task ends; its arena goes
            # Received: copied into the arena on top here.
            fr.scopes[-1][s[6]] = self.copy_into(sent, self.arena())
            heap.freed = True
        elif k == 'usef':
            self.cast(self.lookup(s[2]), self.fresh())
        elif k == 'useg':
            self.deep(self.cast(self.lookup(s[2]), self.fresh()))
        elif k == 'usefs':
            o = self.chk(self.lookup(s[2]))
            for g in list(o.elems):
                self.cast(g, self.fresh())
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
        except (Halt, Raised):                   # an exception at the top ends the program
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
            elif s[0] in ('try', 'tryx'):
                t += 1 + n(s[2]) + n(s[3])
            elif s[0] in ('each', 'eachm'):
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
    if k == 'lam':
        return 'F'
    if k in ('off', 'orelse'):
        return expr_type(e[1], types, funcs)
    if k == 'entry':
        return ELEM[types[e[1]]]
    if k in ('newk', 'msg'):
        return 'X'
    if k == 'entryt':
        return 'S'
    if k in ('newn', 'itemk'):
        return 'T'
    if k == 'newp':
        return 'P'
    if k == 'newh':
        return 'H'
    if k == 'kids':
        return 'ST'
    if k == 'rows':
        return 'MS'
    if k == 'act':
        return 'F'
    if k == 'entryf':
        return 'S'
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
#
# A FUNCTION VALUE carries ('L', lams, base, unknown, pars):
#     lams     the functions with no name it may be, written in this frame, each with what its body
#              stores into (0 its argument, i its i-th capture) and the region each capture had;
#              with FNSHAPES also what it gives back (as a call's summary) and which captured
#              function values it casts
#     base     where its env is: joined with what it captured, or None when it captured nothing
#     unknown  it may also be a function this frame knows nothing of (a parameter, an item, a result)
#     pars     which of this function's function parameters it may be
# A cast judges each store the function may make, as a call judges a store into a parameter: the
# target must be exactly here. A function that stores into what it captured is never let go of where
# nothing follows it (a series, a Return), and is handed to a function only if that function casts
# it at its own top (FDEEP holds the parameters a function casts deeper, keeps, or hands on so).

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
    'skip-not-joined':      'what a name holds at a `Skip` is not joined into the regions the next turn starts from',
    'row-exact':            "a For each name is taken to live exactly where its series does",
    'recursion-one-pass':   'a function that calls itself is checked once, against an empty summary of itself',
    'fail-not-joined':      'a failure handler is checked from the regions before the Try, not those where it may fail',
    'call-not-a-fail-point': 'a call that may fail, inside a Try, is not a place the Try may fail from',
    'fallback-not-joined':  "`but on failure` is taken to give the call's value, not the default too",
    'entry-keeps-exact':    "a map's entry is taken to live exactly where the map does",
    'awaited-at-zero':      'what a task gives back is taken to live outside every rabbit, not where it is received',
    'task-casts-storer':    'a task may cast a function it captured that stores into what that function captured',
    'text-no-copy':         'a text stored where it may outlive its region is not copied',
    'text-home-at-base':    "a text stored into a series not known exactly is copied to the frame's base, not the series' own arena",
    'text-set-no-copy':     'a text given to a name further out is not copied to it',
    'entry-default-not-joined': "`but void is` on an entry is taken to give the entry, not the default too",
    'task-hands-storer':    'a task may hand on a function it captured that may store into what that function captured (B33)',
    'task-keeps-parameter': 'a task may keep a function handed in, which may store into what it captured (B33)',
    'lambda-no-env':        'a function value is taken to live where what it captured lives, its env forgotten',
    'capture-store-unchecked': 'a cast does not judge what the function stores into what it captured',
    'lambda-arg-unchecked': 'a cast of a known function does not judge what it stores into its argument',
    'unknown-arg-unchecked': 'a cast of a function not known does not judge its argument',
    'result-function-known': 'a function handed back by a call that gives back its argument is taken to be the argument (B27)',
    'storer-kept':          'a function that stores into what it captured may be kept in a series or returned',
    'handover-deep-unchecked': 'such a function may be handed to one that casts it deeper or keeps it',
    'handover-captures-unchecked': 'a function handed over is not judged as though cast where it is handed',
    'kid-keeps-exact': 'a node read out of a node\'s kids keeps the region of the kids, as if exact (B38)',
    'shape-field-no-bound': 'a node\'s, pouch\'s or holder\'s field given what may be deeper than the object (B14)',
    'key-no-copy': 'a text key is stored into a map without being copied to where the map lives (B41)',
    'map-row-exact': 'a loop\'s row over a map keeps the map\'s region, as if exact (B40)',
    'captured-cast-unjudged': 'a cast does not judge what a function it captured stores into what that one captured (B42)',
    'captured-deep-unchecked': 'a function with no name may cast a captured function that stores into its captures below its own top (B42)',
    'casts-not-storers': 'a function that casts a captured one storing into its captures may be kept or handed back (B42)',
    'fv-result-at-zero': 'a function value\'s fresh result is taken to live outside every rabbit (B43)',
    'raise-not-joined':     'an exception handler is checked from the regions before the Try, not those where it may raise (B44)',
    'raise-only-where-written': 'only a raise written in the Try\'s body is a place it may raise from, not a call or a handler raising again (B44)',
    'suppress-not-joined':  'after a Try whose handler suppresses, a name has the region at the body\'s end only (B44)',
    'message-at-zero':      'the message of the exception is taken to live outside every rabbit (B45)',
}


def ub(r):
    if r[0] == 'L':
        return ub(r[2]) if r[2] is not None else 0
    return r[1] if r[0] in ('E', 'M') else 0


def unknown_fn(base, pars=frozenset()):
    """A function value this frame knows nothing of but where it lives."""
    return ('L', frozenset(), base, True, frozenset(pars))


def stores_captured(lam):
    """Whether a function with no name stores into what it captured: itself, or through a captured
    function value it casts that does (B42)."""
    if any(i >= 1 for i in lam[1]):
        return True
    if len(lam) < 5 or MUTANT == 'casts-not-storers':
        return False
    return any(lam[2][i - 1][1] is not None and lam[2][i - 1][1][0] == 'L' and storers(lam[2][i - 1][1])
               for i in lam[4])


def storers(r):
    """The functions with no name `r` may be that store into what they captured."""
    return [lam for lam in r[1] if stores_captured(lam)]


def shares(lam):
    """Whether a function with no name may give back something it captured, or casts one it captured that
    may: what it hands back, or changes, can then be another thread's (B33)."""
    if len(lam) <= 3:
        return False
    ret, caps = lam[3], lam[2]
    if ret == 'M0':
        return bool(caps)                    # joined over its Returns: one of them may be a capture
    if ret not in (None, 'F') and any(i >= 1 for i in ([ret[1]] if ret[0] == 'A' else ret[1])):
        return True
    return any(caps[i - 1][1] is not None and caps[i - 1][1][0] == 'L' and any(shares(g) for g in caps[i - 1][1][1])
               for i in lam[4])


def reaches(lam, ids):
    """Whether a function with no name is one of `ids`, or captured one that is, however far in."""
    return lam[0] in ids or any(c[1] is not None and c[1][0] == 'L' and any(reaches(g, ids) for g in c[1][1])
                                for c in lam[2])


def digest(r):
    """All that is ever asked of a region. Two function values may differ only in how often one is
    wrapped in another, `f` becoming a function that captured `f`, turn after turn of a loop: compared
    whole, that never settles."""
    if r is None or r[0] != 'L':
        return r
    ids, argument, stored, gives = set(), False, set(), set()

    def walk(lam, stores):
        ids.add(lam[0])
        casts = lam[4] if len(lam) > 4 else ()
        for i in lam[1]:
            if i >= 1 and stores:
                stored.add(digest(lam[2][i - 1][1]))
        for i, (_, g) in enumerate(lam[2]):
            if g is not None and g[0] == 'L':
                for inner in g[1]:
                    walk(inner, stores and i + 1 in casts)

    for lam in r[1]:
        argument = argument or 0 in lam[1]
        walk(lam, True)
        ret = lam[3] if len(lam) > 3 else None
        if ret in (None, 'F', 'M0'):
            gives.add(ret)
        else:
            for i in ([ret[1]] if ret[0] == 'A' else ret[1]):
                gives.add((ret[0], 'q' if i == 0 else digest(lam[2][i - 1][1])))
    return ('L', frozenset(ids), argument, frozenset(stored), frozenset(gives), any(shares(lam) for lam in r[1]),
            r[2], r[3], r[4])


def join(r1, r2):
    if r1 is None or r2 is None:
        return r1 if r2 is None else r2
    if r1 == r2:
        return r1
    if r1[0] == 'L' or r2[0] == 'L':
        assert r1[0] == r2[0] == 'L', (r1, r2)
        return ('L', r1[1] | r2[1], join(r1[2], r2[2]), r1[3] or r2[3], r1[4] | r2[4])
    if r1[0] in 'AB' and r2[0] in 'AB':
        p = lambda r: frozenset([r[1]]) if r[0] == 'A' else r[1]
        return ('B', p(r1) | p(r2))
    return ('M', max(ub(r1), ub(r2)))


def into_task(r):
    """A region as a task sees it (B32): its own copy, at its top, exactly there where it was known
    exactly, and no deeper where it was known no deeper; a function value's captures each so."""
    if r is None:
        return None
    if r[0] == 'L':
        return ('L', frozenset((lam[0], lam[1], tuple((c, into_task(cr)) for c, cr in lam[2])) + tuple(lam[3:])
                               for lam in r[1]), r[2], r[3], r[4])
    return ('M', 0) if r[0] in ('M', 'B') else ('E', 0)


def weaken(r):
    if r[0] == 'L':
        return ('L', r[1], weaken(r[2]) if r[2] is not None else None, r[3], r[4])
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
            summaries[f[0]] = (None, frozenset(), False, frozenset())
            for _ in range(30):
                region = {p: ('A', i) for i, (p, t) in enumerate(f[1]) if t in carried}
                for i, (p, t) in enumerate(f[1]):
                    if t == 'F':                 # a function handed in: nothing known but where it is
                        region[p] = unknown_fn(('A', i), {i})
                env = BEnv({p: 0 for p, _ in f[1]}, region, {p: t for p, t in f[1]}, 0)
                st = {'ret': None, 'mut': set(), 'setone': False, 'method': f[0].startswith('m'), 'loops': [], 'tries': [],
                      'fdeep': set()}
                _B_body(f[3], env, funcs, summaries, ann, st)
                found = (st['ret'], frozenset(st['mut']), st['setone'], frozenset(st['fdeep']))
                if MUTANT == 'recursion-one-pass':
                    summaries[f[0]] = found
                    break
                was = summaries[f[0]]
                grown = (join_ret(was[0], found[0]), was[1] | found[1], was[2] or found[2], was[3] | found[3])
                if grown == was:
                    break
                summaries[f[0]] = grown
            else:
                raise Reject()
        _B_body(prog[1], BEnv({}, {}, {}, 0), funcs, summaries, ann,
                {'ret': None, 'mut': set(), 'setone': False, 'method': False, 'loops': [], 'tries': [],
                 'fdeep': set()})
    except Reject:
        return False, {}
    return True, ann


def _B_body(body, env, funcs, summaries, ann, st):
    """Checks a block in place: `env` is updated to the state after it. Names it defines are dropped."""
    before = set(env.slot)

    def exactly_here(target):
        """A store the function being cast may make into `target`: the target must be exactly here
        (or this function's own parameter, here at its top, and the duty passes up)."""
        if target is not None and target == ('E', env.d):
            return
        if target is not None and target[0] == 'A' and env.d == 0:
            st['mut'].add(target[1])
            return
        raise Reject()

    def judge_caps(lam):
        """Each store a function with no name may make into what it captured, judged here: itself,
        and through each captured function it casts (B42)."""
        for i in lam[1]:
            if i >= 1 and MUTANT != 'capture-store-unchecked':
                exactly_here(lam[2][i - 1][1])
        if len(lam) > 4 and MUTANT != 'captured-cast-unjudged':
            for i in lam[4]:
                g = lam[2][i - 1][1]
                if g is not None and g[0] == 'L':
                    for lam2 in storers(g):
                        judge_caps(lam2)

    def cast(r, arg):
        """Cast the function value `r` on something whose region is `arg`."""
        if st.get('in_lambda') and not FNSHAPES:
            raise Reject()                   # a function with no name casting one: not in the core
        st.setdefault('fcast', set()).update(r[4])
        if st.get('in_task') and r[0] == 'L' and r[2] is not None and MUTANT != 'task-casts-storer':
            # A function the task captured: one that stores into what it captured, or may be a
            # parameter handed in, would change the task's copy, and the change would be lost. One the
            # task wrote itself is its own.
            if any(reaches(lam, st['in_task']) for lam in storers(r)) or r[4]:
                raise Reject()
        for lam in r[1]:
            if 0 in lam[1] and MUTANT != 'lambda-arg-unchecked':
                exactly_here(arg)
            judge_caps(lam)
        if r[3] and MUTANT != 'unknown-arg-unchecked':
            exactly_here(arg)                # it may store into its argument; nothing says it does not
        if r[4] and env.d > 0:
            st['fdeep'].update(r[4])         # a function handed in, cast below this body's top

    def let_go(r):
        """A function value kept where nothing follows it: in a series, or handed back."""
        if storers(r) and MUTANT != 'storer-kept':
            raise Reject()
        if st.get('in_task') and r[4] and MUTANT != 'task-keeps-parameter':
            raise Reject()                   # B33: one it captured that may store is not kept either
        st['fdeep'].update(r[4])

    def call(f, args):
        ret, mut, setone, fdeep = summaries[f]
        for j, (_, T) in enumerate(funcs[f][1]):
            if T != 'F':
                continue
            r = env.region[args[j]]
            if st.get('in_task') and (any(reaches(lam, st['in_task']) for lam in storers(r)) or r[4]) and MUTANT != 'task-hands-storer':
                raise Reject()               # B33: nor handed to a function, which may cast it
            if j in fdeep:
                if storers(r) and MUTANT != 'handover-deep-unchecked':
                    raise Reject()
                st['fdeep'].update(r[4])
            if env.d > 0:
                st['fdeep'].update(r[4])
            st.setdefault('fcast', set()).update(r[4])
            if MUTANT != 'handover-captures-unchecked':
                for lam in storers(r):
                    judge_caps(lam)
        out = _call_result(f, args, ret, mut, setone)
        if funcs[f][2] == 'F' and (out is None or out[0] != 'L'):
            out = unknown_fn(out if out is not None else ('M', env.d))
        elif funcs[f][2] == 'F' and MUTANT != 'result-function-known':
            # B27: not known here, even where `f` gives back its parameter: that region says where the
            # function is, and one that captures nothing joins into it without a trace.
            out = unknown_fn(out[2])
        return out

    def _call_result(f, args, ret, mut, setone):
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
            r = env.region[args[i]]
            if r is not None and r[0] == 'L':  # a function value leads where its env does, as `Return` takes it
                r = r[2] if r[2] is not None else ('M', 0)
            out = join(out, weaken(r))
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
        if k == 'msg':
            # B45. The message is a text made in the arena on top at the Try: exactly its level.
            if not st.get('msgd'):
                raise Reject()
            return ('E', 0 if MUTANT == 'message-at-zero' else st['msgd'][-1])
        if k == 'item' and env.types[e[1]] == 'SF':
            return unknown_fn(weaken(env.region[e[1]]))
        if k == 'lam':
            return lam_region(e)
        if k == 'castg':
            r, arg = env.region[e[1]], env.region[e[2]]
            cast(r, arg)
            return cast_result(r, arg)
        if k == 'item':
            if env.types[e[1]] not in ('SS', 'SB', 'SX', 'ST'):
                return None
            r = env.region[e[1]]
            if MUTANT == 'item-keeps-exact' and r[0] == 'E':
                return r
            if MUTANT == 'below-as-same' and r[0] == 'A':
                return r
            return weaken(r)
        if k == 'call':
            out = call(e[1], e[2])
            if fallible(e[1]):
                may_fail()                   # bare, so inside a Try: its failure lands there
            return out
        if k == 'newk':
            return ('E', env.d)
        if k == 'entryt':
            region(e[2])
            r = env.region[e[1]]
            if MUTANT != 'entry-keeps-exact':
                r = weaken(r)
            return join(r, region(e[3]))
        if k in ('val', 'keyof'):
            return env.region.get(e[1])       # B40: a row is an element of its map (B2), weakened at the loop
        if k == 'entry':
            # An entry is an element (B2); it is that or the default.
            r = env.region[e[1]]
            if MUTANT != 'entry-keeps-exact':
                r = weaken(r)
            if MUTANT == 'entry-default-not-joined':
                region(e[3])
                return r
            return join(r, region(e[3]))
        if k == 'off':
            return call(e[1][1], e[1][2])    # its failure leaves this function: nothing here sees it
        if k == 'orelse':
            out = call(e[1][1], e[1][2])
            if MUTANT == 'fallback-not-joined':
                region(e[2])
                return out
            return join(out, region(e[2]))
        if k in ('newbox', 'newcrate'):
            r = region(e[1])                 # it leads to the very series its field was given
            if len(e) > 2:                   # and to its second: one region speaks for both
                r = join(r, region(e[2]))
            return r
        if k in ('field', 'inner'):
            return env.region.get(e[1])      # exactly what the object carries
        if k in ('newn', 'newp', 'newh'):
            return region(e[1])              # B37: an object leads to what its field was given
        if k in ('kids', 'rows', 'act'):
            return env.region.get(e[1])
        if k == 'itemk':
            # B38: a node in a node's kids is an element of that series (B2).
            r = env.region.get(e[1])
            if r is None:
                return None
            return r if MUTANT == 'kid-keeps-exact' else weaken(r)
        if k == 'entryf':
            r = env.region[e[1]]
            if MUTANT != 'entry-keeps-exact':
                r = weaken(r)
            return join(r, region(e[3]))
        raise ValueError(k)

    def cast_result(r, arg):
        """B43: what a function value gives back, from each function it may be as a call's result
        (B9), its parameters being the argument and the captures as they were when it was made.
        One not known gives back at most what it can reach: here, its argument, or its env."""
        out = None
        for lam in r[1]:
            ret = lam[3] if len(lam) > 3 else None
            caps = [arg] + [c[1] for c in lam[2]]
            if ret == 'F':
                o = ('E', 0 if MUTANT == 'fv-result-at-zero' else env.d)
            elif ret in ('M0', None):
                o = ('M', env.d)
            elif ret[0] == 'A':
                o = caps[ret[1]]
            else:
                o = None
                for i in ret[1]:
                    o = join(o, weaken(caps[i]))
            out = join(out, o)
        if r[3]:
            out = join(out, ('M', max(env.d, ub(arg) if arg else 0, ub(r[2]) if r[2] is not None else 0)))
        return out

    def may_fail():
        """A point the innermost Try may fail from: the regions as they are now, after the call's
        own effects and before its value is put anywhere."""
        if st['tries'] and MUTANT != 'call-not-a-fail-point':
            st['tries'][-1].append(dict(env.region))

    def lam_region(e):
        """A function with no name: its body is checked as a function given its argument and its
        captures, which says what it stores into; its env is here, and leads to what it captured."""
        lid, caps, lbody = e[1], e[2], e[3]
        if st.get('in_lambda') and not FNSHAPES:
            raise Reject()                   # one inside another: not in the core
        params = [('q', 'SS')] + [(c, env.types[c]) for c in caps]
        inner = BEnv({p: 0 for p, _ in params},
                     {p: ('A', i) for i, (p, t) in enumerate(params) if t in REGIONED},
                     {p: t for p, t in params}, 0)
        for i, (p, t) in enumerate(params):
            if t in FUNCS:                   # a captured function value: nothing known but where it is
                inner.region[p] = unknown_fn(('A', i), {i})
        st2 = {'ret': None, 'mut': set(), 'setone': False, 'method': False, 'loops': [], 'tries': [],
               'fdeep': set(), 'in_lambda': True, 'fcast': set()}
        _B_body(lbody, inner, funcs, summaries, ann, st2)
        capregs = tuple((c, env.region.get(c)) for c in caps)
        # B42: a captured function it casts below its top, keeps or hands on so, may not store into
        # what it captured; which of its parameters it may be, this one may cast.
        pars = set()
        for i in st2['fdeep'] | st2['fcast']:
            g = capregs[i - 1][1] if i >= 1 else None
            if g is None or g[0] != 'L':
                continue
            if i in st2['fdeep']:
                if storers(g) and MUTANT != 'captured-deep-unchecked':
                    raise Reject()
                st['fdeep'].update(g[4])
            pars |= g[4]
        casts = frozenset(i for i in st2['fcast'] | st2['fdeep'] if i >= 1)
        base = None
        if caps:
            base = None if MUTANT == 'lambda-no-env' else ('E', env.d)
            for _, r in capregs:
                if r is not None and r[0] == 'L':
                    r = r[2]                 # a captured function value leads where its env does
                base = join(base, r)
            if base is None:                 # (under the mutant, captures that carry nothing)
                base = ('M', 0)
        if FNSHAPES:
            return ('L', frozenset([(lid, frozenset(st2['mut']), capregs, st2['ret'], casts)]), base, False,
                    frozenset(pars))
        return ('L', frozenset([(lid, frozenset(st2['mut']), capregs)]), base, False, frozenset())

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

    def store_into(sid, target, e, text=False):
        r = region(e)
        if text:
            # B35. A text is never stored into, so it is never refused: one that may be deeper than
            # the target is copied to it. Exactly where the target is, when that is known; else into
            # the arena the target names, found when the program runs.
            if r is None or MUTANT == 'text-no-copy':
                ann[sid] = {'ov': None, 'copy': None}
            elif target[0] == 'E':
                ann[sid] = {'ov': target[1], 'copy': target[1] if ub(r) > target[1] else None}
            elif MUTANT == 'text-home-at-base':
                ann[sid] = {'ov': 0, 'copy': 0}
            else:
                ann[sid] = {'ov': 0, 'copy': 'home'}
            return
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
            for skipped in ctx['skips'] if MUTANT != 'skip-not-joined' else ():
                after = joined(after, skipped)
            if {x: digest(r) for x, r in after.items()} == {x: digest(r) for x, r in head.items()}:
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
        if st.get('xtries') and (MUTANT != 'raise-only-where-written' or k == 'raise'):
            st['xtries'][-1].append(dict(env.region))   # B44: any statement may raise, before its effects
        if k == 'raise':
            continue
        if k == 'loop':
            loop(s[2])
            continue
        if k == 'each':
            T = ELEM[env.types[s[3]]]
            r = env.region.get(s[3])
            if T in REGIONED and r is not None:
                r = r if MUTANT == 'row-exact' else weaken(r)
                if T == 'F':
                    r = unknown_fn(r)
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
        if k == 'tryx':
            # B44. The handler starts from wherever the body may raise, joined: before any statement
            # of it, at any depth, and after the last. A handler that does not suppress raises again
            # at its end, which is a place the Try around it may raise from, recorded as the handler's
            # own statements are. After the Try, a name has the join of the body's end and, if the
            # handler suppresses, the handler's end.
            pre_try = dict(env.region)
            points = []
            st.setdefault('xtries', []).append(points)
            body_env = env.copy()
            _B_body(s[2], body_env, funcs, summaries, ann, st)
            st['xtries'].pop()
            start = pre_try
            if MUTANT != 'raise-not-joined':
                for p in points:
                    start = joined(start, p)
            handler_env = BEnv(dict(env.slot), dict(start), dict(env.types), env.d)
            st.setdefault('msgd', []).append(env.d)
            _B_body(s[3], handler_env, funcs, summaries, ann, st)
            st['msgd'].pop()
            for x in env.region:
                after = body_env.region.get(x, env.region[x])
                if s[4] and MUTANT != 'suppress-not-joined':
                    after = join(after, handler_env.region.get(x, env.region[x]))
                env.region[x] = after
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
        elif k == 'set' and env.types[s[2]] == 'X':
            # B36. A text given to a name is copied to the name's level when it may be deeper: the
            # name then holds a text exactly there.
            r = region(s[3])
            if r is not None and ub(r) > env.slot[s[2]] and MUTANT != 'text-set-no-copy':
                ann[sid] = {'ov': None, 'copy': env.slot[s[2]]}
                env.region[s[2]] = ('E', env.slot[s[2]])
            elif r is not None:
                env.region[s[2]] = r
                ann.pop(sid, None)           # an earlier pass may have copied it, before it knew enough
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
            if env.types[s[2]] == 'SF':
                let_go(region(s[3]))
            target = env.region.get(s[2])
            if target is not None:           # none only under `object-unregioned`: it is not checked
                store_into(sid, target, s[3], text=env.types[s[2]] == 'SX')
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
            if r is not None and r[0] == 'L':
                let_go(r)
                r = r[2] if r[2] is not None else ('M', 0)   # what it is, forgotten; where, kept
            if r is not None:
                norm = 'F' if r[0] == 'E' else 'M0' if r[0] == 'M' else r
                st['ret'] = join_ret(st['ret'], norm)
        elif k == 'calls':
            call(s[2], s[3])
            if fallible(s[2]) and len(s) < 5:
                may_fail()
        elif k == 'failoff':
            pass                             # it leaves the function, as a Return does, with nothing
        elif k == 'put':
            # A store into the map, as `Insert` or `Item 1 of x becomes` is into a series (B5 to B7).
            store_into(sid, env.region[s[2]], s[4])
        elif k in ('setkids', 'setrows', 'setact'):
            # B14, for the object's one field.
            if MUTANT == 'shape-field-no-bound':
                r = region(s[3])
                if r is not None:
                    env.region[s[2]] = r
            else:
                set_carried(s[2], s[3])
        elif k == 'insk':
            # B39: a store into the series the object's field leads to, judged by the object's region.
            target = env.region.get(s[2])
            if target is not None:
                store_into(sid, target, s[3])
        elif k == 'putf':
            store_into(sid, env.region[s[2]], s[4])
        elif k == 'calla':
            cast(env.region[s[2]], env.region[s[3]])
        elif k == 'putt':
            # B41: the value is stored as B30 stores it; the key, a text, as B35 stores a text — copied
            # to the map's level when it may be deeper, into the map's own arena when that is not known.
            target = env.region[s[2]]
            kr = region(s[3])
            store_into(sid, target, s[4])
            if kr is None or MUTANT == 'key-no-copy':
                kcopy = None
            elif target[0] == 'E':
                kcopy = target[1] if ub(kr) > target[1] else None
            else:
                kcopy = 'home'
            ann.setdefault(sid, {'ov': None, 'copy': None})['kcopy'] = kcopy
        elif k == 'remk':
            if isinstance(s[3], tuple):
                region(s[3])                 # read only; nothing is stored and nothing allocated
        elif k == 'eachm':
            T = env.types[s[3]]
            r = env.region.get(s[3])
            if r is not None and MUTANT != 'map-row-exact':
                r = weaken(r)
            loop(s[4], (s[2], 'R' + ELEM[T] + ('X' if T == 'MT' else 'N'), r))
        elif k == 'useh':
            cast(env.region[s[2]], ('E', env.d))
        elif k == 'task':
            # Its body, as a function's whose every name is its own copy, made at its top: exactly
            # level 0 of its frame. A function value too, with its own copy of what it captured.
            inner = BEnv({x: 0 for x in env.slot},
                         {x: (into_task(r) if r[0] == 'L' else ('E', 0)) for x, r in env.region.items()},
                         dict(env.types), 0)
            st2 = {'ret': None, 'mut': set(), 'setone': False, 'method': False, 'loops': [], 'tries': [],
                   'fdeep': set(), 'in_task': st.get('in_task', frozenset([None])) | frozenset(
                       lam[0] for r in env.region.values() if r[0] == 'L' for lam in r[1])}
            # What it gives back, worked out where the body ends, is only copied out of it.
            _B_body(list(s[3]) + [('def', sid, '_given', s[5], s[4])], inner, funcs, summaries, ann, st2)
            env.slot[s[6]] = env.d
            env.types[s[6]] = s[5]
            env.region[s[6]] = ('E', 0 if MUTANT == 'awaited-at-zero' else env.d)
        elif k == 'callf':
            cast(env.region[s[2]], env.region[s[3]])
        elif k == 'usef':
            cast(env.region[s[2]], ('E', env.d))
        elif k == 'useg':
            cast(env.region[s[2]], ('E', env.d))
        elif k == 'usefs':
            if st.get('in_lambda'):
                raise Reject()
            # each item is a function nothing is known of, cast on a new series made here

    if st.get('xtries') and MUTANT != 'raise-only-where-written':
        st['xtries'][-1].append(dict(env.region))       # B44: and after the last one's
    for x in set(env.slot) - before:
        del env.slot[x]
        env.types.pop(x, None)
        env.region.pop(x, None)


# ───────────────────────────── printing ─────────────────────────────

TYPE_WORDS = {'N': 'number', 'S': 'series of number', 'SS': 'series of series of number', 'B': 'box',
              'SB': 'series of box', 'C': 'crate', 'MS': 'map from number to series of number',
              'F': 'void function given (the series of series of number)',
              'SF': 'series of void function given (the series of series of number)',
              'X': 'text', 'SX': 'series of text', 'T': 'node', 'ST': 'series of node', 'P': 'pouch', 'H': 'holder',
              'MT': 'map from text to series of number', 'MM': 'map from number to map from number to series of number',
              'MB': 'map from number to box',
              'G': 'series of number function given (the series of series of number)'}
LAMBDA = 'a function given (the series of series of number q):'


def type_words(T, name=None):
    """TYPE_WORDS, but a box and a crate as records under RECORDS. With `name`, a parameter: the
    words and the name, as `the record p with (...)` has to be written."""
    if RECORDS and T in ('B', 'C'):
        fields = 'the series of number items' + (', the series of number spare' if SPARE else '')
        if T == 'C':
            fields = 'the record like (%s) inner' % fields
        return 'record %swith (%s)' % (name + ' ' if name else '', fields)
    if RECORDS and T == 'SB':
        fields = 'the series of number items' + (', the series of number spare' if SPARE else '')
        words = 'series of records like (%s)' % fields
    else:
        words = TYPE_WORDS[T]
    return words + (' ' + name if name else '')


def show_lam_lines(pad, head, e, ind):
    """`head` ends in a function with no name, written as a block: its body, then `Done.`"""
    return ['%s%s %s' % (pad, head, LAMBDA)] + (show_body(e[3], ind + 1) or [pad + '    State "".']) + [pad + 'Done.']
BOX = 'Define object box with (the series of number items).'
NODE = 'Define object node with (the series of node kids).'
POUCH = 'Define object pouch with (the map from number to series of number rows).'
HOLDER = 'Define object holder with (the void function act given (the series of series of number)).'
CRATE = 'Define object crate with (the box inner).'
FAILING = 'Bind void or failure to failing:\n    If chance, return a failure "no".\nDone.'
RAISING = 'Bind void to raising:\n    Define zero as 0.\n    If chance, State 1 / zero.\nDone.'


def show_expr(e):
    k = e[0]
    if k == 'msg':
        return 'the message of the exception'
    if k == 'num':
        return '5'
    if k == 'var':
        return e[1]
    if k == 'new':
        return '"t{1}"' if e[1] == 'X' else 'a ' + type_words(e[1])
    if k == 'item':
        return 'item 1 of ' + e[1]
    if k == 'newbox' and RECORDS:
        spare = ', the spare (%s)' % show_expr(e[2]) if len(e) > 2 else ''
        return 'a record with (the items (%s)%s)' % (show_expr(e[1]), spare)
    if k == 'field' and RECORDS:
        return '(the %s of %s)' % (e[2] if len(e) > 2 else 'items', e[1])
    if k == 'newcrate' and RECORDS:
        return 'a record with (the inner (%s))' % show_expr(e[1])
    if k == 'inner' and RECORDS:
        return '(the inner of %s)' % e[1]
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
    if k == 'entry':
        return '((the entry for %d in %s) but void is %s)' % (e[2], e[1], show_expr(e[3]))
    if k == 'newk':
        return '"k{%d}"' % e[1]
    if k == 'entryt':
        return '((the entry for %s in %s) but void is %s)' % (show_expr(e[2]), e[1], show_expr(e[3]))
    if k == 'val':
        return '(the value of %s)' % e[1]
    if k == 'keyof':
        return '(the key of %s)' % e[1]
    if k == 'newn':
        return 'a new node { the kids (%s) }' % show_expr(e[1])
    if k == 'newp':
        return 'a new pouch { the rows (%s) }' % show_expr(e[1])
    if k == 'newh':
        return 'a new holder { the act %s }' % show_expr(e[1])
    if k in ('kids', 'rows', 'act'):
        return "(%s's %s)" % (e[1], k)
    if k == 'itemk':
        return "item 1 of %s's kids" % e[1]
    if k == 'entryf':
        return "((the entry for %d in %s's rows) but void is %s)" % (e[2], e[1], show_expr(e[3]))
    if k == 'off':
        return '(%s or pass the failure off)' % show_expr(e[1])
    if k == 'orelse':
        return '(%s but on failure %s)' % (show_expr(e[1]), show_expr(e[2]))
    if k == 'castg':
        return '(cast %s on (%s))' % (e[1], e[2])
    return 'cast %s on (%s)' % (e[1], ', '.join(e[2]))


def show_body(body, ind):
    out = []
    pad = '    ' * ind
    for s in body:
        k = s[0]
        if k == 'def' and s[4][0] == 'lam':
            out += show_lam_lines(pad, 'Define %s as' % s[2], s[4], ind)
        elif k == 'ret' and s[2][0] == 'lam':
            out += show_lam_lines(pad, 'Return', s[2], ind)
        elif k == 'callf':
            out.append('%sCast %s on (%s).' % (pad, s[2], s[3]))
        elif k == 'usef':
            out.append('%sCast %s on (a series of series of number).' % (pad, s[2]))
        elif k == 'useg':
            out.append('%sState cast %s on (a series of series of number).' % (pad, s[2]))
        elif k == 'usefs':
            out.append('%sFor each u%d in %s, repeat:' % (pad, s[1], s[2]))
            out.append('%s    Cast u%d on (a series of series of number).' % (pad, s[1]))
            out.append(pad + 'Done.')
        elif k == 'def':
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
            off = ' or pass the failure off' if len(s) > 4 else ''
            out.append('%sCast %s on (%s)%s.' % (pad, s[2], ', '.join(s[3]), off))
        elif k == 'failoff':
            out.append(pad + 'Cast failing on () or pass the failure off.')
        elif k == 'put':
            out.append('%sIn %s, the entry for %d becomes %s.' % (pad, s[2], s[3], show_expr(s[4])))
        elif k in ('setkids', 'setrows', 'setact'):
            out.append("%s%s's %s becomes %s." % (pad, s[2], k[3:], show_expr(s[3])))
        elif k == 'insk':
            out.append("%sInsert %s into %s's kids." % (pad, show_expr(s[3]), s[2]))
        elif k == 'putf':
            out.append("%sIn %s's rows, the entry for %d becomes %s." % (pad, s[2], s[3], show_expr(s[4])))
        elif k == 'calla':
            out.append('%sCast the act of %s on (%s).' % (pad, s[2], s[3]))
        elif k == 'putt':
            out.append('%sIn %s, the entry for %s becomes %s.' % (pad, s[2], show_expr(s[3]), show_expr(s[4])))
        elif k == 'remk':
            out.append('%sRemove %s from %s.' % (pad, show_expr(s[3]) if isinstance(s[3], tuple) else s[3], s[2]))
        elif k == 'eachm':
            out.append('%sFor each %s in %s, repeat:' % (pad, s[2], s[3]))
            out += show_body(s[4], ind + 1) or [pad + '    State "".']
            out.append(pad + 'Done.')
        elif k == 'useh':
            out.append('%sCast the act of %s on (a series of series of number).' % (pad, s[2]))
        elif k == 'task':
            body = show_body(s[3], ind + 1)
            if s[7] == 'await':
                out.append('%sHave rabbit start a task as %s:' % (pad, s[2]))
                out += body
                out.append('%s    Return %s.' % (pad, show_expr(s[4])))
                out.append(pad + 'Done.')
                out.append('%sDefine %s as the awaited result of %s.' % (pad, s[6], s[2]))
            else:
                ch = 'c%d' % s[1]
                out.append('%sDefine %s as a channel of %s.' % (pad, ch, TYPE_WORDS[s[5]]))
                out.append(pad + 'Have rabbit start a task:')
                out += body
                out.append('%s    Send %s through %s.' % (pad, show_expr(s[4]), ch))
                out.append('%s    Close %s.' % (pad, ch))
                out.append(pad + 'Done.')
                out.append('%sDefine %s as (the delivery from %s) but void is a %s.' % (pad, s[6], ch, TYPE_WORDS[s[5]]))
        elif k == 'setf' and RECORDS:
            out.append('%sThe %s of %s becomes %s.' % (pad, s[4] if len(s) > 4 else 'items', s[2], show_expr(s[3])))
        elif k == 'insf' and RECORDS:
            out.append('%sInsert %s into the %s of %s.' % (pad, show_expr(s[3]), s[4] if len(s) > 4 else 'items', s[2]))
        elif k == 'setin' and RECORDS:
            out.append('%sThe inner of %s becomes %s.' % (pad, s[2], show_expr(s[3])))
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
        elif k == 'raise':
            out.append(pad + 'Cast raising on ().')
        elif k == 'tryx':
            out.append(pad + 'Try to:')
            out += show_body(s[2], ind + 1) or [pad + '    State "".']
            out.append(pad + 'Done.')
            out.append(pad + 'In case of exception:')
            handler = show_body(s[3], ind + 1)
            if s[4]:
                handler.append(pad + '    Suppress the exception.')
            out += handler or [pad + '    State "".']
            out.append(pad + 'Done.')
        elif k == 'stop':
            out.append(pad + 'Stop.')
        elif k == 'skip':
            out.append(pad + 'Skip.')
    return out


def show(prog):
    out = []
    for name, params, ret, body in prog[0]:
        head = 'Bind %s%s to %s' % (type_words(ret) if ret else 'void', ' or failure' if fallible(name) else '', name)
        if name.startswith('m'):                 # a method: `one` is not written among its parameters
            head += ' unto box'
            params = params[1:]
        if params:
            head += ', given (%s)' % ', '.join(
                'the void function %s given (the series of series of number)' % p if t == 'F' else
                'the ' + type_words(t, p) for p, t in params)
        out.append(head + ':')
        out += show_body(body, 1)
        out.append('Done.')
    out += show_body(prog[1], 0)
    text = '\n'.join(out)
    if 'Cast failing on ()' in text:
        text = FAILING + '\n' + text
    if 'Cast raising on ()' in text:
        text = RAISING + '\n' + text
    box = BOX.replace('items)', 'items, the series of number spare)') if SPARE else BOX
    heads = [] if RECORDS else ([box] if 'box' in text or 'crate' in text else []) + ([CRATE] if 'crate' in text else [])
    if SHAPES:
        heads += ([NODE] if 'node' in text else []) + ([POUCH] if 'pouch' in text else []) + ([HOLDER] if 'holder' in text else [])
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
