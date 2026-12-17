"""Directed programs: one per rule of checker B that random search is unlikely to hit.
Each must be REFUSED by checker B, and ACCEPTED-and-unsafe once its rule is removed."""
import regions
from regions import check_A, check_B, is_safe, show

n = iter(range(1, 1000))
S, SS = 'S', 'SS'

WITNESSES = {
    'item-keeps-exact': ([], [
        ('def', next(n), 'a', S, ('new', S)),
        ('rabbit', next(n), [
            ('def', next(n), 'x', SS, ('new', SS)),
            ('ins', next(n), 'x', ('var', 'a')),
            ('def', next(n), 'y', S, ('item', 'x')),
            ('ins', next(n), 'y', ('num',)),
        ]),
        ('use', next(n), 'a'),
    ]),
    'below-as-same': ([('f', [('p', SS)], None, [
        ('def', next(n), 'y', S, ('item', 'p')),
        ('ins', next(n), 'y', ('num',)),
    ])], [
        ('def', next(n), 'a', S, ('new', S)),
        ('rabbit', next(n), [
            ('def', next(n), 'x', SS, ('new', SS)),
            ('ins', next(n), 'x', ('var', 'a')),
            ('calls', next(n), 'f', ['x']),
        ]),
        ('use', next(n), 'a'),
    ]),
    'join-takes-left': ([], [
        ('def', next(n), 'a', S, ('new', S)),
        ('rabbit', next(n), [
            ('def', next(n), 'y', S, ('new', S)),
            ('if', next(n), [('use', next(n), 'y')], [('set', next(n), 'y', ('var', 'a'))]),
            ('ins', next(n), 'y', ('num',)),
        ]),
        ('use', next(n), 'a'),
    ]),
}
# A method that sets `one`'s field gives the caller's box a series made at the caller's depth. A
# caller still believing the box's old region lets it be stored outward, and it dangles at `Done.`.
WITNESSES['receiver-keeps-region'] = ([('m0', [('one', 'B')], None, [
    ('setf', next(n), 'one', ('new', S)),
])], [
    ('def', next(n), 'outer', 'B', ('newbox', ('new', S))),
    ('rabbit', next(n), [
        ('def', next(n), 'inner', 'B', ('var', 'outer')),
        ('callm', next(n), 'm0', ['inner']),
        ('set', next(n), 'outer', ('var', 'inner')),
    ]),
    ('use', next(n), 'outer'),
])
# With two series fields, setting one leaves the other: a box made in a rabbit, one field set to a
# series from outside, then the box stored outward, still leads into the rabbit through `spare`.
# Run with regions.SPARE: the box has a second field.
WITNESSES['field-replaces'] = ([], [
    ('def', next(n), 'outer', 'B', ('newbox', ('new', S), ('new', S))),
    ('rabbit', next(n), [
        ('def', next(n), 'inner', 'B', ('newbox', ('new', S), ('new', S))),
        ('setf', next(n), 'inner', ('field', 'outer')),
        ('set', next(n), 'outer', ('var', 'inner')),
    ]),
    ('use', next(n), 'outer'),
])
# A loop's second turn starts where its first ended: `w` is the outer series on the first turn and a
# series of the rabbit's on the second, which the second turn stores outward.
WITNESSES['loop-one-pass'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('var', 'v')),
        ('loop', next(n), [
            ('ins', next(n), 'keep', ('var', 'w')),
            ('set', next(n), 'w', ('new', S)),
        ]),
    ]),
    ('use', next(n), 'keep'),
])
# A `Stop` leaves the loop with what the name held at that moment, whatever the rest of the turn does.
WITNESSES['stop-not-joined'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('var', 'v')),
        ('loop', next(n), [
            ('if', next(n), [('set', next(n), 'w', ('new', S)), ('stop', next(n))], [('use', next(n), 'w')]),
            ('set', next(n), 'w', ('var', 'v')),
        ]),
        ('ins', next(n), 'keep', ('var', 'w')),
    ]),
    ('use', next(n), 'keep'),
])
# A `Skip` starts the next turn with what the name held at that moment, whatever the rest of the turn does.
WITNESSES['skip-not-joined'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('var', 'v')),
        ('loop', next(n), [
            ('ins', next(n), 'keep', ('var', 'w')),
            ('if', next(n), [('set', next(n), 'w', ('new', S)), ('skip', next(n))], [('use', next(n), 'w')]),
            ('set', next(n), 'w', ('var', 'v')),
        ]),
    ]),
    ('use', next(n), 'keep'),
])
# A failure reaches the handler with what the name held where it failed, not before the Try.
WITNESSES['fail-not-joined'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('var', 'v')),
        ('try', next(n), [
            ('set', next(n), 'w', ('new', S)),
            ('fail', next(n)),
            ('set', next(n), 'w', ('var', 'v')),
        ], [
            ('ins', next(n), 'keep', ('var', 'w')),
        ]),
    ]),
    ('use', next(n), 'keep'),
])
# A function that stores into its second parameter only through calling itself with the two swapped:
# its summary says so only on the second pass.
WITNESSES['recursion-one-pass'] = ([('f0', [('p0', SS), ('p1', SS)], None, [
    ('ins', next(n), 'p0', ('new', S)),
    ('if', next(n), [('calls', next(n), 'f0', ['p1', 'p0'])], [('use', next(n), 'p0')]),
])], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('rabbit', next(n), [
        ('def', next(n), 'mine', SS, ('new', SS)),
        ('calls', next(n), 'f0', ['mine', 'keep']),
    ]),
    ('use', next(n), 'keep'),
])
# A For each name is an element: an outer series put into a rabbit's series of series is shallower
# than it, and growing it as though it lived in the rabbit sends its buffer there. On the runtime
# where a series grows at home this cannot happen, as for `item-keeps-exact`.
WITNESSES['row-exact'] = ([], [
    ('def', next(n), 'a', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'x', SS, ('new', SS)),
        ('ins', next(n), 'x', ('var', 'a')),
        ('each', next(n), 'r', 'x', [('ins', next(n), 'r', ('num',))]),
    ]),
    ('use', next(n), 'a'),
])
# Function values, on the runtime that forwards. `g` stores a series made where it is cast into
# `keep`, which it captured: cast anywhere deeper than `keep`, what it stores dangles at `Done.`.
STORER = ('lam', next(n), ('keep',), [('ins', next(n), 'keep', ('new', S))])
# A function handed back by `pick` is `p` or one that stores into what it is given; that one captures
# nothing, so it is nowhere and the result's region is `p`'s alone. Taken to be the argument, which
# stores nothing, it is cast in a rabbit on a series from outside, and leaves one made there in it.
WITNESSES['result-function-known'] = ([('pick', [('p', 'F')], 'F', [
    ('def', next(n), 'g', 'F', ('var', 'p')),
    ('def', next(n), 'h', 'F', ('lam', next(n), (), [('ins', next(n), 'q', ('new', S))])),
    ('if', next(n), [('set', next(n), 'g', ('var', 'h'))], [('use', next(n), 'g')]),
    ('ret', next(n), ('var', 'g')),
])], [
    ('def', next(n), 'outer', SS, ('new', SS)),
    ('def', next(n), 'idle', 'F', ('lam', next(n), (), [('use', next(n), 'q')])),
    ('def', next(n), 'r', 'F', ('call', 'pick', ['idle'])),
    ('rabbit', next(n), [('callf', next(n), 'r', 'outer')]),
    ('use', next(n), 'outer'),
])

