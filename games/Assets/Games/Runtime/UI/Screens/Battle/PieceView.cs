using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class PieceView
    {
        public readonly PieceMotion Motion = new PieceMotion();
        readonly RectTransform _clip;
        readonly RectMask2D _mask;
        readonly Image _image;
        int _sheet = -2, _frame = -1;

        public PieceView(Transform parent, int index)
        {
            _clip = Bu.Node(parent, "Piece " + index);
            _mask = _clip.gameObject.AddComponent<RectMask2D>();
            _mask.enabled = false;
            _image = Bu.Sprite(_clip, "Image", null, 0, 0, BattleBoardSpec.Cell, BattleBoardSpec.Cell);
            _image.enabled = false;
        }

        public bool Free => Motion.Row == BattleBoardSpec.RowHidden && Motion.Delay == 0;

        public void Present(float alpha)
        {
            PieceDraw d = Motion.Draw(alpha);
            _image.enabled = d.Visible;
            if (!d.Visible)
            {
                _mask.enabled = false;
                return;
            }
            if (Motion.Sheet != _sheet || d.Frame != _frame)
            {
                _sheet = Motion.Sheet;
                _frame = d.Frame;
                _image.sprite = Bu.Art != null ? Bu.Art.Cell(BattleViewSpec.PiecePrefix + _sheet, BattleBoardSpec.SheetFrames, 1, _frame, 0) : null;
                _image.color = _image.sprite != null ? Color.white : HudColorSpec.MissingSprite;
            }
            (float top, float height) = PieceMotion.Span(d);
            float width = BattleBoardSpec.Cell * d.ScaleX;
            if (d.Clip >= 0)
            {
                _mask.enabled = true;
                Bu.Box(_clip, d.X - d.Clip / 2, d.Y - d.Clip / 2, d.Clip, d.Clip);
                Bu.Box(_image.rectTransform, d.Clip / 2 - BattleBoardSpec.Half, d.Clip / 2 - BattleBoardSpec.Half, BattleBoardSpec.Cell, BattleBoardSpec.Cell);
                return;
            }
            _mask.enabled = false;
            Bu.Box(_clip, d.X - width / 2, top, width, height);
            Bu.Box(_image.rectTransform, 0, 0, width, height);
        }
    }
}
