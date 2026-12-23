using System;
using System.Collections.Generic;
using Games.Core.Social;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>
    /// Xem thông tin, Chặn chat, Báo cáo qua server (chế độ Online, game-server/docs/rules/social.md). Mỗi hàm gửi trả câu lỗi
    /// để báo người chơi, "" khi đã gửi; trả lời về bằng <see cref="WorldHud.ShowPlayerSheet"/>, <see cref="WorldHud.SetBlocked"/>,
    /// <see cref="WorldHud.BlockRefused"/>, <see cref="WorldHud.ReportAnswered"/>.
    /// </summary>
    public interface ISocialHandler
    {
        string RequestInfo(long id, InfoFrom from);
        string Block(long id, string name);
        string Unblock(long id);
        string Report(long id, string name, ReportReason reason);
        /// <summary>Hộp chờ báo cáo hết 10 giây: quên người đang chờ.</summary>
        void ReportTimedOut();
    }

    /// <summary>Người chơi của menu: mã, tên, cấp (người kia) và chỗ đứng, cấp của mình (luật tắt nút Khiêu chiến).</summary>
    public sealed class PlayerMenuTarget
    {
        public long Id;
        public string Name = "";
        public int Level;
        public int MapId;
        public int MyLevel;
        /// <summary>Người kia cùng sứ quân với mình (luật Khiêu chiến ở chiến trường Tranh Bá).</summary>
        public bool SameClan;
    }

    /// <summary>Chữ của menu người chơi (docs/app/player-menu-ui.md#danh-sách-nút).</summary>
    public static class PlayerMenuText
    {
        public static string Label(PlayerAction a) => a switch
        {
            PlayerAction.Challenge => L.T("social.menu.challenge"),
            PlayerAction.AddFriend => L.T("social.menu.add_friend"),
            PlayerAction.ViewInfo => L.T("social.menu.view_info"),
            PlayerAction.Report => L.T("social.menu.report"),
            PlayerAction.BlockChat => L.T("social.menu.block"),
            _ => L.T("social.menu.unblock"),
        };

        public static string Reason(PlayerMenuBlock b) => b switch
        {
            PlayerMenuBlock.ArenaOnly => L.T("social.reason.arena_only"),
            PlayerMenuBlock.SelfLevel => L.F("social.reason.self_level", ("level", PlayerMenu.ChallengeLevel)),
            PlayerMenuBlock.TargetLevel => L.F("social.reason.target_level", ("level", PlayerMenu.ChallengeLevel)),
            PlayerMenuBlock.NotSlaughter => L.T("clan_war.reason.not_slaughter"),
            PlayerMenuBlock.SameClan => L.T("clan_war.reason.same_clan"),
            PlayerMenuBlock.WarOver => L.T("clan_war.reason.over"),
            _ => "",
        };

        /// <summary>Biểu tượng 28 × 28 của nút (<c>sqbe.a(Batch,III)</c> 0x327ec6c): Báo cáo dùng chung kính lúp với Xem thông tin.</summary>
        public static string Icon(PlayerAction a) => a switch
        {
            PlayerAction.Challenge => HudPlayerMenuSpec.Menu.IconChallenge,
            PlayerAction.AddFriend => HudPlayerMenuSpec.Menu.IconFriend,
            PlayerAction.ViewInfo or PlayerAction.Report => HudPlayerMenuSpec.Menu.IconInfo,
            _ => HudPlayerMenuSpec.Menu.IconChat,
        };

        public static string ReportReasonLabel(ReportReason r) => r switch
        {
            ReportReason.Spam => L.T("social.report.spam"),
            ReportReason.Insult => L.T("social.report.insult"),
            ReportReason.Scam => L.T("social.report.scam"),
            _ => L.T("social.report.other"),
        };
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: xem thông tin, chặn chat, báo cáo qua server. null: Offline (chặn chat trên máy, hai việc kia báo
        /// chưa kết nối).</summary>
        public ISocialHandler SocialHandler;

        /// <summary>Chạm khung mục tiêu (chân dung thứ hai): màn bản đồ mở menu người chơi đang chọn.</summary>
        public event Action SelectedTapped;

        /// <summary>Người chơi vừa bị chặn chat (mã): màn bản đồ bỏ bóng chat trên đầu người đó.</summary>
        public event Action<long> ChatPurged;

        PlayerMenuPopup _playerMenu;

        internal PlayerMenuPopup PlayerMenu => _playerMenu;

        /// <summary>Cửa sổ của HUD (test xem hộp Thông tin, Báo cáo).</summary>
        internal HudWindows Windows => _windows;

        void TapSelected() => SelectedTapped?.Invoke();

        internal static string NotConnectedToServer => L.T("social.error.not_connected");

        /// <summary>
        /// Mở menu người chơi dưới khung mục tiêu (<c>sql.c()</c> 0x1d4b6d0). <paramref name="stillThere"/> sai thì menu tự đóng
        /// (<c>sqbe.act</c>: mục tiêu không còn).
        /// </summary>
        public void OpenPlayerMenu(PlayerMenuTarget t, Func<bool> stillThere)
        {
            if (t == null) return;
            ClosePlayerMenu();
            PlayerMenuContext context = MenuContext(t);
            _playerMenu = new PlayerMenuPopup(_root, Games.Core.Social.PlayerMenu.Items(context.Blocked), a => Games.Core.Social.PlayerMenu.Disabled(a, context),
                a => RunPlayerAction(a, t), stillThere);
            _playerMenuTarget = t;
            _playerMenuStill = stillThere;
            _playerMenuPhase = context.WarPhase;
        }

        PlayerMenuContext MenuContext(PlayerMenuTarget t) =>
            new PlayerMenuContext(t.MapId, t.MyLevel, t.Level, State.Social.IsBlocked(t.Id), State.ClanWar.ActionPhase, t.SameClan);

        internal void ClosePlayerMenu()
        {
            _playerMenu?.Close();
            _playerMenu = null;
            _playerMenuTarget = null;
            _playerMenuStill = null;
        }

        /// <summary>Chạy một nút đang bật (<c>sql.b(int, sqlr)</c> 0x1d4f10c); menu đã đóng trước đó.</summary>
        internal void RunPlayerAction(PlayerAction a, PlayerMenuTarget t)
        {
            switch (a)
            {
                case PlayerAction.Challenge:
                    // Chiến trường Tranh Bá: xét lại luật theo giờ lúc bấm (menu dựng trước có thể đã cũ); Tàn Sát thì vào trận ngay, không hộp
                    // gửi (docs/remake/clan-war-plan.md mục 5).
                    if (Games.Core.ClanWar.ClanWarRules.OnField(t.MapId))
                    {
                        PlayerMenuBlock why = Games.Core.Social.PlayerMenu.Disabled(a, MenuContext(t));
                        if (why != PlayerMenuBlock.None) UiKit.Toast(_root, PlayerMenuText.Reason(why));
                        else ChallengeNow(t);
                        return;
                    }
                    DuelInvite(t.Name, t.Level); // hộp gửi khiêu chiến (sqr.a(tên, cấp))
                    return;
                case PlayerAction.AddFriend:
                {
                    string error = AddFriend(t.Id, t.Name, t.Level, true);
                    if (error.Length > 0) UiKit.Toast(_root, error);
                    return;
                }
                case PlayerAction.ViewInfo:
                    _windows.PlayerInfo(t.Id, t.Name);
                    return;
                case PlayerAction.Report:
                    _windows.Report(t.Id, t.Name);
                    return;
                case PlayerAction.BlockChat:
                    UiKit.Ask(_root, L.F("social.block.ask", ("name", t.Name)), () => BlockChat(t.Id, t.Name), null, L.T("social.block.yes"),
                        L.T("common.button.cancel"));
                    return;
                case PlayerAction.UnblockChat:
                    UnblockChat(t.Id, t.Name);
                    return;
            }
        }

        /// <summary>Hộp Thông tin vừa mở: xin bảng (Online). Trả câu lỗi khi không gửi được.</summary>
        internal string RequestPlayerSheet(long id, InfoFrom from) => SocialHandler != null ? SocialHandler.RequestInfo(id, from) : NotConnected;

        /// <summary>Gói PlayerInfo: vẽ bảng Thông tin đang chờ người <paramref name="id"/>; <paramref name="sheet"/> null là không có người đó.</summary>
        public void ShowPlayerSheet(long id, SocialState.PlayerSheet sheet) => _windows.PlayerInfoArrived(id, sheet);

        /// <summary>
        /// Chặn chat (<c>sqh.a(I,String)</c>): danh sách đổi và tin của người đó biến mất ngay, toast "Đã chặn chat …" không chờ server.
        /// </summary>
        internal void BlockChat(long id, string name)
        {
            if (SocialHandler != null)
            {
                string error = SocialHandler.Block(id, name);
                if (error.Length > 0)
                {
                    UiKit.Toast(_root, error);
                    return;
                }
            }
            else if (!State.Social.IsBlocked(id))
            {
                State.Social.BlockedChat.Add(new SocialState.BlockedPlayer { Id = id, Name = name ?? "" });
                PurgeChat(id);
            }
            UiKit.Toast(_root, L.F("social.block.done", ("name", name)));
        }

        /// <summary>Bỏ chặn chat (<c>sqh.b(I,String)</c>), không hỏi lại.</summary>
        internal void UnblockChat(long id, string name)
        {
            if (SocialHandler != null)
            {
                string error = SocialHandler.Unblock(id);
                if (error.Length > 0)
                {
                    UiKit.Toast(_root, error);
                    return;
                }
            }
            else State.Social.BlockedChat.RemoveAll(b => b.Id == id);
            UiKit.Toast(_root, L.F("social.block.undone", ("name", name)));
        }

        /// <summary>Danh sách chặn của server (Online): thay danh sách, xoá tin của những người vừa vào.</summary>
        public void SetBlocked(IEnumerable<SocialState.BlockedPlayer> list, IEnumerable<long> fresh)
        {
            State.Social.BlockedChat = new List<SocialState.BlockedPlayer>(list);
            foreach (long id in fresh) PurgeChat(id);
        }

        /// <summary>Server từ chối chặn, bỏ chặn: lời của server (rỗng thì thôi).</summary>
        public void BlockRefused(string text)
        {
            if (!string.IsNullOrEmpty(text)) UiKit.Toast(_root, text);
        }

        /// <summary>Gửi báo cáo; trả câu lỗi, "" khi đã gửi.</summary>
        internal string Report(long id, string name, ReportReason reason) =>
            SocialHandler != null ? SocialHandler.Report(id, name, reason) : NotConnectedToServer;

        internal void ReportTimedOut() => SocialHandler?.ReportTimedOut();

        /// <summary>Gói ReportResult (<c>sqh.a(sqe)</c> 0x292a1e0): tắt hộp chờ; được thì đóng hộp Báo cáo và báo đã gửi.</summary>
        public void ReportAnswered(bool ok, string text) => _windows.ReportAnswered(ok, text);

        /// <summary>Bỏ mọi tin của <paramref name="id"/> khỏi lịch sử, dòng chat trên màn chơi, cửa sổ Trò chuyện và bóng trên đầu.</summary>
        internal void PurgeChat(long id)
        {
            if (id == 0) return;
            int removed = State.Chat.Lines.RemoveAll(l => l.SenderId == id);
            if (removed > 0)
            {
                _chat.Clear();
                int from = Math.Max(0, State.Chat.Lines.Count - HudChatSpec.MaxLines);
                for (int i = from; i < State.Chat.Lines.Count; i++) ShowLine(State.Chat.Lines[i]);
                _windows.ChatChanged();
            }
            ChatPurged?.Invoke(id);
        }
    }
}
