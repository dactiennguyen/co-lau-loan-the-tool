import test from 'node:test';
import assert from 'node:assert/strict';
import { createCipheriv } from 'node:crypto';
import { existsSync, readFileSync } from 'node:fs';
import { fixtures } from './fixtures.ts';
import { Writer } from '../src/protocol/protocol.ts';
import { bagAfter, characterExtra, characterGear, characterTail, currencies, gearUpdate, groundItems, inventory } from '../src/protocol/world.ts';
import { eggPackets } from './fixtures-egg.ts';
import { v111Packets } from './fixtures-v111.ts';
import { QuestBot } from '../src/bot/quest.ts';
import { decodeAsset, Items, parseItemTable, parseStatTable, RETIRED } from '../src/protocol/items.ts';
import { MapScanner } from '../src/bot/map-scan.ts';
import { buildRequest, decodeEvent } from '../src/protocol/events.ts';
import { emptyAtlas } from '../src/bot/atlas.ts';

const items = Items.load();

test('it1 and it0 layouts: every field in order, and no byte left over', () => {
  const it1 = new Writer().i32(1).i32(54).string('Nón Âu Lạc').string('').u8(0).i32(48).i32(90400).i32(0x01000000)
    .u8(1).u8(0).i32(1).u8(1).i32(60).i32(1).build();
  assert.deepEqual(parseItemTable(it1), [{ id: 54, name: 'Nón Âu Lạc', desc: '', type: 0, icon: 48, graphic: 90400, elementBits: 1,
    level: 1, gender: 0, stack: 1, e: 1, durability: 60, g: 1 }]);
  assert.throws(() => parseItemTable(Buffer.concat([it1, Buffer.from([0])])), /after the last item/);
  assert.deepEqual(parseStatTable(new Writer().i32(2).i32(6).string('# phòng thủ').i32(8).string('#% chí mạng').build()), { 6: '# phòng thủ', 8: '#% chí mạng' });
});

test('data/items.json: table 33 (30/11) + 5 remake items 733–737 (thú, cánh, thẻ Đấu Trường 7 ngày) + 6 level-151 weapons 738–743 + chests 744–747 + LN rings 748–749 + 48 level-151 set items 750–797 + Hồ Ly 798 + cải trang và rương cải trang 799–803 + danh hiệu 804–815 + Bùa bảo vệ thần cấp 816 + đồ Sự kiện Noel 817–824 + Bảo rương đồ cấp 151 825–828 + Chuyển hoá siêu cấp 830 + phù tẩy cánh, cải trang 831–832 + 4 pets 833–836 + Hộp Như Ý 837–840 + Cánh Liên Hoa, Điệp Vương 841–842 + bảo thạch, búa đục lỗ, Đá Tăng Sao 900–912 + cải trang Titan Lò Lửa, Thợ Săn Rồng 913–914 + Hộp Như Ý chọn món 915–918 + Bình Kinh Nghiệm 919–920, without the 40 original title cards: 823 items in id order, names seen on the phone, 31 stat templates', () => {
  const { book } = items;
  assert.equal(book.version, 33);
  assert.equal(book.items.length, 823);
  assert.ok(book.items.every((item, i) => i === 0 || item.id > book.items[i - 1].id));
  // Danh hiệu gốc đã bỏ (16/12): thẻ của bản làm lại là 723–726, 737 và 804–815.
  for (const id of [427, 431, 631, 641, 646, 669]) assert.equal(items.get(id), undefined);
  assert.deepEqual(book.items.filter(i => i.type === 7).map(i => i.id), [723, 724, 725, 726, 737, 804, 805, 806, 807, 808, 809, 810, 811, 812, 813, 814, 815]);
  assert.equal(book.items.filter(i => i.name !== RETIRED).length, 419);
  // Popups and quest rewards on the phone (E1, E2, s2c/35), and the ground-item ids of 13-drops-items.md.
  for (const [id, name] of [[0, 'Hoàn Linh Dược'], [1, 'Kim Đan Dược'], [2, 'Búa Sửa Chữa'], [3, 'Trứng Gà'], [41, 'Xu khóa'], [48, 'Nón Lá'],
    [54, 'Nón Âu Lạc'], [147, 'Áo Hào Kiệt'], [261, 'Rìu Âu Lạc'], [306, 'Nhẫn Trơn'], [412, 'Đá cấp 2'], [415, 'Đá cấp 5']] as const) assert.equal(items.name(id), name);
  assert.equal(Object.keys(book.stats).length, 31);
  // Table 29: Đá cấp stacks (999), Giày (type 8) and Dây Chuyền (type 9) are new gear.
  assert.deepEqual([items.get(411)?.stack, items.name(670), items.get(670)?.type, items.name(700), items.get(700)?.type], [999, 'Giày Hào Kiệt', 8, 'Dây Chuyền Trơn', 9]);
  // Table 32: item 727 (seen on Chợ trời) is Bùa Tự Động 1 giờ, icon 336.
  assert.deepEqual([items.name(727), items.get(727)?.icon, items.name(730)], ['Bùa Tự Động 1 giờ', 336, 'Rương Đá Nâng Cấp']);
  // Table 33: 731 and 732 are Ẩn Binh Phù (7 and 30 days), icons 432 and 433 (drawn for the remake 16/12, the game had 339 and 340).
  assert.deepEqual([items.name(731), items.get(731)?.icon, items.name(732), items.get(732)?.icon], ['Ẩn Binh Phù (7 ngày)', 432, 'Ẩn Binh Phù (30 ngày)', 433]);
  assert.deepEqual([items.name(744), items.name(748), items.name(750), items.name(797), items.name(798), items.name(799), items.name(801)], ['Rương Thú Cưng', 'Luyện Ngục Tầng 5', 'Nón Long Khải', 'Dây Chuyền Âu Cơ', 'Thú cưng Hồ Ly', 'Thuyền Trưởng Hải Tặc', 'Lãng Khách Samurai']);
  assert.equal(items.name(9999), '#9999');
});

