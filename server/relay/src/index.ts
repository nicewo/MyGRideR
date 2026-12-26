// HTTP routes of docs/GroupRide.md. Nothing is logged: codes, nicknames and positions stay out.
import { errorResponse } from './room.ts';
import type { Env } from './room.ts';
import { generateCode, isValidCode } from './rules.ts';
import type { ErrorCode } from './rules.ts';

export { GroupRoom } from './room.ts';

const CREATE_ATTEMPTS = 5;
const SOCKET_PATH = /^\/v1\/groups\/([^/]+)\/ws$/;

const room = (env: Env, code: string) => env.ROOMS.get(env.ROOMS.idFromName(code));

/** A phone cannot read the body of a failed upgrade, so the reason goes over the socket. */
function refuse(e: ErrorCode): Response {
  const [client, server] = Object.values(new WebSocketPair());
  server.accept();
  server.send(JSON.stringify({ t: 'err', e }));
  server.close(1008);
  return new Response(null, { status: 101, webSocket: client } as ResponseInit);
}

async function createGroup(env: Env): Promise<Response> {
  for (let attempt = 0; attempt < CREATE_ATTEMPTS; attempt++) {
    const code = generateCode((bytes) => crypto.getRandomValues(bytes));
    const response = await room(env, code).fetch('https://room/create', { method: 'POST' });
    if (response.status === 409) continue;

    const { exp } = await response.json() as { exp: number };
    return Response.json({ code, exp }, { status: 201 });
  }
  return errorResponse('full', 503);
}

async function connect(request: Request, env: Env, code: string): Promise<Response> {
  if (request.headers.get('Upgrade')?.toLowerCase() !== 'websocket') {
    return errorResponse('bad', 426);
  }
  if (!isValidCode(code)) return refuse('notfound');

  // The Node and Workers declarations of Request differ only in types.
  const response = await room(env, code).fetch(request as never) as unknown as Response;
  if (response.status === 101) return response;

  const { err } = await response.json() as { err: ErrorCode };
  return refuse(err);
}

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    if (env.ENABLED !== 'true') return errorResponse('disabled', 503);

    const { pathname } = new URL(request.url);
    if (pathname === '/v1/health') {
      return request.method === 'GET'
        ? Response.json({ v: 1, enabled: true })
        : errorResponse('bad', 405);
    }
    if (pathname === '/v1/groups') {
      return request.method === 'POST' ? createGroup(env) : errorResponse('bad', 405);
    }
    const socket = SOCKET_PATH.exec(pathname);
    if (socket) {
      return request.method === 'GET'
        ? connect(request, env, socket[1])
        : errorResponse('bad', 405);
    }
    return errorResponse('notfound', 404);
  },
};
