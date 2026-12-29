using System.Text;
using Cufet.Interpreter;
using Cufet.Lexer;

namespace Cufet.Compiler;

/// <summary>
/// The C the generator pastes into every program — the fixed runtime, as source.
/// </summary>
/// <remarks>
/// <para>
/// ★★ This is DATA, not logic: C source held in string constants, emitted verbatim when a program
/// uses the thing it supports. It sat interleaved with the emitters that reference it and made up
/// a sixth of the largest file in the repo, so a reader scrolling for a C# method walked through
/// hundreds of lines of C to reach one.
/// </para>
/// <para>
/// ★ Each block is gated by a `_usesX` flag set while emitting, so a program that never launches a
/// process carries no process runtime. Which blocks a program gets is decided in
/// <c>CodeGenerator.cs</c>; what is in them is decided here.
/// </para>
/// <para>
/// ⚠ The comment above each block is the only explanation of C that nothing else documents — why
/// a buffer is UTF-32, why a wait retries on EINTR, why setjmp is spelled the way it is on mingw.
/// They moved with their blocks deliberately; a constant here with no comment is a gap, not a
/// tidy-up.
/// </para>
/// </remarks>
public sealed partial class CodeGenerator
{
    // ── Emitted C runtime ─────────────────────────────────────────────────
    // Self-contained: compiles with plain `gcc file.c`, no external libraries.
    // The software decimal (CufetDec) is bit-identical to .NET System.Decimal:
    //   value = (sign ? -1 : 1) * coef * 10^-scale,  coef <= 2^96-1,  scale in [0,28]
    // Precision-overflow (multiply, division) rounds half-to-even, exactly as
    // measured against the interpreter's decimal. u256 (four 64-bit limbs) carries
    // the up-to-192-bit intermediate products and scaled division numerators; numbers of an
    // ordinary size are worked out in 64 or 128 bits and never reach it.
    private const string RuntimePreamble =
"""
#define _GNU_SOURCE   /* expose POSIX (fileno, fork, execvp, poll…) regardless of -std */
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <ctype.h>
#include <errno.h>
#include <sys/stat.h>
#include <setjmp.h>
#include <stdarg.h>
/* ⚠ For int32_t. A chase stores one code point per element and the width is part of what the
   type PROMISES — four bytes, UTF-32 — so it is spelled exactly rather than left to `int`, which
   C does not guarantee to be 32 bits even where every target this compiles for happens to make
   it so. The interpreter stores .NET Int32, and the two have to be the same thing. */
#include <stdint.h>
#if defined(_WIN32)
#include <io.h>
#include <fcntl.h>
/* _wmkdir / _wrmdir. ⚠ The WIDE forms, because every path call in this runtime crosses
   the boundary through cufet_wide - see the note beside cufet_fopen. */
#include <direct.h>
/* ⚠ Both #defines must precede <windows.h>: LEAN_AND_MEAN drops the RPC/OLE/socket headers
   nothing here uses, and NOMINMAX suppresses the min/max MACROS, which would rewrite those words
   anywhere they appear later as identifiers. */
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
/* ⚠ Explicitly, because WIN32_LEAN_AND_MEAN is exactly what leaves it out — and without it
   CommandLineToArgvW is an implicit declaration returning int, which gcc reports as a
   pointer-from-integer conversion three files away from the cause. */
#include <shellapi.h>
#include <wchar.h>
#endif

/* ───────── setjmp WITHOUT a Windows SEH unwind ─────────
   ★★ On x86-64 mingw-w64, plain `setjmp(b)` expands to `_setjmp((b), __builtin_frame_address(0))`
   (setjmp.h), and that saved frame pointer makes `longjmp` perform a full SEH unwind through
   ntdll's RtlUnwindEx. At -O2 that unwinder reads stack memory it cannot validate and
   ACCESS-VIOLATES depending on what happens to be on the stack — measured at 121 crashes in 3000
   serial runs of one binary that raises and catches once. Passing NULL as the context makes
   longjmp restore registers directly and skip the unwind: 3000 runs, 0 crashes.

   ★ Skipping it is not a workaround, it is what this runtime already assumes. The unwinder's job
   is to run __finally blocks and C++ destructors between the jump and its target; generated Cufet
   C has neither, and cufet_raise runs the unmakers, closes the files and pops the arenas ITSELF
   before it jumps. There was never anything for RtlUnwindEx to do.

   ⚠ Two arguments is the mingw-w64 spelling. glibc's `_setjmp` takes one, so this is a _WIN32
   branch and nothing else changes on POSIX.

   ⚠ It presented as a test that "flaked occasionally" for weeks. It was a 4%-of-runs crash in
   every compiled program that catches an exception on Windows, and the reason it looked rare is
   that one suite run launches such a binary a handful of times. */
#if defined(_WIN32)
#define CUFET_PLAIN_SETJMP(b) _setjmp((b), NULL)
#else
#define CUFET_PLAIN_SETJMP(b) setjmp(b)
#endif

/* ───────── Line endings on stdout ─────────
   Windows opens stdout in TEXT mode, where the C runtime rewrites every '\n' on its way out as
   "\r\n". That is fine for a line terminator and wrong for everything else: a '\n' the program
   put INSIDE a text value is data, and rewriting it makes the compiled backend print something
   the interpreter does not. `State "a\nb".` gave 61 0a 62 interpreted and 61 0d 0a 62 compiled.

   So stdout is switched to BINARY at startup — nothing is rewritten, and what a program prints is
   what it wrote — and the line terminator becomes explicit. CUFET_NL is what `State` appends, and
   it is "\r\n" on Windows because that is what the interpreter's WriteLine emits there; the two
   backends have to agree on the terminator as well as on the data.

   ★ Every newline written to stdout is one or the other, and the distinction is the whole point:
   a TERMINATOR calls cufet_nl(), and DATA is passed through untouched. Emitting a bare newline
   through printf is neither, which is why GeneratedC_UsesTheNewlineMacro refuses one — this is
   the per-site pattern that has been reintroduced by hand three times in this codebase, so it is
   held by a test rather than by remembering. stderr is deliberately left in text mode:
   diagnostics are terminator-only, and both backends already agree there. */
#if defined(_WIN32)
#define CUFET_NL "\r\n"
#define CUFET_STDOUT_BINARY() (void)_setmode(_fileno(stdout), _O_BINARY)
#else
#define CUFET_NL "\n"
#define CUFET_STDOUT_BINARY() ((void)0)
#endif
#define cufet_nl() fputs(CUFET_NL, stdout)

/* FNV-1a, 64-bit, over a file's bytes. Returns 1 and sets *out on success; 0 when the file cannot
   be read, which the caller turns into void rather than a failure — a build asks about inputs that
   do not exist yet constantly, and "nothing there to hash" is an answer.

   ⚠⚠ THIS IS ONE HALF OF AN ALGORITHM WRITTEN TWICE. The other is Interpreter.Book.Checksum, in
   C#. Two implementations of one function is the divergence the oracle exists to catch, and it
   would catch this only if some program's output happened to differ — so both are pinned to the
   PUBLISHED FNV-1a vectors in BlueprintChecksumTests, and neither is graded by the other.

   ★ Read in chunks rather than whole: a build input can be large, and the hash never needs more
   than one pass. "rb" matters on Windows, where a text-mode read would silently eat carriage
   returns and hash a file differently from the C# side. */
static int cufet_checksum_file(const char* path, unsigned long long* out) {
    FILE* f = fopen(path, "rb");
    if (!f) return 0;
    unsigned long long h = 0xcbf29ce484222325ULL;   /* the FNV offset basis */
    unsigned char buf[8192];
    size_t got;
    while ((got = fread(buf, 1, sizeof buf, f)) > 0)
        for (size_t i = 0; i < got; i++) {
            h ^= (unsigned long long)buf[i];
            h *= 0x100000001b3ULL;                  /* the FNV prime */
        }
    int bad = ferror(f);
    fclose(f);
    if (bad) return 0;
    *out = h;
    return 1;
}


/* ───────── One `State` is ONE line, even from two threads ─────────
   A State writes in several calls — the value, then the terminator, and a series or record writes
   every element and separator separately. Two threads printing at once interleaved BETWEEN those
   calls, so output came out spliced: `side effectdone` followed by both newlines. Measured at
   roughly 4-8% of runs on a two-thread program whose output is otherwise deterministic.

   Locking the stream for the whole statement makes a State atomic against other threads. stdio
   calls take this same lock individually, so holding it across them is exactly what it is for, and
   an unthreaded program pays one uncontended lock per line.

   ★ Windows too. This was a no-op there, on the reason that tasks are pthreads-only and so a
   Windows build had no second thread to race — false once tasks built under mingw, whose
   winpthreads gives real threads. Two tasks each printing 3000 series came out with about 2000 of
   the 6000 lines spliced, on every run. mingw has no flockfile; its C runtime's `_lock_file` is
   the same recursive per-stream lock its own fputs takes, so it is the same thing by another name.
   Anything else, with no threads to race, keeps the no-op. */
#if defined(__unix__) || defined(__APPLE__)
/* ⚠⚠ DEPTH-COUNTED, because a fault can jump out from INSIDE the lock. The generated code
   evaluates a value where it stands — `cufet_out_lock(); write(cv_risky(x)); cufet_out_unlock();`
   — so a raise in `cv_risky` longjmps straight past the unlock. While an unhandled fault ended
   the process that cost nothing; once a worker began unwinding to its landing pad instead, the
   stranded flockfile deadlocked every other thread that printed.
   ★★ Windows could not see it: there the lock was a no-op then, so the whole suite stayed green
   while Linux CI sat at the job timeout. The counter exists everywhere so the release below
   compiles identically; only the locking differs. */
static _Thread_local int cufet_out_depth = 0;
#define cufet_out_lock()   do { flockfile(stdout);   cufet_out_depth++; } while (0)
#define cufet_out_unlock() do { cufet_out_depth--;   funlockfile(stdout); } while (0)
#define CUFET_OUT_RELEASE_ALL() do { while (cufet_out_depth > 0) { cufet_out_depth--; funlockfile(stdout); } } while (0)
#elif defined(_WIN32)
static _Thread_local int cufet_out_depth = 0;
#define cufet_out_lock()   do { _lock_file(stdout);   cufet_out_depth++; } while (0)
#define cufet_out_unlock() do { cufet_out_depth--;   _unlock_file(stdout); } while (0)
#define CUFET_OUT_RELEASE_ALL() do { while (cufet_out_depth > 0) { cufet_out_depth--; _unlock_file(stdout); } } while (0)
#else
static _Thread_local int cufet_out_depth = 0;
#define cufet_out_lock()   ((void)0)
#define cufet_out_unlock() ((void)0)
#define CUFET_OUT_RELEASE_ALL() ((void)0)
#endif

/* ───────── Exceptions (E-prime): setjmp/longjmp over SOFTWARE faults ─────────
   Cufet numbers are software decimals, so divide/modulo-by-zero, series/matrix OOB, etc. are
   software-DETECTED conditions, not hardware signals. Every fault site calls cufet_raise: if a
   `Try to: … In case of exception:` handler is installed (a per-thread jmp_buf stack — nested
   Trys nest; innermost wins), the fault longjmps to it; otherwise the pre-exception behavior
   (print + exit 1) is unchanged. Messages match the interpreter's RuntimeException text
   (arena-allocated so a bound `the message of the exception` outlives later faults). */
/* ⚠ The handler stack GROWS. It was 64 slots with no check, so a function that calls itself inside
   a `Try` wrote past the end at the 65th level: 300 deep printed 300 interpreted and corrupted the
   heap compiled (2026-12-12). Both compilers write `cufet_exc_bufs[++cufet_exc_top]`,
   `cufet_exc_um[...]` and `cufet_exc_arena[...]`, so those names stay, as macros that make room
   first: for two more than the top, which covers the `++` whether it is done before or after the
   call. Moving a jmp_buf moves only the registers it saved; nothing in one points into itself. */
static _Thread_local jmp_buf* cufet_exc_bufs_ = NULL;
static _Thread_local int* cufet_exc_um_ = NULL;
static _Thread_local int* cufet_exc_arena_ = NULL;
static _Thread_local int cufet_exc_cap = 0;
static _Thread_local int cufet_exc_top = -1;
static _Thread_local const char* cufet_exc_msg = 0;
static int cufet_exc_need(void) {
    if (cufet_exc_top + 2 > cufet_exc_cap) {
        int cap = cufet_exc_cap ? cufet_exc_cap * 2 : 16;
        while (cap < cufet_exc_top + 2) cap *= 2;
        cufet_exc_bufs_ = (jmp_buf*)realloc(cufet_exc_bufs_, (size_t)cap * sizeof(jmp_buf));
        cufet_exc_um_ = (int*)realloc(cufet_exc_um_, (size_t)cap * sizeof(int));
        cufet_exc_arena_ = (int*)realloc(cufet_exc_arena_, (size_t)cap * sizeof(int));
        /* ⚠ Zeroed, as the static arrays were: a program with no unmakers never writes its slot of
           cufet_exc_um, and cufet_raise still reads it as the count to unwind to. */
        memset(cufet_exc_um_ + cufet_exc_cap, 0, (size_t)(cap - cufet_exc_cap) * sizeof(int));
        memset(cufet_exc_arena_ + cufet_exc_cap, 0, (size_t)(cap - cufet_exc_cap) * sizeof(int));
        cufet_exc_cap = cap;
    }
    return 0;
}
/* When the thread's last arena goes (cufet_arena_pop), and no handler is installed. */
static void cufet_exc_release(void) {
    if (cufet_exc_top >= 0) return;
    free(cufet_exc_bufs_); free(cufet_exc_um_); free(cufet_exc_arena_);
    cufet_exc_bufs_ = NULL; cufet_exc_um_ = NULL; cufet_exc_arena_ = NULL; cufet_exc_cap = 0;
}
#define cufet_exc_bufs (cufet_exc_need(), cufet_exc_bufs_)
#define cufet_exc_um (cufet_exc_need(), cufet_exc_um_)
#define cufet_exc_arena (cufet_exc_need(), cufet_exc_arena_)
/* Unmaker (destructor) registry (UNMK) — user `unmaking` bodies run at block scope-exit. A longjmp
   (exception) abandons the C-stack objects those bodies touch, so cufet_raise runs the pending
   unmakers BEFORE it jumps, down to the target handler's snapshot (cufet_exc_um[]). Normal / return /
   Stop / failure-goto exits run them at emit-time via cufet_run_unmakers_to. Zero cost when unused
   (cufet_num stays 0). */
#define CUFET_UNMAKERS_MAX 8192
static _Thread_local void* cufet_um_obj[CUFET_UNMAKERS_MAX];
static _Thread_local void (*cufet_um_fn[CUFET_UNMAKERS_MAX])(void*);
static _Thread_local int cufet_num = 0;
static void cufet_reg_unmaker(void* o, void (*f)(void*)) { if (cufet_num < CUFET_UNMAKERS_MAX) { cufet_um_obj[cufet_num] = o; cufet_um_fn[cufet_num] = f; cufet_num++; } }
static void cufet_run_unmakers_to(int n) { while (cufet_num > n) { cufet_num--; cufet_um_fn[cufet_num](cufet_um_obj[cufet_num]); } }
static void* cufet_arena_alloc(size_t size);            /* defined with the arena, below */
static void* cufet_arena_alloc_at(int depth, size_t size);

/* ───────── The Windows narrow-char boundary ─────────
   ★★ Everything in this runtime is UTF-8. A string literal reaches the generated C as UTF-8
   bytes, text is built and compared as UTF-8, and stdout is put in binary mode so those bytes go
   out untouched. On POSIX the C library agrees — argv, getenv, getcwd, stat, fopen and opendir
   all deal in whatever bytes the caller supplied, which in a UTF-8 locale is UTF-8 — so there is
   no boundary to cross and every function below compiles to the plain call it wraps.

   Windows has one. The CRT's NARROW entry points speak the process ANSI code page, so a path or
   an argument holding anything above U+007F is converted on the way in and on the way out, and
   the two encodings disagree. MEASURED: `./prog café` reached the program as `caf\xE9`, and
   `read all from the file "café.txt"` reported the file was not found WHILE PRINTING ITS NAME
   CORRECTLY — because the message came from the UTF-8 literal and only the lookup was converted.

   ⚠⚠ The loud half is the kind half. `Write "x" to the file "café.txt"` SUCCEEDED and created
   `cafÃ©.txt`: the two UTF-8 bytes were read as two CP-1252 characters and re-encoded, so a
   program could write a file, read it back, and never learn that the name on disk was not the one
   it asked for. The path predicates were quieter still — `the path "café.txt" exists` answered
   FALSE rather than failing, so there was not even a failure to catch.

   ⚠ Invisible to CI, which is Linux, and to the suite, whose every path and argument is ASCII.
   It is the mirror of the stranded-flockfile deadlock: that one only Linux could see, this one
   only Windows can.

   So every such call crosses through the WIDE API, converting explicitly at the edge. One rule
   covers all of it: a name going IN becomes UTF-16 and is freed immediately; a name coming OUT
   becomes UTF-8 and is allocated wherever its Cufet value has to live. */
#if defined(_WIN32)
/* UTF-8 → UTF-16 for a name on its way into the C library. Heap, freed by the caller: these live
   for exactly one call. NULL means the text was not valid UTF-8 — every caller turns that into
   the same answer the OS gives for a name that cannot exist, because it is one. */
static wchar_t* cufet_wide(const char* s) {
    if (!s) return NULL;
    int n = MultiByteToWideChar(CP_UTF8, 0, s, -1, NULL, 0);
    if (n <= 0) return NULL;
    wchar_t* w = (wchar_t*)malloc((size_t)n * sizeof(wchar_t));
    if (!w) return NULL;
    if (MultiByteToWideChar(CP_UTF8, 0, s, -1, w, n) <= 0) { free(w); return NULL; }
    return w;
}
/* UTF-16 → UTF-8 into the ARENA, for a name that becomes a Cufet text value and so must outlive
   the call that produced it — the same lifetime every other computed text here already has. */
static const char* cufet_utf8_arena(const wchar_t* w) {
    if (!w) return NULL;
    int n = WideCharToMultiByte(CP_UTF8, 0, w, -1, NULL, 0, NULL, NULL);
    if (n <= 0) return NULL;
    char* s = (char*)cufet_arena_alloc((size_t)n);
    if (WideCharToMultiByte(CP_UTF8, 0, w, -1, s, n, NULL, NULL) <= 0) return NULL;
    return s;
}
/* UTF-16 → UTF-8 on the heap, for the one thing that outlives every arena: the process's own
   arguments, which `the arguments` points straight at rather than copying. */
static char* cufet_utf8_heap(const wchar_t* w) {
    if (!w) return NULL;
    int n = WideCharToMultiByte(CP_UTF8, 0, w, -1, NULL, 0, NULL, NULL);
    if (n <= 0) return NULL;
    char* s = (char*)malloc((size_t)n);
    if (!s) return NULL;
    if (WideCharToMultiByte(CP_UTF8, 0, w, -1, s, n, NULL, NULL) <= 0) { free(s); return NULL; }
    return s;
}
#endif
/* fopen with the path crossing the boundary. ⚠ errno is restored around the free: the wide call
   sets it exactly as the narrow one did, and every caller's failure mapping reads it, so losing
   it here would turn a not-found into a disk-error. */
static FILE* cufet_fopen(const char* path, const char* mode) {
#if defined(_WIN32)
    wchar_t* wp = cufet_wide(path);
    if (!wp) { errno = ENOENT; return NULL; }
    wchar_t wm[8];
    int mi = 0;
    while (mode[mi] && mi < 7) { wm[mi] = (wchar_t)mode[mi]; mi++; }
    wm[mi] = 0;
    FILE* f = _wfopen(wp, wm);
    int saved = errno;
    free(wp);
    errno = saved;
    return f;
#else
    return fopen(path, mode);
#endif
}
/* stat reduced to the only thing its callers want: is there anything there, and what kind is it.
   0 when there is nothing, otherwise 1 with *mode set for S_ISDIR / S_ISREG. */
static int cufet_stat_mode(const char* path, unsigned int* mode) {
#if defined(_WIN32)
    wchar_t* wp = cufet_wide(path);
    if (!wp) return 0;
    struct _stat64 st;
    int r = _wstat64(wp, &st);
    free(wp);
    if (r != 0) return 0;
    *mode = (unsigned int)st.st_mode;
    return 1;
#else
    struct stat st;
    if (stat(path, &st) != 0) return 0;
    *mode = (unsigned int)st.st_mode;
    return 1;
#endif
}
/* getenv, with the NAME crossing in and the VALUE crossing out.
   ⚠ On Windows the value is ARENA-allocated where the narrow call returned storage the CRT owned
   for the life of the process. Callers already treat it as ordinary runtime-produced text, which
   is why the change is invisible to them — but the old comment claiming the storage is stable is
   no longer true, and has been corrected at the one site that said so. */
static const char* cufet_getenv(const char* name) {
#if defined(_WIN32)
    wchar_t* wn = cufet_wide(name);
    if (!wn) return NULL;
    const wchar_t* wv = _wgetenv(wn);
    const char* v = wv ? cufet_utf8_arena(wv) : NULL;
    free(wn);
    return v;
#else
    return getenv(name);
#endif
}
/* `cufet_exc_arena` (above) holds the arena depth at each Try's setjmp — the exception MESSAGE is
   copied into that arena at raise time (see cufet_raise) so it survives the catch's pops. */
static const char* cufet_msgf(const char* fmt, ...) {
    va_list ap; va_start(ap, fmt);
    va_list ap2; va_copy(ap2, ap);
    int need = vsnprintf(NULL, 0, fmt, ap) + 1;
    va_end(ap);
    char* b = (char*)cufet_arena_alloc((size_t)need);
    vsnprintf(b, (size_t)need, fmt, ap2);
    va_end(ap2);
    return b;
}
/* ⚠ A POINTER, not a forward declaration. A WORKER records its fault in the rabbit's table and
   unwinds to its landing pad instead of ending the process — but the pad and that machinery live
   in the signals runtime, which is emitted only for a program that has tasks. cufet_raise is in
   the preamble and is always emitted, so naming the function directly left every sequential
   program with an undefined reference. main assigns this when the concurrency runtime is there;
   NULL everywhere else, where a raise has no worker to be on and print-and-exit is the whole
   story. */
static int (*cufet_worker_fault_fn)(const char*) = NULL;
/* Where this thread writes an unhandled fault instead of ending the process: its task's record
   (cufet_task). NULL on the main thread and in a pipe's stage, which print and exit. */
static _Thread_local char** cufet_fault_slot = NULL;
/* Every rabbit of this thread's opened above arena `level` is being left by an exception: its tasks
   are waited for, then its boxes and channels go. In the concurrency runtime, below. */
static void cufet_tasks_drop(int level);

static void cufet_raise(const char* msg) {
    if (cufet_exc_top >= 0) {
        /* ★ MESSAGE LIFETIME: cufet_msgf allocates in the arena live at the FAULT site, but the catch
           pops every arena deeper than the Try before running the handler — so the message would
           dangle (and its block get reused by the next arena_alloc, reading back as another string).
           Copy it into the TARGET handler's OWN arena, which the catch never pops: that arena outlives
           the handler, and a re-raise outward re-copies into the next handler's arena. Arena-managed,
           so there is no malloc/free discipline and no leak. A raise with no handler needs no copy —
           nothing has been popped yet and we print and exit immediately. */
        if (msg) {
            size_t n = strlen(msg) + 1;
            char* b = (char*)cufet_arena_alloc_at(cufet_exc_arena[cufet_exc_top], n);
            memcpy(b, msg, n);
            msg = b;
        }
        cufet_exc_msg = msg;
        /* ★ BEFORE the jump, while the stack the tasks' rabbits are on is still there, and before the
           unmakers, as at a rabbit's Done. The catch freed their channels and ran on beside them, and
           a task still waiting on one read freed memory: a crash in one run of three (2026-12-28).
           After the copy above, since the message may be one of theirs. */
        cufet_tasks_drop(cufet_exc_arena[cufet_exc_top]);
        cufet_run_unmakers_to(cufet_exc_um[cufet_exc_top]);
        CUFET_OUT_RELEASE_ALL();   /* the jump skips any cufet_out_unlock between here and the Try */
        longjmp(cufet_exc_bufs[cufet_exc_top], 1);
    }
    /* ★ NO HANDLER: the program is ending, but this thread's pending unmakers still run first —
       the same unwind the interpreter performs as the exception propagates out through each open
       block. Skipping them was a real divergence: an object made inside a block that then faulted
       was never unmade, which is invisible until the destructor DOES something (prints, unlinks a
       temp file, releases a lock). The registry is _Thread_local, so a dying worker runs only its
       own; `to(0)` is this thread's whole pending set, which is what unwinding to the top means.
       Free when unused — cufet_num stays 0. Files need no equivalent: exit() flushes them. */
    if (cufet_fault_slot) {
        /* A task that fails takes the rabbits it opened with it, their tasks first. */
        size_t n = strlen(msg) + 1;
        msg = (const char*)memcpy(cufet_arena_alloc_at(0, n), msg, n);
        cufet_tasks_drop(0);
    }
    cufet_run_unmakers_to(0);
    /* ★★ A worker does NOT end the process here. exit() from a task thread kills the main
       thread wherever it happens to be, so a rabbit body still printing loses however much of
       its output had not been written — measured at 48 to 87 lines out of 200, a different
       number every run, against 200 every time interpreted. This hands the fault to the
       rabbit and unwinds; Done. raises it once every task has been joined. */
    if (cufet_worker_fault_fn) cufet_worker_fault_fn(msg);   /* does not return on a worker */
    fprintf(stderr, "%s\n", msg);
    exit(1);
}
/* Runtime FILE registry — a longjmp (exception OR interrupt) jumps past the emit-time fclose
   sites, so open files must be runtime-tracked to flush+close on the unwind (the 9B no-data-loss
   discipline, extended to nonlocal jumps). Normal closes unregister → no double-close. */
#define CUFET_FILES_MAX 256
static _Thread_local FILE* cufet_live_files[CUFET_FILES_MAX];
static _Thread_local int cufet_nfiles = 0;
static void cufet_reg_file(FILE* f) { if (cufet_nfiles < CUFET_FILES_MAX) cufet_live_files[cufet_nfiles++] = f; }
static void cufet_close_file(FILE* f) {
    for (int i = cufet_nfiles - 1; i >= 0; i--)
        if (cufet_live_files[i] == f) { for (int j = i; j < cufet_nfiles - 1; j++) cufet_live_files[j] = cufet_live_files[j + 1]; cufet_nfiles--; break; }
    fclose(f);
}
static void cufet_close_files_from(int n) { while (cufet_nfiles > n) fclose(cufet_live_files[--cufet_nfiles]); }

/* Places no number can name, as cufet_to_int never gives either: the end of a text for `to the end`,
   and the last item for `the last`. */
#define CUFET_END  0x7FFFFFFFFFFFFFFFLL
#define CUFET_LAST (-CUFET_END - 1)
/* 1-based series bounds checks — the messages replicate the interpreter's warm OOB errors.
   (Compiled series access was previously UNCHECKED — E-prime adds the checks so OOB is a real,
   catchable exception instead of undefined behavior.) */
static long long cufet_idx_check(long long idx, int len, const char* name, int line) {
    if (idx >= 1 && idx <= len) return idx;
    if (len == 0)
        cufet_raise(cufet_msgf("There's no item %lld — '%s' is empty. This happened on line %d.", idx, name, line));
    cufet_raise(cufet_msgf("There's no item %lld — '%s' has %d %s (you can reach items 1 through %d). This happened on line %d.",
                           idx, name, len, len == 1 ? "item" : "items", len, line));
    return 0;
}
/* A shared constant read before the line that gives it a value has run. The interpreter's words:
   Interpreter.NotGivenYet. */
static void cufet_not_given(int missing, const char* name, int line, int given_on) {
    if (missing)
        cufet_raise(cufet_msgf("'%s' has no value yet on line %d. Line %d gives it one, and that line hasn't run.",
                               name, line, given_on));
}
static long long cufet_last_check(int len, const char* name, int line) {
    if (len == 0) cufet_raise(cufet_msgf("Can't access the last item — '%s' is empty on line %d.", name, line));
    return len;
}

/* ───────── 256-bit unsigned helper (little-endian limbs) ───────── */
typedef struct { unsigned long long v[4]; } cufet_u256;

/* Past the largest number: an exception, as dividing by zero is. Interpreter.TooLarge has the words. */
static void cufet_decimal_overflow(int line) {
    cufet_raise(cufet_msgf("The answer is larger than a number can hold — the largest is 79228162514264337593543950335. This happened on line %d.", line));
}
/* The 256-bit helpers are only ever handed what fits: running out here is a fault in this file. */
static void cufet_wide_overflow(void) { fprintf(stderr, "internal: 256-bit overflow in the number code\n"); exit(1); }

static cufet_u256 u256_zero(void) { cufet_u256 r = {{0,0,0,0}}; return r; }
static cufet_u256 u256_from_u128(unsigned __int128 x) {
    cufet_u256 r; r.v[0] = (unsigned long long)x; r.v[1] = (unsigned long long)(x >> 64); r.v[2] = 0; r.v[3] = 0; return r;
}
static int u256_is_zero(cufet_u256 a) { return (a.v[0] | a.v[1] | a.v[2] | a.v[3]) == 0ULL; }
static int u256_cmp(cufet_u256 a, cufet_u256 b) {
    for (int i = 3; i >= 0; i--) if (a.v[i] != b.v[i]) return a.v[i] < b.v[i] ? -1 : 1;
    return 0;
}
static cufet_u256 u256_add(cufet_u256 a, cufet_u256 b) {
    cufet_u256 r; unsigned __int128 c = 0;
    for (int i = 0; i < 4; i++) { unsigned __int128 s = (unsigned __int128)a.v[i] + b.v[i] + c; r.v[i] = (unsigned long long)s; c = s >> 64; }
    return r;
}
static cufet_u256 u256_sub(cufet_u256 a, cufet_u256 b) { /* assumes a >= b */
    cufet_u256 r; unsigned __int128 br = 0;
    for (int i = 0; i < 4; i++) { unsigned __int128 d = (unsigned __int128)a.v[i] - b.v[i] - br; r.v[i] = (unsigned long long)d; br = (d >> 64) & 1ULL; }
    return r;
}
static cufet_u256 u256_mul(cufet_u256 a, cufet_u256 b) {
    unsigned long long acc[8] = {0,0,0,0,0,0,0,0};
    for (int i = 0; i < 4; i++) {
        unsigned __int128 carry = 0;
        for (int j = 0; j < 4; j++) {
            unsigned __int128 cur = (unsigned __int128)acc[i+j] + (unsigned __int128)a.v[i] * b.v[j] + carry;
            acc[i+j] = (unsigned long long)cur; carry = cur >> 64;
        }
        acc[i+4] += (unsigned long long)carry;
    }
    if (acc[4] | acc[5] | acc[6] | acc[7]) cufet_wide_overflow();
    cufet_u256 r; r.v[0]=acc[0]; r.v[1]=acc[1]; r.v[2]=acc[2]; r.v[3]=acc[3]; return r;
}
/* 10^0 to 10^38: every power of ten that 128 bits hold. */
#define CUFET_E19 ((unsigned __int128)10000000000000000000ULL)
static const unsigned __int128 cufet_pow10[39] = {
    1ULL, 10ULL, 100ULL, 1000ULL, 10000ULL, 100000ULL, 1000000ULL, 10000000ULL, 100000000ULL, 1000000000ULL,
    10000000000ULL, 100000000000ULL, 1000000000000ULL, 10000000000000ULL, 100000000000000ULL,
    1000000000000000ULL, 10000000000000000ULL, 100000000000000000ULL, 1000000000000000000ULL, CUFET_E19,
    CUFET_E19 * 10ULL, CUFET_E19 * 100ULL, CUFET_E19 * 1000ULL, CUFET_E19 * 10000ULL, CUFET_E19 * 100000ULL,
    CUFET_E19 * 1000000ULL, CUFET_E19 * 10000000ULL, CUFET_E19 * 100000000ULL, CUFET_E19 * 1000000000ULL,
    CUFET_E19 * 10000000000ULL, CUFET_E19 * 100000000000ULL, CUFET_E19 * 1000000000000ULL,
    CUFET_E19 * 10000000000000ULL, CUFET_E19 * 100000000000000ULL, CUFET_E19 * 1000000000000000ULL,
    CUFET_E19 * 10000000000000000ULL, CUFET_E19 * 100000000000000000ULL, CUFET_E19 * 1000000000000000000ULL,
    CUFET_E19 * 10000000000000000000ULL
};
/* How many bits a number takes; 0 takes none. */
static int cufet_bits128(unsigned __int128 c) {
    unsigned long long hi = (unsigned long long)(c >> 64), lo = (unsigned long long)c;
    return hi ? 128 - __builtin_clzll(hi) : lo ? 64 - __builtin_clzll(lo) : 0;
}
/* At least as many bits as 10^e takes: log2(10) is 3.32193, and 3402/1024 is a little over it. */
static int cufet_pow10_bits(int e) { return ((e * 3402) >> 10) + 1; }

/* Split into 32-bit digits, one 64-by-32 division a digit: Knuth's algorithm D (TAOCP 4.3.1). It was
   one BIT at a time, 256 steps whatever the numbers, and a division of two numbers did it up to four
   times: 20 microseconds for `n / 3`, where the interpreter runs the whole loop round it in 3. */
static void u256_divmod(cufet_u256 num, cufet_u256 den, cufet_u256* quo, cufet_u256* rem) {
    if (!(num.v[2] | num.v[3] | den.v[2] | den.v[3])) {
        unsigned __int128 a = ((unsigned __int128)num.v[1] << 64) | num.v[0];
        unsigned __int128 b = ((unsigned __int128)den.v[1] << 64) | den.v[0], q = a / b;
        *quo = u256_from_u128(q); *rem = u256_from_u128(a - q * b);
        return;
    }
    if (u256_cmp(num, den) < 0) { *quo = u256_zero(); *rem = num; return; }
    unsigned int u[9], v[8], q[8] = {0,0,0,0,0,0,0,0};
    int m = 8, n = 8;
    for (int i = 0; i < 8; i++) {
        u[i] = (unsigned int)(num.v[i >> 1] >> (32 * (i & 1)));
        v[i] = (unsigned int)(den.v[i >> 1] >> (32 * (i & 1)));
    }
    while (n > 1 && v[n - 1] == 0) n--;
    while (m > n && u[m - 1] == 0) m--;
    if (n == 1) {
        unsigned long long r = 0;
        for (int i = m - 1; i >= 0; i--) {
            unsigned long long at = (r << 32) | u[i];
            q[i] = (unsigned int)(at / v[0]); r = at % v[0];
        }
        *rem = u256_from_u128(r);
    } else {
        /* Shifted up until the divisor's first digit has its top bit set, so a guessed digit is at
           most two too large. */
        int s = __builtin_clz(v[n - 1]);
        for (int i = n - 1; i > 0; i--) v[i] = (v[i] << s) | (unsigned int)((unsigned long long)v[i - 1] >> (32 - s));
        v[0] <<= s;
        u[m] = (unsigned int)((unsigned long long)u[m - 1] >> (32 - s));
        for (int i = m - 1; i > 0; i--) u[i] = (u[i] << s) | (unsigned int)((unsigned long long)u[i - 1] >> (32 - s));
        u[0] <<= s;
        for (int j = m - n; j >= 0; j--) {
            unsigned long long two = ((unsigned long long)u[j + n] << 32) | u[j + n - 1];
            unsigned long long guess = two / v[n - 1], left = two % v[n - 1];
            while ((guess >> 32) || guess * v[n - 2] > ((left << 32) | u[j + n - 2])) {
                guess--; left += v[n - 1];
                if (left >> 32) break;
            }
            unsigned long long carry = 0, borrow = 0;
            for (int i = 0; i < n; i++) {
                unsigned long long p = guess * v[i] + carry, d = (unsigned long long)u[i + j] - (p & 0xFFFFFFFFULL) - borrow;
                u[i + j] = (unsigned int)d; borrow = (d >> 32) & 1ULL; carry = p >> 32;
            }
            unsigned long long top = (unsigned long long)u[j + n] - carry - borrow;
            u[j + n] = (unsigned int)top;
            if ((top >> 32) & 1ULL) {                                   /* one too large after all: put one back */
                guess--; carry = 0;
                for (int i = 0; i < n; i++) {
                    unsigned long long t = (unsigned long long)u[i + j] + v[i] + carry;
                    u[i + j] = (unsigned int)t; carry = t >> 32;
                }
                u[j + n] += (unsigned int)carry;
            }
            q[j] = (unsigned int)guess;
        }
        cufet_u256 r = {{0,0,0,0}};
        for (int i = 0; i < n; i++) {
            unsigned int digit = (u[i] >> s) | (unsigned int)((unsigned long long)u[i + 1] << (32 - s));
            r.v[i >> 1] |= (unsigned long long)digit << (32 * (i & 1));
        }
        *rem = r;
    }
    cufet_u256 whole = {{0,0,0,0}};
    for (int i = 0; i < 8; i++) whole.v[i >> 1] |= (unsigned long long)q[i] << (32 * (i & 1));
    *quo = whole;
}
/* A 128-bit number times another: four products of 64 bits, nothing to overflow. */
static cufet_u256 u256_mul_u128(unsigned __int128 a, unsigned __int128 b) {
    unsigned long long a0 = (unsigned long long)a, a1 = (unsigned long long)(a >> 64);
    unsigned long long b0 = (unsigned long long)b, b1 = (unsigned long long)(b >> 64);
    unsigned __int128 low = (unsigned __int128)a0 * b0, high = (unsigned __int128)a1 * b1;
    unsigned __int128 one = (unsigned __int128)a1 * b0, two = (unsigned __int128)a0 * b1;
    unsigned __int128 mid = (low >> 64) + (unsigned long long)one + (unsigned long long)two;
    high += (one >> 64) + (two >> 64) + (mid >> 64);
    cufet_u256 r;
    r.v[0] = (unsigned long long)low;  r.v[1] = (unsigned long long)mid;
    r.v[2] = (unsigned long long)high; r.v[3] = (unsigned long long)(high >> 64);
    return r;
}
static cufet_u256 u256_pow10(int e) {
    return e <= 38 ? u256_from_u128(cufet_pow10[e]) : u256_mul_u128(cufet_pow10[38], cufet_pow10[e - 38]);
}

/* ───────── Software decimal: bit-identical to .NET System.Decimal ───────── */
typedef struct { unsigned __int128 coef; int scale; int sign; } CufetDec;

/* 2^96 - 1 = decimal.MaxValue coefficient */
static const cufet_u256 CUFET_DEC_MAX = {{0xFFFFFFFFFFFFFFFFULL, 0x00000000FFFFFFFFULL, 0ULL, 0ULL}};

static CufetDec cufet_dec_made(unsigned __int128 coef, int scale, int sign) {
    CufetDec d; d.coef = coef; d.scale = scale; d.sign = coef == 0 ? 0 : sign; return d;   /* zero is unsigned */
}
/* Reduce (coef, scale, sign) to canonical form, dropping low digits with round-half-even.
   'inexact' is the division sticky bit: a nonzero true remainder below coef's least digit. */
static CufetDec cufet_dec_reduce(cufet_u256 coef, int scale, int sign, int inexact, int line) {
    for (;;) {
        /* What does not fit in 96 bits: 10^d must be larger than this for d dropped digits to do. */
        cufet_u256 over = {{ (coef.v[1] >> 32) | (coef.v[2] << 32), (coef.v[2] >> 32) | (coef.v[3] << 32), coef.v[3] >> 32, 0ULL }};
        int d = scale > 28 ? scale - 28 : 0;
        if (over.v[0] | over.v[1] | over.v[2]) {
            /* The fewest digits it could be, from its length in bits (1233/4096 is a little under
               log10(2)), and then up to one more. */
            int bits = over.v[2] ? 128 + cufet_bits128(over.v[2])
                                 : cufet_bits128(((unsigned __int128)over.v[1] << 64) | over.v[0]);
            int least = (((bits - 1) * 1233) >> 12) + 1;
            if (d < least) d = least;
            while (u256_cmp(over, u256_pow10(d)) >= 0) d++;
        }
        if (d == 0) return cufet_dec_made(((unsigned __int128)coef.v[1] << 64) | coef.v[0], scale, sign);
        if (d > scale) cufet_decimal_overflow(line);
        cufet_u256 p = u256_pow10(d), q, r;
        u256_divmod(coef, p, &q, &r);
        int c = u256_cmp(u256_add(r, r), p);                            /* round the dropped tail half-to-even */
        scale -= d;
        if (c > 0 || (c == 0 && (inexact || (q.v[0] & 1ULL)))) {
            q = u256_add(q, u256_from_u128(1));
            if (u256_cmp(q, CUFET_DEC_MAX) > 0) { coef = q; inexact = 0; continue; }  /* e.g. 999..9 -> 1000..0 */
        }
        return cufet_dec_made(((unsigned __int128)q.v[1] << 64) | q.v[0], scale, sign);
    }
}
static CufetDec cufet_dec_fit(unsigned __int128 coef, int scale, int sign, int line) {
    if (scale <= 28 && !(coef >> 96)) return cufet_dec_made(coef, scale, sign);
    return cufet_dec_reduce(u256_from_u128(coef), scale, sign, 0, line);
}

static CufetDec cufet_dec_lit(unsigned long long hi, unsigned long long lo, int scale, int sign) {
    CufetDec d; d.coef = ((unsigned __int128)hi << 64) | lo; d.scale = scale; d.sign = (d.coef == 0) ? 0 : sign; return d;
}
static CufetDec cufet_dec_from_ll(long long v) {
    CufetDec d; d.scale = 0;
    if (v < 0) { d.sign = 1; d.coef = (unsigned __int128)(-(unsigned long long)v); }
    else       { d.sign = 0; d.coef = (unsigned __int128)(unsigned long long)v; }
    if (d.coef == 0) d.sign = 0;
    return d;
}
/* A `number` on its way INTO foreign source. Range-checked, never truncated: C is being handed a
   64-bit integer, and a decimal that is fractional or too large is a mistake in the program rather
   than something to round off quietly. Raised as an ordinary catchable exception, the same class as
   a divide by zero — see cufet_raise. The interpreter checks identically before it marshals. */
static void cufet_raise(const char* msg);
static const char* cufet_msgf(const char* fmt, ...);
static const char* cufet_text_from_dec(CufetDec d);
static long long cufet_foreign_ll(CufetDec d, int line) {
    /* ⚠ The ORIGINAL, kept for the message. Scaling `d` down in place and reporting that prints
       3.50 as "3.5" — a different sentence from the one the interpreter produces for the same
       program, which the oracle compares as strictly as it compares answers. */
    CufetDec as_written = d;
    for (int s = d.scale; s > 0; s--) {
        if (d.coef % 10 != 0)
            cufet_raise(cufet_msgf("Foreign source takes whole numbers, but got %s. This happened on line %d.",
                                   cufet_text_from_dec(as_written), line));   /* ForeignC.WholeArgumentMessage */
        d.coef /= 10; d.scale--;
    }
    if (d.coef > (unsigned __int128)9223372036854775807ULL + (d.sign ? 1u : 0u))
        cufet_raise(cufet_msgf("%s is too large to hand to foreign source. This happened on line %d.",
                               cufet_text_from_dec(as_written), line));       /* ForeignC.LargeArgumentMessage */
    unsigned long long m = (unsigned long long)d.coef;
    return d.sign ? -(long long)m : (long long)m;
}
/* A number as a whole one, truncated toward zero. Past what 64 bits hold it stays at the edge and
   never wraps: `item 4294967297 of xs` read item 1. The interpreter's twin is WholeNumbers.Of. */
static long long cufet_to_int(CufetDec d) {
    unsigned __int128 c = d.scale == 0 ? d.coef : d.coef / cufet_pow10[d.scale];
    long long v = c > (unsigned __int128)CUFET_END ? CUFET_END : (long long)c;
    return d.sign ? -v : v;
}

/* Both coefficients at the finer of the two scales, when that leaves them under 2^127, so that their
   sum fits too. Numbers of any ordinary size do; 0 when they are too long and need 256 bits. */
static int cufet_dec_align(CufetDec a, CufetDec b, unsigned __int128* ca, unsigned __int128* cb, int* scale) {
    *ca = a.coef; *cb = b.coef; *scale = a.scale;
    if (a.scale == b.scale) return 1;
    int up = b.scale - a.scale;
    if (up > 0) {
        *scale = b.scale;
        if (cufet_bits128(a.coef) + cufet_pow10_bits(up) > 127) return 0;
        *ca = a.coef * cufet_pow10[up];
    } else {
        if (cufet_bits128(b.coef) + cufet_pow10_bits(-up) > 127) return 0;
        *cb = b.coef * cufet_pow10[-up];
    }
    return 1;
}
static CufetDec cufet_add_signed(CufetDec a, CufetDec b, int line) {
    unsigned __int128 na, nb; int s;
    if (cufet_dec_align(a, b, &na, &nb, &s)) {
        if (a.sign == b.sign) return cufet_dec_fit(na + nb, s, a.sign, line);
        return na >= nb ? cufet_dec_fit(na - nb, s, a.sign, line) : cufet_dec_fit(nb - na, s, b.sign, line);
    }
    cufet_u256 ca = u256_mul_u128(a.coef, cufet_pow10[s - a.scale]);
    cufet_u256 cb = u256_mul_u128(b.coef, cufet_pow10[s - b.scale]);
    if (a.sign == b.sign) return cufet_dec_reduce(u256_add(ca, cb), s, a.sign, 0, line);
    return u256_cmp(ca, cb) >= 0 ? cufet_dec_reduce(u256_sub(ca, cb), s, a.sign, 0, line)
                                 : cufet_dec_reduce(u256_sub(cb, ca), s, b.sign, 0, line);
}
static CufetDec cufet_add(CufetDec a, CufetDec b, int line) { return cufet_add_signed(a, b, line); }
static CufetDec cufet_sub(CufetDec a, CufetDec b, int line) { b.sign = (b.coef == 0) ? 0 : !b.sign; return cufet_add_signed(a, b, line); }
static CufetDec cufet_mul(CufetDec a, CufetDec b, int line) {
    if (!((a.coef | b.coef) >> 64))
        return cufet_dec_fit((unsigned __int128)(unsigned long long)a.coef * (unsigned long long)b.coef,
                             a.scale + b.scale, a.sign ^ b.sign, line);
    return cufet_dec_reduce(u256_mul_u128(a.coef, b.coef), a.scale + b.scale, a.sign ^ b.sign, 0, line);
}
static CufetDec cufet_neg(CufetDec a) { a.sign = (a.coef == 0) ? 0 : !a.sign; return a; }
static int cufet_cmp(CufetDec a, CufetDec b) {
    if (a.coef == 0 && b.coef == 0) return 0;
    if (a.coef == 0) return b.sign ? 1 : -1;
    if (b.coef == 0) return a.sign ? -1 : 1;
    if (a.sign != b.sign) return a.sign ? -1 : 1;
    unsigned __int128 na, nb; int s, c;
    if (cufet_dec_align(a, b, &na, &nb, &s)) c = na < nb ? -1 : na > nb;
    else c = u256_cmp(u256_mul_u128(a.coef, cufet_pow10[s - a.scale]), u256_mul_u128(b.coef, cufet_pow10[s - b.scale]));
    return a.sign ? -c : c;
}
/* On to the next number of a range, or 0 when there is none: past the largest number a range is over,
   whatever it runs to. ★ Asked with a subtraction, which cannot itself overflow, and only once a side is
   past half the largest — no smaller pair can reach it. */
static int cufet_range_next(CufetDec* n, CufetDec step) {
    if (((n->coef | step.coef) >> 95) && !n->sign) {
        CufetDec largest = { (((unsigned __int128)1) << 96) - 1, 0, 0 };
        if (cufet_cmp(cufet_sub(largest, *n, 0), step) < 0) return 0;
    }
    *n = cufet_add(*n, step, 0);
    return 1;
}

/* `Exit.` / `Exit with N.` — end the program with a chosen status.
   ★★ This mirrors the ending of cufet_raise exactly, minus the message: this thread's pending
   unmakers run BEFORE exit(), so choosing to leave early is not the one way out that skips a
   destructor. exit() flushes and closes what the C runtime owns, which is why files need no
   separate pass here — the same note cufet_raise carries a few lines up.
   ⚠ The range is checked HERE because a computed status is only known now; a literal one was
   already refused by the type checker. The message names no value on purpose — the two backends
   format a fractional number through different code, and a message that quoted it could differ
   in a digit while being right about everything that matters. */
static void cufet_exit(CufetDec status, int line) {
    long long n = cufet_to_int(status);
    if (cufet_cmp(cufet_dec_from_ll(n), status) != 0 || n < 0 || n > 255)
        cufet_raise(cufet_msgf("an exit status must be a whole number from 0 to 255 (line %d).", line));
    cufet_run_unmakers_to(0);
    exit((int)n);
}

/* Minimal form, the way .NET leaves a decimal DIVISION: 11/10 is 1.1 at scale 1, not
   1.1000...0 at scale 28. Trailing zeros are invisible when printed (cufet_format_number
   strips them too), so a difference here hides until some LATER operation on the value
   overflows at one scale and not the other — which is exactly how it was found. */
static CufetDec cufet_dec_strip(CufetDec d) {
    if (d.coef == 0) return d;
    /* Sixteen zeros, then eight, four, two, one. Ending in k of them needs k low bits clear, which
       turns most numbers away without dividing. */
    for (int k = 16; k > 0; k >>= 1) {
        if (d.scale < k || ((unsigned long long)d.coef & ((1ULL << k) - 1ULL))) continue;
        unsigned __int128 q = d.coef / cufet_pow10[k];
        if (q * cufet_pow10[k] == d.coef) { d.coef = q; d.scale -= k; }
    }
    return d;
}
static CufetDec cufet_div(CufetDec a, CufetDec b, int line) {
    if (b.coef == 0) cufet_raise(cufet_msgf("Division by zero on line %d.", line));
    if (a.coef == 0) return cufet_dec_made(0, 0, 0);
    int rsign = a.sign ^ b.sign;
    if (a.scale >= b.scale && !((a.coef | b.coef) >> 64)) {              /* 12 / 4: nothing over, so nothing to work out */
        unsigned long long x = (unsigned long long)a.coef, y = (unsigned long long)b.coef;
        if (x % y == 0) return cufet_dec_strip(cufet_dec_made(x / y, a.scale - b.scale, rsign));
    }
    /* Compute value * 10^28, then reduce. e is never negative: a scale is at most 28.
       A large number over one with many places does not fit 256 bits at 28 places (1e25 divided by
       1.0000000000000000000000000001 stopped the program). `places` is then fewer, which loses
       nothing: the quotient is far past 96 bits there, and reduce drops those digits anyway. */
    int e = (b.scale - a.scale) + 28, places = 28, room = 256 - cufet_bits128(a.coef);
    while (cufet_pow10_bits(e) > room) { e--; places--; }
    cufet_u256 num = e <= 38 ? u256_mul_u128(a.coef, cufet_pow10[e]) : u256_mul(u256_from_u128(a.coef), u256_pow10(e));
    cufet_u256 den = u256_from_u128(b.coef), Q, R;
    u256_divmod(num, den, &Q, &R);
    if (places == 28 && u256_cmp(Q, CUFET_DEC_MAX) <= 0) {
        /* Result fits at scale 28: round the sub-unit remainder half-to-even HERE,
           because cufet_dec_reduce only rounds when it must drop digits (d>0), and
           here there are none to drop. 2R vs den decides; tie -> even coefficient.
           (When Q does NOT fit, reduce drops digits and folds R in as a sticky bit.) */
        int c = u256_cmp(u256_add(R, R), den);
        if (c > 0 || (c == 0 && (Q.v[0] & 1ULL))) Q = u256_add(Q, u256_from_u128(1));
        return cufet_dec_strip(cufet_dec_reduce(Q, 28, rsign, 0, line));
    }
    return cufet_dec_strip(cufet_dec_reduce(Q, places, rsign, !u256_is_zero(R), line));
}
static CufetDec cufet_mod(CufetDec a, CufetDec b, int line) {           /* remainder, sign of dividend */
    if (b.coef == 0) cufet_raise(cufet_msgf("Modulo by zero on line %d.", line));
    /* ★ The remainder itself, exact, at the finer of the two scales. It was a - trunc(a/b)*b, and a
       quotient past 96 bits rounded in that product: 79228162514264337593543950335 % 0.7 came out near
       1e28. It always fits: it is no larger than a, and smaller than b, and one of them is unscaled. */
    unsigned __int128 na, nb; int s;
    if (cufet_dec_align(a, b, &na, &nb, &s)) {
        if (!((na | nb) >> 64)) return cufet_dec_made((unsigned long long)na % (unsigned long long)nb, s, a.sign);
        return cufet_dec_fit(na % nb, s, a.sign, line);
    }
    cufet_u256 Q, R;
    u256_divmod(u256_mul_u128(a.coef, cufet_pow10[s - a.scale]), u256_mul_u128(b.coef, cufet_pow10[s - b.scale]), &Q, &R);
    return cufet_dec_reduce(R, s, a.sign, 0, line);
}

/* Format matches the interpreter: strip trailing zeros, then plain decimal digits. */
static void cufet_format_number(char* buf, size_t bufsz, CufetDec d) {
    if (d.coef == 0) { snprintf(buf, bufsz, "0"); return; }
    d = cufet_dec_strip(d);
    int scale = d.scale;
    char ds[40]; int n = 0;                                             /* least-significant first */
    unsigned long long low = (unsigned long long)(d.coef % CUFET_E19), high = (unsigned long long)(d.coef / CUFET_E19);
    while (low > 0) { ds[n++] = (char)('0' + (int)(low % 10)); low /= 10; }
    if (high > 0) while (n < 19) ds[n++] = '0';
    while (high > 0) { ds[n++] = (char)('0' + (int)(high % 10)); high /= 10; }
    char out[64]; int p = 0;
    if (d.sign) out[p++] = '-';
    if (scale == 0) {
        for (int i = n - 1; i >= 0; i--) out[p++] = ds[i];
    } else if (n > scale) {
        for (int i = n - 1; i >= scale; i--) out[p++] = ds[i];         /* integer part */
        out[p++] = '.';
        for (int i = scale - 1; i >= 0; i--) out[p++] = ds[i];         /* fractional part */
    } else {
        out[p++] = '0'; out[p++] = '.';
        for (int z = 0; z < scale - n; z++) out[p++] = '0';            /* leading fractional zeros */
        for (int i = n - 1; i >= 0; i--) out[p++] = ds[i];
    }
    out[p] = '\0';
    snprintf(buf, bufsz, "%s", out);
}
/* A bit pattern: unsigned, at most 64 bits. `base` is the display base ('x', 'o' or 'b') —
   a pattern shows itself in the base it was written in — and `width` is the bit width the
   literal's digits spelled out, which is what `not` flips within and what pads the display.
   Both ride on the value rather than the type, so every bits value is assignable to any other. */
typedef struct { unsigned long long value; char base; int width; } CufetBits;

/* write_ = format inline (no newline), for nested printing inside records/objects/series.
   print_ = write_ + newline, for a top-level State. */
/* Every write_ puts its letters here: onto the output, or into the text `converted to text` is making
   of a record, an object, a series or a map. One set of functions says what a value looks like, so what
   a hole holds and what `State` prints cannot differ.
   ⚠ A write runs no code of the program's own, so one text is never begun inside another. Each thread
   has 256 letters of its own; a longer text grows onto the heap, and gives it back when it is made. */
static _Thread_local char cufet_made_own[256];
static _Thread_local char* cufet_made = NULL;
static _Thread_local size_t cufet_made_n = 0, cufet_made_cap = 0;
static _Thread_local int cufet_making = 0;
static void cufet_put(const char* s) {
    if (!cufet_making) { fputs(s, stdout); return; }
    size_t n = strlen(s);
    if (cufet_made_n + n > cufet_made_cap) {
        size_t cap = cufet_made_cap * 2;
        while (cap < cufet_made_n + n) cap *= 2;
        char* more = (char*)malloc(cap);
        if (!more) { fprintf(stderr, "out of memory\n"); exit(1); }
        memcpy(more, cufet_made, cufet_made_n);
        if (cufet_made != cufet_made_own) free(cufet_made);
        cufet_made = more; cufet_made_cap = cap;
    }
    memcpy(cufet_made + cufet_made_n, s, n);
    cufet_made_n += n;
}
static void cufet_text_begin(void) { cufet_made = cufet_made_own; cufet_made_cap = sizeof(cufet_made_own); cufet_made_n = 0; cufet_making = 1; }
static const char* cufet_text_end(void) {
    char* s = (char*)cufet_arena_alloc(cufet_made_n + 1);
    memcpy(s, cufet_made, cufet_made_n); s[cufet_made_n] = '\0';
    if (cufet_made != cufet_made_own) free(cufet_made);
    cufet_making = 0;
    return s;
}
static void cufet_write_number(CufetDec d) { char b[64]; cufet_format_number(b, sizeof(b), d); cufet_put(b); }
static void cufet_write_fact(int b) { cufet_put(b ? "true" : "false"); }
static void cufet_write_text(const char* s) { cufet_put(s); }
/* The series and maps a print or a heap free is inside, innermost last; and, for a deep copy, each
   with the copy being made of it. An object that holds itself through a series (a node put into its
   own kids) makes a cycle, and a walk that met a container it is already inside never ended: the
   program ran out of stack (2026-12-11). A print shows `(…)` there, a copy points back to the copy
   being made, and a free leaves it to the walk already freeing it.
   ⚠ Each thread has 32 places of its own, so a walk no deeper than that allocates nothing; one that
   goes deeper grows onto the heap, and gives it back when it ends. Grown and kept, it leaked from
   every task's thread (LeakSanitizer, 2026-12-11). */
#define CUFET_WALK_OWN 32
static _Thread_local const void* cufet_walk_own[CUFET_WALK_OWN];
static _Thread_local void* cufet_walk_made_own[CUFET_WALK_OWN];
static _Thread_local const void** cufet_walk = NULL;
static _Thread_local void** cufet_walk_made = NULL;
static _Thread_local int cufet_walk_n = 0, cufet_walk_cap = 0;
static int cufet_walk_at(const void* p) { for (int i = cufet_walk_n - 1; i >= 0; i--) if (cufet_walk[i] == p) return i; return -1; }
/* A comparison keeps the pair it is inside: the first series, and the second as `made`. */
static int cufet_walk_pair(const void* a, const void* b) { for (int i = cufet_walk_n - 1; i >= 0; i--) if (cufet_walk[i] == a && cufet_walk_made[i] == b) return 1; return 0; }
static void cufet_walk_push(const void* p, void* made) {
    if (cufet_walk_cap == 0) { cufet_walk = cufet_walk_own; cufet_walk_made = cufet_walk_made_own; cufet_walk_cap = CUFET_WALK_OWN; }
    if (cufet_walk_n == cufet_walk_cap) {
        int cap = cufet_walk_cap * 2;
        const void** walk = (const void**)malloc((size_t)cap * sizeof(void*));
        void** made_too = (void**)malloc((size_t)cap * sizeof(void*));
        memcpy((void*)walk, (const void*)cufet_walk, (size_t)cufet_walk_n * sizeof(void*));
        memcpy(made_too, cufet_walk_made, (size_t)cufet_walk_n * sizeof(void*));
        if (cufet_walk != cufet_walk_own) { free((void*)cufet_walk); free(cufet_walk_made); }
        cufet_walk = walk; cufet_walk_made = made_too; cufet_walk_cap = cap;
    }
    cufet_walk[cufet_walk_n] = p; cufet_walk_made[cufet_walk_n] = made; cufet_walk_n++;
}
static void cufet_walk_pop(void) {
    if (--cufet_walk_n == 0 && cufet_walk != cufet_walk_own) {
        free((void*)cufet_walk); free(cufet_walk_made);
        cufet_walk = cufet_walk_own; cufet_walk_made = cufet_walk_made_own; cufet_walk_cap = CUFET_WALK_OWN;
    }
}
/* Digits are padded out to the declared width, so 0x0F prints as 0x0F and not 0xF. A value that
   outgrew its width prints in the smallest width that holds it — nothing is ever truncated.
   Hex digits are canonically uppercase: a computed value has no literal to take its case from. */
static void cufet_format_bits(char* buf, size_t bufsz, CufetBits x) {
    int per = x.base == 'x' ? 4 : (x.base == 'o' ? 3 : 1);
    int declared = (x.width + per - 1) / per;
    char ds[68];
    int n = 0;
    unsigned long long v = x.value;
    if (v == 0) ds[n++] = '0';
    while (v) {
        int d = (int)(v & (unsigned long long)((1 << per) - 1));
        ds[n++] = (char)(d < 10 ? '0' + d : 'A' + d - 10);
        v >>= per;
    }
    char out[80];
    int p = 0;
    out[p++] = '0';
    out[p++] = x.base;
    for (int i = n; i < declared; i++) out[p++] = '0';
    for (int i = n - 1; i >= 0; i--) out[p++] = ds[i];
    out[p] = '\0';
    snprintf(buf, bufsz, "%s", out);
}
static void cufet_write_bits(CufetBits x) { char b[80]; cufet_format_bits(b, sizeof(b), x); cufet_put(b); }
static void cufet_print_number(CufetDec d) { cufet_write_number(d); cufet_nl(); }
static void cufet_print_fact(int b) { cufet_write_fact(b); cufet_nl(); }
static void cufet_print_text(const char* s) { cufet_write_text(s); cufet_nl(); }
static void cufet_print_bits(CufetBits x) { cufet_write_bits(x); cufet_nl(); }

/* The gates. A result carries the LEFT operand's base and width, widened when the value needs
   more room — left because in real bit code the left operand is the accumulator
   (`flags or MASK`, `flags and not MASK`), so it is the thing you will print. Widening rather
   than truncating means nothing ever silently falls off the end. */
static int cufet_bits_minwidth(unsigned long long v) {
    int n = 0;
    while (v) { n++; v >>= 1; }
    return n;
}
static CufetBits cufet_bits_combine(CufetBits left, unsigned long long result) {
    int min = cufet_bits_minwidth(result);
    CufetBits out;
    out.value = result;
    out.base  = left.base;
    out.width = left.width > min ? left.width : min;
    return out;
}
static CufetBits cufet_bits_and(CufetBits a, CufetBits b) { return cufet_bits_combine(a, a.value & b.value); }
static CufetBits cufet_bits_or (CufetBits a, CufetBits b) { return cufet_bits_combine(a, a.value | b.value); }
static CufetBits cufet_bits_xor(CufetBits a, CufetBits b) { return cufet_bits_combine(a, a.value ^ b.value); }
/* Flips every bit WITHIN the value's own width, so not 0xFF is 0x00 and not 0b1010 is 0b0101.
   Unsigned with a known width is precisely why those are the answers rather than a negative. */
static CufetBits cufet_bits_not(CufetBits a) {
    unsigned long long mask = a.width >= 64 ? ~0ULL : ((1ULL << a.width) - 1ULL);
    CufetBits out;
    out.value = (~a.value) & mask;
    out.base  = a.base;
    out.width = a.width;
    return out;
}

/* Arithmetic. The type is unsigned with a 64-bit ceiling, so a result that would go negative or
   need a 65th bit has no representation and RAISES — the same treatment division by zero already
   gets. A value-level failure would ride in the type as `bits or failure` and force an unwrap
   after every masking expression, which is exactly why divide-by-zero is not one. */
static void cufet_bits_overflow(CufetBits a, CufetBits b, const char* op, const char* why, int line) {
    char x[80], y[80];
    cufet_format_bits(x, sizeof(x), a);
    cufet_format_bits(y, sizeof(y), b);
    cufet_raise(cufet_msgf("%s %s %s %s (line %d).", x, op, y, why, line));
}
static CufetBits cufet_bits_add(CufetBits a, CufetBits b, int line) {
    if (a.value > ~0ULL - b.value) cufet_bits_overflow(a, b, "+", "does not fit in 64 bits", line);
    return cufet_bits_combine(a, a.value + b.value);
}
static CufetBits cufet_bits_sub(CufetBits a, CufetBits b, int line) {
    if (b.value > a.value) cufet_bits_overflow(a, b, "-", "would be negative, and bits are unsigned", line);
    return cufet_bits_combine(a, a.value - b.value);
}
static CufetBits cufet_bits_mul(CufetBits a, CufetBits b, int line) {
    if (a.value != 0 && b.value > ~0ULL / a.value) cufet_bits_overflow(a, b, "*", "does not fit in 64 bits", line);
    return cufet_bits_combine(a, a.value * b.value);
}
static CufetBits cufet_bits_div(CufetBits a, CufetBits b, int line) {
    if (b.value == 0) cufet_raise(cufet_msgf("Division by zero on line %d.", line));
    return cufet_bits_combine(a, a.value / b.value);
}
static CufetBits cufet_bits_mod(CufetBits a, CufetBits b, int line) {
    if (b.value == 0) cufet_raise(cufet_msgf("Modulo by zero on line %d.", line));
    return cufet_bits_combine(a, a.value % b.value);
}

/* Shifting. The amount arrives as a CufetDec because it counts POSITIONS — a quantity, like the
   3 in "item 3 of s" — so it has to be whole and non-negative.

   Note the >= 64 guards: shifting by at least the operand's width is UNDEFINED BEHAVIOR in C,
   so the answer has to be written out rather than left to the hardware. */
/* <number> converted to hex|binary|octal. Width is the smallest that holds the value, rounded up
   to whole digits of the target base, so 255 becomes 0xFF and 16 becomes 0x10. Raises rather than
   yielding a voidable, matching arithmetic overflow. */
static CufetBits cufet_bits_from_number(CufetDec d, char base_, int line);
static CufetDec cufet_bits_to_number(CufetBits b) {
    CufetDec d;
    d.coef  = (unsigned __int128)b.value;
    d.scale = 0;
    d.sign  = 0;
    return d;
}

/* Whole iff dividing the coefficient down by its scale leaves no remainder. Done on the struct
   so it stays exact and cannot overflow, unlike round-tripping through an int. */
static int cufet_bits_whole(CufetDec d) {
    unsigned __int128 c = d.coef;
    for (int s = d.scale; s > 0; s--) { if (c % 10 != 0) return 0; c /= 10; }
    return 1;
}
static CufetBits cufet_bits_shift(CufetBits a, CufetDec amount, int left, int line) {
    char buf[64];
    if (!cufet_bits_whole(amount)) {
        cufet_format_number(buf, sizeof(buf), amount);
        cufet_raise(cufet_msgf("the shift amount must be a whole number of positions, not %s (line %d).", buf, line));
    }
    if (cufet_cmp(amount, cufet_dec_from_ll(0)) < 0)
        cufet_raise(cufet_msgf("the shift amount cannot be negative — shift the other way instead (line %d).", line));

    /* Clamp before converting: anything past the ceiling behaves identically. */
    int by = cufet_cmp(amount, cufet_dec_from_ll(64)) > 0 ? 65 : (int)cufet_to_int(amount);

    if (!left) {
        CufetBits out;
        out.value = by >= 64 ? 0ULL : (a.value >> by);
        out.base  = a.base;
        out.width = a.width;
        return out;
    }

    if ((by >= 64 && a.value != 0) || (by < 64 && a.value > (~0ULL >> by))) {
        char x[80];
        cufet_format_bits(x, sizeof(x), a);
        cufet_format_number(buf, sizeof(buf), amount);
        cufet_raise(cufet_msgf("%s shifted left by %s does not fit in 64 bits (line %d).", x, buf, line));
    }
    return cufet_bits_combine(a, by >= 64 ? 0ULL : (a.value << by));
}

/* `<bits> at <n> bits` - the same value carried at a STATED width.

   A width is otherwise only ever raised to fit the value, so leading zeros no operand ever held
   could not be produced: `0b0 shifted left by 2` is `0b0`, not `0b000`. This is what lets a
   program choose one - and `0b0 at 3 bits` is how "three zero bits" is spelled.

   Widening is free. Narrowing is refused when it would drop a set bit, because a packer that
   silently loses its high bits writes a file that decodes to garbage. `cufet_bits_minwidth` is
   the same count Interpreter.EvaluateBitsAtWidth computes, so both backends refuse identically. */
static CufetBits cufet_bits_at_width(CufetBits x, CufetDec w, int line) {
    char buf[64];
    if (!cufet_bits_whole(w) || cufet_cmp(w, cufet_dec_from_ll(0)) < 0) {
        cufet_format_number(buf, sizeof(buf), w);
        cufet_raise(cufet_msgf("a stated width must be a whole, non-negative number of bits, not %s (line %d).", buf, line));
    }
    int stated = cufet_cmp(w, cufet_dec_from_ll(64)) > 0 ? 65 : (int)cufet_to_int(w);
    int needed = cufet_bits_minwidth(x.value);
    if (stated < needed)
        cufet_raise(cufet_msgf("%d bits cannot hold this value - it needs %d (line %d). "
                               "Widening is always fine; narrowing is refused when it would drop a set bit. "
                               "Mask with 'and' if dropping them is what you meant.", stated, needed, line));
    x.width = stated;
    return x;
}

static CufetBits cufet_bits_from_number(CufetDec d, char base_, int line) {
    char buf[64];
    if (!cufet_bits_whole(d)) {
        cufet_format_number(buf, sizeof(buf), d);
        cufet_raise(cufet_msgf("only a whole number can become a bit pattern, and %s is not one (line %d).", buf, line));
    }
    if (d.sign) {
        cufet_format_number(buf, sizeof(buf), d);
        cufet_raise(cufet_msgf("%s is negative, and bit patterns are unsigned (line %d).", buf, line));
    }
    /* Compare against 2^64-1 before narrowing, since the coefficient is 128 bits wide. */
    unsigned __int128 whole = d.coef;
    for (int s = d.scale; s > 0; s--) whole /= 10;
    if (whole > (unsigned __int128)~0ULL) {
        cufet_format_number(buf, sizeof(buf), d);
        cufet_raise(cufet_msgf("%s does not fit in 64 bits (line %d).", buf, line));
    }

    unsigned long long value = (unsigned long long)whole;
    int per = base_ == 'x' ? 4 : (base_ == 'o' ? 3 : 1);
    int min = cufet_bits_minwidth(value);
    if (min < 1) min = 1;
    CufetBits out;
    out.value = value;
    out.base  = base_;
    out.width = (min + per - 1) / per * per;   /* whole digits, no partial leading one */
    return out;
}

/* A caught failure (in an In-case-of-failure handler) — T-agnostic, so one handler works
   regardless of which fallible call's T produced the failure. category NULL = absent. */
/* The process's own arguments, behind `the arguments`. Set once at the top of main.
   ★ argv's storage lives as long as the process, exactly as getenv's does, so the series
   points straight at it and copies nothing.
   ⚠ Element zero is never handed out: `cufet script.cufe one two` and `./script one two` must
   give the same program the same arguments, and they disagree about the head. */
static int    cufet_argc = 0;
static char** cufet_argv = 0;
/* Called once at the top of main, because argv can only be had there.
   ★ On POSIX this is the assignment it always was: argv already holds the bytes the caller
   passed, and in a UTF-8 locale those are UTF-8.
   ⚠⚠ On Windows the CRT hands over an argv converted to the ANSI code page, so the real command
   line is fetched WIDE and converted to UTF-8 instead. MEASURED side by side in one process:
   `prog café` gave `café` through the wide path and `caf\xE9` through argv.
   ★ It needs no extra link flag and no entry point of its own — measured: -lshell32 and
   -municode are both unnecessary, so GccInvoker is untouched by this.
   ★ mingw-w64 does not glob, measured: `prog *.dat` reaches both paths as the literal `*.dat`,
   so nothing but the encoding changes here.
   ⚠ The conversion is heap and never freed, deliberately: these live as long as the process, and
   `the arguments` points straight at them rather than copying. Falling back to the CRT's argv on
   any failure keeps a program's arguments ASCII-correct rather than losing them entirely. */
static void cufet_set_args(int argc, char** argv) {
#if defined(_WIN32)
    int wargc = 0;
    LPWSTR* wargv = CommandLineToArgvW(GetCommandLineW(), &wargc);
    if (wargv) {
        char** conv = (char**)malloc((size_t)(wargc > 0 ? wargc : 1) * sizeof(char*));
        if (conv) {
            int done = 0;
            while (done < wargc && (conv[done] = cufet_utf8_heap(wargv[done])) != NULL) done++;
            if (done == wargc) {
                cufet_argc = wargc; cufet_argv = conv;
                LocalFree(wargv);
                return;
            }
            while (done > 0) free(conv[--done]);
            free(conv);
        }
        LocalFree(wargv);
    }
#endif
    cufet_argc = argc; cufet_argv = argv;
}

typedef struct { const char* message; const char* category; } CufetFailure;

/* Two failures are equal when they say the same: one message, and one category or none in both. */
static int cufet_failure_eq(CufetFailure a, CufetFailure b) {
    return strcmp(a.message, b.message) == 0
        && (a.category && b.category ? strcmp(a.category, b.category) == 0 : a.category == b.category);
}

""";

