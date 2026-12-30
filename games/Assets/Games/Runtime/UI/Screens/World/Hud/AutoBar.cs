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
    /// theo chữ. Nền kem viền nâu, vòng loading nhỏ xoay đều, chữ nâu bên trái, nút nhỏ bên phải ("Dừng" cam, "Tiếp tục" xanh lá).
    /// Đọc chữ mỗi khung hình như <c>act</c> 0x27bf4f8, nhưng chuỗi giờ chỉ dựng lại khi
    /// giây hiện ra đổi (<see cref="AutoFarmController.BarText"/>).
    /// </summary>
    public sealed class AutoBar : MonoBehaviour, IPointerClickHandler
    {
        RectTransform _rt;
        Image _hit, _bar, _pill, _ring;
        Text _left, _right;
        GameObject _body;
        float _splitX;
        string _shownLeft, _shownRight;
        bool? _shownPaused;

        /// <summary>Tự chơi trong trận đang bật (<c>com.mh.a.sqa.c()</c>).</summary>
        public Func<bool> BattleAuto = () => false;
        /// <summary>Chữ thay cho "Đang đánh hộ…" lúc máy đánh hộ; null: chữ thường.</summary>
        public Func<string> AssistText = () => null;
        /// <summary>Bản đồ và khu đang đứng, cho Tiếp tục (<c>sqb.resume()</c> so bản đồ).</summary>
        public Func<(int map, int zone)> Place;
        public Action OpenWindow;
        /// <summary>Thanh của màn trận: màn dọc đặt ở đỉnh màn (<see cref="Spec.PortraitBattleDrop"/>), không nằm trên bàn ngọc.</summary>
        public bool InBattle;
        /// <summary>Tạm ẩn thanh (hộp khác đang chiếm chỗ).</summary>
        public Func<bool> Hidden = () => false;
        /// <summary>Bấm "Tiếp tục" trên thanh của màn trận (<see cref="InBattle"/>): server không nhận gói bắt đầu lúc đang đánh, nên màn trận
        /// tự bật lại (docs/app/auto-fight-original.md#tiếp-tục-giữa-trận).</summary>
        public Action ResumeInBattle;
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
            _bar = UiKit.Nine(b, "Bar", Spec.Bar, Spec.BarSlice, 0, 0, 0, Spec.Height);
            _pill = UiKit.Nine(b, "Pill", Spec.StopButton, Spec.ButtonSlice, 0, Spec.PillY, 0, Spec.PillHeight);
            _ring = UiKit.Img(b, "Ring", Spec.Ring, 0, 0, Spec.RingSize, Spec.RingSize);
            UiKit.CenterAt(_ring.rectTransform, Spec.RingX, Spec.RingY, Spec.RingSize, Spec.RingSize);
            // docs/app/auto-fight-original.md#thanh-hud-vẽ-lại: phông sqez.t = chelthmbd14 như gốc, chữ nâu không viền trên nền kem.
            _left = UiKit.Txt(b, "Text", "", TextStyle.Heading(Spec.FontSize, Spec.Ink, TextAnchor.MiddleLeft), Spec.TextX, 0, 0, Spec.Height);
            _right = UiKit.Txt(b, "Button", "", TextStyle.Heading(Spec.FontSize, Spec.Ink, TextAnchor.MiddleLeft), 0, 0, 0, Spec.Height);
            foreach (Graphic g in new Graphic[] { _bar, _pill, _ring, _left, _right }) g.raycastTarget = false;
            Refresh();
        }

        void Update() => Refresh();

        /// <summary>Đặt chữ, rộng, góc vòng quay theo trạng thái lúc này (gọi mỗi khung hình; mock gọi thẳng).</summary>
        public void Refresh()
        {
            AutoFarmController farm = Farm;
            bool assist = farm != null && !farm.Busy && BattleAuto();
            bool on = farm != null && (farm.Active || assist) && !Hidden();
            if (_body.activeSelf != on) _body.SetActive(on);
            if (_hit.raycastTarget != on) _hit.raycastTarget = on;
            if (!on) return;
            (string m, string n) = assist && AssistText() is string text ? (text, "") : farm.BarText(BattleAuto(), Now());
            if (m != _shownLeft || n != _shownRight)
            {
                _shownLeft = m;
                _shownRight = n;
                _left.text = m;
                _right.text = n;
                bool go = farm.Paused && !assist || farm.StopAfterBattle;
                _right.color = go ? Spec.GoInk : Spec.Ink;
                _pill.enabled = !string.IsNullOrEmpty(n);
                _pill.sprite = UiKit.Sliced(go ? Spec.GoButton : Spec.StopButton, Spec.ButtonSlice);
                (float o, float w, float x) = Layout(m, n, HudStageSpec.Width, t => HudInfo.Width(_left, t));
                _splitX = o;
                if (StageMode.Portrait && InBattle) UiKit.Put(_rt, Edge.T, x, FpsPingLabel.PortraitTop() + Spec.PortraitBattleDrop, w, Spec.Height);
                else if (StageMode.Portrait) UiKit.Put(_rt, Edge.B, x, HudStageSpec.Height - PortraitBottom(StageSize.Current().h) - Spec.Height, w, Spec.Height);
                else UiKit.Put(_rt, Edge.T, x, Spec.Top, w, Spec.Height);
                Size(_bar.rectTransform, w);
                UiKit.Put(_pill.rectTransform, Edge.TL, _splitX + Spec.PillDx, Spec.PillY, w - _splitX - Spec.PillDx - Spec.PillRight, Spec.PillHeight);
                Size(_left.rectTransform, _splitX - Spec.TextX);
                UiKit.Put(_right.rectTransform, Edge.TL, _splitX + Spec.ButtonDx, 0, w - _splitX - Spec.ButtonDx, Spec.Height);
            }
            bool paused = farm.Paused && !assist;
            _ring.rectTransform.localEulerAngles = new Vector3(0, 0, paused ? 0 : -360 * Mathf.Repeat(GameClock.Time / Spec.RingSeconds, 1));
            if (_shownPaused != paused)
            {
                _shownPaused = paused;
                _ring.color = new Color(1, 1, 1, paused ? Spec.PausedAlpha : 1);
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
            if (InBattle && Farm != null && Farm.Paused)
            {
                if (x >= _splitX && !BattleAuto()) ResumeInBattle?.Invoke();
                Refresh();
                return;
            }
            (int map, int zone) = Place();
            AutoFarmController.BarTap r = Farm != null
                ? Farm.TapBar(x >= _splitX, !string.IsNullOrEmpty(_shownRight), map, zone, Now())
                : AutoFarmController.BarTap.Ignored;
            if (r == AutoFarmController.BarTap.Window) OpenWindow?.Invoke();
            Refresh();
        }
    }
}
