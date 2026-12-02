// Ghép một nhân vật từ các lớp sprite trong game-assets/characters (docs/app/character-sprites.md): mỗi lớp là một tấm PNG
// kèm `<mã + 99>.meta` (phiên bản 3, số big-endian) ghi các khung cắt và 10 động tác, mỗi bước một (khung, dx, dy) trên khung
// chung 168 × 162. Vẽ các lớp theo thứ tự truyền vào (thân 99000 → mặt → tóc hoặc mũ → áo → vũ khí), cắt sát rồi phóng to.
// Tóc và mũ trong tấm gốc màu xám, game tô màu bằng shader: thêm `:rrggbb` sau mã để tô.
//
//   node scripts/compose-character.mjs <ra.png> <động tác 0–9> <bước> <mã[:màu]>...
//   node scripts/compose-character.mjs hoa.png 0 0 99000 60300 92400:d84a2a 74300 89300
//
// Chỉ đọc được tấm `.meta` phiên bản 3 (không gồm đồ sự kiện vẽ pixel). `sharp` đi kèm Next nên đã có trong node_modules.
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import sharp from "sharp";

const DIR = path.join(path.dirname(fileURLToPath(import.meta.url)), "..", "..", "game-assets", "characters");
/** Lề quanh khung chung: tóc, mũ, vũ khí nhô ra ngoài 168 × 162. */
const MARGIN = 60;
const SCALE_HEIGHT = 340;

function readMeta(id) {
  const b = fs.readFileSync(path.join(DIR, `${id + 99}.meta`));
  let o = 0;
  const u8 = () => b[o++];
  const u16 = () => ((o += 2), b.readUInt16BE(o - 2));
  const i16 = () => ((o += 2), b.readInt16BE(o - 2));
  const version = u8();
  if (version !== 3) throw new Error(`${id}: .meta phiên bản ${version}, chỉ đọc phiên bản 3`);
  o += 4 + 2 + 2 + 1; // mã tấm, rộng, cao, loại
  const frames = Array.from({ length: u16() }, () => [u16(), u16(), u16(), u16()]);
  const actions = Array.from({ length: u8() }, () => {
    o += 1 + 2 + 2; // thứ tự, 168, 162
    return Array.from({ length: u8() }, () => [u16(), i16(), i16()]);
  });
  return { frames, actions };
}

const [out, action, step, ...layers] = process.argv.slice(2);
if (!out || layers.length === 0) {
  console.error("node scripts/compose-character.mjs <ra.png> <động tác> <bước> <mã[:màu]>...");
  process.exit(1);
}
const parts = [];
for (const spec of layers) {
  const [id, tint] = spec.split(":");
  const { frames, actions } = readMeta(Number(id));
  const steps = actions[Number(action)];
  const [frame, dx, dy] = steps[Math.min(Number(step), steps.length - 1)];
  const [x, y, w, h] = frames[frame];
  if (!w || !h) continue; // khung rỗng
  let img = sharp(path.join(DIR, `${id}.png`)).extract({ left: x, top: y, width: w, height: h });
  if (tint) img = img.tint(`#${tint}`);
  parts.push({ input: await img.png().toBuffer(), left: dx + MARGIN, top: dy + MARGIN });
}
const canvas = sharp({
  create: { width: 168 + 2 * MARGIN, height: 162 + 2 * MARGIN, channels: 4, background: { r: 0, g: 0, b: 0, alpha: 0 } },
});
const flat = await canvas.composite(parts).png().toBuffer();
await sharp(flat).trim().resize({ height: SCALE_HEIGHT, kernel: "nearest", fit: "inside" }).png().toFile(out);
console.log(out);