    // Running out of stack. Always emitted: any program can recurse, and the thing this replaces is
    // a program that vanishes without a word. See the block comment inside for why it is CAUGHT
    // rather than predicted — the short version is that every way of predicting it costs more than
    // it is worth, and that was measured rather than reasoned.
    private const string StackGuardRuntime =
"""
/* ── Running out of stack ─────────────────────────────────────────────────────────────────────
   ⚠⚠ A program that recursed past the end of its stack used to VANISH. On Windows: exit code
   0xC00000FD and not one character on either stream. On Linux: a segfault whose only word,
   "Segmentation fault", comes from the SHELL rather than from us — and is gone the moment the
   program is run from anything but an interactive one. The interpreter says what happened; the
   compiled program said nothing at all.

   ★★ It is CAUGHT rather than PREDICTED, and that was measured rather than reasoned. Any per-call
   check has to take the address of a local, and gcc will not reuse the frame of a function whose
   local's address was taken — so any check silently disables tail-call flattening. MEASURED
   2026-09-05, one self-recursive function, gcc -O2, three ways:

       no check at all    flattened into a loop, ran forever on no stack whatsoever
       depth counter      segfault — the counter CAUSED the crash it was meant to report
       headroom check     grew the stack until it tripped — flattening lost

   Both checks turn a program that runs in constant space into one that dies. Asking the operating
   system AFTERWARDS costs nothing per call, so the generated code is byte-for-byte what it was and
   gcc keeps flattening whatever it can.

   ⚠ What that costs instead, and it is not nothing: the message cannot name a function or a line,
   because a signal handler may only call a short list of async-signal-safe things and has no idea
   which Cufet function it was in — and it cannot be caught by `In case of exception`, which the
   interpreted form CAN be. That divergence is deliberate; see DESIGN.md.

   ⚠⚠ Only a fault near THIS THREAD'S OWN STACK is reported this way, and the bounds are read per
   thread because a rabbit runs on its own. Anything else is a genuine bad pointer, and laying a
   calm Cufet sentence over a real crash would be worse than the silence this replaces. When the
   bounds cannot be read, the guard is simply not installed: claiming nothing beats guessing. */
#define CUFET_DEEP_MSG "This program ran out of stack. How deep a program can go depends on where it runs, and this is as far as it could go here.\n"
#if defined(__unix__) || defined(__APPLE__)
#include <signal.h>
#include <unistd.h>
#include <pthread.h>
/* The handler needs a stack of its own — the program's has just run out. Per thread, so a rabbit
   that overflows has somewhere to land too; small, because all it does is write and exit. */
#define CUFET_ALTSTACK 32768
/* The guard region sits just BELOW the mapped stack, so the faulting address is a little past the
   low end rather than inside it. */
#define CUFET_STACK_SLACK 65536
/* ⚠⚠ MALLOC'd, not a `_Thread_local` array, and that is not a style preference. MEASURED
   2026-09-05: as thread-local storage this produced seven AddressSanitizer failures under WSL —
   `failed to deallocate 0x8000 (32768) bytes`, which is this buffer exactly — because a 32 KB
   addition to every thread's static TLS block upsets ASan's teardown. On the heap it is an
   ordinary allocation that ASan understands, and a pthread key hands it back when the thread ends,
   which covers a task that leaves by returning AND one that leaves by longjmp to its pad. */
static pthread_key_t cufet_altstack_key;
static pthread_once_t cufet_altstack_once = PTHREAD_ONCE_INIT;
static _Thread_local char* cufet_stack_lo = 0;
static _Thread_local char* cufet_stack_hi = 0;
static void cufet_drop_altstack(void* block) {
    /* Unregister BEFORE freeing: a signal arriving during teardown must not land on memory that
       has just gone back to the allocator. */
    stack_t off; off.ss_sp = 0; off.ss_size = 0; off.ss_flags = SS_DISABLE;
    sigaltstack(&off, (stack_t*)0);
    free(block);
}
static void cufet_make_altstack_key(void) { pthread_key_create(&cufet_altstack_key, cufet_drop_altstack); }
static void cufet_on_segv(int sig, siginfo_t* info, void* ctx) {
    (void)ctx;
    char* at = info ? (char*)info->si_addr : (char*)0;
    if (cufet_stack_lo && at >= cufet_stack_lo - CUFET_STACK_SLACK && at <= cufet_stack_hi) {
        ssize_t wrote = write(2, CUFET_DEEP_MSG, sizeof(CUFET_DEEP_MSG) - 1);
        (void)wrote;
        _exit(1);
    }
    /* Not ours. Put the default action back and return onto the faulting instruction, so the
       process dies exactly as it would have and a core file still says where. */
    signal(sig, SIG_DFL);
}
static void cufet_watch_stack(void) {
    char* block;
    stack_t ss;
    pthread_once(&cufet_altstack_once, cufet_make_altstack_key);
    block = (char*)malloc(CUFET_ALTSTACK);
    if (!block) return;                       /* no room for a lifeboat — carry on unguarded */
    pthread_setspecific(cufet_altstack_key, block);
    ss.ss_sp = block; ss.ss_size = CUFET_ALTSTACK; ss.ss_flags = 0;
    if (sigaltstack(&ss, (stack_t*)0) != 0) return;
#if defined(__APPLE__)
    {
        char* top = (char*)pthread_get_stackaddr_np(pthread_self());
        size_t size = pthread_get_stacksize_np(pthread_self());
        if (top && size) { cufet_stack_hi = top; cufet_stack_lo = top - size; }
    }
#elif defined(__GLIBC__)
    {
        pthread_attr_t attr; void* addr = 0; size_t size = 0;
        if (pthread_getattr_np(pthread_self(), &attr) == 0) {
            if (pthread_attr_getstack(&attr, &addr, &size) == 0 && addr && size) {
                cufet_stack_lo = (char*)addr;
                cufet_stack_hi = (char*)addr + size;
            }
            pthread_attr_destroy(&attr);
        }
    }
#endif
    if (!cufet_stack_lo) return;   /* bounds unknown — install nothing rather than guess */
    {
        struct sigaction sa; memset(&sa, 0, sizeof(sa));
        sa.sa_sigaction = cufet_on_segv;
        sa.sa_flags = SA_SIGINFO | SA_ONSTACK;
        sigaction(SIGSEGV, &sa, (struct sigaction*)0);
        sigaction(SIGBUS, &sa, (struct sigaction*)0);
    }
}
#elif defined(_WIN32)
/* ⚠ LEAN_AND_MEAN and NOMINMAX before windows.h, because RuntimeSplit copies preprocessor lines
   into the HEADER as well — so whatever this drags in is dragged into the generated program too,
   where a stray `min`/`max` macro would collide with generated code. */
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
static LONG WINAPI cufet_on_overflow(EXCEPTION_POINTERS* info) {
    if (info && info->ExceptionRecord
        && info->ExceptionRecord->ExceptionCode == (DWORD)EXCEPTION_STACK_OVERFLOW) {
        DWORD wrote = 0;
        WriteFile(GetStdHandle(STD_ERROR_HANDLE), CUFET_DEEP_MSG,
                  (DWORD)(sizeof(CUFET_DEEP_MSG) - 1), &wrote, (LPOVERLAPPED)0);
        /* ⚠ TerminateProcess, not ExitProcess. MEASURED: ExitProcess runs the C runtime's shutdown
           — atexit handlers, stream flushes, DLL detach — on the very stack that just ran out, and
           faults partway through. The message came out and the program then reported 0xC0000005,
           an access violation, so a fixed stack overflow looked like a fresh crash. Terminating
           runs none of that. Nothing is lost: stdout is line-buffered to a console and this path
           is a program ending badly, not a program ending. */
        TerminateProcess(GetCurrentProcess(), 1);
    }
    return EXCEPTION_CONTINUE_SEARCH;   /* anything else dies as it always did */
}
/* One filter for the whole process, so unlike the POSIX side there is nothing per thread. */
static void cufet_watch_stack(void) { SetUnhandledExceptionFilter(cufet_on_overflow); }
#else
static void cufet_watch_stack(void) {}
#endif

""";

