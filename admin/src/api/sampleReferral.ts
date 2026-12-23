// Dữ liệu mẫu cho Mã giới thiệu (chế độ xem mẫu, không gọi server).
import { ApiError } from "@/lib/apiError";
import { characterCode, referralReward } from "@/lib/referral";
import type { ReferralOut, ReferralRules, ReferralsPage, ReferralStats, ReferralTop } from "@/types/referral";

const H = 3_600_000;

/** `[referral]` của world.toml. */
export const REFERRAL_DEFAULT: ReferralRules = {
  enabled: false,
  percent: 5,
  invitee_percent: 5,
  days: 0,
  cap: 0,
  entry_days: 7,
  block_same_device: true,
  via_mail: true,
};

let rows: ReferralOut[] | null = null;

/** Mã mẫu, cố định theo nhân vật. */
function sampleCode(id: number): string {
  const letters = "BCFGHJKLMNPQRSTVXZ";
  let n = id * 7_919 + 1_234_567;
  return Array.from({ length: 6 }, () => {
    n = (n * 48_271) % 2_147_483_647;
    return letters[n % letters.length];
  }).join("");
}

/** Cứ 4 nhân vật thì người đầu giới thiệu ba người sau. */
function seed(people: { id: number; name: string }[]): ReferralOut[] {
  return people.slice(0, 36).flatMap((p, i) => {
    if (i % 4 === 0) return [];
    const inviter = people[i - (i % 4)];
    const donations = i % 3;
    const amount = donations * (20_000 + (i % 5) * 50_000);
    const r = referralReward(REFERRAL_DEFAULT, amount, 2);
    return [
      {
        inviteeId: p.id,
        inviteeName: p.name,
        inviterId: inviter.id,
        inviterName: inviter.name,
        code: sampleCode(inviter.id),
        at: Date.now() - i * 7 * H,
        donations,
        amount,
        inviterKim: r.inviter,
        inviteeKim: r.invitee,
      },
    ];
  });
}

const sum = (list: ReferralOut[], f: (r: ReferralOut) => number) => list.reduce((s, r) => s + f(r), 0);

function stats(all: ReferralOut[], kimPerThousand: number): ReferralStats {
  const ids = [...new Set(all.map((r) => r.inviterId))];
  const top: ReferralTop[] = ids.map((id) => {
    const mine = all.filter((r) => r.inviterId === id);
    return { inviterId: id, name: mine[0].inviterName, invited: mine.length, amount: sum(mine, (r) => r.amount), kim: sum(mine, (r) => r.inviterKim) };
  });
  return {
    links: all.length,
    inviters: ids.length,
    donations: sum(all, (r) => r.donations),
    amount: sum(all, (r) => r.amount),
    inviterKim: sum(all, (r) => r.inviterKim),
    inviteeKim: sum(all, (r) => r.inviteeKim),
    kimPerThousand,
    top: top.filter((t) => t.kim > 0).sort((a, b) => b.kim - a.kim).slice(0, 20),
  };
}

function list(all: ReferralOut[], q: URLSearchParams): ReferralsPage {
  const limit = Number(q.get("limit") ?? 20);
  const offset = Number(q.get("offset") ?? 0);
  const s = (q.get("search") ?? "").trim().toLowerCase();
  const hit = (id: number, name: string) => name.toLowerCase().startsWith(s) || String(id) === s || String(characterCode(id)) === s;
  const found = s ? all.filter((r) => hit(r.inviteeId, r.inviteeName) || hit(r.inviterId, r.inviterName) || r.code.toLowerCase() === s) : all;
  return { items: found.slice(offset, offset + limit), total: found.length, limit, offset };
}

export function sampleReferralFetch(
  method: string,
  p: string,
  q: URLSearchParams,
  ctx: { people: { id: number; name: string }[]; kimPerThousand: () => number },
): unknown {
  if (!p.startsWith("/referrals")) return undefined;
  rows ??= seed(ctx.people);
  if (method === "GET" && p === "/referrals") return list(rows, q);
  if (method === "GET" && p === "/referrals/stats") return stats(rows, ctx.kimPerThousand());
  const m = p.match(/^\/referrals\/(\d+)$/);
  if (!m || method !== "DELETE") return undefined;
  const id = Number(m[1]);
  if (!rows.some((r) => r.inviteeId === id)) throw new ApiError(404, "Nhân vật chưa nhập mã giới thiệu", undefined, "not_found");
  rows = rows.filter((r) => r.inviteeId !== id);
  return { removed: true };
}
