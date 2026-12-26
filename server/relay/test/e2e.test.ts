// Starts `wrangler dev` locally (no account needed) and talks to it like the phones do.
import assert from 'node:assert/strict';
import { spawn, spawnSync } from 'node:child_process';
import type { ChildProcess } from 'node:child_process';
import { mkdtemp, rm } from 'node:fs/promises';
import { createServer } from 'node:net';
import type { AddressInfo } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, before, test } from 'node:test';
import { setTimeout as sleep } from 'node:timers/promises';

const root = join(import.meta.dirname, '..');
const wrangler = join(root, 'node_modules', 'wrangler', 'bin', 'wrangler.js');
const servers: ChildProcess[] = [];
const sockets: WebSocket[] = [];
const folders: string[] = [];
let base = '';

function freePort(): Promise<number> {
  return new Promise((resolve, reject) => {
    const server = createServer();
    server.on('error', reject);
    server.listen(0, '127.0.0.1', () => {
      const { port } = server.address() as AddressInfo;
      server.close(() => resolve(port));
    });
  });
}

async function start(vars: string[] = []): Promise<string> {
  const port = await freePort();
  const state = await mkdtemp(join(tmpdir(), 'relay-'));
  folders.push(state);
  const child = spawn(process.execPath, [
    wrangler, 'dev', '--ip', '127.0.0.1', '--port', String(port),
    '--inspector-port', String(await freePort()), '--persist-to', state, ...vars,
  ], {
    cwd: root,
    env: { ...process.env, CI: 'true', WRANGLER_SEND_METRICS: 'false' },
    stdio: ['ignore', 'pipe', 'pipe'],
    detached: process.platform !== 'win32',
  });
  servers.push(child);

  let output = '';
  child.stdout!.on('data', (d) => { output += d; });
  child.stderr!.on('data', (d) => { output += d; });

  const url = `127.0.0.1:${port}`;
  for (let i = 0; i < 240 && child.exitCode === null; i++) {
    try {
      await (await fetch(`http://${url}/v1/health`, { signal: AbortSignal.timeout(2000) })).text();
      return url;
    } catch {
      await sleep(250);
    }
  }
  throw new Error(`wrangler dev did not start:\n${output}`);
}

/** wrangler starts workerd as a child process, so the whole tree has to go. */
function stop(child: ChildProcess): void {
  if (child.exitCode !== null) return;
  if (process.platform === 'win32') {
    spawnSync('taskkill', ['/pid', String(child.pid), '/T', '/F'], { stdio: 'ignore' });
  } else {
    process.kill(-child.pid!, 'SIGKILL');
  }
}

interface Client {
  ws: WebSocket;
  raw: string[];
  next(): Promise<any>;
  closed: Promise<void>;
  send(message: object): void;
}

async function open(code: string): Promise<Client> {
  const ws = new WebSocket(`ws://${base}/v1/groups/${code}/ws`);
  sockets.push(ws);
  const raw: string[] = [];
  const queue: any[] = [];
  let waiting: ((m: any) => void) | undefined;
  ws.addEventListener('message', (event) => {
    raw.push(String(event.data));
    const message = JSON.parse(String(event.data));
    if (waiting) { waiting(message); waiting = undefined; }
    else queue.push(message);
  });
  const closed = new Promise<void>((resolve) => ws.addEventListener('close', () => resolve()));
  await new Promise((resolve, reject) => {
    ws.addEventListener('open', resolve);
    ws.addEventListener('error', () => reject(new Error('socket error')));
  });
  return {
    ws,
    raw,
    closed,
    next: () => queue.length
      ? Promise.resolve(queue.shift())
      : Promise.race([
        new Promise((resolve) => { waiting = resolve; }),
        sleep(15_000, undefined, { ref: false }).then(() => { throw new Error('no message'); }),
      ]),
    send: (message) => ws.send(JSON.stringify({ v: 1, ...message })),
  };
}

const guid = (n: number) => `00000000-0000-4000-8000-${String(n).padStart(12, '0')}`;
const key = (n: number) => `11111111-1111-4111-8111-${String(n).padStart(12, '0')}`;

async function join_(code: string, n: number, k = key(n)): Promise<{ client: Client; reply: any }> {
  const client = await open(code);
  client.send({ t: 'hello', id: guid(n), k, n: `rider${n}`, c: n % 8 });
  return { client, reply: await client.next() };
}

async function createGroup(): Promise<{ code: string; exp: number }> {
  const response = await fetch(`http://${base}/v1/groups`, { method: 'POST' });
  assert.equal(response.status, 201);
  return await response.json() as { code: string; exp: number };
}

before(async () => { base = await start(); }, { timeout: 90_000 });