test('s2c/46 holds Xu, Xu khoá and Lượng as i64 (E1: 500, 7370, 0 like the Bản thân panel)', () => {
  assert.deepEqual(currencies(Buffer.from(fixtures.currencies['s2c/46 E1'], 'hex')), { label: 'update Xu', xu: 500, xuKhoa: 7370, luong: 0 });
  const a2 = fixtures.scenario.stages.flatMap((st: any) => st.responses ?? []).find((r: any) => r.opcode === 46)?.hex;
  if (a2) assert.equal(currencies(Buffer.from(a2, 'hex')).xuKhoa, 1260);
});

test('s2c/46 of the game 1.1.1 build 6 (G6, sizuka 26/11) has an i32 after Lượng and still reads the three monies', () => {
  assert.deepEqual(currencies(Buffer.from(fixtures.currencies['s2c/46 G6'], 'hex')), { label: 'update Xu', xu: 3472, xuKhoa: 3_643_199, luong: 0, field4: 0 });
});

test('bag at login (s2c/42, E1) reads as the bag on the phone', () => {
  const bag = characterExtra(Buffer.from(fixtures['skills-items']['s2c/42 login'], 'hex'));
  assert.deepEqual(bag.items.map(i => items.describe(i)), ['Hoàn Linh Dược ×4', 'Đá cấp 2', 'Áo Hào Kiệt (+7 phòng thủ, +5 thân pháp)',
    'Nón Lá (+5 phòng thủ, +66 sinh lực)', 'Nhẫn Trơn (+9 sức tấn công, +1% chí mạng)', 'Đá cấp 5', 'Búa Sửa Chữa', 'Kim Đan Dược']);
});

test('gear slots of s2c/9: hat in slot 0 and weapon in slot 2 for manina (Lôi and Hỏa as their popups show), all 8 empty for the new character', () => {
  const gear = characterGear(Buffer.from(fixtures.profile['s2c/9 level 21'], 'hex'));
  assert.equal(gear.length, 8);
  assert.deepEqual(gear.map(g => g && `${g.slot} ${items.describe(g)} ${g.durability}`), ['0 Nón Âu Lạc (+4 phòng thủ, +58 sinh lực) 0', null,
    '2 Rìu Âu Lạc (+8 sức tấn công, +10 nội lực) 0', null, null, null, null, null]);
  assert.deepEqual(characterGear(Buffer.from(fixtures.profile['s2c/9 field01 4'], 'hex')), Array(8).fill(null));
  const events: Record<string, any>[] = [];
  new QuestBot({ maxFights: 1, items, log: e => events.push(e) }).onPacket(9, Buffer.from(fixtures.profile['s2c/9 level 21'], 'hex'));
  assert.deepEqual(events.find(e => e.event === 'gear')?.gear, ['0: Nón Âu Lạc (+4 phòng thủ, +58 sinh lực), hệ Lôi, độ bền 0/60', '2: Rìu Âu Lạc (+8 sức tấn công, +10 nội lực), hệ Hỏa, độ bền 0/60']);
});