FORWARD = {'result-function-known', 'storer-kept', 'handover-deep-unchecked', 'handover-captures-unchecked'}

# A function that may fail, and passes the failure off before doing anything.
FAILS = ('h0', [], None, [('failoff', next(n))])
# The same, but given a series it hands back when it does not fail.
FAILS_OR_GIVES_BACK = ('h0', [('p', S)], S, [('failoff', next(n)), ('ret', next(n), ('var', 'p'))])

# fail-not-joined again, with the failure coming out of a call rather than at `Cast failing`.
WITNESSES['call-not-a-fail-point'] = ([FAILS], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('var', 'v')),
        ('try', next(n), [
            ('set', next(n), 'w', ('new', S)),
            ('calls', next(n), 'h0', []),
            ('set', next(n), 'w', ('var', 'v')),
        ], [
            ('ins', next(n), 'keep', ('var', 'w')),
        ]),
    ]),
    ('use', next(n), 'keep'),
])
# `but on failure` gives the call's value or the default: here the one is outside, the other made here.
WITNESSES['fallback-not-joined'] = ([FAILS_OR_GIVES_BACK], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('orelse', ('call', 'h0', ['v']), ('new', S))),
        ('ins', next(n), 'keep', ('var', 'w')),
    ]),
    ('use', next(n), 'keep'),
])
# Kept in a series of functions, where nothing follows it, then cast from there inside a rabbit.
WITNESSES['storer-kept'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'fs', 'SF', ('new', 'SF')),
    ('def', next(n), 'g', 'F', STORER),
    ('ins', next(n), 'fs', ('var', 'g')),
    ('rabbit', next(n), [('usefs', next(n), 'fs')]),
    ('use', next(n), 'keep'),
])
# Handed to a function that casts it inside a rabbit of its own.
WITNESSES['handover-deep-unchecked'] = ([('f0', [('p0', 'F')], None, [
    ('rabbit', next(n), [('usef', next(n), 'p0')]),
])], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'g', 'F', STORER),
    ('calls', next(n), 'f0', ['g']),
    ('use', next(n), 'keep'),
])
# Handed over inside a rabbit, to a function that casts it at its top: that is the rabbit's depth.
WITNESSES['handover-captures-unchecked'] = ([('f0', [('p0', 'F')], None, [
    ('usef', next(n), 'p0'),
])], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'g', 'F', STORER),
    ('rabbit', next(n), [('calls', next(n), 'f0', ['g'])]),
    ('use', next(n), 'keep'),
])
# storing into an element is the same program as believing the element's level: the element
# is lower than the series it was read from, and its growth is sent to the wrong arena
WITNESSES['store-into-anything'] = WITNESSES['item-keeps-exact']

