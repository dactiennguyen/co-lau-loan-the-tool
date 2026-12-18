// Chạy: npm test (node --test). Không nằm trong bản build.
import { test } from 'node:test'
import assert from 'node:assert/strict'
import {
  chestChance,
  chestOdds,
  chestSummary,
  donut,
  entriesOf,
  groupOutcomes,
  groupPool,
  groupShares,
  matchGroup,
  setEntries,
  setShare,
  setUnlockedAll,
  sharedUnlocked,
  startQualities,
  stopQualities,
  toChests,
  type GroupLike,
  type RollLike,
} from './dropChests.ts'

const near = (a: number, b: number) => assert.ok(Math.abs(a - b) < 1e-9, `${a} ≠ ${b}`)
const g = (weight: number, items: number[]): GroupLike => ({ weight, items, min: 1, max: 1, quality: 1 })
const roll = (chance: number, items: number[], extra: Partial<RollLike> = {}): RollLike => ({ chance, items, min: 1, max: 1, quality: 1, ...extra })
const GROUPS = [
  {
    key: 'nguyen_lieu_1',
    name: 'Nguyên liệu Bậc 1',
    items: [592, 598, 604, 610],
  },
]

test('dropChests: đổi bảng 1–10 của production sang hai rương', () => {
  // Ảnh admin 09/12: Xu khóa 60%, Đá 50%, Trang bị cấp 1 20%, Xu 60%, Kim Đan / Hoàn Linh 50%.
  const rows = [
    roll(0.6, [41], { min: 121, max: 148 }),
    roll(0.5, [411, 411, 411, 412]),
    roll(0.2, [], { gear_level: 1 }),
    roll(0.6, [40], { min: 5, max: 10 }),
    roll(0.5, [10001, 10001, 10001, 0], { unlocked: 0.1 }),
  ]
  const [things, money] = toChests(rows, (r) => `#${r.items[0] ?? 'gear'}`)
  assert.equal(things.name, 'Rương đồ')
  near(things.chance, 0.8)
  assert.deepEqual(
    things.groups.map((g) => g.weight),
    [50, 20, 50],
  )
  assert.equal(things.groups[1].gear_level, 1)
  assert.deepEqual(things.groups[1].items, [])
  assert.equal(things.groups[2].unlocked, 0.1)
  assert.equal(money.name, 'Rương tiền')
  near(money.chance, 0.84)
  assert.deepEqual(
    money.groups.map((g) => [g.items, g.min, g.max]),
    [
      [[41], 121, 148],
      [[40], 5, 10],
    ],
  )
  // Phần trận không ra gì giữ y như cũ (3,2%); mỗi trận tối đa 2 đống (0,8 món + 0,84 đống tiền) thay vì tới 5.
  const s = chestSummary(
    [things, money].map((c) => ({
      chance: c.chance,
      shares: groupShares(c),
      money: c.groups.map((g) => g.items.length > 0 && g.items.every((id) => id === 40 || id === 41)),
    })),
  )
  near(s.nothing, 0.2 * 0.16)
  near(s.perFight, 0.8)
  near(s.noItem, 0.2)
})

test('dropChests: dòng tỉ lệ 0 hay rỗng bị bỏ, nhóm vật phẩm được nhận', () => {
  const out = toChests([roll(0, [1]), roll(0.3, []), roll(0.7, [592, 598, 604, 610], { min: 2, max: 6 })], () => 'x', GROUPS)
  assert.equal(out.length, 1)
  assert.equal(out[0].groups.length, 1)
  assert.equal(out[0].groups[0].item_group, 'nguyen_lieu_1')
  assert.deepEqual(out[0].groups[0].items, [])
  near(out[0].chance, 0.7)
  assert.equal(matchGroup([592, 598], GROUPS), null)
  assert.deepEqual(
    toChests([], () => ''),
    [],
  )
})

