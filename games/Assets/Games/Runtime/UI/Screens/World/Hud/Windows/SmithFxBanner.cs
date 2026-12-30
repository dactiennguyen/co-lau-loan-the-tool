using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudSmithSpec.Fx.Banner;

namespace Games.UI.Screens
{
    /// <summary>
    /// Băng giữa màn khi thành công (game-server/docs/rules/smith.md#hiệu-ứng-nâng-cấp-app): dải tối, tia sáng màu bậc, số cấp mới "+N" (việc ghép:
    /// icon món ghép ra),
    /// chữ theo hạng, sao lấp lánh. Dựng một lần lúc có kết quả trên nền cả màn của cửa sổ (không mất khi cửa sổ vẽ lại), tự huỷ khi hết.
    /// </summary>
    sealed class SmithFxBanner : MonoBehaviour
    {
        int _grade;
        float _start, _length, _glowY;
        RectTransform _content, _number;
        Image _band, _rays, _rays2, _ring;
        Color _bandTint;
        CanvasGroup _group;
        readonly List<Image> _twinkles = new List<Image>();

        static float S => HudStageSpec.Scale;

        public static float Length(int grade) => Spec.Seconds + Spec.SecondsPerGrade * grade;

        /// <summary>Băng của cấp <paramref name="plus"/> trên <paramref name="stage"/> (nút phủ cả màn); null khi đã hết giờ.</summary>
        public static SmithFxBanner Show(RectTransform stage, int plus, float start) => Make(stage, SmithFxTimeline.Grade(plus), plus, null, null, start);

        /// <summary>Băng của món ghép ra <paramref name="item"/>: icon thay cho số cấp, hạng theo bậc của món (<see cref="SmithFxTimeline.ItemGrade"/>).</summary>
        public static SmithFxBanner Show(RectTransform stage, ItemStack item, float start) => Make(stage, SmithFxTimeline.ItemGrade(item), 0, item, null, start);

        /// <summary>Băng của món <paramref name="item"/> với hạng và chữ riêng (chế ra phẩm chất cao: <see cref="CraftWindow"/>).</summary>
        public static SmithFxBanner Show(RectTransform stage, ItemStack item, int grade, string word, float start) => Make(stage, grade, 0, item, word, start);

        static SmithFxBanner Make(RectTransform stage, int grade, int plus, ItemStack item, string word, float start)
        {
            if (GameClock.UnscaledTime - start >= Length(grade)) return null;
            RectTransform root = Centered(UiKit.Node("SmithBanner", stage));
            SmithFxBanner b = root.gameObject.AddComponent<SmithFxBanner>();
            b._grade = grade;
            b._start = start;
            b._length = Length(grade);
            b.Build(root, plus, item, word ?? SmithSpec.Fx.Grade(grade));
            b.Update();
            return b;
        }