# The probes of docs/soundness/probes that the core language can express. Each must be ACCEPTED
# by checker A and unsafe (the model agrees with the real compiler). Checker B must either REFUSE
# it or accept it and run it safely.
PROBES = {
    'grow-1-outer-value-into-outer-series': ([], [
        ('def', next(n), 'first', S, ('new', S)),
        ('def', next(n), 'keeper', SS, ('new', SS)),
        ('rabbit', next(n), [('ins', next(n), 'keeper', ('var', 'first'))]),
        ('use', next(n), 'keeper'),
    ]),
    'alias-1-append-through-a-second-name': ([], [
        ('def', next(n), 'totals', S, ('new', S)),
        ('rabbit', next(n), [
            ('def', next(n), 'alias', S, ('var', 'totals')),
            ('ins', next(n), 'alias', ('num',)),
        ]),
        ('use', next(n), 'totals'),
    ]),
    'alias-2-store-through-a-second-name': ([], [
        ('def', next(n), 'keeper', SS, ('new', SS)),
        ('ins', next(n), 'keeper', ('new', S)),
        ('rabbit', next(n), [
            ('def', next(n), 'alias', SS, ('var', 'keeper')),
            ('def', next(n), 'inner', S, ('new', S)),
            ('seti', next(n), 'alias', ('var', 'inner')),
        ]),
        ('use', next(n), 'keeper'),
    ]),
    'element-2-grow-an-item': ([], [
        ('def', next(n), 'first', S, ('new', S)),
        ('rabbit', next(n), [
            ('def', next(n), 'table', SS, ('new', SS)),
            ('ins', next(n), 'table', ('var', 'first')),
            ('insitem', next(n), 'table', ('num',)),
        ]),
        ('use', next(n), 'first'),
    ]),
    'param-1-helper-appends-numbers': ([('add-some', [('bag', S)], None, [
        ('ins', next(n), 'bag', ('num',)),
    ])], [
        ('def', next(n), 'totals', S, ('new', S)),
        ('rabbit', next(n), [('calls', next(n), 'add-some', ['totals'])]),
        ('use', next(n), 'totals'),
    ]),
    'param-2-helper-stores-what-it-made': ([('push-into', [('bag', SS)], None, [
        ('def', next(n), 'fresh', S, ('new', S)),
        ('ins', next(n), 'bag', ('var', 'fresh')),
    ])], [
        ('def', next(n), 'keeper', SS, ('new', SS)),
        ('rabbit', next(n), [('calls', next(n), 'push-into', ['keeper'])]),
        ('use', next(n), 'keeper'),
    ]),
    'result-1-fresh-series-from-a-call': ([('make-it', [], S, [
        ('ret', next(n), ('new', S)),
    ])], [
        ('def', next(n), 'outer', S, ('new', S)),
        ('rabbit', next(n), [('set', next(n), 'outer', ('call', 'make-it', []))]),
        ('use', next(n), 'outer'),
    ]),
    'result-3-parameter-wrapped-in-a-series': ([('wrap', [('s', S)], SS, [
        ('def', next(n), 'result', SS, ('new', SS)),
        ('ins', next(n), 'result', ('var', 's')),
        ('ret', next(n), ('var', 'result')),
    ])], [
        ('def', next(n), 'outer', SS, ('new', SS)),
        ('rabbit', next(n), [
            ('def', next(n), 'inner', S, ('new', S)),
            ('set', next(n), 'outer', ('call', 'wrap', ['inner'])),
        ]),
        ('use', next(n), 'outer'),
    ]),
}

