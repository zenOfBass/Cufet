"""
The model's random programs, held to the REAL checker and compiler rather than to a model of them.

    python against_cufet.py [count] [seed] [tight] [boxes] [spare] [loops] [recursion] [tries] [closures] [passing] [maps] [tasks] [text] [records]
                                                                (from PowerShell, so gcc is on PATH)

For each program the generator makes, the model's machine says whether some run of it reaches
freed memory on the runtime as built (a series grows in the arena its header names, a merged arena
forwards: regions.HOME = 'forward'). Only those it calls UNSAFE go to `cufet check`, since a safe
program cannot be a hole. One that `check` ACCEPTS is a candidate, and is built and run both ways,
with `chance` true and false, after a churn that hands freed memory out again. A candidate whose
compiled output differs from the interpreted one, or which crashes, is a hole shown; one that runs
right is listed too, for a person to read, since the model's runs take every path and these take
two.

With `text`, a program may be unsafe as written and safe once a text is copied where it is stored,
as checker B asks: `check` should accept it, and the compiled program should copy. Such a program
is counted, not listed, when it runs the same both ways.

The tool is `CUFET` below: the C# build in the repository, so that what is tested is the code.
"""
import os
import random
import subprocess
import sys
import tempfile
import time

import regions
from regions import check_B, is_safe, show
import search

CUFET = os.environ.get('CUFET', r'C:\dev\Cufet\src\App\bin\Debug\net10.0\Cufet.App.exe')
CHURN = '''
Define churn as a series of text.
Define tick as 0.
While tick is less than 400, repeat:
    Insert ("zzzzzzzz" joined to "yyyyyyyy") into churn.
    tick becomes tick + 1.
Done.
'''


def source(prog, chance):
    """The program as Cufet, with the reads at its end moved after a churn."""
    funcs, main = prog
    tail = 0
    while tail < len(main) and main[len(main) - 1 - tail][0] == 'use':
        tail += 1
    body, uses = main[:len(main) - tail], main[len(main) - tail:]
    text = show((funcs, body)) + '\n' + CHURN + '\n'.join(regions.show_body(uses, 0)) + '\n'
    return 'Define chance as %s permanently.\n%s' % ('true' if chance else 'false', text)


def run(args, cwd=None, timeout=60):
    try:
        r = subprocess.run(args, cwd=cwd, capture_output=True, text=True, encoding='utf-8',
                           errors='replace', timeout=timeout)
        return r.returncode, r.stdout.strip(), r.stderr.strip()
    except subprocess.TimeoutExpired:
        return -1, '', 'timeout'


def main():
    words = [a for a in sys.argv[1:] if not a.isdigit()]
    numbers = [int(a) for a in sys.argv[1:] if a.isdigit()]
    count = numbers[0] if numbers else 2000
    seed = numbers[1] if len(numbers) > 1 else 1
    search.TIGHT = 'tight' in words
    search.BOXES = 'boxes' in words        # objects with a series field, and a method that changes one
    regions.SPARE = 'spare' in words       # and a second series field on box
    search.LOOPS = 'loops' in words        # While and For each, with Stop and Skip
    search.RECURSION = 'recursion' in words   # a function that calls itself
    search.TRIES = 'tries' in words        # Try ... In case of failure, and a call that may fail
    search.CLOSURES = 'closures' in words  # function values that capture, cast, kept and handed over
    search.PASSING = 'passing' in words    # functions that may fail: passed off, into a Try, or a default
    search.TRIES = search.TRIES or search.PASSING
    search.MAPS = 'maps' in words          # a map from number to series of number: stored into by key, read by entry
    search.TASKS = 'tasks' in words        # a task in a rabbit, its result awaited or sent through a channel
    search.TEXT = 'text' in words          # text and series of text, stored by copying
    regions.RECORDS = 'records' in words   # the boxes printed as records: the real checker's other code
    regions.SHAPES = search.SHAPES = 'shapes' in words   # a node, a pouch (with maps), a holder (with closures)
    regions.MAPSHAPES = search.MAPSHAPES = 'mapshapes' in words   # text keys, maps of maps and of boxes, loops, removal
    regions.FNSHAPES = search.FNSHAPES = 'fnshapes' in words   # a function value giving back, one inside another, a captured one cast
    regions.EXCEPTIONS = search.EXCEPTIONS = 'exceptions' in words   # a raise anywhere, a Try catching it, its message
    search.MAPS = search.MAPS or search.MAPSHAPES
    search.BOXES = search.BOXES or regions.RECORDS
    regions.HOME = 'forward'
    rng = random.Random(seed)
    work = tempfile.mkdtemp(prefix='cufet-against-')
    out_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'against-out')
    os.makedirs(out_dir, exist_ok=True)

    tried = unsafe = refused = accepted = shown = quiet = odd = copies = 0
    started = time.time()
    for n in range(count):
        prog = search.Gen(rng).program()
        if is_safe(prog, {}):
            tried += 1
            continue
        tried += 1
        unsafe += 1
        # Made safe by the copies of a text that checker B asks for: `check` should accept it, and
        # the compiled program, copying, should run as the interpreted one does.
        ok_b, ann_b = check_B(prog)
        by_copy = ok_b and is_safe(prog, ann_b)
        path = os.path.join(work, 'p.cufe')
        open(path, 'w', encoding='utf-8', newline='\n').write(source(prog, True))
        code, said, err = run([CUFET, 'check', path])
        if code != 0:
            refused += 1
            if "'Pull' it was made inside" not in said + err and 'stores' not in said + err:
                odd += 1          # refused for some other reason: the generator wrote something the language refuses
                if odd <= 5:
                    print('  (refused for another reason, #%d: %s)' % (n, (said + err).splitlines()[0][-160:]))
            continue
        accepted += 1
        verdicts = []
        for chance in (True, False):
            open(path, 'w', encoding='utf-8', newline='\n').write(source(prog, chance))
            _, interp, _ = run([CUFET, path])
            exe = os.path.join(work, 'p.exe')
            if os.path.exists(exe):
                os.remove(exe)
            run([CUFET, 'build', 'p.cufe'], cwd=work, timeout=180)
            if not os.path.exists(exe):
                verdicts.append('did not build')
                continue
            code, got, _ = run([exe])
            if code not in (0, 1) and code != -1:
                verdicts.append('CRASH %#x' % (code & 0xffffffff))
            elif got != interp:
                verdicts.append('DIFFERS')
            else:
                verdicts.append('same')
        bad = any(v != 'same' for v in verdicts)
        shown += bad
        if by_copy and not bad:
            copies += 1
            continue
        quiet += not bad
        name = '%s-%d-%d.cufe' % ('hole' if bad else 'candidate', seed, n)
        open(os.path.join(out_dir, name), 'w', encoding='utf-8', newline='\n').write(
            '/*  %s: the model says some run reaches freed memory; `check` accepts it.\n'
            '    chance true: %s; chance false: %s  */\n\n%s' % (name, verdicts[0], verdicts[-1], source(prog, True)))
        print('#%d accepted, model unsafe: %s -> %s' % (n, ', '.join(verdicts), name))
        sys.stdout.flush()
    print('programs %d, model-unsafe %d, refused %d (%d for another reason), ACCEPTED %d: %d shown wrong, %d ran right, '
          '%d made safe by a copy and ran the same both ways  [%.0f s, seed %d%s]'
          % (tried, unsafe, refused, odd, accepted, shown, quiet, copies, time.time() - started, seed,
             (', tight' if search.TIGHT else '') + (', boxes' if search.BOXES else '')))


if __name__ == '__main__':
    main()
