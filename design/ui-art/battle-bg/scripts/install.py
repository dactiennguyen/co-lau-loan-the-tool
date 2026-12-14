"""Đưa nền trận vào game: final/<cảnh>{,_doc}.png -> games/Assets/GameAssets/battle/scenes/*.jpg + .meta, Content/BattleScene*.asset, mục
trong nhóm Addressables GameArt. Chạy lại được: GUID tính từ tên nên không đổi."""
import hashlib, re
from pathlib import Path
from PIL import Image
W = Path(__file__).resolve().parents[1]; R = W.parents[2]/'games/Assets'
SCENES = dict(langque='Village', cophong='Coast', honggiang='River', damngoc='Lagoon', nguyetdam='MoonLake', nuibay='CloudPeaks', thacnuoc='Waterfall',
    cuuphong='NinePeaks', huyenho='DarkLake', doanhtrai='Camp', sontrai='Stronghold', thienmon='HeavenGate', mauson='Highlands', tuyetlinh='Snow', hoadiemson='Volcano', luyennguc='Hell',
    luyennguc5='HellFire', luyennguc6='HellJade', bachho='TigerLair', dautruong_moi='Arena')
guid = lambda s: hashlib.md5(('ahlt-battle-scene/'+s).encode()).hexdigest()
def put(p, t): p.parent.mkdir(parents=True, exist_ok=True); p.write_text(t)
folder = lambda g: f'fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
A = R/'GameAssets/battle/scenes'; A.mkdir(parents=True, exist_ok=True)
put(R/'GameAssets/battle.meta', folder(guid('battle'))); put(R/'GameAssets/battle/scenes.meta', folder(guid('scenes')))
tpl = (A/'Village.jpg.meta').read_text()
put(R/'Games/Runtime/UI/Specs/BattleSceneSpec.cs.meta', (R/'Games/Runtime/UI/Screens/Battle/BattleArt.cs.meta').read_text().replace('c37774775ca14ea3a650552286af8c83', guid('Spec.cs')))
put(R/'Games/Runtime/UI/Screens/Battle/BattleSceneArt.cs.meta', (R/'Games/Runtime/UI/Screens/Battle/BattleArt.cs.meta').read_text().replace('c37774775ca14ea3a650552286af8c83', guid('Art.cs')))
entries = {}
for src, name in SCENES.items():
    ids = []
    for suf, size in (('', (2148, 1200)), ('_doc', (1024, 1024))):
        f = A/f"{name}{'_v' if suf else ''}.jpg"; g = guid(f.name); ids.append(g); png = W/'final'/f'{src}{suf}.png'
        if png.exists(): # không có ảnh mới thì giữ jpg đang có
            im = Image.open(png).convert('RGB'); assert im.size == size, (src, im.size)
            im.save(f, quality=93, subsampling=0, optimize=True)
        assert f.exists(), f
        t = re.sub(r'^guid: .*', 'guid: '+g, tpl, flags=re.M); t = re.sub(r'spriteID: \w+', 'spriteID: '+guid(f.name+'#sprite')[:16]+'0800000000000000', t); put(Path(str(f)+'.meta'), t)
    key = 'BattleScene'+name; a = R/'Games/Content'/f'{key}.asset'; g = guid(key); entries[g] = key
    put(a, f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {guid('Art.cs')}, type: 3}}
  m_Name: {key}
  m_EditorClassIdentifier: 
  wide: {{fileID: 21300000, guid: {ids[0]}, type: 3}}
  tall: {{fileID: 21300000, guid: {ids[1]}, type: 3}}
''')
    put(Path(str(a)+'.meta'), (R/'Games/Content/MapArt.asset.meta').read_text().replace('6f1fae0852566557b247825c53048cee', g))
G = R/'AddressableAssetsData/AssetGroups/GameArt.asset'; t = G.read_text()
head, rest = t.split('  m_SerializeEntries:\n'); i = rest.index('\n  m_ReadOnly: 0\n')+1; body, tail = rest[:i], rest[i:]
old = {re.search(r'm_GUID: (\w+)', b)[1]: b for b in re.split(r'(?=  - m_GUID: )', body) if b.strip()}
for g, key in entries.items():
    old[g] = f'  - m_GUID: {g}\n    m_Address: {key}\n    m_ReadOnly: 0\n    m_SerializedLabels:\n    - game\n    FlaggedDuringContentUpdateRestriction: 0\n'
G.write_text(head+'  m_SerializeEntries:\n'+''.join(old[k] for k in sorted(old))+tail)
print(len(entries), 'cảnh,', sum(f.stat().st_size for f in A.glob('*.jpg'))//1024//1024, 'MB jpg')
