using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Map;
using Games.Core.Skills;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md: battle dialogs and the last HUD windows on the 500 × 1068 portrait stage, numbers from the
    // 1.1.2 native code emulated with sqo.g on (04/12): sqbq.c() 0x29c21e4, sqbq.a(FF) 0x29c133c, sqey.layout 0x2b2b678,
    // sqg.b() 0x304b780, sqhr.a() 0x2c9d494, sqhr.draw 0x2cb6868, sqdn.a4 0x381c0c4, sqat.a 0x28f6f60 / 0x28f6634.
    public class PortraitBattleDialogsTests
    {
        const int W = 500, H = 1068;

        [Test]
        public void Chat_box_sits_above_the_portrait_command_row()
        {
            // sqbq.c() = sqag.a(sqo.g, 30) = max(30, 60 + R): 72 at H 1068 (R 12), 60 at the minimum height 889, 30 in landscape.
            Assert.AreEqual(72, BattleDialogLayout.ChatBottom(true, H));
            Assert.AreEqual(60, BattleDialogLayout.ChatBottom(true, 889));
            Assert.AreEqual(30, BattleDialogLayout.ChatBottom(false, 500));
            // sqbq.a(FF): label cell sqau.a(500) = 440, box 21 + 440 + 15 = 476, x = round((500 − 476) / 2) = 12.
            Assert.AreEqual(440, BattleGeometry.ChatWidth(W));
            Rect r = BattleDialogLayout.Chat(BattleGeometry.ChatWidth(W), W, H, BattleDialogLayout.ChatBottom(true, H));
            Assert.AreEqual(new Rect(12, H - 72 - 143, 476, 143), r);
            Assert.AreEqual(new Rect(216, 327, 636, 143), BattleDialogLayout.Chat(600), "landscape unchanged");
        }

        [Test]
        public void Skill_and_bag_dialogs_follow_the_shared_portrait_dialog_rule()
        {
            // sqv / sqm show() and a(FF) call sqat.a(Window, Stage, Actor) 0x28f6634: scale min(1, W/w, H/h), Dialog over the stage,
            // so the frame is centred over an empty 6 row like HudPortraitDialogSpec; the landscape design frame centred on screen
            // (Edge.C) lands on the same spot.
            foreach ((float pw, float ph) in new[] { ((float)BattleSkillSpec.Dialog.PaneW, (float)BattleSkillSpec.Dialog.PaneH),
                         (BattleUiSpec.Bag.PaneW, BattleUiSpec.Bag.PaneH) })
            {
                Rect real = BattleDialogLayout.Box(pw, ph, W, H).Frame;
                Rect design = BattleDialogLayout.Box(pw, ph).Frame;
                Assert.LessOrEqual(real.width, W, "fits 500 wide, scale 1");
                Rect shared = HudPortraitDialogSpec.Box(real.width, real.height, W, H);
                Assert.AreEqual(shared.x, real.x);
                Assert.AreEqual(shared.y, real.y);
                Assert.AreEqual(real.x, design.x + (W - HudStageSpec.Width) / 2f);
                Assert.AreEqual(real.y, design.y + (H - HudStageSpec.Height) / 2f);
            }
        }

        [Test]
        public void Result_and_versus_boxes_centre_on_the_real_stage()
        {
            // sqdn and sqdm build their boxes in the Java constructor from sqfr.e / sqfr.f (stage size); no sqo.g read in any of
            // their native methods (JNI traces of sqdn.b/h, sqdm.h/b/a5/a2/a8/i).
            ResultLayout l = ResultLayout.At(W, H);
            Assert.AreEqual(129, l.X);
            Assert.AreEqual(269, l.H);
            Assert.AreEqual(399, l.Y);
            Assert.AreEqual(100, (W - BattleVsSpec.PanelW) / 2);
            Assert.AreEqual(452, (H - BattleVsSpec.DialogH) / 2);
        }

        [Test]
        public void Versus_text_moves_inward_and_a_big_mob_never_covers_it()
        {
            int left = VsDialogView.TextEdge(true), right = VsDialogView.TextEdge(false);
            Assert.AreEqual(BattleVsSpec.PortraitInset + BattleVsSpec.PortraitW + BattleVsSpec.TextGap + BattleVsSpec.TextShift, left);
            Assert.AreEqual(BattleVsSpec.OpponentPortraitX - BattleVsSpec.TextGap - BattleVsSpec.TextShift, right);
            // Chằn Tinh cỡ khung tấm đi 102418 (rộng hơn ô hình gấp đôi) thu cho vừa, quái nhỏ giữ nguyên.
            Assert.AreEqual(1f, VsDialogView.MobFit(40, 40));
            float fit = VsDialogView.MobFit(184, 150);
            Assert.Less(fit, 1f);
            int w = Mathf.RoundToInt(184 * fit);
            Assert.LessOrEqual(w, BattleVsSpec.MobMaxW);
            // Quái ở tấm dưới (ô hình bên phải) và ở tấm trên (ô hình bên trái) đều không chạm chữ.
            int lowX = VsDialogModel.PortraitX(BattleVsSpec.OpponentPortraitX, w), topX = VsDialogModel.PortraitX(BattleVsSpec.PortraitInset, w);
            Assert.Greater(lowX, right);
            Assert.Less(topX + w, left);
            // Vùng vẽ của quái chặn ở phía chữ, nhưng chứa trọn quái đã thu: không cắt phẳng đuôi, rìu ở mép ngoài tấm hay chân ở mép dưới.
            int h = Mathf.RoundToInt(150 * fit), y = VsDialogModel.PortraitY(h, Mathf.RoundToInt(MobSpec.Label.SpriteDrop * fit));
            Rect low = VsDialogView.ClipRect(false, false), top = VsDialogView.ClipRect(true, false);
            Assert.GreaterOrEqual(low.xMin, right);
            Assert.LessOrEqual(top.xMax, left);
            Assert.IsTrue(low.xMin <= lowX && lowX + w <= low.xMax && low.yMin <= y && y + h <= low.yMax, "tấm dưới chứa trọn quái");
            Assert.IsTrue(top.xMin <= topX && topX + w <= top.xMax, "tấm trên chứa trọn quái");
            float tall = VsDialogView.MobFit(60, 200);
            int th = Mathf.RoundToInt(200 * tall);
            Assert.LessOrEqual(VsDialogModel.PortraitY(th, Mathf.RoundToInt(MobSpec.Label.SpriteDrop * tall)) + th, low.yMax, "quái cao nhất vẫn đủ chân");
            // Người: cả bề ngang, dưới đúng mép tấm (vũ khí không thò sang tấm kia).
            Rect hero = VsDialogView.ClipRect(true, true);
            Assert.AreEqual(BattleVsSpec.PanelH, hero.yMax);
            Assert.IsTrue(hero.xMin < 0 && hero.xMax > BattleVsSpec.PanelW);
        }

        [Test]
        public void Npc_dialog_stacks_tiles_in_three_columns_in_portrait()
        {
            Assert.AreEqual(12, HudActionButton.PortraitLift(H));
            Assert.AreEqual(72, NpcDialogLayout.Bottom(true, HudActionButton.PortraitLift(H)));
            Assert.AreEqual(60, NpcDialogLayout.Bottom(true, HudActionButton.PortraitLift(889)));
            Assert.AreEqual(484, NpcDialogLayout.PanelW(W, true));
            Assert.AreEqual(8, NpcDialogLayout.PanelX(W, true));
            NpcDialogGrid six = NpcDialogLayout.Tiles(484, 6, true, false);
            Assert.AreEqual((3, 2), (six.Columns, six.Rows));
            Assert.AreEqual(460, six.Cell(2).x + six.CellW, 1e-3);
            Assert.AreEqual(six.FullH, six.ViewH, 1e-3, "hai hàng không phải cuộn");
            Assert.AreEqual((2, 2), (NpcDialogLayout.Tiles(484, 4, true, false).Columns, NpcDialogLayout.Tiles(484, 4, true, false).Rows), "bốn ô xếp 2 + 2");
            Assert.AreEqual(2, NpcDialogLayout.Texts(484, 5, true, 100).Columns);
            Assert.AreEqual(2, NpcDialogLayout.Texts(638, 4, false, 100).Columns, "bốn nút chữ là 2 + 2");
            Assert.AreEqual(1, NpcDialogLayout.Texts(484, 5, true, 300).Columns, "chữ dài thì một cột");
        }

        [Test]
        public void Npc_shop_stacks_grid_and_info_in_portrait()
        {
            Assert.AreEqual(new Rect(50, 201, 400, 660), HudShopSpec.Portrait.Frame(W, H));
            Assert.AreEqual(360, HudShopSpec.Portrait.ContentW(W));
            Assert.AreEqual(302, HudShopSpec.Portrait.InfoY);
            Assert.AreEqual(6, HudShopSpec.Portrait.Columns(360));
            Assert.AreEqual(175, HudShopSpec.Portrait.MoneyW(360), "hai ô Xu, Kim chia đều: (360 − 10) / 2");
            Assert.AreEqual(560, HudShopSpec.Portrait.MoneyTop);
            // Buy button keeps the landscape formula: (w − 20 − 140, h − 14 − 42) inside the frame, below the money row.
            float buyTop = HudShopSpec.Portrait.FrameH - HudShopSpec.BuyBottom - HudShopSpec.BuyH;
            Assert.AreEqual(604, buyTop);
            Assert.Greater(buyTop, HudShopSpec.Portrait.MoneyTop + HudShopSpec.MoneyH);
            Assert.LessOrEqual(HudShopSpec.MoneyX + (175 + 10) + 175, 400 - HudShopSpec.PadX);
            Assert.AreEqual(new Rect(82, 45, 904, 404), HudShopSpec.Frame(1068, 500), "landscape unchanged");
        }

        [Test]
        public void Auto_window_grows_to_the_portrait_stage()
        {
            // 948 − vùng cuộn 348 = 600, hơn chỗ của stage 1068 − 6 − 466 = 596: khung cao hết stage trừ hàng 6 đáy.
            Assert.AreEqual(596, HudAutoSpec.Portrait.Extra(H));
            Assert.AreEqual(417, HudAutoSpec.Portrait.Extra(889), "stage thấp: 889 − 6 − 466");
            Assert.AreEqual(0, HudAutoSpec.Portrait.Extra(400));
            Rect box = HudPortraitDialogSpec.Box(HudAutoSpec.Box.width, HudAutoSpec.Box.height + HudAutoSpec.Portrait.Extra(H), W, H);
            Assert.AreEqual(new Rect(0, 0, 500, 1062), box);
            Rect small = HudPortraitDialogSpec.Box(HudAutoSpec.Box.width, HudAutoSpec.Box.height + HudAutoSpec.Portrait.Extra(889), W, 889);
            Assert.GreaterOrEqual(small.y, 0);
            Assert.LessOrEqual(small.yMax, 889);
        }

        [Test]
        public void Auto_bar_moves_to_its_portrait_row()
        {
            // sqj.act 0x27bf4f8, sqo.g branch: setBounds(round((W − w)/2), 320 + R, w, 30), y up.
            Assert.AreEqual(332f, AutoBar.PortraitBottom(H));
            Assert.AreEqual(320f, AutoBar.PortraitBottom(889));
            // Width from the text, centred on the real stage width: with an empty text o = 44, w = 50 → x = round((500 − 50)/2) = 225.
            Assert.AreEqual((44f, 50f, 225f), AutoBar.Layout("", "", W, t => 0));
        }

        [Test]
        public void Newbie_guide_targets_use_the_portrait_hud_boxes()
        {
            Assert.AreEqual(240f, NewbieGuideSpec.Portrait.QuestW);
            Assert.AreEqual(10f, NewbieGuideSpec.Portrait.MenuAreaTop);
            Assert.AreEqual(150f, NewbieGuideSpec.ControlsH);
        }
    }
}
