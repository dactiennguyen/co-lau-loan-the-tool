from emu import Emu
import javaio
GA='/Volumes/D/TEST/co-lau-loan-the/games/Assets/GameAssets/'
def emu(quiet=True):
    e = Emu(); e.recurse=True; e.register_all(); javaio.install(e); e.quiet=quiet
    return e
def fx(e, path):
    ba = javaio.byte_array(e, GA + path)
    q=e.quiet; e.quiet=True
    r = e.call(0xaff9f4, 'com.mh.sqdu', ba, static=True)
    e.quiet=q
    return e.o(r)
def sqdx(e, path):
    du = fx(e, path)
    return e.obj('com.mh.sqdx', a=du, b=e.obj('com.tlgdx.twelvelord.sqp'), c=1, d=1.0, e=1.0, f=e.arr('[I',[0,0,0,0]))
def sqfa_from(e, dx, action=0):
    f = e.obj('com.mh.sqfa')
    q=e.quiet; e.quiet=True
    e.call(0xc132bc, f, dx, action)
    e.quiet=q
    return f
