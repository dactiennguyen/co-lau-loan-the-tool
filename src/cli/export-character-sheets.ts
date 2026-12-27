// Write games/Assets/Games/Content/CharacterSheets.asset: every character sheet of games/Assets/GameAssets/characters that
// has a version-3 .meta (N.png + (N+99).meta.bytes, optional recolour mask mN.png), so the Unity CharacterRig can load any
// equipped character by sheet number (docs/app/character-sprites.md#mặc-đồ).
//   npm run export:characters
// Version-1 event sheets (one picture per motion) are left out: the rig falls back to the slot's default, as the game does
// when a sheet does not load.
import { readdirSync, readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../..', import.meta.url));
const dir = join(root, 'games/Assets/GameAssets/characters');
const resources = join(root, 'games/Assets/Games/Resources');
// Large art sets are downloaded after install (Addressables, games/README.md "Dữ liệu tải sau"); small data stays in Resources.
const content = join(root, 'games/Assets/Games/Content');
const guid = (name: string) => createHash('md5').update(name).digest('hex');
const metaGuid = (path: string) => /guid: ([0-9a-f]{32})/.exec(readFileSync(path, 'utf8'))![1];
/** Games/UI Recolor (games/Assets/Games/Runtime/UI/Shaders), as CharacterCreateArt.asset references it. */
const RECOLOR = '53e01c10870f49fab536947d2c3fb8be';

/**
 * Sheets kept out until an item uses them: every listed sheet is loaded with the asset and the RGBA32 ones stay in memory
 * (iOS), so art made ahead of its item only costs memory. Add the sheet number here until its item ships.
 */
const NOT_YET = new Set<number>([]); // tấm cải trang đã vẽ mà chưa có món (27/12: 141000, 141100 đã thành món 913, 914)

const rows: string[] = [];
let skipped = 0, waiting = 0;
for (const id of readdirSync(dir).filter(f => /^\d+\.png$/.test(f)).map(f => parseInt(f)).sort((a, b) => a - b)) {
  const meta = join(dir, `${id + 99}.meta.bytes`);
  if (!existsSync(meta)) continue;
  if (readFileSync(meta)[0] !== 3) { skipped++; continue; }
  if (NOT_YET.has(id)) { waiting++; continue; }
  const mask = join(dir, `m${id}.png`);
  rows.push(`  - id: ${id}`,
    `    image: {fileID: 21300000, guid: ${metaGuid(join(dir, `${id}.png.meta`))}, type: 3}`,
    `    meta: {fileID: 4900000, guid: ${metaGuid(meta + '.meta')}, type: 3}`,
    `    mask: ${existsSync(mask) ? `{fileID: 2800000, guid: ${metaGuid(mask + '.meta')}, type: 3}` : '{fileID: 0}'}`);
}

const asset = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:',
  '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}', '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}',
  '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
  `  m_Script: {fileID: 11500000, guid: ${guid('cllt-CharacterSheets')}, type: 3}`, '  m_Name: CharacterSheets', '  m_EditorClassIdentifier: ',
  '  sheets:', ...rows, `  recolor: {fileID: 4800000, guid: ${RECOLOR}, type: 3}`, ''].join('\n');
writeFileSync(join(content, 'CharacterSheets.asset'), asset);
if (!existsSync(join(content, 'CharacterSheets.asset.meta')))
  writeFileSync(join(content, 'CharacterSheets.asset.meta'), `fileFormatVersion: 2\nguid: ${guid('cllt-CharacterSheets-asset')}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
console.log(`CharacterSheets.asset: ${rows.length / 4} sheets (${skipped} version-1 event sheets, ${waiting} sheets without an item yet left out)`);
