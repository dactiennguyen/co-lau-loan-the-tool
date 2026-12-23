// Read-only: print static fields (primitives, strings, arrays of them, Colors) of CLASSES. Output "SF {json}".
const CLASSES = ['com.g.t.sqax'];
function hex(c) { const f = v => ('0' + Math.round(Math.max(0, Math.min(1, v)) * 255).toString(16)).slice(-2); return f(c.r.value) + f(c.g.value) + f(c.b.value) + (c.a.value < 0.999 ? '/' + c.a.value.toFixed(2) : ''); }
setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.mh.sqey'); Java.classFactory.loader = l; break; } catch (e) {} }
  const Color = Java.use('com.badlogic.gdx.graphics.Color'), Arr = Java.use('java.lang.reflect.Array');
  const out = {};
  for (const cn of CLASSES) {
    const o = {};
    try {
      for (const f of Java.use(cn).class.getDeclaredFields()) {
        if (!(f.getModifiers() & 8)) continue; f.setAccessible(true);
        const t = f.getType().getName(); const v = f.get(null);
        if (v === null) { o[f.getName()] = null; continue; }
        if (t === 'com.badlogic.gdx.graphics.Color') o[f.getName()] = hex(Java.cast(v, Color));
        else if (t.startsWith('[')) { const n = Arr.getLength(v); const a = []; for (let i = 0; i < Math.min(n, 64); i++) { const e = Arr.get(v, i); a.push(e === null ? null : (t === '[Lcom.badlogic.gdx.graphics.Color;' ? hex(Java.cast(e, Color)) : '' + e)); } o[f.getName()] = a; }
        else o[f.getName()] = '' + v;
      }
    } catch (e) { o.err = '' + e; }
    out[cn] = o;
  }
  send('SF ' + JSON.stringify(out));
}); }, 200);