test('offline assets: reverse the first 63 bytes, then AES-128-ECB; the real i0.dat starts with a 96 × 96 PNG', () => {
  // First 64 bytes of offline-a2/i0.dat (Hoàn Linh Dược) as pulled from the phone (31/10/2026).
  const head = Buffer.from('a22df3fe4403246b209d4fe48f511da87124735fd78433673d8850c95c0ed73dd60bb942dfb4ea0cbd2c57fb99aeb606a64a5c961c0c05831dd6db62da985676', 'hex');
  const png = decodeAsset(head, { padding: false });
  assert.equal(png.subarray(0, 16).toString('hex'), '89504e470d0a1a0a0000000d49484452');
  assert.deepEqual([png.readUInt32BE(16), png.readUInt32BE(20)], [96, 96]);
  // Round trip with padding, through the same key: encrypt then reverse is what the game stores.
  const plain = Buffer.from('any asset body, not a multiple of sixteen bytes long');
  const key = Buffer.from([-88, 76, -38, -24, -40, 117, 124, 91, 41, -31, 88, -51, -50, -9, 14, -3].map(b => b & 255));
  const c = createCipheriv('aes-128-ecb', key, null), stored = Buffer.concat([c.update(plain), c.final()]);
  stored.subarray(0, 63).reverse();
  assert.deepEqual(decodeAsset(stored), plain);
  // The game 1.1.0 key (com.e.sqa, native since 1.1.0): first 64 bytes of i336.dat (Bùa Tự Động 1 giờ) of CDN revision 137.
  const head110 = Buffer.from('9e7bbfe88739b6f23464721798a01638dd447fd871bc8f0c58f81017bde39b3c134d8af18f384e77e9ebc198f82a982b2785065af44b25514951794c7be75c25', 'hex');
  const png110 = decodeAsset(head110, { padding: false });
  assert.equal(png110.subarray(0, 16).toString('hex'), '89504e470d0a1a0a0000000d49484452');
  assert.deepEqual([png110.readUInt32BE(16), png110.readUInt32BE(20)], [96, 96]);
});

test('data/icons holds a WebP icon for every item in use', () => {
  const missing = [...new Set(items.book.items.filter(i => i.name !== RETIRED).map(i => i.icon))]
    .filter(n => { const p = `data/icons/i${n}.webp`; return !existsSync(p) || readFileSync(p).subarray(8, 12).toString() !== 'WEBP'; });
  assert.deepEqual(missing, []);
});

test('map scanner names the items on the ground of each map (s2c/1184)', () => {
  const groundItem = (w: Writer, id: number, uuid: string, quantity: number, x: number, stats: [number, number][]) => {
    w.u8(0xfe).i32(id).string(uuid).i32(0).i32(stats.length ? 60 : -1).i32(quantity).u8(0).u8(stats.length ? 1 : 0xff).i32(0).u8(0).u8(stats.length ? 1 : 0).u8(stats.length);
    for (const [s, v] of stats) w.i32(s).i32(v);
    w.i32(x).i32(640).i32(0x1a1).i32(0);
  };
  const w = new Writer().string('M2').i32(2);
  groundItem(w, 41, 'f573bf90', 123, 1391, []); groundItem(w, 312, 'fdcdeddb', 1, 1455, [[5, 6], [1, 10]]);
  const payload = w.build(), events: Record<string, any>[] = [];
  assert.equal(groundItems(payload).items.length, 2);
  new MapScanner({ atlas: emptyAtlas(), log: e => events.push(e), items }).onPacket(1184, payload);
  assert.deepEqual(events.find(e => e.event === 'ground_items')?.items, ['Xu khóa ×123 @1391,640', 'Nhẫn Hào Kiệt (+6 sức tấn công, +10 cường lực) @1455,640']);
});

