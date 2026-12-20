"""The tutorial's MAP (a mock-up so far): the net laid out again with the nine lessons in it: lesson 9 is where the garden starts.

Starts from networkx's planar layout, which has no crossings, and only ever accepts a move that
keeps it that way. What it minimises: names overlapping names or dots, lines passing close to dots
or through names, lines much longer or shorter than the rest, and a trail that doesn't run upward.
Then it places every name as the page does, with everything revealed, and counts what is still wrong.

Crossings are allowed at a price (the third argument): forbidding them from the start made five lines
loop round the whole map. map-layout.json is seed 14, 1000 steps, price 100000, started (START=) from
the layout before it, which had 4 crossings (2026-12-20): no crossings, every name placed, no line
through a dot, 3 lines past a name, longest 191."""
import json, math, random, sys
import networkx as nx
sys.path.insert(0, 'C:/dev/Cufet/tools/curriculum-net')
from fullnet import TOPICS
import gen

D = 'C:/dev/Cufet/tools/curriculum-net/'
# ★ No place needs two others: whichever was done first, its line would point at a place that could not
# open yet. So one need comes before the other (the user, 2026-12-20):
#   Books needs Text, and Chases hangs off Books alone;
#   Authoring books (was "A book of your own") hangs off Modules alone. A book is a module that says
#   `and book`, and pulling one is a line the lesson can show. (A lesson in between, "Books inside
#   out", was tried and dropped: it only repeated Modules.)
TOPICS['books'] = ({'text'}, TOPICS['books'][1])
TOPICS['chase'] = ({'books'}, TOPICS['chase'][1])
TOPICS['own-book'] = ({'modules'}, TOPICS['own-book'][1])
gen.LABEL['own-book'] = 'Authoring books'
SEED = int(sys.argv[1]) if len(sys.argv) > 1 else 1
rnd = random.Random(SEED)
W, H = 1250, 900
LESSONS = ['Saying words', 'Numbers', 'Variables', 'Becomes', 'Choosing', 'Repeating', 'Series', 'Functions', 'Void']
trail = [f'lesson{i}' for i in range(1, 10)]
edges = [tuple(e) for e in json.load(open(D + 'best-net.json'))]
edges = [tuple('lesson9' if x == 'trunk' else x for x in e) for e in edges]
GONE = {frozenset(e) for e in [('lesson9', 'books'), ('text', 'chase'), ('books', 'own-book')]}
edges = [e for e in edges if frozenset(e) not in GONE] + [('text', 'books'), ('modules', 'own-book')]
edges += [(trail[i], trail[i + 1]) for i in range(8)]
# ★ A line means "finishing this can open that". These four could not: the far end needs something
# else first, and they were never the only way in (the user, 2026-12-20; five more like them are, so they stay).
MISLEADING = {frozenset(e) for e in [('kinds', 'channels'), ('foreign', 'cufet-source'), ('maps', 'sets'), ('processes', 'pipes')]}
edges = [e for e in edges if frozenset(e) not in MISLEADING]
# the net already had Modules–Authoring books, so it came in twice: keep each line once
edges = [e for i, e in enumerate(edges) if frozenset(e) not in {frozenset(f) for f in edges[:i]}]
# ★ every place is joined to each place it needs, so the map shows why one is not open yet
have = {frozenset(e) for e in edges}
edges += [(p, t) for t, (hard, _) in TOPICS.items() for p in sorted(hard) if frozenset((p, t)) not in have]
label = {t: gen.LABEL[t] for t in TOPICS} | {f'lesson{i + 1}': n for i, n in enumerate(LESSONS)}
nodes = list(label)
width = {t: len(label[t]) * 7.4 + 26 if label[t] else 0 for t in nodes}
istrail = {t: t.startswith('lesson') for t in nodes}

G = nx.Graph(); G.add_nodes_from(nodes); G.add_edges_from(edges)
assert nx.check_planarity(G)[0]
# A drawing with no crossings, whose OUTSIDE has the start of the trail on it: the trail comes in
# from beyond the garden. A stand-in "outside" is joined to lesson 1 and to as many places as stay
# planar, and taken away again, so its face is the biggest, and networkx makes the biggest the outer one.
from networkx.algorithms.planar_drawing import combinatorial_embedding_to_pos
G2 = G.copy(); G2.add_edge('OUT', 'lesson1')
order = sorted((t for t in nodes if not istrail[t]), key=lambda t: (G.degree(t), rnd.random()))
for t in order:
    G2.add_edge('OUT', t)
    if not nx.check_planarity(G2)[0]: G2.remove_edge('OUT', t)
