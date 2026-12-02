using Games.Core.Battle;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using L = Games.Core.Specs.BattleLayoutSpec.Side;

namespace Games.UI.Screens
{
    sealed class SidePanelView
    {
        readonly RectTransform _root;
        readonly Image _hp, _mana, _power;
        readonly Text _name, _level;
        readonly BarMotion _hpBar = new BarMotion(), _manaBar = new BarMotion(), _powerBar = new BarMotion();
        int _x, _y;
        int _hpNow, _manaNow, _powerNow, _hpMax, _manaMax;

        public readonly bool Right;

        public SidePanelView(Transform parent, int x, int y, bool right, Fighter f)
        {
            Right = right;
            _root = Bu.Node(parent, right ? "Opponent Panel" : "Player Panel");
            RectTransform back = Bu.Node(_root, "Back", 0, 0, L.Width, 0);
            if (right)
            {
                back.pivot = new Vector2(0.5f, 1);
                back.localScale = new Vector3(-1, 1, 1);
                Bu.At(back, L.FlipCenter, 0);
            }
            Nine(back, "Panel", BattleViewSpec.Side.PanelTall, BattleViewSpec.Side.PanelSlice, 0, L.PanelTop, L.Width, L.PanelHeight);
            Bu.Nine(back, "Trough", BattleViewSpec.Side.Trough, L.TroughH / 2f, L.TroughX, L.TroughY, L.TroughW, L.TroughH);
            _hp = Bu.Img(back, "Hp", BattleViewSpec.Side.HpFill, L.HpX, L.HpY, L.HpW, L.HpH);
            _mana = Bar(back, "Mana", BattleViewSpec.Side.ManaTrough, BattleViewSpec.Side.ManaFill, L.ManaY);
            _power = Bar(back, "Power", BattleViewSpec.Side.PowerTrough, BattleViewSpec.Side.PowerFill, L.PowerY);
            float badgeX = right ? L.BadgeRightX : L.BadgeLeftX;
            Image badge = Bu.Img(_root, "Badge", BattleViewSpec.Side.Badge, badgeX - L.BadgeW / 2f, L.LineY - L.BadgeH / 2f, L.BadgeW, L.BadgeH);
            _level = Bu.Txt(_root, "Level", f.Level.ToString(), BattleViewSpec.Side.LevelFont, Color.white, TextAnchor.MiddleCenter,
                badgeX - L.BadgeW / 2f, L.LineY - L.BadgeH / 2f, L.BadgeW, L.BadgeH, Bu.Title, HudFontSpec.Outline);
            string name = badge.sprite != null || f.Level < 1 ? f.Name : BattleViewSpec.Side.LevelPrefix + f.Level + " " + f.Name;
            _name = Bu.Txt(_root, "Name", name, BattleViewSpec.Side.NameFont, Color.white, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft,
                right ? L.NameRightX : L.NameLeftX, L.LineY - L.BadgeH / 2f, L.NameW, L.BadgeH, Bu.Heading, HudFontSpec.Outline);
            _name.horizontalOverflow = HorizontalWrapMode.Wrap;
            _name.verticalOverflow = VerticalWrapMode.Truncate;
            _hpBar.Start(0, f.Hp, f.HpMax);
            _manaBar.Start(0, f.Mana, f.ManaMax);
            _powerBar.Start(0, f.Power, f.PowerMax);
            Remember(f);
            Move(x, y);
            Present();
        }

        static Sprite _panel;

        static Image Nine(Transform parent, string name, string key, Vector4 border, float x, float y, float w, float h)
        {
            Image img = Bu.Img(parent, name, key, x, y, w, h);
            Sprite src = Bu.Art != null ? Bu.Art.Get(key) : null;
            if (src == null) return img;
            float d = Bu.Art.Density(key);
            if (_panel == null || _panel.texture != src.texture)
                _panel = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect, border * d);
            img.sprite = _panel;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = d / Bu.S;
            return img;
        }

        static Image Bar(Transform back, string name, string trough, string fill, float y)
        {
            Bu.Img(back, name + " Trough", trough, L.TroughX, y, L.BarW, L.BarH);
            Image img = Bu.Img(back, name, fill, L.TroughX + L.FillInset, y + L.FillInset, L.FillW, L.FillH);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            return img;
        }

        public void Move(int x, int y)
        {
            _x = x;
            _y = y;
            Bu.At(_root, x, y);
        }

        public (int x, int y) HpEdge => HitSpark.Edge(_x + L.HpX, _y + L.HpY, L.HpW, L.HpH, Right, _hpNow, _hpMax);
        public (int x, int y) ManaEdge => HitSpark.Edge(_x + L.TroughX + L.FillInset, _y + L.ManaY + L.FillInset, L.FillW, L.FillH, Right, _manaNow, _manaMax);

        public GemTarget HpTarget => GemTarget.Bar(_x + L.HpX, _y + L.HpY, L.HpW, L.HpH);
        public GemTarget ManaTarget => GemTarget.Bar(_x + L.TroughX + L.FillInset, _y + L.ManaY + L.FillInset, L.FillW, L.FillH);
        public GemTarget PowerTarget => GemTarget.Bar(_x + L.TroughX + L.FillInset, _y + L.PowerY + L.FillInset, L.FillW, L.FillH);

        public void Set(Fighter f, bool instant = false)
        {
            _level.text = f.Level.ToString();
            _hpBar.Start(instant ? f.Hp : _hpNow, f.Hp, f.HpMax);
            _manaBar.Start(instant ? f.Mana : _manaNow, f.Mana, f.ManaMax);
            _powerBar.Start(instant ? f.Power : _powerNow, f.Power, f.PowerMax);
            Remember(f);
            Present();
        }

        void Remember(Fighter f)
        {
            _hpNow = f.Hp;
            _manaNow = f.Mana;
            _powerNow = f.Power;
            _hpMax = f.HpMax;
            _manaMax = f.ManaMax;
        }

        public bool Moving => _hpBar.Moving || _manaBar.Moving || _powerBar.Moving;

        internal (int hp, int mana, int power) Shown => (_hpBar.Shown, _manaBar.Shown, _powerBar.Shown);

        public void Step()
        {
            _hpBar.Tick();
            _manaBar.Tick();
            _powerBar.Tick();
        }

        public void Present()
        {
            int hp = BattleGeometry.HpWidth(_hpBar.Shown, _hpBar.Max);
            _hp.rectTransform.sizeDelta = new Vector2(hp, L.HpH) * Bu.S;
            _mana.fillAmount = _manaBar.Width(L.FillW) / (float)L.FillW;
            _power.fillAmount = _powerBar.Width(L.FillW) / (float)L.FillW;
        }
    }
}
