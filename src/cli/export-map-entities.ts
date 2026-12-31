// Write what the Unity client needs to draw NPCs, portals and mobs on a map (docs/app/map-entities.md):
//   games/Assets/Games/Resources/MapEntities.json  NPC looks and greetings, mobs and bosses per map (mock data of the offline client)
//   games/Assets/Games/Content/MapEntityArt.asset every NPC and mob sheet (png + .fx), the portal swirl 9206, the quest and
//                                                   NPC-select icons, the name font, and the JSON above, with fixed GUIDs.
//   npm run export:entities
//
// Sources, all read-only:
//   - captures/**/*.jsonl s2c/11: the place list `{id, name, type, x, y, w, h, flag, p, q}`; for an NPC p is its map sheet
//     (110020 = npcs/110020.png + 110029.fx) and q its dialogue portrait (110021.png). The remake's Map packet does not carry
//     p and q, so the client looks them up here by NPC id.
//   - captures/**/*.jsonl s2c/57 right after a c2s/13: the NPC's own greeting and menu lines (docs/app/events/14-npc.md).
//     NPCs never captured get "Xin chào" + OK, what the 15 other NPCs said in session J1.
//   - captures/**/*.jsonl s2c/11: the places of type 1 (the portal swirl sqii(sqij 9206), sqir.J 0xeee068), listed per map as
//     `vortices` by place id; the remake's Map packet has no type 1, so the client looks them up here.
//   - captures/**/*.jsonl s2c/43 and s2c/1177: `kind` of each mob is the record's `d` byte, sqkh.g (sqki.a writes g at 0x106b3dc
//     after a, b, d, c, e, f): the name colour of sqkf.a(sqkh, sqcc, Texture) 0x10480a0 is g 1 → RED, g 2 → GOLD, otherwise CYAN
//     when the mob is 5 levels or more above the hero, else WHITE (docs/app/map-entities.md#quái-sqkf-sqkg).
//   - data/maps.json: the mobs of each map (name, level, sprite, how many per zone) and the bosses with their tile. On the map a
//     mob is drawn with its walk sheet sprite + 8 (sqir.a(x, y, sqkh, Texture, bool) loads sqdw.a(sprite + 8)).
import { readdirSync, readFileSync, statSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { mapData, mapEntities, mapBoss, npcMenu } from '../protocol/world.ts';

const root = fileURLToPath(new URL('../..', import.meta.url));
const assets = join(root, 'games/Assets/GameAssets');
const resources = join(root, 'games/Assets/Games/Resources');
// Large art sets are downloaded after install (Addressables, games/README.md "Dữ liệu tải sau"); small data stays in Resources.
const content = join(root, 'games/Assets/Games/Content');
const guid = (name: string) => createHash('md5').update(name).digest('hex');
const metaGuid = (path: string) => /guid: ([0-9a-f]{32})/.exec(readFileSync(path, 'utf8'))![1];
const ref = (fileID: number, path: string) => existsSync(path + '.meta') ? `{fileID: ${fileID}, guid: ${metaGuid(path + '.meta')}, type: 3}` : '{fileID: 0}';
const TEXTURE = 2800000, TEXT = 4900000, FONT = 12800000;

function* jsonl(dir: string): Generator<string> {
  for (const name of readdirSync(dir).sort()) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) yield* jsonl(path);
    else if (name.endsWith('.jsonl')) yield path;
  }
}

/** A capture line as `{kind: 'c2s' | 's2c', op, hex}`: phone/Frida captures already are; traces of the TS bot (CLLT_TRACE,
 * hb-maps, map-scan) write `{kind: 'send' | 'receive', opcode, payloadHex, hexTruncated}`. A truncated payload has no hex. */
function asPacket(d: Record<string, unknown>): { kind?: string; op?: number; hex?: string } {
  if (d.kind !== 'send' && d.kind !== 'receive') return d;
  return { kind: d.kind === 'send' ? 'c2s' : 's2c', op: d.opcode as number, hex: d.hexTruncated ? undefined : d.payloadHex as string };
}

