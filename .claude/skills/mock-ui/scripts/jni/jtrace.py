#!/usr/bin/env python3
"""jtrace.py LISTING.s CLASSKEY > trace.txt
Linear JNI trace of one native-obfuscator method from an r2 listing
(r2 -e asm.lines=false -e asm.bytes=false -c 'pD SIZE @ ADDR').
 CLASSKEY like com_g_sqe_915: used to read the class's cstrings table (strref.py table).
Prints JNI calls with resolved field / method names, class-string args (cs) and pool strings,
plus float/double constants handed to helper calls.
"""
import re, sys, struct, subprocess
import os
H = os.path.dirname(os.path.abspath(__file__))
SO = os.environ.get('SO') or os.path.join(H, '../../../../../captures/apk-1.1.2-vc9/lib/libgdx-flashds.so')
data = open(SO, 'rb').read()
exec(open(os.path.join(H, 'jni_names.py')).read())
lst, key = sys.argv[1], sys.argv[2]

def pool(off):
    p = 0x3a23300 - 0x8000 + off
    if not (0 < p < len(data)) or data[p - 1] != 0: return None
    e = data.find(b'\0', p)
    try: return data[p:e].decode('utf-8')
    except Exception: return None

table = {}
out = subprocess.run(['/usr/bin/python3', os.path.join(H, 'strref.py'), 'table', key + '::'],
                     capture_output=True, text=True).stdout
for l in out.splitlines():
    m = re.search(r'idx=0x[0-9a-f]+ \((\d+)\) (.*)$', l)
    if m: table[int(m.group(1))] = eval(m.group(2))

# GOT slot names
relnames = {}
rel = subprocess.run(['r2', '-q', '-c', 'ir', SO], capture_output=True, text=True).stdout
for l in rel.splitlines():
    p = l.split(None, 4)
    if len(p) == 5 and key in p[4]:
        relnames[int(p[0], 16)] = p[4].split('::')[-1]

ins = []
for l in open(lst):
    m = re.match(r'\s*(0x[0-9a-f]+)\s+(\S+)\s*(.*)$', l)
    if not m: continue
    ops = m.group(3).split(';')[0].strip()
    args = [a.strip() for a in re.split(r',(?![^\[]*\])', ops)] if ops else []
    if m.group(2) == 'adrp':
        c = re.findall(r'0x[0-9a-f]+', m.group(3))
        if c: args = [args[0], c[-1]]
    ins.append((int(m.group(1), 16), m.group(2), args))

def imm(s):
    s = s.strip()
    try: return int(s, 0)
    except Exception: return None

def sloc(m):
    mm = re.match(r'\[(x29|sp)(?:, (-?0x[0-9a-f]+|-?\d+))?\]$', m)
    return (mm.group(1), int(mm.group(2) or '0', 0)) if mm else None

