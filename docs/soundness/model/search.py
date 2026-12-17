"""
Generates well-typed core programs at random and asks, of each checker:
    is there a program it ACCEPTS whose run reaches freed memory?

    python search.py [count] [seed]            both checkers, with one small example per hole
    python search.py mutants [count] [seed]    checker B with one rule removed at a time

Add the word `tight` to either for programs with few names that are mostly reused.
Add `forward` or `depth` to run on a runtime where a series grows in its own arena (regions.HOME);
checker B then lets a number be stored into any series.

BOXES (`boxes` here, or against_cufet.py's) adds objects: a box with a series field, a crate
holding a box, a series of boxes, and a method on box. Checker A, the old rules, has no objects,
so with `boxes` only checker B is judged:

    python search.py boxes [count] [seed]            B accepts nothing unsafe? what does it refuse?
    python search.py boxes mutants [count] [seed]    and each of its rules does work

`tasks` adds a task, started straight inside a rabbit: it reads what it captured, makes and
changes its own, and gives a series back, awaited or through a channel.

`maps` adds a map from number to series of number: a store by key, which replaces or grows,
and a lookup read with `but void is`.

`passing` adds functions that may fail (and `tries` with them): a failure passed off out of a
function, a call that fails into a Try, and `but on failure`.

`exceptions` adds a raise anywhere, a Try with an exception handler that suppresses or raises
again, and, with `text`, the message of the exception stored.

`spare`, `loops`, `recursion` and `tries` add a box's second field, While and For each with Stop and
Skip, a function that calls itself, and a Try around a call that may fail. `closures` adds function
values, which capture, are cast, kept and handed over; it needs `forward`. Each judges B alone.
"""
import random
import sys
import time

import regions
from regions import SERIES, ELEM, check_A, check_B, is_safe, show, size


ONLY = ()         # when set, the only removed rules `mutants` tries
TIGHT = False     # few names, mostly reused: programs whose statements act on each other
BOXES = False     # objects with a series field: `box`, its field, and methods on it
LOOPS = False     # While and For each, with Stop and Skip
RECURSION = False # a function may call itself
TRIES = False     # Try ... In case of failure, and a call inside it that may fail
CLOSURES = False  # function values: functions with no name that capture, cast, kept and handed over
PASSING = False   # functions that may fail: failures passed off, into a Try, or replaced by a default
MAPS = False      # a map from number to series of number: stored into by key, read with `but void is`
TASKS = False     # a task started in a rabbit, its result awaited or sent through a channel
TEXT = False      # text, and series of text: stored by copying, never refused
SHAPES = False    # a node (an object holding a series of itself), a pouch (a map) and a holder (a function)
MAPSHAPES = False # maps with text keys, of maps and of boxes; a loop over a map; removing a key
FNSHAPES = False  # a function value that gives back, one inside another, casting a captured one
EXCEPTIONS = False  # a raise anywhere; a Try with an exception handler, suppressing or not; its message


