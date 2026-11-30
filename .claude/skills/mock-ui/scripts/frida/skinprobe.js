// Read-only: which com.d.sqk texture each skin drawable uses, with nine-patch margins, and (when a com.g.e.sqcl item
// popup is open) every actor box of the open item popup (com.g.e.sqcl), mail detail (com.g.t.sqcy), notice (com.g.e.sqg) or
// Bản thân window (com.g.e.sqca) in stage units (y down from the top, stage 500 high).
// No hooks: static/instance field reads on the render thread (postRunnable), then send() and done.
// Field names of com.d.sqk -> files: scripts/jni/trace.sh on com.d.sqk.b (0x241991c) (docs/app/hud-windows.md#bảng-vật-phẩm).
const NAMES = ['draw-bg-5', 'draw-bg-dlg-white', 'draw-title-bg', 'draw-bg-vn-1'];
const SCROLLS = ['inventory-detail', 'inventory', 'inventory-no-bar'];
const WINDOWS = ['default', 'dlg-no-bg'];
const BUTTONS = ['btn-close', 'btn-gray-bd-16', 'btn-blue-bd-16', 'btn-yellow-bd-16'];
const TARGETS = ['com.g.e.sqcl', 'com.g.t.sqcy', 'com.g.e.sqg', 'com.g.e.sqcx'];
setTimeout(function () { Java.perform(function () {
  for (const l of Java.enumerateClassLoadersSync()) { try { l.loadClass('com.d.sqk'); Java.classFactory.loader = l; break; } catch (e) {} }
  const Gdx = Java.use('com.badlogic.gdx.Gdx'), Runnable = Java.use('java.lang.Runnable');
  const NPD = Java.use('com.badlogic.gdx.scenes.scene2d.utils.NinePatchDrawable');
  const TRD = Java.use('com.badlogic.gdx.scenes.scene2d.utils.TextureRegionDrawable');
  const NP = Java.use('com.badlogic.gdx.graphics.g2d.NinePatch'), Tex = Java.use('com.badlogic.gdx.graphics.Texture');
  const Actor = Java.use('com.badlogic.gdx.scenes.scene2d.Actor'), Group = Java.use('com.badlogic.gdx.scenes.scene2d.Group');
  const Vec2 = Java.use('com.badlogic.gdx.math.Vector2');
  const Job = Java.registerClass({ name: 'cllt.SkinProbe' + Date.now(), implements: [Runnable], methods: { run: function () {
    const out = { tex: {}, drawables: {}, popup: [] };
    try {
      const texName = {};
      for (const f of Java.use('com.d.sqk').class.getDeclaredFields()) {
        if (!(f.getModifiers() & 8)) continue; f.setAccessible(true); const t = f.getType().getName(); const v = f.get(null); if (!v) continue;
        let tex = null;
        if (t === 'com.badlogic.gdx.graphics.Texture') tex = Java.cast(v, Tex);
        else if (t === 'com.badlogic.gdx.graphics.g2d.NinePatch') { tex = Java.cast(v, NP).getTexture(); texName['np:' + v.hashCode()] = f.getName(); }
        if (tex) { const k = tex.hashCode(); texName[k] = (texName[k] ? texName[k] + '|' : '') + f.getName(); out.tex[f.getName()] = tex.getWidth() + 'x' + tex.getHeight(); }
      }
      function desc(d) {
        if (!d) return null;
        const cls = d.getClass().getName(); const r = { cls: cls.replace(/^.*\./, ''), minW: d.getMinWidth(), minH: d.getMinHeight() };
        if (NPD.class.isInstance(d)) {
          const p = Java.cast(d, NPD).getPatch(); r.patch = texName['np:' + p.hashCode()] || null; r.tex = texName[p.getTexture().hashCode()] || null;
          r.l = p.getLeftWidth(); r.r = p.getRightWidth(); r.t = p.getTopHeight(); r.b = p.getBottomHeight();
          r.padL = p.getPadLeft(); r.padR = p.getPadRight(); r.padT = p.getPadTop(); r.padB = p.getPadBottom(); r.scale = p.getScaleX ? p.getScaleX() : null;
        } else if (TRD.class.isInstance(d)) { const g = Java.cast(d, TRD).getRegion(); r.tex = texName[g.getTexture().hashCode()] || null; r.rw = g.getRegionWidth(); r.rh = g.getRegionHeight(); }
        return r;
      }
      const sf = Java.use('com.g.sqe').class.getDeclaredField('a'); sf.setAccessible(true); const skin = Java.cast(sf.get(null), Java.use('com.badlogic.gdx.scenes.scene2d.ui.Skin'));
      const Drawable = Java.use('com.badlogic.gdx.scenes.scene2d.utils.Drawable');
      for (const n of NAMES) { try { out.drawables[n] = desc(skin.getDrawable(n)); } catch (e) { out.drawables[n] = 'ERR ' + e; } }
      const SPS = Java.use('com.badlogic.gdx.scenes.scene2d.ui.ScrollPane$ScrollPaneStyle');
      for (const n of SCROLLS) { try { const s = Java.cast(skin.get(n, SPS.class), SPS); out.drawables['scroll:' + n] = desc(s.background.value); } catch (e) { out.drawables['scroll:' + n] = 'ERR ' + e; } }
      const WS = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Window$WindowStyle');
      for (const n of WINDOWS) { try { const s = Java.cast(skin.get(n, WS.class), WS); out.drawables['window:' + n] = desc(s.background.value); } catch (e) { out.drawables['window:' + n] = 'ERR ' + e; } }
      const BS = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Button$ButtonStyle');
      for (const n of BUTTONS) { try { const s = Java.cast(skin.get(n, BS.class), BS); out.drawables['button:' + n] = { up: desc(s.up.value), down: desc(s.down.value) }; } catch (e) { out.drawables['button:' + n] = 'ERR ' + e; } }
      // Open item popup (com.g.e.sqcl): every actor's box.
      const stages = []; Java.choose('com.badlogic.gdx.scenes.scene2d.Stage', { onMatch: s => { stages.push(s); }, onComplete: () => {} });
      for (const st of stages) {
        const sh = st.getHeight();
        function walk(a0, depth, inPopup) {
          const a = Java.cast(a0, Actor); if (!a.isVisible()) return;
          const cls = a.getClass().getName(); const pop = inPopup || TARGETS.indexOf(cls) >= 0;
          if (pop) {
            const p = a.localToStageCoordinates(Vec2.$new(0, 0));
            const e = { d: depth, c: cls.replace(/^com\.badlogic\.gdx\.scenes\.scene2d\./, ''), x: +p.x.value.toFixed(1), y: +(sh - p.y.value - a.getHeight()).toFixed(1), w: +a.getWidth().toFixed(1), h: +a.getHeight().toFixed(1) };
            try { if (cls === 'com.g.h.sqn') { let fd = null; for (const g of a.getClass().getDeclaredFields()) if (g.getType().getName() === 'com.badlogic.gdx.utils.Array') fd = g; fd.setAccessible(true); const arr = Java.cast(fd.get(a), Java.use('com.badlogic.gdx.utils.Array')); e.buttons = [];
              for (let i = 0; i < arr.size.value; i++) { const b = arr.get(i); let fr = null, fl = null; for (const g of b.getClass().getDeclaredFields()) { const tn = g.getType().getName(); if (tn === 'com.badlogic.gdx.math.Rectangle') fr = g; if (tn === 'java.lang.String') fl = g; } fr.setAccessible(true); const r = Java.cast(fr.get(b), Java.use('com.badlogic.gdx.math.Rectangle'));
                fl.setAccessible(true); e.buttons.push({ t: '' + fl.get(b), x: r.x.value, y: r.y.value, w: r.width.value, h: r.height.value }); } } } catch (x) { e.berr = '' + x; }
            try { const Lb = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Label'); if (Lb.class.isInstance(a)) { const L = Java.cast(a, Lb); e.t = L.getText().toString().substring(0, 60); e.col = a.getColor().toString(); e.align = L.getLabelAlign(); } } catch (x) {}
            try { const T = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Table'); if (T.class.isInstance(a)) { const b = Java.cast(a, T).getBackground(); if (b) e.bg = desc(b); } } catch (x) {}
            out.popup.push(e);
          }
          if (Group.class.isInstance(a)) { const ch = Java.cast(a, Group).getChildren(); for (let i = 0; i < ch.size.value; i++) walk(ch.get(i), depth + 1, pop); }
        }
        walk(st.getRoot(), 0, false);
        out.stage = st.getWidth() + 'x' + sh;
      }
    } catch (e) { out.err = '' + e; }
    send('SP ' + JSON.stringify(out));
  } } });
  Gdx.app.value.postRunnable(Job.$new());
}); }, 200);
