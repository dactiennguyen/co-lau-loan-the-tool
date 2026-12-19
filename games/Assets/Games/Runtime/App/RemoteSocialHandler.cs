using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Social;
using Games.Core.Text;
using Games.UI.Screens;
using PlayerInfo = Games.Core.Players.PlayerInfo;

namespace Games
{
    /// <summary>
    /// Xem thông tin, Chặn chat, Báo cáo của HUD ở chế độ Online: chuyển lời gọi của menu người chơi thành gói của
    /// <see cref="RemoteSocial"/> (PlayerInfo 230, ChatBlock 231, Report 232). Gửi được thì trả "", kết quả về bằng gói server.
    /// </summary>
    public sealed class RemoteSocialHandler : ISocialHandler
    {
        readonly RemoteSocial _social;

        public RemoteSocialHandler(RemoteSocial social) => _social = social ?? throw new ArgumentNullException(nameof(social));

        public string RequestInfo(long id, InfoFrom from) => id > 0 && _social.RequestInfo((ulong)id, from) ? "" : RemoteWorldSource.Lost;

        public string Block(long id, string name) => id > 0 && _social.Block((ulong)id, name) ? "" : RemoteWorldSource.Lost;

        public string Unblock(long id) => id > 0 && _social.Unblock((ulong)id) ? "" : RemoteWorldSource.Lost;

        // sqh.a(stage, id, tên, mã): mất kết nối thì "Chưa kết nối được tới máy chủ. Vui lòng thử lại!".
        public string Report(long id, string name, ReportReason reason) =>
            id > 0 && _social.Report((ulong)id, name, reason) ? "" : WorldHud.NotConnectedToServer;

        public void ReportTimedOut() => _social.ReportTimedOut();

        /// <summary>Danh sách chặn của <see cref="RemoteSocial"/> cho HUD.</summary>
        public static List<SocialState.BlockedPlayer> Blocked(IReadOnlyList<BlockedPlayer> list)
        {
            var rows = new List<SocialState.BlockedPlayer>(list.Count);
            foreach (BlockedPlayer p in list) rows.Add(new SocialState.BlockedPlayer { Id = (long)p.Id, Name = p.Name });
            return rows;
        }

        /// <summary>Thứ tự server của tiềm năng (Cường Lực, Thân Pháp, Nội Lực, Thể Lực) theo ô của HUD (Cường Lực, Nội Lực, Thân Pháp, Thể Lực).</summary>
        static readonly int[] ServerAttribute = { 0, 2, 1, 3 };

        /// <summary>Gói PlayerInfo thành bảng của HUD (null khi không có người đó): hình như gói Players, dòng chỉ số như Bản thân.</summary>
        public static SocialState.PlayerSheet Sheet(PlayerSheet s)
        {
            if (s == null || !s.Found) return null;
            var player = new PlayerInfo
            {
                Id = s.Id, Name = s.Character.Name, Level = s.Character.Level, Element = s.Character.Element, Appearance = s.Character.Appearance, Look = s.Look,
            };
            var v = new SocialState.PlayerSheet
            {
                Id = (long)s.Id, Look = RemotePlayerFeed.Look(player), Hp = Math.Min(s.Hp, s.MaxHp), MaxHp = s.MaxHp,
                ExpPercent = s.ExpNext > 0 ? (float)(s.Exp * 100.0 / s.ExpNext) : 0, StatsHidden = s.StatsHidden,
            };
            for (int i = 0; i < 4; i++)
            {
                v.Base[i] = (int)s.Base[ServerAttribute[i]];
                v.Total[i] = (int)s.Total(ServerAttribute[i]);
            }
            string N(uint n) => n.ToString(CultureInfo.InvariantCulture);
            void Stat(string name, string value) => v.Stats.Add(new KeyValuePair<string, string>(name, value));
            Stat(L.T("self.stat.strength"), N(s.Total(0)));
            Stat(L.T("self.stat.agility"), N(s.Total(1)));
            Stat(L.T("self.stat.attack"), N(s.Attack));
            Stat(L.T("self.stat.accuracy"), N(s.Accuracy));
            Stat(L.T("self.stat.hp"), N(s.MaxHp));
            // Danh vọng là dòng 6 cột trái (bảng chia đôi, nửa đầu bên trái): cột phải giữ đúng 5 dòng như game gốc [project đặt].
            Stat(L.T("self.stat.fame"), N(s.Fame));
            Stat(L.T("self.stat.inner"), N(s.Total(2)));
            Stat(L.T("self.stat.vitality"), N(s.Total(3)));
            Stat(L.T("self.stat.defense"), N(s.Defense));
            Stat(L.T("self.stat.dodge"), N(s.Evasion));
            Stat(L.T("self.stat.crit"), N(s.Crit) + "%");
            foreach (ItemRow row in s.Equipment)
            {
                ItemStack it = RemoteWorldSource.Stack(row, WornDurability(s, row.Slot));
                int kind = RemoteWorldSource.WornKind(row, it);
                if (kind < 0 || kind >= v.Equipped.Length) continue;
                v.Equipped[kind] = it;
                foreach (GearBonusRow b in s.Bonus)
                    if (b.Slot == row.Slot) v.Bonus[kind] = b;
            }
            return v;
        }

        static DurabilityRow? WornDurability(PlayerSheet s, int slot)
        {
            foreach (DurabilityRow d in s.Durability)
                if (d.Slot == slot) return d;
            return null;
        }
    }
}
