"""Harness for Lôi skill effects (2000-2008) in the unicorn JNI emulator.

Emu + native_jvm utils (bastore/baload/create_array_value/create_multidim_array_value) + Math + collections.
Draw hooks record every draw the effect makes at two levels:
  - sheet level  : sqdx.a(sql, action, step, x, y, flip, anchor)        -> ('sheet', sheet, action, step, x, y, flip, anchor)
  - image level  : sql.a(sqp, sx, sy, w, h, trans, x, y, anchor)        -> ('img', name, sx, sy, w, h, trans, x, y, anchor)
                   plus any other sql.* call (logged raw)
"""
import sys, math, struct, os
EMU = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, EMU); sys.path.insert(0, EMU + '/py')
from emu import Emu, Obj, Stop, JNI, JNITRAP
from unicorn.arm64_const import *
import javaio, jcoll

GA = os.path.abspath(os.path.join(EMU, '../../../../../../games/Assets/GameAssets')) + '/'
SORT = {1: 'Boolean', 2: 'Char', 3: 'Byte', 4: 'Short', 5: 'Int', 6: 'Float', 7: 'Long', 8: 'Double'}


def jround(v):
    return int(math.floor(v + 0.5))


class EmuX(Emu):
    def _trap(self, uc, addr, size, ud):
        name = self.trapnames.get(addr, '?')
        x = [uc.reg_read(UC_ARM64_REG_X0 + i) for i in range(8)]
        if 'native_jvm5utils7bastore' in name:
            o = self.o(x[1]); i = x[2] & 0xffffffff; v = x[3] & 0xff
            v = v - 256 if v > 127 else v
            if o is not None and o.arr is not None:
                if o.cls == '[Boolean': v = v & 1
                o.arr[i] = v
            self.emit('BASTORE %s[%d] = %d' % (self.show(x[1], '['), i, v))
            return
        if 'native_jvm5utils6baload' in name:
            o = self.o(x[1]); i = x[2] & 0xffffffff
            v = o.arr[i] if o is not None and o.arr is not None and i < len(o.arr) else 0
            uc.reg_write(UC_ARM64_REG_X0, int(v) & 0xffffffffffffffff)
            return
        if 'native_jvm5utils18create_array_value' in name:
            n = int(name.split('ILi')[1].split('E')[0])
            t = SORT.get(n, 'Int'); cnt = x[1] & 0xffffffff
            r = self.h(self.arr('[' + t, [0.0 if t in ('Float', 'Double') else 0] * cnt))
            self.emit('NEWARRAY(util) %s[%d]' % (t, cnt))
            uc.reg_write(UC_ARM64_REG_X0, r)
            return
        if 'create_multidim_array' in name:
            self.emit('MULTIDIM %s x1=%x x2=%x x3=%x x4=%x x5=%x x6=%x' % (name, x[1], x[2], x[3], x[4], x[5], x[6]))
            raise Stop('multidim not supported')
        if name == '__ret__':
            lr, rt, sp0 = self.rets.pop(addr)
            self.depth -= 1
            if rt != 'V':
                if rt == 'F': v = struct.unpack('<f', struct.pack('<I', uc.reg_read(UC_ARM64_REG_S0) & 0xffffffff))[0]
                elif rt[0] in 'L[': v = uc.reg_read(UC_ARM64_REG_X0)
                else: v = self.conv(uc.reg_read(UC_ARM64_REG_X0), rt)
                self.emit('  => %s' % self.show(v, rt))
            uc.reg_write(UC_ARM64_REG_SP, sp0)
            uc.reg_write(UC_ARM64_REG_PC, lr)
            return
        return super()._trap(uc, addr, size, ud)

    COLLIDE = {'a', 'b', 'c', 'd'}

    def redirect(self, uc):
        """Like Emu.redirect, but args beyond x7/s7 go on the stack, and SP is restored on return."""
        from emu import ENV, TRAP
        addr, this, args, types, static, rt = self.pending
        self.pending = None
        uc.reg_write(UC_ARM64_REG_X0, ENV)
        uc.reg_write(UC_ARM64_REG_X1, self.cls(this) if static else (self.h(this) if not isinstance(this, int) else this))
        xi, vi, stack = 2, 0, []
        for a, t in zip(args, types):
            if t in 'FD':
                raw = struct.unpack('<I', struct.pack('<f', a))[0] if t == 'F' else struct.unpack('<Q', struct.pack('<d', a))[0]
                if vi < 8:
                    if t == 'F': uc.reg_write(UC_ARM64_REG_S0 + vi, raw)
                    else: uc.reg_write(UC_ARM64_REG_D0 + vi, raw)
                    vi += 1
                else: stack.append(raw)
            else:
                v = (self.h(a) if not isinstance(a, int) else a) & 0xffffffffffffffff
                if xi < 8: uc.reg_write(UC_ARM64_REG_X0 + xi, v); xi += 1
                else: stack.append(v)
        sp0 = uc.reg_read(UC_ARM64_REG_SP)
        sp = (sp0 - 0x200 - 8 * len(stack)) & ~0xf
        for i, v in enumerate(stack): uc.mem_write(sp + 8 * i, struct.pack('<Q', v))
        uc.reg_write(UC_ARM64_REG_SP, sp)
        self.retn = getattr(self, 'retn', 0) + 1
        rtrap = TRAP + 0xe0000 + (self.retn % 0x3000) * 4
        self.trapnames[rtrap] = '__ret__'
        self.rets[rtrap] = (uc.reg_read(UC_ARM64_REG_LR), rt, sp0)
        uc.reg_write(UC_ARM64_REG_LR, rtrap)
        uc.reg_write(UC_ARM64_REG_PC, addr)
        self.depth += 1

    def invoke(self, kind, objh, mid, args):
        _, cls, name, sig = self.ids.get(mid, ('?', '?', '?', '()V'))
        o = self.o(objh)
        if kind == 'nonvirtual' and o is not None and cls and cls != '?' and not cls.startswith('class@'):
            saved = o.cls; o.cls = cls
            try:
                r = Emu.invoke(self, kind, objh, mid, args)
            finally:
                o.cls = saved
        else:
            r = Emu.invoke(self, kind, objh, mid, args)
        if self.pending is None:
            ocls = o.cls if o is not None else cls
            keys = ('%s.%s%s' % (ocls, name, sig), '%s.%s' % (ocls, name), '%s.%s%s' % (cls, name, sig), '%s.%s' % (cls, name), name + sig, name)
            if not any(k in self.methods for k in keys) and not (cls or '').startswith('java.') and not (ocls or '').startswith('java.'):
                self.unresolved = getattr(self, 'unresolved', [])
                self.unresolved.append('%s.%s%s' % (ocls, name, sig))
                self.emit('UNRESOLVED %s.%s%s' % (ocls, name, sig))
        return r

    def field(self, objh, fid, static=False):
        if static: return Emu.field(self, objh, fid, static)
        _, cls, name, sig = self.ids.get(fid, ('?', '?', '?', 'I'))
        o = self.o(objh)
        if o is None: return None, sig, name
        if name not in self.COLLIDE: return o.f.get(name), sig, name
        k = '%s.%s' % (cls, name)
        if k in o.f: return o.f[k], sig, k
        return o.f.get(name), sig, name

    def _jni(self, uc, addr, size, ud):
        import re
        i = (addr - JNITRAP) // 4
        fn = JNI.get(i, '')
        if re.match(r'Set\w+Field$', fn) and 'Static' not in fn:
            x = [uc.reg_read(UC_ARM64_REG_X0 + k) for k in range(4)]
            _, cls, name, sig = self.ids.get(x[2], ('?', '?', '?', 'I'))
            if sig in 'FD':
                raw = uc.reg_read(UC_ARM64_REG_D0 if sig == 'D' else UC_ARM64_REG_S0)
                val = struct.unpack('<d', struct.pack('<Q', raw))[0] if sig == 'D' else struct.unpack('<f', struct.pack('<I', raw & 0xffffffff))[0]
            else:
                val = self.conv(x[3], sig)
            o = self.o(x[1])
            if o is not None:
                if name in self.COLLIDE: o.f['%s.%s' % (cls, name)] = val
                else: o.f[name] = val
            self.emit('SET %s.%s.%s = %s' % (self.show(x[1], 'L'), cls, name, self.show(val, sig)))
            uc.reg_write(UC_ARM64_REG_X0, 0)
            return
        return Emu._jni(self, uc, addr, size, ud)