interface Npc { id: number; name: string; sheet: number; portrait: number; text: string; options: string[]; measured: boolean }
const npcs = new Map<number, Npc>();
const menus = new Map<string, { text: string; options: string[] }>();
// s2c/43 of protocol 0.0.7 (game 1.1.x): each mob has its element `a` (0 Hỏa, 2 Lôi, 4 Thủy), its sheet kind `e` (map sheet
// sqkh.i = sqkh.a(e) = 100000 + 10·e (0x1069828 madd; Frida 30/11: Chỉ Huy Sơn Tặc e 7 → kh.i 100070, its f 86 is kh.j),
// + 8 = walk sheet) and its spawn tile (cột, hàng) = an ô 2 of layer 3. First capture of each map wins. `b` (the i32 after `a`) is
// sqkh.e, the IQ the VS dialog names (sqki.a 0x1069b34 writes it at 0x106adb4; sqdm.java:224).
interface MobSeen { name: string; level: number; element: number; type: number; col: number; row: number; iq: number; g: number }
const mobsSeen = new Map<string, MobSeen[]>();
const iqSeen = new Map<string, number>();
const gSeen = new Map<string, number>();
const vortices = new Map<string, Set<number>>();
for (const file of jsonl(join(root, 'captures'))) {
  let lastC2s = -1;
  for (const line of readFileSync(file, 'utf8').split('\n')) {
    if (!line.includes('"op"') && !line.includes('"opcode"')) continue;
    let d: { kind?: string; op?: number; hex?: string };
    try { d = JSON.parse(line); } catch { continue; }
    d = asPacket(d);
    if (d.kind === 'c2s') { lastC2s = d.op ?? -1; continue; }
    if (d.kind !== 's2c' || !d.hex) continue;
    const payload = Buffer.from(d.hex, 'hex');
    if (d.op === 11) {
      let map;
      try { map = mapData(payload); } catch { continue; }
      for (const p of map.places) {
        if (p.type === 1) {
          if (!vortices.has(map.mapId)) vortices.set(map.mapId, new Set());
          vortices.get(map.mapId)!.add(p.id);
        }
        if (p.type !== 2 || p.p <= 0 || npcs.has(p.id)) continue;
        npcs.set(p.id, { id: p.id, name: p.name, sheet: p.p, portrait: p.q, text: 'Xin chào', options: ['OK'], measured: false });
      }
    } else if (d.op === 43) {
      let m;
      try { m = mapEntities(payload); } catch { continue; }
      for (const x of m.mobs) if (!iqSeen.has(`${x.name}/${x.level}`)) iqSeen.set(`${x.name}/${x.level}`, x.b);
      for (const x of m.mobs) if (!gSeen.has(`${x.name}/${x.level}`)) gSeen.set(`${x.name}/${x.level}`, x.d);
      if (mobsSeen.has(m.mapId) || !m.mobs.length || m.mobs[0].tile === undefined) continue;
      mobsSeen.set(m.mapId, m.mobs.map((x: { name: string; level: number; a: number; b: number; d: number; e?: number; tile?: [number, number] }) =>
        ({ name: x.name, level: x.level, element: x.a, type: x.e ?? -1, col: x.tile![0], row: x.tile![1], iq: x.b, g: x.d })));
    } else if (d.op === 1177) {
      let b;
      try { b = mapBoss(payload); } catch { continue; }
      if ('mob' in b && b.mob && !gSeen.has(`${b.mob.name}/${b.mob.level}`)) gSeen.set(`${b.mob.name}/${b.mob.level}`, b.mob.d);
    } else if (d.op === 57 && lastC2s === 13) {
      let m;
      try { m = npcMenu(payload); } catch { continue; }
      if (!menus.has(m.npc)) menus.set(m.npc, { text: m.text, options: m.options.map((o: { label: string }) => o.label) });
    }
  }
}
for (const n of npcs.values()) {
  const m = menus.get(n.name);
  if (m) Object.assign(n, m, { measured: true });
}

// NPC Làng Thanh Khê vẽ lại và đổi tên ở bản làm lại (chủ game 24/12; tên như `name` trong game-server/data/world.toml, gói Map
// của server mang tên nên game hiện tên đó). Tấm riêng 110590–110650 (design/npc-art/npcs_m1.py, docs/remake/npc-art.md): tấm gốc
// 110330, 110120 còn dùng cho NPC ở map khác nên không ghi đè. Chân dung = sheet + 1.
const REMAKE_LOOKS: Record<number, { name: string; sheet: number }> = {
  102: { name: 'Già Làng Trần Bá', sheet: 110590 },
  106: { name: 'Lái Buôn Hai Lộc', sheet: 110600 },
  103: { name: 'Thợ May Bà Tư', sheet: 110610 },
  161: { name: 'Thợ Rèn Lão Thiết', sheet: 110620 },
  104: { name: 'Chủ Chợ Ngọc Nga', sheet: 110630 },
  111: { name: 'Đội Trưởng Lê Dũng', sheet: 110640 },
  129: { name: 'Thành Chủ Nguyễn Khang', sheet: 110650 },
};
for (const [id, look] of Object.entries(REMAKE_LOOKS)) {
  const n = npcs.get(Number(id));
  if (n) Object.assign(n, { name: look.name, sheet: look.sheet, portrait: look.sheet + 1 });
}

