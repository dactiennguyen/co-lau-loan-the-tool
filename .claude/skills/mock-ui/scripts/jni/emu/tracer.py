import capstone, struct
from unicorn import UC_HOOK_CODE
from unicorn.arm64_const import *
CS = capstone.Cs(capstone.CS_ARCH_ARM64, capstone.CS_MODE_ARM)
CS.detail = True
ARITH = {'add', 'sub', 'mul', 'sdiv', 'udiv', 'neg', 'cmp', 'cmn', 'csel', 'csinc', 'csneg', 'csinv', 'cset', 'csetm', 'cinc', 'lsl', 'lsr', 'asr', 'and', 'orr', 'eor', 'madd', 'msub', 'smull', 'scvtf', 'ucvtf', 'fcvtzs', 'fcvtms', 'fcvtps', 'fcvtas', 'frintm', 'frintp', 'frinta', 'fmul', 'fadd', 'fsub', 'fdiv', 'fcmp', 'fcmpe', 'fcsel', 'fneg', 'fabs', 'sxtw', 'tst', 'mvn', 'bic', 'fmov', 'fcvt', 'smulh', 'umulh', 'sbfx', 'ubfx', 'ands', 'subs', 'adds', 'fmadd', 'fmsub', 'fsqrt', 'fmax', 'fmin', 'abs'}
def regid(name):
    n = name.upper()
    return getattr(__import__('unicorn.arm64_const', fromlist=['x']), 'UC_ARM64_REG_' + n, None)
def rval(uc, name):
    if name in ('wzr', 'xzr'): return 0
    rid = regid(name)
    if rid is None: return None
    v = uc.reg_read(rid)
    if name[0] == 'w': v &= 0xffffffff; return v - (1 << 32) if v >> 31 else v
    if name[0] == 's': return struct.unpack('<f', struct.pack('<I', v & 0xffffffff))[0]
    if name[0] == 'd': return struct.unpack('<d', struct.pack('<Q', v & 0xffffffffffffffff))[0]
    if name[0] == 'x': return v - (1 << 64) if v >> 63 else v
    return v
class Tracer:
    def __init__(self, e, ranges):
        self.e = e; self.ranges = ranges; self.cache = {}; self.out = []; self.pend = None; self.on = True
        for a, b in ranges:
            e.uc.hook_add(UC_HOOK_CODE, self.hook, begin=a, end=b)
        oemit = e.emit
        def emit(s):
            if self.on: self.out.append('@%d ' % self.e.depth + s)
            oemit(s)
        e.emit = emit
    def ins(self, uc, addr):
        i = self.cache.get(addr)
        if i is None:
            code = bytes(uc.mem_read(addr, 4))
            l = list(CS.disasm(code, addr))
            i = l[0] if l else None
            self.cache[addr] = i
        return i
    def hook(self, uc, addr, size, ud):
        if not self.on: return
        if getattr(self, 'pend2', None):
            a0, off, r0, r1 = self.pend2; self.pend2 = None
            self.out.append('%x   load L0x%x = %s ; load L0x%x = %s' % (a0, off, rval(uc, r0), off + 4, rval(uc, r1)))
        if self.pend:
            kind, a0, txt, dest, tgt = self.pend
            self.pend = None
            if kind == 'res':
                self.out.append('%x %s = %s' % (a0, txt, rval(uc, dest)))
            elif kind == 'br':
                self.out.append('%x %s %s' % (a0, txt, 'TAKEN' if addr == tgt else 'no'))
        i = self.ins(uc, addr)
        if i is None: return
        m = i.mnemonic
        ops = [o.strip() for o in i.op_str.split(',')]
        if m.startswith('b.') or m in ('cbz', 'cbnz', 'tbz', 'tbnz'):
            if m in ('cbz', 'cbnz', 'tbz', 'tbnz') and not ops[0].startswith('w'): return
            tgt = int(ops[-1].replace('#', ''), 16)
            txt = '%s %s' % (m, i.op_str) + (' [%s=%s]' % (ops[0], rval(uc, ops[0])) if m[0] in 'ct' else '')
            self.pend = ('br', addr, txt, None, tgt)
            return
        if getattr(self, 'locals', True) and m in ('stp', 'ldp') and ops[0].startswith('w') and len(ops) >= 3 and ops[2].startswith('[sp'):
            off = int(ops[3].rstrip(']').replace('#', ''), 16) if len(ops) > 3 else 0
            if m == 'stp':
                self.out.append('%x   L0x%x := %s ; L0x%x := %s' % (addr, off, rval(uc, ops[0]), off + 4, rval(uc, ops[1])))
            else:
                self.pend2 = (addr, off, ops[0], ops[1])
            return
        if getattr(self, 'locals', True) and m in ('str', 'ldr') and ops[0].startswith('w') and len(ops) >= 2 and ops[1].startswith('[sp'):
            off = ops[2].rstrip(']').replace('#', '') if len(ops) > 2 else '0'
            if m == 'str':
                self.out.append('%x   L%s := %s' % (addr, off, rval(uc, ops[0])))
            else:
                self.pend = ('res', addr, '  load L%s' % off, ops[0], None)
            return
        if m in ARITH:
            regs = [o for o in ops if o and o[0] in ('wsdx' if getattr(self, 'xregs', False) else 'wsd') and (o[1:].isdigit() or o in ('wzr',))]
            if not regs: return
            if m in ('cmp', 'cmn', 'tst', 'fcmp', 'fcmpe'):
                srcs = regs
                self.out.append('%x %s %s  [%s]' % (addr, m, i.op_str, ', '.join('%s=%s' % (r, rval(uc, r)) for r in srcs)))
            else:
                srcs = regs[1:]
                self.pend = ('res', addr, '%s %s  [%s]' % (m, i.op_str, ', '.join('%s=%s' % (r, rval(uc, r)) for r in srcs)), regs[0], None)
