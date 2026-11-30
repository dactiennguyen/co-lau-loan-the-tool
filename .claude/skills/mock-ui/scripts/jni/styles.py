import re,sys
FONTS={'l':'azuki24','m':'azukibd24','K':'barmeneb18','q':'chelthm14','r':'chelthm16','s':'chelthm18','o':'chelthmsd12','p':'chelthmsd14','n':'azukibd16','t':'chelthmbd14','u':'chelthmbrown14','w':'chelthmbd16','x':'chelthmbd18','y':'regular14','I':'regular16','J':'regular18'}
COL={'a':'666666','n':'416cae','p':'0b1b59','r':'fe0000','s':'ff7f00','t':'165526','u':'b4cce0','v':'000000bf','w':'0f7a24','x':'1565c0','y':'8e24aa'}
cur={}; lastfont=None; lastcol=None; lastany=None
for l in open(sys.argv[1]):
    m=re.search(r"GetStaticObjectField id<\('StaticField', '(\w+)', 'L([\w/]+);'\)>",l)
    if m:
        n,t=m.groups()
        if t=='com/a/sqd': lastfont=FONTS.get(n,'sqey.'+n)
        elif t.endswith('Color'): lastcol=('sqb.%s=%s'%(n,COL[n])) if n in COL else n
        else: lastany=t.split('/')[-1]+'.'+n
        continue
    m=re.search(r"SetObjectField id<\('Field', '(\w+)', 'L([\w/]+);'\)> (\S+)",l)
    if m:
        f,t,v=m.groups()
        if 'BitmapFont' in t: cur[f]=lastfont
        elif t.endswith('Color'): cur[f]=lastcol
        else: cur[f]=lastany
        continue
    m=re.search(r"SetFloatField id<\('Field', '(\w+)'",l)
    if m: cur[m.group(1)]='float'; continue
    m=re.search(r"'add', '\(Ljava/lang/String;Ljava/lang/Object;\)V'\)> x3=cs\[\d+\]=('[^']*')",l)
    if m:
        print(m.group(1), {k:v for k,v in cur.items() if 'ont' in k or 'olor' in k or 'Color' in k}); cur={}
