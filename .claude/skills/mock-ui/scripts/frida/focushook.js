// Native hook only (no Java bridge): log the two com.mh.q.sqj.b(g, image, x, y, anchor) draws for 3 s, grouped by caller,
// to read where marker images (iconfocus over the targeted mob, quest marks) are drawn frame by frame. Then detach.
// Output: "FH {json}". Game 1.1.2 offsets: b20 0x1e20a3c, b21 0x1e21510; sqkf.a_ is 0x104e4a0..0x1052ca8.
const m = Process.getModuleByName('libgdx-flashds.so');
const seen = {};
const t0 = Date.now();
function hook(off, tag) {
  Interceptor.attach(m.base.add(off), {
    onEnter(args) {
      const ra = this.returnAddress.sub(m.base).toInt32();
      const key = tag + '@' + ra.toString(16);
      const e = seen[key] || (seen[key] = { n: 0, s: [] });
      e.n++;
      if (e.s.length < 120) e.s.push([Date.now() - t0, args[4].toInt32(), args[5].toInt32(), args[6].toInt32()]);
    }
  });
}
hook(0x1e20a3c, 'b20');
hook(0x1e21510, 'b21');
setTimeout(function () { Interceptor.detachAll(); send('FH ' + JSON.stringify(seen)); }, 3000);
