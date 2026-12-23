// Measure a scene2d widget (WidgetGroup/Table) of the game: build it, lay it out on the stage, print every child's
// box (local and stage coordinates, libGDX y-up) as one JSON line "OUT {...}". Edit CLASS first.
// Run: frida -H 127.0.0.1:27042 -p <pid> -l layout.js -q -t 8 | grep OUT
const CLASS = 'com.g.t.sqbp'; // 1.1.2 creation form (1.1.1: com.g.r.sqbp)
Java.perform(function () {
  const L = Java.enumerateClassLoadersSync();
  for (const l of L) { try { l.loadClass(CLASS); Java.classFactory.loader = l; break; } catch (e) {} }
  const Gdx = Java.use('com.badlogic.gdx.Gdx');
  const Runnable = Java.use('java.lang.Runnable');
  const Job = Java.registerClass({ name: 'cllt.LayoutProbe' + Date.now(), implements: [Runnable], methods: { run: function () {
    const out = {};
    try {
      let stage = null;
      Java.choose('com.badlogic.gdx.scenes.scene2d.Stage', { onMatch: s => { if (!stage) stage = s; }, onComplete: () => {} });
      out.stage = [stage.getWidth(), stage.getHeight(), stage.getViewport().$className, Gdx.graphics.value.getWidth(), Gdx.graphics.value.getHeight()];
      const W = Java.use(CLASS);
      // static ints
      const st = {};
      for (const f of W.class.getDeclaredFields()) { if ((f.getModifiers() & 8) && f.getType().getName() === 'int') { f.setAccessible(true); st[f.getName()] = f.getInt(null); } }
      out.statics = st;
      const w = W.$new();
      w.setBounds(0, 0, stage.getWidth(), stage.getHeight());
      w.layout();
      const LayoutI = Java.use('com.badlogic.gdx.scenes.scene2d.utils.Layout');
      const GroupC = Java.use('com.badlogic.gdx.scenes.scene2d.Group'), ActorC = Java.use('com.badlogic.gdx.scenes.scene2d.Actor');
      function settle(a0) {
        const a = Java.cast(a0, ActorC);
        if (GroupC.class.isInstance(a)) { const ch = Java.cast(a, GroupC).getChildren(); for (let i = 0; i < ch.size.value; i++) settle(ch.get(i)); }
        if (LayoutI.class.isInstance(a)) { const l = Java.cast(a, LayoutI); l.invalidate(); l.validate(); }
      }
      for (let k = 0; k < 3; k++) { settle(w); w.layout(); }
      out.pref = [];
      const Vec2 = Java.use('com.badlogic.gdx.math.Vector2');
      const Group = Java.use('com.badlogic.gdx.scenes.scene2d.Group'); const Actor = Java.use('com.badlogic.gdx.scenes.scene2d.Actor');
      const Label = Java.use('com.badlogic.gdx.scenes.scene2d.ui.Label');
      const TextField = Java.use('com.badlogic.gdx.scenes.scene2d.ui.TextField');
      const nodes = [];
      function walk(a0, depth) {
        const a = Java.cast(a0, Actor); const cls = a0.$className || a.getClass().getName();
        const p = a.localToStageCoordinates(Vec2.$new(0, 0));
        let text = null;
        try { if (Label.class.isInstance(a)) text = Java.cast(a, Label).getText().toString(); } catch (e) {}
        try { if (TextField.class.isInstance(a)) text = 'TF:' + Java.cast(a, TextField).getMessageText(); } catch (e) {}
        nodes.push({ d: depth, cls: a.getClass().getName(), x: +a.getX().toFixed(1), y: +a.getY().toFixed(1), w: +a.getWidth().toFixed(1), h: +a.getHeight().toFixed(1),
          sx: +p.x.value.toFixed(1), sy: +p.y.value.toFixed(1), vis: a.isVisible(), text });
        if (Group.class.isInstance(a)) {
          const ch = Java.cast(a, Group).getChildren();
          for (let i = 0; i < ch.size.value; i++) walk(ch.get(i), depth + 1);
        }
      }
      walk(w, 0);
      out.nodes = nodes;
      // rectangles x, y (fields named x/y in 1.1.1; find Rectangle-typed fields)
      out.rects = {};
      for (const f of W.class.getDeclaredFields()) {
        if (f.getType().getName() === 'com.badlogic.gdx.math.Rectangle') { f.setAccessible(true); out.rects[f.getName()] = f.get(w).toString(); }
      }
    } catch (e) { out.err = '' + e + '\n' + e.stack; }
    console.log('OUT ' + JSON.stringify(out));
  } } });
  Gdx.app.value.postRunnable(Job.$new());
});