test('pickup on the phone (P3, Tiheo1 at M10): c2s/1188 carries the uuid of the chest, the server answers with money, a notice and the removal', () => {
  const uuid = 'cd89eb9a-24f3-4cfd-a3e2-66046f4b11f5', sent = '00000024' + Buffer.from(uuid).toString('hex');
  assert.equal(buildRequest(1188, { uuid }).toString('hex'), sent);
  assert.deepEqual(decodeEvent('c2s', 1188, Buffer.from(sent, 'hex')).fields, { uuid });
  // 52, 54 and 56 ms after it: s2c/46 (Xu, Xu khóa, Lượng), s2c/1256, s2c/1183 for the whole map.
  assert.deepEqual(decodeEvent('s2c', 1256, Buffer.from('000000002842e1baa16e2076e1bbab61206e68e1baad6e20c491c6b0e1bba36320343734205875206b68c3b361', 'hex')).fields?.text, 'Bạn vừa nhận được 474 Xu khóa');
  assert.deepEqual(decodeEvent('s2c', 1183, Buffer.from('000000034d3130' + sent, 'hex')).fields, { mapId: 'M10', uuid });
});

test('item actions on the phone (P4): equip and unequip c2s/1186, use c2s/84, repair c2s/48; the new gear in s2c/37', () => {
  assert.deepEqual([buildRequest(1186, { action: 1, slot: 5 }), buildRequest(1186, { action: 0, slot: 39 }), buildRequest(84, { slot: 3 }), buildRequest(48, { slot: 2 })]
    .map(b => b.toString('hex')), ['0100000005', '0000000027', '00000003', '0000000002']);
  assert.deepEqual(decodeEvent('c2s', 1186, Buffer.from('0100000005', 'hex')).fields, { action: 1, slot: 5 });
  const gear = (k: string) => gearUpdate(Buffer.from(fixtures.equip[k], 'hex')).gear.map(g => g && `${g.slot} ${items.describe(g)} +${g.field0}`);
  assert.deepEqual(gear('s2c/37 unequip pet'), ['0 Nón Hào Kiệt (+51 phòng thủ, +49 cường lực) +8', '1 Áo Thuật Sĩ (+52 phòng thủ, +547 sinh lực) +8',
    '2 Chiến Đao (+67 sức tấn công, +46 cường lực) +8', '3 Nhẫn Đại Hiệp (+56 sức tấn công, +57 cường lực) +8', null, null, null, null]);
  assert.equal(gear('s2c/37 equip pet')[5], '5 Thú cưng Chồn nhỏ (+19 cường lực) +0');
  assert.deepEqual(decodeEvent('s2c', 1186, Buffer.from('00000001', 'hex')).fields, { action: 1 });
});

test('K3 (bot TS, Tiheo2 at M1): far pickup to the bag (s2c/51), refusals, and Vứt bỏ = c2s/1186 action 2 (s2c/83)', () => {
  // s2c/51 after picking a Đá cấp 2 another player dropped 17 s before: the bag slot that now holds it.
  const slot51 = 'ffffffff0000000001060000019c0000002434336363626635352d356439372d346434312d393838342d32656263663039396366356300000000ffffffff0000000100ff00000000000000';
  const f = decodeEvent('s2c', 51, Buffer.from(slot51, 'hex')).fields as any;
  assert.deepEqual([f.a, f.b, f.flag, f.item.slot, items.describe(f.item), f.item.uuid], [-1, 0, 1, 6, 'Đá cấp 2', '43ccbf55-5d97-4d41-9884-2ebcf099cf5c']);
  // The same uuid again, and a drop of another player younger than ~16 s: s2c/1256 with field 1.
  const refusal = (text: string) => { const b = Buffer.from(text); return Buffer.concat([Buffer.from([1]), Buffer.from([0, 0, 0, b.length]), b]); };
  assert.deepEqual(decodeEvent('s2c', 1256, refusal('Không thể nhặt vật phẩm của người khác')).fields, { field: 1, text: 'Không thể nhặt vật phẩm của người khác' });
  // Vứt bỏ: com.g.c.sqbz.run1 calls sqlq.b45(2, slot); the server answers s2c/83 (slot, 0) and the item is gone.
  assert.equal(buildRequest(1186, { action: 2, slot: 4 }).toString('hex'), '0200000004');
  assert.deepEqual(decodeEvent('s2c', 83, Buffer.from('0000000400000000', 'hex')).fields, { slot: 4, left: 0 });
  // Sắp xếp (I1): c2s/1257 carries nothing; the server sends the whole bag again (s2c/1187), its slots numbered anew.
  assert.equal(buildRequest(1257, {}).length, 0);
  assert.deepEqual(decodeEvent('c2s', 1257, Buffer.alloc(0)).fields, {});
});

