// Read-only: find live instances of CLASSES (edit) with Java.choose and print their fields (primitives, strings, Colors,
// and the class names of object fields). Output "HF {json}". No hooks.
const CLASSES = ['com.g.g.sqai'];
function hex(c) { const f = v => ('0' + Math.round(Math.max(0, Math.min(1, v)) * 255).toString(16)).slice(-2); return f(c.r.value) + f(c.g.value) + f(c.b.value) + (c.a.value < 0.999 ? '/' + c.a.value.toFixed(2) : ''); }
setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.mh.sqey'); Java.classFactory.loader = l; break; } catch (e) {} }
  const Color = Java.use('com.badlogic.gdx.graphics.Color');
  const out = {};
  for (const cn of CLASSES) {
    const list = []; let k;
    try { k = Java.use(cn); } catch (e) { out[cn] = 'ERR ' + e; continue; }
    const fields = []; let c = k.class; while (c && c.getName().indexOf('com.badlogic') < 0 && c.getName() !== 'java.lang.Object') { for (const f of c.getDeclaredFields()) { if (!(f.getModifiers() & 8)) { f.setAccessible(true); fields.push(f); } } c = c.getSuperclass(); }
    Java.choose(cn, { onMatch: function (inst) {
      if (list.length >= 40) return;
      const o = {};
      for (const f of fields) {
        try {
          const t = f.getType().getName(); const v = f.get(inst);
          if (v === null) { o[f.getName()] = null; continue; }
          if (t === 'com.badlogic.gdx.graphics.Color') o[f.getName()] = hex(Java.cast(v, Color));
          else if (/^(int|float|boolean|long|byte|short|double|char)$/.test(t) || t === 'java.lang.String') o[f.getName()] = '' + v;
          else if (t.startsWith('[')) o[f.getName()] = t;
          else o[f.getName()] = '<' + Java.cast(v, Java.use('java.lang.Object')).getClass().getName() + '>';
        } catch (e) { o[f.getName()] = 'ERR'; }
      }
      list.push(o);
    }, onComplete: function () {} });
    out[cn] = list;
  }
  send('HF ' + JSON.stringify(out));
}); }, 200);
