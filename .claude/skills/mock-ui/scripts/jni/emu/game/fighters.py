"""Lunge harness (02/12): real arm64 of sqeb/sqed/sqa/sqci/sqfa/sqfk/sqll under the patched unicorn JNI emulator
(captures/evidence-loi/H.py: args 9+ on the stack, private-field collisions, nonvirtual dispatch).
Java-only constructors (sqci, sqeb, sqed, sqa, sqll) are replayed in Python line by line from jadx 1.1.2;
every native they call runs natively. Data loaders (sqbr.a(sqcc,I,...) -> sqbt, .meta reader) are stubbed with the
.meta values (frame 168 x 162, docs/app/character-sprites.md) and tier sqk.b() = 2."""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import emux as H
H.EmuX.COLLIDE = {'a', 'b', 'c', 'd', 's', 't', 'u'}
TIER = 2

def F(o, k):
    for key in [k] + ['com.mh.%s.%s' % (c, k) for c in ('sqeb', 'sqed', 'sqa', 'sqci', 'sqfa', 'sqfk')]:
        if key in o.f: return o.f[key]
    return None

def make(quiet=True):
    e = H.make(quiet=quiet); H.common_natives(e)
    e.maxdepth = 30
    H.call(e, 0x96add8, 'com.mh.sqci', 'com.mh.sqci', static=True)   # sqci clinit: tick tables a..f
    H.call(e, 0xc7e4e8, 'com.mh.sqfp', 'com.mh.sqfp', static=True)   # sqfp clinit: sound names
    # overloads native_for cannot tell apart (same arg kinds)
    for cls in ('com.mh.sqeb', 'com.mh.sqa'):
        H.force(e, cls + '.b(I)V', 0xb499a4)
        H.force(e, cls + '.b(Z)V', 0xb48754)
    for cls in ('com.mh.sqci', 'com.mh.sqfa', 'com.mh.sqlc'):
        H.force(e, cls + '.a([[I)V', 0xc2df84)      # sqfa.a19 sets m
        H.force(e, cls + '.a([[B)V', 0xc2e2c0)
    H.force(e, 'com.mh.sqed.b(I)V', 0xb6dac4)
    H.force(e, 'com.mh.sqed.b(Z)V', 0xb87e64)
    for cls in ('com.mh.sqeb', 'com.mh.sqed', 'com.mh.sqa'):
        H.force(e, cls + '.a(I)V', 0x6d58fc)
        H.force(e, cls + '.a(Z)V', 0x6d4a28)
        H.force(e, cls + '.a(Lcom/mh/sqa;)V', 0x6da638)
        H.force(e, cls + '.a(Ljava/lang/String;)V', 0x6d9cc8)
    e.methods['com.tlgdx.twelvelord.sqo.d()Z'] = 1      # Gdx.app type Android/iOS (docs battle-screen.md: phone -> 350)
    e.sounds = []
    def snd(name):
        def f(em, o, a):
            em.sounds.append((name, list(a)))
        return f
    e.methods['com.mh.sqfp.a(Ljava/lang/String;)V'] = snd('sqfp.a')
    return e

def sqci_init(e):
    """jadx sqci(sqbm[], sqp[], int i2, int i3, int i4, int i5) and sqci(sqp[], int[][], int[][], sqpe)."""
    def init(em, o, a):
        if len(a) == 6:
            sqbm, sqp, i2, i3, i4, i5 = a
            o.f.update({'F': 1, 'h': 0, 'com.mh.sqfa.c': 1})   # sqfk.F = true, sqfa.h = 0, sqfa.c = true (field initialisers)
            o.f['g'] = None; o.f['H'] = 1
            o.f['x'] = sqbm; o.f['y'] = sqp; o.f['G'] = i2
            i5 = 1 if i5 < 1 else i5
            o.f['H'] = i5; o.f['I'] = i3; o.f['J'] = i4
            o.f['K'] = i3 // i5; o.f['L'] = i4 // i5
            em.nested(0xc62498, em.h(o), [o.f['K']], ['I'], False, 'V')   # sqfk.j(I)
            em.nested(0xc62ac8, em.h(o), [o.f['L']], ['I'], False, 'V')   # sqfk.k(I)
        else:
            raise RuntimeError('sqci 4-arg ctor not modelled')
    e.methods['com.mh.sqci.<init>'] = init

GA = H.GA

def sv(em, x):
    o = em.o(x) if isinstance(x, int) else x
    if o is not None and getattr(o, 's', None) is not None: return o.s
    return x