        static RectTransform Centered(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        static Image Sprite(Transform parent, string name, string key, Color color)
        {
            Image img = UiKit.Img(parent, name, key, 0, 0, 0, 0);
            Centered(img.rectTransform);
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Color Tint(IReadOnlyList<uint> table, float alpha = 1) => UiColor.Of(table[_grade - 1], alpha);

        void Build(RectTransform root, int plus, ItemStack item, string word)
        {
            _group = root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            bool gold = _grade >= SmithFxSpec.Grades - 1;
            string rays = gold ? Spec.GoldRays : Spec.Rays;
            Color rayTint = gold ? Color.white : Tint(Spec.RayColour);
            // Lòng băng tối giữ tối khi nhân màu; chỉ sáng trên dưới thành màu bậc.
            _bandTint = gold ? UiColor.Of(Spec.RayColour[SmithFxSpec.Grades - 1]) : Tint(Spec.RayColour);
            _band = Sprite(root, "Band", Spec.Band, Color.clear);
            _band.rectTransform.sizeDelta = new Vector2(Spec.BandW + Spec.BandWPerGrade * _grade, Spec.BandH) * S;
            _band.rectTransform.anchoredPosition = new Vector2(0, -Spec.BandY) * S;
            if (_grade >= Spec.SecondRaysFrom) _rays2 = Sprite(root, "Rays 2", rays, rayTint);
            _rays = Sprite(root, "Rays", rays, rayTint);
            if (_grade >= Spec.RingFrom) _ring = Sprite(root, "Ring", Spec.Ring, _bandTint);
            int twinkles = Spec.TwinkleBase + Spec.TwinklePerGrade * _grade;
            for (int i = 0; i < twinkles; i++) _twinkles.Add(Sprite(root, "Twinkle " + i, HudSmithSpec.Fx.Star, Color.clear));

            _content = Centered(UiKit.Node("Content", root));
            _number = Centered(UiKit.Node("Number", _content));
            // _glowY: tâm số hay icon; tia sáng, vòng sóng, sao quanh đây.
            if (item == null)
            {
                float scale = Spec.NumberScale + Spec.NumberScalePerGrade * _grade;
                _number.localScale = new Vector3(scale, scale, 1);
                _glowY = Spec.NumberLift + BattleNumberSpec.GlyphH * scale / 2;
                new NumberView(_number, "Digits").Show("+" + plus, Spec.NumberRow[_grade - 1], 0, -BattleNumberSpec.GlyphH / 2f);
            }
            else
            {
                float size = Spec.ItemSize + Spec.ItemSizePerGrade * _grade;
                _glowY = Spec.NumberLift + size / 2;
                ItemStack icon = item.Clone();
                icon.Quantity = 0; // số ở góc là cả chồng trong túi, không phải số vừa ghép
                HudChrome.ItemSlot(_number, "Item", icon, -size / 2, -size / 2, size, null).raycastTarget = false;
            }
            _number.anchoredPosition = new Vector2(0, _glowY) * S;
            TextStyle style = TextStyle.Heading(Spec.WordSize + Spec.WordSizePerGrade * _grade, Tint(Spec.WordColour), TextAnchor.MiddleCenter)
                .Graded(Tint(Spec.WordFootColour)).Outlined(Spec.Outline, UiColor.Of(Spec.WordOutline));
            UiKit.Txt(_content, "Word", word, style, -Spec.WordW / 2, Spec.WordTop, Spec.WordW, Spec.WordH).raycastTarget = false;
        }

        void Update()
        {
            float age = GameClock.UnscaledTime - _start;
            if (age >= _length)
            {
                Destroy(gameObject);
                return;
            }
            float fade = Mathf.Clamp01((_length - age) / Spec.FadeOut);
            float pop = Mathf.Clamp01(age / Spec.PopSeconds);
            _group.alpha = Mathf.Clamp01(age / 0.06f) * fade;

            float scale = Mathf.LerpUnclamped(Spec.PopFrom, 1, EaseOutBack(pop));
            _content.localScale = new Vector3(scale, scale, 1);
            _content.anchoredPosition = new Vector2(0, Spec.Rise * Mathf.Clamp01((age - (_length - Spec.FadeOut)) / Spec.FadeOut)) * S;
            Color band = _bandTint;
            band.a = Mathf.Clamp01(age / 0.12f);
            _band.color = band;
            float open = 0.35f + 0.65f * EaseOut(Mathf.Clamp01(age / 0.16f)); // băng mở dọc từ giữa
            _band.rectTransform.localScale = new Vector3(1, open, 1);

            float grow = EaseOutBack(Mathf.Clamp01(age / 0.3f));
            float raySize = (Spec.RaysSize + Spec.RaysSizePerGrade * _grade) * grow;
            float rayAlpha = Mathf.Clamp01(Spec.RaysAlpha + Spec.RaysAlphaPerGrade * _grade);
            PlaceRays(_rays, raySize, -age * Spec.RaysSpin, rayAlpha);
            if (_rays2 != null) PlaceRays(_rays2, raySize * 1.25f, age * Spec.RaysSpin * 0.7f + 9, rayAlpha * 0.6f);

            if (_ring != null)
            {
                float t = Mathf.Clamp01(age / Spec.RingSeconds);
                float size = Spec.RingSize * Mathf.Lerp(Spec.RingFrom0, Spec.RingTo, 1 - (1 - t) * (1 - t) * (1 - t));
                _ring.rectTransform.sizeDelta = new Vector2(size, size) * S;
                _ring.rectTransform.anchoredPosition = new Vector2(0, _glowY) * S;
                Color c = _ring.color;
                c.a = (1 - t) * (1 - t);
                _ring.color = c;
            }

            float rx = Spec.TwinkleRadiusX + Spec.TwinkleRadiusXPerGrade * _grade;
            for (int i = 0; i < _twinkles.Count; i++)
            {
                float a = (360f * i / _twinkles.Count + SmithFxTimeline.Noise(i, 11) * 20 + 90) * Mathf.Deg2Rad;
                float r = 0.8f + 0.25f * SmithFxTimeline.Noise(i, 12);
                float phase = SmithFxTimeline.Noise(i, 13);
                float blink = Mathf.Max(0, Mathf.Sin(2 * Mathf.PI * (age * Spec.TwinkleHz + phase)));
                float appear = Mathf.Clamp01((age - 0.1f - phase * 0.2f) / 0.15f);
                float size = Spec.TwinkleSize * (0.6f + 0.6f * SmithFxTimeline.Noise(i, 14)) * blink * appear;
                RectTransform rt = _twinkles[i].rectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Cos(a) * rx * r, Mathf.Sin(a) * Spec.TwinkleRadiusY * r + _glowY * 0.4f) * S;
                rt.sizeDelta = new Vector2(size, size) * S;
                rt.localEulerAngles = new Vector3(0, 0, age * 90 * (i % 2 == 0 ? 1 : -1));
                _twinkles[i].color = new Color(1, 1, 1, appear);
            }
        }

        void PlaceRays(Image img, float size, float angle, float alpha)
        {
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = new Vector2(size, size) * S;
            rt.localEulerAngles = new Vector3(0, 0, angle);
            rt.anchoredPosition = new Vector2(0, _glowY) * S;
            Color c = img.color;
            c.a = alpha * Mathf.Clamp01(GameClock.UnscaledTime - _start < 0.08f ? (GameClock.UnscaledTime - _start) / 0.08f : 1);
            img.color = c;
        }

        static float EaseOut(float t) => 1 - (1 - t) * (1 - t);

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            t = Mathf.Clamp01(t) - 1;
            return 1 + c3 * t * t * t + c1 * t * t;
        }
    }
}
