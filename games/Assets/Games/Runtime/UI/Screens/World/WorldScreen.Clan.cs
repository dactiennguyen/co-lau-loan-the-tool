using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Common;
using Games.Core.Players;
using Games.Core.Text;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        RemoteClan _clan;
        /// <summary>Gói ClanChat (lịch sử kênh Sứ quân) đã áp vào HUD đang có. Mỗi gói áp một lần: màn hiện lại sau trận gắn lại
        /// <see cref="RemoteClan"/> nhưng không thay chat kênh Sứ quân mới nhận bằng lịch sử cũ; HUD mới (<see cref="WorldHud.NewState"/>)
        /// thì áp lại.</summary>
        ClanChatHistory _historyShown;

        // Chế độ Online: Sứ quân (game-server/docs/rules/clan.md). Bảng Sứ quân đọc thẳng service qua WorldHud.ClanService; màn này
        // nhận lời mời, thẻ trên đầu (ClanTags của người khác qua RemotePlayerFeed; thẻ của mình dựng từ Mine vì client không biết mã của
        // mình) và gửi chat kênh Sứ quân.
        internal void AttachClan(RemoteClan clan)
        {
            if (_clan == clan) return;
            if (_clan != null)
            {
                _clan.InviteReceived -= _hud.ClanInvited;
                _clan.TagsChanged -= OnClanTags;
                _clan.ChatHistory -= OnClanHistory;
                _clan.LogisticsOpened -= _hud.OpenLogistics;
                _clan.Changed -= OnClanChanged;
                _clan.IsOtherPlayer = null;
            }
            _clan = clan;
            _hud.ClanService = clan;
            if (_clan == null)
            {
                _hud.CloseClanInvite();
                return;
            }
            _clan.InviteReceived += _hud.ClanInvited;
            _clan.TagsChanged += OnClanTags;
            _clan.ChatHistory += OnClanHistory;
            ApplyClanHistory();
            _clan.LogisticsOpened += _hud.OpenLogistics;
            _clan.Changed += OnClanChanged;
            _clan.IsOtherPlayer = id => _players != null && _players.Players.ContainsKey(id);
            OnClanTags(null);
        }

        void OnClanHistory(ClanChatHistory _) => ApplyClanHistory();

        /// <summary>Áp lịch sử kênh Sứ quân mới nhất nếu HUD đang có chưa nhận gói này (gắn lại sau trận không xoá chat mới).
        /// <see cref="Open"/> gọi sau khi dựng bản đồ, cạnh <c>ApplyZone</c>, để <see cref="WorldHud.NewState"/> không xoá mất.</summary>
        internal void ApplyClanHistory()
        {
            ClanChatHistory h = _clan?.History;
            if (h == null || ReferenceEquals(h, _historyShown)) return;
            _historyShown = h;
            _hud.HearClanHistory(h);
        }

        /// <summary>HUD mới (đổi nguồn, đổi nhân vật): lịch sử chưa áp vào HUD này.</summary>
        internal void ForgetClanHistory() => _historyShown = null;

        /// <summary>Thẻ đổi: thẻ của mình theo Mine gần nhất (chưa nhận Mine thì giữ thẻ cũ). Thẻ người khác RemotePlayerFeed tự vẽ lại theo
        /// <see cref="IClanService.TagsVersion"/>.</summary>
        void OnClanTags(IReadOnlyList<ClanTagEntry> _)
        {
            ClanMine mine = _clan?.Mine;
            if (mine == null || App == null || App.Character == null) return;
            ClanTag tag = _clan.MyTag;
            if (RemoteClan.SameTag(App.Character.clan, tag)) return;
            App.Character.clan = tag;
            _view?.ShowHeroClan(App.Character);
        }

        /// <summary>Config (bản đồ doanh trại, bản đồ không đổi khu) hay Mine (tên sứ quân) đổi: viết lại hộp khu.</summary>
        void OnClanChanged(ClanKind kind)
        {
            if (kind != ClanKind.Config && kind != ClanKind.Mine) return;
            ApplyZoneLabel();
            _hud.Refresh();
        }

        /// <summary>Chữ và luật chạm của hộp khu theo bản đồ đang đứng (<c>sqai.a(sqm, map, zone, name)</c>,
        /// docs/app/events/21-doanh-trai.md#hộp-khu).</summary>
        void ApplyZoneLabel()
        {
            HudState s = _hud.State;
            int map = _players?.Map ?? _view?.Map?.id ?? -1;
            ClanConfig config = _clan?.Config;
            // Chiến Trường Tranh Bá: server xếp khu, người chơi không tự đổi khu.
            s.Zone.Fixed = Games.Core.ClanWar.ClanWarRules.OnField(map) || (config != null && ClanCamp.ZoneFixed(config, map));
            s.Zone.Label = config == null || ClanCamp.Label(config, map) == ZoneLabel.Zone ? null : ClanText.ZoneBox(config, map, "", _clan.Mine?.Name);
            // Khu Công thành (số khu ≥ 100) ở bản đồ châu: đổi khu thì server từ chối bằng câu của game gốc.
            s.Zone.Label = ClanSiege.ZoneLabel(s.Zone.Current) ?? s.Zone.Label;
            // Chiến trường Tranh Bá: hộp khu ghi "Tranh Bá · Khu N" theo khu của ClanWarState (chưa có gói: "Tranh Bá").
            if (Games.Core.ClanWar.ClanWarRules.OnField(map)) s.Zone.Label = Games.Core.ClanWar.ClanWarText.ZoneBox(s.ClanWar.Status);
            // Mũi tên hộp khu tắt ở bản đồ trong sqm.p (docs/app/hud-windows.md#mũi-tên-ô-khu): mảng lấy từ gói Config của sứ quân.
            if (config != null)
            {
                var noZone = new List<int>(config.FixedMaps);
                if (config.CampMap != 0 && !noZone.Contains(config.CampMap)) noZone.Add(config.CampMap);
                s.Zone.NoZoneMaps = noZone.ToArray();
            }
            s.Zone.Arrow = HudLogic.ZoneArrow(s.Frame.SpecialScene, s.Zone.NoZoneMaps, map) && !Games.Core.ClanWar.ClanWarRules.OnField(map);
        }

        /// <summary>Ô chat kênh Sứ quân: chat c2s kênh 3; Mine đã nhận mà chưa vào sứ quân thì báo ngay, không gửi.</summary>
        string SendClanChat(RemotePlayers p, string text)
        {
            if (_clan?.Mine != null && !_clan.Mine.Joined) return L.T("clan.chat.not_joined");
            return p.SendChat(ChatMessage.Clan, text) ? "" : RemoteWorldSource.Lost;
        }
    }
}