def stubs(e):
    """Recorders for the things a fighter only hands off (text, sounds, shake)."""
    e.texts = []
    e.methods['com.mh.sqnn.a(Ljava/lang/String;II)V'] = lambda em, o, a: em.texts.append((em.tick, em.show(a[0], 'L'), a[1], a[2]))
    e.methods['com.mh.sqnn.a()V'] = lambda em, o, a: None
    e.methods['com.mh.sqnn.b()Z'] = lambda em, o, a: 0
    e.methods['com.mh.sqnn.a(I)V'] = lambda em, o, a: None
    e.methods['com.mh.sqnn.a(Lcom/mh/sqey;)V'] = lambda em, o, a: None
    e.calls = []
    def rec(name, ret=None):
        def f(em, o, a):
            em.calls.append((em.tick, name, [sv(em, x) for x in a]))
            return ret
        return f
    H.force(e, 'com.mh.sqfp.a(ZZZ)Ljava/lang/String;', 0xc7cc48, static=True)
    e.methods['com.mh.sqlr.m()Z'] = rec('sqlr.m (crit_vibrate setting)', 0)
    for k in ('com.mh.sqfp.a(Ljava/lang/String;)V', 'com.mh.sqnj.a(Ljava/lang/String;)V', 'com.mh.sqla.a(I)V',
              'com.mh.sqla.b()Lcom/mh/sqla;'):
        e.methods[k] = rec(k, e.obj('com.mh.sqla') if k.endswith('sqla;') else None)
    e.rand = []
    def rnd(em, o, a):
        em.rand.append((em.tick, a[0] if a else None)); return 0
    e.methods['com.mh.sqtf.a(I)I'] = rnd
    e.methods['com.mh.sqtf.a()I'] = rnd
    e.tick = -1

def builder_stubs(e):
    sqbt = e.obj('com.mh.sqbt', a=e.arr('[Lcom/mh/sqbm;', [e.obj('com.mh.sqbm') for i in range(5)]), f=168, g=162, h=TIER, e=0)
    e.methods['com.mh.sqbr.a(Lcom/mh/sqcc;ILcom/mh/sqbr;Lcom/mh/sqbr;Lcom/mh/sqbr;Lcom/mh/sqbr;)Lcom/mh/sqbt;'] = lambda em, o, a: sqbt
    sqci_init(e)

BUILDERS = [('a18', 0x842b10), ('b19', 0x846948), ('c20', 0x84953c), ('e22', 0x84ed2c), ('d21', 0x84c138), ('f23', 0x851920)]

def fa_obj(e, cls, sheet=None, path=None, div=2, action=0):
    o = e.obj(cls, F=1, h=0)
    o.f['com.mh.sqfa.c'] = 1
    if path:
        dx = H.sqdx(e, sheet, path, div)
        H.call(e, 0xc132bc, o, dx, action)
    o.f['F'] = 0
    return o

def sqee(e):
    """jadx sqee(): a(sqgp.w = image 1003003, sqee.a); a(sqee.b); a_(33); a(false); F = false; C = 95; D = 62."""
    if 'com.mh.sqee.a' not in e.statics:
        H.call(e, 0xb897c8, 'com.mh.sqee', 'com.mh.sqee', static=True)
    o = e.obj('com.mh.sqee', F=1, h=0)
    o.f['com.mh.sqfa.c'] = 1
    img = e.obj('com.tlgdx.twelvelord.sqp', _name='1003003', _w=95, _h=107)
    H.call(e, 0xc12378, o, img, e.statics['com.mh.sqee.a'])
    H.call(e, 0xc2df84, o, e.statics['com.mh.sqee.b'])
    H.call(e, 0xc62dd0, o, 33)
    H.call(e, 0xc304c8, o, 0)
    o.f.update({'F': 0, 'C': 95, 'D': 62})
    return o

def sqa_fields(e, o, side):
    """jadx sqa(int): field initialisers + b = side. m/n/o built from their real sheets (9200, 1003003 image, 9207)."""
    o.f.update({'com.mh.sqa.b': side, 'g': 0, 'h': -1, 'i': 0, 'j': 0, 'k': 0, 'l': 0, 'r': 0,
                'com.mh.sqa.s': 0, 'com.mh.sqa.t': 0, 'com.mh.sqa.u': 0, 'com.mh.sqa.c': 0, 'com.mh.sqa.d': 0, 'e': 0, 'f': 0, 'F': 1})
    o.f['m'] = fa_obj(e, 'com.mh.sqec', 9200, 'vfx/battle/9200.fx.bytes', 2)
    o.f['n'] = sqee(e)
    o.f['o'] = fa_obj(e, 'com.mh.sqdz', 9207, 'vfx/battle/9207.fx.bytes', 2)

