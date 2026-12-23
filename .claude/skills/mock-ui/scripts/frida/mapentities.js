// Read-only, no hooks: dump the live map entities of the current map (game 1.1.2) once, by reflection.
//   NPC com.mh.sqkv (+ its sqjn record and sqfa/sqdx sheet), signposts com.mh.sqfu, portal swirls com.mh.sqij/sqii,
//   mobs com.mh.sqkf (box, hitbox, label fields, colour, speed, sheet divisor), the map scene com.mh.sqir (S, O),
//   the mob label NinePatch com.d.sqk.az (texture file, insets, colour) and two reads of sqfa.o 1 s apart (tick rate).
// Output: "ME {json}" lines. Used 30/11 for docs/app/map-entities.md.
function F(o, name) {
  let c = o.getClass();
  while (c !== null) {
    try { const f = c.getDeclaredField(name); f.setAccessible(true); return f.get(o); } catch (e) {}
    c = c.getSuperclass();
  }
  return undefined;
}
function I(o, name) { const v = F(o, name); return v === undefined || v === null ? null : parseInt(v.toString()); }
function S(o, name) { const v = F(o, name); return v === undefined || v === null ? null : v.toString(); }
function color(c) { if (!c) return null; const Col = Java.use('com.badlogic.gdx.graphics.Color'); const k = Java.cast(c, Col); return [k.r.value, k.g.value, k.b.value, k.a.value]; }
function box(o) { return { A: I(o, 'A'), B: I(o, 'B'), C: I(o, 'C'), D: I(o, 'D'), E: I(o, 'E') }; }
function sqno(o) { return o ? { a: I(o, 'a'), b: I(o, 'b'), c: I(o, 'c'), d: I(o, 'd') } : null; }
function sqfa(o) {
  if (!o) return null;
  const dx = F(o, 'n');
  return { o: I(o, 'o'), l: I(o, 'l'), h: I(o, 'h'), C: I(o, 'C'), D: I(o, 'D'),
    sqdx: dx ? { c: I(dx, 'c'), d: S(dx, 'd'), e: S(dx, 'e') } : null };
}
Java.perform(function () { setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.mh.sqkf'); Java.classFactory.loader = l; break; } catch (e) {} }
  const out = { npc: [], sign: [], gate: [], mob: [], scene: [] };
  const lim = 12;
  Java.choose('com.mh.sqkv', { onMatch(o) { if (out.npc.length >= lim) return; const jn = F(o, 'e');
    out.npc.push({ name: S(o, 'a'), ...box(o), jn: jn ? { a: I(jn, 'a'), c: I(jn, 'c'), d: I(jn, 'd'), e: I(jn, 'e'), f: I(jn, 'f'), g: I(jn, 'g'), i: I(jn, 'i'), j: I(jn, 'j'), k: I(jn, 'k') } : null,
      fa: sqfa(F(o, 'j')), m: I(o, 'n'), o: S(o, 'o') }); }, onComplete() {} });
  Java.choose('com.mh.sqfu', { onMatch(o) { if (out.sign.length >= lim) return; const jn = F(o, 'e');
    out.sign.push({ name: S(o, 'a'), ...box(o), k: I(o, 'k'), l: I(o, 'l'), c: I(o, 'c'), d: I(o, 'd'),
      jn: jn ? { d: I(jn, 'd'), e: I(jn, 'e'), f: I(jn, 'f'), g: I(jn, 'g') } : null }); }, onComplete() {} });
  Java.choose('com.mh.sqij', { onMatch(o) { if (out.gate.length >= lim) return; out.gate.push({ ...box(o), fa: sqfa(o) }); }, onComplete() {} });
  Java.choose('com.mh.sqkf', { onMatch(o) { if (out.mob.length >= lim) return; const kh = F(o, 'k');
    out.mob.push({ ...box(o), G: I(o, 'G'), H: I(o, 'H'), J: I(o, 'J'), K: I(o, 'K'), N: I(o, 'N'), O: I(o, 'O'), y: I(o, 'y'),
      i: I(o, 'i'), h: I(o, 'h'), m: I(o, 'm'), v: I(o, 'v'), x: I(o, 'x'), hit: sqno(F(o, 'j')), L: color(F(o, 'L')),
      kh: kh ? { a: S(kh, 'a'), b: S(kh, 'b'), c: I(kh, 'c'), d: I(kh, 'd'), e: I(kh, 'e'), f: I(kh, 'f'), g: I(kh, 'g'), h: I(kh, 'h'), i: I(kh, 'i'), j: I(kh, 'j'), k: I(kh, 'k'), l: I(kh, 'l') } : null,
      fa: sqfa(F(o, 'r')) }); }, onComplete() {} });
  Java.choose('com.mh.sqir', { onMatch(o) { if (out.scene.length >= 2) return; out.scene.push({ S: I(o, 'S'), O: S(o, 'O') }); }, onComplete() {} });
  // NinePatches of com.d.sqk: az (mob label), aC (NPC dialog box), ab/ac (dialog buttons): texture file, size, insets, colour.
  out.np = {};
  const K = Java.use('com.d.sqk');
  for (const n of ['az', 'aC', 'ab', 'ac']) {
    try {
      const np = K[n].value; if (!np) { out.np[n] = null; continue; }
      const tex = np.getTexture(); let file = null;
      try { file = Java.cast(tex.getTextureData(), Java.use('com.badlogic.gdx.graphics.glutils.FileTextureData')).getFileHandle().path(); } catch (e) { file = 'ERR ' + e; }
      out.np[n] = { file: file, tw: tex.getWidth(), th: tex.getHeight(), left: np.getLeftWidth(), right: np.getRightWidth(), top: np.getTopHeight(),
        bottom: np.getBottomHeight(), totalW: np.getTotalWidth(), totalH: np.getTotalHeight(), color: color(np.getColor()) };
    } catch (e) { out.np[n] = 'ERR ' + e; }
  }
  // Static ints of com.d.sqk (texture scale b()?), com.mh.sqds (icon size f).
  out.statics = {};
  for (const cn of ['com.d.sqk', 'com.mh.sqds']) {
    try { const fs = Java.use(cn).class.getDeclaredFields();
      for (const f of fs) { if (!(f.getModifiers() & 8)) continue; const t = f.getType().getName();
        if (t === 'int' || t === 'float' || t === 'boolean') { f.setAccessible(true); out.statics[cn + '.' + f.getName()] = '' + f.get(null); } } } catch (e) { out.statics[cn] = 'ERR ' + e; }
  }
  // Fonts of com.mh.sqey: J regular18, I regular16, o chelthmsd12, p chelthmsd14, r chelthm16.
  out.fonts = {};
  const Ey = Java.use('com.mh.sqey');
  for (const n of ['J', 'I', 'o', 'p', 'r']) {
    try { const fld = Ey.class.getDeclaredField(n); fld.setAccessible(true); const sqd = fld.get(null); if (!sqd) { out.fonts[n] = null; continue; }
      const bf = Java.cast(F(sqd, 'a'), Java.use('com.badlogic.gdx.graphics.g2d.BitmapFont'));
      const d = bf.getData();
      out.fonts[n] = { line: bf.getLineHeight(), cap: bf.getCapHeight(), ascent: bf.getAscent(), descent: bf.getDescent(), scaleX: d.scaleX.value, scaleY: d.scaleY.value };
    } catch (e) { out.fonts[n] = 'ERR ' + e; }
  }
  send('ME ' + JSON.stringify(out));
  // Tick rate: sqfa.o of the first mob and its box A, every 20 ms for 1.2 s.
  let first = null;
  Java.choose('com.mh.sqkf', { onMatch(o) { if (first === null) first = o; }, onComplete() {} });
  if (first) { const fa = F(first, 'r'); const t0 = Date.now(); const samples = []; let n = 0;
    const id = setInterval(function () { Java.perform(function () {
      samples.push([Date.now() - t0, I(fa, 'o'), I(first, 'A'), I(first, 'h')]);
      if (++n >= 60) { clearInterval(id); send('ME ' + JSON.stringify({ tick: samples })); } }); }, 20); }
}); }, 300); });
