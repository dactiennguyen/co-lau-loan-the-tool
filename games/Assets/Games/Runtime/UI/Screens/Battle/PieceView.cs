using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    // docs/app/battle-screen.md#viên-cờ-commhsqck
    sealed class PieceView
    {
        public readonly PieceMotion Motion = new PieceMotion();
        readonly RectTransform _clip, _scale;
        readonly RectMask2D _mask;
        readonly SheetView[] _sheets = new SheetView[BattleViewSpec.PieceSheets];
        SheetView _shown;

        public PieceView(Transform parent, int index)
        {
            _clip = BattleUi.Node(parent, "Piece " + index);
            _mask = _clip.gameObject.AddComponent<RectMask2D>();
            _mask.enabled = false;
            _scale = BattleUi.Node(_clip, "Scale");
        }

        public bool Free => Motion.Row == BattleBoardSpec.RowHidden && Motion.Delay == 0;

        SheetView Sheet(int i)
        {
            if (i < 0 || i >= _sheets.Length) return null;
            return _sheets[i] ??= new SheetView(_scale, "Sheet " + i, BattleViewSpec.PieceSheet + i, BattleViewSpec.SheetDivisor);
        }

        public void Present(float alpha)
        {
            PieceDraw d = Motion.Draw(alpha);
            SheetView view = d.Visible ? Sheet(Motion.Sheet) : null;
            if (_shown != null && _shown != view) _shown.Hide();
            _shown = view;
            if (view == null)
            {
                _mask.enabled = false;
                return;
            }
            float box = d.Clip >= 0 ? d.Clip : BattleBoardSpec.Cell;
            _mask.enabled = d.Clip >= 0;
            BattleUi.Box(_clip, d.X - box / 2, d.Y - box / 2, box, box);
            BattleUi.At(_scale, box / 2, d.PivotY - d.Y + box / 2 + d.Shift);
            _scale.localScale = new Vector3(d.ScaleX, d.ScaleY, 1);
            view.Show(d.Action, d.Frame, 0, d.Y - d.PivotY);
        }
    }
}