emb = nx.check_planarity(G2)[1]; emb.remove_node('OUT')
pos = {k: [float(v[0]), float(v[1])] for k, v in combinatorial_embedding_to_pos(emb).items()}
print('the outside touches', G2.degree('OUT'), 'places')
best = None
for flip in range(8):
    def tf(p, f=flip):
        x, y = p
        if f & 1: x = -x
        if f & 2: y = -y
        if f & 4: x, y = y, x
        return x, y
    q = {k: tf(v) for k, v in pos.items()}
    score = (q['lesson1'][1] - q['lesson9'][1]) + (q['lesson1'][1] - sum(v[1] for v in q.values()) / len(q))
    if best is None or score > best[0]: best = (score, q)
pos = best[1]
xs = [p[0] for p in pos.values()]; ys = [p[1] for p in pos.values()]
pos = {k: [80 + (v[0] - min(xs)) / (max(xs) - min(xs)) * (W - 160), 60 + (v[1] - min(ys)) / (max(ys) - min(ys)) * (H - 120)] for k, v in pos.items()}

import os
if os.environ.get('START'):                 # or carry on from a layout already made
    pos = {k: list(v) for k, v in json.load(open(os.environ['START']))['pos'].items()}
    # a new place starts a little way out from the one it hangs off
    for t, (hard, _) in TOPICS.items():
        if t not in pos: p = pos[sorted(hard)[0]]; pos[t] = [p[0] + 40, p[1] - 50]

inc = {t: [e for e in edges if t in e] for t in nodes}

def orient(a, b, c): return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
def cross(p1, p2, p3, p4):
    d1, d2, d3, d4 = orient(p3, p4, p1), orient(p3, p4, p2), orient(p1, p2, p3), orient(p1, p2, p4)
    return ((d1 > 0) != (d2 > 0)) and ((d3 > 0) != (d4 > 0))
def segd(p, a, b):
    vx, vy = b[0] - a[0], b[1] - a[1]; L = vx * vx + vy * vy or 1e-9
    t = max(0, min(1, ((p[0] - a[0]) * vx + (p[1] - a[1]) * vy) / L))
    return math.hypot(p[0] - a[0] - t * vx, p[1] - a[1] - t * vy)

def crossings_of(t):
    n = 0
    for e in inc[t]:
        for f in edges:
            if set(e) & set(f): continue
            if cross(pos[e[0]], pos[e[1]], pos[f[0]], pos[f[1]]): n += 1
    return n

# a name sits above its dot (a lesson's, to its right), so the room a place needs is that box
def box(t, p=None):
    x, y = p or pos[t]
    if istrail[t]: return (x - 10, y - 13, x + 14 + width[t], y + 13)
    return (x - width[t] / 2, y - 36, x + width[t] / 2, y + 10)

def near_box(b, a, c):
    pts = [((b[0] + b[2]) / 2, (b[1] + b[3]) / 2)] + [(b[0] + (b[2] - b[0]) * f, (b[1] + b[3]) / 2) for f in (0.12, 0.88)]
    return min(segd(p, a, c) for p in pts)

