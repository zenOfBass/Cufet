"""The runtime that forwards, operation by operation, checked exhaustively.

A model of the C runtime's arenas (CodeGenerator.Types.cs, `cufet_arena_*`; the series, map and
chase headers in CodeGenerator.Types.cs and CodeGenerator.Runtime.cs; the copies in
CodeGenerator.cs), written to follow the C line by line rather than the language. It tries every
sequence of operations up to a length, on one thread, and after each step checks the invariants
section 9 of SOUNDNESS.md proves:

  I1  every arena on the stack is live and forwards nowhere;
  I2  every arena that forwards (a stub) is live, and is one of the blocks of the arena at the end
      of its own chain;
  I3  every live header's chain, from its `home` through each `fwd`, meets no freed arena, and ends
      at the arena whose blocks hold the header;
  W1  so a buffer a header grows, or a value copied into its home, is allocated in the arena that
      holds the header.

Which headers the program can still reach is the checker's half (section 6, Lemma 1): here every
header not yet freed is taken to be reachable, which asks more. A header is grown, or copied into,
only through a chain that is not freed: following a freed one is reported, as the C would read
freed memory there.

    python arenas.py [length]            every sequence up to `length` steps (default 8)
    python arenas.py mutants [length]    each runtime change below must break an invariant

The mutants are runtimes that are not the one built, to show the check can tell:
  depth-only        a header remembers the stack depth it was made at, not its arena
  stub-freed        a merged arena is freed at once, not kept as a block of its parent
  no-follow         growing allocates in the header's `home` without following `fwd`
  here-is-top       a new header records the top arena even when the allocation went elsewhere
"""
import sys
from collections import deque

MUTANT = None
MAX_DEPTH = 3      # arenas on the stack at most
MAX_HEADERS = 3    # headers made at most


class Bad(Exception):
    pass


def fresh():
    # arenas: id -> [blocks (tuple), fwd (id or None), freed (bool)]
    # headers: id -> [home (arena id, or a depth under depth-only), freed (bool)]
    return {'stack': (0,), 'arenas': {0: [(), None, False]}, 'headers': {}, 'next': 1, 'nexth': 0,
            'override': None, 'home': None}


def copy(s):
    return {'stack': s['stack'], 'arenas': {k: list(v) for k, v in s['arenas'].items()},
            'headers': {k: list(v) for k, v in s['headers'].items()}, 'next': s['next'], 'nexth': s['nexth'],
            'override': s['override'], 'home': s['home']}


def follow(s, a):
    """`while (h->fwd) h = h->fwd;` -- each arena met must not be freed."""
    seen = 0
    while True:
        if s['arenas'][a][2]:
            raise Bad('a chain reached a freed arena')
        nxt = s['arenas'][a][1]
        if nxt is None or MUTANT == 'no-follow':
            return a
        a = nxt
        seen += 1
        if seen > 100:
            raise Bad('a chain that never ends')


def chain_end(s, a):
    """The true end of a chain, for the checks: the runtime's own walk is `follow`, which a mutant
    may change."""
    while True:
        if s['arenas'][a][2]:
            raise Bad('a chain reached a freed arena')
        if s['arenas'][a][1] is None:
            return a
        a = s['arenas'][a][1]


def here(s):
    """`cufet_arena_here`: the arena an allocation made now lands in."""
    if s['home'] is not None:
        return follow(s, s['home'])
    if s['override'] is not None:
        return s['stack'][s['override']]
    return s['stack'][-1]


def track(s, a, block):
    s['arenas'][a][0] = s['arenas'][a][0] + (block,)


def new_header(s):
    """`_new`: the header is allocated by `cufet_arena_alloc` and records `cufet_arena_here()`."""
    a = here(s)
    h = s['nexth']
    s['nexth'] += 1
    track(s, a, ('h', h))
    if MUTANT == 'depth-only':
        s['headers'][h] = [len(s['stack']) - 1 if s['override'] is None and s['home'] is None else
                           (s['override'] if s['override'] is not None else s['stack'].index(a) if a in s['stack'] else 0), False]
    elif MUTANT == 'here-is-top':
        s['headers'][h] = [s['stack'][-1], False]
    else:
        s['headers'][h] = [a, False]
    return h


def grow(s, h):
    """`cufet_arena_alloc_in(s->home, …)`: a new buffer, in the arena the chain ends at."""
    home = s['headers'][h][0]
    if MUTANT == 'depth-only':
        if home >= len(s['stack']):
            raise Bad('a header grew at a depth no longer on the stack')
        a = s['stack'][home]
    else:
        a = follow(s, home)
    holder = holder_of(s, ('h', h))
    if a != holder:
        raise Bad('W1: header %d grew in arena %d, but is held by arena %d' % (h, a, holder))
    track(s, a, ('buf', h))


def holder_of(s, block):
    for a, (blocks, _, freed) in s['arenas'].items():
        if block in blocks and not freed:
            return a
    return None


def push(s):
    a = s['next']
    s['next'] += 1
    s['arenas'][a] = [(), None, False]
    s['stack'] = s['stack'] + (a,)