class Rec:
    def __init__(self):
        self.draws = []

    def add(self, *a):
        self.draws.append(a)


def make(quiet=True):
    e = EmuX(); e.recurse = True; e.register_all(); javaio.install(e); jcoll.install(e); e.quiet = quiet
    M = e.methods
    M['java.lang.Math.round(F)I'] = lambda em, o, a: jround(a[0])
    M['java.lang.Math.round(D)J'] = lambda em, o, a: jround(a[0])
    M['java.lang.Math.abs'] = lambda em, o, a: abs(a[0])
    M['java.lang.Math.max'] = lambda em, o, a: max(a)
    M['java.lang.Math.min'] = lambda em, o, a: min(a)
    M['java.lang.Math.sqrt'] = lambda em, o, a: math.sqrt(a[0])
    M['java.lang.Math.atan2'] = lambda em, o, a: math.atan2(a[0], a[1])
    M['java.lang.Math.sin'] = lambda em, o, a: math.sin(a[0])
    M['java.lang.Math.cos'] = lambda em, o, a: math.cos(a[0])
    e.rec = Rec()
    e.sheets = {}
    e.images = {}
    return e


def sqp(e, name, w, h):
    o = e.obj('com.tlgdx.twelvelord.sqp', _name=name, _w=w, _h=h)
    return o


