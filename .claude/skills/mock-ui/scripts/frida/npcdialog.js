// Read-only, no hooks: the open NPC dialogue com.g.e.sqey (parent com.g.h.sqg): its fields (name a, text f, box x g, width h,
// wrap width i, height j, portrait p), actor bounds, the button row ScrollPane c and every button rectangle of the list
// com.g.h.sqe (d → Array of com.g.h.sqb {a code, b button com.g.c.sqa, c Rectangle}). Output: "ND {json}".
function F(o, name) {
  let c = o.getClass();
  while (c !== null) { try { const f = c.getDeclaredField(name); f.setAccessible(true); return f.get(o); } catch (e) {} c = c.getSuperclass(); }
  return undefined;
}
function I(o, n) { const v = F(o, n); return v === undefined || v === null ? null : parseFloat(v.toString()); }
Java.perform(function () { setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.g.e.sqey'); Java.classFactory.loader = l; break; } catch (e) {} }
  const Actor = Java.use('com.badlogic.gdx.scenes.scene2d.Actor');
  const Rect = Java.use('com.badlogic.gdx.math.Rectangle');
  const out = [];
  Java.choose('com.g.e.sqey', { onMatch(o) {
    const a = Java.cast(o, Actor);
    const r = { visible: a.isVisible(), x: a.getX(), y: a.getY(), w: a.getWidth(), h: a.getHeight(),
      name: '' + F(o, 'a'), text: '' + F(o, 'f'), g: I(o, 'g'), hh: I(o, 'h'), i: I(o, 'i'), j: I(o, 'j') };
    const p = F(o, 'p'); if (p) { try { r.portrait = [p.getWidth(), p.getHeight()]; } catch (e) { r.portrait = 'ERR ' + e; } }
    const sp = F(o, 'c'); if (sp) { const s = Java.cast(sp, Actor); r.row = [s.getX(), s.getY(), s.getWidth(), s.getHeight()]; }
    const list = F(o, 'd');
    if (list) { const l = Java.cast(list, Actor); r.list = [l.getX(), l.getY(), l.getWidth(), l.getHeight(), I(list, 'f')];
      const arr = F(list, 'd'); const n = parseInt(Java.use('com.badlogic.gdx.utils.Array').size.value === undefined ? 0 : 0);
      try { const A = Java.cast(arr, Java.use('com.badlogic.gdx.utils.Array')); r.buttons = [];
        for (let k = 0; k < A.size.value; k++) { const b = A.get(k); const rc = Java.cast(F(b, 'c'), Rect);
          r.buttons.push({ code: I(b, 'a'), x: rc.x.value, y: rc.y.value, w: rc.width.value, h: rc.height.value }); } } catch (e) { r.buttonsError = '' + e; } }
    out.push(r);
  }, onComplete() {} });
  send('ND ' + JSON.stringify(out));
}); }, 300); });
