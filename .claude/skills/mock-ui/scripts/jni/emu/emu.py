"""JNI emulator for libgdx-flashds.so natives: run one native method with fake objects, log every JNI call.

Usage from a scenario script:
    from emu import Emu
    e = Emu()
    this = e.obj('com.mh.sqew', b=e.obj('com.mh.sqfa'))
    e.call(0xbebe34, this, 2)            # args after (env, this) as python ints/floats/handles
"""
import struct, sys, os, re
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'py'))
from unicorn import *
from unicorn.arm64_const import *
from elftools.elf.elffile import ELFFile
from elftools.elf.relocation import RelocationSection

SO = '/Volumes/D/TEST/co-lau-loan-the/captures/apk-1.1.2-vc9/lib/libgdx-flashds.so'
TRAP = 0x20000000
JNITRAP = 0x21000000
HEAP = 0x30000000
STACK = 0x40000000
ENV = 0x48000000
TLS = 0x49000000
HBASE = 0x7000

TYPES = ['Object', 'Boolean', 'Byte', 'Char', 'Short', 'Int', 'Long', 'Float', 'Double', 'Void']
JNI = {4: 'GetVersion', 6: 'FindClass', 10: 'GetSuperclass', 11: 'IsAssignableFrom', 13: 'Throw', 14: 'ThrowNew',
       15: 'ExceptionOccurred', 16: 'ExceptionDescribe', 17: 'ExceptionClear', 18: 'FatalError',
       19: 'PushLocalFrame', 20: 'PopLocalFrame', 21: 'NewGlobalRef', 22: 'DeleteGlobalRef', 23: 'DeleteLocalRef',
       24: 'IsSameObject', 25: 'NewLocalRef', 26: 'EnsureLocalCapacity', 27: 'AllocObject', 28: 'NewObject',
       29: 'NewObjectV', 30: 'NewObjectA', 31: 'GetObjectClass', 32: 'IsInstanceOf', 33: 'GetMethodID',
       94: 'GetFieldID', 113: 'GetStaticMethodID', 144: 'GetStaticFieldID', 164: 'GetStringLength',
       167: 'NewStringUTF', 168: 'GetStringUTFLength', 169: 'GetStringUTFChars', 170: 'ReleaseStringUTFChars',
       171: 'GetArrayLength', 172: 'NewObjectArray', 173: 'GetObjectArrayElement', 174: 'SetObjectArrayElement',
       215: 'RegisterNatives', 217: 'MonitorEnter', 218: 'MonitorExit', 228: 'ExceptionCheck',
       21 + 0: 'NewGlobalRef'}
for i, t in enumerate(TYPES):
    JNI[34 + 3 * i] = 'Call%sMethod' % t
    JNI[35 + 3 * i] = 'Call%sMethodV' % t
    JNI[36 + 3 * i] = 'Call%sMethodA' % t
    JNI[64 + 3 * i] = 'CallNonvirtual%sMethod' % t
    JNI[65 + 3 * i] = 'CallNonvirtual%sMethodV' % t
    JNI[66 + 3 * i] = 'CallNonvirtual%sMethodA' % t
    JNI[114 + 3 * i] = 'CallStatic%sMethod' % t
    JNI[115 + 3 * i] = 'CallStatic%sMethodV' % t
    JNI[116 + 3 * i] = 'CallStatic%sMethodA' % t
for i, t in enumerate(TYPES[:9]):
    JNI[95 + i] = 'Get%sField' % t
    JNI[104 + i] = 'Set%sField' % t
    JNI[145 + i] = 'GetStatic%sField' % t
    JNI[154 + i] = 'SetStatic%sField' % t
for i, t in enumerate(TYPES[1:9]):
    JNI[175 + i] = 'New%sArray' % t
    JNI[183 + i] = 'Get%sArrayElements' % t
    JNI[191 + i] = 'Release%sArrayElements' % t
    JNI[199 + i] = 'Get%sArrayRegion' % t
    JNI[207 + i] = 'Set%sArrayRegion' % t


class Stop(Exception):
    pass


class Obj:
    def __init__(self, cls, fields=None, arr=None, s=None):
        self.cls = cls
        self.f = dict(fields or {})
        self.arr = arr
        self.s = s

    def __repr__(self):
        if self.s is not None: return repr(self.s)
        if self.arr is not None: return '%s%s' % (self.cls, self.arr if len(self.arr) < 24 else '[%d]' % len(self.arr))
        return '<%s>' % self.cls


def parse_sig(sig):
    m = re.match(r'\((.*)\)(.*)', sig or '')
    if not m: return [], 'V'
    a, out, i = m.group(1), [], 0
    while i < len(a):
        j = i
        while a[j] == '[': j += 1
        if a[j] == 'L': j = a.index(';', j)
        out.append(a[i:j + 1])
        i = j + 1
    return out, m.group(2)


