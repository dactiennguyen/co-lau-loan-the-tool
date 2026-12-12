using System;
using Games.Core.AutoFarm;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudAutoBarSpec;

namespace Games.UI.Screens
{
    // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
    /// <summary>
    /// Thanh tự động trên HUD (<c>com.g.b.sqj</c>): hiện khi <see cref="AutoFarmController.Active"/>, giữa ngang, đỉnh 54, cao 30, rộng
    /// theo chữ. Nền vàng <c>quest-tab-active</c> lật đối xứng, vòng <c>auto_spin</c> 8 khung, chữ trắng bên trái, chữ bấm được
    /// bên phải ("Dừng" vàng, "Tiếp tục" xanh). Đọc chữ mỗi khung hình như <c>act</c> 0x27bf4f8, nhưng chuỗi giờ chỉ dựng lại khi
    /// giây hiện ra đổi (<see cref="AutoFarmController.BarText"/>), khung vòng quay chỉ đặt khi đổi.
    /// </summary>
    public sealed class AutoBar : MonoBehaviour, IPointerClickHandler
    {
        RectTransform _rt;
        Image _hit, _top, _bottom, _spin;
        Text _left, _right;
        GameObject _body;
        float _splitX;
        string _shownLeft, _shownRight;
        // Khung vòng quay và độ mờ đang vẽ: chỉ đặt lại khi đổi (HudArt.Cell dựng chuỗi khoá mỗi lần gọi).
        int _shownFrame = -1;
        HudArt _shownArt;
        bool? _shownPaused;

        /// <summary>Tự chơi trong trận đang bật (<c>com.mh.a.sqa.c()</c>).</summary>
        public Func<bool> BattleAuto = () => false;
        /// <summary>Bản đồ và khu đang đứng, cho Tiếp tục (<c>sqb.resume()</c> so bản đồ).</summary>
        public Func<(int map, int zone)> Place;
        public Action OpenWindow;
        /// <summary>Tự động mà thanh hiện; null: chưa nối, thanh ẩn.</summary>
        public AutoFarmController Farm;

        static long Now() => GameClock.UtcNowMs;

        public static AutoBar Make(Transform parent)
        {
            RectTransform rt = UiKit.Node(parent, "AutoBar", HudStageSpec.Width / 2, Spec.Top, 0, Spec.Height, Edge.T);
            AutoBar bar = rt.gameObject.AddComponent<AutoBar>();
            bar.Build(rt);
            return bar;
        }

        void Build(RectTransform rt)
        {
            Place = () => Farm != null ? (Farm.Map, Farm.Zone) : (-1, -1);
            _rt = rt;
            _hit = rt.gameObject.AddComponent<Image>();
            _hit.color = new Color(0, 0, 0, 0);
            _hit.raycastTarget = true;
            _body = UiKit.Fill(rt, "Body").gameObject;
            Transform b = _body.transform;
            _top = UiKit.Nine(b, "Top", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, 0, 0, 0, Spec.Half);
            _bottom = UiKit.Nine(b, "Bottom", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, 0, Spec.Height, 0, Spec.Half);
            _bottom.rectTransform.localScale = new Vector3(1, -1, 1);
            _spin = UiKit.Img(b, "Spin", Spec.Spin, Spec.SpinX, Spec.SpinY, Spec.SpinSize, Spec.SpinSize);
            // docs/app/auto-fight-original.md#bản-120-thanh-hud-và-trong-trận: phông sqez.t = chelthmbd14, viền BLACK (ảnh 1.2.0 thấy rõ viền).
            _left = UiKit.Txt(b, "Text", "", TextStyle.Heading(Spec.FontSize, Color.white, TextAnchor.MiddleLeft).Outlined(HudFontSpec.Outline), Spec.TextX, 0, 0, Spec.Height);
            _right = UiKit.Txt(b, "Button", "", TextStyle.Heading(Spec.FontSize, Spec.Gold, TextAnchor.MiddleLeft).Outlined(HudFontSpec.Outline), 0, 0, 0, Spec.Height);
            foreach (Graphic g in new Graphic[] { _top, _bottom, _spin, _left, _right }) g.raycastTarget = false;
            Refresh();
        }

        void Update() => Refresh();