def run(cache, emit):
    R = {}
    S = {}
    pending = None
    for a, op, A in ins:
        if op == 'adrp' and len(A) == 2:
            R[A[0]] = ('page', imm(A[1].split()[-1]) if imm(A[1].split()[-1]) is not None else 0x3a09000); continue
        if op in ('mov', 'movz') and len(A) == 2:
            v = imm(A[1])
            if v is not None: R[A[0].replace('w', 'x')] = ('k', v)
            elif A[1] in R: R[A[0]] = R[A[1]]
            elif A[1] in ('xzr', 'wzr'): R[A[0].replace('w', 'x')] = ('k', 0)
            else: R.pop(A[0].replace('w', 'x'), None)
            continue
        if op == 'movk' and len(A) >= 2:
            r = A[0].replace('w', 'x'); v = imm(A[1]); sh = 16 if 'lsl 16' in ' '.join(A[2:]) else (32 if 'lsl 32' in ' '.join(A[2:]) else (48 if 'lsl 48' in ' '.join(A[2:]) else 0))
            if r in R and R[r][0] == 'k' and v is not None: R[r] = ('k', R[r][1] | (v << sh))
            continue
        if op == 'fmov' and len(A) == 2:
            d = A[0]
            if A[1].replace('w', 'x') in R and R[A[1].replace('w', 'x')][0] == 'k':
                v = R[A[1].replace('w', 'x')][1]
                if d.startswith('s'): R[d] = ('f', struct.unpack('<f', struct.pack('<I', v & 0xffffffff))[0])
                elif d.startswith('d'): R[d] = ('f', struct.unpack('<d', struct.pack('<Q', v))[0])
            else:
                try: R[d] = ('f', float(A[1]))
                except Exception: pass
            continue
        if op == 'movi' and A and A[0].startswith(('d', 'v')):
            R[A[0].split('.')[0].replace('v', 'd')] = ('f', 0.0); continue
        if op in ('stur', 'str') and len(A) == 2 and sloc(A[1]):
            S[sloc(A[1])] = R.get(A[0].replace('w', 'x')); 
            if not (op == 'str' and A[0] == 'x0' and pending): continue
        if op == 'stp' and len(A) == 3 and sloc(A[2]):
            b, o = sloc(A[2]); S[(b, o)] = R.get(A[0]); S[(b, o + 8)] = R.get(A[1]); continue
        if op in ('ldur', 'ldr') and len(A) == 2 and sloc(A[1]):
            v = S.get(sloc(A[1]))
            if v is None: R.pop(A[0], None)
            else: R[A[0]] = v
            continue
        if op == 'ldp' and len(A) == 3 and not sloc(A[2]):
            m = re.match(r'\[(\w+)(?:, (0x[0-9a-f]+|\d+))?\]$', A[2])
            s0 = R.get(m.group(1)) if m else None
            if s0 and s0[0] == 'slot' and relnames.get(s0[1]) == 'cstrings':
                o = imm(m.group(2) or '0')
                R[A[0]] = ('cs', o // 8); R[A[1]] = ('cs', o // 8 + 1)
            else:
                R.pop(A[0], None); R.pop(A[1], None)
            continue
        if op == 'ldp' and len(A) == 3 and sloc(A[2]):
            b, o = sloc(A[2])
            for r, k in ((A[0], o), (A[1], o + 8)):
                v = S.get((b, k))
                if v is None: R.pop(r, None)
                else: R[r] = v
            continue
        if op == 'ldr' and len(A) == 2 and A[1].startswith('['):
            m = re.match(r'\[(\w+)(?:, (0x[0-9a-f]+|\d+))?\]$', A[1])
            d = A[0]
            if not m:
                R.pop(d, None); continue
            b, off = m.group(1), imm(m.group(2) or '0')
            s = R.get(b)
            if s is None: R.pop(d, None)
            elif s[0] == 'page': R[d] = ('slot', s[1] + off)
            elif s[0] == 'slot':
                name, slot = relnames.get(s[1], hex(s[1])), s[1]
                if name == 'cstrings': R[d] = ('cs', off // 8)
                elif name == 'string_pool': R[d] = ('pool', 0)
                else: R[d] = ('id', cache.get((slot, off), (name, off)))
            elif s[0] == 'env' and off == 0: R[d] = ('envtab',)
            elif s[0] == 'envtab': R[d] = ('jni', JNI.get(off, hex(off)))
            elif s[0] == 'poolslot': R[d] = ('pool', 0)
            else: R.pop(d, None)
            if b == 'x19' and off == 0: R[d] = ('envtab',)
            continue
        if op == 'add' and len(A) >= 3:
            s = R.get(A[1]); d = A[0]
            if s and s[0] == 'pool':
                v = imm(A[2])
                if v is None:
                    t = R.get(A[2].replace('w', 'x'))
                    v = t[1] if t and t[0] == 'k' else None
                elif len(A) > 3 and 'lsl 12' in A[3]: v <<= 12
                R[d] = ('pool', s[1] + v) if v is not None else ('?',)
            else: R.pop(d, None)
            continue
        if op == 'str' and len(A) == 2 and A[0] == 'x0' and pending:
            m = re.match(r'\[(\w+)(?:, (0x[0-9a-f]+|\d+))?\]$', A[1])
            if m and R.get(m.group(1), ('',))[0] == 'slot':
                cache[(R[m.group(1)][1], imm(m.group(2) or '0'))] = pending
            pending = None
            continue
        if op == 'blr' and A and R.get(A[0], ('',))[0] == 'jni':
            fn = R[A[0]][1]
            def show(r):
                s = R.get(r)
                if s is None: return '?'
                if s[0] == 'cs': return 'cs[%d]=%r' % (s[1], table.get(s[1]))
                if s[0] == 'pool': return repr(pool(s[1]))
                if s[0] == 'id': return 'id<%s>' % (s[1],)
                if s[0] == 'k': return hex(s[1])
                if s[0] == 'f': return 'f%g' % s[1]
                if s[0] == 'val': return '<%s>' % s[1]
                return s[0]
            if fn in ('GetFieldID', 'GetMethodID', 'GetStaticFieldID', 'GetStaticMethodID'):
                pending = (fn.replace('Get', '').replace('ID', ''), pool(R[ 'x2'][1]) if R.get('x2', ('',))[0] == 'pool' else '?',
                           pool(R['x3'][1]) if R.get('x3', ('',))[0] == 'pool' else '?')
            elif emit and fn not in ('ExceptionCheck', 'DeleteLocalRef', 'IsSameObject', 'NewWeakGlobalRef', 'FindClass'):
                fl = ' '.join('%s=%s' % (r, show(r)) for r in ('s0', 's1', 's2', 's3') if R.get(r, ('',))[0] == 'f' and fn.startswith(('Call', 'New', 'Set')))
                print(hex(a), fn, show('x2'), show('x3'), show('x4'), fl)
            idd = R.get('x2')
            for r in ('x0', 'x1', 'x2', 'x3', 'x4', 'x5', 'x6', 'x7', 'x8', 'x9', 'x10', 'x11', 'x12', 'x13', 'x14', 'x15', 'x16', 'x17'):
                R.pop(r, None)
            if fn.startswith('Get') and idd and idd[0] == 'id': R['x0'] = ('val', '%s' % (idd[1][1],))
            elif fn == 'NewStringUTF': R['x0'] = ('val', 'str')
            continue
        if op == 'bl':
            if emit:
                fl = ' '.join('%s=%g' % (r, R[r][1]) for r in ('d0', 'd1', 'd2', 'd3', 's0', 's1', 's2', 's3') if R.get(r, ('',))[0] == 'f')
                ar = []
                for r in ('x1', 'x2', 'x3', 'x4', 'x5', 'x6', 'x7'):
                    t = R.get(r)
                    if t and t[0] == 'id': ar.append('%s=id<%s>' % (r, t[1]))
                    elif t and t[0] == 'cs': ar.append('%s=cs[%d]=%r' % (r, t[1], table.get(t[1])))
                    elif t and t[0] == 'pool': ar.append('%s=%r' % (r, pool(t[1])))
                    elif t and t[0] == 'val': ar.append('%s=<%s>' % (r, t[1]))
                    elif t and t[0] == 'k' and r != 'x1': ar.append('%s=%#x' % (r, t[1]))
                if fl or ar: print(hex(a), 'bl', A[0] if A else '', ' '.join(ar), fl)
            idd = R.get('x2')
            for r in list(R):
                if re.match(r'^[xwsd]([0-9]|1[0-7])$', r): R.pop(r, None)
            if idd and idd[0] == 'id' and isinstance(idd[1], tuple) and len(idd[1]) == 3: R['x0'] = ('val', 'ret ' + idd[1][1])
            continue
        if A and re.match(r'^[xwsd]\d+$', A[0]) and op not in ('str', 'stp', 'stur', 'cmp', 'tst', 'cbz', 'cbnz', 'b', 'tbz', 'tbnz', 'ret'):
            R.pop(A[0].replace('w', 'x'), None)
            R.pop(A[0], None)

cache = {}
run(cache, False)
run(cache, True)