# The same programs moved to where they are safe: B must ACCEPT these, so its refusals above are
# about the rabbit and not about the shape of the code.
LEGAL = {
    'helper appends, called at the depth of its argument': (PROBES['param-1-helper-appends-numbers'][0], [
        ('def', next(n), 'totals', S, ('new', S)),
        ('calls', next(n), 'add-some', ['totals']),
        ('rabbit', next(n), [
            ('def', next(n), 'local', S, ('new', S)),
            ('calls', next(n), 'add-some', ['local']),
            ('use', next(n), 'local'),
        ]),
        ('use', next(n), 'totals'),
    ]),
    'helper stores what it made, called at the depth of its argument': (
        PROBES['param-2-helper-stores-what-it-made'][0], [
        ('def', next(n), 'keeper', SS, ('new', SS)),
        ('calls', next(n), 'push-into', ['keeper']),
        ('use', next(n), 'keeper'),
    ]),
    'an outer series grown inside a rabbit': ([], [
        ('def', next(n), 'totals', S, ('new', S)),
        ('rabbit', next(n), [('ins', next(n), 'totals', ('num',))]),
        ('use', next(n), 'totals'),
    ]),
    'an outer value stored in an outer series inside a rabbit': PROBES['grow-1-outer-value-into-outer-series'],
    'a fresh result kept at the depth of the call': (PROBES['result-1-fresh-series-from-a-call'][0], [
        ('rabbit', next(n), [
            ('def', next(n), 'mine', S, ('call', 'make-it', [])),
            ('ins', next(n), 'mine', ('num',)),
            ('use', next(n), 'mine'),
        ]),
    ]),
    'a function returning its parameter, result kept outside': ([('same', [('s', S)], S, [
        ('ret', next(n), ('var', 's')),
    ])], [
        ('def', next(n), 'outer', S, ('new', S)),
        ('def', next(n), 'other', S, ('new', S)),
        ('rabbit', next(n), [
            ('set', next(n), 'outer', ('call', 'same', ['other'])),
            ('ins', next(n), 'outer', ('num',)),
        ]),
        ('use', next(n), 'outer'),
    ]),
}
# The function that stores into what it captured, cast and handed over at the depth of `keep`.
LEGAL['a function storing into what it captured, cast beside it'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'g', 'F', STORER),
    ('usef', next(n), 'g'),
    ('use', next(n), 'keep'),
])
LEGAL['the same function handed to one that casts it at its top'] = (
    WITNESSES['handover-captures-unchecked'][0], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'g', 'F', STORER),
    ('calls', next(n), 'f0', ['g']),
    ('use', next(n), 'keep'),
])
LEGAL['a function capturing nothing, made in a rabbit and kept outside'] = ([], [
    ('def', next(n), 'fs', 'SF', ('new', 'SF')),
    ('rabbit', next(n), [
        ('def', next(n), 'g', 'F', ('lam', next(n), (), [('ins', next(n), 'q', ('new', S))])),
        ('ins', next(n), 'fs', ('var', 'g')),
    ]),
    ('usefs', next(n), 'fs'),
])
# A map made in the rabbit holds a series from outside; its entry, grown, grows that series where the
# allocator points: in the rabbit, on the runtime of 0.29.0. Not on the one that forwards.
WITNESSES['entry-keeps-exact'] = ([], [
    ('def', next(n), 'outer', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'm', 'MS', ('new', 'MS')),
        ('put', next(n), 'm', 1, ('var', 'outer')),
        ('def', next(n), 'x', S, ('entry', 'm', 1, ('new', S))),
        ('ins', next(n), 'x', ('num',)),
    ]),
    ('use', next(n), 'outer'),
])
# The entry or the default: here the entry is from outside and the default made in the rabbit.
WITNESSES['entry-default-not-joined'] = ([], [
    ('def', next(n), 'keep', 'MS', ('new', 'MS')),
    ('def', next(n), 'outer', S, ('new', S)),
    ('put', next(n), 'keep', 1, ('var', 'outer')),
    ('rabbit', next(n), [
        ('def', next(n), 'x', S, ('entry', 'keep', 2, ('new', S))),
        ('put', next(n), 'keep', 1, ('var', 'x')),
    ]),
    ('use', next(n), 'keep'),
])
LEGAL['a map made in a rabbit, filled and read there'] = ([], [
    ('def', next(n), 'outer', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'm', 'MS', ('new', 'MS')),
        ('put', next(n), 'm', 1, ('new', S)),
        ('put', next(n), 'm', 2, ('var', 'outer')),
        ('put', next(n), 'm', 1, ('new', S)),
        ('def', next(n), 'x', S, ('entry', 'm', 1, ('new', S))),
        ('use', next(n), 'x'),
        ('use', next(n), 'm'),
    ]),
    ('use', next(n), 'outer'),
])
LEGAL['a map from outside given what lives outside, inside a rabbit'] = ([], [
    ('def', next(n), 'keep', 'MS', ('new', 'MS')),
    ('def', next(n), 'outer', S, ('new', S)),
    ('rabbit', next(n), [
        ('put', next(n), 'keep', 1, ('var', 'outer')),
        ('put', next(n), 'keep', 2, ('entry', 'keep', 1, ('var', 'outer'))),
        ('ins', next(n), 'outer', ('num',)),
    ]),
    ('use', next(n), 'keep'),
])