    // Text runtime. Text is `const char*` and immutable — every operation allocates a fresh
    // result in the current arena (freed at Done.); literals stay static. Trim/parse are
    // ASCII/invariant (matching the interpreter for ASCII input); CASING IS NOT HERE — it needs a
    // Unicode table, so it lives in CaseRuntime, part of the shared runtime every program links.
    private const string TextRuntime =
"""
static const char* cufet_str_concat(const char* a, const char* b) {
    size_t la = strlen(a), lb = strlen(b);
    char* r = (char*)cufet_arena_alloc(la + lb + 1);
    memcpy(r, a, la); memcpy(r + la, b, lb + 1);
    return r;
}
/* Source FILLED and handed back (DESIGN *An axiom's text as a value*). The C twins of
   ForeignC.FillTerm, FillText and FillNumber, and they must agree with them byte for byte. */
static const char* cufet_fill_term(const char* s, const char* hole, int line) {
    int ok = s[0] != '\0' && !(s[0] >= '0' && s[0] <= '9');
    for (const char* p = s; ok && *p; p++)
        ok = (*p >= 'a' && *p <= 'z') || (*p >= 'A' && *p <= 'Z') || (*p >= '0' && *p <= '9') || *p == '_';
    if (!ok)
        cufet_raise(cufet_msgf("'%s' is not a name in C, so it cannot fill the term '%s'. This happened on line %d.",
                               s, hole, line));                              /* ForeignC.TermMessage */
    return s;
}
static const char* cufet_fill_text(const char* s) {
    char* r = (char*)cufet_arena_alloc(strlen(s) * 4 + 3);
    char* o = r;
    *o++ = '"';
    for (const unsigned char* p = (const unsigned char*)s; *p; p++) {
        if      (*p == '\\') { *o++ = '\\'; *o++ = '\\'; }
        else if (*p == '"')  { *o++ = '\\'; *o++ = '"'; }
        else if (*p == '\n') { *o++ = '\\'; *o++ = 'n'; }
        else if (*p == '\t') { *o++ = '\\'; *o++ = 't'; }
        else if (*p == '\r') { *o++ = '\\'; *o++ = 'r'; }
        else if (*p < 0x20 || *p == 0x7F) {   /* three octal digits - cannot run into a digit after */
            *o++ = '\\'; *o++ = (char)('0' + ((*p >> 6) & 7));
            *o++ = (char)('0' + ((*p >> 3) & 7)); *o++ = (char)('0' + (*p & 7));
        }
        else *o++ = (char)*p;
    }
    *o++ = '"'; *o = '\0';
    return r;
}
static const char* cufet_fill_number(CufetDec d) {     /* bracketed when negative: `x-(-5)`, not `x--5` */
    const char* t = cufet_text_from_dec(d);
    return t[0] == '-' ? cufet_str_concat(cufet_str_concat("(", t), ")") : t;
}
static const char* cufet_str_substr(const char* s, int from0, int len) {
    if (len < 0) len = 0;
    char* r = (char*)cufet_arena_alloc((size_t)len + 1);
    memcpy(r, s + from0, (size_t)len); r[len] = '\0';
    return r;
}
/* ── Character positions ──────────────────────────────────────────────────────────────────
   A Cufet character position is a UNICODE CODE POINT, on both backends. Text is stored here as
   UTF-8, so a position is NOT a byte: "héllo" is five characters in six bytes. Counting bytes
   made the compiled program disagree with the interpreted one on every non-ASCII string, which
   the no-divergence rule forbids outright.

   UTF-8 makes the arithmetic cheap. Exactly one byte of each character has a top bit pattern
   other than 10xxxxxx, so counting characters is counting the bytes that are not continuations,
   and no decoding table is needed. See TextPositions in the interpreter for the UTF-16 half of
   the same agreement, and for why the unit is code points and not grapheme clusters. */
static int cufet_u8_len(const char* s) {
    int n = 0;
    for (const unsigned char* p = (const unsigned char*)s; *p; p++)
        if ((*p & 0xC0) != 0x80) n++;
    return n;
}
/* Byte offset at which character number `index` begins, counting from zero. An index at or past
   the end returns the byte length, so a caller can use it as an exclusive bound unguarded. */
static int cufet_u8_offset(const char* s, int index) {
    const unsigned char* p = (const unsigned char*)s;
    int i = 0, n = 0;
    while (p[i] && n < index) {
        i++;
        while ((p[i] & 0xC0) == 0x80) i++;   /* skip this character's continuation bytes */
        n++;
    }
    return i;
}
/* The character index containing byte offset `off` — the inverse, for turning a byte-wise
   search result back into a position someone can hand to `the characters from`. */
static int cufet_u8_index(const char* s, int off) {
    const unsigned char* p = (const unsigned char*)s;
    int n = 0;
    for (int i = 0; i < off && p[i]; i++)
        if ((p[i] & 0xC0) != 0x80) n++;
    return n;
}
/* CUFET_END for `to the end`. It was any negative number, so a computed end below 1 read to the end too. */
static const char* cufet_str_range(const char* s, long long from1, long long to1, int line) {
    if (from1 <= 0) cufet_raise(cufet_msgf("a character position must be 1 or greater — positions start at 1 (line %d).", line));
    int len = cufet_u8_len(s);
    if (to1 > len) to1 = len;                  /* clamp high; 1-based, both ends included */
    if (to1 < from1) return "";
    int from_b = cufet_u8_offset(s, (int)from1 - 1);
    int to_b   = cufet_u8_offset(s, (int)to1);
    return cufet_str_substr(s, from_b, to_b - from_b);
}
static const char* cufet_str_edge(const char* s, long long count, int from_start) {
    int len = cufet_u8_len(s);
    int c = count < 0 ? 0 : (count > len ? len : (int)count);
    if (from_start) return cufet_str_substr(s, 0, cufet_u8_offset(s, c));
    int from_b = cufet_u8_offset(s, len - c);
    return cufet_str_substr(s, from_b, (int)strlen(s) - from_b);
}
static const char* cufet_str_trim(const char* s) {
    const char* start = s;
    while (*start && isspace((unsigned char)*start)) start++;
    const char* end = s + strlen(s);
    while (end > start && isspace((unsigned char)end[-1])) end--;
    size_t n = (size_t)(end - start);
    char* r = (char*)cufet_arena_alloc(n + 1);
    memcpy(r, start, n); r[n] = '\0'; return r;
}
/* Byte-wise, and correct for the same reason the search below is: UTF-8 is self-synchronizing,
   so a byte prefix (or suffix) of a valid text that is itself valid is a character one. */
static int cufet_str_starts(const char* text, const char* affix) {
    size_t n = strlen(affix);
    return strncmp(text, affix, n) == 0;
}
static int cufet_str_ends(const char* text, const char* affix) {
    size_t t = strlen(text), n = strlen(affix);
    return n <= t && memcmp(text + (t - n), affix, n) == 0;
}
static int cufet_str_find(const char* text, const char* sub) {
    /* The SEARCH is byte-wise and that is correct — UTF-8 is self-synchronizing, so one
       character's bytes can never occur inside another and a byte match is a character match.
       Only the POSITION it reports has to be converted, from bytes to characters. */
    const char* p = strstr(text, sub);
    return p ? cufet_u8_index(text, (int)(p - text)) + 1 : 0;   /* 1-based; 0 = not found */
}
/* Splits s on each non-overlapping occurrence of delim, keeping empty parts (C# string.Split
   with StringSplitOptions.None): N hits -> N+1 arena-allocated substrings, written to *out.
   Delimiter-not-found -> one part (the whole string); "" -> one empty part. */
static int cufet_str_split(const char* s, const char* delim, const char*** out, int line) {
    size_t dl = strlen(delim);
    if (dl == 0) cufet_raise(cufet_msgf("'split by' needs a non-empty delimiter (line %d).", line));
    int count = 1;
    for (const char* p = s; (p = strstr(p, delim)) != NULL; p += dl) count++;
    const char** arr = (const char**)cufet_arena_alloc((size_t)count * sizeof(const char*));
    int idx = 0; const char* start = s; const char* p;
    while ((p = strstr(start, delim)) != NULL) {
        size_t len = (size_t)(p - start);
        char* part = (char*)cufet_arena_alloc(len + 1);
        memcpy(part, start, len); part[len] = '\0';
        arr[idx++] = part;
        start = p + dl;
    }
    { size_t len = strlen(start); char* part = (char*)cufet_arena_alloc(len + 1);
      memcpy(part, start, len); part[len] = '\0'; arr[idx++] = part; }
    *out = arr;
    return count;
}
static const char* cufet_str_replace(const char* s, const char* olds, const char* news, int line) {
    size_t lo = strlen(olds);
    if (lo == 0) cufet_raise(cufet_msgf("'replace' needs a non-empty target (line %d).", line));
    size_t ln = strlen(news), ls = strlen(s), count = 0;
    const char* p = s;
    while ((p = strstr(p, olds))) { count++; p += lo; }
    char* r = (char*)cufet_arena_alloc(ls + count * ln + 1);   /* upper bound */
    char* w = r; p = s; const char* q;
    while ((q = strstr(p, olds))) {
        memcpy(w, p, (size_t)(q - p)); w += (q - p);
        memcpy(w, news, ln); w += ln;
        p = q + lo;
    }
    strcpy(w, p);
    return r;
}
static const char* cufet_text_from_dec(CufetDec d) {
    char buf[64]; cufet_format_number(buf, sizeof(buf), d);
    size_t n = strlen(buf); char* r = (char*)cufet_arena_alloc(n + 1);
    memcpy(r, buf, n + 1); return r;
}
/* text -> number: trim, then accept the literal's shape, -?\d+(\.\d+)?([eE][+-]?\d+)?, and ROUND
   what does not fit exactly — to 28 places or 29 digits, half to even — so a text converts to what
   the same literal means. A port of .NET's TryParseNumber + TryNumberToDecimal (release/10.0),
   which is what the interpreter calls; the names are theirs, so the two can be read side by side.
   Returns 1 and writes *out on success; 0 (unparseable, or larger than a number holds) otherwise. */
static int cufet_parse_number(const char* s, CufetDec* out) {
    while (*s && isspace((unsigned char)*s)) s++;
    const char* end = s + strlen(s);
    while (end > s && isspace((unsigned char)end[-1])) end--;
    if (end == s) return 0;
    const char* p = s; int sign = 0;
    if (*p == '-') { sign = 1; p++; }
    if (p == end || *p < '0' || *p > '9') return 0;
    /* The digit buffer: leading zeros dropped, at most 30 kept, a non-zero one past that noted. */
    char digits[31]; int digCount = 0, hasNonZeroTail = 0, nonZero = 0, decimal = 0;
    long long scale = 0;   /* where the point falls, counted from the first kept digit */
    for (;;) {
        if (p < end && *p >= '0' && *p <= '9') {
            if (*p != '0' || nonZero) {
                if (digCount < 30) digits[digCount] = *p; else if (*p != '0') hasNonZeroTail = 1;
                if (!decimal) scale++;
                digCount++; nonZero = 1;
            } else if (decimal) scale--;
            p++;
        } else if (p < end && *p == '.' && !decimal) {
            p++;
            if (p == end || *p < '0' || *p > '9') return 0;
            decimal = 1;
        } else break;
    }
    digits[digCount < 30 ? digCount : 30] = 0;
    if (p < end && (*p == 'e' || *p == 'E')) {
        p++; int negExp = 0;
        if (p < end && (*p == '+' || *p == '-')) { negExp = *p == '-'; p++; }
        if (p == end || *p < '0' || *p > '9') return 0;
        long long exp = 0; int huge = 0;
        while (p < end && *p >= '0' && *p <= '9') {
            if (!huge) { if (exp >= 100000000) huge = 1; else exp = exp * 10 + (*p - '0'); }
            p++;
        }
        if (huge) { exp = 2147483647LL; scale = 0; }
        scale += negExp ? -exp : exp;
    }
    if (p != end) return 0;

    const char* q = digits; long long e = scale; unsigned c = (unsigned char)*q;
    if (c == 0) {
        out->coef = 0; out->scale = (int)(-e < 0 ? 0 : -e > 28 ? 28 : -e); out->sign = 0;
        return 1;
    }
    if (e > 29) return 0;
    uint64_t low64 = 0;
    while (e > -28) {
        e--;
        low64 = low64 * 10 + (c - '0');
        c = (unsigned char)*++q;
        if (low64 >= UINT64_MAX / 10) break;
        if (c == 0) {
            while (e > 0) { e--; low64 *= 10; if (low64 >= UINT64_MAX / 10) break; }
            break;
        }
    }
    uint32_t high = 0;
    while ((e > 0 || (c != 0 && e > -28)) &&
           (high < UINT32_MAX / 10 || (high == UINT32_MAX / 10 &&
               (low64 < 0x9999999999999999ULL || (low64 == 0x9999999999999999ULL && c <= '5'))))) {
        uint64_t tmpLow = (uint64_t)(uint32_t)low64 * 10u;
        uint64_t tmp64 = (uint64_t)(uint32_t)(low64 >> 32) * 10u + (tmpLow >> 32);
        low64 = (uint32_t)tmpLow + (tmp64 << 32);
        high = (uint32_t)(tmp64 >> 32) + high * 10;
        if (c != 0) {
            c -= '0';
            low64 += c;
            if (low64 < c) high++;
            c = (unsigned char)*++q;
        }
        e--;
    }
    if (c >= '5') {
        int roundUp = 1;
        if (c == '5' && (low64 & 1) == 0) {
            /* Exactly half, on an even digit: stays, unless anything past the 5 is not zero. */
            c = (unsigned char)*++q;
            int hasZeroTail = !hasNonZeroTail;
            while (c != 0 && hasZeroTail) { hasZeroTail &= c == '0'; c = (unsigned char)*++q; }
            if (hasZeroTail) roundUp = 0;
        }
        if (roundUp && ++low64 == 0 && ++high == 0) {
            low64 = 0x999999999999999AULL; high = UINT32_MAX / 10; e++;
        }
    }
    if (e > 0) return 0;                       /* > decimal.MaxValue -> unparseable */
    if (e <= -29) { out->coef = 0; out->scale = 28; out->sign = 0; return 1; }
    out->coef = ((unsigned __int128)high << 64) | low64; out->scale = (int)-e;
    out->sign = (out->coef == 0) ? 0 : sign;
    return 1;
}

""";

