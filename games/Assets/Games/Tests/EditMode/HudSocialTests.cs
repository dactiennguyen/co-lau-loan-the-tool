using System.Collections.Generic;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Friends;
using Games.Core.Map;
using Games.Core.Social;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Menu người chơi (chạm khung mục tiêu) và ba việc của nó trên một HUD thật: luật xám, Kết bạn, Chặn chat (bỏ tin cũ, bỏ tin mới),
    /// hộp Báo cáo, bảng Thông tin (docs/app/player-menu-ui.md, game-server/docs/rules/social.md).
    /// </summary>
    public class HudSocialTests
    {
        sealed class FakeSocial : ISocialHandler
        {
            public readonly List<string> Calls = new List<string>();
            public string RequestInfo(long id) { Calls.Add("info " + id); return ""; }
            public string Block(long id, string name) { Calls.Add("block " + id); return ""; }
            public string Unblock(long id) { Calls.Add("unblock " + id); return ""; }
            public string Report(long id, string name, ReportReason reason) { Calls.Add($"report {id} {reason}"); return ""; }
            public void ReportTimedOut() => Calls.Add("timeout");
        }

        sealed class FakeFriends : IFriendHandler
        {
            public readonly List<string> Calls = new List<string>();
            public void Opened() => Calls.Add("list");
            public string Add(long id) { Calls.Add("add " + id); return ""; }
            public string Remove(long id) { Calls.Add("remove " + id); return ""; }
            public string Whisper(long id, string text) => "";
        }

        static PlayerMenuTarget Target(int mapId = 1, int myLevel = 50, int level = 30) =>
            new PlayerMenuTarget { Id = 1001, Name = "NguoiChoiA", Level = level, MapId = mapId, MyLevel = myLevel };

        [Test]
        public void Selected_frame_tap_area_skips_the_bottom_right_notch()
        {
            Rect a = HudInfoSpec.TapArea;
            Assert.IsTrue(HudLogic.SelectedTapHits(a.xMin, a.yMin));
            Assert.IsTrue(HudLogic.SelectedTapHits(a.xMax - 1, a.yMin + HudInfoSpec.Selected.TapNotchTop - 1), "trên góc khuyết");
            Assert.IsTrue(HudLogic.SelectedTapHits(a.xMin + HudInfoSpec.Selected.TapNotchLeft, a.yMax - 1), "trái góc khuyết");
            Assert.IsFalse(HudLogic.SelectedTapHits(a.xMin + HudInfoSpec.Selected.TapNotchLeft + 1, a.yMin + HudInfoSpec.Selected.TapNotchTop));
            Assert.IsFalse(HudLogic.SelectedTapHits(a.xMax, a.yMin));
            Assert.IsFalse(HudLogic.SelectedTapHits(a.xMin - 1, a.yMin));
        }

        [Test]
        public void Player_tap_box_pads_left_and_top_inclusive()
        {
            const float feetX = 500, feetY = 300;
            float left = feetX - PhysicsSpec.Width / 2, top = feetY - PhysicsSpec.Height;
            Assert.IsTrue(MapAttack.PlayerTapHits(left - AttackSpec.Player.TapPadLeft, top - AttackSpec.Player.TapPadTop, feetX, feetY));
            Assert.IsTrue(MapAttack.PlayerTapHits(left + PhysicsSpec.Width, top + PhysicsSpec.Height, feetX, feetY));
            Assert.IsFalse(MapAttack.PlayerTapHits(left - AttackSpec.Player.TapPadLeft - 1, top, feetX, feetY));
            Assert.IsFalse(MapAttack.PlayerTapHits(left, top - AttackSpec.Player.TapPadTop - 1, feetX, feetY));
            Assert.IsFalse(MapAttack.PlayerTapHits(left + PhysicsSpec.Width + 1, top, feetX, feetY));
            Assert.IsFalse(MapAttack.PlayerTapHits(left, top + PhysicsSpec.Height + 1, feetX, feetY));
        }

        [Test]
        public void Menu_items_and_challenge_rules()
        {
            CollectionAssert.AreEqual(new[] { PlayerAction.Challenge, PlayerAction.AddFriend, PlayerAction.ViewInfo, PlayerAction.Report, PlayerAction.BlockChat },
                PlayerMenu.Items(false));
            Assert.AreEqual(PlayerAction.UnblockChat, PlayerMenu.Items(true).Last());
            PlayerMenuBlock B(int map, int me, int them) => PlayerMenu.Disabled(PlayerAction.Challenge, new PlayerMenuContext(map, me, them, false));
            Assert.AreEqual(PlayerMenuBlock.ArenaOnly, B(1, 5, 5), "bản đồ kiểm trước");
            Assert.AreEqual(PlayerMenuBlock.SelfLevel, B(PlayerMenu.ArenaMapId, 9, 5));
            Assert.AreEqual(PlayerMenuBlock.TargetLevel, B(PlayerMenu.ArenaMapId, 10, 9));
            Assert.AreEqual(PlayerMenuBlock.None, B(PlayerMenu.ArenaMapId, 10, 10));
            Assert.AreEqual(PlayerMenuBlock.None, PlayerMenu.Disabled(PlayerAction.Report, new PlayerMenuContext(1, 1, 1, false)));
            Assert.AreEqual("Chỉ khiêu chiến được trong Đấu Trường", PlayerMenuText.Reason(PlayerMenuBlock.ArenaOnly));
            Assert.AreEqual("Cần đạt cấp 10 để khiêu chiến", PlayerMenuText.Reason(PlayerMenuBlock.SelfLevel));
            Assert.AreEqual("Người chơi này chưa đạt cấp 10", PlayerMenuText.Reason(PlayerMenuBlock.TargetLevel));
        }

        [Test]
        public void Menu_keeps_grey_taps_and_runs_enabled_ones()
        {
            WithHud((root, hud) =>
            {
                var friends = new FakeFriends();
                hud.FriendHandler = friends;

                hud.OpenPlayerMenu(Target(), null);
                Assert.IsTrue(hud.PlayerMenu.Open);
                Assert.AreEqual(5, hud.PlayerMenu.Items.Count);
                Assert.IsTrue(hud.PlayerMenu.Press(PlayerAction.Challenge));
                Assert.IsTrue(hud.PlayerMenu.Open, "nút xám: báo lý do, menu ở lại");

                Assert.IsTrue(hud.PlayerMenu.Press(PlayerAction.AddFriend));
                Assert.IsFalse(hud.PlayerMenu.Open, "nút sáng: đóng menu rồi chạy");
                CollectionAssert.AreEqual(new[] { "add 1001" }, friends.Calls);

                hud.OpenPlayerMenu(Target(PlayerMenu.ArenaMapId), null);
                Assert.IsTrue(hud.PlayerMenu.Press(PlayerAction.Challenge));
                Assert.IsFalse(hud.PlayerMenu.Open, "Đấu Trường: Khiêu chiến sáng, đóng menu rồi gọi WorldHud.DuelInvite");
            });
        }

        [Test]
        public void Offline_block_removes_old_lines_and_drops_new_ones()
        {
            WithHud((root, hud) =>
            {
                var purged = new List<long>();
                hud.ChatPurged += purged.Add;
                hud.Hear(new ChatState.ChatLine { Channel = ChatState.ChatNear, Name = "NguoiChoiA", Text = "a", SenderId = 1001 });
                hud.Hear(new ChatState.ChatLine { Channel = ChatState.ChatNear, Name = "NguoiChoiB", Text = "b", SenderId = 1002 });
                hud.BlockChat(1001, "NguoiChoiA");
                Assert.IsTrue(hud.State.Social.IsBlocked(1001));
                CollectionAssert.AreEqual(new[] { 1002L }, hud.State.Chat.Lines.Select(l => l.SenderId).ToArray());
                CollectionAssert.AreEqual(new[] { 1001L }, purged);

                hud.Hear(new ChatState.ChatLine { Channel = ChatState.ChatNear, Name = "NguoiChoiA", Text = "c", SenderId = 1001 });
                Assert.AreEqual(1, hud.State.Chat.Lines.Count, "tin mới của người bị chặn bị bỏ");

                hud.OpenPlayerMenu(Target(), null);
                Assert.AreEqual(PlayerAction.UnblockChat, hud.PlayerMenu.Items.Last());
                Assert.IsTrue(hud.PlayerMenu.Press(PlayerAction.UnblockChat));
                Assert.IsFalse(hud.State.Social.IsBlocked(1001));
            });
        }

        [Test]
        public void Online_block_goes_through_the_handler_and_server_list_purges()
        {
            WithHud((root, hud) =>
            {
                var social = new FakeSocial();
                hud.SocialHandler = social;
                hud.Hear(new ChatState.ChatLine { Channel = ChatState.ChatNear, Name = "NguoiChoiA", Text = "a", SenderId = 1001 });
                hud.BlockChat(1001, "NguoiChoiA");
                CollectionAssert.AreEqual(new[] { "block 1001" }, social.Calls);
                Assert.IsFalse(hud.State.Social.IsBlocked(1001), "danh sách đổi khi RemoteSocial báo");
                hud.SetBlocked(new[] { new SocialState.BlockedPlayer { Id = 1001, Name = "NguoiChoiA" } }, new[] { 1001L });
                Assert.IsTrue(hud.State.Social.IsBlocked(1001));
                Assert.IsEmpty(hud.State.Chat.Lines);
            });
        }

        [Test]
        public void Report_needs_a_reason_and_closes_on_success()
        {
            WithHud((root, hud) =>
            {
                var social = new FakeSocial();
                hud.SocialHandler = social;
                hud.RunPlayerAction(PlayerAction.Report, Target());
                ReportWindow w = hud.Windows.ReportView;
                Assert.IsTrue(w.IsOpen);
                Assert.AreEqual(4, w.Checks.Count);
                w.SendButton.onClick.Invoke();
                Assert.IsEmpty(social.Calls, "chưa chọn lý do: Gửi không làm gì");

                w.Checks[0].onClick.Invoke();
                Assert.AreEqual(ReportReason.Spam, w.Picked);
                w.Checks[0].onClick.Invoke();
                Assert.IsNull(w.Picked, "bấm lại ô đang chọn thì bỏ chọn");
                w.Checks[2].onClick.Invoke();
                w.SendButton.onClick.Invoke();
                CollectionAssert.AreEqual(new[] { "report 1001 Scam" }, social.Calls);

                hud.ReportAnswered(false, "");
                Assert.IsTrue(w.IsOpen, "hỏng: hộp ở lại");
                hud.ReportAnswered(true, "");
                Assert.IsFalse(w.IsOpen);
            });
        }

        [Test]
        public void Report_offline_says_not_connected()
        {
            WithHud((root, hud) => Assert.AreEqual("Chưa kết nối được tới máy chủ. Vui lòng thử lại!", hud.Report(1001, "NguoiChoiA", ReportReason.Spam)));
        }

        [Test]
        public void Player_info_waits_then_fails_on_null_or_timeout()
        {
            WithHud((root, hud) =>
            {
                var social = new FakeSocial();
                hud.SocialHandler = social;
                hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                PlayerInfoWindow w = hud.Windows.PlayerInfoView;
                Assert.AreEqual((1001L, true, "Đang tải thông tin..."), (w.Showing, w.Loading, w.Status));
                CollectionAssert.AreEqual(new[] { "info 1001" }, social.Calls);

                hud.ShowPlayerSheet(1002, null);
                Assert.IsTrue(w.Loading, "bảng của người khác: bỏ qua");
                hud.ShowPlayerSheet(1001, null);
                Assert.AreEqual((false, "Chưa lấy được thông tin. Hãy thử lại sau."), (w.Loading, w.Status));

                hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                w.ExpireForTest();
                Assert.AreEqual((false, "Chưa lấy được thông tin. Hãy thử lại sau."), (w.Loading, w.Status));

                hud.SocialHandler = null;
                hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                Assert.IsFalse(w.Loading, "Offline: hỏng ngay");
            });
        }

        [Test]
        public void Player_info_draws_the_sheet()
        {
            WithHud((root, hud) =>
            {
                hud.SocialHandler = new FakeSocial();
                hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                var sheet = new SocialState.PlayerSheet
                {
                    Id = 1001, Look = new CharacterRecord { name = "NguoiChoiA", level = 30, element = 2 }, Hp = 50, MaxHp = 100, ExpPercent = 12.5f,
                    Base = new[] { 1, 2, 3, 4 }, Total = new[] { 1, 2, 3, 4 },
                };
                sheet.Stats.Add(new KeyValuePair<string, string>("Tấn Công", "27"));
                hud.ShowPlayerSheet(1001, sheet);
                PlayerInfoWindow w = hud.Windows.PlayerInfoView;
                Assert.IsFalse(w.Loading);
                Transform col = Find(root, "Sheet");
                Assert.IsNotNull(col, "cột trái sqp");
                Assert.AreEqual("NguoiChoiA", Find(col, "Name")?.GetComponent<Text>()?.text);
                Assert.AreEqual("Cấp 30", Find(col, "Level")?.GetComponent<Text>()?.text);
                Assert.AreEqual("27", Find(root, "Tấn Công Value")?.GetComponent<Text>()?.text);
            });
        }

        [Test]
        public void Remote_sheet_maps_server_attribute_order()
        {
            var s = new PlayerSheet
            {
                Id = 7, Found = true, Character = new CharacterBlock { Name = "Kiếm Khách", Element = 1, Level = 12 }, Hp = 200, MaxHp = 132, Exp = 350, ExpNext = 700,
                Base = new uint[] { 24, 13, 12, 22 }, Gear = new uint[] { 1, 2, 3, 4 }, Attack = 27, Crit = 6,
            };
            SocialState.PlayerSheet v = RemoteSocialHandler.Sheet(s);
            CollectionAssert.AreEqual(new[] { 24, 12, 13, 22 }, v.Base, "server CL, TP, NL, TL → HUD CL, NL, TP, TL");
            CollectionAssert.AreEqual(new[] { 25, 15, 15, 26 }, v.Total);
            Assert.AreEqual(132, (int)v.Hp);
            Assert.AreEqual(132, (int)v.MaxHp);
            Assert.AreEqual(50f, v.ExpPercent, 0.001f);
            Assert.AreEqual(("Kiếm Khách", 12), (v.Look.name, v.Look.level));
            Assert.AreEqual(10, v.Stats.Count);
            Assert.AreEqual("6%", v.Stats.Last().Value);
            Assert.IsNull(RemoteSocialHandler.Sheet(new PlayerSheet { Id = 7 }), "không có người đó");
        }

        static void WithHud(System.Action<Transform, WorldHud> body)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            // Vẽ lại bằng Object.Destroy (lúc chơi); EditMode báo lỗi "Destroy may not be called from edit mode".
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                body(root.transform, hud);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }
    }
}
