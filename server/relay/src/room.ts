// One group. State lives on the sockets (serializeAttachment): the object hibernates between
// messages and loses its memory. No timers, no logging; storage holds only the group's times.
import {
  HELLO_TIMEOUT_MS, LIFETIME_MS, MAX_SOCKETS, decideJoin, fitsMessageLimit, mayForward,
  parseClientMessage, planAlarm, rateLimit,
} from './rules.ts';
import type { ErrorCode, Identity, Position } from './rules.ts';

export interface Env {
  ENABLED: string;
  ROOMS: DurableObjectNamespace;
}

interface Room {
  created: number;
  exp: number;
}

interface Pending {
  state: 'pending';
  at: number;
  exp: number;
  hits: number[];
}

interface Member extends Identity {
  state: 'member';
  exp: number;
  hits: number[];
  loc?: Position;
  locAt?: number;
  fwdAt?: number;
}

/** `dead`: the relay is closing it; the runtime may still list it for a moment. */
type Attachment = Pending | Member | { state: 'dead' };

const read = (ws: WebSocket): Attachment => ws.deserializeAttachment() as Attachment;

function send(ws: WebSocket, message: object): void {
  try {
    ws.send(JSON.stringify(message));
  } catch {
    // Already closing; its close event does the rest.
  }
}

function close(ws: WebSocket, code: number): void {
  ws.serializeAttachment({ state: 'dead' } satisfies Attachment);
  try {
    ws.close(code);
  } catch {
    // Already closed.
  }
}

export function errorResponse(e: ErrorCode, status: number): Response {
  return Response.json({ err: e }, { status });
}

export class GroupRoom {
  private readonly ctx: DurableObjectState;
  private readonly env: Env;

  constructor(ctx: DurableObjectState, env: Env) {
    this.ctx = ctx;
    this.env = env;
  }

  async fetch(request: Request): Promise<Response> {
    return new URL(request.url).pathname === '/create' ? this.create() : this.connect();
  }

  async create(): Promise<Response> {
    if (await this.ctx.storage.get<Room>('room')) return errorResponse('idtaken', 409);

    const created = Date.now();
    // Whole seconds, so that the reported "exp" is exactly when the group ends.
    const exp = Math.floor((created + LIFETIME_MS) / 1000) * 1000;
    await this.ctx.storage.put<Room>('room', { created, exp });
    await this.ctx.storage.setAlarm(exp);
    return Response.json({ exp: exp / 1000 }, { status: 201 });
  }

  private async connect(): Promise<Response> {
    const room = await this.ctx.storage.get<Room>('room');
    if (!room) return errorResponse('notfound', 404);

    const now = Date.now();
    if (now >= room.exp) {
      await this.end();
      return errorResponse('expired', 410);
    }
    if (this.open().length >= MAX_SOCKETS) return errorResponse('full', 429);

    const [client, server] = Object.values(new WebSocketPair());
    this.ctx.acceptWebSocket(server);
    await this.admit(server, room.exp);
    return new Response(null, { status: 101, webSocket: client } as ResponseInit);
  }

