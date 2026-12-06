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

        // Chế độ Online: Sứ quân (game-server/docs/rules/clan.md). Bảng Sứ quân đọc thẳng service qua WorldHud.ClanService; màn này
        // nhận lời mời, thẻ trên đầu (ClanTags của người khác qua RemotePlayerFeed; thẻ của mình dựng từ Mine vì client không biết mã của
        // mình) và gửi chat kênh Sứ quân.
        void AttachClan(RemoteClan clan)
        {
            if (_clan == clan) return;
            if (_clan != null)
            {
                _clan.InviteReceived -= _hud.ClanInvited;
                _clan.TagsChanged -= OnClanTags;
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
            _clan.IsOtherPlayer = id => _players != null && _players.Players.ContainsKey(id);
            OnClanTags(null);
        }

        /// <summary>Thẻ đổi: thẻ của mình theo Mine gần nhất (chưa nhận Mine thì giữ thẻ cũ). Thẻ người khác RemotePlayerFeed tự vẽ lại theo
        /// <see cref="IClanService.TagsVersion"/>.</summary>
        void OnClanTags(IReadOnlyList<ClanTagEntry> _)
        {
            ClanMine mine = _clan?.Mine;
            if (mine == null || App == null || App.Character == null) return;
            ClanTag tag = mine.Tag;
            if (RemoteClan.SameTag(App.Character.clan, tag)) return;
            App.Character.clan = tag;
            _view?.ShowHeroClan(App.Character);
        }

        /// <summary>Ô chat kênh Sứ quân: chat c2s kênh 3; Mine đã nhận mà chưa vào sứ quân thì báo ngay, không gửi.</summary>
        string SendClanChat(RemotePlayers p, string text)
        {
            if (_clan?.Mine != null && !_clan.Mine.Joined) return L.T("clan.chat.not_joined");
            return p.SendChat(ChatMessage.Clan, text) ? "" : RemoteWorldSource.Lost;
        }
    }
}
