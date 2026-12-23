// Print every named game image descriptor in com.mh.q.sqh (field=name:width x height, base size in stage units).
// The native code draws images by these names (e.g. sqh.a = stone, sqh.s = pointer_arrow); look the name up in
// games/Assets/GameAssets (CDN copies are 2x the base size). Read-only: no hooks. 1.1.2 class names.

Java.perform(function () {
  const L = Java.enumerateClassLoadersSync();
  for (const l of L) { try { l.loadClass('com.mh.q.sqh'); Java.classFactory.loader = l; break; } catch (e) {} }
  const C = Java.use('com.mh.q.sqc').class;
  const fa = C.getDeclaredField('a'), fb = C.getDeclaredField('b'), fc = C.getDeclaredField('c');
  [fa, fb, fc].forEach(f => f.setAccessible(true));
  const desc = o => fa.get(o) + ':' + fb.getInt(o) + 'x' + fc.getInt(o);
  const H = Java.use('com.mh.q.sqh').class; const out = [];
  for (const f of H.getDeclaredFields()) {
    try {
      f.setAccessible(true); const v = f.get(null); if (v === null) continue;
      const t = f.getType().getName();
      if (t === 'com.mh.q.sqc') out.push(f.getName() + '=' + desc(v));
    } catch (e) { out.push(f.getName() + '!' + e); }
  }
  console.log('OUT ' + out.join(' | '));
});
