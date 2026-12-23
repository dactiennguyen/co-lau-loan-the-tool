using Games.Core.ClanWar;

namespace Games.UI.Screens
{
    // Tranh Bá Sứ Quân (docs/remake/clan-war-plan.md mục 9, 14): khung trên bản đồ, cửa sổ xếp hạng nối RemoteClanWar.
    public sealed partial class WorldScreen
    {
        RemoteClanWar _clanWar;
        bool _clanWarDirty, _clanWarBoardDirty;
        ulong _clanWarOwnedId; // mã sứ quân đã đưa vào ClanWarRules.Own lần cuối

        void AttachClanWar(RemoteClanWar war)
        {
            if (_clanWar == war) return;
            if (_clanWar != null)
            {
                _clanWar.Changed -= MarkClanWar;
                _clanWar.BoardChanged -= MarkClanWarBoard;
                _hud.ClanWarBoardWanted -= AskClanWarBoard;
            }
            _clanWar = war;
            if (_clanWar == null) return;
            _clanWar.Changed += MarkClanWar;
            _clanWar.BoardChanged += MarkClanWarBoard;
            _hud.ClanWarBoardWanted += AskClanWarBoard;
            // Gói lúc vào game tới trước khi màn bản đồ nghe.
            _clanWarDirty = _clanWarBoardDirty = true;
        }

        void MarkClanWar() => _clanWarDirty = true;

        void MarkClanWarBoard() => _clanWarBoardDirty = true;

        /// <summary>Cảnh bản đồ mới: vào chiến trường thì hỏi trạng thái ngay (server cũng gửi, hỏi để khung không chờ nhịp 5 giây). Chỉ
        /// hỏi ở chiến trường: server 17 không đưa ai vào M32, và đóng kết nối khi gặp gói lạ.</summary>
        void ClanWarMapShown(int mapId)
        {
            if (_clanWar == null || !ClanWarRules.OnField(mapId)) return;
            _clanWar.AskState();
        }

        /// <summary>Cửa sổ xếp hạng vừa mở: bỏ bảng cũ (hiện "Đang tải..."), hỏi lại cả hai bảng.</summary>
        void AskClanWarBoard()
        {
            ClanWarPanelState war = _hud.State.ClanWar;
            if (_clanWar == null) return; // không có server (chơi thử): giữ bảng đang có
            if (!_clanWar.AskBoard())
            {
                Toast(WorldHud.NotConnected);
                return;
            }
            war.Boards[0] = war.Boards[1] = null;
            _hud.ClanWarBoardArrived();
        }

        void ApplyClanWar()
        {
            if (_clanWar == null) return;
            ClanWarPanelState war = _hud.State.ClanWar;
            if (_clanWarDirty)
            {
                _clanWarDirty = false;
                war.Status = _clanWar.Status;
                // Nhịp 5 giây không vẽ lại bảng; chỉ khi mã sứ quân của mình khác mã đã tô dòng "của mình".
                _clanWarBoardDirty |= war.Boards[0] != null && MyClanId(war) != _clanWarOwnedId;
                ShowClanWarZone();
                if (_view != null) _hud.ClanWarUpdated();
            }
            if (_clanWarBoardDirty)
            {
                _clanWarBoardDirty = false;
                if (_clanWar.BossBoard == null)
                {
                    // Đăng xuất, đổi tài khoản, nối lại: RemoteClanWar.Reset bỏ bảng, HUD bỏ theo (không hiện bảng của tài khoản trước).
                    if (war.Boards[0] == null && war.Boards[1] == null) return;
                    war.Boards[0] = war.Boards[1] = null;
                    _clanWarOwnedId = 0;
                    if (_view != null) _hud.ClanWarBoardArrived();
                    return;
                }
                ulong myClan = MyClanId(war);
                string myName = _clan?.Mine?.Name ?? App?.Character?.clan?.name;
                war.Boards[(int)ClanWarBoardKind.Boss] = ClanWarRules.Own(_clanWar.BossBoard, myClan, myName);
                war.Boards[(int)ClanWarBoardKind.Pk] = ClanWarRules.Own(_clanWar.PkBoard, myClan, myName);
                _clanWarOwnedId = myClan;
                if (_view != null) _hud.ClanWarBoardArrived();
            }
        }

        /// <summary>ClanWarState của HUD vừa đổi (mock gọi sau khi đặt trạng thái giả): khu của gói vào hộp khu ở chiến trường. Nhịp 5 giây
        /// không đổi chữ thì không vẽ lại HUD.</summary>
        internal void ShowClanWarZone()
        {
            string before = _hud.State.Zone.Label;
            ApplyZoneLabel();
            if (_view != null && _hud.State.Zone.Label != before) _hud.Refresh();
        }

        ulong MyClanId(ClanWarPanelState war) =>
            war.Status != null && war.Status.ClanId != 0 ? war.Status.ClanId : (ulong)System.Math.Max(0, App?.Character?.clan?.id ?? 0);
    }
}
