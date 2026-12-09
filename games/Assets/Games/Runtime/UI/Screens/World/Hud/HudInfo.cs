using System;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Players;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudInfoSpec;

namespace Games.UI.Screens
{
    sealed class HudInfo
    {
        readonly Image _hpFill, _lagFill, _expFill, _broken;
        readonly Text _hpText, _expText, _nameText, _levelText;
        readonly RectTransform _portrait;
        CharacterRig _rig;
        HudPortraitCapture _capture;
        readonly RawImage _captureImage;
        readonly Image _fallback;
        readonly HudHpLag _lag = new HudHpLag();
        CharacterRecord _subject;
        readonly bool _exp, _mirrored;
        readonly RectTransform _root;

        public HudInfo(RectTransform parent, Action open, bool selected = false)
        {
            _exp = !selected;
            _mirrored = selected ? Spec.Selected.Mirrored : Spec.CaptureMirrored;
            float dy = selected ? Spec.Selected.NoExpShift : 0;
            RectTransform root = _root = UiKit.Node(parent, selected ? "Selected" : "Info", Spec.Root);
            UiKit.Img(root, "Panel", Spec.Panel, Spec.PanelRect);
            UiKit.Img(root, "HpTrough", Spec.Trough, Down(Spec.HpTrough, dy));
            _lagFill = UiKit.Nine(root, "HpLag", Spec.HpLag, Spec.HpSlice, Down(Spec.HpBar, dy));
            _hpFill = UiKit.Nine(root, "Hp", Spec.HpFill, Spec.HpSlice, Down(Spec.HpBar, dy));
            if (_exp)
            {
                UiKit.Nine(root, "ExpTrough", Spec.Trough, Spec.ExpTroughSlice, Spec.ExpTrough);
                _expFill = UiKit.Nine(root, "Exp", Spec.ExpFill, Spec.ExpSlice, Spec.ExpBar);
            }
            _hpText = UiKit.Txt(root, "HpText", "", TextStyle.Heading(Spec.BarTextSize, Color.white, TextAnchor.MiddleCenter).Outlined(Spec.BarTextOutline), Down(Spec.HpText, dy));
            if (_exp) _expText = UiKit.Txt(root, "ExpText", "", TextStyle.Heading(Spec.BarTextSize, Color.white, TextAnchor.MiddleCenter).Outlined(Spec.BarTextOutline), Spec.ExpText);
            UiKit.Img(root, "PortraitBg", Spec.PortraitBg, Spec.PortraitBox);
            Image mask = UiKit.Image("Portrait", root, Color.white, UiKit.Circle);
            UiKit.Put(mask.rectTransform, CircleRect());
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mask.raycastTarget = false;
            _portrait = mask.rectTransform;
            _captureImage = new GameObject("Capture", typeof(RectTransform)).AddComponent<RawImage>();
            _captureImage.rectTransform.SetParent(_portrait, false);
            _captureImage.rectTransform.anchorMin = _captureImage.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _captureImage.rectTransform.sizeDelta = Spec.PortraitBox.size * HudStageSpec.Scale;
            _captureImage.raycastTarget = false;
            _captureImage.enabled = false;
            mask.gameObject.AddComponent<CaptureOwner>().info = this;
            _fallback = UiKit.Img(root, "Fallback", Spec.Fallback, Spec.FallbackRect);
            UiKit.Img(root, "Ring", Spec.Ring, Spec.RingRect);
            UiKit.Img(root, "LevelBadge", Spec.LevelBadge, Spec.LevelBadgeRect);
            _levelText = UiKit.Txt(root, "Level", "", TextStyle.Heading(Spec.LevelSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), Spec.LevelText);
            if (HudArt.Current != null && HudArt.Current.title != null) _levelText.font = HudArt.Current.title;
            _nameText = UiKit.Txt(root, "Name", "", TextStyle.Heading(Spec.NameSize, Color.white, TextAnchor.MiddleLeft).Outlined(HudFontSpec.Outline), Spec.Open.NameText);
            _broken = UiKit.Img(root, "Broken", Spec.Broken, Spec.BrokenRect);
            _broken.gameObject.SetActive(false);

            root.gameObject.AddComponent<HudTicks>().step = StepLag;
            if (selected) root.gameObject.AddComponent<SelectedPlace>();
            if (open == null) return;
            Image hit = UiKit.Hit(root, "Tap", Spec.TapArea);
            hit.gameObject.AddComponent<TapShape>().selected = selected;
            UiKit.Click(hit, open);
        }

        internal RectTransform Root => _root;

        internal HudPortraitCapture Capture => _capture;

        internal void DisposeCapture()
        {
            if (_captureImage != null) _captureImage.texture = null;
            _capture?.Dispose();
            _capture = null;
        }

        sealed class CaptureOwner : MonoBehaviour
        {
            public HudInfo info;
            void OnDestroy() => info?.DisposeCapture();
        }

        static Rect Down(Rect r, float dy) => new Rect(r.x, r.y + dy, r.width, r.height);

        public bool Visible
        {
            get => _root.gameObject.activeSelf;
            set { if (_root.gameObject.activeSelf != value) _root.gameObject.SetActive(value); }
        }

        void StepLag()
        {
            _lag.Step();
            ApplyLag();
        }

        void ApplyLag()
        {
            int shown = _lag.Shown;
            SetWidth(_lagFill, shown);
            _lagFill.enabled = shown > 0;
        }

        sealed class TapShape : MonoBehaviour, ICanvasRaycastFilter
        {
            /// <summary>Khung mục tiêu (mở menu người chơi), không phải khung của mình (mở Bản thân).</summary>
            public bool selected;

