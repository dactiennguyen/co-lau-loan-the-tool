// Dữ liệu mẫu cho Hệ thống › Bảo vệ tài khoản › Đăng ký, Đăng nhập (chế độ xem mẫu, không gọi server). Ngưỡng như
// game-server `register_guard`.
import { ApiError } from "@/lib/apiError";
import { guardProblem } from "@/lib/registerGuard";
import type { RegisterGuardRules, RegisterGuardSettings } from "@/types/registerGuard";

let settings: RegisterGuardSettings = {
  rules: {
    captchaGame: false,
    captchaWeb: true,
    captchaWhen: "suspicious",
    suspiciousAfter: 3,
    captchaLength: 5,
    captchaSecs: 120,
    perIpHour: 5,
    perSubnetHour: 20,
    totalHour: 0,
    captchaLoginGame: true,
    captchaLoginWeb: true,
    loginWhen: "afterFails",
    loginFailsAfter: 3,
    loginIpFails: 30,
    loginAccountFails: 10,
    loginLockMinutes: 15,
  },
  bounds: {
    suspiciousAfter: [1, 50],
    captchaLength: [4, 8],
    captchaSecs: [30, 600],
    perIpHour: [0, 100],
    perSubnetHour: [0, 500],
    totalHour: [0, 10_000],
    loginFailsAfter: [1, 50],
    loginIpFails: [0, 1000],
    loginAccountFails: [0, 1000],
    loginLockMinutes: [1, 1440],
  },
  signupsLastHour: 14,
  updatedAt: null,
  updatedBy: null,
};

export function sampleRegisterGuardFetch(method: string, p: string, body: unknown): unknown {
  if (p !== "/register-guard") return undefined;
  if (method === "PUT") {
    const rules = body as RegisterGuardRules;
    const problem = guardProblem(rules, settings);
    if (problem) throw new ApiError(400, problem, undefined, "invalid");
    settings = { ...settings, rules, updatedAt: Date.now(), updatedBy: "quantri" };
  }
  return settings;
}
