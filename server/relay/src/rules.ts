// Pure protocol and member rules of docs/GroupRide.md. No Cloudflare API here.

export const VERSION = 1;
export const CODE_ALPHABET = '23456789ABCDEFGHJKMNPQRSTUVWXYZ';
export const CODE_LENGTH = 8;
export const MAX_MEMBERS = 8;
export const MAX_SOCKETS = 16;
export const MAX_MESSAGE_BYTES = 512;
export const HELLO_TIMEOUT_MS = 10_000;
export const LIFETIME_MS = 12 * 60 * 60 * 1000;
export const MIN_FORWARD_MS = 2_000;
export const RATE_WINDOW_MS = 10_000;
export const RATE_MAX_MESSAGES = 20;

const CODE_PATTERN = new RegExp(`^[${CODE_ALPHABET}]{${CODE_LENGTH}}$`);
const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const EMPTY_GUID = '00000000-0000-0000-0000-000000000000';

// Control characters and text-direction / line-break characters, as in the phone app.
// Written as numbers so that no invisible character ever sits in the source.
const isUnwanted = (c: number): boolean =>
  c < 0x20 || (c >= 0x7f && c <= 0x9f)
  || c === 0x061c || c === 0x200e || c === 0x200f
  || (c >= 0x2028 && c <= 0x202e) || (c >= 0x2066 && c <= 0x2069);

export type ErrorCode =
  'full' | 'notfound' | 'expired' | 'disabled' | 'version' | 'bad' | 'idtaken';

export interface Position {
  la: number;
  lo: number;
  s?: number;
  h?: number;
}

export interface Identity {
  id: string;
  k: string;
  n: string;
  c: number;
}

export type ClientMessage =
  | ({ t: 'hello' } & Identity)
  | ({ t: 'loc' } & Position)
  | { t: 'stop' }
  | { t: 'bye' }
  | { t: 'unknown' }
  | { t: 'invalid'; e: 'bad' | 'version' };

export function isValidCode(code: string): boolean {
  return CODE_PATTERN.test(code);
}

/** `fill` must be cryptographically secure. Rejection sampling keeps the letters equally likely. */
export function generateCode(fill: (bytes: Uint8Array) => void): string {
  const limit = 256 - (256 % CODE_ALPHABET.length);
  const bytes = new Uint8Array(CODE_LENGTH * 2);
  let code = '';
  while (code.length < CODE_LENGTH) {
    fill(bytes);
    for (const b of bytes) {
      if (b < limit && code.length < CODE_LENGTH) code += CODE_ALPHABET[b % CODE_ALPHABET.length];
    }
  }
  return code;
}

export function cleanNickname(value: unknown): string | null {
  // An unpaired surrogate would make the phone reject the whole "welcome".
  if (typeof value !== 'string' || /\p{Cs}/u.test(value)) return null;
  const cleaned = Array.from(value)
    .filter((ch) => !isUnwanted(ch.charCodeAt(0)))
    .join('')
    .trim();
  return cleaned.length >= 1 && cleaned.length <= 20 ? cleaned : null;
}

function guid(value: unknown): string | null {
  if (typeof value !== 'string' || !GUID_PATTERN.test(value)) return null;
  const lower = value.toLowerCase();
  return lower === EMPTY_GUID ? null : lower;
}

function inRange(value: unknown, min: number, max: number): value is number {
  return typeof value === 'number' && Number.isFinite(value) && value >= min && value <= max;
}

const round5 = (value: number): number => Math.round(value * 1e5) / 1e5;

export function parseClientMessage(text: string): ClientMessage {
  const bad: ClientMessage = { t: 'invalid', e: 'bad' };
  let data: unknown;
  try {
    data = JSON.parse(text);
  } catch {
    return bad;
  }
  if (typeof data !== 'object' || data === null || Array.isArray(data)) return bad;

  const m = data as Record<string, unknown>;
  if (typeof m.v !== 'number' || typeof m.t !== 'string') return bad;
  if (m.v !== VERSION) return { t: 'invalid', e: 'version' };

  switch (m.t) {
    case 'hello': {
      const id = guid(m.id);
      const k = guid(m.k);
      const n = cleanNickname(m.n);
      const c = m.c;
      if (!id || !k || !n || !inRange(c, 0, 7) || !Number.isInteger(c)) return bad;
      return { t: 'hello', id, k, n, c };
    }
    case 'loc': {
      const { la, lo } = m;
      const s = m.s ?? undefined;
      const h = m.h ?? undefined;
      if (!inRange(la, -90, 90) || !inRange(lo, -180, 180)) return bad;
      if (s !== undefined && !inRange(s, 0, Number.MAX_VALUE)) return bad;
      if (h !== undefined && !inRange(h, 0, 360)) return bad;
      return { t: 'loc', la: round5(la), lo: round5(lo), s, h };
    }
    case 'stop':
    case 'bye':
      return { t: m.t };
    default:
      return { t: 'unknown' };
  }
}

export function fitsMessageLimit(text: string): boolean {
  return text.length <= MAX_MESSAGE_BYTES
    && new TextEncoder().encode(text).length <= MAX_MESSAGE_BYTES;
}

/** Sliding window: the 21st message within 10 seconds is refused. */
export function rateLimit(hits: number[], now: number): { ok: boolean; hits: number[] } {
  const recent = hits.filter((at) => now - at < RATE_WINDOW_MS);
  if (recent.length >= RATE_MAX_MESSAGES) return { ok: false, hits: recent };
  recent.push(now);
  return { ok: true, hits: recent };
}

export function mayForward(lastForwardAt: number | undefined, now: number): boolean {
  return lastForwardAt === undefined || now - lastForwardAt >= MIN_FORWARD_MS;
}

export type JoinDecision =
  | { ok: true; replaces: number | null }
  | { ok: false; e: 'full' | 'idtaken' };

/** `members` are the connected members; `replaces` is the index of the older connection. */
export function decideJoin(members: readonly Identity[], hello: Identity): JoinDecision {
  const same = members.findIndex((m) => m.id === hello.id);
  if (same >= 0) {
    return members[same].k === hello.k
      ? { ok: true, replaces: same }
      : { ok: false, e: 'idtaken' };
  }
  return members.length >= MAX_MEMBERS ? { ok: false, e: 'full' } : { ok: true, replaces: null };
}

/**
 * What the single alarm has to do: `late` are the indexes of the unanswered connections whose
 * 10 seconds are over, `next` is when the alarm is needed again.
 */
export function planAlarm(now: number, exp: number, pendingSince: readonly number[]) {
  const late: number[] = [];
  let next = exp;
  pendingSince.forEach((since, index) => {
    const deadline = since + HELLO_TIMEOUT_MS;
    if (deadline <= now) late.push(index);
    else next = Math.min(next, deadline);
  });
  return { expired: now >= exp, late, next };
}
