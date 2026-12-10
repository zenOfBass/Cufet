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


class Gen:
    def __init__(self, rng):
        self.rng = rng
        self.sid = 0
        self.names = 0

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
        else:
            options = [('new', T)] * (1 if TIGHT else 2)
        same = [x for x, t in scope.items() if t == T]
        if same:
            options += [('var', r.choice(same)) for _ in range(4)]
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
                if args is not None:
                    options += [('call', f[0], args)] * 3
        return r.choice(options)

    def args(self, f, scope):
        out = []
        for _, t in f[1]:
            c = [x for x, tt in scope.items() if tt == t]
            if not c:
                return None
            out.append(self.rng.choice(c))
        return out

    def body(self, n, scope, funcs, ret_type, nest, in_loop=False, in_try=False):
        """About n statements, and the scope at the end of them."""
        r = self.rng
        scope = dict(scope)
        out = []
        while n > 0:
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
            if [f for f in funcs if not f[0].startswith('m')]:
                kinds += ['calls', 'calls', 'calls']
            if BOXES:
                kinds += ['setf', 'setf', 'insf', 'insf', 'setin', 'setin']
                if [f for f in funcs if f[0].startswith('m')]:
                    kinds += ['callm', 'callm']
            if ret_type and nest > 0:
                kinds.append('ret')
            if TIGHT and len(scope) >= 4:
                kinds = [k for k in kinds if k != 'def'] + ['if']
            k = r.choice(kinds)
            sid = self.fresh_sid()
            series = [x for x, t in scope.items() if t in SERIES]
            nested = [x for x, t in scope.items() if t == 'SS']
            boxes = [x for x, t in scope.items() if t == 'B']
            if k == 'def':
                T = r.choice(['S', 'S', 'SS'] + (['B', 'B', 'SB', 'C'] if BOXES else []))
                x = self.fresh_name()
                out.append(('def', sid, x, T, self.expr(T, scope, funcs)))
                scope[x] = T
            elif k == 'set' and (series or [b for b in boxes if b != 'one'] or [x for x, t in scope.items() if t == 'C']):
                crates = [x for x, t in scope.items() if t == 'C']
                x = r.choice(series + [b for b in boxes if b != 'one'] + crates)   # `one` is never given a new box
                out.append(('set', sid, x, self.expr(scope[x], scope, funcs)))
            elif k == 'setf' and boxes:
                which = ('spare',) if regions.SPARE and r.random() < 0.5 else ()
                out.append(('setf', sid, r.choice(boxes), self.expr('S', scope, funcs)) + which)
            elif k == 'insf' and boxes:
                which = ('spare',) if regions.SPARE and r.random() < 0.5 else ()
                out.append(('insf', sid, r.choice(boxes), ('num',)) + which)
            elif k == 'callm' and boxes:
                m = r.choice([f for f in funcs if f[0].startswith('m')])
                rest = self.args((m[0], m[1][1:], m[2], m[3]), scope)
                if rest is None:
                    continue
                out.append(('callm', sid, m[0], [r.choice(boxes)] + rest))
            elif k == 'ins' and series:
                x = r.choice(series)
                out.append(('ins', sid, x, self.expr(ELEM[scope[x]], scope, funcs)))
            elif k == 'seti' and (nested or [x for x, t in scope.items() if t == 'SB']):
                x = r.choice(nested + [x for x, t in scope.items() if t == 'SB'])
                out.append(('seti', sid, x, self.expr(ELEM[scope[x]], scope, funcs)))
            elif k == 'setin' and [x for x, t in scope.items() if t == 'C']:
                c = r.choice([x for x, t in scope.items() if t == 'C'])
                out.append(('setin', sid, c, self.expr('B', scope, funcs)))
            elif k == 'insitem' and nested:
                out.append(('insitem', sid, r.choice(nested), ('num',)))
            elif k == 'use' and (series or boxes or [x for x, t in scope.items() if t == 'C']):
                out.append(('use', sid, r.choice(series + boxes + [x for x, t in scope.items() if t == 'C'])))
            elif k == 'rabbit':
                m = r.randint(1, max(1, n - 1))
                out.append(('rabbit', sid, self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try)[0]))
                n -= m
            elif k == 'if':
                m = r.randint(1, max(1, (n - 1) // 2))
                out.append(('if', sid, self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try)[0],
                            self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try)[0]))
                n -= 2 * m
            elif k == 'loop':
                m = r.randint(1, max(1, n - 1))
                out.append(('loop', sid, self.body(m, scope, funcs, ret_type, nest + 1, True)[0]))
                n -= m
            elif k == 'each' and [x for x, t in scope.items() if t in ('SS', 'SB')]:
                x = r.choice([x for x, t in scope.items() if t in ('SS', 'SB')])
                row = 'r%d' % sid
                m = r.randint(1, max(1, n - 1))
                inner = dict(scope)
                inner[row] = ELEM[scope[x]]
                out.append(('each', sid, row, x, self.body(m, inner, funcs, ret_type, nest + 1, True)[0]))
                n -= m
            elif k in ('stop', 'skip', 'fail'):
                out.append((k, sid))
            elif k == 'try':
                m = r.randint(1, max(1, (n - 1) // 2))
                out.append(('try', sid, self.body(m, scope, funcs, ret_type, nest + 1, in_loop, True)[0],
                            self.body(m, scope, funcs, ret_type, nest + 1, in_loop, in_try)[0]))
                n -= 2 * m
            elif k == 'calls':
                f = r.choice([f for f in funcs if not f[0].startswith('m')])
                a = self.args(f, scope)
                if a is None:
                    continue
                out.append(('calls', sid, f[0], a))
            elif k == 'ret':
                out.append(('ret', sid, self.expr(ret_type, scope, funcs)))
                break
            else:
                continue
            n -= 1
        return out, scope

    def program(self, max_funcs=2, fsize=4, msize=8):
        r = self.rng
        if TIGHT:
            max_funcs = 1
        funcs = []
        kinds = ['S', 'S', 'SS'] + (['B', 'SB', 'C'] if BOXES else [])
        if BOXES and r.random() < 0.7:
            # A method that changes `one`: its receiver is the caller's box, not a copy.
            params = [('one', 'B')] + [('p%d' % j, r.choice(kinds)) for j in range(r.randint(0, 1))]
            itself = [('m0', params, None, None)] if RECURSION else []
            stmts, _ = self.body(r.randint(1, fsize), dict(params), funcs + itself, None, 0)
            funcs.append(('m0', params, None, stmts))
        for i in range(r.randint(0, max_funcs)):
            params = [('p%d' % j, r.choice(kinds)) for j in range(r.randint(0, 2))]
            ret = r.choice([None, 'S', 'SS'] + (['B', 'SB', 'C'] if BOXES else []))
            itself = [('f%d' % i, params, ret, None)] if RECURSION else []
            stmts, after = self.body(r.randint(1, fsize), dict(params), funcs + itself, ret, 0)
            if ret:
                stmts.append(('ret', self.fresh_sid(), self.expr(ret, after, funcs)))
            funcs.append(('f%d' % i, params, ret, stmts))
        main, scope = self.body(r.randint(2, msize), {}, funcs, None, 0)
        for x in scope:                 # read everything still in scope, so a dangling name is used
            main.append(('use', self.fresh_sid(), x))
        return (funcs, main)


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
            elif s[0] == 'if':
                yield body[:i] + s[2] + body[i + 1:]
                yield body[:i] + s[3] + body[i + 1:]
                for b in bodies(s[2]):
                    yield body[:i] + [(s[0], s[1], b, s[3])] + body[i + 1:]
                for b in bodies(s[3]):
                    yield body[:i] + [(s[0], s[1], s[2], b)] + body[i + 1:]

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
                           'B accepts, with a function that calls itself'], 0)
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


def flat(body):
    for s in body:
        yield s
        if s[0] in ('rabbit', 'loop'):
            yield from flat(s[2])
        elif s[0] in ('if', 'try'):
            yield from flat(s[2])
            yield from flat(s[3])
        elif s[0] == 'each':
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
    ONLY = tuple(a for a in sys.argv if a in regions.MUTANTS)
    sys.argv = [a for a in sys.argv if a not in regions.MUTANTS]
    if len(sys.argv) > 1 and sys.argv[1] == 'mutants':
        mutants(int(sys.argv[2]) if len(sys.argv) > 2 else 30000,
                int(sys.argv[3]) if len(sys.argv) > 3 else 1)
    else:
        (compare_B if BOXES or LOOPS or RECURSION or TRIES else compare)(int(sys.argv[1]) if len(sys.argv) > 1 else 200000,
                                          int(sys.argv[2]) if len(sys.argv) > 2 else 1)