// NPC của bản làm lại, không có trong gói s2c/11 nào của game gốc: chuỗi nhiệm vụ 63–80 ở M16 Thiên Môn, M17 Mẫu Sơn
// (game-server/data/world.toml, docs/remake/map-art.md#npc-và-chuỗi-nhiệm-vụ-6380). Hình TẠM: mượn tấm NPC gốc hợp vai
// (ông lão, tướng, lính, cô gái nón), art riêng vẽ xong thì đổi `sheet` (chân dung = sheet + 1). `text` = `text` của
// world.toml (lời chào khi không có việc nhiệm vụ).
const REMAKE_NPCS = [
  { id: 171, name: 'Bạch Vân Tiên Ông', sheet: 110400, text: 'Thiên Môn ở trên tầng mây, người trần hiếm khi lên được tới đây.' },
  { id: 172, name: 'Thủ Môn Đại Tướng Mạc Uy', sheet: 110410, text: 'Cổng Thiên Môn do ta trấn giữ, không ai qua được nếu ta không cho phép.' },
  { id: 173, name: 'Thiên Tướng Hàn Quang', sheet: 110420, text: 'Thiên binh Thiên Môn chỉ tin người có thực lực.' },
  { id: 174, name: 'Lính Thiên Môn', sheet: 110430, text: 'Ngươi là ai? Sao lên được tới Thiên Môn?' },
  { id: 175, name: 'Già Làng Nông Thạch', sheet: 110440, text: 'Mẫu Sơn quanh năm mù sương, đi đường núi phải cẩn thận.' },
  { id: 176, name: 'Thợ Săn A Sương', sheet: 110450, text: 'Rừng Mẫu Sơn ta thuộc từng lối mòn.' },
  { id: 177, name: 'Phó Tướng Hắc Sơn', sheet: 110460, text: 'Kẻ nào dám tới trại của chủ tướng Vệ Xích?' },
  { id: 178, name: 'Tàn Binh Vệ Xích', sheet: 110470, text: 'Lui ra! Đây là trại của chủ tướng Vệ Xích.' },
  { id: 179, name: 'Đồn Trưởng Tạ Băng', sheet: 110480, text: 'Đồn biên Tuyết Lĩnh là chốt cuối cùng của phương bắc.' },
  { id: 180, name: 'Sư Cô Tịnh Tuyết', sheet: 110490, text: 'A Di Đà Phật. Tuyết lạnh không bằng lòng người lạnh.' },
  { id: 181, name: 'Thợ Săn Lạc Hồ', sheet: 110500, text: 'Ta săn trên núi này bốn mươi năm, chưa thấy mùa đông nào dữ như năm nay.' },
  { id: 182, name: 'Đô Úy Bạch Phong', sheet: 110510, text: 'Quân biên ải chỉ phục kẻ mạnh.' },
  { id: 183, name: 'Hộ Quân Tuyết Lĩnh', sheet: 110520, text: 'Muốn qua trại, hãy thắng ta trước.' },
  { id: 184, name: 'Đồn Trưởng Lý Viêm', sheet: 110530, text: 'Khí đen trốn vào lòng núi lửa, Tiền Đồn này là chốt chặn cuối cùng.' },
  { id: 185, name: 'Thợ Rèn Mạc Thiết', sheet: 110540, text: 'Lửa núi này rèn được thép tốt nhất thiên hạ, chỉ tiếc dạo này nó nóng quá mức.' },
  { id: 186, name: 'Đạo Sĩ Xích Tùng', sheet: 110550, text: 'Bùa của ta chỉ giữ được cửa động thêm ít ngày nữa thôi.' },
  { id: 187, name: 'Võ Sư Liệt Hỏa', sheet: 110560, text: 'Muốn vào sâu trong núi lửa, phải qua được quyền cước của Hỏa Vệ.' },
  { id: 188, name: 'Hỏa Vệ Binh', sheet: 110570, text: 'Hỏa Vệ không lùi bước trước lửa, cũng không lùi bước trước ngươi.' },
  { id: 900, name: 'Cây Thông Noel', sheet: 110580, text: 'Giáng Sinh an lành! Gom đủ nguyên liệu, ta sẽ giúp bạn gói quà.' },
  { id: 190, name: 'Già Bản Mộc Thủy', sheet: 110660, text: 'Nước đầm này nuôi cả bản bao đời, giờ thì không ai dám múc nữa.' },
  { id: 191, name: 'Lang Y Tô Diệp', sheet: 110670, text: 'Lá tre, rễ sen, nọc rắn: thuốc giải nào cũng mọc ngay trong đầm này.' },
  { id: 192, name: 'Thủ Miếu Lão Xà', sheet: 110680, text: 'Ta giữ miếu sáu mươi năm, chưa thấy nhang tắt lần nào như bây giờ.' },
  { id: 193, name: 'Kiếm Khách Rừng Tre', sheet: 110690, text: 'Kiếm của ta luyện giữa rừng tre, nhanh như gió qua lá.' },
  { id: 194, name: 'Thủy Trại Chủ Hắc Ngạc', sheet: 110700, text: 'Thủy trại chỉ phục kẻ lật được thuyền của ta.' },
  { id: 195, name: 'Lão Ngư Ông Hải', sheet: 110710, text: 'Biển cho làng chài miếng ăn bao đời, giờ thì sóng đen như mực.' },
  { id: 196, name: 'Chị Lái Đò Sương', sheet: 110720, text: 'Qua đảo nào cũng được, miễn là lũ rái cá để yên thuyền của ta.' },
  { id: 197, name: 'Bà Từ Lăng Ông', sheet: 110730, text: 'Cá Ông cứu người đi biển, lăng này thắp hương cho Ngài quanh năm.' },
  { id: 198, name: 'Nữ Hiệp Sóng Bạc', sheet: 110740, text: 'Kiếm của ta theo sóng mà đi, không ai đỡ được hai lần.' },
  { id: 199, name: 'Hải Khấu Râu Đỏ', sheet: 110750, text: 'Muốn qua mũi đảo thì phải thắng được bộ râu đỏ này!' },
];
for (const n of REMAKE_NPCS)
  if (!npcs.has(n.id))
    npcs.set(n.id, { id: n.id, name: n.name, sheet: n.sheet, portrait: n.sheet + 1, text: n.text, options: ['OK'], measured: false });