    // File I/O runtime (sub-slice A): whole-file read/write + path checks. Results are arena-
    // allocated (text buffers, line arrays) and freed at Done. OS errors (errno) become Cufet
    // failure values with a deterministic, path-templated message matching the interpreter.
    private const string FileRuntime =
"""
/* Arena-format a one-%s-arg message (deterministic; no host-specific strerror text). */
static const char* cufet_arena_msg(const char* fmt, const char* arg) {
    int n = snprintf(NULL, 0, fmt, arg);
    if (n < 0) n = 0;
    char* buf = (char*)cufet_arena_alloc((size_t)n + 1);
    snprintf(buf, (size_t)n + 1, fmt, arg);
    return buf;
}
/* errno -> Cufet failure (category + templated message), matching the interpreter's FileIoFailure:
   ENOENT -> not-found; EACCES/EPERM -> permission-denied; else -> deterministic disk-error. */
/* ⚠⚠ `writing` exists because a WRITE CANNOT FAIL BECAUSE THE FILE IS MISSING - it creates one.
   So ENOENT on a write can only mean the DIRECTORY is not there, and "the file was not found"
   answered a question nobody asked. The interpreter tells the two apart the same way, by the
   OPERATION rather than by inspecting the path, so there is no parent-path computation for the
   two backends to disagree about. */
static CufetFailure cufet_file_failure_op(const char* path, int e, int writing) {
    CufetFailure f;
    if (e == ENOENT) {
        f.category = "not-found";
        f.message  = writing
            ? cufet_arena_msg("the directory for '%s' does not exist", path)
            : cufet_arena_msg("the file '%s' was not found", path);
    } else if (e == EACCES || e == EPERM) {
        f.category = "permission-denied";
        f.message  = cufet_arena_msg("permission denied accessing '%s'", path);
    } else {
        f.category = "disk-error";
        f.message  = cufet_arena_msg("accessing the file '%s' failed", path);
    }
    return f;
}
static CufetFailure cufet_file_failure(const char* path, int e) {
    return cufet_file_failure_op(path, e, 0);
}
/* Reads the whole file into an arena buffer (binary — no newline translation, matching .NET
   ReadAllText's byte fidelity). NUL-terminates and reports the true byte length via *len. */
static int cufet_file_slurp(const char* path, char** buf, long* len, CufetFailure* err) {
    FILE* f = cufet_fopen(path, "rb");
    if (!f) { *err = cufet_file_failure(path, errno); return 0; }
    if (fseek(f, 0, SEEK_END) != 0) { *err = cufet_file_failure(path, errno); fclose(f); return 0; }
    long sz = ftell(f);
    if (sz < 0) { *err = cufet_file_failure(path, errno); fclose(f); return 0; }
    rewind(f);
    char* b = (char*)cufet_arena_alloc((size_t)sz + 1);
    size_t rd = fread(b, 1, (size_t)sz, f);
    if (ferror(f)) { *err = cufet_file_failure(path, errno); fclose(f); return 0; }
    b[rd] = '\0';
    fclose(f);
    *buf = b; *len = (long)rd;
    return 1;
}
static int cufet_file_read_all(const char* path, const char** out, CufetFailure* err) {
    char* b; long len;
    if (!cufet_file_slurp(path, &b, &len, err)) return 0;
    *out = b;
    return 1;
}
/* Splits into lines exactly like StreamReader.ReadLine / File.ReadAllLines: a line ends at
   \r, \n, or \r\n; the terminator is dropped; a trailing terminator does NOT yield an empty
   final line; empty input -> zero lines. (Deliberately NOT split-by-"\n", which keeps a trailing
   empty.) Emits arena-allocated substrings into an arena array; *count gets the line count. */
static int cufet_file_read_lines(const char* path, const char*** out, int* count, CufetFailure* err) {
    char* b; long len;
    if (!cufet_file_slurp(path, &b, &len, err)) return 0;
    int n = 0;
    for (long i = 0; i < len; ) {
        while (i < len && b[i] != '\n' && b[i] != '\r') i++;
        n++;
        if (i < len) { if (b[i] == '\r' && i + 1 < len && b[i+1] == '\n') i += 2; else i += 1; }
    }
    const char** arr = (const char**)cufet_arena_alloc((size_t)(n > 0 ? n : 1) * sizeof(const char*));
    int idx = 0;
    for (long i = 0; i < len; ) {
        long start = i;
        while (i < len && b[i] != '\n' && b[i] != '\r') i++;
        size_t ll = (size_t)(i - start);
        char* line = (char*)cufet_arena_alloc(ll + 1);
        memcpy(line, b + start, ll); line[ll] = '\0';
        arr[idx++] = line;
        if (i < len) { if (b[i] == '\r' && i + 1 < len && b[i+1] == '\n') i += 2; else i += 1; }
    }
    *out = arr; *count = idx;
    return 1;
}
static int cufet_file_write(const char* path, const char* text, int append, CufetFailure* err) {
    FILE* f = cufet_fopen(path, append ? "ab" : "wb");
    if (!f) { *err = cufet_file_failure_op(path, errno, 1); return 0; }
    size_t len = strlen(text);
    size_t wr = fwrite(text, 1, len, f);
    if (wr != len || fclose(f) != 0) { *err = cufet_file_failure_op(path, errno, 1); return 0; }
    return 1;
}

/* Making and removing.
   ★★ The REFUSALS are what these are, not the calls. mkdir already declines a missing parent and
   an existing target, and rmdir already declines a non-empty directory - so each maps an errno to
   the message the interpreter produces from an explicit check. The two arrive by different routes
   on purpose: .NET's CreateDirectory makes the whole chain and succeeds on one already there, so
   it cannot be asked the question this way round. The oracle is what holds them together. */
static int cufet_make_directory(const char* path, CufetFailure* err) {
    unsigned int mode;
    if (cufet_stat_mode(path, &mode)) {
        err->category = "already-there";
        err->message  = cufet_arena_msg("'%s' is already there", path);
        return 0;
    }
#if defined(_WIN32)
    /* ⚠⚠ WIDE, like every other path call here. A narrow _mkdir would take the path through the
       process ANSI code page while the rest of the runtime is UTF-8 - the one cause behind nine
       earlier compiled divergences, and invisible to any test whose paths are all ASCII. */
    wchar_t* wp = cufet_wide(path);
    if (!wp) { errno = ENOENT; }
    else { int r = _wmkdir(wp); int saved = errno; free(wp); errno = saved; if (r == 0) return 1; }
#else
    if (mkdir(path, 0777) == 0) return 1;
#endif
    if (errno == ENOENT) {
        err->category = "not-found";
        err->message  = cufet_arena_msg("the directory for '%s' does not exist", path);
    } else if (errno == EEXIST) {
        err->category = "already-there";
        err->message  = cufet_arena_msg("'%s' is already there", path);
    } else {
        *err = cufet_file_failure(path, errno);
    }
    return 0;
}
static int cufet_remove_file(const char* path, CufetFailure* err) {
    unsigned int mode;
    if (!cufet_stat_mode(path, &mode) || !S_ISREG(mode)) {
        err->category = "not-found";
        err->message  = cufet_arena_msg("the file '%s' was not found", path);
        return 0;
    }
#if defined(_WIN32)
    wchar_t* wp = cufet_wide(path);
    if (!wp) { errno = ENOENT; }
    else { int r = _wremove(wp); int saved = errno; free(wp); errno = saved; if (r == 0) return 1; }
#else
    if (remove(path) == 0) return 1;
#endif
    *err = cufet_file_failure(path, errno);
    return 0;
}
static int cufet_remove_directory(const char* path, CufetFailure* err) {
    unsigned int mode;
    if (!cufet_stat_mode(path, &mode) || !S_ISDIR(mode)) {
        err->category = "not-found";
        err->message  = cufet_arena_msg("the directory '%s' was not found", path);
        return 0;
    }
#if defined(_WIN32)
    wchar_t* wp = cufet_wide(path);
    if (!wp) { errno = ENOENT; }
    else { int r = _wrmdir(wp); int saved = errno; free(wp); errno = saved; if (r == 0) return 1; }
#else
    if (rmdir(path) == 0) return 1;
#endif
    /* ENOTEMPTY on POSIX; Windows reports EACCES for a directory that still has things in it,
       which is why the kind is checked above before any errno is trusted. */
    if (errno == ENOTEMPTY || errno == EEXIST || errno == EACCES) {
        err->category = "not-empty";
        err->message  = cufet_arena_msg("the directory '%s' still has things in it", path);
        return 0;
    }
    *err = cufet_file_failure(path, errno);
    return 0;
}
/* Path predicates via stat, matching File.Exists / Directory.Exists (exists = either kind).
   ⚠ These ANSWER rather than fail, so a path the OS could not be asked about is indistinguishable
   from one that is not there — which is why the narrow-char boundary mattered most here. A
   compiled program asked `the path "café.txt" exists` and said false, with no failure to catch. */
static int cufet_path_exists(const char* path)  { unsigned int m; return cufet_stat_mode(path, &m); }
static int cufet_path_is_dir(const char* path)  { unsigned int m; return cufet_stat_mode(path, &m) && S_ISDIR(m); }
static int cufet_path_is_file(const char* path) { unsigned int m; return cufet_stat_mode(path, &m) && S_ISREG(m); }

/* ── Streams (slice 9B): a stream is a FILE* (an opened file, or stdin). Read results are
   arena-allocated; the FILE* itself is closed by the With-block cleanup (not the arena). ── */
/* Reads one line, matching StreamReader.ReadLine: content up to \r, \n, or \r\n (terminator
   dropped and \r\n consumed together); NULL at end-of-stream with no content. */
static const char* cufet_stream_read_line(FILE* f) {
    int c = fgetc(f);
    if (c == EOF) return NULL;
    size_t cap = 16, len = 0;
    char* buf = (char*)malloc(cap);
    while (c != EOF && c != '\n' && c != '\r') {
        if (len + 1 >= cap) { cap *= 2; buf = (char*)realloc(buf, cap); }
        buf[len++] = (char)c;
        c = fgetc(f);
    }
    if (c == '\r') { int n = fgetc(f); if (n != '\n' && n != EOF) ungetc(n, f); }
    char* r = (char*)cufet_arena_alloc(len + 1);
    memcpy(r, buf, len); r[len] = '\0';
    free(buf);
    return r;
}
/* Reads the rest of the stream to end (ReadToEnd — "" at end-of-stream, never NULL). */
static const char* cufet_stream_read_all(FILE* f) {
    size_t cap = 256, len = 0;
    char* buf = (char*)malloc(cap);
    int c;
    while ((c = fgetc(f)) != EOF) {
        if (len + 1 >= cap) { cap *= 2; buf = (char*)realloc(buf, cap); }
        buf[len++] = (char)c;
    }
    char* r = (char*)cufet_arena_alloc(len + 1);
    memcpy(r, buf, len); r[len] = '\0';
    free(buf);
    return r;
}

/* ── Current directory ──────────────────────────────────────────────────────
   `the current directory` → voidable text; void only when the process has no working
   directory to report, which in practice means it was removed underneath it.
   `The current directory becomes <p>.` → fallible statement.

   ★ The stat() checks run BEFORE chdir(), and that ordering is load-bearing for matching the
   interpreter. .NET collapses "no such directory" and "that is a file" into a single
   IOException, so the interpreter must test existence itself; relying on errno here instead
   would diverge on Windows, where _chdir onto a file reports ENOENT rather than ENOTDIR.
   Checking the same way on both sides is what makes the failure CATEGORY agree everywhere. */
#include <unistd.h>
static const char* cufet_getcwd(void) {
    /* Grown rather than fixed at PATH_MAX: a truncated answer would be a silent divergence from
       the interpreter, which has no length ceiling. Superseded buffers stay in the arena and die
       with it, and the loop runs a handful of times at most. */
#if defined(_WIN32)
    /* _wgetcwd(NULL, 0) allocates whatever the answer needs, so the growth loop has nothing to do
       on this side — and the answer is UTF-16, which is the whole reason for the branch. */
    wchar_t* w = _wgetcwd(NULL, 0);
    if (!w) return NULL;
    const char* out = cufet_utf8_arena(w);
    free(w);
    return out;
#else
    size_t cap = 512;
    for (;;) {
        char* buf = (char*)cufet_arena_alloc(cap);
        if (getcwd(buf, cap)) return buf;
        if (errno != ERANGE || cap > (1u << 20)) return NULL;
        cap *= 2;
    }
#endif
}
/* chdir with the path crossing the boundary; errno restored around the free for the same reason
   cufet_fopen restores it — the caller below maps it to a failure category. */
static int cufet_chdir_raw(const char* path) {
#if defined(_WIN32)
    wchar_t* wp = cufet_wide(path);
    if (!wp) { errno = ENOENT; return -1; }
    int r = _wchdir(wp);
    int saved = errno;
    free(wp);
    errno = saved;
    return r;
#else
    return chdir(path);
#endif
}
static int cufet_chdir(const char* path, CufetFailure* err) {
    unsigned int mode;
    if (!cufet_stat_mode(path, &mode)) {
        err->category = "not-found";
        err->message  = cufet_arena_msg("the directory '%s' was not found", path);
        return 0;
    }
    if (!S_ISDIR(mode)) {
        err->category = "not-a-directory";
        err->message  = cufet_arena_msg("'%s' is not a directory", path);
        return 0;
    }
    if (cufet_chdir_raw(path) != 0) {
        if (errno == EACCES || errno == EPERM) {
            err->category = "permission-denied";
            err->message  = cufet_arena_msg("permission denied entering directory '%s'", path);
        } else {
            err->category = "disk-error";
            err->message  = cufet_arena_msg("changing to the directory '%s' failed", path);
        }
        return 0;
    }
    return 1;
}

/* ── Directory contents (cleanup slice) ─────────────────────────────────────
   `the contents of the directory <p>` → SORTED (ordinal, strcmp) full paths "<p><sep><name>",
   skipping "." / "..". Both backends sort: the raw OS order is filesystem-dependent, so sorting
   defines the undefined (the FormatRecord normalization move). The separator is the PLATFORM's
   (matching .NET on the same platform); a trailing separator on the input is not doubled. */
#include <dirent.h>
/* ── Walking a directory across the narrow-char boundary ────────────────────
   The join below is identical on both platforms, so only the three calls that touch NAMES are
   split. ⚠ On Windows an entry arrives as UTF-16 and is converted per entry; a name that will not
   convert comes back NULL and is SKIPPED rather than ending the walk, because returning NULL for
   "this one" and NULL for "no more" would silently truncate a listing. */
#if defined(_WIN32)
typedef struct { _WDIR* d; } CufetDir;
static int cufet_diropen(const char* path, CufetDir* out) {
    wchar_t* wp = cufet_wide(path);
    if (!wp) { errno = ENOENT; out->d = NULL; return 0; }
    out->d = _wopendir(wp);
    int saved = errno;
    free(wp);
    errno = saved;
    return out->d != NULL;
}
static int cufet_dirnext(CufetDir* h, const char** name) {
    struct _wdirent* de = _wreaddir(h->d);
    if (!de) return 0;
    *name = cufet_utf8_arena(de->d_name);
    return 1;
}
static void cufet_dirclose(CufetDir* h) { _wclosedir(h->d); }
#else
typedef struct { DIR* d; } CufetDir;
static int cufet_diropen(const char* path, CufetDir* out) { out->d = opendir(path); return out->d != NULL; }
static int cufet_dirnext(CufetDir* h, const char** name) {
    struct dirent* de = readdir(h->d);
    if (!de) return 0;
    *name = de->d_name;
    return 1;
}
static void cufet_dirclose(CufetDir* h) { closedir(h->d); }
#endif
static CufetFailure cufet_dir_failure(const char* path, int e) {
    CufetFailure f;
    if (e == ENOENT) {
        f.category = "not-found";
        f.message  = cufet_arena_msg("the directory '%s' was not found", path);
    } else if (e == EACCES || e == EPERM) {
        f.category = "permission-denied";
        f.message  = cufet_arena_msg("permission denied reading directory '%s'", path);
    } else {
        f.category = "disk-error";
        f.message  = cufet_arena_msg("reading the directory '%s' failed", path);
    }
    return f;
}
static int cufet_dir_cmp(const void* a, const void* b) { return strcmp(*(const char* const*)a, *(const char* const*)b); }
static int cufet_dir_contents(const char* path, const char*** out_items, int* out_n, CufetFailure* err) {
    CufetDir d;
    if (!cufet_diropen(path, &d)) { *err = cufet_dir_failure(path, errno); return 0; }
#ifdef _WIN32
    const char sep = '\\';
#else
    const char sep = '/';
#endif
    size_t plen = strlen(path);
    int hasSep = plen > 0 && (path[plen - 1] == '/' || path[plen - 1] == '\\');
    int n = 0, cap = 16;
    const char** items = (const char**)cufet_arena_alloc((size_t)cap * sizeof(char*));
    const char* dn;
    while (cufet_dirnext(&d, &dn)) {
        if (!dn) continue;
        if (strcmp(dn, ".") == 0 || strcmp(dn, "..") == 0) continue;
        if (n == cap) {
            cap *= 2;
            const char** ni = (const char**)cufet_arena_alloc((size_t)cap * sizeof(char*));
            memcpy(ni, items, (size_t)n * sizeof(char*));
            items = ni;
        }
        size_t nl = strlen(dn);
        char* full = (char*)cufet_arena_alloc(plen + (hasSep ? 0 : 1) + nl + 1);
        memcpy(full, path, plen);
        if (!hasSep) full[plen] = sep;
        memcpy(full + plen + (hasSep ? 0 : 1), dn, nl + 1);
        items[n] = full; n++;
    }
    cufet_dirclose(&d);
    qsort(items, (size_t)n, sizeof(char*), cufet_dir_cmp);
    *out_items = items; *out_n = n;
    return 1;
}

""";