        /// <summary>Đặt chữ, rộng, khung vòng quay theo trạng thái lúc này (gọi mỗi khung hình; mock gọi thẳng).</summary>
        public void Refresh()
        {
            AutoFarmController farm = Farm;
            bool on = farm != null && farm.Active;
            if (_body.activeSelf != on) _body.SetActive(on);
            if (_hit.raycastTarget != on) _hit.raycastTarget = on;
            if (!on) return;
            (string m, string n) = farm.BarText(BattleAuto(), Now());
            if (m != _shownLeft || n != _shownRight)
            {
                _shownLeft = m;
                _shownRight = n;
                _left.text = m;
                _right.text = n;
                _right.color = farm.Paused || farm.StopAfterBattle ? Spec.Green : Spec.Gold;
                (float o, float w, float x) = Layout(m, n, HudStageSpec.Width, t => HudInfo.Width(_left, t));
                _splitX = o;
                if (StageMode.Portrait) UiKit.Put(_rt, Edge.B, x, HudStageSpec.Height - PortraitBottom(StageSize.Current().h) - Spec.Height, w, Spec.Height);
                else UiKit.Put(_rt, Edge.T, x, Spec.Top, w, Spec.Height);
                Size(_top.rectTransform, w);
                Size(_bottom.rectTransform, w);
                Size(_left.rectTransform, _splitX - Spec.TextX);
                UiKit.Put(_right.rectTransform, Edge.TL, _splitX + Spec.ButtonDx, 0, w - _splitX - Spec.ButtonDx, Spec.Height);
            }
            bool paused = farm.Paused;
            int frame = paused ? 0 : (int)(GameTicker.LogicTick / Spec.TicksPerFrame % Spec.SpinFrames);
            HudArt art = HudArt.Current;
            if (frame != _shownFrame || art != _shownArt)
            {
                Sprite cell = art != null ? art.Cell(Spec.Spin, Spec.SpinFrames, frame) : null;
                // Chưa cắt được khung (chưa có ảnh) thì thử lại khung sau.
                if (cell != null)
                {
                    _spin.sprite = cell;
                    _shownFrame = frame;
                    _shownArt = art;
                }
            }
            if (_shownPaused != paused)
            {
                _shownPaused = paused;
                _spin.color = new Color(1, 1, 1, paused ? Spec.PausedAlpha : 1);
            }
        }

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U12)
        /// <summary>
        /// <c>o = (int) rộng(m) + 44</c>; <c>w = o + 6</c> khi không có nút, <c>o + (int) rộng(n) + 20</c> khi có; trái
        /// <c>x = round((W − w) / 2)</c> làm tròn nửa lên. Rộng chữ như <c>twelvelord.sqg.b</c> 0x25650ac: <c>GlyphLayout</c> của
        /// chelthmbd14 (<see cref="HudArt.HeadingWidth"/>), cắt phần lẻ (<c>fcvtzs</c> 0x25670dc); chưa có tệp phông thì đo bằng
        /// <paramref name="fallback"/>.
        /// </summary>
        public static (float o, float w, float x) Layout(string m, string n, float stageW, Func<string, float> fallback = null)
        {
            Games.Core.Art.BmFontWidth f = HudArt.Current != null ? HudArt.Current.HeadingWidth : null;
            float W(string t) => string.IsNullOrEmpty(t) ? 0 : (int)(f != null ? f.Width(t, Spec.FontSize) : fallback != null ? fallback(t) : 0);
            float o = W(m) + Spec.LeftPad;
            float w = string.IsNullOrEmpty(n) ? o + Spec.NoButtonPad : o + W(n) + Spec.ButtonPad;
            return (o, w, Mathf.Floor((stageW - w) / 2 + 0.5f));
        }

        /// <summary>Đáy thanh (y lên) khi dọc: 320 + R.</summary>
        public static float PortraitBottom(int stageH) => Spec.PortraitBottom + HudActionButton.PortraitLift(stageH);

        static void Size(RectTransform r, float w) => r.sizeDelta = new Vector2(w * HudStageSpec.Scale, r.sizeDelta.y);

        /// <summary>Vật dưới ngón tay là thanh hay nằm trong thanh (<c>sqj.a(Actor)</c> 0x27bd758).</summary>
        public bool Contains(GameObject g) => g != null && g.transform.IsChildOf(transform);

        public void OnPointerClick(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, e.position, e.pressEventCamera, out Vector2 local)) return;
            float x = (local.x - _rt.rect.xMin) / HudStageSpec.Scale;
            (int map, int zone) = Place();
            AutoFarmController.BarTap r = Farm != null
                ? Farm.TapBar(x >= _splitX, !string.IsNullOrEmpty(_shownRight), map, zone, Now())
                : AutoFarmController.BarTap.Ignored;
            if (r == AutoFarmController.BarTap.Window) OpenWindow?.Invoke();
            Refresh();
        }
    }
}
