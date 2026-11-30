using System;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Specs;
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
        readonly Image _fallback;

        public HudInfo(RectTransform parent, Action open)
        {
            RectTransform root = Hu.Node(parent, "Info", Spec.Root);
            Hu.Img(root, "Panel", Spec.Panel, Spec.PanelRect);
            Hu.Img(root, "HpTrough", Spec.Trough, Spec.HpTrough);
            _lagFill = Hu.Nine(root, "HpLag", Spec.HpLag, Spec.HpSlice, Spec.HpBar);
            _hpFill = Hu.Nine(root, "Hp", Spec.HpFill, Spec.HpSlice, Spec.HpBar);
            Hu.Nine(root, "ExpTrough", Spec.Trough, Spec.ExpTroughSlice, Spec.ExpTrough);
            _expFill = Hu.Nine(root, "Exp", Spec.ExpFill, Spec.ExpSlice, Spec.ExpBar);
            _hpText = Hu.Txt(root, "HpText", "", Spec.BarTextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.HpText, Edge.TL, Spec.BarTextOutline, Color.black);
            _expText = Hu.Txt(root, "ExpText", "", Spec.BarTextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.ExpText, Edge.TL, Spec.BarTextOutline, Color.black);
            Hu.Img(root, "PortraitBg", Spec.PortraitBg, Spec.PortraitBox);
            Image mask = UiKit.Image("Portrait", root, Color.white, UiKit.Circle);
            Hu.Put(mask.rectTransform, CircleRect());
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            mask.raycastTarget = false;
            _portrait = mask.rectTransform;
            _fallback = Hu.Img(root, "Fallback", Spec.Fallback, Spec.FallbackRect);
            Hu.Img(root, "Ring", Spec.Ring, Spec.RingRect);
            Hu.Img(root, "LevelBadge", Spec.LevelBadge, Spec.LevelBadgeRect);
            _levelText = Hu.Txt(root, "Level", "", Spec.LevelSize, Color.white, true, TextAnchor.MiddleCenter, Spec.LevelText, Edge.TL, HudFontSpec.Outline, Color.black);
            if (Hu.Art != null && Hu.Art.title != null) _levelText.font = Hu.Art.title;
            _nameText = Hu.Txt(root, "Name", "", Spec.NameSize, Color.white, true, TextAnchor.MiddleLeft, Spec.Open.NameText, Edge.TL, HudFontSpec.Outline, Color.black);
            _broken = Hu.Img(root, "Broken", Spec.Broken, Spec.BrokenRect);
            _broken.gameObject.SetActive(false);

            Image hit = Hu.Hit(root, "Tap", Spec.Tap);
            Hu.Click(hit, open);
        }

        static Rect CircleRect()
        {
            Rect box = Spec.PortraitBox;
            return new Rect(box.center.x - Spec.CircleRadius, box.center.y - Spec.CircleRadius, Spec.CircleRadius * 2, Spec.CircleRadius * 2);
        }

        public void Show(CharacterRecord c, CharacterOptionSet options, HudState s)
        {
            _nameText.text = c != null ? Fit(_nameText, c.name, Spec.NameMaxWidth * HudStageSpec.Scale) : "";
            _levelText.text = c != null ? c.level.ToString() : "";
            int hpWidth = BarWidth(s.Hp, s.MaxHp, (int)Spec.HpBar.width, Spec.HpBarMin);
            SetWidth(_hpFill, hpWidth);
            SetWidth(_lagFill, hpWidth);
            _hpText.text = $"{s.Hp}/{s.MaxHp}";
            int perMille = Mathf.Clamp(Mathf.FloorToInt(s.ExpPercent * Spec.PercentDigits), 0, Spec.PerMille);
            SetWidth(_expFill, BarWidth(perMille, Spec.PerMille, (int)Spec.ExpBar.width, Spec.ExpBarMin));
            _expText.text = Percent(s.ExpPercent);
            _broken.gameObject.SetActive(s.BrokenEquip);
            ShowPortrait(c, options ?? CharacterOptionSet.Default());
        }

        void ShowPortrait(CharacterRecord c, CharacterOptionSet options)
        {
            CharacterSheets sheets = c != null ? CharacterSheets.Load() : null;
            if (sheets == null)
            {
                _fallback.gameObject.SetActive(true);
                if (_rig != null) _rig.Root.gameObject.SetActive(false);
                return;
            }
            if (_rig == null)
            {
                float zoom = Spec.PortraitBox.width / Spec.CaptureSize / CharacterRigSpec.SheetScale * HudStageSpec.Scale;
                _rig = new CharacterRig(_portrait, sheets, zoom);
                var foot = new Vector2(Spec.CaptureLeft + Spec.CaptureSize / 2, Spec.CaptureTop + Spec.CaptureSize / 2) * CharacterRigSpec.SheetScale;
                _rig.SetAnchor(foot, foot);
                _rig.FacingRight = Spec.CaptureMirrored;
                _rig.DrawnLayers = Spec.CaptureLayers;
                _rig.Pose(Spec.CaptureMotion, Spec.CaptureStep);
            }
            _rig.Root.gameObject.SetActive(true);
            CharacterLook look = CharacterRig.Look(c, options);
            look.Wing = WingSpec.None;
            look.Aura = AuraSpec.None;
            _rig.Show(look, options.Get(CharacterOptionSet.HairColor, c.appearance.hairTint), options.Get(CharacterOptionSet.Skin, c.appearance.skin), false);
            _fallback.gameObject.SetActive(false);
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

        static string Fit(Text label, string text, float max)
        {
            if (string.IsNullOrEmpty(text) || Width(label, text) <= max) return text ?? "";
            for (int n = text.Length - 1; n > 0; n--)
            {
                string cut = text.Substring(0, n) + Spec.NameEllipsis;
                if (Width(label, cut) <= max) return cut;
            }
            return Spec.NameEllipsis;
        }

        static float Width(Text label, string text)
        {
            var settings = label.GetGenerationSettings(new Vector2(float.MaxValue, float.MaxValue));
            return label.cachedTextGeneratorForLayout.GetPreferredWidth(text, settings) / label.pixelsPerUnit;
        }

        public static string Percent(float p) => (Mathf.Floor(p * 10) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";
    }
}
