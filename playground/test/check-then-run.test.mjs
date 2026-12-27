// The pages check a program and then run it, and the runtime hands Run the program Check has just
// passed, so it is not checked twice (Runtime.cs, `_checked`). Each test here is a way that could
// go wrong without anything failing: the wrong program run, or an old one.
//
// Requires a built playground, as examples.test.mjs does.

import { test, before } from 'node:test';
import assert from 'node:assert/strict';

let runtime;

before(async () => {
    const { dotnet } = await import('../site/_framework/dotnet.js');
    const { getAssemblyExports, getConfig } = await dotnet.create();
    runtime = (await getAssemblyExports(getConfig().mainAssemblyName)).Cufet.Playground.Runtime;
});

const MODULE = answer => `Define object kept with module:\n    Bind number to answer:\n        Return ${answer}.\n    Done.\nDone.`;
const PULLS = "Pull a kept.\n    State cast kept's answer.\nDone.";

test('a checked program runs as it would have unchecked, and as often as it is asked to', () => {
    const source = 'Define hops as 1.\nThe hops becomes hops + 1.\nState hops.';
    const alone = runtime.Run(source);
    assert.equal(alone, '2\n');
    assert.equal(runtime.Check(source), '');
    for (const time of ['first', 'second']) assert.equal(runtime.Run(source), alone, `the ${time} run after a check`);
});

test('a different program is not mistaken for the checked one', () => {
    runtime.Check('State "one".');
    assert.equal(runtime.Run('State "two".'), 'two\n');
    // A refused check leaves nothing behind either.
    runtime.Check('State "one".');
    assert.match(runtime.Check('State nothing-here.'), /isn't defined/);
    assert.match(runtime.Run('State nothing-here.'), /isn't defined/);
});

test('a file placed after the check is the one the run reads', () => {
    assert.equal(runtime.PlaceFile('kept.cufe', MODULE(1)), '');
    assert.equal(runtime.Check(PULLS), '');
    assert.equal(runtime.PlaceFile('kept.cufe', MODULE(2)), '');
    assert.equal(runtime.Run(PULLS), '2\n');
});

test('a file the program itself changed is read again by the next run', () => {
    const source = `${PULLS}\nTry to:\n    Write "${MODULE(4).replace(/\n/g, '\\n')}" to the file "kept.cufe".\nDone.\nIn case of failure:\n    State "not written".\nDone.`;
    runtime.PlaceFile('kept.cufe', MODULE(3));
    assert.equal(runtime.Check(source), '');
    assert.equal(runtime.Run(source), '3\n');
    assert.equal(runtime.Run(source), '4\n');
});
