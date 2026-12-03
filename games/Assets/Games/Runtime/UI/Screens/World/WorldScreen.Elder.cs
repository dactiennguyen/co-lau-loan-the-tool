using System;
using Games.Core.Net;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hương Lão Trần Bá (NPC 102): Đổi lượng và Điểm năng động là menu con trong hộp thoại NPC, như <c>s2c/57</c> của game
    /// gốc (docs/app/events/14-npc.md#hương-lão). Online: server dựng menu con và làm việc khi chọn (NpcSay, Notice;
    /// game-server/docs/rules/activity.md), client không chặn gì. Offline: <see cref="OfflineElder"/> (Games.Dev.MockElder) trả
    /// menu con hay lời báo theo chữ của nút.
    /// </summary>
    public sealed partial class WorldScreen
    {
        public const uint ElderNpc = 102;

        /// <summary>Chế độ Offline: (HUD, cấp nhân vật, chữ của nút) → việc phải làm; null là nút không phải của mock (giữ như cũ).</summary>
        public static Func<HudState, int, string, ElderReply> OfflineElder;

        /// <summary>Offline: bắt nút của Hương Lão trước cửa hàng (<see cref="HookShop"/>); Online không gắn gì.</summary>
        void HookElder()
        {
            MapEntityLayer e = _view?.Entities;
            if (e == null || _remote != null || OfflineElder == null) return;
            Func<HudState, int, string, ElderReply> mock = OfflineElder;
            AttachElder(e, label => mock(_hud.State, App?.Character?.level ?? 1, label), text =>
            {
                Toast(text);
                _hud.ServerUpdated();
            });
        }

        /// <summary>
        /// Gắn <paramref name="pick"/> (chữ của nút → việc, null là không phải nút của Hương Lão) vào trước
        /// <see cref="MapEntityLayer.PickOverride"/> đang có: menu con vẽ lại trong cùng hộp thoại, lời báo qua
        /// <paramref name="toast"/> rồi đóng.
        /// </summary>
        internal static void AttachElder(MapEntityLayer e, Func<string, ElderReply> pick, Action<string> toast)
        {
            Func<uint, string, bool?> inner = e.PickOverride;
            e.PickOverride = (npc, label) =>
            {
                ElderReply r = npc == ElderNpc ? pick(label) : null;
                if (r == null) return inner?.Invoke(npc, label);
                if (r.Rows != null)
                {
                    var rows = new NpcRow[r.Rows.Length];
                    for (int i = 0; i < rows.Length; i++) rows[i] = new NpcRow((byte)i, r.Rows[i]);
                    e.ShowSay(npc, "", r.Text ?? "", rows);
                }
                else if (!string.IsNullOrEmpty(r.Toast)) toast?.Invoke(r.Toast);
                return false;
            };
        }
    }

    /// <summary>
    /// Việc của một nút Hương Lão ở chế độ Offline: <see cref="Rows"/> có thì hiện menu con (<see cref="Text"/> và các nút);
    /// không thì <see cref="Toast"/> (nếu có) và đóng hộp thoại.
    /// </summary>
    public sealed class ElderReply
    {
        public string Text;
        public string[] Rows;
        public string Toast;
    }
}
