using System;
using System.Collections.Generic;
using Games.Core.Smith;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hiệu ứng đang chạy của cửa sổ Pháp sư, Chế tạo và tiếng của nó. Cửa sổ dựng lại cả trang mỗi lần đổi, nên hình vẽ theo tuổi hiệu ứng
    /// (<see cref="SmithFxView"/>); tiếng phát ở đây, mỗi tiếng một lần.
    /// </summary>
    sealed class SmithFxPlayer
    {
        int _soundsDone;

        public SmithFxShot Shot { get; private set; }
        public float Start { get; private set; } = -1;

        public void Play(SmithFxShot shot, float now)
        {
            Shot = shot;
            Start = now;
            _soundsDone = 0;
        }

        public void Clear()
        {
            Shot = default;
            Start = -1;
            _soundsDone = 0;
        }

        public float Age(float now) => now - Start;

        public bool Running(float now) => Start >= 0 && Shot.Kind != SmithFxKind.None && Age(now) < SmithFxTimeline.Length(Shot.Kind);

        /// <summary>Phát các tiếng đã tới giờ (gọi mỗi khung hình).</summary>
        public void Tick(float now, Action<SmithFxSound> play)
        {
            if (Start < 0) return;
            IReadOnlyList<(float at, SmithFxSound sound)> sounds = SmithFxTimeline.Sounds(Shot.Kind);
            float age = Age(now);
            while (_soundsDone < sounds.Count && sounds[_soundsDone].at <= age) play(sounds[_soundsDone++].sound);
        }

        public static string SoundKey(SmithFxSound sound) => sound switch
        {
            SmithFxSound.Strike => HudSmithSpec.Fx.StrikeSound,
            SmithFxSound.Success => HudSmithSpec.Fx.SuccessSound,
            SmithFxSound.TierUp => HudSmithSpec.Fx.TierUpSound,
            _ => HudSmithSpec.Fx.FailSound,
        };
    }

    /// <summary>
    /// Hình của hiệu ứng ở ô món (game-server/docs/rules/smith.md#hiệu-ứng-nâng-cấp-app): đập (ô nảy theo nhát búa, tia lửa), thành công
    /// (tia sáng sau món, vệt lóe, sao toả), lên mốc (thêm vòng sóng, nhiều sao hơn), thất bại (ô rung, chớp đỏ, chữ rơi), việc luôn thành công
    /// (như thành công, nhỏ và ngắn hơn).
    /// Mọi thứ tính lại từ tuổi hiệu ứng mỗi khung, nên dựng lại cửa sổ giữa chừng vẫn liền mạch.
    /// </summary>
    sealed class SmithFxView : MonoBehaviour
    {
        sealed class Piece
        {
            public RectTransform Rect;
            public Image Image;
            public int Index;
        }

        RectTransform _slot, _pop, _mask, _flash;
        Vector2 _slotBase;
        float _start, _size;
        int _sparksPerHit;
        bool _inGrid;
        SmithFxShot _shot;
        Image _rays, _ring, _shine, _flashImage, _impact;
        RectTransform _back;
        CanvasGroup _popGroup;
        readonly List<Piece> _sparks = new List<Piece>(), _stars = new List<Piece>();

        static float S => HudStageSpec.Scale;

        /// <summary>
        /// Gắn hiệu ứng cho ô <paramref name="slot"/> (cỡ <paramref name="size"/>, đơn vị stage) nằm trong <paramref name="stack"/>; bỏ qua khi
        /// hiệu ứng đã hết. <paramref name="inGrid"/>: ô nằm giữa các ô khác (lưới, danh sách): đưa ô lên trên để tia sáng không bị ô bên cạnh che,
        /// chữ "Thất bại" nằm ngay trên món vì phía trên ô là nhãn hay mép khung.
        /// <paramref name="strikes"/>: số ô cùng bị đập, chia tia lửa cho các ô.
        /// </summary>
        public static void Attach(RectTransform stack, RectTransform slot, float size, SmithFxShot shot, float start, bool inGrid = false, int strikes = 1)
        {
            float age = GameClock.UnscaledTime - start;
            if (shot.Kind == SmithFxKind.None || start < 0 || age >= SmithFxTimeline.Length(shot.Kind)) return;
            if (inGrid) slot.SetAsLastSibling();
            RectTransform back = Centered(UiKit.Node("SmithFxBack", stack), slot, size);
            back.SetSiblingIndex(slot.GetSiblingIndex()); // sau ô: tia sáng nằm dưới món
            RectTransform front = Centered(UiKit.Node("SmithFx", stack), slot, size);
            SmithFxView fx = front.gameObject.AddComponent<SmithFxView>();
            fx._slot = slot;
            fx._back = back;
            fx._slotBase = slot.anchoredPosition;
            fx._start = start;
            fx._size = size;
            fx._shot = shot;
            fx._inGrid = inGrid;
            fx._sparksPerHit = Mathf.Max(HudSmithSpec.Fx.SparksMin, HudSmithSpec.Fx.SparksPerHit / Mathf.Max(1, strikes));
            fx.Build(back, front);
            fx.Update();
        }

        /// <summary>Nút giữa ô, cỡ 0: con đặt theo toạ độ quanh tâm ô.</summary>
        static RectTransform Centered(RectTransform node, RectTransform slot, float size)
        {
            node.anchorMin = node.anchorMax = slot.anchorMin;
            node.pivot = new Vector2(0.5f, 0.5f);
            node.sizeDelta = Vector2.zero;
            Vector2 pivotOffset = new Vector2((0.5f - slot.pivot.x) * size, (0.5f - slot.pivot.y) * size) * S;
            node.anchoredPosition = slot.anchoredPosition + pivotOffset;
            return node;
        }

        static Image Sprite(Transform parent, string name, string key, Color color)
        {
            Image img = UiKit.Img(parent, name, key, 0, 0, 0, 0);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        void Build(RectTransform back, RectTransform front)
        {
            switch (_shot.Kind)
            {
                case SmithFxKind.Strike:
                    _impact = Sprite(back, "Impact", HudSmithSpec.Fx.Rays, Color.clear);
                    for (int i = 0; i < SmithFxSpec.Hits.Count * _sparksPerHit; i++)
                        _sparks.Add(new Piece { Image = Sprite(front, "Spark " + i, HudSmithSpec.Fx.Spark, Color.clear), Index = i });
                    break;
                case SmithFxKind.Success:
                case SmithFxKind.TierUp:
                case SmithFxKind.Done:
                {
                    bool tier = _shot.Kind == SmithFxKind.TierUp;
                    _rays = Sprite(back, "Rays", HudSmithSpec.Fx.Rays, Color.clear);
                    if (tier) _ring = Sprite(front, "Ring", HudSmithSpec.Fx.Ring, Color.clear);
                    _mask = UiKit.Node("Mask", front);
                    _mask.anchorMin = _mask.anchorMax = _mask.pivot = new Vector2(0.5f, 0.5f);
                    _mask.sizeDelta = new Vector2(_size, _size) * S;
                    _mask.gameObject.AddComponent<RectMask2D>();
                    _shine = Sprite(_mask, "Shine", HudSmithSpec.Fx.Shine, Color.clear);
                    _shine.rectTransform.sizeDelta = new Vector2(HudSmithSpec.Fx.ShineW, HudSmithSpec.Fx.ShineH) * S;
                    _shine.rectTransform.localEulerAngles = new Vector3(0, 0, HudSmithSpec.Fx.ShineAngle);
                    int stars = tier ? HudSmithSpec.Fx.TierStars : _shot.Kind == SmithFxKind.Done ? HudSmithSpec.Fx.DoneStars : HudSmithSpec.Fx.Stars;
                    for (int i = 0; i < stars; i++) _stars.Add(new Piece { Image = Sprite(front, "Star " + i, HudSmithSpec.Fx.Star, Color.clear), Index = i });
                    break;
                }
                case SmithFxKind.Fail:
                    _flash = UiKit.Node("Flash", front);
                    _flash.anchorMin = _flash.anchorMax = _flash.pivot = new Vector2(0.5f, 0.5f);
                    _flash.sizeDelta = new Vector2(_size, _size) * S;
                    _flashImage = _flash.gameObject.AddComponent<Image>();
                    _flashImage.raycastTarget = false;
                    _flashImage.color = Color.clear;
                    BuildPop(front, _shot.Dropped ? SmithSpec.Fx.Dropped(_shot.To) : null, SmithSpec.Fx.Fail, HudSmithSpec.Fx.Red, HudSmithSpec.Fx.RedFoot);
                    break;
            }
        }

        /// <summary>Chữ nổi ngay trên ô (thất bại): chữ chính, dưới là dòng phụ <paramref name="sub"/> (null: không có). Thành công dùng băng giữa màn.</summary>
        void BuildPop(RectTransform front, string sub, string word, uint color, uint foot)
        {
            _pop = UiKit.Node("Pop", front);
            _pop.anchorMin = _pop.anchorMax = _pop.pivot = new Vector2(0.5f, 0.5f);
            _pop.sizeDelta = Vector2.zero;
            _popGroup = _pop.gameObject.AddComponent<CanvasGroup>();
            _popGroup.blocksRaycasts = false;
            // Gốc của chữ là mép dưới, đặt ngay phía trên ô (PlacePop) để không che món; trong lưới thì giữa ô.
            TextStyle style = TextStyle.Heading(HudSmithSpec.Fx.WordSize, UiColor.Of(color), TextAnchor.MiddleCenter).Graded(UiColor.Of(foot))
                .Outlined(HudSmithSpec.Fx.WordOutline, UiColor.Of(HudSmithSpec.Fx.Outline));
            const float w = HudSmithSpec.Fx.WordW;
            float wordTop = -HudSmithSpec.Fx.WordH - (sub != null ? HudSmithSpec.Fx.SubH : 0);
            UiKit.Txt(_pop, "Word", word, style, -w / 2, wordTop, w, HudSmithSpec.Fx.WordH).raycastTarget = false;
            if (sub != null)
                UiKit.Txt(_pop, "Sub", sub, style.WithSize(HudSmithSpec.Fx.SubSize), -w / 2, -HudSmithSpec.Fx.SubH, w, HudSmithSpec.Fx.SubH).raycastTarget = false;
        }

        void Update()
        {
            float age = GameClock.UnscaledTime - _start;
            float length = SmithFxTimeline.Length(_shot.Kind);
            if (age >= length)
            {
                ResetSlot();
                if (_back != null) Destroy(_back.gameObject); // lớp sau ô (tia sáng) đi cùng; vẽ lại cửa sổ thì cả hai đi theo trang
                Destroy(gameObject);
                return;
            }
            switch (_shot.Kind)
            {
                case SmithFxKind.Strike: Strike(age); break;
                case SmithFxKind.Success:
                case SmithFxKind.TierUp:
                case SmithFxKind.Done: Success(age, length); break;
                case SmithFxKind.Fail: Fail(age, length); break;
            }
        }

        void OnDestroy() => ResetSlot();

        void ResetSlot()
        {
            if (_slot == null) return;
            _slot.localScale = Vector3.one;
            _slot.anchoredPosition = _slotBase;
        }

        /// <summary>Đặt ô theo tỉ lệ quanh tâm và lệch (đơn vị stage, y xuống).</summary>
        void PlaceSlot(float scale, float dx, float dy)
        {
            if (_slot == null) return;
            _slot.localScale = new Vector3(scale, scale, 1);
            Vector2 centre = new Vector2((0.5f - _slot.pivot.x) * _size, (0.5f - _slot.pivot.y) * _size) * S;
            _slot.anchoredPosition = _slotBase + centre * (1 - scale) + new Vector2(dx, -dy) * S;
        }

        /// <summary>Mép dưới chữ nổi: ngay trên ô, cộng <paramref name="lift"/> (đơn vị stage, lên trên).</summary>
        void PlacePop(float lift) => _pop.anchoredPosition = new Vector2(0, (_inGrid ? -HudSmithSpec.Fx.WordH / 2 : _size / 2 + HudSmithSpec.Fx.PopGap) + lift) * S;

        void Strike(float age)
        {
            float bump = SmithFxTimeline.HitBump(age);
            PlaceSlot(1 - HudSmithSpec.Fx.StrikeSquash * bump, 0, HudSmithSpec.Fx.StrikeDip * bump);
            float impact = _size * HudSmithSpec.Fx.ImpactScale * (0.6f + 0.4f * bump);
            _impact.rectTransform.sizeDelta = new Vector2(impact, impact) * S;
            _impact.rectTransform.localEulerAngles = new Vector3(0, 0, age * HudSmithSpec.Fx.RaysSpin * 3);
            _impact.color = new Color(1, 1, 1, bump * HudSmithSpec.Fx.ImpactAlpha);
            foreach (Piece p in _sparks)
            {
                int hit = p.Index / _sparksPerHit;
                float t = age - SmithFxSpec.Hits[hit];
                if (t < 0 || t >= HudSmithSpec.Fx.SparkLife)
                {
                    p.Image.color = Color.clear;
                    continue;
                }
                float n1 = SmithFxTimeline.Noise(p.Index, 1), n2 = SmithFxTimeline.Noise(p.Index, 2), n3 = SmithFxTimeline.Noise(p.Index, 3);
                float angle = (HudSmithSpec.Fx.SparkFan * (n1 - 0.5f) + 90) * Mathf.Deg2Rad; // toả lên trên
                float speed = Mathf.Lerp(HudSmithSpec.Fx.SparkSpeedMin, HudSmithSpec.Fx.SparkSpeedMax, n2);
                float x = Mathf.Cos(angle) * speed * t;
                float y = Mathf.Sin(angle) * speed * t - 0.5f * HudSmithSpec.Fx.SparkGravity * t * t + HudSmithSpec.Fx.SparkRise;
                float life = t / HudSmithSpec.Fx.SparkLife;
                float size = Mathf.Lerp(HudSmithSpec.Fx.SparkSize, HudSmithSpec.Fx.SparkSize * 0.35f, life);
                RectTransform rt = p.Image.rectTransform;
                rt.anchoredPosition = new Vector2(x, y) * S;
                rt.sizeDelta = new Vector2(size, size) * S;
                rt.localEulerAngles = new Vector3(0, 0, n3 * 90 + t * 360);
                Color c = UiColor.Of(HudSmithSpec.Fx.SparkColours[p.Index % HudSmithSpec.Fx.SparkColours.Count]);
                c.a = life < 0.55f ? 1 : 1 - (life - 0.55f) / 0.45f;
                p.Image.color = c;
            }
        }

        void Success(float age, float length)
        {
            bool tier = _shot.Kind == SmithFxKind.TierUp, done = _shot.Kind == SmithFxKind.Done;
            PlaceSlot(1 + HudSmithSpec.Fx.SuccessPop * Pulse(age, 0, HudSmithSpec.Fx.SuccessPopSeconds), 0, 0);
            float fadeOut = Mathf.Clamp01((length - age) / HudSmithSpec.Fx.FadeOut);

            // Tia sáng: nở ra, xoay chậm, tắt dần cuối hiệu ứng.
            float grow = EaseOutBack(Mathf.Clamp01(age / HudSmithSpec.Fx.RaysGrow));
            float raySize = _size * (tier ? HudSmithSpec.Fx.TierRaysScale : done ? HudSmithSpec.Fx.DoneRaysScale : HudSmithSpec.Fx.RaysScale) * grow;
            _rays.rectTransform.sizeDelta = new Vector2(raySize, raySize) * S;
            _rays.rectTransform.localEulerAngles = new Vector3(0, 0, -age * HudSmithSpec.Fx.RaysSpin);
            _rays.color = new Color(1, 1, 1, Mathf.Clamp01(age / HudSmithSpec.Fx.RaysFadeIn) * fadeOut * (tier ? 1 : done ? HudSmithSpec.Fx.DoneRaysAlpha : HudSmithSpec.Fx.RaysAlpha));

            // Vòng sóng (lên mốc).
            if (_ring != null)
            {
                float t = Mathf.Clamp01(age / HudSmithSpec.Fx.RingSeconds);
                float ringSize = _size * Mathf.Lerp(HudSmithSpec.Fx.RingFrom, HudSmithSpec.Fx.RingTo, EaseOut(t));
                _ring.rectTransform.sizeDelta = new Vector2(ringSize, ringSize) * S;
                _ring.color = new Color(1, 1, 1, (1 - t) * (1 - t));
            }

            // Vệt lóe quét chéo qua món.
            float sweep = Mathf.Clamp01((age - HudSmithSpec.Fx.ShineFrom) / HudSmithSpec.Fx.ShineSeconds);
            float sx = Mathf.Lerp(-_size, _size, EaseInOut(sweep));
            _shine.rectTransform.anchoredPosition = new Vector2(sx, 0) * S;
            _shine.color = new Color(1, 1, 1, sweep > 0 && sweep < 1 ? HudSmithSpec.Fx.ShineAlpha : 0);

            // Sao vàng toả ra.
            float radius = _size * (tier ? HudSmithSpec.Fx.TierStarRadius : done ? HudSmithSpec.Fx.DoneStarRadius : HudSmithSpec.Fx.StarRadius);
            float starSeconds = done ? HudSmithSpec.Fx.DoneStarSeconds : HudSmithSpec.Fx.StarSeconds;
            foreach (Piece p in _stars)
            {
                float delay = SmithFxTimeline.Noise(p.Index, 7) * HudSmithSpec.Fx.StarDelay;
                float t = Mathf.Clamp01((age - delay) / starSeconds);
                if (t <= 0 || t >= 1)
                {
                    p.Image.color = Color.clear;
                    continue;
                }
                float angle = (360f * p.Index / _stars.Count + SmithFxTimeline.Noise(p.Index, 5) * 24 + 90) * Mathf.Deg2Rad;
                float r = radius * (0.75f + 0.25f * SmithFxTimeline.Noise(p.Index, 6)) * EaseOut(t);
                float size = HudSmithSpec.Fx.StarSize * (0.7f + 0.5f * SmithFxTimeline.Noise(p.Index, 8)) * (t < 0.25f ? EaseOutBack(t / 0.25f) : 1);
                RectTransform rt = p.Image.rectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r * S;
                rt.sizeDelta = new Vector2(size, size) * S;
                rt.localEulerAngles = new Vector3(0, 0, (p.Index % 2 == 0 ? 1 : -1) * t * 160);
                p.Image.color = new Color(1, 1, 1, t < 0.6f ? 1 : 1 - (t - 0.6f) / 0.4f);
            }

        }

        void Fail(float age, float length)
        {
            PlaceSlot(1, SmithFxTimeline.FailShake(age), 0);
            float flash = Mathf.Clamp01(1 - age / HudSmithSpec.Fx.FlashSeconds);
            _flashImage.color = UiColor.Of(HudSmithSpec.Fx.Red, HudSmithSpec.Fx.FlashAlpha * flash * flash);
            float pop = Mathf.Clamp01(age / HudSmithSpec.Fx.PopSeconds);
            float scale = Mathf.Lerp(HudSmithSpec.Fx.FailPopFrom, 1, EaseOut(pop));
            _pop.localScale = new Vector3(scale, scale, 1);
            PlacePop(HudSmithSpec.Fx.Fall * (1 - EaseOut(pop)));
            _popGroup.alpha = Mathf.Clamp01(age / HudSmithSpec.Fx.PopFadeIn) * Mathf.Clamp01((length - age) / HudSmithSpec.Fx.FadeOut);
        }

        /// <summary>0 → 1 → 0 trong <paramref name="seconds"/> kể từ <paramref name="from"/>.</summary>
        static float Pulse(float age, float from, float seconds)
        {
            float t = (age - from) / seconds;
            return t <= 0 || t >= 1 ? 0 : Mathf.Sin(Mathf.PI * t);
        }

        static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1 - (1 - t) * (1 - t) * (1 - t);
        }

        static float EaseIn(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }

        static float EaseInOut(float t) => t * t * (3 - 2 * t);

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            t = Mathf.Clamp01(t) - 1;
            return 1 + c3 * t * t * t + c1 * t * t;
        }
    }
}
