import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  cleanNickname, decideJoin, fitsMessageLimit, generateCode, isValidCode, mayForward,
  parseClientMessage, planAlarm, rateLimit,
} from '../src/rules.ts';

const guid = (n: number) => `00000000-0000-0000-0000-${String(n).padStart(12, '0')}`;
const identity = (n: number, k = 1) => ({ id: guid(n), k: guid(k), n: 'a', c: 0 });
const parse = (m: object) => parseClientMessage(JSON.stringify(m));

test('codes use the alphabet and skip biased bytes', () => {
  let calls = 0;
  const code = generateCode((bytes) => bytes.fill(calls++ === 0 ? 255 : 0));
  assert.equal(code, '22222222');
  assert.ok(isValidCode(code));
  for (const bad of ['2222222', '222222222', '2222222O', '2222222l', '2222-222']) {
    assert.equal(isValidCode(bad), false, bad);
  }
});

test('nicknames are cleaned like on the phone', () => {
  assert.equal(cleanNickname('  Ali' + String.fromCharCode(0x202e, 10) + ' '), 'Ali');
  assert.equal(cleanNickname(' ' + String.fromCharCode(0x200f) + ' '), null);
  assert.equal(cleanNickname('x'.repeat(21)), null);
  assert.equal(cleanNickname('a\ud800'), null);
  assert.equal(cleanNickname(5), null);
});

test('hello is validated', () => {
  const hello = { v: 1, t: 'hello', ...identity(7), c: 7 };
  assert.equal(parse(hello).t, 'hello');
  for (const change of [{ id: 'x' }, { id: guid(0) }, { k: undefined }, { n: '' }, { c: 8 }, { c: 1.5 }]) {
    assert.deepEqual(parse({ ...hello, ...change }), { t: 'invalid', e: 'bad' });
  }
});

test('locations are rounded and range checked', () => {
  assert.deepEqual(parse({ v: 1, t: 'loc', la: 39.1234567, lo: 29.9 }),
    { t: 'loc', la: 39.12346, lo: 29.9, s: undefined, h: undefined });
  const loc = { v: 1, t: 'loc', la: 1, lo: 1 };
  for (const change of [{ la: 91 }, { lo: -181 }, { la: '1' }, { s: -1 }, { h: 361 }]) {
    assert.equal(parse({ ...loc, ...change }).t, 'invalid');
  }
});

test('version, unknown type and broken JSON', () => {
  assert.deepEqual(parse({ v: 2, t: 'stop' }), { t: 'invalid', e: 'version' });
  assert.deepEqual(parse({ t: 'stop' }), { t: 'invalid', e: 'bad' });
  assert.deepEqual(parse({ v: 1, t: 'chat' }), { t: 'unknown' });
  assert.deepEqual(parseClientMessage('{'), { t: 'invalid', e: 'bad' });
  assert.deepEqual(parseClientMessage('null'), { t: 'invalid', e: 'bad' });
});

test('message size is counted in bytes', () => {
  assert.ok(fitsMessageLimit('a'.repeat(512)));
  assert.equal(fitsMessageLimit('a'.repeat(513)), false);
  assert.equal(fitsMessageLimit('ş'.repeat(257)), false);
});

test('21st message within 10 seconds is refused', () => {
  let hits: number[] = [];
  for (let i = 0; i < 20; i++) {
    const result = rateLimit(hits, i);
    assert.ok(result.ok);
    hits = result.hits;
  }
  assert.equal(rateLimit(hits, 9_999).ok, false);
  assert.ok(rateLimit(hits, 10_000).ok);
});

test('locations are forwarded at most every 2 seconds', () => {
  assert.ok(mayForward(undefined, 0));
  assert.equal(mayForward(1_000, 2_999), false);
  assert.ok(mayForward(1_000, 3_000));
});

test('member limit, same id replacement and idtaken', () => {
  const members = Array.from({ length: 8 }, (_, i) => identity(i + 1));
  assert.deepEqual(decideJoin(members, identity(9)), { ok: false, e: 'full' });
  assert.deepEqual(decideJoin(members, identity(3)), { ok: true, replaces: 2 });
  assert.deepEqual(decideJoin(members, identity(3, 2)), { ok: false, e: 'idtaken' });
  assert.deepEqual(decideJoin(members.slice(1), identity(9)), { ok: true, replaces: null });
});

test('alarm plan', () => {
  assert.deepEqual(planAlarm(20_000, 100_000, [10_000, 15_000]),
    { expired: false, late: [0], next: 25_000 });
  assert.deepEqual(planAlarm(20_000, 100_000, []), { expired: false, late: [], next: 100_000 });
  assert.equal(planAlarm(100_000, 100_000, []).expired, true);
});
