using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed class SheetView
    {
        readonly FxView _view;
        readonly int _divisor;

        public SheetView(Transform parent, string name, int sheet, int divisor)
        {
            _divisor = divisor;
            BattleArt art = BattleArt.Load();
            Sheet = art != null ? art.Fx(sheet) : null;
            _view = new FxView(name, parent, Sheet, art != null ? art.Picture(sheet) : null, 2 * HudStageSpec.Scale / divisor);
        }

        public FxSheet Sheet { get; }
        public RectTransform Root => _view.Root;
        public bool Valid => Sheet != null;

        public static (float x, float y) Origin(FxAction a, int anchor, float x, float y, int divisor)
        {
            int w = a.Width / divisor, h = a.Height / divisor;
            if ((anchor & FxAction.HCenter) != 0) x -= w >> 1;
            else if ((anchor & FxAction.Right) != 0) x -= w;
            if ((anchor & FxAction.VCenter) != 0) y -= h >> 1;
            else if ((anchor & FxAction.Bottom) != 0) y -= h;
            return (x, y);
        }

        public FxAction Action(int id) => Sheet?.Action(id);

        public void Show(int action, int step, float x, float y, bool flip = false, int anchor = -1)
        {
            FxAction a = Sheet?.Action(action);
            if (a == null || step < 0)
            {
                Hide();
                return;
            }
            _view.Root.gameObject.SetActive(true);
            (float ox, float oy) = Origin(a, anchor >= 0 ? anchor : a.Anchor, x, y, _divisor);
            _view.Root.anchoredPosition = new Vector2(ox, -oy) * HudStageSpec.Scale;
            _view.Show(a, step, flip);
        }

        public void ShowTick(int action, long tick, float x, float y, bool flip = false, int anchor = -1)
        {
            FxAction a = Sheet?.Action(action);
            Show(action, a != null ? a.StepAt(tick) : -1, x, y, flip, anchor);
        }

        public void Hide() => _view.Root.gameObject.SetActive(false);
    }
}
