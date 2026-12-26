// Dữ liệu mẫu cho Hệ thống › Bảo vệ tài khoản › Gửi email (chế độ xem mẫu, không gọi server, không gửi thư thật). Key mẫu là giả.
import { ApiError } from "@/lib/apiError";
import { isAddress, keyProblem, limitProblem, priorityProblem, senderProblem, usableProviders } from "@/lib/email";
import type { EmailProvider, EmailSettings, EmailSettingsRequest, MailProvider, ProviderStateCode } from "@/types/email";

/** Tên miền coi như đã xác minh trên các dịch vụ; địa chỉ gửi tên miền khác thì thư thử bị từ chối (như thật). */
const VERIFIED = "thapnhisuquan.com";

/** Như `game_server::email::Email::status`: trạng thái theo công tắc, key, giới hạn, lần lỗi. */
function stateOf(p: Omit<EmailProvider, "state">): ProviderStateCode {
  if (!p.enabled) return "off";
  if (!p.hasKey) return "noKey";
  if (p.dayLimit > 0 && p.sentToday >= p.dayLimit) return "dayFull";
  if (p.monthLimit > 0 && p.sentMonth >= p.monthLimit) return "monthFull";
  if (p.pausedSecs > 0) return "paused";
  return "ready";
}

const withState = (p: Omit<EmailProvider, "state">): EmailProvider => ({ ...p, state: stateOf(p) });

/** Resend có key, đang bật, ưu tiên 2 và đã gửi gần đủ ngày; Mailtrap ưu tiên 1; Brevo chưa cấu hình; công tắc chung chưa bật. */
let settings: EmailSettings = {
  enabled: false,
  active: false,
  sender: `Thập Nhị Sứ Quân <no-reply@${VERIFIED}>`,
  providers: [
    withState({ provider: "resend", name: "Resend", enabled: true, hasKey: true, keyHint: "9fQx", pausedSecs: 0, lastError: null, lastOkAt: Date.now() - 40 * 60_000, priority: 2, dayLimit: 100, monthLimit: 3000, sentToday: 87, sentMonth: 1240 }),
    withState({ provider: "brevo", name: "Brevo", enabled: false, hasKey: false, keyHint: null, pausedSecs: 0, lastError: null, lastOkAt: null, priority: 3, dayLimit: 300, monthLimit: 0, sentToday: 0, sentMonth: 0 }),
    withState({ provider: "mailtrap", name: "Mailtrap", enabled: true, hasKey: true, keyHint: "a3Kp", pausedSecs: 0, lastError: null, lastOkAt: Date.now() - 5 * 60_000, priority: 1, dayLimit: 150, monthLimit: 4000, sentToday: 150, sentMonth: 902 }),
  ],
  priorityMax: 9,
  sendLimitMax: 1_000_000,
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
const NO_PROVIDER = "Chưa bật dịch vụ gửi thư nào: hãy bật Resend, Brevo hoặc Mailtrap trước";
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
    const priority = c.priority ?? old.priority;
    const dayLimit = c.dayLimit ?? old.dayLimit;
    const monthLimit = c.monthLimit ?? old.monthLimit;
    if (priorityProblem(priority, settings.priorityMax)) throw invalid(`Độ ưu tiên từ 1 đến ${settings.priorityMax} (1 gửi trước)`);
    if (limitProblem(dayLimit, settings.sendLimitMax) || limitProblem(monthLimit, settings.sendLimitMax))
      throw invalid(`Giới hạn thư tối đa ${settings.sendLimitMax} (0 là không giới hạn)`);
    // Lưu lại công tắc hay key của một dịch vụ thì nó hết bị xếp sau.
    const reset = c.enabled !== old.enabled || (k != null && k !== "");
    return withState({
      ...old,
      enabled: c.enabled,
      hasKey,
      keyHint,
      priority,
      dayLimit,
      monthLimit,
      ...(reset ? { pausedSecs: 0, lastError: null } : {}),
    });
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
  const ready = usableProviders(settings.providers)
    .filter((p) => p.state !== "dayFull" && p.state !== "monthFull")
    .sort((a, b) => a.priority - b.priority);
  const via = chosen ?? ready[0];
  if (!via) throw invalid(NO_PROVIDER);
  if (senderProblem(settings.sender)) throw invalid(BAD_SENDER);
  const domain = settings.sender.replace(/>$/, "").split("@").pop() ?? "";
  if (domain !== VERIFIED) {
    const reply = `403 Forbidden The ${domain} domain is not verified.`;
    settings = {
      ...settings,
      providers: settings.providers.map((p) =>
        p.provider === via.provider ? withState({ ...p, pausedSecs: settings.pauseMinutes * 60, lastError: reply }) : p,
      ),
    };
    throw new ApiError(400, "Chưa gửi được thư, hãy thử lại sau", { reply: chosen ? reply : `${via.name}: ${reply}` }, "invalid");
  }
  settings = {
    ...settings,
    providers: settings.providers.map((p) =>
      p.provider === via.provider ? withState({ ...p, sentToday: p.sentToday + 1, sentMonth: p.sentMonth + 1, lastOkAt: Date.now() }) : p,
    ),
  };
  return { to, provider: via.provider };
}

export function sampleEmailFetch(method: string, p: string, body: unknown): unknown {
  if (p === "/email-settings" && method === "GET") return settings;
  if (p === "/email-settings" && method === "PUT") return save(body as EmailSettingsRequest);
  if (p === "/email-settings/test" && method === "POST") return test(body as { to?: string; provider?: MailProvider | null } | undefined);
  return undefined;
}
