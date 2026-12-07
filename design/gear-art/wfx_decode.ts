// Giải mã wfx_<meta>.dat.bytes (AES như trên máy, docs/app/character-sprites.md#hiệu-ứng-vũ-khí) ra JSON cho gear_wfx.py.
//   node --experimental-strip-types design/gear-art/wfx_decode.ts <vào.dat.bytes> <ra.json>
import { readFileSync, writeFileSync } from 'node:fs';
import { decodeAsset } from '../../src/protocol/items.ts';

const [src, out] = process.argv.slice(2);
writeFileSync(out, decodeAsset(readFileSync(src)));