  /** Marks a new socket as unanswered and makes sure the alarm fires in time for it. */
  async admit(ws: WebSocket, exp: number): Promise<void> {
    const now = Date.now();
    ws.serializeAttachment({ state: 'pending', at: now, exp, hits: [] } satisfies Attachment);

    const deadline = Math.min(now + HELLO_TIMEOUT_MS, exp);
    const alarm = await this.ctx.storage.getAlarm();
    if (alarm === null || alarm > deadline) await this.ctx.storage.setAlarm(deadline);
  }

  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer): Promise<void> {
    const attachment = read(ws);
    if (attachment.state === 'dead') return;
    if (this.env.ENABLED !== 'true') return this.fail(ws, 'disabled');

    const now = Date.now();
    if (now >= attachment.exp) return this.end();

    const rate = rateLimit(attachment.hits, now);
    if (!rate.ok) return this.drop(ws, 1008);
    attachment.hits = rate.hits;
    ws.serializeAttachment(attachment);

    if (typeof data !== 'string' || !fitsMessageLimit(data)) return this.fail(ws, 'bad');

    const message = parseClientMessage(data);
    if (message.t === 'unknown') return;
    if (message.t === 'invalid') {
      // A member's broken message is only dropped; the first message has to be right.
      if (message.e === 'version' || attachment.state === 'pending') this.fail(ws, message.e);
      return;
    }

    if (attachment.state === 'pending') {
      if (message.t !== 'hello') return this.fail(ws, 'bad');
      const { t: _, ...identity } = message;
      return this.join(ws, attachment, identity);
    }

    switch (message.t) {
      case 'loc': {
        const { t: _, ...position } = message;
        const forward = mayForward(attachment.fwdAt, now);
        ws.serializeAttachment({
          ...attachment,
          loc: position,
          locAt: now,
          fwdAt: forward ? now : attachment.fwdAt,
        } satisfies Attachment);
        if (forward) this.broadcast(ws, { t: 'loc', id: attachment.id, ...position });
        return;
      }
      case 'stop': {
        const { loc: _, locAt: __, ...rest } = attachment;
        ws.serializeAttachment(rest satisfies Attachment);
        this.broadcast(ws, { t: 'stop', id: attachment.id });
        return;
      }
      case 'bye':
        close(ws, 1000);
        this.broadcast(ws, { t: 'left', id: attachment.id });
        return;
    }
  }

  async webSocketClose(ws: WebSocket): Promise<void> {
    this.drop(ws, 1000);
  }

  async webSocketError(ws: WebSocket): Promise<void> {
    this.drop(ws, 1011);
  }

  async alarm(): Promise<void> {
    const room = await this.ctx.storage.get<Room>('room');
    if (!room) return;

    const pending = this.open().flatMap((ws) => {
      const attachment = read(ws);
      return attachment.state === 'pending' ? [{ ws, at: attachment.at }] : [];
    });
    const plan = planAlarm(Date.now(), room.exp, pending.map((p) => p.at));
    if (plan.expired) return this.end();

    for (const index of plan.late) close(pending[index].ws, 1008);
    await this.ctx.storage.setAlarm(plan.next);
  }

  private join(ws: WebSocket, pending: Pending, identity: Identity): void {
    const members = this.members(ws);
    const decision = decideJoin(members.map((m) => m.member), identity);
    if (!decision.ok) return this.fail(ws, decision.e);

    let previous: Member | undefined;
    if (decision.replaces !== null) {
      const old = members.splice(decision.replaces, 1)[0];
      previous = old.member;
      close(old.ws, 1000);
    }

    ws.serializeAttachment({
      state: 'member',
      ...identity,
      exp: pending.exp,
      hits: pending.hits,
      loc: previous?.loc,
      locAt: previous?.locAt,
      fwdAt: previous?.fwdAt,
    } satisfies Attachment);

    const now = Date.now();
    send(ws, {
      t: 'welcome',
      exp: pending.exp / 1000,
      // Listed field by field: "k" must never reach another member.
      m: members.map(({ member }) => ({
        id: member.id,
        n: member.n,
        c: member.c,
        loc: member.loc && member.locAt !== undefined
          ? { ...member.loc, a: Math.max(0, Math.round((now - member.locAt) / 1000)) }
          : undefined,
      })),
    });
    this.broadcast(ws, { t: 'join', id: identity.id, n: identity.n, c: identity.c });
  }

  private open(): WebSocket[] {
    return this.ctx.getWebSockets().filter((ws) => read(ws).state !== 'dead');
  }

  private members(except: WebSocket): { ws: WebSocket; member: Member }[] {
    return this.ctx.getWebSockets().flatMap((ws) => {
      const attachment = read(ws);
      return ws !== except && attachment.state === 'member' ? [{ ws, member: attachment }] : [];
    });
  }

  private broadcast(sender: WebSocket, message: object): void {
    for (const { ws } of this.members(sender)) send(ws, message);
  }

  /** Closes a connection; the others learn that a member is offline. */
  private drop(ws: WebSocket, code: number): void {
    const attachment = read(ws);
    close(ws, code);
    if (attachment.state === 'member') this.broadcast(ws, { t: 'off', id: attachment.id });
  }

  private fail(ws: WebSocket, e: ErrorCode): void {
    send(ws, { t: 'err', e });
    this.drop(ws, 1008);
  }

  private async end(): Promise<void> {
    for (const ws of this.open()) {
      send(ws, { t: 'end' });
      close(ws, 1000);
    }
    await this.ctx.storage.deleteAlarm();
    await this.ctx.storage.deleteAll();
  }
}