const atlas = JSON.parse(readFileSync(join(root, 'data/maps.json'), 'utf8')) as {
  maps: Record<string, { mobs?: { name: string; level: number; sprite?: number; ids: Record<string, string[]> }[];
    bosses?: { name: string; level: number; sprite?: number; tile?: { zone: number; at: [number, number] } }[] }>;
};
const maps = Object.entries(atlas.maps).map(([code, m]) => ({
  id: parseInt(code.slice(1)),
  code,
  mobs: (m.mobs ?? []).filter(x => x.sprite).map(x => {
    const seen = mobsSeen.get(code)?.find(s => s.name === x.name);
    return {
      name: x.name, level: x.level, sprite: x.sprite!, kind: gSeen.get(`${x.name}/${x.level}`) ?? 0,
      count: Math.max(0, ...Object.values(x.ids).map(ids => ids.length)),
      element: seen?.element ?? -1,
      mapSprite: seen && seen.type >= 0 ? 100000 + 10 * seen.type : -1,
      iq: iqSeen.get(`${x.name}/${x.level}`) ?? 0,
    };
  }),
  // Spawn tiles of one zone as the server sent them (s2c/43 0.0.7), in list order; empty when never captured.
  spawns: (mobsSeen.get(code) ?? []).map(s => ({
    name: s.name, level: s.level, kind: s.g, element: s.element, mapSprite: s.type >= 0 ? 100000 + 10 * s.type : -1,
    sprite: m.mobs?.find(x => x.name === s.name)?.sprite ?? -1, col: s.col, row: s.row, iq: s.iq,
  })),
  bosses: (m.bosses ?? []).filter(b => b.sprite && b.tile).map(b => ({
    name: b.name, level: b.level, sprite: b.sprite!, kind: gSeen.get(`${b.name}/${b.level}`) ?? 0, col: b.tile!.at[0], row: b.tile!.at[1],
  })),
  vortices: [...(vortices.get(code) ?? [])].sort((a, b) => a - b),
})).sort((a, b) => a.id - b.id);

