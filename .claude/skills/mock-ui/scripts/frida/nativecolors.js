// Native-only hooks (Interceptor) on com.a.sqd draw/setColor in libgdx-flashds.so; no Java method replacement.
const FONTS = {l:'azuki24',m:'azukibd24',K:'barmeneb18',q:'chelthm14',r:'chelthm16',s:'chelthm18',o:'chelthmsd12',p:'chelthmsd14',n:'azukibd16',t:'chelthmbd14',u:'chelthmbrown14',w:'chelthmbd16',x:'chelthmbd18',y:'regular14',I:'regular16',J:'regular18',z:'rocket24red',A:'rocket24black',B:'rocket24purple',C:'rocket24green',D:'rocket24orange',E:'rocket24gold',F:'rocket24blue',G:'azuki18red',H:'azuki18black'};
const OFF = {setColor: 0x6c752c, a9: 0x6c98e0, a10: 0x6ca0d4, a11: 0x6ca8fc, a12: 0x6cb104, a13: 0x6cb5fc, a14: 0x6cbb00, b15: 0x6cc040};
function hex(c) { const f = v => ('0' + Math.round(Math.max(0, Math.min(1, v)) * 255).toString(16)).slice(-2); return f(c.r.value) + f(c.g.value) + f(c.b.value) + (c.a.value < 0.999 ? '/' + c.a.value.toFixed(2) : ''); }
setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.mh.sqey'); Java.classFactory.loader = l; break; } catch (e) {} }
  const SQD = Java.use('com.a.sqd'), BF = Java.use('com.badlogic.gdx.graphics.g2d.BitmapFont'), COL = Java.use('com.badlogic.gdx.graphics.Color');
  let bfField = null; for (const g of SQD.class.getDeclaredFields()) { if (g.getType().getName().indexOf('BitmapFont') >= 0) { g.setAccessible(true); bfField = g; } }
  const fontName = {};
  const sqey = Java.use('com.mh.sqey');
  for (const f of sqey.class.getDeclaredFields()) {
    if (f.getType().getName() !== 'com.a.sqd') continue;
    f.setAccessible(true); const v = f.get(null); if (!v) continue;
    const bf = bfField.get(v); if (bf) fontName[Java.cast(bf, BF).hashCode()] = FONTS[f.getName()] || f.getName();
  }
  const base = Process.findModuleByName('libgdx-flashds.so').base;
  const seen = {}; let buf = [];
  function rec(o) { const k = JSON.stringify(o); if (seen[k]) return; seen[k] = 1; buf.push(o); }
  setInterval(function () { if (buf.length) { send('TC ' + JSON.stringify(buf)); buf = []; } }, 1000);
  let lastSet = null;
  Interceptor.attach(base.add(OFF.setColor), { onEnter(args) { try { lastSet = hex(Java.cast(args[2], COL)); } catch (e) {} } });
  for (const name of ['a9', 'a10', 'a11', 'a12', 'a13', 'a14', 'b15']) {
    Interceptor.attach(base.add(OFF[name]), { onEnter(args) {
      try {
        const env = Java.vm.getEnv();
        const s = args[3].isNull() ? '' : env.stringFromJni(args[3]);
        if (!s || !s.trim()) return;
        const self = Java.cast(args[1], SQD); const bf = Java.cast(bfField.get(self), BF);
        rec({k: name, t: s.substring(0, 90), f: fontName[bf.hashCode()] || '?', c: hex(bf.getColor()), set: lastSet, x: args[4].toInt32(), y: args[5].toInt32(), a: args[6].toInt32(), a7: (name === 'a11' || name === 'a12') ? null : args[7].toInt32()});
      } catch (e) { rec({err: '' + e}); }
    } });
  }
  send('READY fonts=' + Object.keys(fontName).length);
}); }, 200);
