"""Tileset 18/19 và nền 10057–10060 cho M16 Thiên Môn, M17 Mẫu Sơn: đổi màu theo vùng từ art gốc (như gốc làm 14→15→16).
Chạy: python3 design/map-art/recolor_m16_m17.py  → design/map-art/out/"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from recolor import recolor
ROOT = Path(__file__).resolve().parents[2]
G = ROOT / "games/Assets/GameAssets/maps"
OUT = Path(__file__).parent / "out"
OUT.mkdir(exist_ok=True)

# ---- M16 Thiên Môn: tileset 4 -> 18 (ô 96 px: (cột0, hàng0, cột1, hàng1))
TEMPLE=[(3,9,7,10),(0,10,7,12)]
HUT=[(2,8,7,9),(0,9,3,10)]
WOODHOUSE=[(5,7,7,8),(0,8,2,9)]
PINK=[(0,6,5,8)]
STONE=[(0,0,7,4)]
LADDER=[(3,0,6,1)]
GOLD_ROOF=('tint',43,0.85,0.45,1.12,0.06)
RED=('rot',-16,1.45,0.95,0.0)
rules=[
 (TEMPLE,42,110,lambda h,s,v:s>0.18,GOLD_ROOF),
 (TEMPLE,10,40,lambda h,s,v:s<0.5,('rot',5,0.35,1.05,0.1)),
 (HUT,22,55,lambda h,s,v:v>0.55,('rot',12,1.2,1.0,0.04)),
 (HUT,0,40,None,RED),
 (WOODHOUSE,0,50,lambda h,s,v:s>0.2,RED),
 (WOODHOUSE,0,50,None,('rot',8,0.5,1.04,0.07)),
 (PINK,50,100,lambda h,s,v:s>0.2,('rot',-45,0.9,0.85,0)),
 (PINK,355,40,None,('tint',350,0.45,0.0,1.05,0.14)),
 (LADDER,0,45,None,RED),
 (STONE,None,None,lambda h,s,v:s<0.4,('tint',268,0.45,0.07,1.22,0.02)),
 (None,48,145,lambda h,s,v:s>0.2,('rot',50,0.8,1.0,0.04)),
]
recolor(G/'4.png',rules,OUT/'18.png')

EARTH=[(0,0,8,4),(0,12,2,13),(6,3,8,4)]
ROPE=[(0,6,5,7)]
FLOWERS=[(0,4,5,6)]
TENT=[(0,7,3,10)]
TENT2=[(3,9,4,10)]
SLATE=('rot',178,0.36,0.88,0.0)   # 14->15 style: brown earth -> blue-grey slate
rules=[
 (EARTH,0,48,None,SLATE),
 (ROPE,0,48,lambda h,s,v:(v<0.68 and s<0.82) or s<0.6,SLATE),
 (FLOWERS,340,40,lambda h,s,v:s>0.3,('rot',-28,0.85,1.0,0.06)),
 (TENT,30,60,lambda h,s,v:s>0.55 and v>0.6,('rot',0,1,1,0)),   # gold beads stay
 (TENT,330,40,None,('tint',228,1.0,0.38,0.62,0.0)),
 (TENT,42,200,lambda h,s,v:s<0.4,('tint',352,0.6,0.5,0.72,0.0)),           # pale trim -> red trim
 (TENT2,330,30,lambda h,s,v:s<0.45,('tint',228,1.0,0.38,0.62,0.0)),
]
recolor(G/'3.png',rules,OUT/'19.png')

# M16 Thien Mon: golden haze -> rose dawn; beige rocks -> lavender white; grass -> jade (same as tiles 18)
recolor(G/'10040.png',[(None,15,70,None,('rot',-24,0.55,1.03,0.05))],OUT/'10057.png')
recolor(G/'10039.png',[
 (None,48,145,lambda h,s,v:s>0.2,('rot',50,0.8,1.0,0.04)),
 (None,0,48,lambda h,s,v:s>0.08,('tint',265,0.22,0.04,1.08,0.06)),
],OUT/'10058.png')
# M17 Mau Son: turquoise sky -> misty blue-grey; beige cliffs -> slate (same as tiles 19)
recolor(G/'10042.png',[(None,150,220,None,('rot',18,0.42,0.96,0.0))],OUT/'10059.png')
recolor(G/'10041.png',[
 (None,0,48,lambda h,s,v:s>0.08,('rot',178,0.4,0.9,0.0)),
 (None,150,220,None,('rot',18,0.42,0.96,0.0)),
],OUT/'10060.png')
