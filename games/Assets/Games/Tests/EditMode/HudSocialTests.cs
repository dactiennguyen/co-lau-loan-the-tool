using System.Collections.Generic;
using System.Linq;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Friends;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Social;
using Games.UI;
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
            public string RequestInfo(long id, InfoFrom from) { Calls.Add("info " + id + (from == InfoFrom.Ranking ? " ranking" : "")); return ""; }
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

        // docs/app/player-menu-ui.md#chạm-bản-đồ: hộp chạm NPC, hòm, quái của sqis.g (giả lập 1.2.0, 08/12).
        [Test]
        public void Npc_drop_and_mob_tap_boxes_follow_sqis_g()
        {
            var npc = new MapPlace { type = MapPlace.Npc, x = 400, y = 320 };
            (int l, int t, int w, int h) = PortalPlacement.Record(npc);
            Assert.AreEqual((48, 48), (w, h), "NPC 32 × 32 ô server: bản ghi 48 × 48");
            Assert.IsTrue(MapAttack.NpcTapHits(l, t, npc));
            Assert.IsTrue(MapAttack.NpcTapHits(l + w, t + h, npc), "hai đầu đều tính");
            Assert.IsFalse(MapAttack.NpcTapHits(l - 1, t, npc));
            Assert.IsFalse(MapAttack.NpcTapHits(l, t + h + 1, npc));

            // Hòm A = 100, B = 200, 38 × 27: x ∈ [85, 153], y ∈ [192, 249].
            Assert.IsTrue(MapAttack.DropTapHits(85, 192, 100, 200, 38, 27));
            Assert.IsTrue(MapAttack.DropTapHits(153, 249, 100, 200, 38, 27));
            Assert.IsFalse(MapAttack.DropTapHits(84, 220, 100, 200, 38, 27));
            Assert.IsFalse(MapAttack.DropTapHits(154, 220, 100, 200, 38, 27));
            Assert.IsFalse(MapAttack.DropTapHits(120, 191, 100, 200, 38, 27));
            Assert.IsFalse(MapAttack.DropTapHits(120, 250, 100, 200, 38, 27));

            var mobs = new List<MobWalker>
            {
                new MobWalker { X = 100, Y = 100, Width = 40, Height = 30 },
                new MobWalker { X = 120, Y = 110, Width = 40, Height = 30 },
                new MobWalker { X = 130, Y = 100, Width = 40, Height = 30 },
            };
            Assert.AreEqual(0, MapAttack.MobAt(100, 100, mobs, _ => true));
            Assert.AreEqual(2, MapAttack.MobAt(135, 115, mobs, _ => true), "cả ba trúng: con sau cùng thắng");
            Assert.AreEqual(1, MapAttack.MobAt(135, 115, mobs, i => i != 2), "con đang ẩn không tính");
            Assert.AreEqual(-1, MapAttack.MobAt(99, 100, mobs, _ => true));
            Assert.AreEqual(1, MapAttack.MobAt(160, 140, mobs, _ => true), "góc dưới phải tính");
        }

        // docs/app/player-menu-ui.md#chạm-bản-đồ: sqis.a(sqhk) 0x10113f4, hộp nhân vật 25 × 48 so hộp hòm, cắt hẳn mới tính.
        [Test]
        public void Retap_on_the_chosen_drop_picks_walks_or_does_nothing()
        {
            const int a = 100, b = 200, c = 38, d = 27;
            Assert.AreEqual(MapAttack.DropReach.Pick, MapAttack.ReachDrop(110, 180, a, b, c, d));
            Assert.AreEqual(MapAttack.DropReach.Walk, MapAttack.ReachDrop(75, 180, a, b, c, d), "chạm mép trái: không cắt ngang");
            Assert.AreEqual(MapAttack.DropReach.Walk, MapAttack.ReachDrop(138, 0, a, b, c, d), "chạm mép phải, xa theo chiều dọc vẫn đi");
            Assert.AreEqual(MapAttack.DropReach.Pick, MapAttack.ReachDrop(76, 153, a, b, c, d));
            Assert.AreEqual(MapAttack.DropReach.None, MapAttack.ReachDrop(110, 152, a, b, c, d), "cắt ngang, đáy nhân vật chạm đỉnh hòm: thôi");
            Assert.AreEqual(MapAttack.DropReach.None, MapAttack.ReachDrop(110, 400, a, b, c, d));

            // Tự đi tới hòm x 300 rộng 38 (giả lập sqcp.a 0x9ecc7c): 275 chưa, 276…337 tới, 338 chưa.
            Assert.IsFalse(MapAttack.WalkReachedDrop(275, 300, 38));
            Assert.IsTrue(MapAttack.WalkReachedDrop(276, 300, 38));
            Assert.IsTrue(MapAttack.WalkReachedDrop(337, 300, 38));
            Assert.IsFalse(MapAttack.WalkReachedDrop(338, 300, 38));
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
            Assert.AreEqual("Chưa tới giờ Tàn Sát", PlayerMenuText.Reason(PlayerMenuBlock.NotSlaughter));
            Assert.AreEqual("Không thể khiêu chiến người cùng sứ quân", PlayerMenuText.Reason(PlayerMenuBlock.SameClan));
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
                Assert.IsTrue(w.IsOpen, "trả lời không có lần gửi đang chờ: bỏ qua");
                w.SendButton.onClick.Invoke();
                hud.ReportAnswered(true, "");
                Assert.IsFalse(w.IsOpen);

                // Hộp đóng lúc đang chờ: trả lời tới sau vẫn được nhận (không bị bỏ như "không có lần gửi đang chờ").
                hud.RunPlayerAction(PlayerAction.Report, Target());
                w.Checks[1].onClick.Invoke();
                w.SendButton.onClick.Invoke();
                hud.Windows.Close();
                Assert.IsFalse(w.IsOpen);
                Assert.IsTrue(w.Waiting, "đóng hộp không bỏ lần gửi đang chờ");
                hud.ReportAnswered(true, "");
                Assert.IsFalse(w.Waiting);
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
                Assert.IsFalse(root.GetComponentsInChildren<Transform>(true).Any(t => t.name.EndsWith(" Plus")), "người khác: không có dấu cộng (ảnh 05/12)");
                Assert.IsNull(Find(root, "Potential"), "người khác: không có số điểm cạnh ĐIỂM TIỀM NĂNG");
            });
        }

        [TestCase(2307, 1080)]
        [TestCase(1080, 2307)]
        public void Hidden_sheet_shows_the_sentence_instead_of_the_numbers(int w, int h)
        {
            Vector2Int? old = StageSize.ScreenOverride;
            try
            {
                StageSize.ScreenOverride = new Vector2Int(w, h);
                WithHud((root, hud) =>
                {
                    hud.SocialHandler = new FakeSocial();
                    hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                    hud.ShowPlayerSheet(1001, new SocialState.PlayerSheet
                    {
                        Id = 1001, Look = new CharacterRecord { name = "NguoiChoiA", level = 30, element = 2 }, ExpPercent = 12.5f, StatsHidden = true,
                    });
                    const string Sentence = "Người chơi đang ẩn chỉ số";
                    PlayerInfoWindow info = hud.Windows.PlayerInfoView;
                    Assert.AreEqual((false, Sentence), (info.Loading, info.Status));
                    Assert.IsTrue(Find(root, "Status").gameObject.activeInHierarchy);
                    Assert.IsNull(Find(root, "Stats"), "không có bảng chỉ số");
                    Transform sheet = Find(root, "Sheet");
                    Assert.AreEqual(Sentence, Find(sheet, "Hp Hidden")?.GetComponent<Text>()?.text);
                    Assert.IsNotNull(Find(sheet, "Hp Icon"));
                    Assert.IsNull(Find(sheet, "Hp Trough"));
                    Assert.IsNull(Find(sheet, "Hp Text"));
                    Assert.IsNotNull(Find(sheet, "Exp Text"), "thanh EXP vẫn hiện như game gốc");
                    Assert.AreEqual("NguoiChoiA", Find(sheet, "Name")?.GetComponent<Text>()?.text);
                });
            }
            finally
            {
                StageSize.ScreenOverride = old;
            }
        }

        /// <summary>
        /// Dấu cộng của tiềm năng chỉ ở thẻ Chỉ số của chính mình (Bản thân, <c>sqax</c> nhánh của mình); bảng Thông tin của người khác không
        /// có, kể cả khi mở ngay sau Bản thân đang ở thẻ Chỉ số, ngang và dọc (docs/app/player-menu-ui.md#bảng-chỉ-số-sqax, ảnh máy 05/12).
        /// </summary>
        [TestCase(2307, 1080)]
        [TestCase(1080, 2307)]
        public void Stat_plus_buttons_show_only_for_your_own_character(int w, int h)
        {
            Vector2Int? old = StageSize.ScreenOverride;
            try
            {
                StageSize.ScreenOverride = new Vector2Int(w, h);
                WithHud((root, hud) =>
                {
                    hud.Show(new CharacterRecord { name = "NhanVat", element = (int)Element.Fire, level = 40 }, null);
                    hud.State.Character.Potential = 5;
                    HudWindows win = hud.Windows;
                    hud.OpenSelf(0);
                    win.SelfTabButton(SelfWindow.StatsTab).GetComponent<Button>().onClick.Invoke();
                    Assert.IsNotNull(win.SelfStatPlus(0), "Bản thân, thẻ Chỉ số: có dấu cộng");

                    hud.SocialHandler = new FakeSocial();
                    hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                    hud.ShowPlayerSheet(1001, Sheet(30));
                    Assert.IsFalse(win.PlayerInfoView.Loading);
                    Assert.IsNull(win.SelfStatPlus(0), "Bản thân đã đóng");
                    string[] plus = root.GetComponentsInChildren<Transform>(true).Select(t => t.name)
                        .Where(n => AttributeSpec.Names.Any(a => n == a + " Plus")).ToArray();
                    CollectionAssert.IsEmpty(plus, "bảng Thông tin của người khác: không có dấu cộng tiềm năng");
                    Assert.IsNull(Find(root, "Potential"), "người khác: không có số điểm cạnh ĐIỂM TIỀM NĂNG");

                    hud.OpenSelf(0);
                    win.SelfTabButton(SelfWindow.StatsTab).GetComponent<Button>().onClick.Invoke();
                    Assert.IsNotNull(win.SelfStatPlus(3), "mở lại Bản thân: dấu cộng về như cũ");
                });
            }
            finally
            {
                StageSize.ScreenOverride = old;
            }
        }

        [Test]
        public void Player_info_portrait_fits_the_stage_like_sqfe()
        {
            Assert.AreEqual(new Rect(0, 162, 500, 738), PlayerInfoWindow.PortraitBox(500, 1068), "1080 × 2307: khung lấp ngang stage");
            Assert.AreEqual(new Rect(0, 73, 500, 738), PlayerInfoWindow.PortraitBox(500, 889));
            Vector2Int? old = StageSize.ScreenOverride;
            try
            {
                StageSize.ScreenOverride = new Vector2Int(1080, 2307);
                PlayerInfoWindow.InfoGeo p = PlayerInfoWindow.Layout(StageSize.Current());
                Assert.AreEqual((new Rect(20, 44, 460, 290), new Rect(20, 374, 460, 328)), (p.Left, p.Pane));
                Assert.AreEqual(342, p.Tab.y);
                Assert.AreEqual((214f, 222f, 248f, 29f), (p.EquipW, p.IconX, p.BarX, p.HpTop), "sqp.draw khi s = 214");
                Assert.LessOrEqual(p.Pane.yMax + HudPlayerMenuSpec.Info.Portrait.BottomRow + HudPlayerMenuSpec.Info.Portrait.PadBottom, p.Box.height);

                StageSize.ScreenOverride = new Vector2Int(2307, 1080);
                PlayerInfoWindow.InfoGeo l = PlayerInfoWindow.Layout(StageSize.Current());
                Assert.AreEqual((new Rect(20, 44, 250, 345), new Rect(280, 76, 380, 313)), (l.Left, l.Pane));
                Assert.AreEqual((250f, 10f, 36f, 282f), (l.EquipW, l.IconX, l.BarX, l.HpTop), "sqp.draw ngang, chữ cao 17");
                Assert.AreEqual(new Vector2(680, 425), l.Box.size);
            }
            finally
            {
                StageSize.ScreenOverride = old;
            }
        }

        [Test]
        public void Player_info_portrait_status_fits_the_pane()
        {
            Vector2Int? old = StageSize.ScreenOverride;
            try
            {
                StageSize.ScreenOverride = new Vector2Int(1080, 2307);
                WithHud((root, hud) =>
                {
                    hud.SocialHandler = new FakeSocial();
                    hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                    Assert.AreEqual("Đang tải thông tin...", hud.Windows.PlayerInfoView.Status);
                    Assert.IsNotNull(Find(root, "Status"));
                    Assert.IsNotNull(Find(root, "Close"), "nút đóng của khung");
                });
            }
            finally
            {
                StageSize.ScreenOverride = old;
            }
        }

        [Test]
        public void Worn_item_opens_read_only_detail_for_the_viewed_player()
        {
            WithHud((root, hud) =>
            {
                hud.SocialHandler = new FakeSocial();
                hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                SocialState.PlayerSheet sheet = Sheet(30);
                sheet.Equipped[4] = new ItemStack { ItemId = 286, Durability = 55, MaxDurability = 60 };
                hud.ShowPlayerSheet(1001, sheet);

                Assert.IsNull(Find(root, "Worn 0")?.GetComponent<Button>(), "ô trống: không có món để mở");
                Find(root, "Worn 4").GetComponent<Button>().onClick.Invoke();
                Transform popup = Find(root, ItemInfoWindow.PopupName);
                Assert.IsNotNull(popup, "Chi tiết vật phẩm");
                Assert.IsFalse(popup.GetComponentsInChildren<Text>(true).Any(t => t.name == "Label"), "bảng chỉ xem: không nút (sqcm.a với sqi null)");
                Assert.AreEqual("Độ bền: 55/60", Find(popup, "Durability").GetComponent<Text>().text);
                Assert.AreEqual(HudChrome.GdxRed, Find(popup, "Level").GetComponent<Text>().color, "cấp 51 > cấp 30 của người được xem");
                Object.DestroyImmediate(popup.gameObject);

                hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                SocialState.PlayerSheet strong = Sheet(60);
                strong.Equipped[4] = new ItemStack { ItemId = 286, Durability = 55, MaxDurability = 60 };
                hud.ShowPlayerSheet(1001, strong);
                Find(root, "Worn 4").GetComponent<Button>().onClick.Invoke();
                Assert.AreNotEqual(HudChrome.GdxRed, Find(Find(root, ItemInfoWindow.PopupName), "Level").GetComponent<Text>().color, "theo cấp người được xem");
            });
        }

        [Test]
        public void Worn_item_shows_the_server_set_lines_of_the_viewed_player()
        {
            WithHud((root, hud) =>
            {
                hud.SocialHandler = new FakeSocial();
                hud.RunPlayerAction(PlayerAction.ViewInfo, Target());
                SocialState.PlayerSheet sheet = Sheet(60);
                sheet.Equipped[4] = new ItemStack { ItemId = 286, Durability = 55, MaxDurability = 60 };
                var bonus = new GearBonusRow { Element = 2, MatchPercent = 5, MatchActive = true, ActiveNeed = 6 };
                bonus.Tiers.Add(new GearSetTier(4, 8, 8, 6));
                bonus.Tiers.Add(new GearSetTier(6, 4, 4, 6));
                sheet.Bonus[4] = bonus;
                hud.ShowPlayerSheet(1001, sheet);
                Find(root, "Worn 4").GetComponent<Button>().onClick.Invoke();
                Transform popup = Find(root, ItemInfoWindow.PopupName);
                string[] lines = popup.GetComponentsInChildren<Text>(true).Where(t => t.name == "Set").Select(t => t.text).ToArray();
                CollectionAssert.AreEqual(new[]
                {
                    "Đúng hệ nhân vật: +5% chỉ số trang bị", "Bộ cùng hệ (6/6)", "Đủ 4 món: +8% tấn công, +8% sinh lực", "Đủ 6 món: thêm +4% tấn công, +4% sinh lực",
                }, lines);
            });
        }

        [Test]
        public void Remote_sheet_carries_worn_bonus_by_slot()
        {
            var s = new PlayerSheet { Id = 7, Found = true, Character = new CharacterBlock { Name = "Kiếm Khách", Element = 1, Level = 12 } };
            s.Equipment.Add(new ItemRow { Slot = 0, ItemId = 286, Name = "Kiếm Anh Hùng" });
            s.Bonus.Add(new GearBonusRow { Slot = 0, Element = 1, MatchPercent = 5 });
            s.Bonus.Add(new GearBonusRow { Slot = 3, Element = 1, MatchPercent = 5 });
            SocialState.PlayerSheet v = RemoteSocialHandler.Sheet(s);
            int kind = System.Array.FindIndex(v.Equipped, e => e != null);
            Assert.AreEqual(5, v.BonusOf(kind)?.MatchPercent);
            Assert.AreEqual(1, v.Bonus.Count, "ô không mặc gì: bỏ");
        }

        [Test]
        public void Remote_sheet_carries_worn_durability()
        {
            var s = new PlayerSheet { Id = 7, Found = true, Character = new CharacterBlock { Name = "Kiếm Khách", Element = 1, Level = 12 } };
            s.Equipment.Add(new ItemRow { Slot = 0, ItemId = 286, Name = "Kiếm Anh Hùng" });
            s.Durability.Add(new DurabilityRow(DurabilityRow.Worn, 0, 20, 60));
            SocialState.PlayerSheet v = RemoteSocialHandler.Sheet(s);
            ItemStack it = v.Equipped.First(e => e != null);
            Assert.AreEqual((20, 60), (it.Durability, it.MaxDurability));
        }

        static SocialState.PlayerSheet Sheet(int level) => new SocialState.PlayerSheet
        {
            Id = 1001, Look = new CharacterRecord { name = "NguoiChoiA", level = level, element = 2 }, Hp = 50, MaxHp = 100,
            Base = new[] { 1, 2, 3, 4 }, Total = new[] { 1, 2, 3, 4 },
        };

        [Test]
        public void Remote_sheet_maps_server_attribute_order()
        {
            var s = new PlayerSheet
            {
                Id = 7, Found = true, Character = new CharacterBlock { Name = "Kiếm Khách", Element = 1, Level = 12 }, Hp = 200, MaxHp = 132, Exp = 350, ExpNext = 700,
                Base = new uint[] { 24, 13, 12, 22 }, Gear = new uint[] { 1, 2, 3, 4 }, Attack = 27, Crit = 6, Fame = 1234,
            };
            SocialState.PlayerSheet v = RemoteSocialHandler.Sheet(s);
            CollectionAssert.AreEqual(new[] { 24, 12, 13, 22 }, v.Base, "server CL, TP, NL, TL → HUD CL, NL, TP, TL");
            CollectionAssert.AreEqual(new[] { 25, 15, 15, 26 }, v.Total);
            Assert.AreEqual(132, (int)v.Hp);
            Assert.AreEqual(132, (int)v.MaxHp);
            Assert.AreEqual(50f, v.ExpPercent, 0.001f);
            Assert.AreEqual(("Kiếm Khách", 12), (v.Look.name, v.Look.level));
            Assert.AreEqual(11, v.Stats.Count, "10 chỉ số + Danh Vọng (giao thức 13)");
            Assert.AreEqual(new KeyValuePair<string, string>("Danh Vọng", "1234"), v.Stats[5], "Danh Vọng dòng 6 cột trái, cột phải giữ 5 dòng");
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
