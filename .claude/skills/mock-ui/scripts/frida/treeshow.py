#!/usr/bin/python3
"""treeshow.py LOG [ROOTCLASS] [--all]: print a treewalk.js dump as y-down stage boxes (x, top, w, h) like the remake uses.
Skips the HUD layers (Group trees of sqeb/sqfq/sqag/sqdo) unless --all; ROOTCLASS limits to that subtree (substring match)."""
import re,ast,json,sys
log=sys.argv[1]; root=sys.argv[2] if len(sys.argv)>2 and not sys.argv[2].startswith('--') else None; allp='--all' in sys.argv
nodes=[]
for line in open(log):
    m=re.match(r"message: (\{.*\}) data:", line.strip())
    if m:
        p=ast.literal_eval(m.group(1))['payload']
        if p.startswith('TW '): nodes=json.loads(p[3:])
H=500
on=root is None; base=None
for o in nodes:
    if 'stage' in o: H=o['stage'][1]; continue
    if 'c' not in o: continue
    if root:
        if base is not None and o['d']<=base: on=False; base=None
        if not on and root in o['c']: on=True; base=o['d']
        if not on: continue
    top=round(H-(o['y']+o['h']),1)
    extra=[]
    if 't' in o: extra.append(f"{o['t'][:40]!r} {o['f']} fc={o['fc']}"+(f" col={o['col']}" if 'col' in o else '')+f" al={o['al']}")
    elif 'col' in o: extra.append('col='+o['col'])
    for k in ('dr','bg','up'):
        if o.get(k): d=o[k]; extra.append(f"{k}:{d.get('cls')} ins={d.get('l')},{d.get('r')},{d.get('t')},{d.get('b')} min={d.get('mw')}x{d.get('mh')}"+(f" reg={d.get('rw')}x{d.get('rh')}" if 'rw' in d else '')+(f" patch={d.get('pw')}x{d.get('ph')}" if 'pw' in d else ''))
    if 'pad' in o: extra.append('pad='+str(o['pad']))
    if 'chk' in o: extra.append('chk='+str(o['chk']))
    print('  '*min(o['d'],12)+f"{o['c'].replace('com.g.','')} [{o['x']},{top} {o['w']}x{o['h']}] "+' '.join(extra))
