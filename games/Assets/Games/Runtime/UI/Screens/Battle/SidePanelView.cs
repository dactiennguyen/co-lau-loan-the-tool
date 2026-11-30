using System;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using L = Games.Core.Specs.BattleLayoutSpec.Side;

namespace Games.UI.Screens
{
    sealed class SidePanelView
    {
        readonly Image _hp, _mana, _power;
        readonly Text _name, _level;
        readonly int _x, _y;
        float _hpShown = -1, _manaShown = -1, _powerShown = -1;
        float _hpTarget, _manaTarget, _powerTarget;

        public readonly bool Right;

        public SidePanelView(Transform parent, int x, int y, bool right, Fighter f)
        {
            _x = x;
            _y = y;
            Right = right;
            RectTransform root = Bu.Node(parent, right ? "Opponent Panel" : "Player Panel");
            RectTransform back = Bu.Node(root, "Back", x, y, L.Width, 0);
            int c = BattleViewSpec.Open.TallPanel ? 0 : L.ShortShift;
            string key = BattleViewSpec.Open.TallPanel ? BattleViewSpec.Side.PanelTall : BattleViewSpec.Side.PanelShort;
            int panelH = BattleViewSpec.Open.TallPanel ? L.PanelHeightTall : L.PanelHeightShort;
            Bu.Nine(back, "Panel", key, BattleViewSpec.Open.PanelSlice, 0, L.PanelTop, L.Width, panelH);
            if (right) back.localScale = new Vector3(-1, 1, 1);
            if (right) back.pivot = new Vector2(0.5f, 1);
            if (right) Bu.At(back, x + L.FlipCenter, y);
            Bu.Nine(root, "Trough", BattleViewSpec.Side.Trough, L.TroughH / 2f, x + L.TroughX, y + c + L.TroughY, L.TroughW, L.TroughH);
            _hp = Bu.Img(root, "Hp", BattleViewSpec.Side.HpFill, x + L.HpX, y + c + L.HpY, L.HpW, L.HpH);
            _mana = Bar(root, "Mana", BattleViewSpec.Side.ManaTrough, BattleViewSpec.Side.ManaFill, y + c + BattleViewSpec.Open.ManaRowY);
            _power = Bar(root, "Power", BattleViewSpec.Side.PowerTrough, BattleViewSpec.Side.PowerFill, y + c + BattleViewSpec.Open.PowerRowY);
            float badgeX = x + (right ? L.BadgeRightX : L.BadgeLeftX);
            Image badge = Bu.Img(root, "Badge", BattleViewSpec.Side.Badge, badgeX - L.BadgeW / 2f, y + L.LineY - L.BadgeH / 2f, L.BadgeW, L.BadgeH);
            _level = Bu.Txt(root, "Level", f.Level.ToString(), BattleViewSpec.Side.LevelFont, Color.white, TextAnchor.MiddleCenter,
                badgeX - L.BadgeW / 2f, y + L.LineY - L.BadgeH / 2f, L.BadgeW, L.BadgeH, Bu.Title);
            string name = badge.sprite != null || f.Level < 1 ? f.Name : BattleViewSpec.Side.LevelPrefix + f.Level + " " + f.Name;
            _name = Bu.Txt(root, "Name", name, BattleViewSpec.Side.NameFont, Color.white, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft,
                x + (right ? L.NameRightX : L.NameLeftX), y + L.LineY - L.BadgeH / 2f, L.NameW, L.BadgeH, Bu.Heading);
            _name.horizontalOverflow = HorizontalWrapMode.Wrap;
            _name.verticalOverflow = VerticalWrapMode.Truncate;
            Set(f, true);
        }

        Image Bar(Transform root, string name, string trough, string fill, float y)
        {
            Bu.Img(root, name + " Trough", trough, _x + L.TroughX, y, L.BarW, L.BarH);
            return Bu.Img(root, name, fill, _x + L.TroughX + L.FillInset, y + L.FillInset, L.FillW, L.FillH);
        }

        public (float x, float y) HpBar => (_x + L.HpX + L.HpW / 2f, _y + L.HpY + L.HpH / 2f);
        public (float x, float y) ManaBar => (_x + L.TroughX + L.BarW / 2f, _y + BattleViewSpec.Open.ManaRowY + L.BarH / 2f);
        public (float x, float y) PowerBar => (_x + L.TroughX + L.BarW / 2f, _y + BattleViewSpec.Open.PowerRowY + L.BarH / 2f);
        public (float x, float y) Badge => (_x + (Right ? L.BadgeRightX : L.BadgeLeftX), _y + L.LineY);

        public void Set(Fighter f, bool instant = false)
        {
            _hpTarget = Ratio(f.Hp, f.HpMax);
            _manaTarget = Ratio(f.Mana, f.ManaMax);
            _powerTarget = Ratio(f.Power, f.PowerMax);
            _level.text = f.Level.ToString();
            if (instant || _hpShown < 0)
            {
                _hpShown = _hpTarget;
                _manaShown = _manaTarget;
                _powerShown = _powerTarget;
            }
            Present();
        }

        static float Ratio(int v, int max) => max <= 0 ? 0 : Mathf.Clamp01(v / (float)max);

        public void Step()
        {
            _hpShown = Toward(_hpShown, _hpTarget);
            _manaShown = Toward(_manaShown, _manaTarget);
            _powerShown = Toward(_powerShown, _powerTarget);
        }

        static float Toward(float a, float b)
        {
            float d = b - a;
            if (Math.Abs(d) < 0.005f) return b;
            return a + d * BattleViewSpec.Open.BarRate;
        }

        public void Present()
        {
            _hp.rectTransform.sizeDelta = new Vector2(L.HpW * _hpShown, L.HpH) * Bu.S;
            _mana.rectTransform.sizeDelta = new Vector2(L.FillW * _manaShown, L.FillH) * Bu.S;
            _power.rectTransform.sizeDelta = new Vector2(L.FillW * _powerShown, L.FillH) * Bu.S;
        }
    }
}
