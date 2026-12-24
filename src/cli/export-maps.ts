// Export the map layouts of every captured s2c/11 for the remake's server: one file per map in game-server/data/maps/.
//   npm run export:maps [-- MAP_ID ...]      (default: every map found in captures/**/*.jsonl)
// The server sends the layout to the client in its Map packet (game-server/README.md); the client keeps only the pictures.
//
// File <id>.bin, big-endian (read by game-server/crates/core/src/layout/ and games/Assets/Games/Core/Map/MapData.cs (MapLayout)):
//   "CLMP" u8 version=1, u16 tileset, u16 far background, u16 near background, u16 rows, u16 cols,
//   then three layers of rows × cols bytes, row by row from the top, one byte per tile of 32 server units:
//   tiles (layer 1: code n = cell n−1 of tileset <tileset>.png counted row by row, 96 px cells; 0 nothing),
//   types (layer 2: tile type, the most common code is air), extra (layer 3: meaning open).
// See docs/app/events/06-map-mobs.md#vẽ-bản-đồ. Also rewrites games/Assets/Games/Content/MapArt.asset: every picture of
// games/Assets/GameAssets/maps by number (tilesets 1–17, backgrounds 10000…), with fixed GUIDs.
import { readdirSync, readFileSync, statSync, writeFileSync, mkdirSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { mapData, mapGrid } from '../protocol/world.ts';
import { mapPrefix } from '../protocol/protocol.ts';

const root = fileURLToPath(new URL('../..', import.meta.url));
const out = join(root, 'game-server/data/maps');
const wanted = new Set(process.argv.slice(2));

function* jsonl(dir: string): Generator<string> {
  for (const name of readdirSync(dir).sort()) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) yield* jsonl(path);
    else if (name.endsWith('.jsonl')) yield path;
  }
}

/** The layout file of one s2c/11 payload. */
export function layoutFile(payload: Uint8Array): { id: string; bytes: Buffer } {
  const data = mapData(payload), grid = mapGrid(payload);
  const [tileset, far, near] = data.head;
  const n = grid.rows * grid.cols;
  if ([grid.tiles, grid.decoration, grid.collision].some(l => l.length !== n)) throw new Error(`${data.mapId}: layer size`);
  const head = Buffer.alloc(15);
  head.write('CLMP', 0, 'ascii');
  head.writeUInt8(1, 4);
  head.writeUInt16BE(tileset, 5); head.writeUInt16BE(far, 7); head.writeUInt16BE(near, 9);
  head.writeUInt16BE(grid.rows, 11); head.writeUInt16BE(grid.cols, 13);
  return { id: data.mapId, bytes: Buffer.concat([head, Buffer.from(grid.tiles), Buffer.from(grid.decoration), Buffer.from(grid.collision)]) };
}

/** Offline map of the client (Resources/OfflineMap.bytes): the payload of the server's Map packet (opcode 14,
 * game-server/README.md) built from one s2c/11, so the client has a map before it talks to a server. Places and the
 * character stand on their feet: x + w/2, y + h for places, y + 32 for the character. */
// Tên NPC Làng Thanh Khê đổi ở bản làm lại (chủ game 24/12), như `name` trong game-server/data/world.toml và REMAKE_LOOKS của
// export-map-entities.ts: bản đồ offline hiện cùng tên với server.
const REMAKE_NAMES: Record<number, string> = {
  102: 'Già Làng Trần Bá', 103: 'Thợ May Bà Tư', 104: 'Chủ Chợ Ngọc Nga', 106: 'Lái Buôn Hai Lộc', 111: 'Đội Trưởng Lê Dũng',
  161: 'Thợ Rèn Lão Thiết',
};

export function offlinePacket(payload: Uint8Array, id: number): Buffer {
  const pre = mapPrefix(payload), data = mapData(payload), layout = layoutFile(payload).bytes;
  const parts: Buffer[] = [];
  const u8 = (v: number) => parts.push(Buffer.from([v]));
  const u16 = (v: number) => { const b = Buffer.alloc(2); b.writeUInt16BE(v); parts.push(b); };
  const u32 = (v: number) => { const b = Buffer.alloc(4); b.writeUInt32BE(v); parts.push(b); };
  const str = (s: string) => { const b = Buffer.from(s, 'utf8'); u16(b.length); parts.push(b); };
  u16(id); str(pre.name); u16(pre.dimension2 * 32); u16(pre.dimension1 * 32); u16(pre.x); u16(pre.y + 32);
  for (const type of [2, 0]) {
    const list = data.places.filter(p => p.type === type && p.id > 0);   // id 0: the world-map button "Bản đồ"
    u16(list.length);
    for (const p of list) { u32(p.id); str(REMAKE_NAMES[p.id] ?? p.name); u16(p.x + Math.floor(p.w / 2)); u16(p.y + p.h); }
  }
  u8(1);
  parts.push(layout.subarray(5));   // tileset, far, near, rows, cols, three layers: as layout.rs writes them
  return Buffer.concat(parts);
}

