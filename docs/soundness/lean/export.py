"""Writes the model's programs, and the model's verdicts on them, for the Lean checker to compare.

    python export.py COUNT SEED [tight] [boxes] [recursion] [loops] [tries] > cases.txt
    python export.py witnesses > cases.txt

One case per line: `(case PROG OK ANN SAFE PLAIN)`, where OK is whether checker B accepts PROG,
ANN the store annotations it gives (`(sid ov)`, ov a depth or `n`), SAFE whether every run of PROG
with those annotations reaches no freed object, and PLAIN the same with none. The core language,
the search with no words: series of number and series of series, on the runtime of 0.29.0 (no
`forward`); with `boxes`, its objects too, and with `recursion` functions that call themselves,
for `difftestnext`; with `loops` and `tries`, While, For each, Stop, Skip and Try, for
`diffteststage`. `witnesses` writes the directed programs of `witnesses.py` that these words can
write, which reach the rules random programs do not.
"""
import os
import random
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'model'))
import regions   # noqa: E402
import search    # noqa: E402


def atom(x):
    return str(x)


def expr(e):
    k = e[0]
    if k == 'num':
        return '(num)'
    if k == 'var':
        return '(var %s)' % e[1]
    if k == 'new':
        return '(new %s)' % e[1]
    if k == 'item':
        return '(item %s)' % e[1]
    if k == 'call':
        return '(call %s (%s))' % (e[1], ' '.join(e[2]))
    if k in ('newbox', 'newcrate') and len(e) == 2:
        return '(%s %s)' % (k, expr(e[1]))
    if k in ('field', 'inner') and len(e) == 2:
        return '(%s %s)' % (k, e[1])
    raise ValueError(e)


def body(b):
    return '(' + ' '.join(stmt(s) for s in b) + ')'


def stmt(s):
    k, sid = s[0], s[1]
    if k == 'def':
        return '(def %d %s %s %s)' % (sid, s[2], s[3], expr(s[4]))
    if k in ('set', 'ins', 'seti', 'insitem', 'setin') or k in ('setf', 'insf') and len(s) == 4:
        return '(%s %d %s %s)' % (k, sid, s[2], expr(s[3]))
    if k == 'rabbit':
        return '(rabbit %d %s)' % (sid, body(s[2]))
    if k == 'if':
        return '(if %d %s %s)' % (sid, body(s[2]), body(s[3]))
    if k == 'ret':
        return '(ret %d %s)' % (sid, expr(s[2]))
    if k == 'use':
        return '(use %d %s)' % (sid, s[2])
    if k in ('calls', 'callm') and len(s) == 4:
        return '(%s %d %s (%s))' % (k, sid, s[2], ' '.join(s[3]))
    if k == 'loop':
        return '(loop %d %s)' % (sid, body(s[2]))
    if k == 'each':
        return '(each %d %s %s %s)' % (sid, s[2], s[3], body(s[4]))
    if k in ('stop', 'skip', 'fail'):
        return '(%s %d)' % (k, sid)
    if k == 'try':
        return '(try %d %s %s)' % (sid, body(s[2]), body(s[3]))
    raise ValueError(s)


def prog(p):
    funcs = []
    for name, params, ret, b in p[0]:
        funcs.append('(fn %s (%s) %s %s)' % (name, ' '.join('(%s %s)' % (x, t) for x, t in params),
                                             ret if ret else 'none', body(b)))
    return '(prog (%s) %s)' % (' '.join(funcs), body(p[1]))


def ann_text(ann):
    return '(' + ' '.join('(%d %s)' % (sid, 'n' if a['ov'] is None else a['ov'])
                          for sid, a in sorted(ann.items())) + ')'


TYPES = ('S', 'SS', 'B', 'SB', 'C')


def writable(x):
    """Whether a program has only the types the Lean reader knows."""
    if isinstance(x, (tuple, list)):
        if len(x) > 3 and x[0] == 'def' and x[3] not in TYPES or len(x) > 1 and x[0] == 'new' and x[1] not in TYPES:
            return False
        return all(writable(y) for y in x)
    return True


def renamed(x):
    """`make-it` under a name that does not start with `m`, which is how the models know a method."""
    if isinstance(x, (tuple, list)):
        return type(x)(renamed(y) for y in x)
    return 'give-it' if x == 'make-it' else x


def directed():
    import witnesses
    for group in (witnesses.WITNESSES, witnesses.PROBES, witnesses.LEGAL):
        for p in group.values():
            if not writable(p) or any(t not in TYPES for f in p[0] for _, t in f[1]):
                continue
            p = renamed(p)
            try:
                prog(p)
            except ValueError:
                continue                     # a statement or a value of some other word
            yield p


def main():
    words = ('tight', 'boxes', 'recursion', 'loops', 'tries', 'witnesses')
    args = [a for a in sys.argv[1:] if a not in words]
    search.TIGHT = 'tight' in sys.argv
    search.BOXES = 'boxes' in sys.argv
    search.RECURSION = 'recursion' in sys.argv
    search.LOOPS = 'loops' in sys.argv
    search.TRIES = 'tries' in sys.argv
    count = int(args[0]) if args else 1000
    seed = int(args[1]) if len(args) > 1 else 1
    regions.HOME = None
    rng = random.Random(seed)
    out = sys.stdout
    for p in directed() if 'witnesses' in sys.argv else (search.Gen(rng).program() for _ in range(count)):
        ok, ann = regions.check_B(p)
        safe = regions.is_safe(p, ann) if ok else regions.is_safe(p, {})
        plain = regions.is_safe(p, {})
        out.write('(case %s %s %s %s %s)\n' % (prog(p), 'true' if ok else 'false', ann_text(ann),
                                               'true' if safe else 'false', 'true' if plain else 'false'))


if __name__ == '__main__':
    main()