def player(e, side):
    """sqll.c(sqcc, side) 0x11b2afc: sqbr.a/b/c/e/d/f run natively (data loaders stubbed), then jadx sqeb(...)."""
    cc = e.obj('com.mh.sqcc', ak=0)
    br = [e.obj('com.mh.sqbr') for i in range(4)]
    cis = []
    for name, addr in BUILDERS:
        r = H.call(e, addr, 'com.mh.sqbr', cc, br[0], br[1], br[2], br[3], 0, static=True)
        ci = e.o(r); ci.f['_id'] = name; cis.append(ci)
    ci1, ci2, ci3, ci4, ci5, ci6 = cis
    eb = e.obj('com.mh.sqeb')
    sqa_fields(e, eb, side)
    eb.f.update({'H': e.arr('[I', [-10, -10, 10, 10, 0, 0, 0, 0, 0]), 'K': -1000, 'com.mh.sqeb.s': ci1, 'com.mh.sqeb.t': ci2,
                 'com.mh.sqeb.u': ci3, 'v': ci5, 'w': ci4, 'x': ci6, 'y': None, 'N': None, 'G': ci1, 'P': None,
                 'I': 0, 'J': 0, 'L': 0, 'M': 0, 'O': 0})
    H.call(e, 0xc301b8, ci1, 2 if side == 0 else 0)       # G.e(2|0)  sqfa.e(I)
    H.call(e, 0xb499a4, eb, 0)                             # b(0)
    eb.f['p'] = e.obj('com.mh.sqnn')
    G = eb.f['G']; G = e.o(G) if isinstance(G, int) else G
    q = [H.call(e, a, G) for a in (0xc61510, 0xc61b40, 0xc62170, 0xc627a0)]   # d_ l m n of sqfk
    eb.f['q'] = e.obj('com.mh.sqno', a=q[0], b=q[1], c=q[2], d=q[3])
    eb.f['_cis'] = cis
    return eb

def mob(e, side, sheet='100009'):
    """jadx sqed(sqdx, side, sqp[], byte[][], int[]) with the real battle sheet; sqdx.c = sqdw.a(sheet, tier) = 2 (not in sqdw.d)."""
    ed = e.obj('com.mh.sqed')
    sqa_fields(e, ed, side)
    dx = H.sqdx(e, int(sheet), 'mobs/%s.fx.bytes' % sheet, 2)
    s = e.obj('com.mh.sqfa', F=1, h=0)
    s.f['com.mh.sqfa.c'] = 1
    ed.f.update({'com.mh.sqed.s': s, 'G': -1000, 'w': 10, 'x': 0, 'y': 11, 'I': 0, 'com.mh.sqed.t': dx, 'com.mh.sqed.u': None, 'v': None,
                 'H': 0, 'J': 0, 'K': 0})
    H.call(e, 0xc132bc, s, dx, 0)                          # s.a(sqdx, 0)
    H.call(e, 0xb6dac4, ed, 0)                             # b(0)
    H.call(e, 0xc301b8, s, 2 if side == 0 else 0)          # s.e(2|0)
    ed.f['p'] = e.obj('com.mh.sqnn')
    H.call(e, 0xb7133c, ed, 36)                            # a_(36)
    q = [H.call(e, a, s) for a in (0xc61510, 0xc61b40, 0xc62170, 0xc627a0)]
    ed.f['q'] = e.obj('com.mh.sqno', a=q[0], b=q[1], c=q[2], d=q[3])
    return ed

def g(e, o, k):
    v = F(o, k)
    return e.o(v) if isinstance(v, int) and e.o(v) is not None and k in ('G', 's', 'com.mh.sqed.s') else v

