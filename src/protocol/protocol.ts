import { BASELINE, OPCODE_ENTRIES } from './config.ts';

export const encodedOpcodes: Map<number, number> = new Map(OPCODE_ENTRIES);
const decodedOpcodes = new Map<number, number>(OPCODE_ENTRIES.map(([op, encoded]) => [encoded, op]));
export const PLATFORM = BASELINE.platform;
/** CLLT_PROTOCOL_VERSION (research only, e.g. 0.0.7 as the game 1.1.0 says) overrides the version the bot declares; the
 * server then sends the layouts of that version (docs/app/events/02-login.md#vg1). */
export const PROTOCOL_VERSION: string = (globalThis as { process?: { env?: Record<string, string | undefined> } }).process?.env?.CLLT_PROTOCOL_VERSION ?? BASELINE.protocolVersion;
export const MAX_FRAME = 16 * 1024 * 1024;

export class ProtocolError extends Error {
  code: string;
  details: Record<string, unknown>;
  constructor(code: string, message: string, details: Record<string, unknown> = {}) {
    super(message); this.name = 'ProtocolError'; this.code = code; this.details = details;
  }
}

export class Writer {
  chunks: Buffer[] = [];
  i32(value: number): this {
    const b = Buffer.alloc(4); b.writeInt32BE(value | 0); this.chunks.push(b); return this;
  }
  u8(value: number): this { this.chunks.push(Buffer.from([value & 255])); return this; }
  bytes(value: Uint8Array): this { this.i32(value.length); this.chunks.push(Buffer.from(value)); return this; }
  string(value: string): this { return this.bytes(Buffer.from(value, 'utf8')); }
  build(): Buffer { return Buffer.concat(this.chunks); }
}

export class Reader {
  data: Buffer;
  offset = 0;
  constructor(data: Uint8Array) { this.data = Buffer.from(data); }
  take(n: number): Buffer {
    if (!Number.isInteger(n) || n < 0 || n > this.data.length - this.offset) throw new ProtocolError('PAYLOAD_SCHEMA', `Invalid field length ${n} at ${this.offset}`, { offset: this.offset, requestedBytes: n, remainingBytes: this.data.length - this.offset });
    const b = this.data.subarray(this.offset, this.offset + n); this.offset += n; return b;
  }
  u8(): number { return this.take(1)[0]; }
  i32(): number { return this.take(4).readInt32BE(); }
  bytes(): Buffer { return this.take(this.i32()); }
  string(): string { return this.bytes().toString('utf8'); }
}

/** Verified for the observed 16-byte session key. RX and TX need separate objects. */
export class XorStream {
  key: Buffer;
  counter = 0;
  constructor(key: Uint8Array) {
    if (key.length !== 16) throw new ProtocolError('KEY_LAYOUT', 'Only the observed 16-byte session key is supported', { keyBytes: key.length });
    this.key = Buffer.from(key);
  }
  apply(input: Uint8Array): Buffer {
    const out = Buffer.alloc(input.length);
    for (let i = 0; i < input.length; i++) {
      const n = this.counter + 1;
      out[i] = input[i] ^ this.key[n & 15] ^ (n >> 4);
      this.counter = n % this.key.length;
    }
    return out;
  }
}

/** com.mh.y.sqc.b(x, y) of the game 1.2.0 (native b4): MurmurHash3 fmix32 of two mixed ints and SHA-256's H0. */
export function handshakeHash(x: number, y: number): number {
  let h = (Math.imul(x, 0x2c1b3c6d) ^ Math.imul(y, 0x297a2d39) ^ 0x6a09e667) >>> 0;
  h ^= h >>> 16; h = Math.imul(h, 0x85ebca6b) >>> 0;
  h ^= h >>> 13; h = Math.imul(h, 0xc2b2ae35) >>> 0;
  return (h ^ (h >>> 16)) | 0;
}

/** The reply to the server's 4-byte seed. Game 1.2.0 (01/12, Frida on the socket, 4 launches): 25 bytes, an 8-byte body
 * (0x6ae61134 = com.mh.y.sqc.b, then 0x27d8) and sqc.b(seed, 0x27d8). Up to 1.1.2 it was 21 bytes: body 0x3b9c50a0 and
 * seed * 2 + 123; the server now answers that with "Phiên bản game đã cũ" at c2s/1206. */
