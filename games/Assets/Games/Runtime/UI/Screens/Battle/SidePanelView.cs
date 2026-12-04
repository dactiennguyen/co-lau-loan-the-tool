using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using L = Games.Core.Specs.BattleLayoutSpec.Side;
using P = Games.UI.Specs.BattleViewSpec.Portrait;

namespace Games.UI.Screens
{
    sealed class SidePanelView
    {
        readonly RectTransform _root;
        readonly Image _hpUnder, _hp, _mana, _power, _manaTrough, _powerTrough;
        readonly Text _name, _level, _hpText;
        readonly BarMotion _hpBar = new BarMotion(), _manaBar = new BarMotion(), _powerBar = new BarMotion();
        readonly PowerBlink _blink = new PowerBlink();
        bool _powerFull, _timeBar;
        int _time = BattleBarSpec.TimeMin;
        int _x, _y;
        readonly bool _portrait;
        readonly int _shift;
        (int x, int y, int w, int h) _manaFill, _powerFill;
        int _hpNow, _manaNow, _powerNow, _hpMax, _manaMax, _hpBonus, _textHp, _textMax;

        public readonly bool Right;

        public SidePanelView(Transform parent, int x, int y, bool right, Fighter f, bool portrait = false)
        {
            Right = right;
            _portrait = portrait;
            _shift = portrait ? P.RowShift : 0;
            _root = Bu.Node(parent, right ? "Opponent Panel" : "Player Panel");
            RectTransform back = Bu.Node(_root, "Back", 0, 0, L.Width, 0);
            if (right)
            {
                back.pivot = new Vector2(0.5f, 1);
                back.localScale = new Vector3(-1, 1, 1);
                Bu.At(back, L.FlipCenter, 0);
            }
            Nine(back, "Panel", portrait ? BattleViewSpec.Side.PanelShort : BattleViewSpec.Side.PanelTall, BattleViewSpec.Side.PanelSlice, 0, L.PanelTop, L.Width,
                portrait ? P.PanelHeight : L.PanelHeight);
            Bu.Nine(back, "Trough", BattleViewSpec.Side.Trough, L.TroughH / 2f, L.TroughX, L.TroughY + _shift, L.TroughW, L.TroughH);
            _hpUnder = Nine(back, "Hp Under", BattleViewSpec.Side.HpFill, BattleViewSpec.Side.HpSlice, L.HpX, L.HpY + _shift, L.HpW, L.HpH);
            _hp = Nine(back, "Hp", BattleViewSpec.Side.HpFill, BattleViewSpec.Side.HpSlice, L.HpX, L.HpY + _shift, L.HpW, L.HpH);
            if (portrait)
            {
                RectTransform bars = Bu.Node(parent, right ? "Opponent Bars" : "Player Bars");
                _manaTrough = Bu.Img(bars, "Mana Trough", P.ManaTrough, 0, 0);
                _mana = Vertical(bars, "Mana", P.ManaFill);
                _powerTrough = Bu.Img(bars, "Power Trough", P.PowerTrough, 0, 0);
                _power = Vertical(bars, "Power", P.PowerFill);
            }
            else
            {
                _mana = Bar(back, "Mana", BattleViewSpec.Side.ManaTrough, BattleViewSpec.Side.ManaFill, L.ManaY).fill;
                (_powerTrough, _power) = Bar(back, "Power", BattleViewSpec.Side.PowerTrough, BattleViewSpec.Side.PowerFill, L.PowerY);
            }
            float badgeX = right ? L.BadgeRightX : L.BadgeLeftX;
            Image badge = Bu.Img(_root, "Badge", BattleViewSpec.Side.Badge, badgeX - L.BadgeW / 2f, L.LineY - L.BadgeH / 2f, L.BadgeW, L.BadgeH);
            _level = Bu.Txt(_root, "Level", f.Level.ToString(), BattleViewSpec.Side.LevelFont, Color.white, TextAnchor.MiddleCenter,
                badgeX - L.BadgeW / 2f, L.LineY - L.BadgeH / 2f, L.BadgeW, L.BadgeH, Bu.Title, HudFontSpec.Outline);
            string name = badge.sprite != null || f.Level < 1 ? f.Name : BattleViewSpec.Side.LevelPrefix + f.Level + " " + f.Name;
            _name = Bu.Txt(_root, "Name", name, BattleViewSpec.Side.NameFont, Color.white, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft,
                right ? L.NameRightX : L.NameLeftX, L.LineY - L.BadgeH / 2f, L.NameW, L.BadgeH, Bu.Heading, HudFontSpec.Outline);
            if (portrait)
            {
                _name.color = UiColor.Of(P.NameInk);
                foreach (Shadow sh in _name.GetComponents<Shadow>()) sh.effectColor = UiColor.Of(P.NameOutline);
            }
            _name.horizontalOverflow = HorizontalWrapMode.Wrap;
            _name.verticalOverflow = VerticalWrapMode.Truncate;
            _hpText = Bu.Txt(_root, "Hp Text", "", BattleViewSpec.Side.NameFont, Color.white, TextAnchor.MiddleCenter,
                L.HpTextX - L.HpTextW / 2f, L.HpTextMid + _shift - L.HpTextH / 2f, L.HpTextW, L.HpTextH, Bu.Heading, HudFontSpec.Outline);
            _hpText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _hpBar.Start(0, f.Hp, f.HpMax);
            _manaBar.Start(0, f.Mana, f.ManaMax);
            _powerBar.Start(0, f.Power, f.PowerMax);
            Remember(f);
            Move(x, y);
            Present();
        }

