"""Dựng M16.bin, M17.bin vào design/map-art/out/. Chạy: python3 design/map-art/build_layouts.py"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from layout import *
OUT = Path(__file__).parent / "out"
OUT.mkdir(exist_ok=True)
# M16: M13[:84] + M8[38:109] + M13[133:]
m8,m13=load('M8'),load('M13'); H=adj2([m8,m13])
assert compat2(m13,84,m8,38,H) and compat2(m8,109,m13,133,H)
cols=m13['cols_'][:84]+m8['cols_'][38:109]+m13['cols_'][133:]
print('M16',save(str(OUT/'M16.bin'),18,10057,10058,cols))
# M17: M12[:21] | cầu | M9[24:109] | cầu | M12[73:]
m9=pad_top(load('M9'),5); m12=load('M12'); H,V,EX=learn([m9,m12])
def seam(A,i,B,j):
    L=[cell(A,i-1,r) for r in range(A['rows'])]; Rt=[cell(B,j,r) for r in range(B['rows'])]
    b=bridge1(L,Rt,H,V,EX); assert b,(i,j); return b
cols=m12['cols_'][:21]+[seam(m12,21,m9,24)]+m9['cols_'][24:109]+[seam(m9,109,m12,73)]+m12['cols_'][73:]
print('M17',save(str(OUT/'M17.bin'),19,10059,10060,cols))