after(async () => {
  for (const ws of sockets) ws.close();
  for (const child of servers) stop(child);
  for (const folder of folders) {
    await rm(folder, { recursive: true, force: true, maxRetries: 20, retryDelay: 250 }).catch(() => {});
  }
});

test('health and unknown route', { timeout: 30_000 }, async () => {
  const health = await fetch(`http://${base}/v1/health`);
  assert.deepEqual(await health.json(), { v: 1, enabled: true });
  const other = await fetch(`http://${base}/v1/nothing`);
  assert.equal(other.status, 404);
  assert.deepEqual(await other.json(), { err: 'notfound' });
});

test('two members: location, stop, off, bye; "k" never leaks', { timeout: 60_000 }, async () => {
  const { code, exp } = await createGroup();
  assert.match(code, /^[23456789ABCDEFGHJKMNPQRSTUVWXYZ]{8}$/);
  assert.ok(Math.abs(exp - Date.now() / 1000 - 12 * 3600) < 60);

  const a = await join_(code, 1);
  assert.deepEqual(a.reply, { t: 'welcome', exp, m: [] });
  const b = await join_(code, 2);
  assert.deepEqual(b.reply.m, [{ id: guid(1), n: 'rider1', c: 1 }]);
  assert.deepEqual(await a.client.next(), { t: 'join', id: guid(2), n: 'rider2', c: 2 });

  a.client.send({ t: 'loc', la: 39.42, lo: 29.98, s: 12.5, h: 90 });
  assert.deepEqual(await b.client.next(), { t: 'loc', id: guid(1), la: 39.42, lo: 29.98, s: 12.5, h: 90 });

  // The next thing "a" receives is b's stop, so its own location was not echoed.
  b.client.send({ t: 'stop' });
  assert.deepEqual(await a.client.next(), { t: 'stop', id: guid(2) });

  const thief = await join_(code, 1, key(99));
  assert.deepEqual(thief.reply, { t: 'err', e: 'idtaken' });

  // Same id and key: the new connection takes over and keeps the last location.
  const again = await join_(code, 1);
  await a.client.closed;
  assert.equal(again.reply.t, 'welcome');
  assert.equal((await b.client.next()).t, 'join');

  again.client.ws.close();
  assert.deepEqual(await b.client.next(), { t: 'off', id: guid(1) });

  const c = await join_(code, 3);
  assert.equal((await b.client.next()).t, 'join');
  c.client.send({ t: 'bye' });
  assert.deepEqual(await b.client.next(), { t: 'left', id: guid(3) });
  await c.client.closed;

  const everything = [a, b, thief, again, c].flatMap((x) => x.client.raw).join('');
  assert.ok(!everything.includes('11111111-1111'));
  assert.ok(!everything.includes('"k"'));
});

test('the 9th member gets "full"', { timeout: 60_000 }, async () => {
  const { code } = await createGroup();
  for (let n = 1; n <= 8; n++) assert.equal((await join_(code, n)).reply.t, 'welcome');
  const ninth = await join_(code, 9);
  assert.deepEqual(ninth.reply, { t: 'err', e: 'full' });
  await ninth.client.closed;
});

test('at most 16 connections per group', { timeout: 60_000 }, async () => {
  const { code } = await createGroup();
  for (let i = 0; i < 16; i++) await open(code);
  const extra = await open(code);
  assert.deepEqual(await extra.next(), { t: 'err', e: 'full' });
});

test('wrong or malformed code gets "notfound"', { timeout: 30_000 }, async () => {
  for (const code of ['22222222', 'nope']) {
    const client = await open(code);
    assert.deepEqual(await client.next(), { t: 'err', e: 'notfound' });
    await client.closed;
  }
});

test('a silent connection is closed after 10 seconds', { timeout: 30_000 }, async () => {
  const { code } = await createGroup();
  const silent = await open(code);
  const started = Date.now();
  // Waits for the close frame, not the "close" event: locally, wrangler dev drops the TCP
  // connection of a socket that never sent anything only some seconds later.
  while (silent.ws.readyState === WebSocket.OPEN && Date.now() - started < 18_000) await sleep(100);
  assert.notEqual(silent.ws.readyState, WebSocket.OPEN);
  assert.ok(Date.now() - started >= 9_000);
});

test('switched off: every route says "disabled"', { timeout: 90_000 }, async () => {
  const url = await start(['--var', 'ENABLED:false']);
  for (const [method, path] of [
    ['GET', '/v1/health'], ['POST', '/v1/groups'], ['GET', '/v1/groups/22222222/ws'], ['GET', '/x'],
  ]) {
    const response = await fetch(`http://${url}${path}`, { method });
    assert.equal(response.status, 503, path);
    assert.deepEqual(await response.json(), { err: 'disabled' });
  }
});
