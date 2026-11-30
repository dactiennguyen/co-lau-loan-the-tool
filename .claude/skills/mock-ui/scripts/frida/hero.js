// Read-only (30/11): the own map character's animation tables and label inputs, for docs/app/character-sprites.md.
//   - sqlp.G: state j, u, ah/am/ai; every sqci (d, e, f, h, U, V): G, E, K, L, sqfa.m (all rows), l, o.
//   - sqey.p (name font "chelthmsd14"): class, getLineHeight, cap height, ascent, sqd.b().
//   - sqfr.c sampled against Date.now() (unit of the effect clock).
//   - Poll every 10 ms for ~POLL ms: current sqci (G, l, o) and state j, logged on change (tap jump meanwhile).
//   - Native hooks (no Java replacement): sqlp.b(sql, x, y) 0x1292fa4 and com.a.sqd text draws 0x6ca8fc / 0x6cb104.
// No writes, no method replacement. Output lines: "HJ {json}".
const POLL = 6000;
function out(o) { send('HJ ' + JSON.stringify(o)); }
setTimeout(function () { Java.perform(function () {
  const loaders = [];
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.mh.sqlp'); loaders.push(l); } catch (e) {} }
  const RA = Java.use('java.lang.reflect.Array');
  const fld = {};
  function F(cls, name) {
    const k = cls + '.' + name; if (fld[k]) return fld[k];
    let c = Java.use(cls).class;
    while (c !== null) { try { const f = c.getDeclaredField(name); f.setAccessible(true); fld[k] = f; return f; } catch (e) { c = c.getSuperclass(); } }
    throw new Error('no field ' + k);
  }
  const gi = (o, cls, n) => F(cls, n).getInt(o);
  const go = (o, cls, n) => F(cls, n).get(o);
  function ints2(a) { if (a === null) return null; const r = []; for (let i = 0; i < RA.getLength(a); i++) { const row = RA.get(a, i); const rr = []; if (row !== null) for (let j = 0; j < RA.getLength(row); j++) rr.push(RA.getInt(row, j)); r.push(row === null ? null : rr); } return r; }
  let G = null; const tried = [];
  for (const l of loaders) {
    Java.classFactory.loader = l; for (const k in fld) delete fld[k];
    try { G = go(null, 'com.mh.sqlp', 'G'); tried.push('' + l.$className + ':' + (G !== null)); } catch (e) { tried.push('' + e); }
    if (G !== null) break;
  }
  if (G === null) {
    // Fallback: the map character whose u flag is false (sqlp.b draws its name CYAN).
    Java.choose('com.mh.sqlp', { onMatch(o) { try { if (G === null && !F('com.mh.sqlp', 'u').getBoolean(o)) G = o; } catch (e) {} }, onComplete() {} });
    tried.push('choose:' + (G !== null));
  }
  out({k: 'loaders', n: loaders.length, tried: tried});
  if (G === null) { out({err: 'sqlp.G null'}); return; }
  const ciInfo = ci => ci === null ? null : {G: gi(ci, 'com.mh.sqci', 'G'), A: gi(ci, 'com.mh.sqfk', 'A'), B: gi(ci, 'com.mh.sqfk', 'B'), C: gi(ci, 'com.mh.sqfk', 'C'), D: gi(ci, 'com.mh.sqfk', 'D'), E: gi(ci, 'com.mh.sqfk', 'E'), K: gi(ci, 'com.mh.sqci', 'K'), L: gi(ci, 'com.mh.sqci', 'L'),
    l: gi(ci, 'com.mh.sqfa', 'l'), o: gi(ci, 'com.mh.sqfa', 'o'), a: gi(ci, 'com.mh.sqfa', 'a'), b: gi(ci, 'com.mh.sqfa', 'b'), m: ints2(go(ci, 'com.mh.sqfa', 'm'))};
  const cis = {};
  for (const n of ['d', 'e', 'f', 'h', 'U', 'V']) { try { cis[n] = ciInfo(go(G, 'com.mh.sqlp', n)); } catch (e) { cis[n] = 'ERR ' + e; } }
  const st = {};
  for (const n of ['j', 'X', 'ac', 'ah', 'am', 'ai', 'l', 'q']) { try { st[n] = gi(G, 'com.mh.sqlp', n); } catch (e) { st[n] = 'ERR'; } }
  try { st.u = F('com.mh.sqlp', 'u').getBoolean(G); } catch (e) {}
  out({k: 'sqlp', st: st, ci: cis});
  // Every map character: u flag, self or not (name colour CYAN only when u = false).
  try {
    const others = [];
    Java.choose('com.mh.sqlp', { onMatch(o) { try { const cc = go(o, 'com.mh.sqlp', 'p'); others.push({self: o.equals(G), u: F('com.mh.sqlp', 'u').getBoolean(o), name: cc === null ? null : '' + go(cc, 'com.mh.sqcc', 'b')}); } catch (e) {} }, onComplete() {} });
    out({k: 'players', list: others.slice(0, 20)});
  } catch (e) { out({k: 'players', err: '' + e}); }
  // Name font.
  try {
    const p = go(null, 'com.mh.sqey', 'p');
    const SQD = Java.use('com.a.sqd');
    const bfo = go(p, 'com.a.sqd', 'a');
    const BF = Java.use('com.badlogic.gdx.graphics.g2d.BitmapFont');
    const bf = Java.cast(bfo, BF);
    const data = bf.getData();
    out({k: 'font', cls: bfo.$className, lineHeight: bf.getLineHeight(), capHeight: bf.getCapHeight(), ascent: bf.getAscent(), descent: bf.getDescent(),
      scaleY: bf.getScaleY(), padTop: data.padTop.value, padBottom: data.padBottom.value, b: Java.cast(p, SQD).b()});
  } catch (e) { out({k: 'font', err: '' + e}); }
  // Effect clock.
  const c0 = F('com.mh.sqfr', 'c').getLong(null), t0 = Date.now();
  // Native hooks.
  const base = Process.findModuleByName('libgdx-flashds.so').base;
  let nb = 0, nt = 0;
  Interceptor.attach(base.add(0x1292fa4), { onEnter(args) { if (nb++ < 6) out({k: 'sqlp.b', x: args[3].toInt32(), y: args[4].toInt32()}); } });
  for (const off of [0x6ca8fc, 0x6cb104]) Interceptor.attach(base.add(off), { onEnter(args) {
    if (nt > 40) return;
    try { const s = args[3].isNull() ? '' : Java.vm.getEnv().stringFromJni(args[3]); if (s && s.length < 30) { nt++; out({k: 'text', off: off.toString(16), t: s, x: args[4].toInt32(), y: args[5].toInt32(), a: args[6].toInt32()}); } } catch (e) {}
  } });
  // Poll.
  let last = '', t = 0;
  const iv = setInterval(function () { Java.perform(function () {
    try {
      const d = go(G, 'com.mh.sqlp', 'd');
      const s = JSON.stringify({j: gi(G, 'com.mh.sqlp', 'j'), G: gi(d, 'com.mh.sqci', 'G'), l: gi(d, 'com.mh.sqfa', 'l'), o: gi(d, 'com.mh.sqfa', 'o'), q: gi(G, 'com.mh.sqlp', 'q')});
      if (s !== last) { last = s; out({k: 'poll', ms: Date.now() - t0, c: F('com.mh.sqfr', 'c').getLong(null) - c0, s: JSON.parse(s)}); }
    } catch (e) { out({k: 'poll', err: '' + e}); }
    t += 10;
    if (t >= POLL) {
      clearInterval(iv);
      const ci2 = {}; for (const n of ['d', 'e', 'f', 'h', 'U', 'V']) { try { ci2[n] = ciInfo(go(G, 'com.mh.sqlp', n)); } catch (e) {} }
      out({k: 'end', ms: Date.now() - t0, clock: F('com.mh.sqfr', 'c').getLong(null) - c0, ci: ci2});
    }
  }); }, 10);
}); }, 300);