    // Subprocess runtime (slice 9C): POSIX fork/exec/pipe/waitpid, plus a Windows `_spawnvp` path
    // for the terminal form — matching the interpreter's no-shell direct exec
    // (ProcessStartInfo.ArgumentList) with separate stdout/stderr + exit code.
    //
    // ★ In the SHARED runtime, every build, whether a program runs anything or not. ⚠ It was gated
    // until 2026-10-13, emitted only for a program that used `run`, "so non-run programs compile
    // anywhere" — but both platforms have both forms now, and it compiles clean on each (MEASURED:
    // mingw gcc on Windows, gcc 16 on Linux, `-Wall`). The gate kept `run` out of the runtime the
    // compiler written in Cufet links, and that compiler runs gcc.
    // ★ BOTH forms now exist on both platforms: the terminal form through `_spawnvp`, the
    // capturing form through CreatePipe + CreateProcess with PeekNamedPipe draining, which is the
    // Windows answer to the POSIX side's `poll` — neither pipe may be read to the end before the
    // other or a chatty child deadlocks the parent.
    private const string ProcessRuntime =
"""
/* ★ SHARED by both launch paths on every platform that has one. `_spawnvp` sets the same errno
   values `execvp` does — MEASURED on mingw-w64: a missing program gives ENOENT there too — so the
   mapping from a failed launch to a Cufet failure is one piece of knowledge, not two. */
#if defined(__unix__) || defined(__APPLE__) || defined(_WIN32)
/* errno → Cufet launch failure, matching the interpreter's LaunchFailure. */
static CufetFailure cufet_launch_failure(const char* program, int e) {
    CufetFailure f;
    if (e == ENOENT) {
        f.category = "not-found";
        f.message  = cufet_arena_msg("the program '%s' was not found", program);
    } else if (e == EACCES || e == EPERM) {
        f.category = "permission-denied";
        f.message  = cufet_arena_msg("permission denied executing '%s'", program);
    } else {
        f.category = "io-error";
        f.message  = cufet_arena_msg("running the program '%s' failed", program);
    }
    return f;
}
#endif

#if defined(_WIN32)
#include <process.h>

/* One argument, quoted so the child's own parser recovers EXACTLY the text it was given.

   ⚠⚠ MEASURED, and it is a semantic bug rather than a cosmetic one. `_spawnvp` joins argv into a
   single command line WITHOUT quoting anything, and the child then splits that line back up — so
   an argument holding a space arrives as two. Passing ("child", "two words", "plain") reached the
   child as THREE arguments compiled and two interpreted, which is the oracle catching a real
   divergence: the interpreter builds the command line with .NET's quoting and is correct.

   ★ These are the rules the child's CRT applies in reverse (the `CommandLineToArgvW` convention):
   a backslash is literal unless it runs into a quote, a run of N backslashes before a quote is
   N/2 backslashes and possibly an escape, so each must be doubled there and nowhere else. An
   argument with nothing special in it is passed through untouched, and an EMPTY one still needs
   its quotes or it would vanish from the line entirely. */
static const char* cufet_win_quote(const char* arg) {
    size_t n = strlen(arg);
    int special = (n == 0);
    for (size_t i = 0; i < n && !special; i++)
        if (arg[i] == ' ' || arg[i] == '\t' || arg[i] == '\n' || arg[i] == '\v' || arg[i] == '"')
            special = 1;
    if (!special) return arg;

    /* Worst case doubles every character and adds the two quotes and a terminator. */
    char* out = (char*)cufet_arena_alloc(n * 2 + 3);
    size_t w = 0;
    out[w++] = '"';
    for (size_t i = 0; i < n; ) {
        size_t slashes = 0;
        while (i < n && arg[i] == '\\') { slashes++; i++; }
        if (i == n) {                       /* trailing run: doubled, so the closing quote is safe */
            for (size_t k = 0; k < slashes * 2; k++) out[w++] = '\\';
            break;
        }
        if (arg[i] == '"') {                /* doubled, plus one more to escape the quote itself */
            for (size_t k = 0; k < slashes * 2 + 1; k++) out[w++] = '\\';
        } else {
            for (size_t k = 0; k < slashes; k++) out[w++] = '\\';
        }
        out[w++] = arg[i++];
    }
    out[w++] = '"';
    out[w]   = '\0';
    return out;
}

/* `run <program>.` where the child INHERITS this process's stdio — the terminal form.

   ★★ Windows has no fork/exec, and it does not need them for this. `_spawnvp` with `_P_WAIT` runs
   the child to completion with every handle inherited, which IS the terminal form: no pipes, so the
   child's output is live and a program asking stdout what terminal it is gets a real answer. The
   POSIX side needs fork + an exec-status pipe only to tell "no such program" from "it ran and
   failed"; here `_spawnvp` answers that directly by returning -1 with errno set.

   The capturing form, with stdout and stderr separated, is `cufet_run_capture` below: CreateProcess
   with explicit handles rather than a spawn, which is why it is a function of its own.

   ⚠⚠ ARGUMENT QUOTING IS THE PLATFORM'S, NOT OURS. POSIX passes argv as a vector all the way to
   the child; Windows joins it into one command line and the child pulls it apart again, so an
   argument holding a space or a quote is subject to rules this code does not impose. Pinned by
   test rather than assumed, because it is exactly the kind of difference the oracle exists to
   catch.

   ⚠ A killed child has no signal number here, so the POSIX `128 + signal` convention has nothing
   to report — `_spawnvp` hands back the exit code and only that. */
static int cufet_run_inherit(const char* program, char* const argv[], CufetFailure* err, int* out_exit) {
    /* ⚠⚠ FLUSHED FIRST, for the same measured reason as the POSIX path: the child writes to the
       same handle while this program's own output may still be sitting in stdio's buffer, so
       without it the child's lines overtake text that was printed before. */
    fflush(NULL);
    /* ⚠ Quoted on the way past, argv[0] included — it becomes the head of the command line like
       any other word, so a program path holding a space breaks the same way an argument does. */
    size_t count = 0; while (argv[count]) count++;
    const char** passed = (const char**)cufet_arena_alloc((count + 1) * sizeof(char*));
    for (size_t i = 0; i < count; i++) passed[i] = cufet_win_quote(argv[i]);
    passed[count] = NULL;
    intptr_t code = _spawnvp(_P_WAIT, program, (const char* const*)passed);
    if (code == -1) { *err = cufet_launch_failure(program, errno); return 0; }
    if (out_exit) *out_exit = (int)code;
    return 1;
}

/* ⚠ LEAN_AND_MEAN and NOMINMAX before windows.h, for the reason the overflow handler above gives:
   RuntimeSplit copies preprocessor lines into the generated HEADER too, where a stray `min`/`max`
   macro would collide with generated code. */
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>

/* GetLastError → the errno the shared failure mapping already speaks. */
static int cufet_win_launch_errno(DWORD e) {
    if (e == ERROR_FILE_NOT_FOUND || e == ERROR_PATH_NOT_FOUND || e == ERROR_INVALID_NAME) return ENOENT;
    if (e == ERROR_ACCESS_DENIED  || e == ERROR_PRIVILEGE_NOT_HELD) return EACCES;
    return EIO;
}

/* The whole argv as ONE command line, which is what CreateProcess takes.

   ⚠ Writable, because CreateProcessA may modify the buffer it is handed — passing a literal or an
   arena string it could write through is undefined behavior that happens to work. */
static char* cufet_win_command_line(char* const argv[]) {
    size_t total = 1;
    for (size_t i = 0; argv[i]; i++) total += strlen(cufet_win_quote(argv[i])) + 1;
    char* line = (char*)cufet_arena_alloc(total);
    size_t w = 0;
    for (size_t i = 0; argv[i]; i++) {
        const char* piece = cufet_win_quote(argv[i]);
        if (i) line[w++] = ' ';
        size_t n = strlen(piece);
        memcpy(line + w, piece, n);
        w += n;
    }
    line[w] = '\0';
    return line;
}

/* `run <program> capturing` on Windows: separate stdout and stderr, optional stdin, exit code.

   ★★ The POSIX twin forks and dup2s; there is nothing to fork here, so the handles are arranged
   BEFORE the child exists — CreatePipe for each stream, the child's end inheritable and ours
   explicitly not, handed over through STARTUPINFO. The exec-status pipe the POSIX side needs has
   no counterpart either: CreateProcess fails in THIS process when the program is not there, so
   "no such program" and "it ran and failed" are already distinct without a channel to ask down.

   ⚠⚠ NEITHER PIPE MAY BE DRAINED TO THE END BEFORE THE OTHER. A child writing enough to stderr
   fills that pipe and blocks forever while we sit in a blocking read on stdout — the classic
   deadlock, and the reason the POSIX path uses `poll`. Windows pipes are not pollable, so this
   asks PeekNamedPipe which one has bytes and only ever reads what is already there. Nothing here
   blocks on a read.

   ⚠ A child that produces nothing for a while would spin, so a sleep goes in the idle branch —
   only when BOTH pipes were empty on a pass, so a chatty child is never slowed by it. */
static int cufet_run_capture(const char* program, char* const argv[], const char* stdin_data,
                             const char** out_stdout, const char** out_stderr, int* out_exit,
                             CufetFailure* err) {
    SECURITY_ATTRIBUTES sa;
    sa.nLength = sizeof(sa); sa.lpSecurityDescriptor = NULL; sa.bInheritHandle = TRUE;

    HANDLE out_r = NULL, out_w = NULL, err_r = NULL, err_w = NULL, in_h = INVALID_HANDLE_VALUE;
    if (!CreatePipe(&out_r, &out_w, &sa, 0)) { *err = cufet_launch_failure(program, EIO); return 0; }
    if (!CreatePipe(&err_r, &err_w, &sa, 0)) {
        CloseHandle(out_r); CloseHandle(out_w);
        *err = cufet_launch_failure(program, EIO); return 0;
    }
    /* ⚠ OUR ends must not be inherited, or the child holds a copy of the write end open and the
       read never sees EOF — the program hangs at the end of a child that exited cleanly. */
    SetHandleInformation(out_r, HANDLE_FLAG_INHERIT, 0);
    SetHandleInformation(err_r, HANDLE_FLAG_INHERIT, 0);

    /* ★ A temp file rather than a pipe for stdin, matching the POSIX side's `tmpfile()` — writing
       into a pipe would block as soon as the input outgrew the pipe buffer and nobody was reading
       it yet. DELETE_ON_CLOSE so a killed build leaves nothing behind. */
    if (stdin_data) {
        char dir[MAX_PATH], name[MAX_PATH];
        DWORD dn = GetTempPathA((DWORD)sizeof(dir), dir);
        if (dn == 0 || dn > sizeof(dir) || GetTempFileNameA(dir, "cft", 0, name) == 0) {
            CloseHandle(out_r); CloseHandle(out_w); CloseHandle(err_r); CloseHandle(err_w);
            *err = cufet_launch_failure(program, EIO); return 0;
        }
        in_h = CreateFileA(name, GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ, &sa,
                           CREATE_ALWAYS, FILE_ATTRIBUTE_TEMPORARY | FILE_FLAG_DELETE_ON_CLOSE, NULL);
        if (in_h == INVALID_HANDLE_VALUE) {
            CloseHandle(out_r); CloseHandle(out_w); CloseHandle(err_r); CloseHandle(err_w);
            *err = cufet_launch_failure(program, EIO); return 0;
        }
        DWORD wrote = 0; DWORD len = (DWORD)strlen(stdin_data);
        if (len) WriteFile(in_h, stdin_data, len, &wrote, NULL);
        SetFilePointer(in_h, 0, NULL, FILE_BEGIN);
    }

    STARTUPINFOA si; ZeroMemory(&si, sizeof(si)); si.cb = sizeof(si);
    si.dwFlags    = STARTF_USESTDHANDLES;
    si.hStdInput  = stdin_data ? in_h : GetStdHandle(STD_INPUT_HANDLE);
    si.hStdOutput = out_w;
    si.hStdError  = err_w;

    PROCESS_INFORMATION pi; ZeroMemory(&pi, sizeof(pi));
    /* ⚠⚠ FLUSHED BEFORE THE CHILD, for the same measured reason as the terminal form: the child
       may write to a handle this program still has buffered text for. */
    fflush(NULL);
    BOOL started = CreateProcessA(NULL, cufet_win_command_line(argv), NULL, NULL,
                                  TRUE, 0, NULL, NULL, &si, &pi);
    DWORD launch_error = started ? 0 : GetLastError();

    /* Our copies of the child's ends go NOW, whether it started or not — while we hold them the
       pipes cannot report EOF. */
    CloseHandle(out_w); CloseHandle(err_w);
    if (stdin_data) CloseHandle(in_h);

    if (!started) {
        CloseHandle(out_r); CloseHandle(err_r);
        *err = cufet_launch_failure(program, cufet_win_launch_errno(launch_error));
        return 0;
    }

    char* ob = (char*)malloc(256); size_t oc = 256, ol = 0;
    char* eb = (char*)malloc(256); size_t ec = 256, el = 0;
    HANDLE  pipes[2] = { out_r, err_r };
    char**  bufs [2] = { &ob, &eb };
    size_t* caps [2] = { &oc, &ec };
    size_t* lens [2] = { &ol, &el };
    int     open [2] = { 1, 1 };

    while (open[0] || open[1]) {
        int moved = 0;
        for (int i = 0; i < 2; i++) {
            if (!open[i]) continue;
            DWORD avail = 0;
            if (!PeekNamedPipe(pipes[i], NULL, 0, NULL, &avail, NULL)) { open[i] = 0; continue; }
            if (avail == 0) continue;
            char tmp[4096];
            DWORD want = avail > (DWORD)sizeof(tmp) ? (DWORD)sizeof(tmp) : avail;
            DWORD got  = 0;
            if (!ReadFile(pipes[i], tmp, want, &got, NULL) || got == 0) { open[i] = 0; continue; }
            while (*lens[i] + (size_t)got + 1 > *caps[i]) { *caps[i] *= 2; *bufs[i] = (char*)realloc(*bufs[i], *caps[i]); }
            memcpy(*bufs[i] + *lens[i], tmp, (size_t)got);
            *lens[i] += (size_t)got;
            moved = 1;
        }
        if (!moved && (open[0] || open[1])) Sleep(1);
    }
    CloseHandle(out_r); CloseHandle(err_r);

    WaitForSingleObject(pi.hProcess, INFINITE);
    DWORD code = 0;
    if (!GetExitCodeProcess(pi.hProcess, &code)) code = (DWORD)-1;
    CloseHandle(pi.hProcess); CloseHandle(pi.hThread);
    *out_exit = (int)code;

    char* os = (char*)cufet_arena_alloc(ol + 1); memcpy(os, ob, ol); os[ol] = '\0';
    char* es = (char*)cufet_arena_alloc(el + 1); memcpy(es, eb, el); es[el] = '\0';
    free(ob); free(eb);
    *out_stdout = os; *out_stderr = es;
    return 1;
}

/* What a pipe keeps of what its programs wrote: a buffer that grows, freed once copied out. */
typedef struct { char* data; size_t len; size_t cap; } CufetPipeKept;
static void cufet_pipe_keep(CufetPipeKept* k, const char* bytes, size_t n) {
    if (k->len + n + 1 > k->cap) {
        size_t cap = k->cap ? k->cap : 256;
        while (k->len + n + 1 > cap) cap *= 2;
        k->data = (char*)realloc(k->data, cap); k->cap = cap;
    }
    memcpy(k->data + k->len, bytes, n); k->len += n;
}
static const char* cufet_pipe_kept_text(CufetPipeKept* k) {
    char* s = (char*)cufet_arena_alloc(k->len + 1);
    if (k->len) memcpy(s, k->data, k->len);
    s[k->len] = '\0';
    free(k->data); k->data = NULL; k->len = k->cap = 0;
    return s;
}

/* One hop of a pipe: everything one program writes, handed on to the next. */
typedef struct { HANDLE from; HANDLE to; HANDLE writer; volatile LONG cut; } CufetPipeHop;

/* ★ A thread per hop, because a Windows anonymous pipe cannot be asked whether a WRITE would
   block — PeekNamedPipe answers only for reading. The thread may block on either end and nothing
   else waits on it. It touches no arena: its buffer is its own stack. */
static DWORD WINAPI cufet_pipe_hop_run(LPVOID arg) {
    CufetPipeHop* h = (CufetPipeHop*)arg;
    char buf[65536];
    for (;;) {
        DWORD got = 0;
        if (!ReadFile(h->from, buf, (DWORD)sizeof(buf), &got, NULL) || got == 0) break;
        DWORD at = 0;
        while (at < got) {
            DWORD put = 0;
            if (!WriteFile(h->to, buf + at, got - at, &put, NULL)) {
                /* The next program has ended: this one is stopped, for the pipe's sake. */
                InterlockedExchange(&h->cut, 1);
                TerminateProcess(h->writer, 1);
                goto done;
            }
            at += put;
        }
    }
done:
    CloseHandle(h->to);   /* the next program's end of input */
    return 0;
}

/* `run A | run B | …` on Windows: every program at once, each one's output handed to the next as
   it comes. The POSIX twin below says why it is shaped this way; this is the same design with
   CreateProcess and a thread per hop where that one has fork and a poll loop.

   ⚠⚠ Every pipe is created NOT inheritable, and each program's own three ends are made
   inheritable only around its own CreateProcess. A child inherits EVERY inheritable handle, so a
   program holding a copy of another hop's write end keeps that hop from ever reaching its end —
   the pipe hangs at the end of a run that finished. */
static int cufet_run_pipeline(int n, const char* const programs[], char* const* const argvs[],
                              const char* stdin_data, int live,
                              const char** out_stdout, const char** out_stderr, int* out_exit,
                              CufetFailure* err) {
    SECURITY_ATTRIBUTES sa;
    sa.nLength = sizeof(sa); sa.lpSecurityDescriptor = NULL; sa.bInheritHandle = FALSE;
    HANDLE* child_in  = (HANDLE*)calloc((size_t)n, sizeof(HANDLE));
    HANDLE* child_out = (HANDLE*)calloc((size_t)n, sizeof(HANDLE));
    HANDLE* child_err = (HANDLE*)calloc((size_t)n, sizeof(HANDLE));
    HANDLE* feed      = (HANDLE*)calloc((size_t)n, sizeof(HANDLE));   /* into program i, i > 0 */
    HANDLE* drain     = (HANDLE*)calloc((size_t)n, sizeof(HANDLE));   /* out of program i */
    HANDLE* errs      = (HANDLE*)calloc((size_t)n, sizeof(HANDLE));   /* program i's errors, kept */
    HANDLE* proc      = (HANDLE*)calloc((size_t)n, sizeof(HANDLE));
    HANDLE in_h = NULL;
    int ok = 1;
    const char* failed_program = programs[0];
    int failed_errno = EIO;

    for (int i = 1; i < n && ok; i++) ok = CreatePipe(&child_in[i], &feed[i], &sa, 0);
    for (int i = 0; i < n && ok; i++)
        if (i < n - 1 || !live) ok = CreatePipe(&drain[i], &child_out[i], &sa, 0);
    for (int i = 0; i < n && ok && !live; i++) ok = CreatePipe(&errs[i], &child_err[i], &sa, 0);
    /* ★ A temp file for the first program's input, as cufet_run_capture has it: writing into a pipe
       would block as soon as the input outgrew the pipe and nobody was reading it yet. */
    if (ok && stdin_data) {
        char dir[MAX_PATH], name[MAX_PATH];
        DWORD dn = GetTempPathA((DWORD)sizeof(dir), dir);
        if (dn == 0 || dn > sizeof(dir) || GetTempFileNameA(dir, "cft", 0, name) == 0) ok = 0;
        else {
            in_h = CreateFileA(name, GENERIC_READ | GENERIC_WRITE, FILE_SHARE_READ, &sa,
                               CREATE_ALWAYS, FILE_ATTRIBUTE_TEMPORARY | FILE_FLAG_DELETE_ON_CLOSE, NULL);
            if (in_h == INVALID_HANDLE_VALUE) { in_h = NULL; ok = 0; }
            else {
                DWORD wrote = 0; DWORD len = (DWORD)strlen(stdin_data);
                if (len) WriteFile(in_h, stdin_data, len, &wrote, NULL);
                SetFilePointer(in_h, 0, NULL, FILE_BEGIN);
            }
        }
    }

    /* ⚠⚠ FLUSHED BEFORE THE CHILDREN, for the same measured reason as the terminal form. */
    fflush(NULL);
    /* ★ Started LAST TO FIRST, so when a program cannot be started, the ones before it have never
       run. The ones after it are waiting on input nobody has given them, and are stopped with none. */
    for (int i = n - 1; i >= 0 && ok; i--) {
        HANDLE hin  = i > 0 ? child_in[i] : (in_h ? in_h : GetStdHandle(STD_INPUT_HANDLE));
        HANDLE hout = child_out[i] ? child_out[i] : GetStdHandle(STD_OUTPUT_HANDLE);
        HANDLE herr = child_err[i] ? child_err[i] : GetStdHandle(STD_ERROR_HANDLE);
        HANDLE ours[3] = { i > 0 ? child_in[i] : in_h, child_out[i], child_err[i] };
        for (int k = 0; k < 3; k++) if (ours[k]) SetHandleInformation(ours[k], HANDLE_FLAG_INHERIT, HANDLE_FLAG_INHERIT);
        STARTUPINFOA si; ZeroMemory(&si, sizeof(si)); si.cb = sizeof(si);
        si.dwFlags = STARTF_USESTDHANDLES;
        si.hStdInput = hin; si.hStdOutput = hout; si.hStdError = herr;
        PROCESS_INFORMATION pi; ZeroMemory(&pi, sizeof(pi));
        BOOL started = CreateProcessA(NULL, cufet_win_command_line(argvs[i]), NULL, NULL,
                                      TRUE, 0, NULL, NULL, &si, &pi);
        DWORD launch_error = started ? 0 : GetLastError();
        for (int k = 0; k < 3; k++) if (ours[k]) SetHandleInformation(ours[k], HANDLE_FLAG_INHERIT, 0);
        if (!started) {
            ok = 0; failed_program = programs[i]; failed_errno = cufet_win_launch_errno(launch_error);
            break;
        }
        proc[i] = pi.hProcess;
        CloseHandle(pi.hThread);
    }

    /* Our copies of the children's ends go now: while we hold them no pipe can report its end. */
    for (int i = 0; i < n; i++) {
        if (child_in[i])  CloseHandle(child_in[i]);
        if (child_out[i]) CloseHandle(child_out[i]);
        if (child_err[i]) CloseHandle(child_err[i]);
    }
    if (in_h) CloseHandle(in_h);

    if (!ok) {
        for (int i = 0; i < n; i++)
            if (proc[i]) { TerminateProcess(proc[i], 1); WaitForSingleObject(proc[i], INFINITE); CloseHandle(proc[i]); }
        for (int i = 0; i < n; i++) {
            if (feed[i])  CloseHandle(feed[i]);
            if (drain[i]) CloseHandle(drain[i]);
            if (errs[i])  CloseHandle(errs[i]);
        }
        free(child_in); free(child_out); free(child_err); free(feed); free(drain); free(errs); free(proc);
        *err = cufet_launch_failure(failed_program, failed_errno);
        return 0;
    }

    CufetPipeHop* hops = (CufetPipeHop*)calloc((size_t)n, sizeof(CufetPipeHop));
    HANDLE* threads = (HANDLE*)calloc((size_t)n, sizeof(HANDLE));
    for (int i = 0; i < n - 1; i++) {
        hops[i].from = drain[i]; hops[i].to = feed[i + 1]; hops[i].writer = proc[i]; hops[i].cut = 0;
        threads[i] = CreateThread(NULL, 0, cufet_pipe_hop_run, &hops[i], 0, NULL);
        if (!threads[i]) cufet_pipe_hop_run(&hops[i]);   /* no thread to be had: hand it on here */
    }

    /* Kept output: the last program's, and every program's errors. Read only what is already
       there, as cufet_run_capture does, so no one pipe is waited on while another fills. */
    CufetPipeKept out_kept = {0};
    CufetPipeKept* err_kept = (CufetPipeKept*)calloc((size_t)n, sizeof(CufetPipeKept));
    if (!live) {
        int open_count = n + 1;
        HANDLE* watched = (HANDLE*)calloc((size_t)n + 1, sizeof(HANDLE));
        watched[0] = drain[n - 1];
        for (int i = 0; i < n; i++) watched[i + 1] = errs[i];
        while (open_count > 0) {
            int moved = 0;
            for (int w = 0; w <= n; w++) {
                if (!watched[w]) continue;
                DWORD avail = 0;
                if (!PeekNamedPipe(watched[w], NULL, 0, NULL, &avail, NULL)) {
                    CloseHandle(watched[w]); watched[w] = NULL; open_count--; continue;
                }
                if (avail == 0) continue;
                char tmp[4096];
                DWORD want = avail > (DWORD)sizeof(tmp) ? (DWORD)sizeof(tmp) : avail;
                DWORD got = 0;
                if (!ReadFile(watched[w], tmp, want, &got, NULL) || got == 0) {
                    CloseHandle(watched[w]); watched[w] = NULL; open_count--; continue;
                }
                cufet_pipe_keep(w == 0 ? &out_kept : &err_kept[w - 1], tmp, (size_t)got);
                moved = 1;
            }
            if (!moved && open_count > 0) Sleep(1);
        }
        free(watched);
    }

    for (int i = 0; i < n - 1; i++) {
        if (threads[i]) { WaitForSingleObject(threads[i], INFINITE); CloseHandle(threads[i]); }
        CloseHandle(drain[i]);
    }
    int code_kept = 0;
    for (int i = 0; i < n; i++) {
        WaitForSingleObject(proc[i], INFINITE);
        DWORD code = 0;
        if (!GetExitCodeProcess(proc[i], &code)) code = (DWORD)-1;
        CloseHandle(proc[i]);
        /* pipefail: the last non-zero status, from a program that ended on its own. */
        if (!(i < n - 1 && hops[i].cut) && code != 0) code_kept = (int)code;
    }
    *out_exit = code_kept;

    if (live) { *out_stdout = ""; *out_stderr = ""; }
    else {
        *out_stdout = cufet_pipe_kept_text(&out_kept);
        CufetPipeKept all = {0};
        for (int i = 0; i < n; i++) {
            if (err_kept[i].len) cufet_pipe_keep(&all, err_kept[i].data, err_kept[i].len);
            free(err_kept[i].data);
        }
        *out_stderr = cufet_pipe_kept_text(&all);
    }
    free(err_kept); free(hops); free(threads);
    free(child_in); free(child_out); free(child_err); free(feed); free(drain); free(errs); free(proc);
    return 1;
}
#endif

#if defined(__unix__) || defined(__APPLE__)
#include <unistd.h>
#include <sys/wait.h>
#include <poll.h>
#include <fcntl.h>

/* Runs `program` with `argv` (NULL-terminated, no shell), optionally feeding `stdin_data`;
   captures stdout + stderr (arena strings) and the exit code. Returns 1 on a successful LAUNCH
   (the process ran — a nonzero exit is still success), 0 on a launch failure (*err set). The
   child is always reaped (waitpid) and all fds closed before returning, so no zombies / leaked
   fds outlive the call — process cleanup is atomic within the primitive, not a later concern. */
/* ⚠⚠ Reap a child across an INTERRUPT. The SIGINT handler is installed with no SA_RESTART, so a
   Ctrl-C makes waitpid return -1/EINTR — and the old code ignored the return value entirely,
   reporting the launch as finished while the child was very possibly still alive. Retrying is
   also what makes a shell work: the terminal signaled the child too, so the next wait reaps it
   and the parent carries on to its own interrupt checkpoint instead of being torn down there. */
static void cufet_wait_for(pid_t pid, int* st) {
    while (waitpid(pid, st, 0) < 0 && errno == EINTR) { }
}
/* `run <program>.` as a STATEMENT — the child INHERITS this process’s stdio.

   ★★ The whole difference from cufet_run_capture is the pipes that are not here. No dup2, so the
   child keeps fds 0/1/2: its output streams live rather than arriving all at once when it exits,
   and a program that asks stdout "what terminal are you?" gets a real answer. Capturing and then
   discarding could never have produced either — by then the child has already been handed a pipe.

   ⚠ The exec-status pipe stays. It is the only way to tell "the program does not exist" from "the
   program ran and failed", and a launch failure is a Cufet failure while a nonzero exit is not. */
/* ★★ ONE derivation of `exit-code`, read by both launch paths, so the capturing form and the
   terminal form cannot drift apart on what a child's exit means. 128 + the signal number for a
   child that was KILLED is the universal shell convention — Ctrl-C gives 130 — and it keeps
   exit-code a plain number with nothing voidable: killed codes are >= 129, ordinary exits are
   0-128, so a caller who cares can tell which happened.

   ⚠ -1 is the third case: neither exited nor signaled. Reachable in principle (a stopped child
   reported through a wait this code does not ask for), not in practice here. It is a number a
   program can see, so it is documented rather than left to be discovered. */
static int cufet_exit_status(int st) {
    return WIFEXITED(st) ? WEXITSTATUS(st) : (WIFSIGNALED(st) ? 128 + WTERMSIG(st) : -1);
}
/* ⚠ out_exit may be NULL: the launching STATEMENT has nowhere to put an exit code, and says so by
   not asking for one. The expression form always asks. */
static int cufet_run_inherit(const char* program, char* const argv[], CufetFailure* err, int* out_exit) {
    /* ⚠⚠ FLUSHED BEFORE THE FORK, and this is not tidiness. The child writes straight to fd 1 while
       anything this program has printed may still be sitting in stdio’s buffer — so without it the
       child’s output OVERTAKES text that was printed first. Measured: `State "before".` then a
       launch printed the child’s line above "before". Only visible when stdout is not a terminal,
       which is exactly how the test harness runs it. */
    fflush(NULL);
    int xp[2];
    if (pipe(xp) < 0) { *err = cufet_launch_failure(program, EIO); return 0; }
    fcntl(xp[1], F_SETFD, FD_CLOEXEC);   /* exec closes it → parent reads EOF = exec ok */
    pid_t pid = fork();
    if (pid < 0) { close(xp[0]); close(xp[1]); *err = cufet_launch_failure(program, EIO); return 0; }
    if (pid == 0) {
        close(xp[0]);
        execvp(program, argv);
        int e = errno; ssize_t w = write(xp[1], &e, sizeof(e)); (void)w; _exit(127);
    }
    close(xp[1]);
    int child_errno = 0;
    ssize_t xn = read(xp[0], &child_errno, sizeof(child_errno));
    close(xp[0]);
    if (xn > 0) {   /* exec failed in the child → launch failure */
        int st; cufet_wait_for(pid, &st);
        *err = cufet_launch_failure(program, child_errno);
        return 0;
    }
    int st; cufet_wait_for(pid, &st);
    if (out_exit) *out_exit = cufet_exit_status(st);
    return 1;
}

static int cufet_run_capture(const char* program, char* const argv[], const char* stdin_data,
                             const char** out_stdout, const char** out_stderr, int* out_exit,
                             CufetFailure* err) {
    int outp[2], errp[2], xp[2];
    if (pipe(outp) < 0 || pipe(errp) < 0 || pipe(xp) < 0) { *err = cufet_launch_failure(program, EIO); return 0; }
    fcntl(xp[1], F_SETFD, FD_CLOEXEC);   /* exec closes it → parent reads EOF = exec ok */
    FILE* infile = NULL; int infd = -1;
    if (stdin_data) { infile = tmpfile(); if (infile) { fputs(stdin_data, infile); fflush(infile); rewind(infile); infd = fileno(infile); } }
    pid_t pid = fork();
    if (pid < 0) {
        if (infile) fclose(infile);
        close(outp[0]); close(outp[1]); close(errp[0]); close(errp[1]); close(xp[0]); close(xp[1]);
        *err = cufet_launch_failure(program, EIO); return 0;
    }
    if (pid == 0) {
        if (infd >= 0) dup2(infd, 0);
        dup2(outp[1], 1); dup2(errp[1], 2);
        close(outp[0]); close(outp[1]); close(errp[0]); close(errp[1]); close(xp[0]);
        execvp(program, argv);
        int e = errno; ssize_t w = write(xp[1], &e, sizeof(e)); (void)w; _exit(127);
    }
    close(outp[1]); close(errp[1]); close(xp[1]);
    if (infile) fclose(infile);
    int child_errno = 0;
    ssize_t xn = read(xp[0], &child_errno, sizeof(child_errno));
    close(xp[0]);
    if (xn > 0) {   /* exec failed in the child → launch failure */
        int st; cufet_wait_for(pid, &st);
        close(outp[0]); close(errp[0]);
        *err = cufet_launch_failure(program, child_errno);
        return 0;
    }
    /* Read stdout + stderr concurrently (poll) so neither pipe filling can deadlock the other. */
    char* ob = (char*)malloc(256); size_t oc = 256, ol = 0;
    char* eb = (char*)malloc(256); size_t ec = 256, el = 0;
    struct pollfd pfd[2]; pfd[0].fd = outp[0]; pfd[0].events = POLLIN; pfd[1].fd = errp[0]; pfd[1].events = POLLIN;
    int openfds = 2;
    while (openfds > 0) {
        if (poll(pfd, 2, -1) < 0) { if (errno == EINTR) continue; break; }
        for (int i = 0; i < 2; i++) {
            if (pfd[i].fd < 0) continue;
            if (pfd[i].revents & (POLLIN | POLLHUP | POLLERR)) {
                char tmp[4096]; ssize_t r = read(pfd[i].fd, tmp, sizeof(tmp));
                if (r > 0) {
                    char** b = (i == 0) ? &ob : &eb; size_t* cap = (i == 0) ? &oc : &ec; size_t* len = (i == 0) ? &ol : &el;
                    while (*len + (size_t)r + 1 > *cap) { *cap *= 2; *b = (char*)realloc(*b, *cap); }
                    memcpy(*b + *len, tmp, (size_t)r); *len += (size_t)r;
                } else { close(pfd[i].fd); pfd[i].fd = -1; openfds--; }
            }
        }
    }
    int st; cufet_wait_for(pid, &st);
    *out_exit = cufet_exit_status(st);
    char* os = (char*)cufet_arena_alloc(ol + 1); memcpy(os, ob, ol); os[ol] = '\0';
    char* es = (char*)cufet_arena_alloc(el + 1); memcpy(es, eb, el); es[el] = '\0';
    free(ob); free(eb);
    *out_stdout = os; *out_stderr = es;
    return 1;
}

#include <signal.h>

/* What a pipe keeps of what its programs wrote: a buffer that grows, freed once copied out. */
typedef struct { char* data; size_t len; size_t cap; } CufetPipeKept;
static void cufet_pipe_keep(CufetPipeKept* k, const char* bytes, size_t n) {
    if (k->len + n + 1 > k->cap) {
        size_t cap = k->cap ? k->cap : 256;
        while (k->len + n + 1 > cap) cap *= 2;
        k->data = (char*)realloc(k->data, cap); k->cap = cap;
    }
    memcpy(k->data + k->len, bytes, n); k->len += n;
}
static const char* cufet_pipe_kept_text(CufetPipeKept* k) {
    char* s = (char*)cufet_arena_alloc(k->len + 1);
    if (k->len) memcpy(s, k->data, k->len);
    s[k->len] = '\0';
    free(k->data); k->data = NULL; k->len = k->cap = 0;
    return s;
}

/* Both ends close on exec: a child keeps only what dup2 put on 0, 1 and 2, which dup2 leaves open.
   A child holding a copy of some other hop's write end would keep that hop from ever ending. */
static int cufet_pipe_private(int p[2]) {
    if (pipe(p) < 0) return 0;
    fcntl(p[0], F_SETFD, FD_CLOEXEC); fcntl(p[1], F_SETFD, FD_CLOEXEC);
    return 1;
}
static void cufet_close_if(int* fd) { if (*fd >= 0) { close(*fd); *fd = -1; } }

/* One hop of a pipe: everything one program writes, held until the next one takes it. */
typedef struct { int from; int to; char* buf; size_t len; size_t at; int cut; } CufetPipeHop;

/* `run A | run B | …`: every program at once, each one's output handed to the next AS IT COMES,
   the way a shell runs a pipeline. `live` is the statement form — the last program's output and
   every program's errors go straight to this program's own, and nothing is kept. Otherwise the
   last program's output is kept, and every program's errors, joined in program order whatever
   order they arrived in. 1 on success, 0 when a program could not be started (*err set).

   ★★ EACH HOP PASSES THROUGH THIS PROCESS, and that is how the two backends agree on a pipe whose
   end stops reading (`yes | head -1`). When the next program has ended, handing it more fails;
   the program that wrote it is then STOPPED, and its exit status does not count toward the pipe's,
   because it ended for the pipe's sake rather than its own. A direct OS pipe would leave the writer
   to find out for itself, and how is the platform's: SIGPIPE here (status 141, which bash's
   pipefail would report), a write error and any exit code it likes on Windows, exit 1 from a
   program that ignores SIGPIPE. The interpreter passes output through itself for the same
   reason, and decides "stopped" by the same test (Interpreter.Pipes.cs, RunSubprocessPipeline).
   A program that never writes again after the next one ends is not stopped: it finishes, and its
   status counts.

   ★ Started LAST TO FIRST, so when a program cannot be started, the ones before it have never
   run — and the first is the one that can read this program's own input, or act before the
   failure is known. The ones after it were started, but are waiting on input nobody has given
   them, and are stopped with none.

   ⚠ SIGPIPE is IGNORED while the pipe runs, or this process would die of the very write that tells
   it a program has ended; it is put back afterwards. Each child sets it back to the default before
   its exec, because an ignored signal stays ignored across exec and the child would never get it.

   ⚠ An interrupt reaches every program from the terminal. poll and waitpid are retried across it,
   so the pipe waits for them to go, as a single launch does (cufet_wait_for). */
static int cufet_run_pipeline(int n, const char* const programs[], char* const* const argvs[],
                              const char* stdin_data, int live,
                              const char** out_stdout, const char** out_stderr, int* out_exit,
                              CufetFailure* err) {
    int* child_in  = (int*)malloc(sizeof(int) * (size_t)n);
    int* child_out = (int*)malloc(sizeof(int) * (size_t)n);
    int* child_err = (int*)malloc(sizeof(int) * (size_t)n);
    int* feed      = (int*)malloc(sizeof(int) * (size_t)n);   /* into program i, i > 0 */
    int* drain     = (int*)malloc(sizeof(int) * (size_t)n);   /* out of program i */
    int* errs      = (int*)malloc(sizeof(int) * (size_t)n);   /* program i's errors, kept */
    pid_t* pid     = (pid_t*)calloc((size_t)n, sizeof(pid_t));
    for (int i = 0; i < n; i++) child_in[i] = child_out[i] = child_err[i] = feed[i] = drain[i] = errs[i] = -1;
    int ok = 1, failed = 0, failed_errno = EIO;
    int p[2];
    for (int i = 1; i < n && ok; i++)
        if ((ok = cufet_pipe_private(p))) { child_in[i] = p[0]; feed[i] = p[1]; }
    for (int i = 0; i < n && ok; i++)
        if (i < n - 1 || !live)
            if ((ok = cufet_pipe_private(p))) { drain[i] = p[0]; child_out[i] = p[1]; }
    for (int i = 0; i < n && ok && !live; i++)
        if ((ok = cufet_pipe_private(p))) { errs[i] = p[0]; child_err[i] = p[1]; }
    /* ★ A temp file for the first program's input, as cufet_run_capture has it: writing into a pipe
       would block as soon as the input outgrew the pipe and nobody was reading it yet. */
    FILE* infile = NULL; int infd = -1;
    if (ok && stdin_data) {
        infile = tmpfile();
        if (!infile) ok = 0;
        else { fputs(stdin_data, infile); fflush(infile); rewind(infile); infd = fileno(infile); fcntl(infd, F_SETFD, FD_CLOEXEC); }
    }

    struct sigaction ignore, before;
    memset(&ignore, 0, sizeof(ignore)); ignore.sa_handler = SIG_IGN; sigemptyset(&ignore.sa_mask);
    sigaction(SIGPIPE, &ignore, &before);
    /* ⚠⚠ FLUSHED BEFORE THE FORKS, for the same measured reason as the terminal form. */
    fflush(NULL);

    for (int i = n - 1; i >= 0 && ok; i--) {
        int xp[2];
        if (!cufet_pipe_private(xp)) { ok = 0; failed = i; break; }
        pid_t child = fork();
        if (child < 0) { close(xp[0]); close(xp[1]); ok = 0; failed = i; break; }
        if (child == 0) {
            signal(SIGPIPE, SIG_DFL);
            int in = i > 0 ? child_in[i] : infd;
            if (in >= 0) dup2(in, 0);
            if (child_out[i] >= 0) dup2(child_out[i], 1);
            if (child_err[i] >= 0) dup2(child_err[i], 2);
            execvp(programs[i], argvs[i]);
            int e = errno; ssize_t w = write(xp[1], &e, sizeof(e)); (void)w; _exit(127);
        }
        pid[i] = child;
        close(xp[1]);
        int child_errno = 0; ssize_t xn;
        while ((xn = read(xp[0], &child_errno, sizeof(child_errno))) < 0 && errno == EINTR) { }
        close(xp[0]);
        if (xn > 0) {   /* exec failed in the child: it could not be started */
            int st; cufet_wait_for(child, &st); pid[i] = 0;
            ok = 0; failed = i; failed_errno = child_errno;
        }
    }

    /* Our copies of the children's ends go now: while we hold them no pipe can report its end. */
    for (int i = 0; i < n; i++) { cufet_close_if(&child_in[i]); cufet_close_if(&child_out[i]); cufet_close_if(&child_err[i]); }
    if (infile) fclose(infile);

    if (!ok) {
        for (int i = 0; i < n; i++) if (pid[i] > 0) kill(pid[i], SIGKILL);
        for (int i = 0; i < n; i++) if (pid[i] > 0) { int st; cufet_wait_for(pid[i], &st); }
        for (int i = 0; i < n; i++) { cufet_close_if(&feed[i]); cufet_close_if(&drain[i]); cufet_close_if(&errs[i]); }
        sigaction(SIGPIPE, &before, NULL);
        free(child_in); free(child_out); free(child_err); free(feed); free(drain); free(errs); free(pid);
        *err = cufet_launch_failure(programs[failed], failed_errno);
        return 0;
    }

    for (int i = 1; i < n; i++) fcntl(feed[i], F_SETFL, fcntl(feed[i], F_GETFL) | O_NONBLOCK);
    CufetPipeHop* hops = (CufetPipeHop*)calloc((size_t)n, sizeof(CufetPipeHop));
    for (int i = 0; i < n - 1; i++) {
        hops[i].from = drain[i]; hops[i].to = feed[i + 1];
        hops[i].buf = (char*)malloc(65536);
    }
    CufetPipeKept out_kept = {0};
    CufetPipeKept* err_kept = (CufetPipeKept*)calloc((size_t)n, sizeof(CufetPipeKept));
    int last_out = live ? -1 : drain[n - 1];

    /* One poll over everything still moving. A hop with bytes in hand waits to WRITE them; one with
       none waits to READ more. Kept streams wait to be read. */
    struct pollfd* pf = (struct pollfd*)malloc(sizeof(struct pollfd) * (size_t)(2 * n + 1));
    int* what = (int*)malloc(sizeof(int) * (size_t)(2 * n + 1));   /* hop i: i; errs i: n + i; last: -1 */
    for (;;) {
        int m = 0;
        for (int i = 0; i < n - 1; i++) {
            CufetPipeHop* h = &hops[i];
            if (h->len > 0 && h->to >= 0)        { pf[m].fd = h->to;   pf[m].events = POLLOUT; what[m++] = i; }
            else if (h->len == 0 && h->from >= 0) { pf[m].fd = h->from; pf[m].events = POLLIN;  what[m++] = i; }
        }
        for (int i = 0; i < n; i++) if (errs[i] >= 0) { pf[m].fd = errs[i]; pf[m].events = POLLIN; what[m++] = n + i; }
        if (last_out >= 0) { pf[m].fd = last_out; pf[m].events = POLLIN; what[m++] = -1; }
        if (m == 0) break;
        if (poll(pf, (nfds_t)m, -1) < 0) { if (errno == EINTR) continue; break; }
        for (int k = 0; k < m; k++) {
            if (!pf[k].revents) continue;
            char tmp[4096];
            if (what[k] == -1 || what[k] >= n) {
                int* fd = what[k] == -1 ? &last_out : &errs[what[k] - n];
                ssize_t r = read(*fd, tmp, sizeof(tmp));
                if (r > 0) cufet_pipe_keep(what[k] == -1 ? &out_kept : &err_kept[what[k] - n], tmp, (size_t)r);
                else if (r == 0 || (errno != EINTR && errno != EAGAIN)) cufet_close_if(fd);
                continue;
            }
            CufetPipeHop* h = &hops[what[k]];
            if (pf[k].fd == h->from) {
                ssize_t r = read(h->from, h->buf, 65536);
                if (r > 0) { h->len = (size_t)r; h->at = 0; }
                else if (r == 0 || (errno != EINTR && errno != EAGAIN)) {
                    cufet_close_if(&h->from);
                    cufet_close_if(&h->to);   /* the next program's end of input */
                }
            } else {
                ssize_t w = write(h->to, h->buf + h->at, h->len - h->at);
                if (w > 0) {
                    h->at += (size_t)w;
                    if (h->at == h->len) { h->len = h->at = 0; }
                } else if (w < 0 && errno != EINTR && errno != EAGAIN) {
                    /* The next program has ended: this one is stopped, for the pipe's sake. */
                    h->cut = 1; h->len = h->at = 0;
                    kill(pid[what[k]], SIGKILL);
                    cufet_close_if(&h->from);
                    cufet_close_if(&h->to);
                }
            }
        }
    }
    free(pf); free(what);
    for (int i = 0; i < n - 1; i++) { cufet_close_if(&hops[i].from); cufet_close_if(&hops[i].to); free(hops[i].buf); }
    cufet_close_if(&last_out);
    for (int i = 0; i < n; i++) cufet_close_if(&errs[i]);

    int code_kept = 0;
    for (int i = 0; i < n; i++) {
        int st; cufet_wait_for(pid[i], &st);
        /* pipefail: the last non-zero status, from a program that ended on its own. */
        int code = cufet_exit_status(st);
        if (!(i < n - 1 && hops[i].cut) && code != 0) code_kept = code;
    }
    sigaction(SIGPIPE, &before, NULL);
    *out_exit = code_kept;

    if (live) { *out_stdout = ""; *out_stderr = ""; }
    else {
        *out_stdout = cufet_pipe_kept_text(&out_kept);
        CufetPipeKept all = {0};
        for (int i = 0; i < n; i++) {
            if (err_kept[i].len) cufet_pipe_keep(&all, err_kept[i].data, err_kept[i].len);
            free(err_kept[i].data);
        }
        *out_stderr = cufet_pipe_kept_text(&all);
    }
    free(err_kept); free(hops);
    free(child_in); free(child_out); free(child_err); free(feed); free(drain); free(errs); free(pid);
    return 1;
}
#endif

""";