def energy_of(t):
    x, y = pos[t]; e = 0.0
    bt = box(t)
    for u in nodes:
        if u == t: continue
        bu = box(u)
        ox = min(bt[2], bu[2]) - max(bt[0], bu[0]) + 14
        oy = min(bt[3], bu[3]) - max(bt[1], bu[1]) + 12
        if ox > 0 and oy > 0: e += ox * oy * 3
        d = math.hypot(x - pos[u][0], y - pos[u][1])
        if d < 120: e += (120 - d) ** 2 * 0.15
    for a, b in edges:                      # lines near dots and through names
        if t in (a, b):
            L = math.hypot(pos[a][0] - pos[b][0], pos[a][1] - pos[b][1])
            want = 62 if istrail[a] and istrail[b] else 115
            e += (L - want) ** 2 * (0.6 if istrail[a] and istrail[b] else 0.08)
            # ★ neighbours are near: a line much longer than the rest costs a great deal (the user: no lines jumping across)
            if L > 150: e += (L - 150) ** 2 * 1.2
            for u in nodes:
                if u in (a, b): continue
                d = segd(pos[u], pos[a], pos[b])
                if d < 34: e += (34 - d) ** 2 * 6
                dl = near_box(box(u), pos[a], pos[b])
                if dl < 16: e += (16 - dl) ** 2 * 10
        else:
            d = segd(pos[t], pos[a], pos[b])
            if d < 34: e += (34 - d) ** 2 * 6
            dl = near_box(bt, pos[a], pos[b])
            if dl < 16: e += (16 - dl) ** 2 * 10
    if istrail[t]:                          # the trail climbs, gently, from the bottom
        i = trail.index(t)
        if i < 8:
            up = pos[t][1] - pos[trail[i + 1]][1]
            if up < 45: e += (45 - up) ** 2 * 3
            e += (pos[t][0] - pos[trail[i + 1]][0]) ** 2 * 0.12
        if 0 < i < 8:                       # and bends gently: each lesson near the middle of its two
            mx = (pos[trail[i - 1]][0] + pos[trail[i + 1]][0]) / 2
            e += (pos[t][0] - mx) ** 2 * 0.4
        if i == 0: e += max(0, H - 60 - y) * 3
    else:
        # nothing in the garden lies below the start of the trail, which comes in from outside
        low = pos['lesson3'][1]
        if y > low: e += (y - low) ** 2 * 0.5
        low = pos['lesson5'][1]
        if y > low and abs(x - pos['lesson5'][0]) < 200: e += (y - low) * 3
    m = 40
    e += max(0, m - x) ** 2 * 5 + max(0, x - (W - m)) ** 2 * 5 + max(0, m + 40 - y) ** 2 * 5 + max(0, y - (H - 30)) ** 2 * 5
    return e

CROSS = float(sys.argv[3]) if len(sys.argv) > 3 else 4000
steps = int(sys.argv[2]) if len(sys.argv) > 2 else 2600
for it in range(steps):
    temp = 60 * (1 - it / steps) + 3
    for t in nodes:
        old = pos[t][:]
        e0 = energy_of(t); c0 = crossings_of(t) * CROSS
        pos[t] = [old[0] + rnd.gauss(0, temp), old[1] + rnd.gauss(0, temp)]
        # a crossing is allowed, at a high price: one is better than a line that loops round the map
        if energy_of(t) + crossings_of(t) * CROSS > e0 + c0: pos[t] = old

# ── check: every name placed as the page places them, all revealed ──
taken = [(pos[t][0] - 9, pos[t][1] - 9, pos[t][0] + 9, pos[t][1] + 9) for t in nodes]
placed = {}
def free(b): return not any(b[0] < o[2] + 4 and o[0] < b[2] + 4 and b[1] < o[3] + 3 and o[1] < b[3] + 3 for o in taken)
bad_place = 0
for t in nodes:
    x, y = pos[t]; w, h = width[t], 22
    tries = [(14, -h / 2), (-w - 14, -h / 2)] if istrail[t] else [(-w / 2, -34), (-w / 2, 12), (12, -h / 2), (-w - 12, -h / 2)]
    for dx, dy in tries:
        b = (x + dx, y + dy, x + dx + w, y + dy + h)
        if free(b): break
    else: bad_place += 1
    taken.append(b); placed[t] = b
through = sum(1 for (a, c) in edges for t in nodes if t not in (a, c) and segd(pos[t], pos[a], pos[c]) < 12)
cuts = 0
for (a, c) in edges:
    for t, b in placed.items():
        if t in (a, c): continue
        p, q = pos[a], pos[c]
        sides = [(b[0], b[1], b[2], b[1]), (b[0], b[3], b[2], b[3]), (b[0], b[1], b[0], b[3]), (b[2], b[1], b[2], b[3])]
        if any(cross(p, q, (s[0], s[1]), (s[2], s[3])) for s in sides): cuts += 1
total_cross = sum(crossings_of(t) for t in nodes) // 4   # each crossing is seen from all four ends
lens = [math.hypot(pos[a][0] - pos[b][0], pos[a][1] - pos[b][1]) for a, b in edges if not (istrail[a] and istrail[b])]
print(f'seed {SEED}: crossings {total_cross}, names that found no room {bad_place}, lines through dots {through}, lines through names {cuts}, line lengths {min(lens):.0f} to {max(lens):.0f}')
json.dump({'pos': {k: [round(v[0], 1), round(v[1], 1)] for k, v in pos.items()}, 'edges': edges, 'score': [total_cross, bad_place, through, cuts]}, open(f'lay-{SEED}.json', 'w'))