# A task casts a function it captured, which stores what it makes (in the task's arena) into what
# that function captured (outside it): gone when the task ends.
WITNESSES['task-casts-storer'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'g', 'F', ('lam', next(n), ('keep',), [('ins', next(n), 'keep', ('new', S))])),
    ('rabbit', next(n), [
        ('task', next(n), 'tk', [('usef', next(n), 'g')], ('new', S), S, 'got', 'await'),
        ('use', next(n), 'got'),
    ]),
    ('use', next(n), 'keep'),
])
# The same, the function handed to one that casts it.
CASTER = ('run-it', [('p', 'F')], None, [('usef', next(n), 'p')])
WITNESSES['task-hands-storer'] = ([CASTER], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'g', 'F', ('lam', next(n), ('keep',), [('ins', next(n), 'keep', ('new', S))])),
    ('rabbit', next(n), [
        ('task', next(n), 'tk', [('calls', next(n), 'run-it', ['g'])], ('new', S), S, 'got', 'await'),
        ('use', next(n), 'got'),
    ]),
    ('use', next(n), 'keep'),
])
# And a function handed in, kept in a series and cast from there, where nothing follows it.
WITNESSES['task-keeps-parameter'] = ([('work', [('p', 'F')], None, [('rabbit', next(n), [
    ('task', next(n), 'tk', [
        ('def', next(n), 'fs', 'SF', ('new', 'SF')),
        ('ins', next(n), 'fs', ('var', 'p')),
        ('each', next(n), 'r', 'fs', [('usef', next(n), 'r')]),
    ], ('new', S), S, 'got', 'await'),
    ('use', next(n), 'got'),
])])], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'g', 'F', ('lam', next(n), ('keep',), [('ins', next(n), 'keep', ('new', S))])),
    ('calls', next(n), 'work', ['g']),
    ('use', next(n), 'keep'),
])
# What a task gives back is received into the rabbit's arena: not to be kept outside it.
WITNESSES['awaited-at-zero'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('rabbit', next(n), [
        ('task', next(n), 'tk', [], ('new', S), S, 'got', 'channel'),
        ('ins', next(n), 'keep', ('var', 'got')),
    ]),
    ('use', next(n), 'keep'),
])
FORWARD |= {'task-casts-storer', 'task-hands-storer', 'task-keeps-parameter'}
LEGAL['a task that reads what it captured and gives a series back'] = ([], [
    ('def', next(n), 'outer', S, ('new', S)),
    ('def', next(n), 'rows', SS, ('new', SS)),
    ('ins', next(n), 'rows', ('var', 'outer')),
    ('rabbit', next(n), [
        ('def', next(n), 'mine', SS, ('new', SS)),
        ('task', next(n), 'tk', [
            ('def', next(n), 'acc', SS, ('new', SS)),
            ('ins', next(n), 'acc', ('item', 'rows')),
            ('ins', next(n), 'acc', ('new', S)),
            ('use', next(n), 'outer'),
        ], ('var', 'acc'), SS, 'got', 'await'),
        ('ins', next(n), 'mine', ('item', 'got')),
        ('use', next(n), 'mine'),
    ]),
    ('use', next(n), 'rows'),
])

# Text is never refused: each kept further out than it was made is copied there (B35, B36).
LEGAL['a text kept outside its rabbit, by a name, a series and a loop'] = ([], [
    ('def', next(n), 'kept', 'SX', ('new', 'SX')),
    ('def', next(n), 'last', 'X', ('new', 'X')),
    ('rabbit', next(n), [
        ('def', next(n), 'found', 'SX', ('new', 'SX')),
        ('ins', next(n), 'found', ('new', 'X')),
        ('each', next(n), 'row', 'found', [
            ('ins', next(n), 'kept', ('var', 'row')),
            ('set', next(n), 'last', ('var', 'row')),
            ('seti', next(n), 'kept', ('var', 'last')),
        ]),
    ]),
    ('use', next(n), 'kept'),
    ('use', next(n), 'last'),
])
FORWARD |= {'a text kept outside its rabbit, by a name, a series and a loop'}

# A node may be put into its own kids: what it leads to then leads back to it, at its own level.
LEGAL['a node in its own kids, twice, and in a node of a rabbit'] = ([], [
    ('def', next(n), 'root', 'T', ('newn', ('new', 'ST'))),
    ('insk', next(n), 'root', ('var', 'root')),
    ('insk', next(n), 'root', ('var', 'root')),
    ('rabbit', next(n), [
        ('def', next(n), 'mine', 'T', ('newn', ('new', 'ST'))),
        ('insk', next(n), 'mine', ('var', 'root')),
        ('def', next(n), 'kid', 'T', ('itemk', 'mine')),
        ('use', next(n), 'kid'),
        ('use', next(n), 'mine'),
    ]),
    ('use', next(n), 'root'),
])

# A failure passed off out of a rabbit in the function: that rabbit is freed, the caller's Try catches it.
LEGAL['a failure passed off out of a rabbit, after a store into the argument'] = (
    [('h0', [('p', SS)], None, [
        ('ins', next(n), 'p', ('new', S)),
        ('rabbit', next(n), [
            ('def', next(n), 't', SS, ('new', SS)),
            ('ins', next(n), 't', ('new', S)),
            ('failoff', next(n)),
            ('use', next(n), 't'),
        ]),
    ])], [
        ('def', next(n), 'keep', SS, ('new', SS)),
        ('try', next(n), [('calls', next(n), 'h0', ['keep'])], [('use', next(n), 'keep')]),
        ('use', next(n), 'keep'),
    ])
