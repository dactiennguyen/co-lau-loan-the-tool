// Read-only: walk the scene2d stage(s), print every visible Label / TextButton label with font, fontColor and actor colour.
const FONTS = {l:'azuki24',m:'azukibd24',K:'barmeneb18',q:'chelthm14',r:'chelthm16',s:'chelthm18',o:'chelthmsd12',p:'chelthmsd14',n:'azukibd16',t:'chelthmbd14',u:'chelthmbrown14',w:'chelthmbd16',x:'chelthmbd18',y:'regular14',I:'regular16',J:'regular18',z:'rocket24red',A:'rocket24black',B:'rocket24purple',C:'rocket24green',D:'rocket24orange',E:'rocket24gold',F:'rocket24blue',G:'azuki18red',H:'azuki18black'};
function hex(c) { if (!c) return null; const f = v => ('0' + Math.round(Math.max(0, Math.min(1, v)) * 255).toString(16)).slice(-2); return f(c.r.value) + f(c.g.value) + f(c.b.value) + (c.a.value < 0.999 ? '/' + c.a.value.toFixed(2) : ''); }
setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.mh.sqey'); Java.classFactory.loader = l; break; } catch (e) {} }
  const SQD = Java.use('com.a.sqd'), BF = Java.use('com.badlogic.gdx.graphics.g2d.BitmapFont');
  let bfField = null; for (const g of SQD.class.getDeclaredFields()) { if (g.getType().getName().indexOf('BitmapFont') >= 0) { g.setAccessible(true); bfField = g; } }
  const fontName = {};
  for (const f of Java.use('com.mh.sqey').class.getDeclaredFields()) {
    if (f.getType().getName() !== 'com.a.sqd') continue; f.setAccessible(true); const v = f.get(null); if (!v) continue;
    const bf = bfField.get(v); if (bf) fontName[Java.cast(bf, BF).hashCode()] = FONTS[f.getName()] || f.getName();
  }
  const Gdx = Java.use('com.badlogic.gdx.Gdx'), Runnable = Java.use('java.lang.Runnable');
  const Actor = Java.use('com.badlogic.gdx.scenes.scene2d.Actor'), Group = Java.use('com.badlogic.gdx.scenes.scene2d.Group');
  const Label = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Label'), Vec2 = Java.use('com.badlogic.gdx.math.Vector2');
  const Job = Java.registerClass({ name: 'cllt.StageWalk' + Date.now(), implements: [Runnable], methods: { run: function () {
    const out = [];
    try {
      const stages = [];
      Java.choose('com.badlogic.gdx.scenes.scene2d.Stage', { onMatch: s => { stages.push(s); }, onComplete: () => {} });
      for (const st of stages) {
        function walk(a0, path, alpha) {
          const a = Java.cast(a0, Actor); if (!a.isVisible()) return;
          const cls = a.getClass().getName(); const al = alpha * a.getColor().a.value;
          if (Label.class.isInstance(a)) {
            const L = Java.cast(a, Label); const sty = L.getStyle(); const p = a.localToStageCoordinates(Vec2.$new(0, 0));
            const t = L.getText().toString();
            if (t.trim()) out.push({t: t.substring(0, 90), f: fontName[sty.font.value.hashCode()] || '?', fc: hex(sty.fontColor.value), col: hex(a.getColor()), fs: +L.getFontScaleX().toFixed(2), x: Math.round(p.x.value), y: Math.round(p.y.value), w: Math.round(a.getWidth()), h: Math.round(a.getHeight()), path: path.slice(-3).join('>')});
          }
          if (Group.class.isInstance(a)) { const ch = Java.cast(a, Group).getChildren(); for (let i = 0; i < ch.size.value; i++) walk(ch.get(i), path.concat([cls.replace(/^.*\./, '')]), al); }
        }
        walk(st.getRoot(), [], 1);
      }
    } catch (e) { out.push({err: '' + e}); }
    send('SW ' + JSON.stringify(out));
  } } });
  Gdx.app.value.postRunnable(Job.$new());
}); }, 200);
