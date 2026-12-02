import sys, os, struct
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import emu as E
from unicorn.arm64_const import *

class Emu2(E.Emu):
    regmap = {}
    def _jni(self, uc, addr, size, ud):
        i = (addr - E.JNITRAP) // 4
        if i == 215:
            x = [uc.reg_read(UC_ARM64_REG_X0 + k) for k in range(4)]
            cn = self.clsname(x[1])
            for k in range(x[3] & 0xffffffff):
                n, s, fp = struct.unpack('<QQQ', uc.mem_read(x[2] + 24 * k, 24))
                self.regmap[(cn, self.cstr(n), self.cstr(s))] = fp
            uc.reg_write(UC_ARM64_REG_X0, 0)
            return
        return super()._jni(uc, addr, size, ud)
    def invoke(self, kind, objh, mid, args):
        self._cur = self.ids.get(mid, ('?', '?', '?', '()V'))
        return super().invoke(kind, objh, mid, args)
    def native_for(self, cls, name, types, static):
        cur = getattr(self, '_cur', None)
        if cur and cur[2] == name:
            a = self.regmap.get((cls, name, cur[3]))
            if a: return a
            return None
        return super().native_for(cls, name, types, static)
    def _trap(self, uc, addr, size, ud):
        name = self.trapnames.get(addr, '?')
        if 'native_jvm5utils' in name and ('astore' in name or 'aload' in name):
            x = [uc.reg_read(UC_ARM64_REG_X0 + i) for i in range(4)]
            o = self.o(x[1]); i = x[2] & 0xffffffff
            if i >= 0x80000000: i -= 1 << 32
            if o is None or o.arr is None:
                raise E.Stop('array null in %s' % name)
            if 'astore' in name:
                v = x[3] & 0xffffffff
                if name.find('bastore') >= 0: v &= 0xff
                o.arr[i] = v
                self.emit('ASTORE %s[%d]=%d' % (o.cls, i, v))
            else:
                v = o.arr[i]
                if 'baload' in name and o.cls != '[Z' and o.cls != '[Boolean' and v > 127: v -= 256
                self.emit('ALOAD %s[%d]=%d' % (o.cls, i, v))
                uc.reg_write(UC_ARM64_REG_X0, v & 0xffffffffffffffff)
            return
        if 'create_array_value' in name:
            x = [uc.reg_read(UC_ARM64_REG_X0 + i) for i in range(4)]
            n = x[1] & 0xffffffff
            o = self.arr('[?', [0] * n); r = self.h(o)
            self.emit('NEWARR %d' % n)
            uc.reg_write(UC_ARM64_REG_X0, r)
            return
        return super()._trap(uc, addr, size, ud)

def make(quiet=True):
    e = Emu2(quiet=quiet)
    e.recurse = True
    e.register_all()
    q = e.quiet; e.quiet = True
    for a, n in sorted(e.syms.items()):
        if 'special_clinit' in n and any(('__ngen_com_mh_%s_' % c) in n for c in ('sqlp', 'sqcf')):
            e.call(a, 0, 0, 'x')
    e.quiet = q; e.log = []
    return e

def hook(e, key, addr, types, rt='V', static=False):
    def f(em, o, args):
        return em.nested(addr, em.h(o) if not static else o, args, types, static, rt)
    e.methods[key] = f
