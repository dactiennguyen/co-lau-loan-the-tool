// Where the creation screen (com.mh.sqda, 1.1.2) puts the character, without s2c/8: build the screen, feed fake option
// rows to sqda.a(sqeq[] x 6) and print the composed character (sqci) fields. Read-only (no hooks): the game survived detach.
//   frida -H 127.0.0.1:27042 -p PID -l creation-character.js -q -t 15
// Result on 29/11 (1.1.2): sqfk.A,B = 414,234 = top-left of the character frame on the stage (y down), sqfk.C,D = 84,81 =
// the 168 x 162 frame at half size. To see the per-layer draws, hook com.tlgdx.twelvelord.sql texture draws and call
// Java.cast(o, sqci).a_(sql, 0, 0) on the GL thread: each layer is sql.a(img, sx, sy, w, h, 2 = mirror, x, y, w/2, h/2, 0)
// with x = A + 84 - (dx + w)/2, y = B + dy/2. That variant hooks draws, so the game exits when Frida detaches.
// Attaching while the game is still starting also killed it once: wait ~50 s after launch.
// The fake rows: sqeq(id) with b = name, c = sheet / value, d, e = palette (sqer), f = [palette]; every row needs a
// palette or sqda.a throws a NullPointerException.
Java.perform(function () {
  const L = Java.enumerateClassLoadersSync();
  for (const l of L) { try { l.loadClass('com.mh.sqda'); Java.classFactory.loader = l; break; } catch (e) {} }
  const out = (m) => console.log('OUT ' + m);
  function fields(obj, C) {
    const r = [];
    for (let k = C; k !== null && k.getName() !== 'java.lang.Object'; k = k.getSuperclass()) {
      for (const f of k.getDeclaredFields()) {
        if ((f.getModifiers() & 8) !== 0) continue;
        f.setAccessible(true);
        const t = f.getType().getName();
        try { if (t === 'int' || t === 'float' || t === 'boolean' || t === 'double' || t === 'byte' || t === 'short') r.push(k.getSimpleName() + '.' + f.getName() + '=' + f.get(obj)); else r.push(k.getSimpleName() + '.' + f.getName() + ':' + t.split('.').pop()); } catch (e) {}
      }
    }
    return r.join(' ');
  }
  const Gdx = Java.use('com.badlogic.gdx.Gdx');
  const Eq = Java.use('com.mh.sqeq'), Er = Java.use('com.mh.sqer');
  const hairKeep = [0xff525252, 0xffbfbfbf, 0xffffffff, 0xffa8a8a8, 0xffbdc3ff, 0xff3a3b59, 0xff262640, 0xff56566c, 0xff77778d];
  const skinKeep = [0xfff2f2f2, 0xfffed3ba, 0xff963903, 0xfffb650e, 0xfffc9255];
  function bytes(cols) { const b = []; for (const c of cols) b.push((c >>> 24) << 24 >> 24, (c >>> 16 & 255) << 24 >> 24, (c >>> 8 & 255) << 24 >> 24, (c & 255) << 24 >> 24); return Java.array('byte', b); }
  function er(id, cols) { return Er.$new(id, bytes(cols)); }
  function eq(id, name, c, pal) { const e = Eq.$new(id); e.b.value = name; e.c.value = c; if (pal) { e.d.value = er(1, pal); e.e.value = er(1, pal); e.f.value = Java.array('com.mh.sqer', [er(1, pal)]); } return e; }
  const Job = Java.registerClass({ name: 'cllt.CreationCharacter' + Date.now(), implements: [Java.use('java.lang.Runnable')], methods: { run: function () {
    let stage = null;
    Java.choose('com.badlogic.gdx.scenes.scene2d.Stage', { onMatch: s => { if (!stage) stage = s; }, onComplete: () => {} });
    try {
      const D = Java.use('com.mh.sqda');
      const d = D.$new(stage);
      const A = (xs) => Java.array('com.mh.sqeq', xs);
      // Rows as in the string table: gender, face, hair, skin, hair colour, element (guess; the call may still accept another order).
      const gender = A([eq(0, 'Nam', 0, hairKeep), eq(1, 'Nữ', 1, hairKeep)]);
      const face = A([eq(4, 'Mặt', 60300, skinKeep), eq(5, 'Mặt', 60400, skinKeep)]);
      const hair = A([eq(2, 'Tóc', 50100, hairKeep), eq(5, 'Tóc', 50400, hairKeep)]);
      const skin = A([eq(1, 'Màu 1', 1, skinKeep)]);
      const hcol = A([eq(1, 'Đen', 15, hairKeep)]);
      const elem = A([eq(1, 'Hỏa', 1, hairKeep), eq(2, 'Lôi', 2, hairKeep), eq(4, 'Thủy', 4, hairKeep)]);
      try { d.a(gender, face, hair, skin, hcol, elem); out('a ok'); } catch (e) { out('a err ' + e); }
      const fo = D.class.getDeclaredField('o'); fo.setAccessible(true);
      const o = fo.get(d);
      out('o=' + o);
      if (o !== null) out('o fields: ' + fields(o, o.getClass()));
      for (const n of ['s', 't']) { const f = D.class.getDeclaredField(n); f.setAccessible(true); out(n + '=' + f.get(d)); }
      const fm = D.class.getDeclaredField('m'); fm.setAccessible(true);
      out('m=' + JSON.stringify(Java.array('int', fm.get(d))));
    } catch (e) { out('err ' + e + ' ' + (e.stack || '').split('\n').slice(0, 5).join(' | ')); }
    out('done');
  } } });
  Gdx.app.value.postRunnable(Job.$new());
});
