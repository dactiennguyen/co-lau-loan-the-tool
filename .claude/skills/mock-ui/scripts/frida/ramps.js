// Ask the running game for its hair/skin recolour ramps (read-only: calls pure functions, no draw hooks, no network).
//   frida -H 127.0.0.1:27042 -p PID -l ramps.js -q -t 20 | sed -n 's/^OUT //p' > ramps.json
// Per colour: ch (1 skin, 2 hair), t (target RGB), row (row in the 64-row ramp texture), pal (sql.a: the 5 source
// colours of the channel moved to the target; the target replaces the main colour, index 3), ramp (256 RGB, cell i =
// brightness i/255). The game builds no ramp when the target equals the main source colour (hair 77778D, skin FED3BA)
// and throws ArrayIndexOutOfBounds -1: that colour means "keep". Classes are com.mh.ac.* in 1.1.2 (com.mh.ab.* in 1.1.1).
// Edit HAIR / SKIN: by default the creation screen's option colours, server index 2.. (index 1 = keep).
const PKG = 'com.mh.ac';
const HAIR = [0xD1F9FF, 0x82817E, 0xCA1C19, 0xD35616, 0xD8CE27, 0xEA2783, 0x7D2909, 0x335AA3, 0x49D2FF, 0x355C52, 0x3BB4B2, 0x278821, 0x43D540, 0xB934B7];
const SKIN = [0xFFE9D4, 0xA27A4B, 0xE2E1E6, 0xFF925C];
Java.perform(function () {
  const L = Java.enumerateClassLoadersSync();
  function use(n) { for (const l of L) { try { l.findClass(n); Java.classFactory.loader = l; return Java.use(n); } catch (e) {} } return Java.use(n); }
  const sqh = use(PKG + '.sqh'), sqb = use(PKG + '.sqb'), sqk = use(PKG + '.sqk'), sql = use(PKG + '.sql');
  const res = [];
  for (const [ch, list] of [[2, HAIR], [1, SKIN]]) for (const t of list) {
    try {
      const b = sqb.$new(); b.a(ch, t | 0xff000000);
      const row = sqh.a(b);
      const ramp = sqh.d(row);
      let pal = null;
      try { pal = Array.from(sql.a(sqk.a(ch), sqk.b(ch), t | 0xff000000)).map(v => ((v >>> 0) & 0xffffff).toString(16)); } catch (e) { pal = '' + e; }
      res.push({ ch, t: t.toString(16), row, pal, ramp: Array.from(ramp).map(v => (v >>> 0) & 0xffffff) });
    } catch (e) { res.push({ ch, t: t.toString(16), err: '' + e }); }
  }
  console.log('OUT ' + JSON.stringify(res));
});
