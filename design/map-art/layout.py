"""Ghép layout map mới từ cột của map gốc (.bin CLMP). Xem docs/remake/map-art.md."""
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
import struct
R=str(ROOT/'game-server/data/maps')+'/'
def load(m):
    b=open(R+m+'.bin','rb').read(); ts,far,near,rows,cols=struct.unpack_from('>HHHHH',b,5); n=rows*cols
    L=[b[15+k*n:15+(k+1)*n] for k in range(3)]
    grid=[[ [L[k][r*cols+c] for r in range(rows)] for k in range(3)] for c in range(cols)]  # grid[c][k][r]
    return dict(ts=ts,far=far,near=near,rows=rows,cols=cols,cols_=grid)
def pad_top(m,extra):
    for col in m['cols_']:
        for k in range(3): col[k]=[col[k][0]]*extra+col[k]
    m['rows']+=extra; return m
def same(a,i,b,j,w=3):
    return all(0<=i+d<len(a) and 0<=j+d<len(b) and a[i+d]==b[j+d] for d in range(-w//2+1,w//2+1))
def seams(A,B,w=3):
    a,b=A['cols_'],B['cols_']; return [(i,j) for i in range(len(a)) for j in range(len(b)) if same(a,i,b,j,w)]
def save(path,ts,far,near,cols_):
    rows=len(cols_[0][0]); cols=len(cols_)
    out=b'CLMP\x01'+struct.pack('>HHHHH',ts,far,near,rows,cols)
    for k in range(3): out+=bytes(cols_[c][k][r] for r in range(rows) for c in range(cols))
    open(path,'wb').write(out); return rows,cols
def adjacency(maps):
    H=set()
    for m in maps:
        g=m['cols_']
        for c in range(len(g)-1):
            for r in range(m['rows']): H.add(tuple((g[c][k][r],g[c+1][k][r]) for k in range(3)))
    return H
def compat(A,i,B,j,H):
    # A col i-1 left of B col j
    a,b=A['cols_'][i-1],B['cols_'][j]
    return all(tuple((a[k][r],b[k][r]) for k in range(3)) in H for r in range(A['rows']))
def adj2(maps):
    H=set()
    for m in maps:
        g=m['cols_']
        for c in range(len(g)-1):
            for r in range(m['rows']): H.add((g[c][0][r],g[c+1][0][r],g[c][1][r],g[c+1][1][r]))
    return H
def compat2(A,i,B,j,H):
    a,b=A['cols_'][i-1],B['cols_'][j]
    return all((a[0][r],b[0][r],a[1][r],b[1][r]) in H for r in range(A['rows']))
def build(parts):
    cols=[]
    for m,a,b in parts: cols+=m['cols_'][a:b]
    return cols

from collections import Counter,defaultdict
def cell(m,c,r): g=m['cols_'][c]; return (g[0][r],g[1][r])
def learn(maps):
    H,V=set(),set(); ex=defaultdict(Counter)
    for m in maps:
        R,C=m['rows'],m['cols']
        for c in range(C):
            for r in range(R):
                x=cell(m,c,r); ex[x][m['cols_'][c][2][r]]+=1
                if c+1<C: H.add((x,cell(m,c+1,r)))
                if r+1<R: V.add((x,cell(m,c,r+1)))
    return H,V,{k:v.most_common(1)[0][0] for k,v in ex.items()}
def bridge(L,Rt,H,V,cells,n):
    """n cột nối giữa cột trái L và cột phải Rt (list cell theo hàng). Trả list cột hoặc None."""
    R=len(L)
    if n==0: return [] if all((L[r],Rt[r]) in H for r in range(R)) else None
    # n==1: DP dọc
    if n==1:
        cand=[[x for x in cells if (L[r],x) in H and (x,Rt[r]) in H] for r in range(R)]
        if any(not c for c in cand): return None
        # DP: best[r][x] = prev, ưu tiên ô rỗng (0,0)
        prev=[{x:None for x in cand[0]}]
        for r in range(1,R):
            cur={}
            for x in cand[r]:
                for p in prev[-1]:
                    if (p,x) in V: cur[x]=p; break
            if not cur: return None
            prev.append(cur)
        x=next(iter(prev[-1])); col=[x]
        for r in range(R-1,0,-1): x=prev[r][x]; col.append(x)
        return [col[::-1]]
    # n==2: thử cột giữa = ô có trong cand trái
    return None

import struct
def bridge1(L,Rt,H,V,EX):
    R=len(L); cells=list(EX)
    cand=[]
    for r in range(R):
        c=[x for x in cells if (L[r],x) in H and (x,Rt[r]) in H]
        c.sort(key=lambda x:(x not in (L[r],Rt[r]), x!=(0,0)))
        if not c: return None
        cand.append(c)
    prev=[{x:None for x in cand[0]}]
    for r in range(1,R):
        cur={}
        for x in cand[r]:
            for p in prev[-1]:
                if (p,x) in V: cur[x]=p; break
        if not cur: return None
        prev.append(cur)
    x=next(iter(prev[-1])); col=[x]
    for r in range(R-1,0,-1): x=prev[r][x]; col.append(x)
    col=col[::-1]
    return [[c[0] for c in col],[c[1] for c in col],[EX[c] for c in col]]
