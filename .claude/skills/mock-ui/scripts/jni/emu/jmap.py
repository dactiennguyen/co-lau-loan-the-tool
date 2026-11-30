import json
MAPS = ('java.util.HashMap', 'java.util.LinkedHashMap', 'java.util.Map', 'java.util.AbstractMap')
LISTS = ('java.util.ArrayList', 'java.util.List', 'java.util.Collection', 'java.util.AbstractList')

def build(e, v):
    if isinstance(v, dict):
        o = e.obj('java.util.LinkedHashMap', _m={k: build(e, x) for k, x in v.items()})
        return o
    if isinstance(v, list):
        return e.obj('java.util.ArrayList', _q=[build(e, x) for x in v])
    if isinstance(v, bool):
        return e.obj('java.lang.Boolean', _v=v)
    if isinstance(v, (int, float)):
        return e.obj('java.lang.Double', _v=float(v))
    if isinstance(v, str):
        return e.string(v)
    return None

def install(e):
    def obj(a):
        return e.o(a) if isinstance(a, int) else a
    def key(a):
        o = obj(a)
        return o.s if o is not None else None
    for c in MAPS:
        e.methods[c + '.get'] = lambda em, o, a: o.f['_m'].get(key(a[0]))
        e.methods[c + '.containsKey'] = lambda em, o, a: 1 if key(a[0]) in o.f['_m'] else 0
        e.methods[c + '.size'] = lambda em, o, a: len(o.f['_m'])
        e.methods[c + '.isEmpty'] = lambda em, o, a: 0 if o.f['_m'] else 1
        e.methods[c + '.keySet'] = lambda em, o, a: em.obj('java.util.ArrayList', _q=[em.string(k) for k in o.f['_m']])
        e.methods[c + '.values'] = lambda em, o, a: em.obj('java.util.ArrayList', _q=list(o.f['_m'].values()))
        e.methods[c + '.entrySet'] = lambda em, o, a: em.obj('java.util.ArrayList', _q=[em.obj('java.util.Map$Entry', _k=em.string(k), _v=v) for k, v in o.f['_m'].items()])
        e.methods[c + '.getOrDefault'] = lambda em, o, a: o.f['_m'].get(key(a[0]), obj(a[1]))
        e.methods[c + '.put'] = lambda em, o, a: o.f['_m'].__setitem__(key(a[0]), obj(a[1]))
    e.methods['java.util.Map$Entry.getKey'] = lambda em, o, a: o.f['_k']
    e.methods['java.util.Map$Entry.getValue'] = lambda em, o, a: o.f['_v']
    for c in ('java.lang.Double', 'java.lang.Number', 'java.lang.Integer', 'java.lang.Long'):
        e.methods[c + '.intValue'] = lambda em, o, a: int(o.f['_v'])
        e.methods[c + '.longValue'] = lambda em, o, a: int(o.f['_v'])
        e.methods[c + '.doubleValue'] = lambda em, o, a: float(o.f['_v'])
        e.methods[c + '.floatValue'] = lambda em, o, a: float(o.f['_v'])
    e.methods['java.lang.Boolean.booleanValue'] = lambda em, o, a: 1 if o.f['_v'] else 0
    e.methods['java.lang.String.equals'] = lambda em, o, a: 1 if obj(a[0]) is not None and obj(a[0]).s == o.s else 0
    e.methods['java.lang.Object.equals'] = lambda em, o, a: 1 if obj(a[0]) is not None and obj(a[0]).s == o.s else 0
    e.methods['java.lang.String.hashCode'] = lambda em, o, a: jhash(o.s)
    e.methods['java.lang.String.length'] = lambda em, o, a: len(o.s)
    e.methods['java.lang.String.isEmpty'] = lambda em, o, a: 0 if o.s else 1
    e.methods['java.lang.String.charAt'] = lambda em, o, a: ord(o.s[a[0]])
    e.methods['java.lang.String.substring'] = lambda em, o, a: em.string(o.s[a[0]:] if len(a) == 1 else o.s[a[0]:a[1]])
    e.methods['java.lang.String.trim'] = lambda em, o, a: em.string(o.s.strip())
    e.methods['java.lang.String.toLowerCase'] = lambda em, o, a: em.string(o.s.lower())
    e.methods['java.lang.Double.valueOf'] = lambda em, o, a: em.obj('java.lang.Double', _v=a[0])
    e.methods['java.lang.Integer.valueOf'] = lambda em, o, a: em.obj('java.lang.Integer', _v=a[0])
    e.methods['java.lang.Long.valueOf'] = lambda em, o, a: em.obj('java.lang.Long', _v=a[0])
    e.methods['java.lang.Integer.intValue'] = lambda em, o, a: o.f['_v']
    e.methods['java.lang.Math.round'] = lambda em, o, a: int(a[0] + 0.5) if a[0] >= 0 else -int(-a[0] + 0.5)
    e.methods['java.lang.Math.floor'] = lambda em, o, a: float(__import__('math').floor(a[0]))
    e.methods['java.lang.Math.ceil'] = lambda em, o, a: float(__import__('math').ceil(a[0]))
    e.methods['java.lang.Math.sqrt'] = lambda em, o, a: __import__('math').sqrt(a[0])
    e.methods['java.lang.Math.signum'] = lambda em, o, a: (a[0] > 0) - (a[0] < 0)
    e.methods['java.util.Collections.unmodifiableList'] = lambda em, o, a: obj(a[0])
    e.methods['java.util.ArrayList.<init>'] = lambda em, o, a: o.f.setdefault('_q', list(obj(a[0]).f.get('_q', [])) if a and obj(a[0]) is not None and hasattr(obj(a[0]), 'f') else [])
    e.methods['java.util.HashMap.<init>'] = lambda em, o, a: o.f.setdefault('_m', {})
    e.methods['java.util.LinkedHashMap.<init>'] = lambda em, o, a: o.f.setdefault('_m', {})
    e.methods['java.util.HashSet.<init>'] = lambda em, o, a: o.f.setdefault('_q', [])
    for c in ('java.util.ArrayList', 'java.util.List', 'java.util.Collection'):
        e.methods[c + '.toArray'] = lambda em, o, a: em.arr(obj(a[0]).cls if a else '[Ljava.lang.Object;', list(o.f.get('_q', [])))
        e.methods[c + '.contains'] = lambda em, o, a: 1 if any((x is obj(a[0])) or (getattr(x, 's', None) is not None and x.s == getattr(obj(a[0]), 's', 0)) for x in o.f.get('_q', [])) else 0
    for p in [('java.lang.Double', 'java.lang.Number'), ('java.lang.Integer', 'java.lang.Number'), ('java.lang.Long', 'java.lang.Number'),
              ('java.util.LinkedHashMap', 'java.util.Map'), ('java.util.HashMap', 'java.util.Map'), ('java.util.ArrayList', 'java.util.List'),
              ('java.util.ArrayList', 'java.util.Collection'), ('java.lang.String', 'java.lang.CharSequence'), ('java.lang.String', 'java.lang.Object'),
              ('java.lang.Double', 'java.lang.Object')]:
        e.instance_of[p] = True

