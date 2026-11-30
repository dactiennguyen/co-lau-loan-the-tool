// Native hooks only (no Java bridge), 1 s then detach: where map entities are drawn. Logs the (x, y) translate passed to
// the mob draw sqkf.a_(g, x, y) (0x104e4a0), to the NPC/portal draw sqii.a_ (0xe7a9e8), and the arguments of the sheet draw
// sqdx.a(g, action, step, x, y, flag, E) (0xb1053c), grouped by caller. Compare y with the live boxes (camread.js) to see
// what is added between B and the drawn row. Game 1.1.2. Output: "DH {json}".
const m = Process.getModuleByName('libgdx-flashds.so');
const seen = {};
const t0 = Date.now();
function hook(off, tag, n) {
  Interceptor.attach(m.base.add(off), {
    onEnter(args) {
      const ra = this.returnAddress.sub(m.base).toInt32();
      const key = tag + '@' + ra.toString(16);
      const e = seen[key] || (seen[key] = { n: 0, s: [] });
      e.n++;
      if (e.s.length < 60) { const v = [Date.now() - t0]; for (let i = 3; i < 3 + n; i++) v.push(args[i].toInt32()); e.s.push(v); }
    }
  });
}
hook(0x104e4a0, 'kf', 2);
hook(0xe7a9e8, 'ii', 2);
hook(0xb1053c, 'dx', 6);
setTimeout(function () { Interceptor.detachAll(); send('DH ' + JSON.stringify(seen)); }, 1000);
