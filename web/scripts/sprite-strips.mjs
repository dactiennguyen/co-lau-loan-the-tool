// Cắt khung quái từ tấm trong game-assets/mobs thành một dải ngang các ô bằng nhau, cho web chạy bằng CSS steps().
// Các khung trong tấm gốc không đều nhau, nên dò khung theo vùng trong suốt: dải hàng có điểm ảnh, rồi trong một dải,
// các đoạn cột có điểm ảnh. Chạy: node scripts/sprite-strips.mjs (ghi public/game/mobs/<mã>.png và in số khung).
// `sharp` không khai trong package.json: nó đi kèm Next (phụ thuộc tùy chọn để tối ưu ảnh) nên đã có trong node_modules.
import sharp from "sharp";
import path from "node:path";
import { fileURLToPath } from "node:url";

const root = path.join(path.dirname(fileURLToPath(import.meta.url)), "..");
const assets = path.join(root, "..", "game-assets", "mobs");
const out = path.join(root, "public", "game", "mobs");
/** Mã tấm, dải hàng dùng (0 là dải đầu), chiều cao ô khi xuất. */
const SHEETS = [
  { id: "101018", band: 1, height: 220 },
  { id: "100228", band: 0, height: 220 },
  { id: "100298", band: 0, height: 220 },
  { id: "101028", band: 2, height: 220 },
];
const ALPHA = 24;

/** Đoạn liên tiếp có `on(i)` đúng, gộp các khe hẹp hơn `gap`. */
function runs(n, on, gap) {
  const res = [];
  let start = -1;
  let last = -1;
  for (let i = 0; i < n; i++) {
    if (!on(i)) continue;
    if (start < 0) start = i;
    else if (i - last > gap) {
      res.push([start, last]);
      start = i;
    }
    last = i;
  }
  if (start >= 0) res.push([start, last]);
  return res;
}

for (const s of SHEETS) {
  const file = path.join(assets, `${s.id}.png`);
  const { data, info } = await sharp(file).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  const { width: W, height: H } = info;
  const a = (x, y) => data[(y * W + x) * 4 + 3];
  const rowHas = (y) => {
    for (let x = 0; x < W; x++) if (a(x, y) > ALPHA) return true;
    return false;
  };
  const bands = runs(H, rowHas, 2).filter(([y0, y1]) => y1 - y0 > 20);
  const [y0, y1] = bands[s.band];
  const colHas = (x) => {
    for (let y = y0; y <= y1; y++) if (a(x, y) > ALPHA) return true;
    return false;
  };
  const cols = runs(W, colHas, 3).filter(([x0, x1]) => x1 - x0 > 20);
  // Khung: cột trong dải, cắt sát trên dưới.
  const frames = cols.map(([x0, x1]) => {
    let top = y1;
    let bottom = y0;
    for (let y = y0; y <= y1; y++)
      for (let x = x0; x <= x1; x++)
        if (a(x, y) > ALPHA) {
          if (y < top) top = y;
          if (y > bottom) bottom = y;
          break;
        }
    return { left: x0, top, width: x1 - x0 + 1, height: bottom - top + 1 };
  });
  const cellW = Math.max(...frames.map((f) => f.width)) + 8;
  const cellH = Math.max(...frames.map((f) => f.height)) + 8;
  // Đặt mỗi khung giữa ô theo chiều ngang, sát đáy (chân đứng cùng một chỗ).
  const parts = await Promise.all(
    frames.map(async (f, i) => ({
      input: await sharp(file).extract(f).toBuffer(),
      left: i * cellW + Math.round((cellW - f.width) / 2),
      top: cellH - 4 - f.height,
    })),
  );
  const strip = sharp({
    create: { width: cellW * frames.length, height: cellH, channels: 4, background: { r: 0, g: 0, b: 0, alpha: 0 } },
  }).composite(parts);
  const scale = s.height / cellH;
  const outW = Math.round(cellW * scale) * frames.length;
  await sharp(await strip.png().toBuffer())
    .resize({ width: outW, height: s.height, fit: "fill" })
    .png({ compressionLevel: 9 })
    .toFile(path.join(out, `${s.id}.png`));
  console.log(JSON.stringify({ id: s.id, bands: bands.length, frames: frames.length, cell: [Math.round(cellW * scale), s.height] }));
}