def install_draw(e):
    M = e.methods
    def sheet_draw(em, o, a):
        sh = getattr(o, '_sheet', None) or o.f.get('_sheet')
        em.rec.add('sheet', sh, a[1], a[2], a[3], a[4], a[5], a[6])
        return None
    M['com.mh.sqdx.a(Lcom/tlgdx/twelvelord/sql;IIIIII)V'] = sheet_draw
    def sheet_b(em, o, a):
        em.rec.add('frame', o.f.get('_sheet'), *a[1:])
    M['com.mh.sqdx.b(Lcom/tlgdx/twelvelord/sql;IIIIII)V'] = sheet_b
    def img_draw(em, o, a):
        p = em.o(a[0]) if isinstance(a[0], int) else a[0]
        em.rec.add('img', p.f.get('_name') if p is not None else None, *a[1:])
    M['com.tlgdx.twelvelord.sql.a(Lcom/tlgdx/twelvelord/sqp;IIIIIIII)V'] = img_draw
    def tex_draw(em, o, a):
        t = em.o(a[1]) if isinstance(a[1], int) else a[1]
        em.rec.add('tex', t.f.get('_name') if t is not None else None, *a[2:])
    M['com.mh.sqdr.a(Lcom/tlgdx/twelvelord/sql;Lcom/badlogic/gdx/graphics/Texture;IIIIIII)V'] = tex_draw
    M['com.tlgdx.twelvelord.sqp.a()Lcom/badlogic/gdx/graphics/Texture;'] = lambda em, o, a: o.f.setdefault('_tex', em.obj('com.badlogic.gdx.graphics.Texture', _name=o.f.get('_name')))
    M['com.tlgdx.twelvelord.sqp.getWidth'] = lambda em, o, a: o.f['_w']
    M['com.tlgdx.twelvelord.sqp.getHeight'] = lambda em, o, a: o.f['_h']


def sqdx(e, sheet, path, divisor=4):
    import common
    du = common.fx(e, path)
    t = e.obj('com.tlgdx.twelvelord.sqp', _name=str(sheet))
    d = e.obj('com.mh.sqdx', a=du, b=t, c=divisor, d=1.0, e=1.0, f=e.arr('[I', [0, 0, 0, 0]), _sheet=sheet)
    return d


