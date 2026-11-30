import sys,re
# flow.py NAME : listing NAME.s with NAME.trace annotations, JNI boilerplate removed
d=sys.argv[1]
lines=open(d+'.s').read().splitlines()
ann={}
for l in open(d+'.trace'):
    m=re.match(r'(0x[0-9a-f]+) (.*)',l)
    if m: ann[int(m.group(1),16)]=m.group(2)[:180]
out=[]
skip=re.compile(r'ldr x8, \[x(19|20|0)\]$|ldr x8, \[x8, 0x(720|558|c0|b8|a8)\]|tst w0, 0xff|^mov x0, x19$|^blr x8$|^b\.(ne|eq) 0x|adrp x\d+, method|ldr x\d+, \[x\d+, 0xa[9c]8\]|ldr x\d+, \[x\d+, 0xac0\]|^ldr x8, \[x8\]$|add x[12], x8, 0x|mov w3, -1|bl 0x39e40f0|bl 0x39e415|bl 0x39e416|str x8, \[sp|ldr x8, \[sp|add x[0-2], sp|^ret|^nop')
for l in lines:
    m=re.match(r'\s*0x([0-9a-f]+)\s+(.*)',l)
    if not m: continue
    a=int(m.group(1),16); ins=m.group(2).split(';')[0].strip()
    if a in ann: out.append('%x  %-40s ## %s'%(a,ins,ann[a])); continue
    if skip.search(ins): continue
    out.append('%x  %s'%(a,ins))
print('\n'.join(out))