test('Đập Trứng Gà (Log lỗi of 02/11): s2c/1187 kind 2 is what is left in one bag slot, as s2c/83', () => {
  const egg = (k: string) => Buffer.from(eggPackets[k], 'hex');
  assert.equal(buildRequest(84, { slot: 32 }).toString('hex'), eggPackets['c2s/84 Dùng ô 32']);
  const left = inventory(egg('s2c/1187 loại 2'));
  assert.deepEqual(left, { kind: 2, capacity: -1, items: [], left: { slot: 32, quantity: 2 } });
  const bag = [{ slot: 31, itemId: 412, quantity: 1 }, { slot: 32, itemId: 3, quantity: 3 }];
  assert.deepEqual(bagAfter(bag, left), [{ slot: 31, itemId: 412, quantity: 1 }, { slot: 32, itemId: 3, quantity: 2 }]);
  // The last egg leaves the slot empty.
  assert.deepEqual(bagAfter(bag, inventory(Buffer.from('022000000000', 'hex'))), [{ slot: 31, itemId: 412, quantity: 1 }]);
  // What came out of it, and the fee.
  assert.equal((decodeEvent('s2c', 1256, egg('s2c/1256 nhận Huyết Thạch')).fields as any).text, 'Bạn vừa nhận được 1 Huyết Thạch');
  assert.equal((decodeEvent('s2c', 1256, egg('s2c/1256 đập trứng')).fields as any).text, 'Đập Trứng Gà thành công, trừ 500 Xu khóa');
  // The bag of s2c/42 starts with 2 too, and is still read as the whole bag.
  const login = characterExtra(Buffer.from(fixtures['skills-items']['s2c/42 login'], 'hex'));
  assert.deepEqual([login.kind, login.capacity, login.items.length], [2, 42, 8]);
});