        static readonly Dictionary<string, Sprite> _sliced = new Dictionary<string, Sprite>();

        static Sprite Sliced(string key, Vector4 border)
        {
            Sprite src = Bu.Art != null ? Bu.Art.Get(key) : null;
            if (src == null) return null;
            string id = key + "|" + border;
            if (_sliced.TryGetValue(id, out Sprite s) && s != null && s.texture == src.texture) return s;
            s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect, border * Bu.Art.Density(key));
            _sliced[id] = s;
            return s;
        }

        static Image Nine(Transform parent, string name, string key, Vector4 border, float x, float y, float w, float h)
        {
            Image img = Bu.Img(parent, name, key, x, y, w, h);
            Sprite s = Sliced(key, border);
            if (s == null) return img;
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Bu.Art.Density(key) / Bu.S;
            return img;
        }

        static void Layer(Image img, int layer, int width)
        {
            string key = BattleViewSpec.Side.HpFills[layer];
            Sprite s = Sliced(key, BattleViewSpec.Side.HpSlice);
            if (s != null && img.sprite != s)
            {
                img.sprite = s;
                img.pixelsPerUnitMultiplier = Bu.Art.Density(key) / Bu.S;
            }
            img.rectTransform.sizeDelta = new Vector2(width, L.HpH) * Bu.S;
            img.enabled = true;
        }

        static (Image trough, Image fill) Bar(Transform back, string name, string trough, string fill, float y)
        {
            Image t = Bu.Img(back, name + " Trough", trough, L.TroughX, y, L.BarW, L.BarH);
            Image img = Bu.Img(back, name, fill, L.TroughX + L.FillInset, y + L.FillInset, L.FillW, L.FillH);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            return (t, img);
        }

        static Image Vertical(Transform parent, string name, string key)
        {
            Image img = Bu.Img(parent, name, key, 0, 0);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Vertical;
            img.fillOrigin = (int)Image.OriginVertical.Bottom;
            return img;
        }

        // docs/remake/portrait-mode.md#trận-đánh
        public void PlaceBars((int x, int y, int w, int h) mana, (int x, int y, int w, int h) power)
        {
            if (!_portrait) return;
            _manaFill = BattlePortrait.Fill(mana);
            _powerFill = BattlePortrait.Fill(power);
            Bu.Box(_manaTrough.rectTransform, mana.x, mana.y, mana.w, mana.h);
            Bu.Box(_powerTrough.rectTransform, power.x, power.y, power.w, power.h);
            Bu.Box(_mana.rectTransform, _manaFill.x, _manaFill.y, _manaFill.w, _manaFill.h);
            Bu.Box(_power.rectTransform, _powerFill.x, _powerFill.y, _powerFill.w, _powerFill.h);
            Present();
        }

        // docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ: trận tính giờ, hàng nộ của bên quái thành thanh thời gian tới đòn kế.
        // Khung dọc (bhud_time_*_v) chưa làm: màn dọc giữ hàng nộ.
        public void UseTimeBar()
        {
            if (_portrait) return;
            _timeBar = true;
            Swap(_powerTrough, BattleViewSpec.Side.TimeTrough);
            Swap(_power, BattleViewSpec.Side.TimeFill);
            Present();
        }

        static void Swap(Image img, string key)
        {
            Sprite s = Bu.Art != null ? Bu.Art.Get(key) : null;
            if (s != null) img.sprite = s;
        }

        public void SetTime(int width) => _time = width;

        internal bool TimeBar => _timeBar;
        internal int Time => _time;

        public void Move(int x, int y)
        {
            _x = x;
            _y = y;
            Bu.At(_root, x, y);
        }

        public (int x, int y) HpEdge => HitSpark.Edge(_x + L.HpX, _y + L.HpY + _shift, L.HpW, L.HpH, Right, _hpNow, _hpMax);
        public (int x, int y) ManaEdge => _portrait
            ? HitSpark.Edge(_manaFill.x, _manaFill.y, _manaFill.w, _manaFill.h, Right, _manaNow, _manaMax)
            : HitSpark.Edge(_x + L.TroughX + L.FillInset, _y + L.ManaY + L.FillInset, L.FillW, L.FillH, Right, _manaNow, _manaMax);

        public GemTarget HpTarget => GemTarget.Bar(_x + L.HpX, _y + L.HpY + _shift, L.HpW, L.HpH);
        public GemTarget ManaTarget => _portrait
            ? GemTarget.Bar(_manaFill.x, _manaFill.y, _manaFill.w, _manaFill.h)
            : GemTarget.Bar(_x + L.TroughX + L.FillInset, _y + L.ManaY + L.FillInset, L.FillW, L.FillH);
        public GemTarget PowerTarget => _portrait
            ? GemTarget.Bar(_powerFill.x, _powerFill.y, _powerFill.w, _powerFill.h)
            : GemTarget.Bar(_x + L.TroughX + L.FillInset, _y + L.PowerY + L.FillInset, L.FillW, L.FillH);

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
            _hpBonus = f.HpBonus;
            _powerFull = PowerBlink.Full(f.Power, f.PowerMax);
        }

        public bool Moving => _hpBar.Moving || _manaBar.Moving || _powerBar.Moving;

        internal (int hp, int mana, int power) Shown => (_hpBar.Shown, _manaBar.Shown, _powerBar.Shown);

        internal bool PowerHidden => _blink.Hidden;

        // docs/app/battle-screen.md#nộ-đầy-thanh-nộ-chớp
        public void Blink() => _blink.Step(_timeBar ? BlowBar.Full(_time) : _powerFull);

        public void Step()
        {
            _hpBar.Tick();
            _manaBar.Tick();
            _powerBar.Tick();
        }

        public void Present()
        {
            var layers = BattleGeometry.HpLayers(_hpBonus, BattleGeometry.HpWidth(_hpBar.Shown, _hpBar.Max));
            _hpUnder.enabled = _hp.enabled = false;
            for (int i = 0; i < layers.Length; i++) Layer(i < layers.Length - 1 ? _hpUnder : _hp, layers[i].layer, layers[i].width);
            if (_portrait)
            {
                int fillH = Mathf.Max(1, _manaFill.h);
                _mana.fillAmount = BattlePortrait.Drawn(BattlePortrait.ManaPixels(_manaBar.Shown, _manaBar.Max), fillH) / (float)fillH;
                _power.fillAmount = BattlePortrait.Drawn(BattlePortrait.PowerPixels(BattlePortrait.PowerPoints(_powerBar.Shown, _powerBar.Max)), fillH) / (float)fillH;
            }
            else
            {
                _mana.fillAmount = _manaBar.Width(L.FillW) / (float)L.FillW;
                _power.fillAmount = _timeBar ? _time / (float)BattleBarSpec.TimeFull : _powerBar.Width(L.FillW) / (float)L.FillW;
            }
            _power.enabled = !_blink.Hidden;
            if (_hpBar.Shown != _textHp || _hpMax != _textMax || _hpText.text.Length == 0)
            {
                _textHp = _hpBar.Shown;
                _textMax = _hpMax;
                _hpText.text = BattleGeometry.HpText(_textHp, _textMax);
            }
        }

        internal string HpText => _hpText.text;
    }
}
