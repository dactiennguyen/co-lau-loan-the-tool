using Games.Core.Art;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class PieceArtTests
    {
        GameObject _host;

        [SetUp]
        public void Open()
        {
            _host = new GameObject("Host", typeof(RectTransform));
            ((RectTransform)_host.transform).sizeDelta = Vector2.zero;
        }

        [TearDown]
        public void Close() => Object.DestroyImmediate(_host);

        [Test]
        public void Every_piece_sheet_is_an_fx_atlas_whose_actions_are_the_piece_rows()
        {
            for (int i = 0; i < BattleViewSpec.PieceSheets; i++)
            {
                int id = BattleViewSpec.PieceSheet + i;
                FxSheet fx = BattleArt.Load().Fx(id);
                Assert.IsNotNull(fx, "sqgp.f: sqdw.a(9220 + i), tấm " + id);
                Assert.IsNotNull(BattleArt.Load().Picture(id), "ảnh tấm " + id);
                for (int row = BattleBoardSpec.RowHidden; row <= BattleBoardSpec.RowBox; row++) Assert.IsNotNull(fx.Action(row), id + " động tác " + row);
                FxAction rest = fx.Action(BattleBoardSpec.RowIdle);
                Assert.AreEqual(BattleBoardSpec.Cell, rest.Width / BattleViewSpec.SheetDivisor, id + ": hộp 168 vẽ 1/4");
                Assert.AreEqual(FxAction.HCenter | FxAction.VCenter, rest.Anchor, id + ": neo 3");
                FxAction eat = fx.Action(BattleBoardSpec.RowClear);
                Assert.AreEqual(BattleBoardSpec.ClearFrames[BattleBoardSpec.ClearFrames.Count - 1], eat.Steps.Length,
                    id + ": sqbl.a7 gán sqcm.d làm bước của động tác 2, bước cuối (6) ngoài tấm nên tick cuối trống");
            }
        }

        [Test]
        public void A_piece_draws_its_row_as_the_fx_action_and_the_first_eat_step_while_waiting()
        {
            var p = new PieceMotion();
            p.Place(2, 2, 3);
            PieceDraw d = p.Draw();
            Assert.AreEqual(BattleBoardSpec.RowIdle, d.Action);
            Assert.AreEqual(0, d.Frame);
            p.Clear(2);
            d = p.Draw();
            Assert.AreEqual(BattleBoardSpec.RowClear, d.Action);
            Assert.AreEqual(BattleBoardSpec.ClearFrames[0], d.Frame, "sqck.a7 đặt hàng 2, o = 0 trước khi chờ d");
        }

        [Test]
        public void A_resting_piece_draws_its_atlas_frame_at_a_quarter_from_the_cell_box_with_the_file_offset()
        {
            int[] codes = { 0, 1, 2, 3, 4, 5, BattleBoardSpec.GoldCode, BattleBoardSpec.FireSwordCode };
            foreach (int code in codes)
            {
                Object.DestroyImmediate(_host);
                Open();
                var v = new PieceView(_host.transform, 0);
                v.Motion.Place(0, 0, code);
                v.Present(0);
                RawImage[] imgs = _host.GetComponentsInChildren<RawImage>();
                Assert.AreEqual(1, imgs.Length, "mã " + code);
                int sheet = BattleViewSpec.PieceSheet + PieceMotion.SheetOf(code);
                Assert.AreEqual(sheet, int.Parse(imgs[0].texture.name), "mã " + code);
                FxSheet fx = BattleArt.Load().Fx(sheet);
                FxPiece p = fx.Action(BattleBoardSpec.RowIdle).Steps[0][0];
                FxFrame f = fx.Frames[p.Frame];
                Assert.AreEqual(f.Width / BattleViewSpec.SheetDivisor * HudStageSpec.Scale, imgs[0].rectTransform.sizeDelta.x, 1e-3, "mã " + code);
                Assert.AreEqual(f.Height / BattleViewSpec.SheetDivisor * HudStageSpec.Scale, imgs[0].rectTransform.sizeDelta.y, 1e-3, "mã " + code);
                Vector3[] c = new Vector3[4];
                imgs[0].rectTransform.GetWorldCorners(c);
                Vector3 topLeft = ((RectTransform)_host.transform).InverseTransformPoint(c[1]);
                Assert.AreEqual(p.Dx / BattleViewSpec.SheetDivisor * HudStageSpec.Scale, topLeft.x, 1e-3, "mã " + code + ": ô (0, 0) có A − 21 = 0");
                Assert.AreEqual(-p.Dy / BattleViewSpec.SheetDivisor * HudStageSpec.Scale, topLeft.y, 1e-3, "mã " + code);
            }
        }

        [Test]
        public void Hud_piece_icon_fills_its_box_like_sqb_a5()
        {
            Assert.AreEqual(30f / 42 / 4, PieceIcon.Scale(30), 1e-6, "sqb.a(30, 42) / c = 30/42/4 (giả lập chessfx.py)");
            Image box = PieceIcon.Put(_host.transform, "Icon", 0, 0, 0, 30);
            RawImage img = box.GetComponentInChildren<RawImage>();
            Assert.IsNotNull(img);
            Assert.AreEqual(30 * HudStageSpec.Scale, img.rectTransform.sizeDelta.x, 1e-3);
        }
    }
}