const OFFLINE = 'M1';
let offline: Buffer | undefined;
const maps = new Map<string, Buffer>();
for (const file of jsonl(join(root, 'captures'))) {
  for (const line of readFileSync(file, 'utf8').split('\n')) {
    // Two trace formats: the capture tools' {kind: "s2c", op, hex} and the TS client's CLLT_TRACE {kind: "receive",
    // opcode, payloadHex} (whole only when hexTruncated is false), as the quest bot writes it.
    if (!/"op": ?11,|"opcode":11,/.test(line)) continue;
    let d: { kind?: string; op?: number; hex?: string; opcode?: number; payloadHex?: string; hexTruncated?: boolean };
    try { d = JSON.parse(line); } catch { continue; }
    const hex = d.kind === 's2c' && d.op === 11 ? d.hex
      : d.kind === 'receive' && d.opcode === 11 && d.hexTruncated === false ? d.payloadHex : undefined;
    if (!hex) continue;
    let map;
    try { map = layoutFile(Buffer.from(hex, 'hex')); } catch { continue; }
    // The offline map stays the one of the capture tools' format, as before the second format was read.
    if (map.id === OFFLINE && !offline && d.kind === 's2c') offline = offlinePacket(Buffer.from(hex, 'hex'), 1);
    if (maps.has(map.id) || (wanted.size && !wanted.has(map.id))) continue;
    maps.set(map.id, map.bytes);
  }
}

mkdirSync(out, { recursive: true });
for (const [id, bytes] of [...maps].sort()) {
  writeFileSync(join(out, `${id}.bin`), bytes);
  console.log(`${id}.bin ${bytes.length} bytes`);
}
for (const id of wanted) if (!maps.has(id)) console.error(`${id}: no s2c/11 in captures/`);

// Unity: the pictures, by number, with the GUIDs of their .meta files.
const guid = (name: string) => createHash('md5').update(name).digest('hex');
const pictures = join(root, 'games/Assets/GameAssets/maps');
const metaGuid = (path: string) => /guid: ([0-9a-f]{32})/.exec(readFileSync(path, 'utf8'))![1];
const pics = readdirSync(pictures).filter(f => /^\d+\.png$/.test(f)).map(f => ({ id: parseInt(f), g: metaGuid(join(pictures, f + '.meta')) })).sort((a, b) => a.id - b.id);
const asset = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:', '  m_ObjectHideFlags: 0',
  '  m_CorrespondingSourceObject: {fileID: 0}', '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}', '  m_GameObject: {fileID: 0}',
  '  m_Enabled: 1', '  m_EditorHideFlags: 0', `  m_Script: {fileID: 11500000, guid: ${guid('cllt-MapArt')}, type: 3}`, '  m_Name: MapArt',
  '  m_EditorClassIdentifier: ', '  pictures:',
  ...pics.flatMap(p => [`  - id: ${p.id}`, `    texture: {fileID: 2800000, guid: ${p.g}, type: 3}`]), ''].join('\n');
const resources = join(root, 'games/Assets/Games/Resources');
// Large art sets are downloaded after install (Addressables, games/README.md "Dữ liệu tải sau"); small data stays in Resources.
const content = join(root, 'games/Assets/Games/Content');
writeFileSync(join(content, 'MapArt.asset'), asset);
if (offline) {
  writeFileSync(join(resources, 'OfflineMap.bytes'), offline);
  if (!existsSync(join(resources, 'OfflineMap.bytes.meta'))) writeFileSync(join(resources, 'OfflineMap.bytes.meta'), `fileFormatVersion: 2\nguid: ${guid('cllt-OfflineMap')}\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
  console.log(`OfflineMap.bytes: ${OFFLINE}, ${offline.length} bytes`);
}
if (!existsSync(join(content, 'MapArt.asset.meta'))) writeFileSync(join(content, 'MapArt.asset.meta'), `fileFormatVersion: 2\nguid: ${guid('cllt-MapArt-asset')}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
console.log(`MapArt.asset: ${pics.length} pictures`);