LEGAL['`but on failure` with a default made here, kept here'] = ([FAILS_OR_GIVES_BACK], [
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'here', SS, ('new', SS)),
        ('def', next(n), 'w', S, ('orelse', ('call', 'h0', ['v']), ('new', S))),
        ('ins', next(n), 'here', ('var', 'w')),
        ('use', next(n), 'here'),
    ]),
    ('use', next(n), 'v'),
])

FORWARD |= {name for name in LEGAL if 'function' in name and 'returning' not in name}
# A node read out of a node's kids is an element (B38): it may be one put there from further out.
# An outer node put into a rabbit's node, read back, and given a node made in the rabbit: the outer
# node's kids then lead into the rabbit. Kept exact, that store is allowed and dangles at `Done.`.
WITNESSES['kid-keeps-exact'] = ([], [
    ('def', next(n), 'root', 'T', ('newn', ('new', 'ST'))),
    ('rabbit', next(n), [
        ('def', next(n), 'tree', 'T', ('newn', ('new', 'ST'))),
        ('insk', next(n), 'tree', ('var', 'root')),
        ('def', next(n), 'kid', 'T', ('itemk', 'tree')),
        ('insk', next(n), 'kid', ('newn', ('new', 'ST'))),
    ]),
    ('use', next(n), 'root'),
])
LEGAL['a tree grown in a rabbit from nodes made outside it'] = ([], [
    ('def', next(n), 'root', 'T', ('newn', ('new', 'ST'))),
    ('def', next(n), 'leaf', 'T', ('newn', ('new', 'ST'))),
    ('rabbit', next(n), [
        ('insk', next(n), 'root', ('var', 'leaf')),
        ('def', next(n), 'mine', 'T', ('newn', ('new', 'ST'))),
        ('insk', next(n), 'mine', ('var', 'root')),
        ('use', next(n), 'mine'),
    ]),
    ('use', next(n), 'root'),
])
FORWARD |= {'kid-keeps-exact', 'a tree grown in a rabbit from nodes made outside it'}
# A loop's row over a map is an element of it (B40): its value may be a map put there from further out.
# An outer map put into a rabbit's map of maps, read back as a row, and given a series made in the
# rabbit: the outer map then leads into the rabbit. Kept exact, that store is allowed and dangles.
WITNESSES['map-row-exact'] = ([], [
    ('def', next(n), 'outer', 'MS', ('new', 'MS')),
    ('rabbit', next(n), [
        ('def', next(n), 'nest', 'MM', ('new', 'MM')),
        ('put', next(n), 'nest', 1, ('var', 'outer')),
        ('eachm', next(n), 'r', 'nest', [
            ('def', next(n), 'inner', 'MS', ('val', 'r')),
            ('put', next(n), 'inner', 2, ('new', 'S')),
        ]),
    ]),
    ('use', next(n), 'outer'),
])
LEGAL['a map looped over in a rabbit, its values grown from outside it'] = ([], [
    ('def', next(n), 'outer', 'MS', ('new', 'MS')),
    ('def', next(n), 'row', 'S', ('new', 'S')),
    ('put', next(n), 'outer', 1, ('var', 'row')),
    ('rabbit', next(n), [
        ('eachm', next(n), 'r', 'outer', [
            ('def', next(n), 'got', 'S', ('val', 'r')),
            ('ins', next(n), 'got', ('num',)),
        ]),
        ('remk', next(n), 'outer', 2),
    ]),
    ('use', next(n), 'outer'),
])
FORWARD |= {'map-row-exact', 'a map looped over in a rabbit, its values grown from outside it'}



