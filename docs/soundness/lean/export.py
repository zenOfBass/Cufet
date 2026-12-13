"""Writes the model's programs, and the model's verdicts on them, for the Lean checker to compare.

    python export.py COUNT SEED [tight] > cases.txt

One case per line: `(case PROG OK ANN SAFE PLAIN)`, where OK is whether checker B accepts PROG,
ANN the store annotations it gives (`(sid ov)`, ov a depth or `n`), SAFE whether every run of PROG
with those annotations reaches no freed object, and PLAIN the same with none. Only the core
language, the search with no words: series of number and series of series, on the runtime of
0.29.0 (no `forward`).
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
    raise ValueError(k)


def body(b):
    return '(' + ' '.join(stmt(s) for s in b) + ')'


def stmt(s):
    k, sid = s[0], s[1]
    if k == 'def':
        return '(def %d %s %s %s)' % (sid, s[2], s[3], expr(s[4]))
    if k in ('set', 'ins', 'seti', 'insitem'):
        return '(%s %d %s %s)' % (k, sid, s[2], expr(s[3]))
    if k == 'rabbit':
        return '(rabbit %d %s)' % (sid, body(s[2]))
    if k == 'if':
        return '(if %d %s %s)' % (sid, body(s[2]), body(s[3]))
    if k == 'ret':
        return '(ret %d %s)' % (sid, expr(s[2]))
    if k == 'use':
        return '(use %d %s)' % (sid, s[2])
    if k == 'calls':
        return '(calls %d %s (%s))' % (sid, s[2], ' '.join(s[3]))
    raise ValueError(k)


def prog(p):
    funcs = []
    for name, params, ret, b in p[0]:
        funcs.append('(fn %s (%s) %s %s)' % (name, ' '.join('(%s %s)' % (x, t) for x, t in params),
                                             ret if ret else 'none', body(b)))
    return '(prog (%s) %s)' % (' '.join(funcs), body(p[1]))


def ann_text(ann):
    return '(' + ' '.join('(%d %s)' % (sid, 'n' if a['ov'] is None else a['ov'])
                          for sid, a in sorted(ann.items())) + ')'


def main():
    args = [a for a in sys.argv[1:] if a != 'tight']
    search.TIGHT = 'tight' in sys.argv
    count = int(args[0]) if args else 1000
    seed = int(args[1]) if len(args) > 1 else 1
    regions.HOME = None
    rng = random.Random(seed)
    out = sys.stdout
    for _ in range(count):
        p = search.Gen(rng).program()
        ok, ann = regions.check_B(p)
        safe = regions.is_safe(p, ann) if ok else regions.is_safe(p, {})
        plain = regions.is_safe(p, {})
        out.write('(case %s %s %s %s %s)\n' % (prog(p), 'true' if ok else 'false', ann_text(ann),
                                               'true' if safe else 'false', 'true' if plain else 'false'))


if __name__ == '__main__':
    main()
