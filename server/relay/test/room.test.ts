// GroupRoom against a fake Durable Object context, to reach what takes 12 hours in real life.
import assert from 'node:assert/strict';
import { test } from 'node:test';
import type { TestContext } from 'node:test';
import { GroupRoom } from '../src/room.ts';
import type { Env } from '../src/room.ts';
import { LIFETIME_MS } from '../src/rules.ts';

class FakeSocket {
  sent: any[] = [];
  closed = false;
  private attachment: unknown;

  send(text: string) { this.sent.push(JSON.parse(text)); }
  close() { this.closed = true; }
  serializeAttachment(value: unknown) { this.attachment = structuredClone(value); }
  deserializeAttachment() { return structuredClone(this.attachment); }
}

function setup(t: TestContext) {
  t.mock.timers.enable({ apis: ['Date'], now: 1_000_000 });
  const data = new Map<string, unknown>();
  const sockets: FakeSocket[] = [];
  const state = { alarm: null as number | null, writes: 0 };
  const storage = {
    get: async (key: string) => data.get(key),
    put: async (key: string, value: unknown) => { state.writes++; data.set(key, value); },
    getAlarm: async () => state.alarm,
    setAlarm: async (at: number) => { state.writes++; state.alarm = at; },
    deleteAlarm: async () => { state.alarm = null; },
    deleteAll: async () => data.clear(),
  };
  const ctx = { storage, getWebSockets: () => sockets } as unknown as DurableObjectState;
  const env = { ENABLED: 'true' } as Env;
  const room = new GroupRoom(ctx, env);
  const exp = 1_000_000 + LIFETIME_MS;

  const connect = async () => {
    const socket = new FakeSocket();
    sockets.push(socket);
    await room.admit(socket as unknown as WebSocket, exp);
    return socket;
  };
  const say = (socket: FakeSocket, message: object) =>
    room.webSocketMessage(socket as unknown as WebSocket, JSON.stringify({ v: 1, ...message }));
  const hello = async (n: number) => {
    const socket = await connect();
    const id = `00000000-0000-0000-0000-${String(n).padStart(12, '0')}`;
    await say(socket, { t: 'hello', id, k: id, n: `r${n}`, c: 1 });
    return socket;
  };
  return { room, env, data, state, exp, connect, say, hello };
}

test('an unknown group writes nothing', async (t) => {
  const { room, state, data } = setup(t);
  const response = await room.fetch(new Request('https://room/v1/groups/22222222/ws'));
  assert.equal(response.status, 404);
  await room.alarm();
  assert.equal(state.writes, 0);
  assert.equal(data.size, 0);
});

test('a group is created once', async (t) => {
  const { room, state, exp } = setup(t);
  assert.equal((await room.create()).status, 201);
  assert.equal(state.alarm, exp);
  assert.equal((await room.create()).status, 409);
});

test('no hello within 10 seconds closes the connection', async (t) => {
  const { room, state, exp, connect, hello } = setup(t);
  await room.create();
  const silent = await connect();
  const member = await hello(1);
  assert.equal(state.alarm, 1_010_000);

  t.mock.timers.setTime(1_010_000);
  await room.alarm();
  assert.equal(silent.closed, true);
  assert.equal(member.closed, false);
  assert.equal(state.alarm, exp);
});

test('messages do not write to storage', async (t) => {
  const { room, state, hello, say } = setup(t);
  await room.create();
  const a = await hello(1);
  await hello(2);
  const writes = state.writes;
  await say(a, { t: 'loc', la: 1, lo: 2 });
  await say(a, { t: 'stop' });
  assert.equal(state.writes, writes);
});

test('welcome carries the age of the last location; frequent ones are not forwarded', async (t) => {
  const { room, hello, say } = setup(t);
  await room.create();
  const a = await hello(1);
  const b = await hello(2);
  await say(a, { t: 'loc', la: 1, lo: 2 });
  t.mock.timers.setTime(1_001_000);
  await say(a, { t: 'loc', la: 3, lo: 4 });
  assert.equal(b.sent.filter((m) => m.t === 'loc').length, 1);

  t.mock.timers.setTime(1_008_000);
  const c = await hello(3);
  assert.deepEqual(c.sent[0].m[0].loc, { la: 3, lo: 4, a: 7 });
});

test('too many messages close the connection', async (t) => {
  const { room, hello, say } = setup(t);
  await room.create();
  const a = await hello(1);
  const b = await hello(2);
  for (let i = 0; i < 20; i++) await say(a, { t: 'stop' });
  assert.equal(a.closed, true);
  assert.equal(b.sent.at(-1).t, 'off');
});

test('switching the relay off disconnects', async (t) => {
  const { room, env, hello, say } = setup(t);
  await room.create();
  const a = await hello(1);
  env.ENABLED = 'false';
  await say(a, { t: 'stop' });
  assert.deepEqual(a.sent.at(-1), { t: 'err', e: 'disabled' });
  assert.equal(a.closed, true);
});

test('expiry sends end, closes and deletes everything', async (t) => {
  const { room, data, state, exp, hello } = setup(t);
  await room.create();
  const a = await hello(1);
  t.mock.timers.setTime(exp);
  await room.alarm();
  assert.deepEqual(a.sent.at(-1), { t: 'end' });
  assert.equal(a.closed, true);
  assert.equal(data.size, 0);
  assert.equal(state.alarm, null);
});
