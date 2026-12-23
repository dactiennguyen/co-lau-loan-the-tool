#!/usr/bin/env python3
"""strref.py: map pool string offsets (pool base 0x3a1b300) to the native methods that load them.
  strref.py index            -> writes strref.json {pooloffset: [addr,...]} for every add-imm pair / movz(+movk) value
  strref.py str TEXT...      -> for each text: file offset, pool offset, methods that load it
  strref.py cls PATTERN      -> every pool string loaded by functions matching PATTERN, in address order
"""
import sys, struct, json, re, bisect, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import native
SO=os.environ.get('SO') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../../../captures/apk-1.1.2-vc9/lib/libgdx-flashds.so')
BASE=0x3a1b300
D=os.path.dirname(os.path.abspath(__file__))
data=open(SO,'rb').read()
POOLEND=len(data)
def sat(o):
    e=data.find(b'\0',o); 
    try: return data[o:e].decode('utf-8')
    except: return None
def index():
    ws=struct.unpack_from('<%dI'%(len(data)//4), data, 0)
    refs={}
    n=len(ws)
    for i,w in enumerate(ws):
        # ADD (imm) 64-bit with lsl 12
        if (w>>23)==0x122 and (w>>22)&1:
            hi=(w>>10)&0xfff; rd=w&31
            for w2 in ws[i+1:i+4]:
                if (w2>>23)==0x122 and not (w2>>22)&1 and ((w2>>5)&31)==rd:
                    v=(hi<<12)|((w2>>10)&0xfff); refs.setdefault(v,[]).append(i*4); break
        # MOVZ (+MOVK)
        if (w & 0x7FE00000)==0x52800000 and ((w>>21)&3)==0:
            rd=w&31; v=(w>>5)&0xffff
            for w2 in ws[i+1:i+4]:
                if (w2 & 0x7FE00000)==0x72A00000 and (w2&31)==rd: v|=((w2>>5)&0xffff)<<16; break
            refs.setdefault(v,[]).append(i*4)
        # ADD imm without shift (small offsets)
        elif (w>>23)==0x122 and not (w>>22)&1:
            v=(w>>10)&0xfff
            if v>=0x40: refs.setdefault(-v,[]).append(i*4)
    json.dump({str(k):v for k,v in refs.items() if k>0 and BASE+k<POOLEND}, open(D+'/strref.json','w'))
def load():
    return {int(k):v for k,v in json.load(open(D+'/strref.json')).items()}
cmd=sys.argv[1]
if cmd=='index': index(); sys.exit()
refs=load(); syms=native.symbols(SO); addrs=[s[0] for s in syms]
if cmd=='str':
    for t in sys.argv[2:]:
        b=t.encode(); i=data.find(b'\0'+b+b'\0')
        while i!=-1:
            o=i+1-BASE
            print(repr(t), hex(i+1), o, [native.owner(syms,addrs,a) for a in refs.get(o,[])][:8])
            i=data.find(b'\0'+b+b'\0', i+1)
elif cmd=='cls':
    rx=re.compile(sys.argv[2])
    rev={}
    for o,al in refs.items():
        for a in al: rev[a]=o
    for v0,size,name in syms:
        if not size or not rx.search(name): continue
        print('==', native.java_name(name), hex(v0))
        for a in sorted(x for x in rev if v0<=x<v0+size):
            o=rev[a]; s=sat(BASE+o) if data[BASE+o-1]==0 else None
            if s and len(s)>0 and not re.match(r'^[\(\[L].*[;\)VZIJFBSCD]$|^special_clinit|^com/|^java/', s): print('  ', hex(a), o, repr(s[:90]))
if cmd=='table':
    # table PATTERN: for register_methods of matching classes, list (got slot, index) -> string
    rx=re.compile(sys.argv[2])
    rev={}
    for o,al in refs.items():
        for a in al: rev[a]=o
    for v0,size,name in syms:
        if not size or not rx.search(name) or 'register_methods' not in name: continue
        print('==', name[:90])
        ws=struct.unpack_from('<%dI'%(size//4), data, v0)
        for a in sorted(x for x in rev if v0<=x<v0+size):
            o=rev[a]; s=sat(BASE+o) if data[BASE+o-1]==0 else None
            if not s: continue
            k=(a-v0)//4; got=None; idx=None
            for j in range(k, min(k+40, len(ws))):
                w=ws[j]
                if (w & 0xFFC00000)==0xF9400000:  # LDR x, [x, imm]
                    got=((w>>10)&0xfff)*8; gr=w&31
                elif (w & 0xFFC00000)==0xF9000000 and (w&31)==0 and got is not None and ((w>>5)&31)==gr:
                    idx=((w>>10)&0xfff)*8; break
            print('   got=%s idx=%s (%s) %r'%(hex(got) if got else None, hex(idx) if idx is not None else None, idx//8 if idx is not None else '-', s[:80]))
if cmd=='colors':
    rx=re.compile(sys.argv[2])
    rev={}
    for o,al in refs.items():
        for a in al: rev[a]=o
    NAMES=set('WHITE BLACK CLEAR GRAY LIGHT_GRAY DARK_GRAY SLATE BLUE NAVY ROYAL SKY CYAN TEAL GREEN CHARTREUSE LIME FOREST OLIVE YELLOW GOLD GOLDENROD ORANGE BROWN TAN FIREBRICK RED SCARLET CORAL SALMON PINK MAGENTA PURPLE VIOLET MAROON'.split())
    FONTS=dict(l='azuki24',m='azukibd24',K='barmeneb18',q='chelthm14',r='chelthm16',s='chelthm18',o='chelthmsd12',p='chelthmsd14',n='azukibd16',t='chelthmbd14',u='chelthmbrown14',w='chelthmbd16',x='chelthmbd18',y='regular14',I='regular16',J='regular18',z='rocket24red',A='rocket24black',B='rocket24purple',C='rocket24green',D='rocket24orange',E='rocket24gold',F='rocket24blue',G='azuki18red',H='azuki18black')
    for v0,size,name in syms:
        if not size or not rx.search(name): continue
        items=[]; seq=[]
        ws=struct.unpack_from('<%dI'%(size//4), data, v0)
        for i,w in enumerate(ws):
            a=v0+i*4
            if a in rev:
                o=rev[a]; st=sat(BASE+o) if data[BASE+o-1]==0 else None
                if st is None: continue
                seq.append((i,st))
                if st in NAMES or re.fullmatch(r'#?[0-9a-fA-F]{6}([0-9a-fA-F]{2})?',st) or st.startswith('lb-') or '[#' in st: items.append(st)
                if st in ('Lcom/a/sqd;','Lcom/badlogic/gdx/graphics/Color;') and len(seq)>=2:
                    prev=seq[-2][1]
                    if re.fullmatch(r'[A-Za-z]{1,2}',prev):
                        items.append(('FONT:'+FONTS.get(prev,prev)) if st=='Lcom/a/sqd;' else 'COLOR.'+prev)
                if st=='Lcom/tlgdx/twelvelord/sqb;' : items.append('PALCLS')
            v=None
            if (w & 0x7FE00000)==0x52800000 and ((w>>21)&3)==0:
                rd=w&31; lo=(w>>5)&0xffff
                for w2 in ws[i+1:i+4]:
                    if (w2 & 0x7FE00000)==0x72A00000 and (w2&31)==rd: v=(((w2>>5)&0xffff)<<16)|lo; break
            elif (w & 0x7FE00000)==0x52800000 and ((w>>21)&3)==1:
                v=((w>>5)&0xffff)<<16
            if v is not None:
                f=struct.unpack('<f',struct.pack('<I',v))[0]
                if 0.01<f<=1.0 and v!=0x3f800000: items.append(f'f{f:.4f}({f*255:.1f})')
                elif v>0xffffff and (v&0xff)==0xff and not (0.0<f<100): items.append(f'rgba:{v:08x}')
        if items: print(native.java_name(name), hex(v0), ' '.join(items))
if cmd=='fconst':
    # fconst PATTERN: floats loaded via adrp + ldr s/d/q, and fmov s,w after mov
    rx=re.compile(sys.argv[2])
    import collections
    # map file offset -> vaddr assumed identity for .text/.rodata in this lib (check)
    for v0,size,name in syms:
        if not size or not rx.search(name): continue
        ws=struct.unpack_from('<%dI'%(size//4), data, v0)
        adrp={}
        found=[]
        for i,w in enumerate(ws):
            a=v0+i*4
            if (w & 0x9F000000)==0x90000000:
                rd=w&31; immlo=(w>>29)&3; immhi=(w>>5)&0x7ffff
                imm=((immhi<<2)|immlo)
                if imm & (1<<20): imm-= (1<<21)
                adrp[rd]=(a & ~0xfff) + (imm<<12)
            elif (w & 0xFFC00000)==0xBD400000:  # ldr s
                rn=(w>>5)&31; off=((w>>10)&0xfff)*4
                if rn in adrp:
                    ad=adrp[rn]+off
                    if 0<ad<len(data)-4:
                        f=struct.unpack_from('<f',data,ad)[0]; found.append(f'{f:.4f}')
            elif (w & 0xFFC00000)==0x3DC00000:  # ldr q
                rn=(w>>5)&31; off=((w>>10)&0xfff)*16
                if rn in adrp:
                    ad=adrp[rn]+off
                    if 0<ad<len(data)-16:
                        fs=struct.unpack_from('<4f',data,ad); found.append('['+','.join(f'{x:.3f}' for x in fs)+']')
            elif (w & 0xFFC00000)==0xFD400000:  # ldr d
                rn=(w>>5)&31; off=((w>>10)&0xfff)*8
                if rn in adrp:
                    ad=adrp[rn]+off
                    if 0<ad<len(data)-8:
                        fs=struct.unpack_from('<2f',data,ad); found.append('('+','.join(f'{x:.3f}' for x in fs)+')')
        if found: print(native.java_name(name), hex(v0), ' '.join(found)[:600])
if cmd=='ints':
    rx=re.compile(sys.argv[2])
    for v0,size,name in syms:
        if not size or not rx.search(name): continue
        vals=[]
        for addr,v,rd in native.loads(struct.unpack_from('<%dI'%(size//4), data, v0), v0):
            if 0x10000 <= v <= 0xffffff or (v>0xffffff and (v&0xff)==0xff and v < 0xffffffff): vals.append(f'{v:06x}')
        if vals: print(native.java_name(name), hex(v0), ' '.join(vals)[:500])
if cmd=='rgb':
    rx=re.compile(sys.argv[2])
    rev={}
    for o,al in refs.items():
        for a in al: rev[a]=o
    for v0,size,name in syms:
        if not size or not rx.search(name): continue
        ws=struct.unpack_from('<%dI'%(size//4), data, v0)
        cols=[]
        def movimm(w):
            if (w & 0xFFE00000)==0x52800000: return w&31,(w>>5)&0xffff
            return None
        for i in range(len(ws)):
            a=v0+i*4
            if a not in rev: continue
            o=rev[a]; st=sat(BASE+o) if data[BASE+o-1]==0 else None
            if not st or not re.fullmatch(r'\((I{3,4})\)Lcom/badlogic/gdx/graphics/Color;',st): continue
            # look back for mov w8/w9 and forward for mov w4 (and w5 alpha)
            regs={}
            for j in range(i-1,max(0,i-120),-1):
                m=movimm(ws[j])
                if m and m[0] in (8,9) and m[0] not in regs: regs[m[0]]=m[1]
                if 8 in regs and 9 in regs: break
            for j in range(i+1,min(len(ws),i+40)):
                m=movimm(ws[j])
                if m and m[0] in (4,5) and m[0] not in regs: regs[m[0]]=m[1]
                if 4 in regs: break
            r,g,b=regs.get(8),regs.get(4),regs.get(9)
            cols.append(('%02x%02x%02x'%(r,g,b)) if None not in (r,g,b) and max(r,g,b)<256 else f'?{regs}')
        if cols: print(native.java_name(name), hex(v0), ' '.join(cols))
