using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class NumberView
    {
        readonly RectTransform _root;
        readonly List<Image> _glyphs = new List<Image>();
        readonly string _sheet;
        readonly int _columns, _rows;
        string _text;
        int _row = -1;

        public NumberView(Transform parent, string name, string sheet = BattleViewSpec.Numbers, int columns = BattleNumberSpec.Columns, int rows = BattleNumberSpec.Rows)
        {
            _root = BattleUi.Node(parent, name);
            _sheet = sheet;
            _columns = columns;
            _rows = rows;
        }

        public RectTransform Root => _root;

        public void Show(string text, int row, float centerX, float top)
        {
            _root.gameObject.SetActive(true);
            if (text != _text || row != _row)
            {
                _text = text;
                _row = row;
                List<(int glyph, int x)> layout = BattleNumbers.Layout(text, 0);
                for (int i = 0; i < layout.Count; i++)
                {
                    if (i >= _glyphs.Count) _glyphs.Add(BattleUi.Sprite(_root, "Glyph", null, 0, 0, BattleNumberSpec.GlyphW, BattleNumberSpec.GlyphH));
                    Image g = _glyphs[i];
                    g.enabled = true;
                    g.sprite = BattleUi.Art != null ? BattleUi.Art.Cell(_sheet, _columns, _rows, layout[i].glyph, row) : null;
                    g.color = g.sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    BattleUi.At(g.rectTransform, layout[i].x, 0);
                }
                for (int i = layout.Count; i < _glyphs.Count; i++) _glyphs[i].enabled = false;
            }
            BattleUi.At(_root, centerX, top);
        }

        public void Hide() => _root.gameObject.SetActive(false);
    }
}