test('P5 on the phone (Tiheo2): Lái Buôn menu, the shop, buying for Xu khóa, and a potion used in battle (c2s/44)', () => {
  // c2s/13 (M1, 106) → s2c/57 menu; Dược phẩm → c2s/57 (1, M1, 106) → s2c/1190 shop.
  const menu = decodeEvent('s2c', 57, Buffer.from('000000030000000a4cc3a169204275c3b46e00000030e1bb9e206368e1bb972074612063c3b32072e1baa574206e6869e1bb8175206dc3b36e20c491e1bb932074e1bb91742e000000000856c5a9206b68c3ad010000000e44c6b0e1bba363207068e1baa96d020000001643e1bbad612068c3a06e67205b4cc6b0e1bba36e675d', 'hex')).fields as any;
  assert.deepEqual([menu.npc, menu.text, menu.options.map((o: any) => `${o.option} ${o.label}`)], ['Lái Buôn', 'Ở chỗ ta có rất nhiều món đồ tốt.', ['0 Vũ khí', '1 Dược phẩm', '2 Cửa hàng [Lượng]']]);
  assert.equal(buildRequest(57, { option: 1, mapId: 'M1', npcId: 106 }).toString('hex'), '01000000024d310000006a');
  const shop = decodeEvent('s2c', 1190, Buffer.from('060000000c56e1baad74205068e1baa96d000000080000000000000000000000006dffffffff0000000101ff000000000000000000000000000100000001000000006dffffffff0000000101ff0000000000000000000000000002000000020000000049ffffffff0000000101ff0000000000000000000000000004000000000100000078ffffffff0000000100ff0000000000000000000000000005000000010100000078ffffffff0000000100ff0000000000000000000000000006000000020100000050ffffffff0000000100ff000000000000000000000000019f000000100000000fa0ffffffff0000000101ff00000000000000000000000001e70000001500000001f4ffffffff0000000101ff00000000000000000000', 'hex')).fields as any;
  assert.deepEqual([shop.kind, shop.title], [6, 'Vật Phẩm']);
  assert.deepEqual(shop.items.map((i: any) => `${i.shopId}: ${items.get(i.itemId)?.name} ${i.price} ${i.currency ? 'Xu khóa' : 'Xu'}`), ['0: Hoàn Linh Dược 109 Xu', '1: Kim Đan Dược 109 Xu',
    '2: Búa Sửa Chữa 73 Xu', '4: Hoàn Linh Dược 120 Xu khóa', '5: Kim Đan Dược 120 Xu khóa', '6: Búa Sửa Chữa 80 Xu khóa', '415: Bình Huyết Linh (Rỗng) 4000 Xu', '487: Băng Tâm 500 Xu']);
  // Mua: shop slot 0 is paid in Xu (Tiheo2 has none), slot 4 in Xu khóa.
  assert.deepEqual([buildRequest(1190, { shopId: 0 }), buildRequest(1190, { shopId: 4, quantity: 1 })].map(b => b.toString('hex')), ['000000000000000001', '000000000400000001']);
  assert.deepEqual(decodeEvent('s2c', 1256, Buffer.from('01000000234b68c3b46e6720c491e1bba720587520c491e1bb83207468e1bbb163206869e1bb876e', 'hex')).fields, { field: 1, text: 'Không đủ Xu để thực hiện' });
  assert.deepEqual(decodeEvent('s2c', 1256, Buffer.from('010000003242e1baa16e2076e1bbab61206d7561207468c3a06e682063c3b46e6721203120486fc3a06e204c696e682044c6b0e1bba363', 'hex')).fields, { field: 1, text: 'Bạn vừa mua thành công! 1 Hoàn Linh Dược' });
  assert.equal((decodeEvent('s2c', 46, Buffer.from('0000000975706461746520587500000000000000000000000000000d600000000000000000', 'hex')).fields as any).xuKhoa, 3424);
  // In a timed battle with Sơn Tặc: Túi đồ → Hoàn Linh Dược (bag slot 4); HP 31 → 67, the slot is left empty (s2c/83).
  const uuid = 'f88a4c00-bcb7-49bf-8a30-93e3dbbff9ca';
  assert.equal(buildRequest(44, { battleUuid: uuid, slot: 4 }).toString('hex'), '0000002466383861346330302d626362372d343962662d386133302d3933653364626266663963610000000000000004');
  const used = decodeEvent('s2c', 44, Buffer.from('0000000100000000fafab599000000000000000400000000000000000100000008547475616e616e68ffffffff0000000043ffffffffffffffff0000000100000008547475616e616e6800', 'hex')).fields as any;
  assert.deepEqual([used.slot, used.units.map((u: any) => `${u.name} ${u.hp}`), used.end], [4, ['Ttuananh 67'], false]);
});

test('tail of s2c/9: the x2 EXP star (item 7, rate 200000, time left) and the faction; none for manina', () => {
  assert.deepEqual(characterTail(Buffer.from(fixtures.equip['s2c/9 symap'], 'hex')), { field: 1, appearanceBytes: 203,
    effects: [{ key: 'ef7', rate: 200000, field: 0, remainingMs: 13257567 }], factionField: 2, faction: 'Thiên Tôn', factionFlags: [1, 0] });
  assert.deepEqual(characterTail(Buffer.from(fixtures.profile['s2c/9 level 21'], 'hex')).effects, []);
  assert.match(items.get(7)!.desc, /^Tăng x2 kinh nghiệm trong 24 giờ/);
});

test('s2c/9 after the server update of 22/11 (game 1.1.1): one more string after the faction, the character\'s code', () => {
  const p = Buffer.from(v111Packets['s2c/9'], 'hex');
  const tail = characterTail(p);
  assert.equal(tail.code, '100005131');
  assert.equal(tail.faction, 'Chiến');
  assert.equal(characterGear(p).length, 10);
  // A packet of before the update has no such string and still reads to its end.
  assert.equal(characterTail(Buffer.from(fixtures.equip['s2c/9 symap'], 'hex')).code, undefined);
});

test('c2s/1282: a clean phone, sent right after s2c/4 as the game does (02-login.md#c2s-1282)', () => {
  assert.equal(buildRequest(1282, {}).toString('hex'), '000000');
  assert.deepEqual(decodeEvent('c2s', 1282, buildRequest(1282, {})).fields, { adb: 0, devOptions: false, accessibility: 0 });
});
