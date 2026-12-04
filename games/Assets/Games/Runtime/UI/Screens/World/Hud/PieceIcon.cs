using Games.Core.Art;
using Games.Core.Battle.Presentation;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    // docs/app/hud-windows.md#mã-icon-cẩm-nang-comgisqb--commhnsqf
    static class PieceIcon
    {
        public static float Scale(float size) => size / BattleBoardSpec.Cell / BattleViewSpec.SheetDivisor;

        public static Image Put(Transform parent, string name, int piece, float x, float y, float size)
        {
            Image box = UiKit.Image(name, parent, new Color(1, 1, 1, 0), null);
            box.raycastTarget = false;
            HudUi.Put(box.rectTransform, x, y, size, size);
            BattleArt art = BattleArt.Load();
            int sheet = BattleViewSpec.PieceSheet + piece;
            FxSheet fx = art != null ? art.Fx(sheet) : null;
            Texture2D tex = art != null ? art.Picture(sheet) : null;
            FxAction a = fx?.Action(HudGuideSpec.Icon.ChessAction);
            if (a == null || tex == null) return box;
            var view = new FxView("Piece", box.rectTransform, fx, tex, 2 * Scale(size) * HudStageSpec.Scale);
            view.Show(a, a.StepAt(0), false);
            return box;
        }
    }
}
