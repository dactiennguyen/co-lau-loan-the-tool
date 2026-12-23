// Read-only: dump every static Color / Color[] / int-colour-looking field of game classes, and every Label on the stage.
// No hooks. Output: "ST {json}" lines.
function hex(c) { const f = v => ('0' + Math.round(Math.max(0, Math.min(1, v)) * 255).toString(16)).slice(-2); return f(c.r.value) + f(c.g.value) + f(c.b.value) + (c.a.value < 0.999 ? '/' + c.a.value.toFixed(2) : ''); }
Java.perform(function () { setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.mh.sqey'); Java.classFactory.loader = l; break; } catch (e) {} }
  const Color = Java.use('com.badlogic.gdx.graphics.Color');
  const names = Java.enumerateLoadedClassesSync().filter(n => /^com\.(g|mh|tlgdx|a|d)\./.test(n));
  const out = {}; let n = 0;
  for (const cn of names) {
    try {
      const k = Java.use(cn); const fields = k.class.getDeclaredFields();
      for (const f of fields) {
        if (!(f.getModifiers() & 8)) continue;
        const t = f.getType().getName();
        if (t !== 'com.badlogic.gdx.graphics.Color' && t !== '[Lcom.badlogic.gdx.graphics.Color;') continue;
        f.setAccessible(true); const v = f.get(null); if (v === null) { out[cn + '.' + f.getName()] = null; continue; }
        if (t === 'com.badlogic.gdx.graphics.Color') out[cn + '.' + f.getName()] = hex(Java.cast(v, Color));
        else { const arr = Java.array('com.badlogic.gdx.graphics.Color', v); const a = []; for (let i = 0; i < arr.length; i++) a.push(arr[i] ? hex(arr[i]) : null); out[cn + '.' + f.getName()] = a; }
        n++;
      }
    } catch (e) {}
  }
  send('ST ' + JSON.stringify({count: n, classes: names.length, colors: out}));
}); }, 200); });
