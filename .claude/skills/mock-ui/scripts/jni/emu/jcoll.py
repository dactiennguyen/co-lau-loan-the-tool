def install(e):
    def q(o):
        return o.f.setdefault('_q', [])
    for cls in ('java.util.concurrent.ConcurrentLinkedQueue', 'java.util.ArrayDeque', 'java.util.ArrayList', 'java.util.LinkedList', 'java.util.Queue', 'java.util.Deque', 'java.util.Collection', 'java.util.List', 'java.util.AbstractQueue', 'java.util.AbstractCollection'):
        e.methods[cls + '.add'] = lambda em, o, a: (q(o).append(a[0]), 1)[1]
        e.methods[cls + '.offer'] = lambda em, o, a: (q(o).append(a[0]), 1)[1]
        e.methods[cls + '.addLast'] = lambda em, o, a: q(o).append(a[0])
        e.methods[cls + '.offerLast'] = lambda em, o, a: (q(o).append(a[0]), 1)[1]
        e.methods[cls + '.addFirst'] = lambda em, o, a: q(o).insert(0, a[0])
        e.methods[cls + '.poll'] = lambda em, o, a: q(o).pop(0) if q(o) else 0
        e.methods[cls + '.pollFirst'] = lambda em, o, a: q(o).pop(0) if q(o) else 0
        e.methods[cls + '.pollLast'] = lambda em, o, a: q(o).pop() if q(o) else 0
        e.methods[cls + '.removeFirst'] = lambda em, o, a: q(o).pop(0) if q(o) else 0
        e.methods[cls + '.remove()Ljava/lang/Object;'] = lambda em, o, a: q(o).pop(0) if q(o) else 0
        e.methods[cls + '.peek'] = lambda em, o, a: q(o)[0] if q(o) else 0
        e.methods[cls + '.peekFirst'] = lambda em, o, a: q(o)[0] if q(o) else 0
        e.methods[cls + '.peekLast'] = lambda em, o, a: q(o)[-1] if q(o) else 0
        e.methods[cls + '.getFirst'] = lambda em, o, a: q(o)[0] if q(o) else 0
        e.methods[cls + '.getLast'] = lambda em, o, a: q(o)[-1] if q(o) else 0
        e.methods[cls + '.isEmpty'] = lambda em, o, a: 0 if q(o) else 1
        e.methods[cls + '.size'] = lambda em, o, a: len(q(o))
        e.methods[cls + '.clear'] = lambda em, o, a: q(o).clear()
        e.methods[cls + '.get'] = lambda em, o, a: q(o)[a[0]]
    e.methods['java.lang.System.currentTimeMillis'] = lambda em, o, a: em.f_now if hasattr(em, 'f_now') else 0
    e.methods['java.lang.Math.abs'] = lambda em, o, a: abs(a[0])
    e.methods['java.lang.Math.max'] = lambda em, o, a: max(a)
    e.methods['java.lang.Math.min'] = lambda em, o, a: min(a)

_inst0 = install
def install(e):
    _inst0(e)
    def it(em, o, a, rev=False):
        items = list(o.f.setdefault('_q', []))
        if rev: items.reverse()
        return em.obj('java.util.Iterator', _items=items, _i=0, _src=o)
    for cls in ('java.util.concurrent.ConcurrentLinkedQueue', 'java.util.ArrayDeque', 'java.util.ArrayList', 'java.util.LinkedList'):
        e.methods[cls + '.iterator'] = lambda em, o, a: it(em, o, a)
        e.methods[cls + '.descendingIterator'] = lambda em, o, a: it(em, o, a, True)
    def hn(em, o, a): return 1 if o.f['_i'] < len(o.f['_items']) else 0
    def nx(em, o, a):
        v = o.f['_items'][o.f['_i']]; o.f['_i'] += 1; o.f['_last'] = v; return v
    def rm(em, o, a):
        q = o.f['_src'].f['_q']; q.remove(o.f['_last'])
    e.methods['java.util.Iterator.hasNext'] = hn
    e.methods['java.util.Iterator.next'] = nx
    e.methods['java.util.Iterator.remove'] = rm
