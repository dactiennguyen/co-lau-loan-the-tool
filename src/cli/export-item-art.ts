// Write the item catalog and item icons for the Unity remake (games/), so any item can be shown by id at runtime:
//   games/Assets/Games/Resources/ItemCatalog.txt  every item of data/items.json (the game's it1 table) plus the stat
//                                                 formats of it0, one tab-separated line each (Games.Core.Items.ItemCatalog)
//   games/Assets/Games/Content/ItemArt.asset    the icon sprite of every games/Assets/GameAssets/items/i<N>.png by N,
//                                                 and a reference to ItemCatalog.txt (Games.UI.ItemArt)
//   npm run export:items
// Run again after data/items.json or the icon set changes. Icons are referenced by the GUID in each PNG's .meta, as
// export-character-sheets.ts does, so the asset does not copy any picture.
import { readdirSync, readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../..', import.meta.url));
const icons = join(root, 'games/Assets/GameAssets/items');
const resources = join(root, 'games/Assets/Games/Resources');
// Large art sets are downloaded after install (Addressables, games/README.md "Dữ liệu tải sau"); small data stays in Resources.
const content = join(root, 'games/Assets/Games/Content');
const guid = (name: string) => createHash('md5').update(name).digest('hex');
const metaGuid = (path: string) => /guid: ([0-9a-f]{32})/.exec(readFileSync(path, 'utf8'))![1];

interface Item {
  id: number; name: string; desc: string; type: number; icon: number; graphic: number; elementBits: number;
  level: number; gender: number; stack: number; durability: number; g: number;
}
const data = JSON.parse(readFileSync(join(root, 'data/items.json'), 'utf8')) as
  { version: number; stats: Record<string, string>; items: Item[] };
const clean = (s: string) => (s ?? '').replace(/\t/g, ' ').replace(/\r?\n/g, '\\n');

// The remake renames the game "Cờ Lau Loạn Thế" to "Thập Nhị Sứ Quân" (owner's choice 23/12/2026); data/items.json keeps the original text.
// Titles are the remake's own in data/items.json itself (owner's choice 16/12, docs/remake/title-art.md#8): the original ones are gone.
// The currency Lượng is called Kim in the remake (owner's choice: Ken 09/12, Kim 23/12).
// The remake has no Xu khóa (owner's choice 23/12): the two retired money items keep their rows (item counts stay) under the name Xu.
const RENAME: Record<number, string> = { 41: 'Xu', 42: 'Kim', 44: 'Xu' };
// Wings are worn from level 51 in the remake (owner's rule 07/12, game-server/data: wing level 51); data/items.json keeps the
// original 101.
const WINGS = [393, 394, 395, 396, 397, 398, 734, 735, 736, 841, 842];
const LEVEL: Record<number, number> = Object.fromEntries(WINGS.map(id => [id, 51]));
const renameGame = (s: string) => s.replace(/Cờ Lau Loạn Thế/g, 'Thập Nhị Sứ Quân').replace(/colauloanthe\.vn/g, 'anhhungloanthe.com');
// Descriptions with the remake's own numbers (owner's choice): Băng Kiếm costs 50/50/50 in world.toml [[craft]] 25.
const DESC: Record<number, [from: string, to: string]> = {
  292: ['20 Băng Tâm, 30 Kim Thạch, 30 Huyết Thạch', '50 Băng Tâm, 50 Kim Thạch, 50 Huyết Thạch'],
  // Fees are paid in Xu in the remake (no Xu khóa).
  3: ['Xu khóa', 'Xu'],
  4: ['Xu khóa', 'Xu'],
  44: ['Xu khóa', 'Xu'],
};
const describe = (id: number, s: string) => (DESC[id] ? s.replace(...DESC[id]) : s);

const lines = [
  `# Bảng vật phẩm của game (data/items.json, bảng it1 bản ${data.version}) và mẫu chỉ số (it0). Sinh bằng npm run export:items, đừng sửa tay.`,
  '# S <mã chỉ số> <mẫu, # là chỗ của số>',
  '# I <mã> <loại> <icon> <hình trên người> <bit hệ> <cấp mặc> <giới tính> <xếp chồng> <độ bền tối đa> <tên> <mô tả> <số búa để sửa>',
];
for (const [k, v] of Object.entries(data.stats)) lines.push(`S\t${k}\t${clean(v)}`);
for (const it of data.items)
  lines.push(['I', it.id, it.type, it.icon, it.graphic, it.elementBits, LEVEL[it.id] ?? it.level, it.gender, it.stack, it.durability,
    clean(RENAME[it.id] ?? it.name), clean(renameGame(describe(it.id, it.desc))), it.g].join('\t'));
writeFileSync(join(resources, 'ItemCatalog.txt'), lines.join('\n') + '\n');
const textMeta = join(resources, 'ItemCatalog.txt.meta');
if (!existsSync(textMeta))
  writeFileSync(textMeta, `fileFormatVersion: 2\nguid: ${guid('cllt-ItemCatalog-txt')}\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);

const byIcon = new Map<number, string>();
for (const f of readdirSync(icons)) {
  const m = /^i(\d+)\.png$/.exec(f);
  if (m && existsSync(join(icons, f + '.meta'))) byIcon.set(parseInt(m[1]), metaGuid(join(icons, f + '.meta')));
}
const max = Math.max(...byIcon.keys());
const rows: string[] = [];
for (let i = 0; i <= max; i++)
  rows.push(byIcon.has(i) ? `  - {fileID: 21300000, guid: ${byIcon.get(i)}, type: 3}` : '  - {fileID: 0}');
const missing = data.items.filter(it => it.icon >= 0 && !byIcon.has(it.icon)).length;

const asset = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:',
  '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}', '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}',
  '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
  `  m_Script: {fileID: 11500000, guid: ${guid('cllt-ItemArt')}, type: 3}`, '  m_Name: ItemArt', '  m_EditorClassIdentifier: ',
  '  icons:', ...rows, `  catalog: {fileID: 4900000, guid: ${guid('cllt-ItemCatalog-txt')}, type: 3}`, ''].join('\n');
writeFileSync(join(content, 'ItemArt.asset'), asset);
if (!existsSync(join(content, 'ItemArt.asset.meta')))
  writeFileSync(join(content, 'ItemArt.asset.meta'), `fileFormatVersion: 2\nguid: ${guid('cllt-ItemArt-asset')}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
console.log(`ItemCatalog.txt: ${data.items.length} items, ${Object.keys(data.stats).length} stat formats; ItemArt.asset: ${byIcon.size} icons (0…${max}), ${missing} items without icon file`);