class Gen:
    def __init__(self, rng):
        self.rng = rng
        self.sid = 0
        self.names = 0
        self.in_try = False       # where the expression being made is: inside a Try,
        self.passing = False      # or in a function that may fail, outside any Try
        self.readonly = frozenset()   # inside a task: the names it captured, which it may only read
        self.lamdepth = 0             # how many functions with no name the code being made is inside
        self.in_handler = 0           # how many exception handlers the code being made is inside,
                                      # of the task it is in, if it is in one

    def fresh_sid(self):
        self.sid += 1
        return self.sid

    def fresh_name(self):
        self.names += 1
        return 'v%d' % self.names

    def expr(self, T, scope, funcs):
        r = self.rng
        if T == 'N':
            return ('num',)
        if T == 'B':
            if regions.SPARE:
                options = [('newbox', self.expr('S', scope, funcs), self.expr('S', scope, funcs))] * 2
            else:
                options = [('newbox', self.expr('S', scope, funcs))] * 2
            options += [('inner', c) for c, t in scope.items() if t == 'C'] * 2
            options += [('item', x) for x, t in scope.items() if t == 'SB'] * 2
        elif T == 'C':
            options = [('newcrate', self.expr('B', scope, funcs))] * 2
        elif T == 'F':                   # a function with no name is written only as a block: see lam
            options = [('item', x) for x, t in scope.items() if t == 'SF'] * 2
            options += [('act', h) for h, t in scope.items() if t == 'H'] * 2
        elif T == 'T':
            options = [('newn', self.expr('ST', scope, funcs))] * 2
            options += [('itemk', n) for n, t in scope.items() if t == 'T'] * 2
            options += [('item', x) for x, t in scope.items() if t == 'ST'] * 2
        elif T == 'P':
            options = [('newp', self.expr('MS', scope, funcs))] * 2
        elif T == 'H':
            options = [('newh', ('var', g)) for g, t in scope.items() if t == 'F'] * 2
        else:
            options = [('new', T)] * (1 if TIGHT else 2)
        same = [x for x, t in scope.items() if t == T]
        if same:
            options += [('var', r.choice(same)) for _ in range(4)]
        if FNSHAPES and T == 'S' and not self.readonly:
            xs = [x for x, t in scope.items() if t == 'SS']
            for g, t in scope.items():
                if t == 'G' and xs:
                    options += [('castg', g, r.choice(xs))] * 2
        if T == 'ST':
            options += [('kids', n) for n, t in scope.items() if t == 'T'] * 3
        if T == 'MS':
            options += [('rows', p) for p, t in scope.items() if t == 'P'] * 3
        if MAPSHAPES:
            # An entry of a map whose values are T; for a map with text keys, by a text key.
            for x, t in scope.items():
                if t in ('MM', 'MB') and ELEM[t] == T:
                    options += [('entry', x, r.choice([1, 2]), self.default(T, scope))] * 2
                if t == 'MT' and T == 'S':
                    options += [('entryt', x, self.key(scope), self.default('S', scope))] * 2
                if t.startswith('R') and t[1:-1] == T:
                    options += [('val', x)] * 3
                if t.startswith('R') and t[-1] == 'X' and T == 'X':
                    options += [('keyof', x)] * 2
        if T == 'S':
            pouches = [x for x, t in scope.items() if t == 'P']
            if pouches:
                options += [('entryf', r.choice(pouches), r.choice([1, 2]), self.default('S', scope))] * 3
        if T == 'X':
            texts = [x for x, t in scope.items() if t == 'SX']
            if texts:
                options += [('item', r.choice(texts))] * 3
            if self.in_handler and not self.lamdepth and not self.readonly:
                options += [('msg',)] * 4
        if T == 'S' and MAPS:
            maps = [x for x, t in scope.items() if t == 'MS']
            if maps:
                options += [('entry', r.choice(maps), r.choice([1, 2]), self.default('S', scope))] * 3
        if T == 'S':
            outer = [x for x, t in scope.items() if t == 'SS']
            if outer:
                options += [('item', r.choice(outer))] * (4 if TIGHT else 2)
            boxes = [x for x, t in scope.items() if t == 'B']
            if boxes:
                options += [('field', r.choice(boxes)) + (('spare',) if regions.SPARE and r.random() < 0.5 else ())] * 3
        for f in funcs:
            if f[2] == T and not f[0].startswith('m'):
                args = self.args(f, scope)
                if args is None:
                    continue
                c = ('call', f[0], args)
                if not regions.fallible(f[0]):
                    options += [c] * 3
                    continue
                if self.in_try:
                    options += [c] * 2
                if self.passing:
                    options += [('off', c)] * 2
                # Inside a Try the call's value is already unwrapped. A function with no name written
                # inside one is not inside it (fixed in both checkers 2026-12-10).
                if not self.in_try:
                    options += [('orelse', c, self.default(T, scope))] * 2
        return r.choice(options) if options else None

    def default(self, T, scope):
        """What `but on failure` gives instead: a name of the type, or something new."""
        same = [x for x, t in scope.items() if t == T]
        if same and self.rng.random() < 0.6:
            return ('var', self.rng.choice(same))
        if T == 'B':
            return ('newbox', ('new', 'S'), ('new', 'S')) if regions.SPARE else ('newbox', ('new', 'S'))
        if T == 'C':
            return ('newcrate', self.default('B', {}))
        if T == 'T':
            return ('newn', ('new', 'ST'))
        if T == 'P':
            return ('newp', ('new', 'MS'))
        return ('new', T)

    def key(self, scope):
        """A text key: one made here, or a text in a name."""
        texts = [x for x, t in scope.items() if t == 'X']
        if texts and self.rng.random() < 0.3:
            return ('var', self.rng.choice(texts))
        return ('newk', self.rng.choice([1, 2]))

    def lam(self, scope, funcs, nest=0, ret=None):
        """A function with no name: given a series `q`, capturing up to two names around it. With
        `ret`, it gives a series of number back."""
        r = self.rng
        kinds = ('S', 'SS', 'B', 'SB', 'C', 'T', 'ST', 'P') + (('F', 'F', 'G', 'G') if FNSHAPES else ())
        # Not `q` either: inside another, that is the outer one's argument, and here it names its own.
        can = [x for x, t in scope.items() if t in kinds and x not in ('one', 'q')]
        caps = r.sample(can, min(len(can), r.choice([0, 1, 1, 2, 2])))
        inner = {'q': 'SS'}
        inner.update({c: scope[c] for c in caps})
        self.lamdepth += 1
        try:
            body, after = self.body(r.randint(1, 3), inner, funcs, ret, nest + 1, in_lambda=True)
            if ret and not (body and body[-1][0] == 'ret'):
                body.append(('ret', self.fresh_sid(), self.expr(ret, after, funcs)))
        finally:
            self.lamdepth -= 1
        used = set()

        def names(x):
            if isinstance(x, str):
                used.add(x)
            elif isinstance(x, (tuple, list)):
                for y in x:
                    names(y)
        names(body)
        out = ('lam', self.fresh_sid(), tuple(c for c in caps if c in used), body)
        return out + (ret,) if ret else out

    def args(self, f, scope):
        out = []
        for _, t in f[1]:
            c = [x for x, tt in scope.items() if tt == t]
            if not c:
                return None
            out.append(self.rng.choice(c))
        return out

    def body(self, n, scope, funcs, ret_type, nest, in_loop=False, in_try=False, in_lambda=False, passing=False,
             in_rabbit=False):
        """About n statements, and the scope at the end of them."""
        r = self.rng
        scope = dict(scope)
        out = []
        while n > 0:
            self.in_try, self.passing = in_try, passing
            kinds = ['def', 'def', 'ins', 'ins', 'ins', 'set', 'set', 'seti', 'seti', 'insitem', 'use']
            if nest < 3:
                kinds += ['rabbit', 'rabbit', 'rabbit', 'if']
                if LOOPS:
                    kinds += ['loop', 'loop', 'each', 'each']
            if LOOPS and in_loop:
                kinds += ['stop', 'skip']
            if TRIES and nest < 3:
                kinds += ['try', 'try']
            if TRIES and in_try:
                kinds += ['fail', 'fail']
            if passing:
                kinds += ['failoff', 'failoff']
            if EXCEPTIONS:
                kinds += ['raise']
                if nest < 3 and not in_lambda and not self.readonly:
                    kinds += ['tryx', 'tryx']
            if [f for f in funcs if not f[0].startswith('m')]:
                kinds += ['calls', 'calls', 'calls']
            if BOXES:
                kinds += ['setf', 'setf', 'insf', 'insf', 'setin', 'setin']
                if [f for f in funcs if f[0].startswith('m')]:
                    kinds += ['callm', 'callm']
            if MAPS and [x for x, t in scope.items() if t == 'MS']:
                kinds += ['put', 'put', 'put']
            if MAPSHAPES and [x for x, t in scope.items() if t in ('MT', 'MM', 'MB')]:
                kinds += ['putm', 'putm', 'putm', 'remk']
            if MAPSHAPES and [x for x, t in scope.items() if t in ('MS', 'MT', 'MM', 'MB')]:
                kinds += ['remk', 'eachm']
            if SHAPES and [x for x, t in scope.items() if t == 'T']:
                kinds += ['setkids', 'insk', 'insk', 'insk']
            if SHAPES and [x for x, t in scope.items() if t == 'P']:
                kinds += ['setrows', 'putf', 'putf', 'putf']
            if SHAPES and not in_lambda and [x for x, t in scope.items() if t == 'H']:
                kinds += ['setact', 'calla', 'calla', 'calla']
            if CLOSURES and (not in_lambda or FNSHAPES and self.lamdepth < 2):
                kinds += ['deflam', 'deflam']
                if [x for x, t in scope.items() if t == 'F']:
                    kinds += ['callf', 'callf', 'callf']
            if in_lambda:                    # mostly stores, into its argument and what it captured
                kinds = [k for k in kinds if k not in ('callm', 'setf', 'setin', 'setkids', 'setrows')] + ['ins', 'ins', 'ins', 'seti']
            if TASKS and in_rabbit and not in_lambda and not self.readonly:
                kinds += ['task', 'task', 'task']
            if self.readonly:                # inside a task: no new function, nor a cast of a captured one
                kinds = [k for k in kinds if k not in ('deflam', 'callf')]
            if ret_type and nest > 0:
                kinds.append('ret')
            if TIGHT and len(scope) >= 4:
                # Before tasks, an 'if' here ignored the depth limit, and could nest past Python's stack;
                # the limit is kept only with tasks, so the seeds of section 7 still give the same programs.
                # Inside a task what it captured cannot be written to, so a name of its own has to stay
                # possible: without it the loop below may find nothing it can write, and never end.
                kinds = [k for k in kinds if k != 'def' or self.readonly] + (['if'] if nest < 3 or not TASKS else [])
            k = r.choice(kinds)
            sid = self.fresh_sid()
            # What may be stored into or given a new value: inside a task, not what it captured.
            w = {x: t for x, t in scope.items() if x not in self.readonly} if self.readonly else scope
            series = [x for x, t in w.items() if t in SERIES]
            nested = [x for x, t in w.items() if t == 'SS']
            boxes = [x for x, t in w.items() if t == 'B']
            if k == 'def':
                T = r.choice(['S', 'S', 'SS'] + (['B', 'B', 'SB', 'C'] if BOXES else [])
                             + (['SF', 'SF'] if CLOSURES and not in_lambda else [])
                             + (['MS', 'MS'] if MAPS else [])
                             + (['X', 'X', 'SX', 'SX'] if TEXT else [])
                             + (['T', 'T', 'ST'] if SHAPES else [])
                             + (['P', 'P'] if SHAPES and MAPS else [])
                             + (['H', 'H'] if SHAPES and CLOSURES and not in_lambda else [])
                             + (['MM', 'MM'] if MAPSHAPES else [])
                             + (['MT', 'MT'] if MAPSHAPES and TEXT else [])
                             + (['MB', 'MB'] if MAPSHAPES and BOXES else []))
                v = self.expr(T, scope, funcs)
                if v is None:
                    continue
                x = self.fresh_name()
                out.append(('def', sid, x, T, v))
                scope[x] = T
            elif k == 'set' and (series or [b for b in boxes if b != 'one'] or [x for x, t in w.items() if t in ('C', 'F', 'MS', 'X', 'T', 'P', 'H')]):
                crates = [x for x, t in w.items() if t in ('C', 'F', 'MS', 'X', 'T', 'P', 'H')]
                x = r.choice(series + [b for b in boxes if b != 'one'] + crates)   # `one` is never given a new box
                v = self.expr(scope[x], scope, funcs)
                if v is None:
                    continue
                out.append(('set', sid, x, v))
            elif k == 'setf' and boxes:
                which = ('spare',) if regions.SPARE and r.random() < 0.5 else ()
                out.append(('setf', sid, r.choice(boxes), self.expr('S', scope, funcs)) + which)
            elif k == 'insf' and boxes:
                which = ('spare',) if regions.SPARE and r.random() < 0.5 else ()
                out.append(('insf', sid, r.choice(boxes), ('num',)) + which)
            elif k == 'callm' and boxes:
                m = r.choice([f for f in funcs if f[0].startswith('m')])
                rest = self.args((m[0], m[1][1:], m[2], m[3]), w)
                if rest is None:
                    continue
                out.append(('callm', sid, m[0], [r.choice(boxes)] + rest))
            elif k == 'ins' and series:
                x = r.choice(series)
                v = self.expr(ELEM[scope[x]], scope, funcs)
                if v is None:
                    continue
                out.append(('ins', sid, x, v))
            elif k == 'seti' and (nested or [x for x, t in w.items() if t in ('SB', 'SF', 'SX', 'ST')]):
                x = r.choice(nested + [x for x, t in w.items() if t in ('SB', 'SF', 'SX', 'ST')])
                v = self.expr(ELEM[scope[x]], scope, funcs)
                if v is None:
                    continue
                out.append(('seti', sid, x, v))
            elif k == 'setin' and [x for x, t in w.items() if t == 'C']:
                c = r.choice([x for x, t in w.items() if t == 'C'])
                out.append(('setin', sid, c, self.expr('B', scope, funcs)))
            elif k == 'insitem' and nested:
                out.append(('insitem', sid, r.choice(nested), ('num',)))
            elif k == 'use' and (series or boxes or [x for x, t in w.items() if t in ('C', 'F', 'MS', 'X', 'T', 'P', 'H', 'G')]):
                x = r.choice(series + boxes + [x for x, t in w.items() if t in ('C', 'F', 'MS', 'X', 'T', 'P', 'H', 'G')])
                out.append(use(sid, x, scope[x]))
            elif k == 'setkids' and [x for x, t in w.items() if t == 'T']:
                out.append(('setkids', sid, r.choice([x for x, t in w.items() if t == 'T']), self.expr('ST', scope, funcs)))
            elif k == 'insk' and [x for x, t in w.items() if t == 'T']:
                v = self.expr('T', scope, funcs)
                if v is None:
                    continue
                out.append(('insk', sid, r.choice([x for x, t in w.items() if t == 'T']), v))
            elif k == 'setrows' and [x for x, t in w.items() if t == 'P']:
                out.append(('setrows', sid, r.choice([x for x, t in w.items() if t == 'P']), self.expr('MS', scope, funcs)))
            elif k == 'putf' and [x for x, t in w.items() if t == 'P']:
                out.append(('putf', sid, r.choice([x for x, t in w.items() if t == 'P']), r.choice([1, 2]), self.expr('S', scope, funcs)))
            elif k == 'setact' and [x for x, t in w.items() if t == 'H']:
                v = self.expr('F', scope, funcs)
                if v is None:
                    continue
                out.append(('setact', sid, r.choice([x for x, t in w.items() if t == 'H']), v))
            elif k == 'calla':
                hs = [x for x, t in scope.items() if t == 'H']
                xs = [x for x, t in scope.items() if t == 'SS']
                if not hs or not xs:
                    continue
                out.append(('calla', sid, r.choice(hs), r.choice(xs)))
            elif k == 'putm' and [x for x, t in w.items() if t in ('MT', 'MM', 'MB')]:
                m = r.choice([x for x, t in w.items() if t in ('MT', 'MM', 'MB')])
                v = self.expr(ELEM[scope[m]], scope, funcs)
                if v is None:
                    continue
                if scope[m] == 'MT':
                    out.append(('putt', sid, m, self.key(scope), v))
                else:
                    out.append(('put', sid, m, r.choice([1, 2]), v))
            elif k == 'remk' and [x for x, t in w.items() if t in regions.MAPS_]:
                m = r.choice([x for x, t in w.items() if t in regions.MAPS_])
                out.append(('remk', sid, m, self.key(scope) if scope[m] == 'MT' else r.choice([1, 2])))
            elif k == 'eachm' and [x for x, t in w.items() if t in regions.MAPS_]:
                m = r.choice([x for x, t in w.items() if t in regions.MAPS_])
                row = 'r%d' % sid
                body_n = r.randint(1, max(1, n - 1))
                inner = dict(scope)
                inner[row] = 'R' + ELEM[scope[m]] + ('X' if scope[m] == 'MT' else 'N')
                out.append(('eachm', sid, row, m, self.body(body_n, inner, funcs, ret_type, nest + 1, True, False, in_lambda, passing)[0]))
                n -= body_n
            elif k == 'put' and [x for x, t in w.items() if t == 'MS']:
                m = r.choice([x for x, t in w.items() if t == 'MS'])
                out.append(('put', sid, m, r.choice([1, 2]), self.expr('S', scope, funcs)))
            elif k == 'deflam':
                x = self.fresh_name()
                T = 'G' if FNSHAPES and r.random() < 0.4 else 'F'
                out.append(('def', sid, x, T, self.lam(scope, funcs, nest, 'S' if T == 'G' else None)))
                scope[x] = T
            elif k == 'callf':
                fs = [x for x, t in scope.items() if t == 'F']
                xs = [x for x, t in scope.items() if t == 'SS']
                if not xs:
                    continue
                out.append(('callf', sid, r.choice(fs), r.choice(xs)))
            elif k == 'rabbit':
                m = r.randint(1, max(1, n - 1))
                out.append(('rabbit', sid, self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try, in_lambda, passing,
                                                     in_rabbit=True)[0]))
                n -= m
            elif k == 'task':
                T = r.choice(['S', 'SS'])
                m = r.randint(1, max(1, n - 1))
                saved, handling = self.readonly, self.in_handler
                self.readonly, self.in_handler = frozenset(scope) | saved, 0   # it may capture nothing
                tbody, after = self.body(m, scope, funcs, None, nest + 1)
                self.in_try = self.passing = False
                given = self.expr(T, after, funcs)
                self.readonly, self.in_handler = saved, handling
                if given is None:
                    continue
                x = self.fresh_name()
                out.append(('task', sid, 't%d' % sid, tbody, given, T, x, r.choice(['await', 'channel'])))
                scope[x] = T
                n -= m
            elif k == 'if':
                m = r.randint(1, max(1, (n - 1) // 2))
                out.append(('if', sid, self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try, in_lambda, passing)[0],
                            self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try, in_lambda, passing)[0]))
                n -= 2 * m
            elif k == 'loop':
                m = r.randint(1, max(1, n - 1))
                out.append(('loop', sid, self.body(m, scope, funcs, ret_type, nest + 1, True, False, in_lambda, passing)[0]))
                n -= m
            elif k == 'each' and [x for x, t in w.items() if t in ('SS', 'SB', 'SF', 'ST')]:
                x = r.choice([x for x, t in w.items() if t in ('SS', 'SB', 'SF', 'ST')])
                row = 'r%d' % sid
                m = r.randint(1, max(1, n - 1))
                inner = dict(scope)
                inner[row] = ELEM[scope[x]]
                out.append(('each', sid, row, x, self.body(m, inner, funcs, ret_type, nest + 1, True, False, in_lambda, passing)[0]))
                n -= m
            elif k in ('stop', 'skip', 'fail', 'failoff', 'raise'):
                out.append((k, sid))
            elif k == 'tryx':
                # No failure goes into it (it has no failure handler) and none is passed off inside it.
                m = r.randint(1, max(1, (n - 1) // 2))
                tried = self.body(m, scope, funcs, ret_type, nest + 1, in_loop, False, in_lambda, False)[0]
                self.in_handler += 1
                handler = self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try, in_lambda, False)[0]
                self.in_handler -= 1
                out.append(('tryx', sid, tried, handler, r.random() < 0.6))
                n -= 2 * m
            elif k == 'try':
                m = r.randint(1, max(1, (n - 1) // 2))
                tried = self.body(m, scope, funcs, ret_type, nest + 1, in_loop, True)[0]
                out.append(('try', sid, tried,
                            self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try, passing=passing)[0]))
                n -= 2 * m
            elif k == 'calls':
                f = r.choice([f for f in funcs if not f[0].startswith('m')])
                a = self.args(f, w)
                if a is None:
                    continue
                if not regions.fallible(f[0]) or in_try:
                    out.append(('calls', sid, f[0], a))
                elif passing:
                    out.append(('calls', sid, f[0], a, 'off'))
                else:
                    continue                 # a call that may fail, with nowhere for the failure to go
            elif k == 'ret':
                out.append(('ret', sid, self.ret_expr(ret_type, scope, funcs, nest)))
                break
            else:
                continue
            n -= 1
        return out, scope

    def ret_expr(self, T, scope, funcs, nest):
        if T == 'F' and self.rng.random() < 0.5:
            return self.lam(scope, funcs, nest)
        return self.expr(T, scope, funcs) or self.lam(scope, funcs, nest)

    def program(self, max_funcs=2, fsize=4, msize=8):
        r = self.rng
        if TIGHT:
            max_funcs = 1
        funcs = []
        kinds = ['S', 'S', 'SS'] + (['B', 'SB', 'C'] if BOXES else []) + (['F', 'F', 'SF'] if CLOSURES else []) \
            + (['MS', 'MS'] if MAPS else []) + (['X', 'X', 'SX'] if TEXT else []) \
            + (['T', 'T', 'ST'] if SHAPES else []) + (['P'] if SHAPES and MAPS else [])
        if BOXES and r.random() < 0.7 and not regions.RECORDS:
            # A method that changes `one`: its receiver is the caller's box, not a copy.
            params = [('one', 'B')] + [('p%d' % j, r.choice(kinds)) for j in range(r.randint(0, 1))]
            itself = [('m0', params, None, None)] if RECURSION else []
            stmts, _ = self.body(r.randint(1, fsize), dict(params), funcs + itself, None, 0)
            funcs.append(('m0', params, None, stmts))
        for i in range(r.randint(0, max_funcs)):
            params = [('p%d' % j, r.choice(kinds)) for j in range(r.randint(0, 2))]
            may = PASSING and r.random() < 0.6
            ret = r.choice([None, 'S', 'SS'] + (['B', 'SB', 'C'] if BOXES else []) + (['F', 'SF'] if CLOSURES and not may else [])
                           + (['MS'] if MAPS else []) + (['X', 'SX'] if TEXT else [])
                           + (['T', 'ST'] if SHAPES else []) + (['P'] if SHAPES and MAPS else []))
            name = ('h%d' if may else 'f%d') % i
            itself = [(name, params, ret, None)] if RECURSION else []
            stmts, after = self.body(r.randint(1, fsize), dict(params), funcs + itself, ret, 0, passing=may)
            if ret:
                self.in_try, self.passing = False, may
                stmts.append(('ret', self.fresh_sid(), self.ret_expr(ret, after, funcs + itself, 0)))
            funcs.append((name, params, ret, stmts))
        self.in_try = self.passing = False
        main, scope = self.body(r.randint(2, msize), {}, funcs, None, 0)
        for x in scope:                 # read everything still in scope, so a dangling name is used
            main.append(use(self.fresh_sid(), x, scope[x]))
        return (funcs, main)


def use(sid, x, T):
    """Read x: a function value is read by casting it, on a new series."""
    return ('usef' if T == 'F' else 'useg' if T == 'G' else 'usefs' if T == 'SF' else 'useh' if T == 'H' else 'use', sid, x)


def reductions(prog):
    """Every program one step smaller: a statement dropped, a block replaced by its body,
    an If replaced by one arm, a function dropped."""
    funcs, main = prog

    def bodies(body):
        for i, s in enumerate(body):
            yield body[:i] + body[i + 1:]
            if s[0] == 'rabbit':
                yield body[:i] + s[2] + body[i + 1:]
                for b in bodies(s[2]):
                    yield body[:i] + [(s[0], s[1], b)] + body[i + 1:]
            elif s[0] in ('if', 'tryx'):
                yield body[:i] + s[2] + body[i + 1:]
                yield body[:i] + s[3] + body[i + 1:]
                for b in bodies(s[2]):
                    yield body[:i] + [(s[0], s[1], b, s[3]) + s[4:]] + body[i + 1:]
                for b in bodies(s[3]):
                    yield body[:i] + [(s[0], s[1], s[2], b) + s[4:]] + body[i + 1:]

    for i in range(len(funcs)):
        yield (funcs[:i] + funcs[i + 1:], main)
    for i, f in enumerate(funcs):
        for b in bodies(f[3]):
            yield (funcs[:i] + [(f[0], f[1], f[2], b)] + funcs[i + 1:], main)
    for b in bodies(main):
        yield (funcs, b)


def shrink(prog, holds):
    """Greedy: keep taking any smaller program the property still holds of."""
    changed = True
    while changed:
        changed = False
        for cand in reductions(prog):
            # a function that gives something back must still end by giving it back
            if any(f[2] and not (f[3] and f[3][-1][0] == 'ret') for f in cand[0]):
                continue
            try:
                if holds(cand):
                    prog = cand
                    changed = True
                    break
            except (KeyError, IndexError, TypeError, AttributeError):
                pass                     # the reduction left a name undefined; not a program
    return prog


def canonical(prog):
    """The program's text with names numbered by first appearance, so shapes can be compared."""
    import re
    seen = {}

    def rename(m):
        name = m.group(0)
        if name not in seen:
            functions = sum(1 for k in seen if k[0] == 'f')
            seen[name] = 'fn%d' % (functions + 1) if name[0] == 'f'                 else 'abcdeghijklmnopqrstuwxyz'[len(seen) - functions]
        return seen[name]
    return re.sub(r'(?<![a-z])[vpf][0-9]+(?![0-9a-z])', rename, show(prog))


def unsafe_under_A(prog):
    ok, ann = check_A(prog)
    return ok and not is_safe(prog, ann)


def unsafe_under_B(prog):
    ok, ann = check_B(prog)
    return ok and not is_safe(prog, ann)


def compare(count, seed):
    rng = random.Random(seed)
    stats = dict.fromkeys(['programs', 'safe as written (no checker, no copies)',
                           'A accepts', 'A accepts, unsafe', 'A refuses, safe as written',
                           'B accepts', 'B accepts, unsafe', 'B refuses, safe as written',
                           'B accepts, with a rabbit', 'B accepts, storing through a parameter',
                           'B accepts, A refuses'], 0)
    smallest = {}
    bad_B = []
    start = time.time()
    for _ in range(count):
        prog = Gen(rng).program()
        stats['programs'] += 1
        okA, annA = check_A(prog)
        okB, annB = check_B(prog)
        plain = is_safe(prog, {})
        stats['safe as written (no checker, no copies)'] += plain
        if okA:
            stats['A accepts'] += 1
            if not is_safe(prog, annA):
                stats['A accepts, unsafe'] += 1
                if len(smallest) < 400:
                    small = shrink(prog, unsafe_under_A)
                    smallest[canonical(small)] = smallest.get(canonical(small), 0) + 1
        elif plain:
            stats['A refuses, safe as written'] += 1
        if okB:
            stats['B accepts'] += 1
            stats['B accepts, with a rabbit'] += 'Pull a rabbit' in show(prog)
            stats['B accepts, storing through a parameter'] += bool(prog[0]) and any(
                s[0] in ('ins', 'seti') and s[2].startswith('p') for f in prog[0] for s in flat(f[3]))
            stats['B accepts, A refuses'] += not okA
            if not is_safe(prog, annB):
                stats['B accepts, unsafe'] += 1
                bad_B.append(prog)
        elif plain:
            stats['B refuses, safe as written'] += 1
    for k, v in stats.items():
        print('%-42s %d' % (k, v))
    print('seconds: %.1f' % (time.time() - start))
    print()
    print('distinct minimal unsafe programs checker A accepts (after shrinking): %d' % len(smallest))
    for text, n in sorted(smallest.items(), key=lambda kv: (len(kv[0]), kv[0])):
        print('-- found %d time(s)' % n)
        print(text)
        print()
    for p in bad_B[:5]:
        print('!! checker B accepted an UNSAFE program:')
        print(show(p))
        print()
    return stats


def compare_B(count, seed):
    """Checker B alone, on programs with objects: anything unsafe accepted, and the safe refused."""
    rng = random.Random(seed)
    stats = dict.fromkeys(['programs', 'safe as written', 'B accepts', 'B accepts, unsafe',
                           'B refuses, safe as written', 'B accepts, with an object operation',
                           'B accepts, with a loop', 'B accepts, with a Try that may fail',
                           'B accepts, with a function that calls itself',
                           'B accepts, casting a function with no name', 'B accepts, handing a function value over',
                           'B accepts, passing a failure off', 'B accepts, a call failing into a Try',
                           'B accepts, with `but on failure`', 'B accepts, storing into a map',
                           'B accepts, reading an entry of a map', 'B accepts, with a task',
                           'B accepts, copying a text', 'B accepts, with a node', 'B accepts, with a pouch',
                           'B accepts, with a holder', 'B accepts, with a text key', 'B accepts, with a map of maps',
                           'B accepts, with a map of boxes', 'B accepts, looping over a map', 'B accepts, removing a key',
                           'B accepts, a function value giving back', 'B accepts, a function inside a function',
                           'B accepts, casting a captured function', 'B accepts, raising into a Try',
                           'B accepts, raising out of a function', 'B accepts, raising again',
                           'B accepts, storing the message'], 0)
    bad = []
    start = time.time()
    for _ in range(count):
        prog = Gen(rng).program()
        stats['programs'] += 1
        ok, ann = check_B(prog)
        plain = is_safe(prog, {})
        stats['safe as written'] += plain
        if ok:
            stats['B accepts'] += 1
            every = [s for body in [prog[1]] + [f[3] for f in prog[0]] for s in flat(body)]
            stats['B accepts, with an object operation'] += any(s[0] in ('setf', 'insf', 'callm', 'setin') for s in every)
            stats['B accepts, with a loop'] += any(s[0] in ('loop', 'each') for s in every)
            stats['B accepts, with a Try that may fail'] += any(s[0] == 'fail' for s in every)
            stats['B accepts, with a function that calls itself'] += any(
                (s[0] == 'calls' and s[2] == f[0]) or any(isinstance(x, tuple) and x[:2] == ('call', f[0]) for x in s)
                for f in prog[0] for s in flat(f[3]))
            stats['B accepts, casting a function with no name'] += any(s[0] in ('callf', 'usef') for s in every) and \
                any(s[0] in ('def', 'ret') and isinstance(s[-1], tuple) and s[-1][:1] == ('lam',) for s in every)
            stats['B accepts, handing a function value over'] += any('F' in [t for _, t in f[1]] for f in prog[0]) and any(
                (s[0] == 'calls' and any(t == 'F' for _, t in dict((g[0], g) for g in prog[0])[s[2]][1])) for s in every)
            text = show(prog)
            stats['B accepts, passing a failure off'] += 'pass the failure off' in text
            stats['B accepts, a call failing into a Try'] += any(
                s[0] == 'try' and any(regions.fallible(x[2]) and len(x) < 5 if x[0] == 'calls' else
                                      "('call', 'h" in repr(x) and "('off'" not in repr(x) and "('orelse'" not in repr(x)
                                      for x in flat(s[2])) for s in every)
            stats['B accepts, with `but on failure`'] += 'but on failure' in text
            stats['B accepts, storing into a map'] += any(s[0] == 'put' for s in every)
            stats['B accepts, reading an entry of a map'] += 'the entry for' in text
            stats['B accepts, with a task'] += any(s[0] == 'task' for s in every)
            stats['B accepts, copying a text'] += any(ann.get(s[1], {}).get('copy') is not None for s in every
                                                      if s[0] in ('ins', 'seti', 'set'))
            stats['B accepts, with a node'] += 'node' in text
            stats['B accepts, with a pouch'] += 'pouch' in text
            stats['B accepts, with a holder'] += 'holder' in text
            stats['B accepts, with a text key'] += any(s[0] == 'putt' for s in every)
            stats['B accepts, with a map of maps'] += 'map from number to map' in text
            stats['B accepts, with a map of boxes'] += 'map from number to box' in text
            stats['B accepts, looping over a map'] += any(s[0] == 'eachm' for s in every)
            stats['B accepts, removing a key'] += any(s[0] == 'remk' for s in every)
            lams = list(lambdas(prog))
            stats['B accepts, a function value giving back'] += any(len(l) > 4 for l in lams) and (
                "('castg'" in repr(prog) or "('useg'" in repr(prog))
            stats['B accepts, a function inside a function'] += any(list(lambdas(l[3])) for l in lams)
            stats['B accepts, casting a captured function'] += any(
                s[0] == 'callf' and s[2] in l[2] for l in lams for s in flat(l[3])) or any(
                "('castg', '%s'" % c in repr(l[3]) for l in lams for c in l[2])
            stats['B accepts, raising into a Try'] += any(s[0] == 'tryx' and (
                any(x[0] in ('raise', 'calls') for x in flat(s[2])) or "('call'" in repr(s[2])) for s in every)
            stats['B accepts, raising out of a function'] += any(s[0] == 'raise' for f in prog[0] for s in flat(f[3]))
            stats['B accepts, raising again'] += any(s[0] == 'tryx' and not s[4] for s in every)
            stats['B accepts, storing the message'] += "('msg',)" in repr(prog)
            if not is_safe(prog, ann):
                stats['B accepts, unsafe'] += 1
                bad.append(prog)
        elif plain:
            stats['B refuses, safe as written'] += 1
    for k, v in stats.items():
        print('%-42s %d' % (k, v))
    print('seconds: %.1f' % (time.time() - start))
    for p in bad[:3]:
        print()
        print('!! checker B accepted an UNSAFE program (shrunk):')
        print(show(shrink(p, unsafe_under_B)))
    return stats


def lambdas(x):
    """Every function with no name written anywhere in x."""
    if isinstance(x, tuple) and x[:1] == ('lam',):
        yield x
        yield from lambdas(x[3])
    elif isinstance(x, (tuple, list)):
        for y in x:
            yield from lambdas(y)


def flat(body):
    for s in body:
        yield s
        if s[0] in ('rabbit', 'loop'):
            yield from flat(s[2])
        elif s[0] in ('if', 'try', 'tryx'):
            yield from flat(s[2])
            yield from flat(s[3])
        elif s[0] == 'task':
            yield from flat(s[3])
        elif s[0] in ('each', 'eachm'):
            yield from flat(s[4])


def mutants(count, seed):
    """Removes one rule of checker B at a time. Each removal must let an unsafe program through,
    or the rule is not doing anything the search can see."""
    for name, what in regions.MUTANTS.items():
        if ONLY and name not in ONLY:
            continue
        regions.MUTANT = name
        rng = random.Random(seed)
        found = None
        tried = 0
        for tried in range(1, count + 1):
            prog = Gen(rng).program()
            ok, ann = check_B(prog)
            if ok and not is_safe(prog, ann):
                found = shrink(prog, unsafe_under_B)
                break
        regions.MUTANT = None
        print('== without the rule: %s  [%s]' % (what, name))
        if found is None:
            print('   NOT CAUGHT in %d programs' % tried)
        else:
            print('   caught at program %d; shrunk, the unsafe program it accepts is:' % tried)
            for line in show(found).splitlines():
                print('      ' + line)
        print()
        sys.stdout.flush()


if __name__ == '__main__':
    for mode in ('forward', 'depth'):
        if mode in sys.argv:
            sys.argv.remove(mode)
            regions.HOME = mode
    if 'tight' in sys.argv:
        sys.argv.remove('tight')
        TIGHT = True
    if 'boxes' in sys.argv:
        sys.argv.remove('boxes')
        BOXES = True
    if 'spare' in sys.argv:
        sys.argv.remove('spare')
        regions.SPARE = True
    if 'loops' in sys.argv:
        sys.argv.remove('loops')
        LOOPS = True
    if 'recursion' in sys.argv:
        sys.argv.remove('recursion')
        RECURSION = True
    if 'tries' in sys.argv:
        sys.argv.remove('tries')
        TRIES = True
    if 'closures' in sys.argv:
        sys.argv.remove('closures')
        CLOSURES = True
        assert regions.HOME == 'forward', 'closures are modelled on the runtime that forwards: add `forward`'
    if 'passing' in sys.argv:
        sys.argv.remove('passing')
        PASSING = TRIES = True
    if 'maps' in sys.argv:
        sys.argv.remove('maps')
        MAPS = True
    if 'tasks' in sys.argv:
        sys.argv.remove('tasks')
        TASKS = True
    if 'records' in sys.argv:
        sys.argv.remove('records')
        regions.RECORDS = BOXES = True
    if 'shapes' in sys.argv:
        sys.argv.remove('shapes')
        regions.SHAPES = SHAPES = True
    if 'mapshapes' in sys.argv:
        sys.argv.remove('mapshapes')
        regions.MAPSHAPES = MAPSHAPES = MAPS = True
    if 'fnshapes' in sys.argv:
        sys.argv.remove('fnshapes')
        regions.FNSHAPES = FNSHAPES = True
        assert CLOSURES, 'function values of other shapes need `closures`'
    if 'exceptions' in sys.argv:
        sys.argv.remove('exceptions')
        regions.EXCEPTIONS = EXCEPTIONS = True
    if 'text' in sys.argv:
        sys.argv.remove('text')
        TEXT = True
        assert regions.HOME == 'forward', 'text is modelled on the runtime that forwards: add `forward`'
    ONLY = tuple(a for a in sys.argv if a in regions.MUTANTS)
    sys.argv = [a for a in sys.argv if a not in regions.MUTANTS]
    if len(sys.argv) > 1 and sys.argv[1] == 'mutants':
        mutants(int(sys.argv[2]) if len(sys.argv) > 2 else 30000,
                int(sys.argv[3]) if len(sys.argv) > 3 else 1)
    else:
        (compare_B if BOXES or LOOPS or RECURSION or TRIES or CLOSURES or PASSING or MAPS or TASKS or TEXT or SHAPES or MAPSHAPES or EXCEPTIONS else compare)(int(sys.argv[1]) if len(sys.argv) > 1 else 200000,
                                          int(sys.argv[2]) if len(sys.argv) > 2 else 1)