# Function values of other shapes (B42, B43), checked with FNSHAPES.
# A function that stores into what it captured, captured by another that casts it: cast in a rabbit,
# the first stores a series made there into a series from outside. B42 judges it where the second is cast.
WITNESSES['captured-cast-unjudged'] = ([], [
    ('def', next(n), 'outer', SS, ('new', SS)),
    ('def', next(n), 'f', 'F', ('lam', next(n), ('outer',), [('ins', next(n), 'outer', ('new', S))])),
    ('def', next(n), 'h', 'F', ('lam', next(n), ('f',), [('callf', next(n), 'f', 'q')])),
    ('rabbit', next(n), [('usef', next(n), 'h')]),
    ('use', next(n), 'outer'),
])
# The same function, cast inside a rabbit of the one that captured it: what it stores is made there.
WITNESSES['captured-deep-unchecked'] = ([], [
    ('def', next(n), 'outer', SS, ('new', SS)),
    ('def', next(n), 'f', 'F', ('lam', next(n), ('outer',), [('ins', next(n), 'outer', ('new', S))])),
    ('def', next(n), 'h', 'F', ('lam', next(n), ('f',), [('rabbit', next(n), [
        ('def', next(n), 'w', SS, ('new', SS)),
        ('callf', next(n), 'f', 'w'),
    ])])),
    ('usef', next(n), 'h'),
    ('use', next(n), 'outer'),
])
# The one that casts it, kept in a series and cast from there inside a rabbit, where nothing knows it.
WITNESSES['casts-not-storers'] = ([], [
    ('def', next(n), 'outer', SS, ('new', SS)),
    ('def', next(n), 'fs', 'SF', ('new', 'SF')),
    ('def', next(n), 'f', 'F', ('lam', next(n), ('outer',), [('ins', next(n), 'outer', ('new', S))])),
    ('def', next(n), 'h', 'F', ('lam', next(n), ('f',), [('callf', next(n), 'f', 'q')])),
    ('ins', next(n), 'fs', ('var', 'h')),
    ('rabbit', next(n), [('usefs', next(n), 'fs')]),
    ('use', next(n), 'outer'),
])
# A function value that gives back a series it makes, cast in a rabbit: the series is made there (B43).
WITNESSES['fv-result-at-zero'] = ([], [
    ('def', next(n), 'outer', SS, ('new', SS)),
    ('def', next(n), 'g', 'G', ('lam', next(n), (), [('ret', next(n), ('new', S))], S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', SS, ('new', SS)),
        ('ins', next(n), 'outer', ('castg', 'g', 'w')),
    ]),
    ('use', next(n), 'outer'),
])
LEGAL['a function casting a captured one, cast where what that one stores into lives'] = ([], [
    ('def', next(n), 'outer', SS, ('new', SS)),
    ('def', next(n), 'f', 'F', ('lam', next(n), ('outer',), [('ins', next(n), 'outer', ('new', S))])),
    ('def', next(n), 'h', 'F', ('lam', next(n), ('f',), [('callf', next(n), 'f', 'q')])),
    ('usef', next(n), 'h'),
    ('use', next(n), 'outer'),
])
LEGAL['a function value giving back what it captured, stored further out from a rabbit'] = ([], [
    ('def', next(n), 'outer', SS, ('new', SS)),
    ('def', next(n), 's', S, ('new', S)),
    ('def', next(n), 'g', 'G', ('lam', next(n), ('s',), [('ret', next(n), ('var', 's'))], S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', SS, ('new', SS)),
        ('ins', next(n), 'outer', ('castg', 'g', 'w')),
    ]),
    ('use', next(n), 'outer'),
])
LEGAL['a function written inside another, storing into what the outer one is given'] = ([], [
    ('def', next(n), 'h', 'F', ('lam', next(n), (), [
        ('def', next(n), 'k', 'F', ('lam', next(n), (), [('ins', next(n), 'q', ('new', S))])),
        ('callf', next(n), 'k', 'q'),
    ])),
    ('rabbit', next(n), [('def', next(n), 'w', SS, ('new', SS)), ('callf', next(n), 'h', 'w'), ('use', next(n), 'w')]),
])
FNS = {'captured-cast-unjudged', 'captured-deep-unchecked', 'casts-not-storers', 'fv-result-at-zero',
       'a function casting a captured one, cast where what that one stores into lives',
       'a function value giving back what it captured, stored further out from a rabbit',
       'a function written inside another, storing into what the outer one is given'}
FORWARD |= FNS

# Exceptions (B44, B45). An exception reaches its handler with what the name held where it was
# raised, not before the Try, as a failure does (fail-not-joined).
WITNESSES['raise-not-joined'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('var', 'v')),
        ('tryx', next(n), [
            ('set', next(n), 'w', ('new', S)),
            ('raise', next(n)),
            ('set', next(n), 'w', ('var', 'v')),
        ], [
            ('ins', next(n), 'keep', ('var', 'w')),
        ], True),
    ]),
    ('use', next(n), 'keep'),
])
# The same, the exception raised inside a function the body calls.
WITNESSES['raise-only-where-written'] = ([('f0', [], None, [('raise', next(n))])], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('var', 'v')),
        ('tryx', next(n), [
            ('set', next(n), 'w', ('new', S)),
            ('calls', next(n), 'f0', []),
            ('set', next(n), 'w', ('var', 'v')),
        ], [
            ('ins', next(n), 'keep', ('var', 'w')),
        ], True),
    ]),
    ('use', next(n), 'keep'),
])
# A handler that suppresses: what it gave a name is what the name holds after the Try.
WITNESSES['suppress-not-joined'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'v', S, ('new', S)),
    ('rabbit', next(n), [
        ('def', next(n), 'w', S, ('var', 'v')),
        ('tryx', next(n), [('raise', next(n))], [('set', next(n), 'w', ('new', S))], True),
        ('ins', next(n), 'keep', ('var', 'w')),
    ]),
    ('use', next(n), 'keep'),
])
LEGAL['a handler in a rabbit storing the message into a series from outside it'] = ([], [
    ('def', next(n), 'kept', 'SX', ('new', 'SX')),
    ('rabbit', next(n), [
        ('tryx', next(n), [('raise', next(n))], [('ins', next(n), 'kept', ('msg',))], True),
    ]),
    ('rabbit', next(n), [('def', next(n), 'junk', 'SX', ('new', 'SX')), ('ins', next(n), 'junk', ('new', 'X'))]),
    ('use', next(n), 'kept'),
])
LEGAL['an exception raised in a rabbit of a function, caught by its caller'] = ([('f0', [('p', SS)], None, [
    ('rabbit', next(n), [
        ('def', next(n), 'w', SS, ('new', SS)),
        ('ins', next(n), 'w', ('new', S)),
        ('raise', next(n)),
    ]),
    ('ins', next(n), 'p', ('new', S)),
])], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('tryx', next(n), [('calls', next(n), 'f0', ['keep'])], [('use', next(n), 'keep')], True),
    ('use', next(n), 'keep'),
])
LEGAL['a handler raising again, caught further out'] = ([], [
    ('def', next(n), 'keep', SS, ('new', SS)),
    ('def', next(n), 'nums', S, ('new', S)),
    ('tryx', next(n), [
        ('rabbit', next(n), [
            ('tryx', next(n), [('raise', next(n))], [('ins', next(n), 'nums', ('num',))], False),
        ]),
    ], [('use', next(n), 'keep')], True),
    ('use', next(n), 'keep'),
])
FORWARD |= {'a handler in a rabbit storing the message into a series from outside it'}