def jhash(s):
    h = 0
    for c in s:
        h = (31 * h + ord(c)) & 0xffffffff
    return h - (1 << 32) if h >> 31 else h

def install2(e):
    import math, emu as em_mod
    install(e)
    e.methods['java.lang.Math.rint'] = lambda em, o, a: float(round(a[0]))
    e.methods['java.lang.Math.pow'] = lambda em, o, a: math.pow(a[0], a[1])
    e.methods['java.lang.Math.random'] = lambda em, o, a: 0.5
    e.methods['java.lang.Math.toIntExact'] = lambda em, o, a: a[0]
    old = em_mod.Obj.__repr__
    def rep(self):
        r = old(self)
        return r if len(r) < 60 else r[:57] + '...'
    em_mod.Obj.__repr__ = rep

_inst2 = install2
def install2(e):
    _inst2(e)
    def app(em, o, a):
        v = a[0]
        sig = em._cur[3] if getattr(em, '_cur', None) else ''
        if '(Ljava/lang/String;)' in sig or '(Ljava/lang/Object;)' in sig or '(Ljava/lang/CharSequence;)' in sig:
            x = em.o(v) if isinstance(v, int) else v
            v = 'null' if x is None else (x.s if x.s is not None else repr(x))
        elif '(C)' in sig: v = chr(v)
        o.f.setdefault('_sb', []).append(str(v))
        return o
    e.methods['java.lang.StringBuilder.<init>'] = lambda em, o, a: o.f.__setitem__('_sb', [(em.o(a[0]).s if a and isinstance(a[0], int) and em.o(a[0]) is not None else '')])
    e.methods['java.lang.StringBuilder.append'] = app
    e.methods['java.lang.StringBuilder.toString'] = lambda em, o, a: em.string(''.join(o.f.get('_sb', [])))

_inst3 = install2
def install2(e):
    _inst3(e)
    e.statics['java.lang.Boolean.TRUE'] = e.obj('java.lang.Boolean', _v=True)
    e.statics['java.lang.Boolean.FALSE'] = e.obj('java.lang.Boolean', _v=False)
    def beq(em, o, a):
        x = em.o(a[0]) if isinstance(a[0], int) else a[0]
        return 1 if x is not None and x.cls == 'java.lang.Boolean' and bool(x.f['_v']) == bool(o.f['_v']) else 0
    e.methods['java.lang.Boolean.equals'] = beq
    e.methods['java.lang.Boolean.valueOf'] = lambda em, o, a: em.statics['java.lang.Boolean.TRUE' if a[0] else 'java.lang.Boolean.FALSE']

_inst4 = install2
def install2(e):
    _inst4(e)
    import math
    sg = lambda v: (v > 0) - (v < 0)
    e.methods['java.lang.Integer.signum'] = lambda em, o, a: sg(a[0])
    e.methods['java.lang.Long.signum'] = lambda em, o, a: sg(a[0])
    e.methods['java.lang.Math.signum'] = lambda em, o, a: float(sg(a[0]))
    e.methods['java.lang.Math.floorDiv'] = lambda em, o, a: a[0] // a[1]
    e.methods['java.lang.Math.floorMod'] = lambda em, o, a: a[0] % a[1]
    e.methods['java.lang.Math.hypot'] = lambda em, o, a: math.hypot(a[0], a[1])
    e.methods['java.lang.Math.atan2'] = lambda em, o, a: math.atan2(a[0], a[1])
    e.methods['java.lang.Math.sin'] = lambda em, o, a: math.sin(a[0])
    e.methods['java.lang.Math.cos'] = lambda em, o, a: math.cos(a[0])
    e.methods['java.lang.Integer.compare'] = lambda em, o, a: sg(a[0] - a[1])
    e.methods['java.lang.Long.compare'] = lambda em, o, a: sg(a[0] - a[1])