const json = JSON.stringify({ npcs: [...npcs.values()].sort((a, b) => a.id - b.id), maps }, null, 1);
writeFileSync(join(resources, 'MapEntities.json'), json + '\n');
if (!existsSync(join(resources, 'MapEntities.json.meta')))
  writeFileSync(join(resources, 'MapEntities.json.meta'), `fileFormatVersion: 2\nguid: ${guid('cllt-MapEntities-json')}\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);

// Sheets: every png of npcs/ and mobs/ (the map sheet, the portrait, mob sheets) with its .fx when there is one: the .fx of the
// same number (mob walk sheets N + 8: 100008.png + 100008.fx), else number + 9 (110020.png + 110029.fx, 100000.png + 100009.fx).
const sheets: string[] = [];
const addSheet = (dir: string, id: number) => {
  const png = join(assets, dir, `${id}.png`), same = join(assets, dir, `${id}.fx.bytes`), next = join(assets, dir, `${id + 9}.fx.bytes`);
  const fx = existsSync(same) ? same : next;
  sheets.push(`  - id: ${id}`, `    image: ${ref(TEXTURE, png)}`, `    fx: ${existsSync(fx) ? ref(TEXT, fx) : '{fileID: 0}'}`);
};
for (const dir of ['npcs', 'mobs'])
  for (const id of readdirSync(join(assets, dir)).map(f => /^(\d+)\.png$/.exec(f)?.[1]).filter(Boolean).map(Number).sort((a, b) => a - b))
    addSheet(dir, id);
// The portal swirl: sqij loads sqdw.a(9206), whose .fx and png are both named 9206. The element blobs 9000 + element index
// (lửa, sét, băng): a mob without a walk sheet is drawn with sqdw.a(9000 + kh.c >> 1) (sqir.a(x, y, sqkh, Texture, bool) 0xf10cec).
for (const id of [9000, 9001, 9002, 9206])
  sheets.push(`  - id: ${id}`, `    image: ${ref(TEXTURE, join(assets, `vfx/battle/${id}.png`))}`, `    fx: ${ref(TEXT, join(assets, `vfx/battle/${id}.fx.bytes`))}`);

const asset = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:',
  '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}', '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}',
  '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
  `  m_Script: {fileID: 11500000, guid: ${guid('cllt-Runtime-MapEntityArt')}, type: 3}`, '  m_Name: MapEntityArt', '  m_EditorClassIdentifier: ',
  `  data: ${ref(TEXT, join(resources, 'MapEntities.json'))}`,
  `  nameFont: ${ref(FONT, join(assets, 'fonts/ttf/chelthm.ttf'))}`,
  `  quest: ${ref(TEXTURE, join(assets, 'unclassified/quest.png'))}`,
  `  questArrow: ${ref(TEXTURE, join(assets, 'unclassified/pointer_arrow.png'))}`,
  `  bubble: ${ref(TEXTURE, join(assets, 'unclassified/i-npc-action-normal.png'))}`,
  `  signpost: ${ref(TEXTURE, join(assets, 'unclassified/gate.png'))}`,
  `  elements: ${ref(TEXTURE, join(assets, 'unclassified/elementsicon.png'))}`,
  // com.d.sqk NinePatches (sqk.b 0x241991c; names decoded from the string pool): az = ui/dim_plate.png (mob label),
  // aC = ui/npc_talk_box.png (NPC dialogue), ab / ac = ui/btn_blue.png / btn_blue_pressed.png (dialogue buttons).
  `  labelPlate: ${ref(TEXTURE, join(assets, 'ui/x1/dim_plate.png'))}`,
  `  talkBox: ${ref(TEXTURE, join(assets, 'ui/x1/npc_talk_box.png'))}`,
  `  button: ${ref(TEXTURE, join(assets, 'ui/x1/btn_blue.png'))}`,
  `  buttonPressed: ${ref(TEXTURE, join(assets, 'ui/x1/btn_blue_pressed.png'))}`,
  '  sheets:', ...sheets, ''].join('\n');
writeFileSync(join(content, 'MapEntityArt.asset'), asset);
if (!existsSync(join(content, 'MapEntityArt.asset.meta')))
  writeFileSync(join(content, 'MapEntityArt.asset.meta'), `fileFormatVersion: 2\nguid: ${guid('cllt-MapEntityArt-asset')}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
console.log(`MapEntities.json: ${npcs.size} NPCs (${[...npcs.values()].filter(n => n.measured).length} with a captured greeting), ${maps.length} maps`);
console.log(`MapEntityArt.asset: ${sheets.length / 3} sheets`);
