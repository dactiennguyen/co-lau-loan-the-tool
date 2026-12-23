// Mã hoá wfx_<meta>.json (gear_wfx.py) thành wfx_<meta>.dat.bytes như file gốc trên máy, để export-character-fx.ts đọc được
// cùng cách với wfx của game gốc (ngược với wfx_decode.ts). JSON được thu gọn trước khi mã hoá.
//   node --experimental-strip-types design/gear-art/wfx_encode.ts <vào.json> <ra.dat.bytes>
import { readFileSync, writeFileSync } from 'node:fs';
import { decodeAsset, encodeAsset } from '../../src/protocol/items.ts';

const [src, out] = process.argv.slice(2);
const json = Buffer.from(JSON.stringify(JSON.parse(readFileSync(src, 'utf8'))));
const enc = encodeAsset(json);
if (!decodeAsset(enc).equals(json)) throw new Error('mã hoá không giải ngược được');
writeFileSync(out, enc);
