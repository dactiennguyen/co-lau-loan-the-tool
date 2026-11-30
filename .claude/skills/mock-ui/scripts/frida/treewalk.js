// Read-only: dump the whole visible scene2d tree of every Stage: class, stage box (x, y bottom-left, y up), size, and for
// Labels text/font/colours, for Images and Table backgrounds the drawable (kind, insets, min size, atlas region / texture).
// Output "TW {json}" once. No hooks; runs on the GL thread via postRunnable.
const FONTS = {l:'azuki24',m:'azukibd24',K:'barmeneb18',q:'chelthm14',r:'chelthm16',s:'chelthm18',o:'chelthmsd12',p:'chelthmsd14',n:'azukibd16',t:'chelthmbd14',u:'chelthmbrown14',w:'chelthmbd16',x:'chelthmbd18',y:'regular14',I:'regular16',J:'regular18',z:'rocket24red',A:'rocket24black',B:'rocket24purple',C:'rocket24green',D:'rocket24orange',E:'rocket24gold',F:'rocket24blue',G:'azuki18red',H:'azuki18black'};
function hex(c) { if (!c) return null; const f = v => ('0' + Math.round(Math.max(0, Math.min(1, v)) * 255).toString(16)).slice(-2); return f(c.r.value) + f(c.g.value) + f(c.b.value) + (c.a.value < 0.999 ? '/' + c.a.value.toFixed(2) : ''); }
const r1 = v => Math.round(v * 10) / 10;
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
  const Image = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Image'), Table = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Table');
  const DrawableI = Java.use('com.badlogic.gdx.scenes.scene2d.utils.Drawable'), BaseDrawable = Java.use('com.badlogic.gdx.scenes.scene2d.utils.BaseDrawable');
  const TRD = Java.use('com.badlogic.gdx.scenes.scene2d.utils.TextureRegionDrawable'), NPD = Java.use('com.badlogic.gdx.scenes.scene2d.utils.NinePatchDrawable');
  const Button = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Button');
  function drawable(d0) {
    if (!d0) return null;
    try {
      const d = Java.cast(d0, DrawableI); const o = {cls: Java.cast(d0, Java.use('java.lang.Object')).getClass().getName().replace(/^.*\./, ''), l: r1(d.getLeftWidth()), r: r1(d.getRightWidth()), t: r1(d.getTopHeight()), b: r1(d.getBottomHeight()), mw: r1(d.getMinWidth()), mh: r1(d.getMinHeight())};
      try { if (BaseDrawable.class.isInstance(d0)) { const n = Java.cast(d0, BaseDrawable).getName(); if (n) o.name = '' + n; } } catch (e) {}
      if (TRD.class.isInstance(d0)) { const reg = Java.cast(d0, TRD).getRegion(); o.rw = reg.getRegionWidth(); o.rh = reg.getRegionHeight(); try { o.tex = '' + reg.getTexture().toString(); } catch (e) {} try { o.region = Java.cast(reg, Java.use('com.badlogic.gdx.graphics.g2d.TextureAtlas$AtlasRegion')).name.value; } catch (e) {} }
      if (NPD.class.isInstance(d0)) { const p = Java.cast(d0, NPD).getPatch(); o.pw = r1(p.getTotalWidth()); o.ph = r1(p.getTotalHeight()); try { o.tex = '' + p.getTexture().toString(); } catch (e) {} }
      return o;
    } catch (e) { return {err: '' + e}; }
  }
  const Job = Java.registerClass({ name: 'cllt.TreeWalk' + Date.now(), implements: [Runnable], methods: { run: function () {
    const out = [];
    try {
      const stages = [];
      Java.choose('com.badlogic.gdx.scenes.scene2d.Stage', { onMatch: s => { stages.push(s); }, onComplete: () => {} });
      for (const st of stages) {
        out.push({stage: [r1(st.getWidth()), r1(st.getHeight())]});
        function walk(a0, depth) {
          const a = Java.cast(a0, Actor); if (!a.isVisible()) return;
          const cls = a.getClass().getName().replace(/^com\.badlogic\.gdx\.scenes\.scene2d\.(ui\.)?/, '');
          const p = a.localToStageCoordinates(Vec2.$new(0, 0));
          const o = {d: depth, c: cls, x: r1(p.x.value), y: r1(p.y.value), w: r1(a.getWidth()), h: r1(a.getHeight())};
          const col = a.getColor(); if (col.r.value < 0.999 || col.g.value < 0.999 || col.b.value < 0.999 || col.a.value < 0.999) o.col = hex(col);
          try { const nm = a.getName(); if (nm) o.name = nm; } catch (e) {}
          if (Label.class.isInstance(a)) { const L = Java.cast(a, Label); const sty = L.getStyle(); o.t = L.getText().toString().substring(0, 80); o.f = fontName[sty.font.value.hashCode()] || '?'; o.fc = hex(sty.fontColor.value); o.al = L.getLabelAlign(); o.fs = r1(L.getFontScaleX()); }
          if (Image.class.isInstance(a)) { o.dr = drawable(Java.cast(a, Image).getDrawable()); }
          if (Table.class.isInstance(a)) { const T = Java.cast(a, Table); const bg = T.getBackground(); if (bg) o.bg = drawable(bg); const pl = T.getPadLeft(), pr = T.getPadRight(), pt = T.getPadTop(), pb = T.getPadBottom(); if (pl || pr || pt || pb) o.pad = [r1(pl), r1(pr), r1(pt), r1(pb)]; }
          if (Button.class.isInstance(a)) { try { const B = Java.cast(a, Button); o.chk = B.isChecked(); const s = B.getStyle(); o.up = drawable(B.isChecked() && s.checked.value ? s.checked.value : s.up.value); } catch (e) {} }
          out.push(o);
          if (Group.class.isInstance(a) && depth < 40) { const ch = Java.cast(a, Group).getChildren(); for (let i = 0; i < ch.size.value; i++) walk(ch.get(i), depth + 1); }
        }
        walk(st.getRoot(), 0);
      }
    } catch (e) { out.push({err: '' + e}); }
    send('TW ' + JSON.stringify(out));
  } } });
  Gdx.app.value.postRunnable(Job.$new());
}); }, 200);
