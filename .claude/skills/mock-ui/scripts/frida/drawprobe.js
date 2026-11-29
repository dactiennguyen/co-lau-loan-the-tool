// Log what a native-drawn game screen (subclass of com.mh.sqai, J2ME-style draw c(sql)) draws, without drawing it:
// constructs SCREEN(stage), hooks the image draw calls (com.mh.q.sqj image-by-name, sql texture draws), calls c(sql)
// once and prints "OUT ..." lines: texture size + source, position, size, anchor. Coordinates are top-left / y-down
// on the stage (1068 x 500 on a 2400 x 1080 phone).
// WARNING: the game exited every time this script detached (29/11). Restart the game afterwards.
const SCREEN = 'com.mh.sqda'; // 1.1.2 character creation screen
Java.perform(function () {
  const L = Java.enumerateClassLoadersSync();
  for (const l of L) { try { l.loadClass(SCREEN); Java.classFactory.loader = l; break; } catch (e) {} }
  let on = false;
  const log = (m) => console.log('OUT ' + m);
  function texInfo(x) { try { const t = Java.cast(x, Java.use('com.badlogic.gdx.graphics.Texture')); let p = '?'; try { const d = t.getTextureData(); p = Java.cast(d, Java.use('com.badlogic.gdx.graphics.glutils.FileTextureData')).getFileHandle().path(); } catch (e) { p = 'data:' + t.getTextureData().$className; } return 'Tex[' + t.getWidth() + 'x' + t.getHeight() + ' ' + p + ']'; } catch (e) { return x.$className; } }
  const J = Java.use('com.mh.q.sqj');
  for (const o of J.a.overloads.concat(J.b.overloads)) {
    const sig = o.argumentTypes.map(t => t.className).join(',');
    if (sig.indexOf('sqc') < 0 || o.returnType.className === 'com.mh.q.sqj') continue;
    if (sig.indexOf('Batch') < 0 && sig.indexOf('twelvelord.sql') < 0) continue;
    o.implementation = function () {
      if (!on) return o.apply(this, arguments);
      const a = Array.prototype.slice.call(arguments);
      log('sqj.' + o.methodName + '(' + sig + ') img=' + a[1].a.value + ' ' + a.slice(2).join(','));
      return o.returnType.className === 'boolean' ? true : undefined;
    };
  }
  const G = Java.use('com.tlgdx.twelvelord.sql');
  for (const name of ['a', 'b', 'c', 'd', 'e', 'f']) {
    if (!G[name]) continue;
    for (const o of G[name].overloads) {
      const sig = o.argumentTypes.map(t => t.className).join(',');
      if (sig.indexOf('Texture') < 0 && sig.indexOf('sqp') < 0) continue;
      if (o.returnType.className !== 'void') continue;
      o.implementation = function () {
        if (!on) return o.apply(this, arguments);
        const a = Array.prototype.slice.call(arguments);
        log('sql.' + name + '(' + sig + ') ' + a.map(x => (x && x.$className) ? texInfo(x) : x).join(','));
      };
    }
  }
  const Gdx = Java.use('com.badlogic.gdx.Gdx');
  const Job = Java.registerClass({ name: 'cllt.DrawProbe' + Date.now(), implements: [Java.use('java.lang.Runnable')], methods: { run: function () {
    let g = null, stage = null;
    Java.choose('com.tlgdx.twelvelord.sql', { onMatch: s => { if (!g) g = s; }, onComplete: () => {} });
    Java.choose('com.badlogic.gdx.scenes.scene2d.Stage', { onMatch: s => { if (!stage) stage = s; }, onComplete: () => {} });
    log('sql=' + g + ' stage=' + stage);
    try {
      const D = Java.use(SCREEN);
      const d = D.$new(stage);
      const f = D.class.getDeclaredField('m'); f.setAccessible(true);
      log('m=' + Java.cast(f.get(d), Java.use('java.lang.Object')) );
      const fm = Java.array('int', f.get(d)); 
      const fl = D.class.getDeclaredField('l'); fl.setAccessible(true);
      log('m=' + JSON.stringify(Java.array('int', fm)) + ' l=' + JSON.stringify(Java.array('int', fl.get(d))));
      on = true;
      try { d.c(g); log('c ok'); } catch (e) { log('c err ' + e + ' ' + (e.stack || '').split('\n').slice(0, 8).join(' | ')); }
      on = false;
    } catch (e) { on = false; log('err ' + e); }
  } } });
  Gdx.app.value.postRunnable(Job.$new());
});
