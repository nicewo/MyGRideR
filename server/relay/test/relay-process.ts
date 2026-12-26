// Starts and stops a local `wrangler dev` relay for the end-to-end runs (no account needed).
import { spawn, spawnSync } from 'node:child_process';
import type { ChildProcess } from 'node:child_process';
import { createServer } from 'node:net';
import type { AddressInfo } from 'node:net';
import { join } from 'node:path';
import { setTimeout as sleep } from 'node:timers/promises';

const root = join(import.meta.dirname, '..');
const wrangler = join(root, 'node_modules', 'wrangler', 'bin', 'wrangler.js');

export function freePort(): Promise<number> {
  return new Promise((resolve, reject) => {
    const server = createServer();
    server.on('error', reject);
    server.listen(0, '127.0.0.1', () => {
      const { port } = server.address() as AddressInfo;
      server.close(() => resolve(port));
    });
  });
}

/** `state` keeps the groups, so that a second start with the same folder is a relay restart. */
export async function startRelay(
  port: number, state: string, vars: string[] = [],
): Promise<ChildProcess> {
  const child = spawn(process.execPath, [
    wrangler, 'dev', '--ip', '127.0.0.1', '--port', String(port),
    '--inspector-port', String(await freePort()), '--persist-to', state, ...vars,
  ], {
    cwd: root,
    env: { ...process.env, CI: 'true', WRANGLER_SEND_METRICS: 'false' },
    stdio: ['ignore', 'pipe', 'pipe'],
    detached: process.platform !== 'win32',
  });

  let output = '';
  child.stdout!.on('data', (d) => { output += d; });
  child.stderr!.on('data', (d) => { output += d; });

  for (let i = 0; i < 240 && child.exitCode === null; i++) {
    try {
      await (await fetch(`http://127.0.0.1:${port}/v1/health`, { signal: AbortSignal.timeout(2000) })).text();
      return child;
    } catch {
      await sleep(250);
    }
  }
  stopRelay(child);
  throw new Error(`wrangler dev did not start:\n${output}`);
}

/** wrangler starts workerd as a child process, so the whole tree has to go. */
export function stopRelay(child: ChildProcess): void {
  if (child.exitCode !== null) return;
  if (process.platform === 'win32') {
    spawnSync('taskkill', ['/pid', String(child.pid), '/T', '/F'], { stdio: 'ignore' });
  } else {
    process.kill(-child.pid!, 'SIGKILL');
  }
}
