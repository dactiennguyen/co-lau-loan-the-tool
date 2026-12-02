/** Cánh hoa đào bay ngang và ánh lấp lánh bay lên trên nền hero: chỉ CSS, vị trí cố định theo hạt giống để server và client giống nhau. */
function rand(seed: number) {
  let s = seed;
  return () => {
    s = (s * 1664525 + 1013904223) % 4294967296;
    return s / 4294967296;
  };
}

const r = rand(1987);
const FLUFF = Array.from({ length: 14 }, () => ({
  top: 30 + r() * 60,
  size: 6 + r() * 10,
  time: 14 + r() * 12,
  delay: -r() * 26,
  sway: 20 + r() * 50,
}));
const EMBERS = Array.from({ length: 18 }, () => ({
  left: r() * 100,
  size: 3 + r() * 4,
  time: 7 + r() * 8,
  delay: -r() * 15,
}));

export function HeroFx() {
  return (
    <div className="hero-fx" aria-hidden>
      {FLUFF.map((f, i) => (
        <span
          key={`f${i}`}
          className="fluff"
          style={
            {
              top: `${f.top.toFixed(1)}%`,
              "--size": `${f.size.toFixed(1)}px`,
              "--time": `${f.time.toFixed(1)}s`,
              "--delay": `${f.delay.toFixed(1)}s`,
              "--sway": `${f.sway.toFixed(0)}px`,
            } as React.CSSProperties
          }
        />
      ))}
      {EMBERS.map((e, i) => (
        <span
          key={`e${i}`}
          className="ember"
          style={
            {
              left: `${e.left.toFixed(1)}%`,
              "--size": `${e.size.toFixed(1)}px`,
              "--time": `${e.time.toFixed(1)}s`,
              "--delay": `${e.delay.toFixed(1)}s`,
            } as React.CSSProperties
          }
        />
      ))}
    </div>
  );
}
