// Dữ liệu mẫu cho Hệ thống › Bảo vệ tài khoản › Gửi email (chế độ xem mẫu, không gọi server, không gửi thư thật). Key mẫu là giả.
import { ApiError } from "@/lib/apiError";
import { isAddress, keyProblem, senderProblem, usableProviders } from "@/lib/email";
import type { EmailSettings, EmailSettingsRequest, MailProvider } from "@/types/email";

/** Tên miền coi như đã xác minh trên các dịch vụ; địa chỉ gửi tên miền khác thì thư thử bị từ chối (như thật). */
const VERIFIED = "thapnhisuquan.com";

/** Resend đã có key và đang bật, Brevo chưa cấu hình; công tắc chung chưa bật. */
let settings: EmailSettings = {
  enabled: false,
  active: false,
  sender: `Thập Nhị Sứ Quân <no-reply@${VERIFIED}>`,
  providers: [
    { provider: "resend", name: "Resend", enabled: true, hasKey: true, keyHint: "9fQx", pausedSecs: 0, lastError: null },
    { provider: "brevo", name: "Brevo", enabled: false, hasKey: false, keyHint: null, pausedSecs: 0, lastError: null },
  ],
  pauseMinutes: 10,
  updatedAt: Date.now() - 26 * 3_600_000,
  updatedBy: "quantri",
  keyMin: 10,
  keyMax: 200,
  codeMinutes: 15,
  resendSecs: 60,
  sendsPerHour: 5,
};

const invalid = (text: string) => new ApiError(400, text, undefined, "invalid");
const noKey = (name: string) => invalid(`Chưa nhập key ${name} nên chưa dùng được ${name}`);
const NO_PROVIDER = "Chưa bật dịch vụ gửi thư nào: hãy bật Resend hoặc Brevo trước";
const BAD_SENDER = "Địa chỉ gửi phải dạng no-reply@tên-miền hoặc Tên <no-reply@tên-miền>";

/** Như `game_server::email::save_settings`. */
function save(b: EmailSettingsRequest): EmailSettings {
  const sender = (b.sender ?? "").trim();
  if ((sender || b.enabled) && senderProblem(sender)) throw invalid(BAD_SENDER);
  const providers = settings.providers.map((old) => {
    const c = b.providers?.find((p) => p.provider === old.provider);
    if (!c) return old;
    let { hasKey, keyHint } = old;
    const k = c.apiKey == null ? null : c.apiKey.trim();
    if (k === "") {
      hasKey = false;
      keyHint = null;
    } else if (k != null) {
      const problem = keyProblem(k, settings.keyMin, settings.keyMax);
      if (problem) throw invalid(problem.replace(/ \(đang \d+\)$/, "").replace(/^Key/, "Key gửi thư"));
      hasKey = true;
      keyHint = k.slice(-4);
    }
    // Lưu lại công tắc hay key của một dịch vụ thì nó hết bị xếp sau.
    return { ...old, enabled: c.enabled, hasKey, keyHint, pausedSecs: 0, lastError: null };
  });
  const missing = providers.find((p) => p.enabled && !p.hasKey);
  if (missing) throw noKey(missing.name);
  if (b.enabled && !providers.some((p) => p.enabled)) throw invalid(NO_PROVIDER);
  settings = {
    ...settings,
    enabled: b.enabled,
    sender,
    providers,
    active: b.enabled && !senderProblem(sender) && usableProviders(providers).length > 0,
    updatedAt: Date.now(),
    updatedBy: "quantri",
  };
  return settings;
}

/** Như `game_server::email::send_test`; tên miền chưa xác minh thì trả lời dịch vụ ở `details.reply` và dịch vụ đó bị xếp sau. */
function test(body: { to?: string; provider?: MailProvider | null } | undefined) {
  const to = (body?.to ?? "").trim();
  if (!isAddress(to)) throw invalid("Địa chỉ nhận thư thử không hợp lệ");
  const chosen = body?.provider ? settings.providers.find((p) => p.provider === body.provider) : undefined;
  if (chosen && !chosen.hasKey) throw noKey(chosen.name);
  const via = chosen ?? usableProviders(settings.providers)[0];
  if (!via) throw invalid(NO_PROVIDER);
  if (senderProblem(settings.sender)) throw invalid(BAD_SENDER);
  const domain = settings.sender.replace(/>$/, "").split("@").pop() ?? "";
  if (domain !== VERIFIED) {
    const reply = `403 Forbidden The ${domain} domain is not verified.`;
    settings = {
      ...settings,
      providers: settings.providers.map((p) =>
        p.provider === via.provider ? { ...p, pausedSecs: settings.pauseMinutes * 60, lastError: reply } : p,
      ),
    };
    throw new ApiError(400, "Chưa gửi được thư, hãy thử lại sau", { reply: chosen ? reply : `${via.name}: ${reply}` }, "invalid");
  }
  return { to, provider: via.provider };
}

export function sampleEmailFetch(method: string, p: string, body: unknown): unknown {
  if (p === "/email-settings" && method === "GET") return settings;
  if (p === "/email-settings" && method === "PUT") return save(body as EmailSettingsRequest);
  if (p === "/email-settings/test" && method === "POST") return test(body as { to?: string; provider?: MailProvider | null } | undefined);
  return undefined;
}
