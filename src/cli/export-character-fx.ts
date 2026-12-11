// Write games/Assets/Games/Content/CharacterFxArt.asset: what the Unity rig draws around a map character besides its five layers
// (docs/app/character-sprites.md#tên-và-thẻ, #hiệu-ứng-vũ-khí):
//   - the name font (chelthm, the game's "chelthmsd14") and the 8 tag icons sq_tag_0..7 (com.mh.q.sqh.bB, s2c/1267);
//   - every weapon effect wfx_<meta>.dat of games/Assets/GameAssets/vfx/world with its glow, near, fire, lightning, frost pages;
//   - the +16 flash star: slotfx_glint (com.mh.q.sqh.aj) and the additive shader Games/UI Weapon Star.
//     The .dat files there are still encrypted like on the phone (docs/app/events/13-drops-items.md#giải-mã-asset), so the JSON is
//     decoded here (decodeAsset) and stored minified in the asset.
//   node --experimental-strip-types src/cli/export-character-fx.ts
import { readdirSync, readFileSync, writeFileSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { decodeAsset } from '../protocol/items.ts';

const root = fileURLToPath(new URL('../..', import.meta.url));
const assets = join(root, 'games/Assets/GameAssets');
const resources = join(root, 'games/Assets/Games/Resources');
// Large art sets are downloaded after install (Addressables, games/README.md "Dữ liệu tải sau"); small data stays in Resources.
const content = join(root, 'games/Assets/Games/Content');
const shaders = join(root, 'games/Assets/Games/Runtime/UI/Shaders');
const guid = (name: string) => createHash('md5').update(name).digest('hex');
const metaGuid = (path: string) => /guid: ([0-9a-f]{32})/.exec(readFileSync(path, 'utf8'))![1];
const ref = (fileID: number, path: string) => existsSync(path + '.meta') ? `{fileID: ${fileID}, guid: ${metaGuid(path + '.meta')}, type: 3}` : '{fileID: 0}';
const SPRITE = 21300000, TEXTURE = 2800000, FONT = 12800000, SHADER = 4800000;

const tags: string[] = [];
for (let i = 0; i < 8; i++) tags.push(`  - ${ref(SPRITE, join(assets, `ui/sq_tag_${i}.png`))}`);

const vfx = join(assets, 'vfx/world');
const weapons: string[] = [];
for (const id of readdirSync(vfx).map(f => /^wfx_(\d+)\.dat\.bytes$/.exec(f)?.[1]).filter(Boolean).map(Number).sort((a, b) => a - b)) {
  const page = (name: string) => ref(TEXTURE, join(vfx, `wfx_${id}_${name}.png`));
  weapons.push(`  - id: ${id}`,
    `    json: "${JSON.stringify(JSON.parse(decodeAsset(readFileSync(join(vfx, `wfx_${id}.dat.bytes`))).toString('utf8'))).replace(/\\/g, '\\\\').replace(/"/g, '\\"')}"`,
    `    glow: ${page('glow')}`, `    near: ${page('near')}`,
    `    fire: ${page('fire')}`, `    lightning: ${page('lightning')}`, `    frost: ${page('frost')}`);
}

const asset = ['%YAML 1.1', '%TAG !u! tag:unity3d.com,2011:', '--- !u!114 &11400000', 'MonoBehaviour:',
  '  m_ObjectHideFlags: 0', '  m_CorrespondingSourceObject: {fileID: 0}', '  m_PrefabInstance: {fileID: 0}', '  m_PrefabAsset: {fileID: 0}',
  '  m_GameObject: {fileID: 0}', '  m_Enabled: 1', '  m_EditorHideFlags: 0',
  `  m_Script: {fileID: 11500000, guid: ${guid('cllt-Runtime-CharacterFxArt')}, type: 3}`, '  m_Name: CharacterFxArt', '  m_EditorClassIdentifier: ',
  `  nameFont: ${ref(FONT, join(assets, 'fonts/ttf/chelthm.ttf'))}`,
  '  tags:', ...tags,
  '  weapons:', ...weapons,
  `  glowShader: ${ref(SHADER, join(shaders, 'UiWeaponGlow.shader'))}`,
  `  fxShader: ${ref(SHADER, join(shaders, 'UiWeaponFx.shader'))}`,
  `  glint: ${ref(SPRITE, join(assets, 'unclassified/slotfx_glint.png'))}`,
  `  starShader: ${ref(SHADER, join(shaders, 'UiWeaponStar.shader'))}`,
  `  silhouetteShader: ${ref(SHADER, join(shaders, 'UiSilhouette.shader'))}`, ''].join('\n');
writeFileSync(join(content, 'CharacterFxArt.asset'), asset);
if (!existsSync(join(content, 'CharacterFxArt.asset.meta')))
  writeFileSync(join(content, 'CharacterFxArt.asset.meta'), `fileFormatVersion: 2\nguid: ${guid('cllt-CharacterFxArt-asset')}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
console.log(`CharacterFxArt.asset: ${tags.length} tag icons, ${weapons.length / 7} weapon effects`);
