using System.Collections.Generic;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudEffectSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Ngôi sao hiệu ứng có hạn giờ dưới khung nhân vật ("x2" của Tăng Kinh Nghiệm và giờ còn lại), như <c>sqir.b(sql, 88, 78)</c>
    /// vẽ mảng <c>sqhp</c> của game gốc: mỗi hiệu ứng một ô cách nhau 32, ảnh 32 × 29 neo góc trên-trái, chữ giờ chelthmsd14
    /// căn trái ngay dưới ảnh, cập nhật mỗi 5 tick. Dựng lại khi vào bản đồ (từ danh sách đã lưu, như <c>sqir.J</c>) và khi
    /// có gói mới (<see cref="HudState.EffectsVersion"/>). docs/app/hud-windows.md#ngôi-sao-x2-exp
    /// </summary>
    sealed class HudEffects
    {
        readonly RectTransform _root;
        readonly List<(HudEffectTimer timer, Text text)> _stars = new List<(HudEffectTimer, Text)>();
        int _version = int.MinValue;

        public HudEffects(RectTransform parent)
        {
            _root = HudUi.Node(parent, "Effects", 0, 0, 0, 0);
            _root.gameObject.AddComponent<HudTicks>().step = Step;
        }

        internal RectTransform Root => _root;

        internal int Count => _stars.Count;

        internal string TextAt(int i) => _stars[i].text.text;

        /// <summary>Vào bản đồ: dựng lại từ danh sách đã lưu (ms còn lại lúc nhận gói, không trừ phần đã trôi).</summary>
        public void Rebuild(HudState s)
        {
            for (int i = _root.childCount - 1; i >= 0; i--)
            {
                GameObject g = _root.GetChild(i).gameObject;
                if (Application.isPlaying) Object.Destroy(g);
                else Object.DestroyImmediate(g);
            }
            _stars.Clear();
            _version = s != null ? s.EffectsVersion : int.MinValue;
            if (s == null) return;
            long now = GameClock.UtcNowMs;
            int slot = 0;
            foreach (HudState.TimedEffect e in s.Effects)
            {
                string art = HudLogic.EffectArt(e.Kind);
                if (art == null) continue;
                float x = Spec.X + Spec.Step * slot++;
                HudUi.Img(_root, "Star", art, x, Spec.Y, Spec.StarW, Spec.StarH);
                var timer = new HudEffectTimer(e.MsLeft, now);
                Text t = HudUi.Txt(_root, "Time", timer.Text, Spec.TextSize, Color.white, true, TextAnchor.UpperLeft,
                    x, Spec.Y + Spec.StarH - CharacterLabelSpec.TextRaise, Spec.TextW, CharacterLabelSpec.UnityTextBox);
                t.raycastTarget = false;
                Shadow shadow = t.gameObject.AddComponent<Shadow>();
                shadow.effectColor = UiKit.FromArgb(LabelSpec.ShadowColor);
                shadow.effectDistance = new Vector2(CharacterLabelSpec.ShadowOffset, -CharacterLabelSpec.ShadowOffset) * HudStageSpec.Scale;
                _stars.Add((timer, t));
            }
        }

        /// <summary>Gói hiệu ứng mới (số phiên bản đổi): dựng lại với giờ của gói.</summary>
        public void Sync(HudState s)
        {
            if (s != null && s.EffectsVersion != _version) Rebuild(s);
        }

        internal void Step()
        {
            long now = GameClock.UtcNowMs;
            foreach ((HudEffectTimer timer, Text text) in _stars)
                if (timer.Step(now)) text.text = timer.Text;
        }
    }
}
