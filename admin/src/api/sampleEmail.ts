// Dữ liệu mẫu cho Hệ thống › Gửi email (chế độ xem mẫu, không gọi server, không gửi thư thật). Key mẫu là giả.
import { ApiError } from "@/lib/apiError";
import { isAddress, keyProblem, senderProblem } from "@/lib/email";
import type { EmailSettings, EmailSettingsRequest } from "@/types/email";

/** Tên miền coi như đã xác minh trên Resend; địa chỉ gửi tên miền khác thì thư thử bị Resend từ chối (như thật). */
const VERIFIED = "anhhungloanthe.com";

/** Vừa nhập key và địa chỉ gửi, chưa bật công tắc. */
let settings: EmailSettings = {
  enabled: false,
  active: false,
  sender: `Anh Hùng Loạn Thế <no-reply@${VERIFIED}>`,
  hasKey: true,
  keyHint: "9fQx",
  updatedAt: Date.now() - 26 * 3_600_000,
  updatedBy: "quantri",
  keyMin: 10,
  keyMax: 200,
  codeMinutes: 15,
  resendSecs: 60,
  sendsPerHour: 5,
};

const invalid = (text: string) => new ApiError(400, text, undefined, "invalid");

/** Như `game_server::email::set_settings`. */
function save(b: EmailSettingsRequest): EmailSettings {
  const sender = (b.sender ?? "").trim();
  if ((sender || b.enabled) && senderProblem(sender))
    throw invalid("Địa chỉ gửi phải dạng no-reply@tên-miền hoặc Tên <no-reply@tên-miền>");
  let hasKey = settings.hasKey;
  let keyHint = settings.keyHint;
  const k = b.apiKey == null ? null : b.apiKey.trim();
  if (k === "") {
    hasKey = false;
    keyHint = null;
  } else if (k != null) {
    const problem = keyProblem(k, settings.keyMin, settings.keyMax);
    if (problem) throw invalid(problem.replace(/ \(đang \d+\)$/, ""));
    hasKey = true;
    keyHint = k.slice(-4);
  }
  if (b.enabled && !hasKey) throw invalid("Chưa nhập key Resend nên chưa bật được");
  settings = {
    ...settings,
    enabled: b.enabled,
    sender,
    hasKey,
    keyHint,
    active: b.enabled && hasKey && !senderProblem(sender),
    updatedAt: Date.now(),
    updatedBy: "quantri",
  };
  return settings;
}

/** Như `game_server::email::send_test`; tên miền chưa xác minh thì trả lời Resend ở `details.resend`. */
function test(body: { to?: string } | undefined) {
  const to = (body?.to ?? "").trim();
  if (!isAddress(to)) throw invalid("Địa chỉ nhận thư thử không hợp lệ");
  if (!settings.hasKey) throw invalid("Chưa nhập key Resend nên chưa bật được");
  if (senderProblem(settings.sender)) throw invalid("Địa chỉ gửi phải dạng no-reply@tên-miền hoặc Tên <no-reply@tên-miền>");
  const domain = settings.sender.replace(/>$/, "").split("@").pop() ?? "";
  if (domain !== VERIFIED)
    throw new ApiError(
      400,
      "Chưa gửi được thư, hãy thử lại sau",
      { resend: `Resend 403: The ${domain} domain is not verified. Please, add and verify your domain on https://resend.com/domains` },
      "invalid",
    );
  return { to };
}

export function sampleEmailFetch(method: string, p: string, body: unknown): unknown {
  if (p === "/email-settings" && method === "GET") return settings;
  if (p === "/email-settings" && method === "PUT") return save(body as EmailSettingsRequest);
  if (p === "/email-settings/test" && method === "POST") return test(body as { to?: string } | undefined);
  return undefined;
}
