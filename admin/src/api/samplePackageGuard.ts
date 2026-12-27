// Dữ liệu mẫu cho Cảnh báo › App nguy hiểm (chế độ xem mẫu, không gọi server). Tài khoản, máy, IP đều là giả.
import type { PackageHit, PackageHitGroup, PackageHitsPage } from "@/types";

const H = 3_600_000;

const MEMORY: PackageHitGroup = { name: "Hack bộ nhớ", allow: false, packages: ["com.cih.game_cih"] };
const PATCHER: PackageHitGroup = { name: "Sửa app", allow: false, packages: ["com.chelpus.lackypatch"] };
const CLONE: PackageHitGroup = { name: "Nhân bản app", allow: true, packages: ["com.lbe.parallel.intl", "com.vmos.pro"] };
const HOOK: PackageHitGroup = { name: "Hook, bắt gói tin", allow: true, packages: ["org.lsposed.manager"] };
const JAILBREAK: PackageHitGroup = { name: "Jailbreak", allow: true, packages: ["cydia", "filza"] };

/** Máy mẫu: [nền tảng, máy, hệ điều hành, tài khoản, nhóm, giờ trước, số lần, giờ lần đầu]. */
const SEED: [string, string, string, string, PackageHitGroup[], number, number, number][] = [
  ["android", "Xiaomi Redmi Note 11", "Android OS 12 / API-31", "", [MEMORY], 0.2, 3, 2],
  ["android", "Samsung Galaxy A32", "Android OS 13 / API-33", "nick_mau_01", [CLONE], 0.6, 12, 70],
  ["ios", "iPhone12,1", "iOS 16.7.2", "nick_mau_02", [JAILBREAK], 1.5, 5, 30],
  ["android", "OPPO A57", "Android OS 12 / API-31", "nick_mau_03", [PATCHER, HOOK], 3, 2, 4],
  ["android", "Vivo Y21", "Android OS 11 / API-30", "nick_mau_04", [HOOK], 7, 21, 200],
  ["android", "Realme C55", "Android OS 13 / API-33", "", [MEMORY, CLONE], 11, 1, 11],
  ["android", "Samsung Galaxy M12", "Android OS 12 / API-31", "nick_mau_05", [CLONE], 26, 40, 400],
  ["ios", "iPhone10,4", "iOS 15.8", "", [JAILBREAK], 30, 1, 30],
  ["android", "Xiaomi Poco X3", "Android OS 12 / API-31", "nick_mau_06", [MEMORY], 52, 6, 80],
  ["android", "Nokia G20", "Android OS 11 / API-30", "nick_mau_07", [HOOK, CLONE], 75, 9, 300],
  ["android", "Huawei Nova 7i", "Android OS 10 / API-29", "", [PATCHER], 98, 2, 99],
  ["android", "Tecno Spark 10", "Android OS 13 / API-33", "nick_mau_08", [CLONE], 130, 15, 500],
];

/** Mã máy giả 32 ký tự hex, cố định theo số thứ tự. */
function fakeId(i: number): string {
  let n = i * 2_654_435 + 97_531;
  return Array.from({ length: 32 }, () => {
    n = (n * 48_271) % 2_147_483_647;
    return (n % 16).toString(16);
  }).join("");
}

let rows: PackageHit[] | null = null;

function seed(): PackageHit[] {
  const now = Date.now();
  return SEED.map(([platform, model, os, username, groups, ago, hits, first], i) => {
    // Máy thứ 6 không có mã máy (client không gửi): khoá theo IP.
    const deviceId = i === 5 ? "" : fakeId(i + 1);
    const ip = `10.0.${i % 3}.${20 + i * 7}`;
    return {
      deviceKey: deviceId || `ip:${ip}`,
      platform,
      model,
      os,
      deviceId,
      ip,
      username,
      groups,
      blocked: groups.some((g) => !g.allow),
      firstAt: now - first * H,
      at: now - ago * H,
      hits,
    };
  });
}

/** Chuỗi con (không phân biệt hoa thường) của tài khoản, tên máy, mã máy, IP, tên gói hay tên nhóm, như server. */
function matches(r: PackageHit, s: string): boolean {
  const hay = [r.username, r.model, r.deviceId, r.ip, ...r.groups.flatMap((g) => [g.name, ...g.packages])];
  return hay.some((x) => x.toLowerCase().includes(s));
}

function list(all: PackageHit[], q: URLSearchParams): PackageHitsPage {
  const limit = Math.min(200, Math.max(1, Number(q.get("limit") ?? 50)));
  const offset = Number(q.get("offset") ?? 0);
  const blocked = q.get("blocked");
  const s = (q.get("search") ?? "").trim().toLowerCase();
  const found = all
    .filter((r) => blocked == null || r.blocked === (blocked === "true"))
    .filter((r) => !s || matches(r, s))
    .sort((a, b) => b.at - a.at);
  return { items: found.slice(offset, offset + limit), total: found.length, limit, offset };
}

export function samplePackageHitsFetch(method: string, p: string, q: URLSearchParams): unknown {
  if (method !== "GET" || p !== "/package-hits") return undefined;
  rows ??= seed();
  return list(rows, q);
}
