using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.BattleBossSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Sứ quân trong trận tháp (game-server/docs/rules/trials.md): quầng sáng và đốm sáng bay về lúc tụ chiêu, sao quay lúc choáng, băng chữ ngang màn khi
    /// ra chiêu, bị Phản, nổi giận, và câu nói trong bong bóng. Chỉ để nhìn: số và viên phải ăn nằm ở <see cref="BattleTrialView"/>.
    /// </summary>
    sealed class BattleBossView
    {
        readonly Fighter _boss;
        readonly FighterMotion _at, _player;
        readonly BattleBubbleView _say;
        readonly RectTransform _back, _fly, _stars, _cut, _cutBody, _cutPic;
        readonly Image _glow, _ring, _band, _top, _bottom;
        readonly Image[] _motes = new Image[Spec.Motes], _dizzy = new Image[Spec.Stars];
        readonly Text _title, _small;
        TrialCharge _shown;
        float _power, _phase;
        int _steps, _cutLeft, _cutAge, _width, _broken;
        float _cutY;
        /// <summary>Vừa bị Phản: tụ chiêu lại thì nói một câu. Lúc choáng thì thôi, bong bóng che mất sao.</summary>
        bool _stung;
        bool _over;
        /// <summary>Các chiêu đã nói câu mở đầu trong trận này, theo bit của <see cref="TrialTrick"/>.</summary>
        int _said;

        /// <param name="behind">lớp dưới bàn, cho quầng sáng.</param>
        /// <param name="motes">lớp trên bàn, dưới hai nhân vật, cho đốm sáng.</param>
        /// <param name="above">lớp trên nhân vật, dưới bong bóng chat.</param>
        /// <param name="front">lớp trên bàn và nhân vật.</param>
        public BattleBossView(Transform behind, Transform motes, Transform above, Transform front, Fighter boss, FighterMotion at, FighterMotion player, BattleBubbleView say)
        {
            (_boss, _at, _player, _say) = (boss, at, player, say);
            _back = UiKit.Node(behind, "Boss Aura");
            _glow = UiKit.SpriteImg(_back, "Glow", UiKit.Glow, 0, 0, 0, 0);
            _ring = UiKit.SpriteImg(_back, "Ring", UiKit.Glow, 0, 0, 0, 0);
            _fly = UiKit.Node(motes, "Boss Motes");
            for (int i = 0; i < _motes.Length; i++) _motes[i] = UiKit.SpriteImg(_fly, "Mote " + i, UiKit.Circle, 0, 0, 0, 0);
            _stars = UiKit.Node(above, "Boss Stars");
            for (int i = 0; i < _dizzy.Length; i++) _dizzy[i] = UiKit.Img(_stars, "Star " + i, HudGemSpec.StarOn, 0, 0, 0, 0);
            _stars.gameObject.SetActive(false);

            _cut = UiKit.Node(front, "Boss Banner");
            _cut.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            _band = Flat("Band", Spec.CutBack);
            _top = Flat("Top", Color.white);
            _bottom = Flat("Bottom", Color.white);
            _cutBody = UiKit.Node(_cut, "Body");
            _title = Label("Title", Spec.CutTitle);
            _small = Label("About", Spec.CutSmall);
            _cutPic = UiKit.Node(_cut, "Picture", 0, 0, Spec.CutPic, Spec.CutPic);
            HudChrome.MobImage(_cutPic, boss.Sprite, (int)boss.Element, 0, 0, Spec.CutPic, Spec.CutPic, true);
            _cut.gameObject.SetActive(false);

            Image Flat(string name, Color color)
            {
                Image i = UiKit.Image(name, _cut, color);
                i.raycastTarget = false;
                UiKit.Put(i.rectTransform, 0, 0, 0, 0);
                return i;
            }

            Text Label(string name, float size)
            {
                Text t = UiKit.Txt(_cutBody, name, "", TextStyle.Heading(size, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, 0, 0);
                t.raycastTarget = false;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = t.fontSize / 2;
                t.resizeTextMaxSize = t.fontSize;
                return t;
            }
        }

        /// <summary>Chữ trên băng đang hiện; rỗng khi không có (test).</summary>
        internal string BannerText => _cutLeft > 0 ? _title.text : "";

        /// <param name="centerY">giữa bàn.</param>
        public void Move(int stageWidth, int centerY, int cell)
        {
            _width = stageWidth;
            _cutY = centerY - Spec.CutUp * cell;
            Words();
        }

        float PictureX => Mathf.Min(_width * Spec.CutPicAt, _width - Spec.CutPic / 2) - Spec.CutPic / 2;

        /// <summary>Chữ nằm giữa màn; màn dọc hẹp, có hình thì nằm giữa phần bên trái hình và nhỏ lại cho vừa.</summary>
        void Words()
        {
            bool beside = _cutPic.gameObject.activeSelf && PictureX < _width / 2f + Spec.CutWords / 2;
            float w = beside ? PictureX : _width;
            UiKit.Box(_title.rectTransform, Spec.CutSide, _cutY - Spec.CutH / 2 + 8, w - 2 * Spec.CutSide, Spec.TitleH);
            UiKit.Box(_small.rectTransform, Spec.CutSide, _cutY + Spec.CutH / 2 - Spec.SmallH - 8, w - 2 * Spec.CutSide, Spec.SmallH);
        }

        /// <summary>Chiêu <paramref name="charging"/> bắt đầu đánh ra.</summary>
        public void Strike(TrialCharge charging) => Banner(charging.Blow, _boss.Name, Spec.Ink(charging.Trick, false), true, Spec.CutSteps);

        /// <summary>Trận đã xong: tắt băng chữ, sao, câu nói; quầng tắt dần.</summary>
        public void End() => (_over, _cutLeft) = (true, 0);

        void Banner(string title, string about, Color ink, bool boss, int steps)
        {
            (_title.text, _small.text) = (title, about);
            _title.color = ink;
            _top.color = _bottom.color = ink;
            _cutPic.gameObject.SetActive(boss);
            _cutLeft = steps;
            _cutAge = 0;
            Words();
        }

        public void Step()
        {
            _steps++;
            if (_cutLeft > 0) (_cutLeft, _cutAge) = (_cutLeft - 1, _cutAge + 1);
            TrialCharge c = _shown;
            bool charging = c != null && c.Charging && !_over;
            float want = !charging ? 0 : Mathf.Lerp(Spec.GlowMin, Spec.GlowMax, c.Total > 1 ? (c.Total - c.Left) / (float)(c.Total - 1) : 1);
            _power = Mathf.MoveTowards(_power, want, Spec.Ease);
            _phase += charging && c.Left <= 1 ? Spec.LateSpeed : Spec.BeatSpeed;
        }

        public void Present(TrialCharge c)
        {
            if (c != null && !_over && !ReferenceEquals(c, _shown))
            {
                Tell(c);
                _shown = c;
            }
            Aura();
            Dizzy();
            Cut();
        }

        /// <summary>Gói mới: băng chữ và câu nói của chuyện vừa xảy ra.</summary>
        void Tell(TrialCharge c)
        {
            if (c.Event == TrialEvent.Countered)
            {
                Banner(BattleTrialSpec.Pop(c.Event), BattleTrialSpec.OpenText(c.OpenPercent), BattleTrialSpec.CounterInk, false, Spec.CutShort);
                _stung = true;
            }
            else if (c.Event == TrialEvent.Fury)
            {
                Banner(BattleTrialSpec.Pop(c.Event), Spec.FuryAbout, Spec.Ink(c.Trick, true), true, Spec.CutSteps);
                _say.Say(Spec.Raging, 1);
            }
            else if (c.Charging && (_said & 1 << (int)c.Trick) == 0)
            {
                _said |= 1 << (int)c.Trick;
                _say.Say(Spec.Charging(c.Trick), 1);
                _stung = false;
            }
            else if (c.Charging && _stung)
            {
                _say.Say(Spec.Broken(_broken++), 1);
                _stung = false;
            }
        }

        void Aura()
        {
            bool on = _power > 0 && _shown != null;
            _back.gameObject.SetActive(on);
            _fly.gameObject.SetActive(on);
            if (!on) return;
            TrialCharge c = _shown;
            bool late = c.Charging && c.Left <= 1;
            Color ink = Spec.Ink(c.Trick, late || c.Raging);
            float cx = _at.X + _at.W / 2f, feet = _at.Y, cy = feet - _at.H / 2f, beat = 1 + Spec.Beat * Mathf.Sin(_phase);
            float size = Spec.GlowSize * (1 + Spec.GlowGrow * _power) * beat;
            Put(_glow, cx, cy, size, size, ink, _power);
            Put(_ring, cx, feet, Spec.RingW * beat, Spec.RingH * beat, ink, Spec.RingInk * _power);
            // Hút nội lực: đốm sáng bay từ chỗ người chơi sang.
            bool drains = c.Trick == TrialTrick.Sap;
            int span = late ? Spec.MoteLate : Spec.MoteSteps;
            for (int i = 0; i < _motes.Length; i++)
            {
                float t = (_steps + i * span / (float)_motes.Length) % span / span, angle = i * 2.4f, away = Mathf.Lerp(Spec.MoteFar, Spec.MoteNear, t * t);
                float fx = cx + Mathf.Cos(angle) * away, fy = cy + Mathf.Sin(angle) * away * Spec.MoteLift;
                if (drains)
                {
                    fx = Mathf.Lerp(_player.X + _player.W / 2f, cx, t);
                    fy = Mathf.Lerp(_player.Y - _player.H / 2f, cy, t) - Mathf.Sin(t * Mathf.PI) * (i % 5 - 1) * Spec.MoteNear;
                }
                float ms = Spec.MoteSize * (0.6f + 0.4f * Mathf.Sin(t * Mathf.PI));
                Put(_motes[i], fx, fy, ms, ms, Color.Lerp(ink, Color.white, 0.35f), c.Charging && !_over ? Mathf.Sin(t * Mathf.PI) * _power : 0);
            }
        }

        static void Put(Image i, float cx, float cy, float w, float h, Color ink, float alpha)
        {
            UiKit.CenterAt(i.rectTransform, cx, cy, w, h);
            ink.a = alpha;
            i.color = ink;
        }

        void Dizzy()
        {
            bool on = !_over && _shown != null && (_shown.Stunned || _shown.Double);
            if (_stars.gameObject.activeSelf != on) _stars.gameObject.SetActive(on);
            for (int i = 0; on && i < _dizzy.Length; i++)
            {
                float a = _steps * Spec.StarSpeed + i * 2 * Mathf.PI / _dizzy.Length;
                float size = Spec.StarSize * (1 + 0.25f * Mathf.Sin(a));
                UiKit.CenterAt(_dizzy[i].rectTransform, _at.X + _at.W / 2f + Mathf.Cos(a) * Spec.StarX, _at.Y - _at.H + Mathf.Sin(a) * Spec.StarY, size, size);
            }
        }

        void Cut()
        {
            bool on = _cutLeft > 0;
            if (_cut.gameObject.activeSelf != on) _cut.gameObject.SetActive(on);
            if (!on) return;
            float open = UiSlide.EaseOut(Mathf.Clamp01(_cutAge / (float)Spec.CutOpen)), fade = Mathf.Clamp01(_cutLeft / (float)Spec.CutFade), h = Spec.CutH * open;
            _cut.GetComponent<CanvasGroup>().alpha = Mathf.Min(open, fade);
            UiKit.Box(_band.rectTransform, 0, _cutY - h / 2, _width, h);
            UiKit.Box(_top.rectTransform, 0, _cutY - h / 2, _width, Spec.CutLine);
            UiKit.Box(_bottom.rectTransform, 0, _cutY + h / 2 - Spec.CutLine, _width, Spec.CutLine);
            float slide = (1 - open) * Spec.CutSlide;
            UiKit.At(_cutBody, -slide, 0);
            UiKit.At(_cutPic, PictureX + slide, _cutY + Spec.CutH / 2 - Spec.CutLine - Spec.CutPic);
        }
    }
}
