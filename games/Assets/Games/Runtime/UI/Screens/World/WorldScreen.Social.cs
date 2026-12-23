using System.Collections.Generic;
using System.Linq;
using Games.Core.Players;
using Games.Core.Social;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        RemoteSocial _social;

        // Chế độ Online: Xem thông tin, Chặn chat, Báo cáo (game-server/docs/rules/social.md). Danh sách chặn xin một lần mỗi phiên.
        void AttachSocial(RemoteSocial social)
        {
            if (_social == social) return;
            if (_social != null)
            {
                _social.InfoReceived -= OnPlayerSheet;
                _social.BlocksChanged -= OnBlocks;
                _social.BlockRefused -= _hud.BlockRefused;
                _social.ReportAnswered -= OnReportAnswered;
            }
            _social = social;
            _hud.SocialHandler = null;
            if (_social == null) return;
            _social.InfoReceived += OnPlayerSheet;
            _social.BlocksChanged += OnBlocks;
            _social.BlockRefused += _hud.BlockRefused;
            _social.ReportAnswered += OnReportAnswered;
            _hud.SocialHandler = new RemoteSocialHandler(_social);
            _hud.SetBlocked(RemoteSocialHandler.Blocked(_social.Blocked), new long[0]);
            _social.EnsureBlocks();
        }

        void OnPlayerSheet(PlayerSheet s) => _hud.ShowPlayerSheet((long)s.Id, RemoteSocialHandler.Sheet(s));

        void OnBlocks(IReadOnlyList<BlockedPlayer> fresh) =>
            _hud.SetBlocked(RemoteSocialHandler.Blocked(_social.Blocked), fresh.Select(p => (long)p.Id).ToList());

        void OnReportAnswered(ReportReply r) => _hud.ReportAnswered(r.Ok, r.Text);

        /// <summary>Menu người chơi của HUD: chạm khung mục tiêu mở menu, chặn chat thì bỏ bóng trên đầu người đó.</summary>
        void HookPlayerMenu()
        {
            _hud.SelectedTapped += OnSelectedTapped;
            _hud.ChatPurged += id => _view?.Hush((int)id);
        }

        // docs/app/player-menu-ui.md#chạm-để-mở-menu: chạm khung mục tiêu mở menu của người đang chọn.
        void OnSelectedTapped()
        {
            MapPlayer p = _view != null && _view.TargetPlayer >= 0 ? _view.Roster?.Find(_view.TargetPlayer) : null;
            if (p == null || p.Look == null || _view == null) return;
            int id = p.Id;
            var target = new PlayerMenuTarget
            {
                Id = id, Name = p.Look.name, Level = p.Look.level, MapId = _view.Map != null ? _view.Map.id : -1,
                MyLevel = App != null && App.Character != null ? App.Character.level : 0,
                SameClan = Games.Core.ClanWar.ClanWarRules.Tint(_view.Map != null ? _view.Map.id : -1, App?.Character?.clan?.id ?? 0, p.Look.clan?.id ?? 0)
                    == Games.Core.ClanWar.ClanWarNameTint.Ally,
            };
            _hud.OpenPlayerMenu(target, () => _view != null && _view.TargetPlayer == id && _view.Roster?.Find(id) != null);
        }

        // docs/app/player-menu-ui.md#chạm-bản-đồ
        void OnMapTapped(Vector2 stage) => _view?.TapAt(stage);
    }
}
