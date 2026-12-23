# Usage: game.py scenario.txt  -> per-tick trace of the game's hero controller (sqcf.a(sqfk,sqt) @0x8da148)
from hero_world import *
import sys
lines=open(sys.argv[1]).read().splitlines()
grid=lines[0].split('|')
st=lines[1].split()
left,top,state,ticks=int(float(st[0])),int(float(st[1])),int(st[2]),int(st[3])
w=World(grid)
e=w.e
d=e.arr('[I',[0]*300); e.statics['com.mh.sqfr.d']=e.h(d)
w.hero(left,top,state,i=13, a=16, k={'L':4,'R':8,'U':1,'D':2}.get(st[4] if len(st)>4 else 'R',8))
if state==6: w.lp.f['l']=1
acts=[l.split() for l in lines[2:] if l.strip()]
def keys(): return w.cf.f['e'].arr
def via_feed(code, down):
    # stick path: sqla.e/f -> sqir.a / e_ -> sqcf.a(code,code,lp) / sqcf.c(code)
    if down:
        if d.arr[code]!=0: return
        d.arr[code]=3
        e.log=[]; e.call(0x9407cc, w.cf, code, code, w.lp)
    else:
        if d.arr[code]<2: return
        d.arr[code]=0
        e.log=[]; e.call(0x9415bc, w.cf, code)
    errs=[l for l in e.log if 'STOP' in l or 'UCERR' in l]
    if errs: print('   ERR', errs[:2])
for t in range(ticks):
    for a in acts:
        if int(a[0])!=t: continue
        if a[1]=='down': via_feed(int(a[2]), True)
        elif a[1]=='up': via_feed(int(a[2]), False)
        elif a[1]=='attack':
            via_feed(95, True); via_feed(95, False)
    import time as _t; _t0=_t.time(); log=w.tick(); _dt=_t.time()-_t0
    errs=[l for l in log if 'STOP' in l or 'UCERR' in l]
    s=w.state()
    m=w.lp.f['m'].f
    k=keys()
    kk=w.cf.f['k'].f; _d=w.lp.f['d']; _d=_d if not isinstance(_d,int) else e.o(_d); an=_d.f if _d is not None else {}
    print(f"{t} st={s['j']} x={m['a']} y={m['b']} keys=[{k[0]},{k[1]},{k[2]},{k[3]}] k4={k[4]} jb={s['jb']} ab={s['ab']} l={w.lp.f.get('l')} dir={w.lp.f.get('k')} X={w.lp.f.get('X')} slots={kk.get('a')},{kk.get('b')} cf.f={w.cf.f.get('f')} cf.g={w.cf.f.get('g')} anim={an.get('o')} dt={_dt:.1f}" + (' ERR '+str(errs[:2]) if errs else ''))
    if '-v' in sys.argv and t==int(sys.argv[-1]):
        for l in log:
            if 'sqjp' in l or 'sqk.' in l or 'static.com.mh.b' in l or 'native' in l: continue
            print('     ', l)
