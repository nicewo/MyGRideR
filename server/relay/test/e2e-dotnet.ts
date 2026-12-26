// Runs the phone code (GroupRelayE2ETests) against local relays: `npm run e2e:dotnet`.
import { spawn } from 'node:child_process';
import type { ChildProcess } from 'node:child_process';
import { mkdtemp, rm } from 'node:fs/promises';
import { createServer } from 'node:http';
import type { AddressInfo } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { freePort, startRelay, stopRelay } from './relay-process.ts';

const repository = join(import.meta.dirname, '..', '..', '..');
const folders: string[] = [];

async function folder(): Promise<string> {
  const path = await mkdtemp(join(tmpdir(), 'relay-'));
  folders.push(path);
  return path;
}

let relay: ChildProcess | undefined;
let disabled: ChildProcess | undefined;

const port = await freePort();
const state = await folder();

// The tests cannot restart the relay themselves, so they ask for it here.
const control = createServer((request, response) => {
  if (request.method !== 'POST' || request.url !== '/restart') {
    response.writeHead(404).end();
    return;
  }
  void (async () => {
    stopRelay(relay!);
    relay = await startRelay(port, state);
    response.writeHead(200).end();
  })().catch((error) => {
    console.error(error);
    response.writeHead(500).end();
  });
});

try {
  relay = await startRelay(port, state);
  const disabledPort = await freePort();
  disabled = await startRelay(disabledPort, await folder(), ['--var', 'ENABLED:false']);
  await new Promise<void>((resolve) => control.listen(0, '127.0.0.1', resolve));

  const test = spawn('dotnet', [
    'test', 'tests/MYG.RideR.UnitTests', '--nologo', '-v', 'q', '--filter', 'Category=RelayE2E',
  ], {
    cwd: repository,
    stdio: 'inherit',
    env: {
      ...process.env,
      RIDER_RELAY_URL: `http://127.0.0.1:${port}`,
      RIDER_RELAY_DISABLED_URL: `http://127.0.0.1:${disabledPort}`,
      RIDER_RELAY_CONTROL_URL: `http://127.0.0.1:${(control.address() as AddressInfo).port}`,
    },
  });
  process.exitCode = await new Promise<number>((resolve, reject) => {
    test.on('error', reject);
    test.on('exit', (code) => resolve(code ?? 1));
  });
} finally {
  control.close();
  control.closeAllConnections();
  for (const child of [relay, disabled]) if (child) stopRelay(child);
  for (const path of folders) {
    await rm(path, { recursive: true, force: true, maxRetries: 20, retryDelay: 250 }).catch(() => {});
  }
}
