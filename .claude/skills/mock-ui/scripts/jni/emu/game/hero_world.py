from hero_base import *
import re

class World:
    def __init__(self, grid, quiet=True):
        # grid: list of strings, one char per tile: '.'=0x08 passable, '#'=0x10 ground, 'H'=0x20|0x08 ladder, 'T'=0x30 ladder+ground
        self.e = e = make(quiet=quiet)
        e.statics['com.mh.sqfe.n'] = 1
        e.statics['com.mh.sqk.i'] = 1
        self.codes = {'.': 0x48, '#': 0x10, 'H': 0x68, 'T': 0x70, ' ': 0x00, 'h': 0x20}
        self.rows = [e.arr('[B', [self.codes[ch] for ch in line]) for line in grid]
        self.ss = e.obj('com.mh.sqss', d=e.arr('[[B', self.rows), h=len(grid), i=len(grid[0]),
                        C=len(grid[0])*48, D=len(grid)*48)
        self.world = e.obj('com.mh.sqt', C=len(grid[0])*48, D=len(grid)*48, o=e.arr('[Lcom/mh/sqf;', [None, self.ss]))
        e.methods['com.mh.sqt.b(I)Lcom/mh/sqf;'] = lambda em, o, a: self.ss
        e.methods['com.mh.sqss.c(II)B'] = lambda em, o, a: em.nested(0x194e098, em.h(self.ss), a, ['I','I'], False, 'B')
        hook(e, 'com.mh.sqlp.f(I)V', 0x124b1e0, ['I'])
        hook(e, 'com.mh.sqlp.a_(II)V', 0x125c7f8, ['I','I'])
        hook(e, 'com.mh.sqlp.d_(I)V', 0x125dd94, ['I'])
        hook(e, 'com.mh.sqlp.d_()I', 0x125f4ac, [], 'I')
        hook(e, 'com.mh.sqlp.l()I', 0x125fe24, [], 'I')
        e.methods['com.mh.sqnj.a'] = 'skip'
        e.methods['com.mh.sqnh.F'] = 'skip'
        e.methods['com.mh.sqnj.b'] = 'skip'
        e.methods['com.d.sqar.b'] = 'skip'
        e.methods['[Z.clone'] = lambda em, o, a: em.arr('[Z', list(o.arr))
        e.methods['com.mh.sqnh.a(I[Z)V'] = 'skip'
        for c in ('com.mh.sqew', 'com.mh.sqcc', 'com.mh.b.sqk'):
            for n in ('b_', 'e', 'b', 'v', 't', 'c_', 'a', 'F', 'c', 'g', 'j', 'k', 'f', 'd', 'h', 'i', 'a_', 'm', 'l'):
                e.methods.setdefault('%s.%s' % (c, n), 'skip')
        self.cf = e.obj('com.mh.sqcf', e=e.arr('[Z', [0]*5), f=0, g=0, h=0, i=None, j=e.obj('com.mh.sqtr'),
                        k=e.obj('com.mh.sqfw', a=-1, b=-1, c=0), l=e.obj('com.mh.sqmi', b=0), m=e.obj('com.mh.sqmi', b=0))

    def anim(self, frames=None, actions=12, cls='com.mh.sqci'):
        return self._anim(frames if frames is not None else int(__import__('os').environ.get('FRAMES','3')), actions, cls)

    def _anim(self, frames, actions, cls):
        e = self.e
        return e.obj(cls, m=e.arr('[[I', [e.arr('[I', [0]*frames) for _ in range(actions)]), l=0, o=0, b=0, a=1, c=1, F=1, h=0)

    def anim_old(self, frames=int(__import__("os").environ.get("FRAMES","3")), actions=12):
        e = self.e
        return e.obj('com.mh.sqci', m=e.arr('[[I', [e.arr('[I', [0]*frames) for _ in range(actions)]), l=0, o=0, b=0, a=1, c=1, F=1, h=0)

    def hero(self, x, y, state, **kw):
        e = self.e
        rect = e.obj('com.mh.sqno', a=x, b=y, c=kw.pop('w', 25), d=kw.pop('hgt', 48))
        f = dict(j=state, m=rect, p=e.obj('com.mh.sqcc'), d=self.anim(), h=self.anim(),
                 e=self.anim(), f=self.anim(), an=e.obj('com.mh.sqew'), g=self._anim(6, 12, 'com.mh.sqcq'),
                 U=self.anim(), V=self.anim(), aj=e.obj('com.mh.sqno',a=0,b=0,c=0,d=0), n=e.obj('com.mh.sqno',a=x,b=y,c=39,d=48), l=0, k=0, q=0, a=0, b=0, i=0, t=0, ai=0)
        f.update(kw)
        self.lp = e.obj('com.mh.sqlp', **f)
        e.statics['com.mh.sqlp.G'] = self.lp
        return self.lp

    def tick(self):
        self.e.log = []
        self.e.call(0x8da148, self.cf, self.lp, self.world)
        return self.e.log

    def down(self, code):
        self.e.log = []
        self.e.call(0x938f14, self.cf, code, self.lp)
        return self.e.log

    def up(self, code):
        self.e.log = []
        self.e.call(0x93d550, self.cf, code)
        return self.e.log

    def state(self):
        lp = self.lp; m = lp.f['m'].f
        return dict(j=lp.f.get('j'), x=m['a'], y=m['b'], keys=list(self.cf.f['e'].arr),
                    jb=self.cf.f['l'].f.get('b'), ab=self.cf.f['m'].f.get('b'),
                    **{k: lp.f.get(k) for k in ('l', 'k', 'q', 'a', 'b', 'i', 'ac', 'X', 'A', 'B')})