export function handshake(seed: number): Buffer {
  const b = Buffer.from('000000150101010101000000086ae61134000027d800000000', 'hex');
  b.writeInt32BE(handshakeHash(seed, 0x27d8), 21); return b;
}

export function sessionKey(payload: Uint8Array): Buffer {
  const b = Buffer.from(payload), n = b[0];
  if (n !== 16 || b.length !== n + 1) throw new ProtocolError('KEY_LAYOUT', 'Unexpected key-exchange body', { declaredKeyBytes: n ?? null, payloadBytes: b.length });
  const out = Buffer.alloc(n); out[0] = b[1];
  for (let i = 1; i < n; i++) out[i] = b[i + 1] ^ out[i - 1];
  return out;
}

export function usernameHash(username: string): number {
  let h = 17;
  for (let i = 0; i < username.length; i++) h = (Math.imul(h, 31) + username.charCodeAt(i)) | 0;
  return h;
}

/** Challenge byte zero is a signed offset; it is not the XOR session key. */
export function passwordProof(challenge: Uint8Array, password: string): Buffer {
  if (!challenge.length) throw new Error('Empty password challenge');
  const pass = Buffer.from(password, 'utf8');
  if (pass.length > 255) throw new Error('Password exceeds the one-byte length supported by this implementation');
  const start = Buffer.from(challenge).readInt8(0) + 1;
  if (start < 0) throw new Error('Unsupported negative challenge offset');
  const out = Buffer.alloc(Math.max(challenge.length, start + pass.length), 0x11);
  Buffer.from(challenge).copy(out);
  for (let i = 0; i < pass.length; i++) out[start + i] ^= pass[i];
  out[0] = pass.length; return out;
}

export function loginPayload(username: string, proof: Uint8Array, serverId = BASELINE.observedServerId): Buffer {
  const name = username.toLowerCase();
  return new Writer().string(name).bytes(proof).string(PLATFORM).string(PROTOCOL_VERSION)
    .i32(serverId).i32(usernameHash(name)).build();
}

export interface Packet { opcode: number | undefined; encodedOpcode: number; payload: Buffer; flags: number }

export class Protocol {
  pending: Buffer = Buffer.alloc(0);
  rx: XorStream | null = null;
  tx: XorStream | null = null;
  enableKey(key: Uint8Array): void { this.rx = new XorStream(key); this.tx = new XorStream(key); }
  encode(opcode: number, payload: Uint8Array = Buffer.alloc(0)): Buffer {
    const encoded = encodedOpcodes.get(opcode);
    if (encoded === undefined) throw new Error(`Opcode ${opcode} is absent from the verified mapping`);
    if (payload.length + 17 > MAX_FRAME) throw new Error('Frame too large');
    const body = Buffer.alloc(4 + payload.length); body.writeInt32BE(encoded); Buffer.from(payload).copy(body, 4);
    const header = Buffer.alloc(13);
    header.writeInt32BE(payload.length + 13); header[4] = 1; header.write('PT01', 5, 'ascii');
    header.writeInt32BE(payload.length, 9);
    return Buffer.concat([header, this.tx ? this.tx.apply(body) : body]);
  }
  /** Handle each yielded frame before requesting the next: opcode -1 enables XOR. */
  *receive(chunk: Uint8Array): Generator<Packet> {
    this.pending = Buffer.concat([this.pending, Buffer.from(chunk)]);
    while (this.pending.length >= 14) {
      const n = this.pending.readInt32BE(2);
      if (n < 14 || n > MAX_FRAME) throw new ProtocolError('FRAME_LENGTH', `Invalid server frame size ${n}`, { declaredFrameBytes: n, bufferedBytes: this.pending.length });
      if (this.pending.length < n) return;
      const frame = Buffer.from(this.pending.subarray(0, n)); this.pending = this.pending.subarray(n);
      const flags = frame.readUInt16BE(0);
      const opBytes = this.rx ? this.rx.apply(frame.subarray(6, 14)) : frame.subarray(6, 14);
      const encodedOpcode = Buffer.from([opBytes[4], opBytes[0], opBytes[6], opBytes[2]]).readInt32BE();
      const payload = this.rx ? this.rx.apply(frame.subarray(14)) : frame.subarray(14);
      yield { opcode: decodedOpcodes.get(encodedOpcode), encodedOpcode, payload, flags };
    }
  }
}