    // ── chase: a mutable character buffer (the `collections` book) ─────────────
    //
    // ★★ UTF-32 INSIDE, UTF-8 at the edges. Cufet text is UTF-8, where a character is one to four
    // bytes, so `item n of` over it would have to walk from the start. Storing code points
    // fixed-width makes that a subscript, which is the whole reason the type exists — and it is
    // also what makes the two backends agree, because the interpreter stores code points too. The
    // cost is 4× memory on a thing you build and discard, which is where that trade is cheapest.
    //
    // ⚠ Arena-allocated and never freed by hand: a chase is a reference type that dies with its
    // rabbit, exactly as a series or a map does, and it grows in the arena it was made in, as they do
    // (`home`). It grew in whichever was open, so one added to inside a rabbit was freed at `Done.`
    // (2026-11-25, docs/SOUNDNESS.md, `chase-1`).
    private const string ChaseRuntime =
"""
typedef struct { int32_t* data; int len; int cap; CufetArena* home; } CufetChase;

static CufetChase* cufet_chase_new(void) {
    CufetChase* c = (CufetChase*)cufet_arena_alloc(sizeof(CufetChase));
    c->len = 0; c->cap = 16; c->home = cufet_arena_here();
    c->data = (int32_t*)cufet_arena_alloc(sizeof(int32_t) * (size_t)c->cap);
    return c;
}

static void cufet_chase_push(CufetChase* c, int32_t point) {
    if (c->len == c->cap) {
        int grown = c->cap * 2;
        int32_t* moved = (int32_t*)cufet_arena_alloc_in(c->home, sizeof(int32_t) * (size_t)grown);
        memcpy(moved, c->data, sizeof(int32_t) * (size_t)c->len);
        c->data = moved; c->cap = grown;
    }
    c->data[c->len++] = point;
}

/* Appends every character of a UTF-8 text. A malformed byte is taken as one character rather
   than rejected: the lexer only ever hands over well-formed text, and a buffer is the wrong
   place to discover otherwise. */
static void cufet_chase_append(CufetChase* c, const char* text) {
    const unsigned char* p = (const unsigned char*)text;
    while (*p) {
        int32_t point; int extra;
        if      (*p < 0x80) { point = *p;        extra = 0; }
        else if ((*p & 0xE0) == 0xC0) { point = *p & 0x1F; extra = 1; }
        else if ((*p & 0xF0) == 0xE0) { point = *p & 0x0F; extra = 2; }
        else if ((*p & 0xF8) == 0xF0) { point = *p & 0x07; extra = 3; }
        else { point = *p; extra = 0; }
        p++;
        for (int i = 0; i < extra && (*p & 0xC0) == 0x80; i++) { point = (point << 6) | (*p & 0x3F); p++; }
        cufet_chase_push(c, point);
    }
}

/* How many bytes one code point needs in UTF-8. */
static int cufet_utf8_width(int32_t point) {
    if (point < 0x80) return 1;
    if (point < 0x800) return 2;
    if (point < 0x10000) return 3;
    return 4;
}

static char* cufet_utf8_put(char* out, int32_t point) {
    if (point < 0x80) { *out++ = (char)point; return out; }
    if (point < 0x800) {
        *out++ = (char)(0xC0 | (point >> 6));
        *out++ = (char)(0x80 | (point & 0x3F));
        return out;
    }
    if (point < 0x10000) {
        *out++ = (char)(0xE0 | (point >> 12));
        *out++ = (char)(0x80 | ((point >> 6) & 0x3F));
        *out++ = (char)(0x80 | (point & 0x3F));
        return out;
    }
    *out++ = (char)(0xF0 | (point >> 18));
    *out++ = (char)(0x80 | ((point >> 12) & 0x3F));
    *out++ = (char)(0x80 | ((point >> 6) & 0x3F));
    *out++ = (char)(0x80 | (point & 0x3F));
    return out;
}

/* The explicit COPY `converted to text` makes. The buffer lives on, independent. */
static const char* cufet_chase_text(CufetChase* c) {
    size_t need = 1;
    for (int i = 0; i < c->len; i++) need += (size_t)cufet_utf8_width(c->data[i]);
    char* out = (char*)cufet_arena_alloc(need);
    char* at = out;
    for (int i = 0; i < c->len; i++) at = cufet_utf8_put(at, c->data[i]);
    *at = 0;
    return out;
}

/* Printed as the COLLECTION it is — `(h, e, l, l, o)` — never as the text it will become. */
/* Sets one position, and REFUSES a text that is not exactly one character.

   ⚠ A length check at run time rather than a type error, because a text's length is not known
   until it exists. The alternative — taking the first character and dropping the rest — is the
   silent resolution this language refuses everywhere else; setting one position to "abc" is a
   mistake, not an abbreviation. Insert is the operation that takes however many. */
static void cufet_chase_set(CufetChase* c, int index1, const char* one, int line) {
    CufetChase* scratch = cufet_chase_new();
    cufet_chase_append(scratch, one);
    if (scratch->len != 1)
        cufet_raise(cufet_msgf(
            "Setting one position needs exactly one character, and \"%s\" is %d. This happened on line %d.",
            one, scratch->len, line));
    c->data[index1 - 1] = scratch->data[0];
}

/* Takes one character out and closes the gap. CUFET_LAST means the last, matching the series form. */
static void cufet_chase_remove_at(CufetChase* c, long long index1, const char* name, int line) {
    int at = (index1 == CUFET_LAST)
        ? (int)cufet_last_check(c->len, name, line)
        : (int)cufet_idx_check(index1, c->len, name, line);
    memmove(&c->data[at - 1], &c->data[at], sizeof(int32_t) * (size_t)(c->len - at));
    c->len--;
}

/* A number as a code point, or a failure naming which way it is not one. ⚠ The checker refuses a
   written-out bad value, so arriving here means the number was computed — and the wording matches
   the static message deliberately, so a reader sees one message either way. */
static int32_t cufet_code_point(CufetDec point, int line) {
    /* Whole means no fractional part once trailing zeros are gone — `cufet_dec_strip` is what
       decides that everywhere else, so it decides it here too rather than a second rule. */
    if (cufet_dec_strip(point).scale != 0)
        cufet_raise(cufet_msgf("%s is not a code point, because it is not a whole number (line %d).",
                               cufet_text_from_dec(point), line));
    long long n = cufet_to_int(point);
    if (n < 0 || n > 0x10FFFF)
        cufet_raise(cufet_msgf("%lld is outside the range of a code point — they run from 0 to U+10FFFF (line %d).",
                               n, line));
    if (n >= 0xD800 && n <= 0xDFFF)
        cufet_raise(cufet_msgf("%lld is half of a character, not one — surrogates only mean anything in pairs (line %d).",
                               n, line));
    return (int32_t)n;
}

/* One code point in, at a 0-based position. ⚠ `at` equal to the length appends. */
static void cufet_chase_insert_point(CufetChase* c, int at, int32_t point) {
    int moved = c->len - at;
    cufet_chase_push(c, 0);
    memmove(&c->data[at + 1], &c->data[at], sizeof(int32_t) * (size_t)moved);
    c->data[at] = point;
}

/* Inserts every character of a text at a 0-based position, shifting what follows. ⚠ `at` equal to
   the length appends, which is what makes the plain form and the positional forms one helper. */
static void cufet_chase_insert(CufetChase* c, int at, const char* text) {
    CufetChase* incoming = cufet_chase_new();
    cufet_chase_append(incoming, text);
    if (incoming->len == 0) return;

    int moved = c->len - at;
    for (int i = 0; i < incoming->len; i++) cufet_chase_push(c, 0);   /* grow, then shift */
    memmove(&c->data[at + incoming->len], &c->data[at], sizeof(int32_t) * (size_t)moved);
    memcpy(&c->data[at], incoming->data, sizeof(int32_t) * (size_t)incoming->len);
}

/* Takes the FIRST occurrence of one character out, by value. The one-character rule is the same
   one setting a position follows, and for the same reason: a text's length is not known until it
   exists, and keeping its first character would be the silent resolution this language refuses. */
static void cufet_chase_remove_value(CufetChase* c, const char* one, const char* name, int line) {
    CufetChase* scratch = cufet_chase_new();
    cufet_chase_append(scratch, one);
    if (scratch->len != 1)
        cufet_raise(cufet_msgf(
            "'Remove' from a chase takes exactly one character, and \"%s\" is %d. This happened on line %d.",
            one, scratch->len, line));
    for (int i = 0; i < c->len; i++) {
        if (c->data[i] != scratch->data[0]) continue;
        memmove(&c->data[i], &c->data[i + 1], sizeof(int32_t) * (size_t)(c->len - i - 1));
        c->len--;
        return;
    }
    cufet_raise(cufet_msgf("Character not found in %s on line %d.", name, line));
}

/* A sorted COPY, by code point. ⚠ The unit is the point rather than the rendered character, which
   is what keeps this identical to the interpreter — it orders the same integers. */
static CufetChase* cufet_chase_sorted(CufetChase* c, int reverse) {
    CufetChase* out = cufet_chase_new();
    for (int i = 0; i < c->len; i++) cufet_chase_push(out, c->data[i]);
    for (int a = 1; a < out->len; a++) {
        int32_t key = out->data[a];
        int j = a - 1;
        while (j >= 0 && (reverse ? out->data[j] < key : out->data[j] > key)) {
            out->data[j + 1] = out->data[j];
            j--;
        }
        out->data[j + 1] = key;
    }
    return out;
}

/* One character out, as the one-character TEXT the language calls a character. Four bytes plus a
   terminator is the most any code point needs. */
static const char* cufet_chase_at(CufetChase* c, int index1) {
    char* out = (char*)cufet_arena_alloc(5);
    char* at = cufet_utf8_put(out, c->data[index1 - 1]);
    *at = 0;
    return out;
}

/* Structural, matching the interpreter: a buffer of the same characters is the same buffer. */
static int cufet_chase_eq(CufetChase* a, CufetChase* b) {
    if (a == b) return 1;
    if (!a || !b || a->len != b->len) return 0;
    for (int i = 0; i < a->len; i++) if (a->data[i] != b->data[i]) return 0;
    return 1;
}

static const char* cufet_chase_show(CufetChase* c) {
    size_t need = 3;
    for (int i = 0; i < c->len; i++) need += (size_t)cufet_utf8_width(c->data[i]) + 2;
    char* out = (char*)cufet_arena_alloc(need);
    char* at = out;
    *at++ = 40;
    for (int i = 0; i < c->len; i++) {
        if (i > 0) { *at++ = 44; *at++ = 32; }
        at = cufet_utf8_put(at, c->data[i]);
    }
    *at++ = 41;
    *at = 0;
    return out;
}
""";

