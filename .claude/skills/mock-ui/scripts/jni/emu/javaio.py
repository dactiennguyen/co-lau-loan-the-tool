import struct
def install(e):
    def bais_init(em, o, a):
        arr = em.o(a[0]) if isinstance(a[0], int) else a[0]
        o.f['_buf'] = bytes((x & 0xff) for x in arr.arr); o.f['_pos'] = 0
    def dis_init(em, o, a):
        src = em.o(a[0]) if isinstance(a[0], int) else a[0]
        o.f['_src'] = src
    def rd(o, n):
        s = o.f.get('_src', o)
        b = s.f['_buf'][s.f['_pos']:s.f['_pos'] + n]; s.f['_pos'] += n
        if len(b) < n: raise EOFError
        return b
    e.methods['java.io.ByteArrayInputStream.<init>'] = bais_init
    e.methods['java.io.DataInputStream.<init>'] = dis_init
    e.methods['java.io.DataInputStream.readByte'] = lambda em, o, a: struct.unpack('>b', rd(o, 1))[0]
    e.methods['java.io.DataInputStream.readUnsignedByte'] = lambda em, o, a: rd(o, 1)[0]
    e.methods['java.io.DataInputStream.readBoolean'] = lambda em, o, a: rd(o, 1)[0] != 0
    e.methods['java.io.DataInputStream.readShort'] = lambda em, o, a: struct.unpack('>h', rd(o, 2))[0]
    e.methods['java.io.DataInputStream.readUnsignedShort'] = lambda em, o, a: struct.unpack('>H', rd(o, 2))[0]
    e.methods['java.io.DataInputStream.readChar'] = lambda em, o, a: struct.unpack('>H', rd(o, 2))[0]
    e.methods['java.io.DataInputStream.readInt'] = lambda em, o, a: struct.unpack('>i', rd(o, 4))[0]
    e.methods['java.io.DataInputStream.close'] = lambda em, o, a: None
    e.methods['java.io.DataInputStream.available'] = lambda em, o, a: len(o.f['_src'].f['_buf']) - o.f['_src'].f['_pos']
    e.methods['java.io.InputStream.close'] = lambda em, o, a: None
    e.methods['java.io.ByteArrayInputStream.close'] = lambda em, o, a: None

def byte_array(e, path):
    b = open(path, 'rb').read()
    return e.arr('[B', [x - 256 if x > 127 else x for x in b])

def dump(e, o, depth=0, seen=None):
    seen = seen or set()
    if o is None: return 'null'
    if id(o) in seen: return '<loop>'
    seen.add(id(o))
    if o.arr is not None:
        if o.arr and hasattr(o.arr[0], 'cls'):
            return '[' + ', '.join(dump(e, x, depth + 1, seen) for x in o.arr) + ']'
        return str(o.arr)
    fs = []
    for k, v in sorted(o.f.items()):
        if k.startswith('_') or k == '<args>': continue
        if isinstance(v, int) and e.o(v) is not None: v = dump(e, e.o(v), depth + 1, seen)
        fs.append('%s=%s' % (k, v))
    return '%s{%s}' % (o.cls.split('.')[-1], ', '.join(fs))

def _copyof(em, o, a):
    src = em.o(a[0]) if isinstance(a[0], int) else a[0]
    n = a[1]
    vals = (src.arr + [0] * n)[:n]
    return em.arr(src.cls, vals)

_install0 = install
def install(e):
    _install0(e)
    e.methods['java.util.Arrays.copyOf'] = _copyof
    e.methods['java.lang.Math.max'] = lambda em, o, a: max(a)
    e.methods['java.lang.Math.min'] = lambda em, o, a: min(a)
    e.methods['java.lang.Math.abs'] = lambda em, o, a: abs(a[0])