export function notification(payload: Uint8Array) {
  const r = new Reader(payload), kind = r.u8();
  const fields = [r.i32(), r.i32(), r.i32(), r.i32()];
  return { kind, fields, text: r.string() };
}

/** Prefix verified with native sqi getters; later character fields remain opaque. field01 is not a count of characters:
 * it was 1 for manina and 4 for a second account, equal to flag1 both times, with the same layout after it. It is the
 * character's element: c2s/30 with it gets that element's skill tree (1 Hỏa, 4 Thủy; docs/app/user-data.md).
 * status is 1 for the own character at login and 0x6b (107) for Xem thông tin on another player (c2s/9 with u8 0x6b):
 * the same layout, with no skills, x, y 0 (CS1, docs/app/events/18-players-checkin.md). */
export function characterPrefix(payload: Uint8Array) {
  const r = new Reader(payload), status = r.u8(), field01 = r.u8();
  if (status !== 1 && status !== 0x6b) throw new ProtocolError('UNSUPPORTED_BRANCH', `Unobserved character response: status=${status}`, { status, field01 });
  const name = r.string(), numericId = r.i32(), displayName = r.string();
  const flag1 = r.u8(), flag2 = r.u8(), level = r.i32(), hp = r.i32(), maxHp = r.i32();
  return { status, field01, name, numericId, displayName, flag1, flag2, level, hp, maxHp, prefixBytes: r.offset };
}

/** s2c/9 after the prefix: the numbers s2c/10 kinds 2, 4 and 8 send later, then where the character stands (the x, y of
 * the s2c/11 that follows). `combat` is extra[1..5] of s2c/10 kind 4: attack, defence, then three the character panel
 * probably shows as accuracy, dodge, critical. The skill list after x, y is read by characterSkills; the rest stays
 * opaque. See docs/app/user-data.md. */
export function characterProfile(payload: Uint8Array) {
  const prefix = characterPrefix(payload), r = new Reader(payload);
  r.take(prefix.prefixBytes);
  const ints = (n: number) => Array.from({ length: n }, () => r.i32());
  const s1 = r.i32(), s1Max = r.i32(), stats = ints(10), combat = ints(5), exp = r.i32(), coin = r.i32(), field = r.i32();
  const statPoints = r.i32(), skillPoints = r.i32(), levelExp = ints(2), labels = [r.string(), r.string()];
  const gap = [...r.take(6)], x = r.i32(), y = r.i32();
  return { ...prefix, s1, s1Max, stats, combat, exp, coin, field, statPoints, skillPoints, levelExp, labels, gap, x, y, profileBytes: r.offset };
}

/** The skill list right after x, y in the s2c/9 tail: every skill of the character's tree with its level (0 = not
 * learned) and the nội lực it uses. The ids are 1000 × element + 0…8: Hỏa (field01 1) 1000–1008, Thủy (field01 4)
 * 4000–4008, the tree c2s/30 sends for that element. */
export function characterSkills(payload: Uint8Array) {
  const r = new Reader(payload);
  r.take(characterProfile(payload).profileBytes);
  return Array.from({ length: r.i32() }, () => ({ id: r.i32(), level: r.i32(), mana: r.i32(), flag: r.u8() }));
}

export function characterLocation(payload: Uint8Array) {
  const r = new Reader(payload);
  return { characterName: r.string(), mapId: r.string(), field: r.i32() };
}

export function mapPrefix(payload: Uint8Array) {
  const r = new Reader(payload), flag = r.u8();
  if (flag !== 1) throw new ProtocolError('UNSUPPORTED_BRANCH', `Unobserved map flag ${flag}`, { flag });
  const mapId = r.string(), name = r.string(), area = r.u8();
  const x = r.i32(), y = r.i32(), field36 = r.i32(), dimension1 = r.i32(), dimension2 = r.i32();
  const tiles = r.bytes();
  return { flag, mapId, name, area, x, y, field36, dimension1, dimension2, tileBytes: tiles.length, prefixBytes: r.offset };
}