test('dropChests: rương có Xu khóa và Xu, sự kiện chỉ nhân phần Xu (như server)', () => {
  const c = { chance: 0.5, groups: [g(80, [41]), g(20, [40])] }
  const pools = [[41], [40]]
  const o = chestOdds(c, pools, 200)
  near(o.chance, 0.6)
  near(o.chance * o.shares[0], 0.4)
  near(o.chance * o.shares[1], 0.2)
  const cap = chestOdds(c, pools, 1000)
  near(cap.chance, 1)
  near(cap.shares[0], 0.4)
  near(cap.shares[1], 0.6)
  assert.deepEqual(chestOdds(c, pools, 100), { chance: 0.5, shares: [0.8, 0.2] })
  // Nhóm vật phẩm chưa tải món (pool rỗng) không bị coi là nhóm Xu khóa: sự kiện vẫn nhân.
  near(chestOdds({ chance: 0.4, groups: [g(1, [])] }, [[]], 200).chance, 0.8)
})

test('dropChests: phần nhóm, món của nhóm, tỉ lệ rương sau sự kiện', () => {
  assert.deepEqual(
    groupShares({
      groups: [{ weight: 3 }, { weight: 1 }, { weight: -2 }] as never,
    }),
    [0.75, 0.25, 0],
  )
  assert.deepEqual(groupShares({ groups: [{ weight: 0 }] as never }), [])
  const gear = (l: number) => (l === 1 ? [48, 51] : [])
  assert.deepEqual(
    groupPool(
      {
        weight: 1,
        items: [],
        item_group: 'nguyen_lieu_1',
        min: 1,
        max: 1,
        quality: 1,
      },
      GROUPS,
      gear,
    ),
    GROUPS[0].items,
  )
  assert.deepEqual(groupPool({ weight: 1, items: [], gear_level: 1, min: 1, max: 1, quality: 1 }, GROUPS, gear), [48, 51])
  assert.deepEqual(
    groupPool(
      {
        weight: 1,
        items: [],
        item_group: 'khong_co',
        min: 1,
        max: 1,
        quality: 1,
      },
      GROUPS,
      gear,
    ),
    [],
  )
  const c = {
    chance: 0.6,
    groups: [{ weight: 1, items: [411], min: 1, max: 1, quality: 1 }],
  }
  near(chestChance(c, [[411]], 150), 0.9)
  near(chestChance(c, [[411]], 300), 1)
  near(chestChance(c, [[411]], 100, 50), 0.3)
  // Rương chỉ Xu khóa: sự kiện không nhân, Luyện Ngục vẫn nhân.
  near(chestChance(c, [[41]], 200), 0.6)
  near(chestChance(c, [[41]], 200, 50), 0.3)
  assert.equal(chestChance({ chance: 1, groups: [] }, []), 0)
})

test('dropChests: biểu đồ hai vòng cộng thành 1', () => {
  const outs = [[411, 411, 412], [10003]].map((items) => groupOutcomes({ weight: 1, items, min: 1, max: 1, quality: 1 }, [], () => []))
  const d = donut(
    0.8,
    [0.75, 0.25],
    outs,
    (i) => ['Đá', 'Trứng'][i],
    (id) => `#${id}`,
  )
  assert.deepEqual(
    d.inner.map((x) => x.name),
    ['Tạch', 'Đá', 'Trứng'],
  )
  near(
    d.inner.reduce((a, x) => a + x.value, 0),
    1,
  )
  near(
    d.outer.reduce((a, x) => a + x.value, 0),
    1,
  )
  near(d.outer.find((x) => x.name === '#411')!.value, 0.8 * 0.75 * (2 / 3))
  assert.equal(d.outer.find((x) => x.name === '#10003')!.group, 1)
})

