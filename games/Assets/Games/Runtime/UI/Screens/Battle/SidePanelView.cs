using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using SideLayout = Games.Core.Battle.Presentation.BattleLayoutSpec.Side;
using PortraitView = Games.UI.Specs.BattleViewSpec.Portrait;

namespace Games.UI.Screens
{
    sealed class SidePanelView
    {
        readonly RectTransform _root;
        readonly Image _panel, _trough, _hpUnder, _hp;
        // Hàng nội lực / nộ trong khung (màn ngang, màn dọc khi bàn quá rộng) và thanh dọc hai bên bàn (màn dọc).
        readonly Image _rowMana, _rowManaTrough, _rowPower, _rowPowerTrough;
        readonly Image _colMana, _colManaTrough, _colPower, _colPowerTrough;
        readonly RectTransform _cols;
        readonly Text _name, _level, _hpText;
        readonly BarMotion _hpBar = new BarMotion(), _manaBar = new BarMotion(), _powerBar = new BarMotion();
        readonly PowerBlink _blink = new PowerBlink();
        bool _powerFull, _timed;
        int _time = BattleBarSpec.TimeMin;
        int _x, _y;
        readonly bool _portrait;
        bool _vertical;
        int _shift;
        (int x, int y, int w, int h) _manaFill, _powerFill;
        int _hpNow, _manaNow, _powerNow, _hpMax, _manaMax, _hpBonus, _textHp, _textMax;

        public readonly bool Right;

        /// <summary>Icon hệ trước tên (docs/app/battle-screen.md#icon-hệ-trước-tên-remake); null khi bên này không có hệ hay thiếu ảnh.</summary>
        internal Image ElementIcon { get; }

        internal Text NameText => _name;