            public bool IsRaycastLocationValid(Vector2 screen, Camera cam)
            {
                var rt = (RectTransform)transform;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, cam, out Vector2 local)) return false;
                Rect r = rt.rect;
                float x = Spec.TapArea.x + (local.x - r.xMin) / HudStageSpec.Scale, y = Spec.TapArea.y + (r.yMax - local.y) / HudStageSpec.Scale;
                return selected ? HudLogic.SelectedTapHits(x, y) : HudLogic.InfoTapHits(x, y);
            }
        }

        sealed class SelectedPlace : MonoBehaviour
        {
            void LateUpdate()
            {
                var rt = (RectTransform)transform;
                bool portrait = StageMode.Portrait;
                Vector2 p = new Vector2(HudLogic.SelectedX(StageSize.Current().w, portrait) - Spec.X, -(HudLogic.SelectedY(portrait) - Spec.Y)) * HudStageSpec.Scale;
                if (rt.anchoredPosition != p) rt.anchoredPosition = p;
            }
        }

        static Rect CircleRect()
        {
            Rect box = Spec.PortraitBox;
            return new Rect(box.center.x - Spec.CircleRadius, box.center.y - Spec.CircleRadius, Spec.CircleRadius * 2, Spec.CircleRadius * 2);
        }

        public void Show(CharacterRecord c, CharacterOptionSet options, HudState s) => Show(c, options, s.Character.Hp, s.Character.MaxHp, s.Character.ExpPercent, s.Items.BrokenEquip);

        public void Show(CharacterRecord c, CharacterOptionSet options, long hp, long maxHp, float expPercent, bool broken)
        {
            _nameText.text = c != null ? Fit(_nameText, c.name, Spec.NameMaxWidth) : "";
            _levelText.text = c != null ? c.level.ToString() : "";
            int hpWidth = BarWidth(hp, maxHp, (int)Spec.HpBar.width, Spec.HpBarMin);
            SetWidth(_hpFill, hpWidth);
            if (c != _subject) _lag.Reset(hpWidth);
            else _lag.Set(hpWidth);
            _subject = c;
            ApplyLag();
            // Khung của mình giữ số trần như cũ; ô chọn người khác ngăn nghìn như dòng mục tiêu.
            _hpText.text = _exp ? $"{hp}/{maxHp}" : MapPlayer.HpText(hp, maxHp);
            if (_exp)
            {
                int perMille = Mathf.Clamp(Mathf.FloorToInt(expPercent * Spec.PercentDigits), 0, Spec.PerMille);
                SetWidth(_expFill, BarWidth(perMille, Spec.PerMille, (int)Spec.ExpBar.width, Spec.ExpBarMin));
                _expText.text = Percent(expPercent);
            }
            _broken.gameObject.SetActive(broken);
            ShowPortrait(c, options ?? CharacterOptionSet.Default());
        }

        void ShowPortrait(CharacterRecord c, CharacterOptionSet options)
        {
            CharacterSheets sheets = c != null ? CharacterSheets.Load() : null;
            if (sheets == null)
            {
                _fallback.gameObject.SetActive(true);
                if (_rig != null) _rig.Root.gameObject.SetActive(false);
                _captureImage.enabled = false;
                return;
            }
            if (_rig == null)
            {
                _capture = new HudPortraitCapture(_root.name + " Portrait");
                _captureImage.texture = _capture.Texture;
                float zoom = Spec.Capture.Pixels / Spec.CaptureSize / CharacterRigSpec.SheetScale;
                _rig = new CharacterRig(_capture.Stage, sheets, zoom);
                var foot = new Vector2(Spec.CaptureLeft + Spec.CaptureSize / 2, Spec.CaptureTop + Spec.CaptureSize / 2) * CharacterRigSpec.SheetScale;
                _rig.SetAnchor(foot, foot);
                _rig.FacingRight = _mirrored;
                _rig.DrawnLayers = Spec.CaptureLayers;
                _rig.Pose(Spec.CaptureMotion, Spec.CaptureStep);
            }
            _rig.Root.gameObject.SetActive(true);
            CharacterLook look = CharacterRig.Look(c, options);
            // Không vẽ cánh, nhưng giữ Winged: có cánh thì chụp động tác 3 bước 1 (docs/app/character-sprites.md#hình-khi-có-cánh).
            look.Wing = WingSpec.None;
            look.Aura = AuraSpec.None;
            _rig.Show(look, options.Get(CharacterOptionSet.HairColor, c.appearance.hairTint), options.Get(CharacterOptionSet.Skin, c.appearance.skin), false);
            _fallback.gameObject.SetActive(false);
            _captureImage.enabled = true;
            _capture.Render();
        }

        public static int BarWidth(long value, long max, int full, int min)
        {
            if (value <= 0 || max <= 0) return 0;
            long w = Math.Min(value, max) * full / max;
            return (int)Math.Max(min, w);
        }

        static void SetWidth(Image bar, int width)
        {
            bar.enabled = width > 0;
            RectTransform rt = bar.rectTransform;
            rt.sizeDelta = new Vector2(width * HudStageSpec.Scale, rt.sizeDelta.y);
        }

        public static string Fit(Text label, string text, float max) =>
            HudLogic.Ellipsize(text, t => Width(label, t), max, Spec.NameEllipsis);

        public static float Width(Text label, string text)
        {
            var settings = label.GetGenerationSettings(new Vector2(float.MaxValue, float.MaxValue));
            return label.cachedTextGeneratorForLayout.GetPreferredWidth(text, settings) / label.pixelsPerUnit / HudStageSpec.Scale;
        }

        public static string Percent(float p) => (Mathf.Floor(p * 10) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
    }
}