test('dropChests: kéo % một món lấy từ món lớn nhất, món nhỏ giữ nguyên', () => {
  // Đá 50, Trang bị 20, Thuốc 30 → kéo Trang bị lên 40%: 20% lấy từ Đá (lớn nhất), Thuốc giữ 30.
  assert.deepEqual(setShare([50, 20, 30], 1, 0.4), [30, 40, 30])
  // Lớn nhất không đủ thì lấy tiếp món lớn kế.
  assert.deepEqual(setShare([40, 35, 25], 2, 0.9), [0, 10, 90])
  // Kéo xuống: phần thừa dồn cho món lớn nhất; món hiếm 0,3% không đổi.
  assert.deepEqual(setShare([69, 21, 0.3, 9.7], 1, 0.1), [80, 10, 0.3, 9.7])
  // Kéo lên: món hiếm vẫn giữ.
  assert.deepEqual(setShare([69, 21, 0.3, 9.7], 3, 0.2), [58.7, 21, 0.3, 20])
  // Phần cũ không cộng thành 100: đổi sang % trước.
  // [2, 1, 1] = 50/25/25; hai món bằng nhau thì lấy món đứng trước.
  assert.deepEqual(setShare([2, 1, 1], 0, 0.6), [60, 15, 25])
  // Tổng 0: chia đều rồi kéo; tổng vẫn đúng 100 sau làm tròn.
  assert.deepEqual(setShare([0, 0, 0], 0, 0.5), [50, 16.6667, 33.3333])
  // Món rất hiếm (0,004%) giữ nguyên khi kéo món khác.
  assert.equal(setShare([60, 39.996, 0.004], 0, 0.7)[2], 0.004)
  // Một món luôn 100; kéo về 100% thì các món khác 0.
  assert.deepEqual(setShare([7], 0, 0.2), [100])
  assert.deepEqual(setShare([50, 50], 0, 1), [100, 0])
  near(
    groupShares({
      groups: setShare([60, 30, 10], 2, 0.01).map((weight) => ({
        weight,
        items: [],
        min: 1,
        max: 1,
        quality: 1,
      })),
    })[2],
    0.01,
  )
})

test('dropChests: món riêng của nhóm (entries)', () => {
  const g: GroupLike = {
    weight: 20,
    items: [411, 411, 412],
    min: 1,
    max: 3,
    quality: 1,
    unlocked: 0.1,
  }
  // Nhóm cũ đọc như entries: mã lặp = nhiều phần, số lượng và không khóa của nhóm.
  assert.deepEqual(entriesOf(g), [
    { item: 411, weight: 2, min: 1, max: 3, unlocked: 0.1 },
    { item: 412, weight: 1, min: 1, max: 3, unlocked: 0.1 },
  ])
  // Nhóm cũ có cả tiền và đồ: tiền không nhận % không khóa (server từ chối).
  assert.deepEqual(entriesOf({ weight: 1, items: [41, 411], min: 1, max: 1, quality: 1, unlocked: 0.5 }), [
    { item: 41, weight: 1, min: 1, max: 1 },
    { item: 411, weight: 1, min: 1, max: 1, unlocked: 0.5 },
  ])
  setEntries(g, [
    { item: 411, weight: 75, min: 1, max: 3, unlocked: 0.5 },
    { item: 412, weight: 25, min: 5, max: 5 },
  ])
  assert.deepEqual(g.items, [])
  assert.equal(g.unlocked, undefined)
  assert.deepEqual(
    groupPool(g, [], () => []),
    [411, 412],
  )
  assert.deepEqual(
    groupOutcomes(g, [], () => []),
    [
      { id: 411, share: 0.75 },
      { id: 412, share: 0.25 },
    ],
  )
})

test('dropChests: % không khóa chung của cả nhóm, bỏ qua tiền', () => {
  const list = [
    { item: 411, weight: 1, min: 1, max: 1 },
    { item: 41, weight: 1, min: 100, max: 200 },
    { item: 412, weight: 1, min: 1, max: 1, unlocked: 0.3 },
  ]
  assert.equal(sharedUnlocked(list), null)
  setUnlockedAll(list, 0.3)
  assert.equal(sharedUnlocked(list), 0.3)
  assert.equal(list[1].unlocked, undefined, 'tiền không có không khóa')
  assert.equal(list[0].unlocked, 0.3)
  setUnlockedAll(list, 0)
  assert.equal(sharedUnlocked(list), 0)
  assert.ok(list.every((e) => !('unlocked' in e)), '0 thì bỏ trường như server ghi')
  assert.equal(sharedUnlocked([{ item: 40, weight: 1, min: 1, max: 1 }]), undefined)
  assert.equal(sharedUnlocked([]), undefined)
})

test('dropChests: bật "Theo %" giữ phẩm chất đang chọn, tắt về phẩm chất nhiều nhất', () => {
  const grp = g(1, [100])
  grp.quality = 2
  startQualities(grp)
  assert.deepEqual(grp.qualities, [0, 0, 10_000, 0])
  grp.qualities = [1000, 2000, 3000, 4000]
  stopQualities(grp)
  assert.equal(grp.quality, 3)
  assert.equal('qualities' in grp, false, 'tắt thì không ghi qualities, server theo bảng cấp như cũ')
})