    // Matrix runtime (Arc 1D — the collections book's introduced type). A matrix is an ARENA
    // REFERENCE type like series/maps (shared on assign — matches the interpreter, where MatrixValue
    // is never deep-copied; matrices are immutable after construction, so share-vs-copy is
    // unobservable anyway). All arithmetic is EXACT CufetDec (cufet_add/cufet_mul folds — no double
    // bridge). add/sub/mul return NULL on dimension mismatch: the EMIT SITE wraps that into the
    // fallible `matrix or failure` (the typechecker requires handling — dimension mismatch is a
    // Cufet FAILURE with category "dimension-mismatch", not a crash; messages match the interpreter).
    // Element order + the multiply's k-ascending accumulation from 0 replicate Interpreter.Matrix.cs
    // exactly, so results are bit-identical.
    private const string MatrixRuntime =
"""
typedef struct { int rows; int cols; CufetDec* data; } CufetMatrix;
static CufetMatrix* cufet_mat_new(int rows, int cols) {
    CufetMatrix* m = (CufetMatrix*)cufet_arena_alloc(sizeof(CufetMatrix));
    m->rows = rows; m->cols = cols;
    m->data = (CufetDec*)cufet_arena_alloc(sizeof(CufetDec) * (size_t)rows * (size_t)cols);
    memset(m->data, 0, sizeof(CufetDec) * (size_t)rows * (size_t)cols);   /* all-zero bytes == decimal 0 */
    return m;
}
/* 1-based access, bounds-checked — the messages mirror the interpreter's RuntimeException text. */
static CufetDec cufet_mat_get(CufetMatrix* m, long long r, long long c, int line) {
    if (r < 1 || r > m->rows) cufet_raise(cufet_msgf("Row index %lld is out of range — this matrix has %d row(s) (line %d).", r, m->rows, line));
    if (c < 1 || c > m->cols) cufet_raise(cufet_msgf("Column index %lld is out of range — this matrix has %d column(s) (line %d).", c, m->cols, line));
    return m->data[(r - 1) * m->cols + (c - 1)];
}
/* The write half. Same bounds, same messages — a matrix is a pointer, so this mutates every
   binding that names it, exactly as the interpreter's shared decimal[] does. */
static void cufet_mat_set(CufetMatrix* m, long long r, long long c, CufetDec v, int line) {
    if (r < 1 || r > m->rows) cufet_raise(cufet_msgf("Row index %lld is out of range — this matrix has %d row(s) (line %d).", r, m->rows, line));
    if (c < 1 || c > m->cols) cufet_raise(cufet_msgf("Column index %lld is out of range — this matrix has %d column(s) (line %d).", c, m->cols, line));
    m->data[(r - 1) * m->cols + (c - 1)] = v;
}
/* `a matrix of R by C [filled with F]` — runtime validation for non-literal dimensions
   (literals are rejected statically by the typechecker), matching the interpreter's messages. */
static CufetMatrix* cufet_mat_sized(CufetDec rd, CufetDec cd, CufetDec fill, int line) {
    long long r = cufet_to_int(rd), c = cufet_to_int(cd);
    if (cufet_cmp(rd, cufet_dec_from_ll(r)) != 0 || r < 1 || r > 0x7FFFFFFF) cufet_raise(cufet_msgf("Matrix row count must be a positive whole number, but got %s (line %d).", cufet_text_from_dec(rd), line));
    if (cufet_cmp(cd, cufet_dec_from_ll(c)) != 0 || c < 1 || c > 0x7FFFFFFF) cufet_raise(cufet_msgf("Matrix column count must be a positive whole number, but got %s (line %d).", cufet_text_from_dec(cd), line));
    CufetMatrix* m = cufet_mat_new((int)r, (int)c);
    if (cufet_cmp(fill, cufet_dec_from_ll(0)) != 0)   /* interpreter skips the fill when it equals 0 */
        for (long long i = 0; i < r * c; i++) m->data[i] = fill;
    return m;
}
static CufetMatrix* cufet_mat_add(CufetMatrix* a, CufetMatrix* b, int line) {
    if (a->rows != b->rows || a->cols != b->cols) return NULL;
    CufetMatrix* m = cufet_mat_new(a->rows, a->cols);
    for (int i = 0; i < a->rows * a->cols; i++) m->data[i] = cufet_add(a->data[i], b->data[i], line);
    return m;
}
static CufetMatrix* cufet_mat_sub(CufetMatrix* a, CufetMatrix* b, int line) {
    if (a->rows != b->rows || a->cols != b->cols) return NULL;
    CufetMatrix* m = cufet_mat_new(a->rows, a->cols);
    for (int i = 0; i < a->rows * a->cols; i++) m->data[i] = cufet_sub(a->data[i], b->data[i], line);
    return m;
}
/* Scaling: every element times a scalar. Returns non-NULL always — there are no dimensions to
   disagree, which is why the emit site does not wrap it in a failable the way the others are. */
static CufetMatrix* cufet_mat_scale(CufetMatrix* a, CufetDec f, int line) {
    CufetMatrix* m = cufet_mat_new(a->rows, a->cols);
    for (int i = 0; i < a->rows * a->cols; i++) m->data[i] = cufet_mul(a->data[i], f, line);
    return m;
}
static CufetMatrix* cufet_mat_mul(CufetMatrix* a, CufetMatrix* b, int line) {   /* real matrix product, m×n · n×p */
    if (a->cols != b->rows) return NULL;
    CufetMatrix* m = cufet_mat_new(a->rows, b->cols);
    for (int r = 0; r < a->rows; r++)
        for (int c = 0; c < b->cols; c++) {
            CufetDec s = cufet_dec_from_ll(0);
            for (int k = 0; k < a->cols; k++)
                s = cufet_add(s, cufet_mul(a->data[r * a->cols + k], b->data[k * b->cols + c], line), line);
            m->data[r * b->cols + c] = s;
        }
    return m;
}
static CufetMatrix* cufet_mat_transpose(CufetMatrix* a) {
    CufetMatrix* m = cufet_mat_new(a->cols, a->rows);
    for (int r = 0; r < a->rows; r++)
        for (int c = 0; c < a->cols; c++)
            m->data[c * a->rows + r] = a->data[r * a->cols + c];
    return m;
}
/* matrix((1, 2), (3, 4)) — matches the interpreter's FormatMatrix exactly. */
static void cufet_mat_write(CufetMatrix* m) {
    cufet_put("matrix(");
    for (int r = 0; r < m->rows; r++) {
        if (r) cufet_put(", ");
        cufet_put("(");
        for (int c = 0; c < m->cols; c++) { if (c) cufet_put(", "); cufet_write_number(m->data[r * m->cols + c]); }
        cufet_put(")");
    }
    cufet_put(")");
}

""";

    // Chance runtime (Arc 1E — the chance book). A small self-contained xorshift64* PRNG: seedable
    // via `Seed the chance with N` (truncated to integer, mixed, nonzero-forced), lazily time-seeded
    // on first use when unseeded (each run differs, like the interpreter's unseeded Random). The
    // observable GUARANTEE is per-backend: a seeded run is self-consistent (same seed → same
    // sequence within this backend); cross-backend sequences intentionally differ (settled fork —
    // invariants, not bit-identity). Single global state, matching the interpreter's one _rng.
    private const string ChanceRuntime =
"""
#include <time.h>
static unsigned long long cufet_rng_state;
static int cufet_rng_inited = 0;
static void cufet_rng_seed(long long s) {
    unsigned long long z = (unsigned long long)s + 0x9E3779B97F4A7C15ULL;   /* splitmix64 mix */
    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9ULL;
    z = (z ^ (z >> 27)) * 0x94D049BB133111EBULL;
    cufet_rng_state = z ^ (z >> 31);
    if (cufet_rng_state == 0) cufet_rng_state = 88172645463325252ULL;
    cufet_rng_inited = 1;
}
static unsigned long long cufet_rng_u64(void) {
    if (!cufet_rng_inited) cufet_rng_seed((long long)time(NULL) ^ ((long long)clock() << 20));
    unsigned long long x = cufet_rng_state;
    x ^= x << 13; x ^= x >> 7; x ^= x << 17;
    cufet_rng_state = x;
    return x * 0x2545F4914F6CDD1DULL;
}
static long long cufet_rng_below(long long bound) {   /* uniform-ish in [0, bound); bound > 0 */
    return (long long)(cufet_rng_u64() % (unsigned long long)bound);
}
/* `a random number from L to H` — inclusive bounds ([lo, hi], matching .Next(lo, hi+1)); the
   decimal low>high check + message mirror the interpreter's RuntimeException. */
static CufetDec cufet_random_number(CufetDec low, CufetDec high, int line) {
    if (cufet_cmp(low, high) > 0)
        cufet_raise(cufet_msgf("Random number range is invalid: low (%s) is greater than high (%s) (line %d).",
                    cufet_text_from_dec(low), cufet_text_from_dec(high), line));
    long long lo = cufet_to_int(low), hi = cufet_to_int(high);
    /* Unsigned, so that a range as wide as 64 bits is still a range: its width wraps to 0. */
    unsigned long long span = (unsigned long long)hi - (unsigned long long)lo + 1ULL, r = cufet_rng_u64();
    return cufet_dec_from_ll((long long)((unsigned long long)lo + (span == 0 ? r : r % span)));
}

""";

    // SIGINT signal substrate (CONC.E): true-preemptive interrupt. Emitted when the program uses
    // interrupt constructs OR concurrency (blocked channel-waits become interruptible). The handler is
    // MINIMAL + async-signal-safe (it only sets an atomic flag); all real work happens at cooperative
    // checkpoints (`Yield.`, channel-waits) in normal thread flow. An unhandled interrupt unwinds via a
    // per-thread longjmp landing pad — the main thread's pad tears down (pop all arenas, free channels,
    // flush) + exits; a worker's pad runs its local cleanup + returns (reaped by the structured join).
    // POSIX-guarded; on non-unix (mingw) it degrades to no-op stubs (Ctrl-C = default terminate).
    private const string SignalRuntime =
"""
#if defined(__unix__) || defined(__APPLE__)
#include <signal.h>
#include <setjmp.h>
/* The landing pad is established the same way everywhere; only the FLAVOR of setjmp differs.
   sigsetjmp/siglongjmp save and restore the signal mask, which is what makes the unwind safe from
   a signal-interrupted checkpoint — and which mingw has no notion of. */
#define CUFET_SETJMP(b) sigsetjmp((b), 1)
#define CUFET_LONGJMP(b) siglongjmp((b), 1)
static volatile sig_atomic_t cufet_interrupted = 0;
static _Thread_local sigjmp_buf cufet_thread_top;   /* this thread's interrupt landing pad */
static _Thread_local int cufet_pad_set = 0;          /* 1 once this thread has established its pad */
static void cufet_sigint_handler(int sig) { (void)sig; cufet_interrupted = 1; }   /* async-signal-safe */
static void cufet_install_sigint(void) {
    struct sigaction sa; memset(&sa, 0, sizeof(sa));
    sa.sa_handler = cufet_sigint_handler;
    sigaction(SIGINT, &sa, NULL);
}
/* Cooperative interrupt checkpoint: if an interrupt is pending and this thread has a landing pad,
   unwind to it. No-op if no pad (a raw task thread) — its caller handles the -1 recv sentinel. */
static void cufet_checkpoint(void) {
    if (cufet_interrupted && cufet_pad_set) {
        if (cufet_fault_slot) cufet_tasks_drop(0);   /* a task's own tasks see the interrupt too */
        CUFET_OUT_RELEASE_ALL(); siglongjmp(cufet_thread_top, 1);
    }
}
#else
/* mingw: no sigaction and no signal mask, so Ctrl-C keeps its default (terminate) and the
   checkpoint never unwinds — `cufet_interrupted` is never set. The landing pad still EXISTS,
   because the task and pipe machinery establishes one unconditionally; here setjmp always returns
   0 and the body simply runs. Declaring it is what lets threads compile on a platform that has
   pthreads (mingw-w64 ships winpthreads) but not POSIX signals. */
#include <setjmp.h>
/* ⚠ The no-unwind form, like the exception pad. Nothing longjmps to this pad on mingw today —
   cufet_interrupted is never set — but a pad established with a bare `setjmp` is a crash waiting
   for the day something does jump to it, and the two pads should not differ in a way nobody
   intended. See CUFET_PLAIN_SETJMP. */
#define CUFET_SETJMP(b) CUFET_PLAIN_SETJMP(b)
/* ★ The day something jumps to this pad, anticipated by the note above, is today: an
   unhandled fault in a worker unwinds here on mingw exactly as it does under POSIX. */
#define CUFET_LONGJMP(b) longjmp((b), 1)
static volatile int cufet_interrupted = 0;
static _Thread_local jmp_buf cufet_thread_top;
static _Thread_local int cufet_pad_set = 0;
static void cufet_install_sigint(void) {}
static void cufet_checkpoint(void) {}
#endif

/* ── A task fault travels to its rabbit, not to exit() (cufet_fault_slot) ──────────────────── */
static int cufet_worker_fault(const char* msg) {
    if (!cufet_fault_slot || !cufet_pad_set) return 0;   /* main thread, or no pad: caller exits */
    /* ⚠ malloc, not the arena. The message was built in this thread's arena, which the epilogue
       pops on the way out, and the rabbit reads it after the thread is gone. This is the one
       allocation in the fault path that outlives its region on purpose; the join frees it. */
    size_t n = strlen(msg) + 1;
    char* b = (char*)malloc(n);
    if (b) { memcpy(b, msg, n); *cufet_fault_slot = b; }
    CUFET_OUT_RELEASE_ALL();   /* the worker may be mid-print; its pad is past the unlock */
    CUFET_LONGJMP(cufet_thread_top);
    return 0;   /* unreachable */
}


""";

