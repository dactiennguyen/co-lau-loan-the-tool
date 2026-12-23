"use client";

import { useCallback, useState } from "react";
import { PIECES } from "@/lib/game";

const SIZE = 7;
const TYPES = PIECES.length;
/** Thời gian nổ (khung 1–6 của tấm viên) và rơi. */
const POP_MS = 360;
const DROP_MS = 260;

type Cell = { t: number; id: number; pop?: boolean; drop?: boolean };
type Grid = Cell[][];

let seq = 0;
const cell = (t: number): Cell => ({ t, id: ++seq });
const rand = () => Math.floor(Math.random() * TYPES);

/** Số giả ngẫu nhiên có hạt (mulberry32): bàn đầu tiên giống nhau ở server và trình duyệt. */
function seeded(seed: number) {
  let a = seed;
  return () => {
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return Math.floor((((t ^ (t >>> 14)) >>> 0) / 4294967296) * TYPES);
  };
}

const reduced = () => typeof window !== "undefined" && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
const wait = (ms: number) => new Promise((r) => setTimeout(r, reduced() ? 0 : ms));

/** Bàn mới không có sẵn hàng 3. */
function fresh(rand: () => number): Grid {
  const g: Grid = [];
  for (let r = 0; r < SIZE; r++) {
    const row: Cell[] = [];
    for (let c = 0; c < SIZE; c++) {
      let t = rand();
      while ((c >= 2 && row[c - 1].t === t && row[c - 2].t === t) || (r >= 2 && g[r - 1][c].t === t && g[r - 2][c].t === t)) t = rand();
      row.push(cell(t));
    }
    g.push(row);
  }
  return g;
}

/** Ô thuộc hàng hay cột từ 3 viên cùng loại trở lên. */
function matches(g: Grid): Set<string> {
  const out = new Set<string>();
  const run = (cells: [number, number][]) => {
    let start = 0;
    for (let i = 1; i <= cells.length; i++) {
      const prev = cells[i - 1];
      const cur = cells[i];
      if (cur && g[cur[0]][cur[1]].t === g[prev[0]][prev[1]].t) continue;
      if (i - start >= 3) cells.slice(start, i).forEach(([r, c]) => out.add(`${r},${c}`));
      start = i;
    }
  };
  for (let i = 0; i < SIZE; i++) {
    run(Array.from({ length: SIZE }, (_, c) => [i, c] as [number, number]));
    run(Array.from({ length: SIZE }, (_, r) => [r, i] as [number, number]));
  }
  return out;
}

const clone = (g: Grid): Grid => g.map((row) => row.map((x) => ({ ...x, pop: false, drop: false })));

/** Viên bị ăn rơi xuống, viên mới từ trên rơi vào. */
function gravity(g: Grid, gone: Set<string>): Grid {
  const next = clone(g);
  for (let c = 0; c < SIZE; c++) {
    const keep = [];
    for (let r = SIZE - 1; r >= 0; r--) if (!gone.has(`${r},${c}`)) keep.push(next[r][c]);
    for (let r = SIZE - 1, k = 0; r >= 0; r--, k++) {
      const moved = keep[k];
      next[r][c] = moved ? { ...moved, drop: moved !== next[r][c] } : { ...cell(rand()), drop: true };
    }
  }
  return next;
}

export function GemBoard() {
  const [grid, setGrid] = useState<Grid>(() => fresh(seeded(2026)));
  const [picked, setPicked] = useState<[number, number] | null>(null);
  const [busy, setBusy] = useState(false);
  const [tally, setTally] = useState<number[]>(() => Array(TYPES).fill(0));
  const [combo, setCombo] = useState(0);

  /** Ăn hết chuỗi rồi mới cho đi tiếp. */
  const resolve = useCallback(async (start: Grid) => {
    let g = start;
    let chain = 0;
    for (;;) {
      const gone = matches(g);
      if (!gone.size) break;
      chain++;
      const eaten = Array(TYPES).fill(0);
      gone.forEach((k) => {
        const [r, c] = k.split(",").map(Number);
        eaten[g[r][c].t]++;
      });
      setTally((t) => t.map((v, i) => v + eaten[i]));
      setCombo(chain);
      g = clone(g);
      gone.forEach((k) => {
        const [r, c] = k.split(",").map(Number);
        g[r][c].pop = true;
      });
      setGrid(g);
      await wait(POP_MS);
      g = gravity(g, gone);
      setGrid(g);
      await wait(DROP_MS);
    }
    return chain;
  }, []);

  async function choose(r: number, c: number) {
    if (busy) return;
    if (!picked) return setPicked([r, c]);
    const [pr, pc] = picked;
    setPicked(null);
    if (Math.abs(pr - r) + Math.abs(pc - c) !== 1) return setPicked([r, c]);
    setBusy(true);
    const swapped = clone(grid);
    [swapped[pr][pc], swapped[r][c]] = [swapped[r][c], swapped[pr][pc]];
    setGrid(swapped);
    await wait(160);
    if (matches(swapped).size) {
      await resolve(swapped);
    } else {
      setGrid(grid); // không thành hàng: đổi lại
      await wait(160);
    }
    setBusy(false);
  }

  return (
    <div className="gem-wrap">
      <div className="gem-board" role="grid" aria-label="Bàn xếp kim cương chơi thử" aria-busy={busy}>
        {grid.map((row, r) => (
          <div role="row" key={r} className="contents">
            {row.map((x, c) => {
              const p = PIECES[x.t];
              const sel = picked?.[0] === r && picked?.[1] === c;
              return (
                <button
                  key={x.id}
                  type="button"
                  role="gridcell"
                  aria-label={`${p.name}, hàng ${r + 1} cột ${c + 1}`}
                  aria-selected={sel}
                  className={`gem${sel ? " gem-sel" : ""}${x.pop ? " gem-pop" : ""}${x.drop ? " gem-drop" : ""}`}
                  style={{ backgroundImage: `url(/game/pieces/chess_piece_${x.t}.png)` }}
                  onClick={() => choose(r, c)}
                />
              );
            })}
          </div>
        ))}
      </div>
      <div className="gem-side">
        <p className="gem-hint">Chạm một viên rồi chạm viên bên cạnh để đổi chỗ. Ba viên cùng loại thẳng hàng là ăn.</p>
        <ul className="gem-tally">
          {PIECES.map((p, i) => (
            <li key={p.id}>
              <span className="gem-icon" style={{ backgroundImage: `url(/game/pieces/chess_piece_${p.id}.png)` }} aria-hidden />
              <span className="gem-name">{p.name}</span>
              <span className="gem-effect">{p.effect}</span>
              <strong className="gem-count" style={{ color: p.color }}>
                {tally[i]}
              </strong>
            </li>
          ))}
        </ul>
        <p className="gem-combo" aria-live="polite">
          {combo > 1 ? `Liên hoàn ×${combo}!` : " "}
        </p>
        <button
          type="button"
          className="btn-ghost"
          disabled={busy}
          onClick={() => {
            setGrid(fresh(rand));
            setTally(Array(TYPES).fill(0));
            setCombo(0);
            setPicked(null);
          }}
        >
          Bày lại bàn
        </button>
      </div>
    </div>
  );
}