# B33's other half: what a task casts, keeps or hands on may not give back what it captured, nor have
# captured one that may, or the task would change another thread's series. The machine here runs a
# task where it starts, so none of these is unsafe in it: what is asked is that B refuses them.
def _in_task(defs, *body):
    return ([], [('def', next(n), 'keep', S, ('new', S))] + defs + [('rabbit', next(n), [
        ('task', next(n), 't', [('def', next(n), 'w', SS, ('new', SS))] + list(body), ('new', S), S, 'got', 'await')]),
        ('use', next(n), 'keep')])


def _giver():
    return ('def', next(n), 'g', 'G', ('lam', next(n), ('keep',), [('ret', next(n), ('var', 'keep'))], S))


RACES = {
    'a task changing what a captured function gives back': _in_task(
        [_giver()], ('def', next(n), 'x', S, ('castg', 'g', 'w')), ('ins', next(n), 'x', ('num',))),
    'a task casting a function that changes what one it captured gives back': _in_task(
        [_giver(), ('def', next(n), 'h', 'F', ('lam', next(n), ('g',), [
            ('def', next(n), 'x', S, ('castg', 'g', 'q')), ('ins', next(n), 'x', ('num',))]))],
        ('callf', next(n), 'h', 'w')),
    'that function kept in a series': ([], [
        ('def', next(n), 'keep', S, ('new', S)), _giver(), ('def', next(n), 'fs', 'SF', ('new', 'SF')),
        ('def', next(n), 'h', 'F', ('lam', next(n), ('g',), [
            ('def', next(n), 'x', S, ('castg', 'g', 'q')), ('ins', next(n), 'x', ('num',))])),
        ('ins', next(n), 'fs', ('var', 'h'))]),
}
LEGAL['a task casting a captured function that gives back a series it makes'] = _in_task(
    [('def', next(n), 'g', 'G', ('lam', next(n), (), [('ret', next(n), ('new', S))], S))],
    ('def', next(n), 'x', S, ('castg', 'g', 'w')), ('ins', next(n), 'x', ('num',)))
FNS |= set(RACES) | {'a task casting a captured function that gives back a series it makes'}
FORWARD |= FNS


if __name__ == '__main__':
    regions.SPARE = True          # the box has its second field; no other witness uses a box's fields
    for name, prog in WITNESSES.items():
        regions.HOME = 'forward' if name in FORWARD else None
        regions.FNSHAPES = name in FNS
        regions.MUTANT = None
        refused = not check_B(prog)[0]
        regions.MUTANT = name
        ok, ann = check_B(prog)
        unsafe = ok and not is_safe(prog, ann)
        regions.MUTANT = None
        print('%-22s refused by B: %-5s   without the rule, accepted and unsafe: %s'
              % (name, refused, unsafe))
    regions.HOME = None
    print()
    for name, prog in PROBES.items():
        okA, annA = check_A(prog)
        okB, annB = check_B(prog)
        verdict = 'refuses' if not okB else 'accepts, and it is safe' if is_safe(prog, annB)             else 'ACCEPTS AND IT IS UNSAFE'
        print('%-42s A accepts and it is unsafe: %-5s   B %s'
              % (name, okA and not is_safe(prog, annA), verdict))
    print()
    for name, prog in RACES.items():
        regions.HOME, regions.FNSHAPES = 'forward', True
        print('%-74s refused by B: %s' % (name, not check_B(prog)[0]))
    print()
    for name, prog in LEGAL.items():
        regions.HOME = 'forward' if name in FORWARD else None
        regions.FNSHAPES = name in FNS
        ok, ann = check_B(prog)
        print('%-62s B accepts and it is safe: %s' % (name, ok and is_safe(prog, ann)))