        public SidePanelView(Transform parent, int x, int y, bool right, Fighter f, bool portrait = false, bool showLevel = true)
        {
            Right = right;
            _portrait = portrait;
            _root = UiKit.Node(parent, right ? "Opponent Panel" : "Player Panel");
            RectTransform back = UiKit.Node(_root, "Back", 0, 0, SideLayout.Width, 0);
            if (right)
            {
                back.pivot = new Vector2(0.5f, 1);
                back.localScale = new Vector3(-1, 1, 1);
                UiKit.At(back, SideLayout.FlipCenter, 0);
            }
            _panel = Nine(back, "Panel", BattleViewSpec.Side.PanelTall, BattleViewSpec.Side.PanelSlice, 0, SideLayout.PanelTop, SideLayout.Width, SideLayout.PanelHeight);
            _trough = UiKit.Nine(back, "Trough", UiArt.Battle, BattleViewSpec.Side.Trough, SideLayout.TroughH / 2f, SideLayout.TroughX, SideLayout.TroughY, SideLayout.TroughW, SideLayout.TroughH);
            _hpUnder = Nine(back, "Hp Under", BattleViewSpec.Side.HpFill, BattleViewSpec.Side.HpSlice, SideLayout.HpX, SideLayout.HpY, SideLayout.HpW, SideLayout.HpH);
            _hp = Nine(back, "Hp", BattleViewSpec.Side.HpFill, BattleViewSpec.Side.HpSlice, SideLayout.HpX, SideLayout.HpY, SideLayout.HpW, SideLayout.HpH);
            (_rowManaTrough, _rowMana) = Bar(back, "Mana", BattleViewSpec.Side.ManaTrough, BattleViewSpec.Side.ManaFill, SideLayout.ManaY);
            (_rowPowerTrough, _rowPower) = Bar(back, "Power", BattleViewSpec.Side.PowerTrough, BattleViewSpec.Side.PowerFill, SideLayout.PowerY);
            if (portrait)
            {
                _cols = UiKit.Node(parent, right ? "Opponent Bars" : "Player Bars");
                _colManaTrough = UiKit.Img(_cols, "Mana Trough", UiArt.Battle, PortraitView.ManaTrough, 0, 0);
                _colMana = Vertical(_cols, "Mana", PortraitView.ManaFill);
                _colPowerTrough = UiKit.Img(_cols, "Power Trough", UiArt.Battle, PortraitView.PowerTrough, 0, 0);
                _colPower = Vertical(_cols, "Power", PortraitView.PowerFill);
            }
            float badgeX = right ? SideLayout.BadgeRightX : SideLayout.BadgeLeftX;
            Image badge = UiKit.Img(_root, "Badge", UiArt.Battle, BattleViewSpec.Side.Badge, badgeX - SideLayout.BadgeW / 2f, SideLayout.LineY - SideLayout.BadgeH / 2f, SideLayout.BadgeW, SideLayout.BadgeH);
            _level = UiKit.Txt(_root, "Level", f.Level.ToString(), TextStyle.Heading(BattleViewSpec.Side.LevelFont, Color.white, TextAnchor.MiddleCenter).WithFont(UiArt.Title).Outlined(HudFontSpec.Outline),
                badgeX - SideLayout.BadgeW / 2f, SideLayout.LineY - SideLayout.BadgeH / 2f, SideLayout.BadgeW, SideLayout.BadgeH);
            badge.enabled = _level.enabled = showLevel;
            string name = badge.sprite != null || f.Level < 1 || !showLevel ? f.Name : BattleViewSpec.Side.LevelPrefix + f.Level + " " + f.Name;
            int cell = SideNameLayout.ElementIcon(f.Element);
            Sprite elementSprite = cell >= 0 && cell < HudCommonSpec.ElementCells && HudArt.Current != null
                ? HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, cell) : null;
            bool icon = elementSprite != null;
            if (icon)
                ElementIcon = UiKit.SpriteImg(_root, "Element", elementSprite, SideNameLayout.IconX(right), SideNameLayout.IconY,
                    SideLayout.ElementIconSize, SideLayout.ElementIconSize);
            _name = UiKit.Txt(_root, "Name", name, TextStyle.Heading(BattleViewSpec.Side.NameFont, Color.white, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft).WithFont(UiArt.Heading).Outlined(HudFontSpec.Outline),
                SideNameLayout.NameX(right, icon), SideLayout.LineY - SideLayout.BadgeH / 2f, SideNameLayout.NameWidth(icon), SideLayout.BadgeH);
            if (portrait)
            {
                _name.color = UiColor.Of(PortraitView.NameInk);
                foreach (Shadow sh in _name.GetComponents<Shadow>()) sh.effectColor = UiColor.Of(PortraitView.NameOutline);
            }
            _name.horizontalOverflow = HorizontalWrapMode.Wrap;
            _name.verticalOverflow = VerticalWrapMode.Truncate;
            _hpText = UiKit.Txt(_root, "Hp Text", "", TextStyle.Heading(BattleViewSpec.Side.NameFont, Color.white, TextAnchor.MiddleCenter).WithFont(UiArt.Heading).Outlined(HudFontSpec.Outline),
                SideLayout.HpTextX - SideLayout.HpTextW / 2f, SideLayout.HpTextMid - SideLayout.HpTextH / 2f, SideLayout.HpTextW, SideLayout.HpTextH);
            _hpText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UseColumns(portrait);
            _hpBar.Start(0, f.Hp, f.HpMax);
            _manaBar.Start(0, f.Mana, f.ManaMax);
            _powerBar.Start(0, f.Power, f.PowerMax);
            Remember(f, f.Hp);
            Move(x, y);
            Present();
        }

        // Khoá (ảnh, viền) không ghép chuỗi: không tạo rác mỗi lần lấy.
        static readonly Dictionary<(string key, Vector4 border), Sprite> _sliced = new Dictionary<(string, Vector4), Sprite>();

        static Sprite Sliced(string key, Vector4 border)
        {
            Sprite src = BattleArt.Load() != null ? BattleArt.Load().Get(key) : null;
            if (src == null) return null;
            var id = (key, border);
            if (_sliced.TryGetValue(id, out Sprite s) && s != null && s.texture == src.texture) return s;
            s = Sprite.Create(src.texture, src.rect, new Vector2(0.5f, 0.5f), src.pixelsPerUnit, 0, SpriteMeshType.FullRect, border * BattleArt.Load().Density(key));
            _sliced[id] = s;
            return s;
        }

        static Image Nine(Transform parent, string name, string key, Vector4 border, float x, float y, float w, float h)
        {
            Image img = UiKit.Img(parent, name, UiArt.Battle, key, x, y, w, h);
            Skin(img, key, border);
            return img;
        }