class Emu:
    def __init__(self, quiet=False):
        self.quiet = quiet
        self.trace_wrappers = False
        self.recurse = False
        self.pending = None
        self.rets = {}
        self.maxdepth = 6
        self.registered = set()
        self.uc = Uc(UC_ARCH_ARM64, UC_MODE_ARM)
        self.objs = {}
        self.byname = {}
        self.classes = {}
        self.ids = {}
        self.heap = HEAP
        self.log = []
        self.methods = {}  # 'cls.name' or 'name' -> value / callable(emu, this, args)
        self.statics = {}  # 'cls.name' -> value
        self.depth = 0
        self.natives = {}
        self.instance_of = {}
        f = open(SO, 'rb')
        elf = ELFFile(f)
        data = open(SO, 'rb').read()
        for s in elf.iter_segments():
            if s['p_type'] != 'PT_LOAD': continue
            lo = s['p_vaddr'] & ~0xfff
            hi = (s['p_vaddr'] + s['p_memsz'] + 0xfff) & ~0xfff
            try:
                self.uc.mem_map(lo, hi - lo)
            except UcError:
                pass
            self.uc.mem_write(s['p_vaddr'], data[s['p_offset']:s['p_offset'] + s['p_filesz']])
        ds = elf.get_section_by_name('.dynsym')
        self.traps = {}
        self.trapnames = {}
        ntrap = 0
        for sec in elf.iter_sections():
            if not isinstance(sec, RelocationSection): continue
            for r in sec.iter_relocations():
                t, off = r['r_info_type'], r['r_offset']
                if t == 1027:
                    v = r['r_addend']
                else:
                    sym = ds.get_symbol(r['r_info_sym'])
                    name = sym.name
                    if sym['st_shndx'] == 'SHN_UNDEF' or name.startswith('_ZN7JNIEnv_') or name.startswith('_ZN10native_jvm5utils'):
                        if name not in self.traps:
                            self.traps[name] = TRAP + ntrap * 8
                            self.trapnames[TRAP + ntrap * 8] = name
                            ntrap += 1
                        v = self.traps[name]
                    else:
                        v = sym['st_value'] + r['r_addend']
                self.uc.mem_write(off, struct.pack('<Q', v))
        self.uc.mem_map(TRAP, 0x100000)
        self.uc.mem_write(TRAP, b'\xc0\x03\x5f\xd6' * (0x100000 // 4))
        self.uc.mem_map(JNITRAP, 0x10000)
        self.uc.mem_write(JNITRAP, b'\xc0\x03\x5f\xd6' * (0x10000 // 4))
        self.uc.mem_map(HEAP, 0x4000000)
        self.uc.mem_map(STACK - 0x200000, 0x200000)
        self.uc.mem_map(ENV, 0x10000)
        self.uc.mem_map(TLS, 0x10000)
        self.uc.mem_write(ENV, struct.pack('<Q', ENV + 0x100))
        self.uc.mem_write(ENV + 0x100, b''.join(struct.pack('<Q', JNITRAP + i * 4) for i in range(240)))
        self.uc.reg_write(UC_ARM64_REG_TPIDR_EL0, TLS)
        self.uc.mem_write(TLS + 0x28, struct.pack('<Q', 0x1234567890abcdef))
        self.uc.hook_add(UC_HOOK_CODE, self._trap, begin=TRAP, end=TRAP + 0x100000)
        self.uc.hook_add(UC_HOOK_CODE, self._jni, begin=JNITRAP, end=JNITRAP + 0x10000)
        self.syms = {}
        for s in ds.iter_symbols():
            if s['st_value'] and s['st_info']['type'] == 'STT_FUNC':
                self.syms[s['st_value']] = s.name

    # ----- objects
    def h(self, o):
        if o is None: return 0
        if isinstance(o, int): return o
        for k, v in self.objs.items():
            if v is o: return k
        k = HBASE * 0x10000 + len(self.objs) * 16 + 16
        self.objs[k] = o
        return k

    def o(self, h):
        return self.objs.get(h)

    def obj(self, cls, **fields):
        o = Obj(cls, fields)
        self.h(o)
        return o

    def arr(self, cls, items):
        o = Obj(cls, arr=list(items))
        self.h(o)
        return o

    def string(self, s):
        o = Obj('java.lang.String', s=s)
        self.h(o)
        return o

    def cls(self, name):
        name = name.replace('/', '.')
        if name not in self.classes:
            self.classes[name] = self.obj('java.lang.Class', name=name)
        return self.h(self.classes[name])

    def clsname(self, h):
        o = self.o(h)
        return o.f.get('name') if o is not None and o.cls == 'java.lang.Class' else None

    def ident(self, kind, cls, name, sig):
        key = (kind, cls, name, sig)
        for k, v in self.ids.items():
            if v == key: return k
        k = 0x60000000 + len(self.ids) * 8 + 8
        self.ids[k] = key
        return k

    def alloc(self, n):
        a = self.heap
        self.heap += (n + 15) & ~15
        return a

    def cstr(self, a):
        b = bytearray()
        while True:
            c = self.uc.mem_read(a + len(b), 64)
            i = c.find(0)
            if i >= 0:
                b += c[:i]
                return b.decode('utf-8', 'replace')
            b += c

    def emit(self, s):
        self.log.append(s)
        if not self.quiet: print('  ' * self.depth + s)

    # ----- value conversion
    def show(self, v, t='I'):
        if t and t[0] in 'L[':
            o = self.o(v)
            return 'null' if v == 0 else repr(o) if o is not None else hex(v)
        return repr(v)

    def ret(self, uc, t, v):
        if t in ('F',):
            uc.reg_write(UC_ARM64_REG_S0, struct.unpack('<I', struct.pack('<f', float(v)))[0])
        elif t == 'D':
            uc.reg_write(UC_ARM64_REG_D0, struct.unpack('<Q', struct.pack('<d', float(v)))[0])
        elif t[0] in 'L[':
            uc.reg_write(UC_ARM64_REG_X0, self.h(v) if v is not None else 0)
        elif t == 'V':
            pass
        else:
            uc.reg_write(UC_ARM64_REG_X0, int(v) & 0xffffffffffffffff)

    def read_args(self, uc, sig, xi, vi=0, va=None, arr=None):
        types, rt = parse_sig(sig)
        out = []
        if arr is not None:
            for k, t in enumerate(types):
                raw = struct.unpack('<Q', uc.mem_read(arr + 8 * k, 8))[0]
                out.append(self.conv(raw, t, True))
            return out, rt
        if va is not None:
            stack, grtop, vrtop, groff, vroff = struct.unpack('<QQQii', uc.mem_read(va, 32))
            for t in types:
                if t in 'FD':
                    if vroff < 0:
                        raw = struct.unpack('<d', uc.mem_read(vrtop + vroff, 8))[0]; vroff += 16
                    else:
                        raw = struct.unpack('<d', uc.mem_read(stack, 8))[0]; stack += 8
                    out.append(raw)
                else:
                    if groff < 0:
                        raw = struct.unpack('<Q', uc.mem_read(grtop + groff, 8))[0]; groff += 8
                    else:
                        raw = struct.unpack('<Q', uc.mem_read(stack, 8))[0]; stack += 8
                    out.append(self.conv(raw, t))
            return out, rt
        sp = uc.reg_read(UC_ARM64_REG_SP)
        for t in types:
            if t in 'FD':
                if vi < 8:
                    raw = uc.reg_read(UC_ARM64_REG_D0 + vi); vi += 1
                    out.append(struct.unpack('<d', struct.pack('<Q', raw))[0])
                else:
                    out.append(struct.unpack('<d', uc.mem_read(sp, 8))[0]); sp += 8
            else:
                if xi < 8:
                    raw = uc.reg_read(UC_ARM64_REG_X0 + xi); xi += 1
                else:
                    raw = struct.unpack('<Q', uc.mem_read(sp, 8))[0]; sp += 8
                out.append(self.conv(raw, t))
        return out, rt

    def conv(self, raw, t, jvalue=False):
        if t in 'ZBCSI':
            v = raw & 0xffffffff
            if t == 'Z': return v & 0xff
            if t == 'B': v &= 0xff; return v - 256 if v > 127 else v
            return v - (1 << 32) if v >> 31 else v
        if t == 'J': return raw - (1 << 64) if raw >> 63 else raw
        if t == 'F' and jvalue: return struct.unpack('<f', struct.pack('<I', raw & 0xffffffff))[0]
        if t == 'D' and jvalue: return struct.unpack('<d', struct.pack('<Q', raw))[0]
        return raw

    # ----- method dispatch
    def invoke(self, kind, objh, mid, args):
        _, cls, name, sig = self.ids.get(mid, ('?', '?', '?', '()V'))
        o = self.o(objh)
        ocls = o.cls if o is not None else cls
        types, rt = parse_sig(sig)
        sargs = ', '.join(self.show(a, t) for a, t in zip(args, types))
        who = 'static ' + cls if kind == 'static' else self.show(objh, 'L')
        for key in ('%s.%s%s' % (ocls, name, sig), '%s.%s' % (ocls, name), '%s.%s%s' % (cls, name, sig), '%s.%s' % (cls, name), name + sig, name):
            if key in self.methods:
                v = self.methods[key]
                break
        else:
            v = None
        skip = v == 'skip'
        if skip: v = None
        self.emit('CALL %s.%s%s(%s)' % (who, name, sig, sargs))
        if v is None and not skip and self.recurse and self.depth < self.maxdepth:
            cands = []
            for c0 in (ocls, cls):
                c1 = c0
                while c1 and c1 not in cands:
                    cands.append(c1); c1 = self.superclass(c1)
            if kind == 'static' and (not cls or cls == '?' or cls.startswith('class@')): cands.append(self.caller_class())
            for c in cands:
                if not c: continue
                a = self.native_for(c, name, types, kind == 'static')
                if a:
                    self.emit('  [native %x]' % a)
                    self.pending = (a, objh if kind != 'static' else c, args, types, kind == 'static', rt)
                    return 0, rt
        if callable(v):
            self.depth += 1
            v = v(self, o, args)
            self.depth -= 1
        if rt != 'V' and v is not None:
            self.emit('  -> %s' % self.show(self.h(v) if not isinstance(v, (int, float)) else v, rt))
        if v is None:
            v = 0
        return v, rt

    # ----- hooks
    def _trap(self, uc, addr, size, ud):
        name = self.trapnames.get(addr, '?')
        if name == '__ret__':
            lr, rt = self.rets.pop(addr)
            self.depth -= 1
            if rt != 'V':
                if rt == 'F': v = struct.unpack('<f', struct.pack('<I', uc.reg_read(UC_ARM64_REG_S0) & 0xffffffff))[0]
                elif rt[0] in 'L[': v = uc.reg_read(UC_ARM64_REG_X0)
                else: v = self.conv(uc.reg_read(UC_ARM64_REG_X0), rt)
                self.emit('  => %s' % self.show(v, rt))
            uc.reg_write(UC_ARM64_REG_PC, lr)
            return
        if name == '__end__':
            return
        x = [uc.reg_read(UC_ARM64_REG_X0 + i) for i in range(8)]
        r = 0
        if name in ('malloc',):
            r = self.alloc(x[0])
        elif name == 'posix_memalign':
            a = self.alloc(x[2]); uc.mem_write(x[0], struct.pack('<Q', a))
        elif name == 'realloc':
            r = self.alloc(x[1])
            if x[0]: uc.mem_write(r, bytes(uc.mem_read(x[0], x[1])))
        elif name in ('memcpy', 'memmove', '__memmove_chk'):
            if x[2]: uc.mem_write(x[0], bytes(uc.mem_read(x[1], x[2])))
            r = x[0]
        elif name == 'memset':
            if x[2]: uc.mem_write(x[0], bytes([x[1] & 0xff]) * x[2])
            r = x[0]
        elif name in ('strlen', '__strlen_chk'):
            r = len(self.cstr(x[0]).encode())
        elif name == 'memcmp':
            a, b = bytes(uc.mem_read(x[0], x[2])), bytes(uc.mem_read(x[1], x[2]))
            r = (a > b) - (a < b)
        elif name == 'strcmp':
            a, b = self.cstr(x[0]), self.cstr(x[1]); r = (a > b) - (a < b)
        elif name == 'fmodf':
            import math
            a = struct.unpack('<f', struct.pack('<I', uc.reg_read(UC_ARM64_REG_S0) & 0xffffffff))[0]
            b = struct.unpack('<f', struct.pack('<I', uc.reg_read(UC_ARM64_REG_S1) & 0xffffffff))[0]
            uc.reg_write(UC_ARM64_REG_S0, struct.unpack('<I', struct.pack('<f', math.fmod(a, b)))[0])
            r = None
        elif name in ('__stack_chk_fail', 'abort', '__cxa_throw'):
            raise Stop(name)
        elif name.startswith('_ZN7JNIEnv_'):
            r = self._wrapper(uc, name, x)
        elif 'get_class_from_object' in name:
            o = self.o(x[1]); r = self.cls(o.cls if o else 'java.lang.Object')
        elif 'get_classloader_from_class' in name:
            r = self.h(self.obj('java.lang.ClassLoader'))
        elif 'find_class_wo_static' in name:
            o = self.o(x[2]); r = self.cls(o.s if o is not None and o.s is not None else '?')
        elif 'get_interned' in name:
            r = x[1]
        elif 'clear_refs' in name:
            r = 0
        elif 'throw_re' in name:
            raise Stop('throw_re %s %s' % (self.cstr(x[1]) if x[1] else '', self.cstr(x[2]) if x[2] else ''))
        elif name.startswith('pthread') or name in ('free', 'fflush', 'fprintf', '__cxa_atexit', 'sched_yield', 'nanosleep'):
            r = 0
        else:
            self.emit('IMPORT %s' % name)
        if r is not None:
            uc.reg_write(UC_ARM64_REG_X0, r & 0xffffffffffffffff)

    def _wrapper(self, uc, name, x):
        m = re.match(r'_ZN7JNIEnv_(\d+)(\w+)', name)
        fn = m.group(2)[:int(m.group(1))]
        if self.trace_wrappers: self.emit('W %s x1=%x x2=%x x3=%x' % (fn, x[1], x[2], x[3]))
        if fn.startswith('CallNonvirtual'):
            objh, clsh, mid = x[1], x[2], x[3]
            args, rt = self.read_args(uc, self.ids.get(mid, (0, 0, 0, '()V'))[3], 4)
            v, rt = self.invoke('nonvirtual', objh, mid, args)
        elif fn.startswith('CallStatic'):
            clsh, mid = x[1], x[2]
            args, rt = self.read_args(uc, self.ids.get(mid, (0, 0, 0, '()V'))[3], 3)
            v, rt = self.invoke('static', 0, mid, args)
        elif fn.startswith('Call'):
            objh, mid = x[1], x[2]
            args, rt = self.read_args(uc, self.ids.get(mid, (0, 0, 0, '()V'))[3], 3)
            v, rt = self.invoke('virtual', objh, mid, args)
        elif fn == 'NewObject':
            clsh, mid = x[1], x[2]
            args, rt = self.read_args(uc, self.ids.get(mid, (0, 0, 0, '()V'))[3], 3)
            return self._new(clsh, mid, args)
        else:
            self.emit('WRAPPER %s' % fn)
            return 0
        if self.pending:
            self.redirect(uc)
            return None
        self.ret(uc, rt, v)
        return None if rt in ('F', 'D', 'V') else (self.h(v) if not isinstance(v, (int, float)) else int(v))

    def _new(self, clsh, mid, args):
        cn = self.clsname(clsh) or ('class@%x' % clsh)
        _, _, name, sig = self.ids.get(mid, (0, 0, 0, '()V'))
        types, _ = parse_sig(sig)
        o = self.obj(cn)
        o.f['<args>'] = args
        self.emit('NEW %s%s(%s) -> #%x' % (cn, sig, ', '.join(self.show(a, t) for a, t in zip(args, types)), self.h(o) & 0xfffff))
        key = str(cn) + '.<init>'
        if key in self.methods: self.methods[key](self, o, args)
        return self.h(o)

    def field(self, objh, fid, static=False):
        _, cls, name, sig = self.ids.get(fid, ('?', '?', '?', 'I'))
        if static:
            key = '%s.%s' % (cls, name)
            v = self.statics.get(key)
            return v, sig, key
        o = self.o(objh)
        if o is None:
            return None, sig, name
        return o.f.get(name), sig, name

    def _jni(self, uc, addr, size, ud):
        i = (addr - JNITRAP) // 4
        fn = JNI.get(i, 'jni#%d' % i)
        x = [uc.reg_read(UC_ARM64_REG_X0 + k) for k in range(8)]
        r = 0
        if fn in ('ExceptionCheck', 'ExceptionOccurred', 'ExceptionClear', 'ExceptionDescribe', 'DeleteLocalRef',
                  'DeleteGlobalRef', 'MonitorEnter', 'MonitorExit', 'EnsureLocalCapacity', 'PushLocalFrame',
                  'ReleaseStringUTFChars'):
            r = 0
        elif fn in ('NewGlobalRef', 'NewLocalRef') or i == 226:
            r = x[1]
        elif fn == 'PopLocalFrame':
            r = x[1]
        elif fn == 'FindClass':
            r = self.cls(self.cstr(x[1]))
        elif fn == 'GetObjectClass':
            o = self.o(x[1])
            r = self.cls(o.cls if o else 'java.lang.Object')
        elif fn == 'IsInstanceOf':
            o = self.o(x[1]); cn = self.clsname(x[2])
            r = 1 if o is not None and (o.cls == cn or self.instance_of.get((o.cls, cn))) else 0
            self.emit('INSTANCEOF %s %s -> %d' % (self.show(x[1], 'L'), cn, r))
        elif fn == 'IsSameObject':
            r = 1 if x[1] == x[2] else 0
        elif fn in ('GetMethodID', 'GetStaticMethodID', 'GetFieldID', 'GetStaticFieldID'):
            r = self.ident(fn, self.clsname(x[1]), self.cstr(x[2]), self.cstr(x[3]))
        elif fn == 'AllocObject':
            o = self.obj(self.clsname(x[1])); r = self.h(o)
            self.emit('ALLOC %s -> #%x' % (o.cls, r & 0xfffff))
        elif fn in ('NewObject', 'NewObjectV', 'NewObjectA'):
            sig = self.ids.get(x[2], (0, 0, 0, '()V'))[3]
            if fn == 'NewObjectV': args, _ = self.read_args(uc, sig, 0, va=x[3])
            elif fn == 'NewObjectA': args, _ = self.read_args(uc, sig, 0, arr=x[3])
            else: args, _ = self.read_args(uc, sig, 3)
            r = self._new(x[1], x[2], args)
        elif fn.startswith('Call'):
            kind = 'nonvirtual' if 'Nonvirtual' in fn else 'static' if 'Static' in fn else 'virtual'
            base = 4 if kind == 'nonvirtual' else 3
            mid = x[base - 1]
            objh = x[1] if kind != 'static' else 0
            sig = self.ids.get(mid, (0, 0, 0, '()V'))[3]
            if fn.endswith('V'): args, _ = self.read_args(uc, sig, 0, va=x[base])
            elif fn.endswith('A'): args, _ = self.read_args(uc, sig, 0, arr=x[base])
            else: args, _ = self.read_args(uc, sig, base)
            v, rt = self.invoke(kind, objh, mid, args)
            if self.pending:
                self.redirect(uc)
                return
            self.ret(uc, rt, v)
            return
        elif re.match(r'Get(Static)?\w+Field$', fn):
            static = 'Static' in fn
            v, sig, key = self.field(x[1] if not static else 0, x[2], static)
            if not static and self.o(x[1]) is None:
                self.emit('GETFIELD on null/unknown %s .%s' % (hex(x[1]), key))
            self.emit('GET %s.%s = %s' % ('static' if static else self.show(x[1], 'L'), key, self.show(self.h(v) if v is not None and not isinstance(v, (int, float)) else (v or 0), sig)))
            if v is None: v = 0
            self.ret(uc, sig, v)
            return
        elif re.match(r'Set(Static)?\w+Field$', fn):
            static = 'Static' in fn
            _, cls, name, sig = self.ids.get(x[2], ('?', '?', '?', 'I'))
            if sig in 'FD':
                raw = uc.reg_read(UC_ARM64_REG_D0 if sig == 'D' else UC_ARM64_REG_S0)
                val = struct.unpack('<d', struct.pack('<Q', raw))[0] if sig == 'D' else struct.unpack('<f', struct.pack('<I', raw & 0xffffffff))[0]
            else:
                val = self.conv(x[3], sig)
            if static:
                self.statics['%s.%s' % (cls, name)] = val
                self.emit('SET static %s.%s = %s' % (cls, name, self.show(val, sig)))
            else:
                o = self.o(x[1])
                if o is not None: o.f[name] = val
                self.emit('SET %s.%s = %s' % (self.show(x[1], 'L'), name, self.show(val, sig)))
        elif fn == 'NewStringUTF':
            r = self.h(self.string(self.cstr(x[1])))
        elif fn == 'GetStringUTFChars':
            s = self.o(x[1]).s.encode() + b'\0'
            r = self.alloc(len(s)); uc.mem_write(r, s)
        elif fn in ('GetStringLength', 'GetStringUTFLength'):
            r = len(self.o(x[1]).s)
        elif fn == 'GetArrayLength':
            o = self.o(x[1]); r = len(o.arr) if o is not None and o.arr is not None else 0
            self.emit('LEN %s = %d' % (self.show(x[1], '['), r))
        elif fn == 'GetObjectArrayElement':
            o = self.o(x[1]); v = o.arr[x[2] & 0xffffffff] if o and o.arr is not None and (x[2] & 0xffffffff) < len(o.arr) else None
            r = self.h(v) if v is not None else 0
            self.emit('ELEM %s[%d] = %s' % (self.show(x[1], '['), x[2] & 0xffffffff, self.show(r, 'L')))
        elif fn == 'SetObjectArrayElement':
            o = self.o(x[1]); o.arr[x[2] & 0xffffffff] = self.o(x[3])
            self.emit('SETELEM %s[%d] = %s' % (self.show(x[1], '['), x[2] & 0xffffffff, self.show(x[3], 'L')))
        elif fn == 'NewObjectArray':
            r = self.h(self.arr('[' + (self.clsname(x[2]) or '?'), [None] * (x[1] & 0xffffffff)))
        elif re.match(r'New\w+Array$', fn):
            r = self.h(self.arr('[' + fn[3:-5], [0] * (x[1] & 0xffffffff)))
            self.emit('NEWARRAY %s[%d]' % (fn[3:-5], x[1] & 0xffffffff))
        elif re.match(r'Get\w+ArrayRegion$', fn):
            t = fn[3:-11]
            o = self.o(x[1]); start, n, buf = x[2] & 0xffffffff, x[3] & 0xffffffff, x[4]
            fmt, sz = {'Int': ('<i', 4), 'Boolean': ('<B', 1), 'Byte': ('<b', 1), 'Short': ('<h', 2), 'Char': ('<H', 2),
                       'Long': ('<q', 8), 'Float': ('<f', 4), 'Double': ('<d', 8)}[t]
            vals = o.arr[start:start + n] if o is not None else []
            for k, v in enumerate(vals): uc.mem_write(buf + k * sz, struct.pack(fmt, v))
            self.emit('REGION %s[%d:%d] = %s' % (self.show(x[1], '['), start, start + n, vals))
        elif re.match(r'Set\w+ArrayRegion$', fn):
            t = fn[3:-11]
            o = self.o(x[1]); start, n, buf = x[2] & 0xffffffff, x[3] & 0xffffffff, x[4]
            fmt, sz = {'Int': ('<i', 4), 'Boolean': ('<B', 1), 'Byte': ('<b', 1), 'Short': ('<h', 2), 'Char': ('<H', 2),
                       'Long': ('<q', 8), 'Float': ('<f', 4), 'Double': ('<d', 8)}[t]
            vals = [struct.unpack(fmt, uc.mem_read(buf + k * sz, sz))[0] for k in range(n)]
            if o is not None: o.arr[start:start + n] = vals
            self.emit('SETREGION %s[%d:%d] = %s' % (self.show(x[1], '['), start, start + n, vals))
        elif fn in ('Throw', 'ThrowNew'):
            raise Stop('%s %s' % (fn, self.cstr(x[2]) if fn == 'ThrowNew' else ''))
        elif fn == 'FatalError':
            raise Stop('FatalError ' + self.cstr(x[1]))
        else:
            self.emit('JNI %s' % fn)
        uc.reg_write(UC_ARM64_REG_X0, r & 0xffffffffffffffff)

    def register_all(self):
        q, self.quiet = self.quiet, True
        for a, n in list(self.syms.items()):
            if 'register_methods' in n:
                k = self.keyof(a)
                if k: self.register(k, '.'.join(k.split('_')[:-1]))
        self.quiet = q
        self.log = []

    def register(self, key, clsname):
        if key in self.registered: return
        self.registered.add(key)
        for a, n in self.syms.items():
            if ('__ngen_%s' % key) in n and ('register_methods' in n):
                q, self.quiet = self.quiet, True
                self.call(a, clsname, static=True)
                self.quiet = q

    # ----- run
    def native_index(self):
        if hasattr(self, '_nidx'): return self._nidx
        idx = {}
        for a, n in self.syms.items():
            m = re.search(r'classes(\d+)(__ngen_\w+)', n)
            if not m: continue
            key = m.group(2)[:int(m.group(1))][len('__ngen_'):]
            rest = m.group(2)[int(m.group(1)):]
            mm = re.match(r'(\d+)__ngen_native_(\w+)', rest)
            if not mm: continue
            l = int(mm.group(1)); meth = ('__ngen_native_' + mm.group(2))[len('__ngen_native_'):l]
            tail = mm.group(2)[l - len('__ngen_native_'):]
            name = re.sub(r'\d+$', '', meth)
            cls = '.'.join(key.split('_')[:-1])
            static = 'P7_jclass' in tail.split('JNIEnv_', 1)[-1][:12]
            ps = tail.split('JNIEnv_', 1)[-1]
            ps = re.sub(r'^P8_jobject|^P7_jclass', '', ps)
            kinds = []
            for t in re.findall(r'P8_jobject|P7_jarray|P7_jclass|P8_jstring|P10_jbyteArray|P9_jintArray|S\d*_|[ifhdlxjsatb]', ps):
                kinds.append('i' if t in 'ihsatbj' else 'f' if t == 'f' else 'd' if t == 'd' else 'x' if t in 'xl' else 'L')
            idx.setdefault((cls, name, static), []).append((a, kinds))
        self._nidx = idx
        return idx

    def superclass(self, c):
        if not hasattr(self, '_sup'): self._sup = {}
        if c in self._sup: return self._sup[c]
        r = None
        try:
            src = open('/Volumes/D/TEST/co-lau-loan-the/captures/apk-1.1.2-vc9/jadx/sources/' + c.replace('.', '/') + '.java').read()
            m = re.search(r'class \w+ extends ([\w.]+)', src)
            if m:
                r = m.group(1)
                if '.' not in r: r = c.rsplit('.', 1)[0] + '.' + r
        except Exception:
            pass
        self._sup[c] = r
        return r

    def caller_class(self):
        import bisect
        if not hasattr(self, '_sorted'): self._sorted = sorted(self.syms)
        lr = self.uc.reg_read(UC_ARM64_REG_LR)
        i = bisect.bisect_right(self._sorted, lr) - 1
        k = self.keyof(self._sorted[i]) if i >= 0 else None
        return '.'.join(k.split('_')[:-1]) if k else None

    def native_for(self, cls, name, types, static):
        want = ['f' if t == 'F' else 'd' if t == 'D' else 'x' if t == 'J' else 'L' if t[0] in 'L[' else 'i' for t in types]
        for st in ((static,) if static is not None else (False, True)):
            c = self.native_index().get((cls, name, st), [])
            hits = [a for a, k in c if k == want]
            if len(hits) == 1: return hits[0]
        return None

    def redirect(self, uc):
        addr, this, args, types, static, rt = self.pending
        self.pending = None
        k = self.keyof(addr)
        if k and k not in self.registered:
            self.emit('  [needs register %s: not supported mid-run]' % k)
        uc.reg_write(UC_ARM64_REG_X0, ENV)
        uc.reg_write(UC_ARM64_REG_X1, self.cls(this) if static else (self.h(this) if not isinstance(this, int) else this))
        xi, vi = 2, 0
        for a, t in zip(args, types):
            if t in 'FD':
                if t == 'F': uc.reg_write(UC_ARM64_REG_S0 + vi, struct.unpack('<I', struct.pack('<f', a))[0])
                else: uc.reg_write(UC_ARM64_REG_D0 + vi, struct.unpack('<Q', struct.pack('<d', a))[0])
                vi += 1
            else:
                uc.reg_write(UC_ARM64_REG_X0 + xi, (self.h(a) if not isinstance(a, int) else a) & 0xffffffffffffffff); xi += 1
        self.retn = getattr(self, 'retn', 0) + 1
        rtrap = TRAP + 0xe0000 + self.retn * 4
        self.trapnames[rtrap] = '__ret__'
        self.rets[rtrap] = (uc.reg_read(UC_ARM64_REG_LR), rt)
        uc.reg_write(UC_ARM64_REG_LR, rtrap)
        uc.reg_write(UC_ARM64_REG_PC, addr)
        self.depth += 1

    def nested(self, addr, this, args, types, static, rt):
        uc = self.uc
        ctx = uc.context_save()
        sp = (uc.reg_read(UC_ARM64_REG_SP) - 0x4000) & ~0xf
        k = self.keyof(addr)
        if k: self.register(k, '.'.join(k.split('_')[:-1]))
        uc.reg_write(UC_ARM64_REG_SP, sp)
        uc.reg_write(UC_ARM64_REG_X0, ENV)
        uc.reg_write(UC_ARM64_REG_X1, self.cls(this) if static else this)
        xi, vi = 2, 0
        for a, t in zip(args, types):
            if t in 'FD':
                if t == 'F': uc.reg_write(UC_ARM64_REG_S0 + vi, struct.unpack('<I', struct.pack('<f', a))[0])
                else: uc.reg_write(UC_ARM64_REG_D0 + vi, struct.unpack('<Q', struct.pack('<d', a))[0])
                vi += 1
            else:
                uc.reg_write(UC_ARM64_REG_X0 + xi, (self.h(a) if not isinstance(a, int) else a) & 0xffffffffffffffff); xi += 1
        self.nend = getattr(self, 'nend', TRAP + 0xf0000) + 8
        END = self.nend
        self.trapnames[END] = '__end__'
        uc.reg_write(UC_ARM64_REG_LR, END)
        err = None
        try:
            uc.emu_start(addr, END, count=5000000)
        except Exception as ex:
            err = ex
        if rt == 'F': v = struct.unpack('<f', struct.pack('<I', uc.reg_read(UC_ARM64_REG_S0) & 0xffffffff))[0]
        elif rt == 'D': v = struct.unpack('<d', struct.pack('<Q', uc.reg_read(UC_ARM64_REG_D0)))[0]
        else: v = self.conv(uc.reg_read(UC_ARM64_REG_X0), rt) if rt != 'V' and rt[0] not in 'L[' else uc.reg_read(UC_ARM64_REG_X0)
        uc.context_restore(ctx)
        if err: self.emit('  [nested error %s]' % err)
        if rt[0] in 'L[':
            return self.o(v) if v else None
        return v

    def keyof(self, addr):
        n = self.syms.get(addr, '')
        m = re.search(r'classes(\d+)(__ngen_\w+)', n)
        if not m: return None
        return m.group(2)[:int(m.group(1))][len('__ngen_'):]

    def call(self, addr, this, *args, floats=None, static=False, limit=20000000):
        uc = self.uc
        self.depth = 0
        self.rets = {}
        self.pending = None
        k = self.keyof(addr)
        if k and 'register_methods' not in self.syms.get(addr, ''):
            parts = k.split('_')
            self.register(k, '.'.join(parts[:-1]))
        sp = STACK - 0x1000
        uc.reg_write(UC_ARM64_REG_SP, sp)
        uc.reg_write(UC_ARM64_REG_X0, ENV)
        uc.reg_write(UC_ARM64_REG_X1, self.h(this) if not static else self.cls(this))
        xi, vi = 2, 0
        for a in args:
            if isinstance(a, float):
                uc.reg_write(UC_ARM64_REG_S0 + vi, struct.unpack('<I', struct.pack('<f', a))[0]); vi += 1
            else:
                uc.reg_write(UC_ARM64_REG_X0 + xi, (self.h(a) if not isinstance(a, int) else a) & 0xffffffffffffffff); xi += 1
        END = TRAP + 0xffff8
        uc.reg_write(UC_ARM64_REG_LR, END)
        self.trapnames[END] = '__end__'
        try:
            uc.emu_start(addr, END, count=limit)
        except Stop as s:
            self.emit('STOP %s' % s)
        except Exception as err:
            self.emit('UCERROR %s at %x' % (err, uc.reg_read(UC_ARM64_REG_PC)))
        return uc.reg_read(UC_ARM64_REG_X0)
