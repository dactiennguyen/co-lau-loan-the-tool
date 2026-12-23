/** Bông lau bay ngang và tàn lửa bay lên trên nền hero: chỉ CSS, vị trí cố định theo hạt giống để server và client giống nhau. */
function rand(seed: number) {
  let s = seed;
  return () => {
    s = (s * 1664525 + 1013904223) % 4294967296;
    return s / 4294967296;
  };
}

const r = rand(968);
const FLUFF = Array.from({ length: 16 }, () => ({
  top: 22 + r() * 66,
  size: 7 + r() * 9,
  time: 16 + r() * 14,
  delay: -r() * 30,
  sway: 20 + r() * 50,
}));
const EMBERS = Array.from({ length: 10 }, () => ({
  left: 45 + r() * 55,
  size: 3 + r() * 3,
  time: 8 + r() * 8,
  delay: -r() * 16,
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
