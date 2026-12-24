// Dữ liệu mẫu cho Hệ thống › Bảo vệ tài khoản › Xác minh Gmail (chế độ xem mẫu, không gọi server).
import { ApiError } from "@/lib/apiError";
import { verifyProblem } from "@/lib/emailVerify";
import type { AccountVerify, EmailVerifyRules, EmailVerifySettings } from "@/types/emailVerify";

let settings: EmailVerifySettings = {
  rules: {
    enabled: false,
    required: true,
    accountsPerGmail: 1,
    resendSecs: 60,
    sendsPerHour: 5,
    sendsPerIpHour: 60,
    wrongMax: 5,
    codeMinutes: 15,
  },
  bounds: {
    accountsPerGmail: [0, 100],
    resendSecs: [30, 600],
    sendsPerHour: [1, 20],
    sendsPerIpHour: [0, 1000],
    wrongMax: [3, 10],
    codeMinutes: [5, 60],
  },
  active: false,
  emailActive: false,
  verified: 12,
  accounts: 1490,
  stuck: 37,
  updatedAt: null,
  updatedBy: null,
};
const verifiedAt = new Map<string, number>();
const emails = new Map<string, string>();

export interface SampleAccount {
  username: string;
  id: number;
  name: string;
}

export function sampleEmailVerifyFetch(
  method: string,
  p: string,
  body: unknown,
  ctx: { emailActive: boolean; accounts: SampleAccount[] },
): unknown {
  if (p === "/email-verify") {
    settings = { ...settings, emailActive: ctx.emailActive };
    if (method === "PUT") {
      const rules = body as EmailVerifyRules;
      const problem = verifyProblem(rules, settings);
      if (problem) throw new ApiError(400, problem, undefined, "invalid");
      settings = { ...settings, rules, updatedAt: Date.now(), updatedBy: "quantri" };
    }
    settings = { ...settings, active: settings.rules.enabled && ctx.emailActive };
    return settings;
  }
  const m = /^\/accounts\/([^/]+)\/(email|email-verify)$/.exec(p);
  if (!m) return undefined;
  const username = decodeURIComponent(m[1]).trim().toLowerCase();
  const a = ctx.accounts.find((x) => x.username === username);
  if (!a) throw new ApiError(404, `Không có tài khoản ${username}`, undefined, "not_found");
  if (method === "POST" && m[2] === "email") {
    const email = (body as { email: string }).email.trim().toLowerCase();
    if (!/^[a-z0-9.]{6,30}@gmail\.com$/.test(email)) throw new ApiError(400, "Địa chỉ Gmail không hợp lệ!", undefined, "invalid");
    emails.set(username, email);
    verifiedAt.delete(username);
  } else if (method === "POST") {
    if ((body as { verified: boolean }).verified) verifiedAt.set(username, Date.now());
    else verifiedAt.delete(username);
  }
  return {
    username,
    email: emails.get(username) ?? "nguyenvanmau@gmail.com",
    emailVerifiedAt: verifiedAt.get(username) ?? null,
    characterId: a.id,
    characterName: a.name,
  } satisfies AccountVerify;
}
