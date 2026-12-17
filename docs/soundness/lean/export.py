"""Writes the model's programs, and the model's verdicts on them, for the Lean checker to compare.

    python export.py COUNT SEED [tight] [boxes] [recursion] [loops] [tries] [closures] [passing] [maps] [tasks] [text] [shapes] [mapshapes] [fnshapes] [exceptions] [forward] > cases.txt
    python export.py witnesses [closures] [passing] [maps] [tasks] [text] [shapes] [mapshapes] [fnshapes] [exceptions] [forward] > cases.txt

One case per line: `(case PROG OK ANN SAFE PLAIN)`, where OK is whether checker B accepts PROG,
ANN the store annotations it gives (`(sid ov)`, ov a depth or `n`, and where it copies a text, `(sid ov k)`
or `(sid ov home)`), SAFE whether every run of PROG
with those annotations reaches no freed object, and PLAIN the same with none. The core language,
the search with no words: series of number and series of series; with `boxes`, its objects too,
with `recursion` functions that call themselves, and with `loops` and `tries` While, For each, Stop,
Skip and Try, with `closures` function values, with `passing` failures passed off, with `maps`
maps from number to series of number, with `tasks` tasks, and with `text`, which needs `forward`, text
and series of text, with `shapes` nodes, with `maps` too pouches, and with `closures` too holders, for
`difftest`; with `mapshapes`, which brings `maps`, maps of maps, with `boxes` too maps of boxes, and
with `text` too maps keyed by text, with `fnshapes`, which needs `closures`, function values of other
shapes, and with `exceptions` raises, and Try with a handler for what it catches, for `diffteststage`. `witnesses`
writes the directed programs of `witnesses.py`, and of TEXT_KEYED here, that these words can write, which reach the rules
random programs do not. All run on the runtime of 0.29.0, or with `forward` on the one since, where a
series grows in its own arena: then a case begins `(home` in place of `(case`.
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
    if k == 'msg':
        return '(var %s)' % MESSAGES[-1]        # the innermost handler's, which names it
    if k == 'castg':
        return '(castg %s %s)' % (e[1], e[2])
    if k == 'newk':
        return '(newk %d)' % e[1]
    if k == 'entryt':
        return '(entryt %s %s %s)' % (e[1], expr(e[2]), expr(e[3]))
    if k == 'val':
        return '(var %s)' % e[1]               # a row's name is its value's, and its key has one beside it
    if k == 'keyof':
        return '(var %s_key)' % e[1]
    if k in ('newn', 'newp', 'newh'):
        return '(%s %s)' % (k, expr(e[1]))
    if k in ('kids', 'rows', 'act', 'itemk'):
        return '(%s %s)' % (k, e[1])
    if k == 'entryf':
        return '(entryf %s %d %s)' % (e[1], e[2], expr(e[3]))
    if k in ('field', 'inner') and len(e) == 2:
        return '(%s %s)' % (k, e[1])
    if k == 'entry':
        return '(entry %s %d %s)' % (e[1], e[2], expr(e[3]))
    if k == 'off':
        return '(off %s (%s))' % (e[1][1], ' '.join(e[1][2]))
    if k == 'orelse':
        return '(orelse %s (%s) %s)' % (e[1][1], ' '.join(e[1][2]), expr(e[2]))
    raise ValueError(e)


# The type of each name in scope: what a function with no name captures is written with its type.
SCOPE = {}
MESSAGES = []


def body(b, given=()):
    saved = dict(SCOPE)
    SCOPE.update(given)
    out = '(' + ' '.join(stmt(s) for s in b) + ')'
    SCOPE.clear()
    SCOPE.update(saved)
    return out


def lam(e):
    """What a function with no name captures, with types, and its body."""
    caps = [(c, SCOPE[c]) for c in e[2]]
    if not regions.FNSHAPES and (any(t in ('F', 'G') for _, t in caps) or "('lam'" in repr(e[3])):
        raise ValueError(e)                  # a captured function value, or one inside another: `fnshapes`
    saved = dict(SCOPE)
    SCOPE.clear()
    inner = body(e[3], [('q', 'SS')] + caps)
    SCOPE.update(saved)
    return '(%s) %s' % (' '.join('(%s %s)' % c for c in caps), inner)


def stmt(s):
    k, sid = s[0], s[1]
    if k in ('ins', 'seti') and SCOPE.get(s[2]) == 'SX' or k == 'set' and SCOPE.get(s[2]) == 'X':
        return '(%sx %d %s %s)' % (k, sid, s[2], expr(s[3]))     # a text's store is a statement of its own
    if k == 'def' and s[4][0] == 'lam' and (len(s[4]) == 4 or regions.FNSHAPES):
        out = '(deflam %d %s %s)' % (sid, s[2], lam(s[4]))
        SCOPE[s[2]] = s[3]
        return out
    if k == 'ret' and s[2][0] == 'lam' and len(s[2]) == 4:
        return '(retlam %d %s)' % (sid, lam(s[2]))
    if k == 'callf':
        return '(callf %d %s %s)' % (sid, s[2], s[3])
    if k == 'calla':
        return '(calla %d %s %s)' % (sid, s[2], s[3])
    if k in ('setkids', 'setrows', 'setact', 'insk'):
        return '(%s %d %s %s)' % (k, sid, s[2], expr(s[3]))
    if k == 'eachm':
        T = SCOPE.get(s[3])
        given = [(s[2], regions.ELEM.get(T))]
        if T == 'MT':
            return '(eacht %d %s %s_key %s %s)' % (sid, s[2], s[2], s[3], body(s[4], given + [(s[2] + '_key', 'X')]))
        return '(eachm %d %s %s %s)' % (sid, s[2], s[3], body(s[4], given))
    if k == 'useg':
        return '(useg %d %s)' % (sid, s[2])
    if k == 'raise':
        return '(raise %d)' % sid
    if k == 'tryx':
        tried = body(s[2])
        MESSAGES.append('_message%d' % sid)
        out = '(tryx %d %s %s %s %s)' % (sid, MESSAGES[-1], tried, body(s[3], [(MESSAGES[-1], 'X')]), 'true' if s[4] else 'false')
        MESSAGES.pop()
        return out
    if k == 'putt':
        return '(putt %d %s %s %s)' % (sid, s[2], expr(s[3]), expr(s[4]))
    if k == 'remk':
        return '(remt %d %s %s)' % (sid, s[2], expr(s[3])) if isinstance(s[3], tuple) else '(remk %d %s %d)' % (sid, s[2], s[3])
    if k == 'putf':
        return '(putf %d %s %d %s)' % (sid, s[2], s[3], expr(s[4]))
    if k in ('usef', 'usefs', 'useh'):
        return '(%s %d %s)' % (k, sid, s[2])
    if k == 'def':
        SCOPE[s[2]] = s[3]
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
        return '(each %d %s %s %s)' % (sid, s[2], s[3], body(s[4], [(s[2], regions.ELEM.get(SCOPE.get(s[3])))]))
    if k == 'task':
        inner = body(list(s[3]) + [('def', sid, '_given', s[5], s[4])])
        SCOPE[s[6]] = s[5]
        return '(task %d %s %s %s)' % (sid, inner, s[6], s[5])
    if k == 'put':
        return '(put %d %s %d %s)' % (sid, s[2], s[3], expr(s[4]))
    if k == 'calls' and len(s) == 5:
        return '(callsoff %d %s (%s))' % (sid, s[2], ' '.join(s[3]))
    if k in ('stop', 'skip', 'fail', 'failoff'):
        return '(%s %d)' % (k, sid)
    if k == 'try':
        return '(try %d %s %s)' % (sid, body(s[2]), body(s[3]))
    raise ValueError(s)


def prog(p):
    funcs = []
    for name, params, ret, b in p[0]:
        funcs.append('(fn %s (%s) %s %s)' % (name, ' '.join('(%s %s)' % (x, t) for x, t in params),
                                             ret if ret else 'none', body(b, params)))
    return '(prog (%s) %s)' % (' '.join(funcs), body(p[1]))


def ann_text(ann):
    def one(sid, a):
        ov = 'n' if a['ov'] is None else a['ov']
        to = a.get('copy') if a.get('copy') is not None else a.get('kcopy')     # a text's, or a text key's
        return '(%d %s)' % (sid, ov) if to is None else '(%d %s %s)' % (sid, ov, to)
    return '(' + ' '.join(one(sid, a) for sid, a in sorted(ann.items())) + ')'


TYPES = ('S', 'SS', 'B', 'SB', 'C')     # and with `closures`, F and SF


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


def rabbit_map(keep, value, *body):
    """`keep` outside a rabbit, and in it a map keyed by text with one entry, and `body`."""
    return ([], [('def', 1, 'keep', keep, value), ('rabbit', 2, [
        ('def', 3, 'm', 'MT', ('new', 'MT')), ('putt', 4, 'm', ('newk', 1), ('new', 'S')), *body]), ('use', 9, 'keep')])


# The rules of a map keyed by text that random programs do not reach: an entry of a map made in a
# rabbit, read by its key or as a loop's row, and its row's key, each given to a name outside (B31, B40);
# and a key made in a rabbit, put into a map outside (B41).
TEXT_KEYED = {
    'entry': rabbit_map('S', ('new', 'S'), ('set', 5, 'keep', ('entryt', 'm', ('newk', 1), ('var', 'keep')))),
    'row': rabbit_map('S', ('new', 'S'), ('eachm', 5, 'r', 'm', [('set', 6, 'keep', ('val', 'r'))])),
    'key': rabbit_map('X', ('newk', 3), ('eachm', 5, 'r', 'm', [('set', 6, 'keep', ('keyof', 'r'))])),
    'put': ([], [('def', 1, 'out', 'S', ('new', 'S')), ('def', 2, 'm', 'MT', ('new', 'MT')), ('rabbit', 3, [
        ('putt', 4, 'm', ('newk', 1), ('entryt', 'm', ('newk', 2), ('var', 'out')))]), ('use', 5, 'm')]),
}


def directed():
    import witnesses
    for group in (witnesses.WITNESSES, witnesses.PROBES, witnesses.LEGAL, witnesses.RACES, TEXT_KEYED):
        for p in group.values():
            if not writable(p) or any(t not in TYPES for f in p[0] for _, t in f[1]):
                continue
            p = renamed(p)
            try:
                prog(p)
            except (ValueError, KeyError):
                continue                     # a statement or a value of some other word
            yield p


def main():
    global TYPES
    words = ('tight', 'boxes', 'recursion', 'loops', 'tries', 'closures', 'passing', 'maps', 'tasks', 'text', 'shapes', 'mapshapes', 'fnshapes', 'exceptions', 'forward', 'witnesses')
    args = [a for a in sys.argv[1:] if a not in words]
    search.TIGHT = 'tight' in sys.argv
    search.BOXES = 'boxes' in sys.argv
    search.RECURSION = 'recursion' in sys.argv
    search.LOOPS = 'loops' in sys.argv
    search.TRIES = 'tries' in sys.argv
    count = int(args[0]) if args else 1000
    seed = int(args[1]) if len(args) > 1 else 1
    regions.HOME = 'forward' if 'forward' in sys.argv else None
    if 'text' in sys.argv:
        assert 'forward' in sys.argv, 'text is modelled on the runtime that forwards: add `forward`'
        search.TEXT = True
        TYPES += ('X', 'SX')
    if 'mapshapes' in sys.argv:
        regions.MAPSHAPES = search.MAPSHAPES = search.MAPS = True
        TYPES += ('MS', 'MM', 'MB', 'MT')
    if 'shapes' in sys.argv:
        regions.SHAPES = search.SHAPES = True
        TYPES += ('T', 'ST', 'P', 'H')
    if 'tasks' in sys.argv:
        search.TASKS = True
    if 'maps' in sys.argv:
        search.MAPS = True
        TYPES += ('MS',)
    if 'passing' in sys.argv:
        search.PASSING = search.TRIES = True
    if 'closures' in sys.argv:
        search.CLOSURES = True
        TYPES += ('F', 'SF')
    if 'exceptions' in sys.argv:
        regions.EXCEPTIONS = search.EXCEPTIONS = True
    if 'fnshapes' in sys.argv:
        assert 'closures' in sys.argv, 'fnshapes needs closures'
        regions.FNSHAPES = search.FNSHAPES = True
        TYPES += ('G',)
    rng = random.Random(seed)
    out = sys.stdout
    for p in directed() if 'witnesses' in sys.argv else (search.Gen(rng).program() for _ in range(count)):
        try:
            text = prog(p)
        except ValueError:
            continue
        ok, ann = regions.check_B(p)
        safe = regions.is_safe(p, ann) if ok else regions.is_safe(p, {})
        plain = regions.is_safe(p, {})
        out.write('(%s %s %s %s %s %s)\n' % ('home' if regions.HOME else 'case', text, 'true' if ok else 'false', ann_text(ann),
                                               'true' if safe else 'false', 'true' if plain else 'false'))


if __name__ == '__main__':
    main()