        static void Skin(Image img, string key, Vector4 border)
        {
            Sprite s = Sliced(key, border);
            if (s == null) return;
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = BattleArt.Load().Density(key) / HudStageSpec.Scale;
        }

        static void Layer(Image img, int layer, int width)
        {
            string key = BattleViewSpec.Side.HpFills[layer];
            Sprite s = Sliced(key, BattleViewSpec.Side.HpSlice);
            if (s != null && img.sprite != s)
            {
                img.sprite = s;
                img.pixelsPerUnitMultiplier = BattleArt.Load().Density(key) / HudStageSpec.Scale;
            }
            img.rectTransform.sizeDelta = new Vector2(width, SideLayout.HpH) * HudStageSpec.Scale;
            if (!img.enabled) img.enabled = true;
        }

        static (Image trough, Image fill) Bar(Transform back, string name, string trough, string fill, float y)
        {
            Image t = UiKit.Img(back, name + " Trough", UiArt.Battle, trough, SideLayout.TroughX, y, SideLayout.BarW, SideLayout.BarH);
            Image img = UiKit.Img(back, name, UiArt.Battle, fill, SideLayout.TroughX + SideLayout.FillInset, y + SideLayout.FillInset, SideLayout.FillW, SideLayout.FillH);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            return (t, img);
        }

        static Image Vertical(Transform parent, string name, string key)
        {
            Image img = UiKit.Img(parent, name, UiArt.Battle, key, 0, 0);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Vertical;
            img.fillOrigin = (int)Image.OriginVertical.Bottom;
            return img;
        }

        // docs/remake/portrait-mode.md#trận-đánh: màn dọc, bàn còn chỗ hai bên (BattlePortrait.BarsBesideBoard) thì nội lực và nộ là
        // thanh dọc ở mana / power; không thì như màn ngang (sqll.a28 0x11df098 truyền chỉ số nội lực/nộ thay cho −1).
        public void PlaceBars(bool beside, (int x, int y, int w, int h) mana, (int x, int y, int w, int h) power)
        {
            if (!_portrait) return;
            UseColumns(beside);
            _manaFill = BattlePortrait.Fill(mana);
            _powerFill = BattlePortrait.Fill(power);
            UiKit.Box(_colManaTrough.rectTransform, mana.x, mana.y, mana.w, mana.h);
            UiKit.Box(_colPowerTrough.rectTransform, power.x, power.y, power.w, power.h);
            UiKit.Box(_colMana.rectTransform, _manaFill.x, _manaFill.y, _manaFill.w, _manaFill.h);
            UiKit.Box(_colPower.rectTransform, _powerFill.x, _powerFill.y, _powerFill.w, _powerFill.h);
            Present();
        }

        // o.sqa.a1 0x1c8c2b8: thanh dọc → khung hud_panel 207 × 52, hàng máu dời 12; hàng trong khung → bhud_panel_tall 207 × 60, dời 0.
        void UseColumns(bool vertical)
        {
            _vertical = vertical;
            _shift = vertical ? PortraitView.RowShift : 0;
            Skin(_panel, vertical ? BattleViewSpec.Side.PanelShort : BattleViewSpec.Side.PanelTall, BattleViewSpec.Side.PanelSlice);
            UiKit.Box(_panel.rectTransform, 0, SideLayout.PanelTop, SideLayout.Width, vertical ? PortraitView.PanelHeight : SideLayout.PanelHeight);
            UiKit.Box(_trough.rectTransform, SideLayout.TroughX, SideLayout.TroughY + _shift, SideLayout.TroughW, SideLayout.TroughH);
            foreach (Image hp in new[] { _hpUnder, _hp })
                UiKit.At(hp.rectTransform, SideLayout.HpX, SideLayout.HpY + _shift);
            UiKit.Box(_hpText.rectTransform, SideLayout.HpTextX - SideLayout.HpTextW / 2f, SideLayout.HpTextMid + _shift - SideLayout.HpTextH / 2f,
                SideLayout.HpTextW, SideLayout.HpTextH);
            foreach (Image row in new[] { _rowMana, _rowManaTrough, _rowPower, _rowPowerTrough }) row.gameObject.SetActive(!vertical);
            if (_cols != null) _cols.gameObject.SetActive(vertical);
        }

        // docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ: trận tính giờ, hàng nộ của bên quái thành thanh thời gian tới đòn kế.
        // Thanh dọc (bhud_time_*_v) chưa làm: khi nội lực/nộ là thanh dọc, màn dọc giữ thanh nộ.
        public void UseTimeBar()
        {
            _timed = true;
            Swap(_rowPowerTrough, BattleViewSpec.Side.TimeTrough);
            Swap(_rowPower, BattleViewSpec.Side.TimeFill);
            Present();
        }

        bool TimeShown => _timed && !_vertical;
        Image Power => _vertical ? _colPower : _rowPower;

        static void Swap(Image img, string key)
        {
            Sprite s = BattleArt.Load() != null ? BattleArt.Load().Get(key) : null;
            if (s != null) img.sprite = s;
        }

        public void SetTime(int width) => _time = width;

        internal bool TimeBar => TimeShown;

        /// <summary>Nội lực và nộ là thanh dọc hai bên bàn (màn dọc, bàn còn chỗ).</summary>
        internal bool BarsBeside => _vertical;
        internal int Time => _time;

        public void Move(int x, int y)
        {
            _x = x;
            _y = y;
            UiKit.At(_root, x, y);
        }

        public (int x, int y) HpEdge => HitSpark.Edge(_x + SideLayout.HpX, _y + SideLayout.HpY + _shift, SideLayout.HpW, SideLayout.HpH, Right, _hpNow, _hpMax);
        public (int x, int y) ManaEdge => _vertical
            ? HitSpark.Edge(_manaFill.x, _manaFill.y, _manaFill.w, _manaFill.h, Right, _manaNow, _manaMax)
            : HitSpark.Edge(_x + SideLayout.TroughX + SideLayout.FillInset, _y + SideLayout.ManaY + SideLayout.FillInset, SideLayout.FillW, SideLayout.FillH, Right, _manaNow, _manaMax);

        /// <summary>Hình chữ nhật ba thanh (<c>sqll.q[0..2]</c> bên trái, <c>q[3..5]</c> bên phải).</summary>
        public (int x, int y, int w, int h) HpRect => (_x + SideLayout.HpX, _y + SideLayout.HpY + _shift, SideLayout.HpW, SideLayout.HpH);
        public (int x, int y, int w, int h) ManaRect => _vertical
            ? _manaFill
            : (_x + SideLayout.TroughX + SideLayout.FillInset, _y + SideLayout.ManaY + SideLayout.FillInset, SideLayout.FillW, SideLayout.FillH);
        public (int x, int y, int w, int h) PowerRect => _vertical
            ? _powerFill
            : (_x + SideLayout.TroughX + SideLayout.FillInset, _y + SideLayout.PowerY + SideLayout.FillInset, SideLayout.FillW, SideLayout.FillH);

        public GemTarget HpTarget => Target(HpRect);
        public GemTarget ManaTarget => Target(ManaRect);
        public GemTarget PowerTarget => Target(PowerRect);

        static GemTarget Target((int x, int y, int w, int h) r) => GemTarget.Bar(r.x, r.y, r.w, r.h);

        /// <param name="unseenHp">máu đã đổi trong dữ liệu mà chưa diễn (đòn quái theo giờ chờ chém): thanh chưa tính phần này.</param>
        public void Set(Fighter f, bool instant = false, int unseenHp = 0)
        {
            int hp = Mathf.Clamp(f.Hp - unseenHp, 0, f.HpMax);
            _level.text = f.Level.ToString();
            _hpBar.Start(instant ? hp : _hpNow, hp, f.HpMax);
            _manaBar.Start(instant ? f.Mana : _manaNow, f.Mana, f.ManaMax);
            _powerBar.Start(instant ? f.Power : _powerNow, f.Power, f.PowerMax);
            Remember(f, hp);
            Present();
        }