def free_arena(s, a):
    blocks, _, _ = s['arenas'][a]
    for b in blocks:
        if b[0] == 'h':
            s['headers'][b[1]][1] = True
        elif b[0] == 'stub':
            free_arena(s, b[1])
    s['arenas'][a] = [(), s['arenas'][a][1], True]


def pop(s):
    a = s['stack'][-1]
    s['stack'] = s['stack'][:-1]
    free_arena(s, a)


def merge(s):
    """`cufet_arena_merge_down`."""
    if len(s['stack']) < 2:
        pop(s)
        return
    a, p = s['stack'][-1], s['stack'][-2]
    s['stack'] = s['stack'][:-1]
    s['arenas'][p][0] = s['arenas'][p][0] + s['arenas'][a][0]
    if MUTANT == 'stub-freed':
        s['arenas'][a] = [(), p, True]
        return
    s['arenas'][a] = [(), p, False]
    track(s, p, ('stub', a))


def live_headers(s):
    return [h for h, (_, freed) in s['headers'].items() if not freed]


def moves(s):
    """Every operation the runtime can do next, as (name, function)."""
    out = []
    if len(s['stack']) < MAX_DEPTH and s['override'] is None and s['home'] is None:
        out.append(('push', push))
    # A rabbit is left only with nothing redirected: an override or a home copy is in force only
    # while one store runs, and a store opens and closes rabbits in pairs (a call in its value).
    if len(s['stack']) > 1 and s['override'] is None and s['home'] is None:
        out.append(('pop', pop))
        out.append(('merge', merge))
    if s['nexth'] < MAX_HEADERS:
        out.append(('new', new_header))
    for h in live_headers(s):
        out.append(('grow %d' % h, lambda t, h=h: grow(t, h)))
    if s['override'] is None and s['home'] is None:
        for d in range(len(s['stack'])):
            def set_override(t, d=d):
                t['override'] = d
            out.append(('override %d' % d, set_override))
        for h in live_headers(s):
            if MUTANT == 'depth-only':
                continue
            def set_home(t, h=h):
                # `cchan_N_homecopy(v, (target)->home)`: the target is a live header
                t['home'] = t['headers'][h][0]
                follow(t, t['home'])
            out.append(('home of %d' % h, set_home))
    else:
        def clear(t):
            t['override'] = None
            t['home'] = None
        out.append(('end of store', clear))
    return out


def check(s):
    arenas = s['arenas']
    for a in s['stack']:
        if arenas[a][2] or arenas[a][1] is not None:
            raise Bad('I1: arena %d on the stack is freed or forwards' % a)
    for a, (blocks, fwd, freed) in arenas.items():
        if fwd is not None and not freed:
            end = chain_end(s, a)
            if ('stub', a) not in arenas[end][0]:
                raise Bad('I2: stub %d is not a block of %d, the end of its chain' % (a, end))
    if MUTANT == 'depth-only':
        return
    for h in live_headers(s):
        end = chain_end(s, s['headers'][h][0])
        if holder_of(s, ('h', h)) != end:
            raise Bad('I3: header %d is held by %s, but its chain ends at %d' % (h, holder_of(s, ('h', h)), end))


def key(s):
    """The state up to renaming: what can happen next depends on nothing else."""
    names = {}
    def n(a):
        if a not in names:
            names[a] = len(names)
        return names[a]
    for a in s['stack']:
        n(a)
    for a in sorted(s['arenas']):
        n(a)
    arenas = tuple(sorted((n(a), tuple(sorted((b[0], n(b[1]) if b[0] == 'stub' else b[1]) for b in v[0])),
                           None if v[1] is None else n(v[1]), v[2]) for a, v in s['arenas'].items()))
    heads = tuple(sorted((h, n(v[0]) if MUTANT != 'depth-only' else v[0], v[1]) for h, v in s['headers'].items()))
    return (tuple(n(a) for a in s['stack']), arenas, heads, s['nexth'], s['override'],
            None if s['home'] is None else n(s['home']))


def explore(length):
    start = fresh()
    seen = {key(start)}
    queue = deque([(start, ())])
    states = 0
    while queue:
        s, path = queue.popleft()
        states += 1
        if len(path) >= length:
            continue
        for name, op in moves(s):
            t = copy(s)
            try:
                op(t)
                check(t)
            except Bad as bad:
                return states, path + (name,), str(bad)
            k = key(t)
            if k not in seen:
                seen.add(k)
                queue.append((t, path + (name,)))
    return states, None, None


if __name__ == '__main__':
    args = sys.argv[1:]
    mutants = 'mutants' in args
    args = [a for a in args if a != 'mutants']
    length = int(args[0]) if args else 8
    if not mutants:
        states, path, why = explore(length)
        print('%d states, every sequence up to %d steps: %s' % (states, length, 'invariants hold' if path is None else
              'BROKEN after %s: %s' % (' / '.join(path), why)))
    else:
        for MUTANT in ('depth-only', 'stub-freed', 'no-follow', 'here-is-top'):
            states, path, why = explore(length)
            print('%-17s %s' % (MUTANT, 'NOT CAUGHT in %d states' % states if path is None else
                                'caught: %s -> %s' % (' / '.join(path), why)))
