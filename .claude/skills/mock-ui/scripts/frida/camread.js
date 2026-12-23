// Read-only, no hooks: the map scene camera and entity boxes at one instant (game 1.1.2), to compare with a screenshot
// taken right after: every int/float field of the scene com.mh.sqir, of its map view sqir.H (com.mh.sqt) and of the
// objects that view holds (one level), plus the box (A, B, C, D) of every mob com.mh.sqkf and NPC com.mh.sqkv.
// Output: "CAM {json}". Used 30/11 for docs/app/map-entities.md (where entities sit against the tiles).
function fields(o) {
  const r = {}; if (!o) return r;
  let c = o.getClass();
  while (c !== null && !('' + c.getName()).startsWith('java.')) {
    for (const f of c.getDeclaredFields()) {
      if (f.getModifiers() & 8) continue;
      const t = '' + f.getType().getName(); f.setAccessible(true);
      try {
        if (t === 'int' || t === 'float' || t === 'boolean' || t === 'short' || t === 'byte') r[f.getName()] = '' + f.get(o);
        else if (!t.startsWith('[') && !t.startsWith('java.')) { const v = f.get(o); r[f.getName()] = v === null ? null : '@' + v.getClass().getName(); }
      } catch (e) {}
    }
    c = c.getSuperclass();
  }
  return r;
}
function F(o, name) {
  let c = o.getClass();
  while (c !== null) { try { const f = c.getDeclaredField(name); f.setAccessible(true); return f.get(o); } catch (e) {} c = c.getSuperclass(); }
  return undefined;
}
Java.perform(function () { setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.mh.sqir'); Java.classFactory.loader = l; break; } catch (e) {} }
  const out = { t: Date.now(), scene: null, view: null, sub: {}, mob: [], npc: [] };
  Java.choose('com.mh.sqir', { onMatch(o) {
    if (out.scene) return;
    out.scene = fields(o);
    const H = F(o, 'H'); out.view = fields(H);
    if (H) {
      let c = H.getClass();
      for (const f of c.getDeclaredFields()) {
        if (f.getModifiers() & 8) continue; const t = '' + f.getType().getName();
        if (t.startsWith('[') || t.startsWith('java.') || t === 'int' || t === 'float' || t === 'boolean' || t === 'byte' || t === 'short' || t === 'long') continue;
        f.setAccessible(true); try { const v = f.get(H); if (v) out.sub[f.getName()] = fields(v); } catch (e) {}
      }
    }
  }, onComplete() {} });
  Java.choose('com.mh.sqkf', { onMatch(o) { const kh = F(o, 'k');
    out.mob.push({ n: kh ? '' + F(kh, 'b') : null, A: +F(o, 'A'), B: +F(o, 'B'), C: +F(o, 'C'), D: +F(o, 'D'), h: +F(o, 'h') }); }, onComplete() {} });
  Java.choose('com.mh.sqkv', { onMatch(o) { out.npc.push({ n: '' + F(o, 'a'), A: +F(o, 'A'), B: +F(o, 'B'), C: +F(o, 'C'), D: +F(o, 'D') }); }, onComplete() {} });
  send('CAM ' + JSON.stringify(out));
}); }, 200); });