        void Remember(Fighter f, int hp)
        {
            _hpNow = hp;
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
        public void Blink() => _blink.Step(TimeShown ? BlowBar.Full(_time) : _powerFull);

        public void Step()
        {
            _hpBar.Tick();
            _manaBar.Tick();
            _powerBar.Tick();
        }

        /// <summary>Lớp thưởng và bề ngang máu đang vẽ; -1: chưa vẽ.</summary>
        int _drawnBonus = -1, _drawnWidth = -1;

        // Present chạy mỗi khung: chỉ đổi ảnh, cỡ, bật/tắt hai lớp máu khi lớp thưởng hay bề ngang đổi (đổi là canvas vẽ lại).
        void PresentHp()
        {
            int width = BattleGeometry.HpWidth(_hpBar.Shown, _hpBar.Max);
            if (width == _drawnWidth && _hpBonus == _drawnBonus) return;
            _drawnWidth = width;
            _drawnBonus = _hpBonus;
            var layers = BattleGeometry.HpLayers(_hpBonus, width);
            bool under = false, top = false;
            for (int i = 0; i < layers.Length; i++)
            {
                bool last = i == layers.Length - 1;
                Layer(last ? _hp : _hpUnder, layers[i].layer, layers[i].width);
                if (last) top = true;
                else under = true;
            }
            if (_hpUnder.enabled != under) _hpUnder.enabled = under;
            if (_hp.enabled != top) _hp.enabled = top;
        }

        internal Image HpUnderImage => _hpUnder;
        internal Image HpImage => _hp;

        public void Present()
        {
            PresentHp();
            if (_vertical)
            {
                int fillH = Mathf.Max(1, _manaFill.h);
                _colMana.fillAmount = BattlePortrait.Drawn(BattlePortrait.ManaPixels(_manaBar.Shown, _manaBar.Max), fillH) / (float)fillH;
                _colPower.fillAmount = BattlePortrait.Drawn(BattlePortrait.PowerPixels(BattlePortrait.PowerPoints(_powerBar.Shown, _powerBar.Max)), fillH) / (float)fillH;
            }
            else
            {
                _rowMana.fillAmount = _manaBar.Width(SideLayout.FillW) / (float)SideLayout.FillW;
                _rowPower.fillAmount = TimeShown ? _time / (float)BattleBarSpec.TimeFull : _powerBar.Width(SideLayout.FillW) / (float)SideLayout.FillW;
            }
            bool power = !_blink.Hidden;
            if (Power.enabled != power) Power.enabled = power;
            if (_hpBar.Shown != _textHp || _hpMax != _textMax || _hpText.text.Length == 0)
            {
                _textHp = _hpBar.Shown;
                _textMax = _hpMax;
                _hpText.text = BattleGeometry.HpText(_textHp, _textMax);
            }
        }

        internal string HpText => _hpText.text;

        // Lớp trắng chớp/nháy trên phần mana đã đầy; tạo lần đầu cần tới.
        Image _rowFlash, _colFlash;

        // docs/app/battle-screen.md#đủ-mana-thanh-mana-nháy
        /// <summary>Phủ trắng độ đục <paramref name="alpha"/> lên phần mana đang đầy (vừa đầy cọc, đủ mana chưởng); 0: tắt. Bản làm lại.</summary>
        public void FlashMana(float alpha)
        {
            Image fill = _vertical ? _colMana : _rowMana, other = _vertical ? _rowFlash : _colFlash;
            if (other != null && other.enabled) other.enabled = false;
            Image flash = _vertical ? _colFlash : _rowFlash;
            if (alpha <= 0 || fill == null)
            {
                if (flash != null && flash.enabled) flash.enabled = false;
                return;
            }
            if (flash == null)
            {
                flash = UiKit.Image("Mana Flash", fill.transform, Color.clear);
                flash.raycastTarget = false;
                UiKit.Stretch(flash.rectTransform);
                if (_vertical) _colFlash = flash;
                else _rowFlash = flash;
            }
            RectTransform r = flash.rectTransform;
            r.anchorMax = _vertical ? new Vector2(1, fill.fillAmount) : new Vector2(fill.fillAmount, 1);
            flash.color = new Color(1, 1, 1, alpha);
            if (!flash.enabled) flash.enabled = true;
        }

        internal float ManaFlashAlpha => (_vertical ? _colFlash : _rowFlash) is Image f && f.enabled ? f.color.a : 0;
    }
}