def fields(o, names):
    return {k: o.f.get(k) for k in names}


def force(e, key, addr, static=False, bare=False):
    """Route a Java method key 'cls.name(sig)' to a native address (when native_for is ambiguous)."""
    from emu import parse_sig
    sig = key[key.index('('):]
    types, rt = parse_sig(sig)
    def f(em, o, a):
        em.emit('  [forced native %x]' % addr)
        em.pending = (addr, em.h(o) if not static else key.split('.')[0], a, types, static, rt)
        return None
    e.methods[key] = f
    if bare: e.methods[key.split('.')[-1]] = f


def common_natives(e):
    force(e, 'com.mh.sqfa.a(Lcom/mh/sqdx;I)V', 0xc132bc, bare=True)
    force(e, 'com.mh.sqfa.a(Z)V', 0xc304c8, bare=True)
    force(e, 'com.mh.sqmx.b(I)I', 0x13e939c)
    force(e, 'com.mh.sqmx.c(I)I', 0x13e9cb4)
    force(e, 'com.mh.sqmx.d(II)I', 0x1494b00)
    force(e, 'com.mh.sqmx.e(II)I', 0x1495854)
    force(e, 'com.mh.sqmx.x()I', 0x13ebd14)


def run(e, fx, ticks, upd=0xc31af4, draw=0xc630d8, sql=None, stop_when_done=True, pre=None):
    """Draw before any update (tick 0), then update+draw per tick. Returns list of (tick, draws, F)."""
    sql = sql or e.obj('com.tlgdx.twelvelord.sql')
    out = []
    for t in range(ticks + 1):
        if t > 0:
            e.call(upd, fx)
        e.rec.draws = []
        e.call(draw, fx, sql)
        out.append((t, list(e.rec.draws), fx.f.get('F')))
        if stop_when_done and not fx.f.get('F'):
            break
    return out


def call(e, addr, this, *args, static=False, limit=20000000):
    """Emu.call with stack arguments beyond x7 / s7 (AAPCS64 Linux: 8-byte slots)."""
    from emu import STACK, ENV, TRAP
    uc = e.uc
    e.depth = 0; e.rets = {}; e.pending = None
    k = e.keyof(addr)
    if k and 'register_methods' not in e.syms.get(addr, ''):
        e.register(k, '.'.join(k.split('_')[:-1]))
    sp = STACK - 0x1000
    uc.reg_write(UC_ARM64_REG_X0, ENV)
    uc.reg_write(UC_ARM64_REG_X1, e.h(this) if not static else e.cls(this))
    xi, vi, stack = 2, 0, []
    for a in args:
        if isinstance(a, float):
            raw = struct.unpack('<I', struct.pack('<f', a))[0]
            if vi < 8: uc.reg_write(UC_ARM64_REG_S0 + vi, raw); vi += 1
            else: stack.append(raw)
        else:
            v = (e.h(a) if not isinstance(a, int) else a) & 0xffffffffffffffff
            if xi < 8: uc.reg_write(UC_ARM64_REG_X0 + xi, v); xi += 1
            else: stack.append(v)
    sp -= 8 * len(stack) + 64
    sp &= ~0xf
    for i, v in enumerate(stack):
        uc.mem_write(sp + 8 * i, struct.pack('<Q', v))
    uc.reg_write(UC_ARM64_REG_SP, sp)
    END = TRAP + 0xffff8
    uc.reg_write(UC_ARM64_REG_LR, END)
    e.trapnames[END] = '__end__'
    try:
        uc.emu_start(addr, END, count=limit)
    except Stop as s:
        e.emit('STOP %s' % s)
    except Exception as err:
        e.emit('UCERROR %s at %x' % (err, uc.reg_read(UC_ARM64_REG_PC)))
    return uc.reg_read(UC_ARM64_REG_X0)
