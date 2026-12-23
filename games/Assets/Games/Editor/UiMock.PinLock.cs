using Games.Core.PinLock;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Khoá đồ (docs/app/hud-windows.md#khoá-đồ). Nút trong cửa sổ: pinlock-bag (đang khoá), -bag-open, -bag-kept (tắt tự khoá), -bag-unset, -stash (cửa sổ Kho
        /// đồ); hộp trên Hành trang: pinlock (gõ dở), -wrong, -blocked, -set, -open, -auto, -auto-off, -mail; -market: server vừa chặn một việc ở Chợ trời.
        /// Trả null: cửa sổ đã mở ở đây.
        /// </summary>
        static string MockPinLock(WorldHud hud, string part)
        {
            HudState s = hud.State;
            bool kept = part == "pinlock-bag-kept", auto = part.StartsWith("pinlock-auto");
            bool open = kept || auto || part == "pinlock-open" || part == "pinlock-bag-open", unset = part == "pinlock-set" || part == "pinlock-bag-unset";
            s.PinLock = new PinLockState
            {
                Kind = unset ? PinLockKind.Unset : open ? PinLockKind.Open : PinLockKind.Locked, Email = "te•••@gmail.com", Tries = part == "pinlock-wrong" ? 3 : 5,
                AutoMinutes = kept ? 0 : 480, OpenUntil = kept ? long.MaxValue : GameClock.UtcNowMs + (7 * 60 + 42) * 60_000L,
                BlockedUntil = part == "pinlock-blocked" ? GameClock.UtcNowMs + 14 * 60_000L + 37_000 : 0,
            };
            AfterShot.Add(() =>
            {
                hud.ClosePinLock();
                s.PinLock = null;
            });
            switch (part)
            {
                case "pinlock-stash":
                    return MockStash(hud, "stash");
                case "pinlock-market":
                    hud.Open("market");
                    hud.PinLockRefused();
                    return null;
            }
            MockStash(hud, "stash"); // túi mẫu
            hud.Open("self");
            Transform window = hud.Windows.CurrentRoot;
            if (part.StartsWith("pinlock-bag")) return null;
            ClickDeep(window, "PinLockButton");
            Transform box = hud._pinLock.transform; // hộp của cảnh trước có thể chưa huỷ xong (Destroy cuối khung)
            if (auto) ClickDeep(box, L.T("pinlock.button.auto"));
            if (part == "pinlock-auto-off") ClickDeep(box, L.T("pinlock.auto.off"));
            if (part == "pinlock" || part == "pinlock-set") hud._pinLock.Typed("25");
            if (part == "pinlock-wrong") hud.PinLockAnswered(PinLockOp.Unlock, false, "Mã không đúng, còn 3 lần thử");
            if (part != "pinlock-mail") return null;
            ClickDeep(box, "PinLockBottom");
            hud._pinLock.Typed("7391");
            hud._pinLock.Typed("7391");
            s.PinLock.ResendAt = GameClock.UtcNowMs + 52_000;
            hud.PinLockAnswered(PinLockOp.SendCode, true, "Đã gửi mã tới te•••@gmail.com.\nKhông thấy thư thì xem mục Thư rác.");
            return null;
        }
    }
}
