using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Side = Games.Core.Battle.Presentation.BattleLayoutSpec.Side;

namespace Games.Tests
{
    public class SidePanelViewTests
    {
        GameObject _host;

        [TearDown]
        public void TearDown()
        {
            if (_host != null) Object.DestroyImmediate(_host);
        }

        [Test]
        public void HpFillIsThreeSliceWithSixUnitCaps()
        {
            Assert.AreEqual(new Vector4(6, 0, 6, 0), BattleViewSpec.Side.HpSlice);
            CollectionAssert.AreEqual(new[] { "hud_bar_fill_hp", "bhud_hp_fill_bonus1", "bhud_hp_fill_bonus2", "bhud_hp_fill_bonus3", "bhud_hp_fill_bonus4" },
                BattleViewSpec.Side.HpFills);
        }

        BattleStage Open(int playerElement, Element opponent)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _host = new GameObject("Host", typeof(RectTransform));
            var look = new CharacterRecord { name = "testchar", level = 15, element = playerElement };
            var src = new OfflineBattleSource { Seed = 7 };
            BattleStart start = null;
            src.Started += s => start = s;
            src.Challenge(BattlePoses.Target(), look);
            for (int i = 0; i < 1000 && start == null; i++) src.Tick();
            start.Player.Element = (Element)playerElement;
            start.Opponent.Element = opponent;
            return new BattleStage(UiKit.Node(_host.transform, "Stage"), start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, new System.Random(7));
        }

        static float X(RectTransform rt) => rt.anchoredPosition.x / HudStageSpec.Scale;
        static float W(RectTransform rt) => rt.sizeDelta.x / HudStageSpec.Scale;

        // docs/app/battle-screen.md#icon-hệ-trước-tên-remake
        [Test]
        public void Element_icon_sits_before_the_name_on_both_panels()
        {
            BattleStage s = Open((int)Element.Fire, Element.Water);
            SidePanelView me = s.Panel(0), foe = s.Panel(1);
            Assert.IsNotNull(me.ElementIcon, "Hỏa: có icon");
            Assert.IsNotNull(foe.ElementIcon, "quái Thủy: có icon");
            Assert.AreSame(HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, 0), me.ElementIcon.sprite, "ô lửa");
            Assert.AreSame(HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, 2), foe.ElementIcon.sprite, "ô nước");

            RectTransform icon = me.ElementIcon.rectTransform, name = me.NameText.rectTransform;
            Assert.AreEqual(Side.ElementIconSize, W(icon), 1e-3);
            Assert.AreEqual(X(icon) + Side.ElementIconSize + Side.ElementIconGap, X(name), 1e-3, "bên trái: icon rồi tên");
            Assert.AreEqual(Side.NameLeftX + Side.NameW, X(name) + W(name), 1e-3, "ô tên hẹp lại, mép phải giữ nguyên");

            icon = foe.ElementIcon.rectTransform;
            name = foe.NameText.rectTransform;
            Assert.AreEqual(X(name) + W(name) + Side.ElementIconGap, X(icon), 1e-3, "bên phải: tên (căn phải) rồi icon sát huy hiệu");
            Assert.LessOrEqual(X(icon) + W(icon), Side.BadgeRightX - Side.BadgeW / 2f, "không đè huy hiệu");
        }

        // game-server/docs/rules/battle.md#trận-tính-giờ: đòn quái chưa chém thì thanh máu chưa tụt; bình đầy máu lúc đó không hiện quá tối đa.
        [Test]
        public void Hp_of_a_blow_not_swung_yet_is_not_shown_and_never_above_max()
        {
            BattleStage s = Open((int)Element.Fire, Element.Water);
            var f = new Fighter { Hp = 700, HpMax = 1000, ManaMax = 100, PowerMax = 100 };
            s.Panel(0).Set(f, instant: true, unseenHp: -200);
            Assert.AreEqual(900, s.Panel(0).Shown.hp, "đòn -200 chưa chém");
            f.Hp = 1000;
            s.Panel(0).Set(f, instant: true, unseenHp: -200);
            Assert.AreEqual(1000, s.Panel(0).Shown.hp, "không quá tối đa");
            s.Panel(0).Set(f, instant: true);
            Assert.AreEqual(1000, s.Panel(0).Shown.hp);
        }

        [Test]
        public void No_element_keeps_the_old_name_box()
        {
            BattleStage s = Open((int)Element.None, Element.None);
            foreach (SidePanelView p in new[] { s.Panel(0), s.Panel(1) })
            {
                Assert.IsNull(p.ElementIcon, "không hệ: không icon");
                Assert.AreEqual(p.Right ? Side.NameRightX : Side.NameLeftX, X(p.NameText.rectTransform), 1e-3);
                Assert.AreEqual(Side.NameW, W(p.NameText.rectTransform), 1e-3);
            }
        }

        // docs/app/battle-screen.md#thanh-máu-và-lớp-thưởng: Present mỗi khung chỉ đổi hai lớp máu khi lớp thưởng hay bề ngang đổi.
        [Test]
        public void Hp_layers_follow_bonus_and_width_changes()
        {
            BattleStage s = Open((int)Element.Fire, Element.Water);
            SidePanelView p = s.Panel(0);
            var f = new Fighter { Name = "a", Level = 15, Hp = 100, HpMax = 100, HpBonus = 2 };
            p.Set(f, true);
            Assert.IsTrue(p.HpUnderImage.enabled, "có lớp thưởng: lớp dưới hiện");
            Assert.IsTrue(p.HpImage.enabled);
            Assert.AreEqual(Side.HpW, W(p.HpImage.rectTransform), 1e-3);
            p.Present();
            Assert.IsTrue(p.HpUnderImage.enabled, "vẽ lại không đổi gì: giữ nguyên");
            Assert.IsTrue(p.HpImage.enabled);

            f.HpBonus = 0;
            f.Hp = 50;
            p.Set(f, true);
            Assert.IsFalse(p.HpUnderImage.enabled, "hết lớp thưởng: tắt lớp dưới");
            Assert.IsTrue(p.HpImage.enabled);
            Assert.AreEqual(BattleGeometry.HpWidth(50, 100), W(p.HpImage.rectTransform), 1e-3);

            f.Hp = 0;
            p.Set(f, true);
            Assert.IsFalse(p.HpImage.enabled, "hết máu, không lớp thưởng: không vẽ gì");
            f.Hp = 30;
            p.Set(f, true);
            Assert.IsTrue(p.HpImage.enabled, "có máu lại: hiện lại");
        }
    }
}