def battle(e, left, right, W=1068, Hh=500, board=(342, 93, 384, 384)):
    """jadx sqll(sqjr, sqno K, byte p, int, int): H/I/a, x[6] = {x, o(), m(), n()} with +-5 for 2/3-member teams, q = int[12][4],
    U, then layout() 0x11bb1b4 natively; then the native a(String[], int) placement is replaced by what a2 does per member
    (H[k].a_(q[6+U0+k]), I[k].a_(q[9+U1+k].x - m(), q[..].y)) and a[0].a(a[1]) / a[1].a(a[0])."""
    e.statics['com.mh.sqk.i'] = TIER      # asset_tier read by sqk.b() (phone = 2, Frida 30/11)
    e.statics['com.mh.sqfr.e'] = W
    e.statics['com.mh.sqfr.f'] = Hh
    o = H.call(e, 0x11baf08, 'com.mh.sqll', static=True)   # sqll.o()
    o = o & 0xffffffff; o = o - (1 << 32) if o >> 31 else o
    m0 = [H.call(e, a, left) for a in ((0xb4f230, 0xb4f6e0) if left.cls == 'com.mh.sqeb' else (0xb709ec, 0xb70e94))]
    m1 = [H.call(e, a, right) for a in ((0xb4f230, 0xb4f6e0) if right.cls == 'com.mh.sqeb' else (0xb709ec, 0xb70e94))]
    xs = [e.arr('[I', [x, o, m0[0], m0[1]]) for x in (0, -30, -50)] + [e.arr('[I', [x, o, m1[0], m1[1]]) for x in (370, 400, 410)]
    q = e.arr('[[I', [e.arr('[I', [0, 0, 0, 0]) for i in range(12)])
    K = e.obj('com.mh.sqno', a=board[0], b=board[1], c=board[2], d=board[3])
    ll = e.obj('com.mh.sqll', x=e.arr('[[I', xs), q=q, K=K, U=e.arr('[I', [2, 2]), A=(W - 360) // 2, B=(Hh - 360) // 2,
               y=e.arr('[[Ljava/lang/String;', [e.arr('[Ljava/lang/String;', [e.string('a')]), e.arr('[Ljava/lang/String;', [e.string('b')])]))
    e.log = []
    H.call(e, 0x11bb1b4, ll)
    e.layout_log = [l for l in e.log if 'STOP' in l or 'UCERR' in l or 'UNRESOLVED' in l]
    rows = [list((e.o(r) if isinstance(r, int) else r).arr) for r in q.arr]
    lx, ly = rows[6 + 2][0], rows[6 + 2][1]
    rx, ry = rows[9 + 2][0], rows[9 + 2][1]
    place(e, left, lx, ly)
    place(e, right, rx - (m1[0]), ry)
    H.call(e, 0x6da638, left, right)    # a[0].a(a[1])
    H.call(e, 0x6da638, right, left)
    return ll, o, rows

def place(e, f, x, y):
    H.call(e, 0xb4fb90 if f.cls == 'com.mh.sqeb' else 0xb71950, f, x, y)

TICK = {'com.mh.sqeb': 0xb53794, 'com.mh.sqed': 0xb7d340}
ATTACK = {'com.mh.sqeb': 0xb3f6d4, 'com.mh.sqed': 0xb727c4}

def body(e, f):
    k = 'G' if f.cls == 'com.mh.sqeb' else 'com.mh.sqed.s'
    v = f.f.get(k)
    return e.o(v) if isinstance(v, int) else v

def snap(e, f):
    b = body(e, f)
    m = b.f.get('m'); m = e.o(m) if isinstance(m, int) else m
    o = b.f.get('o')
    row = None
    if m is not None and o is not None:
        r0 = m.arr[0]; r0 = e.o(r0) if isinstance(r0, int) else r0
        row = r0.arr[o] if 0 <= o < len(r0.arr) else None
    d = dict(r=F(f, 'r'), id=b.f.get('_id'), act=b.f.get('l'), o=o, frame=row, x=b.f.get('A'), y=b.f.get('B'), flip=b.f.get('h'),
             c=F(f, 'com.mh.sqa.c'), g=F(f, 'g'), i=F(f, 'i'), e=F(f, 'e'))
    return d

def attack(e, f, n, miss=0, heavy=0, rage=0, slash=0, block=0):
    e.tick = 0
    H.call(e, ATTACK[f.cls], f, n, miss, heavy, rage, slash, block)

def step(e, fs):
    for f in fs:
        H.call(e, TICK[f.cls], f)

def run(e, fs, n, attacker=None, at=0, args=None, quiet_errs=False):
    out = []
    for t in range(n + 1):
        e.tick = t
        if attacker is not None and t == at:
            e.log = []
            H.call(e, ATTACK[attacker.cls], attacker, *args)
            out.append(('A', t, snap(e, fs[0]), snap(e, fs[1]), [l for l in e.log if 'STOP' in l or 'UCERR' in l]))
        e.log = []
        step(e, fs)
        out.append(('T', t, snap(e, fs[0]), snap(e, fs[1]), [l for l in e.log if 'STOP' in l or 'UCERR' in l]))
    return out

def fmt(d):
    return 'r=%s %s act=%s o=%s fr=%s xy=(%s,%s) h=%s c=%s g=%s i=%s e=%s' % (d['r'], d['id'] or '', d['act'], d['o'], d['frame'], d['x'], d['y'], d['flip'], d['c'], d['g'], d['i'], d['e'])
