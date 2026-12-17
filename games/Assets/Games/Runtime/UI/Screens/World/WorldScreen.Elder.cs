using System;
using Games.Core.Daily;
using Games.Core.Map;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hương Lão Trần Bá (NPC 102), như game gốc (docs/app/events/14-npc.md#hương-lão): Đổi Ken, Nhiệm vụ hàng ngày và Điểm năng
    /// động là menu con trong hộp thoại NPC (<c>s2c/57</c>); Mã quà tặng mở cửa sổ Phúc lợi ở tab Giftcode (<c>s2c/1224</c>).
    /// Online: server dựng menu con và làm việc khi chọn (NpcSay, Notice, NpcClose; game-server/docs/rules/npc-menu.md), gửi
    /// GiftCodeOpen cho Mã quà tặng và DailyQuest cho nhiệm vụ ngày (tab Phụ của khung nhiệm vụ). Offline: <see cref="OfflineMocks.Elder"/>
    /// (Games.Dev.MockElder) trả menu con, lời báo hay cửa sổ cần mở theo chữ của nút.
    /// </summary>
    sealed class WorldElder
    {
        public const uint ElderNpc = 102;

        /// <summary>Tên cửa sổ (<see cref="WorldHud.Open"/>) của Mã quà tặng: Phúc lợi, tab Giftcode.</summary>
        public const string GiftTab = "welfare-giftcode";

        /// <summary>Nhiệm vụ ngày của server (chế độ Online); null ở Offline.</summary>
        RemoteDaily _daily;

        public WorldElder(WorldScreen host) => Host = host;

        WorldScreen Host { get; }

        GameApp App => Host.Game;

        /// <summary>Nhiệm vụ ngày đang nghe (<see cref="AttachDaily"/>); null ở Offline hay khi màn ẩn.</summary>
        internal RemoteDaily Daily => _daily;

        /// <summary>Offline: bắt nút của Hương Lão trước cửa hàng (<see cref="WorldShop.Hook"/>); Online không gắn gì.</summary>
        internal void Hook()
        {
            MapEntityLayer e = Host._view?.Entities;
            Func<HudState, int, string, ElderReply> mock = Host.Mocks?.Elder;
            if (e == null || Host._remote != null || mock == null) return;
            AttachElder(e, label => mock(Host._hud.State, App?.Character?.level ?? 1, label), text =>
            {
                Host.ToastText(text);
                Host._hud.ServerUpdated();
            }, name => Host._hud.Open(name));
        }

        /// <summary>
        /// Gắn <paramref name="pick"/> (chữ của nút → việc, null là không phải nút của Hương Lão) vào trước
        /// <see cref="MapEntityLayer.PickOverride"/> đang có: menu con vẽ lại trong cùng hộp thoại, lời báo qua
        /// <paramref name="toast"/> rồi đóng, cửa sổ qua <paramref name="open"/> (hộp thoại đã đóng).
        /// </summary>
        internal static void AttachElder(MapEntityLayer e, Func<string, ElderReply> pick, Action<string> toast, Action<string> open = null)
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
                else
                {
                    if (!string.IsNullOrEmpty(r.Toast)) toast?.Invoke(r.Toast);
                    if (!string.IsNullOrEmpty(r.Open)) open?.Invoke(r.Open);
                }
                return false;
            };
        }

        /// <summary>Online: GiftCodeOpen (như <c>s2c/1224</c>) sau dòng Mã quà tặng.</summary>
        internal void OnGiftCodeOpen() => OpenGiftTab(Host._view?.Entities, Host._hud.Open);

        /// <summary>Đóng hộp thoại NPC và hộp chờ, rồi mở cửa sổ Phúc lợi ở tab Giftcode qua <paramref name="open"/>.</summary>
        internal static void OpenGiftTab(MapEntityLayer e, Func<string, bool> open) => OpenFromNpc(e, open, GiftTab);

        /// <summary>Server bảo mở cửa sổ <paramref name="window"/> sau một dòng của hộp thoại NPC: đóng hộp thoại, hộp chờ rồi mở.</summary>
        internal static void OpenFromNpc(MapEntityLayer e, Func<string, bool> open, string window)
        {
            NpcDialog.Replied();
            if (e?.Dialog != null && e.Dialog.Open) e.Dialog.Close();
            open?.Invoke(window);
        }

        /// <summary>Online: nghe DailyQuest khi màn đang hiện.</summary>
        internal void AttachDaily(RemoteDaily daily)
        {
            if (_daily == daily) return;
            if (_daily != null) _daily.Changed -= OnDaily;
            _daily = daily;
            if (_daily != null) _daily.Changed += OnDaily;
        }

        /// <summary>Online: DailyQuest vừa tới, vẽ lại tab Phụ của khung nhiệm vụ.</summary>
        void OnDaily(DailyNews news)
        {
            if (_daily == null) return;
            ApplyDaily(Host._hud.State, _daily.Quest);
            Host._hud.Refresh();
        }

        /// <summary>
        /// Nhiệm vụ ngày đang giữ vào tab Phụ của khung nhiệm vụ (game gốc: "Sử dụng 0/3 vật phẩm trong trận đấu",
        /// docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày): tên nhiệm vụ, dòng mục tiêu điền tiến độ/mục tiêu; null là không giữ.
        /// </summary>
        internal static void ApplyDaily(HudState s, DailyNews daily)
        {
            if (daily == null)
            {
                s.Quest.SideTitle = s.Quest.SideGoal = "";
                return;
            }
            s.Quest.SideTitle = daily.Name ?? "";
            s.Quest.SideGoal = DailyNews.Goal(daily.Text, daily.Progress, daily.Target);
        }
    }

    /// <summary>
    /// Việc của một nút Hương Lão ở chế độ Offline: <see cref="Rows"/> có thì hiện menu con (<see cref="Text"/> và các nút);
    /// không thì <see cref="Toast"/> (nếu có), <see cref="Open"/> (tên cửa sổ, nếu có) và đóng hộp thoại.
    /// </summary>
    public sealed class ElderReply
    {
        public string Text;
        public string[] Rows;
        public string Toast;
        public string Open;
    }
}