    // Concurrency runtime (CONC.A+B): pthreads + a thread-safe channel (mutex + condvar). Emitted
    // only when tasks/channels are used; POSIX-guarded (Linux-targeted, WSL-verified). The channel is
    // ONE type-erased container (like the interpreter's single ChannelValue holding `object`s): each
    // node carries a `void*` to a malloc'd, fully-heap-owned envelope of the element value (built by
    // the per-element-type `cchan_<T>_heapenv` deep-copy on send). Recv hands the envelope back; the
    // caller arena-copies it in + frees it. Teardown of un-received nodes frees each envelope via the
    // channel's `freeval` (installed at creation from the element type) — so channel-of-T is race-free
    // and leak-free by the same construction as the number-only A+B channel, for arbitrary T.
    private const string ConcurrencyRuntime =
"""
#if defined(__unix__) || defined(__APPLE__) || defined(__MINGW32__)
#include <pthread.h>
#include <time.h>
#define CUFET_ALT_MAX 4096
typedef struct cufet_chan_node { void* val; unsigned long long stamp; struct cufet_chan_node* next; } cufet_chan_node;
/* `mine` and `arena`: a channel made in a rabbit is on the list of the thread that opened it, with
   that rabbit's arena depth, and goes when the rabbit does. */
typedef struct cufet_chan { pthread_mutex_t m; pthread_cond_t c; cufet_chan_node* head; cufet_chan_node* tail; int closed; unsigned long long closed_stamp; void (*freeval)(void*); struct cufet_chan* mine; int arena; int holds; } cufet_chan;
/* ★ Every send and every close takes the next number from one counter, so an automatic rabbit can
   tell which of several channels holds what was sent FIRST. And every send and close bumps one
   generation and wakes whoever is choosing — that is how a wait on several channels at once
   sleeps without missing the send that should wake it. */
static unsigned long long cufet_chan_stamp = 0;
static pthread_mutex_t cufet_sel_m = PTHREAD_MUTEX_INITIALIZER;
static pthread_cond_t cufet_sel_c = PTHREAD_COND_INITIALIZER;
static unsigned long long cufet_sel_gen = 0;
static void cufet_sel_notify(void) {
    pthread_mutex_lock(&cufet_sel_m); cufet_sel_gen++; pthread_cond_broadcast(&cufet_sel_c); pthread_mutex_unlock(&cufet_sel_m);
}
/* ── A named task's result box ───────────────────────────────────────────────
   The task publishes its result envelope here exactly once; any number of awaiters — the rabbit
   body, other tasks, or the same awaiter twice — wait for it and deep-copy into their own arena.

   ★ Nobody joins at an await site. pthread_join happens once, in the rabbit's Done. teardown,
   which the structured guarantee requires anyway. That is what makes N awaiters safe BY
   CONSTRUCTION: a check-then-join guard is only sound while exactly one thread may run it, and
   `the awaited result of x` can now appear in several tasks at once.

   The box owns the envelope until teardown frees it through `freeenv`, so awaiters only ever
   read it. Awaiters copy rather than share because arenas are thread-local — each one needs the
   value in its own. */
typedef struct {
    pthread_mutex_t m;
    pthread_cond_t  c;
    int    done;                  /* published (a NULL env means the task was abandoned) */
    void*  env;                   /* malloc'd result envelope, owned by the box */
    void (*freeenv)(void*);       /* per-element-type deep free, recorded at spawn */
    /* ★ An unhandled fault in the task, handed to whoever awaits it. NULL when the task ended
       normally or was abandoned by an interrupt — those are different endings and the await has
       to tell them apart, which is what went wrong: the await's NULL branch was written for the
       interrupt and started catching faults too, fabricating a zeroed result for the awaiter. */
    char*  fault;
    /* Whether anyone READ this box. Reading takes ownership of the failure, so the rabbit's
       Done. reports only faults nobody claimed. */
    int    read;
} cufet_rbox;

/* ── A task ──────────────────────────────────────────────────────────────────
   One started, from its start until its rabbit is done with it. Kept in a record of its own, on a
   list of the thread that started it, newest first. ★ It was four arrays in the rabbit's C frame,
   and a rabbit left early leaves its frame while its tasks run: they wrote their faults there. */
typedef struct cufet_task {
    struct cufet_task* older;     /* the one this thread started before it */
    struct cufet_task* after;     /* a sequential rabbit's: the one to wait for first */
    int    arena;                 /* its rabbit's arena depth */
    int    ended;                 /* under cufet_wait_m */
    int    joined;                /* its owner's alone */
    pthread_t thr;
    char*  fault;                 /* its unhandled exception, malloc'd */
    cufet_rbox* box;              /* a named task's; NULL for one nobody can await */
    int    stage;                 /* a pipe's stage, whose fault ends the program */
    struct cufet_task* kids;      /* the ones it started itself, once it has ended: its rabbit's too */
    void* (*fn)(void*);
    void*  arg;
} cufet_task;
static _Thread_local cufet_task* cufet_kids = NULL;
static _Thread_local cufet_chan* cufet_mine = NULL;

/* ── Waiting for what never comes ────────────────────────────────────────────
   Every wait for another task is on one list while it lasts. When every thread there is has a wait
   on it, and not one of those waits could end, none ever will: each wait on a CHANNEL then stops
   with an exception that says so. The others are for a task to end, and end once it has. It hung
   (2026-12-28), and the interpreter had its own answer, a .NET one; Interpreter.Scheduler.cs,
   Waiting, is this rule there.

   ★ Looked at only by a wait that has gone 50ms without waking, so a program that is getting on
   pays nothing but the listing, and only when it does have to wait.
   ★ Exact, though the waits are looked at one by one: joining the list needs cufet_wait_m, which the
   look holds, so a thread found waiting and not `over` has been waiting since before it began.
   ⚠ `over` is set under the channel's own lock, with the take: between taking the last item and
   leaving the list, a thread is running and its channel looks empty.
   ⚠ Lock order: cufet_wait_m, then a channel's or a box's. Nobody joins the list holding one. */
typedef struct cufet_wait {
    struct cufet_wait* next;
    cufet_chan** chs; int nchs;   /* for a delivery from one of these; */
    int quiet;                    /*   a pipe stage's input, which a stage's ending closes */
    cufet_rbox* box;              /* or for a task's result; */
    cufet_task* prev;             /* or for the task before; */
    cufet_task* kids; int arena;  /* or for this thread's own tasks, from this depth up */
    int over; int stuck;
} cufet_wait;
static pthread_mutex_t cufet_wait_m = PTHREAD_MUTEX_INITIALIZER;
static pthread_cond_t cufet_ended_c = PTHREAD_COND_INITIALIZER;
static cufet_wait* cufet_waits = NULL;
static int cufet_nwaits = 0, cufet_nthreads = 1;
static void cufet_wait_on(cufet_wait* w) {
    pthread_mutex_lock(&cufet_wait_m);
    w->next = cufet_waits; cufet_waits = w; cufet_nwaits++;
    pthread_mutex_unlock(&cufet_wait_m);
}
static void cufet_wait_off(cufet_wait* w) {
    pthread_mutex_lock(&cufet_wait_m);
    cufet_wait** at = &cufet_waits;
    while (*at != w) at = &(*at)->next;
    *at = w->next; cufet_nwaits--;
    pthread_mutex_unlock(&cufet_wait_m);
}
static int cufet_wait_can_end(cufet_wait* w) {   /* cufet_wait_m held */
    if (__atomic_load_n(&w->stuck, __ATOMIC_SEQ_CST)) return 1;   /* told already, and about to go on */
    for (int i = 0; i < w->nchs; i++) {
        pthread_mutex_lock(&w->chs[i]->m);
        int can = w->chs[i]->head || w->chs[i]->closed || __atomic_load_n(&w->over, __ATOMIC_SEQ_CST);
        pthread_mutex_unlock(&w->chs[i]->m);
        if (can) return 1;
    }
    if (w->nchs) return 0;
    if (w->box) { pthread_mutex_lock(&w->box->m); int done = w->box->done; pthread_mutex_unlock(&w->box->m); return done; }
    if (w->prev) return w->prev->ended;
    for (cufet_task* t = w->kids; t && t->arena >= w->arena; t = t->older) if (!t->ended) return 0;
    return 1;
}
static void cufet_wait_check(void) {
    pthread_mutex_lock(&cufet_wait_m);
    /* ★ Not after an interrupt: that ends every task that runs, so the last wait to notice it would look
       like a dead end. The flag is read under the lock, and a task that it ended has taken it since. */
    int dead = !cufet_interrupted && cufet_nwaits == cufet_nthreads;
    for (cufet_wait* w = cufet_waits; dead && w; w = w->next) if (cufet_wait_can_end(w)) dead = 0;
    /* All at once, so that a channel closed by one on its way out changes nobody's answer. */
    if (dead) for (cufet_wait* w = cufet_waits; w; w = w->next)
        if (w->nchs && !w->quiet) __atomic_store_n(&w->stuck, 1, __ATOMIC_SEQ_CST);
    pthread_mutex_unlock(&cufet_wait_m);
}
/* One 50ms sleep on a condition: 1 when it was slept through. Never longer, so that a waiting thread
   sees an interrupt (CONC.E) and takes its turn at the look above. */
static int cufet_wait_nap(pthread_cond_t* c, pthread_mutex_t* m) {
    struct timespec ts; clock_gettime(CLOCK_REALTIME, &ts);
    ts.tv_nsec += 50000000L; if (ts.tv_nsec >= 1000000000L) { ts.tv_sec++; ts.tv_nsec -= 1000000000L; }
    return pthread_cond_timedwait(c, m, &ts) != 0;
}

static cufet_chan* cufet_chan_make(void (*freeval)(void*)) {
    cufet_chan* ch = (cufet_chan*)calloc(1, sizeof(cufet_chan));
    pthread_mutex_init(&ch->m, NULL); pthread_cond_init(&ch->c, NULL);
    ch->freeval = freeval; ch->holds = 1;
    return ch;
}
/* A channel made in the rabbit whose arena is `arena`. */
static cufet_chan* cufet_chan_new(void (*freeval)(void*), int arena) {
    cufet_chan* ch = cufet_chan_make(freeval);
    ch->arena = arena; ch->mine = cufet_mine; cufet_mine = ch;
    return ch;
}
/* Enqueues a heap envelope (already a self-contained deep copy of the element — no arena pointers).
   `name` is the channel as the program calls it, or NULL. Interpreter.Channels.cs has the message. */
static void cufet_chan_send(cufet_chan* ch, void* env, const char* name, int line) {
    pthread_mutex_lock(&ch->m);
    if (ch->closed) {
        pthread_mutex_unlock(&ch->m);
        if (ch->freeval) ch->freeval(env);
        if (name) cufet_raise(cufet_msgf("'%s' is closed, so nothing more can be sent through it on line %d. 'Close %s.' goes after the last 'Send'.", name, line, name));
        cufet_raise(cufet_msgf("This channel is closed, so nothing more can be sent through it on line %d. 'Close' goes after the last 'Send'.", line));
    }
    cufet_chan_node* n = (cufet_chan_node*)malloc(sizeof(cufet_chan_node));
    n->val = env; n->next = NULL;
    n->stamp = __atomic_add_fetch(&cufet_chan_stamp, 1, __ATOMIC_SEQ_CST);
    if (ch->tail) ch->tail->next = n; else ch->head = n; ch->tail = n;
    pthread_cond_signal(&ch->c); pthread_mutex_unlock(&ch->m);
    cufet_sel_notify();
}
/* Blocking receive → 1 with *out set to the heap envelope if a value is available, 0 if the channel
   is empty-and-closed (→ Cufet void), -1 if a SIGINT arrived while blocked (CONC.E — the caller runs
   a checkpoint), -2 if nothing will ever come (cufet_wait). Frees the node (not the envelope — the
   caller arena-copies from it, then frees it via cchan_<T>_freeenv). */
static int cufet_chan_take(cufet_chan* ch, void** out, int quiet) {
    cufet_wait w; memset(&w, 0, sizeof w);
    w.chs = &ch; w.nchs = 1; w.quiet = quiet;
    int listed = 0, got = 0;
    pthread_mutex_lock(&ch->m);
    while (!ch->head && !ch->closed && !__atomic_load_n(&w.stuck, __ATOMIC_SEQ_CST)) {
        if (cufet_interrupted) { got = -1; break; }
        if (!listed) {
            pthread_mutex_unlock(&ch->m); cufet_wait_on(&w); listed = 1; pthread_mutex_lock(&ch->m);
            continue;
        }
        if (cufet_wait_nap(&ch->c, &ch->m)) { pthread_mutex_unlock(&ch->m); cufet_wait_check(); pthread_mutex_lock(&ch->m); }
    }
    cufet_chan_node* n = NULL;
    if (__atomic_load_n(&w.stuck, __ATOMIC_SEQ_CST)) got = -2;
    else if (got == 0 && ch->head) {
        n = ch->head; ch->head = n->next; if (!ch->head) ch->tail = NULL;
        got = 1;
    }
    __atomic_store_n(&w.over, 1, __ATOMIC_SEQ_CST);
    pthread_mutex_unlock(&ch->m);
    if (listed) cufet_wait_off(&w);
    if (n) { *out = n->val; free(n); }
    return got;
}
/* `the delivery from <channel>`. The messages are Interpreter.Channels.cs's too. */
static void cufet_never_comes(const char* name, int line) {
    if (name) cufet_raise(cufet_msgf("The delivery from '%s' on line %d will never come: nothing else is still running that could send one. "
        "Write 'Close %s.' after the last 'Send', and a delivery is void once '%s' is empty.", name, line, name, name));
    cufet_raise(cufet_msgf("The delivery on line %d will never come: nothing else is still running that could send one. "
        "Close the channel after the last 'Send', and a delivery is void once it's empty.", line));
}
static int cufet_chan_recv(cufet_chan* ch, void** out, const char* name, int line) {
    int got = cufet_chan_take(ch, out, 0);
    if (got == -2) cufet_never_comes(name, line);
    return got;
}

static cufet_rbox* cufet_rbox_new(void (*freeenv)(void*)) {
    cufet_rbox* b = (cufet_rbox*)malloc(sizeof(cufet_rbox));
    pthread_mutex_init(&b->m, NULL);
    pthread_cond_init(&b->c, NULL);
    b->done = 0; b->env = NULL; b->freeenv = freeenv; b->fault = NULL; b->read = 0;
    return b;
}
/* Recorded by the task on its way out, before it publishes. The message is the malloc'd copy the
   worker made, and the box owns it from here. */
static void cufet_rbox_set_fault(cufet_rbox* b, char* msg) {
    if (!b) return;
    pthread_mutex_lock(&b->m);
    b->fault = msg;
    pthread_mutex_unlock(&b->m);
}

/* The awaiter's side: takes the fault AND marks the box read, in one lock, so two awaiters
   cannot both decide they were the one who claimed it. NULL when there is no fault. */
static char* cufet_rbox_take_fault(cufet_rbox* b) {
    if (!b) return NULL;
    pthread_mutex_lock(&b->m);
    char* f = b->fault; b->read = 1;
    pthread_mutex_unlock(&b->m);
    return f;
}

static void cufet_rbox_publish(cufet_rbox* b, void* env) {
    if (!b) { if (env) free(env); return; }
    pthread_mutex_lock(&b->m);
    b->env = env; b->done = 1;
    pthread_cond_broadcast(&b->c);
    pthread_mutex_unlock(&b->m);
}
/* Returns the envelope, still owned by the box. Waits on a 50ms poll for the same reason
   cufet_chan_take does: a thread blocked in an untimed wait cannot notice SIGINT, and INT.1
   made every blocking point interruptible. NULL means abandoned — the caller checkpoints. */
static void* cufet_rbox_await(cufet_rbox* b) {
    cufet_wait w; memset(&w, 0, sizeof w);
    w.box = b;
    int listed = 0; void* e = NULL;
    pthread_mutex_lock(&b->m);
    while (!b->done && !cufet_interrupted) {
        if (!listed) {
            pthread_mutex_unlock(&b->m); cufet_wait_on(&w); listed = 1; pthread_mutex_lock(&b->m);
            continue;
        }
        if (cufet_wait_nap(&b->c, &b->m)) { pthread_mutex_unlock(&b->m); cufet_wait_check(); pthread_mutex_lock(&b->m); }
    }
    if (b->done) e = b->env;
    pthread_mutex_unlock(&b->m);
    if (listed) cufet_wait_off(&w);
    return e;
}
static void cufet_rbox_free(cufet_rbox* b) {
    if (!b) return;
    if (b->fault) free(b->fault);
    if (b->env) { if (b->freeenv) b->freeenv(b->env); else free(b->env); }
    pthread_mutex_destroy(&b->m);
    pthread_cond_destroy(&b->c);
    free(b);
}

static void cufet_chan_close(cufet_chan* ch) {
    pthread_mutex_lock(&ch->m);
    if (!ch->closed) { ch->closed = 1; ch->closed_stamp = __atomic_add_fetch(&cufet_chan_stamp, 1, __ATOMIC_SEQ_CST); }
    pthread_cond_broadcast(&ch->c); pthread_mutex_unlock(&ch->m);
    cufet_sel_notify();
}
/* An automatic rabbit's choice. Waits until one of the n channels holds something or is closed and
   empty, then takes what was SENT FIRST across all of them: returns its index, with *out the heap
   envelope and *has 1 — or *has 0 for a closed, empty channel, whose task runs with void. -1 when
   a SIGINT arrived while waiting (the caller checkpoints). Two entries naming the same channel see
   the same item, and the strict `<` gives it to the one written first.
   ⚠ The pick and the take are two steps, so another receiver can take the item in between; the
   take re-checks the stamp and the loop simply looks again.
   ⚠ And `stuck` is read again at the take: once every wait is told, whoever wakes first closes
   channels as it leaves, and this one must not take that for an answer. */
static int cufet_chan_select(cufet_chan** chs, int n, void** out, int* has, int line) {
    cufet_wait w; memset(&w, 0, sizeof w);
    w.chs = chs; w.nchs = n;
    int listed = 0, got = -1;
    while (!cufet_interrupted && !__atomic_load_n(&w.stuck, __ATOMIC_SEQ_CST)) {
        pthread_mutex_lock(&cufet_sel_m); unsigned long long gen = cufet_sel_gen; pthread_mutex_unlock(&cufet_sel_m);
        int best = -1; unsigned long long bstamp = 0;
        for (int i = 0; i < n; i++) {
            cufet_chan* ch = chs[i]; int ready = 0; unsigned long long s = 0;
            pthread_mutex_lock(&ch->m);
            if (ch->head) { ready = 1; s = ch->head->stamp; }
            else if (ch->closed) { ready = 1; s = ch->closed_stamp; }
            pthread_mutex_unlock(&ch->m);
            if (ready && (best < 0 || s < bstamp)) { best = i; bstamp = s; }
        }
        if (best >= 0) {
            cufet_chan* ch = chs[best]; cufet_chan_node* nd = NULL; int taken = 0;
            pthread_mutex_lock(&ch->m);
            if (__atomic_load_n(&w.stuck, __ATOMIC_SEQ_CST)) { pthread_mutex_unlock(&ch->m); break; }
            if (ch->head && ch->head->stamp == bstamp) {
                nd = ch->head; ch->head = nd->next; if (!ch->head) ch->tail = NULL;
                taken = 1;
            }
            else if (!ch->head && ch->closed && ch->closed_stamp == bstamp) taken = 1;
            if (taken) __atomic_store_n(&w.over, 1, __ATOMIC_SEQ_CST);
            pthread_mutex_unlock(&ch->m);
            if (!taken) continue;
            *out = nd ? nd->val : NULL; *has = nd != NULL;
            free(nd); got = best;
            break;
        }
        if (!listed) { cufet_wait_on(&w); listed = 1; continue; }
        int slept = 0;
        pthread_mutex_lock(&cufet_sel_m);
        if (cufet_sel_gen == gen) slept = cufet_wait_nap(&cufet_sel_c, &cufet_sel_m);
        pthread_mutex_unlock(&cufet_sel_m);
        if (slept) cufet_wait_check();
    }
    int stuck = got < 0 && __atomic_load_n(&w.stuck, __ATOMIC_SEQ_CST);
    if (listed) cufet_wait_off(&w);
    if (stuck) cufet_raise(cufet_msgf("The automatic rabbit on line %d is waiting for a delivery that will never come: nothing else is still running "
        "that could send one. Close a channel after the last 'Send', and its task gets void once it's empty.", line));
    return got;
}

static void cufet_chan_free(cufet_chan* ch) {   /* frees un-received envelopes (teardown/close-with-pending) */
    cufet_chan_node* n = ch->head; while (n) { cufet_chan_node* x = n->next; if (ch->freeval) ch->freeval(n->val); free(n); n = x; }
    pthread_mutex_destroy(&ch->m); pthread_cond_destroy(&ch->c); free(ch);
}
/* A channel made outside any rabbit (ruled 2026-11-30): it lives as long as the arena current where
   it was made, as a series made there does, and goes when that arena is popped (cufet_arena_on_pop).
   NOT on this thread's list: an exception unwind pops arenas, and that is what frees it — on the list
   as well, the unwind would free it first and the pop free it again. */
static void cufet_chan_drop(cufet_chan* ch) { if (ch && __atomic_sub_fetch(&ch->holds, 1, __ATOMIC_SEQ_CST) == 0) cufet_chan_free(ch); }
static void cufet_chan_fin(void* p) { cufet_chan_drop((cufet_chan*)p); }
/* ★ A channel is shared, so what crosses inside a copied value is the channel itself, and the value may
   outlast the rabbit that made it: an ask sent with the channel its answer goes to, say. So every copy
   holds it, the one in an envelope until the envelope is freed, the one in an arena until that arena is
   popped, and the last to let go frees it. One holder: the arena or rabbit it was made in.
   ⚠ A channel sent through itself, inside an object, holds itself, and is not freed. */
static cufet_chan* cufet_chan_hold(cufet_chan* ch, int in_arena) {
    if (!ch) return ch;
    __atomic_add_fetch(&ch->holds, 1, __ATOMIC_SEQ_CST);
    if (in_arena) cufet_arena_on_pop(cufet_arena_here(), cufet_chan_fin, ch);
    return ch;
}
static cufet_chan* cufet_chan_new_in_arena(void (*freeval)(void*)) {
    cufet_chan* ch = cufet_chan_make(freeval);
    cufet_arena_on_pop(cufet_arena_here(), cufet_chan_fin, ch);
    return ch;
}
/* The channels of this thread's rabbits above arena `level`: freed, or, when a value leaves with the
   jump, handed to the arena it lands in, since the value may be one of them. */
static void cufet_chans_leave(int level, int keep) {
    while (cufet_mine && cufet_mine->arena > level) {
        cufet_chan* ch = cufet_mine; cufet_mine = ch->mine;
        if (keep) cufet_arena_on_pop(cufet_arenas[level], cufet_chan_fin, ch);
        else cufet_chan_drop(ch);
    }
}
/* Interrupt-teardown helper: the unwind longjmp'd past the frees of this thread's channels. */
static void cufet_free_all_chans(void) { cufet_chans_leave(-1, 0); }

/* ── Starting tasks, and waiting for them ───────────────────────────────────── */
static void* cufet_task_main(void* p) {
    cufet_task* t = (cufet_task*)p;
    if (t->after) {
        cufet_wait w; memset(&w, 0, sizeof w);
        w.prev = t->after;
        cufet_wait_on(&w);
        pthread_mutex_lock(&cufet_wait_m);
        while (!t->after->ended) pthread_cond_wait(&cufet_ended_c, &cufet_wait_m);
        pthread_mutex_unlock(&cufet_wait_m);
        cufet_wait_off(&w);
    }
    if (!t->stage) cufet_fault_slot = &t->fault;
    t->fn(t->arg);
    pthread_mutex_lock(&cufet_wait_m);
    t->kids = cufet_kids; cufet_kids = NULL;   /* its inner rabbits' are gone; these are its rabbit's */
    t->ended = 1; cufet_nthreads--;
    pthread_cond_broadcast(&cufet_ended_c);
    pthread_mutex_unlock(&cufet_wait_m);
    return NULL;
}
static void cufet_task_start(int arena, void* (*fn)(void*), void* arg, cufet_rbox* box, int sequential, int stage) {
    cufet_task* t = (cufet_task*)calloc(1, sizeof(cufet_task));
    t->arena = arena; t->fn = fn; t->arg = arg; t->box = box; t->stage = stage;
    if (sequential && cufet_kids && cufet_kids->arena == arena) t->after = cufet_kids;
    /* Counted before it exists: the look must never find it missing and call the rest a dead end. */
    pthread_mutex_lock(&cufet_wait_m); cufet_nthreads++; pthread_mutex_unlock(&cufet_wait_m);
    if (pthread_create(&t->thr, NULL, cufet_task_main, t) != 0) {
        fflush(stdout);
        fprintf(stderr, "The system wouldn't start another task: too many are running at once.\n");
        exit(1);
    }
    t->older = cufet_kids; cufet_kids = t;
}
/* Waits for these tasks from arena `arena` up, then for the ones they started, and so on down. Joining
   one twice is undefined. */
static void cufet_tasks_join_from(cufet_task* kids, int arena) {
    if (!kids || kids->arena < arena) return;
    cufet_wait w; memset(&w, 0, sizeof w);
    w.kids = kids; w.arena = arena;
    cufet_wait_on(&w);
    for (cufet_task* t = kids; t && t->arena >= arena; t = t->older)
        if (!t->joined) { pthread_join(t->thr, NULL); t->joined = 1; }
    cufet_wait_off(&w);
    for (cufet_task* t = kids; t && t->arena >= arena; t = t->older) cufet_tasks_join_from(t->kids, 0);
}
/* This thread's tasks from arena `arena` up. */
static void cufet_tasks_join(int arena) { cufet_tasks_join_from(cufet_kids, arena); }
static void cufet_task_free(cufet_task* t) {
    while (t->kids) { cufet_task* k = t->kids; t->kids = k->older; cufet_task_free(k); }
    if (t->box) cufet_rbox_free(t->box); else free(t->fault);   /* a box owns its task's fault */
    free(t);
}
static void cufet_tasks_free(int arena) {
    while (cufet_kids && cufet_kids->arena >= arena) {
        cufet_task* t = cufet_kids; cufet_kids = t->older;
        cufet_task_free(t);
    }
}
/* Those tasks oldest first, then the ones they started, and so on down: Interpreter.FinishStarted's
   order. malloc'd, for the caller to free. */
typedef struct { cufet_task** at; int len; } cufet_task_list;
static void cufet_tasks_list_add(cufet_task_list* l, cufet_task* kids, int arena) {
    int n = 0;
    for (cufet_task* t = kids; t && t->arena >= arena; t = t->older) n++;
    if (!n) return;
    l->at = (cufet_task**)realloc(l->at, (size_t)(l->len + n) * sizeof(cufet_task*));
    l->len += n;
    int i = l->len;
    for (cufet_task* t = kids; t && t->arena >= arena; t = t->older) l->at[--i] = t;
}
/* Every task fault a rabbit collected, in the order above, once all its tasks are joined; NULL for none.
   ★★ Spawn order, never completion order. Compiled tasks fail in whatever order the scheduler
   gives and interpreted ones in cooperative order, so reporting them as they arrive would make
   the same program print different text on each backend — a nondeterministic MESSAGE, which is
   worse than the nondeterministic truncation it replaced because it looks deliberate.
   ★★ READING A RESULT TAKES OWNERSHIP OF THE FAILURE. A task whose box an awaiter read is
   that awaiter's business — the type system makes them deal with it — so reporting it here
   too would announce every handled failure twice. A fire-and-forget task has no box and so
   is never claimed.
   ★ One fault reads exactly as it did before: the common case gains no ceremony. */
static const char* cufet_tasks_faults(int arena) {
    int count = 0; size_t need = 32; const char* only = NULL;
    cufet_task_list l = { NULL, 0 };
    cufet_tasks_list_add(&l, cufet_kids, arena);
    for (int i = 0; i < l.len; i++) cufet_tasks_list_add(&l, l.at[i]->kids, 0);
    for (int i = 0; i < l.len; i++) {
        cufet_task* t = l.at[i];
        if (t->fault && !(t->box && t->box->read)) { count++; need += strlen(t->fault) + 4; only = t->fault; }
    }
    if (count <= 1) { free(l.at); return only; }
    char* b = (char*)cufet_arena_alloc(need);
    size_t at = (size_t)snprintf(b, need, "%d tasks failed.", count);
    for (int i = 0; i < l.len; i++) {
        cufet_task* t = l.at[i];
        if (t->fault && !(t->box && t->box->read)) at += (size_t)snprintf(b + at, need - at, "\n  %s", t->fault);
    }
    free(l.at);
    return b;
}
/* A rabbit's Done.: every task joined, then what went unhandled raised. The rabbit is the supervisor,
   and this is the point where it has the whole picture and nothing is still running. */
static void cufet_tasks_done(int arena) {
    cufet_tasks_join(arena);
    const char* faults = cufet_tasks_faults(arena);
    if (faults) cufet_raise(faults);
}
/* And after that, once its own names are unmade: its boxes and channels. */
static void cufet_tasks_over(int arena) {
    cufet_tasks_free(arena);
    cufet_chans_leave(arena - 1, 0);
}
/* A jump out of this thread's rabbits above arena `level`: `Return`, `Stop`, `Skip` or a failure. Each
   ends as it would have at its Done., the innermost first. `keep`: see cufet_chans_leave. */
static void cufet_tasks_leave(int level, int keep) {
    while (cufet_kids && cufet_kids->arena > level) {
        int arena = cufet_kids->arena;
        cufet_tasks_join(arena);
        const char* faults = cufet_tasks_faults(arena);
        if (faults) {
            /* Raised where the rabbit ends, so past any `Try` still open inside it. */
            while (cufet_exc_top >= 0 && cufet_exc_arena[cufet_exc_top] >= arena) cufet_exc_top--;
            cufet_raise(faults);
        }
        cufet_tasks_free(arena);
    }
    cufet_chans_leave(level, keep);
}
static void cufet_tasks_drop(int level) {
    cufet_tasks_join(level + 1);
    cufet_tasks_free(level + 1);
    cufet_chans_leave(level, 0);
}
/* Task pipes (CONC.D): each stage runs as its own thread connected by channels. `output <v>` and
   `for each … from the input` inside a stage read these THREAD-LOCAL implicit channels — mirroring
   the interpreter's per-stage _pipeOutputChan / _pipeInputChan, but thread-local so concurrent
   stages don't clash. A stage closes its output channel when its function returns → downstream sees
   the stream complete (recv returns void on empty-and-closed). All values cross the SAME heap-bridged
   channel boundary as A+B, so inter-stage streaming is race-free by the same construction. */
static _Thread_local cufet_chan* cufet_pipe_in;
static _Thread_local cufet_chan* cufet_pipe_out;
/* A stage is a closure value: fn takes the captured env (NULL for a plain named-function stage, whose
   fn is an env-ignoring thunk). The env is allocated in the pipe's creating scope, which blocks on the
   join, so sharing it read-only with the stage thread is race-free (value captures are immutable). */
typedef struct { cufet_chan* in; cufet_chan* out; void (*fn)(void* env); void* env; } cufet_pipe_arg;
static void* cufet_pipe_stage(void* argp) {
    cufet_pipe_arg* a = (cufet_pipe_arg*)argp;
    cufet_pipe_in = a->in; cufet_pipe_out = a->out;
    cufet_arena_push();
    /* Interrupt landing pad (CONC.E): if a blocked recv inside the stage is interrupted, it unwinds
       to here and the stage tears down normally (arena pop + close output + reaped by the pipe join). */
    if (CUFET_SETJMP(cufet_thread_top) == 0) { cufet_pad_set = 1; a->fn(a->env); }
    /* INT.1: run this thread's pending unmakers + close its open files before tearing down. Both
       registries are _Thread_local, so this touches only the stage's own. On the interrupt path
       these would otherwise be skipped entirely (destructors never fire, buffered writes lost). */
    cufet_run_unmakers_to(0);
    cufet_close_files_from(0);
    cufet_arena_pop();
    if (a->out) cufet_chan_close(a->out);      /* signal downstream: no more values */
    free(a);
    return NULL;
}
#else
static void cufet_tasks_drop(int level) { (void)level; }
#endif

""";
}
